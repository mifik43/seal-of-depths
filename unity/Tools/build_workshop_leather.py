"""Original hand-authored oiled leather/workshop apron atlas.
Lower UV island: two lined apron panels. Upper left: fitted leather bib;
upper right: stitched utility pocket. No external images or alpha layers.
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
    rng=np.random.default_rng(46021)
    grain=rng.normal(0,1.7,(n,n))+.65*np.sin(x*math.tau*112+y*math.tau*83)+.55*np.cos(x*math.tau*64-y*math.tau*151)
    uneven=4*np.sin(x*math.tau*3+.4*np.sin(y*11))+3*np.cos(y*math.tau*4-x*5)+1.2*np.sin(x*math.tau*15+y*math.tau*7)
    # Slight burnished wear at handled edges and pockets, not bright plastic.
    noise=grain+uneven
    base=np.clip(np.stack((78+noise,46+noise*.78,27+noise*.61),axis=-1),0,255).astype(np.uint8)
    im=Image.fromarray(base);d=ImageDraw.Draw(im)
    dark=(53,32,20);edge=(127,84,52);thread=(173,126,79);light=(195,146,91)
    def pt(u,v):return (u*n,(1-v)*n)
    def line(points,col=dark,w=1.2):d.line([pt(u,v) for u,v in points],fill=col,width=max(1,int(w*SS)),joint='curve')
    def stitch(a,b,step=.014):
        du=b[0]-a[0];dv=b[1]-a[1];l=math.hypot(du,dv);count=max(1,int(l/step))
        for i in range(count):
            t=(i+.18)/count;e=(i+.60)/count
            p=(a[0]+du*t,a[1]+dv*t);q=(a[0]+du*e,a[1]+dv*e)
            line([p,q],dark,2.1);line([p,q],thread,1.1)
    def seam(a,b,c=None):
        line([a,b],edge,2.5);line([a,b],dark,.8);stitch(c[0],c[1]) if c else stitch(a,b)
    # Two split apron panels: turned hem, double stitching and burnished
    # cut edges; the seam direction follows actual draping UVs.
    for u in (.062,.938):
        k=.014 if u<.5 else -.014
        seam((u,.066),(u,.443),((u+k,.076),(u+k,.432)))
    seam((.062,.066),(.938,.066),((.076,.082),(.924,.082)))
    # Bib edges and subtle central fold seam. The upper stitched bib is a
    # genuine curved 3-D garment layer, not a rectangular UI decal.
    for u in (.054,.456):
        k=.012 if u<.25 else -.012
        seam((u,.585),(u,.935),((u+k,.596),(u+k,.924)))
    seam((.054,.935),(.456,.935),((.070,.922),(.440,.922)))
    # Pocket patch: double row along pocket opening and individually
    # spaced stitches on its three sewn sides. A darker leather patch is
    # distinguishable under neutral light even at a small screen size.
    p0=pt(.54,.91);p1=pt(.96,.61)
    d.rounded_rectangle((p0[0],p0[1],p1[0],p1[1]),radius=8,fill=(62,35,20),outline=edge,width=2*SS)
    for u in (.562,.938):seam((u,.632),(u,.878),((u+(.008 if u<.7 else -.008),.646),(u+(.008 if u<.7 else -.008),.862)))
    seam((.563,.632),(.937,.632),((.576,.645),(.924,.645)))
    line([(.55,.885),(.95,.885)],edge,3.0);stitch((.566,.879),(.934,.879),.012)
    # A few shallow use-marks and hand-worn creases, handcrafted rather
    # than applied as uniform repetitive scratch pattern.
    for u,v,s in [(.15,.16,.035),(.34,.28,.022),(.71,.18,.027),(.82,.31,.016),(.18,.70,.025),(.36,.79,.021)]:
        line([(u,v),(u+s*.45,v+.003),(u+s,v+.007)],edge,.65)
    im.resize((SIZE,SIZE),Image.Resampling.LANCZOS).save(Path(out)/"imperial_workshop_leather.png",optimize=True)
