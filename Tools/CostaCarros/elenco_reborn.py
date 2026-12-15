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


def gerar(nome, fabrica):
    for leve in (False,True):
        modelos = list(fabrica(leve))
        pacote = gravar(nome + ('Leve' if leve else ''),*modelos)
        abrir(pacote)


if __name__=='__main__':
    gerar('TrajesRua',rua)
