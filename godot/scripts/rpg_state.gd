class_name ExpeditionState
extends RefCounted
## Pure, testable campaign rules. World and UI may not invent item prices,
## damage, experience, or rewards. Separate from the legacy web campaign.
const VERSION := 20
const RACES := {
	"human": {"name": "Человек", "hp": 6, "mp": 6, "atk": 1, "def": 0},
	"elf": {"name": "Эльф", "hp": 0, "mp": 14, "atk": 2, "def": 0},
	"dwarf": {"name": "Дварф", "hp": 14, "mp": 0, "atk": 0, "def": 2},
	"orc": {"name": "Орк", "hp": 10, "mp": 0, "atk": 3, "def": 0},
}
const CLASSES := {
	"warrior": {"name": "Воин", "hp": 56, "mp": 22, "atk": 10, "def": 5, "skill": "Раскол щита", "cost": 5, "school": "impact", "weapon": "mace"},
	"mage": {"name": "Маг", "hp": 42, "mp": 34, "atk": 8, "def": 2, "skill": "Огненная руна", "cost": 6, "school": "fire", "weapon": "staff"},
	"ranger": {"name": "Следопыт · лучник", "hp": 49, "mp": 27, "atk": 10, "def": 3, "skill": "Меткий выстрел", "cost": 5, "school": "pierce", "weapon": "shortbow"},
	"cleric": {"name": "Хранитель", "hp": 52, "mp": 30, "atk": 7, "def": 4, "skill": "Свет исцеления", "cost": 6, "school": "light", "weapon": "scepter"},
}
const ITEMS := {
	"seal_amulet":{"name":"Талисман Трёх Печатей","type":"accessory","atk":2,"def":3,"price":0,"sell":0,"desc":"+2 атака · +3 защита · единственная награда храма"},
	"legion_edge":ExpeditionLegionEncounter.REWARDS.legion_edge.item,
	"legion_mail":ExpeditionLegionEncounter.REWARDS.legion_mail.item,
	"legion_ring":ExpeditionLegionEncounter.REWARDS.legion_ring.item,
	"cinder_seal":{"name":"Печать пепла","type":"accessory","price":0,"sell":0,"def":3,"desc":"Квестовый предмет · защита от жара Подземья"},
	"nether_iron":{"name":"Подземное железо","type":"material","price":0,"sell":10,"desc":"Руда глубинных мастеров"},
	"magma_heart":{"name":"Сердце Колосса","type":"material","price":0,"sell":0,"desc":"Древняя реликвия Подземья"},
	"cinder_maul":{"name":"Молот Пепельного Престола","type":"weapon","atk":23,"school":"impact","price":0,"sell":0,"desc":"+23 атака · награда Подземного царства"},
	"sky_wings":{"name":"Крылья Ветров","type":"accessory","price":0,"sell":0,"def":2,"desc":"Квестовый предмет · надень, чтобы вознестись в Небесное царство"},
	"breath_pearl":{"name":"Жемчужина дыхания","type":"accessory","price":0,"sell":0,"def":2,"desc":"Квестовый предмет · позволяет дышать под водой"},
	"reef_scale":{"name":"Рифовая чешуя","type":"material","price":0,"sell":8,"desc":"Добыча из морских глубин"},
	"abyss_shell":{"name":"Сердце левиафана","type":"material","price":0,"sell":0,"desc":"Древняя морская реликвия"},
	"cloud_silk":{"name":"Облачный шёлк","type":"material","price":0,"sell":8,"desc":"Реликвия небесных стражей"},
	"storm_feather":{"name":"Перо грозового орла","type":"material","price":0,"sell":0,"desc":"Перо небесного повелителя"},
	"tide_sabre":{"name":"Сабля Приливов","type":"weapon","atk":20,"school":"blade","price":0,"sell":0,"desc":"+20 атака · награда Жемчужного царства"},
	"storm_bow":{"name":"Грозовой лук","type":"weapon","atk":19,"school":"pierce","bow_range":13.0,"price":0,"sell":0,"desc":"+19 атака · награда Небесного царства"},

	"steel_blank":ExpeditionCrafting.ITEMS["steel_blank"],
	"herb_extract":ExpeditionCrafting.ITEMS["herb_extract"],
	"silver_resin":ExpeditionCrafting.ITEMS["silver_resin"],
	"leather_strip":ExpeditionCrafting.ITEMS["leather_strip"],
	"cured_hide":ExpeditionCrafting.ITEMS["cured_hide"],
	"wooden_grip":ExpeditionCrafting.ITEMS["wooden_grip"],
	"treated_board":ExpeditionCrafting.ITEMS["treated_board"],
	"gem_powder":ExpeditionCrafting.ITEMS["gem_powder"],
	"polished_gem":ExpeditionCrafting.ITEMS["polished_gem"],
	"dried_meat":ExpeditionCrafting.ITEMS["dried_meat"],
	"herb_spice":ExpeditionCrafting.ITEMS["herb_spice"],
	"forge_knife":ExpeditionCrafting.ITEMS["forge_knife"],
	"cleansing_salve":ExpeditionCrafting.ITEMS["cleansing_salve"],
	"field_wrap":ExpeditionCrafting.ITEMS["field_wrap"],
	"trail_leathers":ExpeditionCrafting.ITEMS["trail_leathers"],
	"studded_jerkin":ExpeditionCrafting.ITEMS["studded_jerkin"],
	"hunter_brigandine":ExpeditionCrafting.ITEMS["hunter_brigandine"],
	"beastward_cloak":ExpeditionCrafting.ITEMS["beastward_cloak"],
	"forest_wand":ExpeditionCrafting.ITEMS["forest_wand"],
	"ranger_pike":ExpeditionCrafting.ITEMS["ranger_pike"],
	"carved_scepter":ExpeditionCrafting.ITEMS["carved_scepter"],
	"ash_staff":ExpeditionCrafting.ITEMS["ash_staff"],
	"copper_band":ExpeditionCrafting.ITEMS["copper_band"],
	"river_amulet":ExpeditionCrafting.ITEMS["river_amulet"],
	"ward_ring":ExpeditionCrafting.ITEMS["ward_ring"],
	"sun_pendant":ExpeditionCrafting.ITEMS["sun_pendant"],
	"gem_scepter":ExpeditionCrafting.ITEMS["gem_scepter"],
	"trail_ration":ExpeditionCrafting.ITEMS["trail_ration"],
	"forest_broth":ExpeditionCrafting.ITEMS["forest_broth"],
	"hunter_roast":ExpeditionCrafting.ITEMS["hunter_roast"],
	"mountain_stew":ExpeditionCrafting.ITEMS["mountain_stew"],
	"feast":ExpeditionCrafting.ITEMS["feast"],

	"river_sabre":ExpeditionNpcSimulation.ITEMS["river_sabre"],
	"riveted_vest":ExpeditionNpcSimulation.ITEMS["riveted_vest"],
	"tempered_spear":ExpeditionNpcSimulation.ITEMS["tempered_spear"],
	"river_maul":ExpeditionNpcSimulation.ITEMS["river_maul"],
	"river_plate":ExpeditionNpcSimulation.ITEMS["river_plate"],
	"mint_draught":ExpeditionNpcSimulation.ITEMS["mint_draught"],
	"blue_elixir":ExpeditionNpcSimulation.ITEMS["blue_elixir"],
	"amber_tonic":ExpeditionNpcSimulation.ITEMS["amber_tonic"],
	"moon_distillate":ExpeditionNpcSimulation.ITEMS["moon_distillate"],

	"pickaxe":{"name":"Кирка рудокопа","type":"tool","price":14,"sell":4,"desc":"Добыча жил и валунов"},
	"herbal_knife":{"name":"Нож травника","type":"tool","price":8,"sell":2,"desc":"Срезает серебролист"},
	"hatchet":{"name":"Походный топор","type":"tool","price":12,"sell":3,"desc":"Рубит древесину"},

	"potion": {"name": "Лечебное зелье", "type": "supply", "price": 12, "sell": 4, "desc": "Лечит 30 HP"},
	"ether": {"name": "Эликсир маны", "type": "supply", "price": 10, "sell": 3, "desc": "Восстанавливает 18 MP"},
	"ore": {"name": "Железная руда", "type": "material", "price": 6, "sell": 3, "desc": "Материал для кузницы"},
	"herb": {"name": "Лунная трава", "type": "material", "price": 4, "sell": 2, "desc": "Материал для зелий"},
	"crystal": {"name": "Осколок печати", "type": "material", "price": 18, "sell": 0, "desc": "Древняя реликвия"},
	"mace": {"name": "Булава караула", "type": "weapon", "atk": 3, "school": "impact", "price": 22, "sell": 9, "desc": "+3 АТК · дробящий"},
	"staff": {"name": "Посох уголька", "type": "weapon", "atk": 3, "school": "fire", "price": 22, "sell": 9, "desc": "+3 АТК · огонь"},
	"dagger": {"name": "Кинжал дозора", "type": "weapon", "atk": 3, "school": "pierce", "price": 22, "sell": 9, "desc": "+3 АТК · колющий"},
	"shortbow":{"name":"Лук разведчика","type":"weapon","atk":3,"school":"pierce","bow_range":8.0,"price":22,"sell":9,"desc":"+3 АТК · дальнобойное оружие"},
	"longbow":{"name":"Длинный лук Тихолесья","type":"weapon","atk":7,"school":"pierce","bow_range":10.0,"price":0,"sell":14,"desc":"+7 АТК · усиленный деревянный лук"},
	"frostbow":{"name":"Лук Морозного дозора","type":"weapon","atk":11,"school":"pierce","bow_range":11.0,"price":0,"sell":22,"desc":"+11 АТК · лук мастера"},
	"moonbow":{"name":"Лук Лунной дорожки","type":"weapon","atk":17,"school":"pierce","bow_range":12.0,"price":0,"sell":31,"desc":"+17 АТК · лунный лук для поздних походов"},
	"scepter": {"name": "Жезл хранителя", "type": "weapon", "atk": 3, "school": "light", "price": 22, "sell": 9, "desc": "+3 АТК · свет"},
	"sword": {"name": "Рунный клинок", "type": "weapon", "atk": 6, "school": "blade", "price": 42, "sell": 16, "desc": "+6 АТК · рубящий"},
	"armor": {"name": "Кожаный доспех", "type": "armor", "def": 3, "price": 24, "sell": 10, "desc": "+3 Защита"},
	"warden_blade": {"name": "Клинок хранителя", "type": "weapon", "atk": 11, "school": "light", "price": 85, "sell": 0, "desc": "Эпическое · +11 АТК · свет"},
	"silverleaf": {"name": "Серебролист", "type": "material", "price": 0, "sell": 0, "desc": "Лечебная трава с дороги"},
	"gray_ore": {"name": "Серая руда", "type": "material", "price": 0, "sell": 0, "desc": "Руда из шахты"},
	"forge_hammer": {"name": "Молот ученика", "type": "weapon", "atk": 8, "school": "impact", "price": 0, "sell": 0, "desc": "+8 АТК · кузнечный молот"},
	"silver_brew": {"name": "Настой серебролиста", "type": "supply", "price": 0, "sell": 0, "desc": "До +45 HP и +15 MP вне боя"},
	"iron_guard": {"name": "Доспех Железного Дозора", "type": "armor", "def": 6, "price": 0, "sell": 0, "desc": "+6 ЗАЩ · печать города"},
	"deep_mail": {"name":"Кольчуга Забытых","type":"armor","def":9,"price":0,"sell":0,"desc":"+9 ЗАЩ · единственная награда"},
	"deep_edge": {"name":"Сумеречный клинок","type":"weapon","atk":15,"school":"blade","price":0,"sell":0,"desc":"+15 АТК · единственная награда"},
	"wolf_pelt":{"name":"Шкура лесного волка","type":"material","price":0,"sell":4,"desc":"Добыча охотника"},
	"wolf_meat":{"name":"Мясо дичи","type":"material","price":0,"sell":2,"desc":"Для походной кухни"},
	"bog_essence":{"name":"Болотная эссенция","type":"material","price":0,"sell":3,"desc":"Алхимический реагент"},
	"bandit_badge":{"name":"Знак разбойника","type":"material","price":0,"sell":5,"desc":"Доказательство победы"},
	"hunter_bow":{"name":"Клинок охотника","type":"weapon","atk":5,"school":"blade","price":0,"sell":12,"desc":"+5 АТК"},
	"scout_coat":{"name":"Куртка разведчика","type":"armor","def":4,"price":0,"sell":9,"desc":"+4 защиты"},
	"field_tonic":{"name":"Полевой настой","type":"supply","price":0,"sell":3,"desc":"До +22 HP и +8 MP"},
	"timber":{"name":"Древесина","type":"material","price":6,"sell":2,"desc":"Строительный материал"},
	"stone_chunk":{"name":"Строительный камень","type":"material","price":5,"sell":2,"desc":"Каменная кладка"},
	"planks":{"name":"Строганые доски","type":"material","price":0,"sell":3,"desc":"Изготовлено на верстаке"},
	"brick":{"name":"Каменные блоки","type":"material","price":0,"sell":3,"desc":"Переработанный камень"},
	"iron_ingot":{"name":"Железный слиток","type":"material","price":0,"sell":6,"desc":"Кузнечная заготовка"},
	"camp_axe":{"name":"Молот поселенца","type":"weapon","atk":9,"school":"impact","price":0,"sell":18,"desc":"+9 АТК · кузница лагеря"},
	"stew":{"name":"Походная похлёбка","type":"supply","price":0,"sell":4,"desc":"До +35 HP и +10 MP"},
	"iron_helm":{"name":"Доспех поселенца","type":"armor","def":5,"price":0,"sell":13,"desc":"+5 ЗАЩ · кузница лагеря"},
	"ram_horn":{"name":"Рог горного барана","type":"material","price":0,"sell":5,"desc":"Редкий материал гор"},
	"frost_shard":{"name":"Ледяной осколок","type":"material","price":0,"sell":7,"desc":"Кристалл горного духа"},
	"troll_core":{"name":"Сердце каменного великана","type":"material","price":0,"sell":0,"desc":"Доказательство победы над хранителем"},
	"frost_brew":{"name":"Ледяной эликсир","type":"supply","price":0,"sell":5,"desc":"До +18 HP и +22 MP"},
	"ridge_edge":{"name":"Клинок Северного перевала","type":"weapon","atk":13,"school":"blade","price":0,"sell":0,"desc":"+13 АТК · награда экспедиции"},
	"ridge_mail":{"name":"Панцирь Северного перевала","type":"armor","def":8,"price":0,"sell":0,"desc":"+8 ЗАЩ · награда экспедиции"},
	"moon_edge":{"name":"Звёздный клинок","type":"weapon","atk":19,"school":"light","price":0,"sell":0,"desc":"+19 АТК · дар Лунолесья"},
	"moon_ward":{"name":"Лунная кираса","type":"armor","def":12,"price":0,"sell":0,"desc":"+12 защиты · дар Лунолесья"},
	"moon_fang":{"name":"Клык лунного волка","type":"material","price":0,"sell":6,"desc":"Редкая добыча Лунолесья"},
	"moon_badge":{"name":"Герб изгнанника","type":"material","price":0,"sell":8,"desc":"Доказательство победы над изгнанником"},
	"moon_crystal":{"name":"Светящийся кристалл","type":"material","price":0,"sell":8,"desc":"Осколок ночного духа"},
	"moss_heart":{"name":"Сердце мшистого стража","type":"material","price":0,"sell":9,"desc":"Редкий ночной материал"},
	"night_hide":{"name":"Шкура полуночи","type":"material","price":0,"sell":12,"desc":"Редкая добыча ночного хищника"},
	"night_amulet":{"name":"Оберег сумерек","type":"accessory","atk":3,"def":3,"price":0,"sell":15,"desc":"+3 АТК · +3 ЗАЩ · ночное ремесло"},
}
const SHOP := ["pickaxe", "herbal_knife", "hatchet", "potion", "ether", "herb", "ore", "mace", "staff", "dagger", "shortbow", "scepter", "armor", "timber", "stone_chunk"]
const RECIPES := {
	"pickaxe":{"need":{"timber":2,"stone_chunk":3},"count":1},
	"herbal_knife":{"need":{"timber":1,"ore":1},"count":1},
	"hatchet":{"need":{"timber":2,"stone_chunk":2},"count":1},

	"potion": {"need": {"herb": 2}, "count": 2},
	"sword": {"need": {"ore": 4, "crystal": 1}, "count": 1},
	"armor": {"need": {"ore": 3, "herb": 2}, "count": 1},
	"field_tonic":{"need":{"herb":1,"bog_essence":1},"count":2},
	"frost_brew":{"need":{"frost_shard":1,"herb":2},"count":2},
	"night_amulet":{"need":{"moss_heart":2,"night_hide":1},"count":1},
	"scout_coat":{"need":{"wolf_pelt":3,"ore":1},"count":1},
	"hunter_bow":{"need":{"bandit_badge":2,"ore":2},"count":1},
	"longbow":{"need":{"timber":4,"ore":2},"count":1},
	"frostbow":{"need":{"treated_board":2,"frost_shard":2,"steel_blank":1},"count":1},
	"moonbow":{"need":{"treated_board":3,"moon_fang":3,"moon_crystal":2,"polished_gem":2},"count":1},
}
const ENEMIES := {
	"slime": {"name": "Пещерная слизь", "hp": 28, "atk": 6, "def": 1, "ac": 10, "weak": ["fire"], "resist": ["pierce"], "xp": 20, "gold": 10, "style": "calm"},
	"skeleton": {"name": "Костяной дозорный", "hp": 40, "atk": 8, "def": 3, "ac": 12, "weak": ["impact", "light"], "resist": ["pierce"], "xp": 28, "gold": 16, "style": "aggressive"},
	"warden": {"name": "Страж печати", "hp": 80, "atk": 11, "def": 4, "ac": 14, "weak": ["light", "impact"], "resist": ["fire"], "xp": 75, "gold": 35, "style": "territorial"},
	"golem": {"name": "Рудный голем", "hp": 105, "atk": 15, "def": 6, "ac": 15, "weak": ["impact"], "resist": ["pierce","fire"], "xp": 95, "gold": 42, "style": "territorial"},
	"shade": {"name":"Тень архивариуса","hp":90,"atk":13,"def":5,"ac":14,"weak":["light","fire"],"resist":["blade"],"xp":65,"gold":28,"style":"aggressive"},
	"reaver": {"name":"Костяной жнец","hp":115,"atk":17,"def":6,"ac":15,"weak":["impact"],"resist":["pierce"],"xp":85,"gold":38,"style":"territorial"},
	"lich": {"name":"Владыка Забытых","hp":155,"atk":20,"def":8,"ac":17,"weak":["light"],"resist":["fire","pierce"],"xp":140,"gold":70,"style":"territorial"},
	"obsidian_guard":{"name":"Обсидиановый рыцарь","hp":210,"atk":24,"def":9,"ac":18,"weak":["impact"],"resist":["blade","pierce"],"xp":170,"gold":80,"style":"aggressive"},
	"obsidian_mage":{"name":"Певец Чёрной звезды","hp":245,"atk":28,"def":8,"ac":19,"weak":["light","pierce"],"resist":["fire"],"xp":190,"gold":90,"style":"territorial"},
	"obsidian_dragon":{"name":"Дракон обсидиана","hp":380,"atk":34,"def":11,"ac":21,"weak":["light","impact"],"resist":["fire","blade"],"xp":300,"gold":150,"style":"territorial"},
}
const SCHOOLS := {"blade": "рубящий", "impact": "дробящий", "fire": "огонь", "pierce": "колющий", "light": "свет", "ice":"холод", "shock":"молния"}

var hero_name: String = "Арден"
var race_id: String = "human"
var class_id: String = "warrior"
var level: int = 1
var xp: int = 0
var points: int = 0
var gold: int = 38
var hp: int = 1
var mp: int = 1
var training := {"hp": 0, "mp": 0, "atk": 0, "def": 0}
var inventory: Dictionary = {}
var weapon: String = ""
## Transient battle geometry travels from the real scene; never saved.
var combat_distance:float=1.8
var combat_visible:bool=true
var armor: String = ""
var accessory: String = ""
var enemy_hp: Dictionary = {}
var quest: int = 0
var chest_opened: bool = false
var herbs_collected: bool = false
var won: bool = false
var active_enemy: String = ""
var round_number: int = 0
var bleeding:int=0
var combat_stance:String="balanced"
const STANCES:={
	"balanced":{"name":"Баланс","damage":1.0,"bonus":0,"incoming":1.0},
	"assault":{"name":"Натиск","damage":1.25,"bonus":-2,"incoming":1.20},
	"defense":{"name":"Оборона","damage":0.84,"bonus":0,"incoming":0.78},
	"precision":{"name":"Точность","damage":0.90,"bonus":3,"incoming":1.0}
}
var region: String = "dungeon"
var frontier_ore: bool = false
var frontier_herbs: bool = false
var smith_stage: int = 0
var herb_stage: int = 0
var city_reward: bool = false
var talents: Dictionary = {}
var deep_quest:bool=false
var deep_clues:Dictionary={}
var deep_runes:int=0
var deep_attempts:int=0
var deep_trap:int=0
var deep_cache:bool=false
var deep_reward:String=""
var highland_quest:int=0
var highland_sites:Dictionary={}
var highland_boss:bool=false
var highland_reward:String=""
var moon_quest:int=0
var moon_sites:Dictionary={}
var moon_reward:String=""
var moon_hunts:Dictionary={}
const MOON_LOCATIONS:={"moon_lake":"Зеркальное озеро","moon_ruin":"Руины Лунной башни","moon_watch":"Каменный дозор"}
const MOON_HUNTS:={"moon_wolf":{"title":"Ночная стая","need":3,"xp":95,"gold":40},"moon_bandit":{"title":"Изгнанники у дороги","need":2,"xp":120,"gold":52},"moon_wisp":{"title":"Ночные огни","need":2,"xp":130,"gold":58}}
const HIGHLAND_MOBS:=["ram","wisp","troll"]
const HIGHLAND_LOCATIONS:={"lookout":"Орлиная площадка","cascade":"Ледяной каскад","shrine":"Круг Великана"}
var world_minutes:int=480
var camp_stage:int=0
var camp_processed:int=0
var camp_night_kills:int=0
var survey_claimed:bool=false
var storage:Dictionary={}
var world_destroyed:Dictionary={}
var resource_ready:Dictionary={}
var npc_sim:=ExpeditionNpcSimulation.new()
var crafting:=ExpeditionCrafting.new()
var guilds:=ExpeditionGuilds.new()
var settlement:=ExpeditionSettlement.new()
var pets:=ExpeditionPetRules.fresh()
var field_spell_slots:Array[String]=[]
var magic_studies:Dictionary={}
var weapon_enchant:Dictionary={}
var buildings:Dictionary={}
var companions:Dictionary={"guardian":false,"mystic":false}
var ally_roster:Dictionary=ExpeditionCompanionRules.fresh()
var ally_focus:Dictionary={"guardian":50,"mystic":50}
var companion_guard:bool=false
var wild_origin:String="dungeon"
var contracts:Dictionary={}
var field_discoveries:Dictionary={}
var travel_stories:Dictionary={}
var realm_progress:Dictionary=ExpeditionRealms.fresh()
var kingdom_id:String=ExpeditionKingdoms.UNBOUND
var kingdom_order:Dictionary={"kills":0,"claimed":false}
var attribute_training:Dictionary=ExpeditionKingdoms.zero()
var adventures:=ExpeditionAdventureJournal.new()
var interior_origin:String=""
var interior_kind:String=""
var temple_record:Dictionary=ExpeditionTemplePuzzle.fresh()
var legion_run:=ExpeditionLegionEncounter.new()
var waystones:Dictionary={}
const HUNTS:={
	"wolf":{"title":"Стая у рощи","need":3,"xp":55,"gold":20},
	"bog":{"title":"Болотные огоньки","need":4,"xp":60,"gold":22},
	"bandit":{"title":"Засада разбойников","need":2,"xp":75,"gold":28}
}
const FIELD_MOBS:={
	"temple_guard":{"name":"Сторож Печатей","hp":78,"atk":13,"def":4,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.4,"reach":2.2,"windup":.8},
	"seal_keeper":{"name":"Хранитель Трёх Печатей","hp":185,"atk":21,"def":6,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.0,"reach":2.8,"windup":1.1},
	"legion_raider_1":{"name":"Осколочный легионер","hp":75,"atk":15,"def":4,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.7,"reach":2.2,"windup":.7},
	"legion_raider_2":{"name":"Осколочный легионер","hp":75,"atk":15,"def":4,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.7,"reach":2.2,"windup":.7},
	"legion_raider_3":{"name":"Осколочный щитоносец","hp":90,"atk":19,"def":6,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.1,"reach":2.3,"windup":.9},
	"legion_raider_4":{"name":"Осколочный легионер","hp":75,"atk":16,"def":4,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.7,"reach":2.2,"windup":.7},
	"legion_raider_5":{"name":"Осколочный щитоносец","hp":90,"atk":19,"def":6,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.1,"reach":2.3,"windup":.9},
	"legion_commander":{"name":"Маршал обломанных знамён","hp":285,"atk":26,"def":8,"xp":0,"gold":0,"loot":"","temper":"aggressive","speed":2.3,"reach":3.0,"windup":1.1},
	"nether_guard":{"name":"Мятежный страж глубин","hp":145,"atk":24,"def":7,"xp":65,"gold":12,"loot":"nether_iron","temper":"territorial","speed":2.4,"reach":2.6,"windup":.8},
	"magma_colossus":{"name":"Магмовый Колосс","hp":390,"atk":35,"def":11,"xp":265,"gold":68,"loot":"magma_heart","temper":"aggressive","speed":1.85,"reach":3.5,"windup":1.25},
	"reef_guard":{"name":"Рифовый страж","hp":112,"atk":20,"def":5,"xp":50,"gold":9,"loot":"reef_scale","temper":"territorial","speed":2.5,"reach":2.4,"windup":.8},
	"abyssal_leviathan":{"name":"Левиафан Бездны","hp":310,"atk":32,"def":9,"xp":220,"gold":55,"loot":"abyss_shell","temper":"aggressive","speed":2.0,"reach":3.4,"windup":1.2},
	"cloud_guard":{"name":"Страж облаков","hp":100,"atk":19,"def":5,"xp":46,"gold":9,"loot":"cloud_silk","temper":"territorial","speed":2.6,"reach":2.5,"windup":.75},
	"storm_eagle":{"name":"Грозовой орёл","hp":285,"atk":29,"def":8,"xp":200,"gold":48,"loot":"storm_feather","temper":"aggressive","speed":3.0,"reach":3.2,"windup":1.0},

	"wolf":{"name":"Лесной волк","hp":34,"atk":9,"def":1,"xp":18,"gold":3,"loot":"wolf_pelt","temper":"aggressive","speed":3.0},
	"bog":{"name":"Болотная слизь","hp":25,"atk":7,"def":2,"xp":14,"gold":2,"loot":"bog_essence","temper":"calm","speed":1.65},
	"bandit":{"name":"Лесной разбойник","hp":52,"atk":13,"def":4,"xp":28,"gold":6,"loot":"bandit_badge","temper":"territorial","speed":2.5},
	"ram":{"name":"Горный баран","hp":56,"atk":12,"def":3,"xp":30,"gold":5,"loot":"ram_horn","temper":"territorial","speed":3.2,"reach":2.3,"windup":0.55},
	"wisp":{"name":"Морозный дух","hp":42,"atk":13,"def":2,"xp":35,"gold":7,"loot":"frost_shard","temper":"aggressive","speed":2.25,"reach":6.2,"windup":0.80},
	"troll":{"name":"Каменный великан","hp":180,"atk":25,"def":8,"xp":145,"gold":52,"loot":"troll_core","temper":"aggressive","speed":1.7,"reach":3.2,"windup":1.18},
	"moon_wolf":{"name":"Лунный волк","hp":95,"atk":20,"def":5,"xp":52,"gold":10,"loot":"moon_fang","temper":"aggressive","speed":3.35,"reach":2.2,"windup":.62},
	"moon_bandit":{"name":"Лунный изгнанник","hp":135,"atk":25,"def":8,"xp":76,"gold":16,"loot":"moon_badge","temper":"territorial","speed":2.9,"reach":2.4,"windup":.68},
	"moon_wisp":{"name":"Дух Чёрной звезды","hp":110,"atk":23,"def":6,"xp":70,"gold":14,"loot":"moon_crystal","temper":"aggressive","speed":2.5,"reach":6.2,"windup":.80},
	"moss_warden":{"name":"Мшистый страж","hp":135,"atk":23,"def":7,"xp":85,"gold":18,"loot":"moss_heart","temper":"aggressive","speed":2.25,"reach":2.9,"windup":.85,"night_only":true},
	"midnight_beast":{"name":"Полуночный зверь","hp":200,"atk":30,"def":9,"xp":120,"gold":28,"loot":"night_hide","temper":"aggressive","speed":3.4,"reach":2.7,"windup":.7,"night_only":true}

}
const LOCATIONS:={"grove":"Волчья роща","marsh":"Серебряные топи","ruins":"Сторожевая башня","ridge":"Северный кряж","quarry":"Заброшенный карьер","south":"Южная долина"}
const RUNE_ORDER:=["dawn","river","stone"]
const DEEP_ENEMIES:=["shade","reaver","lich"]
const OBSIDIAN_ENEMIES:=["obsidian_guard","obsidian_mage","obsidian_dragon"]
const TALENTS := {
	"vigor": {"name":"Живучесть","desc":"+12 HP","requires":"","min":2},
	"bulwark": {"name":"Несокрушимость","desc":"+2 защиты","requires":"vigor","min":3},
	"focus": {"name":"Сосредоточение","desc":"+8 MP","requires":"","min":2},
	"channel": {"name":"Проводник рун","desc":"+2 к атаке","requires":"focus","min":3},
	"precision": {"name":"Точный удар","desc":"+1 к броску D20","requires":"","min":2},
	"execution": {"name":"Смертоносный удар","desc":"+15% к критическому урону","requires":"precision","min":3},
	"trap_sense": {"name":"Чутьё ловушек","desc":"Видит нажимные плиты и позволяет обезвредить","requires":"","min":2},
	"runner":{"name":"Долгий путь","desc":"+35 к выносливости","requires":"","min":2},
	"swift":{"name":"Быстроногий","desc":"+0,8 м/с при беге","requires":"runner","min":4},
	"field_blade":{"name":"Мастер выпадов","desc":"+20% урона свободных атак","requires":"precision","min":3},
	"field_guard":{"name":"Стойка стража","desc":"Свободная защита длится дольше","requires":"bulwark","min":4},
	"field_mage":{"name":"Дальняя руна","desc":"Навык в открытом мире достигает 6 м","requires":"focus","min":3},
}

func new_hero(hero: String, race: String, school: String, kingdom:String=ExpeditionKingdoms.UNBOUND) -> bool:
	if not RACES.has(race) or not CLASSES.has(school) or not ExpeditionKingdoms.valid_kingdom(kingdom,true):
		return false
	hero_name = hero.strip_edges().left(24)
	if hero_name.is_empty():
		hero_name = "Арден"
	race_id = race
	class_id = school
	kingdom_id=kingdom
	kingdom_order={"kills":0,"claimed":false}
	attribute_training=ExpeditionKingdoms.zero()
	adventures=ExpeditionAdventureJournal.new()
	interior_origin=""
	interior_kind=""
	temple_record=ExpeditionTemplePuzzle.fresh()
	legion_run=ExpeditionLegionEncounter.new()
	level = 1
	xp = 0
	points = 0
	gold = 38
	training = {"hp": 0, "mp": 0, "atk": 0, "def": 0}
	weapon = str(CLASSES[class_id]["weapon"])
	armor = ""
	accessory = ""
	inventory = {"potion": 3, "ether": 1, "herb": 2, "ore": 1}
	inventory[weapon] = 1
	enemy_hp = {}
	for id in ENEMIES:
		enemy_hp[id] = ENEMIES[id]["hp"]
	quest = 0
	chest_opened = false
	herbs_collected = false
	won = false
	region="dungeon"
	frontier_ore=false
	frontier_herbs=false
	smith_stage=0
	herb_stage=0
	city_reward=false
	talents={}
	deep_quest=false
	deep_clues={}
	deep_runes=0
	deep_attempts=0
	deep_trap=0
	deep_cache=false
	deep_reward=""
	wild_origin="dungeon"
	highland_quest=0
	highland_sites={}
	highland_boss=false
	highland_reward=""
	moon_quest=0
	moon_sites={}
	moon_reward=""
	moon_hunts={}
	for k in MOON_HUNTS:moon_hunts[k]={"count":0,"claimed":false}
	world_minutes=480
	camp_stage=0
	camp_processed=0
	camp_night_kills=0
	survey_claimed=false
	storage={}
	world_destroyed={}
	resource_ready={}
	npc_sim=ExpeditionNpcSimulation.new()
	crafting=ExpeditionCrafting.new()
	guilds=ExpeditionGuilds.new()
	settlement=ExpeditionSettlement.new()
	pets=ExpeditionPetRules.fresh()
	field_spell_slots=[]
	magic_studies={}
	weapon_enchant={}
	for a in ExpeditionFieldAbilities.SKILLS[class_id]:field_spell_slots.append(a.id)
	buildings={}
	companions={"guardian":false,"mystic":false}
	ally_roster=ExpeditionCompanionRules.fresh()
	ally_focus={"guardian":50,"mystic":50}
	companion_guard=false
	field_discoveries={}
	travel_stories={}
	realm_progress=ExpeditionRealms.fresh()
	waystones={}
	contracts={}
	for k in HUNTS:
		contracts[k]={"active":false,"count":0,"completed":0}
	active_enemy = ""
	round_number = 0
	bleeding=0
	restore()
	return true

func record_adventure(event:String,subject:String="")->void:
	adventures.record(event,subject)

func claim_adventure(id:String)->Dictionary:
	if not active_enemy.is_empty() or not adventures.claimable(id):return {}
	var preview:=adventures.reward(id)
	if preview.is_empty() or gold+int(preview.gold)>100000:return {}
	var prize:=adventures.claim(id)
	if prize.is_empty():return {}
	gold+=int(prize.gold)
	award(int(prize.xp))
	return prize

func profession_attributes()->Dictionary:
	var ranks:Dictionary={}
	for role in ExpeditionCrafting.ROLES:
		if (role=="smith" and smith_stage==2) or (role=="herbalist" and herb_stage==2) or (role not in ["smith","herbalist"] and crafting.trained(role)):
			ranks[role]=crafting.rank(role)
	return ranks

func attributes()->Dictionary:
	var a:=ExpeditionKingdoms.attributes(kingdom_id,class_id,profession_attributes())
	for key in a:a[key]+=int(attribute_training[key])
	return a

func attribute_effects()->Dictionary:
	# Neutral legacy characters retain their old combat balance until they
	# explicitly swear an oath. All new heroes choose a kingdom.
	if kingdom_id==ExpeditionKingdoms.UNBOUND:return {"strength":0,"dexterity":0,"intelligence":0,"perception":0}
	var a:=attributes()
	for key in a:a[key]-=ExpeditionKingdoms.BASE
	return a

func choose_kingdom(id:String)->bool:
	if not active_enemy.is_empty() or not ExpeditionKingdoms.can_choose(kingdom_id,id):return false
	var old_mp:int=stats().mp
	kingdom_id=id
	mp+=stats().mp-old_mp
	return true

func train_attribute(id:String)->bool:
	if kingdom_id==ExpeditionKingdoms.UNBOUND or not active_enemy.is_empty() or points<=0 or not attribute_training.has(id) or int(attribute_training[id])>=19:return false
	attribute_training[id]+=1;points-=1
	return true

func stamina_limit()->float:
	return (135.0 if talents.has("runner") else 100.0)+float(attribute_effects().dexterity)*3.0

func sprint_modifier()->float:
	return (0.8 if talents.has("swift") else 0.0)+float(attribute_effects().dexterity)*.08

func kingdom_order_ready()->bool:
	if kingdom_id==ExpeditionKingdoms.UNBOUND or kingdom_order.claimed or not active_enemy.is_empty():return false
	match kingdom_id:
		"earth":return kingdom_order.kills>=3
		"sky":return field_discoveries.size()>=2
		"water":return quantity("herb")>=3
		"underworld":return quantity("ore")>=3
	return false

func claim_kingdom_order()->bool:
	if not kingdom_order_ready():return false
	if kingdom_id=="water":take("herb",3)
	elif kingdom_id=="underworld":take("ore",3)
	kingdom_order.claimed=true
	award(60);gold=mini(100000,gold+25)
	return true

func stats() -> Dictionary:
	var r: Dictionary = RACES[race_id]
	var c: Dictionary = CLASSES[class_id]
	var w: Dictionary = ITEMS.get(weapon, {})
	var a: Dictionary = ITEMS.get(armor, {})
	var trinket:Dictionary=ITEMS.get(accessory,{})
	var attr:=attribute_effects()
	return {"hp": int(r.hp+c.hp+training.hp*8+(level-1)*5+(12 if talents.has("vigor") else 0)), "mp": int(r.mp+c.mp+training.mp*5+int(attr.intelligence)*2+(level-1)*3+(8 if talents.has("focus") else 0)), "atk": int(r.atk+c.atk+training.atk*2+int(attr.strength/2.0)+w.get("atk",0)+trinket.get("atk",0)+level-1+(2 if talents.has("channel") else 0)), "def": int(r.def+c.def+training.def+a.get("def",0)+trinket.get("def",0)+(level-1)/2.0+(2 if talents.has("bulwark") else 0))}

func quantity(id: String) -> int:
	return int(inventory.get(id, 0))

func has_bow()->bool:
	return float(ITEMS.get(weapon,{}).get("bow_range",0.0))>0.0

func weapon_visual()->String:
	return "bow" if has_bow() else str(ITEMS.get(weapon,{}).get("school","blade"))

func skill_name()->String:
	return "Точный выпад" if class_id=="ranger" and not has_bow() else str(CLASSES[class_id].skill)

func bow_reach(skill:bool=false)->float:
	if not has_bow():return 0.0
	return float(ITEMS[weapon].bow_range)+(2.0 if skill and class_id=="ranger" else 0.0)

func bow_damage_factor(distance:float)->float:
	# A bow is powerful at a distance, but shooting during a melee costs power.
	return .78 if distance<=2.1 else 1.0

func set_combat_space(distance:float,clear:bool)->void:
	combat_distance=clampf(distance,0.0,30.0) if is_finite(distance) else 30.0
	combat_visible=clear

func bow_attack_ready(skill:bool=false)->bool:
	return not has_bow() or (combat_visible and combat_distance<=bow_reach(skill))

func give(id: String, count: int=1) -> bool:
	if not ITEMS.has(id) or count <= 0 or quantity(id)+count > 99:
		return false
	inventory[id] = quantity(id)+count
	return true

func take(id: String, count: int=1) -> bool:
	if ExpeditionRealms.relic(id) or count <= 0 or quantity(id)<count:
		return false
	var left := quantity(id)-count
	if left==0:
		inventory.erase(id)
		if weapon_enchant.get("weapon","")==id:weapon_enchant.clear()
	else:
		inventory[id] = left
	return true

func restore() -> void:
	var t := stats()
	hp = t.hp
	mp = t.mp
	ally_focus={"guardian":50,"mystic":50}
	companion_guard=false

func xp_need() -> int:
	return 45+level*15

func award(amount: int) -> void:
	xp = mini(10000,xp+maxi(0,amount))
	while level < 20 and xp >= xp_need():
		xp -= xp_need()
		level += 1
		points += 1
		restore()

func train(id: String) -> bool:
	if not active_enemy.is_empty() or points<=0 or not training.has(id) or training[id]>=20:
		return false
	training[id]+=1
	points-=1
	return true

func equip(id: String) -> bool:
	if not active_enemy.is_empty() or quantity(id)<1 or not ITEMS.has(id):
		return false
	var kind := str(ITEMS[id].type)
	if kind=="weapon":
		weapon = id
	elif kind=="armor":
		armor = id
	elif kind=="accessory":
		if ExpeditionRealms.REALMS.has(region) and id!=ExpeditionRealms.REALMS[region].item:return false
		accessory=id
	else:
		return false
	return true

func shop_price(id:String)->int:
	if not SHOP.has(id):return 0
	var raw:=int(ITEMS[id].price)
	return maxi(1,ceili(float(raw)*0.90)) if guilds.rank("craft")>=2 and ITEMS[id].type in ["tool","supply"] else raw

func buy(id: String) -> bool:
	if not active_enemy.is_empty() or not SHOP.has(id) or gold<shop_price(id) or quantity(id)>=99:
		return false
	gold-=shop_price(id)
	return give(id)

func sell(id: String) -> bool:
	if not active_enemy.is_empty() or not ITEMS.has(id) or int(ITEMS[id].sell)<=0 or (id in [weapon,armor,accessory] and quantity(id)==1) or gold+int(ITEMS[id].sell)>100000:
		return false
	if not take(id):
		return false
	gold+=ITEMS[id].sell
	return true

func craft(id: String) -> bool:
	if not active_enemy.is_empty() or not RECIPES.has(id):
		return false
	var recipe: Dictionary = RECIPES[id]
	if quantity(id)+int(recipe.count)>99:
		return false
	for k in recipe.need:
		if quantity(k)<int(recipe.need[k]):
			return false
	for k in recipe.need:
		take(k,recipe.need[k])
	if not give(id,recipe.count):return false
	record_adventure("craft",id)
	return true

func open_chest() -> bool:
	if chest_opened or not active_enemy.is_empty() or gold>99980 or quantity("crystal")>=99 or quantity("ore")>96 or quantity("potion")>=99:
		return false
	chest_opened=true
	gold+=20
	give("crystal")
	give("ore",3)
	give("potion")
	return true

func harvest() -> bool:
	return gather_resource("herbs")

func resource_remaining(id:String)->int:
	return maxi(0,int(resource_ready.get(id,0))-world_minutes)

func resource_hint(id:String)->String:
	var kind:=ExpeditionResources.kind(id)
	if kind.is_empty():return ""
	var def:Dictionary=ExpeditionResources.KINDS[kind]
	var remaining:=resource_remaining(id)
	if remaining>0:return "%s · восстановление %d сек."%[def.name,ceili(remaining*0.5)]
	if def.tool!="" and quantity(def.tool)==0:return "%s · нужен %s"%[def.name,ExpeditionResources.TOOLS[def.tool]]
	return str(def.name)+" · "+("руками" if def.tool=="" else ExpeditionResources.TOOLS[def.tool])+" · E"

func gather_resource(id:String)->bool:
	var kind:=ExpeditionResources.kind(id)
	if kind.is_empty() or region!=ExpeditionResources.region(id) or not active_enemy.is_empty() or resource_remaining(id)>0:
		return false
	var def:Dictionary=ExpeditionResources.KINDS[kind]
	if def.tool!="" and quantity(def.tool)==0:
		return false
	if not give(def.item,def.count):
		return false
	resource_ready[id]=world_minutes+int(def.minutes)
	record_adventure("gather_resource",kind)
	match id:
		"herbs":herbs_collected=true
		"frontier_ore":frontier_ore=true
		"frontier_herbs":frontier_herbs=true
	return true

func resource_failure(id:String)->String:
	var kind:=ExpeditionResources.kind(id)
	if kind.is_empty():return "Неизвестный ресурс."
	if resource_remaining(id)>0:return resource_hint(id)
	var tool:String=ExpeditionResources.KINDS[kind].tool
	if tool!="" and quantity(tool)==0:return "Нужен инструмент: "+ExpeditionResources.TOOLS[tool]+". У торговца или наставника."
	return "Добыча недоступна: проверь место в рюкзаке."


func accept_quest() -> bool:
	if quest!=0 or not active_enemy.is_empty():
		return false
	quest=1
	return true

func quest_ready() -> bool:
	return quest==1 and chest_opened and enemy_hp.get("warden",1)==0

func claim_quest() -> bool:
	if not quest_ready() or gold>99975 or quantity("potion")>97 or not active_enemy.is_empty():
		return false
	quest=2
	ally_earn("guardian")
	gold+=25
	give("potion",2)
	award(35)
	return true

func gate_open() -> bool:
	return int(enemy_hp.get("warden",1))==0

func finish() -> bool:
	if not gate_open() or won or not active_enemy.is_empty():
		return false
	won=true
	return true

func begin_fight(id: String) -> bool:
	if not active_enemy.is_empty() or not ENEMIES.has(id) or int(enemy_hp.get(id,0))<=0:return false
	if id in OBSIDIAN_ENEMIES:
		if region!="obsidian" or moon_quest<1 or (id=="obsidian_dragon" and not obsidian_gate_open()):return false
	elif id=="golem":
		if region!="frontier" or not won:return false
	elif id in DEEP_ENEMIES:
		if region!="crypt" or not city_reward or (id=="lich" and not deep_gate_open()):return false
	elif region!="dungeon":return false
	active_enemy=id
	combat_stance="balanced"
	set_combat_space(1.8,true)
	round_number=0
	bleeding=0
	return true

func choose_stance(id:String)->bool:
	if active_enemy.is_empty() or not STANCES.has(id):return false
	combat_stance=id
	return true

func intent() -> String:
	if (round_number+1)%3==0:
		match active_enemy:
			"shade":return "Тень рассеивается · +2 КД"
			"reaver":return "Жнец рубит · кровотечение"
			"lich","obsidian_mage":return "Проклятие · истощает ману"
			"obsidian_dragon":return "Дыхание обсидиана · укройся"
		return "Мощный замах"
	return "Обычная атака"+(" · кровь "+str(bleeding) if bleeding>0 else "")

func multiplier(id: String, school: String) -> float:
	var e: Dictionary=ENEMIES[id]
	if school in e.weak:
		return 1.25
	if school in e.resist:
		return 0.8
	return 1.0

func combat_preview(action: String) -> Dictionary:
	if active_enemy.is_empty():
		return {}
	var e: Dictionary=ENEMIES[active_enemy]
	var t:=stats()
	var skill:=action=="skill"
	var arcana:=battle_magic(action)
	var school:=str(arcana.element if not arcana.is_empty() else ITEMS[weapon].school if has_bow() else CLASSES[class_id].school if skill else ITEMS.get(weapon,{}).get("school","blade"))
	var power: float=float(t.atk)*float(arcana.power)-float(e.def)*(.5 if arcana.element=="shock" else 1.0) if not arcana.is_empty() else (float(t.atk)*1.6+3.0-float(e.def)*0.5) if skill else (float(t.atk)-float(e.def))
	if has_bow() and arcana.is_empty():power*=bow_damage_factor(combat_distance)
	var stance:Dictionary=STANCES.get(combat_stance,STANCES.balanced)
	var rune:=ExpeditionMagic.active(self) if arcana.is_empty() else ""
	var rune_bonus:=ExpeditionMagic.bonus(rune,int(e.def),false,"fire" in e.resist)
	var amount:=maxi(1,roundi(power*multiplier(active_enemy,school)*float(stance.damage)))+rune_bonus
	var attack_bonus:=mini(10,3+level+int(t.atk/5.0)+(1 if talents.has("precision") else 0))
	attack_bonus+=int(stance.bonus)+int(attribute_effects().perception/2.0)
	if has_bow() and skill and class_id=="ranger" and combat_distance>2.1:attack_bonus+=2
	var dc:=int(e.ac)+(2 if active_enemy=="shade" and (round_number+1)%3==0 else 0)
	var chance:=5+5*maxi(0,20-maxi(2,dc-attack_bonus))
	return {"school":school,"damage":amount,"bonus":attack_bonus,"dc":dc,"chance":clampi(chance,5,95),"multiplier":multiplier(active_enemy,school),"cost":int(arcana.cost) if not arcana.is_empty() else int(CLASSES[class_id].cost) if skill else 0,"rune":rune,"rune_bonus":rune_bonus}

func battle_magic(action:String)->Dictionary:
	if not action in ["magic:0","magic:1"]:return {}
	var slot:=int(action.trim_prefix("magic:"))
	var spell:=field_spell(slot)
	return spell if ExpeditionMagic.known(str(spell.get("id","")),magic_studies) else {}

func can_battle_magic(slot:int)->bool:
	if active_enemy.is_empty():return false
	var ability:=battle_magic("magic:"+str(slot))
	if ability.is_empty() or mp<int(ability.cost):return false
	if ability.kind=="heal":return hp<stats().hp
	if ability.kind=="guard":return true
	return combat_visible and combat_distance<=float(ability.range)

## Supplied D20 rolls are generated exactly once by the controller. No
## wall-clock or renderer dependency: the turn transaction is deterministic.
func turn(action: String, attack_roll: int, enemy_roll: int, pet_support:bool=false) -> Dictionary:
	var arcana:=battle_magic(action)
	if active_enemy.is_empty() or attack_roll<1 or attack_roll>20 or enemy_roll<1 or enemy_roll>20 or (not action in ["attack","skill","guard","potion","ether","retreat"] and arcana.is_empty()):
		return {}
	if not arcana.is_empty() and not can_battle_magic(int(action.trim_prefix("magic:"))):return {}
	var e: Dictionary=ENEMIES[active_enemy]
	var id:=active_enemy
	var t:=stats()
	if action in ["attack","skill"] and not bow_attack_ready(action=="skill"):
		return {}
	if action=="skill" and mp<int(CLASSES[class_id].cost):
		return {}
	if action=="potion" and (quantity("potion")==0 or hp>=t.hp):
		return {}
	if action=="ether" and (quantity("ether")==0 or mp>=t.mp):
		return {}
	if action=="retreat":
		active_enemy=""
		round_number=0
		bleeding=0
		return {"text":"Ты отступил. Раны врага сохранились.","retreat":true}
	var result := {"hero_hit":0,"enemy_hit":0,"victory":false,"defeat":false,"text":""}
	var lines: PackedStringArray=[]
	var frost_factor:=1.0
	var magic_guard:=false
	if not arcana.is_empty() and arcana.kind in ["heal","guard"]:
		mp-=int(arcana.cost)
		result["magic"]=arcana.id
		if arcana.kind=="heal":
			var healed:=mini(int(arcana.heal),int(t.hp)-hp)
			hp+=healed
			lines.append(arcana.name+" · +"+str(healed)+" HP")
		else:
			magic_guard=true
			lines.append(arcana.name+" · ответный урон вдвое меньше")
	elif action in ["attack","skill"] or not arcana.is_empty():
		var p:=combat_preview(action)
		if not arcana.is_empty():
			mp-=p.cost
			result["magic"]=arcana.id
		elif action=="skill":
			mp-=p.cost
			if class_id=="cleric":
				hp=mini(t.hp,hp+12)
		var hit: bool=attack_roll==20 or (attack_roll!=1 and attack_roll+int(p.bonus)>=int(p.dc))
		var damage:int=roundi(float(p.damage-p.rune_bonus)*((1.75 if talents.has("execution") else 1.6) if attack_roll==20 else 1.0))+ExpeditionMagic.bonus(p.rune,int(e.def),attack_roll==20,"fire" in e.resist) if hit else 0
		if hit and not str(p.rune).is_empty():
			result["rune"]=p.rune
			lines.append("Руна · "+str(ExpeditionMagic.SCHOOLS[p.rune].rune))
			if p.rune=="frost":frost_factor=.75
			if p.rune=="ward":hp=mini(int(t.hp),hp+2)
		if hit and not arcana.is_empty() and arcana.kind=="slow":frost_factor=.70
		enemy_hp[id]=maxi(0,int(enemy_hp[id])-damage)
		result.hero_hit=damage
		result["hero_critical"]=hit and attack_roll==20
		lines.append(("Крит! " if attack_roll==20 else "")+str(damage)+" урона · D20 "+str(attack_roll)) 
		if int(enemy_hp[id])==0:
			active_enemy=""
			round_number=0
			bleeding=0
			gold=mini(100000,gold+int(e.gold))
			give("ore")
			if id=="warden":
				give("warden_blade")
			else:
				give("herb")
			award(e.xp)
			ExpeditionPetRules.gain_victory(pets)
			result.victory=true
			lines.append(e.name+" повержен! +"+str(e.gold)+" ◉")
			result.text=" | ".join(lines)
			return result
	elif action=="guard":
		mp=mini(t.mp,mp+5)
		lines.append("Защита · +5 MP")
	elif action=="potion":
		take("potion")
		hp=mini(t.hp,hp+30)
		lines.append("Зелье · до +30 HP")
	elif action=="ether":
		take("ether")
		mp=mini(t.mp,mp+18)
		lines.append("Эликсир · до +18 MP")
	if pet_support:
		var pet_id:=ExpeditionPetRules.active_id(pets)
		if pet_id=="wolf":
			var support:=ExpeditionPetRules.act(self,pets,"attack",int(enemy_hp[id]))
			if not support.is_empty():
				enemy_hp[id]=maxi(1,int(enemy_hp[id])-int(support.amount))
				result["pet_kind"]="attack";result["pet_amount"]=support.amount
				lines.append("Питомец · "+str(support.amount)+" урона")
		elif pet_id=="wisp":
			var support:=ExpeditionPetRules.act(self,pets,"heal")
			if not support.is_empty():
				result["pet_kind"]="heal";result["pet_amount"]=support.amount
				lines.append("Питомец · +"+str(support.amount)+" HP")
	round_number+=1
	var approaching:=has_bow() and combat_distance>2.1
	if approaching:
		result["enemy_advance"]=minf(3.2,maxf(0.0,combat_distance-1.6))*frost_factor
		lines.append(e.name+" сокращает дистанцию вместо атаки")
	var power:=1.6 if round_number%3==0 else 1.0
	var enemy_damage:=0
	if not approaching and (not has_bow() or combat_visible) and (enemy_roll==20 or (enemy_roll!=1 and enemy_roll+3>=10+int(t.def))):
		enemy_damage=maxi(1,roundi(float(e.atk)*power-float(t.def)))
		if enemy_roll==20:
			enemy_damage=roundi(enemy_damage*1.5)
		enemy_damage=maxi(1,roundi(enemy_damage*float(STANCES.get(combat_stance,STANCES.balanced).incoming)))
		if action=="guard":
			enemy_damage=maxi(1,roundi(enemy_damage*0.33))
		if magic_guard:enemy_damage=maxi(1,roundi(enemy_damage*.5))
		enemy_damage=maxi(1,roundi(enemy_damage*frost_factor))
	if bleeding>0:
		var tick_damage:=1 if action=="guard" else 3
		enemy_damage+=tick_damage
		bleeding-=1
		lines.append("Кровотечение · −"+str(tick_damage)+" HP")
	if round_number%3==0 and enemy_damage>0 and action!="guard":
		if id=="reaver":
			bleeding=2
			lines.append("Рана: кровотечение два хода")
		elif id in ["lich","obsidian_mage","obsidian_dragon"]:
			var drain:=mini(mp,6)
			mp-=drain
			lines.append("Проклятие · −"+str(drain)+" MP")
	if companion_guard:
		enemy_damage=ceili(enemy_damage*ally_guard_factor())
		companion_guard=false
	if pet_support and ExpeditionPetRules.active_id(pets)=="ram":
		var support:=ExpeditionPetRules.act(self,pets,"guard",enemy_damage)
		if not support.is_empty():
			enemy_damage-=int(support.amount)
			result["pet_kind"]="guard";result["pet_amount"]=support.amount
			lines.append("Питомец прикрыл · −"+str(support.amount)+" урона")
	hp=maxi(0,hp-enemy_damage)
	result.enemy_hit=enemy_damage
	result["enemy_critical"]=enemy_damage>0 and enemy_roll==20
	if not approaching or enemy_damage>0:lines.append(e.name+": −"+str(enemy_damage)+" HP · D20 "+str(enemy_roll))
	if hp==0:
		enemy_hp[id]=e.hp
		active_enemy=""
		round_number=0
		bleeding=0
		gold-=floori(gold*0.2)
		restore()
		result.defeat=true
		lines.append("Ты очнулся у костра. Потеря 20% золота.")
	result.text=" | ".join(lines)
	return result

func can_enter_interior(kind:String)->bool:
	return active_enemy.is_empty() and ExpeditionInteriorRoutes.exists(region,kind) and interior_origin.is_empty() and interior_kind.is_empty()

func enter_interior(kind:String)->bool:
	if not can_enter_interior(kind):return false
	interior_origin=region;interior_kind=kind;region="interior"
	return true

func tavern_meal(id:String,takeaway:bool=false)->bool:
	if region!="interior" or interior_kind!="tavern" or not active_enemy.is_empty() or not ExpeditionInteriorRoutes.MENU.has(id):return false
	var price:int=int(ExpeditionInteriorRoutes.MENU[id])
	if gold<price:return false
	if takeaway:
		if not give(id):return false
	else:
		var t:=stats()
		if hp>=t.hp and mp>=t.mp:return false
		hp=mini(t.hp,hp+int(ITEMS[id].heal_hp))
		mp=mini(t.mp,mp+int(ITEMS[id].heal_mp))
	gold-=price
	return true

func inn_rest()->bool:
	if region!="interior" or interior_kind!="inn" or not active_enemy.is_empty() or gold<ExpeditionInteriorRoutes.ROOM_PRICE:return false
	gold-=ExpeditionInteriorRoutes.ROOM_PRICE
	restore()
	advance_world(480)
	return true

func can_travel(destination:String)->bool:
	if not active_enemy.is_empty() or region==destination:
		return false
	if region=="interior":return ExpeditionInteriorRoutes.exists(interior_origin,interior_kind) and destination==interior_origin
	if destination=="interior":return false
	if ExpeditionRaidRoutes.RAIDS.has(region):return destination==ExpeditionRaidRoutes.RAIDS[region].origin
	if ExpeditionRaidRoutes.RAIDS.has(destination):return region==ExpeditionRaidRoutes.RAIDS[destination].origin and level>=int(ExpeditionRaidRoutes.RAIDS[destination].min)
	if ExpeditionRealms.REALMS.has(region):return destination==ExpeditionRealms.REALMS[region].origin
	if ExpeditionRealms.REALMS.has(destination):return region==ExpeditionRealms.REALMS[destination].origin and ExpeditionRealms.permitted(self,destination)
	if region=="moonwood":return destination=="highlands" or (destination=="obsidian" and moon_quest>=1 and moon_sites.size()==3)
	if region=="obsidian":return destination=="moonwood"
	if destination=="moonwood":return region=="highlands" and highland_quest==2
	if destination=="highlands":
		return region=="wilds" and level>=3
	if region=="highlands":
		return destination=="wilds"
	if region=="crypt":
		return destination=="frontier"
	if destination=="crypt":
		return region=="frontier" and city_unlocked() and city_reward
	# River Harbour is a safe starter town; the eastern city, golem and
	# crypt remain story-gated. No forest excursion can trap a new hero.
	return region in ["dungeon","frontier","wilds"] and destination in ["dungeon","frontier","wilds"]

func travel(destination:String)->bool:
	if not can_travel(destination):
		return false
	if region=="interior":
		interior_origin="";interior_kind=""
		region=destination
		return true
	if destination=="wilds" and region in ["dungeon","frontier"]:
		wild_origin=region
	if region=="legion_fort" and not legion_run.finished():legion_run.reset()
	region=destination
	record_adventure("visit",destination)
	return true

func activate_waystone(id:String)->bool:
	if not active_enemy.is_empty() or waystones.has(id) or not ExpeditionWaystones.permitted(id,self):return false
	if ExpeditionWaystones.STONES[id].region!=region:return false
	waystones[id]=true
	record_adventure("discover","stone_"+id)
	return true

func can_waystone_travel(origin:String,destination:String)->bool:
	return active_enemy.is_empty() and origin!=destination and gold>=ExpeditionWaystones.FARE and waystones.has(origin) and waystones.has(destination) and ExpeditionWaystones.permitted(origin,self) and ExpeditionWaystones.permitted(destination,self) and ExpeditionWaystones.STONES[origin].region==region

func waystone_travel(origin:String,destination:String)->bool:
	if not can_waystone_travel(origin,destination):return false
	var next_region:String=ExpeditionWaystones.STONES[destination].region
	gold-=ExpeditionWaystones.FARE
	# Only the two valid legacy approach regions may be stored in wild_origin.
	if next_region=="wilds" and region=="frontier":wild_origin="frontier"
	region=next_region
	record_adventure("visit",next_region)
	advance_world(ExpeditionWaystones.MINUTES)
	return true

func gather_frontier(id:String)->bool:
	return id in ["frontier_ore","frontier_herbs"] and gather_resource(id)

func profession(id:String)->bool:
	if region!="frontier" or not active_enemy.is_empty():
		return false
	if id=="smith_accept" and smith_stage==0:
		smith_stage=1
		if quantity("pickaxe")==0:give("pickaxe")
		return true
	if id=="herb_accept" and herb_stage==0:
		herb_stage=1
		if quantity("herbal_knife")==0:give("herbal_knife")
		return true
	if id=="smith_craft" and smith_stage==1 and frontier_ore and quantity("gray_ore")>=3 and quantity("forge_hammer")==0:
		take("gray_ore",3)
		give("forge_hammer")
		record_adventure("craft","forge_hammer")
		smith_stage=2
		award(45)
		return true
	if id=="herb_craft" and herb_stage==1 and frontier_herbs and quantity("silverleaf")>=3 and quantity("potion")<=97:
		take("silverleaf",3)
		give("silver_brew")
		record_adventure("craft","silver_brew")
		give("potion",2)
		herb_stage=2
		ally_earn("mystic")
		award(30)
		return true
	return false

func city_unlocked()->bool:
	return won and smith_stage==2 and int(enemy_hp.get("golem",1))==0

func claim_city()->bool:
	if region!="frontier" or not city_unlocked() or city_reward or not active_enemy.is_empty() or gold>99960 or quantity("iron_guard")>=99:
		return false
	city_reward=true
	gold+=40
	give("iron_guard")
	award(55)
	return true

func accept_deep_quest()->bool:
	if region!="crypt" or deep_quest or not active_enemy.is_empty():
		return false
	deep_quest=true
	return true

func read_clue(id:String)->bool:
	if region!="crypt" or not active_enemy.is_empty() or not id in RUNE_ORDER or deep_clues.has(id):
		return false
	deep_clues[id]=true
	record_adventure("discover","clue_"+id)
	return true

func place_rune(id:String)->bool:
	if region!="crypt" or not deep_quest or not active_enemy.is_empty() or deep_runes>=3 or deep_clues.size()!=3 or deep_attempts>=3 or not id in RUNE_ORDER:
		return false
	if RUNE_ORDER[deep_runes]!=id:
		deep_runes=0
		deep_attempts+=1
		mp=maxi(0,mp-3)
		return false
	deep_runes+=1
	return true

func deep_gate_open()->bool:
	return deep_quest and deep_runes==3 and int(enemy_hp.get("shade",1))==0 and int(enemy_hp.get("reaver",1))==0

func trigger_trap()->bool:
	if region!="crypt" or not active_enemy.is_empty() or deep_trap!=0:
		return false
	deep_trap=1
	hp=maxi(1,hp-14)
	return true

func disarm_trap()->bool:
	if region!="crypt" or not talents.has("trap_sense") or deep_trap!=0 or not active_enemy.is_empty():
		return false
	deep_trap=2
	award(18)
	return true

func open_deep_cache()->bool:
	if region!="crypt" or deep_cache or not active_enemy.is_empty() or quantity("potion")>97 or gold>99972:
		return false
	deep_cache=true
	give("potion",2)
	gold+=28
	return true

func claim_deep(id:String)->bool:
	if region!="crypt" or not deep_gate_open() or int(enemy_hp.get("lich",1))!=0 or deep_reward!="" or not active_enemy.is_empty() or not id in ["deep_mail","deep_edge"] or quantity(id)>=99:
		return false
	if not give(id):
		return false
	deep_reward=id
	award(75)
	return true

func talent_available(id:String)->bool:
	return TALENTS.has(id) and not talents.has(id) and active_enemy.is_empty() and points>0 and level>=int(TALENTS[id].min) and (TALENTS[id].requires=="" or talents.has(TALENTS[id].requires))

func learn_talent(id:String)->bool:
	if not talent_available(id):
		return false
	talents[id]=true
	points-=1
	return true

func hunt_accept(kind:String)->bool:
	if region!="wilds" or not HUNTS.has(kind) or contracts[kind].active or contracts[kind].completed>=999:
		return false
	contracts[kind].active=true
	contracts[kind].count=0
	return true

func hunt_claim(kind:String)->bool:
	if region!="wilds" or not HUNTS.has(kind) or not contracts[kind].active or int(contracts[kind].count)<int(HUNTS[kind].need):
		return false
	contracts[kind].active=false
	contracts[kind].count=0
	contracts[kind].completed+=1
	gold=mini(100000,gold+int(HUNTS[kind].gold))
	award(HUNTS[kind].xp)
	return true

func is_field_region()->bool:
	return region in ["wilds","highlands","moonwood","skyrealm","undersea","underworld","seal_temple","legion_fort"]

func valid_field_kind(kind:String)->bool:
	if not FIELD_MOBS.has(kind):return false
	var raid:=ExpeditionRaidRoutes.mob_region(kind)
	if not raid.is_empty():
		if region!=raid:return false
		if raid=="seal_temple":return not temple_record.guard if kind=="temple_guard" else ExpeditionTemplePuzzle.gate_open(temple_record) and not temple_record.boss
		for spec in legion_run.spawn_specs():
			if spec.id==kind:return true
		return false
	var realm:=ExpeditionRealms.record_for_mob(kind)
	if not realm.is_empty():return region==realm and ExpeditionRealms.permitted(self,realm) and (not ExpeditionRealms.is_boss(kind) or not realm_progress[realm].boss)
	if bool(FIELD_MOBS[kind].get("night_only",false)) and not is_night():return false
	return (region=="highlands" and kind in HIGHLAND_MOBS) or (region=="moonwood" and (MOON_HUNTS.has(kind) or kind=="midnight_beast")) or (region=="wilds" and not kind in HIGHLAND_MOBS and not MOON_HUNTS.has(kind) and kind!="midnight_beast")

func field_kill(kind:String)->bool:
	if not valid_field_kind(kind) or (kind=="troll" and highland_boss):
		return false
	if ExpeditionRaidRoutes.mob_region(kind)=="seal_temple":
		var result:=ExpeditionTemplePuzzle.defeat(temple_record,kind)
		if not result.ok:return false
		temple_record=result.record
		record_adventure("field_kill",kind)
		return true
	if ExpeditionRaidRoutes.mob_region(kind)=="legion_fort":
		if not legion_run.record_kill(kind):return false
		if legion_run.finished():record_adventure("field_kill",kind)
		return true
	var mob:Dictionary=FIELD_MOBS[kind]
	ExpeditionRealms.record_kill(self,kind)
	record_adventure("field_kill",kind)
	if kingdom_id=="earth" and kind=="wolf":kingdom_order.kills=mini(3,int(kingdom_order.kills)+1)
	guilds.record(kind)
	gold=mini(100000,gold+int(mob.gold))
	give(mob.loot)
	if kind=="wolf":
		give("wolf_meat")
	award(mob.xp)
	ExpeditionPetRules.gain_victory(pets)
	if contracts.has(kind) and contracts[kind].active:
		contracts[kind].count=mini(int(HUNTS[kind].need),int(contracts[kind].count)+1)
	if region=="moonwood" and moon_quest>=1 and MOON_HUNTS.has(kind) and not moon_hunts[kind].claimed:
		moon_hunts[kind].count=mini(int(MOON_HUNTS[kind].need),int(moon_hunts[kind].count)+1)
	if kind=="troll":
		highland_boss=true
	if region=="wilds" and camp_stage==3 and is_night():
		camp_night_kills=mini(3,camp_night_kills+1)
	return true

func discover_field(id:String)->bool:
	if region!="wilds" or not LOCATIONS.has(id) or field_discoveries.has(id):
		return false
	field_discoveries[id]=true
	record_adventure("discover","wild_"+id)
	award(18)
	return true

func temple_activate(id:String)->Dictionary:
	if region!="seal_temple" or not active_enemy.is_empty():return {}
	var result:=ExpeditionTemplePuzzle.activate(temple_record,id)
	if result.ok:temple_record=result.record
	return result

func claim_temple()->bool:
	if region!="seal_temple" or gold>99900 or quantity("seal_amulet")!=0 or not active_enemy.is_empty():return false
	var result:=ExpeditionTemplePuzzle.claim(temple_record)
	if not result.ok:return false
	temple_record=result.record
	give("seal_amulet");gold+=100;award(160)
	return true

func claim_fort(id:String,cell:Vector2i)->bool:
	if region!="legion_fort" or not active_enemy.is_empty() or not ExpeditionLegionEncounter.REWARDS.has(id):return false
	var reward:Dictionary=ExpeditionLegionEncounter.REWARDS[id]
	var prize:=legion_run.claim_reward(id,cell,quantity(id)==0 and gold+int(reward.gold)<=100000)
	if prize.is_empty():return false
	give(id);gold+=int(prize.gold);award(int(prize.xp))
	return true

func field_damage(kind:String,skill:bool,roll:int,distance:float=1.8)->int:
	if not valid_field_kind(kind) or roll<1 or roll>20:
		return 0
	var cost:int=int(CLASSES[class_id].cost)
	if has_bow() and (not is_finite(distance) or distance<0 or distance>bow_reach(skill)):
		return 0
	if skill and mp<cost:
		return 0
	if skill:
		mp-=cost
		if class_id=="cleric":
			hp=mini(stats().hp,hp+8)
	if roll==1:
		return 0
	var power:=float(stats().atk)+(5.0 if skill else 0.0)-float(FIELD_MOBS[kind].def)
	if has_bow():power*=bow_damage_factor(distance)
	if talents.has("field_blade"):
		power*=1.2
	return maxi(1,roundi(power*(1.6 if roll==20 else 1.0)))+field_rune_bonus(kind,roll)

func field_rune_bonus(kind:String,roll:int)->int:
	if roll<2 or roll>20 or not FIELD_MOBS.has(kind):return 0
	var rune:=ExpeditionMagic.active(self)
	if rune=="ward":hp=mini(int(stats().hp),hp+2)
	return ExpeditionMagic.bonus(rune,int(FIELD_MOBS[kind].def),roll==20)

func can_build(kind:String,c:Vector2i)->bool:
	var key:=ExpeditionBuildRules.cell_key(c)
	if region!="wilds" or not ExpeditionBuildRules.BLUEPRINTS.has(kind) or not ExpeditionBuildRules.allowed_plot(c) or buildings.has(key) or buildings.size()>=ExpeditionBuildRules.MAX_BUILDINGS:
		return false
	var natural:=ExpeditionBuildRules.natural_kind(c)
	if natural!="" and not world_destroyed.has(key):
		return false
	for item in ExpeditionBuildRules.BLUEPRINTS[kind].need:
		if quantity(item)<int(ExpeditionBuildRules.BLUEPRINTS[kind].need[item]):
			return false
	return true

func construct(kind:String,c:Vector2i)->bool:
	if not can_build(kind,c):
		return false
	for item in ExpeditionBuildRules.BLUEPRINTS[kind].need:
		take(item,ExpeditionBuildRules.BLUEPRINTS[kind].need[item])
	buildings[ExpeditionBuildRules.cell_key(c)]=kind
	if kind=="storehouse":
		storage[ExpeditionBuildRules.cell_key(c)]={}
	return true

func break_natural(c:Vector2i)->bool:
	var key:=ExpeditionBuildRules.cell_key(c)
	var kind:=ExpeditionBuildRules.natural_kind(c)
	if region!="wilds" or kind=="" or world_destroyed.has(key) or buildings.has(key) or not active_enemy.is_empty():
		return false
	var data:Dictionary=ExpeditionBuildRules.NATURAL[kind]
	var tool:=ExpeditionResources.natural_tool(kind)
	if tool!="" and quantity(tool)==0:return false
	# No reward twice until regeneration, including after reload.
	if not give(data.loot,data.count):
		return false
	world_destroyed[key]=true
	record_adventure("gather_resource","natural_"+kind)
	var duration:=ExpeditionResources.natural_minutes(kind)
	if duration>0:resource_ready["natural:"+key]=world_minutes+duration
	return true

func regrow_natural(c:Vector2i)->bool:
	var key:=ExpeditionBuildRules.cell_key(c)
	var id:="natural:"+str(key)
	if not world_destroyed.has(key) or buildings.has(key) or not resource_ready.has(id) or resource_remaining(id)>0:
		return false
	world_destroyed.erase(key)
	resource_ready.erase(id)
	return true

func demolish(c:Vector2i)->bool:
	var key:=ExpeditionBuildRules.cell_key(c)
	if region!="wilds" or not buildings.has(key):
		return false
	if settlement.uses_building(key) or (storage.has(key) and not storage[key].is_empty()):
		return false
	storage.erase(key)
	buildings.erase(key)
	return true

func ally_owned(role:String)->bool:
	return ally_roster.has(role) and ExpeditionCompanionRules.owned(ally_roster[role],world_minutes)

func ally_active(role:String)->bool:
	return ally_roster.has(role) and ExpeditionCompanionRules.active(ally_roster[role],world_minutes)

func ally_mode(role:String)->String:
	return str(ally_roster.get(role,{}).get("mode","reserve"))

func ally_rank(role:String)->int:
	return ExpeditionCompanionRules.level(ally_roster.get(role,{}))

func ally_points(role:String)->int:
	return ExpeditionCompanionRules.points(ally_roster.get(role,{}))

func ally_skill(role:String,id:String)->int:
	return ExpeditionCompanionRules.skill(ally_roster.get(role,{}),id)

func sync_ally(role:String)->void:
	var entry:Dictionary=ally_roster[role]
	if not bool(entry.permanent) and int(entry.until)>0 and int(entry.until)<=world_minutes:
		entry.until=0
		entry.mode="reserve"
	companions[role]=ally_active(role)
	if role=="guardian" and not companions[role]:companion_guard=false

func ally_status(role:String)->String:
	if not ally_roster.has(role):return ""
	var entry:Dictionary=ally_roster[role]
	var membership:="Постоянный спутник" if entry.permanent else ("Контракт: %d игровых мин. (~%d сек. движения)"%[maxi(0,int(entry.until)-world_minutes),ceili(float(maxi(0,int(entry.until)-world_minutes))*.5)] if ally_owned(role) else ("Доступен после поручения Радану" if role=="guardian" else "Доступна после обучения у Элины"))
	if not ally_owned(role) and not entry.permanent:membership+=" или найма в Гавани"
	return "%s · Ур. %d · опыт %d · очки %d · концентрация %d/50 · %s"%[membership,ally_rank(role),entry.xp,ally_points(role),ally_focus[role],ExpeditionCompanionRules.MODES[str(entry.mode)]]

func ally_can_hire(role:String)->bool:
	return ally_roster.has(role) and region=="frontier" and active_enemy.is_empty() and not ally_owned(role) and gold>=int(ExpeditionCompanionRules.FEES[role]) and world_minutes<=1000000000-ExpeditionCompanionRules.CONTRACT_MINUTES

func ally_hire(role:String)->bool:
	if not ally_can_hire(role):return false
	gold-=int(ExpeditionCompanionRules.FEES[role])
	ally_roster[role].until=world_minutes+ExpeditionCompanionRules.CONTRACT_MINUTES
	ally_roster[role].mode="follow"
	ally_focus[role]=50
	sync_ally(role)
	return true

func ally_earn(role:String)->bool:
	if not ally_roster.has(role) or bool(ally_roster[role].permanent):return false
	if (role=="guardian" and quest!=2) or (role=="mystic" and herb_stage!=2):return false
	var was_owned:=ally_owned(role)
	ally_roster[role].permanent=true
	ally_roster[role].until=0
	if not was_owned:
		ally_roster[role].mode="follow"
		ally_focus[role]=50
	sync_ally(role)
	return true

func ally_can_order(role:String,mode:String)->bool:
	if not ally_owned(role) or not ExpeditionCompanionRules.valid_mode(role,mode) or not active_enemy.is_empty():return false
	if (mode=="wait" or ally_mode(role)=="wait") and region!="frontier":return false
	return true

func ally_order(role:String,mode:String)->bool:
	if not ally_can_order(role,mode):return false
	ally_roster[role].mode=mode
	if role=="guardian" and mode in ["avoid","wait","reserve"]:companion_guard=false
	sync_ally(role)
	return true

func ally_can_upgrade(role:String,id:String)->bool:
	return ally_owned(role) and active_enemy.is_empty() and ExpeditionCompanionRules.SKILLS.has(id) and ally_points(role)>0 and ally_skill(role,id)<3

func ally_upgrade(role:String,id:String)->bool:
	if not ally_can_upgrade(role,id):return false
	ally_roster[role].skills[id]+=1
	return true

func ally_gain(role:String,amount:int)->void:
	if ally_owned(role) and amount>0:
		ally_roster[role].xp=mini(ExpeditionCompanionRules.MAX_XP,int(ally_roster[role].xp)+amount)
		guilds.record("ally")

func ally_cost(role:String,action:String)->int:
	if action=="gather":return maxi(1,6-ally_skill(role,"gathering")-ally_skill(role,"discipline"))
	var base:=8 if action=="heal" else 4 if action=="guard" else 3
	return maxi(1,base-ally_skill(role,"discipline"))

func ally_damage(role:String,field:bool=false)->int:
	return (7 if field and role=="guardian" else 5 if field else 6 if role=="guardian" else 4)+2*ally_skill(role,"power")

func ally_healing(role:String)->int:
	return 10+4*ally_skill(role,"support")

func ally_guard_factor()->float:
	return 0.65-0.1*ally_skill("guardian","support")

func ally_action(role:String,action:String)->bool:
	if not ally_active(role) or ally_mode(role)=="avoid" or not action in ["attack","guard","heal"]:
		return false
	var mode:=ally_mode(role)
	if (mode=="guard" and action!="guard") or (mode=="heal" and action!="heal") or (mode=="attack" and action!="attack"):
		return false
	var cost:=ally_cost(role,action)
	if int(ally_focus[role])<cost or (action=="heal" and (role!="mystic" or hp>=stats().hp)) or (action=="guard" and (role!="guardian" or companion_guard)):
		return false
	if action in ["attack","guard"] and active_enemy.is_empty() and not is_field_region():return false
	if action=="attack" and active_enemy!="" and int(enemy_hp.get(active_enemy,0))<=1:return false
	ally_focus[role]-=cost
	if action=="heal":
		hp=mini(stats().hp,hp+ally_healing(role))
	elif action=="guard":
		companion_guard=true
	elif active_enemy!="":
		# A companion assists, but cannot take the final blow or bypass
		# normal boss-reward and gate logic.
		enemy_hp[active_enemy]=maxi(1,int(enemy_hp[active_enemy])-ally_damage(role))
	ally_gain(role,4 if action=="guard" else 5)
	record_adventure("ally_action",action)
	return true

func ally_gather_resource(role:String,id:String)->bool:
	if not ally_active(role) or int(ally_focus[role])<ally_cost(role,"gather"):return false
	if not gather_resource(id):return false
	ally_focus[role]-=ally_cost(role,"gather")
	ally_gain(role,7)
	guilds.record("ally_gather")
	record_adventure("ally_gather",role)
	return true

func advance_world(minutes:int)->void:
	var previous:=world_minutes
	world_minutes=mini(1000000000,world_minutes+clampi(minutes,0,1440))
	npc_sim.advance(world_minutes-previous)
	settlement.advance(world_minutes-previous,buildings,storage)
	# Slow passive concentration recovery; active abilities consume
	# substantially more, so a player cannot maintain infinite combat aid.
	var recovery:=floori(float(world_minutes)/30.0)-floori(float(previous)/30.0)
	for role in ExpeditionCompanionRules.ROLES:
		sync_ally(role)
		if ally_active(role) and recovery>0 and active_enemy.is_empty():
			ally_focus[role]=mini(50,int(ally_focus[role])+recovery)

func is_night()->bool:
	var hour:=int(world_minutes%1440)/60
	return hour<6 or hour>=18

func clock_label()->String:
	return "День %d · %02d:%02d"%[(world_minutes/1440)+1,(world_minutes%1440)/60,world_minutes%60]

func camp_requirements(required:Array)->bool:
	for plot in ExpeditionBuildRules.PLOTS:
		var types:Dictionary={}
		for key in buildings:
			if plot.has_point(ExpeditionBuildRules.parse_cell(key)):
				types[buildings[key]]=true
		var ready:=true
		for kind in required:
			if not types.has(kind):
				ready=false
		if ready:
			return true
	return false

func camp_ready()->bool:
	match camp_stage:
		1:return camp_requirements(["floor","tent","campfire"])
		2:return camp_requirements(["sawmill","forge","storehouse"]) and camp_processed>=3
		3:return camp_night_kills>=3
	return false

func camp_advance()->bool:
	if region!="wilds":
		return false
	if camp_stage==0:
		camp_stage=1
		return true
	if not camp_ready():
		return false
	var reward:Dictionary=ExpeditionBuildRules.CAMP_REWARDS[camp_stage-1]
	camp_stage+=1
	gold=mini(100000,gold+int(reward.gold))
	award(reward.xp)
	return true

func claim_survey()->bool:
	if region!="wilds" or survey_claimed or field_discoveries.size()!=LOCATIONS.size():
		return false
	survey_claimed=true
	gold=mini(100000,gold+40)
	award(90)
	return true

func process_resource(cell:String,recipe_id:String)->bool:
	if region!="wilds" or not buildings.has(cell) or not ExpeditionBuildRules.PROCESS.has(recipe_id):
		return false
	var recipe:Dictionary=ExpeditionBuildRules.PROCESS[recipe_id]
	if buildings[cell]!=recipe.station or quantity(recipe_id)+int(recipe.count)>99:
		return false
	for item in recipe.need:
		if quantity(item)<int(recipe.need[item]):
			return false
	for item in recipe.need:
		take(item,recipe.need[item])
	give(recipe_id,int(recipe.count))
	record_adventure("craft",recipe_id)
	if camp_stage==2:
		camp_processed=mini(3,camp_processed+1)
	return true

func storage_transfer(cell:String,item:String,amount:int,deposit:bool)->bool:
	if ExpeditionRealms.relic(item) or item in ["seal_amulet","legion_edge","legion_mail","legion_ring"] or region!="wilds" or buildings.get(cell)!="storehouse" or not storage.has(cell) or not ITEMS.has(item) or amount<1 or amount>99:
		return false
	var box:Dictionary=storage[cell]
	var current:int=int(box.get(item,0))
	if deposit:
		if (item in [weapon,armor,accessory] and quantity(item)-amount<1) or quantity(item)<amount or current+amount>99 or (current==0 and box.size()>=ExpeditionBuildRules.STORAGE_TYPES):
			return false
		take(item,amount)
		box[item]=current+amount
	else:
		if current<amount or quantity(item)+amount>99:
			return false
		give(item,amount)
		if current==amount:
			box.erase(item)
		else:
			box[item]=current-amount
	return true

func gather_by_ally(role:String,cell:Vector2i)->bool:
	if region!="wilds" or not ally_active(role) or int(ally_focus[role])<ally_cost(role,"gather"):
		return false
	if not break_natural(cell):return false
	ally_focus[role]-=ally_cost(role,"gather")
	ally_gain(role,7)
	guilds.record("ally_gather")
	record_adventure("ally_gather",role)
	return true

func accept_highland()->bool:
	if region!="highlands" or highland_quest!=0:
		return false
	highland_quest=1
	return true

func visit_highland(id:String)->bool:
	if region!="highlands" or not HIGHLAND_LOCATIONS.has(id) or highland_sites.has(id):
		return false
	highland_sites[id]=true
	record_adventure("discover","high_"+id)
	award(30)
	return true

func claim_highland(reward:String)->bool:
	if region!="highlands" or highland_quest!=1 or not highland_boss or highland_sites.size()!=HIGHLAND_LOCATIONS.size() or not reward in ["ridge_edge","ridge_mail"] or highland_reward!="" or quantity(reward)>=99:
		return false
	give(reward)
	highland_reward=reward
	highland_quest=2
	gold=mini(100000,gold+75)
	award(150)
	return true

func field_spell(slot:int)->Dictionary:
	if slot<0 or slot>=field_spell_slots.size():return {}
	var id:=field_spell_slots[slot]
	if ExpeditionMagic.known(id,magic_studies):return ExpeditionMagic.spell(id)
	return ExpeditionFieldAbilities.find(class_id,id)

func available_spells()->Array[Dictionary]:
	var result:=ExpeditionFieldAbilities.available(class_id,level)
	for ability in ExpeditionMagic.SPELLS:
		if magic_studies.has(ability.school):result.append(ability)
	return result

func equip_field_spell(slot:int,id:String)->bool:
	if slot<0 or slot>=2 or not active_enemy.is_empty():return false
	var allowed:=false
	for a in available_spells():
		if a.id==id:allowed=true;break
	if not allowed:return false
	var from:=field_spell_slots.find(id)
	if from>=0 and from!=slot:field_spell_slots[from]=field_spell_slots[slot]
	field_spell_slots[slot]=id
	return true

func field_incoming(kind:String)->int:
	if not FIELD_MOBS.has(kind):return 0
	var factor:=1.35 if is_night() else 1.0
	return maxi(1,roundi(float(FIELD_MOBS[kind].atk)*factor)-int(stats().def))

func settlement_recruit(home:String)->bool:
	if region!="wilds" or not active_enemy.is_empty() or gold<ExpeditionSettlement.FEE or not settlement.recruit(home,buildings):return false
	gold-=ExpeditionSettlement.FEE
	return true

func settlement_assign(home:String,work:String)->bool:
	return region=="wilds" and active_enemy.is_empty() and settlement.assign(home,work,buildings)

func settlement_dismiss(home:String)->bool:
	return region=="wilds" and active_enemy.is_empty() and settlement.dismiss(home)

func accept_moon()->bool:
	if region!="moonwood" or highland_quest!=2 or moon_quest!=0 or not active_enemy.is_empty():return false
	moon_quest=1
	return true

func visit_moon(id:String)->bool:
	if region!="moonwood" or not MOON_LOCATIONS.has(id) or moon_sites.has(id):return false
	moon_sites[id]=true
	record_adventure("discover","moon_"+id)
	award(45)
	return true

func obsidian_gate_open()->bool:
	return int(enemy_hp.obsidian_guard)==0 and int(enemy_hp.obsidian_mage)==0

func recover_moon_relic()->bool:
	if region!="obsidian" or moon_quest!=1 or not obsidian_gate_open() or int(enemy_hp.obsidian_dragon)>0 or not active_enemy.is_empty():return false
	moon_quest=2
	award(100)
	return true

func claim_moon(reward:String)->bool:
	if region!="moonwood" or moon_quest!=2 or not reward in ["moon_edge","moon_ward"] or quantity(reward)>=99 or not active_enemy.is_empty():return false
	give(reward)
	moon_reward=reward
	moon_quest=3
	gold=mini(100000,gold+140)
	award(220)
	return true

func claim_moon_hunt(kind:String)->bool:
	if region!="moonwood" or moon_quest<1 or not MOON_HUNTS.has(kind) or not active_enemy.is_empty() or moon_hunts[kind].claimed or int(moon_hunts[kind].count)<int(MOON_HUNTS[kind].need):return false
	moon_hunts[kind].claimed=true
	gold=mini(100000,gold+int(MOON_HUNTS[kind].gold))
	award(int(MOON_HUNTS[kind].xp))
	return true

func save_data() -> Dictionary:
	return {"version":VERSION,"interior_origin":interior_origin,"interior_kind":interior_kind,"temple_record":temple_record.duplicate(true),"legion_run":legion_run.save_data(),"adventures":adventures.save_data(),"kingdom_id":kingdom_id,"kingdom_order":kingdom_order.duplicate(),"attribute_training":attribute_training.duplicate(),"realm_progress":realm_progress.duplicate(true),"hero_name":hero_name,"race":race_id,"class":class_id,"level":level,"xp":xp,"points":points,"gold":gold,"hp":hp,"mp":mp,"training":training.duplicate(),"inventory":inventory.duplicate(),"weapon":weapon,"armor":armor,"accessory":accessory,"enemy_hp":enemy_hp.duplicate(),"quest":quest,"chest":chest_opened,"herbs":herbs_collected,"won":won,"region":region,"frontier_ore":frontier_ore,"frontier_herbs":frontier_herbs,"smith_stage":smith_stage,"herb_stage":herb_stage,"city_reward":city_reward,"talents":talents.duplicate(),"deep_quest":deep_quest,"deep_clues":deep_clues.duplicate(),"deep_runes":deep_runes,"deep_attempts":deep_attempts,"deep_trap":deep_trap,"deep_cache":deep_cache,"deep_reward":deep_reward,"wild_origin":wild_origin,"contracts":contracts.duplicate(true),"field_discoveries":field_discoveries.duplicate(),"travel_stories":travel_stories.duplicate(true),"waystones":waystones.duplicate(),"world_destroyed":world_destroyed.duplicate(),"resource_ready":resource_ready.duplicate(),"npc_sim":npc_sim.save_data(),"crafting":crafting.save_data(),"guilds":guilds.save_data(),"settlement":settlement.save_data(),"pets":pets.duplicate(true),"field_spell_slots":field_spell_slots.duplicate(),"magic_studies":magic_studies.duplicate(),"weapon_enchant":weapon_enchant.duplicate(),"buildings":buildings.duplicate(),"companions":companions.duplicate(),"ally_roster":ally_roster.duplicate(true),"ally_focus":ally_focus.duplicate(),"world_minutes":world_minutes,"camp_stage":camp_stage,"camp_processed":camp_processed,"camp_night_kills":camp_night_kills,"survey_claimed":survey_claimed,"storage":storage.duplicate(true),"highland_quest":highland_quest,"highland_sites":highland_sites.duplicate(),"highland_boss":highland_boss,"highland_reward":highland_reward,"moon_quest":moon_quest,"moon_sites":moon_sites.duplicate(),"moon_reward":moon_reward,"moon_hunts":moon_hunts.duplicate(true)}

static func integer(value: Variant, lo: int, hi: int) -> bool:
	return (typeof(value)==TYPE_INT or typeof(value)==TYPE_FLOAT) and is_finite(float(value)) and float(value)==floor(float(value)) and float(value)>=lo and float(value)<=hi

## Validate into a new state first; live game is replaced only upon success.
static func load_data(raw: Variant) -> ExpeditionState:
	if typeof(raw)!=TYPE_DICTIONARY:
		return null
	var d: Dictionary=raw
	if not integer(d.get("version"),1,VERSION) or typeof(d.get("hero_name"))!=TYPE_STRING or str(d.hero_name).length()>24 or typeof(d.get("race"))!=TYPE_STRING or typeof(d.get("class"))!=TYPE_STRING or not RACES.has(d.race) or not CLASSES.has(d["class"]):
		return null
	for k in ["level","xp","points","gold","hp","mp","quest"]:
		var limits: Dictionary={"level":[1,20],"xp":[0,10000],"points":[0,19],"gold":[0,100000],"hp":[1,500],"mp":[0,300],"quest":[0,2]}
		if not integer(d.get(k),limits[k][0],limits[k][1]):
			return null
	for k in ["chest","herbs","won"]:
		if typeof(d.get(k))!=TYPE_BOOL:
			return null
	if typeof(d.get("inventory"))!=TYPE_DICTIONARY or typeof(d.get("training"))!=TYPE_DICTIONARY or typeof(d.get("enemy_hp"))!=TYPE_DICTIONARY:
		return null
	var s:=ExpeditionState.new()
	s.new_hero(d.hero_name,d.race,d["class"])
	s.level=int(d.level)
	s.xp=int(d.xp)
	s.points=int(d.points)
	s.gold=int(d.gold)
	var used_points:int=0
	if d.training.size()!=4:
		return null
	for k in s.training:
		if not integer(d.training.get(k),0,19):
			return null
		s.training[k]=int(d.training[k])
		used_points+=s.training[k]
	if used_points+s.points>s.level-1:
		return null
	s.inventory={}
	for id in d.inventory:
		if not ITEMS.has(id) or not integer(d.inventory[id],1,99):
			return null
		s.inventory[id]=int(d.inventory[id])
	if typeof(d.get("weapon"))!=TYPE_STRING or typeof(d.get("armor"))!=TYPE_STRING:
		return null
	if not ITEMS.has(d.weapon) or ITEMS[d.weapon].type!="weapon" or s.quantity(d.weapon)<1:
		return null
	if not str(d.armor).is_empty() and (not ITEMS.has(d.armor) or ITEMS[d.armor].type!="armor" or s.quantity(d.armor)<1):
		return null
	s.weapon=d.weapon
	s.armor=d.armor
	if int(d.version)>=10:
		if typeof(d.get("accessory"))!=TYPE_STRING:
			return null
		if d.accessory!="" and (not ITEMS.has(d.accessory) or ITEMS[d.accessory].type!="accessory" or s.quantity(d.accessory)<1):
			return null
		s.accessory=d.accessory
	if d.enemy_hp.size()!=(3 if int(d.version)==1 else 4 if int(d.version)==2 else ENEMIES.size()-OBSIDIAN_ENEMIES.size() if int(d.version)<12 else ENEMIES.size()):
		return null
	for id in ENEMIES:
		if (id=="golem" and int(d.version)==1) or (id in DEEP_ENEMIES and int(d.version)<3) or (id in OBSIDIAN_ENEMIES and int(d.version)<12):
			continue
		if not integer(d.enemy_hp.get(id),0,ENEMIES[id].hp):
			return null
		s.enemy_hp[id]=int(d.enemy_hp[id])
	s.chest_opened=d.chest
	s.herbs_collected=d.herbs
	s.quest=int(d.quest)
	s.won=d.won
	if s.quest==2 and (not s.chest_opened or not s.gate_open()) or s.won and not s.gate_open():
		return null
	if s.quantity("warden_blade")>0 and not s.gate_open():
		return null
	if int(d.version)>=2:
		if typeof(d.get("region"))!=TYPE_STRING or not d.region in (["dungeon","frontier"] if int(d.version)==2 else ["dungeon","frontier","crypt"] if int(d.version)==3 else ["dungeon","frontier","crypt","wilds"] if int(d.version)<7 else ["dungeon","frontier","crypt","wilds","highlands"] if int(d.version)<12 else ["dungeon","frontier","crypt","wilds","highlands","moonwood","obsidian"] if int(d.version)<16 else ["dungeon","frontier","crypt","wilds","highlands","moonwood","obsidian","undersea","skyrealm"] if int(d.version)<17 else ["dungeon","frontier","crypt","wilds","highlands","moonwood","obsidian","undersea","skyrealm","underworld"] if int(d.version)<19 else ["dungeon","frontier","crypt","wilds","highlands","moonwood","obsidian","undersea","skyrealm","underworld","seal_temple","legion_fort"] if int(d.version)<20 else ["dungeon","frontier","crypt","wilds","highlands","moonwood","obsidian","undersea","skyrealm","underworld","seal_temple","legion_fort","interior"]) or ((d.region=="crypt" or (int(d.version)<9 and d.region=="frontier")) and not s.won):
			return null
		for k in ["frontier_ore","frontier_herbs","city_reward"]:
			if typeof(d.get(k))!=TYPE_BOOL:
				return null
		for k in ["smith_stage","herb_stage"]:
			if not integer(d.get(k),0,2):
				return null
		s.region=d.region
		s.frontier_ore=d.frontier_ore
		s.frontier_herbs=d.frontier_herbs
		s.smith_stage=int(d.smith_stage)
		s.herb_stage=int(d.herb_stage)
		s.city_reward=d.city_reward
		if (s.smith_stage==2 and not s.frontier_ore) or (s.herb_stage==2 and not s.frontier_herbs) or (s.city_reward and not s.city_unlocked()) or (not s.won and (s.enemy_hp.golem!=ENEMIES.golem.hp or (int(d.version)<9 and (s.frontier_ore or s.frontier_herbs or s.smith_stage>0 or s.herb_stage>0)))):
			return null
		if (s.quantity("forge_hammer")>0 and s.smith_stage!=2) or (s.quantity("silver_brew")>0 and s.herb_stage!=2) or (s.quantity("iron_guard")>0 and not s.city_reward):
			return null
		if typeof(d.get("talents"))!=TYPE_DICTIONARY:
			return null
		for id in d.talents:
			if not TALENTS.has(id) or d.talents[id]!=true or s.level<int(TALENTS[id].min) or (TALENTS[id].requires!="" and not d.talents.has(TALENTS[id].requires)):
				return null
			s.talents[id]=true
		if used_points+s.points+s.talents.size()>s.level-1:
			return null
	if int(d.version)>=3:
		if typeof(d.get("deep_quest"))!=TYPE_BOOL or typeof(d.get("deep_cache"))!=TYPE_BOOL or typeof(d.get("deep_clues"))!=TYPE_DICTIONARY or typeof(d.get("deep_reward"))!=TYPE_STRING:
			return null
		for k in ["deep_runes","deep_attempts","deep_trap"]:
			if not integer(d.get(k),0,2 if k=="deep_trap" else 3):
				return null
		s.deep_quest=d.deep_quest
		s.deep_cache=d.deep_cache
		s.deep_trap=int(d.deep_trap)
		s.deep_runes=int(d.deep_runes)
		s.deep_attempts=int(d.deep_attempts)
		s.deep_reward=d.deep_reward
		for key in d.deep_clues:
			if not key in RUNE_ORDER or d.deep_clues[key]!=true:
				return null
			s.deep_clues[key]=true
		if not s.deep_reward in ["","deep_mail","deep_edge"] or (s.deep_runes>0 and (not s.deep_quest or s.deep_clues.size()!=3)) or (s.deep_attempts>0 and not s.deep_quest) or (s.region=="crypt" and not s.city_reward):
			return null
		if not s.city_reward and (s.deep_quest or s.deep_cache or s.deep_trap>0 or s.deep_clues.size()>0 or s.deep_runes>0 or s.deep_reward!="" or s.enemy_hp.shade!=ENEMIES.shade.hp or s.enemy_hp.reaver!=ENEMIES.reaver.hp or s.enemy_hp.lich!=ENEMIES.lich.hp):
			return null
		if s.enemy_hp.lich<ENEMIES.lich.hp and not s.deep_gate_open():
			return null
		if s.deep_reward!="" and (not s.deep_gate_open() or s.enemy_hp.lich!=0 or s.quantity(s.deep_reward)!=1):
			return null
		if (s.quantity("deep_mail")>0 and s.deep_reward!="deep_mail") or (s.quantity("deep_edge")>0 and s.deep_reward!="deep_edge"):
			return null
	elif s.quantity("deep_mail")>0 or s.quantity("deep_edge")>0:
		return null
	if int(d.version)>=4:
		if typeof(d.get("wild_origin"))!=TYPE_STRING or not d.wild_origin in ["dungeon","frontier"] or (int(d.version)<9 and d.wild_origin=="frontier" and not s.won):
			return null
		if typeof(d.get("contracts"))!=TYPE_DICTIONARY or d.contracts.size()!=HUNTS.size() or typeof(d.get("field_discoveries"))!=TYPE_DICTIONARY:
			return null
		s.wild_origin=d.wild_origin
		for k in HUNTS:
			var v:Variant=d.contracts.get(k)
			if typeof(v)!=TYPE_DICTIONARY or typeof(v.get("active"))!=TYPE_BOOL or not integer(v.get("count"),0,HUNTS[k].need) or not integer(v.get("completed"),0,999) or (not v.active and int(v.count)!=0):
				return null
			s.contracts[k]={"active":v.active,"count":int(v.count),"completed":int(v.completed)}
		for k in d.field_discoveries:
			if not LOCATIONS.has(k) or d.field_discoveries[k]!=true:
				return null
			s.field_discoveries[k]=true
	if int(d.version)>=5:
		if typeof(d.get("world_destroyed"))!=TYPE_DICTIONARY or typeof(d.get("buildings"))!=TYPE_DICTIONARY or d.buildings.size()>ExpeditionBuildRules.MAX_BUILDINGS or typeof(d.get("companions"))!=TYPE_DICTIONARY or typeof(d.get("ally_focus"))!=TYPE_DICTIONARY:
			return null
		for key in d.world_destroyed:
			var c:=ExpeditionBuildRules.parse_cell(key)
			if c.x<0 or ExpeditionBuildRules.natural_kind(c)=="" or d.world_destroyed[key]!=true:
				return null
			s.world_destroyed[key]=true
		for key in d.buildings:
			var c:=ExpeditionBuildRules.parse_cell(key)
			if not ExpeditionBuildRules.allowed_plot(c) or not ExpeditionBuildRules.BLUEPRINTS.has(d.buildings[key]) or (ExpeditionBuildRules.natural_kind(c)!="" and not s.world_destroyed.has(key)):
				return null
			s.buildings[key]=d.buildings[key]
		for role in ["guardian","mystic"]:
			if typeof(d.companions.get(role))!=TYPE_BOOL or not integer(d.ally_focus.get(role),0,50):
				return null
			s.companions[role]=d.companions[role]
			s.ally_focus[role]=int(d.ally_focus[role])
	if int(d.version)>=6:
		if not integer(d.get("world_minutes"),0,1000000000) or not integer(d.get("camp_stage"),0,4) or not integer(d.get("camp_processed"),0,3) or not integer(d.get("camp_night_kills"),0,3) or typeof(d.get("survey_claimed"))!=TYPE_BOOL or typeof(d.get("storage"))!=TYPE_DICTIONARY:
			return null
		s.world_minutes=int(d.world_minutes)
		s.camp_stage=int(d.camp_stage)
		s.camp_processed=int(d.camp_processed)
		s.camp_night_kills=int(d.camp_night_kills)
		s.survey_claimed=d.survey_claimed
		if (s.camp_stage<2 and s.camp_processed!=0) or (s.camp_stage>=3 and s.camp_processed!=3) or (s.camp_stage<3 and s.camp_night_kills!=0) or (s.camp_stage==4 and s.camp_night_kills!=3) or (s.survey_claimed and s.field_discoveries.size()!=LOCATIONS.size()):
			return null
		for cell in d.storage:
			if s.buildings.get(cell)!="storehouse" or typeof(d.storage[cell])!=TYPE_DICTIONARY or d.storage[cell].size()>ExpeditionBuildRules.STORAGE_TYPES:
				return null
			var box:Dictionary={}
			for item in d.storage[cell]:
				if not ITEMS.has(item) or not integer(d.storage[cell][item],1,99):
					return null
				box[item]=int(d.storage[cell][item])
			s.storage[cell]=box
		for cell in s.buildings:
			if s.buildings[cell]=="storehouse" and not s.storage.has(cell):
				return null
	if int(d.version)>=7:
		if not integer(d.get("highland_quest"),0,2) or typeof(d.get("highland_sites"))!=TYPE_DICTIONARY or typeof(d.get("highland_boss"))!=TYPE_BOOL or typeof(d.get("highland_reward"))!=TYPE_STRING:
			return null
		s.highland_quest=int(d.highland_quest)
		s.highland_boss=d.highland_boss
		s.highland_reward=d.highland_reward
		for id in d.highland_sites:
			if not HIGHLAND_LOCATIONS.has(id) or d.highland_sites[id]!=true:
				return null
			s.highland_sites[id]=true
		if not s.highland_reward in ["","ridge_edge","ridge_mail"] or (s.highland_quest==2 and (not s.highland_boss or s.highland_sites.size()!=HIGHLAND_LOCATIONS.size() or s.highland_reward=="" or s.quantity(s.highland_reward)!=1)) or (s.highland_quest!=2 and s.highland_reward!=""):
			return null
		if (s.quantity("troll_core")>0 and not s.highland_boss) or (s.quantity("ridge_edge")>0 and s.highland_reward!="ridge_edge") or (s.quantity("ridge_mail")>0 and s.highland_reward!="ridge_mail") or ((s.region=="highlands" or s.highland_quest>0 or s.highland_boss or not s.highland_sites.is_empty()) and s.level<3):
			return null
	elif s.quantity("ridge_edge")>0 or s.quantity("ridge_mail")>0 or s.quantity("troll_core")>0:
		return null
	if int(d.version)>=8:
		if typeof(d.get("resource_ready"))!=TYPE_DICTIONARY or d.resource_ready.size()>100:
			return null
		for id in d.resource_ready:
			if typeof(id)!=TYPE_STRING or ExpeditionResources.duration(id)==0 or not integer(d.resource_ready[id],0,s.world_minutes+ExpeditionResources.duration(id)):
				return null
			if id.begins_with("natural:") and not s.world_destroyed.has(id.trim_prefix("natural:")):
				return null
			s.resource_ready[id]=int(d.resource_ready[id])
		for key in s.world_destroyed:
			if ExpeditionResources.duration("natural:"+key)>0 and not s.resource_ready.has("natural:"+key):
				return null
	else:
		for id in ["herbs","frontier_ore","frontier_herbs"]:
			if (id=="herbs" and s.herbs_collected) or (id=="frontier_ore" and s.frontier_ore) or (id=="frontier_herbs" and s.frontier_herbs):
				s.resource_ready[id]=s.world_minutes+ExpeditionResources.duration(id)
		for key in s.world_destroyed:
			var id:="natural:"+str(key)
			if ExpeditionResources.duration(id)>0:
				s.resource_ready[id]=s.world_minutes+ExpeditionResources.duration(id)
		if s.smith_stage>0 and s.quantity("pickaxe")==0:s.give("pickaxe")
		if s.herb_stage>0 and s.quantity("herbal_knife")==0:s.give("herbal_knife")
	if int(d.version)>=10:
		s.crafting=ExpeditionCrafting.from_data(d.get("crafting"))
		if s.crafting==null:return null
	if int(d.version)>=14:
		if not ExpeditionMagic.validate(d.get("magic_studies"),d.get("weapon_enchant"),s):return null
		s.magic_studies=d.magic_studies.duplicate()
		s.weapon_enchant=d.weapon_enchant.duplicate()
	if int(d.version)>=12:
		s.guilds=ExpeditionGuilds.from_data(d.get("guilds"))
		s.settlement=ExpeditionSettlement.from_data(d.get("settlement"),s.buildings)
		s.pets=ExpeditionPetRules.validate(d.get("pets"))
		if s.guilds==null or s.settlement==null or s.pets.is_empty() or typeof(d.get("field_spell_slots"))!=TYPE_ARRAY or d.field_spell_slots.size()!=2 or d.field_spell_slots[0]==d.field_spell_slots[1]:return null
		var available:Dictionary={}
		for spell in s.available_spells():available[spell.id]=true
		s.field_spell_slots.clear()
		for id in d.field_spell_slots:
			if typeof(id)!=TYPE_STRING or not available.has(id):return null
			s.field_spell_slots.append(id)
		if not integer(d.get("moon_quest"),0,3) or typeof(d.get("moon_sites"))!=TYPE_DICTIONARY or typeof(d.get("moon_reward"))!=TYPE_STRING or typeof(d.get("moon_hunts"))!=TYPE_DICTIONARY or d.moon_hunts.size()!=MOON_HUNTS.size():return null
		s.moon_quest=int(d.moon_quest)
		s.moon_reward=d.moon_reward
		for site in d.moon_sites:
			if not MOON_LOCATIONS.has(site) or d.moon_sites[site]!=true:return null
			s.moon_sites[site]=true
		for kind in MOON_HUNTS:
			var record:Variant=d.moon_hunts.get(kind)
			if typeof(record)!=TYPE_DICTIONARY or record.size()!=2 or not integer(record.get("count"),0,int(MOON_HUNTS[kind].need)) or typeof(record.get("claimed"))!=TYPE_BOOL or (record.claimed and int(record.count)!=int(MOON_HUNTS[kind].need)):return null
			if s.moon_quest==0 and (record.claimed or int(record.count)>0):return null
			s.moon_hunts[kind]={"count":int(record.count),"claimed":record.claimed}
		if (s.region in ["moonwood","obsidian"] or s.moon_quest>0 or not s.moon_sites.is_empty()) and s.highland_quest!=2:return null
		if s.region=="obsidian" and (s.moon_quest<1 or s.moon_sites.size()!=3):return null
		if s.moon_quest>=2 and (not s.obsidian_gate_open() or s.enemy_hp.obsidian_dragon!=0):return null
		if s.moon_quest<3 and s.moon_reward!="" or s.moon_quest==3 and not s.moon_reward in ["moon_edge","moon_ward"]:return null
		if s.moon_quest==0 or s.moon_sites.size()<3:
			for id in OBSIDIAN_ENEMIES:
				if s.enemy_hp[id]!=ENEMIES[id].hp:return null
		if s.enemy_hp.obsidian_dragon!=ENEMIES.obsidian_dragon.hp and not s.obsidian_gate_open():return null
		if (s.quantity("moon_edge")>0 and s.moon_reward!="moon_edge") or (s.quantity("moon_ward")>0 and s.moon_reward!="moon_ward"):return null
	if int(d.version)>=11:
		s.ally_roster=ExpeditionCompanionRules.validate(d.get("ally_roster"),s.world_minutes)
		if s.ally_roster.is_empty():return null
		for role in ExpeditionCompanionRules.ROLES:
			if s.companions[role]!=s.ally_active(role):return null
	else:
		# Existing v5+ heroes already owned both companions, even if they
		# had temporarily dismissed one. Preserve progress and ownership.
		for role in ExpeditionCompanionRules.ROLES:
			if int(d.version)>=5:
				s.ally_roster[role].permanent=true
				s.ally_roster[role].mode="follow" if s.companions[role] else "reserve"
			else:
				s.ally_earn(role)
			s.sync_ally(role)
	if int(d.version)>=9:
		s.npc_sim=ExpeditionNpcSimulation.from_data(d.get("npc_sim"))
		if s.npc_sim==null:return null
		# The offline world clock advances more slowly than active play.
		# One world minute per ten real seconds; at most 8 hours counted.
		# Artisan catch-up is handled separately, so never double-step it.
		var away:=clampi(int(Time.get_unix_time_from_system())-int(d.npc_sim.saved_at),0,ExpeditionNpcSimulation.OFFLINE_CAP_SECONDS)
		var old_minute:=s.world_minutes
		s.world_minutes=mini(1000000000,s.world_minutes+floori(float(away)/10.0))
		var offline_minutes:=s.world_minutes-old_minute
		s.settlement.advance(offline_minutes,s.buildings,s.storage,true)
		# Offline world advancement grows crops and workshops, but the
		# player has not consumed the active contract. Carry its remaining
		# game minutes forward; expire cleanly at the representable limit.
		for role in ExpeditionCompanionRules.ROLES:
			var entry:Dictionary=s.ally_roster[role]
			if not bool(entry.permanent) and int(entry.until)>old_minute:
				entry.until=mini(1000000000,int(entry.until)+offline_minutes)
			s.sync_ally(role)
	if int(d.version)>=13:
		if not ExpeditionWaystones.validate(d.get("waystones"),s):return null
		s.waystones=d.waystones.duplicate()
	if int(d.version)>=15:
		if not ExpeditionStories.valid(d.get("travel_stories"),s):return null
		s.travel_stories=d.travel_stories.duplicate(true)
	if int(d.version)>=17:
		if not ExpeditionKingdoms.valid_kingdom(d.get("kingdom_id"),true):return null
		var order:Variant=d.get("kingdom_order")
		if typeof(order)!=TYPE_DICTIONARY or order.size()!=2 or not integer(order.get("kills"),0,3) or typeof(order.get("claimed"))!=TYPE_BOOL:return null
		if d.kingdom_id!= "earth" and int(order.kills)!=0 or (d.kingdom_id==ExpeditionKingdoms.UNBOUND and order.claimed):return null
		if order.claimed and ((d.kingdom_id=="earth" and int(order.kills)!=3) or (d.kingdom_id=="sky" and s.field_discoveries.size()<2)):return null
		var extra:Variant=d.get("attribute_training")
		if typeof(extra)!=TYPE_DICTIONARY or extra.size()!=4:return null
		var extra_used:=0
		for k in ExpeditionKingdoms.ATTRIBUTES:
			if not integer(extra.get(k),0,19):return null
			s.attribute_training[k]=int(extra[k]);extra_used+=int(extra[k])
		if extra_used+used_points+s.points+s.talents.size()>s.level-1 or (d.kingdom_id==ExpeditionKingdoms.UNBOUND and extra_used>0):return null
		s.kingdom_id=d.kingdom_id;s.kingdom_order={"kills":int(order.kills),"claimed":order.claimed}
	var realms:Variant=d.get("realm_progress") if int(d.version)>=16 else ExpeditionRealms.fresh()
	if int(d.version)==16 and typeof(realms)==TYPE_DICTIONARY and realms.size()==2 and not realms.has("underworld"):
		realms=realms.duplicate(true);realms.underworld=ExpeditionRealms.fresh().underworld
	if not ExpeditionRealms.valid(realms,s,int(d.version)):return null
	s.realm_progress=realms.duplicate(true)
	if int(d.version)>=18:
		if typeof(d.get("adventures"))!=TYPE_DICTIONARY:return null
		s.adventures=ExpeditionAdventureJournal.from_data(d.adventures)
		if s.adventures==null:return null
	if int(d.version)>=19:
		s.temple_record=ExpeditionRaidRoutes.valid_temple(d.get("temple_record"))
		s.legion_run=ExpeditionLegionEncounter.from_data(d.get("legion_run"))
		if s.temple_record.is_empty() or s.legion_run==null:return null
		if (s.region=="seal_temple" or s.temple_record!=ExpeditionTemplePuzzle.fresh()) and s.level<3:return null
		if (s.region=="legion_fort" or s.legion_run.wave>0) and s.level<5:return null
		if s.region!="legion_fort" and s.legion_run.wave>0 and not s.legion_run.finished():return null
	if s.quantity("seal_amulet")!=(1 if s.temple_record.claimed else 0):return null
	for reward in ExpeditionLegionEncounter.REWARDS:
		if s.quantity(reward)!=(1 if s.legion_run.reward==reward else 0):return null
	if int(d.version)>=20:
		if typeof(d.get("interior_origin"))!=TYPE_STRING or typeof(d.get("interior_kind"))!=TYPE_STRING:return null
		if s.region=="interior":
			if not ExpeditionInteriorRoutes.exists(d.interior_origin,d.interior_kind) or (d.interior_origin=="moonwood" and s.highland_quest!=2):return null
			s.interior_origin=d.interior_origin;s.interior_kind=d.interior_kind
		elif d.interior_origin!="" or d.interior_kind!="":return null
	var t:=s.stats()
	if not integer(d.hp,1,t.hp) or not integer(d.mp,0,t.mp):
		return null
	s.hp=int(d.hp)
	s.mp=int(d.mp)
	return s
