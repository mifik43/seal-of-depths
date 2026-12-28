"""Pack CC0 Poly Haven photos from official API source files as mobile PBR maps.
Usage: python prepare_real_materials.py <folder containing source subfolders>.
Verify original map hashes against the official API before running.
"""
from pathlib import Path
from PIL import Image,ImageOps
import sys
src=Path(sys.argv[1]);out=Path(__file__).resolve().parents[1]/'assets/real'
out.mkdir(parents=True,exist_ok=True)
sets={'medieval_blocks_02':'wall','worn_mossy_plasterwall':'plaster','roof_slates_03':'slate','clay_roof_tiles_03':'tile','forest_floor':'forest','muddy_tracks':'trail','bark_brown_01':'bark','mossy_cobblestone':'cobble','medieval_wood':'oak'}
for name,key in sets.items():
 for file,lim in [('diff',768),('normal',768),('arm',512)]:
  im=Image.open(src/name/(file+'.jpg')).convert('RGB')
  im.thumbnail((lim,lim),Image.Resampling.LANCZOS)
  im.save(out/(f'{key}_{file}.webp'),format='WEBP',quality=90 if file!='arm' else 88,method=6)
 print(name,key)
