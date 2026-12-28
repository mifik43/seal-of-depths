class_name ExpeditionWilds
extends ExpeditionFrontier
## Wide open, three-biome training region. Fixed grid matches all substantive
## obstacles; decorative perimeter hills and vegetation remain out of paths.
const WILD_SIZE:=ExpeditionBuildRules.WORLD_SIZE
const WILD_ARRIVAL:=Vector2i(4,14)
const SPAWNS:={
	"wolf":[Vector2i(12,7),Vector2i(15,9),Vector2i(12,10),Vector2i(17,6),Vector2i(38,7),Vector2i(42,8),Vector2i(46,6)],
	"bog":[Vector2i(15,21),Vector2i(18,23),Vector2i(22,21),Vector2i(21,25),Vector2i(30,37),Vector2i(34,38),Vector2i(32,32)],
	"bandit":[Vector2i(28,9),Vector2i(31,11),Vector2i(29,15),Vector2i(55,23),Vector2i(57,25),Vector2i(56,28)]
}
const DISCOVERY_CELLS:={"grove":Vector2i(13,8),"marsh":Vector2i(18,20),"ruins":Vector2i(29,12),"ridge":Vector2i(43,7),"quarry":Vector2i(52,6),"south":Vector2i(36,36)}
var field_mobs:Array[ExpeditionWildMob]=[]
var world_rng:=RandomNumberGenerator.new()
var soil:Material
var landscape_body:StaticBody3D
var structures:Dictionary={}
var preview:MeshInstance3D
var field_env:Environment
var clock_last:int=-1
var settlers:Dictionary={}
var settler_phase:=0.0

func build()->void:
	world_rng.seed=47363
	grid.region=Rect2i(Vector2i.ZERO,WILD_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	wall_mat=MeshFactory.material(Color("#a5a097"),0.94,0,stone_tex)
	wood_mat=MeshFactory.material(Color("#795b3e"),0.94,0,timber_tex)
	stone_mat=MeshFactory.material(Color("#90938c"),0.98,0,stone_tex)
	bronze_mat=MeshFactory.material(Color("#bba26c"),0.51,0.5)
	magic_mat=MeshFactory.glow(Color("#b8e4d6"),0.7)
	foliage=MeshFactory.material(Color("#49764a"),0.98)
	soil=ExpeditionScenery.natural_trail()
	# Photogrammetric terrain with large-scale natural colour variation.
	build_landscape()
	# Boundaries are physical low rock ridges with scenic terrain beyond.
	for y in range(WILD_SIZE.y):
		for x in range(WILD_SIZE.x):
			if x==0 or x==60 or y==0 or y==42:
				grid.set_point_solid(Vector2i(x,y),true)
	for entry in [[Vector3(0,1.6,84),Vector3(1.5,3.2,172)],[Vector3(240,1.6,84),Vector3(1.5,3.2,172)],[Vector3(120,1.6,0),Vector3(244,3.2,1.5)],[Vector3(120,1.6,168),Vector3(244,3.2,1.5)]]:
		var barrier:=MeshFactory.solid_box(self,entry[1],entry[0],stone_mat)
		(barrier.get_child(0) as MeshInstance3D).hide()
	for i in range(32):
		var angle:=float(i)*TAU/32.0
		var radius:=world_rng.randf_range(12,25)
		var pos:=Vector3(120+cos(angle)*143,-3.0,84+sin(angle)*105)
		ExpeditionScenery.mountain(self,pos,radius*1.35,radius*.92,64701+i*31,false)
	# Curving paths through a camp and three distinct destinations.
	path([Vector3(8,0.02,56),Vector3(24,0.02,56),Vector3(45,0.02,43),Vector3(56,0.02,33),Vector3(78,0.02,41),Vector3(116,0.02,48)],2.9)
	path([Vector3(24,0.025,56),Vector3(43,0.025,66),Vector3(60,0.025,78),Vector3(74,0.025,81)],2.5)
	path([Vector3(116,0.026,48),Vector3(148,0.026,46),Vector3(168,0.026,28),Vector3(205,0.026,25)],2.8)
	path([Vector3(74,0.027,81),Vector3(100,0.027,112),Vector3(143,0.027,144),Vector3(190,0.027,128),Vector3(222,0.027,112)],2.8)
	for c in ExpeditionBuildRules.TREES:
		broadleaf(c)
	for c in ExpeditionBuildRules.ROCKS:
		boulder(c)
	for c in ExpeditionBuildRules.CRATES:
		crate(c)
	# Shallow lake: no invisible shortcut; a low shoreline matches its grid.
	for y in range(22,25):
		for x in range(15,18):
			grid.set_point_solid(Vector2i(x,y),true)
	var water_mat:=ExpeditionScenery.water_material()
	MeshFactory.cylinder(self,6.1,6.1,0.035,Vector3(64,0.035,92),water_mat)
	for y in range(22,25):
		for x in range(15,18):
			var c:=Vector2i(x,y)
			var body:=MeshFactory.solid_box(self,Vector3(3.95,0.48,3.95),cell_position(c)+Vector3(0,0.24,0),stone_mat)
			(body.get_child(0) as MeshInstance3D).hide()
	# Lookout camp, awning, lanterns and inhabited settlements.
	tent(Vector2i(3,12))
	tent(Vector2i(6,12))
	npc(Vector2i(5,14),"hunter","Эрвин · охотничьи задания",Color("#56734b"),Vector3(0.5,0,0))
	npc(Vector2i(6,15),"merchant","Мира · караван",Color("#836b51"),Vector3.ZERO)
	service(Vector2i(3,14),"exit_wilds","Развилка · Гавань / Катакомбы")
	service(Vector2i(4,13),"camp","Костёр · отдых")
	service(Vector2i(6,13),"altar","Полевое ремесло")
	for id in DISCOVERY_CELLS:
		service(DISCOVERY_CELLS[id],"discover:"+id,ExpeditionState.LOCATIONS[id])
	# Stone arches and collapsed watchtower, not a row of cubes.
	var tower:=MeshFactory.pivot(self,ground_point(Vector2i(30,13)))
	grid.set_point_solid(Vector2i(30,13),true)
	var stone_body:=MeshFactory.solid_box(tower,Vector3(2.4,4.0,2.4),Vector3(0,2,0),stone_mat)
	(stone_body.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(tower,1.9,2.2,5.0,Vector3(0,2.5,0),wall_mat)
	for j in range(8):
		var rad:=float(j)*TAU/8
		MeshFactory.box(tower,Vector3(0.65,0.65,0.6),Vector3(cos(rad)*1.6,5.23,sin(rad)*1.6),wall_mat,Vector3(0,-rad,0))
	npc(Vector2i(37,14),"settler","Леона · мастер лагеря",Color("#98764f"),Vector3.ZERO)
	service(Vector2i(38,14),"build_plot","Северный участок · строительство")
	service(Vector2i(58,19),"enter_highlands","Северный перевал · путь в горы")
	service(Vector2i(8,29),"build_plot","Южный участок · строительство")
	service(Vector2i(35,35),"camp","Южный костёр")
	for id in ExpeditionResources.WILD_NODES:
		add_resource(id,ground_point(ExpeditionResources.WILD_NODES[id][1]))
	grass_clumps()
	ExpeditionGroundCover.build(self,221462,[
		[Vector2(8,56),Vector2(24,56),Vector2(45,43),Vector2(56,33),Vector2(78,41),Vector2(116,48)],
		[Vector2(24,56),Vector2(43,66),Vector2(60,78),Vector2(74,81)],
		[Vector2(116,48),Vector2(148,46),Vector2(168,28),Vector2(205,25)],
		[Vector2(74,81),Vector2(100,112),Vector2(143,144),Vector2(190,128),Vector2(222,112)]],
		[Rect2(8,40,28,30),Rect2(140,46,24,24)],false,false)
	environment_outside()
	for child in get_children():
		if child is WorldEnvironment:
			field_env=child.environment
	apply_daylight(480)
	for kind in SPAWNS:
		for cell in SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new()
			add_child(mob)
			mob.setup(kind,cell,self)
			field_mobs.append(mob)

func apply_daylight(minutes:int)->void:
	var minute:int=minutes%1440
	if minute==clock_last or not is_instance_valid(daylight):
		return
	clock_last=minute
	ExpeditionAtmosphere.exterior(field_env,daylight,minute)

func terrain_height(x:float,z:float)->float:
	# Gentle hills and a wooded ridgeline. A smooth mask protects the
	# arrival and caravan camp, the lake, and both build plots completely.
	var hill:=1.4+1.24*sin(x*.036+z*.024)+.82*cos(z*.061-x*.014)+.55*sin((x+z)*.081)
	hill+=2.65*exp(-pow((x-180.0)/29,2.0)-pow((z-35.0)/25,2.0))
	hill+=1.80*exp(-pow((x-114.0)/31,2.0)-pow((z-83.0)/29,2.0))
	var f:=smoothstep(35.0,56.0,x)*smoothstep(12.0,26.0,Vector2(x-64,z-92).length())
	var near_edge:=minf(minf(x,240.0-x),minf(z,168.0-z))
	f*=smoothstep(3.0,12.0,near_edge)
	for r in ExpeditionBuildRules.PLOTS:
		var low:=Vector2(r.position)*CELL-Vector2(2,2)
		var high:=Vector2(r.end)*CELL-Vector2(2,2)
		var outside:=Vector2(maxf(maxf(low.x-x,x-high.x),0.0),maxf(maxf(low.y-z,z-high.y),0.0)).length()
		f*=smoothstep(2.0,10.0,outside)
	# Keep physical sign/return points and the traversable first road flat.
	f*=smoothstep(2.2,9.0,Vector2(x-228,z-76).length())
	return maxf(-.19,hill)*f

func ground_height(pos:Vector3)->float:
	return terrain_height(pos.x,pos.z)

func ground_point(c:Vector2i)->Vector3:
	var p:=cell_position(c);p.y=ground_height(p);return p

func build_landscape()->void:
	var verts:=PackedVector3Array()
	var normals:=PackedVector3Array()
	var tangents:=PackedFloat32Array()
	var uvs:=PackedVector2Array()
	var indices:=PackedInt32Array()
	var nx:=123;var nz:=87
	for iz in range(nz):
		for ix in range(nx):
			var x:=float(ix*2)-2;var z:=float(iz*2)-2
			var h:=terrain_height(x,z)
			verts.append(Vector3(x,h,z))
			var dx:=(terrain_height(x+.25,z)-terrain_height(x-.25,z))*.5/.25
			var dz:=(terrain_height(x,z+.25)-terrain_height(x,z-.25))*.5/.25
			normals.append(Vector3(-dx,1,-dz).normalized())
			var tangent:=Vector3(1,dx,0).normalized()
			tangents.append_array(PackedFloat32Array([tangent.x,tangent.y,tangent.z,1.0]))
			uvs.append(Vector2(x*.25,z*.25))
	for iz in range(nz-1):
		for ix in range(nx-1):
			var i:=iz*nx+ix;indices.append_array(PackedInt32Array([i,i+1,i+nx,i+1,i+nx+1,i+nx]))
	var arrays:Array=[];arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=verts;arrays[Mesh.ARRAY_NORMAL]=normals
	arrays[Mesh.ARRAY_TANGENT]=tangents;arrays[Mesh.ARRAY_TEX_UV]=uvs
	arrays[Mesh.ARRAY_INDEX]=indices
	var mesh:=ArrayMesh.new();mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	landscape_body=StaticBody3D.new();landscape_body.name="RollingLandscapeCollider"
	landscape_body.collision_layer=1;landscape_body.collision_mask=0;add_child(landscape_body)
	MeshFactory.instance(landscape_body,mesh,ExpeditionScenery.natural_ground()).name="RollingWoodlandTerrain"
	var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
	shape.backface_collision=true
	var collider:=CollisionShape3D.new();collider.shape=shape;landscape_body.add_child(collider)

func npc(c:Vector2i,id:String,caption:String,tint:Color,drift:Vector3)->void:
	super.npc(c,id,caption,tint,drift)
	var info:Dictionary=npcs[id]
	info.node.position.y=ground_height(info.node.position)
	info.home=info.node.position;info.entry.pos=info.node.position

func service(c:Vector2i,id:String,caption:String)->void:
	super.service(c,id,caption)
	var rec:Dictionary=interactables.back()
	var node:Node3D=get_child(get_child_count()-1)
	node.position.y=ground_height(node.position);rec.pos=node.position

func path(points:Array,width:float)->void:
	var curve:=Curve3D.new();curve.bake_interval=.75
	for p in points:curve.add_point(p)
	var baked:=curve.get_baked_points()
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(baked.size()-1):
		var a:Vector3=baked[i];var b:Vector3=baked[i+1]
		var side:=Vector3(-(b.z-a.z),0,b.x-a.x).normalized()*width*.5
		var verts:=[a-side,a+side,b+side,a-side,b+side,b-side]
		var uvs:=[Vector2(0,i*.22),Vector2(1,i*.22),Vector2(1,(i+1)*.22),Vector2(0,i*.22),Vector2(1,(i+1)*.22),Vector2(0,(i+1)*.22)]
		for j in range(6):
			var v:Vector3=verts[j];v.y=ground_height(v)+.065
			st.set_normal(Vector3.UP);st.set_uv(uvs[j]);st.add_vertex(v)
	var mesh:=st.commit();MeshFactory.instance(self,mesh,soil).name="ContouredEarthTrail"

func broadleaf(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c))
	var h:=world_rng.randf_range(3.8,5.8)
	var body:=MeshFactory.solid_box(n,Vector3(0.68,h,0.68),Vector3(0,h/2,0),wood_mat)
	(body.get_child(0) as MeshInstance3D).hide()
	ExpeditionScenery.contact(n,self,n.position,1.12,.91)
	ExpeditionScenery.tree(n,h,wood_mat,c.x*139+c.y*53+47363)
	if posmod(c.x*19+c.y*31,5)==0:
		ExpeditionScannedProps.spawn(n,"fern",Vector3(.88,0,.68),Vector3(1.38,.54,1.30),float(c.x+c.y)*.37)
	register_structure(c,"tree",n,true)

func boulder(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c))
	var b:=MeshFactory.solid_box(n,Vector3(2.7,1.7,2.45),Vector3(0,0.85,0),stone_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	if posmod(c.x*19+c.y*31,3)==0:
		ExpeditionScannedProps.spawn(n,"boulder",Vector3.ZERO,Vector3(2.65,1.65,2.38),float(c.x+c.y)*.23)
		# Preserve the old world RNG sequence (resource/camp placements).
		for i in range(3):world_rng.randf_range(.85,1.28)
	else:
		for i in range(3):
			var mesh:=MeshFactory.rugged_rock(n,world_rng.randf_range(0.85,1.28),Vector3((i-1)*0.62,0.63+0.13*i,0.24*i),stone_mat,Vector3(1.15,0.83,0.95),c.x+c.y+i)
			mesh.rotation=Vector3(0.4*i,0.7*i,0.16*i)
	ExpeditionScenery.contact(n,self,n.position,1.56,1.0)
	register_structure(c,"rock",n,true)

func tent(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c))
	var fabric:=MeshFactory.material(Color("#ad9871"),0.91,0,timber_tex)
	var b:=MeshFactory.solid_box(n,Vector3(3.0,2.0,3.0),Vector3(0,1,0),wood_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	for side in [-1,1]:
		MeshFactory.box(n,Vector3(2.25,0.08,3.8),Vector3(side*0.94,1.55,0),fabric,Vector3(0,0,-side*0.63))
		for z in [-1.6,1.6]:
			MeshFactory.cylinder(n,0.055,0.075,2.18,Vector3(side*1.35,1.09,z),wood_mat)
	MeshFactory.cylinder(n,0.08,0.10,3.2,Vector3(0,1.6,0),wood_mat,Vector3(PI/2,0,0))

func grass_clumps()->void:
	# Several thousand small tufts in spatial chunks, instead of a few sparse
	# triangular sticks. Frustum/chunk-distance culling bounds phone cost.
	# Each chunk reuses one mesh/material; walkable paths stay clear.
	var group:=Node3D.new();group.name="SwayingGrassTufts";add_child(group)
	var blade:=ExpeditionScenery.grass_mesh()
	var mat:=ExpeditionScenery.grass_material()
	var rng:=RandomNumberGenerator.new();rng.seed=221461
	var paths:Array=[
		[Vector2(8,56),Vector2(24,56),Vector2(45,43),Vector2(56,33),Vector2(78,41),Vector2(116,48)],
		[Vector2(24,56),Vector2(43,66),Vector2(60,78),Vector2(74,81)],
		[Vector2(116,48),Vector2(148,46),Vector2(168,28),Vector2(205,25)],
		[Vector2(74,81),Vector2(100,112),Vector2(143,144),Vector2(190,128),Vector2(222,112)]
	]
	const SIDE:=20
	for cz in range(0,164,SIDE):
		for cx in range(0,236,SIDE):
			var positions:Array[Transform3D]=[]
			var colors:Array[Color]=[]
			for z in range(cz+1,mini(cz+SIDE,164),2):
				for x in range(cx+1,mini(cx+SIDE,236),2):
					# Two irregular blades per patch, more varied scale near
					# the camera rather than uniform dark spikes.
					for j in range(2):
						var p:=Vector3(float(x)+rng.randf_range(-.85,.85),0,float(z)+rng.randf_range(-.85,.85))
						var cell:=world_cell(p)
						if not grid.is_in_boundsv(cell) or grid.is_point_solid(cell):continue
						if p.x<5 or p.z<4 or p.x>235 or p.z>163:continue
						var pt:=Vector2(p.x,p.z)
						var paved:=false
						for path_points in paths:
							for k in range(path_points.size()-1):
								var nearest:=Geometry2D.get_closest_point_to_segment(pt,path_points[k],path_points[k+1])
								if nearest.distance_to(pt)<1.9:paved=true;break
							if paved:break
						if paved:continue
						# Less growth on heavily trafficked camp floor, but
						# still a natural density just outside the settlement.
						if pt.distance_to(Vector2(22,56))<7 or pt.distance_to(Vector2(150,56))<6:continue
						var chance:=.72+.24*sin(p.x*.17)*cos(p.z*.13)
						if rng.randf()>chance:continue
						p.y=ground_height(p)+.015
						var size:=rng.randf_range(.60,1.30)
						var basis:=Basis(Vector3.UP,rng.randf_range(0,TAU)).scaled(Vector3(size,rng.randf_range(.48,1.25),size))
						positions.append(Transform3D(basis,p))
						colors.append(Color("#6d8050").lerp(Color("#b5aa71"),rng.randf()*.70))
			if positions.is_empty():continue
			var mm:=MultiMesh.new();mm.transform_format=MultiMesh.TRANSFORM_3D;mm.use_colors=true;mm.mesh=blade
			# Put transforms in chunk-local coordinates so renderer can cull
			# the whole bounded patch rather than the whole 240m region.
			# Stable Fisher-Yates distribution avoids low-tier visible prefix forming
			# unnaturally empty strips within every chunk.
			var shuffle_rng:=RandomNumberGenerator.new();shuffle_rng.seed=221461+cx*137+cz*43
			for i in range(positions.size()-1,0,-1):
				var j:=shuffle_rng.randi_range(0,i)
				var tp:=positions[i];positions[i]=positions[j];positions[j]=tp
				var tc:=colors[i];colors[i]=colors[j];colors[j]=tc
			mm.instance_count=positions.size()
			var center:=Vector3(float(cx)+SIDE*.5,0,float(cz)+SIDE*.5)
			for i in range(positions.size()):
				var t:=positions[i];t.origin-=center
				mm.set_instance_transform(i,t);mm.set_instance_color(i,colors[i])
			var holder:=MultiMeshInstance3D.new();holder.multimesh=mm;holder.material_override=mat
			holder.name="GrassPatch_%d_%d"%[cx,cz]
			holder.set_meta("vegetation_kind","grass")
			holder.position=center
			holder.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			holder.visibility_range_end=54.0
			holder.visibility_range_end_margin=7.0
			group.add_child(holder)

func crate(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,ground_point(c))
	MeshFactory.solid_box(n,Vector3(1.0,0.9,1.0),Vector3(0,0.45,0),wood_mat)
	for x in [-0.38,0.38]:
		MeshFactory.box(n,Vector3(0.12,0.98,1.05),Vector3(x,0.45,0),bronze_mat)
	register_structure(c,"crate",n,true)

func register_structure(c:Vector2i,kind:String,n:Node3D,natural:bool)->void:
	var def:Dictionary=ExpeditionBuildRules.NATURAL[kind] if natural else ExpeditionBuildRules.BLUEPRINTS[kind]
	structures[ExpeditionBuildRules.cell_key(c)]={"kind":kind,"cell":c,"node":n,"hp":def.hp,"natural":natural}

func remove_structure(key:String)->void:
	if not structures.has(key):
		return
	var rec:Dictionary=structures[key]
	structures.erase(key)
	grid.set_point_solid(rec.cell,false)
	var node:Node3D=rec.node
	# Disable collisions immediately, remove visual after impact.
	for body in node.find_children("*","StaticBody3D",true,false):
		body.collision_layer=0
	var tween:=node.create_tween()
	tween.tween_property(node,"scale",Vector3(0.15,0.12,0.15),0.20)
	tween.tween_callback(node.queue_free)

func sync_construction(s:ExpeditionState)->void:
	for key in s.world_destroyed:
		if structures.has(key):
			var rec:Dictionary=structures[key]
			grid.set_point_solid(rec.cell,false)
			rec.node.free()
			structures.erase(key)
	for key in s.buildings:
		if not structures.has(key):
			spawn_building(s.buildings[key],ExpeditionBuildRules.parse_cell(key))

func spawn_building(kind:String,c:Vector2i)->void:
	var n:=MeshFactory.pivot(self,ground_point(c))
	var def:Dictionary=ExpeditionBuildRules.BLUEPRINTS[kind]
	grid.set_point_solid(c,def.solid)
	match kind:
		"floor":
			MeshFactory.box(n,Vector3(3.75,0.12,3.75),Vector3(0,0.06,0),wood_mat)
			for i in range(7):
				MeshFactory.box(n,Vector3(0.025,0.025,3.8),Vector3(-1.5+i*0.5,0.135,0),bronze_mat)
		"wall":
			MeshFactory.solid_box(n,Vector3(3.8,2.4,0.65),Vector3(0,1.2,0),wall_mat)
			for y in [0.2,1.2,2.2]:
				MeshFactory.box(n,Vector3(3.85,0.16,0.70),Vector3(0,y,0),stone_mat)
		"fence":
			var body:=MeshFactory.solid_box(n,Vector3(3.8,1.52,0.34),Vector3(0,0.76,0),wood_mat)
			(body.get_child(0) as MeshInstance3D).hide()
			for i in range(7):
				MeshFactory.cylinder(n,0.04,0.16,1.55,Vector3(-1.5+i*0.5,0.775,0),wood_mat)
			MeshFactory.box(n,Vector3(3.85,0.14,0.23),Vector3(0,0.6,0),wood_mat)
		"campfire":
			for i in range(8):
				var a:=float(i)*TAU/8
				MeshFactory.sphere(n,0.17,Vector3(cos(a)*0.45,0.16,sin(a)*0.45),stone_mat)
			MeshFactory.cylinder(n,0.04,0.25,0.6,Vector3(0,0.43,0),MeshFactory.glow(Color("#ff9a4f"),2.0))
			var light:=OmniLight3D.new()
			light.light_color=Color("#ffb96a")
			light.light_energy=1.3
			light.omni_range=6
			n.add_child(light)
			interactables.append({"id":"built_camp:"+ExpeditionBuildRules.cell_key(c),"pos":n.position,"title":"Построенный костёр · отдых"})
		"tent":
			var fabric:=MeshFactory.material(Color("#9c8862"),0.94)
			MeshFactory.solid_box(n,Vector3(2.6,1.55,2.5),Vector3(0,0.77,0),wood_mat).get_child(0).hide()
			for side in [-1,1]:
				MeshFactory.box(n,Vector3(2.12,0.12,3.2),Vector3(side*0.9,1.35,0),fabric,Vector3(0,0,-side*0.7))
		"sawmill":
			MeshFactory.solid_box(n,Vector3(2.5,0.82,1.3),Vector3(0,0.41,0),wood_mat)
			for x in [-0.75,0.65]:
				MeshFactory.cylinder(n,0.18,0.18,1.75,Vector3(x,0.99,0),wood_mat,Vector3(PI/2,0,0))
			MeshFactory.box(n,Vector3(1.35,0.08,0.22),Vector3(0,1.13,-0.42),bronze_mat)
		"forge":
			MeshFactory.solid_box(n,Vector3(1.8,1.25,1.65),Vector3(0,0.63,0),wall_mat)
			MeshFactory.box(n,Vector3(1.45,0.13,1.28),Vector3(0,1.33,0),MeshFactory.glow(Color("#ed874b"),1.1))
			MeshFactory.cylinder(n,0.35,0.42,1.4,Vector3(0.55,1.9,0.35),wall_mat)
			MeshFactory.box(n,Vector3(0.85,0.20,0.46),Vector3(-0.25,1.53,-0.52),bronze_mat)
		"storehouse":
			var blocker:=MeshFactory.solid_box(n,Vector3(1.7,.78,1.12),Vector3(0,.39,0),wood_mat)
			blocker.get_child(0).hide()
			var chest:=MeshFactory.pivot(n)
			chest.scale=Vector3(1.27,1.17,1.27)
			ExpeditionChestModel.build(chest,wood_mat,bronze_mat,false,false,false)
		"cookpot":
			for i in range(3):
				var a:=float(i)*TAU/3
				MeshFactory.cylinder(n,0.05,0.06,1.5,Vector3(cos(a)*0.4,0.78,sin(a)*0.4),wood_mat,Vector3(sin(a)*0.18,0,-cos(a)*0.18))
			MeshFactory.cylinder(n,0.44,0.29,0.38,Vector3(0,0.82,0),stone_mat)
			MeshFactory.sphere(n,0.27,Vector3(0,0.22,0),MeshFactory.glow(Color("#ff994a"),1.1),Vector3(1.0,0.7,1.0))
		"lumberyard":
			MeshFactory.solid_box(n,Vector3(2.4,.74,1.66),Vector3(0,.37,0),wood_mat)
			for i in range(5):
				var z:float=-.67+float(i)*.33
				MeshFactory.cylinder(n,.15,.19,2.38,Vector3(-.12,.87,z),wood_mat,Vector3(0,0,PI/2))
				MeshFactory.cylinder(n,.136,.136,.028,Vector3(1.09,.87,z),bronze_mat,Vector3(0,0,PI/2))
			for x in [-1.12,1.12]:
				MeshFactory.box(n,Vector3(.14,1.72,.14),Vector3(x,.86,-.87),wood_mat)
			MeshFactory.box(n,Vector3(2.75,.15,1.8),Vector3(0,1.67,-.23),wood_mat,Vector3(.19,0,0))
		"quarry":
			MeshFactory.solid_box(n,Vector3(2.6,.38,1.9),Vector3(0,.19,0),stone_mat)
			for i in range(7):
				var x:float=-.83+float(i%3)*.8
				var z:float=-.64+float(i/3)*.65
				MeshFactory.rugged_rock(n,.45,Vector3(x,.66,z),stone_mat,Vector3(1.0,.8,1.1),763+i)
			MeshFactory.box(n,Vector3(.22,.22,1.65),Vector3(.7,1.0,.2),wood_mat,Vector3(.26,0,0))
		"farm":
			var earth:=MeshFactory.material(Color("#4b3426"),.98)
			var leaves:=MeshFactory.material(Color("#68a052"),.95)
			var blooms:=MeshFactory.material(Color("#ded5a8"),.9)
			MeshFactory.box(n,Vector3(3.1,.19,2.9),Vector3(0,.06,0),earth)
			for x in [-1.12,-.38,.38,1.12]:
				for z in [-.95,-.31,.31,.95]:
					MeshFactory.cylinder(n,.02,.025,.32,Vector3(x,.28,z),leaves)
					for side in [-1,1]:
						MeshFactory.leaf(n,Vector3(x,.34,z),float(side)*PI/2,.27,.11,leaves)
					MeshFactory.sphere(n,.06,Vector3(x,.47,z),blooms)
			for x in [-1.54,1.54]:
				MeshFactory.box(n,Vector3(.13,.21,3.0),Vector3(x,.12,0),wood_mat)
			for z in [-1.44,1.44]:
				MeshFactory.box(n,Vector3(3.15,.21,.13),Vector3(0,.12,z),wood_mat)
	if kind in ["sawmill","forge","cookpot","storehouse"]:
		interactables.append({"id":("built_store:" if kind=="storehouse" else "built_station:")+ExpeditionBuildRules.cell_key(c),"pos":n.position,"title":str(def.name)+" · использовать"})
	register_structure(c,kind,n,false)

func strike_structure(key:String,damage:int,s:ExpeditionState)->String:
	if not structures.has(key):
		return ""
	var rec:Dictionary=structures[key]
	if rec.natural:
		var tool:=ExpeditionResources.natural_tool(rec.kind)
		if tool!="" and s.quantity(tool)==0:return "Нужен инструмент: "+ExpeditionResources.TOOLS[tool]
	rec.hp=maxi(0,int(rec.hp)-maxi(1,damage))
	var def:Dictionary=ExpeditionBuildRules.NATURAL[rec.kind] if rec.natural else ExpeditionBuildRules.BLUEPRINTS[rec.kind]
	if rec.hp>0:
		return "%s · прочность %d/%d"%[def.name,rec.hp,def.hp]
	var success:bool=s.break_natural(rec.cell) if rec.natural else s.demolish(rec.cell)
	if not success:
		rec.hp=1
		return "Сначала освободи склад или рюкзак и отмени назначение жителя; объект пока нельзя разобрать."
	for i in range(interactables.size()-1,-1,-1):
		if interactables[i].id in ["built_camp:"+key,"built_station:"+key,"built_store:"+key]:
			interactables.remove_at(i)
	remove_structure(key)
	return def.name+" разрушен"+(" · материал в рюкзаке" if rec.natural else " · участок свободен")

func legal_location(c:Vector2i,s:ExpeditionState,kind:String,player_pos:Vector3)->bool:
	if not grid.is_in_boundsv(c) or grid.is_point_solid(c) or not s.can_build(kind,c):
		return false
	var p:=cell_position(c)
	if Vector2(p.x-player_pos.x,p.z-player_pos.z).length()<2.4 or p.distance_to(player_pos)>7:
		return false
	for mob in field_mobs:
		if mob.live and mob.position.distance_to(p)<2.5:
			return false
	for item in interactables:
		if item.pos.distance_to(p)<2.5:
			return false
	return true

func show_preview(c:Vector2i,valid:bool)->void:
	if not is_instance_valid(preview):
		preview=MeshFactory.box(self,Vector3(3.7,0.12,3.7),Vector3.ZERO,MeshFactory.material(Color("#a6e3aa")))
	preview.show()
	preview.position=cell_position(c)+Vector3(0,0.08,0)
	var mat:=preview.material_override as StandardMaterial3D
	mat.albedo_color=Color(0.2,0.95,0.4,0.45) if valid else Color(0.95,0.2,0.2,0.45)
	mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA

func hide_preview()->void:
	if is_instance_valid(preview):
		preview.hide()

## Residents are rebuilt only when the roster changes, never every game tick.
func sync_settlers(s:ExpeditionState)->void:
	for home in settlers.keys():
		if not s.settlement.workers.has(home):
			settlers[home].node.queue_free()
			settlers.erase(home)
	for home in s.settlement.workers:
		var resident:Dictionary=s.settlement.workers[home]
		var working:bool=resident.work!=""
		var anchor:=ExpeditionBuildRules.parse_cell(resident.work if working else home)
		if not settlers.has(home):
			var node:=MeshFactory.pivot(self)
			var style:="npc:resident2" if resident.name in ["Агата","Дарина","Нина","Рада"] else "npc:resident"
			var colors:=[Color("#98734d"),Color("#627e66"),Color("#927071"),Color("#687e91")]
			var rig:=MeshFactory.humanoid(node,style,colors[ExpeditionSettlement.NAMES.find(resident.name)%colors.size()],steel_tex)
			var caption:=marker(node,resident.name)
			settlers[home]={"node":node,"parts":rig,"label":caption,"working":false,"phase":float(settlers.size())}
		var info:Dictionary=settlers[home]
		var pos:=ground_point(anchor)
		info.node.position=pos+Vector3(0,0,1.65)
		# Stand on the edge of a cell next to the work prop, not inside it.
		for offset in [Vector3(0,0,1.62),Vector3(1.65,0,0),Vector3(0,0,-1.62),Vector3(-1.65,0,0)]:
			var candidate:Vector3=pos+offset
			var nearby:=Vector2i(roundi(candidate.x/4.0),roundi(candidate.z/4.0))
			if nearby==anchor:
				var outside:=Vector2i(roundi((candidate.x+offset.x)/4.0),roundi((candidate.z+offset.z)/4.0))
				if grid.is_in_boundsv(outside) and not grid.is_point_solid(outside):
					info.node.position=candidate
					info.node.position.y=ground_height(candidate)
					info.node.rotation.y=atan2(offset.x,offset.z)
					break
		info.working=working and not s.settlement.status(home,s.buildings,s.storage).begins_with("Простаивает")
		var role:String=ExpeditionSettlement.JOBS[s.buildings[resident.work]].name if working else "Житель"
		info.label.text=resident.name+" · "+role

func tick_settlers(delta:float)->void:
	settler_phase+=delta
	for info in settlers.values():
		var phase:float=settler_phase+float(info.phase)
		MeshFactory.walk_pose(info.parts,phase*1.1,0.0)
		if info.working:
			MeshFactory.joint(info.parts,"right_arm",sin(phase*3.2)*.35-.4)
