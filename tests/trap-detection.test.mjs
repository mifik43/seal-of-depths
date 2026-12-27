import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {renderView,cameraPose} from '../web/view.mjs';
import {drawMap} from '../web/art.mjs';
import {advanceCamera,centered} from '../web/navigation.mjs';
const hero=(rules='d20')=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules,seed:42});
function stage(s,trap=true){
 for(const o of s.floor.objects.filter(o=>o.kind==='trap'))
  for(let heading=0;heading<4;heading++){const d=E.HEADINGS[heading],x=o.x-d.dx,y=o.y-d.dy;if(!s.floor.tiles[y]?.[x]||E.at(s,x,y)||E.secretAt(s,x,y))continue;
    s.x=x;s.y=y;s.heading=heading;E.reveal(s);if(trap)return o;
    for(let n=0;n<4;n++){const h=E.HEADINGS[n];if(s.floor.tiles[y+h.dy]?.[x+h.dx]&&!E.at(s,x+h.dx,y+h.dy)&&!E.secretAt(s,x+h.dx,y+h.dy)){s.heading=n;return o}}
  }
 throw Error('fixture unavailable');
}
test('hidden trap is absent in public projections and cannot be disarmed until explicit detection',()=>{
 const s=hero(),o=stage(s),hp=s.hp,mp=s.mp,stamina=s.stamina,log=[...s.log];
 assert.equal(E.at(s,o.x,o.y),o);assert.equal(E.ahead(s).object,undefined);assert.equal(E.visibleAt(s,o.x,o.y),undefined);assert.equal(E.trapVisible(s,o),false);
 assert.equal(E.disarmAhead(s),false);assert.equal(E.attemptDisarm(s,()=>.99),false);assert.deepEqual(s.log,log);
 assert.equal(E.inspectAhead(s),true);assert.equal(E.trapVisible(s,o),true);assert.equal(o.detected,true);assert.equal(s.hp,hp);assert.equal(s.mp,mp);assert.equal(s.stamina,stamina-8);
 assert.equal(s.floor.objects.filter(x=>x.kind==='trap'&&x.detected).length,1);assert.match(s.log[0],/Ловушка обнаружена/);
 assert.equal(E.inspectAhead(s),true);assert.equal(s.stamina,stamina-8); // inspect known trap only
 const loaded=E.decodeSave(JSON.stringify(s));assert.ok(loaded);assert.equal(E.ahead(loaded).object.detected,true);
 assert.equal(E.disarmAhead(loaded),true);assert.equal(loaded.mp,mp-4);assert.equal(E.disarmAhead(loaded),false);assert.equal(E.attemptDisarm(loaded),false);
 assert.equal(E.trapVisible(loaded,loaded.floor.objects.find(x=>x.id===o.id)),false);assert.equal(E.relativeStep(loaded,0),true);assert.equal(loaded.hp,hp);
});
test('careful step checks only one empty or trapped cell at same cost, does not trigger or move on detection',()=>{
 let trap=hero(),o=stage(trap),before=[trap.x,trap.y],hp=trap.hp;
 assert.equal(E.carefulStep(trap),true);assert.equal(trap.stamina,92);assert.equal(trap.hp,hp);assert.deepEqual([trap.x,trap.y],before);assert.equal(o.detected,true);assert.equal(o.opened,false);
 let clear=hero();stage(clear,false);const dest=E.ahead(clear);assert.equal(E.carefulStep(clear),true);assert.equal(clear.stamina,92);assert.deepEqual([clear.x,clear.y],[dest.x,dest.y]);
 const a=hero(),b=hero();const unknown=stage(a);stage(b,false);a.stamina=b.stamina=7;
 assert.equal(E.inspectAhead(a),true);assert.equal(E.inspectAhead(b),true);assert.equal(a.log[0],b.log[0]);assert.equal(a.stamina,7);assert.equal(unknown.detected,undefined);
});
test('ordinary movement triggers hidden traps exactly once, same damage as visible trap in both rules modes',()=>{
 for(const mode of ['classic','d20']){
  const s=hero(mode),o=stage(s),t=E.decodeSave(JSON.stringify(s)),visible=t.floor.objects.find(x=>x.id===o.id);visible.detected=true;
  const h=E.HEADINGS[s.heading],hp=s.hp;
  assert.equal(E.move(s,h.dx,h.dy,()=>.01),true);assert.equal(E.move(t,h.dx,h.dy,()=>.01),true);assert.equal(s.hp,t.hp);assert.ok(s.hp<hp);assert.equal(o.opened,true);
  const once=s.hp;E.move(s,-h.dx,-h.dy);E.move(s,h.dx,h.dy);assert.equal(s.hp,once);assert.equal(E.trapVisible(s,o),false);
  assert.equal(E.decodeSave(JSON.stringify(s)).floor.objects.find(x=>x.id===o.id).opened,true);
 }
});
test('skill is purchased with point and level; senses only LOS and radius; does not reveal far/through walls',()=>{
 const s=hero(),o=stage(s);s.points=1;assert.equal(E.learn(s,'trapSense'),false);s.level=2;assert.equal(E.learn(s,'trapSense'),true);assert.equal(s.points,0);assert.equal(E.trapVisible(s,o),true);assert.equal(o.detected,true);assert.ok(E.decodeSave(JSON.stringify(s)));
 const other=s.floor.objects.find(x=>x.kind==='trap'&&x!==o);delete other.detected;
 // Force a synthetic obstacle directly in the line of sight.
 s.x=other.x-2;s.y=other.y;s.floor.tiles[s.y][s.x]=1;s.floor.tiles[s.y][s.x+1]=0;
 assert.equal(E.trapVisible(s,other),false);
 s.x=other.x-6;assert.equal(E.trapVisible(s,other),false);
});
test('old saves keep trap unopened and unseen, malformed detection rejected, spent trap cannot become visible',()=>{
 const s=hero(),o=stage(s);delete o.detected;const old=JSON.stringify(s),a=E.decodeSave(old);assert.ok(a);assert.equal(E.ahead(a).object,undefined);
 o.detected='yes';assert.equal(E.decodeSave(JSON.stringify(s)),null);
 o.detected=true;o.opened=true;const b=E.decodeSave(JSON.stringify(s));assert.ok(b);const restored=b.floor.objects.find(x=>x.id===o.id);
 assert.equal(restored.opened,true);assert.equal(E.trapVisible(b,restored),false);assert.equal(E.disarmAhead(b),false);
});
test('map route treats unknown trap exactly as empty tile, known one detours or refuses transit',()=>{
 const s=hero();s.floor={...s.floor,tiles:[[0,0,0,0,0],[0,1,1,1,0],[0,0,0,0,0]],w:5,h:3,seen:['1,1','2,1','3,1'],objects:[{id:'trap-2-1',kind:'trap',x:2,y:1,opened:false}]};s.x=1;s.y=1;s.heading=0;
 const unknown=E.pathTo(s,3,1),t=s.floor.objects.pop();assert.deepEqual(unknown,E.pathTo(s,3,1));assert.deepEqual(unknown,[[1,0],[1,0]]);
 s.floor.objects.push(t);t.detected=true;assert.deepEqual(E.pathTo(s,3,1),[]);assert.deepEqual(E.pathTo(s,2,1),[[1,0]]);
});
test('free-camera boundary activates a hidden trap and stops immediately, detected trap blocks before entering',()=>{
 const s=hero(),o=stage(s);let p=centered(s),opened=false,stopped=false,hp=s.hp;
 for(let i=0;i<20&&!stopped;i++){const r=advanceCamera(s.floor.tiles,p,1,0,.065,{speed:4.4,enter(dx,dy){const target=E.at(s,s.x+dx,s.y+dy);if(E.trapVisible(s,target))return false;if(!E.move(s,dx,dy,()=>.01))return false;opened=target===o&&o.opened;return {allow:true,stop:opened}}});p=r.pose;stopped=r.stopped}
 assert.ok(stopped&&opened);assert.equal(s.x,o.x);assert.equal(s.y,o.y);assert.ok(s.hp<hp);
 const t=hero(),u=stage(t);u.detected=true;p=centered(t);stopped=false;
 for(let i=0;i<20&&!stopped;i++){const r=advanceCamera(t.floor.tiles,p,1,0,.065,{speed:4.4,enter(dx,dy){if(E.trapVisible(t,E.at(t,t.x+dx,t.y+dy)))return false;return E.move(t,dx,dy)}});p=r.pose;stopped=r.stopped}
 assert.ok(stopped);assert.equal(u.opened,false);assert.notDeepEqual([t.x,t.y],[u.x,u.y]);
});
function mockCanvas(){const strokes=[],grad=()=>({addColorStop(){}}),canvas={width:420,height:252};
 const context=new Proxy({createLinearGradient:grad,createRadialGradient:grad,createPattern:()=>null,createImageData:(w,h)=>({width:w,height:h,data:new Uint8ClampedArray(w*h*4)}),stroke(){strokes.push(this.strokeStyle)}},{get(t,k){if(k==='canvas')return canvas;if(k in t)return t[k];return ()=>{}}});canvas.getContext=()=>context;return {canvas,strokes};
}
test('actual first-person and minimap renderers draw highlight only for detected trap, no marker when spent',()=>{
 const s=hero(),o=stage(s),original=globalThis.document;globalThis.document={createElement:()=>mockCanvas().canvas};
 try{for(const detected of [false,true]){o.detected=detected;let m=mockCanvas();renderView(m.canvas,s,{...cameraPose(s),moving:true,fx:false});assert.equal(m.strokes.includes('#ffcb70'),detected);
   m=mockCanvas();drawMap(m.canvas,s,s.x-2,s.y-2,5,5);assert.equal(m.strokes.includes('#f4be60'),detected)}
  o.opened=true;let m=mockCanvas();renderView(m.canvas,s,{...cameraPose(s),moving:true,fx:false});assert.equal(m.strokes.includes('#ffcb70'),false);
 }finally{if(original===undefined)delete globalThis.document;else globalThis.document=original}
});
