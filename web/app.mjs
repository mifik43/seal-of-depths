import {initRunePuzzle,runeSummary} from './rune-trial-ui.mjs';
import {renderCityJournal} from './city-chronicle-ui.mjs';
import {townWorld} from './town-world.mjs';
import * as E from './engine.mjs';
import {TILE,drawMap,portrait} from './art.mjs';
import {renderView,cameraPose,interpolateCamera,invalidateMaterials} from './view.mjs';
import {advanceCamera,centered,cameraLook,headingFor,normalizeAngle} from './navigation.mjs';
import {initTown} from './town-ui.mjs';
import {loadMaterials} from './materials.mjs';
import {loadDungeonAssets,dungeonImage,itemImage} from './dungeon-assets.mjs';
import {battleMotion,battleFrameAt,BATTLE_MS} from './combat-motion.mjs';
import {PATROL_INTERVAL,PATROL_GLIDE,patrolPose,temperament,temperamentLabel} from './patrol.mjs';
import {createInteractionPlayer,interactionSnapshot,interactionOutcome} from './interaction-effects.mjs';
import {createPace,planPace,finishPace,restPace} from './motion.mjs';
import {Soundscape,soundScene} from './sound.mjs';
import {initInventory} from './inventory.mjs';
import {initLevelProgress} from './level-progress.mjs';
import {initMobilePlay,combineMovement} from './mobile-play.mjs';
import {readDesktopPrefs,saveDesktopPrefs,DEFAULT_DESKTOP_PREFS,adjustedLook,COMBAT_KEYS,COMBAT_LABELS,desktopLayout,editableTarget,requestLookLock} from './desktop-controls.mjs';
const $=id=>document.getElementById(id), storageKey='seal-depths-save-v1';
const sound=new Soundscape();let pace=createPace(),combatAnim=null,combatFrame=null,lastIdle=performance.now();
let mobileUI=null,mobileAnalog={forward:0,strafe:0},desktopMode=null,desktopPrefs=readDesktopPrefs(),lockFailed=false,desktopBattle=false;
let s=null, choice={race:'human',classId:'warrior',talent:'fury',background:'wanderer',rules:'d20'}, walking=null, offsetX=0,offsetY=0,lastSave=false, overview=false,pendingNew=false,pendingImport=null;
const create=(tag,text='',cls='')=>{let el=document.createElement(tag);if(text)el.textContent=text;if(cls)el.className=cls;return el};
const btn=(text,fn,cls='',disabled=false)=>{let b=create('button',text,cls);b.type='button';b.disabled=disabled;b.addEventListener('click',fn);return b};
const replace=(el,...children)=>el.replaceChildren(...children);
const span=(text,cls)=>create('span',text,cls);
const gearTypes=[['all','Всё'],['weapon','Оружие'],['armor','Броня'],['charm','Талисманы'],['consumable','Зелья'],['material','Материалы']];
const rarityNames={common:'Обычное',uncommon:'Необычное',rare:'Редкое',epic:'Эпическое',legendary:'Легендарное'};
let shopFilter='all',craftFilter='all';
function gearFilter(selected,change,label,types=gearTypes){const el=create('div','','gear-filters');el.setAttribute('role','group');el.setAttribute('aria-label',label);for(const [id,title] of types){const b=btn(title,()=>change(id),'quiet gear-filter-btn');b.setAttribute('aria-pressed',String(selected===id));el.append(b)}return el}
function requirementText(it){const parts=[];if(it.classes)parts.push('Класс: '+it.classes.map(id=>E.CLASSES[id].name).join(', '));if(it.minLevel>1)parts.push('Ур. '+it.minLevel);if(it.minDepth>1)parts.push('Глубина '+it.minDepth);return parts.join(' · ')}
function gearDescription(it){return it.desc+(requirementText(it)?' '+requirementText(it)+'.':'')}
function ownClass(it){return !it.classes||it.classes.includes(s.classId)}

function itemThumb(id){const it=E.ITEMS[id];const img=itemImage(id,it?.type);if(!img)return span(it?.icon||'✦','ico');const cv=create('canvas','','item-thumb');cv.width=cv.height=64;cv.setAttribute('aria-hidden','true');cv.getContext('2d').drawImage(img,0,0,64,64);return cv}
function itemTitle(id,text,cls=''){const name=create('strong','','item-title '+cls);name.append(itemThumb(id),span(text));return name}
const inventoryUI=initInventory({state:()=>s,thumb:itemThumb,perform,fight:fightAction,onOpen:()=>{stopWalk();releaseLook();town.stop?.()},notify:toast});
const levelUI=initLevelProgress({getHero:()=>s,openDevelopment,onSpend:fn=>{if(!act(fn))return false;skillTree();return true}});
function toast(msg){$('toast').textContent=msg;clearTimeout(toast.timer);toast.timer=setTimeout(()=>$('toast').textContent='',2500)}
function read(){try{return E.decodeSave(localStorage.getItem(storageKey))}catch{return null}}
function save(notify=false){if(!s)return;try{const prior=localStorage.getItem(storageKey);if(prior&&prior.length<=200000){try{const v=JSON.parse(prior).version;if(([1,2,3].includes(v)||v===4&&s.version===5)&&!localStorage.getItem(storageKey+'-backup-v'+v))localStorage.setItem(storageKey+'-backup-v'+v,prior)}catch{/* a failed optional backup must not prevent the current save */}}localStorage.setItem(storageKey,JSON.stringify(s));lastSave=true;$('save-status').textContent='Прогресс сохранён в этом браузере';if(notify)toast('Поход сохранён.')}catch{lastSave=false;$('save-status').textContent='Сохранение недоступно: не закрывай вкладку';if(notify)toast('Браузер заблокировал сохранение.')}}
function choose(){for(let [id,data,prop] of [['races',E.RACES,'race'],['classes',E.CLASSES,'classId'],['talents',E.TALENTS,'talent'],['backgrounds',E.BACKGROUNDS,'background'],['rules',E.RULE_MODES,'rules']]){replace($(id),...Object.entries(data).map(([k,v])=>{let b=btn('',()=>{choice[prop]=k;choose()},'choice');b.setAttribute('aria-pressed',String(choice[prop]===k));b.append(span(v.icon||'◇','ico'),create('strong',v.name),create('small',v.desc));return b}))}let sample=E.createHero({...choice,name:'Герой',seed:123}),t=E.stats(sample);replace($('preview-stats'),...['♥ '+t.hp+' HP','♦ '+t.mp+' MP','⚔ '+t.atk+' Атака','⬟ '+t.def+' Защита'].map(x=>span(x)));$('preview-stats').append(span('◉ '+sample.gold+' золота'));if(E.isD20(sample))$('preview-stats').append(...Object.entries(E.abilities(sample)).map(([k,n])=>span(E.ABILITIES[k]+' '+n)));$('continue').hidden=!read()}
function launch(hero){town.close(false);finishBattle(false);patrolResumeAt=0;clearPatrolVisuals();interactionFX.stop();stopWalk();stopInput();cancelCamera();s=hero;sound.reset(s);inventoryUI.reset();levelUI.reset(s);pace=createPace(s.stamina??100);freePose=centered(s);overview=false;$('map-details').open=false;$('creation').hidden=true;$('game').hidden=false;$('save').hidden=false;render();window.scrollTo(0,0)}
function newHero(){pendingNew=false;launch(E.createHero({...choice,name:$('hero-name').value}));openTown()}
$('start').addEventListener('click',()=>{if(read()){pendingNew=true;$('confirm-new').textContent='Начать новый поход';$('reset-dialog').showModal()}else newHero()});
const town=initTown(()=>s,()=>{if(s){if(s.stamina!==Math.round(pace.stamina))pace=createPace(s.stamina);render()}},kind=>sound.interaction(kind),{prefs:()=>desktopPrefs,settings:openDesktopSettings},(running,surface)=>sound.step(running,surface));
function openTown(){if(town.isOpen()){town.close();return}if(combatAnim)return;if(!E.townVisitAllowed(s)){toast('Во внешний мир можно выйти у костра или открытой лестницы.');return}stopWalk();releaseLook();clearPatrolVisuals();interactionFX.stop();cancelCamera();town.open()}
$('town-open').addEventListener('click',openTown);
$('contracts-open').addEventListener('click',openContracts);$('meet-guide').addEventListener('click',openContracts);
$('milestones-open').addEventListener('click',()=>{if(!s)return;stopWalk();let records=E.milestones(s);$('milestones-count').textContent=records.filter(m=>m.done).length+' из '+records.length+' в этом походе';replace($('milestones-list'),...records.map(m=>{let el=create('div','','milestone'+(m.done?' earned':''));el.append(span(m.done?'✓':'◇','milestone-icon'),create('strong',m.name),create('p',m.desc));return el}));$('milestones-dialog').showModal()});
const runeUI=initRunePuzzle({state:()=>s,root:$('rune-content'),depthSelect:$('rune-depth'),node:create,button:btn,
 submit:sequence=>{const ok=act(()=>E.submitRuneTrial(s,sequence));if(ok)sound.interaction(E.runeTrialStatus(s).record.solved?'rune-solved':'rune-miss');return ok},
 claim:id=>perform(()=>E.claimRuneTrial(s,id),'loot')
});
function openRuneTrial(){if(!s||combatAnim)return;stopWalk();releaseLook();town.stop?.();runeUI.open();$('rune-dialog').showModal()}
$('rune-open').addEventListener('click',openRuneTrial);
$('secrets-open').addEventListener('click',()=>{if(!s)return;stopWalk();releaseLook();const root=$('secrets-list'),records=E.secretJournal(s);replace(root);for(let d=1;d<=6;d++){const block=create('section','','secret-chapter');block.append(create('h3',E.FLOORS[d-1].name));for(const v of records.filter(r=>r.depth===d)){const line=create('div','','secret-record'+(v.record?' found':''));line.append(create('strong',v.record?v.name:'? · Нераскрытая тайна'),create('p',v.record?v.lore:d>s.depth?'Эта глубина ещё впереди.':'Ищи мерцающие знаки в проходах и тупиках.','muted'));if(v.record){line.append(create('span',v.record.choice==='safe'?'Осторожный выбор':v.record.success?'Риск оправдался':'Риск не удался','pill'));const clue=E.runeTrialStatus(s,d)?.clues.find(c=>c.id===v.id)?.text;if(clue)line.append(create('p','Фрагмент: '+clue,'rune-clue-text'));}block.append(line)}if(d<=s.depth)block.append(create('p','Руническое испытание: '+runeSummary(s,d),'rune-clue-text'));root.append(block)}$('secrets-dialog').showModal()});
$('atlas-open').addEventListener('click',()=>{if(!s)return;stopWalk();releaseLook();atlasDialog();$('atlas-dialog').showModal()});
function atlasDialog(){const root=$('atlas-list'),a=E.atlasStatus(s);replace(root);E.ATLAS.forEach((v,i)=>{const depth=i+1,done=s.atlas?.includes(depth),current=depth===s.depth,node=create('article','','atlas-card'+(done?' opened':''));node.append(create('strong',E.FLOORS[i].name),create('h3',done?v.name:'Запечатанная история'),create('p',done?v.lore:current?'Карта: '+a.discovered+'% / 65% · Хранитель: '+(a.bossDefeated?'побеждён':'ещё ждёт'):depth>s.depth?'Эта глубина ещё впереди.':'Историю не открыли в этой главе.'));if(current&&!done)node.append(btn('Открыть историю и получить награду',()=>{if(act(()=>E.claimAtlas(s)))atlasDialog()},'quiet',!a.ready));root.append(node)})}
function openDevelopment(){if(!s)return false;stopWalk();releaseLook();town.stop?.();if(document.pointerLockElement)document.exitPointerLock?.();if(combatAnim)finishBattle(false);skillTree();const d=$('skills-dialog');if(!d.open)d.showModal();levelUI.dismiss();return true}
$('skills-open').addEventListener('click',openDevelopment);
$('map-mode').addEventListener('click',()=>{overview=!overview;draw()});
$('quest-claim').addEventListener('click',()=>perform(()=>E.claimQuest(s),'quest'));
$('export-save').addEventListener('click',()=>{if(!s)return;let url=URL.createObjectURL(new Blob([JSON.stringify(s)],{type:'application/json'}));let a=create('a');a.href=url;a.download='seal-of-depths-save.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),2000)});
$('import-save').addEventListener('change',async e=>{let f=e.target.files?.[0];e.target.value='';if(!f||f.size>200000){toast('Файл слишком большой или не выбран.');return}try{pendingImport=E.decodeSave(await f.text());if(!pendingImport){toast('Сохранение не распознано.');return}$('import-title').textContent='Загрузить героя '+pendingImport.name+'?';$('import-dialog').showModal()}catch{toast('Не удалось прочитать файл.')}});
$('confirm-import').addEventListener('click',()=>{if(pendingImport){$('import-dialog').close();launch(pendingImport);pendingImport=null;toast('Сохранение загружено.')}});

$('continue').addEventListener('click',()=>{let hero=read();if(hero)launch(hero);else toast('Сохранение не найдено.')});
$('save').addEventListener('click',()=>save(true));
$('help').addEventListener('click',()=>{releaseLook();$('help-dialog').showModal()});
$('new').addEventListener('click',()=>{pendingNew=false;$('confirm-new').textContent='Выбрать героя';$('reset-dialog').showModal();stopWalk()});
$('confirm-new').addEventListener('click',()=>{$('reset-dialog').close();if(pendingNew){newHero();return}save();town.close(false);releaseLook();cancelCamera();s=null;sound.reset(null);sound.ambient(null);$('creation').hidden=false;$('game').hidden=true;$('save').hidden=true;choose();window.scrollTo(0,0)});
document.querySelectorAll('[data-close]').forEach(x=>x.addEventListener('click',()=>x.closest('dialog').close()));
function act(fn,battleAction=null,interaction=null){
 stopWalk();if(!s||combatAnim)return false;
 const old=cameraSnapshot(),hp=s.hp,enemy=E.currentEnemy(s),target=enemy?{...enemy}:null,death=s.deaths,oldStamina=s.stamina,oldGold=s.gold,oldChests=s.chests,visualBefore=interactionSnapshot(s),events=[];
 if(!fn(events))return false;
 if(s.stamina!==oldStamina)pace=createPace(s.stamina);
 if(s.depth!==old?.depth||s.deaths>death)clearPatrolVisuals();
 const hurt=s.hp<hp||s.deaths>death;
 if(!enemy&&old&&(s.x!==old.gx||s.y!==old.gy))sound.step(false);
 if(s.gold>oldGold&&!enemy)sound.pickup();
 if(battleAction&&target&&events.length){
   // State commits immediately; the animation is only a visual replay of resolved outcomes.
   const anim=battleMotion(events,battleAction,s.classId,target,performance.now());
   if(s.deaths>death)anim.target=null;
   if(!reduced.matches&&!document.hidden)combatAnim=anim;
   else {if(anim.hero)sound.attack(anim.hero.damage>0,['mage','cleric'].includes(s.classId));if(anim.counter){if(anim.counter.damage)sound.hurt();else sound.attack(false)}}
 }else if(hurt)sound.hurt();
 transitionCamera(old);render();
 if(s.combat||battleAction)interactionFX.stop();
 else if(interaction||s.chests>oldChests){const kind=interaction?.kind||'loot',outcome=interactionOutcome(kind,interaction?.item??null,visualBefore,s);if(outcome){interactionFX.play(outcome);if(kind!=='disarm')sound.interaction(kind)}else if(kind==='loot')toast(s.log?.[0]||'Тайник остаётся закрытым.');}
 if(combatAnim){$('context').inert=true;$('context').setAttribute('aria-busy','true');animateCombat()}
 const effect=s.deaths>death?'Поражение':events.find(e=>e.side==='hero')?.damage?'−'+events.find(e=>e.side==='hero').damage+' HP врага':events.some(e=>e.side==='hero')?'Промах':events.find(e=>e.side==='enemy')?.damage?'−'+events.find(e=>e.side==='enemy').damage+' HP':hurt?'−'+Math.max(0,hp-s.hp)+' HP':!battleAction&&E.isD20(s)&&s.d20.rolls.length&&s.d20.rolls[0].label&&!s.d20.rolls[0].success?'Неудача':'';
 if(effect&&(!combatAnim||s.deaths>death)){const el=$('combat-effect');clearTimeout(act.effectTimer);el.textContent=effect;el.className='';void el.offsetWidth;el.className=hurt?'impact hurt':'impact';act.effectTimer=setTimeout(()=>{el.className='';el.textContent=''},850)}
 return true;
}
function perform(fn,kind,item=null){return act(fn,null,{kind,item})}
function fightAction(action){const ok=act(events=>E.fight(s,action,Math.random,events),action);if(ok&&E.ITEMS[action]?.cleanse)sound.interaction('cleanse');if(ok&&action==='retreat')patrolResumeAt=performance.now()+3600;return ok}
function stopWalk(){if(walking!==null)clearTimeout(walking);walking=null}
function step(dx,dy){return act(()=>E.move(s,dx,dy))}
function walk(path){if(combatAnim||town.isOpen())return;stopInput();stopWalk();function next(){if(!s||s.combat||combatAnim||s.won||!path.length){walking=null;return}const [dx,dy]=path.shift(),old=cameraSnapshot(),before=interactionSnapshot(s),chests=s.chests;E.face(s,E.HEADINGS.findIndex(h=>h.dx===dx&&h.dy===dy));if(E.ahead(s).object?.kind==='trap'){walking=null;render();toast('Перед тобой обнаруженная ловушка. Выбери действие.');return}const trap=E.at(s,s.x+dx,s.y+dy)?.kind==='trap',hp=s.hp;if(!E.move(s,dx,dy)){walking=null;return}transitionCamera(old);sound.step(false);render();if(trap){walking=null;if(s.hp<hp)sound.hurt();toast(s.log[0]);return}if(s.chests>chests){const outcome=interactionOutcome('loot',null,before,s);if(outcome){interactionFX.play(outcome);sound.interaction('loot')}walking=null;return}if(s.combat||E.secretAt(s)||['shop','altar','exit','shrine','cache'].includes(E.at(s)?.kind)){walking=null;return}walking=setTimeout(next,170)}next()}
let patrolResumeAt=0,patrolEnabled=true,patrolVisuals=new Map(),patrolFrame=null;try{patrolEnabled=localStorage.getItem('seal-depths-patrols')!=='off'}catch{}
let controlClassic=false,controlMode='free',held=null,repeatTimer=null,drag=null,mouseDelta=0,frame=null,transition=null;
let freePose=null,navFrame=null,lastTick=0,bob=0;const pressed=new Map();const isFree=()=>controlMode==='free';
const reduced=matchMedia('(prefers-reduced-motion: reduce)');let atmosphere=!reduced.matches;try{const fx=localStorage.getItem('seal-depths-atmosphere');if(fx!==null)atmosphere=fx==='on'}catch{}
function fxPose(p){const now=performance.now(),battle=!reduced.matches?battleFrameAt(combatAnim,now):null;return {...p,patrolEnabled,fx:atmosphere&&!reduced.matches,time:(atmosphere&&!reduced.matches)?now/1000:0,patrols:reduced.matches?null:visualPatrols(now),battle,swing:battle?.swing||0,recoil:battle?.recoil||0}}
function clearPatrolVisuals(){if(patrolFrame!==null)cancelAnimationFrame(patrolFrame);patrolFrame=null;patrolVisuals.clear()}
function visualPatrols(now){const result=new Map();for(const [id,m] of patrolVisuals){if(now-m.start>=PATROL_GLIDE){patrolVisuals.delete(id);continue}if(s?.combat!==id)result.set(id,patrolPose(m,now))}return result}
function animatePatrols(){
 if(patrolFrame!==null||reduced.matches||!patrolVisuals.size)return;let last=0;
 function tick(now){patrolFrame=null;
  if(!s||document.hidden||$('game').hidden||town.isOpen()||document.querySelector('dialog[open]')||s.combat||combatAnim){clearPatrolVisuals();return}
  if(!visualPatrols(now).size){draw();return}
  if(navFrame===null&&frame===null&&!transition&&now-last>32){last=now;const rect=scene.getBoundingClientRect();if(rect.bottom>=0&&rect.top<=innerHeight){const p=isFree()&&freePose?freePose:cameraPose(s);renderView(scene,s,fxPose({...p,moving:true}))}}
  patrolFrame=requestAnimationFrame(tick);
 }patrolFrame=requestAnimationFrame(tick);
}
function patrolLabel(){$('patrol-toggle').textContent='Живой мир: '+(patrolEnabled?'вкл.':'выкл.');$('patrol-toggle').setAttribute('aria-pressed',String(patrolEnabled));$('patrol-toggle').title='○ спокойный · ▲ агрессивный · ◇ территориальный · ! обнаружил героя. При выключении патрули и автоматические нападения приостанавливаются.'}
function tickPatrol(){
 if(!patrolEnabled||performance.now()<patrolResumeAt||!s||s.combat||s.won||combatAnim||interactionFX.active||document.hidden||$('game').hidden||town.isOpen()||document.querySelector('dialog[open]')||!$('inventory-workbench').hidden||document.activeElement?.matches('input, textarea, select'))return;
 const before=cameraSnapshot(),r=E.advancePatrols(s);if(!r.moving.length&&!r.engage&&!r.updates?.length)return;
 if(r.engage){clearPatrolVisuals();interactionFX.stop();releaseLook();stopWalk();transitionCamera(before);render();return}
 const now=performance.now();for(const m of r.moving)patrolVisuals.set(m.id,{...m,start:now});
 if(r.alerts?.length){toast(s.log[0]);render()}else{frontControls();drawMapOnly();save()}
 if(reduced.matches||!r.moving.length)draw();else animatePatrols();
}
function syncStamina(){if(!s)return;s.stamina=Math.round(pace.stamina);$('stamina-meter').value=s.stamina;$('stamina-value').textContent=s.stamina+' / 100'+(pace.exhausted?' · усталость':'');$('stamina-meter').classList.toggle('low',s.stamina<22)}
function finishBattle(redraw=true){
 if(combatFrame!==null)cancelAnimationFrame(combatFrame);combatFrame=null;combatAnim=null;
 $('context').inert=false;$('context').removeAttribute('aria-busy');mobileUI?.sync();if(redraw&&s)draw();
}
function animateCombat(){
 if(combatFrame!==null||!combatAnim)return;let last=0;
 const tick=now=>{combatFrame=null;
  if(!s||!combatAnim||document.hidden||$('game').hidden||town.isOpen()||document.querySelector('dialog[open]')||reduced.matches){finishBattle(false);return}
  const dt=now-combatAnim.start;
  if(!combatAnim.playerSound&&dt>=BATTLE_MS*.16&&combatAnim.hero){combatAnim.playerSound=true;sound.attack(combatAnim.hero.damage>0,['mage','cleric'].includes(s.classId))}
  if(!combatAnim.enemySound&&dt>=BATTLE_MS*(combatAnim.hero?.70:.48)&&combatAnim.counter){combatAnim.enemySound=true;if(combatAnim.counter.damage)sound.hurt();else sound.attack(false)}
  if(dt>=BATTLE_MS){finishBattle();return}
  if(now-last>=30){last=now;const p=isFree()&&freePose?freePose:cameraPose(s);renderView(scene,s,fxPose(p))}
  combatFrame=requestAnimationFrame(tick);
 };combatFrame=requestAnimationFrame(tick);
}
controlMode=desktopPrefs.mode==='steps'?'grid':'free';controlClassic=false;
function cameraSnapshot(){return s?{...(isFree()&&freePose?freePose:cameraPose(s)),gx:s.x,gy:s.y,depth:s.depth,heading:s.heading}:null}
function cancelCamera(){if(frame!==null)cancelAnimationFrame(frame);frame=null;transition=null}
function transitionCamera(old){cancelCamera();if(isFree()){if(!s)return;if(!old||old.depth!==s.depth||old.gx!==s.x||old.gy!==s.y||s.combat||s.won||old.heading!==s.heading)freePose=centered(s);return}if(!old||!s||reduced.matches||old.depth!==s.depth||Math.abs(old.gx-s.x)+Math.abs(old.gy-s.y)>1)return;const to=cameraPose(s);if(old.x!==to.x||old.y!==to.y||old.angle!==to.angle)transition={from:old,to,start:performance.now()}}
function inputAllowed(){return !!s&&!$('game').hidden&&!town.isOpen()&&!document.querySelector('dialog[open]')&&!s.combat&&!combatAnim&&!s.won&&!document.hidden&&$('inventory-workbench').hidden}
function relative(n,explicit=true){if(!inputAllowed())return false;const h=E.HEADINGS[(s.heading+n)%4],o=E.visibleAt(s,s.x+h.dx,s.y+h.dy),raw=E.at(s,s.x+h.dx,s.y+h.dy);if(!explicit&&o?.kind==='trap'){act(()=>E.face(s,(s.heading+n)%4));toast('Ловушка впереди. Выбери действие или нажми E, чтобы рискнуть.');stopInput();return false}const moved=act(()=>E.relativeStep(s,n));if(moved&&raw?.kind==='trap'&&raw.opened){stopInput();toast(s.log[0]);return false}return moved}
function rotate(n){if(!inputAllowed())return false;if(!isFree())return act(()=>E.turn(s,n));turnByDelta(n*70,0);return true}
function inspect(){if(!inputAllowed())return;stopInput();if(act(()=>E.inspectAhead(s)))toast(s.log[0])}
function carefulStep(){if(!inputAllowed())return;stopInput();const prior=s.log[0],x=s.x,y=s.y;if(act(()=>E.carefulStep(s))&&(s.x===x&&s.y===y||s.log[0]!==prior))toast(s.log[0])}
function interactHere(){if(!inputAllowed())return;stopInput();if(E.secretAt(s)){document.exitPointerLock?.();if(!mobileUI?.openContext()){releaseLook();$('context').scrollIntoView({block:'nearest',behavior:'instant'});}return}if(controlClassic)return relative(0,true);const o=E.at(s);if(o?.kind==='shrine')return perform(()=>E.interact(s,'shrine'),'bless');if(o?.kind==='cache'&&E.quantity(s,'key'))return perform(()=>E.interact(s,'cache'),'loot');if(o?.kind==='exit')return leaveThroughExit();if(['shop','altar','cache'].includes(o?.kind)){ if(!mobileUI?.openContext()){releaseLook();$('context').scrollIntoView({block:'nearest',behavior:'instant'});}return}return relative(0,true)}
$('front-interact').addEventListener('click',interactHere);
$('inspect').addEventListener('click',inspect);
$('careful-step').addEventListener('click',carefulStep);
$('manual-disarm').addEventListener('click',()=>act(()=>E.attemptDisarm(s)));
$('disarm').addEventListener('click',()=>perform(()=>E.disarmAhead(s),'disarm'));
$('map-details').addEventListener('toggle',()=>{if(s&&$('map-details').open)drawMapOnly()});
function stopInput(){pace.speed=0;mobileAnalog={forward:0,strafe:0};held=null;if(repeatTimer!==null)clearTimeout(repeatTimer);repeatTimer=null;pressed.clear();if(navFrame!==null)cancelAnimationFrame(navFrame);navFrame=null;lastTick=0}
function holdInput(token,fn){stopInput();held=token;const tick=()=>{if(held!==token||!inputAllowed()){stopInput();return}if(!fn()||s.combat||s.won||E.secretAt(s)||['shop','altar','cache','shrine','exit'].includes(E.at(s)?.kind)){stopInput();return}repeatTimer=setTimeout(tick,220)};tick()}
function controlsLabel(){ $('control-style').textContent='Управление: '+({free:'свободное',grid:'по клеткам',classic:'классика'}[controlMode]);$('control-style').setAttribute('aria-label','Переключить управление: '+({free:'свободное',grid:'по клеткам',classic:'классика'}[controlMode]));$('control-status').textContent=controlClassic?'Q/E поворот · F действие':isFree()?'WASD + мышь · Shift бег · E действие':'Мышь или свайп — обзор · E действие';for(let b of document.querySelectorAll('[data-turn]'))b.querySelector('small').textContent=Number(b.dataset.turn)<0?(controlClassic?'Q':'←'):(controlClassic?'E':'→')}
function freeInput(token,dir){stopWalk();if(!inputAllowed())return;pressed.set(token,dir);if(dir===6&&navFrame===null)return;if(navFrame===null){lastTick=performance.now();navFrame=requestAnimationFrame(freeTick)}}
const hasAnalog=()=>Math.hypot(mobileAnalog.forward,mobileAnalog.strafe)>.001;
function releaseInput(token){pressed.delete(token);if(!hasAnalog()&&![...pressed.values()].some(x=>x!==6)&&navFrame!==null){cancelAnimationFrame(navFrame);navFrame=null;lastTick=0;if(s)draw()}}
function freeTick(now){
 navFrame=null;if(!isFree()||!inputAllowed()||(!pressed.size&&!hasAnalog())){stopInput();return}
 const dt=Math.max(.001,Math.min(.065,(now-lastTick)/1000));lastTick=now;let vals=[...pressed.values()],motion=combineMovement(Number(vals.includes(0))-Number(vals.includes(2)),Number(vals.includes(1))-Number(vals.includes(3)),mobileAnalog),f=motion.forward,r=motion.strafe,turn=Number(vals.includes(5))-Number(vals.includes(4));
 if(!freePose||Math.floor(freePose.x)!==s.x||Math.floor(freePose.y)!==s.y)freePose=centered(s);
 if(!f&&!r&&!turn){stopInput();draw();return}
 if(turn){freePose.angle=normalizeAngle(freePose.angle+dt*1.9*turn);const h=headingFor(freePose.angle);if(s.heading!==h){s.heading=h;frontControls()}}
 const beforePose=freePose;pace=planPace(pace,dt,{moving:!!(f||r),sprint:vals.includes(6)});let dirty=false,encounter=false,trapHeading=null,trapTriggered=false,trapHP=s.hp,loot=null;const result=advanceCamera(s.floor.tiles,freePose,f,r,dt,{speed:pace.speed,enter(dx,dy){
  const o=E.at(s,s.x+dx,s.y+dy),h=E.HEADINGS.findIndex(a=>a.dx===dx&&a.dy===dy);
  if(o?.kind==='trap'&&E.trapVisible(s,o)){trapHeading=h;return false}
  const before=interactionSnapshot(s),chests=s.chests;
  if(!E.move(s,dx,dy))return false;
  if(s.chests>chests)loot=interactionOutcome('loot',null,before,s);if(o?.kind==='trap'&&o.opened)trapTriggered=true;
  dirty=true;if(s.combat){encounter=true;return false}
  return {allow:true,stop:trapTriggered||!!loot||!!E.secretAt(s)||['shop','altar','cache','shrine','exit'].includes(o?.kind)};
 }});
 pace=finishPace(pace,dt,Math.hypot(result.pose.x-beforePose.x,result.pose.y-beforePose.y));syncStamina();if(pace.footstep)sound.step(pace.running);freePose=encounter?centered(s):result.pose;
 if(trapHeading!==null){s.heading=trapHeading;freePose.angle=trapHeading*Math.PI/2;toast('Ловушка впереди. Обезвредь её или нажми E, чтобы рискнуть.');dirty=true}
 if(dirty){render();if(loot){interactionFX.play(loot);sound.interaction('loot')}if(s.combat||s.won||Math.floor(freePose.x)!==s.x||Math.floor(freePose.y)!==s.y)freePose=centered(s)}
 if(trapTriggered){if(s.hp<trapHP)sound.hurt();toast(s.log[0])}
 if(result.stopped||encounter||trapHeading!==null){stopInput();draw();return;}
 if(f||r)bob=pace.bob;renderView(scene,s,fxPose({...freePose,moving:true,bob:reduced.matches?0:bob}));
 if((pressed.size||hasAnalog())&&inputAllowed())navFrame=requestAnimationFrame(freeTick);else{stopInput();draw()}
}
// Mobile schemes share the authoritative free/grid paths. A temporary
// mobile choice never overwrites the desktop keyboard/mouse preference.
function mobileSetMode(scheme){
 if(desktopMode===null)desktopMode=controlMode;
 const next=scheme==='steps'?'grid':'free';town.setMobileScheme?.(scheme);
 if(controlMode===next)return;
 releaseLook();controlMode=next;controlClassic=false;if(s)freePose=centered(s);
 controlsLabel();if(s){frontControls();draw()}
}
function mobileRestoreMode(){
 town.setMobileScheme?.(null);if(desktopMode===null)return;
 releaseLook();controlMode=desktopMode;controlClassic=controlMode==='classic';desktopMode=null;
 if(s)freePose=centered(s);controlsLabel();if(s){frontControls();draw()}
}
function mobileVector(forward,strafe){
 if(town.isOpen()){town.mobileVector?.(forward,strafe);return}
 const moving=Math.hypot(forward,strafe)>.001;
 if(!moving||!isFree()||!inputAllowed()){mobileAnalog={forward:0,strafe:0};if(![...pressed.values()].some(x=>x!==6)&&navFrame!==null){cancelAnimationFrame(navFrame);navFrame=null;lastTick=0;if(s)draw()}return}
 stopWalk();mobileAnalog={forward,strafe};if(navFrame===null){lastTick=performance.now();navFrame=requestAnimationFrame(freeTick)}
}
function mobileRun(active){if(town.isOpen()){town.mobileRun?.(active);return}if(active&&isFree())freeInput('mobile-run',6);else releaseInput('mobile-run')}
function updateDesktopGuide(){
 const locked=document.pointerLockElement===lookCanvas,enabled=inputAllowed();
 const health=$('desktop-combat-health');health.hidden=!s?.combat;if(s?.combat){const stats=E.stats(s);health.textContent='♥ '+s.hp+'/'+stats.hp+' · ♦ '+s.mp+'/'+stats.mp;}
 $('desktop-capture').disabled=!enabled;
 $('desktop-capture').textContent=locked?'Esc — курсор':desktopPrefs.mode==='fps'&&!lockFailed?'Играть мышью':'Обзор мышью';
 $('desktop-guide-text').textContent=s?.combat?'1–7 действия · Space атака · I рюкзак':locked?'WASD · E действие · Esc курсор':desktopPrefs.mode==='steps'?'WASD шаг · ← → поворот · E действие':desktopPrefs.mode==='drag'||lockFailed?'WASD · держи левую кнопку для обзора · E': 'Клик по сцене · WASD · E · Esc';
 $('control-style').textContent='Настроить управление';
 $('desktop-mode').value=desktopPrefs.mode;
 $('desktop-sensitivity').value=desktopPrefs.sensitivity;
 $('desktop-sensitivity-value').textContent=desktopPrefs.sensitivity.toFixed(2)+'×';
 $('desktop-invert-y').checked=desktopPrefs.invertY;
 $('desktop-mode-description').textContent=desktopPrefs.mode==='fps'?'Клик по сцене включает непрерывный обзор. Esc возвращает курсор.':desktopPrefs.mode==='drag'?'Удерживай левую кнопку и веди мышь. Курсор не захватывается.':'Одна клавиша — один шаг. Стрелки влево/вправо поворачивают на 90°.';
}
function openDesktopSettings(){
 if(!desktopLayout())return;stopWalk();releaseLook();town.stop?.();updateDesktopGuide();$('desktop-controls-dialog').showModal();
}
function applyDesktopPrefs(value){
 desktopPrefs=saveDesktopPrefs(undefined,value);lockFailed=false;
 if(!mobileUI?.active()){releaseLook();controlMode=desktopPrefs.mode==='steps'?'grid':'free';controlClassic=false;if(s)freePose=centered(s);controlsLabel();if(s){frontControls();draw()}}
 town.desktopPrefsChanged?.();updateDesktopGuide();
}
$('control-style').addEventListener('click',openDesktopSettings);
$('desktop-settings-open').addEventListener('click',openDesktopSettings);
$('town-desktop-settings').addEventListener('click',openDesktopSettings);
$('desktop-mode').addEventListener('change',()=>applyDesktopPrefs({...desktopPrefs,mode:$('desktop-mode').value}));
$('desktop-sensitivity').addEventListener('input',()=>applyDesktopPrefs({...desktopPrefs,sensitivity:Number($('desktop-sensitivity').value)}));
$('desktop-invert-y').addEventListener('change',()=>applyDesktopPrefs({...desktopPrefs,invertY:$('desktop-invert-y').checked}));
$('desktop-controls-reset').addEventListener('click',()=>applyDesktopPrefs(DEFAULT_DESKTOP_PREFS));
$('desktop-controls-form').addEventListener('submit',e=>{e.preventDefault();$('desktop-controls-dialog').close()});
$('desktop-controls-dialog').addEventListener('close',updateDesktopGuide);

for(let b of document.querySelectorAll('[data-relative],[data-turn]')){const step=b.hasAttribute('data-relative')?()=>relative(Number(b.dataset.relative),controlClassic):()=>rotate(Number(b.dataset.turn));b.addEventListener('pointerdown',e=>{if(e.button!==0)return;e.preventDefault();b.setPointerCapture?.(e.pointerId);if(mobileUI?.stepTap()||desktopLayout()&&desktopPrefs.mode==='steps'){step();return}if(isFree())freeInput('pointer'+e.pointerId,b.hasAttribute('data-relative')?Number(b.dataset.relative):Number(b.dataset.turn)<0?4:5);else holdInput('pointer'+e.pointerId,step)});for(let event of ['pointerup','pointercancel','lostpointercapture'])b.addEventListener(event,e=>{releaseInput('pointer'+e.pointerId);if(held==='pointer'+e.pointerId)stopInput()});b.addEventListener('click',e=>{if(e.detail===0)step()})}
function turnByDelta(delta,dy=0,desktopLook=false){if(!inputAllowed())return;if(desktopLook){const v=adjustedLook(delta,dy,desktopPrefs);delta=v.dx;dy=v.dy}if(isFree()){if(!freePose)freePose=centered(s);freePose=cameraLook(freePose,delta,dy);let h=headingFor(freePose.angle);if(h!==s.heading){s.heading=h;frontControls()}if(navFrame===null)draw();return}mouseDelta+=delta;if(Math.abs(mouseDelta)>=58){rotate(Math.sign(mouseDelta));mouseDelta=0}}
const lookCanvas=$('scene');
let wasLocked=false;
const desktopCapture=async()=>{
 if(document.pointerLockElement===lookCanvas){releaseLook();return}
 if(!inputAllowed())return;
 lookCanvas.focus({preventScroll:true});
 if(desktopPrefs.mode==='steps'||desktopPrefs.mode==='drag'||lockFailed){toast('Удерживай левую кнопку по сцене для обзора, или используй стрелки.');return}
 if(!await requestLookLock(lookCanvas,()=>{lockFailed=true;toast('Захват мыши недоступен. Удерживай левую кнопку по сцене для обзора.')}))updateDesktopGuide();
};
lookCanvas.addEventListener('pointerdown',e=>{
 if(e.button!==0||!inputAllowed()||document.pointerLockElement===lookCanvas)return;
 lookCanvas.focus({preventScroll:true});
 if(e.pointerType==='mouse'&&desktopLayout()&&desktopPrefs.mode==='fps'&&!lockFailed){e.preventDefault();desktopCapture();return}
 drag={id:e.pointerId,x:e.clientX,y:e.clientY,desktop:e.pointerType==='mouse'&&desktopLayout()};mouseDelta=0;try{lookCanvas.setPointerCapture?.(e.pointerId)}catch{}
});
lookCanvas.addEventListener('pointermove',e=>{if(drag?.id===e.pointerId){const delta=e.clientX-drag.x,dy=e.clientY-drag.y;drag.x=e.clientX;drag.y=e.clientY;turnByDelta(delta,dy,drag.desktop)}});
for(let ev of ['pointerup','pointercancel','lostpointercapture'])lookCanvas.addEventListener(ev,()=>{drag=null;mouseDelta=0});
$('mouse-look').addEventListener('click',desktopCapture);$('desktop-capture').addEventListener('click',desktopCapture);
document.addEventListener('pointerlockchange',()=>{const locked=document.pointerLockElement===lookCanvas;if(wasLocked&&!locked){stopInput();drag=null}wasLocked=locked;$('mouse-look').setAttribute('aria-pressed',String(locked));$('mouse-look').textContent=locked?'Освободить мышь · Esc':'Обзор мышью';lookCanvas.classList.toggle('desktop-locked',locked);mouseDelta=0;updateDesktopGuide()});
document.addEventListener('pointerlockerror',()=>{if(desktopLayout()&&!town.isOpen()){lockFailed=true;updateDesktopGuide();toast('Обзор перетаскиванием доступен.')}});
document.addEventListener('mousemove',e=>{if(document.pointerLockElement===lookCanvas)turnByDelta(e.movementX,e.movementY,true)});

function releaseLook(){stopInput();drag=null;mouseDelta=0;if(document.pointerLockElement===lookCanvas)document.exitPointerLock?.()}
document.addEventListener('focusin',e=>{if(e.target?.closest?.('dialog,#inventory-workbench'))releaseLook()});
window.addEventListener('blur',releaseLook);document.addEventListener('visibilitychange',()=>{if(document.hidden)releaseLook()});
document.addEventListener('keydown',e=>{
 if(!s||$('game').hidden||document.querySelector('dialog[open]')||e.ctrlKey||e.altKey||e.metaKey)return;
 const code=e.code,keyboardOnDesktop=desktopLayout(),invOpen=!$('inventory-workbench').hidden;
 if(code==='Escape'){releaseLook();town.stop?.();if(invOpen&&!e.repeat){e.preventDefault();inventoryUI.close();}return}
 if(editableTarget(e.target)||editableTarget(document.activeElement))return;
 if(code==='Tab'&&document.pointerLockElement){releaseLook();town.stop?.();return}
 if(code==='KeyI'){e.preventDefault();if(!e.repeat)inventoryUI.toggle();return}
 if(invOpen||document.activeElement?.closest?.('#inventory-workbench'))return;
 if(keyboardOnDesktop&&code==='KeyT'){e.preventDefault();if(!e.repeat)openTactics();return}
 if(keyboardOnDesktop&&s.combat&&!town.isOpen()){
  const action=COMBAT_KEYS[code];if(action){if(code==='Space'&&document.activeElement?.closest?.('button,a,summary'))return;e.preventDefault();if(!e.repeat&&!combatAnim&&!$('context').inert){const button=$('context').querySelector('[data-combat-action="'+action+'"]');if(button&&!button.disabled)button.click()}return}
  return
 }
 if(town.isOpen())return;
 if(keyboardOnDesktop&&code==='KeyM'&&!e.repeat){e.preventDefault();releaseLook();$('map-details').open=!$('map-details').open;if($('map-details').open){drawMapOnly();$('map-details').scrollIntoView({block:'nearest'})};return}
 const keys={KeyW:0,ArrowUp:0,KeyS:2,ArrowDown:2,KeyA:3,KeyD:1};
 if(Object.hasOwn(keys,code)){e.preventDefault();if(!e.repeat&&inputAllowed()){if(isFree())freeInput(code,keys[code]);else if(keyboardOnDesktop&&desktopPrefs.mode==='steps')relative(keys[code],false);else holdInput(code,()=>relative(keys[code],controlClassic))}return}
 if(['ArrowLeft','ArrowRight','KeyQ'].includes(code)||controlClassic&&code==='KeyE'){e.preventDefault();if(!e.repeat&&inputAllowed()){const left=code==='ArrowLeft'||code==='KeyQ';if(isFree())freeInput(code,left?4:5);else if(keyboardOnDesktop&&desktopPrefs.mode==='steps')rotate(left?-1:1);else holdInput(code,()=>rotate(left?-1:1))}return}
 if(isFree()&&['ShiftLeft','ShiftRight'].includes(code)){if(!e.repeat)freeInput(code,6);return}
 if(e.repeat)return;
 if(code==='KeyF'||!controlClassic&&code==='KeyE'){e.preventDefault();stopInput();interactHere()}
 else if(code==='KeyR'){e.preventDefault();inspect()}
 else if(code==='KeyC'&&keyboardOnDesktop){e.preventDefault();carefulStep()}
});

document.addEventListener('keyup',e=>{releaseInput(e.code);if(held===e.code)stopInput()});
controlsLabel();updateDesktopGuide();
$('full-view').addEventListener('click',async()=>{try{if(document.fullscreenElement){await document.exitFullscreen()}else await $('game').requestFullscreen()}catch{toast('Полноэкранный режим недоступен в этом браузере.')}});document.addEventListener('fullscreenchange',()=>{$('full-view').textContent=document.fullscreenElement?'Выйти из полноэкранного':'На весь экран';if(s)draw()});
$('map').addEventListener('click',e=>{if(!s||s.combat||combatAnim||s.won)return;const rect=e.currentTarget.getBoundingClientRect(),x=Math.floor((e.clientX-rect.left)*e.currentTarget.width/rect.width/TILE)+offsetX,y=Math.floor((e.clientY-rect.top)*e.currentTarget.height/rect.height/TILE)+offsetY;walk(E.pathTo(s,x,y))});
$('rest').addEventListener('click',()=>perform(()=>E.rest(s),'rest'));
let resizeTimer;window.addEventListener('resize',()=>{clearTimeout(resizeTimer);if(s)desktopRender();resizeTimer=setTimeout(()=>{if(s)draw()},100)});
function meter(label,value,max,cls){let box=create('div','','bar-row'),lab=create('div','','bar-label'),m=create('progress','','meter '+cls);m.max=max;m.value=value;m.setAttribute('aria-label',label);lab.append(span(label),create('b',value+' / '+max));box.append(lab,m);return box}
function stat(label,value,cls=''){let el=create('div','','stat '+cls);el.append(span(label),create('b',String(value)));return el}
function hero(){syncStamina();let t=E.stats(s),c=E.CLASSES[s.classId];$('avatar').textContent=c.icon;$('hero-title').textContent=s.name;$('hero-class').textContent=E.RACES[s.race].name+' · '+c.name;$('hero-background').textContent=E.BACKGROUNDS[s.background||'wanderer'].name;replace($('bars'),meter('Здоровье',s.hp,t.hp,'hp'),meter('Мана',s.mp,t.mp,'mp'),meter('Опыт · ур. '+s.level,s.xp,E.xpNeed(s),'xp'));replace($('stats'),stat('Атака',t.atk),stat('Защита',t.def),stat('Золото',s.gold,'gold'),stat('Уровень',s.level));let sheet=$('ability-sheet');replace(sheet);if(E.isD20(s)){sheet.append(create('h3','Характеристики · d20'),create('p','Мастерство +'+E.mastery(s),'muted'));let grid=create('div','','ability-grid');for(let [k,n] of Object.entries(E.abilities(s))){let el=create('div','','ability');el.append(span(E.ABILITIES[k]),create('strong',String(n)),span((E.mod(n)>=0?'+':'')+E.mod(n),'ability-mod'));if(s.points)el.append(btn('+1',()=>act(()=>E.trainAbility(s,k)),'quiet',!!s.combat||n>=20||s.won));grid.append(el)}sheet.append(grid)}let training=$('training');replace(training);if(s.points){training.append(create('h3','Очки развития: '+s.points));let grid=create('div','','train-grid');for(let [k,label] of [['hp','+10 HP'],['mp','+6 MP'],['atk','+2 атака'],['def','+1 защита']])grid.append(btn(label,()=>act(()=>E.train(s,k)),'',!!s.combat));training.append(grid)}replace($('equipment'),...['weapon','armor','charm'].map(k=>{let el=create('div','','slot');el.append(span(k==='weapon'?'Оружие · ':k==='armor'?'Защита · ':'Талисман · '),create('strong',s.equip[k]?E.ITEMS[s.equip[k]].name+(s.enhancements[s.equip[k]]?' +'+s.enhancements[s.equip[k]]:''):'Пусто',s.equip[k]?('rarity-'+(E.ITEMS[s.equip[k]].rarity||'common')):''));return el}));inventoryPanel()}
function inventoryPanel(){inventoryUI.refresh()}
function skillTree(){
 const root=$('skill-tree'),perks=Object.entries(E.PERKS).filter(([,p])=>ownClass(p));
 replace(root);$('skill-points').textContent='Свободных очков: '+s.points+' · обычные характеристики и таланты используют один резерв';levelUI.renderTraining(s);
 for(const branch of [...new Set(perks.map(([,p])=>p.branch))]){
  const branchPerks=perks.filter(([,p])=>p.branch===branch),col=create('div','','skill-branch');
  col.append(create('h3',branch),create('p',branchPerks.filter(([id])=>E.hasPerk(s,id)).length+'/'+branchPerks.length+' освоено','skill-progress'));
  for(const [id,p] of branchPerks){
   const learned=E.hasPerk(s,id),access=E.perkAccess(s,id),available=!learned&&!s.combat&&!s.won&&s.points>0&&access.ok;
   const node=create('div','','skill-node'+(learned?' learned':available?' available':''));node.dataset.perk=id;
   const requirements=[requirementText(p),p.requires?'После: '+E.PERKS[p.requires].name:''].filter(Boolean).join(' · ');
   node.append(create('strong',p.name+(learned?' ✓':'')),create('p',p.desc));
   if(requirements)node.append(create('small',requirements,'gear-item-requirement'));
   if(!learned&&!access.ok)node.append(create('small',access.reason,'gear-lock'));
   const buttonLabel=learned?'Освоено':!access.ok?'Закрыто':s.combat?'После боя':s.won?'Поход завершён':s.points<1?'Нет свободных очков':'Изучить · 1 очко';
   node.append(btn(buttonLabel,()=>{if(act(()=>E.learn(s,id)))skillTree()},'quiet',!available));col.append(node)
  }
  root.append(col)
 }
}
function banner(icon,title,description,danger=false){let b=create('div','','context-banner'+(danger?' danger':''));const o=s&&(E.secretAt(s)||E.at(s)||(s.x===1&&s.y===1?{kind:'camp'}:null)),art=o&&dungeonImage(o,s.depth);if(art){const cv=create('canvas','','context-art');cv.width=cv.height=art.width;cv.setAttribute('aria-hidden','true');cv.getContext('2d').drawImage(art,0,0);b.append(cv)}else b.append(span(icon,'context-icon'));b.append(create('h3',title),create('p',description));return b}
const fmtRange=([a,b])=>a===b?String(a):a+'–'+b;
function intentText(intent){
 return [intent.name,intent.damageTaken<100?'щит −'+(100-intent.damageTaken)+'% урона':null,
  intent.effect?'угроза: '+E.CONDITIONS[intent.effect].name:null].filter(Boolean).join(' · ');
}
function typesText(types){return types.map(id=>E.DAMAGE_TYPES[id].icon+' '+E.DAMAGE_TYPES[id].name).join(', ')}
function affinityDetails(o){
 const a=E.affinityFor(o),box=create('div','','affinity-details');
 if(a.weak.length)box.append(create('p','Слабость +25%: '+typesText(a.weak),'affinity-weak'));
 if(a.resist.length)box.append(create('p','Сопротивление −20%: '+typesText(a.resist),'affinity-resist'));
 if(a.immune.length)box.append(create('p','Иммунитет: '+a.immune.map(id=>E.ENEMY_EFFECTS[id].name).join(', '),'muted'));
 return box;
}
function schoolText(school){
 const t=E.DAMAGE_TYPES[school.type],n=school.multiplier;
 return t.icon+' '+t.name+(n>100?' +25%':n<100?' −20%':'')+(school.effect?' · '+(school.immune?'иммунитет: ':'')+E.ENEMY_EFFECTS[school.effect].name:'');
}
function enemyStatusText(){return E.activeEnemyEffects(s).map(c=>c.icon+' '+c.name+' '+c.left+'х').join(' · ')}
function statusText(){return E.activeConditions(s).map(c=>c.icon+' '+c.name+' '+c.left+'х').join(' · ')}
function remediesFor(condition){return Object.entries(E.ITEMS).filter(([id,it])=>it.cleanse?.includes(condition)).map(([id,it])=>it.name+' ×'+E.quantity(s,id)).join(' · ')}
function conditionDetails(box){
 const active=E.activeConditions(s);if(!active.length)return;
 const list=create('div','','condition-list');
 for(const c of active){const line=create('div','','condition-chip condition-'+c.id);
  line.append(create('strong',c.icon+' '+c.name+' · '+c.left+' х.'),create('small',c.description+' Лечение: '+remediesFor(c.id)));list.append(line)}
 box.append(list);
}
function bestiaryContent(){
 const depth=Number($('bestiary-depth').value),box=$('bestiary-list'),guide=$('condition-guide');replace(box);replace(guide);
 for(const e of E.bestiary(depth)){
  const card=create('article','','bestiary-card'),media=create('div','','bestiary-media'),asset=dungeonImage(e,depth);
  if(asset){const cv=create('canvas');cv.width=cv.height=128;cv.setAttribute('aria-hidden','true');cv.getContext('2d').drawImage(asset,0,0,128,128);media.append(cv)}
  else media.append(span('◈','context-icon'));
  const details=create('div'),special=e.profile.special;details.append(create('small',e.kind==='boss'?'СТРАЖ ПЕЧАТИ':e.elite?'ЭЛИТНЫЙ · '+e.temperament:e.temperament,'eyebrow'),create('h3',e.name),create('strong',e.profile.style),create('p',e.profile.description),
   create('p','Особый приём · каждый '+special.period+'-й ход: '+special.name+(special.effect?' · '+E.CONDITIONS[special.effect].name:'')+(special.damageTaken<100?' · щит −'+(100-special.damageTaken)+'% урона':''),'muted'));
  details.append(affinityDetails(e));card.append(media,details);box.append(card)
 }
 for(const [id,c] of Object.entries(E.CONDITIONS)){const el=create('div','','condition-guide-entry');el.append(create('strong',c.icon+' '+c.name+' · '+c.turns+' хода'),create('p',c.description),create('small','Лечение: '+remediesFor(id)));guide.append(el)}
 for(const c of Object.values(E.ENEMY_EFFECTS)){const el=create('div','','condition-guide-entry');el.append(create('strong','Враг · '+c.icon+' '+c.name),create('p',c.description));guide.append(el)}
 guide.append(create('p','Эффекты героя вступают в силу после ответа врага, действуют два следующих успешных хода и не складываются; повторное попадание обновляет срок. Иммунный враг не получает этот эффект. Временный урон не завершает бой сам.','note'));
 guide.append(create('p','Защита или уклонение предотвращают новые состояния. Вредящие состояния не убивают сами по себе, но могут оставить 1 HP. При отступлении и после боя состояния исчезают.','note'));
}
function openBestiary(){
 if(!s||combatAnim)return;stopWalk();releaseLook();town.stop?.();const select=$('bestiary-depth');replace(select);
 for(let d=1;d<=s.depth;d++){const opt=create('option',d+' · '+E.FLOORS[d-1].name);opt.value=d;select.append(opt)}select.value=s.depth;bestiaryContent();$('bestiary-dialog').showModal()
}
$('bestiary-open').addEventListener('click',openBestiary);$('bestiary-depth').addEventListener('change',bestiaryContent);
function storyContent(){
 const box=$('story-content'),rep=E.storyReputation(s),record=s.storyPath?.[s.depth],scene=E.STORY_SCENES[s.depth-1],cleared=s.floor.objects.some(o=>o.kind==='boss'&&o.dead),canLeave=!s.combat&&!s.won&&cleared&&E.at(s)?.kind==='exit';replace(box);
 const ranks=create('div','','story-ranks');
 for(const [id,path] of Object.entries(E.STORY_PATHS)){const n=rep[id],card=create('section','','story-rank');card.append(create('h3',path.name+' · '+n+'/6'),meter('Репутация',n,6,'xp'),create('p',(n>=2?'✓ ':'○ ')+'2 решения: '+path.effect2,n>=2?'active':'muted'),create('p',(n>=4?'✓ ':'○ ')+'4 решения: '+path.effect4,n>=4?'active':'muted'));ranks.append(card)}
 box.append(ranks,create('p','Каждое решение необратимо; можно следовать одному пути или сочетать оба. Эффекты накапливаются и действуют до конца похода.','note'));
 if(cleared){box.append(create('h3',scene.title),create('p',scene.summary));
  if(record)box.append(create('p','Принято решение: '+E.STORY_PATHS[record].title,'story-confirmed'),create('p',scene[record]));
  else if(canLeave){const cards=create('div','','story-options');for(const [id,path] of Object.entries(E.STORY_PATHS)){const card=create('section','','story-choice');
   const reward=Object.entries(path.items).map(([k,n])=>E.ITEMS[k].name+' ×'+n).join(' · ');
   card.append(create('h3',path.title),create('p',scene[id]),create('small','Награда: '+reward),btn('Выбрать: '+path.title,()=>{if(act(()=>E.chooseStoryPath(s,id)))storyContent()},'primary',!E.storyChoiceReady(s,id)));
   if(!E.storyChoiceReady(s,id))card.append(create('small','Освободи место в рюкзаке.','muted'));cards.append(card)}box.append(cards)}
  else if(!record)box.append(create('p','Решение доступно у открытых врат этой глубины.','muted'));
 }else box.append(create('p','После победы над боссом у открытой лестницы появится новое сюжетное решение.','muted'));
 if(canLeave){const label=record?'Продолжить путь': 'Продолжить без решения';box.append(btn(label,()=>{$('story-dialog').close();act(()=>E.descend(s))},record?'primary':'quiet',false))}
 const hist=Object.entries(s.storyPath||{}).sort((a,b)=>Number(a[0])-Number(b[0]));
 if(hist.length){const history=create('section','','story-history');history.append(create('h3','Принятые решения · '+hist.length));for(const [d,id] of hist){history.append(create('strong','Глубина '+d+' · '+E.STORY_SCENES[Number(d)-1].title),create('p',E.STORY_PATHS[id].title+': '+E.STORY_SCENES[Number(d)-1][id]))}box.append(history)}
}
function openStory(){if(!s||combatAnim)return;stopWalk();releaseLook();town.stop?.();storyContent();$('story-dialog').showModal()}
$('story-open').addEventListener('click',openStory);
function openCityJournal(){
 if(!s||combatAnim)return;stopWalk();releaseLook();town.stop?.();
 renderCityJournal(s,$('city-journal-content'),create,(city,id)=>townWorld(city).npcs.find(n=>n.id===id)?.name||'Житель');
 $('city-journal-dialog').showModal()
}
$('city-journal-open').addEventListener('click',openCityJournal);

function leaveThroughExit(){
 if(s.floor.objects.some(o=>o.kind==='boss'&&!o.dead))return false;
 if(!s.storyPath?.[s.depth]){openStory();return true}return act(()=>E.descend(s));
}
function tacticsContent(){
 const choices=$('tactics-choices'),forecast=$('tactics-forecast'),enemy=E.currentEnemy(s);replace(choices);replace(forecast);
 if(enemy){const intent=E.enemyIntent(enemy);forecast.append(create('strong',enemy.name+' · '+intentText(intent),intent.power>1||intent.effect?'danger':'muted'),create('p',intent.effect?'Особый удар может наложить '+E.CONDITIONS[intent.effect].name+'. Защита или уклонение предотвращают эффект.':intent.damageTaken<100?'Враг закрывается щитом. Лучше восстановить ману или применить припасы.':intent.power>1?'Враг готовит усиленный удар. Оборона помогает пережить ответ.':'Взвесь силу удара, вероятность попадания и ответный урон.','muted'))}
 else forecast.append(create('p','Стойка сохранится до следующей смены, в том числе между сражениями.','muted'));
 conditionDetails(forecast);if(enemy){
 const f=E.tacticalForecast(s,enemy);forecast.append(affinityDetails(enemy));
 const schools=create('div','','school-grid');
 for(const [id,title] of [['attack','Обычный удар'],['skill','Навык'],['special','Особый приём']]){
  const school=f.schools[id],row=create('div','','school-row');row.append(create('strong',title),create('span',schoolText(school),school.multiplier>100?'affinity-weak':school.multiplier<100?'affinity-resist':''));
  if(school.effect&&!school.immune)row.append(create('small',E.ENEMY_EFFECTS[school.effect].description+' Действует 2 следующих хода.'));schools.append(row)
 }
 forecast.append(schools);if(f.enemyEffects.length){const el=create('div','','enemy-effects');el.append(create('strong','Действующие эффекты врага'));for(const c of f.enemyEffects)el.append(create('p',c.icon+' '+c.name+' · '+c.left+' х. · '+c.description));forecast.append(el)}
 if(f.enemyTick)forecast.append(create('p','Урон врагу от текущих состояний: до '+f.enemyTick+' HP отдельно в конце хода.','affinity-weak'));
 if(f.conditionTick)forecast.append(create('p','Отдельно: до '+f.conditionTick+' HP от текущих состояний в конце хода. Не входит в прогноз ответного удара.','condition-summary'));
 }
 for(const [id,stance] of Object.entries(E.STANCES)){
  const selected=E.stanceId(s)===id,card=create('section','','tactics-card'+(selected?' selected':''));
  card.append(create('h3',stance.icon+' '+stance.name),create('p',stance.desc));
  if(enemy){
   const f=E.tacticalForecast(s,enemy,id),skill=s.mp<E.skillCost(s)?'не хватает MP':String(f.skill),special=s.level<3?'с ур. 3':s.specialCooldown?'КД '+s.specialCooldown:s.mp<E.signatureCost(s)?'не хватает MP':String(f.special);
   card.append(create('p','Атака '+fmtRange(f.attack)+' · навык '+skill+' · особый '+special,'tactical-damage'),
    create('p','Ответ '+fmtRange(f.incoming)+' HP · при защите '+fmtRange(f.guarded)+' HP','tactical-incoming'),
    create('small',E.isD20(s)?'Попадание '+f.attackChance+'% · враг '+f.enemyChance+'%':'Шанс крита '+f.classicCrit+'%'));
  }
  const b=btn(selected?'Текущая стойка':'Выбрать: '+stance.name,()=>{if(act(()=>E.setStance(s,id))){tacticsContent();$('tactics-choices').querySelector('[aria-pressed=true]')?.focus({preventScroll:true})}},selected?'quiet':'primary',s.won);
  b.setAttribute('aria-pressed',String(selected));card.append(b);choices.append(card)
 }
}
function openTactics(){if(!s||s.won||combatAnim)return;stopWalk();releaseLook();town.stop?.();tacticsContent();$('tactics-dialog').showModal()}
$('tactics-open').addEventListener('click',openTactics);
function openContracts(){if(!s)return;stopWalk();releaseLook();contractsDialog();$('contracts-dialog').showModal()}
function contractHistory(box){
 const records=Object.entries(s.contracts).filter(([d])=>Number(d)!==s.depth).sort((a,b)=>Number(b[0])-Number(a[0]));
 if(!records.length)return;
 const hist=create('details','','contract-history'),head=create('summary','Архив поручений · '+records.length);hist.append(head);
 for(const [d,q] of records){const title=E.CONTRACTS[q.id].name,pack=q.claimed?E.contractReward({...s,depth:Number(d)},q.reward):null;
  hist.append(create('p','Этаж '+d+' · '+title+' · '+(q.claimed?'выполнено, награда: '+pack.title:'не завершено'),'muted'))}
 box.append(hist)
}
function contractsDialog(){let box=$('guide-content'),guide=E.GUIDES[s.depth-1],contract=s.contracts[s.depth],meet=E.canMeetGuide(s);replace(box);let person=create('div','','guide-person');person.append(span('◈','guide-mark'),create('strong',guide.name),create('p',guide.story));box.append(person);
 if(E.isD20(s)){let scene=create('details','','dialogue-panel'),past=s.d20.story?.[s.depth];scene.open=!!past;scene.append(create('summary','Разговор у костра'+(past?' · завершён':' · необязательно')),create('p','Одна история на каждую глубину. Сделай выбор героя.','muted'));
 if(past)scene.append(create('strong',E.GUIDE_DIALOGUES[past.id].name+' · '+(past.success?'удалось':'не удалось')),create('p',E.GUIDE_DIALOGUES[past.id].speech));
 else for(let [id,d] of Object.entries(E.GUIDE_DIALOGUES)){let item=create('div','','dialogue-choice');item.append(create('p','«'+d.speech+'»'),create('small',d.desc+(d.ability?' Сложность '+E.guideDC(s)+'.':'')),btn(d.name,()=>{if(act(()=>E.guideDialogue(s,id)))contractsDialog()},'quiet',!meet||s.won||id==='aid'&&s.gold<5));scene.append(item)}box.append(scene)}
 if(!meet)box.append(create('p','Чтобы взять или сдать поручение, вернись к костру либо к открытой после босса лестнице. Прогресс учитывается за текущий этаж.','muted'));
 if(!contract){
 box.append(create('h3','Доска поручений · '+Object.keys(E.CONTRACTS).length),create('p','Выбери одно задание. Прогресс считается за этаж; до получения награды его можно заменить у проводника.','note'));
 const board=create('div','','contract-board');
 for(let [id,c] of Object.entries(E.CONTRACTS)){let el=create('div','','contract-option'),p=E.contractProgress(s,id);
  el.append(create('strong',c.name),create('p',c.description),meter(c.unit,p.value,p.goal,'xp'),btn('Принять: '+c.name,()=>{if(act(()=>E.acceptContract(s,id)))contractsDialog()},'primary',!meet||s.won));board.append(el)}
 box.append(board);contractHistory(box);return}
 let c=E.CONTRACTS[contract.id],p=E.contractProgress(s,contract.id),el=create('div','','contract-option active-contract');el.append(create('strong',c.name),create('p',c.description),meter(c.unit,p.value,p.goal,'xp'),create('p',contract.claimed?'Поручение завершено. Награда получена.':p.ready?'Цель выполнена! Выбери награду у проводника.':'Поручение в работе.','muted'));
 if(!contract.claimed){let b=create('div','','reward-options');
 for(const id of ['gold','supplies','craft']){const pack=E.contractReward(s,id),space=E.contractRewardReady(s,id),summary=[...(pack.gold?[pack.gold+' золота']:[]),...Object.entries(pack.items).map(([item,n])=>E.ITEMS[item].name+' ×'+n)].join(' · ');
  const card=create('div','','reward-card');card.append(create('strong',pack.title),create('p',summary),btn('Получить: '+pack.title,()=>{if(act(()=>E.claimContract(s,id)))contractsDialog()},id==='gold'?'primary':'quiet',!meet||!p.ready||!space));if(!space)card.append(create('small','Освободи место в рюкзаке или кошельке.','muted'));b.append(card)}
 el.append(b,create('p','За любой выбор: '+(30+s.depth*10)+' опыта.','muted'))
 }else el.append(create('p','Награда: '+E.contractReward(s,contract.reward).title,'muted'));box.append(el);
 if(!contract.claimed&&!s.won)box.append(create('p','Можно вернуть поручение без награды и выбрать другое. Найденные тайны, сундуки и победы сохранятся.','muted'),btn('Вернуть и выбрать другое',()=>{if(act(()=>E.abandonContract(s)))contractsDialog()},'quiet',!meet));
 contractHistory(box)
}
function contractSummary(){let box=$('contract-summary'),q=s.contracts[s.depth];replace(box,span('ПОРУЧЕНИЕ ПРОВОДНИКА','eyebrow'));if(q){let p=E.contractProgress(s,q.id);box.append(create('h3',E.CONTRACTS[q.id].name),create('p',q.claimed?'Награда получена':p.value+'/'+p.goal+' '+E.CONTRACTS[q.id].unit+(p.ready?' · готово к сдаче':'')),btn('Журнал квестов',openContracts,'quiet'))}else{box.append(create('h3','Выбери поручение'),create('p',Object.keys(E.CONTRACTS).length+' поручений на этаж. Проводник ждёт у костра.'),btn('Открыть квесты',openContracts,'quiet'))}}
function context(){let box=$('context'),o=E.at(s),enemy=E.currentEnemy(s),t=E.stats(s);replace(box);if(s.won){let chapter=s.depth===3;box.append(banner('♛',chapter?'Первая глава завершена!':'Владыка глубин!',(chapter?'Три печати разрушены. Впереди Ледяные чертоги, Кузня падшего солнца и Разлом вечности. Герой сохранит всё снаряжение и развитие.':'Разлом закрыт. Все шесть подземелий покорены.')+' Побеждено '+s.kills+' монстров, собрано '+s.chests+' сундуков.'));if(chapter)box.append(btn('Начать вторую главу',()=>act(()=>E.continueChapter(s)),'primary'));else box.append(btn('Начать новое приключение',()=>{$('confirm-new').textContent='Выбрать героя';$('reset-dialog').showModal()},'primary'));return}
 if(enemy){let intent=E.enemyIntent(enemy),b=create('div','','battle-card'),art=create('canvas','','battle-art');art.setAttribute('aria-label','Портрет: '+enemy.name);portrait(art,enemy,s);b.append(art,create('div',enemy.kind==='boss'?'СТРАЖ ПЕЧАТИ':enemy.elite?'ЭЛИТНЫЙ ВРАГ':'ПРОТИВНИК','eyebrow'),create('h3',enemy.name),create('p','Следующий ход: '+intentText(intent)+' · '+E.stanceOf(s).name,intent.power>1||intent.effect?'intent danger':'intent'));const f=E.tacticalForecast(s,enemy),affinity=E.affinityFor(enemy);
 if(affinity.weak.length)b.append(create('p','Слабость: '+typesText(affinity.weak),'affinity-weak battle-affinity'));
 const statuses=[statusText()?'Ты: '+statusText():'',enemyStatusText()?'Враг: '+enemyStatusText():''].filter(Boolean).join(' | ');
 if(statuses)b.append(create('p',statuses,'condition-summary'));if(E.isD20(s)){let p=E.combatProfile(s,enemy);b.append(create('p','Защита врага '+p.dc+' · твоя броня '+p.armor+' · враг попадёт: '+p.enemyChance+'%','check-info'))}box.append(b,meter('Здоровье врага',enemy.hp,enemy.maxHp,'hp'));let a=create('div','','actions'),c=E.CLASSES[s.classId],cost=E.skillCost(s),sig=E.SIGNATURES[s.classId],sigCost=E.signatureCost(s),recovery=E.guardRecovery(s);
 const actions=[['attack','⚔ Атака','attack',false],['skill','✦ '+c.skill+' · '+cost+' MP','skill',s.mp<cost],['special','✹ '+sig.name+' · '+sigCost+' MP'+(s.level<3?' · ур. 3':s.specialCooldown?' · ещё '+s.specialCooldown+' хода':''),'special',s.level<3||s.specialCooldown>0||s.mp<sigCost],['guard','⬟ Защита · +'+recovery.mp+' MP'+(recovery.hp?' +'+recovery.hp+' HP':''),'',false]];
 for(const [id,it] of Object.entries(E.ITEMS))if(it.type==='consumable'&&(id==='potion'||id==='ether'||E.quantity(s,id)))actions.push([id,it.icon+' '+it.name+' · '+E.quantity(s,id),'',!E.canUse(s,id)]);
 actions.push(['retreat','Отступить','quiet',false]);
 for(let [id,label,cls,disabled] of actions){if(E.isD20(s)&&['attack','skill','special'].includes(id))label+=' · '+E.combatProfile(s,enemy,id).hitChance+'%';let b=btn(label,()=>fightAction(id),cls,disabled);b.dataset.combatAction=id;if(COMBAT_LABELS[id]){b.dataset.desktopKey=COMBAT_LABELS[id];b.title='Клавиша '+COMBAT_LABELS[id]}
 const chance=E.isD20(s)&&['attack','skill','special'].includes(id)?' '+E.combatProfile(s,enemy,id).hitChance+'%':'';
 b.dataset.mobileLabel=id==='attack'?'⚔ Удар'+chance:id==='skill'?'Навык '+cost+' MP'+chance:id==='special'?'Особый '+(s.level<3?'ур.3':s.specialCooldown?'КД '+s.specialCooldown:sigCost+' MP'+chance):id==='guard'?'Защита +'+recovery.mp+' MP':id==='potion'?'Зелье · '+E.quantity(s,id):id==='retreat'?'Отступить':label;
 if(Object.hasOwn(f.schools,id)){const school=f.schools[id];b.title+=(b.title?' · ':'')+schoolText(school)+(id==='special'?' · '+sig.desc+' Перезарядка: 3 боевых хода.':'');
 if(school.multiplier!==100){b.dataset.mobileLabel+=(school.multiplier>100?' +25%':' −20%');b.dataset.affinity=school.multiplier>100?'weak':'resist';b.append(create('span',school.multiplier>100?' +25%':' −20%','attack-affinity'))}}if(E.ITEMS[id]?.type==='consumable')b.title=gearDescription(E.ITEMS[id]);a.append(b)}
 a.append(btn('Тактика · '+E.stanceOf(s).name,openTactics,'quiet',false),btn('Бестиарий',openBestiary,'quiet',false));
 if(E.isD20(s))a.append(btn('Уклонение · 3 MP',()=>fightAction('dodge'),'quiet',s.mp<3),btn('Обманный манёвр · 3 MP',()=>fightAction('feint'),'quiet',s.mp<3||s.d20.focus),btn(s.d20.focus?'Преимущество готово':'Выждать момент · 2d20',()=>fightAction('focus'),'quiet',s.d20.focus));box.append(a);return}
 const secret=E.secretAt(s);if(secret){const type=E.SECRET_TYPES[secret.id],scene=create('div','','secret-choice');scene.append(banner(type.icon,type.name,E.secretLore(s,secret.id)),create('p','Ты можешь выбрать осторожный путь или рискнуть. Каждая тайна раскрывается только один раз. Независимо от исхода, ты запишешь фрагмент рунического испытания.','note'),btn(type.safe+' · малая награда',()=>perform(()=>E.resolveSecret(s,secret.id,'safe'),'secret'),'quiet'),create('p',E.isD20(s)?'Риск: проверка «'+E.ABILITIES[type.ability]+'», сложность '+E.secretDC(s)+'. При неудаче потеряешь часть HP или MP.':'Риск: 65% успеха. При неудаче потеряешь часть HP или MP.','note'),btn(type.risk+' · редкая награда',()=>perform(()=>E.resolveSecret(s,secret.id,'risk'),'secret'),'primary'));box.append(scene);return}
 if(o?.kind==='shrine'){box.append(banner('✚','Святилище жизни','Древняя магия полностью восстановит здоровье и ману. Используется один раз.'),btn('Принять благословение',()=>perform(()=>E.interact(s,'shrine'),'bless'),'primary'));return}
 if(o?.kind==='cache'){box.append(banner('◈','Запечатанный тайник','Внутри награда: осколки печати, большое зелье и золото. Ключ находится у элитного врага.'),btn('Открыть ключом · '+E.quantity(s,'key'),()=>perform(()=>E.interact(s,'cache'),'loot'),'primary',!E.quantity(s,'key')));if(E.isD20(s)){box.append(create('p','Одна попытка без ключа. При неудаче ключ всё ещё откроет тайник. Сложность '+Math.min(19,14+s.depth)+'.','note'));for(let [k,l] of [['str','Взлом силой'],['dex','Отмычка']])box.append(btn(l,()=>perform(()=>E.attemptCache(s,k),'loot'),'quiet',s.d20.cacheTried))}return}

 if(o?.kind==='shop'){
 box.append(banner('⚖','Торговый пост','Купи припасы или продай лишние вещи. Только внутриигровое золото.'));if(E.isD20(s))box.append(btn(s.d20.haggle==='won'?'Скидка 15% действует':s.d20.haggle==='lost'?'Торг не удался':'Договориться · сложность '+(12+Math.floor(s.depth/2)),()=>perform(()=>E.haggle(s),'haggle'),'quiet',s.d20.haggle!=='unused'));
 box.append(gearFilter(shopFilter,id=>{shopFilter=id;context()},'Категория торговца'));
 const list=create('div','','shop-list');
 for(const [id,it] of Object.entries(E.ITEMS)){
  const n=E.quantity(s,id);if(it.noBuy&&!n||!ownClass(it)&&!n||shopFilter!=='all'&&it.type!==shopFilter)continue;
  const gate=E.itemAccess(s,id),r=create('div','','trade-row');
  r.append(itemTitle(id,it.name,'rarity-'+(it.rarity||'common')),create('p',gearDescription(it)+' В сумке: '+n+' · '+rarityNames[it.rarity||'common']));
  if(!gate.ok)r.append(create('small',gate.reason,'gear-lock'));
  const buttons=create('div','','trade-buttons');
  if(!it.noBuy)buttons.append(btn('Купить '+E.buyPrice(s,id)+' ◉',()=>perform(()=>E.buy(s,id),'buy',id),'',!gate.ok||s.gold<E.buyPrice(s,id)||n>=999));
  if(!it.noSell)buttons.append(btn('Продать '+E.sellPrice(id)+' ◉',()=>perform(()=>E.sell(s,id),'sell',id),'quiet',!n||Object.values(s.equip).includes(id)&&n===1||s.gold+E.sellPrice(id)>1000000));
  r.append(buttons);list.append(r)
 }
 if(!list.children.length)list.append(create('p','В этой категории товаров пока нет.','muted gear-empty'));box.append(list);return
 }
 if(o?.kind==='altar'){box.append(banner('✧','Алтарь ремесла','Сочетай материалы или усили надетое снаряжение до +3.'));const trial=create('section','','rune-altar');trial.append(create('h3','Рунический тайник'),create('p',runeSummary(s)),btn('Руническое испытание',openRuneTrial,'primary',false));box.append(trial);let list=create('div','','shop-list');let upgrades=create('div','','forge-panel');upgrades.append(create('h3','Усиление экипировки'));let gear=Object.values(s.equip).filter(Boolean);if(!gear.length)upgrades.append(create('p','Экипируй предмет, чтобы усилить его.','muted'));for(let id of gear){let cost=E.upgradeCost(s,id),el=create('div','','trade-row');el.append(create('strong',E.ITEMS[id].name+' +'+(s.enhancements[id]||0),'rarity-'+(E.ITEMS[id].rarity||'common')));if(cost){el.append(create('p','До +'+cost.rank+': '+cost.gold+' ◉ · '+Object.entries(cost.need).map(([k,n])=>E.ITEMS[k].name+' '+E.quantity(s,k)+'/'+n).join(' · ')));el.append(btn('Усилить',()=>perform(()=>E.upgrade(s,id),'upgrade',id),'primary',s.gold<cost.gold||Object.entries(cost.need).some(([k,n])=>E.quantity(s,k)<n)))}else el.append(create('p','Максимальный уровень +3.'));upgrades.append(el)}list.append(upgrades,create('h3','Рецепты'),gearFilter(craftFilter,id=>{craftFilter=id;context()},'Категория рецептов',gearTypes.filter(([id])=>id!=='material')));
 for(const r of E.RECIPES){const it=E.ITEMS[r.id];if(!ownClass(it)||craftFilter!=='all'&&it.type!==craftFilter)continue;const gate=E.recipeAccess(s,r.id),el=create('div','','trade-row');el.append(itemTitle(r.id,it.name+' ×'+r.count,'rarity-'+(it.rarity||'common')),create('p',gearDescription(it)),create('p',Object.entries(r.need).map(([id,n])=>E.ITEMS[id].name+' '+E.quantity(s,id)+'/'+n).join(' · ')));if(!gate.ok)el.append(create('small',gate.reason,'gear-lock'));el.append(btn('Создать',()=>perform(()=>E.craft(s,r.id),'craft',r.id),'',!gate.ok||E.quantity(s,r.id)+r.count>999||Object.entries(r.need).some(([id,n])=>E.quantity(s,id)<n)));list.append(el)}box.append(list);return}
 if(o?.kind==='exit'){let locked=s.floor.objects.some(o=>o.kind==='boss'&&!o.dead);box.append(banner('▥','Врата глубин',locked?'Печать закрыта. Найди и победи босса.':s.depth===3?'Первая глава готова к завершению. Затем откроется вторая.':s.depth===6?'Последняя печать снята. Заверши вторую главу.':'Путь открыт. На новом этаже восстановятся здоровье и мана.'));if(!locked&&!E.runeTrialStatus(s).record.reward)box.append(create('p','Необязательное испытание ещё не завершено: '+runeSummary(s)+'. После спуска вернуться нельзя.','note'),btn('Проверить руны',openRuneTrial,'quiet'));if(!locked&&!s.storyPath?.[s.depth])box.append(btn('Принять сюжетное решение',openStory,'primary'));box.append(btn(!locked&&!s.storyPath?.[s.depth]?'Путь дальше…':[3,6].includes(s.depth)?'Завершить главу':'Спуститься глубже',leaveThroughExit,'primary',locked));return}
 if(s.x===1&&s.y===1){box.append(banner('♨','Костёр путника','Безопасное место. Здесь можно бесплатно отдохнуть и восстановить силы.'));box.append(btn('Восстановить HP и MP',()=>perform(()=>E.rest(s),'rest'),'primary',s.hp===t.hp&&s.mp===t.mp&&s.stamina===100&&!E.runeTrialStatus(s).locked));if(!E.isD20(s))box.append(btn('Перейти на правила d20',()=>{if(confirm('Изменятся правила боя. Сохранить резервную копию классического похода и перейти на d20?'))act(()=>E.enableD20(s))},'quiet'));return}
 const bossAlive=s.floor.objects.some(o=>o.kind==='boss'&&!o.dead);box.append(banner('✦',bossAlive?'Найди печать':'Печать разрушена',bossAlive?'Исследуй тёмные проходы. Ищи сундуки, торговца и алтарь. Босс охраняет выход.':'Найди лестницу и продолжи путь.'));let counts=s.floor.objects.filter(o=>['enemy','boss'].includes(o.kind)&&!o.dead).length;box.append(create('p','Врагов осталось: '+counts+' · Сундуков: '+s.floor.objects.filter(o=>o.kind==='chest'&&!o.opened).length,'note'))}
function townSummary(){const v=E.townStatus(s),box=$('town-summary');replace(box);box.append(create('span','ГОРОДА И ГИЛЬДИЯ','eyebrow'));const unlocked=Object.keys(E.CITIES).filter(id=>E.cityUnlocked(s,id));box.append(create('h3',unlocked.length+' / '+Object.keys(E.CITIES).length+' городов'));for(const [id,d] of Object.entries(E.CITIES)){if(id==='harbor')continue;const p=E.cityStoryStatus(s,id);box.append(create('p',d.name+' · '+(E.cityUnlocked(s,id)?p.stage+'/'+p.total+' этапов':'откроется на глубине '+d.unlock),'muted'))}if(!v.guild){box.append(create('p','Выбери гильдию в Речной Гавани.'))}else{box.append(create('h3',E.GUILDS[v.guild].name),create('p',v.rank+' · репутация '+v.reputation));if(v.mission){box.append(create('strong',v.mission.title),create('p',v.mission.desc));for(const q of v.progress){const bar=create('progress');bar.max=q.target;bar.value=Math.min(q.value,q.target);bar.setAttribute('aria-label','Прогресс '+q.key);box.append(create('p',Math.min(q.value,q.target)+' / '+q.target,'muted'),bar)}}else box.append(create('p','Все поручения гильдии завершены.'))}box.append(create('h3','Городские летописи'));for(const id of unlocked){const q=E.cityChronicleStatus(s,id);box.append(create('p',E.CITIES[id].name+' · '+q.finished+'/3 · '+q.rank,'muted'))}box.append(btn('Открыть городские истории',openCityJournal,'quiet'));box.append(create('h3','Ремесленные профессии'));for(const [id,d] of Object.entries(E.PROFESSIONS)){const v=E.professionStatus(s,id);box.append(create('p',d.icon+' '+d.name+' · '+v.rankName+' ('+v.rank+'/3)'));if(v.stage)box.append(create('small','Наставник: '+v.stage.mentor,'muted'))}box.append(btn('Выйти во внешний мир',openTown,'quiet',!E.townVisitAllowed(s)))}
function desktopRender(){
 const enabled=desktopLayout()&&!$('game').hidden,combat=enabled&&!!s?.combat&&!town.isOpen();
 document.documentElement.classList.toggle('desktop-game-active',enabled);
 document.documentElement.classList.toggle('desktop-combat-active',combat);
 updateDesktopGuide();
 if(combat&&!desktopBattle){inventoryUI.close({restore:false});document.querySelector('.game-grid').scrollIntoView({block:'start',behavior:'instant'})}
 desktopBattle=combat;
}
function render(){if(!s)return;$('scene').parentElement.dataset.condition=E.activeConditions(s)[0]?.id||'';sound.observe(s);levelUI.refresh(s);$('town-open').textContent=town.isOpen()?'⤶ В подземелье':'⌂ Внешний мир';if(s.combat||s.won)releaseLook();$('town-open').disabled=!town.isOpen()&&!E.townVisitAllowed(s);$('town-open').title=E.townVisitAllowed(s)?'Выйти во внешний мир':'Доступно у костра или открытой лестницы';let f=E.FLOORS[s.depth-1];$('floor-sub').textContent=f.subtitle;$('floor-name').textContent=town.isOpen()?'Внешний мир':f.name;replace($('floor-progress'),...E.FLOORS.map((_,i)=>create('div',i+1<s.depth||s.won&&i+1===s.depth?'✓':String(i+1),'step '+(i+1<s.depth||s.won&&i+1===s.depth?'done':i+1===s.depth?'active':''))));$('map-status').textContent=s.combat?'Бой · движение приостановлено':s.won?'Кампания завершена':'Исследование · туман войны';$('explore').textContent=Math.round(s.floor.seen.length/(s.floor.w*s.floor.h)*100)+'% карты';$('rest').hidden=s.x!==1||s.y!==1||!!s.combat||s.won;document.querySelectorAll('[data-relative],[data-turn]').forEach(b=>b.disabled=!!s.combat||s.won);hero();context();rollPanel();contractSummary();townSummary();$('secrets-open').textContent='Тайны '+Object.keys(s.secrets||{}).length+'/18';$('rune-open').textContent='Руны '+Object.values(s.runeTrials||{}).filter(r=>r.solved).length+'/6';frontControls();const q=E.questProgress(s),t=E.stats(s);$('quest-kills').textContent=Math.min(5,q.kills)+'/5 врагов';$('quest-chests').textContent=Math.min(3,q.chests)+'/3 сундука';$('quest-claim').textContent=q.claimed?'Награда получена':'Забрать награду';$('quest-claim').disabled=q.claimed||q.kills<5||q.chests<3||!!s.combat;$('quick-hp').textContent='♥ '+s.hp+'/'+t.hp;$('quick-mp').textContent='♦ '+s.mp+'/'+t.mp;$('quick-gold').textContent='◉ '+s.gold;$('skills-open').textContent='Навыки'+(s.points?' · '+s.points:'');replace($('journal'),...s.log.slice(0,12).map(x=>create('li',x)));mobileUI?.sync();desktopRender();draw();town.refresh?.();save()}
const canvas=$('map'),scene=$('scene'),interactionFX=createInteractionPlayer(scene);
function frontControls(){const a=E.ahead(s),o=a.object||E.secretAt(s,a.x,a.y),hereSecret=E.secretAt(s),heading=E.HEADINGS[s.heading];$('compass').textContent='Компас · '+heading.name;
 const names={enemy:'Враг',boss:'Страж печати',chest:'Сундук',shop:'Торговый пост',altar:'Алтарь ремесла',exit:'Лестница',shrine:'Святилище жизни',cache:'Запечатанный тайник',trap:'Ловушка'};
 let label=s.combat?'Сражение: '+E.currentEnemy(s)?.name:s.won?'Глава завершена':hereSecret?hereSecret.name:!a.walkable?'Каменная стена':o?(o.name||names[o.kind]):'Свободный проход';
 let hint=s.combat?'Выбери боевое действие.':s.won?'Продолжение доступно в панели приключения.':hereSecret?'Выбери: осторожно исследовать или рискнуть.':!a.walkable?'Повернись или пройди боком.':o?.kind==='trap'?'Выбирай: обезвредить или рискнуть.':o?'Подойди или осмотри.':'Иди вперёд или проверь следующую клетку (R / осторожный шаг).';
 if(!s.combat&&!s.won&&['enemy','boss'].includes(o?.kind)){label+=' · '+temperamentLabel(o);hint=temperament(o)==='calm'?'Не нападает сам. Вход в его клетку начинает бой.':temperament(o)==='territorial'?'Защищает территорию. Можно отступить.':'Преследует при обнаружении. Можно отступить.'}
 const threats=patrolEnabled&&!s.combat&&!s.won?s.floor.objects.filter(e=>!e.dead&&e.patrolAlert>0):[];
 if(threats.length){hint='⚠ '+threats[0].name+' заметил героя'+(threats.length>1?' (и ещё '+(threats.length-1)+')':'')+'! '+hint}
 $('front-label').textContent=label;$('front-hint').textContent=hint;
 const current=E.secretAt(s)||E.at(s),interactKey=controlClassic?'F':'E';$('front-interact').textContent=['secret','shop','altar','cache','shrine','exit'].includes(current?.kind)?'Взаимодействовать · '+interactKey:o?(['enemy','boss'].includes(o.kind)?'Вступить в бой · '+interactKey:o.kind==='trap'?'Рискнуть пройти · '+interactKey:'Подойти / открыть · '+interactKey):'Шаг вперёд · '+interactKey;
 $('front-interact').disabled=!!s.combat||s.won||!a.walkable&&!['secret','shop','altar','cache','shrine','exit'].includes(current?.kind);$('inspect').disabled=!!s.combat||s.won;$('careful-step').disabled=!!s.combat||s.won||!a.walkable;$('disarm').hidden=!o||o.kind!=='trap'||!!s.combat||s.won;$('disarm').disabled=s.mp<4;$('manual-disarm').hidden=!E.isD20(s)||$('disarm').hidden;$('manual-disarm').textContent='Вручную · сложность '+E.trapDC(s);$('meet-guide').hidden=!E.canMeetGuide(s);
}
function rollPanel(){const panel=$('roll-panel'),root=$('roll-results');panel.hidden=!E.isD20(s);replace(root);if(!E.isD20(s))return;for(let r of s.d20.rolls){let row=create('div','','roll-row '+(r.success?'success':'failure'));let dice=create('div','','dice');for(let n of r.dice)dice.append(span(String(n),'die'+(n===r.natural?' selected':'')));row.append(dice,create('div',r.label+' · '+(r.bonus>=0?'+':'')+r.bonus+' → '+r.total+' / '+r.dc),create('strong',r.critical?'Крит!':r.success?'Успех':'Неудача'));root.append(row)}if(!s.d20.rolls.length)root.append(create('p','Кубик покажет результат следующей проверки.','muted'))}
function drawMapOnly(){if(!s||town.isOpen()||!$('map-details').open)return;let mobile=innerWidth<700,cols=overview?s.floor.w:mobile?11:15,rows=overview?s.floor.h:mobile?9:11;offsetX=E.clamp(s.x-Math.floor(cols/2),0,s.floor.w-cols);offsetY=E.clamp(s.y-Math.floor(rows/2),0,s.floor.h-rows);$('map-mode').textContent=overview?'Приблизить':'Вся карта';$('map-mode').setAttribute('aria-pressed',String(overview));drawMap(canvas,s,offsetX,offsetY,cols,rows)}
function draw(){if(!s||town.isOpen())return;if(isFree()){if(!freePose||Math.floor(freePose.x)!==s.x||Math.floor(freePose.y)!==s.y)freePose=centered(s);renderView(scene,s,fxPose({...freePose,moving:navFrame!==null}));drawMapOnly();return}if(frame!==null)cancelAnimationFrame(frame);frame=null;const hero=s;function paint(now){if(!s||s!==hero){cancelCamera();return}if(!transition){renderView(scene,s,fxPose(cameraPose(s)));return}let t=(now-transition.start)/170;if(t>=1){transition=null;renderView(scene,s,fxPose(cameraPose(s)));return}renderView(scene,s,fxPose({...interpolateCamera(transition.from,transition.to,t),moving:true}));frame=requestAnimationFrame(paint)}paint(performance.now());drawMapOnly()}
$('sound-toggle').addEventListener('click',async()=>{if(sound.enabled){sound.disable();$('sound-toggle').textContent='Звук: выкл.';$('sound-toggle').setAttribute('aria-pressed','false')}else{const ok=await sound.enable();$('sound-toggle').textContent=ok?'Звук: вкл.':'Звук недоступен';$('sound-toggle').setAttribute('aria-pressed',String(ok));if(ok)sound.pickup();refreshSound()}});
for(const [id,setter] of [['sound-volume','setVolume'],['sound-effects','setEffects'],['sound-environment','setEnvironment']]){
 const input=$(id),key='seal-depths-'+id;
 try{const saved=localStorage.getItem(key);if(saved!==null&&Number.isFinite(Number(saved)))input.value=String(Number(saved))}catch{}
 const update=()=>{sound[setter](Number(input.value)/100);try{localStorage.setItem(key,input.value)}catch{}};
 update();input.addEventListener('input',update);
}
function refreshSound(){const current=town.isOpen()?town.audioState():null;const scene=!!s&&!document.hidden&&!$('game').hidden&&!document.querySelector('dialog[open]')?soundScene(s,current):null;sound.ambient(scene,current?.fountain||0)}
document.addEventListener('visibilitychange',()=>{sound.setHidden(document.hidden);if(document.hidden){clearPatrolVisuals();if(combatAnim)finishBattle(false);if(s)save()}else refreshSound()});
setInterval(()=>{const now=performance.now(),dt=Math.min(.5,(now-lastIdle)/1000);lastIdle=now;const active=!!s&&!document.hidden&&!$('game').hidden&&!town.isOpen()&&!document.querySelector('dialog[open]');refreshSound();if(active&&navFrame===null&&pace.stamina<100){pace=restPace(pace,dt);syncStamina();if(s.stamina===100||Math.floor(now/1500)!==Math.floor((now-dt*1000)/1500))save()}},250);
Promise.all([loadMaterials(),loadDungeonAssets()]).then(count=>{if(count.some(Boolean)){invalidateMaterials();if(s){hero();context();mobileUI?.sync();desktopRender();draw()}}});
function atmosphereLabel(){$('fx-toggle').textContent='Атмосфера: '+(atmosphere&&!reduced.matches?'вкл.':'выкл.');$('fx-toggle').setAttribute('aria-pressed',String(atmosphere&&!reduced.matches))}
$('fx-toggle').addEventListener('click',()=>{atmosphere=!atmosphere;try{localStorage.setItem('seal-depths-atmosphere',atmosphere?'on':'off')}catch{}atmosphereLabel();if(s)draw()});
reduced.addEventListener?.('change',()=>{atmosphereLabel();if(reduced.matches&&combatAnim)finishBattle(false);if(s)draw()});atmosphereLabel();
// Idle effects are capped to three frames/s, off-screen or in dialogs paused.
setInterval(()=>{if(!s||!atmosphere||reduced.matches||document.hidden||$('game').hidden||town.isOpen()||document.querySelector('dialog[open]')||navFrame!==null||frame!==null||transition||combatAnim||patrolFrame!==null)return;const rect=scene.getBoundingClientRect();if(rect.bottom<0||rect.top>innerHeight)return;const p=isFree()&&freePose?freePose:cameraPose(s);renderView(scene,s,fxPose({...p,moving:false}))},330);
$('patrol-toggle').addEventListener('click',()=>{patrolEnabled=!patrolEnabled;try{localStorage.setItem('seal-depths-patrols',patrolEnabled?'on':'off')}catch{}patrolLabel();if(!patrolEnabled)clearPatrolVisuals();if(s){frontControls();draw()}});patrolLabel();setInterval(tickPatrol,PATROL_INTERVAL);
mobileUI=initMobilePlay({
 state:()=>{const t=s?E.stats(s):null;return {active:!!s&&!$('game').hidden,town:town.isOpen(),combat:!!s?.combat,animating:!!combatAnim,won:!!s?.won,hp:s?.hp,maxHp:t?.hp,mp:s?.mp,maxMp:t?.mp}},
 setScheme:mobileSetMode,restoreMode:mobileRestoreMode,vector:mobileVector,run:mobileRun,
 onPause:()=>{stopWalk();releaseLook();town.stop?.()},
 onCombat:()=>{inventoryUI.close({restore:false});stopWalk();releaseLook()},
 drawMap:drawMapOnly
});
choose();
