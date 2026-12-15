"""Contratos dos atalhos de água: matemática de referência em CPU, não um render."""
from itertools import product
from math import sin
from pathlib import Path
import re
import unittest


PASTA = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
MAR = (PASTA / 'CoastalWater.shader').read_text(encoding='utf-8-sig')
POCA = (PASTA / 'CoastalPuddle.shader').read_text(encoding='utf-8-sig')


def curva(a, b, valor):
    t = max(0., min(1., (valor - a) / (b - a)))
    return t * t * (3. - 2. * t)


class Agua(unittest.TestCase):
    def test_corte_na_praia(self):
        corte = float(re.search(r'bool praia = abs\(d\) < ([0-9.]+)', MAR)[1])
        # Limites globais para seno em [-1,1], chuva e rise em [0,1].
        self.assertGreater(corte, max(5.8, .43 + .75 + .29 + 1.34 + 1.20, 2.65 + .47 + .44 + .25))
        self.assertIn('UNITY_BRANCH if (praia || reflexoDoCais)', MAR)
        self.assertIn('orla != 0.0h && _Coast.w != 0.0', MAR)
        self.assertLess(MAR.index('faixa = smoothstep'), MAR.index('UNITY_BRANCH if (praia)'))
        self.assertLess(MAR.index('UNITY_BRANCH if (praia)'), MAR.index('float quebra ='))
        # Mantém o reflexo sobre a água no cais mesmo além do corte da espuma.
        reflexos = 0
        for d, z, t, chuva in product((-40, -corte, corte, 6.01, 9, 18.99, 19, 100),
                                      (0, 203, 205, 208, 244, 322, 324, 327), range(32), (0, .5, 1)):
            pulso = sin(z * .49 - t * 1.37 + sin(z * .127) * 1.53)
            quebra = pulso * (.43 + chuva * .75) + sin(z * .24 + t * .61) * .29
            subida = (t * (.25 + chuva * .17) + z * .042 + .08 * pulso) % 1.
            linha = 2.65 - subida * 1.90 + pulso * .47
            self.assertEqual(1 - curva(.15, 5.8, abs(d)), 0)
            self.assertEqual(1 - curva(.10, 1.34 + chuva * 1.20, abs(d - quebra)), 0)
            self.assertEqual(1 - curva(.09, .44 + subida * .25, abs(d - linha)), 0)
            orla = (1 - curva(0, 19, d)) * curva(203, 208, z) * (1 - curva(322, 327, z))
            if orla and d > corte and sin(z * 1.16 + d * 2.47 + pulso * 1.1) > .89:
                reflexos += 1
        self.assertGreater(reflexos, 0)

    def test_poca_sem_contribuicao(self):
        self.assertIn('Blend SrcAlpha OneMinusSrcAlpha', POCA)
        self.assertIn('ZWrite Off', POCA)
        self.assertIn('if (mascara == 0.0h || _Molhado == 0.0h)', POCA)
        self.assertIn('mascara * _Molhado * (0.44h + fresnel * 0.49h)', POCA)
        saida = POCA.index('return half4(0, 0, 0, 0)')
        self.assertLess(POCA.index('fwidth(p)'), saida)
        self.assertLess(saida, POCA.index('float2 onda = Onda('))
        self.assertLess(saida, POCA.index('GlossyEnvironmentReflection('))
        for molhado in (0, .1, .5, 1):
            invisiveis = 0
            for i, j in product(range(-32, 33), repeat=2):
                x, y = i / 32, j / 32
                borda = x*x + y*y + sin(x*19 + y*9)*.055 + sin(y*23 - x*6)*.035
                mascara = 1 - curva(.46 + molhado*.24, .68 + molhado*.27, borda)
                if mascara == 0 or molhado == 0:
                    invisiveis += 1
                    for fresnel in (0, .5, 1):
                        alfa = mascara * molhado * (.44 + fresnel * .49)
                        self.assertEqual(.78 * alfa + .23 * (1 - alfa), .23)
            self.assertGreater(invisiveis, 0)
            if molhado:
                self.assertLess(invisiveis, 65*65)


if __name__ == '__main__':
    unittest.main()
