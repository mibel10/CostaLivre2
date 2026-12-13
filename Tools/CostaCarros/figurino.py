"""Figurino, chuva, serviços, acessórios e calçados da costa."""
from talha import *

def penteado(p,estilo):
    if estilo==0:
        perfil(p,[(-.46,0,-.04,.46,.39),(-.29,0,.03,.51,.48),(.15,0,.006,.49,.49),
                  (.45,.06,-.02,.31,.33),(.5,.04,-.04,.13,.15)],14,.9,'cabelo')
        return
    if estilo==3:
        for i in range(-2,3):
            x=i*.19
            a=.1*abs(i)
            perfil(p,[(-.35+a,x,-.018,.071,.13),(-.15,x,.01,.129,.25),(.35,x,.04,.114,.26)],6,.8,('nuca',i))
        return
    n=5 if estilo==1 else 3
    for i in range(n):
        t=i/(n-1);u=2*t-1;x=u*.32
        dx=.22*(1-.41*abs(u))
        y=.19-.08*u*u
        perfil(p,[(-.42,x,-.04,dx*.76,.28),(-.13,x,.02,dx,.49),
                  (y,x+.035,.07,dx*.94,.44),(y+.22,x+.127,-.07,dx*.56,.29),
                  (y+.29,x+.255,-.26,dx*.055,.037)],7,.85,('onda',i))

def cima(c):
    def m(id,nomes,form='Cube',cond=''):return c.molde('Figurino',id,nomes,form,cond)
    penteado(m('Raiz','Hair base','Sphere'),0)
    penteado(m('Topete','Hair top volume','Sphere'),1)
    penteado(m('Risca','Mecha lateral','Sphere'),2)
    penteado(m('Corte','Coiffure','Sphere'),2)
    penteado(m('Nuca','Hair nape'),3)
    casco(m('Sobrancelha','Sobrancelha','Sphere'),[(-.18,0,0,.46,.13),(.06,0,.04,.5,.16),(.16,0,.03,.44,.068)],6,.8)
    p=m('Gomos','Cap crown|Crown','Sphere')
    perfil(p,[(-.45,0,.015,.51,.49),(-.34,0,.01,.5,.48),(.01,0,-.002,.49,.47),(.32,0,-.05,.34,.30),
              (.418,0,-.04,.128,.113)],18,.96,'boné')
    for i in range(6):
        a=i*pi/3+.52
        curva(p,[(cos(a)*r,y,sin(a)*r+z)for r,y,z in ((.50,-.354,.018),(.486,.01,-.005),(.331,.32,-.047),(.071,.419,-.04))],.011,4)
    torno(p,(0,.433,-.04),[(-.03,.046),(.014,.047),(.052,.028)],8,1,caps=True)
    aba(m('Pala','Cap visor|Brim'))
    p=m('Brasao','Cap emblem|Chest badge')
    # Recorte de crista de onda.
    painel(p,[(-.5,.25,.08),(-.19,.44,.08),(.42,.37,.08),(.34,.01,.08),(-.11,-.45,.08),(-.44,-.17,.08)],(0,0,1),.16)
    curva(p,[(-.41,.03,.09),(-.24,.08,.12),(.05,-.075,.14),(.39,.086,.12)],.035,4)
    p=m('Pescador','Bucket crown','Sphere')
    torno(p,ORIGEM,[(-.35,.51),(-.24,.50),(.31,.43),(.39,.394),(.403,.35),(.345,.284)],16,1,'lona',caps=True)
    p=m('Faixa','Bucket band','Cylinder')
    torno(p,ORIGEM,[(-.11,.44),(-.104,.5),(-.09,.52),(-.07,.5),(.07,.5),(.09,.51),(.1,.48),(.09,.44),(-.11,.44)],16,1)
    p=m('AbaCircular','Bucket brim|Brim','Cylinder')
    torno(p,ORIGEM,[(.05,.315),(-.027,.472),(-.035,.508),(-.023,.519),(-.011,.493),(.019,.439),(.067,.315),(.05,.315)],16,1)
    p=m('Capacete','Police helmet','Sphere')
    perfil(p,[(-.49,0,-.051,.481,.447),(-.428,0,.004,.503,.492),(-.31,0,0,.5,.49),(.081,0,0,.476,.463),
              (.359,0,-.032,.31,.38),(.457,0,-.042,.108,.174)],14,.85,'casco')
    for s in (-1,1):
        haste(p,(s*.35,.201,-.319),(s*.418,-.392,-.31),.048,.066,6)
    aba(m('Viseira','Police visor'),8)
    p=m('Lente','Lens')
    casco(p,[(-.07,0,0,.452,.204,.14),(-.022,0,.007,.501,.227,.14),(.04,0,.007,.491,.217,.14),(.076,0,.01,.33,.157,.14)],14,.78,'lente')
    curva(m('Armacao','Rim',cond='tamanho.x < .2f'),[(-.5,0,0),(-.35,.07,.065),(.20,.077,.063),(.475,.018,-.011)],.036,6)
    curva(m('Haste','Temple arm'),[(0,-.065,-.5),(-.002,.015,-.341),(.004,.011,.388),(0,.02,.5)],.043,5)
    curva(m('Ponte','Bridge'),[(-.5,-.12,.08),(-.34,.012,.03),(0,.057,.02),(.34,.012,.03),(.5,-.12,.08)],.054,5)
    aro(m('Pingente','Chain pendant'),ORIGEM,.053,.5,.168,8,2)
    aro(m('Corrente','Gold chain','Cylinder'),ORIGEM,.038,.5,.048,20,1)
    aro(m('Pulseira','Watch band','Cylinder'),ORIGEM,.18,.5,.079,12,1)
    p=m('Relogio','Watch dial','Cylinder')
    torno(p,ORIGEM,[(-.1,.465),(-.09,.5),(.065,.49),(.095,.43),(.095,.4),(.08,.37)],14,1,caps=True)
    haste(p,(0,.09,0),(0,.1,.315),.017,.011,4)
    haste(p,(0,.108,0),(.229,.109,-.07),.022,.012,4)
    torno(m('Conta','Bead','Sphere'),ORIGEM,[(-.45,.242),(-.15,.475),(.15,.475),(.45,.242)],7,0,caps=True)

def mala(p,verso=False):
    z=-1 if verso else 1
    casco(p,[(-.4,0,0,.37,.42,.03),(-.295,0,0,.475,.494,.033),(.28,0,0,.486,.505,.034),(.418,0,.018,.429,.45,.035)],12,.45,'tecido')
    # Bolso descosturado, aba e costuras.
    bloco(p,(.015,-.194,.438*z),(.71,.43,.161),.23)
    bloco(p,(.015,.01,.506*z),(.73,.084,.07),.25)
    for lado in (-1,1):
        ponto=lado*.26
        curva(p,[(ponto,.15,.409*z),(ponto,.455,.321*z),(ponto,.496,-.27*z),(ponto,.32,-.406*z)],.041,5)
    curva(p,[(-.25,.396,.021),(-.209,.587,.033),(.209,.589,.036),(.25,.396,.021)],.042,5)
def blusa(p,justa):
    perfil(p,[(-.5,0,.018,.411,.356),(-.415,0,.015,.422,.41),(-.379,0,.018,.459,.428),
              (-.31,0,.02,.46,.451),(-.132,0,.019,.413 if justa else .453,.43),
              (.20,0,.02,.5,.488),(.32,0,0,.493,.414),(.429,0,-.024,.298,.273),(.463,0,-.015,.225,.219)],14,.785,'tecido')
    torno(p,(0,.444,-.015),[(-.042,.211),(.026,.249),(.068,.245),(.067,.193),(-.051,.175)],12,1)
    for lado in(-1,1):
        curva(p,[(lado*.16,-.405,.408),(lado*.30,-.29,.372),(lado*.353,-.217,.307)],.017,4)
    curva(p,[(0,-.462,.396),(0,-.294,.478),(0,-.132,.45),(0,.201,.514),(0,.339,.401),(0,.44,.215)],.019,4)
def colete():
    m=Modelo('Uniforme')
    p=m.tinta('Front vest',None,TECIDO)
    q=m.tinta('Back vest','354a58',TECIDO)
    perfil(p,[(-.19,0,0,.148,.133),(-.14,0,0,.173,.16),(.052,0,.006,.176,.158),
              (.136,0,0,.158,.142),(.164,0,0,.145,.127)],12,.5,'colete')
    for s in (-1,1):
        curva(q,[(s*.116,.085,.122),(s*.125,.186,.063),(s*.135,.175,-.09),(s*.106,.09,-.147)],.031,5)
        bloco(q,(s*.066,-.074,.154),(.108,.094,.048),.23)
        bloco(q,(s*.066,-.046,.18),(.103,.027,.018),.21)
        for y in (-.112,-.02,.014):
            bloco(q,(s*.119,y,-.137),(.096,.024,.024),.13)
    return m

def baixo(c):
    def m(id,nomes,form='Cube'):return c.molde('Oficina',id,nomes,form)
    # Estas malhas preservam o molde de cada peça da loja, inclusive calçado e bolsa.
    blusa(m('Jaqueta','Jacket body','Sphere'),False)
    blusa(m('Courino','Jacket body','Capsule'),True)
    p=m('Calca','Trouser fabric','Capsule')
    perfil(p,[(-.52,0,.034,.393,.369),(-.435,0,.047,.414,.382),(-.368,0,.038,.389,.36),(-.313,0,.041,.406,.382),
              (.149,0,.01,.466,.45),(.428,0,-.008,.485,.466),(.503,0,-.011,.451,.412)],10,.885,'jeans')
    for x in(-.375,.375):
        curva(p,[(x*.95,-.408,.137),(x*.95,-.3,.161),(x,.038,.291),(x,.387,.288)],.019,4)
    p=m('Lapela','Contrasting lapel|Jacket lapel')
    painel(p,[(-.446,.455,-.081),(.185,.51,-.081),(.5,.317,-.081),(.38,.025,-.081),(-.315,-.467,-.081)],(0,0,.1),.084)
    painel(p,[(-.139,.215,.019),(.25,.411,.019),(.494,.331,.019),(.282,.071,.019)],(0,0,1),.115)
    p=m('Gola','Collar facing')
    painel(p,[(-.434,.473,.05),(.087,.376,.05),(.48,.032,.05),(-.164,-.474,.05)],(0,0,1),.114)
    friso(m('Etiqueta','Etiqueta de tecido da jaqueta|Side pocket'),ORIGEM,(.99,.72,.11),.44)
    torno(m('Botao','Pocket button'),ORIGEM,[(-.1,.5),(.023,.48),(.092,.421),(.1,.368)],8,2,caps=True)
    p=m('Pesponto','Recessed front seam|Track stripe|Sling strap')
    perfil(p,[(-.5,0,0,.05,.031),(-.15,0,.026,.054,.029),(.27,0,.032,.05,.031),(.5,0,-.008,.052,.027)],6,.39)
    p=m('Bainha','Jersey stripe|Jacket waist band|Pocket welt|Sling zip|Reflective back stripe')
    curva(p,[(-.5,0,-.104),(-.253,.005,-.003),(0,.009,.023),(.253,.005,-.003),(.5,0,-.104)],.041,5)
    aro(m('Cinto','Belt strap'),ORIGEM,.073,.5,.054,14,1)
    p=m('Presilha','Belt buckle|Zipper pull')
    curva(p,[(-.30,-.4,0),(-.464,-.24,0),(-.464,.24,0),(-.30,.4,0),(.30,.4,0),(.464,.24,0),(.464,-.24,0),(.30,-.4,0),(-.30,-.4,0)],.078,4)
    haste(p,(-.44,0,0),(.107,0,.025),.069,.051,5)
    p=m('Tenis','Sneaker upper','Sphere')
    casco(p,[(-.532,0,.023,.147,.16),(-.398,0,.056,.205,.221),(-.177,0,.084,.23,.224),
             (.057,0,.021,.207,.172),(.219,0,-.033,.236,.143),(.415,0,-.071,.202,.116),
             (.496,0,-.103,.149,.089),(.541,0,-.126,.062,.061)],10,.59,'tenis')
    for j in range(4):
        z=.087*j-.181;y=.295-.04*j
        curva(p,[(-.159,y-.059,z),(.02,y+.012,z+.039),(.158,y-.062,z+.014)],.018,4)
    # Borda almofadada ao redor do tornozelo, com recorte na garganta.
    curva(p,[(.168*cos(i*pi/8),.231-.044*sin(i*pi/8),-.292+.142*sin(i*pi/8)) for i in range(17)],.037,6,'cadarco')
    for i in (-1,1):
        curva(p,[(i*.198,-.005,-.386),(i*.241,.016,-.179),(i*.21,.071,-.023),(i*.23,-.031,.15)],.019,4)
        curva(p,[(i*.239,-.024,-.177),(i*.224,.009,-.034),(i*.229,-.038,.113)],.011,4)
    p=m('Sola','Sneaker sole|Left sneaker sole|Right sneaker sole')
    casco(p,[(-.478,0,.02,.155,.055),(-.361,0,0,.221,.085),(-.108,0,0,.2,.062),(.041,0,0,.21,.076),
             (.248,0,0,.23,.084),(.416,0,.019,.207,.077),(.503,0,.061,.142,.061)],8,.46,'sola')
    for i in range(5):
        bloco(p,(0,-.079,.127+i*.061),(.344,.029,.03),.33)
    mala(m('Mochila','Canvas shell','Capsule'),True)
    mala(m('Bolsa','Crossbody bag|Sling case','Capsule'))
    p=m('Bolso','Front pocket')
    friso(p,ORIGEM,(.9,.6,.31),.37)
    bloco(p,(0,.154,-.172),(.863,.217,.078),.25)
    p=m('Impermeavel','Waterproof back','Capsule')
    perfil(p,[(-.54,0,.02,.517,.186),(-.422,0,0,.468,.201),(.114,0,-.028,.41,.144),(.4,0,0,.454,.171),(.519,0,.068,.194,.144)],10,.794,'capa')
    for j in(-1,0,1):
        curva(p,[(j*.25,-.49,-.149),(j*.21,-.268,-.165),(j*.21,.26,-.126)],.037,5)
    p=m('Capuz','Folded hood','Capsule')
    perfil(p,[(-.439,0,0,.197,.17),(-.11,0,-.099,.439,.219),(.204,0,-.037,.501,.311),(.413,0,.039,.436,.199)],10,.77,'hood')
    curva(p,[(-.43,.301,.106),(-.362,.216,-.187),(0,.149,-.36),(.362,.216,-.187),(.43,.301,.106)],.041,5)
    p=m('Radio','Duty radio')
    friso(p,(0,-.16,0),(.72,.967,.29),.32)
    haste(p,(-.214,.27,0),(-.262,.865,0),.051,.032,6)
    for i in range(3):
        bloco(p,(0,.01-.14*i,.139),(.512,.055,.049),.21)
    c.catalogo['Oficina'].append(colete())

def gerar(c):
    cima(c)
    baixo(c)

