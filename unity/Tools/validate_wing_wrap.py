"""Verify packed torso-embrace wing stage bytes against the exact authored roster."""
import hashlib,json,math,re,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
resource=ROOT/'Assets/Resources/AuthoredHumans'
manifest=json.loads((ROOT/'SourceAssets/AuthoredHumans/wing-wrap-manifest.json').read_text())
roster=(ROOT/'Assets/Scripts/Runtime/RealmSkyNpcRoster.cs').read_text()
ids=re.findall(r'new Entry\(RealmAuthoredHuman.Variant.\w+,"([^\"]+)"',roster)
expected=ids+[f'wing_generic_{s}_{a}_{p}' for s in range(4) for a in range(2) for p in range(2)]
assert len(ids)==22 and len(set(ids))==22
assert [e['id'] for e in manifest['entries']]==expected
assert {p.name for p in resource.glob('*_wingwrap.bytes')}=={i+'_wingwrap.bytes' for i in expected}
checks=0
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
for row in manifest['entries']:
    i=row['id'];f=resource/(i+'_wingwrap.bytes');data=f.read_bytes()
    stages=4 if i in ids else 5;magic=b'WWP1' if i in ids else b'WWP2'
    assert len(data)==row['bytes']==22+4340*stages*12 and sha(f)==row['sha256'] and data[:6]==magic+bytes([8,stages]) and stages==row['stages']
    if i in ids:assert sha(resource/(i+'_lod0.bytes'))==row['body_lod0_sha256']
    off=6
    for n in manifest['vertex_counts']:
        assert struct.unpack_from('<H',data,off)[0]==n;off+=2
        for stage in range(stages):
            v=struct.unpack_from(f'<{3*n}f',data,off);off+=12*n
            assert all(math.isfinite(x) and abs(x)<3 for x in v)
            checks+=n
    assert off==len(data)
print(f'WWP1/WWP2: 22 distinct residents and 16 player/legacy style fits; {checks} finite stage vertices verified.')
