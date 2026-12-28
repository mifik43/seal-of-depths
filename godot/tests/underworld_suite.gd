extends SceneTree
const Nether=preload("res://scripts/underworld.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func run()->void:
	var realm:=Nether.new();root.add_child(realm);realm.build()
	await physics_frame;await physics_frame
	check(realm.grid.region.size==Vector2i(41,29),"distinct grand cavern province")
	check(realm.ground_cells.size()>900 and realm.bridge_cells.size()==30 and realm.molten_cells.size()>90,"multiple broad bridges over real lava channels")
	var ids:Dictionary={}
	for i in realm.interactables:ids[i.id]=ExpeditionDungeon.world_cell(i.pos)
	for id in ["realm_guide","merchant","altar","camp","exit_underworld","visit_underworld:underworld_throne","visit_underworld:underworld_truce","visit_underworld:underworld_foundry"]:
		check(ids.has(id) and not realm.grid.get_id_path(Nether.ARRIVAL_UNDER,ids[id]).is_empty(),id+" reachable")
	check(realm.npcs.realm_guide.title.contains("король") and realm.npcs.realm_guide.parts.skeleton.get_bone_count()>15,"actual articulated royal NPC")
	for id in Nether.UNDER_SPAWNS:
		for c in Nether.UNDER_SPAWNS[id]:
			check(not realm.grid.get_id_path(Nether.ARRIVAL_UNDER,c).is_empty() and not Nether.SAFE_RECT.has_point(c),"reachable enemy beyond safe city")
	var supported:=0
	for c in realm.ground_cells:
		var p:=ExpeditionDungeon.cell_position(c)
		var ray:=PhysicsRayQueryParameters3D.create(p+Vector3.UP*.15,p+Vector3.DOWN*.5,1)
		if not realm.get_world_3d().direct_space_state.intersect_ray(ray).is_empty():supported+=1
	check(supported==realm.ground_cells.size(),"all walkable grid cells have actual physical floor")
	var blocked:=0
	for c:Vector2i in realm.ground_cells:
		for d:Vector2i in Nether.DIRS:
			if not realm.molten_cells.has(c+d):continue
			var p:=ExpeditionDungeon.cell_position(c)+Vector3(d.x*1.1,1.3,d.y*1.1)
			var ray:=PhysicsRayQueryParameters3D.create(p,p+Vector3(d.x*2.0,0,d.y*2.0),1)
			if not realm.get_world_3d().direct_space_state.intersect_ray(ray).is_empty():blocked+=1
	check(realm.bank_count>80 and blocked==realm.bank_count and realm.bank_body.get_child_count()==realm.bank_count,"all lava banks physically guarded")
	check(realm.molten_surfaces.size()==2 and realm.ember_mesh.multimesh.instance_count==48,"animated lava and compact embers")
	var ceiling_hits:=0
	for c in [Vector2i(4,14),Vector2i(12,14),Vector2i(16,14),Vector2i(22,14),Vector2i(30,14),Vector2i(36,14)]:
		var p:=ExpeditionDungeon.cell_position(c)+Vector3.UP*9.0
		if not realm.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(p,p+Vector3.UP*22,1)).is_empty():ceiling_hits+=1
	check(ceiling_hits==6,"real enclosing high cavern roof")
	var before:=realm.daylight.light_energy;realm.apply_daylight(0);realm.apply_daylight(720)
	check(is_equal_approx(before,realm.daylight.light_energy),"subterranean light unaffected by overworld clock")
	var ember_before:=realm.ember_positions[0]
	realm._process(.5)
	check(realm.ember_positions[0].distance_to(ember_before)>.05,"embers advance without physics or rewards")
	print("UNDERWORLD FLOOR ",supported,"/",realm.ground_cells.size()," BANK ",blocked,"/",realm.bank_count)
	realm.queue_free();await process_frame
	print("UNDERWORLD TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
