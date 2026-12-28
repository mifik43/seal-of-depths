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
func check_mounts(world:ExpeditionDungeon,label:String)->void:
	check(world.torch_mounts.size()==world.torch_lights.size() and world.torch_mounts.size()>=8,label+" each lamp accounted for")
	var mounts_ok:=true
	var physical_ok:=true
	var all_wall:=true
	var faces:Dictionary={}
	for mount in world.torch_mounts:
		if mount.standing:
			all_wall=false;continue
		var cell:Vector2i=mount.cell;var wall:Vector2i=mount.wall
		var dir:=Vector3(mount.direction.x,0,mount.direction.y)
		var node:Node3D=mount.node
		var plate:MeshInstance3D=mount.plate
		var bracket:MeshInstance3D=mount.bracket
		var key:=str(cell)+":"+str(wall)
		if faces.has(key) or not world.solid_architecture(wall) or world.grid.is_point_solid(cell):mounts_ok=false
		faces[key]=true
		if not plate.is_inside_tree() or not bracket.is_inside_tree() or absf((plate.global_position-node.global_position).dot(dir)-.117)>.005:mounts_ok=false
		var face:Vector3=mount.face+Vector3.UP*node.position.y
		var ray:=PhysicsRayQueryParameters3D.create(face-dir*.34,face+dir*.25,1)
		var hit:Dictionary=world.get_world_3d().direct_space_state.intersect_ray(ray)
		if hit.is_empty() or (hit.position as Vector3).distance_to(face)>.42:physical_ok=false
	check(mounts_ok,label+" each bracket attached to a unique real wall face")
	check(physical_ok,label+" anchor plates intersect physical masonry (physics ray)")
	check(all_wall,label+" no floating or fallback fixtures in these maps")

func run()->void:
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Тест декора","human","warrior")
	await physics_frame
	var dungeon:ExpeditionDungeon=game.dungeon
	check_mounts(dungeon,"catacombs")
	var floor_detail:=dungeon.get_node_or_null("WornFlagstoneFloor") as MeshInstance3D
	check(floor_detail!=null and floor_detail.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()>600,"actual worn flagstones expose relief")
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
	check_mounts(crypt,"crypt")
	check(crypt.get_node_or_null("ArchivistCoffer")!=null and crypt.cache_lid.get_node_or_null("CurvedLidSurface")!=null,"archive cache also uses carved lid")
	crypt.animate_cache(false)
	check(not crypt.cache_loot.visible and crypt.cache_lid.rotation.x>1.20,"loaded cache open and empty")
	crypt.queue_free();await process_frame
	var town:=ExpeditionFrontier.new();root.add_child(town);town.build();await physics_frame
	check(town.find_children("GnarlyTrunkAndBranches","MeshInstance3D",true,false).size()==10,"town trees have real branched trunks")
	check(town.find_children("ShapedLeafCanopy","MeshInstance3D",true,false).size()==10,"town trees have actual polygon foliage")
	var canopy:=town.find_children("ShapedLeafCanopy","MeshInstance3D",true,false)[0] as MeshInstance3D
	var leaves:=canopy.material_override as StandardMaterial3D
	check(leaves.albedo_texture==ExpeditionScenery.BROADLEAF_TEX and leaves.transparency==BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR,"original leaf-vein detail and alpha-cutout silhouette")
	check(town.find_children("SoftContactOcclusion*","MeshInstance3D",true,false).size()>=15,"compatibility renderer contact depth below scenery")
	check(town.find_children("CarvedBasin","MeshInstance3D",true,false).size()==1 and town.find_children("FallingWaterJets","MeshInstance3D",true,false).size()==1,"physical basin and water streams")
	for id in ["leatherworker","woodworker","jeweler","cook"]:
		check(town.npcs.has(id) and not town.grid.is_point_solid(ExpeditionDungeon.world_cell(town.npcs[id].node.position)),"new accessible independent artisan "+id)
	check(town.grass.albedo_texture==ExpeditionRealMaterials.MAPS.forest[0] and town.grass.normal_enabled and town.grass.ao_enabled,"photographic ground and normal depth")
	town.queue_free();await process_frame
	var field:=ExpeditionWilds.new();root.add_child(field);field.build();await physics_frame
	check(field.find_children("DistantRockRidge*","MeshInstance3D",true,false).size()>=24,"non-spherical distant ridges")
	check(field.find_children("GnarlyTrunkAndBranches","MeshInstance3D",true,false).size()>20,"woodland generated branching foliage")
	var hill_pos:=Vector3(112,0,85)
	var hill:=field.ground_height(hill_pos)
	var ray:=PhysicsRayQueryParameters3D.create(hill_pos+Vector3.UP*20,hill_pos-Vector3.UP*10,1)
	var hit:=field.get_world_3d().direct_space_state.intersect_ray(ray)
	check(hill>.75 and not hit.is_empty() and absf(float(hit.position.y)-hill)<.13 and hit.collider==field.landscape_body,"actual new rolling hills and terrain collision")
	check(absf(field.ground_height(Vector3(156,0,68)))<.001 and absf(field.ground_height(Vector3(36,0,132)))<.001 and absf(field.ground_height(Vector3(24,0,56)))<.001,"construction pads and starter camp flat")
	check(absf(field.ground_height(Vector3(240,0,44)))<.001,"boundary terrain cannot climb over perimeter barrier")
	check(field.find_children("ContouredEarthTrail*","MeshInstance3D",true,false).size()==4 and field.get_node_or_null("SwayingGrassTufts")!=null,"contoured paths and batched swaying grass")
	var grass_group:=field.get_node("SwayingGrassTufts")
	var count:=0
	var bounded:=true
	for patch in grass_group.get_children():
		count+=patch.multimesh.instance_count
		if patch.visibility_range_end>60 or patch.multimesh.instance_count>300:bounded=false
	check(count>4500 and grass_group.get_child_count()>20 and bounded,"dense grass patches with spatial culling")

	check(field.gather_models.size()==ExpeditionResources.WILD_NODES.size(),"terrain retains resource nodes")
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
