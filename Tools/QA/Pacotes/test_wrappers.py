"""Confere a escolha do executável. Não chama o Editor nem produz uma build."""
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


@unittest.skipUnless(sys.platform.startswith("linux"), "Wrappers Bash para Linux")
class EditorLocal(unittest.TestCase):
    def test_editor_informado_e_resolvido_antes_de_trocar_de_diretorio(self):
        repo = Path(__file__).resolve().parents[3]
        with tempfile.TemporaryDirectory(prefix="Teste Costa ") as tmp:
            fora = Path(tmp)
            projeto = fora / "Jogo"
            relativo = Path("Editor local/Unity")
            for raiz, marca in ((fora, "escolhido"), (projeto, "incorreto")):
                editor = raiz / relativo
                editor.parent.mkdir(parents=True)
                # Interromper aqui: o teste verifica só qual executável recebeu a chamada.
                editor.write_text(f'#!/bin/sh\necho "{marca}" > "$REGISTRO"\nexit 17\n')
                editor.chmod(0o700)
            shutil.copyfile(repo / "build_common.sh", projeto / "build_common.sh")
            for alvo in ("linux", "android", "windows"):
                script = f"build_{alvo}.sh"
                shutil.copyfile(repo / script, projeto / script)
                for caminho in (relativo, fora / relativo):
                    with self.subTest(alvo=alvo, caminho=caminho):
                        registro = fora / f"chamada-{alvo}-{caminho.is_absolute()}"
                        env = dict(PATH=os.defpath, HOME=tmp, UNITY_EXE=str(caminho), REGISTRO=str(registro))
                        resultado = subprocess.run(["bash", str(projeto / script)], cwd=fora, env=env,
                                                   capture_output=True, timeout=10)
                        self.assertNotEqual(resultado.returncode, 0)
                        self.assertEqual(registro.read_text().strip(), "escolhido")
