import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {TOWN_WORLDS,townSpawn,townPath,nearestNPC} from '../web/town-world.mjs';
import {canOccupy,advanceCamera} from '../web/navigation.mjs';
import {CITY_ATLASES} from '../web/town-assets.mjs';
const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
function depth(s,n){s.depth=n;s.floor=E.makeFloor(s.seed,n);s.x=s.y=1;s.heading=E.initialHeading(s);E.reveal(s)}
test('three distinct cities, every NPC reachable by street, spawn and assets agree',()=>{
 assert.equal(Object.keys(TOWN_WORLDS).length,3);
 assert.notDeepEqual(TOWN_WORLDS.iron.tiles,TOWN_WORLDS.glade.tiles);
 let ids=new Set();
 for(const [id,w] of Object.entries(TOWN_WORLDS)){
  assert.equal(w.name,E.CITIES[id].name);
  assert.equal(w.npcs.length,6);
  assert.ok(w.tiles.every(r=>r.length===w.tiles[0].length));
  assert.ok(canOccupy(w.tiles,townSpawn(id).x,townSpawn(id).y));
  assert.ok(nearestNPC(townSpawn(id),id).id.endsWith('gate'));
  for(const n of w.npcs){assert.ok(!ids.has(n.id));ids.add(n.id);const path=townPath(townSpawn(id),n,id);
   assert.ok(path.length,n.id);assert.deepEqual(path.at(-1),{x:n.x+.5,y:n.y+.5});
   path.forEach((v,i)=>{assert.ok(canOccupy(w.tiles,v.x,v.y));if(i)assert.equal(Math.abs(v.x-path[i-1].x)+Math.abs(v.y-path[i-1].y),1)})
  }
  if(id!=='harbor')assert.deepEqual(CITY_ATLASES[id],w.npcs.map(n=>n.id));
  let p=townSpawn(id);for(let i=0;i<200;i++){p.angle=i*.67;p=advanceCamera(w.tiles,p,1,i%3===0?1:0,.05).pose;assert.ok(canOccupy(w.tiles,p.x,p.y))}
 }
 assert.equal(ids.size,18);
});
test('travel requires safe point, depth gate and actual city identifier, preserves selected guild',()=>{
 let s=hero(); assert.ok(E.joinGuild(s,'lantern'));assert.equal(E.cityVisit(s,'iron'),false);assert.equal(E.cityVisit(s,'glade'),false);
 depth(s,2);assert.equal(E.cityVisit(s,'iron'),true);assert.equal(s.cityProgress.last,'iron');assert.equal(E.cityVisit(s,['iron']),false);assert.equal(E.cityVisit(s,'__proto__'),false);assert.equal(E.cityVisit(s,'glade'),false);
 const h=E.HEADINGS[s.heading];E.move(s,h.dx,h.dy);assert.equal(E.cityVisit(s,'harbor'),false);
 depth(s,3); assert.ok(E.cityVisit(s,'glade')); assert.deepEqual(s.town,{guild:'lantern',stage:0});
 assert.ok(E.cityVisit(s,'harbor'));assert.equal(E.decodeSave(JSON.stringify(s)).cityProgress.last,'harbor');
});
test('Iron story has three NPC-bound stages, capped reward and exact material donation; no repeat',()=>{
 let s=hero();depth(s,2);E.cityVisit(s,'iron');s.kills=12;
 assert.equal(E.claimCityStory(s,'iron','founder'),false);let g=s.gold;
 assert.ok(E.claimCityStory(s,'iron','marshal'));assert.equal(s.gold,g+25);
 assert.equal(E.claimCityStory(s,'iron','marshal'),false);assert.equal(E.claimCityStory(s,'iron','founder'),false);
 s.inventory.ore=5;s.gold=1000000;assert.equal(E.claimCityStory(s,'iron','founder'),false);assert.equal(s.inventory.ore,5);
 s.gold=0;assert.ok(E.claimCityStory(s,'iron','founder'));assert.equal(s.inventory.ore,1);assert.equal(E.claimCityStory(s,'iron','marshal'),false);
 depth(s,4);s.kills=35;assert.ok(E.claimCityStory(s,'iron','marshal'));assert.equal(E.claimCityStory(s,'iron','marshal'),false);
 assert.equal(E.cityStoryStatus(s,'iron').stage,3);assert.equal(E.decodeSave(JSON.stringify(s)).cityProgress.stages.iron,3);
});
test('Glade independent story consumes herbs, counts actually recorded secrets and atlas entries',()=>{
 let s=hero();depth(s,3);E.cityVisit(s,'glade');s.inventory.herb=3;
 assert.ok(E.claimCityStory(s,'glade','healer'));assert.equal(E.quantity(s,'herb'),0);
 assert.equal(E.claimCityStory(s,'glade','oracle'),false);
 for(const d of [1,2])for(const id of ['inscription','reliquary','echo'])s.secrets[d+':'+id]={choice:'safe',success:true};
 assert.ok(E.claimCityStory(s,'glade','oracle'));assert.equal(E.claimCityStory(s,'glade','oracle'),false);
 depth(s,5);s.atlas=[1,2];assert.ok(E.claimCityStory(s,'glade','oracle'));assert.equal(E.claimCityStory(s,'glade','oracle'),false);
 assert.equal(s.cityProgress.stages.iron,0);assert.equal(E.decodeSave(JSON.stringify(s)).cityProgress.stages.glade,3);
});
test('old saves migrate, malformed city and impossible future stages rejected',()=>{
 let s=hero();delete s.cityProgress;assert.deepEqual(E.decodeSave(JSON.stringify(s)).cityProgress,{last:'harbor',stages:{iron:0,glade:0}});
 for(const progress of [null,{last:'iron',stages:{iron:0,glade:0}},{last:'harbor',stages:{iron:1,glade:0}},{last:['harbor'],stages:{iron:0,glade:0}},{last:'harbor',stages:{iron:0,glade:0,extra:1}},{last:'harbor',stages:{iron:0}}]){
  s.cityProgress=progress;assert.equal(E.decodeSave(JSON.stringify(s)),null);
 }
 depth(s,2);s.cityProgress={last:'iron',stages:{iron:3,glade:0}};assert.equal(E.decodeSave(JSON.stringify(s)),null);
});
