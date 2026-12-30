"""Original Earth residence surface treatment after the visual reference.

This produces compact, repeating painterly maps, not painted-on doors or
windows. All source grain is from the project's authorized CC0 plaster;
new weathering values are deterministic periodic functions. Existing terrain
and architecture maps are never rewritten by this module.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageFilter

SIZE=512
NAMES=("earth_home_lime_albedo", "earth_home_copper_albedo", "earth_home_copper_metal")

def generate(source, out):
    out=Path(out)
    original=Image.open(source).convert("L").resize((SIZE,SIZE),Image.Resampling.LANCZOS)
    grain=(np.asarray(original,dtype=np.float64)-127.)/127.
    broad=(np.asarray(original.filter(ImageFilter.GaussianBlur(14)),dtype=np.float64)-127.)/127.
    # Preserve the old detailed surface grain at restrained contrast. A
    # light neutral lime base allows a single texture to carry the distinct
    # sage/rose paint and warm ivory trim pigments, without a dark photo wash.
    lime=222+grain*43+broad*9
    # Periodic fields give the folded copper a subtle streak of oxidation and
    # cloudy changes in value, without reusing the old repeated slate shingles.
    y,x=np.mgrid[0:SIZE,0:SIZE]*2*math.pi/SIZE
    # The first coarse sinusoidal pattern looked like fabric wrinkles in an
    # actual rendered FBX. Restrict periodic variation to subtle streaks;
    # irregular mineral weathering comes primarily from the real grain.
    streak=.055*np.sin(3*x+2*y)+.035*np.cos(7*x-3*y)+.025*np.sin(13*x-2*y)
    patina=grain*.56+broad*.60+streak
    oxide=np.clip(.5+patina*.86,0,1)
    copper=216+grain*29+broad*19+streak*12
    smoothness=128-oxide*43+grain*10
    metallic=147-oxide*41+grain*8
    def as_image(channels):
        data=np.rint(np.clip(np.stack(channels,axis=-1),0,255)).astype(np.uint8)
        return Image.fromarray(data)
    as_image((lime+4,lime+2,lime-3)).save(out/(NAMES[0]+".png"),optimize=True)
    as_image((copper+5-oxide*9,copper+1+oxide*4,copper-4+oxide*6)).save(out/(NAMES[1]+".png"),optimize=True)
    as_image((metallic,metallic,metallic,smoothness)).save(out/(NAMES[2]+".png"),optimize=True)
