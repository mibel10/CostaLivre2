"""Amostra o FBX original no Blender, sem modificar o mapa nem iniciar a Unity."""
import bpy
import csv
import sys
from pathlib import Path

raiz = Path(__file__).resolve().parents[2]
destino = Path(sys.argv[sys.argv.index("--") + 1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(raiz / "Assets/HarborPrototype/Resources/Harbor/ProtagonistaDio.fbx"),
                         use_anim=False)
rig = next(o for o in bpy.context.selected_objects if o.type == "ARMATURE")
corpo = next(o for o in bpy.context.selected_objects if o.type == "MESH")
cabeca = rig.matrix_world @ rig.data.bones["head"].head_local
cor = corpo.data.color_attributes["DioColor"]
assert cor.domain == "CORNER"
with destino.open("w", newline="") as arquivo:
    csv_saida = csv.writer(arquivo)
    for i, loop in enumerate(corpo.data.loops):
        p = corpo.matrix_world @ corpo.data.vertices[loop.vertex_index].co - cabeca
        # Blender usa Z como cima, Unity usa Y. A máscara dispensa escolher o sinal frontal.
        csv_saida.writerow((p.x, p.z, p.y, *cor.data[i].color[:3]))
