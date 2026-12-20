"""Corte da jaqueta inicial Maré Alta. Execute com python3 Tools/CostaPersonagens/Proa.py.
Metros no referencial de Runner; anéis de seção elíptica se ajustam aos dois
visuais de partida sem substituir o FBX ou a malha do guarda-roupa.
"""
from math import pi, sin, cos, copysign, sqrt
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'CostaCarros'))
from album import Modelo, gravar, abrir, curva, painel, bloco, pod, torno, TECIDO

MAR = '196866'
SAL = 'F7DDB2'
SOL = 'EE9739'
NOITE = '122938'
ESPUMA = '78C7B6'


def tinta(modelo, cor, osso=0):
    return modelo.tinta(cor + '-' + str(osso), cor, TECIDO, osso)


def faixa(tela, fileiras, lados, arco=(0, 2*pi), forma=.80, tag='pano'):
    """Fileiras: altura, largura, profundidade, deslocamento Z, queda na frente.
    Abertura em +Z. Queda não uniforme, deixando o pescoço livre para a fala.
    """
    def elevar(v):
        return copysign(abs(v)**forma, v)

    def ponto(a, linha):
        y, x, z, centro, queda = linha
        return (elevar(sin(a))*x, y - queda*max(0,cos(a))**3, centro + elevar(cos(a))*z)

    for j in range(lados):
        a = arco[0] + j*(arco[1]-arco[0])/lados
        b = arco[0] + (j+1)*(arco[1]-arco[0])/lados
        for linha, seguinte in zip(fileiras, fileiras[1:]):
            tela.face([ponto(a, linha), ponto(b, linha), ponto(b, seguinte), ponto(a, seguinte)],
                      (sin((a+b)/2), 0, cos((a+b)/2)), tag)


def manga(modelo, lado, cor, viés, leve):
    # Anéis perpendiculares ao braço em A. O punho e o ombro giram juntos.
    n = 9 if leve else 14
    ax = 3 if lado < 0 else 4
    def p(t, ang, r):
        return (lado*(.182 + t + r*sin(ang)/sqrt(2)), 1.437-t+r*sin(ang)/sqrt(2), -.026+t*.09+r*1.04*cos(ang))
    linhas = [(-.032,.041), (-.012,.095), (.021,.111), (.065,.109), (.104,.107), (.127,.104), (.137,.093), (.155,.094), (.159,.080)]
    for indice, ((t,r), (u,s)) in enumerate(zip(linhas, linhas[1:])):
        pano = tinta(modelo, viés if indice == 6 else NOITE if indice in (5,7) else cor, ax)
        for j in range(n):
            a = 2*pi*j/n
            b = 2*pi*(j+1)/n
            pano.face([p(t,a,r), p(t,b,r), p(u,b,s), p(u,a,s)],
                      (lado*sin((a+b)/2),sin((a+b)/2),cos((a+b)/2)), 'manga')


def jaqueta(leve):
    m = Modelo('MareAlta')
    base, vivo, sal, sol, linha = [tinta(m, c) for c in (NOITE, MAR, SAL, SOL, ESPUMA)]
    n = 12 if leve else 20
    # O cós se comprime junto à cintura; frente aberta revela a roupa original.
    ar = (.27,2*pi-.27)
    corte = [(1.052,.191,.143,-.018,0), (1.090,.205,.151,-.018,0),
             (1.124,.211,.152,-.018,0), (1.175,.218,.147,-.018,.013),
             (1.306,.238,.151,-.018,.026), (1.392,.245,.153,-.021,.028),
             (1.478,.215,.134,-.022,.053), (1.520,.120,.107,-.021,.066)]
    faixa(base, corte[:3],n,ar)
    faixa(vivo, corte[2:6],n,ar)
    faixa(base, corte[5:],n,ar)
    faixa(sal, [(1.371,.246,.156,-.021,.029),(1.394,.247,.156,-.021,.028)], n, ar)
    # Gola virada com forro, lapelas individualizadas e zíper contínuo.
    faixa(linha, [(1.48,.148,.126,-.022,.041),(1.538,.125,.115,-.021,.062),
                  (1.562,.123,.115,-.021,.070)],n,(.55,2*pi-.55))
    faixa(sol, [(1.545,.127,.118,-.021,.069),(1.564,.125,.117,-.021,.070)], n,(.55,2*pi-.55))
    for s in (-1,1):
        manga(m,s,MAR,SOL,leve)
        vao = [(s*.073,1.056,.123),(s*.076,1.111,.132),
               (s*.090,1.295,.130),(s*.091,1.374,.130),(s*.075,1.455,.111)]
        curva(sal,vao,.005,4 if leve else 6)
        painel(vivo,[(s*.067,1.487,.102),(s*.145,1.430,.104),
                      (s*.116,1.396,.128),(s*.085,1.363,.137)], (0,0,1),.009)
        if not leve:
            curva(base,[(s*.14,1.119,.101),(s*.177,1.168,.092),(s*.19,1.201,.082)],.007,6)
            curva(sol,[(s*.145,1.122,.104),(s*.177,1.166,.098)],.0035,5)
    # Marca nas costas: sol âmbar ocultado por duas ondas talhadas.
    painel(sol,[(.055*cos(i*pi/8),1.278+.055*sin(i*pi/8),-.175) for i in range(9)],(0,0,-1),.012)
    for off, cor in ((0,sal),(-.030,linha)):
        for a,b in zip([(-.105,.003),(-.045,.021),(.051,-.002)], [(-.045,.021),(.051,-.002),(.105,.014)]):
            painel(cor,[(x,1.247+off+y+delta,-.179) for (x,y),delta in
                       ((a,0),(a,.012),(b,.012),(b,0))],(0,0,-1),.016)
    bloco(sol,(-.073,1.331,.140),(.012,.043,.016))
    if not leve:
        # Rizoma do corte penteado acompanha a nuca do Calado sem alterar
        # o osso dos olhos, câmera ou slots de aparência.
        cabelo=tinta(m,'30242A',2)
        for i in range(5):
            x=-.065+i*.032
            curva(cabelo,[(x,1.767,-.100),(x+.012,1.804,-.068),
                          (x+.017,1.815,-.013),(x+.010,1.786,.038)],.017,5)
        curva(tinta(m,'553A36',2),[(-.072,1.806,-.074),(-.053,1.823,-.030),
                                   (-.058,1.811,.028)],.007,5)
        for s in (-1,1):
            for k in range(3):
                y=1.128+k*.038
                curva(vivo,[(s*.174,y,.090),(s*.147,y+.011,.123),(s*.117,y+.018,.141)],.005,5)
            for j in range(6):
                z = -.053 + .018*j
                curva(linha,[(s*.196,1.477,z),(s*.188,1.484,z+.010)],.0018,4)
    return m


if __name__ == '__main__':
    for leve in (False,True):
        dados = abrir(gravar('ProaLeve' if leve else 'Proa',jaqueta(leve)))
        print('Maré Alta',sum(len(p[-1])//3 for p in dados['MareAlta']),'triângulos')
