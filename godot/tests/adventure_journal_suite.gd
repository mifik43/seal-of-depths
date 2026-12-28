extends SceneTree
var checks:int=0
var failures:int=0
func _initialize()->void:
	call_deferred("run")
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func row_for(j:ExpeditionAdventureJournal,category:String,tier:int=1)->Dictionary:
	for row in j.offers(tier):
		if row.category==category:return row
	return {}
func sample_subject(event:String,index:int=0)->String:
	match event:
		"visit":return ExpeditionAdventureJournal.REGIONS[index%ExpeditionAdventureJournal.REGIONS.size()]
		"ally_action":return ["attack","guard","heal"][index%3]
		_:return "subject_"+str(index)
func fulfill(j:ExpeditionAdventureJournal,row:Dictionary)->void:
	var template:Dictionary=ExpeditionAdventureJournal.TEMPLATES[row.template]
	for i in range(int(row.need)):
		var event:String=template.events[i%template.events.size()] if template.distinct=="event" else template.events[0]
		j.record(event,sample_subject(event,i if template.distinct!="" else 0))
func complete(j:ExpeditionAdventureJournal,category:String,tier:int=1)->Dictionary:
	var row:=row_for(j,category,tier)
	check(j.accept(row.id,tier),"accept "+row.template+" cycle "+str(j.cycle))
	fulfill(j,row)
	check(j.claimable(row.id),"ready "+row.template)
	return j.claim(row.id)
func invalid(raw:Dictionary,what:String)->void:
	check(ExpeditionAdventureJournal.from_data(raw)==null,what)
func run()->void:
	var journal:=ExpeditionAdventureJournal.from_data(null)
	check(journal!=null and journal.cycle==0 and journal.active_contracts().is_empty(),"old saves default to empty optional journal")
	check(journal.offers().size()==6 and journal.offers()==journal.offers(),"six deterministic offers without time")
	check(ExpeditionAdventureJournal.tier_for_level(1)==1 and ExpeditionAdventureJournal.tier_for_level(5)==2 and ExpeditionAdventureJournal.tier_for_level(10)==3,"tier thresholds")
	check(journal.record("field_kill","wolf")==0,"no retroactive progress")
	var combat:=row_for(journal,"combat")
	var gather:=row_for(journal,"gather")
	check(not journal.accept(row_for(journal,"combat",2).id,1),"cannot forge higher tier offer")
	check(journal.accept(combat.id) and not journal.accept(combat.id),"accepted once")
	check(journal.accept(gather.id) and not journal.accept(row_for(journal,"craft").id),"two concurrent contracts max")
	check(not journal.refresh(),"active expedition cannot rotate away silently")
	check(journal.record("bad_event","wolf")==0 and journal.record("field_kill","")==0 and journal.record("field_kill","a/b")==0,"unknown and malformed events rejected")
	check(journal.record("field_kill","wolf")==1 and journal.record("field_kill","wolf")==1,"count objective records successful repeated encounters")
	check(not journal.claimable(combat.id) and journal.claim(combat.id).is_empty(),"no early reward")
	check(journal.record("gather_resource","herb")==1 and journal.record("gather_resource","herb")==0,"different resource types, not duplicate nodes")
	check(journal.record("gather_resource","ore")==1 and journal.claimable(gather.id),"different resource completes naturalist")
	# Preserve live progress and distinct tokens through the actual JSON
	# representation used in save files.
	var saved:=journal.save_data()
	saved.active[combat.id].progress=0
	check(journal.active[combat.id].progress==2,"save payload is detached copy")
	var reloaded:=ExpeditionAdventureJournal.from_data(JSON.parse_string(JSON.stringify(journal.save_data())))
	check(reloaded!=null and reloaded.active_contracts()==journal.active_contracts(),"JSON roundtrip retains exact active progress")
	check(reloaded.record("gather_resource","ore")==0,"distinct seen keys retained after reload")
	check(reloaded.record("field_kill","wolf")==1 and reloaded.claimable(combat.id),"restored counter completes")
	var preview:=reloaded.reward(combat.id)
	preview.gold=99999
	var prize:=reloaded.claim(combat.id)
	check(prize.gold==combat.gold and prize.xp==combat.xp and not reloaded.claimable(combat.id),"authoritative reward cannot be mutated by preview")
	check(reloaded.claim(combat.id).is_empty(),"reward exactly once")
	check(not reloaded.accept(row_for(reloaded,"combat",2).id,2),"level-up does not reopen claimed category in same cycle")
	check(reloaded.claim(gather.id).gold==gather.gold and reloaded.can_refresh(),"claim both and voluntary cycle becomes available")
	check(reloaded.completion_history().size()==2 and reloaded.totals.combat==1 and reloaded.totals.gather==1,"history and lifetime counts")
	var claimed_save:=ExpeditionAdventureJournal.from_data(JSON.parse_string(JSON.stringify(reloaded.save_data())))
	check(claimed_save!=null and claimed_save.claim(combat.id).is_empty(),"reload cannot reopen claimed reward")
	check(reloaded.refresh() and reloaded.cycle==1 and reloaded.offers()[0].template!=combat.template,"voluntary refresh deterministically rotates")
	check(reloaded.claimed_current.is_empty() and reloaded.totals.combat==1,"rotation never discards lifetime history")
	check(reloaded.accept(row_for(reloaded,"combat").id),"new rotating offer")
	var old_id:String=row_for(reloaded,"combat").id
	reloaded.record("field_kill","wolf")
	check(reloaded.abandon(old_id) and not reloaded.abandon(old_id),"abandon explicit irreversible progress reset only; no penalty")
	check(reloaded.accept(old_id) and reloaded.active[old_id].progress==0,"voluntary reaccept starts clean")
	reloaded.abandon(old_id)
	# Exercise every template/tier, all event modes and capped rewards.
	var all:=ExpeditionAdventureJournal.new()
	for turn in range(6):
		var tier:=1+turn%3
		for category in ExpeditionAdventureJournal.CATEGORIES:
			var row:=row_for(all,category,tier)
			var result:=complete(all,category,tier)
			check(not result.is_empty() and result.gold<=25 and result.xp<=46,"bounded award "+row.template+" tier "+str(tier))
			if category=="explore":check(result.gold==0 and result.xp<=10,"visits cannot farm gold")
		check(all.refresh(),"voluntary uninterrupted cycle")
	check(all.totals.combat==6 and all.totals.gather==6 and all.history.size()==24,"bounded history retains latest 24")
	check(all.unlocked_titles().size()==6 and all.trophies().size()==18,"cosmetic category titles earned with no streak")
	check(ExpeditionAdventureJournal.from_data(JSON.parse_string(JSON.stringify(all.save_data())))!=null,"trimmed history saves roundtrip")
	# Long horizon trophies unlock at stable lifetime counts, not time.
	for i in range(19):
		complete(all,"combat",3)
		all.refresh()
	check(all.totals.combat==25,"lifetime counters survive bounded history")
	check(all.unlocked_titles().size()==8,"third combat title at 25 without mandatory login")
	var strict:=ExpeditionAdventureJournal.new()
	var id:String=row_for(strict,"gather").id
	strict.accept(id)
	strict.record("gather_resource","herb")
	var bad:=strict.save_data();bad.active[id].progress=2;invalid(bad,"seen count inconsistent")
	bad=strict.save_data();bad.active[id].seen=["gather_resource:herb","gather_resource:herb"];bad.active[id].progress=2;invalid(bad,"duplicate distinct key")
	bad=strict.save_data();bad.active[id].seen=["craft:herb"];invalid(bad,"wrong event in seen")
	bad=strict.save_data();bad.active[id].tier=4;invalid(bad,"tier out of range")
	bad=strict.save_data();bad.active[id].extra=true;invalid(bad,"extra active property forbidden")
	bad=strict.save_data();bad.cycle=1;invalid(bad,"stale active ID across cycles")
	bad=strict.save_data();bad.cycle=-1;invalid(bad,"invalid cycle")
	bad=strict.save_data();bad.totals.combat=1;invalid(bad,"unbacked total rejected before history truncation")
	bad=strict.save_data();bad.claimed=["naturalist"];invalid(bad,"claimed without history and active overlap")
	bad=strict.save_data();bad.history=[{"id":"0:watch_patrol:1","cycle":0,"template":"watch_patrol","tier":1}];invalid(bad,"history without claimed cycle")
	bad=claimed_save.save_data();bad.history.append(bad.history[0].duplicate());invalid(bad,"duplicated history IDs")
	bad=claimed_save.save_data();bad.claimed.append(bad.claimed[0]);invalid(bad,"duplicated current claims")
	bad=claimed_save.save_data();bad.totals.explore=INF;invalid(bad,"nonfinite total rejected")
	bad=claimed_save.save_data();bad.totals.unknown=0;invalid(bad,"unknown category")
	check(ExpeditionAdventureJournal.from_data([])==null and ExpeditionAdventureJournal.from_data({})==null,"wrong root type or missing required fields")
	var explore:=ExpeditionAdventureJournal.new()
	var route:=row_for(explore,"explore")
	explore.accept(route.id)
	check(explore.record("visit","not_a_region")==0 and explore.record("visit","wilds")==1 and explore.record("visit","wilds")==0,"arrival requires actual region and unique destination")
	var mixed:=ExpeditionAdventureJournal.new()
	var variety:=row_for(mixed,"variety")
	mixed.accept(variety.id)
	check(mixed.record("field_kill","wolf")==1 and mixed.record("field_kill","bandit")==0,"mixed contract counts different activity kinds, not mob IDs")
	print("ADVENTURE JOURNAL TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
