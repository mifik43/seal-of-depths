/** Original regional facades on actual raycast walls, with two-storey height and pitched roofs. */
const CELL=320,REGIONS=Object.freeze({harbor:0,iron:1,glade:2});
const hash=(x,y)=>((Math.imul(x+37,73856093)^Math.imul(y+71,19349663))>>>0);
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const rgb=(hex,k)=>{const n=parseInt(hex.slice(1),16);return 'rgb('+[16,8,0].map(s=>Math.round(((n>>s)&255)*k)).join(',')+')'};
let atlas=null,loading;
export function loadTownArchitecture(){
 if(loading)return loading;
 if(typeof Image==='undefined')return Promise.resolve(false);
 loading=new Promise(resolve=>{
  const image=new Image();image.decoding='async';
  image.onload=()=>{if(image.naturalWidth===CELL*3&&image.naturalHeight===CELL*3)atlas=image;resolve(!!atlas)};
  image.onerror=()=>resolve(false);image.src='/town-facades-v1.webp';
 });return loading;
}
/** Join adjacent facing wall cells into broad facades; a squeezed single cell remains a narrow house. */
export function facadeProfile(tiles,r,pose,city){
 const edge=r.x===0||r.y===0||r.x===tiles[0].length-1||r.y===tiles.length-1;
 const axis=r.side?r.x:r.y,other=r.side?r.y:r.x,anchor=axis-axis%2;
 const tileAt=a=>r.side?tiles[other]?.[a]:tiles[a]?.[other];
 const pair=!edge&&tileAt(anchor)===0&&tileAt(anchor+1)===0;
 const flip=r.side?pose.y>r.y:pose.x<r.x;
 const ux=pair?((flip?1-(axis-anchor):axis-anchor)+r.u)/2:r.u;
 const key=r.side?(pair?anchor:r.x):r.x,ky=r.side?r.y:(pair?anchor:r.y);
 const seed=hash(key,ky),row=Object.hasOwn(REGIONS,city)?REGIONS[city]:0;
 const variant=seed%3;
 // Boundary structures read as city walls, not endless identical cottages. Fortified stone towers.
 const height=edge?(city==='iron'?2.15:1.75)+(seed%3)*.10:1.56+(seed%4)*.12+(pair?.16:0);
 const pitched=edge?0:((city==='iron'?.32:.46)+(seed%3)*.04)*(1-Math.abs(ux*2-1));
 return {edge,height,roofHeight:edge?.18+(ux<.23||ux>.77?.15:0):.10+pitched,region:edge?1:row,variant,u:clamp(ux,0,.999999),seed};
}
function paintedFacade(c,x,top,base,profile,light,world,scale){
 const u=profile.u,body=world.colors[profile.variant%world.colors.length],trim=rgb('#4a3b2b',light);
 c.fillStyle=rgb(body,light);c.fillRect(x,top,1,base-top);
 c.fillStyle=trim;for(const fraction of [.03,.48,.96])c.fillRect(x,top+(base-top)*fraction,1,Math.max(1,scale*.06));
 if(u<.045||u>.955){c.fillRect(x,top,1,base-top);return}
 for(const level of [.09,.57]){
  if((u>.14&&u<.36)||(u>.64&&u<.86)||level>.5&&u>.40&&u<.60){
   const y=top+(base-top)*level,sh=(base-top)*(level>.5&&u>.40&&u<.60?.39:.30);
   c.fillStyle=rgb('#473729',light);c.fillRect(x,y,1,sh);
   c.fillStyle=rgb('#30434a',light);c.fillRect(x,y+sh*.08,1,sh*.82);
   c.fillStyle=rgb('#cfad78',light);c.fillRect(x,y+sh*.52,1,Math.max(1,scale*.018));c.fillRect(x,y+sh*.92,1,Math.max(1,scale*.025));
  }
 }
}
/** One opaque projected column; no change to wall collision, NPC occlusion or game state. */
export function drawTownBuilding(c,x,r,pose,world,city,middle,h){
 const p=facadeProfile(world.tiles,r,pose,city),scale=h/r.dist,base=middle+scale*.50,top=base-scale*p.height,roof=top-scale*p.roofHeight;
 const light=Math.max(.56,1/(1+r.dist*.043))*(r.side?.79:.97);
 if(atlas){
  const sx=p.variant*CELL+Math.min(CELL-1,Math.floor(p.u*CELL));
  c.drawImage(atlas,sx,p.region*CELL,1,CELL,x,top,1,base-top);
  c.fillStyle='rgba(12,18,22,'+clamp(1-light,0,.75)+')';c.fillRect(x,top,1,base-top);
 }else paintedFacade(c,x,top,base,p,light,world,scale);
 // Eaves cast a real silhouette into the sky above the multi-storey surface.
 const tile=world.roof[p.variant%world.roof.length];
 const shade=p.edge?'#777770':tile;
 c.fillStyle=rgb(shade,light*1.08);c.fillRect(x,roof,1,top-roof);
 const bands=p.edge?2:6;
 for(let j=1;j<=bands;j++){
  const y=roof+(top-roof)*j/(bands+1);
  c.fillStyle=rgb(p.edge?'#484b49':'#312c29',light);c.fillRect(x,y,1,Math.max(1,scale*.013));
  if(!p.edge&&((Math.floor(p.u*16)+j)%3===0)){c.fillStyle=rgb(tile,light*.77);c.fillRect(x,y+scale*.016,1,Math.max(1,(top-roof)/(bands+1)-scale*.023));}
 }
 c.fillStyle=rgb('#332b27',light);c.fillRect(x,top,1,Math.max(1,scale*.075));
 c.fillStyle=rgb('#ae9779',light*.87);c.fillRect(x,top+scale*.02,1,Math.max(1,scale*.016));
 // Lower plinth soft shadow adds visual weight where houses meet the paving.
 c.fillStyle='rgba(18,18,18,.24)';c.fillRect(x,base-scale*.055,1,Math.max(1,scale*.055));
}

/** Actual transparent original exterior props: no opaque sprite background. */
export function outlandAssetIndex(n){
 if(!n)return null;
 if(n.kind==='tree')return 0;
 if(n.kind==='rock')return 1;
 if(n.kind==='herb')return 2;
 if(n.kind==='ore')return 3;
 if(n.kind==='portal'||n.service==='gate'||n.id==='gate'){
  return n.target==='north-mine'||n.target==='south-mine'?4:5;
 }
 return null;
}
const propSprites=new Map();let propsLoading;
export function loadOutlandAssets(){
 if(propsLoading)return propsLoading;
 if(typeof Image==='undefined'||typeof document==='undefined')return Promise.resolve(false);
 propsLoading=new Promise(resolve=>{
  const image=new Image();image.decoding='async';image.onerror=()=>resolve(false);
  image.onload=()=>{
   try{
    if(image.naturalWidth!==3*CELL||image.naturalHeight!==2*CELL){resolve(false);return}
    const tile=document.createElement('canvas');tile.width=tile.height=CELL;
    const c=tile.getContext('2d',{willReadFrequently:true});
    for(let i=0;i<6;i++){
     c.clearRect(0,0,CELL,CELL);c.drawImage(image,(i%3)*CELL,Math.floor(i/3)*CELL,CELL,CELL,0,0,CELL,CELL);
     const data=c.getImageData(0,0,CELL,CELL).data;
     let x0=CELL,y0=CELL,x1=0,y1=0;
     for(let y=0;y<CELL;y++)for(let x=0;x<CELL;x++)if(data[(y*CELL+x)*4+3]>22){x0=Math.min(x,x0);x1=Math.max(x,x1);y0=Math.min(y,y0);y1=Math.max(y,y1)}
     if(x1<x0||y1<y0)continue;
     const sprite=document.createElement('canvas');sprite.width=x1-x0+1;sprite.height=y1-y0+1;
     sprite.getContext('2d').drawImage(tile,x0,y0,sprite.width,sprite.height,0,0,sprite.width,sprite.height);
     propSprites.set(i,sprite);
    }
    resolve(propSprites.size===6);
   }catch{resolve(false)}
  };
  image.src='/town-outland-v1.webp';
 });return propsLoading;
}
export function outlandImage(n){const index=outlandAssetIndex(n);return index===null?null:propSprites.get(index)||null}

/** Gate is painted into the raycast solid surface, never a floating billboard.
 * u is the ray's horizontal coordinate on the face; base matches the ground. */
export function drawPortalWallColumn(c,x,r,n,middle,h,mine=false){
 const scale=h/r.dist,base=middle+scale*.5,u=r.u;
 const height=mine?1:1.56,top=base-scale*height,archWidth=mine?.36:.36,offset=Math.abs(u-.5),openingHeight=(mine?.60:.86)+(mine?.27:.37)*Math.sqrt(Math.max(0,1-(offset/archWidth)**2)),doorTop=base-scale*openingHeight;
 const light=Math.max(.42,1/(1+r.dist*.06))*(r.side?.93:1);
 c.fillStyle=rgb(mine?'#626c69':'#80796a',light);c.fillRect(x,top,1,base-top);
 // Masonry courses and sill in the wall around the arch.
 for(let i=1;i<7;i++){const y=top+scale*height*i/7;c.fillStyle=rgb('#4c4a43',light);c.fillRect(x,y,1,Math.max(1,scale*.015))}
 if(offset<archWidth+.075){
  c.fillStyle=rgb(mine?'#a1a39a':'#b8a47d',light);c.fillRect(x,doorTop-scale*.09,1,base-doorTop+scale*.09);
  if(offset<archWidth){
   const shade=offset>archWidth-.07?'#313b37':'#132321';c.fillStyle=rgb(shade,light);c.fillRect(x,doorTop,1,base-doorTop);
   // Uneven timber strips along side jambs, dark passage in the centre.
   if(!mine&&offset>archWidth-.055){c.fillStyle=rgb('#594332',light);c.fillRect(x,doorTop+scale*.04,1,base-doorTop-scale*.04)}
   c.fillStyle=rgb('#797166',light);c.fillRect(x,base-scale*.035,1,Math.max(1,scale*.035));
  }
 }
 // Fixed lintel / stone crown; no floating signage and no fake walkable gap.
 c.fillStyle=rgb('#b5aa92',light);c.fillRect(x,top,1,Math.max(1,scale*.045));
}
