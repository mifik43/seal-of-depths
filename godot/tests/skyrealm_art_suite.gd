extends SceneTree
const Art=preload("res://scripts/skyrealm_art.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func local_bounds(n:Node3D)->AABB:
	var b:=AABB()
	var any:=false
	for mesh in n.find_children("*","MeshInstance3D",true,false):
		var part:=mesh as MeshInstance3D
		var m:=n.global_transform.affine_inverse()*part.global_transform*part.get_aabb()
		b=b.merge(m) if any else m
		any=true
	return b
func run()->void:
	var eagle:=Node3D.new();root.add_child(eagle)
	var r:=Art.build(eagle,"storm_eagle")
	await process_frame
	var b:=local_bounds(eagle)
	check(r.wings.size()==2 and r.feet.size()==2 and not r.jaw==null,"raptor wing joints, grasping talons and bill")
	check(b.size.y>1.0 and b.size.z>1.0 and b.size.x>1.5,"actual volumetric silhouette")
	var mesh_count:=eagle.find_children("*","MeshInstance3D",true,false).size()
	check(mesh_count<50,"bounded mesh count for browser")
	var wing:Node3D=r.wings[0].shoulder
	var old:=wing.rotation
	var old_jaw:float=r.jaw.rotation.x
	Art.pose(r,.70,1.0,true,.8,PI/2)
	check(wing.rotation.distance_to(old)>.20 and r.jaw.rotation.x<old_jaw-.2,"flapping pounce and articulated beak")
	check(r.body.position.y>.1,"animated short leap")
	var guard:=Node3D.new();root.add_child(guard)
	var g:=Art.build(guard,"cloud_guard")
	await process_frame
	check(g.parts.skeleton.get_bone_count()>15,"cloud guard weighted skeletal rig")
	var before:Quaternion=g.parts.skeleton.get_bone_pose_rotation(g.parts.bones.right_arm)
	Art.pose(g,.7,.5,true,1.0,.6)
	check(not g.parts.skeleton.get_bone_pose_rotation(g.parts.bones.right_arm).is_equal_approx(before),"actual sentinel sword swing")
	check(guard.find_children("StarShield","Node3D",true,false).size()==1,"shield attached to articulated forearm")
	print("SKY ART BOUNDS ",b," meshes=",mesh_count)
	eagle.queue_free();guard.queue_free();await process_frame
	print("SKY ART TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
