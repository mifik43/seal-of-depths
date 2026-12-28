class_name ExpeditionUndersea
extends ExpeditionWilds
## Walkable seafloor province: a breathable palace square, coral gardens,
## drowned colonnades and the leviathan's deep court. All routes, walls and
## ground are native physics; sea life is purely decorative.
const SEA_SIZE:=Vector2i(31,25)
const ARRIVAL_SEA:=Vector2i(3,12)
const SAFE_RECT:=Rect2i(1,8,11,9)
const SEA_SITES:={"reef_garden":Vector2i(13,5),"drowned_palace":Vector2i(19,12),"abyss_gate":Vector2i(25,12)}
const SEA_LABELS:={"reef_garden":"Коралловый сад","drowned_palace":"Затонувший дворец","abyss_gate":"Врата бездны"}
const SEA_SPAWNS:={"reef_guard":[Vector2i(15,7),Vector2i(18,16),Vector2i(22,7),Vector2i(24,17)],"abyssal_leviathan":[Vector2i(27,12)]}
var sea_fish:Array[Dictionary]=[]
var bubble_mesh:MultiMeshInstance3D
var bubble_sources:Array[Vector3]=[]
var bubble_positions:PackedVector3Array
var water_time:=0.0
var sea_detail:=""
var light_shafts:Array[Node3D]=[]
var sea_surface:MeshInstance3D
var kelp_material:ShaderMaterial
var coral_materials:Array[StandardMaterial3D]=[]
var reef_lights:Array[OmniLight3D]=[]
var water_sun:DirectionalLight3D
var shade_stone:StandardMaterial3D
var shell_material:StandardMaterial3D
var gold_material:StandardMaterial3D

func terrain_height(x:float,z:float)->float:
	var hill:=.85+.65*sin(x*.073+z*.035)+.49*cos(z*.092-x*.026)+.26*sin((x+z)*.19)
	# Flat town, processional avenue, open boss court and shoreline perimeter.
	var village:=smoothstep(3.,13.,maxf(absf(x-25)-19.,absf(z-48)-21.))
	var road:=smoothstep(2.8,11.,absf(z-48.))
	var edge:=smoothstep(3.,12.,minf(minf(x,120-x),minf(z,96-z)))
	return maxf(-.12,hill)*village*road*edge

func seabed_material()->ShaderMaterial:
	var sh:=Shader.new()
	sh.code="""shader_type spatial;
		uniform sampler2D silt : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
		uniform sampler2D stone_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
		uniform float terrain_detail=.35;
		varying vec3 wp;
		float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float noise(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
		void fragment(){
			vec2 uv=wp.xz*.26;
			float s=noise(wp.xz*.12), b=noise(wp.xz*.78);
			float ripple=sin(wp.x*3.1+wp.z*.65+sin(wp.z*.83)*1.8);
			vec3 tex=texture(silt,uv).rgb;
			vec3 sand=mix(vec3(.24,.38,.38),vec3(.44,.55,.49),s);
			ALBEDO=sand*(.73+.38*tex+.09*ripple+.07*b);
			vec2 flow=wp.xz*.49+vec2(TIME*.16,-TIME*.10);
			float a=abs(sin(flow.x*1.6+sin(flow.y*1.4)*1.8));
			float c=abs(cos(flow.y*1.51+sin(flow.x*1.1)*1.9));
			float caustic=pow(1.-min(a,c),9.)*(.25+.75*s);
			EMISSION=vec3(.075,.21,.23)*caustic;
			vec3 normal=texture(stone_normal,uv).rgb;
			normal.xy=clamp(normal.xy+vec2(.055*ripple,.025*cos(wp.z*1.9))*terrain_detail,vec2(0.),vec2(1.));
			NORMAL_MAP=normal;NORMAL_MAP_DEPTH=.47;ROUGHNESS=.88;
		}
	"""
	var m:=ShaderMaterial.new();m.shader=sh
	m.set_shader_parameter("silt",ExpeditionRealMaterials.MAPS.trail[0])
	m.set_shader_parameter("stone_normal",ExpeditionRealMaterials.MAPS.trail[1])
	return m

func build_landscape()->void:
	var verts:=PackedVector3Array();var normals:=PackedVector3Array()
	var uv:=PackedVector2Array();var tangents:=PackedFloat32Array();var indices:=PackedInt32Array()
	var nx:=SEA_SIZE.x*2+1;var nz:=SEA_SIZE.y*2+1
	for z in range(nz):
		for x in range(nx):
			var px:=float(x*2)-2;var pz:=float(z*2)-2
			var h:=terrain_height(px,pz)
			verts.append(Vector3(px,h,pz))
			var dx:=(terrain_height(px+.25,pz)-terrain_height(px-.25,pz))*2.
			var dz:=(terrain_height(px,pz+.25)-terrain_height(px,pz-.25))*2.
			normals.append(Vector3(-dx,1,-dz).normalized())
			var tangent:=Vector3(1,dx,0).normalized()
			tangents.append_array(PackedFloat32Array([tangent.x,tangent.y,tangent.z,1.0]))
			uv.append(Vector2(px*.25,pz*.25))
	for z in range(nz-1):
		for x in range(nx-1):
			var i:=z*nx+x
			indices.append_array(PackedInt32Array([i,i+1,i+nx,i+1,i+nx+1,i+nx]))
	var arrays:Array=[];arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=verts;arrays[Mesh.ARRAY_NORMAL]=normals
	arrays[Mesh.ARRAY_TANGENT]=tangents;arrays[Mesh.ARRAY_TEX_UV]=uv;arrays[Mesh.ARRAY_INDEX]=indices
	var mesh:=ArrayMesh.new();mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	landscape_body=StaticBody3D.new();landscape_body.name="SeabedCollision";landscape_body.collision_layer=1
	landscape_body.collision_mask=0;add_child(landscape_body)
	MeshFactory.instance(landscape_body,mesh,seabed_material()).name="AnimatedCausticSeabed"
	var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
	shape.backface_collision=true
	var collider:=CollisionShape3D.new();collider.shape=shape;landscape_body.add_child(collider)

func build()->void:
	world_rng.seed=87261
	grid.region=Rect2i(Vector2i.ZERO,SEA_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	wall_mat=ExpeditionRealMaterials.material("wall",Color("#a3b6b2"),Vector3(1.2,1.2,1))
	stone_mat=MeshFactory.material(Color("#8ea8aa"),.91,0,paving_tex)
	shade_stone=ExpeditionRealMaterials.material("wall",Color("#768e91"))
	wood_mat=MeshFactory.material(Color("#9baaa0"),.85,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#648f92"),.55,.65)
	gold_material=MeshFactory.material(Color("#bea875"),.38,.75)
	magic_mat=MeshFactory.glow(Color("#77dbe2"),1.05)
	shell_material=MeshFactory.material(Color("#d4c8ad"),.39,.12)
	soil=ExpeditionRealMaterials.material("cobble",Color("#aebbb4"),Vector3(1.4,1.4,1))
	for tint in [Color("#de846d"),Color("#7fa99e"),Color("#b28cb2"),Color("#cba56a")]:
		coral_materials.append(MeshFactory.material(tint,.81))
	build_landscape()
	for y in range(SEA_SIZE.y):
		for x in range(SEA_SIZE.x):
			if x in [0,30] or y in [0,24]:grid.set_point_solid(Vector2i(x,y),true)
	for entry in [[Vector3(0,4,48),Vector3(1,8,100)],[Vector3(120,4,48),Vector3(1,8,100)],[Vector3(60,4,0),Vector3(124,8,1)],[Vector3(60,4,96),Vector3(124,8,1)]]:
		var boundary:=MeshFactory.solid_box(self,entry[1],entry[0],shade_stone)
		(boundary.get_child(0) as MeshInstance3D).hide()
	# Local cliff walls and distant rolling reef silhouettes enclose the sea.
	for i in range(18):
		var a:=float(i)*TAU/18.0
		ExpeditionScenery.mountain(self,Vector3(60+cos(a)*85,-2,48+sin(a)*69),world_rng.randf_range(13,17),world_rng.randf_range(14,24),87261+i*73,false)
	path([Vector3(8,0,48),Vector3(32,0,48),Vector3(60,0,48),Vector3(108,0,48)],4.4)
	path([Vector3(40,0,48),Vector3(45,0,31),Vector3(52,0,20)],2.8)
	path([Vector3(72,0,48),Vector3(77,0,64),Vector3(81,0,76)],2.6)
	# Palace square: real masonry structures outside the clear avenue.
	build_grand_palace()
	for c in [Vector2i(4,8),Vector2i(9,8),Vector2i(4,16),Vector2i(9,16),Vector2i(19,9),Vector2i(19,15)]:
		build_palace(c,c.x==19 or c.x==9)
	for c in [Vector2i(2,12),Vector2i(11,12),Vector2i(17,12),Vector2i(25,12)]:
		build_arch(c)
	sea_fountain(Vector2i(6,11))
	sea_fountain(Vector2i(8,13))
	npc(Vector2i(7,12),"realm_guide","Нерей · хранитель глубин",Color("#507f91"),Vector3.ZERO)
	# Keep the guide in his announced grid cell but beside the procession,
	# not obstructing the centerline with his real body collider.
	var guide:Dictionary=npcs.realm_guide
	guide.node.position.z+=1.15
	guide.home=guide.node.position;guide.entry.pos=guide.node.position
	npc(Vector2i(7,10),"merchant","Мира · торговка жемчугом",Color("#698f8a"),Vector3.ZERO)
	npc(Vector2i(5,13),"sea_resident","Талия · жительница царства",Color("#66869d"),Vector3(.4,0,.4))
	sea_service(Vector2i(2,12),"exit_undersea","Путь на поверхность")
	sea_service(Vector2i(9,10),"altar","Алтарь приливов · ремесло")
	sea_service(Vector2i(6,14),"camp","Воздушное святилище · отдых")
	for id in SEA_SITES:sea_service(SEA_SITES[id],"visit_undersea:"+id,SEA_LABELS[id])
	for c in [Vector2i(4,10),Vector2i(10,11),Vector2i(10,14),Vector2i(14,12),Vector2i(17,11),Vector2i(21,11),Vector2i(24,11),Vector2i(25,13)]:pearl_lamp(c)
	# Reefs are spread out but never occupy quest positions or main paths.
	for c in [Vector2i(3,5),Vector2i(6,4),Vector2i(10,4),Vector2i(12,7),Vector2i(14,4),Vector2i(17,5),Vector2i(20,5),Vector2i(24,5),Vector2i(27,6),Vector2i(4,20),Vector2i(7,21),Vector2i(11,19),Vector2i(14,20),Vector2i(17,21),Vector2i(21,20),Vector2i(25,21),Vector2i(28,19),Vector2i(14,15),Vector2i(23,14),Vector2i(27,9)]:
		coral(c)
	for c in [Vector2i(6,6),Vector2i(10,7),Vector2i(13,7),Vector2i(16,3),Vector2i(18,6),Vector2i(24,7),Vector2i(28,5),Vector2i(5,18),Vector2i(10,20),Vector2i(16,18),Vector2i(20,18),Vector2i(24,19),Vector2i(28,21),Vector2i(14,9),Vector2i(22,15),Vector2i(28,15)]:
		kelp(c)
	build_abyss_court()
	build_water_volume()
	build_fish_schools()
	build_bubbles()
	for id in SEA_SPAWNS:
		if not ExpeditionState.FIELD_MOBS.has(id):continue
		for c in SEA_SPAWNS[id]:
			var mob:=ExpeditionWildMob.new();add_child(mob);mob.setup(id,c,self);field_mobs.append(mob)
	apply_daylight(480)

func sea_service(c:Vector2i,id:String,caption:String)->void:
	var p:=ground_point(c);var n:=MeshFactory.pivot(self,p)
	MeshFactory.cylinder(n,.38,.52,.24,Vector3(0,.12,0),wall_mat)
	MeshFactory.cylinder(n,.22,.35,.64,Vector3(0,.55,0),stone_mat)
	MeshFactory.cylinder(n,.47,.29,.12,Vector3(0,.89,0),gold_material)
	MeshFactory.sphere(n,.18,Vector3(0,1.08,0),magic_mat)
	marker(n,caption,1.62)
	interactables.append({"id":id,"pos":p,"title":caption})

func build_grand_palace()->void:
	# Monumental seat of the kingdom, uniquely broad colonnade, pearl dome
	# and carved entrance. Its solid 3x2 footprint leaves the square south.
	for y in range(7,9):
		for x in range(6,9):grid.set_point_solid(Vector2i(x,y),true)
	var root:=MeshFactory.pivot(self,Vector3(28,0,30));root.name="GrandPearlPalace"
	root.position.y=ground_height(root.position)
	MeshFactory.solid_box(root,Vector3(11.9,5.6,7.92),Vector3(0,2.8,0),wall_mat)
	MeshFactory.box(root,Vector3(12.1,.38,8.15),Vector3(0,.19,0),shade_stone)
	MeshFactory.box(root,Vector3(12.30,.36,8.30),Vector3(0,5.58,0),gold_material)
	MeshFactory.box(root,Vector3(11.9,.26,7.95),Vector3(0,5.86,0),wall_mat)
	var dome:=ExpeditionScenery.circular_loft(root,[Vector2(3.75,0),Vector2(3.63,.65),Vector2(3.20,1.30),Vector2(2.42,2.0),Vector2(1.50,2.60),Vector2(.63,2.99),Vector2(.03,3.18)],shell_material,"GrandPearlDome")
	dome.position.y=5.96
	MeshFactory.cylinder(root,.29,.45,.45,Vector3(0,9.12,0),gold_material)
	MeshFactory.sphere(root,.32,Vector3(0,9.55,0),magic_mat)
	# Ribbing around the dome emphasizes curvature even in compatibility.
	for side in [-1,1]:
		var dome_tower:=MeshFactory.pivot(root,Vector3(side*4.82,5.75,-.10))
		MeshFactory.cylinder(dome_tower,1.05,1.16,1.15,Vector3(0,.57,0),wall_mat)
		ExpeditionScenery.circular_loft(dome_tower,[Vector2(1.17,0),Vector2(1.06,.40),Vector2(.65,.84),Vector2(.025,1.02)],shell_material,"TurretCupola").position.y=1.15
		MeshFactory.sphere(dome_tower,.12,Vector3(0,2.22,0),magic_mat)
	# Facing the plaza: six round columns, gold capitals, true shadows.
	for x in [-5.05,-3.56,-1.80,1.80,3.56,5.05]:
		MeshFactory.cylinder(root,.40,.48,.30,Vector3(x,.15,4.14),shade_stone)
		MeshFactory.cylinder(root,.23,.31,4.72,Vector3(x,2.65,4.14),wall_mat)
		MeshFactory.cylinder(root,.42,.29,.34,Vector3(x,5.12,4.14),gold_material)
	MeshFactory.box(root,Vector3(11.8,.37,.83),Vector3(0,5.38,4.12),stone_mat)
	# Tall, inset central arch and contrasting pearlescent windows.
	MeshFactory.box(root,Vector3(1.85,2.65,.13),Vector3(0,1.35,4.02),shade_stone)
	for i in range(9):
		var a:=PI*float(i)/8.
		MeshFactory.box(root,Vector3(.34,.36,.19),Vector3(cos(a)*.95,2.53+sin(a)*.92,4.09),gold_material,Vector3(0,0,a-PI/2))
	for side in [-1,1]:
		for x in [2.65,4.29]:
			MeshFactory.box(root,Vector3(.52,1.92,.09),Vector3(side*x,2.52,4.02),shade_stone)
			MeshFactory.box(root,Vector3(.31,1.53,.1),Vector3(side*x,2.55,4.09),magic_mat)
	marker(root,"Жемчужный дворец",9.95)
	MeshFactory.merge_visuals(root)

func build_palace(c:Vector2i,large:bool)->void:
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c));root.name="DrownedPalace_%d_%d"%[c.x,c.y]
	var h:=4.3 if large else 3.4
	# Solid, honest structure, sculpted circular stone and scalloped dome.
	var b:=MeshFactory.solid_box(root,Vector3(3.2,h,3.2),Vector3(0,h*.5,0),wall_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(root,1.69,1.80,.34,Vector3(0,.17,0),shade_stone)
	MeshFactory.cylinder(root,1.39,1.54,h-.37,Vector3(0,h*.5+.13,0),wall_mat)
	MeshFactory.cylinder(root,1.65,1.52,.26,Vector3(0,h-.06,0),gold_material)
	ExpeditionScenery.circular_loft(root,[Vector2(1.69,0),Vector2(1.57,.42),Vector2(1.21,.86),Vector2(.76,1.24),Vector2(.30,1.53),Vector2(.045,1.66)],shell_material,"CarvedDome").position.y=h+.06
	for i in range(8):
		var a:=float(i)*TAU/8
		var side:=Vector3(cos(a),0,sin(a))
		MeshFactory.cylinder(root,.12,.19,h-.46,side*1.47+Vector3(0,h*.5+.08,0),shade_stone)
		MeshFactory.cylinder(root,.24,.14,.20,side*1.47+Vector3(0,h-.22,0),gold_material)
		var inset:=MeshFactory.pivot(root,side*1.445+Vector3(0,1.54 if large else 1.26,0));inset.rotation.y=-a-PI/2
		MeshFactory.box(inset,Vector3(.48,1.15,.07),Vector3(0,0,-.045),shade_stone)
		MeshFactory.box(inset,Vector3(.30,.89,.075),Vector3(0,.06,-.095),magic_mat)
	MeshFactory.sphere(root,.23,Vector3(0,h+1.84,0),magic_mat)
	MeshFactory.merge_visuals(root)

func build_arch(c:Vector2i)->void:
	# Monumental arch is oriented along the eastward route, supported by
	# two columns with actual shape collision leaving a central passage.
	var n:=MeshFactory.pivot(self,ground_point(c));n.name="CoralArch_%d_%d"%[c.x,c.y];n.rotation.y=PI/2
	for x in [-1.85,1.85]:
		MeshFactory.solid_box(n,Vector3(.56,3.35,.76),Vector3(x,1.675,0),wall_mat)
		MeshFactory.cylinder(n,.38,.52,.28,Vector3(x,.14,0),shade_stone)
		MeshFactory.cylinder(n,.29,.37,2.95,Vector3(x,1.64,0),wall_mat)
		MeshFactory.cylinder(n,.49,.32,.28,Vector3(x,3.21,0),gold_material)
	for i in range(11):
		var a:=float(i)*PI/10
		MeshFactory.box(n,Vector3(.64,.57,.92),Vector3(cos(a)*1.82,3.04+sin(a)*1.47,0),wall_mat,Vector3(0,0,a-PI/2))
	MeshFactory.sphere(n,.24,Vector3(0,4.76,0),magic_mat)

func sea_fountain(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c))
	MeshFactory.solid_box(n,Vector3(1.8,.56,1.8),Vector3(0,.28,0),wall_mat)
	MeshFactory.cylinder(n,1.01,1.2,.23,Vector3(0,.115,0),shade_stone)
	ExpeditionScenery.circular_loft(n,[Vector2(.9,0),Vector2(.76,.25),Vector2(.28,.65),Vector2(.23,1.0),Vector2(.49,1.14),Vector2(.63,1.22)],shell_material,"PearlFountain")
	MeshFactory.sphere(n,.24,Vector3(0,1.46,0),magic_mat)

func pearl_lamp(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,ground_point(c)+Vector3(0,0,1.15))
	MeshFactory.cylinder(n,.32,.44,.28,Vector3(0,.14,0),shade_stone)
	MeshFactory.cylinder(n,.13,.21,1.66,Vector3(0,1.0,0),bronze_mat)
	MeshFactory.cylinder(n,.43,.20,.24,Vector3(0,1.95,0),gold_material)
	MeshFactory.sphere(n,.28,Vector3(0,2.21,0),magic_mat)
	var light:=OmniLight3D.new();light.position.y=2.2;light.light_color=Color("#86e0e6")
	light.light_energy=1.3;light.omni_range=7.2;light.shadow_enabled=false
	n.add_child(light);reef_lights.append(light)

func coral(c:Vector2i)->void:
	if grid.is_point_solid(c):return
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c));n.name="ReefCoral_%d_%d"%[c.x,c.y]
	var box:=MeshFactory.solid_box(n,Vector3(1.65,1.45,1.65),Vector3(0,.725,0),stone_mat)
	(box.get_child(0) as MeshInstance3D).hide()
	var mat:=coral_materials[(c.x+c.y)%coral_materials.size()]
	MeshFactory.rugged_rock(n,.74,Vector3(0,.33,0),shade_stone,Vector3(1.2,.65,1.1),c.x*65+c.y)
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(10):
		var a:=float(i)*TAU/10
		var origin:=Vector3(cos(a)*.37,.25,sin(a)*.37)
		var h:=world_rng.randf_range(.47,1.58)
		var middle:=origin+Vector3(cos(a)*.16,h*.50,sin(a)*.16)
		var top:=middle+Vector3(cos(a+.25)*.21,h*.50,sin(a+.25)*.21)
		ExpeditionScenery.append_branch(st,origin,middle,.10,.072,a)
		ExpeditionScenery.append_branch(st,middle,top,.072,.036,a+2)
		for j in range(2):
			var tip:=middle+Vector3(cos(a+float(j)*1.9)*.26,h*.27,sin(a+float(j)*1.9)*.26)
			ExpeditionScenery.append_branch(st,middle,tip,.045,.009,a+float(j))
	MeshFactory.instance(n,st.commit(),mat)

func kelp(c:Vector2i)->void:
	var p:=ground_point(c);var n:=MeshFactory.pivot(self,p);n.name="RibbonKelp_%d_%d"%[c.x,c.y]
	if kelp_material==null:
		var sh:=Shader.new()
		sh.code="""shader_type spatial;
			render_mode cull_disabled;
			void vertex(){float h=max(0.,VERTEX.y); vec3 p=(MODEL_MATRIX*vec4(0.,0.,0.,1.)).xyz;
				VERTEX.x+=sin(TIME*1.1+p.x*.15+VERTEX.y*1.6)*h*h*.115;
				VERTEX.z+=cos(TIME*.9+p.z*.17+VERTEX.y)*h*h*.075;}
			void fragment(){float edge=1.-abs(UV.x-.5)*2.;
				ALBEDO=mix(vec3(.065,.19,.15),vec3(.25,.49,.25),edge)*(.88+.12*sin(UV.y*42.));
				ROUGHNESS=.78;EMISSION=ALBEDO*.035;}
		"""
		kelp_material=ShaderMaterial.new();kelp_material.shader=sh
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(8):
		var a:=float(i)*TAU/8;var side:=Vector3(cos(a),0,sin(a))
		var height:=world_rng.randf_range(.85,2.6)
		var prev:=side*.11
		for j in range(1,8):
			var t:=float(j)/7.0
			var next:=side*(.10+.23*t*t)+Vector3(0,height*t,0)
			var w:=sin(t*PI)*.16+.014
			ExpeditionScenery.polygon(st,PackedVector3Array([prev-side*w,prev+side*w,next+side*w*.95,next-side*w*.95]),Vector3(-side.z,.12,side.x),Color.WHITE,PackedVector2Array([Vector2(0,t-.14),Vector2(1,t-.14),Vector2(1,t),Vector2(0,t)]))
			prev=next
	st.index();var plant:=MeshFactory.instance(n,st.commit(),kelp_material)
	plant.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func build_abyss_court()->void:
	# Clear central arena, named relic columns along the walls.
	for c in [Vector2i(26,9),Vector2i(28,9),Vector2i(26,15),Vector2i(28,15)]:
		grid.set_point_solid(c,true)
		var n:=MeshFactory.pivot(self,ground_point(c))
		MeshFactory.solid_box(n,Vector3(.85,3.4,.85),Vector3(0,1.7,0),shade_stone)
		MeshFactory.cylinder(n,.62,.75,.32,Vector3(0,.16,0),wall_mat)
		MeshFactory.cylinder(n,.37,.53,2.8,Vector3(0,1.65,0),wall_mat)
		MeshFactory.cylinder(n,.58,.37,.32,Vector3(0,3.08,0),gold_material)
		ExpeditionCreatureArt.facet_crystal(MeshFactory.pivot(n,Vector3(0,3.55,0)),"SeaCourtCrystal",.98,.32,magic_mat)

func build_water_volume()->void:
	var env:=Environment.new();env.background_mode=Environment.BG_COLOR
	env.background_color=Color("#123c55")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#8fcad2");env.ambient_light_energy=.55
	env.fog_enabled=true;env.fog_light_color=Color("#286680");env.fog_density=.024
	env.tonemap_mode=Environment.TONE_MAPPER_FILMIC;env.tonemap_white=2.2
	env.adjustment_enabled=true;env.adjustment_saturation=.9;env.adjustment_contrast=1.025
	ExpeditionGraphicsProfile.apply(env,false)
	var we:=WorldEnvironment.new();we.environment=env;add_child(we)
	field_env=env;town_environment=env
	water_sun=DirectionalLight3D.new();daylight=water_sun
	water_sun.rotation_degrees=Vector3(-68,-35,0)
	water_sun.light_color=Color("#92e1de");water_sun.light_energy=.78
	water_sun.shadow_enabled=true;water_sun.directional_shadow_max_distance=57.0
	water_sun.shadow_bias=.06;water_sun.shadow_normal_bias=.21
	add_child(water_sun)
	# A visible moving water surface overhead, not a second fake sky.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,cull_disabled,shadows_disabled;
		void vertex(){VERTEX.y+=sin(VERTEX.x*.28+TIME)*.17+cos(VERTEX.z*.22+TIME*.83)*.11;}
		void fragment(){
			vec2 p=UV*vec2(42.,35.);float wave=sin(p.x+sin(p.y*.8+TIME)*2.+TIME*.9)*.5+.5;
			float glint=pow(.5+.5*cos(p.y*1.6+sin(p.x*.9+TIME)*1.7),7.);
			ALBEDO=mix(vec3(.07,.24,.32),vec3(.20,.49,.56),wave*.6+glint*.25);
		}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	var plane:=PlaneMesh.new();plane.size=Vector2(174,142);plane.subdivide_width=32;plane.subdivide_depth=28
	sea_surface=MeshFactory.instance(self,plane,mat,Vector3(60,13.5,48))
	sea_surface.name="MovingWaterCeiling";sea_surface.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Transparent, soft light shafts anchored at the surface. Geometry, not
	# Forward+-only volumetrics; no screen texture or raymarch on phone.
	var ray_shader:=Shader.new()
	ray_shader.code="""shader_type spatial;
		render_mode unshaded,cull_disabled,blend_mix,depth_draw_never,shadows_disabled;
		void fragment(){float edge=pow(clamp(1.-abs(UV.x-.5)*2.,0.,1.),2.);
			float fade=sin(clamp(UV.y,0.,1.)*3.14159265);
			ALBEDO=vec3(.60,.90,.93);ALPHA=edge*fade*(.033+.012*sin(TIME*.63+UV.y*5.));}
	"""
	var ray_mat:=ShaderMaterial.new();ray_mat.shader=ray_shader
	for i in range(9):
		var p:=Vector3(11+i*12.2,7.3,25.0+sin(i*1.72)*17.0+24.)
		var shaft:=MeshFactory.pivot(self,p);shaft.rotation.z=.19;shaft.rotation.x=-.14;shaft.name="SeaLightShaft_%d"%i
		light_shafts.append(shaft)
		for k in range(2):
			var beam:=QuadMesh.new();beam.size=Vector2(4.5,13.2)
			var visual:=MeshFactory.instance(shaft,beam,ray_mat,Vector3.ZERO,Vector3(0,k*PI*.5,0))
			visual.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func build_fish_schools()->void:
	# A few anatomically detailed fish swim overhead in bounded schools;
	# unlike enemy collisions they're purely living scenery.
	for i in range(12):
		var center:=Vector3(18+float(i%4)*27,3.7+float(i%3)*1.2,28+float(i/4)*21)
		var n:=MeshFactory.pivot(self,center);n.name="SwimmingFish_%02d"%i
		var rig:=ExpeditionUnderseaArt.build_fish(n,i%3,world_rng.randf_range(.44,.85))
		# Merge fins/body only within independent articulated pivots.
		MeshFactory.merge_visuals(rig.body);MeshFactory.merge_visuals(rig.tail)
		for m in n.find_children("*","MeshInstance3D",true,false):
			m.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			m.visibility_range_end=45.0
			m.visibility_range_end_margin=6.0
		sea_fish.append({"node":n,"rig":rig,"center":center,"phase":world_rng.randf_range(0,TAU),"radius":world_rng.randf_range(3.,6.)})

func build_bubbles()->void:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,blend_mix,depth_draw_never,shadows_disabled;
		void fragment(){float f=pow(1.-abs(dot(NORMAL,VIEW)),2.0);
			ALBEDO=vec3(.72,.93,.95);ALPHA=.045+f*.23;}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	var sphere:=SphereMesh.new();sphere.radius=.065;sphere.height=.13;sphere.radial_segments=9;sphere.rings=5
	var mm:=MultiMesh.new();mm.transform_format=MultiMesh.TRANSFORM_3D;mm.mesh=sphere
	mm.instance_count=48
	bubble_positions.resize(mm.instance_count)
	bubble_mesh=MultiMeshInstance3D.new();bubble_mesh.name="RisingAirBubbles";bubble_mesh.multimesh=mm;bubble_mesh.material_override=mat
	bubble_mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(bubble_mesh)
	for c in [Vector2i(6,11),Vector2i(8,13),Vector2i(14,4),Vector2i(20,5),Vector2i(24,19),Vector2i(27,9),Vector2i(10,20),Vector2i(17,21)]:
		bubble_sources.append(ground_point(c)+Vector3(0,.35,0))
	update_bubbles()

func update_bubbles()->void:
	if not is_instance_valid(bubble_mesh):return
	var limit:=bubble_mesh.multimesh.visible_instance_count
	if limit<0:limit=bubble_mesh.multimesh.instance_count
	for i in range(limit):
		var source:=bubble_sources[i%bubble_sources.size()]
		var t:=fposmod(water_time*(.58+float(i%3)*.10)+float(i)*.83,10.)
		var p:=source+Vector3(sin(t*1.8+i)*.16,t,cos(t*1.1+i)*.12)
		var size:=.72+float(i%4)*.26+t*.032
		bubble_positions[i]=p
		bubble_mesh.multimesh.set_instance_transform(i,Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*size),p))

func apply_daylight(minutes:int)->void:
	if not is_instance_valid(water_sun) or field_env==null:return
	var hour:=float(posmod(minutes,1440))/60.
	var brightness:=.29+.71*maxf(0.,sin((hour-6.)*PI/12.))
	water_sun.light_energy=.52+.36*brightness
	water_sun.light_color=Color("#7ba9c9").lerp(Color("#95e6df"),brightness)
	field_env.ambient_light_energy=.42+.14*brightness
	field_env.fog_light_color=Color("#204b67").lerp(Color("#306f84"),brightness)
	for l in reef_lights:l.light_energy=1.45-.33*brightness

func apply_sea_detail()->void:
	var tier:=str(get_meta("graphics_tier","balanced"))
	if tier==sea_detail:return
	sea_detail=tier
	var fish_limit:=6 if tier=="low" else 9 if tier=="balanced" else 12
	var shaft_limit:=3 if tier=="low" else 6 if tier=="balanced" else 9
	var bubbles:=24 if tier=="low" else 36 if tier=="balanced" else 48
	for i in range(sea_fish.size()):sea_fish[i].node.visible=i<fish_limit
	for i in range(light_shafts.size()):light_shafts[i].visible=i<shaft_limit
	if is_instance_valid(bubble_mesh):bubble_mesh.multimesh.visible_instance_count=bubbles

func _process(delta:float)->void:
	super._process(delta)
	water_time+=delta
	apply_sea_detail()
	for item in sea_fish:
		if not item.node.visible:continue
		var phase:float=item.phase+water_time*.37
		var center:Vector3=item.center;var radius:float=item.radius
		var p:=center+Vector3(cos(phase)*radius,sin(phase*1.9)*.36,sin(phase)*radius*.64)
		var n:Node3D=item.node
		n.position=p
		var dir:=Vector3(-sin(phase),.025*cos(phase*1.9),cos(phase)*.64).normalized()
		n.look_at(n.global_position+dir,Vector3.UP)
		ExpeditionUnderseaArt.pose_enemy(item.rig,water_time+item.phase,.5,0.)
	# Update bubbles at a bounded 20 Hz instead of every render frame.
	if fmod(water_time,.05)<delta:update_bubbles()
