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
func hero_for(id:String)->ExpeditionState:
	var s:=ExpeditionState.new()
	s.new_hero("Путник","human","ranger")
	s.level=7
	s.gold=300
	for item in ["timber","ore","herb","potion","silverleaf"]:s.inventory[item]=20
	s.restore()
	s.travel("wilds")
	if ExpeditionStories.STORIES[id].region in ["highlands","moonwood"]:s.travel("highlands")
	if ExpeditionStories.STORIES[id].region=="moonwood":
		s.highland_quest=2
		s.travel("moonwood")
	return s
func run()->void:
	check(ExpeditionStories.STORIES.size()==6,"six authored adventures")
	for id in ExpeditionStories.STORIES:
		var s:=hero_for(id)
		var event:Dictionary=ExpeditionStories.STORIES[id]
		var opt:Dictionary=event.options[0]
		check(event.options.size()==2 and s.region==event.region,"two actual choices "+id)
		var before:=s.gold
		var clock:=s.world_minutes
		var old_inventory:=s.inventory.duplicate()
		var result:=ExpeditionStories.resolve(s,id,opt.id)
		check(not result.is_empty() and result.success,"safe material choice "+id)
		check(s.gold==before+opt.gold and s.world_minutes==clock+8,"reward/time exactly once "+id)
		for item in opt.cost:check(s.quantity(item)==int(old_inventory.get(item,0))-int(opt.cost[item]),"cost "+id+"/"+item)
		for item in opt.loot:check(s.quantity(item)==int(old_inventory.get(item,0))+int(opt.loot[item]),"loot "+id+"/"+item)
		var after:=s.save_data()
		check(ExpeditionStories.resolve(s,id,opt.id).is_empty() and not ExpeditionStories.can_resolve(s,id,event.options[1].id),"no duplicate or alternate claim "+id)
		check(s.save_data()==after and ExpeditionStories.valid(s.travel_stories,s),"record preserved "+id)
		var risky:=hero_for(id)
		var id2:String=event.options[1].id
		var die:=ExpeditionStories.roll(risky,id)
		check(die==ExpeditionStories.roll(risky,id) and die>=1 and die<=20,"stable d20 "+id)
		var result2:=ExpeditionStories.resolve(risky,id,id2)
		check(not result2.is_empty() and result2.roll==die,"real check "+id2)
		check(result2.success==(die+result2.bonus>=result2.dc),"check outcome "+id)
		check(ExpeditionStories.valid(risky.travel_stories,risky),"valid check record "+id)
	var s:=hero_for("broken_caravan")
	s.level=1
	s.inventory.erase("timber")
	check(not ExpeditionStories.can_resolve(s,"broken_caravan","repair"),"missing material")
	s.give("timber",2)
	s.inventory["potion"]=99
	check(not ExpeditionStories.can_resolve(s,"broken_caravan","repair"),"full bag prevents lost reward")
	s.inventory["potion"]=1
	s.region="frontier"
	check(not ExpeditionStories.can_resolve(s,"broken_caravan","repair"),"wrong region")
	s.travel("wilds")
	check(not ExpeditionStories.can_resolve(s,"lost_scout","aid"),"level requirement")
	s.level=3
	s.active_enemy="rat"
	check(not ExpeditionStories.can_resolve(s,"broken_caravan","repair"),"no story in turn combat")
	s.active_enemy=""
	check(not ExpeditionStories.can_resolve(s,"missing","repair"),"unknown story rejected")
	check(not ExpeditionStories.can_resolve(s,"broken_caravan","bogus"),"unknown choice rejected")
	var t:=hero_for("broken_caravan")
	t.hp=2
	for i in range(100):
		t.hero_name="Риск "+str(i)
		if ExpeditionStories.roll(t,"broken_caravan")+ExpeditionStories.bonus(t,"agility")<11:break
	var before_gold:=t.gold
	var result:=ExpeditionStories.resolve(t,"broken_caravan","salvage")
	check(not result.success and result.damage==1 and t.hp==1 and t.gold==before_gold,"failure non-fatal and no gold")
	var save:=t.save_data()
	var restored:=ExpeditionState.load_data(save)
	check(restored!=null and restored.travel_stories==t.travel_stories and not ExpeditionStories.can_resolve(restored,"broken_caravan","repair"),"schema15 persistent choice")
	var legacy:=save.duplicate(true);legacy.version=14;legacy.erase("travel_stories")
	var old:=ExpeditionState.load_data(legacy)
	check(old!=null and old.travel_stories.is_empty() and old.inventory==t.inventory,"schema14 migration retains inventory")
	var bad:=save.duplicate(true);bad.travel_stories.broken_caravan.roll=21
	check(ExpeditionState.load_data(bad)==null,"tampered dice rejected")
	bad=save.duplicate(true);bad.travel_stories.broken_caravan.success=true
	check(ExpeditionState.load_data(bad)==null,"contradictory result rejected")
	bad=save.duplicate(true);bad.travel_stories["fabricated"]={"choice":"repair","roll":0,"bonus":0,"success":true}
	check(ExpeditionState.load_data(bad)==null,"unknown record rejected")
	var portable:=ExpeditionSave.portable_code(t)
	check(ExpeditionSave.from_portable(portable)!=null,"portable format remains compatible")
	for region in ["wilds","highlands","moonwood"]:
		var id0:="broken_caravan" if region=="wilds" else "pass_beacon" if region=="highlands" else "moon_letter"
		var h:=hero_for(id0)
		var world:ExpeditionDungeon=ExpeditionWilds.new() if region=="wilds" else ExpeditionHighlands.new() if region=="highlands" else ExpeditionMoonwood.new()
		root.add_child(world)
		world.build()
		var entries:=ExpeditionStories.spawn(world,h)
		check(entries.size()==2,"two instantiated sites "+region)
		for id in entries:
			var entry:Dictionary=entries[id].entry
			var cell:=ExpeditionDungeon.world_cell(entry.pos)
			check(world.grid.region.has_point(cell) and not world.grid.is_point_solid(cell),"physical walkable site "+id)
			check(absf(entry.pos.y-world.ground_height(entry.pos))<.001,"prop placed on terrain "+id)
			check(entries[id].root.get_child_count()>1,"volumetric prop "+id)
			check(not entries[id].root.get_meta("resolved"),"unresolved visible "+id)
		world.queue_free()
		await process_frame
	var app:Node=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(app)
	await process_frame
	app.save_enabled=false
	# The dedicated audio suite covers actual playback. Avoid asynchronous
	# Ogg mixer teardown racing this gameplay-only headless check.
	app.sfx.enabled=false
	var live:=hero_for("broken_caravan")
	app.start(live)
	await physics_frame
	check(app.story_models.has("broken_caravan"),"real game scene contains caravan")
	var pos:Vector3=app.story_models.broken_caravan.entry.pos
	app.player.position=pos+Vector3(1.1,.9,0)
	await physics_frame
	check(app.at_story("broken_caravan"),"real proximity and line of sight")
	var first_mob:ExpeditionWildMob=(app.dungeon as ExpeditionWilds).field_mobs[0]
	var old_pos:=first_mob.position
	var old_engaged:=first_mob.hero_engaged
	first_mob.position=app.player.position+Vector3(2,0,0)
	first_mob.hero_engaged=true
	check(not app.at_story("broken_caravan"),"engaged nearby monster prevents event transaction")
	first_mob.position=old_pos
	first_mob.hero_engaged=old_engaged
	app.action("interact")
	check(app.panel_id=="story:broken_caravan" and app.hud.service_open,"real E opens dialogue")
	app.action("story_choice:broken_caravan:repair")
	check(live.travel_stories.has("broken_caravan") and app.story_models.broken_caravan.root.get_meta("resolved"),"real dialogue mutates once and updates prop")
	var gold:=live.gold
	app.action("story_choice:broken_caravan:repair")
	check(live.gold==gold,"repeated action has no reward")
	app.hud.close_service()
	app.action("story_journal")
	check(app.panel_id=="story_journal" and app.hud.service_open,"journal reachable")
	app.queue_free()
	# Let pending HUD/audio/effect tweens and renderer resource frees settle
	# before quitting, including under concurrent headless CI load.
	for i in range(12):await process_frame
	print("STORY TESTS: %d/%d passed"%[checks-failures,checks])
	quit(1 if failures else 0)
