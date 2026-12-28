extends SceneTree
var failures:=0
var checks:=0
func check(condition:bool,description:String)->void:
	checks+=1
	if not condition:
		failures+=1
		printerr("FAIL: "+description)
func _initialize()->void:
	call_deferred("run")
func settle()->void:
	for i in range(5):await process_frame
func fits(control:Control,rect:Rect2)->bool:
	return rect.grow(1).encloses(control.get_global_rect())
func run()->void:
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right"]:
		if not InputMap.has_action(id):InputMap.add_action(id)
	var hero:=ExpeditionState.new()
	hero.new_hero("Тестер","human","warrior")
	for profile in [[Vector2i(1280,720),false],[Vector2i(1024,600),false],[Vector2i(844,390),true],[Vector2i(390,844),true],[Vector2i(320,568),true]]:
		root.size=profile[0]
		var hud:=ExpeditionHUD.new()
		root.add_child(hud)
		hud.build(profile[1])
		hud._resize_canvas()
		hud.show_game()
		hero.active_enemy=""
		hud.refresh(hero,{})
		await settle()
		var rect:=Rect2(Vector2.ZERO,hud.root.size)
		print("layout ",profile," virtual ",rect.size," top ",hud.top_left.get_global_rect()," nav ",hud.menu_bar.get_global_rect()," bottom ",hud.bottom.get_global_rect())
		for control in [hud.top_left,hud.top_right,hud.menu_bar,hud.bottom]:
			check(fits(control,rect),str(profile)+" game layer fits "+str(control.get_global_rect()))
		check(not hud.menu_bar.get_global_rect().intersects(hud.top_left.get_global_rect()),"categories and stats don't overlap")
		check(not hud.bottom.get_global_rect().has_point(rect.get_center()),"center view remains clear")
		if profile[1]:
			check(fits(hud.touch_controls,rect),"movement controls fit")
			check(not hud.touch_controls.get_global_rect().intersects(hud.bottom.get_global_rect()),"separate movement and actions")
		check(not hud.buttons.retreat.visible and not hud.buttons.potion.visible,"context actions hidden when unnecessary")
		for group in ["hero","party","world","system"]:
			hud.open_group(group,hero,true,false)
			await settle()
			check(fits(hud.dialog,rect),group+" menu fits")
			check(hud.service_open and not hud.touch_controls.visible and not hud.bottom.visible,group+" pauses other HUD")
			check(hud.dialog_body.get_child_count()>0,group+" includes controls")
			hud.close_service()
		hud.clear_service("Рюкзак")
		hud.add_tabs([["Все","all"],["Оружие","weapon"],["Броня","armor"],["Украшения","accessory"],["Припасы","supply"],["Материалы","material"],["Инструменты","tool"]],"all")
		hud.add_inventory(hero,"all")
		await settle()
		check(fits(hud.dialog,rect),"inventory modal fits")
		check(hud.dialog_body.size.x<=hud.service_scroll.size.x+1,"inventory no horizontal overflow")
		check(hud.dialog_search.visible,"inventory search visible")
		hud._filter_cards("nothing can match this")
		check(hud.searchable_cards.all(func(card):return not card.visible),"search actually filters cards")
		hud._filter_cards("")
		check(hud.searchable_cards.all(func(card):return card.visible),"clear search shows items")
		hud.close_service()
		hero.active_enemy="rat" if ExpeditionState.ENEMIES.has("rat") else ExpeditionState.ENEMIES.keys()[0]
		hud.refresh(hero,{})
		await settle()
		check(fits(hud.bottom,rect),"combat palette fits")
		check(hud.buttons.retreat.visible and hud.buttons.skill.visible and hud.buttons.guard.visible,"combat palette complete")
		check(hud.category_buttons.hero.disabled,"menus cannot interrupt battle")
		hud.show_creation()
		await settle()
		check(fits(hud.creation,rect),"creation screen fits")
		hud.queue_free()
		await settle()
	print("Layout checks: ",checks," failures: ",failures)
	quit(failures)
