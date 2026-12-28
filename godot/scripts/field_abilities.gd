class_name ExpeditionFieldAbilities
extends RefCounted
## Active, real-time skills with distinct cooldowns. Damage remains in
## ExpeditionState and requires a real live, visible field target.
const SKILLS:={
	"warrior":[{"id":"whirl","name":"Вихрь","cost":9,"cd":7.5,"kind":"area","range":3.8,"power":1.12,"desc":"Рассекает угрозы вокруг героя"},{"id":"fortress","name":"Крепость","cost":5,"cd":10.0,"kind":"guard","range":0.0,"power":0.0,"desc":"Защита на четыре секунды"}],
	"mage":[{"id":"ice","name":"Ледяное копьё","cost":8,"cd":5.5,"kind":"slow","range":8.0,"power":1.35,"desc":"Дальний удар и замедление"},{"id":"meteor","name":"Метеор","cost":14,"cd":10.0,"kind":"area","range":5.0,"power":1.45,"desc":"Магия по близким угрозам"}],
	"ranger":[{"id":"arrow","name":"Сдерживающая стрела","cost":7,"cd":4.5,"kind":"slow","range":14.0,"power":1.55,"desc":"Из снаряжённого лука: дальний выстрел, замедляющий цель на 3,8 с"},{"id":"windstep","name":"Шаг ветра","cost":5,"cd":9.0,"kind":"evade","range":0.0,"power":0.0,"desc":"Восстанавливает силы и даёт уворот"}],
	"cleric":[{"id":"renew","name":"Обновление","cost":9,"cd":8.0,"kind":"heal","range":0.0,"power":0.0,"desc":"Лечит до 22 HP"},{"id":"sanctuary","name":"Световой круг","cost":12,"cd":10.0,"kind":"area","range":4.8,"power":1.36,"desc":"Свет поражает близкие угрозы"}],
}
const ARCANA:=[
	{"id":"mirror_ward","name":"Зеркальная печать","level":4,"cost":8,"cd":12.0,"kind":"guard","range":0.0,"power":0.0,"desc":"Древняя печать защищает пять секунд"},
	{"id":"star_step","name":"Шаг за грань","level":5,"cost":8,"cd":12.0,"kind":"evade","range":0.0,"power":0.0,"desc":"Сдвиг пространства помогает уклониться"},
	{"id":"amber_spark","name":"Янтарный разряд","level":6,"cost":13,"cd":8.0,"kind":"slow","range":8.5,"power":1.55,"desc":"Светящийся сгусток замедляет врага"},
	{"id":"moon_font","name":"Лунный источник","level":8,"cost":12,"cd":11.0,"kind":"heal","range":0.0,"power":0.0,"desc":"Восстанавливает до 34 HP"},
]
static func available(class_id:String,level:int)->Array[Dictionary]:
	var list:Array[Dictionary]=[]
	for a in SKILLS.get(class_id,[]):list.append(a)
	for a in ARCANA:
		if level>=int(a.level):list.append(a)
	return list
static func find(class_id:String,id:String)->Dictionary:
	for entry in ARCANA:
		if entry.id==id:return entry
	for entry in SKILLS.get(class_id,[]):
		if entry.id==id:return entry
	return {}
static func damage(hero:RefCounted,kind:String,power:float,roll:int)->int:
	if roll<1 or roll>20 or not hero.valid_field_kind(kind) or roll==1:return 0
	var amount:=maxf(1,float(hero.stats().atk)*power-float(hero.FIELD_MOBS[kind].def))
	return maxi(1,roundi(amount*(1.55 if roll==20 else 1.0)))
