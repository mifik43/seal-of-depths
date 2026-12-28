extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func marker_for(area:ExpeditionInterior,id:String)->Dictionary:
	for entry in area.interactables:
		if entry.id==id:return entry
	return {}
func walk_player(player:ExpeditionPlayer,area:ExpeditionInterior,target:Vector2i)->bool:
	var route:=area.grid.get_id_path(ExpeditionDungeon.world_cell(player.position),target)
	if route.is_empty():return false
	Input.action_press("move_forward")
	for i in range(1,route.size()):
		var end:=ExpeditionDungeon.cell_position(route[i])
		var reached:=false
		for f in range(145):
			var d:=Vector2(end.x-player.position.x,end.z-player.position.z)
			if d.length()<.40:
				reached=true;break
			player.rotation.y=atan2(-d.x,-d.y)
			await physics_frame
		if not reached:
			printerr("Blocked at ",route[i], " pos=",player.position)
			Input.action_release("move_forward");return false
	Input.action_release("move_forward");await physics_frame
	return true

func run()->void:
	for act in ["move_forward","move_back","move_left","move_right","sprint","look_left","look_right"]:
		if not InputMap.has_action(act):InputMap.add_action(act)
	var invalid:=ExpeditionInterior.new();check(not invalid.configure("bad") and invalid.kind=="tavern","unknown interior rejected");invalid.free()
	for kind in ExpeditionInterior.KINDS:
		var area:=ExpeditionInterior.new();check(area.configure(kind),"factory configures "+kind)
		root.add_child(area);area.build();await physics_frame
		check(area.grid.region.size==ExpeditionInterior.INTERIOR_SIZE and area.kind==kind,"physical room size "+kind)
		check(not area.configure("shop"),"configuration immutable after build")
		check(area.grid.is_in_boundsv(ExpeditionInterior.ARRIVAL_INTERIOR) and not area.grid.is_point_solid(ExpeditionInterior.ARRIVAL_INTERIOR),"spawn free "+kind)
		check(area.grid.is_point_solid(Vector2i(4,6)),"real wall behind exit "+kind)
		var exit_e:=marker_for(area,"exit_interior")
		check(not exit_e.is_empty() and exit_e.pos.distance_to(ExpeditionDungeon.cell_position(ExpeditionInterior.ARRIVAL_INTERIOR))<2.1,"exit within reach at safe arrival")
		var envs:=area.find_children("*","WorldEnvironment",true,false)
		check(envs.size()==1 and envs[0].environment.ambient_light_energy>.4 and not envs[0].environment.fog_enabled,"readable warm practical environment")
		check(area.find_children("WovenWallHanging*","Node3D",true,false).size()>=1,"original wall textiles present")
		check(area.room_lights.size()>=4 and area.find_children("SuspendedLantern*","Node3D",true,false).size()==4,"actual supported practical lanterns")
		var npc_id: String={"tavern":"tavern_keeper","inn":"innkeeper","shop":"merchant"}[kind]
		var service_id: String={"tavern":"tavern_food","inn":"inn_rest","shop":"shop_counter"}[kind]
		var npc:=marker_for(area,npc_id);var service:=marker_for(area,service_id)
		check(area.npcs.has(npc_id) and not npc.is_empty() and not service.is_empty(),"real staff and service "+kind)
		var player:=ExpeditionPlayer.new();root.add_child(player);player.build()
		player.position=ExpeditionDungeon.cell_position(ExpeditionInterior.ARRIVAL_INTERIOR)+Vector3(0,.9,0)
		player.lock_controls(false);await physics_frame
		check(await walk_player(player,area,ExpeditionDungeon.world_cell(npc.pos)),"actual WASD route to staff "+kind)
		check(Vector2(player.position.x-npc.pos.x,player.position.z-npc.pos.z).length()<2.1,"staff is in interaction reach")
		check(await walk_player(player,area,ExpeditionDungeon.world_cell(service.pos)),"actual WASD route to service "+kind)
		check(Vector2(player.position.x-service.pos.x,player.position.z-service.pos.z).length()<2.1,"service is in interaction reach")
		if kind=="tavern":
			check(area.find_children("DiningTable*","Node3D",true,false).size()==4,"four furnished tables with seats")
			check(area.hearth_lights.size()==2 and area.find_children("AnimatedFlame*","MeshInstance3D",true,false).size()>=4,"real warm fireplaces")
			check(area.grid.is_point_solid(Vector2i(3,3)),"table footprint grid blocked")
			var ray:=PhysicsRayQueryParameters3D.create(Vector3(10,0.65,12),Vector3(14,0.65,12),1)
			check(not area.get_world_3d().direct_space_state.intersect_ray(ray).is_empty(),"table solid body matches visual")
		elif kind=="inn":
			check(area.find_children("GuestBed*","Node3D",true,false).size()==3,"three physical guest beds")
			check(area.find_children("GuestRoomThreshold*","Node3D",true,false).size()==3,"three actual room archways")
			check(area.grid.is_point_solid(Vector2i(3,2)) and not area.grid.is_point_solid(Vector2i(4,3)),"guest chamber partition and entrance")
			check(await walk_player(player,area,Vector2i(2,2)) and await walk_player(player,area,Vector2i(6,2)),"actual walk through other guest rooms")
			var ray:=PhysicsRayQueryParameters3D.create(Vector3(16,.40,7),Vector3(16,.40,4),1)
			check(not area.get_world_3d().direct_space_state.intersect_ray(ray).is_empty(),"bed real collision")
		else:
			check(area.find_children("StockShelf*","Node3D",true,false).size()==10,"ten stocked shelf displays")
			check(area.find_children("MerchandiseDisplay*","Node3D",true,false).size()==2,"central side merch displays")
			check(area.grid.is_point_solid(Vector2i(3,3)) and not area.grid.is_point_solid(Vector2i(4,3)),"shop display collision excludes central aisle")
			var ray:=PhysicsRayQueryParameters3D.create(Vector3(10,.62,12),Vector3(14,.62,12),1)
			check(not area.get_world_3d().direct_space_state.intersect_ray(ray).is_empty(),"display real collision")
		check(await walk_player(player,area,ExpeditionInterior.ARRIVAL_INTERIOR),"actual return route to exit "+kind)
		check(Vector2(player.position.x-exit_e.pos.x,player.position.z-exit_e.pos.z).length()<2.35,"exit reachable after full visit")
		# Graphics settings do not mutate rooms or colliders.
		var count:=area.find_children("*","PhysicsBody3D",true,false).size()
		for tier in ["low","balanced","high","ultra"]:
			ExpeditionGraphicsProfile.apply_world(area,tier)
			check(area.find_children("*","PhysicsBody3D",true,false).size()==count,"graphics tier preserves interior physical world "+tier)
		player.queue_free();area.queue_free();await process_frame
	print("INTERIOR TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
