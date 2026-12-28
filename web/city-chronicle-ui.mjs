import * as E from './engine.mjs';
export const CHRONICLE_GOALS=Object.freeze({
 kills:'Победы',chests:'Сундуки и тайники',depth:'Глубина',secrets:'Разрешённые тайны',
 atlas:'Записи Атласа',herbSites:'Различные участки трав',smithing:'Ранг кузнеца'
});
const label=key=>CHRONICLE_GOALS[key]||E.ITEMS[key]?.name||key;
const itemsText=items=>Object.entries(items).map(([id,count])=>E.ITEMS[id].name+' ×'+count).join(' · ');
const rewardText=m=>[m.gold+' золота',m.xp+' опыта',itemsText(m.items)].filter(Boolean).join(' · ');
const percent=v=>Math.round(v*100)+'%';
function progressLines(rows,kind,box,node){
 if(!rows.length)return;
 box.append(node('h4',kind));
 for(const q of rows){const line=node('div','','chronicle-progress'),bar=node('progress');bar.max=q.target;bar.value=Math.min(q.value,q.target);bar.setAttribute('aria-label',label(q.key));line.append(node('span',label(q.key)+' · '+Math.min(q.value,q.target)+'/'+q.target),bar);box.append(line)}
}
function benefitsText(v){return v.rank+' · доверие '+v.rep+'/6 · местная скидка '+percent(v.discount)+' · ночлег '+v.rest+' ◉'}
function history(v,node){
 const box=node('details','','chronicle-history');box.append(node('summary','Хроника поступков · '+v.history.length));
 for(const m of v.history)box.append(node('strong','✓ '+m.title),node('p',m.reply));
 return box;
}
function branchCards(v,node,select){
 const box=node('div','','chronicle-branches');
 for(const id of E.CHRONICLE_ROUTES){
  const r=v.def.routes[id],card=node('section','','chronicle-branch');
  card.append(node('span',r.rep===2?'ПУТЬ ДОВЕРИЯ':'ПУТЬ ЗОЛОТА','eyebrow'),node('h4',r.title),node('p',r.desc),
    node('small','За всю историю: '+r.tasks.reduce((n,m)=>n+m.gold,0)+' ◉ · доверие '+r.rep*3+'/6 · скидка '+(r.rep===2?'10%':'5%')+' · ночлег '+(r.rep===2?'4':'6')+' ◉'));
  if(select)card.append(select(id,r));
  box.append(card);
 }
 return box;
}
function taskDetails(v,box,node){
 const m=v.task;box.append(node('h4',m.title),node('p','«'+m.dialogue+'»','town-speech'));
 progressLines(v.goals,'Условия похода',box,node);progressLines(v.donations,'Передать из рюкзака',box,node);
 box.append(node('p','Награда: '+rewardText(m),'chronicle-reward'));
 if(v.resources&&!v.room)box.append(node('p','Освободи место в рюкзаке для награды или в запасе золота.','note'));
 if(v.goals.length)box.append(node('small','Накопленные достижения до начала задания тоже учитываются.','muted'));
}
export function appendChroniclePanel(s,city,n,panel,{node,button,change,go,npcs}){
 const v=E.cityChronicleStatus(s,city);if(!v?.unlocked)return;
 const box=node('section','','town-service chronicle-panel');box.append(node('h3',v.def.name),node('p',benefitsText(v),'chronicle-reputation'));
 const toNPC=id=>{const target=npcs.find(p=>p.id===id);if(!target)return;box.append(node('p','Поговори с '+target.name.split(',')[0]+'.'),button('Пройти к '+target.name.split(',')[0],()=>go(target)))};
 if(!v.route){
  if(v.def.origin!==n.id){box.append(node('p','Новая история ждёт твоего решения.'));toNPC(v.def.origin)}
  else{box.append(node('p',v.def.opening,'town-speech'),node('p','Один путь на город. Выбор постоянный; следующие поручения и награды зависят от него.','muted'),
   branchCards(v,node,(id,r)=>button('Выбрать: '+r.title,()=>change(hero=>E.startCityChronicle(hero,city,id,n.id),'guild'),false,'primary')))}
 }else{
  box.append(node('strong',v.route.title+' · '+v.finished+'/'+v.total+' этапов'));
  if(v.history.length)box.append(history(v,node));
  if(!v.task)box.append(node('p','История завершена. '+v.history.at(-1).reply,'chronicle-completed'));
  else if(v.task.npc!==n.id){box.append(node('h4',v.task.title),node('p','Следующий этап поручения находится у другого жителя.'));toNPC(v.task.npc)}
  else{taskDetails(v,box,node);const taskId=v.task.id;box.append(button('Завершить: '+v.task.title,()=>change(hero=>E.claimCityChronicle(hero,city,n.id,taskId),'quest'),!v.ready,'primary'))}
 }
 panel.append(box);
}
/** Read-only journal accessible from the dungeon or city. Claims are only
 * available via the actual NPC interaction in the current city. */
export function renderCityJournal(s,root,node,npcName){
 root.replaceChildren();
 for(const [id,city] of Object.entries(E.CITIES)){
  const v=E.cityChronicleStatus(s,id),el=node('article','','chronicle-journal-card');
  el.append(node('span',city.subtitle,'eyebrow'),node('h3',city.name));
  if(!v.unlocked){el.append(node('p','Город откроется на глубине '+city.unlock+'.','muted'));root.append(el);continue}
  el.append(node('h4',v.def.name),node('p',benefitsText(v),'chronicle-reputation'));
  if(!v.route){el.append(node('p','Начало: '+npcName(id,v.def.origin)+'.'),branchCards(v,node,null))}
  else{el.append(node('strong',v.route.title+' · '+v.finished+'/'+v.total));if(v.history.length)el.append(history(v,node));
   if(v.task){el.append(node('p','Следующий собеседник: '+npcName(id,v.task.npc)+'.','muted'));taskDetails(v,el,node)}
   else el.append(node('p','Все этапы завершены, местные преимущества действуют.','chronicle-completed'))}
  root.append(el);
 }
}
