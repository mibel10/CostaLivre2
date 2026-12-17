"""Continuidade geométrica do filtro das estrelas, sem executar Unity."""
from itertools import product
from pathlib import Path
import unittest

SHADER = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor/CoastalSky.shader'


def estrela(x, y, cx, cy, pixel, limitar):
    raio2 = (.056 + .55 * pixel) ** 2
    distancia2 = (x - cx) ** 2 + (y - cy) ** 2
    if limitar:
        folga = .5 - max(abs(x - .5), abs(y - .5))
        distancia2 = max(distancia2, raio2 - 1.6 * folga)
    t = min(1., distancia2 / raio2)
    return 1. - t * t * (3. - 2. * t)


class Estrelas(unittest.TestCase):
    def test_fonte_preserva_posicao_densidade_e_pico(self):
        fonte = SHADER.read_text(encoding='utf-8')
        fn = fonte.split('float Estrelas(float3 ray)', 1)[1].split('float4 Fragment', 1)[0]
        self.assertIn('lerp(float2(.23,.23), float2(.77,.77), h.xy)', fn)
        self.assertIn('smoothstep(.928, 1.0, h.z) * (.0031 / raio2)', fn)
        self.assertIn('max(dot(r,r), raio2 - 1.6 * folga)', fn)

    def test_fronteira_e_pico(self):
        centros = (.23, .27, .5, .73, .77)
        self.assertGreater(estrela(0., .23, .23, .23, .5, False), .4)
        for cx, cy, pixel in product(centros, centros, (.04, .31, .4, .5)):
            self.assertEqual(estrela(cx, cy, cx, cy, pixel, True), 1.)
            for i in range(21):
                t = i / 20
                for a, b in ((0., t), (1., t), (t, 0.), (t, 1.)):
                    self.assertEqual(estrela(a, b, cx, cy, pixel, True), 0.)

    def test_so_atenua_e_preserva_estrelas_pequenas(self):
        for x, y, cx, cy in product((0., .02, .1, .21, .23, .5, .76, .9, .98, 1.),
                                    (0., .08, .2, .5, .75, .98, 1.),
                                    (.23, .36, .55, .77), (.23, .5, .77)):
            original = estrela(x, y, cx, cy, .5, False)
            nova = estrela(x, y, cx, cy, .5, True)
            self.assertLessEqual(nova, original)
            if .052 <= x <= .948 and .052 <= y <= .948:
                self.assertEqual(nova, original)
            self.assertEqual(estrela(x, y, cx, cy, .31, True),
                             estrela(x, y, cx, cy, .31, False))


if __name__ == '__main__':
    unittest.main()
