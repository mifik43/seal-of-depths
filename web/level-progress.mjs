/** Observe committed local hero progression. The game engine remains the
 * authority for XP, levels and spendable points; no state is added to saves. */
import * as E from './engine.mjs';

export function pointWord(n){
  const count=Math.abs(n);
  return count%100>=11&&count%100<=14?'очков':count%10===1?'очко':count%10>=2&&count%10<=4?'очка':'очков';
}
const valid=hero=>hero&&Number.isInteger(hero.level)&&hero.level>=1&&Number.isInteger(hero.points)&&hero.points>=0;

export function createLevelTracker(){
  let owner=null,last=null;
  function reset(hero=null){owner=valid(hero)?hero:null;last=owner?{level:owner.level,points:owner.points}:null}
  function observe(hero){
    if(!valid(hero)){reset();return null}
    // Reload/import hands us a different hero object. The first observation
    // of that object establishes a baseline, never a fictional reward.
    if(owner!==hero||!last){reset(hero);return null}
    const previous=last;
    last={level:hero.level,points:hero.points};
    if(last.level<=previous.level)return null;
    return {
      from:previous.level,to:last.level,levels:last.level-previous.level,
      gainedPoints:Math.max(0,last.points-previous.points)
    };
  }
  return {reset,observe}
}

/** Retain successive not-yet-dismissed genuine changes as one summary. */
export function combineLevelEvents(pending,event){
  if(!event)return pending;
  if(!pending||pending.to!==event.from)return {...event};
  return {from:pending.from,to:event.to,levels:pending.levels+event.levels,
    gainedPoints:pending.gainedPoints+event.gainedPoints}
}

const BASIC_TRAINING=Object.freeze([
  ['hp','Здоровье','+10 к макс. HP'],['mp','Мана','+6 к макс. MP'],
  ['atk','Атака','+2 к атаке'],['def','Защита','+1 к защите']
]);

export function developmentChoices(s){
  if(!s)return {basic:[],abilities:[]};
  const blocked=s.combat?'После боя':s.won?'Глава завершена':s.points<1?'Нет свободных очков':'';
  const stats=E.stats(s);
  return {
    basic:BASIC_TRAINING.map(([key,label,benefit])=>({key,label,benefit,value:stats[key],enabled:!blocked,reason:blocked})),
    abilities:E.isD20(s)?Object.entries(E.abilities(s)).map(([key,value])=>({
      key,label:E.ABILITIES[key],value,modifier:E.mod(value),benefit:'+1 к характеристике',
      enabled:!blocked&&value<20,reason:blocked||(value>=20?'Достигнут предел 20':'')
    })):[]
  };
}

export function spendDevelopment(s,group,key,perform){
  // Recheck the live state right before dispatch, just as the skill tree does.
  const choices=developmentChoices(s);
  const known=group==='basic'?choices.basic:group==='ability'?choices.abilities:[];
  if(!known.some(choice=>choice.key===key&&choice.enabled))return false;
  return group==='basic'?perform(()=>E.train(s,key)):perform(()=>E.trainAbility(s,key));
}

export function initLevelProgress({getHero,openDevelopment,onSpend}){
  const $=id=>document.getElementById(id);
  const hud=$('level-progress-hud'),notice=$('level-notice'),gain=$('level-hud-gain'),announce=$('level-announcer');
  const hudOpen=$('level-hud-open'),noticeOpen=$('level-notice-open'),dismissButton=$('level-notice-dismiss');
  const developmentRoot=$('skill-training');
  const tracker=createLevelTracker();
  let pending=null,shownOwner=null,dialogNotice=null;
  const setText=(el,text)=>{if(el.textContent!==text)el.textContent=text};
  function dismiss(){
    dialogNotice?.remove();dialogNotice=null;
    pending=null;notice.hidden=true;notice.classList.remove('level-celebration');
    gain.hidden=true;hud.classList.remove('level-celebration');
  }
  function reset(hero=null){
    tracker.reset(hero);shownOwner=hero;dismiss();setText(announce,'');
  }
  function writeHud(hero){
    if(!valid(hero))return;
    setText($('level-hud-value'),'Ур. '+hero.level);
    setText($('level-points-hud'),'Очки: '+hero.points);
    hud.classList.toggle('has-unspent-points',hero.points>0);
    setText(hudOpen,hero.points?'Распределить':'Навыки');
    hudOpen.setAttribute('aria-label',hero.points?'Распределить очки развития: '+hero.points:'Открыть навыки и характеристики');
  }
  function showDialogNotice(hero){
    const dialog=document.querySelector('dialog[open]');
    if(!dialog||dialog.id==='skills-dialog'){dialogNotice?.remove();dialogNotice=null;return false}
    if(!dialogNotice||dialogNotice.parentElement!==dialog){
      dialogNotice?.remove();
      const box=document.createElement('section');box.className='level-dialog-notice';
      const text=document.createElement('p');text.setAttribute('role','status');text.className='level-dialog-message';
      const action=document.createElement('button');action.type='button';action.className='primary';action.textContent='Распределить';
      action.addEventListener('click',()=>{dialog.close();open()});
      const later=document.createElement('button');later.type='button';later.className='quiet';later.textContent='Позже';
      later.addEventListener('click',()=>{const focus=dialog.querySelector('[data-close]');dismiss();focus?.focus({preventScroll:true})});
      box.append(text,action,later);dialog.prepend(box);dialogNotice=box;
      dialog.addEventListener('close',()=>{box.remove();if(dialogNotice===box)dialogNotice=null},{once:true});
    }
    const message='Новый уровень '+pending.to+'! Получено +'+pending.gainedPoints+' '+pointWord(pending.gainedPoints)+'. Свободно '+hero.points+'.';
    setText(dialogNotice.querySelector('.level-dialog-message'),message);
    return true
  }
  function writeNotice(hero){
    if(!pending)return;
    const {from,to,levels,gainedPoints}=pending;
    setText($('level-notice-title'),levels===1?'Новый уровень '+to+'!':'Повышение: '+from+' → '+to+'!');
    setText($('level-notice-points'),'Получено: +'+gainedPoints+' '+pointWord(gainedPoints));
    setText($('level-notice-balance'),'Свободно сейчас: '+hero.points);
    setText(gain,'↑ +'+gainedPoints+' '+pointWord(gainedPoints));
    gain.title='Повышение уровня '+from+' → '+to;
    notice.hidden=false;gain.hidden=false;
  }
  function refresh(hero=getHero()){
    if(shownOwner!==hero)reset(hero);
    if(!valid(hero))return null;
    writeHud(hero);
    const event=tracker.observe(hero);
    if(event){
      pending=combineLevelEvents(pending,event);
      writeNotice(hero);
      // A single, polite announcement per real progression event. No focus
      // stealing, modal dialog, timers, or re-announcement on ordinary render.
      if(!showDialogNotice(hero))setText(announce,'Новый уровень '+event.to+'. Получено '+event.gainedPoints+' '+pointWord(event.gainedPoints)+'. Свободно '+hero.points+'.');
      for(const el of [notice,hud]){el.classList.remove('level-celebration');void el.offsetWidth;el.classList.add('level-celebration')}
    }else if(pending)writeNotice(hero);
    return event
  }
  const open=()=>{if(openDevelopment()!==false)dismiss()};
  hudOpen.addEventListener('click',open);noticeOpen.addEventListener('click',open);
  dismissButton.addEventListener('click',()=>{dismiss();hudOpen.focus({preventScroll:true})});
  const node=(tag,text='',cls='')=>{const el=document.createElement(tag);if(text)el.textContent=text;if(cls)el.className=cls;return el};
  function renderTraining(s=getHero()){
    if(!s)return;
    const choices=developmentChoices(s);
    // Keep the focus on an allocation control when the existing skill dialog
    // rebuilds after a spend. Falling back to its heading avoids loss of focus
    // when the final point is spent or d20 reaches 20.
    const focused=document.activeElement?.dataset?.developmentKey;
    developmentRoot.replaceChildren();
    function section(title,group,rows){
      if(!rows.length)return;
      const wrap=node('section','','development-section');
      wrap.append(node('h3',title));
      const grid=node('div','','development-grid');
      for(const choice of rows){
        const card=node('div','','development-card');
        card.append(node('strong',choice.label),node('span','Сейчас '+choice.value+(choice.modifier!==undefined?' ('+(choice.modifier>=0?'+':'')+choice.modifier+')':''),'development-value'));
        const description=node('span',choice.benefit,'muted');
        const b=node('button',choice.benefit+' · 1 очко','quiet development-spend');
        b.type='button';b.disabled=!choice.enabled;b.title=choice.reason||choice.benefit;
        b.dataset.developmentKey=group+':'+choice.key;
        b.setAttribute('aria-label','Улучшить: '+choice.label+', '+choice.benefit+', 1 очко');
        if(choice.reason)card.append(node('span',choice.reason,'development-disabled'));
        else card.append(description);
        b.addEventListener('click',()=>{spendDevelopment(getHero(),group,choice.key,onSpend)});
        card.append(b);grid.append(card)
      }
      wrap.append(grid);developmentRoot.append(wrap)
    }
    section('Основные характеристики','basic',choices.basic);
    section('Характеристики d20','ability',choices.abilities);
    if(focused){
      const target=[...developmentRoot.querySelectorAll('[data-development-key]')].find(el=>el.dataset.developmentKey===focused&&!el.disabled);
      (target||$('skill-training-heading')).focus({preventScroll:true})
    }
  }
  return {reset,refresh,dismiss,renderTraining}
}
