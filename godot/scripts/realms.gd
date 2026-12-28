class_name ExpeditionRealms
extends RefCounted
## Quest-gated realms share ordinary equipment, travel and saved progression.
const REALMS := {
	"underworld":{"name":"Подземное царство","origin":"crypt","min":6,"item":"cinder_seal","need":{"ore":3,"gray_ore":3,"frost_shard":1},"normal":"nether_guard","boss":"magma_colossus","sites":["underworld_throne","underworld_truce","underworld_foundry"],"reward":"cinder_maul","cell":Vector2i(14,10),"quest":"Печать пепла","story":"Ардрах, царь Подземья, хочет сохранить перемирие. Исследуй тронный зал, мемориал и горную кузницу, усмири трёх взбунтовавшихся стражей и Магмового Колосса."},
	"undersea":{"name":"Жемчужное царство","origin":"moonwood","min":5,"item":"breath_pearl","need":{"moon_crystal":1,"herb":3,"silverleaf":1},"normal":"reef_guard","boss":"abyssal_leviathan","sites":["reef_garden","drowned_palace","abyss_gate"],"reward":"tide_sabre","cell":Vector2i(14,10),"quest":"Дыхание глубин","story":"Нерей просит вернуть покой затонувшему дворцу. Отыщи три святилища, одолей трёх рифовых стражей и древнего левиафана."},
	"skyrealm":{"name":"Небесное царство","origin":"highlands","min":4,"item":"sky_wings","need":{"frost_shard":2,"ram_horn":2,"timber":2},"normal":"cloud_guard","boss":"storm_eagle","sites":["sky_observatory","sky_sanctuary"],"reward":"storm_bow","cell":Vector2i(8,18),"quest":"Крылья ветров","story":"Аэлис хранит путь к звёздам. Посети обсерваторию и святилище ветра, победи трёх стражей облаков и грозового орла."}
}
static func fresh()->Dictionary:
	var out:Dictionary={}
	for id in REALMS:out[id]={"stage":0,"hunt":0,"kills":0,"boss":false,"sites":{}}
	return out

static func relic(id:String)->bool:
	return id in ["sky_wings","breath_pearl","cinder_seal"]

static func record_for_mob(kind:String)->String:
	for id in REALMS:
		if kind in [REALMS[id].normal,REALMS[id].boss]:return id
	return ""

static func is_boss(kind:String)->bool:
	var id:=record_for_mob(kind)
	return not id.is_empty() and REALMS[id].boss==kind

static func prereq(s:ExpeditionState,id:String)->bool:
	return REALMS.has(id) and s.level>=int(REALMS[id].min) and (id!="undersea" or s.highland_quest==2) and (id!="underworld" or not s.deep_reward.is_empty())

static func accept(s:ExpeditionState,id:String)->bool:
	if not prereq(s,id) or s.region!=REALMS[id].origin or not s.active_enemy.is_empty() or s.realm_progress[id].stage!=0:return false
	s.realm_progress[id].stage=1
	return true

static func ready(s:ExpeditionState,id:String)->bool:
	if not REALMS.has(id) or s.realm_progress[id].stage!=1 or not prereq(s,id):return false
	for ingredient in REALMS[id].need:
		if s.quantity(ingredient)<int(REALMS[id].need[ingredient]):return false
	return s.quantity(REALMS[id].item)==0

static func unlock(s:ExpeditionState,id:String)->bool:
	if not ready(s,id) or s.region!=REALMS[id].origin or not s.active_enemy.is_empty():return false
	for ingredient in REALMS[id].need:s.take(ingredient,REALMS[id].need[ingredient])
	s.give(REALMS[id].item)
	s.realm_progress[id].stage=2
	s.award(65)
	return true

static func permitted(s:ExpeditionState,id:String)->bool:
	return REALMS.has(id) and s.realm_progress[id].stage==2 and s.quantity(REALMS[id].item)==1 and s.accessory==REALMS[id].item and prereq(s,id)

static func visit(s:ExpeditionState,id:String,site:String)->bool:
	if s.region!=id or not permitted(s,id) or not site in REALMS[id].sites or s.realm_progress[id].sites.has(site):return false
	s.realm_progress[id].sites[site]=true
	s.record_adventure("discover",site)
	s.award(25)
	return true

static func record_kill(s:ExpeditionState,kind:String)->void:
	var id:=record_for_mob(kind)
	if id.is_empty() or s.region!=id:return
	if is_boss(kind):s.realm_progress[id].boss=true
	else:s.realm_progress[id].kills=mini(3,int(s.realm_progress[id].kills)+1)

static func hunt_accept(s:ExpeditionState,id:String)->bool:
	if s.region!=id or not permitted(s,id) or s.realm_progress[id].hunt!=0:return false
	s.realm_progress[id].hunt=1
	return true

static func hunt_ready(s:ExpeditionState,id:String)->bool:
	if not permitted(s,id):return false
	var p:Dictionary=s.realm_progress[id]
	return p.hunt==1 and p.kills==3 and p.boss and p.sites.size()==REALMS[id].sites.size() and s.quantity(REALMS[id].reward)==0

static func claim(s:ExpeditionState,id:String)->bool:
	if s.region!=id or not hunt_ready(s,id):return false
	s.realm_progress[id].hunt=2
	s.give(REALMS[id].reward)
	s.award(180)
	s.gold=mini(100000,s.gold+80)
	return true

static func safe_cell(id:String,c:Vector2i)->bool:
	return Rect2i(1,1,14,27).has_point(c) if id=="underworld" else Rect2i(1,8,11,9).has_point(c) if id=="undersea" else c.x<=10 if id=="skyrealm" else false

static func valid(raw:Variant,s:ExpeditionState,version:int)->bool:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=REALMS.size():return false
	for id in REALMS:
		var p:Variant=raw.get(id)
		if typeof(p)!=TYPE_DICTIONARY or p.size()!=5 or not ExpeditionState.integer(p.get("stage"),0,2) or not ExpeditionState.integer(p.get("hunt"),0,2) or not ExpeditionState.integer(p.get("kills"),0,3) or typeof(p.get("boss"))!=TYPE_BOOL or typeof(p.get("sites"))!=TYPE_DICTIONARY:return false
		if p.stage>0 and (version<16 or (id=="underworld" and version<17) or not prereq(s,id)):return false
		for site in p.sites:
			if not site in REALMS[id].sites or typeof(p.sites[site])!=TYPE_BOOL or not p.sites[site]:return false
		if p.stage<2 and (p.hunt>0 or p.kills>0 or p.boss or not p.sites.is_empty()):return false
		if s.quantity(REALMS[id].item)!=(1 if p.stage==2 else 0):return false
		if p.hunt==2 and (p.kills!=3 or not p.boss or p.sites.size()!=REALMS[id].sites.size()):return false
		if s.quantity(REALMS[id].reward)>0 and p.hunt!=2:return false
		for box in s.storage.values():
			if box.has(REALMS[id].item):return false
		if s.region==id and (p.stage!=2 or s.accessory!=REALMS[id].item):return false
	return true
