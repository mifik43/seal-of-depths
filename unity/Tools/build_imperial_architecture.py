"""Original mobile-scale Russian imperial fantasy architecture.
Blender: -b --python-exit-code 1 --python this_file.py
All models consist of material-batched geometry with independent gameplay colliders.
No third-party image, model or external asset is downloaded.
"""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector
from collections import defaultdict

OUT=Path(__file__).resolve().parents[1]/"Assets/Resources/Models"
OUT.mkdir(parents=True,exist_ok=True)
PI=math.pi
MAT_COLORS={"wall":(.30,.57,.53,1),"stone":(.43,.39,.34,1),"trim":(.83,.74,.58,1),
            "roof":(.10,.30,.29,1),"glass":(.045,.15,.23,1),"metal":(.66,.44,.17,1),
            "wood":(.26,.12,.07,1),"shadow":(.035,.045,.055,1),"accent":(.50,.20,.23,1)}
def material(key):
    m=bpy.data.materials.get("seal_"+key) or bpy.data.materials.new("seal_"+key)
    m.diffuse_color=MAT_COLORS[key];m.use_nodes=True
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=MAT_COLORS[key]
    bs.inputs["Metallic"].default_value=.55 if key=="metal" else .18 if key in ("roof","glass") else 0
    bs.inputs["Roughness"].default_value=.28 if key in ("metal","glass") else .68
    return m

class Model:
    def __init__(self):
        self.data=defaultdict(lambda:[[],[],[]])
    def poly(self,key,points,smooth=False):
        # Drop duplicated arch-tip corners; preserve sound triangles.
        clean=[]
        for point in points:
            q=tuple(point)
            if not clean or sum((a-b)**2 for a,b in zip(q,clean[-1]))>1e-12:clean.append(q)
        if len(clean)>2 and sum((a-b)**2 for a,b in zip(clean[0],clean[-1]))<1e-12:clean.pop()
        if len(clean)<3:return
        if sum((Vector(clean[i])-Vector(clean[0])).cross(Vector(clean[i+1])-Vector(clean[0])).length for i in range(1,len(clean)-1))<1e-9:return
        v,f,flags=self.data[key];i=len(v);v.extend(clean);f.append(tuple(range(i,i+len(clean))));flags.append(smooth)
    def quad(self,key,a,b,c,d,smooth=False):
        self.poly(key,[a,b,c,d],smooth)
    def box(self,key,x,y,z,w,d,h):
        # z is base; explicit faces and correct winding, no invisible solids
        p=[(x+i*w/2,y+j*d/2,z+k*h) for k in (0,1) for i in (-1,1) for j in (-1,1)]
        for f in [(0,1,3,2),(4,6,7,5),(0,2,6,4),(1,5,7,3),(0,4,5,1),(2,3,7,6)]:
            self.poly(key,[p[i] for i in f])
    def rectangular_profile(self,key,x,y,rows):
        # rows (half-width,half-depth,z); stacked true mouldings
        for (w,d,z),(W,D,Z) in zip(rows,rows[1:]):
            a=[(x-w,y-d,z),(x+w,y-d,z),(x+w,y+d,z),(x-w,y+d,z)]
            b=[(x-W,y-D,Z),(x+W,y-D,Z),(x+W,y+D,Z),(x-W,y+D,Z)]
            for j in range(4):self.quad(key,a[j],a[(j+1)%4],b[(j+1)%4],b[j])
    def lathe(self,key,x,y,rows,segments=32,rib=0):
        for (r,z),(R,Z) in zip(rows,rows[1:]):
            for j in range(segments):
                a=j*2*PI/segments;b=(j+1)*2*PI/segments
                f=lambda radius,h,q:(x+radius*(1+rib*math.cos(12*q))*math.cos(q),y+radius*(1+rib*math.cos(12*q))*math.sin(q),h)
                self.quad(key,f(r,z,a),f(r,z,b),f(R,Z,b),f(R,Z,a),True)
    def emit(self):
        result=[]
        for key,(verts,faces,flags) in sorted(self.data.items()):
            mesh=bpy.data.meshes.new("seal_"+key)
            # Weld exact shared corners for genuinely smooth curved roofs and
            # stone arches; non-smooth facade polygons keep their hard normals.
            unique=[];lookup={};remap=[]
            for point in verts:
                q=tuple(round(x,6) for x in point)
                if q not in lookup:lookup[q]=len(unique);unique.append(point)
                remap.append(lookup[q])
            mesh.from_pydata(unique,[],[tuple(remap[i] for i in face) for face in faces]);mesh.update()
            # World-scale planar UVs chosen by face normal for PBR stone,
            # copper seams, carved timber and cloth texture repeats.
            uv=mesh.uv_layers.new(name="UVMap")
            for poly,flag in zip(mesh.polygons,flags):
                poly.use_smooth=flag
                n=poly.normal;axis=max(range(3),key=lambda i:abs(n[i]))
                for loop in poly.loop_indices:
                    p=mesh.vertices[mesh.loops[loop].vertex_index].co
                    axes=[i for i in range(3) if i!=axis]
                    uv.data[loop].uv=(p[axes[0]]*.57,p[axes[1]]*.57)
            obj=bpy.data.objects.new("seal_"+key,mesh);bpy.context.collection.objects.link(obj)
            obj.data.materials.append(material(key));result.append(obj)
        return result

class Face:
    def __init__(self,m,ox,oy,nx,ny,earth_home=False):
        self.earth_home=earth_home;self.m=m;self.o=Vector((ox,oy,0));self.n=Vector((nx,ny,0));self.u=Vector((-ny,nx,0));self.up=Vector((0,0,1))
        # cross(u,up)=n
    def p(self,x,z,d=0):return self.o+self.u*x+self.up*z+self.n*d
    def rect(self,key,l,b,r,t,d=0):
        if r-l>1e-5 and t-b>1e-5:self.m.quad(key,self.p(l,b,d),self.p(r,b,d),self.p(r,t,d),self.p(l,t,d))
    def strip(self,key,a,b,c,d):
        self.m.quad(key,self.p(*a),self.p(*b),self.p(*c),self.p(*d))
    def protrude(self,key,l,b,r,t,back,front):
        self.rect(key,l,b,r,t,front)
        self.strip(key,(l,b,back),(l,b,front),(l,t,front),(l,t,back))
        self.strip(key,(r,b,front),(r,b,back),(r,t,back),(r,t,front))
        self.strip(key,(l,t,front),(r,t,front),(r,t,back),(l,t,back))
        self.strip(key,(l,b,back),(r,b,back),(r,b,front),(l,b,front))
    def arch(self,left,right,bottom,spring,outerTop,bayLeft,bayRight,bayBottom,bayTop,door=False):
        """Actual negative-space arch, complete deep stone reveal, bent rim,
        inner glass/wood, mullions and mouldings. No coloured face over solid wall."""
        m=self.m;cx=(left+right)/2;r=(right-left)/2;depth=.19 if door else .14
        # The wall spans the bay except the opening itself.
        self.rect("wall",bayLeft,bayBottom,left,bayTop)
        self.rect("wall",right,bayBottom,bayRight,bayTop)
        self.rect("wall",left,bayBottom,right,bottom)
        segments=20
        # Sample arch by angle, x increasing from left to right.
        arc=[(cx+r*math.cos(PI-i*PI/segments),spring+r*math.sin(PI-i*PI/segments)) for i in range(segments+1)]
        for (x,z),(X,Z) in zip(arc,arc[1:]):
            self.strip("wall",(x,z,0),(X,Z,0),(X,bayTop,0),(x,bayTop,0))
            # The geometric reveal connects outer hole with its deep recess.
            self.strip("stone",(X,Z,0),(x,z,0),(x,z,-depth),(X,Z,-depth))
            # Actual curved, stepped masonry moulding: three bands, with
            # bevelled inner and outer edges rather than flat decals.
        self.strip("stone",(left,bottom,0),(left,bottom,-depth),(left,spring,-depth),(left,spring,0))
        self.strip("stone",(right,bottom,0),(right,spring,0),(right,spring,-depth),(right,bottom,-depth))
        self.strip("stone",(left,bottom,0),(right,bottom,0),(right,bottom,-depth),(left,bottom,-depth))
        pane="wood" if door else "glass"
        self.rect(pane,left,bottom,right,spring,-depth+.006)
        for (x,z),(X,Z) in zip(arc,arc[1:]):
            self.strip(pane,(x,spring,-depth+.007),(X,spring,-depth+.007),(X,Z,-depth+.007),(x,z,-depth+.007))
        width=.13 if door else .105
        for (offset,d),(next_offset,next_d) in zip([(0,.018),(.025,.069),(width*.65,.095),(width,.042)],[(.025,.069),(width*.65,.095),(width,.042),(width,.005)]):
            for i in range(segments):
                a=PI-i*PI/segments;b=PI-(i+1)*PI/segments
                f=lambda q,o,dep:(cx+(r+o)*math.cos(q),spring+(r+o)*math.sin(q),dep)
                self.strip("trim",f(a,offset,d),f(b,offset,d),f(b,next_offset,next_d),f(a,next_offset,next_d))
        # moulded window jambs/keystone and sills, actually project out
        self.protrude("trim",left-width,bottom,left,spring,0,.088)
        self.protrude("trim",right,bottom,right+width,spring,0,.088)
        self.protrude("trim" if self.earth_home else "stone",left-width-.055,bottom-.092,right+width+.055,bottom+.025,-.03,.15)
        self.protrude("metal",cx-.048,spring+r-.022,cx+.048,spring+r+.11,.024,.115)
        # subdivide the recess to avoid a single flat blue block
        sash="wood" if self.earth_home else "trim"
        self.protrude(sash,cx-.018,bottom,cx+.018,spring+r*.89,-depth+.003,-depth+.058)
        self.protrude(sash,left,bottom+(spring-bottom)*.55,right,bottom+(spring-bottom)*.55+.035,-depth+.003,-depth+.057)
        if self.earth_home and not door:
            # Recessed, dark joinery surrounds the glass; the ivory hood stays
            # structural stone. This is actual bevelled arch geometry, not an
            # illustration of a window pasted over the wall.
            # Ten inner arch sections are enough below the small ivory hood.
            for i in range(0,segments,2):
                a=PI-i*PI/segments;b=PI-(i+2)*PI/segments
                def q(angle,rad,dep):return (cx+rad*math.cos(angle),spring+rad*math.sin(angle),dep)
                self.strip("wood",q(a,r-.035,-depth+.044),q(b,r-.035,-depth+.044),q(b,r,-depth+.028),q(a,r,-depth+.028))
                self.strip("wood",q(a,r-.035,-depth+.006),q(b,r-.035,-depth+.006),q(b,r-.035,-depth+.044),q(a,r-.035,-depth+.044))
            self.protrude("wood",left,bottom,left+.035,spring,-depth+.007,-depth+.044)
            self.protrude("wood",right-.035,bottom,right,spring,-depth+.007,-depth+.044)
            self.protrude("wood",left+.035,bottom,right-.035,bottom+.035,-depth+.007,-depth+.044)
        if door:
            for offset in (-r*.45,r*.45):
                self.protrude("shadow",cx+offset-.025,bottom+.17,cx+offset+.025,spring-.10,-depth+.004,-depth+.018)
                self.protrude("metal",cx+offset-.050,bottom+.69,cx+offset+.050,bottom+.78,-depth+.018,-depth+.08)
    def bay(self,left,right,bottom,top,door=False,wide=False):
        width=right-left;h=top-bottom;cx=(left+right)*.5
        ww=min(width*.56,1.42 if door else 1.20 if wide else .92)
        opening=min(h*.77,2.38 if door else 1.65)
        # Slightly elevated windows vs door threshold.
        wb=bottom+.18 if door else bottom+(h-opening)*.47
        spring=wb+opening-ww*.5
        self.arch(cx-ww*.5,cx+ww*.5,wb,spring,spring+ww*.5,left,right,bottom,top,door)
    def pilaster(self,x,b,t,scale=1):
        gap=.10*scale
        for low,high,wide,dep in [(b,b+.13,.20,.15),(b+.13,b+.24,.17,.13),(b+.24,t-.23,.11,.10),(t-.23,t-.12,.17,.14),(t-.12,t,.21,.17)]:
            self.protrude("trim",x-wide*scale,low,x+wide*scale,high,0,dep*scale)
        for k in (-1,0,1):
            self.protrude("trim" if self.earth_home else "stone",x+k*gap*.51-.009,b+.35,x+k*gap*.51+.009,t-.32,.097*scale,.107*scale)

def facade(m,cx,cy,w,d,base,h,stories,bays,style,earth_home=False):
    # All four elevations: window openings, complete side walls, and trim.
    for side in range(4):
        angle=side*PI/2;nx=math.sin(angle);ny=-math.cos(angle)
        depth=d if side%2==0 else w;width=w if side%2==0 else d
        f=Face(m,cx+nx*depth/2,cy+ny*depth/2,nx,ny,earth_home)
        count=bays if side%2==0 else max(2,bays-1)
        for floor in range(stories):
            y=base+h*floor/stories;top=base+h*(floor+1)/stories
            for b in range(count):
                left=-width/2+width*b/count;right=-width/2+width*(b+1)/count
                door=(floor==0 and side%2==0 and count%2==1 and b==count//2)
                f.bay(left,right,y,top,door,count>=5)
            if floor:
                f.protrude("trim",-width/2,y-.035,width/2,y+.09,0,.105)
        for b in range(count+1):
            f.pilaster(-width/2+width*b/count,base+.04,base+h-.06,.85 if count>=5 else .65)
        # small dentil blocks below the eaves; shared material mesh
        for j in range(int(width/.28)):
            x=-width/2+.14+j*.28
            f.protrude("trim",x-.06,base+h-.22,x+.06,base+h-.115,.02,.15)

def roof(m,x,y,w,d,z,rise,style,earth_home=False):
    w*=.5;d*=.5
    if earth_home:
        # A shallow flared metal eave under a steep, hipped upper roof.
        # Same footprint, identical roof peak and independent colliders.
        profile=[(1.08,0),(1.064,.018),(.978,.071),(.89,.19),(.72,.42),(.49,.67),(.25,.84),(.015,1)]
    elif style=="sky":
        profile=[(1.09,0),(1.04,.02),(.88,.16),(.70,.40),(.48,.72),(.24,.91),(.025,1)]
    elif style=="deep":
        profile=[(1.08,0),(1.035,.13),(.65,.61),(.28,.92),(.025,1)]
    else:
        profile=[(1.08,0),(1.075,.055),(.88,.45),(.66,.78),(.48,.92),(.24,.98),(.015,1)]
    sides=[lambda a,q:(x+a*w*q,y-d*q),lambda a,q:(x+w*q,y+a*d*q),lambda a,q:(x-a*w*q,y+d*q),lambda a,q:(x-w*q,y-a*d*q)]
    # True profile roof, segmented continuous hips. Raised copper/metal seams
    # run over the actual slope, not on a plane or rectangle.
    for s in sides:
        for i in range(len(profile)-1):
            q,h=profile[i];Q,H=profile[i+1]
            panels=12 if earth_home else 18
            for j in range(panels):
                a=-1+2*j/panels;b=-1+2*(j+1)/panels
                def p(A,q,h,off=0):
                    X,Y=s(A,q);flare=(.24*abs(A)**4*q**4 if style=="sky" else 0)
                    return (X,Y,z+h*rise+flare+off)
                # Copper sheets have distinct planar folds and clean hips.
                m.quad("roof",p(a,q,h),p(b,q,h),p(b,Q,H),p(a,Q,H),not earth_home)
                if j%2==0:
                    seamA=a+.007;seamB=a+.018
                    if earth_home:
                        # Standing copper folds have sides and a gently raised
                        # crown to catch the light; no printed slate tiles.
                        fold=[(seamA-.004,.003),(seamA,.024),(seamB,.024),(seamB+.004,.003)]
                        for (left,low),(right,high) in zip(fold,fold[1:]):
                            m.quad("roof",p(left,q,h,low),p(right,q,h,high),p(right,Q,H,high),p(left,Q,H,low))
                    else:
                        m.quad("metal" if style=="sky" else "roof",p(seamA,q,h,.018),p(seamB,q,h,.019),p(seamB,Q,H,.019),p(seamA,Q,H,.018),True)
    m.rectangular_profile("trim",x,y,[(w*1.04,d*1.04,z-.17),(w*1.085,d*1.085,z-.10),(w*1.09,d*1.09,z-.035),(w*1.08,d*1.08,z)])
    m.lathe("metal",x,y,[(.095,z+rise-.03),(.13,z+rise+.08),(.07,z+rise+.20),(.025,z+rise+.43)],16)

def building(m,x,y,w,d,base,h,stories,bays,rise,style,earth_home=False):
    m.rectangular_profile("stone",x,y,[(w*.53,d*.53,0),(w*.53,d*.53,base*.45),(w*.51,d*.51,base*.75),(w*.50,d*.50,base)])
    facade(m,x,y,w,d,base,h,stories,bays,style,earth_home)
    roof(m,x,y,w,d,base+h,rise,style,earth_home)
    # Entrance stonework, proportional steps; represented separately from
    # the main gameplay collider by the caller.
    for sign in (-1,1):
        m.box("stone",x,y+sign*(d*.5+.14),.0,min(w*.48,2.5),.55,.14)
        m.box("stone",x,y+sign*(d*.5+.05),.14,min(w*.43,2.25),.38,.14)

def dome(m,x,y,z,r,h):
    m.lathe("trim",x,y,[(r*.72,z),(r*.86,z+.10),(r*.76,z+.23)],32)
    rows=[(r*.71,z+.20),(r*.91,z+h*.22),(r,z+h*.39),(r*.87,z+h*.57),(r*.55,z+h*.75),(r*.26,z+h*.89),(r*.07,z+h*.99),(.015,z+h*1.04)]
    m.lathe("roof",x,y,rows,48,.027)
    for i in range(12):
        a=i*2*PI/12
        for (r,z),(R,Z) in zip(rows,rows[1:]):
            f=lambda rad,h,q:(x+(rad+.018)*math.cos(q),y+(rad+.018)*math.sin(q),h)
            m.quad("metal",f(r,z,a-.017),f(r,z,a+.017),f(R,Z,a+.017),f(R,Z,a-.017),True)

def marine(m,tall):
    d=2.14;h=3.82 if tall else 2.88;base=.30
    for side in range(8):
        a=side*PI/4;nx=math.sin(a);ny=-math.cos(a);f=Face(m,nx*d,ny*d,nx,ny)
        width=2*d*math.tan(PI/8)
        f.bay(-width/2,width/2,base,h,side in (0,4))
        f.pilaster(-width/2,base,h,.80)
    m.lathe("stone",0,0,[(2.44,0),(2.44,.15),(2.36,.27),(2.31,.34)],48)
    dome(m,0,0,h,2.23,1.93)
    m.lathe("metal",0,0,[(.10,h+2.01),(.20,h+2.17),(.10,h+2.32),(.02,h+2.42)],18)

def relief(f,x,z,r):
    # Bevelled floral rosette with faceted petals in raised carved stone.
    for i in range(10):
        a=i*2*PI/10
        b=a+PI/10
        def q(rad,t,depth):return f.p(x+rad*math.cos(t),z+rad*math.sin(t),depth)
        f.m.poly("trim",[q(r*.14,a,.14),q(r*.77,a-.16,.045),q(r,a,.10),q(r*.77,a+.16,.045)])
        f.m.poly("metal",[q(r*.17,a,.15),q(r*.17,b,.15),f.p(x,z,.19)])
def balcony(m,x,y,z,width):
    # Openwork classical railing and projecting bevelled stone slab.
    m.rectangular_profile("stone",x,y,[(width*.48,.30,z),(width*.52,.38,z+.09),(width*.54,.42,z+.14)])
    for i in range(11):
        q=x-width*.47+i*width*.94/10
        m.lathe("trim",q,y-.31,[(.065,z+.14),(.065,z+.20),(.035,z+.27),(.06,z+.37),(.033,z+.49),(.055,z+.56)],12)
    m.box("trim",x,y-.31,z+.55,width,.105,.09)
    for side in (-1,1):
        m.box("trim",x+side*width*.49,y-.11,z+.55,.105,.40,.09)
        m.lathe("trim",x+side*width*.49,y+.04,[(.06,z+.14),(.06,z+.21),(.03,z+.35),(.06,z+.53)],12)
def pediment(m):
    # Three-dimensional entrance pediment, layered triangulated carving,
    # openwork imperial emblem instead of off-the-shelf heraldry.
    f=Face(m,0,-3.04,0,-1)
    left,right,base,peak=-3.0,3.0,6.42,7.53
    f.m.poly("wall",[f.p(left,base,.03),f.p(right,base,.03),f.p(0,peak,.03)])
    for side in (-1,1):
        a=f.p(0,peak,.11);b=f.p(side*3.12,base,.11);c=f.p(side*3.12,base-.12,.17);d=f.p(0,peak-.16,.17)
        if side<0:f.m.quad("trim",b,a,d,c)
        else:f.m.quad("trim",a,b,c,d)
    f.protrude("trim",-3.14,base-.13,3.14,base+.04,0,.19)
    relief(f,0,6.84,.32)

def palace(m):
    building(m,0,0,12,5,.70,6.20,2,5,1.46,"earth")
    for side in (-1,1):building(m,side*8.15,.20,4.3,4.80,.70,4.28,1,3,1.29,"earth")
    dome(m,0,0,8.15,1.46,2.08)
    m.lathe("metal",0,0,[(.09,10.30),(.21,10.42),(.10,10.56),(.02,10.78)],18)
    # Projecting stone portico and six fluted classical columns at the entry.
    for side in (-1,1):
        for i in range(3):
            x=side*(1.94+i*1.65)
            m.lathe("trim",x,-2.81,[(.26,.70),(.26,.84),(.20,.99),(.16,2.0),(.14,5.63),(.22,5.92),(.27,6.12)],24,.045)
            m.lathe("metal",x,-2.81,[(.27,.83),(.25,.91),(.23,.94)],24)
    m.rectangular_profile("trim",0,-2.6,[(6.16,.22,6.06),(6.16,.22,6.20),(6.28,.30,6.31),(6.26,.29,6.46)])
    balcony(m,0,-2.84,3.58,4.35)
    pediment(m)
    f=Face(m,0,-2.51,0,-1)
    relief(f,-4.86,5.92,.17);relief(f,4.86,5.92,.17)
    for i in range(7):
        m.box("stone",0,-2.7-i*.085,.10*i,3.8-i*.11,.48,.12)

def clear():
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)

def emit_export(name,fn):
    clear();m=Model();fn(m);objects=m.emit()
    tris=sum(sum(len(p.vertices)-2 for p in obj.data.polygons) for obj in objects)
    if tris<150 or tris>42000:raise RuntimeError(f"{name} triangle budget: {tris}")
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH"},
         axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
    print("ARCHITECTURE",name,"triangles",tris,"material batches",len(objects),flush=True)
    # Geometrically reduced distant instance with identical material groups
    # and original coordinate frame. Full detail is retained nearby.
    for obj in objects:
        bpy.context.view_layer.objects.active=obj
        if sum(len(p.vertices)-2 for p in obj.data.polygons)>80:
            mod=obj.modifiers.new("Mobile distant geometry","DECIMATE")
            mod.ratio=.42
            bpy.ops.object.modifier_apply(modifier=mod.name)
    lodtris=sum(sum(len(p.vertices)-2 for p in obj.data.polygons) for obj in objects)
    if not 0<lodtris<tris:raise RuntimeError(f"Invalid LOD ratio {name}")
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+"_lod.fbx")),use_selection=True,object_types={"MESH"},
         axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
    print("ARCHITECTURE LOD",name,lodtris,"triangles",flush=True)

for name,style,tall in [("arch_house_short","earth",False),("arch_house_tall","earth",True),
                        ("arch_sky_short","sky",False),("arch_sky_tall","sky",True),
                        ("arch_deep_short","deep",False),("arch_deep_tall","deep",True)]:
    w,d,base=(5.05,5.47,.60) if style=="earth" else (4.65,4.30,.40) if style=="sky" else (4.50,4.25,.44)
    h=(5.2 if tall else 3.55) if style=="earth" else (4.7 if tall else 3.2) if style=="sky" else (4.6 if tall else 3.2)
    emit_export(name,lambda m,w=w,d=d,base=base,h=h,tall=tall,style=style:building(m,0,0,w,d,base,h,2 if tall else 1,3,1.65 if style=="earth" else 1.43 if style=="sky" else 1.18,style,earth_home=style=="earth"))
emit_export("arch_marine_short",lambda m:marine(m,False))
emit_export("arch_marine_tall",lambda m:marine(m,True))
emit_export("arch_palace",palace)

# Distinct landmark kit. All instances use the same material groups and
# generated near/far LODs as the houses, with independent gameplay colliders.
def arc_band(m,f,cx,spring,rx,ry,band,depth):
    """Truly open segmental passage; no wall/pane spans its clear opening."""
    for i in range(32):
        a=PI-i*PI/32;b=PI-(i+1)*PI/32
        def q(t,r,d):return f.p(cx+(rx+r)*math.cos(t),spring+(ry+r*.48)*math.sin(t),d)
        # Face and rear, inner reveal, weatherproof outer voussoirs
        m.quad("wall",q(a,0,depth),q(b,0,depth),q(b,band,depth),q(a,band,depth))
        m.quad("wall",q(a,band,-depth),q(b,band,-depth),q(b,0,-depth),q(a,0,-depth))
        m.quad("stone",q(b,0,depth),q(a,0,depth),q(a,0,-depth),q(b,0,-depth))
        m.quad("stone",q(a,band,depth),q(b,band,depth),q(b,band,-depth),q(a,band,-depth))
        for d in (-depth-.025,depth+.025):
            m.quad("trim",q(a,band*.13,d),q(b,band*.13,d),q(b,band*.34,d),q(a,band*.34,d))
        if i%4==0:
            # Inset brass/stone seam accent, slightly raised from the rim.
            aa=a-.012;bb=a-.033
            m.quad("metal",q(aa,band*.39,depth+.036),q(bb,band*.39,depth+.036),q(bb,band*.91,depth+.036),q(aa,band*.91,depth+.036))

def rotunda(m):
    # Open civic rotunda, six fluted columns, carved arches and a crown dome.
    m.lathe("stone",0,0,[(3.05,0),(3.05,.08),(2.98,.12),(2.98,.16),(2.83,.21),(2.73,.26),(.012,.26)],48)
    pos=[]
    for i in range(6):
        a=i*PI/3;x=2.38*math.cos(a);y=2.38*math.sin(a);pos.append((x,y))
        m.lathe("trim",x,y,[(.29,.26),(.29,.40),(.225,.52),(.18,.61),(.16,2.52),(.18,2.94),(.26,3.10),(.32,3.25)],24,.055)
        m.lathe("metal",x,y,[(.30,.40),(.29,.45),(.25,.49)],24)
        m.lathe("metal",x,y,[(.25,3.03),(.29,3.07),(.30,3.12)],24)
    for i in range(6):
        A=Vector((*pos[i],0));B=Vector((*pos[(i+1)%6],0));C=(A+B)*.5
        n=Vector((C.x,C.y,0)).normalized();f=Face(m,C.x,C.y,n.x,n.y)
        arc_band(m,f,0,2.21,1.08,.88,.18,.18)
    m.lathe("stone",0,0,[(2.53,3.24),(2.74,3.28),(2.88,3.32),(2.92,3.42),(2.86,3.50),(2.69,3.54)],48)
    # Continuous annular roof deck joins cornice to cupola: no floating ring.
    m.lathe("trim",0,0,[(2.69,3.54),(2.08,3.54),(2.01,3.56),(1.98,3.59)],48)
    dome(m,0,0,3.51,2.78,2.86)
    m.lathe("metal",0,0,[(.095,6.45),(.17,6.58),(.095,6.72),(.025,6.91)],24)

def tall_tower(m,deep=False):
    radius=2.02 if deep else 1.53
    base=.55;h=6.05 if deep else 5.55;stories=2
    m.lathe("stone",0,0,[(radius*1.18,0),(radius*1.18,.22),(radius*1.10,.42),(radius*1.03,base)],48)
    for i in range(8):
        a=i*PI/4;nx=math.sin(a);ny=-math.cos(a);f=Face(m,nx*radius,ny*radius,nx,ny)
        w=2*radius*math.tan(PI/8)
        for floor in range(stories):
            y=base+h*floor/stories;t=base+h*(floor+1)/stories
            f.bay(-w/2,w/2,y,t,not deep and floor==0 and i in (0,4))
            f.protrude("trim",-w/2,t-.11,w/2,t,0,.14)
        f.pilaster(-w/2,base+.05,base+h-.05,1)
        if deep:
            # Slit crenellations and substantial machicolation overhang.
            for off in (-.26,.26):
                f.protrude("stone",off-.18,base+h+.21,off+.18,base+h+.76,-.10,.24)
                m.quad("stone",f.p(off+.18,base+h+.21,-.10),f.p(off-.18,base+h+.21,-.10),f.p(off-.18,base+h+.76,-.10),f.p(off+.18,base+h+.76,-.10))
            f.protrude("metal",-w/2,base+h-.28,w/2,base+h-.16,0,.19)
    z=base+h
    m.lathe("stone",0,0,[(radius*.98,z-.35),(radius*1.10,z-.26),(radius*1.18,z-.06),(radius*1.20,z+.11),(radius*1.15,z+.20)],48)
    m.lathe("trim",0,0,[(radius*1.16,z+.13),(radius*1.19,z+.20),(radius*1.16,z+.28)],48)
    if deep:
        m.lathe("roof",0,0,[(radius*1.13,z+.22),(radius*1.02,z+.29),(.014,z+.39)],48)
        m.lathe("metal",0,0,[(.21,z+.39),(.12,z+.47),(.03,z+.81)],24)
    else:
        m.lathe("trim",0,0,[(radius*1.16,z+.28),(radius*.83,z+.28),(radius*.80,z+.31)],48)
        dome(m,0,0,z+.20,radius*1.18,2.86)
        m.lathe("metal",0,0,[(.13,z+3.06),(.19,z+3.22),(.08,z+3.44),(.02,z+3.66)],24)

def portal(m):
    f=Face(m,0,0,0,-1)
    spring=2.72;radius=3.36
    arc_band(m,f,0,spring,radius,1.22,.47,.29)
    for side in (-1,1):
        x=side*3.86
        m.rectangular_profile("stone",x,0,[(.48,.46,0),(.48,.46,.17),(.40,.40,.25),(.32,.33,.41),(.31,.33,2.55),(.41,.44,2.71),(.46,.46,2.81)])
        for sign in (-1,1):
            face=Face(m,x,sign*.34,0,sign);face.pilaster(0,.35,2.64,.8)
        m.lathe("metal",x,0,[(.25,2.73),(.32,2.82),(.18,2.90),(.08,3.10)],24)
    relief(f,0,4.14,.20)

def waystone(m):
    m.lathe("stone",0,0,[(.76,0),(.76,.11),(.71,.14),(.67,.19),(.60,.24),(.48,.34),(.38,.47)],48,.018)
    m.lathe("wall",0,0,[(.38,.46),(.34,.55),(.30,.66),(.27,1.28),(.31,1.42),(.42,1.47)],32,.04)
    m.lathe("trim",0,0,[(.46,.33),(.47,.38),(.39,.45),(.35,.52)],32)
    m.lathe("trim",0,0,[(.32,1.36),(.44,1.46),(.62,1.52),(.62,1.61),(.55,1.64),(.012,1.64)],48)
    for i in range(8):
        a=PI*i/4;f=Face(m,.285*math.sin(a),-.285*math.cos(a),math.sin(a),-math.cos(a))
        relief(f,0,.93,.12)
        f.protrude("metal",-.025,.60,.025,1.29,0,.028)
    m.lathe("metal",0,0,[(.55,1.48),(.60,1.50),(.61,1.53)],48)

def chest_body(m):
    # Actual hollow wooden body with independently mounted top lid.
    m.box("wood",0,0,0,1.08,.72,.10)
    m.box("shadow",0,0,.099,.89,.53,.025)
    for sign in (-1,1):
        m.box("wood",sign*.50,0,.10,.10,.72,.62)
        m.box("wood",0,sign*.31,.10,1.0,.10,.62)
    for z in (.03,.16,.63):
        m.rectangular_profile("metal",0,0,[(.545,.365,z),(.575,.395,z+.025),(.560,.38,z+.055)])
    for side in (-1,1):
        f=Face(m,0,side*.365,0,side)
        for i in (-1,1):
            f.protrude("metal",i*.44-.035,.13,i*.44+.035,.66,0,.045)
            relief(f,i*.26,.40,.085)
        f.protrude("trim",-.39,.24,.39,.27,0,.028)
        f.protrude("trim",-.39,.52,.39,.55,0,.028)
        f.protrude("metal",-.085,.49,.085,.68,0,.075)
        f.protrude("shadow",-.025,.54,.025,.59,.074,.079)
    for side in (-1,1):
        f=Face(m,side*.545,0,side,0)
        f.protrude("metal",-.17,.40,-.12,.54,0,.07)
        f.protrude("metal",.12,.40,.17,.54,0,.07)
        f.protrude("metal",-.14,.39,.14,.43,.045,.086)
        relief(f,0,.24,.10)

def chest_lid(m):
    # Convex lid with actual barrel arch and solid curved inner surface.
    width=1.13;radius=.365;height=.255
    for i in range(24):
        a=i*PI/24;b=(i+1)*PI/24
        def p(x,t,off=0):return (x,(radius+off)*math.cos(t),(height+off)*math.sin(t))
        m.quad("wood",p(-width*.5,b),p(width*.5,b),p(width*.5,a),p(-width*.5,a),True)
        m.quad("shadow",p(-width*.47,a,-.035),p(width*.47,a,-.035),p(width*.47,b,-.035),p(-width*.47,b,-.035),True)
        for x in (-width*.40,0,width*.40):
            m.quad("metal",p(x-.034,b,.018),p(x+.034,b,.018),p(x+.034,a,.018),p(x-.034,a,.018),True)
        for side in (-1,1):
            x=side*width*.5
            m.poly("trim",[p(x,a),p(x,b),(x,0,0)] if side==1 else [(x,0,0),p(x,b),p(x,a)])
    m.box("trim",0,0,0,width,.75,.045)
    for sign in (-1,1):
        f=Face(m,0,sign*.36,0,sign)
        relief(f,0,.075,.075)
        f.protrude("metal",-.09,.02,.09,.13,0,.025)

emit_export("arch_rotunda",rotunda)
emit_export("arch_belfry",lambda m:tall_tower(m,False))
emit_export("arch_fortress",lambda m:tall_tower(m,True))
emit_export("arch_citadel",lambda m:building(m,0,0,14.5,4.4,.30,6.0,2,5,1.15,"deep"))
emit_export("arch_portal",portal)
emit_export("arch_waystone",waystone)
emit_export("arch_chest_body",chest_body)
emit_export("arch_chest_lid",chest_lid)
