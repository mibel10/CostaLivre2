"""Verificações do atlas utilizado na fachada da cidade, sem abrir Unity."""
import math
import unittest

from PIL import ImageChops

from gerar_vitrines import ARQUIVO, ROOT, atlas
from PIL import Image


class Vitrines(unittest.TestCase):
    def test_reproducao_e_tres_lojas(self):
        img = Image.open(ARQUIVO)
        self.assertEqual((img.size, img.mode), ((512,512), 'RGBA'))
        self.assertEqual(img.tobytes(), atlas().tobytes())
        quadros = [img.crop((c*128+4,4,c*128+124,124)) for c in range(3)]
        for c in range(3):
            self.assertNotEqual(quadros[c].tobytes(), quadros[(c+1)%3].tobytes())

    def test_camadas_e_margem(self):
        img = Image.open(ARQUIVO)
        for c in range(3):
            x = c*128
            for y in (0,128,256):
                self.assertEqual(img.getpixel((x,y+60)), img.getpixel((x+4,y+60)))
                self.assertEqual(img.getpixel((x+127,y+60)), img.getpixel((x+123,y+60)))
            props = img.crop((x+4,132,x+124,252))
            fundo = img.crop((x+4,260,x+124,380))
            combinado = img.crop((x+4,4,x+124,124))
            self.assertEqual(props.getchannel('A').getextrema(), (0,255))
            self.assertEqual(fundo.getchannel('A').getextrema(), (255,255))
            self.assertNotEqual(ImageChops.difference(fundo, combinado).convert('RGB').getbbox(), None)

    def test_paralaxe_limitada_ao_vao(self):
        n = 0
        for dx in (-2.2,-.3,0,.3,2.2):
            for dy in (-2.2,-.3,0,.3,2.2):
                for x in (.001,.2,.5,.8,.999):
                    for y in (.001,.2,.5,.8,.999):
                        dirx,diry = dx*.52,dy*.70
                        t = min(1, ((1-x) if dirx >= 0 else x) / max(abs(dirx),.001),
                                   ((1-y) if diry >= 0 else y) / max(abs(diry),.001))
                        self.assertTrue(math.isfinite(t) and 0 <= t <= 1)
                        self.assertTrue(-1e-6 <= x+dirx*t <= 1+1e-6)
                        self.assertTrue(-1e-6 <= y+diry*t <= 1+1e-6)
                        if t >= .31:
                            self.assertTrue(0 <= x+dirx*.31 <= 1)
                            self.assertTrue(0 <= y+diry*.31 <= 1)
                        n += 1
        self.assertEqual(n, 625)

    def test_integracao_sem_objetos_adicionais(self):
        pasta = ROOT / 'Assets/HarborPrototype'
        cidade = (pasta / 'CostaCity.cs').read_text()
        fachada = (pasta / 'HarborBlockout.cs').read_text()
        shader = (pasta / 'Resources/Harbor/CostaJanelaDistante.shader').read_text()
        self.assertIn('Glass, perfilComercial: district == 2 ? 2 : district == 1 ? 1 : 0', cidade)
        self.assertIn('Resources.Load<Texture2D>("Harbor/CostaVitrines")', fachada)
        self.assertIn('room = VitrineAtlas(uvSala, coluna, 3).rgb;', shader)
        self.assertIn('VitrineAtlas(fundoUV, coluna, 1)', shader)
        self.assertIn('VitrineAtlas(pertoUV, coluna, 2)', shader)
        self.assertNotIn('_CameraOpaqueTexture', shader)
        self.assertNotIn('_CameraDepthTexture', shader)


if __name__ == '__main__':
    unittest.main()
