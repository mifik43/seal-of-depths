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

func _ready()->void:
	build_map()
	camera=Camera3D.new()
	camera.position=Vector3(8,1.55,20)
	camera.current=true
	camera.far=80
	add_child(camera)
	build_ui()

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
	status.text="Сетевой полигон · локальный сервер, не основной поход"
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
	title.text="СОВМЕСТНОЕ ИССЛЕДОВАНИЕ · до 4 игроков"
	title.add_theme_font_size_override("font_size",22)
	column.add_child(title)
	var info:=Label.new()
	info.text="Сначала запусти локальный Godot-сервер (см. README).\nОткрой два окна игры, введи одинаковый код комнаты.\nСервер рассчитывает движение и стены. Сохранения и бой не синхронизируются."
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
	connect_button=ui_button("Войти в комнату (localhost:9080)",connect_local)
	column.add_child(connect_button)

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
		peer.send_text(JSON.stringify({"type":"join","version":1,"room":room_field.text.strip_edges().to_upper(),"name":name_field.text.strip_edges()}))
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
		elif msg.get("type")=="snapshot" and joined and typeof(msg.get("players"))==TYPE_ARRAY:
			snapshot(msg.players)
	if not joined:
		return
	send_clock+=delta
	if send_clock>=0.1:
		send_clock=0
		var local:=Vector2(float(Input.is_physical_key_pressed(KEY_D))-float(Input.is_physical_key_pressed(KEY_A)),float(Input.is_physical_key_pressed(KEY_S))-float(Input.is_physical_key_pressed(KEY_W)))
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
	status.text="Комната "+room_field.text.to_upper()+" · игроков "+str(present.size())+"/4 · WASD, мышь, Esc · сервер управляет перемещением"

func _exit_tree()->void:
	Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	if peer!=null:
		peer.close()
