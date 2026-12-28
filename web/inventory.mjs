/** Solo inventory presentation only. The canonical inventory/equipment remain
 * engine state; selection, category, search, and sort are ephemeral UI state. */
import * as E from './engine.mjs';

export const SLOTS=Object.freeze([
  ['weapon','Оружие','⚔'],['armor','Броня','⬟'],['charm','Талисман','◇']
]);
export const CATEGORIES=Object.freeze([
  ['all','Всё'],['equipped','Надето'],['weapon','Оружие'],['armor','Броня'],
  ['charm','Талисманы'],['consumable','Зелья'],['material','Материалы'],['other','Прочее']
]);
export const RARITIES=Object.freeze({common:'Обычное',uncommon:'Необычное',rare:'Редкое',epic:'Эпическое',legendary:'Легендарное'});
const TYPES=Object.freeze({weapon:'Оружие',armor:'Броня',charm:'Талисман',consumable:'Зелье',material:'Материал'});
const RANK=Object.keys(RARITIES);
const STATS=Object.freeze({hp:'Макс. HP',mp:'Макс. MP',atk:'Атака',def:'Защита'});
const EFFECTS=Object.freeze({
 classicCrit:['Крит в классике',' п.п.'],d20Crit:['Снижение порога крита d20',''],
 skillDamage:['Урон навыка','%'],basicDamage:['Урон обычной атаки','%'],
 skillDiscount:['Скидка маны навыка',' MP'],specialDiscount:['Скидка маны особого приёма',' MP'],
 guardMp:['При защите · мана',' MP'],guardHp:['При защите · здоровье',' HP'],
 potionHp:['При настое · здоровье',' HP'],potionMp:['При настое · мана',' MP'],
 victoryHp:['После победы · здоровье',' HP'],victoryMp:['После победы · мана',' MP'],
 trapReduction:['Снижение урона ловушек','%'],skillHeal:['Доп. лечение навыка',' HP'],
 specialHeal:['Доп. лечение особого приёма',' HP']
});
const slotType=type=>SLOTS.some(([key])=>key===type);
const normalize=text=>String(text??'').toLocaleLowerCase('ru').replace(/ё/g,'е').trim();
const signed=n=>n>0?'+'+n:n<0?'−'+Math.abs(n):'0';
const names=(a,b)=>a.name.localeCompare(b.name,'ru')||a.id.localeCompare(b.id);

export function requirementText(item){
  const parts=[];
  if(Array.isArray(item.classes))parts.push('Класс: '+item.classes.map(id=>E.CLASSES[id]?.name||id).join(', '));
  if(item.minLevel>1)parts.push('Уровень '+item.minLevel);
  if(item.minDepth>1)parts.push('Глубина '+item.minDepth);
  return parts.join(' · ');
}

export function inventoryRows(s,{category='all',search='',sort='rarity'}={}){
  if(!s?.inventory)return [];
  const needle=normalize(search).slice(0,100),equipped=new Set(Object.values(s.equip||{}));
  const rows=Object.entries(s.inventory).filter(([id,count])=>Object.hasOwn(E.ITEMS,id)&&Number.isInteger(count)&&count>0)
    .map(([id,count])=>{
      const item=E.ITEMS[id],rank=s.enhancements?.[id]||0,eq=equipped.has(id);
      return {id,item,count,equipped:eq,stored:count-(eq?1:0),rank,
        name:item.name+(rank?' +'+rank:''),rarity:Object.hasOwn(RARITIES,item.rarity)?item.rarity:'common',
        category:Object.hasOwn(TYPES,item.type)?item.type:'other'};
    }).filter(row=>{
      if(category!=='all'&&(category==='equipped'?!row.equipped:row.category!==category))return false;
      if(!needle)return true;
      return normalize([row.name,row.item.desc,row.item.type==='weapon'?E.DAMAGE_TYPES[E.weaponType(row.id)].name:'',TYPES[row.item.type],RARITIES[row.rarity],requirementText(row.item),row.id].join(' ')).includes(needle);
    });
  const compare=sort==='name'?names:sort==='quantity'?(a,b)=>b.count-a.count||names(a,b):
    sort==='type'?(a,b)=>CATEGORIES.findIndex(([id])=>id===a.category)-CATEGORIES.findIndex(([id])=>id===b.category)||names(a,b):
    (a,b)=>RANK.indexOf(b.rarity)-RANK.indexOf(a.rarity)||names(a,b);
  return rows.sort(compare);
}

/** Non-mutating preview: engine computes both sides, including equipped
 * enhancements, perks and class/race bonuses. No inventory copy is consumed. */
export function compareGear(s,id){
  if(!s||!Object.hasOwn(E.ITEMS,id))return null;
  const item=E.ITEMS[id],slot=item.type;
  if(!slotType(slot)||!E.quantity(s,id)||!E.itemAccess(s,id).ok)return null;
  const currentId=s.equip[slot]||null,removing=currentId===id;
  const preview={...s,equip:{...s.equip,[slot]:removing?null:id}};
  const before=E.stats(s),after=E.stats(preview);
  const oldEffects=E.gearEffects(s),nextEffects=E.gearEffects(preview);
  const special=[];
  for(const [key,[label,unit]] of Object.entries(EFFECTS)){
    const old=oldEffects[key]||0,next=nextEffects[key]||0;
    if(old!==next)special.push({label,unit,before:old,after:next,delta:next-old});
  }
  const oldLeech=E.ITEMS[s.equip.weapon]?.leech||0,nextLeech=E.ITEMS[preview.equip.weapon]?.leech||0;
  if(oldLeech!==nextLeech)special.push({label:'Лечение при попадании',unit:' HP',before:oldLeech,after:nextLeech,delta:nextLeech-oldLeech});
  return {slot,currentId,removing,stats:Object.entries(STATS).map(([key,label])=>({key,label,before:before[key],after:after[key],delta:after[key]-before[key]})),special};
}

export function inventoryAction(s,id){
  const item=typeof id==='string'&&Object.hasOwn(E.ITEMS,id)?E.ITEMS[id]:null;
  if(!s||!item||!E.quantity(s,id))return {kind:null,label:'Недоступно',enabled:false,reason:'Предмета больше нет в рюкзаке.'};
  const wearable=slotType(item.type),equipped=wearable&&s.equip[item.type]===id;
  const kind=wearable?(equipped?'unequip':'equip'):item.type==='consumable'?(s.combat?'fight':'use'):null;
  const label=wearable?(equipped?'Снять':s.equip[item.type]?'Заменить экипировку':'Экипировать'):
    item.type==='consumable'?(s.combat?'Использовать в бою':'Использовать'):null;
  if(!kind)return {kind,label,enabled:false,reason:'Используется в ремесле или при взаимодействии с миром.'};
  if(s.won)return {kind,label,enabled:false,reason:'Глава завершена.'};
  const access=E.itemAccess(s,id);
  if(!access.ok)return {kind,label,enabled:false,reason:access.reason};
  if(wearable&&s.combat)return {kind,label,enabled:false,reason:'Экипировку нельзя менять во время боя.'};
  if(item.type==='consumable'&&!E.canUse(s,id)){
    return {kind,label,enabled:false,reason:item.combatOnly&&!s.combat?'Только во время боя.':'Сейчас восстановление или эффект не требуется.'};
  }
  return {kind,label,enabled:true,reason:kind==='fight'?'Расходует боевой ход; противник может ответить.':''};
}

/** UI dispatch always rechecks current engine state. Fight potions must go
 * through the fight handler, never the ordinary out-of-combat use route. */
export function runInventoryAction(s,id,{perform,fight}){
  const action=inventoryAction(s,id);
  if(!action.enabled)return false;
  if(action.kind==='fight')return fight(id);
  if(action.kind==='equip'||action.kind==='unequip')return perform(()=>E.equip(s,id),'equip',id);
  if(action.kind==='use')return perform(()=>E.use(s,id),'use',id);
  return false;
}

export function initInventory({state,thumb,perform,fight,onOpen,notify}){
  const $=id=>document.getElementById(id);
  const root=$('inventory-workbench'),openers=[...document.querySelectorAll('[data-inventory-open]')];
  const title=$('inventory-heading'),grid=$('inventory-grid'),details=$('inventory-detail'),detailBody=$('inventory-detail-body');
  const search=$('inventory-search'),sort=$('inventory-sort'),filters=$('inventory-filters'),slots=$('inventory-slots');
  let category='all',selected=null,opener=null;
  const node=(tag,text='',cls='')=>{const el=document.createElement(tag);if(text)el.textContent=text;if(cls)el.className=cls;return el};
  const button=(text,handler,cls='')=>{const el=node('button',text,cls);el.type='button';el.addEventListener('click',handler);return el};
  const labelFor=row=>TYPES[row.item.type]||'Прочее';
  const picture=id=>{const image=thumb?.(id)||node('span',E.ITEMS[id]?.icon||'◇');image.classList.add('inventory-art');image.setAttribute('aria-hidden','true');return image};
  const focusKey=(el,key)=>{el.dataset.inventoryFocus=key;return el};
  const restoreFocus=key=>{
    if(!key)return;
    const target=[...root.querySelectorAll('[data-inventory-focus]')].find(el=>el.dataset.inventoryFocus===key&&!el.disabled);
    if(target)target.focus({preventScroll:true});
  };
  function status(text){$('inventory-feedback').textContent=text}
  function revealDetails(){if(matchMedia('(max-width:760px)').matches)details.scrollIntoView({block:'start',behavior:'auto'})}
  function chooseItem(id,{showDetail=false}={}){
    selected=id;status('');refresh();
    if(showDetail){revealDetails();$('inventory-detail-heading').focus({preventScroll:true})}
  }
  function selectCategory(value,{clearSearch=false}={}){
    category=value;if(clearSearch)search.value='';selected=null;status('');refresh();
  }
  function close({restore=true}={}){
    if(root.hidden)return;
    root.hidden=true;
    openers.forEach(b=>b.setAttribute('aria-expanded','false'));
    if(restore){(opener||openers[0])?.focus()}
    opener=null;
  }
  function open(source){
    if(!state())return;
    onOpen?.();
    if(root.hidden){opener=source||openers[0];root.hidden=false}
    else if(source)opener=source;
    openers.forEach(b=>b.setAttribute('aria-expanded','true'));
    refresh();root.scrollIntoView({block:'start',behavior:'auto'});title.focus({preventScroll:true})
  }
  function toggle(source){
    if(root.hidden)open(source);else close();
  }
  function reset(){
    close({restore:false});category='all';selected=null;search.value='';sort.value='rarity';status('');
  }
  openers.forEach(el=>el.addEventListener('click',()=>open(el)));
  $('inventory-close').addEventListener('click',()=>close());
  $('inventory-back-list').addEventListener('click',()=>{grid.scrollIntoView({block:'start',behavior:'auto'});(grid.querySelector('[aria-pressed=true]')||search).focus({preventScroll:true})});
  root.addEventListener('keydown',e=>{if(e.key==='Escape'){e.preventDefault();e.stopPropagation();close()}});
  search.addEventListener('input',()=>{selected=null;status('');refresh()});
  sort.addEventListener('change',()=>refresh());
  function makeFilters(rows){
    const counts=new Map(CATEGORIES.map(([id])=>[id,0]));
    for(const row of rows){counts.set('all',counts.get('all')+1);counts.set(row.category,counts.get(row.category)+1);if(row.equipped)counts.set('equipped',counts.get('equipped')+1)}
    filters.replaceChildren(...CATEGORIES.filter(([id])=>id!=='other'||counts.get(id)||category===id).map(([id,label])=>{
      const b=focusKey(button(label+' · '+counts.get(id),()=>selectCategory(id),'quiet inventory-filter'),'filter:'+id);
      b.setAttribute('aria-pressed',String(category===id));return b
    }))
  }
  function itemName(s,id){
    const rank=s.enhancements?.[id]||0;
    return E.ITEMS[id]?.name+(rank?' +'+rank:'')
  }
  function makeSchool(s){
    const status=E.gearSetStatus(s),box=$('inventory-school');box.replaceChildren();if(!status)return;
    const {set,slots,count,partial,full}=status;
    box.append(node('h4',set.name+' · '+count+'/3'),node('p','Комплект класса: бонусы активны при 2 предметах, включая доспех.','muted'));
    const marks=node('div','','gear-school-slots');
    for(const [key,label] of SLOTS)marks.append(node('span',(slots[key]?'✓ ':'○ ')+label,slots[key]?'active':'muted'));
    box.append(marks,node('p',(partial?'✓ ':'○ ')+'2 предмета: '+set.partialText,partial?'active':'muted'),
      node('p',(full?'✓ ':'○ ')+'3 предмета: '+set.fullText,full?'active':'muted'));
  }
  function makeSlots(s){
    makeSchool(s);slots.replaceChildren(...SLOTS.map(([type,label,icon])=>{
      const id=s.equip[type],it=id?E.ITEMS[id]:null;
      const b=focusKey(button('',()=>{
        if(id&&it){category='all';search.value='';chooseItem(id,{showDetail:true})}
        else {selectCategory(type,{clearSearch:true});grid.scrollIntoView({block:'start',behavior:'auto'});(grid.querySelector('button')||search).focus({preventScroll:true})}
      },'inventory-slot'+(it?' filled':'')),'slot:'+type);
      b.setAttribute('aria-label',label+': '+(it?itemName(s,id):'Пусто. Показать предметы категории'));
      b.append(node('span',label,'inventory-slot-label'));
      const box=node('span','','inventory-slot-art');
      box.append(it?picture(id):node('span',icon,'inventory-slot-empty'));b.append(box);
      b.append(node('strong',it?itemName(s,id):'Пусто',it?'rarity-'+(it.rarity||'common'):'muted'));
      return b
    }))
  }
  function makeGrid(rows){
    grid.replaceChildren();
    $('inventory-result-count').textContent='Найдено: '+rows.length;
    if(!rows.length){grid.append(node('p','В этой категории ничего не найдено.','inventory-empty muted'));return}
    for(const row of rows){
      const b=focusKey(button('',()=>chooseItem(row.id,{showDetail:true}),'inventory-card rarity-frame-'+row.rarity+(row.equipped?' equipped':'')),'item:'+row.id);
      b.dataset.item=row.id;b.setAttribute('aria-pressed',String(selected===row.id));
      b.setAttribute('aria-label',row.name+', '+row.count+' ед., '+RARITIES[row.rarity]+(row.equipped?', надето':''));
      const tile=node('span','','inventory-card-art');tile.append(picture(row.id),node('span','×'+row.count,'inventory-quantity'));
      if(row.equipped)tile.append(node('span','✓ Надето','inventory-wearing'));
      b.append(tile,node('strong',row.name,'rarity-'+row.rarity),node('span',labelFor(row)+' · '+RARITIES[row.rarity],'inventory-card-type'));
      grid.append(b)
    }
  }
  function makeComparison(s,row){
    const comparison=compareGear(s,row.id);
    if(!comparison)return null;
    const box=node('section','','inventory-comparison');
    box.append(node('h4',comparison.removing?'Если снять':'Если экипировать'));
    box.append(node('p','Сейчас: '+(comparison.currentId?itemName(s,comparison.currentId):'слот пуст'),'muted'));
    const table=node('div','','inventory-stat-list');
    for(const stat of comparison.stats){
      const line=node('div','','inventory-stat-row');
      line.append(node('span',stat.label),node('span',stat.before+' → '+stat.after),
        node('strong',signed(stat.delta),'inventory-delta'+(stat.delta>0?' positive':stat.delta<0?' negative':'')));
      table.append(line);
    }
    box.append(table);
    if(comparison.special.length){
      box.append(node('h4','Изменения эффектов'));
      for(const effect of comparison.special){
        const line=node('div','','inventory-effect-row');
        line.append(node('span',effect.label),node('strong',effect.before+effect.unit+' → '+effect.after+effect.unit));box.append(line)
      }
    }
    box.append(node('p','Предварительный расчёт. Снаряжение и характеристики не изменятся до подтверждения.','muted'));
    return box
  }
  function makeDetails(s,row){
    detailBody.replaceChildren();
    if(!row){detailBody.append(node('p','Выбери предмет в сетке или экипированный слот, чтобы увидеть свойства и действия.','muted'));return}
    const top=node('div','','inventory-item-top'),art=node('div','','inventory-detail-art rarity-frame-'+row.rarity);art.append(picture(row.id));
    const text=node('div','','inventory-item-name');
    text.append(node('h4',row.name,'rarity-'+row.rarity),node('span',labelFor(row)+' · '+RARITIES[row.rarity],'muted'));
    text.append(node('p','Всего: '+row.count+(row.equipped?' · надет: 1 · в запасе: '+row.stored:'')));
    top.append(art,text);detailBody.append(top,node('p',row.item.desc||''));
    if(row.item.type==='weapon'){
     const type=E.DAMAGE_TYPES[E.weaponType(row.id)];
     detailBody.append(node('p','Тип обычного удара: '+type.icon+' '+type.name+'. Навык и особый приём имеют собственную стихию.','inventory-requirements'));
     const current=E.DAMAGE_TYPES[E.weaponType(s.equip.weapon)];
     if(current!==type&&!row.equipped)detailBody.append(node('p','Сейчас: '+current.name+'. Тип урона может оказаться важнее количества атаки.','muted'));
    }
    const requirement=requirementText(row.item);
    if(requirement)detailBody.append(node('p',requirement,'inventory-requirements'));
    const school=E.gearSetStatus(s)?.set;if(school?.[row.item.type]?.includes(row.id))detailBody.append(node('p','Часть комплекта: '+school.name+' · бонусы за 2/3 предмета.','inventory-requirements'));
    if(row.item.noSell)detailBody.append(node('p','Не продаётся.','muted'));
    else detailBody.append(node('p','Цена продажи в городе за единицу: '+E.sellPrice(row.id)+' ◉','muted'));
    if(slotType(row.item.type)){
      const comparison=makeComparison(s,row);if(comparison)detailBody.append(comparison);
    }
    const action=inventoryAction(s,row.id);
    if(action.reason)detailBody.append(node('p',action.reason,'inventory-action-note'+(!action.enabled&&action.kind?' blocked':'')));
    if(action.kind){
      const b=focusKey(button(action.label,()=>{
        const current=state(),id=row.id;
        const ok=runInventoryAction(current,id,{perform,fight});
        if(ok){status(current.log?.[0]||'Действие выполнено.');refresh()}
        else {status('Действие сейчас недоступно. Проверь состояние героя.');notify?.('Действие сейчас недоступно.');refresh()}
      },'primary inventory-action'),'action');
      b.disabled=!action.enabled;b.id='inventory-item-action';detailBody.append(b)
    }
  }
  function refresh(){
    const s=state();if(!s)return;
    const all=inventoryRows(s),count=all.reduce((sum,row)=>sum+row.count,0),gear=all.filter(row=>row.equipped).length;
    $('bag-count').textContent=all.length+' видов';
    $('inventory-summary').textContent='Всего '+count+' ед. · Надето '+gear+'/3';
    if(root.hidden)return;
    const focus=document.activeElement?.dataset?.inventoryFocus;
    $('inventory-totals').textContent='Виды: '+all.length+' · Единиц: '+count+' · Надето: '+gear+'/3';
    $('inventory-context').textContent=s.combat?'Сражение: экипировка недоступна, зелья расходуют ход.':
      s.won?'Глава завершена: только просмотр.':'Действия с экипировкой и зельями выполняются сразу. Золото и предметы — в сохранении героя.';
    const rows=inventoryRows(s,{category,search:search.value,sort:sort.value});
    if(!rows.some(r=>r.id===selected))selected=null;
    makeFilters(all);makeSlots(s);makeGrid(rows);
    makeDetails(s,rows.find(r=>r.id===selected));
    restoreFocus(focus)
  }
  return {refresh,open,close,toggle,reset};
}
