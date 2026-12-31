extends SceneTree
var failures:int=0
var checks:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func wait_for(predicate:Callable,seconds:float=4.0)->bool:
	var deadline:=Time.get_ticks_msec()+int(seconds*1000)
	while Time.get_ticks_msec()<deadline:
		if predicate.call():
			return true
		await create_timer(0.05).timeout
	return false
func make_client(name_value:String,room:String,role:int=0)->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var client:Node3D=scene.instantiate()
	root.add_child(client)
	client.name_field.text=name_value
	client.room_field.text=room
	client.role_field.select(role)
	client.connect_local()
	return client
func pure_party()->void:
	var party:=ExpeditionParty.new()
	party.rng.seed=42
	check(party.add(1,"warrior") and party.add(2,"cleric") and party.add(3,"mage"),"role-specific server heroes")
	check(not party.add(1,"mage") and not party.add(4,"fake"),"invalid or duplicate role rejected")
	var pos:Dictionary={1:ExpeditionParty.CAMP,2:ExpeditionParty.CAMP,3:Vector2(4,20)}
	check(not party.act(3,"quest","",0,pos,0),"distant quest request rejected")
	check(party.act(1,"quest","",0,pos,0) and not party.act(2,"quest","",0,pos,0),"shared quest accepted once")
	pos[1]=ExpeditionParty.ENCOUNTERS.overseer.cell
	pos[2]=pos[1]
	check(not party.enter(1,"overseer",pos,0),"boss gated by two fights")
	pos[1]=ExpeditionParty.ENCOUNTERS.lurker.cell
	pos[2]=pos[1]+Vector2(0,1.3)
	check(party.enter(1,"lurker",pos,0) and party.turns.size()==2,"nearby party included, spectator excluded")
	check(not party.can_move(1) and party.can_move(3),"combat freezes only participants")
	var token:=party.epoch
	check(not party.act(2,"attack","",token,pos,1),"out of turn rejected")
	check(party.act(1,"guard","",token,pos,1) and party.turn_id==2,"turn changes after defense")
	check(not party.act(2,"attack","",token,pos,2),"stale turn token rejected")
	party.tick(26010)
	check(party.turn_id==1,"AFK timeout advances turn")
	party.monsters.lurker=1
	var initial_gold:int=party.heroes[1].gold
	for i in range(25):
		if party.combat=="":
			break
		party.act(party.turn_id,"attack","",party.epoch,pos,30000+i)
	check(party.monsters.lurker==0 and party.heroes[1].gold>initial_gold and party.heroes[3].gold==15,"victory shared only with actual participants")
	for target in ["sentinel","overseer"]:
		pos[1]=ExpeditionParty.ENCOUNTERS[target].cell
		pos[2]=pos[1]+Vector2(0,0.8)
		check(party.enter(1,target,pos,40000),"server challenge "+target)
		party.monsters[target]=1
		for i in range(30):
			if party.combat=="":
				break
			party.act(party.turn_id,"attack","",party.epoch,pos,40001+i)
		check(party.monsters[target]==0,"server victory "+target)
	check(party.quest==2 and party.heroes[1].completed and not party.heroes[3].completed,"whole campaign completed by participants")
	pos[1]=ExpeditionParty.SHRINE
	pos[3]=ExpeditionParty.SHRINE
	check(party.act(1,"claim","",0,pos,50000) and not party.act(1,"claim","",0,pos,50001),"final reward exactly once")
	check(not party.act(3,"claim","",0,pos,50002),"spectator cannot claim final reward")
	var other:=ExpeditionParty.new()
	other.add(1,"warrior")
	check(other.quest==0 and other.monsters.lurker==36,"rooms have independent campaign state")
	var disconnect_room:=ExpeditionParty.new()
	disconnect_room.add(1,"warrior")
	disconnect_room.add(2,"warrior")
	var positions:Dictionary={1:ExpeditionParty.CAMP,2:ExpeditionParty.CAMP}
	disconnect_room.act(1,"quest","",0,positions,0)
	positions[1]=ExpeditionParty.ENCOUNTERS.lurker.cell
	positions[2]=positions[1]
	disconnect_room.enter(1,"lurker",positions,1)
	disconnect_room.remove(1,2)
	check(disconnect_room.turn_id==2,"host disconnect advances to remaining ally")
	disconnect_room.remove(2,3)
	check(disconnect_room.combat=="","empty encounter clears without reward")

func pure_roam()->void:
	var rules=preload("res://network/roam_rules.gd")
	var state:Dictionary={"world":"unity-0592","room":"ZLATO","version":6,"name":"Герой","origin":0,"class":0,"wings":0,"area":4,"x":4000.0,"y":0.12,"z":0.0,"yaw":0.0,"run":false,"fly":false,"swim":false}
	check(rules.valid_join(state),"presence accepts only exact current Unity world")
	var bad:=state.duplicate();bad.world="other";check(not rules.valid_join(bad),"incompatible geometry rejected")
	bad=state.duplicate();bad.x=40.0;check(not rules.valid_state(bad),"arena coordinates rejected in capital")
	bad=state.duplicate();bad.z=270.0;check(rules.valid_state(bad),"outer capital approaches remain available")
	bad=state.duplicate();bad.area=25;bad.x=712.0;bad.z=-30.0;check(rules.valid_state(bad),"seamless open world coordinates accepted")
	bad.fly=true;bad.swim=true;check(not rules.valid_state(bad),"conflicting travel state rejected")
	bad=state.duplicate();bad.x=NAN;check(not rules.valid_state(bad),"non-finite coordinate rejected")
	bad=state.duplicate();bad.area=26;check(not rules.valid_state(bad),"unknown area rejected")
	bad=state.duplicate();bad["private"]=123;var row:Dictionary=rules.state(bad);check(not row.has("private") and not row.has("name") and row.size()==9,"only visual data echoed")

func run()->void:
	pure_roam()
	pure_party()
	var a:=make_client("Радан","QA1")
	var b:=make_client("Мира","QA1")
	var c:=make_client("Лиара","QA2")
	var d:=make_client("Элина","QA1",3)
	var ready:=await wait_for(func():return a.joined and b.joined and c.joined and d.joined)
	check(ready,"four actual clients join server")
	if not ready:
		quit(1)
		return
	check(await wait_for(func():return a.avatars.has(b.own_id) and b.avatars.has(a.own_id)),"same room player models exist on both clients")
	check(await wait_for(func():return c.position_targets.has(c.own_id)),"other room receives snapshot")
	check(not c.avatars.has(a.own_id) and not a.avatars.has(c.own_id),"room isolation")
	check(a.avatars[b.own_id].get_child_count()>0,"remote avatar built from native 3D nodes")
	a.send_clock=-999
	var initial:float=b.position_targets[a.own_id].x
	for i in range(10):
		a.peer.send_text(JSON.stringify({"type":"input","x":1,"z":0}))
		await create_timer(0.075).timeout
	check(await wait_for(func():return b.position_targets[a.own_id].x>initial+0.6),"server-authoritative movement visible to second player")
	check(b.position_targets[a.own_id].x<initial+4.0,"movement speed bounded")
	c.send_clock=-999
	var c_start:float=c.position_targets[c.own_id].x
	for _i in range(10):
		c.peer.send_text(JSON.stringify({"type":"input","x":1,"z":0,"run":true}))
		await create_timer(0.075).timeout
	c.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0,"run":false}))
	check(c.position_targets[c.own_id].x>c_start+3.1 and c.net_stamina<100,"real sprint bounded by server and drains stamina")

	# Use peer movement packets only; no server test teleport. Third same-room
	# hero spawns by the camp and starts the shared quest.
	check(await wait_for(func():return d.my_hero.get("role","")=="cleric" and d.local_pos().distance_to(ExpeditionParty.CAMP)<0.2),"class selected and camp spawn recognized")
	d.send_action("quest")
	check(await wait_for(func():return int(b.adventure.get("quest",0))==1),"shared quest reaches another real client")
	check(int(c.adventure.get("quest",0))==0,"other room quest isolated")
	b.send_clock=-999
	d.send_clock=-999
	var arrived:=false
	for _i in range(100):
		var bp:Vector2=b.local_pos()
		var dp:Vector2=d.local_pos()
		var bx:=1 if bp.x<23.75 else 0
		var bz:=-1 if bx==0 and bp.y>14.0 else 0
		var dz:=-1 if dp.y>14.0 else 0
		b.peer.send_text(JSON.stringify({"type":"input","x":bx,"z":bz}))
		d.peer.send_text(JSON.stringify({"type":"input","x":0,"z":dz}))
		if bx==0 and bz==0 and dz==0:
			arrived=true
			break
		await create_timer(0.10).timeout
	b.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0}))
	d.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0}))
	check(arrived,"two clients physically walk to encounter")
	d.send_action("engage")
	check(await wait_for(func():return d.adventure.get("combat","")=="sentinel" and b.my_hero.get("in_battle",false)),"shared actual encounter starts with two players")
	var epoch:int=d.adventure.get("epoch",-1)
	var before_hp:int=d.adventure.get("monsters",{}).get("sentinel",0)
	b.send_action("attack")
	await create_timer(0.3).timeout
	check(int(d.adventure.get("epoch",-1))==epoch and int(d.adventure.monsters.sentinel)==before_hp,"out-of-turn packet cannot damage monster")
	d.send_action("skill")
	check(await wait_for(func():return int(b.adventure.get("turn",-1))==b.own_id),"actual turn passed to ally")
	var current_epoch:int=b.adventure.get("epoch",-1)
	b.peer.send_text(JSON.stringify({"type":"action","action":"attack","target":"","epoch":epoch}))
	await create_timer(0.3).timeout
	check(int(b.adventure.get("epoch",-1))==current_epoch,"stale turn replay rejected")
	for i in range(35):
		if int(b.adventure.get("monsters",{}).get("sentinel",1))==0:
			break
		var who:Node3D=d if int(b.adventure.get("turn",-1))==d.own_id else b
		var old_epoch:int=who.adventure.get("epoch",-1)
		var hp:int=who.my_hero.get("hp",0)
		var act:="potion" if hp<20 and int(who.my_hero.get("potion",0))>0 else "skill" if int(who.my_hero.get("mp",0))>=6 else "attack"
		who.send_action(act)
		if not await wait_for(func():return int(who.adventure.get("epoch",-1))!=old_epoch,2.0):
			break
	check(int(b.adventure.get("monsters",{}).get("sentinel",1))==0,"shared boss stage defeated over real WebSockets")
	check(int(b.my_hero.get("gold",0))>15 and int(d.my_hero.get("gold",0))>15,"server rewards synchronized to both actual players")
	check(int(a.my_hero.get("gold",0))==15 and int(c.my_hero.get("gold",0))==15,"spectator and another room did not get reward")
	a.peer.send_text(JSON.stringify({"type":"input","x":999,"z":0}))
	check(await wait_for(func():return not a.joined),"malformed input disconnects actual client")
	check(await wait_for(func():return not b.avatars.has(a.own_id)),"disconnect removes remote avatar")
	for n in [a,b,c,d]:
		n.queue_free()
	await process_frame
	print("NETWORK TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
