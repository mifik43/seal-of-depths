import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {CITY_EXITS,OUTLAND_ZONES,WORLD_RESOURCES,validWorldState} from '../web/overworld.mjs';
import {townSpawn,townPath,townWorld} from '../web/town-world.mjs';
import {canOccupy,advanceCamera} from '../web/navigation.mjs';
const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
const pose=n=>({x:n.x+.5,y:n.y+.5,angle:0,pitch:0});
function advanceDepth(s,depth){s.depth=depth;s.floor=E.makeFloor(s.seed,depth);s.x=s.y=1;s.heading=E.initialHeading(s);E.reveal(s)}
function portal(zone,id){return townWorld(zone).npcs.find(n=>n.id===id)}
function use(s,id){return E.moveWorldPortal(s,id,pose(portal(E.worldState(s).zone,id)))}
test('regional roads and two real caves have connected, collision-safe routes',()=>{
 for(const [zone,w] of Object.entries(OUTLAND_ZONES)){
  assert.ok(w.tiles.every(r=>r.length===w.tiles[0].length));
  const starts=zone==='roads'?w.npcs.filter(n=>n.kind==='portal').map(n=>townSpawn(zone,n.id)):[townSpawn(zone)];
  for(const start of starts){assert.ok(canOccupy(w.tiles,start.x,start.y));for(const n of w.npcs){const route=townPath(start,n,zone);assert.ok(route.length,zone+' '+n.id);assert.deepEqual(route.at(-1),pose(n).x!==undefined?{x:n.x+.5,y:n.y+.5}:null);route.forEach((v,i)=>{assert.ok(canOccupy(w.tiles,v.x,v.y));if(i)assert.equal(Math.abs(v.x-route[i-1].x)+Math.abs(v.y-route[i-1].y),1)})}}
  let p=starts[0];for(let i=0;i<200;i++){p.angle=i*.67;p=advanceCamera(w.tiles,p,1,i%3===0?1:0,.05).pose;assert.ok(canOccupy(w.tiles,p.x,p.y))}
 }
 for(const [id,n] of Object.entries(CITY_EXITS)){const old=portal(id,n.id);assert.equal(old.x,n.x);assert.equal(old.y,n.y)}
});
test('city entry requires actual adjacent portal and existing depth unlock; travel never moves dungeon position',()=>{
 let s=hero();const xy=[s.x,s.y],oldGuild=s.town;assert.equal(E.moveWorldPortal(s,'gate',{x:1.5,y:1.5}),false);assert.ok(use(s,'gate'));assert.equal(E.worldState(s).zone,'roads');
 assert.equal(E.moveWorldPortal(s,'road-iron',pose(portal('roads','road-harbor'))),false);assert.equal(use(s,'road-iron'),false);assert.equal(use(s,'road-glade'),false);
 advanceDepth(s,2);assert.ok(use(s,'road-iron'));assert.equal(s.cityProgress.last,'iron');assert.equal(E.worldState(s).zone,'iron');assert.ok(use(s,'iron-gate'));assert.equal(E.worldState(s).entry,'road-iron');assert.equal(use(s,'road-glade'),false);
 advanceDepth(s,3);assert.ok(use(s,'road-glade'));assert.deepEqual([s.x,s.y],xy);assert.equal(s.town,oldGuild);assert.equal(E.decodeSave(JSON.stringify(s)).worldTravel.zone,'glade');
});
test('cave entry and exit continue the route through the correct portal',()=>{
 let s=hero();assert.ok(use(s,'gate'));assert.ok(use(s,'road-north-mine'));assert.equal(E.worldState(s).zone,'north-mine');assert.equal(E.moveWorldPortal(s,'south-exit',{x:6.5,y:9.5}),false);
 assert.ok(use(s,'north-exit'));assert.equal(E.worldState(s).zone,'roads');assert.equal(E.worldState(s).entry,'road-north-mine');assert.ok(use(s,'road-south-mine'));assert.equal(E.worldState(s).zone,'south-mine');assert.ok(use(s,'south-exit'));assert.equal(E.worldState(s).entry,'road-south-mine');
});
test('harvesting requires correct zone, near walkable site, inventory capacity; exactly one harvest per depth including reload',()=>{
 let s=hero(),site=WORLD_RESOURCES['herb-bank'],gold=s.gold,xp=s.xp,h=E.quantity(s,'herb');assert.equal(E.gatherWorldResource(s,site.id,pose(site)),false);assert.ok(use(s,'gate'));assert.equal(E.gatherWorldResource(s,site.id,{x:1.5,y:1.5}),false);
 s.inventory.herb=999;assert.equal(E.gatherWorldResource(s,site.id,pose(site)),false);s.inventory.herb=h;
 assert.ok(E.gatherWorldResource(s,site.id,pose(site)));assert.equal(E.quantity(s,'herb'),h+1);assert.equal(s.gold,gold);assert.equal(s.xp,xp);assert.equal(E.gatherWorldResource(s,site.id,pose(site)),false);
 s=E.decodeSave(JSON.stringify(s));assert.ok(s);assert.equal(E.gatherWorldResource(s,site.id,pose(site)),false);
 advanceDepth(s,2);assert.ok(E.gatherWorldResource(s,site.id,pose(site)));assert.equal(E.quantity(s,'herb'),h+2);assert.ok(use(s,'road-north-mine'));const ore=WORLD_RESOURCES['north-vein'],amount=E.quantity(s,'ore');assert.ok(E.gatherWorldResource(s,ore.id,pose(ore)));assert.equal(E.quantity(s,'ore'),amount+2);assert.equal(E.gatherWorldResource(s,ore.id,pose(ore)),false);
});
test('remote dungeon position and combat block every regional action',()=>{
 let s=hero();assert.ok(use(s,'gate'));const h=E.HEADINGS[s.heading];E.move(s,h.dx,h.dy);assert.equal(E.townVisitAllowed(s),false);assert.equal(use(s,'road-harbor'),false);const n=WORLD_RESOURCES['herb-bank'];assert.equal(E.gatherWorldResource(s,n.id,pose(n)),false);
 s.x=s.y=1;s.combat=s.floor.objects.find(o=>o.kind==='enemy').id;assert.equal(use(s,'road-harbor'),false);assert.equal(E.gatherWorldResource(s,n.id,pose(n)),false);
});
test('legacy saves migrate last-city anchor; future stages, unknown sites and corrupted state rejected',()=>{
 let s=hero();advanceDepth(s,2);E.cityVisit(s,'iron');delete s.worldTravel;s=E.decodeSave(JSON.stringify(s));assert.deepEqual(s.worldTravel,{zone:'iron',entry:'iron',harvest:{}});
 for(const v of [null,{zone:'__proto__',entry:'iron',harvest:{}},{zone:'roads',entry:'road-glade',harvest:{}},{zone:'iron',entry:'harbor',harvest:{}},{zone:'north-mine',entry:'south-mine',harvest:{}},{zone:'iron',entry:'iron',harvest:{'north-vein':3}},{zone:'iron',entry:'iron',harvest:{bad:1}},{zone:'iron',entry:'iron',harvest:{},extra:1}]){
  s.worldTravel=v;assert.equal(E.decodeSave(JSON.stringify(s)),null);
 }
});

test('road travel does not allow claiming old-city professional or regional rewards from outside',()=>{
 const s=E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:42});
 s.inventory.ore=8;
 assert.ok(E.moveWorldPortal(s,'gate',{x:7.5,y:11.5}));
 assert.equal(E.worldState(s).zone,'roads');
 const before=E.quantity(s,'ore');
 assert.equal(E.claimProfession(s,'smithing','harbor','smith'),false);
 assert.equal(E.quantity(s,'ore'),before);
});
