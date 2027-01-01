# Blender workflow

Blender 4.5 LTS. Every script runs without a window; every result can be opened and edited.

| File | What it does |
|---|---|
| `drape.py` | Hangs each garment on its own body with the cloth solver, keeps the movement in `drape/*.npz` |
| `props.py` → `Watch.blend`, `Bag.blend`, `Cuffs.blend` | Close-up props with live modifiers, then FBX and baked maps into `Assets/CastUnit/Props` |
| `hero.py` → `Hero_Gomaa.blend` | One finished man: body, clothes, hands, scanned head, 53 bones, weights. Frame 1 bind, 10 standing, 20 seated, 30 arms raised |
| `examples.py` → `examples/` | Taxi door, shop shutter, gas bottle: starting points for District and Action. Not shipped |
| `kit.py` | The shared helpers: bevelled boxes, sweeps, turned parts, thread, paint, unwrap, bake, export |

Edits made by hand in `Hero_Gomaa.blend` do not flow back. Put a lasting change in `tailor.py`; `seat()` is an example of sculpted volume written as code.

## Making a vehicle part or street object

1. Work in metres. Pivot where the object turns or stands. `blender -b -P props.py -- Watch` shows a complete run.
2. Give sheet metal and boards real thickness (`solid`), then a bevel: 0.5 mm on a watch, 3–6 mm on a car door, 15–25 mm on plaster.
3. Separate what is separate: a strip, a hinge and its screws each catch light.
4. `material(name, colour, worn colour, rough, metal, wear)` puts the worn colour on edges and dirt in corners. Keep `wear` under 0.5; above that, flat leather and paint turn blotchy.
5. `finish()` joins, unwraps and bakes `_Base` (sRGB) and `_Surface` (linear: metallic R, occlusion G, smoothness A, as URP/Lit expects).
6. `export()` writes FBX for Unity with **Bake Axis Conversion** on, materials off, normals imported.

Two traps we met: a mesh exported with several material slots shows only the first part in Unity when one material is assigned, so `finish()` keeps one slot. Blender draws back faces and Unity does not, so `finish()` turns every closed piece outwards.
