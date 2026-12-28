extends SceneTree

var checks:int=0
var failures:int=0
var emitted:PackedStringArray=[]

func check(condition:bool,description:String)->void:
	checks+=1
	if not condition:
		failures+=1
		printerr("FAIL: "+description)

func _initialize()->void:
	call_deferred("run")

func settle()->void:
	for i in range(5):await process_frame

func control(hud:ExpeditionHUD,node_name:String)->Control:
	return hud.dialog_body.find_child(node_name,true,false) as Control

func card(hud:ExpeditionHUD,id:String)->Button:
	for child in control(hud,"InventoryItems").get_children():
		if child.get_meta("item_id","")==id:return child as Button
	return null

func slot(hud:ExpeditionHUD,kind:String)->Button:
	for child in control(hud,"EquipmentSlots").get_children():
		if child.get_meta("slot_kind","")==kind:return child as Button
	return null

func action(hud:ExpeditionHUD,id:String)->Button:
	for child in control(hud,"InventoryDetail").get_children():
		if child.get_meta("inventory_action","")==id:return child as Button
	return null

func detail_text(hud:ExpeditionHUD)->String:
	var lines:PackedStringArray=[]
	for child in control(hud,"InventoryDetail").get_children():
		if child is Label:lines.append(child.text)
	return "\n".join(lines)

func search(hud:ExpeditionHUD,query:String)->void:
	hud.dialog_search.text=query
	hud.dialog_search.text_changed.emit(query)

func open_bag(hud:ExpeditionHUD,s:ExpeditionState,category:String="all")->void:
	hud.clear_service("Рюкзак")
	hud.add_inventory(s,category)

func run()->void:
	for id in ["move_left","move_right","move_forward","move_back","sprint","look_left","look_right"]:
		if not InputMap.has_action(id):InputMap.add_action(id)
	var s:=ExpeditionState.new()
	check(s.new_hero("Тестер","human","warrior"),"hero initialized")
	for id in ["sword","warden_blade","deep_edge","armor","deep_mail","copper_band","ward_ring","pickaxe","field_wrap"]:
		check(s.give(id),"test item "+id)
	check(s.equip("copper_band"),"accessory equipped")
	var original_stats:=s.stats()
	var original_inventory:=s.inventory.duplicate()
	var original_gold:=s.gold
	check(ExpeditionHUD.inventory_quality("mace")==0,"ordinary starter weapon")
	check(ExpeditionHUD.inventory_quality("warden_blade")==3,"explicit authored epic")
	check(ExpeditionHUD.inventory_quality("deep_edge")==4,"explicit unique reward")
	check(ExpeditionHUD.inventory_quality("ward_ring")>=1,"recipe tier informs presentation")
	root.size=Vector2i(1280,720)
	var hud:=ExpeditionHUD.new()
	root.add_child(hud)
	hud.build(false)
	hud.show_game()
	hud.action_requested.connect(func(id:String):
		emitted.append(id)
		if id.begins_with("equip:"):s.equip(id.trim_prefix("equip:"))
		elif id.begins_with("use:"):ExpeditionCrafting.apply_supply(id.trim_prefix("use:"),s))
	open_bag(hud,s)
	await settle()
	check(control(hud,"EquipmentSlots").get_child_count()==3,"only existing equipment slots, no false accessory slots")
	check(slot(hud,"weapon").text.contains("Булава караула"),"current weapon in slot")
	check(slot(hud,"armor").text.contains("Пусто"),"empty armor slot")
	check(slot(hud,"accessory").text.contains("Медное кольцо"),"equipped ring")
	check(card(hud,"warden_blade").get_meta("quality")==3,"epic badge on card")
	check(card(hud,"deep_edge").text.contains("Уникальное"),"quality is labelled, not color only")
	check(card(hud,"mace").icon!=null and card(hud,"mace").icon!=card(hud,"potion").icon,"original weapon and supply icon textures distinct")
	check(slot(hud,"armor").icon!=null,"empty equipment slot has recognisable icon")
	for id in ExpeditionState.ITEMS:
		var icon:=hud._inventory_icon(str(id),str(ExpeditionState.ITEMS[id].type))
		check(icon!=null and icon.get_size()==Vector2(48,48),"icon art for authored item "+str(id))
	slot(hud,"armor").pressed.emit()
	check(emitted[-1]=="filter:armor","empty slot opens relevant category")
	slot(hud,"weapon").pressed.emit()
	check(hud.inventory_selected_id==s.weapon and action(hud,"equip:"+s.weapon).disabled,"occupied slot inspects existing equipped item")
	card(hud,"sword").pressed.emit()
	check(hud.inventory_selected_id=="sword","click selects an item")
	check(card(hud,"sword").button_pressed and not card(hud,"mace").button_pressed,"one selected card")
	check(detail_text(hud).contains("Атака: %d → %d (+3)"%[original_stats.atk,original_stats.atk+3]),"weapon comparison uses real total stats")
	check(detail_text(hud).contains("дробящий → рубящий"),"damage school comparison")
	card(hud,"ward_ring").pressed.emit()
	check(detail_text(hud).contains("Атака: %d → %d (-1)"%[original_stats.atk,original_stats.atk-1]),"accessory compares attack loss")
	check(detail_text(hud).contains("Защита: %d → %d (+2)"%[original_stats.def,original_stats.def+2]),"accessory compares defense gain")
	card(hud,"ore").pressed.emit()
	check(detail_text(hud).contains("Рецепты с этим материалом"),"materials show actual recipe usage")
	check(action(hud,"equip:ore")==null and action(hud,"use:ore")==null,"material cannot invoke fake equip or use")
	card(hud,"pickaxe").pressed.emit()
	check(detail_text(hud).contains("активен автоматически"),"tool explains actual automatic usage")
	check(s.inventory==original_inventory and s.stats()==original_stats and s.gold==original_gold,"inspection never mutates campaign")
	var sort:=control(hud,"InventorySort") as OptionButton
	sort.select(2)
	sort.item_selected.emit(2)
	check(int(control(hud,"InventoryItems").get_child(0).get_meta("quality"))==4,"quality sort descending")
	sort.select(3)
	sort.item_selected.emit(3)
	check(s.quantity(str(control(hud,"InventoryItems").get_child(0).get_meta("item_id")))==3,"quantity sort descending")
	search(hud,"СУМЕРЕЧНЫЙ")
	check(control(hud,"InventoryCount").get("text")=="Предметы · 1/"+str(s.inventory.size()),"case-insensitive search count")
	check(hud.inventory_selected_id=="deep_edge" and card(hud,"deep_edge").visible and not card(hud,"mace").visible,"search selects matching item only")
	search(hud,"ни одного результата")
	check(control(hud,"InventoryEmpty").visible and hud.inventory_selected_id.is_empty(),"empty search removes stale inspector")
	search(hud,"")
	check(hud.searchable_cards.all(func(item):return item.visible),"clearing search restores inventory")
	check(s.inventory==original_inventory and s.stats()==original_stats and s.gold==original_gold,"sorting/search never mutates campaign")
	card(hud,"sword").pressed.emit()
	action(hud,"equip:sword").pressed.emit()
	check(emitted[-1]=="equip:sword" and s.weapon=="sword" and s.stats().atk==original_stats.atk+3,"equip follows real rule and action ID")
	open_bag(hud,s)
	await settle()
	check(hud.inventory_selected_id=="sword" and action(hud,"equip:sword").disabled,"reopened inventory refreshes slot and inspector without losing selected item")
	var category:=control(hud,"InventoryCategory") as OptionButton
	category.select(4)
	category.item_selected.emit(4)
	check(emitted[-1]=="filter:supply","category selector emits existing main UI action")
	open_bag(hud,s,"supply")
	await settle()
	check(card(hud,"sword")==null and card(hud,"potion")!=null,"category excludes other item kinds")
	card(hud,"ether").pressed.emit()
	check(action(hud,"use:ether").disabled,"mana consumable disabled at full MP")
	s.hp-=20
	open_bag(hud,s,"supply")
	card(hud,"potion").pressed.emit()
	check(not action(hud,"use:potion").disabled,"health potion enabled with missing HP")
	card(hud,"field_wrap").pressed.emit()
	check(detail_text(hud).contains("Восстановится: +20 HP · +0 MP"),"actual capped heal preview")
	action(hud,"use:field_wrap").pressed.emit()
	check(emitted[-1]=="use:field_wrap" and s.quantity("field_wrap")==0 and s.hp==s.stats().hp,"consumable uses actual crafting rule and action ID")
	open_bag(hud,s,"supply")
	check(card(hud,"field_wrap")==null and hud.inventory_selected_id!="field_wrap","spent stack removed safely on refresh")
	hud.close_service()
	hud.queue_free()
	await settle()
	root.size=Vector2i(320,568)
	var mobile_hud:=ExpeditionHUD.new()
	root.add_child(mobile_hud)
	mobile_hud.build(true)
	mobile_hud.show_game()
	open_bag(mobile_hud,s)
	await settle()
	check(mobile_hud.portrait and (control(mobile_hud,"InventorySplit") as BoxContainer).vertical,"portrait inspector stacked above item list")
	check(mobile_hud.dialog_body.size.x<=mobile_hud.service_scroll.size.x+1,"portrait inventory scroll fits viewport")
	for item in control(mobile_hud,"InventoryItems").get_children():
		check(item.size.y>=70,"touch-friendly item target")
	card(mobile_hud,"deep_edge").pressed.emit()
	await settle()
	check(mobile_hud.inventory_selected_id=="deep_edge","portrait click selects and scrolls to inspector")
	root.size=Vector2i(844,390)
	mobile_hud._resize_canvas()
	await settle()
	check(not (control(mobile_hud,"InventorySplit") as BoxContainer).vertical,"rotation switches to side-by-side inspection without reopening")
	check(mobile_hud.dialog_body.size.x<=mobile_hud.service_scroll.size.x+1,"rotated inventory scroll fits viewport")
	mobile_hud.close_service()
	mobile_hud.queue_free()
	await settle()
	print("Inventory checks: ",checks," failures: ",failures)
	quit(failures)
