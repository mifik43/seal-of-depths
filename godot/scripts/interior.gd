class_name ExpeditionInterior
extends ExpeditionDungeon
## Native walk-in interior: furnished rooms retain real body colliders,
## warm practical lighting and a clear aisle to the shared exit.
const KINDS:=["tavern","inn","shop"]
const INTERIOR_SIZE:=Vector2i(9,7)
const ARRIVAL_INTERIOR:=Vector2i(4,5)
const EXIT_CELL_INTERIOR:=Vector2i(4,5)
const TITLES:={"tavern":"Таверна «Медный фонарь»","inn":"Постоялый двор «Шёлковый путь»","shop":"Лавка «Дары четырёх царств»"}
const CEILING_HEIGHT:=4.45
var kind:="tavern"
var built:=false
var oak:StandardMaterial3D
var dark_oak:StandardMaterial3D
var plaster:StandardMaterial3D
var brass:StandardMaterial3D
var cloth:StandardMaterial3D
var silk:StandardMaterial3D
var ceramic:StandardMaterial3D
var dark:StandardMaterial3D
var lamp_mat:StandardMaterial3D
var hearth_lights:Array[OmniLight3D]=[]
var room_lights:Array[OmniLight3D]=[]

func configure(value:String)->bool:
	if built or not KINDS.has(value):return false
	kind=value;return true

func is_open(c:Vector2i)->bool:
	if c.x<1 or c.x>7 or c.y<1 or c.y>5:return false
	if kind=="inn":
		if c.y==3 and c.x not in [2,4,6]:return false
		if c.y in [1,2] and c.x in [3,5]:return false
	return true

func solid_architecture(c:Vector2i)->bool:
	return grid.region.has_point(c) and not is_open(c)

func build()->void:
	if built:return
	built=true
	oak=ExpeditionRealMaterials.material("oak",Color("#b79a74"),Vector3(1.0,1.8,1))
	dark_oak=ExpeditionRealMaterials.material("oak",Color("#69523f"),Vector3(1.1,1.3,1))
	plaster=ExpeditionRealMaterials.material("plaster",Color("#d1bea2"),Vector3(2.0,1.4,1))
	stone_mat=ExpeditionRealMaterials.material("wall",Color("#9d9787"))
	wall_mat=plaster;wood_mat=oak
	brass=MeshFactory.material(Color("#bba56f"),.51,.64)
	bronze_mat=brass
	cloth=MeshFactory.material(Color("#8d5960"),.91,0,preload("res://assets/material-cloth-v1.webp"))
	silk=MeshFactory.material(Color("#496d70"),.73,.02,preload("res://assets/material-cloth-v1.webp"))
	ceramic=MeshFactory.material(Color("#b9bca1"),.59,.04)
	dark=MeshFactory.material(Color("#372e2a"),.96)
	magic_mat=MeshFactory.glow(Color("#d4ad75"),.35)
	lamp_mat=MeshFactory.glow(Color("#f4cd8a"),.78)
	grid.region=Rect2i(Vector2i.ZERO,INTERIOR_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	build_shell()
	build_entry()
	match kind:
		"tavern":build_tavern()
		"inn":build_inn()
		"shop":build_shop()
	build_lighting()

func build_shell()->void:
	var floor_mat:=ExpeditionRealMaterials.material("oak",Color("#b59a79"),Vector3(9,7,1))
	MeshFactory.solid_box(self,Vector3(36,.32,28),Vector3(16,-.16,12),floor_mat)
	MeshFactory.solid_box(self,Vector3(36,.28,28),Vector3(16,CEILING_HEIGHT+.14,12),dark_oak)
	for y in range(INTERIOR_SIZE.y):
		for x in range(INTERIOR_SIZE.x):
			var c:=Vector2i(x,y)
			if not is_open(c):
				grid.set_point_solid(c,true)
				# Every visible room partition is real stone/timber wall.
				for d in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
					if is_open(c+d):
						MeshFactory.solid_box(self,Vector3(4,CEILING_HEIGHT,4),cell_position(c)+Vector3(0,CEILING_HEIGHT*.5,0),plaster)
						break
	# Timber uprights, wall rails, ceiling coffer beams and wainscot.
	for x in range(1,8):
		for z in [2.12,21.88]:
			var n:=MeshFactory.pivot(self,Vector3(x*4.0,0,z))
			MeshFactory.box(n,Vector3(.20,CEILING_HEIGHT,.17),Vector3(0,CEILING_HEIGHT*.5,0),dark_oak)
			MeshFactory.box(n,Vector3(3.88,.18,.17),Vector3(0,.82,0),dark_oak)
			MeshFactory.box(n,Vector3(3.88,.20,.17),Vector3(0,4.14,0),dark_oak)
			MeshFactory.box(n,Vector3(3.84,.62,.075),Vector3(0,.35,-.035 if z<5 else .035),oak)
	for y in range(1,6):
		for x in [2.12,29.88]:
			var n:=MeshFactory.pivot(self,Vector3(x,0,y*4.0))
			MeshFactory.box(n,Vector3(.17,CEILING_HEIGHT,.20),Vector3(0,CEILING_HEIGHT*.5,0),dark_oak)
			MeshFactory.box(n,Vector3(.17,.18,3.88),Vector3(0,.82,0),dark_oak)
			MeshFactory.box(n,Vector3(.17,.20,3.88),Vector3(0,4.14,0),dark_oak)
	for z in [4.1,8.0,12.0,16.0,20.0]:
		MeshFactory.box(self,Vector3(28,.32,.28),Vector3(16,4.28,z),dark_oak)
	for x in [8.1,16.0,23.9]:
		MeshFactory.box(self,Vector3(.27,.29,20),Vector3(x,4.21,12),dark_oak)
	# Original lattice screens in the thick north/east/west walls. They
	# are glazed decoration, not misleading exterior routes.
	for cell in [Vector2i(2,1),Vector2i(6,1)]:
		build_lattice(cell_position(cell)+Vector3(0,1.86,-1.78),0)
	for cell in [Vector2i(1,4),Vector2i(1,2)]:
		build_lattice(cell_position(cell)+Vector3(-1.78,1.86,0),PI*.5)
	for cell in [Vector2i(7,4),Vector2i(7,2)]:
		build_lattice(cell_position(cell)+Vector3(1.78,1.86,0),-PI*.5)

func build_lattice(pos:Vector3,rotation_y:float)->void:
	var n:=MeshFactory.pivot(self,pos);n.rotation.y=rotation_y;n.name="CarvedLattice"
	var paper:=MeshFactory.glow(Color("#d9c7a2"),.13)
	MeshFactory.box(n,Vector3(1.45,1.35,.105),Vector3.ZERO,dark_oak)
	MeshFactory.box(n,Vector3(1.27,1.16,.11),Vector3(0,0,.082),paper)
	for x in [-.58,-.38,-.19,0,.19,.38,.58]:
		MeshFactory.box(n,Vector3(.045,1.22,.10),Vector3(x,0,.19),oak)
	for y in [-.52,-.30,-.10,.10,.30,.52]:
		MeshFactory.box(n,Vector3(1.28,.045,.10),Vector3(0,y,.19),oak)
	for side in [-1,1]:
		for i in range(3):
			MeshFactory.box(n,Vector3(.035,.22,.11),Vector3(side*(.15+i*.16),.32-i*.21,.22),brass,Vector3(0,0,side*.73))
	MeshFactory.merge_visuals(n)

func build_entry()->void:
	# Return is via a closed carved exit door backed by the real south wall.
	var n:=MeshFactory.pivot(self,cell_position(EXIT_CELL_INTERIOR)+Vector3(0,0,1.62))
	n.name="InteriorExit"
	MeshFactory.box(n,Vector3(1.64,2.77,.16),Vector3(0,1.385,.12),dark_oak)
	for i in range(6):
		MeshFactory.box(n,Vector3(.235,2.53,.145),Vector3(-.60+i*.24,1.33,-.01),oak)
	for y in [.34,1.45,2.40]:
		MeshFactory.box(n,Vector3(1.53,.12,.19),Vector3(0,y,-.086),brass)
	for x in [-.79,.79]:
		MeshFactory.box(n,Vector3(.15,2.85,.22),Vector3(x,1.43,-.11),dark_oak)
	MeshFactory.box(n,Vector3(1.85,.21,.23),Vector3(0,2.84,-.095),dark_oak)
	MeshFactory.sphere(n,.06,Vector3(.49,1.44,-.19),brass)
	marker(n,"Выход на улицу",2.98)
	interactables.append({"id":"exit_interior","pos":n.position,"title":"Выход на улицу"})
	MeshFactory.merge_visuals(n)
	rug(cell_position(Vector2i(4,5))+Vector3(0,.022,-.13),Vector2(2.75,2.1),Color("#925d55"))

func rug(pos:Vector3,size:Vector2,tint:Color)->void:
	var sh:=Shader.new()
	sh.code="""shader_type spatial;
		uniform vec4 textile : source_color=vec4(.45,.19,.15,1);
		void fragment(){
			vec2 uv=UV;vec2 q=abs(uv-.5);
			float border=1.-smoothstep(.012,.024,abs(max(q.x,q.y)-.455));
			float inner=1.-smoothstep(.008,.015,abs(max(q.x,q.y)-.387));
			vec2 motif=abs(fract(uv*vec2(4.,6.))-.5);
			float diamond=1.-smoothstep(.010,.025,abs(motif.x+motif.y-.39));
			float stitch=.92+.08*sin(UV.x*390.)*cos(UV.y*420.);
			vec3 gold=vec3(.69,.49,.25);vec3 dark=vec3(.13,.16,.17);
			ALBEDO=mix(textile.rgb,dark,inner*.82);
			ALBEDO=mix(ALBEDO,gold,max(border,diamond*.48*(1.-smoothstep(.32,.43,max(q.x,q.y)))))*stitch;
			ROUGHNESS=.96;
		}
	"""
	var m:=ShaderMaterial.new();m.shader=sh;m.set_shader_parameter("textile",tint)
	var plane:=PlaneMesh.new();plane.size=size
	var mesh:=MeshFactory.instance(self,plane,m,pos);mesh.name="WovenFloorCarpet"
	mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func wall_banner(pos:Vector3,turn:float,tint:Color)->void:
	var n:=MeshFactory.pivot(self,pos);n.name="WovenWallHanging";n.rotation.y=turn
	var sh:=Shader.new()
	sh.code="""shader_type spatial;
		render_mode cull_disabled;
		uniform vec4 silk_tint : source_color=vec4(.45,.22,.15,1);
		void vertex(){VERTEX.z+=.017*sin(UV.x*31.)*sin(UV.y*3.14159);}
		void fragment(){
			vec2 q=abs(UV-.5);float b=1.-smoothstep(.007,.017,abs(max(q.x,q.y)-.45));
			float d=1.-smoothstep(.009,.021,abs(q.x*1.1+q.y*.87-.29));
			float petals=1.-smoothstep(.035,.075,abs(length((UV-.5)*vec2(1.0,1.3))-.17+.025*sin(atan(q.y,q.x)*8.)));
			float thread=.93+.07*sin(UV.x*260.)*cos(UV.y*390.);
			ALBEDO=mix(silk_tint.rgb,vec3(.69,.48,.23),max(b,max(d*.85,petals*.56)))*thread;
			ROUGHNESS=.85;
		}
	"""
	var mat:=ShaderMaterial.new();mat.shader=sh;mat.set_shader_parameter("silk_tint",tint)
	var quad:=QuadMesh.new();quad.size=Vector2(1.72,2.46)
	MeshFactory.instance(n,quad,mat)
	MeshFactory.cylinder(n,.046,.046,1.97,Vector3(0,1.24,.05),dark_oak,Vector3(0,0,PI*.5))
	for x in [-1.0,1.0]:MeshFactory.sphere(n,.069,Vector3(x,1.24,.05),brass)
	for i in range(10):
		var x:float=-.76+float(i)*.169
		MeshFactory.cylinder(n,.023,.042,.14,Vector3(x,-1.28,.013),brass)
	MeshFactory.merge_visuals(n)

func build_tavern()->void:
	rug(Vector3(16,.025,12),Vector2(4.4,11.3),Color("#87564e"))
	# Real seating footprints on both sides of the public aisle.
	for c in [Vector2i(3,3),Vector2i(5,3),Vector2i(3,4),Vector2i(5,4)]:
		dining_table(c)
	build_counter(Vector2i(4,1),true)
	wall_banner(Vector3(12,2.38,2.26),0,Color("#975e52"))
	wall_banner(Vector3(20,2.38,2.26),0,Color("#577f79"))
	build_hearth(Vector2i(1,1),0)
	build_hearth(Vector2i(7,1),0)
	add_staff(Vector2i(4,2),"tavern_keeper",Color("#986953"),"Айра · хозяйка таверны",Vector3(-1.16,0,.45))
	service_spot(Vector2i(4,3),"tavern_food","Меню и горячая еда",Vector3(1.35,0,0))
	for c in [Vector2i(1,2),Vector2i(7,2)]:
		build_barrel(c)
	# Suspended lanterns have an actual chain connected to ceiling.
	for p in [Vector3(8,3.20,11),Vector3(24,3.20,11),Vector3(16,3.20,6),Vector3(16,3.20,19)]:
		hanging_lantern(p)

func dining_table(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="DiningTable_%d_%d"%[c.x,c.y]
	MeshFactory.solid_box(n,Vector3(2.14,.86,1.20),Vector3(0,.43,0),oak).get_child(0).hide()
	# Slatted top, apron, turned legs and gold corner caps.
	for i in range(5):MeshFactory.box(n,Vector3(2.24,.105,.23),Vector3(0,.83,-.46+i*.23),oak)
	for z in [-.57,.57]:
		MeshFactory.box(n,Vector3(2.12,.15,.13),Vector3(0,.70,z),dark_oak)
	for x in [-.88,.88]:
		for z in [-.43,.43]:
			MeshFactory.cylinder(n,.065,.09,.75,Vector3(x,.41,z),dark_oak)
			MeshFactory.cylinder(n,.105,.078,.09,Vector3(x,.07,z),brass)
	for side in [-1,1]:
		var z:float=side*1.04
		var b:=MeshFactory.solid_box(n,Vector3(2.12,.47,.42),Vector3(0,.235,z),dark_oak)
		b.get_child(0).hide()
		MeshFactory.box(n,Vector3(2.20,.12,.43),Vector3(0,.43,z),oak)
		for x in [-.76,.76]:
			MeshFactory.box(n,Vector3(.13,.43,.32),Vector3(x,.215,z),dark_oak)
	MeshFactory.box(n,Vector3(.70,.018,1.18),Vector3(0,.895,0),silk)
	# A plate, actual loaves, cups and little pitchers.
	for p in [Vector3(-.55,.90,.20),Vector3(.52,.90,-.19)]:
		MeshFactory.cylinder(n,.185,.21,.032,p,ceramic)
		MeshFactory.sphere(n,.155,p+Vector3(0,.077,0),MeshFactory.material(Color("#b08c54"),.82),Vector3(1.0,.48,.80))
	for p in [Vector3(-.48,.93,-.35),Vector3(.63,.93,.33)]:
		cup(n,p,.12)
	MeshFactory.merge_visuals(n)

func cup(n:Node3D,p:Vector3,size:float)->void:
	var root:=MeshFactory.pivot(n,p)
	ExpeditionScenery.circular_loft(root,[Vector2(size*.66,0),Vector2(size*.74,.04),Vector2(size,.16),Vector2(size*.94,.18),Vector2(size*.77,.17),Vector2(size*.58,.045)],ceramic,"GlazedCup")
	MeshFactory.cylinder(root,size*.54,size*.57,.012,Vector3(0,.045,0),dark)

func build_counter(c:Vector2i,tavern:bool)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="CarvedCounter"
	MeshFactory.solid_box(n,Vector3(3.50,.97,.92),Vector3(0,.485,0),oak).get_child(0).hide()
	MeshFactory.box(n,Vector3(3.58,.15,1.04),Vector3(0,.95,0),dark_oak)
	MeshFactory.box(n,Vector3(3.45,.17,.94),Vector3(0,.085,0),dark_oak)
	MeshFactory.box(n,Vector3(3.48,.72,.83),Vector3(0,.52,0),oak)
	for x in [-1.34,-.67,0,.67,1.34]:
		MeshFactory.box(n,Vector3(.55,.53,.09),Vector3(x,.51,.46),dark_oak)
		MeshFactory.box(n,Vector3(.47,.44,.07),Vector3(x,.51,.52),oak)
		MeshFactory.box(n,Vector3(.041,.20,.08),Vector3(x,.51,.57),brass,Vector3(0,0,.63))
	if tavern:
		for x in [-1.27,-.88,.92,1.29]:cup(n,Vector3(x,1.03,-.12),.10)
		var board:=MeshFactory.box(n,Vector3(.53,.04,.45),Vector3(0,1.055,.10),oak)
		board.rotation.y=.18
		MeshFactory.sphere(n,.17,Vector3(0,1.14,.1),MeshFactory.material(Color("#c5a06d"),.9),Vector3(1.22,.55,.68))
	else:
		for i in range(3):MeshFactory.box(n,Vector3(.22,.10,.30),Vector3(-.9+i*.27,1.04,.02),silk)
		MeshFactory.cylinder(n,.12,.15,.40,Vector3(.90,1.21,.04),ceramic)
	MeshFactory.merge_visuals(n)

func build_barrel(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="StorageCask"
	MeshFactory.solid_box(n,Vector3(.95,1.08,.95),Vector3(0,.54,0),oak).get_child(0).hide()
	ExpeditionScannedProps.spawn(n,"barrel",Vector3.ZERO,Vector3(.92,1.06,.92))

func build_hearth(c:Vector2i,rotation_y:float)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,-.55));n.name="WarmHearth";n.rotation.y=rotation_y
	# Real stone hearth, open firebox, lintel and chimney. The collider is
	# a single footplate to keep players off the low flame.
	MeshFactory.solid_box(n,Vector3(2.0,.50,1.32),Vector3(0,.25,0),stone_mat)
	MeshFactory.box(n,Vector3(1.91,1.82,.3),Vector3(0,1.30,-.54),stone_mat)
	for x in [-.83,.83]:
		MeshFactory.box(n,Vector3(.49,2.0,1.15),Vector3(x,1.15,0),stone_mat)
	MeshFactory.box(n,Vector3(2.10,.25,1.22),Vector3(0,2.18,0),stone_mat)
	MeshFactory.box(n,Vector3(1.42,1.94,.76),Vector3(0,3.24,-.12),stone_mat)
	MeshFactory.box(n,Vector3(1.1,.95,.07),Vector3(0,.97,-.36),dark)
	for x in [-.28,.28]:
		MeshFactory.cylinder(n,.068,.084,.78,Vector3(x,.58,.04),dark_oak,Vector3(0,0,PI*.5))
	for x in [-.27,.0,.27]:
		ExpeditionScenery.flame(n,Vector3(x,.62,.08),.56+(.14 if x==0 else .0),.18)
	var light:=OmniLight3D.new();light.position=Vector3(0,1.08,.47)
	light.light_color=Color("#ffb66c");light.light_energy=2.25;light.omni_range=7.6;light.shadow_enabled=true;n.add_child(light);hearth_lights.append(light)
	MeshFactory.merge_visuals(n)

func hanging_lantern(p:Vector3)->void:
	var n:=MeshFactory.pivot(self,p);n.name="SuspendedLantern"
	# Dark rod from lantern cap to ceiling beam, no ambiguous floating lamp.
	var length:=maxf(.14,CEILING_HEIGHT-p.y-.30)
	MeshFactory.cylinder(n,.022,.022,length,Vector3(0,.30+length*.5,0),brass)
	MeshFactory.cylinder(n,.21,.29,.12,Vector3(0,.23,0),dark_oak)
	MeshFactory.cylinder(n,.29,.21,.10,Vector3(0,-.23,0),dark_oak)
	MeshFactory.cylinder(n,.22,.22,.48,Vector3.ZERO,lamp_mat)
	for i in range(8):
		var a:=float(i)*TAU/8
		MeshFactory.cylinder(n,.023,.023,.52,Vector3(cos(a)*.23,0,sin(a)*.23),dark_oak)
	MeshFactory.sphere(n,.064,Vector3(0,-.32,0),brass)
	var light:=OmniLight3D.new();light.position.y=-.12
	light.light_color=Color("#ffe0b0");light.light_energy=1.48;light.omni_range=8.5;light.shadow_enabled=false
	n.add_child(light);room_lights.append(light);MeshFactory.merge_visuals(n)

func add_staff(c:Vector2i,id:String,tint:Color,title:String,offset:Vector3)->void:
	add_npc(c,id,tint,title)
	var record:Dictionary=npcs[id]
	record.node.position+=offset
	record.home=record.node.position;record.entry.pos=record.node.position
	# Facing the entrance (south/+Z) rather than staring at the wall.
	record.parts.rig.rotation.y=PI

func service_spot(c:Vector2i,id:String,title:String,offset:Vector3=Vector3.ZERO)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+offset);n.name="Service_"+id
	# Service is an unobtrusive sign/tablet, not a blocking statue.
	MeshFactory.box(n,Vector3(.22,1.12,.20),Vector3(0,.56,0),dark_oak)
	MeshFactory.box(n,Vector3(.75,.35,.13),Vector3(0,1.05,0),oak)
	MeshFactory.box(n,Vector3(.63,.26,.055),Vector3(0,1.05,.087),brass)
	marker(n,title,1.46)
	interactables.append({"id":id,"pos":n.position,"title":title})

func build_inn()->void:
	rug(Vector3(16,.024,18),Vector2(4.0,5.1),Color("#516e72"))
	for x in [2,4,6]:
		build_room_arch(Vector2i(x,3))
	# Guest rooms have genuine partition walls, doors and bed colliders.
	for c in [Vector2i(1,1),Vector2i(4,1),Vector2i(7,1)]:
		build_bed(c)
	for c in [Vector2i(2,1),Vector2i(6,1)]:
		build_nightstand(c)
	add_staff(Vector2i(2,4),"innkeeper",Color("#6f8581"),"Линь · хозяин постоялого двора",Vector3(-1.12,0,.42))
	service_spot(Vector2i(4,2),"inn_rest","Комната для отдыха",Vector3(1.21,0,0))
	build_counter(Vector2i(2,5),false)
	wall_banner(Vector3(2.26,2.38,18),PI*.5,Color("#577f79"))
	build_hearth(Vector2i(7,5),PI)
	for p in [Vector3(8,3.2,6),Vector3(16,3.2,6),Vector3(24,3.2,6),Vector3(16,3.2,18)]:
		hanging_lantern(p)

func build_room_arch(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="GuestRoomThreshold"
	for x in [-1.58,1.58]:
		MeshFactory.solid_box(n,Vector3(.31,3.0,.68),Vector3(x,1.50,0),dark_oak)
		MeshFactory.box(n,Vector3(.45,.17,.82),Vector3(x,.09,0),brass)
	for i in range(9):
		var a:=PI*float(i)/8.
		MeshFactory.box(n,Vector3(.44,.48,.70),Vector3(cos(a)*1.45,2.71+sin(a)*.62,0),dark_oak,Vector3(0,0,a-PI/2))
	MeshFactory.box(n,Vector3(3.32,.19,.74),Vector3(0,3.66,0),brass)
	# Small tassels on lintel, no curtain collision or blocked sight.
	for x in [-.95,-.47,.47,.95]:
		MeshFactory.cylinder(n,.017,.024,.20,Vector3(x,3.48,.39),brass)
	MeshFactory.merge_visuals(n)

func build_bed(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="GuestBed_%d"%c.x
	var b:=MeshFactory.solid_box(n,Vector3(1.44,.68,2.22),Vector3(0,.34,0),oak);b.get_child(0).hide()
	MeshFactory.box(n,Vector3(1.48,.16,2.30),Vector3(0,.44,0),dark_oak)
	for x in [-.60,.60]:
		for z in [-1.0,1.0]:
			MeshFactory.cylinder(n,.072,.10,.56,Vector3(x,.285,z),oak)
	MeshFactory.box(n,Vector3(1.56,1.28,.15),Vector3(0,.91,-1.12),dark_oak)
	MeshFactory.box(n,Vector3(1.35,.97,.11),Vector3(0,.93,-1.02),oak)
	for x in [-.48,0,.48]:
		MeshFactory.box(n,Vector3(.045,.65,.13),Vector3(x,1.03,-.95),brass,Vector3(0,0,.21 if x<0 else -.21))
	var linen:=MeshFactory.material(Color("#dfd5ba"),.98,0,preload("res://assets/material-cloth-v1.webp"))
	MeshFactory.box(n,Vector3(1.35,.25,2.05),Vector3(0,.58,0),linen)
	for x in [-.32,.32]:
		MeshFactory.sphere(n,.32,Vector3(x,.80,-.71),linen,Vector3(.94,.38,.73))
	# Continuous soft fabric folds, a blanket draped over both sides.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const NX:=16;const NZ:=14
	for iz in range(NZ):
		for ix in range(NX):
			var pts:=PackedVector3Array();var uv:=PackedVector2Array()
			for q in [Vector2(ix,iz),Vector2(ix+1,iz),Vector2(ix+1,iz+1),Vector2(ix,iz+1)]:
				var u:float=q.x/NX;var v:float=q.y/NZ;var x:float=lerpf(-.82,.82,u);var z:float=lerpf(-.33,1.04,v)
				var drop:=smoothstep(.56,.82,absf(x))*.20
				pts.append(Vector3(x,.745-drop+sin(x*15.0+z*2.7)*.021,z));uv.append(Vector2(u,v))
			ExpeditionScenery.polygon(st,pts,Vector3.UP,Color.WHITE,uv)
	st.generate_tangents()
	ExpeditionScenery.mesh_material(silk,n,st,"DrapedBedCover")
	for i in range(10):
		MeshFactory.box(n,Vector3(.06,.018,.035),Vector3(-.61+i*.136,.76,1.00),brass)
	MeshFactory.merge_visuals(n)

func build_nightstand(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="BedsideCabinet"
	MeshFactory.solid_box(n,Vector3(.66,.65,.55),Vector3(0,.325,0),oak)
	MeshFactory.box(n,Vector3(.73,.09,.64),Vector3(0,.65,0),dark_oak)
	MeshFactory.box(n,Vector3(.56,.31,.06),Vector3(0,.39,.30),dark_oak)
	MeshFactory.sphere(n,.045,Vector3(0,.39,.35),brass)
	cup(n,Vector3(0,.71,0),.095)

func build_shop()->void:
	rug(Vector3(16,.024,14),Vector2(4.1,11.1),Color("#5f7571"))
	build_counter(Vector2i(4,1),false)
	wall_banner(Vector3(12,2.38,2.26),0,Color("#8c684e"))
	wall_banner(Vector3(20,2.38,2.26),0,Color("#6b7f7e"))
	for c in [Vector2i(1,1),Vector2i(2,1),Vector2i(6,1),Vector2i(7,1)]:
		build_shelves(c,0)
	for c in [Vector2i(1,2),Vector2i(1,3),Vector2i(1,4)]:
		build_shelves(c,PI*.5)
	for c in [Vector2i(7,2),Vector2i(7,3),Vector2i(7,4)]:
		build_shelves(c,-PI*.5)
	# Freestanding product displays flank central clear route.
	for c in [Vector2i(3,3),Vector2i(5,3)]:
		build_display(c)
	add_staff(Vector2i(4,2),"merchant",Color("#917451"),"Мира · торговка",Vector3(-1.15,0,.35))
	service_spot(Vector2i(4,3),"shop_counter","Товары и цены",Vector3(1.28,0,0))
	for p in [Vector3(8,3.2,10),Vector3(24,3.2,10),Vector3(16,3.2,7),Vector3(16,3.2,19)]:
		hanging_lantern(p)

func build_shelves(c:Vector2i,turn:float)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="StockShelf_%d_%d"%[c.x,c.y]
	n.rotation.y=turn
	MeshFactory.solid_box(n,Vector3(2.48,2.48,.68),Vector3(0,1.24,0),oak).get_child(0).hide()
	MeshFactory.box(n,Vector3(2.42,2.44,.14),Vector3(0,1.22,-.27),dark_oak)
	for x in [-1.17,1.17]:
		MeshFactory.box(n,Vector3(.12,2.50,.72),Vector3(x,1.25,0),dark_oak)
	for y in [.12,.78,1.45,2.11,2.47]:
		MeshFactory.box(n,Vector3(2.51,.10,.76),Vector3(0,y,0),oak)
		MeshFactory.box(n,Vector3(2.50,.04,.10),Vector3(0,y+.066,.37),brass)
	# Distinct wares and vessels, with visible silhouettes and real materials.
	for i in range(4):
		var x:float=-.88+i*.58
		for row in range(3):
			var y:float=[.17,.83,1.50][row]
			if (i+row+c.x)%3==0:
				MeshFactory.box(n,Vector3(.38,.17,.42),Vector3(x,y+.10,0),cloth)
				MeshFactory.box(n,Vector3(.34,.10,.39),Vector3(x,y+.23,0),silk)
			else:
				vessel(n,Vector3(x,y,.04),.12+float(i%2)*.035,(i+row+c.y)%3)
	MeshFactory.merge_visuals(n)

func vessel(n:Node3D,p:Vector3,r:float,variant:int)->void:
	var root:=MeshFactory.pivot(n,p)
	var glaze:=MeshFactory.material(Color("#688d85") if variant==0 else Color("#bc9c69") if variant==1 else Color("#996c80"),.42,.09)
	ExpeditionScenery.circular_loft(root,[Vector2(r*.56,0),Vector2(r*.92,.065),Vector2(r,.17),Vector2(r*.85,.27),Vector2(r*.35,.32),Vector2(r*.36,.40),Vector2(r*.48,.42)],glaze,"GlazedVessel")
	MeshFactory.cylinder(root,r*.35,r*.39,.052,Vector3(0,.44,0),dark_oak)

func build_display(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c));n.name="MerchandiseDisplay"
	MeshFactory.solid_box(n,Vector3(1.64,.77,1.18),Vector3(0,.385,0),oak)
	MeshFactory.box(n,Vector3(1.75,.12,1.27),Vector3(0,.78,0),dark_oak)
	MeshFactory.box(n,Vector3(1.55,.025,1.09),Vector3(0,.855,0),silk)
	for i in range(3):
		vessel(n,Vector3(-.48+i*.48,.88,-.25),.11+i*.023,i)
		MeshFactory.box(n,Vector3(.28,.11,.29),Vector3(-.48+i*.48,.925,.28),cloth)
	MeshFactory.merge_visuals(n)

func build_lighting()->void:
	var e:=Environment.new();e.background_mode=Environment.BG_COLOR;e.background_color=Color("#262421")
	e.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color=Color("#d1b99c");e.ambient_light_energy=.58
	e.fog_enabled=false
	e.tonemap_mode=Environment.TONE_MAPPER_FILMIC;e.tonemap_white=2.2
	e.adjustment_enabled=true;e.adjustment_saturation=.94;e.adjustment_brightness=1.03;e.adjustment_contrast=1.035
	ExpeditionGraphicsProfile.apply(e,true)
	var env:=WorldEnvironment.new();env.environment=e;add_child(env)
	# Entrance fill keeps paths readable on low graphics without fake sun.
	var fill:=OmniLight3D.new();fill.light_color=Color("#f4d8b5");fill.light_energy=.78
	fill.omni_range=8.5;fill.position=Vector3(16,2.78,19.5);fill.shadow_enabled=false
	add_child(fill);room_lights.append(fill)

func _process(delta:float)->void:
	super._process(delta)
	for i in range(hearth_lights.size()):
		hearth_lights[i].light_energy=2.15+.16*sin(time*7.4+i*2.3)+.09*sin(time*13.1+i)
