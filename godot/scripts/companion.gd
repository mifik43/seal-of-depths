class_name ExpeditionCompanion
extends CharacterBody3D
## Tiny independently trained neural action policy. Deterministic game rules
## remain authoritative, including visibility, range, cooldowns and resources.
var role:String
var world:ExpeditionDungeon
var parts:Dictionary
var model:Node3D
var label:Label3D
var think_clock:float=0
var action_clock:float=0
var phase:float=0
var pose_clock:float=0
var last_decision:String="следует"
const NAMES:={"guardian":"Рунар · страж","mystic":"Эйра · целительница"}
const ACTIONS:=["follow","attack","guard","heal"]

static func infer(id:String,features:Array)->String:
	if not ExpeditionCompanionWeights.MODELS.has(id) or features.size()!=7:
		return "follow"
	var m:Dictionary=ExpeditionCompanionWeights.MODELS[id]
	var hidden:Array[float]=[]
	for j in range(18):
		var value:float=float(m.b1[j])
		for i in range(7):
			value+=clampf(float(features[i]),0,1)*float(m.w1[i][j])
		hidden.append(maxf(0,value))
	var best:float=-INF
	var index:int=0
	for j in range(4):
		var value:float=float(m.b2[j])
		for i in range(18):
			value+=hidden[i]*float(m.w2[i][j])
		if value>best:
			best=value
			index=j
	return ACTIONS[index]

func setup(id:String,area:ExpeditionDungeon,pos:Vector3)->void:
	role=id
	world=area
	position=pos
	collision_layer=0
	collision_mask=1
	floor_snap_length=0.55
	var collider:=CollisionShape3D.new()
	var capsule:=CapsuleShape3D.new()
	capsule.height=1.72
	capsule.radius=0.32
	collider.shape=capsule
	add_child(collider)
	model=MeshFactory.pivot(self,Vector3(0,-0.86,0))
	parts=MeshFactory.humanoid(model,"npc",Color("#436d87") if role=="guardian" else Color("#926caa"),area.steel_tex)
	var hand:=MeshFactory.attachment(parts.skeleton,"right_arm")
	if role=="guardian":
		MeshFactory.sword(hand,Vector3(0,-0.52,0),true)
	else:
		MeshFactory.cylinder(hand,0.04,0.05,0.9,Vector3(0,-0.40,0),MeshFactory.material(Color("#785f44")))
		MeshFactory.sphere(hand,0.15,Vector3(0,-0.82,0),MeshFactory.glow(Color("#a2e3bf"),1.1))
	label=world.marker(model,NAMES[id],2.0)

func sees(point:Vector3)->bool:
	return get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(global_position,point,1,[get_rid()])).is_empty()

func recover_ground()->void:
	# Character-body collision recovery can occasionally push an actor below
	# terrain after steep slopes/scene arrival. Keep the rescue local.
	if position.y>=world.ground_height(position)+.2:return
	var current:=ExpeditionDungeon.world_cell(position)
	for offset in [Vector2i.ZERO,Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN,Vector2i(-1,-1),Vector2i(-1,1),Vector2i(1,-1),Vector2i(1,1)]:
		var candidate:Vector2i=current+offset
		if not world.grid.is_in_boundsv(candidate) or world.grid.is_point_solid(candidate):continue
		var point:=ExpeditionDungeon.cell_position(candidate)
		point.y=world.ground_height(point)+.86
		position=point
		velocity=Vector3.ZERO
		return

func navigation_cell()->Vector2i:
	var current:=ExpeditionDungeon.world_cell(position)
	if world.grid.is_in_boundsv(current) and not world.grid.is_point_solid(current):return current
	# A broad-phase grid cell represents a whole 4m square, while tree
	# trunks occupy only part of it. Return to the nearest physically clear
	# adjacent navigation cell rather than becoming stuck in that square.
	var best:=INF
	var found:=Vector2i(-10000,-10000)
	for offset in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN,Vector2i(-1,-1),Vector2i(-1,1),Vector2i(1,-1),Vector2i(1,1)]:
		var candidate:Vector2i=current+offset
		if not world.grid.is_in_boundsv(candidate) or world.grid.is_point_solid(candidate):continue
		var point:=ExpeditionDungeon.cell_position(candidate)
		point.y=world.ground_height(point)+.86
		var distance:=position.distance_to(point)
		if distance<best and sees(point):
			best=distance
			found=candidate
	return found

func move_toward_point(delta:float,target:Vector3,speed:float)->void:
	recover_ground()
	var actual:=ExpeditionDungeon.world_cell(position)
	var current:=navigation_cell()
	var goal:=ExpeditionDungeon.world_cell(target)
	if not world.grid.is_in_boundsv(current) or not world.grid.is_in_boundsv(goal):
		velocity=Vector3.ZERO
		return
	var route:=world.grid.get_id_path(current,goal,true)
	if route.is_empty():
		velocity=Vector3.ZERO
		return
	var dest:=ExpeditionDungeon.cell_position(current if actual!=current else route[1] if route.size()>1 else goal)
	if actual==current and current==goal:dest=target
	var vector:=Vector3(dest.x-position.x,0,dest.z-position.z)
	if vector.length()<0.45:
		velocity=Vector3.ZERO
		return
	var direction:=vector.normalized()
	velocity=direction*speed+Vector3(0,-0.1 if is_on_floor() else velocity.y-18.0*delta,0)
	look_at(position+direction,Vector3.UP)
	move_and_slide()
	MeshFactory.walk_pose(parts,phase*9.0)

func animate(kind:String)->void:
	last_decision={"attack":"атакует","guard":"прикрывает","heal":"исцеляет","gather":"добывает"}.get(kind,"следует")
	label.text=NAMES[role]+" · "+last_decision
	pose_clock=0.6
	var angle:float=-1.2 if kind=="attack" else -0.75
	MeshFactory.joint(parts,"right_arm",angle)
	var rig:=parts
	create_tween().tween_method(func(val:float):MeshFactory.joint(rig,"right_arm",val),angle,0.45,0.28)
	if kind=="heal" or kind=="guard":
		var light:=OmniLight3D.new()
		light.light_color=Color("#96edb9") if kind=="heal" else Color("#7eb8ed")
		light.light_energy=1.4
		light.omni_range=3.0
		add_child(light)
		create_tween().tween_property(light,"light_energy",0.0,0.65)
		create_tween().tween_callback(light.queue_free).set_delay(0.7)

func update_motion(delta:float,player:ExpeditionPlayer,enabled:bool,paused:bool,target:ExpeditionWildMob=null,mode:String="follow")->void:
	visible=enabled
	if not enabled or paused:
		velocity=Vector3.ZERO
		return
	phase+=delta
	action_clock=maxf(0,action_clock-delta)
	pose_clock=maxf(0,pose_clock-delta)
	if pose_clock==0:
		label.text=NAMES[role]+(" · избегает боя" if mode=="avoid" else " · охраняет" if mode=="guard" else " · готовит лечение" if mode=="heal" else "")
	var away:=Vector2(player.position.x-position.x,player.position.z-position.z).length()
	# Recover only on a distant, safe walkable point. Normally follow A*.
	if away>25:
		var candidate:=ExpeditionDungeon.world_cell(player.position)+Vector2i(-1,0)
		if world.grid.is_in_boundsv(candidate) and not world.grid.is_point_solid(candidate):
			var p:=ExpeditionDungeon.cell_position(candidate)
			position=p+Vector3(0,world.ground_height(p)+0.86,0)
			return
	var wanted:Vector3=player.position+player.global_transform.basis.x*(1.9 if role=="guardian" else -1.9)
	if mode=="avoid":wanted=player.position+player.global_transform.basis.z*2.7
	var chase:=target!=null and mode in ["attack","follow"] and away<10
	var reach:=1.9 if role=="guardian" else 4.1
	if chase:
		if position.distance_to(target.position)>reach:
			wanted=target.position
		else:
			velocity=Vector3.ZERO
			if pose_clock==0:MeshFactory.walk_pose(parts,0,0)
			return
	if away>2.65 or chase:
		move_toward_point(delta,wanted,4.9 if away>8 else 3.35)
	else:
		velocity=Vector3.ZERO
		if pose_clock==0:MeshFactory.walk_pose(parts,0,0)

func wait_at(point:Vector3)->void:
	if not visible or position.distance_to(point)>.2:position=point
	visible=true
	velocity=Vector3.ZERO
	label.text=NAMES[role]+" · ждёт в городе"
	MeshFactory.walk_pose(parts,0,0)
