class_name ExpeditionHUD
extends CanvasLayer
signal new_requested(hero:String,race:String,school:String,kingdom:String)
signal resume_requested
signal action_requested(id:String)
signal layout_requested(mode:String)
signal touch_sensitivity_requested(value:float)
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
var kingdom_select:OptionButton
var kingdom_detail:Label
var preview_label:Label
var sound_button:Button
var mobile:bool=false
var full_hints:bool=false
var message_until:int=0
var menu_bar:PanelContainer
var category_grid:GridContainer
var stance_grid:GridContainer
var field_bar:GridContainer
var field_buttons:Array[Button]=[]
var field_target:Button
var tame_button:Button
var stance_buttons:Dictionary={}
var damage_flash:ColorRect
var damage_direction:ExpeditionDamageDirection
var flash_tween:Tween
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
var ui_motion:=ExpeditionUIMotion.new()
var dialog_veil:ColorRect
var dialog_revision:int=0
const MobileArena=preload("res://scripts/mobile_combat_hud.gd")
var mobile_arena:MobileArena
var compact_mobile:bool=true
var touch_sensitivity:float=1.0
var edge_sprint:bool=true
var minimap:ExpeditionUIMinimap
var minimap_enabled:bool=true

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
	t.default_font_size=20 if mobile else 17
	t.set_color("font_color","Label",ExpeditionUIPalette.TEXT)
	t.set_stylebox("panel","PanelContainer",style(Color(0.055,0.10,0.19,0.91),Color("#55769e"),12))
	t.set_stylebox("normal","Button",style(Color("#203a56"),Color("#5689ae"),9))
	t.set_stylebox("hover","Button",style(Color("#2e5673"),Color("#71def4"),9))
	t.set_stylebox("pressed","Button",style(Color("#3a657c"),Color("#a8f4ff"),9))
	t.set_stylebox("disabled","Button",style(Color("#142238"),Color("#384c65"),9))
	t.set_stylebox("focus","Button",ExpeditionUIPalette.box(Color("#ffd36c"),Color(0,0,0,0),9,2))
	t.set_color("font_color","Button",Color("#eef7ff"))
	t.set_color("font_disabled_color","Button",Color("#91a3bd"))
	for type in ["LineEdit","TextEdit","OptionButton"]:
		t.set_stylebox("normal",type,style(Color("#0c172d"),Color("#53769c"),8))
		t.set_stylebox("focus",type,ExpeditionUIPalette.box(Color("#53d6ef"),Color(0,0,0,0),8,2))
		t.set_color("font_color",type,ExpeditionUIPalette.TEXT)
		t.set_color("font_placeholder_color",type,ExpeditionUIPalette.MUTED)
	t.set_stylebox("panel","PopupMenu",style(Color("#14243f"),Color("#6589b5"),10))
	t.set_stylebox("hover","PopupMenu",style(Color("#2b5069"),Color("#63e0e4"),6))
	t.set_color("font_color","PopupMenu",ExpeditionUIPalette.TEXT)
	t.set_stylebox("background","ProgressBar",style(Color("#0b1425"),Color("#526f96"),4))
	t.set_stylebox("fill","ProgressBar",style(ExpeditionUIPalette.JADE,ExpeditionUIPalette.JADE,4))
	t.set_stylebox("scroll","VScrollBar",ExpeditionUIPalette.box(Color("#1b2940"),Color("#102035"),5))
	t.set_stylebox("grabber","VScrollBar",ExpeditionUIPalette.box(Color("#568bad"),Color("#3e7d9d"),5))
	t.set_constant("separation","VBoxContainer",8)
	return t

func text_label(value:String,size:int=18,color:Color=ExpeditionUIPalette.TEXT)->Label:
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
	b.custom_minimum_size=Vector2(70,68 if mobile else 44)
	b.tooltip_text=label
	b.clip_text=true
	b.text_overrun_behavior=TextServer.OVERRUN_TRIM_ELLIPSIS
	b.disabled=disabled
	b.focus_mode=Control.FOCUS_NONE
	b.pressed.connect(fn)
	ui_motion.wire_button(b)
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
	compact_mobile=ExpeditionSave.read_compact_mobile()
	minimap_enabled=ExpeditionSave.read_minimap()
	touch_sensitivity=ExpeditionSave.read_touch_sensitivity()
	edge_sprint=ExpeditionSave.read_edge_sprint()
	ui_motion.read_preference()
	ui_theme=build_theme()
	root=Control.new()
	root.theme=ui_theme
	root.mouse_filter=Control.MOUSE_FILTER_IGNORE
	add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	damage_flash=ColorRect.new()
	damage_flash.color=Color(0.65,0.03,0.02,0)
	damage_flash.mouse_filter=Control.MOUSE_FILTER_IGNORE
	root.add_child(damage_flash)
	damage_flash.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	damage_direction=ExpeditionDamageDirection.new()
	root.add_child(damage_direction)
	damage_direction.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	top_left=panel_at(Control.PRESET_TOP_LEFT,Vector4(10,10,290,168))
	var tl:=vertical(top_left,3)
	status_label=text_label("",15,Color("#efdbad"))
	status_label.max_lines_visible=2
	tl.add_child(status_label)
	health_bar=bar(tl,ExpeditionUIPalette.RUBY,"HP")
	mana_bar=bar(tl,ExpeditionUIPalette.AQUA,"MP")
	xp_bar=bar(tl,ExpeditionUIPalette.GOLD,"XP")
	stamina_bar=bar(tl,ExpeditionUIPalette.JADE,"Силы")
	stamina_text=text_label("",13,Color("#c9d6c3"))
	tl.add_child(stamina_text)
	party_text=text_label("",13,Color("#9fd5c9"))
	party_text.max_lines_visible=2
	tl.add_child(party_text)

	menu_bar=panel_at(Control.PRESET_TOP_RIGHT,Vector4(-540,10,-10,76))
	category_grid=GridContainer.new()
	category_grid.columns=6
	category_grid.add_theme_constant_override("h_separation",5)
	category_grid.add_theme_constant_override("v_separation",5)
	menu_bar.add_child(category_grid)
	for entry in [["hero","Герой","menu:hero"],["inventory","Рюкзак","inventory"],["map","Карта","map"],["party","Отряд","menu:party"],["world","Мир","menu:world"],["system","Меню","menu:system"]]:
		var key:String=entry[0]
		var action:String=entry[2]
		var b:=button(entry[1],func():action_requested.emit(action))
		b.custom_minimum_size=Vector2(80,66 if mobile else 46)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		b.icon=ExpeditionUIPalette.icon(key,ExpeditionUIPalette.color(key))
		b.add_theme_constant_override("icon_max_width",21)
		b.expand_icon=true
		b.add_theme_font_size_override("font_size",15 if mobile else 15)
		ExpeditionUIPalette.paint(b,ExpeditionUIPalette.color(key))
		category_grid.add_child(b)
		category_buttons[key]=b
	stance_grid=GridContainer.new()
	stance_grid.columns=4
	stance_grid.add_theme_constant_override("h_separation",5)
	stance_grid.add_theme_constant_override("v_separation",5)
	menu_bar.add_child(stance_grid)
	for id in ExpeditionState.STANCES:
		var b:=button(str(ExpeditionState.STANCES[id].name),func():action_requested.emit("stance:"+id))
		b.custom_minimum_size=Vector2(80,66 if mobile else 44)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		b.toggle_mode=true
		stance_grid.add_child(b)
		stance_buttons[id]=b
		ExpeditionUIPalette.paint(b,ExpeditionUIPalette.color("attack" if id=="assault" else "guard" if id=="defense" else "skill" if id=="precision" else "hero"))
	stance_grid.hide()

	top_right=panel_at(Control.PRESET_TOP_RIGHT,Vector4(-360,85,-10,182))
	var tr:=vertical(top_right,3)
	tr.add_child(text_label("ЖУРНАЛ  ·  M",13,Color("#d9c18d")))
	quest_label=text_label("",14)
	quest_label.max_lines_visible=3
	tr.add_child(quest_label)
	field_bar=GridContainer.new()
	field_bar.columns=2
	field_bar.add_theme_constant_override("h_separation",4)
	field_bar.add_theme_constant_override("v_separation",4)
	tr.add_child(field_bar)
	for idx in range(2):
		var b:=button("Приём",func():action_requested.emit("field_ability_"+str(idx+1)))
		b.custom_minimum_size=Vector2(105,62 if mobile else 40)
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		field_bar.add_child(b)
		field_buttons.append(b)
	field_target=button("Цель · Tab",func():action_requested.emit("target_lock"))
	field_target.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	field_bar.add_child(field_target)
	tame_button=button("Приручить",func():action_requested.emit("pet_tame"))
	tame_button.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	field_bar.add_child(tame_button)
	field_bar.hide()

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
		b.icon=ExpeditionUIPalette.icon(id,ExpeditionUIPalette.color(id))
		b.expand_icon=true
		b.add_theme_constant_override("icon_max_width",24)
		ExpeditionUIPalette.paint(b,ExpeditionUIPalette.color(id),id=="attack")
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
	if mobile:
		mobile_arena=MobileArena.new()
		root.add_child(mobile_arena)
		mobile_arena.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		mobile_arena.build()
		mobile_arena.set_edge_sprint(edge_sprint)
		mobile_arena.action_requested.connect(func(id:String):action_requested.emit(id))
		mobile_arena.hide()

	minimap=ExpeditionUIMinimap.new()
	minimap.name="LocalMinimap"
	root.add_child(minimap)
	minimap.hide()
	make_creation()
	dialog_veil=ColorRect.new()
	dialog_veil.name="DialogVeil"
	dialog_veil.color=Color(.015,.025,.042,0)
	dialog_veil.mouse_filter=Control.MOUSE_FILTER_IGNORE
	root.add_child(dialog_veil)
	dialog_veil.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	dialog_veil.hide()
	dialog=panel_at(Control.PRESET_CENTER,Vector4(-435,-300,435,300))
	dialog.name="AdventureDialog"
	var frame:=style(Color(.043,.075,.15,.98),Color("#69b6d6"),16)
	frame.shadow_color=Color(.005,.009,.014,.58)
	frame.shadow_size=12
	frame.shadow_offset=Vector2(0,6)
	dialog.add_theme_stylebox_override("panel",frame)
	var outer:=vertical(dialog,7)
	var header:=horizontal(outer)
	group_back=button("← Раздел",func():
		if not active_group.is_empty():action_requested.emit("menu:"+active_group))
	group_back.hide()
	header.add_child(group_back)
	dialog_title=text_label("",24,ExpeditionUIPalette.GOLD)
	dialog_title.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	header.add_child(dialog_title)
	var close:=button("Закрыть  ×",func():close_service())
	close.name="ClosePanel"
	ExpeditionUIPalette.paint(close,ExpeditionUIPalette.AQUA)
	header.add_child(close)
	var divider:=ColorRect.new()
	divider.color=Color("#466e9a")
	divider.custom_minimum_size.y=1
	divider.mouse_filter=Control.MOUSE_FILTER_IGNORE
	outer.add_child(divider)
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
	if mobile:release_inputs()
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
	if is_instance_valid(minimap):
		_rect(minimap,Rect2(12,280 if portrait and mobile and compact_mobile else 112 if mobile and compact_mobile else 250 if mobile else 200,142 if mobile else 166,105 if mobile else 125))
	var margin:=10.0
	var width:=viewport.x
	var height:=viewport.y
	var stats_width:=minf(278.0,width*0.41)
	_rect(top_left,Rect2(margin,margin,stats_width,172))
	var menu_width:=minf(710.0,width-stats_width-margin*3)
	category_grid.columns=2 if portrait or menu_width<360 else 6
	stance_grid.columns=2 if category_grid.columns==2 else 4
	var menu_height:=228.0 if category_grid.columns==2 and mobile else 158.0 if category_grid.columns==2 else 84.0 if mobile else 62.0
	_rect(menu_bar,Rect2(width-margin-menu_width,margin,menu_width,menu_height))
	_rect(top_right,Rect2(width-margin-minf(menu_width,350),menu_height+margin*2,minf(menu_width,350),94))
	var bottom_width:=minf(620.0,width-(235 if mobile else 20)-margin*2) if mobile else minf(720.0,width*0.70)
	var action_x:=width-margin-bottom_width if mobile else (width-bottom_width)*0.5
	action_grid.columns=2 if portrait and mobile else 3 if mobile else 4
	var minimum_bottom:=bottom.get_combined_minimum_size().y
	_rect(bottom,Rect2(action_x,height-minimum_bottom-margin,bottom_width,minimum_bottom))
	var touch_height:=touch_controls.get_combined_minimum_size().y
	_rect(touch_controls,Rect2(margin,height-touch_height-margin,216,touch_height))
	var modal_width:=minf(width-2*margin,1040)
	var modal_height:=height-2*margin if mobile else minf(height-2*margin,680)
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
	var subtitle:=text_label("ПРИКЛЮЧЕНИЕ ЧЕТЫРЁХ ЦАРСТВ  •  0.28",16,Color("#bccecb"))
	subtitle.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	c.add_child(subtitle)
	var resume:=button("Продолжить поход",func():resume_requested.emit(),not ExpeditionSave.exists())
	ExpeditionUIPalette.paint(resume,ExpeditionUIPalette.JADE,true)
	c.add_child(resume)
	c.add_child(button("Личный кабинет · облачные сохранения",func():action_requested.emit("cloud")))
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
	c.add_child(text_label("Присяга царству",17,Color("#d6c498")))
	kingdom_select=OptionButton.new()
	kingdom_select.custom_minimum_size=Vector2(0,44)
	for id in ExpeditionKingdoms.FACTIONS:
		kingdom_select.add_item(ExpeditionKingdoms.KINGDOMS[id].name)
		kingdom_select.set_item_metadata(kingdom_select.item_count-1,id)
	c.add_child(kingdom_select)
	kingdom_detail=text_label("",16,Color("#c1d9d2"))
	c.add_child(kingdom_detail)
	kingdom_select.item_selected.connect(func(_i):update_creation_preview())
	preview_label=text_label("",19,Color("#d7d2bb"))
	c.add_child(preview_label)
	race_select.item_selected.connect(func(_i):update_creation_preview())
	class_select.item_selected.connect(func(_i):update_creation_preview())
	update_creation_preview()
	var start_button:=button("Начать новый поход",func():
		if ExpeditionSave.exists():
			var confirmation:=ConfirmationDialog.new()
			confirmation.title="Новый поход"
			confirmation.dialog_text="Новый герой заменит локальное сохранение. Сначала можно перенести старый поход в отдельный код."
			confirmation.ok_button_text="Начать новый"
			root.add_child(confirmation)
			confirmation.confirmed.connect(func():new_requested.emit(name_field.text,str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata()),str(kingdom_select.get_selected_metadata())))
			confirmation.confirmed.connect(confirmation.queue_free)
			confirmation.canceled.connect(confirmation.queue_free)
			confirmation.popup_centered()
		else:
			new_requested.emit(name_field.text,str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata()),str(kingdom_select.get_selected_metadata())))
	ExpeditionUIPalette.paint(start_button,ExpeditionUIPalette.JADE,true)
	c.add_child(start_button)
	var facts:=vertical(c,6)
	facts.hide()
	var story_button:=button("История мира · читать",func():facts.visible=not facts.visible)
	ExpeditionUIPalette.paint(story_button,ExpeditionUIPalette.VIOLET)
	c.move_child(facts,c.get_child_count()-1)
	c.add_child(story_button)
	c.move_child(story_button,facts.get_index())
	facts.add_child(text_label("ПРОЛОГ · ПЕРЕМИРИЕ ЧЕТЫРЁХ ПЕЧАТЕЙ",20,Color("#d6c498")))
	for paragraph in ExpeditionKingdoms.PROLOGUE:facts.add_child(text_label(paragraph,17))
	facts.add_child(text_label("Создай героя и выбери, какому царству присягнуть. Перемирие не закрывает дороги в другие царства.",17))
	var extra:=vertical(c,7)
	extra.hide()
	var settings_button:=button("Управление и графика",func():extra.visible=not extra.visible)
	ExpeditionUIPalette.paint(settings_button,ExpeditionUIPalette.AQUA)
	c.add_child(settings_button)
	c.move_child(settings_button,extra.get_index())
	var control_row:=horizontal(extra,8)
	control_row.add_child(text_label("Управление",15,Color("#d6c498")))
	var controls:=OptionButton.new()
	controls.custom_minimum_size=Vector2(220,43)
	for pair in [["auto","Автоматически"],["desktop","Клавиатура + мышь"],["mobile","Сенсорный экран"]]:
		controls.add_item(pair[1])
		controls.set_item_metadata(controls.item_count-1,pair[0])
		if pair[0]==control_mode: controls.select(controls.item_count-1)
	controls.item_selected.connect(func(_i):layout_requested.emit(str(controls.get_selected_metadata())))
	control_row.add_child(controls)
	if mobile:
		var hud_mode:=button(compact_caption(),func():pass)
		hud_mode.pressed.connect(func():
			toggle_compact_mobile()
			hud_mode.text=compact_caption())
		extra.add_child(hud_mode)
		add_touch_settings(extra)
	extra.add_child(button("Графика и FPS",func():action_requested.emit("graphics_settings")))
	if OS.get_name()=="Android" and not OS.has_feature("web"):
		c.add_child(button("Android · обновление приложения",func():action_requested.emit("android_update")))
	c.add_child(button("Перенос сохранения между устройствами",func():action_requested.emit("transfer")))
	c.add_child(button("Совместный поход · отдельный сервер",func():get_tree().change_scene_to_file("res://scenes/network_lab.tscn")))
	if OS.has_feature("web") or OS.has_feature("mobile"):
		c.add_child(text_label("Одиночная игра работает без аккаунта. Совместный поход требует отдельно настроенного WSS-сервера.",14,Color("#b7c8c0")))
	c.add_child(text_label("ПК: WASD, Shift, ЛКМ, E, I, K, клавиши 1–6. Смартфон: экранные кнопки, свайп обзор; удобнее горизонтально.",15,Color("#9eb6b7")))

func update_creation_preview()->void:
	var s:=ExpeditionState.new()
	var kingdom:String=str(kingdom_select.get_selected_metadata())
	s.new_hero("Арден",str(race_select.get_selected_metadata()),str(class_select.get_selected_metadata()),kingdom)
	var info:Dictionary=ExpeditionKingdoms.KINGDOMS[kingdom]
	kingdom_detail.text=info.order+" · "+info.brief+"
Царство: "+ExpeditionKingdoms.format_bonuses(info.bonus)+"
Класс: "+ExpeditionKingdoms.format_bonuses(ExpeditionKingdoms.class_bonuses(s.class_id))
	var t:=s.stats()
	preview_label.text="%d HP  ·  %d MP  ·  АТК %d  ·  ЗАЩ %d\nНавык: %s (%d MP)"%[t.hp,t.mp,t.atk,t.def,s.skill_name(),ExpeditionState.CLASSES[s.class_id].cost]
	var attrs:=s.attributes()
	preview_label.text+="\nСила %d · Ловкость %d · Интеллект %d · Зоркость %d"%[attrs.strength,attrs.dexterity,attrs.intelligence,attrs.perception]
	if s.has_bow():preview_label.text+="\nЛук: %.0f м · стреляй до сближения. Tab — выбрать цель."%s.bow_reach()

func set_game_layers(value:bool)->void:
	var compact:=mobile and compact_mobile and is_instance_valid(mobile_arena)
	if is_instance_valid(minimap):minimap.visible=value and minimap_enabled and minimap.grid!=null and not previous_fighting
	top_left.visible=value and not compact
	top_right.visible=value and not compact
	menu_bar.visible=value and not compact
	bottom.visible=value and not compact
	crosshair.visible=value
	touch_controls.visible=value and mobile and not compact
	if is_instance_valid(mobile_arena):
		mobile_arena.visible=value and compact
		if not mobile_arena.visible:mobile_arena.release_inputs()

func compact_caption()->String:
	return "Боевой экран: "+("Компактный" if compact_mobile else "Классический")

func toggle_compact_mobile()->void:
	if not mobile:return
	release_inputs()
	compact_mobile=not compact_mobile
	_layout()
	ExpeditionSave.write_compact_mobile(compact_mobile)
	set_game_layers(game_visible and not service_open)

## Settings only; actual combat controls and movement stay in the player.
func add_touch_settings(parent:Control)->void:
	var row:=horizontal(parent,8)
	var title:=text_label("Скорость обзора",16,Color("#d6c498"))
	title.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	row.add_child(title)
	var sensitivity:=OptionButton.new()
	sensitivity.name="TouchSensitivity"
	sensitivity.custom_minimum_size=Vector2(128,54 if mobile else 42)
	var choices:=[.6,.8,1.0,1.25,1.55,2.0]
	var nearest:=0
	for i in range(choices.size()):
		var value:float=choices[i]
		sensitivity.add_item(str(roundi(value*100))+"%")
		sensitivity.set_item_metadata(i,value)
		if absf(value-touch_sensitivity)<absf(float(choices[nearest])-touch_sensitivity):nearest=i
	sensitivity.select(nearest)
	row.add_child(sensitivity)
	sensitivity.item_selected.connect(func(index:int):
		touch_sensitivity=float(sensitivity.get_item_metadata(index))
		ExpeditionSave.write_touch_sensitivity(touch_sensitivity)
		touch_sensitivity_requested.emit(touch_sensitivity))
	var sprint_switch:=button("Бег за краем стика: "+("вкл." if edge_sprint else "выкл."),func():pass)
	sprint_switch.name="TouchEdgeSprint"
	sprint_switch.pressed.connect(func():
		edge_sprint=not edge_sprint
		ExpeditionSave.write_edge_sprint(edge_sprint)
		if is_instance_valid(mobile_arena):mobile_arena.set_edge_sprint(edge_sprint)
		sprint_switch.text="Бег за краем стика: "+("вкл." if edge_sprint else "выкл."))
	parent.add_child(sprint_switch)
	var help:=text_label("Свайп по свободному экрану — обзор. Потяни джойстик за круг — бег (в компактном режиме).",14,Color("#b9cccb"))
	parent.add_child(help)

func show_creation()->void:
	game_visible=false
	service_open=false
	creation.show()
	set_game_layers(false)
	ui_motion.reset(dialog,dialog_body,dialog_veil)

func show_game()->void:
	game_visible=true
	service_open=false
	creation.hide()
	ui_motion.reset(dialog,dialog_body,dialog_veil)
	set_game_layers(true)

func notify(message:String)->void:
	message_label.text=message
	message_until=Time.get_ticks_msec()+6500
	if is_instance_valid(mobile_arena):mobile_arena.toast(message,message_until)
	if service_open and is_instance_valid(dialog_notice):
		dialog_notice.text=message
		dialog_notice.add_theme_color_override("font_color",Color("#e7c98f"))
		dialog_notice.visible=not message.is_empty()
		if dialog_notice.visible:ui_motion.notice(dialog_notice)

func update_field_bar(s:ExpeditionState,cooldowns:Dictionary,locked:ExpeditionWildMob,tame:ExpeditionWildMob,classic_lock:String="")->void:
	if is_instance_valid(mobile_arena):mobile_arena.sync_field(s,cooldowns,locked,tame,classic_lock)
	var fighting:=not s.active_enemy.is_empty()
	var battle_magic:=not s.battle_magic("magic:0").is_empty() or not s.battle_magic("magic:1").is_empty()
	field_bar.visible=battle_magic if fighting else s.is_field_region() or s.has_bow()
	if not field_bar.visible:return
	for i in range(2):
		field_buttons[i].visible=not s.battle_magic("magic:"+str(i)).is_empty() if fighting else s.is_field_region()
		var a:Dictionary=s.field_spell(i)
		var left:float=0.0 if fighting else float(cooldowns.get(a.id,0.0))
		field_buttons[i].text=(str(i+7)+" · " if not mobile else "")+str(a.name)+(" "+str(ceili(left))+"с" if left>0 else "")
		field_buttons[i].tooltip_text=str(a.desc)+" · "+str(a.cost)+" MP"
		field_buttons[i].disabled=not s.can_battle_magic(i) if fighting else left>0 or s.mp<int(a.cost) or (a.id=="arrow" and not s.has_bow())
	field_target.visible=not fighting
	if fighting:
		tame_button.hide()
		return
	tame_button.visible=s.is_field_region() and is_instance_valid(tame)
	if is_instance_valid(locked) and locked.live:
		quest_label.show()
		quest_label.text=str(ExpeditionState.FIELD_MOBS[locked.kind].name)+" · "+str(locked.health)+"/"+str(ExpeditionState.FIELD_MOBS[locked.kind].hp)+" HP"
		field_target.text="Сменить цель"
	elif s.has_bow() and ExpeditionState.ENEMIES.has(classic_lock) and int(s.enemy_hp.get(classic_lock,0))>0:
		quest_label.show()
		quest_label.text=str(ExpeditionState.ENEMIES[classic_lock].name)+" · "+str(s.enemy_hp[classic_lock])+" HP"
		field_target.text="Сменить цель"
	else:
		field_target.text="Цель · Tab"
		quest_label.visible=full_hints

func sync_minimap(grid:AStarGrid2D,cell:Vector2i,yaw:float,title:String,fighting:bool)->void:
	if not is_instance_valid(minimap):return
	minimap.update_map(grid,cell,yaw,title)
	minimap.visible=game_visible and not service_open and not fighting and minimap_enabled

func hit_feedback(amount:int,angle:float=0.0,critical:bool=false)->void:
	if amount<=0 or not is_instance_valid(damage_flash):return
	if is_instance_valid(damage_direction):
		damage_direction.reduced=ui_motion.reduced
		damage_direction.push(amount,angle,critical)
	if is_instance_valid(flash_tween) and flash_tween.is_running():flash_tween.kill()
	damage_flash.color=Color(0.66,0.035,0.025,0.0 if ui_motion.reduced else clampf(float(amount)/220.0,.035,.095))
	flash_tween=create_tween()
	flash_tween.tween_property(damage_flash,"color:a",0.0,.35)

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
	if s.region=="interior":
		quest_label.text=ExpeditionInteriorRoutes.title(s.interior_origin,s.interior_kind)+" · выход у входной двери"
	elif s.region=="seal_temple":
		quest_label.text="Храм трёх печатей · %d/3 · %s"%[s.temple_record.progress,"босс побеждён" if s.temple_record.boss else "хранитель жив"]
	elif s.region=="legion_fort":
		quest_label.text="Крепость · этап %d/3 · %s"%[s.legion_run.wave,"освобождена" if s.legion_run.finished() else s.legion_run.phase]
	elif ExpeditionRealms.REALMS.has(s.region):
		var progress:Dictionary=s.realm_progress[s.region]
		quest_label.text=ExpeditionRealms.REALMS[s.region].name+" · стражи %d/3"%progress.kills
	elif s.region=="moonwood":
		quest_label.text="Лунолесье · "+s.clock_label()+"\nМеста "+str(s.moon_sites.size())+"/3 · староста (8,14)"
	elif s.region=="obsidian":
		quest_label.text="Обсидиановый храм · дракон "+("повержен" if s.enemy_hp.obsidian_dragon==0 else "жив")+"\nВрата "+("открыты" if s.obsidian_gate_open() else "закрыты")
	elif s.region=="highlands":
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
	var tracked:=s.guilds.tracked(s)
	if not tracked.is_empty() and s.active_enemy.is_empty():
		quest_label.text=tracked[0]+("\nЕщё "+str(tracked.size()-1)+" · Мир → гильдии" if tracked.size()>1 else "\nМир → гильдии")
	var fighting:=not s.active_enemy.is_empty()
	quest_label.visible=full_hints or fighting
	message_label.visible=full_hints or fighting or Time.get_ticks_msec()<message_until
	if game_visible and not service_open:top_right.visible=not (mobile and compact_mobile) and (full_hints or fighting or s.is_field_region() or s.has_bow())
	category_grid.visible=not fighting
	stance_grid.visible=fighting
	for id in stance_buttons:
		stance_buttons[id].set_pressed_no_signal(s.combat_stance==id)
	combat_label.visible=fighting
	for key in category_buttons:category_buttons[key].disabled=fighting
	category_buttons.hero.text="Герой ★" if s.points>0 else "Герой"
	# Exploration has three permanent actions; the battle palette expands in place.
	buttons.interact.visible=not fighting
	buttons.dodge.visible=not fighting
	buttons.retreat.visible=fighting
	buttons.skill.visible=fighting or s.is_field_region() or s.has_bow()
	buttons.guard.visible=fighting or s.is_field_region()
	buttons.potion.visible=fighting or (s.quantity("potion")>0 and s.hp<t.hp)
	buttons.ether.visible=fighting or (s.quantity("ether")>0 and s.mp<t.mp)
	if fighting:
		var e:Dictionary=ExpeditionState.ENEMIES[s.active_enemy]
		var p:=s.combat_preview("skill")
		combat_label.text="%s · %d/%d HP · %s · слабость: %s"%[e.name,s.enemy_hp[s.active_enemy],e.hp,s.intent(),ExpeditionState.SCHOOLS[e.weak[0]]]
		var normal:=s.combat_preview("attack")
		target_label.text="%s · Удар ~%d (%d%%) · Навык ~%d (%d%%), %d MP"%[ExpeditionState.STANCES[s.combat_stance].name,normal.damage,normal.chance,p.damage,p.chance,p.cost]
		if s.has_bow():
			target_label.text="%.1f/%.0f м · %s\nВыстрел ~%d (%d%%) · Навык ~%d (%d%%)"%[s.combat_distance,s.bow_reach(),"Цель видна" if s.combat_visible else "Цель закрыта",normal.damage,normal.chance,p.damage,p.chance]
		quest_label.text="Стойка: "+str(ExpeditionState.STANCES[s.combat_stance].name)+"\nНатиск: риск/урон · Оборона: защита · Точность: шанс"
	else:
		target_label.text=str(target.get("title","Исследуй мир · E у объекта" if full_hints else ""))
		if s.has_bow() and target.is_empty():target_label.text="Лук %.0f м · прицел или захват цели"%s.bow_reach()
	buttons.interact.disabled=fighting or target.is_empty()
	buttons.attack.disabled=fighting and not s.bow_attack_ready()
	buttons.attack.text=("Выстрел" if mobile else "1 · Выстрел") if s.has_bow() else (("Атака" if fighting else "Замах") if mobile else ("1 · Атака" if fighting else "1 · Замах"))
	buttons.skill.disabled=(not fighting and not s.is_field_region() and not s.has_bow()) or s.mp<int(ExpeditionState.CLASSES[s.class_id].cost) or (fighting and not s.bow_attack_ready(true))
	buttons.skill.text=("Меткий" if mobile else "2 · Меткий выстрел") if s.has_bow() and s.class_id=="ranger" else ("Навык" if mobile else "2 · Навык")
	buttons.skill.tooltip_text=s.skill_name()
	buttons.guard.disabled=false
	if buttons.has("dodge"):
		buttons.dodge.disabled=fighting
	buttons.retreat.disabled=not fighting
	buttons.potion.disabled=s.quantity("potion")==0 or s.hp>=t.hp
	buttons.ether.disabled=s.quantity("ether")==0 or s.mp>=t.mp
	buttons.potion.text=("Зелье ×" if mobile else "4 · Зелье ×")+str(s.quantity("potion"))
	buttons.ether.text=("Мана ×" if mobile else "6 · Мана ×")+str(s.quantity("ether"))
	if is_instance_valid(mobile_arena):mobile_arena.sync_snapshot(s,target,quest_label.text if full_hints else "")

func clear_service(title:String)->void:
	release_inputs()
	var was_open:=service_open
	var same_page:=was_open and dialog_title.text==title
	var previous_scroll:=service_scroll.scroll_vertical if same_page else 0
	var filter:=dialog_search.text if same_page else ""
	var old_notice:=dialog_notice.text if same_page and Time.get_ticks_msec()<message_until and dialog_notice.visible else ""
	var old_notice_color:=dialog_notice.get_theme_color("font_color")
	service_open=true
	dialog_revision+=1
	var revision:=dialog_revision
	set_game_layers(false)
	if not game_visible:creation.hide()
	dialog_title.text=title
	group_back.visible=not active_group.is_empty() and title!=group_home_title
	searchable_cards.clear()
	dialog_search.hide()
	dialog_search.text=filter
	dialog_notice.text=old_notice
	dialog_notice.add_theme_color_override("font_color",old_notice_color if not old_notice.is_empty() else Color("#e7c98f"))
	dialog_notice.visible=not old_notice.is_empty()
	dialog_notice.modulate=Color.WHITE
	for child in dialog_body.get_children():
		dialog_body.remove_child(child)
		child.queue_free()
	ui_motion.open(dialog,dialog_body,dialog_veil,was_open)
	_restore_dialog_scroll.call_deferred(revision,previous_scroll)

func _restore_dialog_scroll(revision:int,scroll:int)->void:
	if revision==dialog_revision and service_open:
		service_scroll.scroll_vertical=scroll

func motion_caption()->String:
	return "Анимации интерфейса: "+("Уменьшенные" if ui_motion.reduced else "Полные")

func set_reduced_motion(value:bool,persist:bool=true)->void:
	ui_motion.set_preference(value,persist)
	if service_open:
		ui_motion.open(dialog,dialog_body,dialog_veil,true)
	else:
		ui_motion.reset(dialog,dialog_body,dialog_veil)

## Feedback is emitted only after the actual controller approves or rejects
## a transaction. No animations infer success from a button press.
func feedback_action(action_id:String,ok:bool)->void:
	if not service_open:return
	var parts:=action_id.split(":")
	var verb:String=parts[0] if not parts.is_empty() else ""
	var item_id:String=parts[1] if parts.size()>1 else ""
	var item_name:String=_inventory_name(item_id) if ExpeditionState.ITEMS.has(item_id) else ""
	var caption:=""
	if ok:
		match verb:
			"equip":caption="✓ Экипировано: "+item_name
			"use":caption="✓ Использовано: "+item_name
			"buy","artisan_buy":caption="✓ Куплено: "+item_name
			"sell":caption="✓ Продано: "+item_name
			"craft","prof_craft","process":caption="✓ Изготовлено"
			"train","talent":caption="✓ Навык улучшен"
			_:caption="✓ Действие выполнено"
		if caption.ends_with(": "):caption=caption.trim_suffix(": ")
	else:
		caption="Не выполнено: недостаточно ресурсов или действие недоступно."
	dialog_notice.text=caption
	dialog_notice.add_theme_color_override("font_color",Color("#9ad7ab") if ok else Color("#f0af8d"))
	dialog_notice.visible=true
	message_until=Time.get_ticks_msec()+6500
	ui_motion.notice(dialog_notice)
	# Pulse the card that now reflects the transaction, not the freed old
	# button. This survives immediate inventory rebuilds.
	if ok:
		for card in dialog_body.get_children():
			if card is Control and str(card.get_meta("ui_action_card",""))==action_id:ui_motion.card_feedback(card)
		var grid:=dialog_body.find_child("InventoryItems",true,false)
		if is_instance_valid(grid):
			for card in grid.get_children():
				if card is Control and str(card.get_meta("item_id",""))==item_id:ui_motion.card_feedback(card)
		if verb=="equip":
			var equipment:=dialog_body.find_child("EquipmentSlots",true,false)
			if is_instance_valid(equipment) and ExpeditionState.ITEMS.has(item_id):
				var kind:String=ExpeditionState.ITEMS[item_id].type
				for slot in equipment.get_children():
					if slot is Control and str(slot.get_meta("slot_kind",""))==kind:ui_motion.card_feedback(slot)

func set_sound_enabled(enabled:bool)->void:
	settings_sound_enabled=enabled
	if is_instance_valid(sound_button):
		sound_button.text="Звук включён" if enabled else "Звук выключен"

func group_cards(entries:Array)->void:
	var cards:=GridContainer.new()
	cards.columns=2
	cards.name="SectionCards"
	cards.add_theme_constant_override("h_separation",10)
	cards.add_theme_constant_override("v_separation",10)
	dialog_body.add_child(cards)
	for entry in entries:
		var action:String=entry[2]
		var color:=action_color(action)
		var frame:=PanelContainer.new()
		frame.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		frame.add_theme_stylebox_override("panel",style(ExpeditionUIPalette.INK.lerp(color,.12),color.darkened(.45),12))
		cards.add_child(frame)
		var box:=vertical(frame,5)
		var pick:=button(entry[0],func():action_requested.emit(action),entry[3] if entry.size()>3 else false)
		pick.expand_icon=true
		pick.icon=ExpeditionUIPalette.icon("inventory" if action=="inventory" else "skill" if action.contains("skill") or action.contains("spell") else "map" if action=="map" else "party" if action in ["party","pets"] else "world",color)
		pick.add_theme_constant_override("icon_max_width",28)
		ExpeditionUIPalette.paint(pick,color,true)
		box.add_child(pick)
		box.add_child(text_label(entry[1],14,ExpeditionUIPalette.MUTED))

func open_group(group:String,s:ExpeditionState,sound:bool,building:bool)->void:
	active_group=group
	group_home_title={"hero":"♙ Герой","party":"♟ Отряд","world":"◆ Мир","system":"☰ Система"}.get(group,"")
	match group:
		"hero":
			clear_service("♙ Герой")
			var stats:=s.stats()
			add_text("%s · уровень %d · %d золота"%[s.hero_name,s.level,s.gold],22)
			add_text("%s · %s | АТК %d · ЗАЩ %d"%[ExpeditionState.RACES[s.race_id].name,ExpeditionState.CLASSES[s.class_id].name,stats.atk,stats.def])
			group_cards([["Рюкзак","Экипировка, припасы и материалы · I","inventory"],["Таланты","Характеристики · "+str(s.points)+" свободных очков · K","skills"],["Книга магии","Заклинания и активные приёмы · 7 / 8","spells"],["Царства","Присяга, принадлежность и служба","kingdoms"]])
			add_text("Ремесленные профессии",19,Color("#d6c498"))
			for role in ExpeditionCrafting.ROLES:
				add_text(ExpeditionCrafting.ROLE_NAMES[role]+" · "+("ранг "+str(s.crafting.rank(role))+"/5" if s.profession_attributes().has(role) else "не изучено"),15)
			add_text("Рецепты доступны у мастеров и на ремесленных алтарях.",14)
		"party":
			clear_service("♟ Отряд")
			for role in ["guardian","mystic"]:
				add_text(ExpeditionCompanion.NAMES[role]+" · "+s.ally_status(role),19)
			group_cards([["Спутники","Контракты, поручения и навыки · P","party"],["Питомцы","Призыв, приручение и корм","pets"]])
		"world":
			clear_service("◆ Мир")
			add_text(quest_label.text,18)
			group_cards([["Карта","Атлас, местность и активные задания · M","map"],["Странствия","Поручения и трофеи","adventures"],["Гильдии","Репутация и поручения","guild_journal"],["Царства","Путешествие в дальние земли","realm_journal"],["Подземелья","Храмы, штурмы и испытания","raid_journal"],["Заведения","Таверны, гостиницы и лавки","interior_journal"],["Истории","Открыто "+str(s.travel_stories.size())+"/"+str(ExpeditionStories.STORIES.size()),"story_journal"],["Строительство","Создание построек · B","build",s.region!="wilds"],["Поселение","Жители и производство","settlement",s.region!="wilds"]])
			if building:add_action("Отменить строительство (X)","cancel_build")
		"system":
			clear_service("☰ Система")
			if mobile:dialog_body.add_child(button(compact_caption(),func():
				toggle_compact_mobile()
				open_group("system",s,sound,building)))
			if mobile:add_touch_settings(dialog_body)
			var map_switch:=button("Мини-карта: "+("вкл." if minimap_enabled else "выкл."),func():pass)
			map_switch.pressed.connect(func():
				minimap_enabled=not minimap_enabled
				ExpeditionSave.write_minimap(minimap_enabled)
				map_switch.text="Мини-карта: "+("вкл." if minimap_enabled else "выкл."))
			dialog_body.add_child(map_switch)
			add_action("Подсказки: "+("полные" if full_hints else "минимум"),"hints_toggle")
			var motion_button:=button(motion_caption(),func():
				set_reduced_motion(not ui_motion.reduced)
				# Update the live option without rebuilding the entire menu.
				var option:=dialog_body.get_node_or_null("MotionPreference") as Button
				if is_instance_valid(option):option.text=motion_caption())
			motion_button.name="MotionPreference"
			dialog_body.add_child(motion_button)
			add_action("Графика и FPS","graphics_settings")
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
	if is_instance_valid(mobile_arena):mobile_arena.set_stamina(value,maximum)

func update_mobile_timing(s:ExpeditionState,cooldowns:Dictionary,dodge_left:float,swing_left:float,turn_left:float,guard_left:float,run_mode:bool,building:bool)->void:
	if is_instance_valid(mobile_arena):mobile_arena.sync_timing(s,cooldowns,dodge_left,swing_left,turn_left,guard_left,run_mode,building)

func add_tabs(values:Array,selected:String,prefix:String="filter:")->void:
	var row:=GridContainer.new()
	row.columns=2 if portrait else 4
	row.add_theme_constant_override("h_separation",4)
	row.add_theme_constant_override("v_separation",4)
	dialog_body.add_child(row)
	for pair in values:
		var id:String=pair[1]
		var b:=button(pair[0],func():action_requested.emit(prefix+id),id==selected)
		if id==selected:
			b.add_theme_stylebox_override("disabled",style(Color("#30403c"),Color("#e2c47e"),7))
			b.add_theme_color_override("font_disabled_color",Color("#f1d99f"))
		b.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		row.add_child(b)

# Inventory presentation only: rank labels are inferred from authored gear,
# descriptions and recipes; they never change the underlying campaign rules.
const BAG_KINDS:=["all","weapon","armor","accessory","supply","material","tool"]
const BAG_TYPES:={"all":"Все предметы","weapon":"Оружие","armor":"Броня","accessory":"Украшения","supply":"Припасы","material":"Материалы","tool":"Инструменты"}
const BAG_QUALITY:=["Обычное","Необычное","Редкое","Эпическое","Уникальное"]
const BAG_COLORS:=[Color("#bdc9c4"),Color("#8ac999"),Color("#83bdf9"),Color("#cf9bff"),Color("#f4cc77")]
const BAG_SORT:=["По типу","По названию","По качеству","По количеству","По цене продажи"]
var inventory_selected_id:String=""
var inventory_sort:int=0
var inventory_tiles:bool=true

static func inventory_quality(id:String)->int:
	if not ExpeditionState.ITEMS.has(id):return 0
	var item:Dictionary=ExpeditionState.ITEMS[id]
	var desc:String=str(item.desc).to_lower()
	if desc.contains("единственная награда"):return 4
	if desc.contains("эпическ"):return 3
	var quality:int=2 if desc.contains("редкий материал") else 0
	match str(item.type):
		"weapon":
			var attack:int=int(item.get("atk",0))
			quality=maxi(quality,3 if attack>=11 else 2 if attack>=8 else 1 if attack>=5 else 0)
		"armor":
			var defense:int=int(item.get("def",0))
			quality=maxi(quality,3 if defense>=8 else 2 if defense>=6 else 1 if defense>=4 else 0)
	for recipe in ExpeditionCrafting.RECIPES.values():
		if recipe.output==id:
			var rank:int=int(recipe.rank)
			quality=maxi(quality,2 if rank>=4 else 1 if rank>=2 else 0)
	return quality

# Small original vector silhouettes; shared textures are keyed by icon shape
# and visual quality, so browsing the bag does not repeatedly rasterize art.
var inventory_icons:Dictionary={}

func _inventory_icon(id:String,kind:String)->Texture2D:
	var item:Dictionary=ExpeditionState.ITEMS.get(id,{})
	var quality:=inventory_quality(id)
	var mode:=kind if not item.is_empty() else "empty_"+kind
	match kind:
		"weapon":
			if not item.is_empty():mode="bow" if item.has("bow_range") else str(item.get("school","blade"))
		"supply":
			if id=="ether" or (int(item.get("heal_hp",0))==0 and int(item.get("heal_mp",0))>0):mode="mana"
			elif id=="potion" or (int(item.get("heal_mp",0))==0 and int(item.get("heal_hp",0))>0):mode="healing"
			elif id in ["stew","trail_ration","forest_broth","hunter_roast","mountain_stew","feast"]:mode="food"
		"material":
			if id in ["herb","silverleaf","herb_extract","herb_spice","silver_resin"]:mode="leaf"
			elif id in ["timber","planks","wooden_grip","treated_board"]:mode="wood"
			elif id in ["wolf_meat","dried_meat","wolf_pelt","cured_hide","leather_strip"]:mode="hide"
		"tool":mode=id
		"accessory":
			if id in ["copper_band","ward_ring"]:mode="ring"
			elif id=="sky_wings":mode="wings"
			elif id=="breath_pearl":mode="pearl"
	var key:=mode+":"+str(quality)
	if inventory_icons.has(key):return inventory_icons[key]
	var accent:Color=BAG_COLORS[quality]
	var svg:="<svg xmlns='http://www.w3.org/2000/svg' width='48' height='48' viewBox='0 0 48 48'><rect x='1' y='1' width='46' height='46' rx='7' fill='#"+accent.darkened(.72).to_html(false)+"' stroke='#"+accent.to_html(false)+"' stroke-width='2'/><g stroke='#b8d2ce' stroke-width='1.5' stroke-linejoin='round' stroke-linecap='round'>"
	var shape:=""
	match mode:
		"bow":shape="<path d='M11 7 Q39 24 11 41' fill='none' stroke='#bf9459' stroke-width='5'/><path d='M11 7 L18 24 L11 41 M9 24 H39' fill='none' stroke='#d9dfc6'/><path d='M34 20 L42 24 L34 28Z' fill='#b9ccae'/>"
		"blade","herbal_knife":shape="<path d='M13 33 L31 10 L39 8 L36 17 L20 36Z' fill='#8caeac'/><path d='M19 30 L11 22 L8 25 L25 41 L28 38Z' fill='#bb9e68'/><path d='M13 34 L7 40 L10 43 L17 37Z' fill='#895e42'/>"
		"impact","hatchet":shape="<path d='M13 37 L32 13 L35 16 L17 41Z' fill='#8f674b'/><path d='M19 13 L26 6 L42 17 L35 25Z' fill='#8faeac'/><path d='M23 15 L31 22' fill='none'/>"
		"pierce":shape="<path d='M11 40 L34 14 L37 17 L15 43Z' fill='#916a4b'/><path d='M27 16 L39 5 L42 7 L34 23Z' fill='#bac6bf'/>"
		"fire","light":
			shape="<path d='M15 39 L29 17 L33 19 L19 43Z' fill='#ad8350'/><path d='M30 7 L37 12 L36 21 L27 23 L22 16Z' fill='"+("#df8750" if mode=="fire" else "#f1d987")+"'/><path d='M25 14 L31 10 L34 15 L30 19Z' fill='#fff0bc' stroke='none'/>"
		"armor":shape="<path d='M8 14 L18 7 L24 14 L30 7 L40 14 L35 27 L33 23 L33 41 L15 41 L15 23 L13 27Z' fill='#789991'/><path d='M24 16 L24 39 M16 31 L32 31 M16 36 L32 36' fill='none'/><path d='M11 15 L18 10 L22 16 L16 22Z M37 15 L30 10 L26 16 L32 22Z' fill='#c0b182'/>"
		"wings":shape="<path d='M23 32 Q9 34 4 9 Q17 11 23 25 L24 34 Q32 11 44 9 Q39 34 25 32Z' fill='#d7e5ef'/><path d='M9 15 L20 29 M10 22 L20 31 M39 15 L28 29 M38 22 L28 31' fill='none' stroke='#7c9fba'/><path d='M21 25 L24 21 L27 25 L24 37Z' fill='#dfbe7c'/>"
		"pearl":shape="<path d='M5 32 Q4 15 24 11 Q44 15 43 32 Q30 43 24 40 Q18 43 5 32Z' fill='#6e9a9c'/><circle cx='24' cy='26' r='11' fill='#e9e9dc'/><circle cx='20' cy='22' r='4' fill='#fffdf1' stroke='none'/>"
		"ring":shape="<circle cx='24' cy='28' r='12' fill='none' stroke='#d1b579' stroke-width='6'/><path d='M17 16 L20 7 L28 7 L31 16 L24 22Z' fill='#69abc0'/><path d='M20 7 L24 22 L28 7' fill='none'/>"
		"accessory":shape="<path d='M12 9 Q14 27 24 30 Q34 27 36 9' fill='none' stroke='#d1b579' stroke-width='3'/><path d='M24 22 L34 29 L24 41 L14 29Z' fill='#a1b892'/><path d='M24 24 L28 30 L24 36 L20 30Z' fill='#e9cd78'/>"
		"mana","healing","supply":
			var fluid:="%s"%["#6897d2" if mode=="mana" else "#cb6b62" if mode=="healing" else "#67b59b"]
			shape="<path d='M17 13 L31 13 L28 24 Q43 36 31 42 L17 42 Q5 36 20 24Z' fill='#6d9f9e'/><path d='M16 31 Q24 27 32 31 Q37 40 28 40 L20 40 Q11 40 16 31Z' fill='"+fluid+"'/><rect x='18' y='7' width='12' height='6' rx='2' fill='#c3a36a'/><path d='M17 34 L17 36' fill='none' stroke='#fff1dc' stroke-width='2'/>"
		"food":shape="<path d='M8 27 Q24 39 40 27 L36 36 Q24 45 12 36Z' fill='#ae8461'/><ellipse cx='24' cy='25' rx='16' ry='7' fill='#c8ad66'/><path d='M17 20 Q12 14 18 9 M26 20 Q31 15 26 9' fill='none' stroke='#e6dcc0'/><path d='M17 25 L21 23 M29 26 L32 23' stroke='#72976d' stroke-width='3'/>"
		"leaf":shape="<path d='M11 40 Q26 24 37 10 M20 30 Q3 25 12 13 Q24 12 25 25 M25 26 Q21 6 36 7 Q45 20 25 26 M16 34 Q33 38 39 25 Q27 21 16 34' fill='#6baf85'/><path d='M12 39 L35 13' fill='none'/>"
		"wood":shape="<path d='M11 34 L31 9 L38 14 L20 40Z M18 39 L38 22 L43 28 L24 43Z' fill='#a47b4d'/><path d='M15 35 L34 14 M23 40 L40 25' fill='none' stroke='#d3b17e'/>"
		"hide":shape="<path d='M10 15 L19 10 L25 15 L34 8 L38 15 L34 22 L40 31 L33 40 L24 36 L17 42 L9 36 L13 26Z' fill='#a8825c'/><path d='M16 18 L28 24 L18 33 M27 26 L35 31' fill='none' stroke='#dbc293'/>"
		"pickaxe":shape="<path d='M11 41 L29 15 L33 18 L16 43Z' fill='#a17c50'/><path d='M8 13 Q28 5 41 22 L32 18 Q24 11 8 13Z' fill='#acc1bd'/><path d='M23 12 L32 18 L27 23 L19 18Z' fill='#8aa6a1'/>"
		"empty_weapon","empty_armor","empty_accessory":shape="<rect x='10' y='10' width='28' height='28' rx='5' fill='none' stroke-dasharray='3 3' opacity='.55'/><path d='M19 24 H29 M24 19 V29' stroke='#90a29d'/>"
		_:shape="<path d='M8 32 L14 17 L25 11 L37 20 L41 33 L31 41 L16 38Z' fill='#728a91'/><path d='M14 17 L20 29 L25 11 M20 29 L37 20 M20 29 L31 41' fill='none' stroke='#b3cbcd'/><path d='M14 18 L19 28 L9 32Z' fill='#b0beb4'/>"
	var image:=Image.new()
	if image.load_svg_from_string(svg+shape+"</g></svg>")!=OK:return null
	var texture:=ImageTexture.create_from_image(image)
	inventory_icons[key]=texture
	return texture

func _inventory_slot(s:ExpeditionState,kind:String)->String:
	match kind:
		"weapon":return s.weapon
		"armor":return s.armor
		"accessory":return s.accessory
	return ""

func _inventory_name(id:String)->String:
	return str(ExpeditionState.ITEMS[id].name) if ExpeditionState.ITEMS.has(id) else "Пусто"

func inventory_order(s:ExpeditionState,category:String,sort_id:int)->Array[String]:
	var ids:Array[String]=[]
	var quality:Dictionary={}
	for key in s.inventory:
		var id:String=str(key)
		if not ExpeditionState.ITEMS.has(id) or s.quantity(id)<=0:continue
		if category!="all" and str(ExpeditionState.ITEMS[id].type)!=category:continue
		ids.append(id)
		quality[id]=inventory_quality(id)
	ids.sort_custom(func(a:String,b:String)->bool:
		var left:Dictionary=ExpeditionState.ITEMS[a]
		var right:Dictionary=ExpeditionState.ITEMS[b]
		match sort_id:
			0:
				var a_kind:=BAG_KINDS.find(str(left.type))
				var b_kind:=BAG_KINDS.find(str(right.type))
				if a_kind!=b_kind:return a_kind<b_kind
			2:
				if quality[a]!=quality[b]:return int(quality[a])>int(quality[b])
			3:
				if s.quantity(a)!=s.quantity(b):return s.quantity(a)>s.quantity(b)
			4:
				if int(left.sell)!=int(right.sell):return int(left.sell)>int(right.sell)
		var result:int=str(left.name).naturalnocasecmp_to(str(right.name))
		return result<0 if result!=0 else a<b)
	return ids

func _inventory_style_button(b:Button,quality:int)->void:
	var color:Color=BAG_COLORS[quality]
	var normal:=style(ExpeditionUIPalette.INK.lerp(color,.12),color.darkened(.32),8)
	var hover:=style(ExpeditionUIPalette.INK.lerp(color,.25),color,8)
	var pressed:=style(ExpeditionUIPalette.INK.lerp(color,.34),color.lightened(.20),8)
	pressed.set_border_width_all(2)
	b.add_theme_stylebox_override("normal",normal)
	b.add_theme_stylebox_override("hover",hover)
	b.add_theme_stylebox_override("pressed",pressed)
	b.add_theme_stylebox_override("hover_pressed",pressed)
	b.add_theme_color_override("font_color",color)
	b.add_theme_color_override("font_pressed_color",Color("#f9e1aa"))
	b.add_theme_font_size_override("font_size",18 if mobile else 16)
	b.alignment=HORIZONTAL_ALIGNMENT_LEFT
	b.focus_mode=Control.FOCUS_ALL
	b.custom_minimum_size=Vector2(70,78 if mobile else 66)
	b.size_flags_horizontal=Control.SIZE_EXPAND_FILL

func _inventory_option(parent:Control,caption:String,options:Array,selected:int)->OptionButton:
	var field:=vertical(parent,2)
	field.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	field.add_child(text_label(caption,13,Color("#bdcbd0")))
	var menu:=OptionButton.new()
	menu.clip_text=true
	menu.custom_minimum_size=Vector2(70,56 if mobile else 38)
	menu.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	for option in options:menu.add_item(str(option))
	menu.select(selected)
	field.add_child(menu)
	return menu

func _inventory_recovery_enabled(s:ExpeditionState,id:String)->bool:
	if s.quantity(id)<=0 or not s.active_enemy.is_empty():return false
	var item:Dictionary=ExpeditionState.ITEMS[id]
	var t:=s.stats()
	if item.has("heal_hp") or item.has("heal_mp"):
		return (int(item.get("heal_hp",0))>0 and s.hp<t.hp) or (int(item.get("heal_mp",0))>0 and s.mp<t.mp)
	if id=="potion":return s.hp<t.hp
	if id=="ether":return s.mp<t.mp
	# The remaining legacy preparations in outside_use restore both bars.
	return s.hp<t.hp or s.mp<t.mp

func _inventory_stat_change(parent:Control,title:String,bonus:int,previous:int,total:int)->void:
	var delta:=bonus-previous
	var color:=Color("#8ac89b") if delta>0 else Color("#dc9687") if delta<0 else Color("#bfcdcd")
	parent.add_child(text_label("%s: %d → %d (%+d)"%[title,total,total+delta,delta],17,color))

func _inventory_recipe_names(id:String)->PackedStringArray:
	var names:PackedStringArray=[]
	for output in ExpeditionState.RECIPES:
		if ExpeditionState.RECIPES[output].need.has(id):
			var caption:=_inventory_name(output)
			if not names.has(caption):names.append(caption)
	for recipe in ExpeditionCrafting.RECIPES.values():
		if recipe.need.has(id):
			var caption:=_inventory_name(str(recipe.output))
			if not names.has(caption):names.append(caption)
	return names

func _inventory_inspect(s:ExpeditionState,id:String,detail:VBoxContainer,grid:GridContainer,slot_buttons:Dictionary,list_anchor:Control,scroll_to_detail:bool=false)->void:
	inventory_selected_id=id if ExpeditionState.ITEMS.has(id) and s.quantity(id)>0 else ""
	for card in grid.get_children():
		if card is Button:
			var item_id:String=str(card.get_meta("item_id",""))
			card.set_pressed_no_signal(item_id==inventory_selected_id)
	for key in slot_buttons:
		var slot:Button=slot_buttons[key]
		var slot_id:String=_inventory_slot(s,str(key))
		slot.set_pressed_no_signal(not slot_id.is_empty() and slot_id==inventory_selected_id)
	for child in detail.get_children():
		detail.remove_child(child)
		child.queue_free()
	detail.add_child(text_label("ОСМОТР ПРЕДМЕТА",14,Color("#e9cc90")))
	if inventory_selected_id.is_empty():
		detail.add_child(text_label("Выбери предмет из рюкзака или слот снаряжения.",17,Color("#bfcdcd")))
		return
	var item:Dictionary=ExpeditionState.ITEMS[id]
	var kind:String=str(item.type)
	var quality:=inventory_quality(id)
	var quantity:=s.quantity(id)
	var icon_row:=horizontal(detail,6)
	var picture:=TextureRect.new()
	picture.texture=_inventory_icon(id,kind)
	picture.custom_minimum_size=Vector2(56,56)
	picture.expand_mode=TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	icon_row.add_child(picture)
	var name_label:=text_label(str(item.name),23,BAG_COLORS[quality])
	name_label.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	icon_row.add_child(name_label)
	detail.add_child(text_label(BAG_QUALITY[quality]+" · "+str(BAG_TYPES.get(kind,"Предмет"))+" · ×"+str(quantity),15,BAG_COLORS[quality]))
	detail.add_child(text_label(str(item.desc),16,Color("#c6d5d1")))
	if kind in ["weapon","armor","accessory"]:
		var equipped_id:=_inventory_slot(s,kind)
		var equipped:bool=equipped_id==id
		var old:Dictionary=ExpeditionState.ITEMS.get(equipped_id,{})
		var total:=s.stats()
		detail.add_child(text_label("Надето сейчас" if equipped else "Сравнение с: "+_inventory_name(equipped_id),15,Color("#ddc68b")))
		if kind in ["weapon","accessory"]:_inventory_stat_change(detail,"Атака",int(item.get("atk",0)),int(old.get("atk",0)),int(total.atk))
		if kind in ["armor","accessory"]:_inventory_stat_change(detail,"Защита",int(item.get("def",0)),int(old.get("def",0)),int(total.def))
		if kind=="weapon":
			var school:String=str(ExpeditionState.SCHOOLS.get(str(item.get("school","")),"—"))
			var previous_school:String=str(ExpeditionState.SCHOOLS.get(str(old.get("school","")),"—"))
			detail.add_child(text_label("Тип урона: "+(school if equipped or school==previous_school else previous_school+" → "+school),15,Color("#bfcdcd")))
			if s.weapon_enchant.get("weapon","")==id:
				var rune:Dictionary=ExpeditionMagic.SCHOOLS[s.weapon_enchant.school]
				detail.add_child(text_label("Руна «"+rune.rune+"» · "+("активна" if equipped else "неактивна до экипировки")+" · "+rune.desc,15,Color(rune.color)))
			if item.has("bow_range") or old.has("bow_range"):
				var reach:float=float(item.get("bow_range",2.45))
				var old_reach:float=float(old.get("bow_range",2.45))
				detail.add_child(text_label("Дальность: %.1f → %.1f м"%[old_reach,reach],16,Color("#8ac89b") if reach>old_reach else Color("#bfcdcd")))
				if item.has("bow_range"):detail.add_child(text_label("Выстрелы слабее при сближении. У следопыта меткий выстрел достаёт на 2 м дальше.",14,Color("#bfcdcd")))
		var equip_button:=button("Уже надето" if equipped else "Экипировать",func():action_requested.emit("equip:"+id),equipped or not s.active_enemy.is_empty())
		equip_button.focus_mode=Control.FOCUS_ALL
		equip_button.set_meta("inventory_action","equip:"+id)
		ExpeditionUIPalette.paint(equip_button,ExpeditionUIPalette.JADE,true)
		detail.add_child(equip_button)
	elif kind=="supply":
		var t:=s.stats()
		detail.add_child(text_label("HP %d/%d · MP %d/%d"%[s.hp,t.hp,s.mp,t.mp],16,Color("#bfcdcd")))
		if item.has("heal_hp") or item.has("heal_mp"):
			var gain_hp:int=mini(maxi(0,int(t.hp)-s.hp),int(item.get("heal_hp",0)))
			var gain_mp:int=mini(maxi(0,int(t.mp)-s.mp),int(item.get("heal_mp",0)))
			detail.add_child(text_label("Восстановится: +%d HP · +%d MP"%[gain_hp,gain_mp],16,Color("#8ac89b")))
		var can_use:=_inventory_recovery_enabled(s,id)
		var use_button:=button("Использовать 1 шт." if can_use else "Сейчас не требуется" if s.active_enemy.is_empty() else "Недоступно в бою",func():action_requested.emit("use:"+id),not can_use)
		use_button.focus_mode=Control.FOCUS_ALL
		use_button.set_meta("inventory_action","use:"+id)
		ExpeditionUIPalette.paint(use_button,ExpeditionUIPalette.JADE,true)
		detail.add_child(use_button)
	elif kind=="material":
		var names:=_inventory_recipe_names(id)
		if not names.is_empty():
			var limit:=mini(4,names.size())
			detail.add_child(text_label("Рецепты с этим материалом: "+", ".join(names.slice(0,limit))+(" · ещё "+str(names.size()-limit) if names.size()>limit else ""),15,Color("#bfcdcd")))
		else:detail.add_child(text_label("Материал для ремесла, заданий или строительства.",15,Color("#bfcdcd")))
	elif kind=="tool":detail.add_child(text_label("В рюкзаке активен автоматически при подходящей добыче. Отдельно экипировать не нужно.",15,Color("#bfcdcd")))
	var sell:int=int(item.get("sell",0))
	detail.add_child(text_label("У торговца: %d золота за шт."%sell if sell>0 else "Продажа недоступна",15,Color("#ddc68b")))
	if sell>0 and id in [s.weapon,s.armor,s.accessory] and quantity==1:detail.add_child(text_label("Последний надетый предмет защищён от продажи.",14,Color("#bfcdcd")))
	detail.add_child(button("К списку предметов",func():service_scroll.ensure_control_visible(list_anchor)))
	if scroll_to_detail:
		ui_motion.detail(detail)
		if portrait:service_scroll.call_deferred("ensure_control_visible",detail.get_parent())

func _inventory_selection_from_filter(s:ExpeditionState,detail:VBoxContainer,grid:GridContainer,slot_buttons:Dictionary,list_anchor:Control,count:Label,empty:Label)->void:
	var visible_ids:Array[String]=[]
	for card in grid.get_children():
		if card.visible:visible_ids.append(str(card.get_meta("item_id","")))
	count.text="Предметы · %d/%d"%[visible_ids.size(),grid.get_child_count()]
	empty.visible=visible_ids.is_empty()
	empty.text="В этой категории пока пусто." if grid.get_child_count()==0 else "По запросу ничего не найдено."
	if not inventory_selected_id in visible_ids:
		_inventory_inspect(s,visible_ids[0] if not visible_ids.is_empty() else "",detail,grid,slot_buttons,list_anchor)

func hero_preview(s:ExpeditionState,parent:Control)->void:
	var display:=SubViewportContainer.new()
	display.name="HeroPreview"
	display.custom_minimum_size=Vector2(144,194)
	display.size_flags_vertical=Control.SIZE_SHRINK_BEGIN
	display.stretch=true
	display.mouse_filter=Control.MOUSE_FILTER_IGNORE
	parent.add_child(display)
	var view:=SubViewport.new()
	view.name="HeroPortraitWorld"
	view.size=Vector2i(200,280)
	view.own_world_3d=true
	view.transparent_bg=true
	view.render_target_update_mode=SubViewport.UPDATE_ONCE
	view.msaa_3d=Viewport.MSAA_DISABLED
	display.add_child(view)
	var scene:=Node3D.new()
	view.add_child(scene)
	var tone:Color={"warrior":Color("#ba7c4c"),"mage":Color("#9171c9"),"ranger":Color("#4e9d76"),"cleric":Color("#5fa8cb")}.get(s.class_id,ExpeditionUIPalette.GOLD)
	var role:String={"warrior":"ironwatch","mage":"archivist","ranger":"hunter","cleric":"resident2"}.get(s.class_id,"hunter")
	var model:=Node3D.new()
	scene.add_child(model)
	model.rotation.y=deg_to_rad(13)
	MeshFactory.humanoid(model,"npc:"+role,tone,preload("res://assets/material-steel-v1.webp"))
	var cam:=Camera3D.new()
	scene.add_child(cam)
	cam.position=Vector3(0,1.02,-4.0)
	cam.look_at(Vector3(0,.96,0))
	cam.projection=Camera3D.PROJECTION_ORTHOGONAL
	cam.size=2.15
	cam.current=true
	for pair in [[Vector3(-2,3,-4),Color("#ffe3c3"),1.1],[Vector3(2,2,-2),Color("#88cdff"),.85]]:
		var light:=OmniLight3D.new()
		scene.add_child(light)
		light.position=pair[0]
		light.light_color=pair[1]
		light.light_energy=pair[2]
		light.omni_range=8
	var env:=WorldEnvironment.new()
	var environment:=Environment.new()
	environment.background_mode=Environment.BG_COLOR
	environment.background_color=Color("#14243f")
	environment.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color=Color("#a8bcd7")
	environment.ambient_light_energy=.7
	env.environment=environment
	scene.add_child(env)
	display.set_meta("preview_class",s.class_id)
	display.set_meta("preview_is_illustrative",true)

func add_talent_tree(s:ExpeditionState)->void:
	var heading:=text_label("ДРЕВО ТАЛАНТОВ  ·  "+str(s.points)+" свободных очков",20,ExpeditionUIPalette.VIOLET)
	dialog_body.add_child(heading)
	add_text("Выбери узел. Связи показывают, какой талант нужно изучить раньше. Очки тратятся только по нажатию «Изучить».",15,ExpeditionUIPalette.MUTED)
	var groups:=[["Страж",["vigor","bulwark","field_guard"],ExpeditionUIPalette.JADE],["Чародей",["focus","channel","field_mage"],ExpeditionUIPalette.VIOLET],["Воин",["precision","execution","field_blade"],ExpeditionUIPalette.RUBY],["Путник",["runner","swift","trap_sense"],ExpeditionUIPalette.AQUA]]
	var columns:=GridContainer.new()
	columns.name="TalentTree"
	columns.columns=2
	columns.add_theme_constant_override("h_separation",10)
	columns.add_theme_constant_override("v_separation",10)
	dialog_body.add_child(columns)
	var detail_panel:=PanelContainer.new()
	detail_panel.name="TalentDetail"
	detail_panel.add_theme_stylebox_override("panel",style(Color("#172e4a"),ExpeditionUIPalette.VIOLET,10))
	dialog_body.add_child(detail_panel)
	var detail:=vertical(detail_panel,6)
	detail.add_child(text_label("Выбери талант, чтобы увидеть условия и эффект.",17))
	var nodes:Dictionary={}
	for group in groups:
		var frame:=PanelContainer.new()
		frame.size_flags_horizontal=Control.SIZE_EXPAND_FILL
		frame.add_theme_stylebox_override("panel",style(Color("#15243e"),group[2].darkened(.35),11))
		columns.add_child(frame)
		var branch:=vertical(frame,5)
		branch.add_child(text_label(group[0],19,group[2]))
		for talent in group[1]:
			var data:Dictionary=ExpeditionState.TALENTS[talent]
			var learned:=s.talents.has(talent)
			var ready:=s.talent_available(talent)
			if not str(data.requires).is_empty():
				var link:=text_label("↓ "+str(ExpeditionState.TALENTS[data.requires].name),13,group[2])
				branch.add_child(link)
			var status:="✓ Изучено" if learned else "◈ Доступно" if ready else "Закрыто · ур. "+str(data.min)
			var node:=button(str(data.name)+"\n"+status,func():pass)
			node.name="Talent_"+talent
			node.set_meta("talent_id",talent)
			node.set_meta("requires",str(data.requires))
			node.set_meta("learned",learned)
			node.set_meta("available",ready)
			node.toggle_mode=true
			node.add_theme_font_size_override("font_size",17 if mobile else 16)
			node.custom_minimum_size=Vector2(72,79 if mobile else 62)
			ExpeditionUIPalette.paint(node,ExpeditionUIPalette.JADE if learned else group[2] if ready else Color("#8396bc"),ready)
			branch.add_child(node)
			nodes[talent]=node
			node.pressed.connect(func():
				for key in nodes:nodes[key].set_pressed_no_signal(key==talent)
				for child in detail.get_children():detail.remove_child(child);child.queue_free()
				detail.add_child(text_label(data.name,23,group[2]))
				detail.add_child(text_label(data.desc,18))
				var missing:=" · Требует "+str(ExpeditionState.TALENTS[data.requires].name) if not str(data.requires).is_empty() else ""
				detail.add_child(text_label("Уровень "+str(data.min)+missing+" · Стоимость: 1 очко",15,ExpeditionUIPalette.MUTED))
				var learn:=button("Уже изучено" if learned else "Изучить · 1 очко",func():action_requested.emit("talent:"+talent),not ready)
				learn.set_meta("talent_action",talent)
				ExpeditionUIPalette.paint(learn,ExpeditionUIPalette.JADE,true)
				detail.add_child(learn)
				service_scroll.call_deferred("ensure_control_visible",detail_panel))
func add_inventory(s:ExpeditionState,category:String)->void:
	var bag:=vertical(dialog_body,8)
	bag.name="InventoryWorkspace"
	bag.add_child(text_label("СНАРЯЖЕНИЕ  ·  АТК %d  ·  ЗАЩ %d"%[s.stats().atk,s.stats().def],17,Color("#e9cc90")))
	var workspace:=BoxContainer.new()
	workspace.name="InventoryWorkspaceLayout"
	workspace.add_theme_constant_override("separation",12)
	bag.add_child(workspace)
	var hero_header:=BoxContainer.new()
	hero_header.name="HeroEquipmentColumn"
	hero_header.add_theme_constant_override("separation",8)
	workspace.add_child(hero_header)
	hero_preview(s,hero_header)
	var gear:=vertical(hero_header,5)
	gear.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	gear.add_child(text_label(s.hero_name+" · "+ExpeditionState.CLASSES[s.class_id].name,21,ExpeditionUIPalette.GOLD))
	gear.add_child(text_label("Уровень "+str(s.level)+" · образ класса",13,ExpeditionUIPalette.MUTED))
	var equipment:=GridContainer.new()
	equipment.name="EquipmentSlots"
	equipment.columns=1
	equipment.add_theme_constant_override("h_separation",5)
	equipment.add_theme_constant_override("v_separation",5)
	gear.add_child(equipment)
	var item_workspace:=vertical(workspace,8)
	item_workspace.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	var controls:=GridContainer.new()
	controls.columns=2
	controls.add_theme_constant_override("h_separation",8)
	item_workspace.add_child(controls)
	var category_names:Array=[]
	for kind in BAG_KINDS:category_names.append(BAG_TYPES[kind])
	var filter_menu:=_inventory_option(controls,"Категория",category_names,maxi(0,BAG_KINDS.find(category)))
	filter_menu.name="InventoryCategory"
	filter_menu.item_selected.connect(func(index:int):action_requested.emit("filter:"+str(BAG_KINDS[index])))
	var sort_menu:=_inventory_option(controls,"Сортировать",BAG_SORT,inventory_sort)
	sort_menu.name="InventorySort"
	var split:=BoxContainer.new()
	split.name="InventorySplit"
	split.vertical=portrait
	split.add_theme_constant_override("separation",10)
	item_workspace.add_child(split)
	var list_panel:=PanelContainer.new()
	list_panel.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	list_panel.size_flags_stretch_ratio=1.35
	list_panel.add_theme_stylebox_override("panel",style(Color("#102039"),Color("#4a779c"),10))
	split.add_child(list_panel)
	var list:=vertical(list_panel,5)
	var count:=text_label("Предметы",16,Color("#e9cc90"))
	count.name="InventoryCount"
	list.add_child(count)
	var mode_button:=button("Вид: плитки" if inventory_tiles else "Вид: список",func():pass)
	mode_button.name="InventoryViewMode"
	ExpeditionUIPalette.paint(mode_button,ExpeditionUIPalette.AQUA)
	list.add_child(mode_button)
	var grid:=GridContainer.new()
	grid.name="InventoryItems"
	grid.columns=2
	grid.add_theme_constant_override("h_separation",5)
	grid.add_theme_constant_override("v_separation",5)
	list.add_child(grid)
	var empty:=text_label("",16,Color("#bfcdcd"))
	empty.name="InventoryEmpty"
	list.add_child(empty)
	var detail_panel:=PanelContainer.new()
	detail_panel.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	detail_panel.size_flags_vertical=Control.SIZE_SHRINK_BEGIN
	detail_panel.add_theme_stylebox_override("panel",style(Color("#182d49"),Color("#70c9d5"),10))
	split.add_child(detail_panel)
	var detail:=vertical(detail_panel,6)
	detail.name="InventoryDetail"
	var slot_buttons:Dictionary={}
	for kind in ["weapon","armor","accessory"]:
		var id:=_inventory_slot(s,kind)
		var quality:=inventory_quality(id)
		var label:String={"weapon":"Оружие","armor":"Броня","accessory":"Украшение"}[kind]+"\n"+_inventory_name(id)
		if kind=="weapon" and s.weapon_enchant.get("weapon","")==id:label+=" · "+str(ExpeditionMagic.SCHOOLS[s.weapon_enchant.school].rune)
		var slot:=button(label,func():
			if id.is_empty():action_requested.emit("filter:"+kind)
			else:_inventory_inspect(s,id,detail,grid,slot_buttons,count,true))
		slot.icon=_inventory_icon(id,kind)
		slot.toggle_mode=true
		slot.set_meta("slot_kind",kind)
		slot.tooltip_text=label+(" · "+BAG_QUALITY[quality] if not id.is_empty() else " · подобрать предмет")
		_inventory_style_button(slot,quality)
		equipment.add_child(slot)
		slot_buttons[kind]=slot
	var ids:=inventory_order(s,category,inventory_sort)
	var buttons_by_id:Dictionary={}
	for id in ids:
		var item:Dictionary=ExpeditionState.ITEMS[id]
		var quality:=inventory_quality(id)
		var equipped:bool=id in [s.weapon,s.armor,s.accessory]
		var caption:String=str(item.name)+"\n"+BAG_QUALITY[quality]+" · ×"+str(s.quantity(id))+(" · Надето" if equipped else "")
		if s.weapon_enchant.get("weapon","")==id:caption+=" · Руна"
		var card:=button(caption,func():_inventory_inspect(s,id,detail,grid,slot_buttons,count,true))
		card.icon=_inventory_icon(id,str(item.type))
		card.toggle_mode=true
		card.set_meta("item_id",id)
		card.set_meta("quality",quality)
		card.tooltip_text=caption+"\n"+str(item.desc)
		card.set_meta("full_caption",caption)
		_inventory_style_button(card,quality)
		grid.add_child(card)
		buttons_by_id[id]=card
		_register_search(card,str(item.name)+" "+str(item.desc)+" "+str(BAG_TYPES.get(item.type,""))+" "+BAG_QUALITY[quality]+(" Надето" if equipped else ""))
	var apply_layout:=func():
		var narrow:bool=root.size.y>root.size.x
		workspace.vertical=narrow
		hero_header.vertical=not narrow
		hero_header.custom_minimum_size.x=0 if narrow else 210
		split.vertical=narrow
		equipment.columns=1
		grid.columns=3 if inventory_tiles else 2 if root.size.x>=600 else 1
		for item_card in grid.get_children():
			var card_button:=item_card as Button
			if card_button==null:continue
			card_button.icon_alignment=HORIZONTAL_ALIGNMENT_CENTER if inventory_tiles else HORIZONTAL_ALIGNMENT_LEFT
			card_button.vertical_icon_alignment=VERTICAL_ALIGNMENT_TOP if inventory_tiles else VERTICAL_ALIGNMENT_CENTER
			card_button.alignment=HORIZONTAL_ALIGNMENT_CENTER if inventory_tiles else HORIZONTAL_ALIGNMENT_LEFT
			card_button.expand_icon=true
			card_button.add_theme_constant_override("icon_max_width",40 if inventory_tiles else 36)
			card_button.add_theme_font_size_override("font_size",15 if inventory_tiles else 18 if mobile else 16)
			card_button.custom_minimum_size=Vector2(70,102 if inventory_tiles else 78 if mobile else 66)
		mode_button.text="Вид: плитки" if inventory_tiles else "Вид: список"
		split.move_child(detail_panel,1)
	apply_layout.call()
	mode_button.pressed.connect(func():
		inventory_tiles=not inventory_tiles
		apply_layout.call())
	root.resized.connect(apply_layout)
	var on_search:=func(_query:String):_inventory_selection_from_filter(s,detail,grid,slot_buttons,count,count,empty)
	dialog_search.text_changed.connect(on_search)
	bag.tree_exited.connect(func():
		if is_instance_valid(root) and root.resized.is_connected(apply_layout):root.resized.disconnect(apply_layout)
		if is_instance_valid(dialog_search) and dialog_search.text_changed.is_connected(on_search):dialog_search.text_changed.disconnect(on_search))
	sort_menu.item_selected.connect(func(index:int):
		inventory_sort=index
		var ordered:=inventory_order(s,category,index)
		for i in range(ordered.size()):grid.move_child(buttons_by_id[ordered[i]],i)
		_inventory_selection_from_filter(s,detail,grid,slot_buttons,count,count,empty)
		ui_motion.detail(grid))
	dialog_search.visible=true
	_inventory_selection_from_filter(s,detail,grid,slot_buttons,count,count,empty)
	# Recreate details after equipping/consuming when the menu refreshes, even if
	# the inspected item remains in the current category and search selection.
	_inventory_inspect(s,inventory_selected_id,detail,grid,slot_buttons,count)
	bag.add_child(text_label("Цвет — визуальная оценка по свойствам и рецептам. Он не меняет параметры предметов.",13,Color("#aebfbd")))

func add_text(value:String,size:int=18,color:Color=ExpeditionUIPalette.TEXT)->void:
	dialog_body.add_child(text_label(value,size,color))

func action_color(id:String)->Color:
	if id.begins_with("equip:") or id.begins_with("buy:") or id.begins_with("use:") or id.begins_with("meal_") or id.begins_with("craft:"):return ExpeditionUIPalette.JADE
	if id.contains("delete") or id.contains("cancel") or id.begins_with("sell:"):return ExpeditionUIPalette.RUBY
	if id.contains("skill") or id.contains("spell") or id.contains("magic") or id.contains("train"):return ExpeditionUIPalette.VIOLET
	if id.contains("map") or id.contains("world") or id.contains("journal") or id.contains("travel"):return ExpeditionUIPalette.AQUA
	if id.contains("save") or id.contains("cloud") or id.contains("transfer"):return ExpeditionUIPalette.GOLD
	return ExpeditionUIPalette.color(id)
func add_action(label:String,action_id:String,disabled:bool=false)->void:
	var b:=button(label,func():action_requested.emit(action_id),disabled)
	b.set_meta("ui_action",action_id)
	ExpeditionUIPalette.paint(b,action_color(action_id))
	dialog_body.add_child(b)

func add_row(label:String,description:String,action_text:String,id:String,disabled:bool=false)->void:
	var card:=PanelContainer.new()
	card.set_meta("ui_action_card",id)
	card.add_theme_stylebox_override("panel",style(Color("#152b44"),action_color(id).darkened(.40),10))
	dialog_body.add_child(card)
	_register_search(card,label+" "+description)
	var row:BoxContainer=vertical(card,5) if portrait else horizontal(card,8)
	var info:=vertical(row,2)
	info.size_flags_horizontal=Control.SIZE_EXPAND_FILL
	info.add_child(text_label(label,18,Color("#ebd29c")))
	info.add_child(text_label(description,15,Color("#c3d0ca")))
	var act:=button(action_text,func():action_requested.emit(id),disabled)
	ExpeditionUIPalette.paint(act,action_color(id),not disabled)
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
			if cell==hero:
				tile.name="MapHeroMarker"
				tile.set_meta("animated_hero_marker",true)
	dialog_body.add_child(box)
	var marker:=box.get_node_or_null("MapHeroMarker") as ColorRect
	if is_instance_valid(marker):ui_motion.map_marker(marker)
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
	dialog_revision+=1
	ui_motion.close(dialog,dialog_body,dialog_veil)
	set_game_layers(game_visible)
	creation.visible=not game_visible
	action_requested.emit("close")


func release_inputs()->void:
	if is_instance_valid(mobile_arena):mobile_arena.release_inputs()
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
