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

func wait_for(predicate:Callable,seconds:float=4.0)->bool:
	var deadline:=Time.get_ticks_msec()+int(seconds*1000)
	while Time.get_ticks_msec()<deadline:
		if predicate.call():return true
		await create_timer(0.05).timeout
	return false

func pure()->void:
	var party:=ExpeditionParty.new()
	party.add(1,"warrior")
	party.add(2,"cleric")
	party.add(3,"mage")
	var positions:Dictionary={1:ExpeditionParty.CAMP,2:Vector2(28,20),3:Vector2(8,20)}
	check(not party.act(1,"survey","western",0,positions,0),"scout requires accepted quest")
	party.act(1,"quest","",0,positions,1)
	check(not party.act(1,"survey","western",0,positions,2),"forged distant survey denied")
	check(not party.act(1,"survey","unknown",0,positions,2),"unknown landmark denied")
	positions[1]=ExpeditionCoopTrail.LANDMARKS.western.position
	check(party.act(1,"survey","western",0,positions,3),"first landmark")
	check(not party.act(1,"survey","western",0,positions,4),"duplicate scout denied")
	positions[2]=ExpeditionCoopTrail.LANDMARKS.north.position
	check(party.act(2,"survey","north",0,positions,5),"ally landmark")
	positions[1]=ExpeditionCoopTrail.LANDMARKS.eastern.position
	check(party.act(1,"survey","eastern",0,positions,6),"shared third landmark")
	positions[1]=ExpeditionCoopTrail.PLATES[0]
	positions[2]=Vector2(16,20)
	for i in range(35):party.tick(100+i*100,positions)
	check(not party.trail.unlocked and party.trail.hold_ms==0,"one hero cannot hold two plates")
	positions[2]=ExpeditionCoopTrail.PLATES[1]
	for i in range(10):party.tick(4000+i*100,positions)
	check(party.trail.hold_ms>0 and not party.trail.unlocked,"requires sustained simultaneous hold")
	positions[2]=Vector2(16,20)
	party.tick(5100,positions)
	check(party.trail.hold_ms==0,"leaving plate resets hold")
	positions[2]=ExpeditionCoopTrail.PLATES[1]
	party.heroes[2].hp=0
	for i in range(30):party.tick(5200+i*100,positions)
	check(not party.trail.unlocked,"downed hero cannot hold plate")
	party.heroes[2].hp=50
	for i in range(25):party.tick(8500+i*100,positions)
	check(party.trail.unlocked,"two active heroes unlock cache")
	check(not party.act(1,"trail_claim","",0,positions,11100),"remote cache claim denied")
	positions[1]=ExpeditionCoopTrail.CACHE
	positions[3]=ExpeditionCoopTrail.CACHE
	party.heroes[1].hp=20
	party.heroes[1].mp=1
	check(party.act(1,"trail_claim","",0,positions,11101),"actual participant claims")
	check(party.heroes[1].hp==44 and party.heroes[1].mp==13 and party.heroes[1].ward,"field healing and ward")
	check(party.heroes[1].gold==15 and party.heroes[1].xp==0 and party.heroes[1].inventory.is_empty(),"no persistent economic rewards")
	check(not party.act(1,"trail_claim","",0,positions,11102),"claim cannot replay")
	check(not party.act(3,"trail_claim","",0,positions,11103),"spectator cannot claim")
	check(party.snapshot(11200,1).trail.claimed and not party.snapshot(11200,2).trail.claimed,"viewer-specific claim flags")
	check(ExpeditionParty.new().trail.surveyed.is_empty(),"rooms independent")

func create_client(room:String,name_value:String,role:int=0)->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var n:Node3D=scene.instantiate()
	root.add_child(n)
	n.room_field.text=room
	n.name_field.text=name_value
	n.role_field.select(role)
	var port:=OS.get_environment("SEAL_TEST_PORT")
	if port!="":n.endpoint_field.text="ws://127.0.0.1:"+port
	return n

func auth(n:Node3D)->bool:
	n.connect_account("register")
	if not await wait_for(func():return n.account_ready):return false
	n.confirm_key.button_pressed=true
	n.create_character()
	if not await wait_for(func():return n.slots[0]!=null):return false
	n.join_character()
	var ok:=await wait_for(func():return n.joined and not n.my_hero.is_empty())
	n.send_clock=-999
	return ok

func walk(n:Node3D,target:Vector2)->bool:
	var deadline:=Time.get_ticks_msec()+13000
	var arrived:=false
	while Time.get_ticks_msec()<deadline:
		var p:Vector2=n.local_pos()
		var delta:Vector2=target-p
		if delta.length()<0.8:
			arrived=true;break
		var axis:=Vector2(signf(delta.x),0) if absf(delta.x)>0.5 else Vector2(0,signf(delta.y))
		n.peer.send_text(JSON.stringify({"type":"input","x":axis.x,"z":axis.y,"run":true}))
		await create_timer(0.10).timeout
	n.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0,"run":false}))
	await create_timer(0.15).timeout
	return arrived

func trail(n:Node3D)->Dictionary:
	return n.adventure.get("trail",{})

func narrow_layout()->void:
	var viewport:=SubViewport.new()
	viewport.size=Vector2i(640,960)
	root.add_child(viewport)
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var n:Node3D=scene.instantiate()
	viewport.add_child(n)
	await process_frame
	n.lobby.hide()
	n.combat_panel.show()
	await process_frame
	var bounds:Rect2=viewport.get_visible_rect()
	check(bounds.encloses(n.combat_panel.get_global_rect()),"narrow 640px battle panel stays inside viewport")
	check(n.combat_panel.get_child(0) is ScrollContainer,"battle actions accessible in scroll container")
	n.lobby.show()
	n.combat_panel.hide()
	await process_frame
	check(bounds.encloses(n.lobby.get_global_rect()) and n.lobby.get_child(0) is ScrollContainer,"narrow lobby remains in viewport, long controls scroll")
	viewport.queue_free()
	await process_frame

func run()->void:
	pure()
	await narrow_layout()
	var a:=create_client("TRAILQA","Астрид")
	var b:=create_client("TRAILQA","Мира",3)
	var c:=create_client("TRAILOTHER","Незнакомец")
	var d:=create_client("TRAILQA","Наблюдатель")
	check(await auth(a),"actual authenticated player A")
	await create_timer(1.6).timeout # existing registration throttle
	check(await auth(b),"actual authenticated player B")
	c.connect_local()
	d.connect_local()
	check(await wait_for(func():return c.joined and d.joined),"spectator and other room connected")
	if not a.joined or not b.joined or not c.joined or not d.joined:
		quit(1);return
	c.send_clock=-999;d.send_clock=-999
	check(await walk(b,ExpeditionParty.CAMP),"walk to camp")
	b.send_action("quest")
	check(await wait_for(func():return int(a.adventure.get("quest",0))==1),"quest shared over socket")
	a.peer.send_text(JSON.stringify({"type":"action","action":"survey","target":"eastern","epoch":0}))
	check(await wait_for(func():return a.last_notice!=""),"server denies forged distant survey")
	check(await walk(a,ExpeditionCoopTrail.LANDMARKS.western.position),"real walk to western landmark")
	check(await wait_for(func():return not a.trail_button.disabled),"contextual scouting action enabled")
	a.send_trail()
	check(await wait_for(func():return trail(b).get("scouted",[]).has("western")),"ally sees first landmark")
	check(await walk(b,ExpeditionCoopTrail.LANDMARKS.north.position),"real walk to north landmark")
	b.send_trail()
	check(await wait_for(func():return trail(a).get("scouted",[]).has("north")),"ally sees shared north landmark")
	check(await walk(b,ExpeditionParty.CAMP),"return from north")
	check(await walk(b,ExpeditionCoopTrail.LANDMARKS.eastern.position),"real walk to eastern landmark")
	b.send_trail()
	check(await wait_for(func():return trail(a).get("scouted",[]).size()==3),"shared all landmarks")
	check(trail(c).get("scouted",[]).is_empty(),"other room remains untouched")
	check(await walk(a,ExpeditionCoopTrail.PLATES[0]),"player A walks to plate")
	await create_timer(2.5).timeout
	check(not trail(a).get("unlocked",false),"single plate cannot unlock cache")
	check(await walk(b,ExpeditionCoopTrail.PLATES[1]),"player B walks to other plate")
	check(await wait_for(func():return bool(trail(a).get("unlocked",false)),4.0),"actual simultaneous two-player hold opens cache")
	check(await wait_for(func():return bool(trail(b).get("unlocked",false))),"unlock broadcast to both players")
	check(a.trail_cache.visible and b.trail_cache.visible and not c.trail_cache.visible,"3D cache visible only in completed room")
	check(not trail(d).get("eligible",false),"same-room spectator not eligible")
	a.peer.send_text(JSON.stringify({"type":"action","action":"trail_claim","target":"","epoch":0}))
	check(await wait_for(func():return a.last_notice!=""),"remote claim denied by actual host")
	check(await walk(b,Vector2(36,20)) and await walk(b,ExpeditionCoopTrail.CACHE),"player walks to field cache")
	check(await wait_for(func():return not b.trail_button.disabled),"contextual cache claim enabled")
	b.send_trail()
	check(await wait_for(func():return bool(trail(b).get("claimed",false))),"authenticated player claims cache")
	check(not trail(a).get("claimed",false) and b.my_hero.gold==15 and b.my_hero.get("inventory",{}).is_empty(),"claim individual, no currency or item creation")
	for n in [a,b,c,d]:n.queue_free()
	await process_frame
	print("COOP TRAIL TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
