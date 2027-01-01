"""Verify every distinct Earth NPC source runtime asset before native Unity CI."""
import hashlib,json,struct,sys
from pathlib import Path
def sha(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def verify(root):
 r=root/'Assets/Resources/AuthoredHumans';m=json.loads((r/'earth-roster-manifest.json').read_text());entries=m['entries']
 assert len(entries)==26 and len({x['id'] for x in entries})==26
 assert len({x['variant'] for x in entries})==26
 hashes=set()
 for e in entries:
  assert len(e['models'])==3 and [x['lod'] for x in e['models']]==[0,1,2]
  tr=[]
  for model in e['models']:
   f=r/(e['id']+'_lod'+str(model['lod'])+'.bytes');raw=f.read_bytes();assert raw[:4]==b'SDH1'
   n,slots,t=struct.unpack_from('<III',raw,4)
   assert sha(f)==model['sha256'] and n==model['runtime_vertices'] and t==model['triangles'] and slots==model['material_slots'] and 0<slots<=16 and 0<t<=35000
   tr.append(t)
  assert tr[0]>tr[1]>tr[2]
  assert e['models'][0]['sha256'] not in hashes;hashes.add(e['models'][0]['sha256'])
  b=r/(e['id']+'_blink.bytes');data=b.read_bytes();assert sha(b)==e['blink_sha256'] and data[:4]==b'SDB1'
  count,rows=struct.unpack_from('<II',data,4);assert count==e['models'][0]['runtime_vertices'] and 200<rows<2000 and len(data)==12+28*rows
  for key,v in e['images'].items():assert sha(r/(key+'.png'))==v['sha256']
 print('EARTH NPC ROSTER',len(entries),'distinct source identities, 78 native-format LODs, 26 anatomical morphs, all image hashes verified')
if __name__=='__main__':verify(Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1])
