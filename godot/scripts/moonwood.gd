class_name ExpeditionMoonwood
extends ExpeditionWilds
## A wooded frontier district and its lakeside settlement, separate from the
## mountain pass. The terrain is continuous, paths and banks have collision.
const MOON_SIZE:=Vector2i(35,29)
const ARRIVAL_MOON:=Vector2i(3,14)
const MOON_SITES:={"moon_lake":Vector2i(15,9),"moon_ruin":Vector2i(24,22),"moon_watch":Vector2i(28,5)}
const MOON_SPAWNS:={"moon_wolf":[Vector2i(16,3),Vector2i(20,19)],"moon_bandit":[Vector2i(25,18),Vector2i(29,25)],"moon_wisp":[Vector2i(25,4),Vector2i(21,24)]}
const MOON_LABELS:={"moon_lake":"Зеркальное озеро","moon_ruin":"Руины Лунной башни","moon_watch":"Каменный дозор"}
var moon_lake:Node3D

func terrain_height(x:float,z:float)->float:
	var hill:=1.4+1.15*sin(x*.047+z*.035)+.9*cos(z*.062-x*.023)+.55*sin((x+z)*.11)
	# Settlement, shoreline, road and perimeter are intentionally level.
	var village:=smoothstep(2.0,12.0,maxf(absf(x-34)-20,absf(z-56)-20))
	var road:=smoothstep(2.2,9.0,absf(z-56))
	var lake:=smoothstep(13.0,23.0,Vector2(x-60,z-23).length())
	var edge:=smoothstep(3.0,13.0,minf(minf(x,136-x),minf(z,112-z)))
	return maxf(-.15,hill)*village*road*lake*edge

func build_landscape()->void:
	var verts:=PackedVector3Array()
	var normals:=PackedVector3Array()
	var uvs:=PackedVector2Array()
	var tangents:=PackedFloat32Array()
	var idx:=PackedInt32Array()
	var nx:=MOON_SIZE.x*2+1
	var nz:=MOON_SIZE.y*2+1
	for z in range(nz):
		for x in range(nx):
			var px:=float(x*2)-2
			var pz:=float(z*2)-2
			verts.append(Vector3(px,terrain_height(px,pz),pz))
			var dx:=(terrain_height(px+.25,pz)-terrain_height(px-.25,pz))*2
			var dz:=(terrain_height(px,pz+.25)-terrain_height(px,pz-.25))*2
			normals.append(Vector3(-dx,1,-dz).normalized())
			var tangent:=Vector3(1,dx,0).normalized()
			tangents.append_array(PackedFloat32Array([tangent.x,tangent.y,tangent.z,1.0]))
			uvs.append(Vector2(px*.25,pz*.25))
	for z in range(nz-1):
		for x in range(nx-1):
			var i:=z*nx+x
			idx.append_array(PackedInt32Array([i,i+1,i+nx,i+1,i+nx+1,i+nx]))
	var arrays:Array=[]
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=verts;arrays[Mesh.ARRAY_NORMAL]=normals
	arrays[Mesh.ARRAY_TEX_UV]=uvs;arrays[Mesh.ARRAY_INDEX]=idx
	arrays[Mesh.ARRAY_TANGENT]=tangents
	var mesh:=ArrayMesh.new();mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	landscape_body=StaticBody3D.new();landscape_body.collision_layer=1
	landscape_body.collision_mask=0;add_child(landscape_body)
	MeshFactory.instance(landscape_body,mesh,ExpeditionScenery.natural_ground())
	var shape:=mesh.create_trimesh_shape() as ConcavePolygonShape3D
	shape.backface_collision=true
	var collider:=CollisionShape3D.new();collider.shape=shape;landscape_body.add_child(collider)

func build()->void:
	world_rng.seed=164829
	grid.region=Rect2i(Vector2i.ZERO,MOON_SIZE)
	grid.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_NEVER;grid.update()
	wall_mat=MeshFactory.material(Color("#a5aaab"),.92,0,stone_tex)
	stone_mat=MeshFactory.material(Color("#87958e"),.96,0,paving_tex)
	wood_mat=MeshFactory.material(Color("#83705e"),.89,0,timber_tex)
	roof_mat=MeshFactory.material(Color("#65776f"),.87,0,timber_tex)
	bronze_mat=MeshFactory.material(Color("#b8aa7d"),.49,.6)
	magic_mat=MeshFactory.glow(Color("#88b8df"),.85)
	grass=ExpeditionScenery.ground_material()
	foliage=MeshFactory.material(Color("#386b57"),.96)
	water=MeshFactory.material(Color("#4b828f"),.28,.06)
	soil=ExpeditionScenery.natural_trail()
	build_landscape()
	for y in range(MOON_SIZE.y):
		for x in range(MOON_SIZE.x):
			if x in [0,34] or y in [0,28]:
				grid.set_point_solid(Vector2i(x,y),true)
	for entry in [[Vector3(0,4,56),Vector3(1,8,116)],[Vector3(136,4,56),Vector3(1,8,116)],[Vector3(68,4,0),Vector3(140,8,1)],[Vector3(68,4,112),Vector3(140,8,1)]]:
		var barrier:=MeshFactory.solid_box(self,entry[1],entry[0],stone_mat)
		(barrier.get_child(0) as MeshInstance3D).hide()
	for i in range(23):
		var rad:=float(i)*TAU/23
		ExpeditionScenery.mountain(self,Vector3(68+cos(rad)*82,-2,56+sin(rad)*73),world_rng.randf_range(12,21),world_rng.randf_range(10,21),164829+i*137,false)
	path([Vector3(8,0,56),Vector3(36,0,56),Vector3(52,0,56),Vector3(80,0,56),Vector3(124,0,56)],3.8)
	path([Vector3(40,0,56),Vector3(48,0,43),Vector3(60,0,36)],2.6)
	path([Vector3(96,0,56),Vector3(96,0,88)],2.6)
	path([Vector3(112,0,56),Vector3(112,0,20)],2.6)
	# Lakeside miniature settlement with deliberately walkable market square.
	for entry in [[Vector2i(5,11),true],[Vector2i(8,10),true],[Vector2i(11,11),false],[Vector2i(5,17),false],[Vector2i(8,18),true],[Vector2i(11,17),true]]:
		if entry[0]==Vector2i(5,11):ExpeditionEasternWorldStyle.pagoda(self,entry[0],.73)
		else:house(entry[0],entry[1])
	fountain(Vector2i(7,14))
	market_stall(Vector2i(9,12))
	for c in [Vector2i(5,13),Vector2i(7,15),Vector2i(10,13),Vector2i(11,15)]:
		street_lamp(c)
	npc(Vector2i(8,14),"moon_guide","Селвин · хранитель Лунолесья",Color("#587e83"),Vector3.ZERO)
	npc(Vector2i(9,12),"merchant","Мира · караван",Color("#9a7958"),Vector3.ZERO)
	npc(Vector2i(6,15),"moon_resident","Эйра · жительница Лунолесья",Color("#6b788f"),Vector3(.6,0,.4))
	service(Vector2i(2,14),"exit_moonwood","Дорога к Северному перевалу")
	service(Vector2i(8,16),"camp","Гостевой двор · отдых")
	service(Vector2i(10,16),"altar","Мастерская · ремесло")
	for id in MOON_SITES:
		service(MOON_SITES[id],"visit_moonwood:"+id,MOON_LABELS[id])
	build_lake()
	build_stone_circle()
	build_watchtower()
	build_temple_entry()
	service(Vector2i(31,14),"enter_obsidian","Обсидиановый храм · вход")
	for c in [Vector2i(3,5),Vector2i(6,6),Vector2i(10,5),Vector2i(12,8),Vector2i(19,5),Vector2i(21,8),Vector2i(22,4),Vector2i(25,7),Vector2i(31,5),Vector2i(31,10),Vector2i(3,23),Vector2i(7,25),Vector2i(12,21),Vector2i(14,24),Vector2i(18,20),Vector2i(19,26),Vector2i(27,24),Vector2i(31,23),Vector2i(31,19),Vector2i(23,11),Vector2i(21,17),Vector2i(15,17),Vector2i(27,11)]:
		broadleaf(c)
	for c in [Vector2i(4,8),Vector2i(20,8),Vector2i(26,9),Vector2i(27,21),Vector2i(28,19),Vector2i(17,24),Vector2i(32,7)]:
		boulder(c)
	ExpeditionGroundCover.build(self,164830,[
		[Vector2(8,56),Vector2(124,56)],
		[Vector2(40,56),Vector2(48,43),Vector2(60,36)],
		[Vector2(96,56),Vector2(96,88)],
		[Vector2(112,56),Vector2(112,20)]],
		[Rect2(12,38,40,38),Rect2(49,12,22,22)],false,true)
	environment_outside()
	for child in get_children():
		if child is WorldEnvironment:field_env=child.environment
	apply_daylight(480)
	for kind in MOON_SPAWNS:
		for c in MOON_SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new()
			add_child(mob);mob.setup(kind,c,self);field_mobs.append(mob)

func build_lake()->void:
	moon_lake=MeshFactory.pivot(self,Vector3(60,.12,23))
	MeshFactory.cylinder(moon_lake,10.6,10.6,.035,Vector3.ZERO,ExpeditionScenery.water_material())
	for y in range(4,8):
		for x in range(13,18):
			var c:=Vector2i(x,y)
			if Vector2(c).distance_to(Vector2(15,5.75))>2.6:continue
			grid.set_point_solid(c,true)
			var body:=MeshFactory.solid_box(self,Vector3(3.95,.7,3.95),cell_position(c)+Vector3(0,.35,0),stone_mat)
			(body.get_child(0) as MeshInstance3D).hide()
	for i in range(18):
		var a:=float(i)*TAU/18
		var p:=Vector3(60+cos(a)*11.3,.25,23+sin(a)*11.3)
		MeshFactory.rugged_rock(self,world_rng.randf_range(.35,.68),p,stone_mat,Vector3(1.3,.65,1),i+573)
		for j in range(3):
			var reed:=MeshFactory.cylinder(self,.035,.065,.75,p+Vector3(j*.12,.32,j*.19),foliage)
			reed.rotation.z=.1*j

func build_stone_circle()->void:
	var center:=ground_point(Vector2i(24,22))
	for i in range(8):
		var a:=float(i)*TAU/8
		var p:=center+Vector3(cos(a)*3.1,0,sin(a)*3.1)
		p.y=ground_height(p)
		var rock:=MeshFactory.rugged_rock(self,1.0,p+Vector3(0,1.1,0),stone_mat,Vector3(.48,1.65,.58),i+31)
		rock.rotation.y=a
	MeshFactory.cylinder(self,1.15,1.45,.34,center+Vector3(0,.18,0),bronze_mat)
	MeshFactory.cylinder(self,.75,1,.48,center+Vector3(0,.5,0),stone_mat)

func build_watchtower()->void:
	var c:=Vector2i(28,4)
	var p:=ground_point(c)
	grid.set_point_solid(c,true)
	var root:=MeshFactory.pivot(self,p)
	var b:=MeshFactory.solid_box(root,Vector3(3.2,6,3.2),Vector3(0,3,0),stone_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(root,1.7,1.95,6.1,Vector3(0,3.05,0),wall_mat)
	MeshFactory.cylinder(root,2.1,1.82,.38,Vector3(0,6.15,0),wall_mat)
	for i in range(8):
		var a:=float(i)*TAU/8
		MeshFactory.box(root,Vector3(.72,.74,.72),Vector3(cos(a)*1.8,6.66,sin(a)*1.8),stone_mat,Vector3(0,-a,0))
	for i in range(4):
		var n:=MeshFactory.pivot(root,Vector3(0,3.9,0));n.rotation.y=i*PI/2
		MeshFactory.box(n,Vector3(.32,1.1,.10),Vector3(0,0,-1.76),MeshFactory.material(Color("#303b40"),.95))

func build_temple_entry()->void:
	var root:=MeshFactory.pivot(self,ground_point(Vector2i(32,14)))
	root.rotation.y=PI/2
	# Arch faces the road; sides are physically supported on solid pillars.
	for x in [-2.05,2.05]:
		MeshFactory.solid_box(root,Vector3(1.18,4,1.25),Vector3(x,2,0),wall_mat)
		MeshFactory.box(root,Vector3(1.5,.36,1.6),Vector3(x,.18,0),stone_mat)
	for i in range(11):
		var a:=float(i)*PI/10
		MeshFactory.box(root,Vector3(.65,.74,1.3),Vector3(cos(a)*2.1,3.72+sin(a)*1.7,0),wall_mat,Vector3(0,0,a-PI/2))
	MeshFactory.box(root,Vector3(.45,.7,1.43),Vector3(0,5.56,0),bronze_mat)
