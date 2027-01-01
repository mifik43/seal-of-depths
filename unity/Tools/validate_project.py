"""Local structural verification, NOT a Unity compile or play test.
Optional: pip install tree-sitter tree-sitter-c-sharp for a C# syntax parse.
"""
import json,re,sys
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]
checks=0
def check(ok,label):
    global checks
    if not ok: raise AssertionError(label)
    checks+=1
version=(root/"ProjectSettings/ProjectVersion.txt").read_text()
check("6000.3.31f1" in version,"Unity 6.3 LTS version")
manifest=json.loads((root/"Packages/manifest.json").read_text())["dependencies"]
check(manifest["com.unity.render-pipelines.universal"]=="17.3.0","URP 17.3 core package")
check(manifest["com.unity.test-framework"]=="1.6.0","Test Framework package")
check(manifest.get("com.unity.modules.androidjni")=="1.0.0","Android JNI package for in-app updater")
sources=sorted((root/"Assets").rglob("*.cs"))
check(len(sources)>=11,"native C# sources, Editor and tests")
try:
    from tree_sitter import Language,Parser
    import tree_sitter_c_sharp
    parser=Parser(Language(tree_sitter_c_sharp.language()))
except ImportError:
    parser=None
for p in sources:
    text=p.read_text()
    if parser:
        tree=parser.parse(p.read_bytes())
        check(not tree.root_node.has_error,f"C# syntax tree {p.name}")
    else:
        # Transparent fallback: no claim of semantic or grammar validation.
        check(text.count("{")==text.count("}"),f"basic C# braces {p.name}")
    check("UnityEditor" not in text or "Editor" in p.parts,f"Editor API restricted {p.name}")
guids=set()
for p in (root/"Assets").rglob("*.meta"):
    m=re.search(r"^guid: ([0-9a-f]{32})$",p.read_text(),re.M)
    check(bool(m),f"valid Unity metadata {p.name}")
    check(m.group(1) not in guids,f"unique GUID {p.name}")
    guids.add(m.group(1))
for p in (root/"Assets").rglob("*.asmdef"):
    check(bool(json.loads(p.read_text()).get("name")),f"valid assembly manifest {p.name}")
textures=root/"Assets/Resources/Textures"
keys=["wall","plaster","oak","cobble","forest","trail","bark","tile","slate","rock_07","wine_barrel_01","wooden_crate_01","gothic_statue","tree_stump_01","large_castle_door"]
for k in keys:
    for s in ["albedo","normal","metal","ao"]:
        p=textures/f"{k}_{s}.png"
        with Image.open(p) as im:
            check(im.width>0 and im.height>0 and max(im.size)<=2048,f"valid image {p.name}")
            if s=="metal":check(im.mode=="RGBA",f"metallic/smoothness alpha {k}")
            im.verify()
# Verify the actual generated Earth residence material maps (not a concept image).
for name,mode in [("earth_home_lime_albedo","RGB"),("earth_home_copper_albedo","RGB"),("earth_home_copper_metal","RGBA")]:
    with Image.open(textures/f"{name}.png") as im:
        check(im.size==(512,512) and im.mode==mode,f"Earth house compact map {name}")
        samples=im.getchannel("R")
        low,high=samples.getextrema()
        check(high-low>=20 and low>=64 and high<=255,f"non-flat restrained Earth house tonal range {name}")
        if mode=="RGBA":
            lo,hi=im.getchannel("A").getextrema()
            check(0<lo<hi<255 and hi-lo>24,"variable copper roughness alpha")
            check(im.getchannel("R").tobytes()==im.getchannel("G").tobytes()==im.getchannel("B").tobytes(),"valid copper metallic packing")
        im.load()
with Image.open(textures/"earth_home_lime_albedo.png") as lime, Image.open(textures/"plaster_albedo.png") as previous:
    from PIL import ImageStat
    check(ImageStat.Stat(lime.convert("L")).mean[0]-ImageStat.Stat(previous.convert("L")).mean[0]>=70,
          "lightened lime base instead of tinted dark phototexture")
with Image.open(textures/"portrait_hair_detail_albedo.png") as im:
    check(im.size==(512,512) and im.mode=="RGB","shared compact hair pigment texture")
    lo,hi=im.getchannel("R").getextrema()
    check(lo>=180 and hi-lo>25 and hi<=255,"subtle non-flat original hair pigment")
    im.load()
with Image.open(textures/"portrait_iris_albedo.png") as im:
    check(im.size==(256,256) and im.mode=="RGB","shared compact radial iris pigment")
    # The outer limbal ring darkens naturally instead of a uniform disk.
    r=im.getchannel("R")
    check(r.getpixel((128,128))<50 and r.getpixel((240,128))<r.getpixel((210,128))-20,"iris pupil/limbal pigment contrast")
    check(r.getextrema()[1]-r.getextrema()[0]>150,"non-flat original iris pigment")
    im.load()
with Image.open(textures/"imperial_campaign_embroidery.png") as im:
    check(im.size==(512,512) and im.mode=="RGB","compact original campaign embroidery atlas")
    rgb=list(im.getdata());gold_count=sum(r>95 and r>g+15 and g>b+15 for r,g,b in rgb)
    check(1000<gold_count<20000,"restrained actual gold-thread ornament on navy wool")
    plain=im.crop((20,20,245,210))
    check(all(r<65 and b>g>r for r,g,b in plain.getdata()),"plain torso textile island has no hem ornament")
with Image.open(textures/"imperial_workshop_leather.png") as im:
    check(im.size==(512,512) and im.mode=="RGB","compact original workshop leather atlas")
    rgb=list(im.getdata());stitches=sum(r>145 and r>g+25 and g>b+20 for r,g,b in rgb)
    check(200<stitches<12000,"actual stitched leather rather than a flat color")
    check(im.getpixel((192,400))[0]>im.getpixel((380,130))[0],"separate darker utility pocket region")
for n in ["sky_day","foliage-broadleaf","foliage-pine"]:
    with Image.open(textures/f"{n}.png") as im:
        check(im.mode=="RGBA" if n.startswith("foliage") else im.mode=="RGB",n)
        im.verify()
for k in keys[9:]+["character_head"]:
    p=root/"Assets/Resources/Models"/f"{k}.fbx"
    check(p.stat().st_size>10000 and p.read_bytes()[:18]==b"Kaydara FBX Binary",f"native FBX {k}")
for banned in ["Library","Temp","UserSettings","Builds"]:
    check(not (root/banned).exists(),f"no generated private directory {banned}")
builder=(root/"Assets/Editor/DemoProjectBuilder.cs").read_text()
for symbol in ["UniversalRenderPipelineAsset.Create","EditorSceneManager.SaveScene","BuildTarget.WebGL","BuildTarget.Android","BuildTarget.StandaloneWindows64","BuildTarget.StandaloneLinux64"]:
    check(symbol in builder,f"native editor/build entry {symbol}")
boot=(root/"Assets/Scripts/Runtime/DemoBootstrap.cs").read_text()
for symbol in ["DemoWorld","FirstPersonHero","OpenChest","ToRuins","ToTown"]:
    check(symbol in boot,f"demo runtime wiring {symbol}")
imperial=(root/"Assets/Scripts/Runtime/ImperialArt.cs").read_text()
for symbol in ["TailoredMesh","ArchTrim","Mansion","Belfry","LanternPost","Sabre","Helmet"]:
    check(symbol in imperial,f"imperial visual component {symbol}")
shader=(root/"Assets/Resources/Shaders/ImperialCel.shader").read_text()
for symbol in ["UniversalForward","GetMainLight","GetAdditionalLight","MixFog","ShadowCaster","smoothstep"]:
    check(symbol in shader,f"mobile cel shader structural wiring {symbol}")
workflow=(root.parent/".github/workflows/unity-build.yml").read_text()
check("- target: Android" in workflow and "- target: WebGL" not in workflow,"Android-only Unity delivery")
frontier=(root/"Assets/Scripts/Runtime/ImperialFrontier.cs").read_text()
for symbol in ["Forest(","Vault(","ToForest","ToVault","VaultChest","Crystal(","Birch("]:
    check(symbol in frontier,f"frontier geometry/interaction {symbol}")
for symbol in ["DemoArea.Forest","DemoArea.Vault","VaultUnlocked","RecoverAmber","FrontierKill","RealmCombatVisuals.For"]:
    check(symbol in boot,f"frontier progression wiring {symbol}")
hero=(root/"Assets/Scripts/Runtime/FirstPersonHero.cs").read_text()
for symbol in ["SetTactical","ApplyCamera","AimOrigin","attackFinger","moveFinger","lookFinger","OverlapSphere"]:
    check(symbol in hero,f"mobile camera and control wiring {symbol}")
hud=(root/"Assets/Scripts/Runtime/DemoHud.cs").read_text()
for symbol in ["DrawMiniMap","DrawOrb","cooldownRings","CircleContains","DrawWorldCombat"]:
    check(symbol in hud,f"mobile HUD component {symbol}")
# Extract authored button offsets and dimensions; evaluate safe-area layouts
# without pretending this is a native touch or GPU test.
rects=re.findall(r"return new Rect\(width-(\d+),height-(\d+),(\d+),(\d+)\);",hud)
check(len(rects)==12,"six portrait and six compact landscape radial control slots")
for width,height in [(640,360),(844,390),(390,844),(1920,1080),(2048,942),(360,640)]:
    scale=min(width/620,height/360);w=width/scale;h=height/scale
    bounds=[]
    for dx,dy,rw,rh in (rects[:6] if h>w else rects[6:]):
        x=w-int(dx);y=h-int(dy);rw=int(rw);rh=int(rh)
        check(x>=0 and y>=0 and x+rw<=w and y+rh<=h,f"safe-area {width}x{height}")
        check(rw*scale>=40 and rh*scale>=40,f"touch target {width}x{height}")
        check(all(x+rw<=a or a+c<=x or y+rh<=b or b+d<=y for a,b,c,d in bounds),f"no HUD skill overlap {width}x{height}")
        bounds.append((x,y,rw,rh))
rules=(root/"Assets/Scripts/Runtime/RealmRules.cs").read_text()
for symbol in ["Earth","Sky","Water","Underground","Warrior","Mage","Archer","Healer","Tank","Shaman","Duelist","Bonus(","Breath(","CanSwim(","Weight(","CanFly(","ClassStatBonus(","RealmCharacter"]:
    check(symbol in rules,f"kingdom rule {symbol}")
check("publicstaticboolCanCastMagic(RealmClassc)=>c==RealmClass.Mage||c==RealmClass.Healer||c==RealmClass.Shaman;" in re.sub(r"\s+","",rules),"only Mage, Healer and Shaman can cast magic")
for name in ["RealmCreationHud.cs","RealmWings.cs","RealmWorldArt.cs"]:
    check((root/"Assets/Scripts/Runtime"/name).exists(),f"integrated realm asset {name}")
for symbol in ["CreationOpen","CreateCharacter","CapitalArea","Drown","DemoInteraction.Recruit","DemoInteraction.WingMerchant"]:
    check(symbol in boot,f"realm runtime integration {symbol}")
# Ranged presentation now shares the bounded real combat-effect pool rather
# than allocating a per-strike ShowArrow/ShowMagic coroutine. Check the actual
# attack's endpoints, hit result, equipment, element and lifecycle wiring; do
# not reduce this gate to the existence of an unused class or cosmetic symbol.
attack=re.sub(r"\s+","",boot.split("public void Attack(bool magic",1)[1].split("public void EnemyStrike(",1)[0])
for expression,label in [
    ("var ch=Progress.Character;if(ch==null||magic&&!RealmRules.CanCastMagic(ch.Class))return;", "class gate before attack side effects"),
    ("bool ranged=magic||ch.Class==RealmClass.Archer;", "allowed magic or archer ranged rule"),
    ("var visualStart=Hero.AimOrigin+Hero.transform.forward*.45f;", "actual hero aim origin"),
    ("var visualTarget=e.CombatPoint(ranged?visualStart:Hero.AimOrigin);", "actual selected enemy endpoint"),
    ("var visualWeapon=RealmWeaponLook.Key(ch.Class,Progress.EquippedWeapon);", "actual equipped weapon shape"),
    ("if((ranged||dealt>0)&&Application.isPlaying&&isActiveAndEnabled)RealmCombatVisuals.For(transform).Strike(Hero.transform.position+Vector3.up*1.05f,visualStart,visualTarget,element,ranged,magic,critical,visualWeapon,dealt>0);", "guarded real strike with all visual arguments and impact result"),
    ("if(Application.isPlaying&&isActiveAndEnabled)RealmCombatVisuals.For(transform).Heal(Hero.transform.position);", "guarded real heal effect")]:
    check(re.sub(r"\s+","",expression) in attack,f"combat visual integration {label}")
check(attack.index("if(ch==null||magic&&!RealmRules.CanCastMagic(ch.Class))return;")<attack.index("boolranged=")<attack.index("intdealt=e.Hit(damage)"),"physical class guard precedes ranged selection and damage")
check(attack.index("varvisualTarget=")<attack.index("intdealt=e.Hit(damage)")<attack.index("RealmCombatVisuals.For(transform).Strike("),"visual endpoint captured before hit; impact invoked only after actual damage result")
enter=re.sub(r"\s+","",boot.split("void Enter(DemoArea area)",1)[1])
check("varcombatVisuals=GetComponent<RealmCombatVisuals>();if(combatVisuals)combatVisuals.Clear();" in enter,"real area transition clears previously pooled effects")
vfx=re.sub(r"\s+","",(root/"Assets/Scripts/Runtime/RealmCombatVisuals.cs").read_text())
for expression,label in [
    ("public const int Capacity=12;", "bounded pool"),
    ("readonly Slot[] slots=new Slot[Capacity];", "pool storage"),
    ("cursor=(cursor+1)%Capacity;", "reuse rather than allocate per strike"),
    ("arrow=Projectile(false);bolt=Projectile(true);", "shared distinct arrow and rune meshes"),
    ("hitDelay=FlightTime(flight.magnitude,magic);", "shared projectile/impact timing"),
    ("Spawn(magic?bolt:arrow,start,Quaternion.LookRotation(flight,up),col,magic?.78f:.84f,1f,hitDelay,0,target,magic);", "travel mesh uses actual start, target and delay"),
    ("Spawn(burst,target,Quaternion.identity,col,critical?.65f:.45f,critical?1.55f:1.1f,critical?.40f:.29f,hitDelay);", "actual impact uses the same endpoint and delay")]:
    check(re.sub(r"\s+","",expression) in vfx,f"native combat presentation {label}")
check((root/"Assets/Resources/Shaders/CombatInk.shader").exists() and 'Resources.Load<Shader>("Shaders/CombatInk")' in vfx,"real combat shader packaged and loaded")
combat_smoke=(root/"Assets/Editor/RealmCombatSmoke.cs").read_text()
check("RealmCombatSmoke.Verify();" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native combat smoke called before player build")
for symbol in ["RealmCombatVisuals.Projectile(false)","RealmCombatVisuals.Projectile(true)","VerifyPool();","fx.Advance(","hero.Attack(false)","hero.Attack(magic)"]:
    check(symbol in combat_smoke,f"native combat smoke exercises {symbol}")
combat_host=(root/"Tests/CombatVisuals/CombatVisualsSmoke.csproj").read_text()
check("Assets/Scripts/Runtime/RealmCombatVisuals.cs" in combat_host,"host combat tests compile actual production effects")
for symbol in ["ToggleTravel","RefillAir","Air-Time.deltaTime","Swimming","Flying","ApplyCharacter","RealmWings.Create"]:
    check(symbol in hero,f"movement and survival integration {symbol}")
for symbol in ["DrawAtlas","HudAction.Travel","Game.Hero.MaxAir"]:
    check(symbol in hud,f"new mobile interface {symbol}")
campaign=(root/"Assets/Scripts/Runtime/RealmCampaign.cs").read_text()
for symbol in ["Светомир I","Крон-Чернобог","Провал Короля","Небесная Кузня","Затонувший Сенат","Крон-Литейня","Иван Береслав","Сирин","Айгуль Приливная","Кром","SealComplete","Recover(","Discover("]:
    check(symbol in campaign,f"campaign canon and progression {symbol}")
for name in ["RealmDungeonArt.cs","RealmRegionArt.cs"]:
    check((root/"Assets/Scripts/Runtime"/name).exists(),f"authored expansion asset {name}")
for symbol in ["PrepareArea","IsRealmDungeon","RealmRelic","Campaign.Recover","RealmLore.Recruiter","RealmLore.Evidence","ZoneOffset"]:
    check(symbol in boot,f"campaign runtime wiring {symbol}")
for name in ["RealmEconomy.cs","RealmMarketActor.cs","RealmMarketClient.cs","RealmTradeHud.cs"]:
    check((root/"Assets/Scripts/Runtime"/name).exists(),f"economy component {name}")
for symbol in ["LoadEconomy","SaveEconomy","SpawnMarkets","TradeHud","Economy.Advance","AdvanceOffline","RealmReward"]:
    check(symbol in boot,f"economy integration {symbol}")
market=(root/"Assets/Scripts/Runtime/RealmMarketClient.cs").read_text()
for symbol in ["Uri.UriSchemeHttps","redirectLimit=0","request_id","pendingBody","CreateOffer","StockAction","ListingAction"]:
    check(symbol in market,f"mobile market contract {symbol}")
for name in ["economy.py","server.py","test_economy.py","README.md"]:
    check((root/"server"/name).exists(),f"server source {name}")
check((root/"Tests/Domain/RealmEconomySmoke.csproj").exists(),"compiled domain test project present")
for name in ["RealmTowns.cs","MinorTownArt.cs","PlayerCrafting.cs","RealmCraftHud.cs","RealmResourceNode.cs","RealmMainMenu.cs","RealmMobileUpdater.cs"]:
    check((root/"Assets/Scripts/Runtime"/name).exists(),f"0.8 component {name}")
check("Progress.Enlist(c.Origin)" in boot and "Enter(CapitalArea(c.Origin))" in boot,"new hero begins directly in selected capital")
for name in ["Ascend","Descend","MainMenu","ClosePanels"]:
    check(name in hud,f"compact HUD control {name}")
check((root/"Tests/Crafting/CraftingSmoke.csproj").exists(),"compiled crafting test project present")
plugin=root/"Assets/Plugins/Android/RealmUpdater.androidlib"
manifest=(plugin/"src/main/AndroidManifest.xml").read_text()
check('android:exported="false"' in manifest and "REQUEST_INSTALL_PACKAGES" in manifest,"native updater provider not exported")
check((plugin/"src/main/java/com/sealofdepths/updater/RealmUpdater.java").exists(),"native updater source")
avatar=(root/"Assets/Scripts/Runtime/RealmVisualAvatar.cs").read_text()
fauna=(root/"Assets/Scripts/Runtime/RealmFaunaArt.cs").read_text()
for symbol in ["SkinnedMeshRenderer","RightHand","Pose(","boneWeights","bindposes"]:
    check(symbol in avatar,f"continuous humanoid mesh {symbol}")
for name in ["FirstPersonHero","DemoEnemy","DemoWorld","RealmMarketActor","RealmWorldArt"]:
    check("RealmVisualAvatar.Build" in (root/"Assets/Scripts/Runtime"/(name+".cs")).read_text(),f"avatar wiring {name}")
for name in ["wolf","ram","dragon"]:
    check((root/"Assets/Resources/Models"/f"fauna_{name}.fbx").stat().st_size>10000,f"continuous native {name} FBX")
    for suffix in ["albedo","normal","metal","ao"]:
        with Image.open(textures/f"fauna_{name}_{suffix}.png") as im:
            check(max(im.size)<=1024 and min(im.size)>=256,f"fauna {name} {suffix}")
            im.verify()
check((root/"Assets/Resources/Models/realm_avatar_head.fbx").stat().st_size>10000,"native mobile CC0 head")
check("RealmFaunaArt.Build" in (root/"Assets/Scripts/Runtime/DemoEnemy.cs").read_text(),"fauna combat integration")
check("convert_fauna.py" in workflow,"reproducible fauna conversion in Android build")
for key in ["rock_face_01","stone_fire_pit","fern_02","fabric"]:
    for suffix in ["albedo","normal","metal","ao"]:
        with Image.open(textures/f"{key}_{suffix}.png") as im:
            check(max(im.size)<=2048 and min(im.size)>0,f"quality PBR image {key} {suffix}")
            if suffix=="metal":check(im.mode=="RGBA",f"quality roughness alpha {key}")
            if key=="fern_02" and suffix=="albedo":
                check(im.mode=="RGBA" and im.getchannel("A").getextrema()[0]<128,"fern transparent silhouette")
            im.load()
    if key!="fabric":check((root/"Assets/Resources/Models"/f"{key}.fbx").stat().st_size>10000,f"native quality mesh {key}")
for name in ["LivingNature","FlowingWater","SeafloorCaustics"]:
    shader=(root/"Assets/Resources/Shaders"/(name+".shader")).read_text()
    check("UniversalForward" in shader and "_Time.y" in shader,f"animated mobile shader {name}")
environment=(root/"Assets/Scripts/Runtime/RealmEnvironmentArt.cs").read_text()
for symbol in ["ClearAvenues","BuildCover","GardenTree","FountainFlow","Continuous distant rolling landscape","Dungeon","Caustics"]:
    check(symbol in environment,f"quality environment component {symbol}")
for name in ["RealmWorldArt","RealmRegionArt","MinorTownArt","RealmDungeonArt"]:
    check("RealmEnvironmentArt." in (root/"Assets/Scripts/Runtime"/(name+".cs")).read_text(),f"quality environment wiring {name}")
check("VerifyEnvironmentAssets" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native CI geometry budget smoke")
architecture=(root/"Assets/Scripts/Runtime/ImperialArchitecture.cs").read_text()
names=["arch_house_short","arch_house_tall","arch_sky_short","arch_sky_tall","arch_deep_short","arch_deep_tall","arch_marine_short","arch_marine_tall","arch_palace","arch_rotunda","arch_belfry","arch_fortress","arch_citadel","arch_portal","arch_waystone","arch_chest_body","arch_chest_lid"]
for name in names:
    sizes=[]
    for tier in ["","_lod"]:
        model=root/"Assets/Resources/Models"/f"{name}{tier}.fbx"
        check(model.stat().st_size>10000 and model.read_bytes()[:18]==b"Kaydara FBX Binary",f"native architectural {name}{tier}")
        sizes.append(model.stat().st_size)
    check(sizes[1]<sizes[0],f"reduced native architecture LOD {name}")
for symbol in ["LODGroup","BoundsLocal","SetMaterials","Independent grounded building collision","Residence","Palace"]:
    check(symbol in architecture,f"native building integration {symbol}")
for name in ["ImperialArt","MinorTownArt","RealmWorldArt"]:
    check("ImperialArchitecture." in (root/"Assets/Scripts/Runtime"/(name+".cs")).read_text(),f"authored architecture in {name}")
check("VerifyArchitectureAssets" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native architecture tier/collision/material smoke")
check("build_imperial_architecture.py" in workflow,"reproducible architecture asset generator")
for name,symbol in [("RealmWorldArt","ImperialArchitecture.FortressTower"),("RealmRegionArt","ImperialArchitecture.Portal"),("RealmDungeonArt","ImperialArchitecture.Portal"),("DemoWorld","ImperialArchitecture.Chest"),("ImperialFrontier","ImperialArchitecture.Chest"),("DemoWorld","ImperialArchitecture.Waystone")]:
    check(symbol in (root/"Assets/Scripts/Runtime"/(name+".cs")).read_text(),f"native landmark and prop wiring {name} {symbol}")
check("VerifyLandmarkAssets" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native landmark/hinge smoke")
for style in ["adventurer","veteran","scholar","artisan"]:
    face=root/"Assets/Resources/Models"/f"realm_portrait_{style}.fbx"
    check(face.stat().st_size>10000 and face.read_bytes()[:18]==b"Kaydara FBX Binary",f"native detailed portrait {style}")
campaign_face=root/"Assets/Resources/Models/realm_portrait_adventurer_natural.fbx"
check(campaign_face.stat().st_size>10000 and campaign_face.read_bytes()[:18]==b"Kaydara FBX Binary","separate human-proportion campaign portrait, other four unchanged")
with Image.open(textures/"portrait_campaign_complexion.png") as im:
    check(im.size==(1024,1024) and im.mode=="RGB","existing CC0 head-only complexion budget")
    im.verify()
with Image.open(textures/"portrait_campaign_hair_normal.png") as im:
    check(im.size==(512,512) and im.mode=="RGB","compact original strand-direction normal")
    lo,hi=im.getchannel("R").getextrema();check(lo<115 and hi>140 and im.getchannel("B").getextrema()[0]>170,"non-flat bounded strand normal field")
    im.load()
check("RealmMotion.AuthoredWalk" in avatar and "campaignRollPivots" in avatar and "target.RollWeight" in avatar,"authored walking phase and real cached heel/toe pivot")
check("RealmMotion.AdvanceNatural" in avatar and "NaturalLegs" in avatar and "ClearCampaignHands" in avatar,"real human stance and cloth clearance")
check("avatar.AdvanceLocomotion" in (root/"Assets/Scripts/Runtime/FirstPersonHero.cs").read_text() and "avatar.AdvanceLocomotion" in (root/"Assets/Scripts/Runtime/RealmTownActor.cs").read_text(),"actual player and resident visual phase clock")
check("RealmHumanMotionSmoke.Verify" in (root/"Assets/Editor/RealmLivingMotionSmoke.cs").read_text(),"native imported actual planted-foot smoke")
check("build_realm_heads.py" in workflow and "validate_realm_heads.py" in workflow,"reproducible detailed human portraits")
check("VerifyPortraitAssets" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native Unity eye/skin/rig smoke")
check("ImportStandard" in (root/"Assets/Editor/DemoProjectBuilder.cs").read_text(),"retain authored portrait material slots")
slots=(root/"Assets/Scripts/Runtime/RealmCharacterSlots.cs").read_text()
for symbol in ["Count=4","VerifyFileRoundTrip","File.Replace","CandidatesIn","ValidCorpse","Archive","stream.Flush(true)"]:
    check(symbol in slots,f"local save persistence {symbol}")
for name in ["DemoProgress","RealmCampaign","RealmTowns"]:
    source=(root/"Assets/Scripts/Runtime"/(name+".cs")).read_text()
    check("ExportState()" in source and "RestoreState(" in source,f"domain snapshot {name}")
for symbol in ["SaveCharacter","TryLoadSlot","RequestSlot","RestoreEnemies","RestoreAreaObjects","RestoreCorpses","TryRestorePosition"]:
    check(symbol in boot,f"campaign resume {symbol}")
creation=(root/"Assets/Scripts/Runtime/RealmCreationHud.cs").read_text()
for symbol in ["ClassCard","Allocate()","RealmCharacterSlots","НАЧАТЬ · ОСТАТОК АВТО","i<7"]:
    check(symbol in creation,f"available hero class {symbol}")
check((root/"Tests/Saves/CharacterSaveSmoke.csproj").exists(),"compiled save domain test project present")
check("VerifySaveAndCreation" in (root/"Assets/Editor/DemoCiBuilder.cs").read_text(),"native JSON and touch selection smoke")
from validate_authored_humans import verify as verify_authored_humans
checks+=verify_authored_humans(root)
from validate_resident_variants import verify as verify_resident_variants,verify_smith_grip
checks+=verify_resident_variants(root)+verify_smith_grip(root)
print(f"STRUCTURE CHECKS: {checks}/{checks} passed; C# syntax parser={'tree-sitter' if parser else 'basic braces only'}")
print("Unity semantic compilation, Editor tests, player build and GPU rendering NOT executed.")
