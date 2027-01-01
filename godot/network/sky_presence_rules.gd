extends RefCounted
## Private opt-in presence revision, visual only. Legacy rules kept byte-for-byte.
const Legacy=preload("res://network/roam_rules.gd")
const WORLD := "unity-0596-sky-r2"
const REVISION := 2
const CLOSED_EARTH := "unity-0596-earth-r3"
const CLOSED_SKY := "unity-0596-sky-r3"
const CLOSED_REVISION := 3
const CLOSED_CAPACITY := 8
const AREA := 26
const X_MIN := 5380.0
const X_MAX := 6620.0
const Z_MIN := -180.0
const Z_MAX := 180.0
const Y_MIN := -9.0
const Y_MAX := 70.0
const STATE_FIELDS := ["area","x","y","z","yaw","wings","run","fly","swim"]

static func enabled_from(value:String)->bool:
	return value=="2"

static func closed_from(value:String)->bool:
	return value=="3"

static func closed_scope(scope:String)->bool:
	return scope==CLOSED_EARTH or scope==CLOSED_SKY

static func usable(scope:String,enabled:bool,closed:bool)->bool:
	return scope==Legacy.WORLD or scope==WORLD and enabled or scope==CLOSED_EARTH and closed or scope==CLOSED_SKY and closed and enabled

static func capacity(scope:String)->int:
	return CLOSED_CAPACITY if closed_scope(scope) else ExpeditionNetworkRules.MAX_ROOM

static func closed_revision(value:Variant)->bool:
	return Legacy.integer(value,CLOSED_REVISION,CLOSED_REVISION)

static func revision(value:Variant)->bool:
	return Legacy.integer(value,REVISION,REVISION)

static func exact_keys(msg:Dictionary, keys:Array)->bool:
	return msg.size()==keys.size() and msg.has_all(keys)

static func sky_state(msg:Dictionary)->bool:
	if not Legacy.integer(msg.get("area"),AREA,AREA) or not Legacy.integer(msg.get("wings"),0,3):return false
	if not Legacy.number(msg.get("x"),X_MIN,X_MAX) or not Legacy.number(msg.get("z"),Z_MIN,Z_MAX) or not Legacy.number(msg.get("y"),Y_MIN,Y_MAX) or not Legacy.number(msg.get("yaw"),0.0,360.0):return false
	for flag in ["run","fly","swim"]:
		if typeof(msg.get(flag))!=TYPE_BOOL:return false
	return not msg.swim

static func valid_state(scope:String,msg:Dictionary)->bool:
	if scope==Legacy.WORLD or scope==CLOSED_EARTH:return Legacy.valid_state(msg)
	if scope==WORLD or scope==CLOSED_SKY:return sky_state(msg)
	return false

static func join_scope(msg:Dictionary,enabled:bool,closed:bool=false)->String:
	if msg.get("type")!="join_roam":return ""
	var requested:Variant=msg.get("world")
	if typeof(requested)==TYPE_STRING and closed_scope(requested):
		if not usable(requested,enabled,closed) or not closed_revision(msg.get("sky_revision")):return ""
		if not exact_keys(msg,STATE_FIELDS+["type","version","room","name","origin","class","world","sky_revision"]):return ""
		if msg.get("room")!=Legacy.ROOM or msg.get("version")!=ExpeditionNetworkRules.VERSION or not ExpeditionNetworkRules.hero_name(msg.get("name")) or not Legacy.integer(msg.get("origin"),0,3) or not Legacy.integer(msg.get("class"),0,6):return ""
		return requested if valid_state(requested,msg) else ""
	if msg.get("world")==Legacy.WORLD:
		# Existing unextended legacy packets and validation are unchanged.
		if msg.has("sky_revision") and not revision(msg.sky_revision):return ""
		return Legacy.WORLD if Legacy.valid_join(msg) else ""
	if not enabled or msg.get("world")!=WORLD or not revision(msg.get("sky_revision")):return ""
	if not exact_keys(msg,STATE_FIELDS+["type","version","room","name","origin","class","world","sky_revision"]):return ""
	if msg.get("room")!=Legacy.ROOM or msg.get("version")!=ExpeditionNetworkRules.VERSION or not ExpeditionNetworkRules.hero_name(msg.get("name")) or not Legacy.integer(msg.get("origin"),0,3) or not Legacy.integer(msg.get("class"),0,6):return ""
	return WORLD if sky_state(msg) else ""

static func capability(msg:Dictionary,enabled:bool,closed:bool=false)->bool:
	var scope:Variant=msg.get("world")
	if typeof(scope)==TYPE_STRING and closed_scope(scope):return usable(scope,enabled,closed) and closed_revision(msg.get("sky_revision"))
	return enabled and revision(msg.get("sky_revision"))

static func valid_position(scope:String,msg:Dictionary,enabled:bool,closed:bool=false)->bool:
	if msg.get("type")!="roam_position" or msg.get("world")!=scope:return false
	if closed_scope(scope):
		return usable(scope,enabled,closed) and closed_revision(msg.get("sky_revision")) and exact_keys(msg,STATE_FIELDS+["type","world","sky_revision"]) and valid_state(scope,msg)
	if scope==Legacy.WORLD:
		return Legacy.valid_state(msg)
	if scope!=WORLD or not enabled or not revision(msg.get("sky_revision")):return false
	return exact_keys(msg,STATE_FIELDS+["type","world","sky_revision"]) and sky_state(msg)

static func valid_switch(member:Dictionary,msg:Dictionary,enabled:bool,closed:bool=false)->bool:
	var from:String=member.get("scope",Legacy.WORLD)
	if closed_scope(from):
		if not member.get("sky_capable",false) or msg.get("type")!="roam_switch" or not usable(from,enabled,closed):return false
		if not exact_keys(msg,STATE_FIELDS+["type","version","from_world","world","sky_revision","transition"]):return false
		if msg.get("version")!=ExpeditionNetworkRules.VERSION or not closed_revision(msg.get("sky_revision")):return false
		var to:Variant=msg.get("world")
		if typeof(to)!=TYPE_STRING or not closed_scope(to) or not usable(to,enabled,closed) or to==from or msg.get("from_world")!=from:return false
		var previous:int=member.get("transition",0)
		return previous<2147483647 and Legacy.integer(msg.get("transition"),previous+1,previous+1) and valid_state(to,msg)
	if not enabled or not member.get("sky_capable",false) or msg.get("type")!="roam_switch":return false
	if not exact_keys(msg,STATE_FIELDS+["type","version","from_world","world","sky_revision","transition"]):return false
	if msg.get("version")!=ExpeditionNetworkRules.VERSION or not revision(msg.get("sky_revision")):return false
	var current:String=member.get("scope",Legacy.WORLD)
	var target:Variant=msg.get("world")
	if typeof(target)!=TYPE_STRING or target not in [Legacy.WORLD,WORLD] or msg.get("from_world")!=current or target==current:return false
	var prior:int=member.get("transition",0)
	if prior>=2147483647 or not Legacy.integer(msg.get("transition"),prior+1,prior+1):return false
	return valid_state(target,msg)

static func count_scope(roam:Dictionary,scope:String)->int:
	var count:int=0
	for item in roam.values():
		if item.get("scope",Legacy.WORLD)==scope:count+=1
	return count

static func rows_for(roam:Dictionary,scope:String,enabled:bool,closed:bool=false)->Array:
	var rows:Array=[]
	if not usable(scope,enabled,closed):return rows
	for id in roam:
		var item:Dictionary=roam[id]
		if item.get("scope",Legacy.WORLD)!=scope:continue
		if not valid_state(scope,item.state):continue
		# Only whitelisted visualization fields and known metadata.
		var row:Dictionary=Legacy.state(item.state)
		row.merge({"id":id,"name":item.name,"origin":item.origin,"class":item["class"]})
		rows.append(row)
	return rows

static func welcome(scope:String,id:int,chat:bool,probe:bool,capable:bool,sky_enabled:bool=false)->Dictionary:
	var packet:Dictionary={"type":"roam_welcome","world":scope,"version":ExpeditionNetworkRules.VERSION,"id":id,"chat_version":1 if chat else 0}
	if closed_scope(scope):
		packet.sky_revision=CLOSED_REVISION
		packet.capacity=CLOSED_CAPACITY
		packet.sky_travel=sky_enabled
	elif probe:packet.sky_revision=REVISION if capable else 0
	return packet

static func snapshot(scope:String,rows:Array)->Dictionary:
	var packet:Dictionary={"type":"roam_snapshot","world":scope,"players":rows}
	if closed_scope(scope):
		packet.sky_revision=CLOSED_REVISION
		packet.capacity=CLOSED_CAPACITY
	elif scope==WORLD:packet.sky_revision=REVISION
	return packet

static func switch_result(member:Dictionary,target:String,transition:int,id:int,accepted:bool)->Dictionary:
	var from:String=member.get("scope",Legacy.WORLD)
	var packet:Dictionary={"type":"roam_switch_ack" if accepted else "roam_switch_rejected","world":target if accepted else from,"target":target,"version":ExpeditionNetworkRules.VERSION,"sky_revision":CLOSED_REVISION if closed_scope(from) else REVISION,"transition":transition,"id":id}
	if closed_scope(from):
		packet.capacity=CLOSED_CAPACITY
		if not accepted:packet.reason="room_full"
	return packet
