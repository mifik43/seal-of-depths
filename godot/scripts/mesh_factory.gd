class_name MeshFactory
extends RefCounted
## Model components are real 3D meshes, no billboard/sprite monsters.
const NORMALS:={
	"material-stone-v1.webp":preload("res://assets/normal-stone.webp"),
	"material-paving-v1.webp":preload("res://assets/normal-paving.webp"),
	"material-timber-v1.webp":preload("res://assets/normal-timber.webp"),
	"material-leather-v1.webp":preload("res://assets/normal-leather.webp"),
	"material-steel-v1.webp":preload("res://assets/normal-steel.webp"),
	"terrain-grass.webp":preload("res://assets/normal-grass.webp"),
	"material-cloth-v1.webp":preload("res://assets/normal-cloth-v1.webp")
}

const ROUGHNESS:={
	"material-stone-v1.webp":preload("res://assets/roughness-stone.webp"),
	"material-paving-v1.webp":preload("res://assets/roughness-paving.webp"),
	"material-timber-v1.webp":preload("res://assets/roughness-timber.webp"),
	"material-leather-v1.webp":preload("res://assets/roughness-leather.webp"),
	"terrain-grass.webp":preload("res://assets/roughness-grass.webp"),
	"material-cloth-v1.webp":preload("res://assets/roughness-cloth.webp")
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
	if texture!=null and ROUGHNESS.has(texture.resource_path.get_file()):
		m.roughness_texture=ROUGHNESS[texture.resource_path.get_file()]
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

## Rigid props follow the articulated rig; the limbs and clothing themselves
## are actual weighted, smooth meshes with blended elbow/knee/waist weights.
static func joint(parts:Dictionary,id:String,angle:float,axis:Vector3=Vector3.RIGHT)->void:
	if not parts.has("skeleton") or not is_instance_valid(parts.skeleton) or not parts.bones.has(id):
		return
	var sk:Skeleton3D=parts.skeleton
	sk.set_bone_pose_rotation(int(parts.bones[id]),Quaternion(axis,angle))
	# Existing strike/work call sites animate only the shoulder. Add natural
	# elbow flex and wrist follow-through while retaining that public API.
	if id in ["left_arm","right_arm"] and axis.is_equal_approx(Vector3.RIGHT):
		var side:=id.trim_suffix("_arm")
		if parts.bones.has(side+"_forearm"):
			sk.set_bone_pose_rotation(int(parts.bones[side+"_forearm"]),Quaternion(Vector3.RIGHT,absf(angle)*0.43))
			sk.set_bone_pose_rotation(int(parts.bones[side+"_hand"]),Quaternion(Vector3.RIGHT,-angle*0.17))

static func walk_pose(parts:Dictionary,phase:float,strength:float=0.46)->void:
	if not parts.has("skeleton") or not is_instance_valid(parts.skeleton):
		return
	var sk:Skeleton3D=parts.skeleton
	var gain:=clampf(strength,0.0,0.8)
	for side in ["left","right"]:
		var ph:=phase+(PI if side=="right" else 0.0)
		var swing:=sin(ph)
		var hip:=swing*gain
		var knee:=-maxf(0.0,sin(ph+0.78))*gain*1.35
		joint(parts,side+"_leg",hip)
		joint(parts,side+"_shin",knee)
		joint(parts,side+"_foot",clampf(-hip*0.35-knee*0.5,-0.38,0.38))
		sk.set_bone_pose_rotation(int(parts.bones[side+"_arm"]),Quaternion.from_euler(Vector3(-hip*.57+.04,0,(.07 if side=="right" else -.07))))
		joint(parts,side+"_forearm",.10+gain*(.24+.32*maxf(0.0,-swing)))
		joint(parts,side+"_hand",sin(ph+0.2)*gain*0.07)
	if parts.bones.has("pelvis"):
		var pelvis:int=parts.bones.pelvis
		sk.set_bone_pose_position(pelvis,sk.get_bone_rest(pelvis).origin+Vector3(sin(phase)*gain*.025,-absf(cos(phase))*gain*.045+sin(phase)*.004*(1.0-gain),0))
		sk.set_bone_pose_rotation(pelvis,Quaternion.from_euler(Vector3(0,cos(phase)*gain*0.085,sin(phase)*gain*0.055)))
		sk.set_bone_pose_rotation(int(parts.bones.torso),Quaternion.from_euler(Vector3(.025*gain+sin(phase)*.009*(1.0-gain),-cos(phase)*gain*.14,-sin(phase)*gain*.07)))
		sk.set_bone_pose_rotation(int(parts.bones.neck),Quaternion(Vector3.RIGHT,sin(phase*2.0)*gain*0.025))
		joint(parts,"cape",0.025*sin(phase*1.2)*gain)

## Profiles are rings [height, radius X, radius Z, center X, center Z].
## Rings share indexed vertices, explicit smooth normals/tangent basis and
## optional four-wide Godot skin attributes. A ring carries blended weights
## across joints instead of visible separated plastic capsules.
static func character_point(row:Array,theta:float,mode:String)->Vector3:
	var h:float=row[0]
	var rx:float=row[1]
	var rz:float=row[2]
	var fold:=1.0
	if mode in ["cloth","coat","tunic","boot"]:
		fold+=0.043*sin(theta*5.0+h*17.0)+0.022*sin(theta*11.0-h*32.0)
		if mode=="tunic":fold+=.022*sin(theta*13.0+h*36.0)*exp(-pow((h-.98)/.19,2.0))
	elif mode=="hair":
		fold+=.020*sin(theta*22.0+h*10.0)+.013*sin(theta*13.0-h*8.0)
	var x:float=float(row[3])+sin(theta)*rx*fold
	var z:float=float(row[4])-cos(theta)*rz*fold
	if mode=="face":
		var a:=absf(wrapf(theta,-PI,PI))
		# Brow sockets, raised cheekbones, nose bridge and chin are sculpted
		# into the same surface. Forward is -Z on every figure.
		var eye:=exp(-pow((a-0.60)/0.24,2.0))*exp(-pow((h-0.025)/0.033,2.0))
		var cheek:=exp(-pow((a-0.63)/0.31,2.0))*exp(-pow((h+0.036)/0.035,2.0))
		var nose:=exp(-pow(a/0.22,2.0))*(0.027*exp(-pow((h+0.018)/0.038,2.0))+0.010*exp(-pow((h-0.035)/0.045,2.0)))
		var lips:=0.008*exp(-pow(a/0.38,2.0))*exp(-pow((h+0.071)/0.018,2.0))
		z+=eye*0.011-cheek*0.008-nose-lips
	return Vector3(x,h,z)

static func character_profile_mesh(rows:Array,segments:int=20,mode:String="",influences:Array=[])->ArrayMesh:
	var vertices:=PackedVector3Array()
	var normals:=PackedVector3Array()
	var uv:=PackedVector2Array()
	var colors:=PackedColorArray()
	var tangents:=PackedFloat32Array()
	var indices:=PackedInt32Array()
	var bone_indices:=PackedInt32Array()
	var bone_weights:=PackedFloat32Array()
	var stride:=segments+1
	for ring in range(rows.size()):
		var low:int=maxi(0,ring-1)
		var high:int=mini(rows.size()-1,ring+1)
		for j in range(stride):
			var a:=TAU*float(j)/float(segments)
			var p:=character_point(rows[ring],a,mode)
			var along:=character_point(rows[high],a,mode)-character_point(rows[low],a,mode)
			var around:=character_point(rows[ring],a+.008,mode)-character_point(rows[ring],a-.008,mode)
			var normal:=along.cross(around).normalized()
			if normal.length_squared()<.001:normal=Vector3(sin(a),0,-cos(a))
			var tangent:Vector3=(around-normal*normal.dot(around)).normalized()
			if tangent.length_squared()<.001:tangent=Vector3(cos(a),0,sin(a))
			vertices.append(p)
			normals.append(normal)
			uv.append(Vector2(float(j)/float(segments),float(ring)/float(rows.size()-1)))
			tangents.append_array(PackedFloat32Array([tangent.x,tangent.y,tangent.z,1.0]))
			var shade:=clampf(0.93+sin(a*5.0+float(ring)*1.6)*0.035+cos(a*3.0-float(ring)*.4)*0.03,0.82,1.0)
			if mode=="hair":
				shade=clampf(.80+.15*sin(a*22.0+float(ring)*.55)+.05*sin(a*13.0),.58,1.0)
				colors.append(Color(shade,shade,shade,1.0))
			elif mode=="face":
				var cheeks:=exp(-pow((p.y+.04)/.035,2.0))*maxf(0.0,-cos(a)+.9)*.055
				colors.append(Color(1.0,0.975-cheeks*.5,0.96-cheeks,1.0))
			else:
				colors.append(Color(shade,shade,shade,1.0))
			if not influences.is_empty():
				var w:Array=influences[ring]
				bone_indices.append_array(PackedInt32Array([int(w[0]),int(w[1]),0,0]))
				bone_weights.append_array(PackedFloat32Array([float(w[2]),1.0-float(w[2]),0.0,0.0]))
	for i in range(rows.size()-1):
		for j in range(segments):
			var a:=i*stride+j
			indices.append_array(PackedInt32Array([a,a+1,a+stride,a+1,a+stride+1,a+stride]))
	var arrays:Array=[]
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=vertices
	arrays[Mesh.ARRAY_NORMAL]=normals
	arrays[Mesh.ARRAY_TANGENT]=tangents
	arrays[Mesh.ARRAY_TEX_UV]=uv
	arrays[Mesh.ARRAY_COLOR]=colors
	arrays[Mesh.ARRAY_INDEX]=indices
	if not influences.is_empty():
		arrays[Mesh.ARRAY_BONES]=bone_indices
		arrays[Mesh.ARRAY_WEIGHTS]=bone_weights
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	return mesh

static func character_profile(parent:Node3D,rows:Array,mat:StandardMaterial3D,mode:String="",segments:int=20)->MeshInstance3D:
	mat.vertex_color_use_as_albedo=true
	return instance(parent,character_profile_mesh(rows,segments,mode),mat)

static func weighted_profile(parent:Node3D,sk:Skeleton3D,skin_resource:Skin,rows:Array,mat:StandardMaterial3D,influences:Array,mode:String="cloth",segments:int=20)->MeshInstance3D:
	mat.vertex_color_use_as_albedo=true
	var n:=instance(parent,character_profile_mesh(rows,segments,mode,influences),mat)
	n.skeleton=n.get_path_to(sk)
	n.skin=skin_resource
	return n

static func chain_weights(rows:Array,first:int,second:int,threshold:float,span:float)->Array:
	var result:Array=[]
	for row in rows:
		var w:=smoothstep(threshold-span,threshold+span,float(row[0]))
		result.append([first,second,w])
	return result

## One continuous draped fabric panel: rows [height, halfwidth, depth,
## longitudinal fold amplitude]. Used for apron/mantle/cape; no rigid boxes.
static func garb_panel(parent:Node3D,rows:Array,mat:StandardMaterial3D,segments:int=16)->MeshInstance3D:
	var vertices:=PackedVector3Array()
	var uv:=PackedVector2Array()
	var colors:=PackedColorArray()
	var indices:=PackedInt32Array()
	for i in range(rows.size()):
		var row:Array=rows[i]
		for j in range(segments+1):
			var u:=float(j)/float(segments)
			var x:float=(u*2.0-1.0)*float(row[1])
			var z:float=float(row[2])+cos(u*TAU*3.0+i*.6)*float(row[3])+x*x*0.34
			vertices.append(Vector3(x,float(row[0]),z))
			uv.append(Vector2(u,float(i)/float(rows.size()-1)))
			var v:=0.87+.09*sin(u*TAU*3.0+i*.3)
			colors.append(Color(v,v,v,1.0))
	for i in range(rows.size()-1):
		for j in range(segments):
			var k:=i*(segments+1)+j
			indices.append_array(PackedInt32Array([k,k+1,k+segments+1,k+1,k+segments+2,k+segments+1]))
	var arrays:Array=[]
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=vertices
	arrays[Mesh.ARRAY_TEX_UV]=uv
	arrays[Mesh.ARRAY_COLOR]=colors
	arrays[Mesh.ARRAY_INDEX]=indices
	var draft:=ArrayMesh.new()
	draft.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	var st:=SurfaceTool.new()
	st.create_from(draft,0)
	st.generate_normals()
	st.generate_tangents()
	mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	mat.vertex_color_use_as_albedo=true
	return instance(parent,st.commit(),mat)

static func add_hair(parent:Node3D,mat:StandardMaterial3D,long_hair:bool,seed_id:int)->void:
	var rows:= [
		[.018 if long_hair else .068,.108,.103,0,.014],
		[.075,.111,.107,0,.012],[.107,.099,.098,0,.014],
		[.138,.077,.074,0,.014],[.158,.048,.045,0,.015],[.163,.006,.008,0,.016]]
	var hair_segments:=48
	var mesh:=character_profile_mesh(rows,hair_segments,"hair")
	var data:=mesh.surface_get_arrays(0)
	var verts:PackedVector3Array=data[Mesh.ARRAY_VERTEX]
	# Lower side and back hairline, parted crown and strand-shaped edge.
	for j in range(hair_segments+1):
		var a:=TAU*float(j)/float(hair_segments)
		var p:Vector3=verts[j]
		p.y+=.052*cos(a)-.016+sin(a*7+seed_id)*.008+sin(a*2.0+seed_id)*.017
		if long_hair:p.y-=0.075*maxf(0.0,-cos(a))
		verts[j]=p
	data[Mesh.ARRAY_VERTEX]=verts
	var cap:=ArrayMesh.new()
	cap.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,data)
	mat.vertex_color_use_as_albedo=true
	instance(parent,cap,mat)
	if long_hair:
		for side in [-1,1]:
			var lock_rows: Array=[
				[-.17,.003,.008,side*.074,.047],[-.12,.025,.038,side*.081,.046],
				[-.045,.037,.048,side*.083,.051],[.04,.037,.058,side*.079,.052],
				[.09,.025,.04,side*.068,.048],[.112,.002,.003,side*.058,.045]]
			character_profile(parent,lock_rows,mat,"hair",20)
	else:
		# Short strands part to either side and give a layered silhouette.
		for side in [-1,1]:
			character_profile(parent,[[.012,.003,.005,side*.102,-.027],[.04,.013,.028,side*.102,-.02],[.088,.017,.031,side*.091,-.025],[.12,.008,.012,side*.075,-.027]],mat,"cloth",12)

# Real facial topology adapted from MakeHuman's CC0 hm08 mesh. Cache the
# vertex-colored mesh rather than rebuilding the 8k-triangle head for every NPC.
static var _anatomy_faces:Dictionary={}
static func human_face_mesh(feminine:bool,weathered:bool)->ArrayMesh:
	var k:=str(feminine)+":"+str(weathered)
	if _anatomy_faces.has(k):return _anatomy_faces[k]
	var source:Mesh=preload("res://assets/character-head-hm08.obj")
	var arr:=source.surface_get_arrays(0)
	var pts:PackedVector3Array=arr[Mesh.ARRAY_VERTEX]
	var colors:=PackedColorArray()
	for i in range(pts.size()):
		var p:Vector3=pts[i]
		var front:=smoothstep(-.018,-.095,p.z)
		var lip:=exp(-pow((absf(p.x)/.034),4.0))*exp(-pow((p.y+.071)/.011,2.0))*front
		var cheek:=exp(-pow((absf(p.x)-.048)/.028,2.0)-pow((p.y+.038)/.031,2.0))*front
		var socket:=exp(-pow((absf(p.x)-.036)/.023,2.0)-pow((p.y-.006)/.018,2.0))*front
		var beard:=float(weathered)*smoothstep(-.015,-.115,p.y)*front
		var mottling:=.017*sin(p.x*190+p.y*73)*sin(p.z*210-p.y*90)
		colors.append(Color(1.0-mottling-.12*beard-.09*socket,.97+.5*mottling-.23*lip-.085*cheek-.17*beard-.12*socket,.94+mottling-.26*lip-.1*cheek-.14*beard-.15*socket,1))
		# Subtle shape differences keep the anatomical eyes and nose unchanged.
		if feminine:
			p.x*=1.0-.12*smoothstep(-.015,-.13,p.y)
		elif weathered:
			p.x*=1.0+.045*smoothstep(-.015,-.12,p.y)
		pts[i]=p
	arr[Mesh.ARRAY_VERTEX]=pts
	arr[Mesh.ARRAY_COLOR]=colors
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
	_anatomy_faces[k]=mesh
	return mesh

static func create_face(head:Node3D,skin_mat:StandardMaterial3D,hair:StandardMaterial3D,role:String,civilian:bool)->void:
	var feminine:=role in ["herbalist","merchant","resident2","frontier_captain","archivist"]
	var weathered:=role in ["smith","hunter","guide","ironwatch","resident3"]
	skin_mat.vertex_color_use_as_albedo=true
	skin_mat.roughness=.76
	skin_mat.metallic_specular=.28
	instance(head,human_face_mesh(feminine,weathered),skin_mat)
	# Anatomically positioned eyeballs based on original helper-eye coordinates;
	# eyelid surfaces are already integral to the head, not floating spheres.
	var eye:=material(Color("#d7cfc2"),.31)
	var iris:=material(Color("#5a7356") if feminine else Color("#67503b"),.42)
	var pupil:=material(Color("#161716"),.24)
	for side in [-1,1]:
		var ex:=float(side)*.0354
		sphere(head,.0158,Vector3(ex,.0051,-.0696),eye,Vector3(.99,1,1.04))
		sphere(head,.0068,Vector3(ex,.0051,-.0857),iris,Vector3(1,1,.20))
		sphere(head,.0035,Vector3(ex,.0051,-.087),pupil,Vector3(1,1,.20))
		# Eyebrow arches, tapered and slightly angled with distinct profiles.
		var brow:=sphere(head,.019,Vector3(ex,.029,-.094),hair,Vector3(1.25,.13,.20))
		brow.rotation.z=side*-.13
	if civilian:
		add_hair(head,hair,feminine or role=="herbalist",role.hash())
		if weathered:
			# Short, textured lower beard follows face/neck instead of a pointed goatee.
			character_profile(head,[[-.146,.014,.017,0,-.043],[-.13,.052,.045,0,-.045],[-.105,.073,.052,0,-.038],[-.088,.078,.052,0,-.031],[-.070,.064,.043,0,-.030]],hair,"hair",40)
			for x in [-.022,.022]:
				var moustache:=sphere(head,.022,Vector3(x,-.058,-.104),hair,Vector3(1.12,.18,.19))
				moustache.rotation.z=-x*7.0


static func palm_model(parent:Node3D,skin_mat:StandardMaterial3D,side:int)->void:
	character_profile(parent,[[-.080,.015,.017,0,-.005],[-.061,.027,.022,0,-.004],[-.028,.032,.025,0,0],[.008,.026,.023,0,0],[.023,.022,.021,0,0]],skin_mat,"",18)
	# Four fingers taper and curve towards the palm; thumb has a separate
	# diagonal placement. At gameplay distance their silhouettes read as hands.
	for i in range(4):
		var x:float=(float(i)-1.5)*.014
		var length:float=[.045,.054,.051,.041][i]
		character_profile(parent,[[-.071-length,.003,.003,x,-.016],[-.060-length,.0065,.007,x,-.014],[-.080,.0075,.0085,x,-.010],[-.061,.0075,.009,x,-.005]],skin_mat,"",10)
	var thumb:=pivot(parent,Vector3(-side*.027,-.033,-.006))
	thumb.rotation.z=-side*.52
	character_profile(thumb,[[-.063,.004,.004,0,-.007],[-.047,.008,.009,0,-.004],[-.022,.010,.011,0,0],[0,.007,.007,0,0]],skin_mat,"",12)

static func humanoid(parent: Node3D, style: String, tint: Color, steel_tex:Texture2D=null)->Dictionary:
	# Anatomy in a 1.8 m silhouette, 16 bones, continuous skinning around
	# elbows and knees. No mesh has a gap at these moving joints.
	var civilian:=style.begins_with("npc")
	var role:=style.trim_prefix("npc:")
	var feminine:=role in ["herbalist","merchant","resident2","frontier_captain","archivist"]
	var broad:=role in ["smith","hunter","ironwatch"] or not civilian
	var rig:=pivot(parent)
	rig.name="ArticulatedCharacter"
	var skeleton:=Skeleton3D.new()
	rig.add_child(skeleton)
	var bones:Dictionary={}
	bones.pelvis=add_joint(skeleton,"pelvis",-1,Vector3(0,.92,0))
	bones.torso=add_joint(skeleton,"torso",bones.pelvis,Vector3(0,.1,0))
	bones.neck=add_joint(skeleton,"neck",bones.torso,Vector3(0,.52,0))
	bones.head=add_joint(skeleton,"head",bones.neck,Vector3(0,.115,0))
	bones.cape=add_joint(skeleton,"cape",bones.torso,Vector3(0,.40,.10))
	var shoulder:=.22 if broad else .202 if feminine else .211
	for side in ["left","right"]:
		var sign_value:=1 if side=="right" else -1
		bones[side+"_arm"]=add_joint(skeleton,side+"_arm",bones.torso,Vector3(sign_value*shoulder,.42,0))
		bones[side+"_forearm"]=add_joint(skeleton,side+"_forearm",bones[side+"_arm"],Vector3(sign_value*.024,-.28,.016))
		bones[side+"_hand"]=add_joint(skeleton,side+"_hand",bones[side+"_forearm"],Vector3(sign_value*.010,-.25,-.010))
		bones[side+"_leg"]=add_joint(skeleton,side+"_leg",bones.pelvis,Vector3(sign_value*.112,-.014,0))
		bones[side+"_shin"]=add_joint(skeleton,side+"_shin",bones[side+"_leg"],Vector3(sign_value*.010,-.398,-.020))
		bones[side+"_foot"]=add_joint(skeleton,side+"_foot",bones[side+"_shin"],Vector3(0,-.365,.020))
	var skin_resource:=skeleton.create_skin_from_rest_transforms()
	var leather_tex:Texture2D=preload("res://assets/material-leather-v1.webp")
	var cloth_tex:Texture2D=preload("res://assets/material-cloth-v1.webp")
	var cloth:=material(tint.lerp(Color("#392c26"),.12),.93,0,cloth_tex,Vector3(1.6,1.2,1))
	var trousers:=material(tint.darkened(.48).lerp(Color("#48403b"),.25),.94,0,cloth_tex)
	var boots:=material(Color("#49362a") if civilian else Color("#302b2a"),.85,0,leather_tex)
	var metal:=material(Color("#576070") if style=="shade" else Color("#5d4e75") if style=="lich" else Color("#8d7660") if style=="reaver" else Color("#777d83"),.48,.55,steel_tex)
	var gold:=material(Color("#ad8950"),.49,.55)
	var skin_colors:Array[Color]=[Color("#cba58c"),Color("#bd9477"),Color("#a77d60"),Color("#d0b09a"),Color("#be9784")]
	var skin_tone:Color=skin_colors[posmod(role.hash(),skin_colors.size())] if civilian else Color("#c4bcb0") if style=="skeleton" else Color("#887d6e")
	if role in ["smith","hunter","guide","resident3"]:skin_tone=skin_tone.darkened(.085)
	var skin_mat:=material(skin_tone,.91)
	var hair:=material(Color("#392920") if role=="smith" else Color("#67432d") if role=="herbalist" else Color("#876745") if role=="resident2" else Color("#262521") if role in ["frontier_captain","ironwatch","guide"] else Color("#3d2c25"),.96)
	var upper:=attachment(skeleton,"torso")
	var head:=attachment(skeleton,"head")
	# Body shape and folds are made in model/rest coordinates. Hip → narrow
	# waist → ribcage → shoulder slope → neck, with varied role proportions.
	var width:=1.08 if broad else .92 if feminine else 1.0
	var hip:=.225 if feminine else .207
	var lower:=.75 if role in ["herbalist","archivist","resident2"] or style=="lich" else .85
	var body_rows:Array=[
		[lower,.260,.164,0,.006],[lower+.022,.265,.165,0,.010],
		[.92,hip+.031,.153,0,.010],[1.025,.148*width,.113,0,.006],
		[1.105,.157*width,.112,0,.005],[1.20,.180*width,.129,0,-.006],
		[1.29,.194*width,.143 if feminine else .129,0,-.010],[1.37,.206*width,.128,0,.000],
		[1.41,.220*width,.109,0,.010],[1.445,.180*width,.094,0,.012],[1.47,.125,.090,0,.014],[1.49,.082,.070,0,.014],
		[1.512,.062,.060,0,.013],[1.520,.057,.056,0,.013]]
	weighted_profile(rig,skeleton,skin_resource,body_rows,cloth,chain_weights(body_rows,bones.torso,bones.pelvis,1.015,.12),"tunic",32)
	character_profile(head,[[-.180,.057,.058,0,.015],[-.13,.061,.061,0,.014],[-.095,.062,.059,0,.010]],skin_mat,"",16)
	create_face(head,skin_mat,hair,role,civilian)
	var collar:=material(tint.darkened(.37),.92,0,cloth_tex)
	character_profile(upper,[[.415,.112,.088,0,.013],[.448,.097,.076,0,.013],[.480,.071,.067,0,.014],[.508,.064,.063,0,.014],[.518,.063,.062,0,.014]],collar,"cloth",24)
	if civilian and role!="smith":
		var seam:=material(tint.darkened(.45),.98,0,cloth_tex)
		garb_panel(upper,[[.04,.012,-.136,0],[.17,.012,-.137,0],[.27,.011,-.150,0],[.39,.011,-.133,0],[.44,.010,-.103,0]],seam,6)
		for j in range(4):
			sphere(upper,.013,Vector3(0,.085+float(j)*.072,-.150),gold,Vector3(.85,1,.5))
	# A fitted belt and layered, curved collar (no detached rectangular slab).
	character_profile(upper,[[.005,.165*width,.121,0,.006],[.011,.172*width,.130,0,.006],[.040,.178*width,.132,0,.006],[.048,.173*width,.124,0,.006]],boots,"",24)
	var buckle:=pivot(upper,Vector3(0,.026,-.132))
	# Elliptical bronze buckle, with dark center and central tongue.
	character_profile(buckle,[[-.031,.038,.009,0,0],[-.023,.044,.010,0,0],[.025,.044,.010,0,0],[.032,.038,.009,0,0]],gold,"",20)
	sphere(buckle,.028,Vector3(0,0,-.011),boots,Vector3(1,.75,.22))
	cylinder(buckle,.005,.005,.054,Vector3(0,0,-.017),gold,Vector3(0,0,PI/2))
	for side in ["left","right"]:
		var sign_value:=1 if side=="right" else -1
		var sx:=float(sign_value)*shoulder
		var arm_rows:Array=[
			[.902,.032,.034,sx+sign_value*.034,.004],[.936,.041,.039,sx+sign_value*.034,.005],
			[1.015,.052,.061,sx+sign_value*.032,.005],[1.095,.055,.061,sx+sign_value*.025,.012],
			[1.145,.052,.058,sx+sign_value*.024,.016],[1.19,.058,.068,sx+sign_value*.020,.007],
			[1.27,.071,.074,sx+sign_value*.016,.006],[1.35,.074,.072,sx+sign_value*.010,.003],
			[1.39,.077,.071,sx+sign_value*.003,0],[1.418,.069,.065,sx-sign_value*.014,0],[1.438,.050,.050,sx-sign_value*.027,.006],[1.45,.013,.018,sx-sign_value*.038,.008]]
		weighted_profile(rig,skeleton,skin_resource,arm_rows,cloth,chain_weights(arm_rows,bones[side+"_arm"],bones[side+"_forearm"],1.16,.09),"cloth",22)
		var hand:=attachment(skeleton,side+"_hand")
		palm_model(hand,skin_mat,sign_value)
		var cuff:=attachment(skeleton,side+"_forearm")
		character_profile(cuff,[[-.249,.042,.043,sign_value*.010,-.010],[-.212,.049,.048,sign_value*.009,-.007],[-.190,.045,.044,sign_value*.009,-.005]],boots,"",18)
		var lx:=sign_value*.112
		var leg_rows:Array=[
			[.18,.042,.057,lx+sign_value*.010,.004],[.26,.056,.072,lx+sign_value*.010,.000],
			[.34,.070,.077,lx+sign_value*.010,.000],[.42,.064,.071,lx+sign_value*.010,-.012],
			[.50,.061,.074,lx+sign_value*.009,-.020],[.545,.075,.081,lx+sign_value*.008,-.017],
			[.62,.091,.092,lx+sign_value*.006,.006],[.76,.110,.100,lx+sign_value*.003,.014],
			[.85,.115,.105,lx,.012],[.92,.099,.087,lx*.96,0]]
		if feminine:
			for row in leg_rows:
				row[1]=float(row[1])*.90
		weighted_profile(rig,skeleton,skin_resource,leg_rows,trousers,chain_weights(leg_rows,bones[side+"_leg"],bones[side+"_shin"],.508,.10),"cloth",22)
		var foot:=attachment(skeleton,side+"_foot")
		character_profile(foot,[[-.132,.003,.010,0,-.051],[-.129,.068,.134,0,-.061],[-.105,.074,.142,0,-.062],[-.070,.074,.135,0,-.067],[-.025,.068,.097,0,-.030],[.025,.051,.064,0,.002],[.11,.050,.056,0,.004],[.173,.055,.061,0,.005],[.190,.053,.058,0,.006]],boots,"boot",24)
		# Boot sole and raised stitched welt following the actual boot profile.
		var sole:=material(Color("#292320"),.97)
		character_profile(foot,[[-.139,.004,.012,0,-.052],[-.137,.070,.136,0,-.062],[-.125,.074,.142,0,-.062],[-.118,.070,.137,0,-.062]],sole,"",22)
	# The hand attachment keeps hammers, swords and bottles in a flexing fist.
	var left_arm:=attachment(skeleton,"left_arm")
	var right_arm:=attachment(skeleton,"right_arm")
	var left_hand:=attachment(skeleton,"left_hand")
	var right_hand:=attachment(skeleton,"right_hand")
	var left_leg:=attachment(skeleton,"left_leg")
	var right_leg:=attachment(skeleton,"right_leg")
	if not civilian or role in ["guide","ironwatch","frontier_captain"]:
		# Fitted curved plate over textile, with rounded pauldrons and dipped
		# breastplate profile; shadows and material normals reveal contours.
		var plate:=material(metal.albedo_color,.44,.60,steel_tex)
		garb_panel(upper,[[-.058,.113,-.132,.004],[.02,.145,-.143,.006],[.17,.171,-.161,.006],[.28,.188,-.161,.008],[.39,.18,-.127,.004],[.44,.125,-.108,.003]],plate,20)
		for side in [-1,1]:
			var shoulder_node:=left_arm if side<0 else right_arm
			character_profile(shoulder_node,[[-.105,.055,.053,0,0],[-.069,.082,.080,0,0],[.014,.102,.094,0,0],[.065,.073,.079,0,0],[.09,.012,.014,0,0]],metal,"",22)
		for j in range(4):
			var y:=.02+float(j)*.095
			sphere(upper,.015,Vector3(0,y,-.169),gold)
	if style=="lich" or style=="shade" or role in ["herbalist","archivist","frontier_captain","guide","hunter"]:
		var cape:=attachment(skeleton,"cape")
		var lining:=material(tint.darkened(.27),.94,0,cloth_tex)
		garb_panel(cape,[[-.83,.24,.192,.025],[-.57,.243,.145,.032],[-.34,.224,.098,.024],[-.12,.218,.048,.015],[0,.18,.018,.012],[.055,.122,.010,.007]],lining,22)
	# Distinct professions and face silhouettes.
	if role=="smith":
		var apron:=material(Color("#75503a"),.89,0,leather_tex)
		garb_panel(upper,[[-.44,.214,-.208,.012],[-.18,.220,-.199,.015],[.01,.178,-.166,.010],[.22,.16,-.185,.008],[.39,.117,-.151,.005]],apron,18)
		for x in [-.099,.099]:
			cylinder(upper,.009,.009,.215,Vector3(x,.41,-.09),boots,Vector3(-.2,0,x*2.0))
		var hammer:=pivot(right_hand,Vector3(0,-.047,-.015))
		cylinder(hammer,.017,.021,.285,Vector3(0,.066,0),boots)
		var head_piece:=pivot(hammer,Vector3(0,.19,0))
		character_profile(head_piece,[[-.040,.04,.034,0,0],[-.03,.095,.044,0,0],[.03,.095,.044,0,0],[.04,.04,.034,0,0]],metal,"",18)
		rig.scale=Vector3(1.08,1.035,1.04)
	elif role in ["herbalist","archivist"]:
		rig.scale=Vector3(.96,.975,.98)
		# Cloth cowl with real curved rim; face remains unobstructed.
		var hood:=material(tint.darkened(.22),.93,0,cloth_tex)
		garb_panel(head,[[-.15,.095,.092,.013],[-.04,.119,.10,.01],[.093,.113,.099,.008],[.17,.064,.045,.005]],hood,18)
		var vial:=pivot(right_hand,Vector3(0,-.045,-.012))
		character_profile(vial,[[-.065,.003,.004,0,0],[-.05,.036,.036,0,0],[0,.041,.041,0,0],[.036,.025,.025,0,0],[.070,.018,.018,0,0]],glow(Color("#78ad84"),.25),"",18)
		cylinder(vial,.021,.021,.022,Vector3(0,.073,0),gold)
		for side in [-1,1]:
			character_profile(upper,[[-.195,.021,.016,side*.19,-.08],[-.157,.045,.036,side*.19,-.09],[-.105,.042,.031,side*.19,-.09],[-.079,.024,.021,side*.19,-.08]],boots,"",14)
	elif role in ["merchant","resident","resident2","resident3","settler"]:
		# Rolled rim cap, cloth mantle and tapered satchel; role skin/face
		# coloring deliberately differs even for nearby residents.
		var cap:=material(tint.darkened(.18),.95,0,cloth_tex)
		if role!="resident2":
			character_profile(head,[[.102,.106,.091,0,.011],[.112,.121,.113,0,.011],[.135,.117,.109,0,.013],[.167,.088,.084,0,.015],[.181,.037,.045,0,.017],[.185,.005,.006,0,.018]],cap,"cloth",24)
		var pouch:=pivot(upper,Vector3(.183,-.132,.035))
		character_profile(pouch,[[-.136,.025,.029,0,0],[-.109,.079,.047,0,0],[-.045,.083,.061,0,0],[.041,.059,.039,0,0],[.067,.048,.031,0,0]],boots,"",18)
		cylinder(pouch,.010,.010,.105,Vector3(0,.015,-.062),gold,Vector3(0,0,PI/2))
		garb_panel(upper,[[.06,.025,-.155,.0],[.20,.026,-.156,.0],[.37,.025,-.119,.0],[.49,.025,-.089,.0]],boots,6).rotation.z=-.49
	elif role in ["guide","ironwatch","frontier_captain"]:
		character_profile(head,[[.079,.105,.093,0,.013],[.105,.119,.110,0,.014],[.135,.110,.096,0,.014],[.167,.07,.07,0,.016],[.18,.006,.008,0,.017]],metal,"",24)
		var blade:=sword(right_hand,Vector3(0,-.047,-.06),false)
		blade.rotation.x=-1.42
	if not civilian:
		# More recognizable armored enemy styles, replacing body-shaped boxes.
		if style=="skeleton":
			for x in [-.040,.040]:
				sphere(head,.024,Vector3(x,.025,-.084),material(Color("#292724"),.93),Vector3(1,.64,.34))
				sphere(head,.013,Vector3(x,.024,-.091),glow(Color("#9fc9d3"),1.15))
			for j in range(8):
				var x:float=(float(j)-3.5)*.013
				sphere(head,.009,Vector3(x,-.088,-.092),material(Color("#dcd1b5"),.92),Vector3(.7,1.15,.6))
		else:
			character_profile(head,[[.03,.107,.099,0,.009],[.085,.121,.112,0,.012],[.135,.102,.100,0,.013],[.165,.078,.068,0,.013],[.19,.006,.009,0,.014]],metal,"",24)
			for x in [-.045,.045]:
				sphere(head,.018,Vector3(x,.029,-.094),glow(Color("#e8a767") if style=="boss" else Color("#d6a5ff") if style=="lich" else Color("#e88e73"),1.8))
		if style=="lich":
			var staff:=pivot(right_hand,Vector3(0,-.046,-.036))
			cylinder(staff,.025,.031,1.20,Vector3(0,.50,0),metal)
			character_profile(staff,[[1.04,.028,.028,0,0],[1.10,.077,.077,0,0],[1.18,.045,.045,0,0]],gold,"",18)
			sphere(staff,.085,Vector3(0,1.21,0),glow(Color("#d8a2ff"),2.0))
		elif style=="reaver":
			var axe:=pivot(right_hand,Vector3(0,-.047,-.04))
			cylinder(axe,.022,.028,.90,Vector3(0,.31,0),boots)
			character_profile(axe,[[.59,.032,.029,0,0],[.64,.225,.035,.15,0],[.78,.27,.04,.16,0],[.85,.10,.028,.08,0]],metal,"",20)
			axe.rotation.x=-1.10
		else:
			var blade:=sword(right_hand,Vector3(0,-.047,-.06),style in ["boss","shade"])
			blade.rotation.x=-1.42
			var shield:=pivot(left_hand,Vector3(0,.05,-.10))
			character_profile(shield,[[-.20,.003,.013,0,0],[-.12,.12,.021,0,0],[.04,.164,.027,0,0],[.19,.14,.023,0,0],[.21,.007,.009,0,0]],metal,"",24)
			sphere(shield,.055,Vector3(0,0,-.035),gold,Vector3(1,1,.50))
	if style in ["boss","lich","reaver"]:
		rig.scale=Vector3.ONE*1.28
		if style=="boss":
			for side in [-1,1]:
				cylinder(head,0,.049,.135,Vector3(side*.097,.166,0),gold,Vector3(0,0,-side*.37))
	for child in skeleton.get_children():
		if child is BoneAttachment3D:merge_character_props(child)
	var result:Dictionary={"rig":rig,"skeleton":skeleton,"bones":bones,"left_arm":left_arm,"right_arm":right_arm,"left_leg":left_leg,"right_leg":right_leg,"left_hand":left_hand,"right_hand":right_hand}
	return result

static func merge_character_props(node:Node3D)->void:
	for child in node.get_children():
		if child is Node3D and not child is MeshInstance3D:
			merge_character_props(child)
	merge_visuals(node)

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
			var vertex_colors:Variant=surface[Mesh.ARRAY_COLOR]
			var indices:Variant=surface[Mesh.ARRAY_INDEX]
			var count:int=indices.size() if indices!=null and indices.size()>0 else vertices.size()
			for i in range(count):
				var index:int=indices[i] if indices!=null and indices.size()>0 else i
				st.set_normal((piece.transform.basis.inverse().transposed()*normals[index]).normalized())
				st.set_uv(uv[index] if uv!=null and uv.size()>index else Vector2.ZERO)
				if mat is StandardMaterial3D and mat.vertex_color_use_as_albedo:
					st.set_color(vertex_colors[index] if vertex_colors!=null and vertex_colors.size()>index else Color.WHITE)
				st.add_vertex(piece.transform*vertices[index])
		if mat is StandardMaterial3D and mat.normal_enabled:st.generate_tangents()
		st.index()
		instance(parent,st.commit(),mat)
		for piece in pieces:piece.free()
