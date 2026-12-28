class_name ExpeditionObsidianDragon
extends RefCounted
## Original scaled reptilian geometry, independently hinged membrane wings,
## articulated tail and jaw, silhouette ridges, luminous eyes.
const DETAILED_DRAGON:PackedScene=preload("res://assets/fauna/dragon.glb")
static func tube(parent:Node3D,points:Array[Vector3],radii:Array[Vector2],mat:Material,radial:int=12)->MeshInstance3D:
	var closed_points:=points.duplicate()
	var closed_radii:=radii.duplicate()
	closed_points.push_front(points[0]-(points[1]-points[0]).normalized()*.035)
	closed_radii.push_front(Vector2(.005,.005))
	closed_points.append(points[-1]+(points[-1]-points[-2]).normalized()*.035)
	closed_radii.append(Vector2(.005,.005))
	return MeshFactory.instance(parent,ExpeditionCreatureArt.ring_mesh(closed_points,closed_radii,radial,"dragon"),mat)

static func membrane(parent:Node3D,side:float,leather:Material,bone:Material)->void:
	var v0:=Vector3.ZERO
	var v1:=Vector3(.66*side,.5,-.35)
	var v2:=Vector3(1.50*side,.43,.12)
	var v3:=Vector3(1.34*side,-.13,.77)
	var v4:=Vector3(.76*side,-.27,.63)
	var v5:=Vector3(.20*side,-.18,.36)
	var points:Array[Vector3]=[v0,v1,v2,v3,v4,v5]
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(1,points.size()-1):
		for p in [v0,points[i],points[i+1]]:
			st.set_normal(Vector3.UP);st.add_vertex(p)
	MeshFactory.instance(parent,st.commit(),leather)
	for pair in [[v0,v1],[v1,v2],[v1,v3],[v0,v4],[v0,v5]]:
		tube(parent,[pair[0],pair[1]],[Vector2(.065,.065),Vector2(.017,.017)],bone,8)

static func build(root:Node3D)->Dictionary:
	var scale_mat:=MeshFactory.material(Color("#384751"),.72,.23,preload("res://assets/material-stone-v1.webp"))
	var horn:=MeshFactory.material(Color("#b1a19b"),.76,.14)
	var plate:=MeshFactory.material(Color("#697282"),.68,.22)
	var leather:=MeshFactory.material(Color("#76525e"),.92)
	leather.cull_mode=BaseMaterial3D.CULL_DISABLED
	var pupil:=MeshFactory.glow(Color("#ffb75d"),1.0)
	var body:=MeshFactory.pivot(root,Vector3(0,1.0,0))
	tube(body,[Vector3(0,0,.81),Vector3(0,0,.40),Vector3(0,.08,-.13),Vector3(0,.28,-.48),Vector3(0,.29,-.65)],
		[Vector2(.38,.34),Vector2(.55,.48),Vector2(.49,.53),Vector2(.40,.43),Vector2(.13,.21)],scale_mat,18)
	var neck:=MeshFactory.pivot(body,Vector3(0,.14,-.38))
	tube(neck,[Vector3.ZERO,Vector3(0,.36,-.16),Vector3(0,.69,-.32),Vector3(0,.94,-.44)],
		[Vector2(.35,.38),Vector2(.29,.30),Vector2(.23,.26),Vector2(.26,.26)],scale_mat)
	var skull:=MeshFactory.pivot(neck,Vector3(0,.94,-.44))
	tube(skull,[Vector3(0,.01,.24),Vector3(0,.07,0),Vector3(0,.04,-.31),Vector3(0,-.04,-.54)],
		[Vector2(.24,.22),Vector2(.33,.25),Vector2(.28,.16),Vector2(.13,.11)],scale_mat,14)
	var jaw:=MeshFactory.pivot(skull,Vector3(0,-.13,.07))
	tube(jaw,[Vector3(0,0,.12),Vector3(0,-.06,-.30),Vector3(0,-.026,-.56)],
		[Vector2(.23,.085),Vector2(.22,.072),Vector2(.08,.03)],plate,10)
	for side in [-1,1]:
		MeshFactory.sphere(skull,.065,Vector3(side*.259,.10,-.14),pupil,Vector3(.66,.59,1.18))
		MeshFactory.sphere(skull,.022,Vector3(side*.305,.10,-.15),MeshFactory.material(Color("#241e21"),.34),Vector3(.30,1.28,.76))
		# Heavy bony eyebrow and dark nostril turn the round eye into a predatory slit.
		tube(skull,[Vector3(side*.18,.21,-.28),Vector3(side*.30,.16,-.13),Vector3(side*.25,.19,.04)],[Vector2(.048,.045),Vector2(.068,.056),Vector2(.041,.045)],plate,10)
		MeshFactory.sphere(skull,.032,Vector3(side*.11,.015,-.465),MeshFactory.material(Color("#171a20"),.9),Vector3(.88,.52,1.1))
		tube(skull,[Vector3(side*.20,.10,.13),Vector3(side*.36,.38,.26),Vector3(side*.40,.54,.39)],
			[Vector2(.11,.12),Vector2(.07,.08),Vector2(.008,.008)],horn)
		for i in range(4):
			MeshFactory.cylinder(jaw,.012,.046,.10,Vector3(side*.17,.025,-.13-i*.10),horn)
	for i in range(5):
		MeshFactory.cylinder(neck,.005,.105,.23,Vector3(0,.18+i*.16,.16-i*.04),plate,Vector3(1.0,0,0))
	var tail:=MeshFactory.pivot(body,Vector3(0,-.01,.60))
	tube(tail,[Vector3.ZERO,Vector3(0,-.18,.50),Vector3(0,-.28,1.05),Vector3(.14,-.12,1.59),Vector3(.32,.08,1.98)],
		[Vector2(.32,.29),Vector2(.23,.20),Vector2(.17,.14),Vector2(.095,.092),Vector2(.007,.007)],scale_mat)
	for i in range(7):
		var z:=.69-i*.2
		MeshFactory.cylinder(body,.005,.135,.27,Vector3(0,.47+sin(float(i)*.45)*.13,z),plate,Vector3(-.25,0,0))
	var wings:Array[Node3D]=[]
	var legs:Array[Node3D]=[]
	for side in [-1,1]:
		var wing:=MeshFactory.pivot(body,Vector3(side*.42,.29,-.08));wings.append(wing)
		membrane(wing,float(side),leather,plate)
		for rear in [false,true]:
			var leg:=MeshFactory.pivot(body,Vector3(side*.36,-.03,.47 if rear else -.39))
			legs.append(leg)
			tube(leg,[Vector3.ZERO,Vector3(side*.20,-.36,.10 if rear else -.08),Vector3(side*.10,-.69,.13),Vector3(side*.14,-.86,-.05)],
				[Vector2(.21,.25),Vector2(.18,.17),Vector2(.12,.13),Vector2(.17,.10)],scale_mat)
			for i in range(3):
				var toe:=Vector3(side*.14+(i-1)*.12,-.86,-.16)
				MeshFactory.sphere(leg,.08,toe,plate,Vector3(.75,.68,1.5))
				MeshFactory.cylinder(leg,.006,.052,.15,toe+Vector3(0,0,-.12),horn,Vector3(-PI/2,0,0))
	var out:Dictionary={"body":body,"neck":neck,"skull":skull,"jaw":jaw,"tail":tail,"wings":wings,"legs":legs}
	var asset:Node3D=DETAILED_DRAGON.instantiate()
	root.add_child(asset)
	asset.name="DetailedObsidianDragon"
	var sk:=asset.find_children("*","Skeleton3D",true,false)[0] as Skeleton3D
	var mesh:=asset.find_children("*","MeshInstance3D",true,false)[0] as MeshInstance3D
	mesh.custom_aabb=mesh.get_aabb().grow(.7)
	if mesh.skin!=null and sk.get_bone_count()==14:
		for old_mesh in body.find_children("*","MeshInstance3D",true,false):old_mesh.hide()
		var joints:Dictionary={}
		for i in range(sk.get_bone_count()):joints[sk.get_bone_name(i)]=i
		out.detail={"root":asset,"skeleton":sk,"mesh":mesh,"bones":joints}
	else:asset.queue_free()
	return out

static func pose(r:Dictionary,t:float,motion:float=0,attack:float=0)->void:
	r.body.position.y=1+.026*sin(t*2.7)
	r.neck.rotation.x=.06*sin(t*1.6)+attack*.18
	r.jaw.rotation.x=.06+.06*sin(t*2.0)+attack*.42
	r.tail.rotation.y=.20*sin(t*1.7)
	for i in range(r.wings.size()):
		var side:float=-1.0 if i==0 else 1.0
		r.wings[i].rotation.z=side*(.20+.12*sin(t*2.4)+attack*.24)
		r.wings[i].rotation.y=side*(.48+.09*sin(t*1.5))
	for i in range(r.legs.size()):
		r.legs[i].rotation.x=motion*.20*sin(t*5.4+i*PI*.5)

	# Continuous skinned PBR model: flank breathing, shoulder/wings,
	# flexible tail and staggered legs, attacking neck/head and claws.
	var detail:Dictionary=r.get("detail",{})
	if detail.is_empty():return
	var sk:Skeleton3D=detail.skeleton
	var b:Dictionary=detail.bones
	var intensity:=clampf(motion,0,1.0)
	var pos:Vector3=sk.get_bone_rest(b.body).origin
	sk.set_bone_pose_position(b.body,pos+Vector3(0,.018*sin(t*2.7),-.06*attack))
	ExpeditionFaunaArt.rot(sk,b.body,0,0,.022*intensity*sin(t*5.4))
	ExpeditionFaunaArt.rot(sk,b.neck,.07*sin(t*1.6)+.19*attack)
	ExpeditionFaunaArt.rot(sk,b.head,.045*sin(t*2.0)+.16*attack,.055*sin(t*1.2))
	ExpeditionFaunaArt.rot(sk,b.tail,.045*sin(t*1.8),.13*sin(t*1.7))
	ExpeditionFaunaArt.rot(sk,b.tail_tip,0,.12*sin(t*1.7-.5))
	ExpeditionFaunaArt.rot(sk,b.tail_end,.07*sin(t*1.6-1.0),.09*sin(t*1.7-1.0))
	for side in [-1,1]:
		var suffix: String="_left" if side<0 else "_right"
		var wave:=sin(t*2.4)
		ExpeditionFaunaArt.rot(sk,b["wing"+suffix],.055*wave,-side*.06*attack,side*(.10*wave+.15*attack))
		ExpeditionFaunaArt.rot(sk,b["wing"+suffix+"_tip"],.035*sin(t*2.4-.7),0,side*(.09*sin(t*2.4-.6)+.10*attack))
		ExpeditionFaunaArt.rot(sk,b["arm"+suffix],-.22*attack+side*.12*intensity*sin(t*5.4))
		ExpeditionFaunaArt.rot(sk,b["leg"+suffix],side*.19*intensity*sin(t*5.4))
	sk.force_update_all_bone_transforms()
