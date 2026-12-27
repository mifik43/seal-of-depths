/** Deterministic, bounded solo patrols. Entity IDs always encode their immutable spawn cell. */
export const PATROL_RADIUS=4, PATROL_TICK_MAX=1000000, PATROL_INTERVAL=1800, PATROL_GLIDE=680;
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
 for(let i=0;i<queue.length;i++){const p=queue[i],d=visited.get(key(p.x,p.y));if(d>=PATROL_RADIUS)continue;
  for(const [dx,dy] of dirs){const x=p.x+dx,y=p.y+dy,k=key(x,y);if(!floor.tiles[y]?.[x]||patrolSafeCell(x,y)||reserved.has(k)||visited.has(k))continue;visited.set(k,d+1);queue.push({x,y})}}
 return visited;
}
function clearSight(tiles,a,b){
 // Cardinal corridors only; no aggro through a corner or wall.
 if(a.x!==b.x&&a.y!==b.y)return false;const dx=Math.sign(b.x-a.x),dy=Math.sign(b.y-a.y);
 for(let x=a.x+dx,y=a.y+dy;x!==b.x||y!==b.y;x+=dx,y+=dy)if(!tiles[y]?.[x])return false;
 return true;
}
function rand(seed,tick,id){let h=(seed^Math.imul(tick+1,0x9e3779b1))>>>0;for(let i=0;i<id.length;i++)h=Math.imul(h^id.charCodeAt(i),16777619)>>>0;return h}
export function planPatrol(floor,hero,secrets,seed,tick){
 const moving=[],occupied=new Set(floor.objects.filter(o=>!o.dead&&['enemy','boss'].includes(o.kind)).map(o=>key(o.x,o.y)));
 if(patrolSafeCell(hero.x,hero.y)||secrets.some(o=>o.x===hero.x&&o.y===hero.y)||floor.objects.some(o=>!['enemy','boss'].includes(o.kind)&&o.x===hero.x&&o.y===hero.y&&!o.opened))return {moving,engage:null};
 // Move only nearby enemies, with a leash to their spawn; bosses keep the seal.
 for(const e of floor.objects){
  if(e.kind!=='enemy'||e.dead||dist(e,hero)>7)continue;
  const area=patrolArea(floor,e,secrets),r=rand(seed,tick,e.id),seen=dist(e,hero)<=5&&clearSight(floor.tiles,e,hero);
  const candidates=dirs.map(([dx,dy])=>({x:e.x+dx,y:e.y+dy})).filter(p=>area.has(key(p.x,p.y))&&!occupied.has(key(p.x,p.y)));
  if(!candidates.length)continue;
  if(seen){const nearer=candidates.filter(p=>dist(p,hero)<dist(e,hero));if(nearer.length){nearer.sort((a,b)=>dist(a,hero)-dist(b,hero));const p=nearer[0];if(p.x===hero.x&&p.y===hero.y)return {moving,engage:e.id};
   occupied.delete(key(e.x,e.y));occupied.add(key(p.x,p.y));moving.push({id:e.id,fromX:e.x,fromY:e.y,x:p.x,y:p.y,alert:true});continue}}
  // Wandering is staggered, not synchronized; never jump or enter the hero's cell by accident.
  if(r%5===0)continue;const options=candidates.filter(p=>p.x!==hero.x||p.y!==hero.y);if(!options.length)continue;
  const p=options[(r>>>7)%options.length];occupied.delete(key(e.x,e.y));occupied.add(key(p.x,p.y));moving.push({id:e.id,fromX:e.x,fromY:e.y,x:p.x,y:p.y,alert:false});
 }
 return {moving,engage:null};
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
  e.x=x;e.y=y;
 }
 original.patrolTick=tick;return true;
}
export function patrolPose(move,now){
 if(!move)return null;const p=Math.max(0,Math.min(1,(now-move.start)/PATROL_GLIDE)),ease=p*p*(3-2*p);
 return {x:move.fromX+(move.x-move.fromX)*ease,y:move.fromY+(move.y-move.fromY)*ease,walk:p<1?Math.sin(p*Math.PI*2):0,progress:p,alert:move.alert};
}
