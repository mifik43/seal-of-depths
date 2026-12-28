extends Node3D
## Native Godot controller: scene graph, physics, independent RPG rules,
## real 3D actors, and Control UI. No HTML/JS gameplay in this prototype.
var state:ExpeditionState
var dungeon:ExpeditionDungeon
var player:ExpeditionPlayer
var hud:ExpeditionHUD
var sfx:ExpeditionSFX
var enemies:Dictionary={}
var rng:=RandomNumberGenerator.new()
var started:bool=false
var save_enabled:bool=true
var panel_id:String=""
var near_target:Dictionary={}
var last_notice:String=""
var update_clock:float=0.0
var fight_delay:float=0.0
var mobile:bool=false

func key_action(id:String,keys:Array)->void:
	if not InputMap.has_action(id):
		InputMap.add_action(id)
	for code in keys:
		var event:=InputEventKey.new()
		event.physical_keycode=code
		InputMap.action_add_event(id,event)

func configure_input()->void:
	key_action("move_forward",[KEY_W,KEY_UP])
	key_action("move_back",[KEY_S,KEY_DOWN])
	key_action("move_left",[KEY_A])
	key_action("move_right",[KEY_D])
	key_action("look_left",[KEY_LEFT])
	key_action("look_right",[KEY_RIGHT])
	key_action("sprint",[KEY_SHIFT])
	key_action("interact",[KEY_E,KEY_F])
	key_action("attack",[KEY_1])
	key_action("skill",[KEY_2])
	key_action("guard",[KEY_3])
	key_action("potion",[KEY_4])
	key_action("ether",[KEY_6])
	key_action("retreat",[KEY_5])
	key_action("inventory",[KEY_I])
	key_action("save",[KEY_F5])
	key_action("rest",[KEY_R])

func _ready()->void:
	configure_input()
	rng.randomize()
	mobile=OS.has_feature("mobile") or OS.has_feature("web_android") or OS.has_feature("web_ios") or DisplayServer.is_touchscreen_available()
	hud=ExpeditionHUD.new()
	add_child(hud)
	hud.build(mobile)
	hud.new_requested.connect(new_game)
	hud.resume_requested.connect(resume_game)
	hud.action_requested.connect(action)
	sfx=ExpeditionSFX.new()
	add_child(sfx)

func new_game(hero:String,race:String,school:String)->void:
	var next:=ExpeditionState.new()
	if next.new_hero(hero,race,school):
		start(next)
		persist_silent()

func resume_game()->void:
	var next:=ExpeditionSave.load_saved()
	if next==null:
		return
	start(next)
	hud.notify("Сохранение загружено. Ты вернулся к костру.")

func start(next:ExpeditionState)->void:
	if is_instance_valid(player):
		remove_child(player)
		player.queue_free()
	if is_instance_valid(dungeon):
		remove_child(dungeon)
		dungeon.queue_free()
	state=next
	enemies={}
	dungeon=ExpeditionDungeon.new()
	add_child(dungeon)
	dungeon.build()
	player=ExpeditionPlayer.new()
	add_child(player)
	player.build()
	player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.START)+Vector3(0,0.90,0)
	player.rotation.y=-PI/2
	player.mobile=mobile
	player.action_pressed.connect(action)
	player.set_visual_weapon(str(ExpeditionState.ITEMS[state.weapon].school))
	for id in ExpeditionState.ENEMIES:
		if int(state.enemy_hp[id])>0:
			var enemy:=ExpeditionEnemy.new()
			dungeon.add_child(enemy)
			enemy.setup(id,dungeon)
			enemies[id]=enemy
	if state.chest_opened:
		dungeon.animate_chest(false)
	dungeon.herbs_model.visible=not state.herbs_collected
	if state.gate_open():
		dungeon.open_gate(false)
	started=true
	fight_delay=1.5
	panel_id=""
	hud.show_game()
	player.lock_controls(false)
	hud.notify("Подойди к капитану и поговори: E. Клик по сцене — захват мыши, Esc — курсор.")
	update_target()
	hud.refresh(state,near_target)

func persist_silent()->void:
	if save_enabled and state!=null and state.active_enemy.is_empty():
		ExpeditionSave.save(state)

func visible_between(pos:Vector3)->bool:
	var origin:=player.global_position
	var target:=pos+Vector3(0,0.95,0)
	var query:=PhysicsRayQueryParameters3D.create(origin,target,1,[player.get_rid()])
	# Architectural walls occlude the target; the service's own collider
	# may be the ray's endpoint. Only hits well BEFORE the target block.
	var hit:Dictionary=player.get_world_3d().direct_space_state.intersect_ray(query)
	return hit.is_empty() or origin.distance_to(hit.position)>=origin.distance_to(target)-0.65

func update_target()->void:
	near_target={}
	if not started:
		return
	var best:=2.35
	for entry in dungeon.interactables:
		if entry.id=="herbs" and state.herbs_collected or entry.id=="chest" and state.chest_opened:
			continue
		var distance:=Vector2(player.position.x-entry.pos.x,player.position.z-entry.pos.z).length()
		if distance<best and visible_between(entry.pos):
			best=distance
			near_target=entry
	for id in enemies:
		if int(state.enemy_hp[id])<=0:
			continue
		var e:ExpeditionEnemy=enemies[id]
		var distance:=Vector2(player.position.x-e.position.x,player.position.z-e.position.z).length()
		if distance<best and e.can_see(player.global_position):
			best=distance
			near_target={"id":"enemy:"+id,"title":"Вступить в бой · "+ExpeditionState.ENEMIES[id].name,"pos":e.position}

func _physics_process(delta:float)->void:
	if not started:
		return
	fight_delay=maxf(0,fight_delay-delta)
	var paused:=hud.service_open or not state.active_enemy.is_empty() or state.won
	for id in enemies:
		if state.enemy_hp[id]<=0:
			continue
		var e:ExpeditionEnemy=enemies[id]
		if e.update_motion(delta,player,paused) and not paused and fight_delay<=0:
			begin_fight(id)
			break
	update_clock+=delta
	if update_clock>=0.15:
		update_clock=0
		if not paused:
			update_target()
		hud.refresh(state,near_target)

func begin_fight(id:String)->void:
	if state.begin_fight(id):
		player.lock_controls(true)
		near_target={}
		var e:ExpeditionEnemy=enemies[id]
		e.look_at(Vector3(player.global_position.x,e.global_position.y,player.global_position.z),Vector3.UP)
		var heading:=e.global_position-player.global_position
		if absf(heading.x)+absf(heading.z)>0.05:
			player.rotation.y=atan2(-heading.x,-heading.z)
			player.camera.rotation.x=0
		hud.notify("Начался бой. Результат зависит от D20, класса, оружия и защиты.")
		hud.refresh(state,near_target)

func combat_action(id:String)->void:
	var enemy_id:=state.active_enemy
	if enemy_id.is_empty() or fight_delay>0:
		return
	var e:ExpeditionEnemy=enemies[enemy_id]
	var result:=state.turn(id,rng.randi_range(1,20),rng.randi_range(1,20))
	if result.is_empty():
		hud.notify("Действие сейчас недоступно.")
		return
	fight_delay=0.39
	hud.notify(result.text)
	if id in ["attack","skill"]:
		player.strike(id=="skill")
		sfx.play("hit" if result.get("hero_hit",0)>0 else "swing")
	elif id=="guard":
		sfx.play("guard")
	if result.get("enemy_hit",0)>0:
		e.attack()
	if result.get("victory",false):
		e.defeated()
		sfx.play("loot")
		if state.gate_open():
			dungeon.open_gate(true)
		player.lock_controls(false)
		persist_silent()
	elif result.get("defeat",false):
		e.reset_position()
		player.position=ExpeditionDungeon.cell_position(ExpeditionDungeon.START)+Vector3(0,0.90,0)
		player.rotation.y=-PI/2
		player.lock_controls(false)
		fight_delay=1.8
		persist_silent()
	elif result.get("retreat",false):
		player.lock_controls(false)
		fight_delay=2.2
		persist_silent()
	hud.refresh(state,near_target)

func outside_use(id:String)->bool:
	var t:=state.stats()
	if id=="potion" and state.hp<t.hp and state.take("potion"):
		state.hp=mini(t.hp,state.hp+30)
		return true
	if id=="ether" and state.mp<t.mp and state.take("ether"):
		state.mp=mini(t.mp,state.mp+18)
		return true
	return false

func action(id:String)->void:
	if not started:
		return
	if id=="sound":
		sfx.enabled=not sfx.enabled
		hud.sound_button.text="Звук" if sfx.enabled else "Без звука"
		return
	if id=="close":
		panel_id=""
		player.lock_controls(not state.active_enemy.is_empty() or state.won)
		return
	if not state.active_enemy.is_empty():
		combat_action(id)
		return
	if state.won and id!="inventory":
		return
	if id=="inventory":
		open_panel("inventory")
		return
	if id=="save":
		if ExpeditionSave.save(state):
			hud.notify("Сохранено. При загрузке герой начнёт у костра.")
		else:
			hud.notify("Сохранение недоступно.")
		return
	if id in ["potion","ether"] and not hud.service_open:
		if outside_use(id):
			persist_silent()
			hud.notify("Припас использован.")
		hud.refresh(state,near_target)
		return
	if id=="interact" and not hud.service_open:
		update_target()
		if near_target.is_empty():
			hud.notify("Подойди ближе к месту взаимодействия.")
			return
		var target:=str(near_target.id)
		if target.begins_with("enemy:"):
			begin_fight(target.trim_prefix("enemy:"))
		elif target=="chest":
			if state.open_chest():
				dungeon.animate_chest()
				hud.notify("Сундук открыт: +20 золота, осколок, 3 руды и зелье.")
				sfx.play("loot")
				persist_silent()
		elif target=="herbs":
			if state.harvest():
				dungeon.herbs_model.hide()
				hud.notify("Собрано три лунные травы.")
				persist_silent()
		elif target=="gate":
			hud.notify("Врата открыты. Иди к печати." if state.gate_open() else "Победи стража печати, прежде чем пройти.")
		elif target=="exit":
			if state.finish():
				persist_silent()
				open_panel("finish")
			else:
				hud.notify("Печать защищена стражем.")
		else:
			open_panel(target)
		hud.refresh(state,near_target)
	elif id=="rest" and (panel_id=="camp" or near_target.get("id","")=="camp"):
		state.restore()
		hud.notify("Костёр восстановил здоровье и ману.")
		sfx.play("rune")
		persist_silent()
	elif hud.service_open:
		handle_service(id)
	hud.refresh(state,near_target)

func handle_service(id:String)->void:
	var ok:=false
	if id=="accept" and panel_id=="guide":
		ok=state.accept_quest()
	elif id=="claim" and panel_id=="guide":
		ok=state.claim_quest()
	elif id.begins_with("buy:") and panel_id=="merchant":
		ok=state.buy(id.trim_prefix("buy:"))
	elif id.begins_with("sell:") and panel_id=="merchant":
		ok=state.sell(id.trim_prefix("sell:"))
	elif id.begins_with("craft:") and panel_id=="altar":
		ok=state.craft(id.trim_prefix("craft:"))
	elif id.begins_with("equip:") and panel_id=="inventory":
		ok=state.equip(id.trim_prefix("equip:"))
		if ok:
			player.set_visual_weapon(str(ExpeditionState.ITEMS[state.weapon].school))
	elif id.begins_with("train:") and panel_id=="inventory":
		ok=state.train(id.trim_prefix("train:"))
	elif id.begins_with("use:") and panel_id=="inventory":
		ok=outside_use(id.trim_prefix("use:"))
	if ok:
		sfx.play("loot")
		persist_silent()
	hud.notify("Действие выполнено." if ok else "Недостаточно ресурсов или действие недоступно.")
	open_panel(panel_id)

func open_panel(id:String)->void:
	panel_id=id
	player.lock_controls(true)
	match id:
		"guide":
			hud.clear_service("Радан · капитан")
			hud.add_text("«В катакомбах проснулся страж. Найди древний осколок, победи стража и возвращайся. Тогда дорога в глубины станет свободной».")
			if state.quest==0:
				hud.add_action("Принять поручение","accept")
			elif state.quest_ready():
				hud.add_text("Ты выполнил поручение. Награда: 25 золота, 35 опыта и два зелья.")
				hud.add_action("Забрать награду","claim")
			elif state.quest==2:
				hud.add_text("«Город будет помнить тебя, путник». Поручение завершено.")
			else:
				hud.add_text("Сундук: "+("открыт" if state.chest_opened else "не найден")+" · Страж: "+("повержен" if state.gate_open() else "жив"))
		"merchant":
			hud.clear_service("Мира · торговая площадь")
			hud.add_text("Золото: "+str(state.gold)+" ◉")
			for id_item in ExpeditionState.SHOP:
				var item:Dictionary=ExpeditionState.ITEMS[id_item]
				hud.add_row(item.name,item.desc+" · в сумке "+str(state.quantity(id_item)),"Купить "+str(item.price)+" ◉","buy:"+id_item,state.gold<int(item.price) or state.quantity(id_item)>=99)
			hud.add_text("Продажа",20)
			for id_item in state.inventory:
				var item:Dictionary=ExpeditionState.ITEMS[id_item]
				if int(item.sell)>0:
					hud.add_row(item.name,"×"+str(state.quantity(id_item)),"Продать "+str(item.sell)+" ◉","sell:"+id_item,id_item in [state.weapon,state.armor] and state.quantity(id_item)==1)
		"altar":
			hud.clear_service("Алтарь ремесла")
			hud.add_text("Сочетай найденные материалы, чтобы получить снаряжение и припасы.")
			for id_item in ExpeditionState.RECIPES:
				var recipe:Dictionary=ExpeditionState.RECIPES[id_item]
				var req:PackedStringArray=[]
				var ready:=true
				for key in recipe.need:
					req.append(ExpeditionState.ITEMS[key].name+" "+str(state.quantity(key))+"/"+str(recipe.need[key]))
					if state.quantity(key)<int(recipe.need[key]):
						ready=false
				hud.add_row(ExpeditionState.ITEMS[id_item].name+" ×"+str(recipe.count)," · ".join(req),"Создать","craft:"+id_item,not ready)
		"camp":
			hud.clear_service("Костёр путника")
			hud.add_text("Тепло костра восстанавливает силы. Здесь безопасно.")
			hud.add_action("Отдохнуть и сохраниться","rest")
			hud.add_action("Сохранить поход","save")
		"inventory":
			hud.clear_service("Рюкзак и развитие")
			hud.add_text("Надето: "+ExpeditionState.ITEMS[state.weapon].name+" · "+(ExpeditionState.ITEMS[state.armor].name if not state.armor.is_empty() else "Без доспеха"))
			hud.add_text("Очки развития: "+str(state.points))
			for k in ["hp","mp","atk","def"]:
				hud.add_action("Улучшить "+{"hp":"здоровье","mp":"ману","atk":"атаку","def":"защиту"}[k],"train:"+k,state.points<=0)
			for id_item in state.inventory:
				var item:Dictionary=ExpeditionState.ITEMS[id_item]
				var can_equip:bool=item.type in ["weapon","armor"]
				var can_use:bool=id_item in ["potion","ether"]
				hud.add_row(item.name+" ×"+str(state.quantity(id_item)),item.desc+(" · Надето" if id_item in [state.weapon,state.armor] else ""),"Экипировать" if can_equip else "Использовать" if can_use else "Материал","equip:"+id_item if can_equip else "use:"+id_item,not can_equip and not can_use)
		"finish":
			hud.clear_service("Печать разрушена!")
			hud.add_text("Ты прошёл первый настоящий 3D-поход на Godot. Уровень "+str(state.level)+", золото "+str(state.gold)+" ◉. Это вертикальный срез новой версии, далее перенесём города, профессии и онлайн.")
			hud.add_action("Открыть рюкзак","inventory")
		_:
			hud.close_service()
