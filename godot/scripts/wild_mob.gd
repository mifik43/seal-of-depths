class_name ExpeditionWildMob
extends CharacterBody3D
var kind:String
var visual_kind:String
var night_rig:Dictionary={}
var realm_rig:Dictionary={}
var night_hidden:bool=false
var nocturnal:bool=false
var home:Vector2i
var world:ExpeditionDungeon
var health:int
var hot:bool=false
var hero_engaged:bool=false
var timer:float=0
var slow_timer:float=0.0
var attack_cooldown:float=0
var patrol_clock:float=0
var respawn:float=0
var live:bool=true
var label:Label3D
var parts:Dictionary={}
var wolf_legs:Array[Node3D]=[]
var creature_rig:Dictionary={}
var other_rig:Dictionary={}
var creature_gait:float=0.0
var creature_strength:float=0.0
var attack_pose:float=0.0
var model:Node3D
var phase:float=0
var goal:Vector2i
var attack_tween:Tween
var death_tween:Tween
var model_base_position:Vector3
var model_base_rotation:Vector3
var windup:float=-1.0
var telegraph:Node3D
var spawn_height:float=0.48

func setup(id:String,cell:Vector2i,area:ExpeditionDungeon)->void:
	kind=id
	visual_kind={"moon_wolf":"wolf","moon_bandit":"bandit","moon_wisp":"wisp"}.get(id,id)
	if not ExpeditionRaidRoutes.mob_region(id).is_empty():visual_kind="raid_boss" if ExpeditionRaidRoutes.boss(id) else "bandit"
	nocturnal=bool(ExpeditionState.FIELD_MOBS[id].get("night_only",false))
	home=cell
	goal=cell
	world=area
	health=int(ExpeditionState.FIELD_MOBS[id].hp)
	collision_layer=4
	collision_mask=1|2|4
	var collider:=CollisionShape3D.new()
	var shape:=CapsuleShape3D.new()
	shape.radius=0.68 if visual_kind=="troll" else 0.44
	shape.height=2.65 if visual_kind=="troll" else 1.5 if visual_kind in ["bandit","wisp"] else 1.2 if visual_kind=="ram" else 0.96
	if id in ["reef_guard","abyssal_leviathan","cloud_guard","storm_eagle","nether_guard","magma_colossus"]:
		shape.radius=.8 if id=="magma_colossus" else .75 if id=="abyssal_leviathan" else .62 if id=="storm_eagle" else .45
		shape.height=3.3 if id=="magma_colossus" else 2.4 if id=="abyssal_leviathan" else 1.8 if id in ["cloud_guard","nether_guard"] else 1.55
	if not ExpeditionRaidRoutes.mob_region(id).is_empty():
		shape.radius=.64 if ExpeditionRaidRoutes.boss(id) else .44
		shape.height=2.3 if ExpeditionRaidRoutes.boss(id) else 1.8
	if nocturnal:
		shape.radius=.62
		shape.height=2.65 if id=="moss_warden" else 1.55
	spawn_height=shape.height*0.5
	floor_snap_length=0.6
	collider.shape=shape
	add_child(collider)
	var home_pos:=ExpeditionDungeon.cell_position(home)
	position=home_pos+Vector3(0,world.ground_height(home_pos)+spawn_height,0)
	model=MeshFactory.pivot(self,Vector3(0,-shape.height*0.5,0))
	if id in ["reef_guard","abyssal_leviathan"]:
		realm_rig=ExpeditionUnderseaArt.build_enemy(model,id)
	elif id in ["cloud_guard","storm_eagle"]:
		realm_rig=ExpeditionSkyrealmArt.build(model,id)
	elif id in ["nether_guard","magma_colossus"]:
		realm_rig=ExpeditionUnderworldArt.build(model,id)
	elif not ExpeditionRaidRoutes.mob_region(id).is_empty():
		var boss:=ExpeditionRaidRoutes.boss(id)
		parts=MeshFactory.humanoid(model,"boss" if boss else "npc",Color("#43696a") if id in ExpeditionRaidRoutes.TEMPLE_MOBS else Color("#79493d"),world.steel_tex)
		if boss:model.scale=Vector3(1.20,1.27,1.20)
		var limb:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"right_arm")
		MeshFactory.weapon_mace(MeshFactory.pivot(limb,Vector3(0,-.46,0)),boss)
		var left_arm:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"left_arm")
		var emblem:=MeshFactory.material(Color("#a68d58"),.45,.65)
		MeshFactory.cylinder(left_arm,.25,.25,.048,Vector3(0,-.38,-.16),emblem,Vector3(PI/2,0,0))
		if boss:
			var torso:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"torso")
			var crest:=MeshFactory.glow(Color("#72cfbc") if id=="seal_keeper" else Color("#ed9c61"),.7)
			MeshFactory.sphere(torso,.065,Vector3(0,.29,-.175),crest,Vector3(1,1,.4))
	elif nocturnal:
		night_rig=ExpeditionNightCreatureArt.build(model,id)
	elif visual_kind=="wolf":
		build_wolf()
	elif visual_kind=="ram":
		build_ram()
	elif visual_kind=="wisp":
		other_rig=ExpeditionCreatureArt.build_wisp(model)
	elif visual_kind=="troll":
		parts=MeshFactory.humanoid(model,"boss",Color("#7b8584"),world.steel_tex)
		model.scale=Vector3(1.25,1.30,1.25)
		var limb:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"right_arm")
		MeshFactory.cylinder(limb,0.09,0.12,1.05,Vector3(0,-0.64,0),MeshFactory.material(Color("#675d4a")))
		MeshFactory.sphere(limb,0.34,Vector3(0,-1.16,0),MeshFactory.material(Color("#68727c"),0.75),Vector3(1.0,0.85,1.2))
	elif visual_kind=="bandit":
		parts=MeshFactory.humanoid(model,"npc",Color("#72604d"),world.steel_tex)
		var limb:BoneAttachment3D=MeshFactory.attachment(parts.skeleton,"right_arm")
		MeshFactory.sword(limb,Vector3(0,-0.45,0))
	else:
		other_rig=ExpeditionCreatureArt.build_bog(model)
	if kind.begins_with("moon_"):
		model.scale*=Vector3(1.09,1.08,1.09)
	model_base_position=model.position
	model_base_rotation=model.rotation
	label=world.marker(model,"",2.65 if ExpeditionRaidRoutes.boss(id) else 2.0 if not ExpeditionRaidRoutes.mob_region(id).is_empty() else 3.7 if id=="magma_colossus" else 2.2 if id=="nether_guard" else 2.8 if id=="abyssal_leviathan" else 2.2 if id in ["cloud_guard","storm_eagle"] else 1.7 if id=="reef_guard" else 2.3 if visual_kind=="troll" else 1.77 if visual_kind in ["bandit","wisp"] else 1.38 if visual_kind=="ram" else 1.22)
	telegraph=MeshFactory.pivot(model,Vector3(0,0.06,0))
	var ring:=MeshFactory.glow(Color("#f09a61"),0.6)
	for i in range(18):
		var a:=TAU*float(i)/18.0
		var r:float=float(ExpeditionState.FIELD_MOBS[kind].get("reach",1.85)) if visual_kind!="wisp" else 0.9
		MeshFactory.box(telegraph,Vector3(0.30,0.03,0.10),Vector3(cos(a)*r,0,sin(a)*r),ring,Vector3(0,-a-PI/2,0))
	telegraph.hide()
	refresh_label()

func build_wolf()->void:
	creature_rig=ExpeditionCreatureArt.build_quadruped(model)
	for leg_data in creature_rig.legs:wolf_legs.append(leg_data.upper)

func build_ram()->void:
	creature_rig=ExpeditionCreatureArt.build_quadruped(model,true)
	for leg_data in creature_rig.legs:wolf_legs.append(leg_data.upper)

func animate_creature(delta:float,motion:float,bite:float=0.0)->void:
	if not realm_rig.is_empty():
		creature_strength=move_toward(creature_strength,motion,delta*4.8)
		creature_gait+=delta*lerpf(4.,11.,creature_strength)
		if kind in ["reef_guard","abyssal_leviathan"]:ExpeditionUnderseaArt.pose_enemy(realm_rig,phase,creature_strength,maxf(attack_pose,bite))
		elif kind in ["nether_guard","magma_colossus"]:ExpeditionUnderworldArt.pose(realm_rig,phase,creature_strength,hot,maxf(attack_pose,bite),creature_gait)
		else:ExpeditionSkyrealmArt.pose(realm_rig,phase,creature_strength,hot,maxf(attack_pose,bite),creature_gait)
		return
	if not night_rig.is_empty():
		creature_strength=move_toward(creature_strength,motion,delta*4.8)
		creature_gait+=delta*lerpf(4.0,11.0,creature_strength)
		ExpeditionNightCreatureArt.pose(night_rig,phase,creature_strength,hot,maxf(attack_pose,bite),creature_gait)
		return
	if creature_rig.is_empty():
		if not other_rig.is_empty():ExpeditionCreatureArt.other_pose(other_rig,phase,motion)
		return
	creature_strength=move_toward(creature_strength,motion,delta*4.8)
	creature_gait+=delta*lerpf(4.0,11.0,creature_strength)
	ExpeditionCreatureArt.pose(creature_rig,phase,creature_strength,hot,maxf(attack_pose,bite),creature_gait)

func refresh_label()->void:
	var data:Dictionary=ExpeditionState.FIELD_MOBS[kind]
	label.text="%s · %d/%d HP%s"%[data.name,health,data.hp," · ЗАМАХ!" if windup>=0 else " · враждебен" if hot else ""]
	label.modulate=Color("#ff936a") if windup>=0 else Color("#f3d9a6")
	label.visible=world.show_markers and live and not night_hidden

func can_see(pos:Vector3)->bool:
	var cell:=ExpeditionDungeon.world_cell(pos)
	if kind=="legion_commander" and not ExpeditionLegionEncounter.COMMAND.has_point(cell):return false
	if kind=="seal_keeper" and cell.y<=ExpeditionSealTemple.TEMPLE_GATE.y:return false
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
	respawn=-1.0 if visual_kind=="troll" or ExpeditionRealms.is_boss(kind) or not ExpeditionRaidRoutes.mob_region(kind).is_empty() else 45.0 if nocturnal else 24.0 if visual_kind=="bandit" else 18.0
	windup=-1
	telegraph.hide()
	collision_layer=0
	collision_mask=0
	velocity=Vector3.ZERO
	label.hide()
	if is_instance_valid(attack_tween) and attack_tween.is_running():attack_tween.kill()
	if is_instance_valid(death_tween) and death_tween.is_running():death_tween.kill()
	death_tween=create_tween()
	death_tween.tween_property(model,"rotation:z",model_base_rotation.z+1.35,.35).set_trans(Tween.TRANS_CUBIC)
	death_tween.parallel().tween_property(model,"position:y",model_base_position.y-.13,.35)
	death_tween.tween_callback(func():if not live:hide())
	return true

func animate_attack()->void:
	if attack_tween and attack_tween.is_running():
		attack_tween.kill()
	attack_tween=create_tween()
	if not creature_rig.is_empty() or not night_rig.is_empty() or not realm_rig.is_empty():
		# Anticipation and snap are in the articulated rig; the collision
		# body and damage timing stay exactly as before.
		attack_tween.tween_property(self,"attack_pose",1.0,.09)
		attack_tween.tween_property(self,"attack_pose",0.0,.29)
		return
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
	home_pos.y=world.ground_height(home_pos)
	var distance:=Vector2(player.position.x-position.x,player.position.z-position.z).length()
	if nocturnal and not night:
		night_hidden=true
		live=false
		velocity=Vector3.ZERO
		collision_layer=0;collision_mask=0
		windup=-1;telegraph.hide();hide()
		return false
	if nocturnal and night_hidden:
		if Vector2(player.position.x-home_pos.x,player.position.z-home_pos.z).length()<=7:return false
		night_hidden=false
		respawn=0
	if not live:
		if respawn<0:
			return false
		respawn=maxf(0,respawn-delta)
		if respawn==0 and Vector2(player.position.x-home_pos.x,player.position.z-home_pos.z).length()>7:
			health=int(ExpeditionState.FIELD_MOBS[kind].hp)
			position=home_pos+Vector3(0,spawn_height,0)
			live=true
			if is_instance_valid(death_tween) and death_tween.is_running():death_tween.kill()
			model.position=model_base_position
			model.rotation=model_base_rotation
			label.show()
			hot=false
			slow_timer=0
			hero_engaged=false
			goal=home
			attack_pose=0.0
			creature_strength=0.0
			collision_layer=4
			collision_mask=1|2|4
			show()
			refresh_label()
		return false
	phase+=delta
	attack_cooldown=maxf(0,attack_cooldown-delta)
	timer=maxf(0,timer-delta)
	slow_timer=maxf(0,slow_timer-delta)
	var data:Dictionary=ExpeditionState.FIELD_MOBS[kind]
	var realm:=ExpeditionRealms.record_for_mob(kind)
	var in_safe:=not realm.is_empty() and ExpeditionRealms.safe_cell(realm,ExpeditionDungeon.world_cell(player.position))
	if in_safe:
		hot=false;hero_engaged=false;timer=0;windup=-1;telegraph.hide()
	var sees:=not in_safe and distance<(14.0 if night and visual_kind!="bog" else 11.0) and can_see(player.global_position)
	var leash:=Vector2(position.x-home_pos.x,position.z-home_pos.z).length()
	if sees and (data.temper=="aggressive" or (data.temper=="territorial" and distance<(8.5 if night else 5.5))) and leash<(22 if night else 18):
		hot=true
		timer=8
	if timer<=0 or leash>(26 if night else 20):
		hot=false
	var reach:float=float(data.get("reach",1.85))
	if windup>=0:
		velocity=Vector3.ZERO
		windup=maxf(0,windup-delta)
		animate_creature(delta,0.0,.62*(1.0-clampf(windup/float(data.get("windup",0.48)),0.0,1.0)))
		if windup==0:
			windup=-1.0
			telegraph.hide()
			attack_cooldown=(1.75 if visual_kind=="troll" else 1.45)*(.78 if night else 1.0)
			animate_attack()
			refresh_label()
			# Damage lands only after wind-up, within reach and line of sight.
			return hot and distance<=reach and can_see(player.global_position)
		refresh_label()
		return false
	if hot and distance<reach and can_see(player.global_position):
		velocity=Vector3.ZERO
		animate_creature(delta,0.0)
		look_at(Vector3(player.position.x,position.y,player.position.z),Vector3.UP)
		if attack_cooldown==0:
			windup=float(data.get("windup",0.48))*(.84 if night else 1.0)
			telegraph.show()
			if not parts.is_empty():
				MeshFactory.joint(parts,"right_arm",-0.8)
			refresh_label()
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
		var speed:float=(float(data.speed) if hot else 0.9)*(1.18 if night and hot else 1.0)*(0.55 if slow_timer>0 else 1.0)
		velocity=direction*speed+Vector3(0,-0.1 if is_on_floor() else velocity.y-18.0*delta,0)
		look_at(position+direction,Vector3.UP)
		move_and_slide()
		animate_creature(delta,.85 if hot else .45)
		if not parts.is_empty():
			MeshFactory.walk_pose(parts,phase*9)
	else:
		velocity=Vector3.ZERO
		animate_creature(delta,0.0)
	refresh_label()
	return false
