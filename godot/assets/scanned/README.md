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
