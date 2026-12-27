/** Original moral choices, saved once per cleared floor. The two paths are
 * compatible with guild selection and separate from any paid economy. */
const scene=(title,summary,guard,study)=>Object.freeze({title,summary,guard,study});
export const STORY_SCENES=Object.freeze([
 scene('Обет погребального зала','Костяной король побеждён. Печать ещё хранит имена погребённых.','Вернуть знак семьям пропавших, чтобы мёртвые обрели покой.','Сохранить надпись у проводника: её ключи могут помочь следующим экспедициям.'),
 scene('Последний сон спор','В пещере уцелело живое ядро древней колонии.','Запечатать ядро безопасной руной и защитить жителей от опасной пыльцы.','Передать образец летописцам, чтобы понять, почему грибы поглощали дороги.'),
 scene('Память обсидиана','В тени дракона обнаружено послание о первой расколотой печати.','Укрыть уязвимые имена и восстановить обет защитников.','Сохранить полное послание, чтобы раскрыть происхождение разлома.'),
 scene('Северная тайна','Лёд отступил; в руках путника древний амулет великана.','Помочь путникам восстановить безопасные зимние тропы.','Передать руны льда летописцам для дальнейшего исследования.'),
 scene('Искра падшего солнца','В кузне сохранилось ядро, которое ещё можно использовать.','Заключить искру в защитный фонарь для пограничных поселений.','Передать искру мастерам рун для чтения старых формул.'),
 scene('Последняя печать','Владыка повержен. Теперь решается, как мир будет помнить эту историю.','Восстановить обет защиты и передать его городам.','Оставить летопись событий будущим поколениям, не скрывая правду.')
]);
export const STORY_PATHS=Object.freeze({
 guard:Object.freeze({name:'Хранители',title:'Путь защиты',items:Object.freeze({potion:2,ward:1}),effect2:'Защита восстанавливает ещё 2 HP за ход',effect4:'Защита восстанавливает ещё 2 HP (всего +4 HP)'}),
 study:Object.freeze({name:'Летописцы',title:'Путь знаний',items:Object.freeze({essence:2,herb:2}),effect2:'Навык дешевле на 1 MP',effect4:'Особый приём дешевле на 1 MP'})
});
export function validStoryPath(value,depth){
 return !!value&&typeof value==='object'&&!Array.isArray(value)&&Object.entries(value).every(([d,v])=>/^[1-6]$/.test(d)&&Number(d)<=depth&&typeof v==='string'&&Object.hasOwn(STORY_PATHS,v));
}
export function storyReputation(s){
 const vals=Object.values(s?.storyPath||{});return {guard:vals.filter(v=>v==='guard').length,study:vals.filter(v=>v==='study').length};
}
export function storyEffects(s){
 const r=storyReputation(s),e={};if(r.guard>=2)e.guardHp=r.guard>=4?4:2;
 if(r.study>=2)e.skillDiscount=1;if(r.study>=4)e.specialDiscount=1;return e;
}
