/** Compact mobile presentation of the existing game DOM. No rewards, combat
 * or movement rules live here; the existing authoritative handlers are reused.
 */
export const MOBILE_SCHEMES=Object.freeze(['joystick','buttons','steps']);
export const isMobileScheme=value=>MOBILE_SCHEMES.includes(value);
const clamp=(n,min,max)=>Math.max(min,Math.min(max,n));
export function joystickVector(dx,dy,radius,deadZone=.13){
 if(![dx,dy,radius].every(Number.isFinite)||radius<=0)return {forward:0,strafe:0,x:0,y:0};
 const x=dx/radius,y=dy/radius,d=Math.hypot(x,y);
 if(d<=deadZone||d===0)return {forward:0,strafe:0,x:0,y:0};
 const magnitude=clamp((d-deadZone)/(1-deadZone),0,1),bounded=Math.min(1,d);
 return {forward:-y/d*magnitude,strafe:x/d*magnitude,x:x/d*bounded,y:y/d*bounded};
}
export function combineMovement(forward,strafe,stick){
 const f=clamp(forward+(stick?.forward||0),-1,1),r=clamp(strafe+(stick?.strafe||0),-1,1),d=Math.hypot(f,r)||1;
 return {forward:f/Math.max(1,d),strafe:r/Math.max(1,d)};
}
const PRIMARY=new Set(['attack','skill','special','guard','potion','retreat']);
export function primaryCombatAction(id){return PRIMARY.has(id)}
export function mobilePhase({combat=false,animating=false,won=false,town=false}={}){
 return town?'town':combat?'battle':animating?'transition':won?'won':'walk';
}
const $=id=>document.getElementById(id);
const query=s=>document.querySelector(s);
const prefKey='seal-depths-mobile-scheme';
const layoutQuery='(max-width:760px), (max-width:1100px) and (max-height:550px)';
export const mobileLayoutQuery=layoutQuery;
const node=(tag,text='',cls='')=>{const el=document.createElement(tag);el.className=cls;el.textContent=text;return el};
function readScheme(){try{const v=localStorage.getItem(prefKey);if(isMobileScheme(v))return v}catch{}return 'joystick'}

export function initMobilePlay({state,setScheme,restoreMode,vector,run,onPause,onCombat,drawMap}){
 const media=matchMedia(layoutQuery),root=$('mobile-play'),stage=$('mobile-stage'),dock=$('mobile-dock'),battle=$('mobile-battle'),walking=$('mobile-walking'),
   sheet=$('mobile-sheet'),sheetContent=$('mobile-sheet-content'),schemeInput=$('mobile-scheme'),stick=$('mobile-joystick'),knob=$('mobile-knob'),runButton=$('mobile-run');
 const dScene=query('.map-panel>.scene-wrap'),tScene=query('.town-view>.town-scene-wrap'),
   dDirections=query('.first-dpad'),dActions=query('.scene-actions'),tDirections=query('.town-movement'),tActions=query('.town-toolbar'),
   context=$('context'),inventory=$('inventory-open'),quick=query('.quick-strip'),mapDetails=$('map-details'),townNav=query('.town-nav'),townCities=$('town-city-picker'),townNpc=$('town-npc');
 const anchors=new Map(),movedSheet=new Set(),game=$('game'),levelSlot=$('mobile-level-slot');
 let scheme=readScheme(),active=false,phase='walk',sheetKind=null,returnFocus=null,stickPointer=null,runPointer=null,runKeyboard=false,menuBattle=null;
 schemeInput.value=scheme;
 function move(el,destination){
   if(!el||!destination||el.parentNode===destination)return;
   if(!anchors.has(el)){const marker=document.createComment('mobile-position');el.before(marker);anchors.set(el,marker)}
   destination.append(el);
 }
 function restore(el){const marker=anchors.get(el);if(marker&&el.parentNode!==marker.parentNode||marker&&el.previousSibling!==marker)marker.after(el)}
 function sheetMove(el){if(!el)return;move(el,sheetContent);movedSheet.add(el)}
 function cleanupSheet(){for(const el of movedSheet)restore(el);movedSheet.clear();sheetContent.replaceChildren();sheetKind=null}
 function focusIfVisible(el){if(el?.isConnected&&!el.disabled&&!el.closest('[hidden]')&&el.getBoundingClientRect().width)el.focus({preventScroll:true})}
 function closeSheet(restoreFocus=true){
   if(!sheet.open&&!sheetKind)return;
   const focus=returnFocus;
   sheetKind=null;
   if(sheet.open){if(typeof sheet.close==='function')sheet.close();else sheet.removeAttribute('open')}
   cleanupSheet();returnFocus=null;
   if(restoreFocus)focusIfVisible(focus);
 }
 sheet.addEventListener('close',()=>{if(sheet.open)return;const focus=returnFocus;cleanupSheet();returnFocus=null;focusIfVisible(focus)});
 sheet.addEventListener('cancel',e=>{e.preventDefault();closeSheet()});
 $('mobile-sheet-close').addEventListener('click',()=>closeSheet());
 function openSheet(kind,title,opener=document.activeElement){
   if(!active)return false;
   if(sheet.open)closeSheet(false);
   releaseAll();onPause?.();
   sheetKind=kind;returnFocus=opener;$('mobile-sheet-title').textContent=title;
   if(kind==='context')sheetMove(context);
   else if(kind==='map'){sheetMove(mapDetails);mapDetails.open=true;drawMap?.()}
   else if(kind==='town-routes'){sheetMove(townCities);sheetMove(townNav)}
   else if(kind==='town-details')sheetMove(townNpc);
   else{
     for(const el of [query('.campaign'),query('.control-toolbar'),query('.hero-panel'),query('.side-panel'),$('roll-panel'),$('level-notice'),query('.header-right'),$('pwa-panel')])sheetMove(el);
     if(phase==='town')sheetMove(query('.town-header'));
   }
   if(typeof sheet.showModal==='function')sheet.showModal();else sheet.setAttribute('open','');
   $('mobile-sheet-close').focus({preventScroll:true});return true;
 }
 // Close before a retained button starts travel or opens another real panel.
 // Shop/craft choices, sound toggles, character training remain in the sheet.
 sheet.addEventListener('click',event=>{
   const button=event.target?.closest?.('button');if(!button||button.disabled)return;
   if(sheetKind==='town-routes'&&button.closest('#town-destinations,#town-city-picker'))closeSheet(false);
   else if(sheetKind==='menu'&&(button.closest('.campaign-actions')||button.id==='help'||button.id==='save'||button.id==='town-return'))closeSheet(false);
 },true);
 $('mobile-menu').addEventListener('click',()=>openSheet('menu','Приключение'));
 $('mobile-map').addEventListener('click',()=>openSheet(phase==='town'?'town-routes':'map',phase==='town'?'Карта и маршруты':'Карта подземелья'));
 $('mobile-details').addEventListener('click',()=>openSheet(phase==='town'?'town-details':'context',phase==='town'?'Местность и собеседник':'Действия в подземелье'));
 document.addEventListener('seal-town-details',()=>{if(active&&phase==='town')openSheet('town-details','Местность и собеседник',$('mobile-details'))});

 function joystickUpdate(e){
   const b=stick.getBoundingClientRect(),radius=Math.max(1,Math.min(b.width,b.height)*.36),v=joystickVector(e.clientX-b.left-b.width/2,e.clientY-b.top-b.height/2,radius);
   knob.setAttribute('cx',String(64+v.x*40));knob.setAttribute('cy',String(64+v.y*40));vector(v.forward,v.strafe);
 }
 function releaseStick(){
   if(stickPointer!==null){const id=stickPointer;stickPointer=null;try{if(stick.hasPointerCapture?.(id))stick.releasePointerCapture(id)}catch{}}
   knob.setAttribute('cx','64');knob.setAttribute('cy','64');vector(0,0);
 }
 function releaseRun(){
   if(runPointer!==null){const id=runPointer;runPointer=null;try{if(runButton.hasPointerCapture?.(id))runButton.releasePointerCapture(id)}catch{}}
   runKeyboard=false;runButton.setAttribute('aria-pressed','false');run(false);
 }
 function releaseAll(){releaseStick();releaseRun()}
 stick.addEventListener('pointerdown',e=>{
   if(!active||scheme!=='joystick'||!['walk','town'].includes(phase)||stickPointer!==null||e.button!==0)return;
   e.preventDefault();stickPointer=e.pointerId;try{stick.setPointerCapture?.(e.pointerId)}catch{}joystickUpdate(e)
 });
 stick.addEventListener('pointermove',e=>{if(e.pointerId===stickPointer){e.preventDefault();joystickUpdate(e)}});
 for(const type of ['pointerup','pointercancel','lostpointercapture'])stick.addEventListener(type,e=>{if(e.pointerId===stickPointer)releaseStick()});
 runButton.addEventListener('pointerdown',e=>{
   if(!active||scheme==='steps'||!['walk','town'].includes(phase)||runPointer!==null||e.button!==0)return;
   e.preventDefault();runPointer=e.pointerId;try{runButton.setPointerCapture?.(e.pointerId)}catch{}runButton.setAttribute('aria-pressed','true');run(true)
 });
 for(const type of ['pointerup','pointercancel','lostpointercapture'])runButton.addEventListener(type,e=>{if(e.pointerId===runPointer)releaseRun()});
 runButton.addEventListener('keydown',e=>{if([' ','Enter'].includes(e.key)&&!e.repeat&&active&&scheme!=='steps'){e.preventDefault();runKeyboard=true;runButton.setAttribute('aria-pressed','true');run(true)}});
 runButton.addEventListener('keyup',e=>{if(runKeyboard&&[' ','Enter'].includes(e.key)){e.preventDefault();releaseRun()}});
 runButton.addEventListener('blur',()=>{if(runKeyboard)releaseRun()});
 window.addEventListener('blur',releaseAll);
 document.addEventListener('visibilitychange',()=>{if(document.hidden)releaseAll()});
 function applyScheme(){
   root.dataset.scheme=scheme;schemeInput.value=scheme;
   stick.hidden=scheme!=='joystick';$('mobile-direction-slot').hidden=scheme==='joystick';runButton.hidden=scheme==='steps';
   $('mobile-scheme-hint').textContent=scheme==='steps'?'Один шаг за касание':'Обзор: свайп по сцене';
   if(active)setScheme(scheme);
 }
 schemeInput.addEventListener('change',()=>{
   if(!isMobileScheme(schemeInput.value)||schemeInput.value===scheme)return;
   releaseAll();onPause?.();scheme=schemeInput.value;
   try{localStorage.setItem(prefKey,scheme)}catch{}
   applyScheme();
 });
 function restoreBattle(){
   if(!menuBattle)return;
   const {actions,buttons,labels,more,popup}=menuBattle;
   if(actions.isConnected){for(const b of buttons){b.textContent=labels.get(b);b.removeAttribute('data-mobile-short-label');actions.append(b)}delete actions.dataset.mobilePrepared}
   more.remove();popup.remove();menuBattle=null;
 }
 function prepareBattle(){
   if(!active||phase!=='battle')return;
   const actions=context.querySelector('.actions');if(!actions||actions.dataset.mobilePrepared)return;
   restoreBattle();const buttons=[...actions.querySelectorAll('button')],labels=new Map(buttons.map(b=>[b,b.textContent]));
   const popup=node('div','','mobile-more-actions');popup.hidden=true;popup.id='mobile-more-actions';popup.setAttribute('role','region');popup.setAttribute('aria-label','Дополнительные боевые действия');
   const close=node('button','← Основные действия','quiet');close.type='button';
   const extra=node('div','','mobile-extra-grid');popup.append(close,extra);
   const more=node('button','Ещё','quiet mobile-more-toggle');more.type='button';more.setAttribute('aria-controls',popup.id);more.setAttribute('aria-expanded','false');
   for(const b of buttons){
     const id=b.dataset.combatAction||'';
     if(primaryCombatAction(id)){
       if(b.dataset.mobileLabel){b.setAttribute('aria-label',labels.get(b));b.textContent=b.dataset.mobileLabel;b.dataset.mobileShortLabel='true'}
     }else extra.append(b);
   }
   if(extra.childElementCount){
     more.textContent='Ещё · '+extra.childElementCount;actions.append(more);context.append(popup);
     const collapse=(focus=true)=>{popup.hidden=true;more.setAttribute('aria-expanded','false');if(focus)focusIfVisible(more)};
     more.addEventListener('click',()=>{const show=popup.hidden;popup.hidden=!show;more.setAttribute('aria-expanded',String(show));if(show)(extra.querySelector('button:not(:disabled)')||close).focus({preventScroll:true})});
     close.addEventListener('click',()=>collapse());
     extra.addEventListener('click',()=>collapse(false),true);
     popup.addEventListener('keydown',e=>{if(e.key==='Escape'){e.preventDefault();collapse()}});
   }
   actions.dataset.mobilePrepared='true';menuBattle={actions,buttons,labels,more,popup};
 }
 new MutationObserver(()=>{if(active&&phase==='battle')prepareBattle()}).observe(context,{childList:true});
 
 function present(){
   // Nodes are not cloned: canvas listeners, context actions, focus and
   // inventory opener preserve their existing identity and engine handlers.
   move(quick,$('mobile-quick-slot'));move(inventory,$('mobile-inventory-slot'));
   move($('level-progress-hud'),levelSlot);
   const inTown=phase==='town',worldScene=inTown?tScene:dScene,direction=inTown?tDirections:dDirections,actions=inTown?tActions:dActions;
   for(const el of [dScene,tScene])if(el!==worldScene)restore(el);
   for(const el of [dDirections,tDirections])if(el!==direction)restore(el);
   for(const el of [dActions,tActions])if(el!==actions)restore(el);
   move(worldScene,stage);move(direction,$('mobile-direction-slot'));move(actions,$('mobile-action-slot'));
   walking.hidden=!['walk','town'].includes(phase);
   battle.hidden=!['battle','won'].includes(phase);
   $('mobile-control-line').hidden=!['walk','town'].includes(phase);
   $('mobile-transition').hidden=phase!=='transition';
   $('mobile-transition').textContent=phase==='transition'?'Бой завершён · подведение итогов':'';
   if(phase==='battle'||phase==='won'){if(sheetKind==='context')closeSheet(false);move(context,battle);if(phase==='battle')prepareBattle();else restoreBattle()}
   else{restoreBattle();if(sheetKind!=='context')restore(context)}
   root.dataset.phase=phase;
 }
 function refreshHud(st){
   $('mobile-title').textContent=st.town?($('town-title').textContent||'Внешний мир'):($('floor-name').textContent||'Подземелье');
   for(const [id,value,max] of [['mobile-hp-bar',st.hp,st.maxHp],['mobile-mp-bar',st.mp,st.maxMp]]){
     const el=$(id);el.max=Math.max(1,max||1);el.value=clamp(value||0,0,el.max);el.setAttribute('aria-label',(id.includes('hp')?'Здоровье ':'Мана ')+el.value+' / '+el.max);
   }
   const roll=$('roll-results')?.querySelector('.roll-row:last-of-type'),rollStatus=$('mobile-roll-status');
   rollStatus.hidden=phase!=='battle'||!roll;
   if(roll)rollStatus.textContent=roll.textContent.trim().slice(0,180);
 }
 function activate(){
   active=true;document.documentElement.classList.add('mobile-game-active');root.hidden=false;applyScheme();
   present();window.scrollTo(0,0);
 }
 function deactivate(){
   releaseAll();closeSheet(false);restoreBattle();active=false;
   for(const el of anchors.keys())restore(el);
   root.hidden=true;document.documentElement.classList.remove('mobile-game-active');restoreMode?.();
 }
 function sync(){
   const st=state(),want=!!st.active&&media.matches,after=mobilePhase(st),was=phase;phase=after;
   if(!want){if(active)deactivate();return}
   if(!active)activate();
   if(after!==was){
     releaseAll();
     if(after==='battle'){
       closeSheet(false);onCombat?.();window.scrollTo(0,0);
     }else if(after==='town'||was==='town'){
       closeSheet(false);window.scrollTo(0,0);
     }else if(after==='won')window.scrollTo(0,0);
   }
   present();refreshHud(st);
 }
 media.addEventListener?.('change',sync);
 new MutationObserver(sync).observe(game,{attributes:true,attributeFilter:['hidden']});
 return {sync,active:()=>active,stepTap:()=>active&&scheme==='steps',openContext:()=>active&&phase==='walk'&&openSheet('context','Действия в подземелье'),release:releaseAll};
}
