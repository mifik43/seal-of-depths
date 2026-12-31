class_name ExpeditionFeedbackOutbox
extends RefCounted
const MAX_PACKET:=4096
const MAX_RECORDS:=512
const STATES:=["queued","sending","smtp_accepted","failed","uncertain"]
var path:String
var enabled:bool=false

func _init(directory:String)->void:
	path=directory
	if not path.is_absolute_path() or path.begins_with("user://") or path.begins_with("res://"):return
	if not DirAccess.dir_exists_absolute(path):return
	if OS.get_name() in ["Linux","macOS","FreeBSD"] and FileAccess.set_unix_permissions(path,FileAccess.UNIX_READ_OWNER|FileAccess.UNIX_WRITE_OWNER|FileAccess.UNIX_EXECUTE_OWNER)!=OK:return
	enabled=true

static func hex_id(value:Variant,length:int)->bool:
	if typeof(value)!=TYPE_STRING or value.length()!=length:return false
	for c in value:
		if not c in "0123456789abcdef":return false
	return true

static func valid_version(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()>24:return false
	var parts:PackedStringArray=value.split(".")
	if parts.size()<2 or parts.size()>4:return false
	for part in parts:
		if part.is_empty() or part.length()>6:return false
		for c in part:
			if not c in "0123456789":return false
	return true

static func valid_text(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()>1000 or value.to_utf8_buffer().size()>2000 or value.strip_edges().is_empty():return false
	for i in value.length():
		var c:int=value.unicode_at(i)
		if (c<32 and c not in [9,10]) or (c>=127 and c<=159):return false
	return true

static func valid_message(msg:Dictionary)->bool:
	return msg.size()==4 and msg.get("type")=="developer_feedback" and hex_id(msg.get("id"),32) and valid_version(msg.get("app_version")) and valid_text(msg.get("message"))

func read_record(filename:String)->Dictionary:
	var file:=FileAccess.open(filename,FileAccess.READ)
	if file==null or file.get_length()>8192:return {}
	var raw:Variant=JSON.parse_string(file.get_as_text())
	if typeof(raw)!=TYPE_DICTIONARY:return {}
	return raw

func receipt(msg:Dictionary,status:String)->Dictionary:
	return {"type":"developer_feedback_receipt","id":msg.get("id","") if hex_id(msg.get("id"),32) else "","status":status}

func submit(account:String,msg:Dictionary,now:int)->Dictionary:
	if not valid_message(msg):return receipt(msg,"invalid")
	if not hex_id(account,64):return receipt(msg,"auth_required")
	if not enabled:return receipt(msg,"disabled")
	var marker:String=("feedback-rate-v1:"+account).sha256_text()
	var id:String=("feedback-receipt-v1:"+account+":"+str(msg.id)).sha256_text()
	var file_path:=path.path_join(id+".json")
	if FileAccess.file_exists(file_path):
		var old:=read_record(file_path)
		if old.get("schema")!=1 or old.get("receipt")!=id or old.get("account_marker")!=marker or old.get("app_version")!=msg.app_version or old.get("message")!=msg.message or old.get("status") not in STATES:
			return receipt(msg,"conflict")
		return receipt(msg,str(old.status))
	var files:=DirAccess.get_files_at(path)
	if files.size()>=MAX_RECORDS:return receipt(msg,"full")
	var hour:=0
	var day:=0
	for name in files:
		if not name.ends_with(".json") or not hex_id(name.trim_suffix(".json"),64):continue
		var record:=read_record(path.path_join(name))
		if record.is_empty() or record.get("schema")!=1 or typeof(record.get("created_at")) not in [TYPE_FLOAT,TYPE_INT] or not hex_id(record.get("account_marker"),64):return receipt(msg,"unavailable")
		if record.account_marker!=marker:continue
		var age:=now-int(record.created_at)
		if age<86400:day+=1
		if age<3600:hour+=1
	if hour>=3 or day>=10:return receipt(msg,"rate_limited")
	var record:Dictionary={"schema":1,"receipt":id,"account_marker":marker,"app_version":msg.app_version,"message":msg.message,"created_at":now,"status":"queued","attempts":0,"next_attempt":now}
	var temp:=path.path_join("."+id+".tmp")
	var output:=FileAccess.open(temp,FileAccess.WRITE)
	if output==null:return receipt(msg,"unavailable")
	if OS.get_name() in ["Linux","macOS","FreeBSD"] and FileAccess.set_unix_permissions(temp,FileAccess.UNIX_READ_OWNER|FileAccess.UNIX_WRITE_OWNER)!=OK:
		output.close()
		DirAccess.remove_absolute(temp)
		return receipt(msg,"unavailable")
	output.store_string(JSON.stringify(record))
	output.flush()
	var error:=output.get_error()
	output.close()
	if error!=OK or DirAccess.rename_absolute(temp,file_path)!=OK:
		DirAccess.remove_absolute(temp)
		return receipt(msg,"unavailable")
	return receipt(msg,"queued")
