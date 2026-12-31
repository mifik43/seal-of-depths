class_name ExpeditionChatHub
extends RefCounted
## Closed invite-only presence chat. No account keys, offline message delivery,
## persistent transcript, public discovery, or fabricated dungeon membership.
const MAX_PACKET:=1024
const MAX_CHARS:=240
const MAX_BYTES:=480
const MAX_RECENT:=96
const RECENT_MS:=300000
const SEND_INTERVAL_MS:=750
const CONTROL_MS:=500
const MAX_BLOCKS:=32
var members:Dictionary={}
var known:Dictionary={}
var blocks:Dictionary={}
var rates:Dictionary={}
var controls:Dictionary={}
var recent:Array=[]
var report_at:int=-60000

static func marker(account:String)->String:
	return ("chat-pseudonym-v1:"+account).sha256_text().substr(0,32)
static func label(id:String)->String:
	return "Игрок "+id.substr(0,8).to_upper()

static func valid_text(text:Variant)->bool:
	if typeof(text)!=TYPE_STRING or text.strip_edges().is_empty() or text.length()>MAX_CHARS or text.to_utf8_buffer().size()>MAX_BYTES:return false
	for i in text.length():
		var c:int=text.unicode_at(i)
		if c<32 or (c>=127 and c<=159) or c in [0x2028,0x2029] or (c>=0x202a and c<=0x202e) or (c>=0x2066 and c<=0x2069):return false
	return true

func join(account:String,peer_id:int,hero_name:String)->void:
	var id:=marker(account)
	members[account]={"id":id,"label":label(id),"player":peer_id,"name":hero_name}
	known[id]=true

func leave(account:String)->void:
	members.erase(account)

func roster(account:String)->Dictionary:
	var list:Array=[]
	for other in members:
		list.append(members[other].duplicate())
	return {"type":"chat_roster","self":marker(account),"players":list,"blocked":blocks.get(account,{}).keys()}

func account_for(id:String)->String:
	for account in members:
		if members[account].id==id:return account
	return ""

func blocked(a:String,b:String)->bool:
	return blocks.get(a,{}).has(marker(b)) or blocks.get(b,{}).has(marker(a))

func prune(now:int)->void:
	while not recent.is_empty() and (now-int(recent[0].at)>RECENT_MS or recent.size()>MAX_RECENT):
		recent.pop_front()

func allow_send(account:String,now:int)->bool:
	var times:Array=rates.get(account,[])
	while not times.is_empty() and now-int(times[0])>=60000:times.pop_front()
	if not times.is_empty() and now-int(times.back())<SEND_INTERVAL_MS:return false
	var short_count:=0
	for previous in times:
		if now-int(previous)<10000:short_count+=1
	if short_count>=5 or times.size()>=15:return false
	times.append(now)
	rates[account]=times
	return true

func control(account:String,now:int)->bool:
	if now-int(controls.get(account,-60000))<CONTROL_MS:return false
	controls[account]=now
	return true

func ack(msg:Dictionary,status:String)->Dictionary:
	return {"type":"chat_ack","nonce":msg.get("nonce","") if ExpeditionFeedbackOutbox.hex_id(msg.get("nonce"),32) else "","status":status}

func send_message(account:String,msg:Dictionary,now:int)->Dictionary:
	var result:Dictionary={"ack":ack(msg,"invalid"),"outputs":[]}
	if not members.has(account):result.ack=ack(msg,"auth_required");return result
	if msg.size()!=5 or msg.get("type")!="chat_send" or not ExpeditionFeedbackOutbox.hex_id(msg.get("nonce"),32) or not valid_text(msg.get("text")) or msg.get("channel") not in ["common","direct"] or typeof(msg.get("target"))!=TYPE_STRING:return result
	var channel:String=msg.channel
	var target:String=msg.target
	if (channel=="common" and target!="") or (channel=="direct" and not ExpeditionFeedbackOutbox.hex_id(target,32)):return result
	prune(now)
	for row in recent:
		if row.sender==account and row.nonce==msg.nonce:
			result.ack=ack(msg,"accepted" if row.payload.channel==channel and row.payload.target==target and row.payload.text==msg.text else "conflict")
			return result
	if not allow_send(account,now):
		result.ack=ack(msg,"rate_limited")
		return result
	var audience:Array=[account]
	if channel=="direct":
		var other:=account_for(target)
		if other=="" or other==account or blocked(account,other):
			result.ack=ack(msg,"unavailable")
			return result
		audience.append(other)
	else:
		for other in members:
			if other!=account and not blocked(account,other):audience.append(other)
	var id:=Crypto.new().generate_random_bytes(16).hex_encode()
	if not ExpeditionFeedbackOutbox.hex_id(id,32):result.ack=ack(msg,"unavailable");return result
	var payload:Dictionary={"type":"chat_message","id":id,"channel":channel,"sender":marker(account),"label":label(marker(account)),"target":target,"text":msg.text}
	recent.append({"at":now,"sender":account,"nonce":msg.nonce,"payload":payload,"audience":audience})
	prune(now)
	for recipient in audience:
		result.outputs.append({"account":recipient,"payload":payload})
	result.ack=ack(msg,"accepted")
	return result

func change_block(account:String,msg:Dictionary,now:int)->Dictionary:
	var result:Dictionary={"type":"chat_control","status":"invalid"}
	if not members.has(account):result.status="auth_required";return result
	if msg.size()!=3 or msg.get("type")!="chat_block" or not ExpeditionFeedbackOutbox.hex_id(msg.get("target"),32) or typeof(msg.get("blocked"))!=TYPE_BOOL or msg.target==marker(account) or not known.has(msg.target):return result
	if not control(account,now):result.status="rate_limited";return result
	var list:Dictionary=blocks.get(account,{})
	if msg.blocked:
		if list.size()>=MAX_BLOCKS and not list.has(msg.target):result.status="full";return result
		list[msg.target]=true
	else:list.erase(msg.target)
	blocks[account]=list
	result.status="blocked" if msg.blocked else "unblocked"
	return result

func report(account:String,msg:Dictionary,now:int,unix_time:int,outbox:ExpeditionFeedbackOutbox)->Dictionary:
	var result:Dictionary={"type":"chat_report_receipt","status":"invalid"}
	if not members.has(account):result.status="auth_required";return result
	if msg.size()!=4 or msg.get("type")!="chat_report" or not ExpeditionFeedbackOutbox.hex_id(msg.get("id"),32) or msg.get("reason") not in ["abuse","spam","personal_info"] or not ExpeditionFeedbackOutbox.valid_version(msg.get("app_version")):return result
	if not control(account,now) or now-report_at<1000:result.status="rate_limited";return result
	prune(now)
	for row in recent:
		if row.payload.id!=msg.id or not account in row.audience or row.sender==account:continue
		report_at=now
		var reasons:Dictionary={"abuse":"Оскорбление или опасное содержание","spam":"Спам","personal_info":"Раскрытие личных данных"}
		var text:String="Жалоба на чат: "+reasons[msg.reason]+"\nОтправитель: "+label(row.payload.sender)+"\nКанал: "+("Общий" if row.payload.channel=="common" else "Личный")+"\nСообщение:\n"+row.payload.text
		var report_id:String=("chat-report-v1:"+account+":"+str(msg.id)).sha256_text().substr(0,32)
		var receipt:Dictionary=outbox.submit(account,{"type":"developer_feedback","id":report_id,"app_version":msg.app_version,"message":text},unix_time)
		result.status=receipt.status
		return result
	result.status="unavailable"
	return result
