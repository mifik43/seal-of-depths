"""Validate actual FBX round trips, skeleton, normalized weights and deformations."""
from pathlib import Path
import bpy, math
ROOT=Path(__file__).resolve().parents[2]
NAMES={'pelvis','spine','neck','head','jaw',*[s+'_'+b for s in ('l','r') for b in ('arm','fore','hand','hip','shin','foot')]}
count=0

def check(ok,label):
 global count
 assert ok,label
 count+=1

for key in ('sentinel','moon','ember','tide'):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'guardian_{key}.fbx'))
 rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'];meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(rigs)==len(meshes)==1,key+' one skinned mesh and rig')
 rig,m=rigs[0],meshes[0];check(set(b.name for b in rig.data.bones)==NAMES,key+' exact 17 rig bones')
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
 print(key,tris,'triangles',len(m.data.vertices),'vertices',len(rig.data.bones),'bones',len(mats),'PBR slots')
code=(ROOT/'unity/Assets/Scripts/Runtime/RealmMonsterArt.cs').read_text();enemy=(ROOT/'unity/Assets/Scripts/Runtime/DemoEnemy.cs').read_text();build=(ROOT/'unity/Assets/Editor/DemoProjectBuilder.cs').read_text()
for phrase in ('SkinQuality.Bone2','p.rockScan','p.slate','Quaternion.AngleAxis','guardian_','joints["jaw"].Move','public void Pose(float time,float stridePhase,float walk,float strikePose,bool winding,bool aggro)'):check(phrase in code,'visual API '+phrase)
for phrase in ('RealmMonsterArt.Build(r,p','RealmMonsterArt.Recognized(species)','monster.PoseLiving(age,stridePhase,walkBlend,strikePose,visualCombat)','e.fauna==null&&e.monster==null'):check(phrase in enemy,'enemy entry point '+phrase)
check('FaunaModel("guardian_"+kind)' in build,'generic imported bones preserved')
print(count,'guardian geometry, deformation and integration checks passed')
