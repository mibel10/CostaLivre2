"""Ferragens, coberturas e adereços estáticos do eixo industrial de Calado."""
from talha import *
from cenario import tablado

def porta(p,n):
    bloco(p,(0,0,.154),(.964,.982,.584))
    for i in range(n):
        y=(i+.5)/n-.5
        painel(p,[(-.456,y-.365/n,-.376),(.456,y-.365/n,-.376),(.456,y+.499/n,-.276),(-.456,y+.499/n,-.276)],
            (0,.13,-1),.221)
    for s in(-1,1):
        bloco(p,(s*.473,0,0),(.05,1,.921))

def letreiro(p):
    perfil(p,[(-.47,0,0,.411,.422),(-.414,0,0,.413,.476),(-.292,0,0,.422,.499),(.288,0,0,.426,.499),
        (.419,0,0,.429,.476),(.468,0,0,.431,.428)],8,.066)
    for s in(-1,1):
        bloco(p,(0,s*.391,0),(.991,.077,.888))
        for i in range(3):
            bloco(p,(0,s*(.148-.145*i),s*(.473-.004*abs(1-i))),(.972,.053,.039))
def moldura(p):
    # Dois trilhos em relevo, arremate de chapa dobrada e montantes
    # contínuos. Os caixilhos recebem o vidro/portão do armazém por fora.
    bloco(p,(0,0,.321),(.995,.998,.358),.02)
    for s in(-1,1):
        bloco(p,(0,s*.456,-.027),(.998,.088,.884))
        bloco(p,(s*.458,0,-.048),(.081,.834,.899))
        bloco(p,(s*.404,0,.014),(.029,.822,.542))
        bloco(p,(0,s*.386,.018),(.79,.053,.633))

def cobertura(p):
    # Telha metálica com espigões e calha de retorno. A capa de cima é
    # contínua e a base cobre os quatro panos de parede sem frestas.
    bloco(p,(0,-.078,0),(.996,.844,.991),.013)
    for s in(-1,1):
        bloco(p,(0,-.036,s*.486),(1,.902,.028),.029)
        bloco(p,(0,.363,s*.46),(1,.251,.037),.026)
    for j in range(-4,5):
        x=j*.111
        painel(p,[(x-.004,.494,-.455),(x-.004,.494,.455),
                  (x+.004,.494,.455),(x+.004,.494,-.455)],(0,1,0),.169)

def platibanda(m,leve,vela):
    # Elemento na borda frontal dos telhados sem acesso. O perfil é
    # escalado só em X/Y; a espessura e o encaixe permanecem em metros.
    pedra=m.tinta('Arenito','e7d1a5')
    esmalte=m.tinta('Esmalte','286a69')
    cobre=m.tinta('Cobre','df924c')
    def face(p,pts,z,d):
        painel(p,[(x,y,z) for x,y in pts],(0,0,-1),d)
    face(pedra,[(-.5,0),(.5,0),(.48,.133),(-.48,.133)],-.172,.39)
    if vela:
        # Três velas de alturas diferentes e claraboias sob as abas.
        for i,h in enumerate((.54,.91,.65)):
            x=-.457+i*.305
            face(esmalte,[(x,.121),(x+.288,.121),(x+.288,h-.033),(x,h*.442)],-.109,.292)
            face(pedra,[(x-.01,h*.442-.027),(x+.3,h-.072),(x+.3,h+.043),(x-.01,h*.442+.068)],-.23,.422)
            face(cobre,[(x+.255,.119),(x+.282,.119),(x+.282,h-.047),(x+.255,h-.073)],-.168,.064)
            if not leve:
                for j in range(3):
                    y=.145+j*.042
                    face(pedra,[(x+.041,y),(x+.222,y),(x+.222,y+.027),(x+.041,y+.027)],-.149,.052)
    else:
        # Frontão art déco: arco cheio e círculo nascente em cerâmica.
        def sol(p,x0,y0,rx,ry,z,d):
            n=6 if leve else 12
            face(p,[(x0+rx*cos(i*pi/n),y0+ry*sin(i*pi/n)) for i in range(n+1)],z,d)
        sol(pedra,0,.117,.242,.883,-.145,.325)
        sol(esmalte,0,.141,.194,.743,-.197,.063)
        sol(cobre,0,.152,.105,.454,-.222,.034)
        for s in(-1,1):
            face(esmalte,[(s*.18,.117),(s*.464,.117),(s*.446,.304),(s*.18,.557)],-.15,.276)
            if not leve:
                for j in range(2):
                    x=.427-j*.077
                    y=.201+j*.112
                    face(cobre,[(s*.211,y),(s*x,y),(s*x,y+.05),(s*.211,y+.05)],-.183,.043)
        if not leve:
            for i in range(1,8):
                a=i*pi/8
                def raio(t,r):return .182*r*cos(t),.141+.697*r*sin(t)
                face(pedra,[raio(a-.054,.703),raio(a+.054,.703),raio(a+.045,1),raio(a-.045,1)],-.219,.031)

def quebra_sol(m,leve):
    # Um brise por vão de vidro. Topo acima do vão, sem atravessar o
    # caixilho. Painel inclinado descendo para a rua, consoles nas pontas.
    pedra=m.tinta('Arenito','e7d1a5')
    esmalte=m.tinta('Esmalte','286a69')
    painel(pedra,[(-.5,.169,-.006),(.5,.169,-.006),(.47,.095,-.534),(-.47,.095,-.534)],(0,1,-.14),.083)
    for s in(-1,1):
        x=.423*s
        painel(esmalte,[(x,.015,-.433),(x,.095,.012),(x,-.182,.012)],(s,0,0),.034)
    if not leve:
        for j in range(3):
            z=-.155-.129*j
            painel(esmalte,[(-.39,.04,z),(.39,.04,z),(.39,-.074,z-.047),(-.39,-.074,z-.047)],
                   (0,.41,-1),.025)

def cobogo(m,leve):
    # Módulo de ventilação com vãos passantes; 3 luzes em losango.
    pedra=m.tinta('Arenito','e7d1a5')
    esmalte=m.tinta('Esmalte','286a69')
    bloco(esmalte,(0,0,-.066),(.983,.568,.152),.23)
    for s in(-1,1):
        bloco(pedra,(0,s*.298,-.135),(1,.059,.29),.152)
    for i in (-1,0,1):
        x=.306*i
        if leve:
            painel(pedra,[(x,.272,-.218),(x+.128,0,-.218),(x,-.272,-.218),(x-.128,0,-.218)],(0,0,-1),.083)
        else:
            # Quatro lados do losango, vazado no centro.
            a=[(x,.278,-.237),(x+.147,0,-.237),(x,-.278,-.237),(x-.147,0,-.237)]
            b=[(x,.181,-.237),(x+.09,0,-.237),(x,-.181,-.237),(x-.09,0,-.237)]
            for j in range(4):
                painel(pedra,[a[j-1],a[j],b[j],b[j-1]],(0,0,-1),.107)

def gerar(c):
    m=lambda *a:c.molde('CidadeCalado',*a)
    letreiro(m('BalaoDaCosta','Moldura do letreiro de Calado|Safehouse sign'))
    p=m('PilonDaCosta','Suporte do letreiro de Calado')
    perfil(p,[(-.5,0,0,.49,.49),(-.381,0,0,.491,.491),(-.37,0,0,.346,.36),
        (.264,0,0,.334,.35),(.298,0,0,.448,.413),(.31,0,0,.416,.42),(.478,0,0,.418,.417)],8,.235)
    tablado(m('TabladoDoMirante','Mirante da Orla · deck'),11,1)
    porta(m('CortinaDeAco','Padaria • cortina de aço'),14)
    p=m('FechoBoleado','Travessa')
    friso(p,ORIGEM,(.998,.7,.847))
    for i in(-1,1):
        bloco(p,(i*.3,0,0),(.101,.944,.922))
    moldura(m('Caixilharia','Loading frame|Steel window frame'))
    friso(m('VidroCanal','Frosted glass'),ORIGEM,(1,.88,.96),.093)
    cobertura(m('BeiralDaCasa','Robbery roof|House roof'))
    p=m('LintelDaVila','House front lintel')
    bloco(p,(0,0,.054),(1,1,.868),.016)
    for j in (-1,0,1):
        bloco(p,(j*.281,0,-.403),(.232,.53,.186),.413)
    for i in(-1,1):
        bloco(p,(0,.413*i,0),(.98,.161,1))
    p=m('Passadeira','Living room carpet|Bedroom carpet')
    bloco(p,ORIGEM,(.883,.99,.972),.085)
    for i in(-1,1):
        bloco(p,(i*.428,-.061,0),(.089,.845,.968))
        for j in range(-6,7):
            bloco(p,(i*.479,-.20,.072*j),(.041,.46,.023),.09)
    p=m('ChapaAntiderrapante','Utility metal plate')
    bloco(p,(0,-.229,0),(.99,.499,.99))
    for i in range(-3,4):
        for j in range(-2,3):
            y=.156; x=i*.127; z=j*.181
            u,v=(.043,.022) if(i+j)%2 else(.021,.067)
            perfil(p,[(.0,x,z,u,v),(.368,x,z,u*.69,v*.57)],4)
    friso(m('EspelhoDeTabela','Backboard'),ORIGEM,(.996,.931,.723),.091)

    for leve in (False,True):
        def kit(nome):
            modelo=Modelo(nome+('Leve' if leve else ''))
            c.catalogo['CidadeCalado'].append(modelo)
            return modelo
        platibanda(kit('CoroaDaBaia'),leve,False)
        platibanda(kit('VelasDoPorto'),leve,True)
        quebra_sol(kit('BriseDeSal'),leve)
        cobogo(kit('CobogoDaMare'),leve)
