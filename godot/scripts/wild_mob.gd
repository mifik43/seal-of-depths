class_name ExpeditionWildMob
extends CharacterBody3D
var kind:String
var home:Vector2i
var world:ExpeditionDungeon
var health:int
var hot:bool=false
var hero_engaged:bool=false
var timer:float=0
var attack_cooldown:float=0
var patrol_clock:float=0
var respawn:float=0
var live:bool=true
var label:Label3D
var parts:Dictionary={}
var wolf_legs:Array[Node3D]=[]
var model:Node3D
var phase:float=0
var goal:Vector2i
var attack_tween:Tween

func setup(id:String,cell:Vector2i,area:ExpeditionDungeon)->void:
	kind=id
	home=cell
	goal=cell
	world=area
	health=int(ExpeditionState.FIELD_MOBS[id].hp)
	collision_layer=4
	collision_mask=1|2|4
	var collider:=CollisionShape3D.new()
	var shape:=CapsuleShape3D.new()
	shape.radius=0.44
	shape.height=1.5 if kind=="bandit" else 0.96
	collider.shape=shape
	add_child(collider)
	position=ExpeditionDungeon.cell_position(home)+Vector3(0,shape.height*0.5,0)
	model=MeshFactory.pivot(self,Vector3(0,-shape.height*0.5,0))
	if kind=="wolf":
		build_wolf()
	elif kind=="bandit":
		parts=MeshFactory.humanoid(model,"npc",Color("#72604d"),world.steel_tex)
		var limb:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"right_arm")
		MeshFactory.sword(limb,Vector3(0,-0.45,0))
	else:
		var skin:=MeshFactory.material(Color("#6d9970"),0.28,0.07)
		MeshFactory.sphere(model,0.47,Vector3(0,0.44,0),skin,Vector3(1.25,0.86,1.05))
		for i in range(5):
			var a:=float(i)*TAU/5.0
			MeshFactory.sphere(model,0.13,Vector3(cos(a)*0.39,0.64,sin(a)*0.34),MeshFactory.glow(Color("#91c1a0"),0.45))
		for x in [-0.16,0.16]:
			MeshFactory.sphere(model,0.07,Vector3(x,0.45,-0.43),MeshFactory.glow(Color("#eac986"),0.9))
	label=world.marker(model,"",1.77 if kind=="bandit" else 1.22)
	refresh_label()

func build_wolf()->void:
	var fur:=MeshFactory.material(Color("#666d63"),0.96)
	var dark:=MeshFactory.material(Color("#454b47"),0.9)
	var pale:=MeshFactory.material(Color("#a7a69a"),0.96)
	MeshFactory.sphere(model,0.40,Vector3(0,0.67,0.12),fur,Vector3(0.75,0.78,1.85))
	MeshFactory.sphere(model,0.29,Vector3(0,0.72,-0.45),fur,Vector3(0.92,1.20,1.15))
	MeshFactory.sphere(model,0.25,Vector3(0,0.91,-0.68),dark,Vector3(1.05,1.15,1.05))
	MeshFactory.sphere(model,0.18,Vector3(0,0.80,-0.91),pale,Vector3(0.82,0.65,1.40))
	MeshFactory.sphere(model,0.075,Vector3(0,0.82,-1.13),dark)
	for side in [-1,1]:
		MeshFactory.cylinder(model,0.0,0.10,0.30,Vector3(side*0.16,1.19,-0.58),dark,Vector3(0,0,side*0.22))
		MeshFactory.sphere(model,0.047,Vector3(side*0.15,0.97,-0.85),MeshFactory.glow(Color("#c5ad70"),0.6))
		for z in [-0.32,0.49]:
			var leg:=MeshFactory.pivot(model,Vector3(side*0.22,0.58,z))
			wolf_legs.append(leg)
			MeshFactory.cylinder(leg,0.09,0.065,0.50,Vector3(0,-0.25,0),fur,Vector3(0.08,0,0))
			MeshFactory.sphere(leg,0.10,Vector3(0,-0.51,-0.04),dark,Vector3(0.75,0.55,1.4))
	for j in range(4):
		MeshFactory.sphere(model,0.13-float(j)*0.021,Vector3(0,0.69-float(j)*0.035,0.72+float(j)*0.18),dark)

func refresh_label()->void:
	var data:Dictionary=ExpeditionState.FIELD_MOBS[kind]
	label.text="%s · %d/%d HP%s"%[data.name,health,data.hp," · враждебен" if hot else ""]

func can_see(pos:Vector3)->bool:
	return get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(global_position,pos,1,[get_rid()])).is_empty()

func hit(amount:int)->bool:
	if not live:
		return false
	hot=true
	timer=12.0
	health=maxi(0,health-maxi(0,amount))
	refresh_label()
	if health>0:
		return false
	live=false
	respawn=24.0 if kind=="bandit" else 18.0
	collision_layer=0
	collision_mask=0
	velocity=Vector3.ZERO
	hide()
	return true

func animate_attack()->void:
	if attack_tween and attack_tween.is_running():
		attack_tween.kill()
	attack_tween=create_tween()
	attack_tween.tween_property(model,"rotation:x",-0.20,0.11)
	attack_tween.tween_property(model,"rotation:x",0.15,0.13)
	attack_tween.tween_property(model,"rotation:x",0.0,0.15)
	if not parts.is_empty():
		MeshFactory.joint(parts,"right_arm",-1.1)

func update_motion(delta:float,player:ExpeditionPlayer,paused:bool,night:bool=false)->bool:
	if paused:
		velocity=Vector3.ZERO
		return false
	var home_pos:=ExpeditionDungeon.cell_position(home)
	var distance:=Vector2(player.position.x-position.x,player.position.z-position.z).length()
	if not live:
		respawn=maxf(0,respawn-delta)
		if respawn==0 and Vector2(player.position.x-home_pos.x,player.position.z-home_pos.z).length()>7:
			health=int(ExpeditionState.FIELD_MOBS[kind].hp)
			position=home_pos+Vector3(0,0.75 if kind=="bandit" else 0.48,0)
			live=true
			hot=false
			hero_engaged=false
			goal=home
			collision_layer=4
			collision_mask=1|2|4
			show()
			refresh_label()
		return false
	phase+=delta
	attack_cooldown=maxf(0,attack_cooldown-delta)
	timer=maxf(0,timer-delta)
	var data:Dictionary=ExpeditionState.FIELD_MOBS[kind]
	var sees:=distance<(14.0 if night and kind!="bog" else 11.0) and can_see(player.global_position)
	var leash:=Vector2(position.x-home_pos.x,position.z-home_pos.z).length()
	if sees and (data.temper=="aggressive" or (data.temper=="territorial" and distance<5.5)) and leash<18:
		hot=true
		timer=8
	if timer<=0 or leash>20:
		hot=false
	if hot and distance<1.85 and can_see(player.global_position):
		velocity=Vector3.ZERO
		look_at(Vector3(player.position.x,position.y,player.position.z),Vector3.UP)
		if attack_cooldown==0:
			attack_cooldown=1.5
			animate_attack()
			return true
		return false
	var current:=ExpeditionDungeon.world_cell(position)
	if hot and sees:
		goal=ExpeditionDungeon.world_cell(player.position)
	elif leash>9:
		goal=home
	else:
		patrol_clock-=delta
		if patrol_clock<=0:
			patrol_clock=3.0
			var directions:=[Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]
			var candidate:Vector2i=home+directions[floori(phase/3.0)%4]
			goal=candidate if world.grid.is_in_boundsv(candidate) and not world.grid.is_point_solid(candidate) else home
	if not world.grid.is_in_boundsv(current) or not world.grid.is_in_boundsv(goal):
		return false
	var route:=world.grid.get_id_path(current,goal,true)
	var destination:=ExpeditionDungeon.cell_position(route[1] if route.size()>1 else goal)
	if hot and current==goal:
		destination=player.position
	var direction:=Vector3(destination.x-position.x,0,destination.z-position.z)
	if direction.length()>0.17:
		direction=direction.normalized()
		var speed:float=float(data.speed) if hot else 0.9
		velocity=direction*speed+Vector3(0,-0.1,0)
		look_at(position+direction,Vector3.UP)
		move_and_slide()
		for i in range(wolf_legs.size()):
			wolf_legs[i].rotation.x=sin(phase*9.0+(PI if i in [1,2] else 0))*0.42
		if not parts.is_empty():
			MeshFactory.walk_pose(parts,phase*9)
	else:
		velocity=Vector3.ZERO
	refresh_label()
	return false
