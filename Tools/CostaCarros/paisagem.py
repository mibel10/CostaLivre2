"""Cais, sede e equipamento de cena sem personagens, sons ou lógica de evento."""
from talha import *
from cenario import tablado,fachada
from palco import barricada

def trelica(p,n,vertical=False):
    def eixo(x,y,z):return (y,x,z) if vertical else (x,y,z)
    for s in(-1,1):
        bloco(p,eixo(0,s*.437,0),eixo(.986,.119,.67))
        bloco(p,eixo(s*.484,0,0),eixo(.031,.98,.959))
    for i in range(n):
        l=-.485+i*.97/n;r=l+.97/n
        e=.44*(1 if i%2==0 else -1)
        painel(p,[eixo(x,y,-.214) for x,y in [(l,e),(r-.009,-e),(r+.009,-e),(l+.012,e)]],(0,0,-1),.424)

def cavaletes():
    m=Modelo('CavaletesDeSupino')
    a=m.tinta('Quadro de aço',None,METAL)
    b=m.tinta('Discos e ponteiras','15202a',BORRACHA)
    for s in(-1,1):
        x=s*.49
        bloco(a,(x,.06,-.46),(.097,.114,.72))
        haste(a,(x,.068,-.50),(x,1.021,-.50),.047,n=6)
        haste(a,(x,.111,-.743),(x,.486,-.501),.021,n=6)
        bloco(a,(x,1.013,-.50),(.073,.061,.131))
        bloco(a,(x,1.054,-.452),(.073,.055,.027))
        for z in(-.82,-.10):bloco(b,(x,.055,z),(.106,.11,.079))
        for q in(-.453,.681):
            if s==1:bloco(a,(0,.091,q),(.57,.159,.091))
            bloco(b,(s*.242,.104,q),(.121,.208,.128))
        for j in range(2):torno(b,(s*(.72+j*.125),1.05,-.50),
            [(-.043,.157),(-.031,.17),(.032,.17),(.046,.154)],12,0,caps=True)
    return m

def balaustre(p,n,virado=False):
    def eixo(x,y,z):return (z,y,x) if virado else (x,y,z)
    bloco(p,eixo(0,.435,0),eixo(.999,.13,.826))
    bloco(p,eixo(0,.125,0),eixo(.986,.079,.619))
    w=.69/n
    for i in range(n):
        x=(i+.5)/n-.5
        bloco(p,eixo(x,-.052,0),eixo(w*.139,.897,.597))
        bloco(p,eixo(x,-.414,0),eixo(w*.176,.173,.935))
        bloco(p,eixo(x,.329,0),eixo(w*.151,.082,.677))

def gerar(c):
    m=lambda *a:c.molde('CidadePassarela',*a)
    for identidade,compr,f,cond in [('BalaustreLongo',15,False,'tamanho.x >= 20f'),('BalaustreVertical',13,True,'tamanho.z >= 20f'),
            ('BalaustreDaVila',5,False,'tamanho.x > tamanho.z'),('BalaustreDoCais',4,True,'tamanho.z >= tamanho.x')]:
        balaustre(m(identidade,'Guarda de madeira','Cube',cond),compr,f)
    c.catalogo['CidadePassarela'].append(cavaletes())
    m=lambda *a:c.molde('CidadeLuzes',*a)
    p=m('PlacaDeCalado','Placa do desafio de Calado')
    friso(p,ORIGEM,(.98,.879,.784))
    for s in(-1,1):
        bloco(p,(s*.462,0,-.102),(.039,.985,.714))
    p=m('PedestalDeCalado','Suporte da placa de Calado')
    torno(p,ORIGEM,[(-.498,.484),(-.409,.481),(-.398,.292),(.351,.312),
        (.371,.428),(.473,.414),(.49,.295)],8,caps=True)
    tablado(m('PalcoPortatil','Tablado do refrão'),10)
    p=m('LinhaDeCobre','Borda de cobre')
    bloco(p,(0,0,0),(.985,.604,.745))
    for s in(-1,1):bloco(p,(s*.451,0,0),(.086,.938,.88))
    trelica(m('TrelicaSuperior','Travessa superior'),14)
    trelica(m('TrelicaLateral','Coluna da travessa'),9,True)
    p=m('DifusorAcustico','Painel acústico')
    bloco(p,(0,0,.189),(.986,.985,.529))
    for j in range(-4,5):
        bloco(p,(j*.1065,0,-.124),(.085,.957,.69-.128*(j%3)))
    p=m('AcabamentoDoDifusor','Remate do painel')
    friso(p,ORIGEM,(.988,.675,.786))
    for s in(-1,1):bloco(p,(s*.446,0,0),(.087,.929,.941))
    p=m('RefletorDePalco','Carcaça da luminária')
    torno(p,ORIGEM,[(-.49,.406),(-.412,.448),(-.368,.348),(-.18,.387),
        (.136,.392),(.188,.325),(.389,.375),(.472,.294)],10,2,caps=True)
    for s in(-1,1):bloco(p,(s*.397,.184,0),(.094,.547,.301))
    bloco(p,(0,.435,0),(.884,.099,.306))
    p=m('OticaDoRefletor','Indicador da luminária')
    torno(p,ORIGEM,[(-.469,.185),(-.316,.4),(.058,.496),(.417,.45)],10,2,caps=True)
    m=lambda *a:c.molde('CidadeBaile',*a)
    p=m('ConeRefletor','Cone 1|Cone 2','Cylinder')
    bloco(p,(0,-.436,0),(.98,.125,.98))
    torno(p,ORIGEM,[(-.408,.415),(-.335,.40),(-.259,.333),(-.101,.258),
        (-.073,.273),(.061,.225),(.077,.212),(.36,.113),(.453,.095),(.47,.045),(.334,.036)],10)
    barricada(m('BarreiraDaPraca','Barreira 1|Barreira 2'))
    p=m('PilarDoFrevo','Pilar esquerdo|Pilar direito')
    torno(p,ORIGEM,[(-.499,.50),(-.454,.493),(-.43,.421),(-.426,.29),(.29,.308),
        (.337,.427),(.37,.448),(.402,.386),(.427,.485),(.491,.487)],9,caps=True)
    for y in(-.371,.224):
        torno(p,(0,y,0),[(-.017,.289),(0,.389),(.022,.305)],9)
    p=m('Cortejo','Arco superior')
    for i in range(12):
        x=i*.082-.451
        y=.08-.052*(i%2)
        painel(p,[(x+a,y+b,-.348) for a,b in [(-.04,.332),(.04,.332),(.03,-.14),(0,-.419),(-.03,-.14)]],(0,0,-1),.641)
    bloco(p,(0,.358,0),(.999,.18,.976))
    bloco(p,(0,.063,0),(.998,.248,.525))
    fachada(m('CasaDeBloco','Sede do clube'),7)
    tablado(m('TaboasDoClube','Terraço do clube'),12)
    p=m('MarquiseDaSede','Faixa do clube')
    friso(p,ORIGEM,(.97,.83,.84),.097)
    for s in(-1,1):
        bloco(p,(s*.446,0,0),(.068,.984,.965))

