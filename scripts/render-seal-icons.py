"""Reproduce the original SVG seal emblem as antialiased opaque PNG icons.
Optional authoring dependency: Pillow. Builds use the committed PNG files.
"""
from pathlib import Path
from math import hypot
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[1]/'web'
SIZE=1024
S=SIZE/512


def mix(a,b,t):return tuple(round(x+(y-x)*t) for x,y in zip(a,b))


def render(maskable=False):
    image=Image.new('RGB',(SIZE,SIZE))
    image.putdata([mix((63,81,77),(16,25,31),min(1,hypot(x-SIZE/2,y-SIZE/2)/(SIZE*.68)))
                   for y in range(SIZE) for x in range(SIZE)])
    draw=ImageDraw.Draw(image)
    scale=.82 if maskable else 1
    def p(xy):return tuple(round((256+(v-256)*scale)*S) for v in xy)
    def line(points,color,width=4):draw.line([p(x) for x in points],fill=color,width=max(1,round(width*S*scale)),joint='curve')
    def polygon(points,fill,outline,width=3):
        points=[p(x) for x in points]
        draw.polygon(points,fill=fill)
        if outline:draw.line(points+[points[0]],fill=outline,width=max(1,round(width*S*scale)),joint='curve')
    def quad(a,c,b):
        return [((1-t)**2*a[0]+2*(1-t)*t*c[0]+t*t*b[0],(1-t)**2*a[1]+2*(1-t)*t*c[1]+t*t*b[1]) for t in (i/20 for i in range(21))]
    draw.ellipse([p((36,36)),p((476,476))],outline='#465653',width=max(1,round(S*2)))
    outer=[(101,378),(101,222)]+quad((101,222),(148,139),(256,77))[1:]+quad((256,77),(365,139),(411,222))[1:]+[(411,378),(370,378),(370,233)]+quad((370,233),(328,167),(256,122))[1:]+quad((256,122),(184,167),(142,233))[1:]+[(142,378)]
    inner=[(163,374),(163,245)]+quad((163,245),(206,188),(256,161))[1:]+quad((256,161),(305,188),(349,245))[1:]+[(349,374)]
    polygon(outer,'#25363a','#788981',3)
    polygon(inner,'#121d22','#957745',3)
    polygon([(256,126),(358,254),(256,382),(154,254)],'#1e3036','#6b573c',11)
    polygon([(256,139),(345,254),(256,369),(167,254)],'#1e3036','#d2ad69',8)
    polygon([(256,191),(306,254),(256,317),(206,254)],'#b99355','#f0d48f',4)
    polygon([(256,214),(274,254),(256,294),(238,254)],'#15242a',None)
    draw.ellipse([p((251,249)),p((261,259))],fill='#f3e4bd')
    for a,b in [((201,391),(311,391)),((220,411),(292,411)),((109,301),(139,301)),((373,301),(403,301))]:
        line([a,b],'#bca271',5)
    return image

regular=render()
for size,name in [(192,'seal-icon-192.png'),(512,'seal-icon-512.png'),(180,'seal-apple-touch-180.png')]:
    regular.resize((size,size),Image.Resampling.LANCZOS).save(ROOT/name,optimize=True)
render(maskable=True).resize((512,512),Image.Resampling.LANCZOS).save(ROOT/'seal-icon-maskable-512.png',optimize=True)
