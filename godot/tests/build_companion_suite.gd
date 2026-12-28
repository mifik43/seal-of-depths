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
	var tree:=ExpeditionBuildRules.TREES[0]
	check(not s.break_natural(tree),"resources cannot be harvested outside wilderness")
	s.travel("wilds")
	s.give("hatchet")
	s.give("pickaxe")
	check(s.break_natural(tree) and not s.break_natural(tree) and s.quantity("timber")==3,"natural object loot exactly once")
	var c:=Vector2i(40,17)
	check(not s.construct("wall",c),"cannot build without stone")
	s.break_natural(ExpeditionBuildRules.ROCKS[0])
	check(not s.construct("wall",Vector2i(2,2)),"cannot obstruct story camp")
	check(s.construct("wall",c) and s.quantity("stone_chunk")==0 and s.quantity("timber")==2,"construction consumes resources exactly")
	check(not s.construct("floor",c),"occupied cell rejected")
	var saved:=s.save_data()
	var loaded:=ExpeditionState.load_data(saved)
	check(loaded!=null and loaded.buildings[ExpeditionBuildRules.cell_key(c)]=="wall" and not loaded.break_natural(tree),"construction and harvested resources persist")
	check(loaded.demolish(c) and not loaded.demolish(c) and loaded.quantity("timber")==2,"demolition not repeatable, no resource duplication")
	var corrupt:Dictionary=saved.duplicate(true)
	corrupt.buildings["0,0"]="wall"
	check(ExpeditionState.load_data(corrupt)==null,"invalid construction cell rejected")
	corrupt=saved.duplicate(true)
	corrupt.world_destroyed["3,3"]=true
	check(ExpeditionState.load_data(corrupt)==null,"invalid destroyed object rejected")
	var old:=saved.duplicate(true)
	old.version=4
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	for k in ["world_destroyed","buildings","companions","ally_focus"]:
		old.erase(k)
	check(ExpeditionState.load_data(old)!=null,"v4 save migrates to v5")
	check(ExpeditionCompanion.infer("guardian",[0.25,0.5,0.2,0.9,1,1,1])=="guard","trained guardian detects threat")
	check(ExpeditionCompanion.infer("mystic",[0.25,0.5,0.2,0.9,1,1,1])=="heal","trained mystic selects healing")
	check(ExpeditionCompanion.infer("guardian",[1,0.7,0.1,1,1,0.1,1])=="attack","trained guardian attack in safe situation")
	check(ExpeditionCompanion.infer("mystic",[1,1,0.7,1,0,0,1])=="follow","trained mystic follows outside combat")
	# Companions are no longer granted for free. Hire both in the town.
	s.travel("frontier")
	s.gold=100
	check(s.ally_hire("guardian") and s.ally_hire("mystic"),"earned contracts for combat checks")
	s.travel("wilds")
	s.hp=10
	check(s.ally_action("mystic","heal") and s.hp==20 and s.ally_focus.mystic==42,"healing consumes finite focus")
	check(not s.ally_action("mystic","guard"),"model cannot execute illegal role action")
	s.ally_focus.mystic=0
	check(not s.ally_action("mystic","heal"),"empty focus prevents healing")
	s.restore()
	check(s.ally_focus.mystic==50,"camp restores companion focus")
	s.travel("dungeon")
	s.begin_fight("warden")
	s.enemy_hp.warden=2
	check(s.ally_action("guardian","attack") and s.enemy_hp.warden==1 and not s.gate_open(),"companion cannot skip boss victory")
	s.turn("retreat",1,1)

func run()->void:
	pure()
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Тест строителя","human","warrior")
	game.state.travel("frontier")
	game.state.gold=100
	check(game.state.ally_hire("guardian") and game.state.ally_hire("mystic"),"live companions hired through campaign state")
	game.state.travel("dungeon")
	game.start(game.state)
	await physics_frame
	check(game.allies.size()==2 and game.allies.guardian.visible and game.allies.mystic.visible,"two actual 3D companions in dungeon")
	game.action("party")
	check(game.panel_id=="party" and game.hud.service_open,"party UI opens")
	game.action("ally:guardian")
	check(not game.state.companions.guardian,"dismiss guardian")
	game.action("ally:guardian")
	check(game.state.companions.guardian,"recruit guardian again")
	game.hud.close_service()
	# The actual dungeon controller applies model assistance during D20 combat.
	game.player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.ENEMY_CELLS.skeleton)+Vector3(-1.5,0.9,0)
	game.allies.guardian.position=game.player.position+Vector3(0,0,1.0)
	game.allies.mystic.position=game.player.position+Vector3(0,0,-1.0)
	game.begin_fight("skeleton")
	game.state.hp=10
	game.assist_turn=1
	var before_focus:int=game.state.ally_focus.mystic
	game.companion_turn()
	check(game.state.hp>10 and game.state.ally_focus.mystic<before_focus,"live mystic assists in dungeon battle")
	game.state.turn("retreat",1,1)
	game.player.lock_controls(false)
	# Exercise real terrain, destructible geometry and save.
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var area:ExpeditionWilds=game.dungeon
	check(area.grid.region.size==Vector2i(61,43) and area.structures.size()>60,"expanded terrain with more than 60 destructible objects")
	game.state.give("hatchet")
	var tree:Vector2i=ExpeditionBuildRules.TREES[0]
	var key:=ExpeditionBuildRules.cell_key(tree)
	var pos:=ExpeditionDungeon.cell_position(tree)
	game.player.position=pos+Vector3(-1.6,0.9,0)
	face(game,pos)
	await physics_frame
	for i in range(5):
		if not area.structures.has(key):
			break
		game.swing_wait=0
		game.free_swing()
	check(not area.structures.has(key) and not area.grid.is_point_solid(tree) and game.state.quantity("timber")==3,"actual aimed strikes remove tree collision and yield timber")
	await physics_frame
	game.state.give("stone_chunk",6)
	game.state.give("timber",9)
	var c:=Vector2i(40,17)
	pos=ExpeditionDungeon.cell_position(c)
	game.player.position=pos+Vector3(-4.5,0.9,0)
	face(game,pos)
	await physics_frame
	game.action("build")
	check(game.panel_id=="build","building UI opens")
	game.action("blueprint:wall")
	check(game.build_mode=="wall" and not game.hud.service_open,"blueprint selected")
	game.action("interact")
	var build_key:=ExpeditionBuildRules.cell_key(c)
	check(game.state.buildings.has(build_key) and area.structures.has(build_key) and area.grid.is_point_solid(c),"actual construction creates solid collision and blocks navigation")
	game.action("cancel_build")
	check(game.build_mode=="","cancel placement")
	var reloaded:=ExpeditionState.load_data(game.state.save_data())
	game.start(reloaded)
	await physics_frame
	area=game.dungeon
	check(area.structures.has(build_key) and area.grid.is_point_solid(c) and not area.structures.has(key),"reloaded actual world applies destruction and construction")
	game.player.position=pos+Vector3(0,0.9,-1.7)
	face(game,pos)
	await physics_frame
	for i in range(8):
		if not area.structures.has(build_key):
			break
		game.swing_wait=0
		game.free_swing()
	check(not area.structures.has(build_key) and not game.state.buildings.has(build_key),"actual wall demolition updates state")
	game.state.give("timber",20)
	game.state.give("stone_chunk",20)
	game.state.give("wolf_pelt",5)
	var index:=0
	for kind in ["floor","fence","campfire","tent"]:
		var other:=Vector2i(44+index,18)
		index+=1
		check(game.state.construct(kind,other),"build "+kind)
		area.spawn_building(kind,other)
		check(area.grid.is_point_solid(other)==ExpeditionBuildRules.BLUEPRINTS[kind].solid,"collision matches "+kind)
	# Rest at a constructed campfire via the real controller.
	var fire:=Vector2i(46,18)
	game.player.position=ExpeditionDungeon.cell_position(fire)+Vector3(-1.5,0.9,0)
	await physics_frame
	game.action("interact")
	check(game.panel_id=="camp","constructed campfire opens rest dialog")
	game.state.hp=3
	game.action("rest")
	check(game.state.hp==game.state.stats().hp,"constructed camp restores HP")
	game.hud.close_service()
	# MLP decisions are used by live companion controller.
	var mob:ExpeditionWildMob=area.field_mobs[0]
	mob.hot=true
	mob.hero_engaged=true
	game.player.position=mob.position+Vector3(-1.75,0.45,0)
	game.allies.guardian.position=game.player.position+Vector3(0,0,1.1)
	game.allies.mystic.position=game.player.position+Vector3(0,0,-1.1)
	game.allies.mystic.action_clock=0
	game.allies.guardian.action_clock=0
	game.state.hp=10
	var focus:int=game.state.ally_focus.mystic
	await physics_frame
	game.update_companions(0.1,false)
	check(game.state.hp>10 and game.state.ally_focus.mystic<focus,"live mystic model heals threatened hero")
	# Touch joystick actual analog actions and release.
	var stick:ExpeditionMobileStick=game.hud.mobile_stick
	stick.apply_vector(Vector2(0.55,-0.75))
	check(Input.get_action_strength("move_right")>0.4 and Input.get_action_strength("move_forward")>0.6,"touch analog stick drives movement actions")
	stick.release()
	check(Input.get_action_strength("move_right")==0 and Input.get_action_strength("move_forward")==0,"touch release stops movement")
	# Verify actual mobile control tree at its logical landscape viewport.
	var mobile_hud:=ExpeditionHUD.new()
	root.add_child(mobile_hud)
	mobile_hud.build(true)
	mobile_hud.show_game()
	mobile_hud.refresh(game.state,{})
	await process_frame
	await process_frame
	var bottom_rect:Rect2=mobile_hud.bottom.get_global_rect()
	var stick_rect:Rect2=mobile_hud.touch_controls.get_global_rect()
	check(not bottom_rect.intersects(stick_rect),"mobile combat HUD and movement pad separated")
	check(mobile_hud.buttons.attack.get_global_rect().size.y>=60,"large mobile attack control")
	var touch:=InputEventScreenTouch.new()
	touch.index=23
	touch.pressed=true
	touch.position=mobile_hud.mobile_stick.size*Vector2(0.82,0.2)
	mobile_hud.mobile_stick._gui_input(touch)
	check(Input.get_action_strength("move_right")>0.2 and Input.get_action_strength("move_forward")>0.2,"mobile touch event drives analog movement")
	touch.pressed=false
	mobile_hud.mobile_stick._input(touch)
	check(Input.get_action_strength("move_right")==0,"mobile touch release outside pad clears movement")
	mobile_hud.queue_free()
	game.queue_free()
	await process_frame
	print("WORLD TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
