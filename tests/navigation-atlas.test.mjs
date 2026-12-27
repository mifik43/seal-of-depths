import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {advanceCamera,centered,canOccupy,cameraLook,movementVector,headingFor} from '../web/navigation.mjs';
const tiles=[[0,0,0,0,0],[0,1,1,1,0],[0,1,1,1,0],[0,1,1,1,0],[0,0,0,0,0]];
const pose=(x=1.5,y=1.5,angle=0)=>({x,y,angle,pitch:0});
const hero=(background='wanderer')=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',background,seed:123});
test('free movement is continuous, diagonal normalized, yaw wraps and pitch bounded',()=>{
 const r=advanceCamera(tiles,pose(),1,0,.04);assert.ok(r.pose.x>1.5&&r.pose.x<2);assert.equal(r.pose.y,1.5);
 const v=movementVector(.3,1,1);assert.ok(Math.abs(Math.hypot(v.x,v.y)-1)<1e-10);
 const p=cameraLook(pose(),400,400);assert.equal(p.pitch,-.2);assert.ok(p.angle>0&&p.angle<Math.PI*2);assert.equal(headingFor(Math.PI*1.95),0);
});
test('physics radius prevents wall walking, slides along free axes, and caps long frame',()=>{
 let p=pose(),cross=0;for(let i=0;i<100;i++){p=advanceCamera(tiles,p,1,0,.06,{enter(){cross++;return true}}).pose;assert.ok(canOccupy(tiles,p.x,p.y))}
 assert.ok(p.x<3.84);assert.equal(cross,2);
 const a=advanceCamera(tiles,pose(),1,0,100,{speed:4.4});assert.ok(a.pose.x<1.8);
 const z=advanceCamera(tiles,pose(3.82,1.5),1,1,.065);assert.ok(z.pose.y>1.5);assert.ok(z.pose.x<3.84);
});
test('each authoritative cell crossing is adjacent and cannot skip a trap or encounter',()=>{
 let p=pose(1.95,1.5),calls=[];let result=advanceCamera(tiles,p,1,0,.065,{enter(dx,dy){calls.push([dx,dy]);return false}});
 assert.deepEqual(calls,[[1,0]]);assert.ok(result.stopped);assert.equal(Math.floor(result.pose.x),1);
 calls=[];result=advanceCamera(tiles,p,1,0,.065,{enter(dx,dy){calls.push([dx,dy]);return {allow:true,stop:true}}});assert.deepEqual(calls,[[1,0]]);assert.ok(result.changed&&result.stopped);assert.equal(Math.floor(result.pose.x),2);
});
test('real generated maps stay collision-safe during 1,000 deterministic steps',()=>{
 let s=hero(),p=centered(s);for(let i=0;i<1000;i++){p={...p,angle:(i*.137)%(2*Math.PI)};const r=advanceCamera(s.floor.tiles,p,1,i%3===0?1:0,.05,{enter(dx,dy){if(E.at(s,s.x+dx,s.y+dy)?.kind==='trap')return false;if(!E.move(s,dx,dy))return false;if(s.combat){E.fight(s,'retreat');return false}return true}});p=r.pose;assert.ok(canOccupy(s.floor.tiles,p.x,p.y));assert.equal(Math.floor(p.x),s.x);assert.equal(Math.floor(p.y),s.y)}
});
test('six backgrounds grant meaningful initial gear, classic unaffected by stats, legacy migrates',()=>{
 for(const id of Object.keys(E.BACKGROUNDS)){const s=hero(id);assert.equal(E.decodeSave(JSON.stringify(s)).background,id);if(id==='wanderer')continue;const bg=E.BACKGROUNDS[id];assert.equal(E.abilities(s)[bg.ability],Math.min(20,E.abilities(hero())[bg.ability]+1));if(bg.gold)assert.equal(s.gold,38+bg.gold);for(const [item,n] of Object.entries(bg.items||{}))assert.equal(E.quantity(s,item),E.quantity(hero(),item)+n)}
 const old=hero();delete old.background;delete old.atlas;assert.equal(E.decodeSave(JSON.stringify(old)).background,'wanderer');old.background='__proto__';assert.equal(E.decodeSave(JSON.stringify(old)),null);
});
test('atlas requires exploration and boss, rewards strictly once and persists',()=>{
 const s=hero();assert.equal(E.claimAtlas(s),false);s.floor.seen=s.floor.tiles.flatMap((row,y)=>row.map((_,x)=>x+','+y));assert.equal(E.claimAtlas(s),false);const boss=s.floor.objects.find(o=>o.kind==='boss');boss.dead=true;boss.hp=0;const gold=s.gold;assert.equal(E.claimAtlas(s),true);assert.ok(s.gold>gold);assert.equal(E.claimAtlas(s),false);assert.deepEqual(E.decodeSave(JSON.stringify(s)).atlas,[1]);s.atlas.push(1);assert.equal(E.decodeSave(JSON.stringify(s)),null);
});
