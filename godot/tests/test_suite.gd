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
	game.new_game("Тест сцены","human","warrior")
	await physics_frame
	check(game.started and game.player is CharacterBody3D and game.player.camera is Camera3D,"live 3D scene/player")
	check(game.dungeon.interactables.size()==8 and game.enemies.size()==3,"all real scene points and mobs")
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
	game.queue_free()
	await process_frame
	print("GODOT TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
