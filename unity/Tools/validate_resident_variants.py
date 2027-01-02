"""Validate additive authored NPC and captured walk payloads without replacing existing residents."""
import hashlib,json,math,struct
from pathlib import Path
from PIL import Image

def verify(root):
 p=root/'Assets/Resources/AuthoredHumans';m=json.loads((p/'resident-variants-manifest.json').read_text());count=0
 def chk(v,msg):
  nonlocal count
  if not v:raise AssertionError(msg)
  count+=1
 def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
 old=json.loads((p/'runtime-manifest.json').read_text())
 for key,v in m['images'].items():
  f=p/(key+'.png');chk(sha(f)==v['sha256'],'exact additive or shared image '+key)
  with Image.open(f)as im:chk(list(im.size)==v['size'] and max(im.size)<=2048,'actual texture budget');im.load()
  if v['shared_existing']:chk(old['images'][key]['sha256']==v['sha256'],'existing image is byte-identical')
 for variant,triangles,slots,blends in [('smith',(33518,19624,11095),14,3),('guard',(32936,19518,11165),13,2)]:
  items=[v for v in m['models'] if v['variant']==variant];chk(len(items)==3,'three actual LODs');previous=None;high=0
  for i,(row,nt) in enumerate(zip(items,triangles)):
   f=p/(variant+'_lod'+str(i)+'.bytes');chk(row['filename']==f.name and row['lod']==i and sha(f)==row['sha256'],'exact reviewed runtime bytes');data=f.read_bytes();magic,n,nm,ntri=struct.unpack_from('<4sIII',data);chk(magic==b'SDH1' and n==row['runtime_vertices'] and nm==slots==row['material_slots'] and nt==ntri==row['triangles'] and n<65536,'exact canonical header')
   if i==0:high=n
   joints=struct.unpack_from('<54f',data,88);chk(struct.unpack_from('<18i',data,16)==(-1,0,1,2,1,4,5,1,7,8,0,10,11,0,13,14,0,0),'rig parent IDs');chk(previous is None or previous==joints,'same exact bind rig');previous=joints;chk(all(math.isfinite(x)and abs(x)<3 for x in joints),'finite joints');off=304;alphas=[]
   for material,counts in zip(row['materials'],row['material_counts']):
    for key in ('name','texture','normal'):
     length=struct.unpack_from('<H',data,off)[0];off+=2;chk(0<=length<256,'bounded material string');text=data[off:off+length].decode('utf-8');off+=length;chk(text==material[key],'exact material descriptor '+key)
    a=struct.unpack_from('<8fB',data,off);off+=33;alphas.append(a[-1]);chk(all(map(math.isfinite,a)) and a[-1]==counts[3],'exact alpha and finite PBR factors');
    if a[-1]:
     with Image.open(p/(material['texture']+'.png'))as im:chk(im.mode=='RGBA','alpha material actual channel')
   chk(alphas.count(1)==2 and alphas.count(2)==blends,'true alpha cutouts and blends')
   positions=[];normals=[];weights=[]
   for _ in range(n):
    q=struct.unpack_from('<8f4B4f',data,off);off+=52;positions.append(q[:3]);normals.append(q[3:6]);weights.append(q[8:]);chk(all(map(math.isfinite,q)) and max(map(abs,q[:3]))<3 and abs(sum(x*x for x in q[3:6])-1)<.021,'finite canonical vertex/normal/UV');chk(all(0<=x<18 for x in q[8:12])and all(0<=x<=1 for x in q[12:])and abs(sum(q[12:])-1)<.0001,'four exact skin weights')
   total=0;front=0
   for j,expected in enumerate(row['material_counts']):
    k=struct.unpack_from('<I',data,off)[0];off+=4;chk(k==expected[2]*3,'exact material triangle count');ids=struct.unpack_from('<%dI'%k,data,off);off+=4*k;total+=k;aligned=0
    for a,b,c in zip(ids[::3],ids[1::3],ids[2::3]):
     chk(max(a,b,c)<n and len({a,b,c})==3,'actual triangle vertex indices');u=[positions[b][x]-positions[a][x]for x in range(3)];v=[positions[c][x]-positions[a][x]for x in range(3)];cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]);chk(sum(x*x for x in cross)>1e-20,'actual triangle area');aligned+=sum(cross[x]*(normals[a][x]+normals[b][x]+normals[c][x])for x in range(3))>0
    chk(aligned==expected[1],'exact reviewed per-material winding');front+=aligned
   chk(total==nt*3 and off==len(data) and front>nt*.94 and abs(front/nt-row['alignment_verified'])<1e-9,'complete outward streams match reviewed source')
   for bone in (12,15):
    sole=[v for v,w in zip(positions,weights)if v[1]<.065 and w[0]==bone and w[4]>.95];chk(len(sole)>=30,'real rigid sole vertices')
   chk(row['fbx_reimport_max_position_error_m']<1e-5 and row['fbx_reimport_max_joint_error_m']<1e-5,'recorded FBX reimport correspondence')
  blink=next(x for x in m['blink'] if x['variant']==variant);f=p/(variant+'_blink.bytes');chk(sha(f)==blink['sha256'],'exact reviewed blink file');d=f.read_bytes();magic,v,n=struct.unpack_from('<4sII',d);chk(magic==b'SDB1' and v==high==blink['vertices'] and n==blink['rows'] and len(d)==12+28*n,'actual morph sparse near header');last=-1;changed=0
  for i in range(n):
   idx,*a=struct.unpack_from('<I6f',d,12+i*28);chk(last<idx<v and all(map(math.isfinite,a)),'ordered morph geometry');last=idx;l=math.sqrt(sum(x*x for x in a[:3]));chk(l<.025 and sum(x*x for x in a[3:])<2.01**2,'bounded eyelid/normal delta');changed+=l>1e-6
  chk(changed>200,'actual localized blink')
 provenance=json.loads((p/'resident-variants-provenance.json').read_text());chk(provenance['base_commit']=='a8bc2d54ff0ac92e78ff71431b1023eda42bf482' and provenance['asset_license']=='CC0','verified source pin and license');notice=(root/'NOTICE.md').read_text();chk('Open Motion Project, ACCAD / The Ohio State University' in notice and 'creativecommons.org/licenses/by/3.0/' in notice,'required motion attribution')
 runtime=(root/'Assets/Scripts/Runtime/RealmAuthoredHuman.cs').read_text();town=(root/'Assets/Scripts/Runtime/RealmTownActor.cs').read_text();avatar=(root/'Assets/Scripts/Runtime/RealmVisualAvatar.cs').read_text();chk('id=="gurt"?Variant.Smith' in runtime and 'kingdom==Kingdom.Earth&&ordinal==0?Variant.Guard' in runtime and 'RoadPilot(kingdom,i)' in town,'exact two additive actor selectors');chk('UsesCapturedWalk?RealmCapturedWalk.Advance' in avatar and 'AdvanceResidentLocomotion(gait,visual.Distance,visual.Speed)' in town,'named resident motion production route');chk('RealmCapturedResidentSmoke.Verify();' in (root/'Assets/Editor/DemoCiBuilder.cs').read_text(),'native captured resident check wired');return count

def verify_smith_grip(root):
 p=root/'Assets/Resources/AuthoredHumans';m=json.loads((p/'smith-grip-manifest.json').read_text());count=0
 def chk(v,msg):
  nonlocal count
  if not v:raise AssertionError(msg)
  count+=1
 chk(m['source_commit']=='a8bc2d54ff0ac92e78ff71431b1023eda42bf482','verified CC0 finger source')
 axis=m['axis'];center=m['center'];chk(abs(sum(x*x for x in axis)-1)<1e-5 and .05<math.sqrt(sum(x*x for x in center))<.12,'actual unit grip axis and palm centre away from wrist')
 for l,row in enumerate(m['rows']):
  f=p/f'smith_grip{l}.bytes';d=f.read_bytes();chk(hashlib.sha256(d).hexdigest()==row['sha256'],'exact localized grip payload');magic,n,rows=struct.unpack_from('<4sII',d);chk(magic==b'SDG1' and n==row['vertices'] and rows==row['rows'] and len(d)==12+28*rows,'exact sparse right hand header')
  body=(p/f'smith_lod{l}.bytes').read_bytes();_,vertices,slots,nt=struct.unpack_from('<4sIII',body);chk(n==vertices,'same exact signed Smith LOD geometry');off=304
  for _ in range(slots):
   for _ in range(3):length=struct.unpack_from('<H',body,off)[0];off+=2+length
   off+=33
  last=-1;moved=0
  for i in range(rows):
   idx,*a=struct.unpack_from('<I6f',d,12+i*28);chk(last<idx<n and all(map(math.isfinite,a)),'ordered finite grip deltas');last=idx
   v=struct.unpack_from('<8f4B4f',body,off+idx*52);weight=sum(w for b,w in zip(v[8:12],v[12:])if b==9);chk(weight>.44,'only actual right-hand vertices');dv=math.sqrt(sum(x*x for x in a[:3]));chk(dv<.085 and sum(x*x for x in a[3:])<2.01**2,'bounded digit and normal changes');moved+=dv>1e-6
  chk(moved==row['moved'] and moved>300 and row['vertices_penetrating_gt_2mm']==0,'actual localized anatomical grasp with measured cylinder clearance')
 avatar=(root/'Assets/Scripts/Runtime/RealmVisualAvatar.cs').read_text();actor=(root/'Assets/Scripts/Runtime/RealmMarketActor.cs').read_text();world=(root/'Assets/Scripts/Runtime/DemoBootstrap.cs').read_text();arch=(root/'Assets/Scripts/Runtime/RealmRussianArchitecture.cs').read_text();chk('HammerGripSocket' in avatar and 'EnableSmithHammerGrip()' in actor and 'ReadHammerGrip(loaded[i].Mesh' in (root/'Assets/Scripts/Runtime/RealmAuthoredHuman.cs').read_text(),'actual native grip loading, tool attachment and all LOD');chk('npc.Id=="earth_market"&&RealmRussianArchitecture.TryMarketMerchantStall' in world and 'f.Point(5.25f,-4.75f,0)' in arch and 'bool stationaryVendor=fixedStall||npc.Profession==RealmProfession.Trader||npc.Profession==RealmProfession.Caravan;' in actor and 'stationaryVendor?0:npc.Id=="yaromir"?2.4f:npc.Id=="ruta"?2.0f:npc.Id=="marta"?1.8f:1.35f,npc.Profession,true' in actor,'one fixed authentic merchant corner with fallback');return count

if __name__=='__main__':
 root=Path(__file__).resolve().parents[1]; print(f'ADDITIVE AUTHORED RESIDENT DATA CHECKS: {verify(root)+verify_smith_grip(root)} passed (native Unity not executed).')
