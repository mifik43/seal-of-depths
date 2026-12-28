class_name ExpeditionFrontier
extends ExpeditionDungeon
## Continuous walkable district. Roads and two settlements are native meshes.
## The mine/second gate use the same physical grid and enemy controller.
const FRONTIER_SIZE:=Vector2i(23,19)
const ARRIVAL:=Vector2i(3,10)
const MINE:=Vector2i(15,4)
const CITY_GATE:=Vector2i(19,10)
const CITY_CENTER:=Vector2i(21,10)
const ORE_CELL:=Vector2i(16,3)
const HERBS_CELL:=Vector2i(10,14)
const BOSS_CELL:=Vector2i(15,5)
var villagers:Array[Dictionary]=[]
var gather_models:Dictionary={}
var gate_node:Node3D
var city_barrier:CollisionShape3D
var daylight:DirectionalLight3D
var elapsed_world:float=0.0
var town_lamps:Array[OmniLight3D]=[]
var town_environment:Environment
var town_minute:int=-1
var grass:StandardMaterial3D
var roof_mat:StandardMaterial3D
var foliage:StandardMaterial3D
var water:StandardMaterial3D
var house_windows:Array[StandardMaterial3D]=[]

func build()->void:
	wall_mat=MeshFactory.material(Color("#a9a397"),0.96,0,stone_tex,Vector3(2,2,1))
	stone_mat=MeshFactory.material(Color("#969994"),0.95,0,paving_tex)
	wood_mat=MeshFactory.material(Color("#a38a6a"),0.90,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#99754a"),0.50,0.5)
	magic_mat=MeshFactory.glow(Color("#b8e3d3"),0.85)
	grass=ExpeditionScenery.ground_material()
	roof_mat=MeshFactory.material(Color("#a58a69"),0.88,0,timber_tex)
	foliage=MeshFactory.material(Color("#517248"),0.93)
	water=MeshFactory.material(Color("#588e99"),0.20,0.08)
	grid.region=Rect2i(Vector2i.ZERO,FRONTIER_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	# Outer boundaries and a genuine stone wall partition the second city.
	MeshFactory.solid_box(self,Vector3(92,0.4,76),Vector3(44,-0.2,36),grass)
	for y in range(FRONTIER_SIZE.y):
		for x in range(FRONTIER_SIZE.x):
			if x==0 or x==22 or y==0 or y==18 or (x==19 and y!=10):
				block(Vector2i(x,y),3.0,false)
	fortifications()
	grid.set_point_solid(CITY_GATE,true)
	# Connected road stretches from River Harbour to Ironwatch.
	MeshFactory.box(self,Vector3(76,0.035,3.8),Vector3(40,0.018,40),MeshFactory.material(Color("#aba18d"),0.92,0,paving_tex,Vector3(19,1,1)))
	MeshFactory.box(self,Vector3(3.8,0.032,22),Vector3(60,0.019,29),stone_mat)
	MeshFactory.box(self,Vector3(3.8,0.032,18),Vector3(40,0.019,49),stone_mat)
	# River Harbour: walk between buildings, fountain, benches and stalls.
	for entry in [[Vector2i(3,7),false],[Vector2i(6,7),true],[Vector2i(3,13),true],[Vector2i(6,13),false],[Vector2i(21,6),true],[Vector2i(21,14),false]]:
		house(entry[0],entry[1])
	fountain(Vector2i(5,10))
	guild_board(Vector2i(6,8))
	npc(Vector2i(4,8),"frontier_captain","Лиара · смотритель гавани",Color("#8d5551"),Vector3(0,0,1.1))
	npc(Vector2i(7,11),"smith","Борин · кузнец",Color("#916a47"),Vector3(1.0,0,0))
	npc(Vector2i(7,9),"merchant","Мира · торговка",Color("#567c61"),Vector3.ZERO)
	npc(Vector2i(4,12),"herbalist","Элина · травница",Color("#5e789f"),Vector3(0,0,-0.8))
	npc(Vector2i(8,10),"resident","Мирон · житель гавани",Color("#72694b"),Vector3(0,0,1.5))
	npc(Vector2i(5,12),"resident2","Ада · жительница гавани",Color("#82608a"),Vector3(1.4,0,0))
	npc(Vector2i(20,12),"resident3","Ольвар · житель Дозора",Color("#8c7449"),Vector3(0,0,1.4))
	npc(Vector2i(10,9),"leatherworker","Рута · кожевница",Color("#ac7850"),Vector3.ZERO)
	npc(Vector2i(9,12),"woodworker","Яромир · плотник",Color("#67734b"),Vector3.ZERO)
	npc(Vector2i(11,11),"jeweler","Селена · ювелир",Color("#9275a3"),Vector3.ZERO)
	npc(Vector2i(5,9),"cook","Марта · повар",Color("#9b6254"),Vector3.ZERO)
	craft_stall(Vector2i(10,9),"leatherworker")
	craft_stall(Vector2i(9,12),"woodworker")
	craft_stall(Vector2i(11,11),"jeweler")
	craft_stall(Vector2i(5,9),"cook")
	workshop(Vector2i(7,11),true)
	workshop(Vector2i(4,12),false)
	npc(Vector2i(21,9),"ironwatch","Тарен · комендант",Color("#83768f"),Vector3.ZERO)
	service(Vector2i(21,11),"enter_crypt","Крипта Забытых · вход")
	service(Vector2i(2,10),"return_dungeon","Путь к катакомбам")
	service(Vector2i(2,9),"enter_wilds","Лесные угодья · дорога")
	service(Vector2i(3,11),"camp","Трактир · отдых")
	service(Vector2i(7,12),"altar","Кузница · ремесло")
	for c in [Vector2i(3,9),Vector2i(7,10),Vector2i(11,10),Vector2i(17,10),Vector2i(20,10),Vector2i(21,8)]:
		street_lamp(c)
	market_stall(Vector2i(7,9))
	# Forest with real tree trunks and rock collisions. The main road stays clear.
	for c in [Vector2i(8,5),Vector2i(9,7),Vector2i(10,6),Vector2i(12,7),Vector2i(8,15),Vector2i(12,15),Vector2i(13,13),Vector2i(16,14),Vector2i(17,7),Vector2i(17,16)]:
		tree(c)
	# Mine: stone entrance and open excavation, visible from the path.
	for c in [Vector2i(13,2),Vector2i(14,2),Vector2i(15,2),Vector2i(16,2),Vector2i(17,2),Vector2i(13,3),Vector2i(13,4),Vector2i(13,5),Vector2i(17,3),Vector2i(17,4),Vector2i(17,5)]:
		block(c,3.8)
	for c in [Vector2i(13,4),Vector2i(14,2),Vector2i(16,2),Vector2i(17,4)]:
		mine_wall_relief(c)
	var arch:=MeshFactory.pivot(self,cell_position(Vector2i(15,6)))
	for x in [-1.6,1.6]:
		MeshFactory.solid_box(arch,Vector3(0.55,3.3,1),Vector3(x,1.65,0),wall_mat)
	MeshFactory.box(arch,Vector3(3.75,0.6,1.1),Vector3(0,3.3,0),wall_mat)
	marker(arch,"Шахта Серых жил",4.0)
	gather(ORE_CELL,"frontier_ore",false)
	gather(HERBS_CELL,"frontier_herbs",true)
	# Gate is a real solid body, not an interaction-only lock.
	var pos:=cell_position(CITY_GATE)
	gate_node=MeshFactory.pivot(self,pos)
	var orientation:=MeshFactory.pivot(gate_node)
	orientation.rotation.y=PI/2
	var barrier:=MeshFactory.solid_box(orientation,Vector3(3.9,3.4,0.45),Vector3(0,1.7,0),wood_mat)
	barrier.get_child(0).hide()
	var iron:=MeshFactory.material(Color("#665b53"),.68,.56,steel_tex)
	gate_leaves=ExpeditionGateArt.build_pair(orientation,3.56,3.4,iron,wood_mat,true)
	city_barrier=barrier.get_child(1) as CollisionShape3D
	for x in [-1.8,1.8]:
		MeshFactory.solid_box(orientation,Vector3(0.34,4.0,0.9),Vector3(x,2,0),wall_mat)
	MeshFactory.box(orientation,Vector3(4.0,0.65,1.0),Vector3(0,3.7,0),wall_mat)
	marker(gate_node,"Железный Дозор",4.3)
	interactables.append({"id":"city_gate","pos":pos,"title":"Ворота Железного Дозора"})
	environment_outside()

func mine_wall_relief(c:Vector2i)->void:
	# Battered sidewall stones remain aligned with the masonry, never rotate
	# a thin non-uniformly stretched rock across a clear walkable passage.
	var toward:=Vector3(1,0,0) if c.x==13 else Vector3(-1,0,0) if c.x==17 else Vector3(0,0,1)
	var tangent:=Vector3(toward.z,0,-toward.x)
	var root:=MeshFactory.pivot(self,cell_position(c));root.name="MineWallRelief_%d_%d"%[c.x,c.y]
	for row in range(3):
		for j in range(3):
			var pos:=toward*1.80+tangent*((j-1)*1.12)+Vector3(0,.35+row*1.22,0)
			var chunk:=MeshFactory.rugged_rock(root,.58,pos,wall_mat,Vector3(.42,.92,1.05) if toward.x!=0 else Vector3(1.05,.92,.42),c.x*311+c.y*71+row*3+j)
			chunk.rotation.y=(j-1)*.07

func block(c:Vector2i,height:float=3.0,show_box:bool=true)->void:
	grid.set_point_solid(c,true)
	var solid:=MeshFactory.solid_box(self,Vector3(4,height,4),cell_position(c)+Vector3(0,height/2,0),wall_mat)
	if not show_box:solid.get_child(0).hide()

func fort_run(first:Vector2i,count:int,along_x:bool)->void:
	var done:=0
	while done<count:
		var length:=mini(4,count-done)
		var offset:=Vector2i(done,0) if along_x else Vector2i(0,done)
		var p:=cell_position(first+offset)
		p+=Vector3(float(length-1)*2,0,0) if along_x else Vector3(0,0,float(length-1)*2)
		var style:="fort_wall_detail" if (first.x+first.y+done)%9==0 else "fort_wall"
		ExpeditionScannedProps.spawn(self,style,p,Vector3(4.0,4.35,float(length)*4.0),PI/2 if along_x else 0.0)
		done+=length

func fortifications()->void:
	# Original path grid and each solid wall cell remain exactly the same.
	# Long authentic battlement sections replace repeated primitive box visuals.
	fort_run(Vector2i(0,0),19,false)
	fort_run(Vector2i(22,0),19,false)
	fort_run(Vector2i(1,0),21,true)
	fort_run(Vector2i(1,18),21,true)
	fort_run(Vector2i(19,1),9,false)
	fort_run(Vector2i(19,11),7,false)
	for c in [Vector2i(0,0),Vector2i(22,0),Vector2i(0,18),Vector2i(22,18),Vector2i(19,9),Vector2i(19,11)]:
		ExpeditionScannedProps.spawn(self,"fort_tower",cell_position(c),Vector3(3.95,6.15,3.95),float(c.x+c.y)*.13)


func house(c:Vector2i,large:bool)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	n.name="OldTownhouse" if large else "CrofterCottage"
	ExpeditionScenery.contact(self,self,n.position,2.7,1.0)
	var h:=4.85 if large else 3.15
	var rise:=1.40 if large else 1.15
	MeshFactory.solid_box(n,Vector3(3.7,h,3.65),Vector3(0,h/2,0),wall_mat)
	var plaster:=ExpeditionScenery.plaster_material()
	var tile:=ExpeditionScenery.roof_material(large)
	var timber:=ExpeditionRealMaterials.material("oak",Color("#817260"),Vector3(1.0,1.75,1))
	var foundation:=ExpeditionRealMaterials.material("wall",Color("#b1aea2"),Vector3(2.0,.38,1))
	# Glass is deliberately subdued in daylight, warm after sunset.
	var glass:=MeshFactory.material(Color("#303b40"),.34,.04)
	glass.emission_enabled=true;glass.emission=Color("#e9ad67");glass.emission_energy_multiplier=.02
	house_windows.append(glass)
	for side in [0,1,2,3]:
		var f:=MeshFactory.pivot(n)
		f.rotation.y=side*PI/2
		MeshFactory.box(f,Vector3(3.68,.62,.14),Vector3(0,.31,-1.89),foundation)
		MeshFactory.box(f,Vector3(3.31,h-.88,.10),Vector3(0,h*.5+.15,-1.91),plaster)
		# Real diagonal half-timber braces meet sill/lintel beams, with
		# upper storey crossbeams on the taller building.
		for x in [-1.57,1.57]:
			MeshFactory.box(f,Vector3(.17,h,.20),Vector3(x,h*.5,-1.995),timber)
		var rails:Array[float]=[.66,h-.18]
		if large:rails.append(2.62)
		for y in rails:
			MeshFactory.box(f,Vector3(3.70,.17,.19),Vector3(0,y,-1.995),timber)
		for level in [1.71,3.62] if large else [1.88]:
			for x in [-1.05,1.05]:
				house_window(f,Vector3(x,float(level),-2.04),timber,foundation,glass)
		# Timbers go around the windows; a filled gable avoids the roof void.
		for direction in [-1,1]:
			var arm:float=float(direction)
			MeshFactory.box(f,Vector3(.13,1.05,.17),Vector3(arm*1.35,h-.77,-1.995),timber,Vector3(0,0,-arm*.42))
		if side==0:
			ExpeditionScannedProps.spawn(f,"door",Vector3(0,0,-2.16),Vector3(1.12,2.12,.28),PI)
			MeshFactory.box(f,Vector3(1.28,.13,.36),Vector3(0,.065,-2.06),foundation)
		else:
			MeshFactory.box(f,Vector3(.16,h-.7,.15),Vector3(0,h*.5+.18,-2.0),timber)
	var slope:=atan2(rise,1.99)
	var roof_width:=sqrt(rise*rise+1.99*1.99)+.12
	for side in [-1,1]:
		var roof:=MeshFactory.pivot(n,Vector3(side*.99,h+rise*.50,0))
		roof.rotation.z=-side*slope
		MeshFactory.box(roof,Vector3(roof_width,.14,4.24),Vector3.ZERO,tile).name="WeatheredTileRoof"
		# Actual roof edges and trim, no evenly spaced huge stripe blocks.
		for z in [-2.10,2.10]:
			MeshFactory.box(roof,Vector3(roof_width+.05,.16,.12),Vector3(0,0,z),timber)
		MeshFactory.box(roof,Vector3(.16,.18,4.22),Vector3(side*(roof_width*.5-.07),-.01,0),timber)
	# Two closed triangular gables with roof-aligned timber rafters.
	for z in [-1.85,1.85]:
		var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
		var normal:=Vector3(0,0,signf(z))
		ExpeditionScenery.polygon(st,PackedVector3Array([Vector3(-1.85,h,z),Vector3(1.85,h,z),Vector3(0,h+rise,z)]),normal,Color.WHITE,PackedVector2Array([Vector2(0,1),Vector2(1,1),Vector2(.5,0)]))
		st.generate_tangents()
		MeshFactory.instance(n,st.commit(),plaster).name="ClosedGable"
		MeshFactory.box(n,Vector3(.11,rise,.14),Vector3(0,h+rise*.5,z),timber)
		var roofbeam:=sqrt(1.85*1.85+rise*rise)
		for side in [-1,1]:
			MeshFactory.box(n,Vector3(.12,roofbeam,.14),Vector3(side*.925,h+rise*.50,z),timber,Vector3(0,0,side*(PI/2-slope)))
	MeshFactory.cylinder(n,.10,.10,4.19,Vector3(0,h+rise+.045,0),tile,Vector3(PI/2,0,0))
	# Thick, weathered masonry chimney and actual cap aperture.
	var chimney:=MeshFactory.pivot(n,Vector3(1.10,h+rise*.62,.80))
	MeshFactory.box(chimney,Vector3(.49,1.05,.51),Vector3(0,.46,0),foundation)
	MeshFactory.box(chimney,Vector3(.62,.14,.64),Vector3(0,1.0,0),foundation)
	MeshFactory.box(chimney,Vector3(.34,.035,.35),Vector3(0,1.075,0),MeshFactory.material(Color("#242321"),.96))

func house_window(parent:Node3D,p:Vector3,timber:StandardMaterial3D,foundation:StandardMaterial3D,glass:StandardMaterial3D)->void:
	var frame:=MeshFactory.pivot(parent,p)
	MeshFactory.box(frame,Vector3(.70,.98,.12),Vector3.ZERO,timber)
	MeshFactory.box(frame,Vector3(.52,.79,.035),Vector3(0,0,-.074),glass)
	for x in [-.12,.12]:
		MeshFactory.box(frame,Vector3(.045,.80,.045),Vector3(x,0,-.103),timber)
	for y in [-.22,.22]:
		MeshFactory.box(frame,Vector3(.54,.045,.045),Vector3(0,y,-.103),timber)
	MeshFactory.box(frame,Vector3(.85,.105,.27),Vector3(0,-.49,-.10),foundation)
	for side in [-1,1]:
		var shutter:=MeshFactory.pivot(frame,Vector3(side*.38,0,-.07))
		shutter.rotation.y=side*.16
		MeshFactory.box(shutter,Vector3(.24,.86,.06),Vector3(side*.11,0,0),timber)
		for y in [-.27,.25]:
			MeshFactory.box(shutter,Vector3(.26,.06,.025),Vector3(side*.11,y,-.04),timber)
	# A shadowed stone sill/arched top makes the opening read as masonry.
	MeshFactory.box(frame,Vector3(.82,.14,.18),Vector3(0,.53,-.01),foundation)

func street_lamp(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(1.48,0,1.35))
	MeshFactory.cylinder(n,.13,.26,.23,Vector3(0,.115,0),stone_mat)
	MeshFactory.cylinder(n,.055,.095,2.1,Vector3(0,1.2,0),wood_mat)
	var iron:=MeshFactory.material(Color("#64616d"),.65,.45,steel_tex)
	MeshFactory.box(n,Vector3(.32,.08,.32),Vector3(0,2.23,0),iron)
	for x in [-.12,.12]:
		for z in [-.12,.12]:
			MeshFactory.cylinder(n,.019,.019,.38,Vector3(x,2.42,z),iron)
	MeshFactory.sphere(n,.12,Vector3(0,2.43,0),MeshFactory.glow(Color("#f4ad5f"),1.0),Vector3(.85,1.3,.85))
	MeshFactory.cylinder(n,0,.26,.19,Vector3(0,2.72,0),iron)
	var lamp:=OmniLight3D.new()
	lamp.light_color=Color("#ffbc74")
	lamp.omni_range=7.5
	lamp.light_energy=.45
	lamp.position=Vector3(0,2.43,0)
	n.add_child(lamp);town_lamps.append(lamp)

func market_stall(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,1.4))
	ExpeditionScannedProps.spawn(n,"barrel",Vector3(-1.22,0,.25),Vector3(.63,.75,.63),.18)
	ExpeditionScannedProps.spawn(n,"crate",Vector3(1.17,0,.23),Vector3(.72,.36,.48),-.16)
	var canvas:=MeshFactory.material(Color("#a65849"),.95)
	var canvas_light:=MeshFactory.material(Color("#dfc59a"),.95)
	for x in [-.85,.85]:
		for z in [-.45,.45]:
			MeshFactory.cylinder(n,.045,.055,2.35,Vector3(x,1.175,z),wood_mat)
	MeshFactory.box(n,Vector3(1.8,.14,.95),Vector3(0,.91,0),wood_mat)
	# Striped fabric canopy, not a blocking wall.
	for i in range(7):
		MeshFactory.box(n,Vector3(.265,.055,1.18),Vector3(-.78+i*.26,2.3,0),canvas if i%2==0 else canvas_light,Vector3(.12,0,0))
	for x in [-.52,0,.52]:
		MeshFactory.cylinder(n,.14,.10,.15,Vector3(x,1.06,0),stone_mat)
		MeshFactory.sphere(n,.09,Vector3(x,1.17,0),MeshFactory.material(Color("#b19d58")),Vector3(1,.74,1))

func workshop(c:Vector2i,forge:bool)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,1.35))
	ExpeditionScannedProps.spawn(n,"crate",Vector3(.96,0,.15),Vector3(.73,.38,.50),.15)
	if forge:
		ExpeditionScannedProps.spawn(n,"firepit",Vector3(-1.0,0,.35),Vector3(.94,.27,.94),.25)
	else:
		ExpeditionScannedProps.spawn(n,"barrel",Vector3(-1.0,0,.35),Vector3(.54,.65,.54),.25)
	var iron:=MeshFactory.material(Color("#747b82"),.51,.64,steel_tex)
	for side in [-1,1]:
		MeshFactory.box(n,Vector3(.17,.85,.67),Vector3(side*.46,.43,0),wood_mat)
	MeshFactory.box(n,Vector3(1.30,.16,.78),Vector3(0,.92,0),wood_mat)
	if forge:
		MeshFactory.box(n,Vector3(.40,.16,.28),Vector3(0,1.08,0),iron)
		MeshFactory.box(n,Vector3(.78,.12,.30),Vector3(0,1.20,0),iron)
		MeshFactory.cylinder(n,0,.13,.24,Vector3(.48,1.21,0),iron,Vector3(0,0,-PI/2))
		MeshFactory.box(n,Vector3(.68,.35,.60),Vector3(.0,.18,.03),stone_mat)
	else:
		for i in range(4):
			var color:Color=[Color("#95b48b"),Color("#c79d62"),Color("#819bbd"),Color("#b28aab")][i]
			MeshFactory.sphere(n,.10,Vector3(-.44+i*.27,1.10,0),MeshFactory.glow(color,.38),Vector3(.82,1.1,.82))
			MeshFactory.cylinder(n,.03,.045,.10,Vector3(-.44+i*.27,1.23,0),bronze_mat)
		MeshFactory.cylinder(n,.18,.13,.14,Vector3(.38,1.07,.23),stone_mat)
		MeshFactory.cylinder(n,.035,.045,.3,Vector3(.36,1.23,.23),wood_mat,Vector3(.35,0,.3))

func dark_window()->StandardMaterial3D:
	return MeshFactory.glow(Color("#b39b67"),0.20)

func fountain(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	ExpeditionScenery.contact(self,self,n.position,1.75,1.0)
	ExpeditionScenery.fountain(n,stone_mat)

func tree(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.solid_box(n,Vector3(.72,4.0,.72),Vector3(0,2.0,0),wood_mat).get_child(0).hide()
	ExpeditionScenery.contact(self,self,n.position,1.13,.91)
	ExpeditionScenery.tree(n,4.0+fmod(float(c.x*c.y)*.17,1.2),wood_mat,c.x*139+c.y*47)
	if (c.x+c.y)%3==0:
		ExpeditionScannedProps.spawn(n,"stump",Vector3(1.04,0,.92),Vector3(.85,.46,.82),float(c.x))
	else:
		ExpeditionScannedProps.spawn(n,"boulder",Vector3(1.04,0,.92),Vector3(.72,.40,.65),float(c.y))

func craft_stall(c:Vector2i,kind:String)->void:
	# All craft displays are offset inside the role's own square and are
	# decorative; no new solid cells or interaction targets.
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(1.12,0,1.03))
	var work_top:=MeshFactory.material(Color("#c4a582"),.90,0,timber_tex)
	for x in [-.47,.47]:
		for z in [-.25,.25]:
			MeshFactory.cylinder(n,.043,.060,.78,Vector3(x,.39,z),wood_mat)
	MeshFactory.box(n,Vector3(1.20,.12,.70),Vector3(0,.82,0),work_top)
	var iron:=MeshFactory.material(Color("#8f9494"),.44,.68,steel_tex)
	match kind:
		"leatherworker":
			var leather:=MeshFactory.material(Color("#9c7757"),.83,0,preload("res://assets/material-leather-v1.webp"))
			MeshFactory.box(n,Vector3(.56,.035,.42),Vector3(.15,.901,.02),leather)
			for i in range(3):
				MeshFactory.cylinder(n,.07,.07,.30,Vector3(-.34,.92,-.17+i*.16),leather,Vector3(0,0,PI/2))
			MeshFactory.cylinder(n,.018,.02,.28,Vector3(.31,.91,-.20),iron,Vector3(PI/2,0,0))
		"woodworker":
			for i in range(4):
				MeshFactory.cylinder(n,.073,.085,.65,Vector3(0,.91,-.23+i*.15),wood_mat,Vector3(0,0,PI/2))
			MeshFactory.box(n,Vector3(.34,.045,.10),Vector3(.06,1.03,.04),iron)
			MeshFactory.cylinder(n,.036,.04,.16,Vector3(.31,1.03,.04),wood_mat,Vector3(0,0,PI/2))
		"jeweler":
			MeshFactory.box(n,Vector3(.53,.04,.38),Vector3(0,.90,0),MeshFactory.material(Color("#573d59"),.92))
			for i in range(4):
				var color:Color=[Color("#77c3c6"),Color("#c390d1"),Color("#c78d60"),Color("#9fc494")][i]
				MeshFactory.rugged_rock(n,.055,Vector3(-.19+i*.13,.955,-.04),MeshFactory.material(color,.23,.22),Vector3(1.3,1.0,.81),i+93)
			MeshFactory.cylinder(n,.09,.11,.08,Vector3(.42,.93,.01),bronze_mat)
		"cook":
			var pot:=MeshFactory.material(Color("#41464a"),.62,.45)
			ExpeditionScenery.circular_loft(n,[Vector2(.16,.88),Vector2(.27,.96),Vector2(.28,1.10),Vector2(.23,1.16),Vector2(.20,1.16),Vector2(.19,.97)],pot,"Cookware")
			MeshFactory.cylinder(n,.195,.195,.03,Vector3(0,1.025,0),MeshFactory.material(Color("#a17543"),.61))
			MeshFactory.cylinder(n,.025,.030,.38,Vector3(.15,1.18,.06),wood_mat,Vector3(0,0,.62))
			for i in range(3):
				MeshFactory.rugged_rock(n,.075,Vector3(-.40+i*.15,.93,.22),MeshFactory.material(Color("#8a9d57"),.88),Vector3(1.2,.7,1),i+39)
	MeshFactory.merge_visuals(n)

func npc(c:Vector2i,id:String,caption:String,tint:Color,drift:Vector3)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	var rig:=MeshFactory.humanoid(n,"npc:"+id,tint,steel_tex)
	var body:=MeshFactory.solid_box(n,Vector3(0.64,1.75,0.60),Vector3(0,0.875,0),wood_mat)
	(body.get_child(0) as MeshInstance3D).hide()
	var lbl:=marker(n,caption)
	var entry:Dictionary={"id":id,"pos":n.position,"title":caption}
	interactables.append(entry)
	var record:Dictionary={"node":n,"parts":rig,"home":n.position,"drift":drift,"entry":entry,"label":lbl,"title":caption,"provoked":false,"timer":0.0,"cooldown":0.0}
	villagers.append(record)
	npcs[id]=record

func guild_board(c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	var dark:=MeshFactory.material(Color("#78604a"),.85,0,timber_tex)
	var parchment:=MeshFactory.material(Color("#dac299"),.91)
	for x in [-.82,.82]:
		MeshFactory.solid_box(n,Vector3(.14,2.18,.16),Vector3(x,1.09,.12),dark)
		MeshFactory.box(n,Vector3(.22,.15,.25),Vector3(x,.08,.12),bronze_mat)
	MeshFactory.solid_box(n,Vector3(1.7,1.12,.14),Vector3(0,1.36,.1),dark)
	for x in [-.48,0.0,.48]:
		MeshFactory.box(n,Vector3(.37,.68,.018),Vector3(x,1.34,.011),parchment,Vector3(0,0,x*.09))
		for y in range(5):
			MeshFactory.box(n,Vector3(.26-float(y%3)*.035,.014,.013),Vector3(x,1.54-y*.09,-.006),dark)
		MeshFactory.sphere(n,.026,Vector3(x,1.67,-.016),bronze_mat)
	for sign in [-1,1]:
		MeshFactory.box(n,Vector3(1.98,.11,.44),Vector3(0,2.01,.12+sign*.16),roof_mat,Vector3(sign*.42,0,0))
	marker(n,"Доска гильдий · задания",2.4)
	interactables.append({"id":"guild_board","pos":n.position,"title":"Доска гильдий · новые поручения"})
	grid.set_point_solid(c,true)

func service(c:Vector2i,id:String,label:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.box(n,Vector3(0.22,2.0,0.22),Vector3(0,1,0),wood_mat)
	MeshFactory.box(n,Vector3(1.1,0.55,0.13),Vector3(0,1.62,0),bronze_mat)
	marker(n,label,2.2)
	interactables.append({"id":id,"pos":n.position,"title":label})

func gather(c:Vector2i,id:String,_is_herb:bool)->void:
	add_resource(id,cell_position(c))

func add_resource(id:String,pos:Vector3)->void:
	var kind:=ExpeditionResources.kind(id)
	var n:=MeshFactory.pivot(self,pos)
	gather_models[id]=MeshFactory.resource_model(n,kind,stone_mat,wood_mat)
	var caption:String=ExpeditionResources.KINDS[kind].name
	marker(n,caption,1.1)
	interactables.append({"id":id,"pos":n.position,"title":caption})

func sync_resources(s:ExpeditionState)->void:
	for id in gather_models:
		gather_models[id].visible=s.resource_remaining(id)==0

func open_city()->void:
	if gate_opened:
		return
	gate_opened=true
	grid.set_point_solid(CITY_GATE,false)
	city_barrier.set_deferred("disabled",true)
	ExpeditionGateArt.open_pair(gate_leaves)

func sync_world(s:ExpeditionState)->void:
	sync_resources(s)
	if s.city_unlocked():
		open_city()

func environment_outside()->void:
	var env:=Environment.new()
	env.sky=ExpeditionAtmosphere.photo_sky()
	env.background_mode=Environment.BG_SKY
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#c1cbd2")
	env.ambient_light_energy=0.48
	env.fog_enabled=true
	env.fog_light_color=Color("#a2adb0")
	env.fog_density=0.0040
	ExpeditionAtmosphere.grade(env)
	town_environment=env
	var we:=WorldEnvironment.new()
	we.environment=env
	add_child(we)
	daylight=DirectionalLight3D.new()
	daylight.rotation_degrees=Vector3(-52,-36,0)
	daylight.light_color=Color("#ffead0")
	daylight.light_energy=1.2
	daylight.shadow_enabled=true
	daylight.directional_shadow_max_distance=72.0
	daylight.directional_shadow_blend_splits=true
	daylight.shadow_bias=.06
	daylight.shadow_normal_bias=.22
	add_child(daylight)

func apply_daylight(minutes:int)->void:
	var minute:=minutes%1440
	if minute==town_minute or not is_instance_valid(daylight):return
	town_minute=minute
	var hour:=float(minute)/60.0
	var sun:=maxf(0.0,sin((hour-6.0)*PI/12.0))
	ExpeditionAtmosphere.exterior(town_environment,daylight,minute)
	for window in house_windows:
		window.emission_energy_multiplier=.035+.49*(1.0-sun)
	for lamp in town_lamps:
		lamp.light_energy=.15+1.35*(1.0-sun)

func _process(delta:float)->void:
	elapsed_world+=delta
