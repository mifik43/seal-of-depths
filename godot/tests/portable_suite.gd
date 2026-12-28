extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,description:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",description)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Лиара","human","warrior")
	s.award(200)
	s.travel("wilds")
	check(s.travel("highlands"),"mountain save fixture")
	check(s.accept_highland(),"accept")
	for id in ExpeditionState.HIGHLAND_LOCATIONS:
		s.visit_highland(id)
	s.field_kill("troll")
	s.claim_highland("ridge_edge")
	var code:=ExpeditionSave.portable_code(s)
	check(code.begins_with(ExpeditionSave.PORTABLE_PREFIX),"prefixed portable code")
	check(code.length()<ExpeditionSave.PORTABLE_LIMIT,"bounded code")
	var imported:=ExpeditionSave.from_portable(code)
	check(imported!=null and imported.hero_name==s.hero_name and imported.region=="highlands" and imported.highland_reward=="ridge_edge","round trip all state")
	check(ExpeditionSave.from_portable("\n"+code+"\n")!=null,"clipboard surrounding whitespace")
	check(ExpeditionSave.from_portable(code.left(code.length()-1)+"!") == null,"corrupted checksum rejected")
	check(ExpeditionSave.from_portable("SEAL-GODOT-1:###:bad")==null,"malformed base64 rejected")
	check(ExpeditionSave.from_portable("SEAL-GODOT-1:"+"a".repeat(ExpeditionSave.PORTABLE_LIMIT+1))==null,"oversized rejected")
	check(ExpeditionSave.from_portable("{\"version\":7}")==null,"not arbitrary legacy JSON")
	check(ExpeditionSave.portable_code(null)=="","null rejected")
	var battle:=ExpeditionState.new()
	battle.new_hero("Боец","human","warrior")
	battle.begin_fight("skeleton")
	check(ExpeditionSave.portable_code(battle)=="","active combat not exported")
	check(ExpeditionSave.resolve_mobile("auto",false,false)==false,"desktop auto")
	check(ExpeditionSave.resolve_mobile("auto",false,true),"mobile web auto")
	check(ExpeditionSave.resolve_mobile("desktop",true,true)==false,"manual desktop override")
	check(ExpeditionSave.resolve_mobile("mobile",false,false),"manual mobile override")
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.change_layout("mobile")
	check(game.mobile and game.hud.mobile_stick!=null,"touch layout selectable on desktop")
	game.change_layout("desktop")
	check(not game.mobile and not game.hud.touch_controls.visible,"desktop layout selectable")
	game.open_transfer()
	check(game.hud.service_open and game.hud.transfer_input!=null,"import before creating hero")
	game.hud.transfer_input.text=code
	game.transfer_check()
	check(not game.hud.transfer_confirm.disabled,"valid import explicit confirmation")
	game.hud.transfer_input.text=code+"x"
	game.transfer_check()
	check(game.hud.transfer_confirm.disabled,"invalid import cannot confirm")
	game.hud.close_service()
	game.start(imported)
	game.set_background_paused(true)
	check(game.background_paused and game.player.controls_locked,"background suspends")
	var clock:float=game.world_clock
	game._physics_process(3.0)
	check(game.world_clock==clock,"background suspends world time")
	game.set_background_paused(false)
	check(not game.background_paused and not game.player.controls_locked,"resume movement")
	game.open_transfer()
	check(game.hud.transfer_export.text==ExpeditionSave.portable_code(game.state),"active export content")
	game.hud.close_service()
	check(not game.player.controls_locked,"closing transfer unlocks")
	root.remove_child(game);game.queue_free()
	await process_frame
	print("PORTABLE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
