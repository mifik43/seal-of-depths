"""Generate original tileable linen textile maps; no external image sources."""
from pathlib import Path
import numpy as np
from PIL import Image
out=Path(__file__).resolve().parents[1]/'assets'
rng=np.random.default_rng(9983)
n=512
y,x=np.indices((n,n),dtype=np.float32)
period=8
# Alternating warp and weft threads, shallow fiber twist and slubs.
warp=np.cos(2*np.pi*x/period)
weft=np.cos(2*np.pi*y/period)
over=np.cos(np.pi*(np.floor(x/period)+np.floor(y/period)))
thread=((warp+1)*.5)*(over+1)*.5+((weft+1)*.5)*(1-over)*.5
grain=rng.normal(0,.028,(n,n))
slub=.025*np.sin(2*np.pi*x/64 + np.sin(y*.08))+.024*np.sin(2*np.pi*y/128)
height=(.045*thread+.006*grain+slub*.16).astype(np.float32)
base=np.clip(.68+.12*thread+grain+slub,.46,.91)
alb=np.stack([base,base*.994,base*.978],axis=2)
Image.fromarray(np.uint8(alb*255),'RGB').save(out/'material-cloth-v1.webp',quality=91)
dx=np.roll(height,-1,axis=1)-np.roll(height,1,axis=1)
dy=np.roll(height,-1,axis=0)-np.roll(height,1,axis=0)
norm=np.stack([-dx*5,dy*5,np.ones_like(dx)],axis=-1)
norm/=np.linalg.norm(norm,axis=-1,keepdims=True)
Image.fromarray(np.uint8((norm*.5+.5)*255),'RGB').save(out/'normal-cloth-v1.webp',quality=96)
rough=np.clip(.89+.04*thread+grain*.25,.83,.98)
Image.fromarray(np.uint8(rough*255),'L').save(out/'roughness-cloth.webp',quality=95)
