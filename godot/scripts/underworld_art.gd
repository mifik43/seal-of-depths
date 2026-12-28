class_name ExpeditionUnderworldArt
extends RefCounted
## Original subterranean enemies: the royal nether guard is a weighted
## armored character; the magma colossus is a massive jointed basalt titan.
## Lava seams, worn chiselled plates and weapons are true 3D geometry.
const Art=preload("res://scripts/creature_art.gd")
const Rock=preload("res://scripts/night_creature_art.gd")
const STEEL=preload("res://assets/material-steel-v1.webp")
static var mats:Dictionary={}

static func pbr(key:String,texture_key:String,tint:Color)->StandardMaterial3D:
	if not mats.has(key):
		var m:=ExpeditionRealMaterials.material(texture_key,tint)
		m.vertex_color_use_as_albedo=true
		m.cull_mode=BaseMaterial3D.CULL_DISABLED
		mats[key]=m
	return mats[key]

static func glow_mat(key:String,color:Color,intensity:float)->StandardMaterial3D:
	if not mats.has(key):
		var m:=MeshFactory.glow(color,intensity)
		m.cull_mode=BaseMaterial3D.CULL_DISABLED
		mats[key]=m
	return mats[key]

static func solid_mat(key:String,color:Color,rough:float,metal:float=0.0)->StandardMaterial3D:
	if not mats.has(key):
		var m:=MeshFactory.material(color,rough,metal,STEEL if metal>0 else null)
		m.vertex_color_use_as_albedo=true;m.cull_mode=BaseMaterial3D.CULL_DISABLED
		mats[key]=m
	return mats[key]

static func loft(parent:Node3D,key:String,sections:Array,material:Material,rough:float=.02,radial:int=16,subdiv:int=3)->MeshInstance3D:
	return Rock.loft(parent,"under_"+key,sections,material,"stone" if rough>0 else "plain",rough,radial,subdiv)

static func seam(parent:Node3D,key:String,points:Array,radii:Array,material:Material)->MeshInstance3D:
	return Rock.branch(parent,"under_seam_"+key,points,radii,material,"plain",0.0,7)

static func guard(model:Node3D)->Dictionary:
	var body:=Art.pivot(model,Vector3.ZERO,"NetherRoyalGuard")
	var parts:=MeshFactory.humanoid(body,"guard",Color("#764f47"),STEEL)
	var armor:=solid_mat("guard_armor",Color("#636467"),.52,.62)
	var bronze:=solid_mat("guard_trim",Color("#b28a58"),.45,.65)
	var black:=solid_mat("guard_black",Color("#241f21"),.69)
	var glow:=glow_mat("guard_flame",Color("#e9a160"),.45)
	var helmet:=MeshFactory.attachment(parts.skeleton,"head")
	# Volumetric forged helmet with layered brow, narrow slit and cheek
	# armor. Original silhouette: raised bronze crown ridge and round dome.
	loft(helmet,"guard_helmet",[
		Vector4(-.07,.02,.065,.060),Vector4(-.025,.016,.133,.125),
		Vector4(.090,.017,.142,.144),Vector4(.17,.032,.119,.113),
		Vector4(.22,.047,.055,.049),Vector4(.24,.065,.005,.006)],armor,0,20,3)
	loft(helmet,"guard_visor",[
		Vector4(-.04,-.09,.025,.014),Vector4(.035,-.115,.107,.041),
		Vector4(.09,-.133,.127,.039),Vector4(.147,-.092,.014,.007)],black,0,18,3)
	MeshFactory.box(helmet,Vector3(.191,.024,.022),Vector3(0,.085,-.157),glow)
	loft(helmet,"guard_brow",[
		Vector4(.111,-.109,.011,.010),Vector4(.13,-.128,.128,.018),
		Vector4(.157,-.102,.125,.02),Vector4(.179,-.071,.009,.006)],bronze,0,18,2)
	seam(helmet,"guard_crown",[Vector3(0,.16,-.09),Vector3(0,.22,-.015),Vector3(0,.255,.075),Vector3(0,.235,.12)],[.017,.018,.016,.005],bronze)
	for side in [-1,1]:
		var shoulder:=MeshFactory.attachment(parts.skeleton,"left_arm" if side<0 else "right_arm")
		loft(shoulder,"guard_shoulder",[
			Vector4(-.14,.005,.035,.038),Vector4(-.08,.005,.13,.125),Vector4(.01,.0,.173,.154),
			Vector4(.085,.0,.14,.12),Vector4(.14,0,.013,.013)],armor,0,18,3)
		loft(shoulder,"guard_shoulder_band",[
			Vector4(-.14,0,.027,.035),Vector4(-.108,0,.104,.109),
			Vector4(-.085,0,.143,.134),Vector4(-.061,0,.065,.067)],bronze,0,16,2)
		var lower:=MeshFactory.attachment(parts.skeleton,"left_forearm" if side<0 else "right_forearm")
		loft(lower,"guard_bracer",[
			Vector4(.01,0,.063,.071),Vector4(-.07,0,.078,.073),Vector4(-.19,0,.066,.071),Vector4(-.23,0,.045,.049)],armor,0,14,2)
	var chest:=MeshFactory.attachment(parts.skeleton,"torso")
	loft(chest,"guard_body_armor",[
		Vector4(.025,-.005,.047,.06),Vector4(.095,-.025,.177,.14),Vector4(.235,-.03,.22,.16),
		Vector4(.40,-.01,.209,.15),Vector4(.47,.02,.053,.05)],armor,0,24,3)
	seam(chest,"guard_chest_rib",[
		Vector3(0,.065,-.127),Vector3(0,.22,-.191),Vector3(0,.35,-.181),Vector3(0,.41,-.112)],[.022,.028,.026,.008],bronze)
	var weapon:=MeshFactory.attachment(parts.skeleton,"right_hand")
	# Original two-edged cleaver/halberd: genuine forged mesh profiles.
	MeshFactory.sword(weapon,Vector3(0,-.045,0),true,"deep_edge")
	var grip:=MeshFactory.attachment(parts.skeleton,"left_forearm")
	var shield:=Art.pivot(grip,Vector3(-.055,-.12,-.055),"BasaltShield")
	shield.rotation.x=PI/2
	MeshFactory.cylinder(shield,.31,.36,.078,Vector3.ZERO,bronze)
	MeshFactory.cylinder(shield,.282,.31,.075,Vector3(0,-.06,0),armor)
	MeshFactory.sphere(shield,.088,Vector3(0,-.107,0),black,Vector3(1,.35,1))
	# Abstract three-ridge insignia for the treaty-era royal guard.
	for i in range(3):
		var a:=float(i)*TAU/3+.2
		MeshFactory.box(shield,Vector3(.04,.018,.23),Vector3(cos(a)*.12,-.108,sin(a)*.12),bronze,Vector3(0,-a+PI/2,0))
	MeshFactory.merge_visuals(shield)
	return {"kind":"nether_guard","body":body,"parts":parts}

static func armor_cracks(parent:Node3D,prefix:String,glow:Material,front:float,height:float,width:float)->void:
	# Two winding fissures lie in seams between the irregular plates,
	# emitting warm light from below, not a painted flat sprite.
	seam(parent,prefix+"_a",[Vector3(-width*.33,height*.13,front*.65),Vector3(-width*.18,height*.37,front),Vector3(-width*.37,height*.65,front*.98),Vector3(-width*.20,height*.90,front*.70)],[.012,.025,.020,.008],glow)
	seam(parent,prefix+"_b",[Vector3(-width*.18,height*.37,front),Vector3(width*.10,height*.49,front*1.03),Vector3(width*.28,height*.56,front*.73)],[.020,.016,.005],glow)

static func colossus(model:Node3D)->Dictionary:
	var basalt:=pbr("colossus_basalt","slate",Color("#aca29b"))
	var dark:=pbr("colossus_dark","wall",Color("#7e6660"))
	var iron:=solid_mat("colossus_iron",Color("#625149"),.65,.32)
	var ember:=glow_mat("colossus_magma",Color("#fa8a39"),1.0)
	var core:=glow_mat("colossus_core",Color("#ffc45a"),1.35)
	var body:=Art.pivot(model,Vector3.ZERO,"MagmaTitanBody")
	loft(body,"titan_torso",[
		Vector4(1.13,.14,.055,.055),Vector4(1.28,.10,.41,.35),Vector4(1.55,.09,.46,.39),
		Vector4(1.84,.045,.55,.44),Vector4(2.15,0,.76,.49),
		Vector4(2.48,.065,.82,.49),Vector4(2.67,.10,.55,.40),Vector4(2.78,.13,.22,.18),Vector4(2.84,.12,.028,.028)],basalt,.047,26,4)
	# Connected central torso with asymmetric stone plates broken around
	# the more luminous central fissures and recessed heart.
	loft(body,"titan_core",[
		Vector4(1.72,-.39,.025,.02),Vector4(1.89,-.455,.14,.075),Vector4(2.11,-.502,.19,.085),Vector4(2.36,-.45,.10,.066),Vector4(2.53,-.37,.018,.014)],core,0,16,3)
	for side in [-1,1]:
		var plate:=Art.pivot(body,Vector3(side*.37,2.13,-.28),"SplitChestPlate")
		loft(plate,"titan_chest_armor",[
			Vector4(-.36,.06,.035,.04),Vector4(-.23,-.025,.20,.14),Vector4(.02,-.075,.28,.18),
			Vector4(.29,-.04,.28,.14),Vector4(.43,.025,.135,.10),Vector4(.49,.04,.025,.03)],dark,.038,18,3)
		plate.rotation.z=side*-.13
		seam(body,"chest_crack_"+str(side),[
			Vector3(side*.17,1.58,-.34),Vector3(side*.13,1.81,-.405),Vector3(side*.25,1.94,-.465),Vector3(side*.21,2.28,-.48),Vector3(side*.14,2.55,-.40)],
			[.009,.025,.023,.021,.005],ember)
		seam(body,"rib_crack_"+str(side),[
			Vector3(side*.21,2.28,-.48),Vector3(side*.37,2.37,-.47),Vector3(side*.57,2.36,-.36)],[.02,.016,.005],ember)
	loft(body,"titan_belly_plate",[
		Vector4(1.27,-.23,.035,.03),Vector4(1.44,-.31,.26,.11),Vector4(1.61,-.36,.28,.105),Vector4(1.75,-.29,.025,.03)],dark,.025,16,3)
	var head:=Art.pivot(body,Vector3(0,2.69,-.22),"JaggedMagmaMask")
	loft(head,"titan_head",[
		Vector4(-.18,-.034,.055,.05),Vector4(-.08,-.09,.225,.17),
		Vector4(.095,-.07,.29,.225),Vector4(.27,-.01,.27,.19),Vector4(.44,.07,.17,.12),Vector4(.49,.12,.027,.025)],basalt,.046,22,3)
	loft(head,"titan_face_mask",[
		Vector4(-.12,-.20,.04,.05),Vector4(-.02,-.24,.17,.09),
		Vector4(.13,-.25,.25,.085),Vector4(.25,-.16,.19,.075),Vector4(.34,-.08,.033,.03)],dark,.026,20,3)
	for side in [-1,1]:
		var socket:=Art.pivot(head,Vector3(side*.13,.13,-.275),"MoltenEye")
		socket.rotation.z=side*-.22
		loft(socket,"titan_eye_socket",[Vector4(0,.012,.02,.02),Vector4(0,0,.082,.043),Vector4(0,-.03,.065,.03)],iron,.01,12,2)
		loft(socket,"titan_eye",[Vector4(0,-.017,.017,.01),Vector4(0,-.040,.054,.023),Vector4(0,-.05,.014,.007)],core,0,12,2)
		seam(head,"mask_split_"+str(side),[
			Vector3(side*.05,-.09,-.245),Vector3(side*.10,.015,-.296),Vector3(side*.065,.11,-.30),Vector3(side*.085,.23,-.245)],[.008,.015,.013,.005],ember)
	var arms:Array[Dictionary]=[]
	var legs:Array[Dictionary]=[]
	for side in [-1,1]:
		var shoulder:=Art.pivot(body,Vector3(side*.70,2.42,.022),"TitanShoulder")
		loft(shoulder,"titan_upper_arm",[
			Vector4(.19,.035,.07,.08),Vector4(.055,.0,.31,.31),Vector4(-.18,0,.29,.29),
			Vector4(-.45,.0,.22,.22),Vector4(-.70,0,.16,.17),Vector4(-.79,0,.065,.068)],basalt,.045,20,3)
		armor_cracks(shoulder,"upper_arm_"+str(side),ember,-.26,-.72,.44)
		var elbow:=Art.pivot(shoulder,Vector3(0,-.73,0),"TitanElbow")
		loft(elbow,"titan_forearm",[
			Vector4(.07,0,.105,.10),Vector4(-.04,0,.21,.23),Vector4(-.27,-.025,.29,.24),
			Vector4(-.50,-.02,.245,.21),Vector4(-.77,0,.15,.13),Vector4(-.82,0,.06,.05)],dark,.041,20,3)
		armor_cracks(elbow,"forearm_"+str(side),ember,-.24,-.76,.42)
		var fist:=Art.pivot(elbow,Vector3(0,-.77,0),"TitanFist")
		loft(fist,"titan_hand",[
			Vector4(.05,0,.095,.09),Vector4(-.07,0,.179,.17),Vector4(-.24,-.03,.21,.15),Vector4(-.32,-.02,.09,.069)],basalt,.032,18,3)
		var fingers:Array[Node3D]=[]
		for i in range(3):
			var finger:=Art.pivot(fist,Vector3((i-1)*.112,-.24,-.02),"BasaltDigit")
			loft(finger,"titan_digit",[
				Vector4(.07,.015,.04,.047),Vector4(0,0,.064,.067),Vector4(-.14,-.035,.059,.052),
				Vector4(-.20,-.085,.044,.04),Vector4(-.24,-.12,.01,.012)],dark,.012,10,2)
			fingers.append(finger)
		var upper:=Art.pivot(body,Vector3(side*.35,1.35,.10),"TitanHip")
		loft(upper,"titan_thigh",[
			Vector4(.12,0,.09,.11),Vector4(.035,0,.24,.25),Vector4(-.23,-.025,.24,.24),
			Vector4(-.44,0,.186,.19),Vector4(-.64,0,.145,.16),Vector4(-.72,0,.055,.06)],basalt,.036,20,3)
		var lower:=Art.pivot(upper,Vector3(0,-.65,0),"TitanKnee")
		loft(lower,"titan_shin",[
			Vector4(.08,0,.11,.11),Vector4(-.055,0,.19,.18),Vector4(-.29,.025,.19,.17),
			Vector4(-.51,0,.145,.14),Vector4(-.61,0,.11,.10),Vector4(-.65,0,.05,.05)],dark,.035,18,3)
		armor_cracks(lower,"shin_"+str(side),ember,-.17,-.55,.33)
		var foot:=Art.pivot(lower,Vector3(0,-.62,0),"TitanFoot")
		loft(foot,"titan_foot",[
			Vector4(-.025,-.31,.025,.027),Vector4(-.04,-.26,.19,.075),Vector4(-.03,-.12,.23,.095),
			Vector4(.02,.07,.18,.11),Vector4(.02,.15,.028,.034)],basalt,.032,18,3)
		for i in range(3):
			var toe:=Art.pivot(foot,Vector3((i-1)*.113,-.03,-.17),"StoneToe")
			loft(toe,"titan_toe",[Vector4(0,.02,.042,.04),Vector4(-.01,-.095,.055,.053),Vector4(-.024,-.16,.019,.018)],dark,.018,10,2)
		arms.append({"upper":shoulder,"lower":elbow,"hand":fist,"fingers":fingers,"side":side})
		legs.append({"upper":upper,"lower":lower,"paw":foot,"side":side})
	MeshFactory.merge_visuals(body)
	return {"kind":"magma_colossus","body":body,"head":head,"arms":arms,"legs":legs}

static func build(model:Node3D,id:String)->Dictionary:
	var rig:=guard(model) if id=="nether_guard" else colossus(model) if id=="magma_colossus" else {}
	if not rig.is_empty():pose(rig,0,0,false,0,0)
	return rig

static func pose(rig:Dictionary,time:float,motion:float,_hot:bool,attack:float,gait_phase:float)->void:
	if rig.is_empty():return
	var movement:=clampf(motion,0,1)
	var hit:=clampf(attack,0,1)
	if rig.kind=="nether_guard":
		MeshFactory.walk_pose(rig.parts,gait_phase,.44*movement)
		MeshFactory.joint(rig.parts,"right_arm",-.12-1.42*hit)
		MeshFactory.joint(rig.parts,"left_arm",-.25-.55*hit)
		MeshFactory.joint(rig.parts,"head",.045*sin(time*1.6))
		return
	var body:Node3D=rig.body
	body.position.y=.019*sin(time*2.0)+.034*movement*sin(gait_phase*2)-.075*hit
	body.rotation.x=.055+.24*hit
	body.rotation.z=.026*movement*sin(gait_phase)
	rig.head.rotation.x=.035*sin(time*2.0)-.16*hit
	rig.head.rotation.y=.055*sin(time*.95)*(1-movement)
	for arm in rig.arms:
		var side:float=arm.side
		var p:=gait_phase+(PI if side>0 else 0.0)
		arm.upper.rotation.z=side*(.14+.09*hit)
		arm.upper.rotation.x=.18+sin(p)*.28*movement+hit*(1.15 if side>0 else .86)
		arm.lower.rotation.x=.18+.13*absf(sin(p))*movement+.54*hit
		arm.hand.rotation.x=-.13+.44*hit
		for i in range(arm.fingers.size()):arm.fingers[i].rotation.x=.045*sin(time*2.3+i)+.62*hit
	for leg in rig.legs:
		var p:=gait_phase+(PI if leg.side<0 else 0.0)
		leg.upper.rotation.x=.075+sin(p)*.24*movement
		leg.lower.rotation.x=-.13-maxf(0,sin(p))*.41*movement
		leg.paw.rotation.x=-leg.upper.rotation.x-leg.lower.rotation.x
