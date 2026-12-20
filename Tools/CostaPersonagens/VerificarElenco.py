"""blender -b --python-exit-code 1 -P Tools/CostaPersonagens/VerificarElenco.py [-- pasta]
Verifica moldes CLM2, UVs, escala e vínculos no FBX. Com uma pasta de saída,
também rende pranchas de estudo (cores de prova, não capturas de gameplay).
"""
from pathlib import Path
import math
import sys
import bpy
from mathutils import Vector, Matrix

root = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(root / 'Tools/CostaCarros'))
from album import OUT, abrir

def ler(nome):
    return abrir((OUT / ('Atelie' + nome + '.bytes')).read_bytes())

def local(v):
    return Vector((-v[0],-v[2],v[1])) * .001

def osso(nome):
    return 'head' if nome in ('Casco','Quepe','OculosSolar','OculosLeitura') else 'chest'

def tris(partes):
    return sum(len(p[-1])//3 for p in partes)

albuns = {}
amostras = []
cabelos = ler('Moradores')
assert len(cabelos) == 16
for nome, pecas in cabelos.items():
    assert len(pecas) == 1 and 0 < tris(pecas) < 1800
    vertices = [local(v) + Vector((0, .018, 1.70)) for v in pecas[0][-2]]
    assert all(abs(v.x) < .19 and abs(v.y) < .25 and 1.50 < v.z < 1.94 for v in vertices), nome
    amostras.append((nome, 'head', [fn(vertices, key=lambda v: v[k]) for fn in (max,min) for k in range(3)]))

for grupo, quantidade in [('TrajesRua',8),('Ronda',4),('Bastidores',8),('ElencoJogavel',5)]:
    normal, leve = ler(grupo), ler(grupo+'Leve')
    assert normal.keys() == leve.keys() and len(normal)==quantidade
    for nome in normal:
        assert 0 < tris(leve[nome]) < tris(normal[nome])
        for movel,pecas in enumerate((normal[nome],leve[nome])):
            if grupo in ('TrajesRua','ElencoJogavel'): assert len(pecas)==2-movel
            assert all(p[1]==0 and p[4]==(0.,0.,0.) for p in pecas)
            vers = [local(v) for p in pecas for v in p[-2]]
            assert all(abs(v.x) < .27 and abs(v.y) < .32 for v in vers)
            assert all(1.58<v.z<1.86 if osso(nome)=='head' else .99<v.z<1.58 for v in vers)
            pontos = [fn(vers,key=lambda v:v[k]) for fn in (max,min) for k in range(3)]
            amostras.append((nome,osso(nome),pontos))
    print(grupo,len(normal),'modelos; triângulos desktop/móvel:',
          sum(map(tris,normal.values())),sum(map(tris,leve.values())))
    albuns[grupo] = normal
    albuns[grupo+'Leve'] = leve

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(OUT / 'Walker.fbx'))
rig = next(o for o in bpy.data.objects if o.type=='ARMATURE')
base = {n:rig.matrix_world @ rig.data.bones[n].matrix_local for n in ('chest','head')}
funcoes = {a.name.split('|')[-1]:a for a in bpy.data.actions}
cena = bpy.context.scene

def pose(acao, q):
    rig.animation_data.action = funcoes[acao]
    cena.frame_set(q)
    return {n:rig.matrix_world @ rig.pose.bones[n].matrix @ base[n].inverted() for n in base}

frames = provas = 0
for acao in ('idle','walk','run','jump','roll'):
    ini,fim = map(int,funcoes[acao].frame_range)
    for quadro in range(ini,fim+1):
        atual = pose(acao,quadro)
        frames += 1
        for nome,liga,pontos in amostras:
            matriz = atual[liga]
            assert abs(matriz.to_3x3().determinant()-1.) < .01
            origem = rig.matrix_world @ rig.pose.bones[liga].head
            for p in pontos:
                onde = matriz @ p
                assert all(math.isfinite(c) for c in onde)
                assert abs((onde-origem).length-(p-base[liga].translation).length)<.001
                assert (onde-origem).length < (.33 if liga=='head' else .45), (nome,onde)
                provas += 1
print(frames,'quadros,',provas,'vínculos de extremos dos moldes no FBX. Não testa interpenetração ou Unity.')

def material(cor, arquivo=None):
    mat = bpy.data.materials.new('prova')
    mat.use_nodes=True
    arvore=mat.node_tree
    cor_base=arvore.nodes.get('Principled BSDF').inputs['Base Color']
    cor_base.default_value=(*(pow(k/255.,2.2) for k in cor[:3]),1.)
    if arquivo:
        tex=arvore.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(arquivo))
        arvore.links.new(tex.outputs[0],cor_base)
    return mat

def prova(pasta, jogavel=False):
    pasta.mkdir(exist_ok=True,parents=True)
    atual = pose('idle',int(funcoes['idle'].frame_range[0]))
    mesh = next(o for o in bpy.data.objects if o.type=='MESH')
    fixo = bpy.data.meshes.new_from_object(mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    fixo.materials.clear()
    fixo.materials.append(material((255,255,255),OUT/'WalkerColor.jpg'))
    for face in fixo.polygons: face.material_index=0
    mesh.hide_render=True
    cena.render.engine='CYCLES'
    cena.cycles.samples=42 if jogavel else 9
    cena.cycles.use_denoising=False
    cena.render.resolution_percentage=100
    cena.render.resolution_x=1280
    cena.render.resolution_y=560 if jogavel else 480
    cena.world=bpy.data.worlds.new('Luz suave')
    cena.world.color=(.18,.22,.29)
    bpy.ops.object.camera_add(location=(0,-5,1.02 if jogavel else 1.45))
    camera=cena.camera=bpy.context.object
    camera.rotation_euler=(math.pi/2,0,0)
    camera.data.type='ORTHO'
    camera.data.ortho_scale=4.68 if jogavel else 3.28
    for pos,pot in [((-2,-2,4),170),((2,-2,2.3),70),((0,2,3),95)]:
        bpy.ops.object.light_add(type='AREA',location=pos)
        luz=bpy.context.object
        luz.rotation_euler=(Vector((0,0,1.45))-luz.location).to_track_quat('-Z','Y').to_euler()
        luz.data.energy=pot
        luz.data.size=3
    cabelos=ler('Moradores')
    rostos=ler('RostosJogaveis') if jogavel else {}
    for nome, pecas in rostos.items():
        assert len(pecas) == 1 and nome in cabelos
        assert all(1.53 < local(v).z < 1.69 and abs(local(v).x) < .11
                   for p in pecas for v in p[-2])
    mostruario = [
        [('TrajesRua','TurnoDoCais','Ondas','d69125'),('TrajesRua','Feira','Coque','358078'),
         ('TrajesRua','CineRua','RiscaPraia','9d5230'),('TrajesRua','Brisa','Pescaria','ac442c')],
        [('Ronda','RondaLocal','Quepe','284362'),('Ronda','RondaEspecial','Casco','1b2b36'),
         ('Bastidores','Diretoria','RiscaPraia','132030'),('Bastidores','Marujo','Jangada','401e22')],
        [('Bastidores','Arquivo','Coque','1f8371'),('Bastidores','Faroleiro','Ondas','74291a'),
         ('Bastidores','Estafeta','QuebraMar','e9ad36'),('Bastidores','Passeio','Trancas','cc7956')],
        [('TrajesRuaLeve','Amanhecer','Bossa','d69125'),('TrajesRuaLeve','Estudio','Cachos','358078'),
         ('RondaLeve','RondaLocal','Quepe','284362'),('BastidoresLeve','Faroleiro','Ondas','ac442c')]]
    if jogavel:
        mostruario = [[('ElencoJogavel','Farol','RiscaPraia','33706b'),('ElencoJogavel','Viaduto','Cachos','732e47'),
                       ('ElencoJogavel','Rota','Trilha','b84d30'),('ElencoJogavel','Mare','Coque','a19261'),
                       ('ElencoJogavel','Noite','Trancas','3b476e')]]
    for i,grupo in enumerate(mostruario):
        objetos=[]
        for j,(album,nome,topo,tinta) in enumerate(grupo):
            angulo = -2.54 if nome=='Estafeta' else (-.34 if j%2==0 else .31)
            offset=Matrix.Translation((.802*(j-(len(grupo)-1)*.5),0,0)) @ Matrix.Rotation(angulo,4,'Z')
            def expor(dados,m):
                obj=bpy.data.objects.new(nome,dados)
                cena.collection.objects.link(obj)
                obj.matrix_world=offset @ m
                objetos.append(obj)
            expor(fixo,mesh.matrix_world)
            base_topo = Matrix.Identity(4) if album.startswith('Ronda') else Matrix.Translation((0,.018,1.70))
            cabelo = albuns[album][topo] if album.startswith('Ronda') else cabelos[topo]
            kit = [(albuns[album][nome],atual['chest'],tinta),
                   (cabelo,atual['head'] @ base_topo,tinta if topo in ('QuebraMar','Jangada','Pescaria') else '36261d')]
            if topo in rostos:
                kit.append((rostos[topo],atual['head'],tinta))
            if nome in ('Diretoria','Arquivo'):
                kit.append((albuns[album]['OculosSolar' if nome=='Diretoria' else 'OculosLeitura'],atual['head'],tinta))
            for partes,matriz,cor in kit:
                for rotulo,_,_,rgba,_,vs,ids in partes:
                    m=bpy.data.meshes.new(rotulo)
                    m.from_pydata([local(v) for v in vs],[],[ids[k:k+3][::-1] for k in range(0,len(ids),3)])
                    m.materials.append(material(rgba if rgba[3] else bytes.fromhex(cor)))
                    expor(m,matriz)
        cena.render.filepath=str(pasta/f'elenco-{i+1}.png')
        bpy.ops.render.render(write_still=True)
        for obj in objetos: bpy.data.objects.remove(obj,do_unlink=True)

if '--' in sys.argv:
    prova(Path(sys.argv[sys.argv.index('--')+1]).resolve(), 'jogavel' in sys.argv[sys.argv.index('--')+2:])
