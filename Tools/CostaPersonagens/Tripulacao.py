"""Figurinos dos contatos recorrentes de Santa Luz e do porto.
Gere com python3 Tools/CostaPersonagens/Tripulacao.py. Moldes em metros no Walker.
"""
from Proa import MAR, SAL, NOITE, ESPUMA, SOL, tinta, faixa, manga
from album import Modelo, gravar, abrir, curva, bloco, painel, torno, pod, haste, pi, cos, sin

ARGILA='CA513B'
INDIGO='264560'
TABACO='773D2D'
CABELO='392728'
LONA='B8AC86'
PIMENTA='882C37'


def colete(m,cor,viés,leve,abertura=.2,baixo=1.054,alto=1.50,raio=1):
    n=10 if leve else 16
    a=(abertura,2*pi-abertura)
    molde=[(baixo,.19,.153,-.008,0),(baixo+.04,.201,.163,-.008,0),
           (1.22,.196,.155,-.005,0),(1.38,.219,.166,-.008,.02),
           (alto,.176,.152,-.017,.04),(1.538,.106,.12,-.024,.06)]
    molde=[(y,x*raio,z*raio,c,q) for y,x,z,c,q in molde]
    faixa(tinta(m,cor),molde,n,a)
    faixa(tinta(m,viés),[(baixo+.017,.199*raio,.162*raio,-.008,0),
                          (baixo+.040,.204*raio,.167*raio,-.008,0)],n,a)
    if abertura > .01:
        for s in (-1,1):
            guia=[(s*x*sin(abertura)**.8,y-q*cos(abertura)**3,c+z*cos(abertura)**.8) for y,x,z,c,q in molde]
            curva(tinta(m,viés),guia,.007,4 if leve else 5)


def aba(m,cor,faixa_cor,leve,bico=.205,larga=False):
    n=10 if leve else 16
    cabeca=tinta(m,cor,2)
    perfil=[(0,.118),(.048,.115),(.096,.095),(.117,.049)]
    torno(cabeca,(0,1.695,-.012),perfil,n,1,'copa',caps=True)
    torno(tinta(m,faixa_cor,2),(0,1.695,-.012),[(.007,.122),(.03,.121)],n)
    if larga:
        torno(cabeca,(0,1.695,-.012),[(0,.118),(-.026,.192),(-.022,.197),
              (-.012,.185),(.007,.116)],n)
    else:
        painel(cabeca,[(-.093,1.693,.061),(-.084,1.695,bico-.047),(-.055,1.682,bico-.006),
                       (0,1.678,bico),(.055,1.682,bico-.006),(.084,1.695,bico-.047),
                       (.093,1.693,.061)],(0,1,.07),.009)


def gorro(m,cor,friso,leve,altura=.134):
    n=10 if leve else 15
    torno(tinta(m,cor,2),(0,1.697,-.017),[(0,.121),(.051,.126),
          (altura-.024,.103),(altura,.046)],n,1,'malha',caps=True)
    torno(tinta(m,friso,2),(0,1.698,-.017),[(-.012,.116),(-.005,.13),
          (.026,.13),(.033,.123)],n)
    if not leve:
        for i in range(16):
            a=i*pi/8
            haste(tinta(m,cor,2),(.13*sin(a),1.698,-.017+.13*cos(a)),
                  (.13*sin(a),1.719,-.017+.13*cos(a)),.002,n=4)


def coque(m,cor,leve,altura=1.779):
    n=8 if leve else 12
    cabelo=tinta(m,CABELO,2)
    torno(cabelo,(0,1.69,-.021),[(-.01,.112),(.050,.118),(.09,.091),(.119,.044)],n,1,'cabelo',caps=True)
    pod(cabelo,(0,altura,-.149),(.161,.154,.141),n,.9,'tranca')
    torno(tinta(m,cor,2),(0,altura-.016,-.153),[(-.007,.082),(.009,.082)],n)
    # Risca de lado e mechas com perfil próprio, em vez de uma calota lisa.
    curva(cabelo,[(-.049,1.773,.028),(-.014,1.761,.081),(.057,1.716,.082),
                  (.082,1.690,.054)],.023,6)
    if not leve:
        curva(tinta(m,'583733',2), [(-.036,1.782,.051),(.003,1.761,.098),
              (.064,1.716,.093),(.081,1.707,.076)],.006,5)
    for s in (-1,1):
        curva(cabelo,[(s*.036,1.758,.033),(s*.091,1.713,.027),(s*.093,1.622,.039),
                      (s*.076,1.574,.009)],.016,5)


def fone(m,cor,leve,microfone):
    escuro=tinta(m,NOITE,2)
    for s in (-1,1):
        haste(escuro,(s*.081,1.641,-.024),(s*.123,1.641,-.024),.057,.049,7 if leve else 12)
        haste(tinta(m,cor,2),(s*.121,1.641,-.024),(s*.137,1.641,-.024),.038,.032,7 if leve else 12)
    curva(escuro,[(.121*cos(i*pi/8),1.651+.164*sin(i*pi/8),-.027) for i in range(9)],.012,5)
    if microfone:
        curva(escuro,[(-.127,1.631,-.023),(-.138,1.582,.049),(-.102,1.574,.12),
                      (-.047,1.574,.141)],.005,5)
        haste(tinta(m,cor,2),(-.052,1.574,.14),(-.03,1.574,.14),.012,n=6)


def tiracolo(m,cor,contraste,leve,lado=1):
    tira=tinta(m,cor)
    guia=[(-.143,1.46,.122),(-.062,1.351,.168),(.051,1.218,.168),(.127,1.113,.14)]
    for (x,y,z),(u,v,w) in zip(guia,guia[1:]):
        painel(tira,[(lado*(a+d),b,c) for a,b,c,d in
              [(x,y,z,-.025),(x,y,z,.025),(u,v,w,.025),(u,v,w,-.025)]],(0,0,1),.014)
    bloco(tira,(lado*.109,1.095,.156),(.182,.132,.081))
    bloco(tinta(m,contraste),(lado*.109,1.131,.199),(.185,.055,.018))
    if not leve:
        bloco(tira,(lado*.109,1.111,.21),(.026,.044,.018))


def bolso(m,cor,x,y,detalhe):
    bloco(tinta(m,cor),(x,y,.164),(.107,.096,.042))
    bloco(tinta(m,detalhe),(x,y+.034,.188),(.108,.032,.011))


def credencial(m,cor,leve):
    curva(tinta(m,cor),[(-.101,1.514,.092),(-.069,1.411,.158),(0,1.308,.18),
                         (.069,1.411,.158),(.101,1.514,.092)],.006,4)
    bloco(tinta(m,SAL),(0,1.265,.173),(.066,.084,.012))
    bloco(tinta(m,cor),(0,1.291,.181),(.058,.017,.006))
    if not leve:
        bloco(tinta(m,INDIGO),(-.012,1.257,.181),(.024,.031,.005))


def lenco(m,cor,detalhe,leve):
    a=(.047,2*pi-.047)
    faixa(tinta(m,cor),[(1.504,.19,.185,-.008,.132),(1.535,.149,.172,-.005,.092),
          (1.562,.126,.133,-.01,.055)],10 if leve else 18,a)
    faixa(tinta(m,detalhe),[(1.506,.194,.19,-.008,.132),(1.519,.181,.183,-.005,.117)],
          10 if leve else 18,a)


def armação(m,cor,leve):
    aro=tinta(m,cor,2)
    n=8 if leve else 12
    for s in (-1,1):
        curva(aro,[(s*(.044+.030*cos(i*2*pi/n)),1.649+.024*sin(i*2*pi/n),
                    .102-.013*cos(i*2*pi/n)) for i in range(n+1)],.003,4)
        curva(aro,[(s*.073,1.649,.09),(s*.084,1.651,.064),(s*.089,1.652,-.019)],.003,4)
    curva(aro,[(-.016,1.65,.113),(0,1.653,.114),(.016,1.65,.113)],.003,4)


def barba(m,cor,leve):
    # O contorno acompanha o queixo, sem cobrir a boca.
    n=10 if leve else 15
    faixa(tinta(m,cor,2),[(1.489,.029,.055,.009,.008),(1.512,.05,.082,.009,0),
          (1.540,.069,.091,.005,.004),(1.606,.073,.091,.007,.049)],
          n,(-1.47,1.47),.80,'barba')


def ombreira(m,s,cor,viés,leve):
    # Faixa contínua do ombro sobre o encontro entre as duas peças.
    pontos=[(.186,1.434,.098),(.179,1.502,.061),(.175,1.54,-.027),
            (.178,1.512,-.116),(.18,1.421,-.147)]
    for a,b in zip(pontos,pontos[1:]):
        painel(tinta(m,cor),[(s*(x+d),y,z) for (x,y,z),d in
               ((a,-.054),(a,.046),(b,.046),(b,-.054))],(0,.45,a[2]+b[2]),.012)
    if not leve:
        curva(tinta(m,viés),[(s*(x+.02),y+.003,z) for x,y,z in pontos],.007,5)


def pesponto(m, cor, pontos, eixo=0, passos=4):
    # Pontos de linha de 3 a 5 mm, alternados; seguir o vinco, não pairar.
    malha = tinta(m, cor, eixo)
    for a,b in zip(pontos,pontos[1:]):
        for i in range(passos):
            t=(i+.13)/passos
            u=(i+.66)/passos
            v=lambda q: tuple(x+(y-x)*q for x,y in zip(a,b))
            curva(malha,[v(t),v(u)],.0018,4)


def gola_de_bordo(m, cor, vivo, lado, aberta, leve):
    x=.096 if aberta else .055
    pts=[(lado*.121,1.505,.078),(lado*.150,1.427,.115),(lado*x,1.364,.157),
         (lado*.042,1.292,.157),(lado*.055,1.445,.113)]
    painel(tinta(m,cor),pts,(0,.09,1),.018)
    if not leve:
        pesponto(m,vivo,[(lado*.139,1.446,.129),(lado*x,1.370,.168),(lado*.045,1.299,.168)])


def ondas_da_lia(m):
    c=tinta(m,'32232A',2)
    claro=tinta(m,'563536',2)
    # Massa assimétrica à esquerda e duas mechas longas atrás do aro.
    for j in range(3):
        curva(c,[(-.068+j*.030,1.776,-.083),(-.079+j*.033,1.819,-.021),
                 (-.096+j*.024,1.819,.044),(-.108+j*.013,1.759,.081),
                 (-.101+j*.014,1.700,.057)],.022,6)
    curva(claro,[(-.070,1.827,-.010),(-.086,1.825,.038),(-.098,1.772,.070)],.008,5)
    pod(c,(-.085,1.776,-.136),(.128,.119,.101),9,.86,'coque lateral')


def cachos_da_duda(m):
    c=tinta(m,'3E2C26',2)
    claro=tinta(m,'5A3B2F',2)
    torno(c,(0,1.693,-.020),[(-.008,.104),(.038,.115),(.084,.097),(.100,.047)],12,1,'corte curto',caps=True)
    for j in range(6):
        a=j*2*pi/6
        pod(c,(.073*cos(a),1.785+.009*sin(j*4),-.030+.062*sin(a)),(.058,.064,.066),7,.89)
    for j in range(4):
        pod(claro,(-.049+j*.030,1.817+.004*sin(j*2),.028),(.035,.043,.036),6,.91)


def corte_do_rafa(m):
    c=tinta(m,'28252A',2)
    torno(c,(0,1.716,-.020),[(-.012,.101),(.027,.109),(.061,.101),(.078,.058)],10,1,'corte reto',caps=True)
    for j in range(4):
        x=-.069+j*.039
        curva(c,[(x,1.787,-.077),(x,1.800,-.027),(x,1.791,.037),(x+.010,1.772,.076)],.018,5)


def vestir_varela(m,leve):
    # Casaco longo, recorte vinho e nuca grisalha. O rosto fica exposto.
    colete(m,'232937','4B2330',leve,.44,.984,1.502,1.10)
    for s in (-1,1):
        manga(m,s,'232937','3B303A',leve)
        ombreira(m,s,'2E3040','82664D',leve)
        gola_de_bordo(m,'4B2330','A68061',s,True,leve)
        bolso(m,'2A2E3B',s*.098,1.142,'4B2330')
    faixa(tinta(m,'D1AD8D'),[(1.486,.115,.123,-.010,.059),(1.531,.108,.106,-.006,.056)],
          10 if leve else 14,(.22,2*pi-.22))
    painel(tinta(m,'8A4144'),[(-.027,1.458,.121),(.024,1.459,.121),
                             (.021,1.395,.154),(.038,1.303,.160),
                             (0,1.256,.169),(-.025,1.302,.160)],(0,.12,1),.013)
    cabelo=tinta(m,'554B4A',2)
    torno(cabelo,(0,1.700,-.019),[(-.028,.107),(.035,.114),(.076,.090),(.102,.060)],10 if leve else 14,1,'cabelo',caps=True)
    for j in range(2 if leve else 5):
        x=-.060+j*(.068 if leve else .026)
        curva(tinta(m,'80716A' if j%2==1 else '554B4A',2),[(x,1.735,-.104),(x+.016,1.771,-.064),
              (x+.034,1.806,.020),(x+.012,1.782,.074)],.013,5)
    if not leve:
        pesponto(m,'A68061',[(-.091,1.354,.187),(-.124,1.351,.171),(-.145,1.336,.161)])


def vestir(nome,leve):
    m=Modelo(nome)
    if nome=='Lia':
        colete(m,MAR,ESPUMA,leve,.39)
        coque(m,ESPUMA,leve)
        credencial(m,SOL,leve)
        armação(m,NOITE,leve)
        bolso(m,NOITE,-.099,1.155,ESPUMA)
        if not leve:
            ondas_da_lia(m)
            for s in (-1,1):
                gola_de_bordo(m,'2A7D79','BCD8AB',s,True,leve)
            pesponto(m,'C0DDC1',[(-.146,1.163,.177),(-.119,1.127,.181),(-.074,1.129,.183)])
    elif nome=='Duda':
        colete(m,ARGILA,SAL,leve,.13,1.131)
        if leve: coque(m,ARGILA,leve,1.65)
        else: cachos_da_duda(m)
        fone(m,SOL,leve,True)
        bolso(m,NOITE,.103,1.306,ESPUMA)
        curva(tinta(m,NOITE),[(.105,1.348,.171),(.09,1.409,.164),(.10,1.498,.112)],.007,5)
        if not leve:
            gola_de_bordo(m,'8F3933','F3BD8A',-1,False,leve)
            for i in range(3):
                y=1.193+i*.039
                curva(tinta(m,'9C4234'),[(-.168,y,.092),(-.145,y+.010,.136),(-.12,y+.014,.162)],.007,5)
            pesponto(m,'F6C796',[(.052,1.312,.185),(.112,1.309,.191),(.149,1.318,.181)])
    elif nome=='Rui':
        colete(m,INDIGO,NOITE,leve,.05,1.015)
        aba(m,INDIGO,SOL,leve)
        barba(m,CABELO,leve)
        for s in (-1,1):
            bolso(m,NOITE,s*.088,1.285,LONA)
            curva(tinta(m,LONA),[(s*.114,1.33,.163),(s*.135,1.438,.119),
                                 (s*.142,1.517,.039),(s*.161,1.492,-.106)],.018,5)
            if not leve:
                manga(m,s,'203852','9C7956',True)
                ombreira(m,s,'24445C','967557',leve)
                gola_de_bordo(m,'294659','BDA171',s,False,leve)
                pesponto(m,'BA9872',[(s*.136,1.282,.178),(s*.119,1.250,.192),(s*.065,1.248,.194)])
                curva(tinta(m,'81706B',2),[(s*.099,1.711,-.049),(s*.103,1.684,-.016),
                                        (s*.094,1.658,.009)],.006,5)
    elif nome=='Nando':
        colete(m,PIMENTA,NOITE,leve,.29)
        gorro(m,NOITE,PIMENTA,leve,.143)
        for s in (-1,1):
            manga(m,s,PIMENTA,LONA,leve)
            ombreira(m,s,NOITE,LONA,leve)
        tiracolo(m,TABACO,LONA,leve,-1)
    elif nome=='Célia':
        colete(m,ARGILA,NOITE,leve,.14,1.086,1.49,1.07)
        gorro(m,SAL,INDIGO,leve)
        for s in (-1,1):
            manga(m,s,INDIGO,SAL,leve)
            ombreira(m,s,SOL,SAL,leve)
            bloco(tinta(m,SOL),(s*.107,1.317,.157),(.121,.27,.082),.51)
            bloco(tinta(m,SAL),(s*.107,1.381,.201),(.119,.036,.012))
        for y in (1.181,1.255):
            bloco(tinta(m,NOITE),(0,y,.206),(.305,.029,.014))
    elif nome=='Dona Luzia':
        colete(m,TABACO,SAL,leve,.36,1.007)
        aba(m,LONA,ARGILA,leve,larga=True)
        armação(m,TABACO,leve)
        lenco(m,SAL,ARGILA,leve)
        pod(tinta(m,ARGILA,2),(.116,1.716,.036),(.065,.065,.059),7)
    elif nome=='Rafa':
        colete(m,INDIGO,ESPUMA,leve,.26,1.075)
        fone(m,ESPUMA,leve,False)
        tiracolo(m,NOITE,ESPUMA,leve)
        if not leve:
            corte_do_rafa(m)
            for s in (-1,1):
                for y in (1.199,1.243,1.287):
                    curva(tinta(m,'354E72'),[(s*.116,y,.144),(s*.151,y+.027,.117),(s*.175,y+.037,.083)],.006,5)
            pesponto(m,'A2B8C7',[(-.13,1.473,.141),(-.056,1.385,.171),(.040,1.252,.180)])
    elif nome=='Varela':
        vestir_varela(m,leve)
    elif nome=='Joana':
        colete(m,SAL,MAR,leve,.18,1.054)
        coque(m,MAR,leve,1.64)
        lenco(m,MAR,ESPUMA,leve)
        bolso(m,TABACO,.085,1.187,SOL)
    elif nome=='Beto':
        colete(m,LONA,NOITE,leve,.23,1.005,1.487,1.03)
        gorro(m,ARGILA,TABACO,leve,.131)
        barba(m,'705848',leve)
        for s in (-1,1):
            bolso(m,TABACO,s*.09,1.162,SAL)
        lenco(m,INDIGO,SAL,leve)
    elif nome=='Téo':
        colete(m,SOL,INDIGO,leve,.09,1.076)
        aba(m,SOL,NOITE,leve,.17)
        bloco(tinta(m,NOITE,2),(0,1.731,.109),(.084,.047,.028))
        haste(tinta(m,SAL,2),(0,1.731,.122),(0,1.731,.137),.018,n=8)
        credencial(m,INDIGO,leve)
        for s in (-1,1):
            bloco(tinta(m,SAL),(s*.125,1.318,.147),(.032,.265,.026))
    else:
        raise ValueError(nome)
    return m


elencos={'Companhia':('Lia','Duda','Rui','Nando','Célia'),
         'Estiva':('Dona Luzia','Rafa','Joana','Beto','Téo','Varela')}
if __name__=='__main__':
    for colecao,nomes in elencos.items():
        for leve in (False,True):
            dados=abrir(gravar(colecao+('Leve' if leve else ''),*[vestir(nome,leve) for nome in nomes]))
            for nome in dados:
                print(nome,sum(len(p[-1])//3 for p in dados[nome]),'triângulos')
