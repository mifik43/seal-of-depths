class_name ExpeditionSettlement
extends RefCounted
## Deterministic outpost economy. Every completed shift consumes food.
## Tools/materials belong to the warehouse on the same plot; no invisible stock.
const VERSION:=1
const FEE:=18
const MAX_WORKERS:=8
const SHIFT:=180
const OFFLINE_CAP:=720
const FOODS:=["trail_ration","stew"]
const NAMES:=["Агата","Варлам","Дарина","Илья","Мирон","Нина","Остап","Рада"]
const JOBS:={
	"lumberyard":{"name":"Лесоруб","tool":"hatchet","need":{},"item":"timber","count":4},
	"quarry":{"name":"Каменщик","tool":"pickaxe","need":{},"item":"stone_chunk","count":4},
	"farm":{"name":"Травник","tool":"herbal_knife","need":{},"item":"herb","count":3},
	"sawmill":{"name":"Плотник","tool":"","need":{"timber":2},"item":"planks","count":3},
	"forge":{"name":"Кузнец","tool":"","need":{"ore":2,"timber":1},"item":"iron_ingot","count":2},
	"cookpot":{"name":"Повар","tool":"","need":{"herb":1,"wolf_meat":1},"item":"stew","count":2}
}
var workers:Dictionary={}

static func plot(cell:Variant)->int:
	var pos:=ExpeditionBuildRules.parse_cell(cell)
	if not ExpeditionBuildRules.allowed_plot(pos):return -1
	for i in range(ExpeditionBuildRules.PLOTS.size()):
		if ExpeditionBuildRules.PLOTS[i].has_point(pos):return i
	return -1

func recruit(home:String,buildings:Dictionary)->bool:
	if workers.size()>=MAX_WORKERS or workers.has(home) or buildings.get(home)!="tent" or plot(home)<0:return false
	for name in NAMES:
		var used:=false
		for worker in workers.values():
			if worker.name==name:used=true;break
		if not used:
			workers[home]={"name":name,"work":"","progress":0,"done":0}
			return true
	return false

func dismiss(home:String)->bool:
	return workers.erase(home)

func can_assign(home:String,work:String,buildings:Dictionary)->bool:
	if not workers.has(home) or buildings.get(home)!="tent":return false
	if work=="":return true
	if plot(home)<0 or plot(home)!=plot(work) or not JOBS.has(buildings.get(work)):return false
	for other in workers:
		if other!=home and workers[other].work==work:return false
	return true

func assign(home:String,work:String,buildings:Dictionary)->bool:
	if not can_assign(home,work,buildings):return false
	if workers[home].work!=work:
		workers[home].work=work
		workers[home].progress=0
	return true

func uses_building(cell:String)->bool:
	if workers.has(cell):return true
	for worker in workers.values():
		if worker.work==cell:return true
	return false

# Return the first stable cell whose single warehouse can pay and receive
# the whole transaction; never consume half a recipe in another building.
func _candidate(home:String,buildings:Dictionary,storage:Dictionary)->Dictionary:
	if not workers.has(home) or buildings.get(home)!="tent":return {}
	var work:String=workers[home].work
	if work=="" or not can_assign(home,work,buildings):return {}
	var job:Dictionary=JOBS[buildings[work]]
	var cells:=storage.keys()
	cells.sort()
	for cell in cells:
		if buildings.get(cell)!="storehouse" or plot(cell)!=plot(home):continue
		var stock:Dictionary=storage[cell]
		if job.tool!="" and int(stock.get(job.tool,0))<1:continue
		for food in FOODS:
			if int(stock.get(food,0))<1:continue
			var need:Dictionary=job.need.duplicate()
			need[food]=int(need.get(food,0))+1
			var next:Dictionary=stock.duplicate()
			var enough:=true
			for item in need:
				if int(next.get(item,0))<int(need[item]):enough=false;break
				next[item]-=int(need[item])
				if next[item]==0:next.erase(item)
			if not enough:continue
			var amount:=int(next.get(job.item,0))+int(job.count)
			if amount>99:continue
			next[job.item]=amount
			if next.size()>ExpeditionBuildRules.STORAGE_TYPES:continue
			return {"cell":cell,"stock":next}
	return {}

func status(home:String,buildings:Dictionary,storage:Dictionary)->String:
	if not workers.has(home):return "Свободное жильё"
	var entry:Dictionary=workers[home]
	if entry.work=="":return "Без работы"
	if not can_assign(home,entry.work,buildings):return "Рабочее место отсутствует"
	if _candidate(home,buildings,storage).is_empty():return "Простаивает: проверьте склад, продовольствие, инструмент, сырьё и место"
	return "%s · %d/%d мин. · смен: %d"%[JOBS[buildings[entry.work]].name,int(entry.progress),SHIFT,int(entry.done)]

func advance(minutes:int,buildings:Dictionary,storage:Dictionary,offline:bool=false)->void:
	var duration:=clampi(minutes,0,OFFLINE_CAP if offline else 1440)
	if duration==0:return
	# Simulate time in chronological shift-completion order. Simultaneous
	# completions resolve by stable home cell order, rechecking warehouse
	# capacity and ingredients at commit; blocked time is never banked.
	var homes:=workers.keys()
	homes.sort()
	var remaining:=duration
	while remaining>0:
		var eligible:Array=[]
		var step:=remaining
		for home in homes:
			var entry:Dictionary=workers[home]
			if _candidate(home,buildings,storage).is_empty():
				entry.progress=0
				continue
			eligible.append(home)
			step=mini(step,SHIFT-int(entry.progress))
		if eligible.is_empty():break
		for home in eligible:
			workers[home].progress+=step
		remaining-=step
		for home in eligible:
			var entry:Dictionary=workers[home]
			if entry.progress<SHIFT:continue
			var candidate:=_candidate(home,buildings,storage)
			entry.progress=0
			if candidate.is_empty():continue
			storage[candidate.cell]=candidate.stock
			entry.done=mini(1000000000,int(entry.done)+1)

func save_data()->Dictionary:
	return {"version":VERSION,"workers":workers.duplicate(true)}

static func _integer(value:Variant,low:int,high:int)->bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and value>=low and value<=high and floorf(float(value))==float(value)

static func from_data(raw:Variant,buildings:Dictionary)->ExpeditionSettlement:
	if typeof(raw)!=TYPE_DICTIONARY or raw.size()!=2 or not _integer(raw.get("version"),VERSION,VERSION) or typeof(raw.get("workers"))!=TYPE_DICTIONARY or raw.workers.size()>MAX_WORKERS:return null
	var result:=ExpeditionSettlement.new()
	var names:Dictionary={}
	for home in raw.workers:
		if typeof(home)!=TYPE_STRING or plot(home)<0 or buildings.get(home)!="tent":return null
		var entry:Variant=raw.workers[home]
		if typeof(entry)!=TYPE_DICTIONARY or entry.size()!=4 or typeof(entry.get("name"))!=TYPE_STRING or not entry.name in NAMES or names.has(entry.name):return null
		if typeof(entry.get("work"))!=TYPE_STRING or not _integer(entry.get("progress"),0,SHIFT-1) or not _integer(entry.get("done"),0,1000000000):return null
		if entry.work=="" and int(entry.progress)!=0:return null
		result.workers[home]={"name":entry.name,"work":entry.work,"progress":int(entry.progress),"done":int(entry.done)}
		names[entry.name]=true
	for home in result.workers:
		if not result.can_assign(home,result.workers[home].work,buildings):return null
	return result
