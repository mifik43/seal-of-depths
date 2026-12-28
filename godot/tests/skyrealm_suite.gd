extends SceneTree
const Skyrealm=preload("res://scripts/skyrealm.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func run()->void:
	var realm:=Skyrealm.new()
	root.add_child(realm);realm.build()
	await physics_frame
	await physics_frame
	check(realm.grid.region.size==Vector2i(31,25),"skyworld bounded size")
	check(realm.island_cells.size()>130 and realm.bridge_cells.size()>4,"three islands and actual connecting decks")
	check(realm.edge_count>30 and realm.edge_body.get_child_count()==realm.edge_count,"physical barrier on every exposed edge")
	check(realm.cloud_drifts.size()==12 and is_instance_valid(realm.cloud_material),"moving cloud ocean")
	var ids:Dictionary={}
	for i in realm.interactables:ids[i.id]=ExpeditionDungeon.world_cell(i.pos)
	for id in ["realm_guide","merchant","altar","camp","exit_skyrealm","visit_skyrealm:sky_observatory","visit_skyrealm:sky_sanctuary"]:
		check(ids.has(id) and not realm.grid.get_id_path(Skyrealm.ARRIVAL_SKY,ids[id]).is_empty(),id+" reachable")
	var platform_count:=0;var floor_count:=0
	for c in realm.island_cells.keys()+realm.bridge_cells.keys():
		platform_count+=1
		var point:=ExpeditionDungeon.cell_position(c)
		var ray:=PhysicsRayQueryParameters3D.create(point+Vector3.UP*.40,point+Vector3.DOWN*.5,1)
		if not realm.get_world_3d().direct_space_state.intersect_ray(ray).is_empty():floor_count+=1
	print("SKY PLATFORM ",platform_count," floor-rays ",floor_count)
	check(platform_count==floor_count,"every floor cell physically supported including bridges")
	var crossing_count:=0
	var crossing_hits:=0
	for c:Vector2i in realm.island_cells.keys()+realm.bridge_cells.keys():
		for d:Vector2i in Skyrealm.DIRS:
			if realm.is_platform(c+d):continue
			crossing_count+=1
			var p:=ExpeditionDungeon.cell_position(c)+Vector3(d.x*1.1,1.3,d.y*1.1)
			var q:=p+Vector3(d.x*2.0,0,d.y*2.0)
			var ray:=PhysicsRayQueryParameters3D.create(p,q,1)
			if not realm.get_world_3d().direct_space_state.intersect_ray(ray).is_empty():crossing_hits+=1
	print("SKY BORDER ",crossing_count," barrier-rays ",crossing_hits)
	check(crossing_count==crossing_hits,"no gaps in perimeter collision")
	for id in Skyrealm.SKY_SPAWNS:
		for c in Skyrealm.SKY_SPAWNS[id]:
			check(not realm.grid.get_id_path(Skyrealm.ARRIVAL_SKY,c).is_empty(),"reachable enemy "+id)
	var life:=ExpeditionWorldLife.new();realm.add_child(life);life.setup(realm,"skyrealm",Skyrealm.ARRIVAL_SKY)
	check(life.birds.size()>0,"skyrealm animated birds in real world-life controller")
	print("SKY REALM TESTS: %d/%d PASS"%[checks-failures,checks])
	realm.queue_free();await process_frame
	quit(0 if failures==0 else 1)
