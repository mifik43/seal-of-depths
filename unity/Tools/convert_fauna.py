"""Reproduce the existing CC0 rigged fauna as native Unity FBX and PBR PNGs.

    blender -b --python-exit-code 1 --python unity/Tools/convert_fauna.py -- godot/assets

Inputs are the checked-in fauna GLBs, not network downloads. Their exact
provenance and project-authored weights are in godot/assets/fauna/LICENSES.md.
FBX re-import validates deformation, skeleton, triangle counts and scale.
Texture derivatives are dielectric; source ORM's R/G retain AO/roughness.
Output remains in the project's existing ignored generated asset locations.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import math
import struct
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LEGS = tuple(
    f"{side}_{part}"
    for side in ("front_left", "front_right", "rear_left", "rear_right")
    for part in ("upper", "lower", "foot")
)
COMMON = ("body", "neck", "head", "tail", "tail_tip")
SPECS = {
    "wolf": (19462, COMMON + LEGS),
    "ram": (19936, COMMON + LEGS),
    "dragon": (
        18984,
        COMMON
        + (
            "tail_end", "wing_left", "wing_left_tip", "arm_left", "leg_left",
            "wing_right", "wing_right_tip", "arm_right", "leg_right",
        ),
    ),
}


def require(condition, label):
    if not condition:
        raise RuntimeError(label)


def glb(path: Path):
    data = path.read_bytes()
    magic, version, declared = struct.unpack_from("<4sII", data)
    require(magic == b"glTF" and version == 2 and declared == len(data), f"Invalid GLB: {path}")
    offset = 12
    chunks = {}
    while offset < len(data):
        size, kind = struct.unpack_from("<II", data, offset)
        offset += 8
        require(offset + size <= len(data) and kind not in chunks, f"Bad GLB chunk: {path}")
        chunks[kind] = data[offset:offset + size]
        offset += size
    doc = json.loads(chunks[0x4E4F534A])
    payload = chunks[0x004E4942]
    require(len(doc["buffers"]) == 1 and "uri" not in doc["buffers"][0], "External GLB buffer forbidden")
    require(all("uri" not in image for image in doc.get("images", [])), "External image forbidden")
    return doc, payload, hashlib.sha256(data).hexdigest()


def validate_source(source: Path, key: str):
    doc, payload, digest = glb(source)
    expected_triangles, expected_bones = SPECS[key]
    require(len(doc.get("skins", [])) == 1, f"{key}: expected one skin")
    skin = doc["skins"][0]
    names = {doc["nodes"][i]["name"] for i in skin["joints"]}
    require(names == set(expected_bones), f"{key}: source skeleton changed: {sorted(names)}")
    require(len(doc["materials"]) == 1, f"{key}: expected one original material")
    primitive = doc["meshes"][0]["primitives"][0]
    require(
        doc["accessors"][primitive["indices"]]["count"] == expected_triangles * 3,
        f"{key}: expected triangle count changed",
    )
    require("JOINTS_0" in primitive["attributes"] and "WEIGHTS_0" in primitive["attributes"],
            f"{key}: no skin attributes")
    require(not doc.get("animations"), f"{key}: source now contains clips; review runtime pose policy")
    return doc, payload, digest


def image_from_texture(doc, payload, texture):
    from PIL import Image

    image = doc["images"][doc["textures"][texture]["source"]]
    require(image.get("mimeType") in ("image/jpeg", "image/png"), "Unexpected embedded texture format")
    view = doc["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    end = start + view["byteLength"]
    require(0 <= start < end <= len(payload), "Invalid image view")
    with Image.open(io.BytesIO(payload[start:end])) as source:
        result = source.convert("RGB")
    require(0 < min(result.size) <= max(result.size) <= 1024, "Image exceeds mobile source texture budget")
    return result


def metadata(path: Path):
    # The same stable GUID convention as Tools/generate_meta.py.
    # Preserve Unity-authored import config if it already exists.
    meta = Path(str(path) + ".meta")
    if meta.exists():
        return
    relative = path.relative_to(ROOT).as_posix()
    guid = hashlib.sha256(("seal-unity-vertical-v1:" + relative).encode()).hexdigest()[:32]
    meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n", encoding="utf-8")


def textures(src: Path):
    from PIL import Image, ImageOps

    out = ROOT / "Assets/Resources/Textures"
    out.mkdir(parents=True, exist_ok=True)
    for key in SPECS:
        doc, payload, digest = validate_source(src / f"{key}.glb", key)
        material = doc["materials"][0]
        pbr = material["pbrMetallicRoughness"]
        albedo = image_from_texture(doc, payload, pbr["baseColorTexture"]["index"])
        normal = image_from_texture(doc, payload, material["normalTexture"]["index"])
        orm = image_from_texture(doc, payload, pbr["metallicRoughnessTexture"]["index"])
        require(max(orm.size) <= 512, f"{key}: packed data map exceeds mobile budget")
        ao = orm.getchannel("R")
        smoothness = ImageOps.invert(orm.getchannel("G"))
        # The source rig explicitly declares metallicFactor=0: animal
        # skin and fur are dielectric. Preserve AO and roughness only.
        zeros = Image.new("L", orm.size, 0)
        metal = Image.merge("RGBA", (zeros, zeros, zeros, smoothness))
        for suffix, img in (
            ("albedo", albedo),
            ("normal", normal),
            ("ao", Image.merge("RGB", (ao, ao, ao))),
            ("metal", metal),
        ):
            target = out / f"fauna_{key}_{suffix}.png"
            img.save(target, optimize=True)
            with Image.open(target) as verified:
                require(verified.size == img.size and verified.mode == img.mode, f"Bad generated image: {target}")
                verified.verify()
            metadata(target)
        print(f"FAUNA TEXTURES {key}: {albedo.size}, ORM {orm.size}, source sha256 {digest}", flush=True)


def clear_scene(bpy):
    bpy.ops.wm.read_factory_settings(use_empty=True)


def inspect(bpy, key, check_deform=False):
    """Blender-side full skin/geometry validation, not a Unity import claim."""
    from mathutils import Vector

    expected_triangles, expected_bones = SPECS[key]
    rigs = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    require(len(rigs) == 1, f"{key}: expected one armature")
    rig = rigs[0]
    # Blender creates a hidden viewport-only Icosphere as each GLTF
    # bone's display widget. It is not input fauna geometry.
    custom_shapes = {bone.custom_shape for bone in rig.pose.bones if bone.custom_shape is not None}
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in custom_shapes]
    require(len(meshes) == 1, f"{key}: expected one continuous skinned mesh")
    mesh = meshes[0]
    names = {b.name for b in rig.data.bones}
    require(set(expected_bones) <= names, f"{key}: missing bone(s) {sorted(set(expected_bones)-names)}")
    require(sum(len(p.vertices) - 2 for p in mesh.data.polygons) == expected_triangles,
            f"{key}: geometric triangle count changed")
    require(any(m.type == "ARMATURE" and m.object == rig for m in mesh.modifiers),
            f"{key}: skin armature modifier lost")
    group_ids = {g.index for g in mesh.vertex_groups if g.name in expected_bones}
    require(len(group_ids) == len(expected_bones), f"{key}: missing skin weights/groups")
    for vertex in mesh.data.vertices:
        weights = [g.weight for g in vertex.groups if g.group in group_ids and g.weight > 1e-5]
        require(1 <= len(weights) <= 4 and abs(sum(weights) - 1.0) < .02,
                f"{key}: invalid vertex skin weights at {vertex.index}")
    bpy.context.view_layer.update()
    corners = [mesh.matrix_world @ Vector(v) for v in mesh.bound_box]
    bounds = tuple(float(max(v[a] for v in corners) - min(v[a] for v in corners)) for a in range(3))
    require(all(math.isfinite(x) and .04 < x < 20.0 for x in bounds), f"{key}: incorrect units/bounds {bounds}")
    if check_deform:
        # Rotate a keyed bone with the *reimported* bind data, and verify
        # that real mesh vertices move. A visible skeleton without skin
        # weights is not sufficient.
        key_bone = "front_left_lower" if key != "dragon" else "wing_left"
        depsgraph = bpy.context.evaluated_depsgraph_get()
        before_obj = mesh.evaluated_get(depsgraph)
        before_mesh = before_obj.to_mesh()
        before = [v.co.copy() for v in before_mesh.vertices]
        before_obj.to_mesh_clear()
        bone = rig.pose.bones[key_bone]
        bone.rotation_mode = "XYZ"
        bone.rotation_euler.x += .37
        bpy.context.view_layer.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        after_obj = mesh.evaluated_get(depsgraph)
        after_mesh = after_obj.to_mesh()
        changed = sum((v.co - before[i]).length > .0001 for i, v in enumerate(after_mesh.vertices))
        after_obj.to_mesh_clear()
        require(changed > 30, f"{key}: reimported bone does not genuinely deform skin")
        bone.rotation_euler.x -= .37
        bpy.context.view_layer.update()
        print(f"FAUNA DEFORMATION {key}: {changed} vertices move", flush=True)
    return bounds


def polish_distal_paw_weights(bpy, key, verify_only=False, rig=None, mesh=None):
    """Repair the existing GLB's pathological distal heat weights.

    Source inspection found paw soles weighted to head/body, so an otherwise
    correct planted-ankle IK still sank into the floor when the torso lowered.
    Only the below-knee geometry near a paw is affected. Distal pads are fully
    foot-weighted, transitioning through lower-leg weights toward the original
    normalized skin at the knee. Bone names, vertices, UV, topology and material
    remain unchanged. FBX reimport verifies the correction survived export.
    """
    if key == "dragon":
        return
    rig = rig if rig is not None else next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    mesh = mesh if mesh is not None else next(o for o in bpy.context.scene.objects if o.type == "MESH" and
                any(m.type == "ARMATURE" and m.object == rig for m in o.modifiers))
    names = ("front_left", "front_right", "rear_left", "rear_right")
    paws = []
    for name in names:
        foot = rig.matrix_world @ rig.data.bones[name + "_foot"].head_local
        knee = rig.matrix_world @ rig.data.bones[name + "_lower"].head_local
        length = knee.z - foot.z
        require(length > .05, f"{key}: paw weights expected upright leg axis")
        paws.append((name, foot, length))
    def planar(a, b):
        return math.hypot(a.x - b.x, a.y - b.y)
    def smooth(x):
        x = max(0., min(1., x))
        return x*x*(3-2*x)
    edited = soles = 0
    for vertex in mesh.data.vertices:
        p = mesh.matrix_world @ vertex.co
        name, foot, length = min(paws, key=lambda row: planar(p, row[1]))
        radius = min(planar(foot, other[1]) for other in paws if other[0] != name)*.92
        if planar(p, foot) > radius or p.z >= foot.z + length*.82:
            continue
        foot_id = mesh.vertex_groups[name + "_foot"].index
        lower_id = mesh.vertex_groups[name + "_lower"].index
        y = (p.z - foot.z)/length
        # Sole & toes are all rigidly tied to the correct paw joint. Raise
        # alpha gradually through hock geometry, preserving upper transitions.
        alpha = 1-smooth((y-.18)/.64)
        foot_strength = 1-smooth((y-.06)/.50)
        weights = {g.group: g.weight for g in vertex.groups if g.weight > 1e-8}
        if y <= .06:
            soles += 1
            if verify_only:
                require(weights.get(foot_id,0) > .985, f"{key}: distal paw not bound to its own joint")
        if verify_only:
            continue
        merged = {g: w*(1-alpha) for g,w in weights.items()}
        merged[foot_id] = merged.get(foot_id,0)+alpha*foot_strength
        merged[lower_id] = merged.get(lower_id,0)+alpha*(1-foot_strength)
        strongest = sorted(((g,w) for g,w in merged.items() if w>1e-6), key=lambda x:(-x[1],x[0]))[:4]
        total = sum(w for _,w in strongest)
        require(total>0, f"{key}: empty distal skin")
        for g in weights:
            mesh.vertex_groups[g].remove([vertex.index])
        for g,w in strongest:
            mesh.vertex_groups[g].add([vertex.index],w/total,"REPLACE")
        edited += 1
    require(soles > 100, f"{key}: insufficient distal paw samples")
    if verify_only:
        print(f"FAUNA PAWS VERIFIED {key}: {soles} sole vertices tied to correct foot after FBX roundtrip", flush=True)
    else:
        print(f"FAUNA PAWS POLISHED {key}: {edited} distal vertices, {soles} exact sole weights", flush=True)


def convert_models(src: Path):
    import bpy

    out = ROOT / "Assets/Resources/Models"
    out.mkdir(parents=True, exist_ok=True)
    for key in SPECS:
        source = src / f"{key}.glb"
        validate_source(source, key)
        clear_scene(bpy)
        bpy.ops.import_scene.gltf(filepath=str(source))
        before = inspect(bpy, key)
        polish_distal_paw_weights(bpy, key)
        inspect(bpy, key)
        target = out / f"fauna_{key}.fbx"
        # FBX deliberately contains only one placeholder material slot;
        # the Unity editor assigns the extracted PBR maps. Do not retain
        # Blender GLTF preview image paths or missing embedded textures.
        for item in bpy.context.scene.objects:
            if item.type == "MESH" and any(m.type == "ARMATURE" for m in item.modifiers):
                item.data.materials.clear()
                item.data.materials.append(bpy.data.materials.new(f"fauna_{key}_PBR_slot"))
        bpy.ops.object.select_all(action="DESELECT")
        # Exclude Blender's viewport-only bone-shape Icosphere. Only
        # the actual skin and its hierarchy enter the native FBX.
        for item in bpy.context.scene.objects:
            if item.type in {"ARMATURE", "EMPTY"} or (item.type == "MESH" and any(m.type == "ARMATURE" for m in item.modifiers)):
                item.select_set(True)
        # Bone roll may be represented as FBX pre/post rotations. Do not
        # bake space transforms or generate leaf bones; Unity's Generic
        # importer preserves the hierarchy and the runtime derives joint
        # axes from the imported rest transforms.
        bpy.ops.export_scene.fbx(
            filepath=str(target),
            use_selection=True,
            object_types={"ARMATURE", "MESH", "EMPTY"},
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=False,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            add_leaf_bones=False,
            use_armature_deform_only=False,
            armature_nodetype="NULL",
            bake_anim=False,
            path_mode="STRIP",
            embed_textures=False,
        )
        with target.open("rb") as f:
            require(f.read(18) == b"Kaydara FBX Binary", f"{key}: not native FBX")
        metadata(target)
        clear_scene(bpy)
        bpy.ops.import_scene.fbx(filepath=str(target), use_anim=False, automatic_bone_orientation=False)
        after = inspect(bpy, key, check_deform=True)
        polish_distal_paw_weights(bpy, key, verify_only=True)
        for a, b in zip(before, after):
            require(abs(a - b) <= max(.015, a * .025), f"{key}: FBX changed round-trip bounds {before} -> {after}")
        print(
            f"FAUNA VERIFIED {key}: {SPECS[key][0]} triangles, {len(SPECS[key][1])} joints, "
            f"{target.stat().st_size} bytes, bounds {tuple(round(x, 3) for x in after)}",
            flush=True,
        )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("assets", type=Path, help="Local godot/assets directory")
    parser.add_argument("--textures-only", action="store_true", help=argparse.SUPPRESS)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
    src = args.assets.resolve() / "fauna"
    require((src / "LICENSES.md").is_file(), "Local fauna provenance document required")
    if args.textures_only:
        textures(src)
        return
    try:
        from PIL import Image  # noqa: F401
    except ImportError:
        # Ubuntu CI's system python3-pil is already installed. Some
        # standalone Blender distributions use a separate Python runtime.
        subprocess.run(["/usr/bin/python3", str(Path(__file__).resolve()),
                        str(args.assets.resolve()), "--textures-only"], check=True)
    else:
        textures(src)
    convert_models(src)
    print("FAUNA CONVERSION: 3/3 rigs and 12/12 PBR images verified; Unity native import not executed.", flush=True)


if __name__ == "__main__":
    main()
