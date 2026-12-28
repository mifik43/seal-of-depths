extends Node3D
## Visual client for the independent, local-only network sandbox.
var peer:WebSocketPeer
var own_id:int=-1
var avatars:Dictionary={}
var avatar_parts:Dictionary={}
var position_targets:Dictionary={}
var camera:Camera3D
var status:Label
var lobby:PanelContainer
var name_field:LineEdit
var room_field:LineEdit
var connect_button:Button
var send_clock:float=0
var yaw:float=0
var joined:bool=false
var opened:bool=false
var closed:bool=false
var root:Control
var role_field:OptionButton
var adventure:Dictionary={}
var my_hero:Dictionary={}
var monster_models:Dictionary={}
var monster_parts:Dictionary={}
var monster_labels:Dictionary={}
var combat_panel:PanelContainer
var hero_status:Label
var quest_status:Label
var event_status:Label
var action_buttons:Dictionary={}
var last_notice:String=""
var last_epoch:int=-1
var weapon:Node3D
var touch_move:Vector2=Vector2.ZERO
var touch_index:int=-1

func _ready()->void:
	build_map()
	camera=Camera3D.new()
	camera.position=Vector3(8,1.55,20)
	camera.current=true
	camera.far=80
	add_child(camera)
	build_ui()
	build_encounters()
	weapon=MeshFactory.sword(camera,Vector3(0.47,-0.43,-0.76))
	weapon.rotation=Vector3(-0.25,0,-0.45)

func build_map()->void:
	var ground:=MeshFactory.material(Color("#9b9d87"),0.94,0,preload("res://assets/material-paving-v1.webp"),Vector3(13,11,1))
	var wall:=MeshFactory.material(Color("#96918c"),0.94,0,preload("res://assets/material-stone-v1.webp"))
	MeshFactory.solid_box(self,Vector3(52,0.4,44),Vector3(24,-0.2,20),ground)
	for y in range(ExpeditionNetworkRules.SIZE.y):
		for x in range(ExpeditionNetworkRules.SIZE.x):
			if ExpeditionNetworkRules.MAP[y][x]=="#":
				MeshFactory.solid_box(self,Vector3(4,3.8,4),Vector3(x*4.0,1.9,y*4.0),wall)
	var e:=Environment.new()
	e.background_mode=Environment.BG_COLOR
	e.background_color=Color("#7e9cad")
	e.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color=Color("#dce7e9")
	e.ambient_light_energy=0.8
	var we:=WorldEnvironment.new()
	we.environment=e
	add_child(we)
	var sun:=DirectionalLight3D.new()
	sun.rotation_degrees=Vector3(-50,30,0)
	sun.shadow_enabled=true
	sun.light_energy=1.2
	add_child(sun)

func build_encounters()->void:
	for id in ExpeditionParty.ENCOUNTERS:
		var e:Dictionary=ExpeditionParty.ENCOUNTERS[id]
		var n:=MeshFactory.pivot(self,Vector3(e.cell.x,0,e.cell.y))
		monster_models[id]=n
		if id=="lurker":
			MeshFactory.sphere(n,0.65,Vector3(0,0.48,0),MeshFactory.material(Color("#536b57")),Vector3(1.0,0.8,1.3))
		else:
			monster_parts[id]=MeshFactory.humanoid(n,"boss" if id=="overseer" else "skeleton",Color("#98746a"))
		var l:=Label3D.new()
		l.text=e.name
		l.position.y=2.6
		l.billboard=BaseMaterial3D.BILLBOARD_ENABLED
		l.font_size=42
		l.pixel_size=0.006
		n.add_child(l)
		monster_labels[id]=l
	for entry in [[ExpeditionParty.CAMP,"Костёр · поручение"],[ExpeditionParty.SHRINE,"Печать · награда"]]:
		var pos:Vector2=entry[0]
		var n:=MeshFactory.pivot(self,Vector3(pos.x,0,pos.y))
		MeshFactory.cylinder(n,0.55,0.70,0.45,Vector3(0,0.22,0),MeshFactory.material(Color("#817463")))
		MeshFactory.sphere(n,0.23,Vector3(0,0.72,0),MeshFactory.glow(Color("#dca96b"),1.5))
		var l:=Label3D.new()
		l.text=entry[1]
		l.position.y=1.6
		l.billboard=BaseMaterial3D.BILLBOARD_ENABLED
		l.font_size=40
		l.pixel_size=0.006
		n.add_child(l)

func ui_button(caption:String,callback:Callable)->Button:
	var b:=Button.new()
	b.text=caption
	b.custom_minimum_size=Vector2(0,43)
	b.pressed.connect(callback)
	return b

func build_ui()->void:
	var layer:=CanvasLayer.new()
	add_child(layer)
	root=Control.new()
	root.mouse_filter=Control.MOUSE_FILTER_IGNORE
	layer.add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var bar:=PanelContainer.new()
	root.add_child(bar)
	bar.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	bar.offset_left=14
	bar.offset_top=10
	bar.offset_right=-14
	bar.offset_bottom=64
	var row:=HBoxContainer.new()
	bar.add_child(row)
	status=Label.new()
	status.text="Совместный поход · локальный сервер, отдельные герои"
	status.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	row.add_child(status)
	row.add_child(ui_button("В меню",func():get_tree().change_scene_to_file("res://scenes/expedition.tscn")))
	lobby=PanelContainer.new()
	root.add_child(lobby)
	lobby.set_anchors_preset(Control.PRESET_CENTER)
	lobby.offset_left=-290
	lobby.offset_right=290
	lobby.offset_top=-180
	lobby.offset_bottom=180
	var column:=VBoxContainer.new()
	column.add_theme_constant_override("separation",10)
	lobby.add_child(column)
	var title:=Label.new()
	title.text="СОВМЕСТНЫЙ ПОХОД · до 4 игроков"
	title.add_theme_font_size_override("font_size",22)
	column.add_child(title)
	var info:=Label.new()
	info.text="Сначала запусти локальный Godot-сервер (см. README).\nОткрой два окна игры, введи одинаковый код комнаты.\nВыбери класс, прими поручение у костра и очисти руины.\nСервер рассчитывает движение, бой, опыт и награды."
	info.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	column.add_child(info)
	name_field=LineEdit.new()
	name_field.text="Странник"
	name_field.max_length=24
	column.add_child(name_field)
	room_field=LineEdit.new()
	room_field.text="GUILD"
	room_field.max_length=12
	column.add_child(room_field)
	role_field=OptionButton.new()
	for id in ExpeditionParty.ROLES:
		role_field.add_item(ExpeditionParty.ROLES[id].name)
		role_field.set_item_metadata(role_field.item_count-1,id)
	column.add_child(role_field)
	connect_button=ui_button("Войти в комнату (localhost:9080)",connect_local)
	column.add_child(connect_button)
	combat_panel=PanelContainer.new()
	root.add_child(combat_panel)
	combat_panel.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	combat_panel.offset_left=-575
	combat_panel.offset_right=575
	combat_panel.offset_top=-214
	combat_panel.offset_bottom=-12
	var stack:=VBoxContainer.new()
	combat_panel.add_child(stack)
	hero_status=Label.new()
	quest_status=Label.new()
	event_status=Label.new()
	event_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(hero_status)
	stack.add_child(quest_status)
	stack.add_child(event_status)
	var actions:=HBoxContainer.new()
	stack.add_child(actions)
	for pair in [["quest","Поручение"],["engage","E · Бой"],["attack","1 · Атака"],["skill","2 · Навык"],["guard","3 · Щит"],["potion","4 · Зелье"],["retreat","5 · Отход"],["rest","Отдых"],["revive","Воскреснуть"],["claim","Награда"]]:
		var id:String=pair[0]
		var b:=ui_button(pair[1],func():send_action(id))
		b.focus_mode=Control.FOCUS_NONE
		actions.add_child(b)
		action_buttons[id]=b
	if DisplayServer.is_touchscreen_available() or OS.has_feature("mobile") or OS.has_feature("web_android") or OS.has_feature("web_ios"):
		var move_row:=HBoxContainer.new()
		stack.add_child(move_row)
		for pair in [["←",Vector2.LEFT],["↑",Vector2.UP],["↓",Vector2.DOWN],["→",Vector2.RIGHT]]:
			var direction:Vector2=pair[1]
			var b:=ui_button(pair[0],func():pass)
			b.button_down.connect(func():touch_move=direction)
			b.button_up.connect(func():touch_move=Vector2.ZERO)
			move_row.add_child(b)
	combat_panel.hide()

func connect_local()->void:
	var room:=room_field.text.strip_edges().to_upper()
	if not ExpeditionNetworkRules.room_code(room) or not ExpeditionNetworkRules.hero_name(name_field.text.strip_edges()):
		status.text="Код: 3–12 латинских букв/цифр. Имя: до 24 символов."
		return
	if is_instance_valid(peer) and peer.get_ready_state()!=WebSocketPeer.STATE_CLOSED:
		peer.close()
	peer=WebSocketPeer.new()
	own_id=-1
	joined=false
	adventure={}
	my_hero={}
	opened=false
	closed=false
	if peer.connect_to_url("ws://127.0.0.1:9080")!=OK:
		status.text="Не удалось начать соединение."
		return
	connect_button.disabled=true
	status.text="Подключение..."

func _unhandled_input(event:InputEvent)->void:
	if not joined:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_E:send_action("engage")
			KEY_1:send_action("attack")
			KEY_2:send_action("skill")
			KEY_3:send_action("guard")
			KEY_4:send_action("potion")
			KEY_5:send_action("retreat")
	if event is InputEventScreenTouch:
		if event.pressed and event.position.y<get_viewport().get_visible_rect().size.y*0.65:
			touch_index=event.index
		elif not event.pressed and event.index==touch_index:
			touch_index=-1
	elif event is InputEventScreenDrag and event.index==touch_index:
		yaw-=event.relative.x*0.003
		camera.rotation.y=yaw
		camera.rotation.x=clampf(camera.rotation.x-event.relative.y*0.003,-1.15,1.15)
	if event.is_action_pressed("ui_cancel"):
		Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
	elif event is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
		yaw-=event.relative.x*0.0026
		camera.rotation.y=yaw
		camera.rotation.x=clampf(camera.rotation.x-event.relative.y*0.0026,-1.15,1.15)

func _process(delta:float)->void:
	if peer==null:
		return
	peer.poll()
	if peer.get_ready_state()==WebSocketPeer.STATE_CLOSED:
		if not closed:
			closed=true
			joined=false
			connect_button.disabled=false
			lobby.show()
			combat_panel.hide()
			Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
			status.text="Соединение закрыто. Проверь локальный сервер."
			for node in avatars.values():
				node.queue_free()
			avatars.clear()
			avatar_parts.clear()
			position_targets.clear()
		return
	if peer.get_ready_state()!=WebSocketPeer.STATE_OPEN:
		return
	if not opened:
		opened=true
		peer.send_text(JSON.stringify({"type":"join","version":ExpeditionNetworkRules.VERSION,"room":room_field.text.strip_edges().to_upper(),"name":name_field.text.strip_edges(),"role":str(role_field.get_selected_metadata())}))
	while peer.get_available_packet_count()>0:
		var raw:=peer.get_packet()
		if raw.size()>8192:
			peer.close()
			return
		var msg:Variant=JSON.parse_string(raw.get_string_from_utf8())
		if typeof(msg)!=TYPE_DICTIONARY:
			continue
		if msg.get("type")=="welcome":
			own_id=int(msg.id)
			joined=true
			lobby.hide()
			combat_panel.show()
		elif msg.get("type")=="notice":
			last_notice=str(msg.get("text",""))
		elif msg.get("type")=="snapshot" and joined and typeof(msg.get("players"))==TYPE_ARRAY:
			snapshot(msg.players)
			if typeof(msg.get("adventure"))==TYPE_DICTIONARY:
				update_adventure(msg.adventure)
	if not joined:
		return
	send_clock+=delta
	if send_clock>=0.1:
		send_clock=0
		var local:=Vector2(float(Input.is_physical_key_pressed(KEY_D))-float(Input.is_physical_key_pressed(KEY_A)),float(Input.is_physical_key_pressed(KEY_S))-float(Input.is_physical_key_pressed(KEY_W)))
		local=(local+touch_move).limit_length()
		var transformed:=Basis(Vector3.UP,yaw)*Vector3(local.x,0,local.y)
		# Server accepts only discrete axes and normalizes diagonal speed.
		peer.send_text(JSON.stringify({"type":"input","x":roundi(transformed.x),"z":roundi(transformed.z)}))
	for id in position_targets:
		var target:Vector3=position_targets[id]
		if id==own_id:
			camera.position=camera.position.lerp(target+Vector3(0,1.55,0),minf(delta*15,1))
		elif avatars.has(id):
			var node:Node3D=avatars[id]
			var movement:=target-node.position
			if movement.length()>0.05:
				node.look_at(node.position+Vector3(movement.x,0,movement.z),Vector3.UP)
				MeshFactory.walk_pose(avatar_parts[id],float(Time.get_ticks_msec())*0.008)
			else:
				MeshFactory.walk_pose(avatar_parts[id],0,0)
			node.position=node.position.lerp(target,minf(delta*12,1))

func snapshot(roster:Array)->void:
	var present:Array=[]
	for player in roster:
		if typeof(player)!=TYPE_DICTIONARY or not ExpeditionNetworkRules.hero_name(player.get("name")):
			continue
		var id:=int(player.id)
		present.append(id)
		var pos:=Vector3(float(player.x),0,float(player.z))
		position_targets[id]=pos
		if id==own_id:
			continue
		if not avatars.has(id):
			var n:=MeshFactory.pivot(self,pos)
			avatar_parts[id]=MeshFactory.humanoid(n,"npc",Color("#637f98"))
			var label:=Label3D.new()
			label.text=player.name
			label.position.y=2.2
			label.billboard=BaseMaterial3D.BILLBOARD_ENABLED
			label.font_size=42
			label.pixel_size=0.006
			n.add_child(label)
			avatars[id]=n
	for id in position_targets.keys():
		if not id in present:
			position_targets.erase(id)
			if avatars.has(id):
				avatars[id].queue_free()
				avatars.erase(id)
				avatar_parts.erase(id)
	status.text="Комната "+room_field.text.to_upper()+" · игроков "+str(present.size())+"/4 · WASD, мышь, Esc · сервер управляет боем и перемещением"

func local_pos()->Vector2:
	if not position_targets.has(own_id):
		return Vector2(-100,-100)
	var v:Vector3=position_targets[own_id]
	return Vector2(v.x,v.z)

func nearest_monster()->String:
	var best:float=3.0
	var id_value:String=""
	for id in ExpeditionParty.ENCOUNTERS:
		if int(adventure.get("monsters",{}).get(id,0))<=0:
			continue
		var distance:=local_pos().distance_to(ExpeditionParty.ENCOUNTERS[id].cell)
		if distance<best:
			best=distance
			id_value=id
	return id_value

func send_action(id:String)->void:
	if not joined or peer.get_ready_state()!=WebSocketPeer.STATE_OPEN:
		return
	last_notice=""
	var target:=nearest_monster() if id=="engage" else ""
	if id=="engage" and target=="":
		last_notice="Подойди к живому противнику."
		return
	peer.send_text(JSON.stringify({"type":"action","action":id,"target":target,"epoch":int(adventure.get("epoch",-1))}))

func update_adventure(data:Dictionary)->void:
	var old:=adventure
	adventure=data
	var my_turn:=int(data.get("turn",-1))==own_id and str(data.get("combat",""))!=""
	for hero in data.get("heroes",[]):
		if int(hero.id)==own_id:
			my_hero=hero
	if my_hero.is_empty():
		return
	for id in monster_models:
		var current:int=int(data.monsters.get(id,0))
		var e:Dictionary=ExpeditionParty.ENCOUNTERS[id]
		monster_models[id].visible=current>0
		monster_labels[id].text=str(e.name)+" · "+str(current)+"/"+str(e.hp)
		if monster_parts.has(id) and current>0:
			MeshFactory.joint(monster_parts[id],"head",sin(float(Time.get_ticks_msec())/700.0)*0.13,Vector3.UP)
		if int(old.get("monsters",{}).get(id,current))>current:
			if id==str(old.get("combat","")) and int(old.get("turn",-1))==own_id:
				weapon.rotation=Vector3(-0.9,0,-0.9)
				create_tween().tween_property(weapon,"rotation",Vector3(-0.25,0,-0.45),0.38)
			if monster_parts.has(id):
				MeshFactory.joint(monster_parts[id],"torso",0.17,Vector3.FORWARD)
				create_tween().tween_method(func(angle:float):MeshFactory.joint(monster_parts[id],"torso",angle,Vector3.FORWARD),0.17,0.0,0.3)
	var title:=str(ExpeditionParty.ROLES[my_hero.role].name)
	hero_status.text="%s · Уровень %d · HP %d/%d · MP %d/%d · %d опыта · %d золота · зелий %d"%[title,my_hero.level,my_hero.hp,my_hero.max_hp,my_hero.mp,my_hero.max_mp,my_hero.xp,my_hero.gold,my_hero.potion]
	var quest:int=int(data.quest)
	var fight:=str(data.combat)!=""
	var near_id:=nearest_monster()
	var objective:="Прими поручение у костра." if quest==0 else "Очисти все три руины; Надзиратель последним." if quest==1 else "У печати получи награду."
	quest_status.text=objective+" · "+("ТВОЙ ХОД · "+str(data.seconds)+" с" if my_turn else "Ход союзника · "+str(data.seconds)+" с" if fight else "Цель: "+str(ExpeditionParty.ENCOUNTERS[near_id].name) if near_id!="" else "Ищи противника")
	event_status.text=last_notice if last_notice!="" else str(data.event)
	var p:=local_pos()
	action_buttons.quest.disabled=quest!=0 or fight or p.distance_to(ExpeditionParty.CAMP)>3.0
	action_buttons.engage.disabled=near_id=="" or quest!=1 or bool(my_hero.in_battle) or int(my_hero.hp)<=0
	for id in ["attack","skill","guard","potion","retreat"]:
		action_buttons[id].disabled=not my_turn or (id=="skill" and int(my_hero.mp)<6) or (id=="potion" and (int(my_hero.potion)<=0 or my_hero.hp>=my_hero.max_hp))
	action_buttons.rest.disabled=fight or p.distance_to(ExpeditionParty.CAMP)>3.0
	action_buttons.revive.disabled=fight or int(my_hero.hp)>0
	action_buttons.claim.disabled=quest!=2 or not my_hero.completed or my_hero.claimed or fight or p.distance_to(ExpeditionParty.SHRINE)>3.0

func _exit_tree()->void:
	Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	if peer!=null:
		peer.close()
