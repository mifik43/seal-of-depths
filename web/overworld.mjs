/** Immutable regional geography and bounded harvest sites, shared by simulation and rendering. */
import {canOccupy,normalizeAngle} from './navigation.mjs';
const grid=rows=>rows.map(row=>Array.from(row,Number));
const W=35,H=25,roads=Array.from({length:H},(_,y)=>Array.from({length:W},(_,x)=>x>0&&y>0&&x<W-1&&y<H-1?1:0));
const roadSet=new Set(),key=(x,y)=>x+','+y;
function line(ax,ay,bx,by){
 const dx=Math.sign(bx-ax),dy=Math.sign(by-ay);let x=ax,y=ay;while(true){
  roadSet.add(key(x,y));if(x===bx&&y===by)break;x+=dx;y+=dy;
 }
}
line(4,21,8,21);line(8,21,8,3);line(8,15,31,15);line(31,15,31,6);line(8,8,15,8);line(15,8,15,5);line(31,15,31,21);line(31,21,28,21);
const blocks=[[1,1,6,6],[1,9,5,14],[12,2,14,4],[17,2,25,6],[18,8,24,11],[11,10,14,13],[25,3,28,8],[33,1,33,13],[13,17,18,22],[22,18,26,23],[2,16,5,18],[10,23,20,23]];
for(const [x0,y0,x1,y1] of blocks)for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++)if(!roadSet.has(key(x,y)))roads[y][x]=0;
const caveNorth=grid([
'0000000000000',
'0111111111110',
'0110001000110',
'0110001000110',
'0111111111110',
'0100011100010',
'0111111111110',
'0100111110010',
'0111111111110',
'0111111111110',
'0000000000000']);
const caveSouth=grid([
'0000000000000',
'0111111111110',
'0100111110010',
'0111111111110',
'0110001000110',
'0110001000110',
'0111111111110',
'0110001111110',
'0111111111110',
'0111111111110',
'0000000000000']);
// A portal remains an approachable interaction tile; the entrance itself is the
// adjacent solid wall face. Road walls are placed outside the marked routes.
export const PORTAL_WALLS=Object.freeze({
 gate:Object.freeze({dx:0,dy:1}), 'iron-gate':Object.freeze({dx:0,dy:1}), 'glade-gate':Object.freeze({dx:0,dy:1}),
 'road-harbor':Object.freeze({dx:-1,dy:0}), 'road-iron':Object.freeze({dx:0,dy:-1}),
 'road-glade':Object.freeze({dx:0,dy:-1}), 'road-north-mine':Object.freeze({dx:0,dy:-1}),
 'road-south-mine':Object.freeze({dx:-1,dy:0}), 'north-exit':Object.freeze({dx:0,dy:1}), 'south-exit':Object.freeze({dx:0,dy:1})
});
export function portalWall(n){const a=n&&PORTAL_WALLS[n.id];return a?{x:n.x+a.dx,y:n.y+a.dy,...a}:null}
const portal=(id,name,x,y,target,entry,color='#c1a477',role='Дорога')=>({id,name,x,y,target,entry,kind:'portal',icon:'▣',color,role,line:'Отсюда можно пройти дальше по дороге.'});
const gather=(id,name,x,y,item,count,zone)=>({id,name,x,y,item,count,zone,kind:item==='herb'?'herb':'ore',role:item==='herb'?'Сбор трав':'Добыча руды',icon:item==='herb'?'❧':'◆',color:item==='herb'?'#9cc88e':'#c7c2a8',line:item==='herb'?'Лунная трава растёт у дороги.':'В глубине скалы видна железная жила.'});
export const CITY_EXITS=Object.freeze({
 harbor:portal('gate','Ворота гавани',7,12,'roads','road-harbor'),
 iron:portal('iron-gate','Караванные ворота',8,13,'roads','road-iron'),
 glade:portal('glade-gate','Лесные ворота',8,13,'roads','road-glade')
});
const roadNodes=[
 portal('road-harbor','Речная Гавань',4,21,'harbor','harbor','#bd9a65','Городские ворота'),
 portal('road-iron','Железный Перевал',8,3,'iron','iron','#bd9a65','Городские ворота'),
 portal('road-glade','Серебряная Роща',31,6,'glade','glade','#b6cba8','Городские ворота'),
 portal('road-north-mine','Северный рудник',15,5,'north-mine','north-mine','#a7adb3','Вход в пещеру'),
 portal('road-south-mine','Медвежья штольня',28,21,'south-mine','south-mine','#a7adb3','Вход в пещеру'),
 gather('herb-bank','Лунная трава на берегу',10,18,'herb',1,'roads'),
 gather('herb-crossroads','Лунная трава у перекрёстка',20,15,'herb',1,'roads'),
 gather('herb-glade','Лунная трава у рощи',30,12,'herb',1,'roads')
];
// Short retaining walls for road entrances, keeping the approach and road cells open.
for(const n of roadNodes.filter(n=>n.kind==='portal')){
 const wall=portalWall(n);
 for(let i=-1;i<=1;i++){const x=wall.x+i*wall.dy,y=wall.y+i*wall.dx;if(!roadSet.has(key(x,y))&&roads[y]?.[x]!==undefined&&!roadNodes.some(o=>o.x===x&&o.y===y))roads[y][x]=0}
}
const northNodes=[
 portal('north-exit','Выход к перевалу',6,9,'roads','road-north-mine','#c4af86','Выход'),
 gather('north-vein','Железная жила',2,1,'ore',2,'north-mine'),
 gather('north-vein-east','Восточная рудная жила',10,4,'ore',1,'north-mine')
];
const southNodes=[
 portal('south-exit','Выход на дорогу',6,9,'roads','road-south-mine','#c4af86','Выход'),
 gather('south-vein','Руда в глубине штольни',10,1,'ore',2,'south-mine')
];
const roadGrid=roads.map((r,y)=>r.map((_,x)=>roadSet.has(key(x,y))));
const out={name:'Караванные земли',tiles:roads,npcs:roadNodes,roadSet,roadGrid,terrain:'roads',colors:['#596c4c','#62795a','#667b54','#7e8871'],sky:['#397b9c','#a0d4db','#f2d8a1'],hill:'#819b83',roof:['#66775e'],ground:[111,142,88],wood:false};
const caveTheme={terrain:'mine',colors:['#5c6872','#64605a','#757578','#6c6862'],sky:['#0d161c','#1d2b31','#39413d'],hill:'#243036',roof:['#50535a'],ground:[79,75,64],wood:false};
export const OUTLAND_ZONES=Object.freeze({
 roads:out,
 'north-mine':{...caveTheme,name:'Северный рудник',tiles:caveNorth,npcs:northNodes,spawn:{x:6.5,y:8.5,angle:Math.PI*1.5,pitch:0}},
 'south-mine':{...caveTheme,name:'Медвежья штольня',tiles:caveSouth,npcs:southNodes,spawn:{x:6.5,y:8.5,angle:Math.PI*1.5,pitch:0}}
});
export const WORLD_RESOURCES=Object.freeze(Object.fromEntries([...roadNodes,...northNodes,...southNodes].filter(n=>n.item).map(n=>[n.id,Object.freeze(n)])));
export const isOutland=id=>typeof id==='string'&&Object.hasOwn(OUTLAND_ZONES,id);
export function outlandSpawn(zone,entry='road-harbor'){
 if(zone!=='roads')return {...OUTLAND_ZONES[zone]?.spawn};
 const n=roadNodes.find(n=>n.id===entry&&n.kind==='portal')||roadNodes[0],choices=[[0,-1],[1,0],[0,1],[-1,0]],d=choices.find(([dx,dy])=>roadGrid[n.y+dy]?.[n.x+dx]&&canOccupy(roads,n.x+dx+.5,n.y+dy+.5))||choices.find(([dx,dy])=>canOccupy(roads,n.x+dx+.5,n.y+dy+.5))||[0,0];
 return {x:n.x+d[0]+.5,y:n.y+d[1]+.5,angle:normalizeAngle(Math.atan2(d[1],d[0])),pitch:0};
}
export function zonePortal(zone,id){if(isOutland(zone))return OUTLAND_ZONES[zone].npcs.find(n=>n.kind==='portal'&&n.id===id)||null;const n=typeof zone==='string'&&Object.hasOwn(CITY_EXITS,zone)?CITY_EXITS[zone]:null;return n?.id===id?n:null}
export const nearWorldNode=(p,n)=>!!p&&!!n&&Number.isFinite(p.x)&&Number.isFinite(p.y)&&Math.hypot(n.x+.5-p.x,n.y+.5-p.y)<=1.35;
export function defaultWorldState(city='harbor'){return {zone:city,entry:city,harvest:{}}}
export function validWorldState(state,depth,cityUnlocked){
 if(!state||typeof state!=='object'||Array.isArray(state)||Object.keys(state).length!==3||typeof state.zone!=='string'||typeof state.entry!=='string'||!state.harvest||typeof state.harvest!=='object'||Array.isArray(state.harvest))return false;
 if(Object.hasOwn(CITY_EXITS,state.zone)){if(state.entry!==state.zone||!cityUnlocked(state.zone))return false}
 else if(state.zone==='roads'){const p=zonePortal('roads',state.entry);if(!p||Object.hasOwn(CITY_EXITS,p.target)&&!cityUnlocked(p.target))return false}
 else if(isOutland(state.zone)){if(state.entry!==state.zone)return false}
 else return false;
 const entries=Object.entries(state.harvest);
 return entries.length<=Object.keys(WORLD_RESOURCES).length&&entries.every(([id,d])=>Object.hasOwn(WORLD_RESOURCES,id)&&Number.isInteger(d)&&d>=1&&d<=depth);
}
