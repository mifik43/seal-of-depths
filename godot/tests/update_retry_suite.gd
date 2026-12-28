extends SceneTree
# Test the production state machine with fake transport only. No live server,
# credentials, installer launch, signing key or real game saves are used.
var checks:int=0
var failures:int=0

class MockUpdater:
	extends ExpeditionUpdateChecker
	var directory:String
	var manifests:Array=[]
	var parts:Dictionary={}
	var calls:Array[String]=[]
	var warnings:Array[String]=[]
	var offers:int=0
	var installs:int=0
	var hold_timers:bool=false
	var timers:Array[Callable]=[]
	func _native_android()->bool:return true
	func _private_update_path()->String:return directory
	func _later(_seconds:float,action:Callable)->void:
		if hold_timers:timers.append(action)
		else:action.call_deferred()
	func _send_manifest_http(node:HTTPRequest)->int:
		calls.append("manifest")
		var response:Dictionary=manifests.pop_front() if not manifests.is_empty() else {"result":HTTPRequest.RESULT_CANT_CONNECT,"status":0}
		call_deferred("_respond",node,response,false)
		return OK
	func _send_part_http(node:HTTPRequest,path:String)->int:
		calls.append(path)
		var queue:Array=parts.get(path,[])
		var response:Dictionary=queue.pop_front() if not queue.is_empty() else {"result":HTTPRequest.RESULT_SUCCESS,"status":404}
		call_deferred("_respond",node,response,true)
		return OK
	func _respond(node:HTTPRequest,response:Dictionary,chunk:bool)->void:
		if not is_instance_valid(node):return
		var bytes:PackedByteArray=response.get("body",PackedByteArray())
		if chunk:
			if not bytes.is_empty():
				var handle:=FileAccess.open(node.download_file,FileAccess.WRITE)
				if handle!=null:handle.store_buffer(bytes);handle.close()
			bytes=PackedByteArray()
		node.request_completed.emit(int(response.result),int(response.status),PackedStringArray(),bytes)
	func _notice(title_text:String,message:String)->void:warnings.append(title_text+" · "+message)
	func _offer(_manifest:Dictionary,_manual:bool=false)->void:offers+=1
	func _offer_install()->void:installs+=1

func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)

func _initialize()->void:call_deferred("run")

func fixture(version:int,parts:Array[PackedByteArray])->Dictionary:
	var all:=PackedByteArray()
	var manifest_parts:Array=[]
	for i in range(parts.size()):
		all.append_array(parts[i])
		manifest_parts.append({"path":ExpeditionUpdateChecker.chunk_path(version,i+1),"size":parts[i].size()})
	return ExpeditionUpdateChecker.validate_manifest({
		"package":ExpeditionUpdateChecker.PACKAGE_ID,"version_code":version,"version_name":"0.%d.0"%version,
		"size":all.size(),"sha256":ExpeditionUpdateChecker._sha256_bytes(all),"chunks":manifest_parts
	})

func response(result:int=HTTPRequest.RESULT_SUCCESS,status:int=200,body:PackedByteArray=PackedByteArray())->Dictionary:
	return {"result":result,"status":status,"body":body}

func manifest_response(data:Dictionary)->Dictionary:return response(HTTPRequest.RESULT_SUCCESS,200,JSON.stringify(data).to_utf8_buffer())

func make_mock(label:String)->MockUpdater:
	var n:=MockUpdater.new()
	n.directory="user://retry-suite-%s-%d"%[label,Time.get_ticks_usec()]
	n.installed_code=25
	root.add_child(n)
	DirAccess.make_dir_recursive_absolute(n.directory)
	var save:=FileAccess.open(n.directory.path_join("unrelated-save.json"),FileAccess.WRITE)
	save.store_string("PRESERVE");save.close()
	return n

func done(n:MockUpdater)->void:
	check(FileAccess.get_file_as_string(n.directory.path_join("unrelated-save.json"))=="PRESERVE","unrelated save preserved")
	n._cancel_download()
	if n.cache!=null:n.cache.clear()
	DirAccess.remove_absolute(n.directory.path_join("unrelated-save.json"))
	DirAccess.remove_absolute(n.directory)
	n.queue_free()
	await process_frame

func wait_for(pred:Callable)->bool:
	for _i in range(120):
		if pred.call():return true
		await process_frame
	return false

func run()->void:
	var one:=PackedByteArray([80,75,3,4,1,2])
	var two:=PackedByteArray([3,4,5,6,7])
	var next_one:=PackedByteArray([80,75,3,4,10,20,30])
	var next_two:=PackedByteArray([40,50,60])
	var old:=fixture(26,[one,two] as Array[PackedByteArray])
	var new:=fixture(27,[next_one,next_two] as Array[PackedByteArray])

	check(ExpeditionUpdateChecker.failure_kind(HTTPRequest.RESULT_SUCCESS,404)=="rollover","HTTP404 triggers manifest refresh")
	check(ExpeditionUpdateChecker.failure_kind(HTTPRequest.RESULT_SUCCESS,410)=="rollover","HTTP410 triggers manifest refresh")
	check(ExpeditionUpdateChecker.failure_kind(HTTPRequest.RESULT_TIMEOUT,0)=="retry","timeout retry")
	check(ExpeditionUpdateChecker.failure_kind(HTTPRequest.RESULT_SUCCESS,503)=="retry","503 retry")
	check(ExpeditionUpdateChecker.failure_kind(HTTPRequest.RESULT_SUCCESS,429)=="retry","429 retry")
	for kind in [HTTPRequest.RESULT_TLS_HANDSHAKE_ERROR,HTTPRequest.RESULT_REDIRECT_LIMIT_REACHED,HTTPRequest.RESULT_DOWNLOAD_FILE_WRITE_ERROR]:
		check(ExpeditionUpdateChecker.failure_kind(kind,0)=="fatal","security/storage error never retries")

	var n:=make_mock("resume")
	n.pending=old
	n.parts[old.chunks[0].path]=[response(0,200,one)]
	n.parts[old.chunks[1].path]=[response(HTTPRequest.RESULT_TIMEOUT,0,two.slice(0,2)),response(0,200,two)]
	n._begin_download()
	check(await wait_for(func():return n.installs==1),"transient timeout recovers automatically")
	check(n.calls==[old.chunks[0].path,old.chunks[1].path,old.chunks[1].path],"retry resumes only missing part")
	check(n.cache.verify_complete() and n.cache.completed_file()==ExpeditionUpdateCache.READY,"exact APK verified after retry")
	check(n.warnings.is_empty(),"no unnecessary terminal outage dialog")
	await done(n)

	n=make_mock("rollover")
	n.pending=old
	n.manifests=[manifest_response(new)]
	n.parts[old.chunks[0].path]=[response(0,200,one)]
	n.parts[old.chunks[1].path]=[response(0,404)]
	n.parts[new.chunks[0].path]=[response(0,200,next_one)]
	n.parts[new.chunks[1].path]=[response(0,200,next_two)]
	n._begin_download()
	check(await wait_for(func():return n.installs==1),"404 refresh rolls to newly published version")
	check(n.calls==[old.chunks[0].path,old.chunks[1].path,"manifest",new.chunks[0].path,new.chunks[1].path],"only fixed paths of old and new official manifest used")
	check(n.pending.version_code==27 and n.cache.verify_complete(),"new manifest identity accepted, old bytes discarded")
	await done(n)

	n=make_mock("unchanged")
	n.pending=old
	n.manifests=[manifest_response(old),manifest_response(old)]
	n.parts[old.chunks[0].path]=[response(0,410),response(0,404),response(0,404)]
	n._begin_download()
	check(await wait_for(func():return n.warnings.size()==1),"unavailable unchanged manifest eventually stops")
	check(n.calls.count("manifest")==2 and n.calls.size()==5 and n.installs==0,"refresh budget is bounded")
	check(n.warnings[0].contains("HTTP 404") and n.warnings[0].contains("части 1/2"),"exact failed stage and HTTP status displayed")
	await done(n)

	n=make_mock("bounded")
	n.pending=old
	n.parts[old.chunks[0].path]=[response(0,200,one)]
	n.parts[old.chunks[1].path]=[response(0,503),response(0,503),response(0,503)]
	n._begin_download()
	check(await wait_for(func():return n.warnings.size()==1),"bounded transient retry stops")
	check(n.calls.size()==4 and n.cache.received==one.size() and n.installs==0,"completed chunk remains after exhausted retries")
	check(n.warnings[0].contains("HTTP 503") and n.warnings[0].contains("части 2/2"),"503 diagnostic identifies missing chunk")
	n.pending=old
	n.parts[old.chunks[1].path]=[response(0,200,two)]
	n._begin_download()
	check(await wait_for(func():return n.installs==1),"manual retry resumes saved complete chunk")
	check(n.calls.count(old.chunks[0].path)==1 and n.cache.verify_complete(),"no unnecessary re-download")
	await done(n)

	# A long package with one transient error per part must still respect
	# the operation-wide retry budget; no unbounded 16x retry loop.
	var many_parts:Array[PackedByteArray]=[one]
	for _i in range(9):many_parts.append(two)
	var many:=fixture(28,many_parts)
	n=make_mock("total_budget")
	n.pending=many
	for i in range(many.chunks.size()):
		var path:String=many.chunks[i].path
		n.parts[path]=[response(0,503),response(0,200,many_parts[i])]
	n._begin_download()
	check(await wait_for(func():return n.warnings.size()==1),"operation-wide retry limit enforced")
	check(n.total_retries==ExpeditionUpdateChecker.MAX_TOTAL_RETRIES and n.installs==0 and n.cache.next_index==8,"global budget stops after eight automatic retries, preserving eight chunks")
	await done(n)

	n=make_mock("cancel")
	n.pending=old
	n.hold_timers=true
	n.parts[old.chunks[0].path]=[response(0,404)]
	n._begin_download()
	check(await wait_for(func():return n.timers.size()==1),"rollover retry timer scheduled")
	n._cancel_download()
	for callback in n.timers:callback.call()
	await process_frame
	check(n.calls.size()==1 and n.installs==0,"cancel invalidates scheduled refresh")
	await done(n)

	n=make_mock("manifest")
	n.manifests=[response(0,503),response(HTTPRequest.RESULT_TIMEOUT,0),manifest_response(old)]
	n._check_manifest(true)
	check(await wait_for(func():return n.offers==1),"manifest itself retries bounded transient errors")
	check(n.calls==["manifest","manifest","manifest"] and n.pending.version_code==26,"manifest fixed endpoint only")
	await done(n)

	n=make_mock("redirect")
	n.pending=old
	n.parts[old.chunks[0].path]=[response(HTTPRequest.RESULT_REDIRECT_LIMIT_REACHED,302)]
	n._begin_download()
	check(await wait_for(func():return n.warnings.size()==1),"redirect terminates transfer")
	check(n.calls.size()==1 and n.warnings[0].contains("REDIRECT_LIMIT_REACHED"),"no redirect workaround; exact result shown")
	await done(n)

	n=make_mock("installer")
	n.pending=old
	n.parts[old.chunks[0].path]=[response(0,200,one)]
	n.parts[old.chunks[1].path]=[response(0,200,two)]
	n._begin_download()
	check(await wait_for(func():return n.installs==1),"fixture APK ready for installer")
	n._installer_error("FileProvider.getUriForFile","Android не смог передать пакет.")
	check(n.cache.verify_complete() and n.warnings[0].contains("FileProvider.getUriForFile"),"JNI failure leaves verified APK and explains stage")
	n._reject_candidate("Неверная подпись","APK подписан не ключом.","APK · pinned signer SHA-256")
	check(not FileAccess.file_exists(n.cache.file(ExpeditionUpdateCache.READY)) and n.pending.is_empty(),"explicit signature rejection discards only candidate")
	await done(n)
	print("ANDROID RETRY TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
