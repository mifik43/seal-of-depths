extends RefCounted
## Presence-only protocol for the existing Unity 0.59.2 world. Client-reported
## coordinates are used solely for remote visualization. They never enter
## authoritative arena actions, inventory, saves, trading or combat.
const WORLD := "unity-0592"
const ROOM := "ZLATO"
const TIMEOUT_MS := 15000
const AREA_COUNT := 26
static func integer(value:Variant,low:int,high:int)->bool:
	return typeof(value) in [TYPE_INT,TYPE_FLOAT] and is_finite(float(value)) and float(value)==floorf(float(value)) and float(value)>=low and float(value)<=high
static func number(value:Variant,low:float,high:float)->bool:
	return typeof(value) in [TYPE_INT,TYPE_FLOAT] and is_finite(float(value)) and float(value)>=low and float(value)<=high
static func origin_x(area:int)->float:
	if area==4:return 4000.0
	if area<=3:return float(area*100)
	if area<=7:return 400.0+float(area-4)*100.0
	if area<=12:return 800.0+float(area-8)*100.0
	if area<=16:return 1300.0+float(area-13)*100.0
	return 1700.0+float(area-17)*100.0
static func valid_state(msg:Dictionary)->bool:
	if not integer(msg.get("area"),0,AREA_COUNT-1) or not integer(msg.get("wings"),0,3):return false
	if not number(msg.get("y"),-9.0,32.0) or not number(msg.get("yaw"),0.0,360.0):return false
	for flag in ["run","fly","swim"]:
		if typeof(msg.get(flag))!=TYPE_BOOL:return false
	if msg.fly and msg.swim:return false
	var area:=int(msg.area)
	if area==25:return number(msg.get("x"),256.0,1920.0) and number(msg.get("z"),-256.0,256.0)
	if area==4:return number(msg.get("x"),3740.0,4260.0) and number(msg.get("z"),-280.0,280.0)
	var x:=origin_x(area)
	return number(msg.get("x"),x-64.0,x+64.0) and number(msg.get("z"),-64.0,64.0)
static func valid_join(msg:Dictionary)->bool:
	return msg.get("world")==WORLD and msg.get("room")==ROOM and msg.get("version")==ExpeditionNetworkRules.VERSION and ExpeditionNetworkRules.hero_name(msg.get("name")) and integer(msg.get("origin"),0,3) and integer(msg.get("class"),0,6) and valid_state(msg)
static func state(msg:Dictionary)->Dictionary:
	# Explicit whitelist; no arbitrary client-supplied fields are rebroadcast.
	return {"area":int(msg.area),"x":float(msg.x),"y":float(msg.y),"z":float(msg.z),"yaw":float(msg.yaw),"run":msg.run,"fly":msg.fly,"swim":msg.swim,"wings":int(msg.wings)}
