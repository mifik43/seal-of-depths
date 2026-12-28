class_name ExpeditionParty
extends RefCounted
## Room-scoped, server-owned RPG state. Client never supplies rolls, HP,
## loot, gold, turn order or position. Session progress is ephemeral.
const CAMP:=Vector2(24,20)
const SHRINE:=Vector2(40,20)
const ENCOUNTERS:={
	"lurker":{"name":"Ползень","cell":Vector2(8,4),"hp":36,"ac":11,"atk":8,"gold":12,"xp":25},
	"sentinel":{"name":"Страж руин","cell":Vector2(24,12),"hp":62,"ac":13,"atk":11,"gold":22,"xp":40},
	"overseer":{"name":"Надзиратель","cell":Vector2(40,36),"hp":98,"ac":15,"atk":15,"gold":40,"xp":70}
}
const ROLES:={
	"warrior":{"name":"Воин","hp":66,"mp":24,"atk":13,"def":5,"skill":"Удар щитом"},
	"mage":{"name":"Маг","hp":48,"mp":40,"atk":11,"def":2,"skill":"Руна огня"},
	"ranger":{"name":"Следопыт","hp":55,"mp":30,"atk":13,"def":3,"skill":"Точный выстрел"},
	"cleric":{"name":"Хранитель","hp":61,"mp":35,"atk":10,"def":4,"skill":"Исцеление отряда"}
}
var heroes:Dictionary={}
var monsters:Dictionary={}
var combat:String=""
var turns:Array[int]=[]
var turn_id:int=-1
var epoch:int=0
var deadline:int=0
var quest:int=0
var event:String="У костра прими совместное поручение."
var rng:=RandomNumberGenerator.new()

func _init()->void:
	rng.randomize()
	for key in ENCOUNTERS:
		monsters[key]=ENCOUNTERS[key].hp

func add(id:int,role:String)->bool:
	if heroes.has(id) or not ROLES.has(role) or heroes.size()>=4:
		return false
	var r:Dictionary=ROLES[role]
	heroes[id]={"role":role,"hp":r.hp,"mp":r.mp,"level":1,"xp":0,"gold":15,"potion":2,"ward":false,"claimed":false,"completed":false}
	return true

func remove(id:int,now:int)->void:
	heroes.erase(id)
	turns.erase(id)
	if turn_id==id:
		advance(now)
	if turns.is_empty():
		clear_combat()

func max_hp(h:Dictionary)->int:
	return int(ROLES[h.role].hp)+(int(h.level)-1)*6

func max_mp(h:Dictionary)->int:
	return int(ROLES[h.role].mp)+(int(h.level)-1)*4

func clear_combat()->void:
	combat=""
	turns.clear()
	turn_id=-1
	epoch+=1
	deadline=0

func advance(now:int)->void:
	turns=turns.filter(func(id):return heroes.has(id) and int(heroes[id].hp)>0)
	if turns.is_empty():
		clear_combat()
		return
	var index:=turns.find(turn_id)
	turn_id=turns[(index+1)%turns.size()]
	epoch+=1
	deadline=now+25000

func tick(now:int)->void:
	if combat!="" and now>=deadline:
		event="Время хода истекло. Ход передан."
		advance(now)

func can_move(id:int)->bool:
	return not id in turns and heroes.has(id) and int(heroes[id].hp)>0

func near(pos:Vector2,target:Vector2,max_distance:float=3.0)->bool:
	if pos.distance_to(target)>max_distance:
		return false
	for i in range(1,8):
		if not ExpeditionNetworkRules.walkable(pos.lerp(target,float(i)/8.0)):
			return false
	return true

func grant_xp(hero:Dictionary,amount:int)->void:
	hero.xp+=amount
	while hero.level<10 and hero.xp>=45+hero.level*15:
		hero.xp-=45+hero.level*15
		hero.level+=1
		hero.hp=max_hp(hero)
		hero.mp=max_mp(hero)

func enter(id:int,target:String,positions:Dictionary,now:int)->bool:
	if quest!=1 or not heroes.has(id) or not positions.has(id) or int(heroes[id].hp)<=0 or not monsters.has(target) or int(monsters[target])<=0 or (combat!="" and combat!=target) or not near(positions[id],ENCOUNTERS[target].cell):
		return false
	if target=="overseer" and (monsters.lurker>0 or monsters.sentinel>0):
		return false
	if combat=="":
		combat=target
		turns=[]
		for other in heroes:
			if int(heroes[other].hp)>0 and positions.has(other) and near(positions[other],ENCOUNTERS[target].cell,6.0):
				turns.append(int(other))
		turns.sort()
		turn_id=id
		epoch+=1
		deadline=now+25000
		event="Бой: "+str(ENCOUNTERS[target].name)
	elif not id in turns:
		turns.append(id)
		event="К отряду присоединился союзник."
	else:
		return false
	return true

func act(id:int,action:String,target:String,token:Variant,positions:Dictionary,now:int)->bool:
	if not heroes.has(id) or not positions.has(id):
		return false
	var h:Dictionary=heroes[id]
	var pos:Vector2=positions[id]
	if action=="quest" and quest==0 and combat=="" and int(h.hp)>0 and near(pos,CAMP):
		quest=1
		event="Отряд принял поручение: очистить руины."
		return true
	if action=="rest" and combat=="" and int(h.hp)>0 and near(pos,CAMP):
		h.hp=max_hp(h)
		h.mp=max_mp(h)
		h.ward=false
		event="Герой восстановил силы у костра."
		return true
	if action=="revive" and int(h.hp)==0 and combat=="":
		h.hp=max_hp(h)
		h.mp=max_mp(h)
		h.ward=false
		h.gold=maxi(0,int(h.gold)-5)
		event="Герой вернулся к костру."
		return true
	if action=="claim" and quest==2 and h.completed and not h.claimed and int(h.hp)>0 and combat=="" and near(pos,SHRINE):
		h.claimed=true
		h.gold+=30
		grant_xp(h,55)
		event="Награда за поход получена."
		return true
	if action=="engage":
		return enter(id,target,positions,now)
	if combat=="" or id!=turn_id or not id in turns or int(h.hp)<=0 or not ExpeditionState.integer(token,epoch,epoch):
		return false
	if not action in ["attack","skill","guard","potion","retreat"]:
		return false
	if action=="potion" and (h.potion<=0 or h.hp>=max_hp(h)):
		return false
	if action=="skill" and h.mp<6:
		return false
	var e:Dictionary=ENCOUNTERS[combat]
	if action=="retreat":
		turns.erase(id)
		h.ward=false
		event="Герой отступил; раны противника сохранены."
		advance(now)
		return true
	var roll:=rng.randi_range(1,20)
	var h_damage:=0
	var text:="D20 "+str(roll)
	if action in ["attack","skill"]:
		if action=="skill":
			h.mp-=6
			if h.role=="cleric":
				for ally in turns:
					var v:Dictionary=heroes[ally]
					v.hp=mini(max_hp(v),int(v.hp)+10)
				text="Свет хранителя · лечение отряда"
		if roll==20 or (roll!=1 and roll+5+int(h.level)>=int(e.ac)):
			h_damage=maxi(1,int(ROLES[h.role].atk)+int(h.level)+(5 if action=="skill" else 0)-3)
			if roll==20:
				h_damage=roundi(h_damage*1.6)
		monsters[combat]=maxi(0,int(monsters[combat])-h_damage)
		text+=" · "+str(h_damage)+" урона"
	elif action=="guard":
		h.ward=true
		h.mp=mini(max_mp(h),int(h.mp)+4)
		text="Защита · +4 MP"
	elif action=="potion":
		h.potion-=1
		h.hp=mini(max_hp(h),int(h.hp)+25)
		text="Зелье · +25 HP"
	if monsters[combat]==0:
		for ally in turns:
			var v:Dictionary=heroes[ally]
			if int(v.hp)>0:
				v.gold+=int(e.gold)
				grant_xp(v,int(e.xp))
		text+=" · "+str(e.name)+" повержен. Участники получили награду."
		if monsters.overseer==0 and monsters.lurker==0 and monsters.sentinel==0:
			for ally in turns:
				if int(heroes[ally].hp)>0:
					heroes[ally].completed=true
			quest=2
			text+=" Печать открыта!"
		clear_combat()
		event=text
		return true
	var retaliation:=rng.randi_range(1,20)
	var damage:=0
	if retaliation==20 or retaliation!=1 and retaliation+3>=10+int(ROLES[h.role].def):
		damage=maxi(1,int(e.atk)-int(ROLES[h.role].def))
		if retaliation==20:
			damage=roundi(damage*1.5)
		if h.ward:
			damage=maxi(1,roundi(damage*0.35))
	h.hp=maxi(0,int(h.hp)-damage)
	h.ward=false
	event=text+" · ответ врага: "+str(damage)+" HP"
	advance(now)
	return true

func snapshot(now:int)->Dictionary:
	var list:Array=[]
	for id in heroes:
		var h:Dictionary=heroes[id]
		list.append({"id":id,"role":h.role,"hp":h.hp,"max_hp":max_hp(h),"mp":h.mp,"max_mp":max_mp(h),"level":h.level,"xp":h.xp,"gold":h.gold,"potion":h.potion,"claimed":h.claimed,"completed":h.completed,"in_battle":id in turns})
	return {"heroes":list,"monsters":monsters.duplicate(),"combat":combat,"turn":turn_id,"epoch":epoch,"quest":quest,"seconds":maxi(0,ceili(float(deadline-now)/1000.0)) if combat!="" else 0,"event":event}
