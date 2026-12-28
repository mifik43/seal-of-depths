class_name ExpeditionTargetIndicator
extends Node3D
## Subtle world-space marker for the interaction already selected by main.
## The marker never scans for targets, changes physics or shows through walls.
var reduced_motion:bool=false
var marker:MeshInstance3D
var paint:StandardMaterial3D
var selected:String=""
var intensity:float=0.0
var goal:float=0.0
var phase:float=0.0
var _tint:=Color("#e6bc76")

func _ready()->void:
	marker=MeshInstance3D.new()
	marker.mesh=_make_marker()
	marker.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	paint=StandardMaterial3D.new()
	paint.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
	paint.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	paint.cull_mode=BaseMaterial3D.CULL_DISABLED
	paint.vertex_color_use_as_albedo=true
	paint.no_depth_test=false
	paint.albedo_color=Color(_tint,0)
	marker.material_override=paint
	add_child(marker)
	hide()
	set_process(false)

func _make_marker()->ArrayMesh:
	# Four thin broken arcs, softly feathered by vertex alpha. Unlike a light
	# or overlay, this has physical world position and respects the depth buffer.
	var vertices:=PackedVector3Array()
	var colors:=PackedColorArray()
	var indices:=PackedInt32Array()
	for quarter in range(4):
		var base:=vertices.size()
		for j in range(13):
			var angle:=float(quarter)*PI/2.0+.12+float(j)/12.0*(PI/2.0-.24)
			var direction:=Vector3(cos(angle),0,sin(angle))
			for k in range(4):
				var r:float=[.91,.956,.984,1.035][k]
				var alpha:float=[0.0,1.0,1.0,0.0][k]
				vertices.append(direction*r)
				colors.append(Color(1.0,1.0,1.0,alpha))
		for j in range(12):
			for k in range(3):
				var a:=base+j*4+k
				indices.append_array(PackedInt32Array([a,a+4,a+1,a+1,a+4,a+5]))
	var arrays:Array=[]
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX]=vertices
	arrays[Mesh.ARRAY_COLOR]=colors
	arrays[Mesh.ARRAY_INDEX]=indices
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	return mesh

func show_target(entry:Dictionary,ground_y:float)->void:
	if entry.is_empty() or not entry.has("pos") or not entry.has("id"):
		clear_target()
		return
	if not is_node_ready():return
	var id:=str(entry.id)
	if not entry.pos is Vector3:
		clear_target()
		return
	if not is_finite(ground_y) or not (entry.pos as Vector3).is_finite():
		clear_target()
		return
	var radius:=.61
	_tint=Color("#e6bc76")
	if id.begins_with("enemy:"):
		_tint=Color("#ed806c")
		radius=.83
	elif id in ["chest","deep_cache"]:
		radius=.77
	elif id in ["altar","camp","gate","deep_gate"]:
		radius=.97
	elif not ExpeditionResources.kind(id).is_empty():
		_tint=Color("#b9d385")
		radius=.55
	elif id.begins_with("enter_") or id.begins_with("return_") or id.begins_with("exit_") or id=="exit":
		_tint=Color("#8fcbd4")
		radius=.92
	if selected!=id:
		selected=id
		intensity=0.0 if not reduced_motion else .82
		phase=0.0
	var p:Vector3=entry.pos
	global_position=Vector3(p.x,ground_y+.045,p.z)
	marker.scale=Vector3(radius,1,radius)
	goal=.82
	show()
	set_process(true)
	if reduced_motion:paint.albedo_color=Color(_tint,.82)

func clear_target()->void:
	selected=""
	goal=0.0
	if not is_node_ready():return
	if reduced_motion:
		intensity=0.0
		paint.albedo_color=Color(_tint,0.0)
		hide()
		set_process(false)

func _process(delta:float)->void:
	phase=fmod(phase+delta,TAU*8.0)
	intensity=move_toward(intensity,goal,delta*6.0)
	var pulse:=1.0 if reduced_motion else .94+.06*sin(phase*2.0)
	paint.albedo_color=Color(_tint,intensity*pulse)
	if goal<=0 and intensity<=.001:
		hide()
		set_process(false)
