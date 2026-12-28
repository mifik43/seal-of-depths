extends SceneTree
var checks:int=0
var failures:int=0
func check(condition:bool,description:String)->void:
	checks+=1
	if not condition:
		failures+=1
		printerr("FAIL: ",description)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	for race in ExpeditionState.RACES:
		for school in ExpeditionState.CLASSES:
			var s:=ExpeditionState.new()
			check(s.new_hero("Тестер",race,school),"hero creation")
			check(s.hp==s.stats().hp and s.mp==s.stats().mp,"race/class stats")
			check(s.quantity(s.weapon)==1 and ExpeditionState.ITEMS[s.weapon].school==ExpeditionState.CLASSES[school].school,"starter weapon")
	var s:=ExpeditionState.new()
	s.new_hero("Тестер","human","warrior")
	check(s.accept_quest() and not s.accept_quest(),"quest accepted once")
	check(s.open_chest() and not s.open_chest(),"chest once")
	check(s.quantity("crystal")==1 and s.quantity("ore")==4,"chest exact loot")
	check(s.harvest() and not s.harvest(),"herbs once")
	check(s.craft("sword") and s.quantity("ore")==0 and s.quantity("crystal")==0,"craft exact materials")
	check(s.equip("sword") and s.weapon=="sword","weapon equip")
	var g:=s.gold
	check(s.buy("armor") and s.gold==g-24 and s.equip("armor"),"market and armor")
	check(not s.sell("armor"),"cannot sell equipped last armor")
	check(s.begin_fight("skeleton"),"begin fight")
	var before:=s.hp
	var pre:=s.combat_preview("skill")
	check(is_equal_approx(pre.multiplier,1.25),"skeleton weakness to impact")
	check(s.turn("skill",0,10).is_empty(),"malformed dice denied")
	var m:=s.mp
	var miss:=s.turn("skill",1,1)
	check(miss.hero_hit==0 and s.mp==m-5 and s.enemy_hp.skeleton==40,"d20 miss spends skill")
	var hit:=s.turn("skill",20,1)
	check(hit.hero_hit>0 and s.hp==before,"critical skill, enemy misses")
	if not s.active_enemy.is_empty():
		check(not s.turn("guard",10,20).is_empty(),"guard")
		s.turn("retreat",1,1)
	check(s.active_enemy.is_empty(),"retreat")
	check(not s.claim_quest(),"guard alive blocks reward")
	check(s.begin_fight("warden"),"boss begins")
	s.enemy_hp.warden=1
	check(s.turn("attack",20,1).victory and s.gate_open() and s.quantity("warden_blade")==1,"boss reward and gate")
	check(s.quest_ready() and s.claim_quest() and not s.claim_quest(),"quest exact once")
	check(s.points>=1 and s.train("atk"),"experience, level, training")
	check(s.finish() and not s.finish(),"finish once")
	var serialized:=s.save_data()
	check(ExpeditionState.load_data(JSON.parse_string(JSON.stringify(serialized)))!=null,"save roundtrip")
	var invalid:Dictionary=serialized.duplicate(true)
	invalid.enemy_hp.warden=80
	check(ExpeditionState.load_data(invalid)==null,"impossible reward or gate rejected")
	invalid=serialized.duplicate(true)
	invalid.inventory.potion=999
	check(ExpeditionState.load_data(invalid)==null,"invalid quantity rejected")
	invalid=serialized.duplicate(true)
	invalid.gold=-5
	check(ExpeditionState.load_data(invalid)==null,"negative gold rejected")
	invalid=serialized.duplicate(true)
	invalid.training.atk=19
	check(ExpeditionState.load_data(invalid)==null,"unearned training rejected")
	var test_path:="user://seal_godot_qa_only.json"
	check(ExpeditionSave.save(s,test_path) and ExpeditionSave.load_saved(test_path)!=null,"actual file persistence")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(test_path))

	# Exercise the real Scene, CharacterBody3D, camera, rigid walls and
	# controller rather than validating only the pure rules.
	var packed:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=packed.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Тест сцены","human","warrior")
	await physics_frame
	check(game.started and game.player is CharacterBody3D and game.player.camera is Camera3D,"live 3D scene/player")
	check(game.dungeon.interactables.size()==10 and game.enemies.size()==3,"all real scene points and mobs")
	var rig_parts:Dictionary=game.enemies.skeleton.parts
	var sk:Skeleton3D=rig_parts.skeleton
	check(sk is Skeleton3D and sk.get_bone_count()>=14,"real anatomical multi-bone skinned actor skeleton")
	check(sk.get_bone_parent(int(rig_parts.bones.right_arm))==int(rig_parts.bones.torso),"arm bound to torso")
	MeshFactory.joint(rig_parts,"right_arm",0.7)
	check(absf(sk.get_bone_pose_rotation(int(rig_parts.bones.right_arm)).get_angle()-0.7)<0.01,"actual bone pose changes")
	MeshFactory.joint(rig_parts,"right_arm",0)
	check(game.dungeon.grid.get_id_path(ExpeditionDungeon.START,ExpeditionDungeon.CHEST_CELL).size()>0,"reachable chest")
	check(game.dungeon.grid.get_id_path(ExpeditionDungeon.START,ExpeditionDungeon.EXIT_CELL).is_empty(),"locked gate prevents navigation")
	check(game.dungeon.gate_shape.disabled==false,"gate has real collision")
	# Place synthetic QA character near the north wall and move via actual
	# InputMap + move_and_slide. The capsule must not pass through stone.
	game.player.position=ExpeditionDungeon.cell_position(Vector2i(2,1))+Vector3(0,0.9,-1.1)
	game.player.rotation.y=0
	Input.action_press("move_forward")
	for i in range(45):
		await physics_frame
	Input.action_release("move_forward")
	check(game.player.position.z>=2.30 and game.player.position.z<2.8,"real collision stops moving capsule")
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.NPC_CELL)+Vector3(-1.4,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="guide" and game.hud.service_open,"real NPC dialogue")
	game.action("accept")
	check(game.state.quest==1,"controller quest accepted")
	game.hud.close_service()
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.CHEST_CELL)+Vector3(1.3,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.state.chest_opened,"controller chest loot")
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.ALTAR_CELL)+Vector3(0,0.9,-1.35)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="altar","physical altar")
	game.action("craft:sword")
	check(game.state.quantity("sword")==1,"controller real craft")
	game.hud.close_service()
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.ENEMY_CELLS.warden)+Vector3(-1.5,0.9,0)
	await physics_frame
	game.begin_fight("warden")
	check(game.player.controls_locked and game.state.active_enemy=="warden","real fight locks movement")
	game.state.enemy_hp.warden=1
	game.rng.seed=42
	for i in range(16):
		if game.state.gate_open():
			break
		game.fight_delay=0
		game.combat_action("attack")
	check(game.state.gate_open() and game.dungeon.gate_opened,"boss victory opens physical gate")
	await physics_frame
	check(game.dungeon.gate_shape.disabled,"gate collision removed")
	check(game.dungeon.grid.get_id_path(ExpeditionDungeon.START,ExpeditionDungeon.EXIT_CELL).size()>0,"gate unblocks navigation")
	# Old Godot v1 save is migrated, preserving the first seal and items.
	var old:=serialized.duplicate(true)
	old.version=1
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	old.enemy_hp.erase("golem")
	for k in ExpeditionState.DEEP_ENEMIES:
		old.enemy_hp.erase(k)
	for k in ["region","frontier_ore","frontier_herbs","smith_stage","herb_stage","city_reward","talents"]:
		old.erase(k)
	var migrated:=ExpeditionState.load_data(old)
	check(migrated!=null and migrated.won and migrated.region=="dungeon" and migrated.enemy_hp.golem==105,"version one save migrates with frontier locked until seal")
	var fresh:=ExpeditionState.new()
	fresh.new_hero("Мера","elf","mage")
	check(fresh.travel("frontier") and not fresh.begin_fight("golem") and not fresh.city_unlocked(),"starter town open, first seal still gates golem and east city")
	check(not fresh.learn_talent("precision") and not fresh.learn_talent("bogus"),"level and talent identifiers validated")
	check(migrated.travel("frontier") and not migrated.travel("frontier"),"valid region transition only once")
	check(migrated.profession("smith_accept") and not migrated.profession("smith_accept"),"smith apprentice one time")
	check(not migrated.profession("smith_craft"),"craft cannot skip ore")
	check(migrated.gather_frontier("frontier_ore") and not migrated.gather_frontier("frontier_ore"),"ore harvest exact once")
	check(migrated.profession("smith_craft") and not migrated.profession("smith_craft") and migrated.quantity("forge_hammer")==1 and migrated.quantity("gray_ore")==0,"craft exact ingredients, weapon awarded")
	check(migrated.profession("herb_accept") and migrated.gather_frontier("frontier_herbs") and migrated.profession("herb_craft"),"second profession independent")
	check(migrated.quantity("silverleaf")==0 and migrated.quantity("silver_brew")==1,"herbal recipe exact")
	check(not migrated.city_unlocked() and not migrated.claim_city(),"city remains gated while golem alive")
	check(migrated.begin_fight("golem"),"real new enemy unlocked in frontier")
	migrated.enemy_hp.golem=1
	check(migrated.turn("attack",20,1).victory and migrated.city_unlocked(),"golem victory enables city")
	check(migrated.claim_city() and not migrated.claim_city() and migrated.quantity("iron_guard")==1,"city reward exactly once")
	migrated.award(200)
	check(migrated.level>=3 and not migrated.learn_talent("bulwark"),"prerequisite blocks advanced skill")
	var base_hp:int=migrated.stats().hp
	check(migrated.learn_talent("vigor") and migrated.stats().hp==base_hp+12,"talent changes actual health")
	check(not migrated.learn_talent("vigor"),"talent cannot be granted twice")
	var advanced:=migrated.learn_talent("bulwark")
	check(advanced,"advanced talent follows predecessor")
	var updated:=migrated.save_data()
	check(ExpeditionState.load_data(JSON.parse_string(JSON.stringify(updated)))!=null,"frontier v2 full serialization")
	var forged:=updated.duplicate(true)
	forged.talents.erase("vigor")
	check(ExpeditionState.load_data(forged)==null,"invalid talent prerequisite rejected")
	forged=updated.duplicate(true)
	forged.enemy_hp.golem=105
	check(ExpeditionState.load_data(forged)==null,"locked city reward rejected on load")
	forged=updated.duplicate(true)
	forged.frontier_ore=false
	check(ExpeditionState.load_data(forged)==null,"crafted profession cannot invent ore")
	check(migrated.travel("dungeon") and migrated.enemy_hp.golem==0 and migrated.city_reward,"return preserves frontier progress")

	# Real controller: start with state after first boss and move through the seal interactivity.
	game.hud.close_service()
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.EXIT_CELL)+Vector3(-1.35,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.state.won and game.panel_id=="finish","first seal is now an actual travel portal")
	game.action("travel:frontier")
	await physics_frame
	check(game.dungeon is ExpeditionFrontier and game.state.region=="frontier" and game.enemies.has("golem"),"real world scene transition")
	var frontier:ExpeditionFrontier=game.dungeon
	check(frontier.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionFrontier.ORE_CELL).size()>0,"walkable mine from harbour")
	check(frontier.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionFrontier.HERBS_CELL).size()>0,"walkable forest from harbour")
	check(frontier.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionFrontier.CITY_CENTER).is_empty(),"physically partitioned city")
	check(frontier.villagers.size()==12 and frontier.villagers[0].parts.skeleton is Skeleton3D,"twelve articulated NPCs")
	game.action("map")
	check(game.panel_id=="map" and game.hud.service_open,"live atlas opens")
	game.hud.close_service()
	game.state.give("silver_brew")
	game.state.hp=1
	game.state.mp=0
	check(game.outside_use("silver_brew") and game.state.hp==mini(game.state.stats().hp,46) and game.state.mp==mini(game.state.stats().mp,15),"brew restores bounded health and mana")
	check(not game.outside_use("silver_brew"),"brew consumption once")
	check(ExpeditionNetworkRules.room_code("GUILD1") and not ExpeditionNetworkRules.room_code("../") and not ExpeditionNetworkRules.axis(123),"network inputs validated")
	var position:=Vector2(4,4)
	for i in range(80):
		position=ExpeditionNetworkRules.move(position,Vector2(-1,0),0.05)
	check(position.x>2.3 and position.x<2.6,"network wall collision cannot escape map")
	check(ExpeditionNetworkRules.move(Vector2(8,20),Vector2(1,1),0.05).distance_to(Vector2(8,20))<0.171,"diagonal movement capped")
	check(not frontier.city_barrier.disabled,"city gate collider active")
	# Enter actual interactions using native positions, not direct reward calls.
	for site in frontier.interactables:
		if site.id=="smith":
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="smith","smith NPC opens genuine dialogue")
	game.action("smith_accept")
	check(game.state.smith_stage==1,"controller starts profession")
	game.hud.close_service()
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionFrontier.ORE_CELL)+Vector3(-1.35,0.9,0)
	game.fight_delay=99
	await physics_frame
	game.action("interact")
	check(game.state.frontier_ore and not frontier.gather_models.frontier_ore.visible,"real world ore gathering")
	for site in frontier.interactables:
		if site.id=="smith":
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	game.action("smith_craft")
	check(game.state.smith_stage==2 and game.state.quantity("forge_hammer")==1,"controller apprenticeship creates weapon")
	game.hud.close_service()
	check(not frontier.gate_opened,"smith alone cannot open second city")
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionFrontier.BOSS_CELL)+Vector3(-1.5,0.9,0)
	await physics_frame
	game.begin_fight("golem")
	check(game.state.active_enemy=="golem" and game.player.controls_locked,"native golem battle")
	game.state.enemy_hp.golem=1
	game.rng.seed=42
	for i in range(16):
		if game.state.city_unlocked():
			break
		game.fight_delay=0
		game.combat_action("attack")
	await physics_frame
	check(game.state.city_unlocked() and frontier.gate_opened and frontier.city_barrier.disabled,"physical second-city gate opens after both requirements")
	check(frontier.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionFrontier.CITY_CENTER).size()>0,"route between cities is unlocked")
	# At Ironwatch the physical gate and NPC award must both work.
	for site in frontier.interactables:
		if site.id=="ironwatch":
			game.player.position=site.pos+Vector3(-1.4,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="ironwatch","second city NPC opens dialogue")
	game.action("claim_city")
	check(game.state.city_reward and game.state.quantity("iron_guard")==1,"real second city completion")
	game.hud.close_service()
	# Version two migration adds a new dungeon without resetting prior loot.
	var legacy2:Dictionary=game.state.save_data()
	legacy2.version=2
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:legacy2.enemy_hp.erase(legacy_id)
	for key in ExpeditionState.DEEP_ENEMIES:
		legacy2.enemy_hp.erase(key)
	for key in ["deep_quest","deep_clues","deep_runes","deep_attempts","deep_trap","deep_cache","deep_reward"]:
		legacy2.erase(key)
	var deep_state:=ExpeditionState.load_data(legacy2)
	check(deep_state!=null and deep_state.city_reward and deep_state.enemy_hp.lich==155,"v2 save migrates to deep campaign")
	check(not fresh.travel("crypt"),"unearned crypt entry denied")
	check(deep_state.travel("crypt") and not deep_state.travel("dungeon"),"crypt transition requires city and returns via frontier")
	check(not deep_state.place_rune("dawn") and deep_state.accept_deep_quest(),"rune puzzle locked before quest and clues")
	for k in ExpeditionState.RUNE_ORDER:
		check(deep_state.read_clue(k) and not deep_state.read_clue(k),"unique rune clue "+k)
	var prior_mp:int=deep_state.mp
	check(not deep_state.place_rune("stone") and deep_state.deep_attempts==1 and deep_state.mp==maxi(0,prior_mp-3),"wrong rune costs mana and tracks attempts")
	deep_state.place_rune("stone")
	deep_state.place_rune("stone")
	check(not deep_state.place_rune("dawn") and deep_state.deep_attempts==3,"three attempt lock")
	deep_state.deep_attempts=0
	for k in ExpeditionState.RUNE_ORDER:
		check(deep_state.place_rune(k),"correct rune "+k)
	check(not deep_state.deep_gate_open() and not deep_state.begin_fight("lich"),"runes alone do not open boss")
	deep_state.award(200)
	check(deep_state.learn_talent("trap_sense") and deep_state.disarm_trap() and not deep_state.trigger_trap(),"trap sense reveals and removes hazard exactly once")
	check(deep_state.open_deep_cache() and not deep_state.open_deep_cache(),"optional treasure once")
	for key in ["shade","reaver"]:
		check(deep_state.begin_fight(key),"new enemy begins "+key)
		deep_state.enemy_hp[key]=1
		check(deep_state.turn("attack",20,1).victory,"new enemy defeated "+key)
	check(deep_state.deep_gate_open() and deep_state.begin_fight("lich"),"two enemies and rune puzzle unlock boss")
	deep_state.enemy_hp.lich=1
	check(deep_state.turn("attack",20,1).victory and deep_state.claim_deep("deep_edge") and not deep_state.claim_deep("deep_mail"),"exclusive deep reward")
	check(ExpeditionState.load_data(JSON.parse_string(JSON.stringify(deep_state.save_data())))!=null,"v3 deep campaign roundtrip")
	var tactics:=ExpeditionState.load_data(legacy2)
	tactics.travel("crypt")
	tactics.begin_fight("shade")
	tactics.round_number=2
	check(tactics.combat_preview("attack").dc==16 and tactics.intent().contains("рассеивается"),"shade telegraphed evasive phase")
	tactics.turn("retreat",1,1)
	tactics.begin_fight("reaver")
	tactics.round_number=2
	tactics.turn("attack",1,20)
	check(tactics.bleeding==2,"reaver inflicts bleeding on special round")
	var wounded_hp:int=tactics.hp
	tactics.turn("guard",1,1)
	check(tactics.hp==wounded_hp-1 and tactics.bleeding==1,"guard reduces bleeding tick")
	tactics.turn("retreat",1,1)
	check(tactics.bleeding==0,"effects clear on retreat")
	var forged_deep:=deep_state.save_data()
	forged_deep.enemy_hp.lich=155
	check(ExpeditionState.load_data(forged_deep)==null,"impossible crypt reward denied")
	# Actual controller and 3D geometry.
	for site in frontier.interactables:
		if site.id=="enter_crypt":
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="enter_crypt","Ironwatch crypt portal dialogue")
	game.action("travel:crypt")
	await physics_frame
	check(game.state.region=="crypt" and game.dungeon is ExpeditionCrypt and game.enemies.size()==3,"real new crypt and three monsters")
	var crypt:ExpeditionCrypt=game.dungeon
	check(crypt.grid.get_id_path(ExpeditionCrypt.ARRIVAL,ExpeditionCrypt.MOB_CELLS.lich).is_empty() and not crypt.gate_shape.disabled,"physical crypt gate blocks boss")
	check(not crypt.trap_model.visible,"trap hidden without talent")
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionCrypt.PRESSURE)+Vector3(0,0.9,0)
	var trap_hp:int=game.state.hp
	await physics_frame
	await physics_frame
	check(game.state.deep_trap==1 and game.state.hp==maxi(1,trap_hp-14),"real trigger damages player once")
	for site in crypt.interactables:
		if site.id=="archivist":
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	game.action("accept_deep")
	check(game.state.deep_quest,"archivist quest accepted through UI")
	game.hud.close_service()
	game.fight_delay=999
	for site in crypt.interactables:
		if str(site.id).begins_with("clue:"):
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			game.hud.close_service()
	check(game.state.deep_clues.size()==3,"three actual clues interact")
	for site in crypt.interactables:
		if site.id=="deep_altar":
			game.player.position=site.pos+Vector3(-1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="deep_altar","native rune altar dialogue")
	for k in ExpeditionState.RUNE_ORDER:
		game.action("rune:"+k)
	check(game.state.deep_runes==3 and not crypt.gate_opened,"actual rune puzzle correct, enemies still alive")
	game.hud.close_service()
	for key in ["shade","reaver","lich"]:
		game.player.position=ExpeditionDungeon.cell_position(ExpeditionCrypt.MOB_CELLS[key])+Vector3(-1.45,0.9,0)
		await physics_frame
		game.begin_fight(key)
		check(game.state.active_enemy==key,"actual crypt battle "+key)
		game.state.enemy_hp[key]=1
		game.rng.seed=42
		for i in range(16):
			if game.state.active_enemy.is_empty():
				break
			game.fight_delay=0
			game.combat_action("attack")
		check(game.state.enemy_hp[key]==0,"actual crypt victory "+key)
		await physics_frame
	check(crypt.gate_opened and crypt.gate_shape.disabled and crypt.grid.get_id_path(ExpeditionCrypt.ARRIVAL,ExpeditionCrypt.MOB_CELLS.lich).size()>0,"real crypt gate opens after both challenges")
	for site in crypt.interactables:
		if site.id=="deep_core":
			game.player.position=site.pos+Vector3(-1.55,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="deep_core","physical crypt core interaction")
	game.action("deep_reward:deep_mail")
	check(game.state.deep_reward=="deep_mail" and game.state.quantity("deep_mail")==1,"actual chosen reward")
	game.hud.close_service()
	for site in crypt.interactables:
		if site.id=="return_frontier":
			game.player.position=site.pos+Vector3(1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="return_frontier","crypt return portal")
	game.action("travel:frontier")
	await physics_frame
	check(game.state.region=="frontier" and game.state.deep_reward=="deep_mail","return to Ironwatch preserves deep progress")
	frontier=game.dungeon
	for site in frontier.interactables:
		if site.id=="return_dungeon":
			game.player.position=site.pos+Vector3(1.35,0.9,0)
			await physics_frame
			game.action("interact")
			break
	check(game.panel_id=="return_dungeon","return travel sign works")
	game.action("travel:dungeon")
	await physics_frame
	check(game.state.region=="dungeon" and game.dungeon is ExpeditionDungeon and not game.dungeon is ExpeditionFrontier and game.state.city_reward,"travel returns without resetting progress")
	game.queue_free()
	await process_frame
	print("GODOT TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
