const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
export function createPace(stamina=100){return {stamina:clamp(Number.isFinite(stamina)?stamina:100,0,100),speed:0,exhausted:stamina<=0,steps:0,bob:0}}
export function planPace(state,dt,{moving=false,sprint=false}={}){
 dt=clamp(Number.isFinite(dt)?dt:0,0,.065);
 const exhausted=state.exhausted?state.stamina<22:state.stamina<=0;
 const running=moving&&sprint&&!exhausted&&state.stamina>0;
 const target=moving?(running?4.05:2.55):0;
 return {...state,exhausted,running,speed:moving?state.speed+(target-state.speed)*Math.min(1,dt*9):0};
}
export function finishPace(state,dt,distance){
 dt=clamp(Number.isFinite(dt)?dt:0,0,.065);distance=clamp(Number.isFinite(distance)?distance:0,0,.30);
 const moving=distance>.001,stamina=clamp(state.stamina+(moving&&state.running?-19*dt:10*dt),0,100);
 let steps=state.steps+distance,footstep=false;const stride=state.running?.84:.63;
 if(steps>=stride){steps%=stride;footstep=true}
 return {...state,stamina,exhausted:state.exhausted||stamina<=0,steps,bob:state.bob+distance*(state.running?8.3:9.1),footstep};
}
export function restPace(state,dt){return {...state,stamina:clamp(state.stamina+16*clamp(Number.isFinite(dt)?dt:0,0,.5),0,100),speed:0,running:false,exhausted:state.exhausted&&state.stamina<22,footstep:false}}
