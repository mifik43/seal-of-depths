class_name ExpeditionEasternFantasyArt
extends RefCounted
## Original eastern-fantasy architectural language, built from volumetric
## parametric roofs, lacquered timber, jade glaze, warm bronze and silk.
## No models, symbols or textures from any specific game. Pure decoration:
## no collision or game-state mutations, and lighting is opt-in.
const Art=preload("res://scripts/creature_art.gd")
const WALL_NORMAL=preload("res://assets/normal-stone.webp")
const WOOD_NORMAL=preload("res://assets/normal-timber.webp")
const CLOTH_NORMAL=preload("res://assets/normal-cloth-v1.webp")
const TILE_NORMAL=preload("res://assets/real/slate_normal.webp")
static var mats:Dictionary={}
static var meshes:Dictionary={}
static var baked:Dictionary={}
static var painted_texture:Texture2D

static func grain()->Texture2D:
	if painted_texture!=null:return painted_texture
	# Original low-contrast surface grain, designed to keep rich lacquer
	# colors while sun/normal-map shading reveal subtle painted texture.
	var img:=Image.create(128,128,false,Image.FORMAT_RGB8)
	var rng:=RandomNumberGenerator.new();rng.seed=712983
	for y in range(128):
		for x in range(128):
			var a:=.89+.035*sin(float(x)*.13+float(y)*.08)+.022*sin(float(x)*.41-float(y)*.11)+rng.randf_range(-.023,.023)
			img.set_pixel(x,y,Color(a,a,a))
	img.generate_mipmaps();painted_texture=ImageTexture.create_from_image(img)
	return painted_texture

static func material(id:String,color:Color,rough:float,metal:float=0.0,normal:Texture2D=null,painted:bool=false,emission:float=0.0)->StandardMaterial3D:
	if mats.has(id):return mats[id]
	var m:=MeshFactory.material(color,rough,metal,grain() if painted else null)
	m.cull_mode=BaseMaterial3D.CULL_DISABLED
	m.vertex_color_use_as_albedo=true
	if normal!=null:
		m.normal_enabled=true;m.normal_texture=normal;m.normal_scale=.38
	if emission>0:
		m.emission_enabled=true;m.emission=color;m.emission_energy_multiplier=emission
	mats[id]=m
	return m

static func palette()->Dictionary:
	return {
		"lacquer":material("vermilion",Color("#af4437"),.64,0,WOOD_NORMAL,true),
		"deep_red":material("deep_red",Color("#682c2c"),.78,0,WOOD_NORMAL,true),
		"jade":material("jade_glaze",Color("#297b74"),.50,.16,TILE_NORMAL,true),
		"jade_light":material("jade_ridge",Color("#75b3a5"),.42,.18,TILE_NORMAL,true),
		"jade_dark":material("jade_shadow",Color("#245657"),.67,.07,TILE_NORMAL,true),
		"gold":material("aged_bronze",Color("#cba261"),.45,.64,null,true),
		"dark_gold":material("bronze_recess",Color("#8b673f"),.61,.48,null,true),
		"stone":material("warm_limestone",Color("#b7ad9c"),.90,0,WALL_NORMAL,true),
		"ivory":material("plaster",Color("#e0cba6"),.88,0,WALL_NORMAL,true),
		"blue":material("shadow_blue",Color("#293d4d"),.75),
		"silk":material("lantern_silk",Color("#df7550"),.88,0,CLOTH_NORMAL,true,.31),
		"tassel":material("tassel",Color("#9a3e35"),.93,0,CLOTH_NORMAL,true),
		"cloud":material("pale_celadon",Color("#b8d2ba"),.63,.02,WALL_NORMAL,true),
	}

static func root_at(parent:Node3D,pos:Vector3,yaw:float,scale_value:float,id:String)->Node3D:
	var root:=MeshFactory.pivot(parent,pos);root.rotation.y=yaw
	root.scale=Vector3.ONE*maxf(.05,scale_value);root.name=id
	return root

## Bake purely decorative static architecture into material groups. The
## original detailed meshes/UVs/normals remain, while world placements
## need ~one draw per palette entry. The cache is local geometry only:
## rotations, translations and scale always belong to each placement.
static func batch_static(root:Node3D,key:String)->void:
	var items:=root.find_children("*","MeshInstance3D",true,false)
	for item in items:
		var part:=item as MeshInstance3D
		if part.get_parent()==root:continue
		var tx:Transform3D=part.transform
		var n:Node3D=part.get_parent()
		while n!=root:
			tx=n.transform*tx
			n=n.get_parent()
		part.get_parent().remove_child(part)
		root.add_child(part)
		part.transform=tx
	MeshFactory.merge_visuals(root)
	for child in root.get_children():
		if not child is MeshInstance3D:child.free()
	var stored:Array=[]
	for child in root.get_children():
		var part:=child as MeshInstance3D
		stored.append({"mesh":part.mesh,"material":part.material_override,"transform":part.transform})
	baked[key]=stored
	root.set_meta("batched",true)
	root.set_meta("architecture",key)

static func replay(root:Node3D,key:String)->void:
	for item in baked[key]:
		var part:=Art.mesh_node(root,item.mesh,item.material)
		part.transform=item.transform
	root.set_meta("batched",true)
	root.set_meta("architecture",key)

## Roof points along a hip-roof slope. t=0 is the swept eave edge,
## t=1 is the central ridge. The strong curvature and corner lift are
## built into the mesh itself, not just texture.
static func roof_point(hx:float,hz:float,rise:float,curl:float,side:int,u:float,t:float)->Vector3:
	var x_radius:=lerpf(hx,hx*.48,t)
	var z_radius:=lerpf(hz,.07,t)
	var corner:=pow(absf(u*2.0-1.0),5.5)
	var y:=rise*pow(t,1.63)+curl*corner*pow(1.0-t,3.0)-.055*sin(t*PI)
	if side<2:
		return Vector3(lerpf(-x_radius,x_radius,u),y,(-1.0 if side==0 else 1.0)*z_radius)
	return Vector3((-1.0 if side==2 else 1.0)*x_radius,y,lerpf(-z_radius,z_radius,u))

static func roof_color(side:int,u:float,t:float)->Color:
	# Hand-glazed ceramic variations, restrained hand-painted shadowing
	# under the eaves and warmer roof ridge. All vertex data is linear.
	var detail:=.82+.08*sin(u*TAU*7.0+side*.7)+.035*sin(t*TAU*10)
	var c:=Color(detail,detail+.055,detail+.045)
	return c.srgb_to_linear()

static func roof_mesh(key:String,hx:float,hz:float,rise:float,curl:float)->ArrayMesh:
	if meshes.has(key):return meshes[key]
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for side in range(4):
		var columns:=40 if side<2 else 24
		var rows:=16
		for i in range(columns):
			for j in range(rows):
				var u0:=float(i)/columns;var u1:=float(i+1)/columns
				var t0:=float(j)/rows;var t1:=float(j+1)/rows
				var coords:=[[u0,t0],[u1,t0],[u0,t1],[u1,t0],[u1,t1],[u0,t1]]
				if side in [1,2]:coords=[[u0,t0],[u0,t1],[u1,t0],[u1,t0],[u0,t1],[u1,t1]]
				for uv in coords:
					var v:=roof_point(hx,hz,rise,curl,side,uv[0],uv[1])
					st.set_uv(Vector2(uv[0]*maxf(2,hx*.66),uv[1]*3.0))
					st.set_color(roof_color(side,uv[0],uv[1]));st.add_vertex(v)
	st.generate_normals();st.generate_tangents();st.index()
	var mesh:=st.commit();meshes[key]=mesh;return mesh

# Tube meshes for physical roof tile ribs, metal scroll ornaments and
# lantern frames. All path shapes are cached by semantic key.
static func tube(parent:Node3D,key:String,points:Array,radii:Array,mat:Material,radial:int=8)->MeshInstance3D:
	if not meshes.has(key):
		var centers:Array[Vector3]=[]
		var rads:Array[Vector2]=[]
		for p in points:centers.append(p)
		for r in radii:rads.append(Vector2(r,r))
		meshes[key]=Art.ring_mesh(centers,rads,radial,"plain")
	return Art.mesh_node(parent,meshes[key],mat,key)

static func tube_line(parent:Node3D,key:String,points:Array,radius:float,mat:Material,radial:int=7)->MeshInstance3D:
	var radii:Array=[]
	for p in points:radii.append(radius)
	return tube(parent,key,points,radii,mat,radial)

static func repeating_tile_ribs(root:Node3D,key:String,hx:float,hz:float,rise:float,curl:float,p:Dictionary)->void:
	var ribs:=MeshFactory.pivot(root,Vector3.ZERO);ribs.name="IndividualCeramicTileRibs"
	for side in range(4):
		var count:=maxi(7,roundi((hx if side<2 else hz)*4.0))
		for i in range(1,count):
			var u:=float(i)/count
			var path:Array=[]
			for step in range(12):
				var t:=float(step)/11
				var v:=roof_point(hx,hz,rise,curl,side,u,t)
				v.y+=.045+.015*sin(t*PI)
				path.append(v)
			tube_line(ribs,key+"_roof_rib_%d_%d"%[side,i],path,.040 if hx>3 else .033,p.jade_light,7)
		# Delicate transverse overlaps in actual geometry, spaced more
		# widely than the longitudinal ribs for a low-poly ceramic surface.
		for row in range(1,5):
			var path:Array=[]
			var t:=float(row)/5
			for i in range(18):
				var u:=float(i)/17
				var v:=roof_point(hx,hz,rise,curl,side,u,t)
				v.y+=.019;path.append(v)
			tube_line(ribs,key+"_roof_overlap_%d_%d"%[side,row],path,.017,p.jade_dark,6)
	MeshFactory.merge_visuals(ribs)

static func fascia(root:Node3D,key:String,hx:float,hz:float,rise:float,curl:float,p:Dictionary)->void:
	var n:=MeshFactory.pivot(root,Vector3.ZERO);n.name="RaisedHipAndEaveTrim"
	for side in range(4):
		var edge:Array=[]
		var edge_gold:Array=[]
		for i in range(24):
			var v:=roof_point(hx,hz,rise,curl,side,float(i)/23,0)
			edge.append(v+Vector3.DOWN*.06)
			edge_gold.append(v+Vector3.DOWN*.15)
		tube_line(n,key+"_edge_"+str(side),edge,.095,p.jade_dark,9)
		tube_line(n,key+"_edge_gold_"+str(side),edge_gold,.036,p.gold,8)
		for corner in [0,1]:
			var hip:Array=[]
			for i in range(14):
				var v:=roof_point(hx,hz,rise,curl,side,float(corner),float(i)/13)
				v.y+=.075;hip.append(v)
			# Shared hips appear twice across sides; only front/back
			# slopes own the ridge tubes to avoid z-fighting.
			if side<2:tube_line(n,key+"_hip_%d_%d"%[side,corner],hip,.078,p.gold,9)
	var ridge:Array=[]
	for i in range(18):
		var x:=lerpf(-hx*.48,hx*.48,float(i)/17)
		var y:=rise+.075+.08*pow(absf(float(i)/17*2-1),3)
		ridge.append(Vector3(x,y,0))
	tube_line(n,key+"_ridge",ridge,.125 if hx>3 else .102,p.jade_dark,10)
	MeshFactory.merge_visuals(n)

static func scroll_at(parent:Node3D,key:String,pos:Vector3,scale_value:float,flip:bool,p:Dictionary)->Node3D:
	var node:=MeshFactory.pivot(parent,pos)
	node.scale=Vector3(-scale_value if flip else scale_value,scale_value,scale_value)
	# A raised cloud scroll made of overlapping, tapering curled branches;
	# asymmetrical lobe curves avoid any borrowed character or icon.
	var pts:Array=[Vector3(-1.05,-.03,0),Vector3(-.84,.045,0),Vector3(-.62,.12,0),Vector3(-.38,.115,0)]
	var rad:Array=[.018,.034,.057,.061]
	for j in range(16):
		var t:=float(j)/15
		var a:=(-PI*.80)+t*TAU*1.12
		var r:=lerpf(.29,.065,t)
		pts.append(Vector3(-.21+cos(a)*r,.23+sin(a)*r,0))
		rad.append(lerpf(.061,.012,t))
	tube(node,key+"_large",pts,rad,p.gold,10)
	var pts2:Array=[Vector3(-.45,.04,0),Vector3(-.21,.02,0),Vector3(.04,.04,0),Vector3(.31,.09,0)]
	var rad2:Array=[.017,.035,.048,.045]
	for j in range(14):
		var t:=float(j)/13
		var a:=-PI*.82+t*TAU
		var r:=lerpf(.19,.035,t)
		pts2.append(Vector3(.46+cos(a)*r,.22+sin(a)*r,0))
		rad2.append(lerpf(.045,.009,t))
	tube(node,key+"_small",pts2,rad2,p.jade_light,9)
	MeshFactory.merge_visuals(node)
	return node

static func cloud_relief(parent:Node3D,pos:Vector3=Vector3.ZERO,yaw:float=0.0,scale_value:float=1.0)->Node3D:
	var root:=root_at(parent,pos,yaw,scale_value,"CeladonCloudRelief")
	var p:=palette()
	scroll_at(root,"cloud_relief_left",Vector3(-.72,0,0),.95,false,p)
	scroll_at(root,"cloud_relief_right",Vector3(.72,0,0),.95,true,p)
	MeshFactory.sphere(root,.14,Vector3(0,.19,.015),p.cloud,Vector3(1,.74,.36))
	return root

static func ridge_finial(root:Node3D,key:String,hx:float,rise:float,p:Dictionary)->void:
	for side in [-1,1]:
		var f:=MeshFactory.pivot(root,Vector3(side*hx*.46,rise+.10,0))
		f.scale.x=side
		# Upturned hooked finial lies on the ridge, curling to meet the
		# eave silhouette. Shape is a purely abstract cloud tendril.
		var pts:Array=[]
		var rads:Array=[]
		for i in range(15):
			var t:=float(i)/14
			var a:=-PI*.40+t*PI*1.55
			var r:=lerpf(.37,.08,t)
			pts.append(Vector3(.2+cos(a)*r,.22+sin(a)*r,0))
			rads.append(lerpf(.12,.018,t))
		tube(f,key+"_ridge_finial",pts,rads,p.gold,10)
		tube_line(f,key+"_ridge_base",[Vector3(-.27,-.015,0),Vector3(-.10,.035,0),Vector3(.12,.045,0),Vector3(.24,.065,0)],.084,p.jade_light,10)
		MeshFactory.merge_visuals(f)

static func add_roof(parent:Node3D,key:String,pos:Vector3,hx:float,hz:float,rise:float,curl:float,p:Dictionary)->Node3D:
	var root:=MeshFactory.pivot(parent,pos);root.name=key
	Art.mesh_node(root,roof_mesh(key+"_shell",hx,hz,rise,curl),p.jade,"SweepingCeramicRoof")
	# Eave underside is an actual layered solid beam, not a hollow invisible
	# roof. Corner profile above remains visible as a silhouette.
	MeshFactory.box(root,Vector3(hx*1.58,.22,hz*1.43),Vector3(0,-.17,0),p.deep_red)
	repeating_tile_ribs(root,key,hx,hz,rise,curl,p)
	fascia(root,key,hx,hz,rise,curl,p)
	ridge_finial(root,key,hx,rise,p)
	return root

# Square swept bracket beam: solid four-sided beveled profile with a
# gradual curve and different end heights, rather than a stack of flat
# 2D shapes. It is decorative only.
static func bracket_mesh(key:String,length:float,lift:float,width:float)->ArrayMesh:
	if meshes.has(key):return meshes[key]
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_smooth_group(-1)
	var rings:Array=[]
	for i in range(13):
		var t:=float(i)/12
		var p:=Vector3(length*t,lift*pow(t,2.1),0)
		var h:=.13+.045*sin(t*PI)
		var w:=width*(.68+.32*sin(t*PI))
		rings.append([p+Vector3(0,-h,-w),p+Vector3(0,-h,w),p+Vector3(0,h,w),p+Vector3(0,h,-w)])
	for i in range(12):
		for j in range(4):
			for ij in [[i,j],[i+1,j],[i,(j+1)%4],[i,(j+1)%4],[i+1,j],[i+1,(j+1)%4]]:
				st.set_uv(Vector2(float(ij[1])*.25,float(ij[0])/12))
				st.set_color(Color.WHITE);st.add_vertex(rings[ij[0]][ij[1]])
	for i in [0,12]:
		for j in [0,1,2,0,2,3]:
			st.set_uv(Vector2(j%2,j/2));st.set_color(Color.WHITE);st.add_vertex(rings[i][j])
	st.generate_normals();st.generate_tangents();st.index()
	var mesh:=st.commit();meshes[key]=mesh;return mesh

static func bracket(parent:Node3D,key:String,pos:Vector3,yaw:float,p:Dictionary)->void:
	var root:=MeshFactory.pivot(parent,pos);root.rotation.y=yaw;root.name="LayeredBracketSet"
	MeshFactory.box(root,Vector3(.51,.28,.50),Vector3(0,-.06,0),p.gold)
	for side in [-1,1]:
		var b:=Art.mesh_node(root,bracket_mesh(key+"_beam",.83,.21,.115),p.lacquer)
		b.scale.x=side
		var upper:=Art.mesh_node(root,bracket_mesh(key+"_upper_beam",1.14,.28,.082),p.deep_red)
		upper.scale.x=side;upper.position.y=.23
		MeshFactory.box(root,Vector3(.43,.20,.31),Vector3(side*.52,.31,0),p.gold)
	MeshFactory.box(root,Vector3(.45,.17,.55),Vector3(0,.60,0),p.jade_dark)
	MeshFactory.merge_visuals(root)

static func column(parent:Node3D,pos:Vector3,height:float,radius:float,p:Dictionary)->void:
	var root:=MeshFactory.pivot(parent,pos);root.name="LacqueredTimberPillar"
	MeshFactory.cylinder(root,radius*1.26,radius*1.57,.23,Vector3(0,.115,0),p.stone)
	MeshFactory.cylinder(root,radius*1.08,radius*1.28,.21,Vector3(0,.33,0),p.stone)
	MeshFactory.cylinder(root,radius*.92,radius,height-.47,Vector3(0,height*.5+.09,0),p.lacquer)
	for y in [.47,height-.18]:
		MeshFactory.cylinder(root,radius*1.08,radius*1.08,.14,Vector3(0,y,0),p.gold)
	MeshFactory.cylinder(root,radius*1.28,radius*.92,.28,Vector3(0,height-.01,0),p.deep_red)
	MeshFactory.merge_visuals(root)

static func lantern(parent:Node3D,pos:Vector3=Vector3.ZERO,scale_value:float=1.0,lit:bool=false)->Node3D:
	var root:=root_at(parent,pos,0,scale_value,"RibbedSilkLantern")
	var p:=palette()
	var m:=Art.loft(root,"east_lantern_body",[
		Vector4(.02,0,.055,.055),Vector4(-.05,0,.15,.15),
		Vector4(-.15,0,.25,.25),Vector4(-.32,0,.29,.29),
		Vector4(-.47,0,.26,.26),Vector4(-.59,0,.15,.15),Vector4(-.64,0,.052,.052)],"plain",p.silk,28,4)
	m.name="SculptedSilkShell"
	for i in range(12):
		var a:=float(i)*TAU/12
		var points:Array=[]
		for j in range(12):
			var t:=float(j)/11
			var y:=.02-.66*t
			var r:=.065+.222*pow(sin(PI*t),.78)
			points.append(Vector3(cos(a)*r,y,sin(a)*r))
		tube_line(root,"lantern_rib_"+str(i),points,.012,p.gold,6)
	for y in [.012,-.63]:
		MeshFactory.cylinder(root,.108,.122,.083,Vector3(0,y,0),p.gold)
		MeshFactory.cylinder(root,.132,.132,.034,Vector3(0,y-.045,0),p.deep_red)
	MeshFactory.cylinder(root,.021,.022,.18,Vector3(0,.12,0),p.dark_gold)
	MeshFactory.sphere(root,.061,Vector3(0,-.71,0),p.gold)
	for i in range(7):
		var a:=float(i)*TAU/7
		var x:=cos(a)*.026;var z:=sin(a)*.026
		var pts:=[Vector3(x,-.745,z),Vector3(x*1.15,-.82,z*1.15),Vector3(x*1.4,-.92,z*1.4)]
		tube_line(root,"lantern_tassel_"+str(i),pts,.013,p.tassel,6)
	if lit:
		var light:=OmniLight3D.new();light.light_color=Color("#efa875")
		light.light_energy=.78;light.omni_range=3.6;light.shadow_enabled=false
		root.add_child(light);light.position.y=-.32
	MeshFactory.merge_visuals(root)
	return root

static func lintel(parent:Node3D,center:Vector3,width:float,p:Dictionary)->void:
	var root:=MeshFactory.pivot(parent,center)
	MeshFactory.box(root,Vector3(width,.58,.54),Vector3.ZERO,p.deep_red)
	MeshFactory.box(root,Vector3(width+.12,.14,.68),Vector3(0,.34,0),p.gold)
	MeshFactory.box(root,Vector3(width+.12,.12,.68),Vector3(0,-.36,0),p.jade_dark)
	var plaque:=MeshFactory.pivot(root,Vector3(0,0,-.32));plaque.name="CloudLintelPlaque"
	MeshFactory.box(plaque,Vector3(2.28,.43,.075),Vector3.ZERO,p.jade_dark)
	MeshFactory.box(plaque,Vector3(2.40,.07,.092),Vector3(0,.23,-.025),p.gold)
	MeshFactory.box(plaque,Vector3(2.40,.07,.092),Vector3(0,-.23,-.025),p.gold)
	cloud_relief(plaque,Vector3(0,-.075,-.095),0,.68)
	MeshFactory.merge_visuals(root);MeshFactory.merge_visuals(plaque)

static func gate(parent:Node3D,pos:Vector3=Vector3.ZERO,yaw:float=0.0,scale_value:float=1.0,compact:bool=true)->Node3D:
	var root:=root_at(parent,pos,yaw,scale_value,"EasternCloudGate")
	if compact and baked.has("gate"):
		replay(root,"gate");return root
	var p:=palette()
	for side in [-1,1]:
		column(root,Vector3(side*2.42,0,0),4.37,.37,p)
		column(root,Vector3(side*3.64,0,.45),3.78,.24,p)
		bracket(root,"gate_bracket",Vector3(side*2.42,4.29,0),0,p)
		bracket(root,"gate_bracket_cross",Vector3(side*2.42,4.30,0),PI/2,p)
		bracket(root,"gate_side_bracket",Vector3(side*3.64,3.77,.45),0,p)
		MeshFactory.box(root,Vector3(1.28,.30,.40),Vector3(side*3.03,3.94,.28),p.lacquer,Vector3(0,0,-side*.37))
		lantern(root,Vector3(side*1.85,3.96,-.42),.72,false)
	lintel(root,Vector3(0,4.69,-.32),7.45,p)
	MeshFactory.box(root,Vector3(7.84,.29,.70),Vector3(0,5.04,.45),p.deep_red)
	add_roof(root,"GateLowerEave",Vector3(0,5.28,0),4.32,2.04,1.26,.62,p)
	# Open raised attic with its own beam course and upper sweeping roof.
	MeshFactory.box(root,Vector3(4.55,.65,1.25),Vector3(0,6.17,0),p.deep_red)
	MeshFactory.box(root,Vector3(4.68,.16,1.40),Vector3(0,6.50,0),p.gold)
	for x in [-1.6,-.8,0,.8,1.6]:
		MeshFactory.box(root,Vector3(.11,.50,.08),Vector3(x,6.19,-.66),p.gold)
	add_roof(root,"GateUpperEave",Vector3(0,6.67,0),3.10,1.56,1.02,.47,p)
	MeshFactory.merge_visuals(root)
	if compact:batch_static(root,"gate")
	return root

static func pavilion(parent:Node3D,pos:Vector3=Vector3.ZERO,yaw:float=0.0,scale_value:float=1.0,compact:bool=true)->Node3D:
	var root:=root_at(parent,pos,yaw,scale_value,"JadeGardenPavilion")
	if compact and baked.has("pavilion"):
		replay(root,"pavilion");return root
	var p:=palette()
	MeshFactory.box(root,Vector3(5.25,.25,5.25),Vector3(0,.125,0),p.stone)
	MeshFactory.box(root,Vector3(5.52,.13,5.52),Vector3(0,.04,0),p.stone)
	for x in [-1.9,1.9]:
		for z in [-1.9,1.9]:
			column(root,Vector3(x,.23,z),3.29,.21,p)
			bracket(root,"pavilion_bracket",Vector3(x,3.53,z),0,p)
			bracket(root,"pavilion_bracket_cross",Vector3(x,3.55,z),PI/2,p)
			lantern(root,Vector3(x*.80,3.24,z*.80),.53,false)
	for z in [-1.9,1.9]:
		MeshFactory.box(root,Vector3(4.18,.34,.30),Vector3(0,3.91,z),p.deep_red)
		MeshFactory.box(root,Vector3(4.30,.085,.38),Vector3(0,4.12,z),p.gold)
	for x in [-1.9,1.9]:
		MeshFactory.box(root,Vector3(.30,.34,4.18),Vector3(x,3.91,0),p.deep_red)
		MeshFactory.box(root,Vector3(.38,.085,4.30),Vector3(x,4.12,0),p.gold)
	add_roof(root,"PavilionLowerEave",Vector3(0,4.23,0),3.06,3.06,1.15,.62,p)
	MeshFactory.box(root,Vector3(2.28,.55,2.28),Vector3(0,5.12,0),p.deep_red)
	MeshFactory.box(root,Vector3(2.45,.16,2.45),Vector3(0,5.43,0),p.gold)
	add_roof(root,"PavilionUpperEave",Vector3(0,5.57,0),2.13,2.13,.97,.45,p)
	MeshFactory.merge_visuals(root)
	if compact:batch_static(root,"pavilion")
	return root

static func pagoda(parent:Node3D,pos:Vector3=Vector3.ZERO,yaw:float=0.0,scale_value:float=1.0,compact:bool=true)->Node3D:
	var root:=root_at(parent,pos,yaw,scale_value,"JadeTerracePagoda")
	if compact and baked.has("pagoda"):
		replay(root,"pagoda");return root
	var p:=palette()
	MeshFactory.box(root,Vector3(5.42,.44,5.42),Vector3(0,.22,0),p.stone)
	MeshFactory.box(root,Vector3(5.68,.14,5.68),Vector3(0,.12,0),p.stone)
	var h:=.43
	for level in range(3):
		var w:=3.88-float(level)*.83
		var storey_h:=2.46-float(level)*.19
		var y:=h+storey_h*.5
		MeshFactory.box(root,Vector3(w,storey_h,w),Vector3(0,y,0),p.ivory)
		for x in [-1,1]:
			for z in [-1,1]:
				MeshFactory.box(root,Vector3(.18,storey_h+.08,.18),Vector3(x*w*.5,y,z*w*.5),p.lacquer)
		for side in range(4):
			var wall:=MeshFactory.pivot(root,Vector3(0,y,0))
			wall.rotation.y=side*PI/2
			MeshFactory.box(wall,Vector3(w+.13,.19,.18),Vector3(0,storey_h*.45,-w*.5),p.deep_red)
			MeshFactory.box(wall,Vector3(w+.13,.19,.18),Vector3(0,-storey_h*.45,-w*.5),p.deep_red)
			# Geometric latticework physically frames deep inset windows.
			MeshFactory.box(wall,Vector3(w*.58,storey_h*.58,.07),Vector3(0,.04,-w*.5-.045),p.blue)
			for i in [-2,-1,0,1,2]:
				MeshFactory.box(wall,Vector3(.075,storey_h*.63,.085),Vector3(i*w*.115,.04,-w*.5-.095),p.gold)
			for j in [-1,0,1]:
				MeshFactory.box(wall,Vector3(w*.62,.065,.09),Vector3(0,j*storey_h*.19+.04,-w*.5-.096),p.deep_red)
			MeshFactory.merge_visuals(wall)
		add_roof(root,"PagodaEave"+str(level),Vector3(0,h+storey_h+.04,0),w*.5+.72,w*.5+.72,.91-float(level)*.10,.43-float(level)*.05,p)
		h+=storey_h+.63
	var finial:=MeshFactory.pivot(root,Vector3(0,h+.25,0))
	MeshFactory.cylinder(finial,.11,.20,.69,Vector3(0,.27,0),p.gold)
	MeshFactory.sphere(finial,.13,Vector3(0,.65,0),p.jade_light,Vector3(1,1.12,1))
	MeshFactory.cylinder(finial,0,.067,.37,Vector3(0,.88,0),p.gold)
	MeshFactory.merge_visuals(root)
	if compact:batch_static(root,"pagoda")
	return root
