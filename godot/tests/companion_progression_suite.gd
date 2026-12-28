extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,label:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",label)
func _initialize()->void:
	call_deferred("run")

func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Путник","human","warrior")
	check(not s.ally_owned("guardian") and not s.ally_owned("mystic") and not s.companions.guardian,"new hero starts without unpaid companions")
	check(not s.ally_earn("guardian") and not s.ally_earn("mystic"),"permanent recruitment needs completed quest")
	check(not s.ally_hire("guardian") and not s.ally_order("guardian","follow"),"cannot hire outside city or activate unowned companion")
	check(s.travel("frontier"),"starter town accessible for contracts")
	var starting_gold:=s.gold
	check(s.ally_hire("guardian") and s.gold==starting_gold-18 and s.ally_active("guardian"),"contract purchased once")
	check(s.ally_roster.guardian.until==s.world_minutes+ExpeditionCompanionRules.CONTRACT_MINUTES and not s.ally_roster.guardian.permanent,"contract time limit")
	var sleeping:=s.save_data()
	sleeping.npc_sim.saved_at=int(Time.get_unix_time_from_system())-36000
	var returned:=ExpeditionState.load_data(sleeping)
	check(returned!=null and returned.ally_owned("guardian") and returned.ally_roster.guardian.until-returned.world_minutes==ExpeditionCompanionRules.CONTRACT_MINUTES and returned.world_minutes-s.world_minutes>=1440,"offline regeneration does not consume paid contract or invalidate save")
	var near_limit:=sleeping.duplicate(true)
	near_limit.world_minutes=999999800
	near_limit.ally_roster.guardian.until=1000000000
	var saturated:=ExpeditionState.load_data(near_limit)
	check(saturated!=null and saturated.world_minutes==1000000000 and not saturated.ally_owned("guardian") and saturated.ally_mode("guardian")=="reserve","offline overflow expires cleanly at world clock limit")
	var coins:=s.gold
	check(not s.ally_hire("guardian") and not s.ally_hire("mystic") and s.gold==coins,"no duplicate contract or spending beyond balance")
	check(not s.ally_order("guardian","heal"),"guardian cannot receive healer order")
	check(s.ally_order("guardian","wait") and not s.ally_active("guardian"),"wait in city removes expedition companion")
	check(s.travel("wilds") and not s.ally_order("guardian","follow"),"waiting companion cannot teleport out of town")
	check(s.travel("frontier") and s.ally_order("guardian","follow"),"waiting companion can be rejoined in town")
	check(s.ally_order("guardian","avoid") and not s.ally_action("guardian","attack"),"avoid combat is enforced by state")
	check(s.ally_order("guardian","follow"),"following restores support")
	s.advance_world(1439)
	check(s.ally_owned("guardian") and s.ally_active("guardian"),"contract remains active until deadline")
	s.advance_world(1)
	check(not s.ally_owned("guardian") and not s.companions.guardian and s.ally_mode("guardian")=="reserve","contract expires and leaves")
	s.gold=100
	check(s.ally_hire("guardian") and s.gold==82,"expired contract can be purchased again")
	check(s.ally_hire("mystic") and s.gold==60,"second role has independent contract")
	var old_focus:int=s.ally_focus.mystic
	for i in range(6):
		s.hp=1
		check(s.ally_action("mystic","heal"),"actual healing action earns companion XP")
	check(s.ally_roster.mystic.xp==30 and s.ally_rank("mystic")==2 and s.ally_points("mystic")==1 and s.ally_focus.mystic==old_focus-48,"successful actions count, focus costs retained")
	check(s.ally_upgrade("mystic","support") and s.ally_points("mystic")==0 and s.ally_healing("mystic")==14,"upgrade alters actual spell, costs one point")
	check(not s.ally_upgrade("mystic","support") and not s.ally_upgrade("mystic","unknown"),"no overspending or hidden skills")
	s.restore()
	s.hp=1
	check(s.ally_order("mystic","heal") and s.ally_action("mystic","heal") and s.hp==15,"healing order uses improved effect")
	check(not s.ally_action("mystic","guard"),"invalid role action denied")
	# Permanent reward upgrades a still-valid hired role with no second fee.
	check(s.travel("dungeon") and s.accept_quest() and s.open_chest(),"story quest and chest")
	s.enemy_hp.warden=0
	check(s.claim_quest() and s.ally_roster.guardian.permanent and s.ally_roster.guardian.until==0,"captain quest permanently recruits/retains guardian")
	check(s.travel("frontier") and s.profession("herb_accept") and s.gather_frontier("frontier_herbs") and s.profession("herb_craft"),"actual herbalist apprenticeship")
	check(s.ally_roster.mystic.permanent and s.ally_roster.mystic.until==0 and s.ally_skill("mystic","support")==1,"permanent recruitment preserves contract progression")
	s.travel("dungeon")
	check(s.begin_fight("skeleton"),"story combat available for companion")
	s.enemy_hp.skeleton=2
	check(s.ally_action("guardian","attack") and s.enemy_hp.skeleton==1,"companion cannot take final story blow")
	var held_focus:int=s.ally_focus.guardian
	var held_xp:int=s.ally_roster.guardian.xp
	check(not s.ally_action("guardian","attack") and s.ally_focus.guardian==held_focus and s.ally_roster.guardian.xp==held_xp,"no experience farming from already helpless story boss")
	s.turn("retreat",1,1)
	s.travel("frontier")
	s.advance_world(1440)
	check(s.ally_owned("guardian") and s.ally_owned("mystic") and not s.ally_can_hire("guardian"),"permanent allies survive time with no duplicate contract")
	check(s.ally_order("guardian","wait"),"persistent town order")
	var saved:=s.save_data()
	var restored:=ExpeditionState.load_data(saved)
	check(restored!=null and restored.ally_mode("guardian")=="wait" and restored.ally_skill("mystic","support")==1 and restored.ally_owned("guardian"),"v11 save round-trip")
	var corrupt:=saved.duplicate(true);corrupt.ally_roster.guardian.until=s.world_minutes+100
	check(ExpeditionState.load_data(corrupt)==null,"permanent+contract contradiction rejected")
	corrupt=saved.duplicate(true);corrupt.ally_roster.mystic.skills.power=3
	check(ExpeditionState.load_data(corrupt)==null,"overspent points rejected")
	corrupt=saved.duplicate(true);corrupt.ally_roster.guardian.mode="heal"
	check(ExpeditionState.load_data(corrupt)==null,"invalid stored role order rejected")
	corrupt=saved.duplicate(true);corrupt.companions.guardian=true
	check(ExpeditionState.load_data(corrupt)==null,"inconsistent visible roster rejected")
	var legacy:=saved.duplicate(true);legacy.version=10;legacy.erase("ally_roster")
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:legacy.enemy_hp.erase(legacy_id)
	var old:=ExpeditionState.load_data(legacy)
	check(old!=null and old.ally_roster.guardian.permanent and old.ally_roster.mystic.permanent and not old.ally_active("guardian") and old.ally_active("mystic"),"legacy ownership and toggles migrate")
	# Test actual scene, menu and live companion behavior.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Дружина","human","warrior")
	await physics_frame
	check(not game.allies.guardian.visible and not game.allies.mystic.visible,"unowned companions not rendered")
	game.state.travel("frontier")
	game.state.gold=100
	game.start(game.state)
	await physics_frame
	game.action("party")
	game.action("ally_hire:guardian")
	game.action("ally_hire:mystic")
	check(game.state.ally_active("guardian") and game.state.ally_active("mystic") and game.state.gold==60,"actual menu hire action")
	game.action("ally_order:guardian:wait")
	game.hud.close_service()
	await physics_frame
	check(not game.state.ally_active("guardian") and game.allies.guardian.visible,"waiting companion visibly stays in city")
	game.action("party")
	game.action("ally_order:guardian:follow")
	game.action("ally_order:mystic:heal")
	game.hud.close_service()
	var hero_pos:Vector3=game.player.position
	game.allies.mystic.position=hero_pos+Vector3(0,0,1.3)
	game.allies.mystic.action_clock=0
	game.state.hp=1
	game.update_companions(.1,false)
	check(game.state.hp>1,"explicit healing helps off battle")
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var area:ExpeditionWilds=game.dungeon
	var mob:ExpeditionWildMob=area.field_mobs[0]
	mob.hot=true
	mob.hero_engaged=false
	game.player.position=mob.position+Vector3(-1.75,.45,0)
	game.allies.guardian.position=game.player.position+Vector3(0,0,1.1)
	game.allies.guardian.action_clock=0
	game.state.ally_order("guardian","guard")
	game.update_companions(.1,false)
	check(game.state.companion_guard,"guard responds to automatically hostile mob before hero attacks")
	game.state.ally_order("guardian","avoid")
	game.allies.guardian.action_clock=0
	var hp_before:int=mob.health
	game.update_companions(.1,false)
	check(mob.health==hp_before and not game.state.companion_guard,"avoid command refuses attacks/guard")
	game.state.ally_order("guardian","attack")
	game.allies.guardian.action_clock=0
	game.allies.guardian.position=mob.position+Vector3(-1.55,.3,0)
	mob.health=8
	game.update_companions(.1,false)
	check(mob.health<8,"attack command really damages target")
	# Gather exact resource node, not just whole rocks and trees.
	var pos:=area.cell_position(ExpeditionResources.WILD_NODES.wild_stone_a[1])
	game.player.position=pos+Vector3(-1.3,.9,0)
	game.allies.guardian.position=pos+Vector3(-.9,.85,0)
	game.allies.guardian.action_clock=0
	game.state.ally_order("guardian","avoid")
	await physics_frame
	var before:int=game.state.quantity("stone_chunk")
	check(game.assign_gather("guardian","stone") and str(game.gather_orders.get("guardian",""))=="node:wild_stone_a","explicit loose stone orders select actual closest node")
	game.allies.guardian.action_clock=0
	game.execute_gather("guardian",game.allies.guardian,.1)
	check(game.state.quantity("stone_chunk")==before+2 and game.state.resource_remaining("wild_stone_a")>0 and not game.gather_orders.has("guardian"),"ordered resource transaction depletes node exactly once")
	check(not game.assign_gather("guardian","ore"),"tool-less gathering orders rejected")
	var ore_pos:=area.cell_position(ExpeditionResources.WILD_NODES.wild_ore_a[1])
	game.player.position=ore_pos+Vector3(-1.3,.9,0)
	game.allies.guardian.position=ore_pos+Vector3(-.9,.85,0)
	game.allies.guardian.action_clock=0
	game.state.give("pickaxe")
	await physics_frame
	check(game.assign_gather("guardian","ore") and str(game.gather_orders.get("guardian",""))=="node:wild_ore_a","specific iron ore order with pickaxe")
	game.allies.guardian.action_clock=0
	game.execute_gather("guardian",game.allies.guardian,.1)
	check(game.state.resource_remaining("wild_ore_a")>0 and game.state.quantity("ore")>=4,"actual iron ore harvested through companion")
	# Walk a real route from a different navigation square instead of
	# pre-positioning the ally at arm's reach.
	var branch_pos:=area.cell_position(ExpeditionResources.WILD_NODES.wild_branch_a[1])
	var p_branch:=branch_pos+Vector3(-1.1,0,0)
	p_branch.y=area.ground_height(p_branch)+.9
	game.player.position=p_branch
	var start_point:=branch_pos+Vector3(4.0,0,0)
	start_point.y=area.ground_height(start_point)+.86
	game.allies.guardian.position=start_point
	game.allies.guardian.velocity=Vector3.ZERO
	game.allies.guardian.action_clock=0
	await physics_frame
	# Isolate this walking test from combat interruptions.
	for fixture_mob in area.field_mobs:
		fixture_mob.live=false
		fixture_mob.respawn=-1
		fixture_mob.collision_layer=0
		fixture_mob.collision_mask=0
		fixture_mob.hide()
	var timber_before:int=game.state.quantity("timber")
	check(game.assign_gather("guardian","branch"),"gather order accepted from a separate cell")
	for _i in range(180):
		if not game.gather_orders.has("guardian"):break
		await physics_frame
	check(game.state.quantity("timber")==timber_before+2 and game.state.resource_remaining("wild_branch_a")>0,"companion walks to resource and completes order automatically")
	game.queue_free()
	await process_frame
	print("COMPANION PROGRESSION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
