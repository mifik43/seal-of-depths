"""Blender background import and native Unity FBX export of CC0 glTF props.
Run: blender -b --python Tools/convert_models.py -- /path/to/godot/assets
"""
import bpy, sys
from pathlib import Path
src=Path(sys.argv[-1]).resolve()/"scanned"
out=Path(__file__).resolve().parents[1]/"Assets/Resources/Models"
out.mkdir(parents=True,exist_ok=True)
for key in ["rock_07","wine_barrel_01","wooden_crate_01","gothic_statue","tree_stump_01","large_castle_door","rock_face_01","stone_fire_pit","fern_02"]:
    bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.gltf(filepath=str(src/f"{key}.glb"))
    if key=="fern_02":
        # The source contains four variations side by side. Export only
        # one plant centered at its original local origin; runtime rotates it.
        meshes=sorted((o for o in bpy.context.scene.objects if o.type=="MESH"),key=lambda o:o.name)
        for obj in bpy.context.scene.objects:obj.select_set(False)
        meshes[0].select_set(True);bpy.context.view_layer.objects.active=meshes[0]
    # Native FBX geometry only. Unity editor assigns the extracted URP PBR
    # maps instead of importing Blender-specific material nodes.
    if key!="fern_02":bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=str(out/f"{key}.fbx"),use_selection=True,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
    print("Exported",key)

# Existing CC0 MakeHuman head, scaled at runtime using renderer bounds.
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
head_path=str(src.parent/"character-head-hm08.obj")
if hasattr(bpy.ops.wm,"obj_import"): bpy.ops.wm.obj_import(filepath=head_path,forward_axis="NEGATIVE_Z",up_axis="Y")
else: bpy.ops.import_scene.obj(filepath=head_path,axis_forward="-Z",axis_up="Y")
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(out/"character_head.fbx"),use_selection=True,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
print("Exported CC0 human head")
# Mobile anatomy: a reproducible decimation of the same CC0 human head.
for obj in list(bpy.context.selected_objects):
    if obj.type=="MESH":
        bpy.context.view_layer.objects.active=obj
        mod=obj.modifiers.new("Mobile anatomical detail","DECIMATE")
        mod.ratio=min(1.,1450/max(1,sum(len(poly.vertices)-2 for poly in obj.data.polygons)))
        bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(out/"realm_avatar_head.fbx"),use_selection=True,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
print("Exported mobile anatomical CC0 head")
