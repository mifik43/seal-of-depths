extends SceneTree
var checks:=0
var failures:=0
func _initialize()->void:
	call_deferred("run")
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func leaf_bounds(node:Node3D,relative:Node3D)->AABB:
	var result:=AABB();var first:=true
	for item in node.find_children("*","MeshInstance3D",true,false):
		var m:=item as MeshInstance3D
		var b: AABB=(relative.global_transform.affine_inverse()*m.global_transform)*m.mesh.get_aabb()
		result=b if first else result.merge(b);first=false
	return result
func check_gate(w:ExpeditionDungeon,opening:Vector2i,collider:CollisionShape3D,open_func:Callable)->void:
	var hinges:=w.gate_leaves
	check(hinges.size()==2,"two articulated leaves")
	var center:Vector3=ExpeditionDungeon.cell_position(opening)
	var fixed_parent:=hinges[0].get_parent() as Node3D
	var closed_left:=leaf_bounds(hinges[0],fixed_parent);var closed_right:=leaf_bounds(hinges[1],fixed_parent)
	var closed_y:=maxf(closed_left.end.y,closed_right.end.y)
	var origin_y:=fixed_parent.position.y
	check(closed_left.end.x>-.15 and closed_right.position.x<.15,"closed leaves reach doorway center")
	check(not collider.disabled and w.grid.is_point_solid(opening),"closed gate collider and grid active")
	open_func.call()
	for i in range(63):await process_frame
	await physics_frame
	var left:=leaf_bounds(hinges[0],fixed_parent);var right:=leaf_bounds(hinges[1],fixed_parent)
	check(collider.disabled and not w.grid.is_point_solid(opening),"opened collider and grid match")
	check(absf(left.end.y-closed_left.end.y)<.04 and absf(right.end.y-closed_right.end.y)<.04 and absf(fixed_parent.position.y-origin_y)<.01,"open gate never above arch")
	check(left.end.x<-.8 and right.position.x>.8 and maxf(left.end.y,right.end.y)<=closed_y+.04,"open leaves flank clear route")
	check(absf(absf(hinges[0].rotation.y)-PI*.5)<.01 and absf(absf(hinges[1].rotation.y)-PI*.5)<.01,"real horizontal hinge rotation")
	check(Vector2(fixed_parent.global_position.x,fixed_parent.global_position.z).distance_to(Vector2(center.x,center.z))<.1,"gate stays mounted at doorway")
func run()->void:
	var world:=ExpeditionDungeon.new();root.add_child(world);world.build();await physics_frame
	await check_gate(world,ExpeditionDungeon.GATE_CELL,world.gate_shape,world.open_gate)
	world.queue_free();await process_frame
	var town:=ExpeditionFrontier.new();root.add_child(town);town.build();await physics_frame
	await check_gate(town,ExpeditionFrontier.CITY_GATE,town.city_barrier,town.open_city)
	var rock_groups:=town.find_children("MineWallRelief*","Node3D",true,false)
	check(rock_groups.size()==4 and town.find_children("Scan_cliff*","Node3D",true,false).is_empty(),"mine no rotated stretched cliff")
	for g in rock_groups:
		var b:=leaf_bounds(g,g)
		check(b.position.x>=-2.15 and b.end.x<=2.15 and b.position.z>=-2.15 and b.end.z<=2.15,"rock relief stays within wall thickness")
	check(not town.grid.is_point_solid(Vector2i(15,6)) and town.grid.get_id_path(Vector2i(15,7),Vector2i(15,3)).size()>0,"mine entry route preserved")
	town.queue_free();await process_frame
	var crypt:=ExpeditionCrypt.new();root.add_child(crypt);crypt.build();await physics_frame
	await check_gate(crypt,ExpeditionCrypt.DEEP_GATE,crypt.gate_shape,crypt.open_deep_gate)
	crypt.queue_free();await process_frame
	var temple:=ExpeditionObsidian.new();root.add_child(temple);temple.build();await physics_frame
	var state:=ExpeditionState.new();state.new_hero("Тестер","human","warrior")
	state.enemy_hp.obsidian_guard=0;state.enemy_hp.obsidian_mage=0
	await check_gate(temple,ExpeditionObsidian.OBSIDIAN_GATE,temple.gate_shape,func():temple.sync_obsidian(state))
	check(temple.find_children("Scan_cliff*","Node3D",true,false).is_empty(),"temple does not repeat misplaced cliffs")
	temple.queue_free();await process_frame
	var hills:=ExpeditionHighlands.new();root.add_child(hills);hills.build();await physics_frame
	var ridges:=hills.find_children("DistantRockRidge*","MeshInstance3D",true,false)
	check(ridges.size()>=20,"numerous continuous natural mountain ridges")
	for item in ridges:
		var ridge:=item as MeshInstance3D
		var arrays:=ridge.mesh.surface_get_arrays(0)
		var b:=ridge.global_transform*ridge.mesh.get_aabb()
		var max_x:=float(ExpeditionHighlands.SIZE.x-1)*ExpeditionDungeon.CELL
		var max_z:=float(ExpeditionHighlands.SIZE.y-1)*ExpeditionDungeon.CELL
		check(arrays[Mesh.ARRAY_VERTEX].size()>1000 and arrays[Mesh.ARRAY_NORMAL].size()==arrays[Mesh.ARRAY_VERTEX].size() and arrays[Mesh.ARRAY_TEX_UV].size()==arrays[Mesh.ARRAY_VERTEX].size(),"ridge smooth indexed mesh with material coordinates")
		check(b.end.x<0 or b.position.x>max_x or b.end.z<0 or b.position.z>max_z,"distant ridge never inside accessible world")
		check((ridge.material_override as StandardMaterial3D).albedo_texture!=null,"real textured terrain backdrop")
	hills.queue_free();await process_frame
	print("GATE AND LANDSCAPE: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
