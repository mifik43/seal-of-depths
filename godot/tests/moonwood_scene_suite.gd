extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func route(w:ExpeditionDungeon,a:Vector2i,b:Vector2i)->bool:
	return w.grid.get_id_path(a,b).size()>0
func has_marker(w:ExpeditionDungeon,id:String)->bool:
	for x in w.interactables:
		if x.id==id:return true
	return false
func run()->void:
	var area:=ExpeditionMoonwood.new();root.add_child(area);area.build()
	await physics_frame
	check(area.grid.region.size==ExpeditionMoonwood.MOON_SIZE,"new wide physical region")
	check(area.npcs.has("moon_guide") and area.npcs.has("merchant"),"settlement guide and merchant physically present")
	check(area.field_mobs.size()==6,"six stronger field enemies")
	for mob in area.field_mobs:
		check(route(area,ExpeditionMoonwood.ARRIVAL_MOON,mob.home),"reachable monster "+mob.kind)
		check(is_equal_approx(mob.position.y,area.ground_height(mob.position)+mob.spawn_height),"mob starts grounded "+mob.kind)
	for id in ExpeditionMoonwood.MOON_SITES:
		check(has_marker(area,"visit_moonwood:"+id),"actual discovery marker "+id)
		check(route(area,ExpeditionMoonwood.ARRIVAL_MOON,ExpeditionMoonwood.MOON_SITES[id]),"discovery reachable "+id)
	check(route(area,ExpeditionMoonwood.ARRIVAL_MOON,Vector2i(31,14)),"road across new region")
	check(has_marker(area,"enter_obsidian") and has_marker(area,"exit_moonwood"),"two travel markers")
	check(area.grid.is_point_solid(Vector2i(15,6)),"lake physically nontraversable")
	var p:=Vector3(115,0,20)
	var ray:=PhysicsRayQueryParameters3D.create(p+Vector3(0,20,0),p+Vector3(0,-10,0),1)
	var hit:=area.get_world_3d().direct_space_state.intersect_ray(ray)
	check(not hit.is_empty() and absf(hit.position.y-area.ground_height(p))<.2,"actual terrain collision")
	area.queue_free();await process_frame
	var temple:=ExpeditionObsidian.new();root.add_child(temple);temple.build()
	await physics_frame
	check(temple.grid.region.size==ExpeditionObsidian.OBSIDIAN_SIZE,"new temple built")
	for id in ["obsidian_guard","obsidian_mage"]:
		check(route(temple,ExpeditionObsidian.ARRIVAL_OBSIDIAN,ExpeditionObsidian.MOB_CELLS[id]),"pre-gate "+id+" reachable")
	check(not route(temple,ExpeditionObsidian.ARRIVAL_OBSIDIAN,ExpeditionObsidian.MOB_CELLS.obsidian_dragon),"dragon cannot be reached before gate")
	check(not temple.gate_shape.disabled and temple.grid.is_point_solid(ExpeditionObsidian.OBSIDIAN_GATE),"physical closed gate")
	var state:=ExpeditionState.new();state.new_hero("Тестер","human","warrior")
	temple.sync_obsidian(state,false)
	check(not temple.gate_opened,"fresh save cannot open gate")
	state.enemy_hp.obsidian_guard=0;state.enemy_hp.obsidian_mage=0
	temple.sync_obsidian(state,false)
	await physics_frame
	check(temple.gate_opened and temple.gate_shape.disabled,"gate opens after two guardians and real collider is disabled")
	check(route(temple,ExpeditionObsidian.ARRIVAL_OBSIDIAN,ExpeditionObsidian.MOB_CELLS.obsidian_dragon),"dragon accessible after guardians")
	check(route(temple,ExpeditionObsidian.ARRIVAL_OBSIDIAN,Vector2i(17,12)),"relic route")
	check(has_marker(temple,"obsidian_relic") and has_marker(temple,"exit_obsidian"),"temple actual relic and exit markers")
	check(temple.torch_mounts.size()>=10,"wall-mounted lanterns throughout")
	var dragon:=ExpeditionEnemy.new();temple.add_child(dragon);dragon.setup("obsidian_dragon",temple,ExpeditionObsidian.MOB_CELLS.obsidian_dragon)
	check(not dragon.dragon_rig.is_empty() and dragon.dragon_rig.wings.size()==2 and dragon.dragon_rig.legs.size()==4,"anatomical dragon rig, paired wings and four legs")
	var initial:float=dragon.dragon_rig.tail.rotation.y
	ExpeditionObsidianDragon.pose(dragon.dragon_rig,1.4,.5,.8)
	check(not is_equal_approx(dragon.dragon_rig.tail.rotation.y,initial) and dragon.dragon_rig.jaw.rotation.x>.3,"dragon moves tail and jaw during strike")
	state.moon_quest=2;temple.sync_obsidian(state,false)
	check(not temple.relic_crystal.visible,"recovered relic visually removed")
	temple.queue_free();await process_frame
	print("MOONWOOD SCENE: ",checks-failures,"/",checks)
	quit(0 if failures==0 else 1)
