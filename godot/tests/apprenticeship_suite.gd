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
	var hero:=ExpeditionState.new()
	hero.new_hero("Ученик","human","warrior")
	var craft:=hero.crafting
	for role in ExpeditionCrafting.MENTORS:
		var recipe_id:String=ExpeditionCrafting.MENTORS[role].recipe
		var lesson:Dictionary=ExpeditionCrafting.RECIPES[recipe_id]
		for item in lesson.need:hero.inventory[item]=int(lesson.need[item])
		hero.inventory.erase(lesson.output)
		hero.region="dungeon"
		check(not craft.accept_training(role,hero) and not craft.craft(role,recipe_id,hero),"training only in town; no altar bypass "+role)
		hero.region="frontier"
		check(not craft.finish_training(role,hero),"accept before practical "+role)
		hero.active_enemy="slime"
		check(not craft.accept_training(role,hero),"no accept in combat "+role)
		hero.active_enemy=""
		check(craft.accept_training(role,hero) and craft.stage(role)==1 and not craft.accept_training(role,hero),"accept once "+role)
		var first:Dictionary=hero.inventory.duplicate()
		check(not craft.craft(role,recipe_id,hero) and hero.inventory==first,"ordinary craft cannot substitute lesson "+role)
		var missing:String=lesson.need.keys()[0]
		hero.inventory.erase(missing)
		check(not craft.finish_training(role,hero) and craft.stage(role)==1,"missing materials blocked "+role)
		hero.inventory=first.duplicate()
		hero.inventory[lesson.output]=99
		check(not craft.finish_training(role,hero) and craft.stage(role)==1 and hero.quantity(missing)==int(lesson.need[missing]),"capacity blocks atomically "+role)
		hero.inventory=first.duplicate()
		check(craft.finish_training(role,hero) and craft.trained(role) and craft.experience(role)==int(lesson.xp) and hero.quantity(lesson.output)==int(lesson.count),"actual practical unlocks profession "+role)
		check(not craft.finish_training(role,hero),"no duplicate completion "+role)
		for item in lesson.need:hero.inventory[item]=int(lesson.need[item])
		check(craft.craft(role,recipe_id,hero),"repeat recipe on rank 1 "+role)
		var restored:=ExpeditionCrafting.from_data(craft.save_data())
		check(restored!=null and restored.stage(role)==2 and restored.experience(role)==craft.experience(role),"save valid mastered profession "+role)
		var old:=craft.save_data();old.schema=1;old.erase("apprenticeships")
		restored=ExpeditionCrafting.from_data(old)
		check(restored!=null and restored.trained(role),"schema1 history grants previous earned mastery "+role)
	var bad:=craft.save_data();bad.apprenticeships.cook=1
	check(ExpeditionCrafting.from_data(bad)==null,"cannot have crafted recipes before lesson")
	bad=craft.save_data();bad.apprenticeships["bogus"]=2
	check(ExpeditionCrafting.from_data(bad)==null,"unknown mentor rejected")
	var fresh:=ExpeditionCrafting.new()
	fresh.accept_training("cook",hero)
	check(ExpeditionCrafting.from_data(fresh.save_data()).stage("cook")==1,"in-progress apprenticeship persists")
	bad=fresh.save_data();bad.apprenticeships.cook=2
	check(ExpeditionCrafting.from_data(bad)==null,"completed lesson requires genuine craft history")
	# Real player interaction opens every profession in town, then takes and
	# completes practical lesson through the same buttons as the browser.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Путник","human","warrior")
	game.state.travel("frontier")
	game.start(game.state)
	await physics_frame
	for role in ExpeditionCrafting.MENTORS:
		var station:Vector3=game.dungeon.npcs[role].node.position
		game.hud.close_service()
		game.player.position=station+Vector3(-1.3,.9,0)
		game.player.rotation.y=-PI/2
		game.player.camera.rotation.x=0
		await physics_frame
		game.action("interact")
		check(game.panel_id==role and game.hud.service_open,"accessible real NPC panel "+role)
		var id_recipe:String=ExpeditionCrafting.MENTORS[role].recipe
		var lesson:Dictionary=ExpeditionCrafting.RECIPES[id_recipe]
		for item in lesson.need:game.state.inventory[item]=int(lesson.need[item])
		game.handle_service("prof_finish:"+role)
		check(game.state.crafting.stage(role)==0,"UI cannot skip accept "+role)
		game.handle_service("prof_accept:"+role)
		check(game.state.crafting.stage(role)==1,"UI accepts practical task "+role)
		game.handle_service("prof_finish:"+role)
		check(game.state.crafting.trained(role) and game.state.quantity(lesson.output)>=int(lesson.count),"UI lesson yields real product "+role)
	# Save the actual game state with completed lessons.
	var loaded:=ExpeditionState.load_data(game.state.save_data())
	check(loaded!=null and loaded.crafting.apprenticeships.size()==4,"all four lessons persist in campaign")
	game.queue_free()
	await process_frame
	print("APPRENTICESHIPS ",checks-failures," passed, ",failures," failed")
	quit(1 if failures>0 else 0)
