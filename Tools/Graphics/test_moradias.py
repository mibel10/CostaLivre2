"""O atlas, as agendas e a integridade do modo econômico sem Unity."""
import unittest
from itertools import product
from PIL import Image
from gerar_moradias import ARQUIVO, atlas

PROJETO = ARQUIVO.parents[2]
SHADER = (ARQUIVO.parent / 'CostaJanelaDistante.shader').read_text()
BLOCO = (PROJETO / 'HarborBlockout.cs').read_text()
DIA = (PROJETO / 'HarborDaylight.cs').read_text()
MASK = 0xFFFFFFFF


def var(x,y,z):
    seed = ((x*73856093)&MASK) ^ ((y*19349663)&MASK) ^ ((z*83492791)&MASK)
    seed ^= seed >> 16
    seed = (seed*0x7feb352d)&MASK
    seed ^= seed >> 15
    return seed&7, (seed>>8)%3


def curva(a,b,x):
    t=max(0.,min(1.,(x-a)/(b-a)))
    return t*t*(3-2*t)


def acesa(tipo,agenda,h):
    if tipo>=6:
        return 0.
    if h<12:
        h+=24
    abre=18.15+agenda*.74+(.22 if tipo<2 else 0)
    fecha=22.75+agenda*1.2+(1.25 if tipo<2 else 0)
    return curva(abre,abre+.46,h)*(1-curva(fecha,fecha+.56,h))


class Moradias(unittest.TestCase):
    def test_arte_embutida_oito_silhuetas_e_extrusao(self):
        img=Image.open(ARQUIVO)
        self.assertEqual(img.size,(256,128))
        self.assertEqual(img.tobytes(),atlas().tobytes())
        self.assertLess(ARQUIVO.stat().st_size,40000)
        quadros=[]
        for i in range(8):
            x=(i%4)*64
            y=(1-i//4)*64
            tile=img.crop((x+4,y+4,x+60,y+60))
            quadros.append(tile.tobytes())
            self.assertEqual(img.getpixel((x,y+32)),img.getpixel((x+4,y+32)))
            self.assertEqual(img.getpixel((x+63,y+32)),img.getpixel((x+59,y+32)))
            self.assertGreater(tile.getchannel('A').getextrema()[1],tile.getchannel('A').getextrema()[0])
        self.assertEqual(len(set(quadros)),8)

    def test_agenda_e_perfil_independentes_da_camera(self):
        posicoes=list(product(range(-320,320,11),range(21,103,11),range(-344,3091,71)))
        todas=[var(*p) for p in posicoes]
        self.assertEqual(todas[::-1],[var(*p) for p in reversed(posicoes)])
        self.assertEqual(len(set(todas)),24)
        self.assertGreater(len(set(var(x,21,327) for x in range(31,52))),10)
        self.assertIn('malhaJanelaDistante.uv2',BLOCO)
        self.assertIn('Resources.Load<Texture2D>("Harbor/CostaMoradias")',BLOCO)

    def test_virada_do_relogio_nao_pisca_e_escuras_nunca_acendem(self):
        for tipo,agenda in product(range(8),range(3)):
            self.assertEqual(acesa(tipo,agenda,14),0)
            self.assertEqual(acesa(tipo,agenda,3),0)
            self.assertLess(abs(acesa(tipo,agenda,23.99999)-acesa(tipo,agenda,.00001)),.00006)
            for hora in range(1440):
                self.assertLess(abs(acesa(tipo,agenda,hora/60)-acesa(tipo,agenda,(hora+.25)/60)),.015)
            if tipo>=6:
                self.assertTrue(all(acesa(tipo,agenda,h/60)==0 for h in range(1440)))
        self.assertEqual(acesa(0,2,1),1.)
        self.assertEqual(acesa(3,0,1),0.)
        self.assertIn('time < 12f ? time + 24f : time',DIA)
        self.assertIn('Shader.SetGlobalFloat(HoraDasJanelas, 12f)',DIA)

    def test_uma_amostra_sem_camera_auxiliar_e_sem_instancias_de_luz(self):
        moradia=SHADER.split('half3 Moradia(')[1].split('half4 Frag(')[0]
        self.assertEqual(moradia.count('SAMPLE_TEXTURE2D('),1)
        self.assertIn('_CostaJanelaEconomica > .5',moradia)
        self.assertNotIn('_Time',SHADER)
        self.assertNotIn('_CameraOpaqueTexture',SHADER)
        self.assertNotIn('AddComponent<Light>',BLOCO.split('internal void JanelaDistante(')[1].split('internal void LetreiroComercial(')[0])
