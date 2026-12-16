"""Ferragens, entreposto e calçadão da antiga Santa Luz. Componentes visuais, não colisões."""
from talha import *

def engradado(p,baixote=False):
    # Réguas encostadas numa estrutura saliente com recortes de pega.
    bloco(p,(0,-.33 if baixote else 0,0),(.89,.21 if baixote else .84,.88),.045)
    for s in(-1,1):
        for t in(-1,1):bloco(p,(s*.432,0,t*.432),(.123,.98,.12),.27)
        for y in(-.398,.396):
            bloco(p,(0,y,s*.447),(.852,.143,.084),.13)
            bloco(p,(s*.458,y,0),(.073,.15,.852),.11)
        if baixote:
            bloco(p,(0,.071,s*.447),(.84,.27,.072),.1)
            bloco(p,(s*.455,-.085,0),(.077,.44,.832),.05)
        else:
            haste(p,(-.385,-.339,s*.443),(.394,.341,s*.443),.058,n=5)
            haste(p,(s*.442,.352,-.372),(s*.442,-.351,.374),.056,n=5)

def banca(p):
    # Balcão robusto em madeira ripada com recuo para os pés.
    bloco(p,(0,.425,0),(1,.146,1),.134)
    bloco(p,(0,-.019,0),(.942,.829,.874),.046)
    for s in (-1,1):
        for r in (-1,1):bloco(p,(s*.455,-.066,r*.416),(.074,.835,.098),.11)
        bloco(p,(0,.28,s*.427),(.92,.101,.071))
        bloco(p,(0,-.364,s*.437),(.92,.078,.041))
        for i in range(5):bloco(p,((i-2)*.157,-.044,s*.449),(.137,.476,.019),.19)
    bloco(p,(0,-.46,0),(.841,.082,.712))

def poste(p,n=8):
    torno(p,ORIGEM,[(-1,.494),(-.944,.491),(-.91,.436),(-.793,.396),(-.734,.32),
            (.704,.247),(.811,.25),(.834,.327),(.886,.321),(.903,.223),(1,.208)],n,1,'ferro',caps=True)

def caixa(p):
    # Uma chapa dobrada contínua substitui os 22 prismas. A mesma onda vira
    # sobre o teto; o pé continua nivelado com o piso e as longarinas do cais.
    def secao(z,recuo):
        x=.5-recuo
        h=.5-recuo*.74
        return [(-x,-.5,z),(x,-.5,z),(x,h,z),(-x,h,z)]

    def unir(a,b,baixo=True,alto=True):
        for i,normal in enumerate(((0,-1,0),(1,0,0),(0,1,0),(-1,0,0))):
            if (i==0 and not baixo) or (i==2 and not alto):continue
            j=(i+1)%4
            p.face([a[i],a[j],b[j],b[i]],normal)

    secoes=[secao(-.482,0)]
    for i in range(-5,6):
        for z,recuo in ((-.033,0),(-.012,.020),(.012,.020),(.033,0)):
            secoes.append(secao(i*.082+z,recuo))
    secoes.append(secao(.482,0))
    for a,b in zip(secoes,secoes[1:]):unir(a,b)
    p.face(secoes[0],(0,0,-1))
    p.face(secoes[-1],(0,0,1))

    def placa(x,y,z,w,h):
        return [(x-w,y-h,z),(x+w,y-h,z),(x+w,y+h,z),(x-w,y+h,z)]

    # As barras de HarborBlockout.Container ficam apenas em -Z: portas
    # duplas com três rebaixos, uma junta central e dobradiças na moldura.
    for s in (-1,1):
        x=s*.229
        for j in (-1,0,1):
            y=.296*j
            base=placa(x,y,-.481,.220,.148)
            borda=placa(x,.293*j,-.495,.213,.148-.003*abs(j))
            rebaixo=placa(x,y,-.495,.177,.104)
            fundo=placa(x,y,-.486,.157,.083)
            p.face(base,(0,0,1))
            unir(base,borda,baixo=j==-1,alto=j==1)
            for i in range(4):
                k=(i+1)%4
                p.face([borda[i],borda[k],rebaixo[k],rebaixo[i]],(0,0,-1))
                p.face([rebaixo[i],rebaixo[k],fundo[k],fundo[i]],(0,0,-1))
            p.face(fundo,(0,0,-1))
            bloco(p,(s*.427,y,-.491),(.083,.063,.018),0)

        # Os dois berços encostam nos colares de Trava em escala real.
        # O rebaixo da porta não deve fazer a barra flutuar.
        for y in (-.279,.266):
            a=placa(s*.318,y,-.485,.030,.042)
            b=placa(s*.318,y,-.498,.020,.033)
            p.face(a,(0,0,1))
            unir(a,b)
            p.face(b,(0,0,-1))

    # Fundo fixo em +Z: nervuras verticais prensadas, não outro par de portas.
    for i in range(-3,4):
        a=placa(i*.126,0,.481,.051,.444)
        b=placa(i*.126,0,.500,.029,.409)
        p.face(a,(0,0,-1))
        unir(a,b)
        p.face(b,(0,0,1))

def casco_partido(p):
    # Uma casca aberta: a borda quebrada conduz o olhar para a caixa, sem
    # bloquear a rota de mergulho. As três travessas sustentam o baú em vez
    # de disfarçar o volume com um convés inteiriço.
    secoes=[
        # z, meia-boca, borda esquerda, borda direita, fundo
        (-.500,.326,.470,.440,-.295),
        (-.388,.434,.420,.354,-.404),
        (-.235,.491,.321,.387,-.472),
        ( .000,.500,.392,.386,-.500),
        ( .175,.469,.311,.289,-.458),
        ( .332,.351,.357,.397,-.376),
        ( .444,.197,.449,.408,-.257),
        ( .500,.043,.500,.468,-.150),
    ]

    def secao(z,w,esq,dir,base,dentro):
        # As cavernas têm fundo mais estreito que a boca. O casco externo e
        # o interno compartilham o mesmo traçado, com espessura até no bico.
        if dentro:
            w-=.027
            base+=.122
        return [(-w,esq,z),(-.85*w,mix(base,esq,.39),z),(-.44*w,base,z),
                (.44*w,base,z),(.85*w,mix(base,dir,.39),z),(w,dir,z)]

    normais=((-1,0,0),(-1,-1,0),(0,-1,0),(1,-1,0),(1,0,0))
    fora=[secao(*sec,dentro=False) for sec in secoes]
    dentro=[secao(*sec,dentro=True) for sec in secoes]
    for a,b,c,d in zip(fora,fora[1:],dentro,dentro[1:]):
        for k,n in enumerate(normais):
            j=k+1
            p.face([a[k],b[k],b[j],a[j]],n)
            p.face([c[k],d[k],d[j],c[j]],mul(n,-1))
        for k in (0,5):
            p.face([a[k],c[k],d[k],b[k]],(0,1,0))
    for k,n in ((0,(0,0,-1)),(-1,(0,0,1))):
        for j in range(5):
            p.face([fora[k][j],dentro[k][j],dentro[k][j+1],fora[k][j+1]],n)

    # Travessas do cavername, com lascas assimétricas junto ao costado. A
    # central é plana no topo e fica rente à base da caixa de lembranças.
    for i,(z,meia,topo) in enumerate(((-.057,.482,.486),(0,.489,.500),(.057,.481,.486))):
        y=topo-.138
        centro=(i-1)*.008
        frente=[
            (-meia+centro,y+.029,z+.025),(-meia+.044+centro,topo-.034,z+.025),
            (-.181,topo,z+.025),(.212,topo,z+.025),
            (meia-.032+centro,topo-.038,z+.025),(meia+centro,y+.012,z+.025),
            (.152,y,z+.025),(-.137,y,z+.025)]
        painel(p,frente,(0,0,1),.050)

def uv_da_chapa(eixo,face):
    # Só as duas laterais do casco, não as ferragens, portas ou teto.
    if eixo != 0 or not all(abs(q[0]) >= 479 and abs(q[2]) <= 482 for q in face):
        return None
    # Steel tem 16 nervuras por textura e o material repete U três vezes.
    # Casar um ciclo com o passo de 82 mm da malha unitária. A fase no
    # centro da dobra alinha o sinal da normal do aço com cada rampa.
    # (+Z,-Y) é uma rotação de 90° do plano original (+Y,+Z).
    return [(round(q[2]*1000/(82*48))+14, -q[1]) for q in face]

def grua(p,h=6):
    # Treliça prensada. Pilares 2+2 aberturas por face.
    for s in (-1,1):
        for t in (-1,1):
            haste(p,(s*.391,-.5,t*.391),(s*.336,.5,t*.336),.108,.094,5)
        for j in range(h):
            l,r=.387-.05*j/h,.387-.05*(j+1)/h
            a,b=-.5+j/h,-.5+(j+1)/h
            x=1 if j%2 else -1
            haste(p,(s*l,a,x*l),(s*r,b,-x*r),.036,.037,4)
            haste(p,(x*l,a,s*l),(-x*r,b,s*r),.036,.037,4)
    for s in (-1,1):bloco(p,(0,s*.483,0),(.994,.034,.994),.058)

def veneziana(p):
    bloco(p,(0,0,0),(.955,.948,.58),.08)
    for s in(-1,1):
        bloco(p,(s*.462,0,0),(.08,1,.97))
        for i in range(7):
            bloco(p,(0,(i-3)*.114,s*.351),(.812,.081,.211),.2)
        for i in (-1,1):bloco(p,(0,i*.468,s*.414),(.992,.072,.18))

def pilar(p):
    perfil(p,[(-.5,0,0,.49,.49),(-.425,0,0,.48,.48),(-.394,0,0,.385,.402),(.302,0,0,.311,.31),
            (.341,0,0,.377,.371),(.399,0,0,.38,.37),(.414,0,0,.321,.321),(.499,0,0,.291,.291)],8,.348)

def gerar(c):
    def rua(id,nome,forma='Cube',cond=''):return c.molde('CidadePasseio',id,nome,forma,cond)
    poste(rua('Poste','Street lamp','Cylinder'),6)
    poste(rua('PostePorto','Lamp column'))
    p=rua('Difusor','Street lamp diffuser')
    perfil(p,[(-.5,0,0,.248,.231),(-.111,0,0,.417,.41),(.01,0,0,.48,.447),(.48,0,0,.492,.49)],8,.64,'leitoso')
    p=rua('Lampada','Lamp head')
    perfil(p,[(-.5,0,0,.317,.375),(-.223,0,0,.443,.46),(-.12,0,0,.5,.5),(.25,0,0,.47,.422),(.5,0,0,.326,.362)],8,.54)
    p=rua('Consolo','Lamp arm')
    haste(p,(-.5,-.116,0),(.48,.14,0),.223,.345,6)
    haste(p,(-.13,-.049,0),(.483,-.311,0),.167,.124,5)
    p=rua('Gondola','Gondola')
    perfil(p,[(-.48,0,0,.311,.373),(-.23,0,0,.454,.472),(-.09,0,0,.493,.498),
              (.02,0,0,.468,.48),(.024,0,0,.416,.423),(-.186,0,0,.398,.398)],10,.455)
    for s in (-1,1):
        for t in (-1,1):haste(p,(.377*s,-.041,.36*t),(.305*s,.42,.31*t),.022,n=5)
        bloco(p,(s*.272,-.14,0),(.17,.19,.686))
    perfil(p,[(.383,0,0,.491,.486),(.409,0,0,.481,.476),(.486,0,0,.352,.32)],10,.47)
    pilar(rua('BaseRoda','Wheel footing|Base da exposição das marés|Park entry post'))
    p=rua('Escora','Steel brace','Cylinder')
    torno(p,ORIGEM,[(-1,.5),(-.89,.493),(-.85,.394),(.852,.39),(.885,.49),(1,.5)],6,1,'s',caps=True)
    p=rua('Bandeira','Bandeirola de lona')
    for i in range(7):
        def v(t,b):
            return ((t-.5)*(.987 if b else (.327+.65*abs(2*t-1))),.49 if b else -.231-.265*sin(pi*t),
               .21*sin(6.283*t+.5)+(.0 if b else .31*sin(t*3*pi)))
        a,b=i/7,(i+1)/7
        q=[v(a,1),v(b,1),v(b,0),v(a,0)]
        p.face(q,(0,0,1));p.face(q,(0,0,-1))
    p=rua('Brise','Brise de fim de tarde','Cube','tamanho.x >= tamanho.y')
    for y in (-.278,.278):haste(p,(-.5,y,0),(.5,y,0),.201,n=6)
    bloco(p,(0,0,0),(.999,.49,.201))
    pilar(rua('Fuste','Brise de fim de tarde','Cube','tamanho.x < tamanho.y'))
    p=rua('Grade','Quay maintenance plate')
    for s in (-1,1):
        bloco(p,(s*.472,0,0),(.057,1,.983));bloco(p,(0,0,s*.47),(.901,1,.075))
    for j in range(12):bloco(p,(0,-.051,(j-5.5)*.074),(.912,.77,.045))
    p=rua('Tampao','Utility cover')
    torno(p,ORIGEM,[(-.5,.49),(.29,.493),(.474,.452)],16,caps=True)
    aro(p,(0,.48,0),.017,.395,.021,16,1)
    for j in range(-3,4):bloco(p,(0,.477,.08*j),(.638-.081*abs(j),.036,.029))
    banca(rua('Banca','Market stall|Banca de Dona Luzia'))
    p=rua('Levantador','Lift post')
    perfil(p,[(-.5,0,0,.491,.5),(-.441,0,0,.475,.48),(-.41,0,0,.367,.37),(.491,0,0,.392,.392)],8,.304)
    for s in (-1,1):
        bloco(p,(s*.391,-.172,0),(.202,.165,.7));haste(p,(s*.4,-.341,0),(s*.4,.462,0),.089,n=6)
    p=rua('Bancada','Workshop bench')
    bloco(p,(0,.434,0),(.988,.126,1))
    bloco(p,(0,.064,-.191),(.871,.671,.493))
    bloco(p,(0,-.319,0),(.9,.088,.964))
    for s in(-1,1):
        for t in(-1,1):bloco(p,(s*.42,-.055,t*.45),(.12,.894,.072))
        for j in range(3):
            bloco(p,(.441*s,.295-.203*j,-.183),(.057,.164,.42))
            bloco(p,(.483*s,.33-.203*j,-.19),(.035,.041,.14))
    p=rua('Pneu','Tire stack')
    torno(p,ORIGEM,[(-.36,.264),(-.461,.274),(-.491,.32),(-.453,.438),(-.348,.49),(-.152,.496),
          (-.13,.466),(-.083,.499),(.086,.499),(.13,.471),(.161,.495),(.332,.491),(.442,.445),(.49,.342),
          (.473,.289),(.394,.264),(-.36,.264)],16,1,'pneu')
    def doc(id,nome,forma='Cube',cond='',**kw):return c.molde('CidadeDoca',id,nome,forma,cond,**kw)
    p=doc('Cabeco','Mooring bollard','Cylinder')
    torno(p,ORIGEM,[(-1,.5),(-.778,.491),(-.77,.373),(-.6,.292),(.452,.281),
          (.481,.468),(.657,.497),(.874,.46),(1,.29)],10,1,'t',caps=True)
    p=doc('Estaca','Estaca do antigo cais de Calado')
    torno(p,ORIGEM,[(-.5,.385),(.146,.423),(.177,.492),(.25,.49),(.273,.427),
                     (.323,.443),(.332,.476),(.372,.477),(.382,.428),(.5,.39)],7,1,caps=True)
    caixa(doc('Container','Shipping container',projecao_uv=uv_da_chapa))
    pilar(doc('Canto','Container corner'))
    p=doc('Longarina','Container top rail|Container base rail|Crane crossbar')
    for s in (-1,1):bloco(p,(0,s*.412,0),(.98,.17,.99),.17)
    bloco(p,(0,0,0),(.129,.688,.99))
    p=doc('Trava','Door locking bar')
    torno(p,ORIGEM,[(-.5,.283),(-.361,.29),(-.346,.484),(-.282,.484),(-.262,.288),
                     (.279,.293),(.292,.483),(.351,.487),(.367,.29),(.5,.288)],6,caps=True)
    engradado(doc('Caixote','Loose dock crate|Loose delivery crate'))
    p=doc('Baul','Caixa de lembranças')
    bloco(p,(0,-.16,0),(.922,.58,.89))
    casco(p,[(-.458,0,.24,.426,.169),(-.395,0,.24,.462,.227),(.394,0,.24,.462,.227),(.458,0,.24,.419,.17)],10,.47)
    for s in (-1,1):
        bloco(p,(s*.272,.012,0),(.075,.958,.958),.292)
        bloco(p,(0,.098,s*.47),(.16,.213,.042),.234)
    p=doc('Boiote','Boia vermelha|Boia verde')
    torno(p,ORIGEM,[(-.497,.196),(-.331,.388),(-.232,.488),(-.158,.492),(-.089,.428),
                     (-.034,.455),(.089,.421),(.215,.236),(.307,.181),(.351,.205),(.404,.151)],10,1,'boia',caps=True)
    aro(p,(0,.426,0),.058,.121,.058,9,2)
    casco_partido(doc('CascoPartido','Casco naufragado'))
    p=doc('Costado','Costado partido')
    for k in range(11):
        z=(k-5)*.089;x=.313-z*z*2.614;h=.69+.172*sin(k*16.56)+.119*cos(k*2.45)
        haste(p,(x-.106,-.479,z),(x,-.49+h,z-.021),.048,.039,5)
    for k in range(9):
        z=(k-4.5)*.106
        for y in (-.364,-.144):
            haste(p,(.25-z*z*2.614,y,z),(.25-(z+.106)**2*2.614,y,z+.107),.043,n=5)
    p=doc('Guincho','Crane block')
    perfil(p,[(-.49,0,0,.193,.23),(-.34,0,0,.401,.423),(.259,0,0,.482,.474),(.5,0,0,.232,.261)],8,.462)
    for s in(-1,1):torno(p,(s*.429,0,0),[(-.064,.23),(.062,.23)],10,0,caps=True)
    p=doc('Trilho','Crane top beam|Crane boom brace|Tirante do cais')
    for s in(-1,1):bloco(p,(0,s*.418,0),(1,.143,.989),.061)
    bloco(p,(0,0,0),(.999,.736,.196))
    grua(doc('Trelica','Crane leg'))
    p=doc('Talha','Crane hoist')
    perfil(p,[(-.5,0,0,.181,.482),(-.321,0,0,.443,.45),(.31,0,0,.484,.453),(.386,0,0,.421,.494),(.5,0,0,.387,.49)],8,.378)
    for s in(-1,1):
        for t in(-1,1):torno(p,(s*.403,-.161,t*.371),[(-.069,.139),(.061,.137)],9,0,caps=True)
    haste(doc('Corda','Crane cable'),(0,-.5,0),(0,.5,0),.5,n=6)
    veneziana(doc('Persiana','Roll-up shutter|Roof ventilation|Porta da vila'))
    p=doc('Telhado','Telhado da vila')
    for s in(-1,1):
        painel(p,[(-.498,.404,0),(.498,.404,0),(.498,-.29,.491*s),(-.498,-.29,.491*s)],(0,.664,s*.747),.068)
        for j in range(18):
            x=(j-8.5)*.056
            haste(p,(x,.42,0),(x,-.262,s*.486),.015,n=5)
    haste(p,(-.5,.422,0),(.5,.422,0),.046,n=8)
    p=doc('Casa','Casa da vila')
    bloco(p,(0,-.016,0),(.967,.96,.966),.018)
    for y in(-.446,.433):bloco(p,(0,y,0),(.989,.09,.979))
    for s in (-1,1):
        for t in(-1,1):bloco(p,(s*.462,-.022,t*.461),(.058,.886,.051))

