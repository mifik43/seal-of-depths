import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {homeOf,patrolArea,patrolSafeCell,patrolPose,PATROL_GLIDE} from '../web/patrol.mjs';
import {interactionSnapshot,interactionOutcome,interactionFrame,INTERACTION_MS} from '../web/interaction-effects.mjs';
const hero=(seed=123)=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed});
function position(s){
 const e=s.floor.objects.find(o=>o.kind==='enemy'&&patrolArea(s.floor,o,E.secretLocations(s)).size>=3);if(!e)return false;
 const a=[...patrolArea(s.floor,e,E.secretLocations(s)).keys()].map(v=>v.split(',').map(Number)).find(([x,y])=>Math.abs(x-e.x)+Math.abs(y-e.y)>=2&&!E.at(s,x,y)&&!E.secretAt(s,x,y)&&!patrolSafeCell(x,y));
 if(!a)return false;[s.x,s.y]=a;E.reveal(s);return e;
}
test('patrols move physically, one cell at a time; save survives, secrets and home IDs never change',()=>{
 let actualMoves=0,encounters=0;
 for(let seed=1;seed<=45;seed++){
  const s=hero(seed);if(!position(s))continue;
  const secrets=JSON.stringify(E.secretLocations(s)),layout=new Map(s.floor.objects.map(o=>[o.id,homeOf(o)]));
  for(let i=0;i<20&&!s.combat;i++){
   const r=E.advancePatrols(s);actualMoves+=r.moving.length;if(r.engage)encounters++;
   for(const m of r.moving){assert.equal(Math.abs(m.x-m.fromX)+Math.abs(m.y-m.fromY),1);assert.ok(s.floor.tiles[m.y][m.x]);assert.ok(!patrolSafeCell(m.x,m.y));assert.ok(!E.secretAt(s,m.x,m.y));assert.notDeepEqual([m.x,m.y],[s.x,s.y]);const o=s.floor.objects.find(o=>o.id===m.id);assert.equal(o.x,m.x);assert.equal(o.y,m.y);assert.ok(patrolArea(s.floor,o,E.secretLocations(s)).has(m.x+','+m.y))}
   const living=s.floor.objects.filter(o=>!o.dead&&['enemy','boss'].includes(o.kind));assert.equal(new Set(living.map(o=>o.x+','+o.y)).size,living.length);
   for(const o of s.floor.objects){assert.deepEqual(homeOf(o),layout.get(o.id));if(o.kind==='boss')assert.deepEqual({x:o.x,y:o.y},homeOf(o))}
   assert.equal(JSON.stringify(E.secretLocations(s)),secrets);
   const restored=E.decodeSave(JSON.stringify(s));assert.ok(restored,'relocated save rejected');assert.equal(restored.floor.patrolTick,s.floor.patrolTick);assert.deepEqual(restored.floor.objects.map(o=>[o.id,o.x,o.y]),s.floor.objects.map(o=>[o.id,o.x,o.y]));
  }
 }
 assert.ok(actualMoves>40);assert.ok(encounters>0);
});
test('camp and service tiles are safe, bosses stationary, no world tick during battle',()=>{
 const s=hero();let before=s.floor.objects.map(o=>[o.id,o.x,o.y]);assert.deepEqual(E.advancePatrols(s).moving,[]);assert.deepEqual(s.floor.objects.map(o=>[o.id,o.x,o.y]),before);
 for(let kind of ['shop','altar','shrine','cache','exit']){const o=s.floor.objects.find(o=>o.kind===kind);s.x=o.x;s.y=o.y;assert.deepEqual(E.advancePatrols(s).moving,[]);assert.equal(s.combat,null)}
 const e=s.floor.objects.find(o=>o.kind==='enemy');s.combat=e.id;let tick=s.floor.patrolTick;assert.deepEqual(E.advancePatrols(s),{moving:[],engage:null});assert.equal(s.floor.patrolTick,tick)
});
test('patrol import rejects out-of-range ticks, walls, moved boss and enemy on hero/other spawn',()=>{
 const s=hero();assert.ok(position(s));E.advancePatrols(s);const raw=structuredClone(s);raw.combat=null;
 const bad=(fn)=>{let r=structuredClone(raw);fn(r);assert.equal(E.decodeSave(JSON.stringify(r)),null)};
 bad(r=>r.floor.patrolTick=1e9);bad(r=>{let e=r.floor.objects.find(o=>o.kind==='enemy');e.x=0;e.y=0});
 bad(r=>{let e=r.floor.objects.find(o=>o.kind==='boss');e.x=1;e.y=1});
 bad(r=>{let e=r.floor.objects.find(o=>o.kind==='enemy');e.x=r.x;e.y=r.y});
 bad(r=>{let e=r.floor.objects.find(o=>o.kind==='enemy'),o=r.floor.objects.find(o=>o.kind==='altar');e.x=o.x;e.y=o.y});
});
test('position interpolation honors exact endpoints and stride bounds',()=>{
 const m={fromX:2,fromY:3,x:3,y:3,start:100,alert:true};assert.deepEqual(patrolPose(m,100),{x:2,y:3,walk:0,progress:0,alert:true});
 const half=patrolPose(m,100+PATROL_GLIDE/2);assert.equal(half.x,2.5);assert.equal(half.y,3);assert.equal(patrolPose(m,100+PATROL_GLIDE).x,3);assert.equal(patrolPose(m,100+PATROL_GLIDE).walk,0)
});
test('trade animation outcome uses actual signed money and inventory deltas, no second mutation',()=>{
 let s=hero(),o=s.floor.objects.find(o=>o.kind==='shop');s.x=o.x;s.y=o.y;const b=interactionSnapshot(s),price=E.buyPrice(s,'potion');assert.ok(E.buy(s,'potion'));const result=interactionOutcome('buy','potion',b,s);assert.equal(result.gold,-price);assert.equal(result.delta,1);const after=JSON.stringify(s);assert.ok(interactionFrame(result,INTERACTION_MS/2).motion>0);assert.equal(interactionFrame(result,INTERACTION_MS).done,true);assert.equal(JSON.stringify(s),after);
 const old=interactionSnapshot(s);assert.ok(E.sell(s,'potion'));assert.equal(interactionOutcome('sell','potion',old,s).delta,-1);
});
test('craft ingredient consumption, blessing exact healing and rest remain truthful',()=>{
 let s=hero(),o=s.floor.objects.find(o=>o.kind==='altar');s.x=o.x;s.y=o.y;const b=interactionSnapshot(s);assert.ok(E.craft(s,'potion'));let r=interactionOutcome('craft','potion',b,s);assert.equal(r.delta,2);assert.deepEqual(r.deltas.find(v=>v.id==='herb'),{id:'herb',delta:-2});
 o=s.floor.objects.find(o=>o.kind==='shrine');s.x=o.x;s.y=o.y;s.hp-=9;s.mp-=3;const old=interactionSnapshot(s);assert.ok(E.interact(s,'shrine'));r=interactionOutcome('bless',null,old,s);assert.equal(r.hp,9);assert.equal(r.mp,3);assert.equal(E.interact(s,'shrine'),false);
});
