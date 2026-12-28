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
	if is_instance_valid(request):manual_requested=true;return
	if not pending.is_empty():
		offer_pending();return
	installed_code=current_version_code()
	if installed_code==0:return
	_check_manifest(true)

func _check_manifest(manual:bool)->void:
	manual_requested=manual
	request=HTTPRequest.new()
	request.timeout=8
	request.max_redirects=0
	request.body_size_limit=MANIFEST_LIMIT
	add_child(request)
	request.request_completed.connect(_completed)
	# Default TLS verification. No cookies, account tokens or redirects.
	var err:=request.request(MANIFEST_URL,PackedStringArray(["Accept: application/json","Cache-Control: no-cache"]),HTTPClient.METHOD_GET)
	if err!=OK:
		request.queue_free()
		request=null
		if manual_requested:_notice("Не удалось проверить обновления","Проверь интернет и повтори попытку.")

func _completed(result:int,status:int,_headers:PackedStringArray,body:PackedByteArray)->void:
	var manual:=manual_requested
	manual_requested=false
	var manifest:=decode_response(result,status,body)
	if is_instance_valid(request):request.queue_free()
	request=null
	if not newer_version(manifest,installed_code):
		if manual:
			if manifest.is_empty():_notice("Не удалось проверить обновления","Сеть недоступна или список обновлений не прошёл проверку.")
			else:_notice("Версия актуальна","У тебя установлена актуальная версия игры.")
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
	# Ask Android for its own internal files directory. Unlike user://,
	# this location never depends on the Godot project name or a user's
	# external storage policy; the built-in provider covers files-path.
	if not _native_android() or not Engine.has_singleton("AndroidRuntime"):return ""
	var runtime:Variant=Engine.get_singleton("AndroidRuntime")
	var activity:Variant=runtime.getActivity()
	if activity==null or not _java_ok():return ""
	var files:Variant=activity.getFilesDir()
	if files==null or not _java_ok():return ""
	var path:Variant=files.getCanonicalPath()
	if not _java_ok() or typeof(path)!=TYPE_STRING or not path.begins_with("/"):return ""
	return String(path).path_join("android-update")

func _begin_download()->void:
	if downloading or not _native_android() or not newer_version(pending,installed_code):return
	var cache_dir:=_private_update_path()
	if cache_dir.is_empty():
		_notice("Нет доступа к хранилищу","Не удалось открыть закрытый каталог Android.");return
	cache=ExpeditionUpdateCache.new(cache_dir)
	if not cache.prepare(pending):
		_notice("Нет доступа к хранилищу","Освободи место в памяти устройства и повтори попытку.");return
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

func _fetch_part()->void:
	if not downloading:return
	if cache.next_index>=pending.chunks.size():
		if is_instance_valid(progress_label):progress_label.text="Проверка SHA-256 и подписи…"
		call_deferred("_finish_download")
		return
	cache.remove(ExpeditionUpdateCache.CHUNK)
	var part:Dictionary=pending.chunks[cache.next_index]
	transfer=HTTPRequest.new()
	transfer.timeout=120
	transfer.max_redirects=0
	transfer.body_size_limit=int(part.size)
	transfer.download_file=cache.file(ExpeditionUpdateCache.CHUNK)
	# Streaming to disk, not a 100 MB PackedByteArray in RAM.
	transfer.accept_gzip=false
	add_child(transfer)
	transfer.request_completed.connect(_part_complete)
	var err:=transfer.request(ORIGIN+String(part.path),PackedStringArray(["Accept: application/octet-stream","Accept-Encoding: identity","Cache-Control: no-cache"]),HTTPClient.METHOD_GET)
	if err!=OK:_fail_download("Не удалось начать загрузку. Можно продолжить позже.")

func _part_complete(result:int,status:int,_headers:PackedStringArray,_bytes:PackedByteArray)->void:
	if is_instance_valid(transfer):transfer.queue_free()
	transfer=null
	if not downloading:return
	if result!=HTTPRequest.RESULT_SUCCESS or status!=200:
		_fail_download("Загрузка прервалась. Уже полученные части сохранены.");return
	if not cache.accept_chunk():
		_fail_download("Неполная часть обновления или ошибка записи. Повтори попытку.");return
	if is_instance_valid(progress):progress.value=cache.received
	call_deferred("_fetch_part")

func _cancel_download()->void:
	downloading=false
	if is_instance_valid(transfer):
		transfer.cancel_request();transfer.queue_free()
	transfer=null
	if cache!=null:cache.remove(ExpeditionUpdateCache.CHUNK)
	if is_instance_valid(progress_dialog):
		progress_dialog.hide();progress_dialog.queue_free()
	progress_dialog=null

func _fail_download(message:String)->void:
	_cancel_download()
	# Fetch a fresh manifest next time. Completed cache chunks still resume
	# if its exact identity is unchanged, and obsolete paths never loop.
	pending={}
	_notice("Обновление приостановлено",message)

func _finish_download()->void:
	if not downloading:return
	if not cache.finalize():
		_fail_download("Контрольная сумма или размер APK не совпали. Повреждённая загрузка удалена.");return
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

func _reject_candidate(title_text:String,message:String)->void:
	if cache!=null:cache.clear()
	pending={}
	_notice(title_text,message)

func _install_verified()->void:
	if not _native_android() or installer_waiting:return
	if cache==null or not cache.verify_complete() or cache.completed_file()!=ExpeditionUpdateCache.READY:
		_reject_candidate("APK не прошёл проверку","Снова скачай обновление.");return
	if not Engine.has_singleton("AndroidRuntime"):
		_notice("Установка недоступна","В этой сборке Android нет системного установщика.");return
	var runtime:Variant=Engine.get_singleton("AndroidRuntime")
	var activity:Variant=runtime.getActivity()
	if activity==null or not _java_ok():return
	# Android verifies the archive signatures; in addition reject wrong
	# package/version before exposing the verified file to its installer.
	var manager:Variant=activity.getPackageManager()
	if manager==null or not _java_ok():return
	if String(activity.getPackageName())!=PACKAGE_ID or not _java_ok():return
	var apk_path:=ProjectSettings.globalize_path(cache.file(ExpeditionUpdateCache.READY))
	var info:Variant=manager.getPackageArchiveInfo(apk_path,64) # GET_SIGNATURES
	if info==null or not _java_ok():
		_reject_candidate("Неверный APK","Android не распознал пакет.");return
	if String(info.packageName)!=PACKAGE_ID or int(info.versionCode)!=int(pending.version_code) or String(info.versionName)!=String(pending.version_name):
		_reject_candidate("Неверный APK","Имя или версия пакета не совпали.");return
	var signatures:Variant=info.signatures
	if typeof(signatures)!=TYPE_ARRAY or signatures.size()!=1 or signatures[0]==null:
		_reject_candidate("Неверная подпись","APK не содержит требуемую подпись.");return
	var cert:Variant=signatures[0].toByteArray()
	if not _java_ok() or typeof(cert)!=TYPE_PACKED_BYTE_ARRAY or _sha256_bytes(cert)!=SIGNER_SHA256:
		_reject_candidate("Неверная подпись","APK подписан не ключом игры.");return
	var Intent:Variant=JavaClassWrapper.wrap("android.content.Intent")
	var Uri:Variant=JavaClassWrapper.wrap("android.net.Uri")
	var Version:Variant=JavaClassWrapper.wrap("android.os.Build$VERSION")
	if Intent==null or Uri==null or Version==null or not _java_ok():return
	if int(Version.SDK_INT)>=26:
		var allowed:Variant=manager.canRequestPackageInstalls()
		if not _java_ok():return
		if not bool(allowed):
			_offer_permission(runtime,activity,Intent,Uri);return
	var Provider:Variant=JavaClassWrapper.wrap("androidx.core.content.FileProvider")
	var File:Variant=JavaClassWrapper.wrap("java.io.File")
	if Provider==null or File==null or not _java_ok():return
	var java_file:Variant=File.File(apk_path)
	if java_file==null or not _java_ok():return
	var private_dir:Variant=activity.getFilesDir()
	if private_dir==null or not _java_ok():return
	if not String(java_file.getCanonicalPath()).begins_with(String(private_dir.getCanonicalPath())+"/android-update/"):
		_reject_candidate("Неверный путь APK","Пакет должен храниться в закрытом каталоге обновлений.");return
	var content:Variant=Provider.getUriForFile(activity,PACKAGE_ID+".fileprovider",java_file)
	if content==null or not _java_ok():
		_notice("Установка недоступна","Android не смог безопасно передать пакет установщику.");return
	var intent:Variant=Intent.Intent()
	intent.setAction(Intent.ACTION_VIEW)
	intent.setDataAndType(content,"application/vnd.android.package-archive")
	intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
	# FileProvider grants READ just for this content URI (never directory
	# access or a write grant), even on vendor package installers.
	var ClipData:Variant=JavaClassWrapper.wrap("android.content.ClipData")
	if ClipData!=null and _java_ok():
		var clip:Variant=ClipData.newRawUri("APK",content)
		if clip!=null and _java_ok():intent.setClipData(clip)
	if not _java_ok():return
	_launch_android(runtime,activity,intent)

func _offer_permission(runtime:Variant,activity:Variant,Intent:Variant,Uri:Variant)->void:
	var notice:=ConfirmationDialog.new()
	notice.title="Разрешение Android"
	notice.dialog_text="Для установки APK не из магазина Android требует разрешить установку из этого приложения. После разрешения вернись в игру и снова нажми «Android · обновление». Игра никогда не устанавливает APK без подтверждения."
	notice.dialog_autowrap=true
	notice.ok_button_text="Открыть настройки"
	notice.cancel_button_text="Позже"
	notice.confirmed.connect(func():
		var intent:Variant=Intent.Intent()
		intent.setAction("android.settings.MANAGE_UNKNOWN_APP_SOURCES")
		intent.setData(Uri.parse("package:"+PACKAGE_ID))
		if _java_ok():_launch_android(runtime,activity,intent)
		notice.queue_free())
	notice.canceled.connect(notice.queue_free)
	add_child(notice)
	notice.popup_centered(_dialog_size(680,300))

func _launch_android(runtime:Variant,activity:Variant,intent:Variant)->void:
	installer_waiting=true
	var launch:=func():
		activity.startActivity(intent)
		var ok:=JavaClassWrapper.get_exception()==null
		call_deferred("_installer_launched",ok)
	activity.runOnUiThread(runtime.createRunnableFromGodotCallable(launch))
	if not _java_ok():_installer_launched(false)

func _installer_launched(ok:bool)->void:
	installer_waiting=false
	if not ok:_notice("Не удалось открыть Android","Проверь разрешение на установку приложений.")
