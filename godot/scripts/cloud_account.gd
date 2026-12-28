class_name ExpeditionCloudAccount
extends Node
## Standalone solo cloud backup cabinet. Fixed HTTPS origin; no local server,
## ChatGPT identity, multiplayer authority, payments or arbitrary destinations.
signal completed(operation:String,status:int,result:Dictionary)
const API:="https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site/api/godot/v1"
const SESSION_KEY:="seal-godot-session-v1"
const RESPONSE_LIMIT:=360000
var token:String=""
var account:Dictionary={}
var slots:Array=[]
var issued_key:String=""
var busy:bool=false
var operation:String=""
var http:HTTPRequest

static func valid_secret(value:String,prefix:String)->bool:
	if not value.begins_with(prefix) or value.length()!=prefix.length()+64: return false
	var lower:=value.trim_prefix(prefix)
	for c in lower:
		if not c in "0123456789abcdef": return false
	return true

static func valid_token(value:String)->bool:
	return valid_secret(value,"SEAL3D-S-")

static func valid_key(value:String)->bool:
	return valid_secret(value,"SEAL3D-")

func _ready()->void:
	http=HTTPRequest.new()
	http.timeout=15
	http.max_redirects=0
	http.body_size_limit=RESPONSE_LIMIT
	add_child(http)
	http.request_completed.connect(done)
	if OS.has_feature("web"):
		var storage:=JavaScriptBridge.get_interface("sessionStorage")
		if storage!=null:
			var saved:Variant=storage.getItem(SESSION_KEY)
			if typeof(saved)==TYPE_STRING and valid_token(str(saved)):token=str(saved)

func set_session(value:String)->void:
	token=value if valid_token(value) else ""
	if OS.has_feature("web"):
		var storage:=JavaScriptBridge.get_interface("sessionStorage")
		if storage!=null:
			if token.is_empty():storage.removeItem(SESSION_KEY)
			else:storage.setItem(SESSION_KEY,token)
	if token.is_empty():
		account={}
		slots=[]
		issued_key=""

func send(op:String,path:String,method:HTTPClient.Method,data:Dictionary={},auth:bool=true)->bool:
	if busy or not is_instance_valid(http) or auth and not valid_token(token):return false
	var headers:=PackedStringArray(["Accept: application/json"])
	if auth:headers.append("X-Seal-Session: "+token)
	var body:=""
	if method!=HTTPClient.METHOD_GET:
		headers.append("Content-Type: application/json")
		body=JSON.stringify(data)
		if body.to_utf8_buffer().size()>355000:return false
	operation=op
	busy=true
	var err:=http.request(API+path,headers,method,body)
	if err!=OK:
		busy=false
		completed.emit(op,0,{"ok":false,"error":"network_error"})
		return false
	return true

func register(name:String)->bool:
	var n:=name.strip_edges()
	return n.length()>=1 and n.length()<=32 and send("register","/register",HTTPClient.METHOD_POST,{"displayName":n},false)

func login(key:String)->bool:
	var k:=key.strip_edges()
	return valid_key(k) and send("login","/login",HTTPClient.METHOD_POST,{"key":k},false)

func refresh()->bool:
	return send("me","/me",HTTPClient.METHOD_GET)

func logout()->bool:
	return send("logout","/logout",HTTPClient.METHOD_POST)

func download(slot:int)->bool:
	return slot>=1 and slot<=4 and send("get:"+str(slot),"/slots/"+str(slot),HTTPClient.METHOD_GET)

func upload(slot:int,revision:int,code:String)->bool:
	return slot>=1 and slot<=4 and revision>=0 and not code.is_empty() and code.length()<=ExpeditionSave.PORTABLE_LIMIT and send("put:"+str(slot),"/slots/"+str(slot),HTTPClient.METHOD_PUT,{"revision":revision,"code":code})

func delete_account(key:String)->bool:
	return valid_key(key.strip_edges()) and send("delete","/delete-account",HTTPClient.METHOD_POST,{"key":key.strip_edges(),"confirm":true})

static func decode_response(result:int,status:int,body:PackedByteArray)->Dictionary:
	if result!=HTTPRequest.RESULT_SUCCESS or body.size()>RESPONSE_LIMIT:
		return {"ok":false,"error":"network_error"}
	var parser:=JSON.new()
	if parser.parse(body.get_string_from_utf8())!=OK:
		return {"ok":false,"error":"invalid_response"}
	var raw:Variant=parser.data
	if typeof(raw)!=TYPE_DICTIONARY or typeof(raw.get("ok"))!=TYPE_BOOL:
		return {"ok":false,"error":"invalid_response"}
	if status<200 or status>=300:
		return {"ok":false,"error":str(raw.get("error","server_error")).left(60)}
	return raw

func done(result:int,status:int,_headers:PackedStringArray,body:PackedByteArray)->void:
	var op:=operation
	busy=false
	var data:=decode_response(result,status,body)
	if data.get("ok",false):
		if op in ["register","login"]:
			var new_token:=str(data.get("token",""))
			if not valid_token(new_token) or typeof(data.get("account"))!=TYPE_DICTIONARY or op=="register" and not valid_key(str(data.get("key",""))):
				data={"ok":false,"error":"invalid_response"}
			else:
				set_session(new_token)
				account=data.account
				if op=="register":issued_key=str(data.key)
		elif op=="me":
			if typeof(data.get("account"))!=TYPE_DICTIONARY or typeof(data.get("slots"))!=TYPE_ARRAY or data.slots.size()!=4:
				data={"ok":false,"error":"invalid_response"}
			else:
				account=data.account
				slots=data.slots
		elif op in ["logout","delete"]:
			set_session("")
	if status==401 and not op in ["login","register"]:
		set_session("")
	# Never log the body or credentials.
	completed.emit(op,status,data)

static func error_text(code:String)->String:
	match code:
		"invalid_key": return "Ключ входа неверен. Проверь каждую букву и цифру."
		"sign_in_required": return "Сеанс закончился. Войди по своему ключу."
		"stale_save": return "Облачный слот изменился на другом устройстве. Обнови список и сравни версии."
		"invalid_save": return "Сохранение не принято. Проверь, что это код Godot, а не сохранение старой игры."
		"rate_limited": return "Слишком много запросов. Попробуй позже."
		"database_unavailable","server_error": return "Сервер временно недоступен. Локальный поход сохранён."
		"network_error": return "Не удалось связаться с сервером. Проверь интернет."
		"invalid_name": return "Имя должно содержать от 1 до 32 символов."
		_: return "Не удалось выполнить запрос ("+code.left(45)+")."
