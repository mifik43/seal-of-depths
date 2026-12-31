# Assets and rights

Seal of Depths Unity vertical slice: original project source and procedural
world geometry authored independently for this user's RPG. The NPC, sword,
house layouts, arch, chest, tree branches and quest text are original
procedural designs. No commercial game assets, music, characters or code.

Photogrammetric surfaces and models reused from the authorized Godot RPG
checkout are Poly Haven, [CC0 1.0](https://polyhaven.com/license).
This project deliberately converts the existing local assets rather than
fetching protected materials. Original documentation is included below.

Textures converted from WebP to PNG. OpenGL normals are imported as Unity
Normal Maps. RGB-packed ARM has been repacked as URP metallic RGB with
smoothness alpha (1–roughness) plus a separate AO map. Sky is the existing
CC0 Kloppenheim panorama. Two original alpha-cut leaf atlases are preserved
as authored in the existing RPG project.

Six environmental FBX meshes are original CC0 Poly Haven props from the existing repository,
converted using Blender from their embedded glTF meshes. No asset license
or authorship is claimed by this project for these assets.

The provincial meadow uses the existing Godot `terrain-grass.webp` / `normal-grass.webp` maps from ambientCG [Ground037](https://ambientcg.com/view?id=Ground037), CC0 1.0; see `godot/assets/MATERIALS-CC0.md`. These are converted locally at 512px for Unity, with no external downloads. The layered grass geometry, colors and grain heads are original procedural art.

The model of Arina uses the previously adapted MakeHuman hm08 CC0 head/neck (Data Collection AB, Joel Palmius and Jonas Hauquier, 2020); see godot/assets/CHARACTER-ASSET-CC0.md. The additional stump and castle doorway use the already documented Poly Haven models.

## Existing material source documentation
# Photogrammetric world surfaces
Source: [Poly Haven](https://polyhaven.com/license), CC0 1.0. All original 1K JPEGs retrieved via official asset API, checked against published MD5, downsampled to 768px color/normal and 512px AO-roughness-metallic. No game textures reused.

- [medieval_blocks_02](https://polyhaven.com/a/medieval_blocks_02) — MD5 color `b758641035e82800e3139c41a21831c0`, normal `3a4b7f7b812347c27eb58e0637003b97`, ARM `9566fee95f1fc9e4cb275e387353e598`.
- [worn_mossy_plasterwall](https://polyhaven.com/a/worn_mossy_plasterwall) — MD5 color `f396a70667b8b383a7ebc207a6344481`, normal `d9c20e0db2c6ef279e4afb3010d8d999`, ARM `bd06801ec064754bbb5d7db0bcc46b3e`.
- [roof_slates_03](https://polyhaven.com/a/roof_slates_03) — MD5 color `b416c53d9720ff8b057631ccc6331bf3`, normal `bc28f302d4f9345ba462e19436aed93a`, ARM `3a24a4e9ac51277bcd7423f46c5bb689`.
- [clay_roof_tiles_03](https://polyhaven.com/a/clay_roof_tiles_03) — MD5 color `3600516ecf26b60a8d46dabe2007a7ba`, normal `61b471769ef1f72674d1647ff08cc87b`, ARM `c93203da05b1d1671877b1e97fdb10fb`.
- [forest_floor](https://polyhaven.com/a/forest_floor) — MD5 color `d67f308e4b8be6a65989e8dc76ec40fe`, normal `7cb480d082527766acdf3b6c8cba50f4`, ARM `85b0c5f36a11f981dc7e6256bc23161a`.
- [muddy_tracks](https://polyhaven.com/a/muddy_tracks) — MD5 color `a0d904939720504810f60377c6463deb`, normal `73598ec70cab540080a0521ac839435d`, ARM `013434bc7166a9bc9bb50693da9b3667`.
- [bark_brown_01](https://polyhaven.com/a/bark_brown_01) — MD5 color `b6d5dcde10b7cd1b36d70cd33a34724a`, normal `8ae9907be7ce562c11aab619615d30d4`, ARM `8a9f4eac0bf3165ae2901c1509c7d3e2`.
- [mossy_cobblestone](https://polyhaven.com/a/mossy_cobblestone) — MD5 color `e400e051cac040e67d759dbd9a51ca3d`, normal `3bcd336a29c8eb273b8d54e8953eb5f3`, ARM `8db2351fa887ec044b696c98436ab9a1`.
- [medieval_wood](https://polyhaven.com/a/medieval_wood) — MD5 color `6c464ccb8e5dc5b1ab1b93c05dcc4a8c`, normal `f392a90a1e5155b0cfdc0c9534275594`, ARM `f556e1bff61e9889ad77f6d8a4d69ca0`.

## Real sky panoramas
The 2K WebP backgrounds are derived from official CC0 tone-mapped equirectangular photos; day/dusk/night are blended by in-game time in a lightweight sky shader.
- [Kloppenheim 03 pure sky](https://polyhaven.com/a/kloppenheim_03_puresky) — MD5 `05c8325777aa95286a57370ca0dd9b65`.
- [Kloppenheim 06 pure sky](https://polyhaven.com/a/kloppenheim_06_puresky) — MD5 `958a8792cecb20d602dab110ebc23e06`.
- [Kloppenheim 02 pure sky](https://polyhaven.com/a/kloppenheim_02_puresky) — MD5 `8b52a7ae1836960ec85e2ad50451b7c7`.

## Native high-quality displacement
Original 1K JPG height maps from the same five CC0 material sets, verified against provider MD5 and resized to 512px lossless WebP. Parallax occlusion mapping is opt-in via the Forward+ Vulkan profile; no triplanar or browser materials use it, and it does not change collision geometry.
- medieval_blocks_02: `7b1cbccb24e0424c9bfaec5d36e807e9`
- mossy_cobblestone: `2a5920ac5ac0ca964b46cbd9a24e3413`
- medieval_wood: `8418a74968b546c3d9022b27c77f9563`
- roof_slates_03: `b63d99508f6e18bd282e32dade8e0478`
- clay_roof_tiles_03: `7f11efea5ffecc8925dd5716875b1b77`

## Existing model source documentation

# Poly Haven CC0 environment models

Source: [Poly Haven asset license](https://polyhaven.com/license), CC0 1.0 Universal.
Official metadata and source files were retrieved from api.polyhaven.com and dl.polyhaven.org. Each downloaded source file was checked against the MD5 published by the Poly Haven API. Assets are original Poly Haven content, not copied from commercial games.

| Asset | Artist credited by Poly Haven | Source glTF MD5 |
|---|---|---|
| [modular_fort_01](https://polyhaven.com/a/modular_fort_01) | Rico Cilliers | `340e7883860599c6b17ab73a893ff9b3` |
| [large_castle_door](https://polyhaven.com/a/large_castle_door) | Tina | `40c7debfb0e9f51826b294d642bc0bfe` |
| [wine_barrel_01](https://polyhaven.com/a/wine_barrel_01) | James Ray Cock | `5397e6d959dd3ef20d1fc14436d0eb70` |
| [rock_face_01](https://polyhaven.com/a/rock_face_01) | Dario Barresi | `b4855bc7e841a17a94332561a9b301c0` |
| [rock_07](https://polyhaven.com/a/rock_07) | Jenelle van Heerden | `2bdb563c126a9d284e60e94951759e2f` |
| [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01) | James Ray Cock | `33df4d2ae00186d4b64e878466c9e22e` |
| [tree_stump_01](https://polyhaven.com/a/tree_stump_01) | Rob Tuytel | `fedfc620634a8dbaf6345413b13abe1a` |
| [stone_fire_pit](https://polyhaven.com/a/stone_fire_pit) | Sebastian Platen | `f3a23e45ee66802ccc7a5462a9371ae3` |

## Optimizations
- Selected four modular fort components; reset placement while retaining geometry and UVs.
- Reduced rock face, boulder, stump and large barrel body mesh in Blender (UV/material preserved; near geometry budgets 6,500 / 4,500 / 6,500 / 5,116 triangles respectively).
- Embedded original base-color, OpenGL normal and packed AO/roughness/metallic maps. Textures compressed to 768px for props, 1,024px for large architecture. Original material factors retained.
- Retained Godot automatic mesh LODs. Existing game collision and pathfinding are independent from decorative meshes.

Reproduction: retrieve the official 1K glTF file and its includes using the API files endpoint into <source_dir>/<asset_id>. Run `blender -b --python tooling/prepare_scanned_mesh.py -- <input.gltf> <source_dir>/optimized/<asset_id>/<asset_id>.gltf <triangle_cap>` for the four listed reduced models; then `python tooling/pack_scanned_meshes.py <source_dir>`.

## 0.17 additions
The official glTF includes were individually checked against the Poly Haven API MD5. Statue geometry reduced to 8,500 triangles; four real fern variants and the wooden lantern preserve their source geometry.
- [Gothic statue](https://polyhaven.com/a/gothic_statue), source MD5 `4fb49ae8f4278a0f5f1c7ca89a416f69`.
- [Wooden lantern](https://polyhaven.com/a/wooden_lantern_01), original asset and materials from file API.
- [Fern](https://polyhaven.com/a/fern_02), source MD5 `cf276874d37bfb73c299504a6b355b77`.
All three CC0 1.0; original embedded PBR maps. No new gameplay collision.

## 0.54 authored residents and motion

Gurt the smith and the Earth road watch use independently morphed [MakeHuman](https://github.com/makehumancommunity/makehuman) CC0 system anatomy, targets and selected age/hair maps pinned to `a8bc2d54ff0ac92e78ff71431b1023eda42bf482`; original Russian imperial fantasy wardrobe, texture detailing and rig adaptations. Exact source and asset checksums are recorded under `Assets/Resources/AuthoredHumans/resident-variants-provenance.json` and `resident-variants-manifest.json`.

Walking adapted from **Open Motion Project, ACCAD / The Ohio State University** ([source](https://accad.osu.edu/research/motion-lab/mocap-system-and-data), [Creative Commons Attribution 3.0 Unported](https://creativecommons.org/licenses/by/3.0/)). Male1_B3_Walk.bvh (SHA-256 `5acbd06ab7f5f0dcaa5b70c1caeba3e972e1472050ab92f9b8846ac1c8cd034e`), Female1_B03_Walk1.bvh (SHA-256 `10acc687217a734ed2cb06e4f8d8e842a86a0f5f6946c03db7a93f07eba5edd3`), 30 Hz source. Modifications: FK from BVH, select measured same-leg cycles frames 47–80 and 91–129, align travel, normalize by traveled distance, remove small phase seam drift and marker alignment offsets, retarget pelvis/torso/neck/arm/leg curves to canonical rig, enforce geometric heel/toe support and fit measured arm path to costume width. Only derived compact curves are redistributed. Capture assets are not music, no audio was introduced.

Ivor, the existing Earth capital wood-armour specialist, uses an independently sculpted CC0 MakeHuman body and original apron, beard and skin detailing. The same attributed Open Motion Project male walk is retargeted to his own proportions; no new capture or audio is redistributed. Exact source, texture and mesh provenance is in `Assets/Resources/AuthoredHumans/ivor-provenance.json` and `ivor-manifest.json`.

Yaromir, the existing Earth capital carpenter, uses a separately morphed MakeHuman CC0 body, original russet waistcoat, tailored linen sleeves, canvas apron and original hair texture details. The attributed Open Motion Project male walk is retargeted to his own proportions; exact source and runtime checksums are recorded under `Assets/Resources/AuthoredHumans/yaromir-provenance.json` and `yaromir-manifest.json`.

Ruta, the existing Earth capital leatherworker, uses independently morphed MakeHuman CC0 mature female anatomy and original slate-blue blouse, leather apron, pleated skirt, patterned kerchief and complexion. The attributed Open Motion Project female walk is retargeted to her own proportions; source and runtime checksums are recorded under `Assets/Resources/AuthoredHumans/ruta-provenance.json` and `ruta-manifest.json`.

Marta, the existing Earth capital baker, uses an independently sculpted CC0 MakeHuman female body, original red patterned dress, ivory flour-dusted apron and embroidered kerchief. The attributed Open Motion Project female walk is retargeted to her own body. Source and runtime checksums are recorded under `Assets/Resources/AuthoredHumans/marta-provenance.json` and `marta-manifest.json`.
