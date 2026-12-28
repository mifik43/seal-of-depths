extends SceneTree
# Source entry point for development and CI. The exported client starts
# the identical host node via --headless -- --local-server.
func _initialize()->void:
	call_deferred("start_host")
func start_host()->void:
	var host:=ExpeditionNetworkHost.new()
	var args:=OS.get_cmdline_user_args()
	if args.size()==2 and args[0]=="--port" and args[1].is_valid_int():
		host.port=int(args[1])
	root.add_child(host)
