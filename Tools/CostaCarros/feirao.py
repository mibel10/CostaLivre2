"""Conjuntos comerciais: lapidação, ourivesaria e produtos para interação e inspeção."""
from talha import *
from interiores import mesa, gavetas, divisoria, banco, tampo, coluna
from rua import caixa, pilar

def lapidacao(p,s=1.):
    # Facetas planas alternadas: pavilhão, cintura, estrela do topo e mesa.
    n=10
    def anel(y,r,d):return [(r*s*cos(2*pi*(j+d)/n),y*s,r*s*sin(2*pi*(j+d)/n)) for j in range(n)]
    a,b,c,d,e=anel(-.468,.035,.5),anel(-.067,.488,.5),anel(-.016,.500,.5),anel(.193,.39,0),anel(.276,.277,.5)
    for u,v,t in ((a,b,False),(b,c,False),(c,d,True),(d,e,True)):
        for i in range(n):
            j=(i+1)%n
            x,y,z=lerp(u[i],v[j],.5)
            if not t:p.face([u[i],v[i],v[j],u[j]],(x,0,z))
            else:
                p.face([u[i],u[j],v[j]],(x,.25*s,z))
                p.face([u[i],v[i],v[j]],(x,.25*s,z))
    p.face(a,(0,-1,0));p.face(e,(0,1,0))

def mercadoria(p,pega=False):
    # Sapatas, junção entre conchas, dois fechos e alça recuada.
    friso(p,(0,-.142,.018),(.973,.67,.81),.24)
    friso(p,(0,.31,.018),(.978,.192,.812),.22)
    friso(p,(0,.184,.018),(1,.051,.856),.3)
    for x in(-.324,.324):
        bloco(p,(x,.163,-.415),(.086,.21,.072))
        bloco(p,(x,-.474,.032),(.153,.052,.692))
    if pega:
        curva(p,[(-.16,.402,.019),(-.135,.508,.02),(.135,.508,.02),(.16,.402,.019)],.024)
    else:friso(p,(0,-.049,-.4),(.373,.158,.05))

def pasta_de_campo(p):
    # Maleta rígida, com punho de vão aberto centralizado no osso da mão.
    # O mesmo molde escala para as evidências na rua e a pasta dos passantes.
    casco(p,[(-.419,0,-.082,.431,.339),(-.351,0,-.08,.485,.402),
             (.366,0,-.08,.485,.402),(.422,0,-.082,.431,.339)],8,.24)
    bloco(p,(0,-.08,-.003),(1,.822,.074),.26)
    curva(p,[(-.193,.282,0),(-.185,.427,0),(-.127,.466,0),
             (.127,.466,0),(.185,.427,0),(.193,.282,0)],.037,6)
    for s in (-1,1):
        bloco(p,(s*.308,.307,-.031),(.107,.074,.216))
        bloco(p,(s*.331,-.487,.004),(.16,.054,.636))
        for lado in (-1,1):
            painel(p,[(s*x,y,.444*lado)for x,y in ((.246,-.415),(.433,-.415),
                (.433,.232),(.341,.232))],(0,0,lado),.12)
    bloco(p,(0,.074,-.437),(.249,.124,.051))
    for j in range(3):
        bloco(p,(0,-.085-.087*j,-.422),(.307-j*.05,.033,.042))

def espelho(p):
    friso(p,(0,.025,.032),(.953,.905,.832))
    for s in(-1,1):
        bloco(p,(s*.46,0,-.30),(.064,.95,.33))
        bloco(p,(0,s*.45,-.30),(.86,.068,.33))
    friso(p,(0,.001,-.406),(.85,.81,.094),.12)

def ameijoa(p):
    # Puxador em relevo acompanha o cursor/rotina da porta já existente.
    friso(p,(0,0,.037),(.981,.975,.894))
    friso(p,(0,.01,-.415),(.812,.845,.091),.18)
    friso(p,(.27,-.048,-.473),(.049,.32,.063))
    for y in(-.29,.31):friso(p,(-.464,y,-.399),(.068,.11,.113))

def aparelho(p):
    friso(p,(0,-.059,0),(.96,.8,.823),.32)
    friso(p,(.32,-.01,-.29),(.26,.736,.442),.355)
    friso(p,(-.098,.37,-.03),(.364,.237,.61),.352)
    torno(p,(.291,.386,.019),[(-.03,.094),(.032,.083)],8,1,caps=True)
    torno(p,(-.045,-.06,-.419),[(-.134,.22),(-.026,.282),(.074,.256)],12,2,caps=True)

def gerar(c):
    v=lambda k,n,f='Cube':c.molde('CidadeMostruario',k,n,f)
    p=v('ColunaDoAcervo','Display pedestal|Bullion display|Gems display|Data module display|Records display|Artifact display')
    perfil(p,[(-.5,0,0,.485,.478),(-.397,0,0,.484,.484),(-.353,0,0,.37,.351),(.31,0,0,.32,.316),
              (.393,0,0,.463,.452),(.485,0,0,.49,.49)],8,.288)
    p=v('SuporteDeCetim','Loot display tray|Tray')
    tampo(p)
    for s in(-1,1):
        bloco(p,(s*.475,.533,0),(.038,.206,.926))
        bloco(p,(0,.54,s*.463),(.901,.209,.049))
    p=v('PulseiraDoRelogio','Gold watch strap|Watch band')
    for j in range(-4,5):
        z=j*.11; h=.36-.016*abs(j); x=.48-.026*abs(j)
        perfil(p,[(-h,0,z,x*.84,.037),(0,0,z,x,.055),(h,0,z,x*.88,.045)],8,.26)
        if j<4:haste(p,(-x,-.06,z+.055),(x,-.06,z+.055),.039,n=6)
    p=v('MostradorAtlantico','Gold watch|Watch movement','Cylinder')
    torno(p,ORIGEM,[(-.46,.35),(-.378,.428),(.256,.431),(.334,.454),(.428,.415)],18,1,caps=True)
    aro(p,(0,.446,0),.051,.404,.056,18,1)
    haste(p,(.395,0,0),(.526,0,0),.083,.097,8)
    p=v('VinteQuatroHoras','Watch face','Cylinder')
    torno(p,ORIGEM,[(-.27,.459),(.22,.48)],24,1,caps=True)
    for i in range(12):
        t=i*pi/6
        haste(p,(.319*cos(t),.244,.319*sin(t)),(.44*cos(t),.244,.44*sin(t)),.041 if i%3==0 else .021,n=5)
    p=v('Ponteiro','Watch hands')
    perfil(p,[(-.32,0,0,.39,.397),(.097,0,.028,.49,.46),(.35,0,-.045,.294,.415)],6,.78)
    p=v('Cutelaria','Silverware','Capsule')
    casco(p,[(-.502,0,.11,.12,.04),(-.44,0,.055,.43,.16),(-.32,0,.04,.38,.139),
             (-.19,0,.023,.118,.09),(.409,0,0,.219,.126),(.492,0,0,.112,.067)],8,.691)
    p=v('CaboDePrata','Cutlery handle')
    casco(p,[(-.49,0,0,.188,.161),(-.224,0,0,.149,.158),(.25,0,.026,.278,.146),
            (.435,0,0,.419,.19),(.498,0,0,.306,.134)],8,.649)
    p=v('ConchaDePrata','Cutlery bowl','Sphere')
    perfil(p,[(-.49,0,0,.196,.203),(-.248,0,0,.354,.421),(.381,0,0,.49,.49),(.485,0,0,.478,.461)],10,.973)
    aro(p,(0,.46,0),.03,.464,.035,10,1)
    p=v('Prataria','Silver tray','Capsule')
    perfil(p,[(-.5,0,0,.312,.34),(-.185,0,0,.408,.418),(.32,0,0,.493,.492)],10,.612)
    aro(p,(0,.373,0),.096,.488,.037,10,1)
    espelho(v('MolduraDourada','Painting frame|Picture frame'))
    p=v('Barcos','Painted canvas|Canvas')
    bloco(p,(0,0,.1),(1,1,.68))
    for j in range(3):
        x=-.279+.229*j;h=.19-.025*j
        painel(p,[(x-.132,-.31,-.248),(x-.077,-.389,-.248),(x+.101,-.389,-.248),(x+.163,-.31,-.248)],(0,0,-1),.182)
        painel(p,[(x-.103,-.298,-.245),(x,h,-.245),(x+.034,-.298,-.245)],(0,0,-1),.163)
    p=v('Casarios','Painted skyline')
    perfil(p,[(-.5,0,0,.465,.476),(.246,0,0,.47,.478),(.427,0,0,.203,.46),(.481,0,0,.088,.348)],8,.139)
    for f,n,k in [('Sphere','Historic vase','Porcelana'),('Cylinder','Artifact','TalhaEmBarro')]:
        p=v(k,n,f)
        torno(p,ORIGEM,[(-.498,.235),(-.439,.272),(-.391,.215),(-.14,.45),(.069,.48),(.179,.398),
              (.304,.193),(.421,.165),(.458,.23),(.485,.218)],14,1,'forno',caps=True)
        for x in(-1,1):
            curva(p,[(.189*x,.401,0),(.36*x,.384,0),(.431*x,.273,0),(.378*x,.123,0)],.023,6)
    p=v('BocaDoVaso','Ceramic neck','Cylinder')
    torno(p,ORIGEM,[(-.5,.343),(.224,.377),(.391,.472),(.483,.452)],14,1,caps=True)
    p=v('Dobloes','Collectible coin|Coin relief','Cylinder')
    torno(p,ORIGEM,[(-.43,.375),(-.394,.486),(.397,.485),(.43,.391)],18,1,caps=True)
    for s in(-1,1):
        aro(p,(0,.426*s,0),.069,.39,.037,18,1)
        for j in range(-1,2):haste(p,(j*.119,.445*s,-.141),(j*.119,.445*s,.212-j*.06),.041,n=5)
    lapidacao(v('Lapidacao','Diamond|Ruby'))
    lapidacao(v('JoiaDaVitrine','Gems','Sphere'))
    m=Modelo('PedraBrilhante')
    lapidacao(m.tinta('Cut gemstone',None,VIDRO),.394)
    c.catalogo['CidadeMostruario'].append(m)
    p=v('Lingote','Bullion')
    perfil(p,[(-.495,0,0,.488,.464),(-.371,0,0,.495,.49),(.389,0,0,.39,.326),(.452,0,0,.345,.294)],8,.206)
    friso(p,(0,.451,0),(.36,.066,.28))
    p=v('Cedulas','Records|StealthValuable')
    for i in range(3):
        perfil(p,[(-.46+i*.304,.019*i,0,.455,.475,.027*i),(-.177+i*.304,.019*i,0,.451,.47,.032*i)],8,.112)
    bloco(p,(0,0,0),(.132,.95,.98))
    q=lambda k,n,f='Cube':c.molde('CidadeEletronicos',k,n,f)
    p=q('Registradora','Cash register')
    friso(p,(0,-.294,0),(.927,.383,.97))
    friso(p,(0,.013,.066),(.899,.314,.814))
    friso(p,(0,.293,.321),(.741,.336,.221))
    for i in range(-2,3):friso(p,(i*.148,.174,-.14),(.109,.091,.274))
    ameijoa(q('Cofre','Station safe box|VIP vault box|StealthSafe'))
    mercadoria(q('Caixeta','Pharmacy lockbox|Lottery cash case|Marked case'))
    pasta_de_campo(q('Pasta','Maleta de evidências'))
    p=q('Catraca','Safe dial','Cylinder')
    torno(p,ORIGEM,[(-.457,.351),(-.126,.488),(.282,.42),(.477,.321)],12,caps=True)
    p=q('VidroDePerfume','Perfume bottle')
    perfil(p,[(-.489,0,0,.386,.392),(-.357,0,0,.484,.463),(.261,0,0,.441,.458),(.389,0,0,.258,.268),(.486,0,0,.195,.19)],10,.57,'cristal')
    friso(p,(0,-.026,-.412),(.52,.296,.092))
    p=q('TampaDoPerfume','Perfume cap')
    perfil(p,[(-.47,0,0,.383,.402),(-.318,0,0,.334,.331),(.32,0,0,.495,.48),(.486,0,0,.366,.355)],8,.427)
    p=q('FechoMetalico','Latch|Gold band');friso(p,ORIGEM,(1,.73,.8))
    p=q('BaseNotebook','Laptop keyboard|Notebook base')
    friso(p,(0,-.113,0),(.993,.746,.983))
    friso(p,(0,.287,-.295),(.315,.079,.227))
    for j in range(4):
        friso(p,(0,.27,.015+j*.112),(.756,.079,.082))
    espelho(q('TelaNotebook','Laptop screen|Notebook lid|ATM screen'))
    p=q('CorpoDeCamera','Camera body|Digital camera')
    aparelho(p)
    p=q('Objetiva','Camera lens','Cylinder')
    torno(p,ORIGEM,[(-.494,.469),(-.422,.492),(-.336,.458),(-.017,.45),(.055,.397),
             (.22,.398),(.353,.453),(.493,.432)],16,caps=True)
    aro(p,(0,.485,0),.032,.428,.038,16,1)
    p=q('Placa','Graphics board|Graphics card|Data module')
    bloco(p,(0,-.284,0),(.96,.25,.901))
    bloco(p,(0,.03,-.053),(.906,.489,.796))
    for x in(-.25,.25):torno(p,(x,.222,-.04),[(-.08,.197),(.164,.192)],10,1,caps=True)
    for z in(-1,1):bloco(p,(0,.324,z*.369-.052),(.825,.199,.053))
    p=q('Turbina','Graphics fan','Cylinder')
    aro(p,ORIGEM,.124,.479,.045,14,1)
    torno(p,ORIGEM,[(-.104,.14),(.133,.132)],9,caps=True)
    for j in range(9):
        t=j*2*pi/9
        def vento(r,q,h):return r*cos(t+q),h,r*sin(t+q)
        painel(p,[vento(.116,-.077,.072),vento(.446,.041,-.076),vento(.453,.264,-.076),vento(.139,.449,.072)],(0,1,0),.055)
    gavetas(q('Comando','Control cabinet|Quadro isolado do palco|Maré de Virada · quadro elétrico'),2,True)
    p=q('Terminal','ATM pedestal');gavetas(p,1)
    friso(p,(0,.274,-.373),(.816,.48,.153))
    friso(p,(0,.039,-.413),(.788,.065,.142))
    p=q('Teclas','ATM keypad')
    friso(p,(0,-.286,0),(.984,.357,.874))
    for j in (-1,0,1):
        for k in range(-1,2):friso(p,(j*.284,.022,k*.264),(.2,.292,.171))
    p=q('PortaDoCasarao','Heist door')
    divisoria(p)
    p=q('CamaDoCasarao','Bedroom bed')
    friso(p,(0,-.223,0),(.936,.423,.987))
    friso(p,(0,.064,0),(.97,.274,.916),.4)
    for x in (-.243,.243):friso(p,(x,.282,.271),(.427,.212,.276),.57)
    banco(q('SofaDaSala','Sofa cover'),True,True)
    mesa(q('MesaDaSala','Table cover'))
    gavetas(q('ComodaDaSala','Dresser cover'),3)
    gavetas(q('BalcaoDeLoja','Robbery counter|Balcão do comércio|Fashion shop counter'),2,True)
    gavetas(q('GuardaRoupa','Wardrobe'),2,True)
    p=q('ToldoDeLona','Robbery awning')
    perfil(p,[(-.48,0,0,.479,.475),(-.254,0,0,.49,.482),(.392,0,.284,.478,.18)],8,.2)
    for j in range(-4,5):haste(p,(j*.1-.047,-.36,-.417),(j*.1+.047,-.36,-.417),.093,n=6)

