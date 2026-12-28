class_name ExpeditionCrypt
extends ExpeditionDungeon
## Second dungeon. A sealed central passage, clues, hidden pressure plate,
## optional cache and boss vault share the same 3D collision/navigation.
const DEEP_SIZE:=Vector2i(17,15)
const DEEP_MAP:=[
	"#################",
	"#.......#.......#",
	"#.......#.......#",
	"#.......#.......#",
	"#.......#.......#",
	"###.########.####",
	"#.......#.......#",
	"#.......#.......#",
	"#...............#",
	"#.......#.......#",
	"#.......#.......#",
	"###.########.####",
	"#.......#.......#",
	"#.......#.......#",
	"#################",
]
const ARRIVAL:=Vector2i(2,2)
const DEEP_GATE:=Vector2i(8,8)
const PRESSURE:=Vector2i(3,5)
const CACHE:=Vector2i(6,12)
const MOB_CELLS:={"shade":Vector2i(5,7),"reaver":Vector2i(5,12),"lich":Vector2i(12,8)}
var trap_model:Node3D
var core:Node3D
var cache_lid:Node3D
var cache_loot:Node3D
var crystal_light:OmniLight3D
var clue_models:Dictionary={}

func build()->void:
	wall_mat=MeshFactory.material(Color("#747d8e"),0.92,0,stone_tex,Vector3(1.2,1.2,1))
	stone_mat=MeshFactory.material(Color("#6d7786"),0.86,0,stone_tex)
	bronze_mat=MeshFactory.material(Color("#7c695b"),0.52,0.54)
	wood_mat=MeshFactory.material(Color("#9c8573"),0.83,0,timber_tex)
	magic_mat=MeshFactory.glow(Color("#91c1e0"),1.2)
	grid.region=Rect2i(Vector2i.ZERO,DEEP_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	var center:=cell_position(Vector2i(8,7))
	var floor_mat:=MeshFactory.material(Color("#727e8b"),0.92,0,paving_tex,Vector3(17,15,1))
	MeshFactory.solid_box(self,Vector3(DEEP_SIZE.x*4.0,0.35,DEEP_SIZE.y*4.0),center+Vector3(0,-0.175,0),floor_mat)
	MeshFactory.solid_box(self,Vector3(DEEP_SIZE.x*4.0,0.4,DEEP_SIZE.y*4.0),center+Vector3(0,4.0,0),stone_mat)
	for y in range(DEEP_SIZE.y):
		for x in range(DEEP_SIZE.x):
			var c:=Vector2i(x,y)
			if DEEP_MAP[y][x]=="#":
				grid.set_point_solid(c,true)
				MeshFactory.solid_box(self,Vector3(4,3.8,4),cell_position(c)+Vector3(0,1.9,0),wall_mat)
	grid.set_point_solid(DEEP_GATE,true)
	ExpeditionScenery.masonry(self,stone_mat,3.8)
	ExpeditionScenery.floor_relief(self,floor_mat)
	for cell in [Vector2i(3,5),Vector2i(3,11),Vector2i(12,5),Vector2i(12,11),DEEP_GATE]:
		add_arch(cell,cell==DEEP_GATE)
	for c in [Vector2i(1,2),Vector2i(7,3),Vector2i(1,7),Vector2i(7,9),Vector2i(1,13),Vector2i(7,12),Vector2i(9,8),Vector2i(15,9),Vector2i(10,2),Vector2i(15,12)]:
		add_torch(c,Vector3(0,2.1,0),true if c.x in [1,9] else false)
	add_environment()
	add_npc(Vector2i(4,2),"archivist",Color("#8172a3"),"Илейн · архивариус")
	service(Vector2i(1,2),"return_frontier","Выход к Железному Дозору")
	service(Vector2i(2,3),"camp","Убежище · отдых")
	make_clue(Vector2i(6,2),"dawn","Рассвет")
	make_clue(Vector2i(2,7),"river","Река")
	make_clue(Vector2i(2,12),"stone","Камень")
	make_altar(Vector2i(6,9))
	make_trap()
	make_cache()
	make_deep_gate()
	make_core(Vector2i(14,8))

func service(c:Vector2i,id:String,caption:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.cylinder(n,0.24,0.45,0.7,Vector3(0,0.35,0),stone_mat)
	MeshFactory.sphere(n,0.17,Vector3(0,0.82,0),magic_mat)
	marker(n,caption,1.45)
	interactables.append({"id":id,"pos":n.position,"title":caption})

func make_clue(c:Vector2i,id:String,caption:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(0.9,1.4,0.65),Vector3(0,0.7,0),stone_mat)
	MeshFactory.box(n,Vector3(0.63,0.7,0.10),Vector3(0,0.91,-0.36),bronze_mat)
	MeshFactory.sphere(n,0.14,Vector3(0,1.6,0),magic_mat)
	marker(n,"Надпись · "+caption,2.1)
	clue_models[id]=n
	interactables.append({"id":"clue:"+id,"pos":n.position,"title":"Прочесть надпись · "+caption})

func make_altar(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(1.35,0.9,1.35),Vector3(0,0.45,0),stone_mat)
	MeshFactory.box(n,Vector3(1.6,0.25,1.6),Vector3(0,1.02,0),bronze_mat)
	for i in range(3):
		MeshFactory.sphere(n,0.17,Vector3(-0.49+i*0.49,1.27,0),MeshFactory.glow(Color("#e2ac76") if i==0 else Color("#81bceb") if i==1 else Color("#a3abb3"),1.2))
	marker(n,"Рунный алтарь",1.9)
	interactables.append({"id":"deep_altar","pos":n.position,"title":"Рунный алтарь"})

func make_trap()->void:
	trap_model=MeshFactory.pivot(self,cell_position(PRESSURE))
	MeshFactory.box(trap_model,Vector3(1.5,0.04,1.5),Vector3(0,0.025,0),MeshFactory.glow(Color("#e49b65"),0.7))
	for side in [-1,1]:
		for i in range(4):
			MeshFactory.cylinder(trap_model,0,0.09,0.24,Vector3(side*0.56,0.17,-0.54+i*0.36),bronze_mat)
	marker(trap_model,"Нажимная ловушка",0.85)
	interactables.append({"id":"deep_trap","pos":trap_model.position,"title":"Обезвредить ловушку"})

func make_cache()->void:
	var n:=MeshFactory.pivot(self,cell_position(CACHE))
	n.name="ArchivistCoffer"
	n.scale=Vector3.ONE*1.05
	var model:=ExpeditionChestModel.build(n,wood_mat,bronze_mat,true)
	cache_lid=model.lid
	cache_loot=model.loot
	marker(n,"Тайник архивариуса",1.4)
	interactables.append({"id":"deep_cache","pos":n.position,"title":"Открыть тайник"})

func animate_cache(animated:bool=true)->void:
	ExpeditionChestModel.open_model(cache_lid,cache_loot,animated)

func make_deep_gate()->void:
	gate=StaticBody3D.new()
	gate.position=cell_position(DEEP_GATE)
	gate.rotation.y=PI/2
	add_child(gate)
	gate_shape=CollisionShape3D.new()
	var shape:=BoxShape3D.new()
	shape.size=Vector3(3.9,3.5,0.45)
	gate_shape.shape=shape
	gate_shape.position.y=1.75
	gate.add_child(gate_shape)
	for i in range(-4,5):
		MeshFactory.box(gate,Vector3(0.16,3.4,0.18),Vector3(float(i)*0.43,1.7,0),bronze_mat)
	for y in [0.35,1.6,3.1]:
		MeshFactory.box(gate,Vector3(3.8,0.16,0.23),Vector3(0,y,0),bronze_mat)
	marker(gate,"Врата Забытых",3.7)
	interactables.append({"id":"deep_gate","pos":gate.position,"title":"Врата Забытых"})

func open_deep_gate()->void:
	if gate_opened:
		return
	gate_opened=true
	grid.set_point_solid(DEEP_GATE,false)
	gate_shape.set_deferred("disabled",true)
	create_tween().tween_property(gate,"position:y",4.1,0.85)

func make_core(c:Vector2i)->void:
	core=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(core,Vector3(1.8,0.5,1.8),Vector3(0,0.25,0),stone_mat)
	MeshFactory.cylinder(core,0.75,0.95,0.6,Vector3(0,0.78,0),bronze_mat)
	MeshFactory.cylinder(core,0.0,0.48,1.0,Vector3(0,1.60,0),magic_mat)
	crystal_light=OmniLight3D.new()
	crystal_light.position.y=2.1
	crystal_light.light_color=Color("#b2cbef")
	crystal_light.light_energy=2.5
	crystal_light.omni_range=7
	core.add_child(crystal_light)
	marker(core,"Сердце крипты",2.5)
	interactables.append({"id":"deep_core","pos":core.position,"title":"Сердце крипты"})

func sync_crypt(s:ExpeditionState)->void:
	trap_model.visible=s.talents.has("trap_sense") and s.deep_trap==0
	if s.deep_cache and not cache_lid.has_meta("opening"):
		animate_cache(false)
	if s.deep_gate_open():
		open_deep_gate()
	if s.deep_reward!="":
		crystal_light.light_energy=0.25
