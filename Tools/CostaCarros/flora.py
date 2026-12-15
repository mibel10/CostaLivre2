"""Vegetação de Santa Luz. Os dois níveis compartilham as raízes e a silhueta.

Cada peça tem uma única tinta opaca herdada do cenário. As lâminas são
bifaciais por geometria: não dependem de recorte alfa nem de shader especial.
"""
from talha import *


def tufo(p, centro, raios, lados, aneis, fase, grupo):
    """Lóbulo fechado, com a barriga perto da luz e vinco na face inferior."""
    x,y,z = centro
    rx,ry,rz = raios
    camadas = []
    for a,r in aneis:
        camada = []
        for j in range(lados):
            t = fase + DOIS_PI*j/lados
            f = r*(1 + .072*cos(3*t+fase) + .048*sin(5*t-a))
            camada.append((x + rx*(f*cos(t)+a*.11),
                           y + ry*(a + .096*sin(3*t+.3)*r),
                           z + rz*(f*sin(t)-a*.07)))
        camadas.append(camada)
    baixo = (x-rx*.11,y-ry,z+rz*.07)
    alto = (x+rx*.11,y+ry,z-rz*.07)
    for j in range(lados):
        k = (j+1)%lados
        p.face([baixo,camadas[0][j],camadas[0][k]],(0,-1,0),grupo)
        for a,b in zip(camadas,camadas[1:]):
            t = fase + DOIS_PI*(j+.5)/lados
            p.face([a[j],b[j],b[k],a[k]],(cos(t),0,sin(t)),grupo)
        p.face([alto,camadas[-1][j],camadas[-1][k]],(0,1,0),grupo)


def ramagem(p, ramo=False, leve=False, distante=False):
    # O mesmo arranjo de cachos define os três orçamentos. Não converter
    # uma copa florida em bola ou cartão plano quando a câmera recua.
    def nuvem(centro,raios,fase,grupo):
        if distante:
            lados,aneis = 4,[(.04,1.06)]
        elif leve:
            lados,aneis = 5,[(-.44,.9),(.59,.9)]
        else:
            lados,aneis = 6,[(-.71,.66),(.04,1),(.62,.84),(.91,.47)]
        tufo(p,centro,raios,lados,aneis,fase,grupo)
    nuvem((0,-.069,0),(.405,.385,.389),.27,'miolo')
    n = 5 if ramo else 6
    for j in range(n):
        t = DOIS_PI*j/n + (.58 if ramo else .05)
        d = .258 + .031*cos(3*t)
        c = (d*cos(t),.164*sin(2*t+.5),d*sin(t))
        nuvem(c,(.236+.022*sin(t),.251+.037*cos(t),.243),t,('cacho',j))
        if not (leve or distante):
            ponta = add(c,(.117*cos(t),.161,.11*sin(t)))
            tufo(p,ponta,(.153,.121,.143),4,[(-.46,.82),(.56,.76)],t+.21,('flor',j))
    nuvem((.063,.213,-.057),(.289,.256,.304),.57,'cimeira')


def madeira(p, leve=False):
    # Sapopemas na base e bifurcação sob a copa. Normalizado antes de entrar
    # em Part() para manter a altura livre e o diâmetro do cilindro original.
    anel = [(-1,0,0,.47,.48),(-.78,.014,-.023,.339,.343),
            (-.153,-.047,.005,.289,.311),(.31,.061,.023,.267,.262),
            (.69,.033,-.013,.235,.226),(1,-.114,.095,.129,.152)]
    perfil(p,anel[::2]+[anel[-1]] if leve else anel,6 if leve else 8,.88,'cerne')
    for j in range(3 if leve else 4):
        t = DOIS_PI*j/(3 if leve else 4)+.37
        haste(p,(.013,.224+j*.083,0),(.398*cos(t),.813+.04*j,.421*sin(t)),
              .152,.067,4 if leve else 5,('galho',j))
    if not leve:
        for j in range(4):
            t = j*pi/2+.6
            perfil(p,[(-1,.345*cos(t),.345*sin(t),.133,.136),
                      (-.472,.161*cos(t),.161*sin(t),.071,.058)],4,.75,('raiz',j))


def fuste(p,leve=False):
    # Forma de barril com sulcos no pé e galhos-guia em leque.
    perfil(p,[(-.5,0,0,.469,.456),(-.408,.009,-.025,.354,.38),
              (.021,-.066,.048,.29,.285),(.25,.048,.038,.28,.292),
              (.5,.027,-.072,.167,.181)],5 if leve else 8,.97,'fuste')
    if not leve:
        for j in range(3):
            t=j*DOIS_PI/3+.47
            haste(p,(0,.173,0),(.398*cos(t),.493,.373*sin(t)),.153,.086,4)


def palmeira(p, degraus, lados):
    # Cicatrizes das folhas mais comprimidas sob o palmito. Deslocamento
    # contido na seção do tronco; a inclinação global vem de CostaCity.
    anel = [(-1,0,0,.5,.5),(-.86,.012,0,.405,.394)]
    for j in range(degraus):
        t = j/degraus
        y = -.73+1.47*(1-(1-t)**1.26)
        r = .405-.137*t
        x,z = .044*sin(pi*2*t),-.034*sin(t*pi)
        anel.extend([(y-.027,x,z,r-.027,r-.02),(y,x,z,r+.021,r+.037)])
    anel.extend([(.76,-.008,.013,.288,.28),(.945,.016,0,.424,.416),(1,0,0,.381,.373)])
    perfil(p,anel,lados,.99,'coqueiro')


def fronde(nome, distante=False, leve=False):
    m = Modelo(nome)
    p = m.tinta(nome)
    # Os folíolos saem aos pares da quilha. A distância só apaga os
    # recortes entre eles. Todos os perfis passam pelo arco alto (t=.43).
    if distante:
        t = [0,.43,.74,1] if leve else [0,.22,.43,.58,.77,1]
    else:
        t = [0,.22,.43,.74,1] if leve else [0,.10,.22,.32,.43,.54,.64,.74,.87,1]

    def nervura(u):
        return .064*u*u,-.55+1.026*sin(pi*u)-.874*u*u,u-.5

    def borda(u,s):
        w = .035+.576*sin(pi*u)**.77
        return add(nervura(u),(w*s,.035*sin(5*u+s)-.344*w,.266*w+.049*u))

    def lamina(v):
        for sinal in (1,-1):p.face(v,(0,sinal,0))

    for s in (-1,1):
        for a,b in zip(t,t[1:]):
            A,B = nervura(a),nervura(b)
            X,Y = borda(a,s),borda(b,s)
            if distante:
                lamina([A,X,Y,B])
            else:
                # Bico puxado pelo vento, com uma fenda antes do próximo folíolo.
                ponta = add(borda(mix(a,b,.73),s),(.024*s,-.036,.058))
                dente = lerp(B,Y,.63+.09*sin(12*b+s))
                lamina([A,X,ponta])
                lamina([A,ponta,dente])
                lamina([A,dente,B])

    def broto(u,s):
        return (.49*u+(.017+.236*sin(pi*u))*s,
                -.55+1.01*sin(1.87*u)-.121*u*u-.081*s*sin(pi*u),
                .174*u+.27*u*u-.5)
    passos = (2 if leve else 3) if distante else (3 if leve else 5)
    for j in range(passos):
        a,b = j/passos,(j+1)/passos
        lamina([broto(a,1),broto(a,-1),broto(b,-1),broto(b,1)])
    return m


def restinga(p, leve=False, costeira=False):
    # Roseta de bromélia. O vinco central separa as duas faces sob o sol
    # baixo. A bainha emerge do solo e a ponta se recurva para fora.
    n = (5 if leve else 7) if costeira else (7 if leve else 11)
    for j in range(n):
        t = j*2.39996
        alto = .56-.27*(j/(n-1))+.037*sin(5*t)
        raio = .151+.283*(j/(n-1))
        largura = (.085 if leve else .069)+.017*cos(7*t)
        def ponto(d,h,w):
            return (d*cos(t)-w*sin(t),h,d*sin(t)+w*cos(t))
        raiz = ponto(.012,0,0)
        nervo = ponto(.29*raio,alto*.7,0)
        ponta = ponto(raio,alto*(1-.37*j/(n-1)),.029*cos(j))
        for s in (-1,1):
            aba = ponto(raio*.39,alto*.72,s*largura)
            for f in ((raiz,nervo,aba),(nervo,ponta,aba)):
                normal = cross(sub(f[1],f[0]),sub(f[2],f[0]))
                for sinal in (-1,1):p.face(f,mul(normal,sinal))
    if not costeira:
        # Brácteas novas, recolhidas no copo central.
        for j in range(3 if not leve else 2):
            t = DOIS_PI*j/(2 if leve else 3)
            a,b = cos(t),sin(t)
            perfil(p,[(.107,.01*a,.01*b,.019,.019),(.399,.036*a,.036*b,.049,.049),
                      (.559-.04*j,.084*a,.084*b,.006,.006)],4,.96,('miolo',j))


def amendoeira(p,leve=False):
    # Andares em guarda-sol de Terminalia catappa, base em y=0 e altura 1.
    # Sulcos radiais e pontas de ramos irregulares; silhueta sem transparência.
    lados = 10 if leve else 20
    aneis = [(.28,.88),(.57,1)] if leve else [(.19,.69),(.47,1),(.72,.85)]
    anel = []
    for h,r in aneis:
        camada = []
        for j in range(lados):
            t = DOIS_PI*j/lados
            d = r*(.877+.088*cos(5*t)+.033*sin(3*t))
            camada.append((d*cos(t),h+.087*sin(4*t)+.06*cos(7*t),d*sin(t)))
        anel.append(camada)
    for j in range(lados):
        k = (j+1)%lados
        t = DOIS_PI*(j+.5)/lados
        p.face([(0,0,0),anel[0][j],anel[0][k]],(0,-1,0),'base')
        for a,b in zip(anel,anel[1:]):
            p.face([a[j],a[k],b[k],b[j]],(cos(t),0,sin(t)),'borda')
        p.face([(.044,1,-.09),anel[-1][k],anel[-1][j]],(0,1,0),'topo')


def gerar(c):
    def m(id,nomes,form='Cube',cond=''):return c.molde('CidadeFlora',id,nomes,form,cond)
    fuste(m('AmendoeiraTronco','Tronco de amendoeira'))
    madeira(m('Tronco','Tree trunk','Cylinder','tamanho.x >= .24f'))
    palmeira(m('CoqueiroMovel','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f && Application.isMobilePlatform'),4,6)
    palmeira(m('Coqueiro','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f'),7,8)
    ramagem(m('Ipe','Tree crown','Sphere','tamanho.x >= 3f'))
    ramagem(m('IpeGalho','Tree crown','Sphere','tamanho.x < 3f'),True)
    restinga(m('Folhagem','Folhas costeiras'),costeira=True)
    p=m('Jardineira','Terrace planter|Boulevard planter|Jardim da vila')
    perfil(p,[(-.49,0,0,.403,.402),(-.408,0,0,.401,.4),(-.37,0,0,.454,.452),
              (.282,0,0,.471,.471),(.31,0,0,.5,.5),(.48,0,0,.5,.5),(.49,0,0,.428,.428),(.45,0,0,.424,.424)],8,.27)
    p=m('Terra','Planter soil')
    perfil(p,[(-.5,0,0,.434,.434),(.41,0,0,.49,.49),(.5,0,0,.441,.441)],8,.28)
    f=fronde('Palma');l=fronde('PalmaLonge',True)
    c.catalogo['CidadeFlora']+=[f,l,fronde("PalmaMovel",leve=True),fronde("PalmaLongeMovel",True,True)]
    p=m('PalmaMenu','Preview palm frond')
    p.faces=list(next(iter(f.faces.values())).faces)
    co=Modelo('CopaDistante');p=co.tinta('CopaDistante')
    ramagem(p,distante=True);normalizar(p)
    re=Modelo('Bromelia');p=re.tinta('Bromelia');restinga(p)
    am=Modelo('Amendoeira');amendoeira(am.tinta('Amendoeira'))
    c.catalogo['CidadeFlora']+=[co,re,am]


if __name__=='__main__':
    # Regeração isolada, sem regravar seletores ou os demais álbuns.
    colecao=Colecao()
    gerar(colecao)
    for p,s in colecao.moldes:normalizar(p,s)
    for grupo,modelos in colecao.catalogo.items():abrir(gravar(grupo,*modelos))
