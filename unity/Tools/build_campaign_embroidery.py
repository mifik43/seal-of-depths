"""Original hand-authored imperial-fantasy wool and gold thread atlas.
Lower UV island: two coat tails (piping and scrollwork); upper island:
plain navy for torso and sleeves. No external artwork or alpha texture.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image,ImageDraw

SIZE=512
SS=2

def generate(out):
    n=SIZE*SS
    y,x=np.mgrid[0:n,0:n]/n
    rng=np.random.default_rng(45031)
    thread=np.sin(x*math.tau*156)+np.sin(y*math.tau*128+.45)
    grain=.6*np.sin(x*math.tau*312+y*math.tau*128)+rng.normal(0,.7,(n,n))
    shading=1.5*np.sin(x*math.tau*6+y*2.7)+1.2*np.sin(y*math.tau*9)
    noise=thread*.65+grain+shading
    base=np.clip(np.stack((29+noise,45+noise,70+noise*1.25),axis=-1),0,255).astype(np.uint8)
    im=Image.fromarray(base);d=ImageDraw.Draw(im)
    bronze=(130,93,43);gold=(193,149,77);highlight=(226,181,103)
    # Coordinates are normalized lower-island U,V like the actual FBX UV.
    def pt(u,v):return (u*n,(1-v)*n)
    def curve(points,col=gold,weight=1.2):
        d.line([pt(u,v) for u,v in points],fill=col,width=max(1,int(weight*SS)),joint='curve')
    def bezier(p0,p1,p2,p3,col=gold,weight=1.2):
        points=[]
        for i in range(35):
            t=i/34;m=1-t;points.append(tuple(m**3*p0[k]+3*m*m*t*p1[k]+3*m*t*t*p2[k]+t**3*p3[k] for k in range(2)))
        curve(points,col,weight);return points
    def leaf(u,v,angle,length=.027,width=.007):
        # A tapered, leaf-like gold-thread stitch, with a darker edge.
        dx=math.cos(angle)*length;dy=math.sin(angle)*length
        across=(-math.sin(angle)*width,math.cos(angle)*width)
        poly=[pt(u,v),pt(u+dx*.42+across[0],v+dy*.42+across[1]),pt(u+dx,v+dy),pt(u+dx*.47-across[0],v+dy*.47-across[1])]
        d.polygon(poly,fill=gold,outline=bronze,width=1)
        curve([(u,v),(u+dx*.73,v+dy*.73)],highlight,.7)
    # Real narrow piping at cut seams and curved hem. Double lines are
    # restrained at mobile viewing distance instead of a broad yellow strip.
    for u in (.062,.938):
        curve([(u,.065),(u,.443)],bronze,2.4);curve([(u+(.004 if u<.5 else -.004),.068),(u+(.004 if u<.5 else -.004),.441)],gold,1.3)
    curve([(.062,.066),(.938,.066)],bronze,3.0);curve([(.067,.071),(.933,.071)],highlight,1.3)
    # Rooted rococo scrollwork: central fleur-like frond splits into curling
    # stems, with staggered leaf stitches and restrained small seed knots.
    for side in (-1,1):
        u=lambda x:.5+side*x
        for k in range(3):
            start=.015+.105*k
            pts=bezier((u(start),.077),(u(start+.010),.121),(u(start+.115),.174-.017*k),(u(start+.19),.124-.008*k),bronze,2.1)
            curve(pts,gold,1.1)
            tip=pts[-1];curl=[]
            for i in range(34):
                t=i/33;rad=.042*(1-t);a=math.pi*(.05+2.10*t);curl.append((tip[0]+side*(.041+math.cos(a+math.pi)*rad),tip[1]+.018+math.sin(a+math.pi)*rad*.56))
            curve(curl,gold,1.0)
            for idx in (8,13,18,23,28):
                at=pts[idx];pair=pts[min(idx+1,len(pts)-1)];ang=math.atan2(pair[1]-at[1],pair[0]-at[0]);leaf(*at,ang+side*.9,.024-.003*k,.006);leaf(*at,ang-side*.96,.020-.002*k,.005)
        for k in range(7):
            center=(u(.045+.055*k),.086+.002*math.sin(k));size=.0045
            d.ellipse([pt(center[0]-size,center[1]+size),pt(center[0]+size,center[1]-size)],fill=gold)
    bezier((.5,.075),(.489,.109),(.511,.157),(.5,.205),gold,1.6)
    for k in range(5):
        h=.102+.017*k;leaf(.5,h,1.0,.030-.003*k,.0055);leaf(.5,h,math.pi-1.0,.030-.003*k,.0055)
    leaf(.5,.19,math.pi/2,.021,.005)
    # Sleeve-only UV island: a quiet symmetrical shoulder embroidery, not a
    # rigid ring around the arm. It deforms with the sleeve itself.
    for side in (-1,1):
        u=lambda x:.745+side*x
        pts=bezier((.745,.865),(u(.021),.896),(u(.063),.885),(u(.086),.853),bronze,1.9)
        curve(pts,gold,1.1)
        for idx in (9,17,25):
            at=pts[idx];pair=pts[min(idx+1,len(pts)-1)];ang=math.atan2(pair[1]-at[1],pair[0]-at[0]);leaf(*at,ang+side*.9,.014,.0038)
    leaf(.745,.865,math.pi/2,.022,.005)
    im.resize((SIZE,SIZE),Image.Resampling.LANCZOS).save(Path(out)/"imperial_campaign_embroidery.png",optimize=True)
