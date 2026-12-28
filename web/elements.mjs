/** Solo RPG damage schools. Immutable, derived from canonical item and
 * monster identities; a save never supplies damage multipliers. */
const school=(name,icon)=>Object.freeze({name,icon});
export const DAMAGE_TYPES=Object.freeze({
 physical:school('Рубящий','⚔'), impact:school('Дробящий','⚒'), pierce:school('Колющий','➶'),
 fire:school('Огонь','♨'), frost:school('Лёд','❄'), storm:school('Молния','ϟ'),
 light:school('Свет','☀'), shadow:school('Тень','◈')
});
const affinity=(weak,resist,immune=[])=>Object.freeze({weak:Object.freeze(weak),resist:Object.freeze(resist),immune:Object.freeze(immune)});
const bone=affinity(['impact','light'],['pierce','shadow'],['bleed']),
 fungus=affinity(['fire'],['frost','pierce']),
 fire=affinity(['frost','storm'],['fire'],['burn']),
 ice=affinity(['fire','impact'],['frost']),
 spirit=affinity(['light','storm'],['physical','shadow'],['bleed']),
 armor=affinity(['impact','storm'],['pierce']),
 beasts=affinity(['pierce'],['shadow']),
 ooze=affinity(['fire','frost'],['pierce'],['bleed']),
 neutral=affinity([],[]);
export const MONSTER_AFFINITIES=Object.freeze({
 'Скелет':bone,'Крысолов':beasts,'Пещерная слизь':ooze,'Рыцарь из склепа':bone,'Костяной король':bone,
 'Грибной страж':fungus,'Ядовитый паук':affinity(['fire','impact'],['shadow']),'Троглодит':armor,
 'Споровый исполин':fungus,'Королева спор':fungus,
 'Обсидиановый рыцарь':armor,'Теневой бес':spirit,'Огненный элементаль':fire,
 'Обсидиановый дозорный':armor,'Теневой дракон':affinity(['light','storm'],['shadow','fire']),
 'Ледяной голем':ice,'Снежный волк':affinity(['fire','pierce'],['frost']),'Призрак инея':affinity(['fire','light'],['frost','shadow'],['bleed']),
 'Страж ледника':ice,'Ледяной великан':ice,
 'Страж кузни':armor,'Пепельный зверь':affinity(['frost','pierce'],['fire'],['burn']),'Магмовая слизь':affinity(['frost','storm'],['fire','pierce'],['burn','bleed']),
 'Пламенный кузнец':fire,'Феникс пепла':fire,
 'Рыцарь бездны':affinity(['light','impact'],['shadow','pierce']),'Разломный охотник':affinity(['light','pierce'],['shadow']),
 'Эхо пустоты':spirit,'Страж вечности':affinity(['light','storm'],['shadow','pierce']),'Владыка разлома':affinity(['light','storm'],['shadow','fire'])
});
export const WEAPON_TYPES=Object.freeze({
 sword:'physical',runeblade:'storm',dawn:'light',bloodfang:'shadow',frost:'frost',glacial:'frost',aurora:'light',
 iron_maul:'impact',ember_staff:'fire',hunter_bow:'pierce',amber_mace:'impact',
 sentinel_halberd:'physical',lumen_staff:'light',moon_bow:'pierce',oath_mace:'light',
 dawnaxt:'physical',starforge_staff:'fire',rift_bow:'frost',sanctuary_mace:'light',craft_blade:'physical'
});
export const weaponType=id=>Object.hasOwn(WEAPON_TYPES,id)?WEAPON_TYPES[id]:'physical';
export const affinityFor=o=>Object.hasOwn(MONSTER_AFFINITIES,o?.name)?MONSTER_AFFINITIES[o.name]:neutral;
export const damageMultiplier=(o,type)=>affinityFor(o).weak.includes(type)?125:affinityFor(o).resist.includes(type)?80:100;
const move=(type,effect)=>Object.freeze({type,effect});
const CLASS_MOVES=Object.freeze({
 warrior:Object.freeze({skill:move('physical','exposed'),special:move('impact','exposed')}),
 mage:Object.freeze({skill:move('fire','burn'),special:move('storm','weakened')}),
 ranger:Object.freeze({skill:move('pierce','bleed'),special:move('shadow','exposed')}),
 cleric:Object.freeze({skill:move('light','weakened'),special:move('light','weakened')})
});
export const ENEMY_EFFECTS=Object.freeze({
 exposed:Object.freeze({name:'Уязвимость',icon:'◇',turns:2,description:'Враг получает на 12% больше урона.'}),
 weakened:Object.freeze({name:'Ослабление',icon:'⌁',turns:2,description:'Ответный урон врага на 15% меньше.'}),
 burn:Object.freeze({name:'Ожог',icon:'♨',turns:2,description:'Враг теряет HP в конце следующих ходов, не ниже 1 HP.'}),
 bleed:Object.freeze({name:'Кровотечение',icon:'♦',turns:2,description:'Враг теряет HP в конце следующих ходов, не ниже 1 HP.'})
});
export function attackSchool(s,o,action){
 const move=CLASS_MOVES[s.classId]?.[action]||{type:weaponType(s.equip?.weapon),effect:null};
 const effect=move.effect,immune=!!effect&&affinityFor(o).immune.includes(effect);
 return {type:move.type,effect,immune,multiplier:damageMultiplier(o,move.type)};
}
export function activeEnemyEffects(s){
 return Object.entries(s?.enemyEffects||{}).filter(([id,n])=>Object.hasOwn(ENEMY_EFFECTS,id)&&Number.isInteger(n)&&n>0)
  .map(([id,left])=>({id,left,...ENEMY_EFFECTS[id]}));
}
export function validEnemyEffects(value,combat,enemy){
 if(!value||typeof value!=='object'||Array.isArray(value))return false;
 const entries=Object.entries(value);
 return (!entries.length||!!combat&&!!enemy)&&entries.every(([id,n])=>Object.hasOwn(ENEMY_EFFECTS,id)&&Number.isInteger(n)&&n>=1&&n<=ENEMY_EFFECTS[id].turns&&!affinityFor(enemy).immune.includes(id));
}
export const enemyDamageTaken=s=>s.enemyEffects?.exposed?112:100;
export const enemyDamageDealt=s=>s.enemyEffects?.weakened?85:100;
export function enemyEffectTick(s,o,before=activeEnemyEffects(s)){
 const total=before.reduce((n,e)=>n+(e.id==='burn'?2+Math.floor(s.depth/2):e.id==='bleed'?1+Math.floor(s.depth/2):0),0);
 return Math.max(0,Math.min(o.hp-1,Math.max(1,Math.floor(o.maxHp*.06)),total));
}
