class_name ExpeditionTravelTransition
extends CanvasLayer
## A short, original expedition map transition. The caller changes worlds
## only after begin() resolves; finish() reveals the new scene on a later frame.
## No scene-loading side effects, audio effects or external asset dependencies.

const FADE_IN:float=.20
const FADE_OUT:float=.28
const REDUCED_FADE:float=.065
const PATH_COLOR:=Color("#d4ae69")
const PALE:=Color("#f3e7d0")
const MUTED:=Color("#b1b8c5")

class RouteArt extends Control:
	var progress:float=0.0:
		set(value):
			progress=clampf(value,0.0,1.0)
			queue_redraw()
	var reduced_motion:bool=false

	func _ready()->void:
		mouse_filter=Control.MOUSE_FILTER_IGNORE
		resized.connect(queue_redraw)

	func _draw()->void:
		var w:=size.x
		var h:=size.y
		if w<30 or h<20:return
		var border:=Color("#39465b")
		var land:=Color("#263749")
		var land2:=Color("#1a2938")
		# Original topographic relief. All detail is kept inside the illustration.
		draw_rect(Rect2(Vector2.ZERO,size),Color("#121d2b"))
		for i in range(3):
			var ridge:=PackedVector2Array()
			ridge.append(Vector2(0,h))
			for j in range(33):
				var t:=float(j)/32.0
				var y:=h*(.60+float(i)*.12-.13*sin(t*TAU*(1.3+float(i)*.3)+float(i))-.04*sin(t*TAU*5.0))
				ridge.append(Vector2(w*t,clampf(y,h*.12,h*.96)))
			ridge.append(Vector2(w,h))
			draw_colored_polygon(ridge,land if i==0 else land2 if i==1 else Color("#182432"))
		for j in range(1,4):
			var y:=h*float(j)/4.0
			draw_line(Vector2(0,y),Vector2(w,y),Color(.55,.65,.76,.045),1)
		for j in range(1,10):
			var x:=w*float(j)/10.0
			draw_line(Vector2(x,0),Vector2(x,h),Color(.55,.65,.76,.045),1)
		# Winding route with real arclength interpolation so the marker never
		# jumps at bends. The trail is geometric and not an imported game map.
		var path:=PackedVector2Array()
		for j in range(41):
			var t:=float(j)/40
			path.append(Vector2(w*(.10+.80*t),h*(.61-.23*t+.12*sin(t*TAU*1.65))))
		draw_polyline(path,Color("#577084"),2.0,true)
		var total:=0.0
		for i in range(1,path.size()):
			total+=path[i].distance_to(path[i-1])
		var target:=total*progress
		var traversed:=0.0
		var done:=PackedVector2Array([path[0]])
		for i in range(1,path.size()):
			var distance:=path[i-1].distance_to(path[i])
			if traversed+distance>=target:
				done.append(path[i-1].lerp(path[i],clampf((target-traversed)/maxf(distance,.001),0,1)))
				break
			done.append(path[i])
			traversed+=distance
		if done.size()>=2:
			draw_polyline(done,Color(.83,.68,.41,.19),6,true)
			draw_polyline(done,Color("#d4ae69"),2.4,true)
		for t in [0.0,.5,1.0]:
			var p:=path[roundi(t*float(path.size()-1))]
			draw_circle(p,5.5,Color("#0d1824"),true,-1,true)
			draw_arc(p,5.5,0,TAU,20,Color("#d4ae69") if t<=progress else border,1.5,true)
		if not reduced_motion:
			var p:=done[done.size()-1]
			draw_circle(p,3.8,Color("#fff0cb"),true,-1,true)
		# Compass rose is a fixed map legend; it does not spin.
		var c:=Vector2(w-20,20)
		for i in range(4):
			var a:=float(i)*PI/2.0
			var axis:=Vector2(cos(a),sin(a))
			draw_line(c,c+axis*(10.0 if i==3 else 7.0),Color("#93a5b2"),1.0,true)
		draw_arc(c,9,0,TAU,24,Color(.59,.66,.72,.24),1.0,true)
		draw_rect(Rect2(Vector2.ZERO,size),border,false,1.0)

var active:bool=false
var reduced_motion:bool=false
var overlay:Control
var panel:PanelContainer
var title_label:Label
var origin_label:Label
var status_label:Label
var route:RouteArt
var progress_line:ProgressBar
var _center:CenterContainer
var _heading:Label
var _fade:Tween
var _entry_complete:bool=false
var _finishing:bool=false

func _ready()->void:
	layer=100
	process_mode=Node.PROCESS_MODE_ALWAYS
	if OS.has_feature("web"):
		var window:JavaScriptObject=JavaScriptBridge.get_interface("window")
		if window!=null:
			var preference:JavaScriptObject=window.matchMedia("(prefers-reduced-motion: reduce)")
			if preference!=null:reduced_motion=bool(preference.matches)
	_build()
	set_process_input(false)

func _build()->void:
	overlay=Control.new()
	overlay.name="TravelScreen"
	overlay.mouse_filter=Control.MOUSE_FILTER_STOP
	overlay.focus_mode=Control.FOCUS_ALL
	add_child(overlay)
	overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	# Fully opaque at transition point; low-contrast radial dusk around map.
	var background:=TextureRect.new()
	background.mouse_filter=Control.MOUSE_FILTER_IGNORE
	var gradient:=Gradient.new()
	gradient.colors=PackedColorArray([Color("#172538"),Color("#0a111c"),Color("#070c14")])
	gradient.offsets=PackedFloat32Array([0.0,.55,1.0])
	var texture:=GradientTexture2D.new()
	texture.gradient=gradient
	texture.width=128
	texture.height=128
	texture.fill=GradientTexture2D.FILL_RADIAL
	texture.fill_from=Vector2(.5,.46)
	texture.fill_to=Vector2(1.0,.95)
	background.texture=texture
	background.expand_mode=TextureRect.EXPAND_IGNORE_SIZE
	background.stretch_mode=TextureRect.STRETCH_SCALE
	overlay.add_child(background)
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_center=CenterContainer.new()
	_center.mouse_filter=Control.MOUSE_FILTER_IGNORE
	overlay.add_child(_center)
	_center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel=PanelContainer.new()
	panel.mouse_filter=Control.MOUSE_FILTER_IGNORE
	_center.add_child(panel)
	var style:=StyleBoxFlat.new()
	style.bg_color=Color("#101b29")
	style.border_color=Color("#526078")
	style.set_border_width_all(1)
	style.set_corner_radius_all(10)
	style.content_margin_left=18
	style.content_margin_right=18
	style.content_margin_top=14
	style.content_margin_bottom=14
	panel.add_theme_stylebox_override("panel",style)
	var stack:=VBoxContainer.new()
	stack.mouse_filter=Control.MOUSE_FILTER_IGNORE
	stack.add_theme_constant_override("separation",7)
	panel.add_child(stack)
	_heading=_label("П У Т Е Ш Е С Т В И Е",13,PATH_COLOR)
	stack.add_child(_heading)
	title_label=_label("",28,PALE)
	title_label.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(title_label)
	origin_label=_label("",14,MUTED)
	origin_label.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(origin_label)
	route=RouteArt.new()
	route.custom_minimum_size=Vector2(0,104)
	stack.add_child(route)
	progress_line=ProgressBar.new()
	progress_line.mouse_filter=Control.MOUSE_FILTER_IGNORE
	progress_line.custom_minimum_size.y=3
	progress_line.show_percentage=false
	progress_line.max_value=1.0
	var track_style:=StyleBoxFlat.new()
	track_style.bg_color=Color("#2b3c50")
	track_style.set_corner_radius_all(1)
	var fill_style:=StyleBoxFlat.new()
	fill_style.bg_color=PATH_COLOR
	fill_style.set_corner_radius_all(1)
	progress_line.add_theme_stylebox_override("background",track_style)
	progress_line.add_theme_stylebox_override("fill",fill_style)
	stack.add_child(progress_line)
	status_label=_label("В путь…",13,MUTED)
	stack.add_child(status_label)
	overlay.resized.connect(_layout)
	_layout()
	overlay.hide()

func _label(words:String,points:int,color:Color)->Label:
	var label:=Label.new()
	label.text=words
	label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	label.mouse_filter=Control.MOUSE_FILTER_IGNORE
	label.add_theme_font_size_override("font_size",points)
	label.add_theme_color_override("font_color",color)
	return label

func _layout()->void:
	if not is_instance_valid(panel):return
	var viewport_size:=overlay.size
	var compact:=viewport_size.x<480 or viewport_size.y<380
	panel.custom_minimum_size.x=minf(viewport_size.x-24 if viewport_size.x>60 else 36,500.0)
	title_label.add_theme_font_size_override("font_size",21 if compact else 28)
	origin_label.add_theme_font_size_override("font_size",12 if compact else 14)
	route.custom_minimum_size.y=65 if viewport_size.y<380 else 88 if compact else 108
	# Extremely short viewports still show destination and status, no overflow.
	route.visible=viewport_size.y>=205
	_heading.visible=viewport_size.y>=175

func _set_progress(value:float)->void:
	route.progress=value
	progress_line.value=value

func begin(destination:String,origin:String="")->bool:
	if active:return false
	if not is_node_ready():await ready
	if active:return false
	active=true
	_entry_complete=false
	_finishing=false
	title_label.text=destination if not destination.strip_edges().is_empty() else "Новая область"
	origin_label.text="Из: "+origin if not origin.strip_edges().is_empty() else ""
	origin_label.visible=not origin.strip_edges().is_empty()
	status_label.text="Подготовка пути…"
	route.reduced_motion=reduced_motion
	_set_progress(0.0)
	overlay.modulate.a=0.0
	overlay.show()
	set_process_input(true)
	var duration:=REDUCED_FADE if reduced_motion else FADE_IN
	_fade=create_tween().set_parallel(true)
	_fade.set_pause_mode(Tween.TWEEN_PAUSE_PROCESS)
	_fade.tween_property(overlay,"modulate:a",1.0,duration).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	if reduced_motion:
		_set_progress(.76)
	else:
		_fade.tween_method(_set_progress,0.0,.76,duration).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	await _fade.finished
	# Give the opaque frame a chance to reach the screen before synchronous
	# geometry creation starts. In headless mode process_frame is enough.
	await get_tree().process_frame
	_entry_complete=true
	return true

func finish()->void:
	if not active:return
	if not _entry_complete or _finishing:return
	_finishing=true
	status_label.text="Прибытие"
	_set_progress(1.0)
	# One opaque frame after the new world is built prevents stale/blank pixels.
	await get_tree().process_frame
	var duration:=REDUCED_FADE if reduced_motion else FADE_OUT
	_fade=create_tween()
	_fade.set_pause_mode(Tween.TWEEN_PAUSE_PROCESS)
	_fade.tween_property(overlay,"modulate:a",0.0,duration).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	await _fade.finished
	overlay.hide()
	set_process_input(false)
	active=false
	_entry_complete=false
	_finishing=false

func _input(event:InputEvent)->void:
	if active and (event is InputEventKey or event is InputEventMouse or event is InputEventScreenTouch or event is InputEventScreenDrag or event is InputEventJoypadButton or event is InputEventJoypadMotion):
		get_viewport().set_input_as_handled()
