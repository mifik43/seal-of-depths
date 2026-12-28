extends SceneTree

var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: "+what)
func _initialize()->void:call_deferred("run")

func pure()->void:
	var s:=ExpeditionState.new()
	check(s.new_hero("Лучник","human","ranger") and s.class_id=="ranger" and s.weapon=="shortbow" and s.has_bow(),"new ranger starts with real bow, existing class ID")
	check(s.weapon_visual()=="bow" and s.bow_reach()==8.0 and s.bow_reach(true)==10.0,"bow visual and ranger range")
	var saved:=s.save_data()
	check(ExpeditionState.load_data(saved)!=null,"new archer save roundtrip")
	var legacy:=saved.duplicate(true)
	legacy.weapon="dagger"
	legacy.inventory.erase("shortbow")
	legacy.inventory.dagger=1
	var older:=ExpeditionState.load_data(legacy)
	check(older!=null and older.weapon=="dagger" and older.skill_name()=="Точный выпад" and not older.has_bow(),"old ranger keeps dagger and no phantom arrows")
	check(older.buy("shortbow") and older.equip("shortbow"),"existing ranger can buy and equip starter bow")
	check(s.begin_fight("warden"),"classic boss combat")
	var hp:=s.hp
	var mp:=s.mp
	s.set_combat_space(9.0,true)
	check(not s.bow_attack_ready() and s.bow_attack_ready(true),"precise shot can reach farther than normal shot")
	check(s.turn("attack",20,20).is_empty() and s.round_number==0 and s.hp==hp and s.mp==mp,"out-of-range shot cannot mutate turn")
	s.set_combat_space(6.5,false)
	check(s.turn("skill",20,20).is_empty() and s.round_number==0 and s.mp==mp,"blocked shot spends no mana or round")
	s.set_combat_space(6.5,true)
	var far:=s.combat_preview("attack")
	var precise:=s.combat_preview("skill")
	check(precise.bonus==far.bonus+2 and precise.school=="pierce","ranger precise shot accuracy and physical damage")
	var opening:=s.turn("skill",15,20)
	check(not opening.is_empty() and opening.hero_hit>0 and opening.enemy_hit==0 and opening.enemy_advance>0 and s.hp==hp and s.mp==mp-5,"ranged attacker hits, enemy must approach instead of melee counter")
	s.set_combat_space(1.7,true)
	check(s.combat_preview("attack").damage<far.damage,"close combat reduces bow damage")
	var close:=s.turn("attack",1,20)
	check(close.hero_hit==0 and close.enemy_hit>0 and s.hp<hp,"at melee distance, enemy really counters bow")
	s.turn("retreat",1,1)
	check(s.give("timber",4) and s.give("ore",2) and s.craft("longbow") and s.equip("longbow") and s.bow_reach()==10.0,"crafted better bow uses game economy and increases range")
	check(not s.sell("longbow"),"last equipped bow protected")
	check(s.travel("wilds"),"open world available")
	s.restore()
	mp=s.mp
	check(s.field_damage("wolf",true,20,20.0)==0 and s.mp==mp,"field range rejection does not spend mana")
	var out:=s.field_damage("wolf",false,15,7.0)
	check(out>s.field_damage("wolf",false,15,1.7),"field bow close penalty")
	check(s.field_damage("wolf",true,15,7.0)>0 and s.mp==mp-5,"ranged field precise shot spends mana once")
	check(s.field_spell(0).id=="arrow" and s.field_spell(0).kind=="slow" and s.field_spell(1).kind=="evade","existing ranger spell IDs preserve old saves")
	check(ExpeditionState.load_data(s.save_data())!=null,"upgraded bow roundtrips without transient distance")

func face(game:Node3D,point:Vector3)->void:
	var dir:Vector3=point-game.player.camera.global_position
	game.player.rotation.y=atan2(-dir.x,-dir.z)
	game.player.camera.rotation.x=atan2(dir.y,Vector2(dir.x,dir.z).length())

func wall_between(game:Node3D,target:Vector3)->StaticBody3D:
	var center:Vector3=(game.player.global_position+target)*.5
	return MeshFactory.solid_box(game.dungeon,Vector3(1.2,3.8,1.2),center+Vector3.UP*.3,MeshFactory.material(Color("#5b635e")))

func frames(count:int=3)->void:
	for i in range(count):await physics_frame

func run()->void:
	pure()
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Лучник сцены","human","ranger")
	game.set_physics_process(false)
	game.player.set_physics_process(false)
	await frames()
	check(game.player.visual_school=="bow" and game.player.weapon_pivot.has_node("ArcherBow") and game.player.bow_strings.size()==2,"actual camera has articulated bow and string")
	check(is_instance_valid(game.player.bow_arrow) and game.player.bow_arrow.get_child_count()>2,"nocked arrow is real mesh")
	var boss:ExpeditionEnemy=game.enemies.warden
	game.player.position=Vector3(5,0.9,8)
	boss.position=Vector3(12,1.125,8)
	face(game,boss.position)
	await frames()
	check(game.bow_targetable(boss,8.0),"actual clear aim at distance in dungeon room")
	var wall:=wall_between(game,boss.position)
	await frames()
	check(not game.bow_clear(boss) and not game.bow_targetable(boss,8.0,true),"solid wall blocks arrow even with lock")
	game.swing_wait=0.0
	game.fight_delay=0.0
	game.locked_enemy="warden"
	game.action("attack")
	check(game.state.active_enemy.is_empty() and game.state.enemy_hp.warden==ExpeditionState.ENEMIES.warden.hp,"blocked world click cannot start combat or damage enemy")
	wall.queue_free()
	await frames()
	game.locked_enemy=""
	game.action("target_lock")
	check(game.locked_enemy=="warden","desktop Tab / mobile lock works in classic map")
	game.hud.update_field_bar(game.state,game.field_cooldowns,null,null,game.locked_enemy)
	check(game.hud.field_bar.visible and game.hud.field_target.text=="Сменить цель","target lock reachable in classic HUD")
	game.swing_wait=0
	game.fight_delay=0
	game.fight_delay=0
	var old_hp:int=game.state.hp
	game.action("attack")
	check(game.state.active_enemy=="warden" and game.state.combat_distance>6.0 and game.turn_advance>0 and game.state.hp==old_hp,"ranged click starts actual classic battle from seven metres without instant counter")
	check(game.dungeon.find_child("FlyingArrow*",true,false)!=null,"real projectile spawned")
	var old_pos:=boss.position
	for i in range(52):
		await physics_frame
		game.advance_turn_enemy(1.0/60)
	check(boss.position.distance_to(old_pos)>2.0 and game.state.combat_distance<5.0,"enemy physically approaches through the live room")
	game.fight_delay=0
	game.action("retreat")
	check(game.state.active_enemy.is_empty(),"classic retreat available")
	game.state.travel("wilds")
	game.start(game.state)
	game.set_physics_process(false)
	game.player.set_physics_process(false)
	await frames()
	var area:ExpeditionWilds=game.dungeon
	var mob:ExpeditionWildMob=area.field_mobs[0]
	# Find an actual unobstructed field shot around a concrete mob. The test
	# does not replace the field's terrain collision or line-of-sight logic.
	var found:=false
	for i in range(12):
		var angle:=TAU*float(i)/12
		var p:=mob.position+Vector3(cos(angle)*6.0,0,sin(angle)*6.0)
		var cell:=ExpeditionDungeon.world_cell(p)
		if not area.grid.is_in_boundsv(cell) or area.grid.is_point_solid(cell):continue
		p.y=area.ground_height(p)+.9
		game.player.position=p
		face(game,mob.position)
		await frames(2)
		if game.bow_targetable(mob,8.0,true):
			found=true
			break
	check(found,"actual field terrain permits a six-metre visible shot")
	if not found:
		game.queue_free()
		quit(1)
		return
	game.locked_mob=mob
	var mana:int=game.state.mp
	game.rng.seed=1234
	var before:int=mob.health
	game.swing_wait=0
	game.fight_delay=0
	game.action("attack")
	check(mob.health<before and mob.hero_engaged and game.state.mp==mana,"field bow shoots on lock from beyond melee range, no MP cost")
	check(game.dungeon.find_child("FlyingArrow*",true,false)!=null,"field basic shot spawns physical arrow effect")
	game.state.restore()
	game.field_cooldowns.clear()
	game.swing_wait=0.0
	mana=game.state.mp
	game.rng.seed=1234
	check(game.field_cast(0) and game.state.mp==mana-7 and mob.slow_timer>0 and game.field_cooldowns.has("arrow"),"ranger controlling arrow slows real foe and consumes mana/cooldown")
	check(not game.field_cast(0),"field shot cooldown rejects repeated action")
	var defender:ExpeditionWildMob=mob
	if not defender.live:
		# Keep testing against a live synthetic field target without granting
		# rewards or modifying production saves.
		defender.live=true
		defender.health=int(ExpeditionState.FIELD_MOBS[defender.kind].hp)
		defender.collision_layer=4
	game.field_cooldowns.clear()
	game.swing_wait=0.0
	game.state.restore()
	mana=game.state.mp
	wall=wall_between(game,defender.position)
	await frames()
	check(not game.field_cast(0) and game.state.mp==mana,"field skill cannot shoot through solid wall")
	wall.queue_free()
	await frames()
	game.state.give("dagger")
	game.open_panel("inventory")
	game.action("equip:dagger")
	game.hud.close_service()
	check(not game.state.has_bow() and game.player.visual_school=="pierce" and not game.player.weapon_pivot.has_node("ArcherBow"),"actual inventory equip switches to melee mesh")
	mana=game.state.mp
	check(not game.field_cast(0) and game.state.mp==mana,"bow-specific ability disabled for unequipped bow")
	game.queue_free()
	await process_frame
	print("Archery checks: ",checks," failures: ",failures)
	quit(failures)
