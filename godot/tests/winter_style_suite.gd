extends SceneTree
const Winter=preload("res://scripts/winter_style.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func grid_snapshot(world:ExpeditionDungeon)->PackedByteArray:
	var result:=PackedByteArray()
	for z in range(world.grid.region.size.y):
		for x in range(world.grid.region.size.x):result.append(1 if world.grid.is_point_solid(Vector2i(x,z)) else 0)
	return result
func count_triangles(n:Node3D)->int:
	var count:=0
	for part:MeshInstance3D in n.find_children("*","MeshInstance3D",true,false):
		if part.mesh==null:continue
		for i in range(part.mesh.get_surface_count()):
			var arr:=part.mesh.surface_get_arrays(i)
			var v:PackedVector3Array=arr[Mesh.ARRAY_VERTEX]
			var idx:Variant=arr[Mesh.ARRAY_INDEX]
			count+=roundi(float(idx.size() if idx!=null and idx.size()>0 else v.size())/3)
	return count
func run()->void:
	check(not Winter.available("frontier",{"month":12,"day":14}),"automatic window before holiday disabled")
	check(Winter.available("frontier",{"month":12,"day":15}) and Winter.available("moonwood",{"month":1,"day":15}),"automatic window includes endpoints")
	check(not Winter.available("frontier",{"month":1,"day":16}) and not Winter.available("moonwood",{"month":7,"day":2}),"automatic mode ends but no timed gameplay")
	check(Winter.available("frontier",{"month":7,"day":2},"on") and not Winter.available("moonwood",{"month":12,"day":28},"off"),"explicit preference overrides calendar")
	check(not Winter.available("undersea",{"month":12,"day":28},"on") and not Winter.available("dungeon",{"month":12,"day":28},"on") and not Winter.available("frontier",{"month":12,"day":99}),"no underwater/dungeon snow or invalid dates")
	check(Winter.particle_budget("ultra","Android")==480 and Winter.particle_budget("low","Web")==110 and Winter.particle_budget("high","Linux")==520,"bounded platform particle budgets")
	for region in ["frontier","moonwood"]:
		var world:ExpeditionDungeon=ExpeditionFrontier.new() if region=="frontier" else ExpeditionMoonwood.new()
		root.add_child(world);world.build()
		ExpeditionEasternWorldStyle.decorate(world,region)
		await physics_frame;await physics_frame
		var grid:=grid_snapshot(world);var bodies:=world.find_children("*","PhysicsBody3D",true,false).size();var collisions:=world.find_children("*","CollisionShape3D",true,false).size();var interactions:=world.interactables.size()
		var basin:=world.find_children("CarvedBasin*","MeshInstance3D",true,false)[0] as MeshInstance3D
		var basin_visible:=basin.visible
		world.set_meta("graphics_tier","low")
		var winter:=Winter.attach(world,region,{"month":12,"day":28},"auto","balanced","Android")
		await process_frame
		check(is_instance_valid(winter) and winter.ground_snow.mesh is ArrayMesh,region+" actual raised snow ground mesh")
		check(winter.roof_caps.size()>6 and is_instance_valid(winter.festive_tree),region+" real snow roofs and festive spruce")
		var jade_caps:=0
		for cap in winter.roof_caps:
			if cap.name.begins_with("SnowOnJadeRoof"):jade_caps+=1
		check(jade_caps>0,region+" curved eastern roof snow")
		var tris:=count_triangles(winter)
		print("WINTER ",region," triangles=",tris," roof caps=",winter.roof_caps.size()," jade=",jade_caps)
		check(tris<140000 and winter.flake_count==110 and winter.flake_cloud.multimesh.instance_count==480,region+" capped geometry and mobile particle budget")
		check(grid_snapshot(world)==grid and world.find_children("*","PhysicsBody3D",true,false).size()==bodies and world.find_children("*","CollisionShape3D",true,false).size()==collisions and world.interactables.size()==interactions,region+" unchanged gameplay physics/navigation")
		check(not basin.visible and winter.festive_tree.find_children("*","MeshInstance3D",true,false).size()>10,region+" actual volumetric tree replaces fountain visuals")
		check(winter.cleared_ground(60,23) if region=="moonwood" else winter.cleared_ground(30,40),region+" water/road left clear")
		var old:=winter.flake_positions[0]
		winter.update_flakes(.65,winter.default_center)
		check(winter.flake_positions[0].distance_to(old)>.08,region+" actual particle position changes")
		world.set_meta("graphics_tier","ultra");winter._process(.05)
		check(winter.flake_count==480 and winter.flake_cloud.multimesh.visible_instance_count==480,region+" watches graphics tier without changing controller")
		check(Winter.attach(world,region,{"month":12,"day":28},"on","balanced","Android")==winter,region+" reattachment idempotent")
		Winter.clear(world)
		check(not is_instance_valid(winter) and basin.visible==basin_visible and grid_snapshot(world)==grid and world.find_children("*","CollisionShape3D",true,false).size()==collisions,region+" exact fountain and collider restoration")
		var other:=Winter.attach(world,region,{"month":7,"day":2},"on","balanced","Android")
		check(is_instance_valid(other) and not basin.visible,region+" explicit off/on safe reattachment")
		Winter.attach(world,region,{"month":12,"day":28},"off")
		check(world.get_node_or_null("WinterStyle")==null and basin.visible==basin_visible,region+" off clears all seasonal content")
		world.queue_free();await process_frame
	print("WINTER STYLE TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
