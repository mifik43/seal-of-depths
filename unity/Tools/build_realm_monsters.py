"""Original sculpted mythic guardians, with deforming meshes, authored in metres.
No external assets or model downloads. Existing Unity rock/slate PBR palette is
applied at runtime. Preview renders these exact meshes with matching procedural
rock/metal surface preview. Blender: -b --python-exit-code 1 --python this.py.
"""
import bpy, math, random, os
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'unity/Assets/Resources/Models';PI=math.pi
STYLES={'sentinel':((.19,.25,.28),(.44,.49,.48),(.055,.30,.60)), 'moon':((.13,.19,.27),(.51,.57,.60),(.14,.55,.88)), 'ember':((.10,.055,.04),(.38,.21,.08),(1.0,.22,.025)), 'tide':((.055,.16,.17),(.17,.42,.39),(.05,.81,.62))}
# Coordinates are Unity x,y,z (head forward +Z). Blender world is x,-z,y.
def bx(p):return (p[0],-p[2],p[1])
class Draft:
 def __init__(self,key,index):
  self.key=key;self.index=index;self.v=[];self.f=[];self.mat=[];self.w=[];self.roles=['Shell','Edge','Joint','Horn','Core','Gold'];self.rng=random.Random(3107+index)
 def add(self,vs,fs,material,weight):
  base=len(self.v);self.v.extend(vs);self.f.extend(tuple(base+i for i in f) for f in fs);self.mat.extend([self.roles.index(material)]*len(fs));self.w.extend(weight(p) if callable(weight) else {weight:1} for p in vs)
 def skin(self,rows,mat,weight,n=14,rough=.045,start=0,end=2*PI,cap=True):
  vs=[];fs=[]
  for k,(y,rx,rz,x,z) in enumerate(rows):
   for j in range(n+1):
    a=start+(end-start)*j/n;r=1+rough*(math.sin(a*5+y*19)+.45*math.sin(a*11-y*27));vs.append((x+rx*math.sin(a)*r,y,z+rz*math.cos(a)*r))
  for i in range(len(rows)-1):
   for j in range(n):a=i*(n+1)+j;fs.append((a,a+1,a+n+2,a+n+1))
  if cap:
   for k,rev in ((0,True),(len(rows)-1,False)):
    y,_,_,x,z=rows[k];idx=len(vs);vs.append((x,y,z))
    for j in range(n):a=k*(n+1)+j;fs.append((idx,a+1,a) if rev else (idx,a,a+1))
  self.add(vs,fs,mat,weight)
 def tube(self,pts,rs,mat,weight,n=9,depth=1,faceted=False):
  vs=[];fs=[]
  for i,p in enumerate(pts):
   p=Vector(p);delta=Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)]);delta.normalize();guide=Vector((0,0,1))
   if abs(delta.dot(guide))>.92:guide=Vector((0,1,0))
   s=delta.cross(guide).normalized();u=s.cross(delta).normalized()
   for j in range(n):
    a=2*PI*j/n;r=rs[i]*(1+.045*math.sin(a*3+i*1.9));vs.append(tuple(p+s*(r*math.cos(a))+u*(r*math.sin(a)*depth)))
  for i in range(len(pts)-1):
   for j in range(n):a=i*n+j;b=i*n+(j+1)%n;fs.append((a,b,b+n,a+n))
  fs.extend([tuple(reversed(range(n))),tuple(range((len(pts)-1)*n,len(pts)*n))]);self.add(vs,fs,mat,weight)
 def plate(self,center,outline,convex,mat,bone):
  # Continuous beveled shield-like armor plate with raised central ridge.
  x,y,z=center;n=len(outline);vs=[(x,y,z+convex)];fs=[]
  for r in (.64,.94,1):
   for dx,dy in outline:vs.append((x+dx*r,y+dy*r,z+convex*(1-r*r)-(.004 if r==1 else 0)))
  for i in range(n):fs.append((0,1+i,1+(i+1)%n))
  for k in range(2):
   for j in range(n):a=1+k*n+j;b=1+k*n+(j+1)%n;fs.append((a,b,b+n,a+n))
  self.add(vs,fs,mat,bone)
  self.tube([(x+dx,y+dy,z-.005) for dx,dy in outline+[outline[0]]],[.006]*(n+1),'Edge',bone,5)
 def spike(self,start,end,rad,mat,bone,bend=(0,0,0),n=7):
  a=Vector(start);b=Vector(end);c=Vector(bend);pts=[tuple(a.lerp(b,t)+c*(math.sin(PI*t))) for t in (0,.23,.55,.8,1)];self.tube(pts,[rad,rad*.94,rad*.64,rad*.28,.002],mat,bone,n,.75)
 def gem(self,c,r,h,bone):
  x,y,z=c;self.skin([(y-h*.48,.002,.002,x,z),(y-h*.24,r,r*.75,x,z),(y+h*.16,r*.86,r*.67,x,z),(y+h*.53,.002,.002,x,z)],'Core',bone,7,.01)
 def build(self):
  key=self.key;heavy=key=='ember';tide=key=='tide';moon=key=='moon';a=1.18 if heavy else 1.08 if moon else 1
  def blend(k,l,lo,hi):
   def w(p):t=min(1,max(0,(p[1]-lo)/(hi-lo)));return {k:1-t,l:t}
   return w
  # Ancient non-human skeleton: long powerful arms, neck forward and hunched,
  # constricted waist, articulated digitigrade feet with three talons.
  self.skin([(.77,.15*a,.10,0,-.015),(.84,.17*a,.115,0,-.013),(.94,.15*a,.095,0,-.025),(1.04,.17*a,.11,0,-.03),(1.16,.245*a,.145,0,-.022),(1.29,.33*a,.185,0,-.015),(1.40,.32*a,.16,0,-.013),(1.49,.22*a,.13,0,.020),(1.55,.106,.10,0,.037)],'Joint',blend('pelvis','spine',.88,1.14),20,.075)
  self.skin([(1.45,.105,.104,0,.025),(1.56,.102,.11,0,.065),(1.64,.098,.107,0,.074)],'Shell',blend('spine','neck',1.45,1.62),14,.055)
  # Sculpted angular facial skull, cheek plates and protruding jaw. No human
  # helmet or smooth ball head. Eye sockets recessed under overlapping brow.
  self.skin([(1.56,.050,.075,0,.097),(1.61,.086,.093,0,.106),(1.66,.111,.098,0,.112),(1.73,.124,.105,0,.091),(1.81,.118,.098,0,.078),(1.88,.070,.064,0,.071),(1.92,.025,.025,0,.059)],'Shell','head',18,.065)
  self.plate((0,1.715,.194),[(-.11,.065),(-.096,-.010),(-.06,-.075),(0,-.084),(.06,-.075),(.096,-.010),(.11,.065),(.055,.047),(0,.021),(-.055,.047)],.033,'Horn','head')
  for s in (-1,1):
   self.plate((s*.062,1.748,.197),[(-.044,.009),(-.032,-.019),(.035,-.021),(.045,.018),(.002,.036)],.008,'Joint','head')
   self.tube([(s*.025,1.749,.213),(s*.058,1.742,.222),(s*.089,1.751,.211)],[.007,.014,.006],'Core','head',8,.55)
   self.tube([(s*.019,1.780,.213),(s*.058,1.789,.219),(s*.108,1.777,.183)],[.011,.020,.014],'Edge','head',9,.72)
   self.spike((s*.086,1.809,.07),(s*(.225 if moon else .18),2.02 if not tide else 1.95,.00),.048,'Horn','head',(s*.025,.020,-.022),10)
   if heavy or moon:self.spike((s*.095,1.816,.006),(s*.27,1.94,-.06),.039,'Shell','head',(s*.03,.005,0),8)
   if tide:
    for i in range(3):self.spike((s*.102,1.747-i*.045,.040),(s*(.24-i*.015),1.81-i*.045,-.065),.025,'Edge','head',(s*.025,-.02,0),7)
   self.spike((s*.054,1.653,.198),(s*.043,1.584,.225),.015,'Horn','jaw',(s*.005,0,.006),7)
  self.skin([(1.535,.040,.048,0,.134),(1.573,.069,.069,0,.155),(1.61,.084,.085,0,.144)],'Joint','jaw',12,.08)
  self.plate((0,1.575,.188),[(-.071,.029),(-.044,-.039),(0,-.046),(.047,-.034),(.071,.029)],.023,'Horn','jaw')
  for x in (-.039,-.013,.013,.039):self.spike((x,1.608,.218),(x,1.641,.227),.009,'Horn','jaw',n=6)
  # The chest is layered, with deep ribs and a genuine glowing geometric heart.
  self.plate((0,1.285,.143),[(-.16*a,.15),(-.23*a,.035),(-.14*a,-.14),(0,-.20),(.14*a,-.14),(.23*a,.035),(.16*a,.15),(0,.12)],.045,'Shell','spine')
  self.gem((0,1.27,.221),.082*(1.15 if heavy else 1),.24,'spine')
  for s in (-1,1):
   for j in range(4):
    y=1.40-j*.112;x=s*(.22-.016*j)*a
    self.tube([(x,y,.092),(s*.185*a,y-.02,.151),(s*.112*a,y-.045,.185),(s*.085,y-.061,.183)],[.032,.037,.023,.012],'Edge','spine',10,.68)
    self.spike((x,y,-.04),(x+s*.045,y+.035,-.11),.027,'Shell','spine',n=7)
   # Deep dorsal spikes (distinct silhouettes from every angle).
   for j in range(4):
    y=1.14+j*.11;self.spike((s*.083,y,-.12),(s*.138,y+.055,-.26-(.06 if moon else 0)),.037,'Horn','spine',(0,.03,0),8)
   # Sculpted articulated limb volumes, weighted smoothly through joints.
   sign='l' if s<0 else 'r';arm=sign+'_arm';fore=sign+'_fore';hand=sign+'_hand';hip=sign+'_hip';shin=sign+'_shin';foot=sign+'_foot'
   sx=s*.29*a;ex=s*.40*a;wx=s*.43*a
   self.skin([(.59,.045,.054,wx,.035),(.67,.065,.067,wx,.030),(.78,.087,.078,ex+s*.025,.021),(.91,.093,.092,ex,.008),(1.02,.083,.086,ex-s*.01,-.015),(1.13,.108,.107,s*.37*a,-.02),(1.29,.128,.120,s*.34*a,-.02),(1.39,.113,.11,s*.305*a,-.006),(1.47,.032,.049,s*.27*a,.013)],'Shell',blend(fore,arm,.96,1.09),16,.10)
   # Multi-level pauldron wraps and sharply tapered bone/stone shards.
   for j in range(3):
    yy=1.32-j*.064;xx=s*(.34*a+.04+j*.012)
    self.plate((xx,yy,.061),[(-.097,.064),(-.125,-.003),(-.073,-.079),(.015,-.084),(.115,-.026),(.095,.06),(0,.09)],.064,'Shell',arm)
   for j in range(3 if heavy or moon else 2):
    self.spike((s*(.36*a+.017*j),1.40-.04*j,-.015),(s*(.54*a+.025*j),1.54-.055*j,-.045),.065-.009*j,'Horn',arm,(0,.032,-.02),8)
   # Forearm armor escutcheons taper toward the wrist, exposing joint seam.
   self.plate((ex+s*.018,.84,.069),[(-.081,.11),(-.10,.038),(-.058,-.12),(0,-.145),(.056,-.12),(.096,.032),(.078,.11)],.045,'Edge',fore)
   if heavy or tide:self.spike((ex+s*.045,.86,-.018),(ex+s*.16,1.02,-.10),.038,'Horn',fore,(s*.025,.015,0),8)
   self.skin([(.48,.043,.039,wx,.059),(.54,.075,.062,wx,.046),(.63,.071,.061,wx,.035),(.67,.045,.052,wx,.033)],'Joint',hand,12,.06)
   for j in range(4):
    x=wx+(j-1.5)*.032;self.tube([(x,.551,.076),(x,.484,.086),(x-.013*s,.438,.104),(x-.023*s,.420,.148)],[.019,.022,.017,.007],'Horn',hand,8,.75)
   self.spike((wx-s*.053,.57,.067),(wx-s*.09,.49,.145),.023,'Horn',hand,(s*.018,.015,.02),8)
   lx=s*.135*a;kx=s*.172*a;ax=s*.183*a
   self.skin([(.12,.056,.076,ax,-.035),(.23,.075,.083,ax,-.053),(.37,.092,.103,kx,-.018),(.48,.105,.098,kx,.004),(.57,.104,.103,lx,.016),(.70,.123,.110,lx,-.008),(.84,.137,.116,lx,-.024),(.89,.107,.095,lx,-.023)],'Shell',blend(shin,hip,.46,.59),16,.085)
   self.plate((lx,.735,.111),[(-.109,.115),(-.113,.010),(-.067,-.12),(0,-.14),(.076,-.10),(.11,.043),(.092,.12)],.039,'Shell',hip)
   self.plate((kx,.48,.10),[(-.095,.05),(-.065,-.075),(0,-.103),(.067,-.07),(.093,.053),(0,.111)],.052,'Edge',shin)
   self.plate((ax,.273,.045),[(-.076,.125),(-.082,.041),(-.052,-.107),(0,-.13),(.057,-.094),(.077,.035),(.066,.125)],.045,'Shell',shin)
   self.skin([(.020,.084,.138,ax,.058),(.039,.096,.151,ax,.057),(.099,.086,.130,ax,.045),(.145,.064,.091,ax,.008),(.18,.057,.063,ax,-.02)],'Joint',foot,14,.05)
   for j in (-1,0,1):
    x=ax+j*.058;self.spike((x,.063,.133),(x+j*.014,.027,.244),.032,'Horn',foot,(0,.013,.016),8)
   # Floating-looking crystals are fixed to sculpted plates, weighted bones.
   if heavy:
    self.gem((s*.42*a,1.37,.102),.070,.23,arm);self.gem((s*.16*a,.74,.145),.038,.14,hip)
   if tide:self.gem((s*.29,1.26,.085),.041,.16,'spine')
  # Archetype-specific anatomical silhouettes, beyond material swaps.
  if moon:
   for s in (-1,1):
    self.spike((s*.115,1.833,.048),(s*.31,2.13,-.045),.039,'Edge','head',(s*.036,.018,-.015),10)
    self.spike((s*.24,1.99,-.007),(s*.37,2.05,.010),.023,'Horn','head',(s*.012,0,.012),8)
    self.spike((s*.05,1.89,.025),(s*.09,2.07,-.09),.028,'Horn','head',(s*.018,.01,-.02),8)
  elif heavy:
   # Asymmetric forge-crystal growths: colossal right forearm shell and
   # shoulder clusters, with smaller off-hand so the attack reads clearly.
   for j in range(5):
    self.gem((.40*a+.029*(j%3),1.37+.052*(j//3),-.07+.066*(j%2)),.039+.008*(j%2),.18+.04*j,'r_arm')
   self.skin([(.48,.085,.075,.43*a,.050),(.55,.114,.104,.43*a,.039),(.68,.122,.103,.43*a,.025),(.79,.103,.090,.42*a,.018),(.92,.077,.081,.40*a,.010)],'Shell','r_fore',15,.18)
   self.plate((.43*a,.66,.108),[(-.107,.11),(-.13,-.015),(-.072,-.145),(.015,-.16),(.12,-.07),(.13,.06),(.065,.13)],.065,'Edge','r_fore')
   self.gem((.43*a,.67,.184),.060,.205,'r_fore')
  elif tide:
   # Fish-like swept head frills with continuous webbing ridged by bony rays.
   for s in (-1,1):
    self.plate((s*.155,1.735,.02),[(-s*.045,.075),(s*.074,.115),(s*.145,.072),(s*.118,.030),(s*.157,-.020),(s*.093,-.055),(-s*.03,-.065)],.024,'Edge','head')
    for i in range(4):self.tube([(s*.11,1.73+i*.018,.057),(s*.20,1.73+i*.026,.057),(s*(.30-i*.010),1.71+i*.038,.047)],[.010,.012,.002],'Horn','head',7,.6)
   self.tube([(0,.89,-.065),(0,.80,-.23),(0,.66,-.41),(0,.57,-.56),(0,.61,-.69)],[.096,.091,.068,.04,.004],'Shell','pelvis',14,.82)
   for s in (-1,1):self.spike((0,.58,-.54),(s*.22,.64,-.74),.042,'Edge','pelvis',(s*.06,.015,0),8)
  # Pelvis plates and front belt-like pelvic armor; distinctive curved hip guards.
  self.plate((0,.87,.10),[(-.154*a,.096),(-.18*a,.032),(-.112*a,-.075),(0,-.13),(.112*a,-.075),(.18*a,.032),(.154*a,.096)],.037,'Shell','pelvis')
  for s in (-1,1):self.spike((s*.17*a,.87,0),(s*.28*a,.71,-.028),.045,'Edge','pelvis',(s*.015,0,0),8)
  # Ornamental ancient binding grooves, not generic spheres/boxes.
  for j in range(3):
   y=1.01-j*.052;self.tube([(-.084,y,.128),(0,y-.018,.145),(.084,y,.128)],[.006,.010,.006],'Gold','pelvis',6)
  if moon or heavy:self.gem((0,1.82,.169),.038,.13,'head')
  return a

def material(key,role):
 shell,edge,core=STYLES[key];color={'Shell':shell,'Edge':edge,'Joint':tuple(c*.36 for c in shell),'Horn':tuple(min(1,c*.92+.08) for c in edge),'Core':core,'Gold':(.33,.19,.055)}[role]
 m=bpy.data.materials.new('Guardian_'+role);m.diffuse_color=(*color,1);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=.68 if role in ('Shell','Joint','Horn') else .41;bs.inputs['Metallic'].default_value=.63 if role in ('Edge','Gold') else .07
 if role=='Core':bs.inputs['Emission Color'].default_value=(*core,1);bs.inputs['Emission Strength'].default_value=1.5;return m
 noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=48;noise.inputs['Detail'].default_value=3.0;noise.inputs['Roughness'].default_value=.72
 ramp=nt.nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.16;ramp.color_ramp.elements[0].color=(*[c*.36 for c in color],1);ramp.color_ramp.elements[1].position=.84;ramp.color_ramp.elements[1].color=(*[min(1,c*1.3+.045) for c in color],1)
 nt.links.new(noise.outputs['Fac'],ramp.inputs['Fac']);nt.links.new(ramp.outputs['Color'],bs.inputs['Base Color']);bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.28;bump.inputs['Distance'].default_value=.017;nt.links.new(noise.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs['Normal'],bs.inputs['Normal']);return m

def export(key,index):
 d=Draft(key,index);a=d.build();m=bpy.data.meshes.new('Continuous shaped guardian mesh');m.from_pydata([bx(v) for v in d.v],[],d.f);m.update();o=bpy.data.objects.new('GuardianSkin_'+key,m);bpy.context.collection.objects.link(o)
 for role in d.roles:m.materials.append(material(key,role))
 for poly,mi in zip(m.polygons,d.mat):poly.material_index=mi;poly.use_smooth=True
 arm=bpy.data.armatures.new('Guardian weighted skeleton');rig=bpy.data.objects.new('GuardianRig_'+key,arm);bpy.context.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
 nodes={}
 def bone(name,p,q,parent=None):
  b=arm.edit_bones.new(name);b.head=bx(p);b.tail=bx(q);b.use_deform=True
  if parent:b.parent=nodes[parent]
  nodes[name]=b
 bone('pelvis',(0,.85,0),(0,1.04,-.026));bone('spine',(0,1.04,-.026),(0,1.46,.025),'pelvis');bone('neck',(0,1.46,.025),(0,1.61,.09),'spine');bone('head',(0,1.61,.09),(0,1.86,.10),'neck');bone('jaw',(0,1.643,.12),(0,1.56,.18),'head')
 for s in (-1,1):
  k='l' if s<0 else 'r';bone(k+'_arm',(s*.29*a,1.39,0),(s*.40*a,1.01,-.01),'spine');bone(k+'_fore',(s*.40*a,1.01,-.01),(s*.43*a,.66,.035),k+'_arm');bone(k+'_hand',(s*.43*a,.66,.035),(s*.43*a,.48,.07),k+'_fore')
  bone(k+'_hip',(s*.135*a,.84,-.015),(s*.172*a,.52,.008),'pelvis');bone(k+'_shin',(s*.172*a,.52,.008),(s*.183*a,.15,-.035),k+'_hip');bone(k+'_foot',(s*.183*a,.15,-.035),(s*.183*a,.05,.16),k+'_shin')
 bpy.ops.object.mode_set(mode='OBJECT');groups={b.name:o.vertex_groups.new(name=b.name) for b in arm.bones}
 for i,weights in enumerate(d.w):
  assert all(k in groups and 0<=v<=1 for k,v in weights.items()) and abs(sum(weights.values())-1)<1e-5
  for k,w in weights.items():
   if w>0:groups[k].add([i],w,'REPLACE')
 o.parent=rig;mod=o.modifiers.new('Continuous weighted deformation','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.004);bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(True)
 tris=sum(len(p.vertices)-2 for p in o.data.polygons);assert tris<17000,(key,tris);assert all(p.area>1e-11 for p in o.data.polygons)
 bpy.ops.export_scene.fbx(filepath=str(OUT/f'guardian_{key}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=False,add_leaf_bones=False,armature_nodetype='NULL',bake_anim=False,path_mode='STRIP',embed_textures=False)
 print('GUARDIAN',key,tris,len(m.vertices),'vertices',len(arm.bones),'bones',len(m.materials),'slots');return rig,o

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
preview=os.getenv('GUARDIAN_PREVIEW')
for i,key in enumerate(STYLES):
 rig,skin=export(key,i)
 if preview:
  rig.location.x=(i-1.5)*1.38;rig.rotation_euler.z=(-.14 if i%2 else .20)
  rig.pose.bones['l_arm'].rotation_mode='XYZ';rig.pose.bones['l_arm'].rotation_euler.z=.12;rig.pose.bones['r_arm'].rotation_mode='XYZ';rig.pose.bones['r_arm'].rotation_euler.x=-.19
 else:bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
if preview:
 scene=bpy.context.scene;bpy.ops.object.camera_add(location=(0,-8,2.4));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,1.0))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=5.7;scene.camera=cam
 for loc,power,size,col in [((-3,-4,4),300,3,(1,.82,.65)),((3,-3,2.3),190,3,(.60,.79,1)),((0,2,4),360,2,(1,.8,.55))]:
  bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=col;l.rotation_euler=(Vector((0,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
 scene.world.color=(.055,.055,.055);scene.render.engine='CYCLES';scene.cycles.samples=28;scene.cycles.use_denoising=False;scene.render.resolution_x=1900;scene.render.resolution_y=870;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=preview;bpy.ops.render.render(write_still=True)
