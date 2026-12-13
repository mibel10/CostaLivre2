"""Pranchas do Ateliê. Blender em modo background, diretamente a partir do CLM2 distribuído."""
from pathlib import Path
import sys, os, math, bpy, mathutils
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from album import *
args=sys.argv[sys.argv.index('--')+1:]
dest=Path('renders');dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES';s.cycles.samples=int(os.getenv('SAMPLES',16));s.cycles.use_denoising=False
s.cycles.max_bounces=3;s.cycles.use_adaptive_sampling=False;s.cycles.sample_clamp_indirect=1.3
s.render.resolution_x=1168;s.render.resolution_y=784;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
s.world=bpy.data.worlds.new('Píer');s.world.use_nodes=True
s.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.21,.27,.35,1)
s.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.63
def aim(obj,p):obj.rotation_euler=(Vector(p)-obj.location).to_track_quat('-Z','Y').to_euler()
def area(coords,d,w,h,power,c):
    bpy.ops.object.light_add(type='AREA',location=coords);a=bpy.context.object
    a.data.shape='RECTANGLE';a.data.size=w;a.data.size_y=h;a.data.energy=power;a.data.color=c;aim(a,d)
def color(c):return tuple(pow(x/255.,2.2)for x in c[:3])
def mat(nome,col,m=0,r=.43,coat=0,e=0):
    t=bpy.data.materials.new(nome);t.use_nodes=True;b=t.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*col,1);b.inputs['Metallic'].default_value=m
    b.inputs['Roughness'].default_value=r;b.inputs['Coat Weight'].default_value=coat
    if e:b.inputs['Emission Color'].default_value=(*col,1);b.inputs['Emission Strength'].default_value=e
    return t
def xyz(c):return Vector((c[0],-c[2],c[1]))
bpy.ops.mesh.primitive_plane_add(size=250,location=(0,0,-.002));bpy.context.object.data.materials.append(mat('Ardósia',(.039,.059,.081),.28,.39))
area((3,-4,6),(0,0,.51),5,2.25,518,(1,.89,.78))
area((-4,3,3.7),(0,0,.7),6,1.4,674,(.49,.84,1))
area((.2,1,7),(0,0,.55),6,1.6,350,(1,1,1))
area((4,4,2.4),(0,0,.7),4,.45,208,(.75,.81,1))
area((-2,-5,2.9),(0,0,.6),4,.8,261,(1,.79,.52))
bpy.ops.object.camera_add(location=(6.9,-7.7,3.2));cam=bpy.context.object;s.camera=cam;cam.data.lens=67
def addmodel(group,tipo,pecas,cor,scale,position):
    for nome,k,finish,c,pivo,v,indices in pecas:
        malha=bpy.data.meshes.new(nome)
        malha.from_pydata([xyz(mul(pt[:3],.001)) for pt in v],[],list(zip(*[iter(indices)]*3)))
        malha.update();assert not malha.validate(verbose=True)
        for face in malha.polygons:face.use_smooth=True
        malha.normals_split_custom_set_from_vertices([xyz(mul(pt[3:6],1/32767)) for pt in v])
        uv=malha.uv_layers.new(name='Ateliê')
        for loop in malha.loops:uv.data[loop.index].uv=tuple(v[loop.vertex_index][i]*.001 for i in (6,7))
        m,r,coat={VIDRO:(.55,.13,.62),PINTURA:(.4,.26,.62),METAL:(.82,.26,0),BORRACHA:(.01,.58,0),COURO:(.02,.48,.04)}.get(finish,(.07,.44,0))
        paint=color(c if c[3] else rgba(cor))
        malha.materials.append(mat(nome,paint,m,r,coat,1 if nome in ('Headlamp','Tail lamp') else 0))
        obj=bpy.data.objects.new(nome,malha);group.objects.link(obj)
        obj.location=xyz(add(mul(pivo,scale),position));obj.scale=(scale,)*3
meshes={}
for url in sorted(OUT.glob('Atelie*.bytes')):
    if not url.stem.endswith('Leve'):meshes.update(abrir(url.read_bytes()))
cores={'StreetBike':'f43714','Cruiser':'187f78','Gaivota':'324657','Travessia':'20bbcb','Patrulha':'203453','Forte':'2e3544'}
for nome in args:
    g=bpy.data.collections.new(nome);s.collection.children.link(g)
    addmodel(g,nome,meshes[nome],cores.get(nome,'cc5626'),1,ORIGEM)
    bpy.context.view_layer.update()
    pts=[obj.matrix_world @ v.co for obj in g.objects for v in obj.data.vertices]
    low=Vector(tuple(min(p[i]for p in pts)for i in range(3)))
    high=Vector(tuple(max(p[i]for p in pts)for i in range(3)))
    h=(high-low);c=(high+low)/2;span=max(h)
    scale=3.28/span
    for obj in g.objects:
        obj.location=(obj.location-Vector((c.x,c.y,low.z)))*scale
        obj.scale*=scale
    foco=Vector((0,0,h.z*.477*scale))
    direcao=(1,-.72,.364) if nome in ('StreetBike','Cruiser') else (1,-1.07,.612) if nome in ('Travessia','Maca','Resgate') else (1,-.84,.387)
    def camera(d):
        cam.location=foco+Vector(d).normalized()*9.35
        aim(cam,foco)
    camera(direcao);cam.data.lens=67
    if nome=='Gaivota':
        camera((1,-.62,.263));cam.data.lens=56;foco.z+=.071
    if nome=='Maca':cam.data.lens=78
    if max(h)==h.z:cam.data.lens=49
    bpy.context.view_layer.update()
    s.render.filepath=str((dest/(nome+'.png')).resolve());bpy.ops.render.render(write_still=True)
    g.hide_render=True;g.hide_viewport=True
for g in s.collection.children:g.hide_render=g.hide_viewport=(g.name!=args[0])
bpy.ops.wm.save_as_mainfile(filepath=str((dest/(args[0]+'.blend')).resolve()),compress=True)

