extends SceneTree
## Local synthetic device lab only. No admin commands or production entrypoint.
const QaHost=preload("res://network/isolated_qa_host.gd")
func _initialize()->void:
	call_deferred("start_qa")
func start_qa()->void:
	var args:=OS.get_cmdline_user_args()
	if args.size()!=2 or args[0]!="--port" or not args[1].is_valid_int() or int(args[1])<1024 or int(args[1])>65535:
		printerr("QA LAB: explicit local nonprivileged port required")
		quit(1)
		return
	var host:=QaHost.new()
	host.port=int(args[1])
	root.add_child(host)
