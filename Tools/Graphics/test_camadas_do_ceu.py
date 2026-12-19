"""Regressões de ordem de atualização e pesos do céu, sem Unity Player."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype'


def progresso(atual, alvo, delta):
    passo = 5 * min(delta, .08)
    return min(atual + passo, alvo) if atual < alvo else max(atual - passo, alvo)


def peso(atual):
    nivel = 1 if atual > 1 else 0
    x = atual - nivel
    return nivel + x * x * (3 - 2 * x)


class CamadasDoCeu(unittest.TestCase):
    def test_configuracao_de_pressao_antes_do_fade(self):
        graphics = (ROOT / 'HarborGraphics.cs').read_text()
        daylight = (ROOT / 'HarborDaylight.cs').read_text()
        tick = graphics.split('internal void SetWorldHour(', 1)[1].split('private void UpdateDaylight', 1)[0]
        self.assertIn('UpdateDaylight(hour);\n            if (hour.HasValue) daylight.AvancarCamadasDoCeu', tick)
        self.assertIn('cortarDetalhe: Extreme || PressaoGrafica > 0', graphics)
        self.assertIn('if (!temCamadasDoCeu || cortarDetalhe && detalhe < detalheDoCeuAtual)', daylight)
        self.assertIn('detalheDoCeuAtual = camadasDoCeuAtuais.w = detalhe', daylight)
        self.assertIn('else temCamadasDoCeu = false;', daylight)
        self.assertIn('if (camadasDoCeuAtuais.w == peso) return;', daylight)

    def test_extremos_e_tempo_sem_reducao_urgente(self):
        self.assertEqual([peso(x) for x in (0, 1, 2)], [0, 1, 2])
        for fps in (24, 30, 45, 60, 90, 120):
            for a, b in ((0, 1), (1, 2), (0, 2), (2, 0), (2, 1), (1, 0)):
                x = a
                n = 0
                while abs(x - b) > 1e-8:
                    anterior = peso(x)
                    x = progresso(x, b, 1 / fps)
                    atual = peso(x)
                    self.assertTrue(0 <= atual <= 2)
                    self.assertTrue(atual >= anterior if a < b else atual <= anterior)
                    n += 1
                self.assertLessEqual(n / fps, abs(b - a) / 5 + 1 / fps + 1e-8)

    def test_todas_as_cameras_usam_a_mesma_orbita(self):
        fonte = (ROOT / 'Resources/Harbor/CoastalSky.shader').read_text()
        daylight = (ROOT / 'HarborDaylight.cs').read_text()
        self.assertIn('float2 vento = _CostaDerivaDoCeu.xy;', fonte)
        self.assertIn('+ _CostaDerivaDoCeu.zw + 6.8;', fonte)
        self.assertIn('CostaClimaVisual.DerivaDoCeu(altura, cosseno)', daylight)
        self.assertIn('float2 eixo = _CostaRotacaoDasEstrelas.xy;', fonte)
        self.assertNotIn('_Time', fonte)
        self.assertEqual(fonte.count('HLSLPROGRAM'), 1)
        self.assertNotIn('SAMPLE_TEXTURE2D', fonte)

    def test_ramo_extra_ausente_no_mobile(self):
        fonte = (ROOT / 'Resources/Harbor/CoastalSky.shader').read_text()
        self.assertIn('float camada = min(1.0, detalhe);', fonte)
        self.assertIn('#if !defined(SHADER_API_MOBILE)\n                    UNITY_BRANCH if (detalhe > 1.0)', fonte)
        self.assertIn('float peso = detalhe - 1.0;', fonte)


if __name__ == '__main__':
    unittest.main()
