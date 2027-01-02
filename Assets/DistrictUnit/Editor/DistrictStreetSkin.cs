#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Turns the block-out of the district into streets: every plain box or cylinder that stands for a thing gets the modelled thing
    /// (ArtSource/District/street.py), and every apartment block gets real window openings, shutters, balcony doors and an entrance.
    /// Names, transforms and colliders stay, so walking, cover, sounds and missions do not change; only what is drawn does.
    /// Runs on the finished geometry, before the prefab is saved.
    /// </summary>
    public static class DistrictStreetSkin
    {
        const string Dir = "Assets/DistrictUnit/Meshes/Street";
        static Dictionary<string, Mesh> kit; static readonly Dictionary<string, Material> kitMat = new(); static readonly Dictionary<string, Mesh> made = new();
        static DistrictMaterialLib mats; static System.Random rng;

        enum Free { None = 0, X = 1, Y = 2, Z = 4 }
        sealed class Swap { public string mesh; public Vector3 size; public Free free; public bool faces; }
        static Swap S(string m, float x, float y, float z, Free free = Free.None, bool faces = false) => new() { mesh = m, size = new(x, y, z), free = free, faces = faces };

        // Object name (or its start, with *) to kit part and the size that part was modelled for. A free axis keeps its modelled size.
        static readonly (string name, Swap to)[] Swaps =
        {
            ("BalconySlab", S("BalconySlab", 3.8f, .18f, 1.4f, Free.Y, true)), ("UpperBalcony", S("BalconySlab", 3.8f, .18f, 1.4f, Free.Y, true)), ("BalconyRail", S("BalconyRail", 3.8f, .95f, .05f, Free.Z)), ("UpperBalcRail", S("BalconyRail", 3.8f, .95f, .05f, Free.Z)),
            ("Steel_ACUnit", S("AC", .82f, .56f, .42f, Free.Z, true)), ("WaterTank", S("WaterTank", 1, 1, 1)), ("RoofWaterTank", S("WaterTank", 1, 1, 1)), ("DishBowl", S("Dish", 1, 1, 1, Free.Y)),
            ("Bollard", S("Bollard", .24f, .84f, .24f)), ("Steel_TrashBin", S("Bin", .56f, .92f, .56f)), ("Wood_CrateBox", S("Crate", 1.12f, .30f, 1.42f)), ("Wood_Pallet", S("Pallet", 1.4f, .16f, 1.2f)),
            ("Wood_Crate", S("CrateBig", 1.5f, .9f, 1.2f)), ("Wood_BackCrate*", S("CrateBig", 1.5f, .9f, 1.2f)), ("Wood_SpilledCrate", S("Crate", 1.12f, .30f, 1.42f)),
            ("Wood_Counter", S("Counter", 3.2f, 1, .78f)), ("Wood_ShopCounter", S("Counter", 3.2f, 1, .78f)), ("Wood_WaitBench", S("Bench", 2.2f, .56f, .58f)),
            ("FlourSack*", S("Sack", .74f, .68f, .54f)), ("SugarSack*", S("Sack", .74f, .68f, .54f)), ("OilDrum", S("Barrel", 1, 1.06f, 1)),
            ("Steel_Pole", S("LampPole", .18f, 7.2f, .18f, Free.X | Free.Z)), ("Steel_Arm", S("LampArm", .12f, .12f, 2.1f, Free.X | Free.Y)),
        };

        public static void Apply(Transform geometry, DistrictMaterialLib lib)
        {
            if (!File.Exists($"{Dir}/Building.fbx") || !File.Exists($"{Dir}/Street.fbx")) { Debug.LogWarning("[DistrictStreetSkin] kits missing"); return; }
            mats = lib; rng = new System.Random(2006); made.Clear(); kit = new();
            foreach (var k in new[] { "Building", "Street" }) { kitMat[k] = Lit(k); foreach (var m in Meshes($"{Dir}/{k}.fbx")) { kit[m.Key] = m.Value; kitOf[m.Value] = k; } }

            foreach (var t in Named(geometry, "ApartmentBlock")) Apartment(t);
            foreach (var t in Named(geometry, "InfillBldg")) Warehouse(t);
            foreach (var t in Named(geometry, "NilePalm")) { foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) Strip(r); var palm = Add(t, "Palm", new(0, 4.2f, 0), rng.Next(360)); palm.transform.localScale = Vector3.one * (.9f + .2f * (float)rng.NextDouble()); var plain = Add(t, "Palm_Low", palm.transform.localPosition, palm.transform.localEulerAngles.y); plain.transform.localScale = palm.transform.localScale; var l = t.gameObject.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(.42f, new Renderer[] { palm }), new LOD(.02f, new Renderer[] { plain }) }); l.RecalculateBounds(); }
            foreach (var t in Named(geometry, "Head")) if (t.parent.name == "StreetLamp") { Add(t.parent, "LampHead", new(0, 6.98f, 2.0f), 0); t.localPosition = new(0, 6.915f, 2.07f); t.localScale = new(.24f, .02f, .46f); }
            foreach (var r in geometry.GetComponentsInChildren<MeshRenderer>(true).ToArray()) if (r) One(r);
            foreach (var r in geometry.GetComponentsInChildren<MeshRenderer>(true)) Metric(r);
            StoreBoxes(geometry);
            Debug.Log($"[DistrictStreetSkin] renderers {geometry.GetComponentsInChildren<MeshRenderer>(true).Length}");
        }

        /// <summary>A few finished pieces as small prefabs, for sets that do not load the district (the title screen).</summary>
        public static void SavePieces(Transform geometry, Transform vehicles)
        {
            const string dir = "Assets/DistrictUnit/Resources/Film/Set"; Directory.CreateDirectory(dir);
            void Save(Transform t, string name)
            {
                var c = Object.Instantiate(t.gameObject); c.name = name; c.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); c.SetActive(true);
                foreach (var x in c.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(x); foreach (var x in c.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(x); foreach (var x in c.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(x);
                PrefabUtility.SaveAsPrefabAsset(c, $"{dir}/{name}.prefab"); Object.DestroyImmediate(c);
            }
            var blocks = Named(geometry, "ApartmentBlock").Where(b => Children(b, "Steel_Shutter")[0].localPosition.z > 0).ToArray(); for (int i = 0; i < 4; i++) Save(blocks[i * 2 + 1], "Block" + i);
            Save(Named(geometry, "StreetLamp")[0], "Lamp"); foreach (Transform v in vehicles) if (v.name is "TaxiModel" or "SedanModel") Save(v, v.name[..^5]);
        }

        static readonly Dictionary<Mesh, string> kitOf = new();
        static Transform[] Named(Transform root, string n) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == n).ToArray();
        static void Strip(Renderer r) { var f = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r); if (f) Object.DestroyImmediate(f); }
        static MeshRenderer Add(Transform parent, string mesh, Vector3 at, float yaw, bool shadow = true) => Add(parent, mesh, kit[mesh], kitMat[kitOf[kit[mesh]]], at, yaw, shadow);
        static MeshRenderer Add(Transform parent, string name, Mesh mesh, Material m, Vector3 at, float yaw, bool shadow = true)
        {
            var g = new GameObject("Real_" + name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            g.GetComponent<MeshFilter>().sharedMesh = mesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
        }

        static void One(MeshRenderer r)
        {
            string n = r.name; var t = r.transform; var mat = r.sharedMaterial ? r.sharedMaterial.name : "";
            if (n.StartsWith("Real_")) return;
            if ((n == "Steel_Pole" || n == "Steel_Arm") && t.parent.name != "StreetLamp") return;
            if (n is "Laundry" or "RoofLaundry") { Replace(r, S(mat.Contains("Blue") ? "Laundry_trousers" : mat.Contains("Terra") ? "Laundry_towel" : "Laundry_shirt", .55f, .72f, .05f, Free.Z)); return; }
            if (n == "ProduceLoad") { float h = t.localScale.y; var c = r.sharedMaterial.color; Color.RGBToHSV(c, out var hue, out var sat, out _); Replace(r, S(hue < .06f || hue > .9f ? "HeapTomato" : hue < .14f ? "HeapOrange" : hue < .45f ? "HeapGreens" : "HeapEggplant", 1.02f, .18f, 1.32f, Free.Y)); return; }
            if (n == "Steel_DyeBarrel") { Replace(r, S(mat.Contains("Rust") ? "BarrelRust" : "Barrel", 1, 1.06f, 1)); return; }
            if (n == "Steel_Container") { Replace(r, null, Container(), r.sharedMaterial); return; }
            if (n is "Awning" or "FrontAwning")
            {
                bool stall = t.parent.name.StartsWith("Stall_"); var s = t.localScale;
                if (stall) { float side = Mathf.Sign(-t.localPosition.x); var sw = mat.Contains("Blue") ? S("Canopy", s.z, 1, s.x, Free.Y) : S("Awning", 4, 1, 1.7f, Free.Y); if (mat.Contains("Blue")) sw = S("Canopy", 1, 1, 1, Free.Y); Turned(r, sw, side > 0 ? -90 : 90); }
                else Replace(r, S("Awning", 4, .12f, 1.7f, Free.Y, true));
                return;
            }
            if (n == "Wood_Table" && t.localScale.x > 3)
            {
                // one long stall: three trestle tables side by side, the collider stays whole
                for (int i = -1; i <= 1; i++) { var g = Add(t, "Table", new(0, 0, i / 3f), 90); g.transform.localScale = new(1f / 3 / 2.0f, 1 / .9f, 1 / .99f); }
                Strip(r); return;
            }
            foreach (var (name, to) in Swaps) if (name[^1] == '*' ? n.StartsWith(name[..^1]) : n == name) { Replace(r, to); return; }
        }

        static void Replace(MeshRenderer r, Swap s, Mesh own = null, Material mat = null)
        {
            var t = r.transform; bool back = s != null && s.faces && t.localPosition.z < 0; Vector3 was = t.localScale, k = Vector3.one;
            if (s != null) { k = new(1 / s.size.x, 1 / s.size.y, 1 / s.size.z); if ((s.free & Free.X) != 0) k.x = 1 / was.x; if ((s.free & Free.Y) != 0) k.y = 1 / was.y; if ((s.free & Free.Z) != 0) k.z = 1 / was.z; } else k = new(1 / 6.1f, 1 / 2.6f, 1 / 2.45f);
            if (s?.mesh == "Dish") k.y = was.x / was.y;
            var q = Add(t, s?.mesh ?? "Container", own ? own : kit[s.mesh], mat ? mat : kitMat[kitOf[kit[s.mesh]]], Vector3.zero, back ? 180 : 0, r.shadowCastingMode != ShadowCastingMode.Off); q.transform.localScale = k; Inherit(r, q);
        }
        static void Turned(MeshRenderer r, Swap s, float yaw)
        {
            var t = r.transform; var was = t.localScale; var q = Add(t, s.mesh, Vector3.zero, yaw); q.transform.localScale = new(1 / s.size.x, 1 / was.y, 1 / s.size.z); Inherit(r, q);
        }
        /// <summary>The new part takes the place of the old one in its LOD levels.</summary>
        static void Inherit(MeshRenderer old, MeshRenderer now)
        {
            var g = old.GetComponentInParent<LODGroup>(true); if (g) { var l = g.GetLODs(); for (int i = 0; i < l.Length; i++) for (int j = 0; j < l[i].renderers.Length; j++) if (l[i].renderers[j] == old) l[i].renderers[j] = now; g.SetLODs(l); }
            Strip(old);
        }

        // Metres covered by one repeat of each scan.
        static readonly Dictionary<string, float> Tile = new()
        {
            ["pavement_slab"] = 2.6f, ["mud_gravel"] = 7, ["concrete_industrial"] = 3.6f, ["concrete_unfinished"] = 3, ["plaster_cream"] = 4, ["plaster_ochre"] = 4, ["plaster_sage"] = 4, ["plaster_terracotta"] = 4, ["redbrick_raw"] = 1.9f, ["stone_quay"] = 3.2f,
            ["corrugated_steel"] = 2.6f, ["corrugated_roof_soft"] = 2.6f, ["wood_crates"] = 1.5f, ["wood_slat_crate"] = 1.2f, ["catwalk_grate"] = 1.2f, ["market_terrazzo"] = 2.4f, ["tile_shopfloor"] = 2.4f, ["curb_egypt"] = 2.0f
        };

        /// <summary>A stretched cube smears its texture. The same cube gets coordinates in metres, and its material loses the per-object tiling.</summary>
        static void Metric(MeshRenderer r)
        {
            var f = r.GetComponent<MeshFilter>(); var m = r.sharedMaterial; if (!f || !f.sharedMesh || f.sharedMesh.name != "Cube" || !m) return; string id = Tile.Keys.FirstOrDefault(k => m.name.StartsWith($"Mat_{k}_")); if (id == null) return;
            var s = r.transform.lossyScale; s = new(Mathf.Round(Mathf.Abs(s.x) * 20) / 20, Mathf.Round(Mathf.Abs(s.y) * 20) / 20, Mathf.Round(Mathf.Abs(s.z) * 20) / 20); string name = $"{s.x:0.##}x{s.y:0.##}x{s.z:0.##}@{Tile[id]:0.#}"; var tint = m.GetColor("_BaseColor");
            r.sharedMaterial = mats.Surface(id, Vector2.one, tint == Color.white ? null : tint, m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : .9f); f.sharedMesh = Cube(name, s / Tile[id]);
        }
        static Mesh Cube(string name, Vector3 k)
        {
            if (made.TryGetValue(name, out var done)) return done; List<Vector3> v = new(), n = new(); List<Vector2> u = new(); List<int> t = new();
            foreach (var (o, x, y, a, b) in new[] { (Vector3.forward, Vector3.left, Vector3.up, k.x, k.y), (Vector3.back, Vector3.right, Vector3.up, k.x, k.y), (Vector3.right, Vector3.forward, Vector3.up, k.z, k.y), (Vector3.left, Vector3.back, Vector3.up, k.z, k.y), (Vector3.up, Vector3.right, Vector3.forward, k.x, k.z), (Vector3.down, Vector3.left, Vector3.forward, k.x, k.z) })
            {
                int q = v.Count; v.AddRange(new[] { (o - x - y) * .5f, (o + x - y) * .5f, (o + x + y) * .5f, (o - x + y) * .5f }); for (int i = 0; i < 4; i++) n.Add(o); u.AddRange(new Vector2[] { new(0, 0), new(a, 0), new(a, b), new(0, b) }); t.AddRange(new[] { q, q + 2, q + 1, q, q + 3, q + 2 });
            }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); boxes.Add(m); made[name] = m; return m;
        }
        static readonly List<Mesh> boxes = new();
        /// <summary>All the metric cubes live in one file, rewritten in a fixed order so a rebuild gives the same file.</summary>
        static void StoreBoxes(Transform geometry)
        {
            string p = Dir + "/Boxes.asset"; boxes.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); var old = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().ToDictionary(m => m.name); var use = new Dictionary<Mesh, Mesh>(); bool first = !File.Exists(p);
            foreach (var m in boxes) { if (old.Remove(m.name, out var had)) { Refill(m, had); use[m] = had; } else { if (first) { AssetDatabase.CreateAsset(m, p); first = false; } else AssetDatabase.AddObjectToAsset(m, p); use[m] = m; } }
            foreach (var m in old.Values) Object.DestroyImmediate(m, true);
            foreach (var f in geometry.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && use.TryGetValue(f.sharedMesh, out var now)) f.sharedMesh = now;
            boxes.Clear();
        }

        // ---------------------------------------------------------------- buildings

        readonly struct Hole { public readonly float x, y, w, h; public Hole(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; } }

        static void Apartment(Transform g)
        {
            var facade = g.Find("Facade"); var size = facade.localScale; float w = size.x, h = size.y, d = size.z; var shutters = Children(g, "Steel_Shutter"); float sign = Mathf.Sign(shutters[0].localPosition.z); int floors = Mathf.RoundToInt(h / 3.4f), id = Mathf.Abs(Mathf.RoundToInt(g.position.x / 9.5f) * 3 + (g.position.z < -110 ? 0 : 1));
            var front = new GameObject("Front").transform; front.SetParent(g, false); front.localRotation = Quaternion.Euler(0, sign > 0 ? 0 : 180, 0);
            List<Renderer> near = new(), far = new();
            void Both(string mesh, Vector3 at, float yaw, bool shadow = true) { near.Add(Add(front, mesh, at, yaw, shadow)); far.Add(Add(front, mesh + "_Low", at, yaw, shadow)); }
            void Every(Renderer r) { near.Add(r); far.Add(r); }
            var lit = mats.EmissiveMat("Mat_CurtainWarm", new Color(0.92f, 0.74f, 0.48f), 0.75f); var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            void Glow(float x, float y, float hw, float hh, float z, double chance) { if (rng.NextDouble() > chance) return; var q = Add(front, "Glow", quad, lit, new(x, y + hh * .5f, z), 180, false); q.transform.localScale = new(hw - .12f, hh - .12f, 1); Every(q); }

            var slabs = Children(g, "BalconySlab").Select(s => new Vector2(s.localPosition.x * sign, s.localPosition.y)).ToList(); var acs = Children(g, "Steel_ACUnit").Select(s => new Vector2(s.localPosition.x * sign, s.localPosition.y)).ToList();
            List<Hole> f = new(), b = new(), side = new(); float z = d * .5f; string open = id % 2 == 0 ? "WinA" : "WinB";
            f.Add(new(0, .15f, 1.60f, 2.60f)); Every(Add(front, "Entrance", new(0, .15f, z), 0));
            foreach (var s in shutters) Every(Add(front, "ShopFrame", new(s.localPosition.x * sign, 1.55f, z), 0));
            near.Add(Add(front, "Meter", new(1.35f, 1.65f, z), 0));
            for (int i = 1; i < floors; i++)
            {
                float y = i * 3.4f; f.Add(new(0, y + 1.0f, 1.40f, 1.20f)); Both("WinC", new(0, y + 1.0f, z), 0); Glow(0, y + 1.0f, 1.4f, 1.2f, z - .145f, .30);
                foreach (float x in new[] { -.26f * w, .26f * w })
                {
                    if (slabs.Any(s => Mathf.Abs(s.x - x) < .6f && Mathf.Abs(s.y - y) < .3f)) { f.Add(new(x, y + .09f, 1.30f, 2.25f)); Both("BalconyDoor", new(x, y + .09f, z), 0); Glow(x, y + .80f, 1.3f, 1.4f, z - .145f, .28); }
                    else { f.Add(new(x, y + .95f, 1.10f, 1.35f)); Both(open, new(x, y + .95f, z), 0); if (open == "WinA") Glow(x, y + .95f, 1.1f, 1.35f, z - .145f, .28); }
                    float o = Mathf.Sign(x) * w * .435f; if (acs.Any(a => Mathf.Abs(a.x - o) < 1.3f && Mathf.Abs(a.y - y - 1) < 1.3f)) continue;
                    f.Add(new(o, y + .95f, 1.10f, 1.35f)); Both("WinB", new(o, y + .95f, z), 0);
                }
                foreach (float x in new[] { -.36f * w, -.12f * w, .12f * w, .36f * w }) { b.Add(new(x, y + 1.0f, 1.40f, 1.20f)); Every(Add(front, "WinC_Low", new(x, y + 1.0f, -z), 180)); }
                foreach (float x in new[] { -.25f * d, .25f * d }) { side.Add(new(x, y + .95f, 1.10f, 1.35f)); Every(Add(front, "WinB_Low", new(w * .5f, y + .95f, -x), 90)); Every(Add(front, "WinB_Low", new(-w * .5f, y + .95f, x), 270)); }
            }
            string[] paints = { "plaster_ochre", "plaster_cream", "plaster_terracotta", "plaster_sage", "plaster_cream", "concrete_unfinished", "redbrick_raw" };
            string key = $"Wall_{w:0}x{d:0}x{h * 10:0}_{Tile[paints[id % paints.Length]]:0.#}_" + string.Concat(f.Select(q => q.w > 1.35f ? 'c' : q.h > 2 ? 'd' : 'w')) + "_" + Hash(f);
            Every(Add(front, "Walls", Wall(key, w, h, d, new[] { f, side, b, side }, Enumerable.Range(1, floors - 1).Select(i => i * 3.4f - .03f).ToArray(), Tile[paints[id % paints.Length]]), mats.Surface(paints[id % paints.Length], Vector2.one), Vector3.zero, 0));
            Strip(facade.GetComponent<MeshRenderer>());

            foreach (var p in Children(g, "Steel_DrainPipe")) { var at = p.localPosition; for (float y = 1.7f; y < h; y += 3.4f) near.Add(Add(g, "Pipe", new(at.x, y, at.z), sign > 0 ? 0 : 180)); Strip(p.GetComponent<MeshRenderer>()); }
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r && !r.name.StartsWith("Real_")) { if (r.name is "Parapet" or "Steel_Shutter" or "BalconySlab" or "Awning" or "WaterTank" or "Unfin_Col" or "Unfin_BrickStub" or "AntennaMast") Every(r); else near.Add(r); }
            foreach (var r in Children(g, "BalconyRail")) { var low = Add(r, "BalconyRail_Low", Vector3.zero, 0); low.transform.localScale = new(1 / 3.8f, 1 / .95f, 1 / r.localScale.z); far.Add(low); }
            // Bias 2: detail to about 45 m, the plain version as far as it can be seen.
            var lod = g.GetComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.78f, near.ToArray()), new LOD(.012f, far.ToArray()) }); lod.RecalculateBounds();

            // life at the foot of the wall, tight against it
            for (int i = 0; i < 3; i++)
            {
                float x = new[] { -.43f, -.09f, .43f }[i] * w; double k = rng.NextDouble(); if (k < .30) continue;
                void Foot(string m, float dx, float y, float dz, float yaw) => near.Add(Add(front, m, new(x + dx, y + .09f, z + dz), yaw));
                if (k < .52) { Foot("Chair", 0, .44f, .42f, 190 + rng.Next(40)); Foot("CrateBig", .72f, .45f, .34f, 0); near[^1].transform.localScale = new(.42f, .62f, .42f); near[^1].transform.localPosition += Vector3.down * .17f; }
                else if (k < .76) { Foot("Gas", 0, .32f, .24f, 20); Foot("Gas", .36f, .32f, .22f, 140); }
                else { Foot("Sack", 0, .33f, .34f, 8); Foot("Sack", .62f, .33f, .32f, -12); }
            }
            lod.SetLODs(new[] { new LOD(.78f, near.ToArray()), new LOD(.012f, far.ToArray()) }); lod.RecalculateBounds();
        }

        static void Warehouse(Transform g)
        {
            var walls = g.Find("Walls"); var size = walls.localScale; float w = size.x, h = size.y, d = size.z; var old = walls.GetComponent<MeshRenderer>(); var all = new List<Renderer>();
            List<Hole> Row(float len) { var l = new List<Hole>(); int n = Mathf.Max(2, Mathf.FloorToInt(len / 4.5f)); for (int i = 0; i < n; i++) l.Add(new((i + .5f - n * .5f) * len / n, h - 2.1f, 1.40f, 1.20f)); return l; }
            List<Hole> a = Row(w), s = Row(d); var at = new Vector3(0, 0, 0);
            foreach (var q in a) { all.Add(Add(g, "WinC_Low", new(q.x, q.y, d * .5f), 0)); all.Add(Add(g, "WinC_Low", new(-q.x, q.y, -d * .5f), 180)); }
            foreach (var q in s) { all.Add(Add(g, "WinC_Low", new(w * .5f, q.y, -q.x), 90)); all.Add(Add(g, "WinC_Low", new(-w * .5f, q.y, q.x), 270)); }
            var m = old.sharedMaterial.name; string surface = m.Contains("brick") ? "redbrick_raw" : m.Contains("ochre") ? "plaster_ochre" : m.Contains("terra") ? "plaster_terracotta" : m.Contains("sage") ? "plaster_sage" : m.Contains("cream") ? "plaster_cream" : "concrete_unfinished"; var mat = mats.Surface(surface, Vector2.one);
            all.Add(Add(g, "Walls", Wall($"Store_{w:0}x{d:0}x{h * 10:0}", w, h, d, new[] { a, s, a, s }, new[] { h - 2.75f }, Tile[surface]), mat, Vector3.zero, 0)); Strip(old);
            var par = g.Find("Parapet"); if (par) par.GetComponent<MeshRenderer>().sharedMaterial = mat;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (!all.Contains(r)) all.Add(r);
            var lod = g.GetComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.02f, all.ToArray()) }); lod.RecalculateBounds();
        }

        static List<Transform> Children(Transform g, string n) { var l = new List<Transform>(); foreach (Transform c in g) if (c.name == n) l.Add(c); return l; }
        static string Hash(List<Hole> l) { uint h = 2166136261; foreach (var q in l) foreach (float v in new[] { q.x, q.y, q.w }) h = (h ^ (uint)Mathf.RoundToInt(v * 50 + 5000)) * 16777619; return h.ToString("x8"); }

        /// <summary>Four walls with cut openings, reveals and string courses; texture coordinates are metres / 4 so the plaster keeps one scale everywhere.</summary>
        static Mesh Wall(string name, float w, float h, float d, List<Hole>[] holes, float[] courses, float M = 4)
        {
            if (made.TryGetValue(name, out var done)) return done;
            List<Vector3> v = new(), n = new(); List<Vector2> u = new(); List<int> t = new(); float shift = 0;
            void Quad(Vector3 o, Vector3 x, Vector3 y, Vector2 uv, float ux, float uy)
            {
                int b = v.Count; var k = Vector3.Cross(y, x).normalized; v.AddRange(new[] { o, o + x, o + x + y, o + y }); for (int i = 0; i < 4; i++) n.Add(k); u.AddRange(new[] { uv, uv + new Vector2(ux, 0), uv + new Vector2(ux, uy), uv + new Vector2(0, uy) }); t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            for (int f = 0; f < 4; f++)
            {
                // seen from outside: right along `x`, outward `z`
                var z = Quaternion.Euler(0, 90 * f, 0) * Vector3.forward; var x = Quaternion.Euler(0, 90 * f, 0) * Vector3.right; float len = f % 2 == 0 ? w : d, dep = f % 2 == 0 ? d * .5f : w * .5f; var c = z * dep;
                var xs = new SortedSet<float> { -len * .5f, len * .5f }; var ys = new SortedSet<float> { 0, h }; foreach (var q in holes[f]) { xs.Add(q.x - q.w * .5f); xs.Add(q.x + q.w * .5f); ys.Add(q.y); ys.Add(q.y + q.h); }
                var X = xs.ToArray(); var Y = ys.ToArray();
                void Face(float x0, float x1, float y0, float y1, float push, bool flat = true) => Quad(c + z * push + x * x1 + Vector3.up * y0, x * (x0 - x1), Vector3.up * (y1 - y0), new((shift - x1) / M, y0 / M), (x1 - x0) / M, (y1 - y0) / M);
                for (int j = 0; j < Y.Length - 1; j++)
                {
                    int from = -1;
                    for (int i = 0; i < X.Length; i++)
                    {
                        bool solid = false; if (i < X.Length - 1) { float mx = (X[i] + X[i + 1]) * .5f, my = (Y[j] + Y[j + 1]) * .5f; solid = !holes[f].Any(q => Mathf.Abs(mx - q.x) < q.w * .5f && my > q.y && my < q.y + q.h); }
                        if (solid && from < 0) from = i; else if (!solid && from >= 0) { Face(X[from], X[i], Y[j], Y[j + 1], 0); from = -1; }
                    }
                }
                foreach (var q in holes[f])
                {
                    const float R = .17f; float l = q.x - q.w * .5f, r = q.x + q.w * .5f; Vector3 inl = c + x * l + Vector3.up * q.y, inr = c + x * r + Vector3.up * q.y;
                    Quad(inl - z * R, z * R, Vector3.up * q.h, new(l / M, q.y / M), R / M, q.h / M); Quad(inr, -z * R, Vector3.up * q.h, new(r / M, q.y / M), R / M, q.h / M);
                    Quad(inl + Vector3.up * q.h - z * R, z * R, x * q.w, new(l / M, 0), R / M, q.w / M); Quad(inl, -z * R, x * q.w, new(l / M, .5f), R / M, q.w / M);
                }
                foreach (float y in courses)
                {
                    const float P = .07f, H = .13f; if (holes[f].Any(q => q.y < y + H && q.y + q.h > y)) continue;
                    Face(-len * .5f - P, len * .5f + P, y, y + H, P); Vector3 a = c + x * (len * .5f + P) + Vector3.up * (y + H), e = -x * (len + 2 * P);
                    Quad(a + z * P, e, -z * P, new(0, 0), len / M, P / M); Quad(a + Vector3.down * H, e, z * P, new(0, 0), len / M, P / M);
                }
                shift += len;
            }
            return Store(name, v, n, u, t);
        }

        /// <summary>A freight container around the unit of its box: corrugated sides, corner posts, doors with lock bars.</summary>
        static Mesh Container()
        {
            const string name = "Container"; if (made.TryGetValue(name, out var done)) return done; List<Vector3> v = new(), n = new(); List<Vector2> u = new(); List<int> t = new(); float L = 3.05f, H = 1.3f, W = 1.225f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 uc) { int q = v.Count; var k = Vector3.Cross(b - a, c - a).normalized; v.AddRange(new[] { a, b, c, d }); for (int i = 0; i < 4; i++) n.Add(k); u.AddRange(new[] { ua, new Vector2(ua.x, uc.y), uc, new Vector2(uc.x, ua.y) }); t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); }
            void Block(Vector3 c, Vector3 s) { foreach (var (o, x, y) in new[] { (Vector3.forward, Vector3.left, Vector3.up), (Vector3.back, Vector3.right, Vector3.up), (Vector3.right, Vector3.forward, Vector3.up), (Vector3.left, Vector3.back, Vector3.up), (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.left, Vector3.forward) }) { Vector3 M(Vector3 a) => c + Vector3.Scale(a, s) * .5f; Quad(M(o - x - y), M(o - x + y), M(o + x + y), M(o + x - y), new(.02f, .1f), new(.06f, .9f)); } }
            for (int s = -1; s <= 1; s += 2)
            {
                const int N = 20; float seg = (2 * L - .24f) / N; float[] px = { 0, .18f, .50f, .68f, 1 }, pz = { 0, .045f, .045f, 0, 0 };
                for (int i = 0; i < N; i++) for (int k = 0; k < 4; k++)
                { float x0 = -L + .12f + (i + px[k]) * seg, x1 = -L + .12f + (i + px[k + 1]) * seg; Vector3 a = new(x0, -H + .16f, s * (W - .055f + pz[k])), b = new(x1, -H + .16f, s * (W - .055f + pz[k + 1])), y = Vector3.up * (2 * H - .28f); float u0 = (x0 + L) / (2 * L), u1 = (x1 + L) / (2 * L); if (s > 0) Quad(b, b + y, a + y, a, new(u1, 0), new(u0, 1)); else Quad(a, a + y, b + y, b, new(u0, 0), new(u1, 1)); }
                foreach (float y in new[] { -H + .08f, H - .06f }) Block(new(0, y, s * (W - .05f)), new(2 * L - .2f, y < 0 ? .16f : .12f, .10f));
                foreach (float x in new[] { -L + .07f, L - .07f }) Block(new(x, 0, s * (W - .07f)), new(.14f, 2 * H, .14f));
            }
            Quad(new(-L, H - .03f, -W), new(-L, H - .03f, W), new(L, H - .03f, W), new(L, H - .03f, -W), new(0, 0), new(1, .5f)); Quad(new(-L + .03f, -H, W), new(-L + .03f, H, W), new(-L + .03f, H, -W), new(-L + .03f, -H, -W), new(0, 0), new(.5f, 1));
            for (int s = -1; s <= 1; s += 2) { Block(new(L - .04f, 0, s * .575f), new(.05f, 2 * H - .30f, 1.10f)); foreach (float z in new[] { .28f, .86f }) Block(new(L - .005f, 0, s * z), new(.035f, 2 * H - .24f, .035f)); Block(new(L + .005f, -.15f, s * .44f), new(.03f, .03f, .34f)); }
            foreach (float y in new[] { -H + .08f, H - .06f }) Block(new(L - .05f, y, 0), new(.10f, .14f, 2 * W - .2f));
            return Store(name, v, n, u, t);
        }

        static Mesh Store(string name, List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)
        {
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); string dir = Dir + "/Walls", p = $"{dir}/{name}.asset"; Directory.CreateDirectory(dir);
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old) { Refill(m, old); m = old; } else AssetDatabase.CreateAsset(m, p); made[name] = m; return m;
        }

        // CopySerialized keeps the old vertex buffer of a mesh asset, so the data is written field by field.
        static void Refill(Mesh from, Mesh to)
        {
            to.Clear(); to.vertices = from.vertices; to.normals = from.normals; to.tangents = from.tangents; to.uv = from.uv; to.triangles = from.triangles; to.RecalculateBounds(); EditorUtility.SetDirty(to);
        }

        static Dictionary<string, Mesh> Meshes(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            // Readable, because DistrictBatching joins these parts per block when the street is loaded.
            if (m.materialImportMode != ModelImporterMaterialImportMode.None || !m.bakeAxisConversion || !m.isReadable || m.importAnimation) { m.materialImportMode = ModelImporterMaterialImportMode.None; m.bakeAxisConversion = true; m.isReadable = true; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importBlendShapes = m.importCameras = m.importLights = false; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.SaveAndReimport(); }
            var d = new Dictionary<string, Mesh>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Mesh x) d[x.name] = x; return d;
        }

        static Material Lit(string n)
        {
            Texture2D Tex(string p, bool color, int max) { var t = (TextureImporter)AssetImporter.GetAtPath(p); if (t.sRGBTexture != color || t.maxTextureSize != max || t.textureCompression != TextureImporterCompression.CompressedHQ) { t.sRGBTexture = color; t.maxTextureSize = max; t.textureCompression = TextureImporterCompression.CompressedHQ; t.anisoLevel = 4; t.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            string path = $"{Dir}/Mat_Kit{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            var s = Tex($"{Dir}/{n}_Surface.png", false, 1024); m.SetTexture("_BaseMap", Tex($"{Dir}/{n}_Base.png", true, 2048)); m.SetTexture("_MetallicGlossMap", s); m.SetTexture("_OcclusionMap", s); m.SetFloat("_Smoothness", 1); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetInt("_Cull", (int)CullMode.Back); EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
