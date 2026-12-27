import test from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {createLevelTracker,combineLevelEvents,developmentChoices,spendDevelopment,pointWord} from '../web/level-progress.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';

const hero=(rules='classic')=>E.createHero({name:'Tester',race:'human',classId:'warrior',talent:'fury',rules,seed:123});

test('one multi-level event from real boss victory, no phantom repeat on renders or save changes',()=>{
  const s=hero(),tracker=createLevelTracker();
  s.xp=E.xpNeed(s)-1;tracker.reset(s);
  assert.equal(tracker.observe(s),null);
  const boss=s.floor.objects.find(o=>o.kind==='boss');
  s.combat=boss.id;boss.hp=1;assert.ok(E.fight(s,'attack',()=>.5));
  const result=tracker.observe(s);
  assert.deepEqual(result,{from:1,to:3,levels:2,gainedPoints:2});
  assert.equal(s.points,2);assert.equal(tracker.observe(s),null);
  assert.ok(E.train(s,'atk'));assert.equal(s.points,1);assert.equal(tracker.observe(s),null);
  s.xp=E.xpNeed(s)-1; // a later real reward
  assert.ok(E.joinGuild(s,'lantern'));s.kills=5;assert.ok(E.claimTownMission(s));
  const next=tracker.observe(s);
  assert.deepEqual(next,{from:3,to:4,levels:1,gainedPoints:1});
  assert.deepEqual(combineLevelEvents(result,next),{from:1,to:4,levels:3,gainedPoints:3});
});

test('observer detects actual regional or floor rewards, not failed mission or XP without crossing',()=>{
  const s=hero(),tracker=createLevelTracker();
  s.depth=2;s.floor=E.makeFloor(s.seed,2);s.x=s.y=1;s.heading=E.initialHeading(s);E.reveal(s);
  assert.ok(E.cityVisit(s,'iron'));tracker.reset(s);
  assert.equal(E.claimCityStory(s,'iron','marshal'),false);assert.equal(tracker.observe(s),null);
  s.xp=E.xpNeed(s)-1;s.kills=12;assert.ok(E.claimCityStory(s,'iron','marshal'));
  assert.deepEqual(tracker.observe(s),{from:1,to:2,levels:1,gainedPoints:1});
  assert.equal(E.claimCityStory(s,'iron','marshal'),false);assert.equal(tracker.observe(s),null);
  // A distinct floor quest pays real XP but the current threshold is not crossed.
  s.xp=0;
  let slain=0,opened=0;
  for(const o of s.floor.objects){if(['enemy','boss'].includes(o.kind)&&slain<5){o.dead=true;o.hp=0;slain++}if(['chest','cache'].includes(o.kind)&&opened<3){o.opened=true;opened++}}
  assert.ok(E.claimQuest(s));assert.equal(s.level,2);assert.equal(tracker.observe(s),null);
});

test('new hero, reload, import and already-capped XP do not generate false notices',()=>{
  const tracker=createLevelTracker(),s=hero();
  assert.equal(tracker.observe(s),null);
  const copy=hero();copy.level=9;copy.points=5;
  assert.equal(tracker.observe(copy),null);assert.equal(tracker.observe(copy),null);
  copy.points=4;assert.equal(tracker.observe(copy),null);
  const restored={...copy};assert.equal(tracker.observe(restored),null);
  tracker.reset(s);assert.equal(tracker.observe(s),null);
  tracker.reset(null);assert.equal(tracker.observe(copy),null);
  copy.level=50;copy.points=0;tracker.reset(copy);copy.xp+=10000;assert.equal(tracker.observe(copy),null);
  assert.equal(combineLevelEvents(null,null),null);
  assert.deepEqual(combineLevelEvents({from:2,to:3,levels:1,gainedPoints:1},{from:6,to:7,levels:1,gainedPoints:1}),
    {from:6,to:7,levels:1,gainedPoints:1});
  assert.equal(pointWord(1),'очко');assert.equal(pointWord(2),'очка');assert.equal(pointWord(11),'очков');
});

test('point spending shares real engine reserve, gates active combat, capped abilities and completed chapter',()=>{
  const s=hero('d20');s.level=3;s.points=2;
  const before=JSON.stringify(s),choices=developmentChoices(s);
  assert.equal(choices.basic.length,4);assert.equal(choices.abilities.length,6);assert.equal(JSON.stringify(s),before);
  const max=E.stats(s).hp;assert.ok(spendDevelopment(s,'basic','hp',fn=>fn()));
  assert.equal(s.points,1);assert.equal(E.stats(s).hp,max+10);
  const strength=E.abilities(s).str;assert.ok(spendDevelopment(s,'ability','str',fn=>fn()));
  assert.equal(s.points,0);assert.equal(E.abilities(s).str,strength+1);
  assert.equal(spendDevelopment(s,'basic','atk',()=>assert.fail('Spent unavailable point')),false);
  s.points=1;s.combat=s.floor.objects.find(o=>o.kind==='enemy').id;
  assert.ok(developmentChoices(s).basic.every(c=>!c.enabled));
  assert.equal(spendDevelopment(s,'ability','str',()=>assert.fail('Combat bypass')),false);
  s.combat=null;s.won=true;
  assert.equal(spendDevelopment(s,'basic','hp',()=>assert.fail('Won bypass')),false);
  s.won=false;s.d20.abilityTraining.str=20;
  assert.equal(spendDevelopment(s,'ability','str',()=>assert.fail('Cap bypass')),false);
  assert.equal(spendDevelopment(s,'unknown','atk',()=>assert.fail('Unknown bypass')),false);
});

test('level UI only belongs to the public solo shell',()=>{
  assert.equal(publicShellPath('/level-progress.mjs'),true);assert.equal(publicShellPath('/level-progress.css'),true);
  assert.equal(publicShellPath('/account.mjs'),false);
});
