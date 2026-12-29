"""Original hand-authored procedural item illustrations for the local RPG.
No external images, fonts or downloads; uses Pillow already in Unity CI.
"""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math,random

def generate(out):
    out=Path(out)
    # Draw at double resolution for clean mobile edges and a restrained
    # painted gold outline, then shrink to 128x128 transparent sprites.
    def icon(key,fn):
        im=Image.new('RGBA',(256,256));d=ImageDraw.Draw(im)
        d.ellipse((35,187,223,227),fill=(0,0,0,76));fn(d)
        im=im.resize((128,128),Image.Resampling.LANCZOS);im.save(out/f'ui_item_{key}.png',optimize=True)
    def poly(d,pts,fill,outline='#34251f',width=3):
        d.polygon(pts,fill=fill);d.line(pts+[pts[0]],fill=outline,width=width,joint='curve')
    def gem(d,c=(128,125),r=72,color=('#86dbec','#336f9c','#c3f4f3')):
        x,y=c;top=(x,y-r);l=(x-r*.65,y-r*.18);b=(x,y+r);rr=(x+r*.65,y-r*.18)
        poly(d,[top,l,(x-11,y+12),b],color[0]);poly(d,[top,rr,(x+11,y+12),b],color[1]);poly(d,[top,(x-11,y+12),b,(x+11,y+12)],color[2]);d.line([l,rr],fill='#d4faf7',width=3)
    def logs(d,board=False,ship=False):
        for i in range(3):
            x=36+i*35;y=148-i*30
            if board:
                poly(d,[(x,y),(x+112,y-74),(x+152,y-45),(x+39,y+28)],'#ba8647' if not ship else '#9c6a43');poly(d,[(x+39,y+28),(x+152,y-45),(x+152,y-32),(x+39,y+43)],'#70502c');poly(d,[(x,y),(x+39,y+28),(x+39,y+43),(x,y+15)],'#ddab60')
                for j in range(3):d.line([(x+7+j*10,y+4+j*5),(x+117+j*10,y-65+j*5)],fill='#775036',width=2)
            else:
                d.polygon([(x,y),(x+100,y-72),(x+142,y-28),(x+40,y+41)],fill='#93603a');d.line([(x+14,y+3),(x+116,y-67)],fill='#bc8650',width=6);d.ellipse((x-8,y-7,x+49,y+48),fill='#d6ac6c',outline='#583922',width=5)
                for q in (7,14,21):d.ellipse((x+20-q,y+20-q,x+20+q,y+20+q),outline='#a67c48',width=2)
    def hide(d,strips=False):
        if strips:
            for i in range(4):
                x=42+i*29;y=168-i*28;poly(d,[(x,y),(x+106,y-70),(x+128,y-53),(x+26,y+24)],'#9b5934');d.line([(x+8,y+5),(x+114,y-62)],fill='#f0bd73',width=3)
        else:
            poly(d,[(58,37),(100,54),(133,35),(165,54),(205,42),(190,98),(207,139),(185,171),(193,215),(145,196),(112,222),(83,199),(41,214),(57,164),(32,133),(54,92)],'#9a5634','#573222',5)
            d.line([(70,61),(86,107),(66,153),(83,193)],fill='#ca8752',width=4);d.line([(184,62),(167,112),(185,151),(166,190)],fill='#ca8752',width=4)
    def stone(d,colors,seed=5):
        rng=random.Random(seed)
        for i in range(4):
            x=[69,153,95,160][i];y=[132,151,78,79][i];r=[48,56,38,34][i];pts=[]
            for j in range(7):a=2*math.pi*j/7;rad=r*rng.uniform(.78,1.08);pts.append((x+rad*math.cos(a),y+rad*.77*math.sin(a)))
            poly(d,pts,colors[0]);poly(d,[pts[3],pts[4],pts[5],(x,y)],colors[1]);poly(d,[pts[0],pts[1],pts[2],(x,y)],colors[2])
    def ingot(d,steel=False):
        for i in range(2):
            x=43+i*21;y=119-i*48;top='#badbe7' if steel else '#a7abb0';side='#597d97' if steel else '#686c72'
            poly(d,[(x,y),(x+103,y-24),(x+150,y+4),(x+47,y+29)],top);poly(d,[(x+47,y+29),(x+150,y+4),(x+142,y+49),(x+43,y+69)],side);poly(d,[(x,y),(x+47,y+29),(x+43,y+69),(x+10,y+42)],'#899dab');d.line([(x+50,y+30),(x+148,y+6)],fill='#e8f1ef',width=3)
    def flakes(d,key):
        rng=random.Random(42 if key=='salt' else 17)
        colors={'salt':('#e9e9da','#c7dce4','#fffafa'),'sand':('#ba8b53','#ddb88a','#f0d7a3'),'ash':('#5c6066','#8c8e8d','#beaf99')}[key]
        d.ellipse((34,97,220,220),fill=colors[0],outline='#584b3d',width=3)
        for i in range(115):
            a=rng.uniform(0,2*math.pi);r=math.sqrt(rng.random());x=128+82*r*math.cos(a);y=157+52*r*math.sin(a);s=rng.uniform(1,5);d.polygon([(x,y-s),(x+s,y),(x,y+s),(x-s,y)],fill=colors[i%3])
    def feather(d):
        for s in (-1,1):
            x=131+s*28;d.line([(x-26*s,195),(x+22*s,47)],fill='#ddba86',width=5);pts=[(x-26*s,195),(x-54*s,131),(x-43*s,81),(x+25*s,27),(x+43*s,71),(x+17*s,137)];poly(d,pts,'#e6e1d0','#8c8e85');
            for i in range(7):y=60+i*17;d.line([(x+10*s,y),(x-28*s,y+15)],fill='#a4ada8',width=3)
    def fabric(d,key):
        fill={'cloth':'#667e98','silk':'#d7a7b9','wing_lining':'#d2aa4f','scale_cape':'#4c9998'}[key];poly(d,[(59,49),(177,39),(211,155),(163,212),(53,192),(32,107)],fill)
        d.line([(62,56),(77,115),(65,180)],fill='#d4c3a5',width=5);d.line([(179,49),(158,115),(179,196)],fill='#583e47',width=5)
        if key=='scale_cape':
            for y in range(65,180,22):
                for x in range(52,190,26):d.arc((x,y,x+28,y+27),0,180,fill='#bbdfc8',width=3)
    def web(d):
        for i in range(8):a=2*math.pi*i/8;d.line([(128,125),(128+92*math.cos(a),125+92*math.sin(a))],fill='#ddd8bd',width=5)
        for r in (26,48,70,91):d.polygon([(128+r*math.cos(2*math.pi*i/8),125+r*math.sin(2*math.pi*i/8)) for i in range(8)],outline='#e3ddc8',width=4)
    def scales(d):
        for i in range(8):
            x=68+(i%3)*52+(i//3%2)*12;y=70+(i//3)*53;poly(d,[(x-28,y),(x,y-24),(x+29,y),(x+16,y+38),(x,y+48),(x-16,y+38)],'#4b8c81');d.line([(x-14,y),(x,y-12),(x+14,y)],fill='#a3d8c6',width=4)
    def pearl(d):
        for x,y,r in [(102,143,54),(165,104,42)]:
            d.ellipse((x-r,y-r,x+r,y+r),fill='#e1d7bc',outline='#85756f',width=4);d.ellipse((x-r*.75,y-r*.75,x+r*.35,y+r*.25),fill='#f8f2de');d.ellipse((x-r*.53,y-r*.55,x-r*.20,y-r*.22),fill='#ffffff')
    def grain(d):
        for i in range(5):
            x=80+i*20;y=54+(i%2)*14;d.line([(128,207),(x,y)],fill='#ae7b3b',width=6)
            for j in range(5):
                q=y+j*18;d.ellipse((x-16,q-11,x+4,q+13),fill='#dcb269',outline='#926439',width=2);d.ellipse((x+1,q-9,x+19,q+14),fill='#e6c482',outline='#926439',width=2)
    def nails(d):
        for i in range(5):
            x=47+i*24;y=150-(i%3)*28;poly(d,[(x,y),(x+82,y-74),(x+92,y-64),(x+13,y+8)],'#aab7bf');d.ellipse((x-10,y-10,x+19,y+15),fill='#768e9a',outline='#374751',width=3)
    def brick(d):
        for i in range(3):
            x=38+(i%2)*22;y=142-i*43;poly(d,[(x,y),(x+122,y-22),(x+166,y+7),(x+43,y+31)],'#b97252');poly(d,[(x+43,y+31),(x+166,y+7),(x+165,y+43),(x+43,y+67)],'#844f3d');poly(d,[(x,y),(x+43,y+31),(x+43,y+67),(x,y+34)],'#a66146')
    def glass(d,lens=False):
        if lens:
            d.ellipse((48,36,207,204),fill='#536e80',outline='#d7b26c',width=8);d.ellipse((61,49,194,191),fill='#75c7cf',outline='#345d78',width=4);d.arc((72,66,182,176),180,278,fill='#e0ffff',width=6)
        else:
            for off in (0,22):poly(d,[(42+off,85),(157+off,43),(196+off,136),(81+off,186)],'#77b8c0','#365a71',5);d.line([(59+off,91),(158+off,55)],fill='#d9faff',width=5)
    def bread(d,travel=False):
        d.rounded_rectangle((36,76,220,200),36,fill='#b47b3d',outline='#684022',width=4);d.ellipse((47,53,212,162),fill='#d4994d',outline='#9d6230',width=4)
        for i in range(3):x=76+i*43;d.arc((x-18,72,x+22,139),200,300,fill='#f2d29a',width=7)
        if travel:d.rectangle((38,155,219,179),fill='#bdb196',outline='#685747',width=3)
    def armor(d,key):
        f={'wooden_armor':'#a97a42','reinforced':'#727b7a'}[key];poly(d,[(62,42),(99,32),(128,50),(157,32),(194,42),(211,91),(183,112),(177,206),(128,219),(77,206),(73,112),(45,91)],f)
        for y in (82,112,142,172):d.line([(79,y),(128,y+13),(177,y)],fill='#d2a65f' if key=='wooden_armor' else '#c6c6b8',width=6)
        if key=='reinforced':
            for y in (90,125,160,194):
                for x in (94,162):d.ellipse((x-5,y-5,x+5,y+5),fill='#e8c47e',outline='#4b4d48')
    def shield(d):
        poly(d,[(128,23),(202,54),(208,128),(183,180),(128,230),(73,180),(48,128),(54,54)],'#a14a42','#d4b26e',10);d.ellipse((99,95,157,153),fill='#c1ccd1',outline='#5a777b',width=5);d.line([(128,48),(128,207)],fill='#e1bc72',width=4)
    def boots(d):
        for x in (57,139):poly(d,[(x,37),(x+59,37),(x+57,153),(x+86,175),(x+83,203),(x-8,207),(x-17,184),(x,153)],'#7e4c30','#36251c',4);d.line([(x+7,54),(x+53,54)],fill='#d3ab6d',width=6);d.line([(x-9,193),(x+82,192)],fill='#573522',width=5)
    def potion(d,liquid,smoke=False):
        poly(d,[(111,28),(145,28),(145,81),(181,114),(190,180),(167,217),(89,217),(66,180),(75,114),(111,81)],'#8aacae','#36464c',5);d.ellipse((80,122,176,207),fill=liquid,outline='#394a43',width=4);d.rounded_rectangle((103,22,153,44),5,fill='#aa8658',outline='#543d28',width=3);d.line([(92,116),(89,164)],fill='#e5ffeb',width=5)
        if smoke:
            for r in (12,22,31):d.arc((125-r,135-r,125+r,135+r),190,340,fill='#e8d6a5',width=3)
    def ring(d):d.ellipse((54,74,201,220),outline='#dfb66a',width=23);d.ellipse((97,28,161,92),fill='#f0e2c7',outline='#8e7448',width=6);d.ellipse((106,37,137,61),fill='#fff5e3')
    def steel_sword(d):
        poly(d,[(48,187),(72,207),(206,53),(222,27),(194,38)],'#b9d9e3','#4d788e',4);d.line([(81,183),(207,41)],fill='#efffff',width=6);poly(d,[(55,152),(100,192),(91,201),(43,163)],'#d0a45f');poly(d,[(59,178),(76,190),(36,231),(20,216)],'#6a432d')
    def arch(d):
        for i in range(9):a=math.pi*i/8;x=128+72*math.cos(a);y=146-72*math.sin(a);d.rounded_rectangle((x-22,y-25,x+22,y+25),5,fill='#8b9196',outline='#4f5659',width=3)
        for x in (56,200):d.rectangle((x-22,145,x+22,216),fill='#7c8690',outline='#47505d',width=4)
    def hull(d):
        poly(d,[(30,90),(226,90),(194,174),(138,207),(72,176)],'#84522b','#442b20',5)
        for i in range(4):y=109+i*18;d.line([(43+i*9,y),(211-i*9,y)],fill='#cf9b61',width=4)
        d.line([(128,91),(128,203)],fill='#5a3d2c',width=5)
    specs={'wood':lambda d:logs(d),'plank':lambda d:logs(d,True),'ship_plank':lambda d:logs(d,True,True),'ship_hull':hull,'leather':lambda d:hide(d),'leather_strips':lambda d:hide(d,True),'charcoal':lambda d:stone(d,('#383c43','#727782','#171e23'),8),'stone':lambda d:stone(d,('#858f98','#c5cbd0','#596673')),'resin':lambda d:gem(d,color=('#eca944','#ac5e23','#ffde75')),'feathers':feather,'web':web,'cloth':lambda d:fabric(d,'cloth'),'silk':lambda d:fabric(d,'silk'),'scales':scales,'salt':lambda d:flakes(d,'salt'),'pearl':pearl,'sand':lambda d:flakes(d,'sand'),'ash':lambda d:flakes(d,'ash'),'grain':grain,'iron_ingot':lambda d:ingot(d),'steel_ingot':lambda d:ingot(d,True),'nails':nails,'glass':lambda d:glass(d),'brick':brick,'shield':shield,'wooden_armor':lambda d:armor(d,'wooden_armor'),'reinforced':lambda d:armor(d,'reinforced'),'wing_lining':lambda d:fabric(d,'wing_lining'),'scale_cape':lambda d:fabric(d,'scale_cape'),'boots':boots,'pearl_ring':ring,'pearl_infusion':lambda d:potion(d,'#d7dfdc'),'wing_balm':lambda d:potion(d,'#deb757'),'ash_smoke':lambda d:potion(d,'#797c79',True),'fantasy_venom':lambda d:potion(d,'#785291',True),'glass_lens':lambda d:glass(d,True),'bread':lambda d:bread(d),'travel_bread':lambda d:bread(d,True),'stone_arch':arch,'cut_crystal':lambda d:gem(d,r=89,color=('#6cd6e3','#337fac','#d3ffff')),'steel_sword':steel_sword}
    for key,fn in specs.items():icon(key,fn)
    print('Original inventory illustrations:',len(specs))
    return list(specs)
