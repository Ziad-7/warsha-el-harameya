#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Dresses a vehicle template with the Blender model of the same kind (ArtSource/Vehicles/cars.py).
    /// Sockets, colliders, names and hinges made by DistrictVehicleBuilder stay exactly as they are; only what is drawn changes.
    /// </summary>
    public static class DistrictVehicleSkin
    {
        const string Dir = "Assets/DistrictUnit/Vehicles";
        // Painted signs and lamps of the template that the model leaves room for.
        static readonly HashSet<string> Keep = new() { "Plate_F", "Plate_R", "HeadLensL", "HeadLensR", "BrakeLensL", "BrakeLensR", "GaugeCluster", "CassetteRadio", "TaxiSignBase", "TaxiMeter", "CellDome", "CoachRouteCard" };

        sealed class Fit { public Vector3 PlateF, PlateR, Head, Brake, Dials, Radio; public Vector2 HeadSize, BrakeSize; public bool Round; public float DialTilt = 9; }
        static readonly Dictionary<VehicleKind, Fit> Fits = new()
        {
            [VehicleKind.Sedan] = new Fit { PlateF = new(0, .425f, 2.317f), PlateR = new(0, .615f, -2.212f), Head = new(.66f, .628f, 2.237f), HeadSize = new(.205f, .100f), Brake = new(.645f, .640f, -2.229f), BrakeSize = new(.092f, .118f), Dials = new(-.40f, .872f, .738f), Radio = new(.02f, .785f, .746f) },
            [VehicleKind.Taxi] = new Fit { PlateF = new(0, .425f, 2.317f), PlateR = new(0, .615f, -2.212f), Head = new(.66f, .628f, 2.226f), HeadSize = new(.150f, .150f), Round = true, Brake = new(.645f, .640f, -2.229f), BrakeSize = new(.092f, .118f), Dials = new(-.40f, .872f, .738f), Radio = new(.02f, .785f, .746f) },
            [VehicleKind.Pickup] = new Fit { PlateF = new(0, .47f, 2.472f), PlateR = new(0, .50f, -2.404f), Head = new(.70f, .70f, 2.387f), HeadSize = new(.205f, .100f), Brake = new(.80f, .740f, -2.394f), BrakeSize = new(.088f, .068f), Dials = new(-.40f, .962f, .778f), Radio = new(.02f, .875f, .786f) },
            [VehicleKind.Van] = new Fit { PlateF = new(0, .50f, 2.785f), PlateR = new(0, .62f, -2.670f), Head = new(.70f, .78f, 2.676f), HeadSize = new(.150f, .150f), Round = true, Brake = new(.915f, 1.02f, -2.676f), BrakeSize = new(.074f, .088f), Dials = new(-.40f, 1.092f, 1.078f), Radio = new(.02f, 1.005f, 1.086f) },
            [VehicleKind.Coach] = new Fit { PlateF = new(0, .56f, 3.485f), PlateR = new(0, .80f, -3.370f), Head = new(.82f, .82f, 3.376f), HeadSize = new(.150f, .150f), Round = true, Brake = new(.97f, 1.00f, -3.376f), BrakeSize = new(.088f, .100f), Dials = new(-.40f, 1.252f, 2.428f), Radio = new(.02f, 1.165f, 2.436f) },
        };

        public static void Apply(Transform root, VehicleKind kind, DistrictMaterialLib mats)
        {
            string path = $"{Dir}/{kind}.fbx"; if (!File.Exists(path)) { Debug.LogWarning("[DistrictVehicleSkin] no model for " + kind); return; }
            var parts = Meshes(path); var body = Body(kind.ToString()); var glass = Glass(kind); var fit = Fits[kind];
            bool van = kind == VehicleKind.Van;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.name; if (Keep.Contains(n)) continue;
                var mf = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r); if (mf) Object.DestroyImmediate(mf);
            }
            // empty leftovers of the old boxes
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t && t != root && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !Socket(t.name)) Object.DestroyImmediate(t.gameObject);

            var near = new List<Renderer>(); Transform At(string s) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == s) return t; return null; }
            Renderer Part(string mesh, Transform parent, Material m, bool shadow = true, float yaw = 0)
            {
                if (!parent || !parts.TryGetValue(mesh, out var sm)) return null;
                var g = new GameObject("Real_" + mesh, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                g.GetComponent<MeshFilter>().sharedMesh = sm; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
            }
            void Near(Renderer r) { if (r) near.Add(r); }
            Near(Part("Body", root, body)); Near(Part("Glass_Body", root, glass, false));
            foreach (var s in new[] { "FL", "FR", "RL", "RR" })
            {
                var door = At("Door" + s); Near(Part("Door" + s, door, body)); Near(Part("Glass_Door" + s, door, glass, false));
                Near(Part("Wheel", At("Wheel" + s), body, true, s[1] == 'L' ? 180 : 0));
            }
            Near(Part("Steering", At("Steering"), body, false));
            if (van) { Near(Part("RearDoor", At("RearDoor"), body)); var rg = At("RearGlass"); if (rg) { var pane = GameObject.CreatePrimitive(PrimitiveType.Cube); pane.name = "GlassPane"; Object.DestroyImmediate(pane.GetComponent<Collider>()); pane.transform.SetParent(rg, false); pane.transform.localScale = new Vector3(1.10f, .47f, .008f); var r = pane.GetComponent<MeshRenderer>(); r.sharedMaterial = mats.VanGlassMat; r.shadowCastingMode = ShadowCastingMode.Off; Near(r); } }

            void Move(string n, Vector3 p, Vector3? size = null, Mesh swap = null, Quaternion? rot = null)
            {
                var t = At(n); if (!t) return; t.position = root.TransformPoint(p); if (size is { } z) t.localScale = z; if (rot is { } q) t.rotation = root.rotation * q; if (swap) t.GetComponent<MeshFilter>().sharedMesh = swap; t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var disc = Resources.GetBuiltinResource<Mesh>("New-Cylinder.fbx");
            for (int s = -1; s <= 1; s += 2)
            {
                string k = s < 0 ? "L" : "R"; var h = fit.Head; h.x *= s; var b = fit.Brake; b.x *= s;
                if (fit.Round) Move("HeadLens" + k, h, new Vector3(fit.HeadSize.x, .003f, fit.HeadSize.y), disc, Quaternion.Euler(90, 0, 0)); else Move("HeadLens" + k, h, new Vector3(fit.HeadSize.x, fit.HeadSize.y, .004f));
                Move("BrakeLens" + k, b, new Vector3(fit.BrakeSize.x, fit.BrakeSize.y, .004f));
            }
            Move("Plate_F", fit.PlateF, new Vector3(.36f, .125f, 1)); Move("Plate_R", fit.PlateR, new Vector3(.40f, .145f, 1));
            Move("GaugeCluster", fit.Dials, new Vector3(.33f, .088f, 1), null, Quaternion.Euler(fit.DialTilt, 0, 0)); Move("CassetteRadio", fit.Radio, new Vector3(.175f, .048f, 1));
            Move("TaxiSignBase", new Vector3(0, 1.487f, .05f), new Vector3(.34f, .085f, .115f)); Move("TaxiMeter", new Vector3(.20f, .940f, .768f), new Vector3(.075f, .022f, .002f));
            foreach (var n in Keep) { var t = At(n); if (t && t.TryGetComponent<Renderer>(out var r)) near.Add(r); }

            var mid = Part("Mid", root, body); var far = Part("Far", root, body); if (far) far.shadowCastingMode = ShadowCastingMode.Off;
            var lod = root.GetComponent<LODGroup>(); if (!lod) lod = root.gameObject.AddComponent<LODGroup>();
            // The project draws with a LOD bias of 2: steps fall at about 16 m and 50 m through a 60 degree lens.
            lod.SetLODs(new[] { new LOD(.50f, near.ToArray()), new LOD(.16f, mid ? Mid(mid, near) : near.ToArray()), new LOD(.012f, far ? new Renderer[] { far } : near.ToArray()) }); lod.RecalculateBounds();
        }

        // The middle step is one mesh for everything opaque; glass and lamps are the near ones.
        static Renderer[] Mid(Renderer mid, List<Renderer> near)
        {
            var l = new List<Renderer> { mid }; foreach (var r in near) if (r.name.StartsWith("Real_Glass") || r.name.Contains("Lens") || r.name == "GlassPane" || r.name.StartsWith("Plate") || r.name == "TaxiSignBase") l.Add(r); return l.ToArray();
        }

        static bool Socket(string n) => n.StartsWith("Seat") || n.StartsWith("Eye") || n.StartsWith("Door") && n.Length == 6 || n.StartsWith("Wheel") && n.Length == 7 || n is "Steering" or "WiperL" or "WiperR" or "HeadL" or "HeadR" or "BrakeL" or "BrakeR" or "RearDoor" or "RearGlass";

        static Dictionary<string, Mesh> Meshes(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            if (m.materialImportMode != ModelImporterMaterialImportMode.None || !m.bakeAxisConversion || m.isReadable || m.importAnimation)
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None; m.bakeAxisConversion = true; m.isReadable = false; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importBlendShapes = m.importCameras = m.importLights = false; m.globalScale = 1; m.useFileScale = true; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.optimizeMeshVertices = m.optimizeMeshPolygons = true; m.meshCompression = ModelImporterMeshCompression.Low; m.SaveAndReimport();
            }
            var d = new Dictionary<string, Mesh>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Mesh x) d[x.name] = x; return d;
        }

        static Texture2D Tex(string path, bool color, int max)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter t && (t.sRGBTexture != color || t.maxTextureSize != max || t.textureCompression != TextureImporterCompression.CompressedHQ || t.anisoLevel != 4)) { t.sRGBTexture = color; t.maxTextureSize = max; t.textureCompression = TextureImporterCompression.CompressedHQ; t.anisoLevel = 4; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.streamingMipmaps = true; t.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Body(string n)
        {
            string path = $"{Dir}/Mat_{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            var surface = Tex($"{Dir}/{n}_Surface.png", false, 1024); m.SetTexture("_BaseMap", Tex($"{Dir}/{n}_Base.png", true, 2048)); m.SetTexture("_MetallicGlossMap", surface); m.SetTexture("_OcclusionMap", surface); m.SetFloat("_Smoothness", 1); m.SetFloat("_OcclusionStrength", .9f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        static Material Glass(VehicleKind kind)
        {
            bool dark = kind is VehicleKind.Coach or VehicleKind.Van; string path = $"{Dir}/Mat_Glass{(dark ? "Dark" : "")}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", dark ? new Color(.035f, .050f, .055f, .42f) : new Color(.045f, .065f, .065f, .24f)); m.SetFloat("_Smoothness", .95f); m.SetFloat("_Metallic", 0); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_BlendModePreserveSpecular", 1);
            m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); /* reflections belong to the outside; from the seat the glass is clear */ m.SetInt("_Cull", (int)CullMode.Back); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
