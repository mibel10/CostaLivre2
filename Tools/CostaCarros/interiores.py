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

# Linha Enseada: contorno de casco, pés abertos e leve recuo da base.
# As peças inteiriças antigas acima continuam atendendo às salas de missão.
def estofado(p, x, y, z, w, h, d, inclinacao=0):
    # Costura em relevo na meia-altura, sem uma segunda malha de acabamento.
    secoes = [(-.5,.76),(-.36,.967),(-.035,.974),(0,1),(.055,.976),(.346,.941),(.50,.704)]
    perfil(p,[(y+t*h,x,z+t*inclinacao,w*r/2,d*r/2) for t,r in secoes],8,.332,('linho',x,z))

def banco_enseada(p,sofa):
    if sofa:
        # O acolchoado se apoia aqui no hotel; na recepção, os dois
        # assentos são também a superfície de uso sem um objeto adicional.
        for lado in (-1,1):
            bloco(p,(lado*.342,-.372,0),(.074,.256,.687),.31)
            perfil(p,[(-.172,lado*.421,0,.053,.387),(.365,lado*.456,.012,.044,.432),
                      (.50,lado*.451,.015,.039,.384)],8,.291)
            perfil(p,[(.002,lado*.199,0,.178,.388),(.117,lado*.198,0,.199,.486),
                      (.287,lado*.199,0,.194,.484),(.369,lado*.199,0,.163,.392)],8,.246,('assento',lado))
        bloco(p,(0,-.124,.014),(.929,.293,.922),.29)
    else:
        # Base sólida também quando a armação detalhada ainda não foi
        # carregada pelo streaming do cômodo.
        perfil(p,[(-.5,0,.01,.356,.339),(-.36,0,.01,.373,.371),
                  (-.29,0,.01,.424,.417),(.078,0,0,.467,.465)],8,.393)
        estofado(p,0,.251,0,1,.498,1)

def encosto_curvo(p):
    # Seções verticais em arco: bordas abraçam o assento, topo inclinado.
    anterior=None
    for j in range(-4,5):
        u=j/4
        z=.101-.391*u*u
        h=.5-.135*u*u
        contorno=[(-.5,-.204),(-.412,-.304),(h-.114,-.106),(h-.019,-.045),
                  (h,.236),(h-.061,.319),(-.449,.119),(-.5,.043)]
        atual=[(u*.5,y,z+v) for y,v in contorno]
        if anterior:
            for i in range(len(atual)):
                a,b=atual[i-1],atual[i]
                p.face([anterior[i-1],anterior[i],b,a],(0,b[2]-a[2],a[1]-b[1]),('curva',i))
        if abs(j)==4:p.face(atual,(u,0,0))
        anterior=atual

def cama_enseada(p):
    # Estrado contínuo e duas travessas em V por baixo das laterais.
    bloco(p,(0,.342,0),(.998,.316,.994),.244)
    bloco(p,(0,.116,.009),(.898,.154,.912),.273)
    for sinal in (-1,1):
        x=sinal*.345
        painel(p,[(x-.102,.088,-.409),(x+.102,.088,-.409),
                  (x+.059+sinal*.068,-.5,-.409),(x-.059+sinal*.068,-.5,-.409)],
               (0,0,-1),.818)
        bloco(p,(sinal*.461,.167,0),(.075,.171,.966),.298)

def cabeceira(p):
    # Painel em arco de canoa, estofamento gomo a gomo.
    perfil(p,[(-.5,0,.267,.492,.17),(.223,0,.261,.5,.197),(.338,0,.271,.447,.18)],8,.23)
    for j in range(-3,4):
        y=.5-.206*(j/3)**2
        x=j*.136
        casco(p,[(-.496,x,-.016,.052,(y+.23)*.43),(-.375,x,(y-.27)/2,.065,(y+.27)/2),
                 (.168,x,(y-.27)/2,.066,(y+.27)/2)],8,.273,('gomo',j))

def escrivaninha(p):
    # Pé tipo trenó à esquerda; gaveteiro lateral à direita. O tampo
    # recebe o teclado e o monitor já posicionados no interior.
    bloco(p,(0,.437,0),(1,.126,1),.224)
    bloco(p,(.128,-.023,.371),(.652,.634,.054),.13)
    for z in (-.384,.384):
        haste(p,(-.452,-.472,z),(-.37,.392,z*.898),.032,.053,5)
    haste(p,(-.452,-.467,-.38),(-.452,-.467,.38),.033,n=5)
    bloco(p,(.319,-.411,.016),(.241,.178,.676),.071)
    bloco(p,(.315,.022,.04),(.315,.715,.773),.121)
    for j in range(3):
        h=.244-.224*j
        bloco(p,(.313,h,-.373),(.299,.203,.072),.132)
        bloco(p,(.313,h+.05,-.414),(.134,.023,.038),.176)

def mesinha(p):
    perfil(p,[(.314,0,0,.407,.405),(.381,0,0,.493,.481),(.46,0,0,.5,.5),
              (.5,0,0,.487,.493)],12,.44)
    for s in (-1,1):
        for t in (-1,1):
            haste(p,(s*.311,-.479,t*.314),(s*.135,.355,t*.176),.034,.059,6)
    bloco(p,(0,-.239,0),(.543,.071,.531),.28)

def gaveteiro(p,oficina=False):
    for s in(-1,1):
        bloco(p,(s*.396,-.412,.007),(.09,.176,.73),.1)
    bloco(p,(0,.026,.036),(.944,.801,.866),.063)
    bloco(p,(0,.452,0),(1,.096,.996),.193)
    n=4 if oficina else 3
    for j in range(n):
        y=-.359+.773*(j+.5)/n
        for x in ((-.224,.224) if oficina else (0,)):
            bloco(p,(x,y,-.402),(.434 if oficina else .881,.691/n,.101),.164)
            if oficina:
                painel(p,[(x-.178,y+.011,-.456),(x+.178,y+.011,-.456),
                          (x+.165,y+.056,-.499),(x-.165,y+.056,-.499)],(0,-1,-1),.019)
            else:
                curva(p,[(x-.172,y,-.434),(x-.148,y,-.49),
                         (x+.148,y,-.49),(x+.172,y,-.434)],.018,5)

def expositor(p,aberto):
    for lado in (-1,1):
        bloco(p,(lado*.441,0,.015),(.081,.949,.899),.15)
        bloco(p,(0,lado*.446,0),(.999,.108,.981),.196)
    bloco(p,(0,0,.43),(.83,.806,.112),.083)
    bloco(p,(0,0,0),(.039,.814,.817))
    if aberto:
        # Dois nichos assimétricos para dossiês e estoque.
        for i in range(2):
            bloco(p,(-.208,.212-i*.325,.017),(.412,.052,.845))
        bloco(p,(.208,.064,0),(.411,.054,.852))
    else:
        bloco(p,(0,-.137,0),(.851,.033,.846))
        for s in (-1,1):
            bloco(p,(s*.211,-.265,-.407),(.393,.223,.104))
            bloco(p,(s*.211,-.263,-.457),(.161,.031,.071))
            # Estrutura leve: o nicho de exposição é vazado.
            bloco(p,(s*.381,.127,-.392),(.037,.53,.078))

def balcao(p):
    perfil(p,[(-.5,0,.046,.429,.381),(-.423,0,.046,.429,.381),(-.391,0,.01,.464,.428),
              (.323,0,.01,.464,.428),(.336,0,0,.478,.462),(.412,0,0,.5,.5),
              (.483,0,0,.5,.5),(.5,0,0,.492,.478)],12,.273)
    # Frentes caneladas com uma área lisa para o letreiro da recepção.
    for s in(-1,1):
        for j in range(4):
            x=s*(.16+j*.059)
            painel(p,[(x-.032,-.365,-.37),(x+.019,-.365,-.476),
                      (x+.019,.309,-.476),(x-.032,.309,-.37)],(.106,0,-.051),.022)

def gerar(c):
    def m(id,nomes,form='Cube',cond=''):return c.molde('CidadeMobiliario',id,nomes,form,cond)
    banco_enseada(m('Poltrona','Seat upholstered base'),False)
    encosto_curvo(m('Concha','Upholstered back'))
    p=m('Estribo','Chair frame')
    for s in(-1,1):
        curva(p,[(s*.362,.45,-.367),(s*.463,-.338,-.426),(s*.465,-.432,-.341),
                 (s*.465,-.432,.355),(s*.463,-.326,.421),(s*.362,.469,.318)],.053,5,'aro')
    banco_enseada(m('Sofa','Low sofa|Upholstered bench'),True)
    p=m('Duplo','Bench back|Sofa back')
    for s in(-1,1):
        estofado(p,s*.248,0,0,.491,.993,.81,.33)
    estofado(m('Travesseiro','Pillow'),0,0,0,1,1,1)
    p=m('Colchao','Medical mattress|Fabric cushion','Cube','tamanho.z > 1f')
    perfil(p,[(-.50,0,0,.47,.472),(-.37,0,0,.49,.495),(-.039,0,0,.491,.496),
              (.052,0,0,.5,.5),(.135,0,0,.488,.493),(.415,0,0,.481,.491),
              (.50,0,0,.456,.464)],12,.127)
    p=m('Almofada','Fabric cushion','Cube','tamanho.z <= 1f')
    for lado in (-1,1):
        estofado(p,lado*.251,0,-.013,.496,.991,.995)
    cama_enseada(m('Cama','Platform bed'))
    cabeceira(m('Cabeceira','Headboard'))
    p=m('MacaClinica','Bed base')
    perfil(p,[(-.5,0,0,.369,.425),(-.329,0,0,.441,.442),(.217,0,0,.494,.466),
              (.488,0,0,.472,.467)],8,.217)
    for s in(-1,1):
        bloco(p,(0,.143,.469*s),(.968,.714,.062),.417)
        for t in(-1,1):
            bloco(p,(s*.473,.088,t*.281),(.042,.792,.231),.284)
    p=m('Rodizio','Rodízios da cama hospitalar')
    for s in(-1,1):
        for t in(-1,1):
            haste(p,(.411*s,-.281,.419*t),(.379*s,.5,.366*t),.034,n=5)
            # A base mede .86 × .354 × 1.74 m: um círculo local ficava
            # quase cinco vezes mais comprido que alto após a escala.
            centro=(s*.411,-.32,t*.421)
            perfil_roda=[(-.051,.137),(-.039,.18),(.039,.18),(.051,.137)]
            anterior=None
            for x,r in perfil_roda:
                aro_local=[add(centro,(x,r*cos(pi*j/4),.185*r*sin(pi*j/4))) for j in range(8)]
                if anterior:
                    for j in range(8):
                        p.face([anterior[j-1],anterior[j],aro_local[j],aro_local[j-1]],
                               (0,cos(pi*(j-.5)/4),sin(pi*(j-.5)/4)),('roda',s,t))
                if abs(x)==.051:p.face(aro_local,(x,0,0))
                anterior=aro_local
        haste(p,(s*.374,.166,.394),(s*.374,.166,-.394),.033,n=5)
    p=m('SemEncosto','Cafe chair')
    for s in(-1,1):
        for t in(-1,1):
            haste(p,(s*.429,-.492,t*.419),(s*.267,.374,t*.258),.036,.059,5)
        haste(p,(s*.397,-.239,-.357),(s*.397,-.239,.357),.038,n=5)
    perfil(p,[(.234,0,0,.364,.376),(.293,0,0,.461,.462),(.405,0,0,.499,.499),
              (.492,0,0,.47,.472)],12,.664)
    p=m('MesaCafe','Cafe table')
    torno(p,ORIGEM,[(-.5,.323),(-.352,.387),(-.145,.481),(-.062,.49),(.024,.473),
                    (.13,.5),(.389,.49),(.5,.452)],14,1,'borda',caps=True)
    p=m('PeCentral','Cafe table pedestal')
    torno(p,ORIGEM,[(-.5,.484),(-.458,.5),(-.426,.299),(-.393,.235),(-.317,.148),
                    (.293,.149),(.373,.237),(.412,.343),(.446,.497),(.50,.495)],10,1,'suporte',caps=True)
    p=m('Xicara','Cup','Cylinder')
    torno(p,ORIGEM,[(-.974,.228),(-.841,.267),(-.717,.303),(.678,.428),(.891,.434),
          (.969,.388),(.874,.368),(-.621,.239),(-.718,.211)],10,1,'ceramica',caps=True)
    curva(p,[(.276,.586,0),(.428,.665,0),(.583,.417,0),(.589,-.113,0),(.484,-.44,0),(.303,-.412,0)],.053,5)
    mesinha(m('Mesinha','Low visitor table'))
    escrivaninha(m('Escrivaninha','Work surface|Service desk|Computer display table|Mesa do mosaico'))
    p=m('Folheto','Visitor brochures')
    for i in range(4):
        x=-.192+i*.118
        bloco(p,(x,-.32+i*.218,0),(.645,.207,.87),.053)
        bloco(p,(x-.286,-.22+i*.218,0),(.048,.071,.887),.052)
    p=m('Tapete','Reception rug|Tapete personalizável')
    perfil(p,[(-.5,0,0,.429,.487),(.325,0,0,.436,.5),(.5,0,0,.412,.483)],8,.086)
    for s in(-1,1):
        for i in range(-6,7):
            z=.071*i
            ponta=z+.009*(-1 if i%2 else 1)
            painel(p,[(s*.409,.018,z-.031),(s*.409,.018,z+.031),
                      (s*.50,.018,ponta+.018),(s*.50,.018,ponta-.018)],(0,1,0),.355)
    def mob(id,nome,form='Cube',cond=''):return c.molde('CidadeLoja',id,nome,form,cond)
    gaveteiro(mob('Criado','Bedside cabinet|Oak side cabinet'))
    gaveteiro(mob('Ferramentas','Tool drawers|Work bench|Bancada personalizável da garagem'),True)
    expositor(mob('Estante','Records and stock shelving'),True)
    p=mob('ArmarioAereo','Upper cabinet')
    expositor(p,True)
    # Mesma prateleira a 1,185 m; o apoio integrado ocupa o vão de 27,5 cm
    # até a bancada. Avança apenas atrás das bandejas, sem outro renderer.
    bloco(p,(0,-.684,-.054),(.862,.412,.116),.12)
    for s in(-1,1):
        bloco(p,(s*.435,-.679,-.053),(.055,.422,.166),.123)
    expositor(mob('Vitrine','Exhibition cabinet|Display cabinet'),False)
    p=mob('Gaveta','Storage trays|Spare parts bins')
    bloco(p,(0,-.443,0),(.93,.114,.945))
    for lado in (-1,1):
        bloco(p,(lado*.459,0,0),(.081,.996,.993),.292)
        bloco(p,(0,-.016,.456*lado),(.862,.841,.083),.283)
    p=mob('Prateleira','Display shelf')
    bloco(p,(0,0,.413),(.928,.983,.173))
    for s in(-1,1):
        bloco(p,(s*.463,0,0),(.074,.998,.993),.254)
        bloco(p,(0,s*.441,0),(.882,.083,.934),.144)
        bloco(p,(s*.155,0,.183),(.038,.87,.373))
    tampo(mob('Tampo','Counter stone top|Countertop|Shelf rail|Workbench steel top'))
    engradado(mob('Estoque','Morning stock'),True)
    balcao(mob('Balcao','Service counter|Visitor counter|Loot exchange counter'))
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
    torno(p,ORIGEM,[(-.5,.335),(-.432,.329),(-.384,.162),(-.336,.183),(-.224,.227),
                    (-.126,.204),(-.072,.121),(.05,.053)],10,1,'ceramica',caps=True)
    torno(p,ORIGEM,[(-.022,.488),(.046,.5),(.441,.304),(.50,.302),
                    (.50,.271),(.038,.455),(-.022,.488)],14,1,'cúpula')
    haste(p,(0,.031,0),(0,.145,0),.076,.129,7)
    haste(p,(-.422,.135,0),(.422,.135,0),.018,n=5)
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
