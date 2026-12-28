class_name ExpeditionResources
extends RefCounted
## Stable identifiers and recovery times in world minutes. One minute of
## world time = half a second of unpaused play; no wall-clock manipulation.
const KINDS:={
	"flower":{"name":"Лунная трава","item":"herb","tool":"","count":3,"minutes":180},
	"silverleaf":{"name":"Серебролист","item":"silverleaf","tool":"herbal_knife","count":3,"minutes":300},
	"ore":{"name":"Железная жила","item":"ore","tool":"pickaxe","count":3,"minutes":480},
	"gray_ore":{"name":"Серая руда","item":"gray_ore","tool":"pickaxe","count":3,"minutes":480},
	"stone":{"name":"Рассыпные камни","item":"stone_chunk","tool":"","count":2,"minutes":240},
	"branch":{"name":"Опавшие ветки","item":"timber","tool":"","count":2,"minutes":240},
	"frost":{"name":"Ледяная жила","item":"frost_shard","tool":"pickaxe","count":2,"minutes":600}
}
const TOOLS:={"pickaxe":"Кирка","herbal_knife":"Нож травника","hatchet":"Топор"}
# Deliberately off building plots, water, NPCs and fixed obstacles.
const WILD_NODES:={
	"wild_flowers_a":["flower",Vector2i(7,14)],"wild_flowers_b":["flower",Vector2i(13,11)],"wild_flowers_c":["flower",Vector2i(20,25)],
	"wild_silver_a":["silverleaf",Vector2i(10,21)],"wild_silver_b":["silverleaf",Vector2i(24,22)],
	"wild_stone_a":["stone",Vector2i(7,13)],"wild_stone_b":["stone",Vector2i(12,13)],"wild_stone_c":["stone",Vector2i(51,7)],
	"wild_ore_a":["ore",Vector2i(50,7)],"wild_ore_b":["ore",Vector2i(54,6)],"wild_ore_c":["ore",Vector2i(53,10)],
	"wild_branch_a":["branch",Vector2i(7,12)],"wild_branch_b":["branch",Vector2i(11,14)],"wild_branch_c":["branch",Vector2i(17,11)]
}
const HIGH_NODES:={
	"high_frost_a":["frost",Vector2i(14,8)],"high_frost_b":["frost",Vector2i(27,8)],
	"high_ore_a":["ore",Vector2i(15,18)],"high_stone_a":["stone",Vector2i(8,16)],
	"high_silver_a":["silverleaf",Vector2i(12,20)],"high_flower_a":["flower",Vector2i(8,18)]
}
static func kind(id:String)->String:
	match id:
		"herbs":return "flower"
		"frontier_ore":return "gray_ore"
		"frontier_herbs":return "silverleaf"
		_:
			if WILD_NODES.has(id):return WILD_NODES[id][0]
			if HIGH_NODES.has(id):return HIGH_NODES[id][0]
	return ""
static func region(id:String)->String:
	if id=="herbs":return "dungeon"
	if id in ["frontier_ore","frontier_herbs"]:return "frontier"
	if WILD_NODES.has(id):return "wilds"
	if HIGH_NODES.has(id):return "highlands"
	return ""
static func natural_tool(kind_id:String)->String:
	return "hatchet" if kind_id=="tree" else "pickaxe" if kind_id=="rock" else ""
static func natural_minutes(kind_id:String)->int:
	return 900 if kind_id=="tree" else 600 if kind_id=="rock" else 0
static func duration(id:String)->int:
	var resource_kind:=kind(id)
	if not resource_kind.is_empty():return KINDS[resource_kind].minutes
	if id.begins_with("natural:"):
		return natural_minutes(ExpeditionBuildRules.natural_kind(ExpeditionBuildRules.parse_cell(id.trim_prefix("natural:"))))
	return 0
