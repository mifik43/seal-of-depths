extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func face(game:Node3D,pos:Vector3)->void:
	var direction:Vector3=pos-game.player.position
	game.player.rotation.y=atan2(-direction.x,-direction.z)
	game.player.camera.rotation.x=0

func pure()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Тестер","human","warrior")
	check(not s.field_kill("wolf") and not s.hunt_accept("wolf"),"wild rewards unavailable outside region")
	check(s.travel("wilds") and s.wild_origin=="dungeon" and s.can_travel("frontier") and not s.city_unlocked(),"starter town reachable, eastern city remains story gated")
	check(s.hunt_accept("wolf") and not s.hunt_accept("wolf") and not s.hunt_claim("wolf"),"contract accepted once, no premature reward")
	for i in range(3):
		check(s.field_kill("wolf"),"hunter kill "+str(i))
	check(s.contracts.wolf.count==3 and s.quantity("wolf_pelt")==3,"kill count and loot")
	var g:=s.gold
	check(s.hunt_claim("wolf") and not s.hunt_claim("wolf") and s.gold==g+20,"claim exact gold once")
	check(s.hunt_accept("wolf") and s.contracts.wolf.count==0,"repeatable contract starts fresh")
	check(s.discover_field("grove") and not s.discover_field("grove"),"discovery XP once")
	var old:=s.save_data()
	check(ExpeditionState.load_data(old)!=null,"v4 save with wilds before first boss")
	var invalid:Dictionary=old.duplicate(true)
	invalid.contracts.wolf.count=999
	check(ExpeditionState.load_data(invalid)==null,"invalid hunt counter rejected")
	invalid=old.duplicate(true)
	invalid.wild_origin="frontier"
	check(ExpeditionState.load_data(invalid)!=null,"starter town descent origin accepted")
	check(s.travel("dungeon") and not s.won,"return to starting dungeon")
	old=s.save_data()
	old.version=3
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	for k in ["wild_origin","contracts","field_discoveries"]:
		old.erase(k)
	var migrated:=ExpeditionState.load_data(old)
	check(migrated!=null and not migrated.contracts.wolf.active,"v3 save migration")
	s.travel("wilds")
	check(s.field_damage("wolf",false,20)>s.field_damage("wolf",false,1),"critical swing and natural miss")
	var mana:=s.mp
	check(s.field_damage("wolf",true,1)==0 and s.mp==mana-int(ExpeditionState.CLASSES[s.class_id].cost),"failed field magic spends mana")
	check(s.points>0 and s.learn_talent("runner"),"new endurance talent")
	check(not s.learn_talent("swift"),"advanced running talent needs level")
	var p:=Vector2(8,20)
	check(ExpeditionNetworkRules.move(p,Vector2.RIGHT,0.05,false,true).distance_to(p)>ExpeditionNetworkRules.move(p,Vector2.RIGHT,0.05).distance_to(p),"server sprint faster than walk")

func run()->void:
	pure()
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Тест поля","human","warrior")
	await physics_frame
	# Attack the real captain, face him, and allow his retaliation.
	var npc:Dictionary=game.dungeon.npcs.guide
	game.player.position=npc.node.position+Vector3(-1.5,0.90,0)
	face(game,npc.node.position)
	await physics_frame
	game.action("attack")
	check(npc.provoked and game.player.attack_anim!=null,"real free swing provokes captain")
	var hp:int=game.state.hp
	for i in range(30):
		await physics_frame
	check(game.state.hp<hp,"NPC responds to attack with real health loss")
	game.player.position=ExpeditionDungeon.cell_position(Vector2i(2,2))+Vector3(0,0.90,0)
	npc.timer=0
	await physics_frame
	check(not npc.provoked,"NPC de-escalates, preserves quest role")
	# Enter wilds through actual early sign interaction.
	game.player.position=ExpeditionDungeon.cell_position(Vector2i(2,3))+Vector3(-1.25,0.90,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="enter_wilds","actual early sign opens")
	game.action("travel:wilds")
	await physics_frame
	check(game.dungeon is ExpeditionWilds and game.state.region=="wilds","actual scene transition")
	if not game.dungeon is ExpeditionWilds:
		quit(1)
		return
	var area:ExpeditionWilds=game.dungeon
	check(area.grid.region.size==Vector2i(61,43) and area.field_mobs.size()==20,"large world, three types and 20 actors")
	for id in ExpeditionWilds.DISCOVERY_CELLS:
		check(area.grid.get_id_path(ExpeditionWilds.WILD_ARRIVAL,ExpeditionWilds.DISCOVERY_CELLS[id]).size()>0,"walkable discovery "+id)
	for kind in ExpeditionWilds.SPAWNS:
		for cell in ExpeditionWilds.SPAWNS[kind]:
			check(not area.grid.is_point_solid(cell) and area.grid.get_id_path(ExpeditionWilds.WILD_ARRIVAL,cell).size()>0,"walkable mob spawn "+kind)
	# sprint via real physics input under fixed-fps, no teleport while moving
	game.player.position=Vector3(24,0.90,56)
	game.player.rotation.y=-PI/2
	var start:Vector3=game.player.position
	Input.action_press("move_forward")
	for i in range(30):
		await physics_frame
	Input.action_release("move_forward")
	var walking:float=game.player.position.distance_to(start)
	game.player.position=start
	game.player.velocity=Vector3.ZERO
	Input.action_press("move_forward")
	Input.action_press("sprint")
	for i in range(30):
		await physics_frame
	Input.action_release("move_forward")
	Input.action_release("sprint")
	check(game.player.position.distance_to(start)>walking*1.35 and game.player.stamina<100,"real sprint moves faster and costs stamina")
	# UI inventory tab and skill panel
	game.action("inventory")
	check(game.panel_id=="inventory" and game.hud.service_open,"inventory opens")
	game.action("filter:weapon")
	check(game.inventory_category=="weapon","weapon category filters")
	game.action("skills")
	check(game.panel_id=="skills" and game.hud.service_open,"separate skills panel")
	game.hud.close_service()
	# Contract through hunter dialog, then a targeted wild enemy hit.
	var hunter:Dictionary=area.npcs.hunter
	game.player.position=hunter.node.position+Vector3(0,0.90,-1.45)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="hunter","hunter dialogue opens")
	game.action("hunt_accept:wolf")
	check(game.state.contracts.wolf.active,"actual quest accepted")
	game.hud.close_service()
	var mob:ExpeditionWildMob=area.field_mobs[0]
	game.player.position=mob.position+Vector3(-1.55,0.42,0)
	face(game,mob.position)
	mob.health=1
	game.swing_wait=0.0
	game.rng.seed=42
	await physics_frame
	for i in range(5):
		if not mob.live:
			break
		game.swing_wait=0
		game.free_swing()
	check(not mob.live and game.state.contracts.wolf.count==1 and game.state.quantity("wolf_pelt")==1,"actual aimed swing kills, loot and contract advance")
	var xp:int=game.state.xp
	game.swing_wait=0
	game.free_swing()
	check(game.state.xp==xp,"dead mob cannot duplicate reward")
	# Respawn only when timer expires AND player is away.
	mob.respawn=0
	mob.update_motion(0.1,game.player,false)
	check(not mob.live,"no spawn on player's feet")
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionWilds.WILD_ARRIVAL)+Vector3(0,0.90,0)
	mob.update_motion(0.1,game.player,false)
	check(mob.live and mob.health==ExpeditionState.FIELD_MOBS.wolf.hp,"safe timed respawn")
	# Calm wildlife stays neutral until attacked.
	var bog:ExpeditionWildMob=null
	for candidate in area.field_mobs:
		if candidate.kind=="bog":
			bog=candidate
			break
	game.player.position=bog.position+Vector3(-1.50,0.42,0)
	bog.update_motion(0.01,game.player,false)
	check(not bog.hot,"calm monster does not aggro")
	bog.hit(1)
	check(bog.hot and bog.live,"provoked calm monster becomes hostile")
	game.queue_free()
	await process_frame
	print("WILD TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
