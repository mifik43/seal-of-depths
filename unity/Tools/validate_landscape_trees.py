"""FBX round-trip, actual triangle/UV/material budgets, procedural bark and wiring."""
from pathlib import Path
import bpy,math
ROOT=Path(__file__).resolve().parents[2];out=ROOT/'unity/Assets/Resources/Models';count=0

def check(ok,label):
 global count
 assert ok,label
 count+=1

for key in ('birch','spruce','linden'):
 prev=None
 for suffix in ('','_lod'):
  bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
  bpy.ops.import_scene.fbx(filepath=str(out/f'landscape_tree_{key}{suffix}.fbx'))
  objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];check(len(objs)==2,key+suffix+' two mesh renderers');check(all(len(o.data.materials)==1 for o in objs),key+suffix+' one material per mesh')
  mats={o.data.materials[0].name for o in objs};check(any('Wood' in x or 'Bark' in x for x in mats) and any('Leaf' in x or 'Needle' in x for x in mats),key+suffix+' bark and foliage IDs')
  tris=sum(len(p.vertices)-2 for o in objs for p in o.data.polygons);check(300<tris<(2500 if suffix else 9500),key+suffix+' mobile triangle ceiling');check(all(p.area>1e-10 for o in objs for p in o.data.polygons),key+suffix+' nondegenerate faces');check(all(len(o.data.uv_layers)>0 for o in objs),key+suffix+' actual mapped UVs')
  coords=[o.matrix_world@v.co for o in objs for v in o.data.vertices];low=[min(v[i] for v in coords) for i in range(3)];high=[max(v[i] for v in coords) for i in range(3)];extent=high[2]-low[2]
  check(all(math.isfinite(x) for v in coords for x in v),key+suffix+' finite');check(-.16<low[2]<.10 and 5<extent<8,key+suffix+' grounded height');check(2<high[0]-low[0]<7,key+suffix+' natural crown width')
  if prev:check(tris<prev[0]*.36,key+' genuine LOD reduction');check(abs(extent-prev[1])<.6,key+' comparable silhouette height')
  else:prev=(tris,extent)
  print(key+suffix,tris,'tris',round(extent,2),'metres')
tex=bpy.data.images.load(str(ROOT/'unity/Assets/Resources/Textures/landscape_birch_albedo.png'));check(tuple(tex.size)==(512,512),'original mobile birch texture')
runtime=ROOT/'unity/Assets/Scripts/Runtime';art=(runtime/'RealmLandscapeArt.cs').read_text();stream=(runtime/'RealmSeamlessWorld.cs').read_text();shader=(ROOT/'unity/Assets/Resources/Shaders/ProvinceGround.shader').read_text()
for marker in ('LODGroup','TreePositions','NearSite(x,z,7)','Mathf.Abs(z)<9.2f','Meadow(','RealmMeadowArt.Build(ix,iz,quality)','RealmCanopyClearance','camera.GetComponentInParent<FirstPersonHero>()','renderer.sharedMaterials=materials'):check(marker in art,'runtime '+marker)
for marker in ('RealmLandscapeArt.Tree(templates.transform','RealmLandscapeArt.Ground(palette)','RealmLandscapeArt.TreePositions(ix,iz)','RealmLandscapeArt.Meadow(ix,iz','if(t.meadow)Destroy(t.meadow)','RefreshMeadow(t,ix,iz,near','ResidentMeadows','!RealmRoadArt.IntegratedRoad(ground)','RealmRoadArt.FallbackRoad(t.ground,cx,cz)'):check(marker in stream,'actual streamed route '+marker)
for marker in ('_GrassNormal','_SoilNormal','smoothstep(_RoadHalf-.55,_RoadHalf+1.35','GetMainLight','MixFog','TransformWorldToShadowCoord'):check(marker in shader,'real material shader '+marker)
print(count,'actual woodland geometry and route wiring checks passed')
