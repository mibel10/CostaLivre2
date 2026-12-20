"""Validação do atlas embutido e contratos de render do clima noturno."""
from pathlib import Path
import struct
import unittest
import zlib

from gerar_clima_noturno import TAMANHO, gerar


RAIZ = Path(__file__).resolve().parents[2]
PROJETO = RAIZ / "Assets" / "HarborPrototype"
HARBOR = PROJETO / "Resources" / "Harbor"


def codigo(nome):
    return (HARBOR / nome).read_text(encoding="utf-8")


class ClimaNoturno(unittest.TestCase):
    def test_atlas_publicado_reprodutivel_linear_com_mips(self):
        arte = (HARBOR / "CostaAguaDetalhes.png").read_bytes()
        self.assertEqual(arte, gerar())
        self.assertLess(len(arte), 300_000)
        self.assertEqual(struct.unpack(">IIBB", arte[16:26]), (TAMANHO, TAMANHO, 8, 6))
        meta = codigo("CostaAguaDetalhes.png.meta")
        for ajuste in ("sRGBTexture: 0", "enableMipMap: 1", "alphaIsTransparency: 0", "wrapU: 0", "wrapV: 0"):
            self.assertIn(ajuste, meta)

    def test_atlas_com_mapa_de_gotas_esparso_e_variacao_de_poca(self):
        arte = gerar()
        tamanho_idat, = struct.unpack(">I", arte[33:37])
        cru = zlib.decompress(arte[41:41+tamanho_idat])
        passo = 1+4*TAMANHO
        pixels = b"".join(cru[x+1:x+passo] for x in range(0,len(cru),passo))
        self.assertEqual(len(pixels), TAMANHO*TAMANHO*4)
        for i in (0, 1):
            faixa = pixels[i::4]
            self.assertGreater(len(set(faixa)), 142)
            self.assertGreater(min(faixa), 0)
            self.assertLess(max(faixa), 255)
        gotas = pixels[3::4]
        self.assertGreater(sum(v > 0 for v in gotas), 2000)
        self.assertGreater(sum(v == 0 for v in gotas), TAMANHO*TAMANHO*.86)
        self.assertGreater(max(gotas), 180)
        aros = pixels[2::4]
        self.assertTrue(all(b == 0 or a > 0 for a, b in zip(gotas, aros)))

    def test_integrado_sem_render_extra_e_com_fallback_economico(self):
        clima = (PROJETO / "HarborWeather.cs").read_text()
        self.assertIn("mundo && !mobile && preset >= 2 && pressaoGrafica < 4", clima)
        self.assertIn('if (detalhesDaAgua && !tentouCarregarAtlas)', clima)
        self.assertIn('Resources.LoadAsync<Texture2D>("Harbor/CostaAguaDetalhes")', clima)
        self.assertIn('pedidoAtlasDaAgua != null && pedidoAtlasDaAgua.isDone', clima)
        self.assertIn("Shader.SetGlobalVector(ApresentacaoMolhada, Vector4.zero)", clima)
        self.assertIn("reduzirMovimento ? 1 : 0", clima)
        atlas = codigo("CostaAguaDetalhes.hlsl")
        self.assertIn("1 - _CostaApresentacaoMolhada.z", atlas)
        self.assertIn("vidro * float2(.61, .92) + float2(0, fase)", atlas)
        for shader in ("CoastalAutoGlass.shader", "CoastalPuddle.shader", "CostaMarcasDeRua.shader"):
            src = codigo(shader)
            self.assertIn('#include "CostaAguaDetalhes.hlsl"', src)
            self.assertEqual(src.count('UNITY_BRANCH if (_CostaApresentacaoMolhada.x'), 1)
            bloco = src.split("#ifndef SHADER_API_MOBILE")[1].split("#endif")[0]
            self.assertIn('_CostaApresentacaoMolhada.x', bloco)
        vidro = codigo("CoastalAutoGlass.shader")
        self.assertIn("input.positionOS.y", vidro)
        self.assertIn("max(_CostaApresentacaoMolhada.y, _CostaApresentacaoMolhada.w)", vidro)
        self.assertIn("quantidade > .025h", vidro)
        self.assertIn("max(0.0h, (interno ? .21h : .81h) - alfa)", vidro)
        self.assertIn("alfa += min(margem, gotas.y * ganho * .11h)", vidro)

    def test_anoitecer_compartilhado_por_vitrines_e_placas(self):
        solar = (PROJETO / "HarborDaylight.cs").read_text()
        self.assertIn("Shader.SetGlobalFloat(JanelaNoite, CityNight(time))", solar)
        placa = codigo("CostaLetreiroNoturno.shader")
        self.assertIn("_CostaJanelaNoite", placa)
        self.assertIn('night * (.11h * centro + .57h * tubo)', placa)
        self.assertNotIn("_Time", placa)
        self.assertNotIn("Transparent", placa)
        self.assertIn("faixaDeLuz * night", codigo("CostaJanelaDistante.shader"))
        self.assertIn("art.LetreiroComercial", (PROJETO / "CostaCity.cs").read_text())
