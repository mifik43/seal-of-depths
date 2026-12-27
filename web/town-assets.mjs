/** Local original character atlases. If unavailable, town-world's procedural figures remain playable. */
export const CITY_ATLASES=Object.freeze({
 iron:Object.freeze(['marshal','founder','caravan','iron-inn','sentry','iron-gate']),
 glade:Object.freeze(['healer','oracle','glade-merchant','gardener','glade-inn','glade-gate'])
});
const assets=new Map(),settled=new Map();
export function loadTownAssets(city){
 if(!Object.hasOwn(CITY_ATLASES,city)||typeof Image==='undefined'||typeof document==='undefined')return Promise.resolve(false);
 if(settled.has(city))return settled.get(city);
 const promise=new Promise(resolve=>{
  const image=new Image();
  image.decoding='async';
  image.onerror=()=>resolve(false);
  image.onload=()=>{
   try{
    if(image.width!==960||image.height!==640){resolve(false);return}
    const cell=320;
    CITY_ATLASES[city].forEach((id,index)=>{
      // Gates keep their procedural architectural silhouette.
      if(index===5)return;
      const source=document.createElement('canvas');source.width=source.height=cell;
      const ctx=source.getContext('2d',{willReadFrequently:true});ctx.drawImage(image,(index%3)*cell,Math.floor(index/3)*cell,cell,cell,0,0,cell,cell);
      const data=ctx.getImageData(0,0,cell,cell).data;let left=cell,right=-1,top=cell,bottom=-1;
      for(let y=0;y<cell;y++)for(let x=0;x<cell;x++)if(data[(y*cell+x)*4+3]>35){left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y)}
      if(right<left||bottom<top)return;
      const w=right-left+1,h=bottom-top+1,scale=Math.min(116/w,178/h),out=document.createElement('canvas');out.width=128;out.height=192;
      out.getContext('2d').drawImage(source,left,top,w,h,(128-w*scale)/2,188-h*scale,w*scale,h*scale);assets.set(id,out);
    });
    resolve(true);
   }catch{resolve(false)}
  };
  image.src='/town-'+city+'-v1.webp';
 });
 settled.set(city,promise);return promise;
}
export const townCharacter=id=>assets.get(id)||null;
