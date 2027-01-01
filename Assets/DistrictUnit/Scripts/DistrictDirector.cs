using UnityEngine;

namespace Harameya.District
{
    /// <summary>
    /// Root controller for El-Marsa District.prefab.
    /// Registers every shared FilmLink anchor and inactive vehicle template on Enable,
    /// deterministically samples the 60s Intro (crossing barriers, ENR yellow train,
    /// background convoy truck), Play state, and Finale ferry departure.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DistrictDirector : MonoBehaviour
    {
        [Header("Registered Anchors")]
        public Transform spawnPoint;
        public Transform carStart;
        public Transform millAnchor;
        public Transform marketAnchor;
        public Transform payrollAnchor;
        public Transform vanStop;
        public Transform vanDoor;
        public Transform ferryAnchor;
        public Transform ferryDeck;

        [Header("Gameplay Data Roots")]
        public Transform laneNodes;
        public Transform coverPoints;
        public Transform patrolPoints;
        public Transform pedestrianPaths;
        public Transform parkingBays;
        public Transform streetStops;
        public Transform mapStreets;
        public Transform mapBlocks;
        public Transform marketLife;

        [Header("Inactive Vehicle Templates")]
        public Transform sedanModel;
        public Transform vanModel;
        public Transform taxiModel;
        public Transform pickupModel;
        public Transform coachModel;

        [Header("Scripted World Elements")]
        public Transform crossingBarrierNorth;
        public Transform crossingBarrierSouth;
        public Transform yellowTrain;
        public Transform convoyTruck;
        public Transform convoyEscortCar;
        public Transform ferryBowRamp;
        public Transform[] ferryRopes;
        public Material waterMaterial;

        [Header("Subsystems")]
        public DistrictLighting lighting;
        public DistrictWeather weather;
        public DistrictAudio districtAudio;

        bool sentTrainPass;
        bool sentCrossingClear;
        Vector3 ferryRestPos;
        bool capturedFerryRest;
        bool batchedRuntime;
        Quaternion[] ropeRestRot;
        static readonly int WakeProp = Shader.PropertyToID("_WakeAmount");
        static readonly int FerryPosProp = Shader.PropertyToID("_FerryPos");

        void Start()
        {
            ApplyRuntimeStaticBatching();
        }

        void ApplyRuntimeStaticBatching()
        {
            if (batchedRuntime) return;
            batchedRuntime = true;
            var geo = transform.Find("Geometry");
            if (!geo) return;
            var list = new System.Collections.Generic.List<GameObject>(1024);
            void Collect(Transform t)
            {
                if (!t || t == ferryDeck || t == yellowTrain || t == convoyTruck || t == convoyEscortCar) return;
                string n = t.name;
                if (n.StartsWith("Pry_") || n.StartsWith("GateLeaf") || n.StartsWith("MooringRope") || n.StartsWith("Barrier") || n == "NileWater") return;
                if (t.GetComponent<LODGroup>()) return;
                if (t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable && t.TryGetComponent<MeshRenderer>(out var mr) && mr.sharedMaterial && mr.sharedMaterial.renderQueue < 2500)
                    list.Add(t.gameObject);
                for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i));
            }
            Collect(geo);
            if (list.Count > 1)
                StaticBatchingUtility.Combine(list.ToArray(), geo.gameObject);
        }

        void OnEnable()
        {
            RegisterIfSet("Spawn", spawnPoint);
            RegisterIfSet("CarStart", carStart);
            RegisterIfSet("Mill", millAnchor);
            RegisterIfSet("Market", marketAnchor);
            RegisterIfSet("Payroll", payrollAnchor);
            RegisterIfSet("VanStop", vanStop);
            RegisterIfSet("VanDoor", vanDoor);
            RegisterIfSet("Ferry", ferryAnchor);
            RegisterIfSet("FerryDeck", ferryDeck);

            RegisterIfSet("LaneNodes", laneNodes);
            RegisterIfSet("Cover", coverPoints);
            RegisterIfSet("Patrol", patrolPoints);
            RegisterIfSet("Pedestrians", pedestrianPaths);
            RegisterIfSet("Parking", parkingBays);
            RegisterIfSet("StreetStops", streetStops);
            RegisterIfSet("MapStreets", mapStreets);
            RegisterIfSet("MapBlocks", mapBlocks);
            RegisterIfSet("MarketLife", marketLife);

            RegisterIfSet("SedanModel", sedanModel);
            RegisterIfSet("VanModel", vanModel);
            RegisterIfSet("TaxiModel", taxiModel);
            RegisterIfSet("PickupModel", pickupModel);
            RegisterIfSet("CoachModel", coachModel);

            FilmLink.Ready += HandleReady;
            FilmLink.Changed += HandleStageChanged;
            FilmLink.Signal += HandleSignal;
        }

        void OnDisable()
        {
            FilmLink.Ready -= HandleReady;
            FilmLink.Changed -= HandleStageChanged;
            FilmLink.Signal -= HandleSignal;
        }

        static void RegisterIfSet(string id, Transform t)
        {
            if (t) FilmLink.Register(id, t);
        }

        void CaptureRest()
        {
            if (ferryDeck && !capturedFerryRest)
            {
                ferryRestPos = ferryDeck.localPosition;
                capturedFerryRest = true;
            }
            if (ferryRopes != null && ropeRestRot == null)
            {
                ropeRestRot = new Quaternion[ferryRopes.Length];
                for (int i = 0; i < ferryRopes.Length; i++)
                    if (ferryRopes[i]) ropeRestRot[i] = ferryRopes[i].localRotation;
            }
        }

        void HandleReady()
        {
            CaptureRest();
            sentTrainPass = false;
            sentCrossingClear = false;
            Sample(FilmLink.ShotTime, FilmLink.Stage, false);
        }

        void HandleStageChanged(Phase phase)
        {
            CaptureRest();
            if (phase == Phase.Intro)
            {
                sentTrainPass = false;
                sentCrossingClear = false;
                if (weather) weather.SetInVehicle(true);
            }
            else if (phase == Phase.Play)
            {
                // Ensure crossing is clear and ferry is stationary at exact gameplay coordinates
                if (ferryDeck && capturedFerryRest) ferryDeck.localPosition = ferryRestPos;
                if (ferryBowRamp) ferryBowRamp.localRotation = Quaternion.identity;
            }
            else if (phase == Phase.Finale)
            {
                if (weather) weather.SetInVehicle(false);
            }
            Sample(FilmLink.ShotTime, phase, true);
        }

        void HandleSignal(string key, Vector3 pos)
        {
            if (key == "VehicleEnter")
            {
                if (weather) weather.SetInVehicle(true);
            }
            else if (key == "VehicleExit" || key == "ExitCar" || key == "CheckpointRestore")
            {
                if (weather) weather.SetInVehicle(false);
            }
        }

        void Update()
        {
            if (FilmLink.Paused) return;
            Sample(FilmLink.ShotTime, FilmLink.Stage, true);
        }

        /// <summary>
        /// Deterministic timeline sampling — safe to seek directly to any ShotTime.
        /// </summary>
        public void Sample(float t, Phase stage, bool emitSignals)
        {
            CaptureRest();

            if (stage == Phase.Intro)
            {
                // Railway barriers lower 20..24s, hold down 24..35s, raise 35..39s
                float downAmount = 0f;
                if (t >= 20f && t < 24f) downAmount = Mathf.SmoothStep(0f, 1f, (t - 20f) / 4f);
                else if (t >= 24f && t < 35f) downAmount = 1f;
                else if (t >= 35f && t < 39f) downAmount = Mathf.SmoothStep(1f, 0f, (t - 35f) / 4f);
                ApplyBarriers(downAmount);

                // Yellow ENR train crosses x=-94, z=-115 between 26s and 34s
                if (yellowTrain)
                {
                    bool visible = t >= 23f && t <= 38f;
                    yellowTrain.gameObject.SetActive(visible);
                    if (visible)
                    {
                        float z = Mathf.Lerp(-215f, 18f, Mathf.InverseLerp(23f, 38f, t));
                        yellowTrain.position = new Vector3(-94f, 0.18f, z);
                    }
                }

                // Background convoy truck moves ahead of crossing and turns south out of the shot
                if (convoyTruck)
                {
                    bool truckVis = t >= 12f && t <= 48f;
                    convoyTruck.gameObject.SetActive(truckVis);
                    if (truckVis)
                    {
                        float tx = Mathf.Lerp(-168f, -101f, Mathf.Clamp01((t - 12f) / 14f));
                        float tz = -115f;
                        float yaw = 90f;
                        if (t > 26f)
                        {
                            float turnU = Mathf.Clamp01((t - 26f) / 12f);
                            tx = Mathf.Lerp(-101f, -99f, turnU);
                            tz = Mathf.Lerp(-115f, -142f, turnU * turnU);
                            yaw = Mathf.Lerp(90f, 175f, Mathf.SmoothStep(0f, 1f, turnU));
                        }
                        convoyTruck.SetPositionAndRotation(new Vector3(tx, 0f, tz), Quaternion.Euler(0f, yaw, 0f));
                    }
                }
                if (convoyEscortCar)
                {
                    bool escVis = t >= 14f && t <= 45f;
                    convoyEscortCar.gameObject.SetActive(escVis);
                    if (escVis)
                    {
                        float ex = Mathf.Lerp(-195f, -138f, Mathf.Clamp01((t - 14f) / 15f));
                        if (t > 29f) ex -= (t - 29f) * 3.5f;
                        convoyEscortCar.SetPositionAndRotation(new Vector3(ex, 0f, -112.5f), Quaternion.Euler(0f, 90f, 0f));
                    }
                }

                if (emitSignals)
                {
                    if (!sentTrainPass && t >= 26f)
                    {
                        sentTrainPass = true;
                        FilmLink.Send("TrainPass", new Vector3(-94f, 0f, -115f));
                    }
                    if (!sentCrossingClear && t >= 34f)
                    {
                        sentCrossingClear = true;
                        FilmLink.Send("CrossingClear", new Vector3(-94f, 0f, -115f));
                    }
                }
            }
            else
            {
                // Play / Menu / Finale / Results: clear boulevard crossing
                ApplyBarriers(0f);
                if (yellowTrain) yellowTrain.gameObject.SetActive(false);
                if (convoyTruck) convoyTruck.gameObject.SetActive(false);
                if (convoyEscortCar) convoyEscortCar.gameObject.SetActive(false);
            }

            // Ferry state
            if (ferryDeck && capturedFerryRest)
            {
                if (stage == Phase.Finale)
                {
                    float depart = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 5f));
                    float drift = depart * 22f + Mathf.Max(0f, t - 5f) * 2.2f;
                    ferryDeck.localPosition = ferryRestPos + new Vector3(drift, 0f, 0f);
                    if (ferryBowRamp) ferryBowRamp.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -38f, Mathf.Clamp01(t / 2.2f)));
                    if (waterMaterial)
                    {
                        waterMaterial.SetFloat(WakeProp, Mathf.Lerp(0.25f, 1.0f, depart));
                        waterMaterial.SetVector(FerryPosProp, ferryDeck.position);
                    }
                }
                else
                {
                    ferryDeck.localPosition = ferryRestPos;
                    if (ferryBowRamp) ferryBowRamp.localRotation = Quaternion.identity;
                    if (waterMaterial)
                    {
                        waterMaterial.SetFloat(WakeProp, 0.22f);
                        waterMaterial.SetVector(FerryPosProp, ferryDeck.position);
                    }
                }
            }

            // Gentle moving mooring rope sway on wind/tide
            if (ferryRopes != null && ropeRestRot != null)
            {
                float now = Application.isPlaying ? Time.time : t;
                for (int i = 0; i < ferryRopes.Length; i++)
                {
                    if (!ferryRopes[i]) continue;
                    float sway = Mathf.Sin(now * 1.4f + i * 1.7f) * 3.5f;
                    ferryRopes[i].localRotation = ropeRestRot[i] * Quaternion.Euler(sway, 0f, sway * 0.4f);
                }
            }

            if (lighting) lighting.SampleTimeline(t, stage);
            if (districtAudio) districtAudio.SampleTimeline(t, stage);
        }

        void ApplyBarriers(float down01)
        {
            float angle = Mathf.Lerp(78f, 0f, down01);
            if (crossingBarrierNorth) crossingBarrierNorth.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (crossingBarrierSouth) crossingBarrierSouth.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
