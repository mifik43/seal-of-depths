extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var r:=ExpeditionLegionEncounter.new()
	var a:=ExpeditionLegionEncounter
	check(r.wave==0 and r.spawn_specs().is_empty() and not r.gate_open(1),"idle sealed fortress")
	check(not r.begin_wave(1,Vector2i.ZERO) and not r.begin_wave(2,a.BELLS[2]),"bell proximity and wave sequencing")
	check(r.begin_wave(1,a.BELLS[1]) and r.gate_open(1) and not r.gate_open(2),"first bell opens only first gate")
	check(r.spawn_specs().size()==2 and not r.record_kill("legion_commander"),"spawn first two unique raiders; reject boss kill")
	check(r.record_kill("legion_raider_1") and not r.record_kill("legion_raider_1") and r.spawn_specs().size()==1,"unique kill token no duplicates")
	check(not r.begin_wave(2,a.BELLS[2]),"no wave skip with enemy alive")
	var loaded:=a.from_data(r.save_data())
	check(loaded!=null and loaded.spawn_specs().size()==1 and loaded.defeated.has("legion_raider_1"),"partial encounter state persists")
	var bad:=r.save_data();bad.defeated["legion_commander"]=true
	check(a.from_data(bad)==null,"impossible token rejected")
	check(r.record_kill("legion_raider_2") and r.phase=="cleared" and r.gate_open(2),"cleared assault opens second passage")
	check(r.begin_wave(2,a.BELLS[2]) and r.spawn_specs().size()==3,"defense wave")
	check(r.use_platform("medic",a.PLATFORMS.medic,0).is_empty(),"healing not consumed at full health")
	check(r.use_platform("medic",Vector2i(2,2),99).is_empty(),"remote platform denied")
	var medic:=r.use_platform("medic",a.PLATFORMS.medic,15)
	check(medic.amount==15 and r.use_platform("medic",a.PLATFORMS.medic,50).is_empty(),"bounded onetime heal")
	check(r.use_platform("shield",a.PLATFORMS.shield).charges==2 and r.consume_ward(0)==0 and r.ward_charges==2,"shield two positive incoming hits only")
	check(r.consume_ward(10)==6 and r.consume_ward(10)==6 and r.consume_ward(10)==10,"shield spent exactly twice")
	check(r.use_platform("shield",a.PLATFORMS.shield).is_empty(),"shield cannot be refilled")
	for spec in a.WAVES[2]:check(r.record_kill(spec.id),"kill distinct defense token "+spec.id)
	check(r.phase=="cleared" and r.gate_open(3) and r.ward_charges==0,"defense clears commander gate")
	check(r.begin_wave(3,a.BELLS[3]) and r.spawn_specs().size()==1,"final commander starts")
	check(r.use_platform("medic",a.PLATFORMS.medic,99).is_empty(),"no healing free in boss stage")
	var marked:=Vector2i(16,3)
	check(r.advance_boss_turn(marked).is_empty() and r.advance_boss_turn(marked).is_empty() and not r.advance_boss_turn(marked).is_empty(),"third boss turn announces ring")
	check(r.hazard_cells().has(marked) and not r.hazard_cells().has(Vector2i(20,6)),"real safe position not marked")
	check(r.resolve_telegraph(Vector2i.ZERO).is_empty() and not r.pending.is_empty(),"invalid position cannot consume warning")
	var persisted:=a.from_data(r.save_data())
	check(persisted!=null and persisted.pending==r.pending,"pending boss warning survives save")
	check(r.resolve_telegraph(marked,true).damage==9,"guard halves specific actual telegraph damage")
	for i in range(3):r.advance_boss_turn(Vector2i(14,5))
	check(r.pending.pattern==1 and r.resolve_telegraph(Vector2i(14,5),false).damage==8,"real cover on row attack")
	for i in range(3):r.advance_boss_turn(marked)
	check(r.pending.pattern==2 and r.resolve_telegraph(Vector2i(20,6)).damage==0,"dodging cross attack")
	check(not r.claim_reward("legion_edge",a.REWARD_CELL,true).size(),"no early reward")
	check(r.record_kill("legion_commander") and r.finished() and not r.reset(),"one completed raid cannot reset")
	check(r.claim_reward("legion_edge",a.REWARD_CELL,false).is_empty() and r.reward=="","capacity failure preserves claim")
	check(r.claim_reward("legion_ring",Vector2i.ZERO,true).is_empty(),"remote reward denied")
	var reward:=r.claim_reward("legion_ring",a.REWARD_CELL,true)
	check(reward.id=="legion_ring" and reward.count==1 and reward.gold==110 and reward.xp==200,"one real reward selection")
	check(r.claim_reward("legion_mail",a.REWARD_CELL,true).is_empty() and a.from_data(r.save_data()).reward=="legion_ring","claimed reward persists and no second reward")
	var abort:=a.new();abort.begin_wave(1,a.BELLS[1]);abort.record_kill("legion_raider_1")
	check(abort.reset() and abort.phase=="idle" and abort.defeated.is_empty() and not abort.gate_open(1),"abandonment resets incomplete waves")
	bad=abort.save_data();bad.reward="legion_edge"
	check(a.from_data(bad)==null,"forged early reward rejected")
	# Instantiate actual four-space native dungeon and verify grid + rigid
	# collision, not just the scenario's own data.
	var fort:=ExpeditionLegionFort.new()
	root.add_child(fort);fort.build()
	await physics_frame
	check(fort.grid.region.size==Vector2i(23,21) and fort.fort_gates.size()==3,"3D fortress built")
	check(not fort.grid.get_id_path(a.ARRIVAL,a.BELLS[1]).is_empty() and fort.grid.get_id_path(a.ARRIVAL,a.WAVES[1][0].cell).is_empty(),"safe entry accessible, first gate sealed")
	for c in a.COVER:check(fort.grid.is_point_solid(c),"cover cell physically blocked")
	var ray_a:=ExpeditionDungeon.cell_position(Vector2i(5,15))+Vector3.UP
	var ray_b:=ExpeditionDungeon.cell_position(Vector2i(5,13))+Vector3.UP
	var ray:=PhysicsRayQueryParameters3D.create(ray_a,ray_b)
	var hit:=fort.get_world_3d().direct_space_state.intersect_ray(ray)
	check(not hit.is_empty() and str(hit.collider.name).begins_with("FortGate"),"closed gate has actual collider")
	abort.begin_wave(1,a.BELLS[1]);fort.sync_encounter(abort,false)
	await physics_frame
	check(not fort.grid.get_id_path(a.ARRIVAL,a.WAVES[1][0].cell).is_empty() and fort.grid.get_id_path(a.ARRIVAL,a.PLATFORMS.shield).is_empty(),"first stage path only")
	hit=fort.get_world_3d().direct_space_state.intersect_ray(ray)
	check(hit.is_empty(),"open gate collider removed")
	for spec in a.WAVES[1]:abort.record_kill(spec.id)
	fort.sync_encounter(abort,false)
	await physics_frame
	check(not fort.grid.get_id_path(a.ARRIVAL,a.PLATFORMS.shield).is_empty() and not fort.grid.get_id_path(a.ARRIVAL,a.PLATFORMS.medic).is_empty(),"both defense stations reachable around cover")
	check(fort.grid.get_id_path(a.ARRIVAL,a.WAVES[3][0].cell).is_empty(),"boss hall unavailable before defense")
	abort.begin_wave(2,a.BELLS[2])
	fort.sync_encounter(abort,false)
	check(fort.platform_models.shield.rune.visible and fort.platform_models.medic.rune.visible,"physical station light activation")
	abort.use_platform("shield",a.PLATFORMS.shield)
	fort.sync_encounter(abort,false)
	check(not fort.platform_models.shield.rune.visible,"spent station visibly extinguishes")
	for spec in a.WAVES[2]:abort.record_kill(spec.id)
	fort.sync_encounter(abort,false)
	await physics_frame
	check(not fort.grid.get_id_path(a.ARRIVAL,a.WAVES[3][0].cell).is_empty() and not fort.grid.get_id_path(a.ARRIVAL,a.REWARD_CELL).is_empty(),"commander and reward reachable after waves")
	abort.begin_wave(3,a.BELLS[3])
	for i in range(3):abort.advance_boss_turn(marked)
	fort.sync_encounter(abort,false)
	check(fort.hazard_root.get_child_count()==5*abort.hazard_cells().size(),"visible exact warning cell overlays")
	abort.resolve_telegraph(Vector2i(20,6))
	fort.sync_encounter(abort,false)
	check(fort.hazard_root.get_child_count()==0,"resolved warning clears visual overlays")
	var cover_a:=ExpeditionDungeon.cell_position(Vector2i(13,4))+Vector3.UP
	var cover_b:=ExpeditionDungeon.cell_position(Vector2i(15,4))+Vector3.UP
	hit=fort.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(cover_a,cover_b))
	check(not hit.is_empty(),"real stone cover stops line of sight")
	var ids:Array=[]
	for entry in fort.interactables:ids.append(entry.id)
	check(ids.has("fort_guide") and ids.has("exit_legion_fort") and ids.has("fort_bell:1") and ids.has("fort_bell:2") and ids.has("fort_bell:3") and ids.has("fort_reward"),"actual interactable IDs exposed")
	abort.record_kill("legion_commander");fort.sync_encounter(abort,false)
	check(fort.reward_model.visible,"victory chest becomes visible")
	abort.claim_reward("legion_edge",a.REWARD_CELL,true);fort.sync_encounter(abort,false)
	check(not fort.reward_model.visible,"claimed chest cannot appear again")
	fort.queue_free()
	await process_frame
	print("LEGION FORT ",checks-failures," passed, ",failures," failed")
	quit(1 if failures>0 else 0)
