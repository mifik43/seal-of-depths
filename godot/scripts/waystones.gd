class_name ExpeditionWaystones
extends RefCounted
## The network never enters a story dungeon. Every stone must have been
## personally attuned, and destination locks are checked both on load and travel.
const FARE:=5
const MINUTES:=10
const STONES:={
	"harbour":{"name":"Речная Гавань","region":"frontier","cell":Vector2i(2,12),"arrival":Vector2i(2,11)},
	"ironwatch":{"name":"Железный Дозор","region":"frontier","cell":Vector2i(20,8),"arrival":Vector2i(20,9)},
	"forest":{"name":"Лесные угодья · запад","region":"wilds","cell":Vector2i(6,14),"arrival":Vector2i(6,15)},
	"settlement":{"name":"Лесные угодья · северный лагерь","region":"wilds","cell":Vector2i(37,15),"arrival":Vector2i(36,15)},
	"pass":{"name":"Северный перевал","region":"highlands","cell":Vector2i(4,15),"arrival":Vector2i(4,16)},
	"moonwood":{"name":"Лунолесье","region":"moonwood","cell":Vector2i(4,14),"arrival":Vector2i(3,14)}
}

static func permitted(id:String,hero:RefCounted)->bool:
	if hero==null or not STONES.has(id):return false
	match id:
		"ironwatch":return hero.city_unlocked()
		"pass":return int(hero.level)>=3
		"moonwood":return int(hero.highland_quest)==2
	return true

static func validate(raw:Variant,hero:RefCounted)->bool:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()>STONES.size():return false
	for id in raw:
		if typeof(id)!=TYPE_STRING or typeof(raw[id])!=TYPE_BOOL or not raw[id] or not permitted(id,hero):return false
	return true

static func spawn(area:ExpeditionDungeon,hero:RefCounted)->Dictionary:
	var models:Dictionary={}
	for id in STONES:
		var s:Dictionary=STONES[id]
		if s.region!=hero.region:continue
		var cell:Vector2i=s.cell
		if not area.grid.is_in_boundsv(cell) or area.grid.is_point_solid(cell):continue
		var pos:=ExpeditionDungeon.cell_position(cell)
		pos.y=area.ground_height(pos)
		var parent:=MeshFactory.pivot(area,pos)
		parent.name="Waystone_"+id
		var stone:=MeshFactory.material(Color("#6d7980"),.85,0,area.stone_tex,Vector3(.7,1.3,1))
		var brass:=MeshFactory.material(Color("#b5a06e"),.48,.5)
		var light_mat:=MeshFactory.glow(Color("#82e9ef"),1.1)
		# A raised circular stone plinth supports a faceted standing monolith.
		MeshFactory.cylinder(parent,.78,.85,.18,Vector3(0,.09,0),stone)
		MeshFactory.cylinder(parent,.52,.65,.18,Vector3(0,.27,0),stone)
		MeshFactory.cylinder(parent,.29,.45,1.82,Vector3(0,1.20,0),stone)
		MeshFactory.cylinder(parent,0,.32,.50,Vector3(0,2.36,0),stone)
		var body:=MeshFactory.solid_box(parent,Vector3(.57,2.2,.57),Vector3(0,1.1,0),stone)
		body.get_child(0).hide()
		MeshFactory.cylinder(parent,.37,.38,.07,Vector3(0,.66,0),brass)
		MeshFactory.cylinder(parent,.32,.33,.06,Vector3(0,1.89,0),brass)
		var rune_root:=MeshFactory.pivot(parent)
		for a in [0.0,PI/2,PI,PI*1.5]:
			var face:=MeshFactory.pivot(rune_root)
			face.rotation.y=a
			MeshFactory.box(face,Vector3(.10,.52,.034),Vector3(0,1.32,-.39),light_mat)
			for side in [-1,1]:
				MeshFactory.box(face,Vector3(.07,.28,.036),Vector3(side*.10,1.46,-.39),light_mat,Vector3(0,0,-side*.61))
		var ring:=MeshFactory.pivot(parent)
		for i in range(12):
			var a:=TAU*float(i)/12.0
			MeshFactory.box(ring,Vector3(.15,.03,.19),Vector3(cos(a)*.67,.20,sin(a)*.67),light_mat,Vector3(0,-a,0))
		var glow:=OmniLight3D.new()
		glow.light_color=Color("#78e7f2");glow.light_energy=.75;glow.omni_range=4.2
		glow.position=Vector3(0,1.25,0)
		parent.add_child(glow)
		var caption:=area.marker(parent,"Путевой камень",2.95)
		var entry:Dictionary={"id":"waystone:"+id,"pos":pos,"title":"Путевой камень · "+s.name}
		area.interactables.append(entry)
		models[id]={"node":parent,"runes":rune_root,"ring":ring,"glow":glow,"caption":caption,"entry":entry}
		refresh(models,id,hero)
	return models

static func refresh(models:Dictionary,id:String,hero:RefCounted)->void:
	if not models.has(id):return
	var m:Dictionary=models[id]
	var active:bool=hero.waystones.has(id)
	m.runes.visible=active
	m.ring.visible=active
	m.glow.visible=active
	m.caption.text="Путевой камень · "+("активирован" if active else "не настроен")
	m.entry.title="Путевой камень · "+STONES[id].name+(" · активирован" if active else " · настроить")
