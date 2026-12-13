"""Azulejaria, marquises e painéis cinéticos do teatro da orla."""
from talha import *

def tablado(p,tiras=8,eixo=0):
    # Piso contínuo com junta seca. As juntas não tocam na colisão.
    bloco(p,(0,-.162,0),(.997,.676,.997),.018)
    for i in range(tiras):
        t=(i+.5)/tiras-.5
        a=1/tiras-.001
        bloco(p,(t,.32,0) if not eixo else (0,.32,t),
              (a,.36,1) if not eixo else (1,.36,a),.03)

def fachada(p,n=6):
    bloco(p,(0,-.028,.046),(.997,.945,.904),.034)
    bloco(p,(0,.455,0),(1,.082,1),.027)
    bloco(p,(0,.375,.004),(.996,.048,.973),.027)
    for i in range(n):
        bloco(p,((i+.5)/n-.5,.081,-.42),(.63/n,.532,.081),.11)

def coluna(p):
    perfil(p,[(-.5,0,0,.5,.5),(-.414,0,0,.5,.5),(-.402,0,0,.39,.404),
        (-.36,0,0,.368,.393),(.229,0,0,.32,.363),(.274,0,0,.381,.402),
        (.314,0,0,.384,.406),(.351,0,0,.447,.441),(.437,0,0,.461,.449),
        (.459,0,0,.499,.5),(.495,0,0,.499,.5)],8,.19)
    for s in(-1,0,1):
        bloco(p,(s*.178,-.043,-.341),(.076,.539-.077*abs(s),.178))

def cordao(p):
    for j in (-1,1):
        haste(p,(-.478,.229*j,0),(.478,.229*j,0),.101,n=7)
    for s in(-1,1):
        bloco(p,(s*.478,0,0),(.043,.752,.24))

def cordilheira(p,ini,fim,y,z,a,b,n):
    # Linha em ondas desenhada diretamente no baixo-relevo.
    for j in range(n):
        l=ini+(fim-ini)*j/n;r=ini+(fim-ini)*(j+1)/n
        yl=y+a*sin(j*pi/5);yr=y+a*sin((j+1)*pi/5)
        p.face([(l,yl,z),(r,yr,z),(r,yr+b,z),(l,yl+b,z)],(0,0,-1))

def parede_mare():
    m=Modelo('Arquivoltas')
    aqua=m.tinta('Mar aberto','23666c')
    azul=m.tinta('Madrugada','133947')
    areia=m.tinta('Marfim',None)
    terracota=m.tinta('Sol','e8844e')
    # Perspectiva da câmera do menu: o eixo da visão encontra a parede à direita.
    for i in range(-2,6):
        x=.825+1.65*i
        perfil(aqua,[(.651,x,4.707,.677,.067),(2.489,x,4.707,.677,.067),
            (2.833,x,4.707,.598,.067),(3.113,x,4.707,.339,.067),(3.19,x,4.707,.12,.067)],8,.205)
        painel(azul,[(x+u,v,4.621) for u,v in [(-.6,.66),(.6,.66),(.6,2.303),(-.6,2.303)]],(0,0,-1),.029)
        pts=[(x-.675,.654,4.608),(x-.675,2.508,4.608)]
        pts.extend([(x-.675*cos(j*pi/12),2.508+.675*sin(j*pi/12),4.608)for j in range(1,13)])
        pts.append((x+.675,.654,4.608))
        curva(areia,pts,.028,5)
        bloco(areia,(x,2.397,4.61),(1.367,.071,.079))
        # Segmentos de um leque: a divisória até o centro e as hastes douradas.
        for j in range(1,8):
            a=pi*j/8
            painel(terracota,[(x+r*cos(a+t),2.44+r*sin(a+t),4.61)
                 for r,t in [(.189,-.049),(.58,-.032),(.58,.032),(.189,.049)]],(0,0,-1),.021)
        painel(areia,[(x+.181*cos(j*pi/9),2.437+.181*sin(j*pi/9),4.593)for j in range(10)],(0,0,-1),.033)
        for j in(-1,1):bloco(aqua,(x+j*.241,1.524,4.59),(.033,1.562,.065))
        for j in range(3):
            cordilheira((aqua,areia,terracota)[j],x-.594,x+.594,.811+j*.101,4.546,.032,.032,15)
    folha=m.tinta('Bromélias e brotos','329153')
    # Folhagem compacta num único grupo; o tronco e a copa móvel continuam separados.
    for i in range(18):
        t=i*2.3999
        h=.25+.08*(i%3) if i<12 else .51+.113*(i%4)
        raio=.42+.15*(i%3) if i<12 else .54+.19*(i%3)
        largura=.096+.074*(i%2)
        base=(2.30,.679,2.65) if i<12 else (2.51,3.46,2.65)
        def q(u,l):
            r=raio*u**1.28
            return add(base,(r*cos(t)-l*sin(t),h*(2.48*u-1.63*u*u),r*sin(t)+l*cos(t)))
        for a,b,u,v in ((0,.36,.024,largura),(.36,.71,largura,.086),(.71,.92,.086,.036),(.92,1,.036,.003)):
            g=[q(a,u),q(a,-u),q(b,-v),q(b,v)]
            hint=(-.53*cos(t),1,-.53*sin(t))
            folha.face(g,hint)
            folha.face(g,mul(hint,-1))
    return m

def vitrine(p):
    perfil(p,[(-.496,0,.043,.478,.394),(.342,0,.043,.48,.394),(.456,0,.043,.393,.394),(.49,0,.043,.202,.394)],8,.146)
    for i in range(-4,5):
        h=.621-.025*abs(i)
        friso(p,(i*.093,-.128,-.368),(.069,h,.226),.26)
    for i in(-1,1):
        bloco(p,(i*.443,-.04,-.33),(.026,.87,.241))

def gerar(c):
    m=lambda *a:c.molde('CidadeTeatro',*a)
    tablado(m('PisoLido','Preview floor'),18)
    fachada(m('ParedeNascente','Preview terrace wall'),13)
    coluna(m('PilastraCanela','Art Deco pilaster'))
    p=m('MeiaParede','Terrace dado band')
    bloco(p,(0,0,.116),(.982,.61,.478))
    for s in(-1,1):bloco(p,(0,s*.358,0),(.991,.248,.912))
    cordao(m('LinhaDeLuz','Neon accent coral|Neon accent cyan'))
    tablado(m('EstradoDaOrla','Piso da orla'),9,1)
    fachada(m('ParedeDaVitrine','Fachada da orla'),3)
    vitrine(m('VitrineDaOrla','Painel da fachada'))
    perfil(m('LinhaDaVitrine','Friso da fachada'),[(-.47,0,.043,.403,.43),(-.156,0,0,.5,.447),(.391,0,0,.483,.447),(.49,0,0,.443,.375)],8,.212)
    c.catalogo['Arquivoltas'].append(parede_mare())

