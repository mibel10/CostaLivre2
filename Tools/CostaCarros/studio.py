import bpy,mathutils,sys,math,os,struct,io
from pathlib import Path
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from coach import *
args=sys.argv[sys.argv.index('--')+1:]
target=Path.cwd()/'renders';target.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=int(os.getenv('CAR_SAMPLES',8));sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.cycles.use_adaptive_sampling=False;sc.cycles.sample_clamp_indirect=1.25
sc.render.resolution_x=1024;sc.render.resolution_y=640;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG'
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Atelier');sc.world.use_nodes=True
sc.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.31,.37,.48,1)
sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.6
def mat(name,c,m=0,r=.35,coat=.0,e=0):
    t=bpy.data.materials.new(name);t.use_nodes=True
    b=t.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*c,1);b.inputs['Metallic'].default_value=m;b.inputs['Roughness'].default_value=r;b.inputs['Coat Weight'].default_value=coat
    if e:b.inputs['Emission Color'].default_value=(*c,1);b.inputs['Emission Strength'].default_value=e
    return t
def aim(o,d):o.rotation_euler=(mathutils.Vector(d)-o.location).to_track_quat('-Z','Y').to_euler()
def area(p,d,w,h,power,c):
    bpy.ops.object.light_add(type='AREA',location=p);a=bpy.context.object;a.data.shape='RECTANGLE';a.data.size=w;a.data.size_y=h;a.data.energy=power;a.data.color=c;aim(a,d)
bpy.ops.mesh.primitive_plane_add(size=250,location=(0,0,-.002));bpy.context.object.data.materials.append(mat('Basalt',(.058,.069,.084),.28,.37))
area((4,-4,6),(0,0,.51),5,1.75,485,(1,.88,.75))
area((-4,3,3.7),(0,0,.7),6,1.4,610,(.62,.84,1))
area((.2,1,7),(0,0,.55),6,1.6,325,(1,1,1))
area((4,4,2.4),(0,0,.7),4,.45,180,(.75,.81,1))
area((-2,-5,2.9),(0,0,.6),4,.8,240,(1,.85,.57))
bpy.ops.object.camera_add(location=(6.9,-7.7,3.2));cam=bpy.context.object;sc.camera=cam;cam.data.lens=61
palette=[(.025,.29,.35),(.91,.177,.018),(.7,.055,.06),(.18,.23,.35),(.86,.05,.024),(.43,.78,.058),(.072,.47,.29),(.45,.026,.132),(.57,.55,.46),(.385,.86,.012),(.86,.221,.043),(.225,.038,.137)]
def xyz(q):return (q[0],-q[2],q[1])
for name in args:
    color=palette[list(P).index(name)]
    body=mat(name,color,.48,.245,.67)
    steel=mat('Machined',(.54,.58,.62),.8,.29)
    dark=mat('Black',(.009,.014,.021),.27,.32)
    mats=[body,mat('Glass',(.017,.046,.073),.63,.115,.7),dark,steel,mat('LED',(.7,.87,1),.12,.18,.4,2),mat('Tail',(.95,.006,.003),.24,.18,.28,.76),mat('Ivory',(.86,.73,.51),.16,.35),dark,body,dark,mat('Rubber',(.015,.018,.021),.03,.57),steel,mat('Rotor',(.079,.088,.099),.72,.43),body,body,mat('Trim',(.03,.04,.051),0,.53)]
    group=bpy.data.collections.new(name);sc.collection.children.link(group)
    scale=(.88,.84,1.04) if name=='Compact' else (1.03,1.12,1.04) if name=='Executive' else (1,1,1)
    base=bpy.data.objects.new(name,None);group.objects.link(base);base.scale=scale
    f=io.BytesIO((OUT/('Orla'+name+'.bytes')).read_bytes())
    def read(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
    sig,num=read('4sH')
    piv={}
    def pivot(key,point):
        if key not in piv:
            p=bpy.data.objects.new(key,None);group.objects.link(p);p.parent=base;p.location=xyz(point);piv[key]=p
        return piv[key]
    for i in range(num):
        k,attach,x,y,z,n,nt=read('BB3fHI')
        data=[read('6h') for _ in range(n)];verts=[xyz(mul(q[:3],.001)) for q in data];norms=[xyz(mul(q[3:],1/32767)) for q in data];ind=read('%dH'%nt)
        if k==16:continue # optional workshop stripe, not visible with stock paint
        m=bpy.data.meshes.new(names[k]);m.from_pydata(verts,[],list(zip(*[iter(ind)]*3)));m.update()
        assert not m.validate(verbose=True)
        for p in m.polygons:p.use_smooth=True
        m.normals_split_custom_set_from_vertices(norms)
        m.materials.append(mats[k])
        for a in ((-1,1) if attach>=3 else (0,)):
            obj=bpy.data.objects.new(names[k],m);group.objects.link(obj)
            s=-1 if attach in (1,3) else 1
            if attach>=3:
                parent=pivot('Wheel%d_%d'%(s,a),(s*.93,.35,a*(1.5 if name=='Executive' else 1.4)))
                offset=(0,0,0)
            elif attach:
                offset=(s*(.88 if name=='Voluta' else 1.01 if name in ('Arraia','Track','Super','Vertice','Vento') else .98),.63,.65)
                parent=pivot('Door%d'%s,offset)
            else:parent=base;offset=(0,0,0)
            obj.parent=parent;obj.location=xyz(sub((x,y,z),offset))
    assert f.read()==b''
    for view,coord in [('Front',(6.44,-7.5,3.18)),('Rear',(-6.31,7.78,2.67))]:
        cam.location=coord;aim(cam,(0,0,.75 if name=='Kombi' else .665));sc.render.filepath=str(target/(name+view+'.png'))
        if view=='Front' or len(args)<=2 or os.getenv('BOTH'):bpy.ops.render.render(write_still=True)
    group.hide_render=True;group.hide_viewport=True
for c in sc.collection.children:
    c.hide_render=c.hide_viewport=(c.name!=args[0])
cam.location=(6.44,-7.5,3.18);aim(cam,(0,0,.665))
bpy.ops.wm.save_as_mainfile(filepath=str(target/('Orla'+str(len(args))+'.blend')),compress=True)


