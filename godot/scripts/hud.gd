class_name ExpeditionHUD
extends CanvasLayer
signal new_requested(hero:String,race:String,school:String)
signal resume_requested
signal action_requested(id:String)
signal layout_requested(mode:String)
var control_mode:String="auto"
var transfer_input:TextEdit
var transfer_result:Label
var transfer_confirm:Button
var transfer_export:TextEdit
var cloud_name:LineEdit
var cloud_key:LineEdit
var cloud_status:Label

var root:Control
var ui_theme:Theme
var creation:PanelContainer
var top_left:PanelContainer
var top_right:PanelContainer
var bottom:PanelContainer
var crosshair:Label
var status_label:Label
var quest_label:Label
var message_label:Label
var target_label:Label
var health_bar:ProgressBar
var mana_bar:ProgressBar
var xp_bar:ProgressBar
var stamina_bar:ProgressBar
var stamina_text:Label
var party_text:Label
var mobile_stick:ExpeditionMobileStick
var mobile_dpad:HBoxContainer
var service_scroll:ScrollContainer
var combat_label:Label
var buttons:Dictionary={}
var touch_controls:PanelContainer
var dialog:PanelContainer
var dialog_body:VBoxContainer
var dialog_title:Label
var service_open:bool=false
var name_field:LineEdit
var race_select:OptionButton
var class_select:OptionButton
var preview_label:Label
var sound_button:Button
var mobile:bool=false
var menu_bar:PanelContainer
var category_grid:GridContainer
var action_grid:GridContainer
var category_buttons:Dictionary={}
var game_visible:bool=false
var dialog_notice:Label
var settings_sound_enabled:bool=true
var previous_fighting:bool=false
var last_target:String=""
var portrait:bool=false
var group_back:Button
var active_group:String=""
var group_home_title:String=""
var dialog_search:LineEdit
var searchable_cards:Array[Control]=[]

func style(bg:Color,border:Color,radius:int=10)->StyleBoxFlat:
	var b:=StyleBoxFlat.new()
	b.bg_color=bg
	b.border_color=border
	b.set_border_width_all(1)
	b.set_corner_radius_all(radius)
	b.content_margin_left=12
	b.content_margin_right=12
	b.content_margin_top=8
	b.content_margin_bottom=8
	return b

func build_theme()->Theme:
	var t:=Theme.new()
	t.default_font_size=22 if mobile else 17
	t.set_color("font_color","Label",Color("#e9e9dc"))
	t.set_stylebox("panel","PanelContainer",style(Color(0.055,0.085,0.14,0.92),Color("#776847"),12))
	t.set_stylebox("normal","Button",style(Color("#293c42"),Color("#7e7763"),7))
	t.set_stylebox("hover","Button",style(Color("#3a5153"),Color("#d5bb78"),7))
	t.set_stylebox("pressed","Button",style(Color("#4b4935"),Color("#dec892"),7))
	t.set_stylebox("disabled","Button",style(Color("#1c282d"),Color("#46565a"),7))
	t.set_color("font_color","Button",Color("#efe1b7"))
	t.set_color("font_disabled_color","Button",Color("#859293"))
	t.set_stylebox("background","ProgressBar",style(Color("#111b24"),Color("#4a5a62"),4))
	t.set_stylebox("fill","ProgressBar",style(Color("#8dbe92"),Color("#93bb91"),4))
	return t

func text_label(value:String,size:int=18,color:Color=Color("#e9e9dc"))->Label:
	var l:=Label.new()
	l.text=value
	l.add_theme_font_size_override("font_size",roundi(size*1.22) if mobile else size)
	l.add_theme_color_override("font_color",color)
	l.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	l.mouse_filter=Control.MOUSE_FILTER_IGNORE
	return l

func button(label:String,fn:Callable,disabled:bool=false)->Button:
	var b:=Button.new()
	b.text=label
	b.custom_minimum_size=Vector2(70,70 if mobile else 43)
	b.tooltip_text=label
	b.clip_text=true
	b.text_overrun_behavior=TextServer.OVERRUN_TRIM_ELLIPSIS
	b.disabled=disabled
	b.focus_mode=Control.FOCUS_NONE
	b.pressed.connect(fn)
	return b

func panel_at(preset:Control.LayoutPreset,offset:Vector4)->PanelContainer:
	var p:=PanelContainer.new()
	root.add_child(p)
	p.set_anchors_preset(preset)
	p.offset_left=offset.x
	p.offset_top=offset.y
	p.offset_right=offset.z
	p.offset_bottom=offset.w
	return p

func vertical(parent:Control,space:int=7)->VBoxContainer:
	var v:=VBoxContainer.new()
	v.add_theme_constant_override("separation",space)
	parent.add_child(v)
	return v

func horizontal(parent:Control,space:int=5)->HBoxContainer:
	var h:=HBoxContainer.new()
	h.add_theme_constant_override("separation",space)
	parent.add_child(h)
	return h

func bar(parent:Control,color:Color,caption:String)->ProgressBar:
	var row:=horizontal(parent,6)
	var label:=text_label(caption,13,Color("#bdcbd0"))
	label.custom_minimum_size.x=54
	row.add_child(label)
	var b:=ProgressBar.new()
	b.custom_minimum_size=Vector2(70,12)
	b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	b.show_percentage=false
	b.add_theme_stylebox_override("fill",style(color,color,4))
	row.add_child(b)
	return b

func build(is_mobile:bool,mode:String="auto")->void:
	mobile=is_mobile
	control_mode=mode
	ui_theme=build_theme()
	root=Control.new()
	root.theme=ui_theme
	root.mouse_filter=Control.MOUSE_FILTER_IGNORE
	add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	top_left=panel_at(Control.PRESET_TOP_LEFT,Vector4(10,10,290,168))
	var tl:=vertical(top_left,3)
	status_label=text_label("",15,Color("#efdbad"))
	status_label.max_lines_visible=2
	tl.add_child(status_label)
	health_bar=bar(tl,Color("#bc6660"),"HP")
	mana_bar=bar(tl,Color("#639fc2"),"MP")
	xp_bar=bar(tl,Color("#cba269"),"XP")
	stamina_bar=bar(tl,Color("#82b68d"),"Силы")
	stamina_text=text_label("",13,Color("#c9d6c3"))
	tl.add_child(stamina_text)
	party_text=text_label("",13,Color("#9fd5c9"))
	party_text.max_lines_visible=2
	tl.add_child(party_text)

	menu_bar=panel_at(Control.PRESET_TOP_RIGHT,Vector4(-540,10,-10,76))
	category_grid=GridContainer.new()
	category_grid.columns=4
	category_grid.add_theme_constant_override("h_separation",5)
	category_grid.add_theme_constant_override("v_separation",5)
	menu_bar.add_child(category_grid)
	for entry in [["hero","♙  Герой"],["party","♟  Отряд"],["world","◆  Мир"],["system","☰  Меню"]]:
		var key:String=entry[0]
		var b:=button(entry[1],func():action_requested.emit("menu:"+key))
		b.custom_minimum_size=Vector2(105,76 if mobile else 44)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		category_grid.add_child(b)
		category_buttons[key]=b

	top_right=panel_at(Control.PRESET_TOP_RIGHT,Vector4(-360,85,-10,182))
	var tr:=vertical(top_right,3)
	tr.add_child(text_label("ЖУРНАЛ  ·  M",13,Color("#d9c18d")))
	quest_label=text_label("",14)
	quest_label.max_lines_visible=3
	tr.add_child(quest_label)

	crosshair=text_label("+",26,Color("#f1daad"))
	crosshair.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	crosshair.vertical_alignment=VERTICAL_ALIGNMENT_CENTER
	root.add_child(crosshair)
	crosshair.set_anchors_preset(Control.PRESET_CENTER)
	crosshair.offset_left=-18
	crosshair.offset_right=18
	crosshair.offset_top=-20
	crosshair.offset_bottom=20

	bottom=panel_at(Control.PRESET_BOTTOM_RIGHT,Vector4(-630,-238,-10,-10))
	var v:=vertical(bottom,4)
	target_label=text_label("Подойди к Радану. E — взаимодействие",17,Color("#f1d89e"))
	target_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	target_label.max_lines_visible=2
	v.add_child(target_label)
	combat_label=text_label("",14,Color("#f4bca3"))
	combat_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	combat_label.max_lines_visible=2
	v.add_child(combat_label)
	message_label=text_label("WASD · Shift — бег · ЛКМ — удар · E · I · K · Esc",14,Color("#bcd0cf"))
	message_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	message_label.max_lines_visible=2
	v.add_child(message_label)
	action_grid=GridContainer.new()
	action_grid.columns=3 if mobile else 4
	action_grid.add_theme_constant_override("h_separation",5)
	action_grid.add_theme_constant_override("v_separation",5)
	v.add_child(action_grid)
	var specs:=[["interact","E · Действие"],["attack","1 · Удар"],["dodge","Пробел · Уворот"],["skill","2 · Навык"],["guard","3 · Защита"],["potion","4 · Зелье"],["ether","6 · Мана"],["retreat","5 · Отступить"]]
	for pair in specs:
		var id:String=pair[0]
		var label:String=pair[1]
		if mobile:label=label.get_slice("·",1).strip_edges()
		var b:=button(label,func():action_requested.emit(id))
		b.custom_minimum_size=Vector2(82,78 if mobile else 42)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		action_grid.add_child(b)
		buttons[id]=b
	# Keep all utility actions reachable through their dedicated sections.
	touch_controls=panel_at(Control.PRESET_BOTTOM_LEFT,Vector4(12,-340,282,-12))
	var t:=vertical(touch_controls,4)
	t.add_child(button("Бег / шаг",func():action_requested.emit("run_toggle")))
	mobile_stick=ExpeditionMobileStick.new()
	t.add_child(mobile_stick)
	mobile_stick.custom_minimum_size=Vector2(176,176)
	mobile_dpad=horizontal(t)
	mobile_dpad.hide()
	t.add_child(button("⇄ Движение",func():
		mobile_stick.release()
		mobile_stick.visible=not mobile_stick.visible
		mobile_dpad.visible=not mobile_stick.visible))
	var row:=mobile_dpad
	for dir in [["move_left","A"],["move_forward","W"],["move_back","S"],["move_right","D"]]:
		var move_id:=str(dir[0])
		var b:=Button.new()
		b.text=dir[1]
		b.custom_minimum_size=Vector2(44,74)
		b.focus_mode=Control.FOCUS_NONE
		b.button_down.connect(func():Input.action_press(move_id))
		b.button_up.connect(func():Input.action_release(move_id))
		row.add_child(b)
	touch_controls.visible=mobile

	make_creation()
	dialog=panel_at(Control.PRESET_CENTER,Vector4(-435,-300,435,300))
	var outer:=vertical(dialog,7)
	var header:=horizontal(outer)
	group_back=button("← Раздел",func():
		if not active_group.is_empty():action_requested.emit("menu:"+active_group))
	group_back.hide()
	header.add_child(group_back)
	dialog_title=text_label("",24,Color("#e9cc90"))
	dialog_title.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	header.add_child(dialog_title)
	header.add_child(button("✕",func():close_service()))
	dialog_search=LineEdit.new()
	dialog_search.placeholder_text="Поиск по списку…"
	dialog_search.custom_minimum_size=Vector2(0,55 if mobile else 38)
	dialog_search.text_changed.connect(_filter_cards)
	outer.add_child(dialog_search)
	dialog_search.hide()
	var scroll:=ScrollContainer.new()
	service_scroll=scroll
	scroll.custom_minimum_size=Vector2(0,0)
	scroll.size_flags_vertical=Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode=ScrollContainer.SCROLL_MODE_DISABLED
	outer.add_child(scroll)
	dialog_body=VBoxContainer.new()
	dialog_body.add_theme_constant_override("separation",9)
	dialog_body.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	scroll.add_child(dialog_body)
	dialog_notice=text_label("",14,Color("#e7c98f"))
	dialog_notice.max_lines_visible=3
	outer.add_child(dialog_notice)
	dialog_notice.hide()
	dialog.hide()
	get_window().set_meta("expedition_scale_owner",get_instance_id())
	get_window().size_changed.connect(_resize_canvas)
	root.resized.connect(_layout)
	bottom.minimum_size_changed.connect(func():_layout.call_deferred())
	_resize_canvas()
	_layout()
	show_creation()

func _resize_canvas()->void:
	var win:=get_window()
	if win==null or win.get_meta("expedition_scale_owner",0)!=get_instance_id():return
	var physical:=win.size
	var desired:=Vector2i(640,1120) if physical.y>physical.x else Vector2i(1120,640) if mobile else Vector2i(1280,720)
	if win.content_scale_size!=desired:
		win.content_scale_size=desired
	_layout.call_deferred()

func _exit_tree()->void:
	var win:=get_window()
	if win!=null and win.get_meta("expedition_scale_owner",0)==get_instance_id():
		win.remove_meta("expedition_scale_owner")

func _rect(control:Control,rect:Rect2)->void:
	control.set_anchors_preset(Control.PRESET_TOP_LEFT)
	control.position=rect.position
	control.size=rect.size

func _layout()->void:
	if not is_instance_valid(dialog):return
	var viewport:=root.size
	if viewport.x<200 or viewport.y<200:return
	portrait=viewport.y>viewport.x
	var margin:=10.0
	var width:=viewport.x
	var height:=viewport.y
	var stats_width:=minf(278.0,width*0.41)
	_rect(top_left,Rect2(margin,margin,stats_width,172))
	var menu_width:=minf(550.0,width-stats_width-margin*3)
	category_grid.columns=2 if portrait or menu_width<450 else 4
	var menu_height:=177.0 if category_grid.columns==2 and mobile else 112.0 if category_grid.columns==2 else 94.0 if mobile else 62.0
	_rect(menu_bar,Rect2(width-margin-menu_width,margin,menu_width,menu_height))
	_rect(top_right,Rect2(width-margin-minf(menu_width,350),menu_height+margin*2,minf(menu_width,350),94))
	var bottom_width:=minf(620.0,width-(235 if mobile else 20)-margin*2) if mobile else minf(720.0,width*0.70)
	var action_x:=width-margin-bottom_width if mobile else (width-bottom_width)*0.5
	action_grid.columns=2 if portrait and mobile else 3 if mobile else 4
	var minimum_bottom:=bottom.get_combined_minimum_size().y
	_rect(bottom,Rect2(action_x,height-minimum_bottom-margin,bottom_width,minimum_bottom))
	var touch_height:=touch_controls.get_combined_minimum_size().y
	_rect(touch_controls,Rect2(margin,height-touch_height-margin,216,touch_height))
	var modal_width:=minf(width-2*margin,900)
	var modal_height:=height-2*margin if portrait else minf(height-2*margin,660)
	_rect(dialog,Rect2((width-modal_width)*0.5,(height-modal_height)*0.5,modal_width,modal_height))
	var create_width:=minf(width-2*margin,780)
	var create_height:=height-2*margin if portrait else minf(height-2*margin,682)
	_rect(creation,Rect2((width-create_width)*0.5,(height-create_height)*0.5,create_width,create_height))

func make_creation()->void:
	creation=panel_at(Control.PRESET_CENTER,Vector4(-390,-335,390,335))
	var scroll:=ScrollContainer.new()
	scroll.horizontal_scroll_mode=ScrollContainer.SCROLL_MODE_DISABLED
	creation.add_child(scroll)
	var c:=vertical(scroll,9)
	c.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	var title:=text_label("ПЕЧАТЬ ГЛУБИН",36,Color("#f0d7a2"))
	title.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	c.add_child(title)
	var subtitle:=text_label("GODOT 4.8  /  ВЕРСИЯ 0.15 · WEB + ANDROID",16,Color("#bccecb"))
	subtitle.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	c.add_child(subtitle)
	c.add_child(text_label("Создай героя. Можно начать с катакомб или охотничьих угодий, тренироваться, развиваться и вернуться к сюжетным заданиям. Сохранения браузерной RPG не заменяются.",17))
	var control_row:=horizontal(c,8)
	control_row.add_child(text_label("Управление",15,Color("#d6c498")))
	var controls:=OptionButton.new()
	controls.custom_minimum_size=Vector2(220,43)
	for pair in [["auto","Автоматически"],["desktop","Клавиатура + мышь"],["mobile","Сенсорный экран"]]:
		controls.add_item(pair[1])
		controls.set_item_metadata(controls.item_count-1,pair[0])
		if pair[0]==control_mode: controls.select(controls.item_count-1)
	controls.item_selected.connect(func(_i):layout_requested.emit(str(controls.get_selected_metadata())))
	control_row.add_child(controls)
	c.add_child(text_label("Имя героя",15,Color("#d6c498")))
	name_field=LineEdit.new()
	name_field.max_length=24
	name_field.text="Арден"
	name_field.custom_minimum_size=Vector2(0,44)
	c.add_child(name_field)
	var row:=horizontal(c,10)
	var r:=vertical(row)
	r.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	r.add_child(text_label("Раса",15))
	race_select=OptionButton.new()
	race_select.custom_minimum_size=Vector2(0,43)
	for id in ExpeditionState.RACES:
		race_select.add_item(ExpeditionState.RACES[id].name)
		race_select.set_item_metadata(race_select.item_count-1,id)
	r.add_child(race_select)
	var cl:=vertical(row)
	cl.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	cl.add_child(text_label("Класс",15))
	class_select=OptionButton.new()
	class_select.custom_minimum_size=Vector2(0,43)
	for id in ExpeditionState.CLASSES:
		class_select.add_item(ExpeditionState.CLASSES[id].name)
		class_select.set_item_metadata(class_select.item_count-1,id)
	cl.add_child(class_select)
	preview_label=text_label("",19,Color("#d7d2bb"))
	c.add_child(preview_label)
	race_select.item_selected.connect(func(_i):update_creation_preview())
	class_select.item_selected.connect(func(_i):update_creation_preview())
	update_creation_preview()
	c.add_child(button("Начать новый поход",func():
		if ExpeditionSave.exists():
			var confirmation:=ConfirmationDialog.new()
			confirmation.title="Новый поход"
			confirmation.dialog_text="Новый герой заменит локальное сохранение. Сначала можно перенести старый поход в отдельный код."
			confirmation.ok_button_text="Начать новый"
			root.add_child(confirmation)
			confirmation.confirmed.connect(func():new_requested.emit(name_field.text,str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata())))
			confirmation.confirmed.connect(confirmation.queue_free)
			confirmation.canceled.connect(confirmation.queue_free)
			confirmation.popup_centered()
		else:
			new_requested.emit(name_field.text,str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata()))))
	c.add_child(button("Продолжить сохранение Godot",func():resume_requested.emit(),not ExpeditionSave.exists()))
	c.add_child(button("Личный кабинет · облачные сохранения",func():action_requested.emit("cloud")))
	if OS.get_name()=="Android" and not OS.has_feature("web"):
		c.add_child(button("Android · обновление приложения",func():action_requested.emit("android_update")))
	c.add_child(button("Перенос сохранения между устройствами",func():action_requested.emit("transfer")))
	c.add_child(button("Совместный поход · отдельный сервер",func():get_tree().change_scene_to_file("res://scenes/network_lab.tscn")))
	if OS.has_feature("web") or OS.has_feature("mobile"):
		c.add_child(text_label("Одиночная игра работает без аккаунта. Совместный поход требует отдельно настроенного WSS-сервера.",14,Color("#b7c8c0")))
	c.add_child(text_label("ПК: WASD, Shift, ЛКМ, E, I, K, клавиши 1–6. Смартфон: экранные кнопки, свайп обзор; удобнее горизонтально.",15,Color("#9eb6b7")))

func update_creation_preview()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Арден",str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata()))
	var t:=s.stats()
	preview_label.text="%d HP  ·  %d MP  ·  АТК %d  ·  ЗАЩ %d\nНавык: %s (%d MP)"%[t.hp,t.mp,t.atk,t.def,ExpeditionState.CLASSES[s.class_id].skill,ExpeditionState.CLASSES[s.class_id].cost]

func set_game_layers(value:bool)->void:
	top_left.visible=value
	top_right.visible=value
	menu_bar.visible=value
	bottom.visible=value
	crosshair.visible=value
	touch_controls.visible=value and mobile

func show_creation()->void:
	game_visible=false
	service_open=false
	creation.show()
	set_game_layers(false)
	dialog.hide()

func show_game()->void:
	game_visible=true
	service_open=false
	creation.hide()
	dialog.hide()
	set_game_layers(true)

func notify(message:String)->void:
	message_label.text=message
	if service_open and is_instance_valid(dialog_notice):
		dialog_notice.text=message
		dialog_notice.visible=not message.is_empty()

func refresh(s:ExpeditionState,target:Dictionary)->void:
	var t:=s.stats()
	status_label.text="%s · ур. %d\n%d ◉%s"%[s.hero_name,s.level,s.gold,"  ★ "+str(s.points) if s.points>0 else ""]
	health_bar.max_value=t.hp
	health_bar.value=s.hp
	health_bar.tooltip_text="%d/%d HP"%[s.hp,t.hp]
	mana_bar.max_value=t.mp
	mana_bar.value=s.mp
	mana_bar.tooltip_text="%d/%d MP"%[s.mp,t.mp]
	xp_bar.max_value=s.xp_need()
	xp_bar.value=s.xp
	xp_bar.tooltip_text="%d/%d XP · очки %d"%[s.xp,s.xp_need(),s.points]
	quest_label.text="Поговори с капитаном Раданом." if s.quest==0 else "Сундук: %s  ·  Страж: %s\n%s"%["✓" if s.chest_opened else "—","✓" if s.gate_open() else "—","Вернись к Раданy." if s.quest_ready() else "Открой печать." if s.quest==1 else "✓ Поручение завершено!"]
	if s.region=="highlands":
		quest_label.text="Северный перевал · "+s.clock_label()+"\nМеста "+str(s.highland_sites.size())+"/3 · Великан "+("повержен" if s.highland_boss else "жив")
	elif s.region=="wilds":
		var lines:PackedStringArray=["Лесные угодья · "+str(s.field_discoveries.size())+"/"+str(ExpeditionState.LOCATIONS.size())+" мест",s.clock_label()]
		for kind in ExpeditionState.HUNTS:
			if s.contracts[kind].active:
				lines.append(ExpeditionState.HUNTS[kind].title+" "+str(s.contracts[kind].count)+"/"+str(ExpeditionState.HUNTS[kind].need))
		if lines.size()==2:
			lines.append("Возьми контракт у Эрвина")
		quest_label.text="\n".join(lines)
	elif s.region=="frontier":
		quest_label.text="Речная Гавань → Железный Дозор
Кузнец %d/2 · Травница %d/2
Голем %s · Ворота %s"%[s.smith_stage,s.herb_stage,"✓" if s.enemy_hp.golem==0 else "—","✓" if s.city_unlocked() else "закрыты"]
	elif s.region=="crypt":
		quest_label.text="Крипта Забытых · руны %d/3\nНадписи %d/3 · врата %s"%[s.deep_runes,s.deep_clues.size(),"открыты" if s.deep_gate_open() else "закрыты"]
	elif s.won:
		quest_label.text="Печать разрушена. Дорога в Гавань открыта."
	var fighting:=not s.active_enemy.is_empty()
	combat_label.visible=fighting
	for key in category_buttons:category_buttons[key].disabled=fighting
	category_buttons.hero.text="♙  Герой  ★" if s.points>0 else "♙  Герой"
	# Exploration has three permanent actions; the battle palette expands in place.
	buttons.interact.visible=not fighting
	buttons.dodge.visible=not fighting
	buttons.retreat.visible=fighting
	buttons.skill.visible=fighting or s.is_field_region()
	buttons.guard.visible=fighting or s.is_field_region()
	buttons.potion.visible=fighting or (s.quantity("potion")>0 and s.hp<t.hp)
	buttons.ether.visible=fighting or (s.quantity("ether")>0 and s.mp<t.mp)
	if fighting:
		var e:Dictionary=ExpeditionState.ENEMIES[s.active_enemy]
		var p:=s.combat_preview("skill")
		combat_label.text="%s · %d/%d HP · %s · слабость: %s"%[e.name,s.enemy_hp[s.active_enemy],e.hp,s.intent(),ExpeditionState.SCHOOLS[e.weak[0]]]
		target_label.text="БОЙ · d20 | Навык: %s · ~%d урона · %d MP"%[ExpeditionState.CLASSES[s.class_id].skill,p.damage,p.cost]
	else:
		target_label.text=str(target.get("title","Исследуй дорогу и поселения · E" if s.region=="frontier" else "Исследуй катакомбы · E у объекта"))
	buttons.interact.disabled=fighting or target.is_empty()
	buttons.attack.disabled=false
	buttons.attack.text=("Атака" if fighting else "Замах") if mobile else ("1 · Атака" if fighting else "1 · Замах")
	buttons.skill.disabled=(not fighting and not s.is_field_region()) or s.mp<int(ExpeditionState.CLASSES[s.class_id].cost)
	buttons.guard.disabled=false
	if buttons.has("dodge"):
		buttons.dodge.disabled=fighting
	buttons.retreat.disabled=not fighting
	buttons.potion.disabled=s.quantity("potion")==0 or s.hp>=t.hp
	buttons.ether.disabled=s.quantity("ether")==0 or s.mp>=t.mp
	buttons.potion.text=("Зелье ×" if mobile else "4 · Зелье ×")+str(s.quantity("potion"))
	buttons.ether.text=("Мана ×" if mobile else "6 · Мана ×")+str(s.quantity("ether"))

func clear_service(title:String)->void:
	release_inputs()
	var previous_scroll:=service_scroll.scroll_vertical if service_open and dialog_title.text==title else 0
	var filter:=dialog_search.text if service_open and dialog_title.text==title else ""
	service_open=true
	set_game_layers(false)
	if not game_visible:creation.hide()
	dialog_title.text=title
	group_back.visible=not active_group.is_empty() and title!=group_home_title
	searchable_cards.clear()
	dialog_search.hide()
	dialog_search.text=filter
	dialog_notice.hide()
	dialog_notice.text=""
	for child in dialog_body.get_children():
		dialog_body.remove_child(child)
		child.queue_free()
	dialog.show()
	service_scroll.set_deferred("scroll_vertical",previous_scroll)

func set_sound_enabled(enabled:bool)->void:
	settings_sound_enabled=enabled
	if is_instance_valid(sound_button):
		sound_button.text="Звук включён" if enabled else "Звук выключен"

func open_group(group:String,s:ExpeditionState,sound:bool,building:bool)->void:
	active_group=group
	group_home_title={"hero":"♙ Герой","party":"♟ Отряд","world":"◆ Мир","system":"☰ Система"}.get(group,"")
	match group:
		"hero":
			clear_service("♙ Герой")
			var stats:=s.stats()
			add_text("%s · уровень %d · %d золота"%[s.hero_name,s.level,s.gold],22)
			add_text("%s · %s | АТК %d · ЗАЩ %d"%[ExpeditionState.RACES[s.race_id].name,ExpeditionState.CLASSES[s.class_id].name,stats.atk,stats.def])
			add_action("Рюкзак · экипировка и припасы (I)","inventory")
			add_action("Характеристики и таланты (K) · очки "+str(s.points),"skills")
			add_text("Ремесленные профессии",19,Color("#d6c498"))
			for role in ExpeditionCrafting.ROLES:
				add_text(ExpeditionCrafting.ROLE_NAMES[role]+" · ранг "+str(s.crafting.rank(role))+"/5",15)
			add_text("Рецепты доступны у мастеров и на ремесленных алтарях.",14)
		"party":
			clear_service("♟ Отряд")
			for role in ["guardian","mystic"]:
				add_text(ExpeditionCompanion.NAMES[role]+" · "+s.ally_status(role),19)
			add_action("Спутники · контракты, поручения и навыки (P)","party")
		"world":
			clear_service("◆ Мир")
			add_text(quest_label.text,18)
			add_action("Карта и журнал заданий (M)","map")
			add_action("Строительство (B)","build",s.region!="wilds")
			if building:add_action("Отменить строительство (X)","cancel_build")
		"system":
			clear_service("☰ Система")
			add_action("Сохранить поход (F5)","save")
			add_action("Личный кабинет и облачные слоты","cloud")
			add_action("Перенос сохранения между устройствами","transfer")
			if OS.get_name()=="Android" and not OS.has_feature("web"):
				add_action("Проверить обновления Android","android_update")
			sound_button=button("",func():action_requested.emit("sound"))
			dialog_body.add_child(sound_button)
			set_sound_enabled(sound)
			add_text("ПК: WASD, Shift, ЛКМ, E, I, K, P, M. На смартфоне — джойстик и свайп. Меню открываются через четыре значка в верхнем углу.",15)
		_:close_service()

func update_party(s:ExpeditionState)->void:
	var info:PackedStringArray=[]
	for role in ["guardian","mystic"]:
		if s.ally_active(role):
			info.append(ExpeditionCompanion.NAMES[role]+" "+str(s.ally_rank(role))+" ур.")
	party_text.text=" · ".join(info) if not info.is_empty() else "Отряд пуст · ♟"

func update_stamina(value:float,maximum:float,running:bool)->void:
	stamina_bar.max_value=maximum
	stamina_bar.value=value
	stamina_text.text="%d/%d · %s"%[value,maximum,"Бег" if running else "Шаг"]

func add_tabs(values:Array,selected:String,prefix:String="filter:")->void:
	var row:=GridContainer.new()
	row.columns=2 if portrait else 4
	row.add_theme_constant_override("h_separation",4)
	row.add_theme_constant_override("v_separation",4)
	dialog_body.add_child(row)
	for pair in values:
		var id:String=pair[1]
		var b:=button(pair[0],func():action_requested.emit(prefix+id),id==selected)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		row.add_child(b)

func add_inventory(s:ExpeditionState,category:String)->void:
	var grid:=GridContainer.new()
	grid.columns=1 if portrait else 2
	grid.add_theme_constant_override("h_separation",10)
	grid.add_theme_constant_override("v_separation",10)
	dialog_body.add_child(grid)
	var count:int=0
	for id in s.inventory:
		var item:Dictionary=ExpeditionState.ITEMS[id]
		if category!="all" and item.type!=category:
			continue
		count+=1
		var card:=PanelContainer.new()
		card.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		card.add_theme_stylebox_override("panel",style(Color("#1a2930"),Color("#53645b"),8))
		grid.add_child(card)
		_register_search(card,item.name+" "+item.desc)
		var box:=vertical(card,4)
		var heading:=horizontal(box,5)
		var badge:=text_label({"weapon":"⚔","armor":"⬟","supply":"✚","material":"◆","tool":"⚒","accessory":"◇"}[item.type],25,Color("#ddc68b"))
		heading.add_child(badge)
		var title:=text_label(item.name+" ×"+str(s.quantity(id)),18,Color("#eddaa7"))
		title.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		heading.add_child(title)
		box.add_child(text_label(item.desc,15,Color("#bfcdcd")))
		var equipped:bool=id in [s.weapon,s.armor,s.accessory]
		if item.type=="accessory":
			var old:Dictionary=ExpeditionState.ITEMS.get(s.accessory,{})
			var attack_delta:int=int(item.get("atk",0))-int(old.get("atk",0))
			var defense_delta:int=int(item.get("def",0))-int(old.get("def",0))
			box.add_child(text_label("Надето" if equipped else "%+d АТК · %+d ЗАЩ"%[attack_delta,defense_delta],15,Color("#8ac89b")))
			box.add_child(button("Надето" if equipped else "Надеть",func():action_requested.emit("equip:"+id),equipped))
		elif item.type in ["weapon","armor"]:
			var key:="atk" if item.type=="weapon" else "def"
			var old_item:String=s.weapon if item.type=="weapon" else s.armor
			var diff:int=int(item.get(key,0))-int(ExpeditionState.ITEMS.get(old_item,{}).get(key,0))
			box.add_child(text_label("Надето" if equipped else ("%+d к текущему "+("урону" if key=="atk" else "защите"))%diff,15,Color("#8ac89b") if diff>=0 else Color("#dc9687")))
			box.add_child(button("Надето" if equipped else "Экипировать",func():action_requested.emit("equip:"+id),equipped))
		elif item.type=="supply":
			box.add_child(button("Использовать",func():action_requested.emit("use:"+id)))
		elif item.type=="tool":
			box.add_child(text_label("Используется автоматически при добыче",14))
		else:
			box.add_child(text_label("Материал для ремесла",14))
	if count==0:
		add_text("В этой категории пока пусто.")

func add_text(value:String,size:int=18,color:Color=Color("#e9e9dc"))->void:
	dialog_body.add_child(text_label(value,size,color))

func add_action(label:String,action_id:String,disabled:bool=false)->void:
	dialog_body.add_child(button(label,func():action_requested.emit(action_id),disabled))

func add_row(label:String,description:String,action_text:String,id:String,disabled:bool=false)->void:
	var card:=PanelContainer.new()
	card.add_theme_stylebox_override("panel",style(Color("#1a2930"),Color("#53645b"),8))
	dialog_body.add_child(card)
	_register_search(card,label+" "+description)
	var row:BoxContainer=vertical(card,5) if portrait else horizontal(card,8)
	var info:=vertical(row,2)
	info.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	info.add_child(text_label(label,18,Color("#ebd29c")))
	info.add_child(text_label(description,15,Color("#c3d0ca")))
	var act:=button(action_text,func():action_requested.emit(id),disabled)
	act.custom_minimum_size.x=clampf(float(action_text.length())*9+30,100,240)
	row.add_child(act)

func add_map(map_grid:AStarGrid2D,hero:Vector2i,waypoints:Dictionary={})->void:
	var region:=map_grid.region
	var box:=GridContainer.new()
	box.columns=region.size.x
	box.add_theme_constant_override("h_separation",1)
	box.add_theme_constant_override("v_separation",1)
	for y in range(region.position.y,region.end.y):
		for x in range(region.position.x,region.end.x):
			var cell:=Vector2i(x,y)
			var tile:=ColorRect.new()
			var cell_width:=maxf(3.0,minf(18.0,floorf((dialog.size.x-65)/region.size.x)-1))
			tile.custom_minimum_size=Vector2(cell_width,minf(13,cell_width))
			tile.mouse_filter=Control.MOUSE_FILTER_IGNORE
			tile.color=Color("#e2af59") if cell==hero else Color("#5dc8db") if waypoints.has(cell) else Color("#323a43") if map_grid.is_point_solid(cell) else Color("#859787")
			box.add_child(tile)
	dialog_body.add_child(box)
	add_text("Золото — герой · голубое — выходы и ворота · тёмное — препятствия · зелёное — проходы",14)
	for c in waypoints:
		add_text("◆ "+str(c.x)+", "+str(c.y)+" · "+str(waypoints[c]),14)

func _register_search(card:Control,words:String)->void:
	card.set_meta("search_text",words.to_lower())
	searchable_cards.append(card)
	dialog_search.visible=true
	var needle:=dialog_search.text.strip_edges().to_lower()
	card.visible=needle.is_empty() or words.to_lower().contains(needle)
func _filter_cards(query:String)->void:
	var needle:=query.strip_edges().to_lower()
	for card in searchable_cards:
		if is_instance_valid(card):card.visible=needle.is_empty() or str(card.get_meta("search_text","")).contains(needle)
func _input(event:InputEvent)->void:
	if service_open and event.is_action_pressed("ui_cancel") and not event.is_echo():
		get_viewport().set_input_as_handled()
		close_service()
func close_service()->void:
	service_open=false
	active_group=""
	group_home_title=""
	dialog.hide()
	set_game_layers(game_visible)
	creation.visible=not game_visible
	action_requested.emit("close")


func release_inputs()->void:
	if is_instance_valid(mobile_stick):
		mobile_stick.release()
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right"]:
		if InputMap.has_action(id):Input.action_release(id)

func show_transfer(code:String)->void:
	clear_service("Перенос сохранения · ПК / браузер / Android")
	add_text("Код переносит только одиночный поход. Это не облачная синхронизация и не доступ к аккаунту. Перед заменой сохрани прежний код.")
	transfer_export=TextEdit.new()
	transfer_export.editable=false
	transfer_export.text=code
	transfer_export.custom_minimum_size=Vector2(0,120)
	transfer_export.wrap_mode=TextEdit.LINE_WRAPPING_BOUNDARY
	transfer_export.placeholder_text="Нет сохранённого похода."
	dialog_body.add_child(transfer_export)
	if not code.is_empty():
		dialog_body.add_child(button("Копировать код",func():
			DisplayServer.clipboard_set(code)
			transfer_export.select_all()))
		if OS.has_feature("web"):
			dialog_body.add_child(button("Скачать код в текстовый файл",func():JavaScriptBridge.download_buffer(code.to_utf8_buffer(),"seal-depths-save.txt","text/plain")))
	add_text("Импорт: вставь код с другого устройства",19)
	transfer_input=TextEdit.new()
	transfer_input.custom_minimum_size=Vector2(0,140)
	transfer_input.wrap_mode=TextEdit.LINE_WRAPPING_BOUNDARY
	transfer_input.placeholder_text="SEAL-GODOT-1:..."
	dialog_body.add_child(transfer_input)
	var paste:=button("Вставить из буфера",func():
		var value:=DisplayServer.clipboard_get()
		if value.length()<=ExpeditionSave.PORTABLE_LIMIT:
			transfer_input.text=value)
	dialog_body.add_child(paste)
	dialog_body.add_child(button("Проверить код",func():action_requested.emit("transfer_check")))
	transfer_result=text_label("",16,Color("#e7c98f"))
	dialog_body.add_child(transfer_result)
	transfer_confirm=button("Заменить локальное сохранение",func():action_requested.emit("transfer_apply"),true)
	dialog_body.add_child(transfer_confirm)
	transfer_input.text_changed.connect(func():
		transfer_confirm.disabled=true
		transfer_result.text="")

func transfer_feedback(message:String,valid:bool)->void:
	if is_instance_valid(transfer_result):
		transfer_result.text=message
	if is_instance_valid(transfer_confirm):
		transfer_confirm.disabled=not valid


func cloud_feedback(message:String)->void:
	if is_instance_valid(cloud_status):
		cloud_status.text=message

func show_cloud(account:Dictionary,slots:Array,issued_key:String,has_session:bool,busy:bool,message:String)->void:
	clear_service("Личный кабинет · Печать глубин 3D")
	cloud_status=text_label(message,16,Color("#e7c98f"))
	dialog_body.add_child(cloud_status)
	add_text("Одиночный поход · четыре облачных слота. Это отдельный аккаунт 3D-игры, не старый веб-аккаунт и не комната совместного похода.",16)
	if not has_session:
		add_text("Новый аккаунт",20)
		cloud_name=LineEdit.new()
		cloud_name.placeholder_text="Имя путника"
		cloud_name.max_length=32
		cloud_name.custom_minimum_size=Vector2(0,44)
		dialog_body.add_child(cloud_name)
		add_action("Создать личный кабинет","cloud_register",busy)
		add_text("Вход в существующий аккаунт",20)
		cloud_key=LineEdit.new()
		cloud_key.placeholder_text="SEAL3D-…"
		cloud_key.secret=true
		cloud_key.max_length=71
		cloud_key.custom_minimum_size=Vector2(0,44)
		dialog_body.add_child(cloud_key)
		dialog_body.add_child(button("Вставить ключ",func():cloud_key.text=DisplayServer.clipboard_get().strip_edges().left(71)))
		add_action("Войти по ключу","cloud_login",busy)
		add_text("Ключ выдаётся один раз. Он заменяет пароль. Почта и ChatGPT не нужны. При потере ключа восстановить вход пока невозможно.",15)
	else:
		add_text("Путник: "+str(account.get("displayName","Проверяю…")),22)
		if issued_key!="":
			add_text("СОХРАНИ КЛЮЧ ВХОДА. Он показывается один раз.",19,Color("#f1cb83"))
			var key:=TextEdit.new()
			key.text=issued_key
			key.editable=false
			key.custom_minimum_size=Vector2(0,102)
			key.wrap_mode=TextEdit.LINE_WRAPPING_BOUNDARY
			dialog_body.add_child(key)
			dialog_body.add_child(button("Копировать ключ",func():DisplayServer.clipboard_set(issued_key)))
			add_action("Ключ сохранён","cloud_key_saved",busy)
		add_action("Обновить список","cloud_refresh",busy)
		for entry in slots:
			if typeof(entry)!=TYPE_DICTIONARY:continue
			var n:=int(entry.get("slot",0))
			var hero:Variant=entry.get("hero")
			var caption:="Слот "+str(n)+" · "+("Пусто" if hero==null else str(hero.get("name","Герой"))+" · ур. "+str(hero.get("level",1)))
			add_text(caption,19)
			var row:=horizontal(dialog_body)
			row.add_child(button("Записать поход",func():action_requested.emit("cloud_save:"+str(n)),busy))
			row.add_child(button("Восстановить",func():action_requested.emit("cloud_get:"+str(n)),busy or hero==null))
		add_action("Выйти и отозвать сеанс","cloud_logout",busy)
		add_action("Удалить аккаунт…","cloud_delete",busy)
		add_action("Забыть сеанс на этом устройстве","cloud_forget",busy)
	add_action("Перенос кодом без интернета","transfer",busy)

func cloud_confirmation(text:String,confirm_id:String)->void:
	clear_service("Подтверждение облачного сохранения")
	cloud_status=text_label(text,18,Color("#e7c98f"))
	dialog_body.add_child(cloud_status)
	add_action("Подтвердить",confirm_id)
	add_action("Отмена","cloud_cancel")

func cloud_delete_form()->void:
	clear_service("Удалить аккаунт")
	cloud_status=text_label("Будут безвозвратно удалены аккаунт, все облачные слоты и сеансы. Локальное сохранение останется. Для подтверждения введи личный ключ.",18,Color("#e6a18b"))
	dialog_body.add_child(cloud_status)
	cloud_key=LineEdit.new()
	cloud_key.secret=true
	cloud_key.max_length=71
	cloud_key.placeholder_text="SEAL3D-…"
	cloud_key.custom_minimum_size=Vector2(0,44)
	dialog_body.add_child(cloud_key)
	add_action("Безвозвратно удалить","cloud_confirm_delete")
	add_action("Отмена","cloud_cancel")
