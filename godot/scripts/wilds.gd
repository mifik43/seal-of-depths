class_name ExpeditionWilds
extends ExpeditionFrontier
## Wide open, three-biome training region. Fixed grid matches all substantive
## obstacles; decorative perimeter hills and vegetation remain out of paths.
const WILD_SIZE:=ExpeditionBuildRules.WORLD_SIZE
const WILD_ARRIVAL:=Vector2i(4,14)
const SPAWNS:={
	"wolf":[Vector2i(12,7),Vector2i(15,9),Vector2i(12,10),Vector2i(17,6),Vector2i(38,7),Vector2i(42,8),Vector2i(46,6)],
	"bog":[Vector2i(15,21),Vector2i(18,23),Vector2i(22,21),Vector2i(21,25),Vector2i(30,37),Vector2i(34,38),Vector2i(32,32)],
	"bandit":[Vector2i(28,9),Vector2i(31,11),Vector2i(29,15),Vector2i(55,23),Vector2i(57,25),Vector2i(56,28)]
}
const DISCOVERY_CELLS:={"grove":Vector2i(13,8),"marsh":Vector2i(18,20),"ruins":Vector2i(29,12),"ridge":Vector2i(43,7),"quarry":Vector2i(52,6),"south":Vector2i(36,36)}
var field_mobs:Array[ExpeditionWildMob]=[]
var world_rng:=RandomNumberGenerator.new()
var soil:StandardMaterial3D
var structures:Dictionary={}
var preview:MeshInstance3D
var field_env:Environment
var clock_last:int=-1

func build()->void:
	world_rng.seed=47363
	grid.region=Rect2i(Vector2i.ZERO,WILD_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	wall_mat=MeshFactory.material(Color("#a5a097"),0.94,0,stone_tex)
	wood_mat=MeshFactory.material(Color("#795b3e"),0.94,0,timber_tex)
	stone_mat=MeshFactory.material(Color("#90938c"),0.98,0,stone_tex)
	bronze_mat=MeshFactory.material(Color("#bba26c"),0.51,0.5)
	magic_mat=MeshFactory.glow(Color("#b8e4d6"),0.7)
	foliage=MeshFactory.material(Color("#49764a"),0.98)
	soil=MeshFactory.material(Color("#a19779"),0.97,0,paving_tex,Vector3(5,1,1))
	# Texture-free procedural ground shader gives continuous mottled grass,
	# rather than stretching paving stones across a field.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode diffuse_burley;
		varying vec3 world_pos;
		float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p); f=f*f*(3.0-2.0*f);
			return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
		void vertex(){world_pos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){float a=n(world_pos.xz*0.17);float b=n(world_pos.xz*2.7);float c=n(world_pos.xz*14.0);
			ALBEDO=mix(vec3(0.22,0.31,0.12),vec3(0.37,0.45,0.22),a)* (0.78+0.27*b+0.12*c);
			ROUGHNESS=0.98;}
	"""
	var field_mat:=ShaderMaterial.new()
	field_mat.shader=shader
	var land:=MeshFactory.solid_box(self,Vector3(244,0.5,172),Vector3(120,-0.25,84),MeshFactory.material(Color("#64734a")))
	(land.get_child(0) as MeshInstance3D).material_override=field_mat
	# Boundaries are physical low rock ridges with scenic terrain beyond.
	for y in range(WILD_SIZE.y):
		for x in range(WILD_SIZE.x):
			if x==0 or x==60 or y==0 or y==42:
				grid.set_point_solid(Vector2i(x,y),true)
	for entry in [[Vector3(0,1.6,84),Vector3(1.5,3.2,172)],[Vector3(240,1.6,84),Vector3(1.5,3.2,172)],[Vector3(120,1.6,0),Vector3(244,3.2,1.5)],[Vector3(120,1.6,168),Vector3(244,3.2,1.5)]]:
		var barrier:=MeshFactory.solid_box(self,entry[1],entry[0],stone_mat)
		(barrier.get_child(0) as MeshInstance3D).hide()
	for i in range(32):
		var angle:=float(i)*TAU/32.0
		var radius:=world_rng.randf_range(12,25)
		var pos:=Vector3(120+cos(angle)*143,-3.0,84+sin(angle)*105)
		MeshFactory.sphere(self,radius,pos,MeshFactory.material(Color("#64795c").lerp(Color("#8d9073"),world_rng.randf())),Vector3(1.5,0.7,1.0))
	# Curving paths through a camp and three distinct destinations.
	path([Vector3(8,0.02,56),Vector3(24,0.02,56),Vector3(45,0.02,43),Vector3(56,0.02,33),Vector3(78,0.02,41),Vector3(116,0.02,48)],2.9)
	path([Vector3(24,0.025,56),Vector3(43,0.025,66),Vector3(60,0.025,78),Vector3(74,0.025,81)],2.5)
	path([Vector3(116,0.026,48),Vector3(148,0.026,46),Vector3(168,0.026,28),Vector3(205,0.026,25)],2.8)
	path([Vector3(74,0.027,81),Vector3(100,0.027,112),Vector3(143,0.027,144),Vector3(190,0.027,128),Vector3(222,0.027,112)],2.8)
	for c in ExpeditionBuildRules.TREES:
		broadleaf(c)
	for c in ExpeditionBuildRules.ROCKS:
		boulder(c)
	for c in ExpeditionBuildRules.CRATES:
		crate(c)
	# Shallow lake: no invisible shortcut; a low shoreline matches its grid.
	for y in range(22,25):
		for x in range(15,18):
			grid.set_point_solid(Vector2i(x,y),true)
	var water_mat:=MeshFactory.material(Color("#487f89"),0.24,0.12)
	MeshFactory.cylinder(self,6.1,6.1,0.035,Vector3(64,0.035,92),water_mat)
	for y in range(22,25):
		for x in range(15,18):
			var c:=Vector2i(x,y)
			var body:=MeshFactory.solid_box(self,Vector3(3.95,0.48,3.95),cell_position(c)+Vector3(0,0.24,0),stone_mat)
			(body.get_child(0) as MeshInstance3D).hide()
	# Lookout camp, awning, lanterns and inhabited settlements.
	tent(Vector2i(3,12))
	tent(Vector2i(6,12))
	npc(Vector2i(5,14),"hunter","Эрвин · охотничьи задания",Color("#56734b"),Vector3(0.5,0,0))
	npc(Vector2i(6,15),"merchant","Мира · караван",Color("#836b51"),Vector3.ZERO)
	service(Vector2i(3,14),"exit_wilds","Развилка · Гавань / Катакомбы")
	service(Vector2i(4,13),"camp","Костёр · отдых")
	service(Vector2i(6,13),"altar","Полевое ремесло")
	for id in DISCOVERY_CELLS:
		service(DISCOVERY_CELLS[id],"discover:"+id,ExpeditionState.LOCATIONS[id])
	# Stone arches and collapsed watchtower, not a row of cubes.
	var tower:=MeshFactory.pivot(self,cell_position(Vector2i(30,13)))
	grid.set_point_solid(Vector2i(30,13),true)
	var stone_body:=MeshFactory.solid_box(tower,Vector3(2.4,4.0,2.4),Vector3(0,2,0),stone_mat)
	(stone_body.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(tower,1.9,2.2,5.0,Vector3(0,2.5,0),wall_mat)
	for j in range(8):
		var rad:=float(j)*TAU/8
		MeshFactory.box(tower,Vector3(0.65,0.65,0.6),Vector3(cos(rad)*1.6,5.23,sin(rad)*1.6),wall_mat,Vector3(0,-rad,0))
	npc(Vector2i(37,14),"settler","Леона · мастер лагеря",Color("#98764f"),Vector3.ZERO)
	service(Vector2i(38,14),"build_plot","Северный участок · строительство")
	service(Vector2i(58,19),"enter_highlands","Северный перевал · путь в горы")
	service(Vector2i(8,29),"build_plot","Южный участок · строительство")
	service(Vector2i(35,35),"camp","Южный костёр")
	for id in ExpeditionResources.WILD_NODES:
		add_resource(id,cell_position(ExpeditionResources.WILD_NODES[id][1]))
	grass_clumps()
	environment_outside()
	for child in get_children():
		if child is WorldEnvironment:
			field_env=child.environment
	apply_daylight(480)
	for kind in SPAWNS:
		for cell in SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new()
			add_child(mob)
			mob.setup(kind,cell,self)
			field_mobs.append(mob)

func apply_daylight(minutes:int)->void:
	var minute:int=minutes%1440
	if minute==clock_last or not is_instance_valid(daylight):
		return
	clock_last=minute
	var hour:=float(minute)/60.0
	var sun:=maxf(0.0,sin((hour-6.0)*PI/12.0))
	daylight.rotation_degrees=Vector3(-maxf(8.0,65.0*sun),-36+(hour-12.0)*10.0,0)
	daylight.light_energy=0.09+1.12*sun
	daylight.light_color=Color("#9ab6de").lerp(Color("#ffe3c3"),sun)
	if field_env!=null:
		field_env.ambient_light_color=Color("#7f9bbb").lerp(Color("#c1cbd2"),sun)
		field_env.ambient_light_energy=0.30+0.38*sun
		field_env.fog_light_color=Color("#4a5b82").lerp(Color("#a2adb0"),sun)
		if field_env.sky and field_env.sky.sky_material is ProceduralSkyMaterial:
			var sky:=field_env.sky.sky_material as ProceduralSkyMaterial
			sky.sky_top_color=Color("#131d38").lerp(Color("#456b91"),sun)
			sky.sky_horizon_color=Color("#40506b").lerp(Color("#d6c6a1"),sun)
			sky.ground_horizon_color=Color("#35483f").lerp(Color("#a8b48d"),sun)

func path(points:Array,width:float)->void:
	var curve:=Curve3D.new()
	curve.bake_interval=1.0
	for p in points:
		curve.add_point(p)
	var baked:=curve.get_baked_points()
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(baked.size()-1):
		var a:Vector3=baked[i]
		var b:Vector3=baked[i+1]
		var side:=Vector3(-(b.z-a.z),0,b.x-a.x).normalized()*width*0.5
		for v in [a-side,a+side,b+side,a-side,b+side,b-side]:
			st.set_normal(Vector3.UP)
			st.set_uv(Vector2(v.x,v.z)*0.25)
			st.add_vertex(v)
	var mesh:=st.commit()
	MeshFactory.instance(self,mesh,soil)

func broadleaf(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var h:=world_rng.randf_range(3.8,5.8)
	var body:=MeshFactory.solid_box(n,Vector3(0.68,h,0.68),Vector3(0,h/2,0),wood_mat)
	(body.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(n,0.20,0.44,h,Vector3(0,h/2,0),wood_mat)
	for i in range(3):
		var dir:=float(i)*TAU/3.0
		MeshFactory.cylinder(n,0.095,0.16,1.7,Vector3(cos(dir)*0.65,h-1.0,sin(dir)*0.65),wood_mat,Vector3(sin(dir)*0.75,0,-cos(dir)*0.75))
		var color:=Color("#426b39").lerp(Color("#779850"),world_rng.randf())
		MeshFactory.sphere(n,world_rng.randf_range(1.45,2.0),Vector3(cos(dir)*1.3,h-0.1,sin(dir)*1.3),MeshFactory.material(color,0.96),Vector3(1.1,0.85,1.05))
	MeshFactory.sphere(n,1.6,Vector3(0,h+0.75,0),foliage,Vector3(1.2,0.9,1.0))
	register_structure(c,"tree",n,true)

func boulder(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var b:=MeshFactory.solid_box(n,Vector3(2.7,1.7,2.45),Vector3(0,0.85,0),stone_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	for i in range(3):
		var mesh:=MeshFactory.rugged_rock(n,world_rng.randf_range(0.85,1.28),Vector3((i-1)*0.62,0.63+0.13*i,0.24*i),stone_mat,Vector3(1.15,0.83,0.95),c.x+c.y+i)
		mesh.rotation=Vector3(0.4*i,0.7*i,0.16*i)
	register_structure(c,"rock",n,true)

func tent(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var fabric:=MeshFactory.material(Color("#ad9871"),0.91,0,timber_tex)
	var b:=MeshFactory.solid_box(n,Vector3(3.0,2.0,3.0),Vector3(0,1,0),wood_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	for side in [-1,1]:
		MeshFactory.box(n,Vector3(2.25,0.08,3.8),Vector3(side*0.94,1.55,0),fabric,Vector3(0,0,-side*0.63))
		for z in [-1.6,1.6]:
			MeshFactory.cylinder(n,0.055,0.075,2.18,Vector3(side*1.35,1.09,z),wood_mat)
	MeshFactory.cylinder(n,0.08,0.10,3.2,Vector3(0,1.6,0),wood_mat,Vector3(PI/2,0,0))

func grass_clumps()->void:
	var mm:=MultiMesh.new()
	mm.transform_format=MultiMesh.TRANSFORM_3D
	mm.use_colors=true
	var blade:=PrismMesh.new()
	blade.size=Vector3(0.10,0.40,0.05)
	var mat:=StandardMaterial3D.new()
	mat.vertex_color_use_as_albedo=true
	mat.roughness=1.0
	mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	blade.material=mat
	mm.mesh=blade
	var transforms:Array[Transform3D]=[]
	for i in range(4200):
		var p:=Vector3(world_rng.randf_range(4,236),0.17,world_rng.randf_range(4,164))
		var cell:=world_cell(p)
		if grid.is_point_solid(cell) or absf(p.z-56)<2.9 or p.x<26:
			continue
		var basis:=Basis(Vector3.UP,world_rng.randf_range(0,TAU)).scaled(Vector3(1,world_rng.randf_range(0.55,1.45),1))
		transforms.append(Transform3D(basis,p))
	mm.instance_count=transforms.size()
	for i in range(transforms.size()):
		mm.set_instance_transform(i,transforms[i])
		mm.set_instance_color(i,Color("#4c6b36").lerp(Color("#a3ae57"),world_rng.randf()))
	var holder:=MultiMeshInstance3D.new()
	holder.multimesh=mm
	holder.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(holder)

func crate(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(1.0,0.9,1.0),Vector3(0,0.45,0),wood_mat)
	for x in [-0.38,0.38]:
		MeshFactory.box(n,Vector3(0.12,0.98,1.05),Vector3(x,0.45,0),bronze_mat)
	register_structure(c,"crate",n,true)

func register_structure(c:Vector2i,kind:String,n:Node3D,natural:bool)->void:
	var def:Dictionary=ExpeditionBuildRules.NATURAL[kind] if natural else ExpeditionBuildRules.BLUEPRINTS[kind]
	structures[ExpeditionBuildRules.cell_key(c)]={"kind":kind,"cell":c,"node":n,"hp":def.hp,"natural":natural}

func remove_structure(key:String)->void:
	if not structures.has(key):
		return
	var rec:Dictionary=structures[key]
	structures.erase(key)
	grid.set_point_solid(rec.cell,false)
	var node:Node3D=rec.node
	# Disable collisions immediately, remove visual after impact.
	for body in node.find_children("*","StaticBody3D",true,false):
		body.collision_layer=0
	var tween:=node.create_tween()
	tween.tween_property(node,"scale",Vector3(0.15,0.12,0.15),0.20)
	tween.tween_callback(node.queue_free)

func sync_construction(s:ExpeditionState)->void:
	for key in s.world_destroyed:
		if structures.has(key):
			var rec:Dictionary=structures[key]
			grid.set_point_solid(rec.cell,false)
			rec.node.free()
			structures.erase(key)
	for key in s.buildings:
		if not structures.has(key):
			spawn_building(s.buildings[key],ExpeditionBuildRules.parse_cell(key))

func spawn_building(kind:String,c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	var def:Dictionary=ExpeditionBuildRules.BLUEPRINTS[kind]
	grid.set_point_solid(c,def.solid)
	match kind:
		"floor":
			MeshFactory.box(n,Vector3(3.75,0.12,3.75),Vector3(0,0.06,0),wood_mat)
			for i in range(7):
				MeshFactory.box(n,Vector3(0.025,0.025,3.8),Vector3(-1.5+i*0.5,0.135,0),bronze_mat)
		"wall":
			MeshFactory.solid_box(n,Vector3(3.8,2.4,0.65),Vector3(0,1.2,0),wall_mat)
			for y in [0.2,1.2,2.2]:
				MeshFactory.box(n,Vector3(3.85,0.16,0.70),Vector3(0,y,0),stone_mat)
		"fence":
			var body:=MeshFactory.solid_box(n,Vector3(3.8,1.52,0.34),Vector3(0,0.76,0),wood_mat)
			(body.get_child(0) as MeshInstance3D).hide()
			for i in range(7):
				MeshFactory.cylinder(n,0.04,0.16,1.55,Vector3(-1.5+i*0.5,0.775,0),wood_mat)
			MeshFactory.box(n,Vector3(3.85,0.14,0.23),Vector3(0,0.6,0),wood_mat)
		"campfire":
			for i in range(8):
				var a:=float(i)*TAU/8
				MeshFactory.sphere(n,0.17,Vector3(cos(a)*0.45,0.16,sin(a)*0.45),stone_mat)
			MeshFactory.cylinder(n,0.04,0.25,0.6,Vector3(0,0.43,0),MeshFactory.glow(Color("#ff9a4f"),2.0))
			var light:=OmniLight3D.new()
			light.light_color=Color("#ffb96a")
			light.light_energy=1.3
			light.omni_range=6
			n.add_child(light)
			interactables.append({"id":"built_camp:"+ExpeditionBuildRules.cell_key(c),"pos":n.position,"title":"Построенный костёр · отдых"})
		"tent":
			var fabric:=MeshFactory.material(Color("#9c8862"),0.94)
			MeshFactory.solid_box(n,Vector3(2.6,1.55,2.5),Vector3(0,0.77,0),wood_mat).get_child(0).hide()
			for side in [-1,1]:
				MeshFactory.box(n,Vector3(2.12,0.12,3.2),Vector3(side*0.9,1.35,0),fabric,Vector3(0,0,-side*0.7))
		"sawmill":
			MeshFactory.solid_box(n,Vector3(2.5,0.82,1.3),Vector3(0,0.41,0),wood_mat)
			for x in [-0.75,0.65]:
				MeshFactory.cylinder(n,0.18,0.18,1.75,Vector3(x,0.99,0),wood_mat,Vector3(PI/2,0,0))
			MeshFactory.box(n,Vector3(1.35,0.08,0.22),Vector3(0,1.13,-0.42),bronze_mat)
		"forge":
			MeshFactory.solid_box(n,Vector3(1.8,1.25,1.65),Vector3(0,0.63,0),wall_mat)
			MeshFactory.box(n,Vector3(1.45,0.13,1.28),Vector3(0,1.33,0),MeshFactory.glow(Color("#ed874b"),1.1))
			MeshFactory.cylinder(n,0.35,0.42,1.4,Vector3(0.55,1.9,0.35),wall_mat)
			MeshFactory.box(n,Vector3(0.85,0.20,0.46),Vector3(-0.25,1.53,-0.52),bronze_mat)
		"storehouse":
			MeshFactory.solid_box(n,Vector3(1.7,0.78,1.12),Vector3(0,0.39,0),wood_mat)
			MeshFactory.box(n,Vector3(1.76,0.21,1.16),Vector3(0,0.9,0),wood_mat)
			for x in [-0.57,0.57]:
				MeshFactory.box(n,Vector3(0.15,0.95,1.19),Vector3(x,0.5,0),bronze_mat)
			MeshFactory.box(n,Vector3(0.22,0.25,0.09),Vector3(0,0.71,-0.60),bronze_mat)
		"cookpot":
			for i in range(3):
				var a:=float(i)*TAU/3
				MeshFactory.cylinder(n,0.05,0.06,1.5,Vector3(cos(a)*0.4,0.78,sin(a)*0.4),wood_mat,Vector3(sin(a)*0.18,0,-cos(a)*0.18))
			MeshFactory.cylinder(n,0.44,0.29,0.38,Vector3(0,0.82,0),stone_mat)
			MeshFactory.sphere(n,0.27,Vector3(0,0.22,0),MeshFactory.glow(Color("#ff994a"),1.1),Vector3(1.0,0.7,1.0))
	if kind in ["sawmill","forge","cookpot","storehouse"]:
		interactables.append({"id":("built_store:" if kind=="storehouse" else "built_station:")+ExpeditionBuildRules.cell_key(c),"pos":n.position,"title":str(def.name)+" · использовать"})
	register_structure(c,kind,n,false)

func strike_structure(key:String,damage:int,s:ExpeditionState)->String:
	if not structures.has(key):
		return ""
	var rec:Dictionary=structures[key]
	if rec.natural:
		var tool:=ExpeditionResources.natural_tool(rec.kind)
		if tool!="" and s.quantity(tool)==0:return "Нужен инструмент: "+ExpeditionResources.TOOLS[tool]
	rec.hp=maxi(0,int(rec.hp)-maxi(1,damage))
	var def:Dictionary=ExpeditionBuildRules.NATURAL[rec.kind] if rec.natural else ExpeditionBuildRules.BLUEPRINTS[rec.kind]
	if rec.hp>0:
		return "%s · прочность %d/%d"%[def.name,rec.hp,def.hp]
	var success:bool=s.break_natural(rec.cell) if rec.natural else s.demolish(rec.cell)
	if not success:
		rec.hp=1
		return "Сначала освободи склад или рюкзак; объект пока нельзя разобрать."
	for i in range(interactables.size()-1,-1,-1):
		if interactables[i].id in ["built_camp:"+key,"built_station:"+key,"built_store:"+key]:
			interactables.remove_at(i)
	remove_structure(key)
	return def.name+" разрушен"+(" · материал в рюкзаке" if rec.natural else " · участок свободен")

func legal_location(c:Vector2i,s:ExpeditionState,kind:String,player_pos:Vector3)->bool:
	if not grid.is_in_boundsv(c) or grid.is_point_solid(c) or not s.can_build(kind,c):
		return false
	var p:=cell_position(c)
	if Vector2(p.x-player_pos.x,p.z-player_pos.z).length()<2.4 or p.distance_to(player_pos)>7:
		return false
	for mob in field_mobs:
		if mob.live and mob.position.distance_to(p)<2.5:
			return false
	for item in interactables:
		if item.pos.distance_to(p)<2.5:
			return false
	return true

func show_preview(c:Vector2i,valid:bool)->void:
	if not is_instance_valid(preview):
		preview=MeshFactory.box(self,Vector3(3.7,0.12,3.7),Vector3.ZERO,MeshFactory.material(Color("#a6e3aa")))
	preview.show()
	preview.position=cell_position(c)+Vector3(0,0.08,0)
	var mat:=preview.material_override as StandardMaterial3D
	mat.albedo_color=Color(0.2,0.95,0.4,0.45) if valid else Color(0.95,0.2,0.2,0.45)
	mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA

func hide_preview()->void:
	if is_instance_valid(preview):
		preview.hide()
