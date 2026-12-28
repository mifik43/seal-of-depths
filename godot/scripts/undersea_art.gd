class_name ExpeditionUnderseaArt
extends RefCounted
## Original UV-meshed aquatic creatures. Smooth anatomical cross-sections
## join articulated tail, fin, and jaw pivots. No billboards or copied fauna.
static var _scales:Dictionary={}
static var _fish_mesh:Dictionary={}

static func scale_material(key:String,base:Color,belly:Color)->ShaderMaterial:
	if _scales.has(key):return _scales[key]
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		uniform vec4 body_tint : source_color=vec4(.15,.43,.48,1);
		uniform vec4 belly_tint : source_color=vec4(.61,.71,.65,1);
		void fragment(){
			vec2 coords=UV*vec2(24.,30.);
			coords.x+=mod(floor(coords.y),2.)*.5;
			vec2 tile=fract(coords)-.5;
			float ring=length(vec2(tile.x,tile.y*1.35+.24));
			float scale_edge=smoothstep(.43,.50,ring)*(1.-smoothstep(.50,.60,ring));
			float d=.5-sin(UV.x*6.283185)*.5;
			float stripe=sin(UV.y*29.+sin(UV.x*12.)*.55)*.5+.5;
			ALBEDO=mix(body_tint.rgb,belly_tint.rgb,smoothstep(.52,.98,d))*(.80+.20*stripe+.12*scale_edge);
			ROUGHNESS=.42+.17*scale_edge;METALLIC=.18;SPECULAR=.43;
		}
	"""
	var m:=ShaderMaterial.new();m.shader=shader
	m.set_shader_parameter("body_tint",base);m.set_shader_parameter("belly_tint",belly)
	_scales[key]=m
	return m

static func tube(parent:Node3D,key:String,points:Array[Vector3],radii:Array[Vector2],mat:Material,radial:int=14)->MeshInstance3D:
	var mesh:Mesh
	if _fish_mesh.has(key):mesh=_fish_mesh[key]
	else:
		mesh=ExpeditionCreatureArt.ring_mesh(points,radii,radial,"plain")
		_fish_mesh[key]=mesh
	return MeshFactory.instance(parent,mesh,mat)

static func fin(parent:Node3D,points:PackedVector3Array,mat:Material,thickness:float=.018)->void:
	# Two faces with a curved center ridge and closed side edge, so fins
	# remain visibly solid from every direction.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var normal:Vector3=(points[1]-points[0]).cross(points[2]-points[0]).normalized()
	var center:=Vector3.ZERO
	for p in points:center+=p
	center/=float(points.size())
	for i in range(points.size()):
		var j:=(i+1)%points.size()
		for sign_value in [-1,1]:
			var n:=normal*float(sign_value)
			ExpeditionScenery.polygon(st,PackedVector3Array([points[i],points[j],center+n*thickness]),n,Color.WHITE)
	st.index()
	MeshFactory.instance(parent,st.commit(),mat)

static func build_fish(root:Node3D,variant:int=0,large:float=1.0,enemy:bool=false)->Dictionary:
	# Model points forward (-Z). The body joins one swimming tail and fins.
	var body:=MeshFactory.pivot(root,Vector3.ZERO)
	body.scale=Vector3.ONE*large
	var color:=Color("#376f8d") if variant==0 else Color("#c29353") if variant==1 else Color("#65aa9e") if variant==2 else Color("#486581")
	var belly:=Color("#b7c8b9") if variant!=1 else Color("#dfc89f")
	var skin:=scale_material("fish"+str(variant),color,belly)
	var fins:=MeshFactory.material(color.darkened(.05),.66)
	var eye_dark:=MeshFactory.material(Color("#142025"),.2)
	tube(body,"fish_body",[Vector3(0,0,-.55),Vector3(0,0,-.46),Vector3(0,.01,-.20),Vector3(0,.02,.10),Vector3(0,0,.36),Vector3(0,0,.53),Vector3(0,0,.56)],
		[Vector2(.003,.003),Vector2(.105,.115),Vector2(.18,.22),Vector2(.17,.24),Vector2(.09,.13),Vector2(.055,.065),Vector2(.004,.004)],skin,16)
	var tail:=MeshFactory.pivot(body,Vector3(0,0,.46))
	tube(tail,"fish_tail",[Vector3(0,0,-.035),Vector3(0,0,.06),Vector3(0,0,.23)],[Vector2(.065,.085),Vector2(.048,.06),Vector2(.004,.004)],skin,12)
	fin(tail,PackedVector3Array([Vector3(0,0,.17),Vector3(0,.245,.37),Vector3(0,.07,.29),Vector3(0,-.07,.29),Vector3(0,-.235,.37)]),fins,.015)
	fin(body,PackedVector3Array([Vector3(0,.18,-.16),Vector3(0,.43,.00),Vector3(0,.235,.31)]),fins,.026)
	var fins_nodes:Array[Node3D]=[]
	for side in [-1,1]:
		var f:=MeshFactory.pivot(body,Vector3(side*.145,-.06,-.13));fins_nodes.append(f)
		fin(f,PackedVector3Array([Vector3.ZERO,Vector3(side*.27,-.11,.16),Vector3(side*.06,-.015,.26)]),fins,.018)
		MeshFactory.sphere(body,.043,Vector3(side*.126,.055,-.33),eye_dark,Vector3(.58,1,1))
		MeshFactory.sphere(body,.012,Vector3(side*.151,.069,-.342),MeshFactory.material(Color("#dbe9df"),.25),Vector3(.55,1,1))
		for j in range(3):
			MeshFactory.box(body,Vector3(.009,.10,.018),Vector3(side*(.15-j*.005),-.015,-.20+j*.034),eye_dark,Vector3(.10,0,side*.12))
	var jaw:=MeshFactory.pivot(body,Vector3(0,-.045,-.32))
	tube(jaw,"fish_jaw",[Vector3(0,0,.13),Vector3(0,-.04,-.12),Vector3(0,-.015,-.25)],
		[Vector2(.096,.055),Vector2(.09,.048),Vector2(.005,.005)],skin,12)
	if enemy:
		var tooth:=MeshFactory.material(Color("#e1e3cc"),.64)
		for side in [-1,1]:
			for i in range(4):
				MeshFactory.cylinder(jaw,.001,.025,.065,Vector3(side*.055,.015,-.07-i*.037),tooth)
	return {"body":body,"tail":tail,"fins":fins_nodes,"jaw":jaw,"boss":false,"size":large}

static func build_enemy(model:Node3D,id:String)->Dictionary:
	if id=="reef_guard":
		var root:=MeshFactory.pivot(model,Vector3(0,.71,0))
		return build_fish(root,3,1.65,true)
	var main:=MeshFactory.pivot(model,Vector3(0,1.2,0));main.name="LeviathanAnatomy"
	var skin:=scale_material("abyssal",Color("#254f66"),Color("#82979b"))
	var plate:=MeshFactory.material(Color("#3a6575"),.53,.22)
	var fin_mat:=MeshFactory.material(Color("#4b768b"),.64)
	var ivory:=MeshFactory.material(Color("#c8c0a3"),.58)
	var glow:=MeshFactory.glow(Color("#53c8d6"),1.1)
	tube(main,"lev_core",[Vector3(0,.16,-1.02),Vector3(0,.08,-.78),Vector3(0,0,-.36),Vector3(0,0,.12),Vector3(0,.04,.62),Vector3(0,.15,.86)],
		[Vector2(.32,.33),Vector2(.56,.48),Vector2(.68,.53),Vector2(.63,.52),Vector2(.36,.31),Vector2(.24,.22)],skin,20)
	var head:=MeshFactory.pivot(main,Vector3(0,.13,-.78))
	tube(head,"lev_head",[Vector3(0,0,.24),Vector3(0,.04,-.10),Vector3(0,-.02,-.40),Vector3(0,-.04,-.67),Vector3(0,-.04,-.76)],
		[Vector2(.33,.31),Vector2(.56,.41),Vector2(.46,.29),Vector2(.32,.17),Vector2(.003,.003)],skin,20)
	var jaw:=MeshFactory.pivot(head,Vector3(0,-.30,-.10))
	tube(jaw,"lev_jaw",[Vector3(0,0,.24),Vector3(0,-.075,-.24),Vector3(0,-.02,-.60),Vector3(0,-.02,-.66)],
		[Vector2(.35,.15),Vector2(.37,.13),Vector2(.22,.07),Vector2(.003,.003)],plate,16)
	for side in [-1,1]:
		var orbit:=MeshFactory.material(Color("#172e39"),.60,.1)
		var amber:=MeshFactory.glow(Color("#e89d52"),.6)
		MeshFactory.sphere(head,.10,Vector3(side*.469,.11,-.23),orbit,Vector3(.48,.71,1.18))
		MeshFactory.sphere(head,.061,Vector3(side*.50,.105,-.24),amber,Vector3(.38,.57,1.06))
		MeshFactory.sphere(head,.023,Vector3(side*.522,.104,-.252),MeshFactory.material(Color("#0c2027"),.3),Vector3(.32,1.15,.85))
		# Distinct overhanging ridges and armor rather than round cartoon eyes.
		tube(head,"lev_brow_%s"%side,[Vector3(side*.29,.22,-.48),Vector3(side*.48,.18,-.25),Vector3(side*.46,.23,.02)],[Vector2(.065,.064),Vector2(.095,.071),Vector2(.044,.045)],plate,10)
		MeshFactory.sphere(head,.035,Vector3(side*.17,.018,-.68),orbit,Vector3(.78,.45,1.13))
		for i in range(5):MeshFactory.cylinder(jaw,.001,.038,.16,Vector3(side*.22,.095,-.06-i*.10),ivory)
		for i in range(5):MeshFactory.cylinder(head,.001,.038,.16,Vector3(side*.23,-.145,-.23-i*.094),ivory,Vector3(PI,0,0))
		for i in range(4):MeshFactory.box(head,Vector3(.026,.24,.046),Vector3(side*(.50-i*.015),-.07,.035+i*.08),plate,Vector3(.24,0,side*.1))
	var tail:=MeshFactory.pivot(main,Vector3(0,.08,.72))
	tube(tail,"lev_tail",[Vector3(0,0,-.12),Vector3(0,.02,.30),Vector3(0,.03,.69),Vector3(0,.09,1.03)],
		[Vector2(.29,.26),Vector2(.24,.23),Vector2(.17,.15),Vector2(.10,.09)],skin,16)
	var tail2:=MeshFactory.pivot(tail,Vector3(0,.08,.92))
	tube(tail2,"lev_tail_tip",[Vector3(0,0,-.10),Vector3(0,.01,.28),Vector3(0,.06,.52)],
		[Vector2(.13,.12),Vector2(.09,.08),Vector2(.004,.004)],skin,12)
	fin(tail2,PackedVector3Array([Vector3(0,0,.36),Vector3(0,.65,.79),Vector3(0,.18,.65),Vector3(0,-.18,.65),Vector3(0,-.54,.78)]),fin_mat,.045)
	var fins_nodes:Array[Node3D]=[]
	for side in [-1,1]:
		var f:=MeshFactory.pivot(main,Vector3(side*.51,-.14,-.38));fins_nodes.append(f)
		fin(f,PackedVector3Array([Vector3.ZERO,Vector3(side*.82,-.18,.40),Vector3(side*.57,-.09,.77),Vector3(side*.12,0,.55)]),fin_mat,.05)
	for i in range(6):
		var z:=-.60+i*.24
		var fin_h:=sin((i+1)*PI/7.0)*.46+.10
		fin(main,PackedVector3Array([Vector3(0,.27,z-.10),Vector3(0,.31+fin_h,z+.14),Vector3(0,.25,z+.29)]),plate,.028)
		MeshFactory.sphere(main,.056,Vector3(.37,.27,z),glow,Vector3(.65,1,1))
		MeshFactory.sphere(main,.056,Vector3(-.37,.27,z),glow,Vector3(.65,1,1))
	return {"body":main,"head":head,"jaw":jaw,"tail":tail,"tail2":tail2,"fins":fins_nodes,"boss":true}

static func pose_enemy(rig:Dictionary,time:float,motion:float,attack:float)->void:
	if rig.is_empty():return
	var boss:=bool(rig.boss)
	var speed:=lerpf(2.4,6.7,clampf(motion,0,1))*(.72 if boss else 1.0)
	rig.tail.rotation.y=sin(time*speed)*(.20+.20*motion)
	if boss:
		rig.tail2.rotation.y=sin(time*speed-.82)*(.29+.27*motion)
		rig.head.rotation.y=sin(time*speed+.5)*.045
		rig.head.rotation.x=attack*.11
	rig.jaw.rotation.x=-.06-attack*(.48 if boss else .30)
	for i in range(rig.fins.size()):
		rig.fins[i].rotation.z=(1.0 if i==0 else -1.0)*sin(time*speed*.67+i)*.16
