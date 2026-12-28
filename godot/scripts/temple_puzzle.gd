class_name ExpeditionTemplePuzzle
extends RefCounted
## Pure, original temple progression. A correct prefix powers the rune
## network. Records are canonical and reject impossible boss/claim states.
const VERSION:=1
const RUNES:=["stone","tide","star"]
const NAMES:={"stone":"Камень","tide":"Прилив","star":"Звезда"}
const CLUES:={
	"stone":"Я принимаю первый удар: прежде движения нужен прочный берег.",
	"tide":"После Камня дорога продолжается в воде. Я не в начале и не в конце.",
	"star":"Последний свет появляется, когда берег и волна уже пробудились."
}
const INTRO:="Храм заперт сетью трёх печатей. Найди три надписи и зажги алтари в порядке, который подсказывают сами слова. Ошибка погасит цепь, но не лишит возможности попробовать снова."
const GUARD:="temple_guard"
const BOSS:="seal_keeper"
const MAX_MISTAKES:=99
const KEYS:=["version","progress","mistakes","guard","boss","claimed"]

static func fresh()->Dictionary:
	return {"version":VERSION,"progress":0,"mistakes":0,"guard":false,"boss":false,"claimed":false}

static func valid(record:Variant)->bool:
	if typeof(record)!=TYPE_DICTIONARY or record.size()!=KEYS.size():return false
	for key in KEYS:
		if not record.has(key):return false
	if typeof(record.version)!=TYPE_INT or record.version!=VERSION:return false
	if typeof(record.progress)!=TYPE_INT or record.progress<0 or record.progress>RUNES.size():return false
	if typeof(record.mistakes)!=TYPE_INT or record.mistakes<0 or record.mistakes>MAX_MISTAKES:return false
	for key in ["guard","boss","claimed"]:
		if typeof(record[key])!=TYPE_BOOL:return false
	if record.boss and (not record.guard or record.progress!=RUNES.size()):return false
	if record.claimed and not record.boss:return false
	return true

static func gate_open(record:Variant)->bool:
	return valid(record) and record.progress==RUNES.size() and record.guard

static func lit_runes(record:Variant)->Array[String]:
	var out:Array[String]=[]
	if valid(record):
		for i in range(record.progress):out.append(RUNES[i])
	return out

static func _result(ok:bool,reason:String,record:Variant)->Dictionary:
	# Malformed payloads never become a valid new game automatically.
	return {"ok":ok,"reason":reason,"record":record.duplicate(true) if valid(record) else {}}

static func activate(record:Variant,rune:Variant)->Dictionary:
	if not valid(record):return _result(false,"invalid_record",record)
	if typeof(rune)!=TYPE_STRING or not RUNES.has(rune):return _result(false,"unknown_rune",record)
	if record.boss or record.claimed or record.progress==RUNES.size():return _result(false,"complete",record)
	if rune==RUNES[record.progress]:
		var next:Dictionary=record.duplicate(true);next.progress+=1
		return _result(true,"sequence_complete" if next.progress==RUNES.size() else "lit",next)
	# Re-interaction with a lit prefix is idempotent and does not create XP.
	if rune in lit_runes(record):return _result(false,"already_lit",record)
	var reset:Dictionary=record.duplicate(true)
	reset.progress=0;reset.mistakes=mini(MAX_MISTAKES,int(reset.mistakes)+1)
	return _result(true,"wrong_order",reset)

static func defeat(record:Variant,enemy:Variant)->Dictionary:
	if not valid(record):return _result(false,"invalid_record",record)
	if typeof(enemy)!=TYPE_STRING or not enemy in [GUARD,BOSS]:return _result(false,"unknown_enemy",record)
	var next:Dictionary=record.duplicate(true)
	if enemy==GUARD:
		if record.guard:return _result(false,"already_defeated",record)
		next.guard=true;return _result(true,"guard_defeated",next)
	if record.boss:return _result(false,"already_defeated",record)
	if not gate_open(record):return _result(false,"gate_locked",record)
	next.boss=true;return _result(true,"boss_defeated",next)

static func claim(record:Variant)->Dictionary:
	if not valid(record):return _result(false,"invalid_record",record)
	if not record.boss:return _result(false,"boss_alive",record)
	if record.claimed:return _result(false,"already_claimed",record)
	var next:Dictionary=record.duplicate(true);next.claimed=true
	return _result(true,"claimed",next)

static func clue(id:Variant)->String:
	return CLUES[id] if typeof(id)==TYPE_STRING and CLUES.has(id) else ""
