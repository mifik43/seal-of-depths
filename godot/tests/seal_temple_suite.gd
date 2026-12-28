extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func pure()->void:
	var r:=ExpeditionTemplePuzzle.fresh()
	check(ExpeditionTemplePuzzle.valid(r) and not ExpeditionTemplePuzzle.gate_open(r),"fresh canonical locked record")
	check(ExpeditionTemplePuzzle.lit_runes(r).is_empty(),"none initially lit")
	check(not ExpeditionTemplePuzzle.defeat(r,"seal_keeper").ok and not ExpeditionTemplePuzzle.claim(r).ok,"boss and reward impossible before gate")
	check(not ExpeditionTemplePuzzle.activate(r,"unknown").ok and r.progress==0,"unknown rune never changes progress")
	var wrong:=ExpeditionTemplePuzzle.activate(r,"tide")
	check(wrong.ok and wrong.reason=="wrong_order" and wrong.record.progress==0 and wrong.record.mistakes==1 and r.mistakes==0,"wrong first rune resets only valid state without mutating input")
	r=ExpeditionTemplePuzzle.activate(wrong.record,"stone").record
	check(r.progress==1 and ExpeditionTemplePuzzle.lit_runes(r)==["stone"],"first rune lights")
	var repeat:=ExpeditionTemplePuzzle.activate(r,"stone")
	check(not repeat.ok and repeat.record==r and repeat.reason=="already_lit","repeat light idempotent")
	var restart:=ExpeditionTemplePuzzle.activate(r,"star")
	check(restart.ok and restart.record.progress==0 and restart.record.mistakes==2,"wrong third before second resets sequence")
	r=restart.record
	for id in ExpeditionTemplePuzzle.RUNES:
		check(not ExpeditionTemplePuzzle.clue(id).is_empty(),"unique clue "+id)
		var a:=ExpeditionTemplePuzzle.activate(r,id)
		check(a.ok,"correct order begins "+id);r=a.record
	check(r.progress==3 and not ExpeditionTemplePuzzle.gate_open(r),"all three seals alone cannot bypass guard")
	check(not ExpeditionTemplePuzzle.activate(r,"stone").ok,"completed puzzle cannot unlight success")
	r=ExpeditionTemplePuzzle.defeat(r,"temple_guard").record
	check(ExpeditionTemplePuzzle.gate_open(r) and not ExpeditionTemplePuzzle.defeat(r,"temple_guard").ok,"guard defeat opens once")
	r=ExpeditionTemplePuzzle.defeat(r,"seal_keeper").record
	check(r.boss and ExpeditionTemplePuzzle.valid(r) and not ExpeditionTemplePuzzle.defeat(r,"seal_keeper").ok,"boss defeat only once after open")
	r=ExpeditionTemplePuzzle.claim(r).record
	check(r.claimed and not ExpeditionTemplePuzzle.claim(r).ok,"reward claim once")
	var cap:=ExpeditionTemplePuzzle.fresh();cap.mistakes=99
	check(ExpeditionTemplePuzzle.activate(cap,"star").record.mistakes==99,"attempt counter bounded no lockout")
	for malformed in [null,[],{},{"version":1,"progress":3,"mistakes":0,"guard":false,"boss":true,"claimed":false},{"version":1,"progress":1.0,"mistakes":0,"guard":false,"boss":false,"claimed":false},{"version":1,"progress":3,"mistakes":-1,"guard":true,"boss":true,"claimed":true},{"version":1,"progress":3,"mistakes":0,"guard":true,"boss":false,"claimed":true},{"version":1,"progress":4,"mistakes":0,"guard":true,"boss":false,"claimed":false},{"version":1,"progress":0,"mistakes":0,"guard":0,"boss":false,"claimed":false}]:
		check(not ExpeditionTemplePuzzle.valid(malformed) and ExpeditionTemplePuzzle.activate(malformed,"stone").record.is_empty(),"malformed record rejected")
	var extra:=ExpeditionTemplePuzzle.fresh();extra.reward=999
	check(not ExpeditionTemplePuzzle.valid(extra),"unexpected fields denied")
	check(not ExpeditionTemplePuzzle.defeat(r,55).ok and not ExpeditionTemplePuzzle.activate(r,true).ok,"invalid IDs denied")
	var early:Dictionary=ExpeditionTemplePuzzle.defeat(ExpeditionTemplePuzzle.fresh(),"temple_guard").record
	for id in ExpeditionTemplePuzzle.RUNES:early=ExpeditionTemplePuzzle.activate(early,id).record
	check(ExpeditionTemplePuzzle.gate_open(early),"guard and puzzle may be completed in either order")

func marker_exists(w:ExpeditionDungeon,id:String)->bool:
	for e in w.interactables:
		if e.id==id:return true
	return false
func path(w:ExpeditionSealTemple,a:Vector2i,b:Vector2i)->bool:
	return w.grid.get_id_path(a,b).size()>0

func walk_player(player:ExpeditionPlayer,area:ExpeditionSealTemple,target:Vector2i)->bool:
	var route:=area.grid.get_id_path(ExpeditionDungeon.world_cell(player.position),target)
	if route.is_empty():return false
	Input.action_press("move_forward")
	for i in range(1,route.size()):
		var end:=ExpeditionDungeon.cell_position(route[i])
		var reached:=false
		for f in range(145):
			var d:=Vector2(end.x-player.position.x,end.z-player.position.z)
			if d.length()<.40:
				reached=true;break
			player.rotation.y=atan2(-d.x,-d.y)
			await physics_frame
		if not reached:
			printerr("Blocked at ",route[i], " pos=",player.position)
			Input.action_release("move_forward");return false
	Input.action_release("move_forward");await physics_frame
	return true

func run()->void:
	pure()
	var temple:=ExpeditionSealTemple.new();root.add_child(temple);temple.build()
	await physics_frame
	check(temple.grid.region.size==ExpeditionSealTemple.TEMPLE_SIZE,"physical dungeon bounds")
	check(temple.npcs.has("temple_guide") and marker_exists(temple,"exit_seal_temple") and marker_exists(temple,"camp"),"entrance guide, rest and exit markers")
	check(temple.rune_models.size()==3,"all three 3D rune altars")
	for id in ExpeditionSealTemple.RUNE_CELLS:
		var c:Vector2i=ExpeditionSealTemple.RUNE_CELLS[id]
		check(path(temple,ExpeditionSealTemple.ARRIVAL_TEMPLE,c),"reachable rune chamber "+id)
		check(marker_exists(temple,"temple_rune:"+id),"actual rune marker "+id)
		check(temple.rune_models[id].glyph.get_child_count()>0 and not temple.rune_models[id].active,"modeled rune initially idle "+id)
		var p:=ExpeditionDungeon.cell_position(c)
		var ray:=PhysicsRayQueryParameters3D.create(p+Vector3(0,2.1,0),p+Vector3(0,-1,0),1)
		var floor:=temple.get_world_3d().direct_space_state.intersect_ray(ray)
		check(not floor.is_empty() and absf(floor.position.y)<.06,"rune cell real traversable ground "+id)
	check(path(temple,ExpeditionSealTemple.ARRIVAL_TEMPLE,ExpeditionSealTemple.MOB_CELLS.temple_guard),"guardian chamber reachable")
	check(not path(temple,ExpeditionSealTemple.ARRIVAL_TEMPLE,ExpeditionSealTemple.MOB_CELLS.seal_keeper),"locked boss chamber no bypass")
	var gate_ray:=PhysicsRayQueryParameters3D.create(Vector3(36,.95,30),Vector3(36,.95,34),1)
	check(not temple.get_world_3d().direct_space_state.intersect_ray(gate_ray).is_empty(),"actual locked gate collider intersects approach")
	for a in ["move_forward","move_back","move_left","move_right","sprint","look_left","look_right"]:
		if not InputMap.has_action(a):InputMap.add_action(a)
	var player:=ExpeditionPlayer.new();root.add_child(player);player.build()
	player.position=ExpeditionDungeon.cell_position(ExpeditionSealTemple.ARRIVAL_TEMPLE)+Vector3(0,.9,0)
	player.lock_controls(false);await physics_frame
	for id in ["stone","tide","star"]:
		check(await walk_player(player,temple,ExpeditionSealTemple.RUNE_CELLS[id]),"actual WASD and CharacterBody walk to rune "+id)

	var r:=ExpeditionTemplePuzzle.fresh()
	r=ExpeditionTemplePuzzle.activate(r,"stone").record
	check(temple.sync_temple(r,false) and temple.rune_models.stone.active and not temple.rune_models.tide.active,"prefix lights correct visible rune")
	r=ExpeditionTemplePuzzle.activate(r,"star").record
	check(temple.sync_temple(r,false) and not temple.rune_models.stone.active,"wrong order visibly extinguishes")
	for id in ExpeditionTemplePuzzle.RUNES:r=ExpeditionTemplePuzzle.activate(r,id).record
	check(temple.sync_temple(r,false) and not temple.gate_opened,"three glowing altars but guard still alive")
	r=ExpeditionTemplePuzzle.defeat(r,"temple_guard").record
	check(temple.sync_temple(r,false),"valid gate state sync")
	await physics_frame
	check(temple.gate_opened and temple.gate_shape.disabled and not temple.grid.is_point_solid(ExpeditionSealTemple.TEMPLE_GATE),"gate actual collider disabled and grid open")
	check(temple.get_world_3d().direct_space_state.intersect_ray(gate_ray).is_empty(),"actual open gate has clear passage")
	check(path(temple,ExpeditionSealTemple.ARRIVAL_TEMPLE,ExpeditionSealTemple.MOB_CELLS.seal_keeper),"real route to arena after unlocking")
	check(path(temple,ExpeditionSealTemple.ARRIVAL_TEMPLE,ExpeditionSealTemple.REWARD_CELL),"real route to relic")
	check(await walk_player(player,temple,ExpeditionSealTemple.ARENA_CENTER),"actual WASD and CharacterBody walk into opened arena")
	check(await walk_player(player,temple,ExpeditionSealTemple.REWARD_CELL),"actual WASD and CharacterBody walk to relic")
	player.queue_free();await process_frame

	check(absf(temple.gate.position.y)<.01 and absf(absf(temple.gate_leaves[0].rotation.y)-PI*.5)<.01,"open gate stays in actual arch")
	check(temple.find_children("InlaidArenaRing*","MeshInstance3D",true,false).size()==3,"arena physically modeled floor rings")
	check(not temple.telegraph.visible and not temple.show_telegraph(Vector3(2,0,2),4),"invalid visual warning rejected")
	var center:=ExpeditionDungeon.cell_position(ExpeditionSealTemple.ARENA_CENTER)
	check(temple.show_telegraph(center,5.5,.4) and temple.telegraph.visible and is_equal_approx(temple.telegraph.scale.x,5.5),"real bounded AoE visual radius")
	check(not temple.show_telegraph(center,100.0) and not temple.show_telegraph(center,NAN),"invalid warning radius rejected")
	temple.clear_telegraph();check(not temple.telegraph.visible,"warning cleared without physics")
	r=ExpeditionTemplePuzzle.defeat(r,"seal_keeper").record
	temple.sync_temple(r,false);check(temple.reward_light.light_energy>1 and marker_exists(temple,"temple_reward"),"boss defeat highlights actual reward")
	r=ExpeditionTemplePuzzle.claim(r).record
	temple.sync_temple(r,false);check(not temple.reward_loot.visible and temple.reward_lid.rotation.x>1.2,"claimed chest visible open empty")
	check(not temple.sync_temple(ExpeditionTemplePuzzle.fresh(),false),"active dungeon cannot regress to closed state")
	temple.queue_free();await process_frame
	print("SEAL TEMPLE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
