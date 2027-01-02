# Performance budget

## Target

60 fps (16.7 ms) at 1920x1080, Medium quality (the default), on a GTX 1660 SUPER class GPU.

**That GPU has not been tested.** All numbers below come from an i5-12400F with an RTX 4060 Ti, uncapped,
D3D11. The budgets leave margin for a card we assume is 2.5 to 3 times slower. Someone must still check on real
hardware.

| Whole scene, measured on the RTX 4060 Ti machine | Limit | Worst now, with `DistrictBatching` |
|---|---|---|
| GPU frame time | 4.0 ms | 2.4 ms (Ferry) |
| CPU main thread | 6.0 ms | 4.6 ms (Ferry) |
| Draw calls, all passes | 5000 worst view, 3000 typical | 4580 (Ferry) |
| SetPass calls | 300 | 270 (Ferry) |
| Triangles, all passes | 6 M | 2.0 M (Ferry, Customs yard) |

## Where the time goes

"All passes" matters: one visible object is drawn up to three times or more (normals prepass for SSAO, colour,
and each shadow cascade it touches within 50 m).

Crossing view, 3613 visible renderers before any work: 2280 were vehicle parts (about 140 per car), 1242 were
district boxes. Cars, not buildings, were the main cause of the draw calls.

Cost of adding things to the Crossing view (1.50 ms GPU, 2.65 ms main thread without them):

| Added | GPU | Main thread | Render thread |
|---|---|---|---|
| 16 objects of 20k triangles | +0.04 ms | +0.1 ms | 0 |
| 16 objects of 50k triangles | +0.09 ms | 0 | 0 |
| 16 objects of 100k triangles | +0.36 ms | +0.1 ms | 0 |
| 16 cars of 50k triangles in 10 renderers each | +0.14 ms | +0.1 ms | +0.1 ms |
| 16 cars of 50k triangles in 30 renderers each | +0.12 ms | +0.2 ms | +0.2 ms |
| 16 cars of 50k triangles in 70 renderers each | +0.30 ms | +0.4 ms | +0.7 ms |
| 8 shadowed spot lights | 0 | +0.1 ms | 0 |
| 48 unshadowed point lights | +0.34 ms | +0.2 ms | +0.1 ms |
| 8 full-screen transparent Lit layers | +0.87 ms | 0 | 0 |
| 32 full-screen transparent Lit layers | +3.2 ms | 0 | 0 |

Differences under about 0.1 ms are noise. What follows from this:

1. Renderer count matters more than triangle count. Join parts that never move relative to each other.
2. Transparent layers close to the camera cost most: about 0.1 ms each here, so perhaps 0.3 ms each on the target.
3. Triangles are cheap up to about 50k per car. Use them for shape, not for hidden parts.

## Budgets per asset

| Asset | Near triangles | Mid | Far | Renderers near / mid / far | Materials | Textures |
|---|---|---|---|---|---|---|
| Vehicle | 50k | 12k | 2k | 25 / 12 / 1 | 1 body + 1 glass, plus plates and lamps | 2048 base, 1024 surface |
| Gun in hand | 20k | none | none | 6 (body, slide, magazine, trigger, sight) | 1 | 1024 base, 512 surface |
| Dropped or carried gun | 3k | none | none | 1 | same as in hand | shared |
| Building | 15k | 3k | 300 | 6 / 3 / 1 | 4, shared across buildings | tiling 1024 |
| Street prop (bin, stall, lamp) | 3k | 800 | culled | 2 / 1 / 0 | 1, shared atlas | 1024 atlas |
| Small prop under 0.3 m | 500 | culled | culled | 1 | shared atlas | atlas |
| Main character | 40k | 12k | 4k | 3 / 2 / 1 | 3 | 2048 head, 2048 body |
| Passer-by, guard | 15k | 6k | 2k | 2 / 1 / 1 | 2 | 1024 |

Vehicles and characters follow from the measurements above. Gun, building and prop rows are estimates from the same
per-renderer and per-triangle costs, not separate tests. Today Seif, Gomaa and Hesham in `Cast.prefab` are 78k to 93k
triangles each, with no `LODGroup`. The six `Film/People` characters are 88k to 98k near and 9k far.

First Blender vehicles and guns, measured in a scratch copy on top of this branch: draw calls at the Crossing went from
7262 to 2500 with the new cars alone, and to 1563 with `DistrictBatching` as well.

## Rules

- **LODs.** Everything above 2k triangles that can be seen beyond 20 m needs an `LODGroup`. The PC tier uses LOD bias 2,
  so a switch value acts as half of what it says.
- **Textures.** Power of two, mipmaps on, BC7 (High Quality) or BC1, never uncompressed. Linear (sRGB off) for surface and
  normal maps. Read/Write off. Total streamed textures on screen under 800 MB, so 6 GB cards keep room.
- **Meshes.** Read/Write off, unless the mesh should be merged by `DistrictBatching` (see below). No cameras, lights,
  animation or blend shapes imported on rigid models.
- **Materials.** Share them. URP Lit, so the SRP Batcher works. Never use `renderer.material` in the game; it makes a copy.
- **Sun shadows.** Turn off casting for glass, interiors, plates, lamp lenses, and anything under 0.15 m.
- **Lights with shadows.** At most 4 visible at once. The test above shows lamps over mostly empty road; a lamp over a
  crowd costs more. Muzzle flash: no shadows, range at most 10 m, one light, reused.
- **Lights without shadows.** At most 32 in view.
- **Particles.** At most 4 full-screen transparent layers at once, including windscreen and smoke. Muzzle smoke: under
  12 particles per shot, Unlit, gone in 0.6 s. At most 200 live particles from shooting.
- **Shooting code.** No `Instantiate`, `Destroy`, `new Material`, `GetComponent` or LINQ per shot. Make tracers, cases,
  holes and flashes once and reuse them. Ring sizes: 24 tracers, 32 cases, 64 holes.
- **Sounds.** Shots and impacts: mono, 44.1 kHz or lower, Decompress On Load, ADPCM, under 1.5 s, at most 16 voices.
  Loops and ambience: Vorbis, Compressed In Memory. Music: Vorbis, Streaming.

## DistrictBatching

`Assets/DistrictUnit/Scripts/DistrictBatching.cs` goes on the District root. Add one line in
`DistrictPrefabBuilder.BuildDistrict`, after `var audio = root.AddComponent<DistrictAudio>();`, then rebuild the prefab:

```csharp
root.AddComponent<DistrictBatching>();
```

At load it joins still, opaque meshes per material and 48 m cell, and the fixed parts of every vehicle template per
material and hinge. Colliders, names and sockets are untouched, and LOD distances stay the same.

Left alone on purpose: names starting with `Pry_`, `GateLeaf`, `Crowbar_`, `MooringRope`, `Barrier`, `Glass_` or `Window_`;
`NileWater`, `RearGlass`, `BrakeL`, `BrakeR`; anything transparent; anything with a script, Animator or Rigidbody, and all its
children; and meshes with Read/Write off.

For new art this means:

- Street props with **Read/Write on** are joined for you, also inside an `LODGroup`. With it off, each one stays its own draw.
- If a new object moves, give it a script, or parent it outside `Geometry`. Otherwise its picture stays behind when it moves.
- Blender vehicles already made of few parts, with Read/Write off, pass through unchanged. That is fine.
