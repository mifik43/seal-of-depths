class_name ExpeditionAdventureJournal
extends RefCounted
## Pure, local, opt-in contracts. No calendar clock, streak, paid refresh,
## login pressure, inventory mutation or automatic reward grant.
const VERSION:int=1
const MAX_ACTIVE:int=2
const MAX_HISTORY:int=24
const MAX_CYCLE:int=100000
const CATEGORIES:Array[String]=["combat","gather","craft","explore","support","variety"]
const CATEGORY_NAMES:Dictionary={
	"combat":"Боевые вылазки","gather":"Добыча","craft":"Ремесло",
	"explore":"Исследование","support":"Спутники","variety":"Свободный поход"
}
const TITLES:Dictionary={
	"combat":["Дозорный троп","Защитник рубежей","Ветеран экспедиций"],
	"gather":["Собиратель","Знаток даров земли","Хранитель долин"],
	"craft":["Ремесленник","Мастер походов","Легенда мастерских"],
	"explore":["Странник","Картограф путей","Искатель горизонта"],
	"support":["Верный товарищ","Наставник отряда","Опора братства"],
	"variety":["Вольный путник","Многоопытный путешественник","Легенда дорог"]
}
const TITLE_THRESHOLDS:Array[int]=[3,10,25]
const EVENTS:Array[String]=["field_kill","gather_resource","craft","visit","discover","ally_action","ally_gather"]
const REGIONS:Array[String]=["dungeon","frontier","wilds","crypt","highlands","moonwood","obsidian","skyrealm","undersea","underworld","seal_temple","legion_fort"]
## Templates use explicit event verbs corresponding to successful game state
## mutations. Need/reward rows correspond to tiers 1/2/3.
## "subject" counts different event+subject pairs, "event" different activities.
const TEMPLATES:Dictionary={
	"watch_patrol":{"category":"combat","title":"Дозор на тропах","desc":"Побеждай противников в открытых областях.","events":["field_kill"],"distinct":"","need":[3,5,7],"gold":[11,17,25],"xp":[18,30,44]},
	"bestiary":{"category":"combat","title":"Следы разных зверей","desc":"Победи разные виды противников. Повтор одного вида не засчитывается.","events":["field_kill"],"distinct":"subject","need":[2,3,4],"gold":[10,16,24],"xp":[20,32,46]},
	"gather_supply":{"category":"gather","title":"Походный запас","desc":"Успешно добывай ресурсы; размер полученной пачки не влияет на счётчик.","events":["gather_resource"],"distinct":"","need":[4,6,8],"gold":[8,13,20],"xp":[12,22,32]},
	"naturalist":{"category":"gather","title":"Дары разных земель","desc":"Собери разные виды ресурсов, а не разные узлы одного вида.","events":["gather_resource"],"distinct":"subject","need":[2,3,4],"gold":[9,14,21],"xp":[14,24,34]},
	"workshop":{"category":"craft","title":"Работа у очага","desc":"Изготовь предметы по доступным рецептам. Каждое изготовление считается один раз.","events":["craft"],"distinct":"","need":[2,3,4],"gold":[8,12,18],"xp":[12,22,34]},
	"artisan":{"category":"craft","title":"Руки мастера","desc":"Изготовь разные предметы; повтор одного рецепта не продвигает поручение.","events":["craft"],"distinct":"subject","need":[2,3,4],"gold":[9,14,20],"xp":[15,25,37]},
	"route_log":{"category":"explore","title":"Дороги странника","desc":"Посети разные доступные области. Это коллекционное поручение с небольшой наградой опытом.","events":["visit"],"distinct":"subject","need":[2,2,3],"gold":[0,0,0],"xp":[3,5,8]},
	"survey":{"category":"explore","title":"Карта и путевые заметки","desc":"Посети разные области или открой новые места. Ранее открытые места не засчитываются автоматически.","events":["visit","discover"],"distinct":"subject","need":[2,3,4],"gold":[0,0,0],"xp":[4,7,10]},
	"companions":{"category":"support","title":"Плечом к плечу","desc":"Попроси действующего спутника успешно атаковать, защитить или лечить.","events":["ally_action"],"distinct":"","need":[3,5,7],"gold":[7,12,18],"xp":[14,24,35]},
	"caravan":{"category":"support","title":"Забота об отряде","desc":"Пусть спутники помогают в бою, лечат или добывают материалы.","events":["ally_action","ally_gather"],"distinct":"","need":[2,4,6],"gold":[6,11,17],"xp":[12,22,33]},
	"free_path":{"category":"variety","title":"Свободная экспедиция","desc":"Попробуй разные занятия: бой, добычу, ремесло, переходы, открытия или помощь союзников.","events":["field_kill","gather_resource","craft","visit","discover","ally_action","ally_gather"],"distinct":"event","need":[3,4,5],"gold":[11,17,25],"xp":[18,29,42]},
	"trailblazer":{"category":"variety","title":"Собственными руками","desc":"Разнообразь поход: побеждай, добывай, создавай предметы и посещай области.","events":["field_kill","gather_resource","craft","visit"],"distinct":"event","need":[3,3,4],"gold":[9,15,23],"xp":[16,26,38]}
}
const ROTATION:Dictionary={
	"combat":["watch_patrol","bestiary"],
	"gather":["gather_supply","naturalist"],
	"craft":["workshop","artisan"],
	"explore":["route_log","survey"],
	"support":["companions","caravan"],
	"variety":["free_path","trailblazer"]
}

var cycle:int=0
var active:Dictionary={}
var claimed_current:Array[String]=[]
var totals:Dictionary={}
var history:Array[Dictionary]=[]

func _init()->void:
	for category in CATEGORIES:totals[category]=0

## Suggested tier only. Integration can choose any valid tier allowed by
## progress; accepts are checked against the exact currently offered tier.
static func tier_for_level(level:int)->int:
	return 3 if level>=10 else 2 if level>=5 else 1

static func _integer(value:Variant,low:int,high:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floorf(float(value)) and float(value)>=float(low) and float(value)<=float(high)

static func _valid_subject(value:String)->bool:
	if value.is_empty() or value.length()>80:return false
	for i in range(value.length()):
		var u:=value.unicode_at(i)
		if not ((u>=97 and u<=122) or (u>=65 and u<=90) or (u>=48 and u<=57) or u in [45,95,58]):return false
	return true

static func _event_valid(event:String,subject:String)->bool:
	if not event in EVENTS or not _valid_subject(subject):return false
	if event=="visit":return subject in REGIONS
	if event=="ally_action":return subject in ["attack","guard","heal"]
	return true

static func _template(category:String,at_cycle:int)->String:
	var choices:Array=ROTATION.get(category,[])
	if choices.is_empty():return ""
	# A complete player-chosen expedition cycle, never the device clock.
	# Offset categories to make the mixed board varied every time.
	return str(choices[posmod(at_cycle+CATEGORIES.find(category),choices.size())])

static func _instance(at_cycle:int,template_id:String,tier:int)->String:
	return "%d:%s:%d"%[at_cycle,template_id,tier]

static func _need(template_id:String,tier:int)->int:
	return int(TEMPLATES[template_id].need[tier-1])

static func _reward_for(template_id:String,tier:int)->Dictionary:
	var t:Dictionary=TEMPLATES[template_id]
	return {"gold":int(t.gold[tier-1]),"xp":int(t.xp[tier-1])}

func _view(template_id:String,tier:int,id:String,progress:int=0,status:String="available")->Dictionary:
	var t:Dictionary=TEMPLATES[template_id]
	var values:=_reward_for(template_id,tier)
	return {"id":id,"template":template_id,"title":t.title,"desc":t.desc,"category":t.category,"category_name":CATEGORY_NAMES[t.category],"tier":tier,"need":_need(template_id,tier),"progress":progress,"status":status,"active":status in ["active","ready"],"claimed":status=="claimed","gold":values.gold,"xp":values.xp}

func _active_for_template(template_id:String)->String:
	for id in active:
		if active[id].template==template_id:return str(id)
	return ""

func offers(max_tier:int=1)->Array[Dictionary]:
	var tier:=clampi(max_tier,1,3)
	var result:Array[Dictionary]=[]
	for category in CATEGORIES:
		var template_id:=_template(category,cycle)
		var accepted_id:=_active_for_template(template_id)
		if not accepted_id.is_empty():
			var row:Dictionary=active[accepted_id]
			result.append(_view(template_id,int(row.tier),accepted_id,int(row.progress),"ready" if claimable(accepted_id) else "active"))
		elif template_id in claimed_current:
			# Preserve actual claimed tier even if hero levels up immediately.
			for row in history:
				if int(row.cycle)==cycle and row.template==template_id:
					result.append(_view(template_id,int(row.tier),row.id,_need(template_id,int(row.tier)),"claimed"))
					break
		else:
			result.append(_view(template_id,tier,_instance(cycle,template_id,tier)))
	return result

func active_contracts()->Array[Dictionary]:
	var result:Array[Dictionary]=[]
	for category in CATEGORIES:
		var id:=_active_for_template(_template(category,cycle))
		if not id.is_empty():
			var row:Dictionary=active[id]
			result.append(_view(row.template,int(row.tier),id,int(row.progress),"ready" if claimable(id) else "active"))
	return result

func can_accept(id:String,max_tier:int=1)->bool:
	if active.size()>=MAX_ACTIVE:return false
	for row in offers(max_tier):
		if row.id==id and row.status=="available":return true
	return false

func accept(id:String,max_tier:int=1)->bool:
	if not can_accept(id,max_tier):return false
	for row in offers(max_tier):
		if row.id==id:
			active[id]={"template":row.template,"tier":row.tier,"progress":0,"seen":[]}
			return true
	return false

func abandon(id:String)->bool:
	if not active.has(id):return false
	active.erase(id)
	return true

func can_refresh()->bool:
	return active.is_empty() and cycle<MAX_CYCLE

func refresh()->bool:
	if not can_refresh():return false
	cycle+=1
	claimed_current.clear()
	return true

func record(event:String,subject:String="")->int:
	# The game controller is the authority for whether an event happened.
	# Unknown event/subject pairs never manufacture progress.
	if not _event_valid(event,subject):return 0
	var advanced:=0
	for id in active:
		var row:Dictionary=active[id]
		var t:Dictionary=TEMPLATES[row.template]
		var target:=_need(row.template,int(row.tier))
		if int(row.progress)>=target or not event in t.events:continue
		if t.distinct!="":
			var key:=event if t.distinct=="event" else event+":"+subject
			if key in row.seen:continue
			row.seen.append(key)
		row.progress=int(row.progress)+1
		active[id]=row
		advanced+=1
	return advanced

func claimable(id:String)->bool:
	if not active.has(id):return false
	var row:Dictionary=active[id]
	return int(row.progress)==_need(row.template,int(row.tier)) and not row.template in claimed_current

## Pure preview. The controller checks caps before claim(), then applies the
## exact returned gold/xp synchronously and saves the enclosing hero.
func reward(id:String)->Dictionary:
	if not active.has(id):return {}
	var row:Dictionary=active[id]
	return _reward_for(row.template,int(row.tier))

func claim(id:String)->Dictionary:
	if not claimable(id):return {}
	var row:Dictionary=active[id]
	var t:Dictionary=TEMPLATES[row.template]
	var category:String=t.category
	var prior:=int(totals[category])
	var prize:=_reward_for(row.template,int(row.tier))
	active.erase(id)
	claimed_current.append(str(row.template))
	totals[category]=prior+1
	history.append({"id":id,"cycle":cycle,"template":row.template,"tier":row.tier})
	if history.size()>MAX_HISTORY:history.pop_front()
	var just_unlocked:Array[String]=[]
	for i in range(TITLE_THRESHOLDS.size()):
		if prior<TITLE_THRESHOLDS[i] and int(totals[category])>=TITLE_THRESHOLDS[i]:
			just_unlocked.append(str(TITLES[category][i]))
	prize["id"]=id
	prize["category"]=category
	prize["title"]=t.title
	prize["new_titles"]=just_unlocked
	return prize

func trophies()->Array[Dictionary]:
	var result:Array[Dictionary]=[]
	for category in CATEGORIES:
		for i in range(TITLE_THRESHOLDS.size()):
			var need:int=TITLE_THRESHOLDS[i]
			result.append({"id":category+":"+str(i+1),"category":category,"title":TITLES[category][i],"tier":i+1,"need":need,"progress":mini(need,int(totals[category])),"earned":int(totals[category])>=need})
	return result

func unlocked_titles()->Array[String]:
	var result:Array[String]=[]
	for row in trophies():
		if row.earned:result.append(str(row.title))
	return result

func completion_history()->Array[Dictionary]:
	var result:Array[Dictionary]=[]
	for i in range(history.size()-1,-1,-1):
		var row:=history[i]
		var view:=_view(row.template,int(row.tier),row.id,_need(row.template,int(row.tier)),"claimed")
		view["cycle"]=int(row.cycle)
		result.append(view)
	return result

func save_data()->Dictionary:
	return {"version":VERSION,"cycle":cycle,"active":active.duplicate(true),"claimed":claimed_current.duplicate(),"totals":totals.duplicate(),"history":history.duplicate(true)}

static func _valid_seen(seen:Variant,t:Dictionary,progress:int)->bool:
	if typeof(seen)!=TYPE_ARRAY:return false
	if t.distinct=="":return seen.is_empty()
	if seen.size()!=progress:return false
	var used:Dictionary={}
	for key in seen:
		if typeof(key)!=TYPE_STRING or key.length()>110 or used.has(key):return false
		used[key]=true
		if t.distinct=="event":
			if not key in t.events:return false
		else:
			var split:int=key.find(":")
			if split<1:return false
			var event:String=key.substr(0,split)
			var subject:String=key.substr(split+1)
			if not event in t.events or not _event_valid(event,subject):return false
	return true

## Missing old-save field is an empty journal. Any present malformed schema
## is rejected rather than silently granting currency or resetting claims.
static func from_data(raw:Variant)->ExpeditionAdventureJournal:
	if raw==null:return ExpeditionAdventureJournal.new()
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=6 or not _integer(raw.get("version"),VERSION,VERSION) or not _integer(raw.get("cycle"),0,MAX_CYCLE):return null
	var a:Variant=raw.get("active")
	var c:Variant=raw.get("claimed")
	var t:Variant=raw.get("totals")
	var h:Variant=raw.get("history")
	if typeof(a)!=TYPE_DICTIONARY or a.size()>MAX_ACTIVE or typeof(c)!=TYPE_ARRAY or c.size()>CATEGORIES.size() or typeof(t)!=TYPE_DICTIONARY or t.size()!=CATEGORIES.size() or typeof(h)!=TYPE_ARRAY or h.size()>MAX_HISTORY:return null
	var j:=ExpeditionAdventureJournal.new()
	j.cycle=int(raw.cycle)
	for category in CATEGORIES:
		if not _integer(t.get(category),0,j.cycle+1):return null
		j.totals[category]=int(t[category])
	var claimed_set:Dictionary={}
	for template_id in c:
		if typeof(template_id)!=TYPE_STRING or not TEMPLATES.has(template_id) or claimed_set.has(template_id):return null
		if _template(TEMPLATES[template_id].category,j.cycle)!=template_id:return null
		claimed_set[template_id]=true
		j.claimed_current.append(template_id)
	var active_templates:Dictionary={}
	for id in a:
		var row:Variant=a[id]
		if typeof(id)!=TYPE_STRING or id.length()>100 or typeof(row)!=TYPE_DICTIONARY or row.size()!=4:return null
		var template_id:Variant=row.get("template")
		if typeof(template_id)!=TYPE_STRING or not TEMPLATES.has(template_id) or claimed_set.has(template_id) or active_templates.has(template_id):return null
		var def:Dictionary=TEMPLATES[template_id]
		if _template(def.category,j.cycle)!=template_id or not _integer(row.get("tier"),1,3):return null
		var tier:=int(row.tier)
		if id!=_instance(j.cycle,template_id,tier) or not _integer(row.get("progress"),0,_need(template_id,tier)):return null
		var progress:=int(row.progress)
		if not _valid_seen(row.get("seen"),def,progress):return null
		active_templates[template_id]=true
		j.active[id]={"template":template_id,"tier":tier,"progress":progress,"seen":row.seen.duplicate()}
	var counts:Dictionary={}
	for category in CATEGORIES:counts[category]=0
	var historic_ids:Dictionary={}
	var historic_cycles:Dictionary={}
	var latest_cycle:=-1
	var current_history:Dictionary={}
	for row in h:
		if typeof(row)!=TYPE_DICTIONARY or row.size()!=4 or not _integer(row.get("cycle"),0,j.cycle) or not _integer(row.get("tier"),1,3):return null
		var template_id:Variant=row.get("template")
		var id:Variant=row.get("id")
		if typeof(template_id)!=TYPE_STRING or not TEMPLATES.has(template_id) or typeof(id)!=TYPE_STRING:return null
		var row_cycle:=int(row.cycle)
		var tier:=int(row.tier)
		var category:String=TEMPLATES[template_id].category
		var per_cycle_key:=str(row_cycle)+":"+category
		if row_cycle<latest_cycle or _template(category,row_cycle)!=template_id or id!=_instance(row_cycle,template_id,tier) or historic_ids.has(id) or historic_cycles.has(per_cycle_key) or j.active.has(id):return null
		historic_ids[id]=true
		historic_cycles[per_cycle_key]=true
		latest_cycle=row_cycle
		counts[category]=int(counts[category])+1
		if row_cycle==j.cycle:current_history[template_id]=true
		j.history.append({"id":id,"cycle":row_cycle,"template":template_id,"tier":tier})
	if current_history.size()!=claimed_set.size():return null
	for template_id in claimed_set:
		if not current_history.has(template_id):return null
	for category in CATEGORIES:
		if int(j.totals[category])<int(counts[category]) or (h.size()<MAX_HISTORY and int(j.totals[category])!=int(counts[category])):return null
	return j
