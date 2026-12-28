extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Тест декора","human","warrior")
	await physics_frame
	var dungeon:ExpeditionDungeon=game.dungeon
	var chest:=dungeon.get_node_or_null("CarvedCoffer") as Node3D
	check(chest!=null,"real controller creates carved model at existing chest cell")
	if chest==null:quit(1);return
	var shell:=chest.get_node_or_null("RoundedOakShell") as MeshInstance3D
	var hollow:=chest.get_node_or_null("HollowVelvetWall") as MeshInstance3D
	var floor_node:=chest.get_node_or_null("InteriorFloor") as MeshInstance3D
	check(shell!=null and hollow!=null and floor_node!=null,"hollow shell, inner lining and chest floor")
	check(shell.mesh is ArrayMesh and shell.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()>70,"non-primitive rounded body geometry")
	var dome:=dungeon.chest_lid.get_node_or_null("CurvedLidSurface") as MeshInstance3D
	check(dome!=null and dome.mesh is ArrayMesh and dome.mesh.get_aabb().size.y>.25,"truly curved lid with appreciable arch")
	check(dungeon.chest_lid.position.z>.40 and dungeon.chest_lid.position.y>.60 and absf(dungeon.chest_lid.rotation.x)<.001,"lid closed on actual back hinge axis")
	check(chest.get_node_or_null("LockEscutcheon")!=null and dungeon.chest_lid.get_node_or_null("LidHasp")!=null and chest.find_children("HingePin*","MeshInstance3D",true,false).size()>=1,"separate lock, hasp and hinge")
	check(dungeon.chest_loot.visible and dungeon.chest_loot.find_children("*","MeshInstance3D",true,false).size()>2,"visible physical loot inside unopened chest")
	var prior_gold:int=game.state.gold
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.CHEST_CELL)+Vector3(1.3,.9,0)
	await physics_frame
	game.action("interact")
	check(game.state.chest_opened and game.state.gold>prior_gold,"actual controller awards chest once")
	await process_frame
	for i in range(78):
		await process_frame
	check(absf(dungeon.chest_lid.rotation.x-1.28)<.04 and not dungeon.chest_loot.visible,"real tween rotates lid and removes collected loot")
	var after:int=game.state.gold
	game.action("interact")
	check(game.state.gold==after,"opening twice gives no additional inventory")
	game.start(game.state)
	await physics_frame
	check(absf(game.dungeon.chest_lid.rotation.x-1.28)<.01 and not game.dungeon.chest_loot.visible,"reloaded opened chest stays open and empty")
	var relief:=game.dungeon.get_node_or_null("BeveledMasonryRelief") as MeshInstance3D
	check(relief!=null and relief.mesh is ArrayMesh and relief.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()>100,"beveled dungeon stone surface")
	check(game.dungeon.grid.get_id_path(ExpeditionDungeon.START,ExpeditionDungeon.CHEST_CELL).size()>0,"visual detail preserves accessible chest")
	game.queue_free();await process_frame
	var crypt:=ExpeditionCrypt.new();root.add_child(crypt);crypt.build();await physics_frame
	check(crypt.get_node_or_null("ArchivistCoffer")!=null and crypt.cache_lid.get_node_or_null("CurvedLidSurface")!=null,"archive cache also uses carved lid")
	crypt.animate_cache(false)
	check(not crypt.cache_loot.visible and crypt.cache_lid.rotation.x>1.20,"loaded cache open and empty")
	crypt.queue_free();await process_frame
	var town:=ExpeditionFrontier.new();root.add_child(town);town.build();await physics_frame
	check(town.find_children("GnarlyTrunkAndBranches","MeshInstance3D",true,false).size()==10,"town trees have real branched trunks")
	check(town.find_children("ShapedLeafCanopy","MeshInstance3D",true,false).size()==10,"town trees have actual polygon foliage")
	check(town.find_children("CarvedBasin","MeshInstance3D",true,false).size()==1 and town.find_children("FallingWaterJets","MeshInstance3D",true,false).size()==1,"physical basin and water streams")
	for id in ["leatherworker","woodworker","jeweler","cook"]:
		check(town.npcs.has(id) and not town.grid.is_point_solid(ExpeditionDungeon.world_cell(town.npcs[id].node.position)),"new accessible independent artisan "+id)
	check(town.grass.albedo_texture==ExpeditionScenery.GRASS_TEX and town.grass.normal_enabled,"photographic ground and normal depth")
	town.queue_free();await process_frame
	var field:=ExpeditionWilds.new();root.add_child(field);field.build();await physics_frame
	check(field.find_children("DistantRockRidge*","MeshInstance3D",true,false).size()>=24,"non-spherical distant ridges")
	check(field.find_children("GnarlyTrunkAndBranches","MeshInstance3D",true,false).size()>20,"woodland generated branching foliage")
	var selected:=Vector2i(ExpeditionBuildRules.TREES[0])
	check(field.grid.is_point_solid(selected),"tree collisions retained")
	field.queue_free();await process_frame
	var high:=ExpeditionHighlands.new();root.add_child(high);high.build();await physics_frame
	check(high.find_children("DistantRockRidge*","MeshInstance3D",true,false).size()>=20,"highlands irregular snowy silhouettes")
	check(high.find_children("ShapedLeafCanopy","MeshInstance3D",true,false).size()>=15,"pine boughs use real geometry")
	check(high.terrain_body!=null and high.grid.is_point_solid(Vector2i(22,12)),"terrain and canyon navigation retained")
	high.queue_free();await process_frame
	print("SCENERY TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
