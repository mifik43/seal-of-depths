import {test} from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {MONSTER_AFFINITIES,damageMultiplier,enemyEffectTick} from '../web/elements.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
import {inventoryRows} from '../web/inventory.mjs';
const hero=(classId='mage',rules='classic',depth=1)=>{const s=E.createHero({name:'Tester',race:'human',classId,talent:'shield',rules,seed:42});s.depth=depth;s.floor=E.makeFloor(s.seed,depth);return s};
const equip=(s,id)=>{s.inventory[id]=1;assert.ok(E.equip(s,id))};
function engage(s,name){
 const o=s.floor.objects.find(o=>o.name===name),i=E.HEADINGS.findIndex(h=>s.floor.tiles[o.y-h.dy]?.[o.x-h.dx]===1);
 const h=E.HEADINGS[i];s.x=o.x-h.dx;s.y=o.y-h.dy;s.heading=i;s.combat=o.id;return o;
}
test('every weapon and all 30 species have canonical, bounded affinities, no missing names',()=>{
 assert.equal(Object.keys(E.DAMAGE_TYPES).length,8);
 assert.deepEqual(Object.keys(E.WEAPON_TYPES).sort(),Object.entries(E.ITEMS).filter(([,it])=>it.type==='weapon').map(([id])=>id).sort());
 const names=[];
 for(let d=1;d<=6;d++)for(const enemy of E.bestiary(d)){
  names.push(enemy.name);assert.equal(enemy.affinity,MONSTER_AFFINITIES[enemy.name]);const a=enemy.affinity;
  assert.ok(a.weak.length&&a.resist.length);assert.ok(a.weak.every(id=>Object.hasOwn(E.DAMAGE_TYPES,id)&&!a.resist.includes(id)));
  assert.ok(a.resist.every(id=>Object.hasOwn(E.DAMAGE_TYPES,id)));assert.ok(a.immune.every(id=>Object.hasOwn(E.ENEMY_EFFECTS,id)));
 }
 assert.deepEqual([...new Set(names)].sort(),Object.keys(MONSTER_AFFINITIES).sort());
 assert.equal(damageMultiplier({name:'constructor'},'fire'),100);
 assert.equal(E.weaponType('__proto__'),'physical');
 assert.equal(publicShellPath('/elements.mjs'),true);
});
test('weapon changes actual normal attack type, class skill is independent; inventory can search by school',()=>{
 const s=hero('warrior');equip(s,'sword');assert.equal(E.attackSchool(s,null,'attack').type,'physical');
 assert.ok(E.equip(s,'sword'));equip(s,'iron_maul');const o=engage(s,'Скелет');
 assert.equal(E.attackSchool(s,o,'attack').multiplier,125);
 assert.equal(E.attackSchool(s,o,'skill').type,'physical');
 assert.deepEqual(inventoryRows(s,{search:'дробящий'}).map(x=>x.id),['iron_maul']);
 const f=E.tacticalForecast(s,o),events=[],hp=o.hp;
 assert.ok(E.fight(s,'attack',()=>.5,events));assert.equal(events[0].damage,Math.min(hp,Math.round(Math.max(2,E.stats(s).atk+2-o.def)*1.25)));
 assert.ok(events[0].damage>=Math.min(hp,f.attack[0])&&events[0].damage<=f.attack[1]);
});
test('weakness and resistance affect real spell damage; fire-immune enemy cannot burn',()=>{
 for(const [depth,name,multiple] of [[2,'Грибной страж',125],[3,'Огненный элементаль',80]]){
  const s=hero('mage','classic',depth),o=engage(s,name);o.hp=o.maxHp=500;
  const f=E.tacticalForecast(s,o),events=[];
  const base=Math.max(4,Math.round(E.stats(s).atk*1.65)+6-Math.floor(o.def/2));
  assert.equal(f.skill,Math.round(base*multiple/100));assert.equal(f.schools.skill.multiplier,multiple);
  assert.ok(E.fight(s,'skill',()=>.5,events));assert.equal(events[0].damage,f.skill);
  assert.equal(s.enemyEffects.burn,multiple===125?2:undefined);
 }
});
test('burn ticks only on next valid actions, refresh does not stack and retains a minimum of 1 HP',()=>{
 const s=hero(),o=engage(s,'Крысолов');o.maxHp=o.hp=500;
 let events=[];assert.ok(E.fight(s,'skill',()=>.5,events));assert.equal(s.enemyEffects.burn,2);assert.equal(o.hp,500-events[0].damage);
 const saved=JSON.stringify(s);assert.equal(E.fight(s,'__proto__',()=>.5),false);assert.equal(JSON.stringify(s),saved);
 const hp=o.hp,tick=E.tacticalForecast(s,o).enemyTick;
 assert.equal(tick,2);assert.ok(E.fight(s,'guard',()=>.5));assert.equal(o.hp,hp-tick);assert.equal(s.enemyEffects.burn,1);
 s.mp=E.stats(s).mp;events=[];const next=o.hp;
 assert.ok(E.fight(s,'skill',()=>.5,events));assert.equal(o.hp,next-events[0].damage-tick);assert.equal(s.enemyEffects.burn,2);
 o.hp=2;assert.equal(enemyEffectTick(s,o),1);assert.ok(E.fight(s,'guard',()=>.5));assert.equal(o.hp,1);
 assert.ok(E.fight(s,'guard',()=>.5));assert.equal(o.hp,1);assert.equal(s.enemyEffects.burn,undefined);
 const kills=s.kills;assert.ok(E.fight(s,'attack',()=>.5));assert.equal(s.kills,kills+1);assert.deepEqual(s.enemyEffects,{});
});
test('exposed and weakened activate after the current response, then forecast matches the next action',()=>{
 const w=hero('warrior'),o=engage(w,'Крысолов');o.hp=o.maxHp=500;
 const before=E.tacticalForecast(w,o);assert.ok(E.fight(w,'skill',()=>.5));assert.equal(w.enemyEffects.exposed,2);
 const after=E.tacticalForecast(w,o);assert.ok(after.attack[0]>before.attack[0]);const a=[];assert.ok(E.fight(w,'attack',()=>.5,a));assert.ok(a[0].damage>=after.attack[0]&&a[0].damage<=after.attack[1]);
 const c=hero('cleric'),e=engage(c,'Костяной король');e.hp=e.maxHp=500;
 const old=E.tacticalForecast(c,e),events=[];assert.ok(E.fight(c,'skill',()=>.5,events));
 assert.equal(c.enemyEffects.weakened,2);assert.ok(events[1].damage>=old.incoming[0]&&events[1].damage<=old.incoming[1]);
 const forecast=E.tacticalForecast(c,e);assert.ok(forecast.incoming[1]<old.incoming[1]);const reply=[];assert.ok(E.fight(c,'guard',()=>.5,reply));assert.ok(reply[0].damage>=forecast.guarded[0]&&reply[0].damage<=forecast.guarded[1]);
});
test('d20 misses do not apply effects, bleed immunity does not prevent successful damage',()=>{
 const s=hero('ranger','d20'),o=engage(s,'Крысолов');o.hp=o.maxHp=500;
 const events=[];assert.ok(E.fight(s,'skill',()=>0,events));assert.equal(events[0].damage,0);assert.deepEqual(s.enemyEffects,{});
 const v=hero('ranger'),e=engage(v,'Скелет');e.hp=e.maxHp=500;
 const immune=E.tacticalForecast(v,e);assert.equal(immune.schools.skill.immune,true);assert.ok(E.fight(v,'skill',()=>.5));
 assert.equal(v.enemyEffects.bleed,undefined);assert.ok(e.hp<500);
});
test('old saves migrate; active statuses validate against canonical enemy, invalid combat or immunity rejected',()=>{
 const s=hero('mage');engage(s,'Крысолов');s.enemyEffects={burn:2,weakened:1};
 assert.deepEqual(E.decodeSave(JSON.stringify(s)).enemyEffects,s.enemyEffects);
 for(const invalid of [{burn:3},{unknown:1},{constructor:1},{bleed:'1'},null,[],{burn:0}]){
  const v=structuredClone(s);v.enemyEffects=invalid;assert.equal(E.decodeSave(JSON.stringify(v)),null);
 }
 const noCombat=structuredClone(s);noCombat.combat=null;assert.equal(E.decodeSave(JSON.stringify(noCombat)),null);
 const fire=hero('mage','classic',3);engage(fire,'Огненный элементаль');fire.enemyEffects={burn:2};assert.equal(E.decodeSave(JSON.stringify(fire)),null);
 delete s.enemyEffects;assert.deepEqual(E.decodeSave(JSON.stringify(s)).enemyEffects,{});
 s.enemyEffects={burn:2};assert.ok(E.fight(s,'retreat'));assert.deepEqual(s.enemyEffects,{});
});
test('death resets enemy effects and no additional random rolls are introduced',()=>{
 const s=hero(),o=engage(s,'Крысолов');o.hp=o.maxHp=500;s.hp=1;s.enemyEffects={burn:2};
 let calls=0;assert.ok(E.fight(s,'attack',()=>{calls++;return .5}));assert.equal(calls,3);assert.equal(s.combat,null);assert.deepEqual(s.enemyEffects,{});assert.equal(o.hp,o.maxHp);
});
