import test from 'node:test';
import assert from 'node:assert/strict';
import {townWorld,townProps,townPath,townSpawn,townCanOccupy,renderTown} from '../web/town-world.mjs';
import {PORTAL_WALLS,portalWall} from '../web/overworld.mjs';
import {CITY_PROP_DIMENSIONS,townPropMesh,projectTownProp,propContains} from '../web/town-props3d.mjs';
import {advanceCamera} from '../web/navigation.mjs';
import {castRay} from '../web/view.mjs';
const worldIds=['harbor','iron','glade','roads','north-mine','south-mine'];
const dist=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y);
test('all portals are attached to a real solid wall while their interaction tile and all original roads remain open',()=>{
 let count=0;
 for(const id of worldIds){const w=townWorld(id);for(const n of w.npcs){const wall=portalWall(n);if(!wall)continue;count++;assert.equal(w.tiles[wall.y][wall.x],0,id+' '+n.id);assert.equal(w.tiles[n.y][n.x],1);
  const x=n.x+.5,y=n.y+.5,r=castRay(w.tiles,x,y,wall.dx,wall.dy);assert.deepEqual([r.x,r.y],[wall.x,wall.y]);assert.equal(r.dist,.5);assert.ok(townCanOccupy(id,x,y));
  if(w.roadSet)assert.ok(w.roadSet.has(n.x+','+n.y));
 }
 if(w.roadSet)for(const k of w.roadSet){const [x,y]=k.split(',').map(Number);assert.equal(w.tiles[y][x],1,'road '+k)}
 }
 assert.equal(count,Object.keys(PORTAL_WALLS).length);
});
test('cart and fountain have physical depth and larger realistic proportions than the NPC height',()=>{
 for(const id of ['harbor','iron','glade'])for(const n of townProps(id).filter(n=>['cart','fountain'].includes(n.kind))){
  const mesh=townPropMesh(n),pts=mesh.flatMap(f=>f.v),span=i=>Math.max(...pts.map(v=>v[i]))-Math.min(...pts.map(v=>v[i]));
  assert.ok(mesh.length>50);assert.ok(mesh.some(f=>f.material===(n.kind==='cart'?'timber':'stone')));assert.ok(span(0)>.7);assert.ok(span(1)>.65);assert.ok(span(2)>.72);
  for(const a of [0,.35,Math.PI/2,Math.PI,Math.PI*1.5]){const pose={x:n.wx-Math.cos(a)*2.5,y:n.wy-Math.sin(a)*2.5,angle:a};const proj=projectTownProp(n,pose,800,500,250);assert.ok(proj.length>50);assert.ok(proj.flatMap(f=>f.points).every(p=>Number.isFinite(p.x)&&Number.isFinite(p.y)&&p.depth>.039))}
  assert.ok(propContains(n,n.wx,n.wy));assert.ok(!townCanOccupy(id,n.wx,n.wy));assert.ok(!propContains(n,n.wx+4,n.wy+4));
 }
 assert.ok(CITY_PROP_DIMENSIONS.fountain.radius*2>1.5);assert.ok(CITY_PROP_DIMENSIONS.fountain.height>.9)
});
test('all routes use collision-safe continuous segments; no cart or fountain blocks a city destination',()=>{
 for(const id of worldIds){const w=townWorld(id),starts=id==='roads'?w.npcs.filter(n=>portalWall(n)).map(n=>townSpawn(id,n.id)):[townSpawn(id)];
  for(const start of starts)for(const n of w.npcs){const route=townPath(start,n,id);assert.ok(route.length,id+' '+n.id);assert.deepEqual(route.at(-1),{x:n.x+.5,y:n.y+.5});let p=start;
    for(const q of route){const d=dist(p,q);for(let t=0;t<=1;t+=.05)assert.ok(townCanOccupy(id,p.x+(q.x-p.x)*t,p.y+(q.y-p.y)*t),id+' crosses prop');
     if(d>.001){let current={x:p.x,y:p.y,angle:Math.atan2(q.y-p.y,q.x-p.x)};for(let i=0;i<60&&dist(current,q)>.015;i++)current=advanceCamera(w.tiles,current,1,0,Math.min(.065,dist(current,q)/3.5),{speed:3.5,occupy:(_tiles,x,y)=>townCanOccupy(id,x,y)}).pose;assert.ok(dist(current,q)<.02,id+' camera stuck')}
     p=q;
    }
  }
 }
});
function mockCanvas(){
 const painted=[],canvas={width:800,height:500},grad=()=>({addColorStop(){}}),context=new Proxy({
  createLinearGradient:grad,createRadialGradient:grad,createPattern:()=>null,createImageData:(w,h)=>({width:w,height:h,data:new Uint8ClampedArray(w*h*4)}),measureText:s=>({width:s.length*7}),
  fill(){painted.push(this.fillStyle)},fillRect(x,y,w,h){painted.push({color:this.fillStyle,x,y,w,h})},fillStyle:'#000'
 },{get(t,k){if(k==='canvas')return canvas;if(k in t)return t[k];return ()=>{}}});canvas.getContext=()=>context;return {canvas,painted}
}
test('real renderTown entry draws the volume geometry and wall-anchored gate in city, road and cave',()=>{
 const old=globalThis.document;globalThis.document={createElement:()=>mockCanvas().canvas};
 try{
  for(const kind of ['cart','fountain']){const n=townProps('harbor').find(o=>o.kind===kind),pose={x:n.wx+2,y:n.wy,angle:Math.PI,pitch:0},m=mockCanvas();renderTown(m.canvas,pose,{moving:true,city:'harbor'});assert.ok(m.painted.includes(kind==='cart'?'#a45240':'#c6cec1'),kind+' missing')}
  for(const id of worldIds){const n=townWorld(id).npcs.find(o=>portalWall(o)),wall=portalWall(n),pose={x:n.x+.5,y:n.y+.5,angle:Math.atan2(wall.dy,wall.dx),pitch:0},m=mockCanvas();renderTown(m.canvas,pose,{moving:true,city:id});
   const expected='rgb('+[19,35,33].map(v=>Math.round(v*Math.max(.42,1/(1+.5*.06))*(wall.dx?1:.93))).join(',')+')';
   assert.ok(m.painted.some(a=>a?.color===expected&&a.x>=239&&a.x<=241),id+' missing solid doorway recess')}
 }finally{if(old===undefined)delete globalThis.document;else globalThis.document=old}
});
