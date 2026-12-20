"""Contratos analíticos da costa física, cor e reflexo da lua."""
from itertools import product
from math import cos, hypot, pi, sin
from pathlib import Path
import re
import unittest

from test_agua import MAR, curva

PROJETO = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype'
PRAIAS = (PROJETO / 'CostaCity.Praias.cs').read_text()
LEITO = (PROJETO / 'HarborBlockout.Leito.cs').read_text()
DIA = (PROJETO / 'HarborDaylight.cs').read_text()


def distancia(px, pz, segmentos):
    def seg(e, f):
        x0,z0 = e
        x1,z1 = f
        vx,vz = x1-x0,z1-z0
        t = max(0,min(1,((px-x0)*vx+(pz-z0)*vz)/(vx*vx+vz*vz)))
        return hypot(px-x0-t*vx,pz-z0-t*vz)
    return min(seg(e,f) for e,f in segmentos)


class MarDoLitoral(unittest.TestCase):
    def test_sete_segmentos_de_velas_e_praia_da_ilha_em_dois_eixos(self):
        ret = PRAIAS.split('Rect[] Areais =')[1].split('};')[0]
        faixas = [tuple(map(int, row)) for row in re.findall(r'new\((\d+),(\d+),(\d+),(\d+)\)', ret)]
        ilha = tuple(tuple(map(float,row)) for row in re.findall(r'new\((178\.6)f, 0, (\d+)f\)', PRAIAS)[:2])
        s = []
        ultimo = 22
        for x,z,w,_ in faixas:
            s += [((x,ultimo),(x,z)),((x,z),(x+w,z))]
            ultimo = z
        leste = faixas[-1][0]+faixas[-1][2]
        s.append(((leste,ultimo),(leste,22)))
        self.assertEqual(len(s),7)
        self.assertEqual(ilha,((178.6,48),(178.6,81)))
        for px,pz in ((44,12),(48,8),(58,6),(68,7),(72,9),(76,18)):
            self.assertAlmostEqual(distancia(px,pz,s),0.)
        for z in range(48,82):
            self.assertAlmostEqual(distancia(178.6,z,[ilha]),0.)
            self.assertAlmostEqual(distancia(181.6,z,[ilha]),3.)
        for d,z in product(range(100,120), range(-13,47)):
            self.assertGreater(distancia(d,z,s),23)
        self.assertIn('art.RegistrarLinhaDoMar(inicio, fim);', PRAIAS)
        self.assertIn('art.RegistrarLinhaDoMar(inicioDaIlha, fimDaIlha);', PRAIAS)
        self.assertIn('SetVectorArray(CostaFaixasDoMar, faixasDoMar)', LEITO)
        self.assertIn('lerp(abs(dDoCais), abs(dDaPraia), usarAreia)', MAR)
        self.assertIn('espuma *= pesoGeometria;', MAR)

    def test_trilha_no_eixo_da_lua_e_sem_reflexo_contraluz(self):
        self.assertIn('new Vector4(-direcao.x, -direcao.y, -direcao.z, luarNoMar)', DIA)
        self.assertIn('Shader.SetGlobalVector(LuaNoMar, Vector4.zero);', DIA.split('private void Restore()')[1])
        trilha = MAR.split('half CostaTrilhaDaLua(')[1].split('struct Attributes')[0]
        self.assertNotRegex(trilha,r'Texture|Sample|CostaOptica')
        self.assertIn('paralelo <= 0.003',trilha)
        self.assertIn('if (_CostaLuaNoMar.w > .006)',MAR)
        lua_x,lua_z = .52,.64
        comprimento = hypot(lua_x,lua_z)
        x,z = lua_x/comprimento,lua_z/comprimento
        def brilho(vx,vz,nuvens,chuva):
            if vx*lua_x+vz*lua_z <= .003:
                return 0.
            lado = abs(vx*-lua_z+vz*lua_x)
            leito = 1-curva(.012,.026+.19*.28+1.43*.058,lado)
            return leito*leito*(1-nuvens*.94)*(1-chuva*.84)
        self.assertEqual(brilho(x,z,0,0),1.)
        self.assertEqual(brilho(-x,-z,0,0),0.)
        self.assertEqual(brilho(-z,x,0,0),0.)
        self.assertLess(brilho(x,z,1,1),.01)
        for grau in range(361):
            c,s = cos(grau*pi/180),sin(grau*pi/180)
            a = brilho(c*x-s*z,s*x+c*z,.4,.8)
            self.assertTrue(0 <= a <= brilho(x,z,0,0))

    def test_paleta_cai_gradualmente_ao_largo(self):
        anterior = 1.
        for i in range(4801):
            d = i/120.
            peso = .82*(1-curva(.85,8.2,d))+.18*(1-curva(5.2,28.,d))
            self.assertTrue(0 <= peso <= anterior)
            anterior = peso
        self.assertEqual(anterior,0)
        self.assertEqual(MAR.count('"LightMode" = "UniversalForward"'),1)
