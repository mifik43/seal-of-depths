import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {MOBILE_SCHEMES,isMobileScheme,joystickVector,combineMovement,mobilePhase,primaryCombatAction,mobileLayoutQuery} from '../web/mobile-play.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
test('mobile settings expose three distinct schemes and reject unknown preferences',()=>{
 assert.deepEqual(MOBILE_SCHEMES,['joystick','buttons','steps']);
 assert.equal(isMobileScheme('steps'),true);assert.equal(isMobileScheme('unknown'),false);
});
test('analog stick has dead zone, proportional travel and bounded diagonal magnitude',()=>{
 assert.deepEqual(joystickVector(2,2,40),{forward:0,strafe:0,x:0,y:0});
 assert.deepEqual(joystickVector(1,1,0),{forward:0,strafe:0,x:0,y:0});
 const forward=joystickVector(0,-40,40);assert.equal(forward.forward,1);assert.equal(forward.strafe,0);
 const half=joystickVector(0,-20,40);assert.ok(half.forward>0&&half.forward<1);
 const diag=joystickVector(100,-100,40);assert.ok(Math.abs(Math.hypot(diag.forward,diag.strafe)-1)<1e-10);
 const combined=combineMovement(1,1,{forward:1,strafe:1});assert.ok(Math.abs(Math.hypot(combined.forward,combined.strafe)-1)<1e-10);
 assert.deepEqual(combineMovement(1,0,{forward:-1,strafe:0}),{forward:0,strafe:0});
});
test('one dock selects authoritative battle, finish, walking and town modes',()=>{
 assert.equal(mobilePhase({combat:true}),'battle');assert.equal(mobilePhase({animating:true}),'transition');
 assert.equal(mobilePhase({won:true}),'won');assert.equal(mobilePhase({town:true}),'town');assert.equal(mobilePhase({}),'walk');
 assert.equal(primaryCombatAction('potion'),true);assert.equal(primaryCombatAction('retreat'),true);assert.equal(primaryCombatAction('ether'),false);
});
test('mobile viewport includes actual docking targets and public offline shell only',()=>{
 const html=readFileSync(new URL('../web/index.html',import.meta.url),'utf8'),css=readFileSync(new URL('../web/mobile-play.css',import.meta.url),'utf8');
 for(const id of ['mobile-stage','mobile-battle','mobile-walking','mobile-joystick','mobile-scheme','mobile-quick-slot','mobile-level-slot','mobile-inventory-slot','mobile-sheet'])assert.ok(html.includes('id="'+id+'"'),id);
 assert.match(css,/100dvh/);assert.match(css,/orientation:landscape/);assert.match(css,/min-height:44px/);assert.match(mobileLayoutQuery,/max-height:550px/);
 assert.equal(publicShellPath('/mobile-play.css'),true);assert.equal(publicShellPath('/mobile-play.mjs'),true);assert.equal(publicShellPath('/online.mjs'),false);
});
