import * as E from './engine.mjs';
export function appendProfessionPanels(s,city,n,panel,{node,button,change}){
 for(const [id,d] of Object.entries(E.PROFESSIONS)){
  if(!d.stages.some(t=>t.city===city&&t.npc===n.id))continue;
  const v=E.professionStatus(s,id),box=node('section','','town-service profession-card');
  box.append(node('h3',d.icon+' '+d.name),node('strong',v.rankName+' · '+v.rank+'/3'));
  const progress=node('progress');progress.max=3;progress.value=v.rank;progress.setAttribute('aria-label','Ранг: '+d.name);box.append(progress);
  const m=v.stage;
  if(!m)box.append(node('p','Ты завершил все уроки. Рецепты мастера открыты и доступны также на алтарях.'));
  else if(m.npc!==n.id||m.city!==city)box.append(node('p','Следующий наставник: '+m.mentor+'. '+(E.cityUnlocked(s,m.city)?'Отправляйся в город.':'Город откроется на глубине '+E.CITIES[m.city].unlock+'.')));
  else{
   box.append(node('h4',m.title),node('p',m.desc));
   const recipe=m.recipe&&E.RECIPES.find(r=>r.id===m.recipe),need=m.need||recipe?.need;
   for(const [k,count] of Object.entries(need)){
    const row=node('div','','town-progress'),pr=node('progress'),have=E.quantity(s,k);pr.max=count;pr.value=Math.min(count,have);pr.setAttribute('aria-label',E.ITEMS[k].name);
    row.append(node('span',E.ITEMS[k].name+': '+have+' / '+count),pr);box.append(row);
   }
   if(recipe){
    if(v.practice)box.append(node('p','✓ Работа выполнена под руководством наставника. Предмет остаётся у героя.'));
    else{
     const gate=E.recipeAccess(s,recipe.id),ready=gate.ok&&E.quantity(s,recipe.id)+recipe.count<=999&&Object.entries(recipe.need).every(([k,num])=>E.quantity(s,k)>=num);
     if(!gate.ok)box.append(node('p',gate.reason,'muted'));
     box.append(button('Изготовить: '+E.ITEMS[recipe.id].name+' ×'+recipe.count,()=>change(h=>E.practiceProfession(h,id,city,n.id),'craft',recipe.id),!ready,'primary'));
    }
   }
   box.append(button(m.need?'Передать материалы и начать обучение':'Показать работу наставнику',()=>change(h=>E.claimProfession(h,id,city,n.id),'quest'),!v.ready,'primary'));
  }
  box.append(node('h4','Профессиональные рецепты'));
  for(const item of d.recipes){
   const rec=E.RECIPES.find(r=>r.id===item),it=E.ITEMS[item],gate=E.recipeAccess(s,item),row=node('div','','town-stock'),desc=node('div');
   desc.append(node('strong',it.name+' ×'+rec.count),node('small',it.desc,'muted'),node('small',Object.entries(rec.need).map(([k,num])=>E.ITEMS[k].name+' '+E.quantity(s,k)+'/'+num).join(' · '),'muted'));
   if(!gate.ok)desc.append(node('small',gate.reason,'muted'));
   row.append(desc);
   // The current examination has a dedicated button above; do not imply
   // general crafting here satisfies a supervised examination.
   if(!m||m.recipe!==item)row.append(button('Создать',()=>change(h=>E.townCraft(h,item),'craft',item),!gate.ok||E.quantity(s,item)+rec.count>999||Object.entries(rec.need).some(([k,num])=>E.quantity(s,k)<num)));
   box.append(row);
  }
  panel.append(box);
 }
}
