"""Kits agrupados para a orla. As placas continuam bilíngues/legíveis nos objetos do jogo."""
from talha import *
from rua import engradado

NAV='173b43';VERDE='385d41';MEL='fed061';ACUCAR='f8e2bb';AREIA='e2bc8b';TELHA='bb5937';AZUL='227777';OURO='efc06a'
def kit(c,album,id):
    m=Modelo(id)
    c.catalogo['Cidade'+album].append(m)
    return m
def vara(p,a,b,r=.026,n=6):haste(p,a,b,r,n=n)

def parada(c):
    m=kit(c,'Orla','Ponto')
    p=m.tinta('Tubo',NAV);a=m.tinta('Acabamento',MEL);f=m.tinta('Bordo','e6b36d')
    # Placa de duas faces responde às linhas de texto nos dois lados.
    for s in(-1,1):
        vara(p,(s*.077,.01,0),(s*.077,2.046,0),.039,8)
        vara(p,(s*.078,1.48,0),(s*.686,2.008,0),.029,5)
        vara(a,(s*.074,.29,0),(s*.074,.378,0),.047,8)
        vara(a,(s*.074,.396,0),(s*.074,.435,0),.047,8)
    perfil(p,[(0,0,0,.212,.156),(.088,0,0,.178,.14),(.168,0,0,.148,.094)],8,.63)
    bloco(p,(0,2.303,0),(2.55,.604,.094),.525)
    bloco(a,(0,2.593,0),(2.448,.06,.107),.38)
    for s in(-1,1):bloco(a,(s*1.136,2.075,0),(.129,.07,.104),.42)
    # Ícone em forma de ônibus vazado, acima da faixa de destino.
    bloco(p,(0,2.79,0),(.52,.426,.104),.35)
    for s in(-1,1):
        bloco(a,(0,2.806,s*.055),(.302,.224,.023),.35)
        bloco(p,(0,2.838,s*.071),(.236,.112,.021),.14)
        for t in (-1,1):
            bloco(f,(t*.108,2.735,s*.07),(.042,.032,.024))
            bloco(p,(t*.101,2.692,s*.061),(.044,.079,.016))
    m=kit(c,'Orla','SinalCais')
    p=m.tinta('Esmalte',NAV);f=m.tinta('Borda',MEL)
    for s in(-1,1):vara(p,(s*1.333,-2.25,0),(s*1.333,0,0),.042)
    bloco(p,(0,0,0),(3.164,.633,.099),.422)
    for h in(-1,1):
        bloco(f,(0,h*.231,0),(2.96,.037,.105),.129)
        vara(f,(h*1.331,-.364,0),(h*1.331,-.465,0),.056,6)

def frutas(c):
    for leve in (False,True):
        m=kit(c,'Feira','FrutasLeve' if leve else 'Frutas')
        p=m.tinta('Ripas','9c5c35')
        f=m.tinta('Frutas')
        t=m.tinta('Folhas',VERDE)
        azul=m.tinta('Marca',NAV)
        if leve:
            bloco(p,(0,.142,0),(.976,.265,.689),.319)
            for s in (-1,1):bloco(p,(0,.261,s*.321),(.997,.071,.062))
        else:
            bloco(p,(0,.121,0),(.939,.231,.645),.169)
            for s in(-1,1):
                for j in(0,1,2):
                    bloco(p,(0,.048+j*.105,s*.326),(.938,.08,.044))
                    bloco(p,(s*.461,.044+j*.105,0),(.047,.068,.626))
                for a in(-1,1):bloco(p,(s*.452,.171,a*.298),(.061,.343,.046))
        bloco(azul,(0,.171,-.35),(.39,.099,.024))
        bloco(t,(0,.247,0),(.871,.048,.581))
        for i in range(6 if leve else 10):
            x=(i%3-1)*.268 if leve else (i%4-1.5)*.208 if i<8 else (i-8.5)*.231
            y=.331+.023*sin(2*i)+(.119 if i>=8 else 0)
            z=(i//(3 if leve else 4)-.5)*.272 if i<8 else 0
            perfil(f,[(y-.091,x,z,.061,.044),(y,x,z,.106,.115),(y+.073,x,z,.068,.071)],5 if leve else 7,.874,('casca',i))
            if not leve and i%2:
                painel(t,[(x,y+.07,z),(x+.051,y+.117,z-.031),(x+.093,y+.124,z-.012),(x+.037,y+.089,z+.015)],(-.4,.81,.3),.009)
    m=kit(c,'Feira','ToldoFeira')
    p=m.tinta('Lona');f=m.tinta('Linho',ACUCAR);r=m.tinta('Arco','6a4e36')
    for s in(-1,1):
        for t in(-1,1):vara(r,(s*1.81,1.098,t*.913),(s*1.81,2.264,t*.913),.041)
        vara(r,(-1.99,2.229,s*.975),(1.99,2.229,s*.975),.037)
    for i in range(11):
        x0,x1=-2.06+4.12*i/11,-2.06+4.12*(i+1)/11
        a=p if i%2==0 else f
        for s in(-1,1):
            painel(a,[(x0,2.491,0),(x1,2.491,0),(x1,2.275,s*1.15),(x0,2.275,s*1.15)],(0,1,s*.18),.039)
            painel(a,[(x0,2.273,s*1.149),(x1,2.273,s*1.149),(x1,2.162,s*1.149),((x0+x1)*.5,2.092,s*1.149),
                      (x0,2.162,s*1.149)],(0,0,s),.025)
    m=kit(c,'Feira','Pao')
    # Duas espigas em baixo-relevo ladeiam a persiana. O texto e o horário são do jogo.
    p=m.tinta('Pintura',TELHA);t=m.tinta('Ouro',OURO);r=m.tinta('Base',NAV)
    bloco(p,(0,3.574,-.092),(5.672,.514,.186),.327)
    for s in(-1,1):
        bloco(t,(0,3.579+s*.212,-.184),(5.382,.032,.027))
        bloco(p,(s*2.876,2.196,-.319),(.287,1.149,.084),.44)
        vara(t,(s*2.876,1.741,-.362),(s*2.876,2.592,-.362),.016)
        for i in range(5):
            for v in(-1,1):
                a=(s*2.876,1.936+i*.134,-.365);b=add(a,(v*.084,.108,0))
                haste(t,a,b,.037,.012,6)
        for i in range(3):bloco(r,(s*2.463,3.125-.17*i,-.326),(.448-.093*i,.089,.289))
    m=kit(c,'Orla','Entrada')
    p=m.tinta('Marinho',NAV);f=m.tinta('Moldura',TELHA)
    bloco(p,(0,0,0),(3.98,.79,.156),.43)
    for s in(-1,1):
        bloco(f,(0,.323*s,0),(3.63,.045,.168))
        for j in range(3):bloco(f,(s*(1.91-.071*j),0,0),(.041,.211+j*.092,.171))

def predio(c):
    m=kit(c,'Orla','Atlantico')
    p=m.tinta('Alvenaria','f1dfc5');t=m.tinta('Latão',OURO);b=m.tinta('Esmalte',NAV);r=m.tinta('Argila',TELHA)
    for i in range(3):
        largura=16.31-4.2*i;y=.43+.855*i;d=2.76-.209*i
        bloco(p,(0,y,0),(largura,.875,d),.42)
        bloco(t,(0,y+.325,0),(largura-.117,.098,d+.162),.16)
        bloco(r,(0,y+.418,0),(largura-.123,.06,d+.024))
    bloco(b,(0,1.136,-1.5),(10.81,1.69,.235),.319)
    for s in(-1,1):
        bloco(t,(0,1.139+s*.702,-1.621),(10.24,.041,.035))
        for j in range(3):
            x=s*(5.769+.47*j);a=3.15-j*.55
            bloco(r,(x,.485,-1.437),(.288,2*a-1.102,.285),.498)
            bloco(t,(x,a-.174,-1.452),(.195,.631,.208),.478)
            bloco(p,(s*(1.576+.378*j),2.614-j*.133,-1.276),(.197,1.095-.225*j,.216),.29)
    # Sol nascente em alto relevo.
    torno(t,(0,2.491,-1.239),[(-.126,.643),(.108,.627)],20,2,caps=True)
    for j in range(9):
        theta=.16+j*(pi-.32)/8
        def sol(r):return cos(theta)*r,2.487+sin(theta)*r,-1.246
        haste(t,sol(.707),sol(.986+.116*(j%2)),.048,.023,6)
    for s in(-1,1):bloco(p,(0,2.269+s*.098,-1.309),(3.176,.081,.157))
    m=kit(c,'Orla','Vila')
    f=m.tinta('Molduras',ACUCAR);r=m.tinta('Esquadrias',NAV)
    t=m.tinta('Persianas');o=m.tinta('Arandelas',MEL)
    for s in(-1,1):
        x=s*1.445
        bloco(f,(x,1.676,-2.218),(1.197,1.194,.192))
        bloco(r,(x,1.695,-2.313),(.998,.985,.035))
        for i in(-1,1):
            bloco(f,(x+i*.291,1.684,-2.341),(.039,.981,.039))
            bloco(f,(x,1.682+i*.15,-2.349),(.989,.049,.043))
            bloco(t,(x+i*.731,1.72,-2.275),(.237,1.106,.135))
            for j in range(5):bloco(t,(x+i*.736,1.701+.156*(j-2),-2.356),(.202,.05,.052))
        bloco(f,(x,1.026,-2.279),(1.262,.082,.498))
        bloco(f,(s*.494,1.058,-2.228),(.131,2.108,.145))
    bloco(f,(0,2.079,-2.211),(1.124,.135,.19))
    bloco(r,(0,2.64,-2.312),(.211,.281,.21),.5)
    bloco(o,(0,2.652,-2.398),(.126,.143,.073))
    for s in(-1,1):
        # Janelas laterais de madeira, respiro da empena e verga de alvenaria.
        for z in (-.854,.854):
            bloco(f,(s*2.48,1.698,z),(.16,1.203,1.126))
            bloco(r,(s*2.568,1.707,z),(.039,1.002,.976))
            for j in range(-3,4):bloco(t,(s*2.603,1.715+j*.141,z),(.052,.095,.939))
            bloco(f,(s*2.542,1.106,z),(.286,.103,1.19))
        painel(f,[(2.548*s,3.045,-2.216),(2.548*s,3.322,0),(2.548*s,3.045,2.216)],(s,0,0),.15)
        bloco(f,(2.48*s,2.681,0),(.143,.13,4.356))
    for i in range(14):
        x=(i-6.5)*.329
        bloco(t,(x,.128,-2.21),(.269,.241,.111))

def vizinhos(c):
    for leve in(False,True):
        m=kit(c,'Bairro','SacadaLeve' if leve else 'Sacada')
        r=m.tinta('Ferro',NAV);p=m.tinta('Laje','dfccad')
        bloco(p,(0,0,0),(2.63,.17,1.25),.518)
        for s in(-1,1):
            vara(r,(1.248*s,.94,.59),(1.248*s,.94,-.558),.032,5)
            vara(r,(s*1.248,.069,-.556),(s*1.248,.941,-.556),.033,5)
            vara(r,(s*1.241,.078,-.546),(s*1.241,.504,-.188),.031,4)
        vara(r,(-1.249,.938,-.558),(1.249,.938,-.558),.038,6)
        for j in range(-1 if leve else -3,2 if leve else 4):
            x=j*(.64 if leve else .31)
            vara(r,(x,.061,-.555),(x,.933,-.555),.026,4)
        if not leve:
            f=m.tinta('Telha',TELHA);t=m.tinta('Jiboia',VERDE)
            perfil(f,[(.079,-.897,-.305,.119,.13),(.382,-.897,-.305,.178,.187),(.415,-.897,-.305,.197,.195)],7)
            for j in range(7):
                a=j*2.399
                haste(t,(-.897,.405,-.305),(-.897+.26*cos(a),.615+.119*cos(j*3.51),-.305+.283*sin(a)),.071,.015,5)
        m=kit(c,'Bairro','CondensadoraLeve' if leve else 'Condensadora')
        p=m.tinta('Carcaca','ebdfc9');g=m.tinta('Grade','516363')
        bloco(p,ORIGEM,(1.03,.563,.534),.235)
        torno(g,(-.149,0,-.269),[(-.019,.229),(.013,.229)],10 if leve else 16,2,caps=True)
        torno(p,(-.149,0,-.308),[(-.012,.053),(.018,.056)],7,2,caps=True)
        for j in range(3 if leve else 6):
            a=j*2.39996
            haste(p,(-.149,0,-.308),(-.149+.232*cos(a),.232*sin(a),-.308),.013,n=4)
        for j in range(3):bloco(g,(.314,(j-1)*.076,-.272),(.293,.043,.038))
    m=kit(c,'Bairro','Antena')
    p=m.tinta('Aco','637277')
    vara(p,(0,-.012,0),(0,2.457,0),.051,5)
    for j in range(4):
        a=.42+.149*j
        vara(p,(-a,2.403-.182*j,0),(a,2.403-.182*j,0),.029,4)
    for s in(-1,1):vara(p,(.47*s,0,.18),(0,.688,0),.024,4)
    for tipo in ('Camisa','Toalha'):
        m=kit(c,'Bairro',tipo);p=m.tinta('Tecido',None,TECIDO)
        def tecido(x,y):
            return x,y,.24*sin(x*15+y*.3)+.13*cos(x*6-y)
        for i in range(6):
            x=-.5+i/6;z=x+1/6
            for j in range(3):
                y=.5-j/3;w=y-1/3
                q=[tecido(x,y),tecido(z,y),tecido(z,w),tecido(x,w)]
                p.face(q,(0,0,-1));p.face(q,(0,0,1))
        if tipo=='Camisa':
            for s in(-1,1):
                q=[tecido(.43*s,.487),tecido(.71*s,.378),tecido(.737*s,.154),tecido(.436*s,.196)]
                p.face(q,(0,0,-1));p.face(q,(0,0,1))

def gerar(c):
    parada(c);frutas(c);predio(c);vizinhos(c)

