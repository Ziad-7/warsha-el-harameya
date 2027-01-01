using UnityEditor;
using UnityEngine;

namespace Harameya.Cast.Editor
{
    /// <summary>
    /// Reference swatches for District and Action: stock URP/Lit materials on 30 cm panels whose UVs are metres, so any surface can be
    /// judged next to a known one. Not under Resources, not referenced by any shipped prefab. See Calibration/CALIBRATION.md.
    /// </summary>
    public static class CastCalibration
    {
        const string Dir = "Assets/CastUnit/Calibration";
        // linear-light intent is written in the notes; colours here are sRGB. tile: metres covered by one repeat of the normal map.
        static readonly (string name, string color, float smooth, float metal, string normal, float tile, float bump)[] Set =
        {
            ("Cotton", "#8A8779", .10f, 0, "Cotton", .032f, 1f), ("Denim", "#34465F", .14f, 0, "Denim", .040f, 1.1f), ("Knit", "#6B6254", .05f, 0, "Knit", .060f, 1f),
            ("FauxLeather", "#5A2420", .46f, 0, "Leather", .090f, 1.2f), ("PaintedSteel", "#35606B", .55f, 0, null, 1, 0), ("BareSteel", "#A9ABAD", .62f, 1, null, 1, 0),
            ("Skin", "#B98360", .34f, 0, null, 1, 0), ("Grey18", "#777777", .05f, 0, null, 1, 0)
        };

        [MenuItem("Warsha/Cast/Build calibration swatches")]
        public static void Build()
        {
            var mesh = Panel(); var saved = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + "/Swatch.asset");
            if (saved) { saved.Clear(); saved.vertices = mesh.vertices; saved.normals = mesh.normals; saved.uv = mesh.uv; saved.triangles = mesh.triangles; saved.RecalculateTangents(); saved.RecalculateBounds(); EditorUtility.SetDirty(saved); mesh = saved; } else AssetDatabase.CreateAsset(mesh, Dir + "/Swatch.asset");
            var root = new GameObject("Swatches"); int i = 0;
            foreach (var s in Set)
            {
                string path = $"{Dir}/Mat_Cal_{s.name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                ColorUtility.TryParseHtmlString(s.color, out var c); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s.smooth); m.SetFloat("_Metallic", s.metal); m.enableInstancing = true;
                if (s.normal != null)
                {
                    string t = $"{Dir}/Cal_{s.normal}_N.png"; if (AssetImporter.GetAtPath(t) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); }
                    m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t)); m.SetFloat("_BumpScale", s.bump); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one / s.tile);
                }
                EditorUtility.SetDirty(m); var g = new GameObject(s.name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root.transform, false); g.transform.localPosition = new Vector3((i % 4 - 1.5f) * .34f, .5f + (1 - i / 4) * .34f, 0); g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = m; i++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Dir + "/Swatches.prefab"); Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
        }

        /// <summary>30 x 30 x 2 cm pillow: flat middle, 12 mm rounded rim, UV0 in metres.</summary>
        static Mesh Panel()
        {
            const int N = 17; const float H = .15f, R = .012f; var v = new Vector3[N * N]; var u = new Vector2[N * N]; var t = new int[(N - 1) * (N - 1) * 6];
            float Axis(int k) { float a = k / (N - 1f) * 2 - 1, e = Mathf.Abs(a); return Mathf.Sign(a) * (e > .6f ? Mathf.Lerp(H - R, H, Mathf.Sin((e - .6f) / .4f * Mathf.PI * .5f)) : e / .6f * (H - R)); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float a = Axis(x), b = Axis(y), dx = Mathf.Max(0, Mathf.Abs(a) - H + R), dy = Mathf.Max(0, Mathf.Abs(b) - H + R); v[y * N + x] = new Vector3(a, b, -Mathf.Sqrt(Mathf.Max(0, R * R - Mathf.Min(dx * dx + dy * dy, R * R)))); u[y * N + x] = new Vector2(a, b); }
            int q = 0; for (int y = 0; y < N - 1; y++) for (int x = 0; x < N - 1; x++) { int i = y * N + x; t[q++] = i; t[q++] = i + N; t[q++] = i + 1; t[q++] = i + 1; t[q++] = i + N; t[q++] = i + N + 1; }
            var m = new Mesh { name = "Swatch", vertices = v, uv = u, triangles = t }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
