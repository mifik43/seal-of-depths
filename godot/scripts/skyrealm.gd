class_name ExpeditionSkyrealm
extends ExpeditionWilds
## An original high-altitude province. Every navigable cell has a real
## stone/earth platform, every exposed edge has a collision parapet.
## Floating rock skirts and distant islands are scenic, never navigable.
const SKY_SIZE:=Vector2i(31,25)
const ARRIVAL_SKY:=Vector2i(4,12)
const SKY_SITES:={"sky_observatory":Vector2i(17,9),"sky_sanctuary":Vector2i(26,16)}
const SKY_LABELS:={"sky_observatory":"Звёздная обсерватория","sky_sanctuary":"Святилище ветра"}
const SKY_SPAWNS:={"cloud_guard":[Vector2i(16,14),Vector2i(18,10),Vector2i(24,9)],"storm_eagle":[Vector2i(27,12)]}
const DIRS:=[Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]
const ISLAND_CENTERS:=[Vector2(7,12),Vector2(16.5,12),Vector2(26,12)]
const ISLAND_RADII:=[Vector2(5.5,8.0),Vector2(3.5,5.5),Vector2(3.8,7.2)]
var island_cells:Dictionary={}
var bridge_cells:Dictionary={}
var edge_count:int=0
var cloud_deck:Node3D
var cloud_material:ShaderMaterial
var cloud_drifts:Array[Dictionary]=[]
var cliff_mat:StandardMaterial3D
var railing_root:Node3D
var edge_body:StaticBody3D
var ivory:StandardMaterial3D
var blue_roof:StandardMaterial3D

func terrain_height(_x:float,_z:float)->float:
	return 0.0

func ground_height(_pos:Vector3)->float:
	# Regions use this for actors and props. Only actual floor cells can
	# be entered; guardrails close the entire perimeter and bridge edges.
	return 0.0

func shape_island(c:Vector2i)->int:
	for i in range(ISLAND_CENTERS.size()):
		var d:Vector2=(Vector2(c)-ISLAND_CENTERS[i])/ISLAND_RADII[i]
		if d.length_squared()<=1.0:return i
	return -1

func is_platform(c:Vector2i)->bool:
	return island_cells.has(c) or bridge_cells.has(c)

func build_grid()->void:
	grid.region=Rect2i(Vector2i.ZERO,SKY_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	for y in range(SKY_SIZE.y):
		for x in range(SKY_SIZE.x):
			var c:=Vector2i(x,y)
			var island:=shape_island(c)
			if island>=0:island_cells[c]=island
			elif y in [11,12] and (x>=11 and x<=15 or x>=19 and x<=24):
				bridge_cells[c]=true
			else:grid.set_point_solid(c,true)

func material_init()->void:
	ivory=MeshFactory.material(Color("#ddd9cd"),.82,0.0,stone_tex)
	ivory.normal_enabled=true;ivory.normal_texture=preload("res://assets/normal-stone.webp");ivory.normal_scale=.62
	wall_mat=ivory
	stone_mat=MeshFactory.material(Color("#b8c0c5"),.92,0.0,paving_tex)
	stone_mat.normal_enabled=true;stone_mat.normal_texture=preload("res://assets/normal-paving.webp");stone_mat.normal_scale=.65
	wood_mat=MeshFactory.material(Color("#716e65"),.92,0.0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#bc9a58"),.47,.56)
	magic_mat=MeshFactory.glow(Color("#b3def0"),.8)
	blue_roof=MeshFactory.material(Color("#4b8297"),.67,.08,stone_tex)
	roof_mat=blue_roof
	grass=ExpeditionScenery.ground_material()
	foliage=MeshFactory.material(Color("#66885d"),.9)
	soil=ExpeditionScenery.natural_trail()
	cliff_mat=MeshFactory.material(Color("#8d9496"),.93,0.0,stone_tex)
	cliff_mat.normal_enabled=true;cliff_mat.normal_texture=preload("res://assets/normal-stone.webp");cliff_mat.normal_scale=1.1

func tri(st:SurfaceTool,a:Vector3,b:Vector3,c:Vector3,normal:Vector3=Vector3.UP)->void:
	for p in [a,b,c]:
		st.set_normal(normal)
		st.set_uv(Vector2(p.x*.31,p.z*.31-p.y*.31));st.add_vertex(p)

func ground_tile(st:SurfaceTool,c:Vector2i)->void:
	var p:=cell_position(c)
	var a:=p+Vector3(-2,0,-2);var b:=p+Vector3(2,0,-2)
	var d:=p+Vector3(-2,0,2);var e:=p+Vector3(2,0,2)
	tri(st,a,b,d);tri(st,b,e,d)

func floor_mesh()->void:
	var surfaces:Array[SurfaceTool]=[]
	for i in range(3):
		var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES);surfaces.append(st)
	for c:Vector2i in island_cells:
		var id:int=island_cells[c]
		ground_tile(surfaces[1 if id==1 else 0],c)
	for c:Vector2i in bridge_cells:ground_tile(surfaces[2],c)
	landscape_body=StaticBody3D.new();landscape_body.name="SkyPlatformCollider"
	landscape_body.collision_layer=1;landscape_body.collision_mask=0;add_child(landscape_body)
	for i in range(surfaces.size()):
		var st:SurfaceTool=surfaces[i]
		st.generate_tangents();st.index()
		var mesh:=st.commit()
		var mat:Material=[stone_mat,ExpeditionScenery.natural_ground(),ivory][i]
		MeshFactory.instance(landscape_body,mesh,mat).name=["CitadelPaving","CloudGarden","BridgeDeck"][i]
		var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
		shape.backface_collision=true
		var collider:=CollisionShape3D.new();collider.shape=shape;landscape_body.add_child(collider)

func side_segment(c:Vector2i,d:Vector2i)->Array[Vector3]:
	var p:=cell_position(c)+Vector3(d.x*2,0,d.y*2)
	var t:=Vector3(-d.y,0,d.x)*2.0
	return [p-t,p+t]

func rock_ring(p:Vector3,center:Vector3,index:int)->Vector3:
	# Matching formulas on neighboring edges yield a single faceted tapered
	# boulder silhouette, not floating flat tiles or gaps in the rock shell.
	if index==0:return p
	var phase:=sin(p.x*.132+p.z*.083)*cos(p.z*.137-p.x*.06)
	var f:float=[1.0,.90,.62,.34,.06][index]
	var y:float=[0.0,-2.6,-6.8,-11.5,-15.0][index]
	return Vector3(lerpf(center.x,p.x,f)+phase*.65*(1-f),y+phase*.6*sin(float(index)*PI/4),lerpf(center.z,p.z,f)+phase*.9*(1-f))

func cliff_skirts()->void:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for c:Vector2i in island_cells:
		var id:int=island_cells[c]
		var center:=Vector3(ISLAND_CENTERS[id].x*CELL,0,ISLAND_CENTERS[id].y*CELL)
		for d:Vector2i in DIRS:
			# The rock ends at the original island outline even where a
			# bridge attaches. Bridge decks are independent stone causeways.
			if island_cells.get(c+d,-1)==id:continue
			var ends:=side_segment(c,d)
			for index in range(4):
				var a:=rock_ring(ends[0],center,index)
				var b:=rock_ring(ends[1],center,index)
				var p:=rock_ring(ends[0],center,index+1)
				var q:=rock_ring(ends[1],center,index+1)
				var normal:=Vector3(d.x,-.4,d.y).normalized()
				tri(st,a,p,b,normal);tri(st,p,q,b,normal)
	st.generate_tangents();st.index()
	var mesh:=st.commit()
	var cliff:=MeshFactory.instance(self,mesh,cliff_mat)
	cliff.name="FloatingRockSkirts"
	(cliff.material_override as StandardMaterial3D).cull_mode=BaseMaterial3D.CULL_DISABLED
	cliff.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func build_rails()->void:
	railing_root=MeshFactory.pivot(self,Vector3.ZERO);railing_root.name="SculptedParapets"
	edge_body=StaticBody3D.new();edge_body.name="VoidSafetyCollider"
	edge_body.collision_layer=1;edge_body.collision_mask=0;add_child(edge_body)
	var all:=island_cells.duplicate()
	for c in bridge_cells:all[c]=-1
	for c:Vector2i in all:
		for d:Vector2i in DIRS:
			if is_platform(c+d):continue
			edge_count+=1
			var p:=cell_position(c)+Vector3(d.x*1.95,0,d.y*1.95)
			var size:=Vector3(.32,2.1,4.0) if d.x!=0 else Vector3(4.0,2.1,.32)
			var collider:=CollisionShape3D.new();var shape:=BoxShape3D.new();shape.size=size
			collider.shape=shape;collider.position=p+Vector3.UP*1.02;edge_body.add_child(collider)
			var tangent:=Vector3(-d.y,0,d.x)
			var widths:=Vector3(.48,.25,4.0) if d.x!=0 else Vector3(4.0,.25,.48)
			MeshFactory.box(railing_root,widths,p+Vector3.UP*.13,ivory)
			var handrail:=Vector3(.25,.17,4.0) if d.x!=0 else Vector3(4.0,.17,.25)
			MeshFactory.box(railing_root,handrail,p+Vector3.UP*1.02,bronze_mat)
			for i in [-1,1]:
				var at:=p+tangent*float(i)*.83
				MeshFactory.cylinder(railing_root,.13,.19,.85,at+Vector3.UP*.53,ivory)
				MeshFactory.cylinder(railing_root,.19,.17,.10,at+Vector3.UP*.95,bronze_mat)
	for c:Vector2i in bridge_cells:
		var p:=cell_position(c)
		MeshFactory.box(railing_root,Vector3(4.0,.58,4.0),p+Vector3.DOWN*.30,ivory)
		# Longitudinal stone rib under the deck reads as a real bridge.
		MeshFactory.box(railing_root,Vector3(4.0,.36,1.3),p+Vector3.DOWN*.77,cliff_mat)
	MeshFactory.merge_visuals(railing_root)

func build_cloud_sea()->void:
	cloud_deck=MeshFactory.pivot(self,Vector3.ZERO);cloud_deck.name="CloudSea"
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled, fog_disabled;
		uniform float illumination : hint_range(0.0,1.0)=1.0;
		float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
		float f(vec2 p){return n(p)*.54+n(p*2.03)*.27+n(p*4.08)*.13+n(p*8.14)*.06;}
		void fragment(){
			vec2 uv=UV-.5;
			float edge=1.-smoothstep(.20,.50,length(uv*vec2(1.,1.05)));
			vec2 p=UV*9.+vec2(TIME*.010,0.);
			float body=f(p);
			float density=smoothstep(.33,.66,body+edge*.18)*edge;
			float light=smoothstep(.22,.74,f(p+vec2(-.3,.25)));
			vec3 dark=mix(vec3(.12,.17,.27),vec3(.62,.73,.80),illumination);
			vec3 lit=mix(vec3(.28,.35,.48),vec3(.97,.98,.97),illumination);
			ALBEDO=mix(dark,lit,light);ALPHA=density*.83;
		}
	"""
	cloud_material=ShaderMaterial.new();cloud_material.shader=shader
	for i in range(12):
		var p:=Vector3(float(i%4)*44-5,-9.0-float(i%3)*3.1,float(i/4)*48-10)
		var plane:=PlaneMesh.new();plane.size=Vector2(89,80)
		var node:=MeshFactory.instance(cloud_deck,plane,cloud_material,p,Vector3(0,world_rng.randf_range(-.7,.7),0))
		node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		cloud_drifts.append({"node":node,"start":p.x,"speed":.48+float(i%3)*.10})
	# Mist-covered mountain tops on the horizon are far below the town.
	for i in range(15):
		var a:=float(i)*TAU/15.0
		ExpeditionScenery.mountain(self,Vector3(60+cos(a)*108,-30,48+sin(a)*87),world_rng.randf_range(15,26),world_rng.randf_range(21,35),55101+i*79,true)
	# Outlying gardens remain decorative; the three main islands alone
	# are playable, preventing misleading traversal through the void.
	for i in range(4):
		var a:=float(i)*PI*.5+.35
		var p:=Vector3(60+cos(a)*82,-2-float(i%2)*2.0,48+sin(a)*67)
		var root:=MeshFactory.pivot(self,p)
		var r:=5.8+float(i%2)*2
		MeshFactory.cylinder(root,r*.9,r*.17,8,Vector3(0,-4,0),cliff_mat)
		MeshFactory.cylinder(root,r,r*.9,.55,Vector3(0,.15,0),grass)
		MeshFactory.cylinder(root,1.3,1.6,4.4,Vector3(0,2.4,0),ivory)
		MeshFactory.cylinder(root,0,1.85,2.2,Vector3(0,5.65,0),blue_roof)
		MeshFactory.merge_visuals(root)

func palace_tower(c:Vector2i,height:float)->void:
	if not is_platform(c):return
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c))
	var blocker:=MeshFactory.solid_box(root,Vector3(3.25,height,3.25),Vector3(0,height*.5,0),ivory)
	blocker.get_child(0).hide()
	MeshFactory.cylinder(root,1.60,1.84,.43,Vector3(0,.22,0),stone_mat)
	MeshFactory.cylinder(root,1.42,1.53,height-.5,Vector3(0,height*.5,0),ivory)
	for i in range(8):
		var a:=float(i)*TAU/8
		var p:=Vector3(cos(a)*1.48,height*.47,sin(a)*1.48)
		MeshFactory.cylinder(root,.12,.17,height*.74,p,stone_mat)
		var slit:=MeshFactory.pivot(root,Vector3(cos(a)*1.47,height*.70,sin(a)*1.47))
		slit.rotation.y=-a+PI*.5
		MeshFactory.box(slit,Vector3(.23,.89,.06),Vector3.ZERO,MeshFactory.material(Color("#59717a"),.85))
		MeshFactory.box(slit,Vector3(.32,.10,.10),Vector3(0,-.48,0),bronze_mat)
	MeshFactory.cylinder(root,1.76,1.46,.32,Vector3(0,height-.15,0),bronze_mat)
	MeshFactory.cylinder(root,.84,1.76,1.35,Vector3(0,height+.68,0),blue_roof)
	MeshFactory.cylinder(root,0,.84,1.65,Vector3(0,height+2.10,0),blue_roof)
	MeshFactory.cylinder(root,.035,.075,1.10,Vector3(0,height+3.1,0),bronze_mat)
	MeshFactory.sphere(root,.14,Vector3(0,height+3.73,0),magic_mat)
	MeshFactory.merge_visuals(root)

func colonnade(c:Vector2i,label_id:String)->void:
	var root:=MeshFactory.pivot(self,ground_point(c));root.name=label_id
	for x in [-1.40,1.40]:
		for z in [-1.4,1.4]:
			var p:=Vector3(x,0,z)
			MeshFactory.cylinder(root,.31,.38,.28,p+Vector3.UP*.14,stone_mat)
			MeshFactory.cylinder(root,.20,.25,2.82,p+Vector3.UP*1.68,ivory)
			MeshFactory.cylinder(root,.36,.25,.25,p+Vector3.UP*3.18,bronze_mat)
			# Columns cannot be walked through; central path stays wide.
			var b:=MeshFactory.solid_box(root,Vector3(.45,3.33,.45),p+Vector3.UP*1.64,ivory)
			b.get_child(0).hide()
	MeshFactory.cylinder(root,2.08,2.33,.30,Vector3(0,3.36,0),ivory)
	MeshFactory.cylinder(root,1.2,2.08,1.23,Vector3(0,4.08,0),blue_roof)
	MeshFactory.cylinder(root,0,1.2,1.35,Vector3(0,5.31,0),blue_roof)
	MeshFactory.cylinder(root,.035,.07,.55,Vector3(0,6.17,0),bronze_mat)
	MeshFactory.merge_visuals(root)

func bridge_arch(x:int)->void:
	var root:=MeshFactory.pivot(self,Vector3(float(x)*CELL,0,46.0))
	root.rotation.y=PI/2
	for side in [-1,1]:
		var px:=float(side)*3.30
		MeshFactory.cylinder(root,.48,.62,.42,Vector3(px,.21,0),bronze_mat)
		MeshFactory.cylinder(root,.35,.46,3.00,Vector3(px,1.82,0),ivory)
		MeshFactory.cylinder(root,.55,.37,.31,Vector3(px,3.5,0),stone_mat)
		var b:=MeshFactory.solid_box(root,Vector3(.8,3.8,.85),Vector3(px,1.9,0),ivory)
		b.get_child(0).hide()
	for i in range(15):
		var a:=float(i)*PI/14
		var p:=Vector3(cos(a)*3.29,3.60+sin(a)*2.1,0)
		MeshFactory.box(root,Vector3(.64,.74,.85),p,ivory,Vector3(0,0,a-PI/2))
	MeshFactory.box(root,Vector3(.60,.78,.96),Vector3(0,5.7,0),bronze_mat)
	MeshFactory.sphere(root,.18,Vector3(0,6.2,0),magic_mat)
	MeshFactory.merge_visuals(root)

func garden_pillar(c:Vector2i)->void:
	if not is_platform(c):return
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,ground_point(c))
	var block:=MeshFactory.solid_box(root,Vector3(1.0,2.25,1.0),Vector3(0,1.12,0),ivory);block.get_child(0).hide()
	MeshFactory.cylinder(root,.52,.70,.42,Vector3(0,.21,0),stone_mat)
	MeshFactory.cylinder(root,.34,.46,1.68,Vector3(0,1.24,0),ivory)
	MeshFactory.cylinder(root,.6,.35,.20,Vector3(0,2.14,0),bronze_mat)
	MeshFactory.sphere(root,.28,Vector3(0,2.53,0),magic_mat)
	for i in range(4):
		var a:=float(i)*PI/2
		MeshFactory.rugged_rock(root,.32,Vector3(cos(a)*.68,.22,sin(a)*.68),foliage,Vector3(1.2,.75,1.2),i+c.x*7)
	MeshFactory.merge_visuals(root)

func shrine_ring(c:Vector2i)->void:
	# Broad decorative ritual circle, no obstruction at the encounter center.
	var root:=MeshFactory.pivot(self,ground_point(c));root.name="StormSanctuary"
	var circle:=TorusMesh.new();circle.inner_radius=2.46;circle.outer_radius=2.58;circle.rings=32;circle.ring_segments=6
	MeshFactory.instance(root,circle,bronze_mat,Vector3.UP*.045)
	var inner:=TorusMesh.new();inner.inner_radius=1.31;inner.outer_radius=1.36;inner.rings=28;inner.ring_segments=5
	MeshFactory.instance(root,inner,magic_mat,Vector3.UP*.035)
	for i in range(12):
		var a:=float(i)*TAU/12
		MeshFactory.box(root,Vector3(.055,.025,.57),Vector3(cos(a)*2.06,.04,sin(a)*2.06),bronze_mat,Vector3(0,-a+PI/2,0))
	MeshFactory.merge_visuals(root)

func apply_daylight(minutes:int)->void:
	super.apply_daylight(minutes)
	if cloud_material!=null and is_instance_valid(daylight):
		cloud_material.set_shader_parameter("illumination",clampf((daylight.light_energy-.04)/.76,.10,1.0))
	if field_env!=null:
		# Sun haze softens the distant mountains, not foreground architecture.
		field_env.ambient_light_energy=maxf(field_env.ambient_light_energy,.30)
		field_env.fog_density=.0031

func build()->void:
	world_rng.seed=644271
	build_grid();material_init();floor_mesh();cliff_skirts();build_rails();build_cloud_sea()
	for c in [Vector2i(4,8),Vector2i(10,8),Vector2i(4,16),Vector2i(10,16)]:palace_tower(c,7.0 if c.x<6 else 8.6)
	colonnade(Vector2i(7,9),"CloudMarket")
	colonnade(Vector2i(8,14),"CraftingPavilion")
	colonnade(Vector2i(5,15),"RestPavilion")
	bridge_arch(12);bridge_arch(22)
	for c in [Vector2i(15,9),Vector2i(18,8),Vector2i(15,16),Vector2i(18,15),Vector2i(25,7),Vector2i(27,7),Vector2i(25,17),Vector2i(28,16)]:
		garden_pillar(c)
	colonnade(Vector2i(17,9),"CelestialObservatory")
	shrine_ring(Vector2i(27,12))
	shrine_ring(Vector2i(26,16))
	npc(Vector2i(6,12),"realm_guide","Аэлис · хранительница небес",Color("#719bb2"),Vector3.ZERO)
	npc(Vector2i(7,10),"merchant","Нери · торговец ветров",Color("#b09b70"),Vector3.ZERO)
	service(Vector2i(3,12),"exit_skyrealm","Воздушный портал · на землю")
	service(Vector2i(5,14),"camp","Небесный гостевой двор · отдых")
	service(Vector2i(8,14),"altar","Небесный алтарь · ремесло")
	for id in SKY_SITES:service(SKY_SITES[id],"visit_skyrealm:"+id,SKY_LABELS[id])
	environment_outside()
	for child in get_children():
		if child is WorldEnvironment:field_env=child.environment
	apply_daylight(480)
	daylight.directional_shadow_max_distance=58
	for kind in SKY_SPAWNS:
		if not ExpeditionState.FIELD_MOBS.has(kind):continue
		for c in SKY_SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new();add_child(mob);mob.setup(kind,c,self);field_mobs.append(mob)

func _process(delta:float)->void:
	super._process(delta)
	# Cloud movement is independent of CPU terrain or simulation ticks.
	for entry in cloud_drifts:
		var n:Node3D=entry.node
		n.position.x=fposmod(n.position.x+delta*entry.speed-entry.start+32,64)+entry.start-32
