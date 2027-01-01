#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Harameya.District.Editor
{
    public sealed class DistrictMaterialLib
    {
        public const string MatDir = "Assets/DistrictUnit/Materials";
        public const string SettingsDir = "Assets/DistrictUnit/Settings";

        readonly Dictionary<string, Material> cache = new();
        Shader litShader;

        public Material SkyMat { get; private set; }
        public Material WaterMat { get; private set; }
        public Material SignalGreenMat { get; private set; }
        public Material SignalRedMat { get; private set; }
        public Material BulbAmberMat { get; private set; }
        public Material HeadlightMat { get; private set; }
        public Material BrakeLightMat { get; private set; }
        public Material GlassMat { get; private set; }
        public Material RainMat { get; private set; }
        public Material SteamMat { get; private set; }
        public VolumeProfile VolumeProfile { get; private set; }

        public DistrictMaterialLib()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(SettingsDir);
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            ConfigureTextureImporters();
            BuildSpecialMaterials();
            BuildVolumeProfile();
        }

        static void ConfigureTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/DistrictUnit/Textures" });
            bool dirty = false;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!imp) continue;
                bool isSign = path.Contains("/Signs/");
                bool isNormal = path.EndsWith("_normal.png");
                bool isMs = path.EndsWith("_ms.png");
                bool changed = false;

                var wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != wantType) { imp.textureType = wantType; changed = true; }
                bool wantSrgb = !(isNormal || isMs);
                if (imp.sRGBTexture != wantSrgb) { imp.sRGBTexture = wantSrgb; changed = true; }
                var wantWrap = isSign ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (imp.wrapMode != wantWrap) { imp.wrapMode = wantWrap; changed = true; }
                if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; changed = true; }
                if (changed) { imp.SaveAndReimport(); dirty = true; }
            }
            if (dirty) AssetDatabase.Refresh();
        }

        void BuildSpecialMaterials()
        {
            SkyMat = GetOrCreate("Mat_ElMarsaSky", Shader.Find("Harameya/ElMarsaSky") ?? litShader);
            SkyMat.SetColor("_ZenithColor", DistrictPalette.SkyZenith);
            SkyMat.SetColor("_HorizonColor", DistrictPalette.SkyHorizon);
            SkyMat.SetColor("_GroundColor", DistrictPalette.SkyGround);
            SkyMat.SetColor("_DawnColor", DistrictPalette.DawnBlush);
            SkyMat.SetFloat("_DawnProgress", 0.28f);
            SkyMat.SetFloat("_CloudDensity", 0.72f);

            WaterMat = GetOrCreate("Mat_ElMarsaWater", Shader.Find("Harameya/ElMarsaWater") ?? litShader);
            WaterMat.SetColor("_DeepColor", DistrictPalette.RiverDeep);
            WaterMat.SetColor("_ShallowColor", DistrictPalette.RiverShallow);
            WaterMat.SetColor("_SkyReflectColor", DistrictPalette.SkyHorizon);
            WaterMat.SetColor("_DawnReflectColor", DistrictPalette.DawnBlush);

            SignalGreenMat = EmissiveMat("Mat_SignalGreen", DistrictPalette.SignalGreen, 3.0f);
            SignalRedMat = EmissiveMat("Mat_SignalRed", DistrictPalette.SignalRed, 0.2f);
            BulbAmberMat = EmissiveMat("Mat_BulbAmber", DistrictPalette.WarmTungsten, 3.2f);
            HeadlightMat = EmissiveMat("Mat_Headlight", DistrictPalette.HeadlightWarm, 2.8f);
            BrakeLightMat = EmissiveMat("Mat_BrakeLight", DistrictPalette.BrakeRed, 1.8f);

            GlassMat = GetOrCreate("Mat_Glass", litShader);
            GlassMat.SetColor("_BaseColor", new Color(0.11f, 0.16f, 0.20f, 0.44f));
            GlassMat.SetFloat("_Smoothness", 0.92f);
            GlassMat.SetFloat("_Metallic", 0.15f);
            GlassMat.SetFloat("_Surface", 1f);
            GlassMat.SetFloat("_Blend", 0f);
            GlassMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            GlassMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            GlassMat.SetInt("_ZWrite", 0);
            GlassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            GlassMat.renderQueue = (int)RenderQueue.Transparent;

            var partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? litShader;
            RainMat = GetOrCreate("Mat_RainDrop", partShader);
            RainMat.SetColor("_BaseColor", new Color(0.72f, 0.80f, 0.88f, 0.34f));
            RainMat.SetFloat("_Surface", 1f);
            RainMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            RainMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            RainMat.SetInt("_ZWrite", 0);
            RainMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            RainMat.renderQueue = (int)RenderQueue.Transparent;

            SteamMat = GetOrCreate("Mat_Steam", partShader);
            SteamMat.SetColor("_BaseColor", new Color(0.72f, 0.76f, 0.80f, 0.22f));
            SteamMat.SetFloat("_Surface", 1f);
            SteamMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            SteamMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            SteamMat.SetInt("_ZWrite", 0);
            SteamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            SteamMat.renderQueue = (int)RenderQueue.Transparent;

            EditorUtility.SetDirty(SkyMat);
            EditorUtility.SetDirty(WaterMat);
        }

        void BuildVolumeProfile()
        {
            string path = $"{SettingsDir}/DistrictVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.components.Clear();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.05f;
            bloom.intensity.value = 0.28f;
            bloom.scatter.value = 0.65f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.value = 0.18f;
            vig.smoothness.value = 0.45f;
            vig.color.value = new Color(0.05f, 0.07f, 0.10f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.95f;
            colorAdj.contrast.value = 8f;
            colorAdj.saturation.value = 4f;

            var split = profile.Add<SplitToning>(true);
            split.shadows.value = new Color(0.45f, 0.52f, 0.62f);
            split.highlights.value = new Color(0.60f, 0.53f, 0.45f);
            split.balance.value = -6f;

            EditorUtility.SetDirty(profile);
            VolumeProfile = profile;
        }

        public Material EmissiveMat(string name, Color color, float intensity)
        {
            var m = GetOrCreate(name, litShader);
            m.SetColor("_BaseColor", color);
            m.SetColor("_EmissionColor", color * intensity);
            m.EnableKeyword("_EMISSION");
            m.SetFloat("_Smoothness", 0.7f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public Material Surface(string texName, Vector2 tiling, Color? tint = null, float bumpScale = 0.9f, float smoothness = 0.5f, float metallic = 0f, float emiStrength = 0f)
        {
            string key = $"Mat_{texName}_{tiling.x:0.#}x{tiling.y:0.#}_{(tint.HasValue ? ColorUtility.ToHtmlStringRGB(tint.Value) : "FFF")}_{emiStrength:0.#}";
            if (cache.TryGetValue(key, out var existing)) return existing;

            var m = GetOrCreate(key, litShader);
            string basePath = $"Assets/DistrictUnit/Textures/Surfaces/{texName}";
            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_albedo.png");
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_normal.png");
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_ms.png");
            var emi = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_emission.png");

            if (alb) { m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", tiling); }
            m.SetColor("_BaseColor", tint ?? Color.white);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetTextureScale("_BumpMap", tiling); m.SetFloat("_BumpScale", bumpScale); m.EnableKeyword("_NORMALMAP"); }
            if (ms)
            {
                m.SetTexture("_MetallicGlossMap", ms);
                m.SetTextureScale("_MetallicGlossMap", tiling);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", texName == "asphalt_wet" ? 0.58f : 0.85f);
            }
            else { m.SetFloat("_Smoothness", smoothness); m.SetFloat("_Metallic", metallic); }

            if (emi && emiStrength > 0f)
            {
                m.SetTexture("_EmissionMap", emi);
                m.SetTextureScale("_EmissionMap", tiling);
                m.SetColor("_EmissionColor", Color.white * emiStrength);
                m.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            cache[key] = m;
            return m;
        }

        public Material Sign(string signId, float smoothness = 0.42f, float metallic = 0.18f)
        {
            string key = $"Mat_{signId}";
            if (cache.TryGetValue(key, out var existing)) return existing;
            var m = GetOrCreate(key, litShader);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/DistrictUnit/Textures/Signs/{signId}.png");
            if (tex)
            {
                m.SetTexture("_BaseMap", tex);
                bool lit = signId.StartsWith("sign_") && signId != "sign_calendar" && signId != "sign_manifest";
                if (lit)
                {
                    m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", Color.white * 0.45f);
                    m.EnableKeyword("_EMISSION");
                }
            }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            cache[key] = m;
            return m;
        }

        public Material Solid(string name, Color color, float smoothness = 0.42f, float metallic = 0.05f)
        {
            if (cache.TryGetValue(name, out var existing)) return existing;
            var m = GetOrCreate(name, litShader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        Material GetOrCreate(string name, Shader shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            return m;
        }
    }
}
#endif
