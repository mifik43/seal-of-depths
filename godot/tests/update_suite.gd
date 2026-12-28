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
	return {"package":ExpeditionUpdateChecker.PACKAGE_ID,"version_code":15,"version_name":"0.15.0","size":10,"sha256":"a".repeat(64),"chunks":[{"path":"/android-v15-part-01.bin","size":4},{"path":"/android-v15-part-02.bin","size":6}]}
func run()->void:
	var original:=fixture()
	var encoded:=JSON.stringify(original).to_utf8_buffer()
	var manifest:=ExpeditionUpdateChecker.decode_response(HTTPRequest.RESULT_SUCCESS,200,encoded)
	check(not manifest.is_empty() and manifest.size==10,"valid exact manifest")
	check(ExpeditionUpdateChecker.newer_version(manifest,14),"newer preview available")
	check(not ExpeditionUpdateChecker.newer_version(manifest,15),"same version quiet")
	check(not ExpeditionUpdateChecker.newer_version(manifest,16),"downgrade denied")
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
		["version_code","15"],
		["version_code",15.5],
		["version_code",0],
		["version_code",2100000001],
		["version_name","javascript:alert(1)"],
		["version_name","0.015.0"],
		["sha256","A".repeat(64)],
		["sha256","b".repeat(63)],
		["size",11],
		["size",268435457],
		["chunks",[]],
		["chunks",[{"path":"https://evil.example/x.bin","size":10}]],
		["chunks",[{"path":"/android-v15-part-01.bin?other=1","size":10}]],
		["chunks",[{"path":"/android-v15-part-01.bin","size":3},{"path":"/android-v15-part-01.bin","size":7}]],
		["chunks",[{"path":"/android-v15-part-02.bin","size":4},{"path":"/android-v15-part-01.bin","size":6}]],
		["chunks",[{"path":"/android-v15-part-01.bin","size":10.2}]],
		["chunks",[{"path":"/android-v15-part-01.bin","size":10,"url":"https://evil.example"}]],
	]:
		invalid=fixture()
		invalid[bad[0]]=bad[1]
		check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"wrong "+str(bad[0])+" rejected")
	invalid=fixture();invalid["url"]="https://evil.example"
	check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"arbitrary download URL rejected")
	invalid=fixture();invalid["size"]=ExpeditionUpdateChecker.MAX_CHUNK_SIZE+1;invalid.chunks=[{"path":"/android-v15-part-01.bin","size":invalid.size}]
	check(ExpeditionUpdateChecker.validate_manifest(invalid).is_empty(),"oversize chunk rejected")
	var updater:=ExpeditionUpdateChecker.new()
	root.add_child(updater)
	updater.startup_check()
	check(updater.request==null and not updater.checked,"desktop starts no update network request")
	# Simulate the positive startup response locally without opening a browser.
	updater.installed_code=14
	updater.prompt_gate=func():return false
	updater._offer(manifest)
	check(not is_instance_valid(updater.dialog),"late response must not open modal over gameplay")
	updater.prompt_gate=func():return true
	updater._offer(manifest)
	check(is_instance_valid(updater.dialog) and updater.dialog.ok_button_text=="Скачать обновление" and updater.dialog.cancel_button_text=="Позже","explicit install choice")
	if is_instance_valid(updater.dialog):updater.dialog.hide()
	root.remove_child(updater);updater.queue_free()
	await process_frame
	print("ANDROID UPDATE TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
