"""Frete, coleta e estruturas de palco originais de Santa Luz."""
from talha import *
from feirao import mercadoria
from rua import engradado,poste
from interiores import mesa,gavetas

def barricada(p):
    for s in(-1,1):
        bloco(p,(s*.361,-.443,0),(.189,.121,.972))
        bloco(p,(s*.361,-.044,0),(.059,.821,.368))
        bloco(p,(0,.077+s*.243,0),(.991,.214,.473))
    for j in range(-3,4):
        for s in(-1,1):
            painel(p,[(j*.124+x,.32+y,s*.245)for x,y in ((-.059,-.104),(.013,-.104),(.072,.103),(.004,.103))],(0,0,s),.025)

def coberta(p):
    perfil(p,[(-.479,0,0,.398,.439),(-.223,0,0,.48,.474),(.264,0,0,.499,.498),(.49,0,0,.472,.477)],8,.116)
    for s in (-1,1):
        bloco(p,(0,-.368,s*.463),(.947,.106,.043))
        bloco(p,(s*.456,-.418,0),(.035,.135,.953))

def casa(p,n=3):
    # Mantém a laje transitável horizontal e nos limites do colisor.
    bloco(p,(0,-.016,.018),(.948,.942,.933),.035)
    bloco(p,(0,.469,0),(1,.062,1),.02)
    bloco(p,(0,-.463,0),(.976,.061,.976),.02)
    for s in (-1,1):
        for x in (-.448,.448):bloco(p,(x,0,s*.462),(.069,.881,.06))
        for i in range(n):
            x=(i-(n-1)*.5)*.772/n
            bloco(p,(x,.025,s*.461),(.629/n,.348,.022))
            for y in(-.161,.218):bloco(p,(x,y,s*.463),(.682/n,.034,.05))

def tecido(p,triangular=False):
    # Tecido com ondulação de largura finita e verso.
    for j in range(8):
        def pt(k,a):
            t=k/8
            h=.46 if a else (-.45+.272*(1-abs(2*t-1)) if triangular else -.462+.049*sin(9*t))
            return t-.5,h,.061*sin(t*12.5+.391*a)+.029*sin(19*t)
        painel(p,[pt(j,1),pt(j+1,1),pt(j+1,0),pt(j,0)],(0,0,-1),.021)

def parlante():
    m=Modelo('CaixaAtiva')
    p=m.tinta('Carcaça',None)
    casco(p,[(-.204,0,0,.203,.465),(-.101,0,0,.213,.474),(.147,0,0,.198,.463),(.198,0,0,.138,.428)],8,.224)
    grafite=m.tinta('Cone','111822',BORRACHA)
    azul=m.tinta('Friso','458b91',METAL)
    for h,r in((.223,.114),(-.155,.181)):
        torno(grafite,(0,h,-.202),[(-.032,r*.291),(-.008,r*.39),(-.013,.89*r),(-.003,r),(.012,r*.81)],16,2,caps=True)
        aro(azul,(0,h,-.22),.01,r,.012,16,2)
    for s in(-1,1):
        bloco(azul,(.124*s,-.417,-.21),(.041,.016,.008))
        haste(grafite,(.163*s,-.473,0),(.143*s,-.805,-.133),.019,n=6)
        haste(grafite,(.163*s,-.473,0),(.143*s,-.805,.139),.019,n=6)
    return m

def mesa_de_som():
    m=Modelo('Mixagem')
    base=m.tinta('Mesa',None)
    madeira=m.tinta('Moldura','966038')
    gelo=m.tinta('Faders',I)
    azul=m.tinta('Luz de palco','1fb8b4',CRISTAL)
    amarelo=m.tinta('Luzes de nível','e7a24b',CRISTAL)
    for s in(-1,1):friso(madeira,(.681*s,.001,0),(.06,.165,.579))
    friso(base,(0,-.016,0),(1.32,.136,.58))
    for j in range(10):
        x=j*.092-.566
        bloco(gelo,(x,.053,-.12),(.012,.005,.234))
        bloco(gelo,(x,.066,-.121+.081*sin(j*1.972)),(.044,.024,.023))
        for k in range(2):
            torno(azul if k==1 else amarelo,(x,.067,.052+.075*k),[(-.019,.018),(.014,.017)],7,caps=True)
        bloco(azul,(x,.058,.211),(.058,.021,.062))
    friso(azul,(.444,.057,.122),(.236,.028,.163))
    for z in(-.195,-.129,-.062):
        for x in(.367,.428,.489,.55):bloco(amarelo if x==.55 else gelo,(x,.063,z),(.043,.021,.039))
    return m

def gerar(c):
    c.catalogo['CidadeFesta'].extend([parlante(),mesa_de_som()])
    def m(k,n,f='Cube'):return c.molde('CidadeFrete',k,n,f)
    def l(k,n,f='Cube'):return c.molde('CidadePalco',k,n,f)
    barricada(m('Bloqueio','Maré de Virada · barreira 1|Maré de Virada · barreira 2|Cancela da operação'))
    engradado(m('CaixaDaOrla','Caixa da festa|Fishing crate'))
    mercadoria(m('CaixaTecnica','Caixa da mesa de som'))
    p=m('CargaDaPrefeitura','Maré de Virada · equipamento municipal')
    bloco(p,(0,-.413,0),(.987,.135,.946))
    friso(p,(0,.044,.03),(.932,.795,.843),.19)
    for j in range(5):
        friso(p,(-.213,.242-j*.091,-.409),(.325,.056,.062))
    friso(p,(.247,.129,-.409),(.25,.283,.057))
    for i in (-1,1):
        bloco(p,(i*.444,0,-.46),(.029,.835,.032))
        bloco(p,(i*.367,.436,.032),(.074,.076,.917))
    p=m('Pacote','Encomenda|Encomenda da orla')
    friso(p,(0,0,0),(.925,.914,.94))
    for s in(-1,1):bloco(p,(s*.342,0,0),(.076,.983,.981))
    bloco(p,(0,.465,0),(.265,.039,.379))
    p=m('Gancho','Gancho do frete')
    curva(p,[(0,.46,0),(0,.069,0),(-.124,-.014,0),(-.163,-.224,0),(-.081,-.351,0),
            (.095,-.378,0),(.146,-.195,0),(.142,-.12,0)],.046)
    aro(p,(0,.284,0),.088,.155,.059,10,2)
    haste(m('CaboDaBarca','Cabo do frete'),(0,-.5,0),(0,.5,0),.48,n=5)
    p=m('CascoDaBarca','Convés da barca-palco')
    perfil(p,[(-.49,0,0,.408,.452),(-.138,0,0,.477,.48),(.286,0,0,.496,.481)],8,.223)
    bloco(p,(0,.403,0),(.997,.184,.997),.012)
    for s in (-1,1):bloco(p,(s*.475,.211,0),(.046,.203,.957))
    mesa(m('MesaDeCena','Mesa do show'),True)
    p=m('MarcaDeEntrega','Marca de estacionamento do frete|Área de entrega')
    for s in (-1,1):
        bloco(p,(s*.474,0,0),(.044,.097,.923))
        bloco(p,(0,0,s*.474),(.989,.097,.039))
    painel(p,[(-.173,0,-.176),(0,0,.226),(.173,0,-.176)],(0,1,0),.039)
    casa(l('Pouso','Quiosque da orla|Roof'))
    casa(l('Comercio','EMPÓRIO SANTA LUZ facade|RESTAURANTE CALADO facade|Arcade kiosk|Dealer booth'))
    p=l('Platibanda','Borda do telhado|Ledge paint')
    friso(p,ORIGEM,(1,.997,.944))
    coberta(l('Marquise','Marquise da coleta|Gym canopy|Dealership awning'))
    p=l('PilarDaAgencia','Dealership pillar')
    perfil(p,[(-.491,0,0,.459,.411),(-.365,0,0,.428,.39),(.341,0,0,.249,.349),(.484,0,0,.475,.49)],8,.352)
    p=l('MostruarioDaAgencia','Dealership platform|Club stage|Piso do palco|Palco')
    perfil(p,[(-.486,0,0,.471,.468),(-.271,0,0,.488,.48),(.12,0,0,.485,.483)],8,.121)
    bloco(p,(0,.316,0),(.994,.359,.998),.024)
    tecido(l('LonaDePalco','Tecido do palco'))
    tecido(l('FestaDaPraca','Bandeirola'),True)
    poste(l('MastroDaFesta','Poste festivo','Cylinder'))
    p=l('LuzesDoPalco','Coluna luminosa')
    haste(p,(0,-.482,0),(0,.482,0),.465,n=7)
    for y in(-.416,.424):torno(p,(0,y,0),[(-.039,.49),(.039,.49)],8,caps=True)
    # Rádio Maré AM: grelha circular, seletor com ponteiro, pés e alça vazada.
    p=l('AvisoDoCais','Rádio de emergência')
    casco(p,[(-.364,0,-.027,.417,.282),(-.284,0,-.026,.492,.327),
             (.276,0,-.026,.489,.325),(.355,0,-.024,.425,.289)],10,.38)
    aro(p,(-.167,-.037,-.373),.029,.207,.027,14,2)
    for i in range(-3,4):
        y=i*.049
        liso=2*sqrt(.174**2-y*y)
        bloco(p,(-.167,y-.037,-.379),(liso,.022,.053))
    friso(p,(.211,.109,-.372),(.297,.118,.056))
    bloco(p,(.264,.113,-.406),(.016,.104,.038))
    for x in (.137,.291):
        torno(p,(x,-.112,-.363),[(-.095,.057),(-.074,.069),(.022,.081)],9,2,caps=True)
        haste(p,(x,-.112,-.454),(x-.023,-.067,-.455),.012,n=4)
    for s in (-1,1):
        bloco(p,(s*.337,-.356,0),(.129,.083,.477))
        haste(p,(s*.327,.234,.013),(s*.327,.412,.013),.034,None,6)
    curva(p,[(-.332,.397,.013),(-.259,.465,.013),(.259,.465,.013),(.332,.397,.013)],.039,6)
    haste(p,(.358,.239,.186),(.463,.642,.205),.024,.013,6)
    p=l('Tripe','Suporte da mesa')
    for s in(-1,1):haste(p,(0,-.457,.419*s),(0,.453,0),.072,.083,6)
    bloco(p,(0,.429,0),(.144,.055,.897))
    bloco(p,(0,-.464,0),(.173,.054,.899))

    m=Modelo('CordaoDaPraca')
    p=m.tinta('Varal',None)
    for i in range(5):
        x=-4+i*1.8
        curva(p,[(x,2.46,2.9),(x+.334,2.429,2.9),(x+.864,2.38,2.9),(x+1.394,2.405,2.9),(x+1.8,2.46,2.9)],.013,5)
    c.catalogo['CidadeFesta'].append(m)

