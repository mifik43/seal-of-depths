extends SceneTree
const Art=preload("res://scripts/underworld_art.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func bound(n:Node3D)->AABB:
	var out:=AABB()
	var any:=false
	for mesh in n.find_children("*","MeshInstance3D",true,false):
		var part:=mesh as MeshInstance3D
		var b:=n.global_transform.affine_inverse()*part.global_transform*part.get_aabb()
		out=out.merge(b) if any else b
		any=true
	return out
func run()->void:
	var g:=Node3D.new();root.add_child(g)
	var guard:=Art.build(g,"nether_guard")
	await process_frame
	check(guard.parts.skeleton.get_bone_count()>15,"royal guard actual weighted skeleton")
	check(g.find_children("BasaltShield","Node3D",true,false).size()==1,"guard has attached shield")
	var before_quat:Quaternion=guard.parts.skeleton.get_bone_pose_rotation(guard.parts.bones.right_arm)
	Art.pose(guard,.8,.5,true,1.0,1.3)
	check(not guard.parts.skeleton.get_bone_pose_rotation(guard.parts.bones.right_arm).is_equal_approx(before_quat),"guard attack animates weapon through wrist")
	var n:=Node3D.new();root.add_child(n)
	var titan:=Art.build(n,"magma_colossus")
	await process_frame
	var b:=bound(n)
	check(b.size.y>2.9 and b.size.x>1.8 and b.position.y>-.22,"towering coherent physical creature silhouette")
	check(titan.arms.size()==2 and titan.legs.size()==2 and titan.arms[0].fingers.size()==3,"articulated anatomy")
	var parts:=n.find_children("*","MeshInstance3D",true,false)
	var emission:=0;var normal_maps:=0
	for part:MeshInstance3D in parts:
		if part.material_override is StandardMaterial3D:
			if part.material_override.emission_enabled:emission+=1
			if part.material_override.normal_enabled:normal_maps+=1
	check(parts.size()<85 and emission>=6 and normal_maps>=5,"bounded mesh budget, actual luminous seams and PBR stone")
	var old:Vector3=titan.legs[0].upper.rotation
	Art.pose(titan,.8,1.0,true,0.0,PI/2)
	check(titan.legs[0].upper.rotation.distance_to(old)>.08,"leg motion independent of root")
	var upper_before:float=titan.arms[1].upper.rotation.x
	Art.pose(titan,.9,0,true,1.0,.1)
	check(titan.arms[1].upper.rotation.x>upper_before+.35 and titan.arms[1].fingers[0].rotation.x>.4,"slam windup and grasp motion")
	print("UNDERWORLD ART BOUNDS ",b," meshes=",parts.size()," luminous=",emission," normal maps=",normal_maps)
	g.queue_free();n.queue_free();await process_frame
	print("UNDERWORLD ART TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
