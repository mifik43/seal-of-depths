// Continuous first-person camera over the authoritative tile-based RPG engine.
// Only one axis crosses a tile boundary at a time; the engine approves every crossing.
const TAU=Math.PI*2;
export const clamp=(n,lo,hi)=>Math.max(lo,Math.min(hi,n));
export const normalizeAngle=n=>((n%TAU)+TAU)%TAU;
export const headingFor=angle=>Math.round(normalizeAngle(angle)/(Math.PI/2))%4;
export const centered=s=>({x:s.x+.5,y:s.y+.5,angle:s.heading*Math.PI/2,pitch:0});
export function canOccupy(tiles,x,y,r=.17){
 if(!Number.isFinite(x)||!Number.isFinite(y))return false;
 for(const dy of [-r,r])for(const dx of [-r,r])if(!tiles[Math.floor(y+dy)]?.[Math.floor(x+dx)])return false;
 return true;
}
export function cameraLook(pose,dx,dy,sensitivity=.005){return {...pose,angle:normalizeAngle(pose.angle+clamp(dx,-400,400)*sensitivity),pitch:clamp((pose.pitch||0)-clamp(dy,-300,300)*sensitivity*.28,-.20,.20)}}
export function movementVector(angle,forward,strafe){
 const n=Math.hypot(forward,strafe)||1;return {x:(Math.cos(angle)*forward-Math.sin(angle)*strafe)/Math.max(1,n),y:(Math.sin(angle)*forward+Math.cos(angle)*strafe)/Math.max(1,n)};
}
/** enter(dx,dy) is called only on an adjacent walkable boundary.
 * Return false to deny, {allow:true,stop:true} for a point of interest.
 * No game state is changed here. A bounded simulation step prevents tab-resume teleporting. */
export function advanceCamera(tiles,pose,forward,strafe,dt,{speed=2.6,enter=()=>true,occupy=canOccupy}={}){
 let p={...pose},stopped=false,changed=false;
 if(!Number.isFinite(dt)||dt<=0||!occupy(tiles,p.x,p.y))return {pose:p,stopped:true,changed:false};
 const v=movementVector(p.angle,forward,strafe),distance=Math.min(dt,.065)*clamp(speed,0,4.4),steps=Math.max(1,Math.ceil(distance/.055));
 for(let i=0;i<steps&&!stopped;i++)for(const axis of ['x','y']){
  if(stopped)break;
  const amount=v[axis]*distance/steps;if(!amount)continue;
  const q={...p,[axis]:p[axis]+amount};
  if(!occupy(tiles,q.x,q.y))continue;
  const dx=Math.floor(q.x)-Math.floor(p.x),dy=Math.floor(q.y)-Math.floor(p.y);
  if(dx||dy){const res=enter(dx,dy);if(res===false||res?.allow===false){stopped=true;break}changed=true;if(res?.stop)stopped=true}
  p=q;
 }
 return {pose:p,stopped,changed};
}
