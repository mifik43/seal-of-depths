extends SceneTree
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
	var ring:=ExpeditionTargetIndicator.new()
	root.add_child(ring)
	await process_frame
	check(not ring.visible and not ring.paint.no_depth_test,"initially hidden, no xray")
	check(ring.get_child_count()==1 and ring.marker.mesh.get_surface_count()==1,"single reusable surface")
	var verts:PackedVector3Array=ring.marker.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var colors:PackedColorArray=ring.marker.mesh.surface_get_arrays(0)[Mesh.ARRAY_COLOR]
	check(verts.size()==208 and colors.size()==208,"four arcs, feathered edges")
	check(colors[0].a==0.0 and colors[1].a==1.0,"soft perimeter alpha")
	ring.reduced_motion=true
	ring.show_target({"id":"chest","pos":Vector3(2,7,3)},.4)
	check(ring.visible and ring.selected=="chest","shows only requested target")
	check(ring.global_position.is_equal_approx(Vector3(2,.445,3)),"follows terrain rather than model height")
	var previous:=ring.paint.albedo_color
	ring.show_target({"id":"enemy:wolf","pos":Vector3(5,1,6)},.0)
	check(ring.paint.albedo_color!=previous and ring.selected=="enemy:wolf","hostile target accent")
	check(ring.get_child_count()==1,"reuses marker without accumulating nodes")
	ring.clear_target()
	check(not ring.visible and ring.selected=="","cleared immediately in reduced motion")
	ring.show_target({},0)
	check(not ring.visible,"empty target remains hidden")
	ring.show_target({"id":"broken","pos":Vector3(INF,0,0)},0.0)
	check(not ring.visible,"invalid coordinate rejected")
	ring.queue_free()
	await process_frame
	print("TARGET INDICATOR TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
