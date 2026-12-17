"""Carrocerias estilizadas da oficina da Orla e da marina."""
from album import *
def moto(cruzador,leve,nome=None):
    nome = nome or ('Cruiser' if cruzador else 'StreetBike')
    m=Modelo(nome)
    eixo=.91 if cruzador else .86 if nome=='Flecha' else .83
    corpo=m.tinta('Tank and fairing',None,PINTURA)
    quadro=m.tinta('Quadro tubular',E,METAL)
    motor=m.tinta('Engine','646971',METAL)
    banco=m.tinta('Saddle','4d3326' if cruzador else '252a33',COURO)
    liga=m.tinta('Acabamento escovado',A,METAL)
    filete=m.tinta('Faixa da Orla','efd493' if cruzador else 'ff7a45' if nome=='Flecha' else 'e6f2e7',PINTURA)
    lanterna=m.tinta('Tail lamp','de3129',NORMAL,0,(0,.8,-.98))
    luz=m.tinta('Headlamp','dff2ff',NORMAL,0,(0,.92,.886))
    guia=m.tinta('Handlebar',A,METAL,3,(0,1.1,.51))
    luvas=m.tinta('Manoplas',P,BORRACHA,3,(0,1.1,.51))
    para1=m.tinta('Deformable front trim',None,PINTURA,0,(0,.54,1.02))
    para2=m.tinta('Deformable rear trim',None,PINTURA,0,(0,.55,-1.02))
    n=12 if leve else 28
    for i,z in enumerate((-eixo,eixo)):
        centro=(0,.34,z)
        pneu=m.tinta('Tire',P,BORRACHA,i+1,centro)
        roda=m.tinta('Alloy rim','cbd2d0' if cruzador else 'caa357',METAL,i+1,centro)
        disco=m.tinta('Brake rotor','667078',METAL,i+1,centro)
        raio=.204 if cruzador and i==0 else .236
        l=.098 if i==0 else .073
        # Perfil arredondado e negativo do vão verdadeiro entre aro e cubo.
        perfil=[(-l,raio),(-l,.288),(-.63*l,.328),(0,.339),(.63*l,.328),(l,.288),(l,raio)]
        if leve:perfil=[(-l,raio),(-l,.315),(0,.339),(l,.315),(l,raio)]
        torno(pneu,centro,perfil,n,0,'borracha')
        aro(roda,centro,l*.87,raio+.006,.021,n,0,tag='flange')
        torno(disco,centro,[(-.115,.035),(.115,.035)],10,0,'centro',caps=True)
        if not leve:
            for s in (-1,1):
                aro(disco,(s*l*.9,.34,z),.004,.139,.03,18,0,tag='disco')
        raios=(6 if leve else 8) if cruzador else 5
        for j in range(raios):
            ang=DOIS_PI*j/raios
            def ponto(a,r,x):return (x,.34+r*cos(a),z+r*sin(a))
            if cruzador:
                haste(roda,ponto(ang,.02,.029),ponto(ang+.31,raio,-.016),.009,.006,4)
                if not leve:haste(roda,ponto(ang,.02,-.029),ponto(ang-.31,raio,.016),.009,.006,4)
            else:
                poly=[ponto(ang+a,r,.027) for a,r in [(-.41,.026),(-.05,.193),(.24,.232),(.37,.227),(.11,.181),(.25,.032)]]
                # Braços recortados em duas faces para não cruzar o recorte.
                if leve:
                    for s in (-1,1):
                        roda.face([(s*x,y,w)for x,y,w in (poly[j]for j in (0,1,3,5))],(s,0,0))
                else:
                    painel(roda,[poly[j] for j in (0,1,4,5)],(1,0,0),.054)
                    painel(roda,[poly[j] for j in (1,2,3,4)],(1,0,0),.054)
                    # Rebaixo turbina no mesmo pivô da roda.
                    for s in (-1,1):
                        disco.face([ponto(ang+a,r,.029*s) for a,r in
                                   ((-.11,.057),(.007,.174),(.074,.158),(.061,.069))],(s,0,0))
        # Para-lamas largos de contorno variável, não discos maciços.
        inicio,fim=((-1.3,.72) if i else (-.62,1.18)) if cruzador else ((-.9,.66) if i else (-.4,.69))
        aro(para1 if i else para2,centro,l+.023,.387,.024,5 if leve else 12,0,(inicio,fim),'lâmina')
    # O bloco segue o perfil da quilha; as duas aletas do radiador são assimétricas.
    casco(motor,[(-.36,0,.476,.143,.118),(-.179,0,.457,.19,.174),(.117,0,.447,.179,.148),(.313,0,.513,.15,.113)],8,.44,'liga')
    for s in (-1,1):
        x=.174*s
        torno(motor,(x,.44,-.095),[(-.036,.124),(.036,.124)],8 if leve else 14,0,'cárter',caps=True)
        if not leve:
            aro(liga,(s*.214,.44,-.095),.006,.097,.008,14,0)
            torno(quadro,(s*.215,.44,-.095),[(-.007,.04),(.007,.04)],10,0,caps=True)
        curva(quadro,[(s*.105,.34,-eixo),(s*.143,.379,-.32),(s*.185,.369,-.173)],.039,5,'balança')
        curva(quadro,[(s*.129,.359,-.251),(s*.176,.734,-.346),(s*.17,.831,.157),(s*.133,.965,.505)],.032,5,'nervura')
        curva(motor,[(s*.122,.352,-eixo),(s*.107,.697,-.541)],.021,5)
        if cruzador:
            curva(liga,[(s*.136,.354,-.19),(s*.139,.271,-.092),(s*.145,.262,.266),(s*.13,.314,.326),(s*.111,.828,.513)],.029,6,'berço')
            for j in range(2 if leve else 4):
                h=.554+.036*j
                bloco(motor,(s*.088,h,.035),(.176,.02,.231))
        inicio=(s*.117,.34,eixo);fim=(s*.117,1.087,.51)
        haste(liga,inicio,fim,.032,.022,7,'garfo')
        haste(quadro,inicio,lerp(inicio,fim,.36),.047,.039,7,'capa')
        haste(quadro,(x,.378,-.247),(s*.302,.378,-.247),.021,.025,6)
        if not leve:
            haste(liga,(x,.68,-.50),(s*.13,.788,-.009),.023,None,6)
            if cruzador:
                for j in range(4):
                    c=lerp((s*.122,.352,-eixo),(s*.107,.697,-.541),.19+j*.151)
                    haste(liga,c,add(c,(0,.012,.012)),.034,None,6)
        curva(guia,[(0,1.1,.51),(s*.155,1.112,.496),(s*.235,1.177 if cruzador else 1.096,.44),(s*.363,1.163 if cruzador else 1.084,.37)],.022,5)
        haste(luvas,(s*.252,1.175 if cruzador else 1.096,.43),(s*.37,1.166 if cruzador else 1.083,.368),.031,.032,7)
        suportes=m.tinta('Mirror',E,METAL,3,(s*.326,1.283 if cruzador else 1.227,.538))
        curva(suportes,[(s*.218,1.13 if cruzador else 1.095,.442),(s*.258,1.257 if cruzador else 1.21,.536),(s*.30,1.288 if cruzador else 1.23,.533)],.009,4)
        pod(suportes,(s*.326,1.283 if cruzador else 1.227,.538),(.131,.078,.047),6 if leve else 8,.87,'espelho')
    # Os apoios e a abertura do assento são fixos em relação aos pés e ao guidão.
    if cruzador:
        # Rodoviária: gota alta com ombros recuados e alforjes baixos.
        casco(corpo,[(-.17,0,.738,.09,.043),(-.103,0,.785,.14,.093),
               (.073,0,.846,.212,.164),(.265,0,.863,.235,.185),(.402,0,.858,.211,.16),
               (.563,0,.801,.103,.066)],8 if leve else 16,.82,'gota')
        if not leve:
            torno(liga,(0,1.047,.274),[(-.011,.05),(.008,.041)],12,1,caps=True)
        casco(banco,[(-.95,0,.80,.11,.041),(-.782,0,.826,.181,.067),(-.601,0,.809,.185,.067),(-.436,0,.777,.183,.065),(-.253,0,.773,.161,.065),(-.08,0,.8,.094,.046)],8,.60,'couro')
        for s in (-1,1):
            curva(filete,[(s*x,y,z) for z,x,y in ((-.069,.158,.808),(.076,.216,.864),
                          (.26,.239,.868),(.396,.21,.922),(.454,.181,.928))],.013,4)
            casco(banco,[(-1.082,s*.207,.646,.061,.09),(-1.027,s*.21,.636,.086,.127),
                  (-.678,s*.209,.628,.083,.128),(-.592,s*.204,.66,.056,.084)],6 if leve else 10,.37,'alforje')
            painel(corpo,[(s*x,y,z) for x,y,z in ((.299,.664,-1.041),(.298,.659,-.673),
                    (.284,.734,-.65),(.281,.748,-1.026))],(s,.23,0),.056)
            if not leve:
                for z in (-.963,-.74):
                    curva(filete,[(s*.213,.767,z),(s*.281,.756,z),(s*.304,.703,z),
                                  (s*.303,.607,z)],.014,4)
                curva(quadro,[(s*.143,.666,-.557),(s*.19,.531,-.69),
                              (s*.191,.527,-1.02),(s*.107,.681,-1.086)],.015,5)
                for j in range(5):
                    z=-.369+j*.129
                    curva(liga,[(s*.13,.252,z),(s*.188,.247,z),(s*.202,.228,z-.04)],.009,4)
        torno(quadro,(0,.913,.79),[(-.122,.079),(-.039,.143),(.067,.149),(.099,.138)],n,2,'concha',caps=True)
        aro(liga,(0,.913,.889),.021,.145,.021,n,2,tag='aro')
        torno(luz,(0,.913,.888),[(0,.128),(.013,.119),(.032,.077)],n,2,'lente',caps=True)
        casco(lanterna,[(-1.106,0,.76,.083,.023),(-1.068,0,.755,.109,.041),
                        (-.982,0,.765,.094,.036)],8,.47)
        if not leve:
            for j in range(4):
                z=-.784+j*.128
                curva(banco,[(-.139,.828,z),(-.091,.879-.014*j,z),(.093,.879-.014*j,z),
                             (.143,.828,z)],.009,5)
            curva(liga,[(-.152,.762,-.834),(-.143,.826,-1.009),(0,.862,-1.051),
                        (.143,.826,-1.009),(.152,.762,-.834)],.018,6)
            for s in (-1,1):
                haste(quadro,(s*.081,.945,.773),(s*.108,1.025,.539),.021,None,5)
                torno(filete,(s*.152,.862,.789),[(-.04,.024),(.027,.036)],8,2,caps=True)

        for j in range(2):
            y=.279+.103*j
            curva(liga,[(.128,.45,.196-.114*j),(.201,.374,.107-.115*j),(.234,y,-.112),(.234,y,-.931+j*.081)],.043,6)
            torno(motor,(.234,y,-.763+j*.081),[(-.196,.062),(.134,.062),(.214,.049)],8,2,'escape',caps=True)
            torno(quadro,(.234,y,-.964+j*.081),[(0,.041),(.015,.041)],8,2,caps=True)
    else:
        # Urbana: cauda curta ascendente, carenagem vazada e dutos em lâmina.
        casco(corpo,[(-1.07,0,.959,.071,.024),(-.865,0,.924,.17,.054),
               (-.572,0,.809,.19,.073),(-.225,0,.697,.161,.065),(.204,0,.649,.234,.133),
               (.461,0,.704,.224,.169),(.606,0,.747,.113,.065)],8,.45,'seta')
        casco(corpo,[(-.13,0,.768,.165,.041),(.061,0,.806,.219,.127),(.23,0,.842,.263,.163),(.409,0,.864,.226,.134),(.538,0,.842,.115,.078)],10,.63,'depósito')
        casco(banco,[(-.934,0,.953,.095,.028),(-.767,0,.946,.168,.042),(-.585,0,.864,.163,.056),(-.394,0,.819,.179,.054),(-.159,0,.805,.154,.054),(.01,0,.828,.119,.042)],8,.55,'assento')
        casco(corpo,[(.452,0,.91,.213,.057),(.62,0,.95,.283,.123),(.829,0,.963,.24,.11),
               (.96,0,.908,.175,.067),(1.075,0,.852,.049,.026)],8,.39,'frente')
        tela=m.tinta('Windshield','355971',VIDRO)
        casco(tela,[(.42,0,1.167,.132,.014),(.535,0,1.134,.177,.034),(.734,0,1.021,.184,.051),(.872,0,.98,.141,.022)],8,.74,'bolha')
        for s in (-1,1):
            def flanco(p,forma,h=.025):
                painel(p,[(s*x,y,z)for x,y,z in forma],(s,0,0),h)
            flanco(quadro,[(.233,.382,-.105),(.273,.735,.278),(.226,.674,.506),(.218,.314,.308)])
            flanco(corpo,[(.198,.271,-.248),(.236,.429,-.041),(.286,.519,.236),(.25,.321,.371),
                          (.212,.279,.27)],.042)
            flanco(corpo,[(.245,.546,-.054),(.28,.761,.098),(.298,.92,.586),(.253,.656,.501),
                          (.277,.619,.319)],.044)
            flanco(filete,[(.244,.428,-.052),(.286,.496,.192),(.27,.449,.161)],.012)
            flanco(quadro,[(.306,.827,.317),(.291,.763,.123),(.277,.684,.079)],.014)
            if not leve:
                for j in range(3):
                    z=.112+.083*j
                    flanco(liga,[(.269,.478,z),(.293,.574,z+.042),(.288,.58,z+.07),
                                 (.271,.483,z+.026)],.026)
                curva(liga,[(s*.138,.307,-.192),(s*.152,.263,-.135),(s*.154,.255,.231),
                            (s*.142,.303,.344)],.023,6)
                flanco(quadro,[(.233,.896,.881),(.285,.963,.66),(.255,.862,.644)])
                flanco(filete,[(.272,.893,.704),(.294,.956,.647),(.269,.901,.803)],.021)
            curva(filete,[(s*.144,.91,-.93),(s*.203,.801,-.542),(s*.174,.735,-.33)],.012,4)
            curva(luz,[(s*.034,.854,1.073),(s*.164,.903,.986),(s*.231,.973,.879)],.022,5)
            curva(lanterna,[(0,.919,-1.057),(s*.089,.94,-1.061),(s*.128,.957,-1.001)],.021,5)
        curva(motor,[(.172,.31,.128),(.185,.279,-.069),(.197,.352,-.337),(.208,.486,-.63)],.039,6)
        haste(quadro,(.196,.41,-.484),(.234,.598,-.927),.069,.081,8)
        haste(liga,(.23,.575,-.883),(.235,.61,-.942),.083,.077,8)
        haste(quadro,(.235,.607,-.93),(.24,.617,-.957),.049,None,7)
    return m
def lancha(leve):
    m=Modelo('Travessia')
    fundo=m.tinta('Casco da lancha',None,PINTURA);tampa=m.tinta('Borda esmaltada',I,PINTURA)
    teca=m.tinta('Convés','be8151',NORMAL);cabos=m.tinta('Amarra',D,BORRACHA)
    motor=m.tinta('Popa',E,METAL);liga=m.tinta('Balaustrada',A,METAL)
    vidro=m.tinta('Para-brisa','2a6274',VIDRO)
    salva=m.tinta('Boias da marinha','ef5525',BORRACHA);fita=m.tinta('Faixa da marina','204360',PINTURA)
    banco=m.tinta('Banco','f8d8aa',COURO)
    # Linha d'água própria de Santa Luz. Dois chanfros na quilha e borda alta na proa.
    est=[(-2.14,.94,-.157,.47),(-1.77,1.014,-.251,.491),(-.86,1.033,-.26,.507),(.41,1.026,-.26,.53),
         (1.16,.913,-.213,.56),(1.78,.666,-.123,.61),(2.14,.378,.068,.659),(2.39,.074,.179,.679)]
    def banda(i,s):
        z,x,b,h=est[i]
        return [(0,b,z),(s*x*.45,b+.115,z),(s*x*.74,b+.167,z),(s*x*.96,h-.186,z),(s*x*.986,h-.125,z),
                (s*x,h-.086,z),(s*x,h+.036,z),(s*(x-.079 if x>.08 else 0),h+.036,z),(s*(x-.113 if x>.115 else 0),.516,z),(0,.516,z)]
    for s in (-1,1):
        for i in range(len(est)-1):
            a=banda(i,s);b=banda(i+1,s)
            for j,mat in enumerate([motor,fundo,fundo,fita,tampa,fundo,tampa,tampa,teca]):
                hint=(s*.51,-1,0) if j<2 else (0,1,0) if j in (6,8) else (-s,0,0) if j==7 else (s,0,0)
                mat.face([a[j],a[j+1],b[j+1],b[j]],hint,'bordo'+str(j))
        for t in (0,len(est)-1):
            q=banda(t,s)
            fundo.face(q[:7]+[(0,q[6][1],q[6][2])],(0,0,-1 if t==0 else 1))
        curva(cabos,[(s*(x+.009),y-.021,z) for z,x,b,y in est],.025,5,'perfil')
        curva(liga,[(s*x,y+.281,z) for z,x,b,y in est[3:]],.024,6,'balaustrada')
        for z,x,b,y in est[3::2]:
            haste(liga,(s*(x-.05),y+.012,z),(s*x,y+.286,z),.024,None,6)
        # Cintas de atracação e rodapé do banco com o espaço para o passageiro livre.
        for z in (-1.584,-.179,1.057):
            if not leve:
                haste(liga,(s*.862,.545,z),(s*.862,.605,z),.031,None,5)
                haste(liga,(s*.862,.605,z-.072),(s*.862,.605,z+.072),.025,None,5)
        if not leve:
            for j in range(6):
                x=.123*j+.069
                haste(teca,(s*x,.516,-1.934),(s*x,.516,1.01),.014,None,4)
        pod(cabos,(s*1.03,.265,-1.58),(.203,.42,.198),8,.87,'defensa')
        curva(tampa,[(s*.93,.55,-1.582),(s*1.035,.476,-1.581),(s*1.031,.353,-1.581)],.021,5)
        painel(vidro,[(s*.365,1.03,.952),(s*.335,1.035,1.214),(s*.339,1.384,1.041),(s*.359,1.353,.91)],(s,0,0),.018)
        haste(liga,(s*.368,1.036,1.207),(s*.347,1.392,1.04),.023,None,6)
        haste(liga,(s*.355,1.384,1.042),(0,1.384,1.069),.021,None,6)
    casco(tampa,[(.832,0,.818,.311,.292),(1.022,0,.836,.392,.312),(1.291,0,.785,.32,.26)],8,.37,'console')
    painel(vidro,[(-.344,1.006,1.225),(.344,1.006,1.225),(.339,1.378,1.059),(-.339,1.378,1.059)],(0,.42,1),.023)
    casco(tampa,[(-.399,0,.641,.465,.125),(-.172,0,.641,.512,.125),(.025,0,.653,.509,.136)],8,.34,'banco')
    pod(banco,(0,.822,-.172),(1.132,.169,.509),10,.44,'estofado')
    pod(banco,(0,.894,-.405),(1.129,.279,.12),8,.44,'encosto')
    aro(motor,(0,.998,.793),.014,.146,.025,14,2)
    for j in range(3):
        t=j*DOIS_PI/3
        haste(liga,(0,.998,.793),(.131*sin(t),.998+.131*cos(t),.793),.015,None,5)
    casco(motor,[(-2.4,0,.507,.193,.228),(-2.32,0,.536,.214,.238),(-2.124,0,.506,.186,.206)],8,.45,'popa')
    haste(motor,(0,.427,-2.276),(0,-.271,-2.365),.102,.073,7)
    for s in (-1,1):
        z=-1.881
        aro(salva,(s*.619,.558,z),.043,.229,.073,12 if leve else 22,1)
        for j in range(4):
            t=j*pi/2
            aro(tampa,(s*.619,.558,z),.046,.231,.077,1 if leve else 2,1,(t-.127,t+.127))
    return m

def helico(leve):
    m=Modelo('Gaivota')
    corpo=m.tinta('Fuselage',None,PINTURA); escuro=m.tinta('Patins',E,METAL)
    gelo=m.tinta('Faixa de Santa Luz',I,PINTURA);vidro=m.tinta('Cabine','234768',VIDRO)
    luz=m.tinta('Sinalização','ed7837');liga=m.tinta('Suportes',A,METAL)
    rotor=m.tinta('Main rotor','303842',METAL,4,(0,.95,0))
    # Silhueta alta atrás do cockpit; carenagem converge para a cauda estreita.
    casco(corpo,[(-2.38,0,.215,.173,.188),(-1.91,0,.118,.496,.422),(-1.451,0,.029,.711,.623),
        (-.83,0,-.031,.854,.719),(.184,0,-.072,.892,.671),(.879,0,-.138,.883,.588),
        (1.538,0,-.218,.732,.435),(2.021,0,-.275,.559,.292),(2.354,0,-.284,.184,.125)],10 if leve else 16,.84,'escama')
    casco(vidro,[(.389,0,.138,.888,.467),(.851,0,.112,.886,.503),(1.363,0,.031,.79,.478),
        (1.935,0,-.108,.601,.331),(2.17,0,-.189,.402,.217)],10 if leve else 16,.87,'panorama')
    casco(corpo,[(-5.217,0,.441,.102,.105),(-3.99,0,.361,.129,.13),(-2.082,0,.234,.179,.169),(-1.478,0,.142,.264,.235)],8,.81,'cauda')
    painel(corpo,[(.045,.385,-5.172),(.045,1.332,-5.146),(.045,1.312,-4.917),(.045,.316,-4.611)],(1,0,0),.09)
    painel(gelo,[(.051,.891,-5.141),(.051,1.146,-5.138),(.051,1.139,-4.858),(.051,.885,-4.776)],(1,0,0),.102)
    bloco(gelo,(0,.41,-4.428),(1.464,.091,.342))
    curva(corpo,[(0,.592,.406),(0,.598,.887),(0,.5,1.37),(0,.216,1.95),(0,.012,2.162),(0,-.277,2.23)],.04,6,'viga')
    for s in (-1,1):
        curva(gelo,[(s*x,h,z) for x,h,z in [(.224,.129,-2.244),(.661,-.13,-1.599),(.877,-.307,-.916),(.902,-.241,.214),(.891,-.183,.793),(.749,-.177,1.551),(.46,-.271,2.229),(.137,-.266,2.378)]],.054,6,'faixa')
        for i in range(2):
            a=-1.041+i*.708
            painel(vidro,[(s*x,h,z) for x,h,z in [(.88,-.12,a),(.894,-.105,a+.59),(.85,.303,a+.593),(.791,.395,a+.486),(.748,.375,a+.051)]],(s,.15,0),.026)
        curva(gelo,[(s*.915,-.254,.368),(s*.891,.197,.371),(s*.683,.546,.375),(s*.341,.607,.389),(0,.59,.389)],.047,6)
        curva(escuro,[(s*1.008,-1.026,-1.653),(s*1.008,-1.066,-1.504),(s*1.008,-1.066,1.493),(s*1.008,-1.029,1.662),(s*1.008,-.923,1.788)],.05,6,'patim')
        for z in (-.989,.889):haste(liga,(s*.446,-.433,z),(s*1.008,-1.057,z),.061,.047,6)
        pod(corpo,(s*.307,.578,-.577),(.591,.423,1.671),8,.71,'turbina')
        torno(escuro,(s*.307,.618,-1.372),[(-.098,.124),(.22,.174)],8,2,caps=True)
        # Casulos costeiros, soleira e derivação laranja atrás da janela.
        # Mesmo patim, pivô e diâmetro de rotor do serviço anterior.
        casco(luz,[(-1.495,s*1.008,-.984,.051,.042),(-1.362,s*1.008,-.951,.104,.087),
                    (1.26,s*1.008,-.945,.105,.09),(1.485,s*1.008,-.979,.054,.049)],
                    6 if leve else 10,.69,'flutuador')
        painel(luz,[(s*x,y,z)for x,y,z in ((.684,-.121,-1.609),(.883,-.229,-1.073),
               (.837,.347,-1.058),(.69,.366,-1.542))],(s,.10,-.34),.06)
        if not leve:
            for z in (-1.053,.888):
                aro(escuro,(s*1.008,-.951,z),.039,.114,.017,10,2)
            curva(liga,[(s*.55,-.512,-.924),(s*.938,-.716,-.889),
                        (s*.944,-.716,.273),(s*.61,-.499,.31)],.021,5)
            haste(liga,(s*.896,-.19,-.38),(s*.896,-.19,-.231),.013,None,5)
        pod(luz,(s*.726,.425,-4.461),(.105,.087,.108),6,.82)
        if not leve:
            for j in range(5):haste(escuro,(s*.558,.672,-1.0+.094*j),(s*.513,.77,-.984+.094*j),.019,None,5)
    casco(gelo,[(-3.955,0,.36,.134,.136),(-3.261,0,.314,.151,.153)],8,.81,'identificação')
    pod(escuro,(0,-.74,1.241),(.458,.352,.43),8,.94)
    torno(liga,(0,-.887,1.257),[(-.041,.133),(.039,.147)],10,1,caps=True)
    torno(gelo,(0,-.937,1.257),[(-.012,.114),(.006,.126)],8 if leve else 14,1,caps=True)
    torno(escuro,(0,.771,0),[(-.22,.136),(.167,.081)],10,1,caps=True)
    torno(rotor,(0,.953,0),[(-.068,.253),(.071,.149)],10,1,caps=True)
    for j in range(4):
        a=j*pi/2
        def blade(r,w):return r*cos(a)-w*sin(a),.952+r*.012,r*sin(a)+w*cos(a)
        painel(rotor,[blade(.152,-.071),blade(3.34,-.137),blade(3.724,-.094),blade(3.723,.095),blade(.158,.142)],(0,1,0),.028)
    aro(escuro,(.119,.723,-5.02),.036,.489,.043,12 if leve else 18,0)
    for j in range(4):
        a=j*pi/2+.575
        haste(escuro,(.124,.723,-5.02),(.124,.723+.462*cos(a),-5.02+.462*sin(a)),.052,.039,5)
    pod(luz,(0,1.353,-5.028),(.118,.091,.219),6,.67)
    return m
def roda_municipal(esc,rim,s,z):
    """Uma calota estampada por roda, sem disco interno oculto no celular."""
    centro=(s*.878,.35,z)
    torno(esc,centro,[(-.103,.241),(-.103,.302),(-.065,.349),(.065,.349),
                      (.103,.302),(.103,.241)],12,0,'borracha')
    torno(rim,centro,[(-.104,.244),(.104,.244)],12,0,caps=True)
    for j in range(5):
        def radial(t,r):
            a=DOIS_PI*j/5+t
            return s*.987,.35+r*cos(a),z+r*sin(a)
        esc.face([radial(t,r) for t,r in ((-.32,.116),(-.19,.208),(.23,.208),(.29,.116))],(s,0,0))

def cabine_forte(cor,vidro,esc,rim,faixa,farol,leve):
    # Caixa alta afunilada; para-brisa e janelas são faces do próprio casco.
    # Não deixar a lataria atravessar os vidros ou os recortes das colunas.
    casco(cor,[(-2.148,0,.665,.897,.305),(-1.962,0,.681,.948,.347),
               (.755,0,.673,.931,.344),(1.258,0,.664,.948,.261),(2.155,0,.612,.856,.257)],8,.33)
    for s in (-1,1):
        def lateral(z,h):
            return lerp((s*.896,.94,z),(s*.781,1.343,z),h)
        estacoes=[-2.046,-1.879,-1.242,-1.158,-.505,-.418,.373,.511]
        for j,(a,b) in enumerate(zip(estacoes,estacoes[1:])):
            for u,v in ((0,.21),(.21,.89),(.89,1)):
                mat=vidro if j%2 and u==.21 else cor
                mat.face([lateral(a,u),lateral(a,v),lateral(b,v),lateral(b,u)],(s,.3,0))
        cor.face([lateral(.511,0),lateral(.511,1),(s*.856,.94,1.205)],(s,.24,0))
        for a,b in ((0,.082),(.082,.93),(.93,1)):
            def frente(t,h):
                return lerp((s*.856*t,.94,1.205),(s*.781*t,1.343,.511),h)
            (vidro if a==.082 else cor).face([frente(a,0),frente(b,0),frente(b,1),frente(a,1)],(0,.69,.4))
        for z in (-1.4,1.4):
            aro(esc,(s*.916,.35,z),.059,.412,.046,8 if leve else 13,0,(-1.41,1.41))
        painel(rim,[(s*x,y,2.179)for x,y in ((.46,.64),(.78,.64),(.839,.765),(.46,.765))],(0,0,1),.038)
        bloco(farol,(s*.79,.821,-2.146),(.128,.24,.022))
        curva(esc,[(s*.341,.239,2.162),(s*.341,.394,2.214),(s*.341,.828,2.215)],.039,5)
        bloco(esc,(s*.928,.291,0),(.136,.106,1.691))
        if not leve:
            for z in (-1.203,-.461,.428):
                haste(esc,(s*.955,.45,z),(s*.966,.907,z),.011,None,4)
            for z in (-1.76,-1.117,-.332):
                bloco(rim,(s*.959,.872,z),(.04,.032,.149))
            for z in (-1.62,-.1):
                haste(esc,(s*.664,1.329,z),(s*.664,1.397,z),.032,None,5)
            haste(rim,(s*.664,1.39,-1.73),(s*.664,1.39,.069),.02,None,6)
            painel(vidro,[(s*x,y,-2.057)for x,y in ((.074,1.043),(.744,1.043),(.7,1.275),(.074,1.275))],(0,0,-1),.016)
    cor.face([(-.781,1.343,-2.046),(.781,1.343,-2.046),(.781,1.343,.511),(-.781,1.343,.511)],(0,1,0))
    cor.face([(-.896,.94,-2.046),(.896,.94,-2.046),(.781,1.343,-2.046),(-.781,1.343,-2.046)],(0,0,-1))
    bloco(esc,(0,.68,2.174),(.795,.285,.029))
    for i in range(3):bloco(faixa,(0,.559+.102*i,2.202),(.702,.025,.024))
    bloco(esc,(0,.319,2.182),(1.825,.164,.123))
    bloco(esc,(0,.438,-2.137),(1.829,.144,.131))

def viatura(blindado,leve=False):
    from coach import car
    m=Modelo('Forte' if blindado else 'Patrulha')
    cor=m.tinta('Carroceria municipal',None,PINTURA)
    esc=m.tinta('Pneus e vedações',P,BORRACHA)
    rim=m.tinta('Rodas e frisos',A,METAL)
    vidro=m.tinta('Cabine oficial','1c3547',VIDRO)
    faixa=m.tinta('Portas','81bfb7' if blindado else 'f4ead4',PINTURA)
    farol=m.tinta('Indicadores','f29c38',NORMAL)
    if leve:
        for s in (-1,1):
            for z in (-1.4,1.4):roda_municipal(esc,rim,s,z)
    if not (blindado and leve):
        for (k,p,c),source in car('Duna' if blindado else 'Sedan',True).items():
            if p>=3:
                if leve:continue
                dst=esc if k==10 else rim if k==11 else cor
                for z in (-1.4,1.4):
                    for tri,normal,grupo in source.faces:
                        dst.face([((x*.001+c[0]+(.93 if p==4 else -.93))*.943,y*.001+c[1]+.35,z0*.001+c[2]+z)for x,y,z0 in tri],normal,grupo)
            elif not blindado:
                dst={1:vidro,2:esc,7:esc,9:esc,15:esc,3:rim,4:rim,5:farol,8:faixa}.get(k,cor)
                for tri,normal,grupo in source.faces:
                    dst.face([((x*.001+c[0])*.934,(y*.001+c[1])*.951,(z*.001+c[2])*.975) for x,y,z in tri],normal,grupo)
    if blindado:cabine_forte(cor,vidro,esc,rim,faixa,farol,leve)
    for s in (-1,1):
        # Faixa de maré, três diagonais âmbar e brasão do sol sobre a baía.
        x=.957 if blindado else .941
        painel(faixa,[(s*x,y,z)for z,y in ((-.973,.649),(-.535,.693),(.71,.693),(.805,.794),(-.973,.794))],(s,0,0),.034)
        for j in range(3):
            z=-.89+j*.14
            farol.face([(s*(x+.005),y,z+d)for y,d in ((.671,0),(.684,.075),(.791,.135),(.791,.06))],(s,0,0))
        base=cor if not blindado else esc
        painel(base,[(s*x,y,z)for z,y in ((.079,.425),(.238,.519),(.251,.716),(-.093,.716),(-.076,.519))],(s,0,0),.057)
        farol.face([(s*(x+.006),.588+.082*sin(j*pi/8),.079+.101*cos(j*pi/8)) for j in range(9)],(s,0,0))
        for j in range(2):
            y=.548-j*.044
            faixa.face([(s*(x+.008),y+v,.079+u) for u,v in ((-.117,0),(.087,-.005),(.117,.022),(-.092,.026))],(s,0,0))
    # Suporte com cunhas laterais. As duas luzes dinâmicas continuam no controlador.
    casco(esc,[(-.244,0,1.377,.544,.02),(-.197,0,1.377,.612,.034),(.007,0,1.377,.612,.034),(.04,0,1.377,.544,.02)],8,.36)
    bloco(rim,(0,1.429,-.1),(.254,.095,.207))
    if not leve:
        for s in (-1,1):
            bloco(esc,(s*.574,1.433,-.1),(.048,.105,.229))
            haste(esc,(s*.432,1.318,-.109),(s*.432,1.373,-.109),.039,None,5)
    return m

def salva(leve=False):
    m=Modelo('Resgate')
    tinta=m.tinta('Faixas de emergência','df4830',PINTURA)
    gelo=m.tinta('Identificação de serviço','faf5eb',PINTURA)
    aco=m.tinta('Estribo traseiro','284553',METAL)
    # Transformação da Kombi em unidade de atendimento: capota técnica e vidro
    # privativo nos dois módulos traseiros. Nenhum volume na janela do motorista.
    casco(gelo,[(-1.899,0,1.93,.722,.041),(-1.701,0,1.964,.82,.088),
                (-.294,0,1.951,.811,.089),(.227,0,1.93,.657,.05)],8,.42)
    for s in (-1,1):
        painel(gelo,[(s*x,y,z)for x,y,z in ((.923,1.19,-1.968),(.92,1.19,.349),(.857,1.934,.209),(.856,1.932,-1.888))],(s,.09,0),.078)
        painel(tinta,[(s*.999,y,z)for y,z in ((.861,-1.944),(.993,1.982),(1.119,1.982),(1.107,-1.944))],(s,0,0),.062)
        # Eletrocardiograma sobre fundo opaco; linhas e contornos próprios, sem logotipos.
        curva(tinta,[(s*(.913-.08*(y-1.35)),y,z) for y,z in
               ((1.514,-1.67),(1.514,-1.202),(1.592,-1.101),(1.366,-.979),
                (1.786,-.831),(1.518,-.689),(1.518,-.052))],.037,5 if not leve else 4)
        for j in range(4):
            z=-1.864+.229*j
            gelo.face([(s*1.005,y,z+u) for y,u in ((.91,0),(.914,.099),(1.066,.203),(1.066,.103))],(s,0,0))
        painel(tinta,[(s*.2,.505,-2.268),(s*.713,.511,-2.239),(s*.713,.643,-2.238),(s*.2,.632,-2.27)],(0,0,-1),.065)
        haste(aco,(s*.58,.281,-2.263),(0,.281,-2.263),.036,None,5)
        if not leve:
            haste(aco,(s*.567,.284,-2.255),(s*.567,.382,-2.165),.027,None,5)
            bloco(tinta,(s*.682,1.982,-1.811),(.14,.061,.174))
            for j in range(3):
                z=-1.555+j*.117
                bloco(aco,(s*.814,1.965,z),(.023,.074,.064))
            haste(aco,(s*.346,1.919,.381),(s*.346,1.985,.381),.029,None,5)
    bloco(aco,(0,1.983,.38),(.944,.046,.317))
    return m

def maca(leve=False):
    # Prancha Maré 4. A mesma origem serve à postura do paciente e ao encaixe no
    # veículo. O estojo fica sob os pés, livre da tesoura; só quatro materiais.
    m=Modelo('Maca')
    c=m.tinta('Almofada','f4e2bb',COURO)
    a=m.tinta('Estrutura','89b7b4',METAL)
    r=m.tinta('Rodízios',E,BORRACHA)
    f=m.tinta('Cintas','e96232',TECIDO)
    n=5 if leve else 7
    casco(c,[(-.979,0,.048,.202,.032),(-.893,0,.057,.254,.047),
             (.349,0,.057,.287,.047),(.747,0,.057,.272,.047),(.979,0,.055,.207,.038)],8,.48)
    casco(r,[(-.978,0,.002,.21,.014),(-.812,0,.003,.277,.017),
             (.831,0,.003,.276,.017),(.982,0,.009,.21,.019)],6,.41)
    for s in (-1,1):
        x=s*.286
        curva(a,[(s*.191,.014,-.979),(x,.017,-.864),(x,.017,.864),(s*.191,.014,.979)],.025,n)
        haste(a,(-.208,.013,s*.979),(.208,.013,s*.979),.021,None,n)
        curva(f,[(s*.277,.017,-.256),(s*.299,.116,-.196),(s*.299,.116,.266),
                 (s*.278,.017,.338)],.021,n)
        for side in (-1,1):
            haste(a,(s*.209,-.331,-side*.711),(s*.243,.018,side*.419),.024,None,n)
            torno(r,(s*.21,-.345,side*.709),[(-.029,.078),(.029,.078)],6 if leve else 10,0,caps=True)
            if not leve:
                torno(a,(s*.21,-.345,side*.709),[(-.038,.032),(.038,.032)],7,0,caps=True)
        if not leve:
            torno(f,(s*.226,-.111,0),[(-.041,.047),(.041,.047)],8,0,caps=True)
        z=s*.578
        painel(f,[(-.282,.108,z-.038),(.282,.108,z-.038),(.282,.108,z+.038),(-.282,.108,z+.038)],(0,1,0),.011)
        if not leve:
            bloco(a,(s*.179,.118,z),(.074,.011,.087))
    # Estojo com fechamento por lingueta; cor de resgate visível de ambos os lados.
    casco(f,[(-.968,0,-.109,.138,.062),(-.924,0,-.111,.215,.092),
             (-.648,0,-.111,.215,.092),(-.598,0,-.105,.151,.056)],6 if leve else 10,.38)
    for s in (-1,1):
        bloco(r,(s*.114,-.1,-.956),(.042,.088,.038))
        if not leve:
            curva(a,[(s*.17,-.013,-.639),(s*.221,-.141,-.698),
                     (s*.21,-.208,-.758),(s*.16,-.209,-.889),(s*.157,-.013,-.923)],.012,4)
    return m

def gerar():
    for leve in (False,True):
        suf='Leve' if leve else ''
        for cruzador in (False,True):
            bike=moto(cruzador,leve)
            gravar(bike.nome+suf,bike)
        flecha=moto(False,leve,'Flecha')
        gravar(flecha.nome+suf,flecha)
        gravar('Baia'+suf, lancha(leve),helico(leve))
        gravar('Socorro'+suf,viatura(False,leve),viatura(True,leve),salva(leve),maca(leve))

if __name__=='__main__':gerar()

