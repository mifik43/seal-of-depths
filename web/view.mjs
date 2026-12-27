import {HEADINGS,activeSecrets} from './engine.mjs';
import {worldSprite} from './art.mjs';
const SIZE=128,FOV=Math.PI*0.40,HALF=Math.tan(FOV/2);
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
// Original high-resolution stone, timber, ice and volcanic surface textures.
function textures(depth){
 if(cache.has(depth))return cache.get(depth);const t=THEMES[depth-1],out={};
 for(const type of ['wall','torch','relief','floor','ceil']){
  const data=new Uint8ClampedArray(SIZE*SIZE*3);
  for(let py=0;py<SIZE;py++)for(let px=0;px<SIZE;px++){
   const x=px/2,y=py/2,fine=(hash(px,py,depth)%21-10)*.47,grain=(hash(px>>2,py>>2,depth+3)%21-10)*.56,marble=Math.sin(x*.27+Math.sin(y*.19)*2)*3.1+Math.cos(y*.55+x*.36)*1.5;
   let base=type==='ceil'?t.ceil:type==='floor'?t.floor:t.wall,shade=fine+grain+marble;
   if(['wall','torch','relief'].includes(type)){
    const row=Math.floor(y/16),mid=y%16,brick=x+(row%2?16:0),xx=brick%32,chip=hash(Math.floor(brick/32),row,depth)%4;
    const seam=1.1+(hash(Math.floor(x/4),row+43,depth)%5)*.11;
    if(mid<seam||xx<seam){base=t.mortar;shade-=3}
    else if(mid<seam+1.6||xx<seam+1.25){base=t.edge;shade-=13+chip}
    else if(mid>14.1||xx>30.1){shade-=21}
    else {shade+=hash(Math.floor(brick/32),row,depth)%26-13;const nick=Math.sin(x*.59+y*.91+chip)*Math.sin(y*.32);if(nick>.91)shade-=12;}
    const vein=Math.abs(Math.sin(x*.20+y*.27+Math.sin(y*.11)*3));
    if(depth===4&&vein>.96)shade+=18;if(depth===5&&vein>.985)shade+=22;if(depth===6&&(Math.abs(x-8)<.55||Math.abs(x-55)<.55)&&y>10&&y<53)shade+=24;
    if(type==='relief'){
     const ax=Math.abs(x-32),arc=Math.hypot(x-32,y-25);
     if((y>=25&&ax>=21&&ax<=25)||(y<25&&arc>=21&&arc<=25)){base=t.edge;shade+=ax%3*3-10}
     if((y>=25&&ax>18.6&&ax<21)||(y<25&&arc>18.6&&arc<21)){base=t.mortar;shade-=15}
     if(y>=17&&y<=46&&Math.abs(ax-Math.abs(y-31)*.55)<1.25){base=t.light;shade-=27}
     if(y>42&&y<50&&ax<6){base=t.edge;shade-=20}
    }
    if(type==='torch'){
     const d=Math.hypot((x-32)*.85,(y-25)*.67),glow=Math.max(0,1-d/26)*.48,cr=31+Math.sin(y*.56)*2;
     if(y>30&&y<49&&Math.abs(x-32)<2.6){base=y>43?[77,55,43]:[128,88,49];shade+=9}
     else if(y>=16&&y<=32&&Math.abs(x-cr)<(y-14)*.40){base=[255,141+Math.max(0,29-y)*5,61];shade+=4}
     else if(y>=23&&y<=31&&Math.abs(x-32)<2.5){base=[255,244,183];shade=0}
     else if(glow>0)base=base.map((v,i)=>v*(1-glow)+t.light[i]*glow);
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
   let at=(py*SIZE+px)*3;for(let i=0;i<3;i++)data[at+i]=channel(base[i]+shade);
  }
  out[type]=data;
 }
 cache.set(depth,out);return out;
}
function rgb(c,x,y,tex,u,v,light,warm){
 const pix=(y*c.width+x)*4,idx=((v&(SIZE-1))*SIZE+(u&(SIZE-1)))*3,a=c.data;
 a[pix]=channel(tex[idx]*light+warm*17);a[pix+1]=channel(tex[idx+1]*light+warm*8);a[pix+2]=channel(tex[idx+2]*light);a[pix+3]=255;
}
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
 const fx=pose?.fx!==false,phase=pose?.time??0,shimmer=fx?(.97+.03*Math.sin(phase*3.1)+.018*Math.sin(phase*7.9)):1,glows=new Map();
 const lrx=dir.dx-planeX,lry=dir.dy-planeY,rrx=dir.dx+planeX,rry=dir.dy+planeY;
 for(let y=0;y<h;y++){const p=Math.abs(y-mid)+.5,d=(h*.5)/p,ceiling=y<mid;let x0=originX+d*lrx,y0=originY+d*lry,dsx=d*(rrx-lrx)/w,dsy=d*(rry-lry)/w;const light=Math.max(.12,.98/(1+d*.22))*shimmer;for(let x=0;x<w;x++){let u=Math.floor((x0-Math.floor(x0))*SIZE),v=Math.floor((y0-Math.floor(y0))*SIZE);rgb(img,x,y,ceiling?tex.ceil:tex.floor,u,v,light,0);x0+=dsx;y0+=dsy}}
 for(let x=0;x<w;x++){const cx=2*x/w-1,ray=castRay(s.floor.tiles,originX,originY,dir.dx+planeX*cx,dir.dy+planeY*cx);if(!ray){zbuf[x]=999;continue}zbuf[x]=ray.dist;const height=h/ray.dist,top=mid-height/2,bot=mid+height/2,first=Math.max(0,Math.floor(top)),last=Math.min(h,Math.ceil(bot)),u=Math.floor(ray.u*SIZE),torch=hash(ray.x,ray.y,s.depth)%7===0,light=Math.max(.12,1.08/(1+ray.dist*.29))*(ray.side?.82:1)*(torch?shimmer:1);for(let y=first;y<last;y++){let v=Math.min(SIZE-1,Math.max(0,Math.floor((y-top)/height*SIZE)));rgb(img,x,y,torch?tex.torch:hash(ray.x,ray.y,s.depth+7)%3===0?tex.relief:tex.wall,u,v,light,torch?.35:0)}if(fx&&torch&&ray.dist<8&&Math.abs(ray.u-.5)<.09){const k=ray.x+','+ray.y+','+ray.side,old=glows.get(k),error=Math.abs(ray.u-.5);if(!old||error<old.error)glows.set(k,{x,y:top+height*.39,z:ray.dist,error})}}
 c.putImageData(img,0,0);
 if(fx){c.save();c.globalCompositeOperation='screen';for(const g of [...glows.values()].sort((a,b)=>a.z-b.z).slice(0,8)){const r=Math.max(8,Math.min(w*.22,h/g.z*.30)),light=c.createRadialGradient(g.x,g.y,0,g.x,g.y,r);light.addColorStop(0,'rgba(255,172,80,'+(.34*shimmer)+')');light.addColorStop(.38,'rgba(235,135,53,.13)');light.addColorStop(1,'rgba(235,135,53,0)');c.fillStyle=light;c.fillRect(g.x-r,g.y-r,2*r,2*r)}c.restore()}
 const objects=[...s.floor.objects,...activeSecrets(s)].filter(o=>!o.dead&&!o.opened).map(o=>({...o,wx:o.x+.5,wy:o.y+.5}));objects.push({kind:'camp',wx:1.5,wy:1.5},{kind:'guide',wx:1.25,wy:1.25});
 const visible=objects.map(o=>({o,z:(o.wx-originX)*dir.dx+(o.wy-originY)*dir.dy,right:-(o.wx-originX)*dir.dy+(o.wy-originY)*dir.dx})).filter(a=>a.z>(a.o.kind==='guide'||a.o.kind==='camp'?.42:.24)&&a.z<14&&Math.abs(a.right/a.z)<HALF+1).sort((a,b)=>b.z-a.z);
 for(let {o,z,right} of visible){const source=sprite(o,s),scale=o.kind==='boss'?1.05:['chest','cache','trap','camp','secret'].includes(o.kind)?.67:.88,sh=h*scale/z,sw=sh,cx=w/2+right/z*w/(2*HALF),bottom=mid+h*.5/z,top=bottom-sh,left=cx-sw/2,start=Math.max(0,Math.floor(left)),end=Math.min(w,Math.ceil(left+sw));if(start>=end)continue;c.globalAlpha=Math.max(.35,1/(1+z*.10));for(let x=start;x<end;x++){if(z>=zbuf[x]-.025)continue;const u=Math.floor((x-left)/sw*source.width);if(u<0||u>=source.width)continue;c.drawImage(source,u,0,1,source.height,x,top,1,sh)}c.globalAlpha=1;}
 if(fx){c.save();for(let i=0;i<24;i++){let seed=hash(i,s.depth,17),ux=((seed%997)/997+phase*.005*(i%3+1))%1,uy=((seed%587)/587-phase*.009*(i%4+1)+1000)%1;let radius=.45+(seed%5)*.23;c.globalAlpha=(.10+(seed%7)*.035)*shimmer;c.fillStyle=i%4===0?'#d8c29a':'#d0e7e0';c.beginPath();c.arc(ux*w,uy*h,radius,0,Math.PI*2);c.fill()}c.restore()}
 const torchGlow=c.createRadialGradient(w*.50,h*.49,h*.17,w*.50,h*.49,h*.83);torchGlow.addColorStop(0,'#00000000');torchGlow.addColorStop(.7,'#00000030');torchGlow.addColorStop(1,'#080c15ad');c.fillStyle=torchGlow;c.fillRect(0,0,w,h);
 if(pose?.bob){c.save();c.translate(Math.sin(pose.bob)*w*.005,Math.abs(Math.cos(pose.bob))*h*.007);handAndWeapon(c,w,h,s);c.restore()}else handAndWeapon(c,w,h,s);const cross=h/2;c.strokeStyle='#f9e1b4a0';c.lineWidth=1.5;c.beginPath();c.moveTo(w/2-7,cross);c.lineTo(w/2-2,cross);c.moveTo(w/2+2,cross);c.lineTo(w/2+7,cross);c.moveTo(w/2,cross-7);c.lineTo(w/2,cross-2);c.moveTo(w/2,cross+2);c.lineTo(w/2,cross+7);c.stroke()
}
