"""Verify all original Sky NPC assets in canonical Unity resource format."""
import hashlib,json,math,struct,sys
from pathlib import Path
from PIL import Image
PARENTS=(-1,0,1,2,1,4,5,1,7,8,0,10,11,0,13,14,0,0)
def sha(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def verify(root):
 r=root/'Assets/Resources/AuthoredHumans';m=json.loads((r/'sky-roster-manifest.json').read_text());entries=m['entries']
 assert len(entries)==22 and len({x['id'] for x in entries})==22
 assert len({x['variant'] for x in entries})==22 and [e['number'] for e in entries]==list(range(40,62))
 assert {t:sum(e['town']==t for e in entries) for t in ('skycapital','wind','cloud')}=={'skycapital':9,'wind':5,'cloud':8}
 hashes=set();images={};vertex_checks=0;triangle_checks=0;morph_checks=0
 for e in entries:
  assert len(e['models'])==3 and [x['lod'] for x in e['models']]==[0,1,2]
  tr=[];bind=None
  for model in e['models']:
   f=r/(e['id']+'_lod'+str(model['lod'])+'.bytes');raw=f.read_bytes();assert raw[:4]==b'SDH1'
   n,slots,t=struct.unpack_from('<III',raw,4)
   assert sha(f)==model['sha256'] and n==model['runtime_vertices'] and n<65536 and t==model['triangles'] and slots==model['material_slots'] and 0<slots<=16 and 0<t<=35000
   assert struct.unpack_from('<18i',raw,16)==PARENTS
   joints=struct.unpack_from('<54f',raw,88);assert all(math.isfinite(x) and abs(x)<3 for x in joints);assert bind is None or joints==bind;bind=joints
   assert model['fbx_reimport_max_position_error_m']<1e-5 and model['fbx_reimport_max_joint_error_m']<1e-5
   tr.append(t);off=304
   assert len(model['materials'])==slots and set(model['alignment'])=={mat['name'] for mat in model['materials']}
   for mat in model['materials']:
    for key in ('name','texture','normal'):
     length=struct.unpack_from('<H',raw,off)[0];off+=2
     value=raw[off:off+length].decode('utf-8');off+=length;assert value==mat[key]
     if key!='name' and value:assert value in e['images']
    a=struct.unpack_from('<8fB',raw,off);off+=33;assert all(map(math.isfinite,a)) and a[-1]==int(mat['cutout'])
    if a[-1]:
     with Image.open(r/(mat['texture']+'.png')) as im:assert im.mode=='RGBA'
   verts=[]
   for _ in range(n):
    v=struct.unpack_from('<8f4B4f',raw,off);off+=52;verts.append(v)
    assert all(map(math.isfinite,v[:8])) and max(map(abs,v[:3]))<3 and abs(sum(x*x for x in v[3:6])-1)<.021
    assert all(0<=x<18 for x in v[8:12]) and all(0<=x<=1 for x in v[12:]) and abs(sum(v[12:])-1)<.0001
    vertex_checks+=1
   total=0;front=0
   for mat in model['materials']:
    expected=model['alignment'][mat['name']];k=struct.unpack_from('<I',raw,off)[0];off+=4;assert k==expected[1]*3
    ids=struct.unpack_from('<%dI'%k,raw,off);off+=4*k;total+=k;aligned=0
    for a,b,c in zip(ids[::3],ids[1::3],ids[2::3]):
     assert max(a,b,c)<n and len({a,b,c})==3
     va,vb,vc=verts[a],verts[b],verts[c];u=[vb[x]-va[x] for x in range(3)];v=[vc[x]-va[x] for x in range(3)]
     cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
     assert sum(x*x for x in cross)>1e-20
     aligned+=sum(cross[x]*(va[x+3]+vb[x+3]+vc[x+3]) for x in range(3))>0;triangle_checks+=1
    assert aligned==expected[0];front+=aligned
   assert total==t*3 and off==len(raw) and front>t*.94
   for bone in (12,15):assert sum(v[1]<.065 and v[8]==bone and v[12]>.95 for v in verts)>=30
  assert tr[0]>tr[1]>tr[2]
  assert e['models'][0]['sha256'] not in hashes;hashes.add(e['models'][0]['sha256'])
  b=r/(e['id']+'_blink.bytes');data=b.read_bytes();assert sha(b)==e['blink_sha256'] and data[:4]==b'SDB1'
  count,rows=struct.unpack_from('<II',data,4);assert count==e['models'][0]['runtime_vertices'] and 200<rows<2000 and len(data)==12+28*rows
  last=-1;changed=0
  for idx,*v in struct.iter_unpack('<I6f',data[12:]):
   assert last<idx<count and all(map(math.isfinite,v));last=idx;l=math.sqrt(sum(x*x for x in v[:3]))
   assert l<.025 and sum(x*x for x in v[3:])<2.01**2;changed+=l>1e-6;morph_checks+=1
  assert changed>200
  for key,v in e['images'].items():
   assert key not in images or images[key]==v['sha256'];images[key]=v['sha256']
   f=r/(key+'.png');assert sha(f)==v['sha256']
   with Image.open(f) as im:assert list(im.size)==v['size'] and max(im.size)<=2048;im.load()
 print('SKY NPC ROSTER',len(entries),'distinct source identities, 66 native-format LODs, 22 anatomical morphs,',vertex_checks,'vertices,',triangle_checks,'triangles,',morph_checks,'morph rows,',len(images),'unique image hashes checked')
if __name__=='__main__':verify(Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1])
