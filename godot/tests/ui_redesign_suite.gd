extends SceneTree
var checks:=0
var failures:=0
var emitted:PackedStringArray=[]
func _initialize()->void:call_deferred("run")
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: "+what)
func settle()->void:
	for i in range(8):await process_frame
func run()->void:
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right"]:
		if not InputMap.has_action(id):InputMap.add_action(id)
	var conf:=ConfigFile.new()
	conf.set_value("controls","compact_mobile",false)
	conf.save("user://seal_controls.cfg")
	check(ExpeditionSave.read_compact_mobile(),"legacy bulky preference migrates to new design once")
	ExpeditionSave.write_compact_mobile(false)
	check(not ExpeditionSave.read_compact_mobile(),"classic remains explicit preference")
	ExpeditionSave.write_compact_mobile(true)
	var hero:=ExpeditionState.new()
	hero.new_hero("Тестер","human","ranger","earth")
	hero.level=5;hero.points=3;hero.travel("frontier")
	hero.give("deep_edge")
	for profile in [Vector2i(1280,720),Vector2i(844,390),Vector2i(320,568)]:
		root.size=profile
		var hud:=ExpeditionHUD.new()
		root.add_child(hud)
		hud.build(profile.x<1000)
		hud.show_game();hud.refresh(hero,{})
		hud.action_requested.connect(func(id:String):emitted.append(id))
		await settle()
		var nav:Dictionary=hud.mobile_arena.menus if hud.mobile else hud.category_buttons
		for k in ["hero","inventory","map","party","world","system"]:
			check(nav.has(k) and is_instance_valid(nav[k].icon),str(profile)+" icon and shortcut: "+k)
		nav.inventory.pressed.emit();check(emitted[-1]=="inventory","direct bag action")
		nav.map.pressed.emit();check(emitted[-1]=="map","direct map action")
		var grid:=AStarGrid2D.new()
		grid.region=Rect2i(0,0,30,30);grid.update();grid.set_point_solid(Vector2i(10,9))
		hud.sync_minimap(grid,Vector2i(10,10),.3,"Гавань",false)
		await settle()
		check(hud.minimap.visible and hud.minimap.grid==grid and hud.minimap.cell==Vector2i(10,10),"map reflects real grid and location")
		check(not hud.minimap.get_global_rect().has_point(hud.root.size*.5),"mini map keeps aim clear")
		if hud.mobile:
			check(not hud.minimap.get_global_rect().intersects(hud.mobile_arena.target_rect),"minimap and target don't overlap")
			for orb in hud.mobile_arena.orbs.values():
				if orb.visible:check(not orb.get_global_rect().intersects(hud.minimap.get_global_rect()),"map cannot hide touch action "+orb.key)
		hud.sync_minimap(grid,Vector2i(11,10),1.2,"Гавань",true)
		check(not hud.minimap.visible and hud.minimap.cell==Vector2i(11,10),"combat hides local map, position still updates")
		hud.open_group("hero",hero,true,false)
		await settle()
		var cards:=hud.dialog_body.find_child("SectionCards",true,false)
		check(cards!=null and cards.get_child_count()==4,"hero dashboard offers four contextual cards")
		check(not hud.minimap.visible and hud.service_open,"menus fully hide mini map")
		hud.clear_service("Рюкзак")
		hud.add_inventory(hero,"all");await settle()
		var preview:=hud.dialog_body.find_child("HeroPreview",true,false)
		var items:=hud.dialog_body.find_child("InventoryItems",true,false) as GridContainer
		check(preview!=null and preview.get_meta("preview_class")=="ranger","distinct 3D class preview")
		check(items.columns==3,"colorful tile grid by default")
		var mode:=hud.dialog_body.find_child("InventoryViewMode",true,false) as Button
		mode.pressed.emit()
		check(items.columns==2,"list mode selectable without closing bag")
		mode.pressed.emit()
		check(items.columns==3,"tile view restored")
		var before:=hero.save_data()
		hud.clear_service("Развитие героя")
		hud.add_talent_tree(hero);await settle()
		var tree:=hud.dialog_body.find_child("TalentTree",true,false)
		check(tree!=null and tree.get_child_count()==4,"four skill branches")
		for id in ExpeditionState.TALENTS:
			var node:=tree.find_child("Talent_"+id,true,false) as Button
			check(node!=null and node.get_meta("requires")==ExpeditionState.TALENTS[id].requires,"real dependency "+id)
			check(node.get_meta("available")==hero.talent_available(id),"real availability "+id)
		var locked:=tree.find_child("Talent_bulwark",true,false) as Button
		locked.pressed.emit();await settle()
		var talent_detail:=hud.dialog_body.find_child("TalentDetail",true,false)
		var confirm:Button=null
		for n in talent_detail.get_child(0).get_children():
			if n is Button:confirm=n
		check(confirm!=null and confirm.disabled,"locked talent inspected but can't be bought")
		var active:=tree.find_child("Talent_vigor",true,false) as Button
		active.pressed.emit();await settle()
		for n in talent_detail.get_child(0).get_children():
			if n is Button:confirm=n
		check(confirm!=null and not confirm.disabled,"available talent has clear learn button")
		check(hero.points==before.points and hero.talents==before.talents and hero.training==before.training and hero.gold==before.gold and hero.inventory==before.inventory,"inspection never spends points or changes inventory")
		confirm.pressed.emit();check(emitted[-1]=="talent:vigor","confirmation emits canonical talent action")
		hud.close_service();hud.queue_free();await settle()
	print("UI REDESIGN: ",checks-failures,"/",checks," PASS")
	quit(failures)
