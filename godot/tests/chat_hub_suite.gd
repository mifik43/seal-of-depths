extends SceneTree
var checks:=0
var failed:=false
func check(condition:bool)->void:
	checks+=1
	if not condition:
		push_error("Chat hub check %d failed"%checks)
		failed=true
func msg(n:int,channel:String="common",target:String="")->Dictionary:
	return {"type":"chat_send","nonce":"%032x"%n,"channel":channel,"target":target,"text":"Синтетический текст"}
func _initialize()->void:
	var hub:=ExpeditionChatHub.new()
	var a:="a".repeat(64)
	var b:="b".repeat(64)
	var c:="c".repeat(64)
	hub.join(a,1,"Герой")
	hub.join(b,2,"Герой")
	hub.join(c,3,"Герой")
	check(ExpeditionChatHub.marker(a)!=a and ExpeditionChatHub.marker(a)!=ExpeditionChatHub.marker(b))
	check(hub.send_message("x".repeat(64),msg(1),0).ack.status=="auth_required")
	check(hub.send_message(a,msg(1),0).ack.status=="accepted")
	check(hub.send_message(a,msg(1),1).outputs.is_empty())
	check(hub.send_message(a,msg(2),749).ack.status=="rate_limited")
	for i in range(2,6):check(hub.send_message(a,msg(i),i*1000).ack.status=="accepted")
	check(hub.send_message(a,msg(6),6000).ack.status=="rate_limited")
	hub.leave(a)
	hub.join(a,4,"Новый герой")
	check(hub.send_message(a,msg(6),7000).ack.status=="rate_limited")
	for i in range(6,11):check(hub.send_message(a,msg(i),12000+(i-6)*1000).ack.status=="accepted")
	for i in range(11,16):check(hub.send_message(a,msg(i),24000+(i-11)*1000).ack.status=="accepted")
	check(hub.send_message(a,msg(16),40000).ack.status=="rate_limited")
	check(hub.send_message(a,msg(16),61000).ack.status=="accepted")
	var bid:=ExpeditionChatHub.marker(b)
	check(hub.change_block(a,{"type":"chat_block","target":bid,"blocked":true},62000).status=="blocked")
	check(hub.send_message(b,msg(80,"direct",ExpeditionChatHub.marker(a)),63000).ack.status=="unavailable")
	check(hub.send_message(b,msg(81),64000).outputs.size()==2)
	check(hub.change_block(a,{"type":"chat_block","target":bid,"blocked":false},65000).status=="unblocked")
	check(hub.send_message(b,msg(82,"direct",ExpeditionChatHub.marker(a)),66000).outputs.size()==2)
	hub.prune(400000)
	check(hub.recent.is_empty())
	# Long-running rate history and transcript remain bounded.
	for i in 110:
		var user:String=[a,b,c][i%3]
		check(hub.send_message(user,msg(100+i),500000+i*2000).ack.status=="accepted")
	check(hub.recent.size()==ExpeditionChatHub.MAX_RECENT)
	hub.prune(1020001)
	check(hub.recent.is_empty())
	check(not ExpeditionChatHub.valid_text("abc\u202e"))
	check(not ExpeditionChatHub.valid_text("a\n"))
	check(not ExpeditionChatHub.valid_text("Я".repeat(241)))
	print("Chat hub bounded rate/transcript: %d checks; passed=%s"%[checks,not failed])
	quit(1 if failed else 0)
