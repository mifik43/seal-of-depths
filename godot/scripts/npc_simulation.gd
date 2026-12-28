class_name ExpeditionNpcSimulation
extends RefCounted
## A small, deterministic settlement simulation for the solo campaign.
## Artisans study bounded, authored techniques, improve their craft through
## repeated experiments, consume their own supplies, and replace sold stock.
## This does not run code or generate arbitrary items and cannot award player
## XP/gold/materials by itself. Offline catch-up is deliberately capped.
const VERSION:=2
const LEGACY_ROLES:=["smith","herbalist"]
const SHIFT_MINUTES:=120
const OFFLINE_SHIFT_SECONDS:=1200
const OFFLINE_CAP_SECONDS:=8*60*60
const MAX_TURN:=1000000000
const MAX_STAMP:=4102444800
const MAX_SUPPLIES:=40
const ROLES:=["smith","herbalist","leatherworker","woodworker","jeweler","cook"]
const ROLE_NAMES:={"smith":"Борин · кузнец","herbalist":"Элина · алхимик","leatherworker":"Рута · кожевница","woodworker":"Яромир · плотник","jeweler":"Селена · ювелир","cook":"Марта · повар"}
const ROLE_OFFSET:={"smith":10,"herbalist":37,"leatherworker":17,"woodworker":23,"jeweler":41,"cook":53}
const ROLE_ITEMS:={
	"smith":["river_sabre","riveted_vest","tempered_spear","river_maul","river_plate"],
	"herbalist":["mint_draught","blue_elixir","amber_tonic","moon_distillate"],
	"leatherworker":["trail_leathers","field_wrap","studded_jerkin","hunter_brigandine","beastward_cloak"],
	"woodworker":["forest_wand","ranger_pike","carved_scepter","ash_staff"],
	"jeweler":["copper_band","river_amulet","ward_ring","sun_pendant","gem_scepter"],
	"cook":["trail_ration","forest_broth","hunter_roast","mountain_stew","feast"]
}
# Item definitions are also referenced by ExpeditionState.ITEMS. Keeping the
# stats here prevents disagreement between the workshop price and inventory.
const ITEMS:={
	"river_sabre":{"name":"Гаванская сабля","type":"weapon","atk":5,"school":"blade","price":38,"sell":12,"desc":"+5 АТК · рубящий клинок Борина"},
	"riveted_vest":{"name":"Клёпаная куртка","type":"armor","def":4,"price":42,"sell":14,"desc":"+4 ЗАЩ · мастерская Борина"},
	"tempered_spear":{"name":"Закалённое копьё","type":"weapon","atk":8,"school":"pierce","price":68,"sell":23,"desc":"+8 АТК · колющий наконечник"},
	"river_maul":{"name":"Речной боевой молот","type":"weapon","atk":9,"school":"impact","price":79,"sell":25,"desc":"+9 АТК · дробящий удар"},
	"river_plate":{"name":"Закалённый панцирь","type":"armor","def":7,"price":96,"sell":31,"desc":"+7 ЗАЩ · опытная работа кузнеца"},
	"mint_draught":{"name":"Мятный бальзам","type":"supply","price":16,"sell":5,"desc":"До +36 HP вне боя","heal_hp":36,"heal_mp":0},
	"blue_elixir":{"name":"Синий эликсир","type":"supply","price":16,"sell":5,"desc":"До +26 MP вне боя","heal_hp":0,"heal_mp":26},
	"amber_tonic":{"name":"Янтарный тоник","type":"supply","price":23,"sell":7,"desc":"До +32 HP и +16 MP вне боя","heal_hp":32,"heal_mp":16},
	"moon_distillate":{"name":"Лунный дистиллят","type":"supply","price":32,"sell":10,"desc":"До +48 HP и +23 MP вне боя","heal_hp":48,"heal_mp":23},
	"trail_leathers":ExpeditionCrafting.ITEMS["trail_leathers"],
	"field_wrap":ExpeditionCrafting.ITEMS["field_wrap"],
	"studded_jerkin":ExpeditionCrafting.ITEMS["studded_jerkin"],
	"hunter_brigandine":ExpeditionCrafting.ITEMS["hunter_brigandine"],
	"beastward_cloak":ExpeditionCrafting.ITEMS["beastward_cloak"],
	"forest_wand":ExpeditionCrafting.ITEMS["forest_wand"],
	"ranger_pike":ExpeditionCrafting.ITEMS["ranger_pike"],
	"carved_scepter":ExpeditionCrafting.ITEMS["carved_scepter"],
	"ash_staff":ExpeditionCrafting.ITEMS["ash_staff"],
	"copper_band":ExpeditionCrafting.ITEMS["copper_band"],
	"river_amulet":ExpeditionCrafting.ITEMS["river_amulet"],
	"ward_ring":ExpeditionCrafting.ITEMS["ward_ring"],
	"sun_pendant":ExpeditionCrafting.ITEMS["sun_pendant"],
	"gem_scepter":ExpeditionCrafting.ITEMS["gem_scepter"],
	"trail_ration":ExpeditionCrafting.ITEMS["trail_ration"],
	"forest_broth":ExpeditionCrafting.ITEMS["forest_broth"],
	"hunter_roast":ExpeditionCrafting.ITEMS["hunter_roast"],
	"mountain_stew":ExpeditionCrafting.ITEMS["mountain_stew"],
	"feast":ExpeditionCrafting.ITEMS["feast"]
}
# Rank gates harder techniques; time and accumulated experiment quality gate
# discoveries. A fixed recipe catalogue avoids arbitrary impossible gear.
const RULES:={
	"river_sabre":{"rank":0,"cost":2,"capacity":3},
	"riveted_vest":{"rank":9,"cost":3,"capacity":3},
	"tempered_spear":{"rank":23,"cost":4,"capacity":3},
	"river_maul":{"rank":39,"cost":4,"capacity":3},
	"river_plate":{"rank":55,"cost":5,"capacity":3},
	"mint_draught":{"rank":0,"cost":2,"capacity":6},
	"blue_elixir":{"rank":9,"cost":2,"capacity":6},
	"amber_tonic":{"rank":23,"cost":3,"capacity":5},
	"moon_distillate":{"rank":44,"cost":4,"capacity":5},
	"trail_leathers":{"rank":0,"cost":2,"capacity":3},
	"field_wrap":{"rank":9,"cost":2,"capacity":6},
	"studded_jerkin":{"rank":23,"cost":3,"capacity":3},
	"hunter_brigandine":{"rank":39,"cost":4,"capacity":3},
	"beastward_cloak":{"rank":55,"cost":5,"capacity":3},
	"forest_wand":{"rank":0,"cost":2,"capacity":3},
	"ranger_pike":{"rank":9,"cost":3,"capacity":3},
	"carved_scepter":{"rank":23,"cost":4,"capacity":3},
	"ash_staff":{"rank":45,"cost":5,"capacity":3},
	"copper_band":{"rank":0,"cost":2,"capacity":3},
	"river_amulet":{"rank":9,"cost":3,"capacity":3},
	"ward_ring":{"rank":23,"cost":4,"capacity":3},
	"sun_pendant":{"rank":39,"cost":4,"capacity":3},
	"gem_scepter":{"rank":55,"cost":5,"capacity":3},
	"trail_ration":{"rank":0,"cost":2,"capacity":6},
	"forest_broth":{"rank":9,"cost":2,"capacity":6},
	"hunter_roast":{"rank":23,"cost":3,"capacity":5},
	"mountain_stew":{"rank":39,"cost":4,"capacity":5},
	"feast":{"rank":55,"cost":4,"capacity":5}
}
var turn:int=0
var minutes:int=0
var offline_seconds:int=0
var artisans:Dictionary={}

func _init()->void:
	for role in ROLES:
		var progress:Dictionary={}
		var stock:Dictionary={}
		for id in ROLE_ITEMS[role]:
			progress[id]=0
			stock[id]=0
		artisans[role]={"rank":0,"supplies":8,"progress":progress,"stock":stock,"experiments":0,"produced":0,"activity":"idle","last_item":"","last_discovery":""}

static func _integer(value:Variant,lo:int,hi:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

static func _clock(value:int)->int:
	return clampi(int(Time.get_unix_time_from_system()) if value<0 else value,0,MAX_STAMP)

func advance(world_minutes:int)->void:
	# Active time comes from the same clock that controls resource regrowth.
	minutes+=clampi(world_minutes,0,1440)
	_run_turns(floori(float(minutes)/SHIFT_MINUTES))
	minutes%=SHIFT_MINUTES

func _run_turns(count:int)->void:
	for _i in range(clampi(count,0,OFFLINE_CAP_SECONDS/OFFLINE_SHIFT_SECONDS+1)):
		turn=mini(MAX_TURN,turn+1)
		for role in ROLES:
			_shift(role)

func _shift(role:String)->void:
	var art:Dictionary=artisans[role]
	# Each shift the settlement caravan brings independent workshop supplies.
	art.supplies=mini(MAX_SUPPLIES,int(art.supplies)+4)
	art.rank=mini(100,int(art.rank)+3)
	var learn_id:=""
	var best_progress:=-1
	var index:=0
	var role_offset:int=ROLE_OFFSET[role]
	# Continue a promising experiment rather than erasing past experience.
	# Stable recipe order and deterministic variation are used instead of RNG
	# driven by machine time, so batching and individual shifts agree.
	for id in ROLE_ITEMS[role]:
		var known:int=int(art.progress[id])
		if known<100 and int(art.rank)>=int(RULES[id].rank) and known>best_progress:
			best_progress=known
			learn_id=id
			index=ROLE_ITEMS[role].find(id)
	if learn_id!="" and art.supplies>=2:
		art.supplies-=2
		art.experiments=mini(MAX_TURN,int(art.experiments)+1)
		var improvement:=18+floori(float(art.rank)/9.0)+((turn*7+role_offset+index*11)%13)
		# Each success is added to the research already retained; the artisan
		# develops new techniques through experimentation, not player quests.
		art.progress[learn_id]=mini(100,int(art.progress[learn_id])+improvement)
		art.last_item=learn_id
		art.activity="research"
		if art.progress[learn_id]>=100:
			art.activity="learned"
			art.last_discovery=learn_id
	else:
		art.activity="idle"
		art.last_item=""
	# Craft at most one known recipe per workshop shift. Prefer whichever
	# shelf is least full, including a stocked item the player just bought.
	var product:=""
	var least_ratio:=2.0
	for id in ROLE_ITEMS[role]:
		var rule:Dictionary=RULES[id]
		var capacity:int=rule.capacity
		var amount:int=art.stock[id]
		if int(art.progress[id])<100 or amount>=capacity or int(art.supplies)<int(rule.cost):
			continue
		var ratio:=float(amount)/float(capacity)
		if ratio<least_ratio:
			product=id
			least_ratio=ratio
	if product!="":
		art.supplies-=int(RULES[product].cost)
		art.stock[product]+=1
		art.produced=mini(MAX_TURN,int(art.produced)+1)
		if art.activity!="learned":
			art.activity="crafted"
			art.last_item=product

func available(role:String)->Array[String]:
	var ids:Array[String]=[]
	if not artisans.has(role):
		return ids
	for id in ROLE_ITEMS[role]:
		if int(artisans[role].progress[id])>=100:
			ids.append(id)
	return ids

func stock_count(role:String,id:String)->int:
	if not artisans.has(role) or not ROLE_ITEMS[role].has(id):
		return 0
	return int(artisans[role].stock[id])

func activity_caption(role:String)->String:
	if not artisans.has(role):
		return "отдыхает"
	var art:Dictionary=artisans[role]
	match str(art.activity):
		"research":return "проводит опыт"
		"learned":return "открыл новую технику"
		"crafted":return {"smith":"куёт изделие","herbalist":"готовит зелье","leatherworker":"шьёт кожу","woodworker":"обрабатывает дерево","jeweler":"ограняет минерал","cook":"готовит блюдо"}.get(role,"работает")
		_:return "проверяет запасы"

func status_lines(role:String)->Array[String]:
	var result:Array[String]=[]
	if not artisans.has(role):
		return result
	var art:Dictionary=artisans[role]
	result.append("Мастерство NPC %d/100 · опыты %d · изделий %d"%[art.rank,art.experiments,art.produced])
	if art.last_discovery!="":
		result.append("Последнее открытие: "+str(ITEMS[art.last_discovery].name))
	var working:=""
	var best:=-1
	for id in ROLE_ITEMS[role]:
		var progress:int=art.progress[id]
		if progress<100 and progress>best and int(RULES[id].rank)<=int(art.rank):
			working=id
			best=progress
	if working!="":
		result.append("Исследует: %s · %d%%"%[ITEMS[working].name,best])
	elif available(role).size()==ROLE_ITEMS[role].size():
		result.append("Все доступные приёмы изучены; мастер производит товары.")
	else:
		result.append("Набирает опыт для новой техники.")
	if art.activity=="crafted":
		result.append("Только что изготовлено: "+str(ITEMS[art.last_item].name))
	result.append("Склад пополняется в независимых рабочих циклах, даже пока герой в другой локации.")
	return result

func can_purchase(role:String,id:String,hero:RefCounted)->bool:
	return hero!=null and hero.region=="frontier" and str(hero.active_enemy).is_empty() and ITEMS.has(id) and stock_count(role,id)>0 and hero.gold>=int(ITEMS[id].price) and int(hero.quantity(id))<99

func purchase(role:String,id:String,hero:RefCounted)->bool:
	if not can_purchase(role,id,hero):
		return false
	# Commit only after the actual hero inventory operation succeeded.
	if not hero.give(id):
		return false
	hero.gold-=int(ITEMS[id].price)
	artisans[role].stock[id]-=1
	return true

static func apply_tonic(id:String,hero:RefCounted)->bool:
	if hero==null or not ITEMS.has(id) or ITEMS[id].type!="supply" or not str(hero.active_enemy).is_empty():
		return false
	var item:Dictionary=ITEMS[id]
	var stats:Dictionary=hero.stats()
	var target_hp:=mini(int(stats.hp),int(hero.hp)+int(item.heal_hp))
	var target_mp:=mini(int(stats.mp),int(hero.mp)+int(item.heal_mp))
	if target_hp==int(hero.hp) and target_mp==int(hero.mp):
		return false
	if not hero.take(id):
		return false
	hero.hp=target_hp
	hero.mp=target_mp
	return true

func save_data(now:int=-1)->Dictionary:
	return {"schema":VERSION,"turn":turn,"minutes":minutes,"offline_seconds":offline_seconds,"saved_at":_clock(now),"artisans":artisans.duplicate(true)}

## Return null for malformed or unbounded state rather than mutating a live
## game. Older campaign saves simply construct a new simulation.
static func from_data(raw:Variant,now:int=-1)->ExpeditionNpcSimulation:
	if typeof(raw)!=TYPE_DICTIONARY:
		return null
	var d:Dictionary=raw
	if d.size()!=6 or not _integer(d.get("schema"),1,VERSION) or not _integer(d.get("turn"),0,MAX_TURN) or not _integer(d.get("minutes"),0,SHIFT_MINUTES-1) or not _integer(d.get("offline_seconds"),0,OFFLINE_SHIFT_SECONDS-1) or not _integer(d.get("saved_at"),0,MAX_STAMP) or typeof(d.get("artisans"))!=TYPE_DICTIONARY:
		return null
	var saved_roles:Array=LEGACY_ROLES if int(d.schema)==1 else ROLES
	if d.artisans.size()!=saved_roles.size():return null
	var sim:=ExpeditionNpcSimulation.new()
	sim.turn=int(d.turn)
	sim.minutes=int(d.minutes)
	sim.offline_seconds=int(d.offline_seconds)
	for role in saved_roles:
		var raw_art:Variant=d.artisans.get(role)
		if typeof(raw_art)!=TYPE_DICTIONARY:
			return null
		var art:Dictionary=raw_art
		if art.size()!=9 or not _integer(art.get("rank"),0,100) or not _integer(art.get("supplies"),0,MAX_SUPPLIES) or not _integer(art.get("experiments"),0,sim.turn) or not _integer(art.get("produced"),0,sim.turn) or int(art.rank)>mini(100,sim.turn*3) or typeof(art.get("progress"))!=TYPE_DICTIONARY or typeof(art.get("stock"))!=TYPE_DICTIONARY or typeof(art.get("last_item"))!=TYPE_STRING or typeof(art.get("last_discovery"))!=TYPE_STRING or not art.get("activity") in ["idle","research","learned","crafted"]:
			return null
		if art.progress.size()!=ROLE_ITEMS[role].size() or art.stock.size()!=ROLE_ITEMS[role].size():
			return null
		var clean:Dictionary=sim.artisans[role]
		for k in ["rank","supplies","experiments","produced"]:
			clean[k]=int(art[k])
		var stocked:int=0
		for id in ROLE_ITEMS[role]:
			var progress:Variant=art.progress.get(id)
			var stock:Variant=art.stock.get(id)
			if not _integer(progress,0,100) or not _integer(stock,0,RULES[id].capacity) or (int(progress)<100 and int(stock)>0) or (int(progress)>0 and (int(art.experiments)==0 or int(art.rank)<int(RULES[id].rank))):
				return null
			clean.progress[id]=int(progress)
			clean.stock[id]=int(stock)
			stocked+=int(stock)
		if stocked>int(art.produced):
			return null
		if art.last_item!="" and not ROLE_ITEMS[role].has(art.last_item):
			return null
		if art.last_discovery!="" and (not ROLE_ITEMS[role].has(art.last_discovery) or int(art.progress[art.last_discovery])!=100):
			return null
		if (art.activity=="idle")!=(art.last_item=="") or (art.activity in ["crafted","learned"] and int(art.progress[art.last_item])!=100) or (art.activity=="research" and int(art.progress[art.last_item])>=100):
			return null
		for k in ["activity","last_item","last_discovery"]:
			clean[k]=art[k]
	# A backward clock never produces a negative shift, while a large jump
	# is limited to 8 hours. No hero economy is advanced or rewarded here.
	var elapsed:=clampi(_clock(now)-int(d.saved_at),0,OFFLINE_CAP_SECONDS)
	var total:=sim.offline_seconds+elapsed
	sim._run_turns(floori(float(total)/OFFLINE_SHIFT_SECONDS))
	sim.offline_seconds=total%OFFLINE_SHIFT_SECONDS
	return sim
