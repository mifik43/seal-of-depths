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
