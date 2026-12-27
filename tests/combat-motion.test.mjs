import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {battleMotion,battleFrameAt,BATTLE_MS} from '../web/combat-motion.mjs';
import {dungeonAsset,DUNGEON_ATLASES} from '../web/dungeon-assets.mjs';
const hero=()=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules:'d20',seed:123});
const engage=s=>{const e=s.floor.objects.find(o=>o.kind==='enemy'&&!o.elite);s.combat=e.id;return e};
test('optional visual events do not change state, random sequence or saved schema',()=>{
 let a=hero(),e=engage(a),b=structuredClone(a),events=[],random=()=>.51;
 assert.equal(E.fight(a,'attack',random,events),true);
 assert.equal(E.fight(b,'attack',random),true);
 assert.deepEqual(a,b);assert.equal(events[0].side,'hero');assert.equal(events[0].damage,e.maxHp-e.hp);
 assert.ok(E.decodeSave(JSON.stringify(a)));assert.ok(!JSON.stringify(a).includes('"side"'));
});
test('misses generate attack animations, not false impact; enemy misses generate counter motion',()=>{
 const s=hero(),e=engage(s),events=[];assert.ok(E.fight(s,'attack',()=>0,events));assert.deepEqual(events.map(x=>[x.side,x.damage]),[['hero',0],['enemy',0]]);
 const b=battleMotion(events,'attack',s.classId,e,0);assert.ok(battleFrameAt(b,.28*BATTLE_MS).swing>0);assert.equal(battleFrameAt(b,.40*BATTLE_MS).impact,0);assert.ok(battleFrameAt(b,.72*BATTLE_MS).lunge>0);assert.equal(battleFrameAt(b,.85*BATTLE_MS).recoil,0);
});
test('kill is animated as collapse from the immutable pre-action snapshot without another turn',()=>{
 const s=hero(),e=engage(s);e.hp=1;const snapshot={...e},events=[];assert.ok(E.fight(s,'attack',()=>.999,events));assert.equal(events.length,1);assert.equal(events[0].damage,1);assert.equal(events[0].killed,true);assert.equal(s.combat,null);
 const b=battleMotion(events,'attack',s.classId,snapshot,0);assert.equal(b.target.hp,1);assert.equal(b.target.dead,false);assert.ok(battleFrameAt(b,.45*BATTLE_MS).impact>0);assert.ok(battleFrameAt(b,.75*BATTLE_MS).fall>0);assert.equal(battleFrameAt(b,BATTLE_MS).fall,1);assert.equal(battleFrameAt(b,BATTLE_MS).done,true);assert.equal(s.kills,1);
});
test('guard and healing counter frames do not invent hero strikes; ranger signature no counter',()=>{
 const s=hero(),e=engage(s),events=[];assert.ok(E.fight(s,'guard',()=>.99,events));assert.deepEqual(events.map(x=>x.side),['enemy']);
 const b=battleMotion(events,'guard','warrior',e,0);assert.ok(battleFrameAt(b,.4*BATTLE_MS).guard>0);assert.equal(battleFrameAt(b,.4*BATTLE_MS).swing,0);assert.ok(battleFrameAt(b,.61*BATTLE_MS).recoil>0);
 const ranger=E.createHero({name:'Tester',race:'human',classId:'ranger',talent:'fury',rules:'d20',seed:123});ranger.level=3;ranger.mp=E.stats(ranger).mp;engage(ranger);let arrows=[];assert.ok(E.fight(ranger,'special',()=>0,arrows));assert.equal(arrows.length,1);assert.equal(battleMotion(arrows,'special','ranger',e,0).counter,null);
});
test('invalid actions produce no animation and all floor monsters and props resolve to valid atlas cells',()=>{
 const a=hero();engage(a);let events=[];assert.equal(E.fight(a,'invalid',()=>0,events),false);assert.equal(events.length,0);
 let monsters=new Set();for(let d=1;d<=6;d++){const f=E.makeFloor(1,d);for(const e of f.objects){const ref=dungeonAsset(e,d);assert.ok(ref,e.kind);const spec=DUNGEON_ATLASES[ref.atlas];assert.ok(ref.index>=0&&ref.index<spec.rows*spec.columns);if(['enemy','boss'].includes(e.kind))monsters.add(ref.atlas+':'+ref.index)}}
 assert.equal(monsters.size,30);assert.equal(dungeonAsset({kind:'enemy',variant:99},1),null);assert.equal(dungeonAsset({kind:'boss'},7),null);
});
