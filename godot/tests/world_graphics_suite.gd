extends SceneTree
var count:=0
var failures:=0
func check(ok:bool,what:String)->void:
	count+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func metrics(w:Node3D)->Dictionary:
	var grass:=0;var extra:=0;var flowers:=0;var tris:=0;var maximum:=0
	for n in w.find_children("*","MultiMeshInstance3D",true,false):
		if not n.has_meta("vegetation_kind") or not n.visible:continue
		var m:=n.multimesh as MultiMesh
		var c:=m.visible_instance_count if m.visible_instance_count>=0 else m.instance_count
		var kind:=str(n.get_meta("vegetation_kind"))
		if kind=="grass":grass+=c
		elif kind=="extra":extra+=c
		elif kind=="flowers":flowers+=c
		tris+=m.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX].size()*c
		maximum=maxi(maximum,m.instance_count)
	return {"grass":grass,"extra":extra,"flowers":flowers,"vertices":tris,"maximum":maximum}
func settings(w:ExpeditionWilds)->void:
	var path:=w.grid.get_id_path(Vector2i(3,14),Vector2i(5,14))
	var init_npcs:=w.npcs.size();var init_interactables:=w.interactables.size()
	var init_bodies:=w.find_children("*","PhysicsBody3D",true,false).size()
	ExpeditionGraphicsProfile.apply_world(w,"low")
	var low:=metrics(w)
	check(low.grass>0 and low.extra==0 and low.flowers>0,"low has thinned volumetric foliage")
	check(w.daylight.directional_shadow_max_distance==38.0 and w.daylight.directional_shadow_mode==DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS,"low has real reduced shadow draw budget")
	ExpeditionGraphicsProfile.apply_world(w,"balanced")
	var middle:=metrics(w)
	check(middle.grass>low.grass and middle.vertices>low.vertices and middle.extra==0,"balanced increases instances and actual mesh complexity")
	check(w.daylight.directional_shadow_max_distance==72.0,"balanced original shadow range")
	ExpeditionGraphicsProfile.apply_world(w,"high")
	var hi:=metrics(w)
	check(hi.extra>0 and hi.flowers>middle.flowers and hi.vertices>middle.vertices,"high adds near detail blades and flowering plants")
	check(w.daylight.directional_shadow_max_distance==96.0,"high shadow range")
	ExpeditionGraphicsProfile.apply_world(w,"ultra")
	var maxq:=metrics(w)
	check(maxq.extra>hi.extra and maxq.vertices>hi.vertices and maxq.maximum<=300,"ultra still bounded individual multimesh batches")
	check(w.daylight.directional_shadow_max_distance==120.0,"ultra extra shadow range")
	check(w.grid.get_id_path(Vector2i(3,14),Vector2i(5,14))==path and w.npcs.size()==init_npcs and w.interactables.size()==init_interactables,"quality preserves navigation NPCs and interactions")
	check(w.find_children("*","PhysicsBody3D",true,false).size()==init_bodies,"quality creates no physical objects")
	check(not w.field_env.ssao_enabled and not w.field_env.ssil_enabled and not w.field_env.volumetric_fog_enabled,"portable GPU unsupported effects remain off")
	ExpeditionGraphicsProfile.apply_world(w,"low")
	check(metrics(w)==low,"repeated lowering quality restores original low budget")
	ExpeditionGraphicsProfile.apply_world(w,"unknown")
	check(w.get_meta("graphics_tier")=="balanced" and metrics(w)==middle,"invalid tier safely returns to balanced")
	print("budget ",w.get_script().resource_path,": ",low," -> ",middle," -> ",hi," -> ",maxq)
func run()->void:
	var variants:Array[ExpeditionWilds]=[ExpeditionWilds.new(),ExpeditionHighlands.new(),ExpeditionMoonwood.new()]
	for w in variants:
		root.add_child(w);w.build()
		await physics_frame
		check(w.get_node_or_null("LivingGroundCover")!=null,"actual ground cover in "+w.get_script().resource_path)
		settings(w)
		w.queue_free();await process_frame
	var dungeon:=ExpeditionDungeon.new();root.add_child(dungeon);dungeon.build();await physics_frame
	var original:Array[float]=[]
	for l in dungeon.torch_lights:original.append(l.light_energy)
	ExpeditionGraphicsProfile.apply_world(dungeon,"low")
	var low_shadows:=0
	for l in dungeon.torch_lights:low_shadows+=int(l.shadow_enabled)
	ExpeditionGraphicsProfile.apply_world(dungeon,"ultra")
	var ultra_shadows:=0
	for i in range(dungeon.torch_lights.size()):
		ultra_shadows+=int(dungeon.torch_lights[i].shadow_enabled)
		check(is_equal_approx(dungeon.torch_lights[i].light_energy,original[i]),"torch brightness unaffected by changing budget")
	var total_shadows:=0
	for l in dungeon.find_children("*","OmniLight3D",true,false):total_shadows+=int(l.shadow_enabled)
	check(low_shadows<=1 and ultra_shadows>low_shadows and ultra_shadows>=mini(7,dungeon.torch_lights.size()) and total_shadows<=10,"torch shadow budget switches")
	dungeon.queue_free();await process_frame
	print("WORLD GRAPHICS TESTS: %d/%d passed"%[count-failures,count])
	quit(0 if failures==0 else 1)
