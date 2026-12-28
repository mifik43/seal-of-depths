class_name ExpeditionMobileStick
extends Control
var finger:int=-1
var vector:Vector2=Vector2.ZERO
var active:bool=false
var mouse_active:bool=false
var edge_sprint_enabled:bool=false
var sprint_active:bool=false
const DEAD_ZONE:=.14
const SPRINT_ENTER:=1.18
const SPRINT_EXIT:=.95
func _ready()->void:
	mouse_filter=Control.MOUSE_FILTER_STOP
	custom_minimum_size=Vector2(172,172)
	queue_redraw()
func apply_vector(v:Vector2)->void:
	if not v.is_finite():v=Vector2.ZERO
	var length:=v.length()
	# Smooth radial response from the center. Unlike separate X/Y cutoffs,
	# diagonal movement has equal strength and does not jump at 45 degrees.
	var strength:=clampf((length-DEAD_ZONE)/(1.0-DEAD_ZONE),0.0,1.0)
	vector=v.normalized()*strength if length>DEAD_ZONE else Vector2.ZERO
	# Sprint requires an intentional pull past the rim, not ordinary full
	# directional tilt. Hysteresis prevents flicker at the boundary.
	if not edge_sprint_enabled or not active or length<SPRINT_EXIT:sprint_active=false
	elif length>=SPRINT_ENTER:sprint_active=true
	for id in ["move_left","move_right","move_forward","move_back"]:
		Input.action_release(id)
	if vector.x<-0.001: Input.action_press("move_left",-vector.x)
	if vector.x>0.001: Input.action_press("move_right",vector.x)
	if vector.y<-0.001: Input.action_press("move_forward",-vector.y)
	if vector.y>0.001: Input.action_press("move_back",vector.y)
	queue_redraw()
func release()->void:
	finger=-1
	active=false
	mouse_active=false
	sprint_active=false
	apply_vector(Vector2.ZERO)
func local_vector(p:Vector2)->Vector2:
	return (p-size*0.5)/maxf(32.0,minf(size.x,size.y)*0.38)

func screen_to_local(point:Vector2)->Vector2:
	return get_global_transform_with_canvas().affine_inverse()*point
func _gui_input(event:InputEvent)->void:
	if event is InputEventScreenTouch:
		if event.pressed and not event.canceled and finger==-1 and not mouse_active:
			finger=event.index
			active=true
			apply_vector(local_vector(event.position))
			accept_event()
		elif (not event.pressed or event.canceled) and finger==event.index:
			release()
			accept_event()
	elif event is InputEventScreenDrag and event.index==finger:
		apply_vector(local_vector(event.position))
		accept_event()
	elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT:
		if event.device!=InputEvent.DEVICE_ID_EMULATION and finger==-1:
			mouse_active=event.pressed
			active=mouse_active
			apply_vector(local_vector(event.position) if active else Vector2.ZERO)
		accept_event()
	elif event is InputEventMouseMotion and mouse_active and event.device!=InputEvent.DEVICE_ID_EMULATION:
		apply_vector(local_vector(event.position));accept_event()
func _draw()->void:
	var center:=size*0.5
	var radius:=minf(size.x,size.y)*0.43
	draw_circle(center,radius,Color(.07,.17,.28,.59))
	draw_arc(center,radius,0,TAU,48,ExpeditionUIPalette.JADE if sprint_active else ExpeditionUIPalette.AQUA,3.0 if sprint_active else 2.0)
	if edge_sprint_enabled:
		for i in range(4):
			var angle:=TAU*float(i)/4.0
			draw_arc(center,radius+4,angle-.18,angle+.18,8,ExpeditionUIPalette.JADE if sprint_active else Color(.49,.81,.94,.46),2.0,true)
	draw_circle(center+vector*radius*0.68,radius*0.32,Color("#91d8f6"))
func _input(event:InputEvent)->void:
	# Capture this finger outside our rectangle too. A thumb reaching past the
	# ring must not stop walking, rotate the camera, or fire a button beneath.
	if event is InputEventScreenTouch and event.index==finger and (not event.pressed or event.canceled):
		release();get_viewport().set_input_as_handled()
	elif event is InputEventScreenDrag and event.index==finger:
		apply_vector(local_vector(screen_to_local(event.position)))
		get_viewport().set_input_as_handled()
	elif mouse_active and event.device!=InputEvent.DEVICE_ID_EMULATION:
		if event is InputEventMouseMotion:
			apply_vector(local_vector(screen_to_local(event.position)))
			get_viewport().set_input_as_handled()
		elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT and not event.pressed:
			release();get_viewport().set_input_as_handled()

func _notification(what:int)->void:
	if (what==NOTIFICATION_VISIBILITY_CHANGED and not is_visible_in_tree() or what in [NOTIFICATION_APPLICATION_FOCUS_OUT,NOTIFICATION_APPLICATION_PAUSED]) and active:
		release()
func _exit_tree()->void:
	if active:
		release()
