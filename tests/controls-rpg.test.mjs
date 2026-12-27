import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {cameraPose,interpolateCamera,castRay} from '../web/view.mjs';

const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
const constant=n=>()=>n;
const enemy=s=>{let e=s.floor.objects.find(o=>o.kind==='enemy'&&!o.elite);s.combat=e.id;return e};

test('camera moves smoothly between adjacent grid cells and turns shortest across wrap',()=>{
 const s=hero(),a=cameraPose(s),b={x:a.x+1,y:a.y,angle:Math.PI*1.5};
 const from={...a,angle:0};
 assert.deepEqual(interpolateCamera(from,b,0),from);
 const mid=interpolateCamera(from,b,.5);assert.equal(mid.x,a.x+.5);assert.ok(Math.abs(mid.angle+Math.PI/4)<1e-8);
 const end=interpolateCamera(from,b,1);assert.equal(end.x,b.x);assert.ok(Math.abs(Math.cos(end.angle)-Math.cos(b.angle))<1e-8);
 const h=E.HEADINGS[s.heading],c={x:a.x+h.dx,y:a.y+h.dy,angle:a.angle};
 for(let i=0;i<=10;i++){let p=interpolateCamera(a,c,i/10);assert.ok(s.floor.tiles[Math.floor(p.y)][Math.floor(p.x)]);assert.ok(castRay(s.floor.tiles,p.x,p.y,Math.cos(p.angle),Math.sin(p.angle)).dist>0)}
});
test('disadvantage chooses lower die and cancels advantage',()=>{
 let values=[.99,0],r=E.rollCheck(()=>values.shift(),20,5,{attack:true,disadvantage:true});
 assert.deepEqual(r.dice,[20,1]);assert.equal(r.natural,1);assert.equal(r.success,false);
 r=E.rollCheck(constant(.5),0,10,{advantage:true,disadvantage:true});assert.equal(r.dice.length,1);
});
test('dodge consumes mana, enemy responds with disadvantage, no damage on natural one',()=>{
 let s=hero(),e=enemy(s),hp=s.hp,mp=s.mp,seq=[.99,0];
 assert.ok(E.fight(s,'dodge',()=>seq.shift()));assert.equal(s.hp,hp);assert.equal(s.mp,mp-3);assert.equal(e.turn,1);assert.equal(s.d20.rolls[0].natural,1);
});
test('feint successful grants focus and spends resources, failed check has no focus',()=>{
 let s=hero(),mp=s.mp;enemy(s);assert.ok(E.fight(s,'feint',constant(.99)));assert.equal(s.mp,mp-3);assert.equal(s.d20.focus,true);assert.equal(E.fight(s,'feint',constant(.99)),false);
 s=hero();enemy(s);assert.ok(E.fight(s,'feint',constant(0)));assert.equal(s.d20.focus,false);
});
test('guide dialogue has one real consequence per depth and preserves older v5 saves',()=>{
 let s=hero();delete s.d20.story;s=E.decodeSave(JSON.stringify(s));assert.ok(s);
 const gold=s.gold;assert.ok(E.guideDialogue(s,'aid'));assert.equal(s.gold,gold-5);assert.equal(E.quantity(s,'greater'),1);
 assert.equal(E.guideDialogue(s,'charm',constant(.99)),false);
 const restored=E.decodeSave(JSON.stringify(s));assert.deepEqual(restored.d20.story,{'1':{id:'aid',success:true}});
 s.d20.story[2]={id:'aid',success:true};assert.equal(E.decodeSave(JSON.stringify(s)),null);
});
test('guide failed roll is final and study success marks altar on map',()=>{
 let s=hero();assert.ok(E.guideDialogue(s,'study',constant(0)));assert.equal(s.d20.story[1].success,false);assert.equal(E.guideDialogue(s,'study',constant(.99)),false);
 s=hero();let o=s.floor.objects.find(o=>o.kind==='altar');assert.ok(E.guideDialogue(s,'study',constant(.99)));assert.ok(s.floor.seen.includes(o.x+','+o.y));
});
