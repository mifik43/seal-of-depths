import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {PROFESSION_ITEMS,PROFESSION_RECIPES} from '../web/professions.mjs';
const hero=()=>E.createHero({name:'Ученик',seed:42,race:'human',classId:'warrior',talent:'fury'});
function go(s,depth){s.depth=depth;s.floor=E.makeFloor(s.seed,depth);s.x=s.y=1;s.heading=E.initialHeading(s);E.reveal(s)}
const raw=s=>JSON.stringify(s);
test('each apprenticeship requires resource payment, supervised crafting, and a regional master',()=>{
 for(const [id,d] of Object.entries(E.PROFESSIONS)){
  const s=hero(),[intro,practice,master]=d.stages;
  const before=raw(s);
  assert.equal(E.claimProfession(s,id,'harbor','merchant'),false);
  assert.equal(raw(s),before);
  s.inventory={...intro.need};
  assert.equal(E.claimProfession(s,id,intro.city,intro.npc),true);
  assert.equal(E.professionStatus(s,id).rank,1);
  assert.deepEqual(s.inventory,{});
  assert.equal(E.claimProfession(s,id,intro.city,intro.npc),false);
  const rec=E.RECIPES.find(r=>r.id===practice.recipe);
  s.inventory={[rec.id]:1};assert.equal(E.claimProfession(s,id,practice.city,practice.npc),false);
  assert.equal(E.practiceProfession(s,id,practice.city,practice.npc),false);
  s.inventory={...rec.need};
  assert.equal(E.townCraft(s,rec.id),true);assert.equal(E.professionStatus(s,id).practice,false);
  Object.assign(s.inventory,rec.need);
  assert.equal(E.practiceProfession(s,id,practice.city,practice.npc),true);
  assert.equal(E.quantity(s,rec.id),2*rec.count);
  assert.equal(E.practiceProfession(s,id,practice.city,practice.npc),false);
  assert.ok(E.decodeSave(raw(s)));
  assert.equal(E.claimProfession(s,id,practice.city,practice.npc),true);
  assert.equal(E.professionStatus(s,id).rank,2);
  assert.equal(E.practiceProfession(s,id,master.city,master.npc),false);
  go(s,E.CITIES[master.city].unlock);
  assert.equal(E.cityVisit(s,master.city),true);
  const pro=E.RECIPES.find(r=>r.id===master.recipe);
  s.inventory={...pro.need};
  assert.equal(E.recipeAccess(s,pro.id).ok,true);
  assert.equal(E.recipeAccess(s,d.recipes[1]).ok,false);
  const missing=raw(s);assert.equal(E.practiceProfession(s,id,master.city,'merchant'),false);assert.equal(raw(s),missing);
  assert.equal(E.practiceProfession(s,id,master.city,master.npc),true);
  assert.ok(E.decodeSave(raw(s)));
  assert.equal(E.claimProfession(s,id,master.city,master.npc),true);
  assert.equal(E.professionStatus(s,id).rank,3);
  assert.equal(E.claimProfession(s,id,master.city,master.npc),false);
  const bonus=E.RECIPES.find(r=>r.id===d.recipes[1]);
  if(s.depth< E.ITEMS[bonus.id].minDepth)go(s,E.ITEMS[bonus.id].minDepth);
  s.inventory={...bonus.need};assert.equal(E.townCraft(s,bonus.id),true);
  assert.equal(E.quantity(s,bonus.id),bonus.count);assert.ok(E.decodeSave(raw(s)));
 }
});
test('legacy saves and recipes remain valid, profession data is strictly bounded and gated',()=>{
 const s=hero();delete s.professions;
 const decoded=E.decodeSave(raw(s));assert.ok(decoded);assert.equal(E.professionStatus(decoded,'smithing').rank,0);
 assert.equal(E.recipeAccess(decoded,'sword').ok,true);assert.equal(E.recipeAccess(decoded,'craft_plate').ok,false);
 for(const mutate of [
  h=>h.professions=null,h=>h.professions.fake={rank:1,practice:false},h=>h.professions.smithing.rank=4,
  h=>h.professions.smithing.practice=true,h=>h.professions.smithing.rank=3,
  h=>h.professions.herbalism={rank:2,practice:true},h=>h.inventory.craft_plate=1
 ]){const h=hero();mutate(h);assert.equal(E.decodeSave(raw(h)),null)}
});
test('capacity, combat, wrong mentor and city do not consume resources or award rank',()=>{
 const s=hero();s.inventory={ore:2};assert.equal(E.claimProfession(s,'smithing','harbor','smith'),true);
 s.inventory={sword:999,ore:3};const b=raw(s);assert.equal(E.practiceProfession(s,'smithing','harbor','smith'),false);assert.equal(raw(s),b);
 s.inventory={ore:3};s.combat='busy';assert.equal(E.practiceProfession(s,'smithing','harbor','smith'),false);
 s.combat=null;s.x=2;assert.equal(E.practiceProfession(s,'smithing','harbor','smith'),false);
 assert.equal(E.quantity(s,'ore'),3);assert.equal(E.professionStatus(s,'invalid'),null);
});
test('professional recipes use real material cost and are unavailable to untrained heroes',()=>{
 const s=hero();go(s,6);
 for(const r of PROFESSION_RECIPES){
  const item=PROFESSION_ITEMS[r.id];assert.ok(item.noBuy);assert.ok(item.rank>=2);
  assert.ok(E.sellPrice(r.id)*r.count<=Object.entries(r.need).reduce((a,[id,n])=>a+Math.ceil(E.ITEMS[id].price*.85)*n,0));
  s.inventory={...r.need};assert.equal(E.townCraft(s,r.id),false);assert.deepEqual(s.inventory,r.need);
 }
});
