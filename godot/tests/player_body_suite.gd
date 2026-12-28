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
func steps(n:int)->void:
	for i in range(n):await physics_frame
func meshes(root_node:Node)->Array[MeshInstance3D]:
	var out:Array[MeshInstance3D]=[]
	if root_node is MeshInstance3D:out.append(root_node)
	for child in root_node.get_children():out.append_array(meshes(child))
	return out
func projected_body_points(player:ExpeditionPlayer)->int:
	var count:=0
	var rect:=player.get_viewport().get_visible_rect()
	for m in meshes(player.body_art.rig):
		if m.cast_shadow!=ExpeditionPlayerBody.SHADOW_ON or m.mesh==null:continue
		for surface in range(m.mesh.get_surface_count()):
			var vertices:PackedVector3Array=m.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
			for v in vertices:
				var p:=m.to_global(v)
				if not player.camera.is_position_behind(p) and rect.has_point(player.camera.unproject_position(p)):count+=1
	return count
func run()->void:
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Герой тени","orc","ranger")
	game.set_physics_process(false)
	var player:ExpeditionPlayer=game.player
	await steps(4)
	var art:ExpeditionPlayerBody=player.body_art
	check(art!=null and art.get_parent()==player and is_equal_approx(art.rig.position.y,-.89),"real world-space avatar attached at capsule ground")
	check(art.skeleton.get_bone_count()==17 and art.rig.scale.x>1.0,"articulated race-aware body")
	for name in ["HeroTorso","HeroLeftLeg","HeroRightLeg"]:
		var part:=art.rig.get_node_or_null(name) as MeshInstance3D
		check(part!=null and part.skin!=null and part.cast_shadow==ExpeditionPlayerBody.SHADOW_ON and part.visible,"visible weighted "+name+" casts real shadow")
	var head_shadow:=0
	var hidden_arms:=0
	for node in art.skeleton.get_children():
		if node is BoneAttachment3D and node.bone_name=="head":
			for m in meshes(node):
				if m.visible and m.cast_shadow==ExpeditionPlayerBody.SHADOW_ONLY:head_shadow+=1
	for m in meshes(art.rig):
		if m.name.begins_with("HeroArmShadow") and m.cast_shadow==ExpeditionPlayerBody.SHADOW_ONLY:hidden_arms+=1
	check(head_shadow>0 and hidden_arms==2,"full head and both arms cast without occluding first-person camera")
	var collision_count:=0
	for node in player.get_children():
		if node is CollisionShape3D:collision_count+=1
	check(collision_count==1 and player.get_child(0) is CollisionShape3D and is_equal_approx((player.get_child(0).shape as CapsuleShape3D).height,1.78),"unchanged single player capsule")
	check(player.camera.get_parent()==player and player.weapon_pivot.get_parent()==player.camera,"camera and existing viewmodel hierarchy intact")
	check(player.weapon_pivot.has_node("ArcherBow") and art.held_shadow.get_child_count()>0,"equipped bow has world shadow counterpart")
	check(meshes(player.weapon_pivot).all(func(m):return m.cast_shadow==ExpeditionPlayerBody.SHADOW_OFF),"no huge camera-local weapon/hand shadows")
	check(meshes(art.held_shadow).all(func(m):return m.cast_shadow==ExpeditionPlayerBody.SHADOW_ONLY),"held physical weapon shadows are invisible to camera")
	check(art.contact_patch.visible and art.contact_patch.cast_shadow==ExpeditionPlayerBody.SHADOW_OFF and absf(art.contact_patch.global_position.y-.027)<.08,"cheap depth-tested ground contact follows actual floor")
	player.camera.rotation.x=0.0
	await process_frame
	var forward_points:=projected_body_points(player)
	player.camera.rotation.x=-1.2
	await process_frame
	var down_points:=projected_body_points(player)
	check(down_points>100 and down_points>forward_points*3,"look down reveals actual torso and legs, forward remains clear (%d/%d)"%[forward_points,down_points])
	player.camera.rotation.x=0.0
	# Actual movement through InputMap, not synthetic pose-only calls.
	player.lock_controls(false)
	var initial:=player.position
	var initial_bone:=art.skeleton.get_bone_pose_rotation(art.parts.bones.left_leg)
	Input.action_press("move_forward")
	await steps(24)
	check(player.position.distance_to(initial)>.35 and art.gait>.12,"actual walk moves avatar and drives stride")
	check(not art.skeleton.get_bone_pose_rotation(art.parts.bones.left_leg).is_equal_approx(initial_bone),"walk changes skinned leg joint")
	check(Vector2(art.contact_patch.global_position.x-player.position.x,art.contact_patch.global_position.z-player.position.z).length()<.08,"ground contact follows player during movement")
	Input.action_press("sprint")
	await steps(20)
	check(player.running and art.gait>.43,"real running input drives larger gait")
	Input.action_release("sprint")
	Input.action_release("move_forward")
	var yaw:=player.rotation.y
	player.look(Vector2(110,0))
	await process_frame
	check(not is_equal_approx(player.rotation.y,yaw) and art.global_basis.is_equal_approx(player.global_basis),"body follows actual camera yaw without independent collider")
	# Equip through real controller/inventory; no cloned hand duplicates or
	# lingering old weapons. The viewmodel stays unchanged.
	game.state.give("sword")
	game.open_panel("inventory")
	game.action("equip:sword")
	game.hud.close_service()
	await process_frame
	check(player.weapon_pivot.has_node("ForgedSword") and art.held_shadow.has_node("ForgedSword") and not art.held_shadow.has_node("ArcherBow"),"inventory equip updates world shadow weapon")
	var arm_before:=art.skeleton.get_bone_pose_rotation(art.parts.bones.right_arm)
	player.strike()
	await steps(8)
	check(art.attack_left>0 and not art.skeleton.get_bone_pose_rotation(art.parts.bones.right_arm).is_equal_approx(arm_before),"actual attack animates body arm and shadow")
	await create_timer(.61).timeout
	player.gather_swing("pickaxe")
	await steps(4)
	check(player.tool_active and art.held_shadow.get_child_count()>0 and meshes(art.held_shadow).all(func(m):return m.cast_shadow==ExpeditionPlayerBody.SHADOW_ONLY),"gathering tool casts physical shadow")
	await create_timer(.66).timeout
	check(not player.tool_active and art.held_shadow.has_node("ForgedSword"),"gather restores both held meshes")
	# Real region load and low graphics profile preserve the player's shadow.
	check(game.state.travel("frontier"),"real outdoor transition permitted")
	game.start(game.state)
	player=game.player
	await steps(4)
	art=player.body_art
	var sun:=game.dungeon.daylight as DirectionalLight3D
	ExpeditionGraphicsProfile.apply_world(game.dungeon,"low")
	check(sun!=null and sun.shadow_enabled and art.rig.get_node("HeroTorso").cast_shadow==ExpeditionPlayerBody.SHADOW_ON,"outdoor sunlight casts hero on low profile")
	check(art.contact_patch.visible,"fallback contact exists outdoors")
	player.lock_controls(true)
	var ground:=player.position
	player.position.y+=4.0
	await steps(3)
	check(not art.contact_patch.visible,"contact shadow disappears when airborne far above surface")
	player.position=ground
	await steps(3)
	check(art.contact_patch.visible,"contact restores after landing")
	var out:=OS.get_environment("PLAYER_BODY_GLB")
	if not out.is_empty():
		player.rotation.y=0.0
		player.camera.rotation.x=-1.2
		await process_frame
		var doc:=GLTFDocument.new()
		var scene:=GLTFState.new()
		check(doc.append_from_scene(player,scene)==OK,"export exact hero mesh and camera")
		check(doc.write_to_filesystem(scene,out)==OK,"write actual body preview")
	game.queue_free()
	await process_frame
	print("PLAYER BODY TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
