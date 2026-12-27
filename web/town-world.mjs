import {CITY_PROP_DIMENSIONS,propContains,drawTownProp} from './town-props3d.mjs';
import {canOccupy} from './navigation.mjs';
import {CITY_EXITS,OUTLAND_ZONES,isOutland,outlandSpawn,portalWall} from './overworld.mjs';
import {terrainGround,terrainWall,mineCeiling,distantTerrain,outlandProps} from './overworld-render.mjs';
import {castRay} from './view.mjs';
import {drawTownBuilding,outlandImage,drawPortalWallColumn} from './town-architecture.mjs';
import {townCharacter} from './town-assets.mjs';
import {materialCanvas,materialPixels,characterImage} from './materials.mjs';
export const TOWN_NAME='Речная Гавань';
export const TOWN_TILES=[
'000000000000000',
'011111111111110',
'011000111000110',
'011000111000110',
'011000111000110',
'011111111111110',
'011111111111110',
'011110001111110',
'011110001111110',
'011111111111110',
'011000111000110',
'011000111000110',
'011111111111110',
'000000000000000'
].map(r=>Array.from(r,Number));
export const TOWN_NPCS=[
 {id:'captain',name:'Радан, капитан',role:'Орден Фонаря',icon:'⚔',x:3,y:5,color:'#bc7258',line:'За городскими воротами тьма растёт. Нам нужны люди, готовые защитить путников.'},
 {id:'scholar',name:'Лира, летописец',role:'Союз Картографов',icon:'◇',x:11,y:5,color:'#80a9d0',line:'Каждая забытая тропа возвращает нам часть истории. Принеси мне вести из глубин.'},
 {id:'smith',name:'Бран, кузнец',role:'Гильдия Горна',icon:'⚒',x:10,y:9,color:'#cb9250',line:'Печати оставили странные металлы. В хороших руках они сильнее любого проклятия.'},
 {id:'merchant',name:'Мира, торговка',role:'Рыночная площадь',icon:'◉',x:4,y:9,color:'#80bb95',line:'Зелья, железо, оружие! Возвращайся с честной добычей — всегда договоримся.'},
 {id:'inn',name:'Оллен, трактирщик',role:'Таверна «Янтарь»',icon:'♨',x:7,y:3,color:'#a997c9',line:'Город помнит имена героев. Поешь, переведи дыхание и узнай, о чём говорят путники.'},
 {id:'gate',name:'Ворота подземелий',role:'Дорога к печатям',icon:'▣',x:7,y:12,color:'#d4b775',line:'Путь назад ведёт к твоему последнему безопасному месту. Городские решения сохранятся.'}
];
const grid=rows=>rows.map(r=>Array.from(r,Number));
const ironTiles=grid([
'00000000000000000',
'01111111111111110',
'01000111111000110',
'01000110011000110',
'01111110011111110',
'01111111111111110',
'01100011110001110',
'01100011110001110',
'01111111111111110',
'01111110011111110',
'01100010010001110',
'01100010010001110',
'01111111111111110',
'01111111111111110',
'00000000000000000']);
const gladeTiles=grid([
'00000000000000000',
'01111111111111110',
'01110011111001110',
'01110011111001110',
'01111111111111110',
'01001111111100110',
'01001110111100110',
'01111110111111110',
'01111111111111110',
'01100111111001110',
'01100111111001110',
'01111111111111110',
'01000111111000110',
'01111111111111110',
'00000000000000000']);
const ironNPCs=[
 {id:'marshal',name:'Эрд, маршал',role:'Зал дозоров',icon:'⚔',x:3,y:5,color:'#ad574a',line:'Перевал устоял перед лавинами, но тени не знают зимы. Помоги нашим дозорам.'},
 {id:'founder',name:'Дор, мастер горна',role:'Каменный горн',icon:'⚒',x:13,y:8,color:'#ba884b',service:'smith',line:'Настоящий металл помнит тепло рук. Нам нужны материалы для восстановления ворот.'},
 {id:'caravan',name:'Аша, караванщица',role:'Караванный двор',icon:'◉',x:2,y:8,color:'#b7a16b',service:'merchant',line:'Я вожу припасы через скалы, пока дороги открыты. Запасись, если спускаешься глубже.'},
 {id:'iron-inn',name:'Торв, хозяин очага',role:'Таверна «У Скалы»',icon:'♨',x:12,y:5,color:'#a58b6a',service:'inn',line:'Горный ветер не прощает усталости. Согрейся возле горна.'},
 {id:'sentry',name:'Нива, дозорная',role:'Сторожевая площадка',icon:'⬟',x:8,y:5,color:'#6e869f',line:'Стражи следят за дорогой. Сначала поговори с маршалом, он знает больше.'},
 {id:'iron-gate',name:'Караванные ворота',role:'Путь к подземелью',icon:'▣',x:8,y:13,color:'#d4b775',service:'gate',line:'За воротами путь обратно к твоей безопасной точке.'}
];
const gladeNPCs=[
 {id:'healer',name:'Веда, лекарь',role:'Дом целителей',icon:'✚',x:2,y:4,color:'#7faa85',line:'Снадобья нужны всем путникам. Лунная трава поможет тем, кто сам не вернулся из глубин.'},
 {id:'oracle',name:'Сирин, хранитель знаков',role:'Зал сказителей',icon:'◇',x:8,y:2,color:'#8ca7c6',line:'Печати не просто двери. Принеси истории, услышанные в глубинах, чтобы мы их сохранили.'},
 {id:'glade-merchant',name:'Лея, торговка',role:'Серебряный рынок',icon:'◉',x:13,y:8,color:'#b3a56e',service:'merchant',line:'Всякий товар имеет историю. Даже обычная фляга иногда спасает героя.'},
 {id:'gardener',name:'Морен, садовник',role:'Сад источника',icon:'❧',x:8,y:8,color:'#86a56b',line:'Деревья помнят тех, кто жил до нас. У источника всегда тихо.'},
 {id:'glade-inn',name:'Энна, хозяйка дома',role:'Тихий приют',icon:'♨',x:12,y:4,color:'#ad93bb',service:'inn',line:'Здесь никто не должен спать на камне. Садись к фонарям.'},
 {id:'glade-gate',name:'Лесные ворота',role:'Дорога к печатям',icon:'▣',x:8,y:13,color:'#c4d2a5',service:'gate',line:'Береги найденные истории. Здесь можно вернуться к прежнему костру или лестнице.'}
];
const baseColors=['#b5a080','#c4af89','#a3a99a','#bf9a76','#a9a18b'];
export const TOWN_WORLDS={
 harbor:{name:TOWN_NAME,tiles:TOWN_TILES,npcs:TOWN_NPCS,spawn:{x:7.5,y:11.5,angle:Math.PI*1.5,pitch:0},colors:baseColors,sky:['#487e9b','#a0c4ca','#e8c793'],hill:'#7f9991',roof:['#864f3b','#5d665f','#895b47'],ground:[149,132,103],wood:true},
 iron:{name:'Железный Перевал',tiles:ironTiles,npcs:ironNPCs,spawn:{x:8.5,y:12.5,angle:0,pitch:0},colors:['#adb9b8','#969d9c','#c3b9ab','#9aa4aa','#a0a9ae'],sky:['#304e71','#829db3','#c4cbd0'],hill:'#536b7d',roof:['#545d67','#6a4e47','#747e81'],ground:[130,139,145],wood:false},
 glade:{name:'Серебряная Роща',tiles:gladeTiles,npcs:gladeNPCs,spawn:{x:8.5,y:12.5,angle:Math.PI*1.5,pitch:0},colors:['#a1b297','#d0cbac','#acb99a','#9ba58c','#e3cfa3'],sky:['#5c8f86','#aacca3','#e7e2a4'],hill:'#678f69',roof:['#577353','#526d46','#936b4a'],ground:[126,145,99],wood:true}
};
export const townWorld=(city='harbor')=>Object.hasOwn(TOWN_WORLDS,city)?TOWN_WORLDS[city]:isOutland(city)?OUTLAND_ZONES[city]:TOWN_WORLDS.harbor;
export const townSpawn=(city='harbor',entry)=>isOutland(city)?outlandSpawn(city,entry):({...townWorld(city).spawn});
export function nearNPC(p,n){return Math.hypot(n.x+.5-p.x,n.y+.5-p.y)<=1.35}
export function nearestNPC(p,city='harbor'){return townWorld(city).npcs.filter(n=>nearNPC(p,n)).sort((a,b)=>Math.hypot(a.x+.5-p.x,a.y+.5-p.y)-Math.hypot(b.x+.5-p.x,b.y+.5-p.y))[0]||null}
function segmentClear(city,a,b){
 const count=Math.max(1,Math.ceil(Math.hypot(a.x-b.x,a.y-b.y)/.08));
 for(let i=0;i<=count;i++){const t=i/count;if(!townCanOccupy(city,a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t))return false}
 return true;
}
export function townPath(p,target,city='harbor'){
 const world=townWorld(city);if(!world.npcs.includes(target)&&!world.npcs.some(n=>n.id===target.id&&n.x===target.x&&n.y===target.y))return [];
 if(!townCanOccupy(city,p.x,p.y))return [];
 const start=[Math.floor(p.x),Math.floor(p.y)],dest=[target.x,target.y],key=(x,y)=>x+','+y,center=(x,y)=>({x:x+.5,y:y+.5}),dirs=[[1,0],[-1,0],[0,1],[0,-1]],q=[],seen=new Map();
 // If the player stopped on the edge of a prop's occupied tile, its centre
 // may be blocked. Seed only centres that the actual pose can reach safely.
 for(const [dx,dy] of [[0,0],...dirs]){const x=start[0]+dx,y=start[1]+dy;if(segmentClear(city,p,center(x,y))){q.push([x,y]);seen.set(key(x,y),null);if(dx===0&&dy===0)break}}
 for(let i=0;i<q.length;i++){const [x,y]=q[i];if(x===dest[0]&&y===dest[1]){let out=[],cur=key(x,y);while(cur!==null){let [cx,cy]=cur.split(',').map(Number);out.push(center(cx,cy));cur=seen.get(cur)}return out.reverse()}
  for(const [dx,dy] of dirs){let nx=x+dx,ny=y+dy,k=key(nx,ny);if(!seen.has(k)&&segmentClear(city,center(x,y),center(nx,ny))){seen.set(k,key(x,y));q.push([nx,ny])}}
 }
 return [];
}
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));

const shade=(hex,k)=>{let n=parseInt(hex.slice(1),16);return 'rgb('+[16,8,0].map(shift=>Math.round(((n>>shift)&255)*k)).join(',')+')'};
const hash=(x,y)=>((Math.imul(x+17,73856093)^Math.imul(y+11,19349663))>>>0);
function polygon(c,points,color){c.beginPath();points.forEach(([x,y],i)=>i?c.lineTo(x,y):c.moveTo(x,y));c.closePath();c.fillStyle=color;c.fill()}
const props=[
 {id:'tree-west',kind:'tree',wx:1.28,wy:5.25,color:'#426b4c'},
 {id:'tree-east',kind:'tree',wx:13.72,wy:5.25,color:'#41674c'},
 {id:'tree-south',kind:'tree',wx:2.33,wy:11.6,color:'#4b744d'},
 {id:'lantern-north',kind:'lantern',wx:6.25,wy:5.22,color:'#c4a06b'},
 {id:'lantern-south',kind:'lantern',wx:8.75,wy:9.75,color:'#c4a06b'},
 {id:'fountain',kind:'fountain',wx:7.5,wy:5.5,color:'#7ea8a4'},
 {id:'market-cart',kind:'cart',wx:2.5,wy:9.5,color:'#b9905c'}
];
const regionalProps={
 harbor:props,
 iron:[{id:'iron-banner-west',kind:'banner',wx:2.2,wy:5.25,color:'#a95448'},{id:'iron-banner-east',kind:'banner',wx:14.5,wy:8.25,color:'#a95448'},{id:'iron-lantern',kind:'lantern',wx:7.25,wy:5.7,color:'#b9b3a7'},{id:'iron-cart',kind:'cart',wx:5.5,wy:12.5,color:'#b9905c'},{id:'iron-brazier',kind:'brazier',wx:9.5,wy:8.5,color:'#e6ab55'}],
 glade:[{id:'glade-tree-n',kind:'tree',wx:6.25,wy:3.6,color:'#62955e'},{id:'glade-tree-s',kind:'tree',wx:8.2,wy:11.7,color:'#62955e'},{id:'glade-tree-east',kind:'tree',wx:14.5,wy:8.3,color:'#62955e'},{id:'glade-light',kind:'lantern',wx:5.25,wy:8.4,color:'#d8e6db'},{id:'glade-spring',kind:'fountain',wx:10.5,wy:8.5,color:'#88c7ce'},{id:'glade-banner',kind:'banner',wx:12.4,wy:4.7,color:'#6e9a80'}]
};
export function fountainProximity(p,city){return Math.max(0,...(regionalProps[city]||[]).filter(n=>n.kind==='fountain').map(n=>Math.max(0,1-Math.hypot(n.wx-p.x,n.wy-p.y)/6)**2))}
export const townProps=(city='harbor')=>outlandProps[city]||regionalProps[city]||props;
export function townCanOccupy(city,x,y,r=.17){return canOccupy(townWorld(city).tiles,x,y,r)&&!townProps(city).some(n=>propContains(n,x,y,r))}
function gateForRay(gates,r,p){
 return gates.find(({wall})=>wall.x===r.x&&wall.y===r.y&&r.side===(wall.dx?0:1)&&(wall.dx>0?p.x<wall.x:wall.dx<0?p.x>wall.x+1:wall.dy>0?p.y<wall.y:p.y>wall.y+1));
}
const sprites=new Map();
function person(n){const original=townCharacter(n.id)||characterImage(n.id)||outlandImage(n);if(original)return original;if(sprites.has(n.id))return sprites.get(n.id);const c=document.createElement('canvas');c.width=128;c.height=192;let g=c.getContext('2d');g.shadowBlur=0;g.fillStyle='#182a2e66';g.beginPath();g.ellipse(64,178,38,10,0,0,Math.PI*2);g.fill();if(n.kind==='tree'){g.fillStyle='#594731';g.fillRect(58,74,14,100);for(let i=0;i<4;i++){const y=32+i*26;polygon(g,[[64,y-24],[20-i*2,y+50],[110+i*2,y+50]],i%2?'#496d46':'#55794c')}}
 else if(n.kind==='herb'){for(let i=0;i<5;i++){const x=28+i*17,y=106+Math.abs(i-2)*9;g.strokeStyle='#4b7346';g.lineWidth=7;g.beginPath();g.moveTo(64,174);g.quadraticCurveTo(x,y+30,x,y);g.stroke();polygon(g,[[x,y+20],[x-18,y+3],[x-10,y+30]],'#79a767');polygon(g,[[x,y+25],[x+16,y+5],[x+13,y+32]],'#689b62');g.fillStyle='#ddf2cc';g.beginPath();g.arc(x,y,7,0,Math.PI*2);g.fill();g.fillStyle='#e6ce87';g.beginPath();g.arc(x,y,3,0,Math.PI*2);g.fill()}}
 else if(n.kind==='ore'||n.kind==='rock'){polygon(g,[[10,165],[28,116],[67,90],[104,121],[118,169],[63,180]],'#657578');polygon(g,[[28,116],[67,90],[59,153],[10,165]],'#849397');polygon(g,[[67,90],[104,121],[118,169],[59,153]],'#4d595f');if(n.kind==='ore'){g.strokeStyle='#d5bc8a';g.lineWidth=5;g.beginPath();g.moveTo(25,151);g.lineTo(49,121);g.lineTo(61,142);g.lineTo(85,116);g.lineTo(103,147);g.stroke();g.strokeStyle='#ebdfb3';g.lineWidth=2;g.stroke()}}
 else{
 g.fillStyle='#342d27';g.fillRect(47,148,15,28);g.fillRect(68,148,15,28);polygon(g,[[37,93],[91,93],[104,149],[24,149]],n.color);polygon(g,[[35,102],[15,139],[28,149],[51,113]],n.color);polygon(g,[[93,102],[111,139],[100,149],[78,113]],n.color);g.fillStyle='#e2b590';g.beginPath();g.arc(64,65,21,0,Math.PI*2);g.fill();polygon(g,[[38,60],[45,39],[65,31],[83,40],[91,61],[77,50],[55,49]],'#4b3b32');g.fillStyle='#4a382c';g.fillRect(48,64,5,4);g.fillRect(75,64,5,4);g.fillStyle='#40352b';g.fillRect(27,126,75,8);g.fillStyle='#ddbd82';g.fillRect(58,122,13,16);g.fillStyle='#f0ddb0';g.font='bold 22px serif';g.textAlign='center';g.fillText(n.icon,64,113);
 // Distinct silhouettes and work tools, all original procedural artwork.
 g.fillStyle='#332923';g.fillRect(45,170,20,7);g.fillRect(67,170,20,7);
 g.strokeStyle='#49372b';g.lineWidth=1.5;g.beginPath();g.moveTo(61,67);g.lineTo(59,76);g.lineTo(64,77);g.moveTo(57,82);g.quadraticCurveTo(64,85,72,81);g.stroke();
 g.fillStyle='#fff0ce';g.fillRect(49,62,7,3);g.fillRect(73,62,7,3);g.fillStyle='#34342b';g.fillRect(51,62,3,4);g.fillRect(75,62,3,4);
 g.strokeStyle='#d5bc8a';g.lineWidth=2;g.beginPath();g.moveTo(42,95);g.lineTo(31,130);g.moveTo(87,95);g.lineTo(96,130);g.stroke();
 if(['captain','marshal','sentry'].includes(n.id)){polygon(g,[[37,59],[36,43],[46,27],[64,20],[83,27],[92,43],[90,59],[73,50],[55,50]],'#787f83');g.fillStyle='#b9babc';g.fillRect(61,22,6,36);g.fillStyle='#b65d48';g.fillRect(60,12,8,17);polygon(g,[[12,108],[47,103],[52,135],[31,158],[10,137]],'#776647');g.strokeStyle='#d7bc83';g.lineWidth=3;g.stroke();g.fillStyle='#d7bc83';g.fillRect(29,114,5,28);g.fillRect(19,125,24,5)}
 if(['scholar','oracle','healer'].includes(n.id)){polygon(g,[[37,53],[51,19],[83,20],[98,55],[75,46],[55,47]],'#4b6a95');g.strokeStyle='#a5b9c9';g.stroke();g.fillStyle='#514331';g.fillRect(76,120,28,34);g.fillStyle='#d8c6a1';g.fillRect(79,122,22,29);g.strokeStyle='#866d4e';g.beginPath();g.moveTo(90,124);g.lineTo(90,149);g.stroke()}
 if(['smith','founder'].includes(n.id)){polygon(g,[[47,98],[81,98],[93,156],[34,156]],'#513d30');g.fillStyle='#a17c50';g.fillRect(48,97,5,31);g.fillRect(75,97,5,31);g.fillStyle='#c9a477';g.fillRect(97,105,6,44);g.fillStyle='#68767a';g.fillRect(87,97,27,17);g.fillStyle='#87654c';g.beginPath();g.arc(64,80,15,0,Math.PI);g.fill();g.fillStyle='#d8b27b';g.fillRect(51,121,25,5)}
 if(['merchant','caravan','glade-merchant'].includes(n.id)){g.fillStyle='#694b31';g.fillRect(90,128,26,26);g.strokeStyle='#c9a26c';g.lineWidth=4;g.beginPath();g.moveTo(80,98);g.lineTo(107,128);g.stroke();g.fillStyle='#e3cc99';g.fillRect(99,138,9,5)}
 if(['inn','iron-inn','glade-inn'].includes(n.id)){polygon(g,[[50,99],[77,99],[90,156],[38,156]],'#e3d2b0');g.fillStyle='#63442f';g.fillRect(99,114,16,24);g.strokeStyle='#c4a16d';g.lineWidth=3;g.strokeRect(101,114,10,24);g.beginPath();g.arc(117,126,6,-Math.PI/2,Math.PI/2);g.stroke();g.fillStyle='#e3cf9b';g.fillRect(99,111,16,5)}
 }
 sprites.set(n.id,c);return c}
export function renderTown(canvas,p,{moving=false,city='harbor',depleted=[]}={}){
 const world=townWorld(city),entities=townProps(city),gates=world.npcs.map(n=>({n,wall:portalWall(n)})).filter(a=>a.wall);
 const w=canvas.width=moving?480:800,h=canvas.height=moving?300:500,c=canvas.getContext('2d',{alpha:false}),middle=h*(.50+(p.pitch||0)),dx=Math.cos(p.angle),dy=Math.sin(p.angle),half=.78,lx=-dy*half,ly=dx*half,zbuf=new Float32Array(w);
 const sky=c.createLinearGradient(0,0,0,Math.max(10,middle));sky.addColorStop(0,world.sky[0]);sky.addColorStop(.58,world.sky[1]);sky.addColorStop(1,world.sky[2]);c.fillStyle=sky;c.fillRect(0,0,w,h);
 // Distant hills across the skyline; buildings are raycast below.
 const terrainPixels=world.terrain?materialPixels('stone',128):null,terrainTexture=world.terrain?materialCanvas('stone',256):null;
 if(world.terrain==='mine')mineCeiling(c,w,h,middle,p,dx,dy,lx,ly,terrainPixels);else if(world.terrain==='roads')distantTerrain(c,w,h,middle,p.angle);else polygon(c,[[0,middle],[0,middle-h*.09],[w*.13,middle-h*.22],[w*.25,middle-h*.10],[w*.39,middle-h*.26],[w*.56,middle-h*.11],[w*.7,middle-h*.24],[w,middle-h*.08],[w,middle]],world.hill);
 const paving=world.terrain||city==='glade'?null:materialPixels('paving',128),lineBase=world.ground.map(v=>v*.60);
 const img=c.createImageData(w,Math.max(1,Math.floor(h-middle))),start=Math.floor(middle);
 for(let y=0;y<img.height;y++){const d=(h*.5)/(y+.7),light=Math.max(.56,1/(1+d*.07));let x0=p.x+d*(dx-lx),y0=p.y+d*(dy-ly);for(let x=0;x<w;x++){let u=Math.floor(x0*9),v=Math.floor(y0*9),line=u%9===0||v%9===0,noise=hash(u,v)%19-9;let base=line?lineBase:world.ground,idx=(y*w+x)*4;if(world.terrain){const pix=terrainGround(world,x0,y0,noise,world.terrain==='mine'?Math.max(.20,1/(1+d*.16)):light,terrainPixels);img.data[idx]=pix>>16&255;img.data[idx+1]=pix>>8&255;img.data[idx+2]=pix&255;img.data[idx+3]=255;x0+=2*d*lx/w;y0+=2*d*ly/w;continue}for(let i=0;i<3;i++)img.data[idx+i]=paving?clamp(paving[(((Math.floor(y0*128)&127)*128+(Math.floor(x0*128)&127))*4)+i]*light*1.25,0,255):clamp(base[i]*light+noise,0,255);img.data[idx+3]=255;x0+=2*d*lx/w;y0+=2*d*ly/w;}}
 c.putImageData(img,0,start);
 for(let x=0;x<w;x++){const f=2*x/w-1,r=castRay(world.tiles,p.x,p.y,dx+lx*f,dy+ly*f);if(!r){zbuf[x]=999;continue}zbuf[x]=r.dist;const gate=gateForRay(gates,r,p);if(gate){drawPortalWallColumn(c,x,r,gate.n,middle,h,world.terrain==='mine');continue}if(world.terrain){terrainWall(c,x,w,h,middle,r,world,terrainTexture);continue}drawTownBuilding(c,x,r,p,world,city,middle,h);}
 const visible=[...world.npcs.filter(n=>!depleted.includes(n.id)&&!portalWall(n)),...entities].map(n=>{const ax=(n.wx??n.x+.5)-p.x,ay=(n.wy??n.y+.5)-p.y;return {n,z:ax*dx+ay*dy,right:-ax*dy+ay*dx}}).filter(v=>v.z>.20&&v.z<(world.terrain==='roads'?24:16)).sort((a,b)=>b.z-a.z);
 for(const {n,z,right} of visible){if(Object.hasOwn(CITY_PROP_DIMENSIONS,n.kind)){drawTownProp(c,n,p,w,h,middle,zbuf,half);continue}let source=person(n),sh=h*(n.kind==='tree'?1.48:n.kind==='herb'?.27:['ore','rock'].includes(n.kind)?.48:.72)/z,sw=sh*source.width/source.height,cx=w/2+right/z*w/(2*half),bottom=middle+h*.5/z,top=bottom-sh,left=cx-sw/2;for(let x=Math.max(0,Math.floor(left));x<Math.min(w,Math.ceil(left+sw));x++){if(z>=zbuf[x])continue;let u=Math.floor((x-left)/sw*source.width);if(u>=0&&u<source.width)c.drawImage(source,u,0,1,source.height,x,top,1,sh)}if(n.name&&z<5&&cx>30&&cx<w-30&&z<zbuf[Math.floor(cx)]){c.font='bold '+Math.max(12,Math.min(17,18/z))+'px sans-serif';c.textAlign='center';let width=c.measureText(n.name).width;c.fillStyle='#172226cc';c.fillRect(cx-width/2-5,top-5,width+10,20);c.fillStyle='#f7e2bb';c.fillText(n.name,cx,top+9)}}
 // Name plaques are attached to the wall's centre above the arch, not separate sprites.
 for(const {n,wall} of gates){const wx=n.x+.5+wall.dx*.5,wy=n.y+.5+wall.dy*.5,ax=wx-p.x,ay=wy-p.y,z=ax*dx+ay*dy,right=-ax*dy+ay*dx,cx=w/2+right/z*w/(2*half);
  if(z<.6||z>5||cx<45||cx>w-45)continue;const col=Math.round(cx),f=2*col/w-1,r=castRay(world.tiles,p.x,p.y,dx+lx*f,dy+ly*f);if(!r||!gateForRay(gates,r,p)||r.x!==wall.x||r.y!==wall.y)continue;
  const height=world.terrain==='mine'?1:1.56,top=middle+h*(.5-height)/z,limit=w/(2*half*z)*.83;
  c.font='bold '+Math.max(10,Math.min(15,27/z))+'px sans-serif';c.textAlign='center';const width=Math.min(limit,c.measureText(n.name).width+8);if(width<20)continue;
  c.fillStyle='#322d27';c.fillRect(cx-width/2,top+2,width,17);c.fillStyle='#f3dfb6';c.fillText(n.name,cx,top+14,width-4);
 }
 c.strokeStyle='#fff0c8b0';c.beginPath();c.moveTo(w/2-7,h/2);c.lineTo(w/2+7,h/2);c.moveTo(w/2,h/2-7);c.lineTo(w/2,h/2+7);c.stroke();
}
export function drawTownMap(canvas,p,city='harbor'){const world=townWorld(city),size=Math.min(20,Math.floor(460/world.tiles[0].length),Math.floor(360/world.tiles.length)),w=canvas.width=world.tiles[0].length*size,h=canvas.height=world.tiles.length*size,c=canvas.getContext('2d');c.fillStyle='#263a3a';c.fillRect(0,0,w,h);for(let y=0;y<world.tiles.length;y++)for(let x=0;x<world.tiles[y].length;x++){c.fillStyle=world.tiles[y][x]?(world.terrain==='roads'?(world.roadSet.has(x+','+y)?'#b49a67':'#5f8255'):world.terrain==='mine'?'#77766d':'#8b8b73'):'#344345';c.fillRect(x*size+1,y*size+1,size-2,size-2)}for(const n of world.npcs){c.fillStyle=n.color;c.beginPath();c.arc((n.x+.5)*size,(n.y+.5)*size,7,0,Math.PI*2);c.fill();c.font='12px serif';c.textAlign='center';c.fillStyle='#172226';c.fillText(n.icon,(n.x+.5)*size,(n.y+.5)*size+4)}c.fillStyle='#f7d489';c.beginPath();c.arc(p.x*size,p.y*size,5,0,Math.PI*2);c.fill();c.strokeStyle='#fff5bd';c.lineWidth=2;c.beginPath();c.moveTo(p.x*size,p.y*size);c.lineTo((p.x+Math.cos(p.angle)*.60)*size,(p.y+Math.sin(p.angle)*.60)*size);c.stroke()}
