"""Regressão de encaixe dos módulos de CidadeCalado. Python 3, sem Unity."""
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
    for (nome, forma, regra), (grupo, modelo) in c.padroes.items():
        if grupo not in dados:
            continue
        peca, = dados[grupo][modelo]
        assert not peca[1] and not peca[3][3] and not any(peca[4]), (nome, regra)
        y = 1000 if forma in ('Capsule', 'Cylinder') else 500
        assert caixa([peca]) == ((-500, 500), (-y, y), (-500, 500)), (grupo, modelo)
    return dados


def caixa(pecas):
    pontos = [v[:3] for p in pecas for v in p[-2]]
    return tuple((min(eixo), max(eixo)) for eixo in zip(*pontos))


def validar():
    grupos = reproduzir('CidadeCalado', 'CidadeFerragens')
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
