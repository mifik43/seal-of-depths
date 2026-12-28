extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func offer(s:ExpeditionState,category:String)->Dictionary:
	for row in s.adventures.offers(ExpeditionAdventureJournal.tier_for_level(s.level)):
		if row.category==category:return row
	return {}
func run()->void:
	var s:=ExpeditionState.new();s.new_hero("Ли","human","ranger","sky")
	var legacy:=s.save_data();legacy.version=17;legacy.erase("adventures")
	check(ExpeditionState.load_data(legacy)!=null,"v17 migrates")
	var explore:=offer(s,"explore");var combat:=offer(s,"combat")
	check(s.adventures.accept(explore.id,1) and s.adventures.accept(combat.id,1),"two chosen contracts")
	check(not s.adventures.accept(offer(s,"gather").id,1),"third denied")
	check(not s.adventures.claimable(explore.id),"no passive reward")
	s.travel("wilds")
	check(s.field_kill("wolf"),"actual victory")
	var before:Dictionary=s.adventures.save_data()
	check(not s.field_kill("reef_guard") and s.adventures.save_data()==before,"wrong-region fake victory never advances")
	s.field_kill("bog");s.field_kill("bandit")
	check(s.adventures.claimable(combat.id),"real victories complete")
	var gold:=s.gold;var prize:=s.claim_adventure(combat.id)
	check(not prize.is_empty() and s.gold==gold+int(prize.gold) and s.claim_adventure(combat.id).is_empty(),"one atomic reward")
	s.travel("frontier")
	check(s.adventures.claimable(explore.id),"travel actual progress")
	check(not s.claim_adventure(explore.id).is_empty() and s.adventures.can_refresh(),"completed cycle can refresh")
	check(s.adventures.completion_history().size()==2,"history")
	check(s.adventures.refresh(),"voluntary cycle refresh")
	var gather:=offer(s,"gather")
	check(s.adventures.accept(gather.id,1),"gather accepted")
	s.buy("herbal_knife");s.travel("wilds")
	check(s.gather_resource("wild_flowers_a"),"real gather")
	var snapshot:=s.adventures.save_data()
	check(not s.gather_resource("wild_flowers_a") and s.adventures.save_data()==snapshot,"cooldown cannot farm progress")
	var loaded:=ExpeditionState.load_data(s.save_data())
	check(loaded!=null and loaded.adventures.save_data()==s.adventures.save_data(),"real pending progress persisted")
	var bad:=s.save_data();bad.adventures={"version":1,"cycle":999999999}
	check(ExpeditionState.load_data(bad)==null,"tampered journal rejected")
	var app:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(app);await process_frame
	app.save_enabled=false;app.sfx.enabled=false;app.start(s);await physics_frame
	app.open_panel("adventures")
	check(app.hud.service_open and app.panel_id=="adventures","actual menu")
	app.handle_service("adventure_abandon:"+gather.id)
	check(s.adventures.active_contracts().is_empty(),"actual UI abandon")
	app.handle_service("adventure_refresh")
	check(s.adventures.completion_history().size()==2,"refresh lifetime history preserved")
	app.queue_free();await process_frame
	print("ADVENTURE INTEGRATION: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
