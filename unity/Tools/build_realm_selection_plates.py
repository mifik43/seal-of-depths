"""Creation-screen dioramas of the four existing capitals.
Blender -b --python-exit-code 1 --python this_file.py.
Uses the actual original architectural mesh generator, no external art.
Symbolic miniature silhouettes, not a navigable map or screenshot.
"""
import ast, math, random, struct, zlib
from pathlib import Path
import bpy
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Resources/Textures'
OUT.mkdir(parents=True,exist_ok=True)
src=ROOT/'Tools/build_imperial_architecture.py'
# Reuse authored generator definitions, without running its FBX export loop.
tree=ast.parse(src.read_text())
keep=[]
for node in tree.body:
    if isinstance(node,(ast.Import,ast.ImportFrom,ast.FunctionDef,ast.ClassDef)) or isinstance(node,ast.Assign) and any(isinstance(t,ast.Name) and t.id in ('PI','MAT_COLORS') for t in node.targets):
        keep.append(node)
env={'__file__':str(src)}
exec(compile(ast.Module(body=keep,type_ignores=[]),str(src),'exec'),env)
Model=env['Model']
def mat(name,c,rough=.75):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*c,1)
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Roughness'].default_value=rough
    return m
def mesh(name,verts,faces,m):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(m);return o
def ring_isle(name,x,y,radius,top,depth,soil,ground,seed=1):
    n=64;angles=[i*math.tau/n for i in range(n)]
    rr=[radius*(1+.05*math.sin(5*a+seed)+.035*math.cos(9*a)) for a in angles]
    rows=[(1,top),(.92,top-.24),(.64,top-depth*.56),(.16,top-depth)]
    v=[(x+r*s*math.cos(a),y+r*s*math.sin(a)*.75,z) for s,z in rows for a,r in zip(angles,rr)]
    v.append((x,y,top));f=[]
    for i in range(n):
        j=(i+1)%n;f.append((len(v)-1,i,j))
    for k in range(len(rows)-1):
        for i in range(n):
            j=(i+1)%n;f.append((k*n+i,(k+1)*n+i,(k+1)*n+j,k*n+j))
    ob=mesh(name,v,f,soil);ob.data.materials.append(ground)
    for p in ob.data.polygons:
        if p.index<n:p.material_index=1
    return ob
def model(fn,x,y,width,facade,roof,height=None):
    m=Model();fn(m);obs=m.emit()
    v=[p.co for o in obs for p in o.data.vertices]
    mi=[min(p[i] for p in v) for i in range(3)];ma=[max(p[i] for p in v) for i in range(3)]
    s=width/(ma[0]-mi[0]);sz=height/(ma[2]-mi[2]) if height else s
    for o in obs:
        role=o.data.materials[0].name.split('.')[0]
        if role=='seal_wall':o.data.materials[0]=facade
        if role=='seal_roof':o.data.materials[0]=roof
        o.scale=(s,s,sz);o.location=(x-(mi[0]+ma[0])*s*.5,y-(mi[1]+ma[1])*s*.5,-mi[2]*sz)
    return obs
def cube(name,loc,dimensions,m):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=dimensions;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
def stone(x,y,z,sz,m,rng):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=sz,location=(x,y,z));o=bpy.context.object;o.scale=(rng.uniform(.8,1.3),rng.uniform(.7,1.0),rng.uniform(.85,1.5));o.rotation_euler=(.3,rng.random(),rng.random());o.data.materials.append(m)
def tree(x,y,sz,trunk,leaves,rng):
    bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.12*sz,radius2=.06*sz,depth=sz,location=(x,y,sz*.5));bpy.context.object.data.materials.append(trunk)
    for dx,dy,z,s in [(0,0,.92,.55),(-.28,0,.89,.38),(.23,.05,1.04,.42),(0,.03,1.36,.37)]:
        stone(x+dx*sz,y+dy*sz,z*sz,s*sz,leaves,rng)
def crystal(x,y,z,m):
    bpy.ops.mesh.primitive_cone_add(vertices=6,radius1=.42,radius2=.27,depth=1.3,location=(x,y,z+.65));ob=bpy.context.object;ob.rotation_euler=(.14,.28,.13);ob.data.materials.append(m)
    bpy.ops.mesh.primitive_cone_add(vertices=6,radius1=.27,radius2=0,depth=.6,location=(x+.1,y,z+1.6));bpy.context.object.data.materials.append(m)
def render(realm):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for m in list(bpy.data.materials):bpy.data.materials.remove(m)
    rng=random.Random(606+realm)
    soil=mat('Weathered rock',[(.23,.16,.09),(.45,.44,.40),(.04,.23,.27),(.16,.095,.075)][realm])
    ground=mat('Terrain',[(.24,.32,.11),(.65,.62,.48),(.10,.42,.45),(.28,.22,.21)][realm])
    fac=mat('Capital facade',[(.14,.45,.37),(.75,.70,.53),(.10,.47,.45),(.22,.23,.25)][realm])
    roof=mat('Capital roof',[(.10,.25,.19),(.12,.34,.33),(.05,.18,.35),(.22,.20,.18)][realm],.43)
    paving=mat('Diorama imperial avenue',[(.60,.48,.30),(.83,.78,.62),(.34,.62,.58),(.44,.33,.23)][realm])
    trunk=mat('Trunk',(.21,.10,.045));leaf=mat('Foliage',(.25,.36,.10));rose=mat('Copper rose',(.46,.20,.17));amber=mat('Amber seams',(.95,.43,.09),.3)
    ring_isle('Sculpted terrain vignette',0,0,15,0,5 if realm==1 else 2.8,soil,ground,realm+1)
    cube('Processional avenue',(0,-.4,.03),(2.6,18,.06),paving)
    cube('Cross promenade',(0,0,.04),(23,1.9,.08),paving)
    if realm==3:
        model(lambda m:env['building'](m,0,0,14.5,4.4,.30,6.0,2,5,1.15,'deep'),0,5.3,12.6,fac,roof)
        for x,y,w in [(-7.3,3,4.6),(7.3,3,4.6),(-6.5,-4.3,3.8),(6.5,-4.3,3.8)]:model(lambda m:env['tall_tower'](m,True),x,y,w,fac,roof,7.1 if y>0 else 5.2)
        for x in (-11,-8,8,11):
            for y in (-3.7,1,6):stone(x,y,.6,1.1,soil,rng);crystal(x*.88,y-.8,0,amber)
    else:
        model(env['palace'],0,5.3,13.8,fac,roof)
        if realm==0:
            for i,(x,y) in enumerate([(-6.7,-4.8),(6.7,-4.8),(-7,1),(7,1)]):
                tall=i%3==0;model(lambda m,t=tall:env['building'](m,0,0,5.05,5.47,.60,5.2 if t else 3.55,2 if t else 1,3,1.65,'earth'),x,y,4.2,fac if i%2==0 else rose,roof)
            model(lambda m:env['tall_tower'](m,False),-10,4.5,2.7,fac,roof,7.5)
            for x in (-11,-9,9,11):
                for y in (-4.2,-1.7,2.2):tree(x,y,1.3+rng.random()*.6,trunk,leaf,rng)
        elif realm==1:
            for x,y,w in [(-6.7,-4.7,4.8),(6.7,-4.7,4.8),(-7,1,3.8),(7,1,3.8)]:model(env['rotunda'],x,y,w,fac,roof,4.8)
            for x,y in [(-14,2),(14,-1)]:
                ring_isle('Floating garden',x,y,3.1,-.25,4,soil,ground,round(x))
                objs=model(env['rotunda'],x,y,3,fac,roof,3);[setattr(o,'location',o.location-Vector((0,0,.25))) for o in objs]
        else:
            for x,y,w in [(-7,-4.5,4.0),(7,-4.5,4.0),(-7,1.2,4.8),(7,1.2,4.8)]:model(lambda m:env['marine'](m,True),x,y,w,fac,roof,6.4)
            for x in (-10,-8.5,8.5,10):
                for y in (-2.8,1.2,4.5):
                    m=rose if rng.random()<.54 else fac
                    for i in range(3):
                        bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.16,radius2=.07,depth=1.4+rng.random()*.6,location=(x+i*.19,y+i*.17,.7));o=bpy.context.object;o.rotation_euler=(rng.uniform(-.35,.35),rng.uniform(-.45,.45),0);o.data.materials.append(m)
    scene=bpy.context.scene
    bpy.ops.object.camera_add(location=(32,-49,39));camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,.7))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=38 if realm==1 else 34;scene.camera=camera
    bpy.ops.object.light_add(type='AREA',location=(-22,-22,35));key=bpy.context.object;key.data.energy=13000;key.data.shape='DISK';key.data.size=18;key.rotation_euler=(-key.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.light_add(type='AREA',location=(10,18,16));fill=bpy.context.object;fill.data.energy=5600;fill.data.size=16;fill.rotation_euler=(-fill.location).to_track_quat('-Z','Y').to_euler();fill.data.color=(.72,.86,1)
    scene.world.color=(.4,.4,.4);scene.render.engine='CYCLES';scene.cycles.samples=64;scene.cycles.use_denoising=False;scene.render.film_transparent=True
    scene.render.resolution_x=480;scene.render.resolution_y=320;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.threads_mode='FIXED';scene.render.threads=4
    scene.view_settings.view_transform='Filmic';scene.render.filepath=str(OUT/('realm_select_'+('earth','sky','water','deep')[realm]+'.png'));bpy.ops.render.render(write_still=True)
    print('REALM PLATE',realm,len(bpy.data.objects),scene.render.filepath,flush=True)
for i in range(4):render(i)

# Small original neutral parchment fibre texture. Colour washes are applied
# by the UI, so one 256px image covers the map and all four plates.
def parchment():
    n=256;rng=random.Random(8789);rows=[]
    for y in range(n):
        row=bytearray([0])
        for x in range(n):
            nx=x/n;ny=y/n
            grain=math.sin(nx*42+math.sin(ny*21)*1.8)*1.1+math.sin(ny*113+nx*9)*.8
            cloud=math.sin(nx*11+ny*3)*1.9+math.cos(ny*9-nx*7)*2.1
            vignette=3*((abs(nx-.5)*2)**2+(abs(ny-.5)*2)**2)
            v=round(max(231,min(255,249+grain+cloud-vignette+rng.uniform(-2.2,2.2))))
            row.extend((v,max(0,v-1),max(0,v-3)))
        rows.append(row)
    def chunk(name,data):return struct.pack('>I',len(data))+name+data+struct.pack('>I',zlib.crc32(name+data)&0xffffffff)
    data=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',n,n,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(rows),9))+chunk(b'IEND',b'')
    (OUT/'realm_select_paper.png').write_bytes(data)
parchment()
