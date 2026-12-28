"""Convert exact CC0 MakeHuman system skin maps to head-only textures.
UVs are the existing MakeHuman head OBJ's preserved atlas coordinates.
All pixels not used by head/neck (plus bleed) are replaced with a neutral
value; no full-body maps are distributed with the game.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import sys,zipfile,io,re,hashlib
base=Path(__file__).resolve().parents[1]
out=base/'assets/faces';out.mkdir(exist_ok=True)
uv=[];polygons=[]
for line in (base/'assets/character-head-hm08.obj').read_text().splitlines():
 p=line.split()
 if not p:continue
 if p[0]=='vt':uv.append(tuple(map(float,p[1:3])))
 elif p[0]=='f':polygons.append([int(i.split('/')[1])-1 for i in p[1:]])
size=1024
mask=Image.new('L',(size,size));draw=ImageDraw.Draw(mask)
for poly in polygons:draw.polygon([(round(uv[i][0]*(size-1)),round((1-uv[i][1])*(size-1))) for i in poly],fill=255)
mask=mask.filter(ImageFilter.MaxFilter(13))
assets={'merchant':'young_caucasian_female','matron':'middleage_caucasian_female','guard':'young_caucasian_male','veteran':'middleage_caucasian_male','traveller':'middleage_african_male'}
provenance=['# MakeHuman head-only skin atlas textures','Official [MakeHuman system assets](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip), individual MHMat headers explicitly CC0 (September 2020); [asset license](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.ASSETS.md). Retained only UV regions used by head/upper neck, neutral fill elsewhere; no full-body maps distributed.','']
with zipfile.ZipFile(sys.argv[1]) as z:
 for label,name in assets.items():
  mat=f'skins/{name}/{name}.mhmat';txt=z.read(mat).decode()
  assert 'explicitly released as CC0' in txt
  filename=re.search(r'^diffuseTexture\s+(.+)$',txt,re.M).group(1).strip()
  raw=z.read(f'skins/{name}/{filename}')
  im=Image.open(io.BytesIO(raw)).convert('RGB').resize((size,size),Image.Resampling.LANCZOS)
  im=Image.composite(im,Image.new('RGB',(size,size),(142,111,96)),mask)
  im.save(out/(label+'.webp'),format='WEBP',quality=93,method=6)
  provenance.append(f'- {label}: {name}/{filename}; source SHA256 `{hashlib.sha256(raw).hexdigest()}`.')
(out/'README.md').write_text('\n'.join(provenance)+'\n')
