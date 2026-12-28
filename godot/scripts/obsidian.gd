class_name ExpeditionObsidian
extends ExpeditionDungeon
## Third, larger dungeon with three chambers separated by narrow stone arches.
## The sacred relic is reachable after defeating the three strong guardians.
const OBSIDIAN_SIZE:=Vector2i(19,15)
const ARRIVAL_OBSIDIAN:=Vector2i(2,2)
const MOB_CELLS:={"obsidian_guard":Vector2i(5,4),"obsidian_mage":Vector2i(12,7),"obsidian_dragon":Vector2i(15,12)}
const OBSIDIAN_GATE:=Vector2i(11,8)
const DOORS:=[Vector2i(7,4),OBSIDIAN_GATE]
var relic:Node3D
var relic_light:OmniLight3D
var relic_crystal:Node3D

func is_open(c:Vector2i)->bool:
	return Rect2i(1,1,6,6).has_point(c) or Rect2i(8,3,7,5).has_point(c) or Rect2i(8,9,10,5).has_point(c) or c in DOORS

func build()->void:
	wall_mat=MeshFactory.material(Color("#626975"),.94,0,stone_tex,Vector3(1.2,1.3,1))
	stone_mat=MeshFactory.material(Color("#535d69"),.91,0,paving_tex)
	wood_mat=MeshFactory.material(Color("#73614e"),.87,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#b0783b"),.52,.62)
	magic_mat=MeshFactory.glow(Color("#b494ea"),.8)
	grid.region=Rect2i(Vector2i.ZERO,OBSIDIAN_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	var center:=cell_position(Vector2i(9,7))
	var floor_mat:=MeshFactory.material(Color("#596574"),.93,0,paving_tex,Vector3(19,15,1))
	MeshFactory.solid_box(self,Vector3(76,.35,60),center+Vector3(0,-.175,0),floor_mat)
	MeshFactory.solid_box(self,Vector3(76,.36,60),center+Vector3(0,4.24,0),wall_mat)
	for y in range(OBSIDIAN_SIZE.y):
		for x in range(OBSIDIAN_SIZE.x):
			var c:=Vector2i(x,y)
			if not is_open(c):
				grid.set_point_solid(c,true)
				# Every solid architecture cell adjoining a traversable cell actually collides.
				for d in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
					if is_open(c+d):
						MeshFactory.solid_box(self,Vector3(4,4.06,4),cell_position(c)+Vector3(0,2.03,0),wall_mat)
						break
	grid.set_point_solid(OBSIDIAN_GATE,true)
	ExpeditionScenery.masonry(self,stone_mat,4.06)
	ExpeditionScenery.floor_relief(self,floor_mat)
	for entry in [[Vector2i(0,3),Vector3(.58,0,0)],[Vector2i(7,2),Vector3(-.58,0,0)],[Vector2i(10,2),Vector3(0,0,.58)],[Vector2i(15,5),Vector3(-.58,0,0)],[Vector2i(7,11),Vector3(.58,0,0)],[Vector2i(18,11),Vector3(-.58,0,0)]]:
		var c:Vector2i=entry[0]
		var offset:Vector3=entry[1]
		# Relief projects a little from the solid wall, retaining clear routes.
		ExpeditionScannedProps.spawn(self,"cliff",cell_position(c)+offset+Vector3(0,-.05,0),Vector3(3.95,4.0,3.95),float(c.x+c.y)*.31)
	add_arch(DOORS[0],true)
	add_arch(DOORS[1],false)
	build_obsidian_gate()
	for c in [Vector2i(1,2),Vector2i(4,1),Vector2i(6,5),Vector2i(8,4),Vector2i(10,3),Vector2i(14,5),Vector2i(8,10),Vector2i(12,9),Vector2i(17,11),Vector2i(15,13),Vector2i(9,13),Vector2i(3,6)]:
		add_torch(c,Vector3(0,2.1,0),c in [Vector2i(4,1),Vector2i(14,5),Vector2i(17,11)])
	add_environment()
	add_npc(Vector2i(3,2),"obsidian_scholar",Color("#8178a1"),"Нара · исследовательница")
	service(Vector2i(1,2),"exit_obsidian","Выход в Лунолесье")
	service(Vector2i(2,3),"camp","Убежище · отдых")
	for c in [Vector2i(2,5),Vector2i(6,2),Vector2i(9,3),Vector2i(14,6),Vector2i(8,12),Vector2i(12,13),Vector2i(16,9)]:
		crystal_cluster(c)
	# Hall columns are against the solid perimeter, never obstruct a path.
	for c in [Vector2i(2,1),Vector2i(5,1),Vector2i(9,7),Vector2i(13,7),Vector2i(10,13),Vector2i(14,13),Vector2i(17,10)]:
		pillar(c)
	# Detailed scanned carved statues and floor lanterns at perimeter pillars.
	for c in [Vector2i(2,1),Vector2i(5,1),Vector2i(10,13),Vector2i(14,13)]:
		var base:=cell_position(c)+Vector3(-1.28,0,1.27 if c.y>1 else -1.27)
		var plinth:=MeshFactory.pivot(self,base)
		MeshFactory.cylinder(plinth,.47,.53,.27,Vector3(0,.135,0),stone_mat)
		ExpeditionScannedProps.spawn(plinth,"statue",Vector3(0,.27,0),Vector3(.83,2.12,.64),PI if c.y==1 else 0.0)
		ExpeditionScannedProps.spawn(plinth,"lantern",Vector3(.62,0,0),Vector3(.30,.49,.30),.18)
	build_relic(Vector2i(17,12))
	for node in get_children():
		if node is WorldEnvironment:
			node.environment.ambient_light_color=Color("#b8c5e0")
			node.environment.fog_light_color=Color("#28243d")
			node.environment.fog_density=.021

func service(c:Vector2i,id:String,caption:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.cylinder(n,.24,.45,.65,Vector3(0,.325,0),stone_mat)
	MeshFactory.sphere(n,.18,Vector3(0,.83,0),magic_mat)
	marker(n,caption,1.55)
	interactables.append({"id":id,"pos":n.position,"title":caption})

func crystal_cluster(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(.88,0,.92))
	for i in range(5):
		var rad:=float(i)*TAU/5
		var b:=MeshFactory.pivot(root,Vector3(cos(rad)*.26,.12,sin(rad)*.26))
		b.rotation=Vector3(sin(rad)*.21,rad,cos(rad)*.26)
		ExpeditionCreatureArt.facet_crystal(b,"TempleAmethyst"+str(i),.6+float((i*3)%5)*.11,.16+float(i%2)*.04,magic_mat)
	ExpeditionScannedProps.spawn(root,"boulder",Vector3.ZERO,Vector3(1.25,.48,1.25),float(c.x+c.y)*.47)
	ExpeditionScenery.contact(root,self,root.position,.7)

func pillar(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,.8))
	MeshFactory.cylinder(n,.44,.62,.34,Vector3(0,.17,0),stone_mat)
	MeshFactory.cylinder(n,.32,.38,3.38,Vector3(0,1.99,0),wall_mat)
	for i in range(6):
		var a:=float(i)*TAU/6
		MeshFactory.cylinder(n,.046,.062,3.1,Vector3(cos(a)*.34,2,sin(a)*.34),bronze_mat)
	MeshFactory.cylinder(n,.6,.38,.38,Vector3(0,3.86,0),stone_mat)

func build_relic(c:Vector2i)->void:
	relic=MeshFactory.pivot(self,cell_position(c))
	for i in range(3):
		MeshFactory.cylinder(relic,.95-i*.20,1.19-i*.20,.25,Vector3(0,.125+i*.25,0),stone_mat)
	MeshFactory.cylinder(relic,.48,.62,.47,Vector3(0,.985,0),bronze_mat)
	relic_crystal=MeshFactory.pivot(relic,Vector3(0,1.55,0))
	ExpeditionCreatureArt.facet_crystal(relic_crystal,"TempleRelic",1.20,.44,magic_mat)
	var ring:=TorusMesh.new();ring.inner_radius=.68;ring.outer_radius=.75;ring.rings=20;ring.ring_segments=8
	MeshFactory.instance(relic,ring,bronze_mat,Vector3(0,1.5,0))
	relic_light=OmniLight3D.new();relic_light.light_color=Color("#bda6fa")
	relic_light.light_energy=2.2;relic_light.omni_range=7
	relic_light.position.y=2.1;relic.add_child(relic_light)
	marker(relic,"Реликвия обсидиана",2.95)
	interactables.append({"id":"obsidian_relic","pos":relic.position,"title":"Реликвия обсидиана"})

func _process(delta:float)->void:
	super._process(delta)
	if is_instance_valid(relic_crystal):
		relic_crystal.rotation.y+=delta*.38
		relic_crystal.position.y=1.55+sin(time*1.6)*.09

func build_obsidian_gate()->void:
	gate=StaticBody3D.new();gate.position=cell_position(OBSIDIAN_GATE)
	add_child(gate)
	gate_shape=CollisionShape3D.new()
	var shape:=BoxShape3D.new();shape.size=Vector3(3.9,3.8,.47)
	gate_shape.shape=shape;gate_shape.position.y=1.9;gate.add_child(gate_shape)
	for i in range(-4,5):
		MeshFactory.box(gate,Vector3(.16,3.6,.18),Vector3(i*.43,1.8,0),bronze_mat)
		MeshFactory.cylinder(gate,0,.10,.25,Vector3(i*.43,.14,0),bronze_mat,Vector3(PI,0,0))
	for y in [.42,1.8,3.3]:
		MeshFactory.box(gate,Vector3(3.87,.17,.22),Vector3(0,y,0),bronze_mat)
	marker(gate,"Врата дракона · победите стражей",3.7)

func solid_architecture(c:Vector2i)->bool:
	return grid.region.has_point(c) and not is_open(c)

func sync_obsidian(s:ExpeditionState,animated:bool=true)->void:
	if s.obsidian_gate_open() and not gate_opened:
		gate_opened=true;grid.set_point_solid(OBSIDIAN_GATE,false)
		gate_shape.set_deferred("disabled",true)
		if animated:create_tween().tween_property(gate,"position:y",4.4,.85)
		else:gate.position.y=4.4
	if s.moon_quest>=2 and is_instance_valid(relic_crystal):
		relic_crystal.hide();relic_light.light_energy=.16
