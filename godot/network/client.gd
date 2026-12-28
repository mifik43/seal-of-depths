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
var endpoint_field:LineEdit
var remote_confirm:CheckButton
var connected_endpoint:String=""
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
var net_stamina:int=100
var net_running:bool=false
var net_swing_wait:float=0
var net_mobile_run:bool=false
var key_field:LineEdit
var register_button:Button
var login_button:Button
var slot_field:OptionButton
var create_button:Button
var join_button:Button
var copy_button:Button
var reveal_button:Button
var key_label:Label
var mode:String="guest"
var slots:Array=[]
var account_ready:bool=false
var inventory_field:OptionButton
var inventory_status:Label
var shop_buttons:Dictionary={}
var inventory_signature:String=""
var chapter_gate:Node3D
var rune_models:Dictionary={}
var dragon_wings:Array[Node3D]=[]
var chapter_buttons:Dictionary={}
var trade_panel:VBoxContainer
var trade_target:OptionButton
var trade_price:SpinBox
var trade_status:Label
var trade_offer_button:Button
var trade_accept_button:Button
var trade_cancel_button:Button
var trade_offers:Array=[]
var roster_names:Dictionary={}
var roster_signature:String=""
var confirm_key:CheckButton
var trail_nodes:Dictionary={}
var trail_lights:Dictionary={}
var trail_cache:Node3D
var trail_status:Label
var trail_button:Button
var party_roster:Label
var trail_row:HBoxContainer
var chapter_row:HFlowContainer
var shop_row:HFlowContainer
var mobile_move_row:HBoxContainer




func _ready()->void:
	build_map()
	camera=Camera3D.new()
	camera.position=Vector3(8,1.55,20)
	camera.current=true
	camera.far=80
	add_child(camera)
	build_ui()
	get_viewport().size_changed.connect(layout_network_ui)
	layout_network_ui()
	build_encounters()
	build_trail()
	weapon=MeshFactory.sword(camera,Vector3(0.47,-0.43,-0.76))
	weapon.rotation=Vector3(-0.25,0,-0.45)

func build_map()->void:
	var ground:=MeshFactory.material(Color("#9b9d87"),0.94,0,preload("res://assets/material-paving-v1.webp"),Vector3(21,11,1))
	var wall:=MeshFactory.material(Color("#96918c"),0.94,0,preload("res://assets/material-stone-v1.webp"))
	MeshFactory.solid_box(self,Vector3(84,0.4,44),Vector3(40,-0.2,20),ground)
	for y in range(ExpeditionNetworkRules.SIZE.y):
		for x in range(ExpeditionNetworkRules.SIZE.x):
			if ExpeditionNetworkRules.MAP[y][x]=="#":
				MeshFactory.solid_box(self,Vector3(4,3.8,4),Vector3(x*4.0,1.9,y*4.0),wall)
	chapter_gate=MeshFactory.pivot(self,Vector3(48,0,20))
	var gate_mat:=MeshFactory.material(Color("#44566a"),0.4,0.8)
	for i in range(-4,5):
		MeshFactory.box(chapter_gate,Vector3(0.18,3.8,0.18),Vector3(0,1.9,float(i)*0.43),gate_mat)
	for y in [0.6,2.9]:
		MeshFactory.box(chapter_gate,Vector3(0.35,0.22,3.8),Vector3(0,y,0),gate_mat)
	var crystal:=MeshFactory.glow(Color("#65bdf4"),0.65)
	for pos in [Vector3(53,0,7),Vector3(71,0,7),Vector3(53,0,33),Vector3(71,0,33),Vector3(74,0,14),Vector3(74,0,26)]:
		for i in range(3):
			MeshFactory.box(self,Vector3(0.28,1.0+0.25*i,0.28),pos+Vector3(i*0.35,0.65,0),crystal,Vector3(0.15*i,0,0.2*i))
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
		elif id=="dragon":
			var scale_mat:=MeshFactory.material(Color("#406a77"),0.45,0.25)
			var dark:=MeshFactory.material(Color("#25414d"),0.7)
			var luminous:=MeshFactory.glow(Color("#64cfed"),1.8)
			MeshFactory.sphere(n,0.9,Vector3(0,0.95,0),scale_mat,Vector3(1.0,0.85,1.65))
			MeshFactory.sphere(n,0.48,Vector3(0,1.50,-1.13),scale_mat,Vector3(0.85,1.25,1.15))
			MeshFactory.box(n,Vector3(0.50,0.30,0.60),Vector3(0,1.34,-1.48),dark)
			for side in [-1,1]:
				MeshFactory.sphere(n,0.10,Vector3(side*0.32,1.65,-1.42),luminous)
				MeshFactory.cylinder(n,0.01,0.11,0.65,Vector3(side*0.23,1.98,-0.99),dark,Vector3(-0.45,0,side*0.4))
				for z in [-0.45,0.55]:
					MeshFactory.sphere(n,0.34,Vector3(side*0.66,0.43,z),scale_mat,Vector3(0.7,1.4,0.9))
				var wing:=MeshFactory.pivot(n,Vector3(side*0.60,1.35,0.1))
				dragon_wings.append(wing)
				MeshFactory.box(wing,Vector3(1.8,0.09,0.72),Vector3(side*0.83,0,0.1),dark,Vector3(0,side*0.25,side*0.28))
				MeshFactory.box(wing,Vector3(1.1,0.07,0.48),Vector3(side*1.35,-0.15,0.55),scale_mat,Vector3(0,side*0.64,side*0.28))
			for i in range(5):
				MeshFactory.sphere(n,0.36-float(i)*0.055,Vector3(0.15*i,0.70,0.9+i*0.39),scale_mat)
			n.visible=false
		else:
			var tint:=Color("#98746a") if id in ExpeditionParty.CHAPTER_ONE else Color("#4b8db7") if id=="wraith" else Color("#7799ad")
			monster_parts[id]=MeshFactory.humanoid(n,"boss" if id in ["overseer","guardian"] else "skeleton",tint)
			if id in ExpeditionParty.CHAPTER_TWO:
				n.visible=false
		var l:=Label3D.new()
		l.text=e.name
		l.position.y=2.6
		l.billboard=BaseMaterial3D.BILLBOARD_ENABLED
		l.font_size=42
		l.pixel_size=0.006
		n.add_child(l)
		monster_labels[id]=l
	for entry in [[ExpeditionParty.CAMP,"Лагерь · поручение, кузня и торговля"],[ExpeditionParty.SHRINE,"Печать · награда и новая глава"],[ExpeditionParty.DEEP_SHRINE,"Сердце Разлома · награда"]]:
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

	for entry in [[ExpeditionParty.SUN_RUNE,"sun","Руна рассвета",Color("#ffc96c")],[ExpeditionParty.MOON_RUNE,"moon","Руна луны",Color("#8cc7f5")]]:
		var pos:Vector2=entry[0]
		var n:=MeshFactory.pivot(self,Vector3(pos.x,0,pos.y))
		MeshFactory.cylinder(n,0.45,0.65,0.64,Vector3(0,0.32,0),MeshFactory.material(Color("#73767d")))
		var orb:=MeshFactory.sphere(n,0.33,Vector3(0,0.89,0),MeshFactory.glow(entry[3],1.2))
		rune_models[entry[1]]=orb
		var lbl:=Label3D.new()
		lbl.text=entry[2]
		lbl.position.y=1.6
		lbl.billboard=BaseMaterial3D.BILLBOARD_ENABLED
		lbl.font_size=42
		lbl.pixel_size=0.006
		n.add_child(lbl)

	# Volumetric forge and quartermaster beside the camp.
	var smith:=MeshFactory.pivot(self,Vector3(26.0,0,20.0))
	MeshFactory.humanoid(smith,"npc",Color("#98734e"))
	var iron:=MeshFactory.material(Color("#647184"),0.35,0.65)
	var wood:=MeshFactory.material(Color("#705339"))
	var anvil:=MeshFactory.pivot(self,Vector3(25.2,0,20.9))
	MeshFactory.box(anvil,Vector3(0.52,0.70,0.43),Vector3(0,0.35,0),wood)
	MeshFactory.box(anvil,Vector3(0.82,0.22,0.35),Vector3(0,0.80,0),iron)
	MeshFactory.box(anvil,Vector3(0.34,0.15,0.22),Vector3(0.51,0.85,0),iron)
	var label:=Label3D.new()
	label.text="Борин · кузнец"
	label.position.y=2.2
	label.billboard=BaseMaterial3D.BILLBOARD_ENABLED
	label.font_size=42
	label.pixel_size=0.006
	smith.add_child(label)

func trail_label(parent:Node3D,caption:String,height:float=1.6)->Label3D:
	var label:=Label3D.new()
	label.text=caption
	label.position.y=height
	label.billboard=BaseMaterial3D.BILLBOARD_ENABLED
	label.font_size=42
	label.pixel_size=0.006
	parent.add_child(label)
	return label

func build_trail()->void:
	var stone:=MeshFactory.material(Color("#606c77"),0.84,0.12)
	var iron:=MeshFactory.material(Color("#867e5c"),0.44,0.65)
	for id in ExpeditionCoopTrail.LANDMARKS:
		var record:Dictionary=ExpeditionCoopTrail.LANDMARKS[id]
		var pos:Vector2=record.position
		var node:=MeshFactory.pivot(self,Vector3(pos.x,0,pos.y))
		MeshFactory.cylinder(node,0.58,0.75,0.26,Vector3(0,0.13,0),stone)
		MeshFactory.cylinder(node,0.24,0.42,1.05,Vector3(0,0.72,0),stone)
		MeshFactory.box(node,Vector3(0.52,0.18,0.52),Vector3(0,1.29,0),iron,Vector3(0,PI/4,0))
		trail_lights[id]=MeshFactory.sphere(node,0.22,Vector3(0,1.55,0),MeshFactory.glow(Color("#78e9db"),1.4))
		trail_label(node,record.name,2.0)
		trail_nodes[id]=node
	for i in range(ExpeditionCoopTrail.PLATES.size()):
		var pos:Vector2=ExpeditionCoopTrail.PLATES[i]
		var node:=MeshFactory.pivot(self,Vector3(pos.x,0,pos.y))
		MeshFactory.cylinder(node,0.83,0.93,0.12,Vector3(0,0.06,0),stone)
		MeshFactory.cylinder(node,0.67,0.76,0.08,Vector3(0,0.16,0),iron)
		trail_label(node,"Плита "+str(i+1)+" · встаньте вдвоём",1.3)
		trail_nodes["plate"+str(i)]=node
	var p:=ExpeditionCoopTrail.CACHE
	trail_cache=MeshFactory.pivot(self,Vector3(p.x,0,p.y))
	MeshFactory.box(trail_cache,Vector3(1.05,0.62,0.66),Vector3(0,0.31,0),MeshFactory.material(Color("#4b6c66"),0.78))
	for x in [-0.38,0.38]:
		MeshFactory.box(trail_cache,Vector3(0.10,0.66,0.69),Vector3(x,0.35,0),iron)
	MeshFactory.box(trail_cache,Vector3(1.08,0.16,0.69),Vector3(0,0.70,0),stone)
	MeshFactory.box(trail_cache,Vector3(0.20,0.20,0.10),Vector3(0,0.45,0.36),iron)
	trail_label(trail_cache,"Тайник разведчиков",1.5)
	trail_cache.hide()
	for node in trail_nodes.values():node.hide()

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
	status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	row.add_child(status)
	row.add_child(ui_button("В меню",func():get_tree().change_scene_to_file("res://scenes/expedition.tscn")))
	lobby=PanelContainer.new()
	root.add_child(lobby)
	lobby.set_anchors_preset(Control.PRESET_CENTER)
	lobby.offset_left=-375
	lobby.offset_right=375
	lobby.offset_top=-342
	lobby.offset_bottom=342
	var lobby_scroll:=ScrollContainer.new()
	lobby_scroll.horizontal_scroll_mode=ScrollContainer.SCROLL_MODE_DISABLED
	lobby.add_child(lobby_scroll)
	var column:=VBoxContainer.new()
	column.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	column.add_theme_constant_override("separation",7)
	lobby_scroll.add_child(column)
	var title:=Label.new()
	title.text="СОВМЕСТНЫЙ ПОХОД · до 4 игроков"
	title.add_theme_font_size_override("font_size",22)
	column.add_child(title)
	var info:=Label.new()
	info.text="Локальный сервер или проверенный WSS · 4 героя или гость.\nКлюч доступа относится к конкретному серверу и не восстанавливается."
	info.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	column.add_child(info)
	endpoint_field=LineEdit.new()
	endpoint_field.text="ws://127.0.0.1:9080"
	endpoint_field.max_length=300
	endpoint_field.placeholder_text="Адрес сервера: wss://..."
	column.add_child(endpoint_field)
	remote_confirm=CheckButton.new()
	remote_confirm.text="Я доверяю этому серверу и разрешаю отправить ему ключ"
	remote_confirm.hide()
	column.add_child(remote_confirm)
	endpoint_field.text_changed.connect(func(value:String):
		remote_confirm.button_pressed=false
		remote_confirm.visible=value.begins_with("wss://"))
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
	connect_button.text="Гость · без сохранения"
	key_label=Label.new()
	key_label.text="Ключ доступа (64 символа, не пароль)"
	column.add_child(key_label)
	key_field=LineEdit.new()
	key_field.secret=true
	key_field.max_length=64
	key_field.placeholder_text="Ключ ранее созданного аккаунта"
	column.add_child(key_field)
	var account_row:=HBoxContainer.new()
	column.add_child(account_row)
	register_button=ui_button("Создать аккаунт",func():connect_account("register"))
	login_button=ui_button("Войти по ключу",func():connect_account("login"))
	copy_button=ui_button("Копировать ключ",func():DisplayServer.clipboard_set(key_field.text))
	reveal_button=ui_button("Показать / скрыть",func():key_field.secret=not key_field.secret)
	for b in [register_button,login_button,copy_button,reveal_button]:
		account_row.add_child(b)
	copy_button.hide()
	confirm_key=CheckButton.new()
	confirm_key.text="Я сохранил ключ доступа"
	column.add_child(confirm_key)
	confirm_key.hide()
	confirm_key.toggled.connect(func(_value):refresh_slot())
	slot_field=OptionButton.new()
	column.add_child(slot_field)
	slot_field.hide()
	var slot_row:=HBoxContainer.new()
	column.add_child(slot_row)
	create_button=ui_button("Создать в слоте",create_character)
	join_button=ui_button("Начать поход",join_character)
	slot_row.add_child(create_button)
	slot_row.add_child(join_button)
	create_button.hide()
	join_button.hide()
	slot_field.item_selected.connect(func(_index):refresh_slot())
	combat_panel=PanelContainer.new()
	root.add_child(combat_panel)
	combat_panel.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	combat_panel.offset_left=-575
	combat_panel.offset_right=575
	combat_panel.offset_top=-330
	combat_panel.offset_bottom=-12
	var battle_scroll:=ScrollContainer.new()
	battle_scroll.horizontal_scroll_mode=ScrollContainer.SCROLL_MODE_DISABLED
	combat_panel.add_child(battle_scroll)
	var stack:=VBoxContainer.new()
	stack.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	battle_scroll.add_child(stack)
	hero_status=Label.new()
	hero_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	quest_status=Label.new()
	quest_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	event_status=Label.new()
	event_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(hero_status)
	stack.add_child(quest_status)
	stack.add_child(event_status)
	trail_row=HBoxContainer.new()
	stack.add_child(trail_row)
	trail_status=Label.new()
	trail_status.text="Разведка: начните поручение у костра."
	trail_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	trail_status.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	trail_row.add_child(trail_status)
	trail_button=ui_button("F · Разведать",func():send_trail())
	trail_button.focus_mode=Control.FOCUS_NONE
	trail_button.disabled=true
	trail_row.add_child(trail_button)
	party_roster=Label.new()
	party_roster.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(party_roster)
	var actions:=HFlowContainer.new()
	stack.add_child(actions)
	for pair in [["quest","Поручение"],["engage","E · Бой"],["attack","1 · Атака"],["skill","2 · Навык"],["guard","3 · Щит"],["potion","4 · Зелье"],["retreat","5 · Отход"],["rest","Отдых"],["revive","Воскреснуть"],["claim","Награда"]]:
		var id:String=pair[0]
		var b:=ui_button(pair[1],func():send_action(id))
		b.focus_mode=Control.FOCUS_NONE
		actions.add_child(b)
		action_buttons[id]=b
	chapter_row=HFlowContainer.new()
	stack.add_child(chapter_row)
	for pair in [["chapter","Глава II"],["rune","Активировать руну"],["claim_blade","Награда: клинок"],["claim_armor","Награда: панцирь"]]:
		var id:String=pair[0]
		var b:=ui_button(pair[1],func():send_action(id))
		b.focus_mode=Control.FOCUS_NONE
		chapter_row.add_child(b)
		chapter_buttons[id]=b
	inventory_status=Label.new()
	inventory_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(inventory_status)
	shop_row=HFlowContainer.new()
	stack.add_child(shop_row)
	inventory_field=OptionButton.new()
	inventory_field.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	inventory_field.fit_to_longest_item=false
	inventory_field.clip_text=true
	shop_row.add_child(inventory_field)
	for pair in [["buy","Купить"],["sell","Продать"],["equip","Надеть"],["craft","Ковать"],["commission","Заказ"]]:
		var id:String=pair[0]
		var b:=ui_button(pair[1],func():send_item_action(id))
		b.focus_mode=Control.FOCUS_NONE
		shop_row.add_child(b)
		shop_buttons[id]=b
	var trade_toggle:=ui_button("Обмен",func():trade_panel.visible=not trade_panel.visible)
	shop_row.add_child(trade_toggle)
	trade_panel=VBoxContainer.new()
	stack.add_child(trade_panel)
	trade_status=Label.new()
	trade_status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	trade_status.text="Обмен в лагере между авторизованными героями."
	trade_panel.add_child(trade_status)
	var trade_row:=HFlowContainer.new()
	trade_panel.add_child(trade_row)
	trade_target=OptionButton.new()
	trade_target.custom_minimum_size.x=150
	trade_row.add_child(trade_target)
	trade_price=SpinBox.new()
	trade_price.min_value=0
	trade_price.max_value=10000
	trade_price.value=5
	trade_price.suffix=" зол."
	trade_row.add_child(trade_price)
	trade_offer_button=ui_button("Предложить предмет",func():trade_send("offer"))
	trade_accept_button=ui_button("Принять",func():trade_send("accept"))
	trade_cancel_button=ui_button("Отмена",func():trade_send("cancel"))
	for b in [trade_offer_button,trade_accept_button,trade_cancel_button]:
		trade_row.add_child(b)
	trade_panel.hide()
	if DisplayServer.is_touchscreen_available() or OS.has_feature("mobile") or OS.has_feature("web_android") or OS.has_feature("web_ios"):
		mobile_move_row=HBoxContainer.new()
		root.add_child(mobile_move_row)
		mobile_move_row.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
		mobile_move_row.alignment=BoxContainer.ALIGNMENT_CENTER
		mobile_move_row.add_child(ui_button("Бег/шаг",func():net_mobile_run=not net_mobile_run))
		for pair in [["←",Vector2.LEFT],["↑",Vector2.UP],["↓",Vector2.DOWN],["→",Vector2.RIGHT]]:
			var direction:Vector2=pair[1]
			var b:=ui_button(pair[0],func():pass)
			b.button_down.connect(func():touch_move=direction)
			b.button_up.connect(func():touch_move=Vector2.ZERO)
			b.custom_minimum_size.x=54
			mobile_move_row.add_child(b)
		mobile_move_row.hide()
	combat_panel.hide()

func layout_network_ui()->void:
	var viewport:=get_viewport().get_visible_rect().size
	var width:=minf(1160.0,maxf(300.0,viewport.x-24.0))
	var lobby_width:=minf(750.0,maxf(300.0,viewport.x-24.0))
	var lobby_height:=minf(684.0,maxf(260.0,viewport.y-100.0))
	lobby.offset_left=-lobby_width*0.5
	lobby.offset_right=lobby_width*0.5
	lobby.offset_top=-lobby_height*0.5
	lobby.offset_bottom=lobby_height*0.5
	combat_panel.offset_left=-width*0.5
	combat_panel.offset_right=width*0.5
	var bottom:float=62.0 if is_instance_valid(mobile_move_row) else 12.0
	combat_panel.offset_bottom=-bottom
	combat_panel.offset_top=-bottom-minf(360.0,viewport.y*0.48)
	if is_instance_valid(mobile_move_row):
		mobile_move_row.offset_left=-width*0.5
		mobile_move_row.offset_right=width*0.5
		mobile_move_row.offset_top=-54.0
		mobile_move_row.offset_bottom=-8.0

func connect_local()->void:
	mode="guest"
	start_connection()

func connect_account(request:String)->void:
	if request=="login" and not ExpeditionAccountStore.valid_key(key_field.text.strip_edges().to_lower()):
		status.text="Введите полный ключ доступа."
		return
	mode=request
	start_connection()

func start_connection()->void:
	var room:=room_field.text.strip_edges().to_upper()
	var endpoint:=endpoint_field.text.strip_edges()
	if not ExpeditionNetworkRules.valid_endpoint(endpoint):
		status.text="Допустим локальный ws://127.0.0.1:порт или защищённый wss://сервер."
		return
	if endpoint.begins_with("wss://") and mode!="guest" and not remote_confirm.button_pressed:
		status.text="Проверь адрес и подтверди доверие серверу для передачи ключа."
		return
	if not ExpeditionNetworkRules.room_code(room) or (mode=="guest" and not ExpeditionNetworkRules.hero_name(name_field.text.strip_edges())):
		status.text="Код: 3–12 латинских букв/цифр. Имя: до 24 символов."
		return
	if is_instance_valid(peer) and peer.get_ready_state()!=WebSocketPeer.STATE_CLOSED:
		peer.close()
	peer=WebSocketPeer.new()
	own_id=-1
	joined=false
	account_ready=false
	slots=[]
	adventure={}
	my_hero={}
	opened=false
	closed=false
	connected_endpoint=endpoint
	# Default TLSOptions verifies the certificate and hostname; never use unsafe TLS.
	if peer.connect_to_url(connected_endpoint)!=OK:
		status.text="Не удалось начать соединение."
		return
	connect_button.disabled=true
	endpoint_field.editable=false
	remote_confirm.disabled=true
	register_button.disabled=true
	login_button.disabled=true
	status.text="Подключение к "+connected_endpoint

func refresh_slot()->void:
	if not account_ready or slots.size()!=4:
		return
	var index:int=slot_field.selected
	var occupied:bool=slots[index]!=null
	create_button.disabled=occupied
	join_button.disabled=not occupied or (confirm_key.visible and not confirm_key.button_pressed)
	if occupied:
		var record:Dictionary=slots[index]
		name_field.text=record.name
		for i in range(role_field.item_count):
			if role_field.get_item_metadata(i)==record.role:
				role_field.select(i)
	name_field.editable=not occupied
	role_field.disabled=occupied

func show_profile(data:Dictionary)->void:
	account_ready=true
	slots=data.slots
	var previous:int=maxi(0,slot_field.selected)
	slot_field.clear()
	for i in range(slots.size()):
		var record:Variant=slots[i]
		var label:="Пустой слот" if record==null else "%s · %s · ур. %s · %s золота"%[record.name,ExpeditionParty.ROLES[record.role].name,record.level,record.gold]
		slot_field.add_item("%d. %s"%[i+1,label])
	slot_field.select(mini(previous,slots.size()-1))
	slot_field.show()
	create_button.show()
	join_button.show()
	refresh_slot()
	if data.has("key"):
		key_field.text=data.key
		copy_button.show()
		confirm_key.show()
		confirm_key.button_pressed=false
		refresh_slot()
		key_label.text="НОВЫЙ КЛЮЧ: скопируйте и сохраните отдельно!"
		status.text="Аккаунт создан. Сохраните ключ; затем выберите слот."
	else:
		status.text="Кабинет · выберите персонажа или создайте нового."
		if mode=="login":
			key_field.clear()

func create_character()->void:
	if account_ready and ExpeditionNetworkRules.hero_name(name_field.text.strip_edges()):
		peer.send_text(JSON.stringify({"type":"create_hero","slot":slot_field.selected,"name":name_field.text.strip_edges(),"role":str(role_field.get_selected_metadata())}))

func join_character()->void:
	if account_ready and not join_button.disabled and ExpeditionNetworkRules.room_code(room_field.text.strip_edges().to_upper()):
		peer.send_text(JSON.stringify({"type":"join_account","version":ExpeditionNetworkRules.VERSION,"slot":slot_field.selected,"room":room_field.text.strip_edges().to_upper()}))
		key_field.clear()
		copy_button.hide()
		confirm_key.hide()

func trade_send(action:String)->void:
	if not joined:
		return
	last_notice=""
	var msg:Dictionary={"type":"trade","action":action}
	if action=="offer":
		if trade_target.selected<0 or inventory_field.selected<0:
			return
		msg.merge({"buyer":int(trade_target.get_selected_metadata()),"item":str(inventory_field.get_selected_metadata()),"price":int(trade_price.value)})
	elif not trade_offers.is_empty():
		msg.offer_id=int(trade_offers[0].id)
	else:
		return
	peer.send_text(JSON.stringify(msg))

func update_trade(offers:Array)->void:
	trade_offers=offers
	var p:=local_pos()
	var can_trade:=account_ready and p.distance_to(ExpeditionParty.CAMP)<=3 and str(adventure.get("combat",""))=="" and int(my_hero.get("hp",0))>0
	trade_offer_button.disabled=not can_trade or trade_target.item_count==0 or not offers.is_empty()
	trade_accept_button.disabled=true
	trade_cancel_button.disabled=offers.is_empty()
	trade_status.text="Выбери предмет в рюкзаке, союзника и цену. 0 — подарок."
	if not offers.is_empty():
		var o:Dictionary=offers[0]
		trade_panel.show()
		trade_status.text="%s → %s: %s · %d зол. · %d сек."%[roster_names.get(int(o.seller),"?"),roster_names.get(int(o.buyer),"?"),ExpeditionParty.ITEMS[o.item].name,o.price,o.seconds]
		trade_accept_button.disabled=not can_trade or int(o.buyer)!=own_id

func send_item_action(id:String)->void:
	if joined and inventory_field.selected>=0:
		peer.send_text(JSON.stringify({"type":"action","action":id,"target":str(inventory_field.get_selected_metadata()),"epoch":int(adventure.get("epoch",-1))}))


func _unhandled_input(event:InputEvent)->void:
	if not joined:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_E:send_action("engage")
			KEY_F:send_trail()
			KEY_1:free_network_swing()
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
		if Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
			free_network_swing()
		else:
			Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
	elif event is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
		yaw-=event.relative.x*0.0026
		camera.rotation.y=yaw
		camera.rotation.x=clampf(camera.rotation.x-event.relative.y*0.0026,-1.15,1.15)

func free_network_swing()->void:
	if not joined or net_swing_wait>0:
		return
	net_swing_wait=0.46
	weapon.rotation=Vector3(-0.88,0,-0.96)
	create_tween().tween_property(weapon,"rotation",Vector3(-0.25,0,-0.45),0.38)
	if str(adventure.get("combat",""))!="":
		send_action("attack")
	elif nearest_monster()!="":
		send_action("engage")

func _process(delta:float)->void:
	net_swing_wait=maxf(0,net_swing_wait-delta)
	if peer==null:
		return
	peer.poll()
	if peer.get_ready_state()==WebSocketPeer.STATE_CLOSED:
		if not closed:
			closed=true
			joined=false
			connect_button.disabled=false
			endpoint_field.editable=true
			remote_confirm.disabled=false
			register_button.disabled=false
			login_button.disabled=false
			account_ready=false
			slot_field.hide()
			create_button.hide()
			join_button.hide()
			name_field.editable=true
			role_field.disabled=false
			lobby.show()
			combat_panel.hide()
			if is_instance_valid(mobile_move_row):mobile_move_row.hide()
			Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
			status.text="Соединение закрыто. Проверь адрес, сервер и сертификат TLS."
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
		if mode=="guest":
			peer.send_text(JSON.stringify({"type":"join","version":ExpeditionNetworkRules.VERSION,"room":room_field.text.strip_edges().to_upper(),"name":name_field.text.strip_edges(),"role":str(role_field.get_selected_metadata())}))
		else:
			var request:Dictionary={"type":mode,"version":ExpeditionNetworkRules.VERSION}
			if mode=="login":
				request.key=key_field.text.strip_edges().to_lower()
			peer.send_text(JSON.stringify(request))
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
			if is_instance_valid(mobile_move_row):mobile_move_row.show()
		elif msg.get("type")=="profile":
			show_profile(msg)
		elif msg.get("type")=="notice":
			last_notice=str(msg.get("text",""))
			if not joined:
				status.text=last_notice
				if not account_ready:
					connect_button.disabled=false
					register_button.disabled=false
					login_button.disabled=false
		elif msg.get("type")=="snapshot" and joined and typeof(msg.get("players"))==TYPE_ARRAY:
			snapshot(msg.players)
			if typeof(msg.get("adventure"))==TYPE_DICTIONARY:
				update_adventure(msg.adventure)
				update_trade(msg.get("offers",[]))
	if not joined:
		return
	send_clock+=delta
	if send_clock>=0.1:
		send_clock=0
		var local:=Vector2(float(Input.is_physical_key_pressed(KEY_D))-float(Input.is_physical_key_pressed(KEY_A)),float(Input.is_physical_key_pressed(KEY_S))-float(Input.is_physical_key_pressed(KEY_W)))
		local=(local+touch_move).limit_length()
		var transformed:=Basis(Vector3.UP,yaw)*Vector3(local.x,0,local.y)
		# Server accepts only discrete axes and normalizes diagonal speed.
		peer.send_text(JSON.stringify({"type":"input","x":roundi(transformed.x),"z":roundi(transformed.z),"run":Input.is_physical_key_pressed(KEY_SHIFT) or net_mobile_run}))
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
	var eligible:Array=[]
	roster_names.clear()
	for player in roster:
		if typeof(player)!=TYPE_DICTIONARY or not ExpeditionNetworkRules.hero_name(player.get("name")):
			continue
		var id:=int(player.id)
		present.append(id)
		roster_names[id]=player.name
		if id!=own_id and player.get("account",false):
			eligible.append([id,player.name])
		var pos:=Vector3(float(player.x),0,float(player.z))
		position_targets[id]=pos
		if id==own_id:
			net_stamina=int(player.get("stamina",100))
			net_running=player.get("running",false)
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
	var trade_sig:=JSON.stringify(eligible)
	if trade_sig!=roster_signature:
		roster_signature=trade_sig
		var previous:Variant=trade_target.get_selected_metadata() if trade_target.selected>=0 else -1
		trade_target.clear()
		for value in eligible:
			trade_target.add_item(str(value[1]))
			var i:=trade_target.item_count-1
			trade_target.set_item_metadata(i,value[0])
			if value[0]==previous:
				trade_target.select(i)
	status.text="Комната "+room_field.text.to_upper()+" · игроков "+str(present.size())+"/4 · WASD, Shift, мышь, Esc · выносливость "+str(net_stamina)+"% · "+("бег" if net_running else "шаг")+""

func local_pos()->Vector2:
	if not position_targets.has(own_id):
		return Vector2(-100,-100)
	var v:Vector3=position_targets[own_id]
	return Vector2(v.x,v.z)

func nearest_monster()->String:
	var best:float=3.0
	var id_value:String=""
	for id in ExpeditionParty.ENCOUNTERS:
		if int(adventure.get("monsters",{}).get(id,0))<=0 or (id in ExpeditionParty.CHAPTER_TWO and int(adventure.get("quest",0))<3):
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
	if id=="rune":
		target="sun" if local_pos().distance_to(ExpeditionParty.SUN_RUNE)<3 else "moon"
	if id=="engage" and target=="":
		last_notice="Подойди к живому противнику."
		return
	peer.send_text(JSON.stringify({"type":"action","action":id,"target":target,"epoch":int(adventure.get("epoch",-1))}))

func nearest_landmark()->String:
	var scouted:Array=adventure.get("trail",{}).get("scouted",[])
	var best:float=2.4
	var target:=""
	for id in ExpeditionCoopTrail.LANDMARKS:
		if id in scouted:continue
		var point:Vector2=ExpeditionCoopTrail.LANDMARKS[id].position
		var distance:=local_pos().distance_to(point)
		if distance<best and ExpeditionCoopTrail.nearby(local_pos(),point,2.4):
			target=id
			best=distance
	return target

func send_trail()->void:
	if not joined or peer.get_ready_state()!=WebSocketPeer.STATE_OPEN or trail_button.disabled:return
	var target:=nearest_landmark()
	var action:="trail_claim" if bool(adventure.get("trail",{}).get("unlocked",false)) else "survey"
	if action=="survey" and target=="":return
	last_notice=""
	peer.send_text(JSON.stringify({"type":"action","action":action,"target":target if action=="survey" else "","epoch":int(adventure.get("epoch",-1))}))

func update_trail(data:Dictionary,fight:bool)->void:
	var active:=int(data.quest)>0
	var trail:Dictionary=data.get("trail",{})
	var scouted:Array=trail.get("scouted",[])
	var unlocked:=bool(trail.get("unlocked",false))
	var eligible:=bool(trail.get("eligible",false))
	var claimed:=bool(trail.get("claimed",false))
	for id in trail_nodes:
		trail_nodes[id].visible=active and not unlocked and (id in ExpeditionCoopTrail.LANDMARKS or scouted.size()>=3)
	for id in trail_lights:
		trail_lights[id].scale=Vector3.ONE*(1.4 if id in scouted else 0.65)
	trail_cache.visible=active and unlocked
	trail_button.text="F · Забрать помощь" if unlocked else "F · Разведать"
	trail_button.disabled=not active or fight or int(my_hero.get("hp",0))<=0 or (not eligible or claimed or not ExpeditionCoopTrail.nearby(local_pos(),ExpeditionCoopTrail.CACHE,2.4) if unlocked else nearest_landmark()=="")
	if not active:trail_status.text="Разведка: начните поручение у костра."
	elif unlocked:trail_status.text="Тайник открыт · "+("благословение получено" if claimed else "подойди за помощью" if eligible else "помощь только участникам разведки")
	elif scouted.size()<3:
		var target:=nearest_landmark()
		trail_status.text="Разведка %d/3 · %s"%[scouted.size(),"осмотри "+str(ExpeditionCoopTrail.LANDMARKS[target].name) if target!="" else "найдите три обелиска"]
	else:
		trail_status.text="Встаньте вдвоём на разные плиты · %d/2 · удержание %d%%"%[int(trail.get("plates",0)),roundi(100.0*float(trail.get("hold_ms",0))/ExpeditionCoopTrail.HOLD_MS)]
	var members:PackedStringArray=[]
	for hero in data.get("heroes",[]):
		var id:=int(hero.id)
		if id==own_id:continue
		var name_value:=str(roster_names.get(id,"Союзник"))
		var dist:=""
		if position_targets.has(id):
			var pos:Vector3=position_targets[id]
			dist=" · %d м"%roundi(local_pos().distance_to(Vector2(pos.x,pos.z)))
		members.append("%s · %s · HP %d/%d%s"%[name_value,ExpeditionParty.ROLES[hero.role].name,hero.hp,hero.max_hp,dist])
	party_roster.text="Отряд: "+("союзников пока нет" if members.is_empty() else " | ".join(members))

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
		monster_models[id].visible=current>0 and (id in ExpeditionParty.CHAPTER_ONE or int(data.quest)>=3)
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
	chapter_gate.visible=int(data.quest)<3
	rune_models.sun.scale=Vector3.ONE*(1.3 if int(data.get("runes",0))>=1 else 0.75)
	rune_models.moon.scale=Vector3.ONE*(1.3 if int(data.get("runes",0))>=2 else 0.75)
	for i in range(dragon_wings.size()):
		dragon_wings[i].rotation.z=sin(float(Time.get_ticks_msec())/400.0)*0.14*(1 if i==0 else -1)
	var title:=str(ExpeditionParty.ROLES[my_hero.role].name)
	hero_status.text="%s · Уровень %d · HP %d/%d · MP %d/%d · %d опыта · %d золота · зелий %d"%[title,my_hero.level,my_hero.hp,my_hero.max_hp,my_hero.mp,my_hero.max_mp,my_hero.xp,my_hero.gold,my_hero.potion]
	var inv:Dictionary=my_hero.get("inventory",{})
	var signature:=JSON.stringify(inv)+str(my_hero.get("weapon",""))+str(my_hero.get("armor",""))
	if signature!=inventory_signature:
		inventory_signature=signature
		var choice:Variant=inventory_field.get_selected_metadata() if inventory_field.selected>=0 else "potion"
		inventory_field.clear()
		inventory_field.add_item("Зелье · 6 золота")
		inventory_field.set_item_metadata(0,"potion")
		for item in ExpeditionParty.ITEMS:
			var rec:Dictionary=ExpeditionParty.ITEMS[item]
			var label:="%s · есть %d · цена %d"%[rec.name,inv.get(item,0),rec.price]
			if ExpeditionParty.RECIPES.has(item):
				var recipe:Dictionary=ExpeditionParty.RECIPES[item]
				label+=" · крафт: %d руды, %d осколков, %d золота"%[recipe.get("iron",0),recipe.get("shard",0),recipe.gold]
				if recipe.has("crystal"):
					label+=" · %d кристалла"%recipe.crystal
			if item in [my_hero.get("weapon",""),my_hero.get("armor","")]:
				label+=" · надето"
			inventory_field.add_item(label)
			var i:=inventory_field.item_count-1
			inventory_field.set_item_metadata(i,item)
			if choice==item:
				inventory_field.select(i)
	inventory_status.text="Рюкзак · %s · завершено походов: %d"%[("сохранение на сервере" if account_ready else "гость, без сохранения"),my_hero.get("victories",0)]
	if int(my_hero.get("commission",0))==1:
		inventory_status.text+=" · заказ: изготовить рунный посох"
	elif int(my_hero.get("commission",0))==2:
		inventory_status.text+=" · заказ Борина выполнен"
	var quest:int=int(data.quest)
	var fight:=str(data.combat)!=""
	update_trail(data,fight)
	trail_row.visible=not fight
	chapter_row.visible=not fight
	shop_row.visible=not fight
	inventory_status.visible=not fight
	if fight:trade_panel.hide()
	var near_id:=nearest_monster()
	var objective:="Прими поручение у костра." if quest==0 else "Глава I: три руины, Надзиратель последним." if quest==1 else "Награда у печати. Открой главу II." if quest==2 else "Разлом: рассвет → луна (%d/2); два стража, затем дракон."%int(data.get("runes",0)) if quest==3 else "Разлом запечатан: выбери награду у сердца."
	quest_status.text=objective+" · "+("ТВОЙ ХОД · "+str(data.seconds)+" с" if my_turn else "Ход союзника · "+str(data.seconds)+" с" if fight else "Цель: "+str(ExpeditionParty.ENCOUNTERS[near_id].name) if near_id!="" else "Ищи противника")
	event_status.text=last_notice if last_notice!="" else str(data.event)
	var p:=local_pos()
	action_buttons.quest.disabled=quest!=0 or fight or p.distance_to(ExpeditionParty.CAMP)>3.0
	action_buttons.engage.disabled=near_id=="" or not quest in [1,3] or bool(my_hero.in_battle) or int(my_hero.hp)<=0
	for id in ["attack","skill","guard","potion","retreat"]:
		action_buttons[id].disabled=not my_turn or (id=="skill" and int(my_hero.mp)<6) or (id=="potion" and (int(my_hero.potion)<=0 or my_hero.hp>=my_hero.max_hp))
	action_buttons.rest.disabled=fight or p.distance_to(ExpeditionParty.CAMP)>3.0
	action_buttons.revive.disabled=fight or int(my_hero.hp)>0
	for id in shop_buttons:
		shop_buttons[id].disabled=fight or p.distance_to(ExpeditionParty.CAMP)>3.0 or int(my_hero.hp)<=0 or (id=="commission" and (int(my_hero.get("victories",0))==0 or int(my_hero.get("commission",0))!=0))
	action_buttons.claim.disabled=quest<2 or not my_hero.completed or my_hero.claimed or fight or p.distance_to(ExpeditionParty.SHRINE)>3.0

	chapter_buttons.chapter.disabled=quest!=2 or not my_hero.claimed or fight or p.distance_to(ExpeditionParty.SHRINE)>3
	chapter_buttons.rune.disabled=quest!=3 or fight or not (p.distance_to(ExpeditionParty.SUN_RUNE)<3 or p.distance_to(ExpeditionParty.MOON_RUNE)<3)
	for id in ["claim_blade","claim_armor"]:
		chapter_buttons[id].disabled=quest!=4 or fight or not my_hero.get("deep_completed",false) or my_hero.get("deep_claimed",false) or p.distance_to(ExpeditionParty.DEEP_SHRINE)>3

func _exit_tree()->void:
	Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	if peer!=null:
		peer.close()
