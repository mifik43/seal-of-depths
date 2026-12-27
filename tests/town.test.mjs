import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {TOWN_TILES,TOWN_NPCS,townSpawn,townPath,nearNPC,nearestNPC} from '../web/town-world.mjs';
import {canOccupy,advanceCamera} from '../web/navigation.mjs';
const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
test('all six city destinations are available through walkable streets and movement is collision-safe',()=>{
 for(const n of TOWN_NPCS){const p=townSpawn(),route=townPath(p,n);assert.ok(route.length,n.name);assert.equal(route.at(-1).x,n.x+.5);assert.equal(route.at(-1).y,n.y+.5);for(let i=0;i<route.length;i++){assert.ok(canOccupy(TOWN_TILES,route[i].x,route[i].y));if(i>0)assert.equal(Math.abs(route[i].x-route[i-1].x)+Math.abs(route[i].y-route[i-1].y),1)}assert.equal(nearNPC(route.at(-1),n),true)}
 let p=townSpawn();for(let i=0;i<400;i++){p.angle=i*.67;let r=advanceCamera(TOWN_TILES,p,1,i%3===0?1:0,.05);p=r.pose;assert.ok(canOccupy(TOWN_TILES,p.x,p.y))}
 assert.equal(nearestNPC(townSpawn())?.id,'gate');
});
test('city only available at safe camp or cleared exit; combat and remote transactions refused',()=>{
 let s=hero();assert.ok(E.townVisitAllowed(s));const gold=s.gold;const h=E.HEADINGS[s.heading];E.move(s,h.dx,h.dy);assert.equal(E.townVisitAllowed(s),false);assert.equal(E.townBuy(s,'potion'),false);assert.equal(E.joinGuild(s,'lantern'),false);assert.equal(E.townCraft(s,'potion'),false);assert.equal(s.gold,gold);
 const exit=s.floor.objects.find(o=>o.kind==='exit');s.x=exit.x;s.y=exit.y;assert.equal(E.townVisitAllowed(s),false);const boss=s.floor.objects.find(o=>o.kind==='boss');boss.dead=true;boss.hp=0;assert.equal(E.townVisitAllowed(s),true);s.combat=s.floor.objects.find(o=>o.kind==='enemy').id;assert.equal(E.townVisitAllowed(s),false)
});
test('guild choice is permanent, quests yield distinct ranks and never pay twice',()=>{
 let s=hero();assert.equal(E.joinGuild(s,'lantern'),true);assert.equal(E.joinGuild(s,'forge'),false);assert.equal(E.claimTownMission(s),false);s.kills=5;let gold=s.gold;assert.equal(E.claimTownMission(s),true);assert.equal(s.gold,gold+30);assert.equal(E.claimTownMission(s),false);assert.equal(E.townStatus(s).rank,'Дозорный');assert.equal(E.townStatus(s).reputation,25);
 s.kills=18;s.depth=2;s.floor=E.makeFloor(s.seed,2);assert.equal(E.claimTownMission(s),true);assert.equal(E.townStatus(s).discount,.10);assert.equal(E.townPrice(s,'potion'),11);s.kills=40;s.depth=4;s.floor=E.makeFloor(s.seed,4);assert.equal(E.claimTownMission(s),true);assert.equal(E.claimTownMission(s),false);assert.equal(E.townStatus(s).rank,'Рыцарь Фонаря');assert.equal(E.decodeSave(JSON.stringify(s)).town.stage,3);
});
test('artisan donation consumes exact materials and cannot be claimed without stock',()=>{
 let s=hero();assert.ok(E.joinGuild(s,'forge'));assert.equal(E.claimTownMission(s),false);s.inventory.ore=3;let gold=s.gold;assert.ok(E.claimTownMission(s));assert.equal(E.quantity(s,'ore'),1);assert.equal(s.gold,gold+20);assert.equal(E.claimTownMission(s),false);s.inventory.essence=4;assert.ok(E.claimTownMission(s));assert.equal(E.quantity(s,'essence'),1);
});
test('market price, stock gates, valuable equipped item and private materials are safe; crafting spends resources',()=>{
 let s=hero(),g=s.gold,p=E.quantity(s,'potion');assert.ok(E.townBuy(s,'potion'));assert.equal(s.gold,g-12);assert.equal(E.quantity(s,'potion'),p+1);assert.equal(E.townBuy(s,'aurora'),false);assert.ok(E.townSell(s,'potion'));assert.equal(s.gold,g-8);assert.equal(E.sellPrice('potion'),4);s.inventory.key=1;assert.equal(E.townSell(s,'key'),false);s.inventory.sword=1;s.equip.weapon='sword';assert.equal(E.townSell(s,'sword'),false);let herb=E.quantity(s,'herb');assert.ok(E.townCraft(s,'potion'));assert.equal(E.quantity(s,'herb'),herb-2);assert.equal(E.quantity(s,'potion'),p+2);
});
test('inn charges only for healing; legacy saves add neutral state; tampered guild records rejected',()=>{
 let s=hero(),g=s.gold;s.hp-=5;assert.ok(E.townRest(s));assert.equal(s.gold,g-8);assert.equal(s.hp,E.stats(s).hp);assert.equal(E.townRest(s),false);delete s.town;let decoded=E.decodeSave(JSON.stringify(s));assert.deepEqual(decoded.town,{guild:null,stage:0});for(let town of [{guild:null,stage:1},{guild:'__proto__',stage:0},{guild:'forge',stage:4},{guild:'lantern',stage:2,extra:true}]){s.town=town;assert.equal(E.decodeSave(JSON.stringify(s)),null)}
});
