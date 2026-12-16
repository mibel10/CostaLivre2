"""Limites do circuito HDR; a aritmética em CPU não testa um driver nem o Player."""
import itertools
import math
from pathlib import Path
import re
import struct
import unittest


JOGO = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"
ATMO = (JOGO / "Resources/Harbor/CoastalAtmosphere.shader").read_text()
FOTO = (JOGO / "CostaFotografia.cs").read_text()


def half(x):
    return struct.unpack("e", struct.pack("e", x))[0]


class Exposicao(unittest.TestCase):
    def test_hdr_da_camera_e_produtos_aces(self):
        # Expoente de cinco bits: máximo do azul do R11G11B10 e do FP16.
        teto = float(re.search(r"COSTA_LIMITE_HDR\s*=\s*([\d.]+)", ATMO)[1])
        ev = float(re.search(r"Math.Clamp\(ev, [-.\d]+f, ([.\d]+)f\)", FOTO)[1])
        self.assertIn("clamp(exposto, 0.0, COSTA_LIMITE_HDR)", ATMO)
        self.assertIn("clamp(airlight, 0.0, COSTA_LIMITE_HDR)", ATMO)
        self.assertGreaterEqual(teto, 32, "Não cortar os realces normais nem reduzir para LDR.")
        self.assertLessEqual(teto, (2 - 2 ** -5) * 2 ** 15)
        # Produtos de rgb_2_yc (Core/ShaderLibrary/ACES.hlsl) para extremos
        # de cada canal, após aplicar a exposição máxima. Overflow falha aqui.
        pico = half(teto * 2 ** ev)
        for r, g, b in itertools.product((0, 1, pico / 2, pico), repeat=3):
            a = half(b * half(b - g))
            c = half(g * half(g - r))
            d = half(r * half(r - b))
            k = half(half(a + c) + d)
            self.assertTrue(math.isfinite(k))

    def test_amostra_invalida_nao_entra_no_historico_nem_na_bruma(self):
        self.assertRegex(ATMO, r"if \(!CostaFinito3\(sampleColor\)\)\s+continue;")
        self.assertRegex(ATMO, r"if \(!CostaFinito3\(airlight\) \|\| !IsFinite\(transmittance\)\)\s+"
                               r"return float4\(0, 0, 0, 1\);")
        self.assertIn("CostaFinito3(exposto) ? clamp(", ATMO)
        self.assertIn("IsFinite(previousEV) ? clamp(", ATMO)
        self.assertIn("IsFinite(ev) ? exp2(clamp(", ATMO)


if __name__ == "__main__":
    unittest.main()
