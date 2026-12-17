"""Limites da máscara de abrigo de vidro e poças. Não executa o renderer."""
from pathlib import Path
import re
import unittest


PASTA = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
FONTE = (PASTA / 'CostaAmbienteSuperficie.hlsl').read_text(encoding='utf-8-sig')


class Galeria(unittest.TestCase):
    def test_atalho_antes_da_primeira_rampa(self):
        # Inferir os limites do próprio HLSL. Se a galeria mudar de lugar,
        # o corte não pode apagar nem a primeira fração da transição.
        corpo = FONTE.split('half CostaAbrigoDaGaleria(float3 p)')[1].split('}')[0]
        corte = re.search(r'UNITY_BRANCH if \(p\.z < ([\d.]+)\)\s+return 0\.0h;', corpo)
        entrada = re.search(r'return \(half\)\(smoothstep\(([\d.]+), ([\d.]+), p\.z\) \*', corpo)
        self.assertIsNotNone(corte)
        self.assertIsNotNone(entrada)
        self.assertLess(corte.end(), entrada.start())
        inicio, fim = map(float, entrada.groups())
        self.assertLess(inicio, fim)
        self.assertLessEqual(float(corte[1]), inicio)

    def test_posicao_da_superficie_em_vez_da_camera(self):
        for shader, ponto in (('CoastalPuddle', 'input.positionWS'), ('CoastalAutoGlass', 'input.positionWS'),
                              ('CostaMarcasDeRua', 'i.mundo')):
            fonte = (PASTA / (shader + '.shader')).read_text(encoding='utf-8-sig')
            self.assertIn('#include "CostaAmbienteSuperficie.hlsl"', fonte)
            self.assertIn('CostaAbrigoDaGaleria(' + ponto + ')', fonte)
