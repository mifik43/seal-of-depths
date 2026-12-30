"""Original radial iris pigment, in the shared convex eye's AO-free UV space.
The dark limbal rim and collarette are anatomical pigment, not painted glints.
No external artwork, alpha layer, or additional renderer is required.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image

SIZE=256

def generate(out):
    y,x=(np.mgrid[0:SIZE,0:SIZE]+.5-SIZE*.5)/(SIZE*.5)
    r=np.sqrt(x*x+y*y);a=np.arctan2(y,x)
    rng=np.random.default_rng(44017)
    fibers=np.zeros_like(r)
    # Periodic angular stromal fibres subtly twist out from the collarette.
    for i in range(72):
        theta=2*math.pi*(i+rng.uniform(-.27,.27))/72
        twist=rng.uniform(-.065,.065)*np.sin(r*math.pi*(1+rng.uniform(0,1.3)))
        d=(a-theta-twist+math.pi)%(2*math.pi)-math.pi
        fibers+=rng.uniform(-20,25)*np.exp(-(d/rng.uniform(.012,.038))**2)
    inner=np.exp(-((r-.485)/.075)**2)
    outer=np.clip((1-r)/.17,0,1)**.70
    annulus=np.clip(205-33*inner+5*np.sin(r*35+1.4*np.sin(9*a))+fibers,125,240)
    base=np.clip(70+(annulus-70)*outer,50,245)
    base=np.where(r<.447,30,base)
    rgb=np.rint(np.stack((base,np.clip(base-3,0,255),np.clip(base-6,0,255)),axis=-1)).astype(np.uint8)
    Image.fromarray(rgb).save(Path(out)/"portrait_iris_albedo.png",optimize=True)
