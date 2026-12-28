class_name ExpeditionWilds
extends ExpeditionFrontier
## Wide open, three-biome training region. Fixed grid matches all substantive
## obstacles; decorative perimeter hills and vegetation remain out of paths.
const WILD_SIZE:=Vector2i(37,29)
const WILD_ARRIVAL:=Vector2i(4,14)
const SPAWNS:={
	"wolf":[Vector2i(12,7),Vector2i(15,9),Vector2i(12,10),Vector2i(17,6)],
	"bog":[Vector2i(15,21),Vector2i(18,23),Vector2i(22,21),Vector2i(21,25)],
	"bandit":[Vector2i(28,9),Vector2i(31,11),Vector2i(29,15)]
}
const DISCOVERY_CELLS:={"grove":Vector2i(13,8),"marsh":Vector2i(18,20),"ruins":Vector2i(29,12)}
var field_mobs:Array[ExpeditionWildMob]=[]
var world_rng:=RandomNumberGenerator.new()
var soil:StandardMaterial3D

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
	soil=MeshFactory.material(Color("#a19779"),0.97,0,paving_tex,Vector3(5,1,1))
	# Texture-free procedural ground shader gives continuous mottled grass,
	# rather than stretching paving stones across a field.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode diffuse_burley;
		varying vec3 world_pos;
		float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p); f=f*f*(3.0-2.0*f);
			return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
		void vertex(){world_pos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){float a=n(world_pos.xz*0.17);float b=n(world_pos.xz*2.7);float c=n(world_pos.xz*14.0);
			ALBEDO=mix(vec3(0.22,0.31,0.12),vec3(0.37,0.45,0.22),a)* (0.78+0.27*b+0.12*c);
			ROUGHNESS=0.98;}
	"""
	var field_mat:=ShaderMaterial.new()
	field_mat.shader=shader
	var land:=MeshFactory.solid_box(self,Vector3(148,0.5,116),Vector3(72,-0.25,56),MeshFactory.material(Color("#64734a")))
	(land.get_child(0) as MeshInstance3D).material_override=field_mat
	# Boundaries are physical low rock ridges with scenic terrain beyond.
	for y in range(WILD_SIZE.y):
		for x in range(WILD_SIZE.x):
			if x==0 or x==36 or y==0 or y==28:
				grid.set_point_solid(Vector2i(x,y),true)
	for entry in [[Vector3(0,1.6,56),Vector3(1.5,3.2,116)],[Vector3(144,1.6,56),Vector3(1.5,3.2,116)],[Vector3(72,1.6,0),Vector3(148,3.2,1.5)],[Vector3(72,1.6,112),Vector3(148,3.2,1.5)]]:
		var barrier:=MeshFactory.solid_box(self,entry[1],entry[0],stone_mat)
		(barrier.get_child(0) as MeshInstance3D).hide()
	for i in range(22):
		var angle:=float(i)*TAU/22.0
		var radius:=world_rng.randf_range(12,25)
		var pos:=Vector3(72+cos(angle)*91,-3.0,56+sin(angle)*72)
		MeshFactory.sphere(self,radius,pos,MeshFactory.material(Color("#64795c").lerp(Color("#8d9073"),world_rng.randf())),Vector3(1.5,0.7,1.0))
	# Curving paths through a camp and three distinct destinations.
	path([Vector3(8,0.02,56),Vector3(24,0.02,56),Vector3(45,0.02,43),Vector3(56,0.02,33),Vector3(78,0.02,41),Vector3(116,0.02,48)],2.9)
	path([Vector3(24,0.025,56),Vector3(43,0.025,66),Vector3(60,0.025,78),Vector3(74,0.025,81)],2.5)
	for c in [Vector2i(8,5),Vector2i(9,8),Vector2i(10,12),Vector2i(12,4),Vector2i(14,5),Vector2i(18,5),Vector2i(19,8),Vector2i(21,11),Vector2i(23,7),Vector2i(8,20),Vector2i(11,18),Vector2i(12,24),Vector2i(15,26),Vector2i(20,18),Vector2i(24,24),Vector2i(26,22),Vector2i(31,23),Vector2i(33,19),Vector2i(34,8),Vector2i(28,4),Vector2i(22,3),Vector2i(6,23),Vector2i(5,5),Vector2i(25,4)]:
		broadleaf(c)
	for c in [Vector2i(9,6),Vector2i(19,13),Vector2i(23,17),Vector2i(26,9),Vector2i(30,18),Vector2i(32,16),Vector2i(11,25),Vector2i(24,5)]:
		boulder(c)
	# Shallow lake: no invisible shortcut; a low shoreline matches its grid.
	for y in range(22,25):
		for x in range(15,18):
			grid.set_point_solid(Vector2i(x,y),true)
	var water_mat:=MeshFactory.material(Color("#487f89"),0.24,0.12)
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
	service(Vector2i(3,14),"exit_wilds","Обратно к дороге")
	service(Vector2i(4,13),"camp","Костёр · отдых")
	service(Vector2i(6,13),"altar","Полевое ремесло")
	for id in DISCOVERY_CELLS:
		service(DISCOVERY_CELLS[id],"discover:"+id,ExpeditionState.LOCATIONS[id])
	# Stone arches and collapsed watchtower, not a row of cubes.
	var tower:=MeshFactory.pivot(self,cell_position(Vector2i(30,13)))
	grid.set_point_solid(Vector2i(30,13),true)
	var stone_body:=MeshFactory.solid_box(tower,Vector3(2.4,4.0,2.4),Vector3(0,2,0),stone_mat)
	(stone_body.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(tower,1.9,2.2,5.0,Vector3(0,2.5,0),wall_mat)
	for j in range(8):
		var rad:=float(j)*TAU/8
		MeshFactory.box(tower,Vector3(0.65,0.65,0.6),Vector3(cos(rad)*1.6,5.23,sin(rad)*1.6),wall_mat,Vector3(0,-rad,0))
	for loc in [Vector2i(27,11),Vector2i(31,14),Vector2i(28,15)]:
		boulder(loc)
	grass_clumps()
	environment_outside()
	for kind in SPAWNS:
		for cell in SPAWNS[kind]:
			var mob:=ExpeditionWildMob.new()
			add_child(mob)
			mob.setup(kind,cell,self)
			field_mobs.append(mob)

func path(points:Array,width:float)->void:
	var curve:=Curve3D.new()
	curve.bake_interval=1.0
	for p in points:
		curve.add_point(p)
	var baked:=curve.get_baked_points()
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(baked.size()-1):
		var a:Vector3=baked[i]
		var b:Vector3=baked[i+1]
		var side:=Vector3(-(b.z-a.z),0,b.x-a.x).normalized()*width*0.5
		for v in [a-side,a+side,b+side,a-side,b+side,b-side]:
			st.set_normal(Vector3.UP)
			st.set_uv(Vector2(v.x,v.z)*0.25)
			st.add_vertex(v)
	var mesh:=st.commit()
	MeshFactory.instance(self,mesh,soil)

func broadleaf(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var h:=world_rng.randf_range(3.8,5.8)
	var body:=MeshFactory.solid_box(n,Vector3(0.68,h,0.68),Vector3(0,h/2,0),wood_mat)
	(body.get_child(0) as MeshInstance3D).hide()
	MeshFactory.cylinder(n,0.20,0.44,h,Vector3(0,h/2,0),wood_mat)
	for i in range(3):
		var dir:=float(i)*TAU/3.0
		MeshFactory.cylinder(n,0.095,0.16,1.7,Vector3(cos(dir)*0.65,h-1.0,sin(dir)*0.65),wood_mat,Vector3(sin(dir)*0.75,0,-cos(dir)*0.75))
		var color:=Color("#426b39").lerp(Color("#779850"),world_rng.randf())
		MeshFactory.sphere(n,world_rng.randf_range(1.45,2.0),Vector3(cos(dir)*1.3,h-0.1,sin(dir)*1.3),MeshFactory.material(color,0.96),Vector3(1.1,0.85,1.05))
	MeshFactory.sphere(n,1.6,Vector3(0,h+0.75,0),foliage,Vector3(1.2,0.9,1.0))

func boulder(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var b:=MeshFactory.solid_box(n,Vector3(2.7,1.7,2.45),Vector3(0,0.85,0),stone_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	for i in range(3):
		var mesh:=MeshFactory.sphere(n,world_rng.randf_range(0.85,1.28),Vector3((i-1)*0.62,0.63+0.13*i,0.24*i),stone_mat,Vector3(1.15,0.83,0.95))
		mesh.rotation=Vector3(0.4*i,0.7*i,0.16*i)

func tent(c:Vector2i)->void:
	grid.set_point_solid(c,true)
	var n:=MeshFactory.pivot(self,cell_position(c))
	var fabric:=MeshFactory.material(Color("#ad9871"),0.91,0,timber_tex)
	var b:=MeshFactory.solid_box(n,Vector3(3.0,2.0,3.0),Vector3(0,1,0),wood_mat)
	(b.get_child(0) as MeshInstance3D).hide()
	for side in [-1,1]:
		MeshFactory.box(n,Vector3(2.25,0.08,3.8),Vector3(side*0.94,1.55,0),fabric,Vector3(0,0,-side*0.63))
		for z in [-1.6,1.6]:
			MeshFactory.cylinder(n,0.055,0.075,2.18,Vector3(side*1.35,1.09,z),wood_mat)
	MeshFactory.cylinder(n,0.08,0.10,3.2,Vector3(0,1.6,0),wood_mat,Vector3(PI/2,0,0))

func grass_clumps()->void:
	var mm:=MultiMesh.new()
	mm.transform_format=MultiMesh.TRANSFORM_3D
	mm.use_colors=true
	var blade:=PrismMesh.new()
	blade.size=Vector3(0.10,0.40,0.05)
	var mat:=StandardMaterial3D.new()
	mat.vertex_color_use_as_albedo=true
	mat.roughness=1.0
	mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	blade.material=mat
	mm.mesh=blade
	var transforms:Array[Transform3D]=[]
	for i in range(2200):
		var p:=Vector3(world_rng.randf_range(4,140),0.17,world_rng.randf_range(4,108))
		var cell:=world_cell(p)
		if grid.is_point_solid(cell) or absf(p.z-56)<2.9 or p.x<26:
			continue
		var basis:=Basis(Vector3.UP,world_rng.randf_range(0,TAU)).scaled(Vector3(1,world_rng.randf_range(0.55,1.45),1))
		transforms.append(Transform3D(basis,p))
	mm.instance_count=transforms.size()
	for i in range(transforms.size()):
		mm.set_instance_transform(i,transforms[i])
		mm.set_instance_color(i,Color("#4c6b36").lerp(Color("#a3ae57"),world_rng.randf()))
	var holder:=MultiMeshInstance3D.new()
	holder.multimesh=mm
	holder.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(holder)
