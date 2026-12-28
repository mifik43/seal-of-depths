extends SceneTree

var checks:int=0
var failures:int=0
var received:PackedStringArray=[]
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: "+what)
func _initialize()->void:call_deferred("run")
func settle()->void:
	for i in range(6):await process_frame
func touch(position:Vector2,index:int,pressed:bool,cancel:bool=false)->void:
	var event:=InputEventScreenTouch.new()
	event.position=position;event.index=index;event.pressed=pressed;event.canceled=cancel
	root.push_input(event,true)
func drag(position:Vector2,index:int,relative:Vector2)->void:
	var event:=InputEventScreenDrag.new()
	event.position=position;event.index=index;event.relative=relative;event.screen_relative=relative
	root.push_input(event,true)
func emulated(position:Vector2,pressed:bool)->void:
	var event:=InputEventMouseButton.new()
	event.position=position;event.device=InputEvent.DEVICE_ID_EMULATION;event.button_index=MOUSE_BUTTON_LEFT;event.pressed=pressed
	root.push_input(event,true)
func mouse(position:Vector2,pressed:bool)->void:
	var event:=InputEventMouseButton.new()
	event.position=position;event.button_index=MOUSE_BUTTON_LEFT;event.pressed=pressed
	root.push_input(event,true)
func mouse_drag(position:Vector2,relative:Vector2)->void:
	var event:=InputEventMouseMotion.new()
	event.position=position;event.relative=relative;event.screen_relative=relative;event.button_mask=MOUSE_BUTTON_MASK_LEFT
	root.push_input(event,true)
func drain_camera(player:ExpeditionPlayer)->void:
	for i in range(90):player.apply_smoothed_touch_look(1.0/60)

func run()->void:
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right","interact","attack","skill","guard","potion","ether","retreat","inventory","skills","build","party","cancel_build","dodge","map","save","rest","target_lock","field_ability_1","field_ability_2"]:
		if not InputMap.has_action(id):InputMap.add_action(id)
	ExpeditionSave.write_compact_mobile(true)
	ExpeditionSave.write_edge_sprint(true)
	ExpeditionSave.write_touch_sensitivity(1.0)
	check(not ExpeditionSave.write_touch_sensitivity(99.0) and ExpeditionSave.read_touch_sensitivity()==1.0,"invalid local sensitivity is rejected")
	var normalized_yaws:Array[float]=[]
	for profile in [Vector2i(2048,942),Vector2i(844,390),Vector2i(320,568)]:
		root.size=profile
		var hero:=ExpeditionState.new()
		hero.new_hero("Тест управления","human","ranger")
		hero.travel("wilds")
		var world:=Node3D.new()
		root.add_child(world)
		var player:=ExpeditionPlayer.new()
		world.add_child(player)
		player.build()
		player.mobile=true
		player.lock_controls(false)
		player.set_process(false)
		player.set_physics_process(false)
		var hud:=ExpeditionHUD.new()
		root.add_child(hud)
		hud.build(true)
		hud._resize_canvas()
		hud.touch_sensitivity_requested.connect(player.set_touch_sensitivity)
		hud.action_requested.connect(func(id:String):received.append(id))
		hud.show_game()
		hud.refresh(hero,{"id":"herbs","title":"Трава"})
		hud.update_field_bar(hero,{},null,null)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		await settle()
		var arena:=hud.mobile_arena
		var stick:=arena.stick
		var center:=stick.get_global_rect().get_center()
		var radius:=minf(stick.size.x,stick.size.y)*.38
		var attack_center:Vector2=arena.orbs.attack.get_global_rect().get_center()
		var extent:=root.get_visible_rect().size
		var world_point:=extent*Vector2(.57,.48)
		# An analog tilt halfway to the edge does not disappear in a second
		# InputMap dead zone. Exactly the same strength on diagonals.
		touch(center+Vector2(radius*.40,0),0,true)
		check(stick.finger==0 and stick.active and player.movement_input().x>.25 and player.movement_input().x<.36,str(profile)+" analog stick responds before half tilt")
		var axial_strength:=player.movement_input().length()
		var diagonal:=Vector2.ONE.normalized()*radius*.40
		drag(center+diagonal,0,diagonal-Vector2(radius*.4,0))
		check(absf(player.movement_input().length()-axial_strength)<.02,"radial dead zone preserves diagonal strength")
		emulated(center,true);emulated(center,false)
		check(stick.finger==0 and player.movement_input().length()>.25,"emulated mouse cannot interrupt owned joystick finger")
		# Three simultaneous fingers: movement, one camera swipe, and combat.
		touch(world_point,1,true)
		check(player.touch_index==1 and stick.finger==0,"world press claims camera while joystick remains owned")
		var delta:=extent*Vector2(.10,.05)
		drag(world_point+delta,1,delta)
		check(player.pending_touch_look.length()>.45 and is_zero_approx(player.rotation.y),"view delta queued for smoothing, no immediate snap")
		player.apply_smoothed_touch_look(1.0/60)
		check(absf(player.rotation.y)>.05 and player.pending_touch_look.length()>.05,"smoothed view starts moving but retains remaining delta")
		drain_camera(player)
		var expected_yaw:float=-.1*TAU*.9
		check(absf(player.rotation.y-expected_yaw)<.006 and absf(player.camera.rotation.x+.05*PI*.82)<.006,"normalized gesture has expected yaw and pitch")
		normalized_yaws.append(player.rotation.y)
		received.clear()
		touch(attack_center,2,true)
		check(received.count("attack")==1 and player.touch_index==1 and stick.finger==0,"third finger triggers attack without stealing camera or movement")
		touch(attack_center,2,false)
		var second_world:=extent*Vector2(.63,.39)
		touch(second_world,3,true)
		var pending:=player.pending_touch_look
		drag(second_world+Vector2(70,50),3,Vector2(70,50))
		check(player.touch_index==1 and player.pending_touch_look==pending,"second free-world finger cannot hijack camera")
		touch(second_world,3,false)
		# The swipe goes across a button, but its original camera ownership
		# continues until release even though GUI can now be under it.
		drag(attack_center,1,Vector2(30,12))
		check(player.pending_touch_look!=pending and received.count("attack")==1,"drag across combat orb rotates view, never fires it")
		touch(attack_center,1,false)
		check(player.touch_index==-1,"camera finger released over GUI")
		pending=player.pending_touch_look
		drag(world_point,1,Vector2(90,60))
		check(player.pending_touch_look==pending,"late drag after release ignored")
		# Retain a movement thumb which leaves its original Control rectangle.
		drag(attack_center,0,attack_center-center)
		check(stick.finger==0 and stick.sprint_active and player.movement_input().length()>.9 and received.count("attack")==1 and player.touch_index==-1,"off-pad drag remains walking/sprinting, no camera or combat")
		drag(center+Vector2(radius*1.03,0),0,Vector2.ZERO)
		check(stick.sprint_active,"edge sprint hysteresis avoids toggling at rim")
		drag(center+Vector2(radius*.82,0),0,Vector2.ZERO)
		check(not stick.sprint_active and player.movement_input().length()>.6,"pulling back inside rim cancels sprint without stopping movement")
		touch(attack_center,0,false,true)
		check(stick.finger==-1 and not stick.active and player.movement_input().length()<.01,"canceled movement pointer outside stick releases all directions")
		# Mouse is a fallback for desktop touch-control previews, but generated
		# touch-to-mouse duplicates are ignored by both camera and stick.
		player.reset_touch_look()
		mouse(world_point,true)
		mouse_drag(world_point+Vector2(50,20),Vector2(50,20))
		check(player.mobile_mouse_look and player.pending_touch_look.length()>.05,"forced mobile mouse preview supports grab-and-drag view")
		mouse(attack_center,false)
		check(not player.mobile_mouse_look,"mouse release over GUI clears camera grab")
		player.reset_touch_look()
		emulated(world_point,true);emulated(world_point,false)
		check(not player.mobile_mouse_look and player.touch_index==-1,"touch-generated mouse events cannot create camera ownership")
		# UI settings are local and immediately affect the active player.
		hud.open_group("system",hero,true,false)
		var chooser:=hud.dialog_body.find_child("TouchSensitivity",true,false) as OptionButton
		var edge:=hud.dialog_body.find_child("TouchEdgeSprint",true,false) as Button
		check(chooser!=null and edge!=null,"sensitivity and edge run settings are reachable")
		chooser.select(4);chooser.item_selected.emit(4)
		check(is_equal_approx(ExpeditionSave.read_touch_sensitivity(),1.55) and is_equal_approx(player.touch_sensitivity,1.55),"new sensitivity persisted and applied immediately")
		edge.pressed.emit()
		check(not ExpeditionSave.read_edge_sprint() and not stick.edge_sprint_enabled,"edge sprint can be disabled persistently")
		hud.close_service()
		player.rotation.y=0;player.camera.rotation.x=0;player.reset_touch_look()
		touch(world_point,1,true);drag(world_point+delta,1,delta);touch(world_point+delta,1,false)
		drain_camera(player)
		check(absf(player.rotation.y-expected_yaw*1.55)<.008,"selected sensitivity changes the true angular movement")
		touch(center,0,true);drag(center+Vector2(radius*1.6,0),0,Vector2(radius*1.6,0))
		check(not stick.sprint_active and player.movement_input().length()>.95,"disabled edge sprint leaves normal full movement")
		# Locking for a service/battle must clear view movement immediately and
		# hide/release the stick. Inputs after resume require a fresh press.
		touch(world_point,1,true);drag(world_point+delta,1,delta)
		player.lock_controls(true);hud.clear_service("Проверка")
		check(player.touch_index==-1 and player.pending_touch_look==Vector2.ZERO and player.movement_input().length()<.01,"modal lock clears movement and pending rotation")
		hud.close_service();player.lock_controls(false)
		# Old/classic interface remains functional and does not auto sprint.
		hud.toggle_compact_mobile()
		await settle()
		var classic:=hud.mobile_stick
		var classic_center:=classic.get_global_rect().get_center()
		var cr:=minf(classic.size.x,classic.size.y)*.38
		touch(classic_center,0,true);drag(classic_center+Vector2(-cr*1.6,0),0,Vector2(-cr*1.6,0))
		check(classic.visible and classic.finger==0 and not classic.sprint_active and player.movement_input().x<-.95,"classic joystick still works beyond pad, keeps manual run")
		# A classic pointer is invalidated on resize too, even though its ring
		# belongs to the old panel rather than the compact arena.
		hud._resize_canvas()
		check(classic.finger==-1 and player.movement_input().length()<.01,"classic resize releases movement pointer")
		touch(classic_center,0,false)
		hud.toggle_compact_mobile()
		# Rotation relocates touch targets and invalidates their ownership.
		await settle()
		touch(stick.get_global_rect().get_center(),0,true)
		touch(world_point,1,true)
		root.size=Vector2i(390,844) if profile.x>profile.y else Vector2i(844,390)
		hud._resize_canvas()
		await settle()
		check(stick.finger==-1 and player.touch_index==-1 and player.movement_input().length()<.01,"orientation change releases stale touch ownership")
		check(hero.inventory.has("shortbow") and not hero.save_data().has("touch_sensitivity"),"touch preferences never alter hero save schema")
		hud.queue_free();world.queue_free();await settle()
		ExpeditionSave.write_compact_mobile(true);ExpeditionSave.write_edge_sprint(true);ExpeditionSave.write_touch_sensitivity(1.0)
	check(normalized_yaws.size()==3 and absf(normalized_yaws[0]-normalized_yaws[1])<.001 and absf(normalized_yaws[0]-normalized_yaws[2])<.001,"same fractional swipe angle across 2048×942, 844×390 and 320×568")
	# Actual game controller and physical CharacterBody movement, not only
	# presentation and independent player input objects.
	root.size=Vector2i(844,390)
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.change_layout("mobile")
	game.new_game("Герой сенсорного управления","human","warrior")
	await settle()
	var actual:ExpeditionPlayer=game.player
	var actual_stick:ExpeditionMobileStick=game.hud.mobile_arena.stick
	actual.position=Vector3(8,.9,4)
	actual.rotation.y=-PI/2
	actual.velocity=Vector3.ZERO
	await physics_frame
	var actual_center:=actual_stick.get_global_rect().get_center()
	var actual_radius:=minf(actual_stick.size.x,actual_stick.size.y)*.38
	var start:=actual.position
	touch(actual_center,0,true)
	drag(actual_center-Vector2(0,actual_radius*.8),0,Vector2(0,-actual_radius*.8))
	for i in range(14):await physics_frame
	check(actual.position.x>start.x+.12 and not actual.running and not actual.stick_sprint,"real character walks forward at ordinary analog tilt")
	var stamina_before:=actual.stamina
	drag(actual_center-Vector2(0,actual_radius*1.35),0,Vector2(0,-actual_radius*.55))
	for i in range(16):await physics_frame
	check(actual.stick_sprint and actual.running and actual.stamina<stamina_before,"outer-ring gesture reaches actual sprint and uses real stamina")
	touch(actual_center-Vector2(0,actual_radius*1.35),0,false)
	for i in range(8):await physics_frame
	check(not actual.stick_sprint and not actual.running and actual.movement_input().length()<.01,"released stick stops actual sprint and movement input")
	game.action("menu:system")
	var actual_speed:=game.hud.dialog_body.find_child("TouchSensitivity",true,false) as OptionButton
	var actual_edge:=game.hud.dialog_body.find_child("TouchEdgeSprint",true,false) as Button
	actual_speed.select(3);actual_speed.item_selected.emit(3)
	actual_edge.pressed.emit()
	check(is_equal_approx(actual.touch_sensitivity,1.25) and not actual_stick.edge_sprint_enabled,"live controller applies settings without restarting hero")
	game.hud.close_service()
	game.hud.mobile_arena.orbs.run_toggle.activate()
	touch(actual_center,0,true)
	drag(actual_center-Vector2(0,actual_radius*.8),0,Vector2(0,-actual_radius*.8))
	for i in range(8):await physics_frame
	check(actual.mobile_run and actual.running and not actual.stick_sprint,"old manual run toggle still reaches physical sprint")
	touch(actual_center,0,false)
	game.queue_free();await settle()
	ExpeditionSave.write_edge_sprint(true);ExpeditionSave.write_touch_sensitivity(1.0)
	print("Mobile input checks: ",checks," failures: ",failures)
	quit(failures)
