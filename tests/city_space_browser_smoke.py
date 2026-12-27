"""Local synthetic browser smoke. Screenshots of actual town renderer, no production data."""
import os
from pathlib import Path
from playwright.sync_api import sync_playwright,expect
origin=os.environ.get("SEAL_CITY_PREVIEW","http://127.0.0.1:4220")
assert origin.startswith("http://127.0.0.1:")
out=Path(os.environ.get("SEAL_CITY_SCREENSHOTS","/tmp/seal-city-space"));out.mkdir(parents=True,exist_ok=True)
with sync_playwright() as p:
    browser=p.chromium.launch(executable_path=os.environ.get("CHROMIUM","/usr/bin/chromium"),args=["--no-sandbox"])
    page=browser.new_page(viewport={"width":1280,"height":920},reduced_motion="reduce")
    errors=[];page.on("pageerror",lambda e: errors.append(str(e)))
    page.goto(origin)
    page.locator("#start").click()
    expect(page.locator("#town-title")).to_have_text("Речная Гавань")
    # Use actual user canvas and documented renderer with synthetic camera locations.
    shots=[("harbor","cart",0),("harbor","cart",1.57),("harbor","fountain",0),("harbor","fountain",1.57),("harbor","gate",0),("roads","gate",0),("north-mine","gate",0),("glade","fountain",0)]
    for i,(city,kind,angle) in enumerate(shots):
        page.evaluate("""async ([city,kind,angle])=>{
            const T=await import('/town-world.mjs'),O=await import('/overworld.mjs'),A=await import('/town-architecture.mjs');
            await Promise.all([A.loadTownArchitecture(),A.loadOutlandAssets()]);
            let x,y;
            if(kind==='gate'){const n=T.townWorld(city).npcs.find(o=>O.portalWall(o)),wall=O.portalWall(n);x=n.x+.5;y=n.y+.5;angle=Math.atan2(wall.dy,wall.dx)}
            else {const n=T.townProps(city).find(o=>o.kind===kind);x=n.wx-Math.cos(angle)*1.8;y=n.wy-Math.sin(angle)*1.8;if(!T.townCanOccupy(city,x,y)){
                for(let d=0;d<6.28;d+=.3){const a=angle+d,xx=n.wx-Math.cos(a)*1.8,yy=n.wy-Math.sin(a)*1.8;if(T.townCanOccupy(city,xx,yy)){x=xx;y=yy;angle=a;break}}
            }}
            T.renderTown(document.querySelector('#town-scene'),{x,y,angle,pitch:0},{city});
        }""",[city,kind,angle])
        page.locator("#town-scene").screenshot(path=str(out/f"{i}-{city}-{kind}.png"))
    # Restore actual UI using route buttons, not a synthetic change to world state.
    page.locator("#town-destinations button").filter(has_text="Дорога к печатям").click()
    expect(page.locator("#town-title")).to_have_text("Караванные земли",timeout=12000)
    page.locator("#town-destinations button").filter(has_text="Речная Гавань").click()
    expect(page.locator("#town-title")).to_have_text("Речная Гавань",timeout=12000)
    assert not errors, errors
    browser.close();print(f"City browser smoke and {len(shots)} screenshots PASS: {out}")
