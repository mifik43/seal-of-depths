class_name ExpeditionLegionFort
extends ExpeditionWilds

## Four physically connected spaces built as a fortified assault route. The
## scenario rules never rely on a painted gate or an invisible cover marker.
const FORT_SIZE:=Vector2i(23,21)
const ARRIVAL_FORT:=ExpeditionLegionEncounter.ARRIVAL
const MOB_CELLS:={"legion_raider_1":Vector2i(4,10),"legion_raider_2":Vector2i(8,10),"legion_raider_3":Vector2i(13,10),"legion_raider_4":Vector2i(18,9),"legion_raider_5":Vector2i(19,12),"legion_commander":Vector2i(16,3)}
var fort_gates:Dictionary={}
var bell_labels:Dictionary={}
var platform_models:Dictionary={}
var reward_model:Node3D
var reward_shape:CollisionShape3D
var hazard_root:Node3D
var hazard_signature:String=""
var objective_label:Label3D
var banner_mat:StandardMaterial3D
var gilded_mat:StandardMaterial3D

func is_open(c:Vector2i)->bool:
	return ExpeditionLegionEncounter.walkable(c)

func solid_architecture(c:Vector2i)->bool:
	# Structural walls are modelled by the masonry helper, cover pillars
	# receive their own ruined-stone geometry and actual collision.
	return grid.region.has_point(c) and not is_open(c) and not c in ExpeditionLegionEncounter.COVER

func ground_height(_pos:Vector3)->float:return 0.0

func terrain_height(_x:float,_z:float)->float:return 0.0

func build()->void:
	wall_mat=MeshFactory.material(Color("#747d82"),.92,0,stone_tex,Vector3(1.05,1.3,1))
	stone_mat=MeshFactory.material(Color("#8e9694"),.90,0,paving_tex)
	wood_mat=MeshFactory.material(Color("#806549"),.90,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#6d7375"),.52,.62,steel_tex)
	gilded_mat=MeshFactory.material(Color("#aa8c59"),.50,.65,steel_tex)
	banner_mat=MeshFactory.material(Color("#694034"),.94,0,preload("res://assets/material-cloth-v1.webp"))
	dark_mat=MeshFactory.material(Color("#282f33"),.87)
	magic_mat=MeshFactory.glow(Color("#dcaa6a"),.85)
	grid.region=Rect2i(Vector2i.ZERO,FORT_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	var center:=cell_position(Vector2i(11,10))
	var floor_mat:=MeshFactory.material(Color("#7b817a"),.96,0,paving_tex,Vector3(23,21,1))
	MeshFactory.solid_box(self,Vector3(92,.42,84),center+Vector3(0,-.21,0),floor_mat)
	# Entry, assault hall and command hall have vaulted ceilings; defense yard
	# is open to a visible evening sky. The roof remains real collision.
	for rect in [ExpeditionLegionEncounter.ENTRY,ExpeditionLegionEncounter.ASSAULT,ExpeditionLegionEncounter.COMMAND]:
		var z:float=(float(rect.position.y)+float(rect.size.y-1)*.5)*CELL
		var x:float=(float(rect.position.x)+float(rect.size.x-1)*.5)*CELL
		MeshFactory.solid_box(self,Vector3(rect.size.x*CELL,.35,rect.size.y*CELL),Vector3(x,4.76,z),wall_mat)
	for y in range(FORT_SIZE.y):
		for x in range(FORT_SIZE.x):
			var cell:=Vector2i(x,y)
			if not is_open(cell):
				grid.set_point_solid(cell,true)
				if cell in ExpeditionLegionEncounter.COVER:continue
				for d in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
					if is_open(cell+d):
						MeshFactory.solid_box(self,Vector3(CELL,4.56,CELL),cell_position(cell)+Vector3(0,2.28,0),wall_mat)
						break
	ExpeditionScenery.masonry(self,stone_mat,4.56)
	ExpeditionScenery.floor_relief(self,floor_mat)
	# Independent gate leaves/colliders for every lane across the wide doors.
	for gate_index in ExpeditionLegionEncounter.GATES:
		fort_gates[gate_index]=[]
		for cell in ExpeditionLegionEncounter.GATES[gate_index]:
			build_gate_lane(gate_index,cell,gate_index==2)
	# Covered approach and arena support both create actual grid/rigid-body cover.
	for cell in ExpeditionLegionEncounter.COVER:build_cover(cell)
	# Architecture tells the story without opaque text labels: broken standards,
	# stepped stone ribs, weapon stands and the marshal's raised seat.
	for c in [Vector2i(2,16),Vector2i(8,16),Vector2i(2,9),Vector2i(10,9),Vector2i(12,9),Vector2i(20,9),Vector2i(12,2),Vector2i(20,4)]:
		banner(c,PI/2 if c.x in [2,12] else -PI/2)
	for c in [Vector2i(2,11),Vector2i(10,12),Vector2i(12,12),Vector2i(20,12),Vector2i(12,5),Vector2i(20,5)]:
		armour_rack(c)
	for c in [Vector2i(2,18),Vector2i(8,18),Vector2i(3,8),Vector2i(9,8),Vector2i(13,8),Vector2i(19,8),Vector2i(13,6),Vector2i(19,6)]:
		brazier(c)
	for c in [Vector2i(4,8),Vector2i(8,8),Vector2i(13,1),Vector2i(19,1)]:
		stone_rib(c)
	build_dais(Vector2i(16,1))
	build_board(Vector2i(7,18))
	add_npc(Vector2i(3,17),"fort_guide",Color("#817a6e"),"Тавир · хранитель пролома")
	fort_service(Vector2i(2,17),"exit_legion_fort","Выйти из крепости")
	fort_service(Vector2i(3,19),"camp","Укрытие · отдых")
	for gate_index in ExpeditionLegionEncounter.BELLS:build_bell(gate_index,ExpeditionLegionEncounter.BELLS[gate_index])
	build_platform("shield",ExpeditionLegionEncounter.PLATFORMS.shield,Color("#74b5cb"))
	build_platform("medic",ExpeditionLegionEncounter.PLATFORMS.medic,Color("#88bc80"))
	build_reward(ExpeditionLegionEncounter.REWARD_CELL)
	hazard_root=MeshFactory.pivot(self)
	hazard_root.name="CommanderTelegraphs"
	add_environment()
	for child in get_children():
		if child is WorldEnvironment:
			var env:Environment=child.environment
			env.background_mode=Environment.BG_SKY
			env.sky=ExpeditionAtmosphere.photo_sky()
			env.ambient_light_color=Color("#b8c5ce")
			env.ambient_light_energy=.46
			env.fog_light_color=Color("#333b3d")
			env.fog_density=.009
	var sky_light:=DirectionalLight3D.new()
	sky_light.rotation_degrees=Vector3(-53,-32,0)
	sky_light.light_color=Color("#e6bc94")
	sky_light.light_energy=.45
	sky_light.shadow_enabled=true
	sky_light.directional_shadow_max_distance=58
	add_child(sky_light)
	sync_encounter(ExpeditionLegionEncounter.new(),false)

func build_gate_lane(index:int,c:Vector2i,sideways:bool)->void:
	add_arch(c,sideways)
	var body:=StaticBody3D.new()
	body.name="FortGate_%d_%d_%d"%[index,c.x,c.y]
	body.position=cell_position(c)
	if sideways:body.rotation.y=PI/2
	add_child(body)
	var shape:=CollisionShape3D.new()
	var box:=BoxShape3D.new();box.size=Vector3(3.90,3.8,.47)
	shape.shape=box;shape.position.y=1.9;body.add_child(shape)
	var leaves:=ExpeditionGateArt.build_pair(body,3.86,3.6,bronze_mat,wood_mat,index==3)
	var label:=marker(body,"Ворота крепости",3.9)
	fort_gates[index].append({"cell":c,"body":body,"shape":shape,"leaves":leaves,"label":label,"open":false,"motion":null})
	grid.set_point_solid(c,true)

func build_cover(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c))
	root.name="TacticalStoneCover_%d_%d"%[c.x,c.y]
	# Battered square plinth + short thick tower: provides actual ray cover
	# and the AStar cell is solid, not just a decorative transparent model.
	var body:=MeshFactory.solid_box(root,Vector3(3.30,2.50,3.30),Vector3(0,1.25,0),wall_mat)
	body.get_child(0).hide()
	MeshFactory.box(root,Vector3(3.33,.24,3.33),Vector3(0,.12,0),stone_mat)
	for y in range(5):
		for side in range(4):
			var door:=MeshFactory.pivot(root,Vector3(0,.32+y*.46,0))
			door.rotation.y=side*PI/2.0
			for i in range(3):
				var xx:float=-1.05+i*1.05+(0.10 if y%2==1 else 0.0)
				var dims:=Vector3(.98,.42,.18)
				MeshFactory.box(door,dims,Vector3(xx,0,1.57),wall_mat)
	MeshFactory.box(root,Vector3(3.35,.20,3.35),Vector3(0,2.41,0),stone_mat)
	for i in range(4):
		var a:=TAU*float(i)/4.0
		MeshFactory.box(root,Vector3(.64,.42,.64),Vector3(cos(a+PI/4)*1.65,2.60,sin(a+PI/4)*1.65),stone_mat)
	MeshFactory.merge_visuals(root)

func fort_service(c:Vector2i,id:String,caption:String)->void:
	var node:=MeshFactory.pivot(self,cell_position(c))
	MeshFactory.cylinder(node,.38,.50,.17,Vector3(0,.085,0),stone_mat)
	MeshFactory.cylinder(node,.18,.26,.7,Vector3(0,.45,0),bronze_mat)
	MeshFactory.sphere(node,.14,Vector3(0,.90,0),magic_mat)
	marker(node,caption,1.65)
	interactables.append({"id":id,"pos":node.position,"title":caption})

func build_bell(index:int,c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c))
	root.name="RallyBell_"+str(index)
	for x in [-.54,.54]:
		MeshFactory.box(root,Vector3(.15,1.8,.15),Vector3(x,.9,0),wood_mat)
	MeshFactory.box(root,Vector3(1.3,.19,.28),Vector3(0,1.78,0),wood_mat)
	ExpeditionScenery.circular_loft(root,[Vector2(.36,.78),Vector2(.35,.84),Vector2(.24,.93),Vector2(.19,1.10),Vector2(.14,1.24),Vector2(.065,1.28)],gilded_mat,"CastSignalBell")
	MeshFactory.cylinder(root,.037,.039,.30,Vector3(0,.82,0),bronze_mat)
	MeshFactory.sphere(root,.078,Vector3(0,.67,0),bronze_mat)
	MeshFactory.cylinder(root,.03,.03,.62,Vector3(0,1.48,0),bronze_mat)
	MeshFactory.box(root,Vector3(.06,.68,.08),Vector3(.23,.48,-.10),wood_mat,Vector3(.13,0,.26))
	var caption:=marker(root,"Сигнальный колокол",2.3)
	var entry:Dictionary={"id":"fort_bell:"+str(index),"pos":root.position,"title":"Колокол · "+ExpeditionLegionEncounter.TITLES[index]}
	interactables.append(entry)
	bell_labels[index]={"label":caption,"entry":entry}

func build_platform(id:String,c:Vector2i,tint:Color)->void:
	var root:=MeshFactory.pivot(self,cell_position(c))
	root.name="FortPlatform_"+id
	# Floor-level platform lies below the foot clearance: no hidden obstacle.
	MeshFactory.cylinder(root,1.32,1.45,.09,Vector3(0,.045,0),stone_mat)
	MeshFactory.cylinder(root,1.14,1.22,.04,Vector3(0,.11,0),bronze_mat)
	var glow:=MeshFactory.glow(tint,.8)
	var rune:=MeshFactory.pivot(root)
	for i in range(12):
		var a:=TAU*float(i)/12.0
		MeshFactory.box(rune,Vector3(.10,.022,.18),Vector3(cos(a)*.95,.145,sin(a)*.95),glow,Vector3(0,-a,0))
	if id=="shield":
		# Shield outline inlaid in stone.
		MeshFactory.box(rune,Vector3(.065,.022,.66),Vector3(0,.15,0),glow)
		for side in [-1,1]:
			MeshFactory.box(rune,Vector3(.065,.022,.40),Vector3(side*.20,.15,-.14),glow,Vector3(0,-side*.65,0))
			MeshFactory.box(rune,Vector3(.065,.022,.40),Vector3(side*.20,.15,.18),glow,Vector3(0,side*.65,0))
	else:
		MeshFactory.box(rune,Vector3(.18,.022,.72),Vector3(0,.15,0),glow)
		MeshFactory.box(rune,Vector3(.72,.022,.18),Vector3(0,.15,0),glow)
	var caption:=marker(root,"Печать щита" if id=="shield" else "Запас лекаря",1.35)
	var entry:Dictionary={"id":"fort_platform:"+id,"pos":root.position,"title":caption.text}
	interactables.append(entry)
	platform_models[id]={"rune":rune,"label":caption,"entry":entry}

func build_reward(c:Vector2i)->void:
	reward_model=MeshFactory.pivot(self,cell_position(c))
	reward_model.name="LegionSpoils"
	var body:=MeshFactory.solid_box(reward_model,Vector3(1.25,.78,.85),Vector3(0,.39,0),wood_mat)
	body.get_child(0).hide()
	reward_shape=body.get_child(1) as CollisionShape3D
	ExpeditionChestModel.build(reward_model,wood_mat,gilded_mat,false,false,false)
	marker(reward_model,"Печать победителей",1.84)
	interactables.append({"id":"fort_reward","pos":reward_model.position,"title":"Награда крепости"})

func build_board(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,.7))
	var parchment:=MeshFactory.material(Color("#baa57a"),.94)
	for x in [-.83,.83]:
		MeshFactory.box(root,Vector3(.14,1.95,.14),Vector3(x,.975,0),wood_mat)
	MeshFactory.box(root,Vector3(1.8,1.1,.10),Vector3(0,1.37,.06),wood_mat)
	for i in range(3):
		MeshFactory.box(root,Vector3(.43,.75,.03),Vector3(-.57+i*.57,1.36,-.012),parchment)
		for line in range(5):
			MeshFactory.box(root,Vector3(.29,.012,.01),Vector3(-.57+i*.57,1.6-line*.12,-.033),dark_mat)
	objective_label=marker(root,"Штурм · оборона · маршал",2.2)

func banner(c:Vector2i,yaw:float)->void:
	var root:=MeshFactory.pivot(self,cell_position(c))
	root.rotation.y=yaw
	# Bolt to the wall's inner edge, leaving the full lane available.
	var top:=Vector3(0,3.68,-1.69)
	MeshFactory.cylinder(root,.05,.06,1.62,top,gilded_mat,Vector3(0,0,PI/2))
	for side in [-1,1]:
		MeshFactory.sphere(root,.085,top+Vector3(side*.83,0,0),gilded_mat)
	# Actual polygon cloth with irregular torn edge and broad embossed symbol.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var pts:=PackedVector3Array([Vector3(-.66,3.64,-1.64),Vector3(.66,3.64,-1.64),Vector3(.55,2.03,-1.62),Vector3(.22,2.24,-1.51),Vector3(-.10,1.99,-1.58),Vector3(-.37,2.15,-1.52),Vector3(-.64,1.96,-1.61)])
	ExpeditionScenery.polygon(st,pts,Vector3.BACK,Color.WHITE)
	ExpeditionScenery.mesh_material(banner_mat,root,st,"TornLegionStandard")
	for side in [-1,1]:
		MeshFactory.box(root,Vector3(.065,.84,.025),Vector3(side*.30,3.05,-1.59),gilded_mat,Vector3(0,0,-side*.41))
	MeshFactory.box(root,Vector3(.10,.64,.027),Vector3(0,2.89,-1.57),gilded_mat)

func armour_rack(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(1.25 if c.x in [10,20] else -1.25,0,0))
	root.rotation.y=PI/2
	MeshFactory.box(root,Vector3(1.15,.12,.58),Vector3(0,.12,0),wood_mat)
	for x in [-.45,.45]:MeshFactory.box(root,Vector3(.12,1.32,.16),Vector3(x,.66,0),wood_mat)
	MeshFactory.box(root,Vector3(1.18,.13,.22),Vector3(0,1.23,.04),wood_mat)
	for i in range(3):
		var x:float=-.34+i*.34
		MeshFactory.cylinder(root,.033,.039,1.55,Vector3(x,.82,-.06),wood_mat,Vector3(.10,0,.11*i-.1))
		MeshFactory.box(root,Vector3(.15,.26,.047),Vector3(x,1.63,-.16),bronze_mat,Vector3(0,0,.11*i-.1))
	MeshFactory.cylinder(root,.29,.29,.075,Vector3(.12,.72,.28),bronze_mat,Vector3(PI/2,0,0))

func brazier(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,-1.25 if c.y in [1,8] else 1.25))
	for a in [0.0,TAU/3,TAU*2/3]:
		MeshFactory.cylinder(root,.05,.07,.82,Vector3(cos(a)*.33,.4,sin(a)*.33),bronze_mat,Vector3(sin(a)*.17,0,-cos(a)*.17))
	ExpeditionScenery.circular_loft(root,[Vector2(.25,.68),Vector2(.42,.85),Vector2(.48,.98),Vector2(.42,1.03),Vector2(.35,.94),Vector2(.21,.76)],bronze_mat,"IronBrazier")
	var ember:=MeshFactory.glow(Color("#d97943"),1.1)
	for i in range(6):
		var a:=TAU*float(i)/6.0
		MeshFactory.sphere(root,.11,Vector3(cos(a)*.18,.96,sin(a)*.18),ember)
	MeshFactory.cylinder(root,0,.20,.43,Vector3(0,1.17,0),ember)
	var light:=OmniLight3D.new()
	light.light_color=Color("#e99958");light.light_energy=2.2;light.omni_range=7.8
	light.position.y=1.18;root.add_child(light)
	torch_lights.append(light)

func stone_rib(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,-1.58))
	MeshFactory.box(root,Vector3(.72,.26,.67),Vector3(0,.13,0),stone_mat)
	MeshFactory.box(root,Vector3(.51,3.84,.49),Vector3(0,2.18,0),wall_mat)
	for side in [-1,1]:MeshFactory.box(root,Vector3(.09,3.60,.55),Vector3(side*.20,2.18,0),stone_mat)
	MeshFactory.box(root,Vector3(.89,.34,.77),Vector3(0,4.12,0),stone_mat)

func build_dais(c:Vector2i)->void:
	var root:=MeshFactory.pivot(self,cell_position(c)+Vector3(0,0,-1.2))
	MeshFactory.box(root,Vector3(2.4,.15,1.45),Vector3(0,.075,0),stone_mat)
	MeshFactory.box(root,Vector3(1.65,.42,.86),Vector3(0,.36,-.16),stone_mat)
	MeshFactory.box(root,Vector3(1.4,1.5,.20),Vector3(0,1.28,-.48),wall_mat)
	for side in [-1,1]:
		MeshFactory.box(root,Vector3(.17,.70,.85),Vector3(side*.72,.69,-.10),bronze_mat)
	MeshFactory.box(root,Vector3(1.10,.10,.045),Vector3(0,1.10,-.34),gilded_mat,Vector3(0,0,.28))
	MeshFactory.box(root,Vector3(1.10,.10,.045),Vector3(0,1.10,-.33),gilded_mat,Vector3(0,0,-.28))

func sync_encounter(run:ExpeditionLegionEncounter,animated:bool=true)->void:
	for index in fort_gates:
		var opened:=run.gate_open(index)
		for gate_lane in fort_gates[index]:
			if gate_lane.open==opened:continue
			gate_lane.open=opened
			grid.set_point_solid(gate_lane.cell,not opened)
			gate_lane.shape.set_deferred("disabled",opened)
			if gate_lane.motion!=null and gate_lane.motion.is_valid():gate_lane.motion.kill()
			gate_lane.motion=null
			if animated:
				var motion:Tween=gate_lane.body.create_tween().set_parallel(true)
				gate_lane.motion=motion
				for i in range(gate_lane.leaves.size()):
					var angle:float=(PI*.5 if i==0 else -PI*.5) if opened else 0.0
					motion.tween_property(gate_lane.leaves[i],"rotation:y",angle,.62).set_trans(Tween.TRANS_CUBIC)
			else:
				for i in range(gate_lane.leaves.size()):
					gate_lane.leaves[i].rotation.y=(PI*.5 if i==0 else -PI*.5) if opened else 0.0
			gate_lane.label.text="Путь открыт" if opened else "Врата запечатаны"
	for index in bell_labels:
		var next:=run.can_begin(index,ExpeditionLegionEncounter.BELLS[index])
		var text:String="Начать · "+ExpeditionLegionEncounter.TITLES[index] if next else "Колокол · "+("этап завершён" if run.wave>index or (run.wave==index and run.phase=="cleared") else "ожидает приказа")
		bell_labels[index].label.text=text
		bell_labels[index].entry.title=text
	for id in platform_models:
		var active:=run.can_use_platform(id,ExpeditionLegionEncounter.PLATFORMS[id],99)
		var m:Dictionary=platform_models[id]
		m.rune.visible=active
		m.label.text=("Печать щита" if id=="shield" else "Запас лекаря")+(" · готово" if active else " · использовано" if run.used_platforms.has(id) else " · второй этап")
		m.entry.title=m.label.text
	if is_instance_valid(objective_label):
		objective_label.text="Крепость освобождена" if run.finished() else ("Подготовься у колокола" if run.wave==0 else "%s · %d/%d"%[ExpeditionLegionEncounter.TITLES[run.wave],run.defeated.size(),ExpeditionLegionEncounter.WAVES[run.wave].size()])
	if is_instance_valid(reward_model):
		reward_model.visible=run.finished() and run.reward.is_empty()
		if is_instance_valid(reward_shape):reward_shape.set_deferred("disabled",not reward_model.visible)
	sync_hazards(run)

func sync_hazards(run:ExpeditionLegionEncounter)->void:
	var signature:=str(run.pending)
	if hazard_signature==signature:return
	hazard_signature=signature
	for child in hazard_root.get_children():
		hazard_root.remove_child(child);child.queue_free()
	if run.pending.is_empty():return
	# Each marked cell is a real translucent ground warning. Movement out of
	# these exact cells is evaluated by the same pure rule in resolve_telegraph.
	var material:=MeshFactory.material(Color(1.0,.21,.08,.28),.72)
	material.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	material.emission_enabled=true
	material.emission=Color("#ed643a");material.emission_energy_multiplier=.45
	for cell in run.hazard_cells():
		var p:=cell_position(cell)
		MeshFactory.box(hazard_root,Vector3(3.86,.024,3.86),p+Vector3(0,.045,0),material)
		for x in [-1.76,1.76]:MeshFactory.box(hazard_root,Vector3(.065,.024,3.55),p+Vector3(x,.066,0),magic_mat)
		for z in [-1.76,1.76]:MeshFactory.box(hazard_root,Vector3(3.55,.024,.065),p+Vector3(0,.066,z),magic_mat)
