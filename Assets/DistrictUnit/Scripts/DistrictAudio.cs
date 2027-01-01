using UnityEngine;

namespace Harameya.District
{
    /// <summary>
    /// Spatial environmental audio engine for El-Marsa.
    /// Crossfades rain-on-street, rain-on-sheet-metal, and rain-on-car-roof smoothly
    /// based on camera position, overhead shelter, InteriorZones, and VehicleEnter/VehicleExit.
    /// Applies real raycast + directional look-away occlusion across doorways and walls,
    /// subtle loop-variation modulation, and manages spatial 3D landmark emitters.
    /// </summary>
    public sealed class DistrictAudio : MonoBehaviour
    {
        [Header("Rain Layers (2D/Head-tracked)")]
        public AudioSource rainStreet;
        public AudioSource rainMetalRoof;
        public AudioSource rainCarRoof;

        [Header("Spatial 3D Landmarks")]
        public AudioSource trainWheels;
        public AudioSource barrierMotor;
        public AudioSource crossingBell;
        public AudioSource textileLoomA;
        public AudioSource textileLoomB;
        public AudioSource marketAmbience;
        public AudioSource generatorHum;
        public AudioSource riverSlap;
        public AudioSource dockChain;
        public AudioSource bakeryOven;
        public AudioSource workshopClink;
        public AudioSource ferryIdle;
        public AudioSource ferryHorn;
        public AudioSource thunderSource;
        public AudioSource grocerRoom;
        public AudioSource repairRoom;
        public AudioSource marketVent;
        public AudioSource unloadingDistant;

        [Header("Zone References")]
        public InteriorZone[] interiors;
        public AudioLowPassFilter rainStreetFilter;
        public AudioLowPassFilter rainMetalFilter;

        [Header("Headroom Mix (leaves room for voice & gunfire)")]
        [Range(0f, 1f)] public float masterEnvVolume = 0.52f;

        bool inVehicle;
        bool wasPaused;
        bool hornPlayedFinale;
        float currentStreetVol = 0.4f;
        float currentMetalVol;
        float currentCarVol;
        float currentLowPass = 18000f;
        float modTime;
        RoofMaterialType currentRoof = RoofMaterialType.None;
        string currentZoneName = "Exterior";
        float lastLoomLpf = 18000f;
        float lastLoomGain = 1f;

        AudioSource[] spatialLandmarks;
        float[] landmarkBaseVol;
        AudioLowPassFilter[] landmarkFilters;
        float[] landmarkCurrentLpf;

        public float CurrentStreetVolume => currentStreetVol;
        public float CurrentMetalVolume => currentMetalVol;
        public float CurrentCarVolume => currentCarVol;
        public float CurrentLowPassHz => currentLowPass;
        public string CurrentZoneName => currentZoneName;
        public float LastLoomLowPassHz => lastLoomLpf;
        public float LastLoomGain => lastLoomGain;

        void Awake()
        {
            CacheLandmarks();
        }

        void CacheLandmarks()
        {
            if (spatialLandmarks != null && spatialLandmarks.Length > 0) return;
            spatialLandmarks = new[] { trainWheels, textileLoomA, textileLoomB, marketAmbience, generatorHum, riverSlap, dockChain, bakeryOven, workshopClink, ferryIdle, grocerRoom, repairRoom, marketVent, unloadingDistant };
            landmarkBaseVol = new float[spatialLandmarks.Length];
            landmarkFilters = new AudioLowPassFilter[spatialLandmarks.Length];
            landmarkCurrentLpf = new float[spatialLandmarks.Length];
            for (int i = 0; i < spatialLandmarks.Length; i++)
            {
                var s = spatialLandmarks[i];
                if (!s) continue;
                landmarkBaseVol[i] = Mathf.Max(0.28f, s.volume);
                landmarkFilters[i] = s.GetComponent<AudioLowPassFilter>();
                landmarkCurrentLpf[i] = 16000f;
            }
        }

        void OnEnable()
        {
            FilmLink.Signal += OnSignal;
            FilmLink.Changed += OnStageChanged;
        }

        void OnDisable()
        {
            FilmLink.Signal -= OnSignal;
            FilmLink.Changed -= OnStageChanged;
        }

        void Start()
        {
            CacheLandmarks();
            EnsureLoopPlaying(rainStreet);
            EnsureLoopPlaying(rainMetalRoof);
            EnsureLoopPlaying(rainCarRoof);
            EnsureLoopPlaying(textileLoomA);
            EnsureLoopPlaying(textileLoomB);
            EnsureLoopPlaying(marketAmbience);
            EnsureLoopPlaying(generatorHum);
            EnsureLoopPlaying(riverSlap);
            EnsureLoopPlaying(dockChain);
            EnsureLoopPlaying(bakeryOven);
            EnsureLoopPlaying(workshopClink);
            EnsureLoopPlaying(ferryIdle);
            EnsureLoopPlaying(grocerRoom);
            EnsureLoopPlaying(repairRoom);
            EnsureLoopPlaying(marketVent);
            EnsureLoopPlaying(unloadingDistant);
            // Randomize start times so loops never phase-lock
            RandomizeOffset(textileLoomB, 0.37f);
            RandomizeOffset(rainMetalRoof, 0.51f);
            RandomizeOffset(riverSlap, 0.29f);
            RandomizeOffset(marketAmbience, 0.63f);
            RandomizeOffset(generatorHum, 0.19f);
            RandomizeOffset(bakeryOven, 0.42f);
            RandomizeOffset(workshopClink, 0.71f);
            RandomizeOffset(ferryIdle, 0.13f);
            RandomizeOffset(grocerRoom, 0.22f);
            RandomizeOffset(repairRoom, 0.58f);
            RandomizeOffset(marketVent, 0.41f);
            RandomizeOffset(unloadingDistant, 0.77f);
        }

        void OnStageChanged(Phase stage)
        {
            if (stage == Phase.Intro)
            {
                inVehicle = true;
                hornPlayedFinale = false;
            }
            else if (stage == Phase.Finale)
            {
                inVehicle = false;
                hornPlayedFinale = false;
            }
        }

        void OnSignal(string key, Vector3 position)
        {
            if (key == "VehicleEnter") inVehicle = true;
            else if (key == "VehicleExit" || key == "ExitCar" || key == "CheckpointRestore") inVehicle = false;
        }

        public void SetInVehicle(bool inside) => inVehicle = inside;

        public void PlayThunder()
        {
            if (!thunderSource || !thunderSource.clip || FilmLink.Paused) return;
            thunderSource.volume = masterEnvVolume * Random.Range(0.45f, 0.72f);
            thunderSource.pitch = Random.Range(0.86f, 1.04f);
            thunderSource.Play();
        }

        public void PlayFerryHorn()
        {
            if (!ferryHorn || !ferryHorn.clip || FilmLink.Paused) return;
            ferryHorn.volume = masterEnvVolume * 0.82f;
            ferryHorn.Play();
        }

        public void SampleTimeline(float t, Phase stage)
        {
            bool trainMoving = stage == Phase.Intro && t >= 24.5f && t <= 35.5f;
            SetActiveLoop(trainWheels, trainMoving, masterEnvVolume * 0.78f);

            bool barrierMoving = stage == Phase.Intro && ((t >= 20f && t <= 24f) || (t >= 35f && t <= 39f));
            SetActiveLoop(barrierMotor, barrierMoving, masterEnvVolume * 0.42f);

            bool bellRinging = stage == Phase.Intro && t >= 19.5f && t <= 37.5f;
            SetActiveLoop(crossingBell, bellRinging, masterEnvVolume * 0.34f);

            if (stage == Phase.Finale && t >= 0.4f && !hornPlayedFinale)
            {
                hornPlayedFinale = true;
                PlayFerryHorn();
            }
        }

        void Update()
        {
            bool paused = FilmLink.Paused;
            if (paused != wasPaused)
            {
                wasPaused = paused;
                TogglePauseAll(paused);
            }
            if (paused) return;

            modTime += Time.deltaTime;
            // Subtle organic pitch/gust drift so looping storm and river beds never sound mechanical
            if (rainStreet) rainStreet.pitch = 0.97f + 0.045f * Mathf.Sin(modTime * 0.23f);
            if (rainMetalRoof) rainMetalRoof.pitch = 0.98f + 0.04f * Mathf.Cos(modTime * 0.31f);
            if (riverSlap) riverSlap.pitch = 0.96f + 0.05f * Mathf.Sin(modTime * 0.17f);

            if (FilmLink.View)
            {
                EvaluateAcoustics(FilmLink.View.transform.position, Time.deltaTime);
                EvaluateSpatialEmitters(FilmLink.View.transform, Time.deltaTime);
            }
        }

        /// <summary>
        /// Public so local verification harness can test doorway/interior/vehicle transitions deterministically.
        /// </summary>
        public void EvaluateAcoustics(Vector3 pos, float dt)
        {
            float targetStreet = masterEnvVolume * 0.56f;
            float targetMetal = 0f;
            float targetCar = 0f;
            float targetCutoff = 16500f;
            currentRoof = RoofMaterialType.None;
            currentZoneName = "Exterior";

            if (interiors != null)
            {
                for (int i = 0; i < interiors.Length; i++)
                {
                    var z = interiors[i];
                    if (z && z.ContainsWorldPoint(pos))
                    {
                        currentZoneName = z.zoneName;
                        currentRoof = z.roofType;
                        targetCutoff = z.lowPassHz;
                        if (z.roofType == RoofMaterialType.SheetMetal)
                        {
                            targetStreet = masterEnvVolume * (z.isCoveredExterior ? 0.24f : 0.08f);
                            targetMetal = masterEnvVolume * (z.isCoveredExterior ? 0.58f : 0.44f);
                        }
                        else
                        {
                            targetStreet = masterEnvVolume * (1f - z.muffling) * 0.48f;
                            targetMetal = 0f;
                        }
                        break;
                    }
                }
            }

            if (currentRoof == RoofMaterialType.None && !inVehicle)
            {
                if (Physics.Raycast(pos + Vector3.up * 0.15f, Vector3.up, out var hit, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    bool isMetal = hit.transform.name.StartsWith("Steel_");
                    targetCutoff = isMetal ? 3200f : 2400f;
                    targetStreet = masterEnvVolume * 0.2f;
                    targetMetal = isMetal ? masterEnvVolume * 0.48f : 0f;
                    currentZoneName = "Sheltered";
                }
            }

            if (inVehicle)
            {
                targetStreet = masterEnvVolume * 0.14f;
                targetMetal = 0f;
                targetCar = masterEnvVolume * 0.48f;
                targetCutoff = 1750f;
                currentZoneName = "VehicleCabin";
            }

            float k = 1f - Mathf.Exp(-6.5f * Mathf.Max(0.001f, dt));
            currentStreetVol = Mathf.Lerp(currentStreetVol, targetStreet, k);
            currentMetalVol = Mathf.Lerp(currentMetalVol, targetMetal, k);
            currentCarVol = Mathf.Lerp(currentCarVol, targetCar, k);
            currentLowPass = Mathf.Lerp(currentLowPass, targetCutoff, k);

            if (rainStreet) rainStreet.volume = currentStreetVol;
            if (rainMetalRoof) rainMetalRoof.volume = currentMetalVol;
            if (rainCarRoof) rainCarRoof.volume = currentCarVol;
            if (rainStreetFilter) rainStreetFilter.cutoffFrequency = currentLowPass;
            if (rainMetalFilter) rainMetalFilter.cutoffFrequency = Mathf.Max(2200f, currentLowPass * 1.4f);
        }

        /// <summary>
        /// Applies wall-raycast occlusion + directional look-away filtering to spatial landmark emitters.
        /// Turning away in a doorway or stepping inside a vehicle naturally muffles exterior sources.
        /// </summary>
        public void EvaluateSpatialEmitters(Transform view, float dt = 0.05f)
        {
            if (!view) return;
            CacheLandmarks();
            Vector3 camPos = view.position;
            Vector3 camFwd = view.forward;
            float k = 1f - Mathf.Exp(-7.0f * Mathf.Max(0.001f, dt));

            for (int i = 0; i < spatialLandmarks.Length; i++)
            {
                var s = spatialLandmarks[i];
                if (!s || (!s.isPlaying && s != textileLoomA)) continue;

                Vector3 toEmit = s.transform.position - camPos;
                float dist = toEmit.magnitude;
                if (dist > s.maxDistance + 12f) continue;

                Vector3 dir = dist > 0.01f ? toEmit / dist : camFwd;
                float facing = Vector3.Dot(camFwd, dir); // +1 looking at source, -1 looking away
                float lookFactor = Mathf.Lerp(0.58f, 1.0f, Mathf.Clamp01(facing * 0.5f + 0.5f));

                bool blocked = dist > 2.2f && Physics.Raycast(camPos, dir, dist - 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float targetLpf = blocked ? 1350f : 15500f;
                targetLpf *= Mathf.Lerp(0.62f, 1.0f, lookFactor);
                if (inVehicle) targetLpf = Mathf.Min(targetLpf, 1950f);

                float distFalloff = Mathf.Lerp(1.0f, 0.35f, Mathf.Clamp01(dist / Mathf.Max(1f, s.maxDistance)));
                float gain = (blocked ? 0.52f : 1.0f) * lookFactor * (inVehicle ? 0.55f : 1.0f);

                landmarkCurrentLpf[i] = Mathf.Lerp(landmarkCurrentLpf[i], Mathf.Max(650f, targetLpf * distFalloff + 450f * (1f - distFalloff)), k);
                if (landmarkFilters[i]) landmarkFilters[i].cutoffFrequency = landmarkCurrentLpf[i];
                s.volume = landmarkBaseVol[i] * masterEnvVolume * gain;

                if (s == textileLoomA)
                {
                    lastLoomLpf = landmarkCurrentLpf[i];
                    lastLoomGain = gain;
                }
            }
        }

        static void EnsureLoopPlaying(AudioSource s)
        {
            if (!s || !s.clip) return;
            s.loop = true;
            if (!s.isPlaying) s.Play();
        }

        static void RandomizeOffset(AudioSource s, float frac)
        {
            if (!s || !s.clip) return;
            s.time = s.clip.length * Mathf.Clamp01(frac);
        }

        static void SetActiveLoop(AudioSource s, bool active, float vol)
        {
            if (!s || !s.clip) return;
            s.loop = true;
            s.volume = active ? vol : 0f;
            if (active && !s.isPlaying) s.Play();
            else if (!active && s.isPlaying) s.Pause();
        }

        void TogglePauseAll(bool pause)
        {
            var all = GetComponentsInChildren<AudioSource>(true);
            foreach (var a in all)
            {
                if (!a) continue;
                if (pause) a.Pause();
                else if (a.loop) a.UnPause();
            }
        }
    }
}
