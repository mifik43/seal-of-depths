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
var dragon_rig:Dictionary={}
var dragon_strike:float=0.0

func setup(id:String,dungeon:ExpeditionDungeon,spawn:Vector2i=Vector2i(-1,-1))->void:
	identity=id
	world=dungeon
	mode=ExpeditionState.ENEMIES[id].style
	home=ExpeditionDungeon.ENEMY_CELLS[id] if spawn.x<0 else spawn
	goal=home
	var boss:=id in ["warden","golem","lich","reaver","obsidian_guard","obsidian_mage","obsidian_dragon"]
	var height:=2.65 if id=="obsidian_dragon" else 2.25 if boss else 1.15 if id=="slime" else 1.76
	position=ExpeditionDungeon.cell_position(home)+Vector3(0,height/2.0,0)
	collision_layer=4
	collision_mask=1|2|4
	var collider:=CollisionShape3D.new()
	var shape:=CapsuleShape3D.new()
	shape.radius=0.75 if id=="obsidian_dragon" else 0.48 if boss else 0.4
	shape.height=height
	collider.shape=shape
	add_child(collider)
	var root:=MeshFactory.pivot(self,Vector3(0,-height/2.0,0))
	if id=="obsidian_dragon":
		dragon_rig=ExpeditionObsidianDragon.build(root)
	elif id=="slime":
		var mat:=MeshFactory.material(Color("#6ca384"),0.27,0.07)
		mat.emission_enabled=true
		mat.emission=Color("#23452f")
		mat.emission_energy_multiplier=0.6
		slime=MeshFactory.sphere(root,0.52,Vector3(0,0.45,0),mat,Vector3(1.0,0.86,1.0))
		for x in [-0.16,0.16]:
			MeshFactory.sphere(root,0.065,Vector3(x,0.47,-0.43),MeshFactory.glow(Color("#e1e9a1"),0.7))
	else:
		parts=MeshFactory.humanoid(root,"lich" if id=="obsidian_mage" else "reaver" if id=="obsidian_guard" else id if id in ["shade","reaver","lich"] else "boss" if boss else "skeleton",Color("#587e83") if id=="golem" else Color("#6a477e") if id=="lich" else Color("#9b644b") if id=="reaver" else Color("#7d7a9a") if id=="shade" else Color("#98734e") if boss else Color("#646e80"),dungeon.steel_tex)
	label=world.marker(root,ExpeditionState.ENEMIES[id].name,height+0.33)

func reset_position()->void:
	var height:float=2.65 if identity=="obsidian_dragon" else 2.25 if identity in ["warden","golem","lich","reaver","obsidian_guard","obsidian_mage","obsidian_dragon"] else 1.15 if identity=="slime" else 1.76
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
	if not dragon_rig.is_empty():
		ExpeditionObsidianDragon.pose(dragon_rig,elapsed,velocity.length()*.9,dragon_strike)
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
	if identity in ["warden","golem","lich","reaver","obsidian_guard","obsidian_mage","obsidian_dragon"]:
		if sees:
			look_at(Vector3(player.global_position.x,global_position.y,player.global_position.z),Vector3.UP)
			if distance>1.8 and distance<4.2 and global_position.distance_to(ExpeditionDungeon.cell_position(home))<4.4:
				var step:=Vector3(horizontal.x,0,horizontal.y).normalized()
				velocity=step*0.72+Vector3(0,-0.08,0)
				move_and_slide()
				if not parts.is_empty():
					MeshFactory.walk_pose(parts,elapsed*5.0,0.30)
		return false
	if aggressive and current.distance_to(home)<5.0:
		goal=target
	elif reconsider<=0:
		goal=home
		# Deterministic two to three cell patrol, no teleporting through walls.
		var choices:Array[Vector2i]=[]
		for dir in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
			var candidate:Vector2i=home+dir
			if world.grid.is_in_boundsv(candidate) and not world.grid.is_point_solid(candidate):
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
			MeshFactory.walk_pose(parts,elapsed*8.0)
		if slime:
			slime.scale.y=0.86+sin(elapsed*5.0)*0.08
	else:
		velocity=Vector3.ZERO
		if not parts.is_empty():
			MeshFactory.walk_pose(parts,0,0)
			MeshFactory.joint(parts,"head",sin(elapsed*1.3)*0.06,Vector3.UP)
	return false

func attack()->void:
	if attack_anim and attack_anim.is_running():
		attack_anim.kill()
	attack_anim=create_tween()
	if not dragon_rig.is_empty():
		attack_anim.tween_property(self,"dragon_strike",1.0,.22)
		attack_anim.tween_property(self,"dragon_strike",0.0,.32)
	elif not parts.is_empty():
		attack_anim.tween_method(pose_strike,0.0,-1.3,0.16)
		attack_anim.tween_method(pose_strike,-1.3,0.7,0.12)
		attack_anim.tween_method(pose_strike,0.7,0.0,0.22)
	elif slime:
		attack_anim.tween_property(slime,"scale",Vector3(1.14,0.65,1.22),0.16)
		attack_anim.tween_property(slime,"scale",Vector3(1.0,0.86,1.0),0.23)

func pose_strike(angle:float)->void:
	MeshFactory.joint(parts,"right_arm",angle)
	MeshFactory.joint(parts,"torso",angle*0.15,Vector3.UP)

func defeated()->void:
	collision_layer=0
	collision_mask=0
	var tween:=create_tween()
	tween.tween_property(self,"rotation:z",PI*0.48,0.42)
	tween.parallel().tween_property(self,"position:y",0.25,0.42)
	tween.tween_callback(hide)
