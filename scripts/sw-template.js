/* Appended to generated public-only shell descriptor by build.mjs.
 * No accounts, sessions, API traffic, query strings, or cross-origin data.
 * Update uses normal service-worker lifecycle: no forced skipWaiting/reload.
 */
const CACHE_PREFIX='seal-depths-public-shell-';
const CACHE_NAME=CACHE_PREFIX+BUILD_VERSION;
const URLS=new Set(PUBLIC_PATHS);
function pathFor(request) {
  if (request.method!=='GET' || request.headers.has('Authorization') || request.headers.has('Range')) return null;
  let url;
  try {url=new URL(request.url);} catch {return null;}
  if (url.origin!==self.location.origin || url.search || url.hash) return null;
  const path=url.pathname==='/'?'/index.html':url.pathname;
  return URLS.has(path)?path:null;
}
function assetRequest(path) {
  return new Request(new URL(path,self.location.origin),{method:'GET',credentials:'omit',cache:'reload',redirect:'error'});
}
function verifiedPublic(response) {
  return response.status===200 && !response.redirected &&
    response.headers.get('X-Seal-Public-Shell')===BUILD_VERSION &&
    (response.type==='basic'||response.type==='default');
}
async function fetchVerified(path) {
  const request=assetRequest(path);
  const response=await fetch(request);
  if (!verifiedPublic(response)) throw new Error('Public shell verification failed: '+path);
  return response;
}
self.addEventListener('install',event=>{
  event.waitUntil((async()=>{
    const cache=await caches.open(CACHE_NAME);
    try {
      // Install atomically; an interrupted or mixed-version fetch cannot yield
      // an active incomplete shell. Sequential writes avoid orphaned writes
      // after failure and keep peak memory small on mobile.
      for (const path of PUBLIC_PATHS) {
        const response=await fetchVerified(path);
        await cache.put(assetRequest(path),response);
      }
    } catch (error) {
      await caches.delete(CACHE_NAME);
      throw error;
    }
  })());
});
self.addEventListener('activate',event=>{
  event.waitUntil((async()=>{
    // Only delete our own obsolete versions. Activation naturally waits until
    // old controlled tabs close, so their original shell remains intact.
    for (const key of await caches.keys()) {
      if (key.startsWith(CACHE_PREFIX) && key!==CACHE_NAME) await caches.delete(key);
    }
    // Do not claim existing uncontrolled tabs: they may have loaded a different
    // version during deployment. A subsequent navigation receives the shell.
  })());
});
self.addEventListener('fetch',event=>{
  const path=pathFor(event.request);
  if (!path) return; // Normal browser network behavior, no fallback/cache.
  event.respondWith((async()=>{
    try {
      const cache=await caches.open(CACHE_NAME);
      const cached=await cache.match(assetRequest(path));
      if (cached && verifiedPublic(cached)) return cached;
      // Cache evicted: recover only bytes from the same public build. Never
      // mix a newly deployed engine with older code still loaded in a tab.
      return await fetchVerified(path);
    } catch {
      return new Response('Копия игры недоступна. Подключитесь к сети, сохраните текущий поход, если он ещё открыт, закройте вкладки игры и откройте её снова.',{
        status:503,
        headers:{'Content-Type':'text/plain; charset=utf-8','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'}
      });
    }
  })());
});
