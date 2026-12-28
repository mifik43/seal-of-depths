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
func touch(position:Vector2,index:int,pressed:bool)->void:
	var event:=InputEventScreenTouch.new()
	event.position=position;event.index=index;event.pressed=pressed
	root.push_input(event,true)
func mouse_emulated(position:Vector2,pressed:bool)->void:
	var event:=InputEventMouseButton.new()
	event.position=position;event.device=InputEvent.DEVICE_ID_EMULATION;event.button_index=MOUSE_BUTTON_LEFT;event.pressed=pressed
	root.push_input(event,true)

func check_geometry(hud:ExpeditionHUD,profile:Vector2i,label:String)->void:
	var arena:=hud.mobile_arena
	var view:=Rect2(Vector2.ZERO,hud.root.size)
	var center:=Rect2(view.get_center()-Vector2(70,65),Vector2(140,130))
	check(arena.visible and not hud.bottom.visible and not hud.top_left.visible and not hud.menu_bar.visible and not hud.touch_controls.visible,str(profile)+" compact hides all bulky panels "+label)
	var live:Array[Control]=[]
	for orb in arena.orbs.values():
		if orb.visible:live.append(orb)
	if arena.stick.visible:live.append(arena.stick)
	for menu in arena.menus.values():
		if menu.visible:live.append(menu)
	for stance in arena.stances.values():
		if stance.visible:live.append(stance)
	var occupied:=arena.stat_rect.get_area()+arena.target_rect.get_area()
	for control in live:
		var r:=control.get_global_rect()
		check(view.grow(1).encloses(r),str(profile)+" "+str(control.name)+" within viewport "+label)
		check(not r.intersects(center),str(profile)+" "+str(control.name)+" leaves aim center clear "+label)
		check(not r.intersects(arena.stat_rect) and not r.intersects(arena.target_rect),str(profile)+" "+str(control.name)+" does not overlap status or target "+label)
		if control is Button:
			var font:=control.get_theme_font("font")
			var width:=font.get_string_size(control.text,HORIZONTAL_ALIGNMENT_LEFT,-1,control.get_theme_font_size("font_size")).x
			check(width+8<=r.size.x,str(profile)+" "+control.text+" text fits without clipping")
		else:
			check(r.size.x>=64 and r.size.y>=64,str(profile)+" actionable touch target size")
			if control.has_method("_has_point") and str(control.name).begins_with("Touch_"):
				check(control._has_point(control.size*.5) and not control._has_point(Vector2.ZERO),"circular hit area "+str(control.name))
		occupied+=r.get_area()
	for i in range(live.size()):
		for j in range(i+1,live.size()):
			check(not live[i].get_global_rect().intersects(live[j].get_global_rect()),str(profile)+" no hit-area overlap: "+str(live[i].name)+" / "+str(live[j].name))
	check(occupied/view.get_area()<.24,str(profile)+" less than a quarter of screen reserved, even counting square button bounds "+str(occupied/view.get_area()))
	print("compact ",profile," ",label," virtual=",view.size," reserved=",snappedf(100*occupied/view.get_area(),.1),"%")

func run()->void:
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right"]:
		if not InputMap.has_action(id):InputMap.add_action(id)
	ExpeditionSave.write_compact_mobile(true)
	for profile in [Vector2i(2048,942),Vector2i(844,390),Vector2i(320,568)]:
		root.size=profile
		var hero:=ExpeditionState.new()
		hero.new_hero("Тест компактного экрана","human","ranger")
		hero.travel("wilds")
		hero.hp-=8;hero.mp-=4
		var hud:=ExpeditionHUD.new()
		root.add_child(hud)
		hud.build(true)
		hud._resize_canvas()
		hud.action_requested.connect(func(id:String):received.append(id))
		hud.show_game()
		hud.refresh(hero,{"id":"herbs","title":"Лунная трава · сбор ресурсов доступен"})
		hud.update_stamina(85,100,false)
		hud.update_field_bar(hero,{},null,null)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		await settle()
		var arena:=hud.mobile_arena
		check_geometry(hud,profile,"field")
		check(arena.orbs.attack.caption=="Выстрел" and arena.orbs.field_ability_1.caption=="Стрела","archer controls use short readable labels")
		# Actual GUI events in logical viewport space, two simultaneous touch
		# fingers. The explicit emulated mouse is ignored to prevent double shot.
		received.clear()
		var stick_point:Vector2=arena.stick.global_position+Vector2(25,arena.stick.size.y*.5)
		var attack_point:Vector2=arena.orbs.attack.get_global_rect().get_center()
		touch(stick_point,0,true)
		await settle()
		check(Input.get_action_strength("move_left")>.15, str(profile)+" real touch joystick movement")
		touch(attack_point,1,true)
		mouse_emulated(attack_point,true)
		mouse_emulated(attack_point,false)
		await settle()
		check(received.count("attack")==1 and Input.get_action_strength("move_left")>.15,str(profile)+" independent joystick and attack touch, no duplicate emulation")
		touch(attack_point,1,false)
		touch(stick_point,0,false)
		await settle()
		check(Input.get_action_strength("move_left")<.01,"touch releases movement cleanly")
		var required:=["interact","skill","guard","field_ability_1","field_ability_2","target_lock","potion","ether","dodge","run_toggle"]
		for id in required:
			check(arena.orbs[id].visible and arena.orbs[id].enabled,"field action reachable: "+id)
			var pos:Vector2=arena.orbs[id].get_global_rect().get_center()
			touch(pos,2,true);touch(pos,2,false)
			await process_frame
			check(received[-1]==id,"actual touch dispatch: "+id)
		# Cooldown and insufficient mana/stamina cannot dispatch unavailable actions.
		hud.update_field_bar(hero,{"arrow":3.7},null,null)
		hud.update_mobile_timing(hero,{"arrow":3.7},.7,.74,0,1.2,true,false)
		check(not arena.orbs.attack.enabled and arena.orbs.attack.cooldown>.5 and not arena.orbs.field_ability_1.enabled and arena.orbs.field_ability_1.cooldown>3.5,"actual cooldowns mirrored")
		check(arena.orbs.guard.selected and arena.orbs.run_toggle.selected,"active stance and run are indicated")
		var size_before:=received.size()
		touch(attack_point,2,true);touch(attack_point,2,false)
		check(received.size()==size_before,"disabled cooldown cannot dispatch")
		hud.update_mobile_timing(hero,{},0,.3,0,0,false,false)
		check(arena.orbs.attack.duration>=.7,"ring denominator stays stable during recovery")
		hud.update_field_bar(hero,{},null,null)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		check(arena.orbs.attack.enabled and arena.orbs.field_ability_1.enabled,"cooldown completes and actions re-enable")
		hud.update_stamina(10,100,false)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		check(not arena.orbs.dodge.enabled,"dodge correctly disabled below stamina cost")
		# Menus pause both the classic/compact HUD and release every finger.
		touch(stick_point,0,true)
		hud.open_group("system",hero,true,false)
		await settle()
		check(not arena.visible and Input.get_action_strength("move_left")<.01,"opening menu releases touch and hides arena")
		var mode_button:Button=null
		for child in hud.dialog_body.get_children():
			if child is Button and child.text.begins_with("Боевой экран:"):mode_button=child;break
		check(mode_button!=null,"classic/compact switch is in settings")
		mode_button.pressed.emit()
		check(not hud.compact_mobile and not ExpeditionSave.read_compact_mobile(),"classic preference persisted")
		hud.close_service()
		check(hud.bottom.visible and hud.touch_controls.visible and not arena.visible,"old HUD restored immediately without restarting")
		hud.open_group("system",hero,true,false)
		for child in hud.dialog_body.get_children():
			if child is Button and child.text.begins_with("Боевой экран:"):child.pressed.emit();break
		hud.close_service()
		check(hud.compact_mobile and arena.visible and ExpeditionSave.read_compact_mobile(),"compact restored and preference remembered")
		# D20 mode keeps all real actions and four stances without showing a
		# joystick or field-only actions, and never opens world menus mid-turn.
		hero.travel("dungeon")
		hero.begin_fight("warden")
		hero.set_combat_space(5.5,true)
		hud.refresh(hero,{})
		hud.update_field_bar(hero,{},null,null)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		await settle()
		check_geometry(hud,profile,"D20")
		check(not arena.stick.visible and not arena.orbs.dodge.visible and not arena.orbs.interact.visible and not arena.orbs.field_ability_1.visible and not arena.menus.hero.visible,"only relevant turn controls shown")
		for id in ["attack","skill","guard","potion","ether","retreat"]:
			var control:Control=arena.orbs[id]
			check(control.visible and control.enabled,"turn action visible: "+id)
			var pos:=control.get_global_rect().get_center()
			touch(pos,2,true);touch(pos,2,false)
			await process_frame
			check(received[-1]==id,"turn touch emits original action: "+id)
		arena.stances.precision.pressed.emit()
		check(received[-1]=="stance:precision","four existing stances available")
		hero.set_combat_space(9.0,true)
		hud.refresh(hero,{})
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		check(not arena.orbs.attack.enabled and arena.orbs.skill.enabled,"bow range HUD follows real attack vs skill reach")
		hero.set_combat_space(6.0,false)
		hud.refresh(hero,{})
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		check(not arena.orbs.attack.enabled and not arena.orbs.skill.enabled and arena.target_detail.contains("закрыто"),"blocked line of sight clearly indicated")
		# A school-trained hero can cast two learned spells in the same D20
		# palette without leaving the battle page or overlapping controls.
		hero.turn("retreat",1,1)
		hero.level=2
		hero.magic_studies={"ember":true,"ward":true}
		hero.equip_field_spell(0,"ember_bolt")
		hero.equip_field_spell(1,"runic_aegis")
		hero.restore()
		hero.begin_fight("warden")
		hero.set_combat_space(5.5,true)
		hud.refresh(hero,{})
		hud.update_field_bar(hero,{},null,null)
		hud.update_mobile_timing(hero,{},0,0,0,0,false,false)
		await settle()
		check_geometry(hud,profile,"D20 schools")
		for id in ["field_ability_1","field_ability_2"]:
			check(arena.orbs[id].visible and arena.orbs[id].enabled,"learned battle magic touch: "+id)
			var pos:Vector2=arena.orbs[id].get_global_rect().get_center()
			touch(pos,2,true);touch(pos,2,false)
			await process_frame
			check(received[-1]==id,"actual D20 magic dispatch: "+id)
		hud.queue_free()
		await settle()
	# Actual game scene and controller, rather than only testing presentation.
	root.size=Vector2i(844,390)
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.change_layout("mobile")
	game.new_game("Мобильный бой","human","warrior")
	await settle()
	check(game.hud.mobile_arena.visible and game.player.mobile,"true game entry point selects compact touch HUD")
	game.player.stamina=100
	game.hud.mobile_arena.orbs.dodge.activate()
	check(game.player.stamina<100 and game.player.is_evading(),"compact dodge reaches real player movement rule")
	game.hud.mobile_arena.orbs.run_toggle.activate()
	check(game.player.mobile_run,"run control uses real action")
	game.begin_fight("slime")
	game.fight_delay=0
	game.hud.refresh(game.state,{})
	game.hud.update_mobile_timing(game.state,{},0,0,0,0,false,false)
	var old_round:int=game.state.round_number
	game.hud.mobile_arena.orbs.guard.activate()
	check(game.state.round_number==old_round+1,"compact guard reaches real deterministic turn state")
	game.queue_free()
	await settle()
	print("Mobile combat checks: ",checks," failures: ",failures)
	quit(failures)
