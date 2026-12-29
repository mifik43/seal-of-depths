"""Read the generated FBX files back through Blender and verify their geometry."""
from pathlib import Path
import bpy, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[2]
count=0

def check(ok,label):
    global count
    assert ok,label
    count+=1

for style in ('adventurer','veteran','scholar','artisan'):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'realm_portrait_{style}.fbx'))
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(objs)==1,style+' one renderer')
    o=objs[0];v=[o.matrix_world@x.co for x in o.data.vertices];faces=[list(x.vertices) for x in o.data.polygons];tris=sum(len(x)-2 for x in faces)
    check(3000<=tris<=3900,style+' triangle budget')
    check(all(math.isfinite(x) for pt in v for x in pt),style+' finite coordinates')
    lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
    check(.32<hi[2]-lo[2]<.36,style+' portrait scaled to head height')
    check(.19<hi[0]-lo[0]<.24 and .23<hi[1]-lo[1]<.28,style+' anatomically plausible dimensions')
    mats=[m.name for m in o.data.materials]
    for label in ('Skin','Lip','Hair','Strand','Sclera','Iris','Pupil'):
        check(any('Portrait'+label in m for m in mats),style+' '+label+' material')
    skinfaces=[list(f.vertices) for f in o.data.polygons if 'PortraitSkin' in mats[f.material_index] or 'PortraitLip' in mats[f.material_index] or 'PortraitLid' in mats[f.material_index]]
    skin=BVHTree.FromPolygons(v,skinfaces)
    for label,maxdist in [('Sclera',.012),('Iris',.021),('Pupil',.023),('Hair',.071),('Strand',.073)]:
        pts={i for f in o.data.polygons if 'Portrait'+label in mats[f.material_index] for i in f.vertices}
        check(bool(pts),style+' '+label+' mesh nonempty')
        distances=[skin.find_nearest(v[i])[3] for i in pts]
        check(max(distances)<maxdist,style+' '+label+' rigid head attachment distances '+str(max(distances)))
    print(style,'FBX reimport',tris,'triangles',len(mats),'material slots','height',round(hi[2]-lo[2],4))
# Static backwards API check in addition to geometric reimport.
cs=(ROOT/'unity/Assets/Scripts/Runtime/RealmVisualAvatar.cs').read_text()
for marker in ('public void Pose(float stride,float attack,bool guarding,bool flying)','public Transform RightHand','public Transform LeftHand','public Transform RightArm','public Transform LeftArm','public Transform LeftLeg','public Transform RightLeg','public Transform Head','Style style=Style.Adventurer','renderer.bones=avatar.bones','model=Instantiate(prefab,holder.transform,false)','Geometry.Group("Detailed imperial portrait",Head,Vector3.zero)','localScale*=HeadHeight','const float HeadHeight=.306f','renderer.sharedMesh=cachedBodies[slot]'):
    check(marker in cs,'unchanged runtime contract '+marker)
print(count,'portrait geometry and API checks passed')
