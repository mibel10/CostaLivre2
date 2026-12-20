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
    def test_ceu_do_mundo_e_retorno_ao_menu(self):
        dia = (PASTA.parents[1] / 'HarborDaylight.cs').read_text(encoding='utf-8-sig')
        for nome in ('MarHorizonte', 'MarZenite'):
            self.assertIn(f'Shader.PropertyToID("_Costa{nome}")', dia)
            self.assertIn(f'Shader.SetGlobalVector({nome}, new Vector4(', dia)
            self.assertIn(f'Shader.SetGlobalVector({nome}, Vector4.zero);', dia.split('private void Restore()')[1])
        for propriedade, cor in (('SkyGround', 'ceuNoHorizonte'), ('SkyTint', 'zenith')):
            self.assertIn(f'SetColor({propriedade}, {cor});', dia)
            self.assertIn(f'(coresLineares ? {cor}.linear : {cor}) * exposicao', dia)
        self.assertIn('SetFloat(Exposure, exposicao);', dia)
        self.assertRegex(dia, r'\(dourada\.Poente \+ \.65f \* dourada\.Aurora\)\s*\*\s*\(1f - cobertura\) \* \(1f - weather\.Rain\)')
        self.assertIn('CeuNaAgua((half3)refletido, luz)', MAR)
        ceu = MAR.split('half3 CeuNaAgua(')[1].split('struct Attributes')[0]
        self.assertNotRegex(ceu, r'Sample|Texture|GetMainLight|pow\(')
        self.assertIn('return lerp(_Sky.rgb * luz, ceu, _CostaMarHorizonte.w);', ceu)
        self.assertIn('dot(raio, _CostaVidroSol.xyz)', ceu.split('#if !defined(SHADER_API_MOBILE)')[1].split('#endif')[0])
        self.assertEqual(MAR.count('reflect(-view, normal)'), 1)
        self.assertEqual(MAR.count('HLSLPROGRAM'), 1)

    def test_reflexo_sem_degrau_e_sem_dupla_exposicao(self):
        inclinacao = float(re.search(r'1.0h - ([0-9.]+)h \* raio.y', MAR)[1])
        # Altitude negativa: a normal da onda aponta abaixo do horizonte.
        # Nessa faixa conserva-se a cor do horizonte, sem extrapolar a paleta.
        ultimo = 1.
        for passo in range(-1000, 1001):
            peso = min(1., max(0., 1. - inclinacao * passo / 1000.)) ** 2
            self.assertTrue(0. <= ultimo - peso < .004)
            if passo <= 0:
                self.assertEqual(peso, 1.)
            ultimo = peso
        self.assertEqual(ultimo, 0.)
        for ganho, base, ceu, fresnel, brilho in product((.14, .24, .42, 1.), (0., .3, 1.),
                                                        (0., .1, .67), (.04, .53, .91), (0., .4)):
            f = fresnel * .82
            antigo = (base * (1 - f) + ceu * f + brilho) * ganho
            fallback = base * ganho * (1 - f) + ceu * ganho * f + brilho * ganho
            self.assertAlmostEqual(fallback, antigo)

    def test_ritmo_da_espuma_so_muda_na_publicacao_do_clima(self):
        jogo = PASTA.parents[1]
        bloco = (jogo / 'HarborBlockout.cs').read_text(encoding='utf-8-sig')
        partida = (jogo / 'HarborRun.cs').read_text(encoding='utf-8-sig')
        self.assertIn('CenaDoMar(inMenu, pauseMenu, rede, suspendedCampaign != null)', partida)
        self.assertIn('if (novaCena || rain != lastCoast.y)', bloco)
        self.assertIn('RelogioDaEspuma(espuma, cena, Time.time, rain)', bloco)
        self.assertIn('new Vector4(espuma.Inicio, espuma.Fase, espuma.Ritmo, 0f)', bloco)
        vertice, pixel = MAR.split('half4 Fragment(', 1)
        self.assertIn('(_Time.y - _CostaEspuma.x) * _CostaEspuma.z + _CostaEspuma.y', vertice)
        self.assertIn('(half)frac(ciclo)', vertice)
        self.assertNotIn('_CostaEspuma', pixel)
        self.assertIn('frac(input.fogECiclo.y + origemDaOnda * 0.042 + 0.08 * pulse)', pixel)
        self.assertIn('MixFog(color, input.fogECiclo.x)', pixel)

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
        self.assertIn('if (mascara == 0.0h || molhado == 0.0h)', POCA)
        self.assertIn('mascara * molhado * (0.44h + fresnel * 0.49h)', POCA)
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
