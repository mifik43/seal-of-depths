import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {clearSight,planPatrol,homeOf,patrolArea,patrolSafeCell,temperament} from '../web/patrol.mjs';
const world=(variant,opts={})=>{let e={id:'enemy-5-5',kind:'enemy',x:5,y:5,variant,dead:false,hp:20,maxHp:20,...opts};return {e,floor:{tiles:Array.from({length:16},(_,y)=>Array.from({length:16},(_,x)=>+(x>0&&x<15&&y>0&&y<15))),objects:[e]}}};
function tick(w,h,n){let r=planPatrol(w.floor,h,[],123,n);for(let m of r.moving){const e=w.floor.objects.find(o=>o.id===m.id);Object.assign(e,{x:m.x,y:m.y})}for(let a of r.updates)w.floor.objects.find(o=>o.id===a.id).patrolAlert=a.alert;return r}
test('aggressive: clear diagonal LOS and blocked corners; warnings precede pursuit',()=>{
 let w=world(1),h={x:8,y:8};assert.equal(temperament(w.e),'aggressive');assert.equal(clearSight(w.floor.tiles,w.e,h),true);
 w.floor.tiles[5][6]=0;assert.equal(clearSight(w.floor.tiles,w.e,h),false);assert.equal(tick(w,h,0).alerts.length,0);
 w=world(1);const r=tick(w,h,0);assert.deepEqual(r.alerts,[w.e.id]);assert.equal(r.engage,null);assert.equal(r.moving.length,0);assert.equal(w.e.patrolAlert,3);
 assert.equal(tick(w,h,1).moving.length,1);
});
test('aggressive can engage adjacent to hero outside leash, with no overlapping or teleporting',()=>{
 const w=world(1),h={x:12,y:5};assert.equal(patrolArea(w.floor,w.e).has('12,5'),false);
 assert.equal(tick(w,h,0).alerts.length,1);
 let engaged=false;
 for(let i=1;i<12;i++){let r=tick(w,h,i);assert.notDeepEqual([w.e.x,w.e.y],[h.x,h.y]);assert.ok(patrolArea(w.floor,w.e).has(w.e.x+','+w.e.y));for(let m of r.moving)assert.equal(Math.abs(m.x-m.fromX)+Math.abs(m.y-m.fromY),1);if(r.engage){engaged=true;assert.equal(Math.abs(w.e.x-h.x)+Math.abs(w.e.y-h.y),1);break}}
 assert.ok(engaged);
});
test('calm never initiates, territorial warns and only engages near its home',()=>{
 let calm=world(2),h={x:6,y:5};assert.equal(temperament(calm.e),'calm');
 for(let i=0;i<30;i++){const r=tick(calm,h,i);assert.equal(r.engage,null);assert.deepEqual(r.alerts,[]);assert.notDeepEqual([calm.e.x,calm.e.y],[h.x,h.y])}
 const w=world(0);assert.equal(temperament(w.e),'territorial');
 assert.deepEqual(tick(w,{x:10,y:5},0).alerts,[]);
 w.e.x=5;w.e.y=5;let r=tick(w,h,1);assert.equal(r.alerts.length,1);assert.equal(r.engage,null);
 r=tick(w,h,2);assert.equal(r.engage,w.e.id);
});
test('lost target returns to home without healing, safe service stops alert and boss never moves',()=>{
 let w=world(1),h={x:10,y:5};tick(w,h,0);tick(w,h,1);tick(w,h,2);assert.notDeepEqual([w.e.x,w.e.y],[5,5]);
 w.e.hp=9;h={x:11,y:11}; // beyond sight and range
 for(let i=3;i<15;i++){let r=tick(w,h,i);assert.equal(r.engage,null);if(w.e.x===5&&w.e.y===5)break}
 assert.deepEqual([w.e.x,w.e.y],[5,5]);assert.equal(w.e.hp,9);
 w=world(1);h={x:6,y:5};tick(w,h,0);w.floor.objects.push({id:'shop-6-5',kind:'shop',x:6,y:5});const r=tick(w,h,1);assert.equal(r.engage,null);assert.equal(w.e.patrolAlert,-1);assert.deepEqual(r.moving,[]);
 w=world(0,{id:'boss-5-5',kind:'boss'});assert.equal(tick(w,h,0).alerts.length,1);assert.equal(tick(w,h,1).engage,w.e.id);assert.deepEqual([w.e.x,w.e.y],[5,5]);
});
const hero=seed=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed});
function staged(s,mode){for(let e of s.floor.objects.filter(o=>o.kind==='enemy'&&temperament(o)===mode))for(let [dx,dy] of [[1,0],[0,1],[-1,0],[0,-1]]){let x=e.x+dx,y=e.y+dy;if(s.floor.tiles[y]?.[x]&&!patrolSafeCell(x,y)&&!E.at(s,x,y)&&!E.secretAt(s,x,y)&&mode!=='territorial'&&(!s.floor.objects.some(o=>o.kind!=='enemy'&&o.kind!=='boss'&&o.x===x&&o.y===y))){s.x=x;s.y=y;E.reveal(s);s.heading=E.HEADINGS.findIndex(h=>h.dx===-dx&&h.dy===-dy);return e}}throw Error('fixture')}
test('real generated engine: old save restored, warning persisted, attack and retreat preserve damage and reward',()=>{
 const s=hero(42),e=staged(s,'aggressive'),before=s.gold,hp=s.hp;
 // Existing 0.13 save without awareness fields migrates by seed/position, not reset.
 const initial=E.decodeSave(JSON.stringify(s));assert.ok(initial);let target=initial.floor.objects.find(o=>o.id===e.id);
 let warning=E.advancePatrols(initial);assert.ok(warning.alerts.includes(target.id));assert.equal(initial.combat,null);assert.equal(initial.hp,hp);
 let restored=E.decodeSave(JSON.stringify(initial));assert.ok(restored);assert.equal(restored.floor.objects.find(o=>o.id===target.id).patrolAlert,3);
 E.advancePatrols(restored);assert.ok(restored.combat);assert.equal(restored.hp,hp);
 let combat=E.currentEnemy(restored);combat.hp-=1;let wounded=combat.hp;assert.ok(E.fight(restored,'retreat'));assert.equal(combat.hp,wounded);assert.equal(combat.patrolAlert,0);assert.equal(restored.gold,before);
 assert.ok(E.decodeSave(JSON.stringify(restored)));
});
test('real calm collision explicitly defends, dead flags are never reset by patrol',()=>{
 const s=hero(123),e=staged(s,'calm');assert.equal(E.ahead(s).object.id,e.id);assert.ok(E.inspectAhead(s));assert.match(s.log[0],/Спокойный/);assert.ok(E.relativeStep(s,0));assert.equal(s.combat,e.id);
 // One kill reward. Set enemy to one HP for deterministic attack; use actual fight action.
 e.hp=1;assert.ok(E.fight(s,'attack',()=>.99));assert.equal(e.dead,true);assert.equal(s.combat,null);
 const gold=s.gold,kills=s.kills;for(let i=0;i<8;i++){if(s.combat)E.fight(s,'retreat');E.advancePatrols(s)}
 assert.equal(e.dead,true);assert.equal(e.hp,0);assert.equal(s.gold,gold);assert.equal(s.kills,kills);
 assert.ok(E.decodeSave(JSON.stringify(s)));
});
