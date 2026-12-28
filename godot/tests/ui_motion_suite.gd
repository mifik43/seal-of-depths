extends SceneTree
var checks:int=0
var failures:int=0
func _initialize()->void:
	call_deferred("run")
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func settle(seconds:float=.29)->void:
	await create_timer(seconds).timeout
func find_card(hud:ExpeditionHUD,item_id:String)->Button:
	var grid:=hud.dialog_body.find_child("InventoryItems",true,false)
	if is_instance_valid(grid):
		for child in grid.get_children():
			if child is Button and str(child.get_meta("item_id",""))==item_id:return child
	return null
func run()->void:
	root.size=Vector2i(1280,720)
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Проверка интерфейса","human","warrior")
	game.set_physics_process(false)
	game.player.set_physics_process(false)
	var hud:ExpeditionHUD=game.hud
	hud.set_reduced_motion(false,false)
	game.state.give("sword")
	game.state.give("dagger")
	game.action("inventory")
	check(hud.service_open and game.player.controls_locked and hud.dialog.visible,"inventory opens through real game action immediately")
	check(hud.dialog.scale.x<1.0 and hud.dialog.modulate.a<1.0 and hud.dialog_veil.visible,"opening has anchored scale/fade and veil")
	check(hud.dialog.mouse_behavior_recursive==Control.MOUSE_BEHAVIOR_ENABLED,"opening buttons immediately available")
	await settle()
	check(hud.dialog.scale.is_equal_approx(Vector2.ONE) and is_equal_approx(hud.dialog.modulate.a,1.0),"opening settles to unscaled readable geometry")
	game.action("filter:weapon")
	check(hud.service_open and hud.dialog.scale.is_equal_approx(Vector2.ONE) and hud.dialog_body.modulate.a<1.0,"category change fades content rather than page frame")
	var card:=find_card(hud,"sword")
	check(card!=null and card.visible,"category retains a selectable real item")
	card.button_down.emit()
	await settle(.10)
	check(card.scale.x<.99,"button press gives immediate tactile-scale response")
	card.button_up.emit()
	await settle(.17)
	check(card.scale.is_equal_approx(Vector2.ONE),"button release restores hit target size")
	card.pressed.emit()
	var detail:=hud.dialog_body.find_child("InventoryDetail",true,false) as Control
	check(hud.inventory_selected_id=="sword" and detail.modulate.a<1.0,"selection animates inspector without changing campaign")
	var before_gold:int=game.state.gold
	game.action("equip:sword")
	check(game.state.weapon=="sword" and game.state.gold==before_gold,"actual controller equips item once")
	check(hud.dialog_notice.visible and hud.dialog_notice.text.contains("Экипировано"),"confirmed transaction feedback survives rebuilding inventory")
	card=find_card(hud,"sword")
	check(card!=null and card.has_meta("ui_feedback_tween"),"new equipped card receives feedback pulse")
	await settle(.49)
	check(card.modulate.is_equal_approx(Color.WHITE),"card pulse returns to original appearance")
	# A purchase uses the same authoritative controller path and row/card
	# refresh; check success and refusal separately.
	game.state.gold=100
	game.open_panel("merchant")
	var qty:int=game.state.quantity("potion")
	game.action("buy:potion")
	check(game.state.quantity("potion")==qty+1 and hud.dialog_notice.text.contains("Куплено"),"real purchase renews row and confirms success")
	game.state.gold=0
	qty=game.state.quantity("potion")
	game.action("buy:potion")
	check(game.state.quantity("potion")==qty and hud.dialog_notice.text.contains("Не выполнено"),"failed purchase cannot animate as success")
	# Switching rapidly cannot revive a stale tween or disable the new view.
	hud.close_service()
	check(not hud.service_open and not game.player.controls_locked,"close releases gameplay controls immediately")
	check(hud.dialog.mouse_behavior_recursive==Control.MOUSE_BEHAVIOR_DISABLED and hud.dialog.focus_behavior_recursive==Control.FOCUS_BEHAVIOR_DISABLED,"closing visuals have no pointer/focus input")
	game.action("menu:hero")
	game.action("skills")
	await settle(.30)
	check(hud.service_open and hud.dialog.visible and game.panel_id=="skills" and hud.dialog.mouse_behavior_recursive==Control.MOUSE_BEHAVIOR_ENABLED,"rapid close/reopen/switch keeps latest menu")
	hud.close_service()
	await settle(.24)
	check(not hud.dialog.visible and not hud.dialog_veil.visible and not hud.service_open,"closing removes visual overlay after short fade")
	game.action("map")
	await settle()
	var tile:=hud.dialog_body.find_child("MapHeroMarker",true,false) as ColorRect
	check(tile!=null and tile.mouse_filter==Control.MOUSE_FILTER_IGNORE,"map marker is decorative, not input layer")
	if tile!=null:
		var old:=tile.color
		await settle(.36)
		check(not old.is_equal_approx(tile.color),"map hero marker gently animates")
	game.action("menu:system")
	var button:=hud.dialog_body.get_node_or_null("MotionPreference") as Button
	check(button!=null and button.text.contains("Полные"),"motion preference accessible in system menu")
	hud.set_reduced_motion(true,true)
	var preference:=ExpeditionUIMotion.new()
	check(preference.read_preference(),"reduced-motion choice persists in standalone UI preference")
	check(hud.ui_motion.reduced and hud.dialog.modulate==Color.WHITE and hud.dialog.scale==Vector2.ONE,"reduced mode cancels active page movement")
	hud.close_service()
	check(not hud.dialog.visible and not hud.dialog_veil.visible,"reduced-mode close is instantaneous")
	game.action("inventory")
	check(hud.dialog.visible and hud.dialog.modulate==Color.WHITE and hud.dialog.scale==Vector2.ONE,"reduced-mode open is instantaneous")
	hud.close_service()
	hud.ui_motion.set_preference(false,true)
	game.queue_free()
	await process_frame
	# Separate actual HUD layouts match physical screen sizes/rotations,
	# including 320px mobile. Motion cannot grow outside viewport.
	var hero:=ExpeditionState.new()
	hero.new_hero("Мобильный герой","human","warrior")
	hero.give("sword")
	for size in [Vector2i(1280,720),Vector2i(390,844),Vector2i(320,568),Vector2i(844,390)]:
		root.size=size
		var h:=ExpeditionHUD.new()
		root.add_child(h)
		h.build(size!=Vector2i(1280,720))
		h.show_game()
		h.set_reduced_motion(false,false)
		h.clear_service("Рюкзак")
		h.add_inventory(hero,"all")
		for i in range(3):await process_frame
		var bounds:=Rect2(Vector2.ZERO,h.root.size).grow(1)
		check(bounds.encloses(h.dialog.get_global_rect()),"animated panel fits "+str(size))
		await settle()
		check(h.dialog_body.size.x<=h.service_scroll.size.x+1,"inventory no horizontal overflow "+str(size))
		h.close_service()
		await settle(.20)
		check(not h.dialog.visible,"mobile/desktop fade completed "+str(size))
		h.queue_free()
		await process_frame
	print("UI MOTION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
