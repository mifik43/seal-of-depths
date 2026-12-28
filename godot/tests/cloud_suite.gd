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
func run()->void:
	var recovery:="SEAL3D-"+"a".repeat(64)
	var token:="SEAL3D-S-"+"b".repeat(64)
	check(ExpeditionCloudAccount.valid_key(recovery),"recovery key shape")
	check(ExpeditionCloudAccount.valid_token(token),"session shape")
	check(not ExpeditionCloudAccount.valid_token(recovery) and not ExpeditionCloudAccount.valid_key(token),"credentials not interchangeable")
	check(not ExpeditionCloudAccount.valid_key("SEAL3D-"+"z".repeat(64)),"malformed key rejected")
	var parsed:=ExpeditionCloudAccount.decode_response(HTTPRequest.RESULT_SUCCESS,200,JSON.stringify({"ok":true,"slots":[]}).to_utf8_buffer())
	check(parsed.ok,"valid response")
	parsed=ExpeditionCloudAccount.decode_response(HTTPRequest.RESULT_SUCCESS,403,JSON.stringify({"ok":false,"error":"origin_denied"}).to_utf8_buffer())
	check(not parsed.ok and parsed.error=="origin_denied","server errors")
	parsed=ExpeditionCloudAccount.decode_response(HTTPRequest.RESULT_SUCCESS,200,"".to_utf8_buffer())
	check(not parsed.ok,"empty response denied")
	parsed=ExpeditionCloudAccount.decode_response(HTTPRequest.RESULT_CANT_CONNECT,0,PackedByteArray())
	check(parsed.error=="network_error","offline response")
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.open_cloud()
	check(game.hud.service_open and game.panel_id=="cloud","cabinet available from character creation")
	check(is_instance_valid(game.hud.cloud_name) and is_instance_valid(game.hud.cloud_key),"registration and login fields")
	check(not game.cloud.register("") and not game.cloud.login("invalid"),"local input validation")
	check(not game.cloud.busy,"invalid input never connects")
	game.cloud.set_session(token)
	game.cloud.account={"id":"synthetic","displayName":"Тестер"}
	game.cloud.slots=[{"slot":1,"revision":0,"hero":null},{"slot":2,"revision":1,"hero":{"name":"Герой","level":4,"region":"wilds"}},{"slot":3,"revision":0,"hero":null},{"slot":4,"revision":0,"hero":null}]
	game.draw_cloud()
	check(game.hud.service_open and game.cloud.slots.size()==4,"four cloud slots")
	var s:=ExpeditionState.new();s.new_hero("Лиара","human","warrior")
	game.cloud_completed("get:2",200,{"ok":true,"code":ExpeditionSave.portable_code(s)})
	check(not game.cloud_pending_code.is_empty(),"download requires explicit restore confirmation")
	game.cloud_action("cloud_confirm_load")
	check(not game.started,"save disabled refuses mutation")
	game.cloud_action("cloud_cancel")
	check(game.cloud_pending_code.is_empty(),"cancel clears pending data")
	game.hud.close_service()
	var fixture_slots:Array=game.cloud.slots.duplicate(true)
	game.cloud.set_session("")
	game.start(s)
	game.open_cloud()
	game.cloud.set_session(token)
	game.cloud.account={"id":"synthetic","displayName":"Тестер"}
	game.cloud.slots=fixture_slots
	game.draw_cloud()
	check(game.player.controls_locked,"cabinet pauses game controls")
	game.cloud_action("cloud_save:2")
	check(game.cloud_pending_slot==2 and game.cloud_pending_revision==1 and not game.cloud_pending_code.is_empty(),"slot upload is explicit CAS confirmation")
	game.cloud_action("cloud_cancel")
	game.hud.close_service()
	check(not game.player.controls_locked,"closing cabinet unlocks game")
	game.cloud.set_session("")
	check(game.cloud.token=="" and game.cloud.account.is_empty() and game.cloud.slots.is_empty(),"logout clears memory")
	root.remove_child(game);game.queue_free()
	await process_frame
	print("CLOUD TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
