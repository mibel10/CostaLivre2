"""Copas, frondes e folhagem de restinga. O vento e os LOD continuam com o jogo."""
from talha import *

def ramagem(p,modo=0):
    # Copa irregular: massas achatadas que deixam reentrâncias na silhueta.
    def grupo(x,y,z,rx,ry,rz,n,g):
        q=[(-.93,.28),(-.49,.87),(.20,1),(.84,.57),(.97,.24)] if n>=7 else [(-.79,.46),(0,1),(.89,.47)]
        perfil(p,[(y+ry*h,x+rx*h*.13,z-rz*h*.09,rx*r,rz*r,h*.15)for h,r in q],n,.92,g)
    if modo==2:
        grupo(0,0,0,.44,.49,.51,5,'distancia')
        for s in(-1,1):grupo(.29*s,-.09*s,.032,.245,.336,.327,4,('b',s))
        return
    grupo(0,-.044,0,.423,.393,.41,8,'base')
    n=7 if modo==0 else 5
    for j in range(n):
        t=DOIS_PI*j/n+modo*.93
        r=.278+sin(j*8.31)*.03
        grupo(cos(t)*r,.175*sin(j*3.339+modo*2),sin(t)*r,.233+.035*cos(j),.25+.05*sin(j),.218,6,('r',j))
    grupo(.041,.251,-.029,.291,.272,.32,7,'top')
    for j in range(4):
        t=j*2.18+modo*1.22
        grupo(.36*cos(t),.15+.157*sin(j*3.97),.319*sin(t),.128,.122,.132,5,('l',j))

def palmeira(p,leve=False):
    cont=[(-1,.5),(-.82,.398)]
    for j in range(4 if leve else 7):
        y=-.675+j*1.56/(4 if leve else 7)
        r=.372-.056*y
        cont.extend([(y-.012,r),(y,r+.041)])
    cont.extend([(.76,.31),(.94,.448),(1,.438)])
    torno(p,ORIGEM,cont,6 if leve else 8,1,'coco',caps=True)

def fronde(nome,distante=False,leve=False):
    m=Modelo(nome)
    p=m.tinta(nome)
    def meio(t):
        return .064*t*t, -.55+1.026*sin(pi*t)-.874*t*t, t-.5
    def folha(a,b,c,d):
        p.face([a,b,c,d],(0,1,0));p.face([a,b,c,d],(0,-1,0))
    if distante:
        def q(t,s):return add(meio(t),(s*(.041+.522*abs(sin(pi*t))**.7),0,0))
        for j in range(4):
            a=j/4;b=a+.25
            folha(q(a,1),q(a,-1),q(b,-1),q(b,1))
    else:
        n=4 if leve else 9
        for j in range(n):
            a=j/n;b=(j+1)/n;t=(a+b)/2
            P=meio(a);Q=meio(b)
            folha(add(P,(-.029,0,0)),add(P,(.029,0,0)),add(Q,(.023,0,0)),add(Q,(-.023,0,0)))
            for s in (-1,1):
                l=(.049+.576*sin(pi*t)**.759)*(.99+.08*sin(43*j+s))
                arrasto=.088+.09*t
                v=add(meio(t),(.95*l*s,-l*.293-.03,arrasto+.014))
                r=add(meio(t),(l*s,-l*.29-.031,arrasto-.046))
                folha(P,Q,v,r)
        # Broto erguido: um segundo leque mais curto emerge no mesmo pecíolo.
        def g(t,s):
            curva=.174*t+.27*t*t
            return .49*t+(.017+.236*sin(pi*t))*s,-.55+1.01*sin(1.87*t)-.121*t*t-.081*s*sin(pi*t),curva-.5
        for j in range(3 if leve else 5):
            a=j/(3 if leve else 5);b=(j+1)/(3 if leve else 5)
            folha(g(a,1),g(a,-1),g(b,-1),g(b,1))
    return m

def restinga(p,n=11):
    for j in range(n):
        t=j*2.39996;h=.26+.34*(j%3)*.5;raio=.29+.044*(j%4);larg=.052+.038*(j%2)
        def ponto(u,w):
            d=raio*u**1.54
            return (d*cos(t)-w*sin(t), h*(1.82*u-.89*u*u),d*sin(t)+w*cos(t))
        for a,b,A,B in ((0,.48,.023,larg),(.48,.78,larg,.047),(.78,1,.047,.002)):
            f=[ponto(a,A),ponto(a,-A),ponto(b,-B),ponto(b,B)]
            hint=(-cos(t),1,-sin(t))
            p.face(f,hint);p.face(f,mul(hint,-1))

def gerar(c):
    def m(id,nomes,form='Cube',cond=''):return c.molde('CidadeFlora',id,nomes,form,cond)
    p=m('Tronco','Tree trunk','Cylinder','tamanho.x >= .24f')
    perfil(p,[(-1,0,0,.433,.45),(-.94,0,.026,.398,.407),(-.77,-.012,.03,.342,.381),
              (-.182,-.05,-.03,.31,.301),(.21,.06,.017,.286,.297),(.69,-.013,.032,.244,.255),(1,.09,.041,.132,.151)],8,.9,'ipe')
    for j in range(4):
        t=j*1.571+.43
        haste(p,(0,.28+j*.083,0),(.419*cos(t),.882+.029*j,.395*sin(t)),.157,.071,5)
    palmeira(m('CoqueiroMovel','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f && Application.isMobilePlatform'),True)
    palmeira(m('Coqueiro','Tree trunk|Preview palm trunk','Cylinder','tamanho.x < .24f'))
    ramagem(m('Ipe','Tree crown','Sphere','tamanho.x >= 3f'))
    ramagem(m('IpeGalho','Tree crown','Sphere','tamanho.x < 3f'),1)
    p=m('Folhagem','Folhas costeiras');restinga(p,7)
    p=m('Jardineira','Terrace planter|Boulevard planter|Jardim da vila')
    perfil(p,[(-.49,0,0,.403,.402),(-.408,0,0,.401,.4),(-.37,0,0,.454,.452),
              (.282,0,0,.471,.471),(.31,0,0,.5,.5),(.48,0,0,.5,.5),(.49,0,0,.428,.428),(.45,0,0,.424,.424)],8,.27)
    p=m('Terra','Planter soil')
    perfil(p,[(-.5,0,0,.434,.434),(.41,0,0,.49,.49),(.5,0,0,.441,.441)],8,.28)
    f=fronde('Palma');l=fronde('PalmaLonge',True)
    c.catalogo['CidadeFlora']+=[f,l,fronde("PalmaMovel",leve=True)]
    p=m('PalmaMenu','Preview palm frond')
    p.faces=list(next(iter(f.faces.values())).faces)
    co=Modelo('CopaDistante');p=co.tinta('CopaDistante')
    ramagem(p,2);normalizar(p)
    re=Modelo('Bromelia');p=re.tinta('Bromelia');restinga(p)
    c.catalogo['CidadeFlora']+=[co,re]
