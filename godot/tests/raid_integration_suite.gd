extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func approach(game:Node3D,id:String)->bool:
	for entry in game.dungeon.interactables:
		if entry.id!=id:continue
		for off in [Vector3(0,0,-1.35),Vector3(-1.35,0,0),Vector3(0,0,1.35),Vector3(1.35,0,0)]:
			game.player.position=entry.pos+off
			game.player.position.y=game.dungeon.ground_height(game.player.position)+.9
			game.player.velocity=Vector3.ZERO
			await physics_frame
			if game.at_realm_object(id):
				game.open_panel(id);return true
	return false
func close(game:Node3D)->void:
	game.hud.close_service();game.panel_id="";game.player.lock_controls(false)
func mob(game:Node3D,id:String)->ExpeditionWildMob:
	for m in game.dungeon.field_mobs:
		if m.kind==id and m.live:return m
	return null
func kill(game:Node3D,id:String)->bool:
	var m:=mob(game,id)
	return m!=null and m.hit(m.health) and game.record_field_kill(id)
func run()->void:
	var s:=ExpeditionState.new();s.new_hero("Ли","human","ranger","sky")
	var legacy:=s.save_data();legacy.version=18;legacy.erase("temple_record");legacy.erase("legion_run")
	check(ExpeditionState.load_data(legacy)!=null,"v18 legacy")
	check(not s.travel("seal_temple"),"wrong origin/level")
	s.award(2500);s.travel("frontier")
	check(s.travel("seal_temple"),"temple actual state route")
	check(not s.valid_field_kind("seal_keeper"),"boss locked")
	check(s.temple_activate("star").ok and s.temple_record.mistakes==1,"wrong order resets")
	for rune in ExpeditionTemplePuzzle.RUNES:check(s.temple_activate(rune).ok,"rune "+rune)
	check(not s.valid_field_kind("seal_keeper"),"guard mandatory")
	var gold:=s.gold;var xp:=s.xp
	check(s.field_kill("temple_guard") and s.gold==gold and s.xp==xp,"guard no farming")
	check(s.valid_field_kind("seal_keeper") and s.field_kill("seal_keeper") and not s.field_kill("seal_keeper"),"boss once")
	check(s.claim_temple() and not s.claim_temple() and s.quantity("seal_amulet")==1,"one relic")
	check(ExpeditionState.load_data(JSON.parse_string(JSON.stringify(s.save_data())))!=null,"JSON rune state normalized")
	check(s.travel("frontier") and s.travel("wilds") and s.travel("legion_fort"),"fort route")
	check(not s.field_kill("legion_raider_1"),"wave not started")
	for wave in range(1,4):
		check(s.legion_run.begin_wave(wave,ExpeditionLegionEncounter.BELLS[wave]),"wave "+str(wave))
		for spec in ExpeditionLegionEncounter.WAVES[wave]:
			check(s.field_kill(spec.id) and not s.field_kill(spec.id),"unique token "+spec.id)
	check(s.legion_run.finished() and s.claim_fort("legion_ring",ExpeditionLegionEncounter.REWARD_CELL) and not s.claim_fort("legion_edge",ExpeditionLegionEncounter.REWARD_CELL),"one reward choice")
	check(s.travel("wilds") and ExpeditionState.load_data(s.save_data())!=null,"departure preserves reward and valid origin")
	var app:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(app);await process_frame
	app.save_enabled=false;app.sfx.enabled=false
	var live:=ExpeditionState.new();live.new_hero("Воин","human","warrior","earth");live.award(1500);live.travel("frontier")
	app.start(live);await physics_frame
	app.open_panel("raid_gate:seal_temple");app.handle_service("raid_enter:seal_temple")
	check(live.region=="frontier","cannot remotely enter")
	close(app)
	check(await approach(app,"raid_gate:seal_temple"),"physical temple portal")
	app.handle_service("raid_enter:seal_temple");await physics_frame
	check(live.region=="seal_temple" and app.dungeon is ExpeditionSealTemple,"real temple")
	check(mob(app,"temple_guard")!=null and mob(app,"seal_keeper")==null,"guard only")
	check(kill(app,"temple_guard"),"real guard victory");await process_frame
	for rune in ExpeditionTemplePuzzle.RUNES:
		close(app);check(await approach(app,"temple_rune:"+rune),"reachable rune "+rune)
		app.handle_service("temple_activate:"+rune)
	check(live.temple_record.progress==3 and mob(app,"seal_keeper")!=null,"gate and boss appear")
	close(app);var boss:=mob(app,"seal_keeper")
	if boss!=null:
		app.player.position=boss.position+Vector3(1.0,0,0)
		for _i in range(3):app.raid_boss_response(boss)
		check(app.raid_hazard_time>0,"telegraphed temple circle")
		var hp:int=live.hp
		app.player.position+=Vector3(7,0,0);app.update_raid_hazards(2.0,false)
		check(live.hp==hp and app.raid_hazard_time==0.,"move out avoids hazard")
		check(kill(app,"seal_keeper"),"actual boss kill")
		await process_frame
	close(app);check(await approach(app,"temple_reward"),"physical chest")
	app.handle_service("temple_claim");check(live.temple_record.claimed,"actual claim")
	close(app);check(await approach(app,"exit_seal_temple"),"physical return portal")
	app.handle_service("travel:frontier");await physics_frame
	check(live.region=="frontier","returned")
	live.travel("wilds");app.start(live);await physics_frame
	check(await approach(app,"raid_gate:legion_fort"),"physical fort portal")
	app.handle_service("raid_enter:legion_fort");await physics_frame
	check(live.region=="legion_fort" and app.dungeon is ExpeditionLegionFort,"real fort")
	close(app);check(await approach(app,"fort_bell:1"),"physical first bell")
	app.handle_service("fort_begin:1");await physics_frame
	check(kill(app,"legion_raider_1"),"partial wave")
	app.field_defeat();await physics_frame
	check(live.legion_run.wave==0 and live.legion_run.defeated.is_empty() and app.dungeon.field_mobs.is_empty(),"defeat resets actual incomplete raid")
	for wave in range(1,4):
		close(app);check(await approach(app,"fort_bell:"+str(wave)),"physical bell "+str(wave))
		app.handle_service("fort_begin:"+str(wave));await physics_frame
		check(live.legion_run.wave==wave and live.legion_run.phase=="active","active real wave")
		if wave==2:
			close(app);check(await approach(app,"fort_platform:shield"),"physical platform")
			app.handle_service("fort_use:shield");check(live.legion_run.ward_charges==2,"ward real charges")
		if wave==3:
			close(app);app.player.position=ExpeditionDungeon.cell_position(Vector2i(16,3))+Vector3.UP*.9
			var commander:=mob(app,"legion_commander")
			if commander!=null:
				for _i in range(3):app.raid_boss_response(commander)
				check(not live.legion_run.pending.is_empty() and app.raid_hazard_time>0.,"commander warning")
				var hp:int=live.hp
				app.player.position=ExpeditionDungeon.cell_position(Vector2i(19,5))+Vector3.UP*.9
				app.update_raid_hazards(3.0,false)
				check(live.hp==hp and live.legion_run.pending.is_empty(),"safe tile avoids real hazard")
		for spec in ExpeditionLegionEncounter.WAVES[wave]:
			check(kill(app,spec.id),"verified kill "+spec.id);await process_frame
	close(app);check(await approach(app,"fort_reward"),"physical fort chest")
	app.handle_service("fort_claim:legion_edge")
	check(live.legion_run.reward=="legion_edge","choice from physical chest")
	app.queue_free();await process_frame
	print("RAID INTEGRATION: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
