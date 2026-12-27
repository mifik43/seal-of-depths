/** Deterministic, bounded solo patrols. Entity IDs always encode their immutable spawn cell. */
export const PATROL_RADIUS=4, PATROL_TICK_MAX=1000000, PATROL_INTERVAL=1250, PATROL_GLIDE=680;
export const TEMPERAMENTS=Object.freeze({calm:'Спокойный',aggressive:'Агрессивный',territorial:'Пассивно-агрессивный'});
export function temperament(o){return o.kind==='boss'?'territorial':o.elite||o.variant===1?'aggressive':o.variant===2?'calm':'territorial'}
export function temperamentLabel(o){return TEMPERAMENTS[temperament(o)]}
const dirs=[[1,0],[0,1],[-1,0],[0,-1]],key=(x,y)=>x+','+y;
const dist=(a,b)=>Math.abs(a.x-b.x)+Math.abs(a.y-b.y);
export function homeOf(o){
 const m=/^[a-z]+-(\d{1,2})-(\d{1,2})$/.exec(o.id??'');
 return m?{x:Number(m[1]),y:Number(m[2])}:{x:o.x,y:o.y};
}
export function patrolSafeCell(x,y){return Math.abs(x-1)+Math.abs(y-1)<=2}
export function patrolArea(floor,enemy,secrets=[]){
 const home=homeOf(enemy),reserved=new Set([...floor.objects.filter(o=>o.id!==enemy.id).map(homeOf),...secrets].map(o=>key(o.x,o.y)));
 const visited=new Map([[key(home.x,home.y),0]]),queue=[home];
 for(let i=0;i<queue.length;i++){const p=queue[i],d=visited.get(key(p.x,p.y));if(d>=(temperament(enemy)==='aggressive'?6:PATROL_RADIUS))continue;
  for(const [dx,dy] of dirs){const x=p.x+dx,y=p.y+dy,k=key(x,y);if(!floor.tiles[y]?.[x]||patrolSafeCell(x,y)||reserved.has(k)||visited.has(k))continue;visited.set(k,d+1);queue.push({x,y})}}
 return visited;
}
export function clearSight(tiles,a,b){
 // Grid ray from cell centres; exact corner crossings require both side cells.
 // This sees through open rooms, not through diagonal cracks/walls.
 let x=a.x,y=a.y,dx=Math.abs(b.x-x),dy=Math.abs(b.y-y),sx=Math.sign(b.x-x),sy=Math.sign(b.y-y),ix=0,iy=0;
 while(ix<dx||iy<dy){const tx=(1+2*ix)*dy,ty=(1+2*iy)*dx;
  if(tx===ty){if(!tiles[y]?.[x+sx]||!tiles[y+sy]?.[x])return false;x+=sx;y+=sy;ix++;iy++}
  else if(tx<ty){x+=sx;ix++}else{y+=sy;iy++}
  if(!tiles[y]?.[x])return false;
 }
 return true;
}
function rand(seed,tick,id){let h=(seed^Math.imul(tick+1,0x9e3779b1))>>>0;for(let i=0;i<id.length;i++)h=Math.imul(h^id.charCodeAt(i),16777619)>>>0;return h}
function shortestStep(start,goal,allowed,occupied,hero){
 const q=[{x:start.x,y:start.y,first:null}],visited=new Set([key(start.x,start.y)]);
 for(let i=0;i<q.length;i++){const p=q[i];if(goal(p))return p.first;
  for(let [dx,dy] of dirs){let next={x:p.x+dx,y:p.y+dy},k=key(next.x,next.y);if(visited.has(k)||!allowed.has(k)||occupied.has(k)||dist(next,hero)===0)continue;visited.add(k);q.push({...next,first:p.first||next})}}
 return null;
}
export function patrolSafeHero(floor,hero,secrets=[]){return patrolSafeCell(hero.x,hero.y)||secrets.some(o=>o.x===hero.x&&o.y===hero.y)||floor.objects.some(o=>!['enemy','boss'].includes(o.kind)&&o.x===hero.x&&o.y===hero.y)}
export function planPatrol(floor,hero,secrets,seed,tick){
 const moving=[],alerts=[],updates=[],occupied=new Set(floor.objects.filter(o=>!o.dead&&['enemy','boss'].includes(o.kind)).map(o=>key(o.x,o.y)));
 const safe=patrolSafeHero(floor,hero,secrets);
 for(const e of floor.objects){
  if(!['enemy','boss'].includes(e.kind)||e.dead)continue;
  const mode=temperament(e),home=homeOf(e),range=dist(e,hero),old=e.patrolAlert||0;
  if(safe){if(old>0)updates.push({id:e.id,alert:e.kind==='boss'?0:-1});continue}
  // Only nearby enemies wake; a previously alert monster can return even if the hero left.
  if(range>9&&!old)continue;
  const area=patrolArea(floor,e,secrets),r=rand(seed,tick,e.id);
  const detected=e.kind==='boss'?range===1:mode==='aggressive'&&range<=7&&clearSight(floor.tiles,e,hero)
    ||mode==='territorial'&&range<=2&&dist(home,hero)<=3&&clearSight(floor.tiles,e,hero);
  const alert=detected?3:old>1?old-1:old!==0&&dist(e,home)>0?-1:0;
  if(alert!==old)updates.push({id:e.id,alert});
  // Telegraph the first detection, allow a full tick to retreat. No immediate damage.
  if(detected&&old<=0){alerts.push(e.id);continue}
  const moveTo=(p,alerted)=>{occupied.delete(key(e.x,e.y));occupied.add(key(p.x,p.y));moving.push({id:e.id,fromX:e.x,fromY:e.y,x:p.x,y:p.y,alert:alerted})};
  if(alert>0&&mode!=='calm'){
   if(range===1)return {moving,engage:e.id,alerts,updates};
   if(e.kind==='boss')continue;
   // Target an ADJACENT cell, not the hero's cell (which may be outside the leash).
   const p=shortestStep(e,p=>dist(p,hero)===1,area,occupied,hero);
   if(p){moveTo(p,true);continue}
   // If the player is beyond leash, close available distance, never step outside area.
   const candidates=dirs.map(([dx,dy])=>({x:e.x+dx,y:e.y+dy})).filter(p=>area.has(key(p.x,p.y))&&!occupied.has(key(p.x,p.y))&&dist(p,hero)>0&&dist(p,hero)<range).sort((a,b)=>dist(a,hero)-dist(b,hero));
   if(candidates.length)moveTo(candidates[0],true);
   continue;
  }
  // Lost sight: return to spawn before resuming wandering. No healing or respawn.
  if(e.kind==='boss')continue;
  if(alert===-1&&dist(e,home)>0||range>7&&dist(e,home)>0){
   const p=shortestStep(e,p=>dist(p,home)===0,area,occupied,hero);if(p)moveTo(p,false);continue
  }
  if(r%5===0)continue;
  const options=dirs.map(([dx,dy])=>({x:e.x+dx,y:e.y+dy})).filter(p=>area.has(key(p.x,p.y))&&!occupied.has(key(p.x,p.y))&&dist(p,hero)>0);
  // Territorial residents stay around their home; old saves may have wandered further.
  const allowed=mode==='territorial'?options.filter(p=>dist(p,home)<=3||dist(p,home)<dist(e,home)):options;
  if(allowed.length)moveTo(allowed[(r>>>7)%allowed.length],false);
 }
 return {moving,engage:null,alerts,updates};
}
export function restorePatrolPositions(original,stored,hero,secrets){
 const tick=stored.patrolTick;if(tick===undefined)return true;
 if(!Number.isInteger(tick)||tick<0||tick>=PATROL_TICK_MAX)return false;
 const occupied=new Set();
 for(const e of original.objects){
  if(!['enemy','boss'].includes(e.kind))continue;
  const old=stored.objects.find(o=>o?.id===e.id);if(!old){if(e.extra)continue;return false}
  let x=old.x,y=old.y;
  if(!Number.isInteger(x)||!Number.isInteger(y)||!original.tiles[y]?.[x])return false;
  const k=key(x,y),home=homeOf(e);
  if(e.kind==='boss'&&(x!==home.x||y!==home.y))return false;
  if(e.kind==='enemy'&&!patrolArea(original,e,secrets).has(k))return false;
  if(!e.dead&&(occupied.has(k)||x===hero.x&&y===hero.y))return false;
  if(!e.dead)occupied.add(k);
  if(old.patrolAlert!==undefined&&(!Number.isInteger(old.patrolAlert)||old.patrolAlert< -1||old.patrolAlert>3))return false;
  e.patrolAlert=!e.dead&&temperament(e)!=='calm'?(old.patrolAlert||0):0;
  e.x=x;e.y=y;
 }
 original.patrolTick=tick;return true;
}
export function patrolPose(move,now){
 if(!move)return null;const p=Math.max(0,Math.min(1,(now-move.start)/PATROL_GLIDE)),ease=p*p*(3-2*p);
 return {x:move.fromX+(move.x-move.fromX)*ease,y:move.fromY+(move.y-move.fromY)*ease,walk:p<1?Math.sin(p*Math.PI*2):0,progress:p,alert:move.alert};
}
