extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")
func bound(n:Node3D)->AABB:
	var b:=AABB()
	var any:=false
	for mesh in n.find_children("*","MeshInstance3D",true,false):
		var part:=mesh as MeshInstance3D
		var m:=n.global_transform.affine_inverse()*part.global_transform*part.get_aabb()
		b=b.merge(m) if any else m
		any=true
	return b
func run()->void:
	var art=load("res://scripts/small_creature_art.gd")
	for kind in ["rat","mouse","hare","roach"]:
		var n:=Node3D.new();root.add_child(n)
		var rig:Dictionary=art.roach(n) if kind=="roach" else art.rodent(n,kind)
		await process_frame
		var aabb:=bound(n)
		check(aabb.size.z>aabb.size.x*1.35,kind+" elongated silhouette")
		check(aabb.position.y>-.11,kind+" ground contact")
		check(rig.legs.size()==(6 if kind=="roach" else 4),kind+" correct articulated leg count")
		check(n.find_children("*","PhysicsBody3D",true,false).is_empty(),kind+" purely decorative")
		check(n.find_children("*","MeshInstance3D",true,false).size()<48,kind+" bounded mesh budget")
		var hip:Node3D=rig.legs[0].hip
		var before:=hip.rotation
		art.pose(rig,.81,PI/2,true)
		check(hip.rotation.distance_to(before)>.1,kind+" independent joint gait")
		if kind=="roach":
			var ant:Node3D=rig.antennae[0]
			check(absf(ant.rotation.y)>.05 and rig.antennae.size()==2,"roach moving antennae")
			check(aabb.size.y<aabb.size.z*.45,"flattened insect shell")
		else:
			check(rig.ears.size()==2 and is_instance_valid(rig.head),kind+" separately posed head and ears")
			check(rig.tail_joints.size()==(0 if kind=="hare" else 6),kind+" species tail anatomy")
		n.queue_free()
		await process_frame
	print("SMALL CREATURE TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
