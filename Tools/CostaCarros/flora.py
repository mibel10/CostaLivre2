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


def ramagem(p, ramo=False, leve=False):
    # O mesmo arranjo de cachos define os dois orçamentos. Não converter
    # uma copa florida em bola ou cartão plano quando a câmera recua.
    def nuvem(centro,raios,fase,grupo):
        if leve:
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
        if not leve:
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
    if leve:
        perfil(p,[(-.5,0,0,.465,.456),(.108,-.042,.064,.31,.291),
                  (.5,.027,-.072,.19,.18)],6,.97,'fuste')
        return
    perfil(p,[(-.5,0,0,.469,.456),(-.408,.009,-.025,.354,.38),
              (.021,-.066,.048,.29,.285),(.25,.048,.038,.28,.292),
              (.5,.027,-.072,.167,.181)],8,.97,'fuste')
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


def fronde(nome, distante=False, leve=False, afilar=False):
    m = Modelo(nome)
    p = m.tinta(nome)
    # Os folíolos saem aos pares da quilha. A distância só apaga os
    # recortes entre eles. Todos os perfis passam pelo arco alto (t=.43).
    cortes = [0,.22,.43,.74,1] if leve else [0,.10,.22,.32,.43,.54,.64,.74,.87,1]
    t = cortes
    if distante:
        t = [0,.43,.74,1] if leve else [0,.22,.43,.64,.87,1]

    def nervura(u):
        return .064*u*u,-.55+1.026*sin(pi*u)-.874*u*u,u-.5

    def borda(u,s):
        w = .035+.576*sin(pi*u)**.77
        return add(nervura(u),(w*s,.035*sin(5*u+s)-.344*w,.266*w+.049*u))

    def bico(a,b,s):
        return add(borda(mix(a,b,.73),s),(.024*s,-.036,.058))

    def ombro(u,s):
        if u==1:return bico(cortes[-2],1,s)
        if leve and u==.74:return bico(.43,.74,s)
        if not leve and u==.64:return bico(.64,.74,s)
        return borda(u,s)

    def lamina(v):
        for sinal in (1,-1):p.face(v,(0,sinal,0))

    for s in (-1,1):
        for a,b in zip(t,t[1:]):
            A,B = nervura(a),nervura(b)
            if distante:
                # Um único pé na quilha. Guardar as duas pontas originais,
                # pois definem o comprimento da folha vista de cima.
                X,Y = ombro(a,s),ombro(b,s)
                lamina([A,Y,B] if afilar and a==0 else [A,X,Y,B])
            else:
                # Bico puxado pelo vento, com uma fenda antes do próximo folíolo.
                X,Y = borda(a,s),borda(b,s)
                ponta = bico(a,b,s)
                dente = lerp(B,Y,.63+.09*sin(12*b+s))
                lamina([A,X,ponta])
                if afilar and b==1:
                    lamina([A,ponta,B])
                else:
                    lamina([A,ponta,dente])
                    lamina([A,dente,B])

    def broto(u,s):
        return (.49*u+(.017+.236*sin(pi*u))*s,
                -.55+1.01*sin(1.87*u)-.121*u*u-.081*s*sin(pi*u),
                .174*u+.27*u*u-.5)
    faixa = [0,1/3,2/3,1] if leve else [0,.2,.4,.6,.8,1]
    if distante and not leve:faixa = [0,.4,.8,1]
    for a,b in zip(faixa,faixa[1:]):
        if distante and leve and a==0:
            lamina([nervura(0),broto(b,-1),broto(b,1)])
        elif distante and leve and b==1:
            lamina([broto(a,1),broto(a,-1),broto(b,1)])
        else:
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
    lados = 8 if leve else 20
    aneis = [(.25,.89),(.63,1)] if leve else [(.19,.69),(.47,1),(.72,.85)]
    anel = []
    for h,r in aneis:
        camada = []
        for j in range(lados):
            t = DOIS_PI*j/lados + (.27 if leve and h>.5 else 0)
            d = r*(.877+.088*cos(5*t)+.033*sin(3*t))
            camada.append((d*cos(t),h+.13*sin(3*t)+.046*cos(7*t),d*sin(t)))
        anel.append(camada)
    for j in range(lados):
        k = (j+1)%lados
        t = DOIS_PI*(j+.5)/lados
        p.face([(0,0,0),anel[0][j],anel[0][k]],(0,-1,0),'base')
        for a,b in zip(anel,anel[1:]):
            p.face([a[j],a[k],b[k],b[j]],(cos(t),0,sin(t)),'borda')
        p.face([(.044,1,-.09),anel[-1][k],anel[-1][j]],(0,1,0),'borda')


def casca_distante(nome, perto, limite):
    """Casca convexa aproximada dos próprios cachos, em milímetros.

    Começa em um tetraedro. Acrescenta os seis extremos de tela e depois
    o vértice mais para fora de uma face, até atingir o orçamento. Assim
    cada galho distante acompanha a própria sombra e não vira uma esfera.
    """
    pontos = sorted({p for tri,_,_ in perto.faces for p in tri})
    a,b = pontos[0],pontos[-1]
    def alcance(q):
        n=cross(sub(q,a),sub(b,a))
        return dot(n,n)
    c = max(pontos,key=alcance)
    n = cross(sub(c,a),sub(b,a))
    d = max(pontos,key=lambda q:abs(dot(n,sub(q,a))))
    centro = tuple(sum(vals)/4 for vals in zip(a,b,c,d))

    def orientada(x,y,z):
        normal = cross(sub(y,x),sub(z,x))
        assert dot(normal,normal)>0
        return (x,y,z) if dot(normal,sub(centro,x))<0 else (x,z,y)

    faces=[orientada(*v) for v in ((a,b,c),(a,b,d),(b,c,d),(c,a,d))]
    extremos = [max(pontos,key=lambda v:v[i]*s) for i in range(3) for s in (1,-1)]
    while len(faces)<limite:
        planos = [(x,cross(sub(y,x),sub(z,x))) for x,y,z in faces]
        if extremos:
            q = extremos.pop()
        else:
            erro,q = max((dot(unit(n),sub(q,x)),q) for x,n in planos for q in pontos)
            if erro<1:break
        borda=set()
        restantes=[]
        for face,(x,n) in zip(faces,planos):
            if dot(n,sub(q,x))<=0:
                restantes.append(face)
                continue
            for u,v in zip(face,(face[1],face[2],face[0])):
                if (v,u) in borda:borda.remove((v,u))
                else:borda.add((u,v))
        faces=restantes+[orientada(u,v,q) for u,v in sorted(borda)]
    assert len(faces)<=limite
    m=Modelo(nome)
    p=m.tinta(nome)
    for face in faces:
        p.face([mul(v,.001) for v in face],sub(face[0],centro),'casca')
    normalizar(p)
    return m


def gerar(c):
    # O álbum móvel só contém as chaves que as seleções de Android usam;
    # o catálogo principal conserva também os moldes de recuperação.
    def grupo(leve):
        album='CidadeFloraLeve' if leve else 'CidadeFlora'
        def m(id,nomes,form='Cube',cond=''):
            if not leve:return c.molde(album,id,nomes,form,cond)
            modelo=Modelo(id)
            c.catalogo[album].append(modelo)
            p=modelo.tinta(id)
            c.moldes.append((p,(1,2 if form=='Cylinder' else 1,1)))
            return p

        fuste(m('AmendoeiraTronco','Tronco de amendoeira'),leve)
        madeira(m('Tronco','Tree trunk','Cylinder','tamanho.x >= .24f'),leve)
        palmeira(m('CoqueiroMovel','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f && Application.isMobilePlatform'),
                 3 if leve else 4,6)
        if not leve:
            palmeira(m('Coqueiro','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f'),7,8)
        grande=m('Ipe','Tree crown','Sphere','tamanho.x >= 3f')
        pequena=m('IpeGalho','Tree crown','Sphere','tamanho.x < 3f')
        ramagem(grande,False,leve)
        ramagem(pequena,True,leve)
        restinga(m('Folhagem','Folhas costeiras'),leve,costeira=True)
        p=m('Jardineira','Terrace planter|Boulevard planter|Jardim da vila')
        perfil_caixa=[(-.49,0,0,.403,.402),(-.408,0,0,.401,.4),(-.37,0,0,.454,.452),
                      (.282,0,0,.471,.471),(.31,0,0,.5,.5),(.48,0,0,.5,.5),(.49,0,0,.428,.428),(.45,0,0,.424,.424)]
        perfil(p,[perfil_caixa[i] for i in (0,2,4,5,6)] if leve else perfil_caixa,8,.27)
        p=m('Terra','Planter soil')
        perfil(p,[(-.5,0,0,.434,.434),(.41,0,0,.49,.49),(.5,0,0,.441,.441)],6 if leve else 8,.28)
        if not leve:c.catalogo[album]+=[fronde('Palma'),fronde('PalmaLonge',True)]
        c.catalogo[album]+=[fronde('PalmaMovel',leve=True,afilar=leve),
                            fronde('PalmaLongeMovel',True,True,leve)]
        f=fronde('PalmaMenu',leve=leve,afilar=leve)
        p=m('PalmaMenu','Preview palm frond')
        p.faces=list(next(iter(f.faces.values())).faces)
        re=Modelo('Bromelia')
        restinga(re.tinta('Bromelia'),leve)
        am=Modelo('Amendoeira')
        amendoeira(am.tinta('Amendoeira'),leve)
        c.catalogo[album]+=[casca_distante('CopaDistante',grande,52 if leve else 64),
                            casca_distante('GalhoDistante',pequena,44 if leve else 58),re,am]
    grupo(False)
    grupo(True)


if __name__=='__main__':
    # Regeração isolada, sem regravar seletores ou os demais álbuns.
    colecao=Colecao()
    gerar(colecao)
    for p,s in colecao.moldes:normalizar(p,s)
    for grupo,modelos in colecao.catalogo.items():abrir(gravar(grupo,*modelos))
