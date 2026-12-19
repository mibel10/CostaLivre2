from pathlib import Path
from struct import unpack
import re
import runpy
import unittest
from zlib import decompress

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets/HarborPrototype"
GERADOR = runpy.run_path(str(ROOT / "Tools/Visual/gerar_tijolo_da_orla.py"))


def canais(dados):
    assert dados[:8] == b"\x89PNG\r\n\x1a\n"
    b = b""
    while len(dados) > 8:
        if dados.startswith(b"\x89PNG"):
            dados = dados[8:]
        n, tag = unpack(">I4s", dados[:8])
        if tag == b"IHDR":
            w, h, bits, formato, *_ = unpack(">IIBBBBB", dados[8:21])
            assert w == h == 128 and bits == 8 and formato in (2, 6)
            stride = w * (4 if formato == 6 else 3) + 1
        if tag == b"IDAT":
            b += dados[8:8+n]
        dados = dados[12+n:]
    raw = decompress(b)
    assert len(raw) == stride * h and not any(raw[::stride])
    return b"".join(raw[i+1:i+stride] for i in range(0, len(raw), stride))


class TijoloDaOrla(unittest.TestCase):
    def test_origem_e_importacao(self):
        for nome, esperado in GERADOR["gerar"]().items():
            p = GERADOR["TARGET"] / nome
            self.assertEqual(canais(esperado), canais(p.read_bytes()))
            meta = p.with_name(nome + ".meta").read_text()
            for key in ("enableMipMap: 1", "isReadable: 0", "maxTextureSize: 128", "wrapU: 0", "wrapV: 0"):
                self.assertIn(key, meta)
            self.assertIn(f"sRGBTexture: {int('Color' in nome)}", meta)
            self.assertIn(f"textureType: {int('Normal' in nome)}", meta)
            guid = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M)[1]
            self.assertEqual(1, sum(1 for q in p.parent.glob("*.meta") if f"guid: {guid}" in q.read_text()))

    def test_canais_pbr(self):
        p = GERADOR["TARGET"]
        normal = canais((p / "TijoloDaOrlaNormal.png").read_bytes())
        mask = canais((p / "TijoloDaOrlaResponse.png").read_bytes())
        self.assertEqual({0}, set(mask[0::4]))
        self.assertEqual({0}, set(mask[2::4]))
        self.assertGreater(min(mask[1::4]), 190)
        self.assertGreater(max(mask[3::4]) - min(mask[3::4]), 45)
        self.assertLess(max(mask[3::4]), 140)
        self.assertGreater(max(normal[0::3]) - min(normal[0::3]), 25)
        self.assertGreater(max(normal[1::3]) - min(normal[1::3]), 45)
        for x, y, z in zip(normal[::3], normal[1::3], normal[2::3]):
            self.assertAlmostEqual(1.0, sum((v / 127.5 - 1)**2 for v in (x, y, z)), delta=.014)
            self.assertGreater(z, 185)

    def test_repeticao_e_fiadas(self):
        f = GERADOR["superficie"]
        for x in range(128):
            for y in range(128):
                self.assertEqual(f(x, y), f(x-128, y+128))
        for y in (16, 48, 80, 112):
            junta = 32 if y in (16, 80) else 16
            self.assertLess(f(junta, y)[0], f(junta-16, y)[0])
        for y in range(0, 128, 32):
            self.assertLess(f(12, y)[0], f(12, y+16)[0])

    def test_integracao_e_orcamento(self):
        fonte = (ASSETS / "HarborBlockout.cs").read_text()
        self.assertEqual(fonte.count('CarregarResposta('), 3)
        self.assertIn('nome == "TijoloDaOrla"\n                ? !Application.isMobilePlatform', fonte)
        self.assertIn('"Convidados" or "TijoloDaOrla")\n                return;', fonte)
        self.assertNotIn('"LadrilhoInterno" or "TijoloDaOrla" ? "CaisCalcada"', fonte)
        self.assertLess(sum(p.stat().st_size for p in GERADOR["TARGET"].glob("TijoloDaOrla*.png")), 80_000)
