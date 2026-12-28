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
	s.new_hero("Луна","human","mage")
	check(not s.can_travel("moonwood"),"moonwood locked from starting region")
	s.award(500)
	s.region="highlands"
	check(not s.can_travel("moonwood"),"moonwood requires mountain quest")
	check(s.accept_highland(),"mountain quest starts")
	for id in ExpeditionState.HIGHLAND_LOCATIONS:check(s.visit_highland(id),"landmark")
	check(s.field_kill("troll") and s.claim_highland("ridge_edge"),"mountain quest unlocks eastern route")
	check(s.travel("moonwood") and not s.can_travel("obsidian"),"new settlement reachable but temple locked")
	check(s.accept_moon(),"moon quest")
	for id in ExpeditionState.MOON_LOCATIONS:check(s.visit_moon(id),"moon site")
	check(s.can_travel("obsidian"),"temple opens after survey")
	for i in range(3):check(s.field_kill("moon_wolf"),"actual stronger wolf")
	check(s.claim_moon_hunt("moon_wolf") and not s.claim_moon_hunt("moon_wolf"),"unique hunt reward")
	check(s.travel("obsidian"),"temple travel")
	check(not s.begin_fight("obsidian_dragon"),"dragon requires guardian defeat")
	for id in ["obsidian_guard","obsidian_mage"]:
		check(s.begin_fight(id),"guardian accessible "+id)
		s.enemy_hp[id]=1
		check(s.turn("attack",20,1).victory,"guardian defeated")
	check(s.obsidian_gate_open() and s.begin_fight("obsidian_dragon"),"dragon available after gate")
	check(s.enemy_hp.obsidian_dragon==380,"strong boss health")
	s.enemy_hp.obsidian_dragon=1
	check(s.turn("attack",20,1).victory and s.recover_moon_relic() and not s.recover_moon_relic(),"relic one time")
	check(s.travel("moonwood") and s.claim_moon("moon_edge"),"reward redeemed in settlement")
	check(not s.claim_moon("moon_ward") and s.quantity("moon_edge")==1,"exclusive reward")
	var payload:=s.save_data()
	var saved:=ExpeditionState.load_data(payload)
	check(saved!=null and saved.region=="moonwood" and saved.moon_quest==3 and saved.enemy_hp.obsidian_dragon==0,"v12 new world persists")
	var bad:=payload.duplicate(true);bad.enemy_hp.obsidian_guard=210
	check(ExpeditionState.load_data(bad)==null,"impossible relic rejected")
	check(s.travel("highlands") and s.travel("wilds"),"return path")
	# Real controller field skills and pet taming.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Маг","human","mage")
	game.state.award(400)
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var mob:ExpeditionWildMob=game.dungeon.field_mobs[0]
	game.player.position=mob.position+Vector3(0,.35,1.65)
	await physics_frame
	game.locked_mob=mob
	var mana:int=game.state.mp
	check(game.field_cast(0) and game.state.mp==mana-8 and game.field_cooldowns.ice>0,"field cast spends mana and starts cooldown")
	check(not game.field_cast(0) and game.state.mp==mana-8,"cooldown blocks repeat")
	game.state.give("dried_meat",2)
	mob.health=10
	game.player.position=mob.position+Vector3(0,.3,1.2)
	await physics_frame
	check(game.tame_pet("wolf") and game.state.quantity("dried_meat")==0 and not mob.live,"tame actual nearby animal, consumes food, no loot")
	check(is_instance_valid(game.pet_actor) and game.pet_actor.kind=="wolf","visible real pet")
	game.action("pets")
	check(game.panel_id=="pets","pet management accessible")
	game.action("pet_select:")
	await process_frame
	check(ExpeditionPetRules.active_id(game.state.pets)=="" and not is_instance_valid(game.pet_actor),"pet can rest")
	game.action("pet_select:wolf")
	check(is_instance_valid(game.pet_actor) and ExpeditionPetRules.active_id(game.state.pets)=="wolf","resummon owned pet")
	game.hud.close_service()
	# travel using real controller and distinct new scene.
	game.start(s)
	game.state.region="highlands"
	game.start(game.state)
	await physics_frame
	game.open_panel("enter_moonwood")
	game.action("travel:moonwood")
	await physics_frame
	check(game.dungeon is ExpeditionMoonwood and game.state.region=="moonwood","actual travel to new settlement")
	game.open_panel("enter_obsidian")
	game.action("travel:obsidian")
	await physics_frame
	check(game.dungeon is ExpeditionObsidian and game.state.region=="obsidian","actual travel into temple")
	game.open_panel("exit_obsidian")
	game.action("travel:moonwood")
	await physics_frame
	check(game.dungeon is ExpeditionMoonwood and ExpeditionDungeon.world_cell(game.player.position)==Vector2i(30,14),"temple exit returns to nearby road")
	game.queue_free()
	await process_frame
	print("EXPANSION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(failures)
