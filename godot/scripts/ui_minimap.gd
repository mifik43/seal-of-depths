class_name ExpeditionUIMinimap
extends Control
## Local navigation only, no enemy or undiscovered secret markers.
var grid:AStarGrid2D
var cell:=Vector2i(-999,-999)
var heading:float=0
var zone:String=""
var last_grid_id:int=0
func _ready()->void:
	mouse_filter=Control.MOUSE_FILTER_IGNORE
func update_map(map:AStarGrid2D,hero:Vector2i,angle:float,title:String)->void:
	if map==null:return
	var changed:=not is_instance_valid(grid) or map.get_instance_id()!=last_grid_id or cell!=hero or absf(angle_difference(heading,angle))>.08 or zone!=title
	grid=map;last_grid_id=map.get_instance_id();cell=hero;heading=angle;zone=title
	if changed:queue_redraw()
func _draw()->void:
	if grid==null or size.x<40 or size.y<40:return
	var frame:=ExpeditionUIPalette.box(Color("#6689b1"),Color(.026,.060,.12,.86),10)
	draw_style_box(frame,Rect2(Vector2.ZERO,size))
	var font:=ThemeDB.fallback_font
	var header:=zone.get_slice(" · ",0)
	while header.length()>1 and font.get_string_size(header,HORIZONTAL_ALIGNMENT_LEFT,-1,12).x>size.x-26:header=header.left(-1)
	draw_string(font,Vector2(8,15),header,HORIZONTAL_ALIGNMENT_LEFT,-1,12,ExpeditionUIPalette.TEXT)
	draw_string(font,Vector2(size.x-17,15),"С",HORIZONTAL_ALIGNMENT_LEFT,-1,12,ExpeditionUIPalette.GOLD)
	var unit:=floorf(minf((size.x-14)/13,(size.y-24)/9))
	var origin:=Vector2((size.x-unit*13)*.5,20)
	for y in range(-4,5):
		for x in range(-6,7):
			var at:=cell+Vector2i(x,y)
			var pos:=origin+Vector2(x+6,y+4)*unit
			var tint:=Color("#1c3046")
			if grid.region.has_point(at):
				tint=Color("#35506a") if grid.is_point_solid(at) else Color("#81a9a0")
			draw_rect(Rect2(pos,Vector2.ONE*(unit-1)),tint)
	var center:=origin+Vector2(6.5,4.5)*unit
	var forward:=Vector2(-sin(heading),-cos(heading))
	var side:=Vector2(forward.y,-forward.x)
	draw_colored_polygon(PackedVector2Array([center+forward*unit*1.35,center-forward*unit*.65+side*unit*.65,center-forward*unit*.65-side*unit*.65]),ExpeditionUIPalette.GOLD)
