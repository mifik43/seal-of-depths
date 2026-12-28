"""Blender background import and native Unity FBX export of CC0 glTF props.
Run: blender -b --python Tools/convert_models.py -- /path/to/godot/assets
"""
import bpy, sys
from pathlib import Path
src=Path(sys.argv[-1]).resolve()/"scanned"
out=Path(__file__).resolve().parents[1]/"Assets/Resources/Models"
out.mkdir(parents=True,exist_ok=True)
for key in ["rock_07","wine_barrel_01","wooden_crate_01","gothic_statue"]:
    bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.gltf(filepath=str(src/f"{key}.glb"))
    # Native FBX geometry only. Unity editor assigns the extracted URP PBR
    # maps instead of importing Blender-specific material nodes.
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=str(out/f"{key}.fbx"),use_selection=True,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,add_leaf_bones=False,path_mode="STRIP")
    print("Exported",key)
