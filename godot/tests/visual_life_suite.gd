extends SceneTree
# Optional renderer smoke test: screenshots use the actual native camera.
func _initialize()->void:
	call_deferred("run")
func shot(game:Node3D,pos:Vector3,yaw:float,pitch:float,filename:String)->void:
	game.player.position=pos+Vector3(0,game.dungeon.ground_height(pos)+.90,0)
	game.player.rotation.y=yaw
	game.player.camera.rotation.x=pitch
	game.player.controls_locked=true
	game.player.velocity=Vector3.ZERO
	for n in range(10):await process_frame
	await RenderingServer.frame_post_draw
	var output:=OS.get_environment("SEAL_VISUAL_DIR")+"/"+filename+".png"
	var img:=root.get_texture().get_image()
	if img==null or img.is_empty():
		printerr("No rendered frame")
		quit(1)
		return
	var result:=img.save_png(output)
	if result!=OK:
		printerr("Screenshot write failed ",output);quit(1);return
	print("VISUAL ",filename," OK")
func run()->void:
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game);await process_frame
	game.save_enabled=false;game.sfx.enabled=false
	game.new_game("Герой","human","warrior")
	await process_frame
	await shot(game,Vector3(8,0,9),-1.10,-.18,"dungeon")
	game.state.travel("frontier")
	game.state.world_minutes=650
	game.start(game.state)
	await process_frame
	await shot(game,Vector3(19,0,38),-PI/2,-.03,"harbour")
	await shot(game,Vector3(26,0,43.2),-PI/2,-.05,"smith")
	game.state.world_minutes=1090
	game.dungeon.apply_daylight(1090)
	await shot(game,Vector3(19,0,38),-PI/2,-.03,"harbour_dusk")
	game.state.travel("wilds")
	game.start(game.state)
	await process_frame
	await shot(game,Vector3(25,0,55),-PI/2,.12,"wilderness")
	quit(0)
