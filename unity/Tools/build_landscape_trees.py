"""Original Imperial woodland trees: branching birch, spruce, linden.
Two native mesh LODs per species, actual existing foliage art and original
birch bark. No network downloads. Blender -b --python-exit-code 1 --python this.py.
TREE_PREVIEW=/tmp/trees.png renders actual mesh geometry and textures.
"""
import math,random,os,bpy
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'unity/Assets/Resources/Models';TEX=ROOT/'unity/Assets/Resources/Textures';SRC=ROOT/'godot/assets';PI=math.pi
OUT.mkdir(parents=True,exist_ok=True);TEX.mkdir(parents=True,exist_ok=True)

def birch_texture():
    # Authored bark pattern, with lenticels, ivory-gray paper layers,
    # weathered mottling, and deep dark scars. Periodic so UV tiling is clean.
    size=512;rng=random.Random(631);marks=[]
    for _ in range(92):marks.append((rng.random(),rng.random(),rng.uniform(.016,.14),rng.uniform(.002,.011),rng.uniform(.44,.94)))
    pix=[]
    for j in range(size):
        y=j/size
        for i in range(size):
            x=i/size
            n=.030*math.sin(2*PI*(x*13+y*7))+.041*math.sin(2*PI*(x*3-y*2))+.017*math.sin(2*PI*(y*63+x*5))+.018*(rng.random()-.5)
            scar=0
            for a,b,w,h,k in marks:
                dy=min(abs(y-b),1-abs(y-b));
                if dy>h:continue
                dx=min(abs(x-a),1-abs(x-a));q=(dx/w)**2+(dy/h)**2
                if q<1:scar=max(scar,k*(.60+.40*math.sin(PI*(1-q)*.5)))
            base=max(.08,min(.86,.74+n-scar*.68));pix.extend((base*.98,base*.96,base*.89,1))
    image=bpy.data.images.new('Original birch bark',width=size,height=size,alpha=False);image.pixels.foreach_set(pix);image.filepath_raw=str(TEX/'landscape_birch_albedo.png');image.file_format='PNG';image.save();return image
birchmap=birch_texture()

def material(name,color,tex=None,alpha=False):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=.84
 if tex:
  node=nt.nodes.new('ShaderNodeTexImage');node.image=tex;color_node=nt.nodes.new('ShaderNodeMixRGB');color_node.blend_type='MULTIPLY';color_node.inputs[0].default_value=1;color_node.inputs[2].default_value=(*color,1);nt.links.new(node.outputs['Color'],color_node.inputs[1]);nt.links.new(color_node.outputs[0],bs.inputs['Base Color'])
  if alpha:nt.links.new(node.outputs['Alpha'],bs.inputs['Alpha']);bs.inputs['Subsurface Weight' if 'Subsurface Weight' in bs.inputs else 'Subsurface'].default_value=.05
 if alpha:
  if hasattr(m,'surface_render_method'):m.surface_render_method='DITHERED'
  elif hasattr(m,'blend_method'):m.blend_method='CLIP';m.alpha_threshold=.43
 return m
bark=bpy.data.images.load(str(SRC/'real/bark_diff.webp'),check_existing=True);leaf=bpy.data.images.load(str(SRC/'foliage-broadleaf.webp'),check_existing=True);needle=bpy.data.images.load(str(SRC/'foliage-pine.webp'),check_existing=True)
MATS={'birch':(material('Tree_BirchWood',(.91,.92,.89),birchmap),material('Tree_BirchLeaf',(.92,.99,.73),leaf)), 'spruce':(material('Tree_Bark',(.67,.57,.45),bark),material('Tree_Needle',(.70,.85,.67),needle)), 'linden':(material('Tree_Bark',(.86,.80,.69),bark),material('Tree_LindenLeaf',(.72,.86,.54),leaf))}
# Enable alpha in the semantic leaf materials (argument explicit in this step).
for key,t in MATS.items():
 m=t[1];nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');node=next(n for n in nt.nodes if n.type=='TEX_IMAGE');nt.links.new(node.outputs['Alpha'],bs.inputs['Alpha']);
 if hasattr(m,'surface_render_method'):m.surface_render_method='DITHERED'
 elif hasattr(m,'blend_method'):m.blend_method='CLIP';m.alpha_threshold=.43

class MeshDraft:
 def __init__(self):self.v=[];self.f=[];self.uv=[]
 def add(self,v,f,uv):
  n=len(self.v);self.v.extend(v);self.f.extend(tuple(n+i for i in q) for q in f);self.uv.extend(uv)
 def object(self,name,mat,smooth=True):
  mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);mesh.materials.append(mat)
  layer=mesh.uv_layers.new(name='SurfaceUV');
  for p in mesh.polygons:
   p.use_smooth=smooth
   for li in p.loop_indices:layer.data[li].uv=self.uv[mesh.loops[li].vertex_index]
  return obj
 def tube(self,pts,radii,n=10,uvscale=1):
  v=[];f=[];uv=[];length=0
  for i,p in enumerate(pts):
   p=Vector(p)
   if i:length+=(Vector(pts[i])-Vector(pts[i-1])).length
   axis=Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)]);axis.normalize();guide=Vector((0,1,0)) if abs(axis.y)<.95 else Vector((1,0,0));side=axis.cross(guide).normalized();up=axis.cross(side).normalized()
   for j in range(n+1):
    a=j*2*PI/n;rad=radii[i]*(1+.075*math.sin(a*5+i*.67)+.035*math.cos(a*3-i*.47));v.append(tuple(p+rad*(side*math.cos(a)+up*math.sin(a))));uv.append((j/n,length*uvscale))
  for i in range(len(pts)-1):
   for j in range(n):a=i*(n+1)+j;f.append((a,a+1,a+n+2,a+n+1))
  # Replace true seam caps with fan center, not degenerate tip triangles.
  for i,rev in ((0,True),(len(pts)-1,False)):
   center=len(v);v.append(tuple(pts[i]));uv.append((.5,.5))
   for j in range(n):a=i*(n+1)+j;f.append((center,a+1,a) if rev else (center,a,a+1))
  self.add(v,f,uv)
 def card(self,center,direction,width,height,roll,curved=True):
  # Foliage is arranged as curved twig sprays along real branches, not
  # giant intersecting cross cards through the crown/trunk.
  d=Vector(direction).normalized();guide=Vector((0,0,1)) if abs(d.z)<.90 else Vector((0,1,0));side=d.cross(guide).normalized();side=(side*math.cos(roll)+d.cross(side)*math.sin(roll)).normalized();normal=side.cross(d).normalized();center=Vector(center)
  v=[];f=[];uv=[];rs=3 if curved else 2
  for i in range(rs):
   t=i/(rs-1);at=center+d*(t-.46)*height+normal*(math.sin(PI*t)*height*.11 if curved else 0);w=width*(.78+.22*math.sin(PI*t))*.5
   v.extend([tuple(at-side*w),tuple(at+side*w)]);uv.extend([(0,t),(1,t)])
  for i in range(rs-1):a=i*2;f.append((a,a+1,a+3,a+2))
  self.add(v,f,uv)

def tree(key,low):
 rng=random.Random({'birch':810,'spruce':751,'linden':940}[key]);wood=MeshDraft();fol=MeshDraft();h={'birch':6.2,'spruce':6.8,'linden':5.5}[key];base={'birch':.19,'spruce':.24,'linden':.30}[key];n=8 if low else 12
 def trunk(t):return Vector((.15*math.sin(t*PI*1.3)+(.12 if key=='birch' else .04)*t,t*.10*math.sin(t*PI*2),h*t))
 ts=[i/(8 if low else 13) for i in range((8 if low else 13)+1)];pts=[trunk(t) for t in ts];radii=[base*(1-t)**.75+.012 for t in ts];radii[0]*=1.48;radii[1]*=1.14;wood.tube(pts,radii,n,1.1)
 # Real shallow roots and basal flare, no spherical trunk decorations.
 for i in range(4 if low else 7):
  a=i*2.39996;radius=base*rng.uniform(1.7,2.7);wood.tube([(0,0,.19),(math.cos(a)*radius*.60,math.sin(a)*radius*.60,.085),(math.cos(a)*radius,math.sin(a)*radius,.018)],[base*.36,base*.20,.012],6 if low else 8,1.2)
 if key=='spruce':
  # Natural whorled branches, tiered conical silhouette, tips droop.
  tiers=6 if low else 8
  for tier in range(tiers):
   t=.26+.67*tier/(tiers-1);center=trunk(t);length=2.05*(1-t)**.86+.25;branches=4 if low else 5
   for i in range(branches):
    a=i*2*PI/branches+tier*.56+rng.uniform(-.14,.14);d=Vector((math.cos(a),math.sin(a),0));side=Vector((-d.y,d.x,0));l=length*rng.uniform(.85,1.10)
    pts=[center,center+d*l*.33+Vector((0,0,-.04)),center+d*l*.67+Vector((0,0,-.18)),center+d*l+Vector((0,0,-.17))]
    rad=.045*(1-t)+.014;wood.tube(pts,[rad,rad*.85,rad*.45,.006],6 if low else 8,1.1)
    sprigs=3 if low else 4
    for j in range(sprigs):
     q=(j+1)/(sprigs+1);origin=center+d*l*q+Vector((0,0,-.13*q))
     for sign in (-1,1):
      end=origin+side*sign*l*(.32-.12*q)+d*l*.28+Vector((0,0,-.06));vec=end-origin
      if not low and j==1:wood.tube([origin,origin.lerp(end,.48),end],[.010,.007,.0028],5,1.2)
      for k in range(1 if low else 2):
       v=vec.normalized()+Vector((0,0,.40+.62*k));fol.card(origin.lerp(end,.60)+Vector((0,0,k*.085)),v,.70*l*(.6+.4*(1-q)),.95*l*(.65+.35*(1-q)),rng.uniform(-1.35,1.35),not low)
    fol.card(pts[-1],d+Vector((0,0,.55)),.60*l,.80*l,rng.uniform(-.7,.7),not low)
  for i in range(4 if low else 8):a=i*2.4;fol.card(trunk(.91)+Vector((math.cos(a)*.14,math.sin(a)*.14,.15)),(math.cos(a)*.3,math.sin(a)*.3,.8),.43,.88,a,not low)
 else:
  # Branch systems diverge by species: slender, ascending birch vs spreading
  # broad linden. Twig leaves are anchored only near the growing branch tips.
  branches=7 if low else (14 if key=='birch' else 12)
  for i in range(branches):
   t=(.42 if key=='birch' else .28)+(.49 if key=='birch' else .60)*i/(branches-1);start=trunk(t);a=i*2.399963+rng.uniform(-.25,.25);d=Vector((math.cos(a),math.sin(a),0));side=Vector((-d.y,d.x,0));bulge=math.sin((i+1)/(branches+1)*PI)**.65
   l=(1.68 if key=='birch' else 2.45)*bulge*rng.uniform(.85,1.1);rise=(.66 if key=='birch' else .41)*l
   end=start+d*l+Vector((0,0,rise));p1=start+d*l*.30+Vector((0,0,rise*.46));p2=start+d*l*.70+side*.11+Vector((0,0,rise*.76));r=.065*(1-t)+(.012 if key=='birch' else .034)
   wood.tube([start,p1,p2,end],[r,r*.83,r*.44,.008],6 if low else 9,1.15)
   twigs=4 if low else 7
   for j in range(twigs):
    q=.34+.61*j/(twigs-1);origin=start.lerp(end,q);sign=-1 if j%2==0 else 1
    twigL=(.50 if key=='birch' else .70)*rng.uniform(.7,1.15);tip=origin+d*.38+side*sign*twigL+Vector((0,0,.38 if key=='birch' else .28));vec=tip-origin
    if not low:wood.tube([origin,origin.lerp(tip,.55),tip],[r*.24,r*.12,.003],5,1.15)
    sprays=3 if low else 6
    for k in range(sprays):
     ang=a+(k-2.5)*.8+rng.uniform(-.4,.4);v=Vector((math.cos(ang)*.60,math.sin(ang)*.60,.53 if key=='birch' else .35));at=origin.lerp(tip,.40+.62*k/(sprays-1))+Vector((rng.uniform(-.12,.12),rng.uniform(-.12,.12),rng.uniform(-.09,.15)))
     scale=rng.uniform(.80,1.2)*(1.26 if low else 1);size=(.63 if key=='birch' else .77)*scale;fol.card(at,v,size,size*1.10,rng.uniform(-1.35,1.35),not low)
   for j in range(3 if low else 6):ang=a+j*1.1;fol.card(end+Vector((math.cos(ang)*.12,math.sin(ang)*.12,.08)),(math.cos(ang)*.55,math.sin(ang)*.55,.65),.74 if not low else .96,.79 if not low else .99,rng.uniform(-1,1),not low)
  for i in range(5 if low else 12):a=i*2.40;fol.card(trunk(.91)+Vector((math.cos(a)*.23,math.sin(a)*.23,.12)),(math.cos(a)*.45,math.sin(a)*.45,.75),.7,.86,rng.uniform(-1,1),not low)
 return wood,fol

def export(key,low):
 d,f=tree(key,low);mat=MATS[key];a=d.object('Wood_'+key,mat[0]);b=f.object('Canopy_'+key,mat[1],True)
 # Correct closed bark winding; foliage is a two-sided cutout at runtime.
 bpy.ops.object.select_all(action='DESELECT');a.select_set(True);bpy.context.view_layer.objects.active=a;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');b.select_set(True)
 tag=key+('_lod' if low else '');tris=sum(len(p.vertices)-2 for o in (a,b) for p in o.data.polygons)
 assert tris<(2500 if low else 9500),(tag,tris)
 assert all(p.area>1e-10 for o in (a,b) for p in o.data.polygons)
 bpy.ops.export_scene.fbx(filepath=str(OUT/f'landscape_tree_{tag}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,path_mode='STRIP',embed_textures=False)
 print('TREE',tag,tris,'triangles',len(a.data.vertices)+len(b.data.vertices),'vertices, 2 renderers');return a,b
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);preview=os.getenv('TREE_PREVIEW')
for i,key in enumerate(('birch','spruce','linden')):
 for low in (False,True):
  a,b=export(key,low)
  if preview and not low:a.location.x=b.location.x=(i-1)*5.5
  else:bpy.data.objects.remove(a,do_unlink=True);bpy.data.objects.remove(b,do_unlink=True)
if preview:
 # Actual generated assets in a ground-level woodland composition.
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.025));g=bpy.context.object;g.data.materials.append(material('Preview ground',(.13,.21,.10)))
 scene=bpy.context.scene;bpy.ops.object.camera_add(location=(0,-18,5));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,3.2))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=17.7;scene.camera=cam
 bpy.ops.object.light_add(type='SUN',location=(0,0,8));sun=bpy.context.object;sun.rotation_euler=(math.radians(31),math.radians(-29),math.radians(-25));sun.data.energy=2.3;sun.data.color=(1,.87,.69);sun.data.angle=.13
 scene.world.use_nodes=True;bg=scene.world.node_tree.nodes.get('Background');bg.inputs['Color'].default_value=(.48,.65,.82,1);bg.inputs['Strength'].default_value=.52
 scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=1700;scene.render.resolution_y=820;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=preview;bpy.ops.render.render(write_still=True)
