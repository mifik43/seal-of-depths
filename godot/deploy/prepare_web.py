#!/usr/bin/env python3
"""Package a native single-threaded Godot export for static HTTPS hosting."""
from pathlib import Path
import gzip, json, re, shutil, sys, hashlib
def main(raw,dest):
    raw=Path(raw);dest=Path(dest)
    source=Path(__file__).with_name("browser")
    if dest.exists() and any(dest.iterdir()):
        raise SystemExit("Destination must be empty")
    dest.mkdir(parents=True,exist_ok=True)
    config=json.loads(re.search(r"const GODOT_CONFIG = (\{[^\n]+\});",(raw/"index.html").read_text()).group(1))
    wasm=(raw/"index.wasm").read_bytes()
    if wasm[:4]!=b"\x00asm":raise ValueError("Invalid WASM export")
    config["ensureCrossOriginIsolationHeaders"]=False
    config["canvasResizePolicy"]=2
    for p in raw.iterdir():
        if p.name not in ("index.wasm","index.html","index.pck") and p.is_file():shutil.copy2(p,dest/p.name)
    for p in source.iterdir():shutil.copy2(p,dest/p.name)
    compressed=gzip.compress(wasm,compresslevel=9,mtime=0)
    if len(compressed)>24*1024*1024:raise ValueError("Packed runtime exceeds static asset size")
    (dest/"index.wasm.gz.bin").write_bytes(compressed)
    pck=(raw/"index.pck").read_bytes()
    if pck[:4]!=b"GDPC":raise ValueError("Invalid PCK export")
    packed_pck=gzip.compress(pck,compresslevel=6,mtime=0)
    # Static hosts cap individual files. Stream each verified compressed
    # chunk and inflate the single logical PCK in the browser.
    parts=[]
    size=8*1024*1024
    for i,offset in enumerate(range(0,len(packed_pck),size),1):
        content=packed_pck[offset:offset+size]
        name=f"index.pck.part-{i:02d}.bin"
        (dest/name).write_bytes(content)
        parts.append({"path":name,"size":len(content),"sha256":hashlib.sha256(content).hexdigest()})
    assert gzip.decompress(b"".join((dest/p["path"]).read_bytes() for p in parts))==pck
    (dest/"game-config.js").write_text("window.SEAL_WASM_BYTES="+str(len(wasm))+";\nwindow.SEAL_PCK_BYTES="+str(len(pck))+";\nwindow.SEAL_PCK_SHA256="+json.dumps(hashlib.sha256(pck).hexdigest())+";\nwindow.SEAL_PCK_PARTS="+json.dumps(parts,separators=(",",":"))+";\nwindow.SEAL_GODOT_CONFIG="+json.dumps(config,separators=(",",":"))+";\n")
    print("PCK:",len(pck),"bytes; compressed",len(packed_pck),"bytes in",len(parts),"chunks")
    assert gzip.decompress((dest/"index.wasm.gz.bin").read_bytes())==wasm
    print("Web export:",len(wasm),"bytes WASM; compressed",len(compressed),"bytes; SHA256",hashlib.sha256(wasm).hexdigest())
if __name__=="__main__":
    main(*sys.argv[1:])
