import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {inventoryRows,compareGear,inventoryAction,runInventoryAction} from '../web/inventory.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';

const hero=()=>E.createHero({name:'Тест',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:42});
const dispatch=(s,id,overrides={})=>runInventoryAction(s,id,{
  perform:(fn)=>fn(),fight:(item)=>E.fight(s,item,()=>.5),...overrides
});

test('one tile per actual item, equipped copy belongs to its stack; category/search/sort do not mutate save',()=>{
  const s=hero();
  s.inventory.sword=3;s.inventory.frost=1;s.inventory.key=2;s.enhancements.sword=2;assert.ok(E.equip(s,'sword'));
  const before=JSON.stringify(s);
  const rows=inventoryRows(s);
  assert.equal(rows.length,Object.keys(s.inventory).length);
  assert.equal(rows.reduce((n,r)=>n+r.count,0),Object.values(s.inventory).reduce((a,b)=>a+b,0));
  const sword=rows.find(r=>r.id==='sword');
  assert.deepEqual({count:sword.count,stored:sword.stored,rank:sword.rank,equipped:sword.equipped},{count:3,stored:2,rank:2,equipped:true});
  assert.equal(sword.name,'Стальной клинок +2');
  assert.deepEqual(inventoryRows(s,{category:'equipped'}).map(r=>r.id),['sword']);
  assert.deepEqual(inventoryRows(s,{category:'weapon',search:'ЛЕДЯНАЯ'}).map(r=>r.id),['frost']);
  assert.equal(inventoryRows(s,{category:'material',search:'ключ'})[0].id,'key');
  assert.deepEqual(inventoryRows(s,{category:'armor'}),[]);
  assert.equal(rows[0].id,'frost'); // rarity desc
  const quantities=inventoryRows(s,{sort:'quantity'}).map(r=>r.count);
  assert.deepEqual(quantities,[...quantities].sort((a,b)=>b-a));
  assert.equal(JSON.stringify(s),before);
});

test('gear preview uses effective engine stats and enhancement ranks, does not equip or heal',()=>{
  const s=hero();s.inventory.sword=1;s.inventory.bloodfang=1;s.enhancements.sword=2;
  assert.ok(E.equip(s,'sword'));s.hp-=15;
  const before=JSON.stringify(s),preview=compareGear(s,'bloodfang');
  assert.equal(preview.slot,'weapon');assert.equal(preview.currentId,'sword');assert.equal(preview.removing,false);
  assert.equal(preview.stats.find(r=>r.key==='atk').delta,0); // Sword +4 plus two levels +6 vs bloodfang +10
  assert.deepEqual(preview.special.find(r=>r.label==='Лечение при попадании'),{label:'Лечение при попадании',unit:' HP',before:0,after:3,delta:3});
  const removing=compareGear(s,'sword');
  assert.equal(removing.removing,true);assert.equal(removing.stats.find(r=>r.key==='atk').delta,-10);
  assert.equal(compareGear(s,'potion'),null);assert.equal(compareGear(s,'armor'),null);
  assert.equal(JSON.stringify(s),before);
  const expected=preview.stats.map(r=>r.after);
  assert.ok(dispatch(s,'bloodfang'));assert.deepEqual(Object.values(E.stats(s)),expected);
  assert.equal(s.inventory.sword,1);assert.equal(s.inventory.bloodfang,1);
});

test('engine gates and chapter/combat restrictions are mirrored and revalidated on dispatch',()=>{
  const s=hero();s.inventory.sword=1;s.inventory.ember_staff=1;s.inventory.sentinel_halberd=1;
  assert.equal(inventoryAction(s,'ember_staff').enabled,false);assert.equal(compareGear(s,'ember_staff'),null);
  assert.equal(inventoryAction(s,'sentinel_halberd').enabled,false);
  assert.equal(dispatch(s,'sentinel_halberd'),false);
  let fnCalls=0;assert.equal(runInventoryAction(s,'missing',{perform:()=>++fnCalls,fight:()=>++fnCalls}),false);assert.equal(fnCalls,0);
  assert.ok(dispatch(s,'sword'));assert.equal(inventoryAction(s,'sword').kind,'unequip');
  assert.ok(dispatch(s,'sword'));assert.equal(s.equip.weapon,null);assert.equal(s.inventory.sword,1);
  s.combat=s.floor.objects.find(o=>o.kind==='enemy').id;
  assert.equal(inventoryAction(s,'sword').enabled,false);assert.equal(dispatch(s,'sword'),false);
  s.combat=null;s.won=true;
  assert.equal(inventoryAction(s,'potion').enabled,false);assert.equal(inventoryAction(s,'sword').enabled,false);
});

test('consumable use is a normal engine action outside combat, battle handler within combat',()=>{
  const s=hero(),n=s.inventory.potion;
  assert.equal(inventoryAction(s,'potion').enabled,false);assert.equal(dispatch(s,'potion'),false);
  s.hp=10;assert.equal(inventoryAction(s,'potion').kind,'use');
  let kinds=[];
  assert.ok(dispatch(s,'potion',{perform:(fn,kind,id)=>{kinds.push([kind,id]);return fn()},fight:()=>assert.fail('wrong dispatch')}));
  assert.deepEqual(kinds,[['use','potion']]);assert.equal(s.inventory.potion,n-1);
  assert.equal(inventoryAction(s,'herb').kind,null);
  s.inventory.ward=1;assert.equal(inventoryAction(s,'ward').enabled,false);
  const enemy=s.floor.objects.find(o=>o.kind==='enemy');
  s.combat=enemy.id;s.hp=10;
  let fights=0;const quantity=s.inventory.potion;const oldTurn=enemy.turn;
  assert.equal(inventoryAction(s,'potion').kind,'fight');
  assert.ok(dispatch(s,'potion',{fight:id=>{fights++;assert.equal(id,'potion');return E.fight(s,id,()=>.5)},
    perform:()=>assert.fail('would bypass combat turn')}));
  assert.equal(fights,1);assert.equal(E.quantity(s,'potion'),quantity-1);assert.equal(enemy.turn,oldTurn+1);
});

test('normal equip and consume save roundtrip; no new fields or duplication; PWA paths allowed',()=>{
  const s=hero(),keys=Object.keys(s).sort();
  s.inventory.armor=1;assert.ok(dispatch(s,'armor'));s.hp=5;assert.ok(dispatch(s,'potion'));
  assert.deepEqual(Object.keys(s).sort(),keys);
  assert.deepEqual(E.decodeSave(JSON.stringify(s)),s);
  assert.equal(publicShellPath('/inventory.mjs'),true);assert.equal(publicShellPath('/inventory.css'),true);
});
