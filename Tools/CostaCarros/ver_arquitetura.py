"""Regressão de encaixe das fachadas e do mobiliário. Python 3, sem Unity."""
import json
import struct
from album import OUT, abrir, normalizar
from talha import Colecao
import fachadas
import interiores


def reproduzir(*grupos):
    # Mesmo serializador de atelie.py; não grava álbuns nem o seletor.
    c = Colecao()
    interiores.gerar(c)
    fachadas.gerar(c)
    for p, tamanho in c.moldes:
        normalizar(p, tamanho)
    dados = {}
    for grupo in grupos:
        modelos = c.catalogo[grupo]
        arquivo = OUT / ('Atelie' + grupo + '.bytes')
        pacote = arquivo.read_bytes()
        assert len(pacote) < 300 * 1024
        assert pacote == struct.pack('<4sH', b'CLM2', len(modelos)) + b''.join(m.pacote() for m in modelos), arquivo
        dados[grupo] = abrir(pacote)
    # Todos os moldes de Part/Box preservam o AABB do primitivo, pivô
    # zero e material por instância; não vale transformar um móvel em kit.
    seletor = (OUT.parents[1] / 'HarborBlockout.Talha.cs').read_text(encoding='utf-8')
    for (nome, forma, regra), (grupo, modelo) in c.padroes.items():
        if grupo not in dados:
            continue
        rotulo = json.dumps(nome, ensure_ascii=False)
        caso = f'case {rotulo} when forma == PrimitiveType.{forma}' + (' && '+regra if regra else '') + ':'
        assert seletor.count(caso) == 1, caso
        retorno = seletor.split(caso,1)[1].split('return ',1)[1].split(';',1)[0]
        assert retorno == f'MalhaDoAtelie("{grupo}", "{modelo}")', caso
        peca, = dados[grupo][modelo]
        assert not peca[1] and not peca[3][3] and not any(peca[4]), (nome, regra)
        y = 1000 if forma in ('Capsule', 'Cylinder') else 500
        assert caixa([peca]) == ((-500, 500), (-y, y), (-500, 500)), (grupo, modelo)
    return dados


def caixa(pecas):
    pontos = [v[:3] for p in pecas for v in p[-2]]
    return tuple((min(eixo), max(eixo)) for eixo in zip(*pontos))


def validar_mobiliario(grupos):
    sala = grupos['CidadeMobiliario']
    # As rodas são o anel mais baixo de cada quadrante da armação.
    # Em escala real, o diâmetro vertical e o longitudinal devem coincidir.
    vertices = sala['Rodizio'][0][-2]
    for s in (-1,1):
        for t in (-1,1):
            cubo = [v for v in vertices if v[0]*s > 300 and v[2]*t > 400 and v[1] < 0]
            eixos = {v[0] for v in cubo if v[1] == -500}
            assert len(eixos) == 2
            aro = [v for v in cubo if v[0] in eixos]
            diametro_y = (max(v[1] for v in aro) - min(v[1] for v in aro)) * .354
            diametro_z = (max(v[2] for v in aro) - min(v[2] for v in aro)) * 1.74
            assert 119 < diametro_y < 131 and abs(diametro_y - diametro_z) < 2
    # Folgas da cama montada, no espaço de FurnitureAt. A borda dos
    # travesseiros não cruza o painel nem ultrapassa a lateral do colchão.
    def limites(nome, pos, escala):
        return tuple((x+a*.001*s, x+b*.001*s) for x,s,(a,b) in zip(pos,escala,caixa(sala[nome])))
    cama = limites('Colchao', (0,.57,0), (1.25,.15,1.82))
    encosto = limites('Cabeceira', (0,.7,.89), (1.29,.7,.13))
    esquerdo, direito = [limites('Travesseiro', (s*.276,.694,.576), (.519,.108,.332)) for s in (-1,1)]
    assert esquerdo[0][1] < direito[0][0]
    for almofada in (esquerdo, direito):
        assert cama[0][0] < almofada[0][0] < almofada[0][1] < cama[0][1]
        assert cama[1][1] - .01 < almofada[1][0] <= cama[1][1]
        assert cama[2][0] < almofada[2][0] < almofada[2][1] < encosto[2][0]
    # O armário não pode flutuar, invadir a bandeja ou descer as prateleiras.
    aereo = grupos['CidadeLoja']['ArmarioAereo'][0][-2]
    apoio = [(1.4075 + y*.001015, .26 + z*.00036) for _, y, z, *_ in aereo]
    assert .89 <= min(y for y, z in apoio) <= .91
    assert min(z for y, z in apoio if y < 1.18) > .04 + .31/2
    assert abs(min(y for y, z in apoio if z < .10) - 1.185) < .002
    assert abs(max(y for y, z in apoio) - 1.915) < .002
    print('Armário, cama detalhada e quatro rodízios: dimensões e folgas em escala verificadas.')


def validar():
    grupos = reproduzir('CidadeCalado', 'CidadeFerragens', 'CidadeMobiliario', 'CidadeLoja')
    validar_mobiliario(grupos)
    modelos = grupos['CidadeCalado']
    for nome in ('BriseDeSal', 'CobogoDaMare', 'VelasDoPorto', 'CoroaDaBaia'):
        tris = []
        for sufixo in ('', 'Leve'):
            pecas = modelos[nome+sufixo]
            assert len(pecas) <= 3
            assert all(not p[1] and not any(p[4]) and p[3][3] == 255 and p[2] == 0 for p in pecas)
            tris.append(sum(len(p[-1]) // 3 for p in pecas))
            (x0,x1), (y0,y1), (z0,z1) = caixa(pecas)  # mm
            assert x0 == -500 and x1 == 500
            if nome == 'BriseDeSal':
                # Vidro superior de Venue: começa 10 cm para dentro da face.
                assert z0 >= -550 and 0 <= z1 < 100 and -200 <= y0 < y1 < 180
            elif nome == 'CobogoDaMare':
                assert 3680+y0 > 3300 and 3680+y1 < 4040 and z0 > -300 and 0 <= z1 < 60
                for largura in (14.5, 16, 18, 19, 23, 25, 27, 28):
                    espaco = (largura - 10) / 2
                    centro = (10 + espaco) / 2
                    escala = min(4.2, espaco - .48)
                    assert 5.23 <= centro + x0*.001*escala < centro + x1*.001*escala < largura/2 - .23
            else:
                # Fundo mínimo 9 m; base no beiral, à frente da telha
                # de DetalharQuadra que começa a 0,24 * fundo - 1,42.
                assert y0 == 0 and y1 <= 1000 and z0 + 94 > -160 and z1 + 94 < 740
        assert tris[1] < tris[0] <= 320
        print(nome, 'triângulos detalhado/leve:', *tris)


if __name__ == '__main__':
    validar()
