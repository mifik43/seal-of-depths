class_name ExpeditionBuildRules
extends RefCounted
const WORLD_SIZE:=Vector2i(61,43)
const PLOTS:=[Rect2i(38,13,16,15),Rect2i(8,29,18,10)]
const TREES:=[Vector2i(8,5),Vector2i(9,8),Vector2i(10,12),Vector2i(12,4),Vector2i(14,5),Vector2i(18,5),Vector2i(19,8),Vector2i(21,11),Vector2i(23,7),Vector2i(8,20),Vector2i(11,18),Vector2i(12,24),Vector2i(15,26),Vector2i(20,18),Vector2i(24,24),Vector2i(26,22),Vector2i(31,23),Vector2i(33,19),Vector2i(34,8),Vector2i(28,4),Vector2i(22,3),Vector2i(6,23),Vector2i(5,5),Vector2i(25,4),Vector2i(39,7),Vector2i(43,9),Vector2i(46,8),Vector2i(49,11),Vector2i(55,7),Vector2i(57,14),Vector2i(55,30),Vector2i(50,34),Vector2i(44,37),Vector2i(35,34),Vector2i(32,39),Vector2i(6,36),Vector2i(28,31),Vector2i(17,40),Vector2i(12,40),Vector2i(55,39),Vector2i(57,35),Vector2i(34,29)]
const ROCKS:=[Vector2i(9,6),Vector2i(19,13),Vector2i(23,17),Vector2i(26,9),Vector2i(30,18),Vector2i(32,16),Vector2i(11,25),Vector2i(24,5),Vector2i(27,11),Vector2i(31,14),Vector2i(28,15),Vector2i(48,4),Vector2i(50,5),Vector2i(53,8),Vector2i(50,9),Vector2i(52,36),Vector2i(37,39),Vector2i(30,34),Vector2i(25,40),Vector2i(5,39)]
const CRATES:=[Vector2i(7,16),Vector2i(29,10),Vector2i(33,15),Vector2i(40,11),Vector2i(49,29),Vector2i(29,35)]
const NATURAL:={
	"tree":{"name":"Дерево","hp":30,"loot":"timber","count":3},
	"rock":{"name":"Валун","hp":38,"loot":"stone_chunk","count":3},
	"crate":{"name":"Брошенный ящик","hp":18,"loot":"timber","count":2}
}
const BLUEPRINTS:={
	"floor":{"name":"Деревянный настил","need":{"timber":2},"hp":25,"solid":false},
	"wall":{"name":"Каменная стена","need":{"stone_chunk":3,"timber":1},"hp":60,"solid":true},
	"fence":{"name":"Деревянный частокол","need":{"timber":3},"hp":32,"solid":true},
	"campfire":{"name":"Костёр","need":{"stone_chunk":2,"timber":2},"hp":20,"solid":false},
	"tent":{"name":"Шатёр путника","need":{"timber":4,"wolf_pelt":2},"hp":40,"solid":true},
	"sawmill":{"name":"Верстак плотника","need":{"timber":4,"stone_chunk":2},"hp":42,"solid":true},
	"forge":{"name":"Кузница лагеря","need":{"stone_chunk":5,"timber":2},"hp":55,"solid":true},
	"storehouse":{"name":"Складской сундук","need":{"planks":3,"timber":2},"hp":42,"solid":true},
	"cookpot":{"name":"Походная кухня","need":{"stone_chunk":3,"timber":3},"hp":30,"solid":false},
	"lumberyard":{"name":"Лесозаготовки","need":{"timber":6,"stone_chunk":3},"hp":44,"solid":true},
	"quarry":{"name":"Каменоломня","need":{"timber":4,"stone_chunk":6},"hp":48,"solid":true},
	"farm":{"name":"Грядки лекарственных трав","need":{"planks":3,"stone_chunk":2},"hp":25,"solid":false}
}
const MAX_BUILDINGS:=120
const STORAGE_TYPES:=24
const PROCESS:={
	"planks":{"station":"sawmill","need":{"timber":2},"count":3},
	"brick":{"station":"forge","need":{"stone_chunk":2},"count":2},
	"iron_ingot":{"station":"forge","need":{"ore":2,"timber":1},"count":2},
	"camp_axe":{"station":"forge","need":{"iron_ingot":2,"planks":2},"count":1},
	"stew":{"station":"cookpot","need":{"herb":1,"wolf_meat":1},"count":2},
	"iron_helm":{"station":"forge","need":{"iron_ingot":3,"brick":1},"count":1}
}
const CAMP_STAGES:=[
	"Основание лагеря: настил, шатёр и костёр в одном участке.",
	"Мастерские: верстак, кузница, склад; выполни три операции переработки.",
	"Ночной дозор: одолей 3 монстров после заката (18:00–06:00)."
]
const CAMP_REWARDS:=[{"xp":65,"gold":20},{"xp":95,"gold":35},{"xp":130,"gold":55}]
static func cell_key(c:Vector2i)->String:
	return "%d,%d"%[c.x,c.y]
static func parse_cell(value:Variant)->Vector2i:
	if typeof(value)!=TYPE_STRING:
		return Vector2i(-1,-1)
	var parts:PackedStringArray=value.split(",")
	if parts.size()!=2 or not parts[0].is_valid_int() or not parts[1].is_valid_int():
		return Vector2i(-1,-1)
	var c:=Vector2i(int(parts[0]),int(parts[1]))
	return c if cell_key(c)==value and Rect2i(Vector2i.ZERO,WORLD_SIZE).has_point(c) else Vector2i(-1,-1)
static func natural_kind(c:Vector2i)->String:
	return "tree" if c in TREES else "rock" if c in ROCKS else "crate" if c in CRATES else ""
static func allowed_plot(c:Vector2i)->bool:
	if c in [Vector2i(38,14),Vector2i(8,29)]:
		return false
	for plot in PLOTS:
		if plot.has_point(c):
			return true
	return false
