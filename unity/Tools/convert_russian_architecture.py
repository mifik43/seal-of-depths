"""Reproduce the reviewed static architectural GLBs as native Unity FBX resources.
No network, no Blender source dependency. Validate FBX roundtrip metre bounds,
mesh winding/normals/UVs and actual surface triangle counts. Materials and
embedded albedo bytes are extracted from original glTF PBR declarations.
"""
import bpy,json,struct,hashlib,math,re
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'SourceAssets/RussianArchitecture'
OUT=ROOT/'Assets/Resources/Models';TEX=ROOT/'Assets/Resources/Textures'
KINDS=('house','market','smithy','mansion','hotel','house2','shop','fountain','bench','lamp','palacecentral','palacewestconnector','palaceeastconnector','palacewestwing','palaceeastwing','palacecourt','ochre','brickmerchant','temple','atelier','izba','tavern','merchantbay','artisanshop','apothecary','millbody','millrotor','bakery','stable','bathhouse','packhouse','fishexchange','townhouse','watertower','insurance','creammansion','drytimber','drybrick','yardhouse','plasterhouse','archivehouse','treasuryhouse','waterembassy','skyembassy','westoffice','marketoffice','roadinn','potterhouse','weaverhouse','carpenterhouse','plainhouse','refredmanor','refturquoise','reflogmanor','emeraldmanor','oldbalcony','bluehut','roundcarvedhome','joinedloghouse','darkwoodchapel','carvedcourt','stoneguesthall','goldizba','glazedveranda','steepgabledwelling','porchcottage')
KINDS+=('raisedgranary','saltshed','honeyhouse','postmill','villagepottery','villagebakery','gildedoffice',)
EXPECTED={'house':(59465,19572,4864),'market':(26980,9348,8460),'smithy':(25426,4170,2590),'mansion':(53988,19816,8692),'hotel':(51128,19532,8512),'house2':(46862,12918,6934),'shop':(48412,17580,4408),'fountain':(12114,7586,4678),'bench':(5804,2384,880),'lamp':(4424,2572,1032),'palacecentral':(27364,8684,3616),'palacewestconnector':(40548,13440,3420),'palaceeastconnector':(40548,13440,3420),'palacewestwing':(42632,14008,3732),'palaceeastwing':(42632,14008,3732),'palacecourt':(12,12,12),'ochre':(12340,5568,3868),'brickmerchant':(32742,14646,8962),'temple':(57328,24652,12524),'atelier':(29176,11440,5548),'izba':(20852,6336,2344),'tavern':(21250,8918,4970),'merchantbay':(53032,10052,7332),'artisanshop':(35892,4872,4204),'apothecary':(38416,7300,3788),'millbody':(11188,1748,1188),'millrotor':(1060,412,268),'bakery':(25964,2700,1988),'stable':(19844,2636,1972),'bathhouse':(37114,4258,2806),'packhouse':(36400, 3624, 2696),'fishexchange':(28448, 2808, 2044),'townhouse':(34460, 4952, 4212),'watertower':(35856, 4560, 3532),'insurance':(21928, 3016, 2660),'creammansion':(49560, 5804, 4996),'drytimber':(34464, 3280, 2352),'drybrick':(38852, 3612, 2780),'yardhouse':(29756, 3672, 2920),'plasterhouse':(19316, 2396, 2088),'archivehouse':(50328, 5776, 4748),'treasuryhouse':(20732, 2604, 2344),'waterembassy':(40934, 6046, 5290),'skyembassy':(47954, 6370, 6014),'westoffice':(35612, 3140, 2448),'marketoffice':(25308, 2524, 1916),'roadinn':(29244, 4404, 3536),'potterhouse':(30416, 3596, 2632),'weaverhouse':(23552, 3508, 2800),'carpenterhouse':(16276, 2492, 2132),'plainhouse':(12128, 1584, 1312),'refredmanor': (27576, 15040, 7272), 'refturquoise': (19740, 12604, 6788), 'reflogmanor': (14268, 9948, 5648),'emeraldmanor': (14916, 7516, 3668), 'oldbalcony': (8020, 4744, 2876), 'bluehut': (4864, 3000, 1796)}
EXPECTED.update({'roundcarvedhome': (6968, 4504, 2504), 'joinedloghouse': (12844, 6492, 3380), 'darkwoodchapel': (18000, 9568, 4452)})
EXPECTED.update({'carvedcourt': (25092, 14900, 7664), 'stoneguesthall': (8834, 5642, 2918)})
EXPECTED.update({'goldizba': (6572, 3460, 2020), 'glazedveranda': (5864, 3604, 2200), 'steepgabledwelling': (6508, 3268, 1856), 'porchcottage': (5412, 3484, 1864)})
EXPECTED.update({'raisedgranary': (2284, 1624, 928), 'saltshed': (2696, 1772, 1112), 'honeyhouse': (4520, 2944, 1632), 'postmill': (2964, 2116, 1520), 'villagepottery': (4248, 2984, 1684), 'villagebakery': (3196, 2196, 1424), 'gildedoffice': (10524, 5812, 2756)})
DOC={}
def sha(b):return hashlib.sha256(b).hexdigest()
def canonical(s):
 s=re.sub(r'\.\d+$','',s).replace('-','_');assert re.fullmatch('[a-z0-9_]+',s),s;return s
def glb(path):
 raw=path.read_bytes();assert raw[:4]==b'glTF';length,typ=struct.unpack_from('<I4s',raw,12);assert typ==b'JSON'
 j=json.loads(raw[20:20+length]);start=20+length;size,typ=struct.unpack_from('<I4s',raw,start);assert typ==b'BIN\0'
 return j,raw[start+8:start+8+size],sha(raw)
def materials(kind,path):
 j,b,h=glb(path);result={}
 for mat in j['materials']:
  key=('palace' if kind.startswith('palace') else kind)+'_'+canonical(mat['name']);p=mat.get('pbrMetallicRoughness',{});tex=''
  ref=p.get('baseColorTexture')
  if ref:
   image=j['images'][j['textures'][ref['index']]['source']];assert image['mimeType']=='image/png'
   v=j['bufferViews'][image['bufferView']];data=b[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']]
   assert data[:8]==b'\x89PNG\r\n\x1a\n';tex='ru_albedo_'+sha(data)[:14]
   f=TEX/(tex+'.png')
   if f.exists():assert f.read_bytes()==data
   else:f.write_bytes(data)
  c=p.get('baseColorFactor',[1,1,1,1]);em=mat.get('emissiveFactor',[0,0,0]);strength=mat.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',1)
  d=dict(key=key,texture=tex,color=c[:3],roughness=float(p.get('roughnessFactor',1)),metallic=float(p.get('metallicFactor',1)),emission=em,emissionStrength=float(strength),doubleSided=bool(mat.get('doubleSided',False)))
  assert all(math.isfinite(x) for x in d['color']+d['emission']+[d['roughness'],d['metallic'],d['emissionStrength']])
  if mat.get('alphaMode','OPAQUE')=='BLEND':
   assert 0 < c[3] < 1 and math.isfinite(c[3]);d['transparent']=True;d['opacity']=c[3]
  else:assert mat.get('alphaMode','OPAQUE')=='OPAQUE' and c[3]==1
  old=DOC.get(key)
  if old is not None and old!=d:
   # The rebuilt lower LOD maps can be equivalently encoded but pixel bytes
   # differ across png implementation. Retain the reviewed near map; physical
   # glTF factors must be identical across tiers.
   compare=lambda m:{k:v for k,v in m.items() if k!='texture'}
   assert compare(old)==compare(d),(key,old,d)
   if kind.startswith('palace'): assert old==d,(key,'palace shared material/map must be byte-identical')
  else:DOC[key]=d
  result[canonical(mat['name'])]=key
 return result,h
def clear():
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 for m in list(bpy.data.materials):bpy.data.materials.remove(m)
 for i in list(bpy.data.images):
  if i.users==0:bpy.data.images.remove(i)
def bounds(obs):
 pts=[o.matrix_world@Vector(v) for o in obs for v in o.bound_box]
 return tuple(min(p[i] for p in pts) for i in range(3)),tuple(max(p[i] for p in pts) for i in range(3))
def measure(obs):
 tris=0;bad=0;wrong=0
 for o in obs:
  me=o.data;assert not me.validate(verbose=False,clean_customdata=False),(o.name,'invalid mesh')
  assert me.uv_layers and len(me.uv_layers[0].data)==len(me.loops),(o.name,'UV missing')
  me.calc_loop_triangles();tris+=len(me.loop_triangles)
  for t in me.loop_triangles:
   a,b,c=[me.vertices[i].co for i in t.vertices];n=(b-a).cross(c-a)
   if n.length<1e-10:bad+=1;continue
   if not math.isfinite(n.length):raise RuntimeError('nonfinite normal')
   if n.normalized().dot(t.normal)<.99:wrong+=1
  assert all(math.isfinite(x) for v in me.vertices for x in (*v.co,*v.normal)),o.name
 assert wrong==0,wrong
 # Some original UV-split trim tips have microscopic degenerate triangles.
 # Report them explicitly; never permit a structural corruption.
 assert bad<=max(30,int(tris*.005)),(bad,tris)
 return tris,bad
def anchors():
 for name,pos in [('ru_axis_origin',(0,0,0)),('ru_axis_x',(1,0,0)),('ru_axis_front',(0,-1,0)),('ru_axis_up',(0,0,1))]:
  e=bpy.data.objects.get(name)
  if e is None:
   e=bpy.data.objects.new(name,None);bpy.context.scene.collection.objects.link(e);e.location=pos;e.empty_display_size=.01
  else:assert e.type=='EMPTY' and (e.matrix_world.translation-Vector(pos)).length<.001,(name,'original marker position')
  e.select_set(True)
def convert(kind,lod):
 name=f'{kind}_{lod}';src=SRC/(name+'.glb')
 mapping,digest=materials(kind,src);clear()
 bpy.ops.import_scene.gltf(filepath=str(src))
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(obs)==len(mapping)
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:
  assert len(o.data.materials)==1,o.name
  key=mapping[canonical(o.data.materials[0].name)];o.name='seal_ru_'+key;o.data.name=o.name
  o.select_set(True)
 old=measure(obs);assert old[0]==EXPECTED[kind][lod],(name,old)
 bpy.context.view_layer.update();oldb=bounds(obs);anchors()
 bpy.context.view_layer.objects.active=obs[0]
 f=OUT/('ru_'+name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,path_mode='STRIP',bake_anim=False)
 clear();bpy.ops.import_scene.fbx(filepath=str(f));bpy.context.view_layer.update()
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(obs)==len(mapping)
 new=measure(obs);newb=bounds(obs);assert old[0]==new[0] and all(abs(oldb[i][j]-newb[i][j])<.012 for i in range(2) for j in range(3)),(name,old,new,oldb,newb)
 for a in ('origin','x','front','up'):assert bpy.data.objects.get('ru_axis_'+a),name
 assert all(o.name.startswith('seal_ru_') for o in obs)
 print('RUSSIAN ARCH',name,new[0],'triangles',len(obs),'materials',new[1],'micro-degenerates',round(f.stat().st_size/1024),'KiB',flush=True)
 return {'name':name,'sha256':digest,'triangles':new[0],'materialGroups':len(obs),'bounds':oldb,'microDegenerates':new[1]}
if __name__=='__main__':
 OUT.mkdir(parents=True,exist_ok=True);TEX.mkdir(parents=True,exist_ok=True)
 levels=[convert(k,l) for k in KINDS for l in range(3)]
 (OUT/'ru_building_materials.json').write_text(json.dumps({'materials':list(DOC.values()),'levels':levels},indent=2)+'\n')
 print(f'RUSSIAN ARCHITECTURE: all {len(levels)} native FBX round-trips verified',flush=True)
