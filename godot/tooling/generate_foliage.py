"""Deterministic original procedural botanical textures for Seal of Depths.
No reference imagery; polygon silhouettes, vein/stem geometry and seeded noise.
"""
from pathlib import Path
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT=Path(__file__).resolve().parents[1]/"assets"
SIZE=512
rng=random.Random(826431)
np_rng=np.random.default_rng(826431)

def broad_leaf(canvas, base, angle, length, width, tint):
    # A softly serrated elliptical lance, shaded across the raised midrib.
    d=np.array([math.cos(angle),math.sin(angle)]);side=np.array([-d[1],d[0]])
    base=np.array(base,dtype=float)
    points=[]
    for sign,ts in ((-1,np.linspace(0,1,31)),(1,np.linspace(1,0,31))):
        for t in ts:
            w=math.sin(math.pi*t)**.73*width*(.96+.06*math.sin(math.pi*t*36))
            p=base+d*length*t+side*sign*w
            points.append(tuple(p))
    mask=Image.new("L",(SIZE,SIZE),0)
    ImageDraw.Draw(mask).polygon(points,fill=255)
    bbox=mask.getbbox()
    if not bbox:return
    x0,y0,x1,y1=bbox
    yy,xx=np.mgrid[y0:y1,x0:x1]
    t=((xx-base[0])*d[0]+(yy-base[1])*d[1])/length
    lateral=((xx-base[0])*side[0]+(yy-base[1])*side[1])/max(width,1)
    # Restrained pigment variation, central vein and grazing highlight.
    fine=np_rng.normal(0,2,(y1-y0,x1-x0))
    light=1+.17*np.exp(-abs(lateral)*2)-.07*np.abs(lateral)+.06*np.sin(t*23+lateral*6)+fine/90
    arr=np.zeros((y1-y0,x1-x0,4),dtype=np.uint8)
    for k,c in enumerate(tint):arr[:,:,k]=np.clip(c*light,0,255)
    arr[:,:,3]=np.asarray(mask.crop(bbox))
    layer=Image.new("RGBA",(SIZE,SIZE));layer.paste(Image.fromarray(arr,"RGBA"),(x0,y0))
    lines=Image.new("RGBA",(SIZE,SIZE));ld=ImageDraw.Draw(lines)
    vein_color=tuple(min(255,int(c*1.36)) for c in tint)+(160,)
    mid=base+d*length*.93
    ld.line([tuple(base),tuple(mid)],fill=vein_color,width=2)
    for t0 in [.2,.34,.48,.62,.75]:
        p=base+d*length*t0
        for sign in [-1,1]:
            end=base+d*length*(t0+.13)+side*sign*width*math.sin(math.pi*(t0+.13))*.78
            ld.line([tuple(p),tuple((p+end)*.5),tuple(end)],fill=vein_color[:-1]+(95,),width=1)
    # Clip veins to the leaf polygon.
    alpha=np.minimum(np.asarray(lines.getchannel("A")),np.asarray(mask))
    lines.putalpha(Image.fromarray(alpha,"L"));layer.alpha_composite(lines)
    canvas.alpha_composite(layer)

def broad_sprig():
    im=Image.new("RGBA",(SIZE,SIZE))
    draw=ImageDraw.Draw(im)
    stem=[(248,484),(252,398),(236,303),(262,206),(249,113),(255,21)]
    draw.line(stem,fill=(98,89,47,255),width=8,joint="curve")
    draw.line([(x-2,y) for x,y in stem],fill=(144,133,66,255),width=2,joint="curve")
    for row,y in enumerate([371,301,226,147,84]):
        for sign in [-1,1]:
            x=248+(12 if row%2 else -8)
            angle=(-.54 if sign==1 else -math.pi+.52)+rng.uniform(-.26,.23)
            if row>=3:angle+=(-.28 if sign==1 else .27)
            l=[146,190,181,143,108][row]*rng.uniform(.86,1.08)
            width=l*rng.uniform(.25,.33)
            tint=(rng.randint(47,69),rng.randint(80,113),rng.randint(32,51))
            # short stalk at branch direction attaches each blade
            attach=(x+sign*13,y-8)
            ImageDraw.Draw(im).line([(x,y),attach],fill=(100,106,52,255),width=4)
            broad_leaf(im,attach,angle,l,width,tint)
    broad_leaf(im,(255,115),-math.pi/2,104,35,(65,106,34))
    return im

def pine_sprig():
    im=Image.new("RGBA",(SIZE,SIZE));d=ImageDraw.Draw(im)
    origin=np.array([253.,486.]);end=np.array([254.,24.])
    d.line([tuple(origin),tuple(end)],fill=(102,75,47,255),width=9)
    for i in range(11):
        t=.11+.078*i
        p=origin+(end-origin)*t
        for sign in [-1,1]:
            length=(172-108*t)*rng.uniform(.83,1.10)
            target=p+np.array([sign*length,-length*.54])
            d.line([tuple(p),tuple(target)],fill=(108,87,53,255),width=4)
            axis=(target-p)/np.linalg.norm(target-p)
            side=np.array([-axis[1],axis[0]])
            for j in range(15):
                f=.08+j/15*.91;point=p+(target-p)*f
                for flip in [-1,1]:
                    # Needle bundles curve toward the tip; very narrow blades
                    # gain the authentic serrated edge at silhouette distance.
                    l=(48-19*f)*rng.uniform(.75,1.3)
                    dir=(axis*.45+side*flip*.88)
                    q=point+dir*l
                    mid=point+dir*l*.75+axis*4
                    w=rng.uniform(1.0,2.1)
                    perp=np.array([-dir[1],dir[0]])
                    tint=(rng.randint(33,63),rng.randint(70,105),rng.randint(42,65),255)
                    d.polygon([tuple(point),tuple(mid+perp*w),tuple(q),tuple(mid-perp*w)],fill=tint)
                    d.line([tuple(point),tuple(mid)],fill=(min(255,tint[0]+12),min(255,tint[1]+17),min(255,tint[2]+10),180),width=1)
    return im

for name, img in [("foliage-broadleaf.webp",broad_sprig()),("foliage-pine.webp",pine_sprig())]:
    img.save(ROOT/name,"WEBP",lossless=True,method=6)
    print(name,img.getbbox())

