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
KINDS=('house','market','smithy','mansion','hotel','house2','shop','fountain','bench','lamp','palacecentral','palacewestconnector','palaceeastconnector','palacewestwing','palaceeastwing','palacecourt','ochre','brickmerchant','temple','atelier','izba','tavern')
EXPECTED={'house':(59465,19572,4864),'market':(26980,9348,8460),'smithy':(25426,4170,2590),'mansion':(53988,19816,8692),'hotel':(51128,19532,8512),'house2':(46862,12918,6934),'shop':(48412,17580,4408),'fountain':(12114,7586,4678),'bench':(5804,2384,880),'lamp':(4424,2572,1032),'palacecentral':(27364,8684,3616),'palacewestconnector':(40548,13440,3420),'palaceeastconnector':(40548,13440,3420),'palacewestwing':(42632,14008,3732),'palaceeastwing':(42632,14008,3732),'palacecourt':(12,12,12),'ochre':(12340,5568,3868),'brickmerchant':(32742,14646,8962),'temple':(57328,24652,12524),'atelier':(29176,11440,5548),'izba':(20852,6336,2344),'tavern':(21250,8918,4970)}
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
