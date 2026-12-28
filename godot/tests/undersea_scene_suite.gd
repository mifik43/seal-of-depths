extends SceneTree
var count:=0
var failures:=0
func check(ok:bool,what:String)->void:
	count+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func route(w:ExpeditionUndersea,a:Vector2i,b:Vector2i)->bool:
	return w.grid.get_id_path(a,b).size()>0
func has_marker(w:ExpeditionUndersea,id:String)->bool:
	for x in w.interactables:
		if x.id==id:return true
	return false
func run()->void:
	var sea:=ExpeditionUndersea.new();root.add_child(sea);sea.build()
	await physics_frame
	check(sea.grid.region.size==ExpeditionUndersea.SEA_SIZE,"undersea province physical cell extent")
	check(ExpeditionUndersea.SAFE_RECT.has_point(ExpeditionUndersea.ARRIVAL_SEA),"start in the safe square")
	check(sea.npcs.has("realm_guide") and sea.npcs.has("merchant"),"real palace NPCs")
	check(has_marker(sea,"exit_undersea") and has_marker(sea,"altar") and has_marker(sea,"camp"),"exit rest and craft markers")
	for id in ExpeditionUndersea.SEA_SITES:
		check(has_marker(sea,"visit_undersea:"+id),"special landmark "+id)
		check(route(sea,ExpeditionUndersea.ARRIVAL_SEA,ExpeditionUndersea.SEA_SITES[id]),"landmark reachable "+id)
	for kind in ExpeditionUndersea.SEA_SPAWNS:
		for c in ExpeditionUndersea.SEA_SPAWNS[kind]:
			check(not ExpeditionUndersea.SAFE_RECT.has_point(c) and route(sea,ExpeditionUndersea.ARRIVAL_SEA,c),"enemy is beyond safe square and physically reachable")
		if ExpeditionState.FIELD_MOBS.has(kind):
			var found:=0
			for mob in sea.field_mobs:
				if mob.kind==kind:
					found+=1;check(absf(mob.position.y-sea.ground_height(mob.position)-mob.spawn_height)<.03,"enemy grounded "+kind)
					check(not mob.realm_rig.is_empty() and bool(mob.realm_rig.boss)==(kind=="abyssal_leviathan"),"actual mob controller uses dedicated anatomy "+kind)
					var old_y:float=mob.realm_rig.tail.rotation.y
					mob.phase+=.7;mob.animate_creature(.16,.8,.65)
					check(absf(mob.realm_rig.tail.rotation.y-old_y)>.01 and absf(mob.realm_rig.jaw.rotation.x)>.1,"actual mob controller animates anatomy "+kind)
			check(found==ExpeditionUndersea.SEA_SPAWNS[kind].size(),"enemy population "+kind)
	check(sea.find_children("DrownedPalace*","Node3D",true,false).size()==6,"six actual rounded palace structures")
	check(sea.get_node_or_null("GrandPearlPalace")!=null and sea.grid.is_point_solid(Vector2i(7,8)),"unique grand palace with actual solid footprint")
	check(sea.find_children("CoralArch*","Node3D",true,false).size()==4,"four supported archways")
	check(sea.find_children("ReefCoral*","Node3D",true,false).size()>=18,"branch coral reefs")
	check(sea.find_children("RibbonKelp*","Node3D",true,false).size()>=15,"deformed volumetric kelp")
	check(sea.find_children("SeaLightShaft*","Node3D",true,false).size()==9,"visible geometric light shafts")
	check(sea.field_env.fog_enabled and sea.field_env.fog_density>.015,"credible underwater haze")
	check(is_instance_valid(sea.sea_surface) and sea.sea_surface.position.y>10 and sea.sea_surface.mesh is PlaneMesh,"moving water ceiling above swimmer")
	check(sea.landscape_body.get_node_or_null("AnimatedCausticSeabed")!=null,"real UV seafloor uses animated caustic shader")
	var p:=Vector3(76,0,29)
	var ray:=PhysicsRayQueryParameters3D.create(p+Vector3(0,12,0),p+Vector3(0,-8,0),1)
	var hit:=sea.get_world_3d().direct_space_state.intersect_ray(ray)
	check(not hit.is_empty() and absf(hit.position.y-sea.ground_height(p))<.2,"seafloor analytical height matches rigid collision")
	# The whole central route is physically unobstructed by arches.
	var road:=PhysicsRayQueryParameters3D.create(Vector3(8,1.05,48),Vector3(110,1.05,48),1)
	check(sea.get_world_3d().direct_space_state.intersect_ray(road).is_empty(),"central processional road actually clear")
	check(sea.grid.is_point_solid(Vector2i(0,12)) and not route(sea,ExpeditionUndersea.ARRIVAL_SEA,Vector2i(0,12)),"outer boundaries closed")
	check(sea.sea_fish.size()==12 and sea.bubble_mesh.multimesh.instance_count==48,"independent fish and instanced bubbles")
	var old:Vector3=sea.sea_fish[0].node.position
	var bubble:Vector3=sea.bubble_positions[0]
	for i in range(40):await process_frame
	check(sea.sea_fish[0].node.position.distance_to(old)>.08,"fish swim along actual 3D route")
	check(sea.bubble_positions[0].distance_to(bubble)>.02,"air bubbles rise")
	for id in ["reef_guard","abyssal_leviathan"]:
		var n:=Node3D.new();sea.add_child(n)
		var rig:=ExpeditionUnderseaArt.build_enemy(n,id)
		check(rig.fins.size()==2 and n.find_children("*","MeshInstance3D",true,false).size()>6,"anatomical enemy "+id)
		var old_tail:float=rig.tail.rotation.y
		ExpeditionUnderseaArt.pose_enemy(rig,1.2,.7,.8)
		check(absf(rig.tail.rotation.y-old_tail)>.02 and absf(rig.jaw.rotation.x)>.20,"enemy fins tail and jaw articulate "+id)
		n.queue_free()
	var prev_count:=sea.find_children("*","PhysicsBody3D",true,false).size()
	for tier in ["low","balanced","high","ultra"]:
		ExpeditionGraphicsProfile.apply_world(sea,tier)
		sea.apply_sea_detail()
		var visible:=0
		for f in sea.sea_fish:visible+=int(f.node.visible)
		check(visible==(6 if tier=="low" else 9 if tier=="balanced" else 12),"marine decoration budget follows device "+tier)
		check(sea.find_children("*","PhysicsBody3D",true,false).size()==prev_count and route(sea,ExpeditionUndersea.ARRIVAL_SEA,Vector2i(27,12)),"graphics setting preserves undersea physics "+tier)
	sea.queue_free();await process_frame
	print("UNDERSEA SCENE TESTS: %d/%d passed"%[count-failures,count])
	quit(0 if failures==0 else 1)
