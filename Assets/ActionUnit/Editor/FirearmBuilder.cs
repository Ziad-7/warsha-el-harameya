#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.Gameplay.Editor
{
    /// <summary>
    /// Puts the Blender firearms, rounds and effect materials (ArtSource/Guns) into one prefab, Resources/Film/Firearms, that ActionRig loads.
    /// </summary>
    public static class FirearmBuilder
    {
        const string Dir = "Assets/ActionUnit/Guns", Shots = "Assets/ActionUnit/Resources/Film/Shots", Prefab = "Assets/ActionUnit/Resources/Film/Firearms.prefab";

        [MenuItem("Tools/Harameya/Build Firearms")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var root = new GameObject("Firearms");
            try
            {
                Gun(root.transform, "Nile 9", "Nile9", new(0, .0265f, .1222f), new(.012f, .034f, .005f));
                Gun(root.transform, "Kite C", "KiteC", new(0, .0285f, .4400f), new(.018f, .034f, .026f));
                Gun(root.transform, "Port 12", "Port12", new(0, .0270f, .5405f), new(.019f, .022f, .014f));
                var rounds = Meshes($"{Dir}/Rounds.fbx"); var brass = Lit("Rounds");
                foreach (var n in new[] { "Case9", "Case762", "Shell12", "Bullet" }) Part(root.transform, n, rounds[n], brass, false);
                // Drawn in the order of the effect: a streak behind the bullet, the flash at the muzzle, the mark it leaves.
                Part(root.transform, "Streak", Streak(), Fx("Streak", null, new Color(1f, .74f, .34f, .75f), true), false);
                Part(root.transform, "Flash", FlashMesh(), Fx("Flash", Tex($"{Dir}/FX/Flash.png", true, 256), new Color(1.9f, 1.6f, 1.25f, 1), true), false);
                Part(root.transform, "Mark", Quad(), Fx("Mark", Tex($"{Dir}/FX/Mark.png", true, 128), Color.white, false), false);
                var puff = Tex($"{Dir}/FX/Puff.png", true, 256);
                Cloud(root.transform, "Smoke", Fx("Puff", puff, Color.white, false), 96, new Color(.74f, .74f, .72f, .26f), .55f, 1.15f, .05f, .09f, 3.2f, -.05f);
                Cloud(root.transform, "Dust", Fx("Puff", puff, Color.white, false), 128, new Color(.62f, .56f, .47f, .42f), .40f, .85f, .05f, .12f, 3.4f, .10f);
                Cloud(root.transform, "Mist", Fx("Puff", puff, Color.white, false), 48, new Color(.26f, .035f, .03f, .50f), .18f, .34f, .03f, .07f, 2.2f, .55f);
                var sparks = Cloud(root.transform, "Sparks", Fx("Streak", null, new Color(1f, .74f, .34f, .75f), true), 96, new Color(1, .72f, .34f, 1), .09f, .26f, .006f, .012f, .2f, 1.1f);
                var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = .022f; sr.lengthScale = 1.5f;
                Directory.CreateDirectory(Path.GetDirectoryName(Prefab)); PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                foreach (var p in Directory.GetFiles(Shots, "*.wav")) Clip(p.Replace('\\', '/'));
                AssetDatabase.SaveAssets(); Debug.Log("[FirearmBuilder] wrote " + Prefab);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Gun(Transform root, string name, string file, Vector3 muzzle, Vector3 eject)
        {
            var g = new GameObject(name).transform; g.SetParent(root, false); var m = Lit(file); var parts = Meshes($"{Dir}/{file}.fbx");
            foreach (var n in new[] { "Body", "Action", "Magazine", "Trigger", "Held" }) if (parts.TryGetValue(n, out var mesh)) Part(g, n, mesh, m, n == "Held").gameObject.SetActive(n != "Held");
            var a = new GameObject("Muzzle").transform; a.SetParent(g, false); a.localPosition = muzzle;
            a = new GameObject("Eject").transform; a.SetParent(g, false); a.localPosition = eject;
        }

        static MeshRenderer Part(Transform root, string name, Mesh mesh, Material m, bool shadow)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
        }

        static ParticleSystem Cloud(Transform root, string name, Material m, int max, Color color, float life0, float life1, float size0, float size1, float grow, float gravity)
        {
            var g = new GameObject(name, typeof(ParticleSystem)); g.transform.SetParent(root, false); var p = g.GetComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var a = p.main; a.playOnAwake = false; a.loop = false; a.maxParticles = max; a.simulationSpace = ParticleSystemSimulationSpace.World; a.startLifetime = new(life0, life1); a.startSize = new(size0, size1); a.startColor = color; a.startRotation = new(0, Mathf.PI * 2); a.gravityModifier = gravity; a.startSpeed = 0;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new(1, grow >= 1 ? new AnimationCurve(new Keyframe(0, 1 / grow * 1.4f, 0, 2), new Keyframe(1, 1, 0, 0)) : AnimationCurve.Linear(0, 1, 1, .3f)); z.sizeMultiplier = Mathf.Max(1, grow);
            var c = p.colorOverLifetime; c.enabled = true; var q = new Gradient(); q.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.75f, .2f), new GradientAlphaKey(0, 1) }); c.color = q;
            var d = p.limitVelocityOverLifetime; d.enabled = name != "Sparks"; d.dampen = .12f; d.limit = .25f;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = .6f; return p;
        }

        static Dictionary<string, Mesh> Meshes(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            if (m.materialImportMode != ModelImporterMaterialImportMode.None || !m.bakeAxisConversion || m.isReadable || m.importAnimation)
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None; m.bakeAxisConversion = true; m.isReadable = false; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importBlendShapes = m.importCameras = m.importLights = false; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.SaveAndReimport();
            }
            var d = new Dictionary<string, Mesh>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Mesh x) d[x.name] = x; return d;
        }

        static Texture2D Tex(string path, bool color, int max)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); bool fx = path.Contains("/FX/");
            if (t.sRGBTexture != color || t.maxTextureSize != max || t.textureCompression != TextureImporterCompression.CompressedHQ || t.alphaIsTransparency != fx) { t.sRGBTexture = color; t.maxTextureSize = max; t.textureCompression = TextureImporterCompression.CompressedHQ; t.alphaIsTransparency = fx; t.anisoLevel = fx ? 1 : 4; t.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); } return m;
        }

        static Material Lit(string n)
        {
            var m = Mat($"{Dir}/Mat_{n}.mat", "Universal Render Pipeline/Lit"); var s = Tex($"{Dir}/{n}_Surface.png", false, 1024);
            m.SetTexture("_BaseMap", Tex($"{Dir}/{n}_Base.png", true, 1024)); m.SetTexture("_MetallicGlossMap", s); m.SetTexture("_OcclusionMap", s); m.SetFloat("_Smoothness", 1); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); EditorUtility.SetDirty(m); return m;
        }

        static Material Fx(string n, Texture2D tex, Color color, bool add)
        {
            var m = Mat($"{Dir}/FX/Mat_{n}.mat", "Universal Render Pipeline/Particles/Unlit"); if (tex) m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", add ? 2 : 0); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetInt("_ZWrite", 0); m.SetInt("_Cull", (int)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent + (add ? 20 : 0); EditorUtility.SetDirty(m); return m;
        }

        static Mesh Store(string n, Mesh m) { string p = $"{Dir}/FX/{n}.asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); m.name = n; if (old) { EditorUtility.CopySerialized(m, old); return old; } AssetDatabase.CreateAsset(m, p); return m; }
        static Mesh Quad()
        {
            var m = new Mesh { vertices = new Vector3[] { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) }, uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.colors = new[] { Color.white, Color.white, Color.white, Color.white }; m.RecalculateNormals(); m.RecalculateBounds(); return Store("Quad", m);
        }

        /// <summary>Two crossed blades one metre long that fade out towards the tail (-Z).</summary>
        static Mesh Streak()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int k = 0; k < 3; k++)
            {
                var x = Quaternion.Euler(0, 0, 60 * k) * Vector3.right * .5f; int b = v.Count; float[] z = { 0, -.12f, -1 }, w = { .35f, 1, .25f }, a = { 1, .9f, 0 };
                for (int i = 0; i < 3; i++) { v.Add(-x * w[i] + Vector3.forward * z[i]); v.Add(Vector3.forward * z[i]); v.Add(x * w[i] + Vector3.forward * z[i]); c.Add(new(1, 1, 1, 0)); c.Add(new(1, 1, 1, a[i])); c.Add(new(1, 1, 1, 0)); }
                for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) { int q = b + i * 3 + j; t.AddRange(new[] { q, q + 3, q + 1, q + 1, q + 3, q + 4 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetColors(c); m.SetUVs(0, v.ConvertAll(_ => Vector2.one * .5f)); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return Store("Streak", m);
        }

        /// <summary>The star facing the shooter and two crossed tongues of fire along the bore.</summary>
        static Mesh FlashMesh()
        {
            var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            void Q(Vector3 o, Vector3 x, Vector3 y) { int b = v.Count; v.AddRange(new[] { o - x - y, o + x - y, o + x + y, o - x + y }); u.AddRange(new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }); t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 }); }
            Q(Vector3.forward * .10f, Vector3.right * .5f, Vector3.up * .5f); Q(Vector3.forward * .42f, Vector3.forward * .62f, Vector3.up * .26f); Q(Vector3.forward * .42f, Vector3.forward * .62f, Vector3.right * .26f);
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetColors(v.ConvertAll(_ => Color.white)); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return Store("FlashMesh", m);
        }

        static void Clip(string path)
        {
            var a = (AudioImporter)AssetImporter.GetAtPath(path); var s = a.defaultSampleSettings; bool small = new FileInfo(path).Length < 70000;
            var f = small ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;      // short clicks start at once, long shots stay small
            if (a.forceToMono && s.compressionFormat == f && s.loadType == AudioClipLoadType.DecompressOnLoad && s.preloadAudioData) return;
            a.forceToMono = true; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = f; s.quality = .72f; s.preloadAudioData = true; a.defaultSampleSettings = s; a.SaveAndReimport();
        }
    }
}
#endif
