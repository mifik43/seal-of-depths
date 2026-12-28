class_name ExpeditionEasternPetals
extends Node3D
## World-space drifting petals and wind-borne motes. No gameplay or physics,
## no texture billboard; instanced small convex meshes, adaptive count.
const CAP:=48
var mesh_node:MultiMeshInstance3D
var target:Node3D
var host_world:Node3D
var seed_offsets:Array[Vector3]=[]
var clock:=0.0

func setup(world:Node3D,hero:Node3D,realm:String)->void:
	host_world=world;target=hero
	name="EasternWindPetals"
	mesh_node=MultiMeshInstance3D.new();mesh_node.name="PetalInstances";add_child(mesh_node)
	var petal:=SphereMesh.new();petal.radius=.075;petal.height=.15;petal.radial_segments=7;petal.rings=3
	var mat:=StandardMaterial3D.new()
	mat.albedo_color=Color("#e4d6aa") if realm=="skyrealm" else Color("#dc969a") if realm=="moonwood" else Color("#c2d2b2") if realm=="highlands" else Color("#d8b48e")
	mat.roughness=.88
	petal.material=mat
	var mm:=MultiMesh.new();mm.transform_format=MultiMesh.TRANSFORM_3D;mm.use_colors=true;mm.mesh=petal;mm.instance_count=CAP
	mm.visible_instance_count=24;mesh_node.multimesh=mm;mesh_node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var rng:=RandomNumberGenerator.new();rng.seed=61172
	for i in range(CAP):
		seed_offsets.append(Vector3(rng.randf_range(-11,11),rng.randf_range(0,4.7),rng.randf_range(-11,11)))
		mm.set_instance_color(i,Color(1.0,.90+float(i%5)*.021,.89+float(i%7)*.016))
	_update_pose()

func _update_pose()->void:
	if not is_instance_valid(target) or not is_instance_valid(host_world):return
	global_position=target.global_position+Vector3(0,1.3,0)
	var tier:String=host_world.get_meta("graphics_tier","balanced")
	var count:int=int({"low":12,"balanced":24,"high":36,"ultra":48}.get(tier,24))
	mesh_node.multimesh.visible_instance_count=count
	for i in range(count):mesh_node.multimesh.set_instance_transform(i,petal_transform(i))

func petal_transform(i:int)->Transform3D:
	var seed:=seed_offsets[i]
	var phase:=clock*.65+float(i)*.83
	var p:=Vector3(fposmod(seed.x+clock*.65+sin(phase)*.7+11,22)-11, fposmod(seed.y-clock*.24,4.7)-1.0, fposmod(seed.z+clock*.18+cos(phase)*.5+11,22)-11)
	var rot:=Basis.from_euler(Vector3(phase*.4,phase,phase*.54)).scaled(Vector3(1,.24,.63))
	return Transform3D(rot,p)

func _process(delta:float)->void:
	if not is_instance_valid(mesh_node):return
	clock+=delta
	_update_pose()
