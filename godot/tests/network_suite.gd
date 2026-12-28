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
func make_client(name_value:String,room:String)->Node3D:
	var scene:PackedScene=load("res://scenes/network_lab.tscn")
	var client:Node3D=scene.instantiate()
	root.add_child(client)
	client.name_field.text=name_value
	client.room_field.text=room
	client.connect_local()
	return client
func run()->void:
	var a:=make_client("Радан","QA1")
	var b:=make_client("Мира","QA1")
	var c:=make_client("Лиара","QA2")
	var ready:=await wait_for(func():return a.joined and b.joined and c.joined)
	check(ready,"three actual clients join server")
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
	a.peer.send_text(JSON.stringify({"type":"input","x":999,"z":0}))
	check(await wait_for(func():return not a.joined),"malformed input disconnects actual client")
	check(await wait_for(func():return not b.avatars.has(a.own_id)),"disconnect removes remote avatar")
	for n in [a,b,c]:
		n.queue_free()
	await process_frame
	print("NETWORK TESTS: ",checks-failures,"/",checks," passed")
	quit(0 if failures==0 else 1)
