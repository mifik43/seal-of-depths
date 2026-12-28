import bpy, sys, os
from pathlib import Path
src=Path(sys.argv[sys.argv.index('--')+1]);out=Path(sys.argv[sys.argv.index('--')+2]); cap=int(sys.argv[sys.argv.index('--')+3])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(src))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in objects:
 n=sum(len(v.vertices)-2 for v in o.data.polygons)
 if n>cap:
  bpy.context.view_layer.objects.active=o
  m=o.modifiers.new('Mobile geometry reduction','DECIMATE');m.ratio=cap/n
  bpy.ops.object.modifier_apply(modifier=m.name)
  print('decimated',o.name,n,sum(len(v.vertices)-2 for v in o.data.polygons))
out.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.gltf(filepath=str(out), export_format='GLTF_SEPARATE', export_texcoords=True, export_normals=True, export_materials='EXPORT', export_image_format='AUTO', export_apply=True)
