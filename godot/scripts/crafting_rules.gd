class_name ExpeditionCrafting
extends RefCounted
## Six separate player professions, not the NPC simulation's research state.
## Authored recipes and material costs keep the solo economy finite. Repeated
## work grants profession XP, and varied work is required for higher tiers.
const VERSION:=2
const MAX_COUNT:=200
const ROLES:=["smith","herbalist","leatherworker","woodworker","jeweler","cook"]
const ROLE_NAMES:={
	"smith":"Кузнечное дело",
	"herbalist":"Алхимия",
	"leatherworker":"Кожевенное дело",
	"woodworker":"Столярное дело",
	"jeweler":"Ювелирное дело",
	"cook":"Кулинария"
}
const TITLES:=["Ученик","Подмастерье","Ремесленник","Мастер","Магистр"]
const RANK_XP:=[0,12,32,62,100]
const RANK_VARIETY:=[0,1,2,3,4]
## Each new specialty has a practical apprenticeship with an actual
## authored recipe. No materials or products are granted just for accepting.
const MENTORS:={
	"leatherworker":{"name":"Рута","place":"Речная Гавань (10,9)","recipe":"leather_strip","brief":"Добудь шкуру лесного волка в лесных угодьях. Принеси её; вместе нарежем две кожаные полосы."},
	"woodworker":{"name":"Яромир","place":"Речная Гавань (9,12)","recipe":"plane_board","brief":"Принеси две единицы древесины. Ветки можно собрать руками, а дерево рубить топором. Вместе выстругаем три доски."},
	"jeweler":{"name":"Селена","place":"Речная Гавань (11,11)","recipe":"gem_powder","brief":"Собери три камня в лесных угодьях. Камни можно поднять руками. Перетрём их в минеральный порошок."},
	"cook":{"name":"Марта","place":"Речная Гавань (5,9)","recipe":"herb_spice","brief":"Собери две лунные травы в лесу или катакомбах. Вместе приготовим смесь пряных трав для походной кухни."}
}
## New inventory definitions. Legacy recipes and NPC products may also be
## player-crafted; their existing inventory definitions stay authoritative.
const ITEMS:={
	"steel_blank":{"name":"Стальная заготовка","type":"material","price":0,"sell":3,"desc":"Переплавленный железный слиток"},
	"herb_extract":{"name":"Концентрат трав","type":"material","price":0,"sell":1,"desc":"Основа для настоев"},
	"silver_resin":{"name":"Эссенция серебролиста","type":"material","price":0,"sell":0,"desc":"Сырьё для сложных эликсиров"},
	"leather_strip":{"name":"Кожаная полоса","type":"material","price":0,"sell":1,"desc":"Швы, ремни и переплёты"},
	"cured_hide":{"name":"Выделанная шкура","type":"material","price":0,"sell":3,"desc":"Подготовленная мастером кожа"},
	"wooden_grip":{"name":"Деревянная рукоять","type":"material","price":0,"sell":1,"desc":"Основа оружия"},
	"treated_board":{"name":"Пропитанная доска","type":"material","price":0,"sell":3,"desc":"Древесина для сложных изделий"},
	"gem_powder":{"name":"Минеральный порошок","type":"material","price":0,"sell":1,"desc":"Полировочный состав для ювелира"},
	"polished_gem":{"name":"Огранённый минерал","type":"material","price":0,"sell":3,"desc":"Камень для вставок и оправ"},
	"dried_meat":{"name":"Вяленое мясо","type":"material","price":0,"sell":1,"desc":"Заготовка для походных блюд"},
	"herb_spice":{"name":"Смесь пряных трав","type":"material","price":0,"sell":1,"desc":"Приправа для кулинарии"},
	"forge_knife":{"name":"Кованный нож","type":"weapon","atk":4,"school":"blade","price":30,"sell":4,"desc":"+4 АТК · ремесленный клинок"},
	"cleansing_salve":{"name":"Светлая лечебная мазь","type":"supply","price":34,"sell":6,"desc":"До +52 HP и +22 MP вне боя","heal_hp":52,"heal_mp":22},
	"field_wrap":{"name":"Травяная перевязь","type":"supply","price":13,"sell":2,"desc":"До +26 HP и +4 MP вне боя","heal_hp":26,"heal_mp":4},
	"trail_leathers":{"name":"Кожа путника","type":"armor","def":3,"price":26,"sell":4,"desc":"+3 ЗАЩ · кожевенное изделие"},
	"studded_jerkin":{"name":"Шипованная куртка","type":"armor","def":5,"price":54,"sell":10,"desc":"+5 ЗАЩ · усиленная кожа"},
	"hunter_brigandine":{"name":"Охотничья бригантина","type":"armor","def":6,"price":75,"sell":13,"desc":"+6 ЗАЩ · усилена рогом"},
	"beastward_cloak":{"name":"Плащ зверолова","type":"armor","def":7,"price":90,"sell":14,"desc":"+7 ЗАЩ · работа кожевника"},
	"forest_wand":{"name":"Жезл лесной коры","type":"weapon","atk":5,"school":"fire","price":35,"sell":5,"desc":"+5 АТК · огненный фокус"},
	"ranger_pike":{"name":"Лесная пика","type":"weapon","atk":7,"school":"pierce","price":57,"sell":10,"desc":"+7 АТК · длинное древко"},
	"carved_scepter":{"name":"Резной скипетр","type":"weapon","atk":8,"school":"light","price":70,"sell":11,"desc":"+8 АТК · световой фокус"},
	"ash_staff":{"name":"Ясеневый посох","type":"weapon","atk":9,"school":"fire","price":86,"sell":15,"desc":"+9 АТК · мастерская работа"},
	"copper_band":{"name":"Медное кольцо","type":"accessory","atk":1,"def":0,"price":28,"sell":4,"desc":"+1 АТК · отдельный слот украшения"},
	"river_amulet":{"name":"Амулет Гавани","type":"accessory","atk":0,"def":1,"price":34,"sell":6,"desc":"+1 ЗАЩ · отдельный слот украшения"},
	"ward_ring":{"name":"Кольцо защитника","type":"accessory","atk":0,"def":2,"price":65,"sell":8,"desc":"+2 ЗАЩ · отдельный слот украшения"},
	"sun_pendant":{"name":"Солнечная подвеска","type":"accessory","atk":2,"def":0,"price":72,"sell":8,"desc":"+2 АТК · отдельный слот украшения"},
	"gem_scepter":{"name":"Скипетр огранщика","type":"weapon","atk":9,"school":"light","price":82,"sell":13,"desc":"+9 АТК · сияющий самоцвет"},
	"trail_ration":{"name":"Походной паёк","type":"supply","price":12,"sell":2,"desc":"До +24 HP и +4 MP вне боя","heal_hp":24,"heal_mp":4},
	"forest_broth":{"name":"Лесной бульон","type":"supply","price":15,"sell":2,"desc":"До +34 HP и +7 MP вне боя","heal_hp":34,"heal_mp":7},
	"hunter_roast":{"name":"Жаркое охотника","type":"supply","price":19,"sell":4,"desc":"До +40 HP и +10 MP вне боя","heal_hp":40,"heal_mp":10},
	"mountain_stew":{"name":"Горное рагу","type":"supply","price":24,"sell":4,"desc":"До +45 HP и +16 MP вне боя","heal_hp":45,"heal_mp":16},
	"feast":{"name":"Пир путешественника","type":"supply","price":30,"sell":5,"desc":"До +48 HP и +22 MP вне боя","heal_hp":48,"heal_mp":22}
}
## Recipe IDs are distinct from outputs; all inputs are materials. This avoids
## consuming equipped gear, and intermediates link the different professions.
const RECIPES:={
	"smelt_iron":{"role":"smith","rank":1,"output":"iron_ingot","count":2,"xp":4,"need":{"ore":2,"timber":1}},
	"forge_knife":{"role":"smith","rank":1,"output":"forge_knife","count":1,"xp":5,"need":{"ore":2,"timber":1}},
	"steel_blank":{"role":"smith","rank":2,"output":"steel_blank","count":1,"xp":6,"need":{"iron_ingot":2,"timber":1}},
	"river_sabre":{"role":"smith","rank":2,"output":"river_sabre","count":1,"xp":7,"need":{"iron_ingot":3,"wooden_grip":1}},
	"riveted_vest":{"role":"smith","rank":3,"output":"riveted_vest","count":1,"xp":8,"need":{"iron_ingot":3,"cured_hide":1}},
	"tempered_spear":{"role":"smith","rank":3,"output":"tempered_spear","count":1,"xp":9,"need":{"steel_blank":2,"treated_board":1}},
	"river_maul":{"role":"smith","rank":4,"output":"river_maul","count":1,"xp":10,"need":{"steel_blank":3,"wooden_grip":1}},
	"river_plate":{"role":"smith","rank":5,"output":"river_plate","count":1,"xp":12,"need":{"steel_blank":3,"cured_hide":2,"iron_ingot":2}},
	"herb_extract":{"role":"herbalist","rank":1,"output":"herb_extract","count":1,"xp":4,"need":{"herb":2}},
	"silver_resin":{"role":"herbalist","rank":1,"output":"silver_resin","count":1,"xp":5,"need":{"silverleaf":2}},
	"mint_draught":{"role":"herbalist","rank":2,"output":"mint_draught","count":1,"xp":6,"need":{"herb_extract":2,"herb":1}},
	"blue_elixir":{"role":"herbalist","rank":2,"output":"blue_elixir","count":1,"xp":7,"need":{"herb_extract":2,"silver_resin":1}},
	"amber_tonic":{"role":"herbalist","rank":3,"output":"amber_tonic","count":1,"xp":8,"need":{"herb_extract":2,"bog_essence":1}},
	"moon_distillate":{"role":"herbalist","rank":4,"output":"moon_distillate","count":1,"xp":10,"need":{"herb_extract":2,"silver_resin":1,"frost_shard":1}},
	"cleansing_salve":{"role":"herbalist","rank":5,"output":"cleansing_salve","count":1,"xp":12,"need":{"herb_extract":2,"silver_resin":1,"bog_essence":2,"frost_shard":1}},
	"leather_strip":{"role":"leatherworker","rank":1,"output":"leather_strip","count":2,"xp":4,"need":{"wolf_pelt":1}},
	"cured_hide":{"role":"leatherworker","rank":1,"output":"cured_hide","count":1,"xp":5,"need":{"wolf_pelt":2,"herb":1}},
	"field_wrap":{"role":"leatherworker","rank":2,"output":"field_wrap","count":1,"xp":6,"need":{"leather_strip":1,"herb":2}},
	"trail_leathers":{"role":"leatherworker","rank":2,"output":"trail_leathers","count":1,"xp":7,"need":{"leather_strip":2,"cured_hide":1}},
	"studded_jerkin":{"role":"leatherworker","rank":3,"output":"studded_jerkin","count":1,"xp":8,"need":{"cured_hide":2,"iron_ingot":1}},
	"hunter_brigandine":{"role":"leatherworker","rank":4,"output":"hunter_brigandine","count":1,"xp":10,"need":{"cured_hide":2,"steel_blank":1,"ram_horn":1}},
	"beastward_cloak":{"role":"leatherworker","rank":5,"output":"beastward_cloak","count":1,"xp":12,"need":{"cured_hide":3,"steel_blank":1,"ram_horn":2}},
	"plane_board":{"role":"woodworker","rank":1,"output":"planks","count":3,"xp":4,"need":{"timber":2}},
	"wooden_grip":{"role":"woodworker","rank":1,"output":"wooden_grip","count":2,"xp":5,"need":{"planks":2}},
	"treated_board":{"role":"woodworker","rank":2,"output":"treated_board","count":1,"xp":6,"need":{"planks":2,"herb":1}},
	"forest_wand":{"role":"woodworker","rank":2,"output":"forest_wand","count":1,"xp":7,"need":{"wooden_grip":1,"treated_board":1,"herb_extract":1}},
	"ranger_pike":{"role":"woodworker","rank":3,"output":"ranger_pike","count":1,"xp":8,"need":{"treated_board":2,"iron_ingot":1}},
	"carved_scepter":{"role":"woodworker","rank":4,"output":"carved_scepter","count":1,"xp":10,"need":{"treated_board":2,"polished_gem":1}},
	"ash_staff":{"role":"woodworker","rank":5,"output":"ash_staff","count":1,"xp":12,"need":{"treated_board":3,"polished_gem":2,"frost_shard":1}},
	"gem_powder":{"role":"jeweler","rank":1,"output":"gem_powder","count":1,"xp":4,"need":{"stone_chunk":3}},
	"polished_gem":{"role":"jeweler","rank":1,"output":"polished_gem","count":1,"xp":5,"need":{"gem_powder":2,"ore":1}},
	"copper_band":{"role":"jeweler","rank":2,"output":"copper_band","count":1,"xp":6,"need":{"polished_gem":1,"iron_ingot":1}},
	"river_amulet":{"role":"jeweler","rank":2,"output":"river_amulet","count":1,"xp":7,"need":{"polished_gem":2,"leather_strip":1}},
	"ward_ring":{"role":"jeweler","rank":3,"output":"ward_ring","count":1,"xp":8,"need":{"polished_gem":2,"steel_blank":1}},
	"gem_scepter":{"role":"jeweler","rank":4,"output":"gem_scepter","count":1,"xp":10,"need":{"polished_gem":2,"treated_board":2,"silver_resin":1}},
	"sun_pendant":{"role":"jeweler","rank":5,"output":"sun_pendant","count":1,"xp":12,"need":{"polished_gem":3,"steel_blank":1,"frost_shard":1}},
	"dried_meat":{"role":"cook","rank":1,"output":"dried_meat","count":2,"xp":4,"need":{"wolf_meat":2,"herb":1}},
	"herb_spice":{"role":"cook","rank":1,"output":"herb_spice","count":1,"xp":5,"need":{"herb":2}},
	"trail_ration":{"role":"cook","rank":2,"output":"trail_ration","count":1,"xp":6,"need":{"dried_meat":1,"herb_spice":1}},
	"forest_broth":{"role":"cook","rank":2,"output":"forest_broth","count":1,"xp":7,"need":{"wolf_meat":1,"herb_spice":1}},
	"hunter_roast":{"role":"cook","rank":3,"output":"hunter_roast","count":1,"xp":8,"need":{"wolf_meat":2,"herb_spice":1}},
	"mountain_stew":{"role":"cook","rank":4,"output":"mountain_stew","count":1,"xp":10,"need":{"dried_meat":2,"herb_spice":1,"silverleaf":1}},
	"feast":{"role":"cook","rank":5,"output":"feast","count":1,"xp":12,"need":{"dried_meat":2,"herb_spice":2,"silverleaf":2}}
}
var crafts:Dictionary={}
var apprenticeships:Dictionary={}

func stage(role:String)->int:
	return int(apprenticeships.get(role,0))

func trained(role:String)->bool:
	return not MENTORS.has(role) or stage(role)==2

func accept_training(role:String,hero:RefCounted)->bool:
	if hero==null or hero.region!="frontier" or not str(hero.active_enemy).is_empty() or not MENTORS.has(role) or stage(role)!=0:return false
	apprenticeships[role]=1
	return true

func can_finish_training(role:String,hero:RefCounted)->bool:
	return hero!=null and hero.region=="frontier" and MENTORS.has(role) and stage(role)==1 and _can_make(role,MENTORS[role].recipe,hero)

func finish_training(role:String,hero:RefCounted)->bool:
	if not can_finish_training(role,hero) or not _make(MENTORS[role].recipe,hero):return false
	apprenticeships[role]=2
	hero.award(25)
	return true

func recipes_for(role:String)->Array[String]:
	var result:Array[String]=[]
	if not role in ROLES:return result
	for id in RECIPES:
		if RECIPES[id].role==role:result.append(id)
	return result

func experience(role:String,max_tier:int=5)->int:
	var total:=0
	for id in recipes_for(role):
		if int(RECIPES[id].rank)<=max_tier:
			total+=int(crafts.get(id,0))*int(RECIPES[id].xp)
	return total

func variety(role:String,max_tier:int=5)->int:
	var total:=0
	for id in recipes_for(role):
		if int(RECIPES[id].rank)<=max_tier and int(crafts.get(id,0))>0:total+=1
	return total

func rank(role:String,max_tier:int=5)->int:
	if not role in ROLES:return 0
	var xp:=experience(role,max_tier)
	var variety_count:=variety(role,max_tier)
	for tier in range(5,0,-1):
		if xp>=int(RANK_XP[tier-1]) and variety_count>=int(RANK_VARIETY[tier-1]):return tier
	return 1

func status_line(role:String)->String:
	if MENTORS.has(role) and not trained(role):
		return "%s · %s · наставник: %s, %s"%[ROLE_NAMES[role],"практическое задание" if stage(role)==1 else "не изучено",MENTORS[role].name,MENTORS[role].place]
	var tier:=rank(role)
	if tier<1:return ""
	var base:="%s · %s %d/5 · опыт %d · изделий освоено %d/%d"%[ROLE_NAMES[role],TITLES[tier-1],tier,experience(role),variety(role),recipes_for(role).size()]
	if tier<5:
		base+=" · следующий ранг: %d опыта и %d разных изделий"%[RANK_XP[tier],RANK_VARIETY[tier]]
	return base

func can_craft(role:String,id:String,hero:RefCounted)->bool:
	return trained(role) and _can_make(role,id,hero)

func _can_make(role:String,id:String,hero:RefCounted)->bool:
	if hero==null or not str(hero.active_enemy).is_empty() or not RECIPES.has(id):
		return false
	var recipe:Dictionary=RECIPES[id]
	if recipe.role!=role or int(recipe.rank)>rank(role) or int(hero.quantity(recipe.output))+int(recipe.count)>99:
		return false
	for ingredient in recipe.need:
		if int(hero.quantity(ingredient))<int(recipe.need[ingredient]):return false
	return true

func craft(role:String,id:String,hero:RefCounted)->bool:
	return can_craft(role,id,hero) and _make(id,hero)

func _make(id:String,hero:RefCounted)->bool:
	var rule:Dictionary=RECIPES[id]
	# Synchronous inventory transaction. A failed operation restores the
	# original quantities and never increments mastery.
	var snapshot:Dictionary=hero.inventory.duplicate()
	for ingredient in rule.need:
		if not hero.take(ingredient,int(rule.need[ingredient])):
			hero.inventory=snapshot
			return false
	if not hero.give(rule.output,int(rule.count)):
		hero.inventory=snapshot
		return false
	crafts[id]=mini(MAX_COUNT,int(crafts.get(id,0))+1)
	if hero.has_method("record_adventure"):hero.record_adventure("craft",rule.output)
	return true

func save_data()->Dictionary:
	return {"schema":VERSION,"crafts":crafts.duplicate(),"apprenticeships":apprenticeships.duplicate()}

static func _integer(value:Variant,lo:int,hi:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

static func from_data(raw:Variant)->ExpeditionCrafting:
	if typeof(raw)!=TYPE_DICTIONARY:return null
	var d:Dictionary=raw
	if not _integer(d.get("schema"),1,VERSION) or typeof(d.get("crafts"))!=TYPE_DICTIONARY or d.crafts.size()>RECIPES.size():return null
	var legacy:bool=int(d.schema)==1
	if d.size()!=(2 if legacy else 3):return null
	var result:=ExpeditionCrafting.new()
	if not legacy:
		if typeof(d.get("apprenticeships"))!=TYPE_DICTIONARY or d.apprenticeships.size()>MENTORS.size():return null
		for role in d.apprenticeships:
			if not MENTORS.has(role) or not _integer(d.apprenticeships[role],1,2):return null
			result.apprenticeships[role]=int(d.apprenticeships[role])
	for id in d.crafts:
		if not RECIPES.has(id) or not _integer(d.crafts[id],1,MAX_COUNT):return null
		result.crafts[id]=int(d.crafts[id])
		var role:String=RECIPES[id].role
		if MENTORS.has(role):
			if legacy:result.apprenticeships[role]=2
			elif not result.trained(role):return null
	# Trained old specialists may have started with a different recipe; that
	# existing history is sufficient evidence, so never require replaying it.
	for role in result.apprenticeships:
		if result.stage(role)==2 and result.variety(role)==0:return null
	# A history cannot bootstrap a high-tier recipe's own proficiency: its
	# first attempt required sufficient experience in earlier recipes.
	for id in result.crafts:
		var recipe:Dictionary=RECIPES[id]
		if int(recipe.rank)>1 and result.rank(recipe.role,int(recipe.rank)-1)<int(recipe.rank):return null
	return result

static func apply_supply(id:String,hero:RefCounted)->bool:
	if hero==null or not ITEMS.has(id) or ITEMS[id].type!="supply" or not str(hero.active_enemy).is_empty():return false
	var item:Dictionary=ITEMS[id]
	var stats:Dictionary=hero.stats()
	var target_hp:=mini(int(stats.hp),int(hero.hp)+int(item.heal_hp))
	var target_mp:=mini(int(stats.mp),int(hero.mp)+int(item.heal_mp))
	if target_hp==int(hero.hp) and target_mp==int(hero.mp):return false
	if not hero.take(id):return false
	hero.hp=target_hp
	hero.mp=target_mp
	return true
