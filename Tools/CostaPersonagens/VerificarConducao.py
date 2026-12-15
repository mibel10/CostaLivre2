"""Confere o alcance da pose de direção no FBX e as manoplas das malhas de produção.
dotnet run --project Tools/VehicleSmokeTests -- --posturas /tmp/poses.txt
blender -b -t 1 --python-exit-code 1 -P Tools/CostaPersonagens/VerificarConducao.py -- /tmp/poses.txt
É um ensaio geométrico, não uma execução da cena ou teste completo de clipping.
"""
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

raiz = Path(__file__).resolve().parents[2]
pasta = raiz / 'Assets/HarborPrototype/Resources/Harbor'
sys.dont_write_bytecode = True
sys.path.insert(0, str(raiz / 'Tools/CostaCarros'))
from album import abrir

def rot(eixo, graus):
    return Matrix.Rotation(math.radians(graus), 3, eixo)

def pos(nome):
    p = rig.matrix_world @ rig.pose.bones[nome].head
    return Vector((-p.x, p.z, -p.y))

# Linhas do próprio CostaPoseDoPiloto compilado pelo .NET. A curva usada
# no jogo não é recalculada em Python.
posturas = {}
for linha in Path(sys.argv[sys.argv.index('--')+1]).read_text().splitlines():
    nome, *colunas = linha.split()
    posturas.setdefault(nome, []).append(tuple(map(float, colunas)))
assert set(posturas) == {'Carro', 'StreetBike', 'Cruiser', 'Barra'}
assert all(len(linhas) >= 11 for linhas in posturas.values())

# Valide ambas as versões de cada malha, com as coordenadas relativas ao pivô.
manoplas = {'Barra': (.26, 0, 0), 'Cruiser': (.311, .0705, -.111), 'StreetBike': (.311, -.0105, -.111)}
for nome in ('Cruiser', 'StreetBike'):
    for sufixo in ('', 'Leve'):
        malha = abrir((pasta / ('Atelie'+nome+sufixo+'.bytes')).read_bytes())[nome]
        p = next(parte for parte in malha if parte[0] == 'Manoplas')
        assert p[1] == 3 and (Vector(p[4])-Vector((0, 1.1, .51))).length < .0001
        for lado in (-1, 1):
            pontos = [Vector(v[:3])*.001 for v in p[5] if v[0]*lado > 0]
            centro = Vector(((min(v[j] for v in pontos)+max(v[j] for v in pontos))*.5 for j in range(3)))
            x, y, z = manoplas[nome]
            assert (centro-Vector((lado*x, y, z))).length < .002, (nome, lado, centro)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(pasta/'Walker.fbx'), use_anim=True)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
acao = next(a for a in bpy.data.actions if a.name.rsplit('|',1)[-1]=='idle')
rig.animation_data.action = acao
bancos = [
    ('Sedan', False, .93, .615, (1., 1., 1.)),
    ('Compact', False, .93, .615, (.88, 1.04, .84)),
    ('Executive', False, .93, .54, (1.03, 1.04, 1.12)),
    ('Duna', False, .86, .615, (1., 1., 1.)),
    ('Kombi', False, .86, .46, (1., 1., 1.)),
    ('Esportivo', True, .765, .46, (1., 1., 1.)),
    ('Samba', True, .835, .54, (1., 1., 1.))
]
margem = {'Carro': 1., 'Moto': 1.}
total = {'Carro': 0, 'Moto': 0}
def medir(tipo, modelo, alcance, ombro, pulso, angulo):
    folga = alcance - (ombro - pulso).length
    assert folga >= .001, (modelo, angulo, quadro, lado, folga)
    margem[tipo] = min(margem[tipo], folga)
    total[tipo] += 1

inclinacao = rot('X', 11.)
dedos = inclinacao @ Vector((0, -.34, 1.)).normalized()
for quadro in range(int(acao.frame_range[0]), int(acao.frame_range[1])+1):
    bpy.context.scene.frame_set(quadro)
    e, p, h = pos('spine'), pos('chest'), pos('head')
    for lado, sufixo in ((-1, 'L'), (1, 'R')):
        o, c, m = (pos(k+'_'+sufixo) for k in ('upperarm', 'forearm', 'hand'))
        alcance = (o-c).length + (c-m).length
        for nome, (x, y, z) in manoplas.items():
            for ang, flexao, giro, ombros in posturas[nome]:
                tronco = e + rot('Y', giro) @ rot('X', flexao) @ (o-e)
                ombro = Vector((0, .85, -.27)) + inclinacao @ (tronco - Vector((0, .94, 0)))
                pulso = Vector((0, 1.1, .51)) + rot('Y', ang) @ Vector((lado*x, y, z)) - dedos*.078
                medir('Moto', nome, alcance-.005, ombro, pulso, ang)
        for nome, baixo, y, z, escala in bancos:
            fator = .895 if baixo else .968
            local = Vector((0, -.506 if baixo else -.525, .268 if baixo else .105))
            banco = rot('X', -17 if baixo else 6)
            topo = (e + banco @ (h-e)).y*fator + local.y + .27*fator
            local.y -= max(0., topo-(1.055 if baixo else 1.255))
            peito = (e + banco @ (p-e))*fator + local
            for ang, flexao, giro, ombros in posturas['Carro']:
                ombro = peito + rot('X', flexao) @ rot('Z', ombros) @ banco @ ((o-p)*fator)
                alvo = Vector((-.05, y, z)) + rot('Z', -ang*2.9) @ Vector((.134*lado, .04, 0.))
                pulso = Vector(tuple(a*b for a,b in zip(alvo, escala))) - Vector((0, 0, .078))
                medir('Carro', nome, alcance*fator-.005, ombro, pulso, ang)
for tipo in total:
    print(tipo, total[tipo], 'alvos com margem mínima de', round(margem[tipo]*1000, 2), 'mm.')
