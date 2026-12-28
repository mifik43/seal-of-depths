extends SceneTree
const Art=preload("res://scripts/eastern_fantasy_art.gd")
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
func complexity(n:Node3D)->Dictionary:
	var meshes:=n.find_children("*","MeshInstance3D",true,false)
	var triangles:=0;var vertices:=0;var pbr:=0
	for part:MeshInstance3D in meshes:
		for i in range(part.mesh.get_surface_count()):
			var arrays:=part.mesh.surface_get_arrays(i)
			var v:PackedVector3Array=arrays[Mesh.ARRAY_VERTEX]
			var idx:Variant=arrays[Mesh.ARRAY_INDEX]
			vertices+=v.size();triangles+=roundi(float(idx.size() if idx!=null and idx.size()>0 else v.size())/3)
		if part.material_override is StandardMaterial3D and part.material_override.normal_enabled:pbr+=1
	return {"meshes":meshes.size(),"vertices":vertices,"triangles":triangles,"pbr":pbr}
func run()->void:
	var gate:=Art.gate(make_world(),Vector3.ZERO,0,1,false)
	await process_frame
	var b:=bound(gate);var stats:=complexity(gate)
	print("EAST GATE ",b," ",stats)
	check(b.size.x>8.3 and b.size.y>7.5 and b.size.z>3.7,"volumetric gate with double swept eaves")
	check(gate.find_children("SweepingCeramicRoof","MeshInstance3D",true,false).size()==2,"two actual curved ceramic roof shells")
	check(gate.find_children("RibbedSilkLantern*","Node3D",true,false).size()==2,"two full 3D pendant lanterns")
	check(stats.meshes<85 and stats.triangles<80000 and stats.pbr>=8,"gate bounded draw geometry and PBR detail")
	check(gate.find_children("*","PhysicsBody3D",true,false).is_empty() and gate.find_children("*","CollisionShape3D",true,false).is_empty(),"decoration cannot mutate physics")
	var edge:=Art.roof_point(4.32,2.04,1.26,.62,0,0.0,0.0)
	var middle:=Art.roof_point(4.32,2.04,1.26,.62,0,.5,0.0)
	var slope:=Art.roof_point(4.32,2.04,1.26,.62,0,.5,.5)
	check(edge.y>middle.y+.55 and slope.y<1.26*.5,"raised corner and concave roof curvature are geometric")
	var shell:=gate.find_children("SweepingCeramicRoof","MeshInstance3D",true,false)[0] as MeshInstance3D
	var normals:PackedVector3Array=shell.mesh.surface_get_arrays(0)[Mesh.ARRAY_NORMAL]
	var y:=0.0
	for n in normals:y+=n.y
	print("EAST ROOF AVG NORMAL Y ",y/normals.size())
	check(y/normals.size()>.25,"roof outward normals face upward")
	var world:=gate.get_parent() as Node3D
	var gazebo:=Art.pavilion(world,Vector3(10,0,0),.3,.80,false)
	var tower:=Art.pagoda(world,Vector3(-10,0,0),0,1.0,false)
	await process_frame
	var p:=bound(gazebo);var t:=bound(tower)
	var ps:=complexity(gazebo);var ts:=complexity(tower)
	print("EAST PAVILION ",p," ",ps)
	print("EAST PAGODA ",t," ",ts)
	check(p.size.x>5.7 and p.size.y>6.2 and gazebo.find_children("SweepingCeramicRoof","MeshInstance3D",true,false).size()==2,"two-level open garden pavilion")
	check(t.size.y>8.6 and tower.find_children("SweepingCeramicRoof","MeshInstance3D",true,false).size()==3,"three-storey pagoda with layered roofs")
	check(ps.meshes<95 and ts.meshes<100 and ps.triangles<80000 and ts.triangles<100000,"decorative objects bounded for WebGL/mobile")
	check(is_equal_approx(gazebo.rotation.y,.3) and is_equal_approx(gazebo.scale.x,.8) and gazebo.position==Vector3(10,0,0),"placement respects yaw, scale and position")
	var lamp:=Art.lantern(world,Vector3(0,3,7),.5,false)
	var light:=Art.lantern(world,Vector3(0,3,-7),.5,true)
	check(lamp.find_children("*","OmniLight3D",true,false).is_empty() and light.find_children("*","OmniLight3D",true,false).size()==1,"expensive runtime lights opt in only")
	var lb:=bound(lamp)
	check(lb.size.y>.9 and lb.size.x>.5,"lantern detailed three-dimensional shell with hanging tassels")
	check(Art.cloud_relief(world,Vector3(5,1,1)).find_children("*","MeshInstance3D",true,false).size()>2,"cloud motif is raised 3D scroll")
	var prior_meshes:=Art.meshes.size()
	var baked_gate:=Art.gate(world,Vector3(0,0,12))
	var baked_pavilion:=Art.pavilion(world,Vector3(12,0,12))
	var baked_tower:=Art.pagoda(world,Vector3(-12,0,12))
	await process_frame
	var gs:=complexity(baked_gate);var bs:=complexity(baked_pavilion);var cs:=complexity(baked_tower)
	print("EAST BATCHED gate ",gs," pavilion ",bs," pagoda ",cs)
	check(gs.meshes<=16 and bs.meshes<=16 and cs.meshes<=16,"ordinary placements statically batched by material")
	check(bound(baked_gate).size.distance_to(b.size)<.02 and bound(baked_pavilion).size.distance_to(p.size)<.02 and bound(baked_tower).size.distance_to(t.size)<.02,"batching preserves original silhouette")
	check(Art.meshes.size()==prior_meshes,"repeat structures reuse roof/tile/tube geometry cache")
	var another:=Art.gate(world,Vector3(0,0,-12),.9,.45)
	check(another.get_child(0).mesh==baked_gate.get_child(0).mesh and another.get_meta("batched"),"repeated baked placements reuse exact mesh resources")
	world.queue_free();await process_frame
	print("EASTERN FANTASY ART TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
func make_world()->Node3D:
	var world:=Node3D.new();root.add_child(world);return world
