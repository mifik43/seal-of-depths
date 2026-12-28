class_name ExpeditionMobileCombatHUD
extends Control
## Original lightweight touch arena. Geometry and icon artwork are authored
## here; actions are forwarded to exactly the same controller as desktop.
## No combat rules, loot, or state mutation live in this layer.
signal action_requested(id:String)

class Orb extends Control:
	signal activated
	var key:String=""
	var caption:String=""
	var enabled:bool=true
	var selected:bool=false
	var cooldown:float=0.0
	var duration:float=1.0
	var finger:int=-1
	var mouse_down:bool=false
	var tint:=Color("#d9c18d")
	func _ready()->void:
		mouse_filter=Control.MOUSE_FILTER_STOP
		focus_mode=Control.FOCUS_ALL
	func _has_point(point:Vector2)->bool:
		return point.distance_to(size*.5)<=minf(size.x,size.y)*.5
	func set_status(label:String,ready:bool,active:bool=false,left:float=0,total:float=1)->void:
		if caption==label and enabled==ready and selected==active and absf(left-cooldown)<.03 and duration==total:return
		caption=label;enabled=ready;selected=active;cooldown=maxf(0,left);duration=maxf(.01,total)
		queue_redraw()
	func activate()->void:
		if enabled and is_visible_in_tree():activated.emit()
	func release()->void:
		finger=-1;mouse_down=false;queue_redraw()
	func _gui_input(event:InputEvent)->void:
		# Touch uses its own finger, so the joystick, swipe and another button
		# work concurrently. Ignore only the duplicate emulated mouse event.
		if event is InputEventScreenTouch:
			if event.pressed and finger<0 and _has_point(event.position):
				finger=event.index
				activate()
				queue_redraw()
			elif not event.pressed and event.index==finger:release()
			accept_event()
		elif event is InputEventScreenDrag and event.index==finger:accept_event()
		elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT:
			if event.device!=InputEvent.DEVICE_ID_EMULATION:
				if event.pressed and _has_point(event.position):
					mouse_down=true
					activate()
				else:mouse_down=false
				queue_redraw()
			accept_event()
		elif event.is_action_pressed("ui_accept"):
			activate()
			accept_event()
	func _input(event:InputEvent)->void:
		if event is InputEventScreenTouch and not event.pressed and event.index==finger:release()
		elif event is InputEventMouseButton and not event.pressed and event.button_index==MOUSE_BUTTON_LEFT and mouse_down:release()
	func _notification(what:int)->void:
		if (what==NOTIFICATION_VISIBILITY_CHANGED and not is_visible_in_tree()) or what==NOTIFICATION_APPLICATION_FOCUS_OUT:release()
	func _draw()->void:
		var radius:=minf(size.x,size.y)*.5-2
		var center:=size*.5
		var color:=tint if enabled else Color("#667780")
		var down:=finger>=0 or mouse_down
		var background:=Color("#10213a").lerp(color,.20 if not down else .47)
		background.a=.90
		if selected:background=Color("#123c38").lerp(color,.34)
		draw_circle(center,radius+1,Color(.015,.021,.027,.75),true,-1,true)
		draw_circle(center,radius-1,background,true,-1,true)
		if enabled:
			draw_circle(center+Vector2(0,-radius*.15),radius*.69,Color(color.r,color.g,color.b,.12),true,-1,true)
			draw_arc(center,radius-8,-PI*.94,-PI*.06,36,color.lightened(.22),2.0,true)
		draw_arc(center,radius-4,0,TAU,48,color,3.0 if key=="attack" else 2.0,true)
		if selected:draw_arc(center,radius-8,0,TAU,48,Color("#94d4a0"),1.5,true)
		if cooldown>.025:
			draw_arc(center,radius-3,-PI*.5,-PI*.5+TAU*(1.0-clampf(cooldown/duration,0,1)),48,Color("#b7d9e7"),4.0,true)
		var mark:=center+Vector2(0,-radius*.18)
		var unit:=radius*.48
		glyph(mark,unit,color)
		var font:=ThemeDB.fallback_font
		var fontsize:=clampi(roundi(radius*.37),13,20)
		var width:=float(font.get_string_size(caption,HORIZONTAL_ALIGNMENT_LEFT,-1,fontsize).x)
		while width>radius*1.72 and fontsize>11:
			fontsize-=1
			width=font.get_string_size(caption,HORIZONTAL_ALIGNMENT_LEFT,-1,fontsize).x
		draw_string(font,center+Vector2(-width*.5,radius*.65),caption,HORIZONTAL_ALIGNMENT_LEFT,-1,fontsize,color.lightened(.13))
		if cooldown>=.8 and duration>=1.15:
			var remaining:=str(ceili(cooldown))
			var digits:=font.get_string_size(remaining,HORIZONTAL_ALIGNMENT_LEFT,-1,fontsize+3).x
			draw_circle(mark,radius*.48,Color(.025,.05,.07,.87),true,-1,true)
			draw_string(font,mark+Vector2(-digits*.5,float(fontsize)*.36),remaining,HORIZONTAL_ALIGNMENT_LEFT,-1,fontsize+3,Color("#e4f2ee"))
	func glyph(p:Vector2,u:float,c:Color)->void:
		var line_width:=maxf(2,u*.12)
		match key:
			"attack":
				if caption=="Выстрел":
					draw_arc(p-Vector2(u*.15,0),u*.82,-PI*.43,PI*.43,20,c,line_width,true)
					draw_line(p+Vector2(u*.19,-u*.72),p-Vector2(u*.25,0),c,line_width,true)
					draw_line(p-Vector2(u*.25,0),p+Vector2(u*.19,u*.72),c,line_width,true)
					draw_line(p-Vector2(u*.68,0),p+Vector2(u*.92,0),c,line_width,true)
					draw_polyline(PackedVector2Array([p+Vector2(u*.55,-u*.25),p+Vector2(u*.92,0),p+Vector2(u*.55,u*.25)]),c,line_width,true)
				else:
					for side in [-1,1]:
						draw_line(p+Vector2(side*u*.55,-u*.65),p+Vector2(-side*u*.55,u*.65),c,line_width*1.7,true)
						draw_line(p+Vector2(-side*u*.64,u*.30),p+Vector2(-side*u*.27,u*.67),c,line_width,true)
			"guard":
				draw_polyline(PackedVector2Array([p+Vector2(-u*.7,-u*.55),p+Vector2(0,-u*.82),p+Vector2(u*.7,-u*.55),p+Vector2(u*.55,u*.34),p+Vector2(0,u*.82),p+Vector2(-u*.55,u*.34),p+Vector2(-u*.7,-u*.55)]),c,line_width,true)
				draw_line(p-Vector2(0,u*.45),p+Vector2(0,u*.43),c,line_width,true)
			"skill","field_ability_1","field_ability_2":
				var points:=PackedVector2Array()
				for i in range(9):
					var a:=TAU*float(i)/8.0-PI/2
					points.append(p+Vector2(cos(a),sin(a))*u*(.87 if i%2==0 else .30))
				draw_polyline(points,c,line_width,true)
				if key!="skill":draw_circle(p,u*.10 if key.ends_with("1") else u*.18,c,true,-1,true)
			"dodge","run_toggle","retreat":
				var side:float=-1.0 if key=="retreat" else 1.0
				for i in range(2 if key!="retreat" else 1):
					var head:=p+Vector2(side*(float(i)*.45-.08)*u,0)
					draw_polyline(PackedVector2Array([head+Vector2(-side*u*.34,-u*.48),head+Vector2(side*u*.26,0),head+Vector2(-side*u*.34,u*.48)]),c,line_width,true)
			"potion","ether":
				if key=="potion":
					draw_line(p-Vector2(0,u*.64),p+Vector2(0,u*.64),c,line_width*2,true)
					draw_line(p-Vector2(u*.64,0),p+Vector2(u*.64,0),c,line_width*2,true)
				else:
					draw_polyline(PackedVector2Array([p-Vector2(0,u*.78),p+Vector2(u*.55,0),p+Vector2(u*.43,u*.48),p+Vector2(0,u*.69),p+Vector2(-u*.43,u*.48),p+Vector2(-u*.55,0),p-Vector2(0,u*.78)]),c,line_width,true)
			"target_lock":
				draw_arc(p,u*.56,0,TAU,24,c,line_width,true)
				for i in range(4):
					var v:=Vector2.from_angle(PI*.5*i)
					draw_line(p+v*u*.40,p+v*u*.88,c,line_width,true)
			"pet_tame":
				draw_circle(p+Vector2(0,u*.30),u*.35,c,true,-1,true)
				for i in range(3):draw_circle(p+Vector2((i-1)*u*.42,-u*.27-absf(i-1)*u*.05),u*.16,c,true,-1,true)
			_:
				draw_polyline(PackedVector2Array([p+Vector2(-u*.58,-u*.05),p+Vector2(0,-u*.73),p+Vector2(u*.58,-u*.05),p+Vector2(0,u*.73),p+Vector2(-u*.58,-u*.05)]),c,line_width,true)
				draw_circle(p,u*.13,c,true,-1,true)

const COLORS:=ExpeditionUIPalette.ACTION
const SHORT_SPELLS:={"whirl":"Вихрь","fortress":"Крепость","ice":"Лёд","meteor":"Метеор","arrow":"Стрела","windstep":"Шаг","renew":"Лечение","sanctuary":"Свет","mirror_ward":"Печать","star_step":"Шаг","amber_spark":"Разряд","moon_font":"Источник","ember_bolt":"Огонь","glacier_shard":"Мороз","storm_chain":"Гроза","light_mend":"Лечение","runic_aegis":"Оберег"}
var stick:ExpeditionMobileStick
var orbs:Dictionary={}
var menus:Dictionary={}
var stances:Dictionary={}
var fighting:bool=false
var field:bool=false
var bow:bool=false
var target_ready:bool=false
var has_target_lock:bool=false
var base_title:String=""
var base_detail:String=""
var target_title:String=""
var target_detail:String=""
var enemy_hp:int=-1
var enemy_max:int=1
var hero_name:String=""
var hero_level:int=1
var points:int=0
var gold:int=0
var hp:int=1
var max_hp:int=1
var mp:int=0
var max_mp:int=1
var xp:int=0
var max_xp:int=1
var stamina:float=100
var max_stamina:float=100
var notices:String=""
var notice_until:int=0
var notice_visible:bool=false
var spell_ready:Array[bool]=[true,true]
var base_attack_ready:bool=true
var base_skill_ready:bool=true
var base_potion_ready:bool=false
var base_ether_ready:bool=false
var potion_count:int=0
var ether_count:int=0
var skill_caption:String="Навык"
var recovery_peak:float=0.0
var previous_recovery:float=0.0
var stat_rect:=Rect2()
var target_rect:=Rect2()
var notice_rect:=Rect2()
var panel_style:StyleBoxFlat
var last_layout_size:=Vector2.ZERO

func build()->void:
	name="CompactCombatHUD"
	mouse_filter=Control.MOUSE_FILTER_IGNORE
	panel_style=StyleBoxFlat.new()
	panel_style.bg_color=Color(.025,.055,.12,.84)
	panel_style.set_corner_radius_all(10)
	panel_style.set_border_width_all(1)
	panel_style.border_color=Color(.34,.58,.74,.66)
	stick=ExpeditionMobileStick.new()
	stick.name="CompactJoystick"
	add_child(stick)
	stick.custom_minimum_size=Vector2(142,142)
	stick.edge_sprint_enabled=true
	stick.tooltip_text="Движение · потяни за край круга для бега"
	for key in COLORS:
		var orb:=Orb.new()
		orb.name="Touch_"+key
		orb.key=key
		orb.tint=Color(COLORS[key])
		orb.activated.connect(func():action_requested.emit(key))
		add_child(orb)
		orbs[key]=orb
	for pair in [["hero","Герой","menu:hero"],["inventory","Рюкзак","inventory"],["map","Карта","map"],["party","Отряд","menu:party"],["world","Мир","menu:world"],["system","Меню","menu:system"]]:
		var key:String=pair[0]
		var nav:=nav_button(str(pair[1]),str(pair[2]))
		nav.icon=ExpeditionUIPalette.icon(key,ExpeditionUIPalette.color(key))
		nav.expand_icon=true
		nav.add_theme_constant_override("icon_max_width",21)
		nav.vertical_icon_alignment=VERTICAL_ALIGNMENT_TOP
		nav.icon_alignment=HORIZONTAL_ALIGNMENT_CENTER
		ExpeditionUIPalette.paint(nav,ExpeditionUIPalette.color(key))
		for mode in ["normal","hover","pressed","hover_pressed","disabled","focus"]:
			var skin:=nav.get_theme_stylebox(mode) as StyleBoxFlat
			skin.content_margin_top=3;skin.content_margin_bottom=3
			skin.content_margin_left=4;skin.content_margin_right=4
		menus[key]=nav
	for pair in [["balanced","Баланс"],["assault","Натиск"],["defense","Защита"],["precision","Точность"]]:
		var key:String=pair[0]
		stances[key]=nav_button(str(pair[1]),"stance:"+key)
		stances[key].toggle_mode=true
	resized.connect(layout)
	set_process(true)
	layout()

func nav_button(label:String,id:String)->Button:
	var b:=Button.new()
	b.name=id.replace(":","_")
	b.text=label
	b.focus_mode=Control.FOCUS_NONE
	b.add_theme_font_size_override("font_size",15)
	for mode in ["normal","hover","pressed","disabled","hover_pressed"]:
		var style:=panel_style.duplicate() as StyleBoxFlat
		style.bg_color=Color(.16,.27,.25,.85) if mode in ["pressed","hover_pressed"] else Color(.045,.09,.13,.78)
		style.content_margin_left=4;style.content_margin_right=4
		style.content_margin_top=3;style.content_margin_bottom=3
		b.add_theme_stylebox_override(mode,style)
	b.pressed.connect(func():action_requested.emit(id))
	add_child(b)
	return b

func place(control:Control,at:Vector2,extent:Vector2)->void:
	control.position=at
	control.size=extent

func orb_at(key:String,center:Vector2,diam:float)->void:
	place(orbs[key],center-Vector2.ONE*diam*.5,Vector2.ONE*diam)

func layout()->void:
	if size.x<200 or size.y<200 or not is_instance_valid(stick):return
	if last_layout_size!=size:
		# A rotation moves every touch hit area. Existing pointers must be
		# released instead of carrying their old position into the new view.
		if last_layout_size!=Vector2.ZERO:release_inputs()
		last_layout_size=size
	var width:=size.x
	var height:=size.y
	var portrait:=height>width
	var margin:=12.0
	stat_rect=Rect2(margin,margin,205,94)
	var nav_w:=74.0
	var nav_h:=52.0 if portrait else 58.0
	var nav_cols:=3 if portrait else 6
	var count:=0
	for key in menus:
		var column:=count%nav_cols
		var row:=floori(float(count)/float(nav_cols))
		place(menus[key],Vector2(width-margin-nav_cols*(nav_w+4)+column*(nav_w+4),margin+row*(nav_h+4)),Vector2(nav_w,nav_h))
		count+=1
	count=0
	for key in stances:
		var column:=count%2 if portrait else count
		var row:=floori(float(count)/2.0) if portrait else 0
		place(stances[key],Vector2(width-margin-(2 if portrait else 4)*(nav_w+4)+column*(nav_w+4),margin+row*(nav_h+4)),Vector2(nav_w,nav_h))
		count+=1
	var target_left:=stat_rect.end.x+10
	var target_right:=width-margin-(nav_cols*(nav_w+4) if not fighting else 4*(nav_w+4))-10
	var target_width:=minf(400,width-2*margin if portrait else maxf(120,target_right-target_left))
	var target_y:=130.0 if portrait else margin
	var target_x:float=(width-target_width)*.5 if portrait else target_left+maxf(0,(target_right-target_left-target_width)*.5)
	target_rect=Rect2(target_x,target_y,target_width,70)
	var notice_width:=minf(500,width-2*margin)
	notice_rect=Rect2((width-notice_width)*.5,target_y+78,notice_width,61)
	place(stick,Vector2(18,height-166),Vector2(146,146))
	orb_at("run_toggle",Vector2(92,height-218),68)
	# Thumb fan: one central attack and only contextual satellites. Even at
	# the smallest portrait canvas, none intersects the movement thumb.
	orb_at("attack",Vector2(width-78,height-79),126)
	orb_at("skill",Vector2(width-190,height-65),80)
	orb_at("dodge",Vector2(width-67,height-208),80)
	orb_at("retreat",Vector2(width-67,height-208),80)
	orb_at("guard",Vector2(width-185,height-166),80)
	orb_at("field_ability_1",Vector2(width-267,height-156),80)
	orb_at("field_ability_2",Vector2(width-267,height-250),80)
	orb_at("target_lock",Vector2(width-165,height-260),72)
	orb_at("pet_tame",Vector2(width-65,height-304),72)
	orb_at("interact",Vector2(width-290,height-59),86)
	orb_at("potion",Vector2(width-390,height-65),76)
	orb_at("ether",Vector2(width-390,height-155),76)
	queue_redraw()

func release_inputs()->void:
	if is_instance_valid(stick):stick.release()
	for orb in orbs.values():orb.release()

func set_edge_sprint(enabled:bool)->void:
	stick.edge_sprint_enabled=enabled
	if not enabled:stick.sprint_active=false
	stick.tooltip_text="Движение · потяни за край круга для бега" if enabled else "Движение · бег включается отдельной кнопкой"
	stick.queue_redraw()

func sync_snapshot(s:ExpeditionState,target:Dictionary,quest:String="")->void:
	var stats:=s.stats()
	hero_name=s.hero_name;hero_level=s.level;points=s.points;gold=s.gold;hp=s.hp;max_hp=stats.hp;mp=s.mp;max_mp=stats.mp;xp=s.xp;max_xp=s.xp_need()
	var was_fighting:=fighting
	fighting=not s.active_enemy.is_empty();field=s.is_field_region();bow=s.has_bow()
	if fighting!=was_fighting:layout()
	target_ready=not target.is_empty()
	base_attack_ready=not fighting or s.bow_attack_ready()
	base_skill_ready=s.mp>=int(ExpeditionState.CLASSES[s.class_id].cost) and (not fighting or s.bow_attack_ready(true))
	base_potion_ready=s.quantity("potion")>0 and s.hp<max_hp
	base_ether_ready=s.quantity("ether")>0 and s.mp<max_mp
	potion_count=s.quantity("potion");ether_count=s.quantity("ether")
	skill_caption="Меткий" if bow and s.class_id=="ranger" else "Навык"
	for key in menus:
		menus[key].visible=not fighting
	menus.hero.text="Герой ★" if points>0 else "Герой"
	for key in stances:
		stances[key].visible=fighting
		stances[key].set_pressed_no_signal(s.combat_stance==key)
	stick.visible=not fighting
	orbs.run_toggle.visible=not fighting
	orbs.interact.visible=not fighting and target_ready
	orbs.attack.visible=true
	orbs.skill.visible=fighting or field or bow
	orbs.guard.visible=fighting or field
	orbs.dodge.visible=not fighting
	orbs.retreat.visible=fighting
	orbs.potion.visible=fighting or base_potion_ready
	orbs.ether.visible=fighting or base_ether_ready
	orbs.field_ability_1.visible=not s.battle_magic("magic:0").is_empty() if fighting else field
	orbs.field_ability_2.visible=not s.battle_magic("magic:1").is_empty() if fighting else field
	orbs.target_lock.visible=not fighting and (field or bow)
	if fighting:orbs.pet_tame.hide()
	base_title=""
	base_detail=""
	enemy_hp=-1
	if fighting:
		var enemy:Dictionary=ExpeditionState.ENEMIES[s.active_enemy]
		base_title=str(enemy.name)
		enemy_hp=int(s.enemy_hp[s.active_enemy]);enemy_max=int(enemy.hp)
		base_detail=("%.1f м · %s"%[s.combat_distance,"видно" if s.combat_visible else "закрыто"]) if bow else s.intent().get_slice(" · ",0)
		base_detail+=" · %d%% / %d%%"%[int(s.combat_preview("attack").chance),int(s.combat_preview("skill").chance)]
	elif target_ready:
		var id:String=str(target.get("id",""))
		var type_id:=id.trim_prefix("enemy:")
		base_title=str(ExpeditionState.ENEMIES[type_id].name) if id.begins_with("enemy:") and ExpeditionState.ENEMIES.has(type_id) else str(target.get("title","Объект")).get_slice(" · ",0).get_slice("\n",0)
		base_detail="Взаимодействие доступно"
	elif bow:
		base_title="Лук · %.0f м"%s.bow_reach()
		base_detail="Выбери цель или наведи прицел"
	elif not quest.is_empty():base_title=quest.get_slice("\n",0).get_slice(" · ",0)
	target_title=base_title;target_detail=base_detail
	orbs.attack.set_status("Выстрел" if bow else "Удар",base_attack_ready)
	orbs.attack.tooltip_text="Выстрел" if bow else "Обычная атака"
	orbs.skill.set_status(skill_caption,base_skill_ready)
	orbs.skill.tooltip_text=s.skill_name()+" · "+str(ExpeditionState.CLASSES[s.class_id].cost)+" MP"
	orbs.interact.set_status("Действие",target_ready)
	orbs.interact.tooltip_text=str(target.get("title","Подойди к объекту"))
	orbs.potion.set_status("HP ×"+str(potion_count),base_potion_ready)
	orbs.ether.set_status("MP ×"+str(ether_count),base_ether_ready)
	orbs.guard.set_status("Щит",true)
	orbs.retreat.set_status("Отступ",fighting)
	orbs.dodge.set_status("Уворот",not fighting)
	orbs.run_toggle.set_status("Шаг",not fighting)
	queue_redraw()

func sync_field(s:ExpeditionState,cooldowns:Dictionary,locked:ExpeditionWildMob,tame:ExpeditionWildMob,classic_lock:String)->void:
	if fighting:
		for i in range(2):
			var ability:=s.battle_magic("magic:"+str(i))
			if ability.is_empty():continue
			var orb:Orb=orbs["field_ability_"+str(i+1)]
			orb.set_status(str(SHORT_SPELLS.get(ability.id,ability.name)),s.can_battle_magic(i))
			orb.tooltip_text=ability.name+" · "+str(ability.cost)+" MP"
		return
	for i in range(2):
		var ability:Dictionary=s.field_spell(i)
		var id:String=str(ability.id)
		var left:=float(cooldowns.get(id,0.0))
		spell_ready[i]=s.mp>=int(ability.cost) and (id!="arrow" or s.has_bow())
		var orb:Orb=orbs["field_ability_"+str(i+1)]
		orb.set_status(str(SHORT_SPELLS.get(id,"Приём "+str(i+1))),spell_ready[i] and left<=.025,false,left,float(ability.cd))
		orb.tooltip_text=str(ability.name)+" · "+str(ability.cost)+" MP · "+str(ability.desc)
	orbs.pet_tame.visible=field and is_instance_valid(tame)
	orbs.pet_tame.set_status("Прируч.",is_instance_valid(tame))
	has_target_lock=false
	target_title=base_title;target_detail=base_detail;enemy_hp=-1
	if is_instance_valid(locked) and locked.live:
		has_target_lock=true
		target_title=str(ExpeditionState.FIELD_MOBS[locked.kind].name)
		enemy_hp=locked.health;enemy_max=int(ExpeditionState.FIELD_MOBS[locked.kind].hp)
		target_detail="Цель закреплена"
	elif bow and ExpeditionState.ENEMIES.has(classic_lock) and int(s.enemy_hp.get(classic_lock,0))>0:
		has_target_lock=true
		target_title=str(ExpeditionState.ENEMIES[classic_lock].name)
		enemy_hp=int(s.enemy_hp[classic_lock]);enemy_max=int(ExpeditionState.ENEMIES[classic_lock].hp)
		target_detail="Цель закреплена"
	orbs.target_lock.set_status("Цель",field or bow,has_target_lock)
	queue_redraw()

func sync_timing(s:ExpeditionState,field_cooldowns:Dictionary,dodge_left:float,swing_left:float,turn_left:float,guard_left:float,run_mode:bool,building:bool)->void:
	var attack_left:=turn_left if fighting else maxf(swing_left,turn_left if bow else 0.0)
	if attack_left>previous_recovery+.01 or recovery_peak<=0.0:recovery_peak=attack_left
	if attack_left<=.025:recovery_peak=0.0
	previous_recovery=attack_left
	var attack_duration:=maxf(.01,recovery_peak)
	orbs.attack.set_status("Выстрел" if bow else "Удар",base_attack_ready and attack_left<=.025,false,attack_left,attack_duration)
	orbs.skill.set_status(skill_caption,base_skill_ready and attack_left<=.025,false,attack_left,attack_duration)
	orbs.guard.set_status("Щит",not fighting or turn_left<=.025,guard_left>0,turn_left if fighting else 0.0,.95)
	orbs.retreat.set_status("Отступ",turn_left<=.025,false,turn_left,.95)
	orbs.dodge.set_status("Уворот",not fighting and dodge_left<=.025 and stamina>=22,false,dodge_left,1.15)
	orbs.run_toggle.set_status("Бег" if run_mode else "Авто" if stick.sprint_active else "Шаг",not fighting,run_mode or stick.sprint_active)
	orbs.run_toggle.tooltip_text="Переключить постоянный бег · зелёная дуга показывает активный режим"
	orbs.interact.visible=not fighting and (target_ready or building)
	orbs.interact.set_status("Строй" if building else "Действие",not fighting and (target_ready or building))
	orbs.potion.set_status("HP ×"+str(potion_count),base_potion_ready and (not fighting or turn_left<=.025))
	orbs.ether.set_status("MP ×"+str(ether_count),base_ether_ready and (not fighting or turn_left<=.025))
	if field and not fighting:
		for i in range(2):
			var ability:Dictionary=s.field_spell(i)
			var id:String=str(ability.id)
			var left:=float(field_cooldowns.get(id,0.0))
			if id=="arrow":left=maxf(left,swing_left)
			orbs["field_ability_"+str(i+1)].set_status(str(SHORT_SPELLS.get(id,"Приём "+str(i+1))),spell_ready[i] and left<=.025,false,left,float(ability.cd))
	elif fighting:
		for i in range(2):
			var ability:=s.battle_magic("magic:"+str(i))
			if not ability.is_empty():orbs["field_ability_"+str(i+1)].set_status(str(SHORT_SPELLS.get(ability.id,ability.name)),s.can_battle_magic(i) and turn_left<=.025,false,turn_left,.95)

func set_stamina(value:float,maximum:float)->void:
	if is_equal_approx(stamina,value) and is_equal_approx(max_stamina,maximum):return
	stamina=value;max_stamina=maximum;queue_redraw()

func toast(message:String,until:int)->void:
	# Full text remains in the normal HUD. The compact banner deliberately
	# shows the first meaningful result and, when possible, its short counter.
	var parts:=message.split(" | ")
	notices=parts[0] if not parts.is_empty() else message
	if parts.size()>1 and (notices+" · "+parts[1]).length()<=92:notices+=" · "+parts[1]
	notice_until=until
	notice_visible=not notices.is_empty()
	queue_redraw()

func _process(_delta:float)->void:
	if notice_visible and Time.get_ticks_msec()>=notice_until:
		notice_visible=false;queue_redraw()

func text_fit(value:String,box:Rect2,font_size:int,color:Color,center:bool=false)->void:
	var font:=ThemeDB.fallback_font
	var width:=font.get_string_size(value,HORIZONTAL_ALIGNMENT_LEFT,-1,font_size).x
	while width>box.size.x and font_size>11:
		font_size-=1;width=font.get_string_size(value,HORIZONTAL_ALIGNMENT_LEFT,-1,font_size).x
	if width>box.size.x:
		var short:=value
		while short.length()>1 and font.get_string_size(short+"…",HORIZONTAL_ALIGNMENT_LEFT,-1,font_size).x>box.size.x:short=short.substr(0,short.length()-1)
		value=short+"…";width=font.get_string_size(value,HORIZONTAL_ALIGNMENT_LEFT,-1,font_size).x
	var x:=box.position.x+(box.size.x-width)*.5 if center else box.position.x
	draw_string(font,Vector2(x,box.position.y+box.size.y*.5+font_size*.34),value,HORIZONTAL_ALIGNMENT_LEFT,-1,font_size,color)

func gauge(box:Rect2,value:float,maximum:float,color:Color)->void:
	draw_rect(box,Color(.09,.13,.16,.9))
	if maximum>0:draw_rect(Rect2(box.position,Vector2(box.size.x*clampf(value/maximum,0,1),box.size.y)),color)

func _draw()->void:
	if not is_instance_valid(stick) or stat_rect.size.x<=0:return
	draw_style_box(panel_style,stat_rect)
	text_fit("%s · %d ур."%[hero_name,hero_level],Rect2(stat_rect.position+Vector2(8,3),Vector2(129,19)),16,ExpeditionUIPalette.TEXT)
	text_fit("◉ %d"%gold,Rect2(stat_rect.position+Vector2(140,3),Vector2(57,19)),15,ExpeditionUIPalette.GOLD,true)
	var bar_width:=122.0
	for line in [["HP",hp,max_hp,ExpeditionUIPalette.RUBY],["MP",mp,max_mp,ExpeditionUIPalette.AQUA]]:
		var y:=stat_rect.position.y+(29 if line[0]=="HP" else 47)
		text_fit(str(line[0]),Rect2(stat_rect.position.x+8,y,27,13),13,Color("#e7e9dc"))
		var r:=Rect2(stat_rect.position.x+39,y,bar_width,13)
		gauge(r,float(line[1]),float(line[2]),line[3])
		text_fit("%d/%d"%[line[1],line[2]],Rect2(r.position,r.size),12,Color("#f5f2e7"),true)
	text_fit("XP",Rect2(stat_rect.position+Vector2(8,64),Vector2(25,11)),11,ExpeditionUIPalette.GOLD)
	gauge(Rect2(stat_rect.position+Vector2(39,66),Vector2(155,6)),xp,max_xp,ExpeditionUIPalette.GOLD)
	text_fit("БЕГ",Rect2(stat_rect.position+Vector2(8,77),Vector2(30,11)),11,ExpeditionUIPalette.JADE)
	gauge(Rect2(stat_rect.position+Vector2(39,79),Vector2(155,7)),stamina,max_stamina,ExpeditionUIPalette.JADE)
	if not target_title.is_empty():
		draw_style_box(panel_style,target_rect)
		text_fit(target_title,Rect2(target_rect.position+Vector2(9,3),Vector2(target_rect.size.x-18,24)),19,Color("#f0d7a2"),true)
		if enemy_hp>=0:
			var r:=Rect2(target_rect.position+Vector2(20,29),Vector2(target_rect.size.x-40,13))
			gauge(r,enemy_hp,enemy_max,ExpeditionUIPalette.RUBY)
			text_fit("%d/%d HP"%[enemy_hp,enemy_max],r,12,Color("#f8f2e6"),true)
		text_fit(target_detail,Rect2(target_rect.position+Vector2(9,44 if enemy_hp>=0 else 31),Vector2(target_rect.size.x-18,20)),15,Color("#c9dddc"),true)
	if notice_visible:
		draw_style_box(panel_style,notice_rect)
		# Wrap at word boundaries into two balanced lines in the compact banner.
		var font:=ThemeDB.fallback_font
		var words:=notices.replace("\n"," ").split(" ",false)
		var lines:PackedStringArray=[]
		var line:=""
		for word in words:
			var candidate:=line+(" " if not line.is_empty() else "")+word
			if not line.is_empty() and font.get_string_size(candidate,HORIZONTAL_ALIGNMENT_LEFT,-1,15).x>notice_rect.size.x-22:
				lines.append(line);line=word
			else:line=candidate
		if not line.is_empty():lines.append(line)
		for index in range(mini(2,lines.size())):
			text_fit(lines[index]+("…" if index==1 and lines.size()>2 else ""),Rect2(notice_rect.position+Vector2(8,8+index*22),Vector2(notice_rect.size.x-16,20)),15,Color("#e8d6a5"),true)
