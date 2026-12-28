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
        if p.name not in ("index.wasm","index.html") and p.is_file():shutil.copy2(p,dest/p.name)
    for p in source.iterdir():shutil.copy2(p,dest/p.name)
    compressed=gzip.compress(wasm,compresslevel=9,mtime=0)
    if len(compressed)>24*1024*1024:raise ValueError("Packed runtime exceeds static asset size")
    (dest/"index.wasm.gz.bin").write_bytes(compressed)
    (dest/"game-config.js").write_text("window.SEAL_WASM_BYTES="+str(len(wasm))+";\nwindow.SEAL_GODOT_CONFIG="+json.dumps(config,separators=(",",":"))+";\n")
    assert gzip.decompress((dest/"index.wasm.gz.bin").read_bytes())==wasm
    print("Web export:",len(wasm),"bytes WASM; compressed",len(compressed),"bytes; SHA256",hashlib.sha256(wasm).hexdigest())
if __name__=="__main__":
    main(*sys.argv[1:])
