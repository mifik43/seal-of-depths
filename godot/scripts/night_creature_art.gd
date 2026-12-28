class_name ExpeditionNightCreatureArt
extends RefCounted
## Original folklore-inspired monsters. The moss warden is a weathered
## woodland earth spirit (no deer skull or antlers); the midnight beast is
## an elongated nocturnal burrowing predator. No third-party character design.
const Art=preload("res://scripts/creature_art.gd")
const TIMBER=preload("res://assets/material-timber-v1.webp")
const TIMBER_NORMAL=preload("res://assets/normal-timber.webp")
const STONE=preload("res://assets/material-stone-v1.webp")
const STONE_NORMAL=preload("res://assets/normal-stone.webp")
const LEATHER=preload("res://assets/material-leather-v1.webp")
const LEATHER_NORMAL=preload("res://assets/normal-leather.webp")
static var geometry:Dictionary={}

static func mat(id:String,color:Color,rough:float,tex:Texture2D=null,normal:Texture2D=null,emission:float=0.0,fur:bool=false)->StandardMaterial3D:
	var m:=Art.surface("night_"+id,color,rough,fur,emission)
	if tex!=null:
		m.albedo_texture=tex
		m.normal_enabled=true
		m.normal_texture=normal
		m.normal_scale=.78
	return m

static func texture_mesh(key:String,centers:Array[Vector3],rads:Array[Vector2],sides:int,rough:float,pattern:String)->ArrayMesh:
	if geometry.has(key):return geometry[key]
	var raw:=Art.ring_mesh(centers,rads,sides,"plain")
	var arr:Array=raw.surface_get_arrays(0)
	var vertices:PackedVector3Array=arr[Mesh.ARRAY_VERTEX]
	var normals:PackedVector3Array=arr[Mesh.ARRAY_NORMAL]
	var colors:=PackedColorArray()
	for i in range(centers.size()):
		var t:=float(i)/float(centers.size()-1)
		for j in range(sides+1):
			var k:=i*(sides+1)+j
			var a:=TAU*float(j%sides)/float(sides)
			# Continuous irregular bark flutes and asymmetrical contours.
			# Disturb only the radial surface, not the skeleton.
			var ridge:=sin(a*5+t*16)*.59+sin(a*8-t*13)*.30+sin(a*13+t*26)*.11
			vertices[k]+=normals[k]*rough*ridge*sin(PI*t)
			var tone:=clampf(.78+ridge*.10+sin(a*3.0-t*7)*.09,.45,1.0)
			var c:=Color(tone,tone,tone)
			if pattern=="bark":c=Color("#b09a80").lerp(Color("#594b36"),absf(sin(a*4.0+t*.9))*.52)
			elif pattern=="stone":c=Color("#8f9580").lerp(Color("#464b39"),.45+ridge*.35)
			elif pattern=="moss":c=Color("#8e9b5b").lerp(Color("#34442b"),.45+ridge*.35)
			elif pattern=="predator":
				var dorsal:float=(sin(a)+1.0)*.5
				c=Color("#716b61").lerp(Color("#44484a"),smoothstep(.15,.55,dorsal))
				c=c.lerp(Color("#242b30"),smoothstep(.52,.98,dorsal))
				# Broken stripes along the shoulders and flanks.
				c=c.lerp(Color("#252a2d"),smoothstep(.72,.93,sin(t*TAU*4.1+sin(a*2.0)*1.1))*.39)
			elif pattern=="quill":c=Color("#554d44").lerp(Color("#24262a"),t)
			colors.append(Color(c.r*tone,c.g*tone,c.b*tone).srgb_to_linear())
	arr[Mesh.ARRAY_VERTEX]=vertices
	arr[Mesh.ARRAY_COLOR]=colors
	var mesh:=ArrayMesh.new();mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
	geometry[key]=mesh
	return mesh

static func loft(parent:Node3D,key:String,sections:Array,material:Material,pattern:String="plain",rough:float=0.0,sides:int=14,subdiv:int=3)->MeshInstance3D:
	var centers:Array[Vector3]=[]
	var radii:Array[Vector2]=[]
	for i in range(sections.size()-1):
		for step in range(subdiv):
			var v:Vector4=Art.catmull(sections[maxi(i-1,0)],sections[i],sections[i+1],sections[mini(sections.size()-1,i+2)],float(step)/float(subdiv))
			centers.append(Vector3(0,v.x,v.y));radii.append(Vector2(maxf(.003,v.z),maxf(.003,v.w)))
	var last:Vector4=sections.back()
	centers.append(Vector3(0,last.x,last.y));radii.append(Vector2(maxf(.003,last.z),maxf(.003,last.w)))
	return Art.mesh_node(parent,texture_mesh(key,centers,radii,sides,rough,pattern),material,key)

static func branch(parent:Node3D,key:String,points:Array,radii:Array,material:Material,pattern:String="bark",rough:float=.008,sides:int=9)->MeshInstance3D:
	var center:Array[Vector3]=[]
	var radius:Array[Vector2]=[]
	for p in points:center.append(p)
	for r in radii:radius.append(Vector2(r,r))
	return Art.mesh_node(parent,texture_mesh(key,center,radius,sides,rough,pattern),material,key)

static func eye(parent:Node3D,key:String,pos:Vector3,side:float,amber:Material,seam:Material)->void:
	var socket:=Art.pivot(parent,pos,"Eye")
	socket.rotation.y=-side*.39
	loft(socket,key+"_socket",[
		Vector4(0,.026,.004,.004),Vector4(0,0,.073,.043),
		Vector4(0,-.021,.067,.039),Vector4(0,-.037,.018,.015)],seam,"plain",0,10,2)
	loft(socket,key+"_iris",[
		Vector4(0,0,.010,.008),Vector4(0,-.024,.046,.026),
		Vector4(0,-.039,.014,.009)],amber,"plain",0,12,2)
	loft(socket,key+"_pupil",[
		Vector4(0,-.036,.007,.014),Vector4(0,-.048,.013,.024),
		Vector4(0,-.055,.005,.006)],seam,"plain",0,8,2)

static func warden(model:Node3D)->Dictionary:
	var bark:=mat("bark",Color("#aca188"),.91,TIMBER,TIMBER_NORMAL)
	var rock:=mat("stone",Color("#e0dfd0"),.91,STONE,STONE_NORMAL)
	var moss:=mat("moss",Color("#a8b47d"),.99,STONE,STONE_NORMAL)
	var root_mat:=mat("roots",Color("#887660"),.94,TIMBER,TIMBER_NORMAL)
	var dark:=mat("bark_cavity",Color("#171d17"),.96)
	var amber:=mat("bark_eye",Color("#d0b170"),.42,null,null,.58)
	var fungus:=mat("fungus",Color("#ceaa7d"),.85,LEATHER,LEATHER_NORMAL)
	var body:=Art.pivot(model,Vector3.ZERO,"LivingTrunk")
	loft(body,"warden_trunk",[
		Vector4(.94,.16,.03,.044),Vector4(1.06,.12,.27,.25),Vector4(1.24,.11,.345,.33),
		Vector4(1.49,.08,.42,.29),Vector4(1.74,.01,.535,.385),Vector4(1.92,.025,.59,.39),
		Vector4(2.07,.08,.45,.28),Vector4(2.17,.09,.19,.16),Vector4(2.25,.10,.018,.018)],bark,"bark",.035,24,4)
	# Rootlike chest ribs straddle a recessed vertical seam, rather than a skull.
	for side in [-1,1]:
		branch(body,"warden_rib_"+str(side),[
			Vector3(side*.40,1.98,-.21),Vector3(side*.37,1.76,-.34),
			Vector3(side*.25,1.59,-.34),Vector3(side*.11,1.46,-.22)], [.105,.092,.057,.006],root_mat,"bark",.015,12)
		branch(body,"warden_belly_"+str(side),[
			Vector3(side*.24,1.45,-.18),Vector3(side*.16,1.27,-.245),Vector3(side*.25,1.11,-.16)],[.079,.062,.007],root_mat)
	var head:=Art.pivot(body,Vector3(0,1.97,-.285),"StoneMask")
	loft(head,"warden_mask",[
		Vector4(-.18,-.015,.042,.038),Vector4(-.12,-.055,.17,.13),
		Vector4(.02,-.07,.215,.176),Vector4(.19,-.02,.245,.17),
		Vector4(.31,.03,.18,.124),Vector4(.38,.09,.025,.025)],rock,"stone",.028,20,3)
	# Flattened, ancient stone face with two recessed eyes and split brow.
	loft(head,"warden_face_split",[
		Vector4(-.10,-.16,.009,.006),Vector4(-.04,-.20,.029,.010),
		Vector4(.08,-.24,.023,.013),Vector4(.22,-.17,.008,.004)],dark,"plain",.004,10)
	for side in [-1,1]:
		eye(head,"warden_eye_"+str(side),Vector3(side*.12,.09,-.18),float(side),amber,dark)
		branch(head,"warden_brow_"+str(side),[
			Vector3(side*.036,.155,-.22),Vector3(side*.132,.195,-.205),Vector3(side*.222,.12,-.085)],[.042,.059,.006],rock,"stone",.012,10)
	# Scattered lichen and short mossy wood shoots; not deer antlers.
	for i in range(5):
		var side:=1.0 if i%2==0 else -1.0
		var sprout:=Art.pivot(body,Vector3(side*(.22+.055*i),2.02+.025*(i%3),.12+float(i%2)*.13),"MossTuft")
		loft(sprout,"warden_moss_"+str(i),[
			Vector4(-.085,0,.035,.035),Vector4(-.025,.01,.17,.12),
			Vector4(.09,.03,.14,.12),Vector4(.14+.02*i,.05,.066,.059),Vector4(.19+.02*i,.08,.005,.005)],moss,"moss",.031,14,2)
		sprout.rotation.z=side*-.36
	# Bracket mushrooms tucked against the old bark, no huge fantasy antlers.
	for i in range(3):
		var shelf:=Art.pivot(body,Vector3(.32+float(i)*.055,1.60+float(i)*.14,.20+float(i)*.045),"FungusShelf")
		loft(shelf,"warden_fungus_"+str(i),[
			Vector4(-.03,0,.006,.008),Vector4(-.025,.056,.11,.020),Vector4(0,.13,.145,.041),
			Vector4(.025,.20,.11,.021),Vector4(.032,.27,.005,.005)],fungus,"plain",.009,12,2)
		shelf.rotation.y=.72
	var arms:Array[Dictionary]=[]
	var legs:Array[Dictionary]=[]
	for side in [-1,1]:
		var shoulder:=Art.pivot(body,Vector3(side*.49,1.88,.045),"Shoulder")
		loft(shoulder,"warden_upper_arm",[
			Vector4(.10,.01,.08,.08),Vector4(.01,0,.235,.22),Vector4(-.21,0,.19,.18),
			Vector4(-.40,.01,.145,.15),Vector4(-.59,0,.116,.13),Vector4(-.66,0,.08,.08)],rock,"stone",.027,16,3)
		var elbow:=Art.pivot(shoulder,Vector3(0,-.61,0),"Elbow")
		loft(elbow,"warden_forearm",[
			Vector4(.055,0,.089,.092),Vector4(-.04,0,.149,.16),Vector4(-.24,.015,.183,.16),
			Vector4(-.43,-.01,.14,.12),Vector4(-.63,0,.095,.089),Vector4(-.68,0,.04,.05)],bark,"bark",.022,16,3)
		var wrist:=Art.pivot(elbow,Vector3(0,-.63,0),"RootHand")
		loft(wrist,"warden_hand",[
			Vector4(.06,0,.079,.077),Vector4(-.04,-.012,.133,.097),Vector4(-.13,-.028,.137,.081),Vector4(-.19,-.022,.052,.045)],root_mat,"bark",.015,14,2)
		var fingers:Array[Node3D]=[]
		for i in range(3):
			var finger:=Art.pivot(wrist,Vector3((i-1)*.075,-.15,-.02),"RootFinger")
			branch(finger,"warden_finger_"+str(i),[
				Vector3.ZERO,Vector3((i-1)*.012,-.11,-.02),
				Vector3((i-1)*.035,-.19,-.065),Vector3((i-1)*.026,-.23,-.145)],
				[.045,.037,.026,.003],root_mat,"bark",.009,9)
			fingers.append(finger)
		var upper:=Art.pivot(body,Vector3(side*.235,1.06,.12),"Hip")
		loft(upper,"warden_thigh",[
			Vector4(.10,.01,.067,.08),Vector4(0,0,.175,.18),Vector4(-.23,-.035,.151,.16),
			Vector4(-.44,0,.109,.115),Vector4(-.55,0,.065,.067)],rock,"stone",.020,16,3)
		var lower:=Art.pivot(upper,Vector3(0,-.51,0),"Knee")
		loft(lower,"warden_shin",[
			Vector4(.055,0,.075,.08),Vector4(-.03,.02,.138,.13),Vector4(-.24,.024,.105,.10),
			Vector4(-.44,0,.087,.09),Vector4(-.50,0,.06,.065)],bark,"bark",.021,14,3)
		var foot:=Art.pivot(lower,Vector3(0,-.48,0),"RootFoot")
		loft(foot,"warden_foot",[
			Vector4(-.028,-.22,.012,.014),Vector4(-.022,-.15,.137,.053),
			Vector4(-.016,-.05,.162,.067),Vector4(.02,.07,.111,.072),Vector4(.02,.12,.012,.01)],root_mat,"bark",.013,14,3)
		for i in range(3):
			branch(foot,"warden_toe_"+str(i),[
				Vector3((i-1)*.081,0,-.09),Vector3((i-1)*.12,-.018,-.22),Vector3((i-1)*.13,-.019,-.30)],
				[.058,.039,.004],root_mat,"bark",.010,9)
		arms.append({"upper":shoulder,"lower":elbow,"hand":wrist,"fingers":fingers,"side":side})
		legs.append({"upper":upper,"lower":lower,"paw":foot,"side":side})
		MeshFactory.merge_visuals(foot)
	MeshFactory.merge_visuals(body)
	return {"kind":"moss_warden","body":body,"head":head,"arms":arms,"legs":legs}

static func predator_leg(body:Node3D,side:float,fore:bool,fur:Material,claw:Material)->Dictionary:
	var y:=.81 if fore else .69
	var z:=-.57 if fore else .65
	var l1:=.425 if fore else .37
	var l2:=.39 if fore else .335
	var prefix:="night_fore" if fore else "night_hind"
	var upper:=Art.pivot(body,Vector3(side*(.245 if fore else .208),y,z),"Shoulder" if fore else "Haunch")
	var thickness:=.17 if fore else .15
	loft(upper,prefix+"_upper",[
		Vector4(.13,0,.055,.09),Vector4(.05,0,thickness,.21),Vector4(-l1*.3,0,thickness,.205),
		Vector4(-l1*.68,0,thickness*.7,.135),Vector4(-l1,0,.095,.095),Vector4(-l1-.065,0,.009,.013)],fur,"predator",.009,16,3)
	var lower:=Art.pivot(upper,Vector3(0,-l1,0),"Hock")
	loft(lower,prefix+"_lower",[
		Vector4(.075,0,.03,.031),Vector4(.025,0,.10,.105),Vector4(-l2*.35,0,.089,.091),
		Vector4(-l2*.78,0,.065,.071),Vector4(-l2,0,.087,.070),Vector4(-l2-.035,0,.007,.009)],fur,"predator",.006,14,3)
	var paw:=Art.pivot(lower,Vector3(0,-l2,0),"ClawedPaw")
	loft(paw,prefix+"_paw",[
		Vector4(-.02,-.22,.006,.007),Vector4(-.025,-.18,.117,.048),
		Vector4(-.026,-.075,.125,.071),Vector4(.018,.035,.09,.075),Vector4(.01,.08,.013,.02)],fur,"predator",.004,14,3)
	for i in range(3):
		branch(paw,prefix+"_claw_"+str(i),[
			Vector3((i-1)*.065,-.028,-.15),Vector3((i-1)*.066,-.027,-.224),Vector3((i-1)*.069,-.047,-.263)],
			[.026,.018,.003],claw,"plain",0,8)
	MeshFactory.merge_visuals(paw)
	return {"upper":upper,"lower":lower,"paw":paw,"fore":fore,"l1":l1,"l2":l2,"y":y,"side":side}

static func predator(model:Node3D)->Dictionary:
	var fur:=mat("beast_coat",Color.WHITE,.91,null,null,0.0,true)
	var leather:=mat("beast_nose",Color("#514841"),.58,LEATHER,LEATHER_NORMAL)
	var bone:=mat("beast_horn",Color("#b6ab8e"),.65)
	var dark:=mat("beast_lips",Color("#211d1e"),.70)
	var amber:=mat("beast_amber",Color("#d9ac72"),.44,null,null,.28)
	var body:=Art.pivot(model,Vector3.ZERO,"LongTorso")
	loft(body,"night_beast_body",[
		Vector4(.93,-.95,.016,.018),Vector4(.90,-.80,.24,.21),Vector4(.84,-.63,.37,.31),
		Vector4(.79,-.32,.35,.30),Vector4(.76,0,.28,.24),Vector4(.72,.30,.23,.22),
		Vector4(.72,.55,.29,.27),Vector4(.70,.77,.265,.22),Vector4(.69,.94,.13,.14),
		Vector4(.66,1.02,.006,.006)],fur,"predator",.017,24,4)
	var head:=Art.pivot(body,Vector3(0,.92,-.82),"HeavyHead")
	loft(head,"night_beast_skull",[
		Vector4(-.08,-.50,.009,.012),Vector4(-.065,-.45,.125,.07),
		Vector4(-.02,-.32,.165,.11),Vector4(.022,-.21,.245,.155),
		Vector4(.052,-.015,.265,.19),Vector4(.035,.14,.22,.163),Vector4(0,.27,.075,.08),Vector4(0,.32,.009,.012)],fur,"predator",.011,22,4)
	loft(head,"night_beast_nose",[
		Vector4(-.066,-.53,.014,.015),Vector4(-.062,-.51,.100,.053),
		Vector4(-.061,-.46,.126,.071),Vector4(-.06,-.42,.022,.024)],leather,"plain",.004,14,3)
	var jaw:=Art.pivot(head,Vector3(0,-.10,.01),"PowerfulJaw")
	loft(jaw,"night_beast_jaw",[
		Vector4(-.030,-.50,.006,.007),Vector4(-.05,-.45,.094,.041),
		Vector4(-.06,-.27,.155,.078),Vector4(-.022,-.08,.175,.097),Vector4(.015,.06,.115,.052),Vector4(.025,.14,.008,.01)],fur,"predator",.008,20,3)
	loft(jaw,"night_beast_lip",[
		Vector4(-.016,-.48,.022,.012),Vector4(-.013,-.40,.11,.014),Vector4(.007,-.21,.155,.018),Vector4(.025,-.07,.136,.021),Vector4(.028,.03,.008,.005)],dark,"plain",.002,12,3)
	var ears:Array[Node3D]=[]
	for side in [-1,1]:
		eye(head,"beast_eye_"+str(side),Vector3(side*.196,.073,-.207),float(side),amber,dark)
		# Thick, backward swept ear; distinct from a wolf's pointed silhouette.
		var ear:=Art.pivot(head,Vector3(side*.198,.16,.085),"SweepEar")
		loft(ear,"night_ear",[
			Vector4(0,0,.07,.037),Vector4(.085,.035,.092,.045),Vector4(.17,.085,.081,.037),
			Vector4(.245,.17,.045,.02),Vector4(.265,.225,.005,.004)],fur,"predator",.005,14,3)
		loft(ear,"night_ear_inner",[
			Vector4(.055,-.02,.022,.005),Vector4(.115,.03,.060,.012),Vector4(.20,.112,.040,.008),Vector4(.238,.181,.004,.003)],leather,"plain",.0,10,2)
		ear.rotation.z=-side*.43
		ears.append(ear)
		# Four modest teeth visible only as the jaw opens.
		branch(jaw,"night_fang_"+str(side),[
			Vector3(side*.108,.015,-.355),Vector3(side*.103,.073,-.373),Vector3(side*.094,.11,-.395)],[.023,.015,.003],bone,"plain",0,9)
	# Sparse stiff guard-hair tufts, tapering backward rather than a flat crest.
	for i in range(7):
		var z:float=-.69+float(i)*.20
		var y:float=1.13-.037*i
		branch(body,"night_back_quill_"+str(i),[
			Vector3(0,y-.06,z),Vector3(.012,y+.055,z+.068),Vector3(.006,y+.12-(float(i)*.008),z+.21)],[.039,.028,.002],fur,"quill",.003,8)
	var tail:=Art.pivot(body,Vector3(0,.68,.91),"FlexibleTail")
	var tail_mid:=Art.pivot(tail,Vector3(0,-.12,.47),"TailMid")
	branch(tail,"night_tail_base",[
		Vector3(0,.02,-.075),Vector3(0,0,.07),Vector3(.025,-.04,.22),Vector3(.01,-.12,.47),Vector3(0,-.14,.51)],
		[.082,.13,.116,.072,.054],fur,"predator",.006,14)
	branch(tail_mid,"night_tail_end",[
		Vector3(0,.01,-.034),Vector3(0,-.04,.18),Vector3(.02,-.15,.39),Vector3(.045,-.20,.53)],
		[.076,.054,.029,.004],fur,"predator",.007,12)
	var legs:Array[Dictionary]=[]
	for side in [-1,1]:
		for fore in [true,false]:
			legs.append(predator_leg(body,float(side),fore,fur,bone))
	MeshFactory.merge_visuals(body)
	return {"kind":"midnight_beast","body":body,"head":head,"jaw":jaw,"ears":ears,"tail":tail,"tail_mid":tail_mid,"legs":legs}

static func build(model:Node3D,id:String)->Dictionary:
	var rig:=warden(model) if id=="moss_warden" else predator(model) if id=="midnight_beast" else {}
	if not rig.is_empty():pose(rig,0,0,false,0,0)
	return rig

static func pose(rig:Dictionary,time:float,motion:float,hot:bool,attack:float,gait_phase:float)->void:
	if rig.is_empty():return
	var stride:=clampf(motion,0,1)
	var hit:=clampf(attack,0,1)
	var p:=gait_phase
	var body:Node3D=rig.body
	var head:Node3D=rig.head
	if rig.kind=="moss_warden":
		body.position.y=.013*sin(time*2.0)+.025*stride*sin(p*2.0)-hit*.06
		body.rotation.x=.06+hit*.2
		body.rotation.z=.028*stride*sin(p)
		head.rotation.x=.018*sin(time*2.0)-.12*hit
		head.rotation.y=.07*sin(time*.95)*(1-stride)
		for arm in rig.arms:
			var side:float=arm.side
			var phase:=p+(PI if side>0 else 0.0)
			arm.upper.rotation.z=side*(.14+.06*hit)
			arm.upper.rotation.x=.11+sin(phase)*.31*stride+hit*(.92 if side>0 else .60)
			arm.lower.rotation.x=.26+.12*absf(sin(phase))*stride+hit*.45
			arm.hand.rotation.x=-.14+hit*.34
			for i in range(arm.fingers.size()):arm.fingers[i].rotation.x=.095*sin(time*2.5+float(i))+.54*hit
		for leg in rig.legs:
			var phase:=p+(PI if leg.side<0 else 0.0)
			leg.upper.rotation.x=.07+sin(phase)*.24*stride
			leg.lower.rotation.x=-.12-maxf(0,sin(phase))*.43*stride
			leg.paw.rotation.x=-leg.upper.rotation.x-leg.lower.rotation.x
		return
	body.position.y=.012*sin(time*2.3)+.020*stride*sin(p*2.0)-.055*hit
	body.rotation.z=.024*stride*sin(p)
	head.rotation.x=.025*sin(time*2.5)-.16*hit
	head.rotation.y=.055*sin(time*1.35)*(1-stride)
	head.position.z=-.82-.14*hit
	rig.jaw.rotation.x=.055-.58*hit
	rig.tail.rotation.y=sin(time*2.2)*(.16 if hot else .31)+stride*sin(p)*.09
	rig.tail_mid.rotation.y=sin(time*2.2-.5)*.24
	for i in range(rig.ears.size()):
		var e:Node3D=rig.ears[i]
		var side:=1.0 if i==1 else -1.0
		e.rotation.x=.05*sin(time*2.6+i)+.10*hit
		e.rotation.z=-side*.43+.06*sin(time*1.6+i)
	for i in range(rig.legs.size()):
		var leg:Dictionary=rig.legs[i]
		var phase:=p+(PI if i in [1,2] else 0.0)
		var l1:float=leg.l1
		var l2:float=leg.l2
		var dy:float=-(leg.y-.034)+maxf(0,sin(phase))*.115*stride-body.position.y+hit*.015
		var dz:float=(-.035 if leg.fore else .055)+cos(phase)*.19*stride+hit*(-.08 if leg.fore else .08)
		var d:=clampf(Vector2(dy,dz).length(),absf(l1-l2)+.02,l1+l2-.004)
		var target:=atan2(-dz,-dy)
		var bend:=acos(clampf((l1*l1+d*d-l2*l2)/(2.0*l1*d),-1.0,1.0))
		var a:float=target+(-bend if leg.fore else bend)
		var ez:float=-l1*sin(a)
		var ey:float=-l1*cos(a)
		var b:=atan2(-(dz-ez),-(dy-ey))
		leg.upper.rotation.x=a
		leg.lower.rotation.x=b-a
		leg.paw.rotation.x=-b
