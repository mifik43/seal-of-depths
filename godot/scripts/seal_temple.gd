class_name ExpeditionSealTemple
extends ExpeditionWilds
## Original 3D puzzle dungeon: entrance, three separated rune chapels,
## a guarded sealed threshold and a circular encounter arena. Navigation
## and visible walls share one grid. No quest state is forged by geometry.
const TEMPLE_SIZE:=Vector2i(19,17)
const ARRIVAL_TEMPLE:=Vector2i(9,2)
const TEMPLE_GATE:=Vector2i(9,8)
const MOB_CELLS:={"temple_guard":Vector2i(4,6),"seal_keeper":Vector2i(9,12)}
const RUNE_CELLS:={"stone":Vector2i(3,5),"tide":Vector2i(15,5),"star":Vector2i(9,4)}
const ARENA_CENTER:=Vector2i(9,12)
const REWARD_CELL:=Vector2i(9,15)
const DOORS:=[Vector2i(6,5),Vector2i(12,5),TEMPLE_GATE]
const COLORS:={"stone":"#dfaf62","tide":"#75d9cf","star":"#ad98e9"}
var rune_models:Dictionary={}
var reward_lid:Node3D
var reward_loot:Node3D
var reward_root:Node3D
var telegraph:MeshInstance3D
var telegraph_mat:ShaderMaterial
var reward_light:OmniLight3D
var arena_ring:MeshInstance3D
var last_record:Dictionary={}

func is_open(c:Vector2i)->bool:
	return Rect2i(7,1,5,7).has_point(c) or Rect2i(1,3,5,5).has_point(c) or Rect2i(13,3,5,5).has_point(c) or Rect2i(3,9,13,7).has_point(c) or c in DOORS

func solid_architecture(c:Vector2i)->bool:
	return grid.region.has_point(c) and not is_open(c)

func ground_height(_pos:Vector3)->float:return 0.0

func terrain_height(_x:float,_z:float)->float:return 0.0

func build()->void:
	wall_mat=ExpeditionRealMaterials.material("wall",Color("#78918f"),Vector3(1.16,1.3,1))
	stone_mat=MeshFactory.material(Color("#78868c"),.91,0,paving_tex)
	bronze_mat=MeshFactory.material(Color("#bba26d"),.48,.67)
	wood_mat=MeshFactory.material(Color("#82684e"),.88,0,timber_tex)
	magic_mat=MeshFactory.glow(Color("#80bcb6"),.85)
	dark_mat=MeshFactory.material(Color("#43525a"),.93,0,stone_tex)
	grid.region=Rect2i(Vector2i.ZERO,TEMPLE_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	var center:=cell_position(Vector2i(9,8))
	var floor_mat:=ExpeditionRealMaterials.material("cobble",Color("#82949a"),Vector3(19,17,1))
	MeshFactory.solid_box(self,Vector3(76,.35,68),center+Vector3(0,-.175,0),floor_mat)
	MeshFactory.solid_box(self,Vector3(76,.42,68),center+Vector3(0,4.87,0),dark_mat)
	for y in range(TEMPLE_SIZE.y):
		for x in range(TEMPLE_SIZE.x):
			var c:=Vector2i(x,y)
			if not is_open(c):
				grid.set_point_solid(c,true)
				for d in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
					if is_open(c+d):
						MeshFactory.solid_box(self,Vector3(4,4.66,4),cell_position(c)+Vector3(0,2.33,0),wall_mat)
						break
	grid.set_point_solid(TEMPLE_GATE,true)
	ExpeditionScenery.masonry(self,wall_mat,4.66)
	ExpeditionScenery.floor_relief(self,floor_mat)
	add_arch(DOORS[0],true);add_arch(DOORS[1],true);add_arch(TEMPLE_GATE,false)
	build_seal_gate()
	for c in [Vector2i(7,1),Vector2i(11,2),Vector2i(7,4),Vector2i(11,7),Vector2i(1,4),Vector2i(5,6),Vector2i(13,4),Vector2i(17,6),Vector2i(3,10),Vector2i(15,10),Vector2i(3,14),Vector2i(15,14),Vector2i(6,15),Vector2i(12,15),Vector2i(9,15)]:
		add_torch(c,Vector3(0,2.1,0),c in [Vector2i(7,1),Vector2i(5,6),Vector2i(13,4),Vector2i(15,10),Vector2i(3,14)])
	add_environment()
	for child in get_children():
		if child is WorldEnvironment:
			var env:Environment=child.environment
			env.ambient_light_color=Color("#b2c2d1")
			env.ambient_light_energy=.42
			env.fog_light_color=Color("#252f42")
			env.fog_density=.0185
	add_npc(Vector2i(7,2),"temple_guide",Color("#837b98"),"Арина · хранительница надписей")
	# Guide remains in the announced entrance cell but not in the path's
	# centerline. The NPC body collider must never block the chapel route.
	var guide:Dictionary=npcs.temple_guide
	guide.node.position+=Vector3(-.96,0,.92)
	guide.home=guide.node.position;guide.entry.pos=guide.node.position
	build_service(Vector2i(9,1),"exit_seal_temple","Выход из Храма трёх печатей")
	build_service(Vector2i(10,2),"camp","Убежище у входа")
	for id in RUNE_CELLS:build_rune(id,RUNE_CELLS[id])
	# Carved supports at the walls emphasize the deep chapel silhouettes.
	for info in [[Vector2i(1,3),Vector3(-1.35,0,-1.34)],[Vector2i(5,7),Vector3(1.35,0,1.34)],[Vector2i(13,3),Vector3(-1.35,0,-1.34)],[Vector2i(17,7),Vector3(1.35,0,1.34)],[Vector2i(3,9),Vector3(-1.35,0,-1.34)],[Vector2i(15,9),Vector3(1.35,0,-1.34)],[Vector2i(3,15),Vector3(-1.35,0,1.34)],[Vector2i(15,15),Vector3(1.35,0,1.34)]]:
		build_column(cell_position(info[0])+info[1])
	build_arena()
	build_rewards()
	sync_temple(ExpeditionTemplePuzzle.fresh(),false)

func build_service(c:Vector2i,id:String,caption:String)->void:
	var n:=MeshFactory.pivot(self,cell_position(c)+Vector3(.53,0,.16))
	MeshFactory.cylinder(n,.32,.49,.25,Vector3(0,.125,0),stone_mat)
	MeshFactory.cylinder(n,.18,.26,.56,Vector3(0,.53,0),bronze_mat)
	MeshFactory.sphere(n,.18,Vector3(0,.88,0),magic_mat)
	marker(n,caption,1.45)
	interactables.append({"id":id,"pos":n.position,"title":caption})

func build_column(pos:Vector3)->void:
	var n:=MeshFactory.pivot(self,pos);n.name="SealChapelColumn"
	MeshFactory.solid_box(n,Vector3(.75,4.6,.75),Vector3(0,2.3,0),wall_mat)
	MeshFactory.cylinder(n,.51,.63,.24,Vector3(0,.12,0),stone_mat)
	MeshFactory.cylinder(n,.37,.45,4.05,Vector3(0,2.27,0),wall_mat)
	for i in range(8):
		var a:=float(i)*TAU/8
		MeshFactory.cylinder(n,.052,.065,3.8,Vector3(cos(a)*.37,2.24,sin(a)*.37),bronze_mat)
	MeshFactory.cylinder(n,.62,.40,.31,Vector3(0,4.43,0),stone_mat)
	MeshFactory.merge_visuals(n)

func ring(root:Node3D,radius:float,width:float,y:float,mat:Material,label:String)->MeshInstance3D:
	var mesh:=TorusMesh.new();mesh.inner_radius=radius-width;mesh.outer_radius=radius
	mesh.rings=64;mesh.ring_segments=8
	var v:=MeshFactory.instance(root,mesh,mat,Vector3(0,y,0));v.name=label
	v.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return v

func build_rune(id:String,c:Vector2i)->void:
	var offset:=Vector3(.85,0,.78) if id!="tide" else Vector3(-.85,0,.78)
	var n:=MeshFactory.pivot(self,cell_position(c)+offset);n.name="RuneAltar_"+id
	# Solid base is off the centerline, leaving the cell physically passable.
	MeshFactory.solid_box(n,Vector3(.95,.65,.95),Vector3(0,.325,0),stone_mat)
	MeshFactory.cylinder(n,.55,.69,.19,Vector3(0,.095,0),dark_mat)
	ExpeditionScenery.circular_loft(n,[Vector2(.58,0),Vector2(.51,.28),Vector2(.32,.55),Vector2(.35,.91),Vector2(.61,1.02),Vector2(.69,1.17)],stone_mat,"CarvedRunePedestal").position.y=.12
	ring(n,.69,.10,1.29,bronze_mat,"BronzeRuneBand")
	var tint:=Color(COLORS[id]);var lit_mat:=MeshFactory.glow(tint,.24)
	var glyph:=MeshFactory.pivot(n,Vector3(0,1.78,0));glyph.name="RuneGlyph"
	ExpeditionCreatureArt.facet_crystal(MeshFactory.pivot(glyph,Vector3.ZERO),"SealRune_"+id,.83,.26,lit_mat)
	if id=="stone":
		for side in [-1,1]:MeshFactory.box(glyph,Vector3(.22,.40,.15),Vector3(side*.31,-.20,0),bronze_mat,Vector3(0,0,side*.28))
	elif id=="tide":
		for i in range(2):
			var arc:=ring(glyph,.45,.045,.12+i*.20,lit_mat,"TidalHalo")
			arc.rotation.x=.46-i*.91
	else:
		for i in range(6):
			var angle:=float(i)*TAU/6
			MeshFactory.box(glyph,Vector3(.075,.29,.075),Vector3(cos(angle)*.37,sin(angle)*.37,0),lit_mat,Vector3(0,0,angle-PI/2))
	var light:=OmniLight3D.new();light.position=Vector3(0,1.95,0);light.light_color=tint
	light.light_energy=.24;light.omni_range=6.6;light.shadow_enabled=false;n.add_child(light)
	var title:="Печать · "+str(ExpeditionTemplePuzzle.NAMES[id])
	var lbl:=marker(n,title,2.55)
	interactables.append({"id":"temple_rune:"+id,"pos":n.position,"title":title,"clue":ExpeditionTemplePuzzle.clue(id)})
	rune_models[id]={"node":n,"glyph":glyph,"mat":lit_mat,"light":light,"label":lbl,"active":false}

func build_seal_gate()->void:
	gate=StaticBody3D.new();gate.position=cell_position(TEMPLE_GATE);add_child(gate)
	gate_shape=CollisionShape3D.new();var shape:=BoxShape3D.new()
	shape.size=Vector3(3.88,3.65,.42);gate_shape.shape=shape;gate_shape.position.y=1.825;gate.add_child(gate_shape)
	gate_leaves=ExpeditionGateArt.build_pair(gate,3.78,3.35,bronze_mat,wood_mat,false)
	marker(gate,"Врата печатей",4.1)
	# Visible three inlaid jewels in the actual arch lintel, not floating
	# above an opened door. The sync routine illuminates these separately.
	var header:=MeshFactory.pivot(self,cell_position(TEMPLE_GATE)+Vector3(0,3.73,-.48))
	for i in range(3):
		var id:String=ExpeditionTemplePuzzle.RUNES[i]
		var jewel:=MeshFactory.glow(Color(COLORS[id]),.12)
		MeshFactory.sphere(header,.13,Vector3(-.46+i*.46,0,0),jewel)
		header.set_meta(id,jewel)
	set_meta("seal_header",header)

func build_arena()->void:
	var n:=MeshFactory.pivot(self,cell_position(ARENA_CENTER));n.name="SealKeeperArena"
	# Flat floor, generous open space: visual mosaic has no collision.
	var orb_mat:=MeshFactory.material(Color("#50717d"),.43,.30)
	var r:=12.5
	var rings:=MeshFactory.pivot(n);rings.name="ArenaMosaicRings"
	for radius in [4.1,8.0,12.5]:
		ring(rings,radius,.14,.065,bronze_mat,"InlaidArenaRing_"+str(radius))
	arena_ring=ring(n,r,.035,.075,magic_mat,"OuterArcaneRing")
	for i in range(16):
		var a:=float(i)*TAU/16
		var point:=Vector3(cos(a)*11.7,.045,sin(a)*11.7)
		MeshFactory.box(n,Vector3(.14,.025,.78),point,orb_mat,Vector3(0,-a+PI*.5,0))
		MeshFactory.box(n,Vector3(.28,.025,.22),point+Vector3(cos(a)*.43,0,sin(a)*.43),bronze_mat,Vector3(0,-a,0))
	for i in range(8):
		var a:=float(i)*TAU/8
		MeshFactory.box(n,Vector3(.10,.024,3.4),Vector3(cos(a)*6.0,.045,sin(a)*6.0),orb_mat,Vector3(0,-a+PI*.5,0))
	MeshFactory.merge_visuals(n)
	# One reversible, non-damaging telegraph. Combat authority is outside
	# this visual class; callers may position and color warning rings.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,blend_mix,depth_draw_never,cull_disabled,shadows_disabled;
		uniform vec4 warning_color : source_color=vec4(1.,.55,.18,1.);
		uniform float progress=0.;
		void fragment(){
			vec2 p=(UV-.5)*2.;float radius=length(p);
			if(radius>1.) discard;
			float edge=smoothstep(.86,.95,radius);
			float fill=1.-smoothstep(progress-.045,progress+.03,radius);
			float bands=.5+.5*sin(radius*34.-TIME*7.);
			ALBEDO=warning_color.rgb;ALPHA=edge*.68+fill*.20+(1.-edge)*bands*.055;
		}
	"""
	telegraph_mat=ShaderMaterial.new();telegraph_mat.shader=shader
	var plane:=PlaneMesh.new();plane.size=Vector2(2,2)
	telegraph=MeshFactory.instance(self,plane,telegraph_mat,cell_position(ARENA_CENTER)+Vector3(0,.085,0))
	telegraph.name="ArenaWarning";telegraph.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	telegraph.hide()

func show_telegraph(where:Vector3,radius:float,charge:float=0.0,color:Color=Color("#e7a762"))->bool:
	# Bounded in the actual arena, finite values; purely decorative.
	if not is_instance_valid(telegraph) or not where.is_finite() or not is_finite(radius) or not is_finite(charge) or radius<.5 or radius>12.0:return false
	if not Rect2i(3,9,13,7).has_point(world_cell(where)):return false
	telegraph.position=Vector3(where.x,.085,where.z);telegraph.scale=Vector3(radius,1,radius)
	telegraph_mat.set_shader_parameter("warning_color",color);telegraph_mat.set_shader_parameter("progress",clampf(charge,0,1))
	telegraph.show();return true

func clear_telegraph()->void:
	if is_instance_valid(telegraph):telegraph.hide()

func build_rewards()->void:
	reward_root=MeshFactory.pivot(self,cell_position(REWARD_CELL)+Vector3(0,0,.82));reward_root.name="SealKeeperReward"
	MeshFactory.solid_box(reward_root,Vector3(1.65,.25,1.45),Vector3(0,.125,0),stone_mat)
	var chest:=MeshFactory.pivot(reward_root,Vector3(0,.25,0))
	var model:=ExpeditionChestModel.build(chest,wood_mat,bronze_mat,true)
	reward_lid=model.lid;reward_loot=model.loot
	reward_light=OmniLight3D.new();reward_light.position.y=1.9;reward_light.light_color=Color("#b8c5c6")
	reward_light.light_energy=.3;reward_light.omni_range=7
	reward_root.add_child(reward_light)
	marker(reward_root,"Реликварий хранителя",2.0)
	interactables.append({"id":"temple_reward","pos":reward_root.position,"title":"Реликварий хранителя"})

func sync_temple(record:Variant,animated:bool=true)->bool:
	if not ExpeditionTemplePuzzle.valid(record):return false
	if gate_opened and not ExpeditionTemplePuzzle.gate_open(record):return false
	last_record=record.duplicate(true)
	var lit:=ExpeditionTemplePuzzle.lit_runes(record)
	var header:Node3D=get_meta("seal_header")
	for id in rune_models:
		var model:Dictionary=rune_models[id];var on:=lit.has(id)
		model.active=on
		model.mat.emission_energy_multiplier=1.38 if on else .24
		model.light.light_energy=1.25 if on else .24
		model.label.text="Печать · "+str(ExpeditionTemplePuzzle.NAMES[id])+(" · горит" if on else "")
		(header.get_meta(id) as StandardMaterial3D).emission_energy_multiplier=1.05 if on else .12
	if ExpeditionTemplePuzzle.gate_open(record) and not gate_opened:
		gate_opened=true;grid.set_point_solid(TEMPLE_GATE,false)
		gate_shape.set_deferred("disabled",true)
		ExpeditionGateArt.open_pair(gate_leaves,animated)
	reward_light.light_energy=1.6 if record.boss and not record.claimed else .28
	if record.claimed and not reward_lid.has_meta("opening"):
		ExpeditionChestModel.open_model(reward_lid,reward_loot,animated)
	return true

func _process(delta:float)->void:
	super._process(delta)
	for id in rune_models:
		var r:Dictionary=rune_models[id]
		r.glyph.rotation.y+=delta*(.42 if r.active else .15)
		r.glyph.position.y=1.78+sin(time*1.65+float(ExpeditionTemplePuzzle.RUNES.find(id)))*.082
