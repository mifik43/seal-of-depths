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
	var vp:=SubViewport.new()
	vp.size=Vector2i(1280,720)
	root.add_child(vp)
	var travel:=ExpeditionTravelTransition.new()
	vp.add_child(travel)
	await process_frame
	check(not travel.active and not travel.overlay.visible,"initial screen hidden")
	var start_time:=Time.get_ticks_msec()
	check(await travel.begin("Речная Гавань","Северный перевал"),"transition accepted")
	check(travel.active and travel.overlay.visible,"fade blocks scene input")
	check(is_equal_approx(travel.overlay.modulate.a,1.0),"fully covered before scene changes")
	check(travel.title_label.text=="Речная Гавань" and travel.origin_label.text=="Из: Северный перевал","destination and origin shown")
	check(travel.route.progress>=.75 and travel.route.progress<1.0,"route displays bounded preparation progress")
	check(not await travel.begin("Другая область"),"duplicate transition rejected")
	check(travel.title_label.text=="Речная Гавань","duplicate doesn't alter destination")
	await travel.finish()
	check(not travel.active and not travel.overlay.visible,"finished clears input lock")
	check(Time.get_ticks_msec()-start_time<1500,"ordinary transition stays short")
	travel.reduced_motion=true
	start_time=Time.get_ticks_msec()
	check(await travel.begin("Крипта Забытых"),"reduced motion transition accepted")
	check(travel.route.reduced_motion and not travel.origin_label.visible,"reduced animation path and no empty origin")
	await travel.finish()
	check(Time.get_ticks_msec()-start_time<750,"reduced motion stays brief")
	for dim in [Vector2i(1280,720),Vector2i(320,568),Vector2i(390,844),Vector2i(844,320),Vector2i(480,190)]:
		vp.size=dim
		await process_frame
		await process_frame
		check(await travel.begin("Северный перевал — древние руины","Лесные угодья"),"travel starts "+str(dim))
		await process_frame
		var rect:=travel.panel.get_global_rect()
		check(rect.position.x>=0 and rect.end.x<=float(dim.x)+1 and rect.position.y>=0 and rect.end.y<=float(dim.y)+1,"panel contained in viewport "+str(dim)+" got "+str(rect))
		check(travel.title_label.visible and travel.status_label.visible,"title and status available "+str(dim))
		if dim.y<205:
			check(not travel.route.visible,"map collapses on exceptionally short viewport")
		await travel.finish()
	paused=true
	check(await travel.begin("Привал"),"transition works with paused game tree")
	await travel.finish()
	paused=false
	check(not travel.active,"paused transition clears lock")
	vp.queue_free()
	await process_frame
	print("TRAVEL TRANSITION TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
