"""Fixtures estruturais. Não são jogadores Unity, instaladores nem assinaturas reais."""
import os
import shutil
import stat
import struct
import subprocess
import sys
import tarfile
import tempfile
import unittest
from pathlib import Path
from textwrap import dedent
from types import SimpleNamespace
from unittest.mock import patch
from zipfile import ZipFile

import validar
import higienizar_desktop


def elf(arm=False):
    cab = bytearray(64)
    cab[:6] = b'\x7fELF\x02\x01'
    cab[18:20] = b'\xb7\0' if arm else b'\x3e\0'
    return bytes(cab)


PE = b'MZ' + bytes(58) + (64).to_bytes(4, "little") + b'PE\0\0\x64\x86'


def dll_pe(maquina=0x8664, flags=0x2002):
    cab = bytearray(256)
    cab[:64] = PE[:64]
    struct.pack_into("<4sH14xHHH", cab, 64, b"PE\0\0", maquina, 112, flags, 0x20B)
    return bytes(cab)


METADATA = b'\xaf\x1b\xb1\xfa' + bytes(36)
DEPENDENCY = (b'<Dependencies><TargetDeviceFamily Name="Windows.Universal"/>'
              b'<PackageDependency Name="Microsoft.VCLibs.140.00" Publisher="CN=Microsoft"'
              b' MinVersion="14.0.33519.0"/></Dependencies>')
UNITY_REG = (b'<Extensions><Extension Category="windows.activatableClass.inProcessServer">'
             b'<InProcessServer><Path>UnityPlayer.dll</Path>'
             b'<ActivatableClass ActivatableClassId="UnityPlayer.AppCallbacks" ThreadingModel="both"/>'
             b'</InProcessServer></Extension></Extensions>')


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
        self.gravar(pasta / 'CostaLivre2_Data/Managed/Assembly-CSharp.dll', PE)
        self.gravar(pasta / ('MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll' if win else
                             'CostaLivre2_Data/MonoBleedingEdge/x86_64/libmonobdwgc-2.0.so'),
                    PE if win else elf())

    def criar_android(self):
        return {'AndroidManifest.xml': b'x', 'classes.dex': b'y',
                'lib/arm64-v8a/libunity.so': elf(True), 'lib/arm64-v8a/libil2cpp.so': elf(True),
                'assets/bin/Data/globalgamemanagers': b'x',
                'assets/bin/Data/Managed/Metadata/global-metadata.dat': METADATA}

    def criar_framework(self, *, arquitetura='x64', versao='14.0.34000.0',
                        publicador='CN=Microsoft', framework='true'):
        self.framework = self.xbox / 'Dependencies/x64/VCLibs.appx'
        manifesto = (f'<Package><Identity Name="Microsoft.VCLibs.140.00"'
                     f' Publisher="{publicador}" ProcessorArchitecture="{arquitetura}" Version="{versao}"/>'
                     f'<Properties><Framework>{framework}</Framework></Properties></Package>').encode()
        self.gravar_zip(self.framework, {'AppxManifest.xml': manifesto, 'AppxSignature.p7x': b'teste',
                                         'AppxBlockMap.xml': b'blocos'})

    def criar_xbox(self):
        self.gravar(self.xbox / 'CostaLivre2-Test.cer')
        self.criar_framework()
        return {'AppxBlockMap.xml': b'blocos', 'AppxSignature.p7x': b'teste',
                'AppxManifest.xml': b'<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10">'
                b'<Identity Name="CostaLivre2" ProcessorArchitecture="x64"/>'
                b'<Applications><Application Executable="Costa Livre 2.exe"/></Applications>'
                + DEPENDENCY + UNITY_REG + b'</Package>',
                'Costa Livre 2.exe': PE, 'UnityPlayer.dll': dll_pe(),
                'GameAssembly.dll': dll_pe(), 'baselib.dll': dll_pe(),
                'Data/globalgamemanagers': b'x', 'Data/il2cpp_data/Metadata/global-metadata.dat': METADATA}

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

    def test_desktop_sem_runtime_ou_assembly(self):
        for alvo, biblioteca in (('Windows', 'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll'),
                                 ('Linux', 'CostaLivre2_Data/MonoBleedingEdge/x86_64/libmonobdwgc-2.0.so')):
            for rel in (biblioteca, 'CostaLivre2_Data/Managed/Assembly-CSharp.dll'):
                with self.subTest(alvo=alvo, rel=rel):
                    self.desktop(alvo)
                    (self.raiz / alvo / rel).unlink()
                    with self.assertRaisesRegex(ValueError, Path(rel).name):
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

    @unittest.skipUnless(sys.platform.startswith('linux'), 'Etapa Bash do GitHub Actions Linux')
    def test_higiene_exclui_apenas_sobras_reconhecidas(self):
        for alvo in ('Windows', 'Linux'):
            with self.subTest(alvo=alvo):
                self.desktop(alvo)
                origem = self.raiz / alvo
                streaming = Path('CostaLivre2_Data/StreamingAssets')
                manter = {
                    streaming / 'CL2-HD/textures/orla_asfalto_albedo.png': b'textura HD',
                    streaming / 'CL2-ULTRA/manifest.txt': b'manifesto Ultra',
                    streaming / 'costa-font-notice.txt': b'aviso',
                    streaming / 'costa-launcher-join-v1.txt': b'integracao',
                    Path('CostaLivre2_Data/Resources/unity_builtin_extra'): b'motor',
                    Path('CostaLivre2_Data/Managed/UnityEngine.CoreModule.dll'): b'biblioteca',
                    Path('CostaLivre2_Data/Plugins/x86_64/burst.dll'): b'plugin',
                    Path('Tools/runtime-sdk.dat'): b'dado de um modulo',
                    Path('Licenses/LICENSE.txt'): b'licenca',
                }
                remover = {
                    Path(higienizar_desktop.DEBUG_UNITY[0]) / 'Assembly-CSharp.cpp': b'fonte',
                    Path(higienizar_desktop.DEBUG_UNITY[1]) / 'map.pdb': b'simbolos',
                    **{streaming / m: b'checkout' for m in higienizar_desktop.MARCADORES},
                    streaming / 'Tools/QA/dub.txt': b'teste',
                }
                for p, dados in (manter | remover).items():
                    self.gravar(origem / p, dados)
                staging = self.raiz / f'Staging-{alvo}'
                shutil.copytree(origem, staging)
                pasta_reservada = staging / higienizar_desktop.DEBUG_UNITY[0]
                pasta_reservada.chmod(0o555)
                saida = subprocess.run([sys.executable, '-B', higienizar_desktop.__file__, alvo, str(staging)],
                                       text=True, capture_output=True, timeout=20)
                self.assertEqual(saida.returncode, 0, saida.stderr)
                self.assertIn(f"{sum(map(len, remover.values()))} bytes removidos.", saida.stdout)
                for p, dados in manter.items():
                    self.assertEqual((staging / p).read_bytes(), dados)
                for p, dados in remover.items():
                    self.assertFalse((staging / p).exists(), p)
                    self.assertEqual((origem / p).read_bytes(), dados)
                validar.desktop(staging, alvo)
                self.assertEqual(higienizar_desktop.limpar(staging, alvo), [])

    @unittest.skipIf(sys.platform == 'win32', 'Link sem privilégio em runner Unix')
    def test_higiene_nao_segue_link_nem_apaga_alvo_externo(self):
        self.desktop('Linux')
        pasta = self.raiz / 'Linux'
        externo = self.raiz / 'Externo'
        self.gravar(externo / 'fixture.bin', b'original')
        (pasta / higienizar_desktop.DEBUG_UNITY[0]).symlink_to(externo, target_is_directory=True)
        with self.assertRaisesRegex(ValueError, 'link'):
            higienizar_desktop.limpar(pasta, 'Linux')
        self.assertEqual((externo / 'fixture.bin').read_bytes(), b'original')

    def test_workflow_linux_empacota_builds_sem_escrita(self):
        if os.geteuid() == 0:
            self.skipTest('A reprodução de permissão exige usuário sem privilégios')
        self.desktop('Linux')
        builds = self.raiz / 'Builds'
        builds.mkdir()
        (self.raiz / 'Linux').rename(builds / 'Linux')
        player = builds / 'Linux'
        sobra = Path(higienizar_desktop.DEBUG_UNITY[1]) / 'debug.txt'
        self.gravar(player / sobra, b'nao distribuir')
        builds.chmod(0o555)
        player.chmod(0o555)
        self.addCleanup(builds.chmod, 0o755)
        self.addCleanup(player.chmod, 0o755)
        self.assertFalse(os.access(builds, os.W_OK))
        temporario = self.raiz / 'Temporários do runner'
        temporario.mkdir()
        saida = self.raiz / 'output'
        repo = Path(validar.__file__).resolve().parents[3]
        workflow = (repo / '.github/workflows/build.yml').read_text()
        bloco = workflow.split('id: package\n', 1)[1].split('      - name:', 1)[0]
        etapa = dedent(bloco.split('run: |\n', 1)[1])
        verificador = self.raiz / 'Tools/QA/Pacotes/validar.py'
        verificador.parent.mkdir(parents=True)
        shutil.copyfile(validar.__file__, verificador)
        shutil.copyfile(higienizar_desktop.__file__, verificador.with_name('higienizar_desktop.py'))
        # Os ZIPs reais e a recompressão têm validação própria. Aqui simulamos
        # só essa fronteira e executamos o Bash, o filtro e o tar reais.
        script_pacotes = verificador.with_name('incluir-graficos-desktop.py')
        script_pacotes.write_text(dedent('''
            import shutil, sys
            from pathlib import Path
            if sys.argv[1] == "url":
                print("https://example.invalid/" + sys.argv[2])
            else:
                args = [a for a in sys.argv[2:] if not a.startswith("--")]
                _, origem, destino, hd, ultra = args
                assert Path(hd).read_bytes() == Path(ultra).read_bytes() == b"fixture"
                shutil.copytree(origem, destino)
                dados = Path(destino) / "CostaLivre2_Data/StreamingAssets"
                for grupo in ("CL2-HD", "CL2-ULTRA"):
                    (dados / grupo).mkdir(parents=True)
                    (dados / grupo / "manifest.txt").write_bytes(b"fixture")
        '''))
        bin_sim = self.raiz / 'bin-sim'
        bin_sim.mkdir()
        curl = bin_sim / 'curl'
        curl.write_text('#!/usr/bin/env bash\nwhile [[ "$1" != --output ]]; do shift; done\nprintf fixture >"$2"\n')
        curl.chmod(0o700)
        env = dict(os.environ, PLATFORM='Linux', RUNNER_TEMP=str(temporario), GITHUB_OUTPUT=str(saida),
                   PATH=str(bin_sim) + os.pathsep + os.environ['PATH'])
        args = ['bash', '-e', '-o', 'pipefail', '-c', etapa]
        ok = subprocess.run(args, cwd=self.raiz, env=env, text=True, capture_output=True, timeout=20)
        self.assertEqual(ok.returncode, 0, ok.stderr)
        pacote = Path(saida.read_text().strip().removeprefix('path='))
        self.assertEqual(pacote.name, 'CostaLivre2-Linux.tar.gz')
        self.assertEqual(pacote.parent.parent, temporario)
        self.assertFalse((builds / pacote.name).exists())
        with tarfile.open(pacote, 'r:gz') as tar:
            exe = tar.getmember('./CostaLivre2.x86_64')
            self.assertTrue(exe.mode & 0o111)
            self.assertEqual(tar.extractfile(exe).read(), elf())
            self.assertEqual(tar.extractfile('./UnityPlayer.so').read(), elf())
            self.assertEqual(tar.extractfile('./CostaLivre2_Data/globalgamemanagers').read(), b'x')

            self.assertEqual(tar.extractfile('./CostaLivre2_Data/StreamingAssets/CL2-HD/manifest.txt').read(), b'fixture')
            self.assertEqual(tar.extractfile('./CostaLivre2_Data/StreamingAssets/CL2-ULTRA/manifest.txt').read(), b'fixture')
            self.assertNotIn('./' + sobra.as_posix(), tar.getnames())
        self.assertEqual((player / sobra).read_bytes(), b'nao distribuir')
        self.assertFalse(os.access(player, os.W_OK))

        # Se o destino não existe, o workflow deve falhar sem publicar caminho.
        saida.unlink()
        erro = subprocess.run(args, cwd=self.raiz, env=dict(env, RUNNER_TEMP=str(temporario / 'inexistente')),
                              text=True, capture_output=True, timeout=20)
        self.assertNotEqual(erro.returncode, 0, erro.stdout)
        self.assertFalse(saida.exists())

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

    def test_android_dados_unity_obrigatorios(self):
        for nome in ('assets/bin/Data/globalgamemanagers',
                     'assets/bin/Data/Managed/Metadata/global-metadata.dat'):
            dados = self.criar_android()
            del dados[nome]
            self.gravar_zip(self.apk, dados)
            with self.assertRaisesRegex(ValueError, Path(nome).name):
                validar.validar(self.raiz, 'Android')

    def test_metadados_il2cpp_corrompidos(self):
        for alvo, arquivo, dados, nome in (
            ('Android', self.apk, self.criar_android(), 'assets/bin/Data/Managed/Metadata/global-metadata.dat'),
            ('Xbox', self.appx, self.criar_xbox(), 'Data/il2cpp_data/Metadata/global-metadata.dat'),
        ):
            dados[nome] = b'sem metadados'
            self.gravar_zip(arquivo, dados)
            with self.assertRaisesRegex(ValueError, 'Metadados IL2CPP inválidos'):
                validar.validar(self.raiz, alvo)

    def test_android_abi_incorreta(self):
        conteudo = self.criar_android()
        conteudo['lib/arm64-v8a/libunity.so'] = elf()
        self.gravar_zip(self.apk, conteudo)
        with self.assertRaisesRegex(ValueError, 'ARM64'):
            validar.validar(self.raiz, 'Android')

    def test_xbox_sem_dll_mesmo_com_metadados_winmd(self):
        dados = self.criar_xbox()
        dados['UnityPlayer.winmd'] = dados.pop('UnityPlayer.dll')
        self.gravar_zip(self.appx, dados)
        with self.assertRaisesRegex(ValueError, 'UnityPlayer.dll'):
            validar.validar(self.raiz, 'Xbox')

    def test_xbox_componentes_de_boot_obrigatorios(self):
        for nome in ('GameAssembly.dll', 'baselib.dll', 'Data/globalgamemanagers',
                     'Data/il2cpp_data/Metadata/global-metadata.dat'):
            with self.subTest(nome=nome):
                dados = self.criar_xbox()
                del dados[nome]
                self.gravar_zip(self.appx, dados)
                with self.assertRaisesRegex(ValueError, Path(nome).name):
                    validar.validar(self.raiz, 'Xbox')
        for nome in ('GameAssembly.dll', 'baselib.dll'):
            dados = self.criar_xbox()
            dados[nome] = dll_pe(0xaa64)
            self.gravar_zip(self.appx, dados)
            with self.assertRaisesRegex(ValueError, nome):
                validar.validar(self.raiz, 'Xbox')

    def test_xbox_dependencia_obrigatoria(self):
        self.gravar_zip(self.appx, self.criar_xbox())
        self.framework.unlink()
        with self.assertRaisesRegex(ValueError, 'VCLibs'):
            validar.validar(self.raiz, 'Xbox')
        for campos in ({'arquitetura': 'x86'}, {'versao': '14.0.7000.0'},
                       {'publicador': 'CN=Outro'}, {'framework': 'false'}):
            with self.subTest(campos=campos):
                self.criar_framework(**campos)
                with self.assertRaisesRegex(ValueError, 'VCLibs'):
                    validar.validar(self.raiz, 'Xbox')
        for campos in ({'arquitetura': 'neutral'}, {'versao': '14.0.33519.0'}):
            self.criar_framework(**campos)
            validar.validar(self.raiz, 'Xbox')

    def test_xbox_sem_dependencia_declarada(self):
        dados = self.criar_xbox()
        dados['AppxManifest.xml'] = dados['AppxManifest.xml'].replace(
            DEPENDENCY, b'<Dependencies><TargetDeviceFamily Name="Windows.Universal"/></Dependencies>')
        self.framework.unlink()
        self.gravar_zip(self.appx, dados)
        validar.validar(self.raiz, 'Xbox')

    def test_xbox_dll_nativa_x64_obrigatoria(self):
        for dll in (dll_pe(0xaa64), dll_pe(flags=2), b'vinte', PE, b''):
            with self.subTest(dll=dll[:8]):
                dados = self.criar_xbox()
                dados['UnityPlayer.dll'] = dll
                self.gravar_zip(self.appx, dados)
                with self.assertRaisesRegex(ValueError, 'UnityPlayer.dll'):
                    validar.validar(self.raiz, 'Xbox')

    def test_xbox_appcallbacks_deve_apontar_um_unico_player(self):
        for registro in (b'', UNITY_REG + UNITY_REG,
                         UNITY_REG.replace(b'<Path>UnityPlayer.dll</Path>', b'<Path>GameAssembly.dll</Path>'),
                         UNITY_REG.replace(b'InProcessServer>', b'OutOfProcessServer>'),
                         UNITY_REG.replace(b'windows.activatableClass.inProcessServer', b'outro')):
            with self.subTest(registro=registro):
                dados = self.criar_xbox()
                dados['AppxManifest.xml'] = dados['AppxManifest.xml'].replace(UNITY_REG, registro)
                self.gravar_zip(self.appx, dados)
                with self.assertRaisesRegex(ValueError, 'UnityPlayer.AppCallbacks'):
                    validar.validar(self.raiz, 'Xbox')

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
