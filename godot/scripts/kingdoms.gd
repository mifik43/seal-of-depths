class_name ExpeditionKingdoms
extends RefCounted
## Pure, original faction and characteristic rules. No inventory, scene,
## network, persistence, random numbers or mutation of the caller's data.
const ATTRIBUTES:=["strength","dexterity","intelligence","perception"]
const BASE:=10
const UNBOUND:="unbound"
const FACTIONS:=["earth","sky","underworld","water"]
const PROFESSION_CAP:=4
const ATTRIBUTE_NAMES:={
	"strength":"Сила",
	"dexterity":"Ловкость",
	"intelligence":"Интеллект",
	"perception":"Зоркость"
}
const ATTRIBUTE_DESCRIPTIONS:={
	"strength":"Физическая мощь и выносливость в тяжёлой работе.",
	"dexterity":"Координация, быстрота и точность движений.",
	"intelligence":"Знания, понимание магии и сложных ремёсел.",
	"perception":"Наблюдательность, внимание к опасности и деталям."
}

# The disappearance precedes the war. The truce is not a victory; all
# kingdoms recruit because they need living defenders, scholars and artisans.
const PROLOGUE:=[
	"Когда-то четыре царства хранили равновесие мира. Земной король, хранитель Печати глубин, исчез несколько столетий назад. Ни его тела, ни короны так и не нашли. Регентский совет удержал земные города, но прежний союз распался.",
	"Царь Подземной державы Ардрах решил, что пустой престол достался слабым по недоразумению. Он поднял легионы из шахт и древних крепостей, чтобы подчинить земли на поверхности. Небесные князья и владыки водных глубин вступили в войну: первые опасались утраты своих путей, вторые — захвата рек и портов.",
	"Война продолжалась поколениями. Сгорели пограничные крепости, опустели небесные гарнизоны и затонувшие города; в подземных залах больше некому было сторожить ворота. Когда воинов осталось слишком мало, четыре стороны подписали Перемирие Четырёх Печатей. Оно остановило открытые сражения, но не разрешило спор о земной короне.",
	"Теперь царства восстанавливают поселения, ищут новых воинов и обучают ремесленников. Посланники зовут тебя принести присягу одному из четырёх престолов. Кого ты поддержишь — и что узнаешь о пропавшем Земном короле — станет твоей собственной историей."
]
const KINGDOMS:={
	"earth":{
		"name":"Земное царство",
		"order":"Союз Хранителей Земли",
		"motto":"Сберечь то, что ещё стоит.",
		"recruiter":"Посланница регентского совета",
		"brief":"Земные города держатся на плечах кузнецов, дозорных и земледельцев. Совет ищет тех, кто восстановит крепости и отыщет след исчезнувшего короля.",
		"oath":"Клянусь защищать жителей земли и искать истину о пустом престоле.",
		"color":"#b58d57",
		"bonus":{"strength":2,"dexterity":1,"intelligence":0,"perception":1}
	},
	"sky":{
		"name":"Небесное царство",
		"order":"Стража Ветров",
		"motto":"Выше страха, дальше границ.",
		"recruiter":"Глашатай высот",
		"brief":"Небесные мосты осиротели после войны. Стража Ветров ищет быстрых разведчиков и мыслителей, чтобы вновь связать рассеянные острова.",
		"oath":"Клянусь хранить небесные пути и не оставлять спутников в беде.",
		"color":"#82aeca",
		"bonus":{"strength":0,"dexterity":2,"intelligence":1,"perception":1}
	},
	"underworld":{
		"name":"Подземная держава",
		"order":"Орден Глубинного Престола",
		"motto":"Знание твёрже камня.",
		"recruiter":"Хранитель подземных архивов",
		"brief":"Царь Ардрах начал захватническую войну, но его подданные заплатили за неё слишком дорого. Орден собирает исследователей, магов и мастеров, чтобы укрепить державу и найти иной путь к величию.",
		"oath":"Клянусь хранить тайны глубин и служить народу подземных залов.",
		"color":"#9d81b4",
		"bonus":{"strength":1,"dexterity":0,"intelligence":2,"perception":1}
	},
	"water":{
		"name":"Жемчужное царство",
		"order":"Братство Приливов",
		"motto":"Слышать глубину. Беречь берег.",
		"recruiter":"Глашатай Жемчужного престола",
		"brief":"Глубинные города хранят следы затонувших флотов. Братство ищет наблюдательных путешественников, лекарей и хранителей, способных защитить водные пути и вернуть миру доверие.",
		"oath":"Клянусь беречь живые воды и помнить цену долгой войны.",
		"color":"#50b5ba",
		"bonus":{"strength":0,"dexterity":1,"intelligence":1,"perception":2}
	}
}
# Every actual class contributes exactly four characteristic points.
const CLASS_BONUSES:={
	"warrior":{"strength":3,"dexterity":1,"intelligence":0,"perception":0},
	"mage":{"strength":0,"dexterity":0,"intelligence":3,"perception":1},
	"ranger":{"strength":0,"dexterity":2,"intelligence":0,"perception":2},
	"cleric":{"strength":1,"dexterity":0,"intelligence":2,"perception":1}
}
const PROFESSION_EFFECTS:={
	"smith":{"main":"strength","secondary":"dexterity"},
	"herbalist":{"main":"intelligence","secondary":"perception"},
	"leatherworker":{"main":"dexterity","secondary":"perception"},
	"woodworker":{"main":"strength","secondary":"intelligence"},
	"jeweler":{"main":"perception","secondary":"dexterity"},
	"cook":{"main":"perception","secondary":"intelligence"}
}

static func valid_kingdom(id:Variant,allow_unbound:bool=false)->bool:
	return typeof(id)==TYPE_STRING and (KINGDOMS.has(id) or (allow_unbound and id==UNBOUND))

static func valid_class(id:Variant)->bool:
	return typeof(id)==TYPE_STRING and CLASS_BONUSES.has(id)

static func can_choose(current:Variant,choice:Variant)->bool:
	# Use an explicit unbound legacy marker, not arbitrary absent/malformed IDs.
	return typeof(current)==TYPE_STRING and current==UNBOUND and valid_kingdom(choice)

static func info(id:Variant)->Dictionary:
	# Deep copy nested bonus dictionary; UI cannot mutate shared constants.
	return KINGDOMS[id].duplicate(true) if valid_kingdom(id) else {}

static func prologue()->String:
	return "\n\n".join(PROLOGUE)

static func zero()->Dictionary:
	return {"strength":0,"dexterity":0,"intelligence":0,"perception":0}

static func base_attributes()->Dictionary:
	var out:=zero()
	for key in ATTRIBUTES:out[key]=BASE
	return out

static func class_bonuses(id:Variant)->Dictionary:
	return CLASS_BONUSES[id].duplicate(true) if valid_class(id) else {}

static func kingdom_bonuses(id:Variant)->Dictionary:
	if not valid_kingdom(id,true):return {}
	return zero() if id==UNBOUND else KINGDOMS[id].bonus.duplicate(true)

static func valid_professions(ranks:Variant)->bool:
	# Missing role = locked. Explicit rank zero also means locked.
	# Require exact ints; never coerce booleans, strings, floats or negatives.
	if typeof(ranks)!=TYPE_DICTIONARY or ranks.size()>PROFESSION_EFFECTS.size():return false
	for key in ranks:
		if typeof(key)!=TYPE_STRING or not PROFESSION_EFFECTS.has(key):return false
		if typeof(ranks[key])!=TYPE_INT or ranks[key]<0 or ranks[key]>5:return false
	return true

static func profession_bonuses(ranks:Variant)->Dictionary:
	if not valid_professions(ranks):return {}
	var out:=zero()
	# Order of unlocking/training must never affect final characteristics.
	for role in PROFESSION_EFFECTS:
		var rank:int=int(ranks.get(role,0))
		if rank==0:continue
		var effect:Dictionary=PROFESSION_EFFECTS[role]
		out[effect.main]+=1 if rank<5 else 2
		if rank>=3:out[effect.secondary]+=1
	# Cap per-characteristic after summing, never by order of profession.
	for key in ATTRIBUTES:out[key]=mini(PROFESSION_CAP,out[key])
	return out

static func breakdown(kingdom_id:Variant,class_id:Variant,ranks:Variant={})->Dictionary:
	var faction:=kingdom_bonuses(kingdom_id)
	var c:=class_bonuses(class_id)
	var p:=profession_bonuses(ranks)
	if faction.is_empty() or c.is_empty() or p.is_empty():return {}
	var total:=base_attributes()
	for key in ATTRIBUTES:total[key]+=faction[key]+c[key]+p[key]
	return {"base":base_attributes(),"kingdom":faction,"class":c,"professions":p,"total":total}

static func attributes(kingdom_id:Variant,class_id:Variant,ranks:Variant={})->Dictionary:
	var b:=breakdown(kingdom_id,class_id,ranks)
	return b.total if not b.is_empty() else {}

static func total_bonus(bonus:Variant)->int:
	if typeof(bonus)!=TYPE_DICTIONARY or bonus.size()!=ATTRIBUTES.size():return -1
	var sum:=0
	for key in ATTRIBUTES:
		if not bonus.has(key) or typeof(bonus[key])!=TYPE_INT or bonus[key]<0:return -1
		sum+=bonus[key]
	return sum

static func format_bonuses(bonus:Variant)->String:
	if total_bonus(bonus)<0:return ""
	var parts:Array[String]=[]
	for key in ATTRIBUTES:
		if bonus[key]>0:parts.append("%s +%d"%[ATTRIBUTE_NAMES[key],bonus[key]])
	return " · ".join(parts) if not parts.is_empty() else "Без дополнительных очков"
