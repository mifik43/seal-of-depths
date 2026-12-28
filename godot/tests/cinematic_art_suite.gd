extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	for key in ExpeditionRealMaterials.MAPS:
		var m:=ExpeditionRealMaterials.material(key)
		var tex:=m.albedo_texture
		check(tex!=null and tex.get_width()>=512 and m.normal_texture!=null and m.normal_enabled,"actual PBR textures "+key)
		check(m.ao_enabled and m.roughness_texture_channel==BaseMaterial3D.TEXTURE_CHANNEL_GREEN and m.ao_texture_channel==BaseMaterial3D.TEXTURE_CHANNEL_RED,"packed ARM channels "+key)
	for minute in range(0,1440,15):
		var w:=ExpeditionAtmosphere.weights(minute)
		check(w.is_finite() and minf(w.x,minf(w.y,w.z))>=0 and absf(w.x+w.y+w.z-1.0)<.001,"time sky mixture normalized")
	check(ExpeditionAtmosphere.weights(720).x>.98 and ExpeditionAtmosphere.weights(0).z>.98 and ExpeditionAtmosphere.weights(360).y>.7,"day, night and golden hour use different actual photographs")
	var town:=ExpeditionFrontier.new()
	root.add_child(town);town.build();await physics_frame
	var env:Environment=town.town_environment
	check(env.sky!=null and env.sky.sky_material is ShaderMaterial,"real panorama material in existing city")
	var sky:=env.sky.sky_material as ShaderMaterial
	check(sky.get_shader_parameter("photo_day")==ExpeditionAtmosphere.DAY and sky.get_shader_parameter("photo_night")==ExpeditionAtmosphere.NIGHT,"photo panorama maps bound")
	check(env.tonemap_mode==Environment.TONE_MAPPER_FILMIC and env.adjustment_enabled and env.adjustment_saturation<1.0,"subdued adult filmic palette")
	town.apply_daylight(720)
	var sun_energy:float=town.daylight.light_energy
	check(sun_energy<1.0 and sun_energy>.6,"light without clipped white ground")
	town.apply_daylight(0)
	check(town.daylight.light_energy<sun_energy*.25 and env.ambient_light_energy>=.18,"night darker yet navigable")
	check(sky.get_shader_parameter("phase_weights")==ExpeditionAtmosphere.weights(0),"actual sky updates at night")
	var houses:Array[Node]=town.find_children("OldTownhouse*","Node3D",true,false)
	check(houses.size()>=2,"second-floor detailed houses")
	for house in houses:
		check(house.find_children("ClosedGable*","MeshInstance3D",true,false).size()==2,"gable closes roof opening")
		check(house.find_children("WeatheredTileRoof*","MeshInstance3D",true,false).size()==2,"real photo roof panels")
	check(town.house_windows.size()==6 and town.house_windows[0].emission_energy_multiplier>.25,"warm windows at night")
	var p:=Node3D.new();root.add_child(p)
	for r in ["npc:smith","npc:merchant","npc:woodworker","npc:cook"]:
		var art:=MeshFactory.humanoid(p,r,Color("#867565"))
		# Face node can be merged into a bone attachment, inspect material
		# on all rendered surfaces if that happens.
		var found:=false
		for child in art.rig.find_children("*","MeshInstance3D",true,false):
			var m:Material=child.material_override
			if m is StandardMaterial3D and m.albedo_texture!=null and m.albedo_texture.resource_path.contains("/faces/"):found=true
			if child.mesh!=null:
				for j in range(child.mesh.get_surface_count()):
					m=child.mesh.surface_get_material(j)
					if m is StandardMaterial3D and m.albedo_texture!=null and m.albedo_texture.resource_path.contains("/faces/"):found=true
		check(found,"actual head-only UV face texture on "+r)
	town.queue_free();p.queue_free();await process_frame
	print("CINEMATIC ART TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
