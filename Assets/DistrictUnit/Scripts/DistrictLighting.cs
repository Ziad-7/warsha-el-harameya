using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.District
{
    public enum DistrictQualityTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// Controls El-Marsa predawn-to-dawn atmosphere, railway crossing signal pulse,
    /// lightning flashes (respecting reducedFlashes), flickering truck reflection light,
    /// and quality tier scaling.
    /// </summary>
    public sealed class DistrictLighting : MonoBehaviour
    {
        public Light keyLight;
        public Material skyMaterial;
        public Material signalGreenMat;
        public Material signalRedMat;
        public Light signalGreenLight;
        public Light signalRedLight;
        public Light[] crossingWarningLights;
        public Light truckFlickerLight;
        public Light[] practicalLights;
        public Volume globalVolume;
        public DistrictWeather weather;
        public DistrictQualityTier qualityTier = DistrictQualityTier.High;
        public bool reducedFlashes;

        [Header("Atmospheric State")]
        [Range(0f, 1f)] public float dawnProgress = 0.28f;
        public float baseFogDensity = 0.0036f;

        float lightningEnergy;
        float baseKeyIntensity = 0.92f;
        Color baseKeyColor;
        Color baseFogColor;
        float lightCheckTimer;

        static readonly int DawnProp = Shader.PropertyToID("_DawnProgress");
        static readonly int EmissiveProp = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            if (keyLight)
            {
                baseKeyIntensity = keyLight.intensity;
                baseKeyColor = keyLight.color;
            }
            baseFogColor = DistrictPalette.FogPredawn;
            ApplyEnvironment();
            ApplyQualityTier(qualityTier);
        }

        public void TriggerLightning(float strength)
        {
            if (reducedFlashes) return;
            lightningEnergy = Mathf.Max(lightningEnergy, Mathf.Clamp01(strength));
        }

        public void ApplyEnvironment()
        {
            if (skyMaterial)
            {
                RenderSettings.skybox = skyMaterial;
                skyMaterial.SetFloat(DawnProp, dawnProgress);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(DistrictPalette.AmbientSky, new Color(0.56f, 0.58f, 0.66f), dawnProgress);
            RenderSettings.ambientEquatorColor = Color.Lerp(DistrictPalette.AmbientEquator, new Color(0.46f, 0.41f, 0.40f), dawnProgress);
            RenderSettings.ambientGroundColor = DistrictPalette.AmbientGround;
            RenderSettings.ambientIntensity = 1.65f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            baseFogColor = Color.Lerp(DistrictPalette.FogPredawn, new Color(0.44f, 0.42f, 0.46f), dawnProgress * 0.65f);
            RenderSettings.fogColor = baseFogColor;
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, baseFogDensity * 0.72f, dawnProgress);

            if (keyLight)
            {
                keyLight.color = Color.Lerp(DistrictPalette.KeyMoonDawn, DistrictPalette.KeySunrise, dawnProgress);
                baseKeyColor = keyLight.color;
                baseKeyIntensity = Mathf.Lerp(1.75f, 2.35f, dawnProgress);
                keyLight.intensity = baseKeyIntensity;
            }
        }

        public void ApplyQualityTier(DistrictQualityTier tier)
        {
            qualityTier = tier;
            if (keyLight)
            {
                keyLight.shadows = tier == DistrictQualityTier.Low ? LightShadows.Hard : LightShadows.Soft;
            }
            if (globalVolume) globalVolume.enabled = tier != DistrictQualityTier.Low;
            if (weather) weather.SetQualityScale(tier);
            if (practicalLights != null)
            {
                for (int i = 0; i < practicalLights.Length; i++)
                {
                    if (!practicalLights[i]) continue;
                    practicalLights[i].shadows = LightShadows.None;
                    if (tier == DistrictQualityTier.Low && i % 2 == 1)
                        practicalLights[i].enabled = false;
                }
            }
        }

        public void SampleTimeline(float t, Phase stage)
        {
            bool crossingActive = stage == Phase.Intro && t >= 19.5f && t <= 38.5f;
            float targetDawn = stage == Phase.Finale ? Mathf.Clamp01(0.55f + t * 0.03f)
                             : stage == Phase.Play ? 0.34f
                             : Mathf.Lerp(0.14f, 0.28f, Mathf.Clamp01(t / 60f));
            if (Mathf.Abs(targetDawn - dawnProgress) > 0.01f)
            {
                dawnProgress = targetDawn;
                ApplyEnvironment();
            }

            // Railway green signal stays on when clear; switches to red while train approaches/passes
            if (signalGreenLight) signalGreenLight.enabled = !crossingActive;
            if (signalRedLight) signalRedLight.enabled = crossingActive;
            if (signalGreenMat)
                signalGreenMat.SetColor(EmissiveProp, !crossingActive ? DistrictPalette.SignalGreen * 3.2f : Color.black);
            if (signalRedMat)
                signalRedMat.SetColor(EmissiveProp, crossingActive ? DistrictPalette.SignalRed * 3.4f : Color.black);

            // Gentle crossing warning pulse (steady dim red when reducedFlashes is enabled)
            if (crossingWarningLights != null)
            {
                float pulse = crossingActive
                    ? (reducedFlashes ? 0.65f : 0.5f + 0.5f * Mathf.Sin(t * 5.2f))
                    : 0f;
                for (int i = 0; i < crossingWarningLights.Length; i++)
                {
                    if (!crossingWarningLights[i]) continue;
                    crossingWarningLights[i].enabled = crossingActive;
                    float sidePulse = i % 2 == 0 ? pulse : (reducedFlashes ? 0.65f : 1f - pulse);
                    crossingWarningLights[i].intensity = 10f * sidePulse;
                }
            }

            // Flickering warm light reflected by turning convoy truck during Intro
            if (truckFlickerLight)
            {
                bool on = stage == Phase.Intro && t >= 15f && t <= 42f;
                truckFlickerLight.enabled = on;
                if (on)
                {
                    float flick = reducedFlashes ? 1f : (0.78f + 0.22f * Mathf.Sin(t * 17f) * Mathf.Cos(t * 9.3f));
                    truckFlickerLight.intensity = 16f * flick;
                }
            }
        }

        void Update()
        {
            if (FilmLink.Paused) return;

            if (lightningEnergy > 0.001f)
            {
                lightningEnergy = Mathf.MoveTowards(lightningEnergy, 0f, Time.deltaTime * 2.8f);
                if (keyLight)
                {
                    keyLight.intensity = baseKeyIntensity + lightningEnergy * 2.6f;
                    keyLight.color = Color.Lerp(baseKeyColor, new Color(0.86f, 0.92f, 1f), lightningEnergy * 0.7f);
                }
                RenderSettings.fogColor = Color.Lerp(baseFogColor, new Color(0.45f, 0.52f, 0.62f), lightningEnergy * 0.55f);
            }
            else if (keyLight && Mathf.Abs(keyLight.intensity - baseKeyIntensity) > 0.01f)
            {
                keyLight.intensity = baseKeyIntensity;
                keyLight.color = baseKeyColor;
                RenderSettings.fogColor = baseFogColor;
            }

            // Distance-cull far practical point lights so dynamic light count stays modest
            lightCheckTimer -= Time.deltaTime;
            if (lightCheckTimer <= 0f && practicalLights != null && FilmLink.View)
            {
                lightCheckTimer = 0.25f;
                Vector3 camPos = FilmLink.View.transform.position;
                float maxDistSq = qualityTier == DistrictQualityTier.Low ? 52f * 52f
                                : qualityTier == DistrictQualityTier.Medium ? 82f * 82f
                                : 115f * 115f;
                for (int i = 0; i < practicalLights.Length; i++)
                {
                    var l = practicalLights[i];
                    if (!l) continue;
                    bool keep = (qualityTier != DistrictQualityTier.Low || i % 2 == 0)
                                && (l.transform.position - camPos).sqrMagnitude <= maxDistSq;
                    if (l.enabled != keep) l.enabled = keep;
                }
            }
        }
    }
}
