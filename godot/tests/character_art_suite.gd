extends SceneTree
# Original cinematic models are tested as actual Skeleton3D/ArrayMesh nodes
# instead of screenshots or a separate model renderer.
var checks:int=0
var failures:int=0

func _initialize()->void:
	call_deferred("run")

func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)

func run()->void:
	var group:=Node3D.new()
	root.add_child(group)
	var variants:Array[Dictionary]=[]
	var style_list:=["npc:smith","npc:herbalist","npc:resident2","npc:ironwatch","skeleton","lich","reaver","boss"]
	for i in range(style_list.size()):
		var spot:=Node3D.new()
		group.add_child(spot)
		spot.position=Vector3(float(i)*1.1,0,0)
		var tint:=Color("#926caa") if i==1 else Color("#557e65") if i==2 else Color("#916a47")
		var parts:=MeshFactory.humanoid(spot,style_list[i],tint,preload("res://assets/material-steel-v1.webp"))
		variants.append(parts)
		var sk:Skeleton3D=parts.skeleton
		check(sk.get_bone_count()==17,"complete articulated rig "+style_list[i])
		check(sk.get_bone_parent(parts.bones.right_forearm)==parts.bones.right_arm,"elbow parent "+style_list[i])
		check(sk.get_bone_parent(parts.bones.left_shin)==parts.bones.left_leg,"knee parent "+style_list[i])
		var skin_count:int=0
		var mixed_count:int=0
		for child in parts.rig.get_children():
			if child is MeshInstance3D and child.skin!=null:
				skin_count+=1
				var arrays:Array=child.mesh.surface_get_arrays(0)
				var vertices:PackedVector3Array=arrays[Mesh.ARRAY_VERTEX]
				var weights:PackedFloat32Array=arrays[Mesh.ARRAY_WEIGHTS]
				var bones:PackedInt32Array=arrays[Mesh.ARRAY_BONES]
				check(weights.size()==vertices.size()*4 and bones.size()==weights.size(),"mesh has four-wide influences "+style_list[i])
				var valid:=true
				for v in range(vertices.size()):
					var off:=v*4
					if absf(weights[off]+weights[off+1]+weights[off+2]+weights[off+3]-1.0)>.0001:
						valid=false
					if weights[off]>.01 and weights[off+1]>.01:mixed_count+=1
				check(valid,"skin sums to one "+style_list[i])
		check(skin_count>=5 and mixed_count>100,"continuous blended torso, arms, legs "+style_list[i])
		MeshFactory.walk_pose(parts,1.3,.46)
		check(sk.get_bone_pose_rotation(parts.bones.left_shin).get_angle()>.1,"knee articulation "+style_list[i])
		MeshFactory.joint(parts,"right_arm",-1.1)
		check(sk.get_bone_pose_rotation(parts.bones.right_forearm).get_angle()>.30,"forearm follows raised shoulder "+style_list[i])
		MeshFactory.walk_pose(parts,0,0)
	check(variants[0].rig.scale.x>variants[1].rig.scale.x,"distinct blacksmith silhouette")
	var anatomy:=MeshFactory.human_face_mesh(false,false)
	var aged:=MeshFactory.human_face_mesh(false,true)
	var feminine:=MeshFactory.human_face_mesh(true,false)
	var face_data:=anatomy.surface_get_arrays(0)
	check(face_data[Mesh.ARRAY_VERTEX].size()>4000 and face_data[Mesh.ARRAY_INDEX].size()>20000,"human anatomy has full facial topology")
	check(face_data[Mesh.ARRAY_COLOR].size()==face_data[Mesh.ARRAY_VERTEX].size(),"anatomy has facial shade variations")
	check(anatomy==MeshFactory.human_face_mesh(false,false),"head mesh is cached for NPC instances")
	check(aged!=anatomy and feminine!=anatomy,"role-driven head variants")
	var still:Dictionary=variants[0]
	MeshFactory.walk_pose(still,0.0,0.0)
	var idle_start:Vector3=still.skeleton.get_bone_pose_position(still.bones.pelvis)
	MeshFactory.walk_pose(still,PI/2,0.0)
	check(still.skeleton.get_bone_pose_position(still.bones.pelvis).distance_to(idle_start)>.001,"gentle idle breathing shifts weight")
	MeshFactory.walk_pose(still,0.0,0.0)
	var mat:=MeshFactory.material(Color.WHITE,.8,0,preload("res://assets/terrain-grass.webp"))
	check(mat.normal_enabled and mat.normal_texture!=null and mat.roughness_texture!=null,"ground material PBR maps")
	await process_frame
	await process_frame
	# Optional exact scene export for CPU Blender geometry preview.
	var out:=OS.get_environment("CHARACTER_ART_GLB")
	if out!="":
		# Render only the first three civilian roles for a concise model sheet.
		for j in range(group.get_child_count()-1,2,-1):
			group.get_child(j).free()
		var doc:=GLTFDocument.new()
		var data:=GLTFState.new()
		check(doc.append_from_scene(group,data)==OK,"export exact articulated Godot mesh")
		check(doc.write_to_filesystem(data,out)==OK,"write exact GLB mesh")
	group.queue_free()
	await process_frame
	print("CHARACTER ART TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)

