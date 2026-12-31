"""Exact original Earth paving maps; no external asset or runtime generation."""
from pathlib import Path
import hashlib,shutil
from PIL import Image,ImageChops,ImageOps
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'SourceAssets/EarthPaving'
OUT=ROOT/'Assets/Resources/Textures'
HASHES={
 'cobble_albedo.png':'458f890d1101e6df152ab5f6cf4646411bef6089a81116c7d2d1a21306baf007',
 'cobble_normal.png':'c06319a200c04e8862e09e7b73acb80b8ca1d2753bfba456f2d73dad56e760c3',
 'cobble_roughness.png':'d459c72b6b2f75320faba9caa99a1253780be349d4c8b03c7931cb63e602749d'}
def build():
    OUT.mkdir(parents=True,exist_ok=True)
    for n,h in HASHES.items():
        p=SRC/n
        assert hashlib.sha256(p.read_bytes()).hexdigest()==h,n
        with Image.open(p) as im:assert im.size==(1024,1024) and im.mode==('L' if n.endswith('roughness.png') else 'RGB'),n
    for role in ('albedo','normal'):
        p=SRC/f'cobble_{role}.png';q=OUT/f'earth_imperial_paving_{role}.png';shutil.copyfile(p,q);assert p.read_bytes()==q.read_bytes()
    with Image.open(SRC/'cobble_roughness.png') as im:
        rough=im.copy();assert rough.getextrema()==(156,240)
    zero=Image.new('L',rough.size,0);smooth=ImageOps.invert(rough)
    m=Image.merge('RGBA',(zero,zero,zero,smooth));dest=OUT/'earth_imperial_paving_metal.png';m.save(dest)
    with Image.open(dest) as check:
        assert check.mode=='RGBA' and check.size==(1024,1024)
        channels=check.split();assert all(ch.getextrema()==(0,0) for ch in channels[:3])
        assert channels[3].getextrema()==(15,99) and ImageChops.difference(channels[3],smooth).getbbox() is None
    print('EARTH PAVING: 3 exact 1024² original maps, 1048576 texels packed nonmetallic smoothness alpha; native import still required.')
if __name__=='__main__':build()
