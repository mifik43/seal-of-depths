class_name ExpeditionPetActor
extends CharacterBody3D
## A bonded creature is a nonblocking member of the party: it uses the
## live region navigation grid, layer-1 collision, local LOS and shared
## original creature models. It grants no rewards and cannot alter the save.
const Rules=preload("res://scripts/pet_rules.gd")
var kind:String
var world:ExpeditionDungeon
var model:Node3D
var label:Label3D
var rig:Dictionary={}
var phase:=0.0
var gait:=0.0
var strength:=0.0
var action_clock:=0.0
var action_pose:=0.0
var action_tween:Tween
var clearance:=.43
var route:Array[Vector2i]=[]
var route_clock:=0.0
var last_goal:=Vector2i(-10000,-10000)
var last_from:=Vector2i(-10000,-10000)
var display_name:String
var stuck_time:=0.0

func setup(id:String,area:ExpeditionDungeon,ground_pos:Vector3)->void:
	assert(Rules.PETS.has(id))
	kind=id;world=area;display_name=Rules.PETS[id].name
	collision_layer=0
	collision_mask=1
	floor_snap_length=.55
	clearance=.47 if kind=="wisp" else .42
	var shape:=CapsuleShape3D.new();shape.radius=.28 if kind!="wisp" else .24;shape.height=clearance*2
	var collision:=CollisionShape3D.new();collision.shape=shape;add_child(collision)
	model=MeshFactory.pivot(self,Vector3.DOWN*clearance)
	if id=="wisp":
		rig=ExpeditionCreatureArt.build_wisp(model)
		model.scale=Vector3.ONE*.65
		# A softly glowing brass orbit distinguishes a bonded spirit from
		# hostile frost creatures; it uses the original project rig.
		var band:=TorusMesh.new();band.inner_radius=.51;band.outer_radius=.54;band.rings=18;band.ring_segments=6
		MeshFactory.instance(rig.body,band,MeshFactory.material(Color("#bba15b"),.4,.75),Vector3(0,-.15,0),Vector3(.18,0,.24))
	else:
		rig=ExpeditionCreatureArt.build_quadruped(model,id=="ram")
		model.scale=Vector3.ONE*(.64 if id=="wolf" else .62)
		var band:=TorusMesh.new();band.inner_radius=.177 if id=="wolf" else .215;band.outer_radius=.202 if id=="wolf" else .24;band.rings=20;band.ring_segments=8
		var bronze:=MeshFactory.material(Color("#b59a61"),.41,.7)
		var detailed:Dictionary=rig.get("detail",{})
		var neck:Node3D=ExpeditionFaunaArt.collar_anchor(detailed) if not detailed.is_empty() else rig.head
		# Collar follows the neck/head animation; no floating box badge.
		MeshFactory.instance(neck,band,bronze,Vector3(0,-.095,-.035) if not detailed.is_empty() else Vector3(0,-.045,.16),Vector3(PI/2,0,0),Vector3(1.13,1.25,1.08))
		var jewel:=MeshFactory.glow(Color("#79cbb8"),.65)
		MeshFactory.sphere(neck,.045,Vector3(0,-.29,-.035) if not detailed.is_empty() else Vector3(0,-.23,.16),jewel,Vector3(.80,1.15,.62))
	label=world.marker(model,display_name,1.56 if kind=="wisp" else 1.48)
	label.modulate=Color("#b7e7c7")
	place_near(ground_pos)

func rename_pet(value:String)->void:
	display_name=value
	if is_instance_valid(label):label.text=value

func valid_cell(c:Vector2i)->bool:
	return world.grid.is_in_boundsv(c) and not world.grid.is_point_solid(c)

func ground_point(c:Vector2i)->Vector3:
	var p:=ExpeditionDungeon.cell_position(c)
	p.y=world.ground_height(p)+clearance
	return p

func sees(point:Vector3)->bool:
	if not is_inside_tree() or not is_instance_valid(world):return false
	var start:=global_position+Vector3.UP*.15
	if start.distance_squared_to(point)<.002:return true
	var query:=PhysicsRayQueryParameters3D.create(start,point,1,[get_rid()])
	return get_world_3d().direct_space_state.intersect_ray(query).is_empty()

func nearest_walkable(point:Vector3,prefer_los:bool=false)->Vector2i:
	var cell:=ExpeditionDungeon.world_cell(point)
	if valid_cell(cell):return cell
	var best:=INF
	var found:=Vector2i(-10000,-10000)
	for offset in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN,Vector2i(-1,-1),Vector2i(1,-1),Vector2i(-1,1),Vector2i(1,1)]:
		var candidate:Vector2i=cell+offset
		if not valid_cell(candidate):continue
		var p:=ground_point(candidate)
		var distance:=p.distance_squared_to(point)
		if distance<best and (not prefer_los or sees(p)):found=candidate;best=distance
	return found

func place_near(point:Vector3)->bool:
	var cell:=nearest_walkable(point)
	if not valid_cell(cell):return false
	# Spawn at the nearest grid center, away from obstacles inside coarse
	# vegetation/architecture cells. Every later step still uses collision.
	position=ground_point(cell)
	velocity=Vector3.ZERO
	route.clear()
	last_goal=Vector2i(-10000,-10000)
	last_from=last_goal
	return true

func animate_action(action:String)->void:
	if action not in ["attack","guard","heal"]:return
	if is_instance_valid(action_tween) and action_tween.is_running():action_tween.kill()
	action_pose=0.0
	action_tween=create_tween()
	action_tween.tween_property(self,"action_pose",1.0,.13)
	action_tween.tween_property(self,"action_pose",0.0,.36)
	if action in ["guard","heal"]:
		var light:=OmniLight3D.new()
		light.light_color=Color("#b9c9f5") if action=="guard" else Color("#81e5ba")
		light.light_energy=1.5;light.omni_range=2.8
		add_child(light)
		var fade:=create_tween()
		fade.tween_property(light,"light_energy",0.0,.55);fade.tween_callback(light.queue_free)

func pose(delta:float,moving:bool)->void:
	phase+=delta
	strength=move_toward(strength,1.0 if moving else 0.0,delta*5.0)
	gait+=delta*lerpf(4,11,strength)
	if kind=="wisp":
		ExpeditionCreatureArt.other_pose(rig,phase,strength)
		model.position.y=-clearance+action_pose*.14
	else:ExpeditionCreatureArt.pose(rig,phase,strength,action_pose>.1,action_pose if kind=="wolf" else action_pose*.65,gait)

func update_motion(delta:float,player:ExpeditionPlayer,enabled:bool,paused:bool,target:Vector3=Vector3.INF)->void:
	visible=enabled
	if not enabled or not is_instance_valid(world):
		velocity=Vector3.ZERO
		return
	if paused:
		velocity=Vector3.ZERO
		pose(delta,false)
		return
	action_clock=maxf(0,action_clock-delta)
	var grounded:=world.ground_height(position)
	if position.y<grounded+.05:
		# Recover only on the current/adjacent *walkable* cell; no remote
		# wall/locked gate teleporting, including in enclosed dungeons.
		if not place_near(position):return
	var distance:=Vector2(position.x-player.position.x,position.z-player.position.z).length()
	var hunting:=target.is_finite() and kind=="wolf" and distance<8.5
	var wanted:Vector3=target if hunting else player.position+player.global_transform.basis.z*1.6
	var reach:=1.5 if hunting else 2.3
	if not hunting and distance<=reach and sees(player.position):
		velocity=Vector3.ZERO
		pose(delta,false)
		return
	if hunting and position.distance_to(wanted)<=reach and sees(wanted):
		velocity=Vector3.ZERO;pose(delta,false);return
	var actual:=ExpeditionDungeon.world_cell(position)
	var current:=nearest_walkable(position,true)
	var goal:=nearest_walkable(wanted)
	if not valid_cell(current) or not valid_cell(goal):
		velocity=Vector3.ZERO;pose(delta,false);return
	route_clock-=delta
	if route_clock<=0 or current!=last_from or goal!=last_goal:
		route=world.grid.get_id_path(current,goal,true)
		last_from=current;last_goal=goal;route_clock=.30
	if route.is_empty():
		velocity=Vector3.ZERO;pose(delta,false);return
	var dest:=ground_point(current if actual!=current else route[1] if route.size()>1 else goal)
	# If actual target lies in a physically clear reachable goal cell,
	# approach it precisely; otherwise stop at the safe center.
	if actual==current and current==goal and sees(wanted):dest=wanted
	var move:=Vector3(dest.x-position.x,0,dest.z-position.z)
	if move.length()<.22:
		velocity=Vector3.ZERO;pose(delta,false);return
	var before:=position
	var direction:=move.normalized()
	rotation.y=lerp_angle(rotation.y,atan2(-direction.x,-direction.z),minf(delta*9.5,1.0))
	velocity=direction*(4.6 if distance>7.5 else 3.2)+Vector3(0,-.1 if is_on_floor() else velocity.y-18.0*delta,0)
	move_and_slide()
	var travelled:=Vector2(position.x-before.x,position.z-before.z).length()
	var moving:=travelled>.004
	stuck_time=0.0 if moving else stuck_time+delta
	if stuck_time>1.0:route_clock=0.0;stuck_time=0.0
	pose(delta,moving)
