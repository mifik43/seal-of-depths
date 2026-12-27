/** Original atlases, loaded from bundled same-origin WebP. Map icons remain intentionally schematic. */
export const DUNGEON_ATLASES=Object.freeze({
 early:{columns:3,rows:3},late:{columns:3,rows:3},boss:{columns:3,rows:2},props:{columns:3,rows:3},openchests:{columns:1,rows:2},elite:{columns:3,rows:3},poses:{columns:3,rows:3},items:{columns:3,rows:3}
});
const loaded=new Map(),cells=new Map();let loading;
export function dungeonAsset(o,depth){
 if(!o||!Number.isInteger(depth)||depth<1||depth>6)return null;
 if(o.kind==='boss')return depth===3?{atlas:'elite',index:6}:{atlas:'boss',index:depth-1};
 if(o.kind==='enemy'&&o.elite)return {atlas:'elite',index:depth-1};
 if(o.kind==='trap')return {atlas:'elite',index:7};
 if(o.kind==='altar'&&depth>=4)return {atlas:'elite',index:8};
 if(o.kind==='enemy'&&Number.isInteger(o.variant)&&o.variant>=0&&o.variant<=2)return {atlas:depth<=3?'early':'late',index:((depth-1)%3)*3+o.variant};
 if(o.kind==='secret')return {atlas:'props',index:[7,3,8][o.variant??0]??7};
 const index={altar:0,shrine:1,chest:2,cache:3,exit:4,camp:5,shop:6}[o.kind];
 return Number.isInteger(index)?{atlas:'props',index}:null;
}
export function loadDungeonAssets(){
 if(loading)return loading;if(typeof Image==='undefined')return Promise.resolve(0);
 loading=Promise.all(Object.keys(DUNGEON_ATLASES).map(key=>new Promise(resolve=>{
  const img=new Image();img.decoding='async';img.onload=()=>{loaded.set(key,img);resolve(true)};img.onerror=()=>resolve(false);img.src='/dungeon-'+key+'-v1.webp';
 }))).then(r=>r.filter(Boolean).length);
 return loading;
}
export function dungeonImage(o,depth){
 return atlasCell(dungeonAsset(o,depth));
}
// Keep the previous ornate chest atlas exactly as it was. Opened sprites
// are matched companion artwork; all reward authority remains in engine.mjs.
export function chestArtwork(cache=false,opened=false){
 return atlasCell({atlas:opened?'openchests':'props',index:opened?(cache?1:0):(cache?3:2)});
}
function atlasCell(a){
 if(!a||!loaded.has(a.atlas)||typeof document==='undefined')return null;
 const key=a.atlas+':'+a.index;if(cells.has(key))return cells.get(key);
 const atlas=loaded.get(a.atlas),{columns,rows}=DUNGEON_ATLASES[a.atlas],w=atlas.naturalWidth/columns,h=atlas.naturalHeight/rows;
 if(w!==h||!Number.isInteger(w))return null;
 const cv=document.createElement('canvas');cv.width=cv.height=w;cv.getContext('2d').drawImage(atlas,a.index%columns*w,Math.floor(a.index/columns)*h,w,h,0,0,w,h);cells.set(key,cv);return cv;
}

export function monsterPoseImage(o,depth,pose){
 if(depth!==1||o?.kind!=='enemy'||o.elite||!Number.isInteger(o.variant)||o.variant<0||o.variant>2)return null;
 const n={walk:0,windup:1,attack:2}[pose];return Number.isInteger(n)?atlasCell({atlas:'poses',index:o.variant*3+n}):null;
}
export function itemImage(id,type){
 const index=id==='gold'?8:['potion','greater','elixir','tonic','aurora_tonic'].includes(id)?0:id==='ether'||id==='ward'||id==='greater_ether'?1:id==='herb'?2:['ore','sunsteel','frostcore'].includes(id)?3:type==='weapon'?4:type==='armor'?5:['essence','crystal','key'].includes(id)?6:type==='charm'?7:6;
 return atlasCell({atlas:'items',index});
}
