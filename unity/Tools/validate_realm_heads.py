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

for style in ('adventurer','veteran','scholar','artisan','adventurer_natural'):
    natural=style=='adventurer_natural'
    eye_n=20 if natural else 12;hair_n=72 if natural else 52
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'realm_portrait_{style}.fbx'))
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(objs)==1,style+' one renderer')
    o=objs[0];v=[o.matrix_world@x.co for x in o.data.vertices];faces=[list(x.vertices) for x in o.data.polygons];tris=sum(len(x)-2 for x in faces)
    check(5000<=tris<=6500 if natural else 3000<=tris<=3900,style+' triangle budget')
    check(all(math.isfinite(x) for pt in v for x in pt),style+' finite coordinates')
    lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
    check(.32<hi[2]-lo[2]<.36,style+' portrait scaled to head height')
    check(.19<hi[0]-lo[0]<.24 and .23<hi[1]-lo[1]<.28,style+' anatomically plausible dimensions')
    mats=[m.name for m in o.data.materials]
    for label in (('Skin','Lip','Lid','Hair','Strand','Sclera','Iris','Pupil','Brow') if natural else ('Skin','Lip','Hair','Strand','Sclera','Iris','Pupil')):
        check(any('Portrait'+label in m for m in mats),style+' '+label+' material')
    skinfaces=[list(f.vertices) for f in o.data.polygons if 'PortraitSkin' in mats[f.material_index] or 'PortraitLip' in mats[f.material_index] or 'PortraitLid' in mats[f.material_index]]
    skin=BVHTree.FromPolygons(v,skinfaces)
    for label,maxdist in [('Sclera',.012),('Iris',.021),('Pupil',.023),('Hair',.071),('Strand',.073)]:
        pts={i for f in o.data.polygons if 'Portrait'+label in mats[f.material_index] for i in f.vertices}
        check(bool(pts),style+' '+label+' mesh nonempty')
        distances=[skin.find_nearest(v[i])[3] for i in pts]
        check(max(distances)<maxdist,style+' '+label+' rigid head attachment distances '+str(max(distances)))
    # Real continuous scalp rather than separate ornaments on the crown.
    # The only open contour of this one surface is embedded in the skull;
    # eyebrows and (for the two bearded residents) beard remain independent.
    from collections import Counter,defaultdict
    hair_faces=[f for f in o.data.polygons if any(role in mats[f.material_index] for role in ('PortraitHair','PortraitStrand'))]
    adjacency=defaultdict(set)
    for f in hair_faces:
        for a,b in zip(f.vertices,(*f.vertices[1:],f.vertices[0])):
            adjacency[a].add(b);adjacency[b].add(a)
    remaining=set(adjacency);components=[]
    while remaining:
        first=remaining.pop();comp={first};queue=[first]
        while queue:
            for i in adjacency[queue.pop()]:
                if i in remaining:remaining.remove(i);comp.add(i);queue.append(i)
        components.append(comp)
    crowns=[c for c in components if max(v[i].z for i in c)>.205]
    check(len(crowns)==1,style+' one connected crown with no detached overlays')
    crown=crowns[0];cap_faces=[f for f in hair_faces if all(i in crown for i in f.vertices)]
    check(sum(len(f.vertices)-2 for f in cap_faces)==(1368 if natural else 780),style+' authored crown triangle budget')
    edges=Counter(tuple(sorted((a,b))) for f in cap_faces for a,b in zip(f.vertices,(*f.vertices[1:],f.vertices[0])))
    check(all(n<=2 for n in edges.values()),style+' scalp manifold edges')
    boundary=[edge for edge,n in edges.items() if n==1]
    degrees=Counter(i for edge in boundary for i in edge)
    check(len(boundary)==hair_n and len(degrees)==hair_n and set(degrees.values())=={2},style+' single closed hairline contour')
    attachments=[skin.find_nearest(v[i])[3] for i in degrees]
    check(max(attachments)<.018,style+' root contour hugs actual skin '+str(max(attachments)))
    active=o.data.uv_layers.active;check(active is not None,style+' actual hair-direction UV layer')
    uv_cap=[tuple(active.data[i].uv) for f in cap_faces for i in f.loop_indices]
    check(all(math.isfinite(a) and -.00001<=a<=1.00001 for p in uv_cap for a in p),style+' bounded crown UV coordinates')
    check(all(max(p[i] for p in uv_cap)-min(p[i] for p in uv_cap)>.98 for i in range(2)),style+' full directional texture domain')
    def uv_area(f):
        pts=[tuple(active.data[i].uv) for i in f.loop_indices]
        return abs(sum(a[0]*b[1]-a[1]*b[0] for a,b in zip(pts,pts[1:]+pts[:1])))*.5
    check(sum(uv_area(f)>1e-8 for f in cap_faces)==(648 if natural else 364),style+' full textured crown (only buried edge has collapsed UVs)')
    # The central forehead remains clear of the eyes and eyebrows.
    check(all(v[i].z>.195 for i in crown if abs(v[i].x)<.074 and v[i].y>.060),style+' no hair obscures central face landmarks')
    # Verify an actual imported FBX blendshape, rather than a shader/overlay.
    shapes=o.data.shape_keys;check(shapes is not None,style+' native eyelid morph')
    keys=shapes.key_blocks;check('Blink' in keys,style+' named blink channel')
    basis=keys[0];blink=keys['Blink'];moved={i for i in range(len(v)) if (blink.data[i].co-basis.data[i].co).length>1e-6}
    eye={i for f in o.data.polygons if any(role in mats[f.material_index] for role in ('PortraitSclera','PortraitIris','PortraitPupil')) for i in f.vertices}
    lid={i for f in o.data.polygons if 'PortraitLid' in mats[f.material_index] for i in f.vertices}
    cap={i for i in moved if i not in eye|lid}
    check(eye<=moved and len(cap)==78,style+' only eye, rim and lid membrane move')
    check(all(.150<v[i].z<.170 and .019<abs(v[i].x)<.061 for i in cap),style+' membrane remains inside eye region')
    check(len(moved)==(318 if natural else 254) and len(eye)==(162 if natural else 98),style+' expected morph budget '+str(len(moved)))
    # Real continuous eye geometry: pupils, irises and sclera share mesh
    # edges, never separate layered discs. Confirm the whole anatomy and
    # radial texture field directly after native FBX export/reimport.
    eye_faces=[f for f in o.data.polygons if all(i in eye for i in f.vertices)]
    eye_role=lambda f:next(r for r in ('Sclera','Iris','Pupil') if 'Portrait'+r in mats[f.material_index])
    for side in (-1,1):
        pts=[i for i in eye if side*v[i].x>0];closed=[o.matrix_world@blink.data[i].co for i in pts]
        height=max(v[i].z for i in pts)-min(v[i].z for i in pts)
        shut=max(p.z for p in closed)-min(p.z for p in closed)
        check(shut<height*.20,style+' closed eyes height reduced by 80%')
        check(all((p-o.matrix_world@basis.data[i].co).length<.034 for p,i in zip(closed,pts)),style+' bounded deformation')
        polys=[f for f in eye_faces if all(side*v[i].x>0 for i in f.vertices)]
        check(len(pts)==1+4*eye_n and sum(len(f.vertices)-2 for f in polys)==7*eye_n,style+' one compact convex eye')
        check(all(f.area>1e-10 for f in polys),style+' no degenerate eye surface')
        e_roles=defaultdict(list);adj=defaultdict(set)
        for f in polys:
            for a,b in zip(f.vertices,(*f.vertices[1:],f.vertices[0])):
                e_roles[tuple(sorted((a,b)))].append(eye_role(f));adj[a].add(b);adj[b].add(a)
        remaining=set(pts);first=remaining.pop();q=[first]
        while q:
            for node in adj[q.pop()]:
                if node in remaining:remaining.remove(node);q.append(node)
        check(not remaining and all(len(roles)<=2 for roles in e_roles.values()),style+' contiguous manifold eye')
        check(sum(set(r)=={'Pupil','Iris'} for r in e_roles.values())==eye_n,style+' pupil/iris seams share edges')
        check(sum(set(r)=={'Iris','Sclera'} for r in e_roles.values())==eye_n,style+' iris/sclera seams share edges')
        iris_faces=[f for f in polys if eye_role(f)=='Iris'];iris_uv=[tuple(active.data[i].uv) for f in iris_faces for i in f.loop_indices]
        check(len(iris_faces)==eye_n and all(uv_area(f)>1e-6 for f in iris_faces),style+' real annular texture coordinates')
        check(all(-1e-5<=u<=1.00001 for p in iris_uv for u in p) and all(max(p[i] for p in iris_uv)-min(p[i] for p in iris_uv)>.98 for i in range(2)),style+' full radial iris texture domain')
    # Visibility through actual imported face, at three viewing angles. The
    # open pupil must be visible (0.43 partly buried the black pupil in the
    # socket's rear surface); eye surfaces must vanish at closure. Test half
    # blink too: not merely hiding the material in the C# runtime.
    projected={}
    for amount in (0,.5,1):
        coords=[o.matrix_world@a.co.lerp(b.co,amount) for a,b in zip(basis.data,blink.data)]
        scene=BVHTree.FromPolygons(coords,faces)
        for side in (-1,1):
            for deg in (-25,0,25):
                direction=Vector((math.sin(math.radians(deg)),math.cos(math.radians(deg)),0));seen=Counter()
                for iz in range(151,169):
                    for ix in range(20,61):
                        p,n,f,d=scene.ray_cast(Vector((ix*.001*side,.093,iz*.001))+direction*.20,-direction,.45)
                        if p is not None:
                            mat=mats[o.data.polygons[f].material_index]
                            for role in ('Sclera','Iris','Pupil'):
                                if 'Portrait'+role in mat:seen[role]+=1
                tag=(side,deg)
                if amount==0:
                    check(seen['Pupil']>=14 and seen['Iris']>=58 and seen['Sclera']>=120,style+' visible coherent gaze '+str(tag)+str(seen))
                    projected[tag]=sum(seen.values())
                elif amount==.5:
                    check(0<seen['Pupil'] and 0<sum(seen.values())<.6*projected[tag],style+' actual partial eye occlusion '+str(tag)+str(seen))
                else:
                    check(sum(seen.values())==0,style+' fully covered eyes '+str(tag)+str(seen))
    check(blink.value==0,style+' default eyes open')
    print(style,'FBX reimport',tris,'triangles',len(mats),'material slots','height',round(hi[2]-lo[2],4))
# Detailed natural head keeps the same original CC0 anatomy/UV basis;
# compare against the existing source face, allowing only subtle sculpting
# and finer retopology instead of claiming deliberately changed meshes equal.
def anatomical_face(name):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(ROOT/'unity/Assets/Resources/Models'/f'{name}.fbx'))
    o=next(o for o in bpy.context.scene.objects if o.type=='MESH');coords=[o.matrix_world@v.co for v in o.data.vertices]
    uv=o.data.uv_layers.active;roles=[m.name for m in o.data.materials]
    faces=[f for f in o.data.polygons if 'PortraitSkin' in roles[f.material_index] or 'PortraitLip' in roles[f.material_index]]
    points={i for f in faces for i in f.vertices}
    return coords,points,[tuple(f.vertices) for f in faces],[(roles[f.material_index],tuple(uv.data[j].uv)) for f in o.data.polygons for j in f.loop_indices],len(o.data.materials)
base=anatomical_face('realm_portrait_adventurer');natural=anatomical_face('realm_portrait_adventurer_natural')
ref=BVHTree.FromPolygons(natural[0],natural[2]);distances=[ref.find_nearest(base[0][i])[3] for i in base[1]]
check(max(distances)<.010 and sum(distances)/len(distances)<.0025,'refined head retains original facial anatomy identity')
check(len(natural[1])>len(base[1])*1.3,'actual additional anatomical facial resolution rather than texture alone')
check(natural[4]==9,'detailed scalp, eyes and softer brow share one nine-slot renderer')
skin_uv=[uv for role,uv in natural[3] if any('Portrait'+part in role for part in ('Skin','Lip','Lid'))]
check(len(skin_uv)>7000 and all(0<=a<=1 for uv in skin_uv for a in uv),'retained source facial UV and projected lids')
check(sum(abs(u)+abs(v)<1e-8 for u,v in skin_uv)==0,'no untextured new skin/lid loops')
from PIL import Image,ImageChops
with Image.open(ROOT/'unity/Assets/Resources/Textures/portrait_campaign_complexion.png') as im, Image.open(ROOT/'godot/assets/faces/guard.webp') as original:
    check(im.size==(1024,1024) and im.mode=='RGB','campaign existing head-only pigment image budget')
    check(ImageChops.difference(im,original.convert('RGB')).getbbox() is None,'lossless decoded existing CC0 source pixels')
# Static backwards API check in addition to geometric reimport.
cs=(ROOT/'unity/Assets/Scripts/Runtime/RealmVisualAvatar.cs').read_text()
for marker in ('public void Pose(float stride,float attack,bool guarding,bool flying)','public Transform RightHand','public Transform LeftHand','public Transform RightArm','public Transform LeftArm','public Transform LeftLeg','public Transform RightLeg','public Transform Head','Style style=Style.Adventurer','renderer.bones=avatar.bones','model=Instantiate(prefab,holder.transform,false)','Geometry.Group("Detailed imperial portrait",Head,Vector3.zero)','localScale*=PortraitHeight','const float HeadHeight=.306f','PortraitHeight=>naturalCivilian?.270f:HeadHeight','renderer.sharedMesh=cachedBodies[slot]'):
    check(marker in cs,'unchanged runtime contract '+marker)
print(count,'portrait geometry and API checks passed')
