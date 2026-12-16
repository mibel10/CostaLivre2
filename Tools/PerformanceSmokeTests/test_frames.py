from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
try:
    from PIL import Image, PngImagePlugin
except ModuleNotFoundError as erro:
    if erro.name != "PIL":
        raise
    Image = PngImagePlugin = None

from validar_frames import comparar


@unittest.skipIf(Image is None, "Pillow só é necessário para testes de PNG")
class Capturas(unittest.TestCase):
    def setUp(self):
        self.temp = TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.a = Path(self.temp.name) / "a.png"
        self.b = Path(self.temp.name) / "b.png"
        self.quadro = Image.new("RGBA", (11, 8), (8, 19, 34, 255))
        self.quadro.save(self.a)

    def test_mesmos_pixels_em_compressao_diferente(self):
        self.quadro.save(self.b, compress_level=0)
        r = comparar(self.a, self.b)
        self.assertTrue(r["iguais"])
        self.assertEqual(r["erroMaximoPorCanalRGBA"], [0]*4)
        self.assertIsNone(r["regiaoDiferenteXYXY"])

    def test_conta_alpha_e_cor_apenas_uma_vez_por_pixel(self):
        self.quadro.putpixel((3,2),(5,21,35,253))
        self.quadro.putpixel((5,6),(8,19,34,253))
        self.quadro.save(self.b)
        r = comparar(self.a,self.b)
        self.assertFalse(r["iguais"])
        self.assertEqual(r["pixelsDiferentes"],2)
        self.assertEqual(r["erroMaximoPorCanalRGBA"],[3,2,1,2])
        self.assertEqual(r["regiaoDiferenteXYXY"],(3,2,6,7))

    def test_recusa_resolucao_diferente(self):
        self.quadro.resize((12,8)).save(self.b)
        with self.assertRaisesRegex(ValueError,"resoluções"):
            comparar(self.a,self.b)

    def test_recusa_outro_perfil_embutido(self):
        info = PngImagePlugin.PngInfo()
        info.add(b"sRGB", b"\x00")
        self.quadro.save(self.b,pnginfo=info)
        with self.assertRaisesRegex(ValueError,"perfil"):
            comparar(self.a,self.b)

    def test_recusa_captura_jpeg_mas_aceita_rgb_sem_alpha(self):
        a = self.quadro.convert("RGB")
        a.save(self.b)
        self.assertTrue(comparar(self.a,self.b)["iguais"])
        a.save(self.b,format="JPEG")
        with self.assertRaisesRegex(ValueError,"PNGs"):
            comparar(self.a,self.b)


if __name__ == "__main__":
    unittest.main()
