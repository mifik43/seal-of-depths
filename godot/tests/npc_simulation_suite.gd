extends SceneTree
var checks:=0
var failures:=0
const STAMP:=1700000000

func check(ok:bool,label:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",label)

func _initialize()->void:
	call_deferred("run")

func run()->void:
	var sim:=ExpeditionNpcSimulation.new()
	check(sim.available("smith").is_empty() and sim.available("herbalist").is_empty(),"no advanced products ready on day zero")
	sim.advance(119)
	check(sim.turn==0 and sim.minutes==119,"partial active cycle retained")
	sim.advance(1)
	check(sim.turn==1 and sim.artisans.smith.progress.river_sabre>0 and sim.artisans.herbalist.progress.mint_draught>0,"two artisans study independently without a player command")
	sim.advance(120*5)
	check(sim.available("smith").has("river_sabre") and sim.available("herbalist").has("mint_draught"),"experiments unlock different techniques")
	check(sim.stock_count("smith","river_sabre")>0 and sim.stock_count("herbalist","mint_draught")>0,"unlocked techniques produce stock")
	check(sim.stock_count("herbalist","river_sabre")==0 and sim.stock_count("unknown","river_sabre")==0,"role boundaries")
	check(sim.status_lines("smith").size()>=3 and sim.status_lines("unknown").is_empty(),"workshop information")
	var exact:=ExpeditionNpcSimulation.from_data(sim.save_data(STAMP),STAMP)
	check(exact!=null and exact.save_data(STAMP)==sim.save_data(STAMP),"round-trip preserves research and stock")
	var latest:=ExpeditionNpcSimulation.from_data(sim.save_data(STAMP),STAMP+1200)
	check(latest!=null and latest.turn==sim.turn+1,"offline worker advances one shift per 20 minutes")
	var two_parts:=ExpeditionNpcSimulation.from_data(sim.save_data(STAMP),STAMP+700)
	two_parts=ExpeditionNpcSimulation.from_data(two_parts.save_data(STAMP+700),STAMP+1200)
	check(two_parts!=null and two_parts.save_data(STAMP+1200)==latest.save_data(STAMP+1200),"offline partial intervals accumulate deterministically")
	var far:=ExpeditionNpcSimulation.from_data(sim.save_data(STAMP),STAMP+999999)
	check(far!=null and far.turn==sim.turn+24,"offline catch-up capped at eight hours")
	var back:=ExpeditionNpcSimulation.from_data(sim.save_data(STAMP),STAMP-1000)
	check(back!=null and back.turn==sim.turn and back.offline_seconds==sim.offline_seconds,"clock rollback doesn't create progress")
	var bulk:=ExpeditionNpcSimulation.new()
	bulk.advance(1440)
	var serial:=ExpeditionNpcSimulation.new()
	for i in range(12):serial.advance(120)
	check(serial.save_data(STAMP)==bulk.save_data(STAMP),"batched and incremental experimentation agree")
	for i in range(10):bulk.advance(1440)
	check(bulk.available("smith").size()==5 and bulk.available("herbalist").size()==4,"all authored techniques reachable without manual learning")
	for role in ExpeditionNpcSimulation.ROLES:
		for id in ExpeditionNpcSimulation.ROLE_ITEMS[role]:
			check(bulk.stock_count(role,id)==int(ExpeditionNpcSimulation.RULES[id].capacity),"bounded stock filled: "+id)
	var bad:=sim.save_data(STAMP)
	bad.artisans.smith.stock["unknown"]=1
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"unknown product rejected")
	bad=sim.save_data(STAMP)
	bad.artisans.smith.stock.river_sabre=100
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"oversized stock rejected")
	bad=sim.save_data(STAMP)
	bad.artisans.smith.progress.river_sabre=101
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"invalid research rejected")
	bad=sim.save_data(STAMP)
	bad.artisans.herbalist.rank=-1
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"invalid rank rejected")
	bad=sim.save_data(STAMP)
	bad.artisans.smith.stock.river_plate=1
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"unlearned stock rejected")
	bad=sim.save_data(STAMP)
	bad.artisans.smith.activity="crafted"
	bad.artisans.smith.last_item=""
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"invalid recent event rejected safely")
	bad=sim.save_data(STAMP)
	bad.saved_at=-10
	check(ExpeditionNpcSimulation.from_data(bad,STAMP)==null,"invalid wall clock rejected")
	# Real campaign API; the hero does not need to be on the frontier for
	# workshop shifts, but purchases require the local artisan panel.
	var hero:=ExpeditionState.new()
	hero.new_hero("Мастер","human","warrior")
	hero.gold=1000
	hero.advance_world(720)
	check(hero.npc_sim.available("smith").has("river_sabre"),"actual state clock advances unseen artisans in dungeon")
	check(not hero.npc_sim.purchase("smith","river_sabre",hero),"remote procurement rejected")
	hero.region="frontier"
	var before:=hero.npc_sim.stock_count("smith","river_sabre")
	var cost:int=ExpeditionNpcSimulation.ITEMS.river_sabre.price
	check(hero.npc_sim.purchase("smith","river_sabre",hero) and hero.gold==1000-cost and hero.quantity("river_sabre")==1 and hero.npc_sim.stock_count("smith","river_sabre")==before-1,"actual inventory and gold transaction")
	check(hero.equip("river_sabre") and hero.weapon=="river_sabre","new weapon can be equipped")
	check(not hero.npc_sim.purchase("herbalist","river_sabre",hero),"wrong workshop denied")
	hero.gold=0
	check(not hero.npc_sim.purchase("smith","river_sabre",hero),"no insufficient-balance purchase")
	hero.gold=1000
	hero.inventory.river_sabre=99
	check(not hero.npc_sim.purchase("smith","river_sabre",hero),"full hero stack no debit or stock mutation")
	hero.inventory.river_sabre=1
	var old_gold:=hero.gold
	var old_stock:=hero.npc_sim.stock_count("herbalist","mint_draught")
	check(hero.npc_sim.purchase("herbalist","mint_draught",hero) and hero.gold<old_gold and hero.npc_sim.stock_count("herbalist","mint_draught")==old_stock-1,"alchemy shop shares actual inventory")
	hero.hp=1
	check(ExpeditionNpcSimulation.apply_tonic("mint_draught",hero) and hero.hp==37 and hero.quantity("mint_draught")==0,"balm consumption applies HP correctly")
	check(not ExpeditionNpcSimulation.apply_tonic("mint_draught",hero),"no duplicate tonic")
	hero.region="dungeon"
	var restored:=ExpeditionState.load_data(hero.save_data())
	check(restored!=null and restored.npc_sim.turn==hero.npc_sim.turn and restored.quantity("river_sabre")==1,"actual campaign v9 data persists simulation and items")
	var older:=hero.save_data()
	older.version=8
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:older.enemy_hp.erase(legacy_id)
	older.erase("npc_sim")
	older.inventory.erase("river_sabre")
	older.weapon="mace"
	check(ExpeditionState.load_data(older)!=null,"v8 legacy save migrates")
	var scene:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	scene.save_enabled=false
	scene.sfx.enabled=false
	scene.new_game("Торговец","human","warrior")
	scene.state.region="frontier"
	scene.state.gold=1000
	scene.state.advance_world(720)
	scene.start(scene.state)
	await physics_frame
	scene.open_panel("smith")
	var coins:int=scene.state.gold
	scene.handle_service("artisan_buy:river_sabre")
	check(scene.state.quantity("river_sabre")==1 and scene.state.gold<coins,"actual Borin panel purchase path")
	scene.open_panel("herbalist")
	scene.handle_service("artisan_buy:mint_draught")
	check(scene.state.quantity("mint_draught")==1,"actual Elina panel purchase path")
	scene.state.hp=1
	check(scene.outside_use("mint_draught") and scene.state.hp==37,"actual player supply entry point")
	scene.queue_free()
	await process_frame
	print("NPC SIMULATION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
