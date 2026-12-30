"""Original imperial portrait variants from existing CC0 MakeHuman anatomy.
Run: blender -b --python-exit-code 1 --python unity/Tools/build_realm_heads.py
Optional environment variable REALM_PORTRAIT_PREVIEW=/tmp/portrait.png renders actual meshes.
"""
import math, os, bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'unity/Assets/Resources/Models'
SRC=ROOT/'godot/assets/character-head-hm08.obj'
styles=[('adventurer',(0.56,.31,.20),(.045,.018,.012)),('veteran',(.44,.25,.16),(.27,.26,.23)),('scholar',(.68,.43,.31),(.10,.034,.02)),('artisan',(.36,.20,.125),(.035,.024,.016))]
# Blender Y is face forward, Z up. Export matches existing head FBX axes.

def material(name,color,rough=.7):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=rough
    return m

def mesh(name,verts,faces,mat):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
    for f in o.data.polygons:f.use_smooth=True
    return o

def profile(name,rows,mat,steps=24,lo=-math.pi,hi=math.pi):
    vs=[];fs=[]
    for k,(z,rx,ry,cx,cy,fold,fringe) in enumerate(rows):
        for j in range(steps+1):
            a=lo+(hi-lo)*j/steps;rep=1+fold*(math.sin(a*7+z*28)+.45*math.sin(a*13-z*18));vs.append((cx+rx*math.sin(a)*rep,cy+ry*math.cos(a)*rep,z+fringe*math.cos(a)))
    for k in range(len(rows)-1):
        for j in range(steps):
            a=k*(steps+1)+j;fs.append((a,a+steps+1,a+steps+2,a+1))
    return mesh(name,vs,fs,mat)

def ridge(name,points,widths,mat,depth=.0015,steps=5):
    vs=[];fs=[]
    for i,(x,y,z) in enumerate(points):
        for j in range(steps):
            a=-math.pi/2+math.pi*j/(steps-1);vs.append((x,y+depth*math.cos(a),z+widths[i]*.5*math.sin(a)))
    for i in range(len(points)-1):
        for j in range(steps-1):
            a=i*steps+j;fs.append((a,a+1,a+steps+1,a+steps))
    if points[-1][0]<points[0][0]:fs=[tuple(reversed(f)) for f in fs]
    return mesh(name,vs,fs,mat)

# Opaque, continuous sculpted hair surface. All folds, hairline wisps and
# sweep follow one connected scalp, not detached painted leaf/ribbon pieces.
def sculpt_hair(head_bvh,key,index,hairmat,strandmat,natural=False):
    # The detailed civilian cap follows the same swept design, but makes
    # more narrow connected locks and a lower skull-hugging crown.
    n=72 if natural else 52
    ring_t=(0,.10,.21,.34,.48,.62,.75,.86,.95) if natural else (0,.14,.30,.48,.65,.82,.94)
    center=Vector((0,-.006,0))
    peakx=(.014,-.003,-.014,.009)[index]
    twist=.75 if natural else (.67,.22,-.62,.38)[index]
    def line(a):
        front=max(0,math.cos(a));back=max(0,-math.cos(a))
        z=(.182,.190,.173,.181)[index]+(.054,.054,.060,.049)[index]*front**.76-(.019,.022,.021,.022)[index]*back
        g=lambda at,width:math.exp(-((a-at)/width)**2)
        z-= (.020,.009,.025,.018)[index]*(g(1.34,.24)+g(-1.34,.24))
        if index==0:z+=.009*g(.38,.23)-.023*g(-.45,.36)-.011*g(-.83,.24)
        elif index==1:z+=.015*(g(.64,.29)+g(-.64,.29))-.003*g(.10,.36)
        elif index==2:z+=.012*g(-.35,.24)-.024*g(.47,.35)-.007*g(.91,.23)
        else:z+=.006*g(.42,.27)-.018*g(-.29,.40)
        # Narrow, connected wisps around the edge; no planar bangs glued on.
        return z+.0023*math.sin(5*a+index*.8)+.0018*math.cos(11*a-index*.5)+(0.0014*math.sin(17*a)+.0009*math.cos(23*a) if natural else 0)
    def cast(angle,z):
        d=Vector((math.sin(angle),math.cos(angle),0));origin=center+d*.25+Vector((0,0,z))
        pt,*_=head_bvh.ray_cast(origin,-d,.34)
        return pt,d
    verts=[];faces=[];roots=[]
    for t in ring_t:
        lift=math.sin(math.pi*t)**.80
        for j in range(n):
            a0=-math.pi+2*math.pi*j/n;a=a0+twist*t**1.25
            z0=line(a0);z=z0+(.3075-z0)*math.sin(t*math.pi/2)
            pt,d=cast(a,z)
            if pt is None: # Last crown ring may be beyond the original scalp.
                sample=max(z0,.302);pt,d=cast(a,sample)
                if pt is None:raise RuntimeError('Missing scalp '+key)
                pt=center+(pt-center)*.42;pt.z=z
            # Directional sculpting: broad curved lock valleys and subtle
            # narrower grooves, all part of one surface. The sweep of the
            # angular rows curves these valleys from hairline to crown.
            clumps=.5+.5*math.cos((12 if natural else 8+index%2)*a0+index*.6+.40*math.sin(a0*2))
            fine=(.0010 if natural else .0012)*math.cos((23 if natural else 17)*a0+index*.7)
            flow=((.0078 if natural else .0098)*clumps**(1.5 if natural else 1.7)-(.0025 if natural else .0034)+fine)*lift
            bulge=(.0035 if natural else (.0050,.0018,.0052,.0030)[index])*math.cos(a0+(.55,.20,-.55,.5)[index])*lift
            # The swept fringe is an actual connected overhang, tapering into
            # the scalp. Its underside closes down to the skull at the edge.
            fringe=max(0,math.cos(a0))**2.5 * (clumps**1.2) * math.exp(-((t-.16)/.25)**2)
            width=.0024+(.0095 if natural else (.0115,.0085,.0118,.0112)[index])*lift+flow+bulge+(.0075 if natural else (.010,.004,.010,.008)[index])*fringe
            v=pt+d*width+Vector((peakx*t*t,.0015*t,(.0178 if natural else .0242)*t**1.32+(.0019 if natural else .0029)*lift*math.sin((8 if natural else 6)*a0+index)))
            verts.append(tuple(v))
            if t==0:roots.append(tuple(pt-d*.0016+Vector((0,0,.001))))
    for k in range(len(ring_t)-1):
        for j in range(n):
            a=k*n+j;b=k*n+(j+1)%n;faces.append((a,a+n,b+n,b))
    top=len(verts);verts.append((peakx,-.007,.325 if natural else .332))
    for j in range(n):faces.append(((len(ring_t)-1)*n+j,top,(len(ring_t)-1)*n+(j+1)%n))
    rim_start=len(verts);verts.extend(roots)
    for j in range(n):
        b=(j+1)%n;faces.append((j,b,rim_start+b,rim_start+j))
    cap=mesh('FlowingScalp_'+key,verts,faces,hairmat)
    cap.data.materials.append(strandmat)
    # Hair-direction UVs are attached to the actual tessellated scalp. Seam
    # UVs unwrap across the back; no new visible seam or additional renderer.
    uv=cap.data.uv_layers.new(name='UVMap')
    for poly in cap.data.polygons:
        j=poly.index%n;k=poly.index//n
        if 2<=k<=4 and j in ((11+index*3)%n,(32-index*2)%n):poly.material_index=1
        for loop_id in poly.loop_indices:
            vi=cap.data.loops[loop_id].vertex_index
            if vi==top:u=(j+.5)/n;v=1.
            elif vi>=rim_start:
                ui=vi-rim_start;u=ui/n if ui!=0 or j!=n-1 else 1.;v=0.
            else:
                ui=vi%n;u=ui/n if ui!=0 or j!=n-1 else 1.;v=ring_t[vi//n]
            uv.data[loop_id].uv=(u,v)
    return [cap]

def make(style,index,natural=False):
    key,skin,hair=style
    bpy.ops.wm.obj_import(filepath=str(SRC),forward_axis='NEGATIVE_Z',up_axis='Y')
    o=bpy.context.selected_objects[0];bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.name='Face_skin';o.data.name='Sculpted CC0 face '+key
    coords=[v.co.copy() for v in o.data.vertices];low=[min(v[i] for v in coords) for i in range(3)];high=[max(v[i] for v in coords) for i in range(3)];scale=.309/(high[2]-low[2]);mid=(low[1]+high[1])*.5
    for v in o.data.vertices:
        x,y,z=v.co;x*=scale;y=(y-mid)*scale;z=(z-low[2])*scale
        # Gentle anatomy variation, not scaled copies: square veteran jaw,
        # long scholar chin, broad artisan cheek and softer adventurer brows.
        jaw=math.exp(-((z-.085)/.052)**2);cheek=math.exp(-((z-.137)/.037)**2)
        x*=1+([-.025,.12,-.09,.075][index])*jaw+([0,.045,-.025,.09][index])*cheek
        y+=([0,.003,-.002,.002][index])*jaw*max(0,y/.13)
        if natural:
            # Small anatomical changes on the original CC0 base, not a
            # different face: round the malar cheek, a soft nose bridge,
            # slightly tucked outer ear and gentler adult mandibular line.
            forward=max(0,min(1,y/.075));cheek_gain=math.exp(-((abs(x)-.045)/.022)**2-((z-.137)/.036)**2)
            y+=.0023*forward*cheek_gain+.0014*forward*math.exp(-(x/.017)**2-((z-.145)/.034)**2)
            x*=1-.018*jaw-.024*math.exp(-((abs(x)-.096)/.018)**2-((z-.147)/.054)**2)
        v.co=(x,y,z)
    o.data.update();bvh=BVHTree.FromObject(o,bpy.context.evaluated_depsgraph_get())
    def surface(x,z,fallback=.100):
        p,*_=bvh.ray_cast(Vector((x,.25,z)),Vector((0,-1,0)),.45)
        return p.y if p else fallback
    skinmat=material('PortraitSkin_'+key,skin,.72);lip=material('PortraitLip_'+key,tuple(v*.70 for v in skin),.65);lid=material('PortraitLid_'+key,tuple(v*.55 for v in skin));hairmat=material('PortraitHair_'+key,hair,.68);strand=material('PortraitStrand_'+key,tuple(min(.8,v*1.055) for v in hair),.64)
    white=material('PortraitSclera_'+key,(.72,.68,.59),.42);iris=material('PortraitIris_'+key,[(.10,.19,.09),(.12,.21,.23),(.18,.10,.043),(.12,.09,.04)][index],.32);pupil=material('PortraitPupil_'+key,(.008,.006,.005),.28)
    o.data.materials.clear()
    for mat in [skinmat,lip,lid]:o.data.materials.append(mat)
    for poly in o.data.polygons:
        poly.use_smooth=True;c=poly.center
        # Anatomical closed lips, subtle eyelid hue; not large painted discs.
        if abs(c.x)<.035 and .071<c.z<.087 and c.y>.103:poly.material_index=1
        # Keep eyelids skin-toned; angular polygon patches are conspicuous.
    mod=o.modifiers.new('Preserve facial profile mobile','DECIMATE');mod.ratio=min(1.,(4200 if natural else 2200)/max(1,sum(len(p.vertices)-2 for p in o.data.polygons)));bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    objects=[o];lid_targets={};rim_targets={}
    # The anatomical socket contains a rear interior surface ~40mm behind
    # the lids. Never project separate whites/discs onto that surface: this
    # folded the iris around the cavity. A single convex, continuous cornea
    # uses outer facial landmarks; pupil/iris/white share concentric edges.
    for side in (-1,1):
        cx=side*.040;cz=.1595;rx=.0185;rz=.0095
        n=20 if natural else 12
        def facial(x):return .5*(surface(x,.172)+surface(x,.148))
        A=facial(cx-rx);B=facial(cx);C=facial(cx+rx)
        def cornea(x,z):
            u=(x-cx)/rx;v=(z-cz)/rz
            face=B+.5*(C-A)*u+.5*(A+C-2*B)*u*u
            return face-.0007-.0042*(u*u+v*v)
        pts=[(cx,cornea(cx,cz),cz)];faces=[];roles=[]
        # Smooth shared surfaces, not overlapping circular plates. The iris
        # has actual radial coordinates, and the sclera tucks under the lids.
        for ax,az in (((.0027,.0027),(.00635,.00635),(.0126,.008), (rx,rz)) if natural else ((.00255,.00255),(.0057,.0057),(.012,.0078),(rx,rz))):
            for i in range(n):
                a=2*math.pi*i/n;x=cx+ax*math.cos(a);z=cz+az*math.sin(a)
                y=cornea(x,z)
                if ax>(.0065 if natural else .006): # outer whites must disappear under anatomical skin
                    front=surface(x,z)
                    if front>.077:y=min(y,front-.0013)
                pts.append((x,y,z))
        for i in range(n):
            faces.append((0,1+(i+1)%n,1+i));roles.append(2)
        for k in range(3):
            for i in range(n):
                a=1+k*n+i;b=1+k*n+(i+1)%n
                faces.append((a,b,b+n,a+n));roles.append(1 if k==0 else 0)
        globe=mesh('ContinuousEye_'+key,pts,faces,white)
        globe.data.materials.append(iris);globe.data.materials.append(pupil)
        uv=globe.data.uv_layers.new(name='UVMap')
        for f,role in zip(globe.data.polygons,roles):
            f.material_index=role
            for li in f.loop_indices:
                x,y,z=pts[globe.data.loops[li].vertex_index]
                denom=.0127 if natural else .0114
                uv.data[li].uv=(max(0,min(1,.5+(x-cx)/denom)),max(0,min(1,.5+(z-cz)/denom)))
        objects.append(globe)
        # Skin-coloured lid rim follows the anatomical upper aperture and
        # the same convex surface; the membrane spans the actual socket on
        # blink, using fixed near-side facial anchors rather than rear hits.
        lid_points=[];lid_widths=[]
        for i in range(13):
            u=(i-6)/6;x=cx+.017*u;arc=math.sqrt(max(0,1-u*u));z=cz+.0058*arc+side*u*.0010
            yy=max(cornea(x,z)+.0008,surface(x,z)+.0005)
            lid_points.append((x,yy,z));lid_widths.append(.00045+.0012*arc)
        rim=ridge('LivingLid_'+key,lid_points,lid_widths,lid,.00055,3)
        group=rim.vertex_groups.new(name='LivingLid');group.add(list(range(len(rim.data.vertices))),1,'REPLACE');objects.append(rim)
        capv=[];capf=[];closedv=[]
        for j in range(13):
            u=(j-6)/6;x=cx+.0184*u;arc=math.sqrt(max(.004,1-u*u));top=cz+.0095*arc+side*u*.0010;bottom=cz-.0082*arc+side*u*.0010
            upper_y=surface(x,top)
            lower_y=surface(x,bottom)
            # Skin edges bury beneath the real forehead/cheek; only the
            # middle of the closing membrane bows in front of the globe.
            # Socket interior hits cannot serve as exterior seam anchors.
            if upper_y<.077:upper_y=cornea(x,top)
            if lower_y<.077:lower_y=cornea(x,bottom)
            for row in range(3):
                f=row/2;z=top-(top-bottom)*(.045+.17*f);tz=top-(top-bottom)*f
                y=max(upper_y+(lower_y-upper_y)*(.045+.17*f),cornea(x,z)+.0006)
                ty=upper_y+(lower_y-upper_y)*f
                if row==1 and j not in (0,12):ty=max(ty,cornea(x,tz)+.0007)
                else:ty-=.00065
                capv.append((x,y,z));closedv.append((x,ty,tz))
        for j in range(12):
            for row in range(2):
                k=j*3+row;capf.append((k,k+3,k+4,k+1))
        cap=mesh('LivingLidSurface_'+key,capv,capf,skinmat)
        group=cap.vertex_groups.new(name='LivingLidSurface');group.add(list(range(len(capv))),1,'REPLACE')
        lid_targets.update({tuple(round(a,7) for a in v):c for v,c in zip(capv,closedv)})
        # Put the moving lid's thin contact line on the closed skin surface
        # itself. Interpolate the actual membrane columns, not a ray to the
        # rear cavity or a free-floating painted eyeliner plane.
        for rv in rim.data.vertices:
            x,y,z=rv.co;u=max(-1,min(1,(x-cx)/.017));arc=math.sqrt(max(0,1-u*u))
            target_z=cz-.0045*arc+side*u*.0010+(z-(cz+.0058*arc+side*u*.0010))*.70
            cp=(x-cx)/.0184*6+6;col=min(11,max(0,int(cp)));f=cp-col
            rows=[Vector(closedv[col*3+row]).lerp(Vector(closedv[(col+1)*3+row]),f) for row in range(3)]
            r=0 if target_z>=rows[1].z else 1
            t=max(0,min(1,(rows[r].z-target_z)/max(1e-6,rows[r].z-rows[r+1].z)))
            cap_y=rows[r].lerp(rows[r+1],t).y
            target_y=max(cap_y+.00045,cornea(x,target_z)+.0010,surface(x,target_z)+.00035)
            rim_targets[tuple(round(a,7) for a in rv.co)]=(x,target_y,target_z)
        objects.append(cap)

        # Raised tapered brow with individualized heavy/arched silhouette.
        brow=[];width=[]
        for i in range(10):
            t=i/9;x=side*(.018+.056*t);z=.180+[.006,.002,.009,.004][index]*math.sin(math.pi*t)-.003*t
            brow.append((x,surface(x,z)+(.0013 if natural else .0018),z));width.append((.0035 if natural else .004+.004*(index==1))*(.2+.8*math.sin(math.pi*t)))
        browmat=material('PortraitBrow_adventurer_natural',(.14,.09,.062),.82) if natural else hairmat
        objects.append(ridge('Eyebrow_'+key,brow,width,browmat,.0013 if natural else .002))
    objects.extend(sculpt_hair(bvh,key,index,hairmat,strand,natural))
    if index in (1,3):
        # Project a sculpted beard to the real jaw. Centre chin is lower,
        # cheek edges taper into the temple; full polygons avoid detached wisps.
        verts=[];faces=[]
        for k in range(7):
            t=k/6
            for j in range(19):
                u=(j-9)/9;x=u*(.050+.024*t);bottom=.040+.045*abs(u)**1.5;top=.069+.04*abs(u)**2;z=bottom+(top-bottom)*t
                y=surface(x,z,.075)+.003+.004*math.sin(math.pi*t)*(1-u*u)
                verts.append((x,y,z))
        for k in range(6):
            for j in range(18):
                a=k*19+j;faces.append((a,a+19,a+20,a+1))
        objects.append(mesh('Beard_'+key,verts,faces,hairmat))
        for side in (-1,1):
            points=[]
            for i in range(10):
                t=i/9;x=side*(.002+.041*t);z=.092+.008*math.sin(math.pi*t)-.012*t;points.append((x,surface(x,z)+.003,z))
            objects.append(ridge('Moustache_'+key,points,[.002+.010*math.sin(math.pi*i/9) for i in range(10)],hairmat,.003))
    # Join actual geometry into one renderer (material submeshes retained)
    # rather than making 20 individually animated draw calls per citizen.
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.context.view_layer.objects.active=o
    bpy.ops.object.join();o.name='ImperialPortrait_'+key;objects=[o]
    # One blendshape on the actual joined mesh. Eye whites/irises/pupils
    # compress down toward the lower lid and tuck behind the anatomical face.
    # Only the new upper lid rim moves; head, hair and mouth never deform.
    eye_vertices={vi for poly in o.data.polygons if any(role in o.data.materials[poly.material_index].name for role in ('PortraitSclera','PortraitIris','PortraitPupil')) for vi in poly.vertices}
    lid_group=o.vertex_groups.get('LivingLid')
    lid_vertices={v.index for v in o.data.vertices if any(g.group==lid_group.index and g.weight>.5 for g in v.groups)}
    cap_group=o.vertex_groups.get('LivingLidSurface');cap_vertices={v.index for v in o.data.vertices if any(g.group==cap_group.index and g.weight>.5 for g in v.groups)}
    assert len(eye_vertices)==(162 if natural else 98) and len(lid_vertices)==78 and len(cap_vertices)==78,(key,len(eye_vertices),len(lid_vertices),len(cap_vertices))
    basis=o.shape_key_add(name='Basis',from_mix=False);blink=o.shape_key_add(name='Blink',from_mix=False)
    for i in eye_vertices|lid_vertices|cap_vertices:
        x,y,z=basis.data[i].co
        cx=.040 if x>0 else -.040;u=max(-1,min(1,(x-cx)/.017))
        seam=.1595-.0015*math.sqrt(max(0,1-u*u))+(1 if x>0 else -1)*u*.0010
        if i in cap_vertices:
            k=min(lid_targets,key=lambda p:sum((a-b)**2 for a,b in zip(p,(x,y,z))));assert (Vector(k)-basis.data[i].co).length<1e-6;blink.data[i].co=lid_targets[k];continue
        if i in eye_vertices:
            tz=seam+(z-.1595)*.045;ty=max(y-.023,min(y-.003,surface(x,tz)-.005))
        else:
            k=min(rim_targets,key=lambda p:sum((a-b)**2 for a,b in zip(p,(x,y,z))));assert (Vector(k)-basis.data[i].co).length<1e-6;blink.data[i].co=rim_targets[k];continue
        blink.data[i].co=(x,ty,tz)
    blink.slider_min=0;blink.slider_max=1;blink.value=0
    assert len(o.data.shape_keys.key_blocks)==2
    if natural:
        # The existing browser CC0 atlas uses the original MakeHuman facial
        # UVs. Keep all those coordinates exactly, including face and lips.
        # Only the later added moving eyelid membranes/rims need projected
        # UVs, because they were authored after the original atlas.
        active=o.data.uv_layers.active;assert active is not None
        faces=[];tex=[]
        for poly in o.data.polygons:
            if 'PortraitSkin' not in o.data.materials[poly.material_index].name or any(i in cap_vertices for i in poly.vertices):continue
            for j in range(1,len(poly.vertices)-1):
                ids=(0,j,j+1);faces.append(tuple(poly.vertices[k] for k in ids));tex.append([active.data[poly.loop_indices[k]].uv.copy() for k in ids])
        coords=[v.co.copy() for v in o.data.vertices]
        surface_uv=BVHTree.FromPolygons(coords,faces,all_triangles=True)
        def project(p):
            location,normal,index,distance=surface_uv.find_nearest(p);assert index is not None
            a,b,c=[coords[i] for i in faces[index]];u=b-a;v=c-a;w=location-a
            uu=u.dot(u);uv=u.dot(v);vv=v.dot(v);den=uu*vv-uv*uv
            t=(w.dot(u)*vv-w.dot(v)*uv)/den if abs(den)>1e-16 else 0
            q=(w.dot(v)*uu-w.dot(u)*uv)/den if abs(den)>1e-16 else 0
            t=max(0,min(1,t));q=max(0,min(1-t,q))
            return tex[index][0]*(1-t-q)+tex[index][1]*t+tex[index][2]*q
        projected={i:project(coords[i]) for i in cap_vertices|lid_vertices};saved={}
        for poly in o.data.polygons:
            for li in poly.loop_indices:
                vertex=o.data.loops[li].vertex_index
                if vertex not in projected:continue
                saved[li]=active.data[li].uv.copy();active.data[li].uv=projected[vertex]
        assert len(saved)>300
        print('PORTRAIT campaign: retained source UV, projected moving eyelids')
    output=OUT/f"realm_portrait_{key}{'_natural' if natural else ''}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(output),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=False,add_leaf_bones=False,path_mode='STRIP')
    count=sum(sum(len(p.vertices)-2 for p in ob.data.polygons) for ob in objects)
    assert count<(6501 if natural else 3900),(key,count)
    assert len(o.data.materials)<=9,(key,len(o.data.materials))
    assert all(v.co.length<.5 for v in o.data.vertices)
    assert all(p.area>1e-12 for p in o.data.polygons),key
    print('PORTRAIT',key+('_natural' if natural else ''),'triangles',count,'meshes',len(objects))
    return objects

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
preview=os.getenv('REALM_PORTRAIT_PREVIEW')
for i,style in enumerate(styles):
    parts=make(style,i)
    if preview:
        for ob in parts:ob.location.x+=(i-1.5)*.28
    else:
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
natural_parts=make(styles[0],0,True)
for ob in natural_parts:bpy.data.objects.remove(ob,do_unlink=True)
if preview:
    scene=bpy.context.scene
    bpy.ops.object.camera_add(location=(0,1.65,.21));camera=bpy.context.object;camera.rotation_euler=(Vector((0,.01,.16))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=1.20;scene.camera=camera
    for loc,power,size,col in [((-.4,.65,.7),12,1.0,(1,.82,.65)),((.45,.5,.28),7,.75,(.7,.83,1)),((0,-.5,.7),12,.55,(1,.91,.72))]:
        bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=col;l.rotation_euler=(Vector((0,0,.18))-l.location).to_track_quat('-Z','Y').to_euler()
    scene.world.color=(.045,.045,.045);scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=1500;scene.render.resolution_y=550;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=preview;bpy.ops.render.render(write_still=True)
