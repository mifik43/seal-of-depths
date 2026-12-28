class_name ExpeditionSmallCreatureArt
extends RefCounted
## Low-poly but anatomical shared meshes. Decorative rigs have no physics or
## reward hooks, and use tapered silhouettes instead of overlapping spheres.
const Art=preload("res://scripts/creature_art.gd")

static func path(parent:Node3D,key:String,points:Array,radii:Array,mat:Material,radial:int=8,mode:String="plain")->MeshInstance3D:
	if not Art.meshes.has(key):
		var centers:Array[Vector3]=[]
		var rads:Array[Vector2]=[]
		for p in points:centers.append(p)
		for r in radii:rads.append(Vector2(r,r))
		Art.meshes[key]=Art.ring_mesh(centers,rads,radial,mode)
	return Art.mesh_node(parent,Art.meshes[key],mat,key)

static func loft(parent:Node3D,key:String,sections:Array,mode:String,mat:Material,radial:int=12,subdiv:int=2)->MeshInstance3D:
	return Art.loft(parent,key,sections,mode,mat,radial,subdiv)

static func rodent(root:Node3D,kind:String)->Dictionary:
	var hare:=kind=="hare"
	var mouse:=kind=="mouse"
	var coat:=kind+"_coat"
	var fur:=Art.surface("rodent_fur",Color.WHITE,.91,true)
	var skin:=Art.surface("rodent_skin",Color("#98746a"),.85)
	var inner:=Art.surface("rodent_inner",Color("#bf9685"),.92)
	var nose:=Art.surface("rodent_nose",Color("#392c29"),.55)
	var black:=Art.surface("rodent_eye",Color("#211b18"),.26)
	var whisker:=Art.surface("rodent_whisker",Color("#a99b88"),.68)
	var body:=Art.pivot(root,Vector3.ZERO,"Body")
	var torso:=loft(body,kind+"_torso",[
		Vector4(.38,-.47,.02,.025),Vector4(.43,-.33,.16,.17),
		Vector4(.47,-.15,.20,.21),Vector4(.47,.08,.23,.22),
		Vector4(.45,.29,.26,.23),Vector4(.40,.44,.17,.16),
		Vector4(.35,.52,.008,.01)],coat,fur,16,3)
	if hare:
		torso.scale=Vector3(1.05,1.18,1.10)
	else:
		torso.position.y=-.065
	var head:=Art.pivot(body,Vector3(0,.43 if hare else .355,-.33 if hare else -.36),"Head")
	loft(head,kind+"_skull",[
		Vector4(-.05,-.36,.018,.025),Vector4(-.05,-.29,.062,.051),
		Vector4(-.015,-.19,.095,.086),Vector4(.015,-.08,.14,.12),
		Vector4(.035,.05,.16,.15),Vector4(.015,.16,.10,.10),
		Vector4(.015,.21,.012,.014)],coat,fur,14,3)
	loft(head,kind+"_nose",[
		Vector4(-.05,-.38,.004,.004),Vector4(-.05,-.365,.037,.023),
		Vector4(-.05,-.34,.04,.027),Vector4(-.055,-.316,.012,.01)],"plain",nose,10)
	if hare:head.scale=Vector3(1.04,1.13,.77)
	var ears:Array[Node3D]=[]
	for side in [-1,1]:
		var eye:=Art.pivot(head,Vector3(side*.119,.071,-.125),"Eye")
		eye.rotation.y=-side*.85
		var m:=SphereMesh.new();m.radius=.044 if mouse else .036;m.height=m.radius*2;m.radial_segments=10;m.rings=5
		var e:=Art.mesh_node(eye,m,black);e.scale=Vector3(.80,.88,.62)
		var ear:=Art.pivot(head,Vector3(side*.108,.125,.02),"Ear")
		ear.rotation.z=-side*.28
		ear.rotation.x=.12
		var height:=.49 if hare else .23 if mouse else .16
		var width:=.10 if hare else .115 if mouse else .083
		loft(ear,kind+"_ear",[
			Vector4(0,0,.043,.028),Vector4(height*.25,.005,width*.83,.036),
			Vector4(height*.57,.013,width,.027),Vector4(height*.87,.03,width*.60,.018),
			Vector4(height,.035,.005,.006)],coat,fur,12)
		loft(ear,kind+"_ear_inner",[
			Vector4(height*.13,-.028,.018,.004),Vector4(height*.38,-.024,width*.68,.007),
			Vector4(height*.73,-.011,width*.69,.006),Vector4(height*.93,.02,.004,.003)],"plain",inner,10)
		ears.append(ear)
		# Fine whiskers curve forward out of the tapering snout.
		for i in range(3):
			path(head,kind+"_whisker_%s_%s"%[side,i],[
				Vector3(side*.063,-.035+i*.023,-.235),
				Vector3(side*.16,-.037+i*.034,-.25),
				Vector3(side*(.23+float(i)*.022),-.06+i*.052,-.275+float(i)*.027)],
				[.0034,.0028,.001],whisker,5)
	MeshFactory.merge_visuals(head)
	var legs:Array[Dictionary]=[]
	for side in [-1,1]:
		for i in range(2):
			var hind:=i==1
			var hip:=Art.pivot(body,Vector3(side*(.151 if hind else .107),.31 if hind else .29,.31 if hind else -.24),"HindHip" if hind else "ForeShoulder")
			var knee:=Art.pivot(hip,Vector3(side*.018,-.13,-.06 if hind else .025),"Knee")
			loft(hip,kind+("_hind" if hind else "_fore"),[
				Vector4(.11,.015,.07,.065),Vector4(.035,0,.14 if hind and hare else .11 if hind else .068,.132 if hind and hare else .105 if hind else .065),
				Vector4(-.08,-.03,.095 if hind else .045,.076 if hind else .047),
				Vector4(-.15,-.06 if hind else .025,.040,.038)],coat,fur,12)
			loft(knee,kind+"_shin",[
				Vector4(.050,0,.044,.042),Vector4(-.055,.035,.035,.034),
				Vector4(-.12,.025,.023,.024)],coat,fur,10)
			var paw:=Art.pivot(knee,Vector3(0,-.12,.025),"Paw")
			var foot_len:=.14 if hare and hind else .09
			loft(paw,kind+("_hind_paw" if hind else "_fore_paw"),[
				Vector4(-.025,-foot_len,.004,.006),Vector4(-.023,-foot_len*.70,.042,.026),
				Vector4(-.012,0,.038,.03),Vector4(0,.039,.013,.012)],"plain",fur if hare else skin,11)
			for j in range(3):
				path(paw,kind+"_toe_%d_%d"%[i,j],[
					Vector3((j-1)*.025,-.03,-foot_len*.65),Vector3((j-1)*.025,-.035,-foot_len*.99),Vector3((j-1)*.025,-.040,-foot_len*1.07)],[.008,.006,.003],skin if not hare else fur,6)
			MeshFactory.merge_visuals(paw)
			legs.append({"hip":hip,"knee":knee,"paw":paw,"hind":hind,"side":side})
	var tail:=Art.pivot(body,Vector3(0,.35 if hare else .31,.46),"Tail")
	var tail_joints:Array[Node3D]=[]
	if hare:
		loft(tail,"hare_tail",[Vector4(0,0,.04,.04),Vector4(.055,.105,.118,.10),Vector4(.12,.19,.08,.07),Vector4(.14,.25,.006,.006)],coat,fur)
	else:
		var parent:=tail
		for i in range(6):
			var len_segment:=.13 if mouse else .15
			var a:=.032-float(i)*.0043
			path(parent,kind+"_tail_"+str(i),[Vector3.ZERO,Vector3(0,-.018,len_segment*.5),Vector3(0,-.024,len_segment)],[a,a*.95,maxf(.003,a-.0043)],skin,10)
			var joint:=Art.pivot(parent,Vector3(0,-.024,len_segment),"TailJoint")
			tail_joints.append(joint);parent=joint
	return {"kind":kind,"body":body,"head":head,"ears":ears,"legs":legs,"tail":tail,"tail_joints":tail_joints}

static func roach(root:Node3D)->Dictionary:
	var body:=Art.pivot(root,Vector3.ZERO,"Body")
	var chitin:=Art.surface("roach_shell_mat",Color.WHITE,.44)
	var dark:=Art.surface("roach_joints",Color("#322015"),.48)
	var copper:=Art.surface("roach_wings",Color("#8b4e29"),.47)
	var leg_shell:=Art.surface("roach_leg_shell",Color("#673a21"),.46)
	var eye_mat:=Art.surface("roach_eye",Color("#1a1310"),.30)
	loft(body,"roach_abdomen",[
		Vector4(.10,-.27,.005,.008),Vector4(.115,-.16,.11,.08),Vector4(.13,.01,.17,.095),
		Vector4(.12,.21,.17,.08),Vector4(.10,.36,.13,.057),Vector4(.08,.47,.005,.006)],"roach_shell",chitin,16,3)
	# Overlapping thin wing covers; actual centre seam and etched radial venation.
	for side in [-1,1]:
		var cover:=Art.pivot(body,Vector3(side*.075,.02,.025),"WingCover")
		loft(cover,"roach_cover",[
			Vector4(.145,-.20,.005,.004),Vector4(.166,-.08,.077,.037),
			Vector4(.168,.10,.087,.031),Vector4(.137,.27,.078,.025),Vector4(.086,.435,.008,.004)],"roach_shell",chitin,12,3)
		for i in range(3):
			path(cover,"roach_vein_%d_%d"%[side,i],[
				Vector3(-side*.045,.192,-.068+i*.06),Vector3(side*.025,.197,.09+i*.049),Vector3(side*.058,.170,.20+i*.05)],[.003,.0025,.001],copper,5)
		MeshFactory.merge_visuals(cover)
	loft(body,"roach_pronotum",[Vector4(.094,-.29,.045,.02),Vector4(.15,-.245,.124,.05),Vector4(.163,-.15,.15,.058),Vector4(.147,-.058,.09,.028),Vector4(.12,.03,.004,.005)],"roach_shell",chitin,14,2)
	var head:=Art.pivot(body,Vector3(0,.095,-.30),"Head")
	loft(head,"roach_head",[Vector4(-.02,-.16,.005,.004),Vector4(0,-.10,.063,.045),Vector4(.015,-.045,.082,.054),Vector4(.015,.035,.05,.038)],"plain",dark,12)
	var antennae:Array[Node3D]=[]
	var legs:Array[Dictionary]=[]
	for side in [-1,1]:
		var eye:=Art.pivot(head,Vector3(side*.052,.033,-.074),"Eye")
		loft(eye,"roach_eye", [Vector4(-.01,-.025,.008,.009),Vector4(0,0,.029,.031),Vector4(.005,.028,.012,.012)],"plain",eye_mat,8)
		var ant:=Art.pivot(head,Vector3(side*.035,.015,-.133),"Antenna")
		path(ant,"roach_antenna_"+str(side),[Vector3.ZERO,Vector3(side*.08,.05,-.13),Vector3(side*.16,.10,-.33),Vector3(side*.235,.07,-.56),Vector3(side*.27,.045,-.68)],[.012,.011,.008,.005,.0015],dark,7)
		antennae.append(ant)
		for i in range(3):
			var joint:=Art.pivot(body,Vector3(side*.105,.105,-.18+i*.18),"Coxa")
			var outward:=.17+float(i)*.035
			var z:=(-.15+float(i)*.18)
			var knee_pos:=Vector3(side*outward,.015,z)
			path(joint,"roach_femur_%d_%d"%[side,i],[Vector3.ZERO,knee_pos*.45,knee_pos],[.023,.031,.018],leg_shell,8)
			var knee:=Art.pivot(joint,knee_pos,"Knee")
			var tip:=Vector3(side*.12,-.11,z*.8)
			path(knee,"roach_tibia_%d_%d"%[side,i],[Vector3.ZERO,tip*.60,tip],[.014,.011,.006],dark,7)
			for q in range(3):
				var at:=tip*(.25+float(q)*.19)
				path(knee,"roach_spine_%d_%d_%d"%[side,i,q],[at,at+Vector3(side*.022,.006,.027)],[.005,.0013],dark,4)
			var foot:=Art.pivot(knee,tip,"Tarsus")
			path(foot,"roach_tarsus_%d_%d"%[side,i],[Vector3.ZERO,Vector3(side*.045,0,.028),Vector3(side*.09,0,.04)],[.006,.004,.001],dark,6)
			MeshFactory.merge_visuals(knee)
			legs.append({"hip":joint,"knee":knee,"paw":foot,"side":side,"index":i})
	MeshFactory.merge_visuals(body)
	return {"kind":"roach","body":body,"head":head,"antennae":antennae,"legs":legs}

static func pose(rig:Dictionary,time:float,phase:float,moving:bool)->void:
	var body:Node3D=rig.body
	var head:Node3D=rig.head
	var kind:String=rig.kind
	if kind=="roach":
		body.position.y=.006*sin(phase*2.0) if moving else .0
		for i in range(rig.legs.size()):
			var l:Dictionary=rig.legs[i]
			var gait:=phase*1.7+float(l.index%2)*PI+(PI if l.side>0 else 0.0)
			l.hip.rotation.y=(sin(gait)*.44 if moving else 0.0)
			l.hip.rotation.z=float(l.side)*(maxf(0,sin(gait))*.20 if moving else 0.0)
			l.knee.rotation.z=-float(l.side)*(maxf(0,sin(gait))*.26 if moving else 0.0)
		for i in range(2):
			var ant:Node3D=rig.antennae[i]
			ant.rotation.y=sin(time*4.6+float(i)*1.8)*.25
			ant.rotation.x=sin(time*3.4+float(i))*.13
		return
	var hare:=kind=="hare"
	var wave:=sin(phase)
	body.position.y=(maxf(0,wave)*.13 if hare else absf(wave)*.022) if moving else .008*sin(time*3.3)
	body.rotation.x=(.13*cos(phase) if hare else .035*cos(phase)) if moving else 0.0
	head.rotation.x=.07*sin(time*4.2)+(wave*.06 if moving else 0)
	head.rotation.y=sin(time*2.4)*(.07 if moving else .20)
	for i in range(rig.ears.size()):
		var ear:Node3D=rig.ears[i]
		ear.rotation.x=.12+sin(time*4.7+float(i)*1.8)*.09
	for l in rig.legs:
		var gait:=phase+(PI if (bool(l.hind)==(l.side>0) if not hare else bool(l.hind)) else 0.0)
		l.hip.rotation.x=sin(gait)*(.68 if hare else .40) if moving else 0.0
		l.knee.rotation.x=-maxf(0,sin(gait))*.80 if moving else 0.0
		l.paw.rotation.x=-l.hip.rotation.x-l.knee.rotation.x
	rig.tail.rotation.y=sin(time*3.4)*.20
	for i in range(rig.tail_joints.size()):
		var joint:Node3D=rig.tail_joints[i]
		joint.rotation.y=sin(time*5.0-float(i)*.48)*.14
