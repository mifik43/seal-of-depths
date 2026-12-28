extends SceneTree
var checks:=0
var failures:=0
func check(ok:bool,what:String)->void:
	checks+=1
	if not ok:
		failures+=1
		printerr("FAIL: ",what)
func _initialize()->void:
	call_deferred("run")
func fill(hero:ExpeditionState)->void:
	hero.gold=500
	hero.level=5
	hero.restore()
	for item in ["herb","ore","silverleaf","bog_essence","iron_ingot"]:hero.inventory[item]=40
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Маг","human","mage")
	fill(s)
	check(not ExpeditionMagic.learn(s,"ember"),"cannot learn outside town")
	s.travel("frontier")
	s.level=1
	check(not ExpeditionMagic.learn(s,"ember"),"required level")
	s.level=5
	check(not ExpeditionMagic.enchant(s,"ember"),"enchant requires learned school")
	var before_gold:=s.gold
	var before_ore:=s.quantity("ore")
	var before_herb:=s.quantity("herb")
	check(ExpeditionMagic.learn(s,"ember") and s.gold==before_gold-12 and s.quantity("ore")==before_ore-1 and s.quantity("herb")==before_herb-2,"real tuition and materials")
	check(not ExpeditionMagic.learn(s,"ember"),"no duplicate tuition")
	for school in ["frost","storm","ward"]:check(ExpeditionMagic.learn(s,school),"learn "+school)
	check(s.available_spells().size()==9,"new spells plus level-appropriate class and arcana")
	check(s.equip_field_spell(0,"ember_bolt") and s.equip_field_spell(1,"light_mend"),"learned spell equip")
	check(s.field_spell(0).id=="ember_bolt" and s.field_spell(1).id=="light_mend","active slots")
	check(ExpeditionMagic.enchant(s,"ember"),"fire inscription")
	var paid:=s.gold;var paid_ore:=s.quantity("ore")
	check(not ExpeditionMagic.enchant(s,"ember") and s.gold==paid and s.quantity("ore")==paid_ore,"identical inscription cannot repurchase")
	var old_weapon:=s.weapon
	s.give("mace");s.equip("mace")
	check(ExpeditionMagic.active(s).is_empty(),"binding not copied to different weapon")
	s.equip(old_weapon)
	check(ExpeditionMagic.active(s)=="ember","old blade resumes enchant")
	check(ExpeditionMagic.enchant(s,"frost") and s.weapon_enchant.size()==2 and s.weapon_enchant.school=="frost","new rune replaces old, no stack")
	s.travel("wilds")
	var frost_damage:=s.field_damage("wolf",false,15)
	s.weapon_enchant.clear()
	var basic:=s.field_damage("wolf",false,15)
	check(frost_damage==basic+1,"field frost actual extra damage")
	s.weapon_enchant={"weapon":s.weapon,"school":"ember"}
	check(s.field_damage("wolf",false,15)==basic+3 and s.field_damage("wolf",false,1)==0,"fire extra damage only successful hit")
	s.weapon_enchant.school="storm"
	var storm_normal:=s.field_damage("wolf",false,15)
	var storm_critical:=s.field_damage("wolf",false,20)
	s.weapon_enchant.clear()
	check(storm_normal==s.field_damage("wolf",false,15)+2 and storm_critical==s.field_damage("wolf",false,20)+5,"storm bonus and critical bonus do not stack with fire")
	s.weapon_enchant={"weapon":s.weapon,"school":"ward"}
	s.hp=10
	s.field_damage("wolf",false,1)
	check(s.hp==10,"miss does not heal")
	s.field_damage("wolf",false,15)
	check(s.hp==12,"ward heals on real hit")
	s.travel("dungeon");s.begin_fight("warden")
	s.weapon_enchant.school="frost"
	var frozen_preview:=s.combat_preview("attack")
	s.weapon_enchant.clear()
	check(frozen_preview.damage==s.combat_preview("attack").damage+1,"D20 preview includes only current rune")
	s.weapon_enchant={"weapon":s.weapon,"school":"frost"}
	var clone:=ExpeditionState.load_data(s.save_data())
	clone.begin_fight("warden")
	clone.weapon_enchant.clear()
	var plain_hit:=clone.turn("attack",20,20)
	var frost_hit:=s.turn("attack",20,20)
	check(frost_hit.hero_hit==plain_hit.hero_hit+1 and frost_hit.enemy_hit<plain_hit.enemy_hit,"D20 frost damages and weakens retaliation")
	s.turn("retreat",1,1)
	s.enemy_hp.warden=ExpeditionState.ENEMIES.warden.hp
	s.restore()
	s.begin_fight("warden")
	var mp:=s.mp
	s.set_combat_space(10.0,true)
	check(s.turn("magic:0",20,1).is_empty() and s.mp==mp,"D20 spell range, no wasted mana")
	s.set_combat_space(2.0,false)
	check(s.turn("magic:0",20,1).is_empty() and s.mp==mp,"D20 blocked line of sight")
	s.set_combat_space(2.0,true)
	var spell_hit:=s.turn("magic:0",20,1)
	check(spell_hit.hero_hit>0 and spell_hit.magic=="ember_bolt" and s.mp==mp-9,"D20 fire spell actual damage and cost")
	s.hp=5
	var heal:=s.turn("magic:1",1,1)
	check(heal.magic=="light_mend" and s.hp==31,"D20 healing action real effect")
	s.turn("retreat",1,1)
	s.equip_field_spell(1,"runic_aegis")
	s.restore()
	s.begin_fight("warden")
	var guarded:=s.turn("magic:1",1,20)
	check(guarded.magic=="runic_aegis" and guarded.enemy_hit>0,"D20 ward consumes round and incoming damage")
	s.turn("retreat",1,1)
	s.equip_field_spell(0,"glacier_shard")
	s.begin_fight("warden")
	s.restore()
	var frozen:=s.turn("magic:0",20,20)
	check(frozen.magic=="glacier_shard" and frozen.hero_hit>0,"D20 frost actual hit")
	if not s.active_enemy.is_empty():s.turn("retreat",1,1)
	s.region="frontier";s.restore()
	# Ensure enchant does not survive sale/disposition of last bound copy.
	s.weapon_enchant={"weapon":old_weapon,"school":"storm"}
	s.equip("mace")
	check(s.take(old_weapon,s.quantity(old_weapon)) and s.weapon_enchant.is_empty(),"last bound item removal clears rune")
	check(ExpeditionMagic.enchant(s,"storm"),"storm inscribes new weapon")
	var snap:=s.save_data()
	check(ExpeditionState.load_data(snap)!=null,"v14 saved schools and slots")
	var invalid:=snap.duplicate(true);invalid.magic_studies.bogus=true
	check(ExpeditionState.load_data(invalid)==null,"unknown school rejected")
	invalid=snap.duplicate(true);invalid.weapon_enchant.school="bogus"
	check(ExpeditionState.load_data(invalid)==null,"unknown inscription denied")
	invalid=snap.duplicate(true);invalid.weapon_enchant.weapon="dagger"
	check(ExpeditionState.load_data(invalid)==null,"absent weapon invalid")
	invalid=snap.duplicate(true);invalid.magic_studies.erase("frost")
	check(ExpeditionState.load_data(invalid)==null,"unlearned equipped spell invalid")
	var legacy:=snap.duplicate(true);legacy.version=13;legacy.erase("magic_studies");legacy.erase("weapon_enchant");legacy.field_spell_slots=["ice","meteor"]
	var restored:=ExpeditionState.load_data(legacy)
	check(restored!=null and restored.magic_studies.is_empty() and restored.weapon_enchant.is_empty(),"v13 migration retains legacy spells")
	# Live NPC district altar and actual UI actions.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Маг","human","mage")
	game.state.travel("frontier")
	fill(game.state)
	game.start(game.state)
	await physics_frame
	check(not game.dungeon.grid.get_id_path(ExpeditionFrontier.ARRIVAL,ExpeditionMagic.ALTAR_CELL).is_empty(),"physical altar accessible from arrival")
	var altar:Node=game.dungeon.get_node_or_null("SchoolRuneAltar")
	check(altar!=null and altar.find_child("CarvedSlatePedestal",true,false)!=null,"carved relief altar geometry")
	var gems:Array[Node]=altar.find_children("FacetedSchoolCrystal*","MeshInstance3D",true,false)
	check(gems.size()==4 and gems.all(func(g):return g.mesh is ArrayMesh and g.mesh.get_surface_count()==1),"four original faceted crystal meshes")
	game.open_panel("magic_altar")
	game.handle_service("magic_learn:ember")
	check(not game.state.magic_studies.has("ember"),"remote fabricated panel cannot learn")
	game.hud.close_service()
	var p:=ExpeditionDungeon.cell_position(ExpeditionMagic.ALTAR_CELL)
	game.player.position=p+Vector3(-1.3,.9,0)
	game.player.rotation.y=-PI/2
	await physics_frame
	game.action("interact")
	check(game.panel_id=="magic_altar","actual E at school altar")
	game.handle_service("magic_learn:ember")
	game.handle_service("magic_enchant:ember")
	check(game.state.magic_studies.has("ember") and ExpeditionMagic.active(game.state)=="ember","live button learns and inscribes")
	game.open_panel("spells")
	game.handle_service("spell_equip:0:ember_bolt")
	check(game.state.field_spell(0).id=="ember_bolt","actual book selects school spell")
	game.hud.close_service()
	game.state.travel("wilds")
	game.start(game.state)
	await physics_frame
	var mob:ExpeditionWildMob=game.dungeon.field_mobs[0]
	game.player.position=mob.position+Vector3(-2.2,.9,0)
	game.player.position.y=game.dungeon.ground_height(game.player.position)+.9
	game.player.rotation.y=-PI/2
	game.locked_mob=mob
	await physics_frame
	var mana:int=game.state.mp
	check(game.field_cast(0) and game.state.mp==mana-9 and float(game.field_cooldowns.ember_bolt)>0,"live field spell uses mana and cooldown")
	game.hud.close_service()
	game.state.travel("dungeon")
	game.start(game.state)
	await physics_frame
	var e:ExpeditionEnemy=game.enemies.slime
	game.player.position=e.position+Vector3(-1.5,0,0)
	game.player.rotation.y=-PI/2
	await physics_frame
	game.begin_fight("slime")
	game.fight_delay=0
	mana=game.state.mp
	game.action("field_ability_1")
	check(game.state.mp==mana-9,"live D20 school spell through existing slot action")
	game.queue_free()
	await process_frame
	print("MAGIC ",checks-failures," passed, ",failures," failed")
	quit(1 if failures>0 else 0)
