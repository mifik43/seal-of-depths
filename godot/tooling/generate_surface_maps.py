"""Generate original tileable approximate normals from the project's original
albedo textures. No remote assets. Run with Pillow and NumPy."""
from pathlib import Path
from PIL import Image, ImageFilter
import numpy as np
root=Path(__file__).resolve().parents[1]/"assets"
for name in ("stone","paving","timber","leather","steel"):
    src=root/f"material-{name}-v1.webp"
    gray=Image.open(src).convert("L").resize((256,256)).filter(ImageFilter.GaussianBlur(.9))
    h=np.asarray(gray,dtype=np.float32)/255
    dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))
    dy=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))
    scale={"stone":2.5,"paving":2.2,"timber":1.8,"leather":1.1,"steel":.65}[name]
    n=np.stack((-scale*dx,scale*dy,np.ones_like(h)),axis=2)
    n/=np.sqrt(np.sum(n*n,axis=2,keepdims=True))
    Image.fromarray(np.uint8(np.clip((n*.5+.5)*255,0,255)),"RGB").save(root/f"normal-{name}.webp",lossless=True)
