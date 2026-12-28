class_name ExpeditionSave
extends RefCounted
const PATH:="user://seal_godot_lab_v1.json"
const LIMIT:=256*1024
const PORTABLE_PREFIX:="SEAL-GODOT-1:"
const PORTABLE_LIMIT:=((LIMIT+2)/3)*4+100

static func exists()->bool:
	return FileAccess.file_exists(PATH)

static func save(state:ExpeditionState,path:String=PATH)->bool:
	if state==null or not state.active_enemy.is_empty():
		return false
	var data:=JSON.stringify(state.save_data())
	if data.to_utf8_buffer().size()>LIMIT:
		return false
	var tmp:=path+".tmp"
	var file:=FileAccess.open(tmp,FileAccess.WRITE)
	if not file:
		return false
	file.store_string(data)
	file.flush()
	var ok:=file.get_error()==OK
	file.close()
	if not ok:
		return false
	return DirAccess.rename_absolute(ProjectSettings.globalize_path(tmp),ProjectSettings.globalize_path(path))==OK

static func load_saved(path:String=PATH)->ExpeditionState:
	var file:=FileAccess.open(path,FileAccess.READ)
	if not file or file.get_length()>LIMIT:
		return null
	var data:Variant=JSON.parse_string(file.get_as_text())
	file.close()
	return ExpeditionState.load_data(data)


## Offline transfer only. The checksum detects damaged copies, not cheating.
static func portable_code(state:ExpeditionState)->String:
	if state==null or not state.active_enemy.is_empty():
		return ""
	var data:=JSON.stringify(state.save_data())
	var bytes:=data.to_utf8_buffer()
	if bytes.size()>LIMIT:
		return ""
	return PORTABLE_PREFIX+Marshalls.raw_to_base64(bytes)+":"+data.sha256_text()

static func from_portable(text:String)->ExpeditionState:
	if text.length()>PORTABLE_LIMIT:
		return null
	var code:=text.strip_edges()
	if not code.begins_with(PORTABLE_PREFIX):
		return null
	var tail:=code.trim_prefix(PORTABLE_PREFIX)
	var items:=tail.split(":")
	if items.size()!=2 or items[0].is_empty() or items[0].length()%4!=0 or items[1].length()!=64:
		return null
	var regex:=RegEx.new()
	if regex.compile("^[A-Za-z0-9+/]+={0,2}$")!=OK or regex.search(items[0])==null:
		return null
	var bytes:=Marshalls.base64_to_raw(items[0])
	if bytes.is_empty() or bytes.size()>LIMIT or Marshalls.raw_to_base64(bytes)!=items[0]:
		return null
	# Hex digest over the raw bytes avoids decoding corrupted or non-UTF8 input.
	var context:=HashingContext.new()
	context.start(HashingContext.HASH_SHA256)
	context.update(bytes)
	if context.finish().hex_encode()!=items[1]:
		return null
	var data:=bytes.get_string_from_utf8()
	if data.to_utf8_buffer()!=bytes:
		return null
	return ExpeditionState.load_data(JSON.parse_string(data))

static func read_control_mode()->String:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:
		return "auto"
	var value:Variant=config.get_value("controls","mode","auto")
	return str(value) if value in ["auto","desktop","mobile"] else "auto"

static func write_control_mode(value:String)->bool:
	if not value in ["auto","desktop","mobile"]:
		return false
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","mode",value)
	return config.save("user://seal_controls.cfg")==OK

static func resolve_mobile(mode:String,native_mobile:bool,web_touch:bool)->bool:
	if mode=="mobile":
		return true
	if mode=="desktop":
		return false
	return native_mobile or web_touch


static func read_full_hints()->bool:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:return false
	return config.get_value("controls","full_hints",false)==true

static func write_full_hints(value:bool)->bool:
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","full_hints",value)
	return config.save("user://seal_controls.cfg")==OK

## Independent touch HUD preference; a UI change never alters a hero save.
static func read_compact_mobile()->bool:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:return true
	return config.get_value("controls","compact_mobile_v28",true)!=false

static func write_compact_mobile(value:bool)->bool:
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","compact_mobile_v28",value)
	return config.save("user://seal_controls.cfg")==OK

## Local input preferences, not character progress or cloud save fields.
static func read_touch_sensitivity()->float:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:return 1.0
	var value:Variant=config.get_value("controls","touch_sensitivity",1.0)
	if typeof(value) not in [TYPE_FLOAT,TYPE_INT] or not is_finite(float(value)) or float(value)<.6 or float(value)>2.0:return 1.0
	return float(value)

static func write_touch_sensitivity(value:float)->bool:
	if not is_finite(value) or value<.6 or value>2.0:return false
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","touch_sensitivity",value)
	return config.save("user://seal_controls.cfg")==OK

static func read_edge_sprint()->bool:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:return true
	return config.get_value("controls","edge_sprint",true)!=false

static func write_edge_sprint(value:bool)->bool:
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","edge_sprint",value)
	return config.save("user://seal_controls.cfg")==OK

## Device-local seasonal preference. Auto is a festive visual period, not a
## deadline for rewards; force-on/off remain available at any date.
static func read_winter_mode()->String:
	var config:=ConfigFile.new()
	if config.load("user://seal_controls.cfg")!=OK:return "auto"
	var value:Variant=config.get_value("graphics","winter","auto")
	return str(value) if value in ["auto","on","off"] else "auto"

static func write_winter_mode(value:String)->bool:
	if not value in ["auto","on","off"]:return false
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("graphics","winter",value)
	return config.save("user://seal_controls.cfg")==OK


static func read_minimap()->bool:
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	return config.get_value("controls","minimap",true)!=false

static func write_minimap(value:bool)->bool:
	var config:=ConfigFile.new()
	config.load("user://seal_controls.cfg")
	config.set_value("controls","minimap",value)
	return config.save("user://seal_controls.cfg")==OK
