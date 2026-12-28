extends SceneTree
var checks:=0
var failures:=0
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
	var ids:Array[String]=["door","barrel","cliff","boulder","crate","stump","firepit","fort_wall","fort_wall_detail","fort_tower","fort_arch","statue","lantern","fern"]
	for i in range(ids.size()):
		var id:=ids[i]
		var data:=ExpeditionScannedProps.model(id)
		check(not data.is_empty(),"loaded actual imported GLB: "+id)
		if data.is_empty():continue
		var mesh_count:=0
		var triangles:=0
		var pbr_count:=0
		for part in data.parts:
			var mesh:Mesh=part.mesh
			mesh_count+=1
			for j in range(mesh.get_surface_count()):
				var a:=mesh.surface_get_arrays(j)
				if a[Mesh.ARRAY_INDEX]!=null:triangles+=a[Mesh.ARRAY_INDEX].size()/3
				var m:=mesh.surface_get_material(j) as StandardMaterial3D
				if m!=null and m.albedo_texture!=null and m.normal_texture!=null and m.roughness_texture!=null:
					pbr_count+=1
		check(triangles>=500 and triangles<16000,"bounded detailed geometry "+id+": "+str(triangles))
		check(pbr_count>0,"real PBR textures "+id)
		check(ExpeditionScannedProps.model(id).parts[0].mesh==data.parts[0].mesh,"shared mesh cache "+id)
		var fit:=ExpeditionScannedProps.spawn(group,id,Vector3(float(i)*3,0,0),Vector3(2,2,2))
		check(fit!=null and fit.get_child(0).get_child_count()==mesh_count,"fitted visual instance "+id)
		if fit!=null:
			check(not fit.get_child(0) is PhysicsBody3D,"visual only "+id)
	var output:=OS.get_environment("SCAN_ART_GLB")
	if not output.is_empty():
		var doc:=GLTFDocument.new()
		var scene:=GLTFState.new()
		check(doc.append_from_scene(group,scene)==OK,"export exact imported meshes")
		check(doc.write_to_filesystem(scene,output)==OK,"write actual mesh preview")
	group.queue_free()
	await process_frame
	print("SCANNED PROPS TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
