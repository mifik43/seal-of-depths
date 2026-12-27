/** Additive class gear and talent definitions. Existing item/perk IDs and save
 * schemas remain unchanged. All costs use earned in-game gold/materials only.
 * New item gates are permanent across a campaign (class, level, depth). */
const item=(name,icon,type,price,rarity,desc,extra={})=>({name,icon,type,price,rarity,desc,...extra});
const gate=(classId,minLevel,minDepth)=>({classes:[classId],minLevel,minDepth});
export const EXPANDED_ITEMS={
 // Early weapons: alternative to the common steel sword rather than strict upgrades.
 iron_maul:item('Железная булава','⚒','weapon',37,'common','+5 атаки, +1 защита.',{atk:5,def:1,...gate('warrior',1,1)}),
 ember_staff:item('Посох уголька','✧','weapon',36,'common','+3 атаки, +9 MP.',{atk:3,mp:9,...gate('mage',1,1)}),
 hunter_bow:item('Лук дозорного','➶','weapon',38,'common','+5 атаки, ещё +3 п.п. к криту в классике.',{atk:5,effects:{classicCrit:3},...gate('ranger',1,1)}),
 amber_mace:item('Янтарный жезл','✚','weapon',35,'common','+3 атаки, +10 HP.',{atk:3,hp:10,...gate('cleric',1,1)}),
 // Class-oriented intermediate equipment, achievable in chapter one.
 sentinel_halberd:item('Алебарда караула','⚔','weapon',116,'rare','+12 атаки, +3 защиты.',{atk:12,def:3,...gate('warrior',6,3),noBuy:true}),
 lumen_staff:item('Посох светорун','✧','weapon',118,'rare','+11 атаки, +15 MP; навык дешевле на 1 MP.',{atk:11,mp:15,effects:{skillDiscount:1},...gate('mage',6,3),noBuy:true}),
 moon_bow:item('Лунный лук','➶','weapon',116,'rare','+12 атаки, +8 MP; обычная атака на 8% сильнее.',{atk:12,mp:8,effects:{basicDamage:8},...gate('ranger',6,3),noBuy:true}),
 oath_mace:item('Жезл обета','✚','weapon',114,'rare','+10 атаки, +2 защиты, +18 HP; Свет исцеления лечит ещё 3 HP.',{atk:10,def:2,hp:18,effects:{skillHeal:3},...gate('cleric',6,3),noBuy:true}),
 // Chapter-two sidegrades compete with the old boss drops but are not mandatory.
 dawnaxt:item('Секира дозора','⚒','weapon',185,'epic','+18 атаки, +4 защиты.',{atk:18,def:4,...gate('warrior',10,4),noBuy:true}),
 starforge_staff:item('Посох звёздной кузни','✧','weapon',188,'epic','+16 атаки, +23 MP; навык на 8% сильнее.',{atk:16,mp:23,effects:{skillDamage:8},...gate('mage',10,4),noBuy:true}),
 rift_bow:item('Лук северной дуги','➶','weapon',185,'epic','+18 атаки; +5 п.п. к криту в классике, порог крита d20 ниже на 1.',{atk:18,effects:{classicCrit:5,d20Crit:1},...gate('ranger',10,4),noBuy:true}),
 sanctuary_mace:item('Жезл святилища','✚','weapon',187,'epic','+16 атаки, +23 HP; Свет исцеления лечит ещё 5 HP.',{atk:16,hp:23,effects:{skillHeal:5},...gate('cleric',10,4),noBuy:true}),
 // Armor has varying defensive and resource emphasis.
 ward_plate:item('Доспех новобранца','⬟','armor',36,'common','+4 защиты.',{def:4,...gate('warrior',2,1)}),
 linen_robe:item('Льняная роба ученика','⬟','armor',34,'common','+2 защиты, +10 MP.',{def:2,mp:10,...gate('mage',2,1)}),
 trail_jerkin:item('Куртка землепроходца','⬟','armor',33,'common','+3 защиты, +5 HP.',{def:3,hp:5,...gate('ranger',2,1)}),
 pilgrim_vest:item('Куртка паломника','⬟','armor',35,'common','+3 защиты, +9 HP.',{def:3,hp:9,...gate('cleric',2,1)}),
 rune_plate:item('Рунный нагрудник','⬟','armor',109,'rare','+9 защиты, +15 HP.',{def:9,hp:15,...gate('warrior',5,2),noBuy:true}),
 astral_robe:item('Астральная мантия','⬟','armor',107,'rare','+7 защиты, +22 MP.',{def:7,mp:22,...gate('mage',5,2),noBuy:true}),
 mist_armor:item('Броня туманной тропы','⬟','armor',106,'rare','+8 защиты, +3 атаки.',{def:8,atk:3,...gate('ranger',5,2),noBuy:true}),
 dawn_vest:item('Доспех тихого света','⬟','armor',108,'rare','+8 защиты, +15 HP, +8 MP.',{def:8,hp:15,mp:8,...gate('cleric',5,2),noBuy:true}),
 valor_badge:item('Знак доблести','◇','charm',62,'uncommon','+2 атаки, +2 защиты.',{atk:2,def:2,...gate('warrior',4,2),noBuy:true}),
 scribe_amulet:item('Амулет летописца','◈','charm',64,'rare','+12 MP; навык на 5% сильнее.',{mp:12,effects:{skillDamage:5},...gate('mage',4,2),noBuy:true}),
 trail_compass:item('Компас следопыта','◉','charm',60,'uncommon','+2 атаки, +8 HP; урон ловушек на 15% меньше.',{atk:2,hp:8,effects:{trapReduction:15},...gate('ranger',4,2),noBuy:true}),
 votive_charm:item('Талисман обета','◇','charm',63,'rare','+12 HP, +6 MP; лечебные зелья восстанавливают ещё 4 HP.',{hp:12,mp:6,effects:{potionHp:4},...gate('cleric',4,2),noBuy:true}),
 // These consumables are not class-locked. They still consume a combat turn.
 tonic:item('Тёплый настой','♥','consumable',16,'uncommon','Восстанавливает 18 HP и 12 MP.',{healHp:18,healMp:12,minLevel:2,minDepth:1}),
 greater_ether:item('Большой эликсир маны','♦','consumable',25,'uncommon','Восстанавливает 38 MP.',{healMp:38,minLevel:4,minDepth:2}),
 aurora_tonic:item('Настой сияния','♥','consumable',50,'epic','Восстанавливает 95 HP и 35 MP.',{healHp:95,healMp:35,minLevel:9,minDepth:4,noBuy:true})
};
export const EXPANDED_RECIPES=[
 {id:'iron_maul',count:1,need:{ore:4}},
 {id:'ember_staff',count:1,need:{ore:2,essence:2}},
 {id:'hunter_bow',count:1,need:{ore:3,herb:3}},
 {id:'amber_mace',count:1,need:{ore:3,essence:1}},
 {id:'sentinel_halberd',count:1,need:{ore:6,essence:3,crystal:1}},
 {id:'lumen_staff',count:1,need:{ore:4,essence:5,crystal:1}},
 {id:'moon_bow',count:1,need:{ore:5,essence:3,herb:3,crystal:1}},
 {id:'oath_mace',count:1,need:{ore:5,essence:4,crystal:1}},
 {id:'dawnaxt',count:1,need:{ore:7,essence:3,frostcore:2,sunsteel:2}},
 {id:'starforge_staff',count:1,need:{ore:5,essence:6,frostcore:2,sunsteel:2}},
 {id:'rift_bow',count:1,need:{ore:6,essence:4,crystal:2,frostcore:2,sunsteel:1}},
 {id:'sanctuary_mace',count:1,need:{ore:5,essence:5,crystal:1,frostcore:2,sunsteel:2}},
 {id:'ward_plate',count:1,need:{ore:4,herb:1}},
 {id:'linen_robe',count:1,need:{herb:3,essence:2}},
 {id:'trail_jerkin',count:1,need:{ore:2,herb:4}},
 {id:'pilgrim_vest',count:1,need:{ore:2,herb:3,essence:1}},
 {id:'rune_plate',count:1,need:{ore:6,essence:3,crystal:1}},
 {id:'astral_robe',count:1,need:{herb:4,essence:5,crystal:1}},
 {id:'mist_armor',count:1,need:{ore:4,herb:4,essence:3,crystal:1}},
 {id:'dawn_vest',count:1,need:{ore:5,herb:3,essence:3,crystal:1}},
 {id:'valor_badge',count:1,need:{ore:3,essence:1,crystal:1}},
 {id:'scribe_amulet',count:1,need:{ore:2,essence:3,crystal:1}},
 {id:'trail_compass',count:1,need:{ore:2,herb:3,crystal:1}},
 {id:'votive_charm',count:1,need:{ore:2,essence:2,herb:2,crystal:1}},
 {id:'tonic',count:2,need:{herb:3,essence:1}},
 {id:'greater_ether',count:2,need:{herb:3,essence:2}},
 {id:'aurora_tonic',count:2,need:{herb:4,essence:3,sunsteel:2}}
];
const perk=(branch,name,desc,requires,minLevel,extra={})=>({branch,name,desc,requires,minLevel,...extra});
const classPerk=(classId,branch,name,desc,requires,minLevel,extra={})=>perk(branch,name,desc,requires,minLevel,{classes:[classId],...extra});
export const EXPANDED_PERKS={
 survival:perk('Путь исследователя','Походная выучка','+8 HP.',null,2,{hp:8}),
 herbalist:perk('Путь исследователя','Знаток настоев','Любые лечебные настои лечат ещё 6 HP, мановые — ещё 4 MP.','survival',4,{effects:{potionHp:6,potionMp:4}}),
 expedition:perk('Путь исследователя','Выносливость дорог','Урон ловушек на 25% меньше; после победы +5 HP и +4 MP.','herbalist',7,{effects:{trapReduction:25,victoryHp:5,victoryMp:4}}),
 warrior_drill:classPerk('warrior','Школа доблести','Стальная выучка','+2 атаки, +1 защита.','strength',3,{atk:2,def:1}),
 warrior_breaker:classPerk('warrior','Школа доблести','Разрушитель','Круговой удар наносит на 15% больше урона.','warrior_drill',6,{effects:{skillDamage:15}}),
 warrior_banner:classPerk('warrior','Школа доблести','Знамя караула','Защита восстанавливает ещё 3 MP и 4 HP.','warrior_breaker',9,{effects:{guardMp:3,guardHp:4}}),
 mage_attune:classPerk('mage','Школа светорун','Созвучие','+8 MP.','focus',3,{mp:8}),
 mage_scribe:classPerk('mage','Школа светорун','Рунная экономия','Навык и особый приём дешевле на 1 MP.','mage_attune',6,{effects:{skillDiscount:1,specialDiscount:1}}),
 mage_surge:classPerk('mage','Школа светорун','Пульс печати','Огненная руна на 10% сильнее; после победы +7 MP.','mage_scribe',9,{effects:{skillDamage:10,victoryMp:7}}),
 ranger_awareness:classPerk('ranger','Школа теневой тропы','Чутьё','+7 п.п. к криту в классике, порог крита d20 ниже на 1.','precision',3,{effects:{classicCrit:7,d20Crit:1}}),
 ranger_wayfarer:classPerk('ranger','Школа теневой тропы','Лесная осторожность','+8 HP; урон ловушек на 20% меньше.','ranger_awareness',6,{hp:8,effects:{trapReduction:20}}),
 ranger_exploit:classPerk('ranger','Школа теневой тропы','Шаг вперёд','Обычная атака на 10% сильнее; после победы +4 MP.','ranger_wayfarer',9,{effects:{basicDamage:10,victoryMp:4}}),
 cleric_mercy:classPerk('cleric','Школа живого света','Милосердие','Лечебные настои восстанавливают ещё 6 HP.','vigor',3,{effects:{potionHp:6}}),
 cleric_luminous:classPerk('cleric','Школа живого света','Сияние надежды','Свет исцеления лечит ещё 6 HP, Круг света ещё 10 HP.','cleric_mercy',6,{effects:{skillHeal:6,specialHeal:10}}),
 cleric_salvation:classPerk('cleric','Школа живого света','Тихий обет','+2 защиты; Защита восстанавливает 4 HP.','cleric_luminous',9,{def:2,effects:{guardHp:4}}),
 // High-level mastery choices extend the existing four class paths.
 warrior_master:classPerk('warrior','Школа доблести','Мастер клинка','Обычная атака наносит на 12% больше урона; +2 защиты.','warrior_banner',12,{def:2,effects:{basicDamage:12}}),
 mage_master:classPerk('mage','Школа светорун','Архимаг печати','Навык на 10% сильнее; особый приём дешевле на 1 MP.','mage_surge',12,{effects:{skillDamage:10,specialDiscount:1}}),
 ranger_master:classPerk('ranger','Школа теневой тропы','Глаз сокола','Крит в классике +8 п.п.; порог крита d20 ниже на 1; победа +4 MP.','ranger_exploit',12,{effects:{classicCrit:8,d20Crit:1,victoryMp:4}}),
 cleric_master:classPerk('cleric','Школа живого света','Свет покровителя','Свет исцеления лечит ещё 8 HP, Круг света ещё 6 HP.','cleric_salvation',12,{effects:{skillHeal:8,specialHeal:6}})
};
export const EFFECT_FIELDS=Object.freeze(['classicCrit','d20Crit','skillDamage','basicDamage','skillDiscount','specialDiscount','guardMp','guardHp','potionHp','potionMp','victoryHp','victoryMp','trapReduction','skillHeal','specialHeal']);
