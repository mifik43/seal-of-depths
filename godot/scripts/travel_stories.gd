class_name ExpeditionStories
extends RefCounted
## Authored optional encounters. Each is a single permanent decision in
## solo play. No external model, no real-money economy, no changes to quests.
const STORIES:={
	"broken_caravan":{"region":"wilds","cell":Vector2i(9,12),"level":1,"title":"Разбитый караван","hint":"По дороге от западного лагеря к роще.","kind":"cart","text":"Под обломками колеса лежит дорожная сумка. На записке: «Если сломается ось, не оставляйте груз волкам». Кто-то ждёт помощи.","options":[
		{"id":"repair","title":"Починить ось","desc":"Потратить 2 древесины и вернуть груз.","cost":{"timber":2},"gold":16,"xp":25,"loot":{"potion":1},"check":"","dc":0,"success":"Ты восстановил повозку. Караванщик наградил тебя за помощь.","failure":"","damage":0},
		{"id":"salvage","title":"Обыскать обломки","desc":"Проверка ловкости: среди обломков могут быть припасы.","cost":{},"gold":9,"xp":19,"loot":{"ore":2},"check":"agility","dc":11,"success":"Под щитом колеса найдены инструменты и руда.","failure":"Доски обрушились; пришлось отступить.","damage":5}]},
	"lost_scout":{"region":"wilds","cell":Vector2i(27,17),"level":2,"title":"Раненый следопыт","hint":"Южнее развалин старой сторожевой башни.","kind":"scout","text":"У дерева сидит следопыт с раной на ноге. Его спутники ушли за лекарством. Он просит помочь, пока не наступила ночь.","options":[
		{"id":"aid","title":"Отдать лечебное зелье","desc":"Один флакон лечения. Следопыт поделится запасами.","cost":{"potion":1},"gold":13,"xp":28,"loot":{"herb":3},"check":"","dc":0,"success":"Следопыт перевязал рану и благодарит тебя.","failure":"","damage":0},
		{"id":"trail","title":"Найти лечебные травы по следам","desc":"Проверка выживания, без расхода припасов.","cost":{},"gold":8,"xp":20,"loot":{"silverleaf":1},"check":"survival","dc":13,"success":"Ты нашёл его лекарственный свёрток в траве.","failure":"След потерялся, а колючки поранили руки.","damage":6}]},
	"pass_beacon":{"region":"highlands","cell":Vector2i(8,16),"level":3,"title":"Погасший маяк","hint":"У западной дороги Северного перевала.","kind":"beacon","text":"Сигнальная жаровня давно не горит. Путники ориентируются по огням, особенно в тумане.","options":[
		{"id":"fuel","title":"Разжечь сигнальный огонь","desc":"Древесина ×2; восстановить знак для караванов.","cost":{"timber":2},"gold":20,"xp":36,"loot":{"ether":1},"check":"","dc":0,"success":"Огонь разгорается. Горная стража оставила награду.","failure":"","damage":0},
		{"id":"climb","title":"Починить верхний отражатель","desc":"Проверка силы; опасные осыпающиеся ступени.","cost":{},"gold":14,"xp":32,"loot":{"iron_ingot":1},"check":"strength","dc":14,"success":"Отражатель снова виден с дальней дороги.","failure":"Ступенька сорвалась, но ты удержался.","damage":8}]},
	"runic_echo":{"region":"highlands","cell":Vector2i(30,18),"level":4,"title":"Голоса каменного круга","hint":"На восточном берегу перевала.","kind":"rune","text":"На древнем камне проступают руны. Внутри словно слышится эхо давно исчезнувшей экспедиции.","options":[
		{"id":"offer","title":"Оставить подношение","desc":"Руда и серебролист; почтить обитателей гор.","cost":{"ore":1,"silverleaf":1},"gold":19,"xp":38,"loot":{"frost_shard":1},"check":"","dc":0,"success":"Руны вспыхнули, на камне остался морозный осколок.","failure":"","damage":0},
		{"id":"decode","title":"Расшифровать знаки","desc":"Проверка знания магии. Эхо может обжечь.","cost":{},"gold":16,"xp":34,"loot":{"crystal":1},"check":"arcana","dc":15,"success":"Ты прочитал летопись и обнаружил кристалл.","failure":"Рунный импульс рассеялся, оставив ожог.","damage":9}]},
	"moon_letter":{"region":"moonwood","cell":Vector2i(14,14),"level":5,"title":"Письмо из Лунолесья","hint":"На дороге за восточной окраиной поселения.","kind":"letter","text":"На камне лежит промокший конверт с восковой печатью. Надпись почти смыта, но знак местного хранителя ещё различим.","options":[
		{"id":"restore","title":"Высушить и запечатать письмо","desc":"Потратить 2 травы на защитную обёртку.","cost":{"herb":2},"gold":23,"xp":42,"loot":{"silverleaf":2},"check":"","dc":0,"success":"Текст сохранён. Путники передадут письмо адресату.","failure":"","damage":0},
		{"id":"read","title":"Разобрать испорченную надпись","desc":"Проверка внимания, чтобы найти владельца.","cost":{},"gold":18,"xp":35,"loot":{"ether":1},"check":"survival","dc":15,"success":"По сохранившейся подписи удалось узнать отправителя.","failure":"Чернила расплылись; ответить на загадку не вышло.","damage":0}]},
	"moon_mirror":{"region":"moonwood","cell":Vector2i(26,15),"level":6,"title":"Лунное зеркало","hint":"Вблизи храмовой дороги, к востоку от Лунолесья.","kind":"mirror","text":"В чаше на небольшом постаменте отражается небо даже под облаками. Тихий звон сопровождает каждый порыв ветра.","options":[
		{"id":"cleanse","title":"Очистить чашу серебролистом","desc":"Серебролист ×2, чтобы снять проклятие.","cost":{"silverleaf":2},"gold":25,"xp":48,"loot":{"moon_crystal":1},"check":"","dc":0,"success":"Отражение стало спокойным. В воде остался лунный кристалл.","failure":"","damage":0},
		{"id":"touch","title":"Исследовать магическое отражение","desc":"Проверка магии; отражение может ответить.","cost":{},"gold":20,"xp":42,"loot":{"moon_crystal":2},"check":"arcana","dc":16,"success":"Ты удержал отражение и извлёк два осколка.","failure":"Волна холодного света отбросила тебя.","damage":10}]}
}
const REGION_NAMES={"wilds":"Лесные угодья","highlands":"Северный перевал","moonwood":"Лунолесье"}
const CHECK_NAMES={"agility":"Ловкость","survival":"Выживание","strength":"Сила","arcana":"Знание магии"}

static func option(id:String,choice:String)->Dictionary:
	if not STORIES.has(id):return {}
	for item in STORIES[id].options:
		if item.id==choice:return item
	return {}

## A story roll is fixed by character and encounter. Reloading or leaving
## the dialogue cannot turn a failed check into endless free rerolls.
static func roll(hero:RefCounted,id:String)->int:
	var material:="story-v1:"+str(hero.hero_name)+":"+str(hero.race_id)+":"+str(hero.class_id)+":"+id
	return int(material.sha256_text().substr(0,8).hex_to_int()%20)+1

static func bonus(hero:RefCounted,check:String)->int:
	var b:int=0
	match check:
		"agility":b=2 if hero.class_id=="ranger" else 0;b+=1 if hero.race_id=="elf" else 0;b+=mini(3,int(hero.training.atk)/3)
		"survival":b=2 if hero.class_id=="ranger" else 0;b+=1 if hero.race_id=="elf" else 0;b+=mini(3,int(hero.training.hp)/3)
		"strength":b=2 if hero.class_id=="warrior" else 0;b+=1 if hero.race_id in ["dwarf","orc"] else 0;b+=mini(3,int(hero.training.atk)/3)
		"arcana":b=2 if hero.class_id in ["mage","cleric"] else 0;b+=mini(2,hero.magic_studies.size());b+=mini(2,int(hero.training.mp)/3)
	return clampi(b,0,6)

static func can_resolve(hero:RefCounted,id:String,choice:String)->bool:
	if hero==null or not STORIES.has(id) or hero.travel_stories.has(id) or not hero.active_enemy.is_empty():return false
	var event:Dictionary=STORIES[id]
	var opt:=option(id,choice)
	if opt.is_empty() or hero.region!=event.region or hero.level<int(event.level):return false
	for item in opt.cost:
		if hero.quantity(item)<int(opt.cost[item]):return false
	for item in opt.loot:
		if hero.quantity(item)+int(opt.loot[item])-int(opt.cost.get(item,0))>99:return false
	return hero.gold<=100000-int(opt.gold)

static func resolve(hero:RefCounted,id:String,choice:String)->Dictionary:
	if not can_resolve(hero,id,choice):return {}
	var opt:=option(id,choice)
	var dice:=0 if opt.check.is_empty() else roll(hero,id)
	var modifier:=bonus(hero,opt.check)
	var success:bool=dice==0 or dice+modifier>=int(opt.dc)
	var record:Dictionary={"choice":choice,"roll":dice,"bonus":modifier,"success":success}
	# Commit once, before awarding anything. Every item change has already
	# been validated; failure has a modest non-fatal consequence, not loot.
	hero.travel_stories[id]=record
	for item in opt.cost:hero.take(item,int(opt.cost[item]))
	var gold:int=int(opt.gold) if success else 0
	hero.gold+=gold
	if success:
		for item in opt.loot:hero.give(item,int(opt.loot[item]))
	var xp:int=int(opt.xp) if success else maxi(4,int(opt.xp)/3)
	var before_level:int=hero.level
	var before_hp:int=hero.hp
	var before_mp:int=hero.mp
	hero.award(xp)
	if hero.level==before_level:
		hero.hp=before_hp;hero.mp=before_mp
	var damage:=mini(maxi(0,hero.hp-1),int(opt.damage)) if not success else 0
	hero.hp-=damage
	hero.advance_world(8)
	return {"success":success,"roll":dice,"bonus":modifier,"dc":opt.dc,"gold":gold,"xp":xp,"damage":damage,"text":opt.success if success else opt.failure}

static func valid(data:Variant,hero:RefCounted)->bool:
	if typeof(data)!=TYPE_DICTIONARY or data.size()>STORIES.size():return false
	for id in data:
		if typeof(id)!=TYPE_STRING or not STORIES.has(id) or hero.level<int(STORIES[id].level):return false
		var record:Variant=data[id]
		if typeof(record)!=TYPE_DICTIONARY or record.size()!=4 or typeof(record.get("choice"))!=TYPE_STRING or typeof(record.get("success"))!=TYPE_BOOL:return false
		var opt:=option(id,record.choice)
		if opt.is_empty() or not ExpeditionState.integer(record.get("roll"),0,20) or not ExpeditionState.integer(record.get("bonus"),0,6):return false
		var d:=int(record.roll);var b:=int(record.bonus)
		if opt.check.is_empty():
			if d!=0 or b!=0 or not record.success:return false
		else:
			if d!=roll(hero,id) or b>bonus(hero,opt.check) or record.success!=(d+b>=int(opt.dc)):return false
	return true

static func find_site(world:ExpeditionDungeon,id:String)->Vector2i:
	var preferred:Vector2i=STORIES[id].cell
	for distance in range(5):
		for z in range(-distance,distance+1):
			for x in range(-distance,distance+1):
				if absi(x)+absi(z)!=distance:continue
				var c:=preferred+Vector2i(x,z)
				if not world.grid.region.has_point(c) or world.grid.is_point_solid(c):continue
				if world is ExpeditionWilds and not (world is ExpeditionHighlands or world is ExpeditionMoonwood):
					var plot:=false
					for rect in ExpeditionBuildRules.PLOTS:
						if rect.grow(1).has_point(c):plot=true
					if plot:continue
				var pos:=ExpeditionDungeon.cell_position(c)
				var occupied:=false
				for e in world.interactables:
					if Vector2(pos.x-e.pos.x,pos.z-e.pos.z).length()<3.35:occupied=true;break
				if not occupied:return c
	return Vector2i(-1,-1)

static func spawn(world:ExpeditionDungeon,hero:RefCounted)->Dictionary:
	var models:Dictionary={}
	for id in STORIES:
		var event:Dictionary=STORIES[id]
		if event.region!=hero.region:continue
		var cell:=find_site(world,id)
		if cell.x<0:continue
		var pos:=ExpeditionDungeon.cell_position(cell);pos.y=world.ground_height(pos)
		var n:=MeshFactory.pivot(world,pos);n.name="TravelStory_"+id
		var data:=make_prop(n,event.kind,world)
		data["root"]=n;data["entry"]={"id":"story:"+id,"pos":pos,"title":"Путевая история · "+event.title}
		models[id]=data
		world.interactables.append(data.entry)
		var label:=world.marker(n,event.title,1.9)
		data["label"]=label
		refresh(models,id,hero)
	return models

static func make_prop(root:Node3D,kind:String,world:ExpeditionDungeon)->Dictionary:
	var wood:=ExpeditionRealMaterials.material("oak",Color("#8b7257"),Vector3(1.0,1.6,1.0))
	var stone:=ExpeditionRealMaterials.material("wall",Color("#9a9b91"))
	var cloth:=MeshFactory.material(Color("#746853"),.91,0,preload("res://assets/material-cloth-v1.webp"))
	var metal:=MeshFactory.weapon_steel(true)
	var gold:=MeshFactory.material(Color("#9f854b"),.54,.48)
	var ember:=MeshFactory.glow(Color("#d4a36f"),.45)
	var data:Dictionary={}
	match kind:
		"cart":
			var body:=MeshFactory.pivot(root,Vector3(0,.35,0));body.rotation.z=.16
			for i in range(6):MeshFactory.box(body,Vector3(.28,.11,1.02),Vector3(-.72+i*.28,0,0),wood)
			for side in [-1,1]:
				MeshFactory.box(body,Vector3(.07,.38,1.12),Vector3(side*.85,.17,0),wood)
				var tire:=TorusMesh.new();tire.inner_radius=.36;tire.outer_radius=.49;tire.rings=18;tire.ring_segments=12
				MeshFactory.instance(body,tire,metal,Vector3(side*.96,.05,.22),Vector3(0,0,PI/2))
				for i in range(6):
					var a:=TAU*i/6.0
					MeshFactory.box(body,Vector3(.075,.54,.045),Vector3(side*.96,.05+cos(a)*.25,.22+sin(a)*.25),wood,Vector3(a,0,0))
			MeshFactory.box(body,Vector3(.66,.38,.55),Vector3(.34,.26,.12),wood,Vector3(0,.2,0))
			MeshFactory.box(root,Vector3(.13,.12,1.5),Vector3(.85,.14,1.1),wood,Vector3(.2,.25,.1))
			data["art"]=body
		"scout":
			var person:=MeshFactory.pivot(root,Vector3(.14,-.12,0));person.rotation.x=.18
			var rig:=MeshFactory.humanoid(person,"npc:hunter",Color("#5e7557"),preload("res://assets/material-steel-v1.webp"))
			MeshFactory.joint(rig,"left_leg",-.6)
			MeshFactory.joint(rig,"right_leg",.25)
			MeshFactory.joint(rig,"left_arm",-.75)
			MeshFactory.joint(rig,"right_arm",-.26)
			MeshFactory.box(root,Vector3(.5,.3,.35),Vector3(-.58,.16,.22),cloth)
			data["person"]=person
		"beacon":
			ExpeditionScenery.circular_loft(root,[Vector2(.6,.03),Vector2(.48,.16),Vector2(.32,.68),Vector2(.46,.79),Vector2(.62,.95),Vector2(.5,1.02),Vector2(.42,.85),Vector2(.12,.81)],stone,"BeaconBase")
			for i in range(6):
				var a:=TAU*i/6.0
				MeshFactory.cylinder(root,.065,.09,.65,Vector3(cos(a)*.4,1.04,sin(a)*.4),wood,Vector3(cos(a)*.6,0,sin(a)*.6))
			var flame:=MeshFactory.pivot(root,Vector3(0,.98,0));ExpeditionScenery.flame(flame,Vector3.ZERO,.40,.12);flame.hide()
			data["flame"]=flame
		"rune","mirror":
			ExpeditionScenery.circular_loft(root,[Vector2(.66,.02),Vector2(.54,.12),Vector2(.31,.22),Vector2(.26,.64),Vector2(.36,.79),Vector2(.58,.88),Vector2(.58,.98),Vector2(.47,.99),Vector2(.14,.83)],stone,"StoryRitualStone")
			MeshFactory.cylinder(root,.44,.44,.025,Vector3(0,.95,0),ExpeditionScenery.water_material() if kind=="mirror" else gold)
			for i in range(8):
				var a:=TAU*i/8.0
				MeshFactory.box(root,Vector3(.09,.01,.20),Vector3(cos(a)*.31,1.0,sin(a)*.31),ember,Vector3(0,-a,0))
			if kind=="rune":MeshFactory.rugged_rock(root,.20,Vector3(0,1.13,0),MeshFactory.glow(Color("#95cddc"),.45),Vector3(.65,1.4,.65),389)
		_:
			MeshFactory.rugged_rock(root,.45,Vector3(0,.30,0),stone,Vector3(1.2,.72,.84),384)
			MeshFactory.box(root,Vector3(.29,.012,.20),Vector3(0,.55,0),MeshFactory.material(Color("#d1bc96"),.96),Vector3(0,.3,0))
			MeshFactory.sphere(root,.035,Vector3(.05,.565,.02),MeshFactory.material(Color("#893a36"),.69),Vector3(1,.23,1))
	# Keep the approach navigable; a small physical obstacle matches the
	# principal prop but never marks a whole road cell impassable.
	var collider:=MeshFactory.solid_box(root,Vector3(.44,.55,.44),Vector3(0,.275,0),stone)
	collider.get_child(0).hide()
	return data

static func refresh(models:Dictionary,id:String,hero:RefCounted)->void:
	if not models.has(id):return
	var n:Dictionary=models[id];var done:bool=hero.travel_stories.has(id)
	n.root.set_meta("resolved",done)
	if n.has("flame"):n.flame.visible=done and hero.travel_stories[id].success
	if n.has("art"):n.art.rotation.z=0.0 if done and hero.travel_stories[id].success else .16
	if n.has("person"):
		n.person.visible=not done
	if n.has("label"):n.label.text=STORIES[id].title+(" · завершено" if done else "")
