class_name ExpeditionDungeon
extends Node3D
const CELL: float=4.0
const WIDTH: int=15
const HEIGHT: int=13
const MAP := [
	"###############",
	"#.....#....#..#",
	"#.....#....#..#",
	"#.....#....#..#",
	"###.#####.##.##",
	"#.....#.......#",
	"#.....#.......#",
	"#.............#",
	"#.....###.#####",
	"#.....#.......#",
	"#.....#.......#",
	"#.....#.......#",
	"###############",
]
const START:=Vector2i(2,2)
const NPC_CELL:=Vector2i(4,2)
const MERCHANT_CELL:=Vector2i(4,3)
const CAMP_CELL:=Vector2i(2,1)
const CHEST_CELL:=Vector2i(2,10)
const ALTAR_CELL:=Vector2i(4,10)
const HERB_CELL:=Vector2i(5,9)
const GATE_CELL:=Vector2i(12,4)
const EXIT_CELL:=Vector2i(13,1)
const ENEMY_CELLS:={"slime":Vector2i(3,6),"skeleton":Vector2i(10,7),"warden":Vector2i(10,5)}
var grid:=AStarGrid2D.new()
var interactables:Array[Dictionary]=[]
var npcs:Dictionary={}
var show_markers:bool=false
var world_markers:Array[Label3D]=[]
var chest_lid:Node3D
var chest_loot:Node3D
var herbs_model:Node3D
var gate:StaticBody3D
var gate_shape:CollisionShape3D
var gate_opened:bool=false
var torch_lights:Array[OmniLight3D]=[]
var torch_mounts:Array[Dictionary]=[]
var used_torch_faces:Dictionary={}
var stone_tex:Texture2D=preload("res://assets/material-stone-v1.webp")
var paving_tex:Texture2D=preload("res://assets/material-paving-v1.webp")
var timber_tex:Texture2D=preload("res://assets/material-timber-v1.webp")
var steel_tex:Texture2D=preload("res://assets/material-steel-v1.webp")
var wall_mat:StandardMaterial3D
var stone_mat:StandardMaterial3D
var bronze_mat:StandardMaterial3D
var wood_mat:StandardMaterial3D
var magic_mat:StandardMaterial3D
var dark_mat:StandardMaterial3D
var time:float=0.0

static func cell_position(c:Vector2i)->Vector3:
	return Vector3(c.x*CELL,0,c.y*CELL)

func ground_height(_pos:Vector3)->float:
	return 0.0

static func world_cell(pos:Vector3)->Vector2i:
	return Vector2i(roundi(pos.x/CELL),roundi(pos.z/CELL))

static func walkable(c:Vector2i)->bool:
	return c.y>=0 and c.y<HEIGHT and c.x>=0 and c.x<WIDTH and MAP[c.y][c.x]=="."

func build() -> void:
	wall_mat=MeshFactory.material(Color("#a5a9a7"),0.94,0,stone_tex,Vector3(1.1,1.2,1))
	stone_mat=MeshFactory.material(Color("#7c8381"),0.89,0,stone_tex)
	bronze_mat=MeshFactory.material(Color("#987343"),0.5,0.6)
	wood_mat=MeshFactory.material(Color("#af967c"),0.87,0,timber_tex)
	magic_mat=MeshFactory.glow(Color("#9bcddd"),1.05)
	dark_mat=MeshFactory.material(Color("#333d40"),0.95)
	grid.region=Rect2i(0,0,WIDTH,HEIGHT)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	for y in range(HEIGHT):
		for x in range(WIDTH):
			var cell:=Vector2i(x,y)
			if not walkable(cell):
				grid.set_point_solid(cell,true)
	grid.set_point_solid(GATE_CELL,true)

	# Large floor/ceiling slabs plus rigid wall shapes. The visuals follow
	# the same world coordinates as Godot collision, no raycast tricks.
	var floor_mat:=MeshFactory.material(Color("#8d9189"),0.96,0,paving_tex,Vector3(15,13,1))
	var ceiling_mat:=MeshFactory.material(Color("#555b5e"),1,0,stone_tex,Vector3(15,13,1))
	var center:=Vector3((WIDTH-1)*CELL*0.5,0,(HEIGHT-1)*CELL*0.5)
	MeshFactory.solid_box(self,Vector3(WIDTH*CELL,0.35,HEIGHT*CELL),center+Vector3(0,-0.175,0),floor_mat)
	MeshFactory.solid_box(self,Vector3(WIDTH*CELL,0.3,HEIGHT*CELL),center+Vector3(0,3.8,0),ceiling_mat)
	for y in range(HEIGHT):
		for x in range(WIDTH):
			var cell:=Vector2i(x,y)
			if walkable(cell):
				continue
			# Only render walls touching walkable space; inaccessible blocks
			# still do not influence game paths.
			var visible_wall:=false
			for d in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
				if walkable(cell+d):
					visible_wall=true
			if visible_wall:
				MeshFactory.solid_box(self,Vector3(CELL,3.65,CELL),cell_position(cell)+Vector3(0,1.825,0),wall_mat)

	ExpeditionScenery.masonry(self,stone_mat,3.65)
	ExpeditionScenery.floor_relief(self,floor_mat)

	# Architectural ribs and archways around the real dungeon passages.
	for cell in [Vector2i(3,4),Vector2i(6,7),Vector2i(9,4),Vector2i(9,8),Vector2i(12,4)]:
		add_arch(cell,cell==Vector2i(6,7))
	add_torch(Vector2i(1,2),Vector3(-1.75,2.1,0),true)
	add_torch(Vector2i(5,2),Vector3(1.75,2.1,0))
	add_torch(Vector2i(3,5),Vector3(0,2.1,-1.7))
	add_torch(Vector2i(1,7),Vector3(-1.75,2.1,0))
	add_torch(Vector2i(4,11),Vector3(0,2.1,1.75),true)
	add_torch(Vector2i(8,7),Vector3(-1.75,2.1,0))
	add_torch(Vector2i(13,6),Vector3(1.75,2.1,0),true)
	add_torch(Vector2i(9,2),Vector3(0,2.1,-1.75))
	add_torch(Vector2i(11,10),Vector3(0,2.1,1.75))
	add_torch(Vector2i(13,2),Vector3(1.75,2.1,0),true)
	add_environment()
	add_npc(NPC_CELL,"guide",Color("#7f5251"),"Радан · капитан")
	add_npc(MERCHANT_CELL,"merchant",Color("#506b57"),"Мира · торговка")
	var wild_sign:=MeshFactory.pivot(self,cell_position(Vector2i(2,3)))
	MeshFactory.box(wild_sign,Vector3(0.19,1.9,0.19),Vector3(0,0.95,0),wood_mat)
	MeshFactory.box(wild_sign,Vector3(1.05,0.46,0.15),Vector3(0,1.55,0),wood_mat)
	marker(wild_sign,"Путь к охотничьим угодьям",2.0)
	interactables.append({"id":"enter_wilds","pos":wild_sign.position,"title":"Лесные угодья · выход"})
	var town_sign:=MeshFactory.pivot(self,cell_position(Vector2i(3,3)))
	MeshFactory.box(town_sign,Vector3(0.19,1.9,0.19),Vector3(0,.95,0),wood_mat)
	MeshFactory.box(town_sign,Vector3(1.05,.46,.15),Vector3(0,1.55,0),bronze_mat)
	marker(town_sign,"Речная Гавань · выход",2.0)
	interactables.append({"id":"enter_harbour","pos":town_sign.position,"title":"Речная Гавань · дорога"})
	add_camp()
	add_chest()
	add_altar()
	add_herbs()
	add_gate()
	add_exit()

func add_environment()->void:
	var env:=Environment.new()
	env.background_mode=Environment.BG_COLOR
	env.background_color=Color("#101820")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#b9c9de")
	env.ambient_light_energy=0.40
	env.fog_enabled=true
	env.fog_light_color=Color("#222735")
	env.fog_density=0.017
	var we:=WorldEnvironment.new()
	we.environment=env
	add_child(we)

func add_arch(cell:Vector2i,sideways:bool)->void:
	var n:=MeshFactory.pivot(self,cell_position(cell))
	if sideways:
		n.rotation.y=PI/2
	for x in [-1.76,1.76]:
		MeshFactory.solid_box(n,Vector3(0.38,2.65,0.85),Vector3(x,1.32,0),stone_mat)
		MeshFactory.box(n,Vector3(0.5,0.22,0.95),Vector3(x,0.11,0),stone_mat)
		MeshFactory.box(n,Vector3(0.53,0.27,0.94),Vector3(x,2.67,0),stone_mat)
	for i in range(9):
		var angle:=PI*float(i)/8.0
		MeshFactory.box(n,Vector3(0.49,0.48,0.85),Vector3(cos(angle)*1.6,2.35+sin(angle)*1.04,0),stone_mat,Vector3(0,0,angle-PI/2))
	MeshFactory.box(n,Vector3(0.54,0.38,0.88),Vector3(0,3.43,0),bronze_mat)

func solid_architecture(c:Vector2i)->bool:
	if not grid.region.has_point(c):return false
	if self is ExpeditionCrypt:
		return ExpeditionCrypt.DEEP_MAP[c.y][c.x]=="#"
	return MAP[c.y][c.x]=="#"

func select_torch_mount(request:Vector2i,preferred:Vector3)->Dictionary:
	# Select a physically available wall face, not a naïve cell offset.
	# Crypt calls previously placed every lamp at the middle of its tile.
	var best:Dictionary={};var score:=INF
	var pref:=Vector2(preferred.x,preferred.z).normalized()
	for radius in range(4):
		for dy in range(-radius,radius+1):
			for dx in range(-radius,radius+1):
				if absi(dx)+absi(dy)>radius:continue
				var c:=request+Vector2i(dx,dy)
				if not grid.region.has_point(c) or grid.is_point_solid(c):continue
				# Do not put fixed light supports on story gates.
				for dir in [Vector2i(1,0),Vector2i(-1,0),Vector2i(0,1),Vector2i(0,-1)]:
					if not solid_architecture(c+dir):continue
					var key:=""+str(c)+":"+str(dir)
					if used_torch_faces.has(key):continue
					var penalty:float=0.0 if pref.length_squared()<.1 else (1.0-pref.dot(Vector2(dir)))*.32
					var candidate:float=float(absi(dx)+absi(dy))*2.0+penalty
					if candidate<score:
						score=candidate
						best={"cell":c,"direction":dir,"wall":c+dir,"key":key}
		if not best.is_empty():break
	return best

func add_torch(cell:Vector2i,offset:Vector3,shadow:bool=false)->void:
	var mount:=select_torch_mount(cell,offset)
	if mount.is_empty():
		# Open rooms entirely lacking a nearby wall get a real freestanding
		# iron brazier rather than a floating source. Existing maps normally
		# have masonry for every requested fixture.
		var stand:=MeshFactory.pivot(self,cell_position(cell))
		stand.name="FreestandingLantern"
		MeshFactory.cylinder(stand,.18,.28,.19,Vector3(0,.095,0),stone_mat)
		MeshFactory.cylinder(stand,.045,.080,2.0,Vector3(0,1.08,0),bronze_mat)
		MeshFactory.cylinder(stand,.18,.08,.23,Vector3(0,2.16,0),bronze_mat)
		ExpeditionScenery.flame(stand,Vector3(0,2.24,0),.46,.12)
		var floor_light:=OmniLight3D.new();floor_light.position=Vector3(0,2.42,0)
		floor_light.light_color=Color("#ffc48a");floor_light.light_energy=2.2
		floor_light.omni_range=8.0;floor_light.shadow_enabled=shadow
		stand.add_child(floor_light);torch_lights.append(floor_light)
		torch_mounts.append({"node":stand,"standing":true})
		return
	var c:Vector2i=mount.cell;var d:Vector2i=mount.direction
	var direction:=Vector3(d.x,0,d.y)
	var face:=cell_position(c)+direction*2.0
	# Local +Z points into masonry. Face plate reaches the relief and
	# penetrates the physical wall surface; support reaches outward.
	var anchor:=face-direction*.11+Vector3.UP*clampf(offset.y,1.95,2.30)
	var n:=MeshFactory.pivot(self,anchor)
	n.name="WallMountedLantern"
	n.rotation.y=atan2(direction.x,direction.z)
	used_torch_faces[mount.key]=true
	var iron:=MeshFactory.material(Color("#514c43"),.64,.72,steel_tex)
	var plate:=MeshFactory.box(n,Vector3(.34,.48,.13),Vector3(0,-.05,.117),iron)
	plate.name="WallAnchorPlate"
	for x in [-.115,.115]:
		for y in [-.23,.13]:
			MeshFactory.sphere(n,.032,Vector3(x,y,.046),bronze_mat,Vector3(1,1,.65))
	# Arm and diagonal scroll: all supports are visibly continuous.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	ExpeditionChestModel.tube(st,PackedVector3Array([Vector3(0,-.07,.075),Vector3(0,-.07,-.12),Vector3(0,.04,-.30),Vector3(0,.15,-.43)]),.034)
	ExpeditionChestModel.tube(st,PackedVector3Array([Vector3(0,-.26,.075),Vector3(0,-.25,-.11),Vector3(0,-.18,-.27),Vector3(0,.05,-.36)]),.025)
	var bracket:=MeshFactory.instance(n,st.commit(),iron);bracket.name="IronSupportBracket"
	var holder:=MeshFactory.pivot(n,Vector3(0,.15,-.43))
	MeshFactory.cylinder(holder,.145,.07,.17,Vector3(0,-.02,0),bronze_mat)
	MeshFactory.cylinder(holder,.17,.13,.06,Vector3(0,.09,0),iron)
	# Caged lantern variant, with metal uprights joined to a real cap.
	for k in range(4):
		var angle:=float(k)*TAU/4
		var p:=Vector3(cos(angle)*.14,.24,sin(angle)*.14)
		MeshFactory.cylinder(holder,.015,.022,.34,p,iron)
	MeshFactory.cylinder(holder,.055,.17,.105,Vector3(0,.445,0),iron)
	MeshFactory.sphere(holder,.045,Vector3(0,.505,0),bronze_mat)
	ExpeditionScenery.flame(holder,Vector3(0,.11,0),.29,.108)
	ExpeditionScenery.flame(holder,Vector3(0,.116,0),.19,.062)
	var light:=OmniLight3D.new()
	light.light_color=Color("#ffc48a")
	light.light_energy=2.30
	light.omni_range=8.2
	light.omni_attenuation=1.3
	light.shadow_enabled=shadow
	light.position=Vector3(0,.35,-.65)
	n.add_child(light);torch_lights.append(light)
	torch_mounts.append({"node":n,"cell":c,"wall":mount.wall,"direction":d,"face":face,"standing":false,"plate":plate,"bracket":bracket})

func marker(parent:Node3D,text:String,height:float=2.15)->Label3D:
	var l:=Label3D.new()
	l.text=text
	l.font_size=38
	l.pixel_size=0.006
	l.modulate=Color("#f3d9a6")
	l.outline_modulate=Color("#101920")
	l.outline_size=8
	l.billboard=BaseMaterial3D.BILLBOARD_ENABLED
	l.position=Vector3(0,height,0)
	l.no_depth_test=false
	parent.add_child(l)
	l.visible=show_markers
	world_markers.append(l)
	return l

func set_markers_visible(value:bool)->void:
	show_markers=value
	for item in world_markers:
		if is_instance_valid(item):item.visible=value

func add_npc(cell:Vector2i,id:String,tint:Color,label:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(cell))
	var model:=MeshFactory.humanoid(n,"npc:"+id,tint,steel_tex)
	model.rig.rotation.y=PI/2
	MeshFactory.solid_box(n,Vector3(0.63,1.65,0.53),Vector3(0,0.82,0),MeshFactory.material(Color(0,0,0,0)))
	# Collision is real, but the invisible box should not obscure the model.
	(n.get_child(n.get_child_count()-1).get_child(0) as MeshInstance3D).visible=false
	var lbl:=marker(n,label)
	var entry:Dictionary={"id":id,"pos":n.position,"title":label}
	interactables.append(entry)
	npcs[id]={"node":n,"parts":model,"entry":entry,"home":n.position,"label":lbl,"title":label,"provoked":false,"timer":0.0,"cooldown":0.0}

func add_camp()->void:
	var n:=MeshFactory.pivot(self,cell_position(CAMP_CELL))
	var mat:=MeshFactory.material(Color("#695e4a"),1,0,stone_tex)
	for i in range(8):
		var a:=TAU*float(i)/8.0
		MeshFactory.sphere(n,0.17,Vector3(cos(a)*0.46,0.16,sin(a)*0.46),mat,Vector3(1.1,0.7,0.95))
	for i in range(3):
		MeshFactory.cylinder(n,0.08,0.08,0.8,Vector3(0,0.13,0),wood_mat,Vector3(PI/2,i*PI/3.0,0))
	ExpeditionScenery.flame(n,Vector3(0,.21,0),.78,.24)
	ExpeditionScenery.flame(n,Vector3(.07,.20,-.10),.54,.12)
	var l:=OmniLight3D.new()
	l.position=Vector3(0,0.8,0)
	l.light_color=Color("#ffb56f")
	l.light_energy=2.3
	l.omni_range=7
	l.shadow_enabled=true
	n.add_child(l)
	marker(n,"Костёр",1.3)
	interactables.append({"id":"camp","pos":n.position,"title":"Костёр · отдых и сохранение"})

func add_chest()->void:
	var n:=MeshFactory.pivot(self,cell_position(CHEST_CELL))
	n.name="CarvedCoffer"
	ExpeditionScenery.contact(self,self,n.position,.93,.75)
	var model:=ExpeditionChestModel.build(n,wood_mat,bronze_mat)
	chest_lid=model.lid
	chest_loot=model.loot
	marker(n,"Старинный сундук",1.25)
	interactables.append({"id":"chest","pos":n.position,"title":"Старинный сундук"})

func animate_chest(animated:bool=true)->void:
	ExpeditionChestModel.open_model(chest_lid,chest_loot,animated)

func add_altar()->void:
	var n:=MeshFactory.pivot(self,cell_position(ALTAR_CELL))
	ExpeditionScenery.contact(self,self,n.position,.97,.92)
	MeshFactory.solid_box(n,Vector3(1.2,0.28,1.2),Vector3(0,0.14,0),stone_mat)
	MeshFactory.solid_box(n,Vector3(0.75,0.83,0.78),Vector3(0,0.69,0),stone_mat)
	MeshFactory.box(n,Vector3(1.38,0.20,1.25),Vector3(0,1.16,0),stone_mat)
	MeshFactory.sphere(n,0.20,Vector3(0,1.65,0),magic_mat,Vector3(0.8,1.5,0.8))
	for x in [-0.50,0.50]:
		MeshFactory.box(n,Vector3(0.07,0.06,0.80),Vector3(x,1.28,0),magic_mat)
	var l:=OmniLight3D.new()
	l.position=Vector3(0,1.55,0)
	l.light_color=Color("#9bcddd")
	l.light_energy=1.5
	l.omni_range=5
	n.add_child(l)
	marker(n,"Алтарь ремесла",2.0)
	interactables.append({"id":"altar","pos":n.position,"title":"Алтарь ремесла"})

func add_herbs()->void:
	herbs_model=MeshFactory.pivot(self,cell_position(HERB_CELL))
	MeshFactory.resource_model(herbs_model,"flower",stone_mat,wood_mat)
	marker(herbs_model,"Лунная трава",0.9)
	interactables.append({"id":"herbs","pos":herbs_model.position,"title":"Лунная трава"})

func add_gate()->void:
	gate=StaticBody3D.new()
	gate.position=cell_position(GATE_CELL)
	add_child(gate)
	gate_shape=CollisionShape3D.new()
	var shape:=BoxShape3D.new()
	shape.size=Vector3(3.8,3.1,0.30)
	gate_shape.shape=shape
	gate_shape.position=Vector3(0,1.55,0)
	gate.add_child(gate_shape)
	for i in range(-4,5):
		MeshFactory.box(gate,Vector3(0.15,2.86,0.15),Vector3(i*0.42,1.43,0),bronze_mat)
		MeshFactory.cylinder(gate,0,0.085,0.23,Vector3(i*0.42,2.96,0),bronze_mat)
	for y in [0.35,1.55,2.55]:
		MeshFactory.box(gate,Vector3(3.78,0.17,0.18),Vector3(0,y,0),bronze_mat)
	interactables.append({"id":"gate","pos":gate.position,"title":"Запечатанные врата"})

func open_gate(animated:bool=true)->void:
	if gate_opened:
		return
	gate_opened=true
	grid.set_point_solid(GATE_CELL,false)
	gate_shape.set_deferred("disabled",true)
	if animated:
		var tween:=create_tween()
		tween.tween_property(gate,"position:y",3.9,1.0).set_trans(Tween.TRANS_CUBIC)
	else:
		gate.position.y=3.9

func add_exit()->void:
	var n:=MeshFactory.pivot(self,cell_position(EXIT_CELL))
	MeshFactory.solid_box(n,Vector3(1.3,0.24,1.3),Vector3(0,0.12,0),stone_mat)
	MeshFactory.cylinder(n,0.55,0.64,0.24,Vector3(0,0.32,0),bronze_mat)
	MeshFactory.sphere(n,0.3,Vector3(0,1.0,0),magic_mat,Vector3(1,1.5,1))
	marker(n,"Печать глубин",1.9)
	interactables.append({"id":"exit","pos":n.position,"title":"Печать глубин"})

func _process(delta:float)->void:
	time+=delta
	for i in range(torch_lights.size()):
		var l:=torch_lights[i]
		l.light_energy=2.22+sin(time*7.0+i*2.35)*0.20+sin(time*11.0+i)*0.10
