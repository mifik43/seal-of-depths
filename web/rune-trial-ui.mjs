import * as E from './engine.mjs';
const CLUE_NAMES=Object.freeze({inscription:'Руническая стела',reliquary:'Запертая реликвия',echo:'Эхо прошлого'});
export function runeSummary(s,depth=s.depth){
 const v=E.runeTrialStatus(s,depth);if(!v)return 'Глубина ещё не открыта';
 return v.record.reward?'Дар получен':v.record.solved?'Отсек открыт, выбери дар':v.locked?'Алтарь замкнулся · отдохни у костра':v.count===3?'Все фрагменты найдены · реши у алтаря':'Фрагменты '+v.count+'/3';
}
export function renderRuneClues(root,v,node){
 const list=node('div','','rune-clues');
 for(const clue of v.clues){const row=node('section','','rune-clue'+(clue.text?' found':''));
  row.append(node('strong',(clue.text?'✓ ':'? ')+CLUE_NAMES[clue.id]),node('p',clue.text||'Раскрой соответствующую тайну в лабиринте.','muted'));
  list.append(row)
 }
 root.append(list);
}
function runeTile(r,node){
 const glyph=node('span',r.glyph,'rune-glyph');glyph.style.color=r.color;
 const label=node('span',r.name,'rune-name');return [glyph,label];
}
export function initRunePuzzle({state,root,depthSelect,node,button,submit,claim}){
 let selected=[],viewDepth=null,message='';
 function chooseDepth(){
  const s=state();if(!s)return;const d=Number(depthSelect.value);viewDepth=Number.isInteger(d)&&d>=1&&d<=s.depth?d:s.depth;
  selected=[];message='';refresh()
 }
 function open(){
  const s=state();if(!s)return;depthSelect.replaceChildren();
  for(let d=1;d<=s.depth;d++){const opt=node('option',d+' · '+E.FLOORS[d-1].name);opt.value=d;depthSelect.append(opt)}
  depthSelect.value=s.depth;viewDepth=s.depth;selected=[];message='';refresh();
 }
 function refresh(){
  const s=state(),v=E.runeTrialStatus(s,viewDepth);root.replaceChildren();if(!v)return;
  root.append(node('span','РУНИЧЕСКОЕ ИСПЫТАНИЕ','eyebrow'),node('h3',v.title),node('p',v.flavor),node('p',runeSummary(s,viewDepth),'rune-status'));
  renderRuneClues(root,v,node);
  if(v.record.reward){root.append(node('p','Ты уже забрал дар: '+v.rewards[v.record.reward].name+'. Отсек пуст.','rune-complete'));return}
  if(v.record.solved){
   root.append(node('p','Печать снята. Выбери один дар; второй останется в закрытом отсеке.','rune-complete'));
   const rewards=node('div','','rune-rewards');
   for(const id of E.RUNE_REWARDS){
    const r=v.rewards[id],el=node('section','','rune-reward');el.append(node('h4',r.name),node('p',r.desc),
     node('p',r.gold+' ◉ · '+r.xp+' опыта · '+Object.entries(r.items).map(([id,n])=>E.ITEMS[id].name+' ×'+n).join(' · ')));
    el.append(button('Забрать: '+r.name,()=>{if(claim(id)){message='Дар получен.';refresh()}},'primary',!v.canClaim[id]));
    if(v.here&&!v.canClaim[id])el.append(node('small','Освободи место в рюкзаке или запасе золота.','muted'));
    rewards.append(el);
   }
   root.append(rewards);if(!v.here)root.append(node('p',viewDepth<s.depth?'Эта глубина осталась позади. Возврат невозможен.':'Дар можно забрать, стоя у алтаря ремесла.','note'));
   return;
  }
  if(viewDepth<s.depth){root.append(node('p','Эта глубина уже пройдена. Незавершённое испытание остаётся записью в журнале.','note'));return}
  if(v.count<3){root.append(node('p','На этой глубине три тайны. Любая попытка раскрыть тайну, даже неудачная, оставляет фрагмент. Собери все три.','note'));return}
  if(v.locked){root.append(node('p','Три неверные попытки. Вернись к костру и отдохни: руны вновь станут доступны.','note'));return}
  if(!v.here){root.append(node('p','Теперь у тебя достаточно подсказок. Дойди до алтаря ремесла, чтобы собрать печать.','note'));return}
  const board=node('section','','rune-board');board.append(node('h4','Зажги три истинные руны в нужном порядке'),node('p','Одна из четырёх рун ложная. Порядок подсказывают записи выше.','muted'));
  const slots=node('div','','rune-slots');
  for(let i=0;i<3;i++){const r=v.runes.find(r=>r.id===selected[i]),slot=node('div','','rune-slot'+(r?' filled':''));
   slot.setAttribute('aria-label','Позиция '+(i+1)+(r?': '+r.name:': пусто'));
   if(r)slot.append(...runeTile(r,node));else slot.append(node('span','·','rune-glyph'),node('span','Пусто','rune-name'));
   slots.append(slot);
  }
  board.append(slots);
  const choices=node('div','','rune-choices');
  for(const r of v.runes){const used=selected.includes(r.id),b=button('',()=>{if(!used&&selected.length<3){selected.push(r.id);message='';refresh()}},'rune-choice',used||selected.length>=3);b.setAttribute('aria-label','Руна '+r.name);b.append(...runeTile(r,node));choices.append(b)}
  board.append(choices);
  const actions=node('div','','rune-actions');
  actions.append(button('Убрать последнюю',()=>{selected.pop();message='';refresh()},'quiet',!selected.length),button('Очистить',()=>{selected=[];message='';refresh()},'quiet',!selected.length),button('Активировать печать',()=>{
   if(selected.length!==3)return;
   if(submit([...selected])){selected=[];const after=E.runeTrialStatus(state(),viewDepth);message=after.record.solved?'Печать открылась!':'Порядок неверен. Руны погасли.';refresh()}
  },'primary',!v.canSolve||selected.length!==3));
  board.append(actions,node('p','Попыток осталось: '+(3-v.record.mistakes)+'/3. Неверный порядок расходует до '+(3+v.depth)+' MP.','note'));
  const feedback=node('p',message,'rune-feedback');feedback.setAttribute('role','status');board.append(feedback);root.append(board);
 }
 depthSelect.addEventListener('change',chooseDepth);
 return {open,refresh};
}
