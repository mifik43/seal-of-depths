extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func run()->void:
	var game:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	var s:=ExpeditionState.new();s.new_hero("Ли","human","ranger","earth")
	for realm in ["frontier","wilds","highlands","moonwood","skyrealm"]:
		s.region=realm
		game.start(s);await physics_frame
		var world:Node3D=game.dungeon
		var gates:Array=world.find_children("EasternCloudGate*","Node3D",true,false)
		check(not gates.is_empty(),"original actual gate "+realm)
		var p:=world.get_node_or_null("EasternWindPetals")
		check(p!=null and p.mesh_node.multimesh.visible_instance_count==24,"world-space particles "+realm)
		var t:Transform3D=p.petal_transform(1)
		p.clock+=1.0;p._update_pose()
		check(t!=p.petal_transform(1),"petals drift")
		world.set_meta("graphics_tier","low");p._update_pose()
		check(p.mesh_node.multimesh.visible_instance_count==12,"low quality budget")
		world.set_meta("graphics_tier","ultra");p._update_pose()
		check(p.mesh_node.multimesh.visible_instance_count==48,"upper quality bound")
		if realm=="frontier":
			check(world.find_children("JadeTerracePagoda*","Node3D",true,false).size()==1,"town pagoda")
			check(world.find_children("JadeGardenPavilion*","Node3D",true,false).size()==1,"town pavilion")
		if realm=="skyrealm":
			check(world.find_children("JadeTerracePagoda*","Node3D",true,false).size()==4,"four actual city pagodas")
			check(world.find_children("JadeGardenPavilion*","Node3D",true,false).size()==0 or world.get_node_or_null("CloudMarket")!=null,"native service pavilions")
		if realm!="frontier":
			var gate:Node3D=gates[0]
			var from:=gate.global_transform*Vector3(0,1.0,-1.7)
			var to:=gate.global_transform*Vector3(0,1.0,1.7)
			var ray:=PhysicsRayQueryParameters3D.create(from,to,1)
			check(world.get_world_3d().direct_space_state.intersect_ray(ray).is_empty(),"gate center remains walkable "+realm)
			from=gate.global_transform*Vector3(2.42,1.1,-1.4)
			to=gate.global_transform*Vector3(2.42,1.1,1.4)
			ray=PhysicsRayQueryParameters3D.create(from,to,1)
			check(not world.get_world_3d().direct_space_state.intersect_ray(ray).is_empty(),"column actually collides "+realm)
	game.queue_free();await process_frame
	print("EASTERN WORLD TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
