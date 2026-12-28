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

func live_world(world:ExpeditionDungeon,region:String,arrival:Vector2i)->ExpeditionWorldLife:
	root.add_child(world)
	world.build()
	var life:=ExpeditionWorldLife.new()
	world.add_child(life)
	life.setup(world,region,arrival)
	life.set_physics_process(false)
	return life

func verify_population(life:ExpeditionWorldLife,kind:String)->bool:
	for r in life.residents:
		if r.kind==kind:return true
	return false

func movement(life:ExpeditionWorldLife,frames:int)->int:
	var before:Dictionary={}
	for r in life.residents:before[r.node.get_instance_id()]=r.node.position
	for i in range(frames):life.step(.1)
	var moved:=0
	for r in life.residents:
		if (before[r.node.get_instance_id()] as Vector3).distance_to(r.node.position)>.25:moved+=1
	return moved

func valid_ground(life:ExpeditionWorldLife)->bool:
	for r in life.residents:
		var p:Vector3=r.node.position
		var cell:=ExpeditionDungeon.world_cell(p)
		if not life.safe_cell(cell):return false
		var height:float=life.area.ground_height(p)
		if r.kind in ["butterfly","firefly"]:
			if p.y<height+.5 or p.y>height+1.6:return false
		elif absf(p.y-height)>.001:return false
	return true

func run()->void:
	# Start through the actual playable game scene. Missing controller wiring
	# is an explicit test failure, not silently compensated for.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Тест живого мира","human","warrior")
	await physics_frame
	var dungeon:ExpeditionDungeon=game.dungeon
	var life:=dungeon.get_node_or_null("WorldLife") as ExpeditionWorldLife
	check(life!=null,"controller attaches life to current region")
	if life==null:
		quit(1);return
	life.set_physics_process(false)
	check(verify_population(life,"rat") and verify_population(life,"roach"),"actual catacombs contain rodents and roaches")
	check(life.birds.is_empty() and life.clouds.is_empty(),"no weather under stone ceiling")
	check(movement(life,80)>2,"underground creatures autonomously move")
	check(valid_ground(life),"underground wildlife avoids walls and resting/quest props")
	check(life.find_children("*","PhysicsBody3D",true,false).is_empty(),"decoration cannot block player")
	var interaction_count:int=dungeon.interactables.size()
	var inventory:Dictionary=game.state.inventory.duplicate(true)
	life.step(.1)
	check(dungeon.interactables.size()==interaction_count and game.state.inventory==inventory,"wildlife grants no inventory or interactions")
	var old_life_id:=life.get_instance_id()
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	await process_frame
	var wild:=game.dungeon.get_node_or_null("WorldLife") as ExpeditionWorldLife
	check(wild!=null and wild.region_id=="wilds" and wild.clouds.size()==10,"actual travel creates outdoor wildlife")
	check(not is_instance_id_valid(old_life_id),"old region life freed on travel")
	game.queue_free();await process_frame
	var crypt:=ExpeditionCrypt.new()
	var crypt_life:=live_world(crypt,"crypt",ExpeditionCrypt.ARRIVAL)
	await physics_frame
	check(verify_population(crypt_life,"rat") and verify_population(crypt_life,"roach"),"second dungeon inhabited")
	movement(crypt_life,60)
	check(valid_ground(crypt_life),"crypt creatures respect closed gates and props")
	crypt.queue_free();await process_frame
	var frontier:=ExpeditionFrontier.new()
	var outdoor:=live_world(frontier,"frontier",ExpeditionFrontier.ARRIVAL)
	await physics_frame
	check(outdoor.clouds.size()==6 and outdoor.birds.size()==7,"frontier contains cloud layer and flock")
	check(verify_population(outdoor,"butterfly") and verify_population(outdoor,"hare") and verify_population(outdoor,"firefly"),"three outdoor wildlife types")
	var cloud_before:Vector3=outdoor.clouds[0].node.position
	var bird_before:Vector3=outdoor.birds[0].node.position
	var wing_before:float=outdoor.birds[0].left.rotation.z
	check(movement(outdoor,75)>2,"outdoor animals independently roam")
	check(outdoor.clouds[0].node.position.distance_to(cloud_before)>.5,"moving clouds")
	check(outdoor.birds[0].node.position.distance_to(bird_before)>2.0 and absf(outdoor.birds[0].left.rotation.z-wing_before)>.05,"birds fly and wings flap")
	check(valid_ground(outdoor),"outdoor wildlife stays on traversable terrain")
	frontier.daylight.light_energy=.09
	outdoor.step(.1)
	var night_butterflies:=true
	var night_fireflies:=true
	for record in outdoor.residents:
		if record.kind=="butterfly" and record.node.visible:night_butterflies=false
		if record.kind=="firefly" and not record.node.visible:night_fireflies=false
	check(night_butterflies and night_fireflies and not outdoor.birds[0].node.visible,"creatures respond to daylight")
	check(outdoor.cloud_material.get_shader_parameter("illumination")<.05,"clouds darken at night")
	var victim:Dictionary=outdoor.residents[0]
	var occupied:Vector2i=victim.cell
	frontier.grid.set_point_solid(occupied,true)
	outdoor.step(.1)
	check(victim.cell!=occupied and outdoor.safe_cell(victim.cell),"wildlife relocates from construction obstacle")
	frontier.queue_free();await process_frame
	var high:=ExpeditionHighlands.new()
	var high_life:=live_world(high,"highlands",ExpeditionHighlands.ARRIVAL_HIGH)
	await physics_frame
	movement(high_life,40)
	check(valid_ground(high_life),"highland wildlife follows uneven ground")
	high.queue_free();await process_frame
	print("LIFE TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
