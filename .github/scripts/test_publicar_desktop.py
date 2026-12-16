"""Teste offline do contrato entre validação das builds e criação do rascunho."""
from contextlib import redirect_stderr
import gzip
import hashlib
import importlib.util
import io
import json
import tarfile
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("publicador", Path(__file__).with_name("publicar-desktop.py"))
pub = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pub)


def fixture_tar_linux():
    elf = b"\x7fELF\x02\x01" + bytes(12) + b"\x3e\0"
    f = io.BytesIO()
    with tarfile.open(fileobj=f, mode="w") as tar:
        for nome, dados in (("CostaLivre2.x86_64", elf), ("UnityPlayer.so", elf),
                            ("CostaLivre2_Data/globalgamemanagers", b"unity")):
            info = tarfile.TarInfo(nome)
            info.mode, info.size = 0o755, len(dados)
            tar.addfile(info, io.BytesIO(dados))
        fim = tar.offset
    return f.getvalue(), fim


def artefato(plataforma):
    """Somente cabeçalhos sintéticos, nenhum binário executável."""
    saida = io.BytesIO()
    with zipfile.ZipFile(saida, "w") as pacote:
        if plataforma == "Windows":
            pe = b"MZ" + bytes(58) + (64).to_bytes(4, "little") + b"PE\0\0\x64\x86"
            pacote.writestr("CostaLivre2.exe", pe)
            pacote.writestr("UnityPlayer.dll", pe)
            pacote.writestr("CostaLivre2_Data/globalgamemanagers", b"unity")
        else:
            conteudo, _ = fixture_tar_linux()
            pacote.writestr(pub.LINUX_ORIGEM, gzip.compress(conteudo))
    return saida.getvalue()


class EstruturaTarLinux(unittest.TestCase):
    def test_fim_preenchido_com_zero(self):
        dados, fim = fixture_tar_linux()
        for bruto in (dados, dados[:fim + 1024]):
            pub.validar_linux(io.BytesIO(gzip.compress(bruto)))

    def test_recusa_terminador_incompleto(self):
        dados, fim = fixture_tar_linux()
        for zeros in (0, 512, 1025):
            with self.subTest(zeros=zeros), self.assertRaisesRegex(ValueError, "Fim do TAR"):
                pub.validar_linux(io.BytesIO(gzip.compress(dados[:fim] + bytes(zeros))))

    def test_recusa_byte_nao_zero_no_mesmo_buffer(self):
        dados, fim = fixture_tar_linux()
        for pos in (fim, fim + 512, fim + 1024):
            com_sobra = dados[:pos] + b"x" + dados[pos + 1:]
            with self.subTest(pos=pos), self.assertRaisesRegex(ValueError, "Dados extras"):
                pub.validar_linux(io.BytesIO(gzip.compress(com_sobra)))

    def test_recusa_crc_do_gzip_incorreto(self):
        dados, _ = fixture_tar_linux()
        comprimido = bytearray(gzip.compress(dados))
        comprimido[-8] ^= 1
        with self.assertRaises(gzip.BadGzipFile):
            pub.validar_linux(io.BytesIO(comprimido))

    def test_cli_recusa_gzip_truncado_com_uma_mensagem(self):
        dados, _ = fixture_tar_linux()
        comprimido = gzip.compress(dados)
        for ausentes in (1, 8, 12):
            def ler_pacote():
                pub.validar_linux(io.BytesIO(comprimido[:-ausentes]))

            erro = io.StringIO()
            with self.subTest(ausentes=ausentes), patch.object(pub, "main", side_effect=ler_pacote):
                with redirect_stderr(erro), self.assertRaises(SystemExit) as saida:
                    pub.executar_cli()
                self.assertEqual(saida.exception.code, 1)
                self.assertEqual(erro.getvalue(), "Falha: TAR Linux truncado: fluxo gzip incompleto.\n")

    def test_cli_nao_oculta_excecao_inesperada(self):
        with patch.object(pub, "main", side_effect=AttributeError("falha não prevista")):
            with self.assertRaisesRegex(AttributeError, "falha não prevista"):
                pub.executar_cli()


class ContratoDoRascunho(unittest.TestCase):
    def setUp(self):
        pasta = tempfile.TemporaryDirectory()
        self.addCleanup(pasta.cleanup)
        self.pasta = Path(pasta.name)
        self.plano = {"sha": "a" * 40, "tag": "beta-desktop-aaaaaaaaaaaa-123",
                      "pacotes": {"Windows": {"run": 1, "asset": 11}, "Linux": {"run": 1, "asset": 12}}}
        (self.pasta / "selecao.json").write_text(json.dumps(self.plano), encoding="utf-8")
        self.enterContext(patch.object(pub, "resumo"))
        self.enterContext(patch.object(pub, "print", create=True))
        self.enterContext(patch.object(pub, "token", return_value="teste"))
        self.api = self.enterContext(patch.object(pub, "api"))
        self.enviar = self.enterContext(patch.object(pub, "enviar"))
        self.paginas = self.enterContext(patch.object(pub, "paginas", return_value=[]))

    def validar(self):
        dados = {a["asset"]: artefato(p) for p, a in self.plano["pacotes"].items()}
        ativos = {p: {"id": a["asset"], "size_in_bytes": len(dados[a["asset"]]),
                      "digest": "sha256:" + hashlib.sha256(dados[a["asset"]]).hexdigest()}
                  for p, a in self.plano["pacotes"].items()}
        self.api.return_value = {"head_sha": self.plano["sha"]}
        with patch.object(pub, "por_plataforma", return_value=ativos), patch.object(
                pub, "baixar", side_effect=lambda _, i, caminho, n: caminho.write_bytes(dados[i])):
            pub.validar(pub.carregar_plano(self.pasta), self.pasta)
        self.api.reset_mock()

    def test_recusa_troca_do_zip_ou_tar_apos_validacao_antes_de_acessar_git(self):
        self.validar()
        for nome in pub.PACOTES.values():
            with self.subTest(pacote=nome):
                arquivo = self.pasta / nome
                original = arquivo.read_bytes()
                arquivo.write_bytes(bytes([original[0] ^ 1]) + original[1:])
                try:
                    with self.assertRaisesRegex(ValueError, "valida"):
                        self.criar_rascunho()
                finally:
                    arquivo.write_bytes(original)
                self.api.assert_not_called()
                self.enviar.assert_not_called()

    def test_nao_aceita_selecao_sem_validacao(self):
        for nome in pub.PACOTES.values():
            (self.pasta / nome).write_bytes(b"sem validar")
        with self.assertRaisesRegex(ValueError, "valida"):
            self.criar_rascunho()
        self.api.assert_not_called()

    def criar_rascunho(self, alterar=False, lista_incompleta=False):
        rascunho = {"id": 42, "draft": True, "tag_name": self.plano["tag"]}
        self.api.side_effect = [{"full_name": pub.DESTINO, "private": False, "archived": False,
                                 "default_branch": "main"}, None, rascunho, rascunho]
        enviados = []

        def enviar(_, identificador, caminho):
            self.assertEqual(identificador, 42)
            if alterar:
                caminho.write_bytes(b"outra coisa")
            enviados.append({"state": "uploaded", "name": caminho.name, "size": caminho.stat().st_size,
                             "digest": pub.digest(caminho)})
            return enviados[-1]

        self.enviar.side_effect = enviar
        self.paginas.side_effect = [[], [] if lista_incompleta else enviados]
        pub.rascunho(pub.carregar_plano(self.pasta), self.pasta)
        self.assertEqual({a["name"] for a in enviados}, {pub.PACOTES[p] for p in self.plano["pacotes"]})
        self.assertTrue(self.api.call_args_list[2].kwargs["dados"]["draft"])

    def test_digests_conferem_inclusive_tar_extraido(self):
        self.validar()
        self.criar_rascunho()

    def test_windows_isolado(self):
        self.plano["pacotes"].pop("Linux")
        (self.pasta / "selecao.json").write_text(json.dumps(self.plano), encoding="utf-8")
        self.validar()
        self.criar_rascunho()

    def test_linux_isolado(self):
        self.plano["pacotes"].pop("Windows")
        (self.pasta / "selecao.json").write_text(json.dumps(self.plano), encoding="utf-8")
        self.validar()
        self.criar_rascunho()

    def test_confere_todos_os_pacotes_no_fim(self):
        self.validar()
        with self.assertRaisesRegex(ValueError, "arquivos do rascunho"):
            self.criar_rascunho(lista_incompleta=True)
        self.assertEqual(self.enviar.call_count, 2)

    def test_reconfere_upload_contra_pacote_original_e_nao_copia_local_modificada(self):
        self.validar()
        with self.assertRaisesRegex(ValueError, "integridade"):
            self.criar_rascunho(alterar=True)
        self.assertEqual(self.enviar.call_count, 1)


if __name__ == "__main__":
    unittest.main()
