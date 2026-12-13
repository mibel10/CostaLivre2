"""Acessórios da oficina, estofamento, iluminação e objetos viários."""
from talha import *
from interiores import almofada
from feirao import espelho

def faixa(p):
    casco(p,[(-.5,0,-.051,.436,.417),(-.412,0,.03,.5,.468),(.268,0,.037,.458,.369),(.496,0,-.18,.362,.105)],6,.345)

def gerar(c):
    m=lambda k,n,f='Cube':c.molde('CidadeAcessorios',k,n,f)
    p=m('ColunaDaAsa','Wing support')
    perfil(p,[(-.49,0,.018,.494,.46),(-.355,0,.018,.465,.478),(-.311,0,.027,.247,.24),(.409,0,-.266,.259,.216),(.478,0,-.199,.378,.292)],6,.317)
    p=m('Aerofolio','Wing blade')
    casco(p,[(-.5,0,.236,.478,.084),(-.224,0,.038,.481,.22),(.315,0,-.107,.442,.176),(.457,0,-.112,.421,.034)],8,.158)
    for s in (-1,1):
        casco(p,[(-.5,s*.489,.075,.01,.393),(-.223,s*.488,0,.016,.48),(.429,s*.441,-.246,.014,.187)],6,.41)
    p=m('EntradaDeAr','Hood intake')
    casco(p,[(-.5,0,-.257,.482,.104),(-.049,0,-.078,.419,.284),(.352,0,0,.387,.414),(.49,0,-.042,.329,.367)],8,.279)
    for j in(-1,1):bloco(p,(0,.11*j-.047,.483),(.532,.079,.072))
    p=m('Ponteira','Exhaust tip','Cylinder')
    torno(p,ORIGEM,[(-.5,.427),(-.345,.464),(.261,.478),(.404,.438),(.464,.45),(.49,.484),
            (.464,.496),(.36,.482),(.224,.5),(-.404,.495),(-.5,.427)],12,1)
    faixa(m('FaixaDaOficina','Body stripe'))
    faixa(m('BrasaoNaPorta','Faixa da equipe da orla'))
    faixa(m('Soleira','Acabamento da soleira'))
    p=m('Cordao','Cordão do retrovisor')
    haste(p,(0,-.47,.026),(0,.468,0),.37,.442,5)
    p=m('SolDoEspelho','Pingente','Sphere')
    aro(p,(0,.363,0),.075,.108,.027,9,2)
    torno(p,(0,-.065,0),[(-.15,.174),(-.025,.263),(.13,.174)],10,2,caps=True)
    for j in range(8):
        def fio(t,r):return r*cos(t+j*pi/4),r*sin(t+j*pi/4)-.065,0
        painel(p,[fio(-.192,.235),fio(.103,.468),fio(.248,.238)],(0,0,1),.084)
    p=m('AssentoConcha','Cabin seat|Almofada do banco')
    perfil(p,[(-.468,0,0,.432,.412),(-.097,0,0,.486,.481),(.145,0,0,.47,.48),(.249,0,-.017,.356,.419)],8,.42,'couro')
    for s in(-1,1):
        casco(p,[(-.44,s*.375,.203,.078,.176),(-.232,s*.389,.212,.103,.211),(.339,s*.399,.101,.079,.163),(.451,s*.392,.065,.058,.119)],6,.619)
    p=m('EncostoConcha','Seat back|Encosto do banco')
    perfil(p,[(-.5,0,0,.389,.342),(-.283,0,-.13,.405,.288),(.171,0,-.175,.456,.211),(.39,0,-.132,.34,.197),(.481,0,-.167,.267,.184)],8,.459,'malha')
    for s in (-1,1):
        perfil(p,[(-.401,s*.365,.041,.081,.328),(-.211,s*.394,.168,.098,.335),(.195,s*.391,.049,.081,.229),(.346,s*.31,-.084,.058,.211)],6,.536)
    p=m('TravesseiroDoBanco','Apoio de cabeça')
    pod(p,(0,.092,0),(.997,.737,.979),8,.618,'apoio')
    for x in(-.176,.176):haste(p,(x,-.481,0),(x,-.164,0),.045,n=6)
    p=m('ForroDaPorta','Revestimento interno da porta')
    faixa(p)
    for s in (-1,1):bloco(p,(.413*s,-.148,-.087),(.17,.168,.541))
    p=m('PainelCurvo','Painel do sedã')
    casco(p,[(-.492,0,-.117,.414,.159),(-.259,0,-.04,.484,.35),(.23,0,0,.496,.42),(.5,0,.065,.476,.406)],8,.255)
    for s in (-1,1):
        for j in(-1,0,1):friso(p,(.391*s,j*.125,-.414),(.115,.066,.103))
    p=m('ConsoleCurvo','Console central')
    casco(p,[(-.5,0,.069,.406,.382),(-.154,0,-.056,.472,.371),(.216,0,-.163,.408,.261),(.5,0,.115,.389,.358)],8,.338)
    for z in (-.305,-.078):
        torno(p,(0,0,z),[(0,.215),(.354,.208)],10,caps=True)
        aro(p,(0,.385,z),.036,.228,.059,10,1)
    for x in (-.271,.271):friso(p,(x,.064,.231),(.152,.273,.192))
    p=m('Ponteiros','Mostrador analógico')
    friso(p,(0,0,.179),(.983,.953,.617),.485)
    for x in(-.229,.229):
        aro(p,(x,0,-.158),.122,.2,.031,12,2)
        haste(p,(x,-.066,-.177),(x*.62,.094,-.245),.019,n=5)
    p=m('CuboDoVolante','Raio do volante')
    haste(p,(0,.5,0),(0,-.5,0),.279,n=5)
    torno(p,ORIGEM,[(-.38,.367),(.367,.471)],6,2,caps=True)
    p=m('PlacaDaOrla','Placa de identificação da orla')
    espelho(p)
    p=m('SoleirasDeLuz','Underglow neon')
    for s in(-1,1):
        haste(p,(s*.461,0,-.43),(s*.461,0,.43),.041,n=6)
        haste(p,(-.423,0,s*.442),(.423,0,s*.442),.044,n=6)
    p=m('Cilindro','Nitro canister','Cylinder')
    torno(p,ORIGEM,[(-.485,.359),(-.439,.466),(-.329,.477),(.242,.466),(.346,.367),(.397,.187),(.47,.174)],10,1,'laca',caps=True)
    for h in(-.298,.199):aro(p,(0,h,0),.024,.494,.026,10,1)
    p=m('Bandana','Gang bandana')
    perfil(p,[(-.358,0,-.023,.438,.401),(-.189,0,0,.464,.438),(.328,0,-.012,.452,.417)],12,.874,'lenco')
    for s in(-1,1):haste(p,(0,-.078,-.366),(.267*s,-.458,-.473),.109,.052,5)
    t=lambda k,n:c.molde('CidadeTransito',k,n)
    p=t('Obras','Temporary roadwork')
    for s in (-1,1):
        for z in(-.397,.397):
            haste(p,(.339*s,-.476,z),(.35*s,.361,0),.041,n=5)
        bloco(p,(s*.348,-.439,0),(.178,.077,.914))
    bloco(p,(0,.264,0),(.994,.369,.228))
    for x in(-.399,-.212,-.033,.151,.325):
        for z in(-.128,.128):haste(p,(x,.111,z),(x+.085,.408,z),.027,n=4)
    p=t('Carrinho','Delivery trolley')
    for x in (-.336,.336):
        for z in(-.281,.284):torno(p,(x,-.403,z),[(-.052,.082),(.052,.082)],7,0,caps=True)
    bloco(p,(0,-.26,0),(.981,.126,.941))
    for z in (-.331,.331):haste(p,(-.423,-.292,z),(-.445,.441,z),.023,n=6)
    haste(p,(-.445,.441,-.331),(-.445,.441,.331),.022,n=6)
    for x in(-.162,.237):
        friso(p,(x,-.027,.041),(.372,.34,.572))
        friso(p,(x,.149,.033),(.097,.059,.587))
    p=t('Alerta','Reflective incident marker')
    # A carcaça herda o pulso do material de ocorrência pelo mesmo Renderer.
    perfil(p,[(-.48,0,0,.492,.434),(-.358,0,0,.493,.486),(-.282,0,0,.442,.429)],8,.32)
    for x in(-.246,.246):
        perfil(p,[(-.294,x,0,.205,.371),(.263,x,0,.184,.322),(.447,x,0,.136,.273)],8,.41)
    p=t('PosteDoSinal','Signal pole')
    torno(p,ORIGEM,[(-.5,.496),(-.441,.479),(-.423,.294),(.35,.261),(.441,.383),(.5,.363)],7,caps=True)
    p=t('Semaforo','Signal housing')
    friso(p,ORIGEM,(.913,.966,.626),.257)
    for j in(-1,0,1):
        for z in (-1,1):
            perfil(p,[(j*.292+.084,0,z*.304,.441,.179),(j*.292+.116,0,z*.304,.403,.162)],8,.35)
    p=t('Pedestres','Sinal de pedestres')
    friso(p,ORIGEM,(.931,.935,.845),.286)
    for z in(-.392,.392):
        for x in (-.271,0,.271):bloco(p,(x,-.12,z),(.102,.41,.084))
    p=t('FocoDoSinal','Traffic signal lens')
    torno(p,ORIGEM,[(-.49,.338),(-.437,.48),(.439,.48),(.49,.338)],10,2,caps=True)

