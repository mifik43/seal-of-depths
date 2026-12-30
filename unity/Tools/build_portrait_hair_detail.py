"""Original compact pigment map in sculpted hair-direction UV space.
No external assets, no alpha cards and no repeating broad white stripes.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image

SIZE=512

def generate(out):
    # All directions are periodic across U (scalp seam at the back), with
    # small independent curved strands of restrained width/contrast. V runs
    # from the real hairline to the crown of the native FBX.
    y,x=np.mgrid[0:SIZE,0:SIZE]/SIZE
    rng=np.random.default_rng(43019)
    detail=np.zeros_like(x)
    for i in range(82):
        center=(i+rng.uniform(-.38,.38))/82
        phase=rng.uniform(0,2*math.pi)
        bend=rng.uniform(.0009,.006)*np.sin(y*math.pi*(1+rng.uniform(.0,1.3))+phase)
        d=(x-center-bend+.5)%1-.5
        width=rng.uniform(.00065,.0025)
        taper=.63+.37*np.sin(math.pi*y+phase*.18)**2
        detail+=rng.uniform(-20,17)*np.exp(-(d/width)**2)*taper
    broad=.8*np.sin(2*math.pi*(8*x+.12*np.sin(math.pi*y)))+.4*np.cos(2*math.pi*13*x)
    # Soft mid-length sheen rather than tall perfectly straight lines.
    sheen=10*np.exp(-((y-.53)/.22)**2)
    base=np.clip(226+detail+broad*4+sheen,185,253)
    rgb=np.rint(np.stack((base,base-1,base-2),axis=-1)).astype(np.uint8)
    Image.fromarray(rgb).save(Path(out)/"portrait_hair_detail_albedo.png",optimize=True)
