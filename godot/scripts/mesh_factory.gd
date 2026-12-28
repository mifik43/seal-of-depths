class_name MeshFactory
extends RefCounted
## Model components are real 3D meshes, no billboard/sprite monsters.
const NORMALS:={
	"material-stone-v1.webp":preload("res://assets/normal-stone.webp"),
	"material-paving-v1.webp":preload("res://assets/normal-paving.webp"),
	"material-timber-v1.webp":preload("res://assets/normal-timber.webp"),
	"material-leather-v1.webp":preload("res://assets/normal-leather.webp"),
	"material-steel-v1.webp":preload("res://assets/normal-steel.webp")
}

static func material(color: Color, roughness: float=0.85, metallic: float=0.0, texture: Texture2D=null, tiling: Vector3=Vector3.ONE) -> StandardMaterial3D:
	var m:=StandardMaterial3D.new()
	m.albedo_color=color
	m.roughness=roughness
	m.metallic=metallic
	m.albedo_texture=texture
	m.uv1_scale=tiling
	if texture!=null and NORMALS.has(texture.resource_path.get_file()):
		m.normal_enabled=true
		m.normal_texture=NORMALS[texture.resource_path.get_file()]
		m.normal_scale=0.82
	return m

static func glow(color: Color, strength: float=1.0) -> StandardMaterial3D:
	var m:=material(color,0.65)
	m.emission_enabled=true
	m.emission=color
	m.emission_energy_multiplier=strength
	return m

static func instance(parent: Node3D, mesh: Mesh, mat: Material, pos: Vector3=Vector3.ZERO, rot: Vector3=Vector3.ZERO, scale_value: Vector3=Vector3.ONE) -> MeshInstance3D:
	var n:=MeshInstance3D.new()
	n.mesh=mesh
	n.material_override=mat
	n.position=pos
	n.rotation=rot
	n.scale=scale_value
	parent.add_child(n)
	return n

static func box(parent: Node3D,size: Vector3,pos: Vector3,mat: Material,rot: Vector3=Vector3.ZERO) -> MeshInstance3D:
	var mesh:=BoxMesh.new()
	mesh.size=size
	return instance(parent,mesh,mat,pos,rot)

static func sphere(parent: Node3D,radius: float,pos: Vector3,mat: Material,scaling: Vector3=Vector3.ONE) -> MeshInstance3D:
	var mesh:=SphereMesh.new()
	mesh.radius=radius
	mesh.height=radius*2.0
	mesh.radial_segments=20
	mesh.rings=10
	return instance(parent,mesh,mat,pos,Vector3.ZERO,scaling)

static func cylinder(parent: Node3D,top: float,bottom: float,height: float,pos: Vector3,mat: Material,rot: Vector3=Vector3.ZERO) -> MeshInstance3D:
	var mesh:=CylinderMesh.new()
	mesh.top_radius=top
	mesh.bottom_radius=bottom
	mesh.height=height
	mesh.radial_segments=16
	mesh.rings=1
	return instance(parent,mesh,mat,pos,rot)

static func pivot(parent:Node3D,pos:Vector3=Vector3.ZERO)->Node3D:
	var n:=Node3D.new()
	n.position=pos
	parent.add_child(n)
	return n

static func solid_box(parent:Node3D,size:Vector3,pos:Vector3,mat:Material)->StaticBody3D:
	var b:=StaticBody3D.new()
	b.position=pos
	b.collision_layer=1
	b.collision_mask=0
	parent.add_child(b)
	box(b,size,Vector3.ZERO,mat)
	var collider:=CollisionShape3D.new()
	var shape:=BoxShape3D.new()
	shape.size=size
	collider.shape=shape
	b.add_child(collider)
	return b

static func sword(parent: Node3D, pos: Vector3=Vector3.ZERO, luminous: bool=false)->Node3D:
	var n:=pivot(parent,pos)
	var steel:=material(Color("#c5cad0"),0.32,0.72)
	var edge:=material(Color("#ede6d7"),0.28,0.79)
	var bronze:=material(Color("#ad8248"),0.48,0.65)
	var leather:=material(Color("#533d32"))
	box(n,Vector3(0.10,0.26,0.10),Vector3(0,0.05,0),leather)
	cylinder(n,0.073,0.083,0.07,Vector3(0,-0.10,0),bronze)
	box(n,Vector3(0.40,0.055,0.10),Vector3(0,0.22,0),bronze)
	box(n,Vector3(0.12,0.65,0.045),Vector3(0,0.58,0),steel)
	box(n,Vector3(0.035,0.64,0.052),Vector3(0.062,0.58,0),edge)
	cylinder(n,0,0.065,0.14,Vector3(0,0.96,0),edge)
	if luminous:
		box(n,Vector3(0.022,0.52,0.052),Vector3(0,0.60,0),glow(Color("#eacb8b"),1.1))
	return n

static func add_joint(skeleton:Skeleton3D,id:String,parent:int,offset:Vector3)->int:
	var index:=skeleton.get_bone_count()
	skeleton.add_bone(id)
	if parent>=0:
		skeleton.set_bone_parent(index,parent)
	skeleton.set_bone_rest(index,Transform3D(Basis.IDENTITY,offset))
	# Pose translations are local bone transforms. Leave rotation independent.
	skeleton.set_bone_pose_position(index,offset)
	return index

static func attachment(skeleton:Skeleton3D,id:String)->BoneAttachment3D:
	var n:=BoneAttachment3D.new()
	n.bone_name=id
	skeleton.add_child(n)
	return n

static func joint(parts:Dictionary,id:String,angle:float,axis:Vector3=Vector3.RIGHT)->void:
	if parts.has("skeleton") and is_instance_valid(parts.skeleton) and parts.bones.has(id):
		var sk:Skeleton3D=parts.skeleton
		sk.set_bone_pose_rotation(int(parts.bones[id]),Quaternion(axis,angle))

static func walk_pose(parts:Dictionary,phase:float,strength:float=0.46)->void:
	var leg:=sin(phase)*strength
	joint(parts,"left_leg",leg)
	joint(parts,"right_leg",-leg)
	joint(parts,"left_arm",-leg*0.52)
	joint(parts,"right_arm",leg*0.52)
	joint(parts,"torso",sin(phase*0.5)*0.025,Vector3.FORWARD)

static func humanoid(parent: Node3D, style: String, tint: Color, steel_tex:Texture2D=null)->Dictionary:
	# Rigid armour pieces attach to articulated Skeleton3D bones.
	# The skeleton is shared by the procedural actors, not painted sprites.
	var rig:=pivot(parent)
	var skeleton:=Skeleton3D.new()
	rig.add_child(skeleton)
	var bones:Dictionary={}
	bones.torso=add_joint(skeleton,"torso",-1,Vector3(0,0.97,0))
	bones.left_arm=add_joint(skeleton,"left_arm",bones.torso,Vector3(-0.34,0.48,0))
	bones.right_arm=add_joint(skeleton,"right_arm",bones.torso,Vector3(0.34,0.48,0))
	bones.left_leg=add_joint(skeleton,"left_leg",-1,Vector3(-0.14,0.94,0))
	bones.right_leg=add_joint(skeleton,"right_leg",-1,Vector3(0.14,0.94,0))
	bones.head=add_joint(skeleton,"head",bones.torso,Vector3(0,0.74,0))
	var metal:=material(Color("#576070") if style=="shade" else Color("#5d4e75") if style=="lich" else Color("#8d7660") if style=="reaver" else Color("#777d83"),0.48,0.48,steel_tex)
	var gold:=material(Color("#ad8950"),0.46,0.54)
	var cloth:=material(tint,0.96)
	var boots:=material(Color("#392e2b"),0.91)
	var skin:=material(Color("#a58a72") if style=="npc" else Color("#d6ccb3"),0.9)
	var upper:=attachment(skeleton,"torso")
	var head:=attachment(skeleton,"head")
	box(upper,Vector3(0.52,0.61,0.31),Vector3(0,0.26,0),cloth)
	box(upper,Vector3(0.57,0.42,0.30),Vector3(0,0.29,-0.075),metal)
	box(upper,Vector3(0.58,0.10,0.35),Vector3(0,-0.03,0),gold)
	sphere(head,0.23,Vector3(0,0,0),skin,Vector3(0.90,1.10,0.90))
	box(head,Vector3(0.29,0.105,0.20),Vector3(0,-0.16,-0.06),skin)
	if style!="npc":
		cylinder(head,0.16,0.25,0.19,Vector3(0,0.15,0),metal)
		for x in [-0.09,0.09]:
			sphere(head,0.036,Vector3(x,0.02,-0.19),glow(Color("#e8a767") if style=="boss" else Color("#d6a5ff") if style=="lich" else Color("#e88e73") if style=="reaver" else Color("#9fc9d3"),1.8))
	else:
		cylinder(head,0.22,0.27,0.12,Vector3(0,0.17,0),cloth)
		for x in [-0.085,0.085]:
			box(head,Vector3(0.045,0.023,0.02),Vector3(x,0.02,-0.205),boots)
	var left_arm:=attachment(skeleton,"left_arm")
	var right_arm:=attachment(skeleton,"right_arm")
	for arm in [left_arm,right_arm]:
		sphere(arm,0.15,Vector3(0,0.015,0),metal,Vector3(1.0,0.82,1.05))
		cylinder(arm,0.095,0.085,0.31,Vector3(0,-0.18,0),cloth)
		cylinder(arm,0.085,0.072,0.29,Vector3(0,-0.46,-0.035),metal)
		sphere(arm,0.085,Vector3(0,-0.63,-0.04),skin)
	var left_leg:=attachment(skeleton,"left_leg")
	var right_leg:=attachment(skeleton,"right_leg")
	for leg in [left_leg,right_leg]:
		cylinder(leg,0.12,0.10,0.43,Vector3(0,-0.25,0),cloth)
		sphere(leg,0.10,Vector3(0,-0.48,0),metal)
		cylinder(leg,0.085,0.11,0.33,Vector3(0,-0.68,0),metal)
		box(leg,Vector3(0.19,0.15,0.32),Vector3(0,-0.86,-0.065),boots)
	if style=="lich":
		var staff:=pivot(right_arm,Vector3(0,-0.62,-0.09))
		cylinder(staff,0.045,0.060,1.55,Vector3(0,0.35,0),metal)
		cylinder(staff,0.19,0.08,0.19,Vector3(0,1.17,0),gold)
		sphere(staff,0.14,Vector3(0,1.34,0),glow(Color("#d8a2ff"),2.0))
		box(upper,Vector3(0.78,1.10,0.10),Vector3(0,0.05,0.23),cloth,Vector3(0.15,0,0))
		cylinder(head,0.07,0.31,0.38,Vector3(0,0.36,0),gold)
	elif style=="reaver":
		var axe:=pivot(right_arm,Vector3(0,-0.62,-0.06))
		cylinder(axe,0.04,0.05,1.35,Vector3(0,0.37,0),boots)
		box(axe,Vector3(0.55,0.36,0.11),Vector3(0.14,0.95,0),metal,Vector3(0,0,0.13))
		box(axe,Vector3(0.08,0.39,0.13),Vector3(0.42,0.95,0),gold)
		axe.rotation.x=-1.1
		for x in [-0.37,0.37]:
			cylinder(upper,0,0.10,0.30,Vector3(x,0.65,0),metal,Vector3(0,0,x*1.1))
	elif style!="npc":
		var blade:=sword(right_arm,Vector3(0,-0.60,-0.05),style=="boss" or style=="shade")
		blade.rotation.x=-1.42
		box(left_arm,Vector3(0.33,0.53,0.12),Vector3(-0.02,-0.34,-0.15),metal)
		box(left_arm,Vector3(0.10,0.43,0.15),Vector3(-0.02,-0.34,-0.18),gold)
	if style=="shade":
		cylinder(head,0.05,0.29,0.30,Vector3(0,0.25,0),cloth)
		box(upper,Vector3(0.69,0.94,0.08),Vector3(0,0.05,0.22),cloth,Vector3(0.12,0,0))
	if style in ["boss","lich","reaver"]:
		rig.scale=Vector3(1.30,1.30,1.30)
		if style=="boss":
			box(head,Vector3(0.76,0.08,0.12),Vector3(0,0.25,-0.04),gold)
			for x in [-0.18,0.0,0.18]:
				cylinder(upper,0,0.06,0.18,Vector3(x,1.10,0),gold)
	return {"rig":rig,"skeleton":skeleton,"bones":bones,"left_arm":left_arm,"right_arm":right_arm,"left_leg":left_leg,"right_leg":right_leg}

## Irregular, indexed rock surface. Deterministic deformation gives distinct
## strata without shipping heavy models; continuous UVs retain stone texture.
static func rugged_rock(parent:Node3D, radius:float, pos:Vector3, mat:Material, shape:Vector3, seed_id:int)->MeshInstance3D:
	var base:=SphereMesh.new()
	base.radius=radius
	base.height=radius*2.0
	base.radial_segments=12
	base.rings=6
	var arr:=base.get_mesh_arrays()
	var verts:PackedVector3Array=arr[Mesh.ARRAY_VERTEX]
	var norms:PackedVector3Array=arr[Mesh.ARRAY_NORMAL]
	for i in range(verts.size()):
		var p:=verts[i]/radius
		var variation:=1.0+0.12*sin(p.x*7.0+p.z*4.0+seed_id)+0.10*cos(p.y*8.0-p.z*6.0+seed_id)
		verts[i]=Vector3(p.x*shape.x,p.y*shape.y,p.z*shape.z)*radius*variation
		norms[i]=Vector3(p.x/shape.x,p.y/shape.y,p.z/shape.z).normalized()
	arr[Mesh.ARRAY_VERTEX]=verts
	arr[Mesh.ARRAY_NORMAL]=norms
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
	return instance(parent,mesh,mat,pos)

static func leaf(parent:Node3D,origin:Vector3,heading:float,length:float,width:float,mat:Material)->void:
	var direction:=Vector3(cos(heading),0,sin(heading))
	var side:=Vector3(-sin(heading),0,cos(heading))
	var base:=origin
	var center:=origin+direction*length*0.52+Vector3.UP*length*0.20
	var tip:=origin+direction*length+Vector3.UP*length*0.10
	var left:=center+side*width
	var right:=center-side*width
	var ridge:=center+Vector3.UP*width*0.22
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for v in [base,left,ridge,left,tip,ridge,base,ridge,right,ridge,tip,right]:
		st.add_vertex(v)
	st.generate_normals()
	instance(parent,st.commit(),mat)

static func resource_model(parent:Node3D,kind:String,stone:Material,wood:Material)->Node3D:
	var n:=pivot(parent)
	var rng:=RandomNumberGenerator.new()
	rng.seed=515+kind.hash()
	if kind in ["flower","silverleaf"]:
		var green:=material(Color("#557b3e"))
		green.cull_mode=BaseMaterial3D.CULL_DISABLED
		var pale:=material(Color("#8da972"))
		pale.cull_mode=BaseMaterial3D.CULL_DISABLED
		var petal:=material(Color("#ded8ad") if kind=="flower" else Color("#a5c8bb"),0.78)
		var heart:=material(Color("#e1b45d"),0.64)
		for i in range(7):
			var a:=float(i)*TAU/7.0
			var foot:=Vector3(cos(a)*0.28,0,sin(a)*0.28)
			var h:=rng.randf_range(0.42,0.82)
			cylinder(n,0.012,0.023,h,foot+Vector3.UP*h/2.0,green)
			for j in range(3):
				leaf(n,foot+Vector3.UP*(0.1+j*h*.23),a+j*2.1,0.32-j*0.06,0.075,green if j%2==0 else pale)
			if kind=="flower":
				for k in range(5):
					var rad:=float(k)*TAU/5.0
					var p:=foot+Vector3(cos(rad)*0.07,h,sin(rad)*0.07)
					var bloom:=sphere(n,0.073,p,petal,Vector3(1.15,0.34,0.65))
					bloom.rotation.y=-rad
				sphere(n,0.042,foot+Vector3.UP*(h+0.021),heart,Vector3(1,0.55,1))
			else:
				for k in range(3):
					leaf(n,foot+Vector3.UP*(h-k*.08),a+k*2.3,.19,.055,pale)
	elif kind=="branch":
		for i in range(5):
			var a:=rng.randf_range(0,TAU)
			cylinder(n,.025,.048,rng.randf_range(.35,.8),Vector3(rng.randf_range(-.42,.42),.07,rng.randf_range(-.42,.42)),wood,Vector3(PI/2,a,0))
	elif kind=="stone":
		for i in range(5):
			var radius:=rng.randf_range(.10,.24)
			rugged_rock(n,radius,Vector3(rng.randf_range(-.46,.46),radius*.46,rng.randf_range(-.46,.46)),stone,Vector3(1.3,.65,.95),i)
	else:
		var vein:=material(Color("#ac8060") if kind=="ore" else Color("#6a9490") if kind=="gray_ore" else Color("#81bacf"),0.42,0.45)
		for i in range(5):
			var a:=float(i)*TAU/5.0
			rugged_rock(n,.45,Vector3(cos(a)*.35,.27,sin(a)*.35),stone,Vector3(1.35,.85,1.05),i+2)
			for j in range(2):
				rugged_rock(n,.18,Vector3(cos(a)*.45+j*.09,.53-j*.10,sin(a)*.45),vein,Vector3(.80,1.3,.55),j+i*3)
	merge_visuals(n)
	return n


static func merge_visuals(parent:Node3D)->void:
	var groups:Dictionary={}
	for child in parent.get_children():
		if not child is MeshInstance3D or child.mesh==null or child.mesh.get_surface_count()!=1:
			continue
		var m:=child as MeshInstance3D
		var mat:Material=m.material_override
		if mat==null:continue
		if not groups.has(mat):groups[mat]=[]
		groups[mat].append(m)
	for mat in groups:
		var pieces:Array=groups[mat]
		if pieces.size()<2:continue
		var st:=SurfaceTool.new()
		st.begin(Mesh.PRIMITIVE_TRIANGLES)
		# Plant leaves and primitives may differ in vertex attributes; fill
		# common UV/normal attributes explicitly before appending.
		for piece in pieces:
			var surface:Array=piece.mesh.surface_get_arrays(0)
			var vertices:PackedVector3Array=surface[Mesh.ARRAY_VERTEX]
			var normals:PackedVector3Array=surface[Mesh.ARRAY_NORMAL]
			var uv:Variant=surface[Mesh.ARRAY_TEX_UV]
			var indices:Variant=surface[Mesh.ARRAY_INDEX]
			var count:int=indices.size() if indices!=null and indices.size()>0 else vertices.size()
			for i in range(count):
				var index:int=indices[i] if indices!=null and indices.size()>0 else i
				st.set_normal((piece.transform.basis.inverse().transposed()*normals[index]).normalized())
				st.set_uv(uv[index] if uv!=null and uv.size()>index else Vector2.ZERO)
				st.add_vertex(piece.transform*vertices[index])
		if mat is StandardMaterial3D and mat.normal_enabled:st.generate_tangents()
		st.index()
		instance(parent,st.commit(),mat)
		for piece in pieces:piece.free()
