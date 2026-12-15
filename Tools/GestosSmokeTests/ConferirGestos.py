"""Exportar e conferir o alcance das poses sem marcador e do alvo de teste.
dotnet run --project Tools/GestosSmokeTests -- --walker /tmp/palmas.csv
blender -b -t 1 --factory-startup --python-exit-code 1 -P Tools/GestosSmokeTests/ConferirGestos.py -- /tmp/palmas.csv
Não avalia a malha, o polo IK nem a combinação real de camadas no Player.
"""
import csv
import math
from pathlib import Path
import runpy
import sys

from mathutils import Matrix, Quaternion, Vector


tools = Path(__file__).resolve().parents[1]
dados = runpy.run_path(str(tools / 'CostaPersonagens/VerificarPassadaReborn.py'))
amostra, ler = dados["amostra"], dados["ler"]
local = dados["local"]
walker, _ = dados["rig"]("Walker.fbx")
mundo = {b.name: (walker.matrix_world @ b.matrix_local).translation for b in walker.data.bones}
for arquivo in ('ProtagonistaCalado.fbx', 'ProtagonistaDio.fbx'):
    modelo, _ = dados["rig"](arquivo)
    for b in modelo.data.bones:
        transform = modelo.matrix_world @ b.matrix_local
        assert (mundo[b.name] - transform.translation).length < .0001, (arquivo, b.name, mundo[b.name], transform.translation)

# Coordenadas do clipe exportado (Blender) para o espaço local do avatar.
def tronco(rotacoes, centro, ciclo, lado):
    x, y, z = amostra(centro, ciclo)
    pos = Vector((-100 * x, 100 * y, 100 * z))
    q = Quaternion((1, 0, 0, 0))
    cadeia = {}
    for osso in ['hips', 'spine', 'spine1', 'chest', 'shoulder' + lado, 'upperarm' + lado]:
        if osso != 'hips':
            pos = pos + q @ local[osso]
        x, y, z, w = amostra(rotacoes[osso], ciclo)
        q = q @ Quaternion((w, x, -y, -z)).normalized()
        cadeia[osso] = Vector((-pos.x, pos.z, -pos.y))
    return cadeia['spine'], cadeia['chest'], cadeia['upperarm' + lado]


with open(sys.argv[sys.argv.index('--') + 1], encoding='utf-8', newline='') as f:
    poses = []
    for gesto, *valores in csv.reader(f):
        vigor, tempo, lado, marcador, inclinar, girar, x, y, z, dedos = map(float, valores)
        punho = Vector((x, y, z)) - .078 * Vector((0, dedos, 1)).normalized()
        flexao = Matrix.Rotation(math.radians(inclinar), 3, 'X')
        giro = Matrix.Rotation(math.radians(girar * lado), 3, 'Y')
        poses.append((gesto, vigor, tempo, lado, marcador, punho, flexao, giro))
assert {p[0] for p in poses} == {'alcance', 'coleta', 'porta'}
assert {p[1] for p in poses} == {0, .5, 1} and {p[3] for p in poses} == {-1, 1}
assert {p[4] for p in poses} == {0, 1}

total = 0
falhas = {}
for nome in dados['ciclos']:
    clipe = (dados['pasta'] / ('Reborn' + nome + '.anim')).read_text()
    rotacoes = {k.split('/')[-1]: v for k, v in ler(clipe, 'Rotation').items()}
    centro = ler(clipe, 'Position')['skeleton/hips']
    for lado, suf in [(-1, '_L'), (1, '_R')]:
        a = local['forearm' + suf].length
        b = local['hand' + suf].length
        for n in range(24):
            coluna, peito, ombro = tronco(rotacoes, centro, n / 24, suf)
            assert ombro.x * lado > 0
            for gesto, vigor, tempo, sinal, marcador, punho, flexao, giro in poses:
                if sinal != lado:
                    continue
                total += 1
                pivo = coluna if gesto == 'coleta' else peito
                peitoral = pivo + flexao @ (peito - pivo)
                articulacao = peitoral + giro @ (flexao @ (ombro - peito))
                distancia = (articulacao - punho).length
                assert math.isfinite(distancia)
                erro = max(0, distancia - (a + b - .005), abs(a - b) + .005 - distancia)
                if erro > .001:
                    chave = (nome, gesto, marcador)
                    qtd, maior = falhas.get(chave, (0, 0))
                    falhas[chave] = (qtd + 1, max(maior, round(erro * 1000, 1)))
print(total, 'distâncias geométricas nos 8 clipes do Walker. Fora do alcance (casos, máximo em mm):', falhas)
assert not falhas
