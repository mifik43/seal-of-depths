class_name ExpeditionWinterStyle
extends Node3D
## Optional original New Year visual layer. It never writes campaign data,
## navigation, colliders, items or quest flags. Removing it restores every
## hidden visual. Two temperate settlements only; no snow beneath water.
const REGIONS:=["frontier","moonwood"]
const MODES:=["auto","on","off"]
const TIERS:=["low","balanced","high","ultra"]
const SNOW_HEIGHT:=13.0
const SNOW_RADIUS:=17.0
const Art=preload("res://scripts/creature_art.gd")
var world:ExpeditionDungeon
var region_id:String=""
var tier_id:String="balanced"
var mobile_platform:bool=false
var platform_id:String=""
var snow_material:StandardMaterial3D
var roof_material:StandardMaterial3D
var evergreen:StandardMaterial3D
var frosted:StandardMaterial3D
var ground_snow:MeshInstance3D
var roof_caps:Array[MeshInstance3D]=[]
var festive_tree:Node3D
var flake_cloud:MultiMeshInstance3D
var anchors:PackedVector3Array
var flake_positions:PackedVector3Array
var speeds:PackedFloat32Array
var sizes:PackedFloat32Array
var particle_time:float=0.0
var step_accumulator:float=0.0
var flake_count:int=0
var default_center:Vector3
var hidden:Array[Dictionary]=[]
static var grain_texture:Texture2D
static var snow_noise:Texture2D

static func available(region:String,date:Dictionary,mode:String="auto")->bool:
	if region not in REGIONS or mode=="off" or mode not in MODES:return false
	if mode=="on":return true
	var mon:Variant=date.get("month")
	var day:Variant=date.get("day")
	if typeof(mon)!=TYPE_INT or typeof(day)!=TYPE_INT:return false
	if mon<1 or mon>12 or day<1 or day>31:return false
	return (mon==12 and day>=15) or (mon==1 and day<=15)

static func platform_mobile(platform:String)->bool:
	return platform in ["Web","Android","iOS"]

static func particle_budget(tier:String,platform:String)->int:
	var index:=TIERS.find(tier)
	if index<0:index=1
	return [110,220,350,480][index] if platform_mobile(platform) else [180,320,520,760][index]

static func attach(area:ExpeditionDungeon,region:String,date:Dictionary={},mode:String="auto",tier:String="balanced",platform:String="")->ExpeditionWinterStyle:
	if not is_instance_valid(area):return null
	var calendar:=Time.get_date_dict_from_system() if date.is_empty() else date
	var old:=area.get_node_or_null("WinterStyle") as ExpeditionWinterStyle
	if not available(region,calendar,mode):
		clear(area);return null
	if is_instance_valid(old) and old.region_id==region:
		old.set_quality(str(area.get_meta("graphics_tier",tier)),platform);return old
	clear(area)
	var node:=ExpeditionWinterStyle.new()
	node.name="WinterStyle";area.add_child(node)
	node.build(area,region,tier,platform)
	return node

static func clear(area:ExpeditionDungeon)->void:
	if not is_instance_valid(area):return
	var old:=area.get_node_or_null("WinterStyle") as ExpeditionWinterStyle
	if is_instance_valid(old):
		old.restore_hidden();old.free()

static func fine_grain()->Texture2D:
	if grain_texture!=null:return grain_texture
	var img:=Image.create(128,128,false,Image.FORMAT_RGB8)
	var rng:=RandomNumberGenerator.new();rng.seed=792301
	for y in range(128):
		for x in range(128):
			var t:=.89+.065*sin(float(x)*.125+float(y)*.15)+rng.randf_range(-.032,.032)
			img.set_pixel(x,y,Color(t,t,t))
	img.generate_mipmaps();grain_texture=ImageTexture.create_from_image(img)
	return grain_texture

static func micro_normal()->Texture2D:
	if snow_noise!=null:return snow_noise
	var img:=Image.create(64,64,false,Image.FORMAT_RGB8)
	var rng:=RandomNumberGenerator.new();rng.seed=792302
	for y in range(64):
		for x in range(64):
			var v:=Vector3(rng.randf_range(-.10,.10),rng.randf_range(-.10,.10),1).normalized()
			img.set_pixel(x,y,Color(v.x*.5+.5,v.y*.5+.5,v.z*.5+.5))
	img.generate_mipmaps();snow_noise=ImageTexture.create_from_image(img)
	return snow_noise

func snow_surface(color:Color)->StandardMaterial3D:
	var m:=MeshFactory.material(color,.97,0.0,fine_grain())
	m.vertex_color_use_as_albedo=true
	m.normal_enabled=true;m.normal_texture=micro_normal();m.normal_scale=.44
	m.cull_mode=BaseMaterial3D.CULL_DISABLED
	return m

func remember_hide(node:Node3D,vegetation:bool=false)->void:
	if not is_instance_valid(node) or (not node.visible and not vegetation):return
	var instances:int=(node as MultiMeshInstance3D).multimesh.visible_instance_count if vegetation and node is MultiMeshInstance3D and node.multimesh!=null else -2
	hidden.append({"node":weakref(node),"visible":node.visible,"vegetation":vegetation,"instances":instances})
	node.hide()

func restore_hidden()->void:
	for entry in hidden:
		var obj:Variant=entry.node.get_ref()
		if is_instance_valid(obj):obj.visible=entry.visible
	hidden.clear()

func _exit_tree()->void:
	restore_hidden()

static func road_distance(p:Vector2,a:Vector2,b:Vector2)->float:
	var v:=b-a
	var t:=clampf((p-a).dot(v)/maxf(v.length_squared(),.001),0,1)
	return p.distance_to(a+v*t)

func cleared_ground(x:float,z:float)->bool:
	var p:=Vector2(x,z)
	var rough:=.22*sin(x*.93+z*.51)+.13*sin(z*.83-x*.22)
	# Keep roads visually legible, with irregular snowbanks on shoulders.
	if region_id=="frontier":
		if absf(z-40.0)<1.70+rough:return true
		if x>57 and x<63 and z>18 and z<40 and absf(x-60)<1.30+rough:return true
		if x>37 and x<43 and z>40 and z<58 and absf(x-40)<1.30+rough:return true
	else:
		# Never cover open water or paint a new walkable ice surface.
		if p.distance_to(Vector2(60,23))<11.7:return true
		for road in [[Vector2(8,56),Vector2(124,56),1.68],[Vector2(40,56),Vector2(48,43),1.15],[Vector2(48,43),Vector2(60,36),1.15],[Vector2(96,56),Vector2(96,88),1.16],[Vector2(112,56),Vector2(112,20),1.16]]:
			if road_distance(p,road[0],road[1])<float(road[2])+rough:return true
	return false

func snow_y(x:float,z:float)->float:
	var h:=world.ground_height(Vector3(x,0,z))
	# Actual thin raised blanket and subtle drifts, not white terrain paint.
	var drift:=.085+.023*sin(x*.29+z*.24)+.012*cos(z*.65-x*.32)
	return h+drift

func add_ground_vertex(st:SurfaceTool,x:float,z:float)->void:
	var h:=snow_y(x,z)
	var dx:=(snow_y(x+.20,z)-snow_y(x-.20,z))/.4
	var dz:=(snow_y(x,z+.20)-snow_y(x,z-.20))/.4
	st.set_normal(Vector3(-dx,1,-dz).normalized())
	st.set_uv(Vector2(x*.36,z*.36))
	var tone:=.93+.055*sin(x*.36+z*.31)
	st.set_color(Color(tone*.965,tone*.99,tone).srgb_to_linear())
	st.add_vertex(Vector3(x,h,z))

func build_ground()->void:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var size:=world.grid.region.size
	# 1 m cells provide a curved irregular snow edge while preserving
	# traversal. At most ~32k triangles in the larger Moonwood map.
	for z in range(-2,size.y*4-2):
		for x in range(-2,size.x*4-2):
			if cleared_ground(float(x)+.5,float(z)+.5):continue
			for c in [Vector2(x,z),Vector2(x+1,z),Vector2(x,z+1),Vector2(x+1,z),Vector2(x+1,z+1),Vector2(x,z+1)]:
				add_ground_vertex(st,c.x,c.y)
	st.generate_tangents();st.index()
	ground_snow=MeshFactory.instance(self,st.commit(),snow_material)
	ground_snow.name="ContouredSnowBlanket"
	ground_snow.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func add_cap_vertex(st:SurfaceTool,p:Vector3,n:Vector3,uv:Vector2)->void:
	st.set_normal(n.normalized())
	st.set_uv(uv)
	st.set_color(Color.WHITE)
	st.add_vertex(p)

func cap_blanket(size:Vector3,seed:int)->ArrayMesh:
	# Soft snow slab with a scalloped edge that leaves the lower trim visible.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const NX:=12;const NZ:=18
	var rows:Array=[]
	for z in range(NZ+1):
		var row:Array=[]
		var v:=float(z)/NZ
		for x in range(NX+1):
			var u:=float(x)/NX
			var edge_x:=sin(v*TAU*3+seed*.5)*.045
			var edge_z:=sin(u*TAU*2-seed*.7)*.055
			var px:=(u-.5)*size.x*.89+edge_x*pow(absf(u*2-1),5)
			var pz:=(v-.5)*size.z*.92+edge_z*pow(absf(v*2-1),5)
			var py:=size.y*.5+.031+.042*sin(PI*u)*sin(PI*v)+.012*sin(u*TAU*3+v*5)
			row.append(Vector3(px,py,pz))
		rows.append(row)
	for z in range(NZ):
		for x in range(NX):
			for i in [[z,x],[z,x+1],[z+1,x],[z,x+1],[z+1,x+1],[z+1,x]]:
				var p:Vector3=rows[i[0]][i[1]]
				add_cap_vertex(st,p,Vector3.UP,Vector2(p.x*.45,p.z*.45))
	st.generate_tangents();st.index()
	return st.commit()

func eastern_roof_cap(source:MeshInstance3D,index:int)->ArrayMesh:
	var arrays:Array=source.mesh.surface_get_arrays(index)
	var vertices:PackedVector3Array=arrays[Mesh.ARRAY_VERTEX]
	var normals:PackedVector3Array=arrays[Mesh.ARRAY_NORMAL]
	var uv:Variant=arrays[Mesh.ARRAY_TEX_UV]
	var indices:Variant=arrays[Mesh.ARRAY_INDEX]
	if normals.size()!=vertices.size():return null
	var length:int=indices.size() if indices!=null and indices.size()>0 else vertices.size()
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var count:=0
	for i in range(0,length,3):
		var a:int=indices[i] if indices!=null and indices.size()>0 else i
		var b:int=indices[i+1] if indices!=null and indices.size()>0 else i+1
		var c:int=indices[i+2] if indices!=null and indices.size()>0 else i+2
		var normal:Vector3=(normals[a]+normals[b]+normals[c])/3
		if normal.y<.34:continue
		var middle:Vector3=(vertices[a]+vertices[b]+vertices[c])/3
		# Physical patches preserve the jade eave edge and ornaments, with
		# coherent local noise instead of unrelated random triangles.
		var v:float=(float(uv[a].y)+float(uv[b].y)+float(uv[c].y))/3 if uv!=null and uv.size()==vertices.size() else 1.0
		var fade:=.21+.16*sin(middle.x*1.6+middle.z*1.5)
		if v<fade:continue
		if sin(middle.x*1.4+middle.z*.8)*cos(middle.z*1.1-middle.y*.5)>.84:continue
		for k in [a,b,c]:
			var p:Vector3=vertices[k]+normals[k]*.065+Vector3.UP*.025
			add_cap_vertex(st,p,normals[k],Vector2(p.x*.42,p.z*.42))
		count+=1
	if count==0:return null
	st.generate_tangents();st.index()
	return st.commit()

func build_roof_caps()->void:
	var candidates:=world.find_children("*","MeshInstance3D",true,false)
	var jade:Material=ExpeditionEasternFantasyArt.palette().jade
	var seed:=0
	for node in candidates:
		var source:=node as MeshInstance3D
		if source==ground_snow or not source.visible or source.mesh==null:continue
		if source.name.begins_with("WeatheredTileRoof") and source.mesh is BoxMesh:
			var size:Vector3=(source.mesh as BoxMesh).size
			var part:=MeshFactory.instance(self,cap_blanket(size,seed),roof_material)
			part.transform=global_transform.affine_inverse()*source.global_transform
			part.name="SnowOnGable"
			part.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			roof_caps.append(part);seed+=1
		elif source.mesh is ArrayMesh:
			for i in range(source.mesh.get_surface_count()):
				if source.get_active_material(i)!=jade:continue
				var cap:=eastern_roof_cap(source,i)
				if cap==null:continue
				var part:=MeshFactory.instance(self,cap,roof_material)
				part.transform=global_transform.affine_inverse()*source.global_transform
				part.name="SnowOnJadeRoof"
				part.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
				roof_caps.append(part)

static func tier_shape(radius:float,height:float,phase:float,snow:bool)->ArrayMesh:
	var rings:Array[Vector2]=[
		Vector2(.76,.0),Vector2(1.0,.13),Vector2(.93,.26),Vector2(.73,.43),
		Vector2(.50,.62),Vector2(.27,.83),Vector2(.008,1.0)]
	var first:int=2 if snow else 0
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const N:=28
	var rows:Array=[]
	for j in range(first,rings.size()):
		var ring:=rings[j];var row:Array=[]
		for i in range(N+1):
			var a:=TAU*float(i%N)/N
			var scallop:=1.0+.12*sin(a*7+phase)*pow(1-ring.y,.6)+.046*sin(a*11-phase*.8)
			var r:=ring.x*radius*scallop*(.93 if snow else 1.0)
			var y:=ring.y*height+.045*cos(a*7+phase)*pow(1-ring.y,.82)+(0.044 if snow else 0.0)
			row.append(Vector3(cos(a)*r,y,sin(a)*r))
		rows.append(row)
	for j in range(rows.size()-1):
		for i in range(N):
			for k in [[j,i],[j+1,i],[j,i+1],[j,i+1],[j+1,i],[j+1,i+1]]:
				var p:Vector3=rows[k[0]][k[1]]
				st.set_uv(Vector2(float(k[1])/N,float(k[0])/rows.size()))
				var tone:=.87+.09*sin(float(k[1])*1.9+phase)
				st.set_color(Color.WHITE if snow else Color(tone*.94,tone,tone*.91).srgb_to_linear())
				st.add_vertex(p)
	st.generate_normals();st.generate_tangents();st.index()
	return st.commit()

static func star_mesh()->ArrayMesh:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for sign in [-1,1]:
		var tip:=Vector3(0,0,float(sign)*.095)
		for i in range(10):
			var a:=PI*.5+TAU*float(i)/10
			var b:=PI*.5+TAU*float(i+1)/10
			var ra:=.33 if i%2==0 else .148
			var rb:=.33 if (i+1)%2==0 else .148
			var face:=[tip,Vector3(cos(a)*ra,sin(a)*ra,0),Vector3(cos(b)*rb,sin(b)*rb,0)]
			if sign>0:face.reverse()
			for p in face:
				st.set_uv(Vector2(p.x,p.y));st.set_color(Color.WHITE);st.add_vertex(p)
	st.generate_normals();st.generate_tangents();return st.commit()

func build_tree()->void:
	# Seasonally replace ONLY the fountain's visual meshes. Its existing
	# StaticBody3D, collision shape and grid-solid cell stay untouched.
	var fountain_meshes:=world.find_children("CarvedBasin*","MeshInstance3D",true,false)
	if fountain_meshes.is_empty():return
	var fountain_root:=fountain_meshes[0].get_parent() as Node3D
	if fountain_root==null or fountain_root==world:return
	var position_in_world:=to_local(fountain_root.global_position)
	for child in fountain_root.find_children("*","MeshInstance3D",true,false):remember_hide(child)
	festive_tree=MeshFactory.pivot(self,position_in_world)
	festive_tree.name="WinterFestivalTree"
	var wood:=ExpeditionRealMaterials.material("bark",Color("#72604b"))
	var brass:=MeshFactory.material(Color("#c5a05c"),.43,.68)
	var bright:=MeshFactory.glow(Color("#f3c577"),.72)
	var ornaments:=[MeshFactory.material(Color("#ab4845"),.31,.45),MeshFactory.material(Color("#d4ad65"),.34,.66),MeshFactory.material(Color("#6ca7ad"),.36,.41),MeshFactory.material(Color("#d9e0db"),.33,.38)]
	MeshFactory.cylinder(festive_tree,.20,.27,.68,Vector3(0,.35,0),wood)
	MeshFactory.cylinder(festive_tree,1.03,1.15,.22,Vector3(0,.11,0),snow_material)
	for i in range(5):
		var r:float=[1.25,1.03,.82,.59,.37][i]
		var y:float=[.63,1.36,2.01,2.62,3.18][i]
		var h:float=[1.37,1.30,1.20,1.10,.92][i]
		var n:=MeshFactory.instance(festive_tree,tier_shape(r,h,float(i)*.45,false),evergreen,Vector3(0,y,0))
		n.name="SculptedEvergreenTier"
		var cap:=MeshFactory.instance(festive_tree,tier_shape(r,h,float(i)*.45,true),frosted,Vector3(0,y,0));cap.name="SnowLadenBranch"
		var count:=7-i
		for j in range(count):
			var a:=TAU*float(j)/count+float(i)*.7
			var size:=.103-.009*i
			var p:=Vector3(cos(a)*r*.90,y+h*.165,sin(a)*r*.90)
			var ball:=SphereMesh.new();ball.radius=size;ball.height=size*2;ball.radial_segments=12;ball.rings=7
			MeshFactory.instance(festive_tree,ball,ornaments[(i+j)%ornaments.size()],p)
			MeshFactory.cylinder(festive_tree,.032,.031,.036,p+Vector3.UP*(size+.015),brass)
			MeshFactory.cylinder(festive_tree,.008,.008,.095,p+Vector3.UP*(size+.065),brass)
	# Raised garland follows the conical silhouette, a single tube mesh.
	var points:Array[Vector3]=[]
	var radii:Array[Vector2]=[]
	for i in range(100):
		var f:=float(i)/99;var a:=TAU*f*3.1
		var y:=.95+f*2.85
		var r:=1.16*(1.0-f)+.20*f+.025*sin(a*3)
		points.append(Vector3(cos(a)*r,y,sin(a)*r))
		radii.append(Vector2(.026,.026))
		if i%6==0:
			MeshFactory.sphere(festive_tree,.041,points.back(),bright)
	Art.mesh_node(festive_tree,Art.ring_mesh(points,radii,7,"plain"),brass,"ThreeDimensionalGarland")
	var star:=MeshFactory.instance(festive_tree,star_mesh(),bright,Vector3(0,4.35,0));star.name="VolumeStar"
	# Original ribbed lantern designs are part of the existing art kit.
	for i in range(4):
		var a:=float(i)*TAU/4+.4
		var p:=Vector3(cos(a)*1.02,1.22,sin(a)*1.02)
		ExpeditionEasternFantasyArt.lantern(festive_tree,p,.30,false)
	# Presents are restrained volumetric boxes; no loot or interactions.
	for i in range(4):
		var a:=float(i)*TAU/4+.2
		var p:=Vector3(cos(a)*.70,.22,sin(a)*.70)
		var box:=MeshFactory.pivot(festive_tree,p);box.rotation.y=a*.45
		MeshFactory.box(box,Vector3(.34,.32,.32),Vector3.ZERO,ornaments[i%ornaments.size()])
		MeshFactory.box(box,Vector3(.08,.33,.33),Vector3.ZERO,brass)
		MeshFactory.box(box,Vector3(.35,.33,.08),Vector3.ZERO,brass)
		MeshFactory.merge_visuals(box)
	var light:=OmniLight3D.new();light.light_color=Color("#efc184");light.light_energy=.55;light.omni_range=6.0;light.shadow_enabled=false
	festive_tree.add_child(light);light.position.y=2.2
	MeshFactory.merge_visuals(festive_tree)

func build_particles(platform:String)->void:
	var multi:=MultiMesh.new();multi.transform_format=MultiMesh.TRANSFORM_3D
	var flake:=SphereMesh.new();flake.radius=.049;flake.height=.098;flake.radial_segments=6;flake.rings=3
	multi.mesh=flake
	multi.instance_count=particle_budget("ultra",platform)
	flake_cloud=MultiMeshInstance3D.new();flake_cloud.name="VolumeSnowflakes";flake_cloud.multimesh=multi
	var white:=MeshFactory.material(Color("#e6f4ff"),.95)
	white.emission_enabled=true;white.emission=Color("#dce8f3");white.emission_energy_multiplier=.23
	flake_cloud.material_override=white;flake_cloud.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(flake_cloud)
	anchors.resize(multi.instance_count);speeds.resize(multi.instance_count);sizes.resize(multi.instance_count);flake_positions.resize(multi.instance_count)
	var rng:=RandomNumberGenerator.new();rng.seed=481776
	for i in range(multi.instance_count):
		anchors[i]=Vector3(rng.randf_range(-SNOW_RADIUS,SNOW_RADIUS),rng.randf_range(0,SNOW_HEIGHT),rng.randf_range(-SNOW_RADIUS,SNOW_RADIUS))
		speeds[i]=rng.randf_range(.62,1.28);sizes[i]=rng.randf_range(.35,.94)
	set_quality(tier_id,platform)
	update_flakes(0,default_center)

func set_quality(tier:String,platform:String="")->void:
	tier_id=tier if tier in TIERS else "balanced"
	var actual_platform:=OS.get_name() if platform.is_empty() else platform
	platform_id=actual_platform
	mobile_platform=platform_mobile(actual_platform)
	if not is_instance_valid(flake_cloud):return
	flake_count=mini(flake_cloud.multimesh.instance_count,particle_budget(tier_id,actual_platform))
	flake_cloud.multimesh.visible_instance_count=flake_count

func update_flakes(delta:float,center:Vector3)->void:
	if not is_instance_valid(flake_cloud):return
	particle_time+=maxf(0,delta)
	for i in range(flake_count):
		var a:=anchors[i];var speed:=speeds[i]
		var x:=center.x+fposmod(a.x+particle_time*.36+sin(particle_time*.73+i)*.44-center.x+SNOW_RADIUS,SNOW_RADIUS*2)-SNOW_RADIUS
		var z:=center.z+fposmod(a.z+particle_time*.15+cos(particle_time*.85+i*.57)*.37-center.z+SNOW_RADIUS,SNOW_RADIUS*2)-SNOW_RADIUS
		var y:=world.ground_height(Vector3(x,0,z))+.32+fposmod(a.y-particle_time*speed,SNOW_HEIGHT)
		var p:=Vector3(x,y,z);flake_positions[i]=p
		var s:=sizes[i]
		var basis:=Basis.from_euler(Vector3(particle_time*.75+i*.12,particle_time*.35,i*.19)).scaled(Vector3(s,s*.75,s))
		flake_cloud.multimesh.set_instance_transform(i,Transform3D(basis,p))

func _process(delta:float)->void:
	var actual_tier:=str(world.get_meta("graphics_tier",tier_id)) if is_instance_valid(world) else tier_id
	if actual_tier in TIERS and actual_tier!=tier_id:
		# The game controller owns this meta and all its normal budgets.
		# Observe changes only; re-hide seasonal grass while remembering
		# the controller's latest desired visibility for exact restoration.
		set_quality(actual_tier,platform_id)
	for entry in hidden:
		if not entry.vegetation:continue
		var obj:Variant=entry.node.get_ref()
		if not is_instance_valid(obj):continue
		var instances:int=obj.multimesh.visible_instance_count if obj.multimesh!=null else -2
		# A controller may reapply the same tier. Only count changes or an
		# explicit visible=true reveal a new intended state, not our own
		# hidden=false value on every frame.
		if obj.visible or instances!=int(entry.instances):
			entry.visible=obj.visible
			entry.instances=instances
			obj.hide()
	step_accumulator+=maxf(0,delta)
	if step_accumulator<.05:return
	var center:=default_center
	var camera:=get_viewport().get_camera_3d()
	if is_instance_valid(camera):center=to_local(camera.global_position)
	update_flakes(step_accumulator,center);step_accumulator=0.0

func build(area:ExpeditionDungeon,region:String,tier:String,platform:String)->void:
	world=area;region_id=region
	var requested:=str(world.get_meta("graphics_tier",tier))
	tier_id=requested if requested in TIERS else "balanced"
	var arrival:=ExpeditionFrontier.ARRIVAL if region=="frontier" else ExpeditionMoonwood.ARRIVAL_MOON
	default_center=ExpeditionDungeon.cell_position(arrival)
	snow_material=snow_surface(Color("#e4edf1"))
	roof_material=snow_surface(Color("#ebf3f5"))
	frosted=snow_surface(Color("#d7e5eb"))
	evergreen=MeshFactory.material(Color("#3a6e57"),.88,0,fine_grain());evergreen.vertex_color_use_as_albedo=true
	evergreen.cull_mode=BaseMaterial3D.CULL_DISABLED;evergreen.normal_enabled=true;evergreen.normal_texture=micro_normal()
	# Suppress dense summery grass only; other plants, resources, roots
	# and all interactable physics remain completely intact.
	for visual in world.find_children("*","MultiMeshInstance3D",true,false):
		if visual.has_meta("vegetation_kind"):remember_hide(visual,true)
	build_ground();build_roof_caps();build_tree()
	build_particles(OS.get_name() if platform.is_empty() else platform)
