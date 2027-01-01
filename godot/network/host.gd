class_name ExpeditionNetworkHost
extends Node
## Dedicated room host. Account keys are never logged or sent to other peers.
## Binding stays loopback-only, including behind the private TLS sidecar.
var listener:=TCPServer.new()
var peers:Dictionary={}
var rooms:Dictionary={}
var parties:Dictionary={}
var exchanges:Dictionary={}
const RoamRules=preload("res://network/roam_rules.gd")
const SkyPresence=preload("res://network/sky_presence_rules.gd")
var sky_presence_enabled:bool=false
var closed_presence_enabled:bool=false
var roam:Dictionary={} # no persistent state; never joined to arena rooms
var serial:int=0
var accumulator:float=0
var snapshot_clock:float=0
const TICK:=0.05

var port:int=9080
var store:ExpeditionAccountStore
var account_sessions:Dictionary={}
var email_auth:=ExpeditionEmailAuth.new()
const RECHECK_MS:=30000
const AUTH_ATTEMPT_MS:=1000
const AUTH_GLOBAL_PER_SECOND:=8
var auth_window:int=-60000
var auth_hits:int=0
var registration_clock:int=-60000
var public_mode:bool=false
var chat_enabled:bool=false
var heartbeat_path:String=""
var heartbeat_at:int=-60000
var feedback:ExpeditionFeedbackOutbox
var chat:=ExpeditionChatHub.new()
var feedback_clock:int=-60000
const HEARTBEAT_INTERVAL_MS:=5000
const PUBLIC_ACTION_INTERVAL_MS:=200

func persist_room(room:String)->bool:
	var dirty:=false
	for peer_id in rooms[room]:
		var session:Dictionary=peers[peer_id]
		if session.account!="" and session.character>=0:
			var next:Dictionary=ExpeditionParty.persistent(parties[room].heroes[peer_id])
			var record:Dictionary=store.accounts[session.account][session.character]
			if record.hero!=next:
				record.hero=next
				dirty=true
	if dirty and not store.flush():
		printerr("NETWORK LAB: account storage unavailable; shutting down")
		get_tree().quit(1)
		return false
	return true

func profile(session:Dictionary,key:String="")->void:
	var data:Dictionary={"type":"profile","slots":store.profile(session.account),"account_id":session.account}
	if key!="":
		data.key=key
	send_packet(session.peer,data)

func auth_notice(p:WebSocketPeer)->void:
	send_packet(p,{"type":"notice","text":"Вход недоступен. Проверь код или сеанс и повтори позже."})

func permit_auth(session:Dictionary)->bool:
	var now:=Time.get_ticks_msec()
	if now-int(session.last_auth)<AUTH_ATTEMPT_MS:
		return false
	if now-auth_window>=1000:
		auth_window=now
		auth_hits=0
	if auth_hits>=AUTH_GLOBAL_PER_SECOND:
		return false
	session.last_auth=now
	auth_hits+=1
	return true

func start_email(id:int,msg:Dictionary)->bool:
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	if session.account!="" or msg.get("version")!=ExpeditionNetworkRules.VERSION or msg.size()!=3 or not ExpeditionAccountStore.valid_key(msg.get("token")):
		p.close(1008,"Invalid account request")
		return true
	if not email_auth.enabled or not permit_auth(session) or not email_auth.begin(id,"login",{"token":msg.token}):
		auth_notice(p)
		return true
	session.auth_token=msg.token
	return true

func link_email(id:int,msg:Dictionary)->bool:
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	# A currently authenticated invite (not an email token or an arbitrary ID) is mandatory.
	if session.account=="" or session.auth_origin!="legacy" or msg.get("version")!=ExpeditionNetworkRules.VERSION or msg.size()!=4 or typeof(msg.get("challenge"))!=TYPE_STRING or typeof(msg.get("code"))!=TYPE_STRING or msg.challenge.length()!=32 or msg.code.length()!=8:
		send_packet(p,{"type":"email_link","status":"unavailable"})
		return true
	for c in msg.challenge:
		if not c in "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-":
			send_packet(p,{"type":"email_link","status":"unavailable"})
			return true
	for c in msg.code:
		if not c in "0123456789":
			send_packet(p,{"type":"email_link","status":"unavailable"})
			return true
	if not email_auth.enabled or not permit_auth(session) or not email_auth.begin(id,"link",{"challenge":msg.challenge,"code":msg.code,"account_id":session.account}):
		send_packet(p,{"type":"email_link","status":"unavailable"})
	return true

func email_result(id:int,operation:String,status:int,data:Dictionary)->void:
	if not peers.has(id):return
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	if p.get_ready_state()!=WebSocketPeer.STATE_OPEN:return
	var account:Variant=data.get("account_id")
	var kind:Variant=data.get("account_kind")
	var verified:bool=status==200 and data.get("status")=="verified" and ExpeditionAccountStore.valid_key(account) and kind in ["legacy","email","provider"]
	if operation=="revalidate":
		if not verified or account!=session.account or kind!=session.identity_kind:
			p.close(1008,"Account session expired")
		else:
			session.auth_checked=Time.get_ticks_msec()
		return
	if operation=="link":
		if verified and kind=="legacy" and account==session.account and session.auth_origin=="legacy" and ExpeditionAccountStore.valid_key(data.get("token")):
			send_packet(p,{"type":"email_link","status":"verified","token":data.token})
		else:
			send_packet(p,{"type":"email_link","status":"unavailable"})
		return
	if operation!="login" or session.account!="":
		return
	if not verified or account_sessions.has(account) or not store.accept_identity(account,kind):
		session.auth_token=""
		auth_notice(p)
		return
	session.account=account
	session.auth_origin="email"
	session.identity_kind=kind
	session.auth_checked=Time.get_ticks_msec()
	session.joined_at=Time.get_ticks_msec()
	account_sessions[account]=id
	profile(session)

func account_request(id:int,msg:Dictionary)->bool:
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	match msg.get("type"):
		"login_session":
			return start_email(id,msg)
		"link_email":
			return link_email(id,msg)
		"register","login":
			if session.account!="" or msg.get("version")!=ExpeditionNetworkRules.VERSION:
				p.close(1008,"Invalid account request")
				return true
			var key:String=""
			if msg.type=="register":
				if public_mode:
					send_packet(p,{"type":"notice","text":"Регистрация закрыта. Получи ключ доступа у администратора сервера."})
					return true
				var now:=Time.get_ticks_msec()
				if now-registration_clock>=1500:
					registration_clock=now
					key=store.register()
			elif ExpeditionAccountStore.valid_key(msg.get("key")):
				key=msg.key
			var digest:=store.authenticate(key)
			if digest=="" or account_sessions.has(digest):
				send_packet(p,{"type":"notice","text":"Вход недоступен: проверь ключ, заверши другой сеанс или повтори позже."})
				return true
			session.account=digest
			session.auth_origin="legacy"
			session.joined_at=Time.get_ticks_msec()
			account_sessions[digest]=id
			profile(session,key if msg.type=="register" else "")
			return true
		"create_hero":
			if session.account=="" or not ExpeditionState.integer(msg.get("slot"),0,3) or not ExpeditionNetworkRules.hero_name(msg.get("name")) or typeof(msg.get("role"))!=TYPE_STRING or not store.create_hero(session.account,int(msg.slot),msg.name,msg.role):
				send_packet(p,{"type":"notice","text":"Персонаж не создан: слот занят или данные неверны."})
				return true
			profile(session)
			return true
	return false

func _ready()->void:
	var mode:=OS.get_environment("SEAL_PUBLIC_MODE")
	if mode not in ["","0","1"]:
		printerr("NETWORK LAB: invalid SEAL_PUBLIC_MODE (use 0 or 1)")
		get_tree().quit(1)
		return
	public_mode=mode=="1"
	sky_presence_enabled=SkyPresence.enabled_from(OS.get_environment("SEAL_SKY_PRESENCE_REVISION"))
	closed_presence_enabled=SkyPresence.closed_from(OS.get_environment("SEAL_CLOSED_PRESENCE_REVISION"))
	add_child(email_auth)
	if not email_auth.configure():
		printerr("NETWORK LAB: invalid private email auth configuration")
		get_tree().quit(1)
		return
	email_auth.completed.connect(email_result)
	chat_enabled=public_mode and OS.get_environment("SEAL_CHAT_ENABLED") in ["","1"]
	feedback=ExpeditionFeedbackOutbox.new(OS.get_environment("SEAL_FEEDBACK_OUTBOX") if public_mode else "")
	heartbeat_path=OS.get_environment("SEAL_HEARTBEAT_PATH")
	if port<1024 or port>65535 or listener.listen(port,"127.0.0.1")!=OK:
		printerr("NETWORK LAB: failed to listen on local port")
		get_tree().quit(1)
		return
	var file_path:=OS.get_environment("SEAL_ACCOUNT_STORE")
	if public_mode and (file_path.is_empty() or not file_path.is_absolute_path() or file_path.begins_with("user://") or file_path.begins_with("res://")):
		printerr("NETWORK LAB: public server requires explicit absolute SEAL_ACCOUNT_STORE")
		get_tree().quit(1)
		return
	if file_path.is_empty():
		file_path="user://network_accounts_%d.json"%port
	store=ExpeditionAccountStore.new(file_path)
	if not store.healthy:
		printerr("NETWORK LAB: account store is damaged; no overwrite")
		get_tree().quit(1)
		return
	# Verify the public deployment volume is writable before readiness.
	# A malformed store was rejected above and is never overwritten.
	if public_mode and not store.flush():
		printerr("NETWORK LAB: public account volume is not writable")
		get_tree().quit(1)
		return
	if public_mode:
		print("NETWORK LAB: guest and legacy public registration disabled; verified email login ", "enabled" if email_auth.enabled else "disabled")
	_heartbeat(Time.get_ticks_msec())
	print("NETWORK LAB: listening on ws://127.0.0.1:",port)

func _heartbeat(now:int)->void:
	if heartbeat_path.is_empty() or now-heartbeat_at<HEARTBEAT_INTERVAL_MS:return
	if store==null or not store.healthy or not listener.is_listening():return
	var handle:=FileAccess.open(heartbeat_path,FileAccess.WRITE)
	if handle==null:
		printerr("NETWORK LAB: heartbeat path unavailable")
		get_tree().quit(1)
		return
	handle.store_string("ok\n")
	handle.close()
	heartbeat_at=now

func send_packet(p:WebSocketPeer,payload:Dictionary)->void:
	if p.get_ready_state()==WebSocketPeer.STATE_OPEN:
		p.send_text(JSON.stringify(payload))

func broadcast_chat_roster()->void:
	if not chat_enabled:return
	for account in chat.members:
		var peer_id:int=chat.members[account].player
		if peers.has(peer_id):send_packet(peers[peer_id].peer,chat.roster(account))

func remove_peer(id:int)->void:
	email_auth.cancel(id)
	if roam.has(id) and peers.has(id):
		var account:String=peers[id].account
		if chat.members.has(account):
			chat.leave(account)
			broadcast_chat_roster()
	roam.erase(id)
	if not peers.has(id):
		return
	var session:Dictionary=peers[id]
	var room:String=session.room
	if rooms.has(room):
		rooms[room].erase(id)
		if parties.has(room):
			parties[room].remove(id,Time.get_ticks_msec())
			exchanges[room].cancel_member(id)
		if rooms[room].is_empty():
			rooms.erase(room)
			parties.erase(room)
			exchanges.erase(room)
	if session.account!="" and account_sessions.get(session.account)==id:
		account_sessions.erase(session.account)
	(session.peer as WebSocketPeer).close()
	peers.erase(id)

func packet(id:int,raw:PackedByteArray)->void:
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	if raw.size()>ExpeditionFeedbackOutbox.MAX_PACKET:
		p.close(1009,"Packet too large")
		return
	var parsed:Variant=JSON.parse_string(raw.get_string_from_utf8())
	if typeof(parsed)!=TYPE_DICTIONARY:
		p.close(1008,"Invalid JSON")
		return
	var msg:Dictionary=parsed
	if email_auth.pending.has(id) and session.account=="":
		return
	if raw.size()>512 and msg.get("type")!="developer_feedback" and not (msg.get("type")=="chat_send" and raw.size()<=ExpeditionChatHub.MAX_PACKET):
		p.close(1009,"Packet too large")
		return
	if msg.get("type")=="developer_feedback":
		if session.account=="":
			send_packet(p,feedback.receipt(msg,"auth_required"))
		elif not feedback.valid_message(msg):
			send_packet(p,feedback.receipt(msg,"invalid"))
		elif Time.get_ticks_msec()-feedback_clock<500:
			send_packet(p,feedback.receipt(msg,"busy"))
		else:
			feedback_clock=Time.get_ticks_msec()
			send_packet(p,feedback.submit(session.account,msg,int(Time.get_unix_time_from_system())))
		return
	if msg.get("type") in ["chat_hello","chat_send","chat_block","chat_report","chat_roster_request"]:
		if not chat_enabled or session.account=="" or not roam.has(id):
			send_packet(p,{"type":"chat_control","status":"auth_required"})
			return
		var now:=Time.get_ticks_msec()
		if msg.type=="chat_hello":
			if msg.size()==1 and chat.control(session.account,now):
				chat.join(session.account,id,roam[id].name)
				broadcast_chat_roster()
			return
		if not chat.members.has(session.account):
			send_packet(p,{"type":"chat_control","status":"auth_required"})
			return
		match msg.type:
			"chat_send":
				var result:Dictionary=chat.send_message(session.account,msg,now)
				for output in result.outputs:
					var recipient:int=chat.members[output.account].player
					if peers.has(recipient):send_packet(peers[recipient].peer,output.payload)
				send_packet(p,result.ack)
			"chat_block":
				send_packet(p,chat.change_block(session.account,msg,now))
				send_packet(p,chat.roster(session.account))
			"chat_report":
				send_packet(p,chat.report(session.account,msg,now,int(Time.get_unix_time_from_system()),feedback))
			"chat_roster_request":
				if msg.size()==1 and chat.control(session.account,now):send_packet(p,chat.roster(session.account))
		return
	if roam.has(id):
		var member:Dictionary=roam[id]
		var current_scope:String=member.get("scope",RoamRules.WORLD)
		if msg.get("type")=="roam_switch":
			if session.account=="" or session.room!="" or not SkyPresence.valid_switch(member,msg,sky_presence_enabled,closed_presence_enabled):
				p.close(1008,"Invalid presence switch")
				return
			var target_scope:String=msg.world
			var transition:int=int(msg.transition)
			if SkyPresence.count_scope(roam,target_scope)>=SkyPresence.capacity(target_scope):
				send_packet(p,SkyPresence.switch_result(member,target_scope,transition,id,false))
				return
			# One authenticated member, atomically moved between visual scopes.
			# Account/chat/arena/persistent state is never changed.
			member.scope=target_scope
			member.state=RoamRules.state(msg)
			member.last=Time.get_ticks_msec()
			member.transition=transition
			send_packet(p,SkyPresence.switch_result(member,target_scope,transition,id,true))
			return
		if not SkyPresence.valid_position(current_scope,msg,sky_presence_enabled,closed_presence_enabled):
			p.close(1008,"Invalid presence input")
			return
		member.state=RoamRules.state(msg)
		member.last=Time.get_ticks_msec()
		return
	if msg.get("type")=="join_roam":
		var scope:String=SkyPresence.join_scope(msg,sky_presence_enabled,closed_presence_enabled)
		if session.account=="" or session.room!="" or scope=="":
			p.close(1008,"Invalid presence join")
			return
		if SkyPresence.count_scope(roam,scope)>=SkyPresence.capacity(scope):
			var notice:Dictionary={"type":"notice","text":"Комната друзей уже заполнена."}
			if SkyPresence.closed_scope(scope):notice.reason="room_full"
			send_packet(p,notice)
			return
		var capable:bool=SkyPresence.capability(msg,sky_presence_enabled,closed_presence_enabled)
		roam[id]={"name":msg.name,"origin":int(msg.origin),"class":int(msg["class"]),"state":RoamRules.state(msg),"last":Time.get_ticks_msec(),"scope":scope,"sky_capable":capable,"transition":0}
		send_packet(p,SkyPresence.welcome(scope,id,chat_enabled,msg.has("sky_revision"),capable,sky_presence_enabled))
		return
	if session.room=="":
		if account_request(id,msg):
			return
		var saved:Dictionary={}
		var hero_name:String=""
		var role:String=""
		if msg.get("type")=="join_account" and session.account!="" and ExpeditionState.integer(msg.get("slot"),0,3):
			var record:Variant=store.load_hero(session.account,int(msg.slot))
			if record!=null:
				hero_name=record.name
				role=record.hero.role
				saved=record.hero
		elif msg.get("type")=="join" and not public_mode and session.account=="" and ExpeditionNetworkRules.hero_name(msg.get("name")) and typeof(msg.get("role"))==TYPE_STRING:
			hero_name=msg.name
			role=msg.role
		if msg.get("version")!=ExpeditionNetworkRules.VERSION or not ExpeditionNetworkRules.room_code(msg.get("room")) or hero_name=="" or not ExpeditionParty.ROLES.has(role):
			p.close(1008,"Invalid join")
			return
		var room:String=msg.room
		if not rooms.has(room):
			rooms[room]=[]
			parties[room]=ExpeditionParty.new()
			exchanges[room]=ExpeditionExchange.new()
		if rooms[room].size()>=ExpeditionNetworkRules.MAX_ROOM:
			p.close(1008,"Room full")
			return
		var used:Array=[]
		for other in rooms[room]:
			used.append(peers[other].slot)
		var slot:=0
		while slot in used:
			slot+=1
		session.room=room
		session.slot=slot
		session.name=hero_name
		session.character=int(msg.slot) if not saved.is_empty() else -1
		session.pos=ExpeditionNetworkRules.spawn(slot)
		rooms[room].append(id)
		parties[room].add(id,role,saved)
		send_packet(p,{"type":"welcome","id":id,"version":ExpeditionNetworkRules.VERSION})
	elif msg.get("type")=="input" and ExpeditionNetworkRules.axis(msg.get("x")) and ExpeditionNetworkRules.axis(msg.get("z")):
		if typeof(msg.get("run",false))!=TYPE_BOOL:
			p.close(1008,"Invalid run flag")
			return
		session.run=msg.get("run",false)
		session.axis=Vector2(float(msg.x),float(msg.z))
		session.last_input=Time.get_ticks_msec()
	elif msg.get("type")=="trade":
		if not permit_mutation(session):return
		var party:ExpeditionParty=parties[session.room]
		var exchange:ExpeditionExchange=exchanges[session.room]
		var positions:Dictionary={}
		var authenticated:Dictionary={}
		for member in rooms[session.room]:
			positions[member]=peers[member].pos
			if peers[member].account!="" and peers[member].character>=0:
				authenticated[member]=true
		var now:=Time.get_ticks_msec()
		var accepted:=false
		match msg.get("action"):
			"offer":
				if ExpeditionState.integer(msg.get("buyer"),1,2147483647) and ExpeditionState.integer(msg.get("price"),0,10000) and typeof(msg.get("item"))==TYPE_STRING:
					accepted=exchange.offer(party,id,int(msg.buyer),msg.item,int(msg.price),positions,authenticated,now)
			"accept":
				if ExpeditionState.integer(msg.get("offer_id"),1,2147483647):
					accepted=exchange.accept(party,id,int(msg.offer_id),positions,authenticated,now)
					if accepted and not persist_room(session.room):
						return
			"cancel":
				if ExpeditionState.integer(msg.get("offer_id"),1,2147483647):
					accepted=exchange.cancel(id,int(msg.offer_id))
		if not accepted:
			send_packet(p,{"type":"notice","text":"Обмен недоступен: проверь участников, предмет, цену и дистанцию."})
	elif msg.get("type")=="action" and typeof(msg.get("action"))==TYPE_STRING and typeof(msg.get("target",""))==TYPE_STRING and str(msg.action) in ["quest","rest","revive","claim","engage","attack","skill","guard","potion","retreat","buy","sell","equip","craft","commission","chapter","rune","claim_blade","claim_armor","survey","trail_claim"]:
		if not permit_mutation(session):return
		var party:ExpeditionParty=parties[session.room]
		var positions:Dictionary={}
		for member in rooms[session.room]:
			positions[member]=peers[member].pos
		if party.act(id,msg.action,msg.get("target",""),msg.get("epoch"),positions,Time.get_ticks_msec()):
			if not persist_room(session.room):
				return
			if msg.action=="revive":
				session.pos=ExpeditionParty.CAMP
				session.axis=Vector2.ZERO
			session.last_input=0
		else:
			send_packet(p,{"type":"notice","text":"Действие недоступно: дистанция, очередь хода или условия задания."})
	else:
		p.close(1008,"Invalid input")

func permit_mutation(session:Dictionary)->bool:
	if not public_mode:return true
	var now:=Time.get_ticks_msec()
	if now-int(session.last_action)<PUBLIC_ACTION_INTERVAL_MS:return false
	session.last_action=now
	return true

func _process(delta:float)->void:
	if store==null or not store.healthy:
		get_tree().quit(1)
		return
	var now:=Time.get_ticks_msec()
	chat.prune(now)
	_heartbeat(now)
	while listener.is_connection_available():
		var stream:=listener.take_connection()
		if peers.size()>=ExpeditionNetworkRules.MAX_PEERS:
			stream.disconnect_from_host()
			continue
		var ws:=WebSocketPeer.new()
		ws.inbound_buffer_size=8192
		ws.outbound_buffer_size=32768
		ws.max_queued_packets=24
		if ws.accept_stream(stream)==OK:
			serial+=1
			peers[serial]={"peer":ws,"room":"","name":"","slot":-1,"pos":Vector2.ZERO,"axis":Vector2.ZERO,"joined_at":now,"last_input":now,"rate_time":now,"rate":0,"last_action":-60000,"last_auth":-60000,"auth_token":"","auth_origin":"","identity_kind":"","auth_checked":now,"account":"","character":-1,"stamina":100.0,"run":false,"exhausted":false,"running":false}
	for id in peers.keys():
		var session:Dictionary=peers[id]
		var ws:WebSocketPeer=session.peer
		ws.poll()
		if ws.get_ready_state()==WebSocketPeer.STATE_CLOSED or (roam.has(id) and now-int(roam[id].last)>RoamRules.TIMEOUT_MS) or (session.room=="" and not roam.has(id) and now-int(session.joined_at)>(120000 if session.account!="" else 10000)):
			remove_peer(id)
			continue
		if ws.get_ready_state()!=WebSocketPeer.STATE_OPEN:
			continue
		if session.auth_origin=="email" and now-int(session.auth_checked)>=RECHECK_MS:
			# Revocation/logout closes an active email session on bounded recheck.
			if now-int(session.auth_checked)>RECHECK_MS+10000:
				ws.close(1008,"Account session expired")
				continue
			if not email_auth.pending.has(id):
				email_auth.begin(id,"revalidate",{"token":session.auth_token})
		if now-int(session.rate_time)>=1000:
			session.rate_time=now
			session.rate=0
		while ws.get_available_packet_count()>0:
			session.rate+=1
			if session.rate>35:
				ws.close(1008,"Input rate exceeded")
				break
			packet(id,ws.get_packet())
			if not store.healthy:
				return
			if ws.get_ready_state()!=WebSocketPeer.STATE_OPEN:
				break
	accumulator=minf(accumulator+delta,0.20)
	while accumulator>=TICK:
		accumulator-=TICK
		for id in peers:
			var session:Dictionary=peers[id]
			if session.room=="":
				continue
			var axis:Vector2=session.axis if now-int(session.last_input)<750 and parties[session.room].can_move(id) else Vector2.ZERO
			var wants:bool=session.run and axis.length()>0.05
			if session.exhausted and (not wants or float(session.stamina)>=35):
				session.exhausted=false
			session.running=wants and not session.exhausted and float(session.stamina)>0
			session.stamina=clampf(float(session.stamina)+(-14.0 if session.running else 10.0)*TICK,0,100)
			if session.stamina<=0:
				session.exhausted=true
			session.pos=ExpeditionNetworkRules.move(session.pos,axis,TICK,parties[session.room].quest>=3,session.running)
		snapshot_clock+=TICK
		if snapshot_clock>=0.1:
			snapshot_clock=0
			if not roam.is_empty():
				# Separate rows and recipients per geometry revision. No Sky row
				# can be delivered to an old connection, even if areas overlap.
				for scope in [RoamRules.WORLD,SkyPresence.WORLD,SkyPresence.CLOSED_EARTH,SkyPresence.CLOSED_SKY]:
					if not SkyPresence.usable(scope,sky_presence_enabled,closed_presence_enabled):continue
					var presence_rows:Array=SkyPresence.rows_for(roam,scope,sky_presence_enabled,closed_presence_enabled)
					var packet:Dictionary=SkyPresence.snapshot(scope,presence_rows)
					for member in roam:
						if roam[member].get("scope",RoamRules.WORLD)==scope and peers.has(member):
							send_packet(peers[member].peer,packet)
			for room in rooms:
				var party:ExpeditionParty=parties[room]
				var positions:Dictionary={}
				for member in rooms[room]:
					positions[member]=peers[member].pos
				party.tick(now,positions)
				exchanges[room].expire(now)
				var roster:Array=[]
				for id in rooms[room]:
					var s:Dictionary=peers[id]
					roster.append({"id":id,"name":s.name,"x":s.pos.x,"z":s.pos.y,"account":s.account!="","running":s.running,"stamina":roundi(s.stamina)})
				for id in rooms[room]:
					send_packet(peers[id].peer,{"type":"snapshot","players":roster,"adventure":party.snapshot(now,id),"offers":exchanges[room].for_member(id,now)})

func _exit_tree()->void:
	for id in peers.keys():
		remove_peer(id)
	listener.stop()
