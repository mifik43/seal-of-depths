import test from 'node:test';
import assert from 'node:assert/strict';
import {createRoom,joinRoom,applyAction,publicRoom} from '../worker/coop.mjs';

const HEROES=[
  {ownerId:'opaque-owner-id',name:'Ариан',race:'human',classId:'warrior'},
  {userId:'opaque-mage-id',name:'Элира',race:'elf',classId:'mage'},
  {userId:'opaque-ranger-id',name:'Тар',race:'orc',classId:'ranger'},
  {userId:'opaque-cleric-id',name:'Брин',race:'dwarf',classId:'cleric'}
];
const low=()=>0,high=()=>0.999999;
function scripted(...values){
  let index=0;
  return ()=>{assert.ok(index<values.length,'unexpected random draw');return values[index++];};
}
function room(n=2){
  let state=createRoom(HEROES[0]);
  for(let i=1;i<n;i++)state=joinRoom(state,HEROES[i]);
  return state;
}
function start(n=2){
  return applyAction(room(n),HEROES[0].ownerId,{type:'start'});
}
function who(state){return state.players[state.currentTurn].userId;}
function act(state,action,rng=low){
  const copy=structuredClone(state);
  const result=applyAction(state,who(state),action,rng);
  assert.deepEqual(state,copy,'action mutated original');
  assert.equal(result.revision,state.revision+1);
  return result;
}
function rejects(code,fn){assert.throws(fn,error=>error instanceof Error&&error.code===code);}
function combat(n=2,rng=high){return act(start(n),{type:'check'},rng);}

test('Room creation, capacity, membership, start authority, immutable joins and strict public projection',()=>{
  let state=room(1);
  const initial=structuredClone(state);
  assert.equal(state.stage,'lobby');
  assert.equal(state.currentTurn,null);
  assert.equal(state.room,null);
  assert.deepEqual(publicRoom(state,HEROES[0].ownerId).allowedActions,[]);
  rejects('NOT_ENOUGH_PLAYERS',()=>applyAction(state,HEROES[0].ownerId,{type:'start'}));
  rejects('WRONG_PHASE',()=>applyAction(state,HEROES[0].ownerId,{type:'attack'}));
  rejects('NOT_MEMBER',()=>publicRoom(state,'outsider'));
  rejects('NOT_MEMBER',()=>applyAction(state,'outsider',{type:'start'}));
  state=joinRoom(state,HEROES[1]);
  assert.equal(state.revision,1);assert.deepEqual(initial.players,[initial.players[0]]);
  assert.equal(initial.players.length,1);
  rejects('NOT_OWNER',()=>applyAction(state,HEROES[1].userId,{type:'start'}));
  rejects('ALREADY_JOINED',()=>joinRoom(state,HEROES[1]));
  rejects('INVALID_INPUT',()=>joinRoom(state,{userId:'x',name:'X',race:'prototype',classId:'mage'}));
  rejects('INVALID_INPUT',()=>joinRoom(state,{userId:'x',name:'',race:'human',classId:'mage'}));
  rejects('INVALID_INPUT',()=>joinRoom(state,{userId:'x',name:'a'.repeat(41),race:'human',classId:'mage'}));
  rejects('INVALID_INPUT',()=>joinRoom(state,{userId:'x',name:'a\u202Eb',race:'human',classId:'mage'}));
  state=joinRoom(state,HEROES[2]);state=joinRoom(state,HEROES[3]);
  rejects('ROOM_FULL',()=>joinRoom(state,{userId:'fifth',name:'Пятый',race:'human',classId:'mage'}));
  const owner=publicRoom(state,HEROES[0].ownerId);
  assert.equal(owner.isOwner,true);assert.equal(owner.yourSlot,0);
  assert.deepEqual(owner.allowedActions,['start']);
  const other=publicRoom(state,HEROES[3].userId);
  assert.equal(other.yourSlot,3);assert.equal(other.isOwner,false);assert.deepEqual(other.allowedActions,[]);
  for(const view of [owner,other]){
    const encoded=JSON.stringify(view);
    assert.ok(!encoded.includes('opaque-owner-id')&&!encoded.includes('opaque-mage-id')&&!encoded.includes('opaque-ranger-id')&&!encoded.includes('opaque-cleric-id'));
    assert.equal(view.players.length,4);assert.equal(view.players[0].owner,true);
    assert.ok(!Object.hasOwn(view,'ownerId'));
    assert.ok(view.players.every(p=>!Object.hasOwn(p,'userId')));
  }
  other.players[0].hp=0;other.log[0].text='tampered';
  assert.ok(state.players[0].hp>0);assert.notEqual(state.log[0].text,'tampered');
  const started=applyAction(state,HEROES[0].ownerId,{type:'start'});
  assert.equal(started.stage,'active');assert.equal(started.room.phase,'event');assert.equal(started.currentTurn,0);
  assert.deepEqual(publicRoom(started,HEROES[0].ownerId).allowedActions,['check','cautious']);
  assert.deepEqual(publicRoom(started,HEROES[1].userId).allowedActions,[]);
  rejects('ROOM_STARTED',()=>joinRoom(started,{userId:'stranger',name:'Тень',race:'human',classId:'mage'}));
  rejects('ROOM_STARTED',()=>applyAction(started,HEROES[0].ownerId,{type:'start'}));
  rejects('NOT_YOUR_TURN',()=>applyAction(started,HEROES[1].userId,{type:'check'}));
  rejects('WRONG_PHASE',()=>applyAction(started,HEROES[0].ownerId,{type:'attack'}));
  assert.equal(state.stage,'lobby');
});

test('User-supplied damage, dice, HP and extra action fields cannot change server outcome',()=>{
  const state=start(),copy=structuredClone(state),actor=who(state);
  for(const action of [{type:'check',roll:20},{type:'check',hp:99999},{type:'check',damage:99999},{type:'advance',roomIndex:2}]){
    rejects('INVALID_ACTION',()=>applyAction(state,actor,action,()=>0.5));
  }
  rejects('INVALID_ACTION',()=>applyAction(state,actor,{type:'victory'}));
  rejects('INVALID_ACTION',()=>applyAction(state,actor,null));
  rejects('RNG',()=>applyAction(state,actor,{type:'check'},()=>1));
  rejects('RNG',()=>applyAction(state,actor,{type:'check'},()=>NaN));
  assert.deepEqual(state,copy);
});

test('Natural 1 fails an event and trap costs HP, natural 20 succeeds and weakens first enemy',()=>{
  const base=start();
  const fail=act(base,{type:'check'},low);
  assert.equal(fail.room.event.roll.face,1);assert.equal(fail.room.event.success,false);
  assert.equal(fail.players[0].hp,base.players[0].hp-6);
  assert.equal(fail.room.enemy.hp,fail.room.enemy.maxHp);
  assert.equal(fail.progress.treasures,0);assert.equal(fail.currentTurn,1);
  const ok=act(base,{type:'check'},high);
  assert.equal(ok.room.event.roll.face,20);assert.equal(ok.room.event.success,true);
  assert.equal(ok.progress.treasures,1);
  assert.equal(ok.room.enemy.hp,ok.room.enemy.maxHp-Math.ceil(ok.room.enemy.maxHp*.15));
  assert.equal(ok.players[0].hp,base.players[0].hp);
});

test('Combat d20 miss, critical, response, class resource use, guard and strict turn',()=>{
  const state=combat();
  assert.equal(state.currentTurn,1);
  rejects('NOT_YOUR_TURN',()=>applyAction(state,HEROES[0].ownerId,{type:'attack'}));
  rejects('WRONG_PHASE',()=>applyAction(state,who(state),{type:'check'}));
  rejects('WRONG_PHASE',()=>applyAction(state,who(state),{type:'advance'}));
  const miss=act(state,{type:'attack'},scripted(0,0)); // attack and retaliation both natural 1
  assert.equal(miss.room.enemy.hp,state.room.enemy.hp);
  assert.deepEqual(miss.players.map(p=>p.hp),state.players.map(p=>p.hp));
  const skill=act(state,{type:'skill'},scripted(.999,0,0));
  const mage=state.players[1],after=skill.players[1];
  assert.equal(mage.mp-after.mp,7);
  const expected=Math.min(state.room.enemy.hp,(mage.attack+1+9)*2); // mage ignores armor, critical
  assert.equal(state.room.enemy.hp-skill.room.enemy.hp,expected);
  assert.equal(after.hp,mage.hp);
  rejects('BAD_TARGET',()=>applyAction(state,who(state),{type:'skill',targetSlot:0},low));
  const noMana=structuredClone(state);noMana.players[1].mp=0;
  rejects('NO_MANA',()=>applyAction(noMana,who(noMana),{type:'skill'},low));
  assert.ok(!publicRoom(noMana,who(noMana)).allowedActions.includes('skill'));
  const protectedState=act(noMana,{type:'guard'},scripted(.999,.999));
  const enemy=state.room.enemy;
  assert.equal(protectedState.players[1].mp,5);
  assert.equal(state.players[1].hp-protectedState.players[1].hp,Math.ceil(Math.max(1,enemy.attack+6-mage.defense)*2/3));
  assert.equal(protectedState.currentTurn,0);
});

test('Heal consumes only actor potions, revives allies and cannot exceed limits',()=>{
  let state=combat();
  rejects('FULL_HP',()=>applyAction(state,who(state),{type:'heal'},low));
  rejects('BAD_TARGET',()=>applyAction(state,who(state),{type:'heal',targetSlot:4},low));
  rejects('BAD_TARGET',()=>applyAction(state,who(state),{type:'heal',targetSlot:'0'},low));
  state=structuredClone(state);state.players[0].hp=0;
  const after=act(state,{type:'heal',targetSlot:0},low);
  assert.equal(after.players[0].hp,24);assert.equal(after.players[0].potions,state.players[0].potions);
  assert.equal(after.players[1].potions,state.players[1].potions-1);
  assert.equal(after.currentTurn,0);
  let none=structuredClone(state);none.players[1].potions=0;
  rejects('NO_POTION',()=>applyAction(none,who(none),{type:'heal',targetSlot:0},low));
  assert.ok(!publicRoom(none,who(none)).allowedActions.includes('heal'));
  let capped=structuredClone(state);capped.players[0].hp=capped.players[0].maxHp-1;
  capped=act(capped,{type:'heal',targetSlot:0},low);
  assert.equal(capped.players[0].hp,capped.players[0].maxHp);
});

test('Cleric talent heals selected teammate even if attack misses, protects against negative health',()=>{
  let state=combat(4);
  // Current mage; skip mage and ranger with harmless counterattack rolls.
  state=act(state,{type:'pass'},low);state=act(state,{type:'pass'},low);
  assert.equal(state.currentTurn,3);
  const wounded=structuredClone(state);wounded.players[0].hp=0;
  const result=act(wounded,{type:'skill',targetSlot:0},scripted(0,0));
  assert.equal(result.players[0].hp,14);
  assert.equal(wounded.players[3].mp-result.players[3].mp,6);
  assert.equal(result.currentTurn,0);
});

test('Cooperative defeat skips fallen heroes, records terminal loss and forbids further actions',()=>{
  let state=combat();
  state=structuredClone(state);state.players.forEach(p=>{p.hp=1;});
  let after=act(state,{type:'pass'},scripted(.999,.999));
  assert.equal(after.players[1].hp,0);assert.equal(after.currentTurn,0);assert.equal(after.stage,'active');
  assert.deepEqual(publicRoom(after,HEROES[1].userId).allowedActions,[]);
  after=act(after,{type:'pass'},scripted(.999,.999));
  assert.equal(after.stage,'lost');assert.equal(after.currentTurn,null);
  assert.ok(after.players.every(p=>p.hp===0));
  rejects('FINISHED',()=>applyAction(after,HEROES[0].ownerId,{type:'start'}));
  rejects('FINISHED',()=>applyAction(after,HEROES[1].userId,{type:'heal'}));
  assert.deepEqual(publicRoom(after,HEROES[0].ownerId).allowedActions,[]);
});

test('Complete three-room campaign, scaling, shared progress and terminal victory',()=>{
  for(const size of [2,3,4]){
    let state=start(size),steps=0;
    while(state.stage==='active'){
      steps++;assert.ok(steps<80,'campaign failed to finish');
      if(state.room.phase==='event'){
        state=act(state,{type:'check'},high);
        const first=state.room.enemy;
        assert.ok(first.hp>0&&first.maxHp>=24+14*size);
        assert.equal(first.boss,state.roomIndex!==0);
      }else if(state.room.phase==='cleared')state=act(state,{type:'advance'});
      else state=act(state,{type:'attack'},scripted(.999,.999,0));
    }
    assert.equal(state.stage,'won');assert.equal(state.roomIndex,2);assert.equal(state.room.phase,'cleared');
    assert.equal(state.currentTurn,null);assert.equal(state.progress.roomsCleared,3);assert.equal(state.progress.treasures,6);
    assert.ok(state.players.every(p=>p.hp>0));
    const users=state.players.map(p=>p.userId);
    for(const id of users){
      const view=publicRoom(state,id);
      assert.equal(view.progress.roomsCleared,3);assert.ok(view.room.enemy.boss);
      assert.deepEqual(view.allowedActions,[]);
    }
    rejects('FINISHED',()=>applyAction(state,state.ownerId,{type:'advance'}));
  }
});

test('Bounded log/revision and JSON roundtrip, no client-provided hidden fields in view',()=>{
  let state=combat(2);
  for(let i=0;i<100;i++)state=act(state,{type:'pass'},low);
  assert.equal(state.log.length,60);
  assert.ok(state.seq>60);
  assert.ok(state.log.every((e,i)=>!i||e.seq===state.log[i-1].seq+1));
  assert.equal(state.log.at(-1).seq,state.seq);
  state=JSON.parse(JSON.stringify(state));
  state.privateToken='hiddenToken';state.players[1].private='privatePlayerData';state.room.enemy.internal='privateEnemyData';
  state.log[0].private='privateLogData';
  const encoded=JSON.stringify(publicRoom(state,state.ownerId));
  for(const secret of ['hiddenToken','privatePlayerData','privateEnemyData','privateLogData','opaque-mage-id']){
    assert.ok(!encoded.includes(secret),secret);
  }
  assert.equal(act(state,{type:'pass'},low).revision,state.revision+1);
  assert.ok(state.log.length<=60);
});

test('Several deterministic varied playthroughs remain valid, with stable defeat or victory',()=>{
  for(let seed=1;seed<=20;seed++){
    let x=seed;
    const rng=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296;};
    let state=start(2+(seed%3));
    for(let i=0;i<240&&state.stage==='active';i++){
      const actor=state.players[state.currentTurn],view=publicRoom(state,actor.userId);
      assert.ok(actor.hp>0);
      let action={type:state.room.phase==='event'?'check':state.room.phase==='cleared'?'advance':'attack'};
      if(state.room.phase==='combat'){
        const injured=state.players.find(p=>p.hp<p.maxHp/2);
        if(view.allowedActions.includes('heal')&&injured)action={type:'heal',targetSlot:injured.slot};
        else if(view.allowedActions.includes('skill'))action=actor.classId==='cleric'&&injured?{type:'skill',targetSlot:injured.slot}:{type:'skill'};
        else if(actor.mp<2&&rng()>.7)action={type:'guard'};
      }
      state=act(state,action,rng);
      assert.ok(state.players.every(p=>p.hp>=0&&p.hp<=p.maxHp&&p.mp>=0&&p.mp<=p.maxMp));
      if(state.stage==='active')assert.ok(state.players[state.currentTurn].hp>0);
    }
    assert.ok(['won','lost'].includes(state.stage),'nonterminal campaign '+seed);
  }
});

test('cautious path is neutral, advances turn, logs no fabricated dice, prior room format still accepted',()=>{
 let s=createRoom({ownerId:'a',name:'A',race:'human',classId:'warrior'});s=joinRoom(s,{userId:'b',name:'B',race:'elf',classId:'mage'});delete s.players[0].inspired;delete s.players[1].inspired;s=applyAction(s,'a',{type:'start'},()=>.5);assert.throws(()=>applyAction(s,'b',{type:'cautious'},()=>.5));const old=s.players[0].hp;s=applyAction(s,'a',{type:'cautious'},()=>{throw Error('must not roll')});const v=publicRoom(s,'b');assert.equal(v.room.event.route,'cautious');assert.equal(v.room.event.roll,null);assert.equal(v.room.enemy.hp,v.room.enemy.maxHp);assert.equal(v.progress.treasures,0);assert.equal(s.players[0].hp,old);assert.equal(v.currentTurn,1);assert.ok(v.allowedActions.includes('aid'));
});
test('aid uses mana, only living other ally, adds exactly +2 to next attack then consumed',()=>{
 let s=createRoom({ownerId:'a',name:'A',race:'human',classId:'warrior'});s=joinRoom(s,{userId:'b',name:'B',race:'elf',classId:'mage'});s=applyAction(s,'a',{type:'start'},()=>0);s=applyAction(s,'a',{type:'cautious'},()=>0);let mp=s.players[1].mp;assert.throws(()=>applyAction(s,'b',{type:'aid',targetSlot:1},()=>0));s=applyAction(s,'b',{type:'aid',targetSlot:0},()=>0);assert.equal(s.players[1].mp,mp-4);assert.equal(publicRoom(s,'a').players[0].inspired,true);let base=2+Math.floor(s.players[0].attack/3);s=applyAction(s,'a',{type:'attack'},()=>0);assert.equal(s.players[0].inspired,false);let roll=s.log.findLast(x=>x.actorSlot===0&&x.kind==='roll'&&x.text.includes('Атака'));assert.equal(roll.roll.total,1+base+2);
});
