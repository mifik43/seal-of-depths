class_name ExpeditionAtmosphere
extends RefCounted
## Low-cost cross-platform photographic skydome: three real panoramas
## blended by world time; genuine 3D sun shadows plus tint/haze. No
## Forward+-only volumetrics or screen-space effects needed.
const DAY:=preload("res://assets/real/sky_day.webp")
const DUSK:=preload("res://assets/real/sky_dusk.webp")
const NIGHT:=preload("res://assets/real/sky_night.webp")

static func weights(minutes:int)->Vector3:
	var h:=float(posmod(minutes,1440))/60.0
	var altitude:=sin((h-6.0)*PI/12.0)
	var night:=1.0-smoothstep(-.30,-.025,altitude)
	var day:=smoothstep(.035,.49,altitude)
	return Vector3(day,maxf(0,1.0-day-night),night)

static func photo_sky()->Sky:
	var shader:=Shader.new()
	shader.code="""shader_type sky;
		uniform sampler2D photo_day : source_color, filter_linear_mipmap, repeat_enable;
		uniform sampler2D photo_dusk : source_color, filter_linear_mipmap, repeat_enable;
		uniform sampler2D photo_night : source_color, filter_linear_mipmap, repeat_enable;
		uniform vec3 phase_weights = vec3(1.,0.,0.);
		uniform float azimuth = 0.0;
		uniform float sky_quality = .35;
		void sky(){
			vec2 uv=vec2(fract(SKY_COORDS.x+azimuth),clamp(SKY_COORDS.y,0.,1.));
			// Uniform phase branches are coherent across sky fragments and
			// avoid paying for three large texture samples all day long.
			vec3 result=vec3(0.);
			if(phase_weights.x>.001) result+=texture(photo_day,uv).rgb*.98*phase_weights.x;
			if(phase_weights.y>.001) result+=texture(photo_dusk,uv).rgb*.82*phase_weights.y;
			if(phase_weights.z>.001) result+=texture(photo_night,uv).rgb*vec3(.15,.20,.27)*phase_weights.z;
			float horizon=1.-smoothstep(.0,.12,abs(SKY_COORDS.y-.5));
			vec3 mist=vec3(.34,.43,.48)*phase_weights.x+vec3(.36,.22,.16)*phase_weights.y+vec3(.035,.05,.080)*phase_weights.z;
			COLOR=mix(result,mist,horizon*(.06+.12*sky_quality));
		}
	"""
	var m:=ShaderMaterial.new();m.shader=shader
	m.set_shader_parameter("photo_day",DAY)
	m.set_shader_parameter("photo_dusk",DUSK)
	m.set_shader_parameter("photo_night",NIGHT)
	var sky:=Sky.new()
	sky.radiance_size=Sky.RADIANCE_SIZE_64
	sky.process_mode=Sky.PROCESS_MODE_INCREMENTAL
	sky.sky_material=m
	return sky

static func grade(env:Environment,indoor:bool=false)->void:
	# Filmic tone response stops bright sand/metal clipping white.
	# Compatibility remains the renderer for browser and phone.
	env.tonemap_mode=Environment.TONE_MAPPER_FILMIC
	env.tonemap_exposure=1.0
	env.tonemap_white=2.2
	env.adjustment_enabled=true
	env.adjustment_saturation=.85 if indoor else .88
	env.adjustment_contrast=1.035
	env.adjustment_brightness=1.0
	if indoor:
		env.ambient_light_energy=.34
		env.ambient_light_color=Color("#b7c1cc")
		env.fog_density=.018
	ExpeditionGraphicsProfile.apply(env,indoor)

static func exterior(env:Environment,light:DirectionalLight3D,minutes:int)->void:
	var h:=float(posmod(minutes,1440))/60.0
	var altitude:=sin((h-6.0)*PI/12.0)
	var sun:=maxf(0.0,altitude)
	var phases:=weights(minutes)
	light.rotation_degrees=Vector3(-maxf(7.0,59.0*sun),-36+(h-12.0)*10.0,0)
	light.light_energy=.065+.78*sun+.13*phases.y
	light.light_color=Color("#a8bcd7") if phases.z>.6 else Color("#eddcc7").lerp(Color("#f5b87f"),phases.y*.80)
	if env!=null:
		env.ambient_light_color=Color("#74869e").lerp(Color("#c5cad0"),sun)
		# More contrast, but keep navigation legible on a phone at night.
		env.ambient_light_energy=.19+.18*sun+.045*phases.y
		env.fog_light_color=Color("#364050").lerp(Color("#9ca5ab"),sun).lerp(Color("#887b70"),phases.y*.46)
		env.fog_density=.0042+.0020*phases.z+.0014*phases.y
		var m:=env.sky.sky_material as ShaderMaterial if env.sky!=null else null
		if m!=null:
			m.set_shader_parameter("phase_weights",phases)
			# A broad panorama highlight rotates with time; no second fixed sun.
			m.set_shader_parameter("azimuth",fposmod((h-12.0)/36.0,1.0))
