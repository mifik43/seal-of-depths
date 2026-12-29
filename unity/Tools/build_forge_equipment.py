"""Original hand-authored imperial-fantasy equipment. Source axes are Unity
metres, +Y up, +Z front. Blender geometry is converted with FBX -Z/Y export.
Run: blender -b --python-exit-code 1 --python unity/Tools/build_forge_equipment.py
FORGE_PREVIEW=/tmp/forge.png renders the actual exported mesh collection.
"""
import bpy, math, os
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'unity/Assets/Resources/Models'
PI=math.pi
PALETTE={'Steel':((.18,.23,.27),.8,.29),'Edge':((.44,.52,.57),.88,.21),'Bronze':((.36,.19,.055),.74,.34),'Leather':((.055,.028,.017),.0,.73),'Wood':((.19,.075,.030),.0,.62),'Ivory':((.67,.56,.37),.0,.5),'Red':((.23,.022,.035),.0,.6),'Dark':((.028,.037,.046),.75,.48),'Crystal':((.04,.32,.48),.1,.19),'Cloth':((.035,.10,.18),.0,.78)}
materials={}
for tag,(color,metal,rough) in PALETTE.items():
 m=bpy.data.materials.new('Forge_'+tag);m.diffuse_color=(*color,1);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough;materials[tag]=m

def bx(v):return (v[0],-v[2],v[1])
objects=[]
def mesh(name,v,f,tag,smooth=True):
 m=bpy.data.meshes.new(name);m.from_pydata([bx(x) for x in v],[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);o.data.materials.append(materials[tag]);objects.append(o)
 for p in m.polygons:p.use_smooth=smooth
 return o

def ring(name,rows,tag,n=24,start=0,end=2*PI,cap=False):
 v=[];f=[]
 for y,rx,rz,x,z in rows:
  for i in range(n+1):
   a=start+(end-start)*i/n;v.append((x+rx*math.sin(a),y,z+rz*math.cos(a)))
 for j in range(len(rows)-1):
  for i in range(n):
   a=j*(n+1)+i;f.append((a,a+1,a+n+2,a+n+1))
 if cap:
  for j,rev in ((0,True),(len(rows)-1,False)):
   y,_,_,x,z=rows[j];ix=len(v);v.append((x,y,z))
   for i in range(n):
    a=j*(n+1)+i;f.append((ix,a+1,a) if rev else (ix,a,a+1))
 return mesh(name,v,f,tag)

def tube(name,points,radii,tag,n=8,depth=1):
 v=[];f=[]
 for i,p in enumerate(points):
  p=Vector(p);d=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)]);d.normalize();guide=Vector((0,0,1))
  if abs(d.dot(guide))>.9:guide=Vector((0,1,0))
  side=d.cross(guide).normalized();up=side.cross(d).normalized()
  for j in range(n):
   a=2*PI*j/n;v.append(p+(side*math.cos(a)+up*math.sin(a)*depth)*radii[i])
 for i in range(len(points)-1):
  for j in range(n):
   a=i*n+j;b=i*n+(j+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(points)-1)*n,len(points)*n))]);return mesh(name,v,f,tag)

def oval(name,x,y,z,rx,ry,depth,tag,n=16):
 v=[(x,y,z+depth)];f=[]
 for ratio,d in ((.73,depth*.84),(1,0)):
  for i in range(n):
   a=2*PI*i/n;v.append((x+rx*math.cos(a)*ratio,y+ry*math.sin(a)*ratio,z+d))
 for i in range(n):
  j=(i+1)%n;f.append((0,1+i,1+j));f.append((1+i,1+n+i,1+n+j,1+j))
 return mesh(name,v,f,tag)

def grip(y0=-.115,y1=.14,rad=.032):
 ring('Tapered horn handle',[(y0,rad*.86,rad*.9,0,0),(y0+.032,rad,rad,0,0),(y1-.024,rad*.93,rad*.94,0,0),(y1,rad*.83,rad*.86,0,0)],'Leather',14,cap=True)
 for y in (y0+.008,y1-.008):ring('Bronze grip ferrule',[(y-.009,rad*1.12,rad*1.12,0,0),(y-.005,rad*1.21,rad*1.21,0,0),(y+.006,rad*1.21,rad*1.21,0,0),(y+.010,rad*1.12,rad*1.12,0,0)],'Bronze',14)
 pts=[]
 for i in range(93):
  t=i/92;a=t*2*PI*8;pts.append((rad*math.sin(a),y0+.024+(y1-y0-.048)*t,rad*math.cos(a)))
 tube('Raised spiral wrap',pts,[.0028]*len(pts),'Dark',5)

def saber():
 grip();ring('Flared carved pommel',[(-.176,.010,.009,0,0),(-.157,.041,.035,0,0),(-.135,.045,.038,0,0),(-.112,.028,.025,0,0)],'Bronze',20,cap=True)
 # Actual offset curved sharpened steel, bevels and recessed fuller.
 rows=[];faces=[];rows_count=26;n=10
 for i in range(rows_count):
  t=i/(rows_count-1);cx=.135*t*t;wid=(.043-.011*t)*min(1,max(.02,(1-t)*7));thick=.010*(1-.65*t)
  for x,z in [(-1,0),(-.66,.74),(-.30,1),(-.20,.43),(.20,.43),(.30,1),(.66,.74),(1,0),(.30,-.85),(-.30,-.85)]:rows.append((cx+wid*x,.17+.72*t,z*thick))
 for i in range(rows_count-1):
  for j in range(n):
   a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
 faces.extend([tuple(reversed(range(n))),tuple(range((rows_count-1)*n,rows_count*n))]);o=mesh('Fullered forged cavalry blade',rows,faces,'Steel',False);o.data.materials.append(materials['Edge']);o.data.materials.append(materials['Dark'])
 for i,p in enumerate(o.data.polygons):p.material_index=1 if i%n in (0,6,7,9) else 2 if i%n==3 else 0
 for sign in (-1,1):tube('Swept quillon',[(0,.149,0),(sign*.061,.159,0),(sign*.106,.18,0),(sign*.127,.206,0),(sign*.125,.221,0)],[.024,.020,.013,.012,.007],'Bronze',12,.65)
 oval('Engraved guard escutcheon',0,.161,.018,.036,.022,.010,'Bronze')
 oval('Dark inset',0,.162,.027,.014,.011,.003,'Dark')

def bow():
 # Continuous laminated recurve, true outer/inner taper from central handle.
 pts=[];rr=[]
 for i in range(43):
  t=(i-21)/21;u=abs(t);x=.0-.13*u**1.5+.09*u**8;y=t*.49;pts.append((x,y,0));rr.append(.027*(1-u)+.0065)
 tube('Laminated carved recurve stave',pts,rr,'Wood',12,.72)
 tube('Light laminate inlay',[(x,y,.011*(1-abs(y)/.49)+.004) for x,y,z in pts],[.005*(1-abs(y)/.49)+.0018 for x,y,z in pts],'Ivory',6,.35)
 grip(-.105,.105,.032)
 for s in (-1,1):
  points=pts[-7:] if s>0 else pts[:7];tube('Reinforced horn nock',points,[.011+(.005*(i/6 if s<0 else 1-i/6)) for i in range(7)],'Bronze',10,.65)
 tube('Taut bowstring',[pts[0],(-.040,0,0),pts[-1]],[.0024]*3,'Ivory',6)

def hammer():
 grip(-.13,.14,.037);ring('Long tapered ash haft',[(.10,.030,.028,0,0),(.26,.027,.026,0,0),(.44,.031,.028,0,0),(.69,.038,.033,0,0)],'Wood',14,cap=True)
 for y in (.16,.56,.64):ring('Forged ferrule',[(y-.017,.037,.035,0,0),(y,.043,.039,0,0),(y+.017,.038,.035,0,0)],'Bronze',16,cap=True)
 # Distinct striking poll, central body and tapered rear peen; continuous bevels.
 rows=[(-.24,.083,.073),(-.22,.108,.090),(-.185,.113,.092),(-.14,.095,.075),(-.060,.073,.065),(.03,.095,.082),(.10,.091,.077),(.17,.067,.053),(.25,.023,.025),(.275,.008,.010)]
 v=[];f=[];n=12
 for x,yr,zr in rows:
  for j in range(n):
   a=2*PI*j/n;v.append((x,.69+yr*math.sin(a),zr*math.cos(a)))
 for i in range(len(rows)-1):
  for j in range(n):
   a=i*n+j;b=i*n+(j+1)%n;f.append((a,a+n,b+n,b))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))]);mesh('Beveled asymmetric warhammer head',v,f,'Steel',True)
 oval('Forgemaster stamped brass boss',-.018,.69,.081,.060,.055,.009,'Bronze')
 oval('Central engraved moon',-.018,.69,.090,.026,.028,.004,'Dark')

def staff():
 grip(-.14,.13,.033);ring('Carved staff shaft',[(-.25,.022,.023,0,0),(-.13,.027,.027,0,0),(.13,.027,.027,0,0),(.30,.021,.022,0,0),(.49,.026,.024,0,0),(.66,.030,.030,0,0)],'Wood',16,cap=True)
 for y in (-.23,.27,.54,.64):ring('Engraved staff ferrule',[(y-.016,.028,.027,0,0),(y,.039,.037,0,0),(y+.015,.030,.029,0,0)],'Bronze',16)
 # Open metal cage with six petals around a faceted magical crystal.
 ring('Crystal socket',[(.625,.030,.030,0,0),(.66,.072,.072,0,0),(.685,.087,.087,0,0),(.713,.071,.071,0,0)],'Bronze',24)
 for i in range(6):
  a=2*PI*i/6;pts=[]
  for j in range(8):
   t=j/7;r=.065+.042*math.sin(t*PI);pts.append((r*math.cos(a+.19*t),.69+.24*t,r*math.sin(a+.19*t)))
  tube('Twisted bronze cage',pts,[.012-.007*j/7 for j in range(8)],'Bronze',8)
 ring('Faceted sapphire',[(.70,.004,.004,0,0),(.76,.064,.064,0,0),(.87,.073,.073,0,0),(.96,.002,.002,0,0)],'Crystal',6,cap=True)

def shield():
 # Kite shield, curved face, continuous raised edging and hammered relief.
 outline=[];n=36
 for i in range(n):
  a=2*PI*i/n;s=math.sin(a);c=math.cos(a);outline.append((.235*s*(1-.30*max(0,-c)),.33*c-.035*max(0,-c)**5))
 v=[(0,0,.108)];f=[]
 for r in (.24,.65,.90,1):
  for x,y in outline:v.append((x*r,y*r,.108-.074*r*r))
 for i in range(n):f.append((0,1+(i+1)%n,1+i))
 for j in range(3):
  for i in range(n):a=1+j*n+i;b=1+j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 o=mesh('Curved shield panel',v,f,'Red');o.data.materials.append(materials['Bronze'])
 for i,p in enumerate(o.data.polygons):
  if i>=3*n:p.material_index=1
 pts=[(x,y,.038) for x,y in outline];pts.append(pts[0]);tube('Rolled brass shield edge',pts,[.013]*len(pts),'Bronze',8)
 oval('Hammered central roundel',0,0,.11,.075,.075,.031,'Steel',24)
 oval('Embossed bronze boss',0,0,.138,.036,.036,.016,'Bronze',18)
 # Raised fictional crest: two curved gilded branches, each leaf a
 # sculpted ridged relief. Reads as imperial even from tactical distance.
 for side in (-1,1):
  pts=[(side*(.056+.091*math.sin(PI*i/16)), -.195+.36*i/16,.105-.045*(i/16)**2) for i in range(17)]
  tube('Raised laurel crest branch',pts,[.004]*17,'Bronze',6)
  for i in range(2,15,2):
   x,y,z=pts[i];oval('Embossed laurel leaf',x+side*.012,y+.004,z,.012,.022,.006,'Bronze',8)
 for y in (-.22,.215):oval('Crest jewel',0,y,.07,.017,.024,.009,'Bronze',10)
 for i in range(12):a=2*PI*i/12;oval('Edge rivet',.20*math.sin(a),.28*math.cos(a)-.009,.060,.009,.009,.003,'Dark',8)
 for s in (-1,1):tube('Back leather handle',[(-.055,s*.07,.038),(-.055,s*.07,-.012),(.055,s*.07,-.012),(.055,s*.07,.038)],[.015]*4,'Leather',8)

def helmet():
 # Keep open face; close helmet shell behind ears. Rim sits on skull above eyes.
 ring('Hardened curved open-face helmet',[(.139,.119,.122,0,-.013),(.20,.126,.136,0,-.009),(.25,.121,.137,0,-.008),(.29,.103,.119,0,-.006),(.34,.078,.090,0,-.004),(.365,.022,.031,0,-.003),(.374,.004,.005,0,-.003)],'Steel',28,.8,2*PI-.8)
 ring('Crown shell',[(.222,.123,.138,0,-.008),(.285,.111,.119,0,-.006),(.34,.079,.090,0,-.004),(.372,.011,.012,0,-.003)],'Steel',28,cap=True)
 ring('Rolled brass helmet brow',[(.219,.124,.141,0,-.008),(.228,.126,.141,0,-.008),(.236,.124,.140,0,-.008)],'Bronze',28)
 # Steel nose guard and cheek lamellae; gaps preserve sculpted portrait.
 for s in (-1,1):
  tube('Solid cheek guard',[(s*.106,.217,.078),(s*.117,.168,.061),(s*.104,.108,.052)],[.018,.024,.016],'Steel',10,.75)
  oval('Cheek pivot',s*.101,.196,.099,.011,.011,.004,'Bronze',10)
 tube('Central engraved nasal',[(0,.234,.136),(0,.212,.149),(0,.173,.155),(0,.149,.153)],[.012,.013,.010,.008],'Bronze',10,.58)
 # Low flowing steel crest with actual metal ribs, not a floating sphere.
 pts=[(0,.353,-.084),(0,.39,-.06),(0,.415,0),(0,.396,.061),(0,.356,.089)];tube('Swept imperial crest',pts,[.010,.018,.020,.016,.009],'Bronze',10,.65)
 for i in range(8):a=.84+i*(2*PI-1.68)/7;oval('Raised brass brow rivet',.125*math.sin(a),.225,.133*math.cos(a)-.008,.006,.006,.003,'Bronze',8)

def anvil():
 # Four-lobed sculpted pedestal, connected top / square heel / pointed horn.
 ring('Heavy curved anvil pedestal',[(0,.27,.24,0,0),(.07,.28,.25,0,0),(.14,.20,.18,0,0),(.22,.15,.13,0,0),(.51,.13,.11,0,0),(.62,.19,.17,0,0),(.68,.27,.20,0,0)],'Dark',20,cap=True)
 rows=[(-.47,.012,.752,.737),(-.39,.046,.785,.725),(-.29,.072,.815,.710),(-.18,.118,.838,.690),(-.08,.136,.842,.671),(.18,.136,.842,.671),(.245,.132,.832,.684),(.285,.115,.814,.702)]
 # Rings with flat upper deck and chamfered surrounding edges, all continuous.
 v=[];f=[];n=8
 for x,zr,top,bottom in rows:
  bevel=min(.023,(top-bottom)*.27);v.extend([(x,top,-zr+bevel),(x,top,zr-bevel),(x,top-bevel,zr),(x,bottom+bevel,zr),(x,bottom,zr-bevel),(x,bottom,-zr+bevel),(x,bottom+bevel,-zr),(x,top-bevel,-zr)])
 for i in range(len(rows)-1):
  for j in range(n):a=i*n+j;b=i*n+(j+1)%n;f.append((a,a+n,b+n,b))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))]);o=mesh('Connected horn and striking deck',v,f,'Steel',False);o.data.materials.append(materials['Edge'])
 for p in o.data.polygons:
  if p.index%n==0 and 24<=p.index<56:p.material_index=1

def glove():
 # Leather palm and four independently shaped curled fingers plus thumb;
 # visible only from camera, not an extra rig or collider.
 ring('Tapered forearm sleeve',[(-.34,.075,.065,.026,-.058),(-.26,.072,.060,.022,-.048),(-.16,.060,.053,.015,-.034),(-.10,.048,.045,.011,-.027)],'Cloth',16,cap=True)
 ring('Clasped cuff',[(-.165,.064,.057,.015,-.033),(-.155,.067,.06,.015,-.033),(-.103,.057,.054,.010,-.027),(-.093,.055,.052,.010,-.027)],'Leather',16,cap=True)
 ring('Gilt cuff piping',[(-.107,.058,.056,.010,-.027),(-.099,.059,.055,.010,-.027)],'Bronze',16)
 ring('Anatomical palm',[(-.105,.044,.035,.011,-.025),(-.060,.058,.038,.012,-.025),(.000,.063,.041,.010,-.020),(.045,.054,.033,.011,-.017),(.074,.038,.024,.015,-.015)],'Leather',16,cap=True)
 for i in range(4):
  y=-.049+i*.029;pts=[(-.025,y,-.021),(-.045,y,.005),(-.030,y,.035),(-.003,y,.043),(.022,y,.022)];tube('Curled finger '+str(i),pts,[.015,.016,.014,.012,.009],'Leather',10)
 tube('Opposing curved thumb',[(.04,-.076,-.023),(.061,-.044,-.010),(.045,-.012,.024),(.026,.002,.027)],[.022,.022,.017,.011],'Leather',10)
 for i in range(3):oval('Stitched knuckle',.033,-.023+i*.028,-.057,.011,.010,.004,'Dark',10)

def export(key):
 global objects
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=bpy.context.object;o.name='ImperialForge_'+key
 # Consistent normals and useful box-style UV projection for textured palette.
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
 tris=sum(len(p.vertices)-2 for p in o.data.polygons);assert tris<4200,(key,tris)
 assert all(p.area>1e-10 for p in o.data.polygons),key
 bpy.ops.export_scene.fbx(filepath=str(OUT/f'forge_{key}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,path_mode='STRIP')
 print('FORGE',key,tris,'triangles',len(o.data.materials),'slots');objects=[];return o
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
preview=os.getenv('FORGE_PREVIEW')
items=[('saber',saber),('bow',bow),('hammer',hammer),('staff',staff),('shield',shield),('helmet',helmet),('anvil',anvil),('glove',glove)]
for i,(key,fn) in enumerate(items):
 fn();o=export(key)
 if preview:
  x=[-1.65,-1.10,-.45,.15,.73,1.35,1.84,1.31][i];z=[.36,.36,.25,.30,.42,.74,.12,.19][i];o.location=(x,0,z)
 else:bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
if preview:
 scene=bpy.context.scene;bpy.ops.object.camera_add(location=(0,-6,2.4));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.65))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=4.4;scene.camera=cam
 for loc,power,size,col in [((-3,-4,4),330,3,(1,.84,.68)),((2,-3,3),240,2.5,(.63,.8,1)),((0,2,4),300,2,(1,.91,.7))]:
  bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=col;l.rotation_euler=(Vector((0,0,.55))-l.location).to_track_quat('-Z','Y').to_euler()
 scene.world.color=(.075,.075,.075);scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=1800;scene.render.resolution_y=820;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=preview;bpy.ops.render.render(write_still=True)
