"""Validate actual FBX round trips, skeleton, normalized weights and deformations."""
from pathlib import Path
import bpy, math
ROOT=Path(__file__).resolve().parents[2]
NAMES={'pelvis','spine','neck','head','jaw',*[s+'_'+b for s in ('l','r') for b in ('arm','fore','hand','hip','shin','foot')]}
TAIL={'tail_base','tail_mid','tail_tip'}
count=0

def check(ok,label):
 global count
 assert ok,label
 count+=1

for key in ('sentinel','moon','ember','tide'):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'guardian_{key}.fbx'))
 rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'];meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(rigs)==len(meshes)==1,key+' one skinned mesh and rig')
 rig,m=rigs[0],meshes[0];check(set(b.name for b in rig.data.bones)==(NAMES|TAIL if key=='tide' else NAMES),key+' exact '+('20' if key=='tide' else '17')+' rig bones')
 check(any(mod.type=='ARMATURE' and mod.object==rig for mod in m.modifiers),key+' genuine armature skin')
 tris=sum(len(p.vertices)-2 for p in m.data.polygons);check(7000<=tris<12000,key+' triangle budget '+str(tris));check(len(m.data.vertices)<8500,key+' vertex budget')
 check(all(p.area>1e-11 for p in m.data.polygons),key+' nondegenerate polygons')
 check(len(m.data.uv_layers)>0,key+' PBR UVs')
 mats={mat.name.split('.')[0] for mat in m.data.materials};check(mats=={'Guardian_'+part for part in ('Shell','Edge','Joint','Horn','Core','Gold')},key+' six PBR slots')
 for v in m.data.vertices:
  assert all(c.group<len(m.vertex_groups) and math.isfinite(c.weight) and c.weight>0 for c in v.groups)
  assert 1<=len(v.groups)<=2 and abs(sum(c.weight for c in v.groups)-1)<1e-4,key+' normalized skin weights'
 count+=1;check(any(len(v.groups)==2 for v in m.data.vertices),key+' actual shared joint blend vertices')
 co=[m.matrix_world@v.co for v in m.data.vertices];low=[min(v[i] for v in co) for i in range(3)];hi=[max(v[i] for v in co) for i in range(3)]
 check(all(math.isfinite(x) for v in co for x in v),key+' finite vertices');check(-.015<low[2]<.06 and 1.90<hi[2]<2.23,key+' metre-scale feet and crown '+str((low,hi)));check(.8<hi[0]-low[0]<1.6,key+' silhouette width')
 # The jaw is forward of pelvis in actual Blender-exported coordinates.
 jaw=rig.matrix_world@rig.data.bones['jaw'].head_local;pelvis=rig.matrix_world@rig.data.bones['pelvis'].head_local;check(jaw.y<pelvis.y-.06,key+' forward orientation anchor')
 for bone in ('spine','head','jaw','l_fore','r_arm','l_shin','r_hip'):
  def snapshot():
   bpy.context.view_layer.update();evaluated=m.evaluated_get(bpy.context.evaluated_depsgraph_get());data=evaluated.to_mesh();out=[v.co.copy() for v in data.vertices];evaluated.to_mesh_clear();return out
  before=snapshot();b=rig.pose.bones[bone];b.rotation_mode='XYZ';b.rotation_euler.x=.37;after=snapshot();n=sum((p-q).length>.0001 for p,q in zip(before,after));check(n>20,key+' genuine deformation '+bone+' '+str(n));b.rotation_euler.x=0
 if key=='tide':
  # Verify the exact three-node chain in the actual reimport, and that
  # tail-only articulation never deforms unrelated humanoid body parts.
  for bone,parent in [('tail_base','pelvis'),('tail_mid','tail_base'),('tail_tip','tail_mid')]:
   check(rig.data.bones[bone].parent.name==parent,'Tide tail chain '+bone)
   count_vertices=sum(any(m.vertex_groups[g.group].name==bone for g in v.groups) for v in m.data.vertices)
   check(count_vertices>=25,'Tide weighted '+bone+' '+str(count_vertices))
  tail_mask=[];pairs={frozenset(p) for p in [('pelvis','tail_base'),('tail_base','tail_mid'),('tail_mid','tail_tip')]}
  for v in m.data.vertices:
   names={m.vertex_groups[g.group].name for g in v.groups}
   if names&TAIL and len(names)==2:check(frozenset(names) in pairs,'Tide adjacent two-weight seam only')
   tail_mask.append(bool(names&TAIL))
  check(sum(tail_mask)>200,'Tide tail geometry allocated independent skin weights')
  before=snapshot()
  for bone,angle in [('tail_base',.28),('tail_mid',-.37),('tail_tip',.43)]:
   pb=rig.pose.bones[bone];pb.rotation_mode='XYZ';pb.rotation_euler.z=angle
  after=snapshot()
  moves=[(p-q).length for p,q in zip(before,after)]
  check(sum(d>.001 for d,v in zip(moves,tail_mask) if v)>150,'Tide real weighted tail sweep')
  check(max(d for d,v in zip(moves,tail_mask) if not v)<.0001,'Tail pose does not drag unrelated body')
  check(max(moves)>.08,'Tide tip visibly articulates')
  # The rear membrane remains over the ground and inside modest skeletal
  # width for a full range of opposing turns. Underwater or land collision
  # is still authoritative on the original character controller.
  for a in range(-4,5):
   for j,bone in enumerate(('tail_base','tail_mid','tail_tip')):
    pb=rig.pose.bones[bone];pb.rotation_euler.z=a*.09*(1+j*.2);pb.rotation_euler.x=.04*math.sin(a+j)
   pose=snapshot();world=[m.matrix_world@p for p,v in zip(pose,tail_mask) if v]
   check(min(p.z for p in world)>.18,'Tide posed tail ground clearance')
   check(max(abs(p.x) for p in world)<.95,'Tide bounded tail lateral reach')
  for bone in TAIL:rig.pose.bones[bone].rotation_euler=(0,0,0)
 print(key,tris,'triangles',len(m.data.vertices),'vertices',len(rig.data.bones),'bones',len(mats),'PBR slots')
code=(ROOT/'unity/Assets/Scripts/Runtime/RealmMonsterArt.cs').read_text();enemy=(ROOT/'unity/Assets/Scripts/Runtime/DemoEnemy.cs').read_text();build=(ROOT/'unity/Assets/Editor/DemoProjectBuilder.cs').read_text()
for phrase in ('SkinQuality.Bone2','p.rockScan','p.slate','Quaternion.AngleAxis','guardian_','joints["jaw"].Move','public void Pose(float time,float stridePhase,float walk,float strikePose,bool winding,bool aggro)'):check(phrase in code,'visual API '+phrase)
for phrase in ('RealmMonsterArt.Build(r,p','RealmMonsterArt.Recognized(species)','monster.PoseLiving(age,stridePhase,walkBlend,strikePose,visualCombat)','e.fauna==null&&e.monster==null'):check(phrase in enemy,'enemy entry point '+phrase)
check('RealmTideTailMotion.Evaluate' in code and 'HasArticulatedTail' in code,'actual Tide animation entry')
check('FaunaModel("guardian_"+kind)' in build,'generic imported bones preserved')
print(count,'guardian geometry, deformation and integration checks passed')
