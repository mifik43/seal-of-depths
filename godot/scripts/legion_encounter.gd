class_name ExpeditionLegionEncounter
extends RefCounted

## Original fortress challenge. Dungeon controller supplies physical player
## cells and verified kills. This object has no renderer, timers or RNG.
const VERSION:=1
const REGION:="legion_fort"
const ENTRY:=Rect2i(2,15,7,5)
const ASSAULT:=Rect2i(2,8,9,6)
const YARD:=Rect2i(12,8,9,6)
const COMMAND:=Rect2i(12,1,9,6)
const ARRIVAL:=Vector2i(4,17)
const BELLS:={1:Vector2i(6,16),2:Vector2i(10,10),3:Vector2i(16,8)}
const GATES:={1:[Vector2i(5,14),Vector2i(6,14)],2:[Vector2i(11,10),Vector2i(11,11)],3:[Vector2i(15,7),Vector2i(16,7)]}
const COVER:=[Vector2i(14,11),Vector2i(18,10),Vector2i(14,4),Vector2i(18,4)]
const COMMAND_COVER:=[Vector2i(14,4),Vector2i(18,4)]
const PLATFORMS:={"shield":Vector2i(13,12),"medic":Vector2i(19,9)}
const REWARD_CELL:=Vector2i(20,2)
const ENEMIES:={
	"legion_raider":{"name":"Осколочный легионер","hp":62,"atk":13,"def":3,"ac":13,"weak":["impact","fire"],"resist":["blade"],"xp":0,"gold":0,"style":"aggressive"},
	"legion_commander":{"name":"Маршал обломанных знамён","hp":225,"atk":25,"def":8,"ac":18,"weak":["light","impact"],"resist":["blade","pierce"],"xp":0,"gold":0,"style":"territorial"}
}
const WAVES:={
	1:[{"id":"legion_raider_1","kind":"legion_raider","cell":Vector2i(4,10)},{"id":"legion_raider_2","kind":"legion_raider","cell":Vector2i(8,10)}],
	2:[{"id":"legion_raider_3","kind":"legion_raider","cell":Vector2i(13,10)},{"id":"legion_raider_4","kind":"legion_raider","cell":Vector2i(18,9)},{"id":"legion_raider_5","kind":"legion_raider","cell":Vector2i(19,12)}],
	3:[{"id":"legion_commander","kind":"legion_commander","cell":Vector2i(16,3)}]
}
const TITLES:={1:"Штурм пролома",2:"Оборона двора",3:"Маршал обломанных знамён"}
const REWARDS:={
	"legion_edge":{"item":{"name":"Клинок Разбитого знамени","type":"weapon","atk":16,"school":"blade","price":0,"sell":0,"desc":"+16 АТК · единственная награда крепости"},"gold":110,"xp":200},
	"legion_mail":{"item":{"name":"Панцирь Осколочного легиона","type":"armor","def":10,"price":0,"sell":0,"desc":"+10 ЗАЩ · единственная награда крепости"},"gold":110,"xp":200},
	"legion_ring":{"item":{"name":"Перстень оборонца","type":"accessory","atk":2,"def":2,"price":0,"sell":0,"desc":"+2 АТК · +2 ЗАЩ · единственная награда крепости"},"gold":110,"xp":200}
}
const PATTERNS:=[
	{"id":"ring","name":"Кольцо раскола","damage":18},
	{"id":"row","name":"Взмах знамени","damage":20},
	{"id":"cross","name":"Разломный крест","damage":23}
]
var wave:int=0
var phase:String="idle"
var defeated:Dictionary={}
var used_platforms:Dictionary={}
var ward_charges:int=0
var boss_turn:int=0
var pending:Dictionary={}
var reward:String=""

static func near(a:Vector2i,b:Vector2i)->bool:
	return abs(a.x-b.x)+abs(a.y-b.y)<=1

static func walkable(c:Vector2i)->bool:
	if c in COVER:return false
	if ENTRY.has_point(c) or ASSAULT.has_point(c) or YARD.has_point(c) or COMMAND.has_point(c):return true
	for cells in GATES.values():
		if c in cells:return true
	return false

func gate_open(index:int)->bool:
	if not GATES.has(index):return false
	return wave>=index or (phase=="cleared" and wave+1==index)

func can_begin(index:int,cell:Vector2i)->bool:
	return BELLS.has(index) and near(cell,BELLS[index]) and walkable(cell) and not finished() and ((phase=="idle" and index==1 and wave==0) or (phase=="cleared" and index==wave+1))

func begin_wave(index:int,cell:Vector2i)->bool:
	if not can_begin(index,cell):return false
	wave=index
	phase="active"
	defeated.clear()
	used_platforms.clear()
	ward_charges=0
	boss_turn=0
	pending.clear()
	return true

func spawn_specs()->Array[Dictionary]:
	var list:Array[Dictionary]=[]
	if phase!="active" or not WAVES.has(wave):return list
	for spec in WAVES[wave]:
		if not defeated.has(spec.id):list.append(spec.duplicate(true))
	return list

func record_kill(token:String)->bool:
	if phase!="active" or defeated.has(token):return false
	var allowed:=false
	for spec in WAVES[wave]:
		if spec.id==token:allowed=true;break
	if not allowed:return false
	defeated[token]=true
	if defeated.size()==WAVES[wave].size():
		phase="cleared"
		ward_charges=0
		pending.clear()
	return true

func can_use_platform(id:String,cell:Vector2i,missing_hp:int=0)->bool:
	return wave==2 and phase=="active" and PLATFORMS.has(id) and near(cell,PLATFORMS[id]) and walkable(cell) and not used_platforms.has(id) and (id!="medic" or missing_hp>0)

func use_platform(id:String,cell:Vector2i,missing_hp:int=0)->Dictionary:
	# Two station consumables, not repeatable healing and never effective
	# during another stage. Controller applies the bounded heal it receives.
	if not can_use_platform(id,cell,missing_hp):return {}
	used_platforms[id]=true
	if id=="shield":
		ward_charges=2
		return {"kind":"guard","charges":2,"text":"Печать щита · два следующих удара ослаблены."}
	return {"kind":"heal","amount":mini(24,maxi(0,missing_hp)),"text":"Запас лекаря · до 24 HP."}

func consume_ward(damage:int)->int:
	if damage<=0:return maxi(0,damage)
	if wave!=2 or phase!="active" or ward_charges<=0:return damage
	ward_charges-=1
	return maxi(1,ceili(float(damage)*.55))

func boss_cell_valid(cell:Vector2i)->bool:
	return COMMAND.has_point(cell) and walkable(cell)

func advance_boss_turn(target:Vector2i)->Dictionary:
	# Every third verified commander turn announces a pattern. While one
	# is pending it cannot be overwritten by retrying the call.
	if wave!=3 or phase!="active" or not boss_cell_valid(target):return {}
	if not pending.is_empty():return pending.duplicate()
	boss_turn=mini(999999,boss_turn+1)
	if boss_turn%3!=0:return {}
	var pattern:int=(boss_turn/3-1)%PATTERNS.size()
	pending={"pattern":pattern,"center":[target.x,target.y]}
	return pending.duplicate()

func covered(cell:Vector2i)->bool:
	# Back of either real stone shield on the southern side of the marshal.
	return cell==Vector2i(14,5) or cell==Vector2i(18,5)

func threatened(cell:Vector2i)->bool:
	if pending.is_empty() or not boss_cell_valid(cell):return false
	var center:=Vector2i(int(pending.center[0]),int(pending.center[1]))
	match int(pending.pattern):
		0:return abs(cell.x-center.x)+abs(cell.y-center.y)<=2
		1:return cell.y==center.y
		2:return cell.x==center.x or cell.y==center.y
	return false

func hazard_cells()->Array[Vector2i]:
	var result:Array[Vector2i]=[]
	if pending.is_empty():return result
	for y in range(COMMAND.position.y,COMMAND.end.y):
		for x in range(COMMAND.position.x,COMMAND.end.x):
			var c:=Vector2i(x,y)
			if threatened(c):result.append(c)
	return result

func resolve_telegraph(cell:Vector2i,guarded:bool=false)->Dictionary:
	if wave!=3 or phase!="active" or pending.is_empty():return {}
	# Retreat outside the chamber is handled by the encounter controller's
	# reset; a legal movement into a safe cell is a dodge, not a random roll.
	if not boss_cell_valid(cell):return {}
	var p:Dictionary=PATTERNS[int(pending.pattern)]
	var hit:=threatened(cell)
	var damage:int=int(p.damage) if hit else 0
	if damage>0 and covered(cell) and p.id!="ring":damage=ceili(damage*.40)
	if damage>0 and guarded:damage=ceili(damage*.50)
	pending.clear()
	return {"kind":p.id,"name":p.name,"damage":damage,"avoided":not hit}

func finished()->bool:
	return wave==3 and phase=="cleared"

func can_claim(id:String,cell:Vector2i,capacity_ok:bool)->bool:
	return finished() and reward.is_empty() and REWARDS.has(id) and capacity_ok and walkable(cell) and near(cell,REWARD_CELL)

func claim_reward(id:String,cell:Vector2i,capacity_ok:bool)->Dictionary:
	if not can_claim(id,cell,capacity_ok):return {}
	reward=id
	return {"id":id,"count":1,"gold":REWARDS[id].gold,"xp":REWARDS[id].xp}

func reset()->bool:
	# Retreat/death resets this incomplete raid; killed enemies have no
	# individual loot/XP. A completed raid/reward cannot be farmed by reset.
	if finished():return false
	wave=0
	phase="idle"
	defeated.clear();used_platforms.clear()
	ward_charges=0
	boss_turn=0
	pending.clear()
	return true

func save_data()->Dictionary:
	return {"schema":VERSION,"wave":wave,"phase":phase,"defeated":defeated.duplicate(),"platforms":used_platforms.duplicate(),"ward":ward_charges,"boss_turn":boss_turn,"pending":pending.duplicate(true),"reward":reward}

static func integer(v:Variant,lo:int,hi:int)->bool:
	return (typeof(v)==TYPE_INT or typeof(v)==TYPE_FLOAT) and is_finite(float(v)) and float(v)==floor(float(v)) and float(v)>=lo and float(v)<=hi

static func from_data(raw:Variant)->ExpeditionLegionEncounter:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=9 or not integer(raw.get("schema"),VERSION,VERSION) or not integer(raw.get("wave"),0,3) or typeof(raw.get("phase"))!=TYPE_STRING or typeof(raw.get("defeated"))!=TYPE_DICTIONARY or typeof(raw.get("platforms"))!=TYPE_DICTIONARY or not integer(raw.get("ward"),0,2) or not integer(raw.get("boss_turn"),0,999999) or typeof(raw.get("pending"))!=TYPE_DICTIONARY or typeof(raw.get("reward"))!=TYPE_STRING:return null
	var e:=ExpeditionLegionEncounter.new()
	e.wave=int(raw.wave)
	e.phase=raw.phase
	if (e.wave==0 and e.phase!="idle") or (e.wave>0 and not e.phase in ["active","cleared"]):return null
	var valid_tokens:Dictionary={}
	for spec in WAVES.get(e.wave,[]):valid_tokens[spec.id]=true
	for token in raw.defeated:
		if typeof(token)!=TYPE_STRING or not valid_tokens.has(token) or typeof(raw.defeated[token])!=TYPE_BOOL or not raw.defeated[token]:return null
		e.defeated[token]=true
	if e.wave>0 and ((e.phase=="active" and e.defeated.size()>=valid_tokens.size()) or (e.phase=="cleared" and e.defeated.size()!=valid_tokens.size())):return null
	for id in raw.platforms:
		if e.wave!=2 or not PLATFORMS.has(id) or typeof(raw.platforms[id])!=TYPE_BOOL or not raw.platforms[id]:return null
		e.used_platforms[id]=true
	e.ward_charges=int(raw.ward)
	if e.ward_charges>0 and (e.wave!=2 or e.phase!="active" or not e.used_platforms.has("shield")):return null
	e.boss_turn=int(raw.boss_turn)
	if e.wave!=3 and e.boss_turn!=0:return null
	if not raw.pending.is_empty():
		var p:Dictionary=raw.pending
		if e.wave!=3 or e.phase!="active" or e.boss_turn<=0 or e.boss_turn%3!=0 or p.size()!=2 or not integer(p.get("pattern"),0,PATTERNS.size()-1) or int(p.pattern)!=(e.boss_turn/3-1)%PATTERNS.size() or typeof(p.get("center"))!=TYPE_ARRAY or p.center.size()!=2:return null
		if not integer(p.center[0],COMMAND.position.x,COMMAND.end.x-1) or not integer(p.center[1],COMMAND.position.y,COMMAND.end.y-1) or not e.boss_cell_valid(Vector2i(p.center[0],p.center[1])):return null
		e.pending={"pattern":int(p.pattern),"center":[int(p.center[0]),int(p.center[1])]}
	e.reward=raw.reward
	if not e.reward.is_empty() and (not e.finished() or not REWARDS.has(e.reward)):return null
	return e
