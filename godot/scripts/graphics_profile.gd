class_name ExpeditionGraphicsProfile
extends RefCounted
## High-fidelity native renderer is explicit opt-in via the launcher flag.
## Browser, APK and older graphics cards remain on the compatibility path.
static func native_quality(method:String, platform:String, headless:bool=false)->bool:
	return method=="forward_plus" and platform in ["Linux","Windows","macOS"] and not headless

static func apply(env:Environment,indoor:bool,method:String="",platform:String="",headless_override:bool=false)->void:
	var actual_method:=RenderingServer.get_current_rendering_method() if method.is_empty() else method
	var actual_platform:=OS.get_name() if platform.is_empty() else platform
	var headless:=DisplayServer.get_name()=="headless" if method.is_empty() else headless_override
	if not native_quality(actual_method,actual_platform,headless):
		return
	# Screen-space contact shadows/indirect diffuse light add depth to props
	# and characters. Local lamps scatter light in real 3D only in this mode.
	env.ssao_enabled=true
	env.ssao_radius=1.15 if indoor else 1.7
	env.ssao_intensity=1.6 if indoor else 1.3
	env.ssao_power=1.45
	env.ssao_detail=.72
	env.ssao_horizon=.08
	env.ssao_sharpness=.88
	env.ssil_enabled=true
	env.ssil_radius=2.5
	env.ssil_intensity=.65
	env.ssil_sharpness=.92
	env.glow_enabled=true
	env.glow_intensity=.42
	env.glow_strength=.66
	env.glow_bloom=.075
	env.glow_hdr_threshold=1.55
	env.volumetric_fog_enabled=true
	env.volumetric_fog_density=.018 if indoor else .003
	env.volumetric_fog_albedo=Color("#b2ad9d") if indoor else Color("#a7b3bd")
	env.volumetric_fog_anisotropy=.28
	env.volumetric_fog_length=36.0 if indoor else 80.0
	env.volumetric_fog_ambient_inject=.14

## Render budgets change only graphics, not cells/colliders/quests. High and
## ultra work on WebGL2; no unsupported Forward+ effects are enabled there.
const TIERS:=["low","balanced","high","ultra"]
const BUDGETS:={
	"low":{"grass":.44,"grass_range":34.0,"extra_grass":0.0,"flowers":.22,"shadow_range":38.0,"local_shadows":1,"lod":.62,"micro":0.0,"anisotropy":false},
	"balanced":{"grass":1.0,"grass_range":54.0,"extra_grass":0.0,"flowers":.55,"shadow_range":72.0,"local_shadows":4,"lod":.85,"micro":.35,"anisotropy":true},
	"high":{"grass":1.0,"grass_range":76.0,"extra_grass":.70,"flowers":1.0,"shadow_range":96.0,"local_shadows":7,"lod":1.25,"micro":.75,"anisotropy":true},
	"ultra":{"grass":1.0,"grass_range":100.0,"extra_grass":1.0,"flowers":1.0,"shadow_range":120.0,"local_shadows":10,"lod":1.6,"micro":1.0,"anisotropy":true}
}
static func normalize_tier(tier:String)->String:
	return tier if TIERS.has(tier) else "balanced"

static func apply_world(world:Node3D,tier:String)->void:
	if not is_instance_valid(world):return
	var id:=normalize_tier(tier)
	var b:Dictionary=BUDGETS[id]
	world.set_meta("graphics_tier",id)
	var indoor:=not world is ExpeditionFrontier
	var native:=native_quality(RenderingServer.get_current_rendering_method(),OS.get_name(),DisplayServer.get_name()=="headless")
	var mats:Dictionary={}
	var lights:Array[OmniLight3D]=[]
	var stack:Array[Node]=[world]
	while not stack.is_empty():
		var node:Node=stack.pop_back()
		for child in node.get_children():stack.append(child)
		if node is WorldEnvironment:
			var env:Environment=node.environment
			if env:
				# Disable old settings when the player drops quality.
				env.ssao_enabled=false;env.ssil_enabled=false
				env.glow_enabled=false;env.volumetric_fog_enabled=false
				if native and id!="low":
					apply(env,indoor)
					if id=="ultra":
						env.ssao_radius*=1.15
						env.ssil_intensity*=1.10
				if env.sky!=null:
					env.sky.radiance_size=Sky.RADIANCE_SIZE_128 if id=="ultra" else Sky.RADIANCE_SIZE_64
					if env.sky.sky_material is ShaderMaterial:
						(env.sky.sky_material as ShaderMaterial).set_shader_parameter("sky_quality",float(b.micro))
		elif node is DirectionalLight3D:
			node.shadow_enabled=true
			node.directional_shadow_max_distance=float(b.shadow_range)
			node.directional_shadow_blend_splits=id!="low"
			node.directional_shadow_mode=DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if id=="low" else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
		elif node is OmniLight3D:
			# Preserve important lights and their intensity; budget only their shadow maps.
			if not node.has_meta("default_shadow"):node.set_meta("default_shadow",node.shadow_enabled)
			lights.append(node)
		elif node is GeometryInstance3D:
			node.lod_bias=float(b.lod)
			if node is MultiMeshInstance3D and node.has_meta("vegetation_kind") and node.multimesh!=null:
				var kind:=str(node.get_meta("vegetation_kind"))
				var density:float=float(b.grass) if kind=="grass" else float(b.extra_grass) if kind=="extra" else float(b.flowers)
				node.multimesh.visible_instance_count=ceili(node.multimesh.instance_count*density)
				node.visible=density>0.0
				node.visibility_range_end=float(b.grass_range) if kind=="grass" else minf(float(b.grass_range),30.0 if kind=="extra" else 45.0)
				node.visibility_range_end_margin=7.0
				if kind=="grass":
					node.multimesh.mesh=ExpeditionScenery.grass_mesh("low" if id=="low" else "full")
				# Only the explicitly near detail patches cast shadows at ultra.
				node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_ON if kind=="extra" and id=="ultra" else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			var mat:Material=node.material_override
			if mat!=null:mats[mat]=true
			if node is MeshInstance3D and node.mesh!=null:
				for i in range(node.mesh.get_surface_count()):
					var surface:Material=node.get_active_material(i)
					if surface!=null:mats[surface]=true
	# Cache the region's lights once. Only the small shadow budget changes
	# while the hero moves; no world traversal or geometry rebuild per frame.
	world.set_meta("quality_lights",lights)
	refresh_local_shadows(world,id,world.global_position)
	for m in mats:
		if m is StandardMaterial3D:
			m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC if b.anisotropy else BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
			if m.heightmap_texture!=null:
				m.heightmap_enabled=native and id!="low"
		elif m is ShaderMaterial and m.shader!=null and m.shader.code.contains("uniform float terrain_detail"):
			m.set_shader_parameter("terrain_detail",float(b.micro))


## Pick the nearby shadow-casting lights within the existing GPU budget.
## A distant torch must not consume the limited maps while the player walks
## through another chamber. All lights remain illuminated.
static func refresh_local_shadows(world:Node3D,tier:String,origin:Vector3)->void:
	if not is_instance_valid(world):return
	var id:=normalize_tier(tier)
	var lights:Variant=world.get_meta("quality_lights",[])
	var candidates:Array[OmniLight3D]=[]
	var indoor:=not world is ExpeditionFrontier
	var extras:Dictionary={}
	if indoor and world is ExpeditionDungeon and id in ["high","ultra"]:
		for torch in world.torch_lights:
			if is_instance_valid(torch):extras[torch]=true
	for l in lights:
		if not is_instance_valid(l):continue
		if bool(l.get_meta("default_shadow",false)) or extras.has(l):
			candidates.append(l)
	candidates.sort_custom(func(a:OmniLight3D,b:OmniLight3D):
		return origin.distance_squared_to(a.global_position)<origin.distance_squared_to(b.global_position))
	var selected:Dictionary={}
	for i in range(mini(candidates.size(),int(BUDGETS[id].local_shadows))):
		selected[candidates[i]]=true
	for l in lights:
		if is_instance_valid(l):
			var enabled:bool=selected.has(l)
			if l.shadow_enabled!=enabled:l.shadow_enabled=enabled
