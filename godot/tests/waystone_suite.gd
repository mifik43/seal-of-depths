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
func approach(game:Node3D,id:String)->void:
	game.hud.close_service()
	var p:Vector3=game.waystone_models[id].entry.pos
	game.player.position=p+Vector3(-1.30,.90,0)
	game.player.position.y=game.dungeon.ground_height(game.player.position)+.90
	game.player.rotation.y=-PI/2
	game.player.camera.rotation.x=0
	await physics_frame
	game.action("interact")
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Путник","human","warrior")
	check(not s.activate_waystone("harbour"),"must be in matching region")
	check(not s.activate_waystone("invalid"),"unknown stone denied")
	s.travel("frontier")
	check(not s.activate_waystone("ironwatch"),"city gate prevents early activation")
	check(s.activate_waystone("harbour") and not s.activate_waystone("harbour"),"attune once")
	var gold:=s.gold
	check(not s.waystone_travel("harbour","forest") and s.gold==gold,"unvisited destination cannot charge or teleport")
	s.travel("wilds")
	check(s.activate_waystone("forest"),"activate forest")
	check(not s.waystone_travel("harbour","forest"),"origin region is enforced")
	s.active_enemy="slime"
	check(not s.waystone_travel("forest","harbour"),"turn combat blocks transit")
	s.active_enemy=""
	s.gold=0
	check(not s.waystone_travel("forest","harbour"),"fare required")
	s.gold=100
	var minutes:=s.world_minutes
	check(s.waystone_travel("forest","harbour") and s.region=="frontier" and s.gold==95 and s.world_minutes==minutes+10,"paid transit and world time")
	check(s.waystone_travel("harbour","forest") and s.region=="wilds" and s.wild_origin=="frontier","return journey and valid approach")
	check(not s.waystone_travel("forest","crypt"),"cannot bypass story dungeon entry")
	var saved:=s.save_data()
	check(ExpeditionState.load_data(saved)!=null,"version13 round trip")
	var old:=saved.duplicate(true);old.version=12;old.erase("waystones")
	var restored:=ExpeditionState.load_data(old)
	check(restored!=null and restored.waystones.is_empty(),"old version12 migrates empty")
	for id in ["ironwatch","pass","moonwood","bogus"]:
		var bad:=saved.duplicate(true);bad.waystones[id]=true
		check(ExpeditionState.load_data(bad)==null,"impossible imported attunement: "+id)
	var bad:=saved.duplicate(true);bad.waystones.forest=1
	check(ExpeditionState.load_data(bad)==null,"strict boolean")
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Путник","human","warrior")
	game.state.travel("frontier")
	game.start(game.state)
	await physics_frame
	check(game.waystone_models.size()==2,"both town monoliths visible")
	check(not game.dungeon.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionWaystones.STONES.harbour.cell).is_empty(),"Harbour stone reachable from town arrival")
	game.open_panel("waystone:harbour")
	game.player.position=ExpeditionDungeon.cell_position(Vector2i(12,10))+Vector3(0,.9,0)
	game.handle_service("waystone_attune")
	check(not game.state.waystones.has("harbour"),"remote button cannot attune")
	await approach(game,"harbour")
	check(game.panel_id=="waystone:harbour" and game.hud.service_open,"real E opens stone")
	game.handle_service("waystone_attune")
	check(game.state.waystones.has("harbour") and game.waystone_models.harbour.runes.visible,"free attune and luminous rune")
	await approach(game,"ironwatch")
	game.handle_service("waystone_attune")
	check(not game.state.waystones.has("ironwatch"),"forced interaction still respects locked city")
	# Fixture earns all three existing gate conditions. No teleport rule changes
	# the physical gate, and an unlocked city can be attuned and revisited.
	game.state.won=true
	game.state.enemy_hp.warden=0
	game.state.smith_stage=2
	game.state.frontier_ore=true
	game.state.enemy_hp.golem=0
	game.hud.close_service()
	game.start(game.state)
	await physics_frame
	check(not game.dungeon.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionWaystones.STONES.ironwatch.cell).is_empty(),"Ironwatch stone physically reachable through opened gate")
	await approach(game,"ironwatch")
	game.handle_service("waystone_attune")
	check(game.state.city_unlocked() and game.state.waystones.has("ironwatch"),"story-unlocked Ironwatch physically attuned")
	game.handle_service("waystone_go:harbour")
	check(ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.harbour.arrival,"Ironwatch returns into Harbour")
	await approach(game,"harbour")
	game.handle_service("waystone_go:ironwatch")
	check(ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.ironwatch.arrival and game.state.city_unlocked(),"Harbour to Ironwatch after story gate")
	var test_path:="user://waystone_suite_"+str(Time.get_ticks_usec())+".json"
	check(ExpeditionSave.save(game.state,test_path),"save actual teleported game")
	var disk_save:=ExpeditionSave.load_saved(test_path)
	check(disk_save!=null and disk_save.waystones.has("ironwatch") and disk_save.waystones.has("harbour") and disk_save.gold==game.state.gold,"real disk save preserves attunements and fares")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(test_path))
	game.hud.close_service()
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	check(game.waystone_models.size()==2,"both forest stones spawn")
	check(not game.dungeon.grid.get_id_path(ExpeditionWilds.WILD_ARRIVAL,ExpeditionWaystones.STONES.forest.cell).is_empty() and not game.dungeon.grid.get_id_path(ExpeditionWilds.WILD_ARRIVAL,ExpeditionWaystones.STONES.settlement.cell).is_empty(),"forest stones reachable by actual terrain grid")
	await approach(game,"forest")
	game.handle_service("waystone_attune")
	check(game.state.waystones.has("forest"),"real forest stone activation")
	var mob:ExpeditionWildMob=game.dungeon.field_mobs[0]
	var before:Vector3=mob.position
	mob.position=game.player.position+Vector3(3,0,0)
	mob.hot=true
	game.handle_service("waystone_go:harbour")
	check(game.state.region=="wilds","live field threat prevents teleport")
	mob.hot=false;mob.hero_engaged=false;mob.position=before
	var fare_gold:int=game.state.gold
	game.handle_service("waystone_go:harbour")
	check(game.state.region=="frontier" and game.state.gold==fare_gold-5 and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.harbour.arrival,"actual cross-region arrival")
	await approach(game,"harbour")
	game.handle_service("waystone_go:forest")
	check(game.state.region=="wilds" and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.forest.arrival,"actual return arrival")
	await approach(game,"settlement")
	game.handle_service("waystone_attune")
	check(game.state.waystones.has("settlement"),"second forest stone activated")
	var old_area:Node3D=game.dungeon
	game.handle_service("waystone_go:forest")
	check(game.dungeon==old_area and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.forest.arrival,"same-region transit preserves live area")
	# Verify every high-level destination is traversable and spawned on the
	# actual map, with story gates already legitimately satisfied by fixture.
	game.state.level=3
	game.state.region="highlands"
	game.start(game.state)
	await physics_frame
	check(game.waystone_models.has("pass") and not game.dungeon.grid.is_point_solid(ExpeditionWaystones.STONES.pass.arrival),"mountain stone and arrival clear")
	await approach(game,"pass")
	game.handle_service("waystone_attune")
	check(game.state.waystones.has("pass"),"mountain stone attuned")
	game.state.highland_quest=2
	game.state.region="moonwood"
	game.start(game.state)
	await physics_frame
	check(game.waystone_models.has("moonwood") and not game.dungeon.grid.is_point_solid(ExpeditionWaystones.STONES.moonwood.arrival),"moonwood stone and arrival clear")
	await approach(game,"moonwood")
	game.handle_service("waystone_attune")
	check(game.state.waystones.has("moonwood"),"moonwood stone attuned")
	game.handle_service("waystone_go:pass")
	check(game.state.region=="highlands" and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionWaystones.STONES.pass.arrival,"moonwood returns via attuned pass")
	game.queue_free()
	await process_frame
	print("WAYSTONES ",checks-failures," passed, ",failures," failed")
	quit(1 if failures>0 else 0)
