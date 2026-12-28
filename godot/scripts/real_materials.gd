class_name ExpeditionRealMaterials
extends RefCounted
## Physical CC0 photo surface sets. Each ORM map uses actual occlusion,
## roughness and metallic channels rather than a uniform plastic shader.
const MAPS:Dictionary={
	"wall":[preload("res://assets/real/wall_diff.webp"),preload("res://assets/real/wall_normal.webp"),preload("res://assets/real/wall_arm.webp")],
	"plaster":[preload("res://assets/real/plaster_diff.webp"),preload("res://assets/real/plaster_normal.webp"),preload("res://assets/real/plaster_arm.webp")],
	"slate":[preload("res://assets/real/slate_diff.webp"),preload("res://assets/real/slate_normal.webp"),preload("res://assets/real/slate_arm.webp")],
	"tile":[preload("res://assets/real/tile_diff.webp"),preload("res://assets/real/tile_normal.webp"),preload("res://assets/real/tile_arm.webp")],
	"forest":[preload("res://assets/real/forest_diff.webp"),preload("res://assets/real/forest_normal.webp"),preload("res://assets/real/forest_arm.webp")],
	"trail":[preload("res://assets/real/trail_diff.webp"),preload("res://assets/real/trail_normal.webp"),preload("res://assets/real/trail_arm.webp")],
	"bark":[preload("res://assets/real/bark_diff.webp"),preload("res://assets/real/bark_normal.webp"),preload("res://assets/real/bark_arm.webp")],
	"cobble":[preload("res://assets/real/cobble_diff.webp"),preload("res://assets/real/cobble_normal.webp"),preload("res://assets/real/cobble_arm.webp")],
	"oak":[preload("res://assets/real/oak_diff.webp"),preload("res://assets/real/oak_normal.webp"),preload("res://assets/real/oak_arm.webp")]
}
const HEIGHTS:Dictionary={
	"wall":preload("res://assets/real/wall_height.webp"),
	"cobble":preload("res://assets/real/cobble_height.webp"),
	"oak":preload("res://assets/real/oak_height.webp"),
	"slate":preload("res://assets/real/slate_height.webp"),
	"tile":preload("res://assets/real/tile_height.webp")
}
# Godot's POM requires UVs, not triplanar. The image is a true measured
# displacement channel, not an approximation generated from roughness.
static func apply_relief(mat:StandardMaterial3D,key:String,enabled:bool)->void:
	if not enabled or mat.uv1_triplanar or not HEIGHTS.has(key):return
	mat.heightmap_enabled=true
	mat.heightmap_texture=HEIGHTS[key]
	mat.heightmap_scale=3.0 if key in ["wall","cobble"] else 1.8
	mat.heightmap_deep_parallax=true
	mat.heightmap_min_layers=8
	mat.heightmap_max_layers=18

static func apply_maps(mat:StandardMaterial3D,key:String)->void:
	var maps:Array=MAPS[key]
	mat.albedo_texture=maps[0]
	mat.normal_enabled=true
	mat.normal_texture=maps[1]
	mat.normal_scale=.84
	mat.roughness=1.0
	mat.roughness_texture=maps[2]
	mat.roughness_texture_channel=BaseMaterial3D.TEXTURE_CHANNEL_GREEN
	mat.ao_enabled=true
	mat.ao_texture=maps[2]
	mat.ao_texture_channel=BaseMaterial3D.TEXTURE_CHANNEL_RED
	mat.ao_light_affect=.26
	mat.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	apply_relief(mat,key,ExpeditionGraphicsProfile.native_quality(RenderingServer.get_current_rendering_method(),OS.get_name(),DisplayServer.get_name()=="headless"))

static func material(key:String,tint:Color=Color.WHITE,uv:Vector3=Vector3.ONE,triplanar:bool=false)->StandardMaterial3D:
	var m:=StandardMaterial3D.new()
	m.albedo_color=tint
	m.uv1_scale=uv
	m.uv1_triplanar=triplanar
	m.uv1_triplanar_sharpness=4.0
	m.metallic=0.0
	apply_maps(m,key)
	return m

static func key_for(texture:Texture2D)->String:
	if texture==null:return ""
	var file:=texture.resource_path.get_file()
	if not file.ends_with("_diff.webp"):return ""
	var key:=file.trim_suffix("_diff.webp")
	if MAPS.has(key):return key
	return ""
