class_name ExpeditionNetworkRules
extends RefCounted
## Local co-op sandbox, separate from solo saves and the commercial economy.
## Map, movement speed and input validation are shared by client and server.
const VERSION:=6
const SIZE:=Vector2i(21,11)
const CELL:=4.0
const SPEED:=3.4
const RADIUS:=0.38
const MAX_ROOM:=4
const MAX_PEERS:=16
const MAP:=[
	"#####################",
	"#...........#.......#",
	"#..##..##...#..##...#",
	"#...........#.......#",
	"#..##..##...#..##...#",
	"#...........G.......#",
	"#..##..##...#..##...#",
	"#...........#.......#",
	"#..##..##...#..##...#",
	"#...........#.......#",
	"#####################",
]
static func valid_endpoint(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.strip_edges()!=value or value.length()>300:
		return false
	# Plain WS is strictly loopback, including custom local server ports.
	var pattern:=RegEx.new()
	if value.begins_with("ws://"):
		pattern.compile("^ws://(127\\.0\\.0\\.1|localhost):([0-9]{1,5})$")
		var match_local:=pattern.search(value)
		return match_local!=null and int(match_local.get_string(2))>=1024 and int(match_local.get_string(2))<=65535
	# Remote connection must use verified TLS. No credentials, query, fragments,
	# encoded path, arbitrary URL schemes, or whitespace are accepted.
	pattern.compile("^wss://([A-Za-z0-9.-]{1,253})(?::([0-9]{1,5}))?(/[A-Za-z0-9._/-]{0,128})?$")
	var m:=pattern.search(value)
	if m==null:
		return false
	for label in m.get_string(1).split("."):
		if label.is_empty() or label.length()>63 or label.begins_with("-") or label.ends_with("-"):
			return false
	var port:=m.get_string(2)
	return (port=="" or int(port)>=1 and int(port)<=65535) and not m.get_string(3).contains("..")

static func room_code(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.length()<3 or value.length()>12:
		return false
	for c in value:
		if not c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789":
			return false
	return true

static func hero_name(value:Variant)->bool:
	if typeof(value)!=TYPE_STRING or value.strip_edges()!=value or value.is_empty() or value.length()>24:
		return false
	for char in value:
		var code:int=char.unicode_at(0)
		if code<32 or code==127:
			return false
	return true

static func axis(value:Variant)->bool:
	return typeof(value) in [TYPE_INT,TYPE_FLOAT] and is_finite(float(value)) and float(value) in [-1.0,0.0,1.0]

static func spawn(slot:int)->Vector2:
	return Vector2((2+slot*2)*CELL,5*CELL)

static func walkable(p:Vector2,gate_open:bool=false)->bool:
	for d in [Vector2(-RADIUS,-RADIUS),Vector2(-RADIUS,RADIUS),Vector2(RADIUS,-RADIUS),Vector2(RADIUS,RADIUS)]:
		var q:Vector2=p+d
		var cell:=Vector2i(roundi(q.x/CELL),roundi(q.y/CELL))
		if cell.x<0 or cell.y<0 or cell.x>=SIZE.x or cell.y>=SIZE.y or MAP[cell.y][cell.x]=="#" or (MAP[cell.y][cell.x]=="G" and not gate_open):
			return false
	return true

static func move(p:Vector2,axis_value:Vector2,delta:float,gate_open:bool=false,running:bool=false)->Vector2:
	var v:=axis_value.limit_length(1.0)*(5.7 if running else SPEED)*clampf(delta,0,0.1)
	var next:=p+Vector2(v.x,0)
	if walkable(next,gate_open):
		p=next
	next=p+Vector2(0,v.y)
	if walkable(next,gate_open):
		p=next
	return p
