# Realism pass: what is new, where it comes from, how to rebuild

Branch `phase4/realism`. Names, colliders, sockets, hinges, missions and controls are unchanged; only what is drawn and heard changed.

## Sources

Everything below is CC0. Nothing in this pass needs a credit line, but the authors deserve one.

| Material | Origin | Used for |
|---|---|---|
| Surface scans: asphalt_02, blue/red_plaster_weathered, yellow_plaster, damaged_plaster, worn_plaster_wall, concrete_tiles_02, concrete_wall_004, concrete_wall_008, dirty_concrete, corrugated_iron_02, worn_corrugated_iron, gravel_road, road_damaged_clean, large_sandstone_blocks_01, metal_grate_rusty, red_brick_03, rusty_metal_shutter, rusty_painted_metal, wood_planks_grey | [Poly Haven](https://polyhaven.com) | `District/surfaces.py` |
| 1911, Walther PPQ, AK-47, Mossberg shots | "The Free Firearm Sound Library", Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney, on [OpenGameArt](https://opengameart.org/content/the-free-firearm-sound-library) | `Guns/sounds.py` |
| Four body blows (hit14, 26, 27, 30) | "37 hits/punches", Independent.nu, on [OpenGameArt](https://opengameart.org/content/37-hitspunches) | `Guns/sounds.py` |
| Skins, hair, brows, lashes, eyes, teeth, twelve garments, six pairs of shoes | [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks.html), Data Collection AB, Joel Palmius, Jonas Hauquier | `Cast/people.py` |
| Fisherman sweater, long full skirt, female suit | Margaret Toigo, MakeHuman packs shirts01, skirts01, suits01 | `Cast/people.py` |
| Polo shirt, newsboy cap, glasses frame | namuhekam, jujube, spamrakuen, MakeHuman packs shirts01, hats01, glasses01 | `Cast/people.py` |

Vehicles, guns, rounds, windows, balconies, shutters, lamps, stalls, palms and all other objects were modelled for this project by the scripts here. Shapes
follow public photographs of the types; badges and markings are invented. The seven head scans are untouched.

## Rebuild

Playing and building the game needs none of this. Blender 4.5 LTS, Python 3.12+ with `numpy scipy pillow moderngl`.

| What | Command | Then in Unity |
|---|---|---|
| Vehicles | `blender -b -P Vehicles/cars.py -- Sedan Taxi Pickup Van Coach` | rebuild the District prefab |
| Street and building parts | `blender -b -P District/street.py` | same |
| Street surfaces | `python District/surfaces.py <scans>` | same |
| Far facades | `blender -b -P District/facade.py -- <scans>` | same |
| Guns and rounds | `blender -b -P Guns/guns.py`, `python Guns/fx.py` | **Tools → Harameya → Build Firearms** |
| Shots and impacts | `python Guns/sounds.py <folder with both libraries>` | same |
| People | `python Cast/people.py textures <packs>`, then `python Cast/people.py <packs>` | **Warsha → Cast → Build Cast.prefab** |

`python Cast/people_preview.py out.png Reporter Vendor --face` shows the written files without Unity.

## How it fits together

- `DistrictVehicleSkin` dresses each vehicle template after `DistrictVehicleBuilder` made its sockets and colliders. Three LOD steps.
- `DistrictStreetSkin` does the same for the street: a box named `Wood_Crate` becomes a crate of that size, and apartment blocks get cut openings. Large cubes get
  texture coordinates in metres, so scans are never stretched.
- `DistrictBatching` joins all of it per block and material while the level loads. Meshes of the two street kits therefore stay readable.
- `Ballistics.cs` draws the shot. Damage is still the instant ray in `Equipment.cs`; the bullet you see only decides when the impact is seen and heard.
- People share one material, `Mat_Tailored`. `UV0.z` picks a layer: 1–15 garments, 16 eyes and teeth, 17–22 skin, 23–45 faces, 64 and up hair.
