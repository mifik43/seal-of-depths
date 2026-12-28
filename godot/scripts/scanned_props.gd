class_name ExpeditionScannedProps
extends RefCounted
## Real UV-mapped CC0 Poly Haven models. Shared mesh resources retain PBR,
## generated import LODs and a conservative geometry budget. These decorative
## props never create collision; existing architecture/grid controls gameplay.
const FORT:PackedScene=preload("res://assets/scanned/modular_fort_01.glb")
const MODELS:Dictionary={
	"door":preload("res://assets/scanned/large_castle_door.glb"),
	"barrel":preload("res://assets/scanned/wine_barrel_01.glb"),
	"cliff":preload("res://assets/scanned/rock_face_01.glb"),
	"boulder":preload("res://assets/scanned/rock_07.glb"),
	"crate":preload("res://assets/scanned/wooden_crate_01.glb"),
	"stump":preload("res://assets/scanned/tree_stump_01.glb"),
	"firepit":preload("res://assets/scanned/stone_fire_pit.glb"),
	"statue":preload("res://assets/scanned/gothic_statue.glb"),
	"lantern":preload("res://assets/scanned/wooden_lantern_01.glb"),
	"fern":preload("res://assets/scanned/fern_02.glb")
}
const MODULE_NAMES:Dictionary={
	"fort_wall":"wall_thick_straight_01",
	"fort_wall_detail":"wall_thick_straight_02",
	"fort_tower":"tower_round",
	"fort_arch":"wall_thin_gate_01"
}
static var _cache:Dictionary={}

static func _gather(n:Node3D,relative:Transform3D,parts:Array,selector:String)->void:
	var t:=relative*n.transform
	if n is MeshInstance3D and n.mesh!=null and (selector.is_empty() or str(n.name).contains(selector)):
		parts.append({"mesh":n.mesh,"transform":t})
	for child in n.get_children():
		if child is Node3D:_gather(child,t,parts,selector)

static func model(id:String)->Dictionary:
	if _cache.has(id):return _cache[id]
	var scene:PackedScene
	var selector:String=""
	if MODULE_NAMES.has(id):
		scene=FORT
		selector=MODULE_NAMES[id]
	elif MODELS.has(id):
		scene=MODELS[id]
	else:
		return {}
	var root:=scene.instantiate() as Node3D
	var parts:Array=[]
	_gather(root,Transform3D.IDENTITY,parts,selector)
	var bounds:=AABB()
	var first:=true
	for part in parts:
		var t:Transform3D=part.transform
		var b:AABB=t*part.mesh.get_aabb()
		bounds=b if first else bounds.merge(b)
		first=false
	root.free()
	if parts.is_empty() or minf(bounds.size.x,minf(bounds.size.y,bounds.size.z))<=.001:
		push_error("Scanned model has invalid bounds: "+id)
		return {}
	var data:Dictionary={"parts":parts,"bounds":bounds}
	_cache[id]=data
	return data

static func spawn(parent:Node3D,id:String,pos:Vector3,target_size:Vector3,rotation_y:float=0.0)->Node3D:
	if not target_size.is_finite() or minf(target_size.x,minf(target_size.y,target_size.z))<=0:return null
	var data:=model(id)
	if data.is_empty():return null
	var root:=Node3D.new()
	root.name="Scan_"+id
	root.position=pos
	root.rotation.y=rotation_y
	parent.add_child(root)
	var bounds:AABB=data.bounds
	var scale_fit:=target_size/bounds.size
	var center:=bounds.get_center()
	var fit:=Node3D.new()
	fit.scale=scale_fit
	fit.position=-Vector3(center.x,bounds.position.y,center.z)*scale_fit
	root.add_child(fit)
	for part in data.parts:
		var piece:=MeshInstance3D.new()
		piece.mesh=part.mesh
		piece.transform=part.transform
		# Imported LODs remain enabled. Do not generate any object collider.
		piece.lod_bias=0.8 if OS.has_feature("mobile") or OS.has_feature("web") else 1.0
		fit.add_child(piece)
	return root
