extends SceneTree
var checks:=0
var failed:=false
func check(condition:bool)->void:
	checks+=1
	if not condition:
		push_error("Feedback outbox check %d failed"%checks)
		failed=true
func message(id:int)->Dictionary:
	return {"type":"developer_feedback","id":"%032x"%id,"app_version":"0.59.3","message":"Синтетический отзыв"}
func _initialize()->void:
	var path:=OS.get_environment("FEEDBACK_TEST_DIR")
	if not path.is_absolute_path() or not DirAccess.dir_exists_absolute(path) or not DirAccess.get_files_at(path).is_empty():
		push_error("Use an empty temporary FEEDBACK_TEST_DIR")
		quit(1)
		return
	var box:=ExpeditionFeedbackOutbox.new(path)
	var account:="a".repeat(64)
	var now:=100000
	for i in 10:
		var timestamp:=now+(i/3)*3601
		# Each batch of three is in a separate hour.
		check(box.submit(account,message(i),timestamp).status=="queued")
	var reopen:=ExpeditionFeedbackOutbox.new(path)
	check(reopen.submit(account,message(12),now+4*3601).status=="rate_limited")
	check(reopen.submit(account,message(1),now+4*3601).status=="queued")
	check(reopen.submit(account,message(12),now+86401).status=="queued")
	check(ExpeditionFeedbackOutbox.new("").submit(account,message(14),now).status=="disabled")
	check(reopen.submit("",message(14),now).status=="auth_required")
	check(reopen.submit(account,{"type":"developer_feedback","id":"wrong"},now).status=="invalid")
	print("Durable feedback quota: %d checks passed"%checks)
	quit(1 if failed else 0)
