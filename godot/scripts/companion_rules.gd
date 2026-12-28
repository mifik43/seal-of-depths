class_name ExpeditionCompanionRules
extends RefCounted
## Pure membership, contracts, orders and progression rules. The player
## campaign owns currency and inventory; this catalogue cannot award them.
const ROLES:=["guardian","mystic"]
const FEES:={"guardian":18,"mystic":22}
const CONTRACT_MINUTES:=1440
const MAX_XP:=850
const LEVEL_XP:=[0,30,75,135,210,300,410,535,680,850]
const SKILLS:={
	"power":"Сила · +2 к урону за ранг",
	"support":"Поддержка · сильнее защита или лечение",
	"gathering":"Добыча · меньше концентрации, быстрее работа",
	"discipline":"Дисциплина · меньше расход концентрации"
}
const MODES:={
	"follow":"Следует · автоматическая помощь",
	"attack":"Атакует угрозы",
	"guard":"Защищает героя",
	"heal":"Приоритет лечения",
	"avoid":"Избегает боя",
	"wait":"Ждёт в Речной Гавани",
	"reserve":"Вне отряда"
}
const GATHER_NAMES:={
	"tree":"Деревья (древесина)","rock":"Валуны (камень)","crate":"Ящики",
	"flower":"Лунная трава","silverleaf":"Серебролист","ore":"Железная руда",
	"gray_ore":"Серая руда","stone":"Рассыпные камни","branch":"Опавшие ветки","frost":"Ледяная руда"
}
static func fresh()->Dictionary:
	var roster:Dictionary={}
	for role in ROLES:
		roster[role]={"permanent":false,"until":0,"mode":"reserve","xp":0,"skills":{"power":0,"support":0,"gathering":0,"discipline":0}}
	return roster

static func owned(entry:Dictionary,minute:int)->bool:
	return bool(entry.get("permanent",false)) or int(entry.get("until",0))>minute

static func active(entry:Dictionary,minute:int)->bool:
	return owned(entry,minute) and not str(entry.get("mode","reserve")) in ["wait","reserve"]

static func valid_mode(role:String,mode:String)->bool:
	return mode in MODES and role in ROLES and (mode!="guard" or role=="guardian") and (mode!="heal" or role=="mystic")

static func level(entry:Dictionary)->int:
	var xp:int=entry.get("xp",0)
	for i in range(LEVEL_XP.size()-1,-1,-1):
		if xp>=LEVEL_XP[i]:return i+1
	return 1

static func points(entry:Dictionary)->int:
	var used:=0
	var skills:Dictionary=entry.get("skills",{})
	for id in SKILLS:
		used+=int(skills.get(id,0))
	return maxi(0,level(entry)-1-used)

static func skill(entry:Dictionary,id:String)->int:
	return int(entry.get("skills",{}).get(id,0))

static func integer(value:Variant,lo:int,hi:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

static func validate(raw:Variant,minute:int)->Dictionary:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=ROLES.size():return {}
	var result:=fresh()
	for role in ROLES:
		var entry:Variant=raw.get(role)
		if typeof(entry)!=TYPE_DICTIONARY or entry.size()!=5 or typeof(entry.get("permanent"))!=TYPE_BOOL or not integer(entry.get("until"),0,mini(1000000000,minute+CONTRACT_MINUTES)) or typeof(entry.get("mode"))!=TYPE_STRING or not valid_mode(role,entry.mode) or not integer(entry.get("xp"),0,MAX_XP) or typeof(entry.get("skills"))!=TYPE_DICTIONARY or entry.skills.size()!=SKILLS.size():
			return {}
		if (entry.permanent and int(entry.until)!=0) or (int(entry.until)>0 and int(entry.until)<=minute) or (not owned(entry,minute) and entry.mode!="reserve"):
			return {}
		var total:=0
		for id in SKILLS:
			if not integer(entry.skills.get(id),0,3):return {}
			total+=int(entry.skills[id])
			result[role].skills[id]=int(entry.skills[id])
		if total>level(entry)-1:return {}
		result[role].permanent=entry.permanent
		result[role].until=int(entry.until)
		result[role].mode=entry.mode
		result[role].xp=int(entry.xp)
	return result
