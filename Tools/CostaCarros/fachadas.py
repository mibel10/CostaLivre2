"""Ferragens, coberturas e adereços estáticos do eixo industrial de Calado."""
from talha import *
from cenario import tablado

def porta(p,n):
    bloco(p,(0,0,.154),(.964,.982,.584))
    for i in range(n):
        y=(i+.5)/n-.5
        painel(p,[(-.456,y-.365/n,-.376),(.456,y-.365/n,-.376),(.456,y+.499/n,-.276),(-.456,y+.499/n,-.276)],
            (0,.13,-1),.221)
    for s in(-1,1):
        bloco(p,(s*.473,0,0),(.05,1,.921))

def letreiro(p):
    perfil(p,[(-.47,0,0,.411,.422),(-.414,0,0,.413,.476),(-.292,0,0,.422,.499),(.288,0,0,.426,.499),
        (.419,0,0,.429,.476),(.468,0,0,.431,.428)],8,.066)
    for s in(-1,1):
        bloco(p,(0,s*.391,0),(.991,.077,.888))
        for i in range(3):
            bloco(p,(0,s*(.148-.145*i),s*(.473-.004*abs(1-i))),(.972,.053,.039))
def moldura(p):
    for s in(-1,1):
        bloco(p,(0,s*.465,0),(.978,.065,.913))
        bloco(p,(s*.449,0,.13),(.092,.92,.725))
    bloco(p,(0,0,.369),(.971,.931,.213))

def cobertura(p):
    bloco(p,(0,.192,0),(.994,.584,.98),.017)
    bloco(p,(0,-.281,0),(.913,.435,.925),.025)
    for s in(-1,1):
        bloco(p,(0,.021,.48*s),(.988,.893,.038))

def gerar(c):
    m=lambda *a:c.molde('CidadeCalado',*a)
    letreiro(m('BalaoDaCosta','Moldura do letreiro de Calado|Safehouse sign'))
    p=m('PilonDaCosta','Suporte do letreiro de Calado')
    perfil(p,[(-.5,0,0,.49,.49),(-.381,0,0,.491,.491),(-.37,0,0,.346,.36),
        (.264,0,0,.334,.35),(.298,0,0,.448,.413),(.31,0,0,.416,.42),(.478,0,0,.418,.417)],8,.235)
    tablado(m('TabladoDoMirante','Mirante da Orla · deck'),11,1)
    porta(m('CortinaDeAco','Padaria • cortina de aço'),14)
    p=m('FechoBoleado','Travessa')
    friso(p,ORIGEM,(.998,.7,.847))
    for i in(-1,1):
        bloco(p,(i*.3,0,0),(.101,.944,.922))
    moldura(m('Caixilharia','Loading frame|Steel window frame'))
    friso(m('VidroCanal','Frosted glass'),ORIGEM,(1,.88,.96),.093)
    cobertura(m('BeiralDaCasa','Robbery roof|House roof'))
    p=m('LintelDaVila','House front lintel')
    friso(p,ORIGEM,(.944,.914,.668))
    for i in(-1,1):
        bloco(p,(0,.413*i,0),(1,.161,1))
    p=m('Passadeira','Living room carpet|Bedroom carpet')
    bloco(p,ORIGEM,(.883,.99,.972),.085)
    for i in(-1,1):
        bloco(p,(i*.428,-.061,0),(.089,.845,.968))
        for j in range(-6,7):
            bloco(p,(i*.479,-.20,.072*j),(.041,.46,.023),.09)
    p=m('ChapaAntiderrapante','Utility metal plate')
    bloco(p,(0,-.229,0),(.99,.499,.99))
    for i in range(-3,4):
        for j in range(-2,3):
            y=.156; x=i*.127; z=j*.181
            u,v=(.043,.022) if(i+j)%2 else(.021,.067)
            perfil(p,[(.0,x,z,u,v),(.368,x,z,u*.69,v*.57)],4)
    friso(m('EspelhoDeTabela','Backboard'),ORIGEM,(.996,.931,.723),.091)

