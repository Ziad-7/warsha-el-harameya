# Sources and licences · Cast, Phase 3

| Material | Origin | Licence | Where |
|---|---|---|---|
| Base human mesh, default skeleton and weights, body and face morph targets | [MakeHuman](https://github.com/makehumancommunity/makehuman), commit `a8bc2d54ff0ac92e78ff71431b1023eda42bf482` | CC0 1.0. The dedication is in the header of `base.obj`; the full text is in `vendor/makehuman/LICENSE.ASSETS.md` | `ArtSource/Cast/vendor/makehuman` |
| Seven scanned heads (`Data/Heads/*.wshd.bytes`, `Face_Seif.png`, `Face_Gomaa.png`) | Team Warsha, made with Meshy 6 Lite | CC BY 4.0, see the root `CREDITS.md` | Unchanged, byte for byte |
| Clothing, shoes, hands, throat, crowd faces, arms, rig, poses, shader | Written for this project (`ArtSource/Cast/*.py`, `Assets/CastUnit`) | Same as the project | |
| Cloth, denim and skin normal maps, Foley | Existing Phase 2 project assets | Unchanged | `Assets/CastUnit/Textures`, `Audio` |

Authoring tools, none of them shipped or needed by Unity or the player: Python, NumPy and SciPy (BSD), moderngl (MIT), Pillow (MIT-CMU), fast-simplification (MIT).

Suggested line for the root `CREDITS.md`, which this branch does not own:

> Character anatomy is based on the MakeHuman base mesh, released under CC0 1.0 by the MakeHuman team.
