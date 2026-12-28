class_name ExpeditionSkyrealmArt
extends RefCounted
## Original celestial sentinel and giant raptor. The eagle has a real
## upper/outer wing hinge, layered feather vanes, hooked bill, claws and
## movable tail. Both silhouettes are volumetric and shaded, not sprites.
const Art=preload("res://scripts/creature_art.gd")
const STEEL=preload("res://assets/material-steel-v1.webp")
static var feathers:Dictionary={}

static func mat(id:String,color:Color,rough:float=.84,fur:bool=false)->StandardMaterial3D:
	return Art.surface("sky_"+id,color,rough,fur)

static func loft(parent:Node3D,key:String,sections:Array,material:Material,radial:int=14,subdiv:int=3)->MeshInstance3D:
	return Art.loft(parent,"sky_"+key,sections,"plain",material,radial,subdiv)

static func tube(parent:Node3D,key:String,points:Array,radii:Array,material:Material)->MeshInstance3D:
	var mesh_key:="sky_"+key
	if not Art.meshes.has(mesh_key):
		var centers:Array[Vector3]=[]
		var rads:Array[Vector2]=[]
		for p in points:centers.append(p)
		for r in radii:rads.append(Vector2(r,r))
		Art.meshes[mesh_key]=Art.ring_mesh(centers,rads,10,"plain")
	return Art.mesh_node(parent,Art.meshes[mesh_key],material,mesh_key)

static func feather_mesh(key:String,length:float,width:float)->ArrayMesh:
	if feathers.has(key):return feathers[key]
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rows:Array=[]
	for i in range(7):
		var t:=float(i)/6.0
		var span:=width*(.13+.87*pow(sin(PI*t),.65))*(1.0-.33*t)
		if i==6:span=.003
		var a:=Vector3(-span*.52,-.014*sin(t*PI),-length*t)
		var b:=Vector3(0,.026*sin(t*PI),-length*t)
		var c:=Vector3(span*.48,-.012*sin(t*PI),-length*t)
		rows.append([a,b,c])
	for i in range(6):
		for j in range(2):
			for idx in [[i,j],[i+1,j],[i,j+1],[i,j+1],[i+1,j],[i+1,j+1]]:
				var k:int=idx[0]
				var v:Vector3=rows[k][idx[1]]
				st.set_normal(Vector3.UP)
				st.set_uv(Vector2(float(idx[1])*.5,float(k)/6))
				var col:=Color("#c1b5a1").lerp(Color("#60594e"),smoothstep(.38,1.0,float(k)/6))
				if idx[1]==1:col=col.lightened(.14)
				st.set_color(col.srgb_to_linear());st.add_vertex(v)
	st.index()
	var mesh:=st.commit();feathers[key]=mesh
	return mesh

static func feather(parent:Node3D,key:String,base:Vector3,tip:Vector3,width:float,material:Material)->MeshInstance3D:
	var vector:=tip-base
	var mesh:=feather_mesh(key,vector.length(),width)
	var n:=Art.mesh_node(parent,mesh,material,key)
	n.position=base
	n.basis=Basis.looking_at(vector.normalized(),Vector3.UP)
	return n

static func wing(body:Node3D,side:float,dark:Material,cover:Material,feather_mat:Material)->Dictionary:
	var shoulder:=Art.pivot(body,Vector3(side*.26,.83,-.20),"WingShoulder")
	tube(shoulder,"wing_leading_"+str(side),[
		Vector3.ZERO,Vector3(side*.28,.016,-.12),Vector3(side*.57,.040,-.12),Vector3(side*.86,.016,-.012)],
		[.14,.135,.10,.045],dark)
	var outer:=Art.pivot(shoulder,Vector3(side*.81,.017,-.015),"WingWrist")
	tube(outer,"wing_outer_"+str(side),[
		Vector3.ZERO,Vector3(side*.27,0,-.045),Vector3(side*.56,-.01,-.02),Vector3(side*.69,-.02,.04)],
		[.075,.064,.035,.005],dark)
	# Secondary feathers extend backward along the proximal wing. Leading
	# coverts overlap them; the wrist carries the primary flight fan.
	for i in range(7):
		var x:=float(i)*.12
		var base:=Vector3(side*x,-.025,-.024+sin(i*.46)*.035)
		var tip:=base+Vector3(side*(.10+i*.025),-.032,.53-i*.016)
		feather(shoulder,"secondary_"+str(side)+"_"+str(i),base,tip,.20,feather_mat)
		feather(shoulder,"cover_"+str(side)+"_"+str(i),base+Vector3(0,.046,-.06),tip.lerp(base,.46)+Vector3(0,.045,-.06),.16,cover)
	for i in range(8):
		var frac:=float(i)/7
		var base:=Vector3(side*frac*.62,-.017,0)
		var tip:=Vector3(side*(.35+frac*.70),-.06+.012*i,.55-frac*.25)
		feather(outer,"primary_"+str(side)+"_"+str(i),base,tip,.175-frac*.030,feather_mat)
		if i<6:feather(outer,"primary_cover_"+str(side)+"_"+str(i),base+Vector3(0,.03,0),tip.lerp(base,.48)+Vector3(0,.04,0),.13,cover)
	MeshFactory.merge_visuals(shoulder);MeshFactory.merge_visuals(outer)
	return {"shoulder":shoulder,"outer":outer,"side":side}

static func eagle(model:Node3D)->Dictionary:
	var dark:=mat("eagle_dark",Color("#544d49"),.89,true)
	var breast:=mat("eagle_breast",Color("#bfb5a2"),.91,true)
	var head_mat:=mat("eagle_head",Color("#9a907f"),.86,true)
	var beak:=mat("eagle_bill",Color("#bd9953"),.60)
	var claws:=mat("eagle_claw",Color("#393730"),.63)
	var iris:=mat("eagle_eye",Color("#d49d4b"),.34)
	var pupil:=mat("eagle_pupil",Color("#181513"),.23)
	var primary:=mat("eagle_primary",Color("#87837e"),.83)
	var covert:=mat("eagle_covert",Color("#796859"),.86)
	primary.cull_mode=BaseMaterial3D.CULL_DISABLED;covert.cull_mode=BaseMaterial3D.CULL_DISABLED
	var body:=Art.pivot(model,Vector3.ZERO,"RaptorBody")
	loft(body,"eagle_torso",[
		Vector4(1.02,-.52,.012,.014),Vector4(.95,-.39,.18,.23),Vector4(.84,-.19,.31,.36),
		Vector4(.77,.10,.29,.30),Vector4(.72,.36,.19,.20),Vector4(.68,.56,.11,.14),Vector4(.65,.66,.01,.01)],dark,24,4)
	loft(body,"eagle_chest",[
		Vector4(.99,-.48,.016,.02),Vector4(.82,-.44,.17,.13),Vector4(.65,-.31,.235,.16),
		Vector4(.58,-.06,.22,.123),Vector4(.58,.16,.13,.08),Vector4(.59,.34,.012,.016)],breast,20,3)
	var head:=Art.pivot(body,Vector3(0,1.17,-.37),"RaptorHead")
	loft(head,"eagle_head",[
		Vector4(-.05,-.27,.01,.012),Vector4(.0,-.23,.135,.13),Vector4(.065,-.11,.195,.19),
		Vector4(.065,.07,.19,.18),Vector4(-.01,.20,.14,.12),Vector4(-.17,.23,.06,.055),Vector4(-.22,.19,.007,.007)],head_mat,20,4)
	loft(head,"eagle_beak",[
		Vector4(-.13,-.45,.006,.007),Vector4(-.065,-.422,.038,.051),
		Vector4(.004,-.369,.086,.084),Vector4(.020,-.275,.114,.09),Vector4(-.005,-.186,.057,.061)],beak,16,3)
	var jaw:=Art.pivot(head,Vector3(0,-.10,-.18),"LowerBill")
	loft(jaw,"eagle_lower_bill",[
		Vector4(-.025,-.20,.005,.006),Vector4(-.03,-.14,.045,.023),Vector4(-.018,-.055,.084,.045),Vector4(.015,.05,.01,.012)],beak,14,2)
	for side in [-1,1]:
		var root:=Art.pivot(head,Vector3(side*.166,.067,-.12),"RaptorEye")
		root.rotation.y=-side*.93
		loft(root,"eagle_eye_rim",[
			Vector4(0,.022,.005,.006),Vector4(0,.004,.064,.054),Vector4(0,-.033,.048,.042)],dark,14,2)
		loft(root,"eagle_iris",[
			Vector4(0,-.015,.01,.01),Vector4(0,-.036,.039,.037),Vector4(0,-.051,.012,.012)],iris,14,2)
		loft(root,"eagle_pupil",[
			Vector4(0,-.045,.008,.008),Vector4(0,-.058,.019,.023),Vector4(0,-.067,.003,.003)],pupil,10,2)
		# Swept brow creates the keen raptor eye silhouette.
		tube(head,"eagle_brow_"+str(side),[
			Vector3(side*.07,.125,-.205),Vector3(side*.175,.121,-.15),Vector3(side*.19,.095,-.024)],[.046,.048,.006],head_mat)
	var tail:=Art.pivot(body,Vector3(0,.665,.56),"TailFan")
	for i in range(7):
		var x:=float(i-3)
		feather(tail,"tail_"+str(i),Vector3(x*.033,0,.0),Vector3(x*.113,-.06,.64+(.10-absf(x)*.027)),.17,primary)
	MeshFactory.merge_visuals(tail)
	var wings:Array[Dictionary]=[]
	var feet:Array[Dictionary]=[]
	for side in [-1,1]:
		wings.append(wing(body,float(side),dark,covert,primary))
		var thigh:=Art.pivot(body,Vector3(side*.15,.50,.07),"TalonHip")
		loft(thigh,"eagle_thigh",[
			Vector4(.13,0,.042,.044),Vector4(.07,0,.112,.10),Vector4(-.08,.015,.096,.083),Vector4(-.23,-.025,.046,.048)],dark,14,3)
		var shin:=Art.pivot(thigh,Vector3(0,-.21,.015),"TalonShin")
		tube(shin,"eagle_shin",[
			Vector3.ZERO,Vector3(0,-.12,.025),Vector3(0,-.22,-.04),Vector3(0,-.255,-.06)],[.043,.038,.029,.045],beak)
		var foot:=Art.pivot(shin,Vector3(0,-.255,-.06),"GraspingFoot")
		for i in range(3):
			var x:=float(i-1)
			tube(foot,"eagle_toe_"+str(i),[
				Vector3(x*.029,0,0),Vector3(x*.081,-.010,-.10),Vector3(x*.094,-.01,-.19)],[.032,.024,.016],beak)
			tube(foot,"eagle_talon_"+str(i),[
				Vector3(x*.094,-.01,-.18),Vector3(x*.101,-.025,-.25),Vector3(x*.104,-.055,-.29)],[.019,.011,.003],claws)
		tube(foot,"eagle_hind_toe",[Vector3.ZERO,Vector3(0,-.016,.12),Vector3(0,-.041,.19)],[.033,.023,.003],claws)
		MeshFactory.merge_visuals(foot)
		feet.append({"thigh":thigh,"shin":shin,"foot":foot,"side":side})
	return {"kind":"storm_eagle","body":body,"head":head,"jaw":jaw,"wings":wings,"tail":tail,"feet":feet}

static func guard(model:Node3D)->Dictionary:
	var body:=Art.pivot(model,Vector3.ZERO,"CelestialSentinel")
	var parts:=MeshFactory.humanoid(body,"guard",Color("#6f9cae"),STEEL)
	var silver:=MeshFactory.material(Color("#c5d6d8"),.42,.72,STEEL)
	var gold:=MeshFactory.material(Color("#c0a76a"),.43,.68,STEEL)
	var cyan:=MeshFactory.glow(Color("#91d8f6"),.65)
	var face:=MeshFactory.material(Color("#3a5361"),.56,.36)
	var helmet:=MeshFactory.attachment(parts.skeleton,"head")
	# Layered engraved forehead and cheek guards leave a dark visor slit.
	loft(helmet,"sentinel_helmet",[
		Vector4(-.08,.015,.065,.060),Vector4(-.025,.014,.13,.12),Vector4(.07,.012,.139,.137),
		Vector4(.17,.025,.113,.11),Vector4(.225,.053,.055,.046),Vector4(.245,.061,.008,.008)],silver,18,3)
	loft(helmet,"sentinel_visor",[
		Vector4(.04,-.10,.035,.016),Vector4(.065,-.128,.104,.019),
		Vector4(.103,-.126,.113,.023),Vector4(.142,-.088,.017,.007)],face,16,3)
	MeshFactory.box(helmet,Vector3(.171,.021,.022),Vector3(0,.085,-.147),cyan)
	for side in [-1,1]:
		var root:=MeshFactory.attachment(parts.skeleton,"left_arm" if side<0 else "right_arm")
		loft(root,"sentinel_pauldron",[
			Vector4(-.13,0,.04,.05),Vector4(-.09,0,.121,.121),Vector4(.025,0,.155,.14),
			Vector4(.09,0,.10,.09),Vector4(.14,0,.01,.01)],silver,18,3)
		loft(root,"sentinel_pauldron_trim",[
			Vector4(-.13,0,.036,.05),Vector4(-.09,0,.13,.134),Vector4(-.065,0,.13,.133),Vector4(-.034,0,.01,.01)],gold,16,2)
	var chest:=MeshFactory.attachment(parts.skeleton,"torso")
	loft(chest,"sentinel_breastplate",[
		Vector4(.02,-.025,.056,.055),Vector4(.10,-.035,.188,.13),Vector4(.27,-.035,.226,.155),
		Vector4(.41,-.009,.187,.134),Vector4(.47,.02,.055,.052)],silver,24,3)
	MeshFactory.sphere(chest,.070,Vector3(0,.26,-.176),cyan,Vector3(1,.95,.43))
	var weapon:=MeshFactory.attachment(parts.skeleton,"right_hand")
	MeshFactory.sword(weapon,Vector3(0,-.055,0),true,"warden_blade")
	var shield_pivot:=MeshFactory.attachment(parts.skeleton,"left_forearm")
	var shield:=Art.pivot(shield_pivot,Vector3(-.06,-.12,-.05),"StarShield")
	shield.rotation.x=PI/2
	MeshFactory.cylinder(shield,.32,.37,.09,Vector3.ZERO,gold)
	MeshFactory.cylinder(shield,.29,.31,.075,Vector3(0,-.065,0),silver)
	MeshFactory.sphere(shield,.091,Vector3(0,-.10,0),cyan,Vector3(1,.35,1))
	# Embossed six-point compass, simple vector volumes not a borrowed logo.
	for i in range(6):
		var a:=float(i)*TAU/6
		MeshFactory.box(shield,Vector3(.045,.018,.26),Vector3(cos(a)*.11,-.109,sin(a)*.11),gold,Vector3(0,-a+PI/2,0))
	MeshFactory.merge_visuals(shield)
	return {"kind":"cloud_guard","body":body,"parts":parts}

static func build(model:Node3D,id:String)->Dictionary:
	var rig:=eagle(model) if id=="storm_eagle" else guard(model) if id=="cloud_guard" else {}
	if not rig.is_empty():pose(rig,0,0,false,0,0)
	return rig

static func pose(rig:Dictionary,time:float,motion:float,hot:bool,attack:float,gait_phase:float)->void:
	if rig.is_empty():return
	var movement:=clampf(motion,0,1)
	var hit:=clampf(attack,0,1)
	if rig.kind=="cloud_guard":
		MeshFactory.walk_pose(rig.parts,gait_phase,.45*movement)
		MeshFactory.joint(rig.parts,"right_arm",-.12-1.42*hit)
		MeshFactory.joint(rig.parts,"left_arm",-.21-.46*hit)
		MeshFactory.joint(rig.parts,"head",.045*sin(time*1.6))
		return
	var body:Node3D=rig.body
	body.position.y=.018*sin(time*2.7)+movement*.09+hit*.17
	body.rotation.x=.07*sin(gait_phase)*movement+.18*hit
	rig.head.rotation.x=.04*sin(time*2)+.18*hit
	rig.head.rotation.y=.10*sin(time*1.6)*(1-movement)
	rig.jaw.rotation.x=.02-.54*hit
	rig.tail.rotation.x=.05*sin(time*2.3)+.20*movement
	rig.tail.rotation.y=.10*sin(gait_phase)*movement
	for i in range(rig.wings.size()):
		var wing_part:Dictionary=rig.wings[i]
		var side:float=wing_part.side
		var flap:=sin(time*7.4)*(.12+.26*movement+.32*hit)
		wing_part.shoulder.rotation.z=side*(flap-.18*(1-movement)*(1-hit))
		wing_part.shoulder.rotation.y=-side*(.66*(1-movement)*(1-hit)+.12)
		wing_part.outer.rotation.z=side*(.18*cos(time*7.4)+.32*(1-movement)*(1-hit))
		wing_part.outer.rotation.y=-side*.27*(1-movement)*(1-hit)
	for i in range(rig.feet.size()):
		var foot:Dictionary=rig.feet[i]
		var p:=gait_phase+float(i)*PI
		foot.thigh.rotation.x=sin(p)*.28*movement+.34*hit
		foot.shin.rotation.x=-maxf(0,sin(p))*.48*movement-.52*hit
		foot.foot.rotation.x=-foot.thigh.rotation.x-foot.shin.rotation.x
