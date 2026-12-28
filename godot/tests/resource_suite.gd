extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,label:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",label)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Рудокоп","human","warrior")
	check(s.harvest() and not s.harvest(),"flowers by hand; no double loot")
	check(s.resource_remaining("herbs")==180,"flower cooldown")
	s.advance_world(179)
	check(not s.harvest(),"cannot collect before expiry")
	s.advance_world(1)
	check(s.harvest(),"flowers regrow")
	check(not s.gather_resource("wild_stone_a"),"region constraint")
	s.travel("wilds")
	check(s.gather_resource("wild_stone_a") and s.quantity("stone_chunk")==2,"loose stones by hand")
	check(s.gather_resource("wild_branch_a") and s.quantity("timber")==2,"fallen branches by hand")
	check(not s.gather_resource("wild_ore_a") and not s.gather_resource("wild_silver_a"),"tools are mandatory")
	check(s.buy("pickaxe") and s.buy("herbal_knife") and s.buy("hatchet"),"tools bought from merchant")
	check(s.gather_resource("wild_ore_a") and s.gather_resource("wild_silver_a"),"correct tools unlock ore and silverleaf")
	check(not s.gather_resource("wild_ore_a"),"ore cooldown")
	var tree:=ExpeditionBuildRules.TREES[0]
	check(s.break_natural(tree) and not s.break_natural(tree),"tree once until regrowth")
	var key:=ExpeditionBuildRules.cell_key(tree)
	var loaded:=ExpeditionSave.from_portable(ExpeditionSave.portable_code(s))
	check(loaded!=null and loaded.resource_remaining("wild_ore_a")==480 and loaded.world_destroyed.has(key),"cooldowns portable")
	check(not loaded.regrow_natural(tree),"tree cannot regrow early")
	loaded.advance_world(900)
	check(loaded.regrow_natural(tree) and not loaded.world_destroyed.has(key),"tree regrowth after due time")
	check(loaded.gather_resource("wild_ore_a"),"ore fully returns")
	var bad:=s.save_data()
	bad.resource_ready["unknown"]=123
	check(ExpeditionState.load_data(bad)==null,"unknown node rejected")
	bad=s.save_data();bad.resource_ready["wild_ore_a"]=s.world_minutes+481
	check(ExpeditionState.load_data(bad)==null,"impossible timer rejected")
	var old:=s.save_data();old.version=7;old.erase("resource_ready")
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:old.enemy_hp.erase(legacy_id)
	var migrated:=ExpeditionState.load_data(old)
	check(migrated!=null and migrated.world_destroyed.has(key) and migrated.resource_remaining("natural:"+key)>0,"v7 migration preserves harvested trees")
	var rp:=ExpeditionState.new();rp.new_hero("Рудокоп","human","warrior")
	rp.travel("wilds")
	check(not rp.break_natural(tree) and not rp.gather_by_ally("guardian",tree),"no tool bypass from companion")
	rp.give("stone_chunk",3);rp.give("timber",2)
	check(rp.craft("pickaxe") and not rp.craft("pickaxe"),"craft starter tool from loose material")
	# Actual scene: resource exists, E uses it, depleted mesh disappears;
	# timer restores the same model without duplicated nodes.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Герой","human","warrior")
	game.state.travel("wilds");game.start(game.state)
	await physics_frame
	var area:ExpeditionWilds=game.dungeon
	check(area.gather_models.size()==ExpeditionResources.WILD_NODES.size(),"all wilderness resources instantiated")
	var pos:=area.cell_position(ExpeditionResources.WILD_NODES.wild_stone_a[1])
	game.player.position=pos+Vector3(-1.3,.9,0)
	await physics_frame
	game.action("interact")
	check(game.state.quantity("stone_chunk")==2 and not area.gather_models.wild_stone_a.visible,"actual E harvest hides model")
	game.state.advance_world(240);game.update_resources()
	check(area.gather_models.wild_stone_a.visible,"live model respawns")
	game.state.give("hatchet")
	check(game.state.break_natural(tree),"tree tool requirement")
	area.remove_structure(ExpeditionBuildRules.cell_key(tree))
	game.state.advance_world(900)
	# Actor position remains far from the tree.
	game.update_resources()
	check(area.structures.has(key) and area.grid.is_point_solid(tree),"regrowth restores structure collision")
	game.queue_free();await process_frame
	print("RESOURCE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
