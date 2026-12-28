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
		if predicate.call():
			return true
		await create_timer(0.05).timeout
	return false
func client()->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var n:Node3D=scene.instantiate()
	root.add_child(n)
	n.room_field.text="ACCOUNTQA"
	return n
func pure()->void:
	var party:=ExpeditionParty.new()
	party.add(1,"warrior")
	var h:Dictionary=party.heroes[1]
	var positions:Dictionary={1:ExpeditionParty.CAMP}
	check(not party.act(1,"equip","rune_staff",0,positions,0),"cannot equip unowned gear")
	check(not party.act(1,"buy","rune_staff",0,positions,0),"cannot spend unavailable gold")
	check(not party.act(1,"craft","rune_staff",0,positions,0),"cannot craft without ingredients")
	check(not party.act(1,"commission","",0,positions,0),"commission requires completed expedition")
	h.inventory={"iron":2,"shard":1}
	h.gold=50
	h.victories=1
	check(party.act(1,"commission","",0,positions,0) and h.commission==1,"commission accepted")
	check(party.act(1,"craft","rune_staff",0,positions,0) and h.commission==2 and h.gold==63 and h.inventory.iron==1 and not h.inventory.has("shard"),"craft consumes materials, awards quest exactly once")
	check(not party.act(1,"commission","",0,positions,0) and not party.act(1,"craft","rune_staff",0,positions,0),"no quest replay or free crafting")
	check(party.act(1,"equip","rune_staff",0,positions,0) and party.bonus(h,"weapon","atk")==5,"equipped gear affects server combat")
	check(not party.act(1,"sell","rune_staff",0,positions,0),"equipped item cannot be sold")
	check(not party.act(1,"buy","potion",0,{1:Vector2(4,4)},0),"distant shop rejected")
	var saved:=ExpeditionParty.persistent(h)
	var next:=ExpeditionParty.new()
	check(next.add(2,"warrior",saved) and next.heroes[2].commission==2 and next.heroes[2].weapon=="rune_staff","persistent gear and quest survive new room")
	check(not next.add(3,"mage",saved),"cannot change persisted class")
	saved.gold=-1
	check(not ExpeditionParty.valid_persistent(saved),"invalid persistent numeric state rejected")
	next.add(4,"mage")
	var own:Dictionary=next.snapshot(0,2).heroes[0]
	check(own.has("inventory") and not next.snapshot(0,4).heroes[0].has("inventory"),"inventory snapshot only to its owner")
	var base:=OS.get_environment("SEAL_ACCOUNT_STORE")
	var local:=ExpeditionAccountStore.new(base+".pure")
	var key:=local.register()
	check(ExpeditionAccountStore.valid_key(key) and local.authenticate(key)!="","secure high entropy access key")
	var digest:=local.authenticate(key)
	check(local.create_hero(digest,0,"Тест","warrior"),"write new hero in slot")
	check(not local.create_hero(digest,0,"Other","mage"),"occupied slot cannot overwrite hero")
	var f:=FileAccess.open(base+".pure",FileAccess.READ)
	var content:=f.get_as_text()
	f.close()
	check(not content.contains(key) and content.contains(digest),"only digest stored, never raw key")
	var reloaded:=ExpeditionAccountStore.new(base+".pure")
	check(reloaded.healthy and reloaded.authenticate(key)==digest and reloaded.load_hero(digest,0).name=="Тест","storage reload")
	check(reloaded.authenticate("a".repeat(64))=="","invalid key rejected")
	var corrupt:=FileAccess.open(base+".bad",FileAccess.WRITE)
	corrupt.store_string("not JSON")
	corrupt.close()
	var damaged:=ExpeditionAccountStore.new(base+".bad")
	check(not damaged.healthy and damaged.register()=="","corrupt store fails closed")
	DirAccess.remove_absolute(base+".bad")
	DirAccess.remove_absolute(base+".pure")

func run()->void:
	var phase:=OS.get_cmdline_user_args()
	var store_path:=OS.get_environment("SEAL_ACCOUNT_STORE")
	if store_path.is_empty():
		printerr("SEAL_ACCOUNT_STORE must point to an isolated test store")
		quit(1)
		return
	if phase.has("--reload"):
		var f:=FileAccess.open(store_path+".testkey",FileAccess.READ)
		var key:=f.get_as_text()
		f.close()
		var n:=client()
		n.key_field.text=key
		n.connect_account("login")
		check(await wait_for(func():return n.account_ready),"account login after actual server restart")
		if not n.account_ready:
			quit(1)
			return
		check(n.slots[0].name=="Радан" and n.slots[0].gold==9 and n.slots[1].role=="mage" and n.slots[1].gold==15,"separate slots restored after restart")
		n.slot_field.select(0)
		n.refresh_slot()
		n.join_character()
		check(await wait_for(func():return n.joined and n.my_hero.get("potion",0)==3),"purchased potion restored after restart")
		check(n.my_hero.get("gold",0)==9,"spent gold remains spent")
		n.queue_free()
	else:
		pure()
		var n:=client()
		n.connect_account("register")
		check(await wait_for(func():return n.account_ready),"register from actual account UI")
		if not n.account_ready:
			quit(1)
			return
		var key:String=n.key_field.text
		check(ExpeditionAccountStore.valid_key(key) and n.slots==[null,null,null,null],"four empty slots, new key shown")
		var f:=FileAccess.open(store_path+".testkey",FileAccess.WRITE)
		FileAccess.set_unix_permissions(store_path+".testkey",FileAccess.UNIX_READ_OWNER|FileAccess.UNIX_WRITE_OWNER)
		f.store_string(key)
		f.close()
		var other:=client()
		other.key_field.text=key
		other.connect_account("login")
		check(await wait_for(func():return other.last_notice!=""),"concurrent duplicate login rejected")
		check(not other.account_ready,"duplicate connection has no profile")
		other.queue_free()
		n.name_field.text="Радан"
		n.role_field.select(0)
		n.create_character()
		check(await wait_for(func():return n.slots[0]!=null),"first character created server side")
		check(n.join_button.disabled,"key backup confirmation required before first play")
		n.confirm_key.button_pressed=true
		n.slot_field.select(1)
		n.refresh_slot()
		n.name_field.text="Мира"
		n.role_field.select(1)
		n.create_character()
		check(await wait_for(func():return n.slots[1]!=null),"second independent character")
		n.slot_field.select(0)
		n.refresh_slot()
		n.join_character()
		check(await wait_for(func():return n.joined and n.my_hero.get("gold",0)==15),"authenticated character joins actual world")
		n.send_clock=-999
		for i in range(90):
			var p:Vector2=n.local_pos()
			if p.distance_to(ExpeditionParty.CAMP)<1.9:
				break
			n.peer.send_text(JSON.stringify({"type":"input","x":1,"z":0}))
			await create_timer(0.10).timeout
		n.peer.send_text(JSON.stringify({"type":"input","x":0,"z":0}))
		check(n.local_pos().distance_to(ExpeditionParty.CAMP)<3.0,"hero walks to camp")
		n.inventory_field.select(0)
		n.send_item_action("buy")
		check(await wait_for(func():return n.my_hero.get("potion",0)==3 and n.my_hero.get("gold",0)==9),"real shop transaction, server-owned gold and potion")
		n.peer.send_text(JSON.stringify({"type":"action","action":"equip","target":"warden_mail","epoch":0}))
		check(await wait_for(func():return n.last_notice!=""),"forged equip rejected over websocket")
		n.queue_free()
	await process_frame
	print("ACCOUNT TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
