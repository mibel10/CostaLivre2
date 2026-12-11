import bpy, math
from pathlib import Path
root = Path(__file__).resolve().parents[2]
models = root / 'Assets' / 'HarborPrototype' / 'Resources' / 'Harbor'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(models / 'Walker.fbx'),use_anim=True)
src=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
for o in bpy.context.selected_objects:
 if o.type=='MESH':o.hide_render=True
bpy.ops.import_scene.fbx(filepath=str(models / 'ProtagonistaDio.fbx'),use_anim=False)
dst=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.selected_objects if o.type=='MESH')
names={b.name for b in src.data.bones}
assert {b.name for b in dst.data.bones}==names
diff=0
for b in dst.data.bones:
 sb=src.data.bones[b.name]
 diff=max(diff,max(abs(a-c) for old,new in zip(src.matrix_world@sb.matrix_local,dst.matrix_world@b.matrix_local) for a,c in zip(old,new)))
 assert (b.parent.name if b.parent else None)==(sb.parent.name if sb.parent else None)
print('REST_MAX_MATRIX_DIFF',diff)
assert diff<.00015
mesh.data.calc_loop_triangles()
assert len(mesh.data.loop_triangles)<=35000 and len(mesh.data.materials)==1 and len(mesh.data.color_attributes)>0 and len(mesh.vertex_groups)>=16
for v in mesh.data.vertices:
 w=v.groups
 assert 1<=len(w)<=4 and abs(sum(a.weight for a in w)-1)<.0001 and all(mesh.vertex_groups[a.group].name in names for a in w)
print('MODEL',len(mesh.data.loop_triangles),len(mesh.data.vertices),len(mesh.data.materials),len(mesh.data.color_attributes))
actions={a.name.rsplit('|',1)[-1].lower():a for a in bpy.data.actions if a.name.startswith('skeleton|')}
print('ACTIONS',[a.name for a in bpy.data.actions])
assert src.animation_data is not None
found=0;frames=0
mesh.data.update()
# Validate finite geometry and bounded edge deformation.
restEdges=[(e.vertices[0],e.vertices[1],(mesh.data.vertices[e.vertices[0]].co-mesh.data.vertices[e.vertices[1]].co).length) for e in mesh.data.edges]
def pose(srcAction,t):
 src.animation_data.action=srcAction
 lo,hi=srcAction.frame_range; fr=lo+(hi-lo)*t
 bpy.context.scene.frame_set(math.floor(fr),subframe=fr%1)
 # Convert the absolute evaluated pose to the destination's own object space.
 dstw=dst.matrix_world.inverted()@src.matrix_world
 for b in dst.pose.bones:
  b.matrix=dstw@src.pose.bones[b.name].matrix
  bpy.context.view_layer.update()
 deps=bpy.context.evaluated_depsgraph_get()
 m=mesh.evaluated_get(deps)
 p=[m.matrix_world@v.co for v in m.data.vertices]
 assert len(p)==len(mesh.data.vertices) and all(math.isfinite(q) and abs(q)<4 for v in p for q in v)
 stretching=sorted((p[a]-p[b]).length/l for a,b,l in restEdges if l>.009)
 assert stretching[int(len(stretching)*.99)]<2.2,stretching[int(len(stretching)*.99)]
 return stretching[int(len(stretching)*.99)]
for key in ['idle','walk','run','jump','roll']:
 a=actions.get(key) or next((a for n,a in actions.items() if n.endswith(key)),None)
 assert a is not None,key
 print('CLIP',key,[(t,round(pose(a,t),3)) for t in [.05,.25,.50,.75,.95]])
 found+=1;frames+=5
print('VERIFIED',found,frames)
