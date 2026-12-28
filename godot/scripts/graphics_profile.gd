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
