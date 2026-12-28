class_name ExpeditionPlayer
extends CharacterBody3D
signal action_pressed(id: String)
var camera:Camera3D
var body_art:ExpeditionPlayerBody
var realm_wings:Node3D
var wing_clock:=0.0
var wing_ascent:=false
var weapon_pivot:Node3D
var mobile:bool=false
var controls_locked:bool=true
var look_sensitivity:float=0.0026
var attack_anim:Tween
var recoil_anim:Tween
var visual_school:String="blade"
var visual_item:String=""
var visual_enchant:String=""
var rune_marks:Node3D
var tool_active:bool=false
var touch_index:int=-1
var touch_sensitivity:float=1.0
var mobile_mouse_look:bool=false
var pending_touch_look:Vector2=Vector2.ZERO
var stamina:float=100
var max_stamina:float=100
var sprint_bonus:float=0
var running:bool=false
var exhausted:bool=false
var stride:float=0
var mobile_run:bool=false
var stick_sprint:bool=false
var dodge_time:float=0
var dodge_cooldown:float=0
var dodge_direction:Vector3=Vector3.ZERO
var bow_strings:Array[MeshInstance3D]=[]
var bow_arrow:Node3D


func build(race_id:String="human",class_id:String="warrior") -> void:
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
	body_art=ExpeditionPlayerBody.new()
	add_child(body_art)
	body_art.configure(race_id,class_id)
	weapon_pivot=MeshFactory.pivot(camera,hand_rest_position())
	weapon_pivot.rotation=hand_rest_rotation()
	get_viewport().size_changed.connect(refresh_hand_frame)
	set_visual_weapon("blade")

func hand_width_factor()->float:
	var sz:=get_viewport().get_visible_rect().size
	return clampf((sz.x/maxf(1.0,sz.y))/1.55,.47,1.0)

func hand_rest_position()->Vector3:
	return Vector3(.45*hand_width_factor(),-.49,-.80)

func hand_rest_rotation()->Vector3:
	return Vector3(-.26,-.04,-.34*hand_width_factor())

func refresh_hand_frame()->void:
	reset_touch_look()
	if is_instance_valid(weapon_pivot) and not (is_instance_valid(attack_anim) and attack_anim.is_running()):
		weapon_pivot.position=hand_rest_position()
		weapon_pivot.rotation=hand_rest_rotation()

func set_visual_weapon(school:String,item_id:String="",enchantment:String="")->void:
	visual_school=school
	visual_item=item_id
	tool_active=false
	clear_hand()
	build_weapon(school)
	build_grip()
	set_visual_enchant(enchantment)
	if is_instance_valid(body_art):body_art.sync_weapon(weapon_pivot)

func clear_hand()->void:
	rune_marks=null
	bow_strings.clear()
	bow_arrow=null
	for child in weapon_pivot.get_children():
		weapon_pivot.remove_child(child)
		child.queue_free()

func build_weapon(school:String)->void:
	if school=="bow":
		build_bow()
	elif school=="pierce":
		MeshFactory.sword(weapon_pivot,Vector3.ZERO,false,"dagger")
	elif school=="light" and visual_item in ["warden_blade","moon_edge"]:
		MeshFactory.sword(weapon_pivot,Vector3.ZERO,true)
	elif school=="fire" or school=="light":
		MeshFactory.weapon_staff(weapon_pivot,school=="light")
	elif school=="impact":
		MeshFactory.weapon_mace(weapon_pivot,visual_item in ["forge_hammer","camp_axe"])
	else:
		MeshFactory.sword(weapon_pivot)

## Small inlaid runes are attached to the weapon, not to the camera or
## player world position. They survive a gathering animation but are hidden
## on tools. A school change replaces all previous geometry/materials.
func set_visual_enchant(school:String)->void:
	visual_enchant=school if ExpeditionMagic.SCHOOLS.has(school) else ""
	if is_instance_valid(rune_marks):
		weapon_pivot.remove_child(rune_marks)
		rune_marks.queue_free()
	rune_marks=null
	if visual_enchant.is_empty() or tool_active:return
	rune_marks=MeshFactory.pivot(weapon_pivot)
	rune_marks.name="WeaponRuneInlay"
	var tint:=Color(ExpeditionMagic.SCHOOLS[visual_enchant].color)
	var m:=MeshFactory.glow(tint,.85)
	m.roughness=.38
	m.metallic=.18
	# Different physical placement for shaped weapons; no large light attached
	# to the camera (it would wash out nearby walls).
	if visual_school=="bow":
		for side in [-1,1]:
			for y in [.18,.27,.36]:
				var mark:=MeshFactory.box(rune_marks,Vector3(.034,.009,.006),Vector3(0,side*y,-.076),m,Vector3(0,0,side*.5))
				mark.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	elif visual_school in ["fire","light","impact"] and not visual_item in ["warden_blade","moon_edge"]:
		for y in [.24,.33,.41]:
			for side in [-1,1]:
				var mark:=MeshFactory.box(rune_marks,Vector3(.027,.027,.005),Vector3(0,y,side*.030),m,Vector3(0,0,PI/4))
				mark.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	else:
		var short_blade:=visual_school=="pierce"
		var count:=2 if short_blade else 5
		for i in range(count):
			var y:=.215+float(i)*(.045 if short_blade else .073)
			for side in [-1,1]:
				for angle in [-.57,.57]:
					var mark:=MeshFactory.box(rune_marks,Vector3(.021 if short_blade else .028,.003,.002),Vector3(0,y,side*.012),m,Vector3(0,0,angle))
					mark.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func bow_link(mesh:MeshInstance3D,a:Vector3,b:Vector3)->void:
	var direction:=b-a
	mesh.position=(a+b)*.5
	mesh.scale.y=direction.length()
	if direction.length()>0.0001:mesh.quaternion=Quaternion(Vector3.UP,direction.normalized())

func build_bow()->void:
	# Original stylized wood limbs and a visible draw string, attached to the
	# camera hand. Decorative game meshes, with no physics or hit rules.
	var wood:=MeshFactory.material(Color("#b38b51"),.65)
	var binding:=MeshFactory.material(Color("#64674a"),.95)
	var cord:=MeshFactory.material(Color("#dfce9e"),.8)
	var frame:=MeshFactory.pivot(weapon_pivot,Vector3.ZERO)
	frame.name="ArcherBow"
	for side in [-1,1]:
		var points:=[Vector3(0,0,0),Vector3(0,side*.18,-.045),Vector3(0,side*.37,-.015),Vector3(0,side*.52,.085),Vector3(0,side*.59,.19)]
		for i in range(points.size()-1):
			var radius:float=.037-float(i)*.005
			var limb:=MeshFactory.cylinder(frame,radius*.85,radius,1.0,Vector3.ZERO,wood)
			bow_link(limb,points[i],points[i+1])
		bow_strings.append(MeshFactory.cylinder(frame,.007,.007,1.0,Vector3.ZERO,cord))
	MeshFactory.cylinder(frame,.047,.047,.19,Vector3.ZERO,binding)
	bow_arrow=MeshFactory.pivot(frame,Vector3(0,.06,-.10))
	bow_arrow.name="NockedArrow"
	ExpeditionEffects.arrow_mesh(bow_arrow,false)
	pose_bow(0.0)

func pose_bow(draw:float)->void:
	if bow_strings.size()!=2 or not is_instance_valid(bow_arrow):return
	var center:=Vector3(0,.035,.19+draw*.31)
	bow_link(bow_strings[0],Vector3(0,-.59,.19),center)
	bow_link(bow_strings[1],center,Vector3(0,.59,.19))
	bow_arrow.position=Vector3(0,.035,center.z-.2)

func build_grip()->void:
	# Hand and forearm stay attached to the actual held weapon, including
	# during equipped-item changes. No floating hilt or extra collision.
	var glove:=MeshFactory.material(Color("#5e4937"),.91,0,preload("res://assets/material-leather-v1.webp"))
	var cuff:=MeshFactory.material(Color("#49524d"),.93,0,preload("res://assets/material-cloth-v1.webp"))
	var seam:=MeshFactory.material(Color("#b19a71"),.85)
	var grip:=MeshFactory.pivot(weapon_pivot,Vector3(0,.09,.045))
	grip.name="GlovedGrip"
	MeshFactory.sphere(grip,.085,Vector3(.035,-.01,.021),glove,Vector3(.84,1.02,1.1))
	for i in range(4):
		var y:float=-.065+float(i)*.041
		MeshFactory.sphere(grip,.031,Vector3(-.035,y,.023),glove,Vector3(1.44,.78,.96))
		MeshFactory.sphere(grip,.028,Vector3(-.065,y,-.014),glove,Vector3(.9,.76,1.32))
	MeshFactory.sphere(grip,.034,Vector3(.065,.065,-.006),glove,Vector3(.8,1.48,.9))
	var arm:=MeshFactory.pivot(grip,Vector3(.035,-.075,.045))
	arm.rotation=Vector3(-.19,0,-.12)
	MeshFactory.character_profile(arm,[[-.38,.104,.085,0,0],[-.28,.106,.091,0,0],[-.18,.096,.087,0,0],[-.11,.086,.075,0,0],[-.035,.069,.061,0,0],[.015,.064,.057,0,0]],cuff,"cloth",24)
	var bracer:=MeshFactory.material(Color("#574638"),.85,0,preload("res://assets/material-leather-v1.webp"))
	MeshFactory.character_profile(arm,[[-.20,.102,.091,0,0],[-.18,.103,.092,0,0],[-.09,.087,.077,0,0],[-.055,.080,.069,0,0],[-.035,.075,.066,0,0]],bracer,"",24)
	for y in [-.165,-.091]:
		MeshFactory.character_profile(arm,[[y-.012,.096,.086,0,0],[y,.098,.088,0,0],[y+.012,.096,.086,0,0]],glove,"",20)
	for x in [-.04,-.013,.014,.041]:
		MeshFactory.sphere(grip,.009,Vector3(x,-.084,.123),seam)

func lock_controls(locked:bool)->void:
	controls_locked=locked
	if locked:
		Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
		reset_touch_look()
		stick_sprint=false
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

func reset_touch_look()->void:
	touch_index=-1
	mobile_mouse_look=false
	pending_touch_look=Vector2.ZERO

func set_touch_sensitivity(value:float)->void:
	touch_sensitivity=clampf(value,.6,2.0) if is_finite(value) else 1.0

## The same fraction of the display moves the view by the same angle on a
## large tablet and a small phone. The viewport already transforms input
## coordinates to its logical resolution; no raw-pixel DPI assumption.
func queue_touch_look(relative:Vector2)->void:
	if controls_locked or not mobile or not relative.is_finite():return
	var extent:=get_viewport().get_visible_rect().size
	var normalized:=Vector2(relative.x/maxf(1,extent.x),relative.y/maxf(1,extent.y)).limit_length(.35)
	pending_touch_look+=Vector2(normalized.x*TAU*.9,normalized.y*PI*.82)*touch_sensitivity

func apply_smoothed_touch_look(delta:float)->void:
	if controls_locked or not mobile:
		pending_touch_look=Vector2.ZERO
		return
	if pending_touch_look==Vector2.ZERO:return
	var movement:=pending_touch_look*(1.0-exp(-maxf(0,delta)*32.0))
	if pending_touch_look.length()<.001:
		movement=pending_touch_look
	pending_touch_look-=movement
	rotate_y(-movement.x)
	camera.rotation.x=clampf(camera.rotation.x-movement.y,-1.2,1.2)

func set_realm_wings(equipped:bool)->void:
	if equipped and not is_instance_valid(realm_wings):realm_wings=ExpeditionRealmWings.build(self)
	if is_instance_valid(realm_wings):realm_wings.visible=equipped

func _process(delta:float)->void:
	if is_instance_valid(body_art):
		body_art.pose(delta,global_transform.basis.inverse()*velocity,running,dodge_time,controls_locked)
	wing_clock+=delta
	ExpeditionRealmWings.pose(realm_wings,wing_clock,wing_ascent)
	if mobile:apply_smoothed_touch_look(delta)

## Only the initial world press comes through unhandled input. Once a finger
## owns the camera, its drags/release remain ours even over a combat button.
## Other fingers continue through GUI routing independently (stick/skills).
func _input(event:InputEvent)->void:
	if not mobile:return
	if event is InputEventScreenTouch and event.index==touch_index and (not event.pressed or event.canceled):
		touch_index=-1
		get_viewport().set_input_as_handled()
	elif event is InputEventScreenDrag and event.index==touch_index:
		queue_touch_look(event.relative)
		get_viewport().set_input_as_handled()
	elif mobile_mouse_look and event.device!=InputEvent.DEVICE_ID_EMULATION:
		if event is InputEventMouseMotion:
			queue_touch_look(event.relative)
			get_viewport().set_input_as_handled()
		elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT and not event.pressed:
			mobile_mouse_look=false
			get_viewport().set_input_as_handled()

func _notification(what:int)->void:
	if what in [NOTIFICATION_APPLICATION_FOCUS_OUT,NOTIFICATION_APPLICATION_PAUSED]:reset_touch_look()

func _unhandled_input(event:InputEvent)->void:
	if event.is_action_pressed("ui_cancel"):
		Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT and not controls_locked and not mobile:
		if Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
			action_pressed.emit("attack")
		else:
			capture_mouse()
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT and mobile and event.device!=InputEvent.DEVICE_ID_EMULATION and not controls_locked and touch_index<0 and event.position.x>get_viewport().get_visible_rect().size.x*.35:
		mobile_mouse_look=true
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED and not mobile:
		look(event.relative)
	elif event is InputEventScreenTouch:
		if mobile and event.pressed and not event.canceled and touch_index<0 and not mobile_mouse_look and event.position.x>get_viewport().get_visible_rect().size.x*.35 and not controls_locked:
			touch_index=event.index
			get_viewport().set_input_as_handled()
	for id in ["interact","attack","skill","guard","potion","ether","retreat","inventory","skills","build","party","cancel_build","dodge","map","save","rest","target_lock","field_ability_1","field_ability_2"]:
		if event.is_action_pressed(id) and not event.is_echo():
			action_pressed.emit(id)

func movement_input()->Vector2:
	# The touch stick provides a radial dead zone and analog strengths already.
	# Applying the InputMap default dead zone a second time makes its first
	# half feel unresponsive. Desktop keeps the original InputMap behaviour.
	return Input.get_vector("move_left","move_right","move_forward","move_back",0.0 if mobile else -1.0)

func dodge()->bool:
	if controls_locked or dodge_cooldown>0 or stamina<22:
		return false
	var input:=movement_input()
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
		if is_instance_valid(body_art):body_art.refresh_contact(self)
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
		if is_instance_valid(body_art):body_art.refresh_contact(self)
		return
	camera.rotation.z=lerpf(camera.rotation.z,0.0,minf(1,delta*12))
	var input:=movement_input()
	var direction:=basis*Vector3(input.x,0,input.y)
	var wants_run:bool=(Input.is_action_pressed("sprint") or mobile_run or (mobile and stick_sprint)) and input.length()>0.05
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
	if is_instance_valid(body_art):body_art.refresh_contact(self)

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
	build_grip()
	if is_instance_valid(body_art):body_art.sync_weapon(weapon_pivot)
	animate_hand(false)
	attack_anim.tween_callback(func():set_visual_weapon(visual_school,visual_item,visual_enchant))

func strike(magic:bool=false)->void:
	if tool_active:set_visual_weapon(visual_school,visual_item,visual_enchant)
	animate_hand(magic)

func animate_hand(magic:bool=false)->void:
	if is_instance_valid(body_art):body_art.begin_attack(visual_school,magic)
	if attack_anim and attack_anim.is_running():attack_anim.kill()
	weapon_pivot.rotation=hand_rest_rotation()
	weapon_pivot.position=hand_rest_position()
	attack_anim=create_tween()
	if not tool_active and visual_school=="bow" and is_instance_valid(bow_arrow):
		bow_arrow.show()
		pose_bow(0.0)
		attack_anim.tween_method(pose_bow,0.0,1.0,.17)
		attack_anim.parallel().tween_property(weapon_pivot,"rotation",Vector3(-.12,0,-.17),.17)
		attack_anim.tween_callback(func():
			if is_instance_valid(bow_arrow):bow_arrow.hide())
		attack_anim.tween_method(pose_bow,1.0,0.0,.065)
		attack_anim.tween_property(weapon_pivot,"rotation",hand_rest_rotation(),.22)
		attack_anim.tween_callback(func():
			if is_instance_valid(bow_arrow):bow_arrow.show())
		return
	var prep:=Vector3(-.84,.12,-.91)
	var swing:=Vector3(.30,-.20,.52)
	var thrust:=Vector3(.30,-.43,-.93)
	var windup:=Vector3(.54,-.48,-.64)
	if not tool_active and visual_school=="pierce":
		prep=Vector3(-.26,.04,-.24)
		swing=Vector3(.17,-.07,-.12)
		thrust=Vector3(.27,-.32,-1.16)
	elif not tool_active and (magic or visual_school in ["fire","light"]):
		prep=Vector3(-.64,.18,-.35)
		swing=Vector3(-.10,-.18,.06)
		thrust=Vector3(.27,-.35,-1.01)
	elif not tool_active and visual_school=="impact":
		prep=Vector3(-1.28,.05,-.35)
		swing=Vector3(.55,-.12,.21)
		thrust=Vector3(.36,-.38,-1.04)
	windup.x*=hand_width_factor()
	thrust.x*=hand_width_factor()
	attack_anim.tween_property(weapon_pivot,"rotation",prep,.14).set_trans(Tween.TRANS_CUBIC)
	attack_anim.parallel().tween_property(weapon_pivot,"position",windup,.14)
	attack_anim.tween_property(weapon_pivot,"rotation",swing,.12)
	attack_anim.parallel().tween_property(weapon_pivot,"position",thrust,.12)
	attack_anim.tween_property(weapon_pivot,"rotation",hand_rest_rotation(),.23)
	attack_anim.parallel().tween_property(weapon_pivot,"position",hand_rest_position(),.23)

## Brief weapon recoil on damage. Camera aim and movement remain unchanged.
func impact_recoil()->void:
	if not is_instance_valid(weapon_pivot) or (is_instance_valid(attack_anim) and attack_anim.is_running()):return
	if is_instance_valid(recoil_anim) and recoil_anim.is_running():recoil_anim.kill()
	weapon_pivot.position=hand_rest_position()
	recoil_anim=create_tween()
	recoil_anim.tween_property(weapon_pivot,"position",hand_rest_position()+Vector3(.04,-.04,.12),.075)
	recoil_anim.tween_property(weapon_pivot,"position",hand_rest_position(),.18)
