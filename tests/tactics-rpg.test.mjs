import {test} from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {compareGear} from '../web/inventory.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
const hero=(classId='warrior',rules='classic')=>E.createHero({name:'Tester',race:'human',classId,talent:'fury',rules,seed:42});
function engage(s){
 const o=s.floor.objects.find(o=>o.kind==='boss');
 const i=E.HEADINGS.findIndex(h=>s.floor.tiles[o.y-h.dy]?.[o.x-h.dx]===1);
 const h=E.HEADINGS[i];s.x=o.x-h.dx;s.y=o.y-h.dy;s.heading=i;s.combat=o.id;return o;
}
function combat(stance,action='attack',turn=0){
 const s=hero(),o=engage(s);o.turn=turn;if(stance!=='balanced')assert.ok(E.setStance(s,stance));
 const copy=JSON.stringify(s),f=E.tacticalForecast(s,o,stance);
 assert.equal(JSON.stringify(s),copy);
 const events=[],hp=s.hp,mp=s.mp;assert.ok(E.fight(s,action,()=>.5,events));
 const hit=events.find(e=>e.side==='hero'),reply=events.find(e=>e.side==='enemy');
 if(hit)assert.ok(hit.damage>=f.attack[0]&&hit.damage<=f.attack[1],stance);
 if(reply&&s.combat){const [lo,hi]=action==='guard'?f.guarded:f.incoming;assert.ok(reply.damage>=lo&&reply.damage<=hi,stance);assert.equal(s.hp,hp-reply.damage)}
 return {hit,reply,s,mp,f};
}
test('four stances alter outgoing and incoming damage, forecast matches actual deterministic combat',()=>{
 const balanced=combat('balanced'),assault=combat('assault'),defense=combat('defensive'),precise=combat('precision');
 assert.ok(assault.hit.damage>balanced.hit.damage);assert.ok(assault.reply.damage>balanced.reply.damage);
 assert.ok(defense.hit.damage<balanced.hit.damage);assert.ok(defense.reply.damage<balanced.reply.damage);
 assert.ok(precise.hit.damage<balanced.hit.damage);assert.equal(precise.f.classicCrit,balanced.f.classicCrit+10);
 const heavy=combat('defensive','guard',2),normal=combat('balanced','guard',2);
 assert.ok(heavy.reply.damage<normal.reply.damage);assert.equal(heavy.s.mp,heavy.mp);
});
test('stance choice is a non-turn setting, D20 forecasts reflect actual bonuses, legacy saves remain balanced',()=>{
 const s=hero('warrior','d20'),o=engage(s),before={hp:s.hp,mp:s.mp,turn:o.turn,gold:s.gold};
 const base=E.combatProfile(s,o);assert.ok(E.setStance(s,'precision'));
 assert.equal(E.combatProfile(s,o).bonus,base.bonus+2);
 assert.equal(E.tacticalForecast(s,o,'precision').attackChance,E.combatProfile(s,o).hitChance);
 assert.deepEqual({hp:s.hp,mp:s.mp,turn:o.turn,gold:s.gold},before);
 assert.ok(E.setStance(s,'defensive'));assert.equal(E.combatProfile(s,o).armor,Math.min(19,base.armor+1));
 assert.equal(E.setStance(s,'constructor'),false);assert.equal(E.setStance(s,'defensive'),false);
 assert.equal(E.decodeSave(JSON.stringify(s)).stance,'defensive');
 delete s.stance;assert.equal(E.decodeSave(JSON.stringify(s)).stance,'balanced');
 for(const bad of ['__proto__','broken',[],null,9]){s.stance=bad;assert.equal(E.decodeSave(JSON.stringify(s)),null)}
});
test('preview handles attack, skill and special with the same formula and consumes no random value',()=>{
 for(const classId of Object.keys(E.CLASSES))for(const stance of Object.keys(E.STANCES)){
  const s=hero(classId);s.level=3;s.hp=E.stats(s).hp;s.mp=E.stats(s).mp;const o=engage(s);
  E.setStance(s,stance);const f=E.tacticalForecast(s,o,stance),events=[];
  const hp=o.hp;assert.ok(E.fight(s,'skill',()=>.5,events));assert.equal(events[0].damage,Math.min(hp,f.skill));
  if(!s.combat)continue;s.mp=E.stats(s).mp;const remaining=o.hp,events2=[],beforeSpecial=E.tacticalForecast(s,o,stance).special;
  assert.ok(E.fight(s,'special',()=>.5,events2));assert.equal(events2[0].damage,Math.min(remaining,beforeSpecial));
 }
});
test('each class can earn a partial and full set; remove one piece and bonuses disappear',()=>{
 for(const classId of Object.keys(E.CLASSES)){
  const s=hero(classId);s.depth=3;s.floor=E.makeFloor(s.seed,3);s.level=7;s.hp=E.stats(s).hp;s.mp=E.stats(s).mp;
  const {set}=E.gearSetStatus(s),w=set.weapon[0],a=set.armor[0],c=set.charm[0];
  for(const id of [w,a,c])s.inventory[id]=1;
  assert.ok(E.equip(s,w));assert.ok(E.equip(s,c));assert.equal(E.gearSetStatus(s).partial,false);
  const old=E.gearEffects(s),preview=compareGear(s,a);
  assert.ok(preview.special.length>0);assert.equal(s.equip.armor,null);
  assert.ok(E.equip(s,a));assert.ok(E.gearSetStatus(s).full);
  for(const [key,value] of Object.entries(set.partial))assert.ok(E.gearEffects(s)[key]>=old[key]+value);
  for(const [key,value] of Object.entries(set.full))assert.ok(E.gearEffects(s)[key]>=old[key]+value);
  assert.ok(E.decodeSave(JSON.stringify(s)));assert.ok(E.equip(s,a));assert.equal(E.gearSetStatus(s).partial,false);assert.deepEqual(E.gearEffects(s),old);
  assert.ok(E.equip(s,a));assert.ok(E.equip(s,c));assert.ok(E.gearSetStatus(s).partial);assert.equal(E.gearSetStatus(s).full,false);
 }
});
test('new quest choices track actual events, all remain one quest per depth with one payout',()=>{
 assert.equal(Object.keys(E.CONTRACTS).length,7);
 for(const id of ['spoils','elite','lore','seal']){
  const s=hero();assert.ok(E.acceptContract(s,id));assert.equal(E.acceptContract(s,'hunt'),false);assert.equal(E.claimContract(s,'craft'),false);
  if(id==='spoils'){for(const o of s.floor.objects.filter(o=>o.kind==='chest').slice(0,4)){const h=E.HEADINGS.find(h=>s.floor.tiles[o.y-h.dy]?.[o.x-h.dx]);s.x=o.x-h.dx;s.y=o.y-h.dy;assert.ok(E.move(s,h.dx,h.dy));assert.ok(o.opened)}}
  if(id==='elite'||id==='seal'){const o=s.floor.objects.find(o=>id==='elite'?o.elite:o.kind==='boss'),h=E.HEADINGS.find(h=>s.floor.tiles[o.y-h.dy]?.[o.x-h.dx]);s.x=o.x-h.dx;s.y=o.y-h.dy;s.heading=E.HEADINGS.indexOf(h);s.combat=o.id;o.hp=1;assert.ok(E.fight(s,'attack',()=>.5));assert.ok(o.dead)}
  if(id==='lore'){const rooms=E.secretLocations(s).slice(0,2);for(let i=0;i<rooms.length;i++){const o=rooms[i];s.x=o.x;s.y=o.y;assert.ok(E.resolveSecret(s,o.id,i===0?'safe':'risk',()=>.99))}}
  s.x=s.y=1;assert.ok(E.contractProgress(s,id).ready,id);const ore=E.quantity(s,'ore'),herb=E.quantity(s,'herb'),crystal=E.quantity(s,'crystal'),gold=s.gold;
  assert.ok(E.claimContract(s,'craft'));assert.equal(s.gold,gold);assert.equal(E.quantity(s,'ore'),ore+4);assert.equal(E.quantity(s,'herb'),herb+3);assert.equal(E.quantity(s,'crystal'),crystal+1);
  assert.equal(E.claimContract(s,'gold'),false);assert.ok(E.decodeSave(JSON.stringify(s)));
 }
});
test('overfilled reward is rejected atomically; another valid reward can be chosen',()=>{
 const s=hero();E.acceptContract(s,'hunt');for(const o of s.floor.objects.filter(o=>o.kind==='enemy').slice(0,5)){o.hp=0;o.dead=true}
 s.inventory.ore=999;const before=JSON.stringify(s);
 assert.equal(E.contractRewardReady(s,'craft'),false);assert.equal(E.claimContract(s,'craft'),false);
 assert.equal(JSON.stringify(s),before);assert.ok(E.claimContract(s,'gold'));assert.equal(E.claimContract(s,'supplies'),false);
});
test('four class mastery skills require full prerequisite path and level, including on imported saves',()=>{
 const paths={
  warrior:['strength','warrior_drill','warrior_breaker','warrior_banner','warrior_master'],
  mage:['focus','mage_attune','mage_scribe','mage_surge','mage_master'],
  ranger:['precision','ranger_awareness','ranger_wayfarer','ranger_exploit','ranger_master'],
  cleric:['vigor','cleric_mercy','cleric_luminous','cleric_salvation','cleric_master']
 };
 for(const [classId,shortPath] of Object.entries(paths)){
  const s=hero(classId);s.level=11;s.points=10;const path=classId==='ranger'?['strength',...shortPath]:shortPath;
  for(const id of path.slice(0,-1))assert.ok(E.learn(s,id),id);
  assert.equal(E.learn(s,path.at(-1)),false);s.level=12;assert.ok(E.learn(s,path.at(-1)),path.at(-1));
  assert.equal(E.learn(s,path.at(-1)),false);assert.ok(E.decodeSave(JSON.stringify(s)));
 }
 assert.ok(publicShellPath('/tactics.mjs'));
 assert.equal(publicShellPath('/tactics.mjs?user=private'),false);
});
test('unfinished contract can be exchanged only at a guide; claimed rewards cannot reopen',()=>{
 const s=hero();assert.ok(E.acceptContract(s,'hunt'));
 const o=s.floor.objects.find(o=>o.kind==='shop');s.x=o.x;s.y=o.y;assert.equal(E.abandonContract(s),false);
 s.x=s.y=1;assert.ok(E.abandonContract(s));assert.equal(s.contracts[1],undefined);
 assert.ok(E.acceptContract(s,'spoils'));for(const o of s.floor.objects.filter(o=>o.kind==='chest').slice(0,4))o.opened=true;
 assert.ok(E.abandonContract(s));assert.ok(E.acceptContract(s,'spoils'));assert.ok(E.contractProgress(s,'spoils').ready);
 assert.ok(E.claimContract(s,'craft'));assert.equal(E.abandonContract(s),false);
 assert.equal(E.acceptContract(s,'hunt'),false);assert.ok(E.decodeSave(JSON.stringify(s)));
});
import {equipmentArtwork,DUNGEON_ATLASES} from '../web/dungeon-assets.mjs';
import {GEAR_SETS} from '../web/tactics.mjs';
import {readFile} from 'node:fs/promises';
test('each school has distinct original gear-family art and all atlas cells and offline paths are valid',async()=>{
 const cells=new Set();for(const [id,set] of Object.entries(GEAR_SETS))for(const slot of ['weapon','armor','charm']){
  const ref=equipmentArtwork(set[slot][0]);assert.ok(ref,id+' '+slot);cells.add(ref.index);
  for(const item of set[slot]){const art=equipmentArtwork(item);assert.equal(art.atlas,'equipment');assert.ok(art.index>=0&&art.index<DUNGEON_ATLASES.equipment.rows*DUNGEON_ATLASES.equipment.columns)}
 }
 assert.equal(cells.size,12);assert.equal(equipmentArtwork('__proto__'),null);
 const asset=await readFile(new URL('../web/dungeon-equipment-v1.webp',import.meta.url));
 assert.equal(asset.subarray(8,12).toString(),'WEBP');assert(asset.length>20000&&asset.length<750000);
 assert.ok(publicShellPath('/dungeon-equipment-v1.webp'));
});
