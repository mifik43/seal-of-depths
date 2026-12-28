extends SceneTree
const Rules=preload("res://scripts/pet_rules.gd")
const Pet=preload("res://scripts/pet_actor.gd")
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:call_deferred("run")

func pure()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Лесник","human","ranger")
	var book:=Rules.fresh()
	check(Rules.validate(book)==book and Rules.active_id(book)=="","new empty valid pet catalogue")
	s.give("dried_meat",4)
	s.level=2
	check(not Rules.can_tame(s,book,"wolf","wolf",4,10),"wrong region cannot tame")
	s.region="wilds"
	check(not Rules.can_tame(s,book,"wolf","ram",4,10),"nearby species must match")
	check(not Rules.can_tame(s,book,"wolf","wolf",9,10),"wolf needs real weakening")
	check(not Rules.can_tame(s,book,"wolf","wolf",0,10),"cannot tame dead animal")
	check(Rules.tame(s,book,"wolf","wolf",5,10) and s.quantity("dried_meat")==2,"wolf bond costs exactly two portions")
	check(not Rules.tame(s,book,"wolf","wolf",5,10) and s.quantity("dried_meat")==2,"cannot duplicate tame")
	check(Rules.active_id(book)=="wolf" and Rules.rank(book,"wolf")==1,"first pet automatically active")
	check(not Rules.select_pet(book,"wisp") and not Rules.select_pet(book,"exploit"),"unowned/unknown pet rejected")
	check(Rules.act(s,book,"guard",10).is_empty(),"wolf cannot use guard skill")
	check(Rules.act(s,book,"attack",1).is_empty(),"no final blow")
	var attack:=Rules.act(s,book,"attack",3)
	check(attack.amount==2 and book.roster.wolf.energy==88,"attack limited to nonlethal damage and consumes energy")
	for i in range(10):Rules.act(s,book,"attack",10)
	check(book.roster.wolf.energy==4 and Rules.act(s,book,"attack",10).is_empty(),"finite action energy")
	check(Rules.feed(s,book,"wolf") and book.roster.wolf.energy==40 and s.quantity("dried_meat")==1,"one food replenishes energy")
	for i in range(3):Rules.gain_victory(book)
	check(Rules.rank(book,"wolf")==2 and book.roster.wolf.xp==30,"pet levels only through actual victory hook")
	check(Rules.rename_pet(book,"wolf","Туман") and not Rules.rename_pet(book,"wolf","[url]") and not Rules.rename_pet(book,"wolf","\n"),"safe Unicode nickname")
	s.level=4;s.region="highlands";s.give("herb",3)
	var herb_before:=s.quantity("herb")
	check(Rules.tame(s,book,"ram","ram",10,10) and s.quantity("herb")==herb_before-3,"ram can be befriended unharmed")
	check(Rules.active_id(book)=="wolf" and Rules.select_pet(book,"ram"),"only one selected, second remains bonded")
	check(Rules.act(s,book,"guard",1).is_empty(),"guard not spent for negligible attack")
	var guard:=Rules.act(s,book,"guard",10)
	check(guard.amount==3 and book.roster.ram.energy==86,"guard reduces bounded damage with limited energy")
	s.level=6;s.give("frost_shard")
	check(Rules.tame(s,book,"wisp","wisp",10,20) and Rules.select_pet(book,"wisp") and s.quantity("frost_shard")==0,"wisp requires level, matching region, shard and weakening")
	s.hp=s.stats().hp
	check(Rules.act(s,book,"heal").is_empty(),"cannot heal full health")
	s.hp=5
	check(Rules.act(s,book,"heal").amount==5 and s.hp==10 and book.roster.wisp.energy==82,"support heals in bounded steps")
	check(Rules.validate(JSON.parse_string(JSON.stringify(book)))==book,"strict JSON persistence round trip")
	for invalid in ["overflow","unowned_selected","markup","extra","negative"]:
		var corrupt:=book.duplicate(true)
		match invalid:
			"overflow":corrupt.roster.ram.energy=101
			"unowned_selected":corrupt.roster.wisp.owned=false
			"markup":corrupt.roster.ram.name="<b>"
			"extra":corrupt.roster.wolf.extra=1
			"negative":corrupt.roster.ram.xp=-1
		check(Rules.validate(corrupt).is_empty(),"reject "+invalid)
	check(Rules.select_pet(book,"") and Rules.active_id(book)=="" and Rules.act(s,book,"attack",5).is_empty(),"dismissed pets do not assist")

func run()->void:
	pure()
	var world:=ExpeditionDungeon.new();root.add_child(world);world.build()
	var player:=ExpeditionPlayer.new();world.add_child(player);player.build();player.set_physics_process(false)
	var chosen:Array[Vector2i]=[]
	for x in range(world.grid.region.position.x,world.grid.region.end.x):
		for z in range(world.grid.region.position.y,world.grid.region.end.y):
			var c:=Vector2i(x,z)
			if not world.grid.is_point_solid(c):
				if chosen.is_empty():chosen.append(c)
				elif chosen.size()==1 and c.distance_to(chosen[0])>=2 and c.distance_to(chosen[0])<=4 and world.grid.get_id_path(chosen[0],c).size()>2:chosen.append(c)
	var origin:=ExpeditionDungeon.cell_position(chosen[0])
	var end:=ExpeditionDungeon.cell_position(chosen[1])
	player.position=end+Vector3.UP*.9
	var pet:=Pet.new();world.add_child(pet);pet.setup("wolf",world,origin)
	await physics_frame
	check(pet.collision_layer==0 and pet.collision_mask==1 and pet.rig.legs.size()==4,"real wolf is articulated and does not obstruct player")
	var start_distance:=pet.position.distance_to(player.position)
	var safe:=true
	for i in range(180):
		await physics_frame
		pet.update_motion(1.0/60,player,true,false)
		if not pet.valid_cell(ExpeditionDungeon.world_cell(pet.position)):safe=false
	check(pet.position.distance_to(player.position)<start_distance-1.0,"pet traverses actual dungeon toward hero")
	check(safe,"path avoids wall cells")
	var old:=pet.position
	pet.update_motion(.1,player,true,true)
	check(pet.position==old,"paused pet does not walk")
	pet.animate_action("attack")
	for i in range(10):await process_frame
	check(pet.action_pose>0,"visible action animation")
	for id in ["ram","wisp"]:
		var animal:=Pet.new();world.add_child(animal);animal.setup(id,world,end)
		check(not animal.rig.is_empty() and animal.model.get_child_count()>0,"actual "+id+" mesh rig")
		animal.update_motion(.1,player,false,false)
		check(not animal.visible,"inactive "+id+" hidden")
	world.queue_free();await process_frame
	print("PET TESTS: %d/%d PASS"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
