class_name ExpeditionSave
extends RefCounted
const PATH:="user://seal_godot_lab_v1.json"
const LIMIT:=256*1024

static func exists()->bool:
	return FileAccess.file_exists(PATH)

static func save(state:ExpeditionState,path:String=PATH)->bool:
	if not state.active_enemy.is_empty():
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
