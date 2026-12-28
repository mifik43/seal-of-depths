class_name ExpeditionPetRules
extends RefCounted
## Original companion creatures. Food and effort are real inventory costs;
## actions don't create loot and cannot deal the final blow. One active pet.
const IDS:=["wolf","ram","wisp"]
const LEVEL_XP:=[0,25,60,110,180,270]
const MAX_ENERGY:=100
const PETS:={
	"wolf":{"name":"Сумрачный следопыт","role":"Разведчик","ability":"Быстрый укус","action":"attack","region":"wilds","level":2,"food":"dried_meat","food_count":2,"feed_restore":36,"cost":12,"cooldown":3.2,"reach":2.4,"description":"Приручается с половиной здоровья или меньше. Поддерживает ударом, но не добивает врага."},
	"ram":{"name":"Каменный бегун","role":"Защитник","ability":"Крепкие рога","action":"guard","region":"highlands","level":4,"food":"herb","food_count":3,"feed_restore":30,"cost":14,"cooldown":4.0,"reach":4.5,"description":"Приручается с травой, без ранения. Прикрывает хозяина от части урона."},
	"wisp":{"name":"Светляк ущелья","role":"Поддержка","ability":"Ледяное сияние","action":"heal","region":"highlands","level":6,"food":"frost_shard","food_count":1,"feed_restore":42,"cost":18,"cooldown":6.0,"reach":5.5,"description":"Приручается с половиной здоровья или меньше. Отдаёт энергию для лечения хозяина."}
}
static func fresh()->Dictionary:
	var roster:Dictionary={}
	for id in IDS:
		roster[id]={"owned":false,"xp":0,"energy":0,"name":PETS[id].name}
	return {"active":"","roster":roster}

static func integer(value:Variant,lo:int,hi:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

static func valid_name(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING:return false
	var name:String=value
	if name.length()<1 or name.length()>24 or name!=name.strip_edges():return false
	for i in range(name.length()):
		var c:=name.unicode_at(i)
		if c<32 or c==127 or (c>=128 and c<=159) or c in [60,62,91,93,0x2028,0x2029,0x202e,0x200b,0x200c,0x200d,0x200e,0x200f] or (c>=0x202a and c<=0x202e) or (c>=0x2066 and c<=0x2069):return false
	return true

static func validate(raw:Variant)->Dictionary:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=2 or typeof(raw.get("active"))!=TYPE_STRING or typeof(raw.get("roster"))!=TYPE_DICTIONARY or raw.roster.size()!=IDS.size():return {}
	if raw.active!="" and not raw.active in IDS:return {}
	var result:=fresh()
	for id in IDS:
		var e:Variant=raw.roster.get(id)
		if typeof(e)!=TYPE_DICTIONARY or e.size()!=4 or typeof(e.get("owned"))!=TYPE_BOOL or not integer(e.get("xp"),0,LEVEL_XP.back()) or not integer(e.get("energy"),0,MAX_ENERGY) or not valid_name(e.get("name")):return {}
		if not e.owned and (e.xp!=0 or e.energy!=0 or e.name!=PETS[id].name or raw.active==id):return {}
		result.roster[id]={"owned":e.owned,"xp":int(e.xp),"energy":int(e.energy),"name":e.name}
	result.active=raw.active
	return result

static func owned(book:Dictionary,id:String)->bool:
	return id in IDS and bool(book.get("roster",{}).get(id,{}).get("owned",false))

static func active_id(book:Dictionary)->String:
	var id:String=book.get("active","")
	return id if owned(book,id) else ""

static func rank(book:Dictionary,id:String)->int:
	if not owned(book,id):return 0
	var xp:int=book.roster[id].xp
	for i in range(LEVEL_XP.size()-1,-1,-1):
		if xp>=LEVEL_XP[i]:return i+1
	return 1

static func can_tame(state:Variant,book:Dictionary,id:String,nearby_kind:String,hp:int,max_hp:int)->bool:
	if not id in IDS or nearby_kind!=id or owned(book,id) or state.hp<=0 or state.active_enemy!="":return false
	var pet:Dictionary=PETS[id]
	if state.region!=pet.region or state.level<int(pet.level) or state.quantity(pet.food)<int(pet.food_count):return false
	if hp<=0 or max_hp<=0 or hp>max_hp:return false
	return id=="ram" or hp*2<=max_hp

static func tame(state:Variant,book:Dictionary,id:String,nearby_kind:String,hp:int,max_hp:int)->bool:
	# Caller verifies the actual live animal, physical proximity, lock and
	# LOS before calling. Domain verifies eligibility, never grants gold/loot.
	if not can_tame(state,book,id,nearby_kind,hp,max_hp):return false
	var pet:Dictionary=PETS[id]
	if not state.take(pet.food,pet.food_count):return false
	book.roster[id]={"owned":true,"xp":0,"energy":MAX_ENERGY,"name":pet.name}
	if active_id(book)=="":book.active=id
	return true

static func select_pet(book:Dictionary,id:String)->bool:
	if id!="" and not owned(book,id):return false
	book.active=id
	return true

static func feed(state:Variant,book:Dictionary,id:String)->bool:
	if not owned(book,id) or state.hp<=0 or state.active_enemy!="" or int(book.roster[id].energy)>=MAX_ENERGY:return false
	var pet:Dictionary=PETS[id]
	if not state.take(pet.food,1):return false
	book.roster[id].energy=mini(MAX_ENERGY,int(book.roster[id].energy)+int(pet.feed_restore))
	return true

static func rename_pet(book:Dictionary,id:String,name:String)->bool:
	if not owned(book,id) or not valid_name(name):return false
	book.roster[id].name=name
	return true

static func gain_victory(book:Dictionary)->bool:
	var id:=active_id(book)
	if id=="" or int(book.roster[id].energy)<=0:return false
	book.roster[id].xp=mini(LEVEL_XP.back(),int(book.roster[id].xp)+10)
	return true

static func act(state:Variant,book:Dictionary,context:String,amount:int=0)->Dictionary:
	var id:=active_id(book)
	if id=="" or state.hp<=0:return {}
	var pet:Dictionary=PETS[id]
	if context!=pet.action or int(book.roster[id].energy)<int(pet.cost):return {}
	var level:=rank(book,id)
	var result:=0
	match context:
		"attack":
			# amount = current enemy HP. Pets never kill; controller keeps
			# reward and defeat semantics identical to ordinary hero attacks.
			if amount<2:return {}
			result=mini(amount-1,2+level)
		"guard":
			# amount = actual incoming damage before the pet's reduction.
			# Keep at least one HP loss; bounded at 35% and absolute rank.
			if amount<3:return {}
			result=mini(2+level,mini(amount-1,floori(float(amount)*.35)))
		"heal":
			var maximum:int=state.stats().hp
			if state.hp>=maximum or state.hp*100>maximum*75:return {}
			result=mini(maximum-state.hp,3+level*2)
			state.hp+=result
		_:return {}
	if result<=0:return {}
	book.roster[id].energy=int(book.roster[id].energy)-int(pet.cost)
	return {"kind":context,"amount":result}
