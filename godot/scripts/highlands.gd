class_name ExpeditionHighlands
extends ExpeditionWilds
## Authentic uneven mesh terrain with physical slopes and a river canyon.
const SIZE:=Vector2i(45,33)
const ARRIVAL_HIGH:=Vector2i(4,16)
const BRIDGE_ROW:=16
const HIGH_SITES:={"lookout":Vector2i(10,7),"cascade":Vector2i(18,9),"shrine":Vector2i(34,24)}
const HIGH_SPAWNS:={"ram":[Vector2i(9,9),Vector2i(14,15),Vector2i(15,23),Vector2i(30,8)],"wisp":[Vector2i(26,12),Vector2i(30,16),Vector2i(33,21),Vector2i(38,12)],"troll":[Vector2i(37,25)]}
var terrain_body:StaticBody3D
var bridge_body:StaticBody3D
var reveal:Dictionary={}
var canyon_shader:ShaderMaterial

func terrain_height(x:float,z:float)->float:
	var hill:float=1.5+1.35*sin(x*0.047+z*0.021)+0.95*cos(z*0.057-x*0.015)+0.65*sin((x+z)*0.084)
	var plateau:=smoothstep(102.0,158.0,x)*2.6
	var road:=1.0-smoothstep(3.0,13.0,absf(z-64.0))
	# Canyon 12 m wide, banks and bridge line gradually flatten.
	var river:=1.0-smoothstep(4.0,10.0,absf(x-88.0))
	var base:=lerpf(hill+plateau,0.02,road)
	return lerpf(base,-2.1,river)

func ground_height(pos:Vector3)->float:
	var ground:=terrain_height(pos.x,pos.z)
	if absf(pos.x-88.0)<11.2 and absf(pos.z-64.0)<2.1:
		ground=maxf(ground,0.28)
	return ground

func at(c:Vector2i)->Vector3:
	var p:=cell_position(c)
	p.y=ground_height(p)
	return p

func build()->void:
	world_rng.seed=92715
	grid.region=Rect2i(Vector2i.ZERO,SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	wall_mat=MeshFactory.material(Color("#939ca3"),0.94,0,stone_tex)
	wood_mat=MeshFactory.material(Color("#887057"),0.91,0,timber_tex)
	stone_mat=MeshFactory.material(Color("#848e9c"),0.94,0,stone_tex)
	bronze_mat=MeshFactory.material(Color("#b8aa7b"),0.5,0.6)
	magic_mat=MeshFactory.glow(Color("#82c7ed"),0.9)
	foliage=MeshFactory.material(Color("#345851"),0.96)
	for y in range(SIZE.y):
		for x in range(SIZE.x):
			if x==0 or x==44 or y==0 or y==32 or (x>=21 and x<=23 and y!=BRIDGE_ROW):
				grid.set_point_solid(Vector2i(x,y),true)
	build_terrain()
	build_water()
	build_bridge()
	# The visible canyon is blocked along every cell except the physical bridge.
	for entry in [[Vector3(88,-0.5,31),Vector3(12,9,62)],[Vector3(88,-0.5,97),Vector3(12,9,62)],[Vector3(0,3,64),Vector3(1.0,14,132)],[Vector3(176,3,64),Vector3(1.0,14,132)],[Vector3(88,3,0),Vector3(180,14,1.0)],[Vector3(88,3,128),Vector3(180,14,1.0)]]:
		var body:=MeshFactory.solid_box(self,entry[1],entry[0],stone_mat)
		(body.get_child(0) as MeshInstance3D).hide()
	# Distant stratified ridges and snowcaps create true parallax.
	for i in range(28):
		var angle:=float(i)*TAU/28.0
		var center:=Vector3(88+cos(angle)*113,-4,64+sin(angle)*94)
		var radius:=world_rng.randf_range(14,26)
		ExpeditionScenery.mountain(self,center,radius*1.18,radius*1.32,92715+i*29,true)
	for c in [Vector2i(7,5),Vector2i(10,11),Vector2i(13,8),Vector2i(15,5),Vector2i(17,12),Vector2i(8,23),Vector2i(13,26),Vector2i(18,21),Vector2i(19,27),Vector2i(25,6),Vector2i(29,10),Vector2i(32,7),Vector2i(36,9),Vector2i(39,5),Vector2i(25,23),Vector2i(30,25),Vector2i(35,28),Vector2i(40,22),Vector2i(41,28)]:
		pine(c)
	for c in [Vector2i(6,10),Vector2i(12,4),Vector2i(16,8),Vector2i(18,8),Vector2i(19,19),Vector2i(26,5),Vector2i(31,11),Vector2i(37,8),Vector2i(33,25),Vector2i(40,26),Vector2i(36,30)]:
		cliff_rock(c)
	var guide_cell:=Vector2i(5,16)
	npc(guide_cell,"highland_guide","Исса · проводник перевала",Color("#6a8199"),Vector3.ZERO)
	var npc_info:Dictionary=npcs.highland_guide
	npc_info.node.position.y=ground_height(npc_info.node.position)
	npc_info.home=npc_info.node.position
	npc_info.entry.pos=npc_info.node.position
	high_service(Vector2i(3,16),"exit_highlands","Обратно в лесные угодья")
	high_service(Vector2i(42,16),"enter_moonwood","Дорога в Лунолесье")
	high_service(Vector2i(4,17),"camp","Горное убежище")
	high_service(Vector2i(6,16),"altar","Алтарь горного ремесла")
	for id in HIGH_SITES:
		high_service(HIGH_SITES[id],"visit_highland:"+id,ExpeditionState.HIGHLAND_LOCATIONS[id])
	for id in ExpeditionResources.HIGH_NODES:
		add_resource(id,at(ExpeditionResources.HIGH_NODES[id][1]))
	build_shrine()
	build_waterfall()
	ExpeditionGroundCover.build(self,92716,[[Vector2(0,64),Vector2(176,64)]],
		[Rect2(75,0,26,128),Rect2(10,55,24,20)],true,true)
	environment_outside()
	for child in get_children():
		if child is WorldEnvironment:
			field_env=child.environment
	apply_daylight(480)
	daylight.directional_shadow_max_distance=70.0
	for kind in HIGH_SPAWNS:
		for c in HIGH_SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new()
			add_child(mob)
			mob.setup(kind,c,self)
			field_mobs.append(mob)

func build_terrain()->void:
	var verts:=PackedVector3Array()
	var normals:=PackedVector3Array()
	var uvs:=PackedVector2Array()
	var indices:=PackedInt32Array()
	# 2 m grid sampling, smooth analytic normals; actual rigid concave mesh.
	var nx:=91
	var nz:=67
	for z in range(nz):
		for x in range(nx):
			var px:=float(x*2)-2.0
			var pz:=float(z*2)-2.0
			verts.append(Vector3(px,terrain_height(px,pz),pz))
			var dx:=(terrain_height(px+0.25,pz)-terrain_height(px-0.25,pz))/0.5
			var dz:=(terrain_height(px,pz+0.25)-terrain_height(px,pz-0.25))/0.5
			normals.append(Vector3(-dx,1,-dz).normalized())
			uvs.append(Vector2(px/8.0,pz/8.0))
	for z in range(nz-1):
		for x in range(nx-1):
			var i:=z*nx+x
			indices.append_array(PackedInt32Array([i,i+1,i+nx,i+1,i+nx+1,i+nx]))
	var arrays:Array=[]
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=verts
	arrays[Mesh.ARRAY_NORMAL]=normals
	arrays[Mesh.ARRAY_TEX_UV]=uvs
	arrays[Mesh.ARRAY_INDEX]=indices
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled;
		uniform sampler2D grass_photo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
		uniform sampler2D stone_photo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
		varying vec3 wp;
		varying float slope;
		float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p); f=f*f*(3.0-2.0*f);
			return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; slope=1.0-NORMAL.y;}
		void fragment(){float grain=n(wp.xz*1.7);float large=n(wp.xz*.09);
			vec3 moss=mix(vec3(.21,.32,.25),vec3(.39,.45,.32),large);
			vec3 granite=mix(vec3(.30,.34,.39),vec3(.52,.56,.58),grain);
			float stone=smoothstep(.22,.6,slope)+smoothstep(2.4,4.2,wp.y)*.65;
			vec3 grass_tex=texture(grass_photo,wp.xz*.25).rgb;
			vec3 rock_tex=texture(stone_photo,wp.xz*.31+wp.yy*.07).rgb;
			vec3 color=mix(moss*.52+grass_tex*.65,granite*.45+rock_tex*.72,clamp(stone,0.,1.));
			float snow=smoothstep(3.8,5.5,wp.y+large*.7);
			color=mix(color,vec3(.73,.81,.85),snow*.86);
			float road=1.0-smoothstep(1.8,3.8,abs(wp.z-64.0));
			ALBEDO=mix(color,vec3(.43,.36,.28),road*.82)*(.85+.23*grain);
			ROUGHNESS=.98;}
	"""
	var mat:=ShaderMaterial.new()
	mat.shader=shader
	mat.set_shader_parameter("grass_photo",preload("res://assets/terrain-grass.webp"))
	mat.set_shader_parameter("stone_photo",stone_tex)
	terrain_body=StaticBody3D.new()
	terrain_body.collision_layer=1
	terrain_body.collision_mask=0
	add_child(terrain_body)
	MeshFactory.instance(terrain_body,mesh,mat)
	var collider:=CollisionShape3D.new()
	var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
	shape.backface_collision=true
	collider.shape=shape
	terrain_body.add_child(collider)

func build_water()->void:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled;
		void fragment(){
			float w=sin(UV.y*80.0-TIME*3.0+sin(UV.x*18.0+TIME)*2.5)*.5+.5;
			float rip=sin(UV.x*43.0+UV.y*35.0-TIME*5.0)*.5+.5;
			ALBEDO=mix(vec3(.08,.27,.39),vec3(.40,.70,.79),w*.48+rip*.15);
			METALLIC=.15; ROUGHNESS=.24; EMISSION=vec3(.012,.036,.048);}
	"""
	canyon_shader=ShaderMaterial.new()
	canyon_shader.shader=shader
	var water:=PlaneMesh.new()
	water.size=Vector2(12,128)
	MeshFactory.instance(self,water,canyon_shader,Vector3(88,-0.82,64))
	# Boulders along visible banks, avoiding bridge entrances.
	for z in range(7,126,9):
		if abs(z-64)<8:
			continue
		for side in [-1,1]:
			var x:=88.0+float(side)*8.0
			MeshFactory.rugged_rock(self,world_rng.randf_range(.7,1.5),Vector3(x,terrain_height(x,z)+.4,float(z)),stone_mat,Vector3(1.0,.7,1.3),z*71+side)

func build_bridge()->void:
	bridge_body=MeshFactory.solid_box(self,Vector3(22.5,0.24,4.0),Vector3(88,0.16,64),wood_mat)
	for side in [-1,1]:
		var ramp:=MeshFactory.solid_box(self,Vector3(2.0,0.12,4.0),Vector3(88+side*12.0,0.11,64),wood_mat)
		ramp.rotation.z=-side*0.13
	for i in range(30):
		MeshFactory.box(self,Vector3(0.71,0.08,4.1),Vector3(77.25+i*0.75,0.315,64),MeshFactory.material(Color("#8d7455").lerp(Color("#b29873"),float(i%5)/5.0),0.84,0,timber_tex))
	for side in [-1,1]:
		var z:float=64.0+float(side)*2.0
		MeshFactory.solid_box(self,Vector3(22.5,0.18,0.15),Vector3(88,1.15,z),wood_mat)
		for i in range(9):
			MeshFactory.solid_box(self,Vector3(0.16,1.20,0.16),Vector3(77+i*2.75,0.90,z),wood_mat)

func pine(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,at(c))
	var h:=world_rng.randf_range(4.5,7.2)
	MeshFactory.solid_box(n,Vector3(.48,h,.48),Vector3(0,h*.5,0),wood_mat).get_child(0).hide()
	ExpeditionScenery.contact(n,self,n.position,1.15,.84)
	ExpeditionScenery.tree(n,h,wood_mat,c.x*71+c.y*193+92715,true)

func cliff_rock(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,at(c))
	MeshFactory.solid_box(n,Vector3(2.8,2.5,2.8),Vector3(0,1.25,0),stone_mat).get_child(0).hide()
	for j in range(4):
		var mesh:=MeshFactory.rugged_rock(n,world_rng.randf_range(.7,1.5),Vector3(-.9+j*.6,.6+j*.15,.1*j),stone_mat,Vector3(1.15,1.6,.9),c.x*71+c.y+j)
		mesh.rotation=Vector3(0.31*j,0.66*j,-0.13*j)

func high_service(c:Vector2i,id:String,caption:String)->void:
	service(c,id,caption)
	var rec:Dictionary=interactables.back()
	var node:Node3D=get_child(get_child_count()-1)
	node.position.y=ground_height(node.position)
	rec.pos=node.position

func build_shrine()->void:
	var p:=at(HIGH_SITES.shrine)
	var n:=MeshFactory.pivot(self,p)
	MeshFactory.cylinder(n,2.4,2.65,0.31,Vector3(0,0.13,0),wall_mat)
	for i in range(6):
		var angle:=float(i)*TAU/6
		MeshFactory.cylinder(n,0.35,0.46,2.5,Vector3(cos(angle)*2.1,1.18,sin(angle)*2.1),stone_mat,Vector3(0.04*sin(angle),0,-0.03*cos(angle)))
	MeshFactory.sphere(n,0.36,Vector3(0,1.23,0),magic_mat,Vector3(0.8,1.5,0.8))
	var light:=OmniLight3D.new()
	light.light_color=Color("#83ccf1")
	light.light_energy=1.2
	light.omni_range=7
	light.position.y=1.7
	n.add_child(light)

func build_waterfall()->void:
	# A real 3D luminous cascade with animated flowing material, on the bank.
	var n:=MeshFactory.pivot(self,Vector3(84.5,-0.8,36))
	MeshFactory.sphere(n,2.4,Vector3(-1.6,2.1,0),stone_mat,Vector3(1.1,1.7,1.2))
	var waterfall:=QuadMesh.new()
	waterfall.size=Vector2(2.4,5.0)
	MeshFactory.instance(n,waterfall,canyon_shader,Vector3(0,2.5,-1.2),Vector3(0,0,0))
	for i in range(6):
		MeshFactory.sphere(n,0.27,Vector3(-1.2+i*.45,0.18,-1.1),MeshFactory.glow(Color("#a9d8e6"),0.15),Vector3(1.2,0.6,1.0))

func sync_highlands(s:ExpeditionState)->void:
	if s.highland_boss:
		for mob in field_mobs:
			if mob.kind=="troll":
				mob.live=false
				mob.respawn=-1
				mob.hide()
				mob.collision_layer=0
				mob.collision_mask=0
