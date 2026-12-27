import test from 'node:test';
import assert from 'node:assert/strict';
import {facadeProfile,drawTownBuilding,loadTownArchitecture} from '../web/town-architecture.mjs';
import {townWorld} from '../web/town-world.mjs';
test('city architecture has distinct regional facade rows, taller buildings and bounded roof profile',()=>{
 for(const [city,row] of [['harbor',0],['iron',1],['glade',2]]){
  const map=townWorld(city).tiles;
  for(let y=1;y<map.length-1;y++)for(let x=1;x<map[0].length-1;x++)if(map[y][x]===0){
   const p=facadeProfile(map,{x,y,side:0,u:.3},{x:x-1,y},city);
   assert.equal(p.region,row);assert.ok(p.height>1.5&&p.height<2.2);assert.ok(p.roofHeight>=.10&&p.roofHeight<=.65);assert.ok(p.u>=0&&p.u<1);
  }
  const b=facadeProfile(map,{x:0,y:2,side:0,u:.2},{x:1,y:2},city);assert.equal(b.edge,true);assert.equal(b.region,1);
 }
});
test('paired wall cells sample one broad facade consistently across the shared boundary',()=>{
 const map=Array.from({length:6},()=>Array(6).fill(1));map[2][2]=map[3][2]=0;
 const left=facadeProfile(map,{x:2,y:2,side:0,u:.001},{x:1,y:2},'harbor'),right=facadeProfile(map,{x:2,y:3,side:0,u:.999},{x:1,y:2},'harbor');
 assert.equal(left.seed,right.seed);assert.equal(left.height,right.height);assert.ok(Math.abs(left.u-right.u)<.002);
});
test('render fallback without browser Image is finite and paints a higher-than-old building',async()=>{
 assert.equal(await loadTownArchitecture(),false);
 const world=townWorld('harbor'),calls=[],context={fillRect(...a){calls.push(a)}};
 drawTownBuilding(context,12,{x:3,y:3,u:.62,side:0,dist:3},{x:2,y:3},world,'harbor',250,500);
 assert.ok(calls.length>=10);
 assert.ok(calls.every(a=>a.every(Number.isFinite)));
 assert.ok(calls.some(a=>a[3]>500/3*1.5));
});
test('outland atlas selects exactly six original prop classes including actual mine entrances',async()=>{
 const {outlandAssetIndex,loadOutlandAssets}=await import('../web/town-architecture.mjs');
 assert.deepEqual([{kind:'tree'},{kind:'rock'},{kind:'herb'},{kind:'ore'},{kind:'portal',target:'north-mine'},{kind:'portal',target:'glade'}].map(outlandAssetIndex),[0,1,2,3,4,5]);
 assert.equal(outlandAssetIndex({id:'sentry'}),null);
 assert.equal(await loadOutlandAssets(),false);
});
