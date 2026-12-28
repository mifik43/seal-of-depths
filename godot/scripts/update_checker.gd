class_name ExpeditionUpdateChecker
extends Node
## Optional startup check for native Android previews only. No account data,
## arbitrary destinations, downloaded code execution, or silent installation.
## Android's normal installer verifies the APK's signing certificate.
signal update_available(manifest:Dictionary)
const ORIGIN:="https://seal-of-depths-3d.maroonstoat4096.chatgpt.site"
const MANIFEST_URL:=ORIGIN+"/update.json"
const DOWNLOAD_PAGE:=ORIGIN+"/android.html"
const PACKAGE_ID:="org.sealofdepths.game.preview10"
const MANIFEST_LIMIT:=8192
const MAX_VERSION_CODE:=2100000000
const MAX_APK_SIZE:=256*1024*1024
const MAX_CHUNK_SIZE:=20*1024*1024
const MAX_CHUNKS:=16
var checked:bool=false
var installed_code:int=0
var request:HTTPRequest
var dialog:ConfirmationDialog
var prompt_gate:Callable

static func integer_between(value:Variant,lo:int,hi:int)->bool:
	return typeof(value) in [TYPE_INT,TYPE_FLOAT] and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

static func valid_version_name(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()>32:
		return false
	var fields:PackedStringArray=value.split(".")
	if fields.size()!=3:return false
	for field in fields:
		if field.is_empty() or field.length()>10:return false
		for c in field:
			if not c in "0123456789":return false
		if field.length()>1 and field.begins_with("0"):return false
	return true

static func preview_version_code(version_name:String)->int:
	# The current public preview series uses 0.N.0 -> Android versionCode N.
	# A future release with a different mapping can set the explicit project
	# property application/config/android_preview_version_code.
	if not valid_version_name(version_name):return 0
	var fields:=version_name.split(".")
	if fields[0]!="0" or fields[2]!="0":return 0
	var value:=int(fields[1])
	return value if integer_between(value,1,MAX_VERSION_CODE) else 0

static func current_version_code()->int:
	var explicit:Variant=ProjectSettings.get_setting("application/config/android_preview_version_code",null)
	if explicit!=null:
		return int(explicit) if integer_between(explicit,1,MAX_VERSION_CODE) else 0
	return preview_version_code(str(ProjectSettings.get_setting("application/config/version","")))

static func valid_sha(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()!=64:return false
	for c in value:
		if not c in "0123456789abcdef":return false
	return true

static func chunk_path(version:int,index:int)->String:
	return "/android-v%d-part-%02d.bin"%[version,index]

static func validate_manifest(raw:Variant)->Dictionary:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=6:return {}
	if raw.get("package")!=PACKAGE_ID or not integer_between(raw.get("version_code"),1,MAX_VERSION_CODE) or not valid_version_name(raw.get("version_name")) or not valid_sha(raw.get("sha256")):
		return {}
	if not integer_between(raw.get("size"),1,MAX_APK_SIZE) or typeof(raw.get("chunks"))!=TYPE_ARRAY or raw.chunks.is_empty() or raw.chunks.size()>MAX_CHUNKS:
		return {}
	var version:=int(raw.version_code)
	var total:int=0
	var chunks:Array=[]
	for i in range(raw.chunks.size()):
		var part:Variant=raw.chunks[i]
		if typeof(part)!=TYPE_DICTIONARY or part.size()!=2 or part.get("path")!=chunk_path(version,i+1) or not integer_between(part.get("size"),1,MAX_CHUNK_SIZE):
			return {}
		total+=int(part.size)
		if total>MAX_APK_SIZE:return {}
		chunks.append({"path":chunk_path(version,i+1),"size":int(part.size)})
	if total!=int(raw.size):return {}
	return {"package":PACKAGE_ID,"version_code":version,"version_name":str(raw.version_name),"sha256":str(raw.sha256),"size":total,"chunks":chunks}

static func decode_response(result:int,status:int,body:PackedByteArray)->Dictionary:
	if result!=HTTPRequest.RESULT_SUCCESS or status!=200 or body.is_empty() or body.size()>MANIFEST_LIMIT:return {}
	var parser:=JSON.new()
	if parser.parse(body.get_string_from_utf8())!=OK:return {}
	return validate_manifest(parser.data)

static func newer_version(manifest:Dictionary,local_code:int)->bool:
	return not manifest.is_empty() and integer_between(local_code,1,MAX_VERSION_CODE) and integer_between(manifest.get("version_code"),local_code+1,MAX_VERSION_CODE)

func startup_check(can_prompt:Callable=Callable())->void:
	prompt_gate=can_prompt
	if checked or OS.get_name()!="Android" or OS.has_feature("web"):
		return
	checked=true
	installed_code=current_version_code()
	if installed_code==0:return
	request=HTTPRequest.new()
	request.timeout=8
	request.max_redirects=0
	request.body_size_limit=MANIFEST_LIMIT
	add_child(request)
	request.request_completed.connect(_completed)
	# Default HTTPS TLS verification remains enabled. No credentials or
	# session tokens are sent, and redirects are not accepted.
	var err:=request.request(MANIFEST_URL,PackedStringArray(["Accept: application/json","Cache-Control: no-cache"]),HTTPClient.METHOD_GET)
	if err!=OK:
		request.queue_free()
		request=null

func _completed(result:int,status:int,_headers:PackedStringArray,body:PackedByteArray)->void:
	var manifest:=decode_response(result,status,body)
	if is_instance_valid(request):request.queue_free()
	request=null
	if not newer_version(manifest,installed_code):
		return # offline, malformed, old and already-current are nonblocking
	update_available.emit(manifest)
	call_deferred("_offer",manifest)

func _offer(manifest:Dictionary)->void:
	if prompt_gate.is_valid() and not bool(prompt_gate.call()):return
	if not newer_version(manifest,installed_code) or is_instance_valid(dialog):return
	dialog=ConfirmationDialog.new()
	dialog.title="Доступно обновление"
	dialog.dialog_text="Печать глубин "+str(manifest.version_name)+"\n\nНовая версия готова ("+str(ceili(float(manifest.size)/1048576.0))+" МБ).\nОткроется официальный сайт игры. Установка —\nтолько после твоего подтверждения в Android.\n\nСтарое приложение удалять не нужно."
	dialog.dialog_autowrap=true
	dialog.ok_button_text="Скачать обновление"
	dialog.cancel_button_text="Позже"
	dialog.exclusive=true
	add_child(dialog)
	dialog.confirmed.connect(_open_download)
	dialog.popup_centered(Vector2i(640,320))

func _open_download()->void:
	# A fixed URL, never a URL supplied by the manifest. Android/browser
	# owns download and installation permission; this app cannot bypass it.
	if OS.shell_open(DOWNLOAD_PAGE)!=OK:
		var notice:=AcceptDialog.new()
		notice.title="Не удалось открыть браузер"
		notice.dialog_text="Открой сайт игры в браузере самостоятельно."
		add_child(notice)
		notice.popup_centered(Vector2i(500,180))
