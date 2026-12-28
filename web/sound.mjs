/** Original non-musical Foley: local WebAudio synthesis, no recordings or remote media.
 * All voices share a conservative mix and a hard concurrency cap. */
const AudioCtor=()=>globalThis.AudioContext||globalThis.webkitAudioContext;
const clamp=(v,lo=0,hi=1)=>Math.max(lo,Math.min(hi,Number(v)||0));
const THEMES={
 dungeon:{wind:[180,.09],texture:[620,.025],interval:[5,12]},
 deep:{wind:[100,.11],texture:[490,.03],interval:[4,10]},
 harbor:{wind:[530,.055],texture:[1100,.035],interval:[6,11]},
 glade:{wind:[760,.06],texture:[1250,.036],interval:[3,8]},
 iron:{wind:[300,.06],texture:[750,.044],interval:[5,10]},
 roads:{wind:[420,.08],texture:[1350,.036],interval:[4,9]},
 cave:{wind:[120,.10],texture:[470,.033],interval:[4,9]}
};
export function soundScene(hero,town){
 if(!hero)return null;
 if(town)return Object.hasOwn(THEMES,town.zone)?town.zone:'cave';
 return hero.depth>=4?'deep':'dungeon';
}
export class Soundscape {
 constructor({context=AudioCtor,random=Math.random}={}){
  this.context=context;this.random=random;this.ctx=null;this.master=null;this.enabled=false;this.hidden=false;
  this.bed=null;this.noise=null;this.volume=.20;this.effects=.75;this.environment=.65;this.voices=new Set();
  this.hero=null;this.snapshot=null;this.nextDetail=0;this.nextStep=0;
 }
 randomBetween(a,b){return a+(b-a)*this.random()}
 get canPlay(){return this.enabled&&!this.hidden&&this.ctx?.state==='running'}
 async enable(){
  const C=this.context();if(!C)return false;
  try{
   if(!this.ctx){
    const c=this.ctx=new C();this.master=c.createGain();this.master.gain.value=0;
    this.fx=c.createGain();this.fx.gain.value=this.effects;this.fx.connect(this.master);
    this.bg=c.createGain();this.bg.gain.value=this.environment;this.bg.connect(this.master);
    this.limiter=c.createDynamicsCompressor();this.limiter.threshold.value=-16;this.limiter.knee.value=8;this.limiter.ratio.value=8;this.limiter.attack.value=.004;this.limiter.release.value=.15;
    this.master.connect(this.limiter);this.limiter.connect(c.destination);
    const len=Math.max(1,c.sampleRate*3);this.noise=c.createBuffer(1,len,c.sampleRate);
    const data=this.noise.getChannelData(0);for(let i=0;i<len;i++)data[i]=this.random()*2-1;
   }
   await this.ctx.resume();this.enabled=this.ctx.state==='running';this.mix();return this.enabled;
  }catch{this.enabled=false;return false}
 }
 mix(){if(this.master)this.master.gain.setTargetAtTime(this.enabled&&!this.hidden?this.volume:0,this.ctx.currentTime,.025)}
 disable(){this.enabled=false;this.mix();this.stopBed();this.stopVoices()}
 setHidden(hidden){this.hidden=!!hidden;this.mix();if(this.hidden){this.stopBed();this.stopVoices()}}
 setVolume(v){this.volume=clamp(v,0,.4);this.mix()}
 setEffects(v){this.effects=clamp(v);if(this.fx)this.fx.gain.setTargetAtTime(this.effects,this.ctx.currentTime,.035)}
 setEnvironment(v){this.environment=clamp(v);if(this.bg)this.bg.gain.setTargetAtTime(this.environment,this.ctx.currentTime,.035);if(!this.environment)this.stopBed()}
 // The source is always stopped and disconnected, even on visibility change.
 voice(src,nodes,start,end,offset){
  if(this.voices.size>=24){for(const node of [src,...nodes])node.disconnect();return}
  const record={src,nodes};this.voices.add(record);src.onended=()=>this.disposeVoice(record);
  if(offset===undefined)src.start(start);else src.start(start,offset);
  src.stop(end);
 }
 disposeVoice(record){if(!this.voices.delete(record))return;record.src.disconnect();for(const n of record.nodes)n.disconnect()}
 stopVoices(){for(const v of [...this.voices]){try{v.src.stop()}catch{}this.disposeVoice(v)}}
 envelope(g,at,level,duration,attack=.012){
  g.gain.setValueAtTime(.0001,at);g.gain.exponentialRampToValueAtTime(Math.max(.0002,level),at+Math.min(attack,duration*.3));g.gain.exponentialRampToValueAtTime(.0001,at+duration);
 }
 burst({duration=.19,freq=700,q=.7,level=.22,high=false,delay=0,ambient=false}={}){
  if(!this.canPlay||(!this.effects&&!ambient)||(!this.environment&&ambient)||this.voices.size>=24)return;
  const c=this.ctx,now=c.currentTime+delay,src=c.createBufferSource(),filter=c.createBiquadFilter(),gain=c.createGain();
  src.buffer=this.noise;filter.type=high?'bandpass':'lowpass';filter.frequency.value=freq;filter.Q.value=q;
  this.envelope(gain,now,level,duration,ambient?.18:.009);
  src.connect(filter);filter.connect(gain);gain.connect(ambient?this.bg:this.fx);
  this.voice(src,[filter,gain],now,now+duration+.01,this.randomBetween(0,.8));
 }
 tone(freq,end,duration,level,{type='sine',delay=0,ambient=false}={}){
  if(!this.canPlay||(!this.effects&&!ambient)||(!this.environment&&ambient)||this.voices.size>=24)return;
  const c=this.ctx,now=c.currentTime+delay,o=c.createOscillator(),g=c.createGain();o.type=type;
  o.frequency.setValueAtTime(freq,now);o.frequency.exponentialRampToValueAtTime(Math.max(28,end),now+duration);
  this.envelope(g,now,level,duration,.008);o.connect(g);g.connect(ambient?this.bg:this.fx);this.voice(o,[g],now,now+duration+.01);
 }
 thud(freq=70,duration=.12,level=.17,delay=0){this.tone(freq,freq*.55,duration,level,{delay})}
 step(running=false,surface='stone'){
  if(!this.canPlay)return;const now=this.ctx.currentTime;if(now<this.nextStep)return;this.nextStep=now+(running?.15:.21);
  const grass=surface==='grass',gravel=surface==='gravel';
  this.burst({duration:grass?.14:.18,freq:this.randomBetween(grass?1100:gravel?750:350,grass?1900:gravel?1100:650),level:running?.20:.13});
  this.thud(grass?84:running?96:72,.105,running?.14:.09);
  if(gravel)this.burst({duration:.09,freq:1650,q:.9,level:.067,high:true,delay:.035});
 }
 attack(hit=true,magic=false){
  this.burst({duration:magic?.24:.13,freq:magic?1600:900,q:magic?1.8:.6,level:.22,high:magic});
  if(magic)this.tone(470,850,.19,.09,{type:'sine'});
  if(hit){this.burst({duration:.17,freq:magic?1600:2800,q:2.1,level:.19,high:true,delay:.085});this.thud(magic?105:145,.14,.15,.07)}
 }
 hurt(){this.thud(67,.23,.22);this.burst({duration:.22,freq:240,level:.25})}
 monster(enemy={}){
  const boss=enemy.kind==='boss';const size=boss?1:.7;
  this.burst({duration:boss?.60:.33,freq:boss?270:470,q:1.55,level:.23*size});
  this.tone(boss?82:119,boss?42:66,boss?.59:.31,.16*size,{type:'triangle'});
  if(boss)this.burst({duration:.37,freq:640,q:1.7,level:.13,delay:.23});
 }
 pickup(){this.burst({duration:.11,freq:2100,q:3.6,level:.12,high:true});this.tone(910,850,.093,.055)}
 interaction(kind){
  switch(kind){
   case 'loot':this.burst({duration:.25,freq:410,level:.25});this.thud(110,.13,.14);this.burst({duration:.22,freq:2100,q:3.2,level:.19,high:true,delay:.15});break;
   case 'buy':case 'sell':case 'haggle':this.pickup();this.burst({duration:.12,freq:3100,q:4,level:.12,high:true,delay:.12});break;
   case 'craft':case 'upgrade':case 'repair':this.burst({duration:.22,freq:2500,q:2.8,level:.22,high:true});this.tone(600,485,.21,.07);this.thud(118,.12,.17,.22);this.burst({duration:.22,freq:1750,q:2,level:.17,high:true,delay:.23});break;
   case 'disarm':this.burst({duration:.08,freq:1800,q:2.5,level:.18,high:true});this.burst({duration:.18,freq:520,q:1.1,level:.12,delay:.1});break;
   case 'status-poison':this.burst({duration:.38,freq:850,q:1.9,level:.18,high:true});break;
   case 'status-bleed':this.burst({duration:.17,freq:380,level:.14});this.thud(58,.21,.11,.08);break;
   case 'status-burn':this.burst({duration:.44,freq:2200,q:.7,level:.19,high:true});break;
   case 'status-chill':this.burst({duration:.36,freq:2800,q:2.4,level:.14,high:true});break;
   case 'status-shaken':this.thud(90,.32,.20);this.burst({duration:.26,freq:280,level:.12});break;
   case 'rune-solved':this.burst({duration:.48,freq:2300,q:2.7,level:.15,high:true});this.tone(470,810,.35,.08,{type:'sine'});this.thud(130,.19,.12,.19);break;
   case 'rune-miss':this.burst({duration:.28,freq:430,q:1.8,level:.16});this.thud(64,.18,.12);break;
   case 'enemy-exposed':this.burst({duration:.22,freq:2300,q:2.1,level:.16,high:true});this.thud(145,.14,.12,.07);break;
   case 'enemy-weakened':this.burst({duration:.27,freq:900,q:2.0,level:.13,high:true});this.tone(210,105,.26,.06,{type:'triangle'});break;
   case 'enemy-burn':this.burst({duration:.35,freq:1750,q:1.0,level:.14,high:true});break;
   case 'enemy-bleed':this.burst({duration:.15,freq:450,q:1.8,level:.14});break;
   case 'cleanse':this.burst({duration:.25,freq:1600,q:2.6,level:.12,high:true});this.burst({duration:.32,freq:700,q:1.3,level:.10,delay:.1});break;
   case 'trap':this.burst({duration:.18,freq:2300,q:1.6,level:.26,high:true});this.thud(92,.27,.25,.06);this.burst({duration:.32,freq:600,level:.18,delay:.10});break;
   case 'bless':case 'rest':case 'use':case 'secret':this.burst({duration:.58,freq:850,q:1.9,level:.12,high:true});this.tone(620,880,.48,.08,{type:'sine'});break;
   case 'level':this.burst({duration:.7,freq:1900,q:1.6,level:.17,high:true});this.tone(300,820,.54,.11,{type:'triangle'});break;
   case 'quest':case 'guild':this.pickup();this.burst({duration:.24,freq:850,q:1.6,level:.16,high:true,delay:.13});break;
   default:this.pickup();
  }
 }
 // Keep observing while muted; enabling, import and reload cannot replay old rewards.
 reset(hero){this.hero=hero;this.snapshot=hero?this.capture(hero):null;this.nextStep=0}
 capture(hero){return {level:hero.level,hp:hero.hp,combat:hero.combat,depth:hero.depth,conditions:new Set(Object.keys(hero.conditions||{})),enemyEffects:new Set(Object.keys(hero.enemyEffects||{})),story:new Set(Object.keys(hero.storyPath||{})),opened:new Set((hero.floor?.objects||[]).filter(o=>o.kind==='trap'&&o.opened).map(o=>o.id))}}
 observe(hero){
  if(!hero||this.hero!==hero||!this.snapshot){this.reset(hero);return}
  const old=this.snapshot,now=this.capture(hero);this.snapshot=now;
  if(now.level>old.level)this.interaction('level');
  if(now.combat&&now.combat!==old.combat)this.monster(hero.floor?.objects?.find(o=>o.id===now.combat));
  if(now.combat&&now.combat===old.combat)for(const id of now.conditions)if(!old.conditions.has(id)&&['poison','bleed','burn','chill','shaken'].includes(id))this.interaction('status-'+id);
  if(now.combat&&now.combat===old.combat)for(const id of now.enemyEffects)if(!old.enemyEffects.has(id)&&['exposed','weakened','burn','bleed'].includes(id))this.interaction('enemy-'+id);
  if([...now.story].some(id=>!old.story.has(id)))this.interaction('quest');
  if(now.depth===old.depth&&[...now.opened].some(id=>!old.opened.has(id)))this.interaction(now.hp<old.hp||hero.log?.[0]?.startsWith('Ловушка!')?'trap':'disarm');
 }
 loop(freq,level,type='lowpass'){
  const c=this.ctx,src=c.createBufferSource(),f=c.createBiquadFilter(),g=c.createGain();src.buffer=this.noise;src.loop=true;f.type=type;f.frequency.value=freq;f.Q.value=.7;
  src.connect(f);f.connect(g);g.connect(this.bg);g.gain.value=0;g.gain.setTargetAtTime(level,c.currentTime,.23);src.start(0,this.randomBetween(0,1.5));
  return {src,f,g};
 }
 stopBed(){if(!this.bed)return;for(const {src,f,g} of this.bed.layers){try{src.stop()}catch{}src.disconnect();f.disconnect();g.disconnect()}this.bed=null}
 ambient(scene,fountain=0){
  if(!this.canPlay||!this.environment||!Object.hasOwn(THEMES,scene)){this.stopBed();return}
  const c=this.ctx,t=THEMES[scene];
  if(this.bed?.scene!==scene){this.stopBed();this.bed={scene,layers:[this.loop(...t.wind),this.loop(...t.texture,'bandpass'),this.loop(1900,0,'bandpass')]};this.nextDetail=c.currentTime+this.randomBetween(...t.interval)}
  // Distance-dependent water hiss at actual decorative fountains.
  this.bed.layers[2].g.gain.setTargetAtTime(clamp(fountain)*.15,c.currentTime,.18);
  if(c.currentTime<this.nextDetail)return;
  this.nextDetail=c.currentTime+this.randomBetween(...t.interval);
  if(['dungeon','deep','cave'].includes(scene)){this.tone(820,575,.16,.07,{ambient:true});this.burst({duration:.40,freq:440,q:1.3,level:.07,ambient:true,delay:.06})}
  else if(scene==='iron'){this.burst({duration:.20,freq:2200,q:2.6,level:.10,high:true,ambient:true});this.tone(550,390,.20,.04,{ambient:true})}
  else{this.burst({duration:this.randomBetween(.38,.78),freq:scene==='harbor'?1250:1750,q:1.5,level:.10,high:true,ambient:true});if(scene!=='harbor')this.tone(2500,1800,.13,.04,{ambient:true})}
 }
}
