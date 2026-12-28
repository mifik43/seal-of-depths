extends SceneTree
var count:=0
var failures:=0
func check(ok:bool,what:String)->void:
	count+=1
	if not ok:
		failures+=1
		print("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	for platform in ["Linux","Windows","macOS"]:
		check(ExpeditionGraphicsProfile.native_quality("forward_plus",platform),"native opt-in "+platform)
		check(not ExpeditionGraphicsProfile.native_quality("gl_compatibility",platform),"default compatibility "+platform)
		check(not ExpeditionGraphicsProfile.native_quality("forward_plus",platform,true),"headless is not high "+platform)
	for p in ["Android","Web","iOS"]:
		for m in ["forward_plus","mobile","gl_compatibility"]:
			check(not ExpeditionGraphicsProfile.native_quality(m,p),"portable keeps renderer "+p+" "+m)
	for indoor in [false,true]:
		var e:=Environment.new()
		ExpeditionAtmosphere.grade(e,indoor)
		check(not e.ssao_enabled and not e.ssil_enabled and not e.volumetric_fog_enabled and not e.glow_enabled,"actual headless compatibility has no unsupported effects")
		check(e.adjustment_enabled and e.adjustment_saturation<1.0,"tone grading retained")
		ExpeditionGraphicsProfile.apply(e,indoor,"forward_plus","Linux",false)
		check(e.ssao_enabled and e.ssao_radius>0.0 and e.ssao_intensity>0.0,"contact AO")
		check(e.ssil_enabled and e.ssil_intensity>0.0,"indirect lighting")
		check(e.glow_enabled and e.glow_hdr_threshold>1.0,"controlled glow")
		check(e.volumetric_fog_enabled and e.volumetric_fog_density>0.0 and e.volumetric_fog_length>=36.0,"volumetric fog")
		check(e.volumetric_fog_density<.03,"nav-safe fog density")
		check(e.volumetric_fog_length==(36.0 if indoor else 80.0),"indoor and outdoor fog differ")
	for key in ExpeditionRealMaterials.HEIGHTS:
		var low:=ExpeditionRealMaterials.material(key)
		check(not low.heightmap_enabled,"compatibility height off "+key)
		var high:=ExpeditionRealMaterials.material(key)
		ExpeditionRealMaterials.apply_relief(high,key,true)
		check(high.heightmap_enabled and high.heightmap_deep_parallax,"measured relief "+key)
		check(high.heightmap_texture!=null and high.heightmap_texture.get_size()==Vector2(512,512),"512px height map "+key)
		check(high.heightmap_min_layers==8 and high.heightmap_max_layers==18,"bounded POM samples "+key)
		var tri:=ExpeditionRealMaterials.material(key,Color.WHITE,Vector3.ONE,true)
		ExpeditionRealMaterials.apply_relief(tri,key,true)
		check(not tri.heightmap_enabled,"no incompatible triplanar POM "+key)
	var water:=ExpeditionScenery.water_material()
	check(water.shader!=null and water.shader.resource_path.ends_with("flowing_water.gdshader"),"actual water shader resource")
	check(water.shader.code.contains("VIEW_MATRIX") and water.shader.code.contains("TIME") and water.shader.code.contains("NORMAL ="),"view-space wave animation")
	check(water.shader.code.contains("SPECULAR") and water.shader.code.contains("ROUGHNESS"),"physical dielectric highlight")
	check(not water.shader.code.contains("hint_screen_texture"),"portable shader without screen dependency")
	var player:=ExpeditionPlayer.new()
	root.add_child(player)
	player.build()
	player.set_visual_weapon("blade","sword","ember")
	check(is_instance_valid(player.rune_marks) and player.rune_marks.get_child_count()==20,"actual blade has inlaid runes")
	check(player.rune_marks.get_parent()==player.weapon_pivot,"inlay attached to weapon rig")
	var old:=player.rune_marks
	player.set_visual_enchant("frost")
	check(old.get_parent()==null and player.rune_marks.get_child_count()==20,"replacement does not stack meshes")
	player.set_visual_weapon("bow","shortbow","storm")
	check(player.rune_marks.get_child_count()==6,"bow markings follow different geometry")
	player.gather_swing("pickaxe")
	check(player.rune_marks==null and player.visual_enchant=="storm","tool hides rune but keeps state")
	player.set_visual_weapon("bow","shortbow","storm")
	check(is_instance_valid(player.rune_marks),"returned bow restores inlay")
	player.set_visual_weapon("blade","sword")
	check(player.rune_marks==null and player.visual_enchant.is_empty(),"unencrypted equipment has no stale glow")
	player.queue_free()
	await process_frame
	print("GRAPHICS PROFILE TESTS: %d/%d passed" % [count-failures,count])
	quit(1 if failures else 0)
