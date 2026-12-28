import {homeOf,planPatrol,restorePatrolPositions,PATROL_TICK_MAX,temperament,temperamentLabel,clearSight} from './patrol.mjs';
import {EXPANDED_ITEMS,EXPANDED_RECIPES,EXPANDED_PERKS,EFFECT_FIELDS} from './gear-progression.mjs';
import {PROFESSIONS,PROFESSION_ITEMS,PROFESSION_RECIPES,initialProfessions,professionState,validProfessions} from './professions.mjs';
export {PROFESSIONS};
import {CITY_EXITS,OUTLAND_ZONES,WORLD_RESOURCES,defaultWorldState,isOutland,nearWorldNode,validWorldState,zonePortal} from './overworld.mjs';
import {canOccupy} from './navigation.mjs';
import {STANCES,stanceId,stanceOf,validStance,gearSetStatus,schoolEffects} from './tactics.mjs';
export {STANCES,stanceId,stanceOf,gearSetStatus};
import {MONSTER_PROFILES,monsterProfile,encounterIntent,CONDITIONS,validConditions,activeConditions,conditionOutgoing,conditionIncoming,conditionTickAmount,conditionDamage} from './encounters.mjs';
import {DAMAGE_TYPES,WEAPON_TYPES,weaponType,affinityFor,attackSchool,ENEMY_EFFECTS,activeEnemyEffects,validEnemyEffects,enemyDamageTaken,enemyDamageDealt,enemyEffectTick} from './elements.mjs';
export {DAMAGE_TYPES,WEAPON_TYPES,weaponType,affinityFor,attackSchool,ENEMY_EFFECTS,activeEnemyEffects};
import {RUNE_TRIALS,RUNE_REWARDS,trialDefinition,runeStatus,answerValid,answerCorrect,validRuneTrials} from './rune-trials.mjs';
export {RUNE_TRIALS,RUNE_REWARDS};
import {CITY_CHRONICLES,CHRONICLE_ROUTES,chronicleProfile,validChronicles} from './city-chronicles.mjs';
export {CITY_CHRONICLES,CHRONICLE_ROUTES};
import {STORY_SCENES,STORY_PATHS,storyReputation,storyEffects,validStoryPath} from './story-paths.mjs';
export {MONSTER_PROFILES,monsterProfile,CONDITIONS,activeConditions,conditionDamage,STORY_SCENES,STORY_PATHS,storyReputation};

export const RACES={
 human:{name:'Человек',icon:'♜',hp:6,mp:6,atk:1,def:0,desc:'Универсальный боец. Бонус к здоровью и мане.'},
 elf:{name:'Эльф',icon:'❧',hp:0,mp:16,atk:2,def:0,desc:'Много маны и точные удары.'},
 dwarf:{name:'Дварф',icon:'⚒',hp:15,mp:0,atk:0,def:2,desc:'Крепкий и стойкий. Повышенная защита.'},
 orc:{name:'Орк',icon:'ϟ',hp:10,mp:0,atk:4,def:0,desc:'Сильные удары, меньше магических ресурсов.'}
};
export const CLASSES={
 warrior:{name:'Воин',icon:'⚔',hp:58,mp:20,atk:9,def:5,skill:'Круговой удар',cost:5,desc:'Мощный удар и надёжная броня. Раскрывает защиту врага.'},
 mage:{name:'Маг',icon:'✧',hp:44,mp:37,atk:8,def:2,skill:'Огненная руна',cost:7,desc:'Огонь и молния: ожог и ослабление врага.'},
 ranger:{name:'Следопыт',icon:'➶',hp:49,mp:27,atk:10,def:3,skill:'Меткий выстрел',cost:5,desc:'Колющие и теневые атаки: кровотечение и уязвимость.'},
 cleric:{name:'Хранитель',icon:'✚',hp:53,mp:30,atk:7,def:4,skill:'Свет исцеления',cost:6,desc:'Удар светом одновременно лечит героя и ослабляет врага.'}
};
export const SIGNATURES={
 warrior:{name:'Раскол щита',cost:9,desc:'Мощный пробивающий удар; ответ врага ослаблен.'},
 mage:{name:'Грозовой разряд',cost:10,desc:'Молния наносит высокий урон, игнорируя броню.'},
 ranger:{name:'Теневой шаг',cost:8,desc:'Удар и уклонение от ответной атаки.'},
 cleric:{name:'Круг света',cost:8,desc:'Урон светом и лечение на 28 HP; ответ врага ослаблен.'}
};
export const TALENTS={
 fury:{name:'Ярость',icon:'✹',desc:'Постоянно +2 к атаке.',atk:2,def:0,hp:0,mp:0},
 shield:{name:'Стойкость',icon:'⬟',desc:'+2 к защите и +6 к здоровью.',atk:0,def:2,hp:6,mp:0},
 alchemy:{name:'Алхимия',icon:'⚗',desc:'Зелья восстанавливают на 12 больше здоровья.',atk:0,def:0,hp:0,mp:0},
 wisdom:{name:'Мудрость',icon:'✦',desc:'+10 к мане, магический навык дешевле на 1.',atk:0,def:0,hp:0,mp:10}
};
export const BACKGROUNDS={
 wanderer:{name:'Странник',icon:'◇',desc:'Свободный путь без дополнительных бонусов.',story:'Ты не принадлежишь ни одной гильдии. Только твои поступки определят твою историю.'},
 veteran:{name:'Ветеран',icon:'⚔',desc:'Одно зелье стойкости; +1 к Силе в d20.',ability:'str',items:{ward:1},story:'Ты видел падение крепостей, но не потерял веру в тех, кто сражается рядом.'},
 scholar:{name:'Архивариус',icon:'✧',desc:'Две эссенции; +1 к Разуму в d20.',ability:'int',items:{essence:2},story:'В древних рукописях ты отыскал карту глубин. Теперь пришло время увидеть правду.'},
 wayfinder:{name:'Следопыт дорог',icon:'➶',desc:'Две лунные травы и эликсир маны; +1 к Ловкости в d20.',ability:'dex',items:{herb:2,ether:1},story:'Ты знаешь, как найти тропу даже там, где никто ещё не проходил.'},
 apothecary:{name:'Травник',icon:'⚗',desc:'Одно большое зелье и лунная трава; +1 к Воле в d20.',ability:'wis',items:{greater:1,herb:1},story:'Ты искал лекарство от странной болезни, когда услышал о печатях.'},
 trader:{name:'Купец',icon:'◉',desc:'12 дополнительного золота; +1 к Обаянию в d20.',ability:'cha',gold:12,story:'Ты торговал на дальних рынках, пока не получил опасный заказ из глубин.'}
};
export const ATLAS=[
 {name:'Голоса катакомб',lore:'Костяной король был хранителем погребальных печатей. Его обет оказался сильнее жизни.'},
 {name:'Лес под землёй',lore:'Споры питаются древними рунами. Их королева защищает не сокровища, а корни мира.'},
 {name:'Память обсидиана',lore:'Теневой дракон охраняет не дверь, а тайну того, кто впервые расколол печать.'},
 {name:'Зимний обет',lore:'Великан застыл в карауле на века, пока северный свет не пробудил его.'},
 {name:'Искры падшего солнца',lore:'Кузнецы пытались приручить звезду. Её пепел обрёл крылья и волю.'},
 {name:'Последний свидетель',lore:'Разлом возник там, где хранители поспешили запечатать истину вместе с тьмой.'}
];
export function atlasStatus(s){const discovered=Math.round(s.floor.seen.length/(s.floor.w*s.floor.h)*100),boss=s.floor.objects.find(o=>o.kind==='boss'),claimed=!!s.atlas?.includes(s.depth);return {discovered,bossDefeated:!!boss?.dead,claimed,ready:discovered>=65&&!!boss?.dead&&!claimed&&!s.combat}}
export function claimAtlas(s){const v=atlasStatus(s);if(!v.ready)return false;s.atlas??=[];s.atlas.push(s.depth);s.gold+=20+s.depth*5;give(s,'herb',2);if(s.depth>=4)give(s,'sunsteel');else give(s,'essence');award(s,15+s.depth*5);log(s,'Атлас: '+ATLAS[s.depth-1].name+'. История открыта, получены опыт и материалы.');return true}
export const GUILDS={
 lantern:{name:'Орден Фонаря',npc:'captain',icon:'⚔',motto:'Защищай тех, кто не может защитить себя.',ranks:['Новобранец','Дозорный','Страж','Рыцарь Фонаря'],missions:[
 {title:'Безопасная дорога',desc:'Победи 5 противников.',goals:[['kills',5]],gold:30,xp:25,item:'ward',count:1},
 {title:'Ночной дозор',desc:'Доберись до второй глубины и победи 18 противников.',goals:[['depth',2],['kills',18]],gold:65,xp:45,item:'greater',count:2},
 {title:'Зов северной крепости',desc:'Достигни четвёртой глубины и победи 40 противников.',goals:[['depth',4],['kills',40]],gold:120,xp:70,item:'frostcore',count:1}]},
 mapmakers:{name:'Союз Картографов',npc:'scholar',icon:'◇',motto:'Знание открывает двери, которых не видит меч.',ranks:['Ученик','Путеводитель','Летописец','Хранитель Атласа'],missions:[
 {title:'Забытые сундуки',desc:'Найди три сундука или тайника.',goals:[['chests',3]],gold:30,xp:25,item:'essence',count:2},
 {title:'Карта первых печатей',desc:'Доберись до третьей глубины и найди восемь сундуков.',goals:[['depth',3],['chests',8]],gold:65,xp:45,item:'crystal',count:1},
 {title:'Следы вечности',desc:'Достигни пятой глубины и найди 15 сундуков.',goals:[['depth',5],['chests',15]],gold:120,xp:70,item:'sunsteel',count:2}]},
 forge:{name:'Гильдия Горна',npc:'smith',icon:'⚒',motto:'Из обломков рождается легенда.',ranks:['Подмастерье','Мастер','Знаток рун','Хранитель Горна'],missions:[
 {title:'Железо для мастерской',desc:'Передай кузнецу две железные руды.',goals:[['ore',2]],donate:'ore',amount:2,gold:20,xp:25,item:'herb',count:2},
 {title:'Рунный заказ',desc:'Передай три эссенции тени.',goals:[['essence',3]],donate:'essence',amount:3,gold:45,xp:45,item:'crystal',count:1},
 {title:'Металл звезды',desc:'Передай две единицы солнечной стали.',goals:[['sunsteel',2]],donate:'sunsteel',amount:2,gold:110,xp:70,item:'frostcore',count:2}]}
};
// Regional stories complement (and never reset) the original permanent guild.
export const CITIES={
 harbor:{name:'Речная Гавань',subtitle:'Караванный порт',desc:'Первый приют героев. Три гильдии, торговля и мастерская.',unlock:1,missions:[]},
 iron:{name:'Железный Перевал',subtitle:'Горный бастион',desc:'Торная дорога между скалами ведёт к дозорным и кузницам.',unlock:2,missions:[
 {npc:'marshal',title:'Дозор у перевала',desc:'Разбей дозоры тьмы: доберись до 2-й глубины и одержи 12 побед.',reply:'Теперь торговые обозы смогут пройти под защитой.',goals:[['depth',2],['kills',12]],gold:25,xp:20,item:'ward',count:1},
 {npc:'founder',title:'Второй огонь горна',desc:'Передай 4 железные руды на ремонт ворот.',reply:'Ворота снова выдержат осаду. Заходи к нам, путник.',goals:[['ore',4]],donate:'ore',amount:4,gold:25,xp:25,item:'essence',count:1},
 {npc:'marshal',title:'Присяга горным дорогам',desc:'Доберись до 4-й глубины и одержи 35 побед.',reply:'Твоё имя теперь на знамени Перевала.',goals:[['depth',4],['kills',35]],gold:55,xp:40,item:'frostcore',count:1}
 ]},
 glade:{name:'Серебряная Роща',subtitle:'Обитель сказителей',desc:'Тихий город вокруг священного источника. Лекари, хранители знаков и странники.',unlock:3,missions:[
 {npc:'healer',title:'Лекарство для хранителей',desc:'Передай лекарю 3 лунные травы.',reply:'Настой готов. Мы спасли ещё одного путника.',goals:[['herb',3]],donate:'herb',amount:3,gold:16,xp:20,item:'greater',count:1},
 {npc:'oracle',title:'Шёпот забытых печатей',desc:'Разреши не менее 5 тайн глубин (любым способом).',reply:'Голоса прошлого наконец слышны. Они не будут забыты.',goals:[['secrets',5]],gold:35,xp:30,item:'crystal',count:1},
 {npc:'oracle',title:'Свет в конце пути',desc:'Открой две записи Атласа и достигни 5-й глубины.',reply:'Истории вернулись в мир. Роща благодарит тебя.',goals:[['atlas',2],['depth',5]],gold:60,xp:40,item:'sunsteel',count:1}
 ]}
};
export const cityUnlocked=(s,id)=>!!s&&typeof id==='string'&&Object.hasOwn(CITIES,id)&&s.depth>=CITIES[id].unlock;
export function cityVisit(s,id){if(!townVisitAllowed(s)||!cityUnlocked(s,id))return false;s.cityProgress??={last:'harbor',stages:{iron:0,glade:0}};s.cityProgress.last=id;s.worldTravel??=defaultWorldState(id);s.worldTravel.zone=id;s.worldTravel.entry=id;return true}
// Regional travel preserves the original dungeon position; movement happens within the current zone.
export function worldState(s){return s.worldTravel||defaultWorldState(cityUnlocked(s,s.cityProgress?.last)?s.cityProgress.last:'harbor')}
export function worldPortalAvailable(s,node){return !!node&&townVisitAllowed(s)&&(!Object.hasOwn(CITIES,node.target)||cityUnlocked(s,node.target))}
export function moveWorldPortal(s,id,pose){if(!townVisitAllowed(s)||typeof id!=='string')return false;const state=worldState(s),node=zonePortal(state.zone,id);if(!worldPortalAvailable(s,node)||!nearWorldNode(pose,node)||isOutland(state.zone)&&!canOccupy(OUTLAND_ZONES[state.zone].tiles,pose.x,pose.y))return false;
 s.worldTravel??=state;
 if(Object.hasOwn(CITIES,node.target)){if(!cityVisit(s,node.target))return false}
 else {s.worldTravel.zone=node.target;s.worldTravel.entry=node.entry}
 log(s,'Путь открыт: '+(CITIES[node.target]?.name||OUTLAND_ZONES[node.target]?.name||'дорога')+'.');return true}
export function worldResourceStatus(s,id){const node=typeof id==='string'&&Object.hasOwn(WORLD_RESOURCES,id)?WORLD_RESOURCES[id]:null;if(!node)return null;const state=worldState(s),used=(state.harvest[id]||0)>=s.depth,full=quantity(s,node.item)+node.count>999;return {node,used,full,ready:townVisitAllowed(s)&&state.zone===node.zone&&!used&&!full}}
export function gatherWorldResource(s,id,pose){const v=worldResourceStatus(s,id);if(!v?.ready||!nearWorldNode(pose,v.node)||!canOccupy(OUTLAND_ZONES[v.node.zone].tiles,pose.x,pose.y))return false;s.worldTravel??=worldState(s);s.worldTravel.harvest[id]=s.depth;give(s,v.node.item,v.node.count);log(s,v.node.name+': '+ITEMS[v.node.item].name+' ×'+v.node.count+'. Новое месторождение доступно после следующей глубины.');return true}
function cityValue(s,key){return ['kills','chests','depth'].includes(key)?s[key]:key==='atlas'?(s.atlas||[]).length:key==='secrets'?Object.keys(s.secrets||{}).length:quantity(s,key)}
export function cityStoryStatus(s,id){if(typeof id!=='string'||!Object.hasOwn(CITIES,id)||id==='harbor')return null;const city=CITIES[id],stage=s.cityProgress?.stages?.[id]||0,mission=city.missions[stage]||null,progress=mission?.goals.map(([key,target])=>({key,target,value:cityValue(s,key)}))||[];return {stage,total:city.missions.length,mission,progress,ready:!!mission&&cityUnlocked(s,id)&&progress.every(q=>q.value>=q.target),last:stage?city.missions[stage-1]:null}}
export function claimCityStory(s,id,npc){if(!townVisitAllowed(s)||!cityUnlocked(s,id)||s.cityProgress?.last!==id||worldState(s).zone!==id)return false;const v=cityStoryStatus(s,id),m=v?.mission;if(!v?.ready||m.npc!==npc||s.gold+m.gold>1000000||quantity(s,m.item)+m.count>999)return false;if(m.donate&&!take(s,m.donate,m.amount))return false;s.cityProgress.stages[id]++;s.gold+=m.gold;give(s,m.item,m.count);award(s,m.xp);log(s,CITIES[id].name+': '+m.title+'. '+m.reply);return true}
// City's added chronicle is independent of the legacy guild, profession and
// regional mission chains. A selected branch is permanent, explicit and safe.
export function chronicleGoal(s,k){
 if(k==='herbSites')return Object.entries(worldState(s).harvest||{}).filter(([id,d])=>Object.hasOwn(WORLD_RESOURCES,id)&&WORLD_RESOURCES[id].item==='herb'&&d>0).length;
 if(k==='smithing')return professionState(s,'smithing').rank;
 return cityValue(s,k);
}
export function cityChronicleStatus(s,id){
 const v=chronicleProfile(s,id);if(!v)return null;
 const unlocked=cityUnlocked(s,id),m=v.task;
 const goals=m?Object.entries(m.goals).map(([key,target])=>({key,target,value:chronicleGoal(s,key)})):[];
 const donations=m?Object.entries(m.donate).map(([key,target])=>({key,target,value:quantity(s,key)})):[];
 const resources=goals.every(q=>q.value>=q.target)&&donations.every(q=>q.value>=q.target);
 const room=!!m&&s.gold+m.gold<=1000000&&Object.entries(m.items).every(([key,count])=>itemAccess(s,key).ok&&quantity(s,key)-(m.donate[key]||0)+count<=999);
 return {...v,unlocked,goals,donations,resources,room,ready:unlocked&&!!m&&resources&&room};
}
function atChronicleCity(s,id){return townVisitAllowed(s)&&cityUnlocked(s,id)&&s.cityProgress?.last===id&&worldState(s).zone===id}
export function startCityChronicle(s,id,route,npc){
 const v=cityChronicleStatus(s,id);
 if(!v||!atChronicleCity(s,id)||v.routeId!==null||v.def.origin!==npc||!CHRONICLE_ROUTES.includes(route))return false;
 s.cityChronicles??={};s.cityChronicles[id]={route,finished:0};
 log(s,CITIES[id].name+': выбран путь «'+v.def.routes[route].title+'».');return true;
}
export function claimCityChronicle(s,id,npc,taskId){
 const v=cityChronicleStatus(s,id),m=v?.task;
 if(!atChronicleCity(s,id)||!v?.ready||m.npc!==npc||m.id!==taskId)return false;
 for(const [key,count] of Object.entries(m.donate))take(s,key,count);
 s.cityChronicles[id].finished++;s.gold+=m.gold;
 for(const [key,count] of Object.entries(m.items))give(s,key,count);
 award(s,m.xp);
 log(s,CITIES[id].name+': '+m.title+'. '+m.reply);return true;
}
export function localTownBenefits(s){
 const id=worldState(s).zone,v=cityUnlocked(s,id)?chronicleProfile(s,id):null;
 const guild=townStatus(s).discount,local=v?.discount||0;
 return {guild,local,discount:Math.min(.20,guild+local),rest:v?.rest||8,rep:v?.rep||0,rank:v?.rank||'Незнакомец'};
}
export const townVisitAllowed=s=>!!s&&!s.combat&&(s.x===1&&s.y===1||at(s)?.kind==='exit'&&!s.floor.objects.some(o=>o.kind==='boss'&&!o.dead));
export function townStatus(s){const state=s.town||{guild:null,stage:0};const guild=GUILDS[state.guild],stage=state.stage,mission=guild?.missions[stage];return {guild:state.guild,stage,rank:guild?.ranks[stage]||'Вольный путешественник',reputation:stage*25,mission:mission||null,progress:mission?.goals.map(([key,target])=>({key,target,value:['kills','chests','depth'].includes(key)?s[key]:quantity(s,key)}))||[],ready:!!mission&&mission.goals.every(([key,target])=>(['kills','chests','depth'].includes(key)?s[key]:quantity(s,key))>=target),discount:stage>=2?.10:0}}
export function joinGuild(s,id){if(!townVisitAllowed(s)||!Object.hasOwn(GUILDS,id)||s.town?.guild)return false;s.town={guild:id,stage:0};log(s,'Новая гильдия: '+GUILDS[id].name+'. Началась новая история.');return true}
export function claimTownMission(s){if(!townVisitAllowed(s))return false;const v=townStatus(s),m=v.mission;if(!v.ready||!m||s.gold+m.gold>1000000||quantity(s,m.item)+m.count>999)return false;if(m.donate&&!take(s,m.donate,m.amount))return false;s.town.stage++;s.gold+=m.gold;give(s,m.item,m.count);award(s,m.xp);log(s,'Городское поручение: '+m.title+'. Новый ранг: '+GUILDS[s.town.guild].ranks[s.town.stage]+'.');return true}
export function townRest(s){if(!townVisitAllowed(s))return false;const price=localTownBenefits(s).rest;if(s.gold<price)return false;const t=stats(s);if(s.hp===t.hp&&s.mp===t.mp)return false;s.gold-=price;s.hp=t.hp;s.mp=t.mp;s.stamina=100;s.specialCooldown=0;log(s,(s.cityProgress?.last==='iron'?'Таверна У Скалы':s.cityProgress?.last==='glade'?'Тихий приют':'Таверна Янтарь')+': силы восстановлены за '+price+' золота.');return true}
export function townStock(s){return ['potion','ether','herb','ore','ward','greater','antidote','bandage','neutralizer','sword','armor',...(s.depth>=3?['runeblade','chain']:[]),...(s.depth>=5?['dawn','aegis']:[]),...newMarketStock(s)];}
export function townPrice(s,id){if(!Object.hasOwn(ITEMS,id))return null;return Math.ceil(ITEMS[id].price*(1-localTownBenefits(s).discount))}
export function townBuy(s,id){if(!townVisitAllowed(s)||!townStock(s).includes(id)||!itemAccess(s,id).ok||s.gold<townPrice(s,id)||quantity(s,id)>=999)return false;s.gold-=townPrice(s,id);give(s,id);log(s,'Рынок: приобретено '+ITEMS[id].name+'.');return true}
export function townSell(s,id){if(!townVisitAllowed(s)||!Object.hasOwn(ITEMS,id)||ITEMS[id].noSell||quantity(s,id)<1||Object.values(s.equip).includes(id)&&quantity(s,id)===1||s.gold+sellPrice(id)>1000000)return false;take(s,id);if(!quantity(s,id)&&s.enhancements)delete s.enhancements[id];s.gold+=sellPrice(id);log(s,'Рынок: продано '+ITEMS[id].name+'.');return true}
export function townCraft(s,id){if(!townVisitAllowed(s))return false;const recipe=RECIPES.find(x=>x.id===id);if(!recipe||!recipeAccess(s,id).ok||quantity(s,id)+recipe.count>999||Object.entries(recipe.need).some(([item,n])=>quantity(s,item)<n))return false;for(const [item,n] of Object.entries(recipe.need))take(s,item,n);give(s,id,recipe.count);log(s,'Городская кузница: '+ITEMS[id].name+' ×'+recipe.count+'.');return true}
export function professionStatus(s,id){
 if(typeof id!=='string'||!Object.hasOwn(PROFESSIONS,id))return null;
 const def=PROFESSIONS[id],p=professionState(s,id),stage=def.stages[p.rank]||null;
 return {rank:p.rank,rankName:def.ranks[p.rank],practice:p.practice,stage,ready:!!stage&&cityUnlocked(s,stage.city)&&(stage.need?Object.entries(stage.need).every(([k,n])=>quantity(s,k)>=n):p.practice)};
}
function professionAt(s,id,city,npc){
 const v=professionStatus(s,id),m=v?.stage;
 return townVisitAllowed(s)&&m&&cityUnlocked(s,city)&&s.cityProgress?.last===city&&worldState(s).zone===city&&m.city===city&&m.npc===npc?v:null;
}
export function practiceProfession(s,id,city,npc){
 const v=professionAt(s,id,city,npc);if(!v||!v.stage.recipe||v.practice)return false;
 if(!townCraft(s,v.stage.recipe))return false;
 s.professions??=initialProfessions();s.professions[id].practice=true;
 log(s,PROFESSIONS[id].name+': практическая работа готова. Покажи её наставнику.');return true;
}
export function claimProfession(s,id,city,npc){
 const v=professionAt(s,id,city,npc);if(!v?.ready)return false;
 if(v.stage.need)for(const [k,n] of Object.entries(v.stage.need))take(s,k,n);
 s.professions??=initialProfessions();s.professions[id]={rank:v.rank+1,practice:false};
 log(s,PROFESSIONS[id].name+': получен ранг «'+PROFESSIONS[id].ranks[v.rank+1]+'».');return true;
}
export const SECRET_TYPES={
 inscription:{name:'Руническая стела',icon:'◇',ability:'int',safe:'Скопировать символы',risk:'Расшифровать древний текст',reward:'essence',variant:0},
 reliquary:{name:'Запертая реликвия',icon:'⚿',ability:'str',safe:'Забрать внешний фрагмент',risk:'Вскрыть печать',reward:'crystal',variant:1},
 echo:{name:'Эхо прошлого',icon:'✧',ability:'wis',safe:'Вспомнить имя путника',risk:'Прикоснуться к видению',reward:'greater',variant:2}
};
const SECRET_LORE=[
 ['На камне сохранились знаки погребальных хранителей.','Медная скоба держит крошечный реликварий.','В тумане звучит голос последнего дозорного.'],
 ['Корни грибов обвивают сияющие руны.','Между спорами мерцает янтарный футляр.','Слышна песня забытых травников.'],
 ['На обсидиане вырезан древний договор с драконом.','Золотая печать прикрывает осколок тёмного стекла.','Видение показывает падение храма.'],
 ['Под инеем видны знаки северного великана.','В прозрачном льду заключено сердцевинное зерно.','Сквозь холод слышен зимний караул.'],
 ['Раскалённый камень хранит формулу кузнецов.','Солнечный металл обвивает светящуюся шкатулку.','В пепле угадывается голос феникса.'],
 ['Знаки на стене меняются при каждом взгляде.','В пустоте мерцает последняя сломанная печать.','Голос из разлома просит сохранить память.']
];
const placementCache=new Map();
export function secretLocations(s){
 const cacheKey=s.seed+':'+s.depth;if(placementCache.has(cacheKey))return placementCache.get(cacheKey);
 const f=s.floor,blocked=new Set(f.objects.map(homeOf).map(o=>o.x+','+o.y)),q=[[1,1,0]],seen=new Set(['1,1']),eligible=[];
 for(let i=0;i<q.length;i++){const [x,y,d]=q[i],neighbors=dirs.map(([dx,dy])=>[x+dx,y+dy]).filter(([nx,ny])=>f.tiles[ny]?.[nx]);if(d>=4&&Math.abs(x-1)+Math.abs(y-1)>=4&&!blocked.has(x+','+y)){const h=(Math.imul(x+41,73856093)^Math.imul(y+271,19349663)^Math.imul(s.seed+17,83492791)^Math.imul(s.depth,41717))>>>0;eligible.push({x,y,h,deadend:neighbors.length===1,d})}
 for(const [nx,ny] of neighbors){const k=nx+','+ny;if(!seen.has(k)){seen.add(k);q.push([nx,ny,d+1])}}}
 eligible.sort((a,b)=>Number(b.deadend)-Number(a.deadend)||a.h-b.h||b.d-a.d);
 let chosen=[];for(const [id,type] of Object.entries(SECRET_TYPES)){const p=eligible.find(c=>chosen.every(o=>Math.abs(c.x-o.x)+Math.abs(c.y-o.y)>=4))||eligible.find(c=>chosen.every(o=>c.x!==o.x||c.y!==o.y));if(!p)continue;chosen.push(Object.freeze({id,kind:'secret',variant:type.variant,x:p.x,y:p.y,name:type.name}))}
 if(placementCache.size>=128)placementCache.clear();chosen=Object.freeze(chosen);placementCache.set(cacheKey,chosen);return chosen;
}
export function activeSecrets(s){return secretLocations(s).filter(o=>!s.secrets?.[s.depth+':'+o.id])}
export function secretAt(s,x=s.x,y=s.y){return activeSecrets(s).find(o=>o.x===x&&o.y===y)||null}
export function secretLore(s,id){const t=SECRET_TYPES[id];return t?SECRET_LORE[s.depth-1][t.variant]:''}
export const secretDC=s=>Math.min(18,10+s.depth);
export function resolveSecret(s,id,choice,r=Math.random){
 const event=secretAt(s);if(!event||event.id!==id||s.combat||s.won||!['safe','risk'].includes(choice))return false;
 const type=SECRET_TYPES[id],records=s.secrets??(s.secrets={});let success=true;clearRolls(s);
 if(choice==='risk'){if(isD20(s))success=recordCheck(s,'Тайна: '+type.name,rollCheck(r,mod(abilities(s)[type.ability])+mastery(s),secretDC(s))).success;else success=r()<.65}
 records[s.depth+':'+id]={choice,success};
 log(s,'Записан фрагмент рунического испытания: '+trialDefinition(s.seed,s.depth).clues[id]);
 if(success){if(choice==='risk'){give(s,type.reward);if(s.depth>=4&&id==='reliquary')give(s,'sunsteel');s.gold+=10+s.depth*3;award(s,15+s.depth*4)}else{give(s,'herb');s.gold+=3+s.depth;award(s,5+s.depth)}log(s,'Тайна раскрыта: '+type.name+(choice==='risk'?' — найден редкий дар.':' — сохранена малая находка.'))}
 else {if(id==='echo'){const loss=Math.min(s.mp,6+s.depth);s.mp-=loss;log(s,'Эхо поглотило '+loss+' MP. Тайна угасла.')}else {trapDamage(s);log(s,'Опасная печать рассыпалась. Повторить попытку нельзя.')}}return true;
}
// Clues come from the three existing mysteries regardless of their outcome.
export function runeTrialStatus(s,depth=s.depth){
 const v=runeStatus(s,depth);if(!v)return null;
 const here=depth===s.depth&&!s.combat&&!s.won&&at(s)?.kind==='altar';
 const canClaim=Object.fromEntries(RUNE_REWARDS.map(id=>{
  const r=v.rewards[id];return [id,here&&v.record.solved&&!v.record.reward&&s.gold+r.gold<=1000000&&Object.entries(r.items).every(([key,count])=>itemAccess(s,key).ok&&quantity(s,key)+count<=999)]
 }));
 return {...v,here,canSolve:here&&v.count===3&&!v.locked&&!v.record.solved,canClaim};
}
export function submitRuneTrial(s,sequence){
 const v=runeTrialStatus(s);if(!v?.canSolve||!answerValid(s,sequence))return false;
 s.runeTrials??={};
 if(answerCorrect(s,sequence)){s.runeTrials[s.depth]={mistakes:0,solved:true,reward:null};log(s,'Испытание «'+v.title+'» решено. Скрытый отсек алтаря открыт!');return true}
 const mistakes=v.record.mistakes+1,loss=Math.min(s.mp,3+s.depth);
 s.mp-=loss;s.runeTrials[s.depth]={mistakes,solved:false,reward:null};
 log(s,'Руны погасли: неверный порядок. −'+loss+' MP.'+(mistakes===3?' Алтарь замкнулся до отдыха у костра.':' Попыток осталось '+(3-mistakes)+'.'));
 return true;
}
export function claimRuneTrial(s,id){
 const v=runeTrialStatus(s);if(!v||typeof id!=='string'||!RUNE_REWARDS.includes(id)||!v.canClaim[id])return false;
 const r=v.rewards[id];s.runeTrials[s.depth].reward=id;
 s.gold+=r.gold;for(const [key,count] of Object.entries(r.items))give(s,key,count);award(s,r.xp);
 log(s,'Дар скрытого отсека: '+r.name+'. '+r.gold+' золота и '+r.xp+' опыта.');return true;
}
export function secretJournal(s){let out=[];for(let d=1;d<=6;d++)for(const [id,t] of Object.entries(SECRET_TYPES)){const record=s.secrets?.[d+':'+id];out.push({depth:d,id,name:t.name,record:record||null,lore:record?SECRET_LORE[d-1][t.variant]:null})}return out}
export const PERKS={
 strength:{branch:'Боевой путь',name:'Сила клинка',desc:'+3 атаки.',requires:null,atk:3},
 precision:{branch:'Боевой путь',name:'Точная рука',desc:'+12% шанс критического удара.',requires:'strength'},
 reaper:{branch:'Боевой путь',name:'Жнец',desc:'После победы восстанови 10 HP.',requires:'precision'},
 vigor:{branch:'Путь стража',name:'Несгибаемость',desc:'+15 HP.',requires:null,hp:15},
 bulwark:{branch:'Путь стража',name:'Крепкий щит',desc:'+3 защиты.',requires:'vigor',def:3},
 bastion:{branch:'Путь стража',name:'Бастион',desc:'Защита снижает урон с 1/3 до 1/5.',requires:'bulwark'},
 focus:{branch:'Путь магии',name:'Сосредоточение',desc:'+10 MP.',requires:null,mp:10},
 rune:{branch:'Путь магии',name:'Мастер рун',desc:'Навык наносит на 30% больше урона.',requires:'focus'},
 channel:{branch:'Путь магии',name:'Проводник',desc:'Защита восстанавливает 9 MP вместо 5.',requires:'rune'},
 trapSense:{branch:'Путь исследователя',name:'Чутьё ловушек',desc:'Замечает ловушки на видимых клетках рядом с героем. В темноте и за стенами не видит.',minLevel:2,requires:null},
 ...EXPANDED_PERKS
};
export const ITEMS={
 potion:{name:'Зелье исцеления',icon:'♥',type:'consumable',price:12,sellPrice:4,healHp:32,alchemy:true,desc:'Восстанавливает 32 HP (+12 с Алхимией).'},
 ether:{name:'Эликсир маны',icon:'♦',type:'consumable',price:10,healMp:20,desc:'Восстанавливает 20 MP.'},
 herb:{name:'Лунная трава',icon:'❧',type:'material',price:4,desc:'Для зелий и ремесла.'},
 ore:{name:'Железная руда',icon:'◆',type:'material',price:6,desc:'Металл для оружия и брони.'},
 essence:{name:'Эссенция тени',icon:'✧',type:'material',price:9,desc:'Редкий материал из монстров.'},
 sword:{name:'Стальной клинок',icon:'⚔',type:'weapon',atk:4,price:28,desc:'+4 атаки.'},
 runeblade:{name:'Рунный клинок',icon:'⚔',type:'weapon',atk:8,price:62,desc:'+8 атаки.'},
 dawn:{name:'Клинок рассвета',icon:'⚔',type:'weapon',atk:13,price:110,desc:'+13 атаки.'},
 armor:{name:'Кожаный доспех',icon:'⬟',type:'armor',def:3,price:25,desc:'+3 защиты.'},
 chain:{name:'Рунная кольчуга',icon:'⬟',type:'armor',def:6,price:57,desc:'+6 защиты.'},
 aegis:{name:'Доспех стража',icon:'⬟',type:'armor',def:10,price:105,desc:'+10 защиты.'},
 key:{name:'Древний ключ',icon:'⚿',type:'material',price:15,rarity:'rare',noBuy:true,noSell:true,desc:'Открывает запечатанный тайник. Добывается с элитного врага.'},
 crystal:{name:'Осколок печати',icon:'◈',type:'material',price:18,rarity:'rare',noBuy:true,desc:'Редкое ремесло. Награда за тайники и задания.'},
 greater:{name:'Большое зелье',icon:'♥',type:'consumable',price:24,sellPrice:10,healHp:60,alchemy:true,rarity:'uncommon',desc:'Восстанавливает 60 HP (+12 с Алхимией).'},
 ward:{name:'Эликсир стойкости',icon:'⬟',type:'consumable',price:18,sellPrice:7,guard:true,combatOnly:true,rarity:'uncommon',desc:'При использовании в бою снижает ответный удар до 1/3.'},
 moonring:{name:'Кольцо путника',icon:'◉',type:'charm',price:45,rarity:'rare',noBuy:true,hp:15,desc:'+15 HP. Награда исследователю.'},
 wind:{name:'Амулет ветра',icon:'◇',type:'charm',price:42,rarity:'rare',noBuy:true,mp:12,desc:'+12 MP. Создаётся на алтаре.'},
 bloodfang:{name:'Клык короля',icon:'⚔',type:'weapon',price:72,rarity:'epic',noBuy:true,atk:10,leech:3,desc:'+10 атаки; каждый успешный удар лечит до 3 HP.'},
 sporeshell:{name:'Панцирь спор',icon:'⬟',type:'armor',price:95,rarity:'epic',noBuy:true,def:8,hp:10,desc:'+8 защиты и +10 HP.'},
 dragonheart:{name:'Сердце дракона',icon:'◈',type:'charm',price:145,rarity:'legendary',noBuy:true,atk:5,hp:20,mp:14,desc:'+5 атаки, +20 HP и +14 MP.'},
 frost:{name:'Ледяная кромка',icon:'⚔',type:'weapon',price:95,rarity:'epic',noBuy:true,atk:12,desc:'+12 атаки. Создаётся из осколков печати.'},
 guardian:{name:'Талисман стража',icon:'◇',type:'charm',price:90,rarity:'epic',noBuy:true,def:4,desc:'+4 защиты. Создаётся из осколков печати.'},
 frostcore:{name:'Сердцевина льда',icon:'❄',type:'material',price:28,rarity:'epic',noBuy:true,desc:'Материал второй главы. Добывается с элит и боссов.'},
 sunsteel:{name:'Солнечная сталь',icon:'◆',type:'material',price:30,rarity:'epic',noBuy:true,desc:'Материал второй главы. Добывается из тайников.'},
 glacial:{name:'Клык ледника',icon:'⚔',type:'weapon',price:180,rarity:'legendary',noBuy:true,atk:20,leech:5,desc:'+20 атаки; удар восстанавливает до 5 HP.'},
 solar:{name:'Панцирь солнца',icon:'⬟',type:'armor',price:210,rarity:'legendary',noBuy:true,def:16,hp:25,desc:'+16 защиты и +25 HP.'},
 voidstar:{name:'Звезда бездны',icon:'◈',type:'charm',price:230,rarity:'legendary',noBuy:true,atk:9,def:5,mp:18,desc:'+9 атаки, +5 защиты и +18 MP.'},
 aurora:{name:'Клинок сияния',icon:'⚔',type:'weapon',price:190,rarity:'legendary',noBuy:true,atk:19,mp:10,desc:'+19 атаки и +10 MP.'},
 frostguard:{name:'Ледяная мантия',icon:'⬟',type:'armor',price:160,rarity:'epic',noBuy:true,def:13,hp:18,desc:'+13 защиты и +18 HP.'},
 elixir:{name:'Эликсир феникса',icon:'♥',type:'consumable',price:40,rarity:'epic',noBuy:true,healHp:85,healMp:25,desc:'Восстанавливает 85 HP и 25 MP.'},
 antidote:{name:'Противоядие',icon:'⚗',type:'consumable',price:14,sellPrice:5,rarity:'uncommon',combatOnly:true,cleanse:['poison'],desc:'Снимает яд. Применяется в бою; враг получает ответный ход.'},
 bandage:{name:'Лечебная повязка',icon:'✚',type:'consumable',price:12,sellPrice:4,rarity:'common',combatOnly:true,cleanse:['bleed'],desc:'Останавливает кровотечение. Применяется в бою.'},
 neutralizer:{name:'Отвар очищения',icon:'⚗',type:'consumable',price:18,sellPrice:7,rarity:'uncommon',combatOnly:true,cleanse:['burn','chill','shaken'],desc:'Снимает ожог, оцепенение и ошеломление. Применяется в бою.'},
 ...EXPANDED_ITEMS,
 ...PROFESSION_ITEMS
};
export const RECIPES=[
 {id:'potion',count:2,need:{herb:2}},{id:'ether',count:2,need:{herb:1,essence:1}},
 {id:'sword',count:1,need:{ore:3}},{id:'armor',count:1,need:{ore:2,herb:1}},
 {id:'runeblade',count:1,need:{ore:4,essence:2}},{id:'chain',count:1,need:{ore:3,essence:2}},
 {id:'dawn',count:1,need:{ore:6,essence:4}},{id:'aegis',count:1,need:{ore:5,essence:4}},
 {id:'greater',count:2,need:{herb:3,essence:1}},
 {id:'ward',count:2,need:{herb:2,ore:1}},
 {id:'wind',count:1,need:{essence:2,crystal:1}},
 {id:'frost',count:1,need:{ore:5,essence:3,crystal:2}},
 {id:'guardian',count:1,need:{ore:3,crystal:2}},
 {id:'aurora',count:1,need:{ore:7,crystal:3,frostcore:2,sunsteel:2}},
 {id:'frostguard',count:1,need:{ore:6,essence:4,frostcore:2}},
 {id:'elixir',count:2,need:{herb:3,essence:2,sunsteel:1}},
 {id:'antidote',count:2,need:{herb:3,essence:1}},
 {id:'bandage',count:2,need:{herb:2}},
 {id:'neutralizer',count:2,need:{herb:2,essence:2}},
 ...EXPANDED_RECIPES,
 ...PROFESSION_RECIPES
];
export const FLOORS=[
 {name:'Затерянные катакомбы',subtitle:'I · Прах древних',color:'#7eb9b1',boss:'Костяной король',bossIcon:'♛'},
 {name:'Грибные пещеры',subtitle:'II · Ядовитый шёпот',color:'#93b76e',boss:'Королева спор',bossIcon:'♛'},
 {name:'Храм обсидиана',subtitle:'III · Последняя печать',color:'#cc8e7c',boss:'Теневой дракон',bossIcon:'♛'},
 {name:'Ледяные чертоги',subtitle:'IV · Зов ледника',color:'#9ed3ed',boss:'Ледяной великан',bossIcon:'❄'},
 {name:'Кузня падшего солнца',subtitle:'V · Пепел звезды',color:'#ecaf67',boss:'Феникс пепла',bossIcon:'☀'},
 {name:'Разлом вечности',subtitle:'VI · Сердце бездны',color:'#b2a1ed',boss:'Владыка разлома',bossIcon:'◈'}
];
export const HEADINGS=[
 {name:'Восток',short:'В',dx:1,dy:0},
 {name:'Юг',short:'Ю',dx:0,dy:1},
 {name:'Запад',short:'З',dx:-1,dy:0},
 {name:'Север',short:'С',dx:0,dy:-1}
];
export const CONTRACTS={
 hunt:{name:'Безопасный путь',description:'Проводник просит уничтожить пять врагов, чтобы другие путники могли пройти.',goal:5,unit:'врагов'},
 survey:{name:'Карта потерянных залов',description:'Проводник ищет безопасные маршруты. Исследуй не менее 40% карты.',goal:40,unit:'% карты'},
 relic:{name:'Тайна древнего сундука',description:'Элитный дозорный хранит ключ. Открой запечатанный тайник и выясни его тайну.',goal:1,unit:'тайник'},
 spoils:{name:'Запасы исчезнувшей экспедиции',description:'Открой четыре обычных сундука. Пропавшие путники оставили там припасы.',goal:4,unit:'сундука'},
 elite:{name:'Охотник за дозорным',description:'Победи элитного стража этажа. Древний ключ останется у тебя.',goal:1,unit:'страж'},
 lore:{name:'Голоса прошлого',description:'Исследуй две скрытые истории: осторожный или рискованный выбор засчитывается, даже если проверка не удалась.',goal:2,unit:'тайны'},
 seal:{name:'Сломанная печать',description:'Победи главного стража этажа. Сдай поручение у открывшейся лестницы.',goal:1,unit:'босс'}
};
export const GUIDES=[
 {name:'Арен, летописец',story:'Я остался у костра, чтобы записать имена тех, кому удалось выбраться. Помоги расчистить путь или найти утерянные сокровища.'},
 {name:'Мира, травница',story:'Споры поглощают старые тропы. Мне нужны сведения о пещерах, прежде чем я пойду за лечебными травами.'},
 {name:'Рон, хранитель печатей',story:'Тень дракона перекрыла старые проходы. Возьми поручение, чтобы подготовиться к решающему сражению.'},
 {name:'Ингвар, снежный проводник',story:'Ледяной великан не единственная угроза. Наши экспедиции теряются в морозных лабиринтах.'},
 {name:'Сол, оружейник',story:'В кузне остались древние артефакты. Я помогу тебе припасами, если вернёшься с результатом.'},
 {name:'Элира, страж разлома',story:'Вечность раскололась. Любое знание об этих залах поможет закрыть разлом.'}
];
const W=23,H=17,dirs=[[1,0],[-1,0],[0,1],[0,-1]],key=(x,y)=>x+','+y;
export const clamp=(n,min,max)=>Math.max(min,Math.min(max,n));
export function rng(seed){let n=seed>>>0;return ()=>{n=(n+0x6D2B79F5)|0;let t=Math.imul(n^n>>>15,1|n);t=t+Math.imul(t^t>>>7,61|t)^t;return ((t^t>>>14)>>>0)/4294967296}}
const pick=(r,items)=>items[Math.floor(r()*items.length)];
export function makeFloor(seed,depth,legacy=false) {
 const r=rng(seed+depth*104729), tiles=Array.from({length:H},()=>Array(W).fill(0));
 const stack=[[1,1]];tiles[1][1]=1;
 while(stack.length){let [x,y]=stack.at(-1),options=dirs.map(([a,b])=>[x+a*2,y+b*2]).filter(([a,b])=>a>0&&b>0&&a<W-1&&b<H-1&&!tiles[b][a]);
 if(!options.length){stack.pop();continue}let [a,b]=pick(r,options);tiles[(y+b)/2][(x+a)/2]=1;tiles[b][a]=1;stack.push([a,b]);}
 // Optional loops/rooms keep the maze navigable but reduce tedious dead ends.
 for(let i=0;i<38;i++){const x=2+Math.floor(r()*(W-4)),y=2+Math.floor(r()*(H-4));if(!tiles[y][x]&&((tiles[y-1][x]&&tiles[y+1][x])||(tiles[y][x-1]&&tiles[y][x+1])))tiles[y][x]=1}
 for(let i=0;i<4;i++){let x=2+Math.floor(r()*(W-5)),y=2+Math.floor(r()*(H-5));for(let a=x;a<x+3;a++)for(let b=y;b<y+3;b++)tiles[b][a]=1}
 const q=[[1,1]],d=new Map([[key(1,1),0]]);for(let i=0;i<q.length;i++){const [x,y]=q[i];for(let [a,b] of dirs){a+=x;b+=y;if(tiles[b]?.[a]&&!d.has(key(a,b))){d.set(key(a,b),d.get(key(x,y))+1);q.push([a,b])}}}
 const sorted=q.slice(1).sort((a,b)=>d.get(key(...a))-d.get(key(...b))), used=new Set();
 const entity=(kind,xy,props={})=>{used.add(key(...xy));return {id:kind+'-'+xy.join('-'),kind,x:xy[0],y:xy[1],...props}};
 const available=(lo,hi)=>{let options=sorted.slice(Math.floor(sorted.length*lo),Math.max(1,Math.floor(sorted.length*hi))).filter(xy=>!used.has(key(...xy)));if(!options.length)options=sorted.filter(xy=>!used.has(key(...xy)));return pick(r,options)};
 const floor=FLOORS[depth-1],boss=entity('boss',sorted.at(-1),{name:floor.boss,hp:65+depth*23,maxHp:65+depth*23,atk:10+depth*3,def:2+depth,turn:0,dead:false});
 const objects=[boss,entity('exit',available(.84,1)),entity('shop',available(.01,.10)),entity('altar',available(.10,.30))];
 for(let i=0;i<5;i++)objects.push(entity('chest',available(.11,.97),{opened:false}));
 const names=[['Скелет','Крысолов','Пещерная слизь'],['Грибной страж','Ядовитый паук','Троглодит'],['Обсидиановый рыцарь','Теневой бес','Огненный элементаль'],['Ледяной голем','Снежный волк','Призрак инея'],['Страж кузни','Пепельный зверь','Магмовая слизь'],['Рыцарь бездны','Разломный охотник','Эхо пустоты']][depth-1];
 for(let i=0;i<8+depth*2;i++){let k=i%3,hp=17+depth*7+k*4;objects.push(entity('enemy',available(.09,.94),{name:names[k],variant:k,hp,maxHp:hp,atk:5+depth*2+k,def:1+depth+k%2,turn:0,dead:false}));}
 if(!legacy){
  const eliteNames=['Рыцарь из склепа','Споровый исполин','Обсидиановый дозорный','Страж ледника','Пламенный кузнец','Страж вечности'];
  let hp=38+depth*12;
  objects.push(entity('enemy',available(.30,.73),{extra:true,elite:true,name:eliteNames[depth-1],variant:0,hp,maxHp:hp,atk:8+depth*3,def:3+depth,turn:0,dead:false}));
  objects.push(entity('shrine',available(.20,.75),{extra:true,opened:false}));
  objects.push(entity('cache',available(.62,.95),{extra:true,opened:false}));
  objects.push(entity('trap',available(.20,.85),{extra:true,opened:false}));
  objects.push(entity('trap',available(.30,.90),{extra:true,opened:false}));
 }
 return {depth,w:W,h:H,tiles,objects,seen:[]};
}
const unknownAccess=()=>({ok:false,reason:'Неизвестный предмет или навык.'});
function classLevelAccess(s,entry){
 if(entry.classes&&!entry.classes.includes(s.classId))return {ok:false,reason:'Класс: '+entry.classes.map(id=>CLASSES[id].name).join(', ')};
 if(s.level<(entry.minLevel||1))return {ok:false,reason:'Нужен уровень '+entry.minLevel};
 if(s.depth<(entry.minDepth||1))return {ok:false,reason:'Нужна глубина '+entry.minDepth};
 return {ok:true,reason:''};
}
export function itemAccess(s,id){if(typeof id!=='string'||!Object.hasOwn(ITEMS,id))return unknownAccess();const item=ITEMS[id],gate=classLevelAccess(s,item);if(!gate.ok)return gate;if(item.profession&&professionState(s,item.profession).rank<item.rank)return {ok:false,reason:PROFESSIONS[item.profession].name+': ранг «'+PROFESSIONS[item.profession].ranks[item.rank]+'»'};return gate}
export function recipeAccess(s,id){return typeof id==='string'&&RECIPES.some(r=>r.id===id)?itemAccess(s,id):unknownAccess()}
export function newMarketStock(s){return Object.keys(EXPANDED_ITEMS).filter(id=>!ITEMS[id].noBuy&&itemAccess(s,id).ok)}
export function sellPrice(id){
 if(typeof id!=='string'||!Object.hasOwn(ITEMS,id))return null;
 const it=ITEMS[id];return it.sellPrice??Math.max(1,Math.floor(it.price*.5));
}
export function hasPerk(s,id){return (s.perks||[]).includes(id)}
export function perkAccess(s,id){
 if(typeof id!=='string'||!Object.hasOwn(PERKS,id))return unknownAccess();
 const perk=PERKS[id],gate=classLevelAccess(s,perk);if(!gate.ok)return gate;
 if(perk.requires&&!hasPerk(s,perk.requires))return {ok:false,reason:'Нужен навык: '+PERKS[perk.requires].name};
 return {ok:true,reason:''};
}
export function learn(s,id){const p=typeof id==='string'&&Object.hasOwn(PERKS,id)?PERKS[id]:null;if(!p||s.combat||s.won||s.points<1||hasPerk(s,id)||!perkAccess(s,id).ok)return false;s.points--;s.perks.push(id);const t=stats(s);s.hp=Math.min(t.hp,s.hp+(p.hp||0));s.mp=Math.min(t.mp,s.mp+(p.mp||0));log(s,'Освоено: '+p.name+'.');if(id==='trapSense')detectNearbyTraps(s);return true}
export function gearEffects(s){
 const effects=Object.fromEntries(EFFECT_FIELDS.map(k=>[k,0]));
 for(const id of Object.values(s.equip))if(id&&Object.hasOwn(ITEMS,id))for(const k of EFFECT_FIELDS)effects[k]+=ITEMS[id].effects?.[k]||0;
 for(const id of s.perks||[])if(Object.hasOwn(PERKS,id))for(const k of EFFECT_FIELDS)effects[k]+=PERKS[id].effects?.[k]||0;
 for(const extra of [schoolEffects(s),storyEffects(s)])for(const [k,v] of Object.entries(extra))effects[k]+=v;
 effects.trapReduction=Math.min(50,effects.trapReduction);
 return effects;
}
export function skillCost(s){return Math.max(1,CLASSES[s.classId].cost-(s.talent==='wisdom'?1:0)-gearEffects(s).skillDiscount)}
export function signatureCost(s){return Math.max(1,SIGNATURES[s.classId].cost-(s.talent==='wisdom'?1:0)-gearEffects(s).specialDiscount)}
export function guardRecovery(s){const effects=gearEffects(s);return {mp:(hasPerk(s,'channel')?9:5)+effects.guardMp,hp:effects.guardHp}}

export function stats(s){const c=CLASSES[s.classId],r=RACES[s.race],t=TALENTS[s.talent];let bonus={hp:0,mp:0,atk:0,def:0};for(let id of [...Object.values(s.equip),...(s.perks||[])]){const item=ITEMS[id]||PERKS[id];if(item)for(let k of Object.keys(bonus))bonus[k]+=item[k]||0}for(let [slot,id] of Object.entries(s.equip)){let rank=s.enhancements?.[id]||0;if(slot==='weapon')bonus.atk+=rank*3;else if(slot==='armor')bonus.def+=rank*2;else if(slot==='charm'){bonus.hp+=rank*7;bonus.mp+=rank*4}}return {hp:c.hp+r.hp+t.hp+(s.level-1)*12+s.training.hp*10+bonus.hp,mp:c.mp+r.mp+t.mp+(s.level-1)*4+s.training.mp*6+bonus.mp,atk:c.atk+r.atk+t.atk+(s.level-1)*2+s.training.atk*2+bonus.atk,def:c.def+r.def+t.def+(s.level-1)+s.training.def+bonus.def}}
export const ABILITIES={str:'Сила',dex:'Ловкость',con:'Телосложение',int:'Разум',wis:'Воля',cha:'Обаяние'};
export const RULE_MODES={d20:{name:'Кубик d20',desc:'Проверки характеристик, промахи, критические удары и рискованные решения.'},classic:{name:'Классика',desc:'Привычный бой без бросков на попадание.'}};
const BASE_ABILITIES={warrior:[15,11,14,9,10,10],mage:[8,12,10,16,13,11],ranger:[11,16,11,9,14,10],cleric:[11,10,13,10,16,11]};
export const isD20=s=>s?.version===5&&!!s.d20;
export const mod=n=>Math.floor((n-10)/2);
export function abilities(s){const values=[...BASE_ABILITIES[s.classId]];let b={human:[0,0,0,0,0,1],elf:[0,2,0,0,0,0],dwarf:[0,0,2,0,0,0],orc:[2,0,0,0,0,0]}[s.race];let t={fury:0,shield:2,alchemy:3,wisdom:4}[s.talent];return Object.fromEntries(Object.keys(ABILITIES).map((k,i)=>[k,Math.min(20,values[i]+b[i]+(i===t?1:0)+(BACKGROUNDS[s.background]?.ability===k?1:0)+(s.d20?.abilityTraining?.[k]||0))]))}
export const mastery=s=>2+Math.min(4,Math.floor((s.level-1)/4));
export function rollCheck(r,bonus,dc,{advantage=false,disadvantage=false,attack=false,critAt=20}={}){const die=()=>clamp(1+Math.floor(r()*20),1,20),dice=advantage!==disadvantage?[die(),die()]:[die()],natural=disadvantage&&!advantage?Math.min(...dice):Math.max(...dice),total=natural+bonus,success=attack?(natural!==1&&(natural===20||total>=dc)):total>=dc;return {dice,natural,bonus,total,dc,success,critical:attack&&success&&natural>=critAt}}
export function hitChance(bonus,dc,advantage=false){let p=Array.from({length:20},(_,i)=>i+1).filter(d=>d!==1&&(d===20||d+bonus>=dc)).length/20;return Math.round(100*(advantage?1-(1-p)**2:p))}
function recordCheck(s,label,check){s.d20.rolls.push({label,...check});s.d20.rolls=s.d20.rolls.slice(-2);log(s,label+': '+check.dice.join('/')+(check.bonus>=0?' + ':' − ')+Math.abs(check.bonus)+' = '+check.total+' / '+check.dc+' — '+(check.critical?'критический успех':check.success?'успех':'неудача')+'.');return check}
function clearRolls(s){if(isD20(s))s.d20.rolls=[]}
function d20state(){return {abilityTraining:Object.fromEntries(Object.keys(ABILITIES).map(k=>[k,0])),focus:false,cacheTried:false,haggle:'unused',story:{},rolls:[]}}
export function enableD20(s){if(s.version!==4||s.combat||s.won||s.x!==1||s.y!==1)return false;s.version=5;s.d20=d20state();log(s,'Новый режим: броски d20. Прогресс героя сохранён.');return true}
export function trainAbility(s,k){if(!isD20(s)||!Object.hasOwn(ABILITIES,k)||s.points<1||s.combat||s.won||abilities(s)[k]>=20)return false;s.points--;s.d20.abilityTraining[k]++;log(s,ABILITIES[k]+': +1.');return true}
export function setStance(s,id){
 if(!s||s.won||!validStance(id)||stanceId(s)===id)return false;
 s.stance=id;log(s,'Боевая стойка: '+STANCES[id].name+'.');return true;
}
export function combatProfile(s,o,action='attack',selected=stanceId(s)){const stance=validStance(selected)?STANCES[selected]:STANCES.balanced,a=abilities(s),key={warrior:'str',mage:'int',ranger:'dex',cleric:'wis'}[s.classId],bonus=mod(a[key])+mastery(s)+Math.min(4,Math.floor(stats(s).atk/12))+stance.attackRoll,dc=clamp(10+Math.floor(o.def/2)+(o.kind==='boss'?2:o.elite?1:0)-(action==='special'?2:action==='skill'?1:0),8,18),armor=clamp(10+Math.floor(stats(s).def/3)+mod(a.dex)+stance.armor,9,19),enemyBonus=Math.min(8,2+Math.floor(o.atk/5)),advantage=!!s.d20?.focus;return {bonus,dc,armor,enemyBonus,advantage,hitChance:hitChance(bonus,dc,advantage),enemyChance:hitChance(enemyBonus,armor),critAt:Math.max(16,20-(s.classId==='ranger'?1:0)-(hasPerk(s,'precision')?2:0)-gearEffects(s).d20Crit)}}
export const trapDC=s=>Math.min(18,10+s.depth*2);
function trapDamage(s,half=false){let damage=Math.min(s.hp-1,Math.max(1,Math.floor((10+s.depth*3-Math.floor(stats(s).def/2))*(100-gearEffects(s).trapReduction)/100/(half?2:1))));s.hp-=damage;log(s,'Ловушка! Потеря '+damage+' HP.');}
export function attemptDisarm(s,r=Math.random){const o=ahead(s).object;if(!isD20(s)||s.combat||s.won||o?.kind!=='trap')return false;clearRolls(s);const v=recordCheck(s,'Обезвреживание',rollCheck(r,mod(abilities(s).dex)+mastery(s),trapDC(s)));o.opened=true;delete o.detected;if(!v.success)trapDamage(s);return true}
export function attemptCache(s,k,r=Math.random){const o=at(s);if(!isD20(s)||s.combat||s.won||o?.kind!=='cache'||s.d20.cacheTried||!['str','dex'].includes(k))return false;s.d20.cacheTried=true;clearRolls(s);const v=recordCheck(s,k==='str'?'Взлом силой':'Отмычка',rollCheck(r,mod(abilities(s)[k])+mastery(s),Math.min(19,14+s.depth)));if(v.success)openCache(s,o);return true}
export function haggle(s,r=Math.random){if(!isD20(s)||s.combat||s.won||at(s)?.kind!=='shop'||s.d20.haggle!=='unused')return false;clearRolls(s);s.d20.haggle=recordCheck(s,'Торг',rollCheck(r,mod(abilities(s).cha)+mastery(s),12+Math.floor(s.depth/2))).success?'won':'lost';return true}
export const buyPrice=(s,id)=>Math.ceil(ITEMS[id].price*(isD20(s)&&s.d20.haggle==='won'?.85:1));

export function createHero({name,race,classId,talent,rules="classic",background="wanderer",seed=Date.now()>>>0}){if(!Object.hasOwn(RACES,race)||!Object.hasOwn(CLASSES,classId)||!Object.hasOwn(TALENTS,talent)||!Object.hasOwn(BACKGROUNDS,background))throw Error('Неверный выбор героя');const s={version:4,heading:0,stance:'balanced',conditions:{},enemyEffects:{},storyPath:{},cityChronicles:{},runeTrials:{},contracts:{},enhancements:{},maxUpgrade:0,specialCooldown:0,perks:[],questClaimed:false,name:String(name||'Безымянный').trim().slice(0,24)||'Безымянный',race,classId,talent,background,atlas:[],secrets:{},town:{guild:null,stage:0},professions:initialProfessions(),cityProgress:{last:'harbor',stages:{iron:0,glade:0}},worldTravel:defaultWorldState(),seed:seed>>>0,level:1,xp:0,points:0,training:{hp:0,mp:0,atk:0,def:0},hp:1,mp:1,stamina:100,gold:38,depth:1,x:1,y:1,inventory:{potion:3,ether:2,herb:2,ore:1},equip:{weapon:null,armor:null,charm:null},floor:makeFloor(seed,1),combat:null,log:[],kills:0,chests:0,deaths:0,won:false};if(rules==='d20'){s.version=5;s.d20=d20state()}const bg=BACKGROUNDS[background];s.gold+=bg.gold||0;for(let [id,n] of Object.entries(bg.items||{}))give(s,id,n);let t=stats(s);s.hp=t.hp;s.mp=t.mp;s.heading=initialHeading(s);reveal(s);log(s,'Ты спустился в катакомбы. Найди торговца, алтарь и победи стража печати.');if(background!=='wanderer')log(s,bg.story);return s}
export function log(s,msg){s.log.unshift(String(msg));s.log=s.log.slice(0,35);}
export function reveal(s){const seen=new Set(s.floor.seen);for(let y=s.y-3;y<=s.y+3;y++)for(let x=s.x-3;x<=s.x+3;x++)if(x>=0&&y>=0&&x<s.floor.w&&y<s.floor.h&&Math.abs(x-s.x)+Math.abs(y-s.y)<=4)seen.add(key(x,y));s.floor.seen=[...seen];detectNearbyTraps(s)}
export const quantity=(s,id)=>s.inventory[id]||0;
function give(s,id,count=1){s.inventory[id]=clamp(quantity(s,id)+count,0,999)}
function take(s,id,n=1){if(quantity(s,id)<n)return false;const left=quantity(s,id)-n;if(left)s.inventory[id]=left;else delete s.inventory[id];return true}
// Physical objects remain authoritative for collision, damage, loot and monster movement.
// UI and navigation must use visibleAt or trapVisible, never reveal hidden trap location.
export function at(s,x=s.x,y=s.y){return s.floor.objects.find(o=>o.x===x&&o.y===y&&!(o.dead||o.opened))}
export const TRAP_SEARCH_STAMINA=8,TRAP_SENSE_RADIUS=5;
function sensedTrap(s,o){return hasPerk(s,'trapSense')&&Math.abs(o.x-s.x)+Math.abs(o.y-s.y)<=TRAP_SENSE_RADIUS&&clearSight(s.floor.tiles,s,o)}
export function trapVisible(s,o){return o?.kind==='trap'&&!o.opened&&(o.detected===true||sensedTrap(s,o))}
export function visibleAt(s,x=s.x,y=s.y){const o=at(s,x,y);return o?.kind==='trap'&&!trapVisible(s,o)?undefined:o}
function detectNearbyTraps(s){if(!hasPerk(s,'trapSense'))return;for(const o of s.floor.objects)if(o.kind==='trap'&&!o.opened&&sensedTrap(s,o))o.detected=true}

export function currentEnemy(s){return s.floor.objects.find(o=>o.id===s.combat&&!o.dead)||null}
export function advancePatrols(s){
 if(!s||s.won||s.combat)return {moving:[],engage:null};
 const f=s.floor,tick=(f.patrolTick??0),result=planPatrol(f,s,secretLocations(s),s.seed,tick);
 // Store only mutable positions/alerts and a bounded tick; generation and quest/secret locations remain immutable.
 f.patrolTick=(tick+1)%PATROL_TICK_MAX;
 for(const a of result.updates){const e=f.objects.find(o=>o.id===a.id);if(e&&!e.dead)e.patrolAlert=a.alert}
 for(const id of result.alerts){const e=f.objects.find(o=>o.id===id);if(e)log(s,e.name+(temperament(e)==='territorial'?' насторожился: ты вошёл в его территорию!':' заметил героя и готовится преследовать!'))}
 for(const m of result.moving){const e=f.objects.find(o=>o.id===m.id);if(e&&!e.dead){e.x=m.x;e.y=m.y}}
 if(result.engage){const e=f.objects.find(o=>o.id===result.engage);const h=HEADINGS.findIndex(h=>s.x+h.dx===e.x&&s.y+h.dy===e.y);if(h>=0){clearRolls(s);s.conditions={};s.enemyEffects={};s.combat=e.id;s.heading=h;log(s,e.name+' заметил героя и атакует!')}}
 return result;
}

export const xpNeed=s=>35+s.level*20;
function award(s,xp){s.xp+=xp;while(s.xp>=xpNeed(s)&&s.level<50){s.xp-=xpNeed(s);s.level++;s.points++;let t=stats(s);s.hp=t.hp;s.mp=t.mp;log(s,'Новый уровень '+s.level+'! Здоровье и мана восстановлены, +1 очко характеристик.');}}
export function train(s,which){if(!Object.hasOwn(s.training,which)||s.points<1||s.combat)return false;s.training[which]++;s.points--;let t=stats(s);if(which==='hp')s.hp=Math.min(t.hp,s.hp+10);if(which==='mp')s.mp=Math.min(t.mp,s.mp+6);log(s,'Характеристика улучшена.');return true}
export function initialHeading(s){const o=currentEnemy(s);if(o){let i=HEADINGS.findIndex(h=>s.x+h.dx===o.x&&s.y+h.dy===o.y);if(i>=0)return i}let i=HEADINGS.findIndex(h=>s.floor.tiles[s.y+h.dy]?.[s.x+h.dx]);return i<0?0:i}
export function face(s,heading){if(s.combat||s.won||!Number.isInteger(heading)||heading<0||heading>3)return false;s.heading=heading;return true}
export function turn(s,amount){if(amount!==1&&amount!==-1)return false;return face(s,(s.heading+amount+4)%4)}
export function relativeStep(s,relative){if(![0,1,2,3].includes(relative))return false;let h=HEADINGS[(s.heading+relative)%4];return move(s,h.dx,h.dy)}
export function ahead(s){const h=HEADINGS[s.heading]||HEADINGS[0],x=s.x+h.dx,y=s.y+h.dy;return {x,y,walkable:!!s.floor.tiles[y]?.[x],object:visibleAt(s,x,y)}}
// A deliberate, local search. No free global revealing, no random reroll or damage.
function checkPassage(s,a){
 if(!hasPerk(s,'trapSense')){
  if(s.stamina<TRAP_SEARCH_STAMINA){log(s,'Для осторожного осмотра нужно '+TRAP_SEARCH_STAMINA+' выносливости.');return 'tired'}
  s.stamina-=TRAP_SEARCH_STAMINA;
 }
 const hidden=at(s,a.x,a.y);
 if(hidden?.kind==='trap'){hidden.detected=true;log(s,'Ловушка обнаружена при осмотре! Можно обезвредить её за 4 MP или отступить.');return 'trap'}
 log(s,'Проход проверен: ловушек нет.');return 'clear'
}
export function inspectAhead(s){if(s.combat||s.won)return false;let a=ahead(s),o=a.object,secret=secretAt(s,a.x,a.y);if(secret){log(s,secret.name+': '+secretLore(s,secret.id));return true}if(!a.walkable)log(s,'Перед тобой стена. Повернись или пройди боком.');else if(o?.kind==='boss'||o?.kind==='enemy')log(s,o.name+' · '+temperamentLabel(o)+': '+o.hp+'/'+o.maxHp+' HP, атака '+o.atk+', защита '+o.def+(o.patrolAlert>0?' · насторожен.':'.'));else if(o?.kind==='trap')log(s,'Ловушка. Можно обезвредить её за 4 MP или рискнуть пройти.');else if(o?.kind==='cache')log(s,'Запечатанный тайник. Для открытия нужен ключ элиты.');else if(o?.kind==='exit')log(s,'Лестница. Босс должен быть побеждён.');else if(o?.kind==='chest')log(s,'Сундук с золотом и материалами.');else if(o?.kind==='shop')log(s,'Впереди торговец. Подойди, чтобы торговать.');else if(o?.kind==='altar')log(s,'Алтарь для создания и усиления вещей.');else if(o?.kind==='shrine')log(s,'Святилище жизни: одноразовое полное восстановление.');else {checkPassage(s,a);return true}return true}
export function carefulStep(s){
 if(s.combat||s.won)return false;
 const a=ahead(s);
 if(!a.walkable){log(s,'Перед тобой стена.');return true}
 if(a.object?.kind==='trap'){log(s,'Ловушка впереди. Обезвредь её или отступи.');return true}
 if(a.object||secretAt(s,a.x,a.y)){log(s,'Перед тобой объект. Осмотри его или взаимодействуй.');return true}
 if(checkPassage(s,a)!=='clear')return true;
 return move(s,a.x-s.x,a.y-s.y)
}
export function disarmAhead(s){let o=ahead(s).object;if(s.combat||s.won||s.mp<4||o?.kind!=='trap')return false;o.opened=true;delete o.detected;s.mp-=4;log(s,'Ловушка обезврежена руной. Потрачено 4 MP.');return true}
export function move(s,dx,dy,r=Math.random){if(s.combat||s.won||!dirs.some(([x,y])=>x===dx&&y===dy))return false;let x=s.x+dx,y=s.y+dy;if(!s.floor.tiles[y]?.[x])return false;clearRolls(s);let o=at(s,x,y);if(o&&(o.kind==='enemy'||o.kind==='boss')){s.conditions={};s.enemyEffects={};s.combat=o.id;s.heading=HEADINGS.findIndex(h=>h.dx===dx&&h.dy===dy);o.patrolAlert=0;log(s,o.name+(temperament(o)==='calm'?' защищается от вторжения!':' преграждает путь!'));return true}
 s.x=x;s.y=y;reveal(s);
 if(o?.kind==='chest'){o.opened=true;s.chests++;s.gold+=12+s.depth*5;give(s,'herb',2);give(s,'ore',2);if(s.chests%2===0)give(s,'potion');if(s.depth>1)give(s,'essence');log(s,'Сундук: золото, руда и травы.');}
 if(o?.kind==='trap'){o.opened=true;delete o.detected;const safe=isD20(s)&&recordCheck(s,'Стойкость',rollCheck(r,mod(abilities(s).con)+mastery(s),trapDC(s))).success;trapDamage(s,safe);}
 if(o?.kind==='shrine')log(s,'Святилище: здесь можно один раз восстановить силы.');
 if(o?.kind==='cache')log(s,'Древний тайник закрыт. Нужен ключ от элитного врага.');
 if(o?.kind==='shop')log(s,'Торговец готов обменять товары.');if(o?.kind==='altar')log(s,'Алтарь ремесла пробуждается.');if(o?.kind==='exit')log(s,s.floor.objects.some(o=>o.kind==='boss'&&!o.dead)?'Печать заперта: победи босса.':'Путь в следующие глубины открыт.');return true}
export function interact(s,kind){let o=at(s);if(s.combat||s.won||!o||o.kind!==kind)return false;
 if(kind==='shrine'){o.opened=true;const t=stats(s);s.hp=t.hp;s.mp=t.mp;log(s,'Святилище исцелило героя и угасло.');return true}
 if(kind==='cache'&&take(s,'key')){openCache(s,o);return true}return false}
function openCache(s,o){o.opened=true;s.chests++;give(s,'crystal',2);give(s,'greater',1);s.gold+=30+s.depth*10;if(s.depth>=4)give(s,'sunsteel',2);log(s,'Тайник открыт: осколки печати, большое зелье и золото'+(s.depth>=4?', солнечная сталь.':'.'));}
export function questProgress(s){return {kills:s.floor.objects.filter(o=>['enemy','boss'].includes(o.kind)&&o.dead).length,chests:s.floor.objects.filter(o=>['chest','cache'].includes(o.kind)&&o.opened).length,claimed:s.questClaimed}}
export function claimQuest(s){const q=questProgress(s);if(s.combat||s.questClaimed||q.kills<5||q.chests<3)return false;s.questClaimed=true;s.gold+=35+s.depth*15;give(s,'crystal');if(s.depth===1)give(s,'moonring');else give(s,'greater',2);if(s.depth>=4)give(s,'sunsteel');award(s,25+s.depth*10);log(s,'Задание исследователя выполнено. Получена награда!');return true}
export function rest(s){if(s.combat||s.x!==1||s.y!==1||s.won)return false;const trial=s.runeTrials?.[s.depth];if(trial&&!trial.solved)trial.mistakes=0;const t=stats(s);s.hp=t.hp;s.mp=t.mp;s.stamina=100;s.specialCooldown=0;log(s,'У костра здоровье, мана и выносливость восстановлены.');return true}
export function enemyIntent(o){return encounterIntent(o)}
export function bestiary(depth){
 if(!Number.isInteger(depth)||depth<1||depth>FLOORS.length)return [];
 const objects=makeFloor(42,depth).objects.filter(o=>o.kind==='boss'||o.kind==='enemy');
 const unique=new Map();for(const o of objects)if(!unique.has(o.name))unique.set(o.name,{
  name:o.name,kind:o.kind,variant:o.variant,elite:!!o.elite,temperament:temperamentLabel(o),profile:monsterProfile(o),affinity:affinityFor(o)
 });
 return [...unique.values()].sort((a,b)=>Number(a.kind==='boss')-Number(b.kind==='boss')||Number(a.elite)-Number(b.elite)||a.variant-b.variant);
}
function heroBaseDamage(s,o,action,roll,selected=stanceId(s),intent=enemyIntent(o)){
 const t=stats(s),effects=gearEffects(s),stance=validStance(selected)?STANCES[selected]:STANCES.balanced;
 let damage=Math.max(2,t.atk+roll-o.def);
 if(action==='skill')damage=Math.max(4,Math.round(t.atk*1.65)+(s.classId==='mage'?6:0)-Math.floor(o.def/2));
 if(action==='special'){
  if(s.classId==='warrior')damage=Math.max(4,Math.round(t.atk*1.95)-Math.floor(o.def/2));
  else if(s.classId==='mage')damage=Math.round(t.atk*2.35)+4;
  else if(s.classId==='ranger')damage=Math.max(4,Math.round(t.atk*1.7)-Math.floor(o.def/2));
  else damage=Math.max(4,Math.round(t.atk*1.35)-Math.floor(o.def/2));
 }
 if(action==='skill'){if(hasPerk(s,'rune'))damage=Math.round(damage*1.3);damage=Math.round(damage*(100+effects.skillDamage)/100)}
 if(action==='attack')damage=Math.round(damage*(100+effects.basicDamage)/100);
 return Math.max(1,Math.round(damage*stance.damage/100*conditionOutgoing(s)/100*intent.damageTaken/100*attackSchool(s,o,action).multiplier/100*enemyDamageTaken(s)/100));
}
function enemyBaseDamage(s,o,roll,power,selected=stanceId(s),critical=false,guard=false){
 const stance=validStance(selected)?STANCES[selected]:STANCES.balanced;
 let hit=Math.max(1,Math.round((o.atk+roll)*power-stats(s).def));
 if(critical)hit=Math.round(hit*1.5);
 hit=Math.max(1,Math.round(hit*stance.incoming/100*conditionIncoming(s)/100*enemyDamageDealt(s)/100));
 if(guard)hit=Math.max(1,Math.floor(hit/(hasPerk(s,'bastion')?5:3)));
 return hit;
}
function classicCritChance(s,selected=stanceId(s)){
 const stance=validStance(selected)?STANCES[selected]:STANCES.balanced;
 return Math.min(.5,(s.classId==='ranger'?.24:.12)+(hasPerk(s,'precision')?.12:0)+(gearEffects(s).classicCrit+stance.crit)/100);
}
/** Pure preview: range on a normal hit, before critical, miss, remaining HP
 * and special counters. No dice are rolled by opening the tactics screen. */
export function tacticalForecast(s,o,selected=stanceId(s)){
 if(!s||!o||!validStance(selected))return null;
 const range=(fn,max)=>[fn(0),fn(max)],intent=enemyIntent(o),d20=isD20(s);
 return {intent,attack:range(n=>heroBaseDamage(s,o,'attack',n,selected),4),
  skill:heroBaseDamage(s,o,'skill',0,selected),
  special:heroBaseDamage(s,o,'special',0,selected),
  incoming:range(n=>enemyBaseDamage(s,o,n,intent.power,selected),3),
  guarded:range(n=>enemyBaseDamage(s,o,n,intent.power,selected,false,true),3),
  attackChance:d20?combatProfile(s,o,'attack',selected).hitChance:100,
  enemyChance:d20?combatProfile(s,o,'attack',selected).enemyChance:100,
  schools:Object.fromEntries(['attack','skill','special'].map(action=>[action,attackSchool(s,o,action)])),enemyEffects:activeEnemyEffects(s),enemyTick:enemyEffectTick(s,o),
  classicCrit:d20?null:Math.round(classicCritChance(s,selected)*100),conditions:activeConditions(s),conditionTick:conditionTickAmount(s,stats(s).hp)};
}
function enemyHit(s,o,guard=false,r=Math.random,disadvantage=false,events=null,round=null){const intent=round?.intent||enemyIntent(o);o.turn++;const power=intent.power;let check=null;if(isD20(s)){let p=combatProfile(s,o);check=recordCheck(s,o.name,rollCheck(r,p.enemyBonus,p.armor,{attack:true,disadvantage}));if(!check.success){events?.push({side:'enemy',damage:0,power,critical:false});return}}let hit=enemyBaseDamage(s,o,Math.floor(r()*4),power,stanceId(s),!!check?.critical,guard);events?.push({side:'enemy',damage:Math.min(s.hp,hit),power,critical:!!check?.critical});s.hp=Math.max(0,s.hp-hit);log(s,(power>1?intent.name+'! ':o.name+': ')+'−'+hit+' HP.');
 if(s.hp>0&&intent.effect&&Object.hasOwn(CONDITIONS,intent.effect)){
  if(guard||disadvantage)log(s,'Защитный приём предотвратил состояние: '+CONDITIONS[intent.effect].name+'.');
  else {s.conditions??={};s.conditions[intent.effect]=CONDITIONS[intent.effect].turns;round?.applied.add(intent.effect);log(s,CONDITIONS[intent.effect].name+' · '+CONDITIONS[intent.effect].turns+' хода.');}
 }

 if(!s.hp){if(isD20(s))s.d20.focus=false;s.deaths++;const loss=Math.floor(s.gold*.2);s.gold-=loss;s.x=1;s.y=1;s.combat=null;s.heading=initialHeading(s);s.specialCooldown=0;o.hp=o.maxHp;o.turn=0;let t=stats(s);s.hp=t.hp;s.mp=t.mp;s.stamina=100;reveal(s);log(s,'Ты очнулся у костра. Потеря '+loss+' золота; вещи и прогресс сохранены.');}}
export function fight(s,action,r=Math.random,events=null){
 const enemy=currentEnemy(s);if(!enemy||s.won)return false;
 const round={intent:enemyIntent(enemy),before:activeConditions(s),enemyBefore:activeEnemyEffects(s),pending:null,applied:new Set(),removed:new Set()};
 if(!fightTurn(s,action,r,events,round))return false;
 if(!s.combat){s.conditions={};s.enemyEffects={};return true}
 const amount=conditionTickAmount(s,stats(s).hp,round.before,round.removed);
 if(amount){s.hp-=amount;log(s,'Состояния: −'+amount+' HP.')}
 for(const old of round.before){if(round.applied.has(old.id)||!s.conditions?.[old.id])continue;
  const left=s.conditions[old.id]-1;if(left>0)s.conditions[old.id]=left;else {delete s.conditions[old.id];log(s,CONDITIONS[old.id].name+' прошло.')}
 }
 // Effects from prior turns tick/expire only after a valid turn, and the
 // newly applied effect takes hold AFTER this turn's counterattack.
 const enemyTick=enemyEffectTick(s,enemy,round.enemyBefore);
 if(enemyTick){enemy.hp-=enemyTick;log(s,'Состояния врага: −'+enemyTick+' HP.')}
 s.enemyEffects??={};
 for(const old of round.enemyBefore){const left=old.left-1;if(left>0)s.enemyEffects[old.id]=left;else {delete s.enemyEffects[old.id];if(round.pending!==old.id)log(s,ENEMY_EFFECTS[old.id].name+' врага прошло.')}}
 if(round.pending){s.enemyEffects[round.pending]=ENEMY_EFFECTS[round.pending].turns;log(s,enemy.name+': '+ENEMY_EFFECTS[round.pending].name+' · 2 хода.')}
 return true;
}
function fightTurn(s,action,r,events,round){let o=currentEnemy(s);if(!o||s.won)return false;let t=stats(s),c=CLASSES[s.classId],sig=SIGNATURES[s.classId],cost=skillCost(s),effects=gearEffects(s);
 if(action==='retreat'){clearRolls(s);if(isD20(s))s.d20.focus=false;s.combat=null;o.turn=0;o.patrolAlert=0;log(s,'Ты отступил. Раны врага сохранились.');return true}
 if(typeof action==='string'&&Object.hasOwn(ITEMS,action)&&ITEMS[action].type==='consumable'){if(!use(s,action))return false;for(const id of ITEMS[action].cleanse||[])round.removed.add(id);clearRolls(s);s.specialCooldown=Math.max(0,s.specialCooldown-1);enemyHit(s,o,!!ITEMS[action].guard,r,false,events,round);return true}
 if(action==='focus'){if(!isD20(s)||s.d20.focus)return false;clearRolls(s);s.d20.focus=true;s.specialCooldown=Math.max(0,s.specialCooldown-1);log(s,'Ты выждал момент: следующий удар с преимуществом.');enemyHit(s,o,false,r,false,events,round);return true}
 if(action==='dodge'){if(!isD20(s)||s.mp<3)return false;clearRolls(s);s.mp-=3;s.specialCooldown=Math.max(0,s.specialCooldown-1);log(s,'Уклонение: враг бросает два кубика и берёт худший. Потрачено 3 MP.');enemyHit(s,o,false,r,true,events,round);return true}
 if(action==='feint'){if(!isD20(s)||s.d20.focus||s.mp<3)return false;clearRolls(s);s.mp-=3;s.specialCooldown=Math.max(0,s.specialCooldown-1);const check=recordCheck(s,'Обманный манёвр',rollCheck(r,mod(abilities(s).cha)+mastery(s),combatProfile(s,o).dc));s.d20.focus=check.success;log(s,check.success?'Враг раскрылся: преимущество и ослабленный ответ.':'Враг разгадал манёвр.');enemyHit(s,o,check.success,r,false,events,round);return true}
 if(action==='guard'){clearRolls(s);s.specialCooldown=Math.max(0,s.specialCooldown-1);const restored=guardRecovery(s);s.mp=Math.min(t.mp,s.mp+restored.mp);s.hp=Math.min(t.hp,s.hp+restored.hp);log(s,'Защита: +'+restored.mp+' маны'+(restored.hp?', до '+restored.hp+' HP':'')+', входящий урон снижен.');enemyHit(s,o,true,r,false,events,round);return true}
 if(!['attack','skill','special'].includes(action))return false;if(action==='skill'&&s.mp<cost)return false;
 const specialCost=signatureCost(s);if(action==='special'&&(s.level<3||s.specialCooldown>0||s.mp<specialCost))return false;
 clearRolls(s);let check=null;if(isD20(s)){const p=combatProfile(s,o,action);check=recordCheck(s,action==='special'?sig.name:action==='skill'?c.skill:'Атака',rollCheck(r,p.bonus,p.dc,{attack:true,advantage:p.advantage,critAt:p.critAt}));s.d20.focus=false}
 if(action==='special'){s.mp-=specialCost;s.specialCooldown=3}else s.specialCooldown=Math.max(0,s.specialCooldown-1);
 let damage=heroBaseDamage(s,o,action,Math.floor(r()*5),stanceId(s),round.intent);
 if(action==='skill'){s.mp-=cost;if(s.classId==='cleric'){const heal=12+effects.skillHeal;s.hp=Math.min(t.hp,s.hp+heal);log(s,'Свет восстановил до '+heal+' HP.')}}
 if(action==='special'&&s.classId==='cleric'){const heal=28+effects.specialHeal;s.hp=Math.min(t.hp,s.hp+heal);log(s,'Круг света восстановил до '+heal+' HP.')}
 const critical=check?check.critical:r()<classicCritChance(s);if(critical){damage=Math.round(damage*1.6);log(s,'Критический удар!')}
 if(check&&!check.success)damage=0;const school=attackSchool(s,o,action);
 if(damage){if(school.multiplier!==100)log(s,school.multiplier>100?'Слабость врага: '+DAMAGE_TYPES[school.type].name+' (+25%).':'Сопротивление врага: '+DAMAGE_TYPES[school.type].name+' (−20%).');
  if(school.effect){if(school.immune)log(s,'Иммунитет: '+ENEMY_EFFECTS[school.effect].name+'.');else round.pending=school.effect}}
 events?.push({side:'hero',damage:Math.min(o.hp,damage),critical:!!critical,killed:damage>=o.hp});o.hp=Math.max(0,o.hp-damage);if(damage&&ITEMS[s.equip.weapon]?.leech)s.hp=Math.min(t.hp,s.hp+ITEMS[s.equip.weapon].leech);log(s,(action==='special'?sig.name:action==='skill'?c.skill:'Атака')+': '+damage+' урона.');
 if(!o.hp){o.dead=true;s.combat=null;s.kills++;let boss=o.kind==='boss';s.gold+=boss?55+s.depth*20:8+s.depth*3;give(s,'ore',boss?3:1);give(s,'essence',boss?3:1);if(r()<.6)give(s,'herb');if(r()<.22)give(s,'potion');if(o.elite){give(s,'key');give(s,'crystal');if(s.depth>=4)give(s,'frostcore',2);s.gold+=25;log(s,'Элитный дозорный повержен: древний ключ и осколок!')}
 if(boss){const reward=['bloodfang','sporeshell','dragonheart','glacial','solar','voidstar'][s.depth-1];give(s,reward);if(s.depth>=4){give(s,'frostcore',2);give(s,'sunsteel',1)}log(s,'Редкая добыча: '+ITEMS[reward].name+'.')}
 const recoveryHp=(hasPerk(s,'reaper')?10:0)+effects.victoryHp;
 if(recoveryHp)s.hp=Math.min(t.hp,s.hp+recoveryHp);if(effects.victoryMp)s.mp=Math.min(t.mp,s.mp+effects.victoryMp);
 award(s,boss?75+s.depth*25:o.elite?45+s.depth*5:19+s.depth*3);log(s,boss?'Печать разрушена! Найди лестницу.':o.name+' побеждён. Получена добыча.');return true}
 if(action==='special'&&s.classId==='ranger'){o.turn++;log(s,'Теневой шаг: ответный удар уклонён.')}else enemyHit(s,o,action==='special'&&['warrior','cleric'].includes(s.classId),r,false,events,round);return true}
export function canUse(s,id){
 if(typeof id!=='string'||!Object.hasOwn(ITEMS,id)||s.won||!itemAccess(s,id).ok||quantity(s,id)<1)return false;
 const it=ITEMS[id],t=stats(s);if(it.type!=='consumable')return false;
 if(it.cleanse)return !!s.combat&&it.cleanse.some(id=>s.conditions?.[id]>0);
 if(it.combatOnly)return !!s.combat&&!!it.guard;
 return !!(it.healHp&&s.hp<t.hp||it.healMp&&s.mp<t.mp);
}
export function use(s,id){
 if(!canUse(s,id))return false;const it=ITEMS[id],t=stats(s),effects=gearEffects(s);
 if(!take(s,id))return false;
 if(it.cleanse){const removed=it.cleanse.filter(id=>s.conditions?.[id]);for(const id of removed)delete s.conditions[id];log(s,it.name+': снято '+removed.map(id=>CONDITIONS[id].name).join(', ')+'.');return true}
 if(it.guard){log(s,'Защитный эликсир смягчит удар.');return true}
 const hp=it.healHp?it.healHp+(it.alchemy&&s.talent==='alchemy'?12:0)+effects.potionHp:0;
 const mp=it.healMp?it.healMp+effects.potionMp:0;
 const oldHp=s.hp,oldMp=s.mp;
 s.hp=Math.min(t.hp,s.hp+hp);s.mp=Math.min(t.mp,s.mp+mp);
 log(s,it.name+': восстановлено '+(s.hp-oldHp)+' HP и '+(s.mp-oldMp)+' MP.');return true
}
export function equip(s,id){const it=typeof id==='string'&&Object.hasOwn(ITEMS,id)?ITEMS[id]:null;if(s.combat||s.won||!it||!['weapon','armor','charm'].includes(it.type)||quantity(s,id)<1||!itemAccess(s,id).ok)return false;s.equip[it.type]=s.equip[it.type]===id?null:id;let t=stats(s);s.hp=Math.min(s.hp,t.hp);s.mp=Math.min(s.mp,t.mp);log(s,s.equip[it.type]?it.name+' экипирован.':'Предмет снят.');return true}
export function buy(s,id){if(s.combat||s.won||at(s)?.kind!=='shop'||!itemAccess(s,id).ok||ITEMS[id].noBuy||s.gold<buyPrice(s,id)||quantity(s,id)>=999)return false;s.gold-=buyPrice(s,id);give(s,id);log(s,'Куплено: '+ITEMS[id].name);return true}
export function sell(s,id){if(s.combat||s.won||at(s)?.kind!=='shop'||typeof id!=='string'||!Object.hasOwn(ITEMS,id)||ITEMS[id].noSell||quantity(s,id)<=0||Object.values(s.equip).includes(id)&&quantity(s,id)===1||s.gold+sellPrice(id)>1000000)return false;take(s,id);if(!quantity(s,id)&&s.enhancements)delete s.enhancements[id];s.gold+=sellPrice(id);log(s,'Продано: '+ITEMS[id].name);return true}
export function craft(s,id){let recipe=RECIPES.find(x=>x.id===id);if(!recipe||s.combat||s.won||at(s)?.kind!=='altar'||!recipeAccess(s,id).ok||quantity(s,id)+recipe.count>999||Object.entries(recipe.need).some(([id,n])=>quantity(s,id)<n))return false;for(let [id,n] of Object.entries(recipe.need))take(s,id,n);give(s,id,recipe.count);log(s,'Создано: '+ITEMS[id].name+' ×'+recipe.count);return true}
export function upgradeCost(s,id){const it=Object.hasOwn(ITEMS,id)?ITEMS[id]:null,rank=s.enhancements?.[id]||0;if(!it||!['weapon','armor','charm'].includes(it.type)||rank>=3||!quantity(s,id))return null;return {rank:rank+1,gold:25*(rank+1),need:{ore:2+rank,...(rank?{crystal:rank}:{})}}}
export function upgrade(s,id){let cost=upgradeCost(s,id);if(!cost||s.combat||s.won||at(s)?.kind!=='altar'||!Object.values(s.equip).includes(id)||s.gold<cost.gold||Object.entries(cost.need).some(([k,n])=>quantity(s,k)<n))return false;s.gold-=cost.gold;for(let [k,n] of Object.entries(cost.need))take(s,k,n);s.enhancements[id]=cost.rank;s.maxUpgrade=Math.max(s.maxUpgrade||0,cost.rank);log(s,'Усилено: '+ITEMS[id].name+' +'+cost.rank+'.');return true}
export function contractProgress(s,id){const c=Object.hasOwn(CONTRACTS,id)?CONTRACTS[id]:null;if(!c)return null;const count=fn=>s.floor.objects.filter(fn).length;let value=0;
 if(id==='hunt')value=count(o=>['enemy','boss'].includes(o.kind)&&o.dead);
 else if(id==='survey')value=Math.floor(new Set(s.floor.seen).size/(s.floor.w*s.floor.h)*100);
 else if(id==='relic')value=count(o=>o.kind==='cache'&&o.opened);
 else if(id==='spoils')value=count(o=>o.kind==='chest'&&o.opened);
 else if(id==='elite')value=count(o=>o.elite&&o.dead);
 else if(id==='lore')value=Object.keys(s.secrets||{}).filter(k=>k.startsWith(s.depth+':')).length;
 else if(id==='seal')value=count(o=>o.kind==='boss'&&o.dead);return {value:Math.min(c.goal,value),goal:c.goal,ready:value>=c.goal}}
export function canMeetGuide(s){return !s.combat&&(s.x===1&&s.y===1&&!s.won||at(s)?.kind==='exit'&&!s.floor.objects.some(o=>o.kind==='boss'&&!o.dead))}
export const GUIDE_DIALOGUES={
 aid:{name:'Поделиться припасами',speech:'Возьми часть моего запаса. Дальше тебе пригодится больше, чем мне.',desc:'Без броска: отдай 5 золота, получи 1 большое зелье.',ability:null},
 charm:{name:'Убедить проводника',speech:'Если мы помогаем друг другу, у нас больше шансов выбраться.',desc:'Обаяние: при успехе получишь 2 зелья, при провале — ничего.',ability:'cha'},
 study:{name:'Расспросить о знаках',speech:'Какие символы оставляли прежние путники? Где найти алтарь?',desc:'Разум: при успехе откроется участок карты вокруг алтаря.',ability:'int'},
 instinct:{name:'Попросить совет о ловушках',speech:'Как понять, что под ногами древняя ловушка?',desc:'Воля: при успехе запасной защитный эликсир и руда.',ability:'wis'}
};
export function guideDC(s){return Math.min(16,11+Math.floor(s.depth/2))}
export function guideDialogue(s,id,r=Math.random){const d=Object.hasOwn(GUIDE_DIALOGUES,id)?GUIDE_DIALOGUES[id]:null;if(!d||!isD20(s)||!canMeetGuide(s)||s.won||s.d20.story?.[s.depth]||id==='aid'&&s.gold<5)return false;
 clearRolls(s);s.d20.story??={};let success=true;if(d.ability)success=recordCheck(s,d.name,rollCheck(r,mod(abilities(s)[d.ability])+mastery(s),guideDC(s))).success;
 s.d20.story[s.depth]={id,success};
 if(!success){log(s,'Проводник выслушал тебя, но ничем не смог помочь.');return true}
 if(id==='aid'){s.gold-=5;give(s,'greater');log(s,'Вы обменялись припасами у костра.')}
 if(id==='charm'){give(s,'potion',2);log(s,'Проводник разделил запас лечебных зелий.')}
 if(id==='study'){const altar=s.floor.objects.find(o=>o.kind==='altar');if(altar){const seen=new Set(s.floor.seen);for(let y=altar.y-2;y<=altar.y+2;y++)for(let x=altar.x-2;x<=altar.x+2;x++)if(x>=0&&y>=0&&x<s.floor.w&&y<s.floor.h)seen.add(key(x,y));s.floor.seen=[...seen]}log(s,'Проводник отметил алтарь на карте.')}
 if(id==='instinct'){give(s,'ward');give(s,'ore');log(s,'Проводник поделился эликсиром стойкости и рудой.')}
 return true}
export function acceptContract(s,id){if(!canMeetGuide(s)||s.won||!Object.hasOwn(CONTRACTS,id)||s.contracts[s.depth])return false;s.contracts[s.depth]={id,claimed:false,reward:null};log(s,'Принято поручение: '+CONTRACTS[id].name+'.');return true}
/** An unfinished contract can be exchanged at a meeting point; actual
 * exploration and combat progress are not rolled back. Claimed rewards
 * remain permanent and cannot be exchanged. */
export function abandonContract(s){
 const q=s?.contracts?.[s.depth];
 if(!q||q.claimed||s.won||!canMeetGuide(s))return false;
 delete s.contracts[s.depth];log(s,'Поручение возвращено проводнику без награды.');return true;
}
export function contractReward(s,id){
 if(id==='gold')return {title:'Кошель проводника',gold:55+s.depth*15,items:{crystal:1},xp:30+s.depth*10};
 if(id==='supplies')return {title:'Припасы',gold:0,items:{greater:2,ether:2,ore:3,...(s.depth>=4?{sunsteel:1}:{})},xp:30+s.depth*10};
 if(id==='craft')return {title:'Материалы мастера',gold:0,items:{ore:4,herb:3,essence:3,...(s.depth>=4?{frostcore:1,sunsteel:1}:{crystal:1})},xp:30+s.depth*10};
 return null;
}
export function contractRewardReady(s,id){
 const reward=contractReward(s,id);
 return !!reward&&s.gold+reward.gold<=1000000&&Object.entries(reward.items).every(([k,n])=>quantity(s,k)+n<=999);
}
export function claimContract(s,reward){
 const q=s.contracts[s.depth],pack=contractReward(s,reward);
 if(!canMeetGuide(s)||!q||q.claimed||!pack||!contractProgress(s,q.id)?.ready||!contractRewardReady(s,reward))return false;
 q.claimed=true;q.reward=reward;s.gold+=pack.gold;for(const [id,n] of Object.entries(pack.items))give(s,id,n);
 award(s,pack.xp);log(s,'Проводник поблагодарил тебя: '+pack.title+'.');return true;
}
export function storyChoiceReady(s,id){
 const path=typeof id==='string'&&Object.hasOwn(STORY_PATHS,id)?STORY_PATHS[id]:null;
 return !!path&&!s.combat&&!s.won&&at(s)?.kind==='exit'&&s.floor.objects.some(o=>o.kind==='boss'&&o.dead)&&!s.storyPath?.[s.depth]&&Object.entries(path.items).every(([key,n])=>quantity(s,key)+n<=999);
}
export function chooseStoryPath(s,id){
 if(!storyChoiceReady(s,id))return false;s.storyPath??={};s.storyPath[s.depth]=id;
 const path=STORY_PATHS[id];for(const [key,n] of Object.entries(path.items))give(s,key,n);
 log(s,'Решение печати: '+path.title+'. Репутация — '+storyReputation(s)[id]+'.');return true;
}
export function milestones(s){return [
 {name:'Первый шаг',desc:'Победить первого врага',done:s.kills>=1},
 {name:'Охотник',desc:'Победить 20 врагов',done:s.kills>=20},
 {name:'Искатель сокровищ',desc:'Открыть 10 сундуков',done:s.chests>=10},
 {name:'Адепт',desc:'Изучить 3 навыка',done:s.perks.length>=3},
 {name:'Кузнец',desc:'Усилить предмет до +3',done:s.maxUpgrade>=3||Object.values(s.enhancements).some(rank=>rank===3)},
 {name:'Разрушитель печатей',desc:'Пройти первую главу',done:s.depth>=4||s.depth===3&&s.won},
 {name:'Хозяин глубин',desc:'Завершить вторую главу',done:s.depth===6&&s.won},
 {name:'Друг проводников',desc:'Выполнить 3 поручения',done:Object.values(s.contracts||{}).filter(q=>q.claimed).length>=3}
 ]}
function enterFloor(s,depth){if(isD20(s)){s.d20.focus=false;s.d20.cacheTried=false;s.d20.haggle='unused';clearRolls(s)}s.depth=depth;s.won=false;s.questClaimed=false;s.floor=makeFloor(s.seed,s.depth);s.x=s.y=1;s.combat=null;s.conditions={};s.enemyEffects={};s.heading=initialHeading(s);s.specialCooldown=0;let t=stats(s);s.hp=t.hp;s.mp=t.mp;reveal(s);log(s,'Новая глубина: '+FLOORS[s.depth-1].name+'. Отдохни у костра.');return true}
export function continueChapter(s){if(!s.won||s.depth!==3||s.combat||s.floor.objects.some(o=>o.kind==='boss'&&!o.dead))return false;return enterFloor(s,4)}
export function descend(s){if(s.combat||s.won||at(s)?.kind!=='exit'||s.floor.objects.some(o=>o.kind==='boss'&&!o.dead))return false;if(s.depth===3||s.depth===6){s.won=true;log(s,s.depth===3?'Первая глава завершена. Впереди новые глубины!':'Разлом закрыт. Вторая глава завершена!');return true}return enterFloor(s,s.depth+1)}
export function pathTo(s,x,y){if(!s.floor.tiles[y]?.[x]||!s.floor.seen.includes(key(x,y)))return [];let prev=new Map([[key(s.x,s.y),null]]),q=[[s.x,s.y]];for(let i=0;i<q.length;i++){let [a,b]=q[i];if(a===x&&b===y){let path=[];let k=key(x,y);while(prev.get(k)){let prevKey=prev.get(k),[px,py]=prevKey.split(',').map(Number),[nx,ny]=k.split(',').map(Number);path.unshift([nx-px,ny-py]);k=prevKey}return path}for(let [dx,dy] of dirs){let nx=a+dx,ny=b+dy,k=key(nx,ny),o=visibleAt(s,nx,ny);if(s.floor.tiles[ny]?.[nx]&&s.floor.seen.includes(k)&&!prev.has(k)&&(!o||!['enemy','boss','trap'].includes(o.kind)||nx===x&&ny===y)){prev.set(k,key(a,b));q.push([nx,ny])}}}return []}
export function decodeSave(raw){try{if(!raw||raw.length>200000)return null;let s=JSON.parse(raw);const integer=(n,min,max)=>Number.isInteger(n)&&n>=min&&n<=max;
 if(!s||![1,2,3,4,5].includes(s.version)||!Object.hasOwn(RACES,s.race)||!Object.hasOwn(CLASSES,s.classId)||!Object.hasOwn(TALENTS,s.talent)||typeof s.name!=='string'||s.name.length>24||!integer(s.seed,0,4294967295)||!integer(s.depth,1,s.version>=3?6:3)||!integer(s.level,1,50)||!integer(s.xp,0,100000)||!integer(s.points,0,50)||!integer(s.gold,0,1000000)||!integer(s.kills,0,10000)||!integer(s.chests,0,10000)||!integer(s.deaths,0,10000)||typeof s.won!=='boolean'||(s.won&&![3,6].includes(s.depth)))return null;
 if(s.stance===undefined)s.stance='balanced';if(!validStance(s.stance))return null;
 if(s.conditions===undefined)s.conditions={};if(!validConditions(s.conditions,s.combat))return null;
 if(s.enemyEffects===undefined)s.enemyEffects={};
 if(s.storyPath===undefined)s.storyPath={};if(!validStoryPath(s.storyPath,s.depth))return null;
 if(s.cityChronicles===undefined)s.cityChronicles={};
 if(s.runeTrials===undefined)s.runeTrials={};
 if(s.stamina===undefined)s.stamina=100;if(!integer(s.stamina,0,100))return null;if(s.secrets===undefined)s.secrets={};if(!s.secrets||typeof s.secrets!=='object'||Array.isArray(s.secrets)||Object.keys(s.secrets).length>18)return null;for(const [k,v] of Object.entries(s.secrets)){const m=/^([1-6]):(inscription|reliquary|echo)$/.exec(k);if(!m||Number(m[1])>s.depth||!v||typeof v!=='object'||Array.isArray(v)||Object.keys(v).length!==2||!['safe','risk'].includes(v.choice)||typeof v.success!=='boolean'||v.choice==='safe'&&!v.success)return null}
 if(s.town===undefined)s.town={guild:null,stage:0};if(!s.town||typeof s.town!=='object'||Array.isArray(s.town)||Object.keys(s.town).length!==2||!integer(s.town.stage,0,3)||s.town.guild===null&&s.town.stage!==0||s.town.guild!==null&&(typeof s.town.guild!=='string'||!Object.hasOwn(GUILDS,s.town.guild)))return null;
 if(s.cityProgress===undefined)s.cityProgress={last:'harbor',stages:{iron:0,glade:0}};const cp=s.cityProgress;if(!cp||typeof cp!=='object'||Array.isArray(cp)||Object.keys(cp).length!==2||!cityUnlocked(s,cp.last)||!cp.stages||typeof cp.stages!=='object'||Array.isArray(cp.stages)||Object.keys(cp.stages).length!==2||!['iron','glade'].every(id=>Object.hasOwn(cp.stages,id)&&integer(cp.stages[id],0,CITIES[id].missions.length)&&(cityUnlocked(s,id)||cp.stages[id]===0)))return null;
 if(s.worldTravel===undefined)s.worldTravel=defaultWorldState(cp.last);if(!validWorldState(s.worldTravel,s.depth,id=>cityUnlocked(s,id))||Object.hasOwn(CITIES,s.worldTravel.zone)&&s.worldTravel.zone!==cp.last)return null;
 if(s.background===undefined)s.background='wanderer';if(typeof s.background!=='string'||!Object.hasOwn(BACKGROUNDS,s.background))return null;if(s.atlas===undefined)s.atlas=[];if(!Array.isArray(s.atlas)||s.atlas.length>6||new Set(s.atlas).size!==s.atlas.length||s.atlas.some(d=>!integer(d,1,s.depth)))return null;
 for(const id of ['iron','glade'])for(const m of CITIES[id].missions.slice(0,cp.stages[id]))if(m.goals.some(([key,target])=>['depth','kills','chests','atlas','secrets'].includes(key)&&cityValue(s,key)<target))return null;
 if(s.professions===undefined)s.professions=initialProfessions();if(!validProfessions(s,CITIES))return null;
 if(!s.training||Object.keys(s.training).length!==4||!['hp','mp','atk','def'].every(k=>integer(s.training[k],0,50))||!s.inventory||typeof s.inventory!=='object'||Array.isArray(s.inventory)||Object.entries(s.inventory).some(([id,n])=>!Object.hasOwn(ITEMS,id)||!integer(n,1,999)||(Object.hasOwn(EXPANDED_ITEMS,id)||Object.hasOwn(PROFESSION_ITEMS,id))&&!itemAccess(s,id).ok))return null;
 const legacy=s.version===1,previous=s.version<3,oldView=s.version<4;
 if(legacy){s.perks=[];s.questClaimed=false;if(s.equip)s.equip.charm=null;s.version=2}
 if(previous){s.enhancements={};s.maxUpgrade=0;s.specialCooldown=0;s.version=3}
 if(!s.enhancements||Array.isArray(s.enhancements)||typeof s.enhancements!=='object'||Object.entries(s.enhancements).some(([id,rank])=>!Object.hasOwn(ITEMS,id)||!['weapon','armor','charm'].includes(ITEMS[id].type)||!quantity(s,id)||!itemAccess(s,id).ok||!integer(rank,1,3))||!integer(s.specialCooldown,0,3))return null;
 if(s.maxUpgrade===undefined)s.maxUpgrade=Math.max(0,...Object.values(s.enhancements));if(!integer(s.maxUpgrade,0,3)||s.maxUpgrade<Math.max(0,...Object.values(s.enhancements)))return null;
 if(!Array.isArray(s.perks)||s.perks.length>Object.keys(PERKS).length||new Set(s.perks).size!==s.perks.length||s.perks.some(id=>!perkAccess(s,id).ok)||typeof s.questClaimed!=='boolean')return null;
 if(!s.equip||Object.keys(s.equip).length!==3||!['weapon','armor','charm'].every(k=>s.equip[k]===null||Object.hasOwn(ITEMS,s.equip[k])&&ITEMS[s.equip[k]].type===k&&quantity(s,s.equip[k])>0&&itemAccess(s,s.equip[k]).ok))return null;
 let t=stats(s);if(!integer(s.hp,1,t.hp)||!integer(s.mp,0,t.mp)||!integer(s.x,1,W-2)||!integer(s.y,1,H-2))return null;
 // Rebuild immutable map and entity definitions from the seed; only validated mutable progress is restored.
 const original=makeFloor(s.seed,s.depth),f=s.floor;if(!f||f.depth!==s.depth||!Array.isArray(f.objects)||f.objects.length!==(legacy?original.objects.filter(o=>!o.extra).length:original.objects.length)||!original.tiles[s.y][s.x]||!Array.isArray(f.seen)||f.seen.length>W*H||f.seen.some(k=>typeof k!=='string'||!/^\d{1,2},\d{1,2}$/.test(k)||!k.split(',').map(Number).every((n,i)=>integer(n,0,(i?H:W)-1))))return null;
 for(let o of original.objects){let old=f.objects.find(a=>a&&a.id===o.id);if(!old){if(legacy&&o.extra)continue;return null}if(o.kind==='enemy'||o.kind==='boss'){if(!integer(old.hp,0,o.maxHp)||typeof old.dead!=='boolean'||old.dead!==(old.hp===0)||!integer(old.turn,0,100000))return null;Object.assign(o,{hp:old.hp,dead:old.dead,turn:old.turn})}else if(['chest','shrine','cache','trap'].includes(o.kind)){if(typeof old.opened!=='boolean')return null;o.opened=old.opened;if(o.kind==='trap'){if(old.detected!==undefined&&typeof old.detected!=='boolean')return null;if(old.detected===true&&!o.opened)o.detected=true}}}
 if(!restorePatrolPositions(original,f,s,secretLocations({...s,floor:original})))return null;
 if(!validEnemyEffects(s.enemyEffects,s.combat,original.objects.find(o=>o.id===s.combat&&!o.dead&&['enemy','boss'].includes(o.kind))))return null;
 s.floor={...original,seen:[...new Set(f.seen)]};detectNearbyTraps(s);if(f.patrolTick!==undefined&&s.combat!==null){const enemy=currentEnemy(s);if(!enemy||Math.abs(enemy.x-s.x)+Math.abs(enemy.y-s.y)!==1)return null}if(s.atlas.includes(s.depth)){const a=atlasStatus(s);if(a.discovered<65||!a.bossDefeated)return null;}
 if(oldView){s.heading=initialHeading(s);s.contracts={};s.version=4}
 if(!integer(s.heading,0,3)||!s.contracts||Array.isArray(s.contracts)||typeof s.contracts!=='object'||Object.keys(s.contracts).length>6)return null;
 for(let [d,q] of Object.entries(s.contracts)){if(!/^[1-6]$/.test(d)||Number(d)>s.depth||!q||typeof q!=='object'||!Object.hasOwn(CONTRACTS,q.id)||typeof q.claimed!=='boolean'||(q.claimed?!['gold','supplies','craft'].includes(q.reward):q.reward!==null))return null;if(q.claimed&&Number(d)===s.depth&&!contractProgress(s,q.id)?.ready)return null}if(s.combat!==null&&(!currentEnemy(s)||!['enemy','boss'].includes(currentEnemy(s).kind))||s.won&&s.floor.objects.some(o=>o.kind==='boss'&&!o.dead)||s.storyPath[s.depth]&&s.floor.objects.some(o=>o.kind==='boss'&&!o.dead))return null;if(!Array.isArray(s.log)||s.log.length>35||s.log.some(x=>typeof x!=='string'||x.length>300))return null;
 if(!validRuneTrials(s))return null;
 if(!validChronicles(s.cityChronicles,id=>cityUnlocked(s,id),k=>chronicleGoal(s,k)))return null;
 if(s.version===5){const d=s.d20,keys=Object.keys(ABILITIES);if(!d||!d.abilityTraining||Object.keys(d.abilityTraining).length!==6||!keys.every(k=>integer(d.abilityTraining[k],0,12))||typeof d.focus!=='boolean'||d.focus&&!s.combat||typeof d.cacheTried!=='boolean'||!['unused','won','lost'].includes(d.haggle))return null;const increments=d.abilityTraining;s.d20=d20state();const base=abilities(s);if(keys.some(k=>base[k]+increments[k]>20)||Object.values(increments).reduce((a,b)=>a+b,0)>s.level-1)return null;const records=d.story===undefined?{}:d.story;if(!records||typeof records!=='object'||Array.isArray(records)||Object.keys(records).length>6)return null;for(let [depth,rec] of Object.entries(records)){if(!/^[1-6]$/.test(depth)||Number(depth)>s.depth||!rec||typeof rec!=='object'||!Object.hasOwn(GUIDE_DIALOGUES,rec.id)||typeof rec.success!=='boolean'||rec.id==='aid'&&!rec.success)return null} s.d20={abilityTraining:Object.fromEntries(keys.map(k=>[k,increments[k]])),focus:d.focus,cacheTried:d.cacheTried,haggle:d.haggle,story:Object.fromEntries(Object.entries(records).map(([k,v])=>[k,{id:v.id,success:v.success}])),rolls:[]}}
 else delete s.d20;return s
 }catch{return null}}
