class_name ExpeditionUIMotion
extends RefCounted
## UI motion is presentation-only. Every logical open/close is immediate;
## a closing view relinquishes all mouse/focus input before it fades out.
## One generation token prevents an old close callback hiding a newer panel.

const PREF_FILE:="user://ui-motion.cfg"
const ENTER_TIME:float=.21
const EXIT_TIME:float=.15
const PAGE_TIME:float=.145
var reduced:bool=false
var _panel_tween:Tween
var _page_tween:Tween
var _detail_tween:Tween
var _notice_tween:Tween
var _serial:int=0

func read_preference()->bool:
	var cfg:=ConfigFile.new()
	if cfg.load(PREF_FILE)==OK and cfg.has_section_key("interface","reduced_motion"):
		reduced=bool(cfg.get_value("interface","reduced_motion"))
	elif OS.has_feature("web"):
		var window:JavaScriptObject=JavaScriptBridge.get_interface("window")
		if window!=null:
			var response:JavaScriptObject=window.matchMedia("(prefers-reduced-motion: reduce)")
			if response!=null:reduced=bool(response.matches)
	return reduced

func set_preference(value:bool,persist:bool=true)->void:
	reduced=value
	if persist:
		var cfg:=ConfigFile.new()
		cfg.set_value("interface","reduced_motion",value)
		cfg.save(PREF_FILE)

func _kill(tween:Tween)->void:
	if is_instance_valid(tween) and tween.is_valid():tween.kill()

func _input_enabled(panel:Control,value:bool)->void:
	panel.mouse_behavior_recursive=Control.MOUSE_BEHAVIOR_ENABLED if value else Control.MOUSE_BEHAVIOR_DISABLED
	panel.focus_behavior_recursive=Control.FOCUS_BEHAVIOR_ENABLED if value else Control.FOCUS_BEHAVIOR_DISABLED
	if not value:
		var focused:=panel.get_viewport().gui_get_focus_owner()
		if is_instance_valid(focused) and (focused==panel or panel.is_ancestor_of(focused)):
			focused.release_focus()

func reset(panel:Control,body:Control,veil:ColorRect)->void:
	_serial+=1
	_kill(_panel_tween)
	_kill(_page_tween)
	_kill(_detail_tween)
	_kill(_notice_tween)
	if is_instance_valid(panel):
		panel.scale=Vector2.ONE
		panel.modulate=Color.WHITE
		_input_enabled(panel,false)
		panel.hide()
	if is_instance_valid(body):body.modulate=Color.WHITE
	if is_instance_valid(veil):
		veil.color.a=0.0
		veil.hide()

func open(panel:Control,body:Control,veil:ColorRect,was_open:bool)->void:
	_serial+=1
	_kill(_panel_tween)
	_kill(_page_tween)
	_kill(_detail_tween)
	_kill(_notice_tween)
	_input_enabled(panel,true)
	panel.pivot_offset_ratio=Vector2(.5,.5)
	panel.show()
	veil.show()
	if reduced:
		panel.modulate=Color.WHITE
		panel.scale=Vector2.ONE
		body.modulate=Color.WHITE
		veil.color.a=.34
		return
	if was_open:
		# A fresh page does not animate the entire large window again: header,
		# close button and scrolling geometry remain stationary.
		panel.scale=Vector2.ONE
		panel.modulate=Color.WHITE
		veil.color.a=.34
		body.modulate=Color(1,1,1,.69)
		_page_tween=body.create_tween()
		_page_tween.tween_property(body,"modulate:a",1.0,PAGE_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	else:
		body.modulate=Color.WHITE
		panel.scale=Vector2(.968,.968)
		panel.modulate=Color(1,1,1,.27)
		veil.color.a=maxf(.05,minf(veil.color.a,.34))
		_panel_tween=panel.create_tween().set_parallel(true)
		_panel_tween.tween_property(panel,"modulate:a",1.0,ENTER_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		_panel_tween.tween_property(panel,"scale",Vector2.ONE,ENTER_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		_panel_tween.tween_property(veil,"color:a",.34,ENTER_TIME)

func close(panel:Control,body:Control,veil:ColorRect)->void:
	_serial+=1
	var serial:=_serial
	_kill(_panel_tween)
	_kill(_page_tween)
	_kill(_detail_tween)
	_kill(_notice_tween)
	_input_enabled(panel,false)
	body.modulate=Color.WHITE
	if reduced or not panel.visible:
		reset(panel,body,veil)
		return
	_panel_tween=panel.create_tween().set_parallel(true)
	_panel_tween.tween_property(panel,"scale",Vector2(.978,.978),EXIT_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN)
	_panel_tween.tween_property(panel,"modulate:a",0.0,EXIT_TIME).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	_panel_tween.tween_property(veil,"color:a",0.0,EXIT_TIME)
	_panel_tween.chain().tween_callback(func():
		if serial!=_serial or not is_instance_valid(panel):return
		panel.hide()
		panel.scale=Vector2.ONE
		panel.modulate=Color.WHITE
		veil.hide())

func detail(control:Control)->void:
	_kill(_detail_tween)
	control.modulate=Color.WHITE
	if reduced:return
	control.modulate.a=.72
	_detail_tween=control.create_tween()
	_detail_tween.tween_property(control,"modulate:a",1.0,.17).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

func card_feedback(control:Control,good:bool=true)->void:
	if not is_instance_valid(control):return
	var previous:Variant=control.get_meta("ui_feedback_tween") if control.has_meta("ui_feedback_tween") else null
	if previous is Tween:_kill(previous)
	control.modulate=Color.WHITE
	if reduced:return
	var hue:=Color(1.13,1.30,1.08) if good else Color(1.24,.94,.81)
	control.modulate=hue
	var pulse:=control.create_tween()
	control.set_meta("ui_feedback_tween",pulse)
	pulse.tween_property(control,"modulate",Color.WHITE,.36).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

func notice(label:Control)->void:
	_kill(_notice_tween)
	label.modulate=Color.WHITE
	if reduced:return
	label.modulate.a=.48
	_notice_tween=label.create_tween()
	_notice_tween.tween_property(label,"modulate:a",1.0,.16).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

func wire_button(button:Button)->void:
	button.pivot_offset_ratio=Vector2(.5,.5)
	button.button_down.connect(func():_press(button,true))
	button.button_up.connect(func():_press(button,false))
	# Touch cancellation or rapid tab changes cannot leave a shrunken button.
	button.mouse_exited.connect(func():
		if not button.button_pressed:_press(button,false))

func _press(button:Button,down:bool)->void:
	if not is_instance_valid(button):return
	var previous:Variant=button.get_meta("ui_press_tween") if button.has_meta("ui_press_tween") else null
	if previous is Tween:_kill(previous)
	if reduced:
		button.scale=Vector2.ONE
		return
	var t:=button.create_tween()
	button.set_meta("ui_press_tween",t)
	t.tween_property(button,"scale",Vector2(.975,.975) if down else Vector2.ONE,.075 if down else .13).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

func map_marker(tile:ColorRect)->void:
	if reduced:return
	var base:=tile.color
	var lighter:=base.lightened(.20)
	var t:=tile.create_tween().set_loops()
	t.tween_property(tile,"color",lighter,.72).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	t.tween_property(tile,"color",base,.72).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
