import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {DUNGEON_ATLASES,dungeonAsset,loadDungeonAssets,chestArtwork,dungeonImage} from '../web/dungeon-assets.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
test('the previous two closed chest atlas cells are unchanged and the opened companions are independently cached',async()=>{
 const images=[];
 const oldImage=globalThis.Image,oldDocument=globalThis.document;
 globalThis.Image=class {
  set src(path){this.path=path;const spec=DUNGEON_ATLASES[path.replace('/dungeon-','').replace('-v1.webp','')];this.naturalWidth=320*spec.columns;this.naturalHeight=320*spec.rows;images.push(path);queueMicrotask(()=>this.onload());}
 };
 globalThis.document={createElement:()=>{const cv={calls:[]};cv.getContext=()=>({drawImage:(...args)=>cv.calls.push(args)});return cv}};
 try{
  assert.equal(await loadDungeonAssets(),Object.keys(DUNGEON_ATLASES).length);
  for(const cache of [false,true]){
   const kind=cache?'cache':'chest',closed=chestArtwork(cache,false),opened=chestArtwork(cache,true);
   assert.deepEqual(dungeonAsset({kind},1),{atlas:'props',index:cache?3:2});
   assert.equal(closed,dungeonImage({kind},1));
   assert.equal(closed.calls[0][0].path,'/dungeon-props-v1.webp');
   assert.equal(closed.calls[0][1],cache?0:640);
   assert.equal(closed.calls[0][2],cache?320:0);
   assert.equal(opened.calls[0][0].path,'/dungeon-openchests-v1.webp');
   assert.equal(opened.calls[0][2],cache?320:0);
   assert.notEqual(opened,closed);
   assert.equal(chestArtwork(cache,true),opened);
   assert.equal(opened.width,320);
   assert.equal(opened.height,320);
  }
  assert.equal(images.filter(p=>p==='/dungeon-openchests-v1.webp').length,1);
 }finally{if(oldImage===undefined)delete globalThis.Image;else globalThis.Image=oldImage;if(oldDocument===undefined)delete globalThis.document;else globalThis.document=oldDocument;}
});
test('matched empty open artwork is a real bundled WebP cached only as a public game asset',async()=>{
 const data=await readFile(new URL('../web/dungeon-openchests-v1.webp',import.meta.url));
 assert.equal(data.subarray(0,4).toString(),'RIFF');
 assert.equal(data.subarray(8,12).toString(),'WEBP');
 assert.ok(data.length>10000&&data.length<250000);
 assert.ok(publicShellPath('/dungeon-openchests-v1.webp'));
 assert.ok(!publicShellPath('/dungeon-openchests-v1.webp?private=1'));
});
