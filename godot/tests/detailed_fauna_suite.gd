extends SceneTree
var checks:=0
var errors:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		errors+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func inspect(r:Dictionary,expected:int)->void:
	var sk:Skeleton3D=r.skeleton
	var mesh:MeshInstance3D=r.mesh
	var arr:Array=mesh.mesh.surface_get_arrays(0)
	var joints:PackedInt32Array=arr[Mesh.ARRAY_BONES]
	var weights:PackedFloat32Array=arr[Mesh.ARRAY_WEIGHTS]
	var valid:=true
	var influenced:Dictionary={}
	var stride:int=weights.size()/arr[Mesh.ARRAY_VERTEX].size()
	for i in range(0,weights.size(),stride):
		var total:=0.0
		for j in range(stride):
			var w:float=weights[i+j]
			total+=w
			if not is_finite(w) or w<0 or joints[i+j]<0 or joints[i+j]>=expected:valid=false
			if w>.01:influenced[joints[i+j]]=true
		if absf(total-1.0)>.003:valid=false
	check(valid,"all visible coat vertices have valid normalized skin weights")
	check(influenced.size()==expected,"every joint deforms the actual model")
	check(sk.get_bone_count()==expected and mesh.skin.get_bind_count()==expected,"authored armature linked to imported skin")
	check(mesh.mesh.get_surface_count()==1,"one draw surface")
	var mat:=mesh.mesh.surface_get_material(0) as StandardMaterial3D
	check(mat!=null and mat.albedo_texture!=null and mat.normal_texture!=null and mat.roughness_texture!=null,"real embedded PBR maps")
	check(arr[Mesh.ARRAY_VERTEX].size()>10000 and arr[Mesh.ARRAY_INDEX].size()/3<22000,"dense model within bounded real-time geometry")
	check(mesh.get_aabb().position.y>-.005,"grounded creature")
func check_animal(r:Dictionary)->void:
	var detail:Dictionary=r.detail
	inspect(detail,17)
	for child in r.body.find_children("*","MeshInstance3D",true,false):
		if child.visible:check(false,"legacy visible mesh")
	var sk:Skeleton3D=detail.skeleton
	var i:int=detail.bones.front_left_foot
	ExpeditionCreatureArt.pose(r,0,0,false,0,0)
	var before:=sk.get_bone_global_pose(i).origin
	ExpeditionCreatureArt.pose(r,.7,1,true,0,PI/2)
	var after:=sk.get_bone_global_pose(i).origin
	check(after.distance_to(before)>.045 and after.y>before.y+.02,"actual foot joint lifts on stride")
	var h:int=detail.bones.head
	var before_head:=sk.get_bone_global_pose(h).origin
	ExpeditionCreatureArt.pose(r,.7,0,true,.95,0)
	check(sk.get_bone_global_pose(h).origin.distance_to(before_head)>.025,"actual head joint moves on attack")
func run()->void:
	for is_ram in [false,true]:
		var n:=Node3D.new();root.add_child(n)
		var r:=ExpeditionCreatureArt.build_quadruped(n,is_ram)
		check(r.has("detail"),"detailed animal instantiated from normal game builder")
		if r.has("detail"):check_animal(r)
		n.queue_free()
	var n:=Node3D.new();root.add_child(n)
	var dr:=ExpeditionObsidianDragon.build(n)
	check(dr.has("detail"),"true detailed dragon instantiated on boss builder")
	if dr.has("detail"):
		inspect(dr.detail,14)
		var sk:Skeleton3D=dr.detail.skeleton
		var idx:int=dr.detail.bones.wing_left_tip
		var before:=sk.get_bone_global_pose(idx).origin
		ExpeditionObsidianDragon.pose(dr,1.1,.5,.9)
		check(sk.get_bone_global_pose(idx).origin.distance_to(before)>.05,"actual wing skin joints animate")
	n.queue_free()
	await process_frame
	print("DETAILED FAUNA TESTS: %d/%d passed"%[checks-errors,checks])
	quit(0 if errors==0 else 1)
