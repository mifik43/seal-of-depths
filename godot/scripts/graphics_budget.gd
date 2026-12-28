class_name ExpeditionGraphicsBudget
extends Node
## Device-local graphics settings. Render fewer 3D pixels on slower devices
## without scaling the UI, collision world, simulation or gameplay.
signal profile_changed(tier:String)
const PRESETS:=["low","balanced","high","ultra"]
const NAMES:={"auto":"Авто","low":"Экономный","balanced":"Сбалансированный","high":"Высокий","ultra":"Ультра"}
const DESCRIPTIONS:={"auto":"Подстраивает качество по стабильному FPS во время игры. Не меняет настройки в меню.","low":"65% 3D-разрешения, ограниченная дальность декоративных деталей и теней.","balanced":"85% 3D-разрешения, обычная плотность деталей.","high":"100% 3D-разрешения, улучшенные детали и сглаживание.","ultra":"115% 3D-разрешения, максимальная детализация. Для мощных GPU; выше расход батареи."}
const SCALE:={"low":.65,"balanced":.85,"high":1.0,"ultra":1.15}
const PREF_PATH:="user://seal_graphics.cfg"
const CAPS:=[30,60,90]
var mode:String="auto"
var tier:String="balanced"
var cap:int=60
var measured_fps:float=0.
var sample_time:float=0.
var samples:int=0
var slow_windows:int=0
var fast_windows:int=0
var cooldown:float=0.
var world:Node3D
var viewport:Viewport
var is_headless:bool=false
var active:bool=false
var last_frame_usec:int=0
var display_rate:float=60.0
var shadow_clock:float=0.0
var shadow_origin:=Vector3.INF

func setup(vp:Viewport,path:String=PREF_PATH)->void:
	viewport=vp
	is_headless=DisplayServer.get_name()=="headless"
	if not is_headless:
		var refresh:=DisplayServer.screen_get_refresh_rate()
		if is_finite(refresh) and refresh>=24.0 and refresh<=240.0:display_rate=refresh
	var cfg:=ConfigFile.new()
	if cfg.load(path)==OK:
		var m:Variant=cfg.get_value("graphics","mode","auto")
		var f:Variant=cfg.get_value("graphics","cap",60)
		if typeof(m)==TYPE_STRING and NAMES.has(m):mode=m
		if typeof(f)==TYPE_INT and CAPS.has(f):cap=f
	tier="balanced" if mode=="auto" else mode
	apply_viewport()
	apply_cap()

func persist(path:String=PREF_PATH)->bool:
	var cfg:=ConfigFile.new()
	cfg.set_value("graphics","mode",mode)
	cfg.set_value("graphics","cap",cap)
	return cfg.save(path)==OK

func set_mode(value:String,save:bool=true)->bool:
	if not NAMES.has(value):return false
	mode=value
	# Auto never starts at Ultra. Players can select it explicitly.
	set_tier("balanced" if mode=="auto" else mode)
	reset_sampling(true)
	if save:persist()
	return true

func set_cap(value:int,save:bool=true)->bool:
	if not CAPS.has(value):return false
	cap=value
	reset_sampling(true)
	apply_cap()
	if save:persist()
	return true

func apply_cap()->void:
	if not is_headless:Engine.max_fps=cap

func bind_world(value:Node3D)->void:
	world=value
	shadow_origin=Vector3.INF
	shadow_clock=0.0
	if is_instance_valid(world):ExpeditionGraphicsProfile.apply_world(world,tier)
	# Loading a new scene must not be interpreted as a slow frame.
	reset_sampling(true)

func set_tier(value:String)->void:
	if not PRESETS.has(value):return
	tier=value
	shadow_origin=Vector3.INF
	shadow_clock=0.0
	apply_viewport()
	if is_instance_valid(world):ExpeditionGraphicsProfile.apply_world(world,tier)
	profile_changed.emit(tier)

func apply_viewport()->void:
	if not is_instance_valid(viewport):return
	# Bilinear scaling is portable across Godot's Compatibility and Vulkan renderers.
	# High DPI UI keeps its original resolution and touch target sizes.
	viewport.scaling_3d_mode=Viewport.SCALING_3D_MODE_BILINEAR
	viewport.scaling_3d_scale=float(SCALE[tier])
	match tier:
		"low":viewport.msaa_3d=Viewport.MSAA_DISABLED
		"balanced":viewport.msaa_3d=Viewport.MSAA_2X
		"high","ultra":viewport.msaa_3d=Viewport.MSAA_4X
	# FXAA and TAA vary by renderer: MSAA is the common portable choice.
	viewport.screen_space_aa=Viewport.SCREEN_SPACE_AA_DISABLED

func reset_sampling(reset_cooldown:bool=false)->void:
	sample_time=0.
	samples=0
	slow_windows=0
	fast_windows=0
	if reset_cooldown:cooldown=10.0

func set_active(value:bool)->void:
	if value==active:return
	active=value
	reset_sampling(true)

func _process(_delta:float)->void:
	var now:=Time.get_ticks_usec()
	var elapsed:=float(now-last_frame_usec)/1000000.0 if last_frame_usec>0 else 0.0
	last_frame_usec=now
	# Measure actual frame spacing instead of physics time; Godot may clamp
	# simulation delta during heavy frames. This does not read hardware IDs.
	if active and not is_headless:
		observe(elapsed)
		update_local_shadows(elapsed)

func update_local_shadows(elapsed:float)->void:
	if not is_instance_valid(world) or not is_instance_valid(viewport):return
	shadow_clock+=clampf(elapsed,0.,.25)
	if shadow_clock<.8 and shadow_origin.is_finite():return
	shadow_clock=0.0
	var camera:=viewport.get_camera_3d()
	if camera==null:return
	var origin:=camera.global_position
	if not shadow_origin.is_finite() or origin.distance_squared_to(shadow_origin)>=9.0:
		ExpeditionGraphicsProfile.refresh_local_shadows(world,tier,origin)
		shadow_origin=origin

## Two slow windows reduce load; three fast windows raise quality by one
## step. A cooldown prevents oscillation. Manual profiles never change.
func observe(delta:float)->void:
	if not active or not is_finite(delta) or delta<=0.:return
	# Suspended tabs, debugger stops and loading spikes must not bias adaptation.
	if delta>0.5:
		reset_sampling(true)
		return
	cooldown=maxf(0.,cooldown-delta)
	sample_time+=delta
	samples+=1
	if sample_time<3.:return
	measured_fps=float(samples)/sample_time
	samples=0
	sample_time=0.
	if mode!="auto" or cooldown>0.:return
	var display_cap:=minf(float(cap),display_rate)
	if measured_fps<display_cap*.70:
		slow_windows+=1
		fast_windows=0
	elif measured_fps>=display_cap*.92:
		fast_windows+=1
		slow_windows=0
	else:
		slow_windows=0
		fast_windows=0
	var ix:=PRESETS.find(tier)
	if slow_windows>=2 and ix>0:
		set_tier(PRESETS[ix-1])
		reset_sampling(true)
	elif fast_windows>=3 and ix<2:
		set_tier(PRESETS[ix+1])
		reset_sampling(true)

func status_text()->String:
	var fps:="измеряется..." if measured_fps<=0. else "%d FPS"%roundi(measured_fps)
	return "%s · %s · %d%% 3D · %s · лимит %d FPS"%[NAMES[mode],NAMES[tier],roundi(float(SCALE[tier])*100),fps,cap]
