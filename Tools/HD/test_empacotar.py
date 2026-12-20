import tempfile
import unittest
from pathlib import Path
from zipfile import ZipFile
from PIL import Image

from empacotar import IDS, MODES, VERSION, SIZE, empacotar, validar_mapa


class PacoteTests(unittest.TestCase):
    def test_estrutura_reprodutivel_e_fora_do_jogo_base(self):
        with tempfile.TemporaryDirectory() as tmp:
            raiz = Path(tmp)
            texturas = raiz / "texturas"
            texturas.mkdir()
            for tipo, modo in MODES.items():
                exemplo = raiz / f"{tipo}.png"
                Image.new(modo, SIZE).save(exemplo)
                for nome in IDS:
                    (texturas / f"{nome}_{tipo}.png").write_bytes(exemplo.read_bytes())
            destino = raiz / "HD.zip"
            qtd, um = empacotar(texturas, destino)
            self.assertEqual(24, qtd)
            with ZipFile(destino) as arquivo:
                self.assertIsNone(arquivo.testzip())
                self.assertEqual(26, len(arquivo.namelist()))
                self.assertEqual(VERSION, arquivo.read("CL2-HD/manifest.txt"))
                self.assertTrue(all(n.startswith("CL2-HD/textures/") for n in arquivo.namelist()[2:]))
            self.assertEqual(um, empacotar(texturas, destino)[1])
            faltante = texturas / f"{IDS[0]}_albedo.png"
            faltante.rename(texturas / "desconhecido.png")
            with self.assertRaisesRegex(ValueError, "ausentes.*desconhecido"):
                empacotar(texturas, destino)

    def test_png_malformado_tamanho_e_formato(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "bad.png"
            path.write_bytes(b"nao sou um png")
            with self.assertRaises(ValueError):
                validar_mapa(path, "albedo")
            Image.new("RGB", (32, 32)).save(path)
            with self.assertRaises(ValueError):
                validar_mapa(path, "albedo")
            Image.new("RGB", SIZE).save(path)
            with self.assertRaises(ValueError):
                validar_mapa(path, "mask")
            destino = Path(tmp) / "link.png"
            destino.symlink_to(path)
            with self.assertRaises(ValueError):
                validar_mapa(destino, "albedo")


if __name__ == "__main__":
    unittest.main()
