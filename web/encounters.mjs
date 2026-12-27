/** Deterministic encounter patterns based on immutable monster names. No
 * extra random calls or changes to seeded floor placement. */
const move=(period,name,power,{effect=null,damageTaken=100,phase=false}={})=>Object.freeze({period,name,power,effect,damageTaken,phase});
const profile=(style,description,special)=>Object.freeze({style,description,special});
export const MONSTER_PROFILES=Object.freeze({
 'Скелет':profile('Страж','Прикрывает кости щитом; не трать сильный удар на защиту.',move(3,'Костяной заслон',.7,{damageTaken:65})),
 'Крысолов':profile('Налётчик','Быстрый выпад может открыть кровоточащую рану.',move(3,'Быстрый выпад',1.4,{effect:'bleed'})),
 'Пещерная слизь':profile('Отравитель','На третьем ходе выплёскивает едкую слизь.',move(3,'Едкая слизь',1.12,{effect:'poison'})),
 'Грибной страж':profile('Страж','Защитный слой спор снижает входящий удар.',move(3,'Панцирь спор',.8,{damageTaken:68})),
 'Ядовитый паук':profile('Отравитель','Ядовитый укус на каждом третьем ходе.',move(3,'Ядовитый укус',1.4,{effect:'poison'})),
 'Троглодит':profile('Громила','Тяжёлый замах ослабляет защиту героя.',move(3,'Каменный кулак',1.35,{effect:'shaken'})),
 'Обсидиановый рыцарь':profile('Страж','Укрывается панцирем и отвечает слабее.',move(3,'Обсидиановый щит',.75,{damageTaken:62})),
 'Теневой бес':profile('Налётчик','Тень сбивает точность и ослабляет героя.',move(3,'Теневой выпад',1.4,{effect:'shaken'})),
 'Огненный элементаль':profile('Стихия','Огненные всплески оставляют ожог.',move(3,'Язык пламени',1.2,{effect:'burn'})),
 'Ледяной голем':profile('Страж','Ледяная броня сильно смягчает удар.',move(3,'Ледяной панцирь',.78,{damageTaken:62})),
 'Снежный волк':profile('Налётчик','Клыки вызывают кровотечение.',move(3,'Разрывающий укус',1.4,{effect:'bleed'})),
 'Призрак инея':profile('Стихия','Леденящий холод ослабляет следующую атаку.',move(3,'Морозное дыхание',1.18,{effect:'chill'})),
 'Страж кузни':profile('Страж','Поднимает раскалённый щит.',move(3,'Раскалённый заслон',.75,{damageTaken:65})),
 'Пепельный зверь':profile('Налётчик','Пепельный коготь оставляет рану.',move(3,'Пепельный бросок',1.4,{effect:'bleed'})),
 'Магмовая слизь':profile('Стихия','Брызги магмы оставляют ожог.',move(3,'Брызги магмы',1.2,{effect:'burn'})),
 'Рыцарь бездны':profile('Страж','На третьем ходе закрывается тёмной бронёй.',move(3,'Броня бездны',.78,{damageTaken:60})),
 'Разломный охотник':profile('Налётчик','Метка разлома делает следующий удар опаснее.',move(3,'Метка разлома',1.4,{effect:'shaken'})),
 'Эхо пустоты':profile('Стихия','Пустота забирает силу удара.',move(3,'Голос бездны',1.18,{effect:'chill'})),
 'Рыцарь из склепа':profile('Элитный страж','На чётном ходе наносит мощный удар, вызывающий кровотечение.',move(2,'Размашистый удар элиты',1.55,{effect:'bleed'})),
 'Споровый исполин':profile('Элитный отравитель','На чётном ходе выпускает ядовитые споры.',move(2,'Ядовитое облако',1.55,{effect:'poison'})),
 'Обсидиановый дозорный':profile('Элитный громила','Удар тяжёлого оружия ошеломляет.',move(2,'Удар обсидиана',1.55,{effect:'shaken'})),
 'Страж ледника':profile('Элитная стихия','Повторяющийся морозный удар охлаждает героя.',move(2,'Морозный удар',1.55,{effect:'chill'})),
 'Пламенный кузнец':profile('Элитная стихия','Удар молота оставляет ожог.',move(2,'Удар раскалённого молота',1.55,{effect:'burn'})),
 'Страж вечности':profile('Элитный громила','Удар разлома ослабляет защиту.',move(2,'Размашистый удар вечности',1.55,{effect:'shaken'})),
 'Костяной король':profile('Страж печати','Каждый третий ход готовит мощный удар. Ниже половины здоровья может расколоть защиту.',move(3,'Мощный удар',1.8,{effect:'shaken',phase:true})),
 'Королева спор':profile('Матка спор','Каждый третий ход выбрасывает ядовитые споры.',move(3,'Споровая буря',1.8,{effect:'poison'})),
 'Теневой дракон':profile('Древний дракон','Третий ход — удар когтей, вызывающий кровотечение.',move(3,'Когти дракона',1.8,{effect:'bleed'})),
 'Ледяной великан':profile('Титан льда','Каждый третий ход обрушивает лёд и ослабляет атаку холодом.',move(3,'Ледяной обвал',2,{effect:'chill'})),
 'Феникс пепла':profile('Дух пламени','Каждый второй ход обжигает огненной волной.',move(2,'Огненная волна',1.65,{effect:'burn'})),
 'Владыка разлома':profile('Владыка бездны','Разрыв каждые три хода. Ниже половины HP атака становится сильнее.',move(3,'Разрыв пространства',1.9,{effect:'shaken'}))
});
const fallback=profile('Противник','Обычные удары.',move(3,'Мощный удар',1.25));
export const monsterProfile=o=>o&&Object.hasOwn(MONSTER_PROFILES,o.name)?MONSTER_PROFILES[o.name]:fallback;
export function encounterIntent(o){
 const next=(Number.isInteger(o?.turn)?o.turn:0)+1,p=monsterProfile(o),m=p.special,phase=o?.hp<o?.maxHp/2;
 if(next%m.period===0)return {name:m.name,power:o.name==='Владыка разлома'&&phase?2.3:m.power,damageTaken:m.damageTaken,effect:m.phase&&!phase?null:m.effect};
 return {name:'Обычная атака',power:1,damageTaken:100,effect:null};
}
export const CONDITIONS=Object.freeze({
 poison:Object.freeze({name:'Яд',icon:'☠',turns:2,description:'Теряешь немного HP после каждого завершённого хода.'}),
 bleed:Object.freeze({name:'Кровотечение',icon:'♦',turns:2,description:'Теряешь немного HP после каждого завершённого хода.'}),
 burn:Object.freeze({name:'Ожог',icon:'♨',turns:2,description:'Теряешь HP после каждого завершённого хода.'}),
 chill:Object.freeze({name:'Оцепенение',icon:'❄',turns:2,description:'Урон героя на 15% меньше.'}),
 shaken:Object.freeze({name:'Ошеломление',icon:'✦',turns:2,description:'Входящий урон на 15% выше.'})
});
export function validConditions(value,combat){
 return !!value&&typeof value==='object'&&!Array.isArray(value)&&Object.entries(value).every(([id,n])=>Object.hasOwn(CONDITIONS,id)&&Number.isInteger(n)&&n>=1&&n<=CONDITIONS[id].turns)&&(!Object.keys(value).length||!!combat);
}
export function activeConditions(s){return Object.entries(s?.conditions||{}).filter(([id,n])=>Object.hasOwn(CONDITIONS,id)&&Number.isInteger(n)&&n>0).map(([id,left])=>({id,left,...CONDITIONS[id]}))}
export const conditionOutgoing=s=>s.conditions?.chill?85:100;
export const conditionIncoming=s=>s.conditions?.shaken?115:100;
export function conditionDamage(s,id){return id==='burn'?2+Math.floor(s.depth/2):id==='poison'||id==='bleed'?1+Math.floor(s.depth/2):0}
export function conditionTickAmount(s,maxHp,old=activeConditions(s),removed=new Set()){
 const total=old.filter(v=>!removed.has(v.id)&&s.conditions?.[v.id]).reduce((sum,v)=>sum+conditionDamage(s,v.id),0);
 return Math.max(0,Math.min(s.hp-1,Math.max(1,Math.floor(maxHp*.08)),total));
}
