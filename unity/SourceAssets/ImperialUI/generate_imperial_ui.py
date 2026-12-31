"""Original, deterministic imperial UI artwork. No imported artwork.
Run with Python, Pillow and numpy; output Resources/ImperialUI PNG files."""
from pathlib import Path
import math
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

AA = 3
GOLD = [(0.00,(251,223,164)),(.16,(233,187,111)),(.37,(153,102,47)),
        (.5,(248,207,132)),(.72,(190,131,62)),(1,(97,57,23))]
LIGHT = [(0,(255,239,190)),(.35,(246,205,126)),(.7,(177,118,48)),(1,(99,63,29))]
OUT = Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]/'Assets/Resources/ImperialUI'
OUT.mkdir(parents=True,exist_ok=True)


class Art:
    def __init__(self,n,seed):
        self.n=n; self.s=n*AA; self.rng=np.random.default_rng(seed)
        self.im=Image.new('RGBA',(self.s,self.s))
    def px(self,x): return round(x*self.s)
    def xy(self,p): return tuple(self.px(v) for v in p)
    def points(self,p): return [self.xy(v) for v in p]
    def mask(self):return Image.new('L',(self.s,self.s))
    def fillmask(self,m,color):
        layer=Image.new('RGBA',self.im.size,color);layer.putalpha(m)
        self.im.alpha_composite(layer)
    def _shade_region(self,m,origin,palette,noise):
        w,h=m.size
        pos=np.arange(origin[1],origin[1]+h)/max(1,self.s-1)
        cs=np.stack([np.interp(pos,[p[0] for p in palette],[p[1][k] for p in palette]) for k in range(3)],axis=1)
        arr=np.broadcast_to(cs[:,None,:],(h,w,3)).copy()
        arr+=self.rng.normal(0,noise,(h,w,1))
        layer=Image.fromarray(np.uint8(np.clip(arr,0,255)),'RGB').convert('RGBA')
        layer.putalpha(m); self.im.alpha_composite(layer,origin)
    def shade(self,m,palette=GOLD,noise=.9):
        bbox=m.getbbox()
        if bbox:self._shade_region(m.crop(bbox),bbox[:2],palette,noise)
    def poly(self,pts):
        m=self.mask();ImageDraw.Draw(m).polygon(self.points(pts),fill=255);return m
    def ellipse(self,b):
        m=self.mask();ImageDraw.Draw(m).ellipse(tuple(self.px(v) for v in b),fill=255);return m
    def round(self,b,r):
        m=self.mask();ImageDraw.Draw(m).rounded_rectangle(tuple(self.px(v) for v in b),radius=self.px(r),fill=255);return m
    def line(self,pts,color=(255,224,153,255),w=.008):
        ImageDraw.Draw(self.im).line(self.points(pts),fill=color,width=max(1,self.px(w)),joint='curve')
    def metal(self,m,depth=.009,light=True):
        # Shared bevel: dark extrusion, warm specular top/left, solid gold.
        bbox=m.getbbox()
        if not bbox:return
        pad=self.px(depth+.014)+4
        x0,y0=max(0,bbox[0]-pad),max(0,bbox[1]-pad)
        x1,y1=min(self.s,bbox[2]+pad),min(self.s,bbox[3]+pad)
        m=m.crop((x0,y0,x1,y1));origin=(x0,y0)
        def fill(mask,color):
            layer=Image.new('RGBA',m.size,color);layer.putalpha(mask);self.im.alpha_composite(layer,origin)
        k=max(3,2*self.px(depth)+1);edge=m.filter(ImageFilter.MaxFilter(k))
        shadow=Image.new('L',m.size);shadow.paste(edge,(self.px(.004),self.px(.009)))
        fill(shadow,(18,12,8));fill(edge,(88,47,19))
        self._shade_region(m,origin,LIGHT if light else GOLD,.9)
        er=m.filter(ImageFilter.MinFilter(max(3,2*self.px(.003)+1)))
        off=Image.new('L',m.size);off.paste(er,(self.px(.004),self.px(.004)))
        a=np.array(m,dtype=np.int16);b=np.array(off,dtype=np.int16)
        rim=Image.fromarray(np.uint8(np.clip((a-b)*.65,0,255)),'L')
        fill(rim,(255,235,174))
    def save(self,name):
        self.im.resize((self.n,self.n),Image.Resampling.LANCZOS).save(OUT/(name+'.png'),optimize=True)


def enamel(a,m,red=False):
    y,x=np.mgrid[0:a.s,0:a.s]/a.s
    noise=a.rng.normal(0,2.0,(a.s,a.s))
    fine=np.sin(x*1090+y*330)*.75 + np.cos(x*450-y*870)*.64
    spec=np.exp(-((y-.13)/.16)**2)*9.0
    vignette=4*(1-((x-.5)**2+(y-.5)**2)*1.5)
    field=noise+fine+spec+vignette
    base=(59,17,25) if red else (7,34,41)
    rgb=np.stack([field*c+b for c,b in zip((.72,.92,1.05),base)],axis=2)
    layer=Image.fromarray(np.uint8(np.clip(rgb,0,255)),'RGB').convert('RGBA')
    layer.putalpha(m);a.im.alpha_composite(layer)


def chamfer(inset,cut):
    a=inset;b=1-inset;c=cut
    return [(a+c,a),(b-c,a),(b,a+c),(b,b-c),(b-c,b),(a+c,b),(a,b-c),(a,a+c)]


def curve(points,n=32):
    p,q,r,s=points
    return [tuple((1-t)**3*p[k]+3*(1-t)**2*t*q[k]+3*(1-t)*t*t*r[k]+t**3*s[k] for k in range(2))
            for t in np.linspace(0,1,n)]


def ornament(a,corner,size=.24):
    sx,sy=corner
    def T(p):
        return ((p[0] if sx==0 else 1-p[0]),(p[1] if sy==0 else 1-p[1]))
    def path(seq,w=.005):
        pts=[T((p[0]*size,p[1]*size)) for p in curve(seq)]
        a.line(pts,(68,35,13,255),w*2); a.line(pts,(219,163,86,255),w)
        a.line(pts[::2],(252,215,140,255),w*.5)
    # Interlacing foliage and a leaf at each end of the curled stem.
    for seq in [((.16,.85),(.08,.27),(.44,.07),(.84,.16)),
                ((.18,.72),(.15,.43),(.36,.44),(.38,.22)),
                ((.23,.52),(.42,.53),(.71,.34),(.68,.19)),
                ((.41,.27),(.51,.43),(.66,.38),(.80,.30))]:
        path(seq)
    for leaf in [(.22,.55,.13,.37),(.39,.30,.31,.16),(.60,.23,.70,.12),(.25,.72,.10,.65),(.62,.42,.80,.36)]:
        x,y,u,v=leaf
        dx,dy=u-x,v-y; ll=math.hypot(dx,dy); nx,ny=-dy/ll*.055,dx/ll*.055
        pts=[T((x*size,y*size)),T(((x+dx*.5+nx)*size,(y+dy*.5+ny)*size)),
             T((u*size,v*size)),T(((x+dx*.5-nx)*size,(y+dy*.5-ny)*size))]
        a.metal(a.poly(pts),.0015)
        a.line([T((x*size,y*size)),T((u*size,v*size))],(108,69,32,255),.0018)
    d=.022
    x=.12*size;y=.12*size
    a.metal(a.poly([T((x-d,y)),T((x,y-d)),T((x+d,y)),T((x,y+d))]),.002)


def plate(name,panel=False,red=False):
    n=512 if panel else 256;a=Art(n,11 if panel else (23 if red else 19))
    cut=.040 if panel else .133
    a.fillmask(a.poly(chamfer(.004,cut)),(15,9,5))
    a.shade(a.poly(chamfer(.012,cut)),GOLD,1.1)
    a.fillmask(a.poly(chamfer(.023,cut-.008)),(69,39,16))
    a.shade(a.poly(chamfer(.030,cut-.012)),LIGHT,1.0)
    a.fillmask(a.poly(chamfer(.039,cut-.013)),(27,16,10))
    enamel(a,a.poly(chamfer(.047,cut-.015)),red)
    a.line(chamfer(.054,cut-.015)+[chamfer(.054,cut-.015)[0]],(122,83,34,255),.0025)
    if panel:
        for c in [(0,0),(1,0),(0,1),(1,1)]: ornament(a,c,.30)
    else:
        for sx,sy in [(0,0),(1,0),(0,1),(1,1)]:
            def T(p):return (p[0] if sx==0 else 1-p[0],p[1] if sy==0 else 1-p[1])
            s=curve([(.055,.175),(.055,.085),(.1,.05),(.175,.055)],18)
            a.line([T(p) for p in s],(255,215,140,255),.006)
            d=a.poly([T(p) for p in [(.076,.124),(.107,.114),(.123,.078),(.145,.120),(.117,.147)]])
            a.metal(d,.002)
    a.save(name)


def icon(name):
    a=Art(192,97+len(name))
    # Each icon is drawn as a distinct composed relief, not a pixel grid.
    def poly(p):a.metal(a.poly(p))
    def ell(b):a.metal(a.ellipse(b))
    def rounded(b,r=.04):a.metal(a.round(b,r))
    def dark(p,w=.015):a.line(p,(92,51,17,255),w)
    def bright(p,w=.008):a.line(p,(255,229,169,255),w)
    if name=='hero':
        # Profile bust with collar and swept hair.
        poly([(.18,.88),(.22,.72),(.42,.60),(.43,.48),(.34,.36),(.38,.23),(.51,.12),(.67,.14),(.76,.25),(.71,.35),(.80,.43),(.72,.49),(.71,.56),(.62,.60),(.65,.70),(.80,.88)])
        dark([(.43,.61),(.53,.69),(.65,.70)],.017);dark([(.59,.31),(.68,.33)],.013)
        for k in range(4):dark(curve([(.38+k*.025,.32),(.39+k*.025,.18),(.54,.18),(.64,.22)]),.012)
        dark([(.32,.79),(.47,.80),(.52,.9)],.012);bright([(.59,.67),(.65,.66),(.75,.82)])
    elif name=='inventory':
        rounded((.19,.28,.81,.88),.095);rounded((.34,.12,.66,.35),.075)
        dark([(.39,.25),(.39,.19),(.61,.19),(.61,.25)],.025)
        rounded((.14,.28,.86,.54),.08)
        for x in (.29,.65):
            rounded((x,.36,x+.085,.70),.022);dark([(x+.014,.55),(x+.07,.55),(x+.07,.63),(x+.014,.63),(x+.014,.55)],.015)
        dark([(.29,.80),(.70,.80)]);bright([(.21,.31),(.77,.31)])
    elif name=='map':
        poly([(.11,.26),(.33,.16),(.62,.30),(.90,.20),(.88,.80),(.62,.90),(.33,.77),(.10,.87)])
        dark([(.33,.18),(.33,.77)]);dark([(.62,.30),(.62,.88)])
        dark([(.15,.52),(.27,.40),(.43,.58),(.57,.48),(.73,.68),(.84,.56)],.015)
        poly([(.60,.48),(.55,.36),(.55,.28),(.61,.20),(.70,.20),(.76,.28),(.76,.36),(.66,.54)])
        a.fillmask(a.ellipse((.613,.267,.706,.360)),(57,42,26));bright([(.59,.27),(.63,.24)])
    elif name=='journal':
        poly([(.11,.23),(.25,.19),(.48,.28),(.48,.87),(.26,.80),(.11,.85)])
        poly([(.52,.28),(.74,.19),(.89,.23),(.89,.85),(.74,.80),(.52,.87)])
        dark([(.5,.31),(.5,.87)],.017)
        for y in (.39,.48,.57,.65):
            dark([(.19,y-.04),(.28,y-.05),(.41,y)],.011);dark([(.59,y),(.73,y-.05),(.81,y-.04)],.011)
        poly([(.73,.18),(.79,.18),(.79,.51),(.76,.47),(.73,.51)])
    elif name=='characters':
        for x,y,r in [(.25,.31,.12),(.75,.31,.12),(.50,.29,.15)]:
            ell((x-r,y-r,x+r,y+r))
        poly([(.08,.78),(.11,.57),(.24,.48),(.38,.57),(.42,.78)])
        poly([(.58,.78),(.62,.57),(.75,.48),(.89,.57),(.92,.78)])
        poly([(.30,.87),(.31,.60),(.48,.47),(.69,.60),(.70,.87)])
        dark([(.41,.70),(.5,.65),(.59,.70)])
    elif name=='settings':
        p=[]
        for i in range(48):
            theta=2*math.pi*i/48;r=.425 if i%6 in (1,2,3,4) else .34
            p.append((.5+r*math.cos(theta),.5+r*math.sin(theta)))
        m=a.poly(p);hole=a.ellipse((.35,.35,.65,.65))
        arr=np.array(m);arr[np.array(hole)>0]=0;a.metal(Image.fromarray(arr,'L'))
        dark([(0.5+.25*math.cos(t),.5+.25*math.sin(t))for t in np.linspace(0,2*math.pi,65)],.014)
    elif name=='graphics':
        rounded((.12,.15,.88,.72),.055);a.fillmask(a.round((.20,.24,.8,.63),.025),(29,57,58))
        poly([(.23,.59),(.39,.37),(.49,.49),(.62,.30),(.77,.59)])
        poly([(.42,.72),(.58,.72),(.63,.82),(.78,.82),(.78,.89),(.22,.89),(.22,.82),(.37,.82)])
        ell((.61,.26,.69,.34));bright([(.16,.18),(.84,.18)])
    elif name=='update':
        for flip in (False,True):
            # Two beveled interrupted arcs with forged arrow tips.
            start=.25 if not flip else math.pi+.25
            pts=[(.5+.34*math.cos(t),.5+.34*math.sin(t)) for t in np.linspace(start,start+2.32,38)]
            pts2=[(.5+.23*math.cos(t),.5+.23*math.sin(t)) for t in np.linspace(start+2.32,start,38)]
            poly(pts+pts2)
            t=start+2.32;cx=.5+.285*math.cos(t);cy=.5+.285*math.sin(t)
            dx,dy=-math.sin(t),math.cos(t);nx,ny=math.cos(t),math.sin(t)
            poly([(cx+dx*.15,cy+dy*.15),(cx-dx*.09+nx*.115,cy-dy*.09+ny*.115),(cx-dx*.09-nx*.115,cy-dy*.09-ny*.115)])
    elif name=='exit':
        poly([(.16,.13),(.65,.13),(.65,.23),(.27,.23),(.27,.82),(.65,.82),(.65,.9),(.16,.9)])
        poly([(.59,.30),(.87,.51),(.59,.73),(.59,.58),(.35,.58),(.35,.44),(.59,.44)])
        dark([(.2,.19),(.2,.85)],.012)
    a.save('icon_'+name)


def medallion():
    a=Art(512,333)
    a.fillmask(a.ellipse((.026,.026,.974,.974)),(14,9,7))
    a.shade(a.ellipse((.037,.037,.963,.963)),GOLD)
    a.fillmask(a.ellipse((.065,.065,.935,.935)),(67,36,13))
    a.shade(a.ellipse((.079,.079,.921,.921)),LIGHT)
    a.fillmask(a.ellipse((.105,.105,.895,.895)),(22,16,13))
    enamel(a,a.ellipse((.116,.116,.884,.884)))
    for t in np.linspace(0,2*math.pi,72,endpoint=False):
        c=(.5+.420*math.cos(t),.5+.420*math.sin(t));r=.0036
        a.metal(a.ellipse((c[0]-r,c[1]-r,c[0]+r,c[1]+r)),.001)
    for angle in (0,math.pi/2,math.pi,math.pi*1.5):
        cx=.5+.445*math.cos(angle);cy=.5+.445*math.sin(angle)
        d=.038
        a.metal(a.poly([(cx-d,cy),(cx,cy-d),(cx+d,cy),(cx,cy+d)]),.004)
        a.fillmask(a.ellipse((cx-.009,cy-.009,cx+.009,cy+.009)),(28,92,98))
    # Two distinct relief speech balloons, the bottom plaque is kept free for a live Cyrillic label.
    a.metal(a.round((.22,.19,.63,.47),.065),.007)
    a.metal(a.poly([(.30,.43),(.25,.53),(.43,.44)]),.005)
    for y in (.27,.33,.39):a.line([(.29,y),(.56,y)],(103,59,25,255),.012)
    a.metal(a.round((.43,.34,.79,.60),.065),.007)
    a.metal(a.poly([(.66,.57),(.78,.65),(.72,.54)]),.005)
    for y in (.41,.47,.53):a.line([(.49,y),(.72,y)],(103,59,25,255),.011)
    a.shade(a.round((.19,.67,.81,.85),.08),GOLD)
    a.fillmask(a.round((.203,.686,.797,.835),.063),(19,13,10))
    enamel(a,a.round((.215,.697,.785,.824),.055))
    a.save('dialogue_medallion')


# Neutral full-screen background includes an original sun-and-crown seal
# at the texture's centre; it is deliberately faint behind menu content.
def backdrop():
    a=Art(512,67);enamel(a,a.poly([(0,0),(1,0),(1,1),(0,1)]))
    a.line([(0,.006),(1,.006)],(143,91,36,255),.006)
    a.line([(0,.994),(1,.994)],(143,91,36,255),.006)
    # Vignette and the original mantle-inspired gold corner details.
    for c in [(0,0),(1,0),(0,1),(1,1)]:ornament(a,c,.24)
    a.save('backdrop')


plate('panel',panel=True);plate('button');plate('button_primary',red=True)
for name in 'hero inventory map journal characters settings graphics update exit'.split():icon(name)
medallion();backdrop()
