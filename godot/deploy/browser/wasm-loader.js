/* Adapt only the release's own runtime and game-pack requests. Static
   chunks remain same origin; the pack is streamed, length/hash checked
   per compressed chunk, decompressed to the logical PCK response. */
(() => {
  const ordinaryFetch = window.fetch.bind(window);
  const target = new URL("index.wasm", document.baseURI);
  const packed = new URL("index.wasm.gz.bin", document.baseURI);
  const packTarget = new URL("index.pck", document.baseURI);
  const fetchPack = async (signal) => {
    const parts = window.SEAL_PCK_PARTS;
    if (!Array.isArray(parts) || !parts.length || parts.length > 32 ||
        !Number.isSafeInteger(window.SEAL_PCK_BYTES) || window.SEAL_PCK_BYTES <= 0 ||
        window.SEAL_PCK_BYTES > 256*1024*1024) throw new Error("Некорректный манифест игрового мира.");
    let i=0;
    const stream = new ReadableStream({
      async pull(controller) {
        try {
          if (i===parts.length) { controller.close(); return; }
          const part=parts[i++];
          if (part.path !== "index.pck.part-"+String(i).padStart(2,"0")+".bin" ||
              !Number.isSafeInteger(part.size) || part.size<=0 || part.size>8*1024*1024 ||
              !/^[a-f0-9]{64}$/.test(part.sha256)) throw new Error("Некорректная часть мира.");
          const res=await ordinaryFetch(new URL(part.path,document.baseURI),{credentials:"same-origin",redirect:"error",signal});
          if(!res.ok)throw new Error("Загрузка мира: HTTP "+res.status);
          const reader=res.body.getReader();
          const bytes=new Uint8Array(part.size);
          let offset=0;
          try {
            for (;;) {
              const {done,value}=await reader.read();
              if(done)break;
              if(offset+value.length>bytes.length)throw new Error("Превышен размер части мира.");
              bytes.set(value,offset); offset+=value.length;
            }
          } finally { await reader.cancel().catch(()=>{}); }
          if(offset!==bytes.length)throw new Error("Неполная часть мира.");
          const hash=new Uint8Array(await crypto.subtle.digest("SHA-256",bytes));
          const hex=Array.from(hash,v=>v.toString(16).padStart(2,"0")).join("");
          if(hex!==part.sha256)throw new Error("Контрольная сумма части мира не совпала.");
          controller.enqueue(bytes);
        } catch(e) {controller.error(e);}
      }
    });
    return new Response(stream.pipeThrough(new DecompressionStream("gzip")),{status:200,headers:{"Content-Type":"application/octet-stream","Content-Length":String(window.SEAL_PCK_BYTES),"Cache-Control":"no-store"}});
  };
  window.fetch = async (input, init) => {
    const url = new URL(input instanceof Request ? input.url : String(input), document.baseURI);
    const method = (init?.method || (input instanceof Request ? input.method : "GET")).toUpperCase();
    const signal=init?.signal || (input instanceof Request ? input.signal : undefined);
    if(url.origin===packTarget.origin && url.pathname===packTarget.pathname && method==="GET" && window.SEAL_PCK_PARTS) return fetchPack(signal);
    if (url.origin !== target.origin || url.pathname !== target.pathname || method !== "GET") return ordinaryFetch(input, init);
    const res = await ordinaryFetch(packed, {credentials:"same-origin", redirect:"error", signal});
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
