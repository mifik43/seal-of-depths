extends SceneTree
var checks:int=0
var failures:int=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func fixture()->Dictionary:
	return {"package":ExpeditionUpdateChecker.PACKAGE_ID,"version_code":21,"version_name":"0.21.0","size":10,"sha256":"a".repeat(64),"chunks":[{"path":"/android-v21-part-01.bin","size":4},{"path":"/android-v21-part-02.bin","size":6}]}
func write_bytes(path:String,data:PackedByteArray)->void:
	var out:=FileAccess.open(path,FileAccess.WRITE)
	if out!=null:out.store_buffer(data);out.close()

func cache_suite()->void:
	var base:="user://android-update-test-%d"%Time.get_ticks_usec()
	var cache:=ExpeditionUpdateCache.new(base)
	var f:=fixture()
	var bytes:=PackedByteArray([80,75,3,4,0,1,2,3,4,5])
	f.sha256=ExpeditionUpdateChecker._sha256_bytes(bytes)
	check(cache.prepare(f),"private cache directory prepared")
	write_bytes(base.path_join("save.json"),"do-not-touch".to_utf8_buffer())
	write_bytes(cache.file(cache.CHUNK),bytes.slice(0,3))
	check(not cache.accept_chunk() and cache.received==0,"short chunk denied")
	write_bytes(cache.file(cache.CHUNK),bytes.slice(0,4))
	check(cache.accept_chunk() and cache.received==4 and cache.next_index==1,"first complete chunk stored")
	write_bytes(cache.file(cache.CHUNK),bytes.slice(4,7))
	var resumed:=ExpeditionUpdateCache.new(base)
	check(resumed.prepare(f) and resumed.received==4 and resumed.next_index==1,"restart resumes exactly from complete chunk")
	check(not FileAccess.file_exists(resumed.file(resumed.CHUNK)),"incomplete download discarded upon resume")
	write_bytes(resumed.file(resumed.CHUNK),bytes.slice(4,10))
	check(resumed.accept_chunk() and resumed.verify_complete(),"complete data agrees with SHA and length")
	check(resumed.finalize() and resumed.completed_file()==resumed.READY and not FileAccess.file_exists(resumed.file(resumed.PARTIAL)),"verified APK atomically named")
	var loaded:=ExpeditionUpdateCache.new(base)
	check(loaded.prepare(f) and loaded.received==10 and loaded.verify_complete(),"resume after declining install retains verified APK")
	write_bytes(loaded.file(loaded.READY),PackedByteArray([80,75,3,4,0,1,2,3,4,9]))
	check(not loaded.finalize() and not FileAccess.file_exists(loaded.file(loaded.READY)),"corrupt same-size candidate removed")
	check(FileAccess.get_file_as_string(base.path_join("save.json"))=="do-not-touch","game save untouched after corrupt cache")
	check(loaded.prepare(f),"fresh retry after corrupt update")
	write_bytes(loaded.file(loaded.PARTIAL),bytes.slice(0,5))
	var interrupted:=ExpeditionUpdateCache.new(base)
	check(interrupted.prepare(f) and interrupted.received==0 and not FileAccess.file_exists(interrupted.file(interrupted.PARTIAL)),"interrupted append restarts safely")
	write_bytes(interrupted.file(interrupted.CHUNK),bytes.slice(0,4))
	check(interrupted.accept_chunk(),"first chunk after restart")
	var changed:=f.duplicate(true);changed.sha256="b".repeat(64)
	check(interrupted.prepare(changed) and interrupted.received==0 and not FileAccess.file_exists(interrupted.file(interrupted.PARTIAL)),"manifest change invalidates prior chunks")
	interrupted.discard_installed(21)
	check(not FileAccess.file_exists(interrupted.file(interrupted.MARKER)) and FileAccess.get_file_as_string(base.path_join("save.json"))=="do-not-touch","installed version cleanup preserves unrelated save")
	DirAccess.remove_absolute(base.path_join("save.json"))
	DirAccess.remove_absolute(base)

func run()->void:
	cache_suite()
	var original:=fixture()
	var encoded:=JSON.stringify(original).to_utf8_buffer()
	var manifest:=ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,200,encoded)
	check(not manifest.is_empty() and manifest.size==10,"valid exact manifest")
	check(ExpeditionUpdateChecker.MANIFEST_URL.ends_with("/update-v20.json"),"separate update endpoint")
	check(ExpeditionUpdateChecker.PACKAGE_ID=="org.sealofdepths.game.preview20","new package only")
	check(ExpeditionUpdateChecker.newer_version(manifest,20),"newer preview available")
	check(not ExpeditionUpdateChecker.newer_version(manifest,21),"same version quiet")
	check(not ExpeditionUpdateChecker.newer_version(manifest,22),"downgrade denied")
	check(not ExpeditionUpdateChecker.newer_version(manifest,0),"unknown installed code fails open")
	check(ExpeditionUpdateChecker.preview_version_code("0.14.0")==14,"current preview mapping")
	check(ExpeditionUpdateChecker.preview_version_code("0.00014.0")==0,"version leading zero invalid")
	check(ExpeditionUpdateChecker.preview_version_code("1.0.0")==0 and ExpeditionUpdateChecker.preview_version_code("0.14.1")==0,"different series requires explicit mapping")
	check(ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_CANT_CONNECT,0,encoded).is_empty(),"offline quiet")
	check(ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,302,encoded).is_empty(),"redirect denied")
	check(ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,404,encoded).is_empty(),"no update endpoint quiet")
	check(ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,200,"not-json".to_utf8_buffer()).is_empty(),"invalid JSON quiet")
	check(ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,200,"x".repeat(8193).to_utf8_buffer()).is_empty(),"bounded response")
	var invalid:Dictionary
	for bad in [
		["package","org.fake"],
		["package","org.sealofdepths.game.preview10"],
		["version_code",19],
		["version_code","21"],
		["version_code",21.5],
		["version_code",0],
		["version_code",2100000001],
		["version_name","javascript:alert(1)"],
		["version_name","0.021.0"],
		["sha256","A".repeat(64)],
		["sha256","b".repeat(63)],
		["size",11],
		["size",268435457],
		["chunks",[]],
		["chunks",[{"path":"https://evil.example/x.bin","size":10}]],
		["chunks",[{"path":"/android-v21-part-01.bin?other=1","size":10}]],
		["chunks",[{"path":"/android-v21-part-01.bin","size":3},{"path":"/android-v21-part-01.bin","size":7}]],
		["chunks",[{"path":"/android-v21-part-02.bin","size":4},{"path":"/android-v21-part-01.bin","size":6}]],
		["chunks",[{"path":"/android-v21-part-01.bin","size":10.2}]],
		["chunks",[{"path":"/android-v21-part-01.bin","size":10,"url":"https://evil.example"}]],
	]:
		invalid=fixture()
		invalid[bad[0]]=bad[1]
		check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"wrong "+str(bad[0])+" rejected")
	invalid=fixture();invalid["url"]="https://evil.example"
	check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"arbitrary download URL rejected")
	invalid=fixture();invalid["size"]=ExpeditionUpdateChecker.MAX_CHUNK_SIZE+1;invalid.chunks=[{"path":"/android-v21-part-01.bin","size":invalid.size}]
	check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"oversize chunk rejected")
	var updater:=ExpeditionUpdateChecker.new()
	root.add_child(updater)
	updater.startup_check()
	check(updater.request==null and not updater.checked,"desktop starts no update network request")
	# Simulate the positive startup response locally without opening a browser.
	updater.installed_code=20
	updater.prompt_gate=func():return false
	updater._offer(manifest)
	check(updater.pending==manifest,"late update remains pending")
	check(not is_instance_valid(updater.dialog),"late response must not open modal over gameplay")
	updater.offer_pending()
	check(is_instance_valid(updater.dialog) and updater.dialog.ok_button_text=="Скачать обновление" and updater.dialog.cancel_button_text=="Позже","explicit install choice")
	if is_instance_valid(updater.dialog):updater.dialog.hide()
	var visible:=updater.get_viewport().get_visible_rect().size
	var clamped:=updater._dialog_size(4096,4096)
	check(clamped.x<=maxi(240,int(visible.x)-32) and clamped.y<=maxi(180,int(visible.y)-32),"dialog constrained to viewport")
	updater.pending=manifest
	updater._fail_download("synthetic network outage")
	check(updater.pending.is_empty(),"download failure invalidates pending manifest for refetch")
	root.remove_child(updater);updater.queue_free()
	await process_frame
	print("ANDROID UPDATE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
