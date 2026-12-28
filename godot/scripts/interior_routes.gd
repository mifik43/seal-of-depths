class_name ExpeditionInteriorRoutes
extends RefCounted
## Existing house facades face north (-Z), and the corresponding adjoining
## cell remains outdoors. Interiors are independently built, not fake rooms
## behind a solid rectangular house collision box.
const BUILDINGS:={
	"frontier":{
		"tavern":{"cell":Vector2i(3,13),"title":"Таверна Золотого лотоса"},
		"inn":{"cell":Vector2i(3,7),"title":"Гостиница Трёх фонарей"},
		"shop":{"cell":Vector2i(6,7),"title":"Лавка Нефритовых дорог"}
	},
	"moonwood":{
		"tavern":{"cell":Vector2i(5,17),"title":"Таверна Серебряной луны"},
		"inn":{"cell":Vector2i(8,10),"title":"Гостевой двор Зеркального озера"},
		"shop":{"cell":Vector2i(11,11),"title":"Лавка Лунного каравана"}
	}
}
const KINDS:=["tavern","inn","shop"]
const MENU:={"trail_ration":8,"forest_broth":12,"hunter_roast":16,"mountain_stew":20,"feast":25}
const ROOM_PRICE:=12
static func exists(origin:String,kind:String)->bool:
	return BUILDINGS.has(origin) and BUILDINGS[origin].has(kind)
static func title(origin:String,kind:String)->String:
	return str(BUILDINGS[origin][kind].title) if exists(origin,kind) else "Помещение"
static func return_cell(origin:String,kind:String)->Vector2i:
	if not exists(origin,kind):return Vector2i(-1,-1)
	return BUILDINGS[origin][kind].cell+Vector2i.UP
