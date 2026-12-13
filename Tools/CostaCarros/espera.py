"""Chamados e corridas de táxi. Geometria estática, não altera o estado dos serviços."""
from talha import *
from coach import car

def carro_de_cena(pane):
    # Agrupar as doze peças móveis no quadro do evento. O carro em pane conserva
    # o volume do collider; no chamado, +X é a direção da interpolação legada.
    m=Modelo('Pane' if pane else 'Batedor')
    cor=m.tinta('Lataria',None,PINTURA)
    metal=m.tinta('Aros e detalhes','c6c4be',METAL)
    contraste=m.tinta('Frisos e pneus',P,BORRACHA)
    vidro=m.tinta('Janelas','213446',VIDRO)
    sinal=m.tinta('Lanternas','d75032',CRISTAL)
    luz=m.tinta('Ótica','f4dfb8',CRISTAL)
    triangulos=[]
    for (k,g,offset),source in car('Compact' if pane else 'Samba',True).items():
        if k==16:continue
        alvo=vidro if k==1 else contraste if k in (2,7,9,10,15) else metal if k in (3,11,12) else sinal if k==5 else luz if k==4 else cor
        for eixo in ((-1.4,1.4) if g>=3 else (0,)):
            desloc=offset if g<3 else add(offset,(.93 if g==4 else -.93,.35,eixo))
            for tri,n,tag in source.faces:
                xyz=[add(mul(q,.001),desloc)for q in tri]
                triangulos.append((alvo,xyz,n,tag))
    ranges=list(zip(*(q for _,tri,_,_ in triangulos for q in tri)))
    centro=tuple((min(q)+max(q))*.5 for q in ranges)
    escala=tuple(s/(max(q)-min(q))for s,q in zip((1,1,1) if pane else (1.8,1.33,3.65),ranges))
    def girar(x,y,z):return (x,y,z) if pane else (z,y,-x)
    for alvo,xyz,n,tag in triangulos:
        pts=[girar(*(v*s for v,s in zip(sub(q,centro),escala))) for q in xyz]
        if not pane:pts=[add(q,(0,.665,0))for q in pts]
        alvo.face(pts,girar(*(v/s for v,s in zip(n,escala))),tag)
    return m

def viajante():
    # Passageira em pose de embarque, sem ciclo de IA ou Animator.
    m=Modelo('Passageira')
    tez=m.tinta('Pele','a96b49');luz=m.tinta('Argola e tênis','efe0bc',TECIDO)
    esc=m.tinta('Cabelo e lentes','261b21')
    caju=m.tinta('Lenço e mala','d75031',TECIDO)
    sol=m.tinta('Jaqueta',None,TECIDO)
    azul=m.tinta('Jeans','175369',JEANS)
    # Apoio assimétrico; biqueira, virola e palmilhas separadas.
    for j in (-1,1):
        x=j*.121;k=.021 if j==1 else -.045
        casco(luz,[(k-.092,x,-.832,.032,.043),(k-.048,x,-.815,.062,.053),(k+.044,x,-.816,.064,.05),
                 (k+.154,x,-.847,.059,.032),(k+.177,x,-.848,.042,.025)],8,.574,'lona')
        perfil(caju,[(-.899,x,k+.044,.062,.129),(-.883,x,k+.044,.069,.147),(-.855,x,k+.044,.071,.144)],8,.456)
        perfil(azul,[(-.797,x,k,.063,.081),(-.695,x,k,.067,.08),(-.533,x,k*.71,.075,.072),
                  (-.439,x*.89,k+.014,.067,.079),(-.328,x*.84,k*.82,.079,.088),
                  (-.151,x*.75,k*.38,.092,.11),(-.044,x*.724,0,.089,.119)],9,.745,('tecido',j))
        perfil(azul,[(-.825,x,k,.068,.077),(-.791,x,k,.073,.088),(-.762,x,k,.067,.086)],8,.766)
    perfil(azul,[(-.142,0,0,.139,.084),(-.079,0,0,.179,.136),(.069,0,-.004,.133,.098)],10,.737,'cinto')
    perfil(sol,[(-.074,0,-.004,.196,.151),(-.012,0,.001,.188,.147),(.137,0,0,.146,.1),
              (.275,0,.011,.179,.132),(.388,0,.005,.208,.103),(.462,0,-.002,.139,.08),(.471,0,0,.062,.068)],12,.798,'caju')
    # A regata acompanha o corte da jaqueta entre o decote e a cintura.
    perfil(luz,[(.018,0,.111,.041,.031),(.133,0,.099,.052,.018),(.278,0,.131,.061,.018),
             (.389,0,.095,.068,.024),(.435,0,.081,.071,.021)],8,.417)
    for x in (-.104,.104):
        friso(sol,(x,.039,.117),(.081,.066,.033),.344)
        haste(luz,(x,.052,.127),(x,.056,.138),.007,n=6)
    for s in (-1,1):
        painel(sol,[(s*.102,.451,.076),(s*.146,.386,.091),(s*.046,.272,.148)],(.08*s,.22,1),.022)
    # Cotovelos e pulsos em posições distintas. Mão direita sinaliza para a rua.
    for s,a,b,d in [(-1,(-.173,.38,0),(-.311,.448,.043),(-.377,.68,.1)),(1,(.176,.384,0),(.252,.129,.004),(.296,.062,.064))]:
        haste(sol,a,b,.071,.055,9,('manga',s))
        pod(sol,a,(.143,.14,.144),9,.78,('ombro',s))
        pod(sol,b,(.124,.119,.118),8,.807,('prega',s))
        haste(sol,b,lerp(b,d,.37),.059,.054,9,'punho')
        haste(tez,lerp(b,d,.33),d,.049,.026,8,'braco')
        haste(luz,lerp(b,d,.75),lerp(b,d,.808),.037,n=8)
    perfil(tez,[(.663,-.374,.1,.026,.026),(.708,-.384,.105,.044,.022),(.743,-.394,.11,.037,.015)],8,.76,'mao')
    for i in range(4):
        x=-.423+i*.018
        haste(tez,(x,.731,.109),(x-.022+.003*i,.784+.007*(i in (1,2)),.117),.011,.008,6,'dedos')
    haste(tez,(-.362,.702,.107),(-.334,.748,.103),.017,.011,7)
    pod(tez,(.301,.055,.075),(.089,.061,.066),8,.683)
    # Colar, gola e nós do turbante.
    haste(tez,(0,.419,0),(0,.561,.011),.068,.06,10,'colo')
    perfil(caju,[(.435,0,.018,.071,.08),(.451,0,.011,.087,.086),(.477,0,.004,.075,.081)],10,.826)
    perfil(tez,[(.504,-.012,.07,.043,.054),(.541,-.009,.032,.081,.094),(.626,-.004,.008,.102,.123),
              (.679,-.004,0,.106,.115),(.746,-.003,-.002,.094,.099),(.768,0,0,.068,.075)],12,.872,'rosto')
    perfil(tez,[(.578,-.014,.122,.023,.024),(.598,-.016,.128,.018,.024),(.644,-.015,.114,.011,.017)],7,.78,'perfil')
    haste(caju,(-.032,.551,.125),(.014,.554,.124),.007,.004,6)
    perfil(esc,[(.567,0,-.06,.102,.069),(.701,0,-.012,.127,.131),(.777,-.013,-.019,.117,.124),
            (.807,-.014,-.028,.078,.077)],12,.837,'crespo')
    for j in range(9):
        t=2*pi*j/9
        pod(esc,(-.025+.079*cos(t),.79+.014*cos(t*3),-.038+.093*sin(t)),(.112,.125,.106),8,.836,('fio',j))
    pod(esc,(-.008,.81,-.064),(.168,.148,.183),12,.889,'coque')
    perfil(caju,[(.683,0,-.005,.127,.132),(.709,0,-.003,.133,.135),(.756,-.014,-.009,.122,.133)],12,.866,'turbante')
    for s in (-1,1):
        pod(esc,(-.014+s*.049,.632,.116),(.091,.058,.025),9,.654)
        haste(esc,(-.015+s*.087,.644,.117),(s*.108,.65,.017),.005,n=5)
        aro(luz,(s*.106,.57,.029),.005,.026,.007,9,2)
        haste(caju,(-.059,.737,.084),(-.061+s*.044,.782,.139),.022,.035,7)
    haste(esc,(-.044,.64,.129),(.024,.64,.127),.006,n=6)
    # Bagagem em casca rígida, gomos e rodas.
    friso(caju,(.309,-.562,.069),(.311,.549,.219),.356)
    for j in (-1,1):
        xx=.308+.083*j
        haste(esc,(xx,-.321,.061),(xx,.055,.061),.011,n=6)
        haste(esc,(.309+.119*j,-.874,.053),(.309+.119*j,-.867,.099),.027,n=8)
        haste(caju,(xx,-.753,.167),(xx,-.384,.167),.014,n=6)
    haste(esc,(.209,.043,.067),(.409,.043,.067),.022,n=7)
    # Bolsa cruzada.
    curva(esc,[(.118,.418,.06),(.102,.349,.119),(.027,.259,.163),(-.058,.163,.144),(-.15,.063,.117)],.016,6)
    friso(azul,(-.156,.018,.112),(.179,.139,.098),.422)
    friso(luz,(-.155,.034,.164),(.054,.028,.013))
    return m

def gerar(c):
    c.catalogo['Chamados'].append(carro_de_cena(False))
    c.catalogo['Pane'].append(carro_de_cena(True))
    c.catalogo['Espera'].append(viajante())
    p=c.molde('CidadeTransito','Chegada','SideJobBeacon','Cylinder')
    # A cápsula antiga coincidia com a baliza opaca; o anel deixa o centro livre.
    aro(p,(0,-.974,0),.015,.469,.052,18,1)
    perfil(p,[(.477,0,0,.024,.023),(.64,0,0,.242,.239),(.72,0,0,.243,.242),(.839,0,0,.054,.054)],6,.88)
    aro(p,(0,.932,0),.032,.229,.029,12,1)

