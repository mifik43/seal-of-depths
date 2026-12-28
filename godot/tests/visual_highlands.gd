extends SceneTree
# Optional real graphical screenshot for native renderer, not headless suite.
func _initialize()->void:
	call_deferred("run")
func shot(game:Node3D,x:float,z:float,yaw:float,pitch:float,name_value:String)->void:
	var area:ExpeditionHighlands=game.dungeon
	var pos:=Vector3(x,0,z)
	game.player.position=pos+Vector3(0,area.ground_height(pos)+0.9,0)
	game.player.rotation.y=yaw
	game.player.camera.rotation.x=pitch
	game.player.controls_locked=true
	game.player.velocity=Vector3.ZERO
	for i in range(12):
		await process_frame
	await RenderingServer.frame_post_draw
	var filename:=OS.get_environment("SEAL_VISUAL_DIR")+"/"+name_value+".png"
	var result:=root.get_texture().get_image().save_png(filename)
	print("VISUAL ",name_value," ",result)
func run()->void:
	var scene:PackedScene=load("res://scenes/expedition.tscn")
	var game:Node3D=scene.instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Арден","human","warrior")
	game.state.award(200)
	game.state.travel("wilds")
	game.state.travel("highlands")
	game.state.world_minutes=700
	game.start(game.state)
	game.hud.service_open=true # freeze mobs for reproducible material view
	game.hud.dialog.hide()
	await process_frame
	await shot(game,72,64,-PI/2,-0.05,"bridge")
	await shot(game,70,43,-PI/2,0.06,"cascade")
	await shot(game,128,95,-PI/2,-0.015,"shrine")
	quit()
