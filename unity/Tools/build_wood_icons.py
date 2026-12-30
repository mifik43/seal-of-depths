"""Render the four original woodworking icons (orthographic, transparent).
Regeneration: blender -b --python-exit-code 1 --python unity/Tools/build_wood_icons.py
No downloads, reference imagery, external models, or game/runtime dependencies.
Committed 128px outputs are copied by prepare_inventory_art.py, so normal CI
asset preparation needs neither an additional Blender run nor a new texture.
"""
from pathlib import Path
import bpy,math,random
from mathutils import Vector
OUT=Path(__file__).resolve().parent/'art'/'wood_icons'
OUT.mkdir(parents=True,exist_ok=True)


def material(name,light,dark,scale=(.32,7,9),rough=.63,bump=.18):
    m=bpy.data.materials.new(name);m.use_nodes=True
    n=m.node_tree.nodes;l=m.node_tree.links;bs=n.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=rough
    tc=n.new('ShaderNodeTexCoord');mapping=n.new('ShaderNodeVectorMath');mapping.operation='MULTIPLY';mapping.inputs[1].default_value=scale
    noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=4.5;noise.inputs['Detail'].default_value=3.0;noise.inputs['Roughness'].default_value=.72
    ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.16;ramp.color_ramp.elements[0].color=(*dark,1);ramp.color_ramp.elements[1].position=.82;ramp.color_ramp.elements[1].color=(*light,1)
    bm=n.new('ShaderNodeBump');bm.inputs['Strength'].default_value=bump;bm.inputs['Distance'].default_value=.035
    l.new(tc.outputs['Generated'],mapping.inputs[0]);l.new(mapping.outputs[0],noise.inputs['Vector']);l.new(noise.outputs['Fac'],ramp.inputs[0]);l.new(ramp.outputs['Color'],bs.inputs['Base Color']);l.new(noise.outputs['Fac'],bm.inputs['Height']);l.new(bm.outputs['Normal'],bs.inputs['Normal']);return m


def flat(name,color,rough=.5,metal=0):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal;return m

def mesh(name,verts,faces,mat,bevel=0,smooth=False):
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
    for p in data.polygons:p.use_smooth=smooth
    if bevel:
        b=o.modifiers.new('Sawn edge bevel','BEVEL');b.width=bevel;b.segments=3;b.affect='EDGES';b.limit_method='ANGLE';b.angle_limit=.25
        w=o.modifiers.new('Face weighted normals','WEIGHTED_NORMAL');w.keep_sharp=True
    return o

def bar(name,points,width,depth,mat):
    # Solid continuous swept plank. Horizontal curve and rise are authored;
    # grain direction follows plank length, not painted fake isometry.
    v=[];f=[]
    for i,(x,y,z) in enumerate(points):
        p=Vector((x,y,z));prev=Vector(points[max(0,i-1)]);nxt=Vector(points[min(len(points)-1,i+1)]);t=(nxt-prev).normalized();s=Vector((-t.y,t.x,0)).normalized()*width/2;u=t.cross(s.normalized()).normalized()*depth/2
        for q in (-s-u,s-u,s+u,-s+u):v.append(tuple(p+q))
    for i in range(len(points)-1):
        for j in range(4):f.append((i*4+j,i*4+(j+1)%4,(i+1)*4+(j+1)%4,(i+1)*4+j))
    f.extend([(3,2,1,0),tuple((len(points)-1)*4+j for j in range(4))]);return mesh(name,v,f,mat,.018)

def log(name,y,z,length,r,seed,bark,end,ring):
    rng=random.Random(seed);N=24;R=7;v=[];f=[];offset=-length/2
    for k in range(R):
        t=k/(R-1);cx=offset+length*t
        for j in range(N):
            a=j*math.tau/N;rv=r*(1+.075*math.sin(5*a+seed)+.035*rng.uniform(-1,1))*(1-.09*t)
            v.append((cx,y+math.cos(a)*rv,z+math.sin(a)*rv))
    for k in range(R-1):
        for j in range(N):f.append((k*N+j,k*N+(j+1)%N,(k+1)*N+(j+1)%N,(k+1)*N+j))
    obj=mesh(name+' bark',v,f,bark,0,True)
    # Sawn cross section, uneven but closed; visible end-grain concentric rings.
    for k,sgn in [(0,-1),(R-1,1)]:
        centre=(v[k*N][0],y,z);cap=[centre]+[v[k*N+j] for j in range(N)];faces=[(0,j+1,(j+1)%N+1) if sgn==-1 else (0,(j+1)%N+1,j+1) for j in range(N)]
        mesh(name+' exposed heartwood',cap,faces,end,0)
        for rad in (.27,.48,.69,.86):
            vv=[];ff=[]
            for i in range(N):
                a=math.tau*i/N;rr=r*rad*(1+.05*math.sin(4*a+seed))*(1-.09*k/(R-1))
                for dr in (-.009,.009):vv.append((centre[0]+sgn*.002,y+(rr+dr)*math.cos(a),z+(rr+dr)*math.sin(a)))
            for j in range(N):ff.append((j*2,j*2+1,((j+1)%N)*2+1,((j+1)%N)*2))
            mesh(name+' annual ring',vv,ff,ring)

def peg(x,y,z,mat,radius=.037):
    bpy.ops.mesh.primitive_cylinder_add(vertices=14,radius=radius,depth=.038,location=(x,y,z));o=bpy.context.object;o.data.materials.append(mat)
    b=o.modifiers.new('Rounded fastener','BEVEL');b.width=.009;b.segments=2

def reset():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for m in list(bpy.data.materials):
        if m.users==0:bpy.data.materials.remove(m)

def render(key,fn,cam=(3.1,-4.5,3.8),scale=3.2,target=(0,0,.2)):
    reset();scene=bpy.context.scene
    fn()
    bpy.ops.object.camera_add(location=cam);camera=bpy.context.object;camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=scale;scene.camera=camera
    for name,p,energy,size,col in [('Softbox',(-1,-3,5),430,4,(1,.91,.76)),('Fill',(3,0,3),185,3,(.76,.86,1)),('Rim',(0,3,4),330,2,(1,.94,.8))]:
        bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=col;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
    world=scene.world or bpy.data.worlds.new('Studio');scene.world=world;world.use_nodes=True;world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.30,.40,1);world.node_tree.nodes.get('Background').inputs[1].default_value=.38
    scene.render.engine='CYCLES';scene.cycles.samples=96;scene.cycles.use_denoising=False;scene.cycles.max_bounces=4;scene.cycles.seed=23
    scene.render.resolution_x=128;scene.render.resolution_y=128;scene.render.resolution_percentage=100;scene.render.film_transparent=True;scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.view_settings.view_transform='AgX';scene.render.filepath=str(OUT/(key+'.png'));bpy.ops.render.render(write_still=True)


def wood():
    bark=material('Rough oak bark',(.27,.12,.038),(.035,.014,.006),(.4,9,13),.87,.55);end=material('Fresh oak heartwood',(.69,.43,.18),(.27,.13,.04),(1,4,4),.76,.12);ring=flat('Dark annual growth',(.14,.052,.014),.8)
    log('Lower trunk',-.31,.29,2.38,.29,5,bark,end,ring);log('Second trunk',.33,.30,2.13,.27,13,bark,end,ring);log('Stacked branch',.0,.76,1.96,.21,24,bark,end,ring)


def plank():
    oak=material('Planed honey oak',(.62,.36,.13),(.23,.105,.025),(.28,6,9),.67,.22);edge=material('Richer board',(.48,.25,.085),(.14,.059,.014),(.34,7,10),.69,.2)
    bar('Broad lower sawn boards',[(-1.22,-.28,.115),(1.22,-.28,.115)],.64,.21,edge);bar('Second sawn board',[(-1.1,.38,.115),(1.1,.38,.115)],.58,.21,oak)
    bar('Offset raised board',[(-1.04,-.13,.35),(1.28,-.13,.35)],.64,.20,oak)
    # Sparse obvious wood grain grooves across raised face.
    grain=flat('Fine dark grain',(.13,.062,.020),.9)
    for y in (-.33,-.18,.06):bar('Planer grain',[(-.78,y,.453),(-.11,y+.014,.453),(.56,y-.01,.453),(1.09,y,.453)],.012,.003,grain)


def ship_plank():
    oak=material('Dark tarred marine timber',(.31,.20,.095),(.065,.037,.016),(.30,5,8),.54,.23);teal=material('Weathered painted outer plank',(.055,.30,.29),(.014,.092,.10),(.45,7,10),.57,.24);brass=flat('Warm brass rivets',(.50,.29,.085),.32,.72)
    # Two pre-shaped curved strakes, taper/hooked prow rise visible at 44px.
    for j in range(2):
        pts=[]
        for i in range(13):
            t=i/12;x=-1.24+2.42*t;y=-.50+.78*t*t+j*.46;z=.17+.37*t*t*t+j*.15;pts.append((x,y,z))
        bar('Bent sealed ship strake '+str(j),pts,.41,.19,teal if j else oak)
        for i in (2,5,8,11):x,y,z=pts[i];peg(x,y,z+.101,brass,.045)
    # Crosswise small joinery notch at low end separates it from ordinary stacks.
    bar('Fitted beveled tenon',[(-1.27,-.55,.14),(-1.48,-.62,.14)],.22,.13,oak)


def ship_hull():
    dark=material('Tarry curved hull oak',(.31,.17,.062),(.071,.030,.009),(.25,7,9),.65,.3);honey=material('Cutaway oak ribs',(.53,.29,.091),(.15,.061,.014),(.35,6,8),.65,.2);teal=material('Weathered marine sheer strake',(.06,.27,.25),(.018,.074,.08),(.30,7,9),.61,.2);brass=flat('Peg and rivet',(.43,.23,.076),.31,.55)
    # A recognisable open boat-like cross section, with actual curved planks
    # and ribs; visible interior gives it a different silhouette from planks.
    for side in (-1,1):
        for r in range(4):
            t=(r+.46)/4;z=.15+.75*t;y=side*(.10+.56*math.sin(t*math.pi/2));path=[]
            for i in range(17):
                u=i/16;x=-1.19+2.38*u;curv=.46+.54*math.sin(math.pi*u)**.65;path.append((x,y*curv,z+.26*abs(2*u-1)**2))
            # plank vertical faces: broad stepped strakes around the ribs.
            v=[];f=[]
            for i,(x,y,z) in enumerate(path):
                for dy,dz in ((-.045,-.11),(.045,-.11),(.045,.11),(-.045,.11)):v.append((x,y+dy,z+dz))
            for i in range(len(path)-1):
                for j in range(4):f.append((i*4+j,i*4+(j+1)%4,(i+1)*4+(j+1)%4,(i+1)*4+j))
            f.extend([(3,2,1,0),tuple((len(path)-1)*4+j for j in range(4))]);mesh('Curved hull strake',v,f,teal if r==3 else dark,.016)
    # Visible open ribs and keel with continuous bent shapes.
    bar('Heavy keel',[(-1.35,0,.15),(0,0,.04),(1.35,0,.15)],.15,.18,honey)
    for x in (-.68,0,.68):
        curv=.46+.54*math.sin(math.pi*(x+1.19)/2.38)**.65;points=[]
        for i in range(15):
            a=-math.pi/2+math.pi*i/14;y=.63*curv*math.sin(a);z=.94-.80*math.cos(a)+.26*abs(x/1.19)**2;points.append((x,y,z))
        # Cross-section curve runs along Y; its width is longitudinal.
        bar('Bent hull rib',points,.13,.115,honey)
    bar('Forward cap',[(-1.18,-.22,.97),(-1.27,0,1.04),(-1.18,.22,.97)],.14,.12,honey)
    bar('After cap',[(1.18,-.22,.97),(1.27,0,1.04),(1.18,.22,.97)],.14,.12,honey)


render('wood',wood,cam=(4.5,-3.7,3.2),scale=3.0,target=(0,0,.45))
render('plank',plank,cam=(3.6,-4.5,4.0),scale=2.85,target=(0,0,.2))
render('ship_plank',ship_plank,cam=(4.2,-4.5,4.2),scale=3.20,target=(-.08,0,.43))
render('ship_hull',ship_hull,cam=(3,-4.2,3.5),scale=3.05,target=(0,0,.58))
print('Rendered 4 original woodworking icons:', OUT)
