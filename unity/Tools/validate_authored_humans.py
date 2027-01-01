"""Independent exact canonical mobile mesh/texture/morph asset verification.
No Unity runtime or native renderer claim.
"""
import hashlib,json,math,re,struct,sys
from pathlib import Path
from PIL import Image

def verify(root):
 p=root/'Assets/Resources/AuthoredHumans';m=json.loads((p/'runtime-manifest.json').read_text());count=0
 def chk(v,msg):
  nonlocal count
  if not v:raise AssertionError(msg)
  count+=1
 def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
 def read_text(data,off):
  n=struct.unpack_from('<H',data,off)[0];off+=2;chk(n<256,'short material UTF-8 field');return data[off:off+n].decode('utf-8'),off+n
 for key,v in m['images'].items():
  f=p/(key+'.png');chk(sha(f)==v['sha256'],'exact source/derived image '+key)
  with Image.open(f)as im:
   chk(list(im.size)==v['size'] and max(im.size)<=2048,'authored texture actual size');im.load()
 for gender,triangles in [('male',(29408,17473,9905)),('female',(33682,19980,11349))]:
  items=[v for v in m['models']if v['gender']==gender];chk(len(items)==3,'exact LOD count');previous=None;high=None
  for row,expected in zip(items,triangles):
   i=row['lod'];f=p/(gender+'_lod'+str(i)+'.bytes');chk(sha(f)==row['sha256'],'canonical resource exact bytes');data=f.read_bytes();magic,n,slots,nt=struct.unpack_from('<4sIII',data);chk(magic==b'SDH1' and n==row['runtime_vertices'] and slots==13 and nt==expected==row['triangles'] and n<65536,'actual canonical header')
   if i==0:high=n
   pars=struct.unpack_from('<18i',data,16);chk(pars==(-1,0,1,2,1,4,5,1,7,8,0,10,11,0,13,14,0,0),'rig parent ids');joints=struct.unpack_from('<54f',data,16+18*4)
   chk(previous is None or previous==joints,'exact bind rig across all LOD');previous=joints
   chk(all(math.isfinite(x)and abs(x)<3 for x in joints),'finite anatomical metre bind joints');off=16+18*4+18*12;clips=0;blends=0
   for material in row['materials']:
    for field in ('name','texture','normal'):
     value,off=read_text(data,off);chk(value==material[field],'exact material descriptor '+field)
    factors=struct.unpack_from('<8fB',data,off);off+=33;chk(all(math.isfinite(x)for x in factors),'material finite values');chk(factors[-1]==material['alpha_mode'],'alpha mode exact')
    if material['alpha_mode']:
     clips+=material['alpha_mode']==1;blends+=material['alpha_mode']==2
     with Image.open(p/(material['texture']+'.png'))as im:
      chk(im.mode=='RGBA','actual alpha channel');lo,hi=im.getchannel('A').getextrema();chk((lo>128 and hi==255) if 'braided' in material['name'] else (lo<32 and hi>224),'actual authored alpha distribution (braid geometry is opaque)')
   chk(clips==2 and blends==2,'actual globe/hair cutout and fine brow/lash blends')
   vertices=[];normals=[];weights=[]
   for _ in range(n):
    v=struct.unpack_from('<8f4B4f',data,off);off+=52;xyz=v[:3];normal=v[3:6];uv=v[6:8];bones=v[8:12];ws=v[12:16]
    chk(all(math.isfinite(x)for x in v[:8])and max(map(abs,xyz))<3 and abs(sum(x*x for x in normal)-1)<.021,'finite vertex, normal, UV');chk(all(0<=x<18 for x in bones) and all(0<=x<=1 for x in ws) and abs(sum(ws)-1)<.0001,'four normalized actual skin weights');vertices.append(xyz);normals.append(normal);weights.append((bones,ws))
   indices=0;front=0
   for sub in range(slots):
    k=struct.unpack_from('<I',data,off)[0];off+=4;chk(k%3==0,'triangle index table');ints=struct.unpack_from('<%dI'%k,data,off);off+=4*k;indices+=k
    for j in range(0,k,3):
     a,b,c=ints[j:j+3];chk(max(a,b,c)<n and len({a,b,c})==3,'three actual vertex indices');p0,p1,p2=(vertices[i]for i in (a,b,c));u=[x-y for x,y in zip(p1,p0)];v=[x-y for x,y in zip(p2,p0)];cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]);area=sum(x*x for x in cross);chk(area>1e-20,'real non-degenerate face');avg=[sum(normals[h][i]for h in (a,b,c))for i in range(3)];front+=sum(x*y for x,y in zip(cross,avg))>0
   chk(indices==expected*3 and off==len(data),'exact complete mesh payload');chk(front>expected*.94 and front==row['winding_outward_faces'] and row['winding_total_faces']==expected,'Unity outward cross product agrees with source normals, not reversed inward')
   for bone in (12,15):
    points=[p for p,(bs,ws) in zip(vertices,weights)if p[1]<.065 and bs[0]==bone and ws[0]>.95];chk(len(points)>=30,'actual rigid boot sole geometry');minimum=min(v[1]for v in points);zs=[v[2]for v in points if v[1]<minimum+.007];chk(max(zs)-min(zs)>.12,'actual boot heel-toe support')
   chk(row['fbx_reimport_max_position_error_m']<1e-5 and row['fbx_reimport_max_joint_error_m']<1e-5,'recorded real FBX roundtrip')
  f=p/(gender+'_blink.bytes');chk(sha(f)==m['blink'][gender]['sha256'],'exact sparse near blink');data=f.read_bytes();magic,vertices,rows=struct.unpack_from('<4sII',data);chk(magic==b'SDB1' and vertices==high and 200<rows<2000 and len(data)==12+28*rows,'near morph header');last=-1;changed=0
  for i in range(rows):
   idx,*a=struct.unpack_from('<I6f',data,12+28*i);chk(last<idx<vertices and all(map(math.isfinite,a)),'finite ordered sparse morphed vertex');last=idx;length=math.sqrt(sum(x*x for x in a[:3]));chk(length<.025 and sum(x*x for x in a[3:])<2.01**2,'bounded lid and normal movement');changed+=length>1e-6
  chk(changed>200,'actual localized eyelids and eyelashes')
 chk(m['blink_source']['license']=='CC0' and m['blink_source']['commit']=='a8bc2d54ff0ac92e78ff71431b1023eda42bf482','verified CC0 source and pin')
 source=json.loads((p/'source-provenance.json').read_text());chk(source['pinned_commit']==m['blink_source']['commit']and 'CC0' in source['asset_license'],'original asset provenance preserved')
 # Individually authored additions use their own immutable provenance/LOD manifests.
 for stem,manifest_name,triangles,slots,blends in [
   ('ivor','ivor',(29403,16205,8745),14,3),
   ('yaromir','yaromir',(27189,15126,8197),14,3),
   ('ruta','ruta',(33707,18983,10372),15,2),
   ('marta','marta',(33772,19074,10472),15,2),
   ('fisherwoman','fisherwoman-r16',(31584,17626,9178),15,2)]:
  added=json.loads((p/(manifest_name+'-manifest.json')).read_text());prov=json.loads((p/(manifest_name+'-provenance.json')).read_text())
  license=(prov['source_provenance']['MakeHuman'] if stem=='fisherwoman' else prov['official_system_assets']['source']+' '+prov['official_system_assets']['license'])
  chk('a8bc2d54ff0ac92e78ff71431b1023eda42bf482' in license and 'CC0' in license,'new resident verified provenance '+stem)
  for key,v in added['images'].items():
   f=p/(key+'.png');chk(sha(f)==v['sha256'],'exact new resident texture '+key)
   with Image.open(f) as im:chk(list(im.size)==v['size'] and max(im.size)<=2048,'actual new resident texture budget');im.load()
  rows=added['models'];chk(len(rows)==3 and [r['lod'] for r in rows]==[0,1,2] and all(r['gender']==stem for r in rows),'exact new resident LOD identities '+stem);previous=None;high=0
  for i,(row,nt) in enumerate(zip(rows,triangles)):
   f=p/(stem+'_lod'+str(i)+'.bytes');chk(sha(f)==row['sha256'],'exact new resident mesh '+f.name);data=f.read_bytes();magic,n,nm,ntri=struct.unpack_from('<4sIII',data);chk(magic==b'SDH1' and n==row['runtime_vertices'] and n<65536 and nm==row['material_slots']==slots and ntri==row['triangles']==nt,'exact new resident mesh header')
   if i==0:high=n
   pars=struct.unpack_from('<18i',data,16);chk(pars==(-1,0,1,2,1,4,5,1,7,8,0,10,11,0,13,14,0,0),'rig parent IDs');joints=struct.unpack_from('<54f',data,88);chk(all(math.isfinite(x) and abs(x)<3 for x in joints) and (previous is None or previous==joints),'same finite bind rig');previous=joints;off=304;modes=[]
   chk(len(row['materials'])==slots and set(row['alignment'])=={mat['name'] for mat in row['materials']},'exact new material slots')
   for mat in row['materials']:
    for key in ('name','texture','normal'):
     value,off=read_text(data,off);chk(value==mat[key],'exact new material descriptor '+key)
     if key!='name' and value:chk(value in added['images'],'texture is in exact manifest')
    a=struct.unpack_from('<8fB',data,off);off+=33;chk(all(map(math.isfinite,a)) and a[-1]==int(mat['cutout']),'finite material and exact alpha');modes.append(a[-1])
    if a[-1]:
     with Image.open(p/(mat['texture']+'.png')) as im:chk(im.mode=='RGBA','alpha material actual channel')
   chk(modes.count(1)==2 and modes.count(2)==blends,'exact new cutout and blend modes')
   vertices=[];normals=[];weights=[]
   for _ in range(n):
    v=struct.unpack_from('<8f4B4f',data,off);off+=52;vertices.append(v[:3]);normals.append(v[3:6]);weights.append(v[8:]);chk(all(map(math.isfinite,v[:8])) and max(map(abs,v[:3]))<3 and abs(sum(x*x for x in v[3:6])-1)<.021,'finite new vertex normal UV');chk(all(0<=x<18 for x in v[8:12]) and all(0<=x<=1 for x in v[12:]) and abs(sum(v[12:])-1)<.0001,'four normalized new skin weights')
   total=0;front=0
   for mat in row['materials']:
    expected=row['alignment'][mat['name']];k=struct.unpack_from('<I',data,off)[0];off+=4;chk(k==expected[1]*3,'exact new material triangles');ids=struct.unpack_from('<%dI'%k,data,off);off+=4*k;total+=k;aligned=0
    for a,b,c in zip(ids[::3],ids[1::3],ids[2::3]):
     chk(max(a,b,c)<n and len({a,b,c})==3,'actual new vertex indices');u=[vertices[b][x]-vertices[a][x] for x in range(3)];v=[vertices[c][x]-vertices[a][x] for x in range(3)];cross=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]);chk(sum(x*x for x in cross)>1e-20,'new triangle area');aligned+=sum(cross[x]*(normals[a][x]+normals[b][x]+normals[c][x]) for x in range(3))>0
    chk(aligned==expected[0],'exact new per-material outward winding');front+=aligned
   chk(total==nt*3 and off==len(data) and front>nt*.94,'complete outward new mesh')
   for bone in (12,15):chk(sum(pos[1]<.065 and w[0]==bone and w[4]>.95 for pos,w in zip(vertices,weights))>=30,'real new sole vertices')
   chk(row['fbx_reimport_max_position_error_m']<1e-5 and row['fbx_reimport_max_joint_error_m']<1e-5,'recorded FBX reimport correspondence')
  f=p/(stem+'_blink.bytes');expected_hash=prov['blink']['sha256'] if 'blink' in prov else prov['mesh_runtime_checksums'][f.name];chk(sha(f)==expected_hash,'exact new blink');d=f.read_bytes();magic,v,n=struct.unpack_from('<4sII',d);chk(magic==b'SDB1' and v==high and 200<n<2000 and len(d)==12+28*n,'new near morph header');last=-1;changed=0
  for i in range(n):
   idx,*a=struct.unpack_from('<I6f',d,12+i*28);chk(last<idx<v and all(map(math.isfinite,a)),'new ordered finite morph');last=idx;l=math.sqrt(sum(x*x for x in a[:3]));chk(l<.025 and sum(x*x for x in a[3:])<2.01**2,'bounded new lid and normal movement');changed+=l>1e-6
  chk(changed>200,'actual new localized blink')
 runtime=(root/'Assets/Scripts/Runtime/RealmAuthoredHuman.cs').read_text();avatar=(root/'Assets/Scripts/Runtime/RealmVisualAvatar.cs').read_text();market=(root/'Assets/Scripts/Runtime/RealmMarketActor.cs').read_text()
 expr=re.search(r'public\s+static\s+Variant\s+MarketPilot\(string\s+id\)\s*=>\s*([^;]+);',runtime)
 mapping=[('earth_market','Male'),('marfa','Female'),('gurt','Smith'),('ivor','Ivor'),('yaromir','Yaromir'),('ruta','Ruta'),('marta','Marta')]
 chk(expr is not None,'market selector exists')
 chk(re.sub(r'\s+','',expr.group(1))==''.join(f'id=="{identifier}"?Variant.{value}:' for identifier,value in mapping)+'Variant.Legacy' and 'RealmAuthoredHuman.MarketPilot(npc.Id)' in market,'exact seven named market NPC mappings and Legacy fallback')
 loader=[('Male','male'),('Female','female'),('Smith','smith'),('Guard','guard'),('Fisherwoman','fisherwoman'),('Ivor','ivor'),('Yaromir','yaromir'),('Ruta','ruta'),('Marta','marta'),('PortWorker','port'),('Stablekeeper','stable'),('Pharmacist','aglaya'),('Bathkeeper','evdokia')]
 chk('var gender='+''.join(f'variant==Variant.{variant}?"{stem}":' for variant,stem in loader)+'null;' in runtime and 'RealmEarthNpcRoster.Stem(variant)' in runtime and 'ResourceRoot+gender+"_lod"+i' in runtime and 'ResourceRoot+gender+"_blink"' in runtime,'exact legacy and additive Earth runtime resource selection')
 if (p/'sky-roster-manifest.json').is_file():chk('RealmSkyNpcRoster.Stem(variant)' in runtime and 'RealmSkyNpcRoster.MarketVariant(npc.Id)' in market,'exact additive sky registry selection')
 fish=(root/'Assets/Scripts/Runtime/RealmEarthFishmonger.cs').read_text();world=(root/'Assets/Scripts/Runtime/DemoBootstrap.cs').read_text()
 chk('Id="earth_fishmonger_aksinya"' in fish and 'RealmVisualAvatar.Style.Artisan,RealmAuthoredHuman.Variant.Fisherwoman' in fish and 'RealmEarthFishmonger.Build(' in world,'exact named fisherwoman integration')
 chk('ReadBlink(loaded[0].Mesh' in runtime and 'RealmMotion.Blink' in avatar and 'LODGroup' in runtime,'actual runtime facial timing and LOD path')
 chk('RealmAuthoredHumanSmoke.Verify();' in (root/'Assets/Editor/DemoCiBuilder.cs').read_text(),'strict native gate wired')
 return count

if __name__=='__main__':
 root=Path(__file__).resolve().parents[1];print(f'AUTHORED HUMAN DATA CHECKS: {verify(root)} passed (native Unity not executed).')
 from validate_earth_roster import verify as verify_earth
 verify_earth(root)
 if (root/'Assets/Resources/AuthoredHumans/sky-roster-manifest.json').is_file():
  from validate_sky_roster import verify as verify_sky
  verify_sky(root)
