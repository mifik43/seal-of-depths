import {combineMovement} from './mobile-play.mjs';
import {desktopLayout,adjustedLook,editableTarget,requestLookLock,DEFAULT_DESKTOP_PREFS} from './desktop-controls.mjs';
import * as E from './engine.mjs';
import {appendChroniclePanel} from './city-chronicle-ui.mjs';
import {appendProfessionPanels} from './profession-ui.mjs';
import {advanceCamera,cameraLook,normalizeAngle} from './navigation.mjs';
import {createInteractionPlayer,interactionSnapshot,interactionOutcome} from './interaction-effects.mjs';
import {townWorld,townSpawn,nearestNPC,nearNPC,townPath,renderTown,drawTownMap,fountainProximity,townCanOccupy} from './town-world.mjs';
import {isOutland,OUTLAND_ZONES} from './overworld.mjs';
import {loadTownAssets} from './town-assets.mjs';
import {loadTownArchitecture,loadOutlandAssets} from './town-architecture.mjs';

export function initTown(getHero,onChange,onFx=()=>{},desktop={},onStep=()=>{}){
 const $=id=>document.getElementById(id),dialog=$('town-dialog'),canvas=$('town-scene'),map=$('town-map'),panel=$('town-npc'),keys=new Map(),fx=createInteractionPlayer(canvas);
 loadTownArchitecture();loadOutlandAssets();
 let city='harbor',pose=townSpawn(),frame=null,last=0,route=[],target=null,current=null,drag=null,pendingCity=null;
 const node=(tag,text='',cls='')=>{let e=document.createElement(tag);if(text)e.textContent=text;if(cls)e.className=cls;return e};
 const button=(label,fn,disabled=false,cls='quiet')=>{let b=node('button',label,cls);b.type='button';b.disabled=disabled;b.addEventListener('click',fn);return b};
 const money=()=>getHero()?.gold??0;
 function status(){let s=getHero(),v=E.townStatus(s);$('town-gold').textContent='◉ '+s.gold+' золота';$('town-rank').textContent=v.guild?E.GUILDS[v.guild].name+' · '+v.rank+' · репутация '+v.reputation:'Вольный путешественник';const local=E.cityChronicleStatus(s,city);if(local?.unlocked)$('town-rank').textContent+=' · '+local.rank+' ('+local.rep+'/6)';}
 function world(){return townWorld(city)}
 const moveCamera=(pose,forward,strafe,dt,opts)=>advanceCamera(world().tiles,pose,forward,strafe,dt,{...opts,occupy:(_tiles,x,y)=>townCanOccupy(city,x,y)});
 const gate=n=>n&&(n.id==='gate'||n.service==='gate'||n.kind==='portal');
 const resource=n=>n&&['herb','ore'].includes(n.kind);
 const active=()=>!dialog.hidden;
 const dungeonGrid=document.querySelector('.game-grid');
 const inventoryFocus=()=>!$('inventory-workbench').hidden||!!document.activeElement?.closest('#inventory-workbench');
 const prefs=()=>desktop.prefs?.()||DEFAULT_DESKTOP_PREFS;let lockFailed=false,wasLocked=false;
 let stepDistance=0;
 const surface=()=>world().terrain==='roads'?(world().roadSet.has(Math.floor(pose.x)+','+Math.floor(pose.y))?'gravel':'grass'):city==='glade'?'grass':world().terrain==='mine'?'stone':'stone';
 function moved(before,running=false){stepDistance+=Math.hypot(pose.x-before.x,pose.y-before.y);if(stepDistance>=(running?.8:.63)){stepDistance=0;onStep(running,surface())}}
 let mobileStick={forward:0,strafe:0},mobileScheme=null;const hasMobileStick=()=>Math.hypot(mobileStick.forward,mobileStick.strafe)>.001;
 const actionLabel=n=>gate(n)?(isOutland(city)?n.target==='roads'?'На дорогу':E.CITIES[n.target]?'Войти в город':'Войти в пещеру':'Выйти на дорогу'):resource(n)?n.item==='herb'?'Собрать траву':'Добыть руду':'Диалог: '+n.name.split(',')[0];
 function draw(moving=false){const depleted=world().npcs.filter(n=>resource(n)&&E.worldResourceStatus(getHero(),n.id)?.used).map(n=>n.id);renderTown(canvas,pose,{moving,city,depleted});drawTownMap(map,pose,city);const n=nearestNPC(pose,city);$('town-location').textContent=n?n.name+' · '+n.role:'Местность · '+world().name;$('town-interact').disabled=!n;$('town-interact').textContent=n?'E · '+actionLabel(n):'Подойди к месту';if(current&&!nearNPC(pose,current)){current=null;panel.replaceChildren(node('h3',world().name),node('p','Подойди к месту или выбери маршрут.'))}}
 function stop(){keys.clear();mobileStick={forward:0,strafe:0};route=[];target=null;last=0;if(frame!==null)cancelAnimationFrame(frame);frame=null;}
 function redraw(){draw(false);status()}
 function talk(n=nearestNPC(pose,city)){if(!n||!nearNPC(pose,n)||!active()||inventoryFocus())return;drag=null;if(document.pointerLockElement===canvas)document.exitPointerLock?.();if(gate(n)){stop();if(!E.moveWorldPortal(getHero(),n.id,pose)){const target=E.CITIES[n.target];panel.replaceChildren(node('h3',n.name),node('p',target?'Вход откроется после достижения глубины '+target.unlock+'.':'Переход сейчас недоступен.'));pendingCity=null;return}const state=E.worldState(getHero());enterZone(state.zone,state.entry);if(pendingCity){if(pendingCity===city)pendingCity=null;else routeToCity(pendingCity)}return}stop();current=n;showNode(n);document.dispatchEvent(new Event('seal-town-details'))}
 function showNode(n){if(!resource(n)){showNPC(n);return}const s=getHero(),v=E.worldResourceStatus(s,n.id);panel.replaceChildren(node('div',n.role,'eyebrow'),node('h2',n.name),node('p',n.line),node('p',v.used?'Этот участок уже собран. Возобновится после перехода на следующую глубину.':'Можно собрать '+E.ITEMS[n.item].name+' ×'+n.count+'; один сбор на каждую достигнутую глубину.','muted'),button(v.used?'Участок исчерпан':n.item==='herb'?'Собрать':'Добыть',()=>change(s=>E.gatherWorldResource(s,n.id,pose),'quest',n.item),!v.ready,'primary'));if(v.full)panel.append(node('p','Рюкзак заполнен.','note'))}
 function change(fn,kind='guild',item=null){if(!current||!world().npcs.includes(current)||!nearNPC(pose,current)||!active()||!E.townVisitAllowed(getHero()))return;const s=getHero(),before=interactionSnapshot(s);if(fn(s)){onChange();status();cityPicker();showNode(current);draw();fx.play(interactionOutcome(kind,item,before,s));onFx(kind);$('town-message').textContent='✓ Действие выполнено.'}else{$('town-message').textContent='Недостаточно ресурсов или действие недоступно.'}}
 const progressLabel={kills:'Победы',chests:'Сундуки и тайники',depth:'Глубина',ore:'Железная руда',essence:'Эссенция тени',sunsteel:'Солнечная сталь',herb:'Лунная трава',secrets:'Разрешённые тайны',atlas:'Записи Атласа'};
 function guildPanel(s,n){const entry=Object.entries(E.GUILDS).find(([,g])=>g.npc===n.id);if(!entry)return;const [id,g]=entry,v=E.townStatus(s),box=node('section','','town-service');box.append(node('h3',g.icon+' '+g.name),node('p',g.motto));if(!v.guild){box.append(node('p','Выбирается одна гильдия на героя. У каждой три собственных поручения и ранги.','muted'),button('Вступить в гильдию',()=>change(s=>E.joinGuild(s,id)),false,'primary'))}
 else if(v.guild!==id){box.append(node('p','Ты уже дал слово другой гильдии. Мы уважим твой выбор.','muted'))}
 else {box.append(node('strong','Ранг: '+v.rank+' · '+v.reputation+' репутации'));if(v.mission){const m=v.mission;box.append(node('h4',m.title),node('p',m.desc));for(const q of v.progress){const wrap=node('div','','town-progress'),pr=node('progress');pr.max=q.target;pr.value=Math.min(q.value,q.target);wrap.append(node('span',progressLabel[q.key]+': '+Math.min(q.value,q.target)+' / '+q.target),pr);box.append(wrap)}box.append(node('p','Награда: '+m.gold+' золота, '+m.xp+' опыта, '+E.ITEMS[m.item].name+' ×'+m.count+'.'),button('Сдать поручение',()=>change(E.claimTownMission,'quest'),!v.ready,'primary'))}else box.append(node('p','Все три поручения завершены. Твоё имя известно всей Гавани.'))}
 panel.append(box);}
 function regionPanel(s,n){if(city==='harbor')return;const status=E.cityStoryStatus(s,city),definition=E.CITIES[city];if(!definition.missions.some(m=>m.npc===n.id))return;const box=node('section','','town-service city-story');box.append(node('h3','История города · '+status.stage+'/'+status.total));
 if(status.last&&status.last.npc===n.id)box.append(node('p',status.last.reply,'muted'));
 const m=status.mission;
 if(!m){box.append(node('strong','История завершена'),node('p','Ты помог городу. Все награды уже получены.'))}
 else if(m.npc!==n.id){const target=world().npcs.find(o=>o.id===m.npc);box.append(node('p','Следующий этап поручения у: '+target.name),button('Пройти к '+target.name.split(',')[0],()=>go(target)))}
 else{box.append(node('h4',m.title),node('p',m.desc));for(const q of status.progress){const wrap=node('div','','town-progress'),pr=node('progress');pr.max=q.target;pr.value=Math.min(q.value,q.target);pr.setAttribute('aria-label',progressLabel[q.key]);wrap.append(node('span',progressLabel[q.key]+': '+Math.min(q.value,q.target)+' / '+q.target),pr);box.append(wrap)}
 box.append(node('p','Награда: '+m.gold+' золота · '+m.xp+' опыта · '+E.ITEMS[m.item].name+' ×'+m.count),button('Завершить этап',()=>change(s=>E.claimCityStory(s,city,n.id),'quest'),!status.ready,'primary'))}
 panel.append(box)}
 function shop(s){const box=node('section','','town-service');const benefit=E.localTownBenefits(s);box.append(node('h3','Товары'),node('p','Общая скидка '+Math.round(benefit.discount*100)+'% · гильдия '+Math.round(benefit.guild*100)+'% · доверие города '+Math.round(benefit.local*100)+'%.','muted'));if(!benefit.local)box.append(node('small','Городские истории открывают местную скидку 5–10%.','muted'));for(const id of E.townStock(s)){const it=E.ITEMS[id],price=E.townPrice(s,id),row=node('div','','town-stock');row.append(node('span',it.icon+' '+it.name),button('Купить · '+price+' ◉',()=>change(s=>E.townBuy(s,id),'buy',id),s.gold<price||E.quantity(s,id)>=999));box.append(row)}
 box.append(node('h3','Продать'));for(const [id,count] of Object.entries(s.inventory)){const it=E.ITEMS[id];if(it.noSell)continue;const row=node('div','','town-stock'),price=E.sellPrice(id);row.append(node('span',it.name+' ×'+count),button('Продать · '+price+' ◉',()=>change(s=>E.townSell(s,id),'sell',id),Object.values(s.equip).includes(id)&&count===1));box.append(row)}panel.append(box)}
 function smith(s){const box=node('section','','town-service');box.append(node('h3','Мастерская'));for(const r of E.RECIPES){if(s.depth<4&&['aurora','frostguard','elixir'].includes(r.id))continue;const row=node('div','','town-stock'),access=E.recipeAccess(s,r.id),ready=access.ok&&Object.entries(r.need).every(([id,n])=>E.quantity(s,id)>=n);const desc=Object.entries(r.need).map(([id,n])=>E.ITEMS[id].name+' '+E.quantity(s,id)+'/'+n).join(' · ');const text=node('div');text.append(node('strong',E.ITEMS[r.id].name+' ×'+r.count),node('small',desc+(access.ok?'':' · '+access.reason),'muted'));row.append(text,button('Создать',()=>change(s=>E.townCraft(s,r.id),'craft',r.id),!ready));box.append(row)}panel.append(box)}
 function showNPC(n){const s=getHero();panel.replaceChildren(node('div',n.role,'eyebrow'),node('h2',n.name),node('p','«'+n.line+'»','town-speech'));$('town-message').textContent='';appendChroniclePanel(s,city,n,panel,{node,button,change,go,npcs:world().npcs});guildPanel(s,n);regionPanel(s,n);appendProfessionPanels(s,city,n,panel,{node,button,change});if(n.id==='merchant'||n.service==='merchant')shop(s);if(n.id==='smith'||n.service==='smith')smith(s);if(n.id==='inn'||n.service==='inn'){const t=E.stats(s),price=E.localTownBenefits(s).rest,box=node('section','','town-service');box.append(node('h3','Отдых и слухи'),node('p',city==='iron'?'Дозорные слышали гул из ледяных глубин.':city==='glade'?'Сказители собирают истории древних символов.':s.depth<3?'Говорят, Костяной король когда-то защищал этот город. Теперь его дозор не знает покоя.':'Караванщики слышали о северных воротах, за которыми горит ледяное пламя.'),button('Отдохнуть · '+price+' ◉',()=>change(E.townRest,'rest'),s.gold<price||s.hp===t.hp&&s.mp===t.mp));panel.append(box)}}
 function ensureFrame(){if(frame===null){last=performance.now();frame=requestAnimationFrame(tick)}}
 function tick(now){frame=null;if(!active()||inventoryFocus()||document.querySelector('dialog[open]')){stop();return}const dt=Math.min(.065,Math.max(.001,(now-last)/1000));last=now;
  let moving=false;const before=pose;
  if(route.length){let point=route[0],distance=Math.hypot(point.x-pose.x,point.y-pose.y);if(distance<.08){pose={...pose,x:point.x,y:point.y};route.shift();if(!route.length){let n=target;target=null;if(n)pose.angle=Math.atan2(n.y+.5-pose.y,n.x+.5-pose.x);draw();if(n)talk(n);return}}else{pose.angle=Math.atan2(point.y-pose.y,point.x-pose.x);const result=moveCamera(pose,1,0,Math.min(dt,distance/3.5),{speed:3.5});pose=result.pose;moving=true}}
  else if(keys.size||hasMobileStick()){const v=[...keys.values()],motion=combineMovement(Number(v.includes(0))-Number(v.includes(2)),Number(v.includes(1))-Number(v.includes(3)),mobileStick),f=motion.forward,r=motion.strafe,turn=Number(v.includes(5))-Number(v.includes(4));pose.angle=normalizeAngle(pose.angle+turn*dt*1.9);pose=moveCamera(pose,f,r,dt,{speed:v.includes(6)?4:2.7}).pose;moving=!!(f||r||turn)}
  moved(before,[...keys.values()].includes(6));draw(moving);if(route.length||hasMobileStick()||[...keys.values()].some(d=>d!==6))frame=requestAnimationFrame(tick);else last=0;
 }
 function go(n){fx.stop();stop();current=null;if(nearNPC(pose,n)){pose.angle=Math.atan2(n.y+.5-pose.y,n.x+.5-pose.x);draw();talk(n);return}route=townPath(pose,n,city);if(route.length>1)route.pop();target=n;if(!route.length){$('town-message').textContent='Маршрут недоступен.';return}panel.replaceChildren(node('h3','По дороге к '+n.name.split(',')[0]),node('p','Можно остановиться клавишами движения.'));ensureFrame()}
 function press(token,dir){fx.stop();pendingCity=null;route=[];target=null;keys.set(token,dir);if(dir!==6)ensureFrame()}
 function release(token){keys.delete(token);if(!keys.size&&!hasMobileStick()&&!route.length){if(frame!==null)cancelAnimationFrame(frame);frame=null;draw()}}
 function mobileVector(forward,strafe){
  if(Math.hypot(forward,strafe)<=.001||!active()||inventoryFocus()||document.querySelector('dialog[open]')){
   mobileStick={forward:0,strafe:0};if(!keys.size&&!route.length&&frame!==null){cancelAnimationFrame(frame);frame=null;draw()}return
  }
  fx.stop();pendingCity=null;route=[];target=null;mobileStick={forward,strafe};ensureFrame()
 }
 function mobileRun(enabled){if(enabled&&active())press('mobile-town-run',6);else release('mobile-town-run')}
 function setMobileScheme(value){if(mobileScheme!==value){mobileScheme=value;pause()}}
 function stepOnce(dir){if(!active()||inventoryFocus()||document.querySelector('dialog[open]'))return;pause();const before=pose;
  if(dir>=4)pose.angle=normalizeAngle(pose.angle+(dir===4?-1:1)*Math.PI/2);
  else{const f=Number(dir===0)-Number(dir===2),r=Number(dir===1)-Number(dir===3);for(let i=0;i<(desktopLayout()&&prefs().mode==='steps'?5:3);i++)pose=moveCamera(pose,f,r,.065,{speed:3}).pose}
  moved(before);draw()
 }
 function cityPicker(){const s=getHero(),box=$('town-city-picker');box.replaceChildren();for(const [id,d] of Object.entries(E.CITIES)){const unlocked=E.cityUnlocked(s,id),progress=E.cityStoryStatus(s,id),el=node('div','','city-choice');const b=button(d.name,()=>{pendingCity=id;routeToCity(id)},!unlocked||id===city,id===city?'primary':'quiet');b.setAttribute('aria-current',id===city?'location':'false');const chronicle=E.cityChronicleStatus(s,id);el.append(b,node('small',unlocked?(progress?'История '+progress.stage+'/'+progress.total:d.subtitle):'Откроется с глубины '+d.unlock,'muted'));if(unlocked)el.append(node('small','Летопись '+chronicle.finished+'/3 · доверие '+chronicle.rep+'/6','muted'));box.append(el)}}
 function routeToCity(id){if(!E.cityUnlocked(getHero(),id)||city===id){pendingCity=null;return}let n=city==='roads'?world().npcs.find(o=>o.kind==='portal'&&o.target===id):world().npcs.find(gate);if(n)go(n);else pendingCity=null}
 function enterZone(id,entry){fx.stop();stop();city=id;pose=townSpawn(city,entry);stepDistance=0;current=null;const def=E.CITIES[city],description=def?.desc||(city==='roads'?'По дорогам можно пройти между городами. Собирай лунную траву и заглядывай в рудники.':'Исследуй пещеру и добудь железную руду. Участки восстанавливаются после следующей глубины.');panel.replaceChildren(node('h3',world().name),node('p',description+' Выбери маршрут или исследуй местность самостоятельно.'));$('town-message').textContent='';$('town-title').textContent=world().name;$('town-subtitle').textContent=(def?.subtitle||(city==='roads'?'ОТКРЫТЫЙ МИР':'ПЕЩЕРА'))+' · БЕЗОПАСНАЯ ЗОНА';dialog.setAttribute('aria-label',world().name);$('town-destinations').replaceChildren(...world().npcs.map(n=>button(n.icon+' '+(isOutland(city)?n.name:n.role),()=>{pendingCity=null;go(n)})));cityPicker();redraw();onChange();const requested=city;Promise.all([loadTownAssets(city),loadTownArchitecture(),loadOutlandAssets()]).then(()=>{if(active()&&requested===city&&frame===null)draw()});canvas.focus({preventScroll:true});return true}
 function open(){if(!E.townVisitAllowed(getHero()))return false;const s=getHero(),state=E.worldState(s);pendingCity=null;dialog.hidden=false;dungeonGrid.hidden=true;window.scrollTo(0,0);return enterZone(state.zone,state.entry)}
 function close(notify=true){if(!active())return;pendingCity=null;fx.stop();stop();drag=null;if(document.pointerLockElement===canvas)document.exitPointerLock?.();dialog.hidden=true;dungeonGrid.hidden=false;if(notify){onChange();$('town-open').focus({preventScroll:true})}}
 $('town-return').addEventListener('click',close);$('town-interact').addEventListener('click',()=>talk());
 function desktopGuide(){
  const locked=document.pointerLockElement===canvas;
  $('town-desktop-capture').textContent=locked?'Esc — курсор':prefs().mode==='fps'&&!lockFailed?'Играть мышью':'Обзор мышью';
  $('town-desktop-guide-text').textContent=locked?'WASD · E разговор · Esc курсор':prefs().mode==='steps'?'WASD шаг · ← → поворот · E разговор':prefs().mode==='drag'||lockFailed?'WASD · держи левую кнопку для обзора · E':'Клик по сцене · WASD · E · Esc';
 }
 async function capture(){
  if(!active()||inventoryFocus()||document.querySelector('dialog[open]'))return;
  if(document.pointerLockElement===canvas){pause();return}
  canvas.focus({preventScroll:true});
  if(prefs().mode!=='fps'||lockFailed){$('town-message').textContent='Удерживай левую кнопку по сцене для обзора, или используй стрелки.';return}
  await requestLookLock(canvas,()=>{lockFailed=true;desktopGuide();$('town-message').textContent='Захват мыши недоступен. Удерживай левую кнопку по сцене.'})
 }
 $('town-lock').addEventListener('click',capture);$('town-desktop-capture').addEventListener('click',capture);
 document.addEventListener('pointerlockchange',()=>{const locked=document.pointerLockElement===canvas;if(wasLocked&&!locked){stop();drag=null;if(active())draw()}wasLocked=locked;$('town-lock').textContent=locked?'Освободить мышь · Esc':'Захват мыши';canvas.classList.toggle('desktop-locked',locked);desktopGuide()});
 document.addEventListener('pointerlockerror',()=>{if(active()&&desktopLayout()){lockFailed=true;desktopGuide();$('town-message').textContent='Захват мыши недоступен. Обзор перетаскиванием доступен.'}});
 function look(dx,dy,desktopMouse=false){if(!active()||inventoryFocus()||document.querySelector('dialog[open]'))return;if(desktopMouse){const v=adjustedLook(dx,dy,prefs());dx=v.dx;dy=v.dy}pose=cameraLook(pose,dx,dy);if(frame===null)draw()}
 canvas.addEventListener('pointerdown',e=>{if(e.button!==0||!active()||inventoryFocus()||document.pointerLockElement===canvas)return;canvas.focus({preventScroll:true});if(e.pointerType==='mouse'&&desktopLayout()&&prefs().mode==='fps'&&!lockFailed){e.preventDefault();capture();return}drag={id:e.pointerId,x:e.clientX,y:e.clientY,desktop:e.pointerType==='mouse'&&desktopLayout()};try{canvas.setPointerCapture?.(e.pointerId)}catch{}});
 canvas.addEventListener('pointermove',e=>{if(drag?.id===e.pointerId){look(e.clientX-drag.x,e.clientY-drag.y,drag.desktop);drag.x=e.clientX;drag.y=e.clientY}});
 for(const event of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(event,()=>drag=null);
 document.addEventListener('mousemove',e=>{if(document.pointerLockElement===canvas)look(e.movementX,e.movementY,true)});

 for(const b of dialog.querySelectorAll('[data-town-dir]')){const dir=Number(b.dataset.townDir);b.addEventListener('pointerdown',e=>{if(e.button!==0)return;e.preventDefault();b.setPointerCapture?.(e.pointerId);if(mobileScheme==='steps'||desktopLayout()&&prefs().mode==='steps'){stepOnce(dir);return}press('p'+e.pointerId,dir)});for(const ev of ['pointerup','pointercancel','lostpointercapture'])b.addEventListener(ev,e=>release('p'+e.pointerId));b.addEventListener('click',e=>{if(e.detail!==0)return;pendingCity=null;const before=pose,v=dir===0?1:dir===2?-1:0,r=dir===1?1:dir===3?-1:0;if(dir>=4)pose.angle+=dir===4?-.5:.5;else pose=moveCamera(pose,v,r,.065,{speed:4}).pose;moved(before);draw()})}
 const km={KeyW:0,KeyD:1,KeyS:2,KeyA:3,ArrowUp:0,ArrowDown:2,ArrowLeft:4,ArrowRight:5,ShiftLeft:6,ShiftRight:6};
 document.addEventListener('keydown',e=>{if(!active()||inventoryFocus()||document.querySelector('dialog[open]')||editableTarget(document.activeElement)||e.ctrlKey||e.altKey||e.metaKey)return;if(Object.hasOwn(km,e.code)){e.preventDefault();if(!e.repeat){if(desktopLayout()&&prefs().mode==='steps'){if(km[e.code]!==6)stepOnce(km[e.code])}else press(e.code,km[e.code])}return}if((e.code==='KeyE'||e.code==='KeyF')&&!e.repeat){e.preventDefault();talk()}else if(e.code==='KeyM'&&desktopLayout()&&!e.repeat){e.preventDefault();pause();map.scrollIntoView({block:'nearest'});map.focus?.({preventScroll:true})}});
 document.addEventListener('keyup',e=>{if(active()&&Object.hasOwn(km,e.code))release(e.code)});window.addEventListener('blur',()=>{if(active()){pause();draw()}});document.addEventListener('visibilitychange',()=>{if(document.hidden&&active())pause()});
 
 
 function pause(){pendingCity=null;stop();drag=null;if(document.pointerLockElement===canvas)document.exitPointerLock?.()}
 document.addEventListener('focusin',e=>{if(active()&&(e.target?.closest?.('#inventory-workbench')||e.target?.closest?.('dialog')))pause()});
 return {open,close,isOpen:active,audioState:()=>({zone:city,fountain:fountainProximity(pose,city)}),stop:pause,mobileVector,mobileRun,setMobileScheme,desktopPrefsChanged:()=>{lockFailed=false;pause();desktopGuide()},refresh:()=>{if(active()){desktopGuide();status();if(frame===null)draw()}}};
}
