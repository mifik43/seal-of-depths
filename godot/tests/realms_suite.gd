extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func hero(id:String)->ExpeditionState:
	var s:=ExpeditionState.new()
	s.new_hero("Мера","human","ranger")
	s.level=8
	s.restore()
	s.travel("wilds");s.travel("highlands")
	if id=="undersea":
		s.accept_highland()
		for place in ExpeditionState.HIGHLAND_LOCATIONS:s.visit_highland(place)
		s.field_kill("troll")
		s.claim_highland("ridge_mail")
		s.travel("moonwood")
	return s
func run()->void:
	var old:=hero("skyrealm")
	var legacy:=old.save_data();legacy.version=15;legacy.erase("realm_progress")
	check(ExpeditionState.load_data(legacy)!=null,"v15 migration")
	for id in ExpeditionRealms.REALMS:
		var s:=hero(id)
		var q:Dictionary=ExpeditionRealms.REALMS[id]
		check(s.region==q.origin,"correct origin "+id)
		check(not s.travel(id),"locked before quest "+id)
		check(ExpeditionRealms.accept(s,id) and not ExpeditionRealms.accept(s,id),"quest accepted once")
		check(not ExpeditionRealms.unlock(s,id),"no material no unlock")
		var original:Dictionary=s.inventory.duplicate()
		for item in q.need:s.give(item,q.need[item])
		check(ExpeditionRealms.ready(s,id) and ExpeditionRealms.unlock(s,id),"ritual unlock")
		check(not ExpeditionRealms.unlock(s,id) and s.quantity(q.item)==1,"one relic")
		for item in q.need:check(s.quantity(item)==int(original.get(item,0)),"materials consumed "+item)
		check(not s.take(q.item) and not s.sell(q.item),"no loss of quest key")
		check(not s.travel(id),"relic must be equipped")
		check(s.equip(q.item) and s.travel(id),"equipped realm entrance")
		check(s.is_field_region(),"real field combat")
		s.give("copper_band")
		check(not s.equip("copper_band"),"cannot remove breathing or flying gear in realm")
		check(ExpeditionState.load_data(s.save_data())!=null,"save inside realm")
		var bad:=s.save_data();bad.accessory=""
		check(ExpeditionState.load_data(bad)==null,"realm save requires relic equipped")
		bad=s.save_data();bad.realm_progress[id].stage=0
		check(ExpeditionState.load_data(bad)==null,"forged access rejected")
		check(not s.valid_field_kind("wolf"),"foreign enemy rejected")
		check(ExpeditionRealms.hunt_accept(s,id) and not ExpeditionRealms.hunt_accept(s,id),"realm quest once")
		check(not ExpeditionRealms.claim(s,id),"early claim rejected")
		for site in q.sites:
			check(ExpeditionRealms.visit(s,id,site) and not ExpeditionRealms.visit(s,id,site),"discovery once "+site)
		for _i in range(4):check(s.field_kill(q.normal),"normal hunt")
		check(s.realm_progress[id].kills==3,"kill count capped")
		check(s.field_kill(q.boss) and not s.field_kill(q.boss),"boss rewarded once")
		check(ExpeditionRealms.claim(s,id) and not ExpeditionRealms.claim(s,id),"claim exactly once")
		check(s.quantity(q.reward)==1 and ExpeditionState.load_data(s.save_data())!=null,"unique reward persists")
		check(s.travel(q.origin) and s.equip("copper_band"),"exit always available and normal equipment restored")
	var app:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(app);await process_frame
	app.save_enabled=false;app.sfx.enabled=false
	for id in ExpeditionRealms.REALMS:
		var s:=hero(id);var q:Dictionary=ExpeditionRealms.REALMS[id]
		app.start(s);await physics_frame
		var gate:Dictionary={}
		for entry in app.dungeon.interactables:
			if entry.id=="realm_gate:"+id:gate=entry
		check(not gate.is_empty(),"gate placed "+id)
		if gate.is_empty():continue
		check(not app.dungeon.grid.get_id_path(app.arrival_cell(),q.cell).is_empty(),"gate reachable")
		app.open_panel("realm_gate:"+id);app.handle_service("realm_accept:"+id)
		check(s.realm_progress[id].stage==0,"cannot access remotely")
		app.hud.close_service();app.player.lock_controls(false)
		app.player.position=gate.pos+Vector3(0,.9,-1.1)
		app.player.position.y=app.dungeon.ground_height(app.player.position)+.9
		await physics_frame
		app.update_target()
		app.open_panel("realm_gate:"+id);app.handle_service("realm_accept:"+id)
		check(s.realm_progress[id].stage==1,"physical ritual "+id+" · gate "+str(app.at_realm_object("realm_gate:"+id))+" · safe "+str(app.waystone_safe()))
		for item in q.need:s.give(item,q.need[item])
		app.handle_service("realm_unlock:"+id);app.handle_service("realm_equip:"+id)
		check(s.accessory==q.item,"actual UI equipment")
		if id=="skyrealm":check(is_instance_valid(app.player.realm_wings) and app.player.realm_wings.visible,"visible wings rig")
		app.handle_service("realm_enter:"+id)
		await physics_frame
		check(s.region==id and app.dungeon.field_mobs.size()>=4,"actual scene entered")
		check(ExpeditionDungeon.world_cell(app.player.position)==app.arrival_cell(),"safe arrival")
		var exit:Dictionary={}
		for entry in app.dungeon.interactables:
			if entry.id=="exit_"+id:exit=entry
		check(not exit.is_empty(),"escape gate exists")
		if not exit.is_empty():
			app.player.position=exit.pos+Vector3(0,.9,-1.1);await physics_frame
			app.open_panel("exit_"+id);app.handle_service("travel:"+str(q.origin));await physics_frame
			check(s.region==q.origin,"physical exit")
	app.queue_free();await process_frame
	print("REALMS TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
