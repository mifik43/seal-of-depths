extends "res://network/host.gd"
## Deliberately separate synthetic QA entrypoint. No changes to production host.
## Pre-auth instance fence on every socket, synthetic identity service only.
var qa_instance:String=""

func hex32(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()!=32:return false
	for c in value:
		if not c in "0123456789abcdef":return false
	return true

func private_path(path:String,mode:int,directory:bool)->bool:
	if directory:
		if not DirAccess.dir_exists_absolute(path):return false
	else:
		if not FileAccess.file_exists(path):return false
	var parent:=DirAccess.open(path.get_base_dir())
	if parent==null or parent.is_link(path.get_file()):return false
	return (int(FileAccess.get_unix_permissions(path))&511)==mode

func read_small(path:String)->Variant:
	if not private_path(path,384,false):return null
	var f:=FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()>2048:return null
	return JSON.parse_string(f.get_as_text())

func qa_configuration()->bool:
	if OS.get_environment("SEAL_QA_MODE")!="isolated-synthetic-v1":return false
	var root_path:=OS.get_environment("SEAL_QA_SANDBOX")
	qa_instance=OS.get_environment("SEAL_QA_INSTANCE")
	var origin:=OS.get_environment("SEAL_QA_ORIGIN")
	if not hex32(qa_instance) or not root_path.is_absolute_path() or root_path.simplify_path()!=root_path or root_path.get_file()!="seal-qa-"+qa_instance:return false
	for blocked in ["/srv/seal-coop","/data","/var/lib","/home/mif"]:
		if root_path==blocked or root_path.begins_with(blocked+"/"):return false
	var expression:=RegEx.new()
	if expression.compile("^https://[a-z0-9][a-z0-9.-]*\\.(test|invalid)(:[0-9]{1,5})?$")!=OK or expression.search(origin)==null:return false
	# Refuse symlink components, not just the final game directory.
	var path:=root_path
	while path!="/" and path!="":
		var base:=path.get_base_dir()
		var d:=DirAccess.open(base)
		if d==null or d.is_link(path.get_file()):return false
		if base==path:break
		path=base
	for q in [root_path,root_path+"/auth",root_path+"/game",root_path+"/xdg"]:
		if not private_path(q,448,true):return false
	var marker:Variant=read_small(root_path+"/qa-marker.json")
	if typeof(marker)!=TYPE_DICTIONARY or marker.size()!=3 or marker.get("mode")!="isolated" or marker.get("instance")!=qa_instance or marker.get("origin")!=origin:return false
	var ready:Variant=read_small(root_path+"/auth/service-ready.json")
	var internal_port:=OS.get_environment("SEAL_EMAIL_AUTH_INTERNAL_PORT")
	if not internal_port.is_valid_int() or int(internal_port)<1024 or int(internal_port)>65535 or typeof(ready)!=TYPE_DICTIONARY or ready.size()!=4 or ready.get("mode")!="isolated" or ready.get("instance")!=qa_instance or ready.get("internal_port")!=int(internal_port):return false
	if OS.get_environment("SEAL_PUBLIC_MODE")!="1" or OS.get_environment("SEAL_EMAIL_AUTH_ENABLED")!="1" or OS.get_environment("SEAL_CLOSED_PRESENCE_REVISION")!="3":return false
	if OS.get_environment("SEAL_ACCOUNT_STORE")!=root_path+"/game/accounts.json" or OS.get_environment("SEAL_AUTH_INTERNAL_SECRET_FILE")!=root_path+"/auth/internal.secret":return false
	if not private_path(root_path+"/game/accounts.json",384,false) or not private_path(root_path+"/auth/internal.secret",384,false):return false
	if not OS.get_environment("SEAL_FEEDBACK_OUTBOX").is_empty() or not OS.get_environment("SEAL_HEARTBEAT_PATH").is_empty():return false
	return true

func _ready()->void:
	if not qa_configuration():
		printerr("QA LAB: isolated synthetic configuration required; refusing startup")
		if is_instance_valid(email_auth):email_auth.free()
		get_tree().quit(1)
		return
	super._ready()

func packet(id:int,raw:PackedByteArray)->void:
	if not peers.has(id):return
	var session:Dictionary=peers[id]
	var p:WebSocketPeer=session.peer
	if raw.size()>ExpeditionFeedbackOutbox.MAX_PACKET:
		p.close(1009,"QA packet too large")
		return
	var parsed:Variant=JSON.parse_string(raw.get_string_from_utf8())
	if typeof(parsed)!=TYPE_DICTIONARY:
		p.close(1008,"QA invalid packet")
		return
	var msg:Dictionary=parsed
	if not session.get("qa_hello",false):
		if raw.size()>512 or msg.size()!=3 or msg.get("type")!="qa_hello" or msg.get("version")!=ExpeditionNetworkRules.VERSION or msg.get("instance")!=qa_instance:
			p.close(1008,"QA instance required before authentication")
			return
		session.qa_hello=true
		send_packet(p,{"type":"qa_hello","version":ExpeditionNetworkRules.VERSION,"mode":"isolated","instance":qa_instance,"world_revision":3,"capacity":8,"synthetic_mail":true})
		return
	# Deliberately only verified synthetic sessions, R3 presence and in-world chat.
	# No legacy registration/linking, mail feedback/outbox or arena mutations.
	var kind:Variant=msg.get("type")
	if kind not in ["login_session","join_roam","roam_position","roam_switch","chat_hello","chat_send","chat_block","chat_roster_request"]:
		p.close(1008,"QA operation unavailable")
		return
	if kind in ["join_roam","roam_position","roam_switch"]:
		if msg.get("world") not in ["unity-0596-earth-r3","unity-0596-sky-r3"] or msg.get("sky_revision")!=3:
			p.close(1008,"QA world revision required")
			return
	super.packet(id,raw)
