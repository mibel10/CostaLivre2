"""Madeira chanfrada, desenho de mobiliário e peças de exposição do litoral."""
from talha import *
from rua import engradado,veneziana,pilar

def almofada(p,n=10,botoes=False):
    perfil(p,[(-.479,0,0,.348,.367),(-.353,0,0,.469,.456),(-.035,0,.019,.494,.476),
          (.041,0,.018,.495,.479),(.368,0,0,.461,.445),(.496,0,0,.371,.369)],n,.412,'linho')
    if botoes:
        for x in (-.247,0,.247):
            for z in(-.159,.139):
                torno(p,(x,.484,z),[(-.018,.041),(.022,.026)],6,caps=True)

def tampo(p):
    perfil(p,[(-.5,0,0,.423,.426),(-.248,0,0,.472,.47),(-.111,0,0,.491,.491),
      (.38,0,0,.496,.491),(.5,0,0,.466,.464)],8,.234)

def banco(p,duplo=False,encosto=False):
    # Base recuada e almofadas separadas para leitura mesmo sem textura.
    for s in(-1,1):
        for t in (-1,1):
            haste(p,(s*.452,-.493,t*.382),(s*.378,-.159,t*.334),.029,.064,5)
    bloco(p,(0,-.064,0),(.946,.278,.862))
    for k in range(2 if duplo else 1):
        x=(-.25+.5*k) if duplo else 0
        raio=.248 if duplo else .482
        perfil(p,[(.035,x,-.019,raio*.809,.342),(.111,x,-.021,raio,.431),(.322,x,-.016,raio,.459),
            (.425,x,-.02,raio*.916,.42),(.481,x,0,raio*.811,.35)],8,.393,('assento',k))
    if encosto:
        bloco(p,(0,.049,.38),(.962,.428,.163))
        for s in(-1,1):
            bloco(p,(s*.459,.176,.014),(.089,.586,.731),.32)

def coluna(p):
    torno(p,ORIGEM,[(-.5,.464),(-.4,.482),(-.342,.293),(-.259,.192),(.193,.172),
       (.286,.218),(.331,.302),(.449,.36),(.5,.392)],10,1,'torno',caps=True)

def gavetas(p,n,duas=False,prateleira=False):
    bloco(p,(0,-.459,0),(.876,.089,.777),.126)
    bloco(p,(0,.451,0),(.993,.098,.962),.086)
    for s in(-1,1):bloco(p,(s*.45,0,0),(.071,.92,.899),.083)
    bloco(p,(0,-.012,.424),(.847,.841,.061))
    for j in range(n):
        y=-.41+.808*(j+.5)/n
        if prateleira:
            bloco(p,(0,y-.414/n,0),(.861,.038,.886))
            continue
        for i in range(2 if duas else 1):
            x=i*.429-.214 if duas else 0
            bloco(p,(x,y,-.019),(.408 if duas else .826,.736/n,.839),.113)
            bloco(p,(x,y+.182/n,-.457),(.189 if duas else .366,.082/n,.06),.136)

def mesa(p,quadro=False):
    bloco(p,(0,.411,0),(.994,.149,.984),.205)
    for s in (-1,1):
        for t in (-1,1):haste(p,(s*.421,-.489,t*.393),(s*.345,.372,t*.326),.045,.074,5)
    for t in(-1,1):bloco(p,(0,.244,t*.332),(.765,.188,.082))
    if quadro:
        bloco(p,(0,-.076,.334),(.714,.545,.078))
        for x in (-.296,.296):bloco(p,(x,-.131,0),(.048,.551,.69))

def fachada(p,simples=False):
    bloco(p,(0,0,.026),(.929,.969,.879),.198)
    for s in(-1,1):
        bloco(p,(s*.448,-.008,-.43),(.054,.926,.12))
        if not simples:
            bloco(p,(0,s*.44,-.426),(.862,.052,.125))
    bloco(p,(0,.03,-.452),(.741,.618,.093),.228)

def divisoria(p,girado=False,dupla=False):
    def q(x,y,z,w,h,d):
        if girado:bloco(p,(z,y,x),(d,h,w),.105)
        else:bloco(p,(x,y,z),(w,h,d),.119)
    q(0,0,0,.985,.994,.561)
    for s in(-1,1):
        for lado in(-1,1):
            q(lado*.432,0,s*.278,.109,.987,.179)
            q(0,lado*.441,s*.33,.799,.098,.143)
        if dupla:q(0,0,s*.301,.051,.812,.225)
        for j in range(3):
            y=.276-.256*j
            for a in((-1,1) if dupla else (0,)):
                q(a*.206,y,s*.305,.301 if dupla else .632,.199,.134)
        if not girado:
            for k in((-1,1) if dupla else (1,)):
                q(k*.056 if dupla else .374,0,s*.441,.041,.245,.082)

def gerar(c):
    def m(id,nomes,form='Cube',cond=''):return c.molde('CidadeMobiliario',id,nomes,form,cond)
    banco(m('Poltrona','Seat upholstered base'))
    p=m('Concha','Upholstered back')
    casco(p,[(-.481,0,.023,.386,.404),(-.374,0,.048,.475,.467),(.303,0,.026,.491,.468),
             (.501,0,-.004,.407,.409)],10,.471,'esponja')
    p=m('Estribo','Chair frame')
    for s in(-1,1):
        haste(p,(s*.47,-.47,-.393),(s*.362,.469,-.33),.056,.071,5)
        haste(p,(s*.47,-.47,.386),(s*.362,.469,.319),.056,.071,5)
        haste(p,(s*.47,-.472,-.396),(s*.47,-.472,.389),.049,n=5)
    banco(m('Sofa','Low sofa|Upholstered bench'),True,True)
    p=m('Duplo','Bench back|Sofa back')
    for s in(-1,1):pod(p,(s*.239,0,0),(.49,.989,.947),10,.49,('forro',s))
    almofada(m('Travesseiro','Pillow'),12)
    almofada(m('Colchao','Medical mattress|Fabric cushion','Cube','tamanho.z > 1f'),10,True)
    p=m('Almofada','Fabric cushion','Cube','tamanho.z <= 1f')
    for s in(-1,1):
        perfil(p,[(-.5,s*.241,0,.209,.365),(-.281,s*.242,0,.249,.468),(.297,s*.243,0,.245,.49),
            (.499,s*.243,0,.176,.37)],10,.449,('fofa',s))
    p=m('Cama','Platform bed')
    for s in(-1,1):
        for t in(-1,1):bloco(p,(s*.41,-.349,t*.416),(.107,.322,.109))
        bloco(p,(s*.454,.18,0),(.089,.555,.98))
        bloco(p,(0,.18,s*.416),(.847,.49,.122))
    bloco(p,(0,.085,0),(.853,.199,.789))
    p=m('Cabeceira','Headboard')
    bloco(p,(0,0,.18),(.984,.982,.497),.347)
    for j in range(-2,3):pod(p,(.19*j,.048,-.157),(.189,.809,.597),8,.343)
    p=m('MacaClinica','Bed base')
    bloco(p,(0,.059,0),(.927,.474,.941))
    for s in(-1,1):
        bloco(p,(0,.002,.467*s),(.986,.947,.062))
        bloco(p,(s*.383,-.32,0),(.079,.358,.844))
    p=m('Rodizio','Rodízios da cama hospitalar')
    for s in(-1,1):
        for t in(-1,1):
            haste(p,(.411*s,-.281,.419*t),(.379*s,.5,.366*t),.034,n=5)
            torno(p,(s*.411,-.337,t*.421),[(-.051,.107),(.051,.116)],8,0,caps=True)
        haste(p,(s*.374,.166,.394),(s*.374,.166,-.394),.033,n=5)
    banco(m('SemEncosto','Cafe chair'))
    p=m('MesaCafe','Cafe table')
    torno(p,ORIGEM,[(-.49,.313),(-.391,.43),(-.245,.477),(.131,.481),(.421,.467),
          (.5,.422)],14,1,'pedra',caps=True)
    coluna(m('PeCentral','Cafe table pedestal'))
    p=m('Xicara','Cup','Cylinder')
    torno(p,ORIGEM,[(-.974,.228),(-.841,.267),(-.717,.303),(.678,.428),(.891,.434),
          (.969,.388),(.874,.368),(-.621,.239),(-.718,.211)],10,1,'ceramica',caps=True)
    curva(p,[(.276,.586,0),(.428,.665,0),(.583,.417,0),(.589,-.113,0),(.484,-.44,0),(.303,-.412,0)],.053,5)
    mesa(m('Mesinha','Low visitor table'))
    mesa(m('Escrivaninha','Work surface|Service desk|Computer display table|Mesa do mosaico'),True)
    p=m('Folheto','Visitor brochures')
    for i in range(4):
        x=-.192+i*.118
        bloco(p,(x,-.32+i*.218,0),(.645,.207,.87),.053)
        bloco(p,(x-.286,-.22+i*.218,0),(.048,.071,.887),.052)
    p=m('Tapete','Reception rug|Tapete personalizável')
    bloco(p,ORIGEM,(.899,.914,.932),.109)
    for s in(-1,1):
        for i in range(-6,7):bloco(p,(.462*s,-.11,.071*i),(.073,.437,.047))
    def mob(id,nome,form='Cube',cond=''):return c.molde('CidadeLoja',id,nome,form,cond)
    gavetas(mob('Criado','Bedside cabinet|Oak side cabinet'),3)
    gavetas(mob('Ferramentas','Tool drawers|Work bench|Bancada personalizável da garagem'),4,True)
    gavetas(mob('Estante','Records and stock shelving|Upper cabinet'),3,True,True)
    gavetas(mob('Vitrine','Exhibition cabinet|Display cabinet'),2,True)
    gavetas(mob('Gaveta','Storage trays|Spare parts bins'),1)
    p=mob('Prateleira','Display shelf')
    bloco(p,(0,0,.347),(.974,.956,.171))
    for s in(-1,1):
        bloco(p,(s*.442,-.023,0),(.064,.954,.978));bloco(p,(0,.425*s,0),(.906,.071,.881))
    tampo(mob('Tampo','Counter stone top|Countertop|Shelf rail|Workbench steel top'))
    engradado(mob('Estoque','Morning stock'),True)
    p=mob('Balcao','Service counter|Visitor counter|Loot exchange counter')
    perfil(p,[(-.497,0,.019,.433,.346),(-.434,0,.023,.437,.347),(-.389,0,0,.464,.441),
              (.311,0,0,.459,.448),(.327,0,0,.471,.457),(.433,0,0,.487,.486),(.492,0,0,.483,.486)],8,.247)
    for i in range(-2,3):bloco(p,(i*.148,-.041,-.449),(.114,.54,.077))
    p=mob('Painel','Street opening sign|Exhibition divider panel|Facade sign panel')
    bloco(p,ORIGEM,(.969,.96,.722),.287)
    for s in(-1,1):bloco(p,(0,s*.444,0),(.872,.061,.988))
    p=mob('Sanefa','Loot exchange awning|Entry canopy')
    for j in range(-3,4):
        x=j*.139
        painel(p,[(x-.07,.363,.481),(x+.07,.363,.481),(x+.07,.024,-.481),(x-.07,.024,-.481)],(0,1,-.353),.089)
        painel(p,[(x-.07,.023,-.481),(x+.07,.023,-.481),(x+.065,-.308,-.481),(x,-.413,-.481),(x-.065,-.308,-.481)],(0,0,-1),.056)
    p=mob('Caixa','Caixa eletrônico')
    casco(p,[(-.5,0,-.263,.412,.234),(-.28,0,-.043,.476,.442),(.309,0,0,.476,.491),(.5,0,0,.411,.47)],8,.187)
    bloco(p,(0,.052,-.385),(.69,.109,.151))
    for i in range(3):
        for j in range(3):bloco(p,(.161*(j-1),-.211+i*.051,-.488),(.122,.034,.039))
    p=mob('Abajur','Reading lamp')
    torno(p,ORIGEM,[(-.497,.344),(-.436,.338),(-.381,.143),(-.339,.053),(-.012,.043),
                     (.038,.449),(.491,.33),(.491,.272),(.073,.405)],11,1,'luz',caps=True)
    p=mob('Arandela','Pendant housing|Ceiling luminaire','Cube','tamanho.x < .75f')
    torno(p,ORIGEM,[(-.491,.267),(-.331,.398),(-.242,.49),(.223,.409),(.336,.28),(.49,.241)],10,1,'luz',caps=True)
    p=mob('Calha','Ceiling luminaire','Cube','tamanho.x >= .75f')
    bloco(p,(0,.25,0),(.988,.467,.939),.229)
    for s in(-1,1):haste(p,(-.435,-.126,s*.21),(.435,-.126,s*.21),.123,n=6)
    p=mob('Teclado','Keyboard')
    bloco(p,(0,-.234,0),(.977,.453,.976))
    for i in range(3):
        for j in range(6):bloco(p,((j-2.5)*.158,.106,(i-1)*.252),(.145,.501,.231))
    fachada(mob('Expositor','Monitor|Patient monitor|Computer display|Public information terminal'))
    fachada(mob('PainelPC','Computer panel|Visor do caixa|Painel do mosaico|Exhibit frame'),True)
    friso(mob('Tela','Powered display|Exhibit panel|Mounted canvas'),ORIGEM,(1,1,1),.23)
    p=mob('Liga','Light switch|Elevator call button')
    bloco(p,(0,0,.149),(.979,.989,.65),.312)
    bloco(p,(0,.021,-.253),(.52,.631,.448),.164)
    pilar(mob('Suporte','Device stand|Artifact mount'))
    def arte(id,nome,form='Cube',cond=''):return c.molde('CidadeMuseu',id,nome,form,cond)
    p=arte('FlorDaMare','Sculpture','Sphere')
    for j in range(3):
        a=j*DOIS_PI/3
        curva(p,[(.41*sin(t)*cos(a),-.416+.69*sin(t*.5),.41*sin(t)*sin(a)+.048*cos(t*2)) for t in (i*pi/7 for i in range(8))],.061,6)
    torno(p,ORIGEM,[(-.478,.351),(-.41,.328),(-.36,.15)],10,1,caps=True)
    pod(p,(0,.31,0),(.243,.38,.231),10,.824)
    p=arte('Anfora','Ceramic vessel','Capsule')
    torno(p,ORIGEM,[(-.985,.318),(-.904,.303),(-.857,.219),(-.731,.271),(-.265,.398),
          (.175,.417),(.531,.229),(.757,.172),(.837,.263),(.923,.259),(.998,.193),(.767,.116),(.487,.182)],12,1,'barro',caps=True)
    for s in(-1,1):
        curva(p,[(s*.174,.71,0),(s*.384,.749,0),(s*.496,.562,0),(s*.47,.275,0),(s*.362,.169,0)],.046,6)
    pilar(arte('Pedestal','Pedestal do núcleo|Exhibit plinth|Museum plinth'))
    p=arte('Nucleo','Núcleo Cintilante|Núcleo entregue','Sphere')
    perfil(p,[(-.493,0,0,.047,.047,.35),(-.174,0,0,.315,.321,.671),(.026,0,0,.426,.427,.295),
           (.211,0,0,.36,.36,.11),(.484,0,0,.095,.088,-.095)],7,1)
    for s in(-1,1):aro(p,(0,s*.067,0),.024,.462,.032,13,1)
    p=arte('AroExpositor','Aro da exposição|Faixa de luz do núcleo')
    aro(p,(0,0,0),.395,.481,.097,14,1)
    p=arte('Joia','Peça prismática|Jewellery display','Sphere')
    perfil(p,[(-.479,0,0,.071,.074,.367),(.071,0,0,.483,.487,.27),(.149,0,0,.476,.474,.27),(.462,0,0,.268,.271,.09)],7)
    perfil(arte('Prisma','Peça prismática'),[(-.489,0,0,.375,.373),(.314,0,0,.49,.49),(.478,0,0,.36,.364,.38)],6)
    p=arte('Espelho','Mirror frame')
    for s in(-1,1):
        bloco(p,(0,.447*s,0),(.943,.108,.969));bloco(p,(0,0,s*.437),(.936,.82,.129))
    bloco(p,(.377,0,0),(.202,.858,.842))

    def mov(id,nome,form='Cube',cond=''):return c.molde('CidadeFerragens',id,nome,form,cond)
    divisoria(mov('PortaInterna','Room door'),True)
    divisoria(mov('PortaDoEdificio','Hinged entrance leaf'))
    divisoria(mov('Portao','Property entrance'),False,True)
    p=mov('Macaneta','Room lever')
    torno(p,(.304,.018,-.31),[(-.19,.21),(.19,.212)],8,0,caps=True)
    curva(p,[(.402,0,-.316),(-.284,0,-.323),(-.412,0,-.168),(-.426,.124,.461)],.112,6)
    p=mov('Corrimao','Stair rail|Stairwell guard|Cab rail')
    for s in(-1,1):haste(p,(0,s*.411,-.5),(0,s*.411,.5),.084,n=5)
    for j in(-2,-1,0,1,2):haste(p,(0,-.427,j*.212),(0,.427,j*.212),.031,n=5)
    p=mov('Mastro','Revolving spindle','Cylinder')
    torno(p,ORIGEM,[(-1,.5),(-.894,.499),(-.889,.281),(-.189,.28),(-.175,.341),(.177,.338),
                   (.191,.28),(.891,.281),(.896,.497),(1,.497)],8,caps=True)
    p=mov('VidroCortado','Revolving glass wings|Left sliding glass|Right sliding glass')
    # Uma única lâmina sem painéis sobrepostos. Mantém a espessura do vidro.
    casco(p,[(-.488,0,0,.482,.492),(-.355,0,0,.497,.497),(.361,0,0,.497,.497),
             (.488,0,0,.482,.491)],8,.061)
    p=mov('PersianaOficina','Garage shutter')
    bloco(p,ORIGEM,(.979,.986,.484),.113)
    for j in range(-6,7):
        for s in(-1,1):bloco(p,(0,j*.075,s*.214),(.98,.067,.484),.155)
    p=mov('PortaElevador','Lift landing gate')
    for s in(-1,1):
        bloco(p,(s*.246,0,.082),(.484,.982,.813),.148)
        for r in(-1,1):
            bloco(p,(s*.264,.087,.368*r),(.37,.64,.223),.085)
            bloco(p,(s*.104,-.336,.386*r),(.041,.097,.174))
    p=mov('PainelCabine','Cab controls')
    bloco(p,(0,0,.14),(.981,.963,.661),.278)
    for s in(-1,1):
        for i in range(3):
            torno(p,(s*.165,(i-1)*.23,-.323),[(-.116,.071),(-.079,.091),(.19,.093)],8,2,caps=True)
    p=mov('Cabine','Cab rear wall|Cab side wall','Cube','tamanho.x >= tamanho.z')
    bloco(p,(0,0,.119),(.989,.989,.738),.084)
    for i in range(-2,3):bloco(p,(i*.19,.014,-.325),(.173,.861,.233))
    p=mov('CabineLado','Cab rear wall|Cab side wall','Cube','tamanho.x < tamanho.z')
    bloco(p,ORIGEM,(.546,.989,.989))
    for s in(-1,1):
        for i in range(-2,3):bloco(p,(s*.335,.018,i*.191),(.288,.856,.171))
    tampo(mov('CabineTeto','Cab ceiling|Cab platform'))
    p=mov('SuporteTela','Base do monitor')
    perfil(p,[(-.498,0,0,.467,.447),(-.339,0,0,.438,.438),(-.223,0,.083,.134,.181),
            (.286,0,.111,.101,.142),(.35,0,0,.197,.217),(.491,0,0,.198,.218)],8,.449)
    p=mov('Pilar','Metal entry column|Upper facade mullion|Lift jamb')
    # Montante quase quadrado: o perfil antigo deixava a ponta do
    # vidro solta nos cantos. Gola abaixo do capitel e pé sem recortes.
    perfil(p,[(-.5,0,0,.5,.50),(-.424,0,0,.5,.5),(-.404,0,0,.473,.449),
              (.362,0,0,.473,.449),(.392,0,0,.492,.49),(.423,0,0,.492,.49),
              (.443,0,0,.468,.46),(.46,0,0,.5,.5),(.5,0,0,.5,.5)],8,.083)
    p=mov('Friso','Stone window base|Stone window lintel|Lift header|Workshop fascia')
    # Pingadeira dupla envolvendo também o lado estreito da oficina.
    perfil(p,[(-.5,0,0,.5,.5),(-.405,0,0,.5,.5),(-.371,0,0,.498,.451),
              (-.319,0,0,.498,.451),(-.29,0,0,.5,.49),(.323,0,0,.5,.49),
              (.35,0,0,.498,.46),(.413,0,0,.5,.5),(.5,0,0,.5,.5)],8,.019)
    p=mov('Moldura','Stone window jamb')
    bloco(p,(0,0,.04),(.996,.998,.92),.017)
    for lado in(-1,1):
        bloco(p,(lado*.394,0,-.44),(.184,.994,.118),.114)
    bloco(p,(0,0,-.439),(.406,.919,.091),.37)
