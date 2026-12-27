/** Solo tactical rules. No hidden random rolls, no paid items or account data.
 * Modifiers are applied to the complete turn including the enemy response. */
const stance=(name,icon,desc,damage=100,incoming=100,attackRoll=0,armor=0,crit=0)=>Object.freeze({name,icon,desc,damage,incoming,attackRoll,armor,crit});
export const STANCES=Object.freeze({
 balanced:stance('Баланс','◇','Урон и защита без изменений.'),
 assault:stance('Натиск','⚔','+20% к урону, но +25% к входящему урону; d20: −1 к попаданию.',120,125,-1,0,0),
 defensive:stance('Оборона','⬟','−15% к урону, −25% к входящему урону; d20: +1 к броне.',85,75,0,1,0),
 precision:stance('Точность','➶','−10% к урону; +2 к попаданию d20, +10 п.п. к криту в классике.',90,100,2,0,10)
});
export const stanceId=s=>typeof s?.stance==='string'&&Object.hasOwn(STANCES,s.stance)?s.stance:'balanced';
export const stanceOf=s=>STANCES[stanceId(s)];
export function validStance(value){return typeof value==='string'&&Object.hasOwn(STANCES,value)}

/** Equipment sets use existing gear so older saves can benefit without item
 * migrations. The armor of the school is required for partial synergy;
 * any tier of its class weapon may complete the set. */
const school=(name,weapon,armor,charm,partial,full,partialText,fullText)=>Object.freeze({
 name,weapon:Object.freeze(weapon),armor:Object.freeze(armor),charm:Object.freeze(charm),
 partial:Object.freeze(partial),full:Object.freeze(full),partialText,fullText
});
export const GEAR_SETS=Object.freeze({
 warrior:school('Караул железной печати',['iron_maul','sentinel_halberd','dawnaxt'],['ward_plate','rune_plate'],['valor_badge'],{guardMp:2},{basicDamage:12,victoryHp:5},'Защита: +2 MP','Обычная атака: +12% урона; победа: +5 HP'),
 mage:school('Светоруны',['ember_staff','lumen_staff','starforge_staff'],['linen_robe','astral_robe'],['scribe_amulet'],{skillDamage:8},{specialDiscount:1,victoryMp:5},'Навык: +8% урона','Особый приём дешевле на 1 MP; победа: +5 MP'),
 ranger:school('Теневые тропы',['hunter_bow','moon_bow','rift_bow'],['trail_jerkin','mist_armor'],['trail_compass'],{basicDamage:8},{classicCrit:5,d20Crit:1,trapReduction:10},'Обычная атака: +8% урона','Крит: +5 п.п. / порог d20 −1; ловушки: −10% урона'),
 cleric:school('Обет живого света',['amber_mace','oath_mace','sanctuary_mace'],['pilgrim_vest','dawn_vest'],['votive_charm'],{skillHeal:4},{guardHp:3,specialHeal:6},'Навык: +4 HP лечения','Защита: +3 HP; особый приём: +6 HP лечения')
});
export function gearSetStatus(s){
 const set=s&&Object.hasOwn(GEAR_SETS,s.classId)?GEAR_SETS[s.classId]:null;if(!set)return null;
 const slots=Object.fromEntries(['weapon','armor','charm'].map(k=>[k,set[k].includes(s.equip?.[k])]));
 const count=Object.values(slots).filter(Boolean).length,partial=slots.armor&&count>=2,full=partial&&count===3;
 return {set,slots,count,partial,full};
}
export function schoolEffects(s){
 const status=gearSetStatus(s);if(!status?.partial)return {};
 const effects={...status.set.partial};
 if(status.full)for(const [key,val] of Object.entries(status.set.full))effects[key]=(effects[key]||0)+val;
 return effects;
}
