import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
const hero=(seed=42)=>E.createHero({name:'Tester',race:'human',classId:'mage',talent:'wisdom',seed,rules:'d20'});
test('three distinct secrets on each of 600 generated floors, reachable and not overlapping any authored entity',()=>{
 for(let d=1;d<=6;d++)for(let seed=0;seed<100;seed++){const s=hero(seed);s.depth=d;s.floor=E.makeFloor(seed,d);const places=E.secretLocations(s);assert.equal(places.length,3);assert.equal(new Set(places.map(o=>o.x+','+o.y)).size,3);
  const seen=new Set(['1,1']),q=[[1,1]];for(let i=0;i<q.length;i++){let [x,y]=q[i];for(let [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){let nx=x+dx,ny=y+dy,k=nx+','+ny;if(s.floor.tiles[ny]?.[nx]&&!seen.has(k)){seen.add(k);q.push([nx,ny])}}}for(const o of places){assert.ok(seen.has(o.x+','+o.y));assert.ok(!s.floor.objects.some(x=>x.x===o.x&&x.y===o.y));assert.ok(Math.abs(o.x-1)+Math.abs(o.y-1)>=4)}
  assert.deepEqual(E.secretLocations(s),places);
 }
});
test('secret placements unchanged by loot and combat mutations, unauthorized remote attempts refused',()=>{
 let s=hero(),a=E.secretLocations(s);s.floor.objects.filter(o=>o.kind==='chest').forEach(o=>o.opened=true);assert.deepEqual(E.secretLocations(s),a);assert.equal(E.resolveSecret(s,a[0].id,'risk',()=>.99),false);s.x=a[0].x;s.y=a[0].y;s.combat=s.floor.objects.find(o=>o.kind==='enemy').id;assert.equal(E.resolveSecret(s,a[0].id,'safe'),false);s.combat=null;assert.equal(E.resolveSecret(s,a[1].id,'safe'),false);
});
test('cautious discovery yields small reward and is strictly one-time, no duplicate after restore',()=>{
 let s=hero();let p=E.secretLocations(s)[0];s.x=p.x;s.y=p.y;let g=s.gold,h=E.quantity(s,'herb');assert.ok(E.resolveSecret(s,p.id,'safe'));assert.equal(s.gold,g+4);assert.equal(E.quantity(s,'herb'),h+1);assert.equal(E.activeSecrets(s).length,2);assert.equal(E.resolveSecret(s,p.id,'risk',()=>.99),false);s=E.decodeSave(JSON.stringify(s));assert.equal(s.secrets['1:'+p.id].success,true);assert.equal(E.secretAt(s),null);
});
test('risk success rewards rare loot, failures can cost HP or MP but never kill',()=>{
 let s=hero(),p=E.secretLocations(s).find(o=>o.id==='reliquary');s.x=p.x;s.y=p.y;assert.ok(E.resolveSecret(s,p.id,'risk',()=>.99));assert.equal(E.quantity(s,'crystal'),1);assert.equal(s.d20.rolls.at(-1).success,true);
 s=hero();p=E.secretLocations(s).find(o=>o.id==='inscription');s.x=p.x;s.y=p.y;s.hp=2;assert.ok(E.resolveSecret(s,p.id,'risk',()=>0));assert.equal(s.hp,1);assert.equal(s.secrets['1:inscription'].success,false);
 s=hero();p=E.secretLocations(s).find(o=>o.id==='echo');s.x=p.x;s.y=p.y;let mp=s.mp;assert.ok(E.resolveSecret(s,p.id,'risk',()=>0));assert.equal(s.mp,mp-7);assert.equal(E.resolveSecret(s,p.id,'safe'),false);
});
test('old saves keep progress, malformed/future/duplicated secret records are rejected',()=>{
 let s=hero();delete s.secrets;let d=E.decodeSave(JSON.stringify(s));assert.deepEqual(d.secrets,{});for(const records of [{'2:echo':{choice:'safe',success:true}},{'1:fake':{choice:'safe',success:true}},{'1:echo':{choice:'safe',success:false}},{'1:echo':{choice:'risk',success:true,extra:true}}]){s.secrets=records;assert.equal(E.decodeSave(JSON.stringify(s)),null)}
});
