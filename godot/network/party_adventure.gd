class_name ExpeditionParty
extends RefCounted
## Room-scoped, server-owned RPG state. Client never supplies rolls, HP,
## loot, gold, turn order or position. Room quest state is ephemeral.
const CAMP:=Vector2(24,20)
const SHRINE:=Vector2(40,20)
const DEEP_SHRINE:=Vector2(72,20)
const SUN_RUNE:=Vector2(56,12)
const MOON_RUNE:=Vector2(56,28)
const CHAPTER_ONE:=["lurker","sentinel","overseer"]
const CHAPTER_TWO:=["wraith","guardian","dragon"]
const ENCOUNTERS:={
	"lurker":{"name":"Ползень","cell":Vector2(8,4),"hp":36,"ac":11,"atk":8,"gold":12,"xp":25},
	"sentinel":{"name":"Страж руин","cell":Vector2(24,12),"hp":62,"ac":13,"atk":11,"gold":22,"xp":40},
	"overseer":{"name":"Надзиратель","cell":Vector2(40,36),"hp":98,"ac":15,"atk":15,"gold":40,"xp":70},
	"wraith":{"name":"Призрак шахты","cell":Vector2(64,4),"hp":82,"ac":15,"atk":14,"gold":30,"xp":60},
	"guardian":{"name":"Кристальный хранитель","cell":Vector2(64,36),"hp":110,"ac":16,"atk":17,"gold":40,"xp":80},
	"dragon":{"name":"Дракон Разлома","cell":Vector2(76,20),"hp":160,"ac":17,"atk":21,"gold":65,"xp":110}
}
const ROLES:={
	"warrior":{"name":"Воин","hp":66,"mp":24,"atk":13,"def":5,"skill":"Удар щитом"},
	"mage":{"name":"Маг","hp":48,"mp":40,"atk":11,"def":2,"skill":"Руна огня"},
	"ranger":{"name":"Следопыт","hp":55,"mp":30,"atk":13,"def":3,"skill":"Точный выстрел"},
	"cleric":{"name":"Хранитель","hp":61,"mp":35,"atk":10,"def":4,"skill":"Исцеление отряда"}
}
const ITEMS:={
	"steel_sword":{"name":"Стальной клинок","slot":"weapon","atk":3,"def":0,"price":24},
	"rune_staff":{"name":"Рунный посох","slot":"weapon","atk":5,"def":0,"price":42},
	"chainmail":{"name":"Кольчуга","slot":"armor","atk":0,"def":2,"price":28},
	"warden_mail":{"name":"Доспех Надзирателя","slot":"armor","atk":0,"def":4,"price":65},
	"shard":{"name":"Осколок печати","slot":"","atk":0,"def":0,"price":8},
	"iron":{"name":"Серая руда","slot":"","atk":0,"def":0,"price":4},
	"crystal":{"name":"Кристалл разлома","slot":"","atk":0,"def":0,"price":14},
	"deep_blade":{"name":"Клинок Разлома","slot":"weapon","atk":8,"def":0,"price":110},
	"deep_armor":{"name":"Кристальный панцирь","slot":"armor","atk":0,"def":6,"price":115},
	"rune_axe":{"name":"Кристальная секира","slot":"weapon","atk":7,"def":0,"price":85}
}
const RECIPES:={
	"steel_sword":{"iron":2,"gold":8},
	"rune_staff":{"iron":1,"shard":1,"gold":12},
	"chainmail":{"iron":2,"shard":1,"gold":10},
	"rune_axe":{"crystal":2,"iron":1,"gold":20}
}
const DROPS:={"lurker":"iron","sentinel":"shard","overseer":"warden_mail","wraith":"crystal","guardian":"crystal","dragon":"crystal"}
static func fresh(role:String)->Dictionary:
	var r:Dictionary=ROLES[role]
	return {"role":role,"hp":r.hp,"mp":r.mp,"level":1,"xp":0,"gold":15,"potion":2,"inventory":{},"weapon":"","armor":"","victories":0,"commission":0,"deep_victories":0}
static func valid_persistent(value:Variant)->bool:
	if typeof(value)!=TYPE_DICTIONARY or not ROLES.has(value.get("role")):
		return false
	for field in ["hp","mp","level","xp","gold","potion","victories","commission"]:
		if not ExpeditionState.integer(value.get(field),0,1000000):
			return false
	if not ExpeditionState.integer(value.get("deep_victories",0),0,1000000):
		return false
	var l:int=int(value.level)
	if value.commission>2 or l<1 or l>10 or value.hp>ROLES[value.role].hp+(l-1)*6 or value.mp>ROLES[value.role].mp+(l-1)*4 or value.potion>99:
		return false
	if typeof(value.get("inventory"))!=TYPE_DICTIONARY or value.inventory.size()>ITEMS.size():
		return false
	for item in value.inventory:
		if not ITEMS.has(item) or not ExpeditionState.integer(value.inventory[item],1,99):
			return false
	for slot in ["weapon","armor"]:
		var id:Variant=value.get(slot)
		if typeof(id)!=TYPE_STRING or (id!="" and (not value.inventory.has(id) or ITEMS[id].slot!=slot)):
			return false
	return true
static func persistent(h:Dictionary)->Dictionary:
	var result:Dictionary={}
	for k in ["role","hp","mp","level","xp","gold","potion","inventory","weapon","armor","victories","commission","deep_victories"]:
		result[k]=h.get(k,0)
	return result.duplicate(true)
func add_item(h:Dictionary,id:String)->void:
	h.inventory[id]=mini(99,int(h.inventory.get(id,0))+1)
func bonus(h:Dictionary,slot:String,stat:String)->int:
	return int(ITEMS[h[slot]][stat]) if h[slot]!="" else 0
var heroes:Dictionary={}
var monsters:Dictionary={}
var combat:String=""
var turns:Array[int]=[]
var turn_id:int=-1
var epoch:int=0
var deadline:int=0
var quest:int=0
var rune_stage:int=0
var trail:=ExpeditionCoopTrail.new()
var enemy_round:int=0
var event:String="У костра прими совместное поручение."
var rng:=RandomNumberGenerator.new()

func _init()->void:
	rng.randomize()
	for key in ENCOUNTERS:
		monsters[key]=ENCOUNTERS[key].hp

func add(id:int,role:String,saved:Dictionary={})->bool:
	if heroes.has(id) or not ROLES.has(role) or heroes.size()>=4:
		return false
	if not saved.is_empty() and (not valid_persistent(saved) or saved.role!=role):
		return false
	heroes[id]=fresh(role) if saved.is_empty() else saved.duplicate(true)
	heroes[id].merge({"ward":false,"claimed":false,"completed":false,"deep_completed":false,"deep_claimed":false,"deep_victories":0})
	return true

func remove(id:int,now:int)->void:
	trail.remove(id)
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
	enemy_round=0

func advance(now:int)->void:
	turns=turns.filter(func(id):return heroes.has(id) and int(heroes[id].hp)>0)
	if turns.is_empty():
		clear_combat()
		return
	var index:=turns.find(turn_id)
	turn_id=turns[(index+1)%turns.size()]
	epoch+=1
	deadline=now+25000

func active_explorers()->Dictionary:
	var active:Dictionary={}
	if combat!="":return active
	for id in heroes:
		if int(heroes[id].hp)>0:active[id]=true
	return active

func tick(now:int,positions:Dictionary={})->void:
	if quest>0 and trail.step(now,positions,active_explorers()):
		event="Совместная разведка завершена! Тайник открыт; его участники могут получить походное благословение."
	if combat!="" and now>=deadline:
		event="Время хода истекло. Ход передан."
		advance(now)

func can_move(id:int)->bool:
	return not id in turns and heroes.has(id) and int(heroes[id].hp)>0

func near(pos:Vector2,target:Vector2,max_distance:float=3.0)->bool:
	if pos.distance_to(target)>max_distance:
		return false
	for i in range(1,8):
		if not ExpeditionNetworkRules.walkable(pos.lerp(target,float(i)/8.0),quest>=3):
			return false
	return true

func grant_xp(hero:Dictionary,amount:int)->void:
	hero.xp=mini(1000000,int(hero.xp)+amount)
	while hero.level<10 and hero.xp>=45+hero.level*15:
		hero.xp-=45+hero.level*15
		hero.level+=1
		hero.hp=max_hp(hero)
		hero.mp=max_mp(hero)

func enter(id:int,target:String,positions:Dictionary,now:int)->bool:
	if not ((quest==1 and target in CHAPTER_ONE) or (quest==3 and target in CHAPTER_TWO)) or not heroes.has(id) or not positions.has(id) or int(heroes[id].hp)<=0 or not monsters.has(target) or int(monsters[target])<=0 or (combat!="" and combat!=target) or not near(positions[id],ENCOUNTERS[target].cell):
		return false
	if target=="overseer" and (monsters.lurker>0 or monsters.sentinel>0):
		return false
	if target=="dragon" and (monsters.wraith>0 or monsters.guardian>0 or rune_stage!=2):
		return false
	if combat=="":
		combat=target
		enemy_round=0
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
	if action=="survey" and quest>0 and trail.scout(id,target,positions,active_explorers()):
		event="Разведано: "+str(ExpeditionCoopTrail.LANDMARKS[target].name)
		if trail.surveyed.size()==ExpeditionCoopTrail.LANDMARKS.size():event+=". Встаньте вдвоём на разные плиты!"
		return true
	if action=="trail_claim" and quest>0 and target=="" and trail.claim(id,positions,active_explorers()):
		h.hp=mini(max_hp(h),int(h.hp)+24)
		h.mp=mini(max_mp(h),int(h.mp)+12)
		h.ward=true
		event="Походное благословение: до +24 HP, +12 MP и защита от следующего удара."
		return true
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
	if action=="claim" and quest>=2 and h.completed and not h.claimed and int(h.hp)>0 and combat=="" and near(pos,SHRINE):
		h.claimed=true
		h.gold=mini(1000000,int(h.gold)+30)
		h.victories=mini(1000000,int(h.victories)+1)
		add_item(h,"shard")
		grant_xp(h,55)
		event="Награда за поход получена."
		return true
	if action=="chapter" and quest==2 and h.claimed and int(h.hp)>0 and combat=="" and near(pos,SHRINE):
		quest=3
		event="Глава II: Кристальный разлом. Зажги рассвет, затем луну; победи двух хранителей."
		return true
	if action=="rune" and quest==3 and int(h.hp)>0 and combat=="":
		if target=="sun" and rune_stage==0 and near(pos,SUN_RUNE):
			rune_stage=1
			event="Руна рассвета активна. Следующая — луна."
			return true
		if target=="moon" and rune_stage==1 and near(pos,MOON_RUNE):
			rune_stage=2
			event="Руны соединены. Печать дракона ослабла."
			return true
		return false
	if action in ["claim_blade","claim_armor"] and quest==4 and h.deep_completed and not h.deep_claimed and int(h.hp)>0 and combat=="" and near(pos,DEEP_SHRINE):
		var reward:="deep_blade" if action=="claim_blade" else "deep_armor"
		if int(h.inventory.get(reward,0))>=99:
			return false
		h.deep_claimed=true
		h.deep_victories=mini(1000000,int(h.deep_victories)+1)
		add_item(h,reward)
		h.gold=mini(1000000,int(h.gold)+60)
		grant_xp(h,100)
		event="Глава II завершена: "+str(ITEMS[reward].name)
		return true
	if action in ["buy","sell","equip","craft","commission"] and combat=="" and int(h.hp)>0 and near(pos,CAMP):
		if action=="commission" and h.commission==0 and h.victories>0:
			h.commission=1
			event="Заказ кузнеца: изготовь рунный посох из руды и осколка."
			return true
		if action=="craft" and RECIPES.has(target):
			var recipe:Dictionary=RECIPES[target]
			if h.gold<recipe.gold or int(h.inventory.get(target,0))>=99:
				return false
			for ingredient in recipe:
				if ingredient!="gold" and int(h.inventory.get(ingredient,0))<int(recipe[ingredient]):
					return false
			h.gold-=int(recipe.gold)
			for ingredient in recipe:
				if ingredient!="gold":
					h.inventory[ingredient]-=int(recipe[ingredient])
					if h.inventory[ingredient]==0:
						h.inventory.erase(ingredient)
			add_item(h,target)
			event="Изготовлено: "+str(ITEMS[target].name)
			if target=="rune_staff" and h.commission==1:
				h.commission=2
				h.gold=mini(1000000,int(h.gold)+25)
				grant_xp(h,35)
				event+=" · заказ Борина: +25 золота и 35 опыта!"
			return true
		if action=="buy" and target=="potion" and h.gold>=6 and h.potion<99:
			h.gold-=6
			h.potion+=1
			event="Зелье куплено за 6 золота."
			return true
		if not ITEMS.has(target):
			return false
		var item:Dictionary=ITEMS[target]
		if action=="buy" and target in ["steel_sword","rune_staff","chainmail"] and h.gold>=item.price and int(h.inventory.get(target,0))<99:
			h.gold-=item.price
			add_item(h,target)
			event="Куплено: "+str(item.name)
			return true
		if action=="sell" and h.inventory.has(target) and h.weapon!=target and h.armor!=target:
			h.gold=mini(1000000,int(h.gold)+maxi(1,int(item.price)/2))
			h.inventory[target]-=1
			if h.inventory[target]==0:
				h.inventory.erase(target)
			event="Продано: "+str(item.name)
			return true
		if action=="equip" and h.inventory.has(target) and item.slot!="":
			h[item.slot]=target
			event="Экипировано: "+str(item.name)
			return true
		return false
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
	enemy_round+=1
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
		if roll==20 or (roll!=1 and roll+5+int(h.level)>=int(e.ac)+(3 if combat=="wraith" and enemy_round%3==0 else 0)):
			h_damage=maxi(1,int(ROLES[h.role].atk)+bonus(h,"weapon","atk")+int(h.level)+(5 if action=="skill" else 0)-3)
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
				v.gold=mini(1000000,int(v.gold)+int(e.gold))
				add_item(v,DROPS[combat])
				grant_xp(v,int(e.xp))
		text+=" · "+str(e.name)+" повержен. Участники получили награду."
		if combat=="overseer" and monsters.overseer==0 and monsters.lurker==0 and monsters.sentinel==0:
			for ally in turns:
				if int(heroes[ally].hp)>0:
					heroes[ally].completed=true
			quest=2
			text+=" Печать открыта!"
		if combat=="dragon":
			for ally in turns:
				if int(heroes[ally].hp)>0:
					heroes[ally].deep_completed=true
			quest=4
			text+=" Разлом запечатан!"
		clear_combat()
		event=text
		return true
	var retaliation:=rng.randi_range(1,20)
	var damage:=0
	if retaliation==20 or retaliation!=1 and retaliation+3>=10+int(ROLES[h.role].def)+bonus(h,"armor","def"):
		damage=maxi(1,int(e.atk)-int(ROLES[h.role].def)-bonus(h,"armor","def"))
		if retaliation==20:
			damage=roundi(damage*1.5)
		if h.ward:
			damage=maxi(1,roundi(damage*0.35))
	if combat=="guardian" and enemy_round%3==0:
		damage+=2 if h.ward else 7
		text+=" · удар кристаллом"
	if combat=="dragon" and enemy_round%3==0:
		damage+=3 if h.ward else 11
		if not h.ward:
			h.mp=maxi(0,int(h.mp)-5)
		text+=" · дыхание разлома"
	h.hp=maxi(0,int(h.hp)-damage)
	h.ward=false
	event=text+" · ответ врага: "+str(damage)+" HP"
	advance(now)
	return true

func snapshot(now:int,viewer:int=-1)->Dictionary:
	var list:Array=[]
	for id in heroes:
		var h:Dictionary=heroes[id]
		list.append({"id":id,"role":h.role,"hp":h.hp,"max_hp":max_hp(h),"mp":h.mp,"max_mp":max_mp(h),"level":h.level,"xp":h.xp,"gold":h.gold,"potion":h.potion,"claimed":h.claimed,"completed":h.completed,"in_battle":id in turns})
	if viewer!=-1 and heroes.has(viewer):
		for h in list:
			if h.id==viewer:
				var own:Dictionary=heroes[viewer]
				h.merge({"inventory":own.inventory.duplicate(),"weapon":own.weapon,"armor":own.armor,"victories":own.victories,"commission":own.commission,"deep_victories":own.deep_victories,"deep_completed":own.deep_completed,"deep_claimed":own.deep_claimed})
	return {"heroes":list,"monsters":monsters.duplicate(),"combat":combat,"turn":turn_id,"epoch":epoch,"quest":quest,"runes":rune_stage,"enemy_round":enemy_round,"seconds":maxi(0,ceili(float(deadline-now)/1000.0)) if combat!="" else 0,"event":event,"trail":trail.snapshot(viewer)}
