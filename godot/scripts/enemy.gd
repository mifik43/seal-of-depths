class_name ExpeditionEnemy
extends CharacterBody3D
var identity:String
var home:Vector2i
var mode:String
var parts:Dictionary={}
var slime:MeshInstance3D
var world:ExpeditionDungeon
var label:Label3D
var elapsed:float=0
var reconsider:float=0
var goal:Vector2i
var attack_anim:Tween

func setup(id:String,dungeon:ExpeditionDungeon)->void:
	identity=id
	world=dungeon
	mode=ExpeditionState.ENEMIES[id].style
	home=ExpeditionDungeon.ENEMY_CELLS[id]
	goal=home
	var boss:=id=="warden"
	var height:=2.25 if boss else 1.15 if id=="slime" else 1.76
	position=ExpeditionDungeon.cell_position(home)+Vector3(0,height/2.0,0)
	collision_layer=4
	collision_mask=1|2|4
	var collider:=CollisionShape3D.new()
	var shape:=CapsuleShape3D.new()
	shape.radius=0.48 if boss else 0.4
	shape.height=height
	collider.shape=shape
	add_child(collider)
	var root:=MeshFactory.pivot(self,Vector3(0,-height/2.0,0))
	if id=="slime":
		var mat:=MeshFactory.material(Color("#6ca384"),0.27,0.07)
		mat.emission_enabled=true
		mat.emission=Color("#23452f")
		mat.emission_energy_multiplier=0.6
		slime=MeshFactory.sphere(root,0.52,Vector3(0,0.45,0),mat,Vector3(1.0,0.86,1.0))
		for x in [-0.16,0.16]:
			MeshFactory.sphere(root,0.065,Vector3(x,0.47,-0.43),MeshFactory.glow(Color("#e1e9a1"),0.7))
	else:
		parts=MeshFactory.humanoid(root,"boss" if boss else "skeleton",Color("#98734e") if boss else Color("#646e80"),dungeon.steel_tex)
	label=world.marker(root,ExpeditionState.ENEMIES[id].name,height+0.33)

func reset_position()->void:
	var height:float=2.25 if identity=="warden" else 1.15 if identity=="slime" else 1.76
	global_position=ExpeditionDungeon.cell_position(home)+Vector3(0,height/2.0,0)
	velocity=Vector3.ZERO
	goal=home

func can_see(pos:Vector3)->bool:
	var origin:=global_position
	var ray:=PhysicsRayQueryParameters3D.create(origin,pos,1,[get_rid()])
	return get_world_3d().direct_space_state.intersect_ray(ray).is_empty()

func update_motion(delta:float,player:ExpeditionPlayer,paused:bool)->bool:
	if not visible or paused:
		velocity=Vector3.ZERO
		return false
	elapsed+=delta
	reconsider-=delta
	var current:=ExpeditionDungeon.world_cell(global_position)
	var target:=ExpeditionDungeon.world_cell(player.global_position)
	var horizontal:=Vector2(player.global_position.x-global_position.x,player.global_position.z-global_position.z)
	var distance:=horizontal.length()
	var sees:=distance<10.0 and can_see(player.global_position)
	var aggressive:=mode=="aggressive" and sees
	var territorial:=mode=="territorial" and sees and distance<4.2
	if (aggressive or territorial) and distance<1.85:
		return true
	if identity=="warden":
		if sees:
			look_at(Vector3(player.global_position.x,global_position.y,player.global_position.z),Vector3.UP)
		return false
	if aggressive and current.distance_to(home)<5.0:
		goal=target
	elif reconsider<=0:
		goal=home
		# Deterministic two to three cell patrol, no teleporting through walls.
		var choices:Array[Vector2i]=[]
		for dir in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
			var candidate:Vector2i=home+dir
			if ExpeditionDungeon.walkable(candidate) and not world.grid.is_point_solid(candidate):
				choices.append(candidate)
		if not choices.is_empty() and current==home:
			goal=choices[floori(elapsed/4.0)%choices.size()]
		reconsider=3.0
	if not world.grid.is_in_boundsv(current) or not world.grid.is_in_boundsv(goal):
		velocity=Vector3.ZERO
		return false
	var path:=world.grid.get_id_path(current,goal,true)
	var next:Vector2i=path[1] if path.size()>=2 else goal
	var destination:=ExpeditionDungeon.cell_position(next)
	var vector:=Vector3(destination.x-global_position.x,0,destination.z-global_position.z)
	if vector.length()>0.12:
		var direction:=vector.normalized()
		var speed:=1.7 if aggressive else 0.75
		velocity=Vector3(direction.x*speed,-0.08,direction.z*speed)
		# Rotate towards the physical movement; arms and legs are separate.
		if direction.length()>0.01:
			look_at(global_position+direction,Vector3.UP)
		move_and_slide()
		if not parts.is_empty() and (attack_anim==null or not attack_anim.is_running()):
			parts.left_leg.rotation.x=sin(elapsed*8.0)*0.46
			parts.right_leg.rotation.x=-parts.left_leg.rotation.x
			parts.left_arm.rotation.x=-parts.left_leg.rotation.x*0.52
			parts.right_arm.rotation.x=-parts.right_leg.rotation.x*0.52
		if slime:
			slime.scale.y=0.86+sin(elapsed*5.0)*0.08
	else:
		velocity=Vector3.ZERO
		if not parts.is_empty():
			parts.left_leg.rotation.x=0
			parts.right_leg.rotation.x=0
	return false

func attack()->void:
	if attack_anim and attack_anim.is_running():
		attack_anim.kill()
	attack_anim=create_tween()
	if not parts.is_empty():
		var arm:Node3D=parts.right_arm
		attack_anim.tween_property(arm,"rotation:x",-1.3,0.16)
		attack_anim.tween_property(arm,"rotation:x",0.7,0.12)
		attack_anim.tween_property(arm,"rotation:x",0.0,0.22)
	elif slime:
		attack_anim.tween_property(slime,"scale",Vector3(1.14,0.65,1.22),0.16)
		attack_anim.tween_property(slime,"scale",Vector3(1.0,0.86,1.0),0.23)

func defeated()->void:
	collision_layer=0
	collision_mask=0
	var tween:=create_tween()
	tween.tween_property(self,"rotation:z",PI*0.48,0.42)
	tween.parallel().tween_property(self,"position:y",0.25,0.42)
	tween.tween_callback(hide)
