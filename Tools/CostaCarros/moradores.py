"""Doze silhuetas para os pedestres anônimos. Medidas locais da cabeça no bind pose."""
from talha import *

def alcanca(p):
    # Origem em (0, 1.70, -.018), em metros. Nuca mais baixa que a testa.
    n=12
    def pt(j,l):
        a=j*DOIS_PI/n
        y,rx,rz=l
        return (rx*cos(a), y+(.036*sin(a) if y<=0 else 0), rz*sin(a))
    sections=[(-.026,.090,.113),(.013,.095,.118),(.061,.08,.091),(.092,.046,.063),(.10,.012,.022)]
    for j in range(n):
        for a,b in zip(sections,sections[1:]):
            p.face([pt(j,a),pt(j+1,a),pt(j+1,b),pt(j,b)],(cos((j+.5)*DOIS_PI/n),.31,sin((j+.5)*DOIS_PI/n)),'cabelo')
    p.face([pt(j,sections[-1])for j in range(n)],(0,1,0))
    p.face([pt(j,sections[0])for j in range(n)],(0,-1,0))

def coleta(k):
    m=Modelo(k)
    p=m.tinta(k,None,TECIDO)
    if k in ('Ondas','Cachos','Coque','Trancas','Trilha','RiscaPraia','Bossa'):
        alcanca(p)
    if k=='Ondas':
        for s in(-1,1):
            for i in range(2):
                casco(p,[(-.109+.009*i,(.059-.021*i)*s,.02+.008*i,.023,.04),(-.048,(.071-.027*i)*s,.036+.034*i,.038,.046),(.024,(.066-.041*i)*s,.081+.019*i,.041,.038),(.098,(.068-.039*i)*s,.05+.022*i,.035,.033),(.136-.024*i,(.080-.051*i)*s,.041+.019*i,.011,.007)],6,.8,('m',s,i))
    if k=='Cachos':
        for j in range(8):
            t=j*pi/4
            perfil(p,[(.008+.016*sin(t),.079*cos(t),.09*sin(t),.022,.02),
                      (.056,.084*cos(t),.103*sin(t),.046,.041),
                      (.096+.01*sin(j*8),.072*cos(t),.074*sin(t),.034,.032),
                      (.127,.047*cos(t),.064*sin(t),.019,.02)],7,1,('c',j))
        pod(p,(0,.106,0),(.148,.093,.161),8,.78,'bossa')
    elif k=='Coque':
        pod(p,(0,.107,-.067),(.124,.105,.135),10,.94,'ondas')
        torno(p,(0,.074,-.059),[(-.018,.035),(.021,.051)],10,1,caps=True)
        for s in (-1,1):
            curva(p,[(s*.069,.04,.076),(s*.095,.008,.04),(s*.092,-.064,.058)],.008,4)
    elif k=='Trancas':
        for i in range(-3,4):
            curva(p,[(i*.023,.057,-.056),(i*.026,-.019,-.105+.003*i*i),
                     (i*.026,-.117,-.109+.002*i*i),(i*.02,-.158+.006*i*i,-.128)],.016,5,('trança',i))
    elif k in ('Bossa','RiscaPraia'):
        for j in range(-2,3):
            perfil(p,[(-.003,.033*j,.035,.021,.056),(.046,.031*j,.044,.032,.069),
                      (.089+.015*sin(j),.03*j+.009,.025,.033,.076),
                      (.127-.004*j*j,(.028 if k=='Bossa' else .017)*j+.022,-.01,.021,.043)],6,.8,('top',j))
        if k=='Bossa':
            for s in(-1,1):
                curva(p,[(s*.056,.057,.079),(s*.078,.006,.064),(s*.082,-.06,.068)],.012,4)
    elif k=='Trilha':
        curva(p,[(0,.039,-.079),(.021,.062,-.165),(.025,-.018,-.174),(.038,-.091,-.161)],.031,6,'poni')
    elif k=='Pescaria':
        perfil(p,[(-.012,0,0,.116,.139),(.09,0,-.019,.1,.105),(.106,0,-.016,.079,.09)],14,.88,'pano')
        torno(p,(0,-.004,0),[(0,.099),(-.032,.153),(-.024,.164),(-.016,.158),(.014,.103),(0,.099)],18,1)
    elif k=='Jangada':
        perfil(p,[(-.026,0,0,.104,.121),(-.002,0,0,.11,.129),(.091,0,-.026,.073,.107),(.148,-.018,-.055,.023,.024)],14,.9,'touca')
        torno(p,(0,.001,0),[(-.023,.118),(.022,.118),(.026,.097),(-.023,.118)],14,1)
    elif k=='Lenço':
        perfil(p,[(-.017,0,-.003,.098,.12),(.006,0,.005,.103,.123),(.068,-.004,-.006,.087,.112),(.104,-.017,.015,.059,.063),(.123,-.029,.019,.027,.036)],12,.91,'lenco')
        for i in (-1,1):
            curva(p,[(i*.069,.064,.036),(i*.012,.096,.089),(i*.071,.134,.088),(i*.052,.082,.071)],.017,6)
    else:
        perfil(p,[(-.016,0,.001,.104,.119),(.032,0,0,.104,.119),(.084,0,-.009,.081,.094),(.104,0,-.012,.021,.035)],14,.85,'pano')
        casco(p,[(.058,0,.006,.095,.008),(.142,0,.002,.087,.007),(.182,0,-.008,.073,.006),(.202,0,-.01,.043,.005)],8,.7,'aba')
        if k=='QuebraMar':
            aro(p,(0,.058,.097),.008,.023,.01,8,2)
        else:
            for s in(-1,1):
                curva(p,[(s*.032,.103,.021),(s*.062,.072,.067),(s*.062,.021,.097)],.004,4)
    return m
def gerar(c):
    c.catalogo['Moradores']=[coleta(s)for s in ('Ondas','Cachos','Coque','Trancas','Trilha','RiscaPraia','Bossa','Pescaria','Jangada','Lenço','QuebraMar','Fole')]

