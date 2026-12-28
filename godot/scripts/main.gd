extends Node3D
## Native Godot controller: scene graph, physics, independent RPG rules,
## real 3D actors, and Control UI. No HTML/JS gameplay in this prototype.
var state:ExpeditionState
var graphics_budget:ExpeditionGraphicsBudget
var dungeon:ExpeditionDungeon
var player:ExpeditionPlayer
var hud:ExpeditionHUD
var travel_overlay:ExpeditionTravelTransition
var waystone_models:Dictionary={}
var story_models:Dictionary={}
var target_glint:ExpeditionTargetIndicator
var pet_actor:ExpeditionPetActor
var pet_clock:float=0.0
var pet_name_edit:LineEdit
var field_cooldowns:Dictionary={}
var locked_mob:ExpeditionWildMob
var locked_enemy:String=""
var turn_advance:float=0.0
var turn_advance_wait:float=0.0
var full_hints:bool=false
var night_spawned:bool=false
var sfx:ExpeditionSFX
var enemies:Dictionary={}
var rng:=RandomNumberGenerator.new()
var started:bool=false
var save_enabled:bool=true
var panel_id:String=""
var near_target:Dictionary={}
var last_notice:String=""
var update_clock:float=0.0
var fight_delay:float=0.0
var mobile:bool=false
var swing_wait:float=0.0
var field_guard_time:float=0.0
var inventory_category:String="all"
var craft_role:String=""
var last_level:int=1
var build_mode:String=""
var allies:Dictionary={}
var companion_notice:float=0
var assist_turn:int=0
var world_clock:float=0
var gather_orders:Dictionary={}
var party_role:String="guardian"
var party_tab:String="orders"
var guild_tab:String="watch"
var active_workstation:String=""
var control_mode:String="auto"
var detected_touch:bool=false
var background_paused:bool=false
var autosave_clock:float=0.0
var pending_import_code:String=""
var updater:ExpeditionUpdateChecker
var cloud:ExpeditionCloudAccount
var cloud_pending_code:String=""
var cloud_pending_slot:int=0
var cloud_pending_revision:int=0

func key_action(id:String,keys:Array)->void:
	if not InputMap.has_action(id):
		InputMap.add_action(id)
	for code in keys:
		var event:=InputEventKey.new()
		event.physical_keycode=code
		if not InputMap.action_has_event(id,event):
			InputMap.action_add_event(id,event)

func configure_input()->void:
	key_action("move_forward",[KEY_W,KEY_UP])
	key_action("move_back",[KEY_S,KEY_DOWN])
	key_action("move_left",[KEY_A])
	key_action("move_right",[KEY_D])
	key_action("look_left",[KEY_LEFT])
	key_action("look_right",[KEY_RIGHT])
	key_action("sprint",[KEY_SHIFT])
	key_action("interact",[KEY_E,KEY_F])
	key_action("attack",[KEY_1])
	key_action("skill",[KEY_2])
	key_action("guard",[KEY_3])
	key_action("potion",[KEY_4])
	key_action("ether",[KEY_6])
	key_action("retreat",[KEY_5])
	key_action("inventory",[KEY_I])
	key_action("skills",[KEY_K])
	key_action("build",[KEY_B])
	key_action("party",[KEY_P])
	key_action("cancel_build",[KEY_X])
	key_action("dodge",[KEY_SPACE])
	key_action("map",[KEY_M])
	key_action("save",[KEY_F5])
	key_action("rest",[KEY_R])
	key_action("target_lock",[KEY_TAB])
	key_action("field_ability_1",[KEY_7])
	key_action("field_ability_2",[KEY_8])

func _ready()->void:
	var args:=OS.get_cmdline_user_args()
	if "--local-server" in args:
		if OS.has_feature("web") or OS.has_feature("mobile"):
			get_tree().quit(1)
			return
		var host:=ExpeditionNetworkHost.new()
		var ix:=args.find("--port")
		if ix>=0 and ix+1<args.size() and args[ix+1].is_valid_int():
			host.port=int(args[ix+1])
		add_child(host)
		return
	configure_input()
	graphics_budget=ExpeditionGraphicsBudget.new()
	add_child(graphics_budget)
	graphics_budget.setup(get_viewport())
	rng.randomize()
	control_mode=ExpeditionSave.read_control_mode()
	full_hints=ExpeditionSave.read_full_hints()
	detected_touch=OS.has_feature("web_android") or OS.has_feature("web_ios")
	if OS.has_feature("web") and not detected_touch:
		var window:=JavaScriptBridge.get_interface("window")
		if window!=null:
			var media:Variant=window.matchMedia("(pointer: coarse)")
			detected_touch=media!=null and media.matches==true
	mobile=ExpeditionSave.resolve_mobile(control_mode,OS.has_feature("mobile"),detected_touch)
	cloud=ExpeditionCloudAccount.new()
	add_child(cloud)
	cloud.completed.connect(cloud_completed)
	make_hud()
	travel_overlay=ExpeditionTravelTransition.new()
	add_child(travel_overlay)
	target_glint=ExpeditionTargetIndicator.new()
	add_child(target_glint)
	target_glint.reduced_motion=travel_overlay.reduced_motion
	updater=ExpeditionUpdateChecker.new()
	add_child(updater)
	updater.update_available.connect(func(manifest:Dictionary):
		if started:hud.notify("Доступна версия "+str(manifest.version_name)+" · Меню → Обновление Android"))
	updater.startup_check(func():return not started)
	sfx=ExpeditionSFX.new()
	add_child(sfx)

func make_hud()->void:
	hud=ExpeditionHUD.new()
	add_child(hud)
	hud.build(mobile,control_mode)
	hud.full_hints=full_hints
	hud.layout_requested.connect(change_layout)
	hud.touch_sensitivity_requested.connect(func(value:float):
		if is_instance_valid(player):player.set_touch_sensitivity(value))
	hud.new_requested.connect(new_game)
	hud.resume_requested.connect(resume_game)
	hud.action_requested.connect(action)

func change_layout(mode:String)->void:
	if started or not mode in ["auto","desktop","mobile"]:
		return
	control_mode=mode
	ExpeditionSave.write_control_mode(mode)
	mobile=ExpeditionSave.resolve_mobile(mode,OS.has_feature("mobile"),detected_touch)
	var name:=hud.name_field.text
	var race_index:=hud.race_select.selected
	var class_index:=hud.class_select.selected
	remove_child(hud)
	hud.queue_free()
	make_hud()
	hud.name_field.text=name
	hud.race_select.select(race_index)
	hud.class_select.select(class_index)
	hud.update_creation_preview()

func _notification(what:int)->void:
	if what in [NOTIFICATION_APPLICATION_FOCUS_OUT,NOTIFICATION_APPLICATION_PAUSED]:
		set_background_paused(true)
	elif what in [NOTIFICATION_APPLICATION_FOCUS_IN,NOTIFICATION_APPLICATION_RESUMED]:
		set_background_paused(false)

func set_background_paused(value:bool)->void:
	if not started or background_paused==value:
		return
	background_paused=value
	if is_instance_valid(sfx):sfx.set_paused(value)
	hud.release_inputs()
	if value:
		player.lock_controls(true)
		persist_silent()
	else:
		player.lock_controls(hud.service_open or not state.active_enemy.is_empty())
		hud.notify("Поход продолжен. Клик по сцене активирует обзор." if not mobile else "Поход продолжен.")
		fight_delay=maxf(fight_delay,1.0)

func open_transfer()->void:
	if started and not state.active_enemy.is_empty():
		hud.notify("Перенос сохранения доступен после боя.")
		return
	pending_import_code=""
	panel_id="transfer"
	if started:
		player.lock_controls(true)
	var source:=state if started else ExpeditionSave.load_saved()
	hud.show_transfer(ExpeditionSave.portable_code(source))

func transfer_check()->void:
	if not hud.service_open or not is_instance_valid(hud.transfer_input):
		return
	pending_import_code=""
	var value:=hud.transfer_input.text
	var next:=ExpeditionSave.from_portable(value)
	if next==null:
		hud.transfer_feedback("Код неверен, повреждён или относится к другой версии. Сохранение не изменено.",false)
		return
	pending_import_code=value
	hud.transfer_feedback("Герой: %s · уровень %d · %s. Нажми «Заменить локальное сохранение», только если хочешь восстановить этот поход."%[next.hero_name,next.level,next.region],true)

func transfer_apply()->void:
	if not save_enabled or not hud.service_open or not is_instance_valid(hud.transfer_input) or pending_import_code.is_empty() or pending_import_code!=hud.transfer_input.text:
		return
	if started and not state.active_enemy.is_empty():
		return
	var next:=ExpeditionSave.from_portable(pending_import_code)
	if next==null or not ExpeditionSave.save(next):
		hud.transfer_feedback("Не удалось записать сохранение. Старый поход не заменён.",false)
		return
	pending_import_code=""
	hud.close_service()
	start(next)
	hud.notify("Поход перенесён. Герой восстановлен у безопасного лагеря.")

func new_game(hero:String,race:String,school:String,kingdom:String=ExpeditionKingdoms.UNBOUND)->void:
	var next:=ExpeditionState.new()
	if next.new_hero(hero,race,school,kingdom):
		start(next)
		persist_silent()

func resume_game()->void:
	var next:=ExpeditionSave.load_saved()
	if next==null:
		return
	start(next)
	hud.notify("Сохранение загружено. Ты вернулся к безопасному лагерю своей области.")

func arrival_cell()->Vector2i:
	if state.region=="interior":return ExpeditionInterior.ARRIVAL_INTERIOR
	if state.region=="seal_temple":return ExpeditionSealTemple.ARRIVAL_TEMPLE
	if state.region=="legion_fort":return ExpeditionLegionFort.ARRIVAL_FORT
	if state.region=="underworld":return ExpeditionUnderworld.ARRIVAL_UNDER
	if state.region=="skyrealm":return ExpeditionSkyrealm.ARRIVAL_SKY
	if state.region=="undersea":return ExpeditionUndersea.ARRIVAL_SEA
	if state.region=="moonwood":return Vector2i(3,14)
	if state.region=="obsidian":return Vector2i(2,2)
	if state.region=="highlands":
		return ExpeditionHighlands.ARRIVAL_HIGH
	if state.region=="wilds":
		return ExpeditionWilds.WILD_ARRIVAL
	if state.region=="frontier":
		return ExpeditionFrontier.ARRIVAL
	if state.region=="crypt":
		return ExpeditionCrypt.ARRIVAL
	return ExpeditionDungeon.START

func start(next:ExpeditionState,from_crypt:bool=false,from_highlands:bool=false,arrival_override:Vector2i=Vector2i(-1,-1))->void:
	if is_instance_valid(player):
		remove_child(player)
		player.queue_free()
	if is_instance_valid(dungeon):
		remove_child(dungeon)
		dungeon.queue_free()
	state=next
	pet_actor=null
	pet_clock=0.0
	locked_mob=null
	locked_enemy=""
	turn_advance=0.0
	turn_advance_wait=0.0
	night_spawned=false
	field_cooldowns.clear()
	if is_instance_valid(target_glint):target_glint.clear_target()
	enemies={}
	allies={}
	gather_orders={}
	active_workstation=""
	world_clock=0
	build_mode=""
	companion_notice=0
	assist_turn=0
	dungeon=ExpeditionInterior.new() if state.region=="interior" else ExpeditionSealTemple.new() if state.region=="seal_temple" else ExpeditionLegionFort.new() if state.region=="legion_fort" else ExpeditionUnderworld.new() if state.region=="underworld" else ExpeditionSkyrealm.new() if state.region=="skyrealm" else ExpeditionUndersea.new() if state.region=="undersea" else ExpeditionMoonwood.new() if state.region=="moonwood" else ExpeditionObsidian.new() if state.region=="obsidian" else ExpeditionHighlands.new() if state.region=="highlands" else ExpeditionWilds.new() if state.region=="wilds" else ExpeditionFrontier.new() if state.region=="frontier" else ExpeditionCrypt.new() if state.region=="crypt" else ExpeditionDungeon.new()
	add_child(dungeon)
	dungeon.show_markers=full_hints
	if state.region=="interior":
		(dungeon as ExpeditionInterior).configure(state.interior_kind)
	dungeon.build()
	ExpeditionEasternWorldStyle.decorate(dungeon,state.region)
	story_models=ExpeditionStories.spawn(dungeon,state)
	spawn_realm_gate()
	spawn_raid_portal()
	spawn_interior_doors()
	if is_instance_valid(graphics_budget):graphics_budget.bind_world(dungeon)
	player=ExpeditionPlayer.new()
	add_child(player)
	player.build(state.race_id,state.class_id)
	var spawn_cell:=arrival_override if arrival_override.x>=0 else ExpeditionFrontier.CITY_CENTER if from_crypt and state.region=="frontier" else Vector2i(57,19) if from_highlands and state.region=="wilds" else arrival_cell()
	var spawn_pos:=ExpeditionDungeon.cell_position(spawn_cell)
	player.position=spawn_pos+Vector3(0,dungeon.ground_height(spawn_pos)+0.90,0)
	player.rotation.y=0 if state.region=="interior" else -PI/2
	player.mobile=mobile
	player.set_touch_sensitivity(hud.touch_sensitivity)
	player.max_stamina=state.stamina_limit()
	player.stamina=player.max_stamina
	player.sprint_bonus=state.sprint_modifier()
	last_level=state.level
	swing_wait=0.0
	field_guard_time=0.0
	player.action_pressed.connect(action)
	player.set_visual_weapon(state.weapon_visual(),state.weapon,ExpeditionMagic.active(state))
	player.set_realm_wings(state.accessory=="sky_wings")
	for id in ([] if state.is_field_region() or state.region=="interior" else (["golem"] if state.won else []) if state.region=="frontier" else ExpeditionCrypt.MOB_CELLS.keys() if state.region=="crypt" else ExpeditionObsidian.MOB_CELLS.keys() if state.region=="obsidian" else ExpeditionDungeon.ENEMY_CELLS.keys()):
		if int(state.enemy_hp[id])>0:
			var enemy:=ExpeditionEnemy.new()
			dungeon.add_child(enemy)
			enemy.setup(id,dungeon,ExpeditionFrontier.BOSS_CELL if id=="golem" else ExpeditionCrypt.MOB_CELLS[id] if state.region=="crypt" else ExpeditionObsidian.MOB_CELLS[id] if state.region=="obsidian" else Vector2i(-1,-1))
			enemies[id]=enemy
	if state.region=="interior":
		pass
	elif ExpeditionRaidRoutes.RAIDS.has(state.region):
		raid_hazard_time=0.;raid_attacks=0;raid_hazard_center=Vector3.ZERO
		sync_raid(false)
		if state.region=="legion_fort" and not state.legion_run.pending.is_empty():raid_hazard_time=2.2
	elif ExpeditionRealms.REALMS.has(state.region):
		var area:=dungeon as ExpeditionWilds
		for mob in area.field_mobs.duplicate():
			if not state.valid_field_kind(mob.kind):
				area.field_mobs.erase(mob)
				area.remove_child(mob);mob.queue_free()
		area.apply_daylight(state.world_minutes)
	elif state.region=="highlands":
		(dungeon as ExpeditionHighlands).sync_highlands(state)
		(dungeon as ExpeditionHighlands).sync_resources(state)
		(dungeon as ExpeditionHighlands).apply_daylight(state.world_minutes)
	elif state.region=="wilds":
		(dungeon as ExpeditionWilds).sync_construction(state)
		(dungeon as ExpeditionWilds).sync_settlers(state)
		(dungeon as ExpeditionWilds).sync_resources(state)
		(dungeon as ExpeditionWilds).apply_daylight(state.world_minutes)
	elif state.region=="frontier":
		(dungeon as ExpeditionFrontier).sync_world(state)
		(dungeon as ExpeditionFrontier).apply_daylight(state.world_minutes)
		ExpeditionMagic.spawn_altar(dungeon)
	elif state.region=="crypt":
		(dungeon as ExpeditionCrypt).sync_crypt(state)
	elif state.region=="obsidian":
		(dungeon as ExpeditionObsidian).sync_obsidian(state,false)
	elif state.region=="moonwood":
		(dungeon as ExpeditionMoonwood).apply_daylight(state.world_minutes)
	else:
		if state.chest_opened:
			dungeon.animate_chest(false)
		dungeon.herbs_model.visible=state.resource_remaining("herbs")==0
		if state.gate_open():
			dungeon.open_gate(false)
	waystone_models=ExpeditionWaystones.spawn(dungeon,state)
	for role in ["guardian","mystic"]:
		var companion:=ExpeditionCompanion.new()
		dungeon.add_child(companion)
		companion.setup(role,dungeon,player.position+Vector3(-1.3 if role=="guardian" else 1.3,0,1.05))
		companion.visible=state.companions[role]
		allies[role]=companion
	sync_pet()
	if state.region!="interior" and (state.region=="skyrealm" or not ExpeditionRealms.REALMS.has(state.region)):
		var life:=ExpeditionWorldLife.new()
		dungeon.add_child(life)
		life.setup(dungeon,state.region,spawn_cell)
	if state.region in ["wilds","frontier","highlands","moonwood","skyrealm"]:
		var petals:=ExpeditionEasternPetals.new()
		dungeon.add_child(petals);petals.setup(dungeon,player,state.region)
	started=true
	apply_winter()
	background_paused=false
	if is_instance_valid(sfx):
		sfx.set_paused(false)
		sfx.set_ambience(ambience_area(),state.is_night())
	autosave_clock=0.0
	fight_delay=1.5
	panel_id=""
	hud.show_game()
	player.lock_controls(false)
	hud.notify(ExpeditionInteriorRoutes.title(state.interior_origin,state.interior_kind)+". Гуляй по помещению и взаимодействуй с хозяином." if state.region=="interior" else "Храм трёх печатей. Найди три алтаря и реши загадку." if state.region=="seal_temple" else "Крепость расколотого легиона. Начни штурм у колокола; после поражения незаконченная вылазка сбрасывается." if state.region=="legion_fort" else "Подземное царство. Ардрах ждёт в тронном зале; Печать пепла защищает от жара." if state.region=="underworld" else "Жемчужное царство. Жемчужина позволяет дышать под водой. Нерей ждёт у дворца." if state.region=="undersea" else "Небесное царство. Аэлис ждёт за воздушным порталом. Крылья экипированы." if state.region=="skyrealm" else "Лунолесье. Староста ждёт в посёлке; опасные звери за его стенами." if state.region=="moonwood" else "Обсидиановый храм. Победи стражей, открой врата и найди реликвию." if state.region=="obsidian" else "Северный перевал. Исса ждёт у лагеря. Пробел — уклонение от замаха." if state.region=="highlands" else "Лесные угодья. Эрвин выдаёт повторяемые задания; Shift — бег, ЛКМ — удар." if state.region=="wilds" else "Речная Гавань. Лиара, кузнец и травница ждут путников. Атлас (M) отмечает выходы." if state.region=="frontier" else "Крипта Забытых. Поговори с архивариусом, найди надписи." if state.region=="crypt" else "Подойди к капитану и поговори: E. Клик по сцене — захват мыши, Esc — курсор.")
	update_target()
	hud.refresh(state,near_target)

func persist_silent()->void:
	if save_enabled and state!=null and state.active_enemy.is_empty():
		ExpeditionSave.save(state)

func visible_between(pos:Vector3)->bool:
	var origin:=player.global_position
	var target:=pos+Vector3(0,0.95,0)
	var query:=PhysicsRayQueryParameters3D.create(origin,target,1,[player.get_rid()])
	# Architectural walls occlude the target; the service's own collider
	# may be the ray's endpoint. Only hits well BEFORE the target block.
	var hit:Dictionary=player.get_world_3d().direct_space_state.intersect_ray(query)
	return hit.is_empty() or origin.distance_to(hit.position)>=origin.distance_to(target)-0.65

func at_story(id:String)->bool:
	if not started or not story_models.has(id) or not waystone_safe():return false
	var entry:Dictionary=story_models[id].entry
	var pos:Vector3=entry.pos
	return Vector2(player.position.x-pos.x,player.position.z-pos.z).length()<=2.35 and absf(player.position.y-pos.y)<2.1 and visible_between(pos)

func draw_story(id:String)->void:
	var event:Dictionary=ExpeditionStories.STORIES[id]
	hud.clear_service("Путевая история · "+event.title)
	hud.add_text(event.text,18)
	if state.travel_stories.has(id):
		var r:Dictionary=state.travel_stories[id]
		var opt:=ExpeditionStories.option(id,r.choice)
		hud.add_text(opt.title+" · "+("Успех" if r.success else "Неудача"),20,Color("#a6c58e") if r.success else Color("#dcaa86"))
		hud.add_text(opt.success if r.success else opt.failure)
		if int(r.roll)>0:hud.add_text("D20 %d + %d / %d"%[r.roll,r.bonus,opt.dc],15)
		hud.add_text("Эта история завершена; решение сохранено в журнале.",14)
		return
	if state.level<int(event.level):hud.add_text("Нужен уровень "+str(event.level),16,Color("#d6bf8c"))
	for opt in event.options:
		var desc:String=opt.desc
		if not opt.check.is_empty():desc+=" · "+ExpeditionStories.CHECK_NAMES[opt.check]+" +"+str(ExpeditionStories.bonus(state,opt.check))+" · сложность "+str(opt.dc)
		if not opt.cost.is_empty():
			var need:PackedStringArray=[]
			for item in opt.cost:need.append(ExpeditionState.ITEMS[item].name+" "+str(state.quantity(item))+"/"+str(opt.cost[item]))
			desc+=" · "+"; ".join(need)
		hud.add_row(opt.title,desc,"Выбрать","story_choice:"+id+":"+opt.id,not at_story(id) or not ExpeditionStories.can_resolve(state,id,opt.id))
	hud.add_text("Одно решение на героя. Можно уйти и вернуться позже. Проверка не перебрасывается после перезагрузки.",14)

func draw_story_journal()->void:
	hud.clear_service("Журнал путевых историй")
	hud.add_text("Завершено %d/%d. Ищи небольшие события за пределами городов."%[state.travel_stories.size(),ExpeditionStories.STORIES.size()],17)
	for id in ExpeditionStories.STORIES:
		var event:Dictionary=ExpeditionStories.STORIES[id]
		var suffix:=" · "+("решено" if state.travel_stories.has(id) else "ур. "+str(event.level))
		hud.add_text(ExpeditionStories.REGION_NAMES[event.region]+" · "+event.title+suffix,18,Color("#e7c98f"))
		if state.travel_stories.has(id):
			var record:Dictionary=state.travel_stories[id]
			var opt:=ExpeditionStories.option(id,record.choice)
			hud.add_text(opt.title+": "+(opt.success if record.success else opt.failure),15)
		else:hud.add_text(event.hint,15)

func at_magic_altar()->bool:
	if not started or state.region!="frontier" or not waystone_safe():return false
	for entry in dungeon.interactables:
		if entry.id=="magic_altar":
			var pos:Vector3=entry.pos
			return Vector2(player.position.x-pos.x,player.position.z-pos.z).length()<=2.35 and absf(player.position.y-pos.y)<2.1 and visible_between(pos)
	return false

func magic_cost_text(materials:Dictionary,price:int)->String:
	var parts:PackedStringArray=[str(price)+" золота"]
	for item in materials:
		parts.append(ExpeditionState.ITEMS[item].name+" "+str(state.quantity(item))+"/"+str(materials[item]))
	return " · ".join(parts)

func rune_hit(mob:ExpeditionWildMob,damage:int)->void:
	var rune:=ExpeditionMagic.active(state)
	if damage<=0 or rune.is_empty():return
	if rune=="frost" and mob.live:mob.slow_timer=maxf(mob.slow_timer,2.0)
	ExpeditionEffects.ward(dungeon,mob.position,Color(ExpeditionMagic.SCHOOLS[rune].color))

func at_waystone(id:String)->bool:
	if not started or not waystone_models.has(id) or not ExpeditionWaystones.permitted(id,state):return false
	var pos:Vector3=waystone_models[id].entry.pos
	return Vector2(player.position.x-pos.x,player.position.z-pos.z).length()<=2.35 and absf(player.position.y-pos.y)<2.1 and visible_between(pos)

func waystone_safe()->bool:
	if not state.active_enemy.is_empty():return false
	if state.is_field_region():
		for mob in (dungeon as ExpeditionWilds).field_mobs:
			if mob.live and (mob.hot or mob.hero_engaged) and mob.position.distance_to(player.position)<15.0:return false
	for npc in dungeon.npcs.values():
		if npc.provoked and npc.node.position.distance_to(player.position)<15.0:return false
	return true

func draw_waystone(id:String)->void:
	hud.clear_service("Путевой камень · "+ExpeditionWaystones.STONES[id].name)
	hud.add_text("Сначала настрой камень лично. Перемещаться можно только между настроенными камнями, вне боя. Подземелья доступны лишь через сюжетные ворота.")
	if not at_waystone(id):
		hud.add_text("Подойди к камню. Для этого направления также должны быть выполнены сюжетные условия.")
		return
	if not waystone_safe():
		hud.add_text("Рядом враги. Сначала выйди из боя.")
		return
	if not state.waystones.has(id):
		hud.add_action("Настроить камень · бесплатно","waystone_attune")
		return
	hud.add_text("Настроено: %d/%d · стоимость пути: %d золота · у тебя %d"%[state.waystones.size(),ExpeditionWaystones.STONES.size(),ExpeditionWaystones.FARE,state.gold])
	for dest in ExpeditionWaystones.STONES:
		if dest==id:continue
		var unlocked:bool=state.waystones.has(dest) and ExpeditionWaystones.permitted(dest,state)
		hud.add_row(ExpeditionWaystones.STONES[dest].name,"Настроен" if unlocked else "Нужно посетить и настроить камень лично","Перенестись" if unlocked else "Не открыт","waystone_go:"+dest,not state.can_waystone_travel(id,dest))

func use_waystone(id:String,destination:String)->void:
	if not at_waystone(id) or not waystone_safe() or not state.can_waystone_travel(id,destination):
		hud.notify("Перенос недоступен. Подойди к настроенному камню вне боя.")
		return
	var old_region:=state.region
	var dest:Dictionary=ExpeditionWaystones.STONES[destination]
	if old_region==dest.region and (not dungeon.grid.is_in_boundsv(dest.arrival) or dungeon.grid.is_point_solid(dest.arrival)):
		hud.notify("Место назначения занято. Путь не оплачен.")
		return
	var animate:bool=DisplayServer.get_name()!="headless" and is_instance_valid(travel_overlay)
	if animate:
		sfx.play("transition")
		player.lock_controls(true)
		if not await travel_overlay.begin(dest.name,ExpeditionWaystones.STONES[id].name):return
	if at_waystone(id) and waystone_safe() and state.waystone_travel(id,destination):
		hud.close_service()
		if old_region==state.region:
			# Preserve live creatures/health and scenery in the same loaded
			# region; moving between its stones is not a map reset.
			var pos:=ExpeditionDungeon.cell_position(dest.arrival)
			player.position=pos+Vector3(0,dungeon.ground_height(pos)+.90,0)
			player.velocity=Vector3.ZERO
			locked_mob=null;locked_enemy=""
			gather_orders.clear()
			update_resources()
			if dungeon is ExpeditionFrontier:dungeon.apply_daylight(state.world_minutes)
			update_target()
			hud.refresh(state,near_target)
		else:
			start(state,false,false,dest.arrival)
		persist_silent()
		hud.notify("Перенос завершён · "+dest.name)
	if animate:
		player.lock_controls(true)
		await travel_overlay.finish()
		player.lock_controls(background_paused or hud.service_open)

func update_target()->void:
	near_target={}
	if is_instance_valid(target_glint):target_glint.clear_target()
	if not started:
		return
	var best:=2.35
	for entry in dungeon.interactables:
		if str(entry.id).begins_with("story:") and state.travel_stories.has(str(entry.id).trim_prefix("story:")):continue
		if entry.id=="chest" and state.chest_opened:
			continue
		if (entry.id=="deep_trap" and (state.deep_trap!=0 or not state.talents.has("trap_sense"))) or (entry.id=="deep_cache" and state.deep_cache):
			continue
		var distance:=Vector2(player.position.x-entry.pos.x,player.position.z-entry.pos.z).length()
		if dungeon.npcs.has(entry.id) and dungeon.npcs[entry.id].provoked:
			continue
		if distance<best and visible_between(entry.pos):
			best=distance
			near_target=entry.duplicate()
			if not ExpeditionResources.kind(entry.id).is_empty():near_target.title=state.resource_hint(entry.id)
	for id in enemies:
		if int(state.enemy_hp[id])<=0:
			continue
		var e:ExpeditionEnemy=enemies[id]
		var distance:=Vector2(player.position.x-e.position.x,player.position.z-e.position.z).length()
		if distance<best and e.can_see(player.global_position):
			best=distance
			near_target={"id":"enemy:"+id,"title":"Вступить в бой · "+ExpeditionState.ENEMIES[id].name,"pos":e.position}
	if not near_target.is_empty() and is_instance_valid(target_glint) and not hud.service_open and state.active_enemy.is_empty():
		target_glint.show_target(near_target,dungeon.ground_height(near_target.pos))

func aimed(pos:Vector3,reach:float)->bool:
	var origin:=player.camera.global_position
	var to:=pos+Vector3(0,0.9,0)-origin
	var flat:=Vector2(to.x,to.z)
	var forward:Vector3=-player.camera.global_transform.basis.z
	var planar:=Vector2(forward.x,forward.z)
	if flat.length()>reach or flat.length()<0.05 or planar.length()<0.01:
		return false
	return flat.normalized().dot(planar.normalized())>=0.60 and visible_between(pos)

func bow_clear(target:CollisionObject3D)->bool:
	if not is_instance_valid(target):return false
	var origin:=player.camera.global_position
	var end:=target.global_position
	var query:=PhysicsRayQueryParameters3D.create(origin,end,1|4,[player.get_rid()])
	var hit:=player.get_world_3d().direct_space_state.intersect_ray(query)
	# A nearer creature or any solid scenery blocks the shot. A hit on the
	# selected target itself is valid; no collision or wall bypass.
	return hit.is_empty() or hit.collider==target

func bow_targetable(target:CollisionObject3D,reach:float,locked:bool=false)->bool:
	if not is_instance_valid(target) or player.global_position.distance_to(target.global_position)>reach:return false
	var direction:=target.global_position-player.camera.global_position
	if direction.length()<.05:return false
	return (locked or direction.normalized().dot(-player.camera.global_transform.basis.z)>=.80) and bow_clear(target)

func bow_effect(point:Vector3,damage:int=-1,skill:bool=false,critical:bool=false)->void:
	var origin:=player.camera.global_position-player.camera.global_transform.basis.z*.45
	ExpeditionEffects.arrow(dungeon,origin,point,damage,skill,critical)

func free_bow_swing(skill:bool)->void:
	if fight_delay>0:return
	var reach:=state.bow_reach(skill)
	var closest:=reach+.01
	var target:ExpeditionWildMob=null
	var classic:String=""
	if state.is_field_region():
		for mob in (dungeon as ExpeditionWilds).field_mobs:
			if not mob.live or not bow_targetable(mob,reach,mob==locked_mob):continue
			if mob==locked_mob:
				target=mob
				break
			var distance:=player.global_position.distance_to(mob.global_position)
			if distance<closest:
				closest=distance
				target=mob
	else:
		for id in enemies:
			var mob:ExpeditionEnemy=enemies[id]
			if int(state.enemy_hp[id])<=0 or not bow_targetable(mob,reach,id==locked_enemy):continue
			if id==locked_enemy:
				classic=id
				break
			var distance:=player.global_position.distance_to(mob.global_position)
			if distance<closest:
				closest=distance
				classic=id
	if not classic.is_empty():
		begin_fight(classic)
		if state.active_enemy==classic:
			fight_delay=0
			combat_action("skill" if skill else "attack")
		return
	swing_wait=.95 if skill else .74
	player.strike(skill)
	sfx.play("swing")
	if not is_instance_valid(target):
		var origin:=player.camera.global_position
		var finish:=origin-player.camera.global_transform.basis.z*reach
		var ray:=PhysicsRayQueryParameters3D.create(origin,finish,1|4,[player.get_rid()])
		var hit:=player.get_world_3d().direct_space_state.intersect_ray(ray)
		bow_effect(hit.position if not hit.is_empty() else finish)
		hud.notify("Нет видимой цели в радиусе %.1f м. Наведи прицел или выбери цель."%reach)
		return
	var distance:=player.global_position.distance_to(target.global_position)
	var roll:=rng.randi_range(1,20)
	var damage:=state.field_damage(target.kind,skill,roll,distance)
	var point:=target.global_position
	target.hero_engaged=true
	var killed:=target.hit(damage)
	rune_hit(target,damage)
	if skill and damage>0 and state.class_id=="ranger":target.slow_timer=maxf(target.slow_timer,1.8)
	bow_effect(point,damage,skill,damage>0 and roll==20)
	if killed and record_field_kill(target.kind):
		hud.notify(raid_kill_message(target.kind))
	else:hud.notify("%s · %.1f м · %d урона"%[ExpeditionState.FIELD_MOBS[target.kind].name,distance,damage])
	persist_silent()

func free_swing(skill:bool=false)->void:
	if hud.service_open or swing_wait>0 or not started:
		return
	if build_mode!="" and not skill:
		place_blueprint()
		return
	if skill and ((not state.is_field_region() and not state.has_bow()) or state.mp<int(ExpeditionState.CLASSES[state.class_id].cost)):
		return
	if state.has_bow():
		free_bow_swing(skill)
		return
	swing_wait=0.48 if not skill else 0.76
	player.strike(skill)
	sfx.play("swing")
	var reach:float=6.0 if skill and state.talents.has("field_mage") else 3.8 if skill else 2.45
	var closest:float=reach+1
	var target:Variant=null
	var target_type:String=""
	if state.is_field_region():
		var area:=dungeon as ExpeditionWilds
		for key in area.structures:
			var rec:Dictionary=area.structures[key]
			var p:Vector3=rec.node.position
			var distance:=Vector2(p.x-player.position.x,p.z-player.position.z).length()
			if distance<closest+1.0 and structure_aimed(rec,reach):
				closest=distance
				target=key
				target_type="structure"
		for mob in area.field_mobs:
			var p:=mob.position-Vector3(0,0.4,0)
			var dist:=player.position.distance_to(mob.position)
			var locked:=is_instance_valid(locked_mob) and locked_mob==mob and dist<=reach and mob.can_see(player.position)
			if mob.live and dist<closest and (locked or aimed(p,reach)):
				closest=dist
				target=mob
				target_type="wild"
	for id in enemies:
		var mob:ExpeditionEnemy=enemies[id]
		var p:=mob.position-Vector3(0,0.6,0)
		var dist:=player.position.distance_to(mob.position)
		if int(state.enemy_hp[id])>0 and dist<closest and aimed(p,reach):
			closest=dist
			target=id
			target_type="classic"
	for id in dungeon.npcs:
		var npc:Dictionary=dungeon.npcs[id]
		var dist:=player.position.distance_to(npc.entry.pos)
		if dist<closest and aimed(npc.entry.pos,reach):
			closest=dist
			target=id
			target_type="npc"
	if state.is_field_region() and is_instance_valid(locked_mob) and locked_mob.live and player.position.distance_to(locked_mob.position)<=reach and locked_mob.can_see(player.position):
		target=locked_mob;target_type="wild"
	match target_type:
		"wild":
			var mob:ExpeditionWildMob=target
			var roll:=rng.randi_range(1,20)
			var damage:=state.field_damage(mob.kind,skill,roll)
			mob.hero_engaged=true
			var killed:=mob.hit(damage)
			rune_hit(mob,damage)
			ExpeditionEffects.impact(dungeon,mob.position,damage,skill,damage>0 and roll==20)
			if damage>0 and not skill:ExpeditionEffects.slash(dungeon,mob.position,player.global_position,damage)
			if skill:
				ExpeditionEffects.projectile(dungeon,player.camera.global_position-player.camera.global_transform.basis.z*.45,mob.position)
			sfx.play("hit")
			if killed and record_field_kill(mob.kind):
				hud.notify(raid_kill_message(mob.kind))
				persist_silent()
			else:
				hud.notify("%s · %d урона"%[ExpeditionState.FIELD_MOBS[mob.kind].name,damage])
		"structure":
			var area:=dungeon as ExpeditionWilds
			if area.structures.has(str(target)):
				var rec:Dictionary=area.structures[str(target)]
				var tool:=ExpeditionResources.natural_tool(rec.kind) if rec.natural else ""
				if tool!="" and state.quantity(tool)>0:player.gather_swing(tool)
			var text:=area.strike_structure(str(target),int(state.stats().atk),state)
			hud.notify(text)
			sfx.play("hit")
			persist_silent()
		"classic":
			begin_fight(str(target))
			if not state.active_enemy.is_empty():
				fight_delay=0
				combat_action("attack")
		"npc":
			var npc:Dictionary=dungeon.npcs[str(target)]
			if not npc.provoked:
				npc.provoked=true
				npc.label.text=npc.title+" · защищается"
				npc.label.modulate=Color("#ef9479")
			npc.timer=10.0
			npc.cooldown=0.25
			hud.notify("Ты напал на персонажа. Он защищается! Оставь его в покое.")
		_:
			if skill:
				state.mp=maxi(0,state.mp-int(ExpeditionState.CLASSES[state.class_id].cost))

func structure_aimed(rec:Dictionary,reach:float)->bool:
	var n:Node3D=rec.node
	var origin:=player.camera.global_position
	var target:=n.global_position+Vector3(0,0.65,0)
	var direction:=target-origin
	var horizontal:=Vector2(direction.x,direction.z)
	var front:Vector3=-player.camera.global_transform.basis.z
	var facing:=Vector2(front.x,front.z)
	if horizontal.length()>reach+0.9 or horizontal.length()<0.05 or facing.length()<0.01 or horizontal.normalized().dot(facing.normalized())<0.58:
		return false
	var hit:Dictionary=player.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(origin,target,1,[player.get_rid()]))
	if hit.is_empty():
		return true
	var collider:Node=hit.collider
	return collider==n or n.is_ancestor_of(collider)

func build_cursor()->Vector2i:
	var direction:Vector3=-player.global_transform.basis.z
	return ExpeditionDungeon.world_cell(player.position+direction*4.5)

func place_blueprint()->void:
	if state.region!="wilds" or build_mode=="":
		return
	var area:=dungeon as ExpeditionWilds
	var c:=build_cursor()
	if not area.legal_location(c,state,build_mode,player.position) or not state.construct(build_mode,c):
		hud.notify("Нельзя построить здесь: нужен свободный участок, ресурсы и безопасная дистанция.")
		return
	area.spawn_building(build_mode,c)
	hud.notify("Построено: "+str(ExpeditionBuildRules.BLUEPRINTS[build_mode].name))
	persist_silent()
	sfx.play("loot")

func cancel_build()->void:
	build_mode=""
	if dungeon is ExpeditionWilds:
		(dungeon as ExpeditionWilds).hide_preview()
	hud.notify("Строительство завершено.")

func gather_kind_tool(kind:String)->String:
	if ExpeditionResources.KINDS.has(kind):return str(ExpeditionResources.KINDS[kind].tool)
	return ExpeditionResources.natural_tool(kind)

func gather_kinds_in_region()->Array[String]:
	var kinds:Array[String]=[]
	if state.region=="wilds":
		kinds.append_array(["tree","rock","crate"])
	for entry in dungeon.interactables:
		var kind:=ExpeditionResources.kind(str(entry.id))
		if kind!="" and ExpeditionResources.region(str(entry.id))==state.region and kind not in kinds:
			kinds.append(kind)
	return kinds

func ally_gather_clear(ally:ExpeditionCompanion,pos:Vector3)->bool:
	var origin:=ally.global_position
	var endpoint:=pos+Vector3(0,.45,0)
	var hit:=ally.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(origin,endpoint,1,[ally.get_rid()]))
	return hit.is_empty() or origin.distance_to(hit.position)>=origin.distance_to(endpoint)-1.4

func ally_route_reachable(ally:ExpeditionCompanion,pos:Vector3)->bool:
	# The grid cell may be solid due to a small trunk, but an ally standing
	# at its edge is already within legitimate hand/tool interaction range.
	var planar:=Vector2(ally.position.x-pos.x,ally.position.z-pos.z).length()
	if planar<=2.8 and ally_gather_clear(ally,pos):return true
	var current:=ally.navigation_cell()
	var goal:=ExpeditionDungeon.world_cell(pos)
	if not dungeon.grid.is_in_boundsv(current) or not dungeon.grid.is_in_boundsv(goal):return false
	var path:=dungeon.grid.get_id_path(current,goal,true)
	return not path.is_empty() and path[path.size()-1].distance_to(goal)<=1.5

func assign_gather(role:String,kind:String)->bool:
	if not allies.has(role) or not state.ally_active(role) or int(state.ally_focus[role])<state.ally_cost(role,"gather") or kind not in gather_kinds_in_region():
		return false
	var tool:=gather_kind_tool(kind)
	if tool!="" and state.quantity(tool)==0:return false
	var ally:ExpeditionCompanion=allies[role]
	var best:float=19.0
	var selected:String=""
	if ExpeditionResources.KINDS.has(kind):
		for entry in dungeon.interactables:
			var id:=str(entry.id)
			if ExpeditionResources.kind(id)!=kind or ExpeditionResources.region(id)!=state.region or state.resource_remaining(id)>0:continue
			var def:Dictionary=ExpeditionResources.KINDS[kind]
			if state.quantity(def.item)+int(def.count)>99:continue
			var distance:=player.position.distance_to(entry.pos)
			var key:="node:"+id
			if distance<best and key not in gather_orders.values() and ally_route_reachable(ally,entry.pos):
				selected=key
				best=distance
	elif state.region=="wilds":
		var area:=dungeon as ExpeditionWilds
		for key in area.structures:
			var rec:Dictionary=area.structures[key]
			if not rec.natural or rec.kind!=kind:continue
			var distance:=player.position.distance_to(rec.node.position)
			if distance<best and key not in gather_orders.values() and ally_route_reachable(ally,rec.node.position):
				selected=key
				best=distance
	if selected=="":return false
	gather_orders[role]=selected
	return true

func execute_gather(role:String,ally:ExpeditionCompanion,delta:float)->bool:
	if not gather_orders.has(role):return false
	var key:String=gather_orders[role]
	if not state.ally_active(role) or int(state.ally_focus[role])<state.ally_cost(role,"gather"):
		gather_orders.erase(role)
		return false
	var pos:Vector3
	var rec:Dictionary={}
	var resource_node:=key.begins_with("node:")
	var id:=key.trim_prefix("node:")
	if resource_node:
		if state.resource_remaining(id)>0 or ExpeditionResources.region(id)!=state.region:
			gather_orders.erase(role)
			return false
		for entry in dungeon.interactables:
			if str(entry.id)==id:
				rec=entry
				break
		if rec.is_empty():
			gather_orders.erase(role)
			return false
		pos=rec.pos
	else:
		if state.region!="wilds" or not (dungeon as ExpeditionWilds).structures.has(key):
			gather_orders.erase(role)
			return false
		rec=(dungeon as ExpeditionWilds).structures[key]
		pos=rec.node.position
	if player.position.distance_to(pos)>24:
		gather_orders.erase(role)
		hud.notify("Спутник вернулся: ресурс слишком далеко.")
		return false
	ally.visible=true
	ally.phase+=delta
	ally.action_clock=maxf(0,ally.action_clock-delta)
	ally.label.text=ExpeditionCompanion.NAMES[role]+" · добывает ресурсы"
	var planar:=Vector2(ally.position.x-pos.x,ally.position.z-pos.z).length()
	var reach:=1.65 if resource_node else 2.8
	if planar>reach:
		ally.move_toward_point(delta,pos,3.8)
		return true
	# Approaching through a wall is not sufficient; the end of the hit ray
	# may be the target's own solid body, but not a remote obstruction.
	if not ally_gather_clear(ally,pos):
		gather_orders.erase(role)
		hud.notify("Спутник не может добраться до ресурса.")
		return false
	ally.velocity=Vector3.ZERO
	if ally.action_clock<=0:
		ally.action_clock=1.0
		ally.animate("gather")
		if resource_node:
			if state.ally_gather_resource(role,id):
				update_resources()
				hud.notify(ExpeditionCompanion.NAMES[role]+" принёс "+str(ExpeditionState.ITEMS[ExpeditionResources.KINDS[ExpeditionResources.kind(id)].item].name))
				persist_silent()
			else:
				hud.notify("Добыча отменена: нужен инструмент или место в рюкзаке.")
			gather_orders.erase(role)
		else:
			rec.hp=maxi(0,int(rec.hp)-12-3*state.ally_skill(role,"gathering"))
			if rec.hp==0:
				if state.gather_by_ally(role,rec.cell):
					(dungeon as ExpeditionWilds).remove_structure(key)
					hud.notify(ExpeditionCompanion.NAMES[role]+" принёс материал · в рюкзаке")
					persist_silent()
				else:
					rec.hp=1
					hud.notify("Добыча отменена: недостаточно места, инструмента или сил.")
				gather_orders.erase(role)
	return true

func ally_decision(role:String,has_threat:bool,danger:bool=false)->String:
	var mode:=state.ally_mode(role)
	var hp_ratio:=float(state.hp)/float(state.stats().hp)
	if mode in ["avoid","wait","reserve"]:return "follow"
	if mode=="heal":return "heal" if hp_ratio<0.92 else "follow"
	if mode=="guard":return "guard" if has_threat else "follow"
	if mode=="attack":return "attack" if has_threat else "follow"
	# Explicit priorities always respond to real danger and wounds. The
	# trained neural policy remains a fallback, not an excuse for inactivity.
	if role=="mystic" and hp_ratio<0.82:return "heal"
	if role=="guardian" and has_threat and danger and not state.companion_guard:return "guard"
	if has_threat:
		var model:=ExpeditionCompanion.infer(role,[hp_ratio,0.6,0.2,float(state.ally_focus[role])/50.0,1.0,1.0 if danger else .25,1.0])
		if model=="guard" and role=="guardian" and not state.companion_guard:return "guard"
		if model=="heal" and role=="mystic" and hp_ratio<0.92:return "heal"
	return "attack" if has_threat else "follow"

func update_companions(delta:float,paused:bool)->void:
	var target:ExpeditionWildMob=null
	var best:float=10.0
	if state.is_field_region():
		for mob in (dungeon as ExpeditionWilds).field_mobs:
			var distance:=player.position.distance_to(mob.position)
			# Defend against genuinely hostile creatures, even if the hero
			# has not struck first. Neutral animals are never selected.
			if mob.live and mob.hot and distance<best:
				best=distance
				target=mob
	if target==null and state.active_enemy.is_empty():state.companion_guard=false
	companion_notice=maxf(0,companion_notice-delta)
	for role in allies:
		var ally:ExpeditionCompanion=allies[role]
		var mode:=state.ally_mode(role)
		if state.ally_owned(role) and mode=="wait" and state.region=="frontier":
			var camp:=ExpeditionDungeon.cell_position(Vector2i(3,11))
			ally.wait_at(camp+Vector3(1.0 if role=="guardian" else -1.0,.86,1.1))
			continue
		if not paused and target==null and execute_gather(role,ally,delta):
			continue
		var decision:=ally_decision(role,target!=null,target!=null and target.windup>=0)
		var chase:ExpeditionWildMob=target if decision=="attack" else null
		ally.update_motion(delta,player,state.ally_active(role),paused,chase,mode)
		if paused or not state.ally_active(role) or ally.action_clock>0 or ally.position.distance_to(player.position)>9:
			continue
		var distance:=ally.position.distance_to(target.position) if target!=null else INF
		var reach:=3.1 if role=="guardian" else 5.2
		if decision=="attack" and target!=null and distance<reach and ally.sees(target.global_position):
			# A story boss still needs the hero's finishing blow.
			var amount:=state.ally_damage(role,true)
			if target.kind=="troll":amount=mini(amount,target.health-1)
			if amount>0 and state.ally_action(role,"attack"):
				ally.action_clock=1.6
				ally.animate("attack")
				if role=="mystic":ExpeditionEffects.projectile(dungeon,ally.position,target.position,true)
				if target.hit(amount) and record_field_kill(target.kind):
					hud.notify(ExpeditionCompanion.NAMES[role]+" завершил бой · "+raid_kill_message(target.kind))
					persist_silent()
		elif decision=="heal" and ally.sees(player.position) and state.ally_action(role,"heal"):
			ally.action_clock=3.0
			ally.animate("heal")
			hud.notify("Эйра исцеляет · до +%d HP"%state.ally_healing(role))
			persist_silent()
		elif decision=="guard" and state.ally_action(role,"guard"):
			ally.action_clock=3.0
			ally.animate("guard")
			hud.notify("Рунар прикрывает тебя")
		else:
			ally.action_clock=0.6
	hud.update_party(state)

func companion_turn()->void:
	if state.active_enemy=="":return
	assist_turn+=1
	for role in allies:
		var ally:ExpeditionCompanion=allies[role]
		if not state.ally_active(role) or ally.position.distance_to(player.position)>6:continue
		var decision:=ally_decision(role,true,(state.round_number+1)%3==0)
		# Normal auto aid is once per two hero turns; a precise command or
		# critical wound is acted upon immediately, subject to focus costs.
		var urgent:=decision=="heal" and float(state.hp)/float(state.stats().hp)<0.5
		if assist_turn%2!=0 and not urgent and state.ally_mode(role)=="follow":continue
		if decision in ["attack","guard","heal"] and state.ally_action(role,decision):
			ally.animate(decision)
			hud.notify(ExpeditionCompanion.NAMES[role]+" · "+ally.last_decision)


func npc_routine(id:String,npc:Dictionary,delta:float)->void:
	var n:Node3D=npc.node
	var phase:float=float(npc.get("routine_time",0.0))+delta
	npc.routine_time=phase
	var daylight:bool=not state.is_night()
	var work:bool=daylight and id in ExpeditionCrafting.ROLES
	var drift:Vector3=npc.get("drift",Vector3.ZERO)
	if work:
		n.rotation.y=PI
		n.position=n.position.move_toward(npc.home,delta*1.1)
		MeshFactory.walk_pose(npc.parts,phase*1.1,0.0)
		var cycle:=phase*4.4
		MeshFactory.joint(npc.parts,"right_arm",-0.6-0.8*maxf(0.0,sin(cycle)) if id=="smith" else -0.75+0.2*sin(cycle))
		MeshFactory.joint(npc.parts,"left_arm",-0.48+0.09*cos(cycle))
		MeshFactory.joint(npc.parts,"head",0.07+0.08*sin(cycle),Vector3.RIGHT)
		npc.label.text=npc.title+" · "+state.npc_sim.activity_caption(id)
	else:
		var step:=sin(phase*0.68+float(n.get_index())*.47)
		var requested:Vector3=npc.home+drift*step if daylight else npc.home
		requested.y=dungeon.ground_height(requested)
		# Walking is constrained to passable grid cells and never crosses
		# the player in close quarters. Idle roles remain at their work/home.
		var cell:=ExpeditionDungeon.world_cell(requested)
		if dungeon.grid.region.has_point(cell) and not dungeon.grid.is_point_solid(cell) and player.position.distance_to(requested)>1.05:
			var old:=n.position
			n.position=n.position.move_toward(requested,delta*.9)
			var moved:=n.position-old
			var flat:=Vector2(moved.x,moved.z)
			if flat.length()>0.004:
				n.rotation.y=atan2(-flat.x,-flat.y)
			MeshFactory.walk_pose(npc.parts,phase*6.4,0.38 if flat.length()>0.004 else 0.0)
		else:
			MeshFactory.walk_pose(npc.parts,phase*1.1,0.0)
		MeshFactory.joint(npc.parts,"head",sin(phase*.75)*.14,Vector3.UP)
		npc.label.text=npc.title+(" · отдыхает" if not daylight and id in ExpeditionCrafting.ROLES else "")
	npc.entry.pos=n.position

func update_npcs(delta:float,paused:bool)->void:
	if paused:
		return
	for id in dungeon.npcs:
		var npc:Dictionary=dungeon.npcs[id]
		if not npc.provoked:
			npc_routine(id,npc,delta)
			continue
		npc.timer=maxf(0,float(npc.timer)-delta)
		npc.cooldown=maxf(0,float(npc.cooldown)-delta)
		var n:Node3D=npc.node
		var to:=player.position-n.position
		to.y=0
		if npc.timer<=0 or to.length()>8 or state.hp<=1:
			npc.provoked=false
			npc.label.text=npc.title
			npc.label.modulate=Color("#f3d9a6")
			n.position=npc.home
			npc.entry.pos=n.position
			MeshFactory.walk_pose(npc.parts,0,0)
			continue
		if to.length()>0.05:
			n.look_at(n.position+to,Vector3.UP)
		# NPCs stay in their safe home cell and retaliate in melee, so
		# merchants and quest-givers cannot be permanently killed or moved.
		if to.length()<2.3 and npc.cooldown<=0 and visible_between(n.position):
			npc.cooldown=1.1
			if player.is_evading():
				hud.notify("Уворот от ответного удара.")
				continue
			var damage:=maxi(1,10-int(state.stats().def))
			if field_guard_time>0:
				damage=maxi(1,ceili(damage*0.33))
			state.hp=maxi(1,state.hp-damage)
			MeshFactory.joint(npc.parts,"right_arm",-1.3)
			var rig:Dictionary=npc.parts
			n.create_tween().tween_method(func(angle:float):MeshFactory.joint(rig,"right_arm",angle),-1.3,0.55,0.32)
			hud.notify("Ответный удар "+str(npc.title)+" · −"+str(damage)+" HP")
			sfx.play("hit")
			persist_silent()

func field_defeat()->void:
	state.gold-=floori(state.gold*0.15)
	state.restore()
	if state.region=="seal_temple":
		raid_hazard_time=0.;raid_attacks=0;dungeon.clear_telegraph()
	if state.region=="legion_fort" and not state.legion_run.finished():
		state.legion_run.reset()
		start(state)
		hud.notify("Штурм сорван. Ты вернулся к входу; прогресс незаконченной вылазки сброшен.")
		persist_silent();return
	var safe:=ExpeditionDungeon.cell_position(arrival_cell())
	player.position=safe+Vector3(0,dungeon.ground_height(safe)+0.90,0)
	player.velocity=Vector3.ZERO
	hud.notify("Ты очнулся у лагеря. Потеряно 15% золота.")
	for mob in (dungeon as ExpeditionWilds).field_mobs:
		mob.hot=false
		mob.timer=0
	persist_silent()

func update_field(delta:float,paused:bool)->void:
	var area:=dungeon as ExpeditionWilds
	if not paused and state.is_night() and not night_spawned and state.region in ["wilds","moonwood"]:
		night_spawned=true
		var placements:Dictionary={"moss_warden":[Vector2i(23,8),Vector2i(48,31)]} if state.region=="wilds" else {"midnight_beast":[Vector2i(23,5),Vector2i(30,21)]}
		for kind in placements:
			for cell in placements[kind]:
				if not area.grid.is_in_boundsv(cell) or area.grid.is_point_solid(cell):continue
				var mob:=ExpeditionWildMob.new()
				area.add_child(mob);mob.setup(kind,cell,area)
				if mob.position.distance_to(player.position)<7:
					mob.live=false;mob.night_hidden=true;mob.respawn=0;mob.hide();mob.collision_layer=0;mob.collision_mask=0
				area.field_mobs.append(mob)
	var sites:Dictionary={} if ExpeditionRealms.REALMS.has(state.region) or ExpeditionRaidRoutes.RAIDS.has(state.region) else ExpeditionMoonwood.MOON_SITES if state.region=="moonwood" else ExpeditionHighlands.HIGH_SITES if state.region=="highlands" else ExpeditionWilds.DISCOVERY_CELLS
	for id in sites:
		var p:=ExpeditionDungeon.cell_position(sites[id])
		p.y=dungeon.ground_height(p)
		if not paused and player.position.distance_to(p)<4.0:
			var discovered:bool=state.visit_moon(id) if state.region=="moonwood" else state.visit_highland(id) if state.region=="highlands" else state.discover_field(id)
			if discovered:
				hud.notify("Открыта локация: "+str(ExpeditionState.MOON_LOCATIONS[id] if state.region=="moonwood" else ExpeditionState.HIGHLAND_LOCATIONS[id] if state.region=="highlands" else ExpeditionState.LOCATIONS[id])+" · опыт получен")
				persist_silent()
	for mob in area.field_mobs:
		if mob.update_motion(delta,player,paused,state.is_night() and not ExpeditionRaidRoutes.RAIDS.has(state.region)):
			if ExpeditionRaidRoutes.boss(mob.kind):raid_boss_response(mob)
			if player.is_evading():
				hud.notify("Уворот! Атака не попала.")
				ExpeditionEffects.impact(dungeon,player.position,0,true)
				continue
			if mob.visual_kind=="wisp":
				ExpeditionEffects.projectile(dungeon,mob.position,player.position,true)
			var damage:=state.field_incoming(mob.kind)
			if field_guard_time>0:
				damage=maxi(1,ceili(damage*0.33))
			if state.companion_guard:
				damage=ceili(damage*state.ally_guard_factor())
				state.companion_guard=false
			if ExpeditionPetRules.active_id(state.pets)=="ram" and pet_ready(player.position):
				var support:=ExpeditionPetRules.act(state,state.pets,"guard",damage)
				if not support.is_empty():
					damage-=int(support.amount)
					pet_effect(support,player.position)
			if state.region=="legion_fort":damage=state.legion_run.consume_ward(damage)
			state.hp=maxi(0,state.hp-damage)
			hud.hit_feedback(damage,ExpeditionDamageDirection.bearing(player.camera.global_transform,mob.global_position))
			player.impact_recoil()
			hud.notify("%s атакует · −%d HP"%[ExpeditionState.FIELD_MOBS[mob.kind].name,damage])
			ExpeditionEffects.impact(dungeon,player.position,damage,mob.visual_kind=="wisp")
			sfx.play("hurt")
			if mob.visual_kind=="wolf" or mob.kind=="midnight_beast":sfx.play("wolf",.5)
			if state.hp==0:
				field_defeat()
				return
			persist_silent()
	update_raid_hazards(delta,paused)

func update_resources()->void:
	if state.region=="dungeon":
		dungeon.herbs_model.visible=state.resource_remaining("herbs")==0
	elif dungeon is ExpeditionFrontier:
		(dungeon as ExpeditionFrontier).sync_resources(state)
	if state.region!="wilds":return
	var area:=dungeon as ExpeditionWilds
	for key in state.world_destroyed.keys():
		var id:="natural:"+str(key)
		if not state.resource_ready.has(id) or state.resource_remaining(id)>0 or state.buildings.has(key):continue
		var cell:=ExpeditionBuildRules.parse_cell(key)
		var pos:=area.cell_position(cell)
		if Vector2(player.position.x-pos.x,player.position.z-pos.z).length()<3.1:continue
		var occupied:=false
		for ally in allies.values():
			if is_instance_valid(ally) and ally.visible and ally.position.distance_to(pos)<3.1:occupied=true
		for mob in area.field_mobs:
			if is_instance_valid(mob) and mob.position.distance_to(pos)<3.1:occupied=true
		if occupied:continue
		if state.regrow_natural(cell):
			if ExpeditionBuildRules.natural_kind(cell)=="tree":area.broadleaf(cell)
			else:area.boulder(cell)

func select_field_target()->void:
	if hud.service_open or not state.active_enemy.is_empty():return
	if not state.is_field_region():
		if not state.has_bow():return
		var ids:Array[String]=[]
		for id in enemies:
			if int(state.enemy_hp[id])>0 and bow_targetable(enemies[id],state.bow_reach(true),true):ids.append(str(id))
		ids.sort_custom(func(a:String,b:String):return player.global_position.distance_squared_to(enemies[a].global_position)<player.global_position.distance_squared_to(enemies[b].global_position))
		if ids.is_empty():
			locked_enemy=""
			hud.notify("Нет видимых целей для лука.")
			return
		locked_enemy=ids[(ids.find(locked_enemy)+1)%ids.size()]
		hud.notify("Цель · "+str(ExpeditionState.ENEMIES[locked_enemy].name))
		return
	var choices:Array[ExpeditionWildMob]=[]
	for mob in (dungeon as ExpeditionWilds).field_mobs:
		if mob.live and (bow_targetable(mob,state.bow_reach(true),true) if state.has_bow() else player.position.distance_to(mob.position)<12.0 and mob.can_see(player.position)):
			choices.append(mob)
	choices.sort_custom(func(a,b):return player.position.distance_squared_to(a.position)<player.position.distance_squared_to(b.position))
	if choices.is_empty():
		locked_mob=null
		hud.notify("Нет видимых целей поблизости.")
		return
	var index:=choices.find(locked_mob)
	locked_mob=choices[(index+1)%choices.size()]
	hud.notify("Цель · "+str(ExpeditionState.FIELD_MOBS[locked_mob.kind].name))

func field_cast(index:int)->bool:
	if not state.is_field_region() or hud.service_open or not state.active_enemy.is_empty() or index<0 or index>=2:return false
	var ability:Dictionary=state.field_spell(index)
	var key:String=ability.id
	if key=="arrow" and not state.has_bow():
		hud.notify("Для сдерживающей стрелы экипируй лук.")
		return false
	if key=="arrow" and swing_wait>0:return false
	if float(field_cooldowns.get(key,0))>0 or state.mp<int(ability.cost):
		hud.notify("Приём ещё не восстановился или не хватает маны.")
		return false
	var kind:String=ability.kind
	var arrow_skill:=key=="arrow"
	var reach:float=minf(float(ability.range),state.bow_reach(true)) if arrow_skill else float(ability.range)
	var targets:Array[ExpeditionWildMob]=[]
	if kind in ["area","shot","slow"]:
		for mob in (dungeon as ExpeditionWilds).field_mobs:
			if mob.live and arrow_skill:
				if bow_targetable(mob,reach,mob==locked_mob):targets.append(mob)
			elif mob.live and player.position.distance_to(mob.position)<=reach and mob.can_see(player.position):
				if kind=="area" and (mob.hot or mob==locked_mob or aimed(mob.position,float(ability.range))):targets.append(mob)
				elif kind!="area" and (mob==locked_mob or aimed(mob.position,float(ability.range))):targets.append(mob)
		targets.sort_custom(func(a,b):return player.position.distance_squared_to(a.position)<player.position.distance_squared_to(b.position))
		if kind!="area" and is_instance_valid(locked_mob) and locked_mob in targets:targets=[locked_mob]
		elif kind!="area" and targets.size()>1:targets.resize(1)
		elif targets.size()>4:targets.resize(4)
		if targets.is_empty():
			hud.notify("Нет доступной цели для приёма.")
			return false
	if kind=="heal" and state.hp>=state.stats().hp:return false
	state.mp-=int(ability.cost)
	field_cooldowns[key]=float(ability.cd)
	if arrow_skill:swing_wait=.74
	if kind=="guard":
		field_guard_time=maxf(field_guard_time,5.0 if key=="mirror_ward" else 4.0)
		ExpeditionEffects.ward(dungeon,player.position,Color("#d9c18d"))
	elif kind=="heal":
		state.hp=mini(state.stats().hp,state.hp+int(ability.get("heal",34 if key=="moon_font" else 22)))
		ExpeditionEffects.ward(dungeon,player.position,Color("#8acc97"))
	elif kind=="evade":
		player.stamina=minf(player.max_stamina,player.stamina+(45 if key=="star_step" else 35))
		player.dodge_cooldown=0.0
		player.dodge()
	else:
		player.strike(true)
		var total:=0
		for mob in targets:
			var power:float=float(ability.power)*(state.bow_damage_factor(player.global_position.distance_to(mob.global_position)) if arrow_skill else 1.0)
			var roll:=rng.randi_range(1,20)
			var damage:=ExpeditionFieldAbilities.damage(state,mob.kind,power,roll)
			if arrow_skill and damage>0:damage+=state.field_rune_bonus(mob.kind,roll)
			mob.hero_engaged=true
			var dead:=mob.hit(damage)
			if arrow_skill:rune_hit(mob,damage)
			elif damage>0 and ExpeditionMagic.known(key,state.magic_studies):ExpeditionEffects.ward(dungeon,mob.position,Color(ExpeditionMagic.SCHOOLS[ability.school].color))
			total+=damage
			if kind=="slow" and damage>0:mob.slow_timer=maxf(mob.slow_timer,3.8)
			if arrow_skill:bow_effect(mob.global_position,damage,true)
			else:
				ExpeditionEffects.impact(dungeon,mob.position,damage,true)
				if kind!="area":ExpeditionEffects.projectile(dungeon,player.camera.global_position,mob.position,kind=="slow")
			if dead:record_field_kill(mob.kind)
		hud.notify(str(ability.name)+" · "+str(total)+" урона")
		sfx.play("hit")
	if kind in ["guard","heal","evade"]:
		sfx.play("guard" if kind=="guard" else "heal" if kind=="heal" else "magic")
		hud.notify(str(ability.name)+" · "+str(ability.desc))
	persist_silent()
	return true

func sync_pet()->void:
	var id:=ExpeditionPetRules.active_id(state.pets)
	if is_instance_valid(pet_actor) and pet_actor.kind==id:
		pet_actor.rename_pet(state.pets.roster[id].name)
		return
	if is_instance_valid(pet_actor):pet_actor.queue_free()
	pet_actor=null
	if id=="" or not is_instance_valid(dungeon) or not is_instance_valid(player):return
	pet_actor=ExpeditionPetActor.new()
	dungeon.add_child(pet_actor)
	pet_actor.setup(id,dungeon,player.position+Vector3(.8,0,1.2))
	pet_actor.rename_pet(state.pets.roster[id].name)

func pet_ready(point:Vector3)->bool:
	if not is_instance_valid(pet_actor) or not pet_actor.visible or pet_clock>0:return false
	var id:=ExpeditionPetRules.active_id(state.pets)
	return id!="" and pet_actor.position.distance_to(point)<=float(ExpeditionPetRules.PETS[id].reach)+.7 and pet_actor.sees(point)

func pet_effect(result:Dictionary,point:Vector3)->void:
	if result.is_empty() or not is_instance_valid(pet_actor):return
	var id:=ExpeditionPetRules.active_id(state.pets)
	if id=="":return
	pet_clock=float(ExpeditionPetRules.PETS[id].cooldown)
	pet_actor.animate_action(str(result.kind))
	if result.kind=="attack":ExpeditionEffects.impact(dungeon,point,int(result.amount),false)
	else:ExpeditionEffects.ward(dungeon,player.position,Color("#9bcdbb"))

func update_pet(delta:float,paused:bool)->void:
	if not is_instance_valid(pet_actor):return
	var id:=ExpeditionPetRules.active_id(state.pets)
	if id=="":return
	if not state.active_enemy.is_empty() and enemies.has(state.active_enemy):
		var enemy:ExpeditionEnemy=enemies[state.active_enemy]
		pet_actor.update_motion(delta,player,true,hud.service_open,enemy.position)
		return
	var target:ExpeditionWildMob=null
	var best:=9.0
	if state.is_field_region() and not paused:
		for mob in (dungeon as ExpeditionWilds).field_mobs:
			var dist:=player.position.distance_to(mob.position)
			if mob.live and mob.hot and dist<best:
				best=dist;target=mob
	pet_actor.update_motion(delta,player,true,paused,target.position if is_instance_valid(target) else Vector3.INF)
	if paused:return
	if id=="wolf" and is_instance_valid(target) and pet_ready(target.position):
		var result:=ExpeditionPetRules.act(state,state.pets,"attack",target.health)
		if not result.is_empty():
			target.hit(int(result.amount))
			pet_effect(result,target.position)
	elif id=="wisp" and pet_ready(player.position):
		var result:=ExpeditionPetRules.act(state,state.pets,"heal")
		if not result.is_empty():pet_effect(result,player.position)

func find_tameable(id:String="")->ExpeditionWildMob:
	if not state.is_field_region() or not state.active_enemy.is_empty():return null
	var best:=3.0
	var found:ExpeditionWildMob=null
	for mob in (dungeon as ExpeditionWilds).field_mobs:
		if not mob.live or (id!="" and mob.kind!=id):continue
		var distance:=player.position.distance_to(mob.position)
		if distance<best and mob.can_see(player.position) and ExpeditionPetRules.can_tame(state,state.pets,mob.kind,mob.kind,mob.health,int(ExpeditionState.FIELD_MOBS[mob.kind].hp)):
			best=distance;found=mob
	return found

func tame_pet(id:String="")->bool:
	var mob:=find_tameable(id)
	if not is_instance_valid(mob):return false
	if not ExpeditionPetRules.tame(state,state.pets,mob.kind,mob.kind,mob.health,int(ExpeditionState.FIELD_MOBS[mob.kind].hp)):return false
	mob.live=false
	mob.respawn=18.0
	mob.windup=-1
	mob.telegraph.hide()
	mob.collision_layer=0;mob.collision_mask=0;mob.velocity=Vector3.ZERO
	mob.hide()
	sync_pet()
	persist_silent()
	hud.notify("Питомец приручён: "+str(ExpeditionPetRules.PETS[mob.kind].name))
	return true

func ambience_area()->String:
	match state.region:
		"frontier","moonwood","interior":return "town"
		"wilds":return "forest"
		"highlands","skyrealm":return "road"
		"undersea":return "cave"
		"crypt","obsidian","underworld","seal_temple","legion_fort":return "cave"
		_:return "dungeon"

func _process(_delta:float)->void:
	if is_instance_valid(graphics_budget):
		graphics_budget.set_active(started and not background_paused and is_instance_valid(hud) and not hud.service_open and (not is_instance_valid(travel_overlay) or not travel_overlay.active))

var winter_mode:String=ExpeditionSave.read_winter_mode()
var winter_node:Node3D
func apply_winter()->void:
	if not is_instance_valid(dungeon):return
	ExpeditionWinterStyle.clear(dungeon)
	winter_node=ExpeditionWinterStyle.attach(dungeon,state.region,Time.get_date_dict_from_system(),winter_mode,str(dungeon.get_meta("graphics_tier","balanced")))

func show_graphics_settings()->void:
	if (started and not state.active_enemy.is_empty()) or not is_instance_valid(graphics_budget):return
	panel_id="graphics_settings"
	if is_instance_valid(player):player.lock_controls(true)
	hud.clear_service("Графика и FPS")
	hud.add_text(graphics_budget.status_text(),17,Color("#d6c498"))
	hud.add_text("Управляй нагрузкой на видеокарту. Настройки хранятся на этом устройстве и не влияют на сохранения, управление, сетевой режим или игровую физику.",15)
	for key in ["auto","low","balanced","high","ultra"]:
		hud.add_row(ExpeditionGraphicsBudget.NAMES[key],ExpeditionGraphicsBudget.DESCRIPTIONS[key],"Выбрано" if graphics_budget.mode==key else "Выбрать","graphics_mode:"+key,graphics_budget.mode==key)
	hud.add_text("Зимний праздник · города",19,Color("#d6c498"))
	for key in ["auto","on","off"]:
		hud.add_action({"auto":"Авто (15 декабря – 15 января)","on":"Зима всегда","off":"Без зимних украшений"}[key]+(" · Выбрано" if winter_mode==key else ""),"winter_mode:"+key,winter_mode==key)
	hud.add_text("Лимит FPS",19,Color("#d6c498"))
	for fps in ExpeditionGraphicsBudget.CAPS:
		hud.add_action(str(fps)+" FPS"+(" · Выбрано" if graphics_budget.cap==fps else ""),"graphics_cap:"+str(fps),graphics_budget.cap==fps)
	hud.add_text("Авто повышает качество только после нескольких стабильных измерений. Если телефон нагревается или разряжается, выбери экономный режим и 30 FPS.",14)

func _physics_process(delta:float)->void:
	if not started or realm_travel_busy or background_paused or (is_instance_valid(travel_overlay) and travel_overlay.active):
		return
	pet_clock=maxf(0,pet_clock-delta)
	if not hud.service_open:
		for key in field_cooldowns:field_cooldowns[key]=maxf(0,float(field_cooldowns[key])-delta)
	if is_instance_valid(locked_mob) and (not locked_mob.live or player.position.distance_to(locked_mob.position)>16):locked_mob=null
	if not locked_enemy.is_empty() and (not state.has_bow() or not enemies.has(locked_enemy) or int(state.enemy_hp.get(locked_enemy,0))<=0):locked_enemy=""
	if not state.active_enemy.is_empty() and enemies.has(state.active_enemy) and state.has_bow():
		advance_turn_enemy(delta)
	autosave_clock+=delta
	if autosave_clock>=20.0 and state.active_enemy.is_empty():
		autosave_clock=0.0
		persist_silent()
	fight_delay=maxf(0,fight_delay-delta)
	swing_wait=maxf(0,swing_wait-delta)
	field_guard_time=maxf(0,field_guard_time-delta)
	var paused:=hud.service_open or not state.active_enemy.is_empty()
	var surface:="snow" if state.region=="highlands" or is_instance_valid(winter_node) else "grass" if state.is_field_region() else "stone"
	sfx.update_motion(delta,not paused and Vector2(player.velocity.x,player.velocity.z).length()>.35,player.running,surface)
	update_npcs(delta,paused)
	update_companions(delta,paused)
	update_pet(delta,paused)
	if state.region=="wilds":(dungeon as ExpeditionWilds).tick_settlers(delta)
	if not paused:
		world_clock+=delta
		if world_clock>=0.5:
			world_clock-=0.5
			var was_night:=state.is_night()
			state.advance_world(1)
			if was_night!=state.is_night():
				sfx.set_ambience(ambience_area(),state.is_night())
			update_resources()
			if dungeon is ExpeditionFrontier:
				(dungeon as ExpeditionFrontier).apply_daylight(state.world_minutes)
			if state.world_minutes%30==0:persist_silent()
	if state.is_field_region():
		if build_mode!="" and not paused:
			var area:=dungeon as ExpeditionWilds
			var c:=build_cursor()
			area.show_preview(c,area.legal_location(c,state,build_mode,player.position))
		update_field(delta,paused)
	if state.level>last_level:
		last_level=state.level
		hud.notify("УРОВЕНЬ "+str(state.level)+"! Получено очко развития · K")
		sfx.play("level")
	hud.update_stamina(player.stamina,player.max_stamina,player.running)
	if state.region=="crypt" and not paused and state.deep_trap==0:
		var trap:=ExpeditionDungeon.cell_position(ExpeditionCrypt.PRESSURE)
		if Vector2(player.position.x-trap.x,player.position.z-trap.z).length()<0.72 and state.trigger_trap():
			(dungeon as ExpeditionCrypt).sync_crypt(state)
			hud.notify("Нажимная ловушка сработала. −14 HP.")
			sfx.play("hit")
			persist_silent()
	for id in enemies:
		if state.enemy_hp[id]<=0:
			continue
		var e:ExpeditionEnemy=enemies[id]
		if e.update_motion(delta,player,paused) and not paused and fight_delay<=0:
			begin_fight(id)
			break
	update_clock+=delta
	if update_clock>=0.15:
		update_clock=0
		if not paused:
			update_target()
		hud.refresh(state,near_target)
		hud.sync_minimap(dungeon.grid,ExpeditionDungeon.world_cell(player.position),player.rotation.y, {"dungeon":"Катакомбы","frontier":"Речная Гавань","wilds":"Лесные угодья","crypt":"Крипта","highlands":"Северный перевал","moonwood":"Лунолесье","obsidian":"Храм обсидиана","skyrealm":"Небесное царство","undersea":"Подводное царство","underworld":"Подземное царство","seal_temple":"Храм печатей","legion_fort":"Крепость","interior":"Помещение"}.get(state.region,"Карта"),not state.active_enemy.is_empty())
	hud.update_field_bar(state,field_cooldowns,locked_mob,find_tameable(),locked_enemy)
	player.stick_sprint=mobile and hud.compact_mobile and is_instance_valid(hud.mobile_arena) and hud.mobile_arena.visible and hud.mobile_arena.stick.sprint_active
	hud.update_mobile_timing(state,field_cooldowns,player.dodge_cooldown,swing_wait,fight_delay,field_guard_time,player.mobile_run,not build_mode.is_empty())

func update_battle_space(enemy:ExpeditionEnemy)->void:
	state.set_combat_space(player.global_position.distance_to(enemy.global_position),bow_clear(enemy))

func advance_turn_enemy(delta:float)->void:
	var enemy:ExpeditionEnemy=enemies[state.active_enemy]
	turn_advance_wait=maxf(0.0,turn_advance_wait-delta)
	if turn_advance_wait>0:return
	if turn_advance>0:
		var vector:=player.global_position-enemy.global_position
		vector.y=0
		var step:=minf(minf(8.0*delta,turn_advance),maxf(0.0,vector.length()-1.6))
		if step>.001:
			var move:=vector.normalized()*step
			enemy.look_at(enemy.global_position+vector.normalized(),Vector3.UP)
			var collision:=enemy.move_and_collide(move)
			turn_advance=maxf(0.0,turn_advance-step) if collision==null else 0.0
			if not enemy.parts.is_empty():MeshFactory.walk_pose(enemy.parts,Time.get_ticks_msec()*.024,.70)
		else:turn_advance=0.0
	update_battle_space(enemy)

func begin_fight(id:String)->void:
	if state.begin_fight(id):
		assist_turn=0
		turn_advance=0.0
		turn_advance_wait=0.0
		player.lock_controls(true)
		near_target={}
		var e:ExpeditionEnemy=enemies[id]
		e.look_at(Vector3(player.global_position.x,e.global_position.y,player.global_position.z),Vector3.UP)
		var heading:=e.global_position-player.global_position
		if absf(heading.x)+absf(heading.z)>0.05:
			player.rotation.y=atan2(-heading.x,-heading.z)
			player.camera.rotation.x=0
		if state.has_bow():update_battle_space(e)
		hud.notify("Начался бой. Результат зависит от D20, класса, оружия и защиты.")
		hud.refresh(state,near_target)

func combat_action(id:String)->void:
	var enemy_id:=state.active_enemy
	if enemy_id.is_empty() or fight_delay>0:
		return
	var e:ExpeditionEnemy=enemies[enemy_id]
	if state.has_bow() or id.begins_with("magic:"):update_battle_space(e)
	if id in ["attack","skill"] and not state.bow_attack_ready(id=="skill"):
		hud.notify("Цель вне дальности лука или закрыта препятствием. Защищайся или отступи.")
		return
	var pet_id:=ExpeditionPetRules.active_id(state.pets)
	var support_point:=e.position if pet_id=="wolf" else player.position
	var result:=state.turn(id,rng.randi_range(1,20),rng.randi_range(1,20),pet_ready(support_point))
	if not result.is_empty() and result.has("pet_kind"):pet_effect({"kind":result.pet_kind,"amount":result.pet_amount},support_point)
	if result.is_empty():
		hud.notify("Действие сейчас недоступно.")
		return
	turn_advance=float(result.get("enemy_advance",0.0))
	turn_advance_wait=.17+clampf(state.combat_distance*.02,.08,.28) if state.has_bow() and id in ["attack","skill"] else 0.0
	fight_delay=.95 if state.has_bow() else .39
	hud.notify(result.text)
	if id in ["attack","skill"]:
		player.strike(id=="skill")
		if state.has_bow():bow_effect(e.global_position,int(result.get("hero_hit",0)),id=="skill",bool(result.get("hero_critical",false)))
		else:
			ExpeditionEffects.impact(dungeon,e.position,int(result.get("hero_hit",0)),id=="skill",bool(result.get("hero_critical",false)))
			if id=="skill":ExpeditionEffects.projectile(dungeon,player.camera.global_position-player.camera.global_transform.basis.z*.45,e.position,state.class_id=="cleric")
			elif result.get("hero_hit",0)>0:ExpeditionEffects.slash(dungeon,e.position,player.global_position,result.hero_hit)
		sfx.play("hit" if result.get("hero_hit",0)>0 else "swing")
		if result.has("rune"):ExpeditionEffects.ward(dungeon,e.position,Color(ExpeditionMagic.SCHOOLS[result.rune].color))
	elif result.has("magic"):
		var ability:=ExpeditionMagic.spell(result.magic)
		var tint:=Color(ExpeditionMagic.SCHOOLS[ability.school].color)
		if ability.kind in ["heal","guard"]:
			ExpeditionEffects.ward(dungeon,player.position,tint)
			sfx.play("rune")
		else:
			player.strike(true)
			ExpeditionEffects.projectile(dungeon,player.camera.global_position,e.position,ability.kind=="slow")
			ExpeditionEffects.impact(dungeon,e.position,int(result.get("hero_hit",0)),true,bool(result.get("hero_critical",false)))
			if int(result.get("hero_hit",0))>0:ExpeditionEffects.ward(dungeon,e.position,tint)
			sfx.play("hit" if result.get("hero_hit",0)>0 else "swing")
	elif id=="guard":
		sfx.play("guard")
		ExpeditionEffects.ward(dungeon,player.position,Color("#d9c18d"))
	elif id=="potion" or id=="ether":
		ExpeditionEffects.ward(dungeon,player.position,Color("#8acc97") if id=="potion" else Color("#81c5ef"))
	if result.get("enemy_hit",0)>0:
		e.attack()
		hud.hit_feedback(result.enemy_hit,ExpeditionDamageDirection.bearing(player.camera.global_transform,e.global_position),bool(result.get("enemy_critical",false)))
		player.impact_recoil()
		sfx.play("dragon" if enemy_id=="obsidian_dragon" else "hurt")
	if result.get("victory",false):
		e.defeated()
		sfx.play("loot")
		if state.region=="frontier":
			(dungeon as ExpeditionFrontier).sync_world(state)
		elif state.region=="crypt":
			(dungeon as ExpeditionCrypt).sync_crypt(state)
		elif state.region=="obsidian":
			(dungeon as ExpeditionObsidian).sync_obsidian(state)
		elif state.gate_open():
			dungeon.open_gate(true)
		player.lock_controls(false)
		persist_silent()
	elif result.get("defeat",false):
		e.reset_position()
		player.position=ExpeditionDungeon.cell_position(arrival_cell())+Vector3(0,0.90,0)
		player.rotation.y=-PI/2
		player.lock_controls(false)
		fight_delay=1.8
		persist_silent()
	elif result.get("retreat",false):
		player.lock_controls(false)
		fight_delay=2.2
		persist_silent()
	if not state.active_enemy.is_empty():
		companion_turn()
	hud.refresh(state,near_target)

func outside_use(id:String)->bool:
	if ExpeditionCrafting.apply_supply(id,state):return true
	if ExpeditionNpcSimulation.apply_tonic(id,state):return true
	var t:=state.stats()
	if id=="potion" and state.hp<t.hp and state.take("potion"):
		state.hp=mini(t.hp,state.hp+30)
		return true
	if id=="ether" and state.mp<t.mp and state.take("ether"):
		state.mp=mini(t.mp,state.mp+18)
		return true
	if id=="frost_brew" and (state.hp<t.hp or state.mp<t.mp) and state.take("frost_brew"):
		state.hp=mini(t.hp,state.hp+18)
		state.mp=mini(t.mp,state.mp+22)
		return true
	if id=="stew" and (state.hp<t.hp or state.mp<t.mp) and state.take("stew"):
		state.hp=mini(t.hp,state.hp+35)
		state.mp=mini(t.mp,state.mp+10)
		return true
	if id=="field_tonic" and (state.hp<t.hp or state.mp<t.mp) and state.take("field_tonic"):
		state.hp=mini(t.hp,state.hp+22)
		state.mp=mini(t.mp,state.mp+8)
		return true
	if id=="silver_brew" and (state.hp<t.hp or state.mp<t.mp) and state.take("silver_brew"):
		state.hp=mini(t.hp,state.hp+45)
		state.mp=mini(t.mp,state.mp+15)
		return true
	return false

var realm_travel_busy:=false

func action(id:String)->void:
	if realm_travel_busy or background_paused or (is_instance_valid(travel_overlay) and travel_overlay.active):
		return
	if id=="android_update":
		if OS.get_name()=="Android" and not OS.has_feature("web") and (not started or state.active_enemy.is_empty()):
			updater.manual_check()
		return
	if id=="cloud":
		open_cloud()
		return
	if id.begins_with("cloud_"):
		cloud_action(id)
		return
	if id=="transfer":
		open_transfer()
		return
	if id=="transfer_check":
		transfer_check()
		return
	if id=="transfer_apply":
		transfer_apply()
		return
	if id=="graphics_settings":
		show_graphics_settings()
		return
	if id.begins_with("winter_mode:"):
		if panel_id!="graphics_settings" or (started and not state.active_enemy.is_empty()):return
		var mode:=id.get_slice(":",1)
		if mode in ["auto","on","off"]:
			winter_mode=mode;ExpeditionSave.write_winter_mode(mode)
			if started:apply_winter()
		show_graphics_settings()
		return
	if id.begins_with("graphics_mode:") or id.begins_with("graphics_cap:"):
		if panel_id!="graphics_settings" or (started and not state.active_enemy.is_empty()):return
		var value:=id.get_slice(":",1)
		if id.begins_with("graphics_mode:"):
			graphics_budget.set_mode(value)
		elif value.is_valid_int():
			graphics_budget.set_cap(int(value))
		show_graphics_settings()
		return
	if not started:
		if id=="close":panel_id=""
		return
	if id.begins_with("menu:"):
		if state.active_enemy.is_empty():
			panel_id=id
			player.lock_controls(true)
			hud.open_group(id.trim_prefix("menu:"),state,sfx.enabled,build_mode!="")
		return
	if id=="cancel_build":
		cancel_build()
		return
	if id=="run_toggle":
		player.mobile_run=not player.mobile_run
		return
	if id=="hints_toggle":
		full_hints=not full_hints
		ExpeditionSave.write_full_hints(full_hints)
		hud.full_hints=full_hints
		if is_instance_valid(dungeon):dungeon.set_markers_visible(full_hints)
		if panel_id=="menu:system":hud.open_group("system",state,sfx.enabled,build_mode!="")
		return
	if id=="sound":
		sfx.enabled=not sfx.enabled
		hud.set_sound_enabled(sfx.enabled)
		return
	if id=="close":
		panel_id=""
		player.lock_controls(not state.active_enemy.is_empty())
		return
	if not state.active_enemy.is_empty():
		if id.begins_with("stance:"):
			if state.choose_stance(id.trim_prefix("stance:")):hud.refresh(state,near_target)
			return
		combat_action("magic:0" if id=="field_ability_1" else "magic:1" if id=="field_ability_2" else id)
		return
	if id=="target_lock":
		select_field_target()
		return
	if id in ["field_ability_1","field_ability_2"]:
		field_cast(0 if id=="field_ability_1" else 1)
		return
	if id in ["story_journal","realm_journal","kingdoms","adventures","raid_journal","interior_journal"]:
		open_panel(id)
		return
	if id=="guild_journal":
		open_panel("guild_journal")
		return
	if id=="spells":
		open_panel("spells")
		return
	if id=="pets":
		open_panel("pets")
		return
	if id=="pet_tame":
		if not tame_pet():hud.notify("Подойди к подходящему существу с нужным кормом.")
		if panel_id=="pets":open_panel("pets")
		return
	if id=="settlement":
		if state.region=="wilds":open_panel("settlement")
		else:hud.notify("Управление поселением доступно в Лесных угодьях.")
		return
	if id=="dodge" and not hud.service_open:
		if player.dodge():
			sfx.play("swing")
		else:
			hud.notify("Уклонение пока недоступно: нужна выносливость.")
		return
	if id=="attack" or (id=="skill" and (state.is_field_region() or state.has_bow())):
		free_swing(id=="skill")
		return
	if id=="guard" and not hud.service_open:
		field_guard_time=2.6 if state.talents.has("field_guard") else 1.4
		ExpeditionEffects.ward(dungeon,player.position,Color("#d9c18d"))
		hud.notify("Боевая стойка · входящий урон снижен")
		sfx.play("guard")
		return
	if id=="party":
		open_panel("party")
		return
	if id=="build":
		if state.region=="wilds":
			open_panel("build")
		else:
			hud.notify("Строительство доступно в двух участках Лесных угодий.")
		return
	if id=="skills":
		open_panel("skills")
		return
	if id=="map":
		open_panel("map")
		return
	if id=="inventory":
		open_panel("inventory")
		return
	if id=="save":
		if save_enabled and ExpeditionSave.save(state):
			hud.notify("Сохранено. При загрузке герой начнёт в безопасном лагере.")
		else:
			hud.notify("Сохранение недоступно.")
		return
	if id in ["potion","ether"] and not hud.service_open:
		if outside_use(id):
			persist_silent()
			hud.notify("Припас использован.")
		hud.refresh(state,near_target)
		return
	if id=="interact" and not hud.service_open:
		if build_mode!="":
			place_blueprint()
			return
		update_target()
		if near_target.is_empty():
			hud.notify("Подойди ближе к месту взаимодействия.")
			return
		var target:=str(near_target.id)
		if target.begins_with("enemy:"):
			begin_fight(target.trim_prefix("enemy:"))
		elif target.begins_with("story:"):
			var story:=target.trim_prefix("story:")
			if at_story(story):open_panel(target)
			else:hud.notify("Сначала выйди из боя и подойди к месту истории.")
		elif target=="chest":
			if state.open_chest():
				dungeon.animate_chest()
				hud.notify("Сундук открыт: +20 золота, осколок, 3 руды и зелье.")
				sfx.play("chest")
				persist_silent()
		elif not ExpeditionResources.kind(target).is_empty():
			if state.gather_resource(target):
				var resource:Dictionary=ExpeditionResources.KINDS[ExpeditionResources.kind(target)]
				player.gather_swing(resource.tool)
				update_resources()
				hud.notify("Получено: %s ×%d · %s"%[ExpeditionState.ITEMS[resource.item].name,resource.count,state.resource_hint(target)])
				sfx.play("mine" if resource.tool=="pickaxe" else "chop" if resource.tool=="hatchet" else "gather")
				persist_silent()
			else:
				hud.notify(state.resource_failure(target))
		elif target=="gate":
			hud.notify("Врата открыты. Иди к печати." if state.gate_open() else "Победи стража печати, прежде чем пройти.")
		elif target=="exit":
			if state.finish() or state.won:
				persist_silent()
				open_panel("finish")
			else:
				hud.notify("Печать защищена стражем.")
		elif target=="city_gate":
			hud.notify("Путь свободен." if state.city_unlocked() else "Для прохода нужны печать катакомб, обучение у кузнеца и победа над рудным големом.")
		elif target=="build_plot":
			open_panel("build")
		elif target.begins_with("built_camp:"):
			open_panel("camp")
		elif target.begins_with("built_station:"):
			active_workstation=target.trim_prefix("built_station:")
			open_panel("workstation")
		elif target.begins_with("built_store:"):
			active_workstation=target.trim_prefix("built_store:")
			open_panel("storehouse")
		elif target in ["enter_wilds","exit_wilds","enter_highlands","exit_highlands","enter_harbour"]:
			open_panel(target)
		elif target.begins_with("visit_undersea:") or target.begins_with("visit_skyrealm:") or target.begins_with("visit_underworld:"):
			if ExpeditionRealms.visit(state,state.region,target.get_slice(":",1)):
				hud.notify("Открыто святилище · +25 XP")
				sfx.play("rune")
				persist_silent()
			else:hud.notify("Это место уже исследовано.")
		elif target.begins_with("visit_moonwood:"):
			if state.visit_moon(target.trim_prefix("visit_moonwood:")):
				hud.notify("Место Лунолесья открыто · +45 XP")
				persist_silent()
		elif target=="obsidian_relic":
			if state.recover_moon_relic():
				(dungeon as ExpeditionObsidian).sync_obsidian(state)
				hud.notify("Реликвия возвращена. Дорога в Лунолесье ждёт!")
				persist_silent()
			else:hud.notify("Сначала одолей всех трёх хранителей.")
		elif target.begins_with("visit_highland:"):
			if state.visit_highland(target.trim_prefix("visit_highland:")):
				hud.notify("Горная достопримечательность открыта · +30 XP")
				persist_silent()
		elif target.begins_with("discover:"):
			if state.discover_field(target.trim_prefix("discover:")):
				hud.notify("Локация открыта · +18 XP")
				persist_silent()
		elif target=="return_dungeon":
			open_panel("return_dungeon")
		elif target.begins_with("clue:"):
			state.read_clue(target.trim_prefix("clue:"))
			persist_silent()
			open_panel(target)
		elif target=="deep_trap":
			if state.disarm_trap():
				(dungeon as ExpeditionCrypt).sync_crypt(state)
				hud.notify("Ловушка обезврежена. +18 опыта.")
				persist_silent()
		elif target=="deep_cache":
			if state.open_deep_cache():
				(dungeon as ExpeditionCrypt).animate_cache()
				(dungeon as ExpeditionCrypt).sync_crypt(state)
				hud.notify("Тайник: два зелья и 28 золота.")
				sfx.play("loot")
				persist_silent()
		elif target=="deep_gate":
			hud.notify("Врата открыты." if state.deep_gate_open() else "Нужны три верные руны и победа над двумя стражами.")
		else:
			open_panel(target)
		hud.refresh(state,near_target)
	elif id=="rest" and (panel_id=="camp" or near_target.get("id","")=="camp"):
		if state.region=="legion_fort" and state.legion_run.phase=="active":
			hud.notify("Нельзя отдыхать во время штурма. Отступи к выходу, чтобы начать заново.");return
		state.restore()
		state.advance_world(120)
		update_resources()
		if dungeon is ExpeditionFrontier:
			(dungeon as ExpeditionFrontier).apply_daylight(state.world_minutes)
		if state.region=="crypt":
			state.deep_attempts=0
		hud.notify("Костёр восстановил здоровье и ману.")
		sfx.play("rune")
		persist_silent()
	elif hud.service_open:
		handle_service(id)
	hud.refresh(state,near_target)

func handle_service(id:String)->void:
	if id.begins_with("interior_enter:") or id.begins_with("meal_") or id=="inn_pay":
		handle_interior(id)
		return
	if id.begins_with("raid_") or id.begins_with("temple_") or id.begins_with("fort_"):
		handle_raid(id)
		return
	if id.begins_with("adventure_"):
		handle_adventure(id)
		return
	if id.begins_with("attribute:"):
		if panel_id=="skills" and state.train_attribute(id.get_slice(":",1)):
			player.max_stamina=state.stamina_limit();player.sprint_bonus=state.sprint_modifier()
			persist_silent();open_panel("skills")
		return
	if id.begins_with("kingdom_"):
		handle_kingdom(id)
		return
	if id.begins_with("realm_"):
		handle_realm(id)
		return
	if id.begins_with("story_choice:"):
		var parts:=id.split(":")
		if parts.size()!=3 or panel_id!="story:"+parts[1] or not at_story(parts[1]):return
		var result:=ExpeditionStories.resolve(state,parts[1],parts[2])
		if result.is_empty():return
		ExpeditionStories.refresh(story_models,parts[1],state)
		persist_silent()
		ExpeditionEffects.ward(dungeon,player.position,Color("#9ace8d") if result.success else Color("#d6aa73"))
		sfx.play("loot" if result.success else "rune")
		draw_story(parts[1])
		hud.notify("%s · +%d XP · %d золота%s"%[result.text,result.xp,result.gold," · −%d HP"%result.damage if result.damage>0 else ""])
		return
	if id.begins_with("magic_learn:") or id.begins_with("magic_enchant:"):
		if panel_id!="magic_altar" or not at_magic_altar():return
		var school:=id.get_slice(":",1)
		var learning:=id.begins_with("magic_learn:")
		var done:=ExpeditionMagic.learn(state,school) if learning else ExpeditionMagic.enchant(state,school)
		if done:
			if not learning:player.set_visual_enchant(ExpeditionMagic.active(state))
			ExpeditionEffects.ward(dungeon,player.position,Color(ExpeditionMagic.SCHOOLS[school].color))
			sfx.play("rune")
			persist_silent()
			hud.notify("Школа освоена. Назначь приём в книгу магии." if learning else "Оружие зачаровано. Действует только одна руна.")
		else:hud.notify("Не хватает материалов, золота или уровня.")
		open_panel("magic_altar")
		return
	if panel_id.begins_with("waystone:"):
		var origin:=panel_id.trim_prefix("waystone:")
		if not ExpeditionWaystones.STONES.has(origin):return
		if id=="waystone_attune":
			if at_waystone(origin) and waystone_safe() and state.activate_waystone(origin):
				ExpeditionWaystones.refresh(waystone_models,origin,state)
				persist_silent()
				sfx.play("rune")
				hud.notify("Камень настроен. Теперь он доступен в сети.")
			draw_waystone(origin)
		elif id.begins_with("waystone_go:"):
			use_waystone(origin,id.trim_prefix("waystone_go:"))
		return
	if id=="waystone_attune" or id.begins_with("waystone_go:"):return
	if id.begins_with("travel:"):
		var destination:=id.trim_prefix("travel:")
		var destinations:Dictionary={
			"exit_interior":[state.interior_origin],"exit_skyrealm":["highlands"],"exit_undersea":["moonwood"],"exit_underworld":["crypt"],"exit_seal_temple":["frontier"],"exit_legion_fort":["wilds"],
			"enter_highlands":["highlands"],"exit_highlands":["wilds"],
			"enter_wilds":["wilds"],"exit_wilds":["dungeon","frontier"],
			"enter_harbour":["frontier"],"finish":["frontier"],"return_frontier":["frontier"],
			"return_dungeon":["dungeon"],"enter_crypt":["crypt"],
			"enter_moonwood":["moonwood"],"exit_moonwood":["highlands"],"enter_obsidian":["obsidian"],"exit_obsidian":["moonwood"]
		}
		if destination not in destinations.get(panel_id,[]) or (panel_id in ["exit_interior","exit_skyrealm","exit_undersea","exit_underworld","exit_seal_temple","exit_legion_fort"] and not at_realm_object(panel_id)):
			return
		var from_crypt:=state.region=="crypt"
		var from_highlands:=state.region=="highlands"
		var origin:=state.region
		var arrival_override:Vector2i=ExpeditionInteriorRoutes.return_cell(state.interior_origin,state.interior_kind) if origin=="interior" else ExpeditionRaidRoutes.RAIDS[origin].cell if ExpeditionRaidRoutes.RAIDS.has(origin) else ExpeditionRealms.REALMS[origin].cell if ExpeditionRealms.REALMS.has(origin) else Vector2i(41,16) if origin=="moonwood" and destination=="highlands" else Vector2i(30,14) if origin=="obsidian" and destination=="moonwood" else Vector2i(-1,-1)
		if state.can_travel(destination):
			var titles:Dictionary={"interior":ExpeditionInteriorRoutes.title(state.interior_origin,state.interior_kind),"seal_temple":"Храм трёх печатей","legion_fort":"Крепость расколотого легиона","underworld":"Подземное царство","undersea":"Жемчужное царство","skyrealm":"Небесное царство","dungeon":"Катакомбы","frontier":"Речная Гавань","wilds":"Лесные угодья","highlands":"Северный перевал","crypt":"Крипта Забытых","moonwood":"Лунолесье","obsidian":"Обсидиановый храм"}
			var animate:bool=DisplayServer.get_name()!="headless" and is_instance_valid(travel_overlay)
			if animate:
				sfx.play("transition")
				player.lock_controls(true)
				if not await travel_overlay.begin(str(titles.get(destination,destination)),str(titles.get(origin,origin))):return
			if state.travel(destination):
				hud.close_service()
				start(state,from_crypt,from_highlands,arrival_override)
				persist_silent()
			if animate:
				player.lock_controls(true)
				await travel_overlay.finish()
				player.lock_controls(background_paused or hud.service_open)
		else:
			hud.notify("Путь пока закрыт. Проверь условия перехода в атласе.")
		return
	if id.begins_with("guild_tab:") and panel_id in ["guild_board","guild_journal"]:
		var chosen:=id.trim_prefix("guild_tab:")
		if ExpeditionGuilds.FACTIONS.has(chosen):
			guild_tab=chosen
			open_panel(panel_id)
		return
	if panel_id=="guild_board" and (id.begins_with("guild_accept:") or id.begins_with("guild_claim:")):
		update_target()
		if near_target.get("id","")!="guild_board":
			hud.notify("Подойди к доске поручений в Гавани.")
			return
		var parts:=id.split(":")
		var changed:bool=state.guilds.accept(parts[1],state) if parts[0]=="guild_accept" and parts.size()==2 else state.guilds.claim(parts[1],parts[2],state) if parts[0]=="guild_claim" and parts.size()==3 else false
		if changed:
			persist_silent()
			sfx.play("loot")
		open_panel("guild_board")
		hud.notify("Поручение обновлено." if changed else "Условия не выполнены или рюкзак заполнен.")
		return
	var ok:=false
	if panel_id=="spells" and id.begins_with("spell_equip:"):
		var parts:=id.split(":")
		if parts.size()==3 and parts[1].is_valid_int() and state.equip_field_spell(int(parts[1]),parts[2]):
			persist_silent()
			open_panel("spells")
		return
	if panel_id=="pets" and (id.begins_with("pet_select:") or id.begins_with("pet_feed:") or id.begins_with("pet_rename:") or id.begins_with("pet_tame:")):
		var p:=id.split(":",true,1)
		var changed:bool=false
		match p[0]:
			"pet_select":changed=ExpeditionPetRules.select_pet(state.pets,p[1])
			"pet_feed":changed=ExpeditionPetRules.feed(state,state.pets,p[1])
			"pet_rename":
				if is_instance_valid(pet_name_edit):changed=ExpeditionPetRules.rename_pet(state.pets,p[1],pet_name_edit.text.strip_edges())
			"pet_tame":changed=tame_pet(p[1])
		if changed:sync_pet();persist_silent()
		open_panel("pets")
		hud.notify("Питомец обновлён." if changed else "Условия не выполнены.")
		return
	if panel_id=="settlement" and id.begins_with("settler_"):
		var p:=id.split(":")
		var changed:=false
		if p[0]=="settler_recruit" and p.size()==2:changed=state.settlement_recruit(p[1])
		elif p[0]=="settler_assign" and p.size()==3:changed=state.settlement_assign(p[1],p[2])
		elif p[0]=="settler_dismiss" and p.size()==2:changed=state.settlement_dismiss(p[1])
		if changed and dungeon is ExpeditionWilds:
			(dungeon as ExpeditionWilds).sync_settlers(state)
			persist_silent()
		open_panel("settlement")
		hud.notify("Поселение обновлено." if changed else "Проверь жильё, работу и средства.")
		return
	if id.begins_with("party_role:") and panel_id=="party":
		var chosen:=id.trim_prefix("party_role:")
		if chosen in ExpeditionCompanionRules.ROLES:
			party_role=chosen
			open_panel("party")
		return
	if id.begins_with("party_tab:") and panel_id=="party":
		var chosen:=id.trim_prefix("party_tab:")
		if chosen in ["orders","gather","skills"]:
			party_tab=chosen
			open_panel("party")
		return
	if id.begins_with("gather:") and panel_id=="party":
		var parts:PackedStringArray=id.split(":")
		if parts.size()==3 and assign_gather(parts[1],parts[2]):
			hud.close_service()
			hud.notify("Спутник отправился за ближайшим ресурсом.")
		else:
			hud.notify("Нет подходящего ресурса поблизости или сил у спутника.")
		return
	if (id=="cancel_order" or id.begins_with("cancel_order:")) and panel_id=="party":
		if id=="cancel_order":gather_orders.clear()
		else:gather_orders.erase(id.trim_prefix("cancel_order:"))
		open_panel("party")
		return
	if id.begins_with("blueprint:") and panel_id=="build":
		var kind:=id.trim_prefix("blueprint:")
		if ExpeditionBuildRules.BLUEPRINTS.has(kind):
			build_mode=kind
			hud.close_service()
			hud.notify("Режим строительства · "+str(ExpeditionBuildRules.BLUEPRINTS[kind].name)+" · ЛКМ/E поставить · X отменить")
		return
	if panel_id=="party" and (id.begins_with("ally:") or id.begins_with("ally_hire:") or id.begins_with("ally_order:") or id.begins_with("ally_upgrade:")):
		var parts:PackedStringArray=id.split(":")
		if parts.size()>=2 and parts[1] in ExpeditionCompanionRules.ROLES:
			var role:String=parts[1]
			var changed:=false
			if parts[0]=="ally_hire" and parts.size()==2:changed=state.ally_hire(role)
			elif parts[0]=="ally_order" and parts.size()==3:changed=state.ally_order(role,parts[2])
			elif parts[0]=="ally_upgrade" and parts.size()==3:changed=state.ally_upgrade(role,parts[2])
			elif parts[0]=="ally" and parts.size()==2:changed=state.ally_order(role,"reserve" if state.ally_active(role) else "follow")
			if changed:
				gather_orders.erase(role)
				hud.notify("Спутник принял решение.")
				persist_silent()
			else:hud.notify("Действие недоступно: проверь договор, место или очки.")
			open_panel("party")
		return
	if id.begins_with("filter:") and panel_id=="inventory":
		inventory_category=id.trim_prefix("filter:")
		open_panel("inventory")
		return
	if id=="moon_accept" and panel_id=="moon_guide":
		ok=state.accept_moon()
	elif id.begins_with("moon_reward:") and panel_id=="moon_guide":
		ok=state.claim_moon(id.trim_prefix("moon_reward:"))
	elif id.begins_with("moon_hunt:") and panel_id=="moon_guide":
		ok=state.claim_moon_hunt(id.trim_prefix("moon_hunt:"))
	elif id=="high_accept" and panel_id=="highland_guide":
		ok=state.accept_highland()
	elif id.begins_with("high_reward:") and panel_id=="highland_guide":
		ok=state.claim_highland(id.trim_prefix("high_reward:"))
	elif id=="camp_advance" and panel_id=="settler":
		ok=state.camp_advance()
	elif id=="survey_claim" and panel_id=="settler":
		ok=state.claim_survey()
	elif id.begins_with("process:") and panel_id=="workstation":
		ok=state.process_resource(active_workstation,id.trim_prefix("process:"))
	elif id.begins_with("deposit:") and panel_id=="storehouse":
		var parts:PackedStringArray=id.split(":")
		if parts.size()==3 and parts[2].is_valid_int():
			ok=state.storage_transfer(active_workstation,parts[1],int(parts[2]),true)
	elif id.begins_with("withdraw:") and panel_id=="storehouse":
		var parts:PackedStringArray=id.split(":")
		if parts.size()==3 and parts[2].is_valid_int():
			ok=state.storage_transfer(active_workstation,parts[1],int(parts[2]),false)
	elif id=="wait_dusk" and panel_id=="camp" and state.region=="wilds":
		state.advance_world((18*60-state.world_minutes%1440+1440)%1440)
		update_resources()
		(dungeon as ExpeditionWilds).apply_daylight(state.world_minutes)
		ok=true
	elif id.begins_with("hunt_accept:") and panel_id=="hunter":
		ok=state.hunt_accept(id.trim_prefix("hunt_accept:"))
	elif id.begins_with("hunt_claim:") and panel_id=="hunter":
		ok=state.hunt_claim(id.trim_prefix("hunt_claim:"))
	elif id=="accept" and panel_id=="guide":
		ok=state.accept_quest()
	elif id=="claim" and panel_id=="guide":
		ok=state.claim_quest()
	elif id.begins_with("buy:") and panel_id=="merchant":
		ok=state.buy(id.trim_prefix("buy:"))
	elif id.begins_with("sell:") and panel_id=="merchant":
		ok=state.sell(id.trim_prefix("sell:"))
	elif id.begins_with("prof_role:") and panel_id=="altar":
		var chosen:=id.trim_prefix("prof_role:")
		if chosen=="" or chosen in ExpeditionCrafting.ROLES:
			craft_role=chosen
			open_panel("altar")
		return
	elif id.begins_with("prof_craft:"):
		var parts:=id.split(":")
		if parts.size()==3 and ((panel_id=="altar" and craft_role==parts[1]) or panel_id==parts[1] and panel_id in ExpeditionCrafting.ROLES):
			ok=state.crafting.craft(parts[1],parts[2],state)
			if ok:player.strike(true)
	elif id.begins_with("craft:") and panel_id=="altar":
		ok=state.craft(id.trim_prefix("craft:"))
	elif id.begins_with("equip:") and panel_id=="inventory":
		ok=state.equip(id.trim_prefix("equip:"))
		if ok:
			player.set_visual_weapon(state.weapon_visual(),state.weapon,ExpeditionMagic.active(state))
			player.set_realm_wings(state.accessory=="sky_wings")
	elif id.begins_with("train:") and panel_id in ["inventory","skills"]:
		ok=state.train(id.trim_prefix("train:"))
	elif id.begins_with("use:") and panel_id=="inventory":
		ok=outside_use(id.trim_prefix("use:"))
	elif id.begins_with("talent:") and panel_id in ["inventory","skills"]:
		ok=state.learn_talent(id.trim_prefix("talent:"))
		if ok:
			player.max_stamina=state.stamina_limit()
			player.sprint_bonus=state.sprint_modifier()
		if ok and state.region=="crypt":
			(dungeon as ExpeditionCrypt).sync_crypt(state)
	elif panel_id=="archivist" and id=="accept_deep":
		ok=state.accept_deep_quest()
	elif panel_id=="deep_altar" and id.begins_with("rune:"):
		var previous:int=state.deep_attempts
		ok=state.place_rune(id.trim_prefix("rune:"))
		(dungeon as ExpeditionCrypt).sync_crypt(state)
		if state.deep_attempts>previous:
			persist_silent()
			hud.notify("Неверная руна. Последовательность сброшена, −3 MP.")
			open_panel(panel_id)
			return
	elif panel_id=="deep_core" and id.begins_with("deep_reward:"):
		ok=state.claim_deep(id.trim_prefix("deep_reward:"))
		if ok:
			(dungeon as ExpeditionCrypt).sync_crypt(state)
	elif id.begins_with("artisan_buy:") and panel_id in ExpeditionCrafting.ROLES:
		ok=state.npc_sim.purchase(panel_id,id.trim_prefix("artisan_buy:"),state)
	elif id.begins_with("prof_accept:") and panel_id==id.trim_prefix("prof_accept:"):
		ok=state.crafting.accept_training(panel_id,state)
	elif id.begins_with("prof_finish:") and panel_id==id.trim_prefix("prof_finish:"):
		ok=state.crafting.finish_training(panel_id,state)
		if ok:player.strike(true)
	elif (panel_id=="smith" and id in ["smith_accept","smith_craft"]) or (panel_id=="herbalist" and id in ["herb_accept","herb_craft"]):
		ok=state.profession(id)
		if ok:
			(dungeon as ExpeditionFrontier).sync_world(state)
			player.strike(true)
	elif panel_id=="ironwatch" and id=="claim_city":
		ok=state.claim_city()
	if ok:
		player.max_stamina=state.stamina_limit()
		player.sprint_bonus=state.sprint_modifier()
		sfx.play("craft" if id.begins_with("craft:") or id.begins_with("prof_craft:") or id.begins_with("process:") else "trade" if id.begins_with("buy:") or id.begins_with("sell:") or id.begins_with("artisan_buy:") else "loot")
		persist_silent()
	hud.notify("Действие выполнено." if ok else "Недостаточно ресурсов или действие недоступно.")
	open_panel(panel_id)
	hud.feedback_action(id,ok)

func draw_profession(role:String)->void:
	hud.add_text(state.crafting.status_line(role),18,Color("#dcca8b"))
	if not state.crafting.trained(role):
		var lesson:Dictionary=ExpeditionCrafting.MENTORS[role]
		hud.add_text(lesson.brief)
		if panel_id==role:
			if state.crafting.stage(role)==0:
				hud.add_action("Начать обучение","prof_accept:"+role)
			else:
				var trial:Dictionary=ExpeditionCrafting.RECIPES[lesson.recipe]
				var materials:PackedStringArray=[]
				for id in trial.need:
					materials.append(ExpeditionState.ITEMS[id].name+" "+str(state.quantity(id))+"/"+str(trial.need[id]))
				hud.add_row("Практический урок", " · ".join(materials)+" · "+ExpeditionState.ITEMS[trial.output].name+" ×"+str(trial.count)+" · +25 опыта героя","Выполнить урок","prof_finish:"+role,not state.crafting.can_finish_training(role,state))
		else:
			hud.add_text("Урок можно пройти только лично у наставника. Ищи: "+lesson.place+".")
		return
	if ExpeditionCrafting.MENTORS.has(role):hud.add_text("✓ Обучение завершено. Продолжай развивать мастерство в мастерской или у алтаря.")
	for id_recipe in state.crafting.recipes_for(role):
		var recipe:Dictionary=ExpeditionCrafting.RECIPES[id_recipe]
		var item:Dictionary=ExpeditionState.ITEMS[recipe.output]
		var req:PackedStringArray=[]
		for ingredient in recipe.need:
			req.append(ExpeditionState.ITEMS[ingredient].name+" "+str(state.quantity(ingredient))+"/"+str(recipe.need[ingredient]))
		hud.add_row(item.name+" ×"+str(recipe.count),item.desc+" · ранг "+str(recipe.rank)+" · +"+str(recipe.xp)+" опыта"+" · "+" · ".join(req),"Создать","prof_craft:"+role+":"+id_recipe,not state.crafting.can_craft(role,id_recipe,state))

func artisan_catalog(role:String)->void:
	hud.add_text("Мастерская · развитие и товары",20)
	for line in state.npc_sim.status_lines(role):
		hud.add_text(line)
	for id_item in state.npc_sim.available(role):
		var item:Dictionary=ExpeditionState.ITEMS[id_item]
		var stock:int=state.npc_sim.stock_count(role,id_item)
		hud.add_row(item.name,item.desc+" · осталось "+str(stock),"Купить "+str(item.price)+" ◉","artisan_buy:"+id_item,not state.npc_sim.can_purchase(role,id_item,state))

func open_panel(id:String)->void:
	panel_id=id
	player.lock_controls(true)
	if id=="interior_journal" or id.begins_with("interior_door:") or id in ["exit_interior","tavern_keeper","tavern_food","innkeeper","inn_rest","shop_counter"]:
		draw_interior_panel(id)
		return
	if id=="raid_journal" or id.begins_with("raid_gate:") or id.begins_with("temple_") or id.begins_with("fort_"):
		draw_raid_panel(id)
		return
	if id in ["exit_seal_temple","exit_legion_fort"]:
		hud.clear_service("Выход из подземелья")
		if at_realm_object(id):
			if id=="exit_legion_fort" and not state.legion_run.finished():hud.add_text("Отступление сбросит незавершённый штурм. Награду можно получить лишь после всех трёх этапов.")
			hud.add_action("Вернуться на поверхность","travel:"+str(ExpeditionRaidRoutes.RAIDS[state.region].origin))
		return
	if id=="adventures":
		draw_adventures()
		return
	if id=="kingdoms":
		draw_kingdoms()
		return
	if id=="realm_journal":
		draw_realm_journal()
		return
	if id.begins_with("realm_gate:"):
		draw_realm_gate(id.get_slice(":",1))
		return
	if id=="realm_guide" and ExpeditionRealms.REALMS.has(state.region):
		draw_realm_guide()
		return
	if id in ["exit_undersea","exit_skyrealm","exit_underworld"]:
		hud.clear_service("Возвращение")
		var realm:=id.trim_prefix("exit_")
		if state.region==realm and at_realm_object(id):
			hud.add_action("Вернуться в Крипту" if realm=="underworld" else "Вернуться на поверхность" if realm=="undersea" else "Спуститься на землю","travel:"+str(ExpeditionRealms.REALMS[realm].origin))
		return
	if id=="sea_resident":
		hud.clear_service("Талия · жительница царства")
		hud.add_text("Течение несёт вести из затонувшего дворца. Не снимай жемчужину, пока находишься на морском дне.")
		return
	if id=="story_journal":
		draw_story_journal()
		return
	if id.begins_with("story:"):
		var story:=id.trim_prefix("story:")
		if ExpeditionStories.STORIES.has(story) and at_story(story):
			draw_story(story)
			return
		panel_id=""
		player.lock_controls(false)
		return
	if id.begins_with("waystone:") and ExpeditionWaystones.STONES.has(id.trim_prefix("waystone:")):
		draw_waystone(id.trim_prefix("waystone:"))
		return
	match id:
		"guide":
			hud.clear_service("Радан · капитан")
			hud.add_text("«В катакомбах проснулся страж. Найди древний осколок, победи стража и возвращайся. Тогда дорога в глубины станет свободной».")
			if state.quest==0:
				hud.add_action("Принять поручение","accept")
			elif state.quest_ready():
				hud.add_text("Ты выполнил поручение. Награда: 25 золота, 35 опыта, два зелья и постоянный спутник Рунар.")
				hud.add_action("Забрать награду","claim")
			elif state.quest==2:
				hud.add_text("«Город будет помнить тебя, путник». Поручение завершено.")
			else:
				hud.add_text("Сундук: "+("открыт" if state.chest_opened else "не найден")+" · Страж: "+("повержен" if state.gate_open() else "жив"))
		"guild_board","guild_journal":
			var at_board:=id=="guild_board"
			hud.clear_service("Гильдии · Речная Гавань" if at_board else "Журнал гильдий")
			hud.add_tabs([["Стража","watch"],["Атлас","atlas"],["Мастера","craft"],["Братство","party"]],guild_tab,"guild_tab:")
			var faction:Dictionary=ExpeditionGuilds.FACTIONS[guild_tab]
			hud.add_text(str(faction.name)+" · "+state.guilds.title(guild_tab)+" "+str(state.guilds.rank(guild_tab))+"/3",22)
			hud.add_text(faction.desc,16)
			if guild_tab=="craft":hud.add_text("Со второго ранга скидка до 10% на инструменты и припасы у Миры.",15)
			hud.add_text("Выбирай одну из двух наград: золото или набор вещей. Принять и завершить поручение можно только у доски (6,8) в Гавани.",15)
			for quest_id in ExpeditionGuilds.QUESTS:
				var q:Dictionary=ExpeditionGuilds.QUESTS[quest_id]
				if q.guild!=guild_tab:continue
				var entry:Dictionary=state.guilds.missions[quest_id]
				hud.add_text(q.name,19,Color("#e7cb8f"))
				hud.add_text(q.desc,15)
				if entry.state==2:
					hud.add_text("✓ Выполнено · "+("золото" if entry.choice=="coin" else "набор вещей"),15,Color("#8ac89b"))
					continue
				if entry.state==0:
					hud.add_text("Награда: "+state.guilds.reward_text(quest_id,"coin",state)+" или "+state.guilds.reward_text(quest_id,"kit",state),14)
					hud.add_action("Принять поручение","guild_accept:"+quest_id,not at_board or not state.guilds.can_accept(quest_id,state))
					if q.prev!="" and state.guilds.missions[q.prev].state!=2:hud.add_text("Сначала выполни предыдущую главу.",14)
					continue
				var value:=state.guilds.progress(quest_id,state)
				hud.add_text("Прогресс %d/%d"%[value,q.need],16,Color("#8ac89b") if value>=int(q.need) else Color("#bccecb"))
				hud.add_row("Денежная награда",state.guilds.reward_text(quest_id,"coin",state),"Забрать","guild_claim:"+quest_id+":coin",not at_board or not state.guilds.can_claim(quest_id,"coin",state))
				hud.add_row("Набор припасов",state.guilds.reward_text(quest_id,"kit",state),"Забрать","guild_claim:"+quest_id+":kit",not at_board or not state.guilds.can_claim(quest_id,"kit",state))
		"merchant":
			hud.clear_service("Мира · торговая площадь")
			hud.add_text("Золото: "+str(state.gold)+" ◉ · инструменты работают из рюкзака")
			for id_item in ExpeditionState.SHOP:
				var item:Dictionary=ExpeditionState.ITEMS[id_item]
				hud.add_row(item.name,item.desc+" · в сумке "+str(state.quantity(id_item)),"Купить "+str(state.shop_price(id_item))+" ◉","buy:"+id_item,state.gold<state.shop_price(id_item) or state.quantity(id_item)>=99)
			hud.add_text("Продажа",20)
			for id_item in state.inventory:
				var item:Dictionary=ExpeditionState.ITEMS[id_item]
				if int(item.sell)>0:
					hud.add_row(item.name,"×"+str(state.quantity(id_item)),"Продать "+str(item.sell)+" ◉","sell:"+id_item,id_item in [state.weapon,state.armor,state.accessory] and state.quantity(id_item)==1)
		"altar":
			hud.clear_service("Алтарь ремесла")
			hud.add_text("Шесть независимых профессий. Опыт и разнообразие изготовленных вещей открывают новые рецепты.")
			var professions:Array=[["Базовые",""]]
			for role in ExpeditionCrafting.ROLES:
				professions.append([ExpeditionCrafting.ROLE_NAMES[role]+" · "+(str(state.crafting.rank(role))+"/5" if state.crafting.trained(role) else ("задание" if state.crafting.stage(role)==1 else "не изучено")),role])
			hud.add_tabs(professions,craft_role,"prof_role:")
			if craft_role!="":
				draw_profession(craft_role)
				return
			for id_item in ExpeditionState.RECIPES:
				var recipe:Dictionary=ExpeditionState.RECIPES[id_item]
				var req:PackedStringArray=[]
				var ready:=true
				for key in recipe.need:
					req.append(ExpeditionState.ITEMS[key].name+" "+str(state.quantity(key))+"/"+str(recipe.need[key]))
					if state.quantity(key)<int(recipe.need[key]):
						ready=false
				hud.add_row(ExpeditionState.ITEMS[id_item].name+" ×"+str(recipe.count)," · ".join(req),"Создать","craft:"+id_item,not ready)
		"magic_altar":
			hud.clear_service("Алтарь школ магии · Речная Гавань")
			hud.add_text("Учись магии у четырёх рун. Изученные заклинания работают в полевом и пошаговом бою (слоты 7/8). Зачарование связывает одну руну с текущим оружием; новая руна заменяет прежнюю. Не складываются.")
			hud.add_text("Оружие: "+ExpeditionState.ITEMS[state.weapon].name+" · Золото: "+str(state.gold))
			var active:=ExpeditionMagic.active(state)
			hud.add_text("Активная руна: "+("нет" if active.is_empty() else str(ExpeditionMagic.SCHOOLS[active].rune)),17,Color("#dcca8b"))
			for school in ExpeditionMagic.SCHOOLS:
				var rule:Dictionary=ExpeditionMagic.SCHOOLS[school]
				hud.add_text(rule.name+" · "+("изучено" if state.magic_studies.has(school) else "уровень "+str(rule.level)),19,Color(rule.color))
				for ability in ExpeditionMagic.SPELLS:
					if ability.school==school:hud.add_text(ability.name+" · "+ability.desc+" · "+str(ability.cost)+" MP",15)
				if not state.magic_studies.has(school):
					hud.add_row("Изучить школу",magic_cost_text(rule.lesson,rule.tuition),"Обучиться","magic_learn:"+school,not at_magic_altar() or not ExpeditionMagic.can_learn(state,school))
				else:
					hud.add_row("Руна «"+rule.rune+"»",rule.desc+" · "+magic_cost_text(rule.need,rule.fee),"Зачаровать","magic_enchant:"+school,not at_magic_altar() or not ExpeditionMagic.can_enchant(state,school))
			hud.add_action("Книга магии · назначить изученные приёмы","spells")
		"camp":
			hud.clear_service("Костёр путника")
			hud.add_text("Тепло костра восстанавливает силы. Здесь безопасно.")
			hud.add_action("Отдохнуть и сохраниться","rest")
			if state.region=="wilds":
				hud.add_text(state.clock_label())
				hud.add_action("Дождаться 18:00 · ночной дозор","wait_dusk")
			hud.add_action("Сохранить поход","save")
		"enter_moonwood":
			hud.clear_service("Восточный путь · Лунолесье")
			hud.add_text("За горным перевалом новый посёлок, три достопримечательности и забытый храм. Сначала заверши поручение Иссы и забери дар перевала.")
			hud.add_action("Пройти в Лунолесье","travel:moonwood",not state.can_travel("moonwood"))
		"exit_moonwood":
			hud.clear_service("Дорога к Северному перевалу")
			hud.add_action("Вернуться к перевалу","travel:highlands")
		"enter_obsidian":
			hud.clear_service("Обсидиановый храм")
			hud.add_text("Открой три места Лунолесья после разговора со старостой. В храме тебя ждут сильнейшие хранители.")
			hud.add_action("Войти в храм","travel:obsidian",not state.can_travel("obsidian"))
		"exit_obsidian":
			hud.clear_service("Выход из храма")
			hud.add_action("Вернуться в Лунолесье","travel:moonwood")
		"obsidian_scholar":
			hud.clear_service("Хранитель летописей")
			hud.add_text("Победи рыцаря и певца Чёрной звезды, чтобы открыть врата дракона. Реликвия за ним. Защитная стойка поможет пережить дыхание.")
		"moon_guide":
			hud.clear_service("Лунолесье · староста")
			hud.add_text("«Чёрная звезда разбудила дракона. Найди три опорных места, затем очисти храм. За реликвию мы предложим один из двух даров».")
			if state.moon_quest==0:hud.add_action("Принять поручение · Чёрная звезда","moon_accept")
			elif state.moon_quest==1:
				hud.add_text("Места %d/3 · Храм: %s"%[state.moon_sites.size(),"открыт" if state.moon_sites.size()==3 else "закрыт"])
			elif state.moon_quest==2:
				for reward in ["moon_edge","moon_ward"]:
					hud.add_row(ExpeditionState.ITEMS[reward].name,ExpeditionState.ITEMS[reward].desc,"Выбрать","moon_reward:"+reward,state.quantity(reward)>=99)
			else:hud.add_text("✓ Чёрная звезда погашена. Мир Лунолесья принадлежит его жителям.")
			if state.moon_quest>=1:
				hud.add_text("Дополнительные задания · охрана поселения",20)
				for kind in ExpeditionState.MOON_HUNTS:
					var mission:Dictionary=ExpeditionState.MOON_HUNTS[kind]
					var status:Dictionary=state.moon_hunts[kind]
					hud.add_row(mission.title,"%d/%d · %d XP · %d золота"%[status.count,mission.need,mission.xp,mission.gold],"Выполнено" if status.claimed else "Получить","moon_hunt:"+kind,status.claimed or int(status.count)<int(mission.need))
		"enter_highlands":
			hud.clear_service("Северный перевал")
			hud.add_text("За перевалом лежат склоны, ущелье с мостом, водопад и древний Круг Великана. Исса ждёт путников. Рекомендуется уровень 3 и выше.")
			hud.add_action("Перейти на Северный перевал","travel:highlands",not state.can_travel("highlands"))
		"exit_highlands":
			hud.clear_service("Спуск в лесные угодья")
			hud.add_action("Вернуться к восточной дороге","travel:wilds")
		"highland_guide":
			hud.clear_service("Исса · Печать перевала")
			hud.add_text("«Исследуй Орлиную площадку, Ледяной каскад и Круг Великана. За мостом живёт Каменный великан. Его тяжёлый замах виден заранее: уклоняйся пробелом».")
			if state.highland_quest==0:
				hud.add_action("Принять поручение · Печать перевала","high_accept")
			elif state.highland_quest==1:
				hud.add_text("Места %d/3 · Великан: %s"%[state.highland_sites.size(),"побеждён" if state.highland_boss else "жив"])
				for choice in ["ridge_edge","ridge_mail"]:
					hud.add_row(ExpeditionState.ITEMS[choice].name,ExpeditionState.ITEMS[choice].desc,"Выбрать","high_reward:"+choice,not state.highland_boss or state.highland_sites.size()!=3)
			else:
				hud.add_text("✓ Печать перевала открыта. Награда: "+ExpeditionState.ITEMS[state.highland_reward].name)
		"settlement":
			hud.clear_service("Поселение · жители и работа")
			hud.add_text("Нанимай жителей в построенные палатки за %d золота. Один житель на дом, одна рабочая станция на жителя. Инструменты, сырьё и продовольствие положи на склад того же участка."%ExpeditionSettlement.FEE)
			for home in state.buildings:
				if state.buildings[home]!="tent":continue
				hud.add_text("Жильё "+home,20,Color("#dcca8b"))
				if not state.settlement.workers.has(home):
					hud.add_action("Пригласить жителя · "+str(ExpeditionSettlement.FEE)+" золота","settler_recruit:"+home,state.gold<ExpeditionSettlement.FEE or state.settlement.workers.size()>=ExpeditionSettlement.MAX_WORKERS)
					continue
				var worker:Dictionary=state.settlement.workers[home]
				hud.add_text(str(worker.name)+" · "+state.settlement.status(home,state.buildings,state.storage),16)
				for work in state.buildings:
					var building_kind:String=state.buildings[work]
					if ExpeditionSettlement.JOBS.has(building_kind) and ExpeditionSettlement.plot(home)==ExpeditionSettlement.plot(work):
						var job:Dictionary=ExpeditionSettlement.JOBS[building_kind]
						hud.add_action(job.name+" · "+work,"settler_assign:"+home+":"+work,worker.work==work or not state.settlement.can_assign(home,work,state.buildings))
				hud.add_action("Остановить работу","settler_assign:"+home+":",worker.work=="")
				hud.add_action("Освободить жильё","settler_dismiss:"+home)
			hud.add_text("Рабочий цикл: 180 игровых минут. Без еды, сырья и места на складе производство останавливается. Офлайн учитывается не более четырёх смен.")
			hud.add_action("Построить жильё и мастерские","build")
		"settler":
			hud.clear_service("Леона · развитие поселения")
			hud.add_action("Управление поселением · жители и производство","settlement")
			hud.add_text("«Здесь вырастет наш лагерь. Сначала поставь укрытие, потом мастерские; ночью придётся охранять участок».")
			if state.camp_stage==0:
				hud.add_action("Принять поручение · основание лагеря","camp_advance")
			elif state.camp_stage<=3:
				hud.add_text("Этап %d/3 · %s"%[state.camp_stage,ExpeditionBuildRules.CAMP_STAGES[state.camp_stage-1]],20)
				if state.camp_stage==2:
					hud.add_text("Переработано: %d/3 операции"%state.camp_processed)
				if state.camp_stage==3:
					hud.add_text("Ночные победы: %d/3 · %s"%[state.camp_night_kills,state.clock_label()])
				var reward:Dictionary=ExpeditionBuildRules.CAMP_REWARDS[state.camp_stage-1]
				hud.add_action("Сдать: +%d XP · %d золота"%[reward.xp,reward.gold],"camp_advance",not state.camp_ready())
			else:
				hud.add_text("✓ Поселение основано и защищено. Продолжай развивать хозяйство.")
			hud.add_text("Карта долины: %d/%d мест"%[state.field_discoveries.size(),ExpeditionState.LOCATIONS.size()],18)
			hud.add_action("Сдать карту · +90 XP и 40 золота","survey_claim",state.survey_claimed or state.field_discoveries.size()!=ExpeditionState.LOCATIONS.size())
		"workstation":
			var station:String=state.buildings.get(active_workstation,"")
			if not station in ["sawmill","forge","cookpot"]:
				hud.close_service()
				return
			hud.clear_service(ExpeditionBuildRules.BLUEPRINTS[station].name)
			for recipe_id in ExpeditionBuildRules.PROCESS:
				var entry:Dictionary=ExpeditionBuildRules.PROCESS[recipe_id]
				if entry.station!=station:
					continue
				var req:PackedStringArray=[]
				var available:=true
				for key in entry.need:
					req.append(ExpeditionState.ITEMS[key].name+" "+str(state.quantity(key))+"/"+str(entry.need[key]))
					if state.quantity(key)<int(entry.need[key]):
						available=false
				hud.add_row(ExpeditionState.ITEMS[recipe_id].name+" ×"+str(entry.count)," · ".join(req),"Изготовить","process:"+recipe_id,not available or state.quantity(recipe_id)+int(entry.count)>99)
		"storehouse":
			if not state.storage.has(active_workstation):
				hud.close_service()
				return
			hud.clear_service("Склад · "+active_workstation)
			var box:Dictionary=state.storage[active_workstation]
			hud.add_text("Отдельное хранилище · %d/%d видов. Перед разрушением забери вещи."%[box.size(),ExpeditionBuildRules.STORAGE_TYPES])
			hud.add_text("Забрать со склада",20)
			for item in box:
				var quantity:int=mini(int(box[item]),99-state.quantity(item))
				hud.add_row(ExpeditionState.ITEMS[item].name,"×"+str(box[item]),"Забрать "+str(quantity),"withdraw:"+item+":"+str(quantity),quantity<=0)
			hud.add_text("Переложить из рюкзака",20)
			for item in state.inventory:
				var amount:int=mini(state.quantity(item)-(1 if item in [state.weapon,state.armor,state.accessory] else 0),99-int(box.get(item,0)))
				hud.add_row(ExpeditionState.ITEMS[item].name,"В сумке "+str(state.quantity(item)),"Сложить "+str(amount),"deposit:"+item+":"+str(amount),amount<=0 or (not box.has(item) and box.size()>=ExpeditionBuildRules.STORAGE_TYPES))
		"build":
			hud.clear_service("Строительство · B")
			hud.add_action("Поселение · жители и работа","settlement")
			hud.add_text("Два больших участка в долине. Разрушай деревья, валуны и ящики ударами; материалы расходуются при постройке. Наведи зелёный контур, ЛКМ/E поставить, X отменить. Постройки можно разобрать ударами без возврата ресурсов.")
			hud.add_text("Древесина %d · Камень %d · Шкуры %d · Построек %d/%d"%[state.quantity("timber"),state.quantity("stone_chunk"),state.quantity("wolf_pelt"),state.buildings.size(),ExpeditionBuildRules.MAX_BUILDINGS])
			for kind in ExpeditionBuildRules.BLUEPRINTS:
				var entry:Dictionary=ExpeditionBuildRules.BLUEPRINTS[kind]
				var req:PackedStringArray=[]
				var available:=true
				for key in entry.need:
					req.append(ExpeditionState.ITEMS[key].name+" "+str(state.quantity(key))+"/"+str(entry.need[key]))
					if state.quantity(key)<int(entry.need[key]):
						available=false
				hud.add_row(entry.name," · ".join(req),"Выбрать","blueprint:"+kind,not available)
		"spells":
			hud.clear_service("Книга магии · активные приёмы")
			hud.add_text("Два активных слота (7 и 8). Классовые приёмы доступны сразу; древние приёмы открываются на уровнях. Новые школы изучаются у алтаря в Гавани (8,8), работают в поле и D20.")
			for i in range(2):hud.add_text("Слот "+str(i+7)+": "+str(state.field_spell(i).name),19,Color("#dcca8b"))
			var known:=state.available_spells()
			var all:Array=[]
			all.append_array(ExpeditionFieldAbilities.SKILLS[state.class_id])
			all.append_array(ExpeditionFieldAbilities.ARCANA)
			all.append_array(ExpeditionMagic.SPELLS)
			for spell in all:
				hud.add_text(spell.name,19)
				hud.add_text(str(spell.desc)+" · "+str(spell.cost)+" MP · "+str(spell.cd)+" сек.",15)
				if not spell in known:
					hud.add_text("Изучи школу «"+ExpeditionMagic.SCHOOLS[spell.school].name+"» у алтаря (8,8)." if spell.has("school") else "Откроется на уровне "+str(spell.get("level",1)),15)
					continue
				for slot in range(2):hud.add_action("Назначить в слот "+str(slot+7),"spell_equip:"+str(slot)+":"+str(spell.id),state.field_spell_slots[slot]==spell.id)
		"pets":
			hud.clear_service("Питомцы · верные звери")
			hud.add_text("Приручи существо в нужной области. Подойди достаточно близко, собери корм; волк и дух требуют ослабления. Только один питомец активен.")
			for kind in ExpeditionPetRules.IDS:
				var p:Dictionary=ExpeditionPetRules.PETS[kind]
				var owned:=ExpeditionPetRules.owned(state.pets,kind)
				hud.add_text(str(state.pets.roster[kind].name)+" · "+str(p.role),20,Color("#dcca8b"))
				hud.add_text(p.description,15)
				if not owned:
					hud.add_text("Уровень %d · корм: %s %d/%d"%[p.level,ExpeditionState.ITEMS[p.food].name,state.quantity(p.food),p.food_count],15)
					hud.add_action("Приручить рядом","pet_tame:"+kind,not is_instance_valid(find_tameable(kind)))
					continue
				hud.add_text("Уровень %d · энергия %d/100 · %s"%[ExpeditionPetRules.rank(state.pets,kind),state.pets.roster[kind].energy,p.ability],17)
				hud.add_action("Активен" if state.pets.active==kind else "Позвать","pet_select:"+kind,state.pets.active==kind)
				hud.add_action("Покормить · "+str(ExpeditionState.ITEMS[p.food].name),"pet_feed:"+kind,state.quantity(p.food)==0 or int(state.pets.roster[kind].energy)>=100)
				if state.pets.active==kind:
					pet_name_edit=LineEdit.new()
					pet_name_edit.text=state.pets.roster[kind].name
					pet_name_edit.max_length=24
					hud.dialog_body.add_child(pet_name_edit)
					hud.add_action("Сохранить имя","pet_rename:"+kind)
					hud.add_action("Отпустить отдыхать","pet_select:")
		"party":
			hud.clear_service("Спутники · P")
			hud.add_action("Питомцы · приручение и забота","pets")
			hud.add_tabs([["Рунар","guardian"],["Эйра","mystic"]],party_role,"party_role:")
			var role:=party_role
			hud.add_text(ExpeditionCompanion.NAMES[role],22,Color("#dcca8b"))
			hud.add_text(state.ally_status(role),16)
			if not state.ally_owned(role):
				hud.add_text("Рунар вступает навсегда после задания Радана. Эйра — после обучения у Элины. Нанять можно в Речной Гавани на один игровой день (~12 минут движения); время вне игры не расходует договор.",16)
				hud.add_action("Нанять · %d золота"%ExpeditionCompanionRules.FEES[role],"ally_hire:"+role,not state.ally_can_hire(role))
				return
			hud.add_tabs([["Приказы","orders"],["Добыча","gather"],["Умения","skills"]],party_tab,"party_tab:")
			match party_tab:
				"orders":
					for mode in ["follow","attack","guard","heal","avoid","wait"]:
						if not ExpeditionCompanionRules.valid_mode(role,mode):continue
						hud.add_action(ExpeditionCompanionRules.MODES[mode],"ally_order:"+role+":"+mode,not state.ally_can_order(role,mode) or state.ally_mode(role)==mode)
					hud.add_text("Защита, лечение и атака требуют концентрации. Ждущего в городе спутника можно вернуть там же.",15)
					if gather_orders.has(role):hud.add_action("Отменить поручение","cancel_order:"+role)
				"gather":
					hud.add_text("Выбери ресурс в текущей области. Спутник доберётся до ближайшего подходящего объекта; инструмент должен быть в рюкзаке.",16)
					if not state.ally_active(role):
						hud.add_text("Спутник не в отряде. Сначала отдай приказ сопровождать тебя.")
					else:
						for kind in gather_kinds_in_region():
							var tool:=gather_kind_tool(kind)
							var blocked:bool=state.ally_focus[role]<state.ally_cost(role,"gather") or (tool!="" and state.quantity(tool)==0)
							hud.add_action(str(ExpeditionCompanionRules.GATHER_NAMES[kind])+(" · нужен "+ExpeditionResources.TOOLS[tool] if tool!="" and state.quantity(tool)==0 else ""),"gather:"+role+":"+kind,blocked)
						if gather_kinds_in_region().is_empty():hud.add_text("Здесь нет подходящих ресурсов.")
						if gather_orders.has(role):hud.add_action("Отменить поручение","cancel_order:"+role)
				"skills":
					hud.add_text("Уровень %d · очки развития: %d"%[state.ally_rank(role),state.ally_points(role)],19)
					for skill in ExpeditionCompanionRules.SKILLS:
						hud.add_row(str(ExpeditionCompanionRules.SKILLS[skill]),"%d/3 · очки: %d"%[state.ally_skill(role,skill),state.ally_points(role)],"Улучшить","ally_upgrade:"+role+":"+skill,not state.ally_can_upgrade(role,skill))

		"inventory":
			hud.clear_service("Рюкзак · снаряжение и припасы")
			hud.add_text("%d золота · %d видов предметов · уровень %d"%[state.gold,state.inventory.size(),state.level],17)
			hud.add_inventory(state,inventory_category)
			hud.add_action("K · Характеристики и таланты","skills")
		"skills":
			hud.clear_service("Развитие героя")
			hud.add_text("Уровень %d · очки развития: %d · XP %d/%d"%[state.level,state.points,state.xp,state.xp_need()],20)
			var t:=state.stats()
			hud.add_text("HP %d · MP %d · атака %d · защита %d"%[t.hp,t.mp,t.atk,t.def])
			draw_attributes()
			for key in ExpeditionKingdoms.ATTRIBUTES:
				hud.add_action("Развить: "+ExpeditionKingdoms.ATTRIBUTE_NAMES[key]+" +1","attribute:"+key,state.points<=0 or state.kingdom_id==ExpeditionKingdoms.UNBOUND or int(state.attribute_training[key])>=19)
			hud.add_action("Присяга царству и служба","kingdoms")
			for k in ["hp","mp","atk","def"]:
				hud.add_action("Улучшить "+{"hp":"здоровье +8","mp":"ману +5","atk":"атаку +2","def":"защиту +1"}[k],"train:"+k,state.points<=0)
			hud.add_talent_tree(state)
			hud.add_action("I · Рюкзак","inventory")
		"enter_wilds":
			hud.clear_service("Лесные угодья")
			hud.add_text("Открытая долина, доступная с первого уровня: волчья роща, болото и развалины. У Эрвина бери повторяемые задания. Бег — Shift, удар — ЛКМ или 1.")
			hud.add_action("Отправиться в угодья","travel:wilds")
		"exit_wilds":
			hud.clear_service("Дорога назад")
			hud.add_text("У развилки два пути: в катакомбы и безопасную Речную Гавань. Дорога в Железный Дозор откроется по сюжету.")
			hud.add_action("Речная Гавань · город","travel:frontier",not state.can_travel("frontier"))
			hud.add_action("Катакомбы · лагерь","travel:dungeon",not state.can_travel("dungeon"))
		"enter_harbour":
			hud.clear_service("Дорога в Речную Гавань")
			hud.add_text("Безопасный город открыт с первого уровня. К печати и другим подземельям можно вернуться позже.")
			hud.add_action("Выйти в город","travel:frontier",not state.can_travel("frontier"))
		"hunter":
			hud.clear_service("Эрвин · охотничьи задания")
			hud.add_text("Монстры возвращаются после отдыха поляны. Контракты можно повторять; награда только за подтверждённые победы.")
			for kind in ExpeditionState.HUNTS:
				var task:Dictionary=ExpeditionState.HUNTS[kind]
				var progress:Dictionary=state.contracts[kind]
				hud.add_row(task.title,"%d/%d · %d XP · %d золота · выполнено %d"%[progress.count,task.need,task.xp,task.gold,progress.completed],"Забрать" if progress.active else "Принять",("hunt_claim:" if progress.active else "hunt_accept:")+kind,progress.active and int(progress.count)<int(task.need))
		"finish":
			hud.clear_service("Печать разрушена!")
			hud.add_text("Открылась дорога в Речную Гавань. За городом лес, шахта и закрытые ворота Железного Дозора. Вернуться в катакомбы можно через дорожный знак.")
			hud.add_action("Выйти на дорогу в Речную Гавань","travel:frontier")
			hud.add_action("Открыть рюкзак","inventory")
		"return_dungeon":
			hud.clear_service("Путь в катакомбы")
			hud.add_text("Вернуться к лагерю в катакомбах? Добыча и задания сохраняются.")
			hud.add_action("Вернуться","travel:dungeon")
		"map":
			hud.clear_service("Атлас и журнал")
			var cell:=ExpeditionDungeon.world_cell(player.position)
			hud.add_text("Твоя позиция: "+str(cell.x)+", "+str(cell.y)+" · север на верхней стороне карты.")
			if state.region=="interior":
				hud.add_text(ExpeditionInteriorRoutes.title(state.interior_origin,state.interior_kind)+" · выход на улицу у входной двери.")
			elif ExpeditionRaidRoutes.RAIDS.has(state.region):
				hud.add_text(ExpeditionRaidRoutes.RAIDS[state.region].desc)
			elif ExpeditionRealms.REALMS.has(state.region):
				var realm:Dictionary=ExpeditionRealms.REALMS[state.region]
				hud.add_text(realm.name+" · "+realm.story)
				for site in realm.sites:
					var known:bool=state.realm_progress[state.region].sites.has(site)
					var captions:Dictionary=ExpeditionUnderworld.UNDER_LABELS if state.region=="underworld" else ExpeditionUndersea.SEA_LABELS if state.region=="undersea" else ExpeditionSkyrealm.SKY_LABELS
					hud.add_text(str(captions[site])+" · "+("исследовано" if known else "не исследовано"),16)
			elif state.region=="moonwood":
				hud.add_text("Лунолесье · староста (8,14), храм (31,14), обратная дорога (2,14). Места %d/3."%state.moon_sites.size())
			elif state.region=="obsidian":
				hud.add_text("Обсидиановый храм · привратники %d/2, дракон %s."%[int(state.enemy_hp.obsidian_guard==0)+int(state.enemy_hp.obsidian_mage==0),"повержен" if state.enemy_hp.obsidian_dragon==0 else "жив"])
			elif state.region=="highlands":
				hud.add_text("Северный перевал · путь в Лунолесье (42,16), мост (22,16). Орлиная площадка (10,7), каскад (18,9), Круг Великана (34,24).")
			elif state.region=="wilds":
				hud.add_text("Лесные угодья · 244 × 172 м. Развилка домой/в Гавань (3,14), перевал (58,19; уровень 3). Эрвин (5,14). Кряж (43,7), карьер (52,6), долина (36,36). Участки строительства x38–53/y13–27 и x8–25/y29–38.")
				for kind in ExpeditionState.HUNTS:
					var task:Dictionary=state.contracts[kind]
					hud.add_text(ExpeditionState.HUNTS[kind].title+" · "+str(task.count)+"/"+str(ExpeditionState.HUNTS[kind].need)+" · завершено "+str(task.completed))
			elif state.region=="frontier":
				hud.add_text("Речная Гавань (3,10) — дорога на восток — Железный Дозор (21,10). Выходы: катакомбы (2,10), лес (2,9).")
				hud.add_text("Доска гильдий (6,8). Мастера: Рута (10,9), Яромир (9,12), Селена (11,11), Марта (5,9).")
				hud.add_text("Север: шахта (15,4), серая руда (16,3), голем (15,5).
Юг: серебролист (10,14).")
				hud.add_text("Профессии: кузнец "+str(state.smith_stage)+"/2, травница "+str(state.herb_stage)+"/2.
Ворота: "+("открыты" if state.city_unlocked() else "закрыты")+" · Награда Дозора: "+("получена" if state.city_reward else "не получена"))
				for profession_role in ExpeditionCrafting.MENTORS:
					hud.add_text(state.crafting.status_line(profession_role),16)
			elif state.region=="crypt":
				hud.add_text("Крипта: надписи "+str(state.deep_clues.size())+"/3 · руны "+str(state.deep_runes)+"/3 · стражи "+str(int(state.enemy_hp.shade==0)+int(state.enemy_hp.reaver==0))+"/2 · Сердце "+("очищено" if state.deep_reward!="" else "не очищено"))
				hud.add_text("Врата в центре (8,8). Архивариус у лагеря.")
			else:
				hud.add_text("Катакомбы. Найди старинный сундук и победи стража печати. У лагеря: выход в Гавань (3,3), выход в лес (2,3). Северные врата — печать сюжета.")
			var waypoints:Dictionary={}
			for entry in dungeon.interactables:
				if entry.id in ["enter_wilds","exit_wilds","enter_highlands","exit_highlands","enter_harbour","return_dungeon","return_frontier","enter_crypt","exit","city_gate","guild_board","magic_altar","enter_moonwood","exit_moonwood","enter_obsidian","exit_obsidian","obsidian_relic","moon_guide"] or entry.id in ExpeditionCrafting.ROLES or entry.id.begins_with("waystone:") or entry.id.begins_with("realm_gate:") or entry.id in ["realm_guide","exit_undersea","exit_skyrealm","exit_underworld"] or entry.id.begins_with("visit_undersea:") or entry.id.begins_with("visit_skyrealm:") or entry.id.begins_with("visit_underworld:") or entry.id.begins_with("raid_gate:") or entry.id.begins_with("temple_") or entry.id.begins_with("fort_") or entry.id in ["exit_seal_temple","exit_legion_fort","exit_interior","tavern_keeper","tavern_food","innkeeper","inn_rest","shop_counter","merchant"] or entry.id.begins_with("interior_door:"):
					waypoints[ExpeditionDungeon.world_cell(entry.pos)]=str(entry.title)
			hud.add_map(dungeon.grid,cell,waypoints)
			hud.add_action("Журнал дальних царств","realm_journal")
			hud.add_action("Подземелья и штурмы","raid_journal")
			hud.add_action("Таверны, гостиницы и лавки","interior_journal")
			hud.add_text("Сеть путевых камней · %d/%d настроено"%[state.waystones.size(),ExpeditionWaystones.STONES.size()],18)
			for stone_id in ExpeditionWaystones.STONES:
				var stone:Dictionary=ExpeditionWaystones.STONES[stone_id]
				hud.add_text(stone.name+" · "+("настроен" if state.waystones.has(stone_id) else "не открыт")+" · (%d,%d)"%[stone.cell.x,stone.cell.y],15)
			for profession_role in ExpeditionCrafting.MENTORS:
				if state.crafting.stage(profession_role)!=1:continue
				var lesson:Dictionary=ExpeditionCrafting.MENTORS[profession_role]
				var trial:Dictionary=ExpeditionCrafting.RECIPES[lesson.recipe]
				var gathered:PackedStringArray=[]
				for ingredient in trial.need:
					gathered.append(ExpeditionState.ITEMS[ingredient].name+" "+str(state.quantity(ingredient))+"/"+str(trial.need[ingredient]))
				hud.add_text("Урок · "+lesson.name+" · "+" · ".join(gathered)+" · "+lesson.place,16)
			for mission in state.guilds.tracked(state):hud.add_text(mission,16)
			hud.add_action("Журнал гильдий","guild_journal")
		"frontier_captain":
			hud.clear_service("Лиара · Речная Гавань")
			hud.add_text("«По старой дороге можно дойти до Железного Дозора. В шахте пробудился рудный голем. Разрушь печать катакомб, научись работать у Борина и победи голема, чтобы восточный город открыл врата. Элина научит травничеству».")
			hud.add_text("Кузнечное дело: "+str(state.smith_stage)+"/2 · Голем: "+("побеждён" if state.enemy_hp.golem==0 else "жив"))
		"smith":
			hud.clear_service("Борин · обучение кузнечному делу")
			hud.add_text("«Я выдам первую кирку. Добудь три куска серой руды в шахте. Из них выплавим и выкуем молот ученика. Путь к шахте начинается на север от дороги».")
			if state.smith_stage==0:
				hud.add_action("Стать учеником кузнеца","smith_accept")
			elif state.smith_stage==1:
				hud.add_row("Молот ученика","Серая руда "+str(state.quantity("gray_ore"))+"/3 · +8 атака","Выковать","smith_craft",state.quantity("gray_ore")<3)
			else:
				hud.add_text("✓ Обучение завершено. Молот находится в рюкзаке.")
			artisan_catalog("smith")
			draw_profession("smith")
		"herbalist":
			hud.clear_service("Элина · обучение травничеству")
			hud.add_text("«Я выдам нож травника. На юге от дороги растёт серебролист. Собери три стебля; я научу тебя готовить настой. После задания Эйра станет постоянной спутницей».")
			if state.herb_stage==0:
				hud.add_action("Начать обучение","herb_accept")
			elif state.herb_stage==1:
				hud.add_row("Настой серебролиста","Серебролист "+str(state.quantity("silverleaf"))+"/3 · два лечебных зелья","Приготовить","herb_craft",state.quantity("silverleaf")<3)
			else:
				hud.add_text("✓ Обучение завершено.")
			artisan_catalog("herbalist")
			draw_profession("herbalist")
		"leatherworker","woodworker","jeweler","cook":
			hud.clear_service(ExpeditionCrafting.ROLE_NAMES[id])
			draw_profession(id)
			artisan_catalog(id)
		"enter_crypt":
			hud.clear_service("Крипта Забытых")
			hud.add_text("За городом лежит закрытая усыпальница: надписи, ловушки и Владыка Забытых. До входа нужно получить награду коменданта.")
			hud.add_action("Войти в крипту","travel:crypt",not state.can_travel("crypt"))
		"return_frontier":
			hud.clear_service("Путь к Железному Дозору")
			hud.add_action("Вернуться в город","travel:frontier")
		"archivist":
			hud.clear_service("Илейн · архивариус")
			hud.add_text("«Найди три древних надписи в западных комнатах. Сложи руны в правильном порядке, победи Тень и Жнеца — тогда врата Владыки откроются. За Сердце крипты выбери один дар».")
			if not state.deep_quest:
				hud.add_action("Принять поручение","accept_deep")
			else:
				hud.add_text("Подсказки "+str(state.deep_clues.size())+"/3 · Руны "+str(state.deep_runes)+"/3")
		"clue:dawn":
			hud.clear_service("Надпись · Рассвет")
			hud.add_text("«Первым свет коснулся пустоты; за ним потекли реки». Подсказка добавлена в журнал.")
		"clue:river":
			hud.clear_service("Надпись · Река")
			hud.add_text("«Воды омыли скалу, но не были прежде света». Подсказка добавлена в журнал.")
		"clue:stone":
			hud.clear_service("Надпись · Камень")
			hud.add_text("«Последним камень принял печать, когда свет и воды встретились». Подсказка добавлена в журнал.")
		"deep_altar":
			hud.clear_service("Руны Забытых")
			hud.add_text("Надписи "+str(state.deep_clues.size())+"/3 · Верная цепочка "+str(state.deep_runes)+"/3 · Ошибки "+str(state.deep_attempts)+"/3. После трёх ошибок отдохни в убежище.")
			for k in ExpeditionState.RUNE_ORDER:
				if state.deep_clues.has(k):
					hud.add_text({"dawn":"Свет прежде воды.","river":"Вода после света, до камня.","stone":"Камень завершает цепь."}[k])
				hud.add_action("Руна "+{"dawn":"Рассвета","river":"Реки","stone":"Камня"}[k],"rune:"+k,not state.deep_quest or state.deep_clues.size()!=3 or state.deep_runes==3 or state.deep_attempts>=3)
		"deep_core":
			hud.clear_service("Сердце крипты")
			hud.add_text("Выбери один дар. Второй станет недоступен. Победа над Владыкой обязательна.")
			for k in ["deep_mail","deep_edge"]:
				hud.add_row(ExpeditionState.ITEMS[k].name,ExpeditionState.ITEMS[k].desc,"Выбрать","deep_reward:"+k,state.deep_reward!="" or state.enemy_hp.lich!=0)
			if state.deep_reward!="":
				hud.add_text("Получено: "+ExpeditionState.ITEMS[state.deep_reward].name)
		"resident","resident2","resident3":
			hud.clear_service(str(dungeon.npcs[id].title))
			hud.add_text("«В Гавани свои заботы. Кузнец изобретает новое железо, травница экспериментирует с настоями. Заглядывай к торговцам, когда проходит время»." if id!="resident3" else "«За городом лежит крипта. Не каждому путнику дозволено туда войти».")
			hud.add_text("Мир живёт своим временем: "+state.clock_label())
		"ironwatch":
			hud.clear_service("Тарен · Железный Дозор")
			hud.add_text("«Ты открыл дорогу между нашими городами. Прими доспех Дозора и награду за очищение шахты».")
			hud.add_action("Получить доспех, 40 золота и 55 опыта","claim_city",not state.city_unlocked() or state.city_reward)
		_:
			hud.close_service()


func open_cloud()->void:
	if started and not state.active_enemy.is_empty():
		hud.notify("Личный кабинет доступен после боя.")
		return
	panel_id="cloud"
	cloud_pending_code=""
	cloud_pending_slot=0
	if started:player.lock_controls(true)
	draw_cloud()
	if cloud.token!="" and not cloud.busy:
		cloud_request_status("Проверяю сеанс и облачные слоты…")
		cloud.refresh()

func cloud_request_status(text:String)->void:
	if hud.service_open and panel_id=="cloud":
		hud.cloud_feedback(text)

func draw_cloud(message:String="")->void:
	if panel_id!="cloud":
		return
	hud.show_cloud(cloud.account,cloud.slots,cloud.issued_key,cloud.token!="",cloud.busy,message)

func cloud_action(id:String)->void:
	if not hud.service_open or panel_id!="cloud" or cloud.busy:return
	if id=="cloud_register":
		if is_instance_valid(hud.cloud_name):
			if not cloud.register(hud.cloud_name.text):
				cloud_request_status("Введи имя от 1 до 32 символов.")
			else:cloud_request_status("Создаю аккаунт…")
	elif id=="cloud_login":
		if is_instance_valid(hud.cloud_key):
			if not cloud.login(hud.cloud_key.text):
				cloud_request_status("Вставь полный ключ SEAL3D-…")
			else:cloud_request_status("Проверяю ключ…")
	elif id=="cloud_refresh":
		if cloud.refresh():cloud_request_status("Обновляю слоты…")
	elif id=="cloud_key_saved":
		cloud.issued_key=""
		draw_cloud("Ключ убран с экрана. Храни его в надёжном месте.")
	elif id=="cloud_logout":
		if cloud.logout():cloud_request_status("Завершаю сеанс…")
	elif id=="cloud_forget":
		cloud.set_session("")
		draw_cloud("Сеанс удалён на этом устройстве.")
	elif id.begins_with("cloud_save:"):
		var slot:=int(id.get_slice(":",1))
		if slot<1 or slot>4:return
		var source:=state if started else ExpeditionSave.load_saved()
		var code:=ExpeditionSave.portable_code(source)
		if code.is_empty():
			cloud_request_status("Нет доступного одиночного сохранения.")
			return
		var row:Dictionary={}
		for entry in cloud.slots:
			if typeof(entry)==TYPE_DICTIONARY and int(entry.get("slot",0))==slot:row=entry
		if row.is_empty():return
		cloud_pending_slot=slot
		cloud_pending_revision=int(row.get("revision",0))
		cloud_pending_code=code
		hud.cloud_confirmation("Записать локальный поход в облачный слот "+str(slot)+"? "+("Прежняя версия слота будет заменена." if cloud_pending_revision>0 else "Слот пока пуст."),"cloud_confirm_save")
	elif id=="cloud_confirm_save":
		if cloud_pending_slot>0 and cloud_pending_code!="":
			if cloud.upload(cloud_pending_slot,cloud_pending_revision,cloud_pending_code):
				cloud_pending_code=""
				cloud_request_status("Сохраняю облачный резерв…")
	elif id.begins_with("cloud_get:"):
		var slot:=int(id.get_slice(":",1))
		if cloud.download(slot):cloud_request_status("Загружаю резерв…")
	elif id=="cloud_confirm_load":
		if cloud_pending_code=="" or not save_enabled:return
		var next:=ExpeditionSave.from_portable(cloud_pending_code)
		if next==null or not ExpeditionSave.save(next):
			cloud_request_status("Сохранение не записано. Локальный поход не заменён.")
			return
		cloud_pending_code=""
		hud.close_service()
		start(next)
		hud.notify("Поход восстановлен из облака у безопасного лагеря.")
	elif id=="cloud_delete":
		hud.cloud_delete_form()
	elif id=="cloud_confirm_delete":
		if is_instance_valid(hud.cloud_key):
			if cloud.delete_account(hud.cloud_key.text):
				cloud_request_status("Удаляю аккаунт и облачные слоты…")
			else:cloud_request_status("Для удаления нужен полный ключ.")
	elif id=="cloud_cancel":
		cloud_pending_code=""
		cloud_pending_slot=0
		draw_cloud()

func cloud_completed(op:String,status:int,data:Dictionary)->void:
	if not hud.service_open or panel_id!="cloud":
		return
	if not data.get("ok",false):
		draw_cloud(ExpeditionCloudAccount.error_text(str(data.get("error","server_error"))))
		if str(data.get("error",""))=="stale_save" and cloud.token!="":
			cloud.refresh()
		return
	if op in ["register","login"]:
		draw_cloud("Аккаунт создан. Сохрани ключ!" if op=="register" else "Вход выполнен.")
		cloud.refresh()
	elif op=="me":
		draw_cloud("Облачные слоты готовы.")
	elif op=="logout":
		draw_cloud("Сеанс отозван.")
	elif op=="delete":
		draw_cloud("Аккаунт и облачные слоты удалены. Локальный поход сохранён.")
	elif op.begins_with("put:"):
		draw_cloud("Облачное сохранение записано.")
		cloud.refresh()
	elif op.begins_with("get:"):
		var code:Variant=data.get("code")
		if typeof(code)!=TYPE_STRING:
			draw_cloud("Слот пуст.")
			return
		var next:=ExpeditionSave.from_portable(str(code))
		if next==null:
			draw_cloud("Этот резерв повреждён или несовместим. Локальный поход не изменён.")
			return
		cloud_pending_code=str(code)
		hud.cloud_confirmation("В облаке: %s, уровень %d. Заменить локальный поход и начать у безопасного лагеря?"%[next.hero_name,next.level],"cloud_confirm_load")

func spawn_realm_gate()->void:
	for id in ExpeditionRealms.REALMS:
		var q:Dictionary=ExpeditionRealms.REALMS[id]
		if q.origin!=state.region:continue
		var cell:Vector2i=q.cell
		if not dungeon.grid.is_in_boundsv(cell) or dungeon.grid.is_point_solid(cell):continue
		var pos:=ExpeditionDungeon.cell_position(cell);pos.y=dungeon.ground_height(pos)
		var root:=MeshFactory.pivot(dungeon,pos)
		root.name="RealmGate_"+id
		var stone:=MeshFactory.material(Color("#463635") if id=="underworld" else Color("#71818a") if id=="undersea" else Color("#b2ad90"),.85)
		var gleam:=MeshFactory.glow(Color("#e79a56") if id=="underworld" else Color("#59bbd1") if id=="undersea" else Color("#ded7a5"),.8)
		MeshFactory.cylinder(root,1.3,1.4,.15,Vector3(0,.075,0),stone)
		for i in range(13):
			var angle:=PI*float(i)/12.
			var loc:=Vector3(cos(angle)*1.46,sin(angle)*2.65+.15,0)
			MeshFactory.box(root,Vector3(.51,.46,.60),loc,stone,Vector3(0,0,angle-PI/2))
			MeshFactory.sphere(root,.065,loc+Vector3(0,0,-.34),gleam)
		MeshFactory.sphere(root,.16,Vector3(0,2.82,-.38),gleam)
		dungeon.marker(root,"Пепельные врата" if id=="underworld" else "Врата приливов" if id=="undersea" else "Алтарь Крыльев",3.1)
		dungeon.interactables.append({"id":"realm_gate:"+id,"pos":pos,"title":"Пепельные врата" if id=="underworld" else "Врата приливов" if id=="undersea" else "Алтарь Крыльев"})

func at_realm_object(id:String)->bool:
	if not started:return false
	for entry in dungeon.interactables:
		if entry.id!=id:continue
		var pos:Vector3=entry.pos
		return Vector2(player.position.x-pos.x,player.position.z-pos.z).length()<=2.35 and absf(player.position.y-pos.y)<2.1 and visible_between(pos)
	return false

func draw_realm_journal()->void:
	hud.clear_service("Небесное, Водное и Подземное царства")
	for id in ExpeditionRealms.REALMS:
		var q:Dictionary=ExpeditionRealms.REALMS[id]
		var p:Dictionary=state.realm_progress[id]
		hud.add_text(q.name+" · "+q.quest,22)
		hud.add_text("Вход: "+("Крипта Забытых" if id=="underworld" else "Лунолесье" if id=="undersea" else "Северный перевал")+" (%d,%d) · уровень %d"%[q.cell.x,q.cell.y,q.min])
		hud.add_text("Квест: "+("не начат" if p.stage==0 else "собери материалы" if p.stage==1 else "доступ получен; надень "+ExpeditionState.ITEMS[q.item].name))
		if p.stage==2:hud.add_text("Стражи %d/3 · святилища %d/%d · босс %s · %s"%[p.kills,p.sites.size(),q.sites.size(),"побеждён" if p.boss else "жив","награда получена" if p.hunt==2 else "награда ещё не получена"])

func draw_realm_gate(id:String)->void:
	if not ExpeditionRealms.REALMS.has(id):return
	var q:Dictionary=ExpeditionRealms.REALMS[id]
	var p:Dictionary=state.realm_progress[id]
	hud.clear_service(q.quest+" · "+q.name)
	if not at_realm_object("realm_gate:"+id) or not waystone_safe():
		hud.add_text("Подойди к вратам вне боя.");return
	if not ExpeditionRealms.prereq(state,id):
		hud.add_text("Требуется уровень %d · "%q.min+("заверши Крипту и получи награду." if id=="underworld" else "открой нужный регион."));return
	hud.add_text("Пепельная печать защищает от жара глубин. С её помощью можно пройти в Подземное царство." if id=="underworld" else "Древние мастера создали жемчужину, с которой можно дышать под водой." if id=="undersea" else "Ветры признают только носителя зачарованных крыльев. Собери материалы, получи их и надень в рюкзаке.")
	if p.stage==0:
		hud.add_action("Принять поручение","realm_accept:"+id)
	elif p.stage==1:
		for ingredient in q.need:hud.add_text(ExpeditionState.ITEMS[ingredient].name+" · %d/%d"%[state.quantity(ingredient),q.need[ingredient]])
		hud.add_text("Руду можно купить у торговца, серую руду добыть в шахте Гавани, осколок — в морозных жилах на перевале." if id=="underworld" else "Лунные духи оставляют кристаллы. Травы и серебролист растут в Лесных угодьях." if id=="undersea" else "Морозные духи и жилы дают осколки, бараны — рога. Древесину можно купить в Гавани или собрать в Лесных угодьях.",15)
		hud.add_action("Завершить ритуал","realm_unlock:"+id,not ExpeditionRealms.ready(state,id))
	else:
		hud.add_text(ExpeditionState.ITEMS[q.item].name+" · "+("надето" if state.accessory==q.item else "в рюкзаке, но не надето"))
		if state.accessory!=q.item:hud.add_action("Надеть "+ExpeditionState.ITEMS[q.item].name,"realm_equip:"+id)
		hud.add_action("Спуститься в Подземье" if id=="underworld" else "Погрузиться под воду" if id=="undersea" else "Расправить крылья и взлететь","realm_enter:"+id,not state.can_travel(id))

func draw_realm_guide()->void:
	var id:=state.region
	var q:Dictionary=ExpeditionRealms.REALMS[id]
	var p:Dictionary=state.realm_progress[id]
	hud.clear_service("Ардрах · Царь Подземья" if id=="underworld" else "Нерей · Хранитель глубин" if id=="undersea" else "Аэлис · Хранительница небес")
	hud.add_text(q.story)
	hud.add_text("Стражи %d/3 · места %d/%d · босс %s"%[p.kills,p.sites.size(),q.sites.size(),"побеждён" if p.boss else "жив"])
	if p.hunt==0:hud.add_action("Принять поручение","realm_hunt:"+id)
	elif p.hunt==1:hud.add_action("Получить "+ExpeditionState.ITEMS[q.reward].name+" · 80 золота · 180 XP","realm_claim:"+id,not ExpeditionRealms.hunt_ready(state,id))
	else:hud.add_text("Царство благодарит тебя. Награда получена.")

func handle_realm(action_id:String)->void:
	var id:=action_id.get_slice(":",1)
	if not ExpeditionRealms.REALMS.has(id) or not waystone_safe():return
	var q:Dictionary=ExpeditionRealms.REALMS[id]
	var op:=action_id.get_slice(":",0)
	if op in ["realm_hunt","realm_claim"]:
		if panel_id!="realm_guide" or state.region!=id or not at_realm_object("realm_guide"):return
		var done:=ExpeditionRealms.hunt_accept(state,id) if op=="realm_hunt" else ExpeditionRealms.claim(state,id)
		if done:persist_silent();sfx.play("loot")
		draw_realm_guide()
		return
	if panel_id!="realm_gate:"+id or state.region!=q.origin or not at_realm_object(panel_id):return
	if op=="realm_enter":
		if not state.can_travel(id):return
		var animate:=DisplayServer.get_name()!="headless" and is_instance_valid(travel_overlay)
		realm_travel_busy=true
		if animate:
			player.lock_controls(true)
			player.wing_ascent=id=="skyrealm"
			sfx.play("transition")
			if id=="skyrealm":
				hud.close_service()
				var rise:=create_tween()
				rise.tween_property(player,"position:y",player.position.y+2.7,.58).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
				await rise.finished
			if not await travel_overlay.begin(q.name,"Спуск в глубины" if id=="underworld" else "Погружение" if id=="undersea" else "Полёт на крыльях"):
				realm_travel_busy=false;player.wing_ascent=false;player.lock_controls(false)
				return
		if state.travel(id):
			hud.close_service();start(state);persist_silent()
		if animate:
			player.lock_controls(true)
			await travel_overlay.finish()
			player.lock_controls(background_paused or hud.service_open)
		realm_travel_busy=false
		return
	var done:=false
	if op=="realm_accept":done=ExpeditionRealms.accept(state,id)
	elif op=="realm_unlock":done=ExpeditionRealms.unlock(state,id)
	elif op=="realm_equip":
		done=state.equip(q.item)
		if done:player.set_realm_wings(state.accessory=="sky_wings")
	if done:persist_silent();sfx.play("rune")
	draw_realm_gate(id)

var oath_pending:String=""
func draw_attributes()->void:
	var b:=ExpeditionKingdoms.breakdown(state.kingdom_id,state.class_id,state.profession_attributes())
	hud.add_text("Характеристики · база + класс + царство + профессии + развитие",20,Color("#d6c498"))
	for key in ExpeditionKingdoms.ATTRIBUTES:
		hud.add_text("%s %d  ·  10 + %d + %d + %d + %d"%[ExpeditionKingdoms.ATTRIBUTE_NAMES[key],state.attributes()[key],b.class[key],b.kingdom[key],b.professions[key],state.attribute_training[key]],16)
	hud.add_text("Сила: атака · ловкость: запас выносливости и бег · интеллект: мана · зоркость: точность D20.",15)
	if state.kingdom_id==ExpeditionKingdoms.UNBOUND:hud.add_text("Старый герой ещё не присягнул. Новые бонусы вступят в силу после выбора царства.",15)

func draw_kingdoms()->void:
	hud.clear_service("Перемирие Четырёх Печатей")
	for paragraph in ExpeditionKingdoms.PROLOGUE:hud.add_text(paragraph,16)
	if state.kingdom_id==ExpeditionKingdoms.UNBOUND:
		hud.add_text("Выбор царства окончателен для этого героя. Дороги в другие царства останутся открыты после выполнения их собственных квестов.",17)
		for id in ExpeditionKingdoms.FACTIONS:
			var info:Dictionary=ExpeditionKingdoms.KINGDOMS[id]
			hud.add_text(info.name+" · "+info.order,20,Color(info.color))
			hud.add_text(info.brief+" · "+ExpeditionKingdoms.format_bonuses(info.bonus),15)
			hud.add_action("Изучить присягу","kingdom_preview:"+id)
		if ExpeditionKingdoms.valid_kingdom(oath_pending):
			var info:Dictionary=ExpeditionKingdoms.KINGDOMS[oath_pending]
			hud.add_text(info.oath,19,Color(info.color))
			hud.add_action("Подтвердить присягу "+info.name,"kingdom_choose:"+oath_pending)
	else:
		var info:Dictionary=ExpeditionKingdoms.KINGDOMS[state.kingdom_id]
		hud.add_text(info.name+" · "+info.order,22,Color(info.color))
		hud.add_text(info.motto,18)
		draw_attributes()
		hud.add_text("Первое поручение армии",21)
		match state.kingdom_id:
			"earth":hud.add_text("Охрана торговых путей: одолей 3 лесных волков. %d/3"%state.kingdom_order.kills)
			"sky":hud.add_text("Разведка земель: исследуй 2 достопримечательности Лесных угодий. %d/2"%mini(2,state.field_discoveries.size()))
			"water":hud.add_text("Походная лечебница: доставь 3 лунные травы. %d/3"%mini(3,state.quantity("herb")))
			"underworld":hud.add_text("Снабжение кузницы: доставь 3 железной руды. %d/3"%mini(3,state.quantity("ore")))
		hud.add_action("Награда получена" if state.kingdom_order.claimed else "Отчитаться · 60 XP и 25 золота","kingdom_claim",not state.kingdom_order_ready())
		hud.add_text("В дальнейшем посланники будут вести к тайне пропавшего Земного короля.")
func handle_kingdom(id:String)->void:
	if panel_id!="kingdoms" or not waystone_safe():return
	var op:=id.get_slice(":",0);var choice:=id.get_slice(":",1)
	if op=="kingdom_preview" and ExpeditionKingdoms.can_choose(state.kingdom_id,choice):
		oath_pending=choice
	elif op=="kingdom_choose" and choice==oath_pending and state.choose_kingdom(choice):
		oath_pending="";player.max_stamina=state.stamina_limit();player.sprint_bonus=state.sprint_modifier()
		persist_silent();sfx.play("rune")
	elif op=="kingdom_claim" and state.claim_kingdom_order():
		persist_silent();sfx.play("loot")
	draw_kingdoms()

func draw_adventures()->void:
	hud.clear_service("Журнал странствий · поручения и трофеи")
	hud.add_text("Выбери до двух поручений. Они не истекают: играй в своём темпе. Обновляй список только добровольно.")
	var board:=state.adventures
	var tier:=ExpeditionAdventureJournal.tier_for_level(state.level)
	for row in board.offers(tier):
		hud.add_text(row.title+" · "+row.category_name+" · "+str(row.tier),20,Color("#d6c498"))
		hud.add_text(row.desc+" · награда %d XP, %d золота"%[row.xp,row.gold],16)
		match row.status:
			"available":hud.add_action("Принять","adventure_accept:"+row.id,not board.can_accept(row.id,tier))
			"active":
				hud.add_text("Выполнено %d/%d"%[row.progress,row.need],16)
				hud.add_action("Отказаться от поручения","adventure_abandon:"+row.id)
			"ready":
				hud.add_action("Получить награду","adventure_claim:"+row.id,state.gold+int(row.gold)>100000)
			"claimed":hud.add_text("✓ Выполнено",16,Color("#83c8ad"))
	hud.add_action("Обновить список заданий","adventure_refresh",not board.can_refresh())
	hud.add_text("Коллекционные титулы",22)
	for trophy in board.trophies():
		hud.add_text(("✓ " if trophy.earned else "")+trophy.title+" · %d/%d"%[trophy.progress,trophy.need],16,Color("#83c8ad") if trophy.earned else Color("#bccecb"))
	hud.add_text("Последние приключения",22)
	for entry in board.completion_history():
		hud.add_text(entry.title+" · +%d XP · %d золота"%[entry.xp,entry.gold],15)

func handle_adventure(id:String)->void:
	if panel_id!="adventures" or not waystone_safe():return
	var board:=state.adventures
	var op:=id.split(":",true,1)
	var contract:String=op[1] if op.size()==2 else ""
	var done:=false
	match op[0]:
		"adventure_accept":done=board.accept(contract,ExpeditionAdventureJournal.tier_for_level(state.level))
		"adventure_abandon":done=board.abandon(contract)
		"adventure_refresh":done=board.refresh()
		"adventure_claim":
			var prize:=state.claim_adventure(contract)
			done=not prize.is_empty()
			if done:
				hud.notify("Поручение завершено · +%d XP · %d золота"%[prize.xp,prize.gold])
				sfx.play("loot")
	if done:persist_silent()
	draw_adventures()

var raid_hazard_time:=0.0
var raid_attacks:=0
var raid_hazard_center:=Vector3.ZERO
var raid_hazard_radius:=3.5

func spawn_raid_portal()->void:
	for id in ExpeditionRaidRoutes.RAIDS:
		var q:Dictionary=ExpeditionRaidRoutes.RAIDS[id]
		if q.origin!=state.region or not dungeon.grid.is_in_boundsv(q.cell) or dungeon.grid.is_point_solid(q.cell):continue
		var p:=ExpeditionDungeon.cell_position(q.cell);p.y=dungeon.ground_height(p)
		var arch:=ExpeditionEasternWorldStyle.gate(dungeon,p,0,.62,"underworld" if id=="legion_fort" else "")
		arch.name="RaidPortal_"+id
		dungeon.marker(arch,q.name,3.8)
		dungeon.interactables.append({"id":"raid_gate:"+id,"pos":p,"title":q.name})

func sync_raid(animated:bool=true)->void:
	if not ExpeditionRaidRoutes.RAIDS.has(state.region):return
	var area:=dungeon as ExpeditionWilds
	var specs:Array[Dictionary]=[]
	if state.region=="seal_temple":
		(dungeon as ExpeditionSealTemple).sync_temple(state.temple_record,animated)
		for id in ExpeditionSealTemple.MOB_CELLS:
			if state.valid_field_kind(id):specs.append({"id":id,"cell":ExpeditionSealTemple.MOB_CELLS[id]})
	else:
		(dungeon as ExpeditionLegionFort).sync_encounter(state.legion_run,animated)
		specs=state.legion_run.spawn_specs()
	for spec in specs:
		var exists:=false
		for mob in area.field_mobs:
			if mob.kind==spec.id and mob.live:exists=true;break
		if not exists and state.valid_field_kind(spec.id):
			var mob:=ExpeditionWildMob.new();area.add_child(mob);mob.setup(spec.id,spec.cell,area);area.field_mobs.append(mob)

func record_field_kill(kind:String)->bool:
	if not state.field_kill(kind):return false
	if not ExpeditionRaidRoutes.mob_region(kind).is_empty():
		if ExpeditionRaidRoutes.boss(kind):
			raid_hazard_time=0.
			if dungeon is ExpeditionSealTemple:dungeon.clear_telegraph()
		call_deferred("sync_raid")
	return true

func raid_kill_message(kind:String)->String:
	var mob:Dictionary=ExpeditionState.FIELD_MOBS[kind]
	return mob.name+" повержен · проверь цель подземелья" if not ExpeditionRaidRoutes.mob_region(kind).is_empty() else "%s повержен · +%d XP · добыча в рюкзаке"%[mob.name,mob.xp]

func raid_boss_response(mob:ExpeditionWildMob)->void:
	if not ExpeditionRaidRoutes.RAIDS.has(state.region) or raid_hazard_time>0.0:return
	if state.region=="legion_fort":
		var previous:=state.legion_run.pending.is_empty()
		var result:=state.legion_run.advance_boss_turn(ExpeditionDungeon.world_cell(player.position))
		if previous and not result.is_empty():
			raid_hazard_time=2.2
			(dungeon as ExpeditionLegionFort).sync_encounter(state.legion_run)
			hud.notify("Маршал готовит "+ExpeditionLegionEncounter.PATTERNS[int(result.pattern)].name+"! Уйди с красных клеток.")
			sfx.play("rune")
	else:
		raid_attacks+=1
		var enraged:=mob.health<int(ExpeditionState.FIELD_MOBS[mob.kind].hp)/2
		if raid_attacks%(2 if enraged else 3)==0:
			raid_hazard_center=player.position
			raid_hazard_center.y=dungeon.ground_height(raid_hazard_center)
			raid_hazard_radius=4.5 if enraged else 3.2
			raid_hazard_time=1.9
			(dungeon as ExpeditionSealTemple).show_telegraph(raid_hazard_center,raid_hazard_radius,0.,Color("#e47751"))
			hud.notify("Хранитель заряжает удар по площади. Отойди из круга!")
			sfx.play("rune")

func update_raid_hazards(delta:float,paused:bool)->void:
	if paused or raid_hazard_time<=0.0 or not ExpeditionRaidRoutes.RAIDS.has(state.region):return
	raid_hazard_time=maxf(0.,raid_hazard_time-delta)
	if state.region=="seal_temple":
		if state.temple_record.boss:
			raid_hazard_time=0.;(dungeon as ExpeditionSealTemple).clear_telegraph();return
		if raid_hazard_time>0:
			(dungeon as ExpeditionSealTemple).show_telegraph(raid_hazard_center,raid_hazard_radius,clampf(1.-raid_hazard_time/1.9,0.,1.),Color("#e47751"))
			return
	var damage:=0
	if raid_hazard_time>0:return
	if state.region=="legion_fort":
		var cell:=ExpeditionDungeon.world_cell(player.position)
		# Retreat from the boss room means the warning has not hit the hero;
		# choose a legal safe cell for the pure resolver if outside.
		if not state.legion_run.boss_cell_valid(cell):
			state.legion_run.pending.clear()
		else:
			var result:=state.legion_run.resolve_telegraph(cell,field_guard_time>0 or player.is_evading())
			damage=int(result.get("damage",0))
		(dungeon as ExpeditionLegionFort).sync_encounter(state.legion_run)
	else:
		(dungeon as ExpeditionSealTemple).clear_telegraph()
		if Vector2(player.position.x-raid_hazard_center.x,player.position.z-raid_hazard_center.z).length()<=raid_hazard_radius and not player.is_evading():
			damage=18 if field_guard_time<=0 else 8
	if damage>0:
		state.hp=maxi(0,state.hp-damage)
		hud.hit_feedback(damage);player.impact_recoil()
		hud.notify("Атака по площади · −%d HP"%damage);sfx.play("hurt")
		if state.hp==0:field_defeat();return
	else:hud.notify("Ты избежал атаки по площади.")
	persist_silent()

func draw_raid_panel(id:String)->void:
	if id=="raid_journal":
		hud.clear_service("Подземелья и штурмы")
		for raid in ExpeditionRaidRoutes.RAIDS:
			var q:Dictionary=ExpeditionRaidRoutes.RAIDS[raid]
			hud.add_text(q.name+" · уровень "+str(q.min),22)
			hud.add_text(q.desc+" · вход: "+("Речная Гавань" if raid=="seal_temple" else "Лесные угодья")+" (%d,%d)"%[q.cell.x,q.cell.y])
		hud.add_text("Храм: печати %d/3 · %s"%[state.temple_record.progress,"награда получена" if state.temple_record.claimed else "реликвия ждёт"])
		hud.add_text("Крепость: этап %d/3 · %s"%[state.legion_run.wave,"награда получена" if state.legion_run.reward!="" else "испытание ждёт"])
		return
	if id.begins_with("raid_gate:"):
		var raid:=id.get_slice(":",1)
		if not ExpeditionRaidRoutes.RAIDS.has(raid):return
		var q:Dictionary=ExpeditionRaidRoutes.RAIDS[raid]
		hud.clear_service(q.name);hud.add_text(q.desc)
		hud.add_action("Войти в подземелье","raid_enter:"+raid,not state.can_travel(raid) or not at_realm_object(id) or not waystone_safe())
		return
	if state.region=="seal_temple":
		var p:Dictionary=state.temple_record
		hud.clear_service("Храм трёх печатей")
		if id=="temple_guide":
			hud.add_text(ExpeditionTemplePuzzle.INTRO)
			hud.add_text("Печати %d/3 · страж %s"%[p.progress,"побеждён" if p.guard else "жив"])
		elif id.begins_with("temple_rune:"):
			var rune:=id.get_slice(":",1)
			hud.add_text(ExpeditionTemplePuzzle.NAMES.get(rune,"Алтарь"),22)
			hud.add_text(ExpeditionTemplePuzzle.clue(rune))
			hud.add_action("Зажечь печать","temple_activate:"+rune,p.boss or p.progress==3 or rune in ExpeditionTemplePuzzle.lit_runes(p))
		elif id=="temple_reward":
			hud.add_text("Талисман Трёх Печатей · 100 золота · 160 XP")
			hud.add_action("Забрать реликвию","temple_claim",not p.boss or p.claimed or state.gold>99900)
		return
	if state.region=="legion_fort":
		var run:=state.legion_run;var cell:=ExpeditionDungeon.world_cell(player.position)
		hud.clear_service("Крепость расколотого легиона")
		if id=="fort_guide":
			hud.add_text("Звони в колокола по мере продвижения. Сначала два легионера, потом оборона двора, затем маршал. На втором этапе используй печать щита и запас лекаря. В финале избегай красных клеток и пользуйся укрытиями.")
		elif id.begins_with("fort_bell:"):
			var wave:=int(id.get_slice(":",1))
			hud.add_text(ExpeditionLegionEncounter.TITLES.get(wave,"Колокол"))
			hud.add_action("Начать этап","fort_begin:"+str(wave),not run.can_begin(wave,cell))
		elif id.begins_with("fort_platform:"):
			var platform:=id.get_slice(":",1)
			hud.add_text("Два ослабленных удара" if platform=="shield" else "Восстановление до 24 HP")
			hud.add_action("Использовать","fort_use:"+platform,not run.can_use_platform(platform,cell,int(state.stats().hp)-state.hp))
		elif id=="fort_reward":
			hud.add_text("Выбери один трофей. Дополнительно 110 золота и 200 опыта.")
			for item in ExpeditionLegionEncounter.REWARDS:
				hud.add_row(ExpeditionState.ITEMS[item].name,ExpeditionState.ITEMS[item].desc,"Забрать","fort_claim:"+item,not run.can_claim(item,cell,state.gold<=99890 and state.quantity(item)==0))

func handle_raid(id:String)->void:
	var op:=id.get_slice(":",0);var arg:=id.get_slice(":",1)
	if op=="raid_enter":
		if not ExpeditionRaidRoutes.RAIDS.has(arg) or panel_id!="raid_gate:"+arg or not at_realm_object(panel_id) or not waystone_safe() or not state.can_travel(arg):return
		var q:Dictionary=ExpeditionRaidRoutes.RAIDS[arg]
		var animate:=DisplayServer.get_name()!="headless" and is_instance_valid(travel_overlay)
		if animate:
			player.lock_controls(true)
			if not await travel_overlay.begin(q.name,"Спуск в подземелье"):return
		if state.travel(arg):hud.close_service();start(state);persist_silent()
		if animate:
			player.lock_controls(true);await travel_overlay.finish();player.lock_controls(background_paused or hud.service_open)
		return
	if not at_realm_object(panel_id):return
	var done:=false
	if state.region=="seal_temple":
		if op=="temple_activate" and panel_id=="temple_rune:"+arg:
			var result:=state.temple_activate(arg)
			done=result.get("ok",false)
			if done:
				hud.notify("Неверный порядок. Печати погасли, попробуй снова." if result.reason=="wrong_order" else "Печать зажжена.")
		elif op=="temple_claim" and panel_id=="temple_reward":done=state.claim_temple()
	elif state.region=="legion_fort":
		var cell:=ExpeditionDungeon.world_cell(player.position)
		if op=="fort_begin" and panel_id=="fort_bell:"+arg and arg.is_valid_int():
			done=state.legion_run.begin_wave(int(arg),cell)
			if done:
				hud.close_service();panel_id="";player.lock_controls(false)
				hud.notify("Штурм начался!");sfx.play("transition")
		elif op=="fort_use" and panel_id=="fort_platform:"+arg:
			var result:=state.legion_run.use_platform(arg,cell,int(state.stats().hp)-state.hp)
			done=not result.is_empty()
			if done:
				if result.kind=="heal":state.hp+=int(result.amount)
				hud.notify(result.text);hud.close_service();panel_id="";player.lock_controls(false)
		elif op=="fort_claim" and panel_id=="fort_reward":done=state.claim_fort(arg,cell)
	if done:
		sync_raid();persist_silent();sfx.play("rune")
	if panel_id!="":draw_raid_panel(panel_id)

func spawn_interior_doors()->void:
	if not ExpeditionInteriorRoutes.BUILDINGS.has(state.region):return
	for kind in ExpeditionInteriorRoutes.KINDS:
		var q:Dictionary=ExpeditionInteriorRoutes.BUILDINGS[state.region][kind]
		var p:=ExpeditionDungeon.cell_position(q.cell);p.y=dungeon.ground_height(p)
		# Actual house doors are on the north facade, not across the path.
		p.z-=2.22
		var root:=MeshFactory.pivot(dungeon,p)
		root.name="InteriorDoor_"+kind
		var timber:=MeshFactory.material(Color("#714f39"),.84,0,dungeon.timber_tex)
		var gold:=MeshFactory.material(Color("#bd975b"),.48,.55)
		MeshFactory.box(root,Vector3(1.05,.34,.075),Vector3(0,2.38,-.045),timber)
		MeshFactory.box(root,Vector3(1.10,.035,.10),Vector3(0,2.57,-.06),gold)
		MeshFactory.box(root,Vector3(1.10,.035,.10),Vector3(0,2.19,-.06),gold)
		match kind:
			"tavern":
				MeshFactory.cylinder(root,.12,.1,.20,Vector3(0,2.37,-.13),gold)
				MeshFactory.sphere(root,.078,Vector3(.14,2.38,-.13),gold,Vector3(.55,1,.6))
			"inn":
				MeshFactory.box(root,Vector3(.55,.11,.08),Vector3(0,2.31,-.13),gold)
				MeshFactory.box(root,Vector3(.20,.17,.08),Vector3(-.18,2.42,-.13),gold)
			"shop":
				for i in range(3):MeshFactory.cylinder(root,.072,.072,.035,Vector3((i-1)*.14,2.37,-.12),gold,Vector3(PI/2,0,0))
		ExpeditionEasternFantasyArt.lantern(root,Vector3(.76,2.55,-.20),.55,false)
		dungeon.marker(root,q.title,2.9)
		dungeon.interactables.append({"id":"interior_door:"+kind,"pos":p,"title":q.title})

func draw_interior_panel(id:String)->void:
	if id=="interior_journal":
		hud.clear_service("Таверны, гостиницы и лавки")
		for region in ExpeditionInteriorRoutes.BUILDINGS:
			hud.add_text("Речная Гавань" if region=="frontier" else "Лунолесье",22)
			for kind in ExpeditionInteriorRoutes.KINDS:
				var q:Dictionary=ExpeditionInteriorRoutes.BUILDINGS[region][kind]
				hud.add_text("%s · дверь (%d,%d), с северной стороны дома"%[q.title,q.cell.x,q.cell.y])
		hud.add_text("Подойди к настоящей двери с вывеской, нажми E или «Действие» и войди.")
		return
	if id.begins_with("interior_door:"):
		var kind:=id.get_slice(":",1)
		if not ExpeditionInteriorRoutes.exists(state.region,kind):return
		hud.clear_service(ExpeditionInteriorRoutes.title(state.region,kind))
		hud.add_text("Внутри можно поесть, взять еду в дорогу." if kind=="tavern" else "Внутри можно снять комнату и отдохнуть." if kind=="inn" else "Внутри торговец продаёт и покупает вещи.")
		hud.add_action("Открыть дверь и войти","interior_enter:"+kind,not state.can_enter_interior(kind) or not at_realm_object(id) or not waystone_safe())
		return
	if state.region!="interior":return
	if id=="exit_interior":
		hud.clear_service("Выход на улицу")
		hud.add_action("Выйти из здания","travel:"+state.interior_origin,not at_realm_object(id))
		return
	hud.clear_service(ExpeditionInteriorRoutes.title(state.interior_origin,state.interior_kind))
	if id=="shop_counter" and state.interior_kind=="shop":
		open_panel("merchant");return
	if id in ["tavern_keeper","tavern_food"] and state.interior_kind=="tavern":
		var t:=state.stats()
		hud.add_text("Свежая еда · у тебя %d золота"%state.gold,20)
		for meal in ExpeditionInteriorRoutes.MENU:
			var price:int=ExpeditionInteriorRoutes.MENU[meal]
			var item:Dictionary=ExpeditionState.ITEMS[meal]
			hud.add_text(item.name+" · "+item.desc,18)
			hud.add_action("Поесть · %d золота"%price,"meal_eat:"+meal,state.gold<price or (state.hp>=t.hp and state.mp>=t.mp))
			hud.add_action("Взять с собой · %d золота"%price,"meal_buy:"+meal,state.gold<price or state.quantity(meal)>=99)
	elif id in ["innkeeper","inn_rest"] and state.interior_kind=="inn":
		hud.add_text("Своя комната и восемь часов отдыха. Здоровье, мана и силы спутников восстанавливаются.")
		hud.add_action("Снять комнату · %d золота"%ExpeditionInteriorRoutes.ROOM_PRICE,"inn_pay",state.gold<ExpeditionInteriorRoutes.ROOM_PRICE)

func handle_interior(id:String)->void:
	var op:=id.get_slice(":",0);var arg:=id.get_slice(":",1)
	if op=="interior_enter":
		if panel_id!="interior_door:"+arg or not state.can_enter_interior(arg) or not at_realm_object(panel_id) or not waystone_safe():return
		var title:=ExpeditionInteriorRoutes.title(state.region,arg)
		var animate:=DisplayServer.get_name()!="headless" and is_instance_valid(travel_overlay)
		if animate:
			player.lock_controls(true)
			if not await travel_overlay.begin(title,"Вход в здание"):return
		if state.enter_interior(arg):hud.close_service();start(state);persist_silent()
		if animate:player.lock_controls(true);await travel_overlay.finish();player.lock_controls(background_paused or hud.service_open)
		return
	if state.region!="interior" or not at_realm_object(panel_id):return
	var done:=false
	if op in ["meal_eat","meal_buy"] and panel_id in ["tavern_keeper","tavern_food"]:
		done=state.tavern_meal(arg,op=="meal_buy")
		if done:hud.notify("Ужин восстановил силы." if op=="meal_eat" else "Еда в рюкзаке.")
	elif id=="inn_pay" and panel_id in ["innkeeper","inn_rest"]:
		done=state.inn_rest()
		if done:
			player.stamina=player.max_stamina
			hud.notify("После отдыха ты полон сил.")
	if done:persist_silent();sfx.play("trade")
	draw_interior_panel(panel_id)
