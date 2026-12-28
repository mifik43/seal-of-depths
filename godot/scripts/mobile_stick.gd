class_name ExpeditionMobileStick
extends Control
var finger:int=-1
var vector:Vector2=Vector2.ZERO
var active:bool=false
func _ready()->void:
	mouse_filter=Control.MOUSE_FILTER_STOP
	custom_minimum_size=Vector2(172,172)
	queue_redraw()
func apply_vector(v:Vector2)->void:
	vector=v.limit_length(1.0)
	for id in ["move_left","move_right","move_forward","move_back"]:
		Input.action_release(id)
	if vector.x<-0.18: Input.action_press("move_left",-vector.x)
	if vector.x>0.18: Input.action_press("move_right",vector.x)
	if vector.y<-0.18: Input.action_press("move_forward",-vector.y)
	if vector.y>0.18: Input.action_press("move_back",vector.y)
	queue_redraw()
func release()->void:
	finger=-1
	active=false
	apply_vector(Vector2.ZERO)
func local_vector(p:Vector2)->Vector2:
	return (p-size*0.5)/maxf(32.0,minf(size.x,size.y)*0.38)
func _gui_input(event:InputEvent)->void:
	if event is InputEventScreenTouch:
		if event.pressed and finger==-1:
			finger=event.index
			active=true
			apply_vector(local_vector(event.position))
			accept_event()
		elif not event.pressed and finger==event.index:
			release()
			accept_event()
	elif event is InputEventScreenDrag and event.index==finger:
		apply_vector(local_vector(event.position))
		accept_event()
	elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT and finger==-1:
		active=event.pressed
		apply_vector(local_vector(event.position) if active else Vector2.ZERO)
		accept_event()
	elif event is InputEventMouseMotion and active and finger==-1:
		apply_vector(local_vector(event.position))
		accept_event()
func _draw()->void:
	var center:=size*0.5
	var radius:=minf(size.x,size.y)*0.43
	draw_circle(center,radius,Color(0.13,0.20,0.23,0.8))
	draw_arc(center,radius,0,TAU,48,Color("#d5bd85"),2.0)
	draw_circle(center+vector*radius*0.68,radius*0.32,Color("#d2b778"))
func _input(event:InputEvent)->void:
	if event is InputEventScreenTouch and not event.pressed and event.index==finger:
		release()

func _notification(what:int)->void:
	if (what==NOTIFICATION_VISIBILITY_CHANGED and not is_visible_in_tree() or what==NOTIFICATION_APPLICATION_FOCUS_OUT) and active:
		release()
func _exit_tree()->void:
	if active:
		release()
