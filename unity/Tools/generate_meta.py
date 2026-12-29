"""Generate deterministic Unity metadata for files used by this draft."""
from pathlib import Path
import hashlib
root=Path(__file__).resolve().parents[1]
def guid(p):
    return hashlib.sha256(("seal-unity-vertical-v1:"+p.relative_to(root).as_posix()).encode()).hexdigest()[:32]
for p in sorted((root/"Assets").rglob("*")):
    if p.name.endswith(".meta") or any(a.suffix==".androidlib" for a in p.parents):continue
    dest=Path(str(p)+".meta")
    if dest.exists():continue
    header=f"fileFormatVersion: 2\nguid: {guid(p)}\n"
    if p.is_dir():
        header+="folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    elif p.suffix==".cs":
        header+="MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    dest.write_text(header)
