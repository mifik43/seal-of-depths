class_name ExpeditionDamageDirection
extends Control
## Thin, high-contrast hit markers around the reticle. The HUD is never
## covered by a large red panel and no input or game state is intercepted.
const DURATION:=.65
const MAX_MARKERS:=3
var hits:Array[Dictionary]=[]
var reduced:bool=false

func _ready()->void:
	mouse_filter=Control.MOUSE_FILTER_IGNORE
	focus_mode=Control.FOCUS_NONE
	set_process(false)

static func bearing(camera_transform:Transform3D,source:Vector3)->float:
	var offset:=source-camera_transform.origin
	var direction:=Vector2(offset.x,offset.z)
	if direction.length_squared()<.0001:return 0.0
	# Horizontal projection ignores camera pitch and source height; an enemy
	# behind the hero must still be indicated behind on slopes or stairs.
	var forward:=Vector2(-camera_transform.basis.z.x,-camera_transform.basis.z.z).normalized()
	var right:=Vector2(camera_transform.basis.x.x,camera_transform.basis.x.z).normalized()
	if forward.length_squared()<.1:forward=Vector2(right.y,-right.x)
	return atan2(direction.dot(right),direction.dot(forward))

func push(amount:int,angle:float,crit:bool=false)->void:
	if amount<=0 or not is_finite(angle):return
	var normalized:=wrapf(angle,-PI,PI)
	# Multiple hits from the same sector replace their marker instead of
	# accumulating a wall of translucent effects.
	for i in range(hits.size()-1,-1,-1):
		if absf(wrapf(float(hits[i].angle)-normalized,-PI,PI))<.32:hits.remove_at(i)
	hits.append({"angle":normalized,"time":DURATION,"strength":clampf(float(amount)/26.0,.38,1.),"crit":crit})
	while hits.size()>MAX_MARKERS:hits.pop_front()
	set_process(true)
	queue_redraw()

func _process(delta:float)->void:
	for i in range(hits.size()-1,-1,-1):
		hits[i].time=float(hits[i].time)-delta
		if hits[i].time<=0.:hits.remove_at(i)
	queue_redraw()
	if hits.is_empty():set_process(false)

func clear()->void:
	hits.clear();set_process(false);queue_redraw()

func _draw()->void:
	var radius:=minf(size.x,size.y)*.29
	var center:=size*.5
	for hit in hits:
		var theta:=float(hit.angle)-PI*.5
		var strength:=float(hit.strength)
		var alpha:=strength*clampf(float(hit.time)/.25,0.,1.)
		var color:=Color("#ffc36e") if hit.crit else Color("#dc6550")
		color.a=alpha
		var inner:=radius+(0.0 if reduced else (1.0-float(hit.time)/DURATION)*7.0)
		var width:=5.0 if hit.crit else 3.5
		draw_arc(center,inner,theta-.24,theta+.24,20,Color(0.10,.06,.05,alpha*.8),width+3.0,true)
		draw_arc(center,inner,theta-.24,theta+.24,20,color,width,true)
		var dir:=Vector2(cos(theta),sin(theta))
		var side:=Vector2(-dir.y,dir.x)
		var tip:=center+dir*(inner+12.)
		draw_colored_polygon(PackedVector2Array([tip,center+dir*(inner+3.)+side*5.,center+dir*(inner+3.)-side*5.]),color)
