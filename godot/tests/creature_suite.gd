extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")

func mesh_count(root_node:Node)->int:
	var count:int=1 if root_node is MeshInstance3D else 0
	for n in root_node.get_children():count+=mesh_count(n)
	return count

func local_bounds(node:Node3D,root_node:Node3D)->AABB:
	var out:=AABB()
	var found:=false
	for mesh in node.find_children("*","MeshInstance3D",true,false):
		var part:=mesh as MeshInstance3D
		var b:=part.get_aabb()
		var tx:Transform3D=root_node.global_transform.affine_inverse()*part.global_transform
		var box:=tx*b
		out=out.merge(box) if found else box
		found=true
	return out

func run()->void:
	var wolf:=Node3D.new();root.add_child(wolf)
	var rig:=ExpeditionCreatureArt.build_quadruped(wolf)
	await process_frame
	var body_mesh:MeshInstance3D=rig.body.get_node("wolf_body")
	check(body_mesh.mesh is ArrayMesh,"wolf uses anatomical custom array mesh")
	check(body_mesh.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()>750,"smooth interpolated connected torso")
	var bound:=local_bounds(wolf,wolf)
	check(bound.size.z>2.2 and bound.size.z>bound.size.y*1.65,"elongated wolf silhouette rather than sphere")
	check(bound.size.x<bound.size.z*.40 and bound.size.y<1.6,"realistic narrow quadruped shape")
	check(rig.legs.size()==4 and rig.ears.size()==2,"four articulated legs and two ears")
	var old_head:Vector3=rig.head.rotation
	var old_tail:Vector3=rig.tail.rotation
	ExpeditionCreatureArt.pose(rig,1.3,0,false,0)
	check(rig.head.rotation.distance_to(old_head)>.001 and rig.tail.rotation.distance_to(old_tail)>.001,"independent idle breathing and sway")
	ExpeditionCreatureArt.pose(rig,.6,1,true,0,PI/2)
	var leg1:Dictionary=rig.legs[0]
	var leg2:Dictionary=rig.legs[1]
	var leg3:Dictionary=rig.legs[2]
	var leg4:Dictionary=rig.legs[3]
	check(leg1.paw.global_position.y>leg2.paw.global_position.y+.04 and leg4.paw.global_position.y>leg3.paw.global_position.y+.04,"diagonal gait lifts swing paws while opposite pair plants")
	var old_jaw:float=rig.jaw.rotation.x
	var z:float=rig.head.position.z
	ExpeditionCreatureArt.pose(rig,.6,0,true,.95,.4)
	check(rig.jaw.rotation.x<old_jaw-.20 and rig.head.position.z<z-.06,"bite opens articulated jaw and lunges skull")
	check(mesh_count(wolf)<55,"bounded draw mesh count for mobile")
	var wolf2:=Node3D.new();root.add_child(wolf2)
	var second:=ExpeditionCreatureArt.build_quadruped(wolf2)
	check(second.body.get_node("wolf_body").mesh==body_mesh.mesh,"geometry shared among animals")
	var ram:=Node3D.new();root.add_child(ram)
	var ram_rig:=ExpeditionCreatureArt.build_quadruped(ram,true)
	await process_frame
	check(ram_rig.legs.size()==4 and ram_rig.head.find_children("CoiledHorn*","Node3D",true,false).size()==2,"ram uses jointed legs and coiled horn geometry")
	check(local_bounds(ram,ram).size.z>1.75,"ram has long shaped body")
	var spirit:=Node3D.new();root.add_child(spirit)
	var frost:=ExpeditionCreatureArt.build_wisp(spirit)
	var slime:=Node3D.new();root.add_child(slime)
	var bog:=ExpeditionCreatureArt.build_bog(slime)
	check(frost.shards.get_child_count()==7 and frost.halo.get_child_count()==9,"wisp has faceted orbit and crystalline corona")
	var old_spin:float=frost.shards.rotation.y
	ExpeditionCreatureArt.other_pose(frost,1.4,1.0)
	check(absf(frost.shards.rotation.y-old_spin)>.5 and is_instance_valid(frost.body),"crystal spirit visibly animates")
	check(bog.pseudopods.size()==6 and bog.body.get_node("bog_membrane_shape").mesh is ArrayMesh,"slime has custom membrane and six pseudopods")
	var old_shape:Vector3=bog.body.scale
	ExpeditionCreatureArt.other_pose(bog,1.4,1.0)
	check(bog.body.scale.distance_to(old_shape)>.005,"slime pulse and movement")
	spirit.queue_free();slime.queue_free()
	wolf.queue_free();wolf2.queue_free();ram.queue_free()
	await process_frame
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate();root.add_child(game)
	await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Тест зверей","human","warrior")
	var fresh:ExpeditionState=game.state
	fresh.travel("wilds")
	game.start(fresh)
	await physics_frame
	var actual:ExpeditionWildMob=game.dungeon.field_mobs[0]
	check(actual.kind=="wolf" and actual.creature_rig.legs.size()==4 and actual.wolf_legs.size()==4,"wild world spawns new wolf rig")
	check(actual.collision_layer==4 and actual.collision_mask==7 and is_equal_approx(actual.spawn_height,.48),"original collision shape and layers preserved")
	actual.animate_attack()
	check(actual.attack_tween!=null,"real combat uses animated attack pose")
	for i in range(8):await process_frame
	actual.animate_creature(.1,0)
	check(actual.attack_pose>0.0 and actual.creature_rig.jaw.rotation.x<-.02,"game attack drives jaw")
	actual.health=1
	check(actual.hit(1) and not actual.live and actual.collision_layer==0,"combat death behavior unchanged")
	game.queue_free()
	await process_frame
	print("CREATURE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
