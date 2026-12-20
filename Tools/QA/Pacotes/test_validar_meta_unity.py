from pathlib import Path
import tempfile
import unittest

from validar_meta_unity import verificar


class UnityMeta(unittest.TestCase):
    def test_guid(self):
        with tempfile.TemporaryDirectory() as temp:
            raiz = Path(temp)
            certo = raiz / "Exemplo.cs.meta"
            outro = raiz / "Outro.cs.meta"
            guid = "a123456789012345678901234567890b"
            assert len(guid) == 32
            certo.write_text(f"fileFormatVersion: 2\nguid: {guid}\n")
            self.assertEqual(verificar(raiz), (1, []))
            for invalido in (guid[:30], guid + "0", "X" + guid[1:], "", guid + "\nguid: ruim"):
                with self.subTest(invalido=invalido):
                    outro.write_text(f"fileFormatVersion: 2\nguid: {invalido}\n")
                    self.assertIn("32 dígitos", verificar(raiz)[1][0])
            outro.write_text(f"fileFormatVersion: 2\nguid: {guid.upper()}\n")
            self.assertIn("duplicado", verificar(raiz)[1][0])

    def test_raiz_vazia(self):
        with tempfile.TemporaryDirectory() as temp:
            self.assertIn("nenhum", verificar(Path(temp))[1][0])
