"""blender -b -t 1 --factory-startup --python-exit-code 1 -P Tools/CostaPersonagens/VerificarRostos.py -- /tmp/rostos
dotnet run -c Release --project Tools/RostoSmokeTests -- --geometria /tmp/rostos
Extrai posições, triângulos e marcos reais. Não escreve nos FBX nem executa o importador Unity.
"""
import bpy
from pathlib import Path
from struct import pack
from sys import argv

destino = Path(argv[argv.index('--') + 1])
destino.mkdir(parents=True, exist_ok=True)
arte = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
for nome in ('Walker', 'ProtagonistaCalado', 'ProtagonistaDio'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(arte / (nome + '.fbx')), use_anim=False)
    rig, = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
    pele, = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    malha = pele.data
    malha.calc_loop_triangles()
    ossos = rig.data.bones
    mandibula = sum(
        any(pele.vertex_groups[g.group].name == 'jaw' and g.weight > .001 for g in v.groups)
        for v in malha.vertices)
    print(nome, len(malha.vertices), 'vértices,', len(malha.loop_triangles),
          'triângulos,', mandibula, 'com peso na mandíbula')
    with (destino / (nome + '.bin')).open('wb') as arquivo:
        arquivo.write(pack('<II', len(malha.vertices), len(malha.loop_triangles)))
        for osso in ('eye_L', 'eye_R', 'head', 'foot_L', 'foot_R'):
            arquivo.write(pack('<fff', *(rig.matrix_world @ ossos[osso].head_local)))
        for vertice in malha.vertices:
            arquivo.write(pack('<fff', *(pele.matrix_world @ vertice.co)))
        for triangulo in malha.loop_triangles:
            arquivo.write(pack('<III', *triangulo.vertices))
