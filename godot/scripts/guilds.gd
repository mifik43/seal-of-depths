class_name ExpeditionGuilds
extends RefCounted
## Guild chapters share real campaign progression, but each quest is a
## one-time transaction. Deliveries consume items, rewards are mutually
## exclusive, and event counters advance only after accepting the mission.
const FACTIONS:={
	"watch":{"name":"Стража Гавани","desc":"Безопасность дороги и защита жителей.","titles":["Гость","Дозорный","Сержант","Герой Гавани"]},
	"atlas":{"name":"Гильдия картографов","desc":"Новые земли, руины и тайны.","titles":["Гость","Разведчик","Картограф","Мастер атласа"]},
	"craft":{"name":"Союз мастеров","desc":"Снабжение и профессиональное мастерство.","titles":["Гость","Ученик","Подмастерье","Мастер"]},
	"party":{"name":"Братство путников","desc":"Надёжные товарищи и общая работа.","titles":["Гость","Попутчик","Наставник","Командир"]},
}
const QUESTS:={
	"watch1":{"guild":"watch","name":"Следы у рощи","desc":"Три волка угрожают лесной тропе. Охоться после принятия поручения.","prev":"","event":"wolf","need":3,"xp":65,"gold":35,"kit":{"scout_coat":1,"potion":2}},
	"watch2":{"guild":"watch","name":"Разбойничья застава","desc":"Победи двух разбойников в лесных угодьях.","prev":"watch1","event":"bandit","need":2,"xp":90,"gold":48,"kit":{"hunter_bow":1,"ether":3}},
	"watch3":{"guild":"watch","name":"Серые жилы","desc":"Открой дорогу к Железному Дозору, победив голема и завершив обучение у кузнеца.","prev":"watch2","event":"city","need":1,"xp":140,"gold":85,"kit":{"riveted_vest":1,"field_tonic":4}},
	"atlas1":{"guild":"atlas","name":"Карта долины","desc":"Исследуй четыре разных места в Лесных угодьях. Ранее открытые места тоже засчитываются.","prev":"","event":"survey","need":4,"xp":70,"gold":38,"kit":{"trail_ration":4,"potion":2}},
	"atlas2":{"guild":"atlas","name":"Три вершины","desc":"На Северном перевале посетить Орлиную площадку, Ледяной каскад и Круг Великана.","prev":"atlas1","event":"highlands","need":3,"xp":100,"gold":60,"kit":{"frost_brew":3,"ward_ring":1}},
	"atlas3":{"guild":"atlas","name":"Память камня","desc":"Прочти три древние надписи в Крипте Забытых.","prev":"atlas2","event":"crypt","need":3,"xp":150,"gold":95,"kit":{"sun_pendant":1,"moon_distillate":2}},
	"craft1":{"guild":"craft","name":"Припасы для каравана","desc":"Принеси союзным мастерам три лунные травы и две железные руды.","prev":"","event":"delivery","need":1,"items":{"herb":3,"ore":2},"xp":55,"gold":35,"kit":{"hatchet":1,"herbal_knife":1}},
	"craft2":{"guild":"craft","name":"Договор с ремесленниками","desc":"Сдай две строганые доски и две кожаные полосы. Купленные или изготовленные вещи подходят.","prev":"craft1","event":"delivery","need":1,"items":{"planks":2,"leather_strip":2},"xp":85,"gold":55,"kit":{"polished_gem":2,"steel_blank":2}},
	"craft3":{"guild":"craft","name":"Знак мастера","desc":"Достигни третьего ранга в любой из шести профессий.","prev":"craft2","event":"craft_rank","need":3,"xp":120,"gold":80,"kit":{"river_amulet":1,"feast":3}},
	"party1":{"guild":"party","name":"Верное плечо","desc":"Заслужи или найми спутника и выполни шесть его полезных действий: атаки, защита, лечение или добыча.","prev":"","event":"ally","need":6,"xp":60,"gold":35,"kit":{"potion":4,"ether":2}},
	"party2":{"guild":"party","name":"Экспедиционный запас","desc":"Поручи спутникам добыть три ресурса после принятия задания. Инструменты и концентрация нужны.","prev":"party1","event":"ally_gather","need":3,"xp":90,"gold":55,"kit":{"field_tonic":4,"forest_broth":2}},
	"party3":{"guild":"party","name":"Клятва братства","desc":"Один из постоянных спутников должен достичь третьего уровня.","prev":"party2","event":"ally_rank","need":3,"xp":125,"gold":80,"kit":{"hunter_brigandine":1,"feast":2}},
}
const EVENT_TYPES:=["wolf","bandit","ally","ally_gather"]
var missions:Dictionary={}
func _init()->void:
	for id in QUESTS:missions[id]={"state":0,"count":0,"choice":""}

func rank(guild:String)->int:
	var total:=0
	for id in QUESTS:
		if QUESTS[id].guild==guild and missions[id].state==2:total+=1
	return total

func title(guild:String)->String:
	return str(FACTIONS[guild].titles[rank(guild)]) if FACTIONS.has(guild) else ""

func can_accept(id:String,hero:RefCounted)->bool:
	if not QUESTS.has(id) or hero.region!="frontier" or not hero.active_enemy.is_empty():return false
	var q:Dictionary=QUESTS[id]
	return missions[id].state==0 and (q.prev=="" or missions[q.prev].state==2)

func accept(id:String,hero:RefCounted)->bool:
	if not can_accept(id,hero):return false
	missions[id].state=1
	return true

func record(event:String)->void:
	if not event in EVENT_TYPES:return
	for id in QUESTS:
		if missions[id].state==1 and QUESTS[id].event==event:
			missions[id].count=mini(int(QUESTS[id].need),int(missions[id].count)+1)

func progress(id:String,hero:RefCounted)->int:
	if not QUESTS.has(id):return 0
	var q:Dictionary=QUESTS[id]
	if missions[id].state==2:return int(q.need)
	match q.event:
		"survey":return mini(int(q.need),hero.field_discoveries.size())
		"highlands":return mini(int(q.need),hero.highland_sites.size())
		"crypt":return mini(int(q.need),hero.deep_clues.size())
		"city":return int(hero.city_unlocked())
		"craft_rank":
			var best:=0
			for role in ExpeditionCrafting.ROLES:best=maxi(best,hero.crafting.rank(role))
			return mini(int(q.need),best)
		"ally_rank":
			var best:=0
			for role in ExpeditionCompanionRules.ROLES:
				if hero.ally_roster[role].permanent:best=maxi(best,hero.ally_rank(role))
			return mini(int(q.need),best)
		"delivery":
			for item in q.items:
				if hero.quantity(item)<int(q.items[item]):return 0
			return 1
	return int(missions[id].count)

func reward_text(id:String,choice:String,hero:RefCounted)->String:
	if not QUESTS.has(id):return ""
	var q:Dictionary=QUESTS[id]
	if choice=="coin":return "%d золота + %d XP"%[q.gold,q.xp]
	var lines:PackedStringArray=[]
	for item in q.kit:lines.append(str(hero.ITEMS[item].name)+" ×"+str(q.kit[item]))
	return " · ".join(lines)+" + "+str(q.xp)+" XP"

func can_claim(id:String,choice:String,hero:RefCounted)->bool:
	if not QUESTS.has(id) or not choice in ["coin","kit"] or hero.region!="frontier" or not hero.active_enemy.is_empty() or missions[id].state!=1:return false
	var q:Dictionary=QUESTS[id]
	if progress(id,hero)<int(q.need):return false
	if choice=="coin":return hero.gold+int(q.gold)<=100000
	for item in q.kit:
		if not hero.ITEMS.has(item):return false
		if hero.quantity(item)-int(q.get("items",{}).get(item,0))+int(q.kit[item])>99:return false
	return true

func claim(id:String,choice:String,hero:RefCounted)->bool:
	if not can_claim(id,choice,hero):return false
	var q:Dictionary=QUESTS[id]
	for item in q.get("items",{}):hero.take(item,int(q.items[item]))
	if choice=="coin":hero.gold+=int(q.gold)
	else:
		for item in q.kit:hero.give(item,int(q.kit[item]))
	missions[id].state=2
	missions[id].choice=choice
	hero.award(int(q.xp))
	return true

func tracked(hero:RefCounted)->Array[String]:
	var result:Array[String]=[]
	for id in QUESTS:
		if missions[id].state==1:
			result.append(str(QUESTS[id].name)+" · "+str(progress(id,hero))+"/"+str(QUESTS[id].need))
	return result

func save_data()->Dictionary:
	return missions.duplicate(true)

static func from_data(raw:Variant)->ExpeditionGuilds:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=QUESTS.size():return null
	var g:=ExpeditionGuilds.new()
	for id in QUESTS:
		var q:Dictionary=QUESTS[id]
		var row:Variant=raw.get(id)
		if typeof(row)!=TYPE_DICTIONARY or row.size()!=3 or not ExpeditionCompanionRules.integer(row.get("state"),0,2) or not ExpeditionCompanionRules.integer(row.get("count"),0,int(q.need)) or typeof(row.get("choice"))!=TYPE_STRING:return null
		var stage:int=row.state
		var count:int=row.count
		if (stage==2 and not row.choice in ["coin","kit"]) or (stage<2 and row.choice!="") or (stage==0 and count!=0) or (not q.event in EVENT_TYPES and count!=0) or (stage==2 and q.event in EVENT_TYPES and count!=int(q.need)):return null
		g.missions[id]={"state":stage,"count":count,"choice":row.choice}
	for id in QUESTS:
		var prev:String=QUESTS[id].prev
		if prev!="" and g.missions[id].state>0 and g.missions[prev].state!=2:return null
	return g
