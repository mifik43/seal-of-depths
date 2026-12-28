extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func win(p:ExpeditionParty,target:String,positions:Dictionary)->bool:
	if not p.enter(1,target,positions,0):
		return false
	p.monsters[target]=1
	for i in range(25):
		if p.combat=="":
			break
		p.act(p.turn_id,"attack","",p.epoch,positions,i+1)
	return p.monsters[target]==0
func pure()->void:
	var p:=ExpeditionParty.new()
	p.rng.seed=42
	p.add(1,"warrior")
	p.add(2,"cleric")
	p.add(3,"mage")
	var g:=Vector2(48,20)
	check(not ExpeditionNetworkRules.walkable(g) and ExpeditionNetworkRules.walkable(g,true),"physical chapter gate closed/open")
	check(ExpeditionNetworkRules.move(Vector2(45.4,20),Vector2.RIGHT,0.1).x<45.8,"closed gate movement blocks crossing")
	var pos:Dictionary={1:ExpeditionParty.CAMP,2:ExpeditionParty.CAMP,3:Vector2(4,4)}
	check(not p.act(1,"chapter","",0,pos,0),"chapter cannot skip first expedition")
	p.act(1,"quest","",0,pos,0)
	pos[1]=ExpeditionParty.ENCOUNTERS.wraith.cell
	check(not p.enter(1,"wraith",pos,0),"second chapter enemy cannot be attacked early")
	for target in ExpeditionParty.CHAPTER_ONE:
		pos[1]=ExpeditionParty.ENCOUNTERS[target].cell
		pos[2]=pos[1]
		check(win(p,target,pos),"first chapter encounter "+target)
	check(p.quest==2,"first chapter remains compatible")
	pos[1]=ExpeditionParty.SHRINE
	pos[2]=pos[1]
	check(not p.act(1,"chapter","",0,pos,0),"first reward required for opening")
	check(p.act(1,"claim","",0,pos,0) and p.act(1,"chapter","",0,pos,0),"first reward opens actual gate")
	check(p.act(2,"claim","",0,pos,0),"other participant can still claim first reward")
	pos[1]=ExpeditionParty.MOON_RUNE
	check(not p.act(1,"rune","moon",0,pos,0),"wrong rune order denied")
	pos[1]=ExpeditionParty.SUN_RUNE
	check(p.act(1,"rune","sun",0,pos,0),"sun rune activated")
	check(not p.act(1,"rune","moon",0,pos,0),"cannot remotely activate moon rune")
	pos[2]=ExpeditionParty.MOON_RUNE
	check(p.act(2,"rune","moon",0,pos,0),"second hero solves shared puzzle")
	pos[1]=ExpeditionParty.ENCOUNTERS.dragon.cell
	check(not p.enter(1,"dragon",pos,0),"dragon requires both guardians")
	for target in ["wraith","guardian","dragon"]:
		pos[1]=ExpeditionParty.ENCOUNTERS[target].cell
		pos[2]=pos[1]
		check(win(p,target,pos),"second chapter encounter "+target)
	check(p.quest==4 and p.heroes[1].deep_completed and not p.heroes[3].deep_completed,"only final-battle participants eligible")
	pos[1]=ExpeditionParty.DEEP_SHRINE
	pos[2]=pos[1]
	pos[3]=pos[1]
	check(p.act(1,"claim_blade","",0,pos,1) and not p.act(1,"claim_armor","",0,pos,2),"one exclusive reward per expedition")
	check(p.act(2,"claim_armor","",0,pos,1) and not p.act(3,"claim_blade","",0,pos,1),"different party reward, spectator denied")
	check(p.heroes[1].inventory.deep_blade==1 and p.heroes[2].inventory.deep_armor==1 and p.heroes[1].deep_victories==1,"unique loot and progression")
	var old:=ExpeditionParty.fresh("warrior")
	old.erase("deep_victories")
	var migrated:=ExpeditionParty.new()
	check(migrated.add(1,"warrior",old) and migrated.heroes[1].deep_victories==0,"0.4 characters migrate without lost gold")
	var exchange:=ExpeditionExchange.new()
	p.heroes[1].inventory.iron=2
	p.heroes[2].gold=100
	p.heroes[1].gold=50
	pos[1]=ExpeditionParty.CAMP
	pos[2]=pos[1]
	pos[3]=pos[1]
	var auth:Dictionary={1:true,2:true}
	check(not exchange.offer(p,1,3,"iron",5,pos,auth,0),"guests cannot trade")
	check(not exchange.offer(p,1,2,"iron",101,pos,auth,0),"cannot offer price greater than buyer funds")
	check(exchange.offer(p,1,2,"iron",5,pos,auth,0),"authenticated adjacent offer")
	check(p.heroes[1].gold==50 and p.heroes[1].inventory.iron==2,"offer itself does not mutate assets")
	check(exchange.for_member(3,0).is_empty() and exchange.for_member(2,0).size()==1,"offer not shown to spectator")
	check(not exchange.accept(p,1,1,pos,auth,1) and not exchange.accept(p,3,1,pos,auth,1),"only recipient can accept")
	check(exchange.accept(p,2,1,pos,auth,1),"recipient accepts exact offer id")
	check(p.heroes[1].inventory.iron==1 and p.heroes[2].inventory.iron>=1 and p.heroes[1].gold==55 and p.heroes[2].gold==95,"item and price transfer atomically")
	check(not exchange.accept(p,2,1,pos,auth,2),"replay cannot duplicate gold")
	check(exchange.offer(p,1,2,"iron",0,pos,auth,3) and not exchange.accept(p,2,2,pos,auth,45004),"offer expires")
	check(exchange.offer(p,1,2,"iron",0,pos,auth,45005),"new gift offer")
	pos[2]=Vector2(4,4)
	check(not exchange.accept(p,2,3,pos,auth,45006),"accept rechecks camp proximity")
	pos[2]=pos[1]
	check(exchange.offer(p,1,2,"iron",0,pos,auth,45007),"another offer")
	exchange.cancel_member(1)
	check(not exchange.accept(p,2,4,pos,auth,45008),"disconnect invalidates offer")
	p.heroes[1].weapon="deep_blade"
	check(not exchange.offer(p,1,2,"deep_blade",0,pos,auth,45009),"equipped item cannot be offered")
func wait_for(predicate:Callable,seconds:float=4.0)->bool:
	var deadline:=Time.get_ticks_msec()+int(seconds*1000)
	while Time.get_ticks_msec()<deadline:
		if predicate.call():
			return true
		await create_timer(0.05).timeout
	return false
func client(key:String,room:String)->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var n:Node3D=scene.instantiate()
	root.add_child(n)
	n.room_field.text=room
	n.key_field.text=key
	n.connect_account("login")
	return n
func walk(nodes:Array,target:Vector2,seconds:float=22.0)->bool:
	# Follow axis-aligned open corridors with genuine server movement.
	var deadline:=Time.get_ticks_msec()+int(seconds*1000)
	while Time.get_ticks_msec()<deadline:
		var arrived:=true
		for n in nodes:
			n.send_clock=-999
			var p:Vector2=n.local_pos()
			var x:=0 if absf(p.x-target.x)<0.6 else (1 if p.x<target.x else -1)
			var z:=0 if absf(p.y-target.y)<0.6 else (1 if p.y<target.y else -1)
			if x!=0 or z!=0:
				arrived=false
			n.peer.send_text(JSON.stringify({"type":"input","x":x,"z":z}))
		if arrived:
			return true
		await create_timer(0.10).timeout
	return false
func fight(nodes:Array,target:String)->bool:
	var a:Node3D=nodes[0]
	a.send_action("engage")
	if not await wait_for(func():return a.adventure.get("combat","")==target):
		return false
	for i in range(35):
		if int(a.adventure.get("monsters",{}).get(target,1))==0:
			return true
		var actor:Node3D=null
		for n in nodes:
			if int(a.adventure.get("turn",-1))==n.own_id:
				actor=n
		if actor==null:
			return false
		var epoch:int=actor.adventure.get("epoch",-1)
		actor.send_action("skill" if int(actor.my_hero.get("mp",0))>=6 else "attack")
		if not await wait_for(func():return int(actor.adventure.get("epoch",-1))!=epoch,2.0):
			return false
	return false
func run()->void:
	pure()
	var base:=OS.get_environment("SEAL_ACCOUNT_STORE")
	if base.is_empty():
		printerr("SEAL_ACCOUNT_STORE is required")
		quit(1)
		return
	var path:=base+".chapter"
	var store:=ExpeditionAccountStore.new(path)
	var keys:Array=[]
	for i in range(2):
		var key:=store.register()
		keys.append(key)
		var digest:=store.authenticate(key)
		store.create_hero(digest,0,["Радан","Мира"][i],["warrior","cleric"][i])
		var h:Dictionary=store.accounts[digest][0].hero
		h.level=10
		h.hp=ExpeditionParty.ROLES[h.role].hp+54
		h.mp=ExpeditionParty.ROLES[h.role].mp+36
		h.gold=100
		h.inventory={"steel_sword":1,"chainmail":1,"iron":2}
		h.weapon="steel_sword"
		h.armor="chainmail"
	store.flush()
	OS.set_environment("SEAL_ACCOUNT_STORE",path)
	var host:=ExpeditionNetworkHost.new()
	root.add_child(host)
	var a:=client(keys[0],"CAMPAIGN")
	var b:=client(keys[1],"CAMPAIGN")
	check(await wait_for(func():return a.account_ready and b.account_ready),"two actual account clients authenticate")
	if not a.account_ready or not b.account_ready:
		quit(1)
		return
	a.join_character()
	b.join_character()
	check(await wait_for(func():return a.joined and b.joined and a.my_hero.has("inventory") and b.my_hero.has("inventory")),"both owned heroes join")
	if not a.joined or not b.joined:
		quit(1)
		return
	check(await walk([a,b],ExpeditionParty.CAMP),"both walk to camp")
	a.send_action("quest")
	check(await wait_for(func():return int(a.adventure.get("quest",0))==1),"campaign starts via real client")
	for i in range(a.inventory_field.item_count):
		if a.inventory_field.get_item_metadata(i)=="iron":
			a.inventory_field.select(i)
	a.trade_price.value=7
	a.trade_send("offer")
	check(await wait_for(func():return not b.trade_offers.is_empty()),"actual offer arrives for buyer")
	b.trade_send("accept")
	check(await wait_for(func():return int(a.my_hero.get("gold",0))==107 and int(b.my_hero.get("gold",0))==93),"actual trade gold transfer")
	check(int(a.my_hero.inventory.iron)==1 and int(b.my_hero.inventory.iron)==3,"actual shared item transfer")
	var reader:=ExpeditionAccountStore.new(path)
	check(reader.healthy and reader.load_hero(reader.authenticate(keys[0]),0).hero.gold==107 and reader.load_hero(reader.authenticate(keys[1]),0).hero.inventory.iron==3,"trade persisted to both accounts in one file")
	# Actual server traversal across the expanded map. First move through
	# the center corridor to the western strip, then north to the first enemy.
	check(await walk([a,b],Vector2(8,20)) and await walk([a,b],Vector2(8,4)),"walk to first ruins")
	check(await fight([a,b],"lurker"),"first enemy defeated on network")
	check(await walk([a,b],Vector2(24,4)) and await walk([a,b],Vector2(24,12)),"walk to sentinel")
	check(await fight([a,b],"sentinel"),"sentinel defeated on network")
	check(await walk([a,b],Vector2(24,20)) and await walk([a,b],Vector2(40,20)) and await walk([a,b],Vector2(40,36)),"walk to overseer")
	check(await fight([a,b],"overseer"),"overseer defeated on network")
	check(await walk([a,b],ExpeditionParty.SHRINE),"return to shrine")
	a.send_action("claim")
	check(await wait_for(func():return a.my_hero.get("claimed",false)),"claim chapter one")
	a.send_action("chapter")
	check(await wait_for(func():return int(b.adventure.quest)==3 and not b.chapter_gate.visible),"chapter opens for both clients")
	check(await walk([a,b],Vector2(56,20)),"actual movement through previously locked gate")
	check(await walk([a,b],Vector2(56,12)),"reach sun rune")
	a.send_action("rune")
	check(await wait_for(func():return int(b.adventure.runes)==1),"sun rune synchronized")
	check(await walk([a,b],Vector2(56,28)),"reach moon rune")
	b.send_action("rune")
	check(await wait_for(func():return int(a.adventure.runes)==2),"moon rune synchronized")
	check(await walk([a,b],Vector2(56,36)) and await walk([a,b],Vector2(64,36)),"reach crystal guardian")
	check(await fight([a,b],"guardian"),"guardian defeated in live world")
	check(await walk([a,b],Vector2(56,36)) and await walk([a,b],Vector2(56,4)) and await walk([a,b],Vector2(64,4)),"reach wraith")
	check(await fight([a,b],"wraith"),"wraith defeated in live world")
	check(await walk([a,b],Vector2(56,4)) and await walk([a,b],Vector2(56,20)) and await walk([a,b],Vector2(76,20)),"reach dragon")
	check(await fight([a,b],"dragon"),"dragon defeated by two actual clients")
	check(await walk([a,b],ExpeditionParty.DEEP_SHRINE),"return to deep shrine")
	a.send_action("claim_blade")
	b.send_action("claim_armor")
	check(await wait_for(func():return a.my_hero.get("deep_claimed",false) and b.my_hero.get("deep_claimed",false)),"both actual heroes claim different rewards")
	check(a.my_hero.inventory.get("deep_blade",0)==1 and b.my_hero.inventory.get("deep_armor",0)==1,"actual rewards delivered")
	var final_store:=ExpeditionAccountStore.new(path)
	check(final_store.load_hero(final_store.authenticate(keys[0]),0).hero.deep_victories==1 and final_store.load_hero(final_store.authenticate(keys[1]),0).hero.inventory.deep_armor==1,"chapter rewards loaded from persisted accounts")
	a.queue_free()
	b.queue_free()
	host.queue_free()
	await process_frame
	print("CHAPTER TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
