"""Portas da reflexão de tela nas poças. Não requer Editor nem driver."""

from itertools import product
from pathlib import Path
import re
import unittest


SHADERS = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
ORLA = (SHADERS / 'CoastalPuddle.shader').read_text(encoding='utf-8-sig')
MEIA = (SHADERS / 'CostaSsrMeia.hlsl').read_text(encoding='utf-8-sig')
OPTICA = (SHADERS / 'CostaOpticaTela.hlsl').read_text(encoding='utf-8-sig')
JOGO = SHADERS.parents[1]
RUA = (SHADERS / 'CostaMarcasDeRua.shader').read_text(encoding='utf-8-sig')


def rampa(x, a, b):
    t = min(1, max(0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def limites(bloco):
    expressao = r'smoothstep\((\.[0-9]+)h, (\.[0-9]+)h(?: \+ margemDaOnda)?, (\w+(?:\.y)?)\)'
    return {campo: (float(a), float(b)) for a, b, campo in re.findall(expressao, bloco)}


class ReflexoDaPoca(unittest.TestCase):
    def test_peso_suave_sem_alterar_portas_do_tracado(self):
        for fonte, portas, distancia, efeito in (
            (ORLA, {'aguaVisivel': .14, 'fresnel': .035, 'direcao.y': .015},
             'CostaLerPisoMeia(input.positionCS', 'peso * .91h * transicao'),
            (RUA, {'aguaVisivel': .22, 'reflexo': .035},
             'd > .12 && d < 36', 'peso * reflexo * .88h * transicao'),
        ):
            self.assertEqual(fonte.count('HLSLPROGRAM'), 2)
            self.assertEqual(fonte.count('"LightMode"="CostaSsrPiso"'), 1)
            self.assertNotIn('CostaReflexoDeTela(', fonte)
            self.assertEqual(fonte.count('CostaTracarPisoMeia('), 1)
            # O último trecho não mobile é só o reflexo das poças.
            bloco = fonte.rsplit('#if !defined(SHADER_API_MOBILE)', 1)[1].split('#endif')[0]
            self.assertIn('_CostaOpticaTela.x > .5h && CostaOpticaEstaCamera()', bloco)
            self.assertIn(distancia, bloco)
            self.assertEqual(bloco.count('CostaLerPisoMeia('), 1)
            self.assertLess(bloco.index('CostaLerPisoMeia('), bloco.index('if (peso > 0.0h)'))
            self.assertIn(efeito, bloco)
            self.assertEqual({nome: a for nome, (a, _) in limites(bloco).items()}, portas)

            for nome, (a, b) in limites(bloco).items():
                for margem in (0, .045, .09) if nome == 'direcao.y' else (0,):
                    fim = b + margem
                    self.assertEqual(rampa(a, a, fim), 0)
                    self.assertLess(rampa(a + 1e-6, a, fim), 1e-7)
                    self.assertEqual(rampa(fim, a, fim), 1)
                    self.assertGreater(rampa(fim - 1e-6, a, fim), 1-1e-7)
                    pontos = [rampa(a + (fim-a)*i/250, a, fim) for i in range(251)]
                    self.assertTrue(all(x <= y for x, y in zip(pontos, pontos[1:])))

    def test_pass_meia_restrito_e_sem_reutilizacao(self):
        feature = (JOGO / 'CostaSsrPisoFeature.cs').read_text()
        for detalhe in ('BeforeRenderingTransparents - 1', 'UseRendererList', 'SetGlobalTextureAfterPass',
                        'cameraDepthTexture', 'cameraOpaqueTexture', '(origem.width + 1) / 2',
                        '(origem.height + 1) / 2', 'clearColor = Color.clear'):
            self.assertIn(detalhe, feature)
        self.assertNotIn('BlitTexture', feature)
        self.assertIn('clip(i.tipo - .5)', RUA)
        self.assertIn('clip(1.499 - i.tipo)', RUA)
        self.assertIn('_CostaSSRPronto < .5h', MEIA)
        self.assertIn('cor * peso,peso', MEIA)
        self.assertIn('GlossyEnvironmentReflection', ORLA)
        self.assertIn('GlossyEnvironmentReflection', RUA)
        self.assertIn('i <= 10', OPTICA)
        self.assertIn('j < 3', OPTICA)
        self.assertIn('CostaMargemOptica(uv) > .012', OPTICA)

    def test_margem_da_onda_so_em_chuva_com_detalhe(self):
        self.assertIn('half margemDaOnda = (half)(.09 * nitidez * chuva);', ORLA)
        self.assertIn('float nitidez = 0;', ORLA)
        self.assertIn('if (_Detalhe > 0.5h && max(_Chuva, _CostaAguaRegional.y) > 0.1h)', ORLA)
        self.assertNotIn('margemDaOnda', RUA)
        for detalhe, chuva, cobertura in product((0, 1), (0, .12, .35, 1), (0, .3, 1)):
            nitidez = cobertura if detalhe and chuva > .1 else 0
            margem = .09 * nitidez * chuva
            self.assertTrue(0 <= margem <= .09)
            self.assertEqual(rampa(.20, .015, .065 + margem), 1)
            if not detalhe or not chuva or not cobertura:
                self.assertEqual(margem, 0)


if __name__ == '__main__':
    unittest.main()
