extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1;printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func run()->void:
	check(ExpeditionKingdoms.FACTIONS.size()==4 and ExpeditionKingdoms.KINGDOMS.size()==4,"exactly four selectable kingdoms")
	check(ExpeditionKingdoms.PROLOGUE.size()==4 and ExpeditionKingdoms.prologue().contains("Перемирие Четырёх Печатей"),"original lore has a war, truce and invitation")
	check(ExpeditionKingdoms.prologue().contains("исчез несколько столетий назад") and ExpeditionKingdoms.prologue().contains("подчинить земли на поверхности"),"lore honors historical premise")
	var faction_signatures:Array[String]=[]
	for id in ExpeditionKingdoms.FACTIONS:
		var b:=ExpeditionKingdoms.kingdom_bonuses(id)
		check(ExpeditionKingdoms.total_bonus(b)==4,"equal total faction points "+id)
		check(not faction_signatures.has(str(b)),"distinct faction signature "+id)
		faction_signatures.append(str(b))
		var info:=ExpeditionKingdoms.info(id)
		check(not info.brief.is_empty() and not info.oath.is_empty() and not info.recruiter.is_empty(),"unique narrative and recruitment "+id)
		check(ExpeditionKingdoms.can_choose(ExpeditionKingdoms.UNBOUND,id),"unbound may choose "+id)
		check(not ExpeditionKingdoms.can_choose(id,id),"already sworn cannot select again "+id)
		info.bonus.strength=99;info.name="bad mutation"
		check(ExpeditionKingdoms.kingdom_bonuses(id).strength<4 and ExpeditionKingdoms.info(id).name!="bad mutation","info copied deeply")
	check(not ExpeditionKingdoms.can_choose("earth","sky") and not ExpeditionKingdoms.can_choose("","earth"),"no switching or malformed origin")
	check(not ExpeditionKingdoms.can_choose(ExpeditionKingdoms.UNBOUND,ExpeditionKingdoms.UNBOUND),"legacy unbound is not selectable")
	var class_signatures:Array[String]=[]
	for id in ExpeditionKingdoms.CLASS_BONUSES:
		var b:=ExpeditionKingdoms.class_bonuses(id)
		check(ExpeditionKingdoms.total_bonus(b)==4,"balanced class points "+id)
		check(not class_signatures.has(str(b)),"distinct class signature "+id)
		class_signatures.append(str(b))
		b.intelligence=500
		check(ExpeditionKingdoms.class_bonuses(id).intelligence<4,"class lookup copied")
		for kingdom in ExpeditionKingdoms.FACTIONS:
			var a:=ExpeditionKingdoms.attributes(kingdom,id)
			var d:=ExpeditionKingdoms.breakdown(kingdom,id)
			check(ExpeditionKingdoms.total_bonus(a)==48,"all sixteen builds equal total: "+kingdom+"/"+id)
			check(a==d.total and d.kingdom==ExpeditionKingdoms.kingdom_bonuses(kingdom) and d.professions==ExpeditionKingdoms.zero(),"explainable characteristic sources")
			var copy:=a.duplicate(true);a.strength=999
			check(ExpeditionKingdoms.attributes(kingdom,id)==copy,"returned attributes independent")
		var legacy:=ExpeditionKingdoms.attributes(ExpeditionKingdoms.UNBOUND,id)
		check(ExpeditionKingdoms.total_bonus(legacy)==44,"legacy neutral no arbitrary allegiance bonus")
	for role in ExpeditionKingdoms.PROFESSION_EFFECTS:
		var effect:Dictionary=ExpeditionKingdoms.PROFESSION_EFFECTS[role]
		var locked:=ExpeditionKingdoms.profession_bonuses({role:0})
		var apprentice:=ExpeditionKingdoms.profession_bonuses({role:1})
		var trained:=ExpeditionKingdoms.profession_bonuses({role:3})
		var master:=ExpeditionKingdoms.profession_bonuses({role:5})
		check(ExpeditionKingdoms.total_bonus(locked)==0,"locked profession contributes no points "+role)
		check(apprentice[effect.main]==1 and ExpeditionKingdoms.total_bonus(apprentice)==1,"unlocked gives one point "+role)
		check(trained[effect.main]==1 and trained[effect.secondary]==1 and ExpeditionKingdoms.total_bonus(trained)==2,"rank3 secondary "+role)
		check(master[effect.main]==2 and master[effect.secondary]==1 and ExpeditionKingdoms.total_bonus(master)==3,"rank5 mastery points "+role)
	var all_max:={"smith":5,"herbalist":5,"leatherworker":5,"woodworker":5,"jeweler":5,"cook":5}
	var reverse:={"cook":5,"jeweler":5,"woodworker":5,"leatherworker":5,"herbalist":5,"smith":5}
	var max_bonus:=ExpeditionKingdoms.profession_bonuses(all_max)
	check(max_bonus==ExpeditionKingdoms.profession_bonuses(reverse),"unlock and dictionary order independent")
	check(ExpeditionKingdoms.total_bonus(max_bonus)<=16,"global profession growth bounded")
	for key in ExpeditionKingdoms.ATTRIBUTES:check(max_bonus[key]<=ExpeditionKingdoms.PROFESSION_CAP,"cap on "+key)
	check(ExpeditionKingdoms.total_bonus(ExpeditionKingdoms.attributes("earth","warrior",all_max))==64,"maximum endgame build has same bounded total")
	check(ExpeditionKingdoms.total_bonus(ExpeditionKingdoms.attributes("water","mage",all_max))==64,"no faction wins raw point budget at max ranks")
	check(ExpeditionKingdoms.format_bonuses(ExpeditionKingdoms.kingdom_bonuses("earth")).contains("Сила +2"),"Russian concise UI delta")
	for bad in [null,5,"bad",[],{"cook":-1},{"cook":6},{"cook":true},{"cook":"5"},{"cook":5.0},{"spy":1},{1:1}]:
		check(not ExpeditionKingdoms.valid_professions(bad) and ExpeditionKingdoms.attributes("earth","warrior",bad).is_empty(),"malformed profession input denied")
	for bad in [null,0,"","unknown",[],{}]:
		check(not ExpeditionKingdoms.valid_kingdom(bad,true) and ExpeditionKingdoms.kingdom_bonuses(bad).is_empty(),"malformed faction denied")
		check(not ExpeditionKingdoms.valid_class(bad) and ExpeditionKingdoms.class_bonuses(bad).is_empty(),"malformed class denied")
	check(ExpeditionKingdoms.breakdown("moon","warrior").is_empty() and ExpeditionKingdoms.breakdown("earth","spy").is_empty(),"no fabricated stats for unknown IDs")
	check(all_max=={"smith":5,"herbalist":5,"leatherworker":5,"woodworker":5,"jeweler":5,"cook":5},"input professions remain intact")
	print("KINGDOMS TESTS: %d/%d passed"%[checks-failures,checks])
	quit(0 if failures==0 else 1)
