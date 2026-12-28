import {test} from 'node:test';
import assert from 'node:assert/strict';
import * as E from '../web/engine.mjs';
import {trialDefinition,CLUE_SOURCES,answerCorrect,runeRewards} from '../web/rune-trials.mjs';
import {initRunePuzzle,runeSummary} from '../web/rune-trial-ui.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
const hero=(depth=1,rules='classic',seed=42)=>{const s=E.createHero({name:'Tester',race:'human',classId:'mage',talent:'wisdom',seed,rules});s.depth=depth;s.floor=E.makeFloor(s.seed,depth);return s};
const decode=s=>E.decodeSave(JSON.stringify(s));
function visitAltar(s){const o=s.floor.objects.find(o=>o.kind==='altar');s.x=o.x;s.y=o.y;E.reveal(s)}
function discover(s){
 for(const secret of E.secretLocations(s)){
  s.x=secret.x;s.y=secret.y;E.reveal(s);assert.ok(E.resolveSecret(s,secret.id,'safe',()=>.5));
 }
}
test('six distinct themes, 24 actual rune IDs, deterministic independent of mutations and useful seed variation',()=>{
 const ids=new Set(),answers=new Set();
 for(let depth=1;depth<=6;depth++){
  for(let seed=1;seed<=100;seed++){
   const a=trialDefinition(seed,depth),b=trialDefinition(seed,depth);
   assert.deepEqual(a,b);assert.equal(a.def.runes.length,4);assert.equal(a.answer.length,3);assert.equal(new Set(a.answer).size,3);
   assert.ok(a.answer.every(k=>a.def.runes.some(r=>r.id===k)));assert.equal(Object.keys(a.clues).length,3);
   assert.ok(a.clues.inscription&&a.clues.reliquary&&a.clues.echo);
   if(depth===1)answers.add(a.answer.join('/'));
  }
  for(const r of E.RUNE_TRIALS[depth-1].runes)ids.add(r.id);
 }
 assert.equal(ids.size,24);assert.ok(answers.size>12);
 assert.ok(publicShellPath('/rune-trials.mjs')&&publicShellPath('/rune-trial-ui.mjs'));
});
test('clues remain hidden until an actual mystery is resolved, including a failed risk; no puzzle coordinate changes',()=>{
 const s=hero(),initial=JSON.stringify(s.floor.objects),locations=E.secretLocations(s);
 assert.equal(E.runeTrialStatus(s).count,0);assert.equal(E.runeTrialStatus(s).clues.filter(c=>c.text).length,0);
 const o=locations[0];s.x=o.x;s.y=o.y;
 assert.ok(E.resolveSecret(s,o.id,'risk',()=>.99));assert.equal(s.secrets['1:'+o.id].success,false);
 const v=E.runeTrialStatus(s);assert.equal(v.count,1);assert.equal(v.clues.filter(c=>c.text).length,1);assert.equal(v.clues.find(c=>c.id===o.id).text,trialDefinition(s.seed,1).clues[o.id]);
 assert.equal(JSON.stringify(s.floor.objects),initial);assert.deepEqual(E.secretLocations(s),locations);
 assert.equal(E.resolveSecret(s,o.id,'safe'),false);assert.equal(E.runeTrialStatus(s).count,1);
});
test('all six puzzles can be solved from discovered clues in both rules modes, no extra RNG, correct reward choice once',()=>{
 for(let depth=1;depth<=6;depth++)for(const rules of ['classic','d20']){
  const s=hero(depth,rules);discover(s);
  assert.equal(E.runeTrialStatus(s).count,3);
  const a=trialDefinition(s.seed,s.depth).answer;
  visitAltar(s);let before=JSON.stringify(s);assert.ok(E.runeTrialStatus(s).canSolve);
  assert.equal(E.submitRuneTrial(s,['constructor','__proto__','bad']),false);assert.equal(JSON.stringify(s),before);
  assert.equal(E.submitRuneTrial(s,[a[0],a[0],a[2]]),false);assert.equal(JSON.stringify(s),before);
  assert.equal(E.submitRuneTrial(s,a),true);assert.ok(E.runeTrialStatus(s).record.solved);assert.equal(E.submitRuneTrial(s,a),false);
  assert.deepEqual(E.runeTrialStatus(s).record,{mistakes:0,solved:true,reward:null});assert.ok(decode(s));
  const reward=rules==='classic'?'treasure':'wisdom',r=runeRewards(depth)[reward],g=s.gold,inv={...s.inventory};
  assert.ok(E.claimRuneTrial(s,reward));assert.equal(s.gold,g+r.gold);
  for(const [id,n] of Object.entries(r.items))assert.equal(E.quantity(s,id),(inv[id]||0)+n);
  assert.equal(E.claimRuneTrial(s,reward),false);assert.equal(E.claimRuneTrial(s,reward==='wisdom'?'treasure':'wisdom'),false);assert.ok(decode(s));
 }
});
test('cannot remotely solve, cannot bypass clues or enter during combat; malformed input is free',()=>{
 const s=hero(),a=trialDefinition(s.seed,s.depth).answer;visitAltar(s);let before=JSON.stringify(s);
 assert.equal(E.submitRuneTrial(s,a),false);assert.equal(JSON.stringify(s),before);
 discover(s);let here=E.at(s);assert.notEqual(here?.kind,'altar');before=JSON.stringify(s);assert.equal(E.submitRuneTrial(s,a),false);assert.equal(JSON.stringify(s),before);
 visitAltar(s);s.combat='fake';assert.equal(E.submitRuneTrial(s,a),false);s.combat=null;s.won=true;assert.equal(E.submitRuneTrial(s,a),false);
 assert.equal(E.claimRuneTrial(s,'treasure'),false);
});
test('three mistakes spend bounded MP, persist, lock until real camp rest and never change correct order',()=>{
 let s=hero();discover(s);visitAltar(s);const v=trialDefinition(s.seed,s.depth),bad=[...v.answer].reverse(),m=s.mp;
 for(let i=1;i<=3;i++){assert.ok(E.submitRuneTrial(s,bad));assert.equal(s.runeTrials[1].mistakes,i);assert.equal(s.mp,Math.max(0,m-i*4))}
 assert.equal(E.runeTrialStatus(s).locked,true);const before=JSON.stringify(s);assert.equal(E.submitRuneTrial(s,v.answer),false);assert.equal(E.rest(s),false);assert.equal(JSON.stringify(s),before);
 s=decode(s);assert.ok(s);s.x=s.y=1;assert.ok(E.rest(s));assert.equal(s.runeTrials[1].mistakes,0);assert.equal(E.runeTrialStatus(s).locked,false);visitAltar(s);assert.ok(E.submitRuneTrial(s,v.answer));
});
test('full bag or gold refuses payout without consuming solved lock; other reward or freeing capacity works',()=>{
 const s=hero();discover(s);visitAltar(s);assert.ok(E.submitRuneTrial(s,trialDefinition(s.seed,1).answer));
 s.inventory.crystal=999;let before=JSON.stringify(s);assert.equal(E.claimRuneTrial(s,'treasure'),false);assert.equal(JSON.stringify(s),before);
 s.gold=1000000;before=JSON.stringify(s);assert.equal(E.claimRuneTrial(s,'wisdom'),false);assert.equal(JSON.stringify(s),before);
 s.gold=20;assert.ok(E.claimRuneTrial(s,'wisdom'));assert.equal(E.runeTrialStatus(s).record.reward,'wisdom');
});
test('older saves with found mysteries unlock all clues without introducing new data; impossible records rejected',()=>{
 const s=hero();discover(s);delete s.runeTrials;let old=decode(s);assert.ok(old);assert.deepEqual(old.runeTrials,{});assert.equal(E.runeTrialStatus(old).count,3);
 for(const malformed of [null,[],{2:{mistakes:0,solved:true,reward:null}},{1:{mistakes:4,solved:false,reward:null}},{1:{mistakes:1,solved:true,reward:null}},{1:{mistakes:0,solved:false,reward:'wisdom'}},{1:{mistakes:0,solved:true,reward:'__proto__'}},{1:{mistakes:0,solved:true,reward:null,answer:[]}},{1:{mistakes:0,solved:'true',reward:null}}]){
  old.runeTrials=malformed;assert.equal(decode(old),null)
 }
 old=hero();old.runeTrials={1:{mistakes:0,solved:true,reward:'treasure'}};assert.equal(decode(old),null)
});
test('journal sees only reached floors and solved progress stays after descending',()=>{
 const s=hero();discover(s);visitAltar(s);assert.ok(E.submitRuneTrial(s,trialDefinition(s.seed,1).answer));assert.ok(E.claimRuneTrial(s,'treasure'));
 assert.equal(E.runeTrialStatus(s,2),null);const boss=s.floor.objects.find(o=>o.kind==='boss'),exit=s.floor.objects.find(o=>o.kind==='exit');boss.dead=true;boss.hp=0;s.x=exit.x;s.y=exit.y;
 assert.ok(E.descend(s));assert.equal(E.runeTrialStatus(s,1).record.reward,'treasure');assert.equal(E.runeTrialStatus(s,2).count,0);
 assert.equal(runeSummary(s,1),'Дар получен');assert.ok(decode(s))
});
class N{
 constructor(tag,text='',cls=''){this.tag=tag;this.text=text;this.cls=cls;this.children=[];this.style={};this.attributes={};this.value=''}
 append(...nodes){this.children.push(...nodes)}
 replaceChildren(...nodes){this.children=nodes}
 setAttribute(k,v){this.attributes[k]=v}
 addEventListener(){}
 list(){return [this,...this.children.flatMap(n=>n.list())]}
}
const node=(...args)=>new N(...args);
const button=(text,fn,cls='',disabled=false)=>Object.assign(node('button',text,cls),{fn,disabled});
test('actual puzzle renderer exposes found clues only, three selectable unique runes, unlocks and gives one reward',()=>{
 const s=hero(),root=node('div'),select=node('select'),ui=initRunePuzzle({state:()=>s,root,depthSelect:select,node,button,submit:seq=>E.submitRuneTrial(s,seq),claim:id=>E.claimRuneTrial(s,id)});
 ui.open();assert.ok(!root.list().some(n=>n.tag==='button'));assert.equal(root.list().filter(n=>n.text==='Раскрой соответствующую тайну в лабиринте.').length,3);
 discover(s);visitAltar(s);ui.refresh();let list=root.list(),action=list.find(n=>n.text==='Активировать печать');assert.ok(action.disabled);
 const answer=trialDefinition(s.seed,s.depth).answer;
 for(const id of answer){let r=E.RUNE_TRIALS[0].runes.find(r=>r.id===id);let b=root.list().find(n=>n.attributes['aria-label']==='Руна '+r.name);assert.ok(b&&!b.disabled);b.fn();assert.ok(root.list().find(n=>n.attributes['aria-label']==='Руна '+r.name).disabled)}
 action=root.list().find(n=>n.text==='Активировать печать');assert.ok(!action.disabled);action.fn();
 assert.ok(root.list().some(n=>n.text==='Забрать: Сокровища'));root.list().find(n=>n.text==='Забрать: Сокровища').fn();
 assert.ok(root.list().some(n=>n.text.includes('Ты уже забрал дар: Сокровища')));assert.ok(!root.list().some(n=>n.text==='Забрать: Знания'));
});
import {altarRuneSignal} from '../web/rune-trials.mjs';
test('altar indicator reveals neither hidden clues nor coordinates; only ready/open lock glows',()=>{
 const s=hero();assert.equal(altarRuneSignal(s),null);
 discover(s);assert.equal(altarRuneSignal(s),'ready');visitAltar(s);
 const a=trialDefinition(s.seed,s.depth).answer;assert.ok(E.submitRuneTrial(s,a));assert.equal(altarRuneSignal(s),'open');
 assert.ok(E.claimRuneTrial(s,'treasure'));assert.equal(altarRuneSignal(s),null);
});
