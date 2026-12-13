"""Aro chanfrado, painel de leitura linear e equipamentos de apoio da frota."""
from talha import *
from feirao import mercadoria
from rua import engradado

def volante():
    m=Modelo('VolanteDaCosta')
    p=m.tinta('Volante · aro, cubo e raios',None,BORRACHA)
    # Posição local em metros. Mãos continuam em (±.134, .04, 0).
    # O anel é fechado, engrossa nas pegas e se aplaina no ponto mais baixo.
    def fio(i,j):
        a=i*pi/16; b=j*pi/3
        r=.015+.004*max(0,1-abs(sin(a)-.24)*2.9)
        v=.15+r*cos(b)
        return (v*cos(a),max(-.132,.15*sin(a))+r*cos(b)*sin(a),r*sin(b))
    for i in range(32):
        for j in range(6):
            a=(i+.5)*pi/16; b=(j+.5)*pi/3
            p.face([fio(i,j),fio(i+1,j),fio(i+1,j+1),fio(i,j+1)],
                   (cos(a)*cos(b),sin(a)*cos(b),sin(b)),'couro')
    for s in(-1,1):
        for shape in (
              [(.037,.018),(.139,.031),(.15,.011),(.052,-.003)],
              [(.038,-.006),(.136,-.013),(.138,-.022),(.061,-.036),(.037,-.031)],
              [(.019,-.029),(.043,-.034),(.021,-.135),(.009,-.133)]):
            painel(p,[(x*s,y,.004)for x,y in shape],(0,0,-1),.012)
        for k in range(3):
            friso(p,(s*(.072+k*.016),.013+.002*k,.002),(.012,.01,.008),.56)
    torno(p,ORIGEM,[(-.02,.039),(-.015,.051),(.016,.061),(.025,.035),(.043,.032)],12,2,caps=True)
    aro(p,(0,0,-.02),.002,.03,.003,14,2)
    painel(p,[(-.019,.006,-.023),(.019,.006,-.023),(0,-.012,-.023)],(0,0,-1),.004)
    return m

def central(p):
    casco(p,[(-.47,0,-.036,.49,.341),(-.36,0,.019,.5,.408),(.12,0,0,.47,.451),
             (.41,0,-.098,.413,.34)],10,.32)
    for s in(-1,1):
        for i in range(5):
            bloco(p,(.398*s,(i-2)*.085-.051,-.477),(.088,.053,.051))
    painel(p,[(-.461,.255,-.581),(.461,.255,-.581),(.336,.421,-.581),(-.336,.421,-.581)],(0,0,-1),.612)

def gerador_sinal(p):
    perfil(p,[(-.48,0,0,.436,.384),(-.317,0,0,.499,.46),(.201,0,0,.489,.454),(.387,0,0,.408,.399)],10,.42)
    for i in range(-2,3):
        torre=i*.176
        perfil(p,[(.361,torre,0,.079,.314),(.48,torre,0,.064,.241)],6,.6)

def gerar(c):
    m=lambda *a:c.molde('CidadeCabine',*a)
    c.catalogo['CidadeCabine'].append(volante())
    central(m('CapelaDosMostradores','Painel'))
    p=m('FaixaDigital','Instrumentos')
    bloco(p,(0,-.25,0),(.993,.4,.654))
    for j in range(-10,11):
        h=.463 if j%5==0 else .245
        painel(p,[(j*.046+x,y,-.33) for x,y in ((-.013,.05),(.013,.05),(.013,h),(-.013,h))],(0,0,-1),.57)
    p=m('PonteiroDeFita','Velocímetro')
    painel(p,[(-.42,-.42,-.42),(.42,-.42,-.42),(.42,.128,-.42),(0,.47,-.42),(-.42,.128,-.42)],(0,0,-1),.82)
    p=m('RetrovisorCentral','Retrovisor interno')
    casco(p,[(-.39,0,-.046,.445,.344),(-.315,0,-.04,.497,.363),(.172,0,-.022,.41,.348),(.396,0,.02,.268,.255)],10,.33)
    friso(p,(0,.393,.232),(.15,.227,.523))
    p=m('PalhetaDupla','Palheta')
    haste(p,(-.495,-.36,.14),(.495,-.36,.14),.052,n=5)
    curva(p,[(-.465,-.31,.04),(-.201,.29,.04),(.201,.29,.04),(.465,-.31,.04)],.076,5)
    friso(p,(0,.31,.00),(.132,.195,.873))
    gerador_sinal(m('Giroflex','Lightbar|Lightbar red|Lightbar blue|Luz da ambulância'))
    p=m('Cavalete','Barrier leg')
    for s in(-1,1):
        haste(p,(0,.436,s*.046),(0,-.402,s*.393),.086,.095,5)
        bloco(p,(0,-.457,s*.39),(.27,.093,.243))
    bloco(p,(0,.392,0),(.312,.221,.217))
    p=m('Cancelada','Barrier beam')
    friso(p,ORIGEM,(.972,.805,.55))
    for s in(-1,1):
        bloco(p,(s*.474,0,0),(.048,.873,.685))
    p=m('Refletivo','Barrier stripe')
    for i in range(-2,3):
        painel(p,[(i*.184+x,y,-.068) for x,y in ((-.119,-.44),(-.02,-.44),(.119,.44),(.02,.44))],(0,0,-1),.136)
    engradado(m('CaixaDaTravessia','Dynamic event crate'),True)
    mercadoria(m('FreteLacrado','Cargo case'),True)
    p=m('Chapinha','Case stripe')
    friso(p,ORIGEM,(.946,.752,.611),.36)
    for s in(-1,1):
        torno(p,(s*.361,0,-.305),[(-.067,.05),(.044,.088)],6,2,caps=True)

