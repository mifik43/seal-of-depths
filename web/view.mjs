import {altarRuneSignal} from './rune-trials.mjs';
import {temperament} from './patrol.mjs';
import {HEADINGS,activeSecrets,trapVisible} from './engine.mjs';
import {worldSprite} from './art.mjs';
import {materialPixels,materialCanvas} from './materials.mjs';
import {dungeonImage,chestArtwork,monsterPoseImage} from './dungeon-assets.mjs';
import {torchFace,torchFlicker,drawTorch,torchWallLighting,nearbyTorchFaces,prepareTorchLights,torchFloorLighting,chestSprite} from './scene-props.mjs';
const SIZE=256,FOV=Math.PI*0.40,HALF=Math.tan(FOV/2);
const THEMES=[
 {wall:[76,91,91],edge:[130,145,133],mortar:[30,43,47],floor:[66,77,73],ceil:[31,40,44],light:[255,198,130]},
 {wall:[68,91,65],edge:[126,145,98],mortar:[30,47,37],floor:[65,85,51],ceil:[31,44,33],light:[201,240,153]},
 {wall:[85,64,78],edge:[143,104,121],mortar:[40,30,46],floor:[75,53,64],ceil:[32,24,39],light:[242,171,139]},
 {wall:[62,91,117],edge:[145,183,203],mortar:[27,45,65],floor:[70,99,118],ceil:[29,47,65],light:[186,229,255]},
 {wall:[111,73,55],edge:[170,116,76],mortar:[47,28,30],floor:[94,60,44],ceil:[49,29,25],light:[255,174,87]},
 {wall:[78,67,113],edge:[142,125,185],mortar:[34,28,58],floor:[65,57,88],ceil:[31,24,48],light:[217,183,255]}
];
const cache=new Map();
export function invalidateMaterials(){cache.clear();spriteCache.clear()}
const hash=(x,y,n=0)=>((Math.imul(x+23,73856093)^Math.imul(y+19,19349663)^Math.imul(n+71,83492791))>>>0);
const channel=(x)=>Math.max(0,Math.min(255,x))|0;
export function castRay(tiles,px,py,rx,ry){
 if(!Number.isFinite(px)||!Number.isFinite(py)||!Number.isFinite(rx)||!Number.isFinite(ry)||(!rx&&!ry))return null;
 let mx=Math.floor(px),my=Math.floor(py),dx=rx===0?Infinity:Math.abs(1/rx),dy=ry===0?Infinity:Math.abs(1/ry);
 let sx=rx<0?-1:1,sy=ry<0?-1:1,tx=(rx<0?px-mx:mx+1-px)*dx,ty=(ry<0?py-my:my+1-py)*dy,side=0,dist=0;
 for(let i=0;i<100;i++){if(tx<ty){dist=tx;tx+=dx;mx+=sx;side=0}else{dist=ty;ty+=dy;my+=sy;side=1}
 if(!tiles[my]?.[mx]){const wall=side?px+dist*rx:py+dist*ry;let u=wall-Math.floor(wall);if(side===0&&rx>0||side===1&&ry<0)u=1-u;return {dist:Math.max(.001,dist),side,x:mx,y:my,u:Math.min(.999999,Math.max(0,u))}}}
 return null
}
export function cameraSpace(px,py,heading,x,y){const h=HEADINGS[heading]||HEADINGS[0],dx=x-px,dy=y-py;return {z:dx*h.dx+dy*h.dy,right:-dx*h.dy+dy*h.dx}}
// Original high-resolution stone, timber, ice and volcanic surface textures.
function textures(depth){
 if(cache.has(depth))return cache.get(depth);const t=THEMES[depth-1],out={};
 for(const type of ['wall','relief','floor','ceil']){
  const data=new Uint8ClampedArray(SIZE*SIZE*3),photo=materialPixels(type==='floor'?'paving':'stone',SIZE);
  for(let py=0;py<SIZE;py++)for(let px=0;px<SIZE;px++){
   const x=px*64/SIZE,y=py*64/SIZE,fine=(hash(px,py,depth)%21-10)*.47,grain=(hash(px>>2,py>>2,depth+3)%21-10)*.56,marble=Math.sin(x*.27+Math.sin(y*.19)*2)*3.1+Math.cos(y*.55+x*.36)*1.5;
   let base=type==='ceil'?t.ceil:type==='floor'?t.floor:t.wall,shade=fine+grain+marble,carve=0;
   if(['wall','relief'].includes(type)){
    const row=Math.floor(y/16),mid=y%16,brick=x+(row%2?16:0),xx=brick%32,chip=hash(Math.floor(brick/32),row,depth)%4;
    const seam=1.1+(hash(Math.floor(x/4),row+43,depth)%5)*.11;
    if(mid<seam||xx<seam){base=t.mortar;shade-=3}
    else if(mid<seam+1.6||xx<seam+1.25){base=t.edge;shade-=13+chip}
    else if(mid>14.1||xx>30.1){shade-=21}
    else {shade+=hash(Math.floor(brick/32),row,depth)%26-13;const nick=Math.sin(x*.59+y*.91+chip)*Math.sin(y*.32);if(nick>.91)shade-=12;}
    const vein=Math.abs(Math.sin(x*.20+y*.27+Math.sin(y*.11)*3));
    if(depth===4&&vein>.96)shade+=18;if(depth===5&&vein>.985)shade+=22;if(depth===6&&(Math.abs(x-8)<.55||Math.abs(x-55)<.55)&&y>10&&y<53)shade+=24;
    if(type==='relief'){
     // Weathered incised stone rather than a painted, flat oversized icon.
     const ax=Math.abs(x-32),cy=y-31,ring=Math.hypot(ax,cy),diamond=ax+Math.abs(cy)*.8;
     if(Math.abs(ring-11)<.68||Math.abs(diamond-6.2)<.55){shade-=29;carve=-.24}
     else if(Math.abs(ring-12.1)<.47||Math.abs(diamond-7.2)<.38){shade+=16;carve=.14}
     if(ax<.42&&Math.abs(cy)<6){shade-=19;carve=-.18}
    }

   }else{
    const tile=type==='floor'?16:32,xx=x%32,yy=y%32;
    if(xx<1.6||yy<1.6){base=t.mortar;shade-=3}
    else if(xx<3||yy<3)shade+=20;
    else if(xx>30.2||yy>30.2)shade-=18;
    else shade+=hash(Math.floor(x/tile),Math.floor(y/tile),depth)%25-12;
    if(type==='floor'&&Math.abs(xx-16)+Math.abs(yy-16)<3.7){base=t.edge;shade-=32}
    if(depth===4&&Math.abs(Math.sin(x*.51+y*.22+Math.sin(y*.11)))>.97)shade+=10;
    if(depth===5&&Math.abs(Math.sin(x*.51-y*.32))>.985)shade+=10;
   }
   let at=(py*SIZE+px)*3;
   // Photo-derived albedo retains natural details; biome tint is independent of illumination.
   if(photo){const k=(py*SIZE+px)*4,lum=(photo[k]+photo[k+1]+photo[k+2])/3,tone=type==='ceil'?t.ceil:type==='floor'?t.floor:t.wall,avg=(tone[0]+tone[1]+tone[2])/3||1,factor=type==='ceil'?.58:type==='floor'?1.13:1.16;for(let i=0;i<3;i++){const raw=depth===1?photo[k+i]:lum*(tone[i]/avg*.74+.26);data[at+i]=channel((raw*factor+fine*.45)*(1+carve))}}
   else for(let i=0;i<3;i++)data[at+i]=channel(base[i]+shade);
  }
  out[type]=data;
 }
 cache.set(depth,out);return out;
}
function rgb(c,x,y,tex,u,v,light,warm){
 const pix=(y*c.width+x)*4,idx=((v&(SIZE-1))*SIZE+(u&(SIZE-1)))*3,a=c.data;
 a[pix]=channel(tex[idx]*light+warm*69);a[pix+1]=channel(tex[idx+1]*light+warm*32);a[pix+2]=channel(tex[idx+2]*light+warm*5);a[pix+3]=255;
}
const spriteCache=new Map();
function sprite(o,s){if(o.kind==='chest'||o.kind==='cache'){const prop=chestArtwork(o.kind==='cache',!!o.opened);if(prop)return prop;if(o.opened){const fallback=chestSprite(o.kind==='cache',true);if(fallback)return fallback}}const high=dungeonImage(o,s.depth);if(high)return high;const hp=o.hp??0,max=o.maxHp??0,k=[s.depth,o.kind,o.variant,o.elite,hp,max].join(':');if(!spriteCache.has(k)){if(spriteCache.size>100)spriteCache.clear();spriteCache.set(k,worldSprite(o,s))}return spriteCache.get(k)}
function shape(c,p,col,stroke,width=1){c.beginPath();p.forEach(([x,y],i)=>i?c.lineTo(x,y):c.moveTo(x,y));c.closePath();c.fillStyle=col;c.fill();if(stroke){c.lineWidth=width;c.strokeStyle=stroke;c.stroke()}}
function handAndWeapon(c,w,h,s,pose){
 c.save();const scale=Math.min(w/680,h/410),swing=pose?.swing||0,recoil=pose?.recoil||0,bob=pose?.bob||0;
 const guard=pose?.battle?.guard||0;
 c.translate(w+Math.sin(bob)*3-swing*138-guard*70,h+Math.abs(Math.cos(bob))*2+recoil*13-swing*62-guard*38);c.scale(scale,scale);c.rotate(-swing*.68-guard*.25);
 const dark='#342b25',steel=materialCanvas('steel',192),leather=materialCanvas('leather',192);
 const sleeve=c.createLinearGradient(-165,-20,-42,-80);sleeve.addColorStop(0,'#1b2b30');sleeve.addColorStop(.55,'#405e61');sleeve.addColorStop(1,'#213339');
 shape(c,[[-172,6],[-153,-45],[-114,-76],[-68,-67],[-23,0]],sleeve,'#152528',3);
 for(let i=0;i<4;i++){c.strokeStyle='rgba(180,198,185,.12)';c.lineWidth=2;c.beginPath();c.moveTo(-145+i*14,-32);c.quadraticCurveTo(-119+i*13,-55,-76+i*10,-57);c.stroke()}
 const glove=leather?c.createPattern(leather,'repeat'):'#664a35',skin=c.createLinearGradient(-104,-80,-55,-21);skin.addColorStop(0,'#d7ad87');skin.addColorStop(.5,'#ad7955');skin.addColorStop(1,'#76503b');
 shape(c,[[-124,-41],[-113,-75],[-94,-88],[-71,-78],[-57,-50],[-69,-26],[-99,-20]],glove,dark,2);
 shape(c,[[-105,-62],[-97,-81],[-83,-85],[-69,-76],[-62,-59],[-73,-42],[-92,-42]],skin,dark,2);
 for(let i=0;i<4;i++){c.strokeStyle='#6b4835a5';c.lineWidth=1.5;c.beginPath();c.moveTo(-101+i*5,-69);c.lineTo(-93+i*6,-45);c.stroke()}
 if(s.classId==='mage'||s.classId==='cleric'){
   const shaft=c.createLinearGradient(-94,-48,-43,-170);shaft.addColorStop(0,'#32271b');shaft.addColorStop(.42,'#b5864d');shaft.addColorStop(.65,'#78502f');shaft.addColorStop(1,'#2d2117');
   shape(c,[[-83,-44],[-63,-192],[-52,-197],[-70,-41]],shaft,'#2e241a',2);
   for(let i=0;i<8;i++){c.strokeStyle=i%2?'#71492c':'#d0a871';c.lineWidth=2;c.beginPath();c.moveTo(-79+i*2.7,-68-i*14);c.lineTo(-66+i*2.7,-72-i*14);c.stroke()}
   const gold=c.createLinearGradient(-70,-195,-35,-176);gold.addColorStop(0,'#4e331c');gold.addColorStop(.5,'#e1ba76');gold.addColorStop(1,'#7a4e22');
   shape(c,[[-65,-181],[-78,-206],[-62,-230],[-43,-232],[-31,-207],[-45,-181]],gold,'#46321c',2);
   const gem=c.createLinearGradient(-68,-231,-38,-190);gem.addColorStop(0,'#e6d7ff');gem.addColorStop(.35,'#9b95d8');gem.addColorStop(.7,'#585691');gem.addColorStop(1,'#282d52');
   shape(c,[[-56,-228],[-36,-207],[-53,-187],[-72,-207]],gem,'#f3d9ff',1.8);
   shape(c,[[-56,-228],[-55,-207],[-36,-207]],'#ded4f4aa');shape(c,[[-55,-207],[-53,-187],[-72,-207]],'#786daa');
   if(pose?.fx!==false){const glow=c.createRadialGradient(-54,-208,3,-54,-208,52);glow.addColorStop(0,'#c7a8ff77');glow.addColorStop(1,'#9979ff00');c.fillStyle=glow;c.fillRect(-106,-260,104,104)}
 }else if(s.classId==='ranger'){
   const bow=c.createLinearGradient(-178,-200,-45,10);bow.addColorStop(0,'#754a2d');bow.addColorStop(.4,'#c69c61');bow.addColorStop(.65,'#573923');bow.addColorStop(1,'#d1ac78');
   c.lineWidth=14;c.strokeStyle='#322a20';c.beginPath();c.moveTo(-147,-244);c.bezierCurveTo(-39,-183,-39,-83,-143,2);c.stroke();c.lineWidth=10;c.strokeStyle=bow;c.stroke();c.lineWidth=1.6;c.strokeStyle='#eee0b9';c.beginPath();c.moveTo(-147,-244);c.lineTo(-143,2);c.stroke();
   shape(c,[[-148,-118],[-23,-157],[-20,-152],[-146,-112]],'#99714a','#422c1f',1);
   shape(c,[[-23,-157],[-4,-160],[-19,-145]],'#bbc2c0','#f0e2c2',1);shape(c,[[-141,-119],[-158,-116],[-146,-109]],'#c8ac75');
 }else{
   const blade=[[-99,-82],[-132,-246],[-118,-276],[-104,-254],[-65,-82]];
   const metal=c.createLinearGradient(-133,-250,-73,-95);metal.addColorStop(0,'#e3e1d6');metal.addColorStop(.25,'#82919a');metal.addColorStop(.48,'#d0d5d0');metal.addColorStop(.62,'#4e636d');metal.addColorStop(1,'#aab4af');
   shape(c,blade,steel?c.createPattern(steel,'repeat'):metal,'#202d32',2);
   c.save();c.globalAlpha=.72;shape(c,blade,metal);c.restore();
   shape(c,[[-118,-276],[-110,-247],[-75,-85],[-65,-82],[-104,-254]],'#f1e7d2c0');
   shape(c,[[-125,-246],[-117,-239],[-84,-86],[-98,-82]],'#53646a99');
   c.strokeStyle='#e7e5d4';c.lineWidth=1.5;c.beginPath();c.moveTo(-118,-267);c.lineTo(-83,-91);c.stroke();
   const brass=c.createLinearGradient(-126,-98,-46,-66);brass.addColorStop(0,'#553c20');brass.addColorStop(.45,'#e0b56d');brass.addColorStop(.65,'#9a7241');brass.addColorStop(1,'#4f351b');
   shape(c,[[-123,-92],[-112,-104],[-73,-92],[-48,-83],[-53,-70],[-71,-77],[-111,-83]],brass,'#504028',2);
   shape(c,[[-94,-84],[-76,-79],[-59,-30],[-77,-22]],glove,'#36291f',2);
   for(let i=0;i<6;i++)shape(c,[[-92+i*3,-80+i*8],[-78+i*3,-76+i*8],[-77+i*3,-71+i*8],[-90+i*3,-75+i*8]],'#ad906252');
   shape(c,[[-79,-26],[-56,-32],[-50,-20],[-68,-13]],brass,'#45321e',1.5);
 }
 c.restore()
}
function battleEffects(c,w,h,b,target){
 if(!b)return;
 c.save();
 const color={arcane:'#b9a2ff',fire:'#ff9d59',lightning:'#b5deff',holy:'#ffe7a4',steel:'#ffe4b2',arrow:'#cce9b9'}[b.tone]||'#fff';
 if(target&&b.hero){
  const x=target.x,y=target.y,p=b.projectile;
  if(p!==null){
   const sx=w*.80,sy=h*.77,ex=x+(b.hero.damage?0:w*.13),ey=y+(b.hero.damage?0:-h*.09),px=sx+(ex-sx)*p,py=sy+(ey-sy)*p;
   c.globalAlpha=.85;
   if(['arcane','holy','fire','lightning'].includes(b.tone)){const radius=9+14*p,g=c.createRadialGradient(px,py,0,px,py,radius*2.7);g.addColorStop(0,'#fff');g.addColorStop(.24,color);g.addColorStop(1,color+'00');c.fillStyle=g;c.fillRect(px-radius*3,py-radius*3,radius*6,radius*6);if(b.tone==='lightning'){c.strokeStyle='#e7f6ff';c.lineWidth=2;c.beginPath();c.moveTo(sx,sy);for(let n=1;n<6;n++){const q=n/6;c.lineTo(sx+(px-sx)*q+(n%2?7:-7),sy+(py-sy)*q)}c.lineTo(px,py);c.stroke()}}
   else if(b.tone==='arrow'){c.strokeStyle='#e2d5a5';c.lineWidth=3;c.beginPath();c.moveTo(px+(sx-ex)*.12,py+(sy-ey)*.12);c.lineTo(px,py);c.stroke()}
   else {c.strokeStyle=color;c.lineWidth=3+6*Math.sin(p*Math.PI);c.globalAlpha=.48*Math.sin(p*Math.PI);c.beginPath();c.ellipse(x,y,Math.min(w*.34,target.size*.42),Math.min(h*.29,target.size*.34),-.52,-1.05+p*2.8,-.25+p*2.8);c.stroke()}
   c.globalAlpha=1;
  }
  if(b.impact>0){const f=Math.max(0,(b.t-.24)/.37),power=b.hero.critical?1.6:1;
    c.lineCap='round';for(let i=0;i<19;i++){const a=i*2.399963,reach=(12+i%5*7)*f*power,px=x+Math.cos(a)*reach,py=y+Math.sin(a)*reach;c.globalAlpha=(1-f)*.85*b.impact;c.strokeStyle=i%3===0?'#fff':color;c.lineWidth=i%4===0?2.5:1.3;c.beginPath();c.moveTo(px,py);c.lineTo(px+Math.cos(a)*9,py+Math.sin(a)*9);c.stroke()}c.globalAlpha=1;
  }
  if(b.t>.26&&b.t<.68){const offset=(b.t-.26)*h*.19;c.font='bold '+Math.max(14,Math.round(h*.062))+'px system-ui';c.textAlign='center';c.shadowColor='#080812';c.shadowBlur=5;c.fillStyle=b.hero.critical?'#fbd374':b.hero.damage?'#fff0c8':'#cbd7dc';c.globalAlpha=Math.min(1,(.68-b.t)*8);c.fillText(b.hero.damage?(b.hero.critical?'Крит! ':'')+'−'+b.hero.damage:'Промах',x,Math.max(21,y-offset));c.globalAlpha=1;c.shadowBlur=0}
 }
 if(b.guard||b.heal){let power=Math.max(b.guard,b.heal),g=c.createRadialGradient(w/2,h*.75,h*.15,w/2,h*.75,h*.65);g.addColorStop(0,'#00000000');g.addColorStop(.65,b.heal?'rgba(130,231,173,'+power*.18+')':'rgba(149,190,228,'+power*.20+')');g.addColorStop(1,'#00000000');c.fillStyle=g;c.fillRect(0,0,w,h)}
 if(target&&b.counter&&b.strike>.03){const a=b.strike,cy=target.y+h*.10,cx=target.x; c.globalAlpha=.55*a;c.lineWidth=Math.max(2,h*.016*a);c.strokeStyle=b.counter.power>1?'#ffac80':'#e9d8bd';c.lineCap='round';c.beginPath();c.moveTo(cx-w*.20,cy-h*.27);c.quadraticCurveTo(cx+w*.04,cy+h*.21,cx+w*.27,cy+h*.23);c.stroke();c.globalAlpha=1;
  if(b.guard>.05&&b.counter.damage){const r=h*.20,g=c.createRadialGradient(w*.52,h*.60,0,w*.52,h*.60,r);g.addColorStop(0,'rgba(200,225,255,'+.30*a+')');g.addColorStop(1,'#a5cbff00');c.fillStyle=g;c.fillRect(w*.52-r,h*.60-r,2*r,2*r)}}
 if(b.counter&&b.counterT>.71&&b.counterT<.97){c.font='bold '+Math.round(h*.055)+'px system-ui';c.textAlign='center';c.shadowColor='#10090a';c.shadowBlur=6;c.fillStyle=b.counter.damage?'#ffb9ae':'#c4dadc';c.globalAlpha=Math.min(1,(.97-b.counterT)*10);c.fillText(b.counter.damage?'−'+b.counter.damage+' HP':'Враг промахнулся',w/2,h*.19)}
 c.restore();
}
export function cameraPose(s){return {x:s.x+.5,y:s.y+.5,angle:s.heading*Math.PI/2}}
export function interpolateCamera(from,to,t){const f=Math.max(0,Math.min(1,t)),ease=f*f*(3-2*f),delta=Math.atan2(Math.sin(to.angle-from.angle),Math.cos(to.angle-from.angle));return {x:from.x+(to.x-from.x)*ease,y:from.y+(to.y-from.y)*ease,angle:from.angle+delta*ease}}
/** The exit action remains on the original seed-derived tile. Its arch is
 * attached to a real adjacent solid wall, never a camera-facing billboard.
 * Open rooms without an adjacent wall use a descending stone floor hatch. */
export function dungeonExitPlacement(floor){
 const exit=floor.objects.find(o=>o.kind==='exit');if(!exit)return null;
 const direction=HEADINGS.find(({dx,dy})=>!floor.tiles[exit.y+dy]?.[exit.x+dx]);
 return {exit,wall:direction?{x:exit.x+direction.dx,y:exit.y+direction.dy,side:direction.dx?0:1,dx:direction.dx,dy:direction.dy}:null};
}
export function exitWallHit(placement,ray,rx,ry){
 const wall=placement?.wall;if(!wall||!ray)return false;
 return ray.x===wall.x&&ray.y===wall.y&&ray.side===wall.side&&(wall.dx?Math.sign(rx)===wall.dx:Math.sign(ry)===wall.dy);
}
function stairFloorTint(placement,x,y,locked){
 if(!placement||placement.wall||Math.floor(x)!==placement.exit.x||Math.floor(y)!==placement.exit.y)return null;
 const u=x-placement.exit.x,v=y-placement.exit.y;
 if(u<.11||u>.89||v<.09||v>.91)return null;
 const border=u<.20||u>.80||v<.18||v>.82;
 if(border)return locked?[111,86,66]:[125,119,96];
 // Recessed descending treads, shaded with the same room illumination.
 const step=Math.floor((v-.18)*12),lip=(v-.18)*12-step<.12;
 return locked?[lip?72:31,lip?53:28,lip?40:27]:[lip?84-step*5:54-step*5,lip?79-step*5:52-step*5,lip?65-step*4:46-step*4];
}
export function renderView(canvas,s,pose=null){
 const w=canvas.width=pose?.battle?560:pose?.moving?420:700,h=canvas.height=pose?.battle?336:pose?.moving?252:420,c=canvas.getContext('2d',{alpha:false}),t=THEMES[s.depth-1],tex=textures(s.depth);
 const originX=pose?.x??s.x+.5,originY=pose?.y??s.y+.5,angle=pose?.angle??s.heading*Math.PI/2,dir={dx:Math.cos(angle),dy:Math.sin(angle)},planeX=-dir.dy*HALF,planeY=dir.dx*HALF,mid=h*(.5+(pose?.pitch||0)),img=c.createImageData(w,h),zbuf=new Float32Array(w);
 const placement=dungeonExitPlacement(s.floor),exitLocked=s.floor.objects.some(o=>o.kind==='boss'&&!o.dead),exitColumns=[];
 const fx=pose?.fx!==false,phase=pose?.time??0,shimmer=fx?(.97+.03*Math.sin(phase*3.1)+.018*Math.sin(phase*7.9)):1;
 // Resolve visible wall faces first. A sconce is anchored to the specific solid
 // face, never baked into the wall albedo; the camera and its depth buffer
 // determine the true position and occlusion of its projecting geometry.
 const hits=new Array(w),torches=new Map(),placed=(x,y)=>hash(x,y,s.depth)%7===0,seedFor=(x,y,side,f)=>hash(x,y,s.depth+side*11+(f.nx+f.ny>0?29:0))%4096;
 for(let x=0;x<w;x++){
  const cx=2*x/w-1,rx=dir.dx+planeX*cx,ry=dir.dy+planeY*cx,ray=castRay(s.floor.tiles,originX,originY,rx,ry);
  if(!ray){zbuf[x]=999;continue}
  zbuf[x]=ray.dist;let fixture=null;
  const exitFace=exitWallHit(placement,ray,rx,ry);if(exitFace)exitColumns.push({x,ray});
  if(!exitFace&&ray.dist<8&&placed(ray.x,ray.y)){
   const f=torchFace(ray,rx,ry);fixture=torches.get(f.id);
   if(!fixture){const seed=seedFor(ray.x,ray.y,ray.side,f);
    fixture={...f,seed,distance:ray.dist,light:torchFlicker(seed,phase,fx).light};torches.set(f.id,fixture)}
   else fixture.distance=Math.min(fixture.distance,ray.dist);
  }
  hits[x]={ray,fixture};
 }
 const visibleTorches=[...torches.values()].sort((a,b)=>a.distance-b.distance).slice(0,pose?.moving?5:8);
 const selected=new Set(visibleTorches.map(f=>f.id)),nearLights=nearbyTorchFaces(s.floor,originX,originY,placed,seedFor,phase,fx),floorLights=prepareTorchLights(s.floor,nearLights);
 const lrx=dir.dx-planeX,lry=dir.dy-planeY,rrx=dir.dx+planeX,rry=dir.dy+planeY;
 for(let y=0;y<h;y++){const p=Math.abs(y-mid)+.5,d=(h*.5)/p,ceiling=y<mid;let x0=originX+d*lrx,y0=originY+d*lry,dsx=d*(rrx-lrx)/w,dsy=d*(rry-lry)/w;const light=Math.max(.12,.98/(1+d*.22))*shimmer;
  for(let x=0;x<w;x++){
   const u=Math.floor((x0-Math.floor(x0))*SIZE),v=Math.floor((y0-Math.floor(y0))*SIZE),warm=nearLights.length?torchFloorLighting(floorLights,s.floor,x0,y0)*(ceiling?.45:1):0;
   rgb(img,x,y,ceiling?tex.ceil:tex.floor,u,v,light*(1+warm*.20),warm*.75);
   const hatch=!ceiling&&stairFloorTint(placement,x0,y0,exitLocked);if(hatch){const idx=(y*w+x)*4;for(let i=0;i<3;i++)img.data[idx+i]=channel(hatch[i]*light+warm*18)}
   x0+=dsx;y0+=dsy;
  }
 }
 for(let x=0;x<w;x++){
  if(!hits[x])continue;const {ray,fixture}=hits[x],height=h/ray.dist,top=mid-height/2,bot=mid+height/2,first=Math.max(0,Math.floor(top)),last=Math.min(h,Math.ceil(bot)),u=Math.floor(ray.u*SIZE),
   torch=fixture&&selected.has(fixture.id),surface=!torch&&hash(ray.x,ray.y,s.depth+7)%3===0?tex.relief:tex.wall,
   light=Math.max(.12,1.08/(1+ray.dist*.29))*(ray.side?.82:1);
  for(let y=first;y<last;y++){
   const v=Math.min(SIZE-1,Math.max(0,Math.floor((y-top)/height*SIZE)));
   let warm=0,localLight=light;
   if(torch){const l=torchWallLighting(ray.u,v/(SIZE-1),fixture.light);warm=l.warm*Math.max(.28,1/(1+ray.dist*.18));localLight*=1+warm*.34-l.shadow}
   rgb(img,x,y,surface,u,v,localLight,warm);
  }
 }
 c.putImageData(img,0,0);
 // Original carved stone doorway, projected per wall column at ground level.
 if(exitColumns.length){
  const arch=dungeonImage({kind:'exit'},s.depth);
  for(const {x,ray} of exitColumns){
   const d=h/ray.dist,bottom=mid+d*.5,top=bottom-d;
   if(arch){
    // Atlas arch has a transparent top; crop that margin, keep the relief and steps.
    const u=Math.min(arch.width-1,Math.floor(ray.u*arch.width)),padding=Math.floor(arch.height*.27);
    c.globalAlpha=Math.max(.38,.95/(1+ray.dist*.11));c.drawImage(arch,u,padding,1,arch.height-padding,x,top,1,d);c.globalAlpha=1;
   }else if(Math.abs(ray.u-.5)<.37){
    const y=bottom-d*(.60+.27*Math.sqrt(Math.max(0,1-((ray.u-.5)/.37)**2)));c.fillStyle='#534d44';c.fillRect(x,y-d*.085,1,bottom-y+d*.085);c.fillStyle='#171718';c.fillRect(x,y,1,bottom-y);
   }
   if(exitLocked&&Math.abs(ray.u-.5)<.20){c.fillStyle='rgba(125,77,52,.65)';for(let j=0;j<3;j++)c.fillRect(x,bottom-d*(.22+j*.14),1,Math.max(1,d*.025))}
  }
 }
 const camera={x:originX,y:originY,dx:dir.dx,dy:dir.dy,w,h,mid,half:HALF};
 // Farther sconces first; each face of each sconce is projected, depth
 // clipped and shaded individually. This remains true in reduced-motion mode.
 for(const f of visibleTorches.slice().reverse())drawTorch(c,f,camera,zbuf,f.seed,phase,fx);

 const battle=pose?.battle,runeSignal=altarRuneSignal(s);
 const objects=[...s.floor.objects,...activeSecrets(s)].filter(o=>o.kind!=='exit'&&!o.dead&&(!o.opened||o.kind==='chest'||o.kind==='cache')&&(o.kind!=='trap'||trapVisible(s,o))); // opened chests remain as empty scenery, never as interactable loot
 // Keep a defeated enemy present only for the brief collapse animation.
 if(battle?.defeat&&battle.target&&!objects.some(o=>o.id===battle.target.id))objects.push(battle.target);
 const world=objects.map(o=>{const p=pose?.patrols?.get(o.id);return {...o,wx:(p?.x??o.x)+.5,wy:(p?.y??o.y)+.5,patrol:p||null}});world.push({kind:'camp',wx:1.5,wy:1.5},{kind:'guide',wx:1.25,wy:1.25});
 const visible=world.map(o=>({o,z:(o.wx-originX)*dir.dx+(o.wy-originY)*dir.dy,right:-(o.wx-originX)*dir.dy+(o.wy-originY)*dir.dx})).filter(a=>a.z>(a.o.kind==='guide'||a.o.kind==='camp'?.42:.24)&&a.z<14&&Math.abs(a.right/a.z)<HALF+1).sort((a,b)=>b.z-a.z);
 let targetScreen=null;
 for(let {o,z,right} of visible){
   const isMonster=o.kind==='enemy'||o.kind==='boss',target=!!battle?.target&&o.id===battle.target.id;
   const move=target?battle.lunge:0,fall=target?battle.fall:0,hit=target?battle.impact:0,windup=target?battle.windup:0,strike=target?battle.strike:0,walk=o.patrol?.walk||0;
   const acting=target&&strike>.3?'attack':target&&windup>.3?'windup':Math.abs(walk)>.12?'walk':null;
   const idle=sprite(o,s),keyframe=acting?monsterPoseImage(o,s.depth,acting):null,source=keyframe||idle,blend=keyframe?Math.min(1,Math.max(strike,windup,Math.abs(walk))*1.65):1;
   const baseZ=z;z=Math.max(.31,z*(1-.25*move+.07*hit));
   const scale=o.kind==='boss'?1.16:o.elite?1.03:isMonster?.92:{chest:.53,cache:.58,trap:.52,camp:.50,secret:.72,altar:.83,shrine:1,shop:.82,exit:1.1,guide:.89}[o.kind]??.88;
   const breath=fx&&isMonster?.018*Math.sin(phase*2.8+o.x*1.7+o.y):0;
   const size=h*scale/z,sh=size*(1+breath-.23*fall-.045*windup+.035*strike),sw=size*(1+.06*move+.08*fall),cx=w/2+right/baseZ*w/(2*HALF)+hit*Math.sin(battle?.t*33||0)*size*.026, bottom=mid+h*.5/baseZ-Math.abs(walk)*size*.027,top=bottom-sh,left=cx-sw/2,start=Math.max(0,Math.floor(left-(fall?size*.22:0))),end=Math.min(w,Math.ceil(left+sw+(fall?size*.22:0)));
   if(start>=end)continue;
   // Ground contact shadows are projected into the floor, clipped to wall depth.
   c.save();c.beginPath();let open=false,first=0;
   for(let x=start;x<=end;x++){const visible=x<end&&baseZ<zbuf[x]-.025;if(visible&&!open){first=x;open=true}if(!visible&&open){c.rect(first,0,x-first,h);open=false}}
   c.clip();const sr=Math.max(3,sw*(isMonster?.28:.34)),sy=Math.max(2,size*.065);
   c.save();c.translate(cx,bottom-1);c.scale(sr,sy);const shadow=c.createRadialGradient(0,0,0,0,0,1);shadow.addColorStop(0,'rgba(0,0,0,.70)');shadow.addColorStop(1,'rgba(0,0,0,0)');c.fillStyle=shadow;c.fillRect(-1,-1,2,2);c.restore();
   if(fx&&['altar','shrine','secret','camp'].includes(o.kind)){const rgb=o.kind==='shrine'?'108,229,157':o.kind==='camp'?'255,156,61':o.kind==='secret'?'134,220,239':o.kind==='altar'&&runeSignal==='open'?'139,226,161':o.kind==='altar'&&runeSignal==='ready'?'241,204,117':'197,139,255',gy=top+sh*.35,r=Math.min(h*.7,size*.41),g=c.createRadialGradient(cx,gy,0,cx,gy,r);g.addColorStop(0,'rgba('+rgb+','+(.20+.06*Math.sin(phase*3+o.wx))+')');g.addColorStop(1,'rgba('+rgb+',0)');c.globalCompositeOperation='screen';c.fillStyle=g;c.fillRect(cx-r,gy-r,2*r,2*r);c.globalCompositeOperation='source-over'}
   c.globalAlpha=Math.max(.33,1/(1+baseZ*.095))*(1-Math.max(0,(fall-.35)/.65)*.96);
   if(fall>.02){c.save();c.translate(cx-size*.12*fall,bottom+size*.06*fall);c.rotate(-fall*1.26);c.drawImage(source,-sw/2,-sh,sw,sh);c.restore()}
   else if(isMonster&&(Math.abs(walk)>.001||windup>.001||strike>.001||hit>.001)){c.save();c.translate(cx,bottom);c.transform(1,0,walk*.075+windup*.10-strike*.12-hit*.07,1,0,0);if(keyframe&&blend<1){const a=c.globalAlpha;c.globalAlpha=a*(1-blend);c.drawImage(idle,-sw/2,-sh,sw,sh);c.globalAlpha=a*blend}c.drawImage(source,-sw/2,-sh,sw,sh);c.restore()}
   else for(let x=start;x<end;x++){if(baseZ>=zbuf[x]-.025)continue;const u=Math.floor((x-left)/sw*source.width);if(u<0||u>=source.width)continue;c.drawImage(source,u,0,1,source.height,x,top,1,sh)}
   c.globalAlpha=1;
   if(o.kind==='altar'&&runeSignal&&baseZ<zbuf[Math.max(0,Math.min(w-1,Math.round(cx)))]-.025){
     const glow=Math.max(9,Math.min(28,size*.16)),py=top+sh*.32;
     c.strokeStyle=runeSignal==='open'?'#9ee3a8':'#f1d48b';c.lineWidth=2;c.beginPath();c.ellipse(cx,py,glow,glow*.42,0,0,Math.PI*2);c.stroke();
   }
   if(o.kind==='trap'&&baseZ<zbuf[Math.max(0,Math.min(w-1,Math.round(cx)))]-.025){
     const glow=Math.max(9,Math.min(35,size*.25));c.strokeStyle='#ffcb70';c.lineWidth=2;c.beginPath();c.ellipse(cx,bottom-3,glow,glow*.21,0,0,Math.PI*2);c.stroke();
   }
   if(isMonster&&!s.combat&&!target&&baseZ<zbuf[Math.max(0,Math.min(w-1,Math.round(cx)))]-.025){
      const mode=temperament(o),alert=pose?.patrolEnabled!==false&&o.patrolAlert>0,mark=alert?'!':mode==='calm'?'○':mode==='aggressive'?'▲':'◇',color=alert?'#ff8b67':mode==='calm'?'#9ee3a8':mode==='aggressive'?'#ff9b86':'#f3d37e';
      const textSize=Math.max(14,Math.min(26,size*.15)),my=Math.max(textSize+2,top-5);
      c.font='bold '+textSize+'px sans-serif';c.textAlign='center';c.textBaseline='bottom';c.strokeStyle='#11131d';c.lineWidth=4;c.strokeText(mark,cx,my);c.fillStyle=color;c.fillText(mark,cx,my);
   }
   if(isMonster&&(o.id===s.combat||target)&&baseZ<zbuf[Math.max(0,Math.min(w-1,Math.round(cx)))]-.025){
      targetScreen={x:cx,y:Math.max(h*.13,top+sh*.40),size:Math.min(size,h),bottom};
      if(hit>.02){const r=Math.min(size*.29,h*.31),glow=c.createRadialGradient(cx,targetScreen.y,0,cx,targetScreen.y,r);glow.addColorStop(0,'rgba(255,215,155,'+(.40*hit)+')');glow.addColorStop(1,'rgba(255,121,50,0)');c.globalCompositeOperation='screen';c.fillStyle=glow;c.fillRect(cx-r,targetScreen.y-r,r*2,r*2);c.globalCompositeOperation='source-over'}
   }
   c.restore();
 }

 if(fx){c.save();for(let i=0;i<24;i++){let seed=hash(i,s.depth,17),ux=((seed%997)/997+phase*.005*(i%3+1))%1,uy=((seed%587)/587-phase*.009*(i%4+1)+1000)%1;let radius=.45+(seed%5)*.23;c.globalAlpha=(.10+(seed%7)*.035)*shimmer;c.fillStyle=i%4===0?'#d8c29a':'#d0e7e0';c.beginPath();c.arc(ux*w,uy*h,radius,0,Math.PI*2);c.fill()}c.restore()}
 const vignette=c.createRadialGradient(w*.50,h*.49,h*.17,w*.50,h*.49,h*.83);vignette.addColorStop(0,'#00000000');vignette.addColorStop(.7,'#00000030');vignette.addColorStop(1,'#080c15ad');c.fillStyle=vignette;c.fillRect(0,0,w,h);
 if(pose?.recoil){const red=c.createRadialGradient(w/2,h/2,h*.2,w/2,h/2,h*.8);red.addColorStop(0,'rgba(125,20,20,0)');red.addColorStop(1,'rgba(130,20,20,'+(.45*pose.recoil)+')');c.fillStyle=red;c.fillRect(0,0,w,h)}
 handAndWeapon(c,w,h,s,pose);battleEffects(c,w,h,battle,targetScreen);const cross=h/2;c.strokeStyle='#f9e1b4a0';c.lineWidth=1.5;c.beginPath();c.moveTo(w/2-7,cross);c.lineTo(w/2-2,cross);c.moveTo(w/2+2,cross);c.lineTo(w/2+7,cross);c.moveTo(w/2,cross-7);c.lineTo(w/2,cross-2);c.moveTo(w/2,cross+2);c.lineTo(w/2,cross+7);c.stroke()
}
