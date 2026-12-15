"""Exportar --alvos /tmp/postura.csv com PosturaBaixaSmokeTests e executar:
blender -b -t 1 --python-exit-code 1 -P Tools/PosturaBaixaSmokeTests/VerificarPostura.py -- /tmp/postura.csv
Confere alcance e articulações centrais com o FBX, não renderização nem colisões de malha no Player.
"""
import csv
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector, Matrix

raiz = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
with Path(sys.argv[sys.argv.index('--') + 1]).open() as arquivo:
    dados = [tuple(map(float, linha)) for linha in csv.reader(arquivo)]
lombar, dorsal, peito, cabeca, abertura, abrir, braco, flexao = dados.pop(0)
assert len(dados) == 17 * 96


def girar(angulo):
    return Matrix.Rotation(math.radians(angulo), 3, 'X')


# Envelope aproximado da porção superior das três malhas em bind pose,
# não uma certificação de colisão de cada acessório e tipo de penteado.
topo = 0.
for nome in ('ProtagonistaCalado', 'ProtagonistaDio', 'Walker'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(raiz / (nome + '.fbx')), use_anim=nome == 'Walker')
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    base = rig.matrix_world @ rig.data.bones['head'].head_local
    rot = girar(lombar + dorsal + peito + cabeca)
    pontos = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == 'MESH' for v in o.data.vertices]
    topo = max(topo, max((rot @ (p - base)).z for p in pontos if p.z > base.z + .1))


acoes = {a.name.split('|')[-1]: a for a in bpy.data.actions}
cena = bpy.context.scene


def origem(nome):
    p = rig.matrix_world @ rig.pose.bones[nome].head
    return Vector((-p.x, p.z, -p.y))


def joelho(coxa, canela, pe, alvo, lado):
    # Mesmo polo lateral e margem de extensão de AlignLimb. Nenhum ajuste de escala.
    superior = (canela - coxa).length
    inferior = (pe - canela).length
    direcao = alvo - coxa
    dist = direcao.length
    assert abs(superior - inferior) + .005 < dist < superior + inferior - .005, (superior, inferior, dist)
    direcao.normalize()
    flexao = Vector((lado * abertura, 0, 1))
    flexao -= direcao * flexao.dot(direcao)
    assert flexao.length_squared > .0001
    longo = (superior**2 - inferior**2 + dist**2) / (2 * dist)
    altura = math.sqrt(max(0, superior**2 - longo**2))
    ponto = coxa + direcao * longo + flexao.normalized() * altura
    assert abs((ponto - coxa).length - superior) < .0001
    assert abs((alvo - ponto).length - inferior) < .0001
    return ponto, superior + inferior - dist


menor = folga = largura = antebraco = punho = 100
altura = 0.
r1, r2, r3 = girar(lombar), girar(lombar + dorsal), girar(lombar + dorsal + peito)
for direcao, fase, dx, dy, dz, *pontos in dados:
    acao = acoes['idle' if direcao == -1 else 'walk']
    rig.animation_data.action = acao
    inicial, final = acao.frame_range
    quadro = inicial + fase * (final - inicial)
    cena.frame_set(int(quadro), subframe=quadro % 1)
    mover = Vector((dx, dy, dz))
    a, b, c, d = [rig.matrix_world @ rig.pose.bones[n].head for n in ('spine', 'spine1', 'chest', 'head')]
    alto = a + r1 @ (b - a) + r2 @ (c - b) + r3 @ (d - c)
    altura = max(altura, alto.z + dy + topo)
    giro = pontos[-1]
    torso = Matrix.Rotation(math.radians(-giro), 3, 'Z') @ r3
    joelhos = []
    for indice, (nome, lado) in enumerate((('L', -1), ('R', 1))):
        alvo = Vector(pontos[3*indice:3*indice + 3])
        perna = [origem(osso + '_' + nome) + mover for osso in ('thigh', 'calf', 'foot')]
        ponto, margem = joelho(*perna, alvo, lado)
        # Distância entre centros das articulações, antes de interações de mão.
        ombro, cotovelo, mao = [rig.matrix_world @ rig.pose.bones[n + '_' + nome].head
                                for n in ('upperarm', 'forearm', 'hand')]
        inicio = a + r1 @ (b - a) + r2 @ (c - b) + torso @ (ombro - c)
        ajuste = Matrix.Rotation(math.radians(lado * abrir), 3, 'Y') @ girar(braco - lado * giro) @ torso
        fim = inicio + ajuste @ (cotovelo - ombro)
        dedos = fim + girar(flexao) @ ajuste @ (mao - cotovelo)
        antebraco = min(antebraco, (Vector((-fim.x, fim.z, -fim.y)) + mover - ponto).length)
        punho = min(punho, (Vector((-dedos.x, dedos.z, -dedos.y)) + mover - ponto).length)
        joelhos.append(ponto)
        menor = min(menor, ponto.y)
        folga = min(folga, margem)
    largura = min(largura, joelhos[1].x - joelhos[0].x)
print(f'Walker: {len(dados)*2} cadeias. Mínimos: altura joelho {menor:.4f}, folga {folga:.4f}, vão {largura:.4f} m')
print(f'Envelope de cabeça estimado para a camada isolada: {altura:.4f} m')
print(f'Distância mínima ao joelho: cotovelo {antebraco:.4f}, punho {punho:.4f} m')
assert antebraco > .105 and punho > .13
assert menor > .075 and folga > .005 and largura > .10 and altura <= 1.16
