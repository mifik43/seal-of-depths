"""Repack pre-existing authorized CC0 materials for Unity URP.
Usage: python Tools/prepare_textures.py /path/to/godot/assets
Does not download any assets. Existing attribution is retained in NOTICE.md.
"""
import io, json, struct, sys
from pathlib import Path
from PIL import Image, ImageOps

src=Path(sys.argv[1]).resolve()
out=Path(__file__).resolve().parents[1]/"Assets/Resources/Textures"
out.mkdir(parents=True,exist_ok=True)
def save_rgb(im,path):
    im.convert("RGB").save(path,optimize=True)
def pack(arm,key):
    arm=arm.convert("RGB")
    ao,rough,metal=arm.split()
    smooth=ImageOps.invert(rough)
    m=Image.merge("RGBA",(metal,metal,metal,smooth))
    m.save(out/f"{key}_metal.png",optimize=True)
    save_rgb(Image.merge("RGB",(ao,ao,ao)),out/f"{key}_ao.png")
for key in ["wall","plaster","oak","cobble","forest","trail","bark","tile","slate"]:
    p=src/"real"
    save_rgb(Image.open(p/f"{key}_diff.webp"),out/f"{key}_albedo.png")
    save_rgb(Image.open(p/f"{key}_normal.webp"),out/f"{key}_normal.png")
    pack(Image.open(p/f"{key}_arm.webp"),key)
# The Earth-capital homes use a separate painterly finish. Leave the old
# CC0 plaster/slate used by every other scene byte-for-byte unchanged.
from build_earth_home_surfaces import generate as generate_earth_home_surfaces
generate_earth_home_surfaces(src/"real"/"plaster_diff.webp",out)
# Original directional hair pigment, shared by all sculpted portraits.
from build_portrait_hair_detail import generate as generate_portrait_hair_detail
generate_portrait_hair_detail(out)
from build_portrait_iris import generate as generate_portrait_iris
generate_portrait_iris(out)
from build_campaign_embroidery import generate as generate_campaign_embroidery
generate_campaign_embroidery(out)
from build_workshop_leather import generate as generate_workshop_leather
generate_workshop_leather(out)
# The province has actual short grass, not the forest-floor leaf scatter.
# Reuse the repository's existing ambientCG Ground037 maps (MATERIALS-CC0.md).
save_rgb(Image.open(src/"terrain-grass.webp").resize((512,512),Image.Resampling.LANCZOS),out/"province_meadow_albedo.png")
save_rgb(Image.open(src/"normal-grass.webp").resize((512,512),Image.Resampling.LANCZOS),out/"province_meadow_normal.png")
save_rgb(Image.open(src/"real/sky_day.webp"),out/"sky_day.png")
for name in ["foliage-broadleaf","foliage-pine"]:
    Image.open(src/f"{name}.webp").convert("RGBA").save(out/f"{name}.png",optimize=True)
# Unpack the original single-material CC0 models. PBR metallic-roughness
# uses G roughness and B metallic in glTF; AO uses R of separate/packed map.
for model in ["rock_07","wine_barrel_01","wooden_crate_01","gothic_statue","tree_stump_01","large_castle_door","rock_face_01","stone_fire_pit","fern_02"]:
    data=(src/"scanned"/f"{model}.glb").read_bytes()
    length,typ=struct.unpack_from("<II",data,12)
    doc=json.loads(data[20:20+length]); offset=20+length
    bin_len,bin_type=struct.unpack_from("<II",data,offset); blob=data[offset+8:offset+8+bin_len]
    def img(tex):
        image=doc["images"][doc["textures"][tex]["source"]]
        view=doc["bufferViews"][image["bufferView"]]
        return Image.open(io.BytesIO(blob[view.get("byteOffset",0):view.get("byteOffset",0)+view["byteLength"]])).copy()
    mat=doc["materials"][0]; pbr=mat["pbrMetallicRoughness"]
    base=img(pbr["baseColorTexture"]["index"])
    if model=="fern_02":base.convert("RGBA").save(out/f"{model}_albedo.png",optimize=True)
    else:save_rgb(base,out/f"{model}_albedo.png")
    save_rgb(img(mat["normalTexture"]["index"]),out/f"{model}_normal.png")
    mr=img(pbr["metallicRoughnessTexture"]["index"]).convert("RGB")
    if "occlusionTexture" in mat:
        ao=img(mat["occlusionTexture"]["index"]).getchannel("R").resize(mr.size)
    else:ao=Image.new("L",mr.size,255)
    pack(Image.merge("RGB",(ao,mr.getchannel("G"),mr.getchannel("B"))),model)
# Cloth texture already exists in the project; monotone cloth detail
# preserves each uniform's authored color palette, with actual roughness.
fabric=Image.open(src/"material-cloth-v1.webp").convert("L")
fabric=ImageOps.autocontrast(fabric,cutoff=2).point(lambda x: int(145+x*.40))
save_rgb(fabric,out/"fabric_albedo.png")
save_rgb(Image.open(src/"normal-cloth-v1.webp"),out/"fabric_normal.png")
rough=Image.open(src/"roughness-cloth.webp").convert("L").resize(fabric.size)
ao=Image.new("L",fabric.size,240);metal=Image.new("L",fabric.size,0)
pack(Image.merge("RGB",(ao,rough,metal)),"fabric")
print("Repacked",len(list(out.glob("*.png"))),"Unity textures")

# Reuse original project inventory artwork, not third-party screenshots.
# Each asset is cropped from the existing transparent 0.21 atlases, so
# Unity's mobile HUD and item cells share the same visual language.
web=Path(__file__).resolve().parents[2]/"web"
for atlas,cols,rows,names in [
    ("items",3,3,["health","mana","herbs","ore","sword","armor","crystal","jewel","gold"]),
    ("equipment",4,4,["hammer","axe","waraxe","staff","bow","orb","plate","robe","hide","vest","medal","amulet","compass","sun","elixir","arcane"]),
    ("remedies",3,1,["tonic","cloth","cleanse"]),
]:
    image=Image.open(web/f"dungeon-{atlas}-v1.webp").convert("RGBA")
    for idx,name in enumerate(names):
        x=idx%cols;y=idx//cols
        cell=image.crop((x*image.width//cols,y*image.height//rows,(x+1)*image.width//cols,(y+1)*image.height//rows))
        cell.thumbnail((128,128),Image.Resampling.LANCZOS)
        cell.save(out/f"ui_item_{name}.png",optimize=True)
# Complete local economy icon family, generated reproducibly from original drawings.
from prepare_inventory_art import generate as generate_inventory_art
generate_inventory_art(out)

# Restore existing browser CC0 head-only pigment and original strand surface for one portrait.
from build_portrait_complexion import build as build_portrait_complexion
build_portrait_complexion()
