#!/usr/bin/env python3
"""Geometry-only preview from serialized actual production C# meshes, not a Unity screenshot."""
import json,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
M={m['name']:m for m in json.loads(Path(sys.argv[1]).read_text())}
W,H=392,224
FONT='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';BOLD='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
font=lambda size,b=False:ImageFont.truetype(BOLD if b else FONT,size)

def render(name,tint,view,scale):
    m=M[name];v=np.array(m['vertices']);colors=np.array(m['colors']);indices=np.array(m['triangles']).reshape(-1,3)
    a,b=np.array(view[0]),np.array(view[1]);a=a/np.linalg.norm(a);b=b-b.dot(a)*a;b/=np.linalg.norm(b)
    p=np.column_stack([v@a,-v@b]);p-=(p.max(0)+p.min(0))/2;p*=scale;p+=np.array([W/2,H/2])
    yy,xx=np.mgrid[0:H,0:W];bg=np.empty((H,W,3),float)
    fall=np.maximum(0,1-np.sqrt(((xx-W/2)/W)**2+((yy-H/2)/H)**2)*1.3)
    bg[:]=[.038,.052,.065];bg+=fall[...,None]*np.array([.035,.039,.037])
    for tri in indices:
        q=p[tri];vc=colors[tri];xm=max(0,int(np.floor(q[:,0].min())));xM=min(W-1,int(np.ceil(q[:,0].max())));ym=max(0,int(np.floor(q[:,1].min())));yM=min(H-1,int(np.ceil(q[:,1].max())))
        if xm>xM or ym>yM:continue
        x,y=np.meshgrid(np.arange(xm,xM+1)+.5,np.arange(ym,yM+1)+.5)
        q0,q1,q2=q;den=(q1[1]-q2[1])*(q0[0]-q2[0])+(q2[0]-q1[0])*(q0[1]-q2[1]);
        if abs(den)<1e-8:continue
        l=((q1[1]-q2[1])*(x-q2[0])+(q2[0]-q1[0])*(y-q2[1]))/den;r=((q2[1]-q0[1])*(x-q2[0])+(q0[0]-q2[0])*(y-q2[1]))/den;k=1-l-r;mask=(l>=0)&(r>=0)&(k>=0)
        c=l[...,None]*vc[0]+r[...,None]*vc[1]+k[...,None]*vc[2];rgb=np.array(tint)+(1-np.array(tint))*c[...,0,None]*.48
        bg[ym:yM+1,xm:xM+1]+=rgb*c[...,3,None]*mask[...,None]
    return Image.fromarray((np.clip(bg,0,1)*255).astype('uint8'),'RGB')

cases=[('Стрела · обычный удар','Forged arrow ink',(1,.78,.36),([.20,0,.98],[.14,.99,-.03]),275),('Рунный огонь','Elemental rune bolt',(1,.32,.08),([.20,0,.98],[.14,.99,-.03]),230),('Рунный лёд','Elemental rune bolt',(.26,.77,1),([.20,0,.98],[.14,.99,-.03]),230),('Рунная молния','Elemental rune bolt',(.48,1,.76),([.20,0,.98],[.14,.99,-.03]),230),('След клинка','Tapered sabre ink',(1,.78,.36),([1,0,0],[0,.65,.76]),145),('Искры критического удара','Crossed impact sparks',(1,.47,.20),([.9,0,.44],[.08,.96,-.16]),145)]
canvas=Image.new('RGB',(1260,640),(14,20,26));d=ImageDraw.Draw(canvas)
d.text((26,22),'ПЕЧАТЬ ГЛУБИН • Боевые эффекты',font=font(28,True),fill=(234,207,146));d.text((26,58),'Визуализация фактических 3D-сеток из C# • без рендера Unity',font=font(15),fill=(139,171,179))
for i,(title,name,col,view,scale) in enumerate(cases):
    x=26+(i%3)*410;y=92+(i//3)*260
    d.rounded_rectangle((x-2,y-2,x+W+2,y+H+31),radius=8,outline=(53,78,88),fill=(20,28,34),width=1)
    canvas.paste(render(name,col,view,scale),(x,y));d.text((x+10,y+H+6),title,font=font(17,True),fill=(225,229,221))
d.text((26,617),'Общее ограничение: до 12 эффектов одновременно; один материал, 5 сеток. В полёте кончик и вспышка совпадают.',font=font(13),fill=(137,165,171))
canvas.save(sys.argv[2])
