import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {EXPANDED_ITEMS,EXPANDED_RECIPES,EXPANDED_PERKS,EFFECT_FIELDS} from '../web/gear-progression.mjs';
const go=(s,o)=>{s.x=o.x;s.y=o.y;E.reveal(s)};
function hero(classId='warrior',level=12,depth=4,rules='classic',talent='fury'){
 const s=E.createHero({name:'Тестовый герой',race:'human',classId,talent,rules,seed:42});
 s.level=level;s.depth=depth;s.floor=E.makeFloor(s.seed,depth);s.heading=E.initialHeading(s);E.reveal(s);
 s.points=30;s.gold=2000;const t=E.stats(s);s.hp=t.hp;s.mp=t.mp;return s
}
function enemy(s){const o=s.floor.objects.find(o=>o.kind==='enemy'&&!o.elite);o.hp=999;o.maxHp=999;o.atk=1;o.def=0;s.combat=o.id;return o}
function acquire(s,id){s.inventory[id]=1;assert.equal(E.equip(s,id),true)}
function learn(s,...ids){for(const id of ids)assert.equal(E.learn(s,id),true,id)}
function decoded(s){return E.decodeSave(JSON.stringify(s))}
const shop=s=>s.floor.objects.find(o=>o.kind==='shop'), altar=s=>s.floor.objects.find(o=>o.kind==='altar');

test('27 new items and recipes have valid gates, exact materials and balanced non-profitable resale',()=>{
 assert.equal(Object.keys(EXPANDED_ITEMS).length,27);
 assert.equal(EXPANDED_RECIPES.length,27);
 assert.equal(new Set(E.RECIPES.map(r=>r.id)).size,E.RECIPES.length);
 assert.equal(Object.keys(EXPANDED_PERKS).length,19);
 for(const [id,it] of Object.entries(EXPANDED_ITEMS)){
  assert.ok(E.ITEMS[id]===it);
  assert.ok(['weapon','armor','charm','consumable'].includes(it.type));
  assert.ok(['common','uncommon','rare','epic','legendary'].includes(it.rarity));
  assert.ok(Number.isInteger(it.price)&&it.price>0);
  assert.ok(Number.isInteger(it.minLevel)&&it.minLevel>=1&&it.minLevel<=50);
  assert.ok(Number.isInteger(it.minDepth)&&it.minDepth>=1&&it.minDepth<=6);
  assert.ok(!it.classes||it.classes.every(k=>Object.hasOwn(E.CLASSES,k)));
  for(const [k,n] of Object.entries(it.effects||{}))assert.ok(EFFECT_FIELDS.includes(k)&&Number.isInteger(n)&&n>=0);
  const rec=EXPANDED_RECIPES.find(r=>r.id===id);assert.ok(rec);
  const materialCost=Object.entries(rec.need).reduce((v,[k,n])=>{
   assert.equal(E.ITEMS[k].type,'material');assert.ok(Number.isInteger(n)&&n>0);
   return v+Math.ceil(E.ITEMS[k].price*.85)*n
  },0);
  assert.ok(rec.count*E.sellPrice(id)<=materialCost,id+' must not print gold');
 }
 // Legacy potion recipes used to create gold by buying and reselling ingredients.
 for(const id of ['potion','ward','greater']){
  const rec=E.RECIPES.find(r=>r.id===id);
  assert.ok(rec.count*E.sellPrice(id)<=Object.entries(rec.need).reduce((v,[k,n])=>v+Math.ceil(E.ITEMS[k].price*.85)*n,0))
 }
 assert.equal(E.sellPrice('sword'),14)
});

test('each new class item is gated and every recipe works in dungeon and city without duplication',()=>{
 for(const r of EXPANDED_RECIPES){
  const it=E.ITEMS[r.id],cls=it.classes?.[0]||'warrior';
  let s=hero(cls,it.minLevel,it.minDepth);
  s.inventory={...r.need};
  assert.equal(E.recipeAccess(s,r.id).ok,true,r.id);
  go(s,altar(s));
  assert.equal(E.craft(s,r.id),true,r.id);
  assert.equal(E.quantity(s,r.id),r.count);
  assert.ok(Object.keys(r.need).every(k=>E.quantity(s,k)===0));
  assert.equal(E.craft(s,r.id),false);
  if(it.type!=='consumable'){assert.equal(E.equip(s,r.id),true);assert.equal(s.equip[it.type],r.id)}
  s=hero(cls,it.minLevel,it.minDepth);s.inventory={...r.need};
  assert.equal(E.townCraft(s,r.id),true,r.id);assert.equal(E.quantity(s,r.id),r.count);
  assert.equal(E.townCraft(s,r.id),false);
  if(it.classes){let other=hero(Object.keys(E.CLASSES).find(k=>k!==cls));other.inventory={...r.need,[r.id]:1};assert.equal(E.recipeAccess(other,r.id).ok,false);assert.equal(E.townCraft(other,r.id),false);assert.equal(E.equip(other,r.id),false)}
  if(it.minLevel>1){let low=hero(cls,it.minLevel-1,it.minDepth);low.inventory={...r.need};assert.equal(E.townCraft(low,r.id),false);assert.deepEqual(low.inventory,r.need)}
  if(it.minDepth>1){let shallow=hero(cls,it.minLevel,it.minDepth-1);shallow.inventory={...r.need};assert.equal(E.townCraft(shallow,r.id),false);assert.deepEqual(shallow.inventory,r.need)}
 }
});

test('city/dungeon markets sell only eligible class goods, and price matches real balance',()=>{
 const s=hero('mage',2,1);const stock=E.townStock(s);
 assert.ok(stock.includes('ember_staff')&&stock.includes('linen_robe')&&stock.includes('tonic'));
 assert.ok(!stock.includes('hunter_bow')&&!stock.includes('starforge_staff')&&!stock.includes('greater_ether'));
 const gold=s.gold;assert.equal(E.townBuy(s,'hunter_bow'),false);assert.equal(s.gold,gold);
 assert.equal(E.townBuy(s,'ember_staff'),true);assert.equal(s.gold,gold-E.townPrice(s,'ember_staff'));
 assert.equal(E.equip(s,'ember_staff'),true);assert.equal(E.townSell(s,'ember_staff'),false);
 assert.equal(E.equip(s,'ember_staff'),true);assert.equal(E.townSell(s,'ember_staff'),true);
 assert.equal(s.gold,gold-E.townPrice(s,'ember_staff')+E.sellPrice('ember_staff'));
 go(s,shop(s));assert.equal(E.buy(s,'iron_maul'),false);assert.equal(E.buy(s,'ember_staff'),true);assert.equal(E.buy(s,'lumen_staff'),false);
 assert.equal(E.sell(s,'ember_staff'),true);assert.equal(E.sell(s,'__proto__'),false)
});

test('five new branches have real shared point spending and class/level gates; legacy skills remain free of new gates',()=>{
 for(const [cls,chain] of Object.entries({
  warrior:['strength','warrior_drill','warrior_breaker','warrior_banner'],
  mage:['focus','mage_attune','mage_scribe','mage_surge'],
  ranger:['strength','precision','ranger_awareness','ranger_wayfarer','ranger_exploit'],
  cleric:['vigor','cleric_mercy','cleric_luminous','cleric_salvation']
 })){
  const s=hero(cls,12,4),points=s.points;assert.equal(E.learn(s,chain.at(-1)),false);assert.equal(s.points,points);
  learn(s,...chain);assert.equal(s.points,points-chain.length);assert.equal(E.learn(s,chain.at(-1)),false);
  let other=hero(Object.keys(E.CLASSES).find(k=>k!==cls));assert.equal(E.learn(other,chain.at(-1)),false);
  const low=hero(cls,1,1);assert.equal(E.learn(low,chain.at(-1)),false)
 }
 const s=hero('warrior',12,4);learn(s,'survival','herbalist','expedition');
 assert.equal(E.gearEffects(s).trapReduction,25);
 const o=enemy(s);assert.equal(E.learn(s,'strength'),false);assert.equal(E.learn(s,'constructor'),false)
});

test('mage costs, damage boosts, victory mana and warrior defense recovery match UI values',()=>{
 const mage=hero('mage',12,4,'classic','wisdom');learn(mage,'focus','mage_attune','mage_scribe','mage_surge');acquire(mage,'lumen_staff');acquire(mage,'scribe_amulet');
 assert.equal(E.skillCost(mage),4);assert.equal(E.signatureCost(mage),8);assert.equal(E.gearEffects(mage).skillDamage,15);
 const o=enemy(mage),mp=mage.mp,events=[];
 assert.equal(E.fight(mage,'skill',()=>.5,events),true);assert.equal(mage.mp,mp-4);
 // The test opponent is an ice creature: the established mastery bonus
 // applies first, then the new +25% fire vulnerability.
 assert.equal(E.attackSchool(mage,o,'skill').multiplier,125);
 const expected=Math.round(Math.round(Math.max(4,Math.round(E.stats(mage).atk*1.65)+6)*1.15)*1.25);
 assert.equal(events[0].damage,expected);
 o.hp=1;const before=mage.mp;mage.xp=0;
 assert.equal(E.fight(mage,'attack',()=>.5),true);
 assert.equal(mage.mp,Math.min(E.stats(mage).mp,before+7));
 const fighter=hero('warrior');learn(fighter,'strength','warrior_drill','warrior_breaker','warrior_banner');enemy(fighter);
 fighter.hp=15;fighter.mp=0;assert.deepEqual(E.guardRecovery(fighter),{hp:4,mp:8});
 assert.equal(E.fight(fighter,'guard',()=>.5),true);assert.equal(fighter.mp,8);assert.equal(fighter.hp,18)
});

test('ranger d20 crit cap, classic critical chance and physical damage bonuses take effect',()=>{
 const r=hero('ranger',12,4,'d20');learn(r,'strength','precision','ranger_awareness');acquire(r,'rift_bow');
 const o=enemy(r);assert.equal(E.combatProfile(r,o).critAt,16);
 const classic=hero('ranger');learn(classic,'strength','precision','ranger_awareness','ranger_wayfarer','ranger_exploit');acquire(classic,'moon_bow');
 const e=enemy(classic);const events=[];
 assert.equal(E.fight(classic,'attack',()=>.39,events),true);assert.equal(events[0].critical,true);
 const expected=Math.round(Math.round(Math.max(2,E.stats(classic).atk+Math.floor(.39*5))*1.18)*1.6);
 assert.equal(events[0].damage,expected)
});

test('cleric healing effects, resource potions and one response per successful combat use',()=>{
 const s=hero('cleric');learn(s,'vigor','cleric_mercy','cleric_luminous','cleric_salvation','survival','herbalist');acquire(s,'oath_mace');acquire(s,'votive_charm');
 s.hp=10;s.mp=0;s.inventory.tonic=2;
 assert.equal(E.canUse(s,'tonic'),true);assert.equal(E.use(s,'tonic'),true);
 assert.equal(E.quantity(s,'tonic'),1);assert.equal(s.hp,44);assert.equal(s.mp,16);
 const o=enemy(s);s.hp=10;s.mp=E.stats(s).mp;
 assert.equal(E.fight(s,'skill',()=>.5),true);assert.equal(s.hp,30); // 12 + 6 + 3, then one enemy HP damage
 s.hp=20;s.mp=0;const oldTurn=o.turn;
 assert.equal(E.fight(s,'tonic',()=>.5),true);assert.equal(E.quantity(s,'tonic'),0);assert.equal(s.hp,53);assert.equal(s.mp,16);assert.equal(o.turn,oldTurn+1);
 s.inventory.greater_ether=1;s.mp=0;s.hp=20;assert.equal(E.fight(s,'greater_ether',()=>.5),true);assert.equal(s.hp,19);assert.equal(s.mp,42);
 s.hp=E.stats(s).hp;s.mp=E.stats(s).mp;s.inventory.aurora_tonic=1;assert.equal(E.fight(s,'aurora_tonic',()=>.5),false);assert.equal(E.quantity(s,'aurora_tonic'),1)
});

test('new save constraints reject impossible gear, perk prerequisites, duplicates and invalid quantities',()=>{
 const s=hero('warrior',12,4,'d20');
 learn(s,'strength','precision','reaper','vigor','bulwark','bastion','focus','rune','channel','warrior_drill','warrior_breaker','warrior_banner','survival','herbalist','expedition');
 acquire(s,'dawnaxt');acquire(s,'rune_plate');acquire(s,'valor_badge');s.inventory.aurora_tonic=1;
 assert.ok(decoded(s));assert.deepEqual(decoded(s).perks,s.perks);assert.deepEqual(decoded(s).equip,s.equip);
 const invalid=fn=>{const c=structuredClone(s);fn(c);assert.equal(decoded(c),null)};
 invalid(c=>c.perks.push('warrior_drill'));
 invalid(c=>c.perks=c.perks.filter(id=>id!=='strength'));
 invalid(c=>{c.level=2});
 invalid(c=>{c.inventory.lumen_staff=1});
 invalid(c=>{c.inventory.dawnaxt=1000});
 invalid(c=>{c.equip.weapon='rune_plate'});
 invalid(c=>{c.perks.push('mage_attune')});
 invalid(c=>{c.inventory=true});
 assert.ok(decoded(hero('mage',2,1)));
});
