/** Code-native, deterministic dungeon props. No engine state mutation.
 * Torch vertices are true wall-local 3D geometry and use camera projection.
 * Chest lid vertices rotate around the rear hinge (also used in its close-up).
 */
const clamp=(v,min=0,max=1)=>Math.max(min,Math.min(max,v));
const TAU=Math.PI*2;
const face=(vertices,color,stroke=null)=>({vertices,color,stroke});

// Wall normal points from the solid cell into the walkable cell hit by the ray.
export function torchFace(ray,rx,ry){
 if(!ray||![ray.x,ray.y,ray.side,rx,ry].every(Number.isFinite)||![0,1].includes(ray.side))return null;
 const n=ray.side===0?(rx>0?-1:1):(ry>0?-1:1);
 return ray.side===0?{id:ray.x+','+ray.y+',x,'+n,x:ray.x+(n===1?1:0),y:ray.y+.5,nx:n,ny:0,tx:0,ty:1}:
 {id:ray.x+','+ray.y+',y,'+n,x:ray.x+.5,y:ray.y+(n===1?1:0),nx:0,ny:n,tx:1,ty:0};
}
export function torchWorld(f,u,n,z){return {x:f.x+f.tx*u+f.nx*n,y:f.y+f.ty*u+f.ny*n,z}}
export function torchFlicker(seed,time,animate=true){
 if(!animate)return {width:1,height:1,lean:0,drift:0,light:1};
 const t=Number.isFinite(time)?time:0,k=(seed||0)*.119;
 return {width:1+.065*Math.sin(t*7.1+k)+.035*Math.sin(t*11.4+k*.7),
  height:1+.06*Math.sin(t*5.2+k)+.03*Math.sin(t*9.3+k*1.7),
  lean:.014*Math.sin(t*4.9+k)+.007*Math.sin(t*8.6+k),
  drift:.009*Math.cos(t*6.2+k),light:1+.065*Math.sin(t*6.3+k)+.027*Math.sin(t*11.1+k)};
}
function box(u0,u1,n0,n1,z0,z1,palette,stroke=null){
 const p=[[u0,n0,z0],[u1,n0,z0],[u1,n1,z0],[u0,n1,z0],[u0,n0,z1],[u1,n0,z1],[u1,n1,z1],[u0,n1,z1]];
 return [[0,1,2,3],[0,4,5,1],[1,5,6,2],[2,6,7,3],[3,7,4,0],[4,7,6,5]]
  .map((indices,i)=>face(indices.map(j=>p[j]),palette[i%palette.length],stroke));
}
// Tapered cylinder around a tilted axis in the local n/z plane; flat facets
// make the metal highlights and wooden shaft visibly round, not a wall decal.
function rod(a,b,ra,rb,palette,sides=7){
 const dy=b[1]-a[1],dz=b[2]-a[2],len=Math.hypot(dy,dz)||1,ny=dz/len,nz=-dy/len;
 const ring=(p,r)=>Array.from({length:sides},(_,i)=>{const q=(i+.5)*TAU/sides;return [p[0]+Math.cos(q)*r,p[1]+Math.sin(q)*r*ny,p[2]+Math.sin(q)*r*nz]});
 const bottom=ring(a,ra),top=ring(b,rb),out=[];
 for(let i=0;i<sides;i++){const j=(i+1)%sides;out.push(face([bottom[i],bottom[j],top[j],top[i]],palette[i%palette.length]))}
 out.push(face(bottom.slice().reverse(),palette.at(-1)),face(top,palette[1]||palette[0]));return out;
}
const metal=['#211c19','#776456','#9b8770','#4c4037','#292622','#665747','#40352d'];
const bronze=['#4a2d18','#d0ab71','#aa8050','#795637','#4e3727','#9c7547','#62432c'];
const wood=['#2d2119','#815535','#a46e42','#624027','#34261d','#78502f','#49321e'];
const torchStatic=Object.freeze([
 // Forged backplate with inset face, raised border and four rivets.
 ...box(-.067,.067,.002,.025,.42,.71,['#28211d','#322b25','#675a4b','#5b4a3b','#362b22','#94816a'],'#201e1a'),
 ...box(-.053,.053,.025,.042,.439,.691,['#342922','#685748','#8e7c68','#4b3b31','#594737','#a28d72']),
 ...[-.037,.037].flatMap(u=>[.46,.67].flatMap(z=>box(u-.009,u+.009,.042,.057,z-.009,z+.009,['#443426','#9b7952','#d2ad74','#8e6e44','#5a4631','#e1b77b']))),
 // Two projecting brackets. Their sides and underside move with perspective.
 ...rod([0,.034,.50],[0,.17,.56],.020,.025,metal,6),
 ...rod([0,.034,.62],[0,.19,.61],.016,.025,metal,6),
 // Tapered wood shaft, its tilted steel cuffs and the raised fuel basket.
 ...rod([0,.126,.42],[0,.224,.785],.020,.035,wood),
 ...rod([0,.151,.512],[0,.162,.555],.031,.033,metal),
 ...rod([0,.180,.619],[0,.194,.663],.034,.036,bronze),
 ...rod([0,.216,.745],[0,.236,.80],.035,.056,metal),
 ...rod([0,.235,.794],[0,.237,.81],.055,.052,bronze),
 ...rod([0,.236,.806],[0,.237,.824],.039,.028,['#271c16','#543323','#73452a','#43281c','#1d1918','#512e21'],6)
]);
function flameMesh(f,core=false){
 const rings=core?[{z:.813,r:.014},{z:.85,r:.023},{z:.91,r:.015},{z:.956,r:.001}]:
 [{z:.807,r:.022},{z:.846,r:.044},{z:.913,r:.034},{z:.989,r:.001}];
 const vertices=rings.map((ring,i)=>Array.from({length:6},(_,j)=>{
  const a=j*TAU/6+(i%2?.28:0),z=Math.min(.99,.81+(ring.z-.81)*f.height);
  return [Math.cos(a)*ring.r*f.width+f.lean*i/3,.237+Math.sin(a)*ring.r*f.width+f.drift*i/3,z];
 }));
 const palette=core?['rgba(255,244,188,.95)','rgba(255,228,124,.95)','rgba(255,194,61,.96)']:
 ['rgba(255,127,33,.75)','rgba(245,174,56,.74)','rgba(255,204,82,.67)','rgba(215,79,22,.75)','rgba(255,147,48,.75)','rgba(249,183,59,.72)'];
 const out=[];
 for(let i=0;i<vertices.length-1;i++)for(let j=0;j<6;j++){
  const k=(j+1)%6;out.push(face([vertices[i][j],vertices[i][k],vertices[i+1][k],vertices[i+1][j]],palette[(j+i)%palette.length]));
 }
 return out;
}
export function torchMesh(seed,time,animate=true){
 const flicker=torchFlicker(seed,time,animate);
 return {faces:[...torchStatic,...flameMesh(flicker),...flameMesh(flicker,true)],flicker};
}
function cameraPoint(v,f,camera){
 const p=torchWorld(f,...v),dx=p.x-camera.x,dy=p.y-camera.y;
 return {right:-dx*camera.dy+dy*camera.dx,z:dx*camera.dx+dy*camera.dy,up:p.z-.5};
}
export function clipNear(poly,near=.095){
 const out=[];
 for(let i=0;i<poly.length;i++){
  const a=poly[i],b=poly[(i+1)%poly.length],insideA=a.z>=near,insideB=b.z>=near;
  if(insideA)out.push(a);
  if(insideA!==insideB){const t=(near-a.z)/(b.z-a.z);out.push({right:a.right+(b.right-a.right)*t,up:a.up+(b.up-a.up)*t,z:near})}
 }
 return out;
}
export function projectTorchPolygon(vertices,f,camera){
 const clipped=clipNear(vertices.map(v=>cameraPoint(v,f,camera)));
 if(clipped.length<3)return null;
 return clipped.map(p=>({x:camera.w/2+p.right/p.z*camera.w/(2*camera.half),y:camera.mid-p.up/p.z*camera.h,z:p.z}));
}
/** Horizontally clip a projected polygon to the nearest wall depth in
 * each column. Perspective-correct interpolated reciprocal Z handles
 * oblique faces and protrusions near corridor corners. */
export function depthSpans(poly,zbuf,width){
 if(!poly||poly.length<3||!poly.every(p=>Number.isFinite(p.x)&&Number.isFinite(p.y)&&Number.isFinite(p.z)&&p.z>0))return [];
 const start=Math.max(0,Math.floor(Math.min(...poly.map(p=>p.x)))),end=Math.min(width,Math.ceil(Math.max(...poly.map(p=>p.x)))),spans=[];
 let run=-1;
 for(let x=start;x<end;x++){
  const at=x+.5;let reciprocal=0;
  for(let i=0;i<poly.length;i++){
   const a=poly[i],b=poly[(i+1)%poly.length],left=Math.min(a.x,b.x),right=Math.max(a.x,b.x);
   if(at>=left&&at<=right&&right-left>1e-8){const t=(at-a.x)/(b.x-a.x);reciprocal=Math.max(reciprocal,(1-t)/a.z+t/b.z)}
  }
  const visible=reciprocal>0&&1/reciprocal<zbuf[x]+.001;
  if(visible&&run<0)run=x;
  if(!visible&&run>=0){spans.push([run,x]);run=-1}
 }
 if(run>=0)spans.push([run,end]);
 return spans;
}
function polyPath(c,p){c.beginPath();p.forEach((v,i)=>i?c.lineTo(v.x,v.y):c.moveTo(v.x,v.y));c.closePath()}
export function drawTorch(c,f,camera,zbuf,seed,time,animate=true){
 const {faces,flicker}=torchMesh(seed,time,animate),projected=[];
 for(const item of faces){
  const poly=projectTorchPolygon(item.vertices,f,camera);
  if(!poly||!poly.every(p=>Number.isFinite(p.x)&&Number.isFinite(p.y)))continue;
  const minX=Math.min(...poly.map(p=>p.x)),maxX=Math.max(...poly.map(p=>p.x)),minY=Math.min(...poly.map(p=>p.y)),maxY=Math.max(...poly.map(p=>p.y));
  if(maxX<0||minX>camera.w||maxY<0||minY>camera.h||maxX-minX<.25)continue;
  projected.push({poly,item,z:poly.reduce((sum,p)=>sum+p.z,0)/poly.length});
 }
 // Warm halo remains behind the mesh, clipped by nearer solid walls.
 const p=cameraPoint([0,.237,.866],f,camera);
 if(p.z>.095){
  const cx=camera.w/2+p.right/p.z*camera.w/(2*camera.half),cy=camera.mid-p.up/p.z*camera.h,r=Math.min(camera.w*.24,camera.h/p.z*.29);
  if(r>2&&cx+r>=0&&cx-r<=camera.w&&cy+r>=0&&cy-r<=camera.h){
   c.save();c.beginPath();let run=-1;
   const start=Math.max(0,Math.floor(cx-r)),end=Math.min(camera.w,Math.ceil(cx+r));
   for(let x=start;x<=end;x++){const visible=x<end&&p.z<zbuf[x]+.001;if(visible&&run<0)run=x;if(!visible&&run>=0){c.rect(run,0,x-run,camera.h);run=-1}}
   c.clip();const glow=c.createRadialGradient(cx,cy,0,cx,cy,r);
   glow.addColorStop(0,'rgba(255,173,81,'+(.22*flicker.light)+')');glow.addColorStop(.4,'rgba(255,132,48,.08)');glow.addColorStop(1,'rgba(255,132,48,0)');
   c.globalCompositeOperation='screen';c.fillStyle=glow;c.fillRect(cx-r,cy-r,r*2,r*2);c.restore();
  }
 }
 projected.sort((a,b)=>b.z-a.z);
 for(const {poly,item} of projected){
  const spans=depthSpans(poly,zbuf,camera.w);if(!spans.length)continue;
  c.save();c.beginPath();for(const [a,b] of spans)c.rect(a,0,b-a,camera.h);c.clip();polyPath(c,poly);c.fillStyle=item.color;c.fill();
  if(item.stroke){c.lineWidth=.65;c.strokeStyle=item.stroke;c.stroke()}c.restore();
 }
}

// Light and soft cast-shadow on the wall under the fuel cup (texture is
// independent of the object). Coordinates run from 0 to 1 from top left.
export function torchWallLighting(u,v,light=1){
 const dx=(u-.5)*1.3,dy=(v-.126)*.98;
 const radius=dx*dx+dy*dy,warm=clamp(1-radius/.35)**2*light;
 const sx=(u-.535)/.105,sy=(v-.58)/.30;
 const softShadow=clamp(1-sx*sx-sy*sy)**2*.41;
 return {warm,shadow:softShadow};
}
/** Near sources follow world placement even when the player looks away. */
export function nearbyTorchFaces(floor,x,y,isTorch,seedFor,time,animate=true){
 const cx=Math.floor(x),cy=Math.floor(y),out=[];
 for(let iy=Math.max(0,cy-5);iy<Math.min(floor.h,cy+6);iy++)for(let ix=Math.max(0,cx-5);ix<Math.min(floor.w,cx+6);ix++){
  if(floor.tiles[iy]?.[ix]||!isTorch(ix,iy))continue;
  for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
   if(!floor.tiles[iy+dy]?.[ix+dx])continue;
   const f=torchFace({x:ix,y:iy,side:dx?0:1},-dx,-dy),p=torchWorld(f,0,.26,.866),distance2=(p.x-x)**2+(p.y-y)**2;
   if(distance2>25)continue;
   const seed=seedFor(ix,iy,dx?0:1,f),light=torchFlicker(seed,time,animate).light;
   out.push({...f,seed,light,distance2});
  }
 }
 return out.sort((a,b)=>a.distance2-b.distance2).slice(0,12);
}
export function prepareTorchLights(floor,faces){
 const map=new Array(floor.w*floor.h);
 for(const f of faces){
  const p=torchWorld(f,0,.26,.866),startX=Math.floor(p.x),startY=Math.floor(p.y);
  if(!floor.tiles[startY]?.[startX])continue;
  const queue=[[startX,startY,0]],seen=new Set();
  for(let i=0;i<queue.length;i++){
   const [x,y,steps]=queue[i],key=y*floor.w+x;if(seen.has(key)||!floor.tiles[y]?.[x])continue;seen.add(key);
   (map[key]??=[]).push({x:p.x,y:p.y,light:f.light||1});
   if(steps<2)for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]])queue.push([x+dx,y+dy,steps+1]);
  }
 }
 return map;
}
export function torchFloorLighting(map,floor,x,y){
 const ix=Math.floor(x),iy=Math.floor(y);
 if(ix<0||iy<0||ix>=floor.w||iy>=floor.h)return 0;
 const sources=map[iy*floor.w+ix];if(!sources)return 0;
 let light=0;
 for(const source of sources){const dx=x-source.x,dy=y-source.y;light+=clamp(1-(dx*dx+dy*dy)/3.2)**2*.48*source.light}
 return Math.min(.95,light);
}

// The chest is a consistent, original isometric model for the world and
// close-up. All lid pieces (including the hardware) rotate around one rear
// hinge; the interior is hollow and never contains invented loot.
const chestDepth=v=>.42*v[0]-v[1]+.50*v[2];
const chestPoint=(v,cx,cy,scale)=>({x:cx+(v[0]+.42*v[1])*scale,y:cy+(.10*v[0]-.37*v[1]-.82*v[2])*scale});
export function chestLidVertex(v,opening){
 const theta=clamp(opening)*Math.PI*.56,y=v[1]-.26,z=v[2]-.35;
 return [v[0],.26+y*Math.cos(theta)+z*Math.sin(theta),.35-y*Math.sin(theta)+z*Math.cos(theta)];
}
export function chestFrame(t){
 const clamp01=x=>clamp(x),u=clamp01((t-.10)/.52),open=1-(1-u)**3,r=clamp01((t-.44)/.28);
 return {open,reveal:r*r*(3-2*r)};
}
export function chestMesh(opening=0,cache=false){
 const wood=cache?['#263b46','#496775','#355361','#5f7e82','#273b42','#65868a']:['#33241c','#8c5832','#6e4428','#a37446','#4d2e20','#c08d56'];
 const trim=cache?['#30474c','#a1b9b5','#5f8e93','#c5dbd1','#45656b','#dae7df']:['#38291d','#d5aa62','#96703d','#f1cb85','#6c4a26','#f7d894'];
 const out=[],lid=[];
 // Outer walls, inside floor and cavity walls. No solid top face.
 out.push(face([[-.47,-.27,0],[.47,-.27,0],[.47,-.27,.35],[-.47,-.27,.35]],wood[1],'#2a201b'));
 out.push(face([[.47,-.27,0],[.47,.26,0],[.47,.26,.35],[.47,-.27,.35]],wood[2],'#2a201b'));
 out.push(face([[-.47,.26,0],[-.47,-.27,0],[-.47,-.27,.35],[-.47,.26,.35]],wood[0]));
 out.push(face([[-.47,.26,0],[.47,.26,0],[.47,.26,.35],[-.47,.26,.35]],wood[4]));
 out.push(face([[-.39,-.19,.12],[.39,-.19,.12],[.39,.18,.12],[-.39,.18,.12]],'#1b1819'));
 for(const surface of [
  [[-.39,-.19,.12],[-.39,.18,.12],[-.39,.18,.35],[-.39,-.19,.35]],
  [[.39,-.19,.12],[.39,.18,.12],[.39,.18,.35],[.39,-.19,.35]],
  [[-.39,-.19,.12],[.39,-.19,.12],[.39,-.19,.35],[-.39,-.19,.35]],
  [[-.39,.18,.12],[.39,.18,.12],[.39,.18,.35],[-.39,.18,.35]]
 ])out.push(face(surface,'#312824'));
 // Four lip pieces are physical rim segments.
 out.push(...[
  [[-.47,-.27,.35],[.47,-.27,.35],[.39,-.19,.35],[-.39,-.19,.35]],
  [[-.47,.26,.35],[.47,.26,.35],[.39,.18,.35],[-.39,.18,.35]],
  [[-.47,-.27,.35],[-.39,-.19,.35],[-.39,.18,.35],[-.47,.26,.35]],
  [[.47,-.27,.35],[.39,-.19,.35],[.39,.18,.35],[.47,.26,.35]]
 ].map(poly=>face(poly,wood[5],wood[0])));
 // Reinforcing straps on the front and at the right corner, raised slightly.
 for(const x of [-.32,.32]){
  out.push(face([[x-.043,-.279,.018],[x+.043,-.279,.018],[x+.043,-.279,.35],[x-.043,-.279,.35]],trim[1],trim[0]));
  for(const z of [.075,.27])out.push(face([[x-.011,-.282,z-.01],[x+.011,-.282,z-.01],[x+.011,-.282,z+.01],[x-.011,-.282,z+.01]],trim[5]));
 }
 for(const z of [.055,.165,.265])out.push(face([[-.46,-.272,z],[.46,-.272,z],[.46,-.272,z-.005],[-.46,-.272,z-.005]],wood[4]));
 out.push(face([[.477,-.27,.018],[.477,-.20,.018],[.477,-.20,.35],[.477,-.27,.35]],trim[2],trim[0]));
 out.push(face([[-.061,-.283,.19],[.061,-.283,.19],[.061,-.283,.325],[-.061,-.283,.325]],trim[2],trim[0]));
 out.push(face([[-.018,-.285,.235],[.018,-.285,.235],[.018,-.285,.269],[-.018,-.285,.269]],'#251e1a'));
 // Rounded barrel lid. Rear hinge y=.26,z=.35; full lid rotates as a unit.
 const profile=Array.from({length:6},(_,i)=>{const t=i/5;return {y:-.28+t*.55,z:.365+.105*Math.sin(Math.PI*t)}});
 for(let i=0;i<profile.length-1;i++){
  const a=profile[i],b=profile[i+1];
  lid.push(face([[-.48,a.y,a.z],[.48,a.y,a.z],[.48,b.y,b.z],[-.48,b.y,b.z]],wood[i%wood.length],wood[0]));
  for(const x of [-.32,.32])lid.push(face([[x-.046,a.y,a.z+.004],[x+.046,a.y,a.z+.004],[x+.046,b.y,b.z+.004],[x-.046,b.y,b.z+.004]],trim[(i+1)%trim.length],trim[0]));
 }
 for(const x of [-.48,.48])lid.push(face([[x,-.28,.35],...profile.map(p=>[x,p.y,p.z]),[x,.27,.35]],wood[2],wood[0]));
 lid.push(face([[-.48,-.28,.35],[.48,-.28,.35],[.48,.27,.35],[-.48,.27,.35]],wood[0],trim[2]));
 lid.push(face([[-.067,-.285,.345],[.067,-.285,.345],[.067,-.285,.393],[-.067,-.285,.393]],trim[3],trim[0]));
 for(const part of lid)out.push({...part,vertices:part.vertices.map(v=>chestLidVertex(v,opening))});
 return out.sort((a,b)=>a.vertices.reduce((s,v)=>s+chestDepth(v),0)/a.vertices.length-b.vertices.reduce((s,v)=>s+chestDepth(v),0)/b.vertices.length);
}
export function drawChest(c,cx,cy,scale,{open=0,cache=false}={}){
 const mesh=chestMesh(open,cache);
 c.save();for(const part of mesh){
  const poly=part.vertices.map(v=>chestPoint(v,cx,cy,scale));polyPath(c,poly);
  c.fillStyle=part.color;c.fill();if(part.stroke){c.lineWidth=Math.max(.35,scale*.004);c.strokeStyle=part.stroke;c.stroke()}
 }
 c.restore();return chestPoint([0,-.045,.28],cx,cy,scale);
}
const chestSprites=new Map();
export function chestSprite(cache,opened){
 if(typeof document==='undefined')return null;
 const key=(cache?'cache':'chest')+(opened?':open':':closed');
 if(chestSprites.has(key))return chestSprites.get(key);
 const cv=document.createElement('canvas');cv.width=cv.height=224;
 drawChest(cv.getContext('2d'),111,197,173,{open:opened?1:0,cache});
 chestSprites.set(key,cv);return cv;
}
