class_name ExpeditionFrontier
extends ExpeditionDungeon
## Continuous walkable district. Roads and two settlements are native meshes.
## The mine/second gate use the same physical grid and enemy controller.
const FRONTIER_SIZE:=Vector2i(23,19)
const ARRIVAL:=Vector2i(3,10)
const MINE:=Vector2i(15,4)
const CITY_GATE:=Vector2i(19,10)
const CITY_CENTER:=Vector2i(21,10)
const ORE_CELL:=Vector2i(16,3)
const HERBS_CELL:=Vector2i(10,14)
const BOSS_CELL:=Vector2i(15,5)
var villagers:Array[Dictionary]=[]
var gather_models:Dictionary={}
var gate_node:Node3D
var city_barrier:CollisionShape3D
var daylight:DirectionalLight3D
var elapsed_world:float=0.0
var grass:StandardMaterial3D
var roof_mat:StandardMaterial3D
var foliage:StandardMaterial3D
var water:StandardMaterial3D

func build()->void:
	wall_mat=MeshFactory.material(Color("#a9a397"),0.96,0,stone_tex,Vector3(2,2,1))
	stone_mat=MeshFactory.material(Color("#969994"),0.95,0,paving_tex)
	wood_mat=MeshFactory.material(Color("#a38a6a"),0.90,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#99754a"),0.50,0.5)
	magic_mat=MeshFactory.glow(Color("#b8e3d3"),0.85)
	grass=MeshFactory.material(Color("#727e48"),0.97,0,paving_tex,Vector3(23,19,1))
	roof_mat=MeshFactory.material(Color("#584641"),0.94,0,timber_tex)
	foliage=MeshFactory.material(Color("#517248"),0.93)
	water=MeshFactory.material(Color("#588e99"),0.20,0.08)
	grid.region=Rect2i(Vector2i.ZERO,FRONTIER_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	# Outer boundaries and a genuine stone wall partition the second city.
	MeshFactory.solid_box(self,Vector3(92,0.4,76),Vector3(44,-0.2,36),grass)
	for y in range(FRONTIER_SIZE.y):
		for x in range(FRONTIER_SIZE.x):
			if x==0 or x==22 or y==0 or y==18 or (x==19 and y!=10):
				block(Vector2i(x,y))
	grid.set_point_solid(CITY_GATE,true)
	# Connected road stretches from River Harbour to Ironwatch.
	MeshFactory.box(self,Vector3(76,0.035,3.8),Vector3(40,0.018,40),MeshFactory.material(Color("#aba18d"),0.92,0,paving_tex,Vector3(19,1,1)))
	MeshFactory.box(self,Vector3(3.8,0.032,22),Vector3(60,0.019,29),stone_mat)
	MeshFactory.box(self,Vector3(3.8,0.032,18),Vector3(40,0.019,49),stone_mat)
	# River Harbour: walk between buildings, fountain, benches and stalls.
	for entry in [[Vector2i(3,7),false],[Vector2i(6,7),true],[Vector2i(3,13),true],[Vector2i(6,13),false],[Vector2i(21,6),true],[Vector2i(21,14),false]]:
		house(entry[0],entry[1])
	fountain(Vector2i(5,10))
	npc(Vector2i(4,8),"frontier_captain","Лиара · смотритель гавани",Color("#8d5551"),Vector3(0,0,1.1))
	npc(Vector2i(7,11),"smith","Борин · кузнец",Color("#916a47"),Vector3(1.0,0,0))
	npc(Vector2i(7,9),"merchant","Мира · торговка",Color("#567c61"),Vector3.ZERO)
	npc(Vector2i(4,12),"herbalist","Элина · травница",Color("#5e789f"),Vector3(0,0,-0.8))
	npc(Vector2i(21,9),"ironwatch","Тарен · комендант",Color("#83768f"),Vector3.ZERO)
	service(Vector2i(21,11),"enter_crypt","Крипта Забытых · вход")
	service(Vector2i(2,10),"return_dungeon","Путь к катакомбам")
	service(Vector2i(2,9),"enter_wilds","Лесные угодья · дорога")
	service(Vector2i(3,11),"camp","Трактир · отдых")
	service(Vector2i(7,12),"altar","Кузница · ремесло")
	# Forest with real tree trunks and rock collisions. The main road stays clear.
	for c in [Vector2i(8,5),Vector2i(9,7),Vector2i(10,6),Vector2i(12,7),Vector2i(8,15),Vector2i(12,15),Vector2i(13,13),Vector2i(16,14),Vector2i(17,7),Vector2i(17,16)]:
		tree(c)
	# Mine: stone entrance and open excavation, visible from the path.
	for c in [Vector2i(13,2),Vector2i(14,2),Vector2i(15,2),Vector2i(16,2),Vector2i(17,2),Vector2i(13,3),Vector2i(13,4),Vector2i(13,5),Vector2i(17,3),Vector2i(17,4),Vector2i(17,5)]:
		block(c,3.8)
	var arch:=MeshFactory.pivot(self,cell_position(Vector2i(15,6)))
	for x in [-1.6,1.6]:
		MeshFactory.solid_box(arch,Vector3(0.55,3.3,1),Vector3(x,1.65,0),wall_mat)
	MeshFactory.box(arch,Vector3(3.75,0.6,1.1),Vector3(0,3.3,0),wall_mat)
	marker(arch,"Шахта Серых жил",4.0)
	gather(ORE_CELL,"frontier_ore",false)
	gather(HERBS_CELL,"frontier_herbs",true)
	# Gate is a real solid body, not an interaction-only lock.
	var pos:=cell_position(CITY_GATE)
	gate_node=MeshFactory.pivot(self,pos)
	var orientation:=MeshFactory.pivot(gate_node)
	orientation.rotation.y=PI/2
	var barrier:=MeshFactory.solid_box(orientation,Vector3(3.9,3.4,0.45),Vector3(0,1.7,0),wood_mat)
	city_barrier=barrier.get_child(1) as CollisionShape3D
	for x in [-1.8,1.8]:
		MeshFactory.solid_box(orientation,Vector3(0.34,4.0,0.9),Vector3(x,2,0),wall_mat)
	MeshFactory.box(orientation,Vector3(4.0,0.65,1.0),Vector3(0,3.7,0),wall_mat)
	marker(gate_node,"Железный Дозор",4.3)
	interactables.append({"id":"city_gate","pos":pos,"title":"Ворота Железного Дозора"})
	environment_outside()

func block(c:Vector2i,height:float=3.0)->void:
	grid.set_point_solid(c,true)
	MeshFactory.solid_box(self,Vector3(4,height,4),cell_position(c)+Vector3(0,height/2,0),wall_mat)

func house(c:Vector2i,large:bool)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var h:=3.7 if large else 3.2
	MeshFactory.solid_box(n,Vector3(3.7,h,3.65),Vector3(0,h/2,0),wall_mat)
	for x in [-1.42,1.42]:
		MeshFactory.box(n,Vector3(0.18,h,0.16),Vector3(x,h/2,-1.89),wood_mat)
	MeshFactory.box(n,Vector3(3.8,0.17,0.18),Vector3(0,h-0.18,-1.9),wood_mat)
	MeshFactory.box(n,Vector3(0.95,2.1,0.11),Vector3(0,1.05,-1.88),wood_mat)
	for x in [-1.12,1.12]:
		MeshFactory.box(n,Vector3(0.68,0.82,0.09),Vector3(x,1.9,-1.89),dark_window())
		MeshFactory.box(n,Vector3(0.08,0.83,0.13),Vector3(x,1.9,-1.95),wood_mat)
	for side in [-1,1]:
		MeshFactory.box(n,Vector3(2.36,0.20,4.05),Vector3(side*0.94,h+0.58,0),roof_mat,Vector3(0,0,-side*0.48))
	MeshFactory.box(n,Vector3(0.4,1.2,0.45),Vector3(1.10,h+0.68,0.80),wall_mat)
func dark_window()->StandardMaterial3D:
	return MeshFactory.glow(Color("#b39b67"),0.20)

func fountain(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(2.55,0.52,2.55),Vector3(0,0.26,0),stone_mat)
	MeshFactory.cylinder(n,1.25,1.25,0.13,Vector3(0,0.57,0),water)
	MeshFactory.cylinder(n,0.50,0.72,1.5,Vector3(0,1.08,0),stone_mat)
	MeshFactory.cylinder(n,0.92,0.43,0.18,Vector3(0,1.84,0),stone_mat)
	MeshFactory.sphere(n,0.24,Vector3(0,2.03,0),water,Vector3(0.7,1.5,0.7))

func tree(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(0.7,3.3,0.7),Vector3(0,1.65,0),wood_mat)
	for k in range(3):
		MeshFactory.cylinder(n,0.1,1.8-k*0.35,2.6-k*0.2,Vector3(0,2.8+k*0.85,0),foliage)

func npc(c:Vector2i,id:String,caption:String,tint:Color,drift:Vector3)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	var rig:=MeshFactory.humanoid(n,"npc",tint,steel_tex)
	var body:=MeshFactory.solid_box(n,Vector3(0.64,1.75,0.60),Vector3(0,0.875,0),wood_mat)
	(body.get_child(0) as MeshInstance3D).hide()
	var lbl:=marker(n,caption)
	var entry:Dictionary={"id":id,"pos":n.position,"title":caption}
	interactables.append(entry)
	var record:Dictionary={"node":n,"parts":rig,"home":n.position,"drift":drift,"entry":entry,"label":lbl,"title":caption,"provoked":false,"timer":0.0,"cooldown":0.0}
	villagers.append(record)
	npcs[id]=record

func service(c:Vector2i,id:String,label:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.box(n,Vector3(0.22,2.0,0.22),Vector3(0,1,0),wood_mat)
	MeshFactory.box(n,Vector3(1.1,0.55,0.13),Vector3(0,1.62,0),bronze_mat)
	marker(n,label,2.2)
	interactables.append({"id":id,"pos":n.position,"title":label})

func gather(c:Vector2i,id:String,is_herb:bool)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	gather_models[id]=n
	for i in range(5):
		var a:=float(i)*TAU/5.0
		if is_herb:
			MeshFactory.cylinder(n,0.025,0.04,0.78,Vector3(cos(a)*0.46,0.39,sin(a)*0.46),foliage)
			MeshFactory.sphere(n,0.18,Vector3(cos(a)*0.46,0.78,sin(a)*0.46),magic_mat,Vector3(1.0,0.6,1.0))
		else:
			MeshFactory.sphere(n,0.40,Vector3(cos(a)*0.53,0.32,sin(a)*0.53),stone_mat,Vector3(1.1,0.82,0.85))
			MeshFactory.cylinder(n,0,0.17,0.72,Vector3(cos(a)*0.53,0.58,sin(a)*0.53),magic_mat,Vector3(a*0.1,0,a*0.04))
	var caption:="Серебролист · собрать" if is_herb else "Серая руда · добыть"
	marker(n,caption,1.4)
	interactables.append({"id":id,"pos":n.position,"title":caption})

func open_city()->void:
	if gate_opened:
		return
	gate_opened=true
	grid.set_point_solid(CITY_GATE,false)
	city_barrier.set_deferred("disabled",true)
	var b:=city_barrier.get_parent() as StaticBody3D
	create_tween().tween_property(b,"position:y",5.2,0.85)

func sync_world(s:ExpeditionState)->void:
	gather_models.frontier_ore.visible=not s.frontier_ore
	gather_models.frontier_herbs.visible=not s.frontier_herbs
	if s.city_unlocked():
		open_city()

func environment_outside()->void:
	var env:=Environment.new()
	var sky:=Sky.new()
	var proc:=ProceduralSkyMaterial.new()
	proc.sky_top_color=Color("#456b91")
	proc.sky_horizon_color=Color("#d6c6a1")
	proc.ground_bottom_color=Color("#546344")
	proc.ground_horizon_color=Color("#a8b48d")
	sky.sky_material=proc
	env.sky=sky
	env.background_mode=Environment.BG_SKY
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#c1cbd2")
	env.ambient_light_energy=0.68
	env.fog_enabled=true
	env.fog_light_color=Color("#a2adb0")
	env.fog_density=0.005
	var we:=WorldEnvironment.new()
	we.environment=env
	add_child(we)
	daylight=DirectionalLight3D.new()
	daylight.rotation_degrees=Vector3(-52,-36,0)
	daylight.light_color=Color("#ffead0")
	daylight.light_energy=1.2
	daylight.shadow_enabled=true
	add_child(daylight)

func _process(delta:float)->void:
	elapsed_world+=delta
	for v in villagers:
		if v.get("provoked",false):
			continue
		# Short, bounded idle patrols inside the NPC's own square.
		var n:Node3D=v.node
		var d:Vector3=v.drift
		var phase:=elapsed_world*0.72+float(n.get_index())*0.47
		n.position=v.home+d*sin(phase)
		v.entry.pos=n.position
		MeshFactory.walk_pose(v.parts,phase*6,0.24 if d.length()>0.0 else 0.0)
		MeshFactory.joint(v.parts,"head",sin(phase)*0.14,Vector3.UP)
		if d.length()>0.0:
			n.rotation.y=atan2(-d.x,-d.z)+(PI if cos(phase)<0 else 0.0)
