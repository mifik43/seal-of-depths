class_name ExpeditionUnderworld
extends ExpeditionWilds
## A wholly separate subterranean province: ancient court, treaty memorial,
## barracks and magma foundry, beneath a real rock-vault and bordered by
## guarded molten channels. Decorative lava cannot be entered or exploited.
const UNDER_SIZE:=Vector2i(41,29)
const ARRIVAL_UNDER:=Vector2i(3,14)
const UNDER_SITES:={"underworld_throne":Vector2i(11,14),"underworld_truce":Vector2i(22,7),"underworld_foundry":Vector2i(26,20)}
const UNDER_LABELS:={"underworld_throne":"Тронный зал Первого царя","underworld_truce":"Мемориал Трёх Держав","underworld_foundry":"Великая горная кузница"}
const UNDER_SPAWNS:={"nether_guard":[Vector2i(20,12),Vector2i(25,11),Vector2i(25,18),Vector2i(34,8)],"magma_colossus":[Vector2i(36,14)]}
const DIRS:=[Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]
const SAFE_RECT:=Rect2i(1,1,14,27)
const BRIDGE_ROWS:=[7,8,14,15,21,22]
var ground_cells:Dictionary={}
var molten_cells:Dictionary={}
var bridge_cells:Dictionary={}
var bank_count:int=0
var bank_body:StaticBody3D
var rail_root:Node3D
var molten_material:ShaderMaterial
var molten_surfaces:Array[MeshInstance3D]=[]
var cavern_ceiling:StaticBody3D
var chamber_lights:Array[OmniLight3D]=[]
var ember_mesh:MultiMeshInstance3D
var ember_data:Array[Vector3]=[]
var ember_positions:=PackedVector3Array()
var ember_time:float=0.0
var dark_basalt:StandardMaterial3D
var pale_basalt:StandardMaterial3D
var dark_metal:StandardMaterial3D
var copper:StandardMaterial3D
var hot_stone:StandardMaterial3D
var red_glow:StandardMaterial3D
var ember_glow:StandardMaterial3D

func terrain_height(_x:float,_z:float)->float:
	return 0.0

func ground_height(_pos:Vector3)->float:
	return 0.0

func is_lava_column(x:int)->bool:
	return x in [15,16,17,29,30]

func build_grid()->void:
	grid.region=Rect2i(Vector2i.ZERO,UNDER_SIZE);grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	for y in range(UNDER_SIZE.y):
		for x in range(UNDER_SIZE.x):
			var c:=Vector2i(x,y)
			if x in [0,40] or y in [0,28]:
				grid.set_point_solid(c,true);continue
			if is_lava_column(x):
				if y in BRIDGE_ROWS:
					bridge_cells[c]=true;ground_cells[c]=true
				else:
					molten_cells[c]=true;grid.set_point_solid(c,true)
			else:ground_cells[c]=true

func setup_materials()->void:
	dark_basalt=ExpeditionRealMaterials.material("wall",Color("#72655c"),Vector3(1.40,1.40,1))
	pale_basalt=ExpeditionRealMaterials.material("plaster",Color("#a69d91"),Vector3(1.2,1.2,1))
	stone_mat=ExpeditionRealMaterials.material("cobble",Color("#8f8072"),Vector3(1.4,1.4,1))
	wall_mat=dark_basalt
	wood_mat=ExpeditionRealMaterials.material("oak",Color("#735047"))
	bronze_mat=MeshFactory.material(Color("#a7834d"),.48,.61)
	dark_metal=MeshFactory.material(Color("#584c45"),.53,.61,steel_tex)
	dark_metal.normal_enabled=true;dark_metal.normal_texture=preload("res://assets/normal-steel.webp")
	copper=MeshFactory.material(Color("#b66d40"),.46,.63)
	hot_stone=ExpeditionRealMaterials.material("slate",Color("#7b5142"))
	red_glow=MeshFactory.glow(Color("#f09b4e"),1.1)
	ember_glow=MeshFactory.glow(Color("#ffb05c"),1.35)
	magic_mat=MeshFactory.glow(Color("#ebad74"),.87)
	roof_mat=dark_metal
	soil=ExpeditionRealMaterials.material("trail",Color("#887568"))

func triangle(st:SurfaceTool,a:Vector3,b:Vector3,c:Vector3,n:Vector3,uv_scale:float=.32)->void:
	for p in [a,b,c]:
		st.set_normal(n);st.set_uv(Vector2(p.x*uv_scale,p.z*uv_scale-p.y*uv_scale));st.add_vertex(p)

func tile(st:SurfaceTool,c:Vector2i)->void:
	var p:=cell_position(c)
	var a:=p+Vector3(-2,0,-2);var b:=p+Vector3(2,0,-2)
	var d:=p+Vector3(-2,0,2);var e:=p+Vector3(2,0,2)
	triangle(st,a,b,d,Vector3.UP);triangle(st,b,e,d,Vector3.UP)

func build_floor()->void:
	var road:=SurfaceTool.new();road.begin(Mesh.PRIMITIVE_TRIANGLES)
	var earth:=SurfaceTool.new();earth.begin(Mesh.PRIMITIVE_TRIANGLES)
	var deck:=SurfaceTool.new();deck.begin(Mesh.PRIMITIVE_TRIANGLES)
	for c:Vector2i in ground_cells:
		if bridge_cells.has(c):tile(deck,c)
		elif c.x<14 or c.y in [13,14,15] or (c.x>=32 and c.y>=10 and c.y<=18):tile(road,c)
		else:tile(earth,c)
	landscape_body=StaticBody3D.new();landscape_body.name="CavernWalkableFloor"
	landscape_body.collision_layer=1;landscape_body.collision_mask=0;add_child(landscape_body)
	for entry in [[road,stone_mat,"RoyalStoneAvenue"],[earth,soil,"CavernBasaltFloor"],[deck,pale_basalt,"BridgeDecks"]]:
		var st:SurfaceTool=entry[0];st.generate_tangents();st.index()
		var mesh:=st.commit()
		MeshFactory.instance(landscape_body,mesh,entry[1]).name=entry[2]
		var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
		shape.backface_collision=true
		var collider:=CollisionShape3D.new();collider.shape=shape;landscape_body.add_child(collider)

func bank_rails()->void:
	rail_root=MeshFactory.pivot(self,Vector3.ZERO);rail_root.name="MagmaParapets"
	bank_body=StaticBody3D.new();bank_body.name="MagmaSafetyCollision";bank_body.collision_layer=1;bank_body.collision_mask=0;add_child(bank_body)
	for c:Vector2i in ground_cells:
		for d:Vector2i in DIRS:
			if not molten_cells.has(c+d):continue
			bank_count+=1
			var p:=cell_position(c)+Vector3(d.x*1.95,0,d.y*1.95)
			var tangent:=Vector3(-d.y,0,d.x)
			var collider:=CollisionShape3D.new();var shape:=BoxShape3D.new()
			shape.size=Vector3(.34,2.4,4.0) if d.x!=0 else Vector3(4.0,2.4,.34)
			collider.shape=shape;collider.position=p+Vector3.UP*1.05;bank_body.add_child(collider)
			var base_width:=Vector3(.57,.40,4.0) if d.x!=0 else Vector3(4.0,.40,.57)
			MeshFactory.box(rail_root,base_width,p+Vector3.UP*.20,dark_basalt)
			var bar_width:=Vector3(.15,.16,4.0) if d.x!=0 else Vector3(4.0,.16,.15)
			MeshFactory.box(rail_root,bar_width,p+Vector3.UP*1.12,copper)
			for i in [-1,1]:
				var at:=p+tangent*float(i)*.83
				MeshFactory.cylinder(rail_root,.12,.19,.80,at+Vector3.UP*.70,dark_metal)
				MeshFactory.cylinder(rail_root,.19,.16,.12,at+Vector3.UP*1.13,bronze_mat)
	for c:Vector2i in bridge_cells:
		var p:=cell_position(c)
		MeshFactory.box(rail_root,Vector3(4,.53,4),p+Vector3.DOWN*.28,dark_basalt)
		MeshFactory.box(rail_root,Vector3(4,.31,1.6),p+Vector3.DOWN*.69,dark_metal)
	MeshFactory.merge_visuals(rail_root)

func molten_shader()->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled;
		varying vec3 wp;
		float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
		float fb(vec2 p){return n(p)*.56+n(p*2.08)*.26+n(p*4.15)*.12+n(p*8.13)*.06;}
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
		void fragment(){
			vec2 uv=wp.xz*.35+vec2(sin(TIME*.09)*.15,-TIME*.07);
			float flow=fb(uv+vec2(fb(uv*.5)*1.7,fb(uv*.7)*.9));
			float fissure=1.-smoothstep(.035,.13,abs(flow-.49));
			float hot=smoothstep(.35,.91,fissure);
			vec3 crust=mix(vec3(.055,.016,.010),vec3(.22,.047,.013),fb(uv*1.9));
			vec3 molten=mix(vec3(.88,.17,.025),vec3(1.,.62,.12),hot);
			ALBEDO=mix(crust,molten,fissure);
			EMISSION=molten*(.22+1.12*hot)*fissure;
			ROUGHNESS=mix(.96,.44,fissure);
		}
	"""
	var m:=ShaderMaterial.new();m.shader=shader;return m

func build_lava()->void:
	molten_material=molten_shader()
	for spec in [[64.0,12.0],[118.0,8.0]]:
		var plane:=PlaneMesh.new();plane.size=Vector2(float(spec[1]),108)
		var p:=Vector3(float(spec[0]),-1.42,56.0)
		var surface:=MeshFactory.instance(self,plane,molten_material,p)
		surface.name="LivingMagma";surface.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		molten_surfaces.append(surface)
		# Dark, sloping basalt under the edge makes the channels genuinely
		# recessed. These banks aren't an invisible flat red texture.
		for side in [-1,1]:
			var width:=float(spec[1])
			var edge:=MeshFactory.box(self,Vector3(.65,1.25,108),p+Vector3(side*(width*.5-.34),.75,0),hot_stone,Vector3(0,0,side*.12))
			edge.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for x in [64.0,118.0]:
		for z in [25.0,56.0,85.0]:
			var light:=OmniLight3D.new();light.light_color=Color("#e87133");light.light_energy=1.45;light.omni_range=13.0;light.shadow_enabled=false
			add_child(light);light.position=Vector3(x,.3,z);chamber_lights.append(light)
	var multi:=MultiMesh.new();multi.transform_format=MultiMesh.TRANSFORM_3D;multi.instance_count=48
	var speck:=SphereMesh.new();speck.radius=.039;speck.height=.078;speck.radial_segments=6;speck.rings=3
	multi.mesh=speck
	ember_mesh=MultiMeshInstance3D.new();ember_mesh.multimesh=multi;ember_mesh.material_override=ember_glow
	ember_mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(ember_mesh)
	ember_positions.resize(48)
	for i in range(48):
		var cx:=64.0 if i%2==0 else 118.0
		ember_data.append(Vector3(cx+world_rng.randf_range(-3,3),world_rng.randf_range(0,4),world_rng.randf_range(5,105)))

func ceiling_height(x:float,z:float)->float:
	# Several vaulted chambers separated by broad ribs. High enough to
	# show real towering stone architecture without a featureless flat sky.
	return 14.7+3.1*sin(x*.049+z*.018)+1.4*cos(z*.076-x*.013)+1.1*sin((x+z)*.11)

func build_cavern()->void:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for z in range(28):
		for x in range(40):
			var px:=float(x*4);var pz:=float(z*4)
			var a:=Vector3(px,ceiling_height(px,pz),pz)
			var b:=Vector3(px+4,ceiling_height(px+4,pz),pz)
			var c:=Vector3(px,ceiling_height(px,pz+4),pz+4)
			var d:=Vector3(px+4,ceiling_height(px+4,pz+4),pz+4)
			triangle(st,a,c,b,Vector3.DOWN,.22);triangle(st,b,c,d,Vector3.DOWN,.22)
	st.generate_tangents();st.index()
	var mesh:=st.commit()
	cavern_ceiling=StaticBody3D.new();cavern_ceiling.name="VaultedCavernCeiling";cavern_ceiling.collision_layer=1;cavern_ceiling.collision_mask=0;add_child(cavern_ceiling)
	var ceiling_mat:=ExpeditionRealMaterials.material("slate",Color("#66574f"),Vector3(1.6,1.6,1))
	ceiling_mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	var n:=MeshFactory.instance(cavern_ceiling,mesh,ceiling_mat)
	n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var collider:=CollisionShape3D.new();var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
	shape.backface_collision=true;collider.shape=shape;cavern_ceiling.add_child(collider)
	# Walls are visible rough continuous masonry/rock and real barriers,
	# with no camera/player ray escaping to an empty background.
	for entry in [[Vector3(1.7,9,56),Vector3(1.7,20,110)],[Vector3(158.3,9,56),Vector3(1.7,20,110)],[Vector3(80,9,1.7),Vector3(158,20,1.7)],[Vector3(80,9,110.3),Vector3(158,20,1.7)]]:
		var wall:=MeshFactory.solid_box(self,entry[1],entry[0],dark_basalt)
		(wall.get_child(0) as MeshInstance3D).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var decor:=MeshFactory.pivot(self,Vector3.ZERO);decor.name="HangingBasaltSpikes"
	for i in range(46):
		var x:=world_rng.randf_range(5,155);var z:=world_rng.randf_range(4,108)
		# Preserve overhead clearance above tallest palace towers.
		var top:=ceiling_height(x,z);var depth:=world_rng.randf_range(1.5,4.2)
		if x<52:depth*=.66
		var radius:=world_rng.randf_range(.45,1.22)
		var taper:=CylinderMesh.new();taper.top_radius=radius;taper.bottom_radius=.035;taper.height=depth;taper.radial_segments=8;taper.rings=3
		var p:=Vector3(x,top-depth*.5+.15,z)
		MeshFactory.instance(decor,taper,ceiling_mat,p,Vector3(world_rng.randf_range(-.14,.14),0,world_rng.randf_range(-.10,.10)))
		MeshFactory.rugged_rock(decor,radius*.82,Vector3(x,top-.45,z),ceiling_mat,Vector3(1.30,1.1,1.18),8183+i*37)
	MeshFactory.merge_visuals(decor)

func basalt_tower(c:Vector2i,h:float,heading:float=0.0)->void:
	if not ground_cells.has(c):return
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c));root.rotation.y=heading;root.name="BasaltKeep"
	var body:=MeshFactory.solid_box(root,Vector3(3.2,h,3.2),Vector3(0,h*.5,0),dark_basalt);body.get_child(0).hide()
	MeshFactory.cylinder(root,1.66,1.93,.44,Vector3(0,.22,0),pale_basalt)
	MeshFactory.cylinder(root,1.43,1.57,h-.62,Vector3(0,h*.5,0),dark_basalt)
	for j in range(8):
		var a:=float(j)*TAU/8
		var p:=Vector3(cos(a)*1.49,h*.46,sin(a)*1.49)
		MeshFactory.cylinder(root,.12,.18,h*.78,p,pale_basalt)
		var slit:=MeshFactory.pivot(root,Vector3(cos(a)*1.48,h*.68,sin(a)*1.48))
		slit.rotation.y=-a+PI*.5
		MeshFactory.box(slit,Vector3(.25,1.0,.12),Vector3.ZERO,dark_metal)
		MeshFactory.box(slit,Vector3(.15,.74,.13),Vector3(0,0,-.06),red_glow)
	MeshFactory.cylinder(root,1.78,1.43,.30,Vector3(0,h-.25,0),bronze_mat)
	MeshFactory.cylinder(root,1.82,1.75,.34,Vector3(0,h+.05,0),dark_basalt)
	for i in range(8):
		var a:=float(i)*TAU/8
		MeshFactory.box(root,Vector3(.67,.58,.67),Vector3(cos(a)*1.52,h+.42,sin(a)*1.52),pale_basalt,Vector3(0,a,0))
	MeshFactory.merge_visuals(root)

func royal_arch(c:Vector2i,width:float=3.1,h:float=4.8)->void:
	var root:=MeshFactory.pivot(self,ground_point(c));root.rotation.y=PI/2;root.name="VaultArch"
	for side in [-1,1]:
		var x:=float(side)*width
		var block:=MeshFactory.solid_box(root,Vector3(.72,h,.8),Vector3(x,h*.5,0),dark_basalt);block.get_child(0).hide()
		MeshFactory.cylinder(root,.5,.68,.38,Vector3(x,.19,0),pale_basalt)
		MeshFactory.cylinder(root,.38,.48,h-.4,Vector3(x,h*.50,0),dark_basalt)
		MeshFactory.cylinder(root,.58,.38,.35,Vector3(x,h-.16,0),bronze_mat)
	for j in range(15):
		var a:=float(j)*PI/14
		var p:=Vector3(cos(a)*width,h+sin(a)*2.1,0)
		MeshFactory.box(root,Vector3(.68,.82,1.05),p,dark_basalt,Vector3(0,0,a-PI/2))
	MeshFactory.box(root,Vector3(.48,.78,1.16),Vector3(0,h+2.10,0),bronze_mat)
	MeshFactory.sphere(root,.16,Vector3(0,h+2.62,0),red_glow)
	MeshFactory.merge_visuals(root)

func pavilion(c:Vector2i,name_id:String)->void:
	var root:=MeshFactory.pivot(self,ground_point(c));root.name=name_id
	for x in [-1.4,1.4]:
		for z in [-1.4,1.4]:
			var p:=Vector3(x,0,z)
			var b:=MeshFactory.solid_box(root,Vector3(.45,3.1,.45),p+Vector3.UP*1.55,dark_basalt);b.get_child(0).hide()
			MeshFactory.cylinder(root,.25,.38,.35,p+Vector3.UP*.175,pale_basalt)
			MeshFactory.cylinder(root,.21,.27,2.6,p+Vector3.UP*1.63,dark_basalt)
			MeshFactory.cylinder(root,.38,.24,.25,p+Vector3.UP*3.0,bronze_mat)
	MeshFactory.box(root,Vector3(3.5,.35,3.5),Vector3(0,3.22,0),dark_metal)
	for x in [-1.45,1.45]:
		MeshFactory.box(root,Vector3(.24,.18,3.45),Vector3(x,3.47,0),bronze_mat)
	for z in [-1.45,1.45]:
		MeshFactory.box(root,Vector3(3.45,.18,.24),Vector3(0,3.47,z),bronze_mat)
	MeshFactory.merge_visuals(root)

func throne()->void:
	# Real basalt seat behind the king; the walking route passes in front
	# and the royal NPC is not a painted icon on the wall.
	var c:=Vector2i(9,15)
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c));root.rotation.y=PI;root.name="FirstKingThrone"
	var block:=MeshFactory.solid_box(root,Vector3(2.40,.64,2.4),Vector3(0,.32,0),dark_basalt)
	MeshFactory.box(root,Vector3(2.65,.22,2.65),Vector3(0,.11,0),pale_basalt)
	MeshFactory.box(root,Vector3(1.22,.33,.94),Vector3(0,.86,0),dark_metal)
	MeshFactory.box(root,Vector3(1.30,1.65,.29),Vector3(0,1.60,.53),dark_basalt)
	for side in [-1,1]:
		var x:=float(side)*.76
		MeshFactory.box(root,Vector3(.28,.70,.70),Vector3(x,1.14,.10),pale_basalt)
		MeshFactory.cylinder(root,.15,.23,1.94,Vector3(x,1.59,.53),bronze_mat)
		MeshFactory.sphere(root,.11,Vector3(x,2.63,.53),red_glow)
	MeshFactory.box(root,Vector3(1.18,.24,.32),Vector3(0,2.48,.53),bronze_mat)
	MeshFactory.merge_visuals(root)
	var king:Dictionary=npcs.realm_guide
	var sk:Skeleton3D=king.parts.skeleton
	var crown:=MeshFactory.attachment(sk,"head")
	# Low royal diadem and alternating raised tines, matching the basalt
	# kingdom's own bronze motifs rather than any licensed character.
	var circlet:=TorusMesh.new();circlet.inner_radius=.117;circlet.outer_radius=.15;circlet.rings=18;circlet.ring_segments=6
	MeshFactory.instance(crown,circlet,bronze_mat,Vector3(0,.205,.01))
	for i in range(7):
		var a:=float(i)*TAU/7.0
		MeshFactory.cylinder(crown,0,.034,.105,Vector3(cos(a)*.134,.264,sin(a)*.134+.01),bronze_mat)
	MeshFactory.sphere(crown,.031,Vector3(0,.206,-.146),red_glow)

func treaty_monument()->void:
	var root:=MeshFactory.pivot(self,ground_point(UNDER_SITES.underworld_truce));root.name="MonumentOfThreeRealms"
	var ring:=TorusMesh.new();ring.inner_radius=2.2;ring.outer_radius=2.3;ring.rings=30;ring.ring_segments=6
	MeshFactory.instance(root,ring,bronze_mat,Vector3.UP*.045)
	var colors:=[Color("#70c9d6"),Color("#c5dbe8"),Color("#f6a05b")]
	for i in range(3):
		var a:=float(i)*TAU/3+.30
		var p:=Vector3(cos(a)*2.0,0,sin(a)*2.0)
		MeshFactory.cylinder(root,.42,.55,.42,p+Vector3.UP*.21,pale_basalt)
		MeshFactory.cylinder(root,.27,.39,1.62,p+Vector3.UP*1.17,dark_basalt)
		MeshFactory.cylinder(root,.48,.28,.18,p+Vector3.UP*2.06,bronze_mat)
		var glow:=MeshFactory.glow(colors[i],.67)
		# The three crowns of the same height denote parity under the truce.
		var gem:=MeshFactory.rugged_rock(root,.36,p+Vector3.UP*2.46,glow,Vector3(.80,1.32,.82),9241+i*51)
		gem.rotation.y=a
	MeshFactory.merge_visuals(root)
	marker(root,"Три державы · окончание древней войны",3.0)

func forge_furnace(c:Vector2i)->void:
	if not ground_cells.has(c):return
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c));root.name="MagmaFurnace"
	var b:=MeshFactory.solid_box(root,Vector3(2.4,4.0,2.4),Vector3(0,2,0),dark_basalt);b.get_child(0).hide()
	MeshFactory.cylinder(root,1.16,1.43,2.95,Vector3(0,1.48,0),dark_basalt)
	MeshFactory.cylinder(root,1.30,1.18,.30,Vector3(0,3.09,0),dark_metal)
	MeshFactory.cylinder(root,.49,.9,1.6,Vector3(0,3.94,0),dark_metal)
	MeshFactory.box(root,Vector3(.86,.61,.12),Vector3(0,.85,-1.30),dark_metal)
	MeshFactory.box(root,Vector3(.62,.44,.13),Vector3(0,.85,-1.38),red_glow)
	for i in range(5):
		MeshFactory.box(root,Vector3(.05,.52,.06),Vector3((i-2)*.13,.85,-1.46),dark_metal)
	MeshFactory.box(root,Vector3(.46,.22,1.09),Vector3(0,.22,-1.82),copper)
	MeshFactory.box(root,Vector3(.31,.035,.92),Vector3(0,.36,-1.82),red_glow)
	MeshFactory.merge_visuals(root)

func cavern_pillar(c:Vector2i,full_height:bool=false)->void:
	if not ground_cells.has(c):return
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c))
	var h:=ceiling_height(root.position.x,root.position.z)-.05 if full_height else 4.7
	var b:=MeshFactory.solid_box(root,Vector3(1.55,h,1.55),Vector3(0,h*.5,0),dark_basalt);b.get_child(0).hide()
	MeshFactory.cylinder(root,.73,.96,.46,Vector3(0,.23,0),pale_basalt)
	MeshFactory.cylinder(root,.64,.76,h-.65,Vector3(0,h*.50,0),dark_basalt)
	MeshFactory.cylinder(root,.89,.64,.35,Vector3(0,h-.25,0),bronze_mat)
	if not full_height:MeshFactory.sphere(root,.22,Vector3(0,h+.17,0),red_glow)
	MeshFactory.merge_visuals(root)

func arena()->void:
	var root:=MeshFactory.pivot(self,ground_point(Vector2i(36,14)));root.name="ColossusTrialCourt"
	var ring:=TorusMesh.new();ring.inner_radius=5.8;ring.outer_radius=5.96;ring.rings=40;ring.ring_segments=6
	MeshFactory.instance(root,ring,bronze_mat,Vector3.UP*.04)
	var inner:=TorusMesh.new();inner.inner_radius=2.5;inner.outer_radius=2.55;inner.rings=32;inner.ring_segments=5
	MeshFactory.instance(root,inner,red_glow,Vector3.UP*.04)
	for i in range(14):
		var a:=float(i)*TAU/14
		MeshFactory.box(root,Vector3(.07,.025,.66),Vector3(cos(a)*5.35,.04,sin(a)*5.35),red_glow,Vector3(0,-a+PI/2,0))
	MeshFactory.merge_visuals(root)

func indoor_environment()->void:
	var env:=Environment.new();env.background_mode=Environment.BG_COLOR;env.background_color=Color("#211b1b")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#d1bba8");env.ambient_light_energy=.41
	env.fog_enabled=true;env.fog_light_color=Color("#594336");env.fog_density=.009
	ExpeditionAtmosphere.grade(env,true)
	env.fog_density=.008;env.ambient_light_energy=.43;env.ambient_light_color=Color("#cfbeae")
	field_env=env;town_environment=env
	var we:=WorldEnvironment.new();we.environment=env;add_child(we)
	daylight=DirectionalLight3D.new();daylight.rotation_degrees=Vector3(-46,-36,0);daylight.light_color=Color("#ecd0b1")
	daylight.light_energy=.34;daylight.shadow_enabled=false;add_child(daylight)
	# Three localized royal/court pools of warm light plus lava lamps.
	for c in [Vector2i(6,14),Vector2i(11,14),UNDER_SITES.underworld_truce,UNDER_SITES.underworld_foundry,Vector2i(36,14)]:
		var light:=OmniLight3D.new();light.light_color=Color("#e9a86e");light.light_energy=1.18;light.omni_range=11.2;light.shadow_enabled=false
		add_child(light);light.position=ground_point(c)+Vector3.UP*4.4;chamber_lights.append(light)

func apply_daylight(_minutes:int)->void:
	# This province remains subterranean: the overworld clock continues
	# but there is no abrupt sunlight or cloud shader under the roof.
	pass

func build()->void:
	world_rng.seed=918311
	build_grid();setup_materials();build_floor();bank_rails();build_lava();build_cavern()
	for c in [Vector2i(5,9),Vector2i(5,19),Vector2i(11,10),Vector2i(11,18),Vector2i(20,10),Vector2i(20,19),Vector2i(32,10),Vector2i(32,18)]:
		basalt_tower(c,7.6 if c.x<15 else 6.4)
	royal_arch(Vector2i(4,14));royal_arch(Vector2i(13,14));royal_arch(Vector2i(19,14));royal_arch(Vector2i(31,14))
	pavilion(Vector2i(6,10),"MerchantHall")
	pavilion(Vector2i(5,18),"GuestBarracks")
	pavilion(Vector2i(10,17),"ForgeAltar")
	npc(Vector2i(9,14),"realm_guide","Ардрах · король Подземья",Color("#946a56"),Vector3.ZERO)
	npc(Vector2i(6,11),"merchant","Брин · торговец горных палат",Color("#967b54"),Vector3.ZERO)
	throne()
	service(Vector2i(2,14),"exit_underworld","Старинный подъём · на землю")
	service(Vector2i(5,17),"camp","Гостевые палаты · отдых")
	service(Vector2i(10,17),"altar","Алтарь горна · ремесло")
	for id in UNDER_SITES:service(UNDER_SITES[id],"visit_underworld:"+id,UNDER_LABELS[id])
	treaty_monument()
	for c in [Vector2i(25,20),Vector2i(27,20),Vector2i(25,22),Vector2i(27,22)]:forge_furnace(c)
	for c in [Vector2i(3,5),Vector2i(10,5),Vector2i(3,23),Vector2i(12,23),Vector2i(21,4),Vector2i(25,4),Vector2i(21,25),Vector2i(26,25),Vector2i(34,5),Vector2i(37,6),Vector2i(34,23),Vector2i(37,23)]:
		cavern_pillar(c,true)
	for c in [Vector2i(34,12),Vector2i(38,12),Vector2i(34,17),Vector2i(38,17)]:cavern_pillar(c,false)
	arena();indoor_environment()
	for kind in UNDER_SPAWNS:
		if not ExpeditionState.FIELD_MOBS.has(kind):continue
		for c in UNDER_SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new();add_child(mob);mob.setup(kind,c,self);field_mobs.append(mob)

func _process(delta:float)->void:
	super._process(delta)
	ember_time+=delta
	if ember_mesh!=null:
		for i in range(ember_data.size()):
			var p:=ember_data[i];var phase:=fposmod(p.y+ember_time*(.58+float(i%4)*.11),4.4)
			var pos:=Vector3(p.x+sin(ember_time*.6+i)*.13,-1.25+phase,p.z+cos(ember_time*.7+i)*.15)
			var scale_value:=.65+.35*sin(phase*PI/4.4)
			ember_positions[i]=pos
			ember_mesh.multimesh.set_instance_transform(i,Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*scale_value),pos))
