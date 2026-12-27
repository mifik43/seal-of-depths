import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
const constant=n=>()=>n;
const enemy=s=>{let e=s.floor.objects.find(o=>o.kind==='enemy'&&!o.elite);s.combat=e.id;return e};
test('d20 checks use uniform discrete faces, natural rules and advantage',()=>{
 assert.equal(E.rollCheck(constant(0),100,1,{attack:true}).success,false);
 assert.equal(E.rollCheck(constant(.9999),-100,100,{attack:true}).critical,true);
 assert.equal(E.rollCheck(constant(0),100,1).success,true);
 let seq=[.05,.95];let r=E.rollCheck(()=>seq.shift(),0,10,{advantage:true,attack:true});
 assert.deepEqual(r.dice,[2,20]);assert.equal(r.natural,20);assert.equal(r.critical,true);
 assert.equal(E.hitChance(0,11),50);assert.equal(E.hitChance(0,11,true),75);
});
test('new d20 version is save-safe, malformed state rejected, classic unchanged',()=>{
 let s=hero(); assert.equal(s.version,5);assert.ok(E.decodeSave(JSON.stringify(s)));
 s.d20.abilityTraining.str=12;assert.equal(E.decodeSave(JSON.stringify(s)),null);
 const old=E.createHero({race:'human',classId:'warrior',talent:'fury',seed:123});
 assert.equal(old.version,4);assert.ok(E.enableD20(old));assert.equal(old.version,5);assert.ok(E.decodeSave(JSON.stringify(old)));
});
test('natural miss consumes turn without damage/leech; enemy can miss too',()=>{
 let s=hero(),e=enemy(s), hp=e.hp,shp=s.hp;
 assert.ok(E.fight(s,'attack',constant(0)));assert.equal(e.hp,hp);assert.equal(s.hp,shp);
 assert.equal(e.turn,1);assert.equal(s.d20.rolls.length,2);
});
test('focus persists for exactly one attack and cannot stack',()=>{
 let s=hero(),e=enemy(s);assert.ok(E.fight(s,'focus',constant(0)));assert.equal(s.d20.focus,true);assert.equal(E.fight(s,'focus',constant(0)),false);
 assert.ok(E.decodeSave(JSON.stringify(s)));assert.ok(E.fight(s,'attack',constant(0)));assert.equal(s.d20.focus,false);assert.equal(s.d20.rolls[0].dice.length,2);
});
test('cache failed check cannot be repeated; key still works',()=>{
 let s=hero(),o=s.floor.objects.find(x=>x.kind==='cache');s.x=o.x;s.y=o.y;assert.ok(E.attemptCache(s,'dex',constant(0)));assert.equal(o.opened,false);assert.equal(E.attemptCache(s,'str',constant(.99)),false);s.inventory.key=1;assert.ok(E.interact(s,'cache'));assert.equal(o.opened,true);
});
test('haggle once, rounded discount agrees with gold charged',()=>{
 let s=hero(),o=s.floor.objects.find(x=>x.kind==='shop');s.x=o.x;s.y=o.y;assert.ok(E.haggle(s,constant(.99)));assert.equal(s.d20.haggle,'won');assert.equal(E.haggle(s,constant(.99)),false);let g=s.gold,p=E.buyPrice(s,'potion');assert.ok(E.buy(s,'potion'));assert.equal(s.gold,g-p);assert.ok(p<E.ITEMS.potion.price);
});
