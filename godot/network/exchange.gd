class_name ExpeditionExchange
extends RefCounted
## Room-local, non-escrow offers. No inventory mutations until the named
## recipient accepts the exact server-generated offer ID.
var serial:int=0
var offers:Dictionary={}
const TTL:int=45000

func cancel_member(id:int)->void:
	for offer_id in offers.keys():
		var o:Dictionary=offers[offer_id]
		if id in [o.seller,o.buyer]:
			offers.erase(offer_id)

func expire(now:int)->void:
	for offer_id in offers.keys():
		if now>=int(offers[offer_id].expires):
			offers.erase(offer_id)

func for_member(id:int,now:int)->Array:
	var result:Array=[]
	for offer_id in offers:
		var o:Dictionary=offers[offer_id]
		if id in [o.seller,o.buyer]:
			var entry:=o.duplicate()
			entry.id=offer_id
			entry.seconds=maxi(0,ceili(float(o.expires-now)/1000.0))
			entry.erase("expires")
			result.append(entry)
	return result

func eligible(party:ExpeditionParty,seller:int,buyer:int,positions:Dictionary,authenticated:Dictionary)->bool:
	return seller!=buyer and authenticated.has(seller) and authenticated.has(buyer) and party.heroes.has(seller) and party.heroes.has(buyer) and positions.has(seller) and positions.has(buyer) and party.combat=="" and int(party.heroes[seller].hp)>0 and int(party.heroes[buyer].hp)>0 and party.near(positions[seller],ExpeditionParty.CAMP) and party.near(positions[buyer],ExpeditionParty.CAMP)

func stock_ok(party:ExpeditionParty,seller:int,buyer:int,item:String,price:int)->bool:
	if not ExpeditionParty.ITEMS.has(item) or price<0 or price>10000:
		return false
	var a:Dictionary=party.heroes[seller]
	var b:Dictionary=party.heroes[buyer]
	return int(a.inventory.get(item,0))>0 and item not in [a.weapon,a.armor] and int(b.inventory.get(item,0))<99 and int(b.gold)>=price and int(a.gold)+price<=1000000

func offer(party:ExpeditionParty,seller:int,buyer:int,item:String,price:int,positions:Dictionary,authenticated:Dictionary,now:int)->bool:
	expire(now)
	if not eligible(party,seller,buyer,positions,authenticated) or not stock_ok(party,seller,buyer,item,price) or not for_member(seller,now).is_empty() or not for_member(buyer,now).is_empty():
		return false
	serial+=1
	offers[serial]={"seller":seller,"buyer":buyer,"item":item,"price":price,"expires":now+TTL}
	return true

func accept(party:ExpeditionParty,buyer:int,offer_id:int,positions:Dictionary,authenticated:Dictionary,now:int)->bool:
	expire(now)
	if not offers.has(offer_id):
		return false
	var o:Dictionary=offers[offer_id]
	if buyer!=o.buyer:
		return false
	if not eligible(party,o.seller,buyer,positions,authenticated) or not stock_ok(party,o.seller,buyer,o.item,o.price):
		offers.erase(offer_id)
		return false
	var a:Dictionary=party.heroes[o.seller]
	var b:Dictionary=party.heroes[buyer]
	a.inventory[o.item]-=1
	if a.inventory[o.item]==0:
		a.inventory.erase(o.item)
	b.inventory[o.item]=int(b.inventory.get(o.item,0))+1
	a.gold+=int(o.price)
	b.gold-=int(o.price)
	offers.erase(offer_id)
	party.event="Обмен завершён: "+str(ExpeditionParty.ITEMS[o.item].name)
	return true

func cancel(id:int,offer_id:int)->bool:
	if not offers.has(offer_id) or not id in [offers[offer_id].seller,offers[offer_id].buyer]:
		return false
	offers.erase(offer_id)
	return true
