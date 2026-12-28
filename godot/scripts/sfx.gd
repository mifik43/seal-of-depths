class_name ExpeditionSFX
extends Node
## Short original procedural foley (not music or borrowed recordings).
var sounds:Dictionary={}
var player:AudioStreamPlayer
var enabled:bool=true
func _ready()->void:
	player=AudioStreamPlayer.new()
	player.volume_db=-18
	add_child(player)
	for id in ["swing","hit","loot","rune","guard"]:
		sounds[id]=effect(id)
func effect(id:String)->AudioStreamWAV:
	const RATE:=22050
	var frames:=int(RATE*(0.23 if id!="rune" else 0.38))
	var wave:=PackedByteArray()
	wave.resize(frames*2)
	var rng:=RandomNumberGenerator.new()
	rng.seed=7391+id.hash()
	var phase:=0.0
	for i in range(frames):
		var t:=float(i)/RATE
		var duration:=float(frames)/RATE
		var env:=pow(maxf(0,1.0-t/duration),2.1)*minf(1,t/0.009)
		var noise:=rng.randf_range(-1,1)
		var freq:=140.0 if id=="hit" else 650.0 if id=="loot" else 440.0 if id=="rune" else 190.0
		phase+=TAU*freq*(1.0-t/duration*0.45)/RATE
		var value:float=(sin(phase)*(0.60 if id!="swing" else 0.14)+noise*(0.42 if id!="loot" else 0.12))*env*0.5
		wave.encode_s16(i*2,clampi(roundi(value*32767),-32767,32767))
	var a:=AudioStreamWAV.new()
	a.format=AudioStreamWAV.FORMAT_16_BITS
	a.mix_rate=RATE
	a.stereo=false
	a.data=wave
	return a
func play(id:String)->void:
	if enabled and sounds.has(id):
		player.stream=sounds[id]
		player.play()
