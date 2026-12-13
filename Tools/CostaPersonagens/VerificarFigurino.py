"""Blender em modo background: blender -b --python-exit-code 1 -P Tools/CostaPersonagens/VerificarFigurino.py
Lê os FBX e as malhas CLM2 da loja, sem alterar os arquivos. Testa espaço de
bind, deriva e alinhamento. Não substitui Play Mode nem detecta toda interseção.
"""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

raiz = Path(__file__).resolve().parents[2]
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
origem = Path(args[0]) if args else raiz
recursos = Path('Assets/HarborPrototype/Resources/Harbor')
sys.path.insert(0, str(raiz / 'Tools/CostaCarros'))
from album import abrir

def modelo(colecao, nome):
    pecas = abrir((raiz / recursos / ('Atelie' + colecao + '.bytes')).read_bytes())[nome]
    return [Vector((p[0],p[1],p[2])) * .001 for parte in pecas for p in parte[5]]

def carregar(nome, anim):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(origem / recursos / (nome + '.fbx')), use_anim=anim)
    ar = next(o for o in bpy.data.objects if o.type=='ARMATURE')
    ar.data.pose_position='REST'
    bpy.context.view_layer.update()
    topo=max((o.matrix_world @ v.co).z for o in bpy.data.objects if o.type=='MESH' for v in o.data.vertices)
    print(nome, 'altura na pose base', round(topo,4))
    return ar, topo

def unidade(m): return Vector((-m.x,m.z,-m.y))
def transformar(p, escala, centro): return Vector(tuple(c + a*b for a,b,c in zip(p,escala,centro)))

altura=[]
for skin in ('ProtagonistaCalado','ProtagonistaDio','Walker'):
    rig,topo=carregar(skin, skin=='Walker')
    nomes={b.name for b in rig.data.bones}
    assert {'head','spine','hand_R','hand_L','foot_R','foot_L'} <= nomes
    altura.append(topo)
rest={b.name:rig.matrix_world @ b.head_local for b in rig.data.bones}
margem=max(altura)-rest['head'].z
assert 0 < margem <= .271, ('reservar mais altura no teto',margem)
for lado in ('L','R'):
    for dedo in ('index','middle','ring','pinky'):
        assert dedo+'_01_'+lado in rest and dedo+'_02_'+lado in rest
tenis=modelo('Oficina','Tenis')
sola=modelo('Oficina','Sola')
pasta=modelo('CidadeEletronicos','Pasta')
calca=modelo('Oficina','Calca')
assert abs(max(p.y for p in pasta)*.30-.142) <= .009, 'alça deslocada'
for lado in ('L','R'):
    y0=rest['calf_'+lado].z
    y1=.77+min(p.y for p in calca)*.218
    assert y0 < y1 < y0+.09, 'costura fora da bainha'
    assert y0+.122-.026>y1, 'joelho descoberto na flexão'
for p in (sola, tenis, calca, pasta):
    assert all(math.isfinite(c) for v in p for c in v)
assert abs(min(p.y for p in sola)+.5)<.002
assert abs(max(p.z for p in tenis)-.5)<.002

# O apoio real de Walker aponta para -Y em Blender; os acessórios da loja
# são modelados em +Z do jogo. Verifique geometria nas duas configurações.
calcados=[]
for plataforma in (False,True):
    dados=[transformar(p,(.13,.059 if plataforma else .033,.254),(0,-.036,.040)) for p in sola]
    topo=[transformar(p,(.132,.087,.247),(0,.008,.038)) for p in tenis]
    assert min(p.y for p in topo) < max(p.y for p in dados)
    assert max(p.z for p in topo) <= max(p.z for p in dados)+.003
    calcados.append([min(dados,key=lambda p:p.y),max(dados,key=lambda p:p.z),min(dados,key=lambda p:p.z)])
rig.data.pose_position='POSE'
quadros = calcados_ok = 0
origem_roupa = {nome:rig.matrix_world @ b.matrix_local for nome,b in rig.data.bones.items()}
acoes={a.name.rsplit('|',1)[-1]:a for a in bpy.data.actions}
assert {'idle','walk','run','jump','roll'}<=set(acoes)
# Ensaio geométrico, não simulação do Animator. Bancos, escala da carroceria,
# pivô e apoios correspondem a CostaVehicle.Cabine, .MontarVolante e .PoseSteering.
# Cada linha descreve uma configuração geométrica, não uma marca de automóvel.
bancos = [
    ('Sedan',False,.93,.615,(1.,1.,1.)),
    ('Compact',False,.93,.615,(.88,1.04,.84)),
    ('Executive',False,.93,.54,(1.03,1.04,1.12)),
    ('Duna',False,.86,.615,(1.,1.,1.)),
    ('Kombi',False,.86,.46,(1.,1.,1.)),
    ('Super/Track/Vertice/Voluta/Arraia/Vento',True,.765,.46,(1.,1.,1.)),
    ('Samba',True,.835,.54,(1.,1.,1.))
]
posicoes = 0
minFolga = 1.
def rot(eixo, graus):return Matrix.Rotation(math.radians(graus),3,eixo)
def sentado(pose):
    global posicoes,minFolga
    for modelo,baixo,y,z,escala in bancos:
        fator = .895 if baixo else .968
        local = Vector((0.,-.506 if baixo else -.525,.268 if baixo else .105))
        corpo = {k: v*fator + local for k,v in pose.items()}
        r = rot('X',-17. if baixo else 6.)
        espinha = corpo['spine']
        peito = corpo['chest']
        def inclinar(v): return espinha + r @ (v-espinha)
        topo = inclinar(corpo['head']).y + .27*fator
        teto = 1.055 if baixo else 1.255
        ajuste = Vector((0.,-max(0.,topo-teto),0.))
        assert inclinar(corpo['head']).y + margem*fator + ajuste.y <= teto
        for ang in (-95,-81,-60,-40,-20,0,20,40,60,81,95):
            for lado,d in [('L',-1.),('R',1.)]:
                o = corpo['upperarm_'+lado]
                c = corpo['forearm_'+lado]
                m = corpo['hand_'+lado]
                alcance = (o-c).length + (m-c).length - .005
                ombro = inclinar(peito + rot('Z',ang*8./95.) @ (o-peito)) + ajuste
                aro = Vector((-.05,y,z)) + rot('Z',ang) @ Vector((.134*d,.04,0.))
                pulso = transformar(aro,escala,(0.,0.,-.078))
                folga = alcance - (ombro-pulso).length
                assert folga >= .001,(modelo,ang,lado,folga)
                minFolga=min(minFolga,folga)
                posicoes += 1

for nome in ('idle','walk','run','jump','roll'):
    a = acoes[nome]
    rig.animation_data.action=a
    quadro0,quadro1=map(int,a.frame_range)
    perna=[]
    for q in range(quadro0,quadro1+1):
        bpy.context.scene.frame_set(q)
        quadros+=1
        def pos(k):return rig.matrix_world @ rig.pose.bones[k].head
        def delta(k):return rig.matrix_world @ rig.pose.bones[k].matrix @ origem_roupa[k].inverted()
        perna.append((q,unidade(pos('foot_L')),unidade(pos('toe_L'))))
        for l in ('L','R'):
            f='foot_'+l; toe='toe_'+l
            cotovelo='forearm_'+l; mao='hand_'+l
            pulso=delta(cotovelo) @ rest[cotovelo].lerp(rest[mao],.84)
            assert (pulso-pos(cotovelo).lerp(pos(mao),.84)).length < .003, (nome,q,'relógio')
            d=delta(f)
            assert (d @ rest[f]-pos(f)).length<.0002
            for solaTeste in calcados:
                minimo,ponta,calcanhar=[d@(rest[f]+Vector((-v.x,-v.z,v.y))) for v in solaTeste]
                assert (ponta-calcanhar).normalized().dot((pos(toe)-pos(f)).normalized())>.82, (nome,q,'sola de lado')
                assert .05<(minimo-pos(f)).length<.19
                calcados_ok += 1
        if nome == 'idle':
            sentado({k:unidade(pos(k)) for k in ('head','spine','chest','upperarm_L',
                     'forearm_L','hand_L','upperarm_R','forearm_R','hand_R')})
            for l in ('L','R'):
                assert (pos('hand_'+l) - pos('forearm_'+l)).length>.22
                assert (pos('forearm_'+l) - pos('upperarm_'+l)).length>.275
        # O sexto quadro de corrida e o terceiro de caminhada são amostras
        # de contato. O alvo da sola é o plano y=.077, sem alterar a física.
        if (nome=='walk' and q==quadro0+2) or (nome=='run' and q==quadro0+5):
            quadril=unidade(pos('thigh_L'))
            tornozelo=unidade(pos('foot_L'))
            joelho=unidade(pos('calf_L'))
            alcance=(quadril-joelho).length+(joelho-tornozelo).length-.005
            quadril.y -= .033 if nome=='run' else 0.
            assert tornozelo.y-.077 <= (.126 if nome=='run' else .055)
            tornozelo.y=.077
            assert (quadril-tornozelo).length < alcance+.009,(nome,'perna não alcança apoio')
    if nome=='walk':
        m=(perna[2][1].z-perna[9][1].z)/7*23
        assert abs(m-1.242)<.02
        print('passada física walk medida:',round(m,4),'m/ciclo')
    if nome=='run':
        m=(perna[4][1].z-perna[7][1].z)/3*16
        assert abs(m-3.84)<.10
        print('passada física run medida:',round(m,4),'m/ciclo')
    print(nome, quadro1-quadro0+1,'poses FBX OK')
print(quadros,'poses Walker,',calcados_ok,'encaixes de calçado; folga da cabeça:',round(margem,4),'m. OK')
print(posicoes, 'alvos do volante em sete configurações de cabine. Margem mínima de alcance:',round(minFolga,4),'m. OK')
