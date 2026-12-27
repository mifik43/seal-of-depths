/** Original non-musical game Foley. All sound is synthesized in the browser; no music, recordings, network, or microphone. */
const AudioCtor=()=>globalThis.AudioContext||globalThis.webkitAudioContext;
export class Soundscape {
 constructor(){this.ctx=null;this.master=null;this.enabled=false;this.wind=null;this.noise=null;this.volume=.20}
 async enable(){const C=AudioCtor();if(!C)return false;try{if(!this.ctx){this.ctx=new C();this.master=this.ctx.createGain();this.master.gain.value=this.volume;this.master.connect(this.ctx.destination);const len=Math.max(1,Math.floor(this.ctx.sampleRate*1.6));this.noise=this.ctx.createBuffer(1,len,this.ctx.sampleRate);const data=this.noise.getChannelData(0);for(let i=0;i<len;i++)data[i]=Math.random()*2-1}await this.ctx.resume();this.enabled=this.ctx.state==='running';if(this.enabled)this.master.gain.setTargetAtTime(this.volume,this.ctx.currentTime,.04);return this.enabled}catch{this.enabled=false;return false}}
 disable(){this.enabled=false;this.ambient(false);if(this.ctx&&this.master)this.master.gain.setTargetAtTime(0,this.ctx.currentTime,.03)}
 setVolume(v){this.volume=Math.max(0,Math.min(.4,Number(v)||0));if(this.enabled&&this.master)this.master.gain.setTargetAtTime(this.volume,this.ctx.currentTime,.04)}
 burst({duration=.19,freq=700,q=.7,level=.22,high=false}={}){if(!this.enabled||!this.ctx||this.ctx.state!=='running')return;const c=this.ctx,now=c.currentTime,src=c.createBufferSource(),filter=c.createBiquadFilter(),gain=c.createGain();src.buffer=this.noise;filter.type=high?'bandpass':'lowpass';filter.frequency.value=freq;filter.Q.value=q;gain.gain.setValueAtTime(.0001,now);gain.gain.exponentialRampToValueAtTime(Math.max(.001,level),now+.012);gain.gain.exponentialRampToValueAtTime(.0001,now+duration);src.connect(filter);filter.connect(gain);gain.connect(this.master);src.start(now,Math.random()*.7);src.stop(now+duration+.01);src.onended=()=>{src.disconnect();filter.disconnect();gain.disconnect()}}
 thud(freq=70,duration=.12,level=.17){if(!this.enabled||!this.ctx||this.ctx.state!=='running')return;const c=this.ctx,now=c.currentTime,o=c.createOscillator(),g=c.createGain();o.type='sine';o.frequency.setValueAtTime(freq,now);o.frequency.exponentialRampToValueAtTime(Math.max(28,freq*.55),now+duration);g.gain.setValueAtTime(level,now);g.gain.exponentialRampToValueAtTime(.0001,now+duration);o.connect(g);g.connect(this.master);o.start(now);o.stop(now+duration+.01);o.onended=()=>{o.disconnect();g.disconnect()}}
 step(running=false){this.burst({duration:running?.15:.19,freq:420+Math.random()*280,level:running?.30:.20});this.thud(running?95:70,.11,running?.23:.14)}
 attack(hit=true,magic=false){this.burst({duration:.21,freq:magic?1600:900,q:magic?1.8:.6,level:.24,high:magic});if(hit){this.burst({duration:.13,freq:2600,q:2.1,level:.17,high:true});this.thud(115,.14,.18)}}
 hurt(){this.thud(62,.23,.23);this.burst({duration:.24,freq:250,level:.28})}
 interaction(kind){
  if(['buy','sell','haggle','loot','quest'].includes(kind)){this.burst({duration:.23,freq:2300,q:4,level:.14,high:true});this.thud(145,.09,.08)}
  else if(['craft','upgrade','disarm'].includes(kind)){this.burst({duration:.31,freq:1800,q:2.5,level:.26,high:true});this.thud(95,.16,.22)}
  else if(['bless','rest','use','secret'].includes(kind))this.burst({duration:.52,freq:850,q:1.9,level:.13,high:true});
  else this.pickup();
 }
 pickup(){this.burst({duration:.15,freq:1800,q:5,level:.10,high:true})}
 ambient(on){if(!this.enabled||!this.ctx)on=false;if(!on){if(this.wind){const {src,filter,gain}=this.wind;this.wind=null;try{src.stop()}catch{}src.disconnect();filter.disconnect();gain.disconnect()}return}if(this.wind||this.ctx.state!=='running')return;const c=this.ctx,src=c.createBufferSource(),filter=c.createBiquadFilter(),gain=c.createGain();src.buffer=this.noise;src.loop=true;filter.type='lowpass';filter.frequency.value=170;gain.gain.value=.032;src.connect(filter);filter.connect(gain);gain.connect(this.master);src.start();this.wind={src,filter,gain}}
}
