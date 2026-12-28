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
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Путник","human","warrior")
	var s:ExpeditionState=game.state
	var home:=Vector2i(40,16)
	var logs:=Vector2i(41,16)
	var store:=Vector2i(42,16)
	var farm:=Vector2i(43,16)
	var quarry:=Vector2i(44,16)
	var hk:=ExpeditionBuildRules.cell_key(home)
	var lk:=ExpeditionBuildRules.cell_key(logs)
	var sk:=ExpeditionBuildRules.cell_key(store)
	check(not s.settlement_recruit(hk),"no remote recruitment")
	s.travel("wilds")
	for item in ["timber","stone_chunk","wolf_pelt","planks"]:s.give(item,40)
	check(s.construct("tent",home) and s.construct("lumberyard",logs) and s.construct("storehouse",store),"real costs and buildings")
	check(s.construct("farm",farm) and s.construct("quarry",quarry),"field and quarry buildings")
	s.give("hatchet")
	s.give("trail_ration",5)
	check(s.storage_transfer(sk,"hatchet",1,true) and s.storage_transfer(sk,"trail_ration",5,true),"real warehouse deposits")
	game.start(s)
	await physics_frame
	var area:ExpeditionWilds=game.dungeon
	check(area.structures.has(lk) and area.structures.has(ExpeditionBuildRules.cell_key(farm)) and area.structures.has(ExpeditionBuildRules.cell_key(quarry)),"all three 3D facility models instantiate")
	check(area.grid.is_point_solid(logs) and not area.grid.is_point_solid(farm) and area.grid.is_point_solid(quarry),"correct collision grid")
	s.gold=0
	check(not s.settlement_recruit(hk),"fee required")
	s.gold=100
	# Enter from the actual settlement panel, then use action IDs from buttons.
	var leona:Vector3=area.npcs["settler"].node.position
	game.player.position=leona+Vector3(-1.7,.9,0)
	game.player.rotation.y=-PI/2
	game.player.camera.rotation.x=0
	await physics_frame
	game.action("interact")
	check(game.panel_id=="settler","real NPC interaction opens Leona")
	game.action("settlement")
	check(game.panel_id=="settlement" and game.hud.service_open,"settlement management panel opens")
	game.action("settler_recruit:"+hk)
	check(s.gold==100-ExpeditionSettlement.FEE and s.settlement.workers.has(hk),"hire by live action deducts fee")
	check(area.settlers.has(hk) and is_instance_valid(area.settlers[hk].node),"recruited resident physically visible")
	game.action("settler_assign:"+hk+":"+lk)
	check(s.settlement.workers[hk].work==lk,"live work assignment")
	check(not s.demolish(home) and not s.demolish(logs),"occupied structures protected")
	s.advance_world(180)
	check(s.storage[sk].timber==4 and s.storage[sk].trail_ration==4,"world clock advances actual production")
	var saved:=s.save_data()
	var loaded:=ExpeditionState.load_data(saved)
	check(loaded!=null and loaded.settlement.workers[hk].work==lk and loaded.storage[sk].timber==4,"production and roster persist")
	var legacy:=saved.duplicate(true);legacy.version=11;legacy.erase("settlement");legacy.erase("pets");legacy.erase("guilds")
	for enemy in ExpeditionState.OBSIDIAN_ENEMIES:legacy.enemy_hp.erase(enemy)
	for c in [logs,farm,quarry]:legacy.buildings.erase(ExpeditionBuildRules.cell_key(c))
	var migrated:=ExpeditionState.load_data(legacy)
	check(migrated!=null and migrated.settlement.workers.is_empty() and migrated.buildings[hk]=="tent" and migrated.storage[sk].timber==4,"v11 saves preserve old construction and storage, default empty settlement")
	var offline:=saved.duplicate(true)
	offline.npc_sim.saved_at=int(Time.get_unix_time_from_system())-28800
	loaded=ExpeditionState.load_data(offline)
	check(loaded!=null and loaded.storage[sk].timber==20 and not loaded.storage[sk].has("trail_ration"),"offline capped paid shifts")
	game.action("settler_dismiss:"+hk)
	check(not s.settlement.workers.has(hk) and not area.settlers.has(hk),"dismiss removes resident model")
	check(s.demolish(home) and s.demolish(logs),"dismiss frees structures")
	game.queue_free()
	await process_frame
	print("SETTLEMENT INTEGRATION ",checks-failures," passed, ",failures," failed")
	quit(1 if failures>0 else 0)
