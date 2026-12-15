"""blender -t 2 -b --factory-startup --python-exit-code 1 -P Tools/CostaPersonagens/VerificarRig.py

Verifica os FBX e caminhos de animação reais. Não executa o runtime Unity.
"""
from pathlib import Path
import math
import bpy
from mathutils import Vector

arte = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
caminhos = {s.strip()[6:] for s in (arte/'DirectionalGait.controller').read_text().splitlines()
            if s.strip().startswith('path: skeleton')}
assert len(caminhos) == 56
rest = {}
for nome in ('ProtagonistaCalado', 'ProtagonistaDio', 'Walker'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(arte/(nome+'.fbx')), use_anim=nome == 'Walker')
    rig, = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    pele, = [o for o in bpy.data.objects if o.type == 'MESH']
    assert any(m.type == 'ARMATURE' and m.object == rig for m in pele.modifiers)
    ossos = rig.data.bones
    assert len(ossos) == 55
    hierarquia = {rig.name}
    for osso in ossos:
        partes = [rig.name] + [p.name for p in reversed(osso.parent_recursive)] + [osso.name]
        hierarquia.add('/'.join(partes))
    assert hierarquia == caminhos, (nome, hierarquia ^ caminhos)
    rest[nome] = {b.name: rig.matrix_world @ b.matrix_local for b in ossos}
    pesos = 0
    for v in pele.data.vertices:
        assert all(math.isfinite(c) for c in v.co)
        assert any(g.weight > 0 for g in v.groups), (nome, v.index)
        for g in v.groups:
            assert math.isfinite(g.weight) and 0 <= g.weight <= 1
            assert pele.vertex_groups[g.group].name in ossos
            pesos += 1
    print(nome, len(hierarquia), 'caminhos', len(pele.data.vertices), 'vértices', pesos, 'influências')

base = rest['Walker']
for nome, outros in rest.items():
    erro = max(abs(v) for k, m in outros.items() for l in (m - base[k]) for v in l)
    print(nome, 'maior diferença de repouso nas 55 juntas:', erro)
    assert erro < .0001, (nome, erro)
acoes = {a.name.rsplit('|', 1)[-1]: a for a in bpy.data.actions}
# Pontos em espaço de repouso do Walker, Blender (-x,-z,y).
pontos = {'hips': (0, -.007, 1.005), 'chest': (0, -.129, 1.26), 'head': (0, .018, 1.70),
          'forearm_L': base['forearm_L'].translation.lerp(base['hand_L'].translation, .84),
          'foot_L': base['foot_L'].translation, 'foot_R': base['foot_R'].translation}
quadros = ancoragens = 0
distancia_cinto = 0.
for nome in ('idle', 'walk', 'run', 'jump', 'roll'):
    acao = acoes[nome]
    rig.animation_data.action = acao
    inicio, fim = map(int, acao.frame_range)
    for frame in range(inicio, fim+1):
        bpy.context.scene.frame_set(frame)
        quadros += 1
        atual = {b.name: rig.matrix_world @ b.matrix for b in rig.pose.bones}
        for junta, ref in pontos.items():
            ponto = atual[junta] @ (base[junta].inverted() @ Vector(ref))
            assert all(math.isfinite(c) for c in ponto)
            raio = (Vector(ref) - base[junta].translation).length
            assert abs((ponto - atual[junta].translation).length - raio) < .0001
            if junta == 'hips':
                antigo = atual['chest'] @ (base['chest'].inverted() @ Vector(ref))
                deriva = abs((antigo - atual['hips'].translation).length - raio)
                distancia_cinto = max(distancia_cinto, deriva)
            ancoragens += 1
assert quadros >= 200
print(quadros, 'quadros;', ancoragens, 'encaixes; deriva radial máxima do cinto antigo (m):', distancia_cinto)
