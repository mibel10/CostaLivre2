"""Corrupções controladas em cópia privada dos arquivos essenciais."""
import shutil
import tempfile
import unittest
from pathlib import Path

from auditar import auditar, RAIZ, INICIAL


class Cenas(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.raiz = Path(temp.name)
        for nome in (INICIAL, INICIAL + ".meta", "Packages/manifest.json", "Packages/packages-lock.json",
                     "ProjectSettings/ProjectVersion.txt", "ProjectSettings/EditorBuildSettings.asset",
                     "Assets/HarborPrototype/HarborRun.cs.meta", "Assets/InputSystem_Actions.inputactions",
                     "Assets/InputSystem_Actions.inputactions.meta"):
            destino = self.raiz / nome
            destino.parent.mkdir(exist_ok=True, parents=True)
            shutil.copyfile(RAIZ / nome, destino)
        auditar(self.raiz)

    def alterar(self, arquivo, campo, valor, erro):
        local = self.raiz / arquivo
        texto = local.read_text(encoding="utf-8")
        self.assertIn(campo, texto)
        local.write_text(texto.replace(campo, valor, 1), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, erro):
            auditar(self.raiz)

    def test_guid_cena(self):
        self.alterar(INICIAL + ".meta", "guid: ", "guid: " + "1" * 32 + "\n# ", "GUID/caminho")

    def test_controlador(self):
        self.alterar("Assets/HarborPrototype/HarborRun.cs.meta", "guid: ", "guid: " + "2" * 32 + "\n# ", "controlador")

    def test_cena_desabilitada(self):
        self.alterar("ProjectSettings/EditorBuildSettings.asset", "- enabled: 1", "- enabled: 0", "primeira cena")

    def test_camera_nula(self):
        self.alterar(INICIAL, "followCamera: {fileID: ", "followCamera: {fileID: 0}\n  # ", "followCamera")

    def test_objeto_inexistente(self):
        self.alterar(INICIAL, "sun: {fileID: ", "sun: {fileID: 987654321000", "fileIDs locais")

    def test_controles(self):
        self.alterar("Assets/InputSystem_Actions.inputactions", '"Sprint"', '"Corrida"', "Player/actions")

    def test_pacote(self):
        self.alterar("Packages/manifest.json", '"com.unity.inputsystem"', '"pacote.ausente"', "lockfile")


if __name__ == "__main__":
    unittest.main()
