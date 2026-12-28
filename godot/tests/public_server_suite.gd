extends SceneTree
# Exercise real client scenes against an invite-only WSS deployment with
# test-only private CA and provisioned account keys in environment.
var checks:int=0
var failures:int=0

func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)

func _initialize()->void:
	call_deferred("run")

func wait_for(predicate:Callable,seconds:float=5)->bool:
	var deadline:=Time.get_ticks_msec()+int(seconds*1000)
	while Time.get_ticks_msec()<deadline:
		if predicate.call():return true
		await create_timer(.05).timeout
	return false

func create_client(cert:X509Certificate,endpoint:String,room:String,mode:String,key:String="",name_value:String="")->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var n:Node3D=scene.instantiate()
	root.add_child(n)
	n.room_field.text=room
	n.name_field.text=name_value if name_value!="" else "Тест"
	n.key_field.text=key
	n.mode=mode
	n.connected_endpoint=endpoint
	n.peer=WebSocketPeer.new()
	# Trust only this isolated fixture certificate; never unsafe TLS.
	check(n.peer.connect_to_url(endpoint,TLSOptions.client(cert))==OK,"start verified WSS client")
	return n

func create_hero(n:Node3D,name_value:String,role:int)->bool:
	if not await wait_for(func():return n.account_ready):return false
	n.name_field.text=name_value
	n.role_field.select(role)
	n.create_character()
	if not await wait_for(func():return n.slots[0]!=null):return false
	n.confirm_key.button_pressed=true
	n.join_character()
	var ok:=await wait_for(func():return n.joined and not n.my_hero.is_empty())
	n.send_clock=-999
	return ok

func run()->void:
	var cert:=X509Certificate.new()
	var endpoint:=OS.get_environment("SEAL_TEST_ENDPOINT")
	var a_key:=OS.get_environment("SEAL_TEST_KEY_A")
	var b_key:=OS.get_environment("SEAL_TEST_KEY_B")
	if cert.load(OS.get_environment("SEAL_TEST_CERT"))!=OK or not ExpeditionAccountStore.valid_key(a_key) or not ExpeditionAccountStore.valid_key(b_key) or not endpoint.begins_with("wss://"):
		printerr("FAIL: isolated test fixture required")
		quit(1)
		return
	var guest:=create_client(cert,endpoint,"LOCKED","guest","","Гость")
	check(await wait_for(func():return guest.closed or guest.peer.get_ready_state()==WebSocketPeer.STATE_CLOSED),"public guest denied")
	check(not guest.joined,"guest has no room snapshot")
	guest.queue_free()
	var registration:=create_client(cert,endpoint,"LOCKED","register")
	check(await wait_for(func():return registration.last_notice.contains("Регистрация закрыта")),"public registration denied")
	check(not registration.account_ready,"no account allocated")
	registration.queue_free()
	var a:=create_client(cert,endpoint,"LOCKED","login",a_key,"Астрид")
	var b:=create_client(cert,endpoint,"LOCKED","login",b_key,"Мира")
	check(await create_hero(a,"Астрид",0),"provisioned account A joins")
	check(await create_hero(b,"Мира",3),"provisioned account B joins")
	if not a.joined or not b.joined:
		quit(1);return
	check(await wait_for(func():return a.avatars.has(b.own_id) and b.avatars.has(a.own_id)),"two actual game clients see each other through WSS")
	var before:Vector2=a.local_pos()
	for i in range(10):
		a.peer.send_text(JSON.stringify({"type":"input","x":1,"z":0,"run":false}))
		await create_timer(.10).timeout
	a.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0,"run":false}))
	check(await wait_for(func():return a.local_pos().x>before.x+1.5),"authoritative movement crosses WSS")
	check(await wait_for(func():return b.position_targets[a.own_id].x>a.local_pos().x-.3),"movement visible to other client")
	var duplicate:=create_client(cert,endpoint,"OTHER","login",a_key,"Повтор")
	check(await wait_for(func():return duplicate.last_notice!=""),"account cannot have concurrent second session")
	check(not duplicate.account_ready,"duplicate gets no profile")
	for n in [a,b,duplicate]:n.queue_free()
	await process_frame
	print("PUBLIC WSS TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
