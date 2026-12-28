extends SceneTree
# Dedicated source entrypoint, used by CI, local host and deployment image.
func _initialize()->void:
	call_deferred("start_host")

func start_host()->void:
	var args:=OS.get_cmdline_user_args()
	if args.size()==1 and args[0] in ["--provision-key","--validate-store"]:
		admin_command(args[0])
		return
	var host:=ExpeditionNetworkHost.new()
	if args.size()==2 and args[0]=="--port" and args[1].is_valid_int():
		host.port=int(args[1])
	elif not args.is_empty():
		printerr("NETWORK LAB: invalid arguments")
		host.free()
		quit(1)
		return
	root.add_child(host)

func admin_command(command:String)->void:
	# Production offline administration; the container entrypoint obtains
	# an exclusive volume lock before invoking either command.
	var path:=OS.get_environment("SEAL_ACCOUNT_STORE")
	if path.is_empty() or not path.is_absolute_path() or path.begins_with("user://") or path.begins_with("res://"):
		printerr("NETWORK LAB: explicit absolute account store required")
		quit(1)
		return
	if command=="--validate-store" and not FileAccess.file_exists(path):
		printerr("NETWORK LAB: account store not found")
		quit(1)
		return
	var store:=ExpeditionAccountStore.new(path)
	if not store.healthy:
		printerr("NETWORK LAB: invalid account store; no overwrite")
		quit(1)
		return
	if command=="--validate-store":
		print("NETWORK LAB: account store valid")
		quit(0)
		return
	var key:=store.register()
	if not ExpeditionAccountStore.valid_key(key):
		printerr("NETWORK LAB: account provisioning failed")
		quit(1)
		return
	# The only intentional cleartext output. Run in a private admin console;
	# never paste into shared logs or track in Git. Server stores SHA-256 only.
	print("NETWORK LAB: new private access key (shown once):")
	print(key)
	quit(0)
