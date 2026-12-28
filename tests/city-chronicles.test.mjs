import {test} from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {TOWN_WORLDS,townSpawn,townPath} from '../web/town-world.mjs';
import {WORLD_RESOURCES,OUTLAND_ZONES} from '../web/overworld.mjs';
import {appendChroniclePanel,renderCityJournal} from '../web/city-chronicle-ui.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
const hero=(depth=1)=>{const s=E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'classic',seed:42});s.depth=depth;s.floor=E.makeFloor(s.seed,depth);return s};
const decode=s=>E.decodeSave(JSON.stringify(s));
function mature(){const s=hero(4);s.kills=30;s.chests=8;s.atlas=[1,2];s.secrets=Object.fromEntries(['1:inscription','1:reliquary','1:echo','2:inscription'].map(id=>[id,{choice:'safe',success:true}]));
 for(const id of ['herb','ore','essence','crystal','greater','potion','ether'])s.inventory[id]=20;
 s.professions.smithing.rank=1;s.worldTravel.harvest={'herb-bank':1,'herb-glade':3};return s}
test('18 unique quests with valid, physically reachable NPCs and known goals/materials',()=>{
 const ids=new Set();
 assert.deepEqual(Object.keys(E.CITY_CHRONICLES).sort(),Object.keys(E.CITIES).sort());
 for(const [city,d] of Object.entries(E.CITY_CHRONICLES)){
  const map=TOWN_WORLDS[city],find=id=>map.npcs.find(n=>n.id===id);
  assert.ok(find(d.origin));assert.deepEqual(Object.keys(d.routes),['mercy','trade']);
  assert.ok(d.routes.mercy.tasks.reduce((n,t)=>n+t.gold,0)<d.routes.trade.tasks.reduce((n,t)=>n+t.gold,0));
  for(const [id,r] of Object.entries(d.routes)){
   assert.equal(r.tasks.length,3);assert.equal(r.rep,id==='mercy'?2:1);
   for(const t of r.tasks){
    assert.ok(!ids.has(t.id));ids.add(t.id);assert.ok(find(t.npc)&&townPath(townSpawn(city),find(t.npc),city).length);
    assert.ok(Object.entries({...t.donate,...t.items}).every(([id,n])=>Object.hasOwn(E.ITEMS,id)&&Number.isInteger(n)&&n>=1));
    for(const k of Object.keys(t.goals))assert.ok(Number.isInteger(E.chronicleGoal(mature(),k)),k);
   }
  }
 }
 assert.equal(ids.size,18);assert.ok(publicShellPath('/city-chronicles.mjs')&&publicShellPath('/city-chronicle-ui.mjs'));
});
test('all six routes complete at distinct stages, exact payout and donation, save restore, no duplicate reward',()=>{
 for(const [city,d] of Object.entries(E.CITY_CHRONICLES))for(const route of E.CHRONICLE_ROUTES){
  let s=mature();assert.ok(E.cityVisit(s,city));assert.ok(E.startCityChronicle(s,city,route,d.origin));assert.equal(E.startCityChronicle(s,city,route,d.origin),false);
  for(const m of d.routes[route].tasks){
   const v=E.cityChronicleStatus(s,city),gold=s.gold,inv={...s.inventory},st=v.finished;
   assert.equal(v.task.id,m.id);assert.ok(v.ready,city+':'+m.id);assert.equal(E.claimCityChronicle(s,city,'wrong',m.id),false);
   assert.equal(E.claimCityChronicle(s,city,m.npc,'stale'),false);assert.ok(E.claimCityChronicle(s,city,m.npc,m.id));
   assert.equal(s.gold,gold+m.gold);for(const id of new Set([...Object.keys(m.donate),...Object.keys(m.items)]))assert.equal(E.quantity(s,id),(inv[id]||0)-(m.donate[id]||0)+(m.items[id]||0));
   assert.equal(E.cityChronicleStatus(s,city).finished,st+1);assert.equal(E.claimCityChronicle(s,city,m.npc,m.id),false);
   s=decode(s);assert.ok(s,city+':'+m.id);
  }
  const v=E.cityChronicleStatus(s,city);assert.equal(v.rep,route==='mercy'?6:3);assert.equal(v.task,null);assert.equal(v.history.length,3);assert.equal(v.discount,route==='mercy'?.10:.05);
  assert.equal(E.startCityChronicle(s,city,route==='trade'?'mercy':'trade',d.origin),false);
  assert.equal(s.cityProgress.stages.iron,0);assert.equal(s.cityProgress.stages.glade,0);assert.equal(s.town.guild,null);
 }
});
test('starter NPC, current zone, depth and safe point are required; choosing a route costs nothing',()=>{
 const s=hero(),d=E.CITY_CHRONICLES.harbor,before=structuredClone(s.inventory),gold=s.gold;
 assert.equal(E.startCityChronicle(s,'iron','mercy','marshal'),false);
 assert.equal(E.startCityChronicle(s,'harbor','mercy','merchant'),false);assert.equal(E.startCityChronicle(s,'harbor','__proto__','captain'),false);
 assert.ok(E.startCityChronicle(s,'harbor','mercy',d.origin));assert.deepEqual(s.inventory,before);assert.equal(s.gold,gold);assert.equal(E.cityChronicleStatus(s,'harbor').rep,0);
 const m=E.cityChronicleStatus(s,'harbor').task;
 s.worldTravel.zone='roads';s.worldTravel.entry='harbor';assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);
 E.cityVisit(s,'harbor');const h=E.HEADINGS[s.heading];E.move(s,h.dx,h.dy);assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);
 s.x=s.y=1;s.combat='fake';assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);
});
test('full reward and missing donation fail atomically without rep or lost materials',()=>{
 const s=hero();E.startCityChronicle(s,'harbor','mercy','captain');let v=E.cityChronicleStatus(s,'harbor');
 const m=v.task;s.inventory.bandage=999;assert.equal(E.cityChronicleStatus(s,'harbor').room,false);
 let before=JSON.stringify(s);assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);assert.equal(JSON.stringify(s),before);
 delete s.inventory.bandage;s.gold=1000000;before=JSON.stringify(s);assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);assert.equal(JSON.stringify(s),before);
 s.gold=38;s.inventory.herb=1;before=JSON.stringify(s);assert.equal(E.claimCityChronicle(s,'harbor',m.npc,m.id),false);assert.equal(JSON.stringify(s),before);
});
test('local reputation affects actual purchase and rest, stacks with guild, does not transfer between cities',()=>{
 const s=mature();E.cityVisit(s,'harbor');E.startCityChronicle(s,'harbor','mercy','captain');
 for(const m of E.CITY_CHRONICLES.harbor.routes.mercy.tasks)assert.ok(E.claimCityChronicle(s,'harbor',m.npc,m.id));
 assert.deepEqual(E.localTownBenefits(s),{guild:0,local:.10,discount:.10,rest:4,rep:6,rank:'Почётный союзник'});
 let g=s.gold,c=E.quantity(s,'greater'),price=E.townPrice(s,'greater');assert.equal(price,22);assert.ok(E.townBuy(s,'greater'));assert.equal(s.gold,g-price);assert.equal(E.quantity(s,'greater'),c+1);
 s.hp-=5;g=s.gold;assert.ok(E.townRest(s));assert.equal(s.gold,g-4);
 s.town={guild:'lantern',stage:2};assert.equal(E.localTownBenefits(s).discount,.20);
 for(const id of E.townStock(s))assert.ok(E.townPrice(s,id)>E.sellPrice(id),id);
 E.cityVisit(s,'iron');assert.equal(E.localTownBenefits(s).local,0);assert.equal(E.localTownBenefits(s).discount,.10);assert.equal(E.localTownBenefits(s).rest,8);
 s.worldTravel.zone='roads';s.worldTravel.entry='iron';assert.equal(E.localTownBenefits(s).local,0);
});
test('harvest goal tracks distinct real herb sites, not harvesting one site on multiple floors, or ore',()=>{
 const s=hero(3);s.worldTravel.zone='roads';s.worldTravel.entry='harbor';
 for(const id of ['herb-bank','herb-crossroads']){
  const n=WORLD_RESOURCES[id],pose={x:n.x+.5,y:n.y+.5};assert.ok(E.gatherWorldResource(s,id,pose),id);assert.equal(E.gatherWorldResource(s,id,pose),false)
 }
 assert.equal(E.chronicleGoal(s,'herbSites'),2);
 s.depth=4;s.floor=E.makeFloor(s.seed,4);const n=WORLD_RESOURCES['herb-bank'];assert.ok(E.gatherWorldResource(s,n.id,{x:n.x+.5,y:n.y+.5}));assert.equal(E.chronicleGoal(s,'herbSites'),2);
 const ore=Object.values(WORLD_RESOURCES).find(n=>n.item==='ore');s.worldTravel.harvest[ore.id]=4;assert.equal(E.chronicleGoal(s,'herbSites'),2);
});
test('legacy saves migrate; impossible branch, future city, unknown fields and incomplete achievement history are rejected',()=>{
 const s=hero();delete s.cityChronicles;assert.deepEqual(decode(s).cityChronicles,{});
 for(const bad of [null,[],{unknown:{route:'mercy',finished:0}},{iron:{route:'mercy',finished:0}},{harbor:{route:'__proto__',finished:0}},{harbor:{route:'trade',finished:1}},{harbor:{route:'mercy',finished:3}},{harbor:{route:'mercy',finished:0,rep:6}},{harbor:{route:'mercy',finished:4}},{harbor:{route:'mercy',finished:'1'}}]){
  s.cityChronicles=bad;assert.equal(decode(s),null,JSON.stringify(bad))
 }
});
class N{
 constructor(tag,text='',cls=''){this.tag=tag;this.text=text;this.cls=cls;this.children=[]}
 append(...nodes){this.children.push(...nodes)}
 replaceChildren(...nodes){this.children=nodes}
 setAttribute(){}
 list(){return [this,...this.children.flatMap(n=>n.list())]}
}
const node=(...args)=>new N(...args);
test('real dialogue renderer offers branch choice only at correct village NPC, then claim and next route; journal read only',()=>{
 let s=hero(),panel=node('div'),target=null;
 const button=(label,fn,disabled=false)=>Object.assign(node('button',label),{fn,disabled});
 const render=id=>{panel.replaceChildren();let n=TOWN_WORLDS.harbor.npcs.find(x=>x.id===id);appendChroniclePanel(s,'harbor',n,panel,{node,button,change:fn=>fn(s),go:n=>target=n.id,npcs:TOWN_WORLDS.harbor.npcs});return panel.list()};
 let els=render('merchant'),go=els.find(n=>n.tag==='button'&&n.text.includes('Пройти к'));assert.ok(go);go.fn();assert.equal(target,'captain');assert.ok(!els.some(n=>n.tag==='button'&&n.text.includes('Выбрать:')));
 els=render('captain');const choose=els.find(n=>n.text==='Выбрать: Сначала люди');assert.ok(choose);assert.ok(choose.fn());els=render('captain');
 const claim=els.find(n=>n.tag==='button'&&n.text==='Завершить: Лекарства для причала');assert.ok(claim&&!claim.disabled);assert.ok(claim.fn());els=render('captain');
 const way=els.find(n=>n.tag==='button'&&n.text.includes('Пройти к'));assert.ok(way);way.fn();assert.equal(target,'inn');
 els=render('inn');assert.ok(els.some(n=>n.text==='Завершить: Койки в таверне'));let journal=node('div');renderCityJournal(s,journal,node,(_c,id)=>id);
 assert.ok(journal.list().some(n=>n.text.includes('Город откроется на глубине 2')));assert.ok(journal.list().some(n=>n.text==='Койки в таверне'));assert.ok(!journal.list().some(n=>n.tag==='button'));
});
