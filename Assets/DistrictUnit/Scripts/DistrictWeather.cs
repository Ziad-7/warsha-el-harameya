using UnityEngine;

namespace Harameya.District
{
    /// <summary>
    /// Layered December 2006 storm system: camera-following rain streaks, puddle splashes,
    /// textile mill steam plumes, overhead shelter occlusion (keeps rain out of interiors & cabins),
    /// and occasional lightning synced to remote thunder.
    /// </summary>
    public sealed class DistrictWeather : MonoBehaviour
    {
        public ParticleSystem rainNear;
        public ParticleSystem rainFar;
        public ParticleSystem puddleSplash;
        public ParticleSystem[] steamPlumes;
        public InteriorZone[] interiors;
        public DistrictLighting lighting;
        public DistrictAudio districtAudio;
        public Material wetRoadMaterial;

        [Header("Weather Tuning")]
        public float nearEmissionRate = 340f;
        public float farEmissionRate = 220f;
        public float splashEmissionRate = 55f;
        public float minLightningDelay = 19f;
        public float maxLightningDelay = 34f;

        float nextLightningTimer = 14f;
        float pendingThunderTimer = -1f;
        float rainScale = 1f;
        float ripplePhase;
        bool inVehicle;
        bool sheltered;

        public bool IsSheltered => sheltered;
        public bool IsInVehicle => inVehicle;
        public float RainScale => rainScale;

        public void SetInVehicle(bool inside) => inVehicle = inside;

        public void SetQualityScale(DistrictQualityTier tier)
        {
            rainScale = tier == DistrictQualityTier.Low ? 0.35f
                      : tier == DistrictQualityTier.Medium ? 0.70f
                      : 1.0f;
        }

        void Update()
        {
            if (FilmLink.Paused)
            {
                PauseSystems(true);
                return;
            }
            PauseSystems(false);

            Transform cam = FilmLink.View ? FilmLink.View.transform : null;
            if (!cam) return;

            Vector3 camPos = cam.position;

            // Detect interior zone or overhead roof via short upward raycast
            sheltered = false;
            if (interiors != null)
            {
                for (int i = 0; i < interiors.Length; i++)
                {
                    if (interiors[i] && interiors[i].ContainsWorldPoint(camPos))
                    {
                        sheltered = true;
                        break;
                    }
                }
            }
            if (!sheltered && !inVehicle)
            {
                if (Physics.Raycast(camPos + Vector3.up * 0.2f, Vector3.up, 18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    sheltered = true;
            }

            // Subtle wet puddle normal shimmer during rainfall
            if (wetRoadMaterial)
            {
                ripplePhase += Time.deltaTime * 0.018f;
                wetRoadMaterial.SetTextureOffset("_BumpMap", new Vector2(Mathf.Sin(ripplePhase) * 0.025f, ripplePhase));
            }

            // Follow camera horizontally, stay cleanly above head outside
            Vector3 follow = new(camPos.x, Mathf.Max(0f, camPos.y) + 9.5f, camPos.z);
            if (rainNear)
            {
                rainNear.transform.position = follow;
                var em = rainNear.emission;
                em.rateOverTime = (sheltered || inVehicle) ? 0f : nearEmissionRate * rainScale;
            }
            if (rainFar)
            {
                rainFar.transform.position = new Vector3(camPos.x, Mathf.Max(0f, camPos.y) + 12.5f, camPos.z);
                var em = rainFar.emission;
                em.rateOverTime = sheltered ? farEmissionRate * 0.25f * rainScale : farEmissionRate * rainScale;
            }
            if (puddleSplash)
            {
                puddleSplash.transform.position = new Vector3(camPos.x, 0.04f, camPos.z);
                var em = puddleSplash.emission;
                em.rateOverTime = (sheltered && !inVehicle) ? 0f : splashEmissionRate * rainScale;
            }

            // Occasional distant storm lightning + delayed thunder
            nextLightningTimer -= Time.deltaTime;
            if (nextLightningTimer <= 0f)
            {
                nextLightningTimer = Random.Range(minLightningDelay, maxLightningDelay);
                float strength = Random.Range(0.55f, 1.0f);
                if (lighting) lighting.TriggerLightning(strength);
                pendingThunderTimer = Random.Range(0.75f, 2.1f);
            }
            if (pendingThunderTimer > 0f)
            {
                pendingThunderTimer -= Time.deltaTime;
                if (pendingThunderTimer <= 0f && districtAudio)
                    districtAudio.PlayThunder();
            }
        }

        void PauseSystems(bool paused)
        {
            if (rainNear) { if (paused && rainNear.isPlaying) rainNear.Pause(); else if (!paused && rainNear.isPaused) rainNear.Play(); }
            if (rainFar) { if (paused && rainFar.isPlaying) rainFar.Pause(); else if (!paused && rainFar.isPaused) rainFar.Play(); }
            if (puddleSplash) { if (paused && puddleSplash.isPlaying) puddleSplash.Pause(); else if (!paused && puddleSplash.isPaused) puddleSplash.Play(); }
            if (steamPlumes != null)
            {
                foreach (var s in steamPlumes)
                {
                    if (!s) continue;
                    if (paused && s.isPlaying) s.Pause();
                    else if (!paused && s.isPaused) s.Play();
                }
            }
        }
    }
}
