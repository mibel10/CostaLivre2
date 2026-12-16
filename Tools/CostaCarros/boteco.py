"""Confraternização de bairro, mesas jogáveis e máquinas de fliperama."""
from talha import *
from interiores import gavetas

def mesa(dupla):
    m=Modelo('Bilhar' if dupla else 'Domino')
    ferro=m.tinta('Cantoneiras',D,METAL)
    madeira=m.tinta('Madeira','75452e')
    pano=m.tinta('Tampo',None,TECIDO)
    giz=m.tinta('Marfim',I)
    tinta=m.tinta('Jogadas','172231')
    a=1.235 if dupla else .545
    h=.977 if dupla else .863
    b=.623 if dupla else .531
    friso(madeira,(0,h-.112,0),(2*a,.19,b*2))
    for i in(-1,1):
        for j in(-1,1):
            c=(i*a*.799,0,j*b*.746)
            torno(madeira,c,[(0,.069),(.047,.08),(.117,.062),(h-.339,.085),(h-.302,.113),(h-.143,.106)],8,1,'torno',caps=True)
            torno(ferro,c,[(.019,.087),(.08,.086)],8,caps=True)
        bloco(madeira,(a*.78*i,h*.24,0),(.083,.061,b*1.43))
    bloco(madeira,(0,h*.24,0),(1.53*a,.062,.098))
    if dupla:
        lateral=m.tinta('Trilho','ad7240')
        pes=m.tinta('Bolas coral','ce4833',PINTURA)
        am=m.tinta('Bolas de sol','f4bb47',PINTURA)
        ab=m.tinta('Bolas de mar','185799',PINTURA)
        friso(pano,(0,h-.025,0),(2*a-.079,.05,b*2-.064))
        for i in(-1,1):
            for j in(-1,1):
                friso(lateral,(i*a*.47,h+.018,j*(b-.039)),(a*.853,.07,.094))
                torno(tinta,(i*(a-.082),h,j*(b-.088)),[(-.019,.058),(.01,.064)],9,caps=True)
                bloco(ferro,(i*(a-.035),h-.075,j*(b-.081)),(.071,.121,.132))
            friso(lateral,(i*(a-.046),h+.025,0),(.089,.058,b*2-.22))
            torno(tinta,(0,h,i*(b-.063)),[(-.006,.059),(.009,.061)],9,caps=True)
        for j in range(4):
            for i in range(j+1):
                cor=(am,ab,pes,tinta,am)[(j*2+i)%5]
                pod(cor,(.327+j*.067,h+.037,(i-j*.5)*.079),(.077,.077,.077),7,.967,('bola',i,j))
        pod(giz,(-.659,h+.039,.022),(.077,.077,.077),8,.955,'branca')
        haste(lateral,(-1.164,h+.073,-.473),(.487,h+.062,-.366),.018,.008,7)
        haste(giz,(.483,h+.062,-.366),(.511,h+.062,-.361),.009,n=7)
        bloco(ab,(-.776,h+.07,b-.027),(.044,.04,.043))
    else:
        friso(pano,(0,h-.023,0),(1.082,.047,1.063))
        for i in range(-2,3):
            friso(giz,(.154*i,h+.013,.043),(.139,.027,.073))
            bloco(tinta,(.154*i,h+.029,.043),(.003,.004,.062))
            for d in range((i+5)%5+1):
                z=.026+.032*(d%2); x=.154*i+.017+.018*(d//2)
                torno(tinta,(x,h+.026,z),[(0,.004),(.004,.004)],5,caps=True)
            for d in range((i+4)%4+1):
                z=.026+.032*(d%2); x=.154*i-.017-.018*(d//2)
                torno(tinta,(x,h+.026,z),[(0,.004),(.004,.004)],5,caps=True)
        for i in (-1,1):
            for j in range(-2,3):
                friso(giz,(.088*j,h+.034,i*.375),(.068,.071,.033))
        torno(ferro,(-.32,h,.32),[(0,.044),(.101,.041),(.113,.036)],9,caps=True)
    return m

def fliperama(p):
    # Perfil em degrau, saliência dos controles e encaixe do tubo.
    perfil(p,[(-.493,0,.009,.452,.428),(-.424,0,.019,.489,.446),(-.096,0,.063,.479,.393),
          (-.043,0,0,.48,.49),(.014,0,0,.479,.488),(.063,0,.031,.449,.466),
          (.326,0,.023,.452,.438),(.388,0,-.013,.492,.49),(.476,0,0,.481,.463)],8,.127)
    friso(p,(0,.206,-.437),(.777,.221,.066))
    friso(p,(0,.399,-.468),(.833,.094,.054))
    friso(p,(0,-.242,-.344),(.498,.203,.046))
    for x in(.13,.27):torno(p,(x,.039,-.402),[(-.028,.044),(.014,.041)],7,caps=True)
    haste(p,(-.213,.018,-.422),(-.213,.089,-.472),.015,n=6)
    pod(p,(-.213,.094,-.471),(.095,.04,.097),7,.669)
    for i in (-1,1):
        bloco(p,(.054*i,-.19,-.378),(.028,.06,.014))

def fichas():
    m=Modelo('Fichas')
    # O painel vai para o lote opaco de rua; o néon vem da cor do estabelecimento.
    azul=m.tinta('Luz',None,PINTURA)
    grafite=m.tinta('Tubo','17162c',VIDRO)
    giz=m.tinta('Comandos',I)
    magenta=m.tinta('Joystick','cf295d',PINTURA)
    friso(grafite,(0,1.351,-.361),(.532,.393,.051))
    for s in(-1,1):
        bloco(azul,(s*.314,1.318,-.316),(.033,.48,.04))
        bloco(giz,(s*.046,.584,-.292),(.023,.087,.04))
    for j in range(7):
        bloco(azul,((j-3)*.061,1.528,-.392),(.044,.013,.009))
    for i in(-1,1):
        for j in range(3):
            bloco(azul,(i*.127+j*.009,1.26+j*.042,-.392),(.055+.042*j,.033,.01))
    for x in(.092,.199):torno(giz,(x,1.021,-.319),[(-.037,.036),(.028,.036)],7,caps=True)
    pod(magenta,(-.155,1.121,-.348),(.083,.078,.081),9,.774)
    friso(azul,(0,1.732,-.36),(.604,.141,.036))
    return m

def bar(cor='BalcaoDaOrla'):
    m=Modelo(cor)
    vidro=m.tinta('Garrafas','3a7863',VIDRO)
    laranja=m.tinta('Laranja','e98237',PINTURA)
    rotulo=m.tinta('Rótulo',I)
    base=m.tinta('Bandejas','876849')
    for i in range(-2,3):
        x=i*.138
        z=.042 if i%2 else .02
        h=.108 if i%2 else .159
        torno(vidro,(x,0,z),[(0,.04),(.025,.044),(h,.041),(h+.036,.019),(h+.116,.017)],8,caps=True)
        torno(rotulo,(x,.024,z),[(0,.046),(.064,.046)],8,caps=True)
    torno(base,(.673,0,0),[(.004,.134),(.067,.189)],10,caps=True)
    for i in(-1,0,1):pod(laranja,(.657+i*.069,.099,.027 if i==0 else -.021),(.084,.082,.086),7,.87)
    for j in range(2):torno(rotulo,(-.907+j*.149,0,.01),[(0,.045),(.08,.054)],8,caps=True)
    return m

def placa_corrida_noturna():
    # Chapa prensada com cantos cortados e uma face de letras rebaixada.
    # A própria placa é lisa: o texto e a fonte continuam sendo do jogo.
    m=Modelo('PlacaCorridaNoturna')
    p=m.tinta('Chapa fosca')
    def anel(z,w,h):
        ox,oy=.039,.135
        return [(x,y,z) for x,y in ((-w+ox,-h),(w-ox,-h),(w,-h+oy),
            (w,h-oy),(w-ox,h),(-w+ox,h),(-w,h-oy),(-w,-h+oy))]
    aneis=[anel(z,w,h) for z,w,h in (
        (.500,.448,.439),(-.154,.500,.500),
        (-.500,.471,.452),(-.407,.441,.351),
    )]
    for a,b in zip(aneis,aneis[1:]):
        for i in range(8):
            j=(i+1)%8
            # Volta contínua; os lados do rebaixo apontam para o vão.
            p.face([a[i],b[i],b[j],a[j]],ORIGEM)
    p.face(aneis[0],(0,0,1))
    p.face(aneis[-1],(0,0,-1))
    return m


def gerar(c):
    c.catalogo['CidadeBar'].extend([mesa(True),mesa(False),fichas(),bar()])
    c.catalogo['CidadeSaloes'].append(placa_corrida_noturna())
    def m(k,n,f='Cube'):return c.molde('CidadeSaloes',k,n,f)
    fliperama(m('GabineteDeJogo','Arcade cabinet|Fliperama do boteco'))
    p=m('VisorDoArcade','Arcade screen')
    friso(p,ORIGEM,(.931,.951,.927),.219)
    gavetas(m('Boteco','Balcão do boteco|Club bar|EMPÓRIO SANTA LUZ counter|RESTAURANTE CALADO counter'),2,True)
    p=m('ToldosDeLoja','EMPÓRIO SANTA LUZ awning|RESTAURANTE CALADO awning')
    for i in range(-5,6):
        casco(p,[(-.5,i*.092,-.311,.045,.18),(-.4,i*.092,-.178,.046,.162),(.426,i*.092,.34,.045,.135)],6,.35)
    p=m('ArcoDeCorrida','DESAFIO DE DRIFT arch|CORRIDA NOTURNA arch')
    perfil(p,[(-.5,0,0,.468,.471),(-.379,0,0,.483,.456),(-.325,0,0,.321,.314),(.326,0,0,.324,.293),(.432,0,0,.454,.46),(.5,0,0,.473,.46)],8,.26)

