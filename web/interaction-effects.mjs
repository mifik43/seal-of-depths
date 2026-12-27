import {ITEMS} from './engine.mjs';
import {dungeonImage,chestArtwork,itemImage} from './dungeon-assets.mjs';
import {drawChest,chestFrame} from './scene-props.mjs';
export const INTERACTION_MS=1450;
const clamp=t=>Math.max(0,Math.min(1,t));
const ease=t=>1-(1-clamp(t))**3;
const labels={buy:'Покупка',sell:'Продажа',craft:'Создан предмет',upgrade:'Предмет усилен',bless:'Благословение',rest:'Отдых',loot:'Добыча',secret:'Древняя тайна',guild:'Гильдия',haggle:'Торг',use:'Использован предмет',equip:'Снаряжение',disarm:'Ловушка обезврежена',quest:'Награда за поручение'};
const props={buy:'shop',sell:'shop',craft:'altar',upgrade:'altar',bless:'shrine',rest:'camp',loot:'chest',secret:'secret',guild:'shop',haggle:'shop',use:null,equip:null,disarm:'trap',quest:'cache'};
export function interactionSnapshot(s){return {gold:s.gold,hp:s.hp,mp:s.mp,inventory:{...s.inventory},enhancements:{...s.enhancements},equip:{...s.equip},depth:s.depth,chests:s.chests,
 openedLoot:(s.floor?.objects||[]).filter(o=>['chest','cache'].includes(o.kind)&&o.opened).map(o=>o.id)}}
export function interactionOutcome(kind,id,before,s){
 if(!Object.hasOwn(labels,kind))return null;
 // D20 cache attempts can complete a roll without opening the cache. Only
 // the authoritative transition of a real chest/cache permits a loot scene.
 let openedChest=null;
 if(kind==='loot'){
  if(before.depth!==s.depth||!(s.chests>before.chests))return null;
  const old=new Set(before.openedLoot||[]),opened=(s.floor?.objects||[]).find(o=>['chest','cache'].includes(o.kind)&&o.opened&&!old.has(o.id));
  if(!opened)return null;
  openedChest={id:opened.id,kind:opened.kind,x:opened.x,y:opened.y};
 }
 const gold=s.gold-before.gold,hp=s.hp-before.hp,mp=s.mp-before.mp,deltas=Object.keys({...before.inventory,...s.inventory}).map(k=>({id:k,delta:(s.inventory[k]||0)-(before.inventory[k]||0)})).filter(v=>v.delta);
 const item=id&&Object.hasOwn(ITEMS,id)?id:deltas.find(d=>d.delta>0)?.id??null;
 const n=item?deltas.find(d=>d.id===item)?.delta??0:0,rank=item?s.enhancements?.[item]||0:0;
 const name=item?ITEMS[item].name:null,parts=[];
 if(openedChest){for(const v of deltas.filter(d=>d.delta>0&&Object.hasOwn(ITEMS,d.id)))parts.push(ITEMS[v.id].name+' +'+v.delta)}
 else if(name&&n)parts.push(name+' '+(n>0?'+':'−')+Math.abs(n));else if(kind==='upgrade'&&name)parts.push(name+' +'+rank);else if(name)parts.push(name);
 if(gold)parts.push((gold>0?'+':'−')+Math.abs(gold)+' золота');
 if(hp>0)parts.push('+'+hp+' HP');if(mp>0)parts.push('+'+mp+' MP');
 if(kind==='haggle')parts.push(s.d20?.haggle==='won'?'Скидка 15%':'Торговец не уступил');
 if(kind==='secret')parts.push(s.log?.[0]||'Тайна исследована');
 return {kind,item,delta:n,gold,hp,mp,deltas,depth:before.depth,title:openedChest?(openedChest.kind==='cache'?'Тайник открыт':'Сундук открыт'):labels[kind],detail:parts.join(' · ')||s.log?.[0]||'Действие выполнено',prop:openedChest?.kind||props[kind],openedChest};
}
export function interactionFrame(result,elapsed){
 const t=clamp(elapsed/INTERACTION_MS),fade=Math.min(1,t*8,(1-t)*5),motion=ease((t-.05)/.55),reveal=ease((t-.38)/.3);
 return {result,t,fade,motion,reveal,chest:result.openedChest?chestFrame(t):null,done:t>=1};
}
function glow(c,x,y,r,color,a){if(r<1)return;const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,color+a);g.addColorStop(1,color+'00');c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2)}
function icon(c,id,x,y,size,alpha=1){if(!id)return;const it=ITEMS[id],image=itemImage(id,it?.type);c.save();c.globalAlpha*=alpha;if(image)c.drawImage(image,x-size/2,y-size/2,size,size);else{c.fillStyle='#ffe2a5';c.font='bold '+size*.5+'px system-ui';c.textAlign='center';c.textBaseline='middle';c.fillText(id==='gold'?'◉':it?.icon||'✦',x,y)}c.restore()}
function render(c,w,h,f){
 const {result:r,t,fade,motion,reveal}=f,cx=w/2,cy=h*.49,sc=Math.min(w/680,h/420);c.clearRect(0,0,w,h);c.save();
 c.globalAlpha=fade;const bg=c.createRadialGradient(cx,cy,h*.12,cx,cy,h*.8);bg.addColorStop(0,'rgba(9,12,16,.22)');bg.addColorStop(1,'rgba(7,10,14,.91)');c.fillStyle=bg;c.fillRect(0,0,w,h);
 const trade=['buy','sell','haggle'].includes(r.kind),craft=['craft','upgrade'].includes(r.kind),heal=['bless','rest','use'].includes(r.kind),tone=trade?'#efba5c':craft?'#b8a0f4':heal?'#88e2b9':'#e7d19f';
 if(r.prop&&!r.openedChest){const o=dungeonImage({kind:r.prop,variant:0},r.depth);if(o){const size=Math.min(w*.38,h*.61);c.save();c.globalAlpha*=.78;c.drawImage(o,cx-size/2,cy+h*.20-size*.83,size,size);c.restore()}}
 if(r.openedChest){
  // Original carved chests return. The matching empty open artwork is
  // blended through a short latch-opening transition, then the actual rewards rise.
  const chest=f.chest||chestFrame(t),size=Math.min(w*.62,h*.81),baseY=h*.83,cache=r.openedChest.kind==='cache';
  const [closed,opened]=[chestArtwork(cache,false),chestArtwork(cache,true)];
  let cavity={x:cx,y:baseY-size*.34};
  if(closed&&opened){
   const progress=chest.open,blend=progress*progress*(3-2*progress);
   const alpha=c.globalAlpha;
   c.save();c.globalAlpha=alpha*(1-blend);c.drawImage(closed,cx-size/2,baseY-size,size,size);c.restore();
   c.save();c.globalAlpha=alpha*blend;c.drawImage(opened,cx-size/2,baseY-size,size,size);c.restore();
  }else cavity=drawChest(c,cx,h*.72,size,{open:chest.open,cache});
  if(chest.reveal>0){
   glow(c,cavity.x,cavity.y,h*.24,tone,'36');
   const gained=r.deltas.filter(d=>d.delta>0).slice(0,4);if(r.gold>0)gained.push({id:'gold'});
   const spacing=Math.min(w*.105,h*.19),iconSize=Math.min(h*.18,w*.135);
   gained.forEach((v,i)=>{const shift=i-(gained.length-1)/2;
    const spread=chest.reveal,px=cavity.x+shift*spacing*spread,py=cavity.y-chest.reveal*h*.24-Math.abs(shift)*h*.025;
    icon(c,v.id,px,py,iconSize*(.4+.6*spread),Math.min(1,spread*1.6));
   });
  }
 }else if(trade){
  const buying=r.kind!=='sell',p=ease(t*1.35),dir=buying?1:-1;
  for(let i=0;i<5;i++){const v=clamp((t-i*.045)/.55),x=cx+dir*w*.35*(1-2*v),y=cy-h*.12-Math.sin(v*Math.PI)*h*.18-i*3*sc;icon(c,'gold',x,y,Math.max(20,46*sc),Math.sin(v*Math.PI))}
  if(r.item){const x=cx-dir*w*.34*(1-2*p),y=cy-h*.02-Math.sin(p*Math.PI)*h*.11;icon(c,r.item,x,y,Math.min(h*.28,w*.23),Math.sin(clamp(t*1.4)*Math.PI)*.8+.2)}
 }else if(craft){
  const ingredients=r.deltas.filter(d=>d.delta<0).slice(0,4);
  ingredients.forEach((v,i)=>{const a=i/(Math.max(1,ingredients.length))*Math.PI*2+t*2.7,radius=(1-motion)*Math.min(w,h)*.34;icon(c,v.id,cx+Math.cos(a)*radius,cy+Math.sin(a)*radius*.55,Math.min(h*.17,w*.19),1-reveal)});
  if(r.item&&reveal>.05){glow(c,cx,cy-Math.sin(t*Math.PI)*h*.08,h*.34,tone,'80');icon(c,r.item,cx,cy-h*.04-Math.sin(t*Math.PI)*h*.10,Math.min(h*.38,w*.27)*(.6+.4*reveal),reveal)}
 }else if(heal){
  c.globalCompositeOperation='screen';glow(c,cx,cy,h*.55,tone,'66');
  for(let i=0;i<3;i++){const q=(t+i*.18)%1,rx=Math.min(w*.47,h*.43)*q,ry=rx*.29;c.globalAlpha=fade*(1-q)*.8;c.strokeStyle=tone;c.lineWidth=2.5*sc;c.beginPath();c.ellipse(cx,cy+h*.13-q*h*.38,rx,ry,0,0,Math.PI*2);c.stroke()}
  c.globalCompositeOperation='source-over';c.globalAlpha=fade;if(r.item)icon(c,r.item,cx,cy,h*.28,reveal);
 }else{
  const gained=r.deltas.filter(d=>d.delta>0).slice(0,4);if(r.gold>0)gained.push({id:'gold'});gained.forEach((v,i)=>{const a=(i-(gained.length-1)/2)*.75;icon(c,v.id,cx+Math.sin(a)*w*.22*reveal,cy-h*.18*reveal+Math.cos(a)*h*.04,Math.min(h*.22,w*.17),reveal)});
 }
 // Small bounded particles and soft light, no flashes/strobe.
 if(!f.reduced){c.globalAlpha=fade*.72;for(let i=0;i<26;i++){const a=i*2.399963+t*.5,radius=(.10+(i%7)*.035+motion*.17)*Math.min(w,h);const x=cx+Math.cos(a)*radius,y=cy+Math.sin(a)*radius*.6-t*h*.10;c.fillStyle=i%4?tone:'#fff1d2';c.beginPath();c.arc(x,y,(1+i%3)*sc,0,Math.PI*2);c.fill()}}
 c.restore();
}
/** A single overlay per scene. Outcomes are committed first; animation cannot reapply rewards. */
export function createInteractionPlayer(scene){
 const wrap=scene.parentElement,layer=document.createElement('div'),canvas=document.createElement('canvas'),caption=document.createElement('div'),heading=document.createElement('strong'),detail=document.createElement('span');
 layer.className='interaction-layer';layer.hidden=true;canvas.setAttribute('aria-hidden','true');canvas.className='interaction-canvas';caption.className='interaction-caption';caption.setAttribute('role','status');caption.append(heading,detail);layer.append(canvas,caption);wrap.append(layer);
 let frame=null,timer=null,active=null;
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 function stop(){if(frame!==null)cancelAnimationFrame(frame);frame=null;clearTimeout(timer);timer=null;active=null;layer.hidden=true}
 function play(result){if(!result)return;stop();active=result;heading.textContent=result.title;detail.textContent=result.detail;layer.hidden=false;canvas.width=700;canvas.height=420;const c=canvas.getContext('2d'),rect=scene.getBoundingClientRect(),visible=Math.max(0,Math.min(innerHeight,rect.bottom)-Math.max(0,rect.top));layer.classList.toggle('floating',visible<rect.height*.72);if(reduced.matches||document.hidden){c.clearRect(0,0,700,420);if(result.openedChest&&!document.hidden)render(c,700,420,{...interactionFrame(result,INTERACTION_MS*.8),fade:1,reduced:true,chest:{open:1,reveal:1}});timer=setTimeout(stop,INTERACTION_MS);return}
 const start=performance.now();let last=0;
 function step(now){frame=null;if(document.hidden||!active||!scene.isConnected||scene.getBoundingClientRect().width===0){stop();return}const f=interactionFrame(result,now-start);if(f.done){stop();return}if(now-last>=27){last=now;render(c,700,420,f)}frame=requestAnimationFrame(step)}
 frame=requestAnimationFrame(step)}
 document.addEventListener('visibilitychange',()=>{if(document.hidden)stop()});reduced.addEventListener?.('change',()=>{if(reduced.matches)stop()});
 return {play,stop,get active(){return !!active}};
}
