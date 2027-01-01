class_name ExpeditionAccountStore
extends RefCounted
## Local-only passwordless accounts. A 256-bit random access key is shown once;
## only its SHA-256 digest is stored. Never use an ordinary password as a key.
## One server process owns this file; it is not a distributed database.
const MAX_ACCOUNTS:=256
const SLOTS:=4
var path:String
var accounts:Dictionary={}
# Explicit namespace marker, absent from pre-0.59.6 account files.
var email_accounts:Dictionary={}
var provider_accounts:Dictionary={}
var healthy:bool=true

func _init(file_path:String)->void:
	path=file_path
	if not FileAccess.file_exists(path):
		return
	var f:=FileAccess.open(path,FileAccess.READ)
	if f==null or f.get_length()>4*1024*1024:
		healthy=false
		return
	var parser:=JSON.new()
	if parser.parse(f.get_as_text())!=OK:
		healthy=false
		return
	var data:Variant=parser.data
	if typeof(data)!=TYPE_DICTIONARY or data.get("schema")!=1 or typeof(data.get("accounts"))!=TYPE_DICTIONARY or data.accounts.size()>MAX_ACCOUNTS:
		healthy=false
		return
	for digest in data.accounts:
		var record:Variant=data.accounts[digest]
		if not valid_key(digest) or typeof(record)!=TYPE_ARRAY or record.size()!=SLOTS:
			healthy=false
			return
		for slot in record:
			if slot==null:
				continue
			if typeof(slot)!=TYPE_DICTIONARY or not ExpeditionNetworkRules.hero_name(slot.get("name")) or not ExpeditionParty.valid_persistent(slot.get("hero")):
				healthy=false
				return
	accounts=data.accounts
	var markers:Variant=data.get("email_accounts",{})
	if typeof(markers)!=TYPE_DICTIONARY or markers.size()>accounts.size():
		healthy=false
		return
	for digest in markers:
		if not valid_key(digest) or not accounts.has(digest) or typeof(markers[digest])!=TYPE_BOOL or markers[digest]!=true:
			healthy=false
			return
	email_accounts=markers
	var provider_markers:Variant=data.get("provider_accounts",{})
	if typeof(provider_markers)!=TYPE_DICTIONARY or provider_markers.size()>accounts.size():
		healthy=false
		return
	for digest in provider_markers:
		if not valid_key(digest) or not accounts.has(digest) or email_accounts.has(digest) or typeof(provider_markers[digest])!=TYPE_BOOL or provider_markers[digest]!=true:
			healthy=false
			return
	provider_accounts=provider_markers
	# 0.4 characters did not track the second chapter. Lazy migration.
	for digest in accounts:
		for slot in accounts[digest]:
			if slot!=null:
				slot.hero.merge({"deep_victories":0})

static func valid_key(key:Variant)->bool:
	if typeof(key)!=TYPE_STRING or key.length()!=64:
		return false
	for c in key:
		if not c in "0123456789abcdef":
			return false
	return true

func register()->String:
	if not healthy or accounts.size()>=MAX_ACCOUNTS:
		return ""
	var key:=Crypto.new().generate_random_bytes(32).hex_encode()
	if not valid_key(key) or accounts.has(key.sha256_text()):
		return ""
	accounts[key.sha256_text()]=[null,null,null,null]
	if not flush():
		return ""
	return key

func authenticate(key:Variant)->String:
	if not healthy or not valid_key(key):
		return ""
	var digest:String=key.sha256_text()
	return digest if accounts.has(digest) and not email_accounts.has(digest) and not provider_accounts.has(digest) else ""

## Only the trusted internal identity service can supply this account ID and kind.
## Namespaces are mutually exclusive. Never merge accounts by any identity claim.
func accept_identity(digest:String,kind:String)->bool:
	if not healthy or not valid_key(digest) or not kind in ["legacy","email","provider"]:
		return false
	if kind=="legacy":
		return accounts.has(digest) and not email_accounts.has(digest) and not provider_accounts.has(digest)
	if accounts.has(digest):
		return (email_accounts.has(digest) if kind=="email" else provider_accounts.has(digest))
	if accounts.size()>=MAX_ACCOUNTS:
		return false
	accounts[digest]=[null,null,null,null]
	if kind=="email":
		email_accounts[digest]=true
	else:
		provider_accounts[digest]=true
	return flush()

func profile(digest:String)->Array:
	var slots:Array=[]
	for slot in accounts[digest]:
		if slot==null:
			slots.append(null)
		else:
			var h:Dictionary=slot.hero
			slots.append({"name":slot.name,"role":h.role,"level":h.level,"gold":h.gold,"inventory":h.inventory.duplicate(),"weapon":h.weapon,"armor":h.armor,"deep_victories":h.deep_victories})
	return slots

func create_hero(digest:String,slot:int,hero_name:String,role:String)->bool:
	if not accounts.has(digest) or slot<0 or slot>=SLOTS or accounts[digest][slot]!=null or not ExpeditionNetworkRules.hero_name(hero_name) or not ExpeditionParty.ROLES.has(role):
		return false
	accounts[digest][slot]={"name":hero_name,"hero":ExpeditionParty.fresh(role)}
	return flush()

func load_hero(digest:String,slot:int)->Variant:
	if not accounts.has(digest) or slot<0 or slot>=SLOTS or accounts[digest][slot]==null:
		return null
	return accounts[digest][slot].duplicate(true)

func flush()->bool:
	if not healthy:
		return false
	var temp:=path+".tmp"
	var f:=FileAccess.open(temp,FileAccess.WRITE)
	if f==null:
		healthy=false
		return false
	if OS.get_name() in ["Linux","macOS","FreeBSD"] and FileAccess.set_unix_permissions(temp,FileAccess.UNIX_READ_OWNER|FileAccess.UNIX_WRITE_OWNER)!=OK:
		f.close()
		healthy=false
		return false
	f.store_string(JSON.stringify({"schema":1,"accounts":accounts,"email_accounts":email_accounts,"provider_accounts":provider_accounts}))
	f.flush()
	var error:=f.get_error()
	f.close()
	if error!=OK or DirAccess.rename_absolute(temp,path)!=OK:
		healthy=false
		return false
	return true
