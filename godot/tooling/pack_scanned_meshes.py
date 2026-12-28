import json,struct,io,sys
from pathlib import Path
from PIL import Image
P=Path(sys.argv[1])
OUT=Path(__file__).resolve().parents[1] / 'assets' / 'scanned'
OUT.mkdir(parents=True,exist_ok=True)
samples=sys.argv[2:] or ['modular_fort_01','large_castle_door','wine_barrel_01','rock_face_01','rock_07','wooden_crate_01','tree_stump_01','stone_fire_pit']
for k in samples:
 src=P/'optimized'/k/(k+'.gltf')
 if not src.exists():src=P/k/(k+'.gltf')
 d=json.load(open(src));assert len(d['buffers'])==1
 if k=='modular_fort_01':
  selected=[1,2,12,19]
  d['nodes']=[d['nodes'][i] for i in selected]
  old=d['meshes'];d['meshes']=[]
  for n in d['nodes']:
   n.pop('translation',None);n['mesh'],old_id=len(d['meshes']),n['mesh'];d['meshes'].append(old[old_id])
  d['scenes']=[{'name':'FortModules','nodes':list(range(len(d['nodes'])))}];d['scene']=0
  d['materials']=d['materials'][:2];d['textures']=d['textures'][:6];d['images']=d['images'][:6]
 # keep AO on the same packed R/G/B texture (Blender exporter can omit AO).
 for mat in d['materials']:
  pbr=mat.get('pbrMetallicRoughness',{})
  if 'metallicRoughnessTexture' in pbr and 'occlusionTexture' not in mat:
   mat['occlusionTexture']={'index':pbr['metallicRoughnessTexture']['index']}
 data=bytearray((src.parent/d['buffers'][0]['uri']).read_bytes())
 for img in d['images']:
  im=Image.open(src.parent/img.pop('uri')).convert('RGB')
  limit=1024 if k in ['modular_fort_01','large_castle_door','rock_face_01'] else 768
  name=img.get('name','').lower()
  # The source 1K glTF JPEG cannot carry alpha. Use the official separate
  # alpha maps and pack a lossless RGBA diffuse map for foliage and glass.
  alpha=None
  if k=='fern_02' and 'diff' in name:alpha='fern_02_alpha_1k.png'
  if k=='wooden_lantern_01' and 'glass_diff' in name:alpha='wooden_lantern_01_glass_opacity_1k.png'
  if alpha:
   mask=Image.open(src.parent/'textures'/alpha).convert('L').resize(im.size,Image.Resampling.LANCZOS)
   im.putalpha(mask)
  im.thumbnail((limit,limit),Image.Resampling.LANCZOS)
  dst=io.BytesIO()
  if alpha:im.save(dst,format='PNG',optimize=True)
  else:im.save(dst,format='JPEG',quality=90 if 'nor' in name else 86,subsampling=0,optimize=True)
  bs=dst.getvalue()
  while len(data)%4:data.append(0)
  view={'buffer':0,'byteOffset':len(data),'byteLength':len(bs)}
  img['bufferView']=len(d['bufferViews']);img['mimeType']='image/png' if alpha else 'image/jpeg';d['bufferViews'].append(view);data.extend(bs)
 while len(data)%4:data.append(0)
 d['buffers']=[{'byteLength':len(data)}]
 js=json.dumps(d,separators=(',',':'),ensure_ascii=False).encode()
 js+=b' '*((-len(js))%4)
 glb=struct.pack('<4sII',b'glTF',2,12+8+len(js)+8+len(data))+struct.pack('<I4s',len(js),b'JSON')+js+struct.pack('<I4s',len(data),b'BIN\0')+data
 (OUT/(k+'.glb')).write_bytes(glb)
 print(k,len(glb),sum(d['accessors'][t['indices']]['count']//3 for m in d['meshes'] for t in m['primitives']))
