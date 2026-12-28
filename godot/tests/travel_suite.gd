extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,label:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",label)
func _initialize()->void:
	call_deferred("run")
func approach(game:Node3D,id:String)->bool:
	for entry in game.dungeon.interactables:
		if entry.id!=id:continue
		game.player.position=entry.pos+Vector3(-1.25,.9,0)
		game.player.velocity=Vector3.ZERO
		await physics_frame
		game.update_target()
		if game.near_target.get("id","")!=id:
			game.player.position=entry.pos+Vector3(0,.9,1.15)
			await physics_frame
			game.update_target()
		if game.near_target.get("id","")!=id:return false
		game.action("interact")
		return game.panel_id==id
	return false
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Тестер","human","warrior")
	check(s.travel("frontier") and not s.won and not s.city_unlocked(),"early harbour, second city gated")
	check(not s.begin_fight("golem") and not s.can_travel("crypt"),"story gate remains")
	check(s.profession("smith_accept") and s.quantity("pickaxe")==1,"early artisan quest")
	check(ExpeditionState.load_data(s.save_data())!=null,"save in early city")
	check(s.travel("wilds") and s.travel("dungeon"),"forest escape to dungeon")
	check(s.travel("wilds") and s.travel("frontier"),"forest escape to harbour")
	var old:=s.save_data();old.version=8;old.erase("npc_sim")
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	check(ExpeditionState.load_data(old)==null,"old schema cannot claim impossible old progress")
	# A closed game advances resource/world time, not the hero economy.
	var away_save:=s.save_data()
	away_save.npc_sim.saved_at=int(Time.get_unix_time_from_system())-3600
	var away:=ExpeditionState.load_data(away_save)
	check(away!=null and away.world_minutes>=s.world_minutes+360 and away.gold==s.gold,"offline world advances while hero gold stays fixed")
	away_save.npc_sim.saved_at=0
	away=ExpeditionState.load_data(away_save)
	check(away!=null and away.world_minutes==s.world_minutes+2880,"offline world capped at eight hours")
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Герой","human","warrior")
	await physics_frame
	check(await approach(game,"enter_harbour"),"real E at early harbour exit")
	game.action("travel:frontier")
	await physics_frame
	check(game.state.region=="frontier" and game.enemies.is_empty(),"scene transitions, no untouchable golem")
	check(not game.dungeon.gate_opened,"physical east gate still closed")
	check(await approach(game,"enter_wilds"),"actual forest waymark reachable")
	game.action("travel:wilds")
	await physics_frame
	check(game.state.region=="wilds","woods scene opens")
	check(await approach(game,"exit_wilds"),"real fork reachable")
	game.action("travel:frontier")
	await physics_frame
	check(game.state.region=="frontier","forest fork to harbour")
	check(await approach(game,"return_dungeon"),"actual catacomb sign")
	game.action("travel:dungeon")
	await physics_frame
	check(game.state.region=="dungeon" and not game.state.won,"returns before seal")
	game.queue_free();await process_frame
	print("TRAVEL TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
