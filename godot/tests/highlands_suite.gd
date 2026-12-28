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
	s.travel("wilds")
	check(not s.travel("highlands"),"minimum level prevents early mountain expedition")
	s.award(200)
	check(s.level>=3 and s.travel("highlands"),"level three unlocks mountain portal")
	check(not s.travel("frontier") and not s.field_kill("wolf"),"mountain cannot bypass city quest or farm foreign mob")
	check(s.accept_highland() and not s.accept_highland() and not s.claim_highland("ridge_edge"),"mountain quest starts once, premature reward refused")
	for id in ExpeditionState.HIGHLAND_LOCATIONS:
		check(s.visit_highland(id) and not s.visit_highland(id),"one-time discovery "+id)
	var mana:=s.mp
	check(s.field_damage("wisp",true,20)>0 and s.mp<mana,"mountain skill uses mana")
	check(s.field_kill("troll") and not s.field_kill("troll") and s.quantity("troll_core")==1,"unique mountain boss reward")
	check(s.claim_highland("ridge_edge") and not s.claim_highland("ridge_mail"),"exclusive reward choice")
	var loaded:=ExpeditionState.load_data(s.save_data())
	check(loaded!=null and loaded.highland_boss and loaded.highland_reward=="ridge_edge" and loaded.region=="highlands","mountain story persists")
	var corrupt:=s.save_data()
	corrupt.highland_boss=false
	check(ExpeditionState.load_data(corrupt)==null,"impossible reward rejected")
	check(loaded.travel("wilds") and loaded.wild_origin=="dungeon" and loaded.travel("dungeon"),"return does not change original world linkage")
	var old:=loaded.save_data()
	old.version=6
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	for k in ["highland_boss","highland_sites","highland_quest","highland_reward"]:
		old.erase(k)
	old.inventory.erase("ridge_edge")
	old.inventory.erase("troll_core")
	check(ExpeditionState.load_data(old)!=null,"v6 save migrates")

func run()->void:
	pure()
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Тест перевала","human","warrior")
	game.state.award(200)
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var gate:=ExpeditionDungeon.cell_position(Vector2i(58,19))
	game.player.position=gate+Vector3(-1.6,0.9,0)
	face(game,gate)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="enter_highlands","actual eastern sign opens")
	game.action("travel:highlands")
	await physics_frame
	check(game.state.region=="highlands" and game.dungeon is ExpeditionHighlands,"actual highland scene")
	if not game.dungeon is ExpeditionHighlands:
		quit(1)
		return
	var area:ExpeditionHighlands=game.dungeon
	check(area.grid.region.size==Vector2i(45,33) and area.field_mobs.size()==9,"mountain world and nine actors")
	var route:=area.grid.get_id_path(ExpeditionHighlands.ARRIVAL_HIGH,Vector2i(34,24))
	check(route.size()>0 and Vector2i(22,16) in route and area.grid.is_point_solid(Vector2i(22,12)),"navigation uses physical bridge")
	# Real floor collision ray from high above uneven terrain.
	var test_pos:=Vector3(32,0,32)
	var ray:=PhysicsRayQueryParameters3D.create(test_pos+Vector3(0,20,0),test_pos+Vector3(0,-10,0),1)
	var hit:=area.get_world_3d().direct_space_state.intersect_ray(ray)
	check(not hit.is_empty() and absf(float(hit.position.y)-area.terrain_height(32,32))<0.20,"terrain mesh height matches physics collision")
	check(absf(area.terrain_height(32,32)-area.terrain_height(88,32))>1.0,"non-flat elevation and canyon")
	# Hero traverses actual bridge using movement input and capsule physics.
	game.player.position=Vector3(75,area.ground_height(Vector3(75,0,64))+0.9,64)
	game.player.rotation.y=-PI/2
	game.player.velocity=Vector3.ZERO
	await physics_frame
	Input.action_press("move_forward")
	Input.action_press("sprint")
	for i in range(260):
		await physics_frame
	Input.action_release("move_forward")
	Input.action_release("sprint")
	check(game.player.position.x>95 and game.player.position.y>0.3,"actual sprint across the physical bridge")
	# No shortcut through the water outside the bridge.
	game.player.position=Vector3(77,area.ground_height(Vector3(77,0,52))+0.9,52)
	game.player.velocity=Vector3.ZERO
	game.player.rotation.y=-PI/2
	await physics_frame
	Input.action_press("move_forward")
	for i in range(135):
		await physics_frame
	Input.action_release("move_forward")
	check(game.player.position.x<82,"canyon collision prevents shortcut")
	# Uphill locomotion and dodge.
	game.player.position=area.at(Vector2i(8,15))+Vector3(0,0.90,0)
	game.player.velocity=Vector3.ZERO
	game.player.stamina=100
	game.player.rotation.y=-PI/2
	await physics_frame
	var start:Vector3=game.player.position
	game.action("dodge")
	check(game.player.is_evading() and game.player.stamina==78,"dodge consumes stamina and enters evade window")
	for i in range(20):
		await physics_frame
	check(game.player.position.distance_to(start)>1.3 and not game.player.is_evading() and not game.player.dodge(),"dodge moves capsule and cooldown prevents spam")
	# New foe wind-up and failure when player steps out of reach.
	var ram:ExpeditionWildMob=area.field_mobs[0]
	game.player.position=ram.position+Vector3(-1.5,0.35,0)
	ram.hot=true
	ram.timer=8.0
	ram.attack_cooldown=0
	ram.windup=-1
	await physics_frame
	var started_attack:=ram.windup>=0
	if not started_attack:
		check(not ram.update_motion(0.01,game.player,false) and ram.windup>=0,"ram attack telegraphs before damage")
	else:
		check(ram.telegraph.visible,"ram visible telegraph")
	game.player.position=Vector3(ram.position.x-7,ram.position.y,ram.position.z)
	check(not ram.update_motion(1.0,game.player,false) and ram.windup<0,"telegraphed strike misses hero out of reach")
	# Guide accepts quest, visit all landmarks and defeat visible miniboss.
	var guide:Dictionary=area.npcs.highland_guide
	game.player.position=guide.node.position+Vector3(-1.5,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="highland_guide","actual guide dialogue opens")
	game.action("high_accept")
	check(game.state.highland_quest==1,"accept via controller")
	game.hud.close_service()
	for id in ExpeditionHighlands.HIGH_SITES:
		game.player.position=area.at(ExpeditionHighlands.HIGH_SITES[id])+Vector3(0,0.9,0)
		await physics_frame
		await physics_frame
	check(game.state.highland_sites.size()==3,"all three landmarks register by location")
	var troll:ExpeditionWildMob=area.field_mobs.back()
	game.player.position=troll.position+Vector3(-1.8,0.0,0)
	face(game,troll.position)
	troll.health=1
	await physics_frame
	game.rng.seed=42
	for i in range(4):
		if not troll.live:
			break
		game.swing_wait=0
		game.free_swing()
	check(not troll.live and troll.respawn<0 and game.state.highland_boss,"actual miniboss kill is persistent")
	troll.update_motion(30,game.player,false)
	check(not troll.live,"miniboss cannot respawn")
	game.player.position=guide.node.position+Vector3(-1.5,0.9,0)
	await physics_frame
	game.action("interact")
	game.action("high_reward:ridge_mail")
	check(game.state.highland_reward=="ridge_mail" and game.state.quantity("ridge_mail")==1,"real choice of mountain reward")
	game.hud.close_service()
	var reloaded:=ExpeditionState.load_data(game.state.save_data())
	game.start(reloaded)
	await physics_frame
	area=game.dungeon
	check(not area.field_mobs.back().live,"boss remains defeated on new scene load")
	game.queue_free()
	await process_frame
	print("HIGHLAND TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
