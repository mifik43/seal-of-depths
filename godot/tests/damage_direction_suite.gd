extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var t:=Transform3D.IDENTITY
	check(is_equal_approx(ExpeditionDamageDirection.bearing(t,Vector3(0,0,-10)),0.),"front")
	check(is_equal_approx(ExpeditionDamageDirection.bearing(t,Vector3(3,0,0)),PI/2),"right")
	check(is_equal_approx(ExpeditionDamageDirection.bearing(t,Vector3(-3,0,0)),-PI/2),"left")
	check(is_equal_approx(absf(ExpeditionDamageDirection.bearing(t,Vector3(0,0,3))),PI),"rear")
	var rotated:=Transform3D(Basis(Vector3.UP,PI/2),Vector3(10,4,20))
	check(is_equal_approx(ExpeditionDamageDirection.bearing(rotated,rotated*Vector3(0,0,-8)),0.),"rotated camera")
	var tilted:=Transform3D(Basis(Vector3.RIGHT,1.3),Vector3.ZERO)
	check(is_equal_approx(absf(ExpeditionDamageDirection.bearing(tilted,Vector3(0,20,3))),PI),"rear attacker above remains rear when looking up")
	var node:=ExpeditionDamageDirection.new()
	root.add_child(node)
	node.size=Vector2(390,844)
	node.push(0,0.)
	check(node.hits.is_empty(),"miss does not create incoming marker")
	node.push(12,PI/2)
	node.push(15,PI/2+.1)
	check(node.hits.size()==1,"same sector coalesces")
	node.push(20,-PI/2,true);node.push(8,0.);node.push(13,PI)
	check(node.hits.size()==3 and node.hits[0].crit,"bounded concurrent markers")
	node.reduced=true
	node._process(.70)
	check(node.hits.is_empty() and not node.is_processing(),"fade and release processing")
	node.push(8,0.)
	node.clear()
	check(node.hits.is_empty() and node.mouse_filter==Control.MOUSE_FILTER_IGNORE,"not an input layer")
	var world:=Node3D.new();root.add_child(world)
	ExpeditionEffects.impact(world,Vector3.ZERO,19,false,true)
	var pivot:Node3D=world.get_child(0)
	var label:Label3D=pivot.get_child(pivot.get_child_count()-1)
	check(label.text.begins_with("КРИТ!") and pivot.get_child_count()==11,"critical actual label and bounded sparks")
	ExpeditionEffects.impact(world,Vector3.ZERO,0)
	var miss:Node3D=world.get_child(1)
	check(miss.get_child_count()==1 and miss.get_child(0).text=="Промах","no misleading hit sparks on miss")
	var s:=ExpeditionState.new();s.new_hero("Тест","human","warrior")
	s.begin_fight("skeleton")
	var result:=s.turn("attack",20,1)
	check(result.get("hero_critical",false) and result.hero_hit>0,"real D20 critical feedback flag")
	world.queue_free();node.queue_free()
	await process_frame
	print("DAMAGE DIRECTION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(1 if failures else 0)
