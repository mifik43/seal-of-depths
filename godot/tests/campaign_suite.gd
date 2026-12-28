extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func ready_for_underworld()->ExpeditionState:
	var s:=ExpeditionState.new()
	s.new_hero("Мера","human","warrior","underworld")
	s.award(2500)
	s.open_chest();s.enemy_hp.warden=0
	# Progress through real prerequisite methods; combat victory is represented
	# by the existing zero-health flags, as in the other integration suites.
	s.finish();s.travel("frontier")
	s.profession("smith_accept");s.give("gray_ore",3);s.frontier_ore=true;s.profession("smith_craft")
	s.enemy_hp.golem=0
	s.claim_city();s.travel("crypt")
	s.accept_deep_quest()
	for rune in ExpeditionState.RUNE_ORDER:s.read_clue(rune)
	for rune in ExpeditionState.RUNE_ORDER:s.place_rune(rune)
	s.enemy_hp.shade=0;s.enemy_hp.reaver=0;s.enemy_hp.lich=0
	s.claim_deep("deep_mail")
	return s
func run()->void:
	for kingdom in ExpeditionKingdoms.FACTIONS:
		var s:=ExpeditionState.new()
		check(s.new_hero("Мера","human","ranger",kingdom),"create allegiance")
		check(s.kingdom_id==kingdom and ExpeditionKingdoms.total_bonus(s.attributes())==48,"faction and class points")
		check(not s.choose_kingdom("earth"),"no switch after oath")
		var neutral:=ExpeditionState.new();neutral.new_hero("Мера","human","ranger")
		check(s.stats().atk>=neutral.stats().atk and s.stats().mp>=neutral.stats().mp and s.stamina_limit()>=neutral.stamina_limit(),"real bonuses")
		check(not s.kingdom_order_ready(),"not a free reward")
		match kingdom:
			"earth":
				s.travel("wilds")
				for i in range(3):s.field_kill("wolf")
			"sky":
				s.travel("wilds");s.discover_field("grove");s.discover_field("marsh")
			"water":s.give("herb",1)
			"underworld":s.give("ore",2)
		check(s.kingdom_order_ready(),"actual unique duty "+kingdom)
		check(s.claim_kingdom_order() and not s.claim_kingdom_order(),"reward once")
		check(s.points>=1 and s.train_attribute("dexterity"),"allocate a point")
		check(int(s.attribute_training.dexterity)==1 and ExpeditionKingdoms.total_bonus(s.attributes())==49,"derived training")
		check(ExpeditionState.load_data(s.save_data())!=null,"save faction "+kingdom)
		var bad:=s.save_data();bad.attribute_training.strength=19
		check(ExpeditionState.load_data(bad)==null,"impossible spent levels rejected")
		bad=s.save_data();bad.kingdom_id="bad"
		check(ExpeditionState.load_data(bad)==null,"unknown faction rejected")
	var old:=ExpeditionState.new();old.new_hero("Старый","human","warrior")
	var saved:=old.save_data();saved.version=16;saved.realm_progress.erase("underworld")
	for k in ["kingdom_id","kingdom_order","attribute_training"]:saved.erase(k)
	var migrated:=ExpeditionState.load_data(saved)
	check(migrated!=null and migrated.kingdom_id=="unbound" and migrated.realm_progress.has("underworld"),"v16 migration")
	check(migrated.choose_kingdom("sky") and not migrated.choose_kingdom("water"),"old hero chooses once")
	check(migrated.profession_attributes().is_empty(),"locked professions no contribution")
	migrated.smith_stage=2
	check(migrated.profession_attributes().smith==1 and migrated.attributes().strength==14,"unlocked smith real +1")
	var s:=ready_for_underworld()
	check(s.region=="crypt" and not s.deep_reward.is_empty() and s.level>=6,"story requirement complete")
	check(ExpeditionState.load_data(s.save_data())!=null,"valid deep save")
	var q:Dictionary=ExpeditionRealms.REALMS.underworld
	check(not s.travel("underworld"),"realm gated")
	check(ExpeditionRealms.accept(s,"underworld"),"accept cinder rite")
	for item in q.need:s.give(item,q.need[item])
	check(ExpeditionRealms.unlock(s,"underworld") and not s.travel("underworld"),"seal must be worn")
	check(s.equip("cinder_seal") and s.travel("underworld"),"cardinal kingdom entered")
	check(ExpeditionState.load_data(s.save_data())!=null,"underworld saved")
	check(ExpeditionRealms.hunt_accept(s,"underworld"),"king quest")
	for site in q.sites:check(ExpeditionRealms.visit(s,"underworld",site),"site")
	for i in range(3):check(s.field_kill("nether_guard"),"guard")
	check(s.field_kill("magma_colossus") and not s.field_kill("magma_colossus"),"boss only once")
	check(ExpeditionRealms.claim(s,"underworld") and s.quantity("cinder_maul")==1,"king reward")
	check(s.travel("crypt"),"safe departure")
	var app:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(app);await process_frame
	app.save_enabled=false;app.sfx.enabled=false
	check(app.hud.kingdom_select.item_count==4,"actual creation four kingdoms")
	app.hud.kingdom_select.select(2);app.hud.update_creation_preview()
	check(app.hud.kingdom_detail.text.contains("Ардрах"),"selected kingdom lore")
	app.new_game("Путник","elf","warrior")
	app.open_panel("kingdoms");app.handle_service("kingdom_choose:sky")
	check(app.state.kingdom_id=="unbound","confirm required")
	app.handle_service("kingdom_preview:sky");app.handle_service("kingdom_choose:sky")
	check(app.state.kingdom_id=="sky" and app.player.max_stamina==app.state.stamina_limit(),"UI oath applied")
	app.start(s);await physics_frame
	var gate:Dictionary={}
	for entry in app.dungeon.interactables:
		if entry.id=="realm_gate:underworld":gate=entry
	check(not gate.is_empty(),"physical crypt portal")
	if not gate.is_empty():
		app.player.position=gate.pos+Vector3(0,.9,-1.1);await physics_frame
		app.open_panel("realm_gate:underworld");app.handle_service("realm_enter:underworld");await physics_frame
		check(s.region=="underworld" and app.dungeon is ExpeditionUnderworld and app.dungeon.field_mobs.size()==4,"real kingdom scene, defeated boss absent")
		for entry in app.dungeon.interactables:
			if entry.id=="exit_underworld":
				app.player.position=entry.pos+Vector3(0,.9,-1.1);await physics_frame
				app.open_panel("exit_underworld");app.handle_service("travel:crypt");await physics_frame
				check(s.region=="crypt","physical return")
				break
	app.queue_free();await process_frame
	print("CAMPAIGN TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
