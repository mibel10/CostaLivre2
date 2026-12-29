"""Regressão de encaixe das fachadas, mobiliário e docas. Python 3, sem Unity."""
import json
import re
from collections import Counter
import struct
from album import OUT, abrir, normalizar, cross, dot, sub
from talha import Colecao
import fachadas
import interiores
import rua
import boteco


def reproduzir(*grupos):
    # Mesmo serializador de atelie.py; não grava álbuns nem o seletor.
    c = Colecao()
    interiores.gerar(c)
    fachadas.gerar(c)
    rua.gerar(c)
    boteco.gerar(c)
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


def validar_doca(doca):
    # abrir() já valida normais e UVs de cada triângulo. Verificar também o
    # fechamento das chapas após soldar posições nas costuras de normal/UV.
    v, ids = doca['Container'][0][-2:]
    assert len(v) <= 1272 and len(ids) <= 720 * 3
    arestas = Counter()
    volume = 0
    faces_laterais = Counter()

    def det_uv(uvs):
        (u, w), (a, b), (c, d) = uvs
        return (a-u)*(d-w) - (b-w)*(c-u)

    for i, j, k in zip(*[iter(ids)]*3):
        vs = [v[t] for t in (i, j, k)]
        a, b, c = [q[:3] for q in vs]
        normal = cross(sub(b,a), sub(c,a))
        eixo = max(range(3), key=lambda e: abs(normal[e]))
        anterior = [(p[(eixo+1)%3], p[(eixo+2)%3]) for p in vs]
        uvs = [q[6:] for q in vs]
        if eixo == 0 and all(abs(x) >= 479 and abs(z) <= 482 for x, _, z in (a, b, c)):
            # 16 nervuras do Steel vezes 3 repetições U; uma dobra a cada
            # 82 unidades. A resolução de 1/1000 UV admite erro de 0,024 ciclo.
            # O produto positivo preserva o sinal da base tangente nos dois lados.
            assert det_uv(anterior)*det_uv(uvs) > 0
            for (_, y, z, *_), (u, w) in zip(vs, uvs):
                assert w == -y and abs((u-14)*.048 - z/82) <= .02401
            faces_laterais[1 if normal[0] > 0 else -1] += 1
        else:
            assert uvs == anterior

        arestas.update(((a,b), (b,c), (c,a)))
        volume += dot(a, cross(b, c))
    assert volume > 0 and all(n == 1 and arestas[b,a] == 1 for (a,b), n in arestas.items())
    assert faces_laterais == {-1: 90, 1: 90}
    # As onze dobras devem virar com a chapa nos dois ombros.
    for lado in (-1, 1):
        vales = set()
        for x,y,z,nx,ny,nz,u,w in v:
            if lado*x < 470 or abs(z) > 450:
                continue
            if ny > 0:
                assert (u,w) == (z,x)
                if y < 495:
                    vales.add(z)
        assert len(vales) == 22

    # Ler a transformação usada pelo jogo, não uma cópia da posição ideal.
    fonte = (OUT.parents[1] / 'HarborBlockout.cs').read_text(encoding='utf-8')
    def argumentos(nome):
        return fonte.split('Box("' + nome + '",', 1)[1].split(');', 1)[0]

    def medidas(nome):
        return [float(x) for x in re.findall(r'(-?[0-9]*[.]?[0-9]+)f', argumentos(nome))]

    assert re.search(r'"Steel",\s*new\(3,\s*1\.6f\)', argumentos('Shipping container'))
    centro, largura, altura, fundo = medidas('Shipping container')[:4]
    bx, by, bz, dx, dy, dz = medidas('Door locking bar')
    # Os dois anéis de cada tranca encostam de 1 a 7 mm no suporte.
    aneis = {(x,y,z) for x,y,z,*_ in doca['Trava'][0][-2] if z > 450}
    assert len(aneis) == 4
    for lado in (-1, 1):
        for x,y,z in aneis:
            px, py, pz = lado*bx*1000+x*dx, (by-centro)*1000+y*dy, bz*1000+z*dz
            apoio = {(a*largura, b*altura) for a,b,c,*_ in v
                     if lado*a > 0 and b*py > 0 and 1 < pz-c*fundo < 7}
            assert len(apoio) == 4, (lado, y, 'tranca sem apoio na porta')
            xs, ys = zip(*apoio)
            assert len(set(xs)) == len(set(ys)) == 2
            assert min(xs) < px < max(xs) and min(ys) < py < max(ys)
    print('Contêiner: dobras, UVs e trancas aprovadas;', len(v), 'vértices e', len(ids)//3, 'triângulos.')


def validar_naufragio(doca):
    v, ids = doca['CascoPartido'][0][-2:]
    assert len(v) <= 636 and len(ids) <= 312*3
    pontos = [q[:3] for q in v]
    faces = [tuple(pontos[k] for k in t) for t in zip(*[iter(ids)]*3)]
    arestas = Counter()
    for a, b, c in faces:
        arestas.update(((a,b), (b,c), (c,a)))
    assert all(n == 1 and arestas[b,a] == 1 for (a,b), n in arestas.items())

    # A casca tem espessura e interior descoberto nas extremidades. A
    # posição do baú é fixa na missão; nenhuma alteração nos pontos de ação.
    def altura_em(x, z):
        alturas = []
        for a, b, c in faces:
            ab, ac = sub(b,a), sub(c,a)
            det = ab[0]*ac[2] - ab[2]*ac[0]
            if det >= 0:
                continue
            dx, dz = x-a[0], z-a[2]
            u = (dx*ac[2] - dz*ac[0])/det
            w = (ab[0]*dz - ab[2]*dx)/det
            if u >= -1e-6 and w >= -1e-6 and u+w <= 1+1e-6:
                alturas.append(a[1]+u*ab[1]+w*ac[1])
        return max(alturas)

    assert max(altura_em(x,z) for x in (-120,0,120) for z in (-320,320)) < -160
    fonte = (OUT.parents[1] / 'CostaNaufragio.cs').read_text(encoding='utf-8')
    def medidas(nome):
        args = fonte.split('Box("' + nome + '",', 1)[1].split(');', 1)[0]
        assert 'bake: false' in args and 'true' not in args
        return [float(x) for x in re.findall(r'(-?[0-9]*[.]?[0-9]+)f', args)][:4]

    centro, largura, altura, comprimento = medidas('Casco naufragado')
    baul_x, baul_y, baul_z = medidas('Caixa de lembranças')[:3]
    base = -baul_y/2
    # A travessa do meio toca a base; as externas a apoiam perto das pontas.
    for xm in (-baul_x*.42, 0, baul_x*.42):
        for zm in (-baul_z*.43, 0, baul_z*.43):
            nivel = centro + altura*.001*altura_em(xm/largura*1000, zm/comprimento*1000)
            assert -.002 < nivel-base < .015
    print('Casco aberto e três travessas conferidos em escala;', len(v), 'vértices e', len(ids)//3, 'triângulos.')


def validar_placa_de_vertice(saloes):
    peca, = saloes['PlacaCorridaNoturna']
    assert peca[1] == peca[2] == peca[3][3] == 0 and not any(peca[4])
    assert caixa([peca]) == ((-500,500),)*3
    v, ids = peca[-2:]
    assert len(v) <= 112 and len(ids) <= 60*3
    arestas = Counter()
    volume = 0
    for i, j, k in zip(*[iter(ids)]*3):
        a,b,c = [v[t][:3] for t in (i,j,k)]
        volume += dot(a,cross(b,c))
        arestas.update(((a,b), (b,c), (c,a)))
    assert volume > 0 and all(n == 1 and arestas[b,a] == 1 for (a,b), n in arestas.items())

    fonte = (OUT.parents[1] / 'CostaWorldInteractive.cs').read_text(encoding='utf-8')
    assert fonte.count('placaDeVertice: true') == 1
    assert re.search(r'OnInteract = onStartStreetRace\s*}, placaDeVertice: true\);', fonte)
    quiosque = fonte.split('private void BuildRaceKiosk(', 1)[1].split('internal static bool IsOpen', 1)[0]
    def numeros(padrao):
        trecho = re.search(padrao, quiosque)
        assert trecho is not None
        return [float(n) for n in re.findall(r'(-?[0-9]*[.]?[0-9]+)f', trecho.group(1))]
    cx, cy, cz = numeros(r'Vector3 chapa = pos \+ new Vector3\((.*?)\)')
    dx, dy, dz = numeros(r'Vector3 medida = new\((.*?)\)')
    lx, ly, lz = numeros(r'art.Sign\(title, pos \+ new Vector3\((.*?)\)')
    assert (lx, ly) == (cx, cy)
    # O bordo e o plano das letras nunca se cruzam nas câmeras laterais.
    assert .02 < cz-dz/2-lz < .04 and 3.4 <= dx <= 3.5 and cy-dy/2 > 2.8

    # Testar a conexão com a malha original, não com a caixa de colisão.
    poste, = saloes['ArcoDeCorrida']
    pv, pi = poste[-2:]
    px, py, pz = numeros(r'art.Box\(title \+ " arch", pos \+ new Vector3\((.*?)\)')
    wx, wy, wz = numeros(r'art.Box\(title \+ " arch", .*?\), new Vector3\((.*?)\)')
    def toca_poste(y):
        frente = []
        for i, j, k in zip(*[iter(pi)]*3):
            pontos = [(px + pv[t][0]*wx*.001, py + pv[t][1]*wy*.001,
                       pz + pv[t][2]*wz*.001) for t in (i,j,k)]
            a,b,c = pontos
            ab, ac = sub(b,a), sub(c,a)
            det = ab[0]*ac[1] - ab[1]*ac[0]
            if det >= 0:
                continue
            u = ((cx-a[0])*ac[1] - (y-a[1])*ac[0])/det
            w = (ab[0]*(y-a[1]) - ab[1]*(cx-a[0]))/det
            if u >= -1e-6 and w >= -1e-6 and u+w <= 1+1e-6:
                frente.append(a[2]+u*ab[2]+w*ac[2])
        assert frente and cz+dz/2-min(frente) > .025
    toca_poste(cy)
    toca_poste(cy+.12)
    assert 'art.BatchDecoration(chapa, medida, marinho);' in quiosque
    print('Vértice: placa opaca presa ao poste, separada do texto;', len(v), 'vértices e', len(ids)//3,'triângulos.')


def validar():
    grupos = reproduzir('CidadeCalado', 'CidadeFerragens', 'CidadeMobiliario', 'CidadeLoja', 'CidadeDoca', 'CidadeSaloes')
    validar_doca(grupos['CidadeDoca'])
    validar_naufragio(grupos['CidadeDoca'])
    validar_placa_de_vertice(grupos['CidadeSaloes'])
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
