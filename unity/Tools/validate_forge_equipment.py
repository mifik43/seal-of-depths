"""FBX round-trip geometry, meter scales, material/mesh and integration checks."""
from pathlib import Path
import bpy, math
ROOT=Path(__file__).resolve().parents[2]
# Expected bounds in Blender world after authored Unity coordinates export/reimport.
assets={
 'saber':(.20,.36,.95,1.15,{'Steel','Edge','Bronze','Leather','Dark'}),
 'bow':(.09,.24,.96,1.04,{'Wood','Ivory','Bronze','Leather','Dark'}),
 'hammer':(.49,.57,.88,.99,{'Wood','Steel','Bronze','Leather','Dark'}),
 'staff':(.17,.24,1.18,1.28,{'Wood','Crystal','Bronze','Leather','Dark'}),
 'shield':(.47,.54,.67,.75,{'Red','Steel','Bronze','Dark','Leather'}),
 'helmet':(.23,.31,.25,.34,{'Steel','Bronze'}),
 'anvil':(.74,.78,.82,.86,{'Steel','Edge','Dark'}),
 'glove':(.12,.17,.38,.43,{'Leather','Cloth','Bronze','Dark'})}
count=0

def check(ok,label):
 global count
 assert ok,label
 count+=1

for key,(minw,maxw,minh,maxh,materials) in assets.items():
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'forge_{key}.fbx'))
 objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(objs)==1,key+' one combined mesh')
 m=objs[0];verts=[m.matrix_world@v.co for v in m.data.vertices];lo=[min(v[i] for v in verts) for i in range(3)];hi=[max(v[i] for v in verts) for i in range(3)];width=hi[0]-lo[0];height=hi[2]-lo[2]
 n=sum(len(f.vertices)-2 for f in m.data.polygons)
 check(100<n<4200,key+' mobile triangle ceiling')
 check(minw<=width<=maxw,key+' width '+str(width));check(minh<=height<=maxh,key+' height '+str(height))
 check(all(math.isfinite(x) for v in verts for x in v),key+' finite vertices')
 check(all(p.area>1e-10 for p in m.data.polygons),key+' nondegenerate polys')
 check(len(m.data.uv_layers)>0,key+' UV map')
 matnames={a.name.removeprefix('Forge_').split('.')[0] for a in m.data.materials};check(materials<=matnames,key+' PBR assignments '+str(matnames));check(len(matnames)<=6,key+' draw-call budget')
 if key in ('saber','bow','hammer','staff','glove'):
  check(lo[2]<0<hi[2] and lo[0]<0<hi[0] and lo[1]<0<hi[1],key+' grip located at attachment origin')
 if key=='helmet':check(.09<lo[2]<.16 and .38<hi[2]<.45,'helmet skull placement')
 if key=='anvil':check(abs(lo[2])<.001,'anvil rests on terrain')
 print(key,n,'triangles',len(matnames),'slots',tuple(round(x,3) for x in lo),tuple(round(x,3) for x in hi))
code=(ROOT/'unity/Assets/Scripts/Runtime/RealmForgeArt.cs').read_text();hero=(ROOT/'unity/Assets/Scripts/Runtime/FirstPersonHero.cs').read_text();npc=(ROOT/'unity/Assets/Scripts/Runtime/RealmMarketActor.cs').read_text();enemy=(ROOT/'unity/Assets/Scripts/Runtime/DemoEnemy.cs').read_text()
for marker in ('Resources.Load<GameObject>("Models/forge_"+key)','renderer.sharedMaterials=mats','ShadowCastingMode.Off','ViewPose(RealmClass c,float progress,bool guarding,float time)'):check(marker in code,'visual API '+marker)
for marker in ('RealmForgeArt.Key(c.Class)','RealmForgeArt.ViewGrip(view.transform,palette)','RealmForgeArt.ViewPose(','RealmForgeArt.Build("saber",hero.bodyArm'):check(marker in hero,'hero integration '+marker)
for marker in ('RealmForgeArt.Build("helmet",e.avatar.Head','RealmForgeArt.Build("shield",e.avatar.LeftHand'):check(marker in enemy,'enemy integration '+marker)
for marker in ('RealmForgeArt.Build("anvil",station','RealmForgeArt.Build("hammer",actor.tool'):check(marker in npc,'craft integration '+marker)
print(count,'forge geometry and integration checks passed')
