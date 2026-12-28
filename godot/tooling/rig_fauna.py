"""Rig two licensed CC0 single-shell animal meshes for the Godot runtime.
Usage: python rig_fauna.py wolf|ram|dragon source.glb output.glb
The input is the original static textured glTF, not an external rig/animation.
The output retains original UVs, PBR maps, normals and indexes. Everything
else is local, deterministic, and the renderer can use one skinned draw.
"""
import json, math, struct, sys, pathlib, io
from PIL import Image
kind,src,dst=sys.argv[1:]
assert kind in ("wolf","ram","dragon")
blob=pathlib.Path(src).read_bytes()
magic,version,total=struct.unpack_from("<4sII",blob)
assert magic==b"glTF" and version==2 and total==len(blob)
length,tag=struct.unpack_from("<I4s",blob,12)
assert tag==b"JSON"
doc=json.loads(blob[20:20+length]); offset=20+length
binary_len,tag=struct.unpack_from("<I4s",blob,offset)
assert tag==b"BIN\0"
buf=bytearray(blob[offset+8:offset+8+binary_len])
prim=doc["meshes"][0]["primitives"][0]
assert len(doc["meshes"])==len(doc["nodes"])==1
def read_vec(index):
 a=doc["accessors"][index]; b=doc["bufferViews"][a["bufferView"]]
 assert a["type"]=="VEC3" and a["componentType"]==5126 and b.get("byteStride",12)==12
 off=b.get("byteOffset",0)+a.get("byteOffset",0)
 return a,off,[struct.unpack_from("<fff",buf,off+12*i) for i in range(a["count"])]
def append_accessor(values,fmt,type_,component,target=None,**extra):
 while len(buf)%4:buf.append(0)
 pos=len(buf)
 for v in values:buf.extend(struct.pack("<"+fmt,*v))
 view={"buffer":0,"byteOffset":pos,"byteLength":len(buf)-pos}
 if target:view["target"]=target
 doc["bufferViews"].append(view)
 idx=len(doc["accessors"])
 doc["accessors"].append(dict(bufferView=len(doc["bufferViews"])-1,componentType=component,count=len(values),type=type_,**extra))
 return idx
pa,po,verts=read_vec(prim["attributes"]["POSITION"])
na,no,normals=read_vec(prim["attributes"]["NORMAL"])
floor=min(y for x,y,z in verts)
scale=1.05 if kind=="wolf" else .78 if kind=="ram" else 1.9
# Reference geometry faces +Z. Normalize around ground center facing -Z.
points=[(-x,y-floor,-z) for x,y,z in verts]
for i,(x,y,z) in enumerate(points):struct.pack_into("<fff",buf,po+12*i,x*scale,y*scale,z*scale)
for i,(x,y,z) in enumerate(normals):struct.pack_into("<fff",buf,no+12*i,-x,y,-z)
for attr in ["min","max"]:
 fn=min if attr=="min" else max
 pa[attr]=[fn(v[i]*scale for v in points) for i in range(3)]
# Absolute positions in the normalized source axes, before unit scaling.
bones=[]
def bone(name,parent,p):
 bones.append((name,parent,p));return len(bones)-1
wolf=kind=="wolf"
if kind=="dragon":
 body=bone("body",-1,(0,.43,.01))
 neck=bone("neck",body,(0,.69,-.27))
 head=bone("head",neck,(0,.85,-.54))
 tail=bone("tail",body,(0,.27,.15))
 tip=bone("tail_tip",tail,(0,.10,.46))
 end=bone("tail_end",tip,(-.13,.08,.70))
 wings={}
 for side in (-1,1):
  w=bone("wing_left" if side<0 else "wing_right",body,(side*.20,.79,-.08))
  w2=bone("wing_left_tip" if side<0 else "wing_right_tip",w,(side*.57,1.22,-.21))
  arm=bone("arm_left" if side<0 else "arm_right",body,(side*.15,.62,-.25))
  legs=bone("leg_left" if side<0 else "leg_right",body,(side*.15,.30,-.04))
  wings[side]=(w,w2,arm,legs)
else:
 body=bone("body",-1,(0,.77,0) if wolf else (0,1.01,.12))
 neck=bone("neck",body,(0,.91,-.36) if wolf else (0,1.20,-.35))
 head=bone("head",neck,(0,1.02,-.58) if wolf else (0,1.51,-.47))
 tail=bone("tail",body,(0,.83,.57) if wolf else (0,1.13,.77))
 tip=bone("tail_tip",tail,(0,.54,.73) if wolf else (0,.96,.85))
 legs={}
 for fore in (True,False):
  for side in (-1,1):
   prefix=("front" if fore else "rear")+("_left" if side<0 else "_right")
   if wolf:
    upper=(side*.15,.78,-.29) if fore else (side*.15,.82,.39)
    lower=(side*.155,.36,-.30) if fore else (side*.155,.36,.48)
    foot=(side*.165,.10,-.35) if fore else (side*.16,.10,.41)
   else:
    upper=(side*.16,1.03,-.11) if fore else (side*.16,1.10,.61)
    lower=(side*.155,.48,-.065) if fore else (side*.155,.47,.77)
    foot=(side*.15,.14,-.07) if fore else (side*.15,.14,.72)
   a=bone(prefix+"_upper",body,upper)
   b=bone(prefix+"_lower",a,lower)
   c=bone(prefix+"_foot",b,foot)
   legs[fore,side]=(a,b,c)
def smooth(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def weights(v):
 x,y,z=v
 w={body:1.0}
 def blend(target,t):
  nonlocal w
  if t<=0:return
  w={k:v*(1-t) for k,v in w.items()}
  for k,v in target.items():w[k]=w.get(k,0)+v*t
 if kind=="dragon":
  side=-1 if x<0 else 1
  wing,wing_tip,arm,leg=wings[side]
  blend({neck:1},smooth(.14,.46,-z)*smooth(.50,.75,y))
  blend({head:1},smooth(.42,.63,-z)*smooth(.53,.69,y))
  tail_strength=smooth(.14,.36,z)
  tail_middle=smooth(.31,.52,z); tail_last=smooth(.60,.78,z)
  blend({tail:(1-tail_middle)*(1-tail_last),tip:tail_middle*(1-tail_last),end:tail_last},tail_strength)
  limbs=smooth(.43,.25,y)*smooth(.045,.15,abs(x))*(1-tail_strength)
  blend({leg:1},limbs)
  arm_strength=smooth(.08,.15,abs(x))*smooth(.24,.46,-z)*smooth(.68,.53,y)*(1-smooth(.20,.29,abs(x)))
  blend({arm:1},arm_strength)
  # Wing membranes stretch continuously from the shoulder to the outer
  # finger. Exclude the claws/head using lateral and height gates.
  wing_strength=smooth(.19,.36,abs(x))*max(smooth(.37,.58,y),smooth(.30,.48,abs(x)))*(1-tail_strength)
  outer=smooth(.43,.69,abs(x))
  blend({wing:1-outer,wing_tip:outer},wing_strength)
 else:
  # Torso, neck, head, long tail. Horns remain attached to skull.
  head_amount=smooth(.38,.66,-z) if wolf else max(smooth(.32,.54,-z)*smooth(1.0,1.4,y),smooth(1.31,1.46,y))
  neck_amount=smooth(.18,.48,-z)*smooth(.60,.99,y) if wolf else smooth(.18,.42,-z)*smooth(.9,1.29,y)
  blend({neck:1.0},neck_amount)
  blend({head:1.0},head_amount)
  tail_amount=smooth(.53,.69,z)*smooth(.40,.16,abs(x)) if wolf else smooth(.76,.86,z)*smooth(.16,.05,abs(x))
  tail_tip=smooth(.67,.89,z) if wolf else smooth(1.1,.77,y)
  blend({tail:1-tail_tip,tip:tail_tip},tail_amount)
  # Separate each left/right limb at the body. Under the rib cage
  # only the nearest limb chain influences the paw, never the other legs.
  fore=z<.08
  side=-1 if x<0 else 1
  a,b,c=legs[fore,side]
  if wolf:
   leg_zone=smooth(.76,.48,y)*smooth(.03,.095,abs(x))
   if not fore:leg_zone*=smooth(.16,.31,z)
   else:leg_zone*=smooth(.03,.15,-z)
   lower_amount=smooth(.48,.28,y); foot_amount=smooth(.16,.065,y)
  else:
   leg_zone=smooth(1.07,.65,y)*smooth(.035,.10,abs(x))
   if not fore:leg_zone*=smooth(.25,.48,z)
   else:leg_zone*=smooth(.21,-.03,z)
   lower_amount=smooth(.61,.38,y);foot_amount=smooth(.22,.075,y)
  # No influence on distal tail.
  leg_zone*=1-tail_amount
  blend({a:(1-lower_amount)*(1-foot_amount),b:lower_amount*(1-foot_amount),c:foot_amount},leg_zone)
 top=sorted(w.items(),key=lambda kv:-kv[1])[:4]
 total=sum(v for _,v in top)
 top=[(i,v/total) for i,v in top]+[(0,0)]*(4-len(top))
 return tuple(i for i,v in top),tuple(v for i,v in top)
js,ws=zip(*(weights(p) for p in points))
prim["attributes"]["JOINTS_0"]=append_accessor(js,"HHHH","VEC4",5123,34962)
prim["attributes"]["WEIGHTS_0"]=append_accessor(ws,"ffff","VEC4",5126,34962)
# glTF rest joints aligned to world axes, so Godot pose quaternions
# directly implement x-axis stride and z-axis tail motion.
nodes=[{"name":"Fauna","children":[1,2]}, {"name":"Coat","mesh":0,"skin":0}]
bind_matrices=[]
for i,(name,parent,p) in enumerate(bones):
 parent_pos=(0,0,0) if parent<0 else bones[parent][2]
 node={"name":name,"translation":[(p[j]-parent_pos[j])*scale for j in range(3)]}
 children=[j+2 for j,(_,par,_) in enumerate(bones) if par==i]
 if children:node["children"]=children
 nodes.append(node)
 bind_matrices.append((1,0,0,0,0,1,0,0,0,0,1,0,-p[0]*scale,-p[1]*scale,-p[2]*scale,1))
doc["skins"]=[dict(name="FaunaRig",inverseBindMatrices=append_accessor(bind_matrices,"f"*16,"MAT4",5126),joints=list(range(2,len(nodes))),skeleton=2)]
doc["nodes"]=nodes;doc["scenes"]=[{"nodes":[0]}];doc["scene"]=0
# Animal skin is not metal. Source packed maps retain AO/roughness;
# use non-metallic dielectric response and normal detail.
for mat in doc["materials"]:
 mat["pbrMetallicRoughness"]["metallicFactor"]=0
 if "normalTexture" in mat:mat["normalTexture"]["scale"]=.85
# Use game-ready texture dimensions. The source 2048px texture set
# creates >8 MiB GPU-ready imports for every animal. 1024px color/normal
# remain detailed near the camera, with a 512px packed roughness/AO map.
# Compact every buffer view, replacing the source image bytes rather than
# retaining dead 2K image data in the shipped GLB.
image_bytes={}
for image in doc["images"]:
 i=image["bufferView"];v=doc["bufferViews"][i];start=v.get("byteOffset",0)
 im=Image.open(io.BytesIO(buf[start:start+v["byteLength"]])).convert("RGB")
 limit=512 if "orm" in image.get("name","").lower() else 1024
 im.thumbnail((limit,limit),Image.Resampling.LANCZOS)
 out=io.BytesIO();im.save(out,format="JPEG",quality=92,subsampling=0,optimize=True)
 image_bytes[i]=out.getvalue();image["mimeType"]="image/jpeg"
compact=bytearray()
for i,view in enumerate(doc["bufferViews"]):
 start=view.get("byteOffset",0)
 content=image_bytes.get(i,buf[start:start+view["byteLength"]])
 compact.extend(b"\0"*((-len(compact))%4))
 view["byteOffset"]=len(compact);view["byteLength"]=len(content)
 compact.extend(content)
buf=compact
doc["buffers"][0]["byteLength"]=len(buf)
doc["asset"]["generator"]="Seal of Depths CC0 fauna rig"
jsn=json.dumps(doc,separators=(",",":")).encode()
jsn+=b" "*((-len(jsn))%4);buf+=b"\0"*((-len(buf))%4)
out=struct.pack("<4sII",b"glTF",2,12+8+len(jsn)+8+len(buf))+struct.pack("<I4s",len(jsn),b"JSON")+jsn+struct.pack("<I4s",len(buf),b"BIN\0")+buf
pathlib.Path(dst).write_bytes(out)
print(kind,len(points),"vertices",len(bones),"bones",len(out),"bytes")
