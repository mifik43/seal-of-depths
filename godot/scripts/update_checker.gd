class_name ExpeditionUpdateChecker
extends Node
## Native Android preview updates. Strict fixed-origin manifests, disposable
## private downloads, verified APK bytes, and the system package installer.
## Never installs silently or touches game saves.
signal update_available(manifest:Dictionary)
const ORIGIN:="https://seal-of-depths-3d.maroonstoat4096.chatgpt.site"
const MANIFEST_URL:=ORIGIN+"/update-v20.json"
const DOWNLOAD_PAGE:=ORIGIN+"/android.html" # legacy first-install page only
const SIGNER_SHA256:="97804ac1113647b870eecd75968cf78afe81d5245cf736f25646085140131267"
const PACKAGE_ID:="org.sealofdepths.game.preview20"
const MANIFEST_LIMIT:=8192
const MIN_VERSION_CODE:=20
const MAX_VERSION_CODE:=2100000000
const MAX_APK_SIZE:=256*1024*1024
const MAX_CHUNK_SIZE:=20*1024*1024
const MAX_CHUNKS:=16
const MAX_MANIFEST_RETRIES:=2
const MAX_PART_RETRIES:=2
const MAX_TOTAL_RETRIES:=8
const MAX_MANIFEST_REFRESHES:=2
var checked:bool=false
var installed_code:int=0
var request:HTTPRequest
var dialog:ConfirmationDialog
var prompt_gate:Callable
var pending:Dictionary={}
var manual_requested:bool=false
var cache:ExpeditionUpdateCache
var transfer:HTTPRequest
var progress_dialog:AcceptDialog
var progress:ProgressBar
var progress_label:Label
var downloading:bool=false
var installer_waiting:bool=false
var manifest_retry:int=0
var manifest_refreshing:bool=false
var manifest_waiting:bool=false
var manifest_epoch:int=0
var operation_epoch:int=0
var part_retries:int=0
var total_retries:int=0
var refreshes:int=0
var last_diagnostic:String=""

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
	if raw.get("package")!=PACKAGE_ID or not integer_between(raw.get("version_code"),MIN_VERSION_CODE,MAX_VERSION_CODE) or not valid_version_name(raw.get("version_name")) or not valid_sha(raw.get("sha256")):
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
	if checked or not _native_android():return
	checked=true
	installed_code=current_version_code()
	if installed_code==0:return
	# Successful installs leave old APK cache behind until the next launch.
	# This deletes only four updater-owned filenames, never any save.
	var cache_dir:=_private_update_path()
	if not cache_dir.is_empty():ExpeditionUpdateCache.new(cache_dir).discard_installed(installed_code)
	_check_manifest(false)

func _native_android()->bool:
	return OS.get_name()=="Android" and not OS.has_feature("web")

func manual_check()->void:
	if not _native_android():return
	if downloading:
		if is_instance_valid(progress_dialog):progress_dialog.popup_centered(_dialog_size(640,300))
		return
	if is_instance_valid(request) or manifest_waiting:
		manual_requested=true;return
	# A previously verified candidate remains installable offline, including
	# after the user returns from Android's unknown-source permission screen.
	if cache!=null and not pending.is_empty() and cache.completed_file()==ExpeditionUpdateCache.READY and cache.verify_complete() and newer_version(pending,installed_code):
		_offer_install();return
	installed_code=current_version_code()
	if installed_code==0:
		_notice("Не удалось проверить обновления","Не удалось определить установленную версию. [installed_version]");return
	# Do not reuse an old startup manifest indefinitely. A manual check
	# always asks the fixed official endpoint again before downloading.
	_check_manifest(true)

static func failure_kind(result:int,status:int)->String:
	# Redirect/TLS errors never get a weaker transport or arbitrary destination.
	if result in [HTTPRequest.RESULT_TLS_HANDSHAKE_ERROR,HTTPRequest.RESULT_REDIRECT_LIMIT_REACHED]:return "fatal"
	if status in [404,410]:return "rollover"
	if status in [408,425,429] or (status>=500 and status<=599):return "retry"
	if result in [HTTPRequest.RESULT_CHUNKED_BODY_SIZE_MISMATCH,HTTPRequest.RESULT_CANT_CONNECT,HTTPRequest.RESULT_CANT_RESOLVE,HTTPRequest.RESULT_CONNECTION_ERROR,HTTPRequest.RESULT_NO_RESPONSE,HTTPRequest.RESULT_REQUEST_FAILED,HTTPRequest.RESULT_TIMEOUT]:return "retry"
	return "fatal"

static func result_name(result:int)->String:
	match result:
		HTTPRequest.RESULT_SUCCESS:return "SUCCESS"
		HTTPRequest.RESULT_CHUNKED_BODY_SIZE_MISMATCH:return "CHUNKED_BODY_SIZE_MISMATCH"
		HTTPRequest.RESULT_CANT_CONNECT:return "CANT_CONNECT"
		HTTPRequest.RESULT_CANT_RESOLVE:return "CANT_RESOLVE"
		HTTPRequest.RESULT_CONNECTION_ERROR:return "CONNECTION_ERROR"
		HTTPRequest.RESULT_TLS_HANDSHAKE_ERROR:return "TLS_HANDSHAKE_ERROR"
		HTTPRequest.RESULT_NO_RESPONSE:return "NO_RESPONSE"
		HTTPRequest.RESULT_BODY_SIZE_LIMIT_EXCEEDED:return "BODY_SIZE_LIMIT_EXCEEDED"
		HTTPRequest.RESULT_BODY_DECOMPRESS_FAILED:return "BODY_DECOMPRESS_FAILED"
		HTTPRequest.RESULT_REQUEST_FAILED:return "REQUEST_FAILED"
		HTTPRequest.RESULT_DOWNLOAD_FILE_CANT_OPEN:return "DOWNLOAD_FILE_CANT_OPEN"
		HTTPRequest.RESULT_DOWNLOAD_FILE_WRITE_ERROR:return "DOWNLOAD_FILE_WRITE_ERROR"
		HTTPRequest.RESULT_REDIRECT_LIMIT_REACHED:return "REDIRECT_LIMIT_REACHED"
		HTTPRequest.RESULT_TIMEOUT:return "TIMEOUT"
	return "UNKNOWN"

func _http_diagnostic(stage:String,result:int,status:int)->void:
	last_diagnostic="%s · HTTP %s · %s (%d)"%[stage,str(status) if status>0 else "—",result_name(result),result]
	if downloading and not pending.is_empty():last_diagnostic+=" · версия "+str(pending.version_name)

func _detail(message:String)->String:
	return message+("\n\nДиагностика: "+last_diagnostic if not last_diagnostic.is_empty() else "")

func _later(seconds:float,action:Callable)->void:
	get_tree().create_timer(seconds).timeout.connect(action,CONNECT_ONE_SHOT)

func _check_manifest(manual:bool,refresh:bool=false)->void:
	manual_requested=manual
	manifest_refreshing=refresh
	manifest_retry=0
	manifest_epoch+=1
	manifest_waiting=false
	if not refresh:last_diagnostic=""
	_send_manifest()

func _send_manifest_http(node:HTTPRequest)->int:
	# Fixed HTTPS endpoint, verified TLS, no credentials or redirects.
	return node.request(MANIFEST_URL,PackedStringArray(["Accept: application/json","Cache-Control: no-cache, no-store, max-age=0","Pragma: no-cache","Accept-Encoding: identity"]),HTTPClient.METHOD_GET)

func _send_manifest()->void:
	manifest_waiting=false
	request=HTTPRequest.new()
	request.timeout=20
	request.max_redirects=0
	request.body_size_limit=MANIFEST_LIMIT
	request.accept_gzip=false
	add_child(request)
	request.request_completed.connect(_completed)
	var err:=_send_manifest_http(request)
	if err!=OK:
		request.queue_free()
		request=null
		_http_diagnostic("манифест: запуск запроса Godot "+str(err),HTTPRequest.RESULT_REQUEST_FAILED,0)
		_manifest_failure(HTTPRequest.RESULT_REQUEST_FAILED,0)

func _manifest_failure(result:int,status:int)->void:
	var retryable:=failure_kind(result,status) in ["retry","rollover"]
	if retryable and manifest_retry<MAX_MANIFEST_RETRIES:
		manifest_retry+=1
		var token:=manifest_epoch
		manifest_waiting=true
		if manifest_refreshing and is_instance_valid(progress_label):
			progress_label.text="Обновляем список файлов · повтор %d/%d"%[manifest_retry,MAX_MANIFEST_RETRIES]
		_later(float(manifest_retry*2-1),func():
			if token==manifest_epoch and manifest_waiting:_send_manifest())
		return
	var manual:=manual_requested
	var refresh:=manifest_refreshing
	manual_requested=false
	manifest_waiting=false
	manifest_refreshing=false
	if refresh:_fail_download("Не удалось получить актуальный список файлов. Завершённые части сохранены.")
	elif manual:_notice("Не удалось проверить обновления",_detail("Проверь интернет и повтори попытку."))

func _completed(result:int,status:int,_headers:PackedStringArray,body:PackedByteArray)->void:
	if is_instance_valid(request):request.queue_free()
	request=null
	var manifest:=decode_response(result,status,body)
	if manifest.is_empty():
		_http_diagnostic("манифест",result,status)
		if result==HTTPRequest.RESULT_SUCCESS and status==200:last_diagnostic+=" · неверный JSON, пакет или схема"
		_manifest_failure(result,status)
		return
	var manual:=manual_requested
	var refresh:=manifest_refreshing
	manual_requested=false
	manifest_refreshing=false
	manifest_waiting=false
	if not newer_version(manifest,installed_code):
		if refresh:
			last_diagnostic="манифест: на сервере нет более новой версии"
			_fail_download("Текущая версия доступна, обновление остановлено.")
		elif manual:
			pending={}
			_notice("Версия актуальна","У тебя установлена актуальная версия игры.")
		return
	if refresh:
		if not downloading:return
		if int(manifest.version_code)<int(pending.version_code):
			last_diagnostic="манифест: сервер вернул более старую цель"
			_fail_download("Версия на сервере изменяется. Повтори попытку позже.");return
		var changed:bool=manifest!=pending
		pending=manifest
		if not cache.prepare(pending):
			last_diagnostic="кэш обновления: "+cache.last_error
			_fail_download("Не удалось подготовить загрузку. Проверь свободное место.");return
		part_retries=0
		if is_instance_valid(progress):
			progress.max_value=int(pending.size)
			progress.value=cache.received
		if is_instance_valid(progress_label):
			progress_label.text="Новая версия "+str(pending.version_name)+" · начинаем загрузку" if changed else "Список обновлён · продолжаем загрузку"
		call_deferred("_fetch_part")
		return
	pending=manifest
	update_available.emit(manifest)
	call_deferred("_offer",manifest,manual)

func offer_pending()->void:
	if pending.is_empty():return
	_offer(pending,true)

func _offer(manifest:Dictionary,manual:bool=false)->void:
	pending=validate_manifest(manifest)
	if not manual and prompt_gate.is_valid() and not bool(prompt_gate.call()):return
	if downloading or not newer_version(pending,installed_code):return
	if is_instance_valid(dialog):
		if dialog.visible:return
		dialog.queue_free()
	dialog=ConfirmationDialog.new()
	dialog.title="Доступно обновление"
	dialog.dialog_text="Печать глубин "+str(pending.version_name)+"\n\nНовая версия ("+str(ceili(float(pending.size)/1048576.0))+" МБ) загрузится прямо в игре.\nПосле проверки Android попросит подтвердить установку. Сохрани игру перед обновлением."
	dialog.dialog_autowrap=true
	dialog.ok_button_text="Скачать обновление"
	dialog.cancel_button_text="Позже"
	dialog.exclusive=true
	add_child(dialog)
	dialog.confirmed.connect(_begin_download)
	dialog.popup_centered(_dialog_size(640,320))

func _dialog_size(width:int,height:int)->Vector2i:
	var visible:=get_viewport().get_visible_rect().size
	return Vector2i(mini(width,maxi(240,int(visible.x)-32)),mini(height,maxi(180,int(visible.y)-32)))

func _notice(title_text:String,message:String)->void:
	var notice:=AcceptDialog.new()
	notice.title=title_text
	notice.dialog_text=message
	notice.dialog_autowrap=true
	notice.confirmed.connect(notice.queue_free)
	notice.close_requested.connect(notice.queue_free)
	add_child(notice)
	notice.popup_centered(_dialog_size(570,220))

func _private_update_path()->String:
	# Android's private files path, not game save directories or external storage.
	if not _native_android() or not Engine.has_singleton("AndroidRuntime"):
		last_diagnostic="хранилище: AndroidRuntime";return ""
	var runtime:Variant=Engine.get_singleton("AndroidRuntime")
	var activity:Variant=runtime.getActivity()
	if activity==null or not _java_ok():
		last_diagnostic="хранилище: AndroidRuntime.getActivity";return ""
	var files:Variant=activity.getFilesDir()
	if files==null or not _java_ok():
		last_diagnostic="хранилище: Activity.getFilesDir";return ""
	var path:Variant=files.getCanonicalPath()
	if not _java_ok() or typeof(path)!=TYPE_STRING or not path.begins_with("/"):
		last_diagnostic="хранилище: File.getCanonicalPath";return ""
	return String(path).path_join("android-update")

func _begin_download()->void:
	if downloading or not _native_android() or not newer_version(pending,installed_code):return
	last_diagnostic=""
	var cache_dir:=_private_update_path()
	if cache_dir.is_empty():
		_notice("Нет доступа к хранилищу",_detail("Не удалось открыть закрытый каталог Android."));return
	cache=ExpeditionUpdateCache.new(cache_dir)
	if not cache.prepare(pending):
		last_diagnostic="кэш обновления: "+cache.last_error
		_notice("Нет доступа к хранилищу",_detail("Освободи место в памяти устройства и повтори попытку."));return
	operation_epoch+=1
	part_retries=0
	total_retries=0
	refreshes=0
	downloading=true
	_show_progress()
	_fetch_part()

func _show_progress()->void:
	if is_instance_valid(progress_dialog):progress_dialog.queue_free()
	progress_dialog=AcceptDialog.new()
	progress_dialog.title="Загрузка обновления"
	progress_dialog.exclusive=true
	progress_dialog.ok_button_text="Приостановить"
	var box:=VBoxContainer.new()
	progress_label=Label.new()
	progress_label.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	progress_label.text="Подготовка…"
	box.add_child(progress_label)
	progress=ProgressBar.new()
	progress.min_value=0
	progress.max_value=int(pending.size)
	progress.value=cache.received
	box.add_child(progress)
	progress_dialog.add_child(box)
	progress_dialog.confirmed.connect(_cancel_download)
	progress_dialog.close_requested.connect(_cancel_download)
	add_child(progress_dialog)
	progress_dialog.popup_centered(_dialog_size(620,240))

func _process(_dt:float)->void:
	if downloading and is_instance_valid(progress) and is_instance_valid(transfer):
		progress.value=cache.received+mini(transfer.get_downloaded_bytes(),int(pending.chunks[cache.next_index].size))
		progress_label.text="Загрузка %d / %d МБ · можно приостановить"%[int(progress.value/1048576.0),ceili(float(pending.size)/1048576.0)]

func _send_part_http(node:HTTPRequest,path:String)->int:
	# path always comes from validate_manifest()'s generated fixed pattern.
	return node.request(ORIGIN+path,PackedStringArray(["Accept: application/octet-stream","Accept-Encoding: identity","Cache-Control: no-cache, no-store, max-age=0","Pragma: no-cache"]),HTTPClient.METHOD_GET)

func _fetch_part()->void:
	if not downloading or manifest_refreshing or manifest_waiting:return
	if cache.next_index>=pending.chunks.size():
		if is_instance_valid(progress_label):progress_label.text="Проверка SHA-256 и подписи…"
		call_deferred("_finish_download")
		return
	cache.remove(ExpeditionUpdateCache.CHUNK)
	var part:Dictionary=pending.chunks[cache.next_index]
	transfer=HTTPRequest.new()
	transfer.timeout=240
	transfer.max_redirects=0
	transfer.body_size_limit=int(part.size)
	transfer.download_file=cache.file(ExpeditionUpdateCache.CHUNK)
	transfer.accept_gzip=false
	add_child(transfer)
	transfer.request_completed.connect(_part_complete)
	var err:=_send_part_http(transfer,String(part.path))
	if err!=OK:
		transfer.queue_free();transfer=null
		_http_diagnostic("загрузка части %d/%d: запуск запроса Godot %d"%[cache.next_index+1,pending.chunks.size(),err],HTTPRequest.RESULT_REQUEST_FAILED,0)
		_handle_part_failure(HTTPRequest.RESULT_REQUEST_FAILED,0)

func _retry_part()->bool:
	if part_retries>=MAX_PART_RETRIES or total_retries>=MAX_TOTAL_RETRIES:return false
	part_retries+=1
	total_retries+=1
	cache.remove(ExpeditionUpdateCache.CHUNK)
	var token:=operation_epoch
	if is_instance_valid(progress_label):
		progress_label.text="Связь прервалась · часть %d/%d · повтор %d/%d"%[cache.next_index+1,pending.chunks.size(),part_retries,MAX_PART_RETRIES]
	_later(float(part_retries*2-1),func():
		if downloading and token==operation_epoch:_fetch_part())
	return true

func _refresh_manifest()->bool:
	if refreshes>=MAX_MANIFEST_REFRESHES or total_retries>=MAX_TOTAL_RETRIES:return false
	refreshes+=1
	total_retries+=1
	cache.remove(ExpeditionUpdateCache.CHUNK)
	var token:=operation_epoch
	# No transfer while waiting; cancellation invalidates token.
	manifest_refreshing=true
	if is_instance_valid(progress_label):progress_label.text="Версия на сервере изменилась · обновляем список файлов"
	_later(float(refreshes*2-1),func():
		if downloading and token==operation_epoch:_check_manifest(false,true))
	return true

func _handle_part_failure(result:int,status:int)->void:
	var kind:=failure_kind(result,status)
	if kind=="rollover":
		if _refresh_manifest():return
		_fail_download("Файл версии больше недоступен. Повтори проверку обновлений позже. Завершённые части сохранены.")
	elif kind=="retry":
		if _retry_part():return
		_fail_download("После ограниченного числа повторов соединение не восстановилось. Завершённые части сохранены.")
	else:
		_fail_download("Скачивание остановлено. Проверь соединение и свободное место; завершённые части сохранены.")

func _part_complete(result:int,status:int,_headers:PackedStringArray,_bytes:PackedByteArray)->void:
	if is_instance_valid(transfer):transfer.queue_free()
	transfer=null
	if not downloading:return
	if result!=HTTPRequest.RESULT_SUCCESS or status!=200:
		_http_diagnostic("загрузка части %d/%d"%[cache.next_index+1,pending.chunks.size()],result,status)
		_handle_part_failure(result,status);return
	if not cache.accept_chunk():
		last_diagnostic="часть %d/%d · HTTP 200 · %s"%[cache.next_index+1,pending.chunks.size(),cache.last_error]
		if cache.last_error=="chunk_size" and _retry_part():return
		_fail_download("Неполная часть обновления или ошибка записи. Повтори попытку.");return
	part_retries=0
	if is_instance_valid(progress):progress.value=cache.received
	call_deferred("_fetch_part")

func _cancel_download()->void:
	downloading=false
	operation_epoch+=1
	if is_instance_valid(transfer):
		transfer.cancel_request();transfer.queue_free()
	transfer=null
	if manifest_refreshing:
		manifest_epoch+=1
		manifest_refreshing=false
		manifest_waiting=false
		manual_requested=false
		if is_instance_valid(request):
			request.cancel_request();request.queue_free()
		request=null
	if cache!=null:cache.remove(ExpeditionUpdateCache.CHUNK)
	if is_instance_valid(progress_dialog):
		progress_dialog.hide();progress_dialog.queue_free()
	progress_dialog=null

func _fail_download(message:String)->void:
	_cancel_download()
	pending={}
	_notice("Обновление приостановлено",_detail(message))

func _finish_download()->void:
	if not downloading:return
	if not cache.finalize():
		last_diagnostic="проверка APK · "+cache.last_error
		_fail_download("Контрольная сумма, размер или запись APK не прошли проверку. Сохранения игры не затрагиваются.");return
	_cancel_download()
	_offer_install()

func _offer_install()->void:
	if not _native_android():return
	var confirm:=ConfirmationDialog.new()
	confirm.title="Обновление загружено"
	confirm.dialog_text="Размер и SHA-256 совпали. При установке Android проверит пакет и подпись. Сохранения остаются на устройстве."
	confirm.dialog_autowrap=true
	confirm.ok_button_text="Установить"
	confirm.cancel_button_text="Позже"
	confirm.confirmed.connect(func():confirm.queue_free();_install_verified())
	confirm.canceled.connect(confirm.queue_free)
	add_child(confirm)
	confirm.popup_centered(_dialog_size(620,250))

static func _sha256_bytes(bytes:PackedByteArray)->String:
	var digest:=HashingContext.new()
	if digest.start(HashingContext.HASH_SHA256)!=OK:return ""
	if digest.update(bytes)!=OK:return ""
	return digest.finish().hex_encode()

func _java_ok()->bool:
	return JavaClassWrapper.get_exception()==null

func _reject_candidate(title_text:String,message:String,stage:String)->void:
	last_diagnostic=stage
	if cache!=null:cache.clear()
	pending={}
	_notice(title_text,_detail(message))

func _installer_error(stage:String,message:String)->void:
	# A JNI/OS failure is not proof of a corrupt APK. Keep verified bytes
	# for a retry; only the integrity/package/signature checks may reject it.
	last_diagnostic="Android · "+stage
	installer_waiting=false
	_notice("Установка недоступна",_detail(message+" Проверенный файл сохранён. Можно повторить установку или скачать APK вручную с официальной страницы."))

func _install_verified()->void:
	if not _native_android() or installer_waiting:return
	if cache==null or not cache.verify_complete() or cache.completed_file()!=ExpeditionUpdateCache.READY:
		_reject_candidate("APK не прошёл проверку","Снова скачай обновление.","APK · SHA-256 или размер");return
	if not Engine.has_singleton("AndroidRuntime"):
		_installer_error("AndroidRuntime","В этой сборке Android нет системного установщика.");return
	var runtime:Variant=Engine.get_singleton("AndroidRuntime")
	var activity:Variant=runtime.getActivity()
	if activity==null or not _java_ok():
		_installer_error("AndroidRuntime.getActivity","Не удалось получить окно Android.");return
	var manager:Variant=activity.getPackageManager()
	if manager==null or not _java_ok():
		_installer_error("Activity.getPackageManager","Не удалось открыть менеджер пакетов.");return
	var installed_package:Variant=activity.getPackageName()
	if not _java_ok():
		_installer_error("Activity.getPackageName","Не удалось определить установленное приложение.");return
	if String(installed_package)!=PACKAGE_ID:
		_installer_error("installed package","Установленная игра относится к другой линии Android.");return
	var Version:Variant=JavaClassWrapper.wrap("android.os.Build$VERSION")
	if Version==null or not _java_ok():
		_installer_error("Build.VERSION","Не удалось определить версию Android.");return
	var sdk:int=int(Version.SDK_INT)
	if sdk<24:
		_installer_error("Build.VERSION.SDK_INT","Эта версия Android не поддерживает сборку.");return
	var apk_path:=ProjectSettings.globalize_path(cache.file(ExpeditionUpdateCache.READY))
	# GET_SIGNING_CERTIFICATES (API28+) returns the actual current signer;
	# pre-P retains GET_SIGNATURES. Never accept a missing/mismatched signer.
	var flags:=0x08000000 if sdk>=28 else 64
	var info:Variant=manager.getPackageArchiveInfo(apk_path,flags)
	if not _java_ok():
		_installer_error("PackageManager.getPackageArchiveInfo","Android не смог проверить метаданные файла.");return
	if info==null:
		_reject_candidate("Неверный APK","Android не распознал пакет.","APK · PackageManager.getPackageArchiveInfo");return
	if String(info.packageName)!=PACKAGE_ID or int(info.versionCode)!=int(pending.version_code) or String(info.versionName)!=String(pending.version_name):
		_reject_candidate("Неверный APK","Имя или версия пакета не совпали.","APK · package/version");return
	var signatures:Variant
	if sdk>=28:
		var signing_info:Variant=info.signingInfo
		if signing_info==null or not _java_ok():
			_installer_error("PackageInfo.signingInfo","Android не вернул данные о подписи.");return
		signatures=signing_info.getApkContentsSigners()
		if not _java_ok():
			_installer_error("SigningInfo.getApkContentsSigners","Android не смог прочитать подпись.");return
	else:
		signatures=info.signatures
	if typeof(signatures)!=TYPE_ARRAY or signatures.size()!=1 or signatures[0]==null:
		_reject_candidate("Неверная подпись","APK не содержит требуемую единственную подпись.","APK · signer count");return
	var cert:Variant=signatures[0].toByteArray()
	if not _java_ok() or typeof(cert)!=TYPE_PACKED_BYTE_ARRAY:
		_installer_error("Signature.toByteArray","Не удалось получить сертификат пакета.");return
	if _sha256_bytes(cert)!=SIGNER_SHA256:
		_reject_candidate("Неверная подпись","APK подписан не ключом игры.","APK · pinned signer SHA-256");return
	var Intent:Variant=JavaClassWrapper.wrap("android.content.Intent")
	if Intent==null or not _java_ok():
		_installer_error("Intent","Не удалось открыть системный Intent.");return
	var Uri:Variant=JavaClassWrapper.wrap("android.net.Uri")
	if Uri==null or not _java_ok():
		_installer_error("Uri","Не удалось открыть Android Uri.");return
	if sdk>=26:
		var allowed:Variant=manager.canRequestPackageInstalls()
		if not _java_ok():
			_installer_error("PackageManager.canRequestPackageInstalls","Не удалось проверить разрешение на установку.");return
		if not bool(allowed):
			_offer_permission(runtime,activity,Intent,Uri);return
	var Provider:Variant=JavaClassWrapper.wrap("androidx.core.content.FileProvider")
	if Provider==null or not _java_ok():
		_installer_error("FileProvider","В этой сборке недоступен безопасный провайдер файлов.");return
	var File:Variant=JavaClassWrapper.wrap("java.io.File")
	if File==null or not _java_ok():
		_installer_error("java.io.File","Не удалось получить закрытый файл.");return
	var java_file:Variant=File.File(apk_path)
	if java_file==null or not _java_ok():
		_installer_error("File.File","Не удалось открыть проверенный APK.");return
	var private_dir:Variant=activity.getFilesDir()
	if private_dir==null or not _java_ok():
		_installer_error("Activity.getFilesDir","Не удалось проверить закрытый каталог.");return
	var candidate_path:Variant=java_file.getCanonicalPath()
	if not _java_ok() or typeof(candidate_path)!=TYPE_STRING:
		_installer_error("File.getCanonicalPath (APK)","Не удалось проверить путь APK.");return
	var private_path:Variant=private_dir.getCanonicalPath()
	if not _java_ok() or typeof(private_path)!=TYPE_STRING:
		_installer_error("File.getCanonicalPath (files)","Не удалось проверить путь хранилища.");return
	if String(candidate_path)!=String(private_path)+"/android-update/verified.apk":
		_reject_candidate("Неверный путь APK","Пакет должен храниться в закрытом каталоге обновлений.","APK · private canonical path");return
	var content:Variant=Provider.getUriForFile(activity,PACKAGE_ID+".fileprovider",java_file)
	if content==null or not _java_ok():
		_installer_error("FileProvider.getUriForFile","Android не смог безопасно передать пакет установщику.");return
	var scheme:Variant=content.getScheme()
	if not _java_ok() or String(scheme)!="content":
		_installer_error("Uri.getScheme","Провайдер вернул неподходящий URI.");return
	var authority:Variant=content.getAuthority()
	if not _java_ok() or String(authority)!=PACKAGE_ID+".fileprovider":
		_installer_error("Uri.getAuthority","Провайдер вернул неподходящий источник файла.");return
	var intent:Variant=Intent.Intent()
	if intent==null or not _java_ok():
		_installer_error("Intent.Intent","Не удалось создать запрос установки.");return
	intent.setAction(Intent.ACTION_VIEW)
	if not _java_ok():
		_installer_error("Intent.setAction","Не удалось задать системное действие.");return
	intent.setDataAndType(content,"application/vnd.android.package-archive")
	if not _java_ok():
		_installer_error("Intent.setDataAndType","Не удалось передать APK системному установщику.");return
	intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
	if not _java_ok():
		_installer_error("Intent.addFlags","Не удалось предоставить одноразовый доступ к APK.");return
	var ClipData:Variant=JavaClassWrapper.wrap("android.content.ClipData")
	if ClipData==null or not _java_ok():
		_installer_error("ClipData","Не удалось подготовить доступ к APK.");return
	var clip:Variant=ClipData.newRawUri("APK",content)
	if clip==null or not _java_ok():
		_installer_error("ClipData.newRawUri","Не удалось прикрепить APK.");return
	intent.setClipData(clip)
	if not _java_ok():
		_installer_error("Intent.setClipData","Не удалось прикрепить APK к запросу.");return
	_launch_android(runtime,activity,intent,"установщик")

func _offer_permission(runtime:Variant,activity:Variant,Intent:Variant,Uri:Variant)->void:
	var notice:=ConfirmationDialog.new()
	notice.title="Разрешение Android"
	notice.dialog_text="Для установки APK не из магазина Android требует разрешить установку из этого приложения. После разрешения вернись в игру и снова нажми «Android · обновление». Игра никогда не устанавливает APK без подтверждения."
	notice.dialog_autowrap=true
	notice.ok_button_text="Открыть настройки"
	notice.cancel_button_text="Позже"
	notice.confirmed.connect(func():
		var intent:Variant=Intent.Intent()
		if intent==null or not _java_ok():
			notice.queue_free();_installer_error("Permission.Intent","Не удалось создать запрос настроек.");return
		intent.setAction("android.settings.MANAGE_UNKNOWN_APP_SOURCES")
		if not _java_ok():
			notice.queue_free();_installer_error("Permission.setAction","Не удалось открыть настройки разрешений.");return
		var uri:Variant=Uri.parse("package:"+PACKAGE_ID)
		if uri==null or not _java_ok():
			notice.queue_free();_installer_error("Permission.Uri.parse","Не удалось указать приложение.");return
		intent.setData(uri)
		if not _java_ok():
			notice.queue_free();_installer_error("Permission.setData","Не удалось передать приложение настройкам.");return
		_launch_android(runtime,activity,intent,"настройки разрешений")
		notice.queue_free())
	notice.canceled.connect(notice.queue_free)
	add_child(notice)
	notice.popup_centered(_dialog_size(680,300))

func _launch_android(runtime:Variant,activity:Variant,intent:Variant,stage:String)->void:
	installer_waiting=true
	var launch:=func():
		activity.startActivity(intent)
		var ok:=JavaClassWrapper.get_exception()==null
		call_deferred("_installer_launched",ok,stage)
	var runnable:Variant=runtime.createRunnableFromGodotCallable(launch)
	if runnable==null or not _java_ok():
		_installer_error("createRunnableFromGodotCallable · "+stage,"Не удалось подготовить запуск Android.");return
	activity.runOnUiThread(runnable)
	if not _java_ok():_installer_error("Activity.runOnUiThread · "+stage,"Не удалось запустить окно Android.")

func _installer_launched(ok:bool,stage:String)->void:
	installer_waiting=false
	if not ok:_installer_error("Activity.startActivity · "+stage,"Android не смог открыть системное окно. Проверь разрешение на установку приложений.")
