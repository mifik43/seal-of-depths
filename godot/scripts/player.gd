class_name ExpeditionPlayer
extends CharacterBody3D
signal action_pressed(id: String)
var camera:Camera3D
var weapon_pivot:Node3D
var mobile:bool=false
var controls_locked:bool=true
var look_sensitivity:float=0.0026
var attack_anim:Tween
var visual_school:String="blade"
var tool_active:bool=false
var touch_index:int=-1
var stamina:float=100
var max_stamina:float=100
var sprint_bonus:float=0
var running:bool=false
var exhausted:bool=false
var stride:float=0
var mobile_run:bool=false
var dodge_time:float=0
var dodge_cooldown:float=0
var dodge_direction:Vector3=Vector3.ZERO


func build() -> void:
	collision_layer=2
	collision_mask=1|4
	floor_snap_length=0.55
	floor_max_angle=deg_to_rad(48)
	var collider:=CollisionShape3D.new()
	var capsule:=CapsuleShape3D.new()
	capsule.radius=0.36
	capsule.height=1.78
	collider.shape=capsule
	add_child(collider)
	camera=Camera3D.new()
	camera.position=Vector3(0,0.65,0)
	camera.fov=75
	camera.near=0.06
	camera.far=185
	add_child(camera)
	camera.current=true
	weapon_pivot=MeshFactory.pivot(camera,Vector3(0.47,-0.43,-0.76))
	weapon_pivot.rotation=Vector3(-0.29,0,-0.43)
	set_visual_weapon("blade")

func set_visual_weapon(school:String)->void:
	visual_school=school
	tool_active=false
	clear_hand()
	build_weapon(school)

func clear_hand()->void:
	for child in weapon_pivot.get_children():
		weapon_pivot.remove_child(child)
		child.queue_free()

func build_weapon(school:String)->void:
	if school=="fire" or school=="light":
		var wood:=MeshFactory.material(Color("#77604e"))
		MeshFactory.cylinder(weapon_pivot,0.035,0.045,0.82,Vector3(0,0.26,0),wood)
		MeshFactory.sphere(weapon_pivot,0.12,Vector3(0,0.77,0),MeshFactory.glow(Color("#f4a35e") if school=="fire" else Color("#f0dfa0"),1.4))
	elif school=="impact":
		var mat:=MeshFactory.material(Color("#b4b5b4"),0.4,0.7)
		MeshFactory.cylinder(weapon_pivot,0.035,0.04,0.72,Vector3(0,0.26,0),MeshFactory.material(Color("#806140")))
		MeshFactory.box(weapon_pivot,Vector3(0.22,0.18,0.22),Vector3(0,0.68,0),mat)
	else:
		MeshFactory.sword(weapon_pivot,Vector3.ZERO,school=="light")

func lock_controls(locked:bool)->void:
	controls_locked=locked
	if locked:
		Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
		touch_index=-1
		velocity=Vector3.ZERO
		running=false
		dodge_time=0

func capture_mouse()->void:
	if not mobile and not controls_locked:
		Input.mouse_mode=Input.MOUSE_MODE_CAPTURED

func look(relative:Vector2)->void:
	if controls_locked:
		return
	rotate_y(-relative.x*look_sensitivity)
	camera.rotation.x=clampf(camera.rotation.x-relative.y*look_sensitivity,-1.2,1.2)

func _unhandled_input(event:InputEvent)->void:
	if event.is_action_pressed("ui_cancel"):
		Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT and not controls_locked and not mobile:
		if Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
			action_pressed.emit("attack")
		else:
			capture_mouse()
	elif event is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
		look(event.relative)
	elif event is InputEventScreenTouch:
		if event.pressed and event.position.x>get_viewport().get_visible_rect().size.x*0.38 and not controls_locked:
			touch_index=event.index
		elif not event.pressed and event.index==touch_index:
			touch_index=-1
	elif event is InputEventScreenDrag and event.index==touch_index:
		look(event.relative*1.6)
	for id in ["interact","attack","skill","guard","potion","ether","retreat","inventory","skills","build","party","cancel_build","dodge","map","save","rest"]:
		if event.is_action_pressed(id) and not event.is_echo():
			action_pressed.emit(id)

func dodge()->bool:
	if controls_locked or dodge_cooldown>0 or stamina<22:
		return false
	var input:=Input.get_vector("move_left","move_right","move_forward","move_back")
	dodge_direction=(basis*Vector3(input.x,0,input.y)).normalized() if input.length()>0.05 else -basis.z.normalized()
	dodge_time=0.31
	dodge_cooldown=1.15
	stamina-=22
	return true

func is_evading()->bool:
	return dodge_time>0.04

func _physics_process(delta:float)->void:
	dodge_cooldown=maxf(0,dodge_cooldown-delta)
	if controls_locked:
		velocity=Vector3.ZERO
		return
	if not is_on_floor():
		velocity.y-=18.0*delta
	else:
		velocity.y=-0.1
	if dodge_time>0:
		dodge_time=maxf(0,dodge_time-delta)
		velocity.x=dodge_direction.x*8.6
		velocity.z=dodge_direction.z*8.6
		camera.rotation.z=lerpf(camera.rotation.z,0.09,minf(1,delta*15))
		move_and_slide()
		return
	camera.rotation.z=lerpf(camera.rotation.z,0.0,minf(1,delta*12))
	var input:=Input.get_vector("move_left","move_right","move_forward","move_back")
	var direction:=basis*Vector3(input.x,0,input.y)
	var wants_run:bool=(Input.is_action_pressed("sprint") or mobile_run) and input.length()>0.05
	if exhausted and (not wants_run or stamina>=max_stamina*0.35):
		exhausted=false
	running=wants_run and not exhausted and stamina>0.1
	if running:
		stamina=maxf(0,stamina-delta*14.0)
		if stamina<=0:
			exhausted=true
	else:
		stamina=minf(max_stamina,stamina+delta*10.0)
	var speed:=6.15+sprint_bonus if running else 3.15
	velocity.x=move_toward(velocity.x,direction.x*speed,delta*24)
	velocity.z=move_toward(velocity.z,direction.z*speed,delta*24)
	stride+=delta*(11.0 if running else 7.0) if input.length()>0.05 else 0.0
	camera.position.y=lerpf(camera.position.y,0.65+sin(stride)*(0.035 if running else 0.018) if input.length()>0.05 else 0.65,minf(1,delta*12))
	camera.fov=lerpf(camera.fov,82.0 if running else 75.0,minf(1,delta*7))
	var turn:=Input.get_axis("look_left","look_right")
	if absf(turn)>0.01:
		rotate_y(-turn*delta*1.65)
	move_and_slide()

func gather_swing(tool:String)->void:
	clear_hand()
	tool_active=true
	var wood:=MeshFactory.material(Color("#997450"),0.84)
	var iron:=MeshFactory.material(Color("#aeb6b6"),0.42,0.65)
	if tool=="pickaxe":
		MeshFactory.cylinder(weapon_pivot,.033,.044,.76,Vector3(0,.27,0),wood)
		MeshFactory.box(weapon_pivot,Vector3(.51,.095,.09),Vector3(0,.64,0),iron,Vector3(0,0,.12))
		for side in [-1,1]:
			MeshFactory.cylinder(weapon_pivot,0,.07,.17,Vector3(side*.31,.60,0),iron,Vector3(0,0,-side*PI/2))
	elif tool=="hatchet":
		MeshFactory.cylinder(weapon_pivot,.032,.043,.65,Vector3(0,.25,0),wood)
		MeshFactory.box(weapon_pivot,Vector3(.25,.22,.07),Vector3(.11,.55,0),iron)
	elif tool=="herbal_knife":
		MeshFactory.cylinder(weapon_pivot,.04,.04,.15,Vector3(0,.08,0),wood)
		MeshFactory.box(weapon_pivot,Vector3(.085,.28,.035),Vector3(.02,.30,0),iron,Vector3(0,0,-.17))
	else:
		MeshFactory.sphere(weapon_pivot,.085,Vector3(0,.11,0),MeshFactory.material(Color("#bd9270")),Vector3(.8,1.3,1.0))
	animate_hand(false)
	attack_anim.tween_callback(func():set_visual_weapon(visual_school))

func strike(magic:bool=false)->void:
	if tool_active:set_visual_weapon(visual_school)
	animate_hand(magic)

func animate_hand(magic:bool=false)->void:
	if attack_anim and attack_anim.is_running():
		attack_anim.kill()
	weapon_pivot.rotation=Vector3(-0.29,0,-0.43)
	attack_anim=create_tween()
	attack_anim.tween_property(weapon_pivot,"rotation",Vector3(-0.84,0.12,-1.05 if magic else -0.91),0.14).set_trans(Tween.TRANS_CUBIC)
	attack_anim.tween_property(weapon_pivot,"rotation",Vector3(0.30,-0.20,0.52),0.12)
	attack_anim.tween_property(weapon_pivot,"rotation",Vector3(-0.29,0,-0.43),0.23)
