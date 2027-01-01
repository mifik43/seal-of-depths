class_name ExpeditionEmailAuth
extends Node
## Bounded asynchronous HTTP requests to a separately scoped local identity service.
## Never accepts an address, URL, account ID, or secret from a client.
const MAX_PENDING:=8
const AUTH_TIMEOUT:=4.0
const BODY_LIMIT:=2048
var enabled:bool=false
var port:int=19092
var secret:String=""
var pending:Dictionary={}
signal completed(id:int,operation:String,status:int,payload:Dictionary)

func configure()->bool:
	var value:=OS.get_environment("SEAL_EMAIL_AUTH_ENABLED")
	if value in ["","0"]:
		return true
	if value!="1":
		return false
	var port_text:=OS.get_environment("SEAL_EMAIL_AUTH_INTERNAL_PORT")
	if not port_text.is_empty():
		if not port_text.is_valid_int() or int(port_text)<1024 or int(port_text)>65535:
			return false
		port=int(port_text)
	var path:=OS.get_environment("SEAL_AUTH_INTERNAL_SECRET_FILE")
	if path.is_empty() or not path.is_absolute_path() or path.begins_with("res://") or path.begins_with("user://"):
		return false
	if OS.get_name() in ["Linux","macOS","FreeBSD"] and (FileAccess.get_unix_permissions(path)&63)!=0:
		return false
	var f:=FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()>128:
		return false
	secret=f.get_as_text().strip_edges()
	f.close()
	if not ExpeditionAccountStore.valid_key(secret):
		return false
	enabled=true
	return true

func begin(id:int,operation:String,body:Dictionary)->bool:
	if not enabled or pending.size()>=MAX_PENDING or pending.has(id):
		return false
	if not operation in ["login","revalidate","link"]:
		return false
	var req:=HTTPRequest.new()
	req.timeout=AUTH_TIMEOUT
	req.body_size_limit=BODY_LIMIT
	req.max_redirects=0
	add_child(req)
	pending[id]=req
	req.request_completed.connect(_done.bind(id,operation,req),CONNECT_ONE_SHOT)
	var route: String="/internal/link" if operation=="link" else "/internal/session"
	var headers:=PackedStringArray(["Content-Type: application/json","X-Seal-Internal: "+secret])
	if req.request("http://127.0.0.1:%d%s"%[port,route],headers,HTTPClient.METHOD_POST,JSON.stringify(body))!=OK:
		cancel(id)
		return false
	return true

func cancel(id:int)->void:
	if not pending.has(id):return
	var req:HTTPRequest=pending[id]
	pending.erase(id)
	if is_instance_valid(req):
		req.cancel_request()
		req.queue_free()

func _done(result:int,code:int,_headers:PackedStringArray,body:PackedByteArray,id:int,operation:String,req:HTTPRequest)->void:
	if pending.get(id)!=req:return
	pending.erase(id)
	req.queue_free()
	var payload:Dictionary={}
	if result==HTTPRequest.RESULT_SUCCESS and body.size()<=BODY_LIMIT:
		var parsed:Variant=JSON.parse_string(body.get_string_from_utf8())
		if typeof(parsed)==TYPE_DICTIONARY:
			payload=parsed
	else:
		code=0
	completed.emit(id,operation,code,payload)
