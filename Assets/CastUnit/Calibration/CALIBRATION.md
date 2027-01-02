# Surface swatches for District and Action

Drag `Swatches.prefab` next to your object under the light you ship, compare, then remove it. It is not in Resources and nothing references it. Rebuild with **Warsha → Cast → Build calibration swatches**.

Each panel is 30 × 30 × 2 cm with a 12 mm rounded edge, 512 triangles, UVs in metres. Material: stock URP/Lit, instancing on. With UVs in metres, tiling is 1 divided by the size of one tile.

| Swatch | Base colour (sRGB) | Smoothness | Metallic | Normal map | One tile | Tiling |
|---|---|---|---|---|---|---|
| Cotton | #8A8779 | 0.10 | 0 | `Cal_Cotton_N`, 1.0 | 32 mm, 64 threads | 31.25 |
| Denim | #34465F | 0.14 | 0 | `Cal_Denim_N`, 1.1 | 40 mm, 48 threads | 25 |
| Knit | #6B6254 | 0.05 | 0 | `Cal_Knit_N`, 1.0 | 60 mm, 22 wales | 16.7 |
| FauxLeather | #5A2420 | 0.46 | 0 | `Cal_Leather_N`, 1.2 | 90 mm | 11.1 |
| PaintedSteel | #35606B | 0.55 | 0 | none | | |
| BareSteel | #A9ABAD | 0.62 | 1 | none | | |
| Skin | #B98360 | 0.34 | 0 | none | | |
| Grey18 | #777777 | 0.05 | 0 | none | | |

**Import settings.** Normal maps: type Normal map, 256 px, BC7, repeat, trilinear mips, aniso 4, about 85 KB each. `Textures/Tex_Weave_*`: Default type, **sRGB off**, 512 px, BC7; RG normal, B height, A cavity. Only the Cast shader reads those.

**Cost.** One extra texture sample per normal-mapped material, no extra pass or keyword beyond stock `_NORMALMAP`. Individual timings were not measured.

**Reading them.** Thread relief should vanish by about 4 m; if it shimmers, lower the normal strength before the tiling. Cotton must never show a highlight. Painted steel should be the glossiest thing that is not metal. If Grey18 looks coloured, the light is tinted, not your material.
