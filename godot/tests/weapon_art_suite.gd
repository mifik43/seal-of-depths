extends SceneTree
var checks:=0
var failures:=0
func _initialize()->void:
	call_deferred("run")
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func projection(player:ExpeditionPlayer,rect:Rect2)->void:
	var blade:=player.weapon_pivot.find_child("ForgedBlade",true,false) as MeshInstance3D
	check(blade!=null,"camera sword has actual blade")
	if blade==null:return
	var pts:PackedVector3Array=blade.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var seen:=0
	var right:=0
	for p in pts:
		var global_point:=blade.to_global(p)
		if player.camera.is_position_behind(global_point):continue
		var q:=player.camera.unproject_position(global_point)
		if rect.has_point(q):seen+=1
		if q.x>=rect.size.x*.54:right+=1
	check(float(seen)/float(pts.size())>.78,"blade predominantly on-screen "+str(rect.size)+" "+str(seen)+"/"+str(pts.size()))
	check(float(right)/float(pts.size())>.95,"blade doesn't obstruct crosshair "+str(rect.size))
func run()->void:
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Оружейник","human","warrior")
	game.set_physics_process(false)
	game.player.set_physics_process(false)
	await physics_frame
	check(game.player.visual_item=="mace" and game.player.weapon_pivot.has_node("FlangedMace"),"actual starting warrior loads flanged mace")
	for item in ["sword","dagger","staff","scepter","warden_blade","forge_hammer","moon_edge","shortbow"]:
		game.state.give(item)
		game.open_panel("inventory")
		game.action("equip:"+item)
		game.hud.close_service()
		await process_frame
		var expected:String={"sword":"ForgedSword","dagger":"ForgedDagger","staff":"EmberStaff","scepter":"RitualScepter","warden_blade":"ForgedSword","forge_hammer":"ForgedHammer","moon_edge":"ForgedSword","shortbow":"ArcherBow"}[item]
		check(game.state.weapon==item and game.player.visual_item==item and game.player.weapon_pivot.has_node(expected),"actual inventory equips distinctive model "+item)
		check(game.player.weapon_pivot.has_node("GlovedGrip"),"held with attached glove "+item)
		if item=="sword" or item=="dagger":
			var blade:=game.player.weapon_pivot.find_child("ForgedBlade",true,false) as MeshInstance3D
			check(blade!=null and blade.mesh is ArrayMesh,"continuous forged blade "+item)
			var arrays:=blade.mesh.surface_get_arrays(0)
			check(arrays[Mesh.ARRAY_VERTEX].size()>450 and arrays[Mesh.ARRAY_NORMAL].size()==arrays[Mesh.ARRAY_VERTEX].size(),"bevel/fuller facets and normals "+item)
			var has_front:=false
			var has_back:=false
			var has_bevel:=false
			for axis in arrays[Mesh.ARRAY_NORMAL]:
				has_front=has_front or axis.z<-.4
				has_back=has_back or axis.z>.4
				has_bevel=has_bevel or absf(axis.x)>.35
			check(has_front and has_back and has_bevel,"distinct front/back/bevel lighting normals "+item)
			var mat:=blade.material_override as StandardMaterial3D
			check(mat.metallic>.7 and mat.albedo_texture!=null and mat.normal_enabled and mat.normal_texture!=null and mat.roughness_texture!=null,"directional steel PBR "+item)
			var bounds:=blade.mesh.get_aabb()
			check(bounds.size.x<.09 and bounds.size.y>.25 and bounds.size.z>.01,"slender sword not rectangular slab "+item)
	# Test actual camera transform, perspective and attack recovery through
	# the player controller used by main. No state/damage logic modified.
	game.state.equip("sword")
	game.player.set_visual_weapon(game.state.weapon_visual(),game.state.weapon)
	await physics_frame
	projection(game.player,root.get_visible_rect())
	game.player.strike()
	await create_timer(.61).timeout
	check(game.player.weapon_pivot.position.is_equal_approx(game.player.hand_rest_position()),"attack returns to adaptive rest")
	game.player.gather_swing("pickaxe")
	await create_timer(.64).timeout
	check(game.player.visual_item=="sword" and game.player.weapon_pivot.has_node("ForgedSword"),"gather tool restores exact equipped item")
	game.queue_free()
	await process_frame
	for dim in [Vector2i(1280,720),Vector2i(390,844),Vector2i(320,568),Vector2i(844,390)]:
		var vp:=SubViewport.new()
		vp.size=dim
		root.add_child(vp)
		var player:=ExpeditionPlayer.new()
		vp.add_child(player)
		player.build()
		await process_frame
		projection(player,Rect2(Vector2.ZERO,Vector2(dim)))
		vp.queue_free()
		await process_frame
	# Export actual sword/dagger/mace/staff assets for physical mesh preview.
	var out:=OS.get_environment("WEAPON_ART_GLB")
	if not out.is_empty():
		var models:=Node3D.new()
		root.add_child(models)
		MeshFactory.sword(models,Vector3(0,0,0))
		MeshFactory.sword(models,Vector3(.34,0,0),false,"dagger")
		MeshFactory.weapon_mace(MeshFactory.pivot(models,Vector3(.68,0,0)))
		MeshFactory.weapon_staff(MeshFactory.pivot(models,Vector3(1.02,0,0)))
		await process_frame
		var doc:=GLTFDocument.new();var state:=GLTFState.new()
		check(doc.append_from_scene(models,state)==OK,"export exact weapon geometry")
		check(doc.write_to_filesystem(state,out)==OK,"write actual mesh file")
		models.queue_free()
		await process_frame
	print("WEAPON ART TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
