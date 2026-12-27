import {test} from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {CONDITIONS,conditionTickAmount,validConditions} from '../web/encounters.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
const hero=(classId='warrior',rules='classic',depth=1)=>{const s=E.createHero({name:'Tester',race:'human',classId,talent:'shield',rules,seed:42});s.depth=depth;s.floor=E.makeFloor(s.seed,depth);return s};
function engage(s,name,turn=0){
 const o=s.floor.objects.find(o=>o.name===name),i=E.HEADINGS.findIndex(h=>s.floor.tiles[o.y-h.dy]?.[o.x-h.dx]===1);
 const h=E.HEADINGS[i];s.x=o.x-h.dx;s.y=o.y-h.dy;s.heading=i;s.combat=o.id;o.turn=turn;return o;
}
test('30 distinct monsters have deterministic, visible, unique profiles without location leaks',()=>{
 const names=new Set();
 for(let depth=1;depth<=6;depth++){
  const roster=E.bestiary(depth);assert.equal(roster.length,5);
  for(const entry of roster){
   names.add(entry.name);assert.equal(Object.hasOwn(entry,'x'),false);assert.equal(Object.hasOwn(entry,'hp'),false);
   const p=entry.profile;assert.ok(p.style&&p.description);const o={name:entry.name,kind:entry.kind,elite:entry.elite,turn:p.special.period-1,hp:30,maxHp:100};
   assert.equal(E.enemyIntent(o).name,p.special.name);
   assert.ok(E.enemyIntent(o).damageTaken>=60&&E.enemyIntent(o).damageTaken<=100);
   assert.ok(E.enemyIntent(o).effect===null||Object.hasOwn(CONDITIONS,E.enemyIntent(o).effect));
   o.turn=0;assert.equal(E.enemyIntent(o).name,'Обычная атака');
  }
 }
 assert.equal(names.size,30);assert.equal(Object.keys(E.MONSTER_PROFILES).length,30);assert.deepEqual(E.bestiary(7),[]);
});
test('armored guard phase reduces player damage, differs from ordinary phase, and forecast matches actual event',()=>{
 const s=hero(),o=engage(s,'Скелет',2);
 // Synthetic training opponent: survive the hit so the response is observable.
 o.hp=o.maxHp=100;const f=E.tacticalForecast(s,o),events=[];
 assert.equal(f.intent.damageTaken,65);assert.ok(E.fight(s,'attack',()=>.5,events));
 assert.ok(events[0].damage>=f.attack[0]&&events[0].damage<=f.attack[1]);
 const next=E.tacticalForecast(s,o);assert.equal(next.intent.damageTaken,100);assert.ok(next.attack[0]>f.attack[0]);
});
test('poison applies only on a hit, ticks on future valid turns, is not stacked and cannot kill by itself',()=>{
 const s=hero(),o=engage(s,'Пещерная слизь',2);o.hp=o.maxHp=120;
 const events=[],hp=s.hp;assert.ok(E.fight(s,'attack',()=>.5,events));assert.equal(s.conditions.poison,2);assert.equal(s.hp,hp-events.find(x=>x.side==='enemy').damage);
 const before=JSON.stringify(s);assert.equal(E.fight(s,'nonsense',()=>.5),false);assert.equal(JSON.stringify(s),before);
 const hp2=s.hp,ev2=[];assert.ok(E.fight(s,'guard',()=>.5,ev2));assert.equal(s.conditions.poison,1);assert.equal(s.hp,hp2-ev2[0].damage-E.conditionDamage(s,'poison'));
 assert.ok(E.fight(s,'guard',()=>.5));assert.equal(s.conditions.poison,undefined);
 assert.ok(E.fight(s,'attack',()=>.5));assert.equal(s.conditions.poison,2); // next special turn
 s.hp=1;assert.equal(conditionTickAmount(s,E.stats(s).hp),0);
});
test('full guard, evasion and misses prevent conditions; true normal hit applies them',()=>{
 for(const mode of ['classic','d20']){
  const s=hero('warrior',mode),o=engage(s,'Крысолов',2);o.hp=o.maxHp=120;
  assert.ok(E.fight(s,'guard',()=>.99));assert.deepEqual(s.conditions,{});
  o.turn=2;assert.ok(E.fight(s,'attack',()=>mode==='d20'?0:.5));
  if(mode==='d20')assert.deepEqual(s.conditions,{});else assert.equal(s.conditions.bleed,2);
  if(mode==='d20'){o.turn=2;assert.ok(E.fight(s,'dodge',()=>.999));assert.deepEqual(s.conditions,{})}
 }
});
test('remedy consumes one action and one item, cures the actual condition and prevents its tick',()=>{
 const s=hero(),o=engage(s,'Пещерная слизь',2);o.hp=o.maxHp=120;s.inventory.antidote=2;
 assert.equal(E.canUse(s,'antidote'),false);assert.ok(E.fight(s,'attack',()=>.5));assert.ok(E.canUse(s,'antidote'));
 const old=s.hp,turn=o.turn,events=[];assert.ok(E.fight(s,'antidote',()=>.5,events));
 assert.equal(s.conditions.poison,undefined);assert.equal(E.quantity(s,'antidote'),1);assert.equal(o.turn,turn+1);
 assert.equal(s.hp,old-events[0].damage);assert.equal(E.canUse(s,'antidote'),false);assert.equal(E.fight(s,'antidote'),false);
 assert.ok(E.townStock(s).includes('antidote'));assert.ok(E.RECIPES.some(r=>r.id==='neutralizer'));
 assert.ok(E.fight(s,'retreat'));assert.deepEqual(s.conditions,{});
});
test('chill and shaken affect actual formulas and preview; unlocked boss phase is locked before hero strike',()=>{
 const s=hero('warrior','classic',6),o=engage(s,'Владыка разлома',2);s.level=15;s.hp=E.stats(s).hp;s.mp=E.stats(s).mp;
 o.hp=Math.ceil(o.maxHp/2)+1;let f=E.tacticalForecast(s,o);assert.equal(f.intent.power,1.9);
 s.conditions={chill:2,shaken:2};const altered=E.tacticalForecast(s,o);assert.ok(altered.attack[0]<f.attack[0]);assert.ok(altered.incoming[0]>f.incoming[0]);
 const events=[];assert.ok(E.fight(s,'attack',()=>.5,events));const reply=events.find(e=>e.side==='enemy');assert.equal(reply.power,1.9);assert.ok(o.hp<o.maxHp/2);assert.ok(reply.damage>=altered.incoming[0]&&reply.damage<=altered.incoming[1]);
});
test('statuses are saved only within a live encounter, old saves get empty states, malformed conditions rejected',()=>{
 const s=hero();engage(s,'Пещерная слизь',2);s.conditions={poison:2};assert.equal(E.decodeSave(JSON.stringify(s)).conditions.poison,2);
 for(const invalid of [{poison:0},{poison:3},{hacker:1},{constructor:1},[],null,{bleed:'2'}]){s.conditions=invalid;assert.equal(E.decodeSave(JSON.stringify(s)),null)}
 s.conditions={poison:1};s.combat=null;assert.equal(E.decodeSave(JSON.stringify(s)),null);
 delete s.conditions;delete s.storyPath;const decoded=E.decodeSave(JSON.stringify(s));assert.deepEqual(decoded.conditions,{});assert.deepEqual(decoded.storyPath,{});
});
function clearExit(s){
 const boss=s.floor.objects.find(o=>o.kind==='boss');boss.dead=true;boss.hp=0;
 const exit=s.floor.objects.find(o=>o.kind==='exit');s.x=exit.x;s.y=exit.y;
}
test('story choice requires actual cleared exit, reward paid exactly once, fate and old saves preserved',()=>{
 const s=hero();
 assert.equal(E.chooseStoryPath(s,'guard'),false);clearExit(s);
 const n=E.quantity(s,'potion');assert.ok(E.chooseStoryPath(s,'guard'));assert.equal(E.quantity(s,'potion'),n+2);
 assert.equal(E.chooseStoryPath(s,'study'),false);assert.equal(E.storyReputation(s).guard,1);
 assert.equal(E.decodeSave(JSON.stringify(s)).storyPath[1],'guard');
 assert.ok(E.descend(s));assert.equal(s.depth,2);clearExit(s);assert.ok(E.chooseStoryPath(s,'guard'));
 assert.equal(E.gearEffects(s).guardHp,2);assert.equal(E.storyReputation(s).guard,2);
 assert.equal(E.decodeSave(JSON.stringify(s)).storyPath[2],'guard');
});
test('separate two branches change later skill costs and guard; capacity and invalid history rejected atomically',()=>{
 const s=hero('mage');clearExit(s);s.inventory.essence=999;const before=JSON.stringify(s);
 assert.equal(E.chooseStoryPath(s,'study'),false);assert.equal(JSON.stringify(s),before);s.inventory.essence=1;
 const base=E.skillCost(s);assert.ok(E.chooseStoryPath(s,'study'));assert.ok(E.descend(s));clearExit(s);assert.ok(E.chooseStoryPath(s,'study'));assert.equal(E.skillCost(s),base-1);
 const current=E.decodeSave(JSON.stringify(s));assert.ok(current);assert.equal(E.storyReputation(current).study,2);
 s.storyPath[3]='study';assert.equal(E.decodeSave(JSON.stringify(s)),null);delete s.storyPath[3];s.storyPath[1]='unknown';assert.equal(E.decodeSave(JSON.stringify(s)),null);s.storyPath[1]='study';
 const boss=s.floor.objects.find(o=>o.kind==='boss');boss.dead=false;boss.hp=boss.maxHp;assert.equal(E.decodeSave(JSON.stringify(s)),null);
 assert.ok(publicShellPath('/encounters.mjs'));assert.ok(publicShellPath('/story-paths.mjs'));
});

import {readFile} from 'node:fs/promises';
import {DUNGEON_ATLASES} from '../web/dungeon-assets.mjs';
test('remedy items have a distinct bundled atlas, verified offline and recipes stay bounded',async()=>{
 assert.deepEqual(DUNGEON_ATLASES.remedies,{columns:3,rows:1});
 const asset=await readFile(new URL('../web/dungeon-remedies-v1.webp',import.meta.url));
 assert.equal(asset.subarray(8,12).toString(),'WEBP');assert.ok(asset.length>20000&&asset.length<300000);
 assert.ok(publicShellPath('/dungeon-remedies-v1.webp'));
 assert.equal(E.RECIPES.length,52);
 for(const id of ['antidote','bandage','neutralizer']){
  assert.ok(E.ITEMS[id].cleanse.every(k=>Object.hasOwn(CONDITIONS,k)));
  assert.ok(E.townStock(hero()).includes(id));
  assert.ok(E.RECIPES.find(r=>r.id===id).count*E.sellPrice(id)<=Object.entries(E.RECIPES.find(r=>r.id===id).need).reduce((sum,[k,n])=>sum+n*E.ITEMS[k].price,0));
 }
});
