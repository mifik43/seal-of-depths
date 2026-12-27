import {HEADINGS} from './engine.mjs';
import {worldSprite} from './art.mjs';
const SIZE=64,FOV=Math.PI*0.40,HALF=Math.tan(FOV/2);
const THEMES=[
 {wall:[76,91,91],edge:[130,145,133],mortar:[30,43,47],floor:[66,77,73],ceil:[31,40,44],light:[255,198,130]},
 {wall:[68,91,65],edge:[126,145,98],mortar:[30,47,37],floor:[65,85,51],ceil:[31,44,33],light:[201,240,153]},
 {wall:[85,64,78],edge:[143,104,121],mortar:[40,30,46],floor:[75,53,64],ceil:[32,24,39],light:[242,171,139]},
 {wall:[62,91,117],edge:[145,183,203],mortar:[27,45,65],floor:[70,99,118],ceil:[29,47,65],light:[186,229,255]},
 {wall:[111,73,55],edge:[170,116,76],mortar:[47,28,30],floor:[94,60,44],ceil:[49,29,25],light:[255,174,87]},
 {wall:[78,67,113],edge:[142,125,185],mortar:[34,28,58],floor:[65,57,88],ceil:[31,24,48],light:[217,183,255]}
];
const cache=new Map();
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
function textures(depth){if(cache.has(depth))return cache.get(depth);let t=THEMES[depth-1],out={};for(let type of ['wall','torch','relief','floor','ceil']){let data=new Uint8ClampedArray(SIZE*SIZE*3);for(let y=0;y<SIZE;y++)for(let x=0;x<SIZE;x++){
 const rand=hash(x,y,depth)%17-8,mid=(y%16),brick=x+(Math.floor(y/16)%2?16:0),xx=brick%32;let base=type==='ceil'?t.ceil:type==='floor'?t.floor:t.wall,shade=rand;
 if(type==='wall'||type==='torch'||type==='relief'){
 if(mid<2||xx<2)base=t.mortar;else if(mid===2||xx===2){base=t.edge;shade-=10}else if(mid>=14||xx>=30)shade-=16;else{shade+=hash(Math.floor(brick/32),Math.floor(y/16),depth)%19-9;shade+=Math.sin(x*.52+y*.32)*3}
 if(depth===4&&((x+y*2)%28<2))shade+=15;
 if(depth===5&&((x+Math.floor(y/5)*3)%41<2))shade+=9;
 if(depth===6&&(x===8||x===55)&&y>10&&y<53)shade+=17;
 if(type==='relief'){
 const ax=Math.abs(x-32),arc=Math.hypot((x-32)*1.0,(y-25)*1.0);
 if((y>=25&&ax>=21&&ax<=25)||(y<25&&arc>=21&&arc<=25)){base=t.edge;shade+=ax%3*3-8}
 if((y>=25&&ax>18&&ax<21)||(y<25&&arc>18&&arc<21)){base=t.mortar;shade-=12}
 if(y>=17&&y<=46&&Math.abs(ax-Math.abs(y-31)*.55)<1.7){base=t.light;shade-=42}
 if(y>42&&y<48&&ax<6){base=t.edge;shade-=15}
 }
 if(type==='torch'){const d=Math.hypot((x-32)*.85,(y-25)*.67);let glow=Math.max(0,1-d/24)*.42;let cr=31+Math.sin(y*.45)*2;if(y>29&&y<46&&Math.abs(x-32)<3){base=[111,74,45];shade+=9}else if(y>=17&&y<=32&&Math.abs(x-cr)<(y-14)*.45){base=[255,163+Math.max(0,28-y)*3,71];shade+=4}else if(y>=23&&y<=32&&Math.abs(x-32)<3){base=[255,242,179];shade=0}else if(glow>0)base=base.map((v,i)=>v*(1-glow)+t.light[i]*glow)}
 }else{
 let c=type==='floor'?16:32; if(x%32<2||y%32<2)base=t.mortar;else if(x%32===2||y%32===2)shade+=12;else shade+=hash(Math.floor(x/c),Math.floor(y/c),depth)%23-11; if(type==='floor'&&Math.abs((x%32)-16)+Math.abs((y%32)-16)<4){base=t.edge;shade-=39}
 if(depth===4&&(x+y)%23===0)shade+=8;if(depth===5&&(x+(y>>2))%25===0)shade+=7;
 }
 let at=(y*SIZE+x)*3;for(let i=0;i<3;i++)data[at+i]=channel(base[i]+shade);
 }out[type]=data}cache.set(depth,out);return out}
function rgb(c,x,y,tex,u,v,light,warm){const pix=(y*c.width+x)*4,idx=((v&63)*64+(u&63))*3;const a=c.data;a[pix]=channel(tex[idx]*light+warm*12);a[pix+1]=channel(tex[idx+1]*light+warm*6);a[pix+2]=channel(tex[idx+2]*light);a[pix+3]=255}
const spriteCache=new Map();
function sprite(o,s){const hp=o.hp??0,max=o.maxHp??0,k=[s.depth,o.kind,o.variant,o.elite,hp,max].join(':');if(!spriteCache.has(k)){if(spriteCache.size>100)spriteCache.clear();spriteCache.set(k,worldSprite(o,s))}return spriteCache.get(k)}
function shape(c,p,col,stroke,width=1){c.beginPath();p.forEach(([x,y],i)=>i?c.lineTo(x,y):c.moveTo(x,y));c.closePath();c.fillStyle=col;c.fill();if(stroke){c.lineWidth=width;c.strokeStyle=stroke;c.stroke()}}
function handAndWeapon(c,w,h,s){c.save();c.translate(w,h);const scale=Math.min(w/680,h/410);c.scale(scale,scale);let c1='#bb9978',dark='#594737',cloak='#446b66';shape(c,[[-128,0],[-100,-41],[-72,-53],[-47,-23],[-22,0]],cloak,'#172a32',3);shape(c,[[-103,-41],[-87,-60],[-76,-65],[-63,-46],[-69,-26],[-89,-25]],c1,dark,2);
 if(s.classId==='mage'||s.classId==='cleric'){shape(c,[[-81,-53],[-55,-173],[-47,-171],[-72,-48]],'#936b41','#e0ba78',2);let g=c.createRadialGradient(-51,-181,1,-51,-181,33);g.addColorStop(0,'#e1c0ff99');g.addColorStop(1,'#e1c0ff00');c.fillStyle=g;c.fillRect(-87,-218,72,72);shape(c,[[-51,-202],[-31,-181],[-52,-161],[-71,-181]],'#9c8ac6','#e8d4ff',2);shape(c,[[-51,-202],[-31,-181],[-51,-180]],'#d6c6fb')}
 else if(s.classId==='ranger'){c.beginPath();c.arc(-111,-73,86,-Math.PI*.52,Math.PI*.5);c.strokeStyle='#cbaa71';c.lineWidth=8;c.stroke();c.beginPath();c.moveTo(-111,-159);c.lineTo(-111,13);c.strokeStyle='#d5c7a6';c.lineWidth=2;c.stroke();shape(c,[[-139,-72],[-30,-105],[-25,-100],[-136,-66]],'#aa8053','#d6b17e',1)}
 else{shape(c,[[-85,-53],[-100,-94],[-131,-223],[-118,-244],[-102,-220],[-62,-67]],'#b2c2c4','#f3e7d0',2);shape(c,[[-118,-244],[-102,-220],[-62,-67],[-75,-62]],'#758c98');shape(c,[[-118,-234],[-111,-217],[-74,-82],[-79,-84]],'#e4e6d9');shape(c,[[-104,-89],[-58,-76],[-62,-66],[-107,-79]],'#d6ae6e','#e7c78c',2)}
 c.restore()}
export function cameraPose(s){return {x:s.x+.5,y:s.y+.5,angle:s.heading*Math.PI/2}}
export function interpolateCamera(from,to,t){const f=Math.max(0,Math.min(1,t)),ease=f*f*(3-2*f),delta=Math.atan2(Math.sin(to.angle-from.angle),Math.cos(to.angle-from.angle));return {x:from.x+(to.x-from.x)*ease,y:from.y+(to.y-from.y)*ease,angle:from.angle+delta*ease}}
export function renderView(canvas,s,pose=null){
 const w=canvas.width=pose?.moving?420:700,h=canvas.height=pose?.moving?252:420,c=canvas.getContext('2d',{alpha:false}),t=THEMES[s.depth-1],tex=textures(s.depth);
 const originX=pose?.x??s.x+.5,originY=pose?.y??s.y+.5,angle=pose?.angle??s.heading*Math.PI/2,dir={dx:Math.cos(angle),dy:Math.sin(angle)},planeX=-dir.dy*HALF,planeY=dir.dx*HALF,mid=h*(.5+(pose?.pitch||0)),img=c.createImageData(w,h),zbuf=new Float32Array(w);
 const shimmer=pose?.moving?(.96+.04*Math.sin((pose.bob||0)*1.6)):1;
 const lrx=dir.dx-planeX,lry=dir.dy-planeY,rrx=dir.dx+planeX,rry=dir.dy+planeY;
 for(let y=0;y<h;y++){const p=Math.abs(y-mid)+.5,d=(h*.5)/p,ceiling=y<mid;let x0=originX+d*lrx,y0=originY+d*lry,dsx=d*(rrx-lrx)/w,dsy=d*(rry-lry)/w;const light=Math.max(.12,.98/(1+d*.22))*shimmer;for(let x=0;x<w;x++){let u=Math.floor((x0-Math.floor(x0))*64),v=Math.floor((y0-Math.floor(y0))*64);rgb(img,x,y,ceiling?tex.ceil:tex.floor,u,v,light,0);x0+=dsx;y0+=dsy}}
 for(let x=0;x<w;x++){const cx=2*x/w-1,ray=castRay(s.floor.tiles,originX,originY,dir.dx+planeX*cx,dir.dy+planeY*cx);if(!ray){zbuf[x]=999;continue}zbuf[x]=ray.dist;const height=h/ray.dist,top=mid-height/2,bot=mid+height/2,first=Math.max(0,Math.floor(top)),last=Math.min(h,Math.ceil(bot)),u=Math.floor(ray.u*64),torch=hash(ray.x,ray.y,s.depth)%7===0,light=Math.max(.12,1.08/(1+ray.dist*.29))*(ray.side?.82:1)*(torch?shimmer:1);for(let y=first;y<last;y++){let v=Math.min(63,Math.max(0,Math.floor((y-top)/height*64)));rgb(img,x,y,torch?tex.torch:hash(ray.x,ray.y,s.depth+7)%3===0?tex.relief:tex.wall,u,v,light,torch?.35:0)}}
 c.putImageData(img,0,0);
 const objects=s.floor.objects.filter(o=>!o.dead&&!o.opened).map(o=>({...o,wx:o.x+.5,wy:o.y+.5}));objects.push({kind:'camp',wx:1.5,wy:1.5},{kind:'guide',wx:1.25,wy:1.25});
 const visible=objects.map(o=>({o,z:(o.wx-originX)*dir.dx+(o.wy-originY)*dir.dy,right:-(o.wx-originX)*dir.dy+(o.wy-originY)*dir.dx})).filter(a=>a.z>.24&&a.z<14&&Math.abs(a.right/a.z)<HALF+1).sort((a,b)=>b.z-a.z);
 for(let {o,z,right} of visible){const source=sprite(o,s),scale=o.kind==='boss'?1.05:['chest','cache','trap','camp'].includes(o.kind)?.65:.88,sh=h*scale/z,sw=sh,cx=w/2+right/z*w/(2*HALF),bottom=mid+h*.5/z,top=bottom-sh,left=cx-sw/2,start=Math.max(0,Math.floor(left)),end=Math.min(w,Math.ceil(left+sw));if(start>=end)continue;c.globalAlpha=Math.max(.35,1/(1+z*.10));for(let x=start;x<end;x++){if(z>=zbuf[x]-.025)continue;const u=Math.floor((x-left)/sw*source.width);if(u<0||u>=source.width)continue;c.drawImage(source,u,0,1,source.height,x,top,1,sh)}c.globalAlpha=1;}
 const torchGlow=c.createRadialGradient(w*.50,h*.49,h*.17,w*.50,h*.49,h*.83);torchGlow.addColorStop(0,'#00000000');torchGlow.addColorStop(.7,'#00000030');torchGlow.addColorStop(1,'#080c15ad');c.fillStyle=torchGlow;c.fillRect(0,0,w,h);
 if(pose?.bob){c.save();c.translate(Math.sin(pose.bob)*w*.005,Math.abs(Math.cos(pose.bob))*h*.007);handAndWeapon(c,w,h,s);c.restore()}else handAndWeapon(c,w,h,s);const cross=h/2;c.strokeStyle='#f9e1b4a0';c.lineWidth=1.5;c.beginPath();c.moveTo(w/2-7,cross);c.lineTo(w/2-2,cross);c.moveTo(w/2+2,cross);c.lineTo(w/2+7,cross);c.moveTo(w/2,cross-7);c.lineTo(w/2,cross-2);c.moveTo(w/2,cross+2);c.lineTo(w/2,cross+7);c.stroke()
}
