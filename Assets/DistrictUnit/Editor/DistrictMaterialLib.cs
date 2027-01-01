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
        public Material CoachGlassMat { get; private set; }
        public Material VanGlassMat { get; private set; }
        public Material OilDecalMat { get; private set; }
        public Material WearAtlasMat { get; private set; }
        public Material ShaftMat { get; private set; }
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
            GlassMat.SetInt("_Cull", (int)CullMode.Off); // Double-sided glass visibility!
            GlassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            GlassMat.renderQueue = (int)RenderQueue.Transparent;

            CoachGlassMat = GetOrCreate("Mat_CoachGlass", litShader);
            CoachGlassMat.SetColor("_BaseColor", new Color(0.06f, 0.09f, 0.12f, 0.58f));
            CoachGlassMat.SetFloat("_Smoothness", 0.72f);
            CoachGlassMat.SetFloat("_Metallic", 0.12f);
            CoachGlassMat.SetFloat("_Surface", 1f);
            CoachGlassMat.SetFloat("_Blend", 0f);
            CoachGlassMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            CoachGlassMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            CoachGlassMat.SetInt("_ZWrite", 0);
            CoachGlassMat.SetInt("_Cull", (int)CullMode.Off);
            CoachGlassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            CoachGlassMat.renderQueue = (int)RenderQueue.Transparent;

            VanGlassMat = GetOrCreate("Mat_VanRearGlass", litShader);
            VanGlassMat.SetColor("_BaseColor", new Color(0.10f, 0.18f, 0.22f, 0.18f));
            VanGlassMat.SetFloat("_Smoothness", 0.55f);
            VanGlassMat.SetFloat("_Metallic", 0.10f);
            VanGlassMat.SetFloat("_Surface", 1f);
            VanGlassMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            VanGlassMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            VanGlassMat.SetInt("_ZWrite", 0);
            VanGlassMat.SetInt("_Cull", (int)CullMode.Off);
            VanGlassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            VanGlassMat.renderQueue = (int)RenderQueue.Transparent;

            var unlitPart = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? litShader;
            OilDecalMat = GetOrCreate("Mat_OilDecal", unlitPart);
            var oilTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DistrictUnit/Textures/Surfaces/asphalt_oil_stain.png");
            if (oilTex) OilDecalMat.SetTexture("_BaseMap", oilTex);
            OilDecalMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
            OilDecalMat.SetFloat("_Surface", 1f);
            OilDecalMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            OilDecalMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            OilDecalMat.SetInt("_ZWrite", 0);
            OilDecalMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            OilDecalMat.renderQueue = (int)RenderQueue.Transparent + 1;

            WearAtlasMat = GetOrCreate("Mat_WearAtlas", unlitPart);
            var wearTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DistrictUnit/Textures/Surfaces/wear_atlas_albedo.png");
            if (wearTex) WearAtlasMat.SetTexture("_BaseMap", wearTex);
            WearAtlasMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.88f));
            WearAtlasMat.SetFloat("_Surface", 1f);
            WearAtlasMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            WearAtlasMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            WearAtlasMat.SetInt("_ZWrite", 0);
            WearAtlasMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            WearAtlasMat.renderQueue = (int)RenderQueue.Transparent + 1;

            ShaftMat = GetOrCreate("Mat_LampShaft", unlitPart);
            ShaftMat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.36f, 0.055f));
            ShaftMat.SetFloat("_Surface", 1f);
            ShaftMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            ShaftMat.SetInt("_DstBlend", (int)BlendMode.One); // Additive soft haze cone
            ShaftMat.SetInt("_ZWrite", 0);
            ShaftMat.SetInt("_Cull", (int)CullMode.Off);
            ShaftMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ShaftMat.renderQueue = (int)RenderQueue.Transparent + 2;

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

            // Safely remove any previous subassets so rebuilds never leave orphan or null references
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var sub in subAssets)
            {
                if (sub && sub != profile)
                    Object.DestroyImmediate(sub, true);
            }
            profile.components.Clear();

            T AddSub<T>() where T : VolumeComponent
            {
                var c = ScriptableObject.CreateInstance<T>();
                c.name = typeof(T).Name;
                c.hideFlags = HideFlags.HideInHierarchy;
                c.active = true;
                AssetDatabase.AddObjectToAsset(c, profile);
                profile.components.Add(c);
                return c;
            }

            var tone = AddSub<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = AddSub<Bloom>();
            bloom.threshold.Override(1.18f);
            bloom.intensity.Override(0.24f);
            bloom.scatter.Override(0.62f);

            var vig = AddSub<Vignette>();
            vig.intensity.Override(0.20f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.05f, 0.07f, 0.10f));

            var colorAdj = AddSub<ColorAdjustments>();
            colorAdj.postExposure.Override(0.25f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(-4f);

            var split = AddSub<SplitToning>();
            split.shadows.Override(new Color(0.46f, 0.52f, 0.60f));
            split.highlights.Override(new Color(0.58f, 0.52f, 0.45f));
            split.balance.Override(-6f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            VolumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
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
            if (nrm)
            {
                float effBump = texName == "asphalt_wet" ? Mathf.Min(bumpScale, 0.24f)
                              : texName == "pavement_slab" ? Mathf.Min(bumpScale, 0.32f)
                              : bumpScale;
                m.SetTexture("_BumpMap", nrm); m.SetTextureScale("_BumpMap", tiling); m.SetFloat("_BumpScale", effBump); m.EnableKeyword("_NORMALMAP");
            }
            if (ms)
            {
                m.SetTexture("_MetallicGlossMap", ms);
                m.SetTextureScale("_MetallicGlossMap", tiling);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", texName == "asphalt_wet" ? 0.52f
                                        : texName == "pavement_slab" ? 0.38f
                                        : 0.80f);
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
                bool isBacklitInstrument = signId == "sign_gauges" || signId == "sign_radio_deck";
                bool lit = isBacklitInstrument || (signId.StartsWith("sign_") && signId != "sign_calendar" && signId != "sign_manifest" && signId != "sign_tea_ad" && signId != "sign_soap_ad" && signId != "sign_container_a");
                if (lit)
                {
                    m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", Color.white * (isBacklitInstrument ? 1.85f : 0.42f));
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
            if (shader == litShader) m.enableInstancing = true;
            return m;
        }
    }
}
#endif
