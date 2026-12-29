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
save_rgb(Image.open(src/"real/sky_day.webp"),out/"sky_day.png")
for name in ["foliage-broadleaf","foliage-pine"]:
    Image.open(src/f"{name}.webp").convert("RGBA").save(out/f"{name}.png",optimize=True)
# Unpack the original single-material CC0 models. PBR metallic-roughness
# uses G roughness and B metallic in glTF; AO uses R of separate/packed map.
for model in ["rock_07","wine_barrel_01","wooden_crate_01","gothic_statue","tree_stump_01","large_castle_door"]:
    data=(src/"scanned"/f"{model}.glb").read_bytes()
    length,typ=struct.unpack_from("<II",data,12)
    doc=json.loads(data[20:20+length]); offset=20+length
    bin_len,bin_type=struct.unpack_from("<II",data,offset); blob=data[offset+8:offset+8+bin_len]
    def img(tex):
        image=doc["images"][doc["textures"][tex]["source"]]
        view=doc["bufferViews"][image["bufferView"]]
        return Image.open(io.BytesIO(blob[view.get("byteOffset",0):view.get("byteOffset",0)+view["byteLength"]])).convert("RGB")
    mat=doc["materials"][0]; pbr=mat["pbrMetallicRoughness"]
    save_rgb(img(pbr["baseColorTexture"]["index"]),out/f"{model}_albedo.png")
    save_rgb(img(mat["normalTexture"]["index"]),out/f"{model}_normal.png")
    mr=img(pbr["metallicRoughnessTexture"]["index"])
    if "occlusionTexture" in mat:
        ao=img(mat["occlusionTexture"]["index"]).getchannel("R").resize(mr.size)
    else:ao=Image.new("L",mr.size,255)
    pack(Image.merge("RGB",(ao,mr.getchannel("G"),mr.getchannel("B"))),model)
print("Repacked",len(list(out.glob("*.png"))),"Unity textures")
