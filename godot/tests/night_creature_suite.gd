extends SceneTree
const Art=preload("res://scripts/night_creature_art.gd")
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
	var invalid:=Node3D.new();root.add_child(invalid)
	check(Art.build(invalid,"unknown").is_empty(),"unknown model ID safely rejected")
	invalid.queue_free()
	for id in ["moss_warden","midnight_beast"]:
		var node:=Node3D.new();root.add_child(node)
		var rig:=Art.build(node,id)
		await process_frame
		var aabb:=bound(node)
		print("MODEL ",id," bounds=",aabb)
		check(rig.kind==id and is_instance_valid(rig.body) and is_instance_valid(rig.head),id+" actual rig")
		var parts:=node.find_children("*","MeshInstance3D",true,false)
		var vertices:=0
		var pbr:=false
		for obj in parts:
			var part:=obj as MeshInstance3D
			if part.mesh is ArrayMesh:vertices+=part.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()
			if part.material_override is StandardMaterial3D and part.material_override.normal_enabled:pbr=true
		print("GEOMETRY ",id," vertices=",vertices," meshes=",parts.size())
		check(vertices>5000 and vertices<10000,id+" detailed bounded generated geometry")
		check(parts.size()<65 and pbr,id+" material and draw budget")
		check(aabb.position.y>-.18,id+" anatomical contact with floor")
		var leg:Dictionary=rig.legs[0]
		var before:Vector3=leg.upper.rotation
		Art.pose(rig,1.3,1.0,true,0.0,PI/2)
		check(leg.upper.rotation.distance_to(before)>.04,id+" jointed locomotion")
		if id=="moss_warden":
			check(aabb.size.y>2.0 and rig.legs.size()==2 and rig.arms.size()==2,"woodland biped anatomical silhouette")
			var arm:Dictionary=rig.arms[1]
			var old_angle:float=arm.upper.rotation.x
			Art.pose(rig,.6,0.0,true,1.0,.2)
			check(arm.upper.rotation.x>old_angle+.35 and arm.fingers.size()==3,"branch hands and sweeping arm attack")
		else:
			check(aabb.size.z>aabb.size.y*2.0 and rig.legs.size()==4 and rig.ears.size()==2,"long low predator anatomy")
			var old_z:float=rig.head.position.z
			var jaw_before:float=rig.jaw.rotation.x
			Art.pose(rig,.6,0.0,true,1.0,.2)
			check(rig.head.position.z<old_z-.08 and rig.jaw.rotation.x<jaw_before-.25,"predator pounce and moving jaws")
		var second:=Node3D.new();root.add_child(second)
		var count:=Art.geometry.size()
		Art.build(second,id)
		check(Art.geometry.size()==count,"shared geometry cache")
		second.queue_free();node.queue_free()
		await process_frame
	print("NIGHT CREATURE TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
