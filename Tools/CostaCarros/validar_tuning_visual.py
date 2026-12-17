"""Prova a projeção dos grafismos e o encaixe dos aros com os Recursos reais.

    python3 -B Tools/CostaCarros/validar_tuning_visual.py

Usa C++ apenas para executar literalmente a função analítica do shader em FP32.
Não substitui a compilação no Unity ou a inspeção de materiais em jogo.
"""
from ctypes import CDLL, c_float, c_int
from io import BytesIO
from math import hypot
from pathlib import Path
import os
import re
from struct import Struct
from subprocess import run
from tempfile import TemporaryDirectory

from album import abrir

ROOT = Path(__file__).resolve().parents[2]
PASTA = ROOT / 'Assets/HarborPrototype/Resources/Harbor'


def funcao_do_shader(pasta):
    texto = (pasta / 'CostaVinilOficina.shader').read_text()
    meio = texto[texto.index('half Borda('):texto.index('half4 Frag(')]
    meio = re.sub(r'(?<=[0-9])h\b', 'f', meio)
    fonte = r'''
#include <algorithm>
#include <cmath>
using std::max;
using std::abs;
using half = float;
struct float3 { float x,y,z; };
using half3 = float3;
struct half4 { half3 c; float a; };
inline float smoothstep(float a,float b,float x) {
    float m=std::clamp((x-a)/(b-a),0.f,1.f);
    return m*m*(3.f-2.f*m);
}
inline half3 lerp(half3 a,half3 b,float t) {
    return half3(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t,a.z+(b.z-a.z)*t);
}
''' + meio + r'''
extern "C" float mascara(float x,float y,float z,int estilo) {
    return Grafismo(float3(x,y,z),estilo,.001f).a;
}
'''
    temporario = TemporaryDirectory()
    d = Path(temporario.name)
    (d / 'vinil.cc').write_text(fonte)
    run([os.environ.get('CXX', 'c++'), '-std=c++20', '-shared', '-fPIC', '-O2',
         str(d / 'vinil.cc'), '-o', str(d / 'vinil.so')], check=True)
    dll = CDLL(str(d / 'vinil.so'))
    mascara = dll.mascara
    mascara.argtypes = (c_float, c_float, c_float, c_int)
    mascara.restype = c_float
    return temporario, mascara


def clv(p):
    f = BytesIO(p.read_bytes())

    def ler(t):
        s = Struct('<' + t)
        return s.unpack(f.read(s.size))

    magic, quantidade = ler('4sH')
    assert magic == b'CLV1'
    for _ in range(quantidade):
        tipo, eixo, x, y, z, v, t = ler('BB3fHI')
        verts = [ler('6h') for _ in range(v)]
        yield tipo, eixo, (x, y, z), verts, ler(str(t) + 'H')
    assert not f.read()


def provar(pasta=PASTA):
    total_modelos = total_paineis = total_amostras = total_aros = 0

    def modelo(nome, paineis, aros, pneus, moto=False):
        nonlocal total_modelos, total_paineis, total_amostras, total_aros
        escala = (.31, 1.24, 1.12) if moto else (1.06, 1.60, 2.22)
        contagem = [0, 0, 0]
        combinacoes = set()
        assert len(paineis) >= (3 if moto else 5), nome
        for _, _, pivo, v, ids in paineis:
            total_paineis += 1
            for i in range(0, len(ids), 3):
                a, b, c = [v[k][:3] for k in ids[i:i+3]]
                for wa, wb, wc in ((1, 1, 1), (3, 1, 1), (1, 3, 1), (1, 1, 3)):
                    posicao = tuple(((a[j] * wa + b[j] * wb + c[j] * wc) /
                                    (1000 * (wa+wb+wc)) + pivo[j]) / escala[j] for j in range(3))
                    flags = []
                    for estilo in range(1, 4):
                        m = mascara(*posicao, estilo)
                        assert 0 <= m <= 1, (nome, estilo, posicao, m)
                        flags.append(m > .5)
                        contagem[estilo - 1] += flags[-1]
                    combinacoes.add(tuple(flags))
                    total_amostras += 1
        assert min(contagem) > 3, (nome, contagem)
        # Cada estilo cobre pontos que ao menos um outro não cobre; os três
        # vestem a lataria sem cobrir o painel completo.
        assert len(combinacoes) >= 4 and (False, False, False) in combinacoes, nome

        assert len(aros) == len(pneus) == 2, nome
        for (_, eixo, centro, verts, _), (_, eixoPneu, _, modeloPneu, _) in zip(aros, pneus):
            assert eixo == eixoPneu, (nome, eixo, eixoPneu)
            ys = [y / 1000 for _, y, *_ in verts]
            zs = [z / 1000 for _, _, z, *_ in verts]
            raio = max(.145, min(.273, max((max(ys)-min(ys))*.5, (max(zs)-min(zs))*.5)))
            # Aro personalizado não aumenta o diâmetro total da roda.
            assert raio < max(hypot(v[1], v[2]) for v in modeloPneu) / 1000
            # A fachada da liga nos carros é igual à do aro original, não desloca o eixo.
            xs = [v[0] / 1000 + (0 if moto else centro[0]) for v in verts]
            if not moto:
                lado = -1 if eixo == 3 else 1
                face = max(lado * v for v in xs)
                assert .09 < face < .17, (nome, face)
            total_aros += 1
        total_modelos += 1

    tmp, mascara = funcao_do_shader(pasta)
    with tmp:
        for p in sorted(pasta.glob('Orla*.bytes')):
            if p.read_bytes()[:4] != b'CLV1' or 'Kombi' in p.stem:
                continue   # Kombi de missão/serviço não recebe tuning.
            pecas = list(clv(p))
            modelo(p.stem, [p for p in pecas if p[0] in (0, 8, 13, 14)],
                   [p for p in pecas if p[0] == 11], [p for p in pecas if p[0] == 10])
        for categoria in ('Cruiser', 'StreetBike', 'Flecha'):
            for perfil in ('', 'Leve'):
                caminho = pasta / f'Atelie{categoria}{perfil}.bytes'
                pecas = [(n, e, p, v, ids) for n, e, _, _, p, v, ids in abrir(caminho.read_bytes())[categoria]]
                modelo(categoria+perfil,
                       [p for p in pecas if p[0] in ('Tank and fairing', 'Deformable front trim', 'Deformable rear trim')],
                       sorted(p for p in pecas if p[0] == 'Alloy rim'),
                       sorted(p for p in pecas if p[0] == 'Tire'), True)
    assert total_modelos >= 42
    print(f'{total_modelos} malhas completas/leves, {total_paineis} chapas, '
          f'{total_amostras*3:,} avaliações do grafismo e {total_aros} encaixes de aro aprovados.')


if __name__ == '__main__':
    import sys
    provar(Path(sys.argv[1]) if len(sys.argv) > 1 else PASTA)
