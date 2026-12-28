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
func face(game:Node3D,pos:Vector3)->void:
	var direction:Vector3=pos-game.player.position
	game.player.rotation.y=atan2(-direction.x,-direction.z)
	game.player.camera.rotation.x=0

func pure()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Тестер","human","warrior")
	check(not s.camp_advance(),"camp quest only available in wilds")
	s.travel("wilds")
	s.give("hatchet")
	s.give("pickaxe")
	check(s.world_minutes==480 and not s.is_night(),"08:00 initial clock")
	s.advance_world(600)
	check(s.is_night() and s.clock_label().contains("18:00"),"deterministic day to night")
	s.advance_world(360)
	check(s.is_night() and s.clock_label().contains("00:00"),"day rollover")
	check(s.camp_advance() and s.camp_stage==1 and not s.camp_advance(),"founding quest cannot be claimed early")
	s.give("timber",60)
	s.give("wolf_pelt",6)
	s.give("stone_chunk",50)
	s.give("ore",12)
	s.give("herb",8)
	for i in range(3):
		check(s.construct(["floor","tent","campfire"][i],Vector2i(40+i,15)),"build foundation")
	check(s.camp_ready() and s.camp_advance() and s.camp_stage==2,"foundation award exact once")
	check(s.construct("sawmill",Vector2i(40,16)) and s.construct("forge",Vector2i(41,16)),"build workshops")
	var timber:=s.quantity("timber")
	check(not s.process_resource("41,16","planks"),"wrong workstation cannot craft")
	check(s.process_resource("40,16","planks") and s.quantity("timber")==timber-2 and s.quantity("planks")==3,"sawmill consumes exact inputs")
	check(s.construct("storehouse",Vector2i(42,16)),"storage building costs processed material")
	check(s.process_resource("41,16","iron_ingot") and s.process_resource("41,16","brick"),"forge ingot and brick")
	check(s.camp_processed==3 and s.camp_advance() and s.camp_stage==3,"workshop quest progresses")
	check(not s.storage_transfer("42,16",s.weapon,1,true),"cannot deposit equipped last weapon")
	var qty:=s.quantity("timber")
	check(s.storage_transfer("42,16","timber",4,true) and s.storage["42,16"].timber==4 and s.quantity("timber")==qty-4,"deposit exact count")
	check(not s.demolish(Vector2i(42,16)),"occupied chest cannot be demolished")
	check(not s.storage_transfer("42,16","timber",5,false),"cannot withdraw unavailable count")
	check(s.storage_transfer("42,16","timber",2,false) and s.storage["42,16"].timber==2 and s.quantity("timber")==qty-2,"withdraw exact count")
	var loaded:=ExpeditionState.load_data(s.save_data())
	check(loaded!=null and loaded.storage["42,16"].timber==2 and loaded.camp_stage==3 and loaded.is_night(),"storage, clock, camp survive reload")
	check(loaded.storage_transfer("42,16","timber",2,false) and loaded.demolish(Vector2i(42,16)) and not loaded.storage.has("42,16"),"empty chest may be demolished")
	check(s.field_kill("wolf") and s.field_kill("wolf") and s.field_kill("bandit") and s.camp_night_kills==3,"night hunt counts three real rewards")
	check(s.camp_advance() and s.camp_stage==4 and not s.camp_advance(),"final settlement reward not repeatable")
	for id in ExpeditionState.LOCATIONS:
		s.discover_field(id)
	check(s.claim_survey() and not s.claim_survey(),"survey reward once")
	var malformed:=s.save_data()
	malformed.storage["99,99"]={"timber":1}
	check(ExpeditionState.load_data(malformed)==null,"orphan storage rejected")
	malformed=s.save_data()
	malformed.camp_night_kills=0
	check(ExpeditionState.load_data(malformed)==null,"inconsistent finished stage rejected")
	var old:=s.save_data()
	old.version=5
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	for k in ["world_minutes","camp_stage","camp_processed","camp_night_kills","survey_claimed","storage"]:
		old.erase(k)
	# Version five had no storehouse/workshops; use a genuine pre-0.8 layout.
	old.buildings={"40,15":"floor"}
	var migrated:=ExpeditionState.load_data(old)
	check(migrated!=null and migrated.world_minutes==480 and migrated.camp_stage==0,"v5 saves migrate")
	s.travel("frontier")
	s.gold=maxi(100,s.gold)
	check(s.ally_hire("guardian"),"resource assistant hired in town")
	s.travel("wilds")
	var focus:int=s.ally_focus.guardian
	var c:=ExpeditionBuildRules.TREES[0]
	check(s.gather_by_ally("guardian",c) and s.ally_focus.guardian==focus-6 and not s.gather_by_ally("guardian",c),"ally gathers finite resource once")
	check(ExpeditionNetworkRules.valid_endpoint("ws://127.0.0.1:9080") and ExpeditionNetworkRules.valid_endpoint("wss://game.example.org/rpg"),"local WS and verified remote WSS endpoints")
	for endpoint in ["ws://game.example.org:9080","https://game.example.org","wss://user@game.example.org/rpg","wss://game.example.org/rpg?key=abc","wss://game..example.org","wss://game.example.org:99999","wss://game.example.org/../rpg"]:
		check(not ExpeditionNetworkRules.valid_endpoint(endpoint),"reject unsafe endpoint "+endpoint)

func run()->void:
	pure()
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Тест лагеря","human","warrior")
	game.state.travel("frontier")
	check(game.state.ally_hire("guardian"),"live gathering companion contract")
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var area:ExpeditionWilds=game.dungeon
	var before:float=area.daylight.light_energy
	game.state.advance_world(780)
	area.apply_daylight(game.state.world_minutes)
	check(area.daylight.light_energy<before,"actual world lighting changes at night")
	var npc:Dictionary=area.npcs.settler
	game.player.position=npc.node.position+Vector3(-1.5,0.9,0)
	face(game,npc.node.position)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="settler","real settlement NPC dialog")
	game.action("camp_advance")
	check(game.state.camp_stage==1,"actual camp quest begins")
	game.hud.close_service()
	game.state.give("timber",32)
	game.state.give("stone_chunk",12)
	game.state.give("wolf_pelt",5)
	var c:=Vector2i(40,17)
	check(game.state.construct("sawmill",c),"build actual workstation state")
	area.spawn_building("sawmill",c)
	game.player.position=ExpeditionDungeon.cell_position(c)+Vector3(-1.7,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="workstation","actual sawmill opens UI")
	var before_timber:int=game.state.quantity("timber")
	game.action("process:planks")
	check(game.state.quantity("planks")==3 and game.state.quantity("timber")==before_timber-2,"actual processing UI")
	game.hud.close_service()
	var store_cell:=Vector2i(42,17)
	check(game.state.construct("storehouse",store_cell),"build actual storehouse state")
	area.spawn_building("storehouse",store_cell)
	game.player.position=ExpeditionDungeon.cell_position(store_cell)+Vector3(-1.7,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="storehouse","actual chest opens storage UI")
	game.action("deposit:timber:2")
	check(game.state.storage["42,17"].timber==2,"real deposit UI")
	game.action("withdraw:timber:1")
	check(game.state.storage["42,17"].timber==1,"real withdrawal UI")
	game.hud.close_service()
	game.state.give("hatchet")
	var tree:=ExpeditionBuildRules.TREES[0]
	var key:=ExpeditionBuildRules.cell_key(tree)
	var pos:=ExpeditionDungeon.cell_position(tree)
	game.player.position=pos+Vector3(-2.2,0.9,0)
	game.allies.guardian.position=pos+Vector3(-1.4,0.9,0)
	game.allies.guardian.action_clock=0
	await physics_frame
	check(game.assign_gather("guardian","tree"),"assign nearby resource")
	# Fixture positions an ally next to the selected object; live controller
	# still applies strikes, focus cost, removal and state transaction.
	var selected:String=game.gather_orders.guardian
	var rec:Dictionary=area.structures[selected]
	game.allies.guardian.position=rec.node.position+Vector3(-1.4,0.9,0)
	for i in range(5):
		if not game.gather_orders.has("guardian"):
			break
		game.allies.guardian.action_clock=0
		game.execute_gather("guardian",game.allies.guardian,0.1)
	check(not area.structures.has(selected) and game.state.world_destroyed.has(selected),"actual companion gathering removes natural collider")
	game.queue_free()
	await process_frame
	print("CAMP TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
