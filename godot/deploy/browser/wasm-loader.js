/* Only the release's own WASM fetch is adapted. The compressed asset fits
   static hosts with single-file size limits. No third-party CDN or service worker. */
(() => {
  const ordinaryFetch = window.fetch.bind(window);
  const target = new URL("index.wasm", document.baseURI);
  const packed = new URL("index.wasm.gz.bin", document.baseURI);
  window.fetch = async (input, init) => {
    const url = new URL(input instanceof Request ? input.url : String(input), document.baseURI);
    const method = (init?.method || (input instanceof Request ? input.method : "GET")).toUpperCase();
    if (url.origin !== target.origin || url.pathname !== target.pathname || method !== "GET") return ordinaryFetch(input, init);
    const res = await ordinaryFetch(packed, {credentials:"same-origin", signal:init?.signal || (input instanceof Request ? input.signal : undefined)});
    if (!res.ok) throw new Error("Не удалось скачать движок: HTTP "+res.status);
    const bytes = new Uint8Array(await res.arrayBuffer());
    let body;
    if (bytes[0]===0 && bytes[1]===97 && bytes[2]===115 && bytes[3]===109) body=bytes;
    else if (bytes[0]===31 && bytes[1]===139 && typeof DecompressionStream==="function"){
      body=new Blob([bytes]).stream().pipeThrough(new DecompressionStream("gzip"));
    } else throw new Error("Браузер не поддерживает распаковку движка. Обновите Chrome, Firefox или Safari.");
    return new Response(body,{status:200,headers:{"Content-Type":"application/wasm","Content-Length":String(window.SEAL_WASM_BYTES),"Cache-Control":"no-store"}});
  };
})();
