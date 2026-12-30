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
 def fin(self,root,tips,normal,mat,weight,thickness=.012,fold=.025,rays=True):
  # A sealed, curved membrane: three radial rows on each side, sculpted
  # thickness and scalloped rim. Individual bony rays follow the same
  # webbing curve; no flat single triangle or crossed billboard.
  origin=Vector(root);normal=Vector(normal).normalized();vs=[];fs=[]
  def curve(a,b,c,d,t):
   return (b*2+(c-a)*t+(a*2-b*5+c*4-d)*t*t+(-a+b*3-c*3+d)*t*t*t)*.5
  outline=list(map(Vector,tips));tips=[]
  for j in range(len(outline)-1):
   a=outline[max(0,j-1)];b=outline[j];c=outline[j+1];d=outline[min(len(outline)-1,j+2)]
   tips.extend((tuple(b),tuple(curve(a,b,c,d,.5))))
  tips.append(tuple(outline[-1]));n=len(tips)
  def point(tip,t,j):return origin.lerp(Vector(tip),t)+normal*(math.sin(PI*t)*fold*(.65+.35*math.cos(j*.885)))
  for layer in (-1,1):
   vs.append(tuple(origin+normal*thickness*layer))
   for k,t in enumerate((.32,.68,1)):
    for j,tip in enumerate(tips):
     p=point(tip,t,j);w=thickness*(1-.63*t)
     vs.append(tuple(p+normal*w*layer))
  side=1+3*n
  for layer in (0,1):
   o=layer*side
   def emit(f):fs.append(tuple(reversed(f)) if layer==0 else f)
   for j in range(n-1):emit((o,o+1+j,o+2+j))
   for k in range(2):
    for j in range(n-1):
     a=o+1+k*n+j;emit((a,a+1,a+n+1,a+n))
  rim=[0,*[1+k*n for k in range(3)],*[1+2*n+j for j in range(1,n)],*[1+k*n+n-1 for k in (1,0)]]
  for a,b in zip(rim,rim[1:]+rim[:1]):fs.append((a,b,b+side,a+side))
  self.add(vs,fs,mat,weight)
  if rays:
   for j in range(0,n,4):
    pts=[tuple(point(tips[j],t,j)+normal*thickness*.6*(1-t)) for t in (0,.30,.68,.96)]
    self.tube(pts,[.010,.009,.006,.0025],'Horn',weight,7,.75)
 def tidal_tail(self):
  # Negative Z is posterior. Adjacent influences only, with the first
  # section blending into pelvis (not bolted to a rigid belt).
  def weights(p):
   d=-p[2]
   if d<.14:k,l,a,b='pelvis','tail_base',.045,.14
   elif d<.37:k,l,a,b='tail_base','tail_mid',.14,.37
   else:k,l,a,b='tail_mid','tail_tip',.37,.60
   t=min(1,max(0,(d-a)/(b-a)));t=t*t*(3-2*t)
   return {k:1-t,l:t}
  path=[(0,.88,-.055),(0,.845,-.145),(0,.78,-.235),(0,.702,-.345),(0,.638,-.455),(0,.60,-.545),(0,.61,-.645),(0,.635,-.70)]
  # This tail lives in the sagittal plane, so X is a stable cross-section
  # frame throughout the S-bend. Generic tube's guide swap near vertical
  # directions made a visible pinch at the previous distal joint. Refine
  # the path with curved intermediate rows, fixed frame and identical
  # adjacent weights along each entire ring: no twisting or skin cracks.
  radii=[.105,.111,.106,.091,.073,.053,.041,.025];centers=[];sizes=[]
  def curve(a,b,c,d,t):return (b*2+(c-a)*t+(a*2-b*5+c*4-d)*t*t+(-a+b*3-c*3+d)*t*t*t)*.5
  pts=list(map(Vector,path))
  for j in range(len(pts)-1):
   a,b,c,d=pts[max(0,j-1)],pts[j],pts[j+1],pts[min(len(pts)-1,j+2)]
   centers.extend((b,curve(a,b,c,d,.5)));sizes.extend((radii[j],(radii[j]+radii[j+1])*.5))
  centers.append(pts[-1]);sizes.append(radii[-1])
  vs=[];fs=[];skin=[];n=14;axis=Vector((1,0,0))
  for j,(center,radius) in enumerate(zip(centers,sizes)):
   tangent=(centers[min(j+1,len(centers)-1)]-centers[max(0,j-1)]).normalized();up=axis.cross(tangent).normalized()
   for k in range(n):
    a=2*PI*k/n;r=radius*(1+.035*math.cos(a*3+j*.34))
    vs.append(tuple(center+axis*(r*math.cos(a))+up*(r*.86*math.sin(a))));skin.append(weights(center))
  for j in range(len(centers)-1):
   for k in range(n):
    a=j*n+k;b=j*n+(k+1)%n;fs.append((a,b,b+n,a+n))
  fs.extend((tuple(reversed(range(n))),tuple(range((len(centers)-1)*n,len(centers)*n))))
  first=len(self.w);self.add(vs,fs,'Shell','pelvis');self.w[first:]=skin
  # Small sculpted membrane ridge along the caudal spine. The caudal
  # fan is vertical and forked, not two rigid lateral spikes.
  for j,index in enumerate((3,5,7,9,11)):
   center=centers[index];radius=sizes[index]
   tangent=(centers[index+1]-centers[index-1]).normalized();up=axis.cross(tangent).normalized()
   # Anchor each ridge inside the actual mesh ring and use exactly that
   # ring's two influences. A bent tail cannot leave free-floating spines.
   start=center+up*(radius*.48)
   end=center+up*(radius*.88+.045)+tangent*.024
   self.spike(tuple(start),tuple(end),.024*(1-.45*j/4),'Edge',lambda p,c=center:weights(c),n=6)
  self.fin((0,.628,-.646),[(.006,.797,-.687),(.014,.825,-.748),(.011,.78,-.80),(-.012,.714,-.777),(0,.633,-.733),(.008,.551,-.773),(-.01,.489,-.792),(-.014,.455,-.74),(-.01,.483,-.674)],(1,0,0),'Edge',weights,.010,.025)
 def tidal_crests(self):
  for s in (-1,1):
   root=(s*.103,1.722,.073)
   # Rearward swept gill fan with shallow folds and bony supports.
   # The taper opens toward the water current rather than resembling ears.
   self.fin(root,[(s*.125,1.856,.006),(s*.200,1.884,-.045),(s*.275,1.844,-.108),(s*.248,1.808,-.131),(s*.309,1.776,-.167),(s*.265,1.735,-.154),(s*.286,1.683,-.156),(s*.214,1.654,-.110),(s*.145,1.668,-.054)],(s*.18,.06,1),'Edge','head',.010,.033)
   # Three short recessed gill arches on the neck, sculpted relief and
   # darker joint gaps underneath the head fan.
   for j in range(3):
    y=1.575+j*.027
    self.tube([(s*.092,y+.012,.122),(s*.112,y,.096),(s*.112,y-.005,.048),(s*.094,y-.011,.016)],[.004,.008,.009,.004],'Joint','neck',7,.72)
    self.tube([(s*.099,y+.021,.120),(s*.119,y+.009,.093),(s*.118,y+.004,.046)],[.0045,.006,.003],'Horn','neck',7,.72)
  self.fin((0,1.10,-.137),[(0,1.18,-.19),(.012,1.23,-.261),(-.01,1.27,-.223),(.01,1.34,-.279),(-.012,1.39,-.226),(.01,1.44,-.268),(0,1.47,-.152)],(1,0,0),'Edge','spine',.009,.020)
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
   if not tide:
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
   self.tidal_crests();self.tidal_tail()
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
 m=bpy.data.materials.new('Guardian_'+role);m.diffuse_color=(*color,1);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=(.42 if key=='tide' and role=='Joint' else .68) if role in ('Shell','Joint','Horn') else .41;bs.inputs['Metallic'].default_value=(.27 if key=='tide' and role=='Edge' else .63) if role in ('Edge','Gold') else .07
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
 if key=='tide':
  bone('tail_base',(0,.87,-.065),(0,.78,-.235),'pelvis')
  bone('tail_mid',(0,.78,-.235),(0,.638,-.455),'tail_base')
  bone('tail_tip',(0,.638,-.455),(0,.635,-.70),'tail_mid')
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
