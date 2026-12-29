"""Validate complete generated inventory art against the authoritative catalog."""
from pathlib import Path
from PIL import Image
import re,hashlib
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
