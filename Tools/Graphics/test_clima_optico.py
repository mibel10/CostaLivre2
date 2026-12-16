"""Checa fórmulas e ligações do clima; não substitui renderização no Editor."""
from itertools import product
from math import isfinite, sin, sqrt
from pathlib import Path
import re
import unittest


JOGO = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"
VISUAL = JOGO / "Resources/Harbor"
PUDDLE = (VISUAL / "CoastalPuddle.shader").read_text()
WATER = (VISUAL / "CoastalWater.shader").read_text()
ATMO = (VISUAL / "CoastalAtmosphere.shader").read_text()
RAIN = (VISUAL / "CoastalRain.shader").read_text()
HEAT = (VISUAL / "CoastalHeat.shader").read_text()
BED = (JOGO / "HarborBlockout.Leito.cs").read_text()


def faixa(a, b, v):
    t = max(0, min(1, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


class ClimaOptico(unittest.TestCase):
    def test_filete_do_letreiro(self):
        malha = (JOGO / "CostaChuvaOrla.cs").read_text()
        self.assertEqual(malha.count("CostaCity.NeonGold"), 2)
        self.assertEqual(malha.count("CostaEntregaOrla.CorDaColeta"), 2)
        self.assertIn("colors32 = cores", malha)
        self.assertIn("largura, comprimento, default);", malha)
        self.assertEqual(PUDDLE.count("HLSLPROGRAM"), 1)
        self.assertIn("input.placa.a > .5h", PUDDLE)
        faixa_cor = PUDDLE.split("if (input.placa.a > .5h)")[1].split("}")[0]
        self.assertNotIn("Sample", faixa_cor)
        self.assertIn("input.placa.rgb", faixa_cor)
        for noite, fresnel in product((0, .5, 1), repeat=2):
            def energia(z, eixo):
                frente = max(0, min(1, z * 1.65 - .38))
                filete = max(0, min(1, 1 - eixo * eixo * 3.1))
                return (.16 + .84 * noite) * (.21 + .79 * fresnel) * frente * (.20 + .80 * filete**2)
            self.assertEqual(energia(-.5, 0), 0)
            self.assertLess(energia(1, .8), energia(1, 0))
            self.assertLessEqual(energia(1, 0), 1)

    def test_onda_assinada_morre_antes_da_borda(self):
        centro, largura = map(float, re.search(r"frac\(pos\) - \((\.[0-9]+) \+ h\.xy \* (\.[0-9]+)\)", PUDDLE).groups())
        propagacao, ganho = map(float, re.search(r"\(r - fase \* (\.[0-9]+)\) \* ([0-9]+)", PUDDLE).groups())
        anterior = 0
        for passo in range(3, 94):
            fase = passo * .01
            raio = fase * propagacao
            vida = faixa(.025, .16, fase) * (1 - faixa(.49, .98, fase))
            self.assertGreaterEqual(raio, anterior)
            self.assertLess(raio + 1 / ganho, min(centro, 1 - centro - largura))
            anterior = raio
            for deslocamento in (-1.3, -.5, .5, 1.3):
                crista = max(0, 1 - deslocamento * deslocamento)
                declive = -deslocamento * crista * crista * vida * 3
                if abs(deslocamento) > 1:
                    self.assertEqual(declive, 0)
                else:
                    self.assertLess(declive * deslocamento, 0)
        self.assertIn("fase * .27", PUDDLE)
        self.assertIn("normal = normalize(half3(onda.x, 1, onda.y))", PUDDLE)

    def test_coluna_vertical_depende_da_mare_nao_do_angulo(self):
        self.assertIn("(cena - z) * (_WorldSpaceCameraPos.y - topo.y) / z", WATER)
        self.assertIn("CostaProfundidadeOpaca(uv, cena)", WATER)
        self.assertIn("SampleSceneColor(uv)", WATER)
        self.assertIn("defined(COSTA_AGUA_PROFUNDIDADE)", WATER)
        self.assertIn("CostaOpticaEstaCamera()", WATER)
        for z, degrau, altura in product((.09, .5, 2, 18, 45), (.15, .8, 2.5), (.7, 2, 8)):
            cena = z * (1 + degrau / altura)
            coluna = (cena - z) * altura / z
            self.assertAlmostEqual(coluna, degrau)
        # O fundo físico esconde a espuma à medida que aprofunda.
        for chuva, fase in product((0, .5, 1), range(20)):
            local = .20 + .12 * sin(fase) + chuva * .22
            self.assertEqual(1 - faixa(.075, local + .40, abs(2.7 - local)), 0)
            self.assertEqual(1 - faixa(.075, local + .40, abs(local - local)), 1)

    def test_leito_abaixo_da_mare_minima_e_sem_colisor(self):
        self.assertNotIn("AddComponent<MeshCollider>", BED)
        self.assertNotIn("AddComponent<BoxCollider>", BED)
        self.assertIn("renderer.enabled = waterOptica", BED)
        alturas = list(map(float, re.findall(r"(-?[0-9]*\.?[0-9]+)f", re.search(r'AlturasDoLeito = \{([^}]+)\}', BED)[1])))
        for i, h in enumerate(alturas):
            self.assertLess(h + .14 * min(1, i*.5), -.65 + .075 - .19)
        self.assertTrue(all(x > y for x, y in zip(alturas, alturas[1:])))

    def test_profundidade_compartilhada_sem_ler_camera_do_menu(self):
        movimento, composicao = ATMO.split("float3 MovingColor(", 1)[1].split("float4 Composite(", 1)
        composicao = composicao.split("ENDHLSL", 1)[0]
        self.assertNotIn("SampleSceneDepth(uv)", movimento)
        self.assertEqual(composicao.count("SampleSceneDepth(uv)"), 1)
        self.assertIn("bool desfoque = _CostaObjectBlur > .001;", composicao)
        self.assertIn("bool bruma = _CostaMeterParams.x > 0.5;", composicao)
        self.assertRegex(composicao, r"if \(desfoque \|\| bruma\)\s*\{\s*float rawDepth = SampleSceneDepth\(uv\);"
                                    r"\s*float depth = LinearEyeDepth\(rawDepth, _ZBufferParams\);")
        self.assertIn("MovingColor(uv, scene, rawDepth, depth)", composicao)
        for bloco in (movimento, composicao):
            self.assertIn("EyeDepth(tap)", bloco)
            self.assertIn("WorldPoint(uv, rawDepth)", bloco)

    def test_volume_isolado_sem_ler_atras_da_parede(self):
        self.assertIn("min(distancia, meio + meiaCorda)", ATMO)
        self.assertIn("CostaBruma(direction, rayLength", ATMO)
        self.assertIn("_CostaMeterParams.x > .5", ATMO)
        self.assertIn("CostaFarolNoAr(output.positionWS)", RAIN)
        for meio, r2, dist in product((-10, 0, 1, 9, 22), (-2, 0, 1, 4, 13), (.03, 2, 22, 80)):
            meia_corda = sqrt(max(0, r2))
            entrada, saida = max(0, meio - meia_corda), min(dist, meio + meia_corda)
            if saida - entrada > .02:
                for t in (.1, .5, .9):
                    amostra = entrada + (saida - entrada) * t
                    self.assertTrue(isfinite(amostra))
                    self.assertGreater(amostra, 0)
                    self.assertLess(amostra, dist)
            elif dist < meio - meia_corda:
                self.assertLess(saida, entrada)

    def test_miragem_recusa_primeiro_plano_e_outras_cameras(self):
        for contrato in ("_CostaOpticaTela.z < .5h", "CostaOpticaEstaCamera()",
                         "cena < input.profundidade + .04", "teste < input.profundidade + .04",
                         "SampleSceneColor(deslocado)", "/ _ScaledScreenParams.xy",
                         "ZTest LEqual ZWrite Off"):
            self.assertIn(contrato, HEAT)


if __name__ == "__main__":
    unittest.main()
