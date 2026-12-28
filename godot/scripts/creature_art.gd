class_name ExpeditionCreatureArt
extends RefCounted
## Original anatomical meshes, generated from smooth lofted cross-sections
## instead of groups of primitive balls. Shared geometry and materials keep
## the additional silhouette detail inexpensive on WebGL and Android.

static var meshes:Dictionary={}
static var materials:Dictionary={}

static func surface(key:String,base:Color,rough:float=0.82,fur:bool=false,emission:float=0.0)->StandardMaterial3D:
	if materials.has(key):return materials[key]
	var m:=StandardMaterial3D.new()
	m.albedo_color=base
	m.roughness=rough
	m.cull_mode=BaseMaterial3D.CULL_DISABLED
	m.vertex_color_use_as_albedo=true
	if fur:
		var texture:=Image.create(160,160,false,Image.FORMAT_RGB8)
		var rng:=RandomNumberGenerator.new()
		rng.seed=739122
		for y in range(160):
			for x in range(160):
				var tone:=rng.randf_range(.825,.925)
				texture.set_pixel(x,y,Color(tone,tone,tone))
		# Short, staggered hairs rather than regular wood-like stripes.
		# Along each loft the UV direction follows the muscle and coat.
		for _stroke in range(2900):
			var x0:=rng.randi_range(0,159)
			var y0:=rng.randi_range(0,159)
			var len_px:=rng.randi_range(3,12)
			var drift:=rng.randf_range(-.34,.34)
			var tone:=rng.randf_range(.73,.97)
			for k in range(len_px):
				var x:=posmod(x0+roundi(float(k)*drift),160)
				var y:=posmod(y0+k,160)
				var old:=texture.get_pixel(x,y).r
				var fade:=sin(PI*(float(k)+.4)/float(len_px))
				var v:=lerpf(old,tone,.60*fade)
				texture.set_pixel(x,y,Color(v,v,v))
		var normal:=Image.create(160,160,false,Image.FORMAT_RGB8)
		for y in range(160):
			for x in range(160):
				var dx:float=texture.get_pixel(posmod(x-1,160),y).r-texture.get_pixel(posmod(x+1,160),y).r
				var dy:float=texture.get_pixel(x,posmod(y-1,160)).r-texture.get_pixel(x,posmod(y+1,160)).r
				var n:=Vector3(dx*.72,dy*.72,1.0).normalized()
				normal.set_pixel(x,y,Color(n.x*.5+.5,n.y*.5+.5,n.z*.5+.5))
		texture.generate_mipmaps()
		normal.generate_mipmaps()
		m.albedo_texture=ImageTexture.create_from_image(texture)
		m.normal_enabled=true
		m.normal_texture=ImageTexture.create_from_image(normal)
		m.normal_scale=.58
		m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	if emission>0:
		m.emission_enabled=true
		m.emission=base
		m.emission_energy_multiplier=emission
	materials[key]=m
	return m

static func pivot(parent:Node3D,p:Vector3=Vector3.ZERO,n:String="")->Node3D:
	var node:=Node3D.new()
	parent.add_child(node)
	node.position=p
	if n!="":node.name=n
	return node

static func mesh_node(parent:Node3D,mesh:Mesh,mat:Material,n:String="")->MeshInstance3D:
	var obj:=MeshInstance3D.new()
	obj.mesh=mesh
	obj.material_override=mat
	parent.add_child(obj)
	if n!="":obj.name=n
	return obj

## A section is Vector4(center_y, center_z, horizontal radius, second radius).
## Catmull-Rom interpolation preserves a continuous, organically tapered
## silhouette without disconnected spheres. Each ring has smooth normals,
## stable UVs and vertex coloration. The arbitrary-center variant is also
## used to form bent digitigrade paws, horns, ears and low-swept tails.
static func catmull(a:Vector4,b:Vector4,c:Vector4,d:Vector4,t:float)->Vector4:
	return .5*((2.0*b)+(-a+c)*t+(2.0*a-5.0*b+4.0*c-d)*t*t+(-a+3.0*b-3.0*c+d)*t*t*t)

static func coat(mode:String,angle:float,t:float,j:int,k:int)->Color:
	var dorsal:=clampf((sin(angle)+1.0)*.5,0.0,1.0)
	var c:=Color.WHITE
	match mode:
		"wolf_body":
			# Grey-brown saddle, tawny flanks and pale underbelly.
			c=Color("#b2a28c").lerp(Color("#79766b"),smoothstep(.20,.64,dorsal))
			c=c.lerp(Color("#393d3b"),smoothstep(.66,.98,dorsal)*.85)
		"wolf_head":
			c=Color("#d3c4ad").lerp(Color("#757265"),smoothstep(.25,.68,dorsal))
			c=c.lerp(Color("#424541"),smoothstep(.72,1.0,dorsal)*.86)
		"wolf_upper":
			c=Color("#706c60").lerp(Color("#827668"),smoothstep(.20,1.0,t))
			c=c.lerp(Color("#948578"),.12*(1.0-dorsal))
		"wolf_leg":
			c=Color("#827668").lerp(Color("#655c4f"),smoothstep(.25,1.0,t))
			c=c.lerp(Color("#a99d88"),.13*(1.0-dorsal)*(1.0-t))
		"wolf_paw":
			c=Color("#665e51").lerp(Color("#9c917b"),smoothstep(.20,.90,t))
		"wolf_tail":
			c=Color("#888273").lerp(Color("#414340"),dorsal*.65+smoothstep(.45,1.0,t)*.35)
		"wolf_jaw":
			c=Color("#c8bba7").lerp(Color("#817868"),dorsal*.38)
		"ram_body":
			c=Color("#a59a80").lerp(Color("#d1c7ac"),dorsal*.85)
			c=c.lerp(Color("#7f7460"),smoothstep(.70,1.0,dorsal)*.13)
		"ram_head":
			c=Color("#766e61").lerp(Color("#bbb29a"),dorsal*.7)
		"ram_leg":
			c=Color("#918773").lerp(Color("#3a3630"),smoothstep(.15,.98,t))
		"horn":
			var ridge:=sin(t*TAU*17.0)*.12
			c=Color("#8d7452").lerp(Color("#cbb492"),.2+dorsal*.5+ridge)
		"rat_coat","mouse_coat","hare_coat":
			var dorsal_color:Color=Color("#554738") if mode=="rat_coat" else Color("#81776a") if mode=="mouse_coat" else Color("#997044")
			var flank:Color=Color("#8b7763") if mode=="rat_coat" else Color("#b5a58e") if mode=="mouse_coat" else Color("#ba9566")
			c=Color("#cfbfaa").lerp(flank,smoothstep(.15,.55,dorsal))
			c=c.lerp(dorsal_color,smoothstep(.45,.95,dorsal))
		"roach_shell":
			c=Color("#2b1910").lerp(Color("#9b5830"),smoothstep(.24,.84,dorsal))
			c=c.lerp(Color("#392012"),.35+sin(t*TAU*7.0)*.14)
		"bog":
			c=Color("#304c39").lerp(Color("#789c57"),dorsal*.83)
		_:
			c=Color.WHITE
	if mode not in ["plain","horn"]:
		var variation:=.91+.055*sin(float(j)*1.61+float(k)*2.71)+.035*sin(angle*11.0+float(j)*.91)
		c=Color(c.r*variation,c.g*variation,c.b*variation)
	return c.srgb_to_linear()

static func loft(parent:Node3D,key:String,controls:Array,mode:String,mat:Material,radial:int=16,subdiv:int=3)->MeshInstance3D:
	var m:Mesh
	if meshes.has(key):
		m=meshes[key]
	else:
		var centers:Array[Vector3]=[]
		var rads:Array[Vector2]=[]
		for i in range(controls.size()-1):
			for step in range(subdiv):
				var p:Vector4=catmull(controls[maxi(0,i-1)],controls[i],controls[i+1],controls[mini(controls.size()-1,i+2)],float(step)/float(subdiv))
				centers.append(Vector3(0,p.x,p.y))
				rads.append(Vector2(maxf(p.z,.003),maxf(p.w,.003)))
		var final:Vector4=controls.back()
		centers.append(Vector3(0,final.x,final.y))
		rads.append(Vector2(maxf(final.z,.003),maxf(final.w,.003)))
		m=ring_mesh(centers,rads,radial,mode)
		meshes[key]=m
	return mesh_node(parent,m,mat,key)

static func ring_mesh(centers:Array[Vector3],rads:Array[Vector2],radial:int,mode:String)->ArrayMesh:
	var vertices:=PackedVector3Array()
	var normals:=PackedVector3Array()
	var tangents:=PackedFloat32Array()
	var uv:=PackedVector2Array()
	var colors:=PackedColorArray()
	var ids:=PackedInt32Array()
	for i in range(centers.size()):
		var tangent:Vector3=(centers[mini(i+1,centers.size()-1)]-centers[maxi(i-1,0)]).normalized()
		if tangent.length_squared()<.001:tangent=Vector3.BACK
		var right:=Vector3.RIGHT-tangent*tangent.dot(Vector3.RIGHT)
		if right.length_squared()<.001:right=Vector3.UP-tangent*tangent.dot(Vector3.UP)
		right=right.normalized()
		var up:=tangent.cross(right).normalized()
		var frac:=float(i)/float(centers.size()-1)
		for k in range(radial+1):
			var a:=float(k)*TAU/float(radial)
			var r:=rads[i]
			# Subtle, deterministic clumped-fur silhouette (not sawtooth
			# spheres). The shoulder and tail receive more coat loft.
			var shag:=0.0
			if mode in ["wolf_body","wolf_head","wolf_tail","ram_body"]:
				shag=(.021 if mode=="wolf_tail" else .014)*sin(a*7.0+frac*21.0)+.009*sin(a*11.0-frac*17.0)
			if mode=="horn" and i>1:
				shag=.004*sin(frac*TAU*17.0)
			var rx:=maxf(.003,r.x+shag)
			var ry:=maxf(.003,r.y+shag)
			var v:=centers[i]+right*cos(a)*rx+up*sin(a)*ry
			var n:Vector3=(right*cos(a)/rx+up*sin(a)/ry).normalized()
			if i==0:n=(n-tangent*.70).normalized()
			if i==centers.size()-1:n=(n+tangent*.70).normalized()
			vertices.append(v)
			normals.append(n)
			var along:Vector3=(-right*sin(a)*rx+up*cos(a)*ry).normalized()
			tangents.append_array(PackedFloat32Array([along.x,along.y,along.z,1.0]))
			uv.append(Vector2(float(k)/float(radial),frac))
			colors.append(coat(mode,a,frac,i,k%radial))
	for i in range(centers.size()-1):
		for k in range(radial):
			var j:=i*(radial+1)+k
			var q:=j+radial+1
			ids.append_array(PackedInt32Array([j,q,j+1,j+1,q,q+1]))
	var arr:Array=[]
	arr.resize(Mesh.ARRAY_MAX)
	arr[Mesh.ARRAY_VERTEX]=vertices
	arr[Mesh.ARRAY_NORMAL]=normals
	arr[Mesh.ARRAY_TANGENT]=tangents
	arr[Mesh.ARRAY_TEX_UV]=uv
	arr[Mesh.ARRAY_COLOR]=colors
	arr[Mesh.ARRAY_INDEX]=ids
	var m:=ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
	return m

static func eye(parent:Node3D,p:Vector3,side:float,ram:bool=false)->void:
	var socket:=pivot(parent,p)
	socket.rotation.y=-side*.38
	# Small dark-rimmed almond eyes, warm iris and black pupils. No
	# emissive eyeballs; a tiny natural highlight catches the daylight.
	var dark:=surface("eye_socket",Color("#302d26"),.52)
	var iris:=surface("iris",Color("#a18543") if not ram else Color("#a68a45"),.35)
	var pupil:=surface("pupil",Color("#181615"),.30)
	var high:=surface("catchlight",Color("#f7ebd8"),.25)
	var socket_mesh:=SphereMesh.new();socket_mesh.radius=.035;socket_mesh.height=.07;socket_mesh.radial_segments=12;socket_mesh.rings=6
	var mesh:=mesh_node(socket,socket_mesh,dark);mesh.scale=Vector3(1.13,.77,.56)
	var i:=mesh_node(socket,socket_mesh,iris);i.position.z=-.017;i.scale=Vector3(.80,.64,.42)
	var pu:=mesh_node(socket,socket_mesh,pupil);pu.position=Vector3(side*.004,0,-.031);pu.scale=Vector3(.34 if not ram else .67,.57 if not ram else .27,.20)
	var h:=mesh_node(socket,socket_mesh,high);h.position=Vector3(-.011,.012,-.037);h.scale=Vector3(.11,.12,.08)
	# Geometry stays small; no broad primitive faces on the model.
	socket.name="EyeLeft" if side<0 else "EyeRight"

static func ear(parent:Node3D,p:Vector3,side:float,ram:bool,fur_mat:Material)->Node3D:
	var ear_root:=pivot(parent,p,"Ear")
	ear_root.rotation.z=side*-.22 if not ram else side*-1.12
	ear_root.rotation.x=-.11
	if not ram:ear_root.scale.y=.82
	loft(ear_root,"ram_ear" if ram else "wolf_ear",[
		Vector4(.0,.0,.074,.035),Vector4(.07,.012,.086,.038),Vector4(.14,.015,.065,.028),
		Vector4(.21,.02,.034,.014),Vector4(.264,.028,.004,.004)
	], "ram_head" if ram else "wolf_head",fur_mat,12,3)
	var inner:=surface("inner_ear",Color("#6f554a"),.93)
	loft(ear_root,"ram_ear_inner" if ram else "wolf_ear_inner",[
		Vector4(.025,-.03,.024,.004),Vector4(.09,-.036,.051,.007),Vector4(.168,-.030,.034,.005),Vector4(.229,-.01,.003,.003)
	],"plain",inner,10,2)
	return ear_root

static func leg(parent:Node3D,fore:bool,side:float,ram:bool,fur_mat:Material)->Dictionary:
	# Wolf front forearm and bent hind hock have actual articulated chains.
	# Paws remain horizontal with partial swing-foot lift rather than
	# entire rigid stick legs rotating around the shoulder.
	var hip_y:=.70 if not ram else .77
	var hip_z:=(-.40 if fore else .51) if not ram else (-.38 if fore else .48)
	var upper_len:=.35 if not ram else .39
	var lower_len:=.34 if not ram else .37
	var x:=side*(.175 if not ram else .235)
	var upper:=pivot(parent,Vector3(x,hip_y,hip_z),"ForeShoulder" if fore else "HindHip")
	var mode:="ram_leg" if ram else "wolf_leg"
	var prefix:=("ram" if ram else "wolf")+("_fore" if fore else "_hind")
	var thigh:=.112 if fore else .151
	var knee:=.071 if fore else .086
	if ram:thigh*=1.08;knee*=1.12
	loft(upper,prefix+"_upper",[
		Vector4(.10,.018,.045,.066),
		Vector4(.045,.004,thigh*.88,thigh*1.04),
		Vector4(-upper_len*.23,0,thigh,thigh*1.20),
		Vector4(-upper_len*.56,0,thigh*.74,thigh*.86),
		Vector4(-upper_len*.86,0,knee,knee*.96),
		Vector4(-upper_len-.037,0,knee*.68,knee*.70),
		Vector4(-upper_len-.063,0,.006,.006)
	],"wolf_upper" if not ram else mode,fur_mat,14,3)
	var lower:=pivot(upper,Vector3(0,-upper_len,0),"Elbow" if fore else "Stifle")
	loft(lower,prefix+"_lower",[
		Vector4(.06,0,.013,.013),
		Vector4(.016,0,knee*.92,knee*.98),
		Vector4(-lower_len*.18,0,knee*.83,knee*.86),
		Vector4(-lower_len*.50,0,.050,.054),
		Vector4(-lower_len*.79,0,.039,.043),
		Vector4(-lower_len-.015,0,.051,.056),
		Vector4(-lower_len-.036,0,.010,.016)
	],mode,fur_mat,12,3)
	var paw:=pivot(lower,Vector3(0,-lower_len,0),"Hoof" if ram else "Paw")
	if ram:
		var hoof:=surface("hoof_horn",Color("#332e28"),.67)
		for toe in [-1,1]:
			var hoof_part:=pivot(paw,Vector3(float(toe)*.036,0,0))
			loft(hoof_part,"ram_hoof",[
				Vector4(-.022,-.097,.010,.020),Vector4(-.028,-.081,.032,.030),
				Vector4(-.025,-.028,.034,.041),Vector4(-.014,.042,.032,.037),Vector4(-.005,.074,.010,.015)
			],"plain",hoof,10,2)
	else:
		loft(paw,"wolf_paw",[
			Vector4(-.021,-.120,.010,.012),Vector4(-.021,-.095,.064,.033),
			Vector4(-.006,-.044,.072,.039),Vector4(.003,.022,.063,.050),
			Vector4(.011,.072,.040,.035),Vector4(.015,.092,.008,.008)
		],"wolf_paw",fur_mat,14,3)
		# Two central claws subtly articulate the familiar four-digit paw.
		var claw:=surface("claw",Color("#403932"),.68)
		for toe in [-1,1]:
			var tip:=pivot(paw,Vector3(float(toe)*.036,-.018,-.115))
			loft(tip,"wolf_claw",[Vector4(0,.01,.015,.018),Vector4(-.008,-.025,.009,.010),Vector4(-.015,-.040,.003,.003)],"plain",claw,8,2)
	return {"upper":upper,"lower":lower,"paw":paw,"fore":fore,"side":side,"hip_y":hip_y,"upper_len":upper_len,"lower_len":lower_len}

static func build_quadruped(model:Node3D,ram:bool=false)->Dictionary:
	var fur:=surface("creature_fur",Color.WHITE,.91,true)
	var dark:=surface("wolf_nose_leather",Color("#3a3731"),.48)
	var body:=pivot(model,Vector3.ZERO,"CreatureBody")
	var head:Node3D
	var jaw:Node3D
	var ears:Array[Node3D]=[]
	var tail:Node3D
	var legs:Array[Dictionary]=[]
	if not ram:
		# Profile: broad shoulder/ruff, deep narrow chest, tucked flank and
		# muscular hindquarters. Long lean silhouette of a grey wolf.
		loft(body,"wolf_body",[
			Vector4(.884,-.70,.022,.042),Vector4(.85,-.60,.19,.222),
			Vector4(.745,-.45,.267,.296),Vector4(.70,-.22,.25,.274),
			Vector4(.72,.02,.205,.226),Vector4(.729,.22,.175,.176),
			Vector4(.70,.40,.218,.221),Vector4(.68,.57,.232,.218),
			Vector4(.66,.71,.143,.173),Vector4(.66,.80,.018,.022)
		],"wolf_body",fur,22,4)
		# Separate head pivots over the integrated shoulder ruff, retaining
		# visual connection while sniffing or thrusting forward to bite.
		head=pivot(body,Vector3(0,.91,-.56),"WolfHead")
		loft(head,"wolf_skull",[
			Vector4(-.057,-.61,.011,.014),Vector4(-.057,-.57,.083,.061),
			Vector4(-.031,-.45,.087,.072),Vector4(.009,-.32,.104,.101),
			Vector4(.047,-.21,.163,.152),Vector4(.053,-.08,.178,.169),
			Vector4(.024,.04,.144,.146),Vector4(-.015,.145,.063,.071),
			Vector4(-.040,.205,.007,.012)
		],"wolf_head",fur,22,4)
		loft(head,"wolf_nose",[
			Vector4(-.057,-.637,.012,.015),Vector4(-.046,-.62,.064,.038),
			Vector4(-.047,-.58,.086,.049),Vector4(-.052,-.552,.054,.041),
			Vector4(-.057,-.535,.009,.014)
		],"plain",dark,16,3)
		# Black lips and lower jaw are separate, so the mouth visibly opens
		# with the bite pose. Teeth are inside the mouth at rest.
		jaw=pivot(head,Vector3(0,-.079,-.09),"Jaw")
		loft(jaw,"wolf_jaw",[
			Vector4(-.052,-.503,.009,.010),Vector4(-.041,-.467,.058,.031),
			Vector4(-.05,-.35,.067,.039),Vector4(-.043,-.19,.091,.045),
			Vector4(-.025,-.04,.117,.059),Vector4(-.012,.025,.018,.018)
		],"wolf_jaw",fur,18,3)
		var lip:=surface("lip",Color("#40352e"),.55)
		loft(jaw,"wolf_lips",[
			Vector4(-.020,-.485,.024,.006),Vector4(-.012,-.42,.061,.014),
			Vector4(-.008,-.22,.094,.018),Vector4(-.007,-.07,.103,.015),
			Vector4(-.007,.01,.025,.004)
		],"plain",lip,14,3)
		var teeth:=surface("wolf_teeth",Color("#e7d8b8"),.72)
		for side in [-1,1]:
			var fang:=pivot(jaw,Vector3(float(side)*.063,.012,-.333))
			loft(fang,"wolf_fang",[Vector4(-.013,0,.019,.018),Vector4(.025,0,.016,.014),Vector4(.064,-.012,.003,.003)],"plain",teeth,8,2)
			ears.append(ear(head,Vector3(float(side)*.128,.15,-.035),float(side),false,fur))
			eye(head,Vector3(float(side)*.121,.067,-.248),float(side))
		tail=pivot(body,Vector3(0,.67,.67),"BushyTail")
		loft(tail,"wolf_tail",[
			Vector4(.035,-.08,.035,.038),Vector4(.016,.06,.105,.094),
			Vector4(-.04,.20,.132,.122),Vector4(-.13,.34,.127,.121),
			Vector4(-.30,.50,.095,.092),Vector4(-.40,.64,.050,.051),
			Vector4(-.44,.73,.004,.004)
		],"wolf_tail",fur,18,4)
	else:
		loft(body,"ram_body",[
			Vector4(.95,-.65,.018,.025),Vector4(.879,-.52,.251,.26),
			Vector4(.77,-.32,.34,.37),Vector4(.73,.01,.345,.37),Vector4(.72,.30,.336,.344),
			Vector4(.72,.54,.27,.25),Vector4(.73,.73,.021,.027)
		],"ram_body",fur,24,4)
		head=pivot(body,Vector3(0,.91,-.47),"RamHead")
		loft(head,"ram_skull",[
			Vector4(-.09,-.50,.009,.013),Vector4(-.078,-.455,.095,.081),
			Vector4(-.039,-.36,.117,.099),Vector4(.006,-.21,.138,.139),Vector4(.065,-.03,.167,.179),
			Vector4(.058,.12,.132,.141),Vector4(.011,.20,.011,.018)
		],"ram_head",fur,20,3)
		loft(head,"ram_nose",[
			Vector4(-.087,-.514,.007,.013),Vector4(-.074,-.492,.085,.043),
			Vector4(-.068,-.451,.102,.049),Vector4(-.075,-.407,.009,.013)
		],"plain",dark,16,3)
		jaw=pivot(head,Vector3(0,-.1,-.04),"RamJaw")
		loft(jaw,"ram_jaw",[
			Vector4(-.025,-.42,.007,.009),Vector4(-.02,-.38,.074,.031),Vector4(-.013,-.25,.093,.045),
			Vector4(.014,-.05,.11,.053),Vector4(.007,.03,.008,.01)
		],"ram_head",fur,14,3)
		var horn_mat:=surface("ribbed_horn",Color.WHITE,.73)
		for side in [-1,1]:
			var horn_root:=pivot(head,Vector3(float(side)*.177,.105,-.038),"CoiledHornLeft" if side<0 else "CoiledHornRight")
			var sections:Array[Vector3]=[]
			var radii:Array[Vector2]=[]
			for k in range(29):
				var frac:=float(k)/28.0
				var a:float=frac*TAU*.91-.35
				var radius:=lerpf(.29,.145,frac)
				sections.append(Vector3(float(side)*(.055+sin(frac*PI)*.145),sin(a)*radius,cos(a)*radius-.17))
				var r:=lerpf(.111,.008,frac)*(1.0+.045*cos(frac*TAU*17.0))
				radii.append(Vector2(r,r*.87))
			if not meshes.has("horn"+str(side)):meshes["horn"+str(side)]=ring_mesh(sections,radii,14,"horn")
			mesh_node(horn_root,meshes["horn"+str(side)],horn_mat)
			eye(head,Vector3(float(side)*.119,.047,-.262),float(side),true)
			ears.append(ear(head,Vector3(float(side)*.149,.045,.02),float(side),true,fur))
		tail=pivot(body,Vector3(0,.69,.66),"RamTail")
		loft(tail,"ram_tail",[Vector4(.02,-.09,.025,.03),Vector4(.005,.04,.09,.08),Vector4(-.06,.16,.07,.07),Vector4(-.13,.23,.012,.016)],"ram_body",fur,14,3)
	for side in [-1,1]:
		for fore in [true,false]:
			legs.append(leg(body,fore,float(side),ram,fur))
	var rig:Dictionary={"body":body,"head":head,"jaw":jaw,"ears":ears,"tail":tail,"legs":legs,"ram":ram}
	# Keep the old joint controls for compatibility with the AI/pose callers,
	# but render one textured, continuously weighted skin instead.
	var detailed:=ExpeditionFaunaArt.build(model,ram)
	if not detailed.is_empty():
		for old_mesh in body.find_children("*","MeshInstance3D",true,false):old_mesh.hide()
		rig["detail"]=detailed
	pose(rig,0,0,false,0)
	return rig

static func pose(rig:Dictionary,time:float,motion:float,hot:bool,attack:float,gait_phase:float=-1.0)->void:
	# Diagonal trot phase, visible lift of the swing paw and inverse-
	# kinematic hocks. Flexible head/tail and shallow breathing at idle.
	var body:Node3D=rig.body
	var head:Node3D=rig.head
	var jaw:Node3D=rig.jaw
	var tail:Node3D=rig.tail
	var ram:bool=rig.ram
	var speed:=clampf(motion,0.0,1.0)
	var bite:=clampf(attack,0.0,1.0)
	var cadence:=lerpf(4.0,11.0,speed)
	var p:=time*cadence if gait_phase<0.0 else gait_phase
	var bob:=.009*sin(time*2.7)+.018*speed*sin(p*2.0)
	body.position.y=bob-.047*bite
	body.rotation.z=.017*speed*sin(p)
	head.rotation.x=.025*sin(time*2.4)+.035*speed*cos(p*2.0)-.16*bite
	head.position.z=(-.47 if ram else -.56)-.095*bite
	head.rotation.y=.035*sin(time*1.6)*(1.0-speed)
	jaw.rotation.x=.067-.40*bite
	tail.rotation.y=sin(time*2.6)*(.09 if hot else .19)+.10*speed*sin(p)
	tail.rotation.x=.08*sin(time*1.9)-.18*bite
	for i in range(rig.ears.size()):
		var e:Node3D=rig.ears[i]
		var side:=1.0 if i==1 else -1.0
		e.rotation.x=-.11+.045*sin(time*3.1+float(i))+.06*bite
		e.rotation.z=side*(-1.12 if ram else -.22)+.04*sin(time*1.8+float(i))
	for i in range(rig.legs.size()):
		var leg_data:Dictionary=rig.legs[i]
		var phase:float=p+(PI if i in [1,2] else 0)
		var fore:bool=leg_data.fore
		var l1:float=leg_data.upper_len
		var l2:float=leg_data.lower_len
		var hip:float=leg_data.hip_y
		var neutral_z:float=-.04 if fore else .045
		var dy:float=-(hip-.055)+maxf(0.0,sin(phase))*.105*speed-bob
		var dz:float=neutral_z+cos(phase)*.155*speed
		if bite>0:
			dy+=.035*bite
			dz+=(-.03 if fore else .08)*bite
		var d:=clampf(Vector2(dy,dz).length(),absf(l1-l2)+.02,l1+l2-.004)
		var target:=atan2(-dz,-dy)
		var bend:=acos(clampf((l1*l1+d*d-l2*l2)/(2.0*l1*d),-1.0,1.0))
		var up_angle:float=target+(-bend if fore else bend)
		var ey:float=-l1*cos(up_angle)
		var ez:float=-l1*sin(up_angle)
		var absolute_low:=atan2(-(dz-ez),-(dy-ey))
		var upper:Node3D=leg_data.upper
		var lower:Node3D=leg_data.lower
		var paw:Node3D=leg_data.paw
		upper.rotation.x=up_angle
		lower.rotation.x=absolute_low-up_angle
		paw.rotation.x=-absolute_low+.12*maxf(0.0,sin(phase))*speed
	ExpeditionFaunaArt.pose(rig.get("detail",{}),time,speed,hot,bite,p)

## The remaining wild monsters receive topology appropriate to their nature:
## angular crystalline geometry for the icy spirit, a veined wet irregular
## membrane and pseudopods for marsh slime. These are not new gameplay types.
static func facet_crystal(parent:Node3D,key:String,length:float,width:float,mat:Material)->MeshInstance3D:
	if not meshes.has(key):
		var verts:=PackedVector3Array()
		var norms:=PackedVector3Array()
		var colors:=PackedColorArray()
		var flags:=[-.48,-.33,.25,.5]
		var radii:=[.004,width*.72,width,.003]
		for ring in range(3):
			for i in range(6):
				var a:=float(i)*TAU/6.0
				var b:=float(i+1)*TAU/6.0
				var va:=Vector3(cos(a)*radii[ring],flags[ring]*length,sin(a)*radii[ring])
				var vb:=Vector3(cos(b)*radii[ring],flags[ring]*length,sin(b)*radii[ring])
				var vc:=Vector3(cos(a)*radii[ring+1],flags[ring+1]*length,sin(a)*radii[ring+1])
				var vd:=Vector3(cos(b)*radii[ring+1],flags[ring+1]*length,sin(b)*radii[ring+1])
				for tri in [[va,vc,vb],[vb,vc,vd]]:
					var norm:Vector3=(tri[1]-tri[0]).cross(tri[2]-tri[0]).normalized()
					for vec in tri:
						verts.append(vec);norms.append(norm)
						colors.append(Color("#8ec9d9").lerp(Color("#e0eff1"),.40+.25*cos(a*3.0+float(ring))).srgb_to_linear())
		var arr:Array=[];arr.resize(Mesh.ARRAY_MAX)
		arr[Mesh.ARRAY_VERTEX]=verts;arr[Mesh.ARRAY_NORMAL]=norms;arr[Mesh.ARRAY_COLOR]=colors
		var m:=ArrayMesh.new();m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
		meshes[key]=m
	return mesh_node(parent,meshes[key],mat,key)

static func build_wisp(model:Node3D)->Dictionary:
	var spirit:=pivot(model,Vector3(0,1.02,0),"CrystalSpirit")
	var shard_mat:=surface("frost_facets",Color("#94c8ed"),.26,false,.35)
	var core_mat:=surface("frost_core",Color("#b7e9fd"),.36,false,1.20)
	var core:=facet_crystal(spirit,"wisp_heart",.76,.25,core_mat)
	core.rotation.z=.12
	var shards:=pivot(spirit,Vector3.ZERO,"OrbitingIce")
	for i in range(7):
		var a:=float(i)*TAU/7.0
		var shard:=facet_crystal(shards,"wisp_outer" if i%2==0 else "wisp_minor",.64 if i%2==0 else .44,.115 if i%2==0 else .075,shard_mat)
		shard.position=Vector3(cos(a)*.42,sin(a*2.0)*.13,sin(a)*.42)
		shard.rotation=Vector3(sin(a)*.65,.45+a,-cos(a)*.65)
	# A hollow, sharp corona of smaller fragments circles the glowing core.
	var inner:=pivot(spirit,Vector3.ZERO,"InnerHalo")
	for i in range(9):
		var a:=float(i)*TAU/9.0
		var chip:=facet_crystal(inner,"wisp_chip",.16,.045,core_mat)
		chip.position=Vector3(cos(a)*.32,.08+sin(a*2.0)*.12,sin(a)*.32)
		chip.rotation=Vector3(a*.21,a,-.6)
	return {"kind":"wisp","body":spirit,"shards":shards,"halo":inner}

static func build_bog(model:Node3D)->Dictionary:
	var body:=pivot(model,Vector3.ZERO,"MarshSlime")
	var membrane:=surface("bog_membrane",Color.WHITE,.23)
	var vein:=surface("bog_vein",Color("#527f45"),.42,false,.26)
	var nodes:=loft(body,"bog_membrane_shape",[
		Vector4(.005,0,.020,.020),Vector4(.055,0,.43,.31),Vector4(.16,0,.58,.44),
		Vector4(.31,-.015,.50,.40),Vector4(.47,.02,.395,.32),Vector4(.61,.0,.26,.23),
		Vector4(.69,-.04,.10,.08),Vector4(.73,-.04,.007,.006)
	],"bog",membrane,24,4)
	var filaments:Array[Node3D]=[]
	for i in range(6):
		var a:=float(i)*TAU/6.0
		var leg_root:=pivot(body,Vector3(cos(a)*.31,.11,sin(a)*.31),"Pseudopod")
		leg_root.rotation.y=PI/2-a
		loft(leg_root,"bog_pseudopod",[
			Vector4(.015,-.07,.06,.045),Vector4(.008,.04,.14,.075),Vector4(-.05,.17,.10,.038),
			Vector4(-.07,.30,.015,.010)
		],"bog",membrane,14,3)
		filaments.append(leg_root)
	# Thin, raised bioluminescent lines in the gelatinous outer shell.
	for i in range(6):
		var ang:=float(i)*TAU/6.0
		var strand:=pivot(body,Vector3(cos(ang)*.39,.23,sin(ang)*.31))
		strand.rotation.y=-ang
		loft(strand,"bog_filament",[
			Vector4(-.15,-.13,.003,.003),Vector4(-.055,-.09,.025,.014),Vector4(.055,-.02,.024,.014),
			Vector4(.17,-.05,.016,.009),Vector4(.30,-.13,.003,.003)
		],"plain",vein,8,2)
	var eye_mat:=surface("bog_amber",Color("#d3ba68"),.38,false,.68)
	for side in [-1,1]:
		var orb:=pivot(body,Vector3(float(side)*.15,.42,-.34))
		loft(orb,"bog_eye",[
			Vector4(.0,-.055,.006,.007),Vector4(.0,-.035,.051,.030),
			Vector4(0,.01,.067,.041),Vector4(.0,.045,.009,.010)
		],"plain",eye_mat,12,2)
	return {"kind":"bog","body":body,"pseudopods":filaments}

static func other_pose(rig:Dictionary,time:float,motion:float)->void:
	var body:Node3D=rig.body
	if rig.kind=="wisp":
		body.position.y=1.02+.14*sin(time*1.7)
		body.rotation.z=.10*sin(time*1.2)
		rig.shards.rotation.y=time*.64
		rig.halo.rotation.y=-time*1.15
		rig.halo.rotation.x=.45*sin(time*1.5)
	else:
		var expand:=.050*sin(time*4)
		body.scale=Vector3(1.0+expand,1.0-expand,1.0+expand)
		for i in range(rig.pseudopods.size()):
			var p:Node3D=rig.pseudopods[i]
			p.rotation.x=.14*sin(time*5.0+float(i))*motion
