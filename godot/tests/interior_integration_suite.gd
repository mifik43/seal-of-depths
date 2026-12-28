extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func approach(game:Node3D,id:String)->bool:
	for entry in game.dungeon.interactables:
		if entry.id!=id:continue
		for off in [Vector3(0,0,-1.45),Vector3(-1.45,0,0),Vector3(0,0,1.45),Vector3(1.45,0,0)]:
			game.player.position=entry.pos+off
			game.player.position.y=game.dungeon.ground_height(game.player.position)+.9
			game.player.velocity=Vector3.ZERO
			await physics_frame
			if game.at_realm_object(id):
				game.open_panel(id);return true
	return false
func close(game:Node3D)->void:
	game.hud.close_service();game.panel_id="";game.player.lock_controls(false)
func run()->void:
	var s:=ExpeditionState.new();s.new_hero("Ли","human","ranger","earth")
	var legacy:=s.save_data();legacy.version=19;legacy.erase("interior_origin");legacy.erase("interior_kind")
	check(ExpeditionState.load_data(legacy)!=null,"v19 migration")
	check(not s.enter_interior("tavern"),"only city buildings")
	s.travel("frontier")
	check(s.enter_interior("tavern") and not s.enter_interior("shop"),"one actual indoor region")
	check(not s.can_travel("wilds") and s.can_travel("frontier"),"return only origin")
	check(not s.tavern_meal("forest_broth"),"full health no wasted meal")
	s.hp=5;s.mp=0;var gold:=s.gold;var hp:=s.hp
	check(s.tavern_meal("forest_broth") and s.hp>hp and s.gold==gold-12,"meal immediate heal and price")
	gold=s.gold;var qty:=s.quantity("trail_ration")
	check(s.tavern_meal("trail_ration",true) and s.gold==gold-8 and s.quantity("trail_ration")==qty+1,"takeaway food")
	check(ExpeditionState.load_data(s.save_data())!=null,"save inside")
	check(s.travel("frontier") and s.interior_origin=="" and s.interior_kind=="","return clears room")
	check(s.enter_interior("inn"),"inn entry")
	s.gold=20;s.hp=3;s.mp=0;var clock:=s.world_minutes
	check(s.inn_rest() and s.hp==s.stats().hp and s.mp==s.stats().mp and s.gold==8 and s.world_minutes==clock+480,"paid lodging restores")
	check(not s.inn_rest(),"not enough gold")
	check(s.travel("frontier") and s.enter_interior("shop"),"shop entry")
	s.gold=50;check(s.buy("potion"),"merchant inventory")
	var bad:=s.save_data();bad.interior_origin="undersea"
	check(ExpeditionState.load_data(bad)==null,"unknown parent rejected")
	var game:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.winter_mode="off"
	var live:=ExpeditionState.new();live.new_hero("Путник","human","warrior","earth")
	live.gold=80;live.travel("frontier");game.start(live);await physics_frame
	game.open_panel("interior_door:inn");game.handle_service("interior_enter:inn")
	check(live.region=="frontier","no remote door access")
	for kind in ExpeditionInteriorRoutes.KINDS:
		close(game)
		check(await approach(game,"interior_door:"+kind),"actual city door "+kind)
		game.handle_service("interior_enter:"+kind);await physics_frame
		check(live.region=="interior" and live.interior_kind==kind and game.dungeon is ExpeditionInterior,"actual room "+kind)
		check(game.enemies.is_empty() and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionInterior.ARRIVAL_INTERIOR,"safe common arrival")
		if kind=="tavern":
			close(game);check(await approach(game,"tavern_food"),"food table reachable")
			live.hp=5;game.handle_service("meal_eat:forest_broth");check(live.hp>5,"meal purchased via UI")
		elif kind=="inn":
			close(game);check(await approach(game,"inn_rest"),"real guest bed")
			live.hp=5;game.handle_service("inn_pay");check(live.hp==live.stats().hp,"room paid via UI")
		else:
			close(game);check(await approach(game,"merchant"),"real shopkeeper")
			var before:=live.quantity("potion")
			game.handle_service("buy:potion");check(live.quantity("potion")==before+1,"shop purchase")
		close(game);check(await approach(game,"exit_interior"),"exit reachable")
		game.handle_service("travel:frontier");await physics_frame
		check(live.region=="frontier" and ExpeditionDungeon.world_cell(game.player.position)==ExpeditionInteriorRoutes.return_cell("frontier",kind),"returns outside same building")
	# Moonwood door locations on actual houses.
	live.award(2000);live.travel("wilds");live.travel("highlands");live.accept_highland()
	for site in ExpeditionState.HIGHLAND_LOCATIONS:live.visit_highland(site)
	live.field_kill("troll");live.claim_highland("ridge_mail");live.travel("moonwood")
	game.start(live);await physics_frame
	for kind in ExpeditionInteriorRoutes.KINDS:
		close(game);check(await approach(game,"interior_door:"+kind),"Moonwood physical door "+kind)
		game.handle_service("interior_enter:"+kind);await physics_frame
		check(live.region=="interior" and live.interior_origin=="moonwood" and ExpeditionState.load_data(live.save_data())!=null,"Moonwood interior saves")
		close(game);check(await approach(game,"exit_interior"),"Moonwood interior return")
		game.handle_service("travel:moonwood");await physics_frame;check(live.region=="moonwood","same city return")
	# Winter mode is purely visual and toggled without replacing hero state.
	game.winter_mode="on";game.apply_winter()
	check(is_instance_valid(game.winter_node),"winter on")
	var old_inventory:=live.inventory.duplicate()
	game.winter_mode="off";game.apply_winter()
	check(not is_instance_valid(game.winter_node) and live.inventory==old_inventory,"winter off without gameplay change")
	game.queue_free();await process_frame
	print("INTERIOR INTEGRATION: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
