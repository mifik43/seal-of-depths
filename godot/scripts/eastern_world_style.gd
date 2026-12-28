class_name ExpeditionEasternWorldStyle
extends RefCounted
## Original eastern-fantasy architecture placed on actual navigable terrain.
## Geometry is instanced by art kit; invisible colliders match columns.
static func support(root:Node3D,center:Vector3,size:Vector3)->void:
	var body:=StaticBody3D.new();body.collision_layer=1;body.collision_mask=0;root.add_child(body)
	body.position=center
	var shape:=CollisionShape3D.new();var box:=BoxShape3D.new();box.size=size;shape.shape=box;body.add_child(shape)

static var tinted_meshes:Dictionary={}
static func variant(root:Node3D,realm:String)->void:
	if realm not in ["undersea","underworld"]:return
	var copied:Dictionary={}
	for node in root.find_children("*","MeshInstance3D",true,false):
		if not node.mesh is ArrayMesh:continue
		var key:=realm+":"+str(node.mesh.get_instance_id())
		if tinted_meshes.has(key):
			node.mesh=tinted_meshes[key];continue
		var mesh:=node.mesh.duplicate() as ArrayMesh
		for i in range(mesh.get_surface_count()):
			var mat:Material=node.mesh.surface_get_material(i)
			if not mat is StandardMaterial3D:continue
			if not copied.has(mat):
				var replacement:=mat.duplicate() as StandardMaterial3D
				replacement.albedo_color=mat.albedo_color.lerp(Color("#4b8a96") if realm=="undersea" else Color("#5d333b"),.30 if realm=="undersea" else .42)
				if mat.emission_enabled:replacement.emission=Color("#73c9dc") if realm=="undersea" else Color("#e79654")
				copied[mat]=replacement
			mesh.surface_set_material(i,copied[mat])
		tinted_meshes[key]=mesh
		node.mesh=mesh

static func gate(parent:Node3D,pos:Vector3,yaw:float,scale_value:float=1.,realm:String="",physical:bool=true)->Node3D:
	var g:=ExpeditionEasternFantasyArt.gate(parent,pos,yaw,scale_value)
	variant(g,realm)
	if physical:
		for side in [-1,1]:
			support(g,Vector3(side*2.42,2.185,0),Vector3(.78,4.37,.78))
			support(g,Vector3(side*3.64,1.89,.45),Vector3(.52,3.78,.52))
	return g

static func pavilion(parent:Node3D,pos:Vector3,scale_value:float=.80,realm:String="")->Node3D:
	var p:=ExpeditionEasternFantasyArt.pavilion(parent,pos-Vector3.UP*.25*scale_value,0,scale_value)
	variant(p,realm)
	for x in [-1.9,1.9]:
		for z in [-1.9,1.9]:support(p,Vector3(x,1.875,z),Vector3(.46,3.29,.46))
	return p

static func pagoda(world:ExpeditionDungeon,cell:Vector2i,scale_value:float=.66,realm:String="")->Node3D:
	var pos:=ExpeditionDungeon.cell_position(cell);pos.y=world.ground_height(pos)
	var p:=ExpeditionEasternFantasyArt.pagoda(world,pos,0,scale_value)
	variant(p,realm)
	world.grid.set_point_solid(cell,true)
	support(p,Vector3(0,2.8,0),Vector3(4.0,5.6,4.0))
	return p

static func decorate(world:ExpeditionDungeon,realm:String)->void:
	# Dynamic realm geometry has its own native placement; use fixed clear
	# roads and existing blocked plots for these additional landmarks.
	match realm:
		"frontier":
			var f:=world as ExpeditionFrontier
			gate(world,ExpeditionDungeon.cell_position(ExpeditionFrontier.CITY_GATE),PI/2,.84,"",false)
			pagoda(world,Vector2i(0,7),.68)
			pavilion(world,ExpeditionDungeon.cell_position(Vector2i(12,12)),.80)
		"wilds":
			var p:=ExpeditionDungeon.cell_position(Vector2i(7,14));p.y=world.ground_height(p)
			gate(world,p,PI/2,.74)
		"highlands":
			var p:=ExpeditionDungeon.cell_position(Vector2i(8,16));p.y=world.ground_height(p)
			gate(world,p,PI/2,.76)
		"moonwood":
			var p:=ExpeditionDungeon.cell_position(Vector2i(3,14));p.y=world.ground_height(p)
			gate(world,p,PI/2,.75)
		_:pass
	for child in world.get_children():
		if child is WorldEnvironment:
			var env:Environment=child.environment
			env.adjustment_enabled=true
			env.adjustment_saturation=.98 if realm in ["skyrealm","frontier","wilds","moonwood"] else .93
			env.adjustment_contrast=1.015
			env.adjustment_brightness=1.02
