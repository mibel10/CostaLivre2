"""Valida peças distribuídas e sua reprodução sem gravar arquivos ou iniciar o Unity.

    python3 -B Tools/CostaCarros/validar_marina.py
"""
from math import hypot, isclose
from struct import pack

from album import OUT, ORIGEM, abrir, add, mul, normalizar
from marina import helico, lancha, maca, moto, salva, viatura
import feirao
import palco
from talha import Colecao


def malha(grupo, modelos):
    caminho = OUT / ('Atelie' + grupo + '.bytes')
    dados = caminho.read_bytes()
    assert caminho.with_suffix('.bytes.meta').is_file()
    assert len(dados) < 300 * 1024, grupo
    pronto = abrir(dados)  # CLM2, índices, normais e área UV nos bytes reais
    esperado = pack('<4sH', b'CLM2', len(modelos)) + b''.join(m.pacote() for m in modelos)
    assert dados == esperado, (grupo, 'regenerar com atelie.py')
    return pronto


def limites(pecas):
    pontos = (add(mul(v[:3], .001), p[4]) for p in pecas for v in p[5])
    return tuple((round(min(eixo), 4), round(max(eixo), 4)) for eixo in zip(*pontos))


def eixos_moto(nome, pecas):
    distancia = .91 if nome == 'Cruiser' else .86 if nome == 'Flecha' else .83
    assert {p[1] for p in pecas} == {0, 1, 2, 3}
    for eixo in (1, 2):
        roda = [p for p in pecas if p[1] == eixo]
        assert sorted(p[0] for p in roda) == ['Alloy rim', 'Brake rotor', 'Tire']
        for parte, _, _, _, pivo, verts, _ in roda:
            alvo = (0, .34, -distancia if eixo == 1 else distancia)
            assert all(isclose(x, y, abs_tol=.0001) for x, y in zip(pivo, alvo))
            # Inclui todas as rotações possíveis da roda em torno do eixo X.
            raio = max(hypot(v[1], v[2]) / 1000 for v in verts)
            assert raio <= .3401 and (parte != 'Tire' or raio > .338)
    for nome_peca in ('Deformable front trim', 'Deformable rear trim', 'Headlamp', 'Tail lamp'):
        assert sum(p[0] == nome_peca and p[1] == 0 for p in pecas) == 1
    assert sum(p[0] == 'Handlebar' and p[1] == 3 for p in pecas) == 1
    assert sum(p[0] == 'Mirror' and p[1] == 3 for p in pecas) == 2


def verificar():
    # Limites da montagem, em metros, incluindo espelhos, estribos e sinais.
    caixas = {
        'Cruiser': (.4, 0, 1.33, 1.251),
        'StreetBike': (.4, 0, 1.28, 1.171),
        'Flecha': (.4, 0, 1.28, 1.22),
        'Patrulha': (1.07, 0, 1.50, 2.23),
        'Forte': (1, 0, 1.50, 2.25),
        'Resgate': (1.03, 0, 2.09, 2.305),
        'Maca': (.33, -.425, .145, 1.01),
        'Gaivota': (3.73, -1.12, 1.4, 5.52),
    }
    base = {}
    for leve in (False, True):
        sufixo = 'Leve' if leve else ''
        for grupo, modelos in (
            ('Socorro', [viatura(False, leve), viatura(True, leve), salva(leve), maca(leve)]),
            ('Baia', [lancha(leve), helico(leve)]),
            ('StreetBike', [moto(False, leve)]),
            ('Cruiser', [moto(True, leve)]),
            ('Flecha', [moto(False, leve, 'Flecha')]),
        ):
            for nome, pecas in malha(grupo + sufixo, modelos).items():
                if nome not in caixas:
                    continue
                (x0,x1),(y0,y1),(z0,z1) = limites(pecas)
                largura, fundo, teto, comprimento = caixas[nome]
                assert -largura <= x0 < x1 <= largura, nome
                assert fundo <= y0 < y1 <= teto, nome
                assert -comprimento <= z0 < z1 <= comprimento, nome
                if fundo == 0 and nome != 'Resgate':
                    assert y0 < .01, (nome, 'fora do chão')
                if nome in ('Cruiser', 'StreetBike', 'Flecha'):
                    eixos_moto(nome, pecas)
                elif nome == 'Gaivota':
                    rotor = [p for p in pecas if p[1] == 4]
                    assert len(rotor) == 1 and rotor[0][0] == 'Main rotor'
                    assert tuple(round(v, 4) for v in rotor[0][4]) == (0, .95, 0)
                else:
                    assert all(p[1] == 0 and p[4] == ORIGEM for p in pecas)
                tris = sum(len(p[-1])//3 for p in pecas)
                encaixe = {(p[0], p[1], p[2], p[4]) for p in pecas}
                if leve:
                    original, total, pontos = base[nome]
                    assert tris < total and pontos == encaixe
                    assert all(abs(a - b) < .015 for A,B in zip(original,limites(pecas)) for a,b in zip(A,B))
                else:
                    base[nome] = limites(pecas), tris, encaixe
                print(nome + sufixo, tris, 'triângulos;', len(pecas), 'grupos;', limites(pecas))
    assert base.keys() == caixas.keys()

    colecao = Colecao()
    feirao.gerar(colecao)
    palco.gerar(colecao)
    for p, tamanho in colecao.moldes:
        normalizar(p, tamanho)
    for grupo, nome in (('CidadeEletronicos', 'Pasta'), ('CidadePalco', 'AvisoDoCais')):
        pecas = malha(grupo, colecao.catalogo[grupo])[nome]
        assert len(pecas) == 1 and pecas[0][4] == ORIGEM
        assert limites(pecas) == ((-.5,.5),)*3
        print(nome, len(pecas[0][-1])//3, 'triângulos; molde unitário')

    chamadas = {
        'HarborBlockout.Atelie': ('"SocorroLeve"', '"Socorro"', '"Cruiser"', '"StreetBike"'),
        'CostaPoliceSystem': ('ExporSocorro(car.transform', '"Forte" : "Patrulha"', '"Gaivota"'),
        'CostaTrafficResgate': ('ExporSocorro(ambulancia.Root, "Resgate"', 'ExporSocorro(maca, "Maca"'),
        'HarborBlockout.Talha': ('"CidadeEletronicos", "Pasta"', '"CidadePalco", "AvisoDoCais"'),
        'HarborRunNoiteDaOrla': ('"Rádio de emergência"',),
        'CostaInvestigacao': ('"Maleta de evidências"',),
    }
    for arquivo, buscas in chamadas.items():
        codigo = (OUT.parents[1] / (arquivo + '.cs')).read_text(encoding='utf-8-sig')
        for busca in buscas:
            assert busca in codigo, (arquivo, busca)
    print('Kits idênticos aos geradores, encaixes e referências estáticas válidos. Sem Play Mode.')


if __name__ == '__main__':
    verificar()
