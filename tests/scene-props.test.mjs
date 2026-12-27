import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {castRay,renderView} from '../web/view.mjs';
import {torchFace,torchWorld,torchFlicker,torchMesh,clipNear,projectTorchPolygon,depthSpans,torchWallLighting,
 nearbyTorchFaces,prepareTorchLights,torchFloorLighting,chestLidVertex,chestMesh,chestFrame,drawChest} from '../web/scene-props.mjs';
import {interactionSnapshot,interactionOutcome,interactionFrame,INTERACTION_MS} from '../web/interaction-effects.mjs';

const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:42});
test('wall-local face normals, different sides and protrusion into the open tile',()=>{
 const faces=[
  [torchFace({x:4,y:3,side:0},1,0),[4,3.5,-1,0]],
  [torchFace({x:4,y:3,side:0},-1,0),[5,3.5,1,0]],
  [torchFace({x:4,y:3,side:1},0,1),[4.5,3,0,-1]],
  [torchFace({x:4,y:3,side:1},0,-1),[4.5,4,0,1]]
 ];
 assert.equal(new Set(faces.map(([f])=>f.id)).size,4);
 for(const [f,[x,y,nx,ny]] of faces){
  assert.deepEqual([f.x,f.y,f.nx,f.ny],[x,y,nx,ny]);
  assert.deepEqual(torchWorld(f,0,.24,.8),{x:x+.24*nx,y:y+.24*ny,z:.8});
 }
 const mesh=torchMesh(42,0,false).faces,vertices=mesh.flatMap(p=>p.vertices);
 assert.ok(mesh.length>60);
 assert.ok(Math.min(...vertices.map(v=>v[1]))<.01);
 assert.ok(Math.max(...vertices.map(v=>v[1]))>.26,'the visible torch protrudes from the wall');
 assert.ok(Math.max(...vertices.map(v=>v[2]))<=.99&&Math.min(...vertices.map(v=>v[2]))>=.4);
});
test('flame is deterministic, bounded, and frozen with reduced effects',()=>{
 assert.deepEqual(torchMesh(42,0,false),torchMesh(42,83,false));
 assert.notDeepEqual(torchMesh(42,0,true),torchMesh(42,.42,true));
 for(let n=0;n<200;n++){
  const f=torchFlicker(42,n*.11,true);
  assert.ok(f.width>=.89&&f.width<=1.11&&f.height>=.9&&f.height<=1.1&&f.light>=.90&&f.light<=1.10);
  assert.ok(Math.abs(f.lean)<.023);
 }
});
test('wall-attached geometry perspective, near clipping and wall depth mask',()=>{
 const f=torchFace({x:3,y:2,side:0},1,0);
 const camera={x:1.5,y:2.5,dx:1,dy:0,w:420,h:252,mid:126,half:Math.tan(Math.PI*.2)};
 const face=[[-.05,.05,.5],[.05,.05,.5],[.05,.05,.6],[-.05,.05,.6]];
 const wall=projectTorchPolygon(face,f,camera),out=projectTorchPolygon(face.map(v=>[v[0],.25,v[2]]),f,camera);
 assert.ok(wall&&out);
 assert.ok(out[0].z<wall[0].z&&Math.abs(out[0].x-camera.w/2)>Math.abs(wall[0].x-camera.w/2));
 const angled={...camera,x:1.7,y:2.05,dx:.95,dy:.3122499};
 assert.notDeepEqual(projectTorchPolygon(face,f,angled),wall);
 const near=clipNear([{right:-1,up:0,z:-.1},{right:1,up:0,z:.7},{right:0,up:1,z:.7}]);
 assert.ok(near.length===4&&near.every(v=>Number.isFinite(v.right)&&v.z>=.095));
 const clipped=projectTorchPolygon(face,f,{...camera,x:3.015});
 assert.equal(clipped,null);
 const poly=[{x:0,y:0,z:1},{x:8,y:0,z:1},{x:8,y:5,z:1},{x:0,y:5,z:1}];
 assert.deepEqual(depthSpans(poly,new Float32Array([2,2,.5,.5,2,2,2,.5]),8),[[0,2],[4,7]]);
 assert.deepEqual(depthSpans(poly,new Float32Array(8).fill(.25),8),[]);
});
test('localized wall light and soft shadow, floor pools do not cross solid cells',()=>{
 const light=torchWallLighting(.5,.126);
 assert.ok(light.warm>.95&&light.shadow<.1);
 assert.ok(torchWallLighting(.535,.58).shadow>.38);
 assert.ok(torchWallLighting(0,.95).warm<.02);
 const floor={w:7,h:5,tiles:[[0,0,0,0,0,0,0],[0,1,1,0,1,1,0],[0,1,1,0,1,1,0],[0,1,1,0,1,1,0],[0,0,0,0,0,0,0]]};
 const sources=nearbyTorchFaces(floor,2.4,2.5,(x,y)=>x===3&&y===2,()=>42,0,false);
 assert.equal(sources.length,2,'each walkable face receives independent geometry');
 const left=sources.find(f=>f.nx===-1),map=prepareTorchLights(floor,[left]);
 assert.ok(torchFloorLighting(map,floor,2.8,2.5)>.3);
 assert.equal(torchFloorLighting(map,floor,3.2,2.5),0);
 assert.equal(torchFloorLighting(map,floor,4.2,2.5),0);
 assert.equal(torchFloorLighting(map,floor,-1,1),0);
});
test('hinged barrel lid rotates continuously, contents are never invented by prop rendering',()=>{
 const hinge=[0,.26,.35],front=[0,-.28,.365];
 assert.deepEqual(chestLidVertex(hinge,0),hinge);
 assert.deepEqual(chestLidVertex(hinge,1),hinge);
 const lifted=chestLidVertex(front,1);
 assert.ok(lifted[2]>.85&&lifted[1]>.26);
 assert.deepEqual(chestLidVertex(front,0),front);
 assert.deepEqual(chestFrame(0),{open:0,reveal:0});
 let frames=Array.from({length:11},(_,n)=>chestFrame(n/10));
 for(let i=1;i<frames.length;i++){assert.ok(frames[i].open>=frames[i-1].open);assert.ok(frames[i].reveal>=frames[i-1].reveal)}
 assert.deepEqual(chestFrame(1),{open:1,reveal:1});
 assert.notDeepEqual(chestMesh(0),chestMesh(1));
 assert.ok(chestMesh(.5,true).every(p=>p.vertices.every(v=>v.every(Number.isFinite))));
});
function goChest(s){
 const chest=s.floor.objects.find(o=>o.kind==='chest');
 const dxdy=[[1,0],[-1,0],[0,1],[0,-1]].find(([dx,dy])=>s.floor.tiles[chest.y-dy]?.[chest.x-dx]);
 assert.ok(dxdy);
 const [dx,dy]=dxdy;s.x=chest.x-dx;s.y=chest.y-dy;
 return {chest,dx,dy};
}
test('real chest opening produces exact reward deltas and never a second award',()=>{
 const s=hero(),{chest,dx,dy}=goChest(s),before=interactionSnapshot(s);
 assert.ok(E.move(s,dx,dy));assert.equal(chest.opened,true);
 const outcome=interactionOutcome('loot',null,before,s);
 assert.equal(outcome.openedChest.id,chest.id);assert.equal(outcome.title,'Сундук открыт');
 assert.equal(outcome.gold,s.gold-before.gold);
 assert.deepEqual(outcome.deltas.filter(v=>v.delta>0).map(v=>v.id).sort(),['herb','ore']);
 for(const id of ['herb','ore'])assert.match(outcome.detail,new RegExp(E.ITEMS[id].name));
 const after=JSON.stringify(s);
 assert.ok(interactionFrame(outcome,INTERACTION_MS*.5).chest.open>.5);
 assert.equal(interactionFrame(outcome,INTERACTION_MS).chest.open,1);
 assert.equal(JSON.stringify(s),after);
 const old=interactionSnapshot(s);s.x=chest.x-dx;s.y=chest.y-dy;E.move(s,dx,dy);
 assert.equal(s.gold,old.gold);assert.equal(s.chests,old.chests);
 assert.equal(interactionOutcome('loot',null,old,s),null);
});
test('failed D20 cache attempt has no false victory animation; successful opening is specific',()=>{
 const s=hero(),cache=s.floor.objects.find(o=>o.kind==='cache');
 s.x=cache.x;s.y=cache.y;const failed=interactionSnapshot(s);
 assert.equal(E.attemptCache(s,'str',()=>0),true);assert.equal(cache.opened,false);
 assert.equal(interactionOutcome('loot',null,failed,s),null);assert.equal(s.gold,failed.gold);
 const success=hero(),c=success.floor.objects.find(o=>o.kind==='cache');success.x=c.x;success.y=c.y;
 const before=interactionSnapshot(success);assert.equal(E.attemptCache(success,'str',()=>.9999),true);assert.equal(c.opened,true);
 const outcome=interactionOutcome('loot',null,before,success);assert.equal(outcome.title,'Тайник открыт');assert.equal(outcome.openedChest.kind,'cache');
 assert.ok(outcome.deltas.some(v=>v.id==='crystal'&&v.delta===2));
 assert.equal(interactionOutcome('loot',null,interactionSnapshot(success),success),null);
});
function mockCanvas(){
 const painted=[],stats={invalid:0};
 const grad=()=>({addColorStop(){}});
 const canvas={width:420,height:252};
 const context=new Proxy({
  createLinearGradient:grad,createRadialGradient:grad,createPattern:()=>null,
  createImageData:(w,h)=>({width:w,height:h,data:new Uint8ClampedArray(w*h*4)}),
  putImageData(img){stats.pixels=img.data.length},
  fill(){painted.push(this.fillStyle)},
  fillStyle:'#000'
 },{get(target,key){if(key==='canvas')return canvas;if(key in target)return target[key];return (...args)=>{if(args.some(v=>typeof v==='number'&&!Number.isFinite(v)))stats.invalid++}}});
 canvas.getContext=()=>context;return {canvas,context,painted,stats};
}
test('actual renderView entry paints projected torch materials in moving and static modes',()=>{
 const s=hero(),floor=s.floor;
 const hash=(x,y,n)=>((Math.imul(x+23,73856093)^Math.imul(y+19,19349663)^Math.imul(n+71,83492791))>>>0);
 let camera=null;
 for(let y=1;y<floor.h-1&&!camera;y++)for(let x=1;x<floor.w-1&&!camera;x++)if(floor.tiles[y][x]){
  for(let heading=0;heading<4;heading++){const d=E.HEADINGS[heading],ray=castRay(floor.tiles,x+.5,y+.5,d.dx,d.dy);
   if(ray?.dist<3.5&&hash(ray.x,ray.y,s.depth)%7===0){camera={x:x+.5,y:y+.5,angle:heading*Math.PI/2};break}
  }
 }
 assert.ok(camera);
 const original=globalThis.document;globalThis.document={createElement:()=>mockCanvas().canvas};
 try{
  for(const fx of [true,false]){
   const m=mockCanvas();renderView(m.canvas,s,{...camera,moving:true,fx,time:.52});
   assert.equal(m.stats.invalid,0);
   assert.equal(m.stats.pixels,420*252*4);
   assert.ok(m.painted.includes('#a46e42')||m.painted.includes('#9b8770')||m.painted.includes('#d0ab71'),'3D shaft or bracket face rendered');
   assert.ok(m.painted.some(color=>typeof color==='string'&&color.startsWith('rgba(255,244,188')),'3D flame core rendered');
  }
  const m=mockCanvas(),p=drawChest(m.context,200,170,160,{open:.7,cache:false});
  assert.ok(Number.isFinite(p.x)&&Number.isFinite(p.y)&&m.painted.length>10);
 }finally{if(original===undefined)delete globalThis.document;else globalThis.document=original}
});
