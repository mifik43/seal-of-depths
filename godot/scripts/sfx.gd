class_name ExpeditionSFX
extends Node
## Original layered Foley and stereo environmental loops (no samples/music).
## Pool replaces only the oldest voice when saturated, preserving overlap.
const ROOT:="res://assets/sfx/"
const VOICE_COUNT:=8
const VARIANTS:={
	"step_stone":4,"step_dirt":4,"step_grass":4,"step_wood":4,"step_metal":4,"step_snow":4,"step_sand":4,"step_water":4,
	"swing":3,"hit":3,"guard":3,"loot":2,"chest":2,"rune":2,"magic":2,"heal":2,"hurt":2,
	"craft":3,"gather":3,"mine":3,"chop":3,"water":2,"wolf":3,"dragon":3,"level":2,"transition":2,"door":2,
	"potion":2,"trade":2,"jump":2,"build":2,"break":2,"ui":2
}
const ALIASES:={"block":"guard","open":"chest","footstep":"step_stone","howl":"wolf","roar":"dragon","hammer":"craft","woodcut":"chop","herb":"gather","levelup":"level","teleport":"transition","damage":"hurt"}
const SURFACES:=["stone","dirt","grass","wood","metal","snow","sand","water"]
const AREAS:=["dungeon","cave","forest","town","road","coast"]
const SILENT_DB:=-64.0
const AMBIENCE_DB:=-30.0
var enabled:bool=true:
	set(value):
		if enabled==value:return
		enabled=value
		if not is_node_ready():return
		if not enabled:_silence()
		elif _audible():_sync_ambience()
var sounds:Dictionary={}
var ambient_streams:Dictionary={}
var voices:Array[AudioStreamPlayer]=[]
var voice_age:Array[int]=[]
var voice_ids:Array[String]=[]
var last_variant:Dictionary={}
var ambient_players:Array[AudioStreamPlayer]=[]
var ambient_targets:Array[float]=[]
var ambient_index:int=-1
var current_ambient:String=""
var requested_ambient:String=""
var manual_paused:bool=false
var app_hidden:bool=false
var focus_lost:bool=false
var activated:bool=false
var effects_level:float=1.0
var ambience_level:float=1.0
var play_serial:int=0
var step_clock:float=0.0
var was_moving:bool=false
var rng:=RandomNumberGenerator.new()

func _ready()->void:
	rng.randomize()
	for i in range(VOICE_COUNT):
		var voice:=AudioStreamPlayer.new()
		voice.volume_db=-23
		add_child(voice)
		voices.append(voice)
		voice_age.append(0)
		voice_ids.append("")
	for i in range(2):
		var player:=AudioStreamPlayer.new()
		player.volume_db=SILENT_DB
		add_child(player)
		ambient_players.append(player)
		ambient_targets.append(SILENT_DB)

func _audible()->bool:
	return enabled and not manual_paused and not app_hidden and not focus_lost and is_node_ready()

func set_levels(effects:float,ambience:float)->void:
	effects_level=clampf(effects,0.0,1.0)
	ambience_level=clampf(ambience,0.0,1.0)
	if effects_level<=0:
		for voice in voices:voice.stop()
	if ambient_index>=0:ambient_targets[ambient_index]=_ambient_db()

func set_paused(value:bool)->void:
	if manual_paused==value:return
	manual_paused=value
	if manual_paused:_silence()
	elif _audible():_sync_ambience()

func _notification(what:int)->void:
	if what==NOTIFICATION_APPLICATION_PAUSED:
		app_hidden=true
		_silence()
	elif what==NOTIFICATION_APPLICATION_RESUMED:
		app_hidden=false
		if _audible():_sync_ambience()
	elif what==NOTIFICATION_APPLICATION_FOCUS_OUT:
		focus_lost=true
		_silence()
	elif what==NOTIFICATION_APPLICATION_FOCUS_IN:
		focus_lost=false
		if _audible():_sync_ambience()

func _silence()->void:
	for voice in voices:voice.stop()
	for i in range(ambient_players.size()):
		ambient_players[i].stop()
		ambient_players[i].volume_db=SILENT_DB
		ambient_targets[i]=SILENT_DB
	ambient_index=-1
	current_ambient=""
	step_clock=0.0
	was_moving=false

func _variants(id:String)->Array:
	if sounds.has(id):return sounds[id]
	var found:Array=[]
	for i in range(1,int(VARIANTS[id])+1):
		var path:=ROOT+id+"_"+str(i)+".ogg"
		if ResourceLoader.exists(path):
			var stream:=load(path) as AudioStream
			if stream!=null:found.append(stream)
	sounds[id]=found
	return found

func _volume(id:String,gain:float)->float:
	# Leave >3dB worst-case sum headroom even with all 8 active voices.
	var base:float=-23
	if id.begins_with("step_"):base=-26.0
	elif id in ["wolf","dragon","hit","guard","magic","level","transition"]:base=-21.0
	elif id in ["ui","trade"]:base=-27.0
	return minf(-20.0,base+linear_to_db(clampf(gain,0.01,1.15)*maxf(effects_level,0.01)))

func play(id:String,gain:float=1.0)->void:
	if not _audible() or not is_finite(gain) or gain<=0:return
	var effect_id:String=ALIASES.get(id,id)
	if not VARIANTS.has(effect_id):return
	activated=true
	_sync_ambience()
	if effects_level<=0:return
	var choices:=_variants(effect_id)
	if choices.is_empty():return
	var index:=rng.randi_range(0,choices.size()-1)
	if choices.size()>1 and index==int(last_variant.get(effect_id,-1)):
		index=(index+1+rng.randi_range(0,choices.size()-2))%choices.size()
	last_variant[effect_id]=index
	var slot:int=-1
	var oldest:int=0
	for i in range(voices.size()):
		if not voices[i].playing:
			slot=i;break
		if voice_age[i]<voice_age[oldest]:oldest=i
	if slot<0:slot=oldest
	play_serial+=1
	voice_age[slot]=play_serial
	voice_ids[slot]=effect_id
	var player:=voices[slot]
	player.stop()
	player.stream=choices[index]
	player.volume_db=_volume(effect_id,gain)
	# Small pitch jitter only for physically variable contacts.
	player.pitch_scale=rng.randf_range(.94,1.06) if effect_id.begins_with("step_") or effect_id in ["swing","hit","craft","mine","chop","gather","guard"] else 1.0
	player.play()

static func surface_id(surface:String)->String:
	var normalized:=surface.to_lower()
	match normalized:
		"forest","herb","meadow":return "grass"
		"road","soil","earth","mud":return "dirt"
		"floor","cobblestone","rock","cave","dungeon","paving":return "stone"
		"plank","bridge":return "wood"
		"ice":return "snow"
		"beach","gravel":return "sand"
		"river","lake":return "water"
	return normalized if normalized in SURFACES else "stone"

func footstep(surface:String="stone",running:bool=false)->void:
	play("step_"+surface_id(surface),1.08 if running else .93)

func update_motion(delta:float,moving:bool,running:bool,surface:String="stone")->void:
	if not _audible() or not moving:
		was_moving=false
		step_clock=0.0
		return
	if not was_moving:
		footstep(surface,running)
		was_moving=true
		step_clock=.30 if running else .49
		return
	step_clock-=clampf(delta,0.0,.22)
	if step_clock<=0:
		footstep(surface,running)
		step_clock=(.29 if running else .48)*rng.randf_range(.92,1.08)

static func ambience_id(area:String,is_night:bool=false)->String:
	var name_value:=area.to_lower()
	match name_value:
		"city","village","camp","settlement":name_value="town"
		"wild","wilds","woods","highlands","outdoors","meadow":name_value="forest"
		"crypt","ruins","basement":name_value="dungeon"
		"mine","mines","grottos":name_value="cave"
		"frontier","path","travel":name_value="road"
		"shore","beach","river":name_value="coast"
	if name_value not in AREAS:return ""
	return "amb_"+name_value+("_night" if is_night and name_value not in ["dungeon","cave"] else "")

func set_ambience(area:String,is_night:bool=false)->void:
	requested_ambient=ambience_id(area,is_night)
	if _audible():_sync_ambience()

func _ambient_db()->float:
	return AMBIENCE_DB+linear_to_db(maxf(ambience_level,.0001)) if ambience_level>0 else SILENT_DB

func _ambient_stream(id:String)->AudioStreamOggVorbis:
	if ambient_streams.has(id):return ambient_streams[id]
	var path:=ROOT+id+".ogg"
	if not ResourceLoader.exists(path):return null
	var stream:=load(path) as AudioStreamOggVorbis
	if stream!=null:
		stream.loop=true
		stream.loop_offset=0.0
		ambient_streams[id]=stream
	return stream

func _sync_ambience()->void:
	if not activated or not _audible():return
	if requested_ambient==current_ambient:
		if ambient_index>=0:ambient_targets[ambient_index]=_ambient_db()
		return
	if ambient_index>=0:ambient_targets[ambient_index]=SILENT_DB
	current_ambient=requested_ambient
	if current_ambient=="":
		ambient_index=-1
		return
	var stream:=_ambient_stream(current_ambient)
	if stream==null:
		ambient_index=-1
		return
	ambient_index=1-ambient_index if ambient_index>=0 else 0
	var player:=ambient_players[ambient_index]
	player.stop()
	player.stream=stream
	player.volume_db=SILENT_DB
	ambient_targets[ambient_index]=_ambient_db()
	player.play()

func _process(delta:float)->void:
	if not _audible():return
	for i in range(ambient_players.size()):
		var player:=ambient_players[i]
		var target:=ambient_targets[i]
		player.volume_db=move_toward(player.volume_db,target,46.0*minf(delta,.25))
		if i!=ambient_index and player.volume_db<=SILENT_DB+.1:player.stop()

func _exit_tree()->void:
	_silence()
	for voice in voices:voice.stream=null
	for player in ambient_players:player.stream=null
	sounds.clear()
	ambient_streams.clear()
