"""Confere curvas do clipe original, não simula IK nem o Player.
dotnet run --project Tools/TraversalSmokeTests -- --walker /tmp/fases.csv
blender -b -t 1 --factory-startup --python-exit-code 1 --python Tools/TraversalSmokeTests/ConferirWalker.py -- /tmp/fases.csv
"""
import bpy
import csv
import math
from pathlib import Path
import sys

raiz = Path(__file__).resolve().parents[2]
arquivo = raiz / "Assets/HarborPrototype/Resources/Harbor/Walker.fbx"
bpy.ops.import_scene.fbx(filepath=str(arquivo), use_anim=True)
rig = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
salto = next(a for a in bpy.data.actions if a.name.lower().endswith("|jump"))
rig.animation_data.action = salto
inicio, fim = salto.frame_range
assert (inicio, fim) == (1, 24), "recalibrar as fases de ataque e pouso"
ossos = ("foot_L", "foot_R", "toe_L", "toe_R", "hand_L", "hand_R", "head", "chest")


def medir(fase):
    assert 0 <= fase <= 1
    tempo = inicio + (fim - inicio) * fase
    bpy.context.scene.frame_set(int(tempo), subframe=tempo - int(tempo))
    pontos = [(rig.matrix_world @ rig.pose.bones[n].head) for n in ossos]
    assert all(math.isfinite(v) for p in pontos for v in p)
    return [p.z for p in pontos]


with open(sys.argv[sys.argv.index("--") + 1], newline="", encoding="utf-8") as f:
    linhas = [tuple(map(float, linha)) for linha in csv.reader(f)]
assert len(linhas) == 121
voo, pousos = [], []
for u, fase_voo, fase_pouso, fase_borda, carga in linhas:
    v = medir(fase_voo)
    p = medir(fase_pouso)
    b = medir(fase_borda)
    assert min(v[2:4]) > -.01 and min(b[2:4]) > -.01, "dedos sob o piso no clipe de voo"
    voo.append(v[0])
    pousos.append((u, p[6], carga))
u_flexao = min(pousos, key=lambda q: q[1])[0]
u_carga = max(pousos, key=lambda q: q[2])[0]
assert abs(u_flexao - u_carga) <= .03, (u_flexao, u_carga)
assert abs(voo.index(max(voo)) / 120 - .5) <= .05
print(f"Walker: 363 poses, 8 ossos, carga={u_carga:.3f}, flexão={u_flexao:.3f}, ápice={voo.index(max(voo))/120:.3f}")
