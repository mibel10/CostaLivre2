"""Invariantes algébricas do passe de contato, sem executar Unity."""
from itertools import product
from math import cos, pi, sin
from pathlib import Path
from struct import pack, unpack
import re
import unittest

SHADER = Path(__file__).resolve().parents[2] / (
    'Assets/HarborPrototype/Resources/Harbor/CostaSombrasContato.shader'
)
FONTE = SHADER.read_text(encoding='utf-8-sig')
PERFIS = [
    tuple(float(x.strip().rstrip('h')) for x in grupo.split(','))
    for grupo in re.findall(r'const half3 absorcao = half3\(([^)]+)\)', FONTE)
]


def peso(x, y, alfa):
    disco = max(0.0, 1.0 - (x * x + y * y))
    return min(1.0, max(0.0, disco * disco * alfa))


def iluminar(piso, extincao, opacidade):
    return tuple(cor * (1.0 - absorcao * opacidade) for cor, absorcao in zip(piso, extincao))


class SombrasContato(unittest.TestCase):
    def test_mesmo_passe_e_sem_escrever_profundidade(self):
        self.assertEqual(len(re.findall(r'^\s*Pass\s*$', FONTE, re.MULTILINE)), 1)
        self.assertIn('Blend Zero SrcColor', FONTE)
        self.assertIn('ColorMask RGB', FONTE)
        self.assertIn('ZWrite Off', FONTE)
        self.assertIn('"Queue"="Transparent-40"', FONTE)
        self.assertIn('1.0h - absorcao * opacidade', FONTE)
        self.assertIn('saturate(peso * peso * _CostaAlfa)', FONTE)

    def test_nao_clareia_em_linear_ou_gamma_mesmo_sob_sombra(self):
        tons = (0, .001, .012, .028, .105, .24, .63, 1, 2.4, 8)
        self.assertEqual(len(PERFIS), 2)
        for extincao in PERFIS:
            self.assertTrue(all(.65 < cor <= 1 for cor in extincao))
            for piso, opacidade in product(product(tons, repeat=3), (0, .015, .08, .27, .31, .65, 1)):
                com = iluminar(piso, extincao, opacidade)
                sobre = iluminar(com, extincao, opacidade)
                self.assertTrue(all(0 <= c <= b <= a for a, b, c in zip(piso, com, sobre)))

    def test_conservar_a_penumbra_e_o_meio_tom(self):
        self.assertIn('half peso = saturate(1.0 - dot(d, d));', FONTE)
        for extincao, ref in zip(PERFIS, (1.055 * .105 ** (1 / 2.4) - .055, .105)):
            original = tuple(ref * .69 + c * .31 for c in (.017, .021, .031))
            centro = iluminar((ref, ref, ref), extincao, .31)
            self.assertLess(max(abs(a-b) for a,b in zip(original, centro)), .0001)
            for grau in range(0, 360, 15):
                angulo = grau*pi/180
                antes = .31
                for i in range(1, 102):
                    f = peso(cos(angulo)*i*.01, sin(angulo)*i*.01, .31)
                    self.assertLessEqual(f, antes)
                    self.assertLess(antes-f, .006)
                    antes = f
                self.assertEqual(antes, 0)

    def test_transmissao_com_arredondamento_binary16(self):
        # Aproxima os intermediários em meia precisão, não um driver de GPU.
        def meia(x):
            return unpack('e', pack('e', x))[0]

        for perfil, alfa in product(PERFIS, (0, .27, .31, 1)):
            anterior = (1, 1, 1)
            for i in range(1025):
                disco = meia(i / 1024)
                opacidade = meia(meia(disco * disco) * meia(alfa))
                luz = tuple(meia(1 - meia(meia(c) * opacidade)) for c in perfil)
                self.assertTrue(all(0 <= c <= a <= 1 for a, c in zip(anterior, luz)))
                ideal = tuple(1 - c * alfa * (i / 1024) ** 2 for c in perfil)
                self.assertLess(max(abs(a-b) for a, b in zip(ideal, luz)), .0015)
                anterior = luz
            if alfa:
                self.assertTrue(all(c < 1 for c in anterior))

    def test_preto_e_limites_de_alfa(self):
        for extincao in PERFIS:
            self.assertEqual(iluminar((0,0,0), extincao, .31), (0,0,0))
            self.assertEqual(peso(0,0,-1), 0)
            self.assertEqual(peso(0,0,2), 1)


if __name__ == '__main__':
    unittest.main()
