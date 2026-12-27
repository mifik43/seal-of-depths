import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {createPace,planPace,finishPace,restPace} from '../web/motion.mjs';
test('walk accelerates and sprint is faster but only actual motion consumes stamina',()=>{
 let p=createPace();const a=planPace(p,.05,{moving:true,sprint:false}),b=planPace(p,.05,{moving:true,sprint:true});assert.ok(a.speed>0&&a.speed<2.55);assert.ok(b.speed>a.speed);
 p=finishPace(b,.05,0);assert.equal(p.stamina,100);
 p=finishPace(b,.05,.15);assert.ok(p.stamina<100);assert.ok(p.bob>0);assert.equal(p.footstep,false);
});
test('stamina is bounded, exhausted sprint disabled, rest restores it and footsteps use distance',()=>{
 let p=createPace(1);for(let i=0;i<20;i++){p=planPace(p,.065,{moving:true,sprint:true});p=finishPace(p,.065,.1)}assert.ok(p.exhausted&&p.stamina>=0);assert.equal(planPace(p,.05,{moving:true,sprint:true}).running,false);
 for(let i=0;i<20;i++)p=restPace(p,.5);assert.equal(p.stamina,100);assert.equal(planPace(p,.05,{moving:true,sprint:true}).running,true);
 p=createPace();let count=0;for(let i=0;i<20;i++){p=finishPace(planPace(p,.05,{moving:true}),.05,.1);if(p.footstep)count++}assert.equal(count,3);
});
test('saved stamina is backwards compatible, clamped validation and resting at camp restores it',()=>{
 let s=E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:42});assert.equal(s.stamina,100);delete s.stamina;assert.equal(E.decodeSave(JSON.stringify(s)).stamina,100);s.stamina=37;assert.equal(E.decodeSave(JSON.stringify(s)).stamina,37);assert.ok(E.rest(s));assert.equal(s.stamina,100);s.stamina=-1;assert.equal(E.decodeSave(JSON.stringify(s)),null);s.stamina=101;assert.equal(E.decodeSave(JSON.stringify(s)),null);
});
