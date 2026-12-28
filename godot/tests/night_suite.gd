extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Темнота","human","mage")
	check(s.field_spell(0).id=="ice" and s.field_spell(1).id=="meteor","class-specific base abilities")
	check(not s.equip_field_spell(0,"amber_spark"),"locked magic cannot equip")
	s.award(500)
	check(s.level>=4 and s.equip_field_spell(0,"mirror_ward"),"level unlocks original arcana")
	check(s.equip_field_spell(1,"mirror_ward") and s.field_spell(0).id=="meteor" and s.field_spell(1).id=="mirror_ward","duplicate spell swaps slots")
	var payload:=s.save_data()
	check(ExpeditionState.load_data(payload)!=null,"spell slot state persists")
	var bad:=payload.duplicate(true);bad.field_spell_slots=["forged","meteor"]
	check(ExpeditionState.load_data(bad)==null,"unknown spell rejected")
	bad=payload.duplicate(true);bad.field_spell_slots=["meteor","meteor"]
	check(ExpeditionState.load_data(bad)==null,"duplicate spell rejected")
	s.travel("wilds")
	var day:=s.field_incoming("wolf")
	check(not s.valid_field_kind("moss_warden"),"night beasts cannot be farmed by day")
	s.world_minutes=1200
	check(s.is_night() and s.field_incoming("wolf")>day,"real higher night damage")
	check(s.valid_field_kind("moss_warden") and s.field_kill("moss_warden") and s.quantity("moss_heart")==1,"actual night reward")
	s.world_minutes=480
	check(not s.field_kill("moss_warden"),"daytime reward blocked")
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.full_hints=false
	game.hud.full_hints=false
	game.new_game("Ночь","human","mage")
	await physics_frame
	check(not game.dungeon.show_markers and game.dungeon.world_markers.all(func(m):return not m.visible),"world labels hidden by default")
	game.dungeon.set_markers_visible(true)
	check(game.dungeon.world_markers.all(func(m):return m.visible),"full hints restore labels")
	game.dungeon.set_markers_visible(false)
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var normal_count:int=game.dungeon.field_mobs.size()
	game.state.world_minutes=1200
	game.update_field(.016,false)
	check(game.dungeon.field_mobs.size()>normal_count,"actual night spawn")
	var extra:ExpeditionWildMob=null
	for mob in game.dungeon.field_mobs:
		if mob.kind=="moss_warden":extra=mob;break
	check(is_instance_valid(extra) and not extra.night_rig.is_empty(),"original night enemy has actual model")
	if is_instance_valid(extra):
		game.state.world_minutes=480
		game.update_field(.016,false)
		check(not extra.live and not extra.visible and extra.collision_layer==0,"night creature vanishes without collision")
		game.state.world_minutes=1200
		game.update_field(.016,false)
		check(extra.live and extra.visible,"night creature returns safely")
	game.queue_free()
	await process_frame
	print("NIGHT TESTS: %d/%d passed"%[checks-failures,checks])
	quit(failures)
