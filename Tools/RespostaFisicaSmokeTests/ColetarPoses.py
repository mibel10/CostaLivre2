"""blender -b --python-exit-code 1 -P Tools/RespostaFisicaSmokeTests/ColetarPoses.py -- /tmp/poses.txt
Passe o TXT ao executável .NET de RespostaFisicaSmokeTests. Só leitura dos FBXs.
"""
import bpy
from pathlib import Path
import sys

destino = Path(sys.argv[sys.argv.index('--')+1])
base = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
nomes = ('chest', 'head', 'upperarm_L', 'forearm_L', 'hand_L', 'upperarm_R',
         'forearm_R', 'hand_R', 'thigh_L', 'calf_L', 'foot_L', 'thigh_R', 'calf_R', 'foot_R')
matrizes = []
for nome in ('ProtagonistaCalado', 'ProtagonistaDio', 'Walker'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(base / (nome+'.fbx')), use_anim=nome=='Walker')
    rig = next(x for x in bpy.data.objects if x.type=='ARMATURE')
    atual = [rig.matrix_world @ rig.data.bones[osso].matrix_local for osso in nomes]
    if matrizes:
        erro = max(abs(v) for m,b in zip(atual,matrizes) for linha in (m-b) for v in linha)
        print(nome,'maior diferença absoluta de matriz',erro)
        # Matrizes dos FBX exportados separadamente: conferir posição em
        # metros e base normalizada, tolerando 0,02 mm / ~0,001 grau.
        deslocamento = max((a.translation-b.translation).length for a,b in zip(atual,matrizes))
        assert erro < .00002 and deslocamento < .00002, (nome,erro,deslocamento)
    matrizes = atual
acoes = {a.name.rsplit('|',1)[-1]:a for a in bpy.data.actions}
linhas = []
for clipe in ('idle','walk','run','jump'):
    acao = acoes[clipe]
    rig.animation_data.action = acao
    ini,fim = map(int, acao.frame_range)
    for f in range(ini, fim + 1):
        bpy.context.scene.frame_set(f)
        componentes = []
        for osso in nomes:
            v = rig.matrix_world @ rig.pose.bones[osso].head
            componentes.extend((-v.x,v.z,-v.y))
        linhas.append(' '.join(map(str, (clipe, f, *componentes))))
destino.write_text('\n'.join(linhas)+'\n')
print('14 juntas nos 3 FBX; amostras Walker:',len(linhas))
