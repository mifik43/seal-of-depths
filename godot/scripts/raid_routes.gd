class_name ExpeditionRaidRoutes
extends RefCounted
const RAIDS:={
	"seal_temple":{"name":"Храм трёх печатей","origin":"frontier","min":3,"cell":Vector2i(12,8),"desc":"Разбуди три алтаря в верной последовательности, победи хранителей и забери древнюю реликвию."},
	"legion_fort":{"name":"Крепость расколотого легиона","origin":"wilds","min":5,"cell":Vector2i(30,14),"desc":"Три этапа штурма, две защитные платформы, укрытия и атаки маршала по площади. При поражении незаконченный штурм начнётся заново."}
}
const TEMPLE_MOBS:=["temple_guard","seal_keeper"]
const FORT_MOBS:=["legion_raider_1","legion_raider_2","legion_raider_3","legion_raider_4","legion_raider_5","legion_commander"]
static func mob_region(id:String)->String:
	return "seal_temple" if id in TEMPLE_MOBS else "legion_fort" if id in FORT_MOBS else ""
static func boss(id:String)->bool:return id in ["seal_keeper","legion_commander"]
static func valid_temple(raw:Variant)->Dictionary:
	# JSON numeric values may be floats. Normalize exact integers only.
	if typeof(raw)!=TYPE_DICTIONARY:return {}
	var record:Dictionary=raw.duplicate(true)
	for key in ["version","progress","mistakes"]:
		var value:Variant=record.get(key)
		if typeof(value) not in [TYPE_INT,TYPE_FLOAT] or not is_finite(float(value)) or float(value)!=floor(float(value)):return {}
		record[key]=int(value)
	return record if ExpeditionTemplePuzzle.valid(record) else {}
