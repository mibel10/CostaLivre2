"""Corta-ventos, coletes e bolsa da dupla, encaixados no torso de Walker em metros."""
from talha import Modelo, TECIDO, perfil, curva, bloco, painel, torno, gravar, abrir
from elenco_reborn import colete, gola, bolso


def faixa(peca, y, frente, width, z):
    sinal = 1 if frente else -1
    painel(peca, [(-width, y-.021, sinal*(z-.032)), (0,y-.021,sinal*z),
                  (width,y-.021,sinal*(z-.032)), (width,y+.019,sinal*(z-.032)),
                  (0,y+.019,sinal*z), (-width,y+.019,sinal*(z-.032))],
           (0, 0, sinal), .012)


def zigue(peca, pts, leve, r=.009):
    curva(peca, pts, r, 4 if leve else 6)


def formas(leve):
    # Farol: gola alta e faixas largas, legíveis também de costas.
    m = Modelo('Farol')
    p = m.tinta('Lona náutica',None,TECIDO)
    q = p if leve else m.tinta('Pesponto de segurança','f5ddb0',TECIDO)
    colete(p,leve,True)
    gola(p,leve,True)
    for frente in (True,False):
        faixa(q,1.389,frente,.161,.180 if frente else .190)
        faixa(q,1.220,frente,.157,.168 if frente else .172)
    if not leve:
        for lado in (-1,1):
            bolso(p,lado*.100,1.185,.133,leve)
    yield m

    # Viaduto: corte curto de beisebol, ombros arredondados e painel em V.
    m = Modelo('Viaduto')
    p = m.tinta('Sarja da jaqueta colegial',None,TECIDO)
    q = p if leve else m.tinta('Ribana vinho','df9d8c',TECIDO)
    perfil(p,[(1.136,0,-.002,.172,.136),(1.171,0,.001,.193,.151),
              (1.321,0,-.006,.209,.158),(1.423,0,-.011,.217,.154),
              (1.489,0,-.027,.194,.135),(1.529,0,-.030,.115,.103)],
           10 if leve else 18,.74,'bombardeiro')
    perfil(q,[(1.108,0,0,.171,.143),(1.145,0,-.002,.177,.147)],10 if leve else 16,.78)
    for s in (-1,1):
        zigue(q,[(s*.187,1.428,.089),(s*.100,1.387,.151),(0,1.319,.171)],leve,.018)
        zigue(q,[(s*.190,1.425,-.102),(s*.102,1.381,-.166),(0,1.321,-.175)],leve,.016)
    if not leve:
        for y in (1.17,1.22,1.27):
            torno(q,(0,y,.151),[(0,.009),(.016,.011)],7,2,caps=True)
    yield m

    # Maré: frente transpassada alta, gola dupla e aba assimétrica de lona.
    m = Modelo('Mare')
    p = m.tinta('Lona transpassada',None,TECIDO)
    q = p if leve else m.tinta('Gola petróleo','203b46',TECIDO)
    colete(p,leve)
    for s in (-1,1):
        painel(q,[(s*.056,1.524,.082),(s*.147,1.480,.123),(s*.104,1.397,.160),
                  (s*.019,1.308,.178)],(0,.12,1),.019)
    painel(p,[(-.121,1.269,.140),(.103,1.318,.147),(.165,1.156,.119),
              (.009,1.051,.151),(-.118,1.104,.138)],(0,.02,1),.032)
    zigue(q,[(-.157,1.47,-.095),(-.117,1.376,-.145),(.052,1.274,-.167),
             (.153,1.195,-.118)],leve,.020)
    if not leve:
        bolso(q,-.086,1.173,.147,leve)
    yield m

    # Noite: sobretudo atlético sem mangas, ombros quadrados e costas divididas.
    m = Modelo('Noite')
    p = m.tinta('Sarja urbana longa',None,TECIDO)
    q = p if leve else m.tinta('Gomos azul ardósia','52627e',TECIDO)
    perfil(p,[(1.075,0,-.009,.200,.153),(1.135,0,-.008,.174,.141),
              (1.308,0,-.008,.205,.157),(1.412,0,-.012,.222,.162),
              (1.471,0,-.019,.211,.146),(1.525,0,-.030,.106,.102)],
           10 if leve else 18,.66,'sobretudo')
    for s in (-1,1):
        painel(q,[(s*.173,1.289,-.128),(s*.056,1.329,-.179),
                  (s*.058,1.487,-.159),(s*.167,1.465,-.126)],(0,0,-1),.015)
        zigue(q,[(s*.183,1.321,.112),(s*.139,1.393,.151),(s*.112,1.493,.122)],leve,.018)
        if not leve: bolso(q,s*.095,1.146,.143,leve)
    yield m

    # Pessoa 2: anoraque e bolsa diagonal própria, sem interferir na arma e na mochila de saque.
    m = Modelo('Rota')
    p = m.tinta('Anoraque terracota',None,TECIDO)
    q = p if leve else m.tinta('Bolsa de lona e reforços','e7c69c',TECIDO)
    perfil(p,[(1.10,0,-.004,.183,.15),(1.18,0,-.003,.189,.154),
              (1.275,0,-.008,.203,.161),(1.399,0,-.017,.212,.165),
              (1.479,0,-.019,.178,.141),(1.526,0,-.030,.113,.105)],
           10 if leve else 18,.76,'anorak')
    gola(p,leve,True)
    zigue(q,[(-.119,1.207,-.112),(-.086,1.293,-.151),(.096,1.456,-.130),
             (.113,1.534,-.015),(.098,1.478,.108),(-.003,1.330,.167),
             (-.137,1.157,.131)],leve,.021)
    bloco(q,(-.114,1.178,.151),(.161,.154,.077),.30)
    painel(p,[(-.187,1.208,.191),(-.031,1.230,.188),(-.044,1.171,.194),
              (-.167,1.166,.193)],(0,0,1),.012)
    if not leve:
        bloco(p,(-.106,1.183,.199),(.028,.029,.010),.27)
        zigue(q,[(.044,1.411,-.140),(.053,1.345,-.172),(.083,1.265,-.151)],leve,.009)
    yield m


def detalhes():
    # Escalas calibradas para os olhos e a mandíbula de Walker; a malha facial
    # original continua animando e não mudamos o tamanho da cabeça.
    m = Modelo('RiscaPraia')
    p = m.tinta('Armação retangular e lentes','22363e',TECIDO)
    for s in (-1,1):
        aro = [(s*.012,1.670,.105),(s*.061,1.670,.094),(s*.066,1.641,.097),
               (s*.021,1.638,.107)]
        painel(p,aro,(s*.25,0,1),.009)
        curva(p,[(s*.060,1.664,.098),(s*.078,1.661,.064),(s*.083,1.654,-.014)],.005,4)
    curva(p,[(-.022,1.655,.108),(0,1.662,.112),(.022,1.655,.108)],.005,4)
    yield m

    m = Modelo('Cachos')
    p = m.tinta('Barba curta contornada','4a3124',TECIDO)
    painel(p,[(-.034,1.581,.081),(-.025,1.558,.082),(0,1.544,.075),
              (.025,1.558,.082),(.034,1.581,.081),(0,1.566,.094)],(0,-.1,1),.012)
    for s in (-1,1):
        curva(p,[(s*.067,1.608,.050),(s*.051,1.582,.068),(s*.030,1.559,.077)],.006,4)
    yield m

    m = Modelo('Coque')
    p = m.tinta('Brincos de argola','e3ba68',TECIDO)
    for s in (-1,1):
        # Uma argola de perfil, aberta visualmente para não fundir com a orelha.
        curva(p,[(s*.079,1.626,.015),(s*.094,1.617,.016),(s*.097,1.602,.026),
                 (s*.092,1.596,.037),(s*.081,1.606,.042),(s*.079,1.626,.027)],.0035,5)
    yield m

    m = Modelo('Trancas')
    p = m.tinta('Óculos de ponte curva','4c322c',TECIDO)
    for s in (-1,1):
        aro = [(s*.015,1.655,.110),(s*.020,1.668,.109),(s*.054,1.675,.1),
               (s*.069,1.658,.093),(s*.057,1.638,.104),(s*.030,1.638,.111)]
        curva(p,aro+[aro[0]],.0036,4)
        curva(p,[(s*.068,1.660,.096),(s*.082,1.66,.047),(s*.083,1.648,-.012)],.0036,4)
    curva(p,[(-.015,1.655,.110),(0,1.664,.111),(.015,1.655,.110)],.003,4)
    yield m

    m = Modelo('Trilha')
    p = m.tinta('Acetato âmbar e faixa da nuca','bd7d52',TECIDO)
    for s in (-1,1):
        aro = [(s*.014,1.656,.111),(s*.024,1.670,.112),(s*.059,1.674,.099),
               (s*.073,1.660,.088),(s*.059,1.637,.101),(s*.025,1.639,.111)]
        curva(p,aro+[aro[0]],.0045,5)
        curva(p,[(s*.070,1.661,.096),(s*.083,1.654,.038),(s*.082,1.645,-.016)],.0045,4)
    curva(p,[(-.016,1.657,.109),(0,1.663,.117),(.016,1.657,.109)],.004,4)
    yield m


def gerar():
    for leve in (False,True):
        pacote = gravar('ElencoJogavel' + ('Leve' if leve else ''), *formas(leve))
        abrir(pacote)
    abrir(gravar('RostosJogaveis', *detalhes()))


if __name__ == '__main__':
    gerar()
