class_name ExpeditionState
extends RefCounted
## Pure, testable campaign rules. World and UI may not invent item prices,
## damage, experience, or rewards. Separate from the legacy web campaign.
const VERSION := 1
const RACES := {
	"human": {"name": "Человек", "hp": 6, "mp": 6, "atk": 1, "def": 0},
	"elf": {"name": "Эльф", "hp": 0, "mp": 14, "atk": 2, "def": 0},
	"dwarf": {"name": "Дварф", "hp": 14, "mp": 0, "atk": 0, "def": 2},
	"orc": {"name": "Орк", "hp": 10, "mp": 0, "atk": 3, "def": 0},
}
const CLASSES := {
	"warrior": {"name": "Воин", "hp": 56, "mp": 22, "atk": 10, "def": 5, "skill": "Раскол щита", "cost": 5, "school": "impact", "weapon": "mace"},
	"mage": {"name": "Маг", "hp": 42, "mp": 34, "atk": 8, "def": 2, "skill": "Огненная руна", "cost": 6, "school": "fire", "weapon": "staff"},
	"ranger": {"name": "Следопыт", "hp": 49, "mp": 27, "atk": 10, "def": 3, "skill": "Точный выпад", "cost": 5, "school": "pierce", "weapon": "dagger"},
	"cleric": {"name": "Хранитель", "hp": 52, "mp": 30, "atk": 7, "def": 4, "skill": "Свет исцеления", "cost": 6, "school": "light", "weapon": "scepter"},
}
const ITEMS := {
	"potion": {"name": "Лечебное зелье", "type": "supply", "price": 12, "sell": 4, "desc": "Лечит 30 HP"},
	"ether": {"name": "Эликсир маны", "type": "supply", "price": 10, "sell": 3, "desc": "Восстанавливает 18 MP"},
	"ore": {"name": "Железная руда", "type": "material", "price": 6, "sell": 3, "desc": "Материал для кузницы"},
	"herb": {"name": "Лунная трава", "type": "material", "price": 4, "sell": 2, "desc": "Материал для зелий"},
	"crystal": {"name": "Осколок печати", "type": "material", "price": 18, "sell": 0, "desc": "Древняя реликвия"},
	"mace": {"name": "Булава караула", "type": "weapon", "atk": 3, "school": "impact", "price": 22, "sell": 9, "desc": "+3 АТК · дробящий"},
	"staff": {"name": "Посох уголька", "type": "weapon", "atk": 3, "school": "fire", "price": 22, "sell": 9, "desc": "+3 АТК · огонь"},
	"dagger": {"name": "Кинжал дозора", "type": "weapon", "atk": 3, "school": "pierce", "price": 22, "sell": 9, "desc": "+3 АТК · колющий"},
	"scepter": {"name": "Жезл хранителя", "type": "weapon", "atk": 3, "school": "light", "price": 22, "sell": 9, "desc": "+3 АТК · свет"},
	"sword": {"name": "Рунный клинок", "type": "weapon", "atk": 6, "school": "blade", "price": 42, "sell": 16, "desc": "+6 АТК · рубящий"},
	"armor": {"name": "Кожаный доспех", "type": "armor", "def": 3, "price": 24, "sell": 10, "desc": "+3 Защита"},
	"warden_blade": {"name": "Клинок хранителя", "type": "weapon", "atk": 11, "school": "light", "price": 85, "sell": 0, "desc": "Эпическое · +11 АТК · свет"},
}
const SHOP := ["potion", "ether", "herb", "ore", "mace", "staff", "dagger", "scepter", "armor"]
const RECIPES := {
	"potion": {"need": {"herb": 2}, "count": 2},
	"sword": {"need": {"ore": 4, "crystal": 1}, "count": 1},
	"armor": {"need": {"ore": 3, "herb": 2}, "count": 1},
}
const ENEMIES := {
	"slime": {"name": "Пещерная слизь", "hp": 28, "atk": 6, "def": 1, "ac": 10, "weak": ["fire"], "resist": ["pierce"], "xp": 20, "gold": 10, "style": "calm"},
	"skeleton": {"name": "Костяной дозорный", "hp": 40, "atk": 8, "def": 3, "ac": 12, "weak": ["impact", "light"], "resist": ["pierce"], "xp": 28, "gold": 16, "style": "aggressive"},
	"warden": {"name": "Страж печати", "hp": 80, "atk": 11, "def": 4, "ac": 14, "weak": ["light", "impact"], "resist": ["fire"], "xp": 75, "gold": 35, "style": "territorial"},
}
const SCHOOLS := {"blade": "рубящий", "impact": "дробящий", "fire": "огонь", "pierce": "колющий", "light": "свет"}

var hero_name: String = "Арден"
var race_id: String = "human"
var class_id: String = "warrior"
var level: int = 1
var xp: int = 0
var points: int = 0
var gold: int = 38
var hp: int = 1
var mp: int = 1
var training := {"hp": 0, "mp": 0, "atk": 0, "def": 0}
var inventory: Dictionary = {}
var weapon: String = ""
var armor: String = ""
var enemy_hp: Dictionary = {}
var quest: int = 0
var chest_opened: bool = false
var herbs_collected: bool = false
var won: bool = false
var active_enemy: String = ""
var round_number: int = 0

func new_hero(hero: String, race: String, school: String) -> bool:
	if not RACES.has(race) or not CLASSES.has(school):
		return false
	hero_name = hero.strip_edges().left(24)
	if hero_name.is_empty():
		hero_name = "Арден"
	race_id = race
	class_id = school
	level = 1
	xp = 0
	points = 0
	gold = 38
	training = {"hp": 0, "mp": 0, "atk": 0, "def": 0}
	weapon = str(CLASSES[class_id]["weapon"])
	armor = ""
	inventory = {"potion": 3, "ether": 1, "herb": 2, "ore": 1}
	inventory[weapon] = 1
	enemy_hp = {}
	for id in ENEMIES:
		enemy_hp[id] = ENEMIES[id]["hp"]
	quest = 0
	chest_opened = false
	herbs_collected = false
	won = false
	active_enemy = ""
	round_number = 0
	restore()
	return true

func stats() -> Dictionary:
	var r: Dictionary = RACES[race_id]
	var c: Dictionary = CLASSES[class_id]
	var w: Dictionary = ITEMS.get(weapon, {})
	var a: Dictionary = ITEMS.get(armor, {})
	return {"hp": int(r.hp+c.hp+training.hp*8+(level-1)*5), "mp": int(r.mp+c.mp+training.mp*5+(level-1)*3), "atk": int(r.atk+c.atk+training.atk*2+w.get("atk",0)+level-1), "def": int(r.def+c.def+training.def+a.get("def",0)+(level-1)/2.0)}

func quantity(id: String) -> int:
	return int(inventory.get(id, 0))

func give(id: String, count: int=1) -> bool:
	if not ITEMS.has(id) or count <= 0 or quantity(id)+count > 99:
		return false
	inventory[id] = quantity(id)+count
	return true

func take(id: String, count: int=1) -> bool:
	if count <= 0 or quantity(id)<count:
		return false
	var left := quantity(id)-count
	if left==0:
		inventory.erase(id)
	else:
		inventory[id] = left
	return true

func restore() -> void:
	var t := stats()
	hp = t.hp
	mp = t.mp

func xp_need() -> int:
	return 45+level*15

func award(amount: int) -> void:
	xp += amount
	while level < 20 and xp >= xp_need():
		xp -= xp_need()
		level += 1
		points += 1
		restore()

func train(id: String) -> bool:
	if not active_enemy.is_empty() or points<=0 or not training.has(id) or training[id]>=20:
		return false
	training[id]+=1
	points-=1
	return true

func equip(id: String) -> bool:
	if not active_enemy.is_empty() or quantity(id)<1 or not ITEMS.has(id):
		return false
	var kind := str(ITEMS[id].type)
	if kind=="weapon":
		weapon = id
	elif kind=="armor":
		armor = id
	else:
		return false
	return true

func buy(id: String) -> bool:
	if not active_enemy.is_empty() or not SHOP.has(id) or gold<int(ITEMS[id].price) or quantity(id)>=99:
		return false
	gold-=ITEMS[id].price
	return give(id)

func sell(id: String) -> bool:
	if not active_enemy.is_empty() or not ITEMS.has(id) or int(ITEMS[id].sell)<=0 or (id in [weapon,armor] and quantity(id)==1) or gold+int(ITEMS[id].sell)>100000:
		return false
	if not take(id):
		return false
	gold+=ITEMS[id].sell
	return true

func craft(id: String) -> bool:
	if not active_enemy.is_empty() or not RECIPES.has(id):
		return false
	var recipe: Dictionary = RECIPES[id]
	if quantity(id)+int(recipe.count)>99:
		return false
	for k in recipe.need:
		if quantity(k)<int(recipe.need[k]):
			return false
	for k in recipe.need:
		take(k,recipe.need[k])
	return give(id,recipe.count)

func open_chest() -> bool:
	if chest_opened or not active_enemy.is_empty() or gold>99980 or quantity("crystal")>=99 or quantity("ore")>96 or quantity("potion")>=99:
		return false
	chest_opened=true
	gold+=20
	give("crystal")
	give("ore",3)
	give("potion")
	return true

func harvest() -> bool:
	if herbs_collected or not active_enemy.is_empty() or quantity("herb")>96:
		return false
	herbs_collected=true
	give("herb",3)
	return true

func accept_quest() -> bool:
	if quest!=0 or not active_enemy.is_empty():
		return false
	quest=1
	return true

func quest_ready() -> bool:
	return quest==1 and chest_opened and enemy_hp.get("warden",1)==0

func claim_quest() -> bool:
	if not quest_ready() or gold>99975 or quantity("potion")>97 or not active_enemy.is_empty():
		return false
	quest=2
	gold+=25
	give("potion",2)
	award(35)
	return true

func gate_open() -> bool:
	return int(enemy_hp.get("warden",1))==0

func finish() -> bool:
	if not gate_open() or won or not active_enemy.is_empty():
		return false
	won=true
	return true

func begin_fight(id: String) -> bool:
	if not active_enemy.is_empty() or not ENEMIES.has(id) or int(enemy_hp.get(id,0))<=0 or won:
		return false
	active_enemy=id
	round_number=0
	return true

func intent() -> String:
	return "Мощный замах" if (round_number+1)%3==0 else "Обычная атака"

func multiplier(id: String, school: String) -> float:
	var e: Dictionary=ENEMIES[id]
	if school in e.weak:
		return 1.25
	if school in e.resist:
		return 0.8
	return 1.0

func combat_preview(action: String) -> Dictionary:
	if active_enemy.is_empty():
		return {}
	var e: Dictionary=ENEMIES[active_enemy]
	var t:=stats()
	var skill:=action=="skill"
	var school:=str(CLASSES[class_id].school if skill else ITEMS.get(weapon,{}).get("school","blade"))
	var power: float=(float(t.atk)*1.6+3.0-float(e.def)*0.5) if skill else (float(t.atk)-float(e.def))
	var amount:=maxi(1,roundi(power*multiplier(active_enemy,school)))
	var attack_bonus:=mini(9,3+level+int(t.atk/5.0))
	return {"school":school,"damage":amount,"bonus":attack_bonus,"dc":e.ac,"multiplier":multiplier(active_enemy,school),"cost":int(CLASSES[class_id].cost) if skill else 0}

## Supplied D20 rolls are generated exactly once by the controller. No
## wall-clock or renderer dependency: the turn transaction is deterministic.
func turn(action: String, attack_roll: int, enemy_roll: int) -> Dictionary:
	if active_enemy.is_empty() or attack_roll<1 or attack_roll>20 or enemy_roll<1 or enemy_roll>20 or not action in ["attack","skill","guard","potion","ether","retreat"]:
		return {}
	var e: Dictionary=ENEMIES[active_enemy]
	var id:=active_enemy
	var t:=stats()
	if action=="skill" and mp<int(CLASSES[class_id].cost):
		return {}
	if action=="potion" and (quantity("potion")==0 or hp>=t.hp):
		return {}
	if action=="ether" and (quantity("ether")==0 or mp>=t.mp):
		return {}
	if action=="retreat":
		active_enemy=""
		round_number=0
		return {"text":"Ты отступил. Раны врага сохранились.","retreat":true}
	var result := {"hero_hit":0,"enemy_hit":0,"victory":false,"defeat":false,"text":""}
	var lines: PackedStringArray=[]
	if action in ["attack","skill"]:
		var p:=combat_preview(action)
		if action=="skill":
			mp-=p.cost
			if class_id=="cleric":
				hp=mini(t.hp,hp+12)
		var hit: bool=attack_roll==20 or (attack_roll!=1 and attack_roll+int(p.bonus)>=int(p.dc))
		var damage:int=roundi(float(p.damage)*(1.6 if attack_roll==20 else 1.0)) if hit else 0
		enemy_hp[id]=maxi(0,int(enemy_hp[id])-damage)
		result.hero_hit=damage
		lines.append(("Крит! " if attack_roll==20 else "")+str(damage)+" урона · D20 "+str(attack_roll)) 
		if int(enemy_hp[id])==0:
			active_enemy=""
			round_number=0
			gold=mini(100000,gold+int(e.gold))
			give("ore")
			if id=="warden":
				give("warden_blade")
			else:
				give("herb")
			award(e.xp)
			result.victory=true
			lines.append(e.name+" повержен! +"+str(e.gold)+" ◉")
			result.text=" | ".join(lines)
			return result
	elif action=="guard":
		mp=mini(t.mp,mp+5)
		lines.append("Защита · +5 MP")
	elif action=="potion":
		take("potion")
		hp=mini(t.hp,hp+30)
		lines.append("Зелье · до +30 HP")
	elif action=="ether":
		take("ether")
		mp=mini(t.mp,mp+18)
		lines.append("Эликсир · до +18 MP")
	round_number+=1
	var power:=1.6 if round_number%3==0 else 1.0
	var enemy_damage:=0
	if enemy_roll==20 or (enemy_roll!=1 and enemy_roll+3>=10+int(t.def)):
		enemy_damage=maxi(1,roundi(float(e.atk)*power-float(t.def)))
		if enemy_roll==20:
			enemy_damage=roundi(enemy_damage*1.5)
		if action=="guard":
			enemy_damage=maxi(1,roundi(enemy_damage*0.33))
	hp=maxi(0,hp-enemy_damage)
	result.enemy_hit=enemy_damage
	lines.append(e.name+": −"+str(enemy_damage)+" HP · D20 "+str(enemy_roll))
	if hp==0:
		enemy_hp[id]=e.hp
		active_enemy=""
		round_number=0
		gold-=floori(gold*0.2)
		restore()
		result.defeat=true
		lines.append("Ты очнулся у костра. Потеря 20% золота.")
	result.text=" | ".join(lines)
	return result

func save_data() -> Dictionary:
	return {"version":VERSION,"hero_name":hero_name,"race":race_id,"class":class_id,"level":level,"xp":xp,"points":points,"gold":gold,"hp":hp,"mp":mp,"training":training.duplicate(),"inventory":inventory.duplicate(),"weapon":weapon,"armor":armor,"enemy_hp":enemy_hp.duplicate(),"quest":quest,"chest":chest_opened,"herbs":herbs_collected,"won":won}

static func integer(value: Variant, lo: int, hi: int) -> bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

## Validate into a new state first; live game is replaced only upon success.
static func load_data(raw: Variant) -> ExpeditionState:
	if typeof(raw)!=TYPE_DICTIONARY:
		return null
	var d: Dictionary=raw
	if not integer(d.get("version"),VERSION,VERSION) or typeof(d.get("hero_name"))!=TYPE_STRING or str(d.hero_name).length()>24 or typeof(d.get("race"))!=TYPE_STRING or typeof(d.get("class"))!=TYPE_STRING or not RACES.has(d.race) or not CLASSES.has(d["class"]):
		return null
	for k in ["level","xp","points","gold","hp","mp","quest"]:
		var limits: Dictionary={"level":[1,20],"xp":[0,10000],"points":[0,19],"gold":[0,100000],"hp":[1,500],"mp":[0,300],"quest":[0,2]}
		if not integer(d.get(k),limits[k][0],limits[k][1]):
			return null
	for k in ["chest","herbs","won"]:
		if typeof(d.get(k))!=TYPE_BOOL:
			return null
	if typeof(d.get("inventory"))!=TYPE_DICTIONARY or typeof(d.get("training"))!=TYPE_DICTIONARY or typeof(d.get("enemy_hp"))!=TYPE_DICTIONARY:
		return null
	var s:=ExpeditionState.new()
	s.new_hero(d.hero_name,d.race,d["class"])
	s.level=int(d.level)
	s.xp=int(d.xp)
	s.points=int(d.points)
	s.gold=int(d.gold)
	var used_points:int=0
	if d.training.size()!=4:
		return null
	for k in s.training:
		if not integer(d.training.get(k),0,19):
			return null
		s.training[k]=int(d.training[k])
		used_points+=s.training[k]
	if used_points+s.points>s.level-1:
		return null
	s.inventory={}
	for id in d.inventory:
		if not ITEMS.has(id) or not integer(d.inventory[id],1,99):
			return null
		s.inventory[id]=int(d.inventory[id])
	if typeof(d.get("weapon"))!=TYPE_STRING or typeof(d.get("armor"))!=TYPE_STRING:
		return null
	if not ITEMS.has(d.weapon) or ITEMS[d.weapon].type!="weapon" or s.quantity(d.weapon)<1:
		return null
	if not str(d.armor).is_empty() and (not ITEMS.has(d.armor) or ITEMS[d.armor].type!="armor" or s.quantity(d.armor)<1):
		return null
	s.weapon=d.weapon
	s.armor=d.armor
	if d.enemy_hp.size()!=ENEMIES.size():
		return null
	for id in ENEMIES:
		if not integer(d.enemy_hp.get(id),0,ENEMIES[id].hp):
			return null
		s.enemy_hp[id]=int(d.enemy_hp[id])
	s.chest_opened=d.chest
	s.herbs_collected=d.herbs
	s.quest=int(d.quest)
	s.won=d.won
	if s.quest==2 and (not s.chest_opened or not s.gate_open()) or s.won and not s.gate_open():
		return null
	if s.quantity("warden_blade")>0 and not s.gate_open():
		return null
	var t:=s.stats()
	if not integer(d.hp,1,t.hp) or not integer(d.mp,0,t.mp):
		return null
	s.hp=int(d.hp)
	s.mp=int(d.mp)
	return s
