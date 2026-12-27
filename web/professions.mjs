// Profession ranks are independent of guild, combat class and previous recipes.
// Each practical exercise is credited only after a successful supervised craft.
export const PROFESSIONS={
 smithing:{name:'Кузнечное дело',icon:'⚒',ranks:['Новичок','Ученик','Подмастерье','Мастер горна'],
  stages:[
   {city:'harbor',npc:'smith',mentor:'Бран · Речная Гавань',title:'Железо для первого урока',desc:'Подготовь металл и передай его Брану. Он покажет, как выбрать руду и разжечь горн.',need:{ore:2}},
   {city:'harbor',npc:'smith',mentor:'Бран · Речная Гавань',title:'Первая закалка',desc:'Откуй стальной клинок при наставнике. Купленный или найденный клинок не засчитывается.',recipe:'sword'},
   {city:'iron',npc:'founder',mentor:'Дор · Железный Перевал',title:'Мастерская перевала',desc:'Используй новый рецепт и откуй горный нагрудник под надзором Дора.',recipe:'craft_plate'}
  ],recipes:['craft_plate','craft_blade']},
 herbalism:{name:'Алхимическое ремесло',icon:'⚗',ranks:['Новичок','Ученик','Подмастерье','Мастер настоев'],
  stages:[
   {city:'harbor',npc:'inn',mentor:'Оллен · Речная Гавань',title:'Травы для походной аптечки',desc:'Оллен учит готовить простые дорожные настои. Передай ему две лунные травы.',need:{herb:2}},
   {city:'harbor',npc:'inn',mentor:'Оллен · Речная Гавань',title:'Правильная пропорция',desc:'Приготовь лечебные зелья прямо у наставника. Старые запасы не считаются работой.',recipe:'potion'},
   {city:'glade',npc:'healer',mentor:'Веда · Серебряная Роща',title:'Лечение и восстановление',desc:'Свари настой родника по новому рецепту под руководством лекаря.',recipe:'craft_spring'}
  ],recipes:['craft_spring','craft_dawn_tonic']},
 runecraft:{name:'Рунное ремесло',icon:'◇',ranks:['Новичок','Ученик','Подмастерье','Мастер знаков'],
  stages:[
   {city:'harbor',npc:'scholar',mentor:'Лира · Речная Гавань',title:'Азбука печатей',desc:'Передай эссенцию тени Лире: она покажет, как хранить силу символов.',need:{essence:1}},
   {city:'harbor',npc:'scholar',mentor:'Лира · Речная Гавань',title:'Замкнутый узор',desc:'Собери амулет ветра на столе Лиры, совместив эссенцию с осколком печати.',recipe:'wind'},
   {city:'glade',npc:'oracle',mentor:'Сирин · Серебряная Роща',title:'Печать равновесия',desc:'Нанеси руны на оберег равновесия под наблюдением хранителя знаков.',recipe:'craft_balance'}
  ],recipes:['craft_balance','craft_sigil']}
};
export const PROFESSION_ITEMS={
 craft_plate:{name:'Нагрудник перевала',icon:'⬟',type:'armor',price:68,sellPrice:24,rarity:'rare',noBuy:true,def:7,hp:8,desc:'+7 защиты и +8 HP.',profession:'smithing',rank:2,minDepth:2},
 craft_blade:{name:'Горный клинок мастера',icon:'⚔',type:'weapon',price:115,sellPrice:39,rarity:'epic',noBuy:true,atk:14,def:1,desc:'+14 атаки и +1 защиты.',profession:'smithing',rank:3,minDepth:3},
 craft_spring:{name:'Настой родника',icon:'⚗',type:'consumable',price:28,sellPrice:8,rarity:'rare',noBuy:true,healHp:50,healMp:12,desc:'Восстанавливает 50 HP и 12 MP.',profession:'herbalism',rank:2,minDepth:3},
 craft_dawn_tonic:{name:'Настой рассвета',icon:'⚗',type:'consumable',price:44,sellPrice:12,rarity:'epic',noBuy:true,healHp:68,healMp:20,desc:'Восстанавливает 68 HP и 20 MP.',profession:'herbalism',rank:3,minDepth:3},
 craft_balance:{name:'Оберег равновесия',icon:'◇',type:'charm',price:74,sellPrice:23,rarity:'rare',noBuy:true,hp:10,mp:10,def:2,desc:'+10 HP, +10 MP, +2 защиты.',profession:'runecraft',rank:2,minDepth:3},
 craft_sigil:{name:'Печать мастера знаков',icon:'◈',type:'charm',price:108,sellPrice:34,rarity:'epic',noBuy:true,atk:3,mp:16,def:3,desc:'+3 атаки, +16 MP, +3 защиты.',profession:'runecraft',rank:3,minDepth:3}
};
export const PROFESSION_RECIPES=[
 {id:'craft_plate',count:1,need:{ore:5,essence:2}},
 {id:'craft_blade',count:1,need:{ore:6,essence:4,crystal:1}},
 {id:'craft_spring',count:2,need:{herb:3,essence:2}},
 {id:'craft_dawn_tonic',count:2,need:{herb:4,essence:3,crystal:1}},
 {id:'craft_balance',count:1,need:{essence:3,crystal:2}},
 {id:'craft_sigil',count:1,need:{essence:5,crystal:3}}
];
export const initialProfessions=()=>Object.fromEntries(Object.keys(PROFESSIONS).map(id=>[id,{rank:0,practice:false}]));
export function professionState(s,id){return s.professions?.[id]??{rank:0,practice:false}}
export function validProfessions(s,cities){
 const v=s.professions;
 if(!v||typeof v!=='object'||Array.isArray(v)||Object.keys(v).length!==Object.keys(PROFESSIONS).length)return false;
 return Object.entries(PROFESSIONS).every(([id,d])=>{
  const p=v[id];if(!Object.hasOwn(v,id)||!p||typeof p!=='object'||Array.isArray(p)||Object.keys(p).length!==2||!Number.isInteger(p.rank)||p.rank<0||p.rank>3||typeof p.practice!=='boolean'||p.practice&&![1,2].includes(p.rank))return false;
  return d.stages.slice(0,p.rank+(p.practice?1:0)).every(t=>s.depth>=cities[t.city].unlock);
 });
}
