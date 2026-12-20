"""Confere seis silhuetas reais por álbum e suas ligações ao Walker animado.

blender -b -t 1 --factory-startup --python-exit-code 1 -P Tools/CostaPersonagens/VerificarElencoPrincipal.py
Não importa na Unity nem valida interpenetração material.
"""
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

raiz=Path(__file__).resolve().parents[2]
sys.dont_write_bytecode=True
sys.path.insert(0,str(raiz/'Tools/CostaCarros'))
from album import OUT, abrir

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(OUT/'Walker.fbx'))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
cena=bpy.context.scene
ossos=('chest','spine','head','upperarm_L','upperarm_R')
repouso={osso:rig.matrix_world@rig.data.bones[osso].matrix_local for osso in ossos}
nomes={'Companhia':('Lia','Duda','Rui'),'Estiva':('Rafa','Varela'),'Proa':('MareAlta',)}
trios=set()
amostras=[]

def volume(vertices):
    return tuple(round(max(v[i] for v in vertices)-min(v[i] for v in vertices),3) for i in range(3))

for album,nomes_do_album in nomes.items():
    malhas=[]
    for leve in (False,True):
        dados=(OUT/('Atelie'+album+('Leve' if leve else '')+'.bytes')).read_bytes()
        assert len(dados)<300*1024
        malhas.append(abrir(dados))
    for nome in nomes_do_album:
        contagem=[]
        for i,biblioteca in enumerate(malhas):
            pecas=biblioteca[nome]
            trs=sum(len(p[-1])//3 for p in pecas)
            contagem.append(trs)
            assert trs <= (1200 if i else 2000), (nome,trs)
            vertices, cabeca = [], []
            for p in pecas:
                eixo=p[1]
                base=p[4]
                assert eixo<5 and base==(0.,0.,0.)
                osso=ossos[0 if eixo==1 else eixo]
                jogo=[Vector((-v[0],-v[2],v[1]))*.001 for v in p[-2]]
                assert all(math.isfinite(c) for v in jogo for c in v)
                assert all(.95<v.z<1.862 and abs(v.x)<.43 and abs(v.y)<.29 for v in jogo),(nome,eixo)
                vertices+=jogo
                if eixo==2:
                    cabeca+=jogo
                    assert all(v.z > 1.47 and abs(v.x) < .20 for v in jogo),nome
                # Extremos de cada peça exercitam o mesmo vínculo ao esqueleto.
                pontos=[f(jogo,key=lambda v: v[d]) for d in range(3) for f in (min,max)]
                amostras.extend((osso,v) for v in pontos)
            if not i:
                assert len(cabeca)>10
                silhueta=(volume(vertices),volume(cabeca))
                assert silhueta not in trios
                trios.add(silhueta)
        assert contagem[1] < contagem[0]
        print(nome, 'triângulos próximo/leve:', contagem)

clips={a.name.rsplit('|',1)[-1]:a for a in bpy.data.actions}
n=0
for nome in ('idle','walk','run','jump','roll'):
    rig.animation_data.action=clips[nome]
    ini,fim=map(int,clips[nome].frame_range)
    for quadro in range(ini,fim+1):
        cena.frame_set(quadro)
        atuais={osso:rig.matrix_world@rig.pose.bones[osso].matrix for osso in ossos}
        for osso,p in amostras:
            local=repouso[osso].inverted()@p
            mundo=atuais[osso]@local
            assert all(math.isfinite(c) for c in mundo)
            assert abs((mundo-atuais[osso].translation).length-local.length)<.001
            n+=1
print(f"{len(trios)} silhuetas distintas; {n} posições de figurino no rig real.")
