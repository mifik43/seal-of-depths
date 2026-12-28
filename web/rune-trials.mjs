/** A puzzle is a deterministic SIDE quest on an existing floor. No new map
 * objects or RNG calls change the seeded maze/patrols. The browser may know
 * the rules, but the public UI only shows clues from resolved secrets. */
const rune=(id,name,glyph,color)=>Object.freeze({id,name,glyph,color});
const scheme=(title,runes,flavor)=>Object.freeze({title,runes:Object.freeze(runes),flavor});
export const RUNE_TRIALS=Object.freeze([
 scheme('Завет хранителей',[rune('bone','Кость','ᛒ','#ded2b1'),rune('crown','Корона','♛','#e9c47d'),rune('flame','Пламя','ᛋ','#ed9b78'),rune('gate','Врата','ᚦ','#9ed1dd')],'Погребальные хранители спрятали в алтаре дар тому, кто вспомнит порядок обета.'),
 scheme('Тайна грибного круга',[rune('root','Корень','ᛟ','#b6d59c'),rune('spore','Спора','✺','#e9c791'),rune('dew','Роса','◆','#a0d8f1'),rune('leaf','Лист','❧','#8cceaa')],'В корнях древней грибницы отзываются четыре знака, но один из них ложный.'),
 scheme('Договор обсидиана',[rune('scale','Чешуя','◇','#cda4e2'),rune('wing','Крыло','ᚷ','#bcaedf'),rune('eye','Око','◉','#ebc184'),rune('star','Звезда','✦','#96cce1')],'Из глубины чёрного камня выступают знаки договора между смертными и драконом.'),
 scheme('Клятва зимнего дозора',[rune('ice','Лёд','❄','#b7dcf6'),rune('wolf','Волк','ᚹ','#c6d5df'),rune('dawn','Рассвет','☀','#edc58b'),rune('shield','Щит','⬟','#a2ccda')],'Великан оставил на алтаре память о карауле, который не покинул стены зимой.'),
 scheme('Рождение звезды',[rune('anvil','Наковальня','⚒','#ced5d6'),rune('ember','Уголь','♨','#e7a075'),rune('sun','Солнце','☀','#ebc97e'),rune('ash','Пепел','ᛉ','#bab4c8')],'Кузнецы записали последовательность ритуала перед первым разжиганием великого горна.'),
 scheme('Последняя печать',[rune('void','Пустота','◈','#c3aae8'),rune('echo','Эхо','ᛖ','#a5d6e5'),rune('light','Свет','✦','#edd99b'),rune('memory','Память','ᛗ','#c5c6e8')],'Последний свидетель оставил три истинных символа, чтобы никто не повторил его ошибку.')
]);
export const CLUE_SOURCES=Object.freeze(['inscription','reliquary','echo']);
export const RUNE_REWARDS=Object.freeze(['treasure','wisdom']);
/** Independent integer mix; deterministic across browser and server. */
function shuffle(seed,depth){
 let x=(seed^Math.imul(depth,0x9e3779b1)^0x85ebca6b)>>>0;
 const a=[0,1,2,3];
 for(let i=3;i>0;i--){x=(Math.imul(x^x>>>16,0x45d9f3b)+0x9e3779b9)>>>0;const j=x%(i+1);[a[i],a[j]]=[a[j],a[i]]}
 return a;
}
export function trialDefinition(seed,depth){
 if(!Number.isInteger(depth)||depth<1||depth>RUNE_TRIALS.length)return null;
 const def=RUNE_TRIALS[depth-1],order=shuffle(seed,depth).map(i=>def.runes[i]),[a,b,c,ignored]=order;
 const name=r=>r.glyph+' «'+r.name+'»';
 let first,second,eliminate;
 if(depth===1||depth===2){first=name(a)+' зажигают раньше '+name(b)+'.';second=name(b)+' предшествует '+name(c)+'.';eliminate=name(ignored)+' вырезан для обмана, не зажигай его.'}
 else if(depth===3||depth===4){first=name(a)+' стоит непосредственно перед '+name(b)+'.';second='Последним должен зажечься '+name(c)+'.';eliminate=name(ignored)+' не участвовал в обете.'}
 else {first=name(c)+' не может гореть, пока не зажжён '+name(b)+'.';second='Начало ритуала не у '+name(b)+': первым горит '+name(a)+'.';eliminate=name(ignored)+' — знак ложного пути.'}
 return {def,answer:[a.id,b.id,c.id],clues:{inscription:first,reliquary:second,echo:eliminate}};
}
export function runeRecord(s,depth=s.depth){return s.runeTrials?.[depth]||{mistakes:0,solved:false,reward:null}}
export const clueCount=(s,depth)=>CLUE_SOURCES.filter(id=>!!s.secrets?.[depth+':'+id]).length;
export function runeRewards(depth){
 return {
  treasure:{name:'Сокровища',desc:'Золото и материалы для экипировки.',gold:22+depth*7,xp:8+depth,items:depth>=4?{crystal:1,sunsteel:1}:{crystal:1,ore:2}},
  wisdom:{name:'Знания',desc:'Больше опыта и магических припасов.',gold:6+depth,xp:24+depth*5,items:depth>=4?{essence:3,greater:1}:{essence:2,ether:1}}
 }
}
export function runeStatus(s,depth=s.depth){
 const v=trialDefinition(s.seed,depth);if(!v||depth>s.depth)return null;
 const rec=runeRecord(s,depth),count=clueCount(s,depth);
 return {depth,title:v.def.title,flavor:v.def.flavor,runes:v.def.runes,
  clues:CLUE_SOURCES.map(id=>({id,text:s.secrets?.[depth+':'+id]?v.clues[id]:null})),
  count,record:{...rec},locked:!rec.solved&&rec.mistakes>=3,rewards:runeRewards(depth)};
}
export function answerValid(s,sequence){
 const v=trialDefinition(s.seed,s.depth);return !!v&&Array.isArray(sequence)&&sequence.length===3&&new Set(sequence).size===3&&sequence.every(id=>typeof id==='string'&&v.def.runes.some(r=>r.id===id));
}
export function answerCorrect(s,sequence){
 return answerValid(s,sequence)&&trialDefinition(s.seed,s.depth).answer.every((id,i)=>sequence[i]===id);
}
export function validRuneTrials(s){
 const v=s.runeTrials;if(!v||typeof v!=='object'||Array.isArray(v)||Object.keys(v).length>6)return false;
 return Object.entries(v).every(([d,r])=>/^([1-6])$/.test(d)&&Number(d)<=s.depth&&clueCount(s,Number(d))===3&&
  r&&typeof r==='object'&&!Array.isArray(r)&&Object.keys(r).length===3&&Object.hasOwn(r,'mistakes')&&Object.hasOwn(r,'solved')&&Object.hasOwn(r,'reward')&&Number.isInteger(r.mistakes)&&r.mistakes>=0&&r.mistakes<=3&&typeof r.solved==='boolean'&&
  (r.solved?r.mistakes===0&&(r.reward===null||RUNE_REWARDS.includes(r.reward)):r.reward===null));
}

/** Visible lock signal on the actual altar, never a hidden clue location. */
export function altarRuneSignal(s){
 const r=runeRecord(s);if(r.reward)return null;
 if(r.solved)return 'open';
 return clueCount(s,s.depth)===3&&r.mistakes<3?'ready':null;
}
