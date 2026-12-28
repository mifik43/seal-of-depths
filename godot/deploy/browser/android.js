/** Public Android preview delivery. Fixed host, strict paths and bounded
 * response sizes; all bytes are checked before offering the APK. */
export const ORIGIN = "https://seal-of-depths-3d.maroonstoat4096.chatgpt.site";
export const PACKAGE_ID = "org.sealofdepths.game.preview20";
export const LEGACY_PACKAGE_ID = "org.sealofdepths.game.preview10";
export const MANIFEST_PATH = "/update-v20.json";
export const LEGACY_MANIFEST_PATH = "/update.json";
const LINES = Object.freeze({
  current:Object.freeze({package:PACKAGE_ID,path:MANIFEST_PATH,min:20,max:2100000000}),
  legacy:Object.freeze({package:LEGACY_PACKAGE_ID,path:LEGACY_MANIFEST_PATH,min:1,max:19})
});
const releaseLine = line => {
  if(line!=="current" && line!=="legacy") throw new Error("invalid_release_line");
  return LINES[line];
};
export const MANIFEST_LIMIT = 8192;
export const MAX_APK_SIZE = 256 * 1024 * 1024;
export const MAX_CHUNK_SIZE = 20 * 1024 * 1024;
export const MAX_CHUNKS = 16;
export const MAX_VERSION_CODE = 2100000000;

const isObject = x => typeof x === "object" && x !== null && !Array.isArray(x);
const int = (x, lo, hi) => Number.isInteger(x) && x >= lo && x <= hi;
const exactKeys = (x, keys) => isObject(x) && Object.keys(x).length === keys.length &&
  keys.every(key => Object.prototype.hasOwnProperty.call(x, key));
const versionName = value => typeof value === "string" && value.length <= 32 &&
  /^(?:0|[1-9][0-9]{0,9})\.(?:0|[1-9][0-9]{0,9})\.(?:0|[1-9][0-9]{0,9})$/.test(value);
export const chunkPath = (version, index) => "/android-v" + version + "-part-" + String(index).padStart(2, "0") + ".bin";

export function validateManifest(raw,line="current") {
  const info=releaseLine(line);
  if (!exactKeys(raw, ["package","version_code","version_name","sha256","size","chunks"]) ||
      raw.package !== info.package || !int(raw.version_code, info.min, info.max) ||
      !versionName(raw.version_name) || typeof raw.sha256 !== "string" || !/^[a-f0-9]{64}$/.test(raw.sha256) ||
      !int(raw.size, 1, MAX_APK_SIZE) || !Array.isArray(raw.chunks) || raw.chunks.length < 1 || raw.chunks.length > MAX_CHUNKS)
    throw new Error("invalid_manifest");
  let total = 0;
  let chunks = raw.chunks.map((part, i) => {
    if (!exactKeys(part, ["path","size"]) || part.path !== chunkPath(raw.version_code, i + 1) ||
        !int(part.size, 1, MAX_CHUNK_SIZE))
      throw new Error("invalid_chunk");
    total += part.size;
    return Object.freeze({path: part.path, size: part.size});
  });
  if (total !== raw.size || total > MAX_APK_SIZE) throw new Error("size_mismatch");
  return Object.freeze({
    package: info.package, version_code: raw.version_code, version_name: raw.version_name,
    sha256: raw.sha256, size: total, chunks: Object.freeze(chunks)
  });
}

async function fetchBounded(path, fetcher, externalSignal, timeoutMs, consume) {
  const controller = new AbortController();
  const cancel = () => controller.abort(new Error("cancelled"));
  if (externalSignal?.aborted) cancel();
  else externalSignal?.addEventListener("abort", cancel, {once:true});
  const timer = setTimeout(() => controller.abort(new Error("timeout")), timeoutMs);
  try {
    const expectedUrl = ORIGIN + path;
    const response = await fetcher(expectedUrl, {
      method:"GET", mode:"same-origin", credentials:"omit", cache:"no-store",
      redirect:"error", signal:controller.signal
    });
    if (response.status !== 200 || response.redirected || (response.url && response.url !== expectedUrl) || !response.body)
      throw new Error("bad_response");
    return await consume(response.body.getReader());
  } finally {
    clearTimeout(timer);
    externalSignal?.removeEventListener("abort", cancel);
  }
}

async function readInto(reader, buffer, start, max, exact) {
  let total=0;
  try {
    while (true) {
      const {done, value} = await reader.read();
      if (done) break;
      if (!(value instanceof Uint8Array) || total+value.byteLength>max) throw new Error("too_much_data");
      buffer.set(value,start+total);
      total += value.byteLength;
    }
    if (exact && total!==max) throw new Error("incomplete_file");
    return total;
  } catch (error) {
    await reader.cancel().catch(()=>{});
    throw error;
  } finally {
    reader.releaseLock();
  }
}

export async function fetchManifest(fetcher=globalThis.fetch, signal, line="current") {
  const info=releaseLine(line);
  const buffer = new Uint8Array(MANIFEST_LIMIT);
  const bytes = await fetchBounded(info.path,fetcher,signal,10000,
    reader=>readInto(reader,buffer,0,buffer.length,false));
  const json = new TextDecoder("utf-8",{fatal:true}).decode(buffer.subarray(0,bytes));
  return validateManifest(JSON.parse(json),line);
}

export async function downloadApk(rawManifest,{fetcher=globalThis.fetch,subtle=globalThis.crypto?.subtle,signal,onProgress=()=>{},line="current"}={}) {
  const manifest=validateManifest(rawManifest,line);
  if (!subtle) throw new Error("secure_context_required");
  let target = new Uint8Array(manifest.size);
  let offset=0;
  onProgress(0,manifest.size);
  for (const part of manifest.chunks) {
    if(signal?.aborted) throw new Error("cancelled");
    await fetchBounded(part.path,fetcher,signal,90000,
      reader=>readInto(reader,target,offset,part.size,true));
    offset+=part.size;
    onProgress(offset,manifest.size);
  }
  if (signal?.aborted) throw new Error("cancelled");
  // An APK is a ZIP file. Hash integrity is checked before any download
  // link is exposed. Android itself performs the authoritative signature check.
  if (target[0]!==0x50 || target[1]!==0x4b || target[2]!==0x03 || target[3]!==0x04)
    throw new Error("invalid_apk");
  const digest = Array.from(new Uint8Array(await subtle.digest("SHA-256",target)),
    b=>b.toString(16).padStart(2,"0")).join("");
  if (digest!==manifest.sha256) throw new Error("checksum_mismatch");
  if (signal?.aborted) throw new Error("cancelled");
  return target;
}

function launchPage() {
  const line=document.documentElement.dataset.androidLine==="legacy"?"legacy":"current";
  const get=id=>document.getElementById(id);
  const status=get("status"), version=get("version"), size=get("size"), progress=get("progress");
  const prepare=get("prepare"), retry=get("retry"), cancel=get("cancel"), download=get("download");
  let manifest=null, operation=null, url="";
  const clearUrl=()=>{ if(url){URL.revokeObjectURL(url);url="";} download.removeAttribute("href");download.hidden=true; };
  const showError=()=>{ status.textContent="Не удалось получить или проверить файл. Прежняя игра не изменена. Попробуй ещё раз."; };
  const refresh=async()=>{
    if(operation) return;
    clearUrl();prepare.hidden=true;retry.hidden=true;progress.hidden=true;version.textContent="—";size.textContent="—";manifest=null;
    if(location.origin!==ORIGIN || !globalThis.crypto?.subtle) {
      status.textContent="Для загрузки используй официальный HTTPS-сайт игры.";return;
    }
    operation=new AbortController();status.textContent="Проверяем доступность последней версии…";
    try {
      manifest=await fetchManifest(globalThis.fetch,operation.signal,line);
      version.textContent=manifest.version_name;
      size.textContent=(manifest.size/1048576).toFixed(1)+" МБ";
      status.textContent="Версия доступна. При загрузке учитывай расход мобильного трафика.";
      prepare.hidden=false;
    } catch { showError();retry.hidden=false; }
    finally { operation=null; }
  };
  prepare.addEventListener("click",async()=>{
    if(!manifest || operation) return;
    clearUrl();retry.hidden=true;prepare.hidden=true;cancel.hidden=false;progress.hidden=false;
    progress.max=manifest.size;progress.value=0;
    operation=new AbortController();
    try {
      const apk=await downloadApk(manifest,{line,signal:operation.signal,onProgress:(done,total)=>{
        progress.value=done;
        status.textContent=done===total?"Проверяем SHA-256 всего файла…":"Загрузка: "+Math.floor(done*100/total)+"%";
      }});
      url=URL.createObjectURL(new Blob([apk],{type:"application/vnd.android.package-archive"}));
      download.href=url;download.download="SealOfDepths-"+manifest.version_name+"-"+(line==="legacy"?"preview10":"preview20")+".apk";download.hidden=false;
      status.textContent="Контрольная сумма совпала. Сохрани файл и подтверди установку в Android.";
    } catch {
      if(operation.signal.aborted) status.textContent="Загрузка отменена. Прежняя игра не изменена.";
      else showError();
      prepare.hidden=false;
    } finally {cancel.hidden=true;progress.hidden=true;operation=null;}
  });
  cancel.addEventListener("click",()=>operation?.abort());
  retry.addEventListener("click",refresh);
  window.addEventListener("pagehide",e=>{if(!e.persisted){operation?.abort();clearUrl();}});
  refresh();
}
if (typeof document!=="undefined") {
  if(document.readyState==="loading")document.addEventListener("DOMContentLoaded",launchPage,{once:true});
  else launchPage();
}
