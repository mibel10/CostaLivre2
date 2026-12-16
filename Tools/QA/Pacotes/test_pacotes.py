"""Fixtures estruturais. Não são jogadores Unity, instaladores nem assinaturas reais."""
import stat
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch
from zipfile import ZipFile

import validar


def elf(arm=False):
    cab = bytearray(64)
    cab[:6] = b'\x7fELF\x02\x01'
    cab[18:20] = b'\xb7\0' if arm else b'\x3e\0'
    return bytes(cab)


PE = b'MZ' + bytes(58) + (64).to_bytes(4, "little") + b'PE\0\0\x64\x86'


class Pacotes(unittest.TestCase):
    def setUp(self):
        temporario = tempfile.TemporaryDirectory(prefix='Costa Livre QA ')
        self.addCleanup(temporario.cleanup)
        self.raiz = Path(temporario.name)
        self.xbox = self.raiz / 'UWP/AppPackagesAppx/Jogo_Test'
        self.apk = self.raiz / 'Android/CostaLivre2.apk'
        self.appx = self.xbox / 'Jogo.appx'

    @staticmethod
    def gravar(p, dados=b'x'):
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(dados)

    @staticmethod
    def gravar_zip(p, entradas):
        p.parent.mkdir(parents=True, exist_ok=True)
        with ZipFile(p, 'w') as z:
            for nome, dados in entradas.items():
                z.writestr(nome, dados)

    def desktop(self, nome):
        win = nome == 'Windows'
        pasta = self.raiz / nome
        executavel = pasta / ('CostaLivre2.exe' if win else 'CostaLivre2.x86_64')
        self.gravar(executavel, PE if win else elf())
        executavel.chmod(0o700)
        self.gravar(pasta / ('UnityPlayer.dll' if win else 'UnityPlayer.so'), PE if win else elf())
        self.gravar(pasta / 'CostaLivre2_Data/globalgamemanagers')

    def criar_android(self):
        return {'AndroidManifest.xml': b'x', 'classes.dex': b'y',
                'lib/arm64-v8a/libunity.so': elf(True), 'lib/arm64-v8a/libil2cpp.so': elf(True)}

    def criar_xbox(self):
        self.gravar(self.xbox / 'CostaLivre2-Test.cer')
        self.gravar(self.xbox / 'Dependencies/x64/VCLibs.appx')
        return {'AppxBlockMap.xml': b'blocos', 'AppxSignature.p7x': b'teste',
                'AppxManifest.xml': b'<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10">'
                b'<Identity Name="CostaLivre2" ProcessorArchitecture="x64"/>'
                b'<Applications><Application Executable="Costa Livre 2.exe"/></Applications></Package>',
                'Costa Livre 2.exe': PE}

    def test_chamada_cli_quatro_alvos(self):
        self.desktop('Windows')
        self.desktop('Linux')
        self.gravar_zip(self.apk, self.criar_android())
        self.gravar_zip(self.appx, self.criar_xbox())
        for alvo in ('Android', 'Windows', 'Linux', 'Xbox'):
            result = subprocess.run([sys.executable, '-B', validar.__file__, alvo, '--builds', str(self.raiz)],
                                    text=True, capture_output=True)
            self.assertEqual(result.returncode, 0, result.stderr)

    def test_desktop_sem_motor(self):
        for alvo, motor in [('Linux', 'UnityPlayer.so'), ('Windows', 'UnityPlayer.dll')]:
            self.desktop(alvo)
            (self.raiz / alvo / motor).unlink()
            with self.assertRaisesRegex(ValueError, motor):
                validar.validar(self.raiz, alvo)

    def test_desktop_sem_dados(self):
        for alvo in ('Linux','Windows'):
            self.desktop(alvo)
            self.gravar(self.raiz / alvo / 'CostaLivre2_Data/globalgamemanagers', b'')
            with self.assertRaisesRegex(ValueError, 'globalgamemanagers'):
                validar.validar(self.raiz, alvo)

    def test_desktop_arquiteturas(self):
        self.desktop('Windows')
        self.gravar(self.raiz / 'Windows/UnityPlayer.dll', PE[:-2] + b'\x4c\x01')
        with self.assertRaisesRegex(ValueError, 'x64'):
            validar.validar(self.raiz, 'Windows')
        self.desktop('Linux')
        self.gravar(self.raiz / 'Linux/UnityPlayer.so', elf(True))
        with self.assertRaisesRegex(ValueError, 'ELF'):
            validar.validar(self.raiz, 'Linux')

    @unittest.skipIf(sys.platform == 'win32', 'Bit executável Unix')
    def test_linux_permissoes(self):
        self.desktop('Linux')
        (self.raiz / 'Linux/CostaLivre2.x86_64').chmod(0o600)
        with self.assertRaisesRegex(ValueError, 'bit de execução'):
            validar.validar(self.raiz, 'Linux')

    def test_linux_chave_nao_pode_ir_para_tar(self):
        self.desktop('Linux')
        self.gravar(self.raiz / 'Linux/sub/pessoal.PFX', b'teste sem chave')
        with self.assertRaisesRegex(ValueError, 'assinatura'):
            validar.validar(self.raiz, 'Linux')

    def test_recusa_material_privado_antes_do_upload_de_pastas(self):
        self.desktop('Windows')
        self.desktop('Linux')
        self.gravar_zip(self.appx, self.criar_xbox())
        for alvo, pasta, nome in (('Windows', self.raiz / 'Windows', 'debug.JkS'),
                                  ('Linux', self.raiz / 'Linux', '.keystore'),
                                  ('Xbox', self.xbox, 'backup.keystore')):
            with self.subTest(alvo=alvo):
                self.gravar(pasta / 'extras' / nome, b'apenas teste')
                with self.assertRaisesRegex(ValueError, 'assinatura'):
                    validar.validar(self.raiz, alvo)

    def test_filtro_existente_so_vale_fora_de_arquivos_compactados(self):
        self.desktop('Windows')
        self.desktop('Linux')
        self.gravar_zip(self.appx, self.criar_xbox())
        for nome in ('temporario.pfx', 'temporario.p12'):
            for alvo, pasta in (('Windows', self.raiz / 'Windows'), ('Xbox', self.xbox)):
                self.gravar(pasta / nome, b'apenas teste')
                validar.validar(self.raiz, alvo)
            arquivo = self.raiz / 'Linux' / nome
            self.gravar(arquivo, b'apenas teste')
            with self.assertRaisesRegex(ValueError, 'assinatura'):
                validar.validar(self.raiz, 'Linux')
            arquivo.unlink()

    def test_recusa_chave_embutida_dentro_do_pacote(self):
        for alvo, arquivo, dados, nome in (
            ('Android', self.apk, self.criar_android(), 'assets/segredo.KEYSTORE'),
            ('Xbox', self.appx, self.criar_xbox(), 'Data/assinatura%2Epfx'),
        ):
            with self.subTest(alvo=alvo):
                dados[nome] = b'apenas teste'
                self.gravar_zip(arquivo, dados)
                with self.assertRaisesRegex(ValueError, 'assinatura'):
                    validar.validar(self.raiz, alvo)

    @unittest.skipIf(sys.platform == 'win32', 'Link sem privilégio em runner Unix')
    def test_recusa_link_para_fora_da_pasta_de_upload(self):
        self.desktop('Windows')
        self.gravar_zip(self.appx, self.criar_xbox())
        self.gravar(self.raiz / 'fora.txt')
        for alvo, pasta in (('Windows', self.raiz / 'Windows'), ('Xbox', self.xbox)):
            with self.subTest(alvo=alvo):
                (pasta / 'atalho').symlink_to(self.raiz / 'fora.txt')
                with self.assertRaisesRegex(ValueError, 'links'):
                    validar.validar(self.raiz, alvo)

    def test_marcador_de_juncao_ntfs_bloqueia_descida(self):
        juncao = SimpleNamespace(st_mode=stat.S_IFDIR, st_file_attributes=stat.FILE_ATTRIBUTE_REPARSE_POINT)
        with patch.object(Path, 'lstat', return_value=juncao), patch.object(Path, 'iterdir') as listar:
            with self.assertRaisesRegex(ValueError, 'junções'):
                validar.conferir_pasta(self.xbox)
            listar.assert_not_called()

    def test_android_zip_qualquer(self):
        self.gravar_zip(self.apk, {'nota.txt': b'arquivo qualquer'})
        with self.assertRaisesRegex(ValueError, 'AndroidManifest.xml'):
            validar.validar(self.raiz, 'Android')

    def test_android_sem_runtime(self):
        conteudo = self.criar_android()
        del conteudo['lib/arm64-v8a/libil2cpp.so']
        self.gravar_zip(self.apk, conteudo)
        with self.assertRaisesRegex(ValueError, 'libil2cpp'):
            validar.validar(self.raiz, 'Android')

    def test_android_abi_incorreta(self):
        conteudo = self.criar_android()
        conteudo['lib/arm64-v8a/libunity.so'] = elf()
        self.gravar_zip(self.apk, conteudo)
        with self.assertRaisesRegex(ValueError, 'ARM64'):
            validar.validar(self.raiz, 'Android')

    def test_xbox_nao_confundir_com_dependencia(self):
        self.criar_xbox()
        with self.assertRaisesRegex(ValueError, 'Dependencies'):
            validar.validar(self.raiz, 'Xbox')

    def test_xbox_certificado_publico(self):
        self.gravar_zip(self.appx, self.criar_xbox())
        (self.xbox / 'CostaLivre2-Test.cer').unlink()
        with self.assertRaisesRegex(ValueError, 'CostaLivre2-Test.cer'):
            validar.validar(self.raiz, 'Xbox')

    def test_xbox_manifesto(self):
        for texto in (b'CostaLivre2', b'x64'):
            dados = self.criar_xbox()
            dados['AppxManifest.xml'] = dados['AppxManifest.xml'].replace(texto, b'outro')
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, 'Identidade'):
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_sem_assinatura_ou_exe(self):
        for nome in ('AppxSignature.p7x', 'Costa Livre 2.exe'):
            dados = self.criar_xbox()
            del dados[nome]
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, nome):
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_caminho_codificado_pelo_makeappx(self):
        # O manifesto e o mapa de blocos mantêm espaços, o ZIP usa URIs.
        for caminho, chave in (
            (b'Costa Livre 2.exe', 'Costa%20Livre%202.exe'),
            ('Binários\\Costa Livre 2+QA.exe'.encode(), 'Bin%C3%A1rios/Costa%20Livre%202+QA.exe'),
            (b'Costa%20Livre.exe', 'Costa%2520Livre.exe'),
        ):
            with self.subTest(chave=chave):
                dados = self.criar_xbox()
                dados['AppxManifest.xml'] = dados['AppxManifest.xml'].replace(b'Costa Livre 2.exe', caminho)
                dados[chave] = dados.pop('Costa Livre 2.exe')
                self.gravar_zip(self.appx, dados)
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_executavel_codificado_ainda_precisa_ser_pe_x64(self):
        for conteudo, motivo in ((b'', 'vazia'), (PE[:-2] + b'\x4c\x01', 'x64')):
            dados = self.criar_xbox()
            del dados['Costa Livre 2.exe']
            dados['Costa%20Livre%202.exe'] = conteudo
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, motivo):
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_nao_aceita_alias_ambiguo(self):
        for alias in ('Costa%20Livre%202.exe', 'COSTA%20LIVRE%202.EXE'):
            dados = self.criar_xbox()
            dados[alias] = PE
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, 'duplicada'):
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_nao_aceita_caminho_ambiguo_ou_fora_do_pacote(self):
        for chave in ('%2e%2e/Jogo.exe', '/Jogo.exe', 'C:/Jogo.exe', 'bin%2FJogo.exe',
                      'bin%5cJogo.exe', 'Jogo%00.exe', 'bin//Jogo.exe'):
            with self.subTest(chave=chave):
                dados = self.criar_xbox()
                dados[chave] = PE
                self.gravar_zip(self.appx, dados)
                with self.assertRaisesRegex(ValueError, 'Caminho'):
                    validar.validar(self.raiz, 'Xbox')

    def test_xbox_nao_procura_executavel_parecido(self):
        for chave in ('bin/Costa%20Livre%202.exe', 'Costa+Livre+2.exe', 'Costa%2520Livre%25202.exe'):
            dados = self.criar_xbox()
            dados[chave] = dados.pop('Costa Livre 2.exe')
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, 'ausente'):
                validar.validar(self.raiz, 'Xbox')

    def test_android_nao_decodifica_uri_appx(self):
        dados = self.criar_android()
        dados['classes%2Edex'] = dados.pop('classes.dex')
        self.gravar_zip(self.apk, dados)
        with self.assertRaisesRegex(ValueError, 'classes.dex'):
            validar.validar(self.raiz, 'Android')

    def test_xbox_dois_pacotes(self):
        self.gravar_zip(self.appx, self.criar_xbox())
        self.gravar_zip(self.xbox / 'Outro.appx', self.criar_xbox())
        with self.assertRaisesRegex(ValueError, 'exatamente'):
            validar.validar(self.raiz, 'Xbox')


if __name__ == '__main__':
    unittest.main()
