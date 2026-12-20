"""Figurinos originais da cidade, em metros na pose de repouso de Walker.
Regerar: python3 Tools/CostaCarros/elenco_reborn.py
"""
from talha import Modelo, TECIDO, COURO, METAL, perfil, casco, curva, bloco, painel, torno, gravar, abrir


def acabamento(m, tecido, leve, cor):
    # No celular um pass para os figurinos de multidão. Costuras e volumes
    # continuam no molde, mas não exigem um segundo material.
    return tecido if leve else m.tinta('Cadarços', cor, TECIDO)


def alca(p, lado, leve, fim, espessura=.018):
    pts = [(lado * .084,1.34,-.138),(lado * .116,1.485,-.106),
           (lado * .118,1.536,-.014),(lado * .105,1.497,.091),
           (lado * .092,1.399,.137), fim]
    curva(p, pts, espessura, 4 if leve else 7, ('alça',lado))


def gola(p, leve, alta=False):
    perfil(p, [(1.414,0,-.008,.139,.143),(1.468,0,-.018,.145,.142),
               (1.531 if alta else 1.503,0,-.032,.133,.116),
               (1.562 if alta else 1.514,0,-.03,.111,.101)],
           10 if leve else 18,.81,'gola')


def colete(p, leve, comprido=False, largo=False):
    # As mangas ficam abertas; o braço continua livre para a locomoção.
    largura = .013 if largo else 0
    secoes = [(1.023 if comprido else 1.111,0,-.004,.183+largura,.152),
              (1.172,0,-.002,.174+largura,.145),(1.348,0,-.002,.199+largura,.167),
              (1.439,0,-.014,.198+largura,.159),
              (1.5,0,-.022,.163+largura,.134),(1.527,0,-.033,.098,.104)]
    perfil(p, secoes, 10 if leve else 16,.80,'sarja')


def bolso(p, x, y, z, leve):
    bloco(p,(x,y,z),(.113,.104,.034),.28)
    if not leve:
        bloco(p,(x,y+.027,z+.018),(.12,.045,.015),.29)


def rua(leve):
    m = Modelo('OficinaCosteira')
    p = m.tinta('Sarja verde da oficina','2c6e6d',TECIDO)
    q = acabamento(m,p,leve,'e8bc64')
    colete(p,leve,True)
    for a in (-1,1):
        bolso(p,a*.103,1.15,.133,leve)
        curva(q,[(a*.187,1.402,.037),(a*.174,1.365,.097),(a*.087,1.363,.149)],.015,4 if leve else 6)
    bloco(q,(.095,1.310,.160),(.060,.028,.014),.30)
    if not leve:
        curva(q,[(0,1.087,.160),(0,1.248,.161),(0,1.409,.147)],.005,5)
    yield m

    m = Modelo('QuadraDaMare')
    p = m.tinta('Toalha esportiva',None,TECIDO)
    q = acabamento(m,p,leve,'f1dda4')
    painel(p,[(.097,1.322,.141),(.160,1.319,.135),(.176,1.443,.086),(.112,1.487,.115)],
           (.12,0,1),.019)
    curva(p,[(.133,1.362,.144),(.145,1.457,.102),(.145,1.53,-.015),(.159,1.455,-.115),
             (.165,1.346,-.141)],.044,5 if leve else 8)
    if not leve:
        for h in (1.331,1.348):
            curva(q,[(.103,h,.154),(.148,h,.151),(.169,h,.136)],.004,4)
    yield m

    m = Modelo('TurnoDoCais')
    p = m.tinta('Jaleco',None,TECIDO)
    q = acabamento(m,p,leve,'f4dc87')
    colete(p,leve,True)
    for s in (-1,1):
        bolso(p,s*.078,1.147,.128,leve)
        curva(q,[(s*.092,1.235,.14),(s*.1,1.373,.149),(s*.123,1.49,.089),
                 (s*.126,1.53,-.039),(s*.123,1.474,-.127),(s*.094,1.258,-.151)],
              .016,4 if leve else 6)
    if not leve:
        perfil(q,[(1.219,0,-.002,.19,.161),(1.249,0,-.002,.193,.164)],16,.8,caps=False)
    yield m

    m = Modelo('Feira')
    p = m.tinta('Avental',None,TECIDO)
    q = acabamento(m,p,leve,'f5e3bb')
    # Frente de lona, bolso canguru e laços no pescoço.
    painel(p,[(-.175,1.021,.14),(.175,1.021,.14),(.115,1.382,.151),(-.115,1.382,.151)],
           (0,0,1),.029)
    for s in (-1,1):
        alca(q,s,leve,(s*.089,1.359,.148),.014)
        curva(p,[(s*.145,1.129,.128),(s*.173,1.128,0),(s*.121,1.128,-.102),
                 (0,1.129,-.132)],.015,4)
    bloco(p,(0,1.147,.157),(.245,.122,.023),.39)
    if not leve:
        bloco(q,(0,1.199,.171),(.242,.013,.009))
        bloco(q,(.057,1.335,.155),(.075,.031,.012))
    yield m

    m = Modelo('CineRua')
    p = m.tinta('Analógica',None,COURO)
    q = acabamento(m,p,leve,'222a34')
    for s in (-1,1):
        alca(p,s,leve,(s*.084,1.237,.151),.011)
    bloco(p,(0,1.227,.159),(.195,.119,.071),.22)
    bloco(q,(.024,1.294,.159),(.065,.033,.041))
    torno(q,(.021,1.227,.189),[(0,.047),(.04,.049),(.046,.043)],8 if leve else 14,2,caps=True)
    if not leve:
        torno(p,(.021,1.227,.235),[(0,.038),(.004,.034)],12,2,caps=True)
        bloco(q,(-.072,1.226,.196),(.045,.111,.031),.4)
    yield m

    m = Modelo('Brisa')
    p = m.tinta('Lenço de vento',None,TECIDO)
    q = acabamento(m,p,leve,'edc77c')
    gola(p,leve,True)
    for s in (-1,1):
        fim = 1.19 if s>0 else 1.301
        curva(p,[(s*.111,1.492,.028),(s*.077,1.454,.107),(.02,1.407,.138),
                 (s*.047,1.35,.152),(s*.076,fim,.141)],.035,5 if leve else 9,('faixa',s))
        if not leve:
            for i in range(-1,2):
                curva(q,[(s*.076+i*.017,fim,.142),(s*.079+i*.021,fim-.039,.151)],.005,4)
    yield m

    m = Modelo('Amanhecer')
    p = m.tinta('Pochete de corrida',None,TECIDO)
    q = acabamento(m,p,leve,'263244')
    curva(q,[(-.119,1.197,-.108),(-.164,1.183,.01),(-.117,1.176,.109),
             (.054,1.254,.135),(.125,1.431,.098),(.112,1.526,-.012),
             (.09,1.451,-.131),(-.023,1.309,-.146),(-.119,1.197,-.108)],.021,4 if leve else 7)
    casco(p,[(.116,-.028,1.213,.128,.053),(.157,-.032,1.22,.144,.071),
             (.203,-.028,1.227,.118,.05)],8 if leve else 12,.71,'fivela')
    if not leve:
        curva(q,[(-.148,1.242,.187),(-.01,1.257,.204),(.082,1.243,.194)],.006,4)
        bloco(q,(-.109,1.231,.206),(.014,.034,.009))
    yield m

    m = Modelo('Estudio')
    p = m.tinta('Fones',None,TECIDO)
    q = acabamento(m,p,leve,'272533')
    curva(p,[(-.113,1.408,.103),(-.136,1.491,.049),(-.12,1.523,-.104),
             (0,1.514,-.152),(.12,1.523,-.104),(.136,1.491,.049),(.113,1.408,.103)],
          .019,4 if leve else 8,'arco')
    for s in (-1,1):
        torno(q,(s*.114,1.405,.119),[(-.023,.052),(.008,.059),(.021,.05)],8 if leve else 16,2,caps=True)
        if not leve:
            torno(p,(s*.114,1.405,.139),[(0,.038),(.013,.032)],12,2,caps=True)
    yield m


def chapeu(m, leve, elite):
    p = m.tinta('Casco costeiro' if elite else 'Quepe da ronda','172a38' if elite else '16364d',TECIDO)
    q = m.tinta('Brasão da maré','93b7c3' if elite else 'f8c974',METAL)
    n = 10 if leve else 18
    if elite:
        perfil(p,[(1.699,0,-.017,.111,.139),(1.759,0,-.023,.107,.143),
                  (1.805,0,-.027,.083,.097),(1.835,0,-.027,.041,.046)],n,.94,'casco')
        for s in (-1,1):
            bloco(p,(s*.091,1.689,-.037),(.037,.127,.11),.55)
            if not leve:
                curva(q,[(s*.104,1.71,.042),(s*.089,1.784,.034),(s*.043,1.829,-.006)],
                      .005,5)
                bloco(q,(s*.11,1.69,-.032),(.009,.038,.067))
    else:
        perfil(p,[(1.7,0,-.014,.099,.127),(1.734,0,-.014,.105,.131),
                  (1.781,0,.004,.128,.144),(1.81,0,.002,.113,.127),
                  (1.822,0,-.002,.086,.094)],n,.85,'quepe')
        perfil(q,[(1.722,0,-.014,.106,.134),(1.735,0,-.014,.109,.137)],n,.85,caps=False)
    casco(p,[(.044,0,1.725,.103,.008),(.131,0,1.718,.09,.009),
             (.174 if elite else .197,0,1.703,.054,.006)],8 if leve else 12,.62,'pala')
    z = .122 if elite else .151
    painel(q,[(-.023,1.789,z),(.023,1.789,z),(.02,1.763,z),(0,1.746,z),(-.02,1.763,z)],(0,0,1),.025)
    if not leve:
        curva(p,[(-.014,1.774,z+.002),(.002,1.765,z+.002),(.016,1.779,z+.002)],.004,5)


def ronda(leve):
    for elite in (False,True):
        m = Modelo('Casco' if elite else 'Quepe')
        chapeu(m,leve,elite)
        yield m
        m = Modelo('RondaEspecial' if elite else 'RondaLocal')
        p = m.tinta('Túnica da ronda',None,TECIDO)
        q = m.tinta('Divisas','97c4c9' if elite else 'fbe2a7',TECIDO)
        r = p if leve else m.tinta('Aplique','101c2a',COURO)
        colete(p,leve,True,elite)
        if elite:
            gola(r,leve,True)
        else:
            for s in (-1,1):
                painel(r,[(s*.051,1.516,.074),(s*.13,1.468,.12),
                          (s*.058,1.395,.159)],(0,.4,1),.018)
        # Listel traseiro seguindo o volume, divisas e emblema em baixo-relevo.
        curva(q,[(-.167,1.36,-.115),(-.102,1.36,-.158),(0,1.36,-.174),
                 (.102,1.36,-.158),(.167,1.36,-.115)],.019,4 if leve else 7)
        painel(q,[(.033,1.391,.169),(.097,1.391,.161),(.09,1.356,.161),
                  (.063,1.336,.172),(.042,1.356,.173)],(0,0,1),.018)
        for s in (-1,1):
            bolso(r,s*.076,1.17 if elite else 1.204,.143,leve)
            if not leve:
                curva(r,[(s*.099,1.388,.149),(s*.12,1.467,.118),
                         (s*.134,1.532,-.041),(s*.112,1.464,-.136),
                         (s*.097,1.395,-.153)],.018,6)
                for i in range(2 if elite else 1):
                    bloco(q,(s*.127,1.531,-.025+i*.025),(.046,.011,.014),.3)
        bloco(r,(-.074,1.369,.16),(.066,.127,.042),.31)
        bloco(q,(-.073,1.392,.183),(.041,.018,.011))
        if not leve:
            for i in range(3):
                bloco(q,(-.073,1.36-.011*i,.183),(.032,.005,.004))
            for h in (1.067,1.085):
                perfil(r,[(h,0,-.004,.196,.161),(h+.015,0,-.004,.196,.161)],16,.8,caps=False)
            bloco(q,(0,1.085,.161),(.063,.039,.016))
        yield m


def bastidores(leve):
    # Figurantes especiais: os rostos e os rigs da campanha não são trocados.
    m = Modelo('Diretoria')
    p = m.tinta('Paletó cruzado',None,TECIDO)
    q = m.tinta('Lapelas de seda','465e72',TECIDO)
    r = q if leve else m.tinta('Alfinete de maré','ecbb62',METAL)
    colete(p,leve,True,True)
    for s in (-1,1):
        painel(q,[(s*.084,1.519,.094),(s*.157,1.461,.132),(s*.116,1.407,.157),
                  (s*.062,1.391,.167)],(0,.15,1),.024)
        # Duas alturas de lapela: a junção não pode passar por dentro do peito.
        painel(q,[(s*.067,1.431,.159),(s*.14,1.405,.153),
                  (s*.072,1.325,.175),(s*.033,1.326,.18)],(0,.02,1),.027)
        painel(q,[(s*.033,1.326,.18),(s*.072,1.325,.175),
                  (s*.002,1.214,.171),(-s*.002,1.276,.176)],(0,.02,1),.024)
        if not leve:
            for i in range(3):
                torno(r,(s*.048,1.082+i*.052,.152),[(0,.010),(.012,.009)],7,2,caps=True)
            bloco(q,(s*.119,1.138,.132),(.091,.028,.017))
    painel(r,[(.085,1.404,.169),(.12,1.422,.161),(.119,1.384,.17)],(0,0,1),.009)
    yield m

    m = Modelo('Marujo')
    p = m.tinta('Colete do cais',None,TECIDO)
    q = m.tinta('Pala de couro','432836',COURO)
    colete(p,leve)
    gola(q,leve)
    for s in (-1,1):
        bolso(q,s*.087,1.248,.139,leve)
        if not leve:
            curva(q,[(s*.096,1.385,.144),(s*.075,1.318,.16),
                     (s*.029,1.207,.154),(s*.018,1.12,.149)],.011,5)
    curva(q,[(-.157,1.395,-.116),(0,1.261,-.167),(.157,1.395,-.116)],.018,4 if leve else 6)
    yield m

    m = Modelo('Faroleiro')
    p = m.tinta('Jaqueta de chuva',None,TECIDO)
    q = m.tinta('Forro de algodão','dd9c69',TECIDO)
    colete(p,leve,True)
    # Capuz recolhido na nuca e debrum claro no zíper.
    perfil(p,[(1.25,0,-.163,.045,.028),(1.348,0,-.168,.153,.057),
              (1.469,0,-.142,.187,.082),(1.524,0,-.129,.117,.049)],
           8 if leve else 16,.8,'capuz')
    curva(q,[(-.147,1.467,-.194),(0,1.416,-.228),(.147,1.467,-.194)],
          .012,4 if leve else 7)
    curva(q,[(0,1.032,.149),(0,1.154,.147),(0,1.349,.167),(0,1.458,.145),
             (.077,1.508,.093)],.009,4 if leve else 7)
    if not leve:
        for s in (-1,1):
            curva(q,[(s*.134,1.21,.106),(s*.085,1.12,.137)],.011,6)
    yield m

    m = Modelo('Estafeta')
    p = m.tinta('Bolsa de entregas',None,COURO)
    q = m.tinta('Cintas','553127',COURO)
    curva(q,[(-.109,1.273,-.151),(.012,1.394,-.17),(.112,1.522,-.048),
             (.12,1.476,.102),(.011,1.34,.156),(-.144,1.129,.092),
             (-.171,1.095,-.032),(-.109,1.273,-.151)],.022,4 if leve else 8)
    casco(p,[(-.284,-.057,1.223,.142,.103),(-.26,-.057,1.223,.171,.134),
             (-.151,-.057,1.223,.176,.136),(-.095,-.057,1.217,.115,.109)],
          8 if leve else 12,.47,'couro')
    bloco(q,(-.057,1.285,-.282),(.29,.089,.023),.33)
    for s in (-1,1):
        bloco(q,(-.057+s*.094,1.203,-.288),(.033,.108,.018))
        if not leve:
            bloco(p,(-.057+s*.094,1.226,-.301),(.052,.031,.014))
    if not leve:
        curva(p,[(-.132,1.317,-.19),(-.115,1.397,-.196),(.014,1.397,-.195),
                 (.02,1.317,-.19)],.013,6)
    yield m

    m = Modelo('Arquivo')
    p = m.tinta('Cardigã',None,TECIDO)
    q = m.tinta('Crachá','fff0d7',TECIDO)
    colete(p,leve,True)
    for s in (-1,1):
        curva(q,[(s*.096,1.508,.066),(s*.085,1.441,.136),(s*.05,1.322,.171),
                 (0,1.24,.166)],.008,4 if leve else 7)
    bloco(q,(0,1.195,.163),(.086,.113,.02),.26)
    bloco(p,(-.013,1.215,.174),(.034,.039,.007))
    if not leve:
        for h in (1.156,1.173):
            bloco(p,(0,h,.174),(.065,.007,.007))
        for s in (-1,1):
            bolso(p,s*.105,1.111,.116,leve)
    yield m

    m = Modelo('Passeio')
    p = m.tinta('Xale de verão',None,TECIDO)
    q = m.tinta('Bordado em viés','ffe7bf',TECIDO)
    perfil(p,[(1.305,-.05,.004,.14,.169),(1.387,-.004,-.002,.224,.17),
              (1.478,0,-.006,.21,.155),(1.518,0,-.023,.124,.136)],
           12 if leve else 18,.82,'xale')
    curva(q,[(-.201,1.375,.073),(-.113,1.325,.158),(-.045,1.324,.177),
             (.041,1.369,.169),(.161,1.454,.114)],.012,4 if leve else 7)
    if not leve:
        for i in range(4):
            x = -.133+i*.033
            curva(q,[(x,1.337,.166),(x-.013,1.295,.152),(x+.004,1.266,.15)],.005,5)
    yield m

    # Olhos do Walker em x=±32 mm, altura 1,652 m. A ponte passa acima do nariz.
    for sol in (True,False):
        m = Modelo('OculosSolar' if sol else 'OculosLeitura')
        p = m.tinta('Acetato','15212f' if sol else '66352c',COURO)
        q = p if leve or not sol else m.tinta('Filete','e9bf80',METAL)
        curva(q,[(-.015,1.66,.101),(0,1.665,.103),(.015,1.66,.101)],.004,4 if leve else 6)
        for s in (-1,1):
            moldura = [(s*.009,1.669,.101),(s*.064,1.672,.082),
                       (s*.071,1.658,.079),(s*.058,1.633,.086),
                       (s*.023,1.631,.099),(s*.009,1.644,.103)]
            if sol: painel(p,moldura,(s*.35,0,1),.008)
            if not sol or not leve:
                curva(q,moldura+[moldura[0]],.003 if sol else .004,4 if leve else 6)
            curva(p,[(s*.065,1.662,.081),(s*.078,1.657,.047),
                     (s*.086,1.655,-.009),(s*.085,1.641,-.026)],.005,4 if leve else 7)
        yield m


def gerar(nome, fabrica):
    for leve in (False,True):
        modelos = list(fabrica(leve))
        pacote = gravar(nome + ('Leve' if leve else ''),*modelos)
        abrir(pacote)


if __name__=='__main__':
    gerar('TrajesRua',rua)
    gerar('Ronda',ronda)
    gerar('Bastidores',bastidores)
