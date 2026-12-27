/** Server-authoritative cooperative d20 dungeon. No browser or DB dependencies.
 * State is a JSON value; every successful action returns a fresh value. IDs
 * remain private, and users never supply rolls, damage, HP or encounter state.
 * Callers must do membership authentication and CAS the resulting revision.
 */

const RACES=Object.freeze({
  human:{name:'Человек',hp:6,mp:6,atk:1,def:0,checks:{gate:1,shrine:1,seal:1}},
  elf:{name:'Эльф',hp:0,mp:16,atk:2,def:0,checks:{gate:1,shrine:1,seal:2}},
  dwarf:{name:'Дварф',hp:15,mp:0,atk:0,def:2,checks:{gate:2,shrine:1,seal:1}},
  orc:{name:'Орк',hp:10,mp:0,atk:4,def:0,checks:{gate:2,shrine:0,seal:0}}
});
const CLASSES=Object.freeze({
  warrior:{name:'Воин',hp:58,mp:20,atk:9,def:5,skill:'Раскол щита',cost:5,checks:{gate:3,shrine:1,seal:2}},
  mage:{name:'Маг',hp:44,mp:37,atk:8,def:2,skill:'Огненная руна',cost:7,checks:{gate:2,shrine:2,seal:4}},
  ranger:{name:'Следопыт',hp:49,mp:27,atk:10,def:3,skill:'Меткий выстрел',cost:5,checks:{gate:4,shrine:2,seal:2}},
  cleric:{name:'Хранитель',hp:53,mp:30,atk:7,def:4,skill:'Круг света',cost:6,checks:{gate:2,shrine:4,seal:3}}
});
const ROOMS=Object.freeze([
  {
    id:'gate',title:'Врата подземелья',description:'Слева загораются факелы. Каменный страж ждёт в полумраке за плитами-ловушками.',
    eventTitle:'Головоломка древних врат',eventText:'Надо пройти плиточный механизм и ослабить стража. Сова на барельефе указывает на безопасную плиту.',
    dc:12,enemyId:'gatekeeper',enemyName:'Каменный страж',hpBase:24,hpPerPlayer:14,attack:5,defense:2,ac:11,boss:false
  },
  {
    id:'shrine',title:'Лунное святилище',description:'Холодные корни и голубые огни. За разбитым алтарём шевелится ночная тень.',
    eventTitle:'Свет в разбитом алтаре',eventText:'Проверка d20 пробудит целительный источник. При неудаче тень станет сильнее.',
    dc:13,enemyId:'night' ,enemyName:'Ночная химера',hpBase:34,hpPerPlayer:18,attack:7,defense:3,ac:12,boss:true
  },
  {
    id:'seal',title:'Разлом печати',description:'Обсидиановый зал, круг рун и мерцающий осколок в руках Пепельного короля.',
    eventTitle:'Замкнуть печать',eventText:'Прочитайте защитную формулу, чтобы ослабить Пепельного короля перед решающей битвой.',
    dc:14,enemyId:'ashking',enemyName:'Пепельный король',hpBase:46,hpPerPlayer:24,attack:9,defense:4,ac:13,boss:true
  }
]);
const MAX_PLAYERS=4,MIN_PLAYERS=2,MAX_LOG=60,MAX_POTIONS=3,MAX_REVISION=100000;
const STAGES=new Set(['lobby','active','won','lost']);
const TYPES=new Set(['start','attack','skill','guard','heal','advance','pass','check','cautious','aid']);

function fail(code,message){
  const error=new Error(message);error.code=code;throw error;
}
function object(value){return value!==null&&typeof value==='object'&&!Array.isArray(value);}
function int(value,lo=0,hi=Number.MAX_SAFE_INTEGER){return Number.isSafeInteger(value)&&value>=lo&&value<=hi;}
function identity(value){
  if(typeof value==='number'&&int(value,1))return String(value);
  if(typeof value!=='string'||value.length<1||value.length>128||/[\u0000-\u0020\u007f-\u009f]/.test(value))fail('INVALID_INPUT','Некорректный идентификатор игрока.');
  return value;
}
function displayName(value){
  if(typeof value!=='string')fail('INVALID_INPUT','Укажите имя героя.');
  const result=value.trim().normalize('NFC');
  if(!result||Array.from(result).length>40||result.length>80||/[\u0000-\u001f\u007f-\u009f\u202a-\u202e\u2066-\u2069]/.test(result))fail('INVALID_INPUT','Имя героя должно содержать от 1 до 40 видимых символов.');
  return result;
}
function playerStats(race,classId){
  if(typeof race!=='string'||!Object.hasOwn(RACES,race)||typeof classId!=='string'||!Object.hasOwn(CLASSES,classId))fail('INVALID_INPUT','Выберите доступную расу и класс.');
  const r=RACES[race],c=CLASSES[classId];
  return {maxHp:r.hp+c.hp,maxMp:r.mp+c.mp,attack:r.atk+c.atk,defense:r.def+c.def};
}
function newPlayer(input,slot,userId){
  if(!object(input))fail('INVALID_INPUT','Некорректные данные героя.');
  const {name,race,classId}=input,s=playerStats(race,classId);
  return {userId,slot,name:displayName(name),race,classId,hp:s.maxHp,maxHp:s.maxHp,mp:s.maxMp,maxMp:s.maxMp,
    attack:s.attack,defense:s.defense,potions:2,inspired:false};
}
function invalidState(){fail('INVALID_STATE','Состояние комнаты требует восстановления.');}
function verify(state){
  if(!object(state)||state.version!==1||!STAGES.has(state.stage)||!Array.isArray(state.players)||
      state.players.length<1||state.players.length>MAX_PLAYERS||!int(state.revision,0,MAX_REVISION)||
      !int(state.round,0,MAX_REVISION+1)||!int(state.roomIndex,0,ROOMS.length-1)||
      !int(state.seq,0,MAX_REVISION*20+20)||!Array.isArray(state.log)||state.log.length>MAX_LOG||
      !object(state.progress)||state.progress.totalRooms!==ROOMS.length||
      !int(state.progress.roomsCleared,0,ROOMS.length)||!int(state.progress.treasures,0,6))invalidState();
  const ids=new Set();
  for(let i=0;i<state.players.length;i++){
    const p=state.players[i];
    if(!object(p)||p.slot!==i||typeof p.userId!=='string'||ids.has(p.userId)||typeof p.name!=='string'||!p.name||p.name.length>80||
      !Object.hasOwn(RACES,p.race)||!Object.hasOwn(CLASSES,p.classId))invalidState();
    ids.add(p.userId);
    const expected=playerStats(p.race,p.classId);
    if(p.maxHp!==expected.maxHp||p.maxMp!==expected.maxMp||p.attack!==expected.attack||p.defense!==expected.defense||
      !int(p.hp,0,p.maxHp)||!int(p.mp,0,p.maxMp)||!int(p.potions,0,MAX_POTIONS)||(p.inspired!==undefined&&typeof p.inspired!=='boolean'))invalidState();
  }
  if(!ids.has(state.ownerId))invalidState();
  let last=0;
  for(const entry of state.log){
    if(!object(entry)||!int(entry.seq,1,state.seq)||entry.seq<=last||typeof entry.kind!=='string'||
      typeof entry.text!=='string'||entry.text.length>400||
      !(entry.actorSlot===null||int(entry.actorSlot,0,state.players.length-1)))invalidState();
    if(entry.roll!==undefined){
      const r=entry.roll;
      if(!object(r)||!int(r.face,1,20)||!int(r.total,-30,100)||!int(r.dc,1,100)||typeof r.success!=='boolean')invalidState();
    }
    last=entry.seq;
  }
  if(state.log.length&&last!==state.seq)invalidState();
  if(state.stage==='lobby'){
    if(state.currentTurn!==null||state.room!==null||state.round!==0||state.roomIndex!==0||state.progress.roomsCleared!==0)invalidState();
  }else{
    if(state.players.length<MIN_PLAYERS||!object(state.room)||!object(state.room.event)||state.room.id!==ROOMS[state.roomIndex].id||
      !['event','combat','cleared'].includes(state.room.phase)||state.round<1)invalidState();
    const room=state.room,def=ROOMS[state.roomIndex];
    if(room.event.dc!==def.dc||typeof room.event.resolved!=='boolean'||(room.event.route!==undefined&&!['risk','cautious'].includes(room.event.route)))invalidState();
    if(room.phase==='event'){
      if(room.enemy!==null||room.event.resolved||room.event.success!==null||room.event.roll!==null||room.event.route!==undefined)invalidState();
    }else{
      const e=room.enemy;
      if(!room.event.resolved||typeof room.event.success!=='boolean'||(room.event.route==='cautious'?(room.event.roll!==null||room.event.success!==false):!object(room.event.roll))||!object(e)||e.id!==def.enemyId||
        !int(e.maxHp,1,2000)||!int(e.hp,0,e.maxHp)||!int(e.attack,1,100)||!int(e.defense,0,100)||!int(e.ac,1,100)||typeof e.boss!=='boolean')invalidState();
      if((room.phase==='cleared')!==(e.hp===0))invalidState();
    }
    const expectedCleared=state.roomIndex+(room.phase==='cleared'?1:0);
    if(state.progress.roomsCleared!==expectedCleared)invalidState();
    if(state.stage==='active'){
      if(!int(state.currentTurn,0,state.players.length-1)||state.players[state.currentTurn].hp===0||state.progress.roomsCleared===ROOMS.length)invalidState();
    }else{
      if(state.currentTurn!==null)invalidState();
      if(state.stage==='won'&&(room.phase!=='cleared'||state.progress.roomsCleared!==ROOMS.length||!state.players.some(p=>p.hp>0)))invalidState();
      if(state.stage==='lost'&&(room.phase!=='combat'||state.players.some(p=>p.hp>0)))invalidState();
    }
  }
  return state;
}
function clone(state){
  // The trusted persisted room is JSON; a new plain value prevents callers,
  // unsuccessful validation and CAS retries from modifying the original.
  return JSON.parse(JSON.stringify(state));
}
function revised(state){
  if(state.revision>=MAX_REVISION)fail('LIMIT','Достигнут предел действий комнаты.');
  const s=clone(state);s.revision++;return s;
}
function addLog(state,kind,text,actorSlot=null,roll){
  const entry={seq:++state.seq,kind,text,actorSlot};
  if(roll)entry.roll={face:roll.face,total:roll.total,dc:roll.dc,success:roll.success};
  state.log.push(entry);
  if(state.log.length>MAX_LOG)state.log.splice(0,state.log.length-MAX_LOG);
}
function defaultRng(){
  if(!globalThis.crypto?.getRandomValues)fail('RNG','Серверный генератор случайных чисел недоступен.');
  return globalThis.crypto.getRandomValues(new Uint32Array(1))[0]/4294967296;
}
function die(rng,sides){
  if(typeof rng!=='function')fail('RNG','Некорректный серверный генератор случайных чисел.');
  const n=rng();
  if(typeof n!=='number'||!Number.isFinite(n)||n<0||n>=1)fail('RNG','Некорректное значение серверного генератора.');
  return Math.floor(n*sides)+1;
}
function d20(rng,modifier,dc){
  const face=die(rng,20),total=face+modifier;
  return {face,total,dc,success:face===20||(face!==1&&total>=dc)};
}
function roomInstance(index){
  const d=ROOMS[index];
  return {id:d.id,title:d.title,description:d.description,phase:'event',event:{
    title:d.eventTitle,text:d.eventText,dc:d.dc,resolved:false,success:null,roll:null
  },enemy:null};
}
function restoreHp(player,amount){
  const old=player.hp;player.hp=Math.min(player.maxHp,player.hp+amount);return player.hp-old;
}
function restoreMp(player,amount){
  const old=player.mp;player.mp=Math.min(player.maxMp,player.mp+amount);return player.mp-old;
}
function harm(player,amount){
  const old=player.hp;player.hp=Math.max(0,player.hp-amount);return old-player.hp;
}
function nextTurn(state){
  const n=state.players.length,before=state.currentTurn;
  if(!state.players.some(p=>p.hp>0)){
    state.stage='lost';state.currentTurn=null;
    addLog(state,'progress','Все герои пали. Поход окончен.');return;
  }
  for(let i=1;i<=n;i++){
    const slot=(before+i)%n;
    if(state.players[slot].hp>0){
      if(slot<=before)state.round++;
      state.currentTurn=slot;return;
    }
  }
}
function beginCombat(state,actor,roll){
  const def=ROOMS[state.roomIndex],n=state.players.length;
  const maxHp=def.hpBase+def.hpPerPlayer*n;
  const enemy={id:def.enemyId,name:def.enemyName,hp:maxHp,maxHp,attack:def.attack+n,defense:def.defense,ac:def.ac,boss:def.boss};
  if(roll===null){addLog(state,'event','Отряд выбрал безопасный обход. Бонуса проверки нет, ловушка не сработала.',actor.slot)}else if(roll.success){
    state.progress.treasures++;
    if(def.id==='gate'){
      const damage=Math.ceil(enemy.maxHp*0.15);enemy.hp-=damage;
      addLog(state,'event','Механизм ослабил стража: −'+damage+' HP противнику.',actor.slot);
    }else if(def.id==='shrine'){
      let healed=0,restored=0;
      for(const player of state.players){healed+=restoreHp(player,12);restored+=restoreMp(player,6);}
      addLog(state,'heal','Алтарь восстановил отряду '+healed+' HP и '+restored+' MP (может поднять павших).',actor.slot);
    }else{
      enemy.attack=Math.max(1,enemy.attack-2);
      const damage=Math.ceil(enemy.maxHp*.1);enemy.hp-=damage;
      addLog(state,'event','Печать ослабила короля: −'+damage+' HP и −2 к атаке.',actor.slot);
    }
  }else{
    if(def.id==='gate'){
      const damage=harm(actor,Math.min(6,Math.max(0,actor.hp-1)));
      addLog(state,'damage',actor.name+' задел ловушку: −'+damage+' HP.',actor.slot);
    }else if(def.id==='shrine'){
      enemy.attack+=1;enemy.defense+=1;
      addLog(state,'event','Тень усилилась: +1 к атаке и защите.',actor.slot);
    }else{
      enemy.defense+=1;
      addLog(state,'event','Король сохранил пепельную броню: +1 к защите.',actor.slot);
    }
  }
  state.room.enemy=enemy;state.room.phase='combat';
  addLog(state,'combat','Бой: '+enemy.name+' ('+enemy.hp+'/'+enemy.maxHp+' HP).');
}
function clearRoom(state,actor){
  state.room.phase='cleared';state.progress.roomsCleared++;state.progress.treasures++;
  addLog(state,'progress',state.room.enemy.name+' побеждён. '+state.progress.roomsCleared+' из '+ROOMS.length+' комнат пройдено.',actor.slot);
  if(state.progress.roomsCleared===ROOMS.length){
    state.stage='won';state.currentTurn=null;
    addLog(state,'progress','Печать восстановлена! Отряд победил.');return;
  }
  let hp=0,mp=0,potions=0;
  for(const p of state.players){
    if(p.hp===0)continue;
    hp+=restoreHp(p,12);mp+=restoreMp(p,8);
    if(p.potions<MAX_POTIONS){p.potions++;potions++;}
  }
  addLog(state,'heal','Короткий привал: отряд восстановил '+hp+' HP, '+mp+' MP, получено зелий: '+potions+'.');
  nextTurn(state);
}
function checkRoom(state,actor,rng){
  const room=state.room,event=room.event;
  const modifier=CLASSES[actor.classId].checks[room.id]+RACES[actor.race].checks[room.id];
  const roll=d20(rng,modifier,event.dc);
  event.resolved=true;event.success=roll.success;event.roll={...roll};event.route='risk';
  addLog(state,'roll',actor.name+' — проверка d20: '+roll.face+' + '+modifier+' = '+roll.total+' / '+roll.dc+' ('+(roll.success?'успех':'неудача')+').',actor.slot,roll);
  beginCombat(state,actor,roll);
  nextTurn(state);
}
function targetFor(state,actor,action,{injured=false}={}){
  const slot=action.targetSlot===undefined?actor.slot:action.targetSlot;
  if(!int(slot,0,state.players.length-1))fail('BAD_TARGET','Выберите героя из вашего отряда.');
  const target=state.players[slot];
  if(injured&&target.hp===target.maxHp)fail('FULL_HP','У этого героя уже полное здоровье.');
  return target;
}
function hitEnemy(state,actor,rng,skill){
  const enemy=state.room.enemy,cls=CLASSES[actor.classId];
  const modifier=2+Math.floor(actor.attack/3)+(skill?(actor.classId==='ranger'?3:1):0)+(actor.inspired?2:0);actor.inspired=false;
  const roll=d20(rng,modifier,enemy.ac);
  const actionName=skill?cls.skill:'Атака';
  if(!roll.success){
    addLog(state,'roll',actor.name+' — '+actionName+', d20 '+roll.face+' + '+modifier+' = '+roll.total+' / '+roll.dc+': промах.',actor.slot,roll);
    return false;
  }
  const bonus=die(rng,6);
  let damage=actor.attack+bonus;
  if(skill){
    if(actor.classId==='mage')damage+=9;
    else if(actor.classId==='warrior')damage+=6;
    else if(actor.classId==='ranger')damage+=5;
    else damage+=4;
  }
  damage=Math.max(1,damage-(skill&&actor.classId==='mage'?0:enemy.defense));
  if(roll.face===20)damage*=2;
  const inflicted=Math.min(enemy.hp,damage);enemy.hp-=inflicted;
  addLog(state,'damage',actor.name+' — '+actionName+', d20 '+roll.face+' + '+modifier+' = '+roll.total+' / '+roll.dc+
    ': '+inflicted+' урона'+(roll.face===20?' (критический удар)':'')+'.',actor.slot,roll);
  return true;
}
function enemyResponse(state,actor,rng,mitigation=1){
  const e=state.room.enemy,modifier=2+Math.floor(e.attack/4),dc=10+actor.defense;
  const roll=d20(rng,modifier,dc);
  if(!roll.success){
    addLog(state,'roll',e.name+' — ответный d20 '+roll.face+' + '+modifier+' = '+roll.total+' / '+dc+': промах по '+actor.name+'.',actor.slot,roll);
    return;
  }
  let damage=Math.max(1,e.attack+die(rng,6)-actor.defense);
  if(roll.face===20)damage*=2;
  damage=Math.max(1,Math.ceil(damage*mitigation));
  const inflicted=harm(actor,damage);
  addLog(state,'damage',e.name+' — ответный d20 '+roll.face+' + '+modifier+' = '+roll.total+' / '+dc+
    ': '+actor.name+' теряет '+inflicted+' HP'+(mitigation<1?' (удар ослаблен защитой)':'')+'.',actor.slot,roll);
  if(actor.hp===0)addLog(state,'combat',actor.name+' пал. Союзник может поднять его лечением.',actor.slot);
}
function doCombat(state,actor,action,rng){
  let mitigation=1;
  if(action.type==='attack')hitEnemy(state,actor,rng,false);
  else if(action.type==='skill'){
    const cls=CLASSES[actor.classId];
    if(actor.mp<cls.cost)fail('NO_MANA','Не хватает маны для умения.');
    let target=null;
    if(actor.classId==='cleric')target=targetFor(state,actor,action);
    else if(action.targetSlot!==undefined)fail('BAD_TARGET','У этого умения нет выбора союзника.');
    actor.mp-=cls.cost;
    const landed=hitEnemy(state,actor,rng,true);
    if(actor.classId==='cleric'){
      const healed=restoreHp(target,14);
      addLog(state,'heal',actor.name+' лечит '+target.name+': +'+healed+' HP.',actor.slot);
    }
    if(landed&&(actor.classId==='warrior'||actor.classId==='ranger'))mitigation=.5;
  }else if(action.type==='aid'){
    const target=targetFor(state,actor,action);
    if(actor.mp<4)fail('NO_MANA','Для поддержки нужно 4 MP.');
    if(target.slot===actor.slot||target.hp===0||target.inspired)fail('BAD_TARGET','Выбери живого союзника без бонуса поддержки.');
    actor.mp-=4;target.inspired=true;addLog(state,'combat',actor.name+' поддерживает '+target.name+': +2 к следующему броску атаки.',actor.slot);
  }else if(action.type==='guard'){
    mitigation=1/3;
    addLog(state,'combat',actor.name+' защищается и восстанавливает '+restoreMp(actor,5)+' MP.',actor.slot);
  }else if(action.type==='heal'){
    const target=targetFor(state,actor,action,{injured:true});
    if(actor.potions<1)fail('NO_POTION','Нет зелий лечения.');
    actor.potions--;
    addLog(state,'heal',actor.name+' даёт зелье '+target.name+': +'+restoreHp(target,24)+' HP.',actor.slot);
  }else if(action.type==='pass'){
    addLog(state,'combat',actor.name+' пропускает ход.',actor.slot);
  }else fail('WRONG_PHASE','Это действие недоступно в бою.');
  if(state.room.enemy.hp===0){clearRoom(state,actor);return;}
  enemyResponse(state,actor,rng,mitigation);
  nextTurn(state);
}
function member(state,userId){
  const uid=identity(userId),player=state.players.find(p=>p.userId===uid);
  if(!player)fail('NOT_MEMBER','Вы не состоите в этой комнате.');
  return player;
}
function parseAction(action){
  if(!object(action)||typeof action.type!=='string'||!TYPES.has(action.type))fail('INVALID_ACTION','Неизвестное действие.');
  const fields=(['heal','skill','aid'].includes(action.type))?new Set(['type','targetSlot']):new Set(['type']);
  if(Object.keys(action).some(k=>!fields.has(k)))fail('INVALID_ACTION','Действие содержит недопустимые поля.');
  if(Object.hasOwn(action,'targetSlot')&&!int(action.targetSlot,0,MAX_PLAYERS-1))fail('BAD_TARGET','Выберите слот героя.');
  return action;
}

export function createRoom(input,rng){
  if(!object(input))fail('INVALID_INPUT','Некорректные данные комнаты.');
  const ownerId=identity(input.ownerId),owner=newPlayer(input,0,ownerId);
  const state={version:1,stage:'lobby',ownerId,players:[owner],currentTurn:null,round:0,roomIndex:0,room:null,
    progress:{roomsCleared:0,totalRooms:ROOMS.length,treasures:0},log:[],seq:0,revision:0};
  addLog(state,'system',owner.name+' создал комнату.',owner.slot);
  return state;
}
export function joinRoom(state,input){
  verify(state);
  if(!object(input))fail('INVALID_INPUT','Некорректные данные героя.');
  const uid=identity(input.userId);
  if(state.stage!=='lobby')fail('ROOM_STARTED','Поход уже начался. Присоединиться нельзя.');
  if(state.players.some(p=>p.userId===uid))fail('ALREADY_JOINED','Вы уже в комнате.');
  if(state.players.length>=MAX_PLAYERS)fail('ROOM_FULL','В комнате уже четыре героя.');
  const player=newPlayer(input,state.players.length,uid),result=revised(state);
  result.players.push(player);addLog(result,'system',player.name+' присоединился к отряду.',player.slot);
  return result;
}
export function applyAction(state,userId,rawAction,rng=defaultRng){
  verify(state);
  const oldActor=member(state,userId),action=parseAction(rawAction);
  if(state.stage==='won'||state.stage==='lost')fail('FINISHED','Поход уже окончен.');
  if(state.stage==='lobby'){
    if(action.type!=='start')fail('WRONG_PHASE','Сначала начните поход.');
    if(state.ownerId!==oldActor.userId)fail('NOT_OWNER','Начать поход может только создатель комнаты.');
    if(state.players.length<MIN_PLAYERS)fail('NOT_ENOUGH_PLAYERS','Для похода нужны как минимум два героя.');
    const result=revised(state);
    result.stage='active';result.currentTurn=0;result.round=1;result.room=roomInstance(0);
    addLog(result,'progress','Поход начался. Комната 1 из '+ROOMS.length+': '+result.room.title+'.',oldActor.slot);
    return result;
  }
  if(action.type==='start')fail('ROOM_STARTED','Поход уже начался.');
  if(state.currentTurn!==oldActor.slot)fail('NOT_YOUR_TURN','Сейчас ход другого героя.');
  if(oldActor.hp===0)fail('NOT_YOUR_TURN','Павший герой пропускает ходы.');
  const result=revised(state),actor=result.players[oldActor.slot];
  if(result.room.phase==='event'){
    if(action.type==='check')checkRoom(result,actor,rng);
    else if(action.type==='cautious'){const scene=result.room.event;scene.resolved=true;scene.success=false;scene.roll=null;scene.route='cautious';beginCombat(result,actor,null);nextTurn(result)}
    else fail('WRONG_PHASE','Сначала выберите решение события.');
  }else if(result.room.phase==='cleared'){
    if(action.type!=='advance')fail('WRONG_PHASE','Комната очищена; переходите дальше.');
    result.roomIndex++;result.room=roomInstance(result.roomIndex);
    addLog(result,'progress','Комната '+(result.roomIndex+1)+' из '+ROOMS.length+': '+result.room.title+'.',actor.slot);
    nextTurn(result);result.round=1;
  }else doCombat(result,actor,action,rng);
  verify(result);return result;
}
function copyRoll(value){return value===null?null:{face:value.face,total:value.total,dc:value.dc,success:value.success};}
function publicEncounter(room){
  if(!room)return null;
  const d=ROOMS.find(r=>r.id===room.id),e=room.enemy;
  return {id:d.id,title:d.title,description:d.description,phase:room.phase,event:{
    title:d.eventTitle,text:d.eventText,dc:room.event.dc,resolved:room.event.resolved,success:room.event.success,
    roll:copyRoll(room.event.roll),route:room.event.route||null
  },enemy:e?{id:e.id,name:d.enemyName,hp:e.hp,maxHp:e.maxHp,attack:e.attack,defense:e.defense,ac:e.ac,boss:e.boss}:null};
}
function availableActions(state,p){
  if(state.stage==='lobby')return p.userId===state.ownerId&&state.players.length>=MIN_PLAYERS?['start']:[];
  if(state.stage!=='active'||state.currentTurn!==p.slot||p.hp===0)return [];
  if(state.room.phase==='event')return['check','cautious'];
  if(state.room.phase==='cleared')return['advance'];
  const list=['attack','guard','pass'];
  if(p.mp>=CLASSES[p.classId].cost)list.splice(1,0,'skill');
  if(p.potions>0&&state.players.some(t=>t.hp<t.maxHp))list.splice(list.length-1,0,'heal');
  if(p.mp>=4&&state.players.some(t=>t.slot!==p.slot&&t.hp>0&&!t.inspired))list.splice(list.length-1,0,'aid');
  return list;
}
export function publicRoom(state,userId){
  verify(state);const you=member(state,userId);
  return {version:state.version,stage:state.stage,yourSlot:you.slot,isOwner:you.userId===state.ownerId,
    players:state.players.map(p=>({slot:p.slot,name:p.name,race:p.race,classId:p.classId,
      hp:p.hp,maxHp:p.maxHp,mp:p.mp,maxMp:p.maxMp,attack:p.attack,defense:p.defense,
      potions:p.potions,inspired:!!p.inspired,owner:p.userId===state.ownerId,
      raceName:RACES[p.race].name,className:CLASSES[p.classId].name,skillName:CLASSES[p.classId].skill,skillCost:CLASSES[p.classId].cost})),
    currentTurn:state.currentTurn,round:state.round,roomIndex:state.roomIndex,room:publicEncounter(state.room),
    progress:{roomsCleared:state.progress.roomsCleared,totalRooms:state.progress.totalRooms,treasures:state.progress.treasures},
    log:state.log.map(e=>({seq:e.seq,kind:e.kind,text:e.text,actorSlot:e.actorSlot,...(e.roll?{roll:copyRoll(e.roll)}:{})})),
    revision:state.revision,allowedActions:availableActions(state,you)};
}
