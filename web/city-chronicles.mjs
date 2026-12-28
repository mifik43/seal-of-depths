/** Optional stories with two mutually exclusive routes per city. All prices,
 * requirements and rewards are definitions, not values trusted from a save. */
const task=(id,npc,title,dialogue,{goals={},donate={},gold=0,xp=0,items={},reply})=>Object.freeze({
 id,npc,title,dialogue,goals:Object.freeze(goals),donate:Object.freeze(donate),
 gold,xp,items:Object.freeze(items),reply
});
const route=(title,desc,rep,tasks)=>Object.freeze({title,desc,rep,tasks:Object.freeze(tasks)});
const city=(name,origin,opening,routes)=>Object.freeze({name,origin,opening,routes:Object.freeze(routes)});
export const CITY_CHRONICLES=Object.freeze({
 harbor:city('Ночная переправа','captain','Радан: «Вода поднялась, а караваны всё ещё у причала. Мы не можем помочь всем сразу. Каким будет наш первый шаг?»',{
  mercy:route('Сначала люди','Помоги тем, кто остался без припасов. Меньше денег, больше доверия жителей.',2,[
   task('harbor-herbs','captain','Лекарства для причала','У лекарей кончилась трава. Отдай часть своего запаса, и мы перевяжем раненых.',{donate:{herb:2},gold:8,xp:12,items:{bandage:1},reply:'Раненые получили помощь. Оллен приготовит место для спасённых.'}),
   task('harbor-shelter','inn','Койки в таверне','Оллен просит два зелья для людей из затопленных домов.',{donate:{potion:2},gold:12,xp:15,items:{ether:2},reply:'Таверна стала убежищем. Мира рассказывает путникам о твоём поступке.'}),
   task('harbor-watch','captain','Обещание дозора','Принеси вести о безопасной тропе: пять побед в глубинах и доступ ко второй печати.',{goals:{kills:5,depth:2},gold:24,xp:24,items:{crystal:1,greater:1},reply:'На причале горит новый фонарь. Гавань знает твоё имя и открывает лучшие условия.'})
  ]),
  trade:route('Караванный договор','Восстанови торговый путь. Получишь больше денег и меньшую, но постоянную скидку.',1,[
   task('harbor-escort','captain','Проверка дороги','Радан не доверит караван новичку. Одержи три победы над обитателями глубин.',{goals:{kills:3},gold:18,xp:12,items:{ore:1},reply:'Дозор подтвердил: дорогу можно использовать. Мира ждёт тебя.'}),
   task('harbor-crates','merchant','Ремонт ящиков','Три куска железной руды помогут закрепить грузовые ящики.',{donate:{ore:3},gold:25,xp:16,items:{potion:1},reply:'Товары снова идут из порта. Торговцы приготовили следующее поручение.'}),
   task('harbor-cargo','merchant','Печать каравана','Дойди до второй глубины и исследуй четыре сундука или тайника, чтобы найти безопасные склады.',{goals:{depth:2,chests:4},gold:42,xp:24,items:{essence:2,crystal:1},reply:'Над пристанью поднят флаг караванов. Мира признаёт тебя своим партнёром.'})
  ])
 }),
 iron:city('Ворота под снегом','marshal','Эрд: «Мороз расколол ворота. Или мы укрепим рубежи, или попробуем поднять мастерские. Мне нужен твой выбор».',{
  mercy:route('Крепость людей','Служи дозору, восстанови ворота и заслужи доверие гарнизона.',2,[
   task('iron-patrol','marshal','Следы в снегу','Докажи, что прошёл опасные глубины: одержи двенадцать побед.',{goals:{kills:12},gold:16,xp:20,items:{ward:1},reply:'Эрд отправил людей проверить дорогу. Дор уже ждёт у горна.'}),
   task('iron-hinges','founder','Новые петли','Дору нужны четыре железные руды на крепления ворот.',{donate:{ore:4},gold:18,xp:22,items:{bandage:2},reply:'Ворота снова сходятся плотно. Дозорная Нива просит отчёт.'}),
   task('iron-banner','sentry','Знамя на башне','Достигни третьей глубины и одержи двадцать побед, чтобы завершить дозор.',{goals:{depth:3,kills:20},gold:35,xp:35,items:{crystal:2,ward:1},reply:'Нива подняла знамя, а гарнизон обещал хранить твоё имя.'})
  ]),
  trade:route('Горн и обозы','Помоги мастерам и караванщикам. Большие награды за материалы и умение ремесленника.',1,[
   task('iron-survey','marshal','Карта старых складов','Найди пять сундуков или тайников и покажи, где могли остаться ресурсы.',{goals:{chests:5},gold:27,xp:20,items:{ore:2},reply:'Эрд передал карту Аше. Она организует подвоз материалов.'}),
   task('iron-supplies','caravan','Груз для мастерской','Доставь три руды и две эссенции тени для кузнеца.',{donate:{ore:3,essence:2},gold:40,xp:24,items:{greater:1},reply:'Аша доставила груз. Дор готов открыть тебе секрет нового сплава.'}),
   task('iron-master','founder','Искры мастерства','Достигни третьей глубины и пройди первый этап обучения кузнечному делу.',{goals:{depth:3,smithing:1},gold:65,xp:35,items:{crystal:2,essence:2},reply:'Горн снова работает всю ночь. Мастера называют тебя союзником.'})
  ])
 }),
 glade:city('Тайна источника','healer','Веда: «Источник стал тише. Мы можем восстановить целебный сад или искать причину в старых письменах. Оба пути нужны Роще».',{
  mercy:route('Живой источник','Восстанови сад целителей, исследуй травяные тропы и помоги раненым.',2,[
   task('glade-remedy','healer','Снадобья для путников','Передай три лунные травы целителям.',{donate:{herb:3},gold:14,xp:25,items:{antidote:1,bandage:1},reply:'Веда приготовила лекарства. Морен ждёт тебя у сада.'}),
   task('glade-garden','gardener','Тропы травника','Собери траву на двух различных участках дорог. Уже собранные участки учитываются.',{goals:{herbSites:2},gold:25,xp:30,items:{greater:2},reply:'Морен посадил семена. Весной этот сад снова расцветёт.'}),
   task('glade-heal','healer','Свет над водой','Достигни четвёртой глубины и передай два больших зелья.',{goals:{depth:4},donate:{greater:2},gold:38,xp:40,items:{crystal:2,neutralizer:2},reply:'Вода вновь сияет. Веда благодарит тебя от имени всего города.'})
  ]),
  trade:route('Архив забытых рун','Сохрани знания и помоги торговцам старинных материалов. Больше золота и редких ресурсов.',1,[
   task('glade-signs','healer','Разговор с прошлым','Разреши три тайны глубин, чтобы выяснить, когда изменился источник.',{goals:{secrets:3},gold:26,xp:25,items:{essence:2},reply:'Веда передала твои записи Сирину. Он ждёт в зале сказителей.'}),
   task('glade-copies','oracle','Копии печатей','Принеси две эссенции и один осколок: они нужны для восстановления знаков.',{donate:{essence:2,crystal:1},gold:45,xp:30,items:{neutralizer:2},reply:'Сирин восстановил часть текста. Торговка Лея поможет собрать архив.'}),
   task('glade-archive','glade-merchant','Память Рощи','Открой две записи Атласа и достигни четвёртой глубины.',{goals:{atlas:2,depth:4},gold:68,xp:40,items:{sunsteel:1,crystal:2},reply:'Лея открыла архив путешественников. Знания и торговля города переживут зиму.'})
  ])
 })
});
export const CHRONICLE_ROUTES=Object.freeze(['mercy','trade']);
export const reputationName=n=>n>=6?'Почётный союзник':n>=4?'Друг города':n>=2?'Знакомый':n>=1?'Путник с добрым именем':'Незнакомец';
export function chronicleProfile(s,id){
 const def=typeof id==='string'&&Object.hasOwn(CITY_CHRONICLES,id)?CITY_CHRONICLES[id]:null;
 if(!def)return null;
 const record=s.cityChronicles?.[id],r=record&&Object.hasOwn(def.routes,record.route)?def.routes[record.route]:null;
 const finished=r?record.finished:0,rep=r?finished*r.rep:0;
 return {def,routeId:r?record.route:null,route:r,finished,total:3,rep,rank:reputationName(rep),discount:rep>=5?.10:rep>=2?.05:0,rest:rep>=5?4:rep>=2?6:8,task:r?.tasks[finished]||null,history:r?.tasks.slice(0,finished)||[]};
}
export function validChronicles(value,unlocked,goalValue){
 if(!value||typeof value!=='object'||Array.isArray(value)||Object.keys(value).length>3)return false;
 return Object.entries(value).every(([id,record])=>{
  if(!Object.hasOwn(CITY_CHRONICLES,id)||!unlocked(id)||!record||typeof record!=='object'||Array.isArray(record)||Object.keys(record).length!==2||!Object.hasOwn(record,'route')||!Object.hasOwn(record,'finished')||!CHRONICLE_ROUTES.includes(record.route)||!Number.isInteger(record.finished)||record.finished<0||record.finished>3)return false;
  return CITY_CHRONICLES[id].routes[record.route].tasks.slice(0,record.finished).every(t=>Object.entries(t.goals).every(([k,n])=>goalValue(k)>=n));
 });
}
