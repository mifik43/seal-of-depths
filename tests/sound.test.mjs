import {test} from 'node:test';
import assert from 'node:assert/strict';
import {Soundscape,soundScene} from '../web/sound.mjs';
import {fountainProximity,townProps} from '../web/town-world.mjs';

class Param {value=0;setValueAtTime(v){this.value=v} exponentialRampToValueAtTime(v){this.value=v} setTargetAtTime(v){this.value=v}}
class Node {gain=new Param();frequency=new Param();Q=new Param();threshold=new Param();knee=new Param();ratio=new Param();attack=new Param();release=new Param();connect(){}disconnect(){this.disconnected=true}start(){this.started=true}stop(){this.stopped=true}}
class Context {state='suspended';sampleRate=8000;currentTime=1;destination={};async resume(){this.state='running'} createGain(){return new Node()}createDynamicsCompressor(){return new Node()}createBuffer(){return {getChannelData:()=>new Float32Array(24000)}}createBufferSource(){return new Node()}createBiquadFilter(){return new Node()}createOscillator(){return new Node()}}
const fake=()=>new Soundscape({context:()=>Context,random:()=>.5});
test('opt-in synthesis, independent gains, visibility cleanup and hard voice cap',async()=>{
 const s=fake();s.step();assert.equal(s.ctx,null);assert(await s.enable());
 s.ambient('harbor',.7);assert.equal(s.bed.layers.length,3);assert.equal(s.bed.layers[2].g.gain.value,.105);
 s.setEffects(.3);s.setEnvironment(.5);s.setVolume(99);
 assert.equal(s.fx.gain.value,.3);assert.equal(s.bg.gain.value,.5);assert.equal(s.master.gain.value,.4);
 s.step();s.step();assert.equal(s.voices.size,2);
 for(let i=0;i<20;i++)s.attack(true,true);assert.equal(s.voices.size,24);
 const voices=[...s.voices],layers=s.bed.layers;s.setHidden(true);assert.equal(s.master.gain.value,0);assert.equal(s.voices.size,0);assert.equal(s.bed,null);
 assert(voices.every(v=>v.src.disconnected));assert(layers.every(v=>v.src.stopped&&v.src.disconnected));
 s.interaction('level');assert.equal(s.voices.size,0);s.setHidden(false);s.ambient('deep');assert.equal(s.bed.scene,'deep');
 s.setEnvironment(0);assert.equal(s.bed,null);s.ambient('deep');assert.equal(s.bed,null);
 s.setEffects(0);s.attack();assert.equal(s.voices.size,0);s.disable();assert.equal(s.master.gain.value,0);
});
test('scene and water reflect actual geography',()=>{
 assert.equal(soundScene(null,null),null);assert.equal(soundScene({depth:1},null),'dungeon');assert.equal(soundScene({depth:4},null),'deep');
 assert.equal(soundScene({depth:1},{zone:'glade'}),'glade');assert.equal(soundScene({depth:1},{zone:'north-mine'}),'cave');
 for(const city of ['harbor','glade']){const f=townProps(city).find(n=>n.kind==='fountain');assert.ok(f);assert.equal(fountainProximity({x:f.wx,y:f.wy},city),1);assert.equal(fountainProximity({x:f.wx+6,y:f.wy},city),0);assert(fountainProximity({x:f.wx+.2,y:f.wy},city)>.9);}
 assert.equal(fountainProximity({x:7.5,y:5.5},'iron'),0);
});
test('state observation sounds exactly once after real transition, including level jumps, trap and enemy without save replay',()=>{
 const s=fake(),calls=[];s.interaction=kind=>calls.push(kind);s.monster=e=>calls.push(e.id);
 const hero={level:9,hp:30,depth:2,combat:null,floor:{objects:[{id:'m',kind:'boss'},{id:'t',kind:'trap',opened:false}]}};
 s.observe(hero);assert.deepEqual(calls,[]);
 hero.level=11;hero.combat='m';hero.floor.objects[1].opened=true;hero.hp=20;s.observe(hero);s.observe(hero);assert.deepEqual(calls,['level','m','trap']);
 s.observe({...hero,level:18});assert.equal(calls.length,3);
 s.reset(hero);hero.depth=3;hero.floor.objects=[{kind:'trap',id:'u',opened:true}];hero.hp=3;s.observe(hero);assert.equal(calls.length,3);
});
test('new combat conditions and actual story choices produce one distinct sound; save import never replays',()=>{
 const s=fake(),calls=[];s.interaction=kind=>calls.push(kind);s.monster=()=>{};
 const hero={level:1,hp:20,depth:1,combat:'a',floor:{objects:[]},conditions:{},storyPath:{}};
 s.observe(hero);hero.conditions.poison=2;s.observe(hero);s.observe(hero);assert.deepEqual(calls,['status-poison']);
 hero.conditions.poison=1;s.observe(hero);assert.equal(calls.length,1);hero.conditions={};hero.combat=null;hero.storyPath[1]='guard';s.observe(hero);assert.deepEqual(calls,['status-poison','quest']);
 s.observe({...hero,conditions:{burn:2}});assert.equal(calls.length,2);
});
test('enemy effect cue plays on fresh effect only and never replays on importing',()=>{
 const s=fake(),calls=[];s.interaction=kind=>calls.push(kind);s.monster=()=>{};
 const h={level:1,hp:30,depth:1,combat:'a',floor:{objects:[]},enemyEffects:{}};
 s.observe(h);h.enemyEffects.exposed=2;s.observe(h);s.observe(h);
 assert.deepEqual(calls,['enemy-exposed']);h.enemyEffects.exposed=1;s.observe(h);
 assert.equal(calls.length,1);s.observe({...h,enemyEffects:{burn:2}});assert.equal(calls.length,1)
});
