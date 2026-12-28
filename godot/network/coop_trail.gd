class_name ExpeditionCoopTrail
extends RefCounted
## Room-local voluntary scouting task. Positions and time come only from the
## host; rewards never mint gold, XP, inventory, or transferable equipment.
const LANDMARKS:={
	"western":{"name":"Западный обелиск","position":Vector2(12,20)},
	"north":{"name":"Северная стела","position":Vector2(24,16)},
	"eastern":{"name":"Восточный знак","position":Vector2(36,20)}
}
const PLATES:=[Vector2(20,20),Vector2(28,20)]
const CACHE:=Vector2(36,24)
const RADIUS:=1.4
const HOLD_MS:=2200
var surveyed:Dictionary={}
var eligible:Dictionary={}
var claimed:Dictionary={}
var unlocked:bool=false
var holders:Array[int]=[]
var hold_ms:int=0
var last_tick:int=-1

func scout(id:int,target:String,positions:Dictionary,active:Dictionary)->bool:
	if unlocked or not LANDMARKS.has(target) or surveyed.has(target) or not active.has(id) or not positions.has(id):return false
	if not nearby(positions[id],LANDMARKS[target].position,2.4):return false
	surveyed[target]=true
	eligible[id]=true
	return true

static func nearby(pos:Vector2,target:Vector2,distance:float)->bool:
	if pos.distance_to(target)>distance:return false
	for i in range(1,6):
		if not ExpeditionNetworkRules.walkable(pos.lerp(target,float(i)/6.0),true):return false
	return true

func reset_hold(now:int)->void:
	holders.clear()
	hold_ms=0
	last_tick=now

func remove(id:int)->void:
	eligible.erase(id)
	claimed.erase(id)
	if id in holders:reset_hold(-1)

func step(now:int,positions:Dictionary,active:Dictionary)->bool:
	if unlocked:return false
	if surveyed.size()!=LANDMARKS.size():
		reset_hold(now);return false
	var candidates:Array[int]=[]
	for plate in PLATES:
		var found:int=-1
		for id in active:
			if id not in candidates and positions.has(id) and nearby(positions[id],plate,RADIUS):
				found=int(id);break
		if found<0:
			reset_hold(now);return false
		candidates.append(found)
	if candidates!=holders:
		reset_hold(now)
		holders.assign(candidates)
		return false
	# Tick duration is capped to avoid rewarding a paused or stalled host.
	hold_ms=mini(HOLD_MS,hold_ms+clampi(now-last_tick,0,250))
	last_tick=now
	if hold_ms<HOLD_MS:return false
	unlocked=true
	for id in holders:eligible[id]=true
	return true

func can_claim(id:int,positions:Dictionary,active:Dictionary)->bool:
	return unlocked and eligible.has(id) and not claimed.has(id) and active.has(id) and positions.has(id) and nearby(positions[id],CACHE,2.4)

func claim(id:int,positions:Dictionary,active:Dictionary)->bool:
	if not can_claim(id,positions,active):return false
	claimed[id]=true
	return true

func snapshot(viewer:int)->Dictionary:
	return {"scouted":surveyed.keys(),"plates":holders.size(),"hold_ms":hold_ms,"unlocked":unlocked,"eligible":eligible.has(viewer),"claimed":claimed.has(viewer)}
