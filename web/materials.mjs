/** Original generated albedo textures, bundled locally; procedural fallback when an image fails. */
const names=['stone','paving','timber','steel','leather','captain','scholar','smith','merchant','inn','skeleton'],characters=new Set(['captain','scholar','smith','merchant','inn','skeleton']),images=new Map(),canvases=new Map(),pixels=new Map();
let settled=null;
export function loadMaterials(){
 if(settled)return settled;
 if(typeof Image==='undefined')return Promise.resolve(0);
 settled=Promise.all(names.map(name=>new Promise(resolve=>{const img=new Image();img.decoding='async';img.onload=()=>{images.set(name,img);resolve(true)};img.onerror=()=>resolve(false);img.src='/'+(characters.has(name)?'character':'material')+'-'+name+'-v1.webp'}))).then(a=>a.filter(Boolean).length);
 return settled;
}
export function materialCanvas(name,size=256){
 const key=name+':'+size;if(canvases.has(key))return canvases.get(key);
 if(!images.has(name)||typeof document==='undefined')return null;
 const c=document.createElement('canvas');c.width=c.height=size;const g=c.getContext('2d',{alpha:false,willReadFrequently:true});g.drawImage(images.get(name),0,0,size,size);canvases.set(key,c);return c;
}
export function materialPixels(name,size=256){
 const key=name+':'+size;if(pixels.has(key))return pixels.get(key);
 const cv=materialCanvas(name,size);if(!cv)return null;const p=cv.getContext('2d').getImageData(0,0,size,size).data;pixels.set(key,p);return p;
}

export const characterImage=name=>characters.has(name)?images.get(name)||null:null;
