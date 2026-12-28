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

func playing(players:Array)->int:
	var count:int=0
	for voice in players:
		if voice.playing:count+=1
	return count

func run()->void:
	var s:=ExpeditionSFX.new()
	root.add_child(s)
	await process_frame
	check(s.voices.size()==8 and s.ambient_players.size()==2,"bounded independent audio pool")
	var effect_count:int=0
	for id in ExpeditionSFX.VARIANTS:
		var streams:=s._variants(id)
		effect_count+=streams.size()
		check(streams.size()==int(ExpeditionSFX.VARIANTS[id]),"all original variants import: "+id)
		for stream in streams:
			check(stream is AudioStreamOggVorbis and stream.get_length()>=.18,"nonempty audio "+id)
	check(effect_count==91,"91 original Foley assets")
	for area in ExpeditionSFX.AREAS:
		for night in ([false] if area in ["dungeon","cave"] else [false,true]):
			var id:=ExpeditionSFX.ambience_id(area,night)
			var stream:=s._ambient_stream(id)
			check(stream!=null and stream.loop and stream.get_length()>13.9 and stream.get_length()<14.1,"loopable 14s environment "+id)
	s.set_ambience("forest",true)
	check(s.requested_ambient=="amb_forest_night" and s.ambient_index<0,"ambience waits for first interaction")
	s.play("swing")
	check(s.current_ambient=="amb_forest_night" and playing(s.ambient_players)==1,"initial field ambience")
	s.play("hit")
	s.play("guard")
	check(playing(s.voices)>=3,"overlapping sword, impact and guard")
	var last:int=s.last_variant.guard
	s.play("guard")
	check(s.last_variant.guard!=last,"no immediate repeated variant")
	var serial:int=s.play_serial
	s.play("block")
	check(s.play_serial==serial+1 and s.voice_ids.has("guard"),"legacy and alternate aliases")
	s.play("unknown-id")
	check(s.play_serial==serial+1,"unknown sounds safely ignored")
	s.set_ambience("dungeon",true)
	check(s.current_ambient=="amb_dungeon" and playing(s.ambient_players)==2,"crossfade day-night/outdoor to dungeon")
	for i in range(10):s._process(.2)
	check(playing(s.ambient_players)==1,"old ambience stopped after fade")
	s.set_paused(true)
	check(playing(s.voices)==0 and playing(s.ambient_players)==0,"manual pause silences all")
	serial=s.play_serial
	s.play("magic")
	check(s.play_serial==serial,"no audio during pause")
	s.set_paused(false)
	check(s.current_ambient=="amb_dungeon" and playing(s.ambient_players)==1,"ambience resumes")
	s.enabled=false
	check(playing(s.voices)==0 and playing(s.ambient_players)==0,"mute stops all voices")
	s.play("loot")
	check(s.play_serial==serial,"mute ignores requests")
	s.enabled=true
	check(playing(s.ambient_players)==1,"unmute restores desired ambience")
	s.update_motion(.05,true,false,"grass")
	check(s.play_serial==serial+1 and s.voice_ids.has("step_grass"),"surface-specific first step")
	s.update_motion(.05,true,false,"grass")
	check(s.play_serial==serial+1,"not per-frame repetitive steps")
	s.update_motion(.20,true,false,"grass")
	s.update_motion(.20,true,false,"grass")
	s.update_motion(.10,true,false,"grass")
	check(s.play_serial==serial+2,"walk cadence produces another step")
	s.update_motion(.03,false,false,"grass")
	s.update_motion(.03,true,true,"wood")
	check(s.play_serial==serial+3 and s.voice_ids.has("step_wood"),"running starts distinct wood steps")
	s.set_levels(0,0)
	serial=s.play_serial
	s.play("dragon")
	check(s.play_serial==serial and playing(s.voices)==0,"independent zero effects level")
	s.set_levels(.7,.5)
	s.play("dragon")
	check(s.play_serial==serial+1 and s.voice_ids.has("dragon"),"effects level restores sound")
	s.notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	check(playing(s.voices)==0 and playing(s.ambient_players)==0,"losing focus stops background audio")
	serial=s.play_serial
	s.play("hit")
	check(s.play_serial==serial,"focus-out refuses audio")
	s.notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
	check(playing(s.ambient_players)==1,"focus returned resumes environmental sound")
	for i in range(20):s.play("hit",10.0)
	check(playing(s.voices)<=ExpeditionSFX.VOICE_COUNT,"polyphony bounded under bursts")
	for v in s.voices:check(v.volume_db<=-20.0,"voice headroom cap")
	s.set_ambience("none")
	for i in range(10):s._process(.2)
	check(playing(s.ambient_players)==0,"no requested area means silence")
	s.enabled=false
	await create_timer(.25).timeout
	s.queue_free()
	await process_frame
	await create_timer(.35).timeout
	OS.delay_msec(250)
	await process_frame
	print("SFX TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
