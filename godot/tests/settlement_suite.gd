extends SceneTree
var passed:=0
var failed:=0
func check(condition:bool,caption:String)->void:
	if condition:passed+=1
	else:failed+=1;printerr("FAIL: "+caption)

func _initialize()->void:
	var settlement:=ExpeditionSettlement.new()
	var home:="40,16"
	var job:="41,16"
	var house2:="42,16"
	var farm:="44,16"
	var store:="45,16"
	var far_store:="10,30"
	var buildings:Dictionary={home:"tent",house2:"tent",job:"lumberyard",farm:"farm",store:"storehouse",far_store:"storehouse","11,31":"quarry"}
	var storage:Dictionary={store:{"hatchet":1,"trail_ration":6},far_store:{"pickaxe":1,"stew":80}}
	check(not settlement.recruit(job,buildings),"workshop is not housing")
	check(settlement.recruit(home,buildings),"recruit into tent")
	check(not settlement.recruit(home,buildings),"unique resident per tent")
	check(settlement.recruit(house2,buildings),"second tent")
	check(settlement.assign(home,job,buildings),"valid wood assignment")
	check(not settlement.assign(house2,job,buildings),"one worker per station")
	check(not settlement.assign(house2,"11,31",buildings),"no remote plot assignment")
	check(settlement.assign(house2,farm,buildings),"assign farm")
	check(settlement.uses_building(home) and settlement.uses_building(job) and not settlement.uses_building(store),"demolition locks")
	settlement.advance(179,buildings,storage)
	check(not storage[store].has("timber"),"no output early")
	check(settlement.workers[home].progress==179,"progress counted")
	settlement.advance(1,buildings,storage)
	check(storage[store].timber==4 and storage[store].trail_ration==5,"one paid shift")
	check(storage[store].hatchet==1,"tool held, not consumed")
	check(not storage[store].has("herb") and settlement.workers[house2].progress==0,"missing tool blocks farm")
	check(storage[far_store].stew==80,"remote warehouse untouched")
	storage[store].herbal_knife=1
	settlement.advance(180,buildings,storage)
	check(storage[store].herb==3 and storage[store].timber==8,"two workers produce")
	check(storage[store].trail_ration==3,"one ration per shift")
	storage[store].timber=98
	settlement.advance(180,buildings,storage)
	check(storage[store].timber==98,"output capacity blocks")
	check(storage[store].trail_ration==2,"blocked lumber consumes nothing")
	var data:=settlement.save_data()
	check(ExpeditionSettlement.from_data(data,buildings)!=null,"save round trip")
	var bad:Dictionary=data.duplicate(true)
	bad.workers[home].work="11,31"
	check(ExpeditionSettlement.from_data(bad,buildings)==null,"invalid cross-region save")
	bad=data.duplicate(true);bad.workers[home].progress=180
	check(ExpeditionSettlement.from_data(bad,buildings)==null,"invalid progress")
	bad=data.duplicate(true);bad.workers[house2].name=bad.workers[home].name
	check(ExpeditionSettlement.from_data(bad,buildings)==null,"duplicate resident ID")
	bad=data.duplicate(true);bad.workers[house2].work=job
	check(ExpeditionSettlement.from_data(bad,buildings)==null,"duplicate worksite")
	check(settlement.assign(house2,"",buildings) and settlement.workers[house2].progress==0,"unassign clears progress")
	check(settlement.dismiss(house2) and not settlement.uses_building(house2),"dismiss frees housing")
	storage[store]={"hatchet":1,"trail_ration":99}
	settlement.advance(1000000000,buildings,storage,true)
	check(storage[store].timber==16 and storage[store].trail_ration==95,"offline bounded to four shifts")
	storage[store]={"hatchet":1}
	settlement.advance(1000,buildings,storage)
	check(storage[store].size()==1 and settlement.workers[home].progress==0,"no food means no banked time")
	storage[store].trail_ration=2
	settlement.advance(1,buildings,storage)
	check(not storage[store].has("timber"),"no burst on replenishment")
	buildings[job]="forge"
	check(settlement.assign(home,job,buildings),"forge assignment allowed")
	storage[store]={"ore":2,"timber":1,"stew":1}
	settlement.advance(180,buildings,storage)
	check(storage[store]=={"iron_ingot":2},"atomic forge material consumption")
	buildings[job]="cookpot"
	storage[store]={"herb":1,"wolf_meat":1,"stew":1}
	settlement.advance(180,buildings,storage)
	check(storage[store]=={"stew":2},"food and same-output transaction net")
	# Multiple residents compete for finite ingredients in identical chronological order
	# regardless of whether movement advanced a large or many small chunks.
	var many:=ExpeditionSettlement.new()
	buildings[job]="lumberyard"
	many.recruit(home,buildings);many.recruit(house2,buildings)
	many.assign(home,job,buildings);many.assign(house2,farm,buildings)
	var clone:=ExpeditionSettlement.from_data(many.save_data(),buildings)
	var a:Dictionary={store:{"hatchet":1,"herbal_knife":1,"trail_ration":3}}
	var b:Dictionary=a.duplicate(true)
	many.advance(540,buildings,a)
	for i in range(540):clone.advance(1,buildings,b)
	check(a==b and many.save_data()==clone.save_data(),"same chronological result for bulk and minute ticks")
	var full:Dictionary={"hatchet":1,"trail_ration":2}
	for i in range(22):full["fixture_"+str(i)]=1
	storage[store]=full
	many.assign(house2,"",buildings)
	many.advance(180,buildings,storage)
	check(storage[store]==full and not storage[store].has("timber"),"type capacity blocks whole transaction")
	print("SETTLEMENT ",passed," passed, ",failed," failed")
	quit(1 if failed>0 else 0)
