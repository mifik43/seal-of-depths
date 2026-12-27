/** Original terrain palette and roadside details; city architecture is rendered separately. */
const hash=(x,y,n=0)=>((Math.imul(x+17,73856093)^Math.imul(y+11,19349663)^Math.imul(n+29,83492791))>>>0);
const channel=n=>Math.max(0,Math.min(255,n|0));
export function terrainGround(world,x,y,noise,light,texture=null){
 const road=world.terrain==='roads'&&world.roadGrid[Math.floor(y)]?.[Math.floor(x)];
 const mine=world.terrain==='mine',r=mine?79:road?168:99,g=mine?76:road?144:131,b=mine?69:road?99:75;
 const tile=hash(Math.floor(x*6),Math.floor(y*6))%15-7;
 const fine=hash(Math.floor(x*43),Math.floor(y*43),4)%23-11,tex=texture?texture[(((Math.floor(y*128)&127)*128+(Math.floor(x*128)&127))*4)]:112;
 const shade=noise*.28+tile*.50+fine*.33+(tex-112)*(mine?.35:road?.18:.12);return (channel(r*light+shade)<<16)|(channel(g*light+shade)<<8)|channel(b*light+shade);
}
export function mineCeiling(c,w,h,middle,p,dx,dy,lx,ly,texture=null){
 const height=Math.max(1,Math.ceil(middle)),img=c.createImageData(w,height);
 for(let y=0;y<height;y++){const d=(h*.5)/(Math.abs(middle-y)+.7),light=Math.max(.12,.72/(1+d*.19)),stepX=2*d*lx/w,stepY=2*d*ly/w;let x0=p.x+d*(dx-lx),y0=p.y+d*(dy-ly);
  for(let x=0;x<w;x++){let u=Math.floor(x0*12),v=Math.floor(y0*12),noise=hash(u,v)%19-9,crease=(u%12===0||v%12===0)?-10:0,k=(y*w+x)*4;const tx=texture?texture[(((Math.floor(y0*128)&127)*128+(Math.floor(x0*128)&127))*4)]:94;const surface=texture?tx*.68:66;img.data[k]=channel(surface*light+noise*.28+crease*.30);img.data[k+1]=channel((surface+2)*light+noise*.28+crease*.30);img.data[k+2]=channel((surface+4)*light+noise*.28+crease*.30);img.data[k+3]=255;x0+=stepX;y0+=stepY}
 }c.putImageData(img,0,0);
}
export function terrainWall(c,x,w,h,middle,r,world,texture=null){
 const scale=h/r.dist,base=middle+scale*.5,u=r.u,rock=world.terrain==='mine'||hash(r.x,r.y)%4===0,light=(world.terrain==='mine'?Math.max(.16,.88/(1+r.dist*.21)):Math.max(.44,1/(1+r.dist*.07)))*(r.side?.84:1);
 const height=world.terrain==='mine'?1:rock?.38+.11*(hash(r.x,r.y,2)%3):.5+.18*Math.sin(Math.PI*u);
 const top=base-scale*height;
 const color=world.colors[hash(r.x,r.y)%world.colors.length],n=parseInt(color.slice(1),16),rgb=[n>>16&255,n>>8&255,n&255],shade=k=>'rgb('+rgb.map(v=>channel(v*light*k)).join(',')+')';
 c.fillStyle=shade(.86);c.fillRect(x,top,1,base-top);
 if(texture){
  const column=Math.min(texture.width-1,Math.floor(u*texture.width));
  c.drawImage(texture,column,0,1,texture.height,x,top,1,base-top);
  c.fillStyle=rock?'rgba(13,17,20,'+Math.max(0,1-light)+')':'rgba(55,83,40,.61)';
  c.fillRect(x,top,1,base-top);
  if(!rock){c.fillStyle='rgba(15,27,16,'+Math.max(.06,1-light)+')';c.fillRect(x,top,1,base-top)}
  c.fillStyle=shade(.82);c.fillRect(x,top,1,Math.max(1,scale*.016));
  return;
 }
 if(rock){for(let row=1;row<=5;row++){const y=top+(base-top)*row/6+(hash(r.x,r.y,row)%5-2)*scale*.009;c.fillStyle=shade(row%2?1.18:.57);c.fillRect(x,y,1,Math.max(1,scale*.016))}
 if(Math.abs(u-.35)<.04||Math.abs(u-.75)<.025){c.fillStyle=shade(.64);c.fillRect(x,top+(base-top)*.22,1,(base-top)*.42)}
 c.fillStyle=shade(1.13);c.fillRect(x,top,1,Math.max(1,scale*.035));
 }else{for(let row=0;row<5;row++){const y=top+(base-top)*row/5;c.fillStyle=shade(.8+(row%3)*.17);c.fillRect(x,y,1,Math.max(1,(base-top)/5*.84))}if(u<.04||u>.96){c.fillStyle=shade(.50);c.fillRect(x,top+(base-top)*.35,1,(base-top)*.65)}}
}
const pine=(id,x,y)=>({id,kind:'tree',wx:x,wy:y,color:'#52774b'});
const rock=(id,x,y)=>({id,kind:'rock',wx:x,wy:y,color:'#818b88'});
export const outlandProps={
 roads:[pine('road-tree-a',6.25,18.3),pine('road-tree-b',9.7,20.2),pine('road-tree-c',11.3,15.7),pine('road-tree-d',7.1,10.2),pine('road-tree-e',10.2,7.5),pine('road-tree-f',28.4,13.2),pine('road-tree-g',30.1,10.7),pine('road-tree-h',32.3,19.5),rock('road-rock-a',16.2,15.6),rock('road-rock-b',27.2,18.7),rock('road-rock-c',9.6,4.2)],
 'north-mine':[{id:'north-torch',kind:'lantern',wx:6.25,wy:6.4,color:'#c4a06b'},rock('north-rubble',3.3,6.6),rock('north-rubble2',10.3,8.35)],
 'south-mine':[{id:'south-torch',kind:'lantern',wx:6.25,wy:6.4,color:'#c4a06b'},rock('south-rubble',6.3,3.8),rock('south-rubble2',2.3,8.45)]
};

/** Layered distant mountain profiles: fog separates near and far ridges. */
export function distantTerrain(c,w,h,middle,angle){
 const layers=[{base:.14,amplitude:.16,color:'#8caeb0'},{base:.09,amplitude:.16,color:'#748e85'},{base:.02,amplitude:.11,color:'#526e60'}];
 for(let k=0;k<layers.length;k++){
  const layer=layers[k];c.beginPath();c.moveTo(0,middle);
  for(let px=0;px<=w;px+=Math.max(3,Math.floor(w/95))){
   const x=px/w*8+angle*.64,crest=Math.abs(Math.sin(x*1.1+k*.8))*.64+Math.sin(x*2.7+k*1.7)*.18+Math.sin(x*8.3+k*3)*.07+Math.sin(x*19.3)*.033;
   c.lineTo(px,middle-h*(layer.base+layer.amplitude*crest));
  }
  c.lineTo(w,middle);c.closePath();c.fillStyle=layer.color;c.fill();
 }
}
