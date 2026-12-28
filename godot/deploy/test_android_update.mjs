import assert from "node:assert/strict";
import {createHash, webcrypto} from "node:crypto";
import {readFile,readdir} from "node:fs/promises";
import {join} from "node:path";
import {
  ORIGIN, PACKAGE_ID, LEGACY_PACKAGE_ID, MANIFEST_PATH, LEGACY_MANIFEST_PATH, MAX_APK_SIZE, MAX_CHUNK_SIZE, validateManifest,
  fetchManifest, downloadApk
} from "./browser/android.js";
let checks=0;
function check(fn) {fn();checks++;}
async function rejects(fn) {await assert.rejects(fn);checks++;}
const first = Uint8Array.from([0x50,0x4b,0x03,0x04,1,2,3]);
const second = Uint8Array.from([4,5,6,7,8]);
const expected=Buffer.concat([first,second]);
const digest=createHash("sha256").update(expected).digest("hex");
const make=()=>({
  package:PACKAGE_ID,version_code:20,version_name:"0.20.0",
  sha256:digest,size:expected.length,chunks:[
    {path:"/android-v20-part-01.bin",size:first.length},
    {path:"/android-v20-part-02.bin",size:second.length}
  ]
});
const manifest=validateManifest(make());
check(()=>assert.equal(manifest.size,12));
check(()=>assert(Object.isFrozen(manifest.chunks)));
const requests=[];
function mock(url,options){
  requests.push(url);
  assert.equal(options.redirect,"error");
  assert.equal(options.credentials,"omit");
  assert.equal(options.mode,"same-origin");
  if(url===ORIGIN+MANIFEST_PATH)return Promise.resolve(new Response(JSON.stringify(make()),{status:200}));
  if(url===ORIGIN+manifest.chunks[0].path)return Promise.resolve(new Response(first,{status:200}));
  if(url===ORIGIN+manifest.chunks[1].path)return Promise.resolve(new Response(second,{status:200}));
  throw new Error("unexpected URL");
}
const loaded=await fetchManifest(mock);
check(()=>assert.deepEqual(loaded,manifest));
const progress=[];
const data=await downloadApk(loaded,{fetcher:mock,subtle:webcrypto.subtle,onProgress:(done,total)=>progress.push([done,total])});
check(()=>assert.deepEqual(Buffer.from(data),expected));
check(()=>assert.deepEqual(requests,[ORIGIN+MANIFEST_PATH,...manifest.chunks.map(c=>ORIGIN+c.path)]));
check(()=>assert.deepEqual(progress,[[0,12],[7,12],[12,12]]));
for(const [field,value] of [
  ["package","com.invalid"],["package",LEGACY_PACKAGE_ID],["version_code",19],["version_code","20"],["version_code",20.1],["version_code",0],
  ["version_name","0.020.0"],["version_name","evil"],["sha256","a".repeat(63)],
  ["sha256","A".repeat(64)],["size",MAX_APK_SIZE+1],["size",13],["chunks",[]],
  ["chunks",[{path:"https://evil.example/file",size:12}]],
  ["chunks",[{path:"/android-v20-part-01.bin?other=1",size:12}]],
  ["chunks",[{path:"/android-v20-part-01.bin",size:7},{path:"/android-v20-part-01.bin",size:5}]],
  ["chunks",[{path:"/android-v20-part-01.bin",size:12,url:"https://evil.example"}]],
]){
  let changed=make();changed[field]=value;
  check(()=>assert.throws(()=>validateManifest(changed)));
}
let changed=make();changed.url="https://evil.example";
check(()=>assert.throws(()=>validateManifest(changed)));
changed=make();changed.size=MAX_CHUNK_SIZE+1;changed.chunks=[{path:"/android-v20-part-01.bin",size:changed.size}];
check(()=>assert.throws(()=>validateManifest(changed)));
await rejects(()=>fetchManifest(async()=>new Response("",{status:404})));
await rejects(()=>fetchManifest(async()=>new Response("x".repeat(8193))));
await rejects(()=>fetchManifest(async()=>new Response("<html>error</html>")));
await rejects(()=>fetchManifest(async()=>{throw new Error("offline")}));
await rejects(()=>fetchManifest(async()=>({status:200,redirected:true,url:ORIGIN+MANIFEST_PATH,body:new Response(JSON.stringify(make())).body})));
await rejects(()=>downloadApk(manifest,{subtle:webcrypto.subtle,fetcher:async()=>new Response(first.subarray(0,6))}));
await rejects(()=>downloadApk(manifest,{subtle:webcrypto.subtle,fetcher:async()=>new Response(new Uint8Array(first.length+1))}));
await rejects(()=>downloadApk({...make(),sha256:"a".repeat(64)},{subtle:webcrypto.subtle,fetcher:mock}));
const aborted=new AbortController();aborted.abort();
await rejects(()=>downloadApk(manifest,{subtle:webcrypto.subtle,fetcher:mock,signal:aborted.signal}));
check(()=>assert.throws(()=>validateManifest({...make(),chunks:make().chunks.reverse()})));
// Legacy path is separately pinned and can never accept a preview20 APK.
const legacy=()=>({...make(),package:LEGACY_PACKAGE_ID,version_code:19,version_name:"0.19.0",chunks:[
  {path:"/android-v19-part-01.bin",size:first.length},{path:"/android-v19-part-02.bin",size:second.length}
]});
const legacyManifest=validateManifest(legacy(),"legacy");
check(()=>assert.equal(legacyManifest.package,LEGACY_PACKAGE_ID));
check(()=>assert.throws(()=>validateManifest(legacy(),"current")));
check(()=>assert.throws(()=>validateManifest(make(),"legacy")));
check(()=>assert.throws(()=>validateManifest({...legacy(),version_code:20},"legacy")));
check(()=>assert.throws(()=>validateManifest(make(),"https://evil.example")));
const legacyRequests=[];
const legacyFetch=(url,options)=>{
  legacyRequests.push(url);
  assert.equal(options.redirect,"error");
  if(url===ORIGIN+LEGACY_MANIFEST_PATH)return Promise.resolve(new Response(JSON.stringify(legacy()),{status:200}));
  if(url===ORIGIN+legacyManifest.chunks[0].path)return Promise.resolve(new Response(first));
  if(url===ORIGIN+legacyManifest.chunks[1].path)return Promise.resolve(new Response(second));
  throw new Error("unexpected legacy URL");
};
const oldLoaded=await fetchManifest(legacyFetch,undefined,"legacy");
check(()=>assert.deepEqual(oldLoaded,legacyManifest));
const oldData=await downloadApk(oldLoaded,{fetcher:legacyFetch,subtle:webcrypto.subtle,line:"legacy"});
check(()=>assert.deepEqual(Buffer.from(oldData),expected));
check(()=>assert.deepEqual(legacyRequests,[ORIGIN+LEGACY_MANIFEST_PATH,...legacyManifest.chunks.map(c=>ORIGIN+c.path)]));
await rejects(()=>fetchManifest(async()=>new Response(JSON.stringify(make())),undefined,"legacy"));
await rejects(()=>fetchManifest(async()=>new Response(JSON.stringify(legacy())),undefined,"current"));
await rejects(()=>fetchManifest(async()=>({status:200,redirected:true,url:ORIGIN+MANIFEST_PATH,body:new Response(JSON.stringify(legacy())).body}),undefined,"legacy"));
await rejects(()=>downloadApk({...legacy(),sha256:"a".repeat(64)},{subtle:webcrypto.subtle,fetcher:legacyFetch,line:"legacy"}));
await rejects(()=>downloadApk(legacyManifest,{subtle:webcrypto.subtle,fetcher:async()=>new Response(first.subarray(0,6)),line:"legacy"}));
// Retired public endpoint intentionally is not an installable manifest.
const retired=JSON.parse(await readFile(new URL("./browser/update.json",import.meta.url),"utf8"));
check(()=>assert.deepEqual(retired,{retired:true,package:LEGACY_PACKAGE_ID,last_version_code:19}));
check(()=>assert.throws(()=>validateManifest(retired,"legacy")));
check(()=>assert.throws(()=>validateManifest(retired,"current")));
await rejects(()=>fetchManifest(async()=>new Response(JSON.stringify(retired)),undefined,"legacy"));
// Optional exact final static distribution verification.
if(process.argv[2]){
  const dist=process.argv[2];
  const finalRetired=JSON.parse(await readFile(join(dist,LEGACY_MANIFEST_PATH),"utf8"));
  check(()=>assert.deepEqual(finalRetired,retired));
  const names=await readdir(dist);
  check(()=>assert(!names.some(n=>/^android-v(?:[1-9]|1[0-9])-part-\d+\.bin$/.test(n))));
  const live=validateManifest(JSON.parse(await readFile(join(dist,MANIFEST_PATH),"utf8")));
  const hash=createHash("sha256");
  let size=0;
  for(const part of live.chunks){
    const bytes=await readFile(join(dist,part.path));
    check(()=>assert.equal(bytes.length,part.size));
    size+=bytes.length;hash.update(bytes);
  }
  check(()=>assert.equal(size,live.size));
  check(()=>assert.equal(hash.digest("hex"),live.sha256));
  const legacyPage=await readFile(join(dist,"android-legacy.html"),"utf8");
  check(()=>assert(legacyPage.includes("Не удаляй старое приложение") && legacyPage.includes('href="android.html"') && !legacyPage.includes('src="android.js"')));
}
console.log("ANDROID WEB UPDATE: "+checks+"/"+checks+" checks passed; exact bytes verified, corruption and redirects rejected.");
