import {materialCanvas} from './materials.mjs';
/** Spatial town props. Units are actual tiled-world coordinates; NPC sprite height is .72. */
export const CITY_PROP_DIMENSIONS=Object.freeze({
 cart:Object.freeze({length:1.28,width:.82,height:1.05}),
 fountain:Object.freeze({radius:.78,height:1.10}),
 lantern:Object.freeze({radius:.09,height:1.15}),
 brazier:Object.freeze({radius:.36,height:.74}),
 banner:Object.freeze({radius:.09,height:1.16})
});
const TAU=Math.PI*2;
const face=(out,v,color)=>out.push({v,color});
function box(out,x,y,z,w,d,h,colors){
 const a=[x-w/2,y-d/2,z],b=[x+w/2,y-d/2,z],c=[x+w/2,y+d/2,z],e=[x-w/2,y+d/2,z],
 A=[a[0],a[1],z+h],B=[b[0],b[1],z+h],C=[c[0],c[1],z+h],D=[e[0],e[1],z+h];
 face(out,[a,b,B,A],colors[0]);face(out,[b,c,C,B],colors[1]);face(out,[c,e,D,C],colors[0]);face(out,[e,a,A,D],colors[1]);face(out,[A,B,C,D],colors[2]);
}
function ring(out,x,y,z,outer,inner,height,colors,segments=16){
 for(let i=0;i<segments;i++){
  const a=TAU*i/segments,b=TAU*(i+1)/segments,pt=(r,t,h)=>[x+r*Math.cos(t),y+r*Math.sin(t),h],A=pt(outer,a,z),B=pt(outer,b,z),C=pt(outer,b,z+height),D=pt(outer,a,z+height),E=pt(inner,a,z+height),F=pt(inner,b,z+height);
  face(out,[A,B,C,D],colors[i%colors.length]);face(out,[D,C,F,E],colors.at(-1));if(inner>0)face(out,[E,F,pt(inner,b,z),pt(inner,a,z)],colors[0]);
 }
}
function wheel(out,x,y,r){
 const n=14,z=r,half=.049,C=['#47352b','#62442d','#ad7c46'];for(let i=0;i<n;i++){
  const a=TAU*i/n,b=TAU*(i+1)/n,pt=(rad,t,side)=>[x+Math.cos(t)*rad,y+side,z+Math.sin(t)*rad],A=pt(r,a,-half),B=pt(r,b,-half),D=pt(r,a,half),E=pt(r,b,half);
  face(out,[A,B,E,D],C[i%2]);for(const side of [-half,half])face(out,[pt(r,a,side),pt(r,b,side),pt(r*.74,b,side),pt(r*.74,a,side)],C[2]);
 }
 for(let i=0;i<6;i++){const a=TAU*i/6,t=(rad,angle,side)=>[x+Math.cos(angle)*rad,y+side,z+Math.sin(angle)*rad];for(let side of [-half,half])face(out,[t(.035,a-.18,side),t(r*.77,a-.05,side),t(r*.77,a+.05,side),t(.035,a+.18,side)],'#99683b')}
 box(out,x,y,z-.045,.10,.118,.09,['#554531','#6c5636','#99794d']);
}
function cart(out){
 const wood=['#754b2f','#9a683e','#c09662'],dark=['#4f3526','#65452d','#94663e'];
 box(out,0,0,.30,1.24,.62,.09,wood);
 for(let y of [-.29,.29])for(let x of [-.4,0,.4])box(out,x,y,.39,.39,.045,.22,wood);
 for(const x of [-.57,.57])box(out,x,0,.39,.05,.62,.22,wood);
 for(const x of [-.43,.43]){
  box(out,x,0,.235,.05,.76,.045,dark);
  for(const y of [-.357,.357])wheel(out,x,y,.245);
 }
 // Crates and a stretched canvas canopy. Side, top and end panels differ in perspective.
 box(out,-.24,.06,.40,.42,.37,.22,['#87623e','#aa8050','#c7a46e']);
 for(let x of [-.52,.52])for(let y of [-.275,.275])box(out,x,y,.60,.045,.045,.34,dark);
 const A=[-.61,-.37,.91],B=[.61,-.37,.91],C=[.61,.37,.91],D=[-.61,.37,.91],E=[-.61,0,1.05],F=[.61,0,1.05];
 face(out,[A,B,F,E],'#a45240');face(out,[D,C,F,E],'#ce8160');face(out,[A,D,E],'#844435');face(out,[B,C,F],'#ac654b');
}
function fountain(out,color){
 const stone=['#6f7a76','#8d9991','#aebaac'],rim=['#778683','#9eaaa2','#c6cec1'];
 ring(out,0,0,0,.78,0,.12,stone);ring(out,0,0,.12,.72,.56,.27,rim);
 // Water plane is below the stone rim, not a billboard.
 ring(out,0,0,.29,.56,0,.012,[color,'#74aeb5','#9fd3cd']);
 ring(out,0,0,.29,.23,0,.10,stone);ring(out,0,0,.39,.14,0,.47,rim);
 ring(out,0,0,.81,.38,.28,.10,stone);ring(out,0,0,.84,.28,0,.012,['#7db8bf','#a6e0d9']);
 ring(out,0,0,.9,.09,0,.2,rim);
 // Four slim segmented arcs of falling water with distinct 3D directions.
 for(let i=0;i<6;i++){const a=TAU*i/6,cs=Math.cos(a),sn=Math.sin(a);
  for(let j=0;j<7;j++){const point=t=>[cs*(.045+t*.48),sn*(.045+t*.48),1.08+.085*Math.sin(Math.PI*t)-.78*t*t];
   const p=point(j/7),q=point((j+1)/7),width=.013,offset=[-sn*width,cs*width,0];
   face(out,[p,q,[q[0]+offset[0],q[1]+offset[1],q[2]],[p[0]+offset[0],p[1]+offset[1],p[2]]],j%2?'#b9ebe5':'#e0f6e8');
  }
 }
}
function simple(out,n){
 if(n.kind==='lantern'){box(out,0,0,0,.12,.12,.10,['#777064','#988d78','#b4a68f']);box(out,0,0,.1,.055,.055,.76,['#483a2d','#65503a','#8e6e4a']);box(out,0,0,.88,.18,.18,.19,['#e8be77','#ffe2a0','#fff0bc']);for(const x of [-.092,.092])for(const y of [-.092,.092])box(out,x,y,.86,.025,.025,.23,['#403a31','#5c5140','#75634a']);box(out,0,0,.855,.21,.21,.035,['#514a3b','#685b44','#8b7954']);box(out,0,0,1.07,.23,.23,.08,['#514a3b','#685b44','#8b7954']);return}
 if(n.kind==='brazier'){for(let x of [-.19,.19])for(let y of [-.19,.19])box(out,x,y,0,.065,.065,.38,['#45463e','#626957','#8f937b']);ring(out,0,0,.36,.33,.23,.17,['#4c5654','#6e7775','#92978e']);ring(out,0,0,.42,.22,0,.035,['#e7a14d','#f6c875']);for(let i=0;i<5;i++){const a=TAU*i/5;face(out,[[.16*Math.cos(a),.16*Math.sin(a),.47],[.16*Math.cos(a+.9),.16*Math.sin(a+.9),.47],[0,0,.68+(i%2)*.06]],i%2?'#ffcd72':'#f18b39')}return}
 if(n.kind==='banner'){box(out,0,0,0,.07,.07,1.15,['#594731','#795e40','#b4925e']);box(out,.15,0,1.03,.38,.055,.055,['#594731','#795e40','#b4925e']);box(out,.25,0,.58,.32,.022,.44,[n.color,n.color,'#d7b986'])}
}
const meshCache=new WeakMap();
export function townPropMesh(n){
 if(meshCache.has(n))return meshCache.get(n);
 if(!Object.hasOwn(CITY_PROP_DIMENSIONS,n.kind))return null;
 const geometry=[];if(n.kind==='cart')cart(geometry);else if(n.kind==='fountain')fountain(geometry,n.color||'#7ea8a4');else simple(geometry,n);
 const angle=n.angle||0,cs=Math.cos(angle),sn=Math.sin(angle);
 const paletteMaterial=color=>{
  if(n.kind==='fountain')return ['#6f7a76','#8d9991','#aebaac','#778683','#9eaaa2','#c6cec1'].includes(color)?'stone':null;
  if(n.kind==='cart')return ['#a45240','#ce8160','#844435','#ac654b'].includes(color)?'leather':'timber';
  if(n.kind==='lantern')return ['#e8be77','#ffe2a0','#fff0bc'].includes(color)?null:['#777064','#988d78','#b4a68f'].includes(color)?'stone':'steel';
  if(n.kind==='brazier')return ['#e7a14d','#f6c875','#ffcd72','#f18b39'].includes(color)?null:'steel';
  return color===n.color?'leather':'timber';
 };
 const mesh=geometry.map(f=>({color:f.color,material:paletteMaterial(f.color),v:f.v.map(([x,y,z])=>[n.wx+x*cs-y*sn,n.wy+x*sn+y*cs,z])}));meshCache.set(n,mesh);return mesh;
}
/** Ground footprint. Decorative small fixtures don't impede normal street traffic. */
export function propContains(n,x,y,padding=.17){
 const dx=x-n.wx,dy=y-n.wy;
 if(n.kind==='fountain')return Math.hypot(dx,dy)<CITY_PROP_DIMENSIONS.fountain.radius+padding;
 if(n.kind==='cart'){const a=n.angle||0,cs=Math.cos(a),sn=Math.sin(a);return Math.abs(dx*cs+dy*sn)<CITY_PROP_DIMENSIONS.cart.length/2+padding&&Math.abs(-dx*sn+dy*cs)<CITY_PROP_DIMENSIONS.cart.width/2+padding}
 return false;
}
function clipNear(v,near=.04){
 const out=[];for(let i=0;i<v.length;i++){const a=v[i],b=v[(i+1)%v.length],inside=a.depth>=near,next=b.depth>=near;if(inside)out.push(a);if(inside!==next){const t=(near-a.depth)/(b.depth-a.depth);out.push({depth:near,right:a.right+(b.right-a.right)*t,height:a.height+(b.height-a.height)*t})}}
 return out;
}
/** Perspective-correct x and y projection of spatial faces, painter-ordered then clipped by wall columns. */
export function projectTownProp(n,p,w,h,middle,half=.78){
 const dx=Math.cos(p.angle),dy=Math.sin(p.angle),mesh=townPropMesh(n);if(!mesh)return [];
 const faces=[];
 for(const face of mesh){const v=clipNear(face.v.map(([x,y,z])=>({depth:(x-p.x)*dx+(y-p.y)*dy,right:-(x-p.x)*dy+(y-p.y)*dx,height:z})));if(v.length<3)continue;
  const points=v.map(q=>({x:w/2+q.right/q.depth*w/(2*half),y:middle+(0.5-q.height)*h/q.depth,depth:q.depth}));const lo=Math.min(...points.map(q=>q.x)),hi=Math.max(...points.map(q=>q.x));if(hi<0||lo>w)continue;
  if(Math.max(...points.map(q=>q.y))<0||Math.min(...points.map(q=>q.y))>h)continue;
  faces.push({color:face.color,material:face.material,points,depth:v.reduce((a,b)=>a+b.depth,0)/v.length});
 }
 return faces.sort((a,b)=>b.depth-a.depth);
}
export function drawTownProp(c,n,p,w,h,middle,zbuf,half=.78){
 const faces=projectTownProp(n,p,w,h,middle,half);
 for(const f of faces){
  const lo=Math.max(0,Math.floor(Math.min(...f.points.map(q=>q.x)))),hi=Math.min(w,Math.ceil(Math.max(...f.points.map(q=>q.x))));if(lo>=hi)continue;
  // Each projected face is clipped against wall depth; no drawn parts protrude through buildings.
  c.save();c.beginPath();let run=-1;
  for(let x=lo;x<=hi;x++){const visible=x<hi&&f.depth<zbuf[x]-.005;if(visible&&run<0)run=x;if(!visible&&run>=0){c.rect(run,0,x-run,h);run=-1}}
  c.clip();c.beginPath();f.points.forEach((v,i)=>i?c.lineTo(v.x,v.y):c.moveTo(v.x,v.y));c.closePath();c.fillStyle=f.color;c.fill();
  // Photo-derived material applied on each clipped projected face; faces
  // still rotate in world space with the prop, not as a camera-facing image.
  const tex=f.material&&materialCanvas(f.material,160);
  if(tex&&hi-lo>=3){
   const minY=Math.max(0,Math.floor(Math.min(...f.points.map(q=>q.y)))),maxY=Math.min(h,Math.ceil(Math.max(...f.points.map(q=>q.y))));
   if(maxY-minY>=3){
    c.save();c.clip();const a=f.points[0],b=f.points[1],d=f.points.at(-1),ux=b.x-a.x,uy=b.y-a.y,vx=d.x-a.x,vy=d.y-a.y;
    c.globalCompositeOperation='multiply';c.globalAlpha=.66;
    if(Math.abs(ux*vy-uy*vx)>4&&f.points.length===4){c.transform(ux,uy,vx,vy,a.x,a.y);c.drawImage(tex,0,0,1,1)}
    else c.drawImage(tex,lo,minY,hi-lo,maxY-minY);
    c.restore();
   }
  }
  c.restore();
 }
 return faces.length;
}
