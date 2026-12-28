extends SceneTree
var checks:=0
var failures:=0
const STAMP:=1700000000

func check(ok:bool,label:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",label)

func _initialize()->void:
	call_deferred("run")

func run()->void:
	var hero:=ExpeditionState.new()
	hero.new_hero("Ремесленник","human","warrior")
	var craft:=hero.crafting
	check(ExpeditionCrafting.ROLES.size()==6 and ExpeditionCrafting.RECIPES.size()==43,"six professions and 43 recipes")
	for role in ExpeditionCrafting.ROLES:
		check(craft.rank(role)==1 and craft.experience(role)==0 and craft.recipes_for(role).size()>=7,"independent novice: "+role)
	var valid_catalog:=true
	for id in ExpeditionCrafting.RECIPES:
		var recipe:Dictionary=ExpeditionCrafting.RECIPES[id]
		if not ExpeditionState.ITEMS.has(recipe.output) or recipe.need.has(recipe.output):valid_catalog=false
		for ingredient in recipe.need:
			if not ExpeditionState.ITEMS.has(ingredient) or ExpeditionState.ITEMS[ingredient].type!="material":valid_catalog=false
	check(valid_catalog,"all 43 recipes resolve actual inventory IDs, use materials only, and do not self-duplicate")
	for id in ExpeditionCrafting.ITEMS:
		check(ExpeditionState.ITEMS.get(id,{})==ExpeditionCrafting.ITEMS[id],"authoritative item definition: "+id)
	check(not craft.craft("smith","river_plate",hero),"rank gate")
	check(not craft.craft("cook","smelt_iron",hero),"role mismatch")
	check(not craft.craft("smith","smelt_iron",hero),"insufficient materials")
	hero.inventory.ore=80
	hero.inventory.timber=80
	check(craft.craft("smith","smelt_iron",hero),"raw ore processing")
	check(hero.quantity("ore")==78 and hero.quantity("timber")==79 and hero.quantity("iron_ingot")==2 and craft.experience("smith")==4,"atomic actual material transaction")
	var prior_inv:Dictionary=hero.inventory.duplicate()
	hero.active_enemy="slime"
	check(not craft.craft("smith","smelt_iron",hero) and hero.inventory==prior_inv and craft.experience("smith")==4,"crafting while fighting rejected")
	hero.active_enemy=""
	hero.inventory.iron_ingot=98
	prior_inv=hero.inventory.duplicate()
	check(not craft.craft("smith","smelt_iron",hero) and hero.inventory==prior_inv and craft.experience("smith")==4,"capacity failure preserves ingredients and profession XP")
	hero.inventory.iron_ingot=2
	for i in range(9):craft.craft("smith","smelt_iron",hero)
	check(craft.rank("smith")==2 and craft.experience("smith")==40 and craft.variety("smith")==1,"grind alone cannot unlock advanced tier")
	check(craft.craft("smith","forge_knife",hero) and craft.rank("smith")==3,"varied successful crafts unlock higher rank")
	check(craft.rank("jeweler")==1 and craft.rank("cook")==1,"no cross-skill XP")
	check(craft.craft("smith","steel_blank",hero),"rank two ingredient unlock")
	check(craft.craft("smith","steel_blank",hero),"repeated learned recipe valid")
	var snapshot:=craft.save_data()
	check(ExpeditionCrafting.from_data(snapshot)!=null,"reachable craft history round-trip")
	var invalid:=craft.save_data()
	invalid.crafts["river_plate"]=1
	check(ExpeditionCrafting.from_data(invalid)==null,"cannot forge rank-five history using its own XP")
	invalid=craft.save_data();invalid.crafts["unlisted"]=1
	check(ExpeditionCrafting.from_data(invalid)==null,"unknown recipe rejected")
	invalid=craft.save_data();invalid.crafts["forge_knife"]=201
	check(ExpeditionCrafting.from_data(invalid)==null,"craft count bound")
	invalid=craft.save_data();invalid.crafts["forge_knife"]=1.5
	check(ExpeditionCrafting.from_data(invalid)==null,"fractional recipe count rejected")
	invalid=craft.save_data();invalid.crafts["forge_knife"]=0
	check(ExpeditionCrafting.from_data(invalid)==null,"invalid zero count rejected")
	# Every specialist can reach mastery with finite, varied apprentice work.
	# Supply fixtures represent materials already gathered by the hero; actual
	# crafting calls still consume them and require the role/tier.
	for role in ExpeditionCrafting.ROLES:
		var apprentice:=ExpeditionState.new()
		apprentice.new_hero("Мастер","human","warrior")
		var skill:=apprentice.crafting
		if ExpeditionCrafting.MENTORS.has(role):
			apprentice.travel("frontier")
			skill.accept_training(role,apprentice)
			for ingredient in ExpeditionCrafting.RECIPES[ExpeditionCrafting.MENTORS[role].recipe].need:
				apprentice.inventory[ingredient]=99
			skill.finish_training(role,apprentice)
		var attempted:Dictionary={}
		var all_ok:=true
		for _cycle in range(10):
			for id in skill.recipes_for(role):
				var recipe:Dictionary=ExpeditionCrafting.RECIPES[id]
				if int(recipe.rank)>skill.rank(role):continue
				for ingredient in recipe.need:
					apprentice.inventory[ingredient]=99
				apprentice.inventory.erase(recipe.output)
				if not skill.craft(role,id,apprentice):all_ok=false
				attempted[id]=true
		check(all_ok and skill.rank(role)==5 and attempted.size()==skill.recipes_for(role).size(),"all recipes and mastery reachable: "+role)
		check(ExpeditionCrafting.from_data(skill.save_data())!=null,"master history validates: "+role)
	# Jeweler handles naturally gathered stone/ore and smithing intermediates.
	hero.inventory.stone_chunk=40
	hero.travel("frontier")
	check(craft.accept_training("jeweler",hero) and craft.finish_training("jeweler",hero),"real apprenticeship with first mineral powder")
	for i in range(2):check(craft.craft("jeweler","gem_powder",hero),"stone becomes mineral powder")
	check(craft.craft("jeweler","polished_gem",hero) and craft.rank("jeweler")==2,"one stone recipe complements another")
	check(craft.craft("jeweler","copper_band",hero),"cross-profession ring uses actual iron ingot")
	var base_atk:int=hero.stats().atk
	check(hero.equip("copper_band") and hero.accessory=="copper_band" and hero.stats().atk==base_atk+1,"accessory changes stats in a separate slot")
	check(hero.weapon=="mace" and hero.armor=="","accessory does not replace weapon or armor")
	var base_def:int=hero.stats().def
	hero.give("ward_ring")
	check(hero.equip("ward_ring") and hero.stats().atk==base_atk and hero.stats().def==base_def+2,"switching accessory replaces, not stacks, the bonus")
	check(hero.equip("copper_band"),"switching back restores the original bonus")
	check(not hero.sell("copper_band"),"last equipped ring cannot be sold")
	hero.region="wilds"
	hero.buildings["40,15"]="storehouse"
	hero.storage["40,15"]={}
	check(not hero.storage_transfer("40,15","copper_band",1,true),"last equipped ring cannot be deposited")
	hero.give("copper_band")
	check(hero.storage_transfer("40,15","copper_band",1,true) and hero.quantity("copper_band")==1 and hero.storage["40,15"].copper_band==1,"spare equipped item may be deposited")
	hero.region="dungeon"
	var saved:=hero.save_data()
	var restored:=ExpeditionState.load_data(saved)
	check(restored!=null and restored.accessory=="copper_band" and restored.crafting.experience("jeweler")==hero.crafting.experience("jeweler"),"v10 campaign saves preserve accessory and profession")
	var bad:=saved.duplicate(true);bad.accessory="mace"
	check(ExpeditionState.load_data(bad)==null,"wrong item type rejected for accessory slot")
	bad=saved.duplicate(true);bad.inventory.erase("copper_band")
	check(ExpeditionState.load_data(bad)==null,"equipped ring must actually exist")
	bad=saved.duplicate(true);bad.crafting.crafts["sun_pendant"]=1
	check(ExpeditionState.load_data(bad)==null,"impossible craft progression rejected through campaign loader")
	# NPC schema1 migration retains both old workshops and initializes four.
	var npc:=ExpeditionNpcSimulation.new()
	npc.advance(720)
	var legacy_npc:=npc.save_data(STAMP)
	legacy_npc.schema=1
	for role in ["leatherworker","woodworker","jeweler","cook"]:legacy_npc.artisans.erase(role)
	var migrated:=ExpeditionNpcSimulation.from_data(legacy_npc,STAMP)
	check(migrated!=null and migrated.artisans.smith==npc.artisans.smith and migrated.artisans.herbalist==npc.artisans.herbalist,"old NPC workshops preserved")
	check(migrated!=null and migrated.artisans.size()==6 and migrated.available("cook").is_empty(),"four new workshops initialize safely")
	var old_hero:=ExpeditionState.new()
	old_hero.new_hero("Ветеран","human","warrior")
	var legacy:=old_hero.save_data()
	legacy.version=9;legacy.erase("crafting");legacy.erase("accessory");legacy.npc_sim=legacy_npc
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:legacy.enemy_hp.erase(legacy_id)
	var legacy_restored:=ExpeditionState.load_data(legacy)
	check(legacy_restored!=null and legacy_restored.accessory=="" and legacy_restored.crafting.rank("smith")==1 and legacy_restored.npc_sim.artisans.size()==6,"campaign v9 migration includes old NPC data")
	var first_products:={"leatherworker":"trail_leathers","woodworker":"forest_wand","jeweler":"copper_band","cook":"trail_ration"}
	for role in first_products:
		check(npc.available(role).has(first_products[role]) and npc.stock_count(role,first_products[role])>0,"new NPC independently develops stock: "+role)
	hero.region="frontier"
	hero.gold=1000
	hero.npc_sim=npc
	var price:int=ExpeditionCrafting.ITEMS.trail_ration.price
	var stock:=npc.stock_count("cook","trail_ration")
	check(npc.purchase("cook","trail_ration",hero) and hero.gold==1000-price and hero.quantity("trail_ration")==1 and npc.stock_count("cook","trail_ration")==stock-1,"new NPC transaction updates finite stock")
	hero.hp=1;hero.mp=0
	check(ExpeditionCrafting.apply_supply("trail_ration",hero) and hero.hp==25 and hero.mp==4 and hero.quantity("trail_ration")==0,"new food has real capped effect")
	check(not ExpeditionCrafting.apply_supply("trail_ration",hero),"supply cannot be consumed twice")
	# Actual altar and artisan UI integrations, not only direct state methods.
	var scene:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	scene.save_enabled=false
	scene.sfx.enabled=false
	scene.new_game("Тест ремёсел","human","warrior")
	scene.state.inventory.timber=10
	scene.open_panel("altar")
	scene.handle_service("prof_role:woodworker")
	scene.handle_service("prof_craft:woodworker:plane_board")
	check(scene.state.quantity("planks")==0 and scene.state.quantity("timber")==10,"altar cannot skip woodworker apprenticeship")
	scene.state.inventory.herb=10
	check(scene.state.travel("frontier"),"River Harbour reachable for apprentices")
	scene.start(scene.state)
	await physics_frame
	for role in ["leatherworker","woodworker","jeweler","cook"]:
		var present:bool=scene.dungeon.npcs.has(role)
		check(present,"physical town NPC exists: "+role)
		if not present:continue
		var point:Vector3=scene.dungeon.npcs[role].node.position
		var cell:=ExpeditionDungeon.world_cell(point)
		check(not scene.dungeon.grid.get_id_path(Vector2i(3,10),cell).is_empty(),"town workshop accessible through its actual grid: "+role)
		scene.hud.close_service()
		scene.player.position=point+Vector3(-1.3,.9,0)
		await physics_frame
		scene.action("interact")
		check(scene.panel_id==role and scene.hud.service_open,"actual proximity-based NPC interaction: "+role)

	scene.open_panel("woodworker")
	scene.handle_service("prof_accept:woodworker")
	scene.handle_service("prof_finish:woodworker")
	check(scene.state.quantity("planks")==3 and scene.state.quantity("timber")==8 and scene.state.crafting.experience("woodworker")==4,"actual woodworker apprenticeship")
	scene.open_panel("cook")
	scene.handle_service("prof_accept:cook")
	scene.handle_service("prof_finish:cook")
	check(scene.state.quantity("herb_spice")==1 and scene.state.crafting.experience("cook")==5,"actual cook workshop practical lesson")
	scene.state.advance_world(720)
	scene.state.gold=100
	scene.handle_service("artisan_buy:trail_ration")
	check(scene.state.quantity("trail_ration")==1,"actual new artisan purchase action")
	scene.state.hp=1
	check(scene.outside_use("trail_ration") and scene.state.hp==25,"actual food use path")
	scene.state.give("copper_band")
	scene.open_panel("inventory")
	scene.handle_service("equip:copper_band")
	check(scene.state.accessory=="copper_band","actual inventory equip slot path")
	scene.queue_free()
	await process_frame
	print("CRAFTING TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
