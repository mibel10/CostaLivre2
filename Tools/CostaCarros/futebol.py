"""Bola costurada, rede trapezoidal, suporte de cesta e peças de pista."""
from talha import *
from math import atan2
from itertools import combinations

def costurar():
    # Truncar o icosaedro em terços. A guarnição de couro preenche as juntas;
    # gomos e costuras recebem cores distintas sem um GameObject por gomo.
    t=(1+sqrt(5))*.5
    v=[unit(pt) for a in (-1,1) for b in (-t,t) for pt in ((a,b,0),(b,0,a),(0,a,b))]
    def lado(i,j):return abs(dot(v[i],v[j])-1/sqrt(5))<.001
    def ponta(i,j):return unit(lerp(v[i],v[j],1/3))
    m=Modelo('BolaDoCais')
    clara=m.tinta('Couro',None,TECIDO)
    escura=m.tinta('Estrela','17364b',TECIDO)
    junta=m.tinta('Viés','ae754e',COURO)
    def gomo(p,qs,k):
        centro=unit(tuple(sum(a)for a in zip(*qs)))
        aro0=[mul(v,.485)for v in qs]
        aro1=[mul(unit(lerp(q,centro,.059)),.493)for q in qs]
        aro2=[mul(unit(lerp(q,centro,.491)),.5)for q in qs]
        for j in range(len(qs)):
            a=j-1
            junta.face([aro0[a],aro0[j],aro1[j],aro1[a]],centro)
            p.face([aro1[a],aro1[j],aro2[j],aro2[a]],centro,k)
            p.face([aro2[a],aro2[j],mul(centro,.5)],centro,k)
    for i,p in enumerate(v):
        vizinhos=[j for j in range(12)if lado(i,j)]
        x=unit(cross(p,v[vizinhos[0]])); y=cross(p,x)
        vizinhos.sort(key=lambda j:atan2(dot(y,v[j]),dot(x,v[j])))
        assert len(vizinhos)==5
        gomo(escura,[ponta(i,j)for j in vizinhos],i)
    for i,j,k in combinations(range(12),3):
        if lado(i,j)and lado(j,k)and lado(i,k):
            gomo(clara,[ponta(a,b)for a,b in ((i,j),(j,i),(j,k),(k,j),(k,i),(i,k))],(i,j,k))
    return m

def rede():
    # Unidades locais: estaca a estaca = 2, plano da baliza z=0.
    # O desenho é espelhado por rotação, sem escala negativa para o segundo time.
    m=Modelo('RedeDaPraia')
    p=m.tinta('Fios',None,TECIDO)
    q=m.tinta('Escoras','617b89',METAL)
    for s in (-1,1):
        haste(q,(s,.039,.02),(s,.039,1.301),.027,n=6)
        haste(q,(s,.039,1.297),(s,1.592,1.26),.024,n=6)
        haste(q,(s,1.592,1.26),(s,1.92,.003),.022,n=6)
    haste(q,(-1,.049,1.291),(1,.049,1.291),.022,n=5)
    for k in range(-6,7):
        x=k/6
        curva(p,[(x,1.902,.007),(x,1.755,.49),(x,1.577,1.254),(x,.748,1.343),(x,.059,1.294)],.008,4)
    for j in range(6):
        y=.05+.305*j;z=1.291+.052*sin(pi*j/5)-.037*j/5
        haste(p,(-1,y,z),(1,y,z),.008,n=4)
        for s in(-1,1):
            haste(p,(s,1.9*j/5,.013),(s,y,z),.008,n=4)
    for z in (.34,.612,.947):
        haste(p,(-1,1.898-z*.266,z),(1,1.898-z*.266,z),.008,n=4)
        for s in (-1,1):haste(p,(s,.054,z),(s,1.898-z*.266,z),.008,n=4)
    return m

def garrafao():
    m=Modelo('CestaDaPraca')
    arco=m.tinta('Aro laranja','e25925',PINTURA)
    malha=m.tinta('Malha',I,TECIDO)
    tubos=m.tinta('Suportes',D,METAL)
    fita=m.tinta('Tabela',C,PINTURA)
    aro(arco,(0,2.85,5.95),.021,.281,.036,20,1)
    friso(arco,(0,2.844,6.25),(.19,.053,.142))
    for s in (-1,1):
        haste(tubos,(0,2.715,6.79),(s*.391,3.14,6.398),.038,n=6)
        haste(tubos,(0,3.215,6.769),(s*.402,3.219,6.396),.033,n=6)
        bloco(fita,(s*.324,3.098,6.299),(.039,.493,.017))
        bloco(fita,(0,3.098+s*.235,6.297),(.655,.033,.014))
    def no(i,h):
        t=i*pi/7+h*.267; r=(.26,.212,.171,.181)[h]
        return r*cos(t),2.841-h*.121,5.95+r*sin(t)
    for i in range(14):
        for j in range(3):
            for d in(-1,0):haste(malha,no(i,j),no(i+d,j+1),.0048,n=4)
    return m

def linhas():
    m=Modelo('MeiaQuadra')
    branca=m.tinta('Marcações',I)
    for lado in(-1,1):
        bloco(branca,(lado*5.294,.074,0),(.071,.006,14.6))
        bloco(branca,(0,.074,lado*7.26),(10.593,.006,.08))
        bloco(branca,(lado*2.03,.074,4.71),(.074,.006,5.094))
    bloco(branca,(0,.074,2.199),(4.037,.006,.07))
    aro(branca,(0,.074,2.199),.003,1.684,.073,28,1)
    aro(branca,(0,.074,5.956),.003,5.01,.078,24,1,(-pi/2,pi/2))
    aro(branca,(0,.074,-7.20),.003,1.994,.067,16,1,(pi/2,3*pi/2))
    return m

def faixa_largada(p):
    for s in (-1,1):bloco(p,(0,0,.436*s),(.983,.46,.073))
    for i in range(12):
        bloco(p,((i-5.5)*.081,0,.196 if i%2 else -.196),(.08,.488,.394))

def balaustre(p):
    for i in range(-5,6):
        z=.096*i
        haste(p,(0,-.473,z),(0,.447,z),.014,n=6)
        bloco(p,(0,-.459,z),(.661,.071,.038))
    for y in (-.118,.394):haste(p,(0,y,-.5),(0,y,.5),.036,n=6)

def pavimento(p):
    bloco(p,(0,0,.01),(.986,.989,.983))
    for z in(-.485,.485):bloco(p,(0,.208,z),(.989,.07,.061))

def gerar(c):
    c.catalogo['Campo'].extend([costurar(),rede()])
    c.catalogo['CidadeQuadra'].extend([garrafao(),linhas()])
    def m(k,n,f='Cube'):return c.molde('CidadeEsporte',k,n,f)
    p=m('Trave','Goalpost|Gym post|Hoop post|Flag pole|Coluna da marquise')
    torno(p,ORIGEM,[(-.5,.49),(-.389,.471),(-.377,.352),(.416,.352),(.481,.383),(.5,.393)],8,caps=True)
    p=m('Travessao','Crossbar')
    haste(p,(-.5,0,0),(.5,0,0),.453,n=8)
    p=m('Tapume','Sideboard|Course side wall')
    casco(p,[(-.5,0,0,.435,.486),(-.475,0,0,.474,.491),(.466,0,0,.47,.492),(.5,0,0,.423,.453)],8,.243)
    for j in range(-3,4):bloco(p,(0,.001,j*.137),(.999,.995,.013))
    p=m('PlacaDeFundo','Course end wall')
    bloco(p,(0,0,0),(.979,.937,.857))
    for j in range(-3,4):bloco(p,(j*.137,0,0),(.013,.993,.986))
    balaustre(m('Alambrado','Spectator rail'))
    p=m('PosteDaProva','Gate post')
    perfil(p,[(-.5,0,0,.461,.443),(-.298,0,0,.492,.485),(-.245,0,0,.331,.364),
          (.247,0,0,.334,.375),(.339,0,0,.419,.437),(.499,0,0,.472,.45)],8,.39)
    p=m('PortalDaProva','Gate bar')
    bloco(p,(0,0,0),(.996,.88,.789))
    for d in (-1,1):
        bloco(p,(0,d*.423,0),(.975,.108,.983))
        for j in range(3):bloco(p,(d*(.385+j*.043),0,0),(.029,.898,.994))
    p=m('BandeiraDaEquipe','Flag')
    for j in range(8):
        def pt(k,h):
            return k/8,h-.098*(k/8)**2,.094*sin(k*1.063+.27*h)
        painel(p,[pt(j,-.396),pt(j+1,-.396),pt(j+1,.385),pt(j,.385)],(0,0,1),.026)
    p=m('MarcaDoTime','Team marker|Ball indicator|Checkpoint|Portão dos telhados|Sinal do golpe','Cylinder')
    aro(p,ORIGEM,.024,.491,.061,18,1)
    for j in(-1,1):
        bloco(p,(j*.301,0,0),(.094,.038,.063))
    p=m('Impulso','Low gravity launch zone|Arena launch zone|Flag delivery zone','Cylinder')
    aro(p,ORIGEM,.023,.491,.049,18,1)
    aro(p,ORIGEM,.022,.31,.028,16,1)
    for i in range(4):
        t=i*pi/2
        painel(p,[(r*cos(t+d),0,r*sin(t+d))for d,r in [(-.17,.338),(0,.429),(.17,.338)]],(0,1,0),.039)
    p=m('ZonaDaArena','Safe arena','Cylinder')
    torno(p,ORIGEM,[(-.021,.499),(.021,.492)],32,caps=True)
    aro(p,(0,.023,0),.002,.436,.017,32,1)
    faixa_largada(m('Largada','Starting line|Linha de largada|Start stripe|Checkpoint stripe|Portão da avenida|Área de troca'))
    p=m('Supino','Bench press')
    friso(p,(0,.294,.094),(.891,.27,.796),.3)
    for z in(-.269,.382):
        haste(p,(0,-.429,z),(0,.291,z),.066,n=6)
        haste(p,(-.435,-.43,z),(.435,-.43,z),.07,n=6)
    p=m('Halter','Barbell')
    haste(p,(-.492,0,0),(.492,0,0),.069,n=8)
    for s in(-1,1):
        for x,r in ((.341,.437),(.399,.402),(.451,.249)):
            torno(p,(s*x,0,0),[(-.019,r),(.019,r)],10,0,caps=True)
    p=m('DivisoriaDeParkour','Wall run face')
    bloco(p,(0,0,0),(.939,.946,.989))
    for s in(-1,1):
        bloco(p,(0,s*.463,0),(.996,.051,.996))
        for j in range(-2,3):bloco(p,(s*.473,-.06,.171*j),(.035,.739,.038))

