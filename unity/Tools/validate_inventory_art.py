"""Validate complete generated inventory art against the authoritative catalog."""
from pathlib import Path
from PIL import Image
import re,hashlib,math,itertools
root=Path(__file__).resolve().parents[2];runtime=root/'unity/Assets/Scripts/Runtime'
s=(runtime/'RealmEconomy.cs').read_text();cat=s[s.index('private static IReadOnlyDictionary<string,RealmMarketItem> BuildCatalog'):s.index('private static IReadOnlyList<RealmMarketRecipe> BuildRecipes')];ids=set(re.findall(r'I\("([a-z_]+)"',cat));a=(runtime/'RealmInventoryArt.cs').read_text();pairs={}
for cases,ret in re.findall(r'((?:case "[a-z_]+":\s*)+)return ("[a-z_]+"|id);',a):
 for id in re.findall(r'case "([a-z_]+)"',cases):pairs[id]=id if ret=='id' else ret[1:-1]
assert ids==set(pairs),(ids-set(pairs),set(pairs)-ids)
hashes=set()
for key in ids:
 p=root/'unity/Assets/Resources/Textures'/f'ui_item_{pairs[key]}.png'
 with Image.open(p) as src:
  assert 64<=src.width<=128 and 64<=src.height<=128,key;im=src.convert('RGBA');lo,hi=im.getchannel('A').getextrema();assert lo<255 and hi>0,key;hashes.add(hashlib.sha256(im.tobytes()).hexdigest());assert p.with_suffix('.png.meta').exists(),key
assert len(hashes)==len(ids),'Duplicate catalog item art'
print(f'{len(ids)}/{len(ids)} catalog icons, all distinct, alpha and mobile budget verified')

# At actual equipped-slot and mobile inventory sizes, the previous ordinary
# and shipwright planks had exactly the same alpha silhouette (IoU 1).
# Keep all four original sources intact, safely framed and recognizably
# distinct, not merely recolored copies. Pure Pillow, no new CI dependency.
wood_keys=('wood','plank','ship_plank','ship_hull')
wood={godot_id:Image.open(root/'unity/Assets/Resources/Textures'/f'ui_item_{godot_id}.png').convert('RGBA') for godot_id in wood_keys}
for key,im in wood.items():
 source=Image.open(root/'unity/Tools/art/wood_icons'/f'{key}.png').convert('RGBA')
 assert im.size==source.size==(128,128) and im.tobytes()==source.tobytes(),key
 x0,y0,x1,y1=im.getchannel('A').getbbox()
 assert min(x0,y0,128-x1,128-y1)>=3,(key,'clipped art')
for size in (44,64):
 pixels={k:list(im.resize((size,size),Image.Resampling.LANCZOS).getdata()) for k,im in wood.items()}
 for k,px in pixels.items():
  area=sum(p[3]>76 for p in px)/(size*size)
  assert .16<=area<=.40,(k,size,'mobile silhouette occupancy',area)
 for a,b in itertools.combinations(wood_keys,2):
  pa,pb=pixels[a],pixels[b];union=[(x,y) for x,y in zip(pa,pb) if x[3]>76 or y[3]>76]
  iou=sum(x[3]>76 and y[3]>76 for x,y in union)/len(union)
  rmse=math.sqrt(sum((x[c]*x[3]-y[c]*y[3])**2 for x,y in union for c in range(3))/(3*len(union)))/65025
  # At least 12% silhouette difference and an obvious luminance/color
  # difference; threshold is below the authored scene's measured separation.
  assert iou<.88 and rmse>.14,(a,b,size,iou,rmse)
  print(f'{size}px {a}/{b}: silhouette IoU {iou:.3f}, color RMSE {rmse:.3f}')
