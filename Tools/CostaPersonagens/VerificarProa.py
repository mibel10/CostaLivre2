"""blender -t 2 -b --python-exit-code 1 -P Tools/CostaPersonagens/VerificarProa.py
Valida o CLM2 real e a deformação nos cinco clipes. Não simula o Animator.
"""
from pathlib import Path
import sys
import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parents[1] / 'CostaCarros'))
from album import abrir, OUT


def catalogos(nome):
    real = abrir((OUT / ('Atelie'+nome+'.bytes')).read_bytes())
    leve = abrir((OUT / ('Atelie'+nome+'Leve.bytes')).read_bytes())
    assert real.keys() == leve.keys()
    for chave in real:
        def custo(dados):
            pecas = dados[chave]
            for _, eixo, _, _, pivo, vertices, faces in pecas:
                assert 0 <= eixo < 5 and pivo == (0,0,0)
                assert len(set(tuple(sorted(f)) for f in zip(*[iter(faces)]*3))) == len(faces)//3
                assert all(abs(x)<450 and 850<y<1950 and abs(z)<340 for x,y,z,*_ in vertices)
            assert sum(len(v) for *_,v,i in pecas) <= 16000
            return sum(len(p[-1])//3 for p in pecas)
        a,b = custo(real),custo(leve)
        assert 0 < b < a <= 2200
        print(chave,'detalhe',a,'leve',b)
    return real,leve


def verificar(albuns):
    ossos = ('chest','spine','head','upperarm_L','upperarm_R')
    matrizes={}
    for nome in ('ProtagonistaCalado','ProtagonistaDio','Walker'):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(OUT / (nome+'.fbx')),use_anim=nome=='Walker')
        rig=next(x for x in bpy.data.objects if x.type=='ARMATURE')
        rig.data.pose_position='REST'
        bpy.context.view_layer.update()
        matrizes[nome] = [rig.matrix_world @ rig.data.bones[n].matrix_local for n in ossos]
    base = matrizes['Walker']
    for nome, transformacoes in matrizes.items():
        erro = max(abs(v) for m,b in zip(transformacoes,base) for linha in (m-b) for v in linha)
        assert erro < .00001, (nome,erro)
        print(nome,'erro máximo de matriz',erro)

    pontos=set()
    for album in albuns:
        for dados in catalogos(album):
            for partes in dados.values():
                for _, eixo, _, _, _, vertices, _ in partes:
                    for x,y,z,*_ in vertices:
                        pontos.add((x,y,z,eixo))
    pesos=[]
    for x,y,z,eixo in pontos:
        t = max(0,min(1,(y-1040)/260))
        peito = t*t*(3-2*t) if eixo==0 else 1
        pesos.append((Vector((-x/1000,-z/1000,y/1000)),peito,0 if eixo<2 else eixo))
    rig.data.pose_position='POSE'
    acoes={a.name.rsplit('|',1)[-1]:a for a in bpy.data.actions}
    quadros = 0
    for nome in ('idle','walk','run','jump','roll'):
        acao = acoes[nome]
        rig.animation_data.action=acao
        inicio,fim = (int(t) for t in acao.frame_range)
        for quadro in sorted({inicio,fim,*range(inicio,fim,max(1,(fim-inicio)//6))}):
            bpy.context.scene.frame_set(quadro)
            trans = [rig.matrix_world @ rig.pose.bones[n].matrix @ b.inverted() for n,b in zip(ossos,base)]
            for p,peso,osso in pesos:
                v = (trans[osso] @ p).lerp(trans[1] @ p,1-peso)
                assert abs(v.x)<1.1 and -.215<v.z<2.135 and abs(v.y)<1.3, (nome,quadro,v)
            quadros += 1
    print('Amostras de pose:',quadros,'pontos distintos:',len(pesos),'deformações:',len(pesos)*quadros)


if __name__=='__main__':
    verificar(['Proa'])
