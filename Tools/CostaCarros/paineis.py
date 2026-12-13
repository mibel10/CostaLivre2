"""Interiores da frota. Execute python3 Tools/CostaCarros/paineis.py.
A origem do conjunto é o centro do painel na altura e profundidade do volante.
O espaço entre x=-.68 e -.06 fica livre para os instrumentos animados.
"""
from album import Modelo, gravar, abrir, BORRACHA, NORMAL, ORIGEM, aro, bloco, casco, curva, haste, painel, torno, cos, sin, pi


def moldura(escuro, detalhe, nome):
    # O velocímetro do jogo segue animado em z=.038, com centro (-.37,.012).
    # Moldura e graduação usam as mesmas duas combinações de material do painel.
    if nome == "Vento":
        curva(detalhe,[(-.642,-.018,.029),(-.593,.06,.029),(-.208,.06,.029),(-.095,.006,.029)],.006,5)
        curva(detalhe,[(-.623,-.027,.027),(-.172,-.027,.027),(-.117,.002,.027)],.004,4)
        for a,b,c,d in [((-.699,-.024),(-.628,.084),(-.648,.10),(-.71,.002)),
                        ((-.628,.084),(-.184,.084),(-.176,.10),(-.648,.10)),
                        ((-.184,.084),(-.04,.004),(-.045,.041),(-.176,.10))]:
            painel(escuro,[(x,y,.013) for x,y in (a,b,c,d)],(0,0,-1),.10)
    else:
        for y in (-.034,.059):
            haste(detalhe,(-.607,y,.041),(-.133,y,.041),.005,n=5)
        for x in (-.607,-.133):
            haste(detalhe,(x,-.034,.041),(x,.059,.041),.005,n=5)
        if nome=="Kombi":
            for k in range(6):
                haste(escuro,(.216+.05*k,-.104,.056),(.228+.05*k,-.142,.056),.005,n=4)
        else:
            for k in range(4):
                haste(escuro,(.501,-.133+.012*k,.043),(.586,-.133+.012*k,.043),.003,n=4)
    for i in range(11):
        x=-.58+i*.042
        haste(detalhe,(x,.029,.036),(x,.048 if i%5==0 else .039,.036),.002,n=4)


def esportivo():
    m = Modelo("Vento")
    base = m.tinta("Vento · túnel e faixa baixa", "212a32", BORRACHA)
    cobre = m.tinta("Vento · cobre escovado", "c88243", NORMAL)
    # Console afunilado; frente facetada, persianas trapezoidais e chave do câmbio.
    casco(base, [(-.612,0,-.376,.105,.102),(-.33,0,-.303,.108,.156),
                 (-.064,0,-.240,.13,.182),(.026,0,-.162,.149,.129),(.124,0,-.132,.175,.113)], 8,.55)
    painel(base,[(-.693,-.088,.072),(-.055,-.089,.072),(.036,-.016,.072),
                 (.711,-.028,.072),(.653,-.142,.072),(-.641,-.18,.072)],(0,0,-1),.114)
    curva(cobre, [(-.638,-.115,.064),(-.119,-.107,.064),(.035,-.031,.064),
                  (.526,-.043,.064),(.663,-.087,.064)], .007, 5)
    for x in (.19, .48):
        for i in range(3):
            y = -.068 - i*.021
            haste(cobre, (x-.053+i*.007,y,.063), (x+.07-i*.007,y,.063), .004, n=4)
    for s in (-1,1):
        curva(cobre,[(s*.087,-.29,-.566),(s*.09,-.169,-.33),(s*.117,-.111,-.066),(s*.131,-.077,.023)],.006,5)
    for i in range(3):
        bloco(cobre,(0,-.136-i*.013,-.213-i*.049),(.073,.013,.022))
    bloco(base, (0,-.108,-.343),(.043,.082,.057),.37)
    moldura(base, cobre, "Vento")
    return m


def van():
    m = Modelo("Kombi")
    base = m.tinta("Kombi · metal esmaltado", "9bbdb0", NORMAL)
    vulca = m.tinta("Kombi · porta-objetos e rádio", "394343", BORRACHA)
    casco(base,[(.063,0,-.136,.757,.083),(.082,0,-.135,.814,.111),
                (.151,0,-.121,.811,.123),(.212,0,-.11,.76,.096)],12,.29)
    # Bandeja funda aberta com duas laterais e uma borda baixa.
    bloco(vulca,(.397,-.219,.007),(.526,.026,.152))
    bloco(base,(.397,-.194,-.064),(.546,.045,.023))
    for s in (-1,1):
        bloco(base,(.397+s*.26,-.168,0),(.023,.094,.144))
        haste(vulca,(.397+s*.143,-.09,.077),(.397+s*.143,-.09,-.029),.011,n=6)
    haste(vulca,(.24,-.09,-.029),(.554,-.09,-.029),.012,n=8)
    bloco(vulca,(0,-.104,.048),(.201,.093,.036),.51)
    bloco(base,(0,-.098,.028),(.106,.021,.009))
    for x in (-.076,.076):
        torno(base,(x,-.105,.022),[(-.007,.014),(.014,.016)],8,2,caps=True)
    for x in (-.738,.738):
        aro(vulca,(x,-.099,.077),.02,.048,.012,12,2)
        for y in (-.017,0,.017):
            haste(vulca,(x-.034,-.099+y,.059),(x+.034,-.099+y,.059),.004,n=4)
    moldura(vulca, base, "Kombi")
    return m


def popular():
    m = Modelo("Popular")
    base = m.tinta("Popular · torpedo", "363e46", BORRACHA)
    claro = m.tinta("Popular · régua e botões", "8b8c80", NORMAL)
    casco(base,[(.074,0,-.15,.677,.053),(.091,0,-.139,.711,.1),
                (.124,0,-.131,.721,.112),(.176,0,-.115,.675,.093)],10,.41)
    # Porta-luvas moldado; filete de tampa, lingueta e nicho aberto central.
    bloco(base,(.388,-.142,.064),(.46,.143,.04),.23)
    haste(claro,(.165,-.076,.043),(.61,-.076,.043),.003,n=4)
    bloco(claro,(.383,-.097,.039),(.092,.017,.017))
    bloco(base,(.032,-.2,-.007),(.195,.026,.151))
    bloco(claro,(.032,-.18,-.08),(.2,.023,.018))
    for s in (-1,1):
        bloco(base,(.032+s*.091,-.155,-.005),(.016,.097,.142))
    for x in (-.023,.035,.093):
        torno(claro,(x,-.105,.065), [(-.02,.015),(.016,.019)], 8,2,caps=True)
    for y in (-.061,-.04,-.019):
        haste(claro,(-.054,y,.062),(.121,y,.062),.004,n=4)
    moldura(base, claro, "Popular")
    return m


def volante(nome):
    # Malha única para manter o tingimento e a escala do volante da oficina.
    m=Modelo("Volante"+nome)
    p=m.tinta("Volante · aro, cubo e raios",None,BORRACHA)
    if nome=="Kombi":
        torno(p,ORIGEM,[(-.012,.139),(-.01,.153),(.008,.154),(.012,.14),(-.012,.139)],28,2)
        for s in (-1,1):
            haste(p,(s*.034,.001,-.004),(s*.145,.031,0),.012,.008,6)
        torno(p,ORIGEM,[(-.026,.028),(-.021,.047),(.012,.043),(.031,.023)],10,2,caps=True)
        aro(p,(0,0,-.026),.002,.024,.005,10,2)
    elif nome=="Vento":
        def ponto(i,j):
            a=i*pi/14; b=j*pi/3
            raio=.151 + .019*cos(b)
            return (raio*cos(a),max(-.101,min(.128,.15*sin(a)))+.019*cos(b)*sin(a),.017*sin(b))
        for i in range(28):
            for j in range(6):
                a=(i+.5)*pi/14; b=(j+.5)*pi/3
                p.face([ponto(i,j),ponto(i+1,j),ponto(i+1,j+1),ponto(i,j+1)],
                       (cos(a)*cos(b),sin(a)*cos(b),sin(b)),'fibra')
        for s in (-1,1):
            painel(p,[(s*x,y,-.01) for x,y in [(.025,.011),(.144,.026),(.144,-.004),(.046,-.03)]],(0,0,-1),.023)
            haste(p,(s*.029,-.021,.006),(s*.049,-.102,0),.009,n=5)
            bloco(p,(s*.101,.042,.039),(.021,.085,.013))
        painel(p,[(-.042,.027,-.022),(.042,.027,-.022),(.057,-.005,-.022),
                  (0,-.053,-.022),(-.057,-.005,-.022)],(0,0,-1),.044)
    else:
        torno(p,ORIGEM,[(-.014,.136),(-.01,.154),(.011,.154),(.014,.136),(-.014,.136)],24,2)
        bloco(p,(0,.001,0),(.126,.084,.062),.63)
        for s in (-1,1):
            painel(p,[(s*x,y,-.012) for x,y in [(.04,.03),(.144,.019),(.144,-.004),(.043,-.02)]],(0,0,-1),.023)
        haste(p,(0,-.018,0),(0,-.145,0),.02,.013,6)
    return m


def puxador():
    # O CLV1 leve não leva puxador: peça de 32 triângulos só no carro utilizável.
    m = Modelo("Macaneta")
    torno(m.tinta("Puxador · porta","323b41",BORRACHA), (0,0,0),
          [(-.086,.011),(-.055,.019),(.086,.012)], 6,2,caps=True)
    return m


if __name__=='__main__':
    dados=gravar("CabinesDaRua", esportivo(), van(), popular(), puxador(),
                 *(volante(n) for n in ("Vento","Kombi","Popular")))
    for nome,pecas in abrir(dados).items():
        print(nome, sum(len(p[-1])//3 for p in pecas), "triângulos")
