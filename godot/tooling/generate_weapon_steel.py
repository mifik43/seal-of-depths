"""Generate original directional forged-steel PBR maps (no external assets)."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(__file__).resolve().parents[1]/"assets"
rng=np.random.default_rng(20261228)
W,H=256,1024
# Longitudinal polishing marks and subtle nonperiodic heat/forge mottling.
fine=rng.normal(0,1,(H,W))
streak=rng.normal(0,1,(1,W))
cloud=Image.fromarray(np.uint8(rng.uniform(0,255,(25,9)))).resize((W,H),Image.Resampling.BICUBIC)
cloud=np.asarray(cloud,dtype=float)/255-.5
streak2=np.asarray(Image.fromarray(np.uint8(rng.uniform(0,255,(24,W)))).resize((W,H),Image.Resampling.BILINEAR),dtype=float)/255-.5
scratch=Image.new("L",(W,H),0);draw=ImageDraw.Draw(scratch)
for _ in range(75):
    x=int(rng.integers(0,W));y=int(rng.integers(-80,H))
    length=int(rng.integers(10,190));dx=int(rng.integers(-2,3))
    draw.line((x,y,x+dx,y+length),fill=int(rng.integers(12,65)),width=1)
scratch=np.asarray(scratch.filter(ImageFilter.GaussianBlur(.35)),dtype=float)/255
base=np.clip(147+cloud*27+streak*2.7+streak2*12+fine*1.4-scratch*22,104,181)
rgb=np.stack([base*.99,base,base*1.025],axis=-1).clip(0,255).astype('uint8')
Image.fromarray(rgb).save(out/'weapon-steel-albedo.webp',quality=92,method=6)
height=cloud*.17+streak*.006+streak2*.06+fine*.001-scratch*.06
dy,dx=np.gradient(height)
nx=-dx*1.3;ny=dy*1.3;nz=np.ones_like(nx)
norm=np.stack([nx,ny,nz],axis=-1);norm/=np.linalg.norm(norm,axis=-1,keepdims=True)
Image.fromarray(np.uint8(np.clip((norm*.5+.5)*255,0,255))).save(out/'weapon-steel-normal.webp',quality=96,method=6)
rough=np.clip(112+cloud*31+streak*2+streak2*12+scratch*35,87,150).astype('uint8')
Image.fromarray(rough).save(out/'weapon-steel-roughness.webp',quality=92,method=6)
