"""Render a layout-faithful visual preview from the actual C# geometry JSON.

Usage:
  dotnet run --project unity/Tests/HuntBoard/HuntBoardSmoke.csproj -- --preview > /tmp/board.json
  python unity/Tests/HuntBoard/render_preview.py /tmp/board.json /tmp/board.png

This is not a Unity framebuffer capture. It uses the actual imported art,
C# sizes/status text and palette; system fonts and fallback reward icons may
differ on the final Android build.
"""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/QuestArt/imperial_hunt.png"
FONTS = Path("/usr/share/fonts/truetype/dejavu")
C = dict(ink="#213d3b", paper="#f5ebcf", gold="#c2944a", border="#876e45",
         deep="#0e2426", teal="#245c57", light="#fff5d6", muted="#5e6b57")
overflow = []


def font(size, bold=False):
    return ImageFont.truetype(str(FONTS / ("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf")), max(8, round(size)))


def render(row):
    w, h = round(row["w"]), round(row["h"])
    img = Image.new("RGB", (w, h), C["deep"])
    d = ImageDraw.Draw(img)
    l, s = row["layout"], row["state"]
    scale = l["Scale"]
    def rect(raw):
        return tuple(round(raw[k] * scale) for k in ("X", "Y", "Right", "Bottom"))
    def box(key):
        return rect(l[key])
    def fill(r, color, outline=None, width=1):
        d.rectangle((r[0], r[1], r[2]-1, r[3]-1), fill=color, outline=outline, width=width)
    def frame(r, edge, surface, line=2):
        fill(r, surface, edge, max(1, round(line*scale)))
    def label(r, value, size, color, bold=False, centered=False, field=""):
        f = font(size*scale, bold)
        maxw = r[2]-r[0]-2
        lines = []
        for paragraph in value.split("\n"):
            line = ""
            for word in paragraph.split():
                test = (line+" "+word).strip()
                if line and d.textlength(test, font=f)>maxw:
                    lines.append(line);line=word
                else:line=test
            lines.append(line)
        spacing=max(1,round(scale*2))
        glyph_h=f.getbbox("Ag")[3]-f.getbbox("Ag")[1]
        height=len(lines)*glyph_h+(len(lines)-1)*spacing
        if height>r[3]-r[1]+1 or any(d.textlength(line,font=f)>maxw for line in lines):
            overflow.append((w,h,field,value))
        y=r[1]+max(0,(r[3]-r[1]-height)//2)
        for line in lines:
            x=r[0]+max(1,(r[2]-r[0]-round(d.textlength(line,font=f)))//2) if centered else r[0]+1
            d.text((x,y),line,font=f,fill=color,anchor="lt")
            y+=glyph_h+spacing
    def button(r, value, enabled=True, primary=True):
        frame(r,C["gold"] if enabled else "#a5a385",(C["teal"] if primary else C["deep"]) if enabled else "#9ca68f")
        if enabled:
            fill((r[0]+3,r[1]+3,r[2]-3,r[1]+4),"#d1b875")
        label(r,value,l["ButtonFont"],C["light"] if enabled else C["ink"],True,True,"button")
    def reward(r, glyph, value):
        frame(r,"#b89963","#fdf6e0")
        size=min((r[3]-r[1])-round(8*scale),(r[2]-r[0])*.28)
        a=(r[0]+round(5*scale),round((r[1]+r[3]-size)/2),round(r[0]+5*scale+size),round((r[1]+r[3]+size)/2))
        frame(a,C["gold"],C["teal"])
        label(a,glyph,l["SmallFont"],C["light"],True,True,"reward icon")
        b=(a[2]+round(5*scale),r[1]+round(3*scale),r[2]-round(4*scale),r[3]-round(3*scale))
        label(b,value,l["BodyFont"],C["ink"],True,False,"reward text")
    label(box("HeaderTitle"),"ИМПЕРСКИЙ ПРИКАЗ" if l["Tall"] else "ИМПЕРСКИЕ ПОРУЧЕНИЯ",l["HeaderFont"],C["light"],True,False,"header")
    label(box("HeaderSubtitle"),"Земное царство · ежедневно" if l["Tall"] and scale<.51 else "Земное царство · ежедневный приказ",l["SmallFont"],"#d4cca1",False,False,"subheader")
    button(box("Close"),"Закрыть",True,False)
    ar=box("Art");frame(ar,C["gold"],C["teal"])
    border=max(1,round(3*scale)); inset=(ar[0]+border,ar[1]+border,ar[2]-border,ar[3]-border)
    crop=ImageOps.fit(Image.open(ART).convert("RGB"),(inset[2]-inset[0],inset[3]-inset[1]),Image.Resampling.LANCZOS)
    img.paste(crop,inset[:2])
    fill(box("ArtLabel"),"#143b3c")
    label(box("ArtLabel"),"ЗЕМНЫЕ ПРОСТОРЫ",l["SmallFont"],C["light"],True,True,"art label")
    card=box("Card");frame(card,C["gold"],C["paper"])
    fill((card[0]+4,card[1]+4,card[2]-4,card[1]+6),"#e3bd6b")
    label(box("Title"),"Охота на волков",l["TitleFont"],C["ink"],True,False,"title")
    fill_status={3:"#deba63",2:"#cfe0c2",1:"#dbd4ad"}.get(s["Phase"],"#d4d1bd")
    frame(box("Status"),C["border"],fill_status,1)
    label(box("Status"),s["Status"],l["SmallFont"],C["ink"],True,True,"status")
    label(box("Objective"),f'Победи {s["Goal"]} волков в Земных просторах. Вернись к доске за наградой.',l["BodyFont"],C["ink"],False,False,"objective")
    label(box("ProgressLabel"),f'Прогресс охоты · {s["Kills"]} / {s["Goal"]}',l["BodyFont"],C["ink"],True,False,"progress")
    for i, segment in enumerate(row["segments"]):
        r=rect(segment);frame(r,"#b09663",C["teal"] if i<s["Kills"] else "#dbd4b3",1)
        if i<s["Kills"] and r[3]-r[1]>5:fill((r[0]+2,r[1]+2,r[2]-2,r[1]+3),"#91c297")
    reward(box("RewardXp"),"XP",f'+{s["RewardXp"]} опыта')
    reward(box("RewardGold"),"◈",f'+{s["RewardGold"]} монет')
    label(box("Note"),s["Note"],l["SmallFont"],C["muted"],False,False,"note")
    button(box("Action"),s["Button"],s["Action"]!=0 or s["Phase"]==2)
    return img


def main():
    rows=json.loads(Path(sys.argv[1]).read_text())
    images=[render(row) for row in rows]
    if len(images)==3:
        canvas=Image.new("RGB",(1304,884),"#18292e")
        d=ImageDraw.Draw(canvas);f=font(18,True);f2=font(14)
        d.text((24,12),"844 × 390 · приказ выполнен, награда готова",font=f,fill="#f6e8c8")
        canvas.paste(images[0],(24,42))
        d.text((894,12),"390 × 844",font=f,fill="#f6e8c8")
        canvas.paste(images[1],(894,40))
        d.text((24,450),"568 × 320 · компактный экран",font=f,fill="#f6e8c8")
        canvas.paste(images[2],(24,480))
        d.text((24,818),"Геометрия из C#; иллюстрация оригинальная. Не скриншот Unity.",font=f2,fill="#acc1ba")
        canvas.save(sys.argv[2])
        print("Preview:",sys.argv[2])
    print("Rendered layouts:",len(images),"font-wrap warnings:",len(overflow))
    if overflow:
        print(overflow)
        raise SystemExit(1)


if __name__=="__main__":
    main()
