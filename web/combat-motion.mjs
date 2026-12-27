/** Pure presentation timeline. Engine actions and damage are resolved exactly once, before animation. */
export const BATTLE_MS=1480;
const clamp=n=>Math.max(0,Math.min(1,n));
const pulse=(t,a,b)=>t<=a||t>=b?0:Math.sin(Math.PI*(t-a)/(b-a));
const ease=t=>1-(1-clamp(t))**3;
export function battleMotion(events,action,classId,target,start){
 const hero=events.find(e=>e.side==='hero'),counter=events.find(e=>e.side==='enemy');
 return {start,action,classId,target:{...target},hero:hero||null,counter:counter||null,defeat:!!hero?.killed,
  tone:classId==='mage'?(action==='skill'?'fire':action==='special'?'lightning':'arcane'):classId==='cleric'?'holy':classId==='ranger'?'arrow':'steel'};
}
export function battleFrameAt(battle,now){
 if(!battle)return null;
 const t=clamp((now-battle.start)/BATTLE_MS),hero=!!battle.hero,counter=!!battle.counter;
 const impact=hero&&battle.hero.damage>0?pulse(t,.24,.61):0;
 const counterT=hero?t:Math.min(1,t+.22);
 const windup=counter?pulse(counterT,.47,.69):0;
 const strike=counter?pulse(counterT,.63,.85):0;
 const lunge=counter?pulse(counterT,.53,.91):0;
 const fall=battle.defeat?ease((t-.35)/.65):0;
 const guard=['guard','ward','dodge','feint'].includes(battle.action)?pulse(t,.03,.91):0;
 return {...battle,t,counterT,done:t>=1,swing:hero?pulse(t,.02,.57):0,impact,lunge,fall,windup,strike,
  recoil:counter&&battle.counter.damage>0?pulse(counterT,.70,1):0,guard,
  projectile:hero&&t>=.13&&t<=.36?clamp((t-.13)/.23):null,
  heal:['potion','greater','elixir','ether','tonic','greater_ether','aurora_tonic'].includes(battle.action)?pulse(t,.03,.50):0};
}
