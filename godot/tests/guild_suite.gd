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
func run()->void:
	var s:=ExpeditionState.new()
	s.new_hero("Тестер","human","warrior")
	for id in ExpeditionGuilds.QUESTS:
		var q:Dictionary=ExpeditionGuilds.QUESTS[id]
		check(ExpeditionGuilds.FACTIONS.has(q.guild),"guild "+id)
		for item in q.kit:check(ExpeditionState.ITEMS.has(item),"reward item "+item)
	check(not s.guilds.accept("watch1",s),"not accept outside city")
	check(s.travel("frontier"),"starter town")
	check(not s.guilds.accept("watch2",s),"chapter requires predecessor")
	check(s.guilds.accept("watch1",s) and not s.guilds.accept("watch1",s),"one acceptance")
	check(s.guilds.accept("craft1",s) and s.guilds.accept("atlas1",s) and s.guilds.accept("party1",s),"four concurrent guild paths")
	check(not s.guilds.claim("watch1","coin",s),"reject incomplete")
	check(s.travel("wilds"),"enter field")
	for i in range(3):check(s.field_kill("wolf"),"field kill contributes")
	check(s.guilds.progress("watch1",s)==3,"actual wolves after accept")
	for id in ["grove","marsh","ruins","ridge"]:check(s.discover_field(id),"discovery contributes")
	check(s.guilds.progress("atlas1",s)==4,"actual discoveries tracked")
	check(not s.guilds.claim("watch1","coin",s),"no claim in field")
	s.travel("frontier")
	var money:=s.gold
	check(s.guilds.claim("watch1","coin",s) and s.gold==money+35,"coin reward exact")
	check(not s.guilds.claim("watch1","kit",s) and s.guilds.rank("watch")==1,"exclusive once")
	check(s.guilds.accept("watch2",s),"second chapter unlocked")
	check(s.guilds.claim("atlas1","kit",s) and s.quantity("trail_ration")==4,"item reward exact")
	if s.quantity("herb")<3:s.give("herb",3-s.quantity("herb"))
	if s.quantity("ore")<2:s.give("ore",2-s.quantity("ore"))
	var herb:=s.quantity("herb")
	var ore:=s.quantity("ore")
	check(s.guilds.claim("craft1","coin",s) and s.quantity("herb")==herb-3 and s.quantity("ore")==ore-2,"delivery consumes exact items")
	check(s.guilds.accept("craft2",s),"second craft chapter")
	s.give("planks",2);s.give("leather_strip",2);s.give("polished_gem",99)
	check(not s.guilds.claim("craft2","kit",s) and s.quantity("planks")==2,"full bag does not consume delivery")
	s.take("polished_gem",99)
	check(s.guilds.claim("craft2","kit",s),"kit delivered")
	check(s.guilds.rank("craft")==2 and s.shop_price("pickaxe")==13 and s.shop_price("mace")==22,"master discount scoped")
	var g:=s.gold
	check(s.buy("pickaxe") and s.gold==g-13,"actual discounted purchase")
	s.gold=100
	check(s.ally_hire("mystic"),"hire companion")
	for i in range(6):
		s.hp=1
		check(s.ally_action("mystic","heal"),"real companion heal")
	check(s.guilds.progress("party1",s)==6 and s.guilds.claim("party1","kit",s),"ally assistance earned quest")
	check(s.guilds.accept("party2",s),"gather chapter")
	var payload:=s.save_data()
	var loaded:=ExpeditionState.load_data(payload)
	check(loaded!=null and loaded.guilds.rank("craft")==2 and loaded.guilds.missions.watch2.state==1,"v12 save roundtrip and rank")
	var bad:=payload.duplicate(true);bad.guilds.watch3.state=1
	check(ExpeditionState.load_data(bad)==null,"impossible unlocked successor denied")
	bad=payload.duplicate(true);bad.guilds.watch1.choice="both"
	check(ExpeditionState.load_data(bad)==null,"invalid choice denied")
	bad=payload.duplicate(true);bad.guilds.party2.count=999
	check(ExpeditionState.load_data(bad)==null,"event overcount denied")
	bad=payload.duplicate(true);bad.erase("guilds")
	check(ExpeditionState.load_data(bad)==null,"required v12 state")
	bad.version=11
	for legacy_id in ExpeditionState.OBSIDIAN_ENEMIES:bad.enemy_hp.erase(legacy_id)
	var legacy:=ExpeditionState.load_data(bad)
	check(legacy!=null and legacy.guilds.rank("watch")==0 and legacy.gold==s.gold,"v11 compatible")
	# D20 stance actual deterministic outcome and preview.
	var b:=ExpeditionState.new()
	b.new_hero("Тактик","human","warrior")
	check(not b.choose_stance("assault"),"no stance outside battle")
	check(b.begin_fight("warden"),"tactical fight")
	var normal:=b.combat_preview("attack")
	check(b.choose_stance("assault"),"assault selected")
	var power:=b.combat_preview("attack")
	check(power.damage>normal.damage and power.chance<=normal.chance,"assault tradeoff")
	check(b.choose_stance("precision"),"precision selected")
	var precise:=b.combat_preview("attack")
	check(precise.damage<normal.damage and precise.chance>=normal.chance,"precision tradeoff")
	check(not b.choose_stance("invalid"),"unknown stance denied")
	# Compare two independent heroes, same enemy and rolls.
	var a:=ExpeditionState.new();a.new_hero("А","human","warrior");a.begin_fight("warden")
	var c:=ExpeditionState.new();c.new_hero("Б","human","warrior");c.begin_fight("warden");c.choose_stance("defense")
	var ra:=a.turn("attack",20,20)
	var rc:=c.turn("attack",20,20)
	check(rc.enemy_hit<=ra.enemy_hit and rc.hero_hit<ra.hero_hit,"defense applied to both real damages")
	# Actual scene and interaction, not only domain methods.
	var game:Node3D=load("res://scenes/expedition.tscn").instantiate()
	root.add_child(game)
	await process_frame
	game.save_enabled=false
	game.sfx.enabled=false
	game.new_game("Гильдия","human","warrior")
	await physics_frame
	check(game.player.weapon_pivot.has_node("GlovedGrip"),"first-person weapon has glove")
	game.action("menu:world")
	game.action("guild_journal")
	check(game.panel_id=="guild_journal" and game.hud.service_open,"journal reachable through world menu")
	game.action("guild_accept:watch1")
	check(game.state.guilds.missions.watch1.state==0,"journal cannot accept remotely")
	game.hud.close_service()
	game.state.travel("frontier")
	game.start(game.state)
	await physics_frame
	var board_pos:=ExpeditionDungeon.cell_position(Vector2i(6,8))
	game.player.position=board_pos+Vector3(0,.9,-1.45)
	await physics_frame
	game.update_target()
	check(game.near_target.get("id","")=="guild_board","physical board reachable")
	game.action("interact")
	check(game.panel_id=="guild_board" and game.hud.service_open,"board opens by interaction")
	game.action("guild_accept:watch1")
	check(game.state.guilds.missions.watch1.state==1,"actual board acceptance")
	game.hud.close_service()
	game.state.travel("dungeon")
	game.start(game.state)
	await physics_frame
	game.begin_fight("warden")
	game.action("stance:assault")
	check(game.state.combat_stance=="assault" and game.hud.stance_grid.visible,"actual combat stance control")
	check(not game.hud.category_grid.visible,"combat toolbar replaces navigation")
	game.fight_delay=0
	game.combat_action("attack")
	await process_frame
	game.queue_free()
	await process_frame
	print("GUILD TESTS: %d/%d passed"%[checks-failures,checks])
	quit(failures)
