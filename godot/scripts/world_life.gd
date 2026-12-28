class_name ExpeditionWorldLife
extends Node3D
## Decorative wildlife and weather, independent of combat, quest rewards and
## interaction targets. Ground animals use bounded, open grid routes and a
## cheap clearance ray. The whole population belongs to the region scene.
const CARDINALS:=[Vector2i(-1,0),Vector2i(1,0),Vector2i(0,-1),Vector2i(0,1)]
const MAX_GROUND:=16
const MAX_BIRDS:=7
const MAX_CLOUDS:=10
var area:ExpeditionDungeon
var region_id:String=""
var rng:=RandomNumberGenerator.new()
var elapsed:float=0.0
var residents:Array[Dictionary]=[]
var birds:Array[Dictionary]=[]
var clouds:Array[Dictionary]=[]
var cloud_material:ShaderMaterial
var bounds:Vector2
var materials:Dictionary={}
var wing_mesh:ArrayMesh

func setup(world:ExpeditionDungeon,area_id:String,arrival:Vector2i)->void:
	area=world
	region_id=area_id
	rng.seed=40193+area_id.hash()
	bounds=Vector2(area.grid.region.size)*ExpeditionDungeon.CELL
	make_materials()
	if area_id in ["dungeon","crypt"]:
		populate_underground(arrival)
	else:
		populate_outdoors(arrival)
	# No interactables or PhysicsBodies are added by the wildlife.
	name="WorldLife"

func make_materials()->void:
	materials={
		"fur":MeshFactory.material(Color("#74665d"),0.95),
		"belly":MeshFactory.material(Color("#b5a38b"),0.96),
		"dark":MeshFactory.material(Color("#292625"),0.85),
		"skin":MeshFactory.material(Color("#b98985"),0.93),
		"hare":MeshFactory.material(Color("#9a7958"),0.96),
		"eye":MeshFactory.material(Color("#151615"),0.25),
		"bug":MeshFactory.material(Color("#40261e"),0.56),
		"bug_back":MeshFactory.material(Color("#825030"),0.48),
		"bird":MeshFactory.material(Color("#3a4850"),0.94),
		"bird_belly":MeshFactory.material(Color("#9fa7a7"),0.94),
		"beak":MeshFactory.material(Color("#a89b77"),0.90),
		"feather":MeshFactory.material(Color("#28343c"),0.92),
		"butterfly":MeshFactory.material(Color("#efb36c"),0.85),
		"butterfly_edge":MeshFactory.material(Color("#573544"),0.88),
		"firefly":MeshFactory.glow(Color("#c5e17e"),1.8),
	}
	for id in ["feather","butterfly","butterfly_edge"]:
		(materials[id] as StandardMaterial3D).cull_mode=BaseMaterial3D.CULL_DISABLED
	wing_mesh=make_wing_mesh()

func no_shadow(n:Node3D)->void:
	for child in n.get_children():
		if child is MeshInstance3D:
			(child as MeshInstance3D).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		if child is Node3D:no_shadow(child)

func ball(n:Node3D,radius:float,p:Vector3,mat:Material,shape:Vector3=Vector3.ONE)->MeshInstance3D:
	var mesh:=SphereMesh.new()
	mesh.radius=radius;mesh.height=radius*2
	mesh.radial_segments=10;mesh.rings=5
	return MeshFactory.instance(n,mesh,mat,p,Vector3.ZERO,shape)

func make_wing_mesh()->ArrayMesh:
	# A curved feathered silhouette in actual 3D with seven tapering
	# feather tips. Each side is transformed by its own flapping pivot.
	var points:=PackedVector3Array([
		Vector3(0,0,-0.23),Vector3(.34,.035,-.31),Vector3(.77,.03,-.20),Vector3(.98,-.02,-.05),
		Vector3(.91,-.02,.08),Vector3(.78,-.01,.22),Vector3(.65,0,.29),Vector3(.51,0,.33),
		Vector3(.38,0,.35),Vector3(.18,0,.31),Vector3(0,0,.19)])
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(points.size()):
		for p in [Vector3(.36,.055,.01),points[i],points[(i+1)%points.size()]]:
			st.set_normal(Vector3.UP);st.add_vertex(p)
	return st.commit()

func wing_at(root:Node3D,side:int)->Node3D:
	var pivot:=MeshFactory.pivot(root,Vector3(side*.072,.03,-.015))
	var wing:=MeshFactory.instance(pivot,wing_mesh,materials.feather)
	wing.scale=Vector3(side,1,1)
	return pivot

func bird_at(center:Vector3,phase:float,radius:float,altitude:float)->void:
	var root:=MeshFactory.pivot(self,center)
	root.scale=Vector3.ONE*rng.randf_range(.8,1.08)
	ball(root,.13,Vector3.ZERO,materials.bird,Vector3(.69,.66,1.70))
	ball(root,.089,Vector3(0,-.045,.0),materials.bird_belly,Vector3(.94,.50,1.75))
	ball(root,.088,Vector3(0,.034,-.205),materials.bird,Vector3(.8,.87,1.05))
	var beak:=MeshFactory.cylinder(root,0,.035,.13,Vector3(0,.023,-.318),materials.beak,Vector3(-PI/2,0,0))
	beak.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for i in [-1,0,1]:
		var tail:=MeshFactory.instance(root,wing_mesh,materials.feather,Vector3(i*.033,.008,.20),Vector3(0,i*.16-PI/2,0),Vector3(.27,.5,.32))
		tail.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var left:=wing_at(root,-1)
	var right:=wing_at(root,1)
	MeshFactory.merge_visuals(root);no_shadow(root)
	birds.append({"node":root,"left":left,"right":right,"center":center,"phase":phase,"radius":radius,"altitude":altitude,"speed":rng.randf_range(.17,.24)})

func build_clouds()->void:
	# One small shared shader; soft opacity and layered noise are drawn on
	# gently slanted planes at real sky positions. No giant full-screen or
	# volumetric raymarch, so WebGL/mobile use the same lightweight path.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled, fog_disabled;
		uniform float illumination : hint_range(0.0,1.0) = 1.0;
		float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.0-2.0*f);
			return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
		float fb(vec2 p){return n(p)*.52+n(p*2.03)*.25+n(p*4.11)*.15+n(p*8.13)*.08;}
		void fragment(){
			vec2 p=(UV-.5)*vec2(1.0,1.42);
			float edge=1.0-smoothstep(.22,.58,length(p));
			float f=fb(UV*7.5+vec2(TIME*.012,0.0));
			float density=smoothstep(.37,.69,f*.82+edge*.38)*edge;
			float light=smoothstep(.32,.68,fb(UV*7.5+vec2(.35,-.65)));
			vec3 dark=mix(vec3(.12,.17,.26),vec3(.62,.67,.73),illumination);
			vec3 white=mix(vec3(.28,.35,.47),vec3(.98,.96,.91),illumination);
			ALBEDO=mix(dark,white,light);
			ALPHA=density*.83;
		}
	"""
	cloud_material=ShaderMaterial.new();cloud_material.shader=shader
	var cloud_count:=mini(MAX_CLOUDS,6 if bounds.x<110 else 10)
	for i in range(cloud_count):
		var plane:=PlaneMesh.new()
		plane.size=Vector2(rng.randf_range(31,51),rng.randf_range(18,30))
		var x:=fmod(float(i)*bounds.x/float(cloud_count)*1.5,bounds.x+50)-14
		var node:=MeshFactory.instance(self,plane,cloud_material,Vector3(x,rng.randf_range(17,29),rng.randf_range(-10,bounds.y+8)),Vector3(rng.randf_range(-.12,.12),rng.randf_range(0,TAU),rng.randf_range(-.10,.10)))
		node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		clouds.append({"node":node,"start_x":x,"speed":rng.randf_range(.55,1.07),"width":plane.size.x})

func safe_cell(cell:Vector2i)->bool:
	if not area.grid.region.has_point(cell) or area.grid.is_point_solid(cell):
		return false
	# Services, torches, quest objects and NPCs need open access.
	for entry in area.interactables:
		if ExpeditionDungeon.world_cell(entry.pos)==cell:return false
	return true

func unused_cell(center:Vector2i,distance:int)->Vector2i:
	var choices:Array[Vector2i]=[]
	for y in range(-distance,distance+1):
		for x in range(-distance,distance+1):
			var c:=center+Vector2i(x,y)
			if not safe_cell(c):continue
			var occupied:=false
			for r in residents:
				if r.cell==c:occupied=true;break
			if not occupied:choices.append(c)
	if choices.is_empty():return Vector2i(-1,-1)
	return choices[rng.randi_range(0,choices.size()-1)]

func at_ground(c:Vector2i,margin:float=.62)->Vector3:
	var p:=ExpeditionDungeon.cell_position(c)+Vector3(rng.randf_range(-margin,margin),0,rng.randf_range(-margin,margin))
	p.y=area.ground_height(p)
	return p

func ground_animal(kind:String,anchor:Vector2i)->void:
	if residents.size()>=MAX_GROUND:return
	var cell:=unused_cell(anchor,2)
	if cell.x<0:return
	var n:=MeshFactory.pivot(self,at_ground(cell))
	var body:=MeshFactory.pivot(n)
	var legs:Array[Node3D]=[]
	var tail:Node3D=null
	if kind=="rat" or kind=="hare":
		var mat:Material=materials.fur if kind=="rat" else materials.hare
		var hare:=kind=="hare"
		var size:=.55 if hare else .36
		n.scale=Vector3.ONE*size*rng.randf_range(.90,1.08)
		ball(body,.34,Vector3(0,.41,.13),mat,Vector3(.78,.89,1.38))
		ball(body,.255,Vector3(0,.43,-.30),mat,Vector3(.90,.95,1.13))
		ball(body,.145,Vector3(0,.34,-.53),materials.belly,Vector3(.83,.63,1.26))
		ball(body,.082,Vector3(0,.37,-.69),materials.dark,Vector3(.75,.65,.70))
		for side in [-1,1]:
			ball(body,.059,Vector3(side*.184,.51,-.423),materials.eye)
			var ear:=ball(body,.135 if not hare else .175,Vector3(side*.155,.67 if not hare else .84,-.25),mat,Vector3(.55,1.0 if not hare else 2.5,.45))
			ear.rotation.z=side*-.20
			var inner:=ball(body,.092 if not hare else .125,ear.position+Vector3(0,.011,-.023),materials.skin,Vector3(.45,1.0 if not hare else 2.4,.32))
			inner.rotation.z=ear.rotation.z
			for z in [-.27,.33]:
				var leg:=MeshFactory.pivot(body,Vector3(side*.18,.23,z))
				ball(leg,.105,Vector3(side*.015,-.10,.025),mat,Vector3(.66,1.5,.85))
				ball(leg,.090,Vector3(side*.015,-.18,-.034),materials.dark,Vector3(.63,.48,1.45))
				legs.append(leg)
		tail=MeshFactory.pivot(body,Vector3(0,.39,.45))
		if hare:
			ball(tail,.175,Vector3(0,.04,.05),materials.belly,Vector3(.87,.86,.92))
		else:
			var last:=Vector3.ZERO
			for i in range(5):
				var to:=Vector3(sin(float(i)*.45)*.13,-.055*float(i),.18*float(i+1))
				var segment:=MeshFactory.cylinder(tail,.032-i*.004,.036-i*.004,(to-last).length(),(to+last)*.5,materials.skin)
				segment.basis=Basis(Quaternion(Vector3.UP,(to-last).normalized()))
				last=to
		MeshFactory.merge_visuals(body)
	else:
		# Distinct plates, head, six moving legs and two antennae.
		n.scale=Vector3.ONE*rng.randf_range(.22,.29)
		ball(body,.24,Vector3(0,.23,.12),materials.bug_back,Vector3(.72,.49,1.35))
		ball(body,.15,Vector3(0,.18,-.20),materials.bug,Vector3(.9,.64,.85))
		MeshFactory.box(body,Vector3(.018,.012,.51),Vector3(0,.345,.12),materials.dark)
		for side in [-1,1]:
			MeshFactory.cylinder(body,.012,.016,.40,Vector3(side*.13,.20,-.41),materials.dark,Vector3(PI/2,-side*.30,0))
			for j in range(3):
				var leg:=MeshFactory.pivot(body,Vector3(side*.12,.16,-.18+j*.17))
				MeshFactory.cylinder(leg,.014,.025,.25,Vector3(side*.13,-.045,-.06),materials.bug,Vector3(0,0,side*1.16))
				MeshFactory.cylinder(leg,.008,.014,.18,Vector3(side*.23,-.115,-.09),materials.dark,Vector3(0,0,side*.73))
				legs.append(leg)
		MeshFactory.merge_visuals(body)
	no_shadow(n)
	residents.append({"node":n,"body":body,"kind":kind,"legs":legs,"tail":tail,"cell":cell,"target_cell":cell,"target":n.position,"home":cell,"radius":3 if kind=="roach" else 5,"wait":rng.randf_range(0,.5),"phase":rng.randf_range(0,TAU),"speed":rng.randf_range(.70,1.25) if kind=="rat" else rng.randf_range(.8,1.3) if kind=="hare" else rng.randf_range(.45,.7)})

func make_butterfly(anchor:Vector2i,kind:String)->void:
	if residents.size()>=MAX_GROUND:return
	var cell:=unused_cell(anchor,2)
	if cell.x<0:return
	var n:=MeshFactory.pivot(self,at_ground(cell))
	n.position.y+=.75
	var body:=MeshFactory.pivot(n)
	var wings:Array[Node3D]=[]
	if kind=="butterfly":
		ball(body,.026,Vector3.ZERO,materials.dark,Vector3(.60,.62,3.8))
		for side in [-1,1]:
			var wing:=MeshFactory.pivot(body,Vector3(side*.013,0,0))
			ball(wing,.089,Vector3(side*.071,.003,-.032),materials.butterfly_edge,Vector3(.98,.095,.85))
			ball(wing,.081,Vector3(side*.068,.008,-.034),materials.butterfly,Vector3(.86,.06,.74))
			ball(wing,.062,Vector3(side*.052,.0,.040),materials.butterfly_edge,Vector3(.85,.09,.8))
			ball(wing,.051,Vector3(side*.048,.006,.040),materials.butterfly,Vector3(.76,.06,.73))
			MeshFactory.merge_visuals(wing)
			wings.append(wing)
	else:
		ball(body,.045,Vector3.ZERO,materials.firefly)
	no_shadow(n)
	residents.append({"node":n,"body":body,"kind":kind,"legs":wings,"tail":null,"cell":cell,"target_cell":cell,"target":n.position,"home":cell,"radius":3,"wait":rng.randf_range(0,.65),"phase":rng.randf_range(0,TAU),"speed":rng.randf_range(.6,.95)})

func populate_underground(arrival:Vector2i)->void:
	# Several creatures already visible near the arrival, others inhabit
	# independent far rooms. They never enter quest/UI target lists.
	var points:Array[Vector2i]=[arrival+Vector2i(1,1),arrival+Vector2i(-1,0),Vector2i(3,6),Vector2i(5,9),Vector2i(11,7),Vector2i(12,10),Vector2i(10,2)]
	for i in range(points.size()):
		ground_animal("rat" if i%2==0 else "roach",points[i])
		if i<4:ground_animal("roach",points[i])

func populate_outdoors(arrival:Vector2i)->void:
	build_clouds()
	var center:=Vector3((arrival.x+4)*4,0,(arrival.y+1)*4)
	for i in range(MAX_BIRDS):
		var flock_center:=center if i<4 else Vector3(bounds.x*.67,0,bounds.y*.48)
		bird_at(flock_center,float(i)*.29,12+float(i%3)*1.9,9+float(i%3)*1.7)
	var middle:=Vector2i(area.grid.region.size/2)
	var anchors:Array[Vector2i]=[arrival+Vector2i(2,0),arrival+Vector2i(1,-2),arrival+Vector2i(3,1),middle,middle+Vector2i(3,1),Vector2i(area.grid.region.size.x-6,area.grid.region.size.y-6)]
	for i in range(anchors.size()):
		make_butterfly(anchors[i],"butterfly")
		if i in [0,2,4]:ground_animal("hare",anchors[i])
		if i in [0,1,3]:make_butterfly(anchors[i],"firefly")

func _physics_process(delta:float)->void:
	if not is_instance_valid(area):return
	step(delta)

func daylight_factor()->float:
	if area is ExpeditionFrontier:
		var front:=area as ExpeditionFrontier
		if is_instance_valid(front.daylight):return clampf((front.daylight.light_energy-.09)/1.12,0,1)
	return 1.0

func step(delta:float)->void:
	elapsed+=maxf(0,delta)
	var daylight:=daylight_factor()
	if cloud_material!=null:cloud_material.set_shader_parameter("illumination",daylight)
	for cloud in clouds:
		var node:Node3D=cloud.node
		node.position.x=fposmod(float(cloud.start_x)+elapsed*float(cloud.speed)+45,bounds.x+90)-45
	for record in birds:
		var node:Node3D=record.node
		node.visible=daylight>.1
		var phase:float=elapsed*float(record.speed)+float(record.phase)
		var center:Vector3=record.center
		var r:float=record.radius
		var x:=center.x+cos(phase)*r
		var z:=center.z+sin(phase)*r*.69
		node.position=Vector3(x,maxf(0,area.ground_height(Vector3(x,0,z)))+float(record.altitude)+sin(phase*2)*.5,z)
		node.rotation.y=atan2(sin(phase),-cos(phase)*.69)
		node.rotation.z=sin(phase)*.09
		var flap:=sin(elapsed*8.1+float(record.phase)*7.0)*.62
		(record.left as Node3D).rotation.z=-flap
		(record.right as Node3D).rotation.z=flap
	for record in residents:
		update_resident(record,delta,daylight)

func select_next(record:Dictionary)->void:
	var current:Vector2i=record.cell
	var home:Vector2i=record.home
	var options:Array[Vector2i]=[]
	for direction in CARDINALS:
		var c:Vector2i=current+direction
		if not safe_cell(c) or c.distance_to(home)>float(record.radius):continue
		if absf(area.ground_height(ExpeditionDungeon.cell_position(c))-area.ground_height(ExpeditionDungeon.cell_position(current)))>1.55:continue
		options.append(c)
	if options.is_empty():
		record.target_cell=current;record.target=at_ground(current);record.wait=.65
		return
	var next:Vector2i=options[rng.randi_range(0,options.size()-1)]
	record.target_cell=next;record.target=at_ground(next)
	# A clearance test catches small arch/prop collisions absent from the
	# coarse grid. It runs only when choosing a waypoint, not for rendering.
	if area.is_inside_tree():
		var n:Node3D=record.node
		var t:Vector3=record.target
		var height:=.7 if record.kind in ["butterfly","firefly"] else .13
		var start:=Vector3(n.position.x,area.ground_height(n.position)+height,n.position.z)
		var finish:=t+Vector3(0,height,0)
		var ray:=PhysicsRayQueryParameters3D.create(start,finish,1)
		if not area.get_world_3d().direct_space_state.intersect_ray(ray).is_empty():
			record.target_cell=current;record.target=at_ground(current,.24);record.wait=.25

func update_resident(record:Dictionary,delta:float,daylight:float)->void:
	var node:Node3D=record.node
	var body:Node3D=record.body
	var kind:String=record.kind
	var airborne:=kind in ["butterfly","firefly"]
	if airborne:
		node.visible=daylight>.16 if kind=="butterfly" else daylight<.25
	# Dynamic construction can occupy a prior cell. Relocate a decorative
	# animal to a nearby open cell rather than obstruct the construction.
	if not safe_cell(record.cell):
		var free:=unused_cell(record.cell,2)
		if free.x<0:node.hide();return
		node.visible=not airborne or (daylight>.16 if kind=="butterfly" else daylight<.25)
		record.cell=free;record.target_cell=free;record.home=free
		node.position=at_ground(free);record.target=node.position
	if not safe_cell(record.target_cell):
		record.target_cell=record.cell;record.target=at_ground(record.cell)
	var target:Vector3=record.target
	var pos:=Vector3(node.position.x,0,node.position.z)
	var horizontal:=Vector3(target.x,0,target.z)
	var distance:=pos.distance_to(horizontal)
	var moving:=distance>.07
	if not moving:
		record.cell=record.target_cell
		record.wait=float(record.wait)-delta
		if float(record.wait)<=0:
			select_next(record);record.wait=rng.randf_range(.15,1.6)
	else:
		var direction:Vector3=(horizontal-pos).normalized()
		pos=pos.move_toward(horizontal,float(record.speed)*delta)
		# Local cell remains up to date if a construction appears along
		# the segment. Never step into a now solid cell.
		var cell:=ExpeditionDungeon.world_cell(pos)
		if safe_cell(cell):
			node.position.x=pos.x;node.position.z=pos.z;record.cell=cell
		else:
			record.target_cell=record.cell;record.target=at_ground(record.cell)
		var yaw:=atan2(-direction.x,-direction.z)
		node.rotation.y=lerp_angle(node.rotation.y,yaw,minf(1,delta*8))
	var phase:float=elapsed*float(record.speed)*11.0+float(record.phase)
	node.position.y=area.ground_height(node.position)+(1.05+sin(phase*.35)*.38 if airborne else 0)
	body.position.y=(absf(sin(phase))*.18 if kind=="hare" else absf(sin(phase))*.035) if moving and not airborne else 0
	var legs:Array=record.legs
	for i in range(legs.size()):
		var limb:Node3D=legs[i]
		if kind=="butterfly":limb.rotation.z=sin(elapsed*20+float(record.phase))*.95*(1 if i==1 else -1)
		elif kind=="roach":limb.rotation.y=sin(phase*1.6+float(i)*PI)*.40 if moving else .0
		else:limb.rotation.x=sin(phase+float(i)*PI)*.55 if moving else .0
	if is_instance_valid(record.tail):
		(record.tail as Node3D).rotation.y=sin(phase*.5)*.24
