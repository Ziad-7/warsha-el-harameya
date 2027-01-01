using System.Collections.Generic;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Master runtime controller for Assets/CastUnit/Resources/Film/Cast.prefab.
    /// Implements the full Harameya.FilmLink contract:
    /// - Clones SedanModel -> HeroCar and VanModel -> PrisonVan on FilmLink.Ready
    /// - Registers HeroCar, PrisonVan, ZiadEyes, SeifEyes, GomaaEyes, HeshamEyes,
    ///   Tape, FlashbackWrist, FlashbackTape, LeftGrip, RightGrip, GuardModel, CivilianModel
    /// - Deterministically samples Mission 01 Intro (0..60s) and Finale (0..16s) from FilmLink.ShotTime
    /// - Handles seamless Play handoff, Ziad FP arms, Gomaa/Seif motivated exit, Hesham Rescue & Escort,
    ///   CheckpointRestore, and VehicleEnter/VehicleExit.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CastDirector : MonoBehaviour
    {
        [Header("Primary Mission 01 Cast")]
        public CastActor Ziad;
        public CastActor Seif;
        public CastActor Gomaa;
        public CastActor Hesham;

        [Header("Extended Team Cast (Preserved for Later Missions)")]
        public CastActor Essmat;
        public CastActor Fathallah;
        public CastActor Wageeh;

        [Header("First-Person Arms & NPC Templates")]
        public FirstPersonArmsController FirstPersonArms;
        public GameObject GuardTemplate;
        public GameObject CivilianTemplate;

        [Header("Props & Audio")]
        public CastFoleyPlayer Foley;
        public Material DarkMetalMat;
        public Material BrushedMetalMat;
        public Material CassetteMat;
        public Material DeskWoodMat;
        public Material CaptorSleeveMat;
        public Material CaptorSkinMat;
        public Material PayrollCaseMat;

        // Runtime cloned vehicles & sockets
        private Transform _heroCar;
        private Transform _prisonVan;
        private VehicleSockets _heroSockets;
        private VehicleSockets _vanSockets;

        // Narrative props built on Ready
        private Transform _propsRoot;
        private CastPropsBuilder.CassetteDeckRig _introTapeDeck;
        private Transform _flashbackRoot;
        private CastPropsBuilder.CassetteDeckRig _flashbackTapeDeck;
        private CastPropsBuilder.CaptorHandRig _captorHand;
        private Transform _flashbackWristAnchor;
        private GameObject _payrollCaseProp;
        private CastPropsBuilder.CassetteDeckRig _finaleTapeDeck;

        // Shared spatial coordinates from contract
        private static readonly Vector3 RoadStartPos = new Vector3(-185f, 0f, -115f);
        private static readonly Vector3 CarStartPos = new Vector3(-123f, 0f, -115f);
        private static readonly Quaternion EastRot = Quaternion.Euler(0f, 90f, 0f);
        private static readonly Vector3 VanStopPos = new Vector3(45f, 0f, 12f);
        private static readonly Vector3 FlashbackPos = new Vector3(-10f, 2f, 65f);
        private static readonly Vector3 FallbackFerryPos = new Vector3(200f, 0f, 72f);

        // Sedan exact seated head coordinates (vehicle local space, +Z forward)
        private static readonly Vector3 DriverHeadLocal = new Vector3(-0.40f, 1.18f, 0.32f);
        private static readonly Vector3 PassengerHeadLocal = new Vector3(0.40f, 1.18f, 0.32f);
        private static readonly Vector3 RearLeftHeadLocal = new Vector3(-0.40f, 1.16f, -0.66f);

        // Play state tracking
        private bool _readyDone;
        private bool _heshamFreed;
        private bool _heshamInVehicle;
        private float _playElapsed;
        private float _exitElapsed;
        private bool _exitedSeats;
        private Vector3 _heshamLastPos;
        private float _heshamLastYaw;
        private float _heshamAnimTime;
        private bool _heshamPosInit;

        private struct VehicleSockets
        {
            public Transform Root;
            public Transform SeatFL, SeatFR, SeatRL, SeatRR;
            public Transform DoorFL, DoorFR, DoorRL, DoorRR, RearDoor, RearGlass;
            public Transform WheelFL, WheelFR, WheelRL, WheelRR;
            public Transform Steering, WiperL, WiperR;
            public Renderer BrakeL, BrakeR;
            public Quaternion WiperLBase, WiperRBase, SteeringBase;

            public static VehicleSockets Scan(Transform root)
            {
                var s = new VehicleSockets { Root = root };
                if (!root) return s;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "SeatFL": s.SeatFL = t; break;
                        case "SeatFR": s.SeatFR = t; break;
                        case "SeatRL": s.SeatRL = t; break;
                        case "SeatRR": s.SeatRR = t; break;
                        case "DoorFL": s.DoorFL = t; break;
                        case "DoorFR": s.DoorFR = t; break;
                        case "DoorRL": s.DoorRL = t; break;
                        case "DoorRR": s.DoorRR = t; break;
                        case "RearDoor": s.RearDoor = t; break;
                        case "RearGlass": s.RearGlass = t; break;
                        case "WheelFL": s.WheelFL = t; break;
                        case "WheelFR": s.WheelFR = t; break;
                        case "WheelRL": s.WheelRL = t; break;
                        case "WheelRR": s.WheelRR = t; break;
                        case "Steering": s.Steering = t; s.SteeringBase = t.localRotation; break;
                        case "WiperL": s.WiperL = t; s.WiperLBase = t.localRotation; break;
                        case "WiperR": s.WiperR = t; s.WiperRBase = t.localRotation; break;
                        case "BrakeL": s.BrakeL = t.GetComponentInChildren<Renderer>(true); break;
                        case "BrakeR": s.BrakeR = t.GetComponentInChildren<Renderer>(true); break;
                    }
                }
                return s;
            }
        }

        private void OnEnable()
        {
            AttachFilmLink();
        }

        private void OnDisable()
        {
            DetachFilmLink();
        }

        public void AttachFilmLink()
        {
            FilmLink.Ready -= HandleReady;
            FilmLink.Changed -= HandleStageChanged;
            FilmLink.Signal -= HandleSignal;
            FilmLink.Ready += HandleReady;
            FilmLink.Changed += HandleStageChanged;
            FilmLink.Signal += HandleSignal;
        }

        public void DetachFilmLink()
        {
            FilmLink.Ready -= HandleReady;
            FilmLink.Changed -= HandleStageChanged;
            FilmLink.Signal -= HandleSignal;
        }

        private void OnDestroy()
        {
            if (_heroCar) Destroy(_heroCar.gameObject);
            if (_prisonVan) Destroy(_prisonVan.gameObject);
        }

        private void HandleReady()
        {
            if (_readyDone) return;
            _readyDone = true;

            // Keep extended team actors parked/inactive during Mission 01 (preserved cleanly for later missions)
            if (Essmat) Essmat.gameObject.SetActive(false);
            if (Fathallah) Fathallah.gameObject.SetActive(false);
            if (Wageeh) Wageeh.gameObject.SetActive(false);

            // 1. Clone District vehicle templates (SedanModel -> HeroCar, VanModel -> PrisonVan)
            _heroCar = CloneVehicleTemplate("SedanModel", "HeroCar", RoadStartPos, EastRot);
            _prisonVan = CloneVehicleTemplate("VanModel", "PrisonVan", VanStopPos, EastRot);
            _heroSockets = VehicleSockets.Scan(_heroCar);
            _vanSockets = VehicleSockets.Scan(_prisonVan);
            OpenRearWindow();
            foreach(var actor in new[]{Ziad,Gomaa,Hesham,Seif}){
                // A flexible neck insert bridges the trimmed scan to the collar during head turns.
                var neck = new GameObject("CollarInsert",typeof(MeshFilter),typeof(MeshRenderer));
                neck.transform.SetParent(actor.Skeleton.Neck,false);
                var mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
                var size = mesh.bounds.size;
                neck.transform.localPosition = new Vector3(0,.005f,-.003f);
                neck.transform.localScale = new Vector3(.112f/size.x,.143f/size.y,.115f/size.z);
                neck.GetComponent<MeshFilter>().sharedMesh = mesh;
                neck.GetComponent<MeshRenderer>().sharedMaterial = CaptorSkinMat;
                actor.NeckInsert = neck;
            }
            if(Hesham.Handcuffs){
                var cuff = Hesham.Handcuffs;
                cuff.transform.GetChild(0).localScale = cuff.CuffR.transform.localScale = new Vector3(.092f,.017f,.083f);
            }

            // 2. Build narrative props (Tape, Flashback desk/tape/captor hand, Finale deck tape & payroll case)
            BuildProps();

            // 3. Register all binding FilmLink anchors
            RegisterSafe("HeroCar", _heroCar);
            RegisterSafe("PrisonVan", _prisonVan);

            if (Ziad && Ziad.Skeleton) RegisterSafe("ZiadEyes", Ziad.Skeleton.EyesAnchor);
            if (Seif && Seif.Skeleton) RegisterSafe("SeifEyes", Seif.Skeleton.EyesAnchor);
            if (Gomaa && Gomaa.Skeleton) RegisterSafe("GomaaEyes", Gomaa.Skeleton.EyesAnchor);
            if (Hesham && Hesham.Skeleton) RegisterSafe("HeshamEyes", Hesham.Skeleton.EyesAnchor);

            if (_introTapeDeck != null) RegisterSafe("Tape", _introTapeDeck.Root);
            if (_finaleTapeDeck != null) RegisterSafe("FinaleTape", _finaleTapeDeck.Root);
            if (_flashbackWristAnchor) RegisterSafe("FlashbackWrist", _flashbackWristAnchor);
            if (_flashbackTapeDeck != null) RegisterSafe("FlashbackTape", _flashbackTapeDeck.Root);

            if (FirstPersonArms)
            {
                RegisterSafe("LeftGrip", FirstPersonArms.LeftGrip);
                RegisterSafe("RightGrip", FirstPersonArms.RightGrip);
                FirstPersonArms.SetVisible(false);
            }

            if (GuardTemplate)
            {
                GuardTemplate.SetActive(false);
                RegisterSafe("GuardModel", GuardTemplate.transform);
            }
            if (CivilianTemplate)
            {
                CivilianTemplate.SetActive(false);
                RegisterSafe("CivilianModel", CivilianTemplate.transform);
            }

            // Initialize at t=0 Intro state so anchors are valid immediately
            SampleIntro(0f);
        }

        private Transform CloneVehicleTemplate(string templateKey, string cloneName, Vector3 fallbackPos, Quaternion fallbackRot)
        {
            Transform tpl = FilmLink.Find(templateKey);
            GameObject clone;
            if (tpl)
            {
                clone = Instantiate(tpl.gameObject, fallbackPos, fallbackRot);
                clone.name = cloneName;
                clone.SetActive(true);
            }
            else
            {
                Debug.LogWarning($"[CastUnit] Missing District template '{templateKey}' on FilmLink.Ready — spawning exact-spec fallback shell for '{cloneName}'.");
                clone = BuildFallbackVehicleShell(cloneName, templateKey == "VanModel");
                clone.transform.SetPositionAndRotation(fallbackPos, fallbackRot);
            }
            return clone.transform;
        }

        private GameObject BuildFallbackVehicleShell(string name, bool isVan)
        {
            var root = new GameObject(name);
            Vector3 dims = isVan ? new Vector3(2.0f, 2.45f, 5.4f) : new Vector3(1.8f, 1.48f, 4.5f);
            void Child(string n, Vector3 p)
            {
                var c = new GameObject(n);
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = p;
            }
            Child("SeatFL", new Vector3(-0.40f, 0.56f, 0.28f));
            Child("SeatFR", new Vector3(0.40f, 0.56f, 0.28f));
            Child("SeatRL", new Vector3(-0.40f, 0.56f, -0.68f));
            Child("SeatRR", new Vector3(0.40f, 0.56f, -0.68f));
            Child("DoorFL", new Vector3(-dims.x * 0.5f, 0.65f, 0.85f));
            Child("DoorFR", new Vector3(dims.x * 0.5f, 0.65f, 0.85f));
            Child("Steering", new Vector3(-0.40f, 0.90f, 0.72f));
            Child("WiperL", new Vector3(-0.35f, 0.92f, 1.12f));
            Child("WiperR", new Vector3(0.25f, 0.92f, 1.12f));
            if (isVan)
            {
                Child("RearGlass", new Vector3(0f, 1.62f, -dims.z * 0.49f));
                Child("RearDoor", new Vector3(0f, 1.15f, -dims.z * 0.5f));
            }
            return root;
        }

        // The district door has one continuous steel plate behind the glass.
        // Keep the hinge and pane, frame the opening with four solid strips.
        private void OpenRearWindow()
        {
            var glass = _vanSockets.RearGlass;
            if (!glass || !glass.parent) return;
            var panel = glass.parent.Find("Steel_RearPanel");
            if (!panel) return;
            var hinge = panel.parent;
            void Strip(string id,float x,float y,float w,float h) {
                var part = Instantiate(panel,hinge,false);
                part.name = id;
                part.localPosition = new Vector3(x,y,0);
                part.localScale = new Vector3(w,h,.09f);
            }
            Strip("Steel_Lintel",.88f,.535f,1.76f,.11f);
            Strip("Steel_Left",.17f,.25f,.34f,.46f);
            Strip("Steel_Right",1.59f,.25f,.34f,.46f);
            panel.localPosition = new Vector3(.88f,-.385f,0);
            panel.localScale = new Vector3(1.76f,.81f,.09f);
            foreach(Transform bar in glass){
                if(bar.name=="Bar"){
                    if(Mathf.Abs(bar.localPosition.x)<.01f)bar.gameObject.SetActive(false);
                    else bar.localPosition += Vector3.right * Mathf.Sign(bar.localPosition.x)*.03f;
                } else if(bar.name=="GlassPane" && bar.TryGetComponent<Renderer>(out var pane)){
                    var props=new MaterialPropertyBlock();
                    props.SetColor("_BaseColor",new Color(.10f,.19f,.23f,.13f));
                    pane.SetPropertyBlock(props);
                }
            }
        }

        private void BuildProps()
        {
            _propsRoot = new GameObject("CastProps").transform;
            _propsRoot.SetParent(transform, false);

            // 0-6s macro cassette deck (placed at clean world spot near origin/car dashboard)
            _introTapeDeck = CastPropsBuilder.CreateCassetteDeck(_propsRoot, "TapeDeck_Intro", DarkMetalMat, BrushedMetalMat, CassetteMat);
            _introTapeDeck.Root.position = new Vector3(-185f, 1.05f, -115f);

            // 6-15s freight office flashback at exact shared coordinate (-10, 2, 65)
            _flashbackRoot = new GameObject("FlashbackFreightOffice").transform;
            _flashbackRoot.SetParent(_propsRoot, false);
            _flashbackRoot.position = FlashbackPos;

            CastPropsBuilder.CreateFlashbackDeskSurface(_flashbackRoot, DeskWoodMat);
            _flashbackTapeDeck = CastPropsBuilder.CreateCassetteDeck(_flashbackRoot, "FlashbackTape", DarkMetalMat, BrushedMetalMat, CassetteMat);
            _flashbackTapeDeck.Root.localPosition = new Vector3(0.16f, 0.002f, 0.04f);
            _flashbackTapeDeck.Root.localRotation = Quaternion.Euler(0f, -16f, 0f);

            _flashbackWristAnchor = new GameObject("FlashbackWrist").transform;
            _flashbackWristAnchor.SetParent(_flashbackRoot, false);
            _flashbackWristAnchor.localPosition = new Vector3(-0.14f, 0.055f, -0.02f);

            _captorHand = CastPropsBuilder.CreateCaptorHand(_flashbackRoot, CaptorSleeveMat, CaptorSkinMat);
            _captorHand.Root.localPosition = new Vector3(0.42f, 0.14f, 0.34f);

            // Finale deck tape recorder & optional yellow steel payroll case
            _finaleTapeDeck = CastPropsBuilder.CreateCassetteDeck(_propsRoot, "FinaleTapeDeck", DarkMetalMat, BrushedMetalMat, CassetteMat);
            _finaleTapeDeck.Root.gameObject.SetActive(false);
            CastPropsBuilder.MakeStand(_finaleTapeDeck.Root,DeskWoodMat,BrushedMetalMat);

            _payrollCaseProp = CastPropsBuilder.CreatePayrollCase(_propsRoot, PayrollCaseMat, BrushedMetalMat);
            _payrollCaseProp.SetActive(false);
        }

        private static void RegisterSafe(string id, Transform t)
        {
            if (!t) return;
            if (FilmLink.Find(id) == t) return;
            FilmLink.Register(id, t);
        }

        private void HandleStageChanged(Phase phase)
        {
            if (!_readyDone) HandleReady();
            if (Foley) Foley.ResetCueTrackers();

            switch (phase)
            {
                case Phase.Intro:
                    _heshamFreed = false;
                    _heshamInVehicle = false;
                    _exitedSeats = false;
                    _playElapsed = 0f;
                    _exitElapsed = 0f;
                    if (FirstPersonArms) FirstPersonArms.SetVisible(false);
                    if (_finaleTapeDeck != null) _finaleTapeDeck.Root.gameObject.SetActive(false);
                    if (_payrollCaseProp) _payrollCaseProp.SetActive(false);
                    ShowAllHeroActors(true);
                    SampleIntro(FilmLink.ShotTime);
                    break;

                case Phase.Play:
                    EnterPlayMode(false);
                    break;

                case Phase.Finale:
                    if (FirstPersonArms) FirstPersonArms.SetVisible(false);
                    ShowAllHeroActors(true);
                    if (Hesham && Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                    SampleFinale(FilmLink.ShotTime);
                    break;

                case Phase.Menu:
                case Phase.Results:
                    if (FirstPersonArms) FirstPersonArms.SetVisible(false);
                    break;
            }
        }

        private void HandleSignal(string key, Vector3 worldPos)
        {
            switch (key)
            {
                case "CheckpointRestore":
                    EnterPlayMode(true);
                    break;

                case "Rescue":
                    if (!_heshamFreed)
                    {
                        _heshamFreed = true;
                        _heshamInVehicle = false;
                        if (Hesham && Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                        if (Foley) Foley.PlayCue(Foley.CuffClink, 0.85f);
                        SyncHeshamToEscortImmediate();
                    }
                    break;

                case "VehicleEnter":
                    if (_heshamFreed) _heshamInVehicle = true;
                    break;

                case "VehicleExit":
                    if (_heshamFreed) _heshamInVehicle = false;
                    break;

                case "ExitCar":
                    // Ensure Gomaa & Seif are definitely cleared out of active car seats
                    if (!_exitedSeats && _exitElapsed < 0.05f) _exitElapsed = 0.05f;
                    break;
            }
        }

        private void ShowAllHeroActors(bool show)
        {
            if (Ziad) { Ziad.gameObject.SetActive(show); Ziad.SetBodyVisible(show, show); }
            if (Seif) { Seif.gameObject.SetActive(show); Seif.SetBodyVisible(show, show); }
            if (Gomaa) { Gomaa.gameObject.SetActive(show); Gomaa.SetBodyVisible(show, show); }
            if (Hesham) { Hesham.gameObject.SetActive(show); Hesham.SetBodyVisible(show, show); }
        }

        private void EnterPlayMode(bool isCheckpointRestore)
        {
            _playElapsed = 0f;
            _exitElapsed = 0f;

            // Ensure PrisonVan is cleanly at VanStop & HeroCar at CarStart if skipped/checkpointed
            Transform vanStop = FilmLink.Find("VanStop");
            Vector3 vPos = vanStop ? vanStop.position : VanStopPos;
            Quaternion vRot = vanStop ? vanStop.rotation : EastRot;
            if (_prisonVan) _prisonVan.SetPositionAndRotation(vPos, vRot);

            if (isCheckpointRestore || FilmLink.Rescued)
            {
                _heshamFreed = FilmLink.Rescued;
                _exitedSeats = true;
                PlaceTeammatesClearedOfHeroCar();
            }
            else
            {
                // Fresh handoff from Intro 60s: HeroCar stays exactly where it stopped;
                // Gomaa and Seif begin motivated seat exit so HeroCar is usable for gameplay.
                _exitedSeats = false;
                _heshamFreed = FilmLink.Rescued;
            }

            // Hide Ziad's local 3P head and body to prevent FP camera clipping
            if (Ziad)
            {
                Ziad.SetBodyVisible(false, false);
            }

            // Hide flashback/intro props in Play
            if (_introTapeDeck != null) _introTapeDeck.Root.gameObject.SetActive(false);
            if (_flashbackRoot) _flashbackRoot.gameObject.SetActive(false);
            if (_finaleTapeDeck != null) _finaleTapeDeck.Root.gameObject.SetActive(false);
            if (_payrollCaseProp) _payrollCaseProp.SetActive(false);

            // Activate Ziad's first-person jacketed arms synced to Action's HandsRoot
            if (FirstPersonArms)
            {
                FirstPersonArms.SetVisible(true);
                FirstPersonArms.ResolveActionTargets();
                FirstPersonArms.ActivePose = FirstPersonPose.DoorLatch;
            }

            // Position Hesham either freed at EscortTarget or waiting cuffed inside PrisonVan rear
            if (_heshamFreed)
            {
                if (Hesham && Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                SyncHeshamToEscortImmediate();
            }
            else
            {
                PoseHeshamInVan(0f, wiping: false, knockHit: 0f);
            }
        }

        private void Update()
        {
            if (!_readyDone || FilmLink.Paused)
            {
                if (Foley) Foley.SyncPause();
                return;
            }

            switch (FilmLink.Stage)
            {
                case Phase.Intro:
                    SampleIntro(FilmLink.ShotTime);
                    if (Foley) Foley.UpdateIntroCues(FilmLink.ShotTime);
                    break;

                case Phase.Play:
                    UpdatePlay(Time.deltaTime);
                    break;

                case Phase.Finale:
                    SampleFinale(FilmLink.ShotTime);
                    if (Foley) Foley.UpdateFinaleCues(FilmLink.ShotTime, FilmLink.CaseTaken);
                    break;
            }
        }

        // =========================================================================
        // MISSION 01 INTRO — DETERMINISTIC ABSOLUTE-TIME SAMPLING (0.0 .. 60.0 s)
        // Guarantees watching continuously AND seeking to 0, 17, 29, 40, 51, 60s
        // produce 100% identical poses, vehicle placements, expressions & anchors!
        // =========================================================================
        public void SampleIntro(float t)
        {
            t = Mathf.Clamp(t, 0f, 60f);

            // Ensure all four actors are visible during Intro
            ShowAllHeroActors(true);
            if (FirstPersonArms) FirstPersonArms.SetVisible(false);

            // 1. 0–6 s: Macro cassette hubs spinning
            if (_introTapeDeck != null)
            {
                bool showIntroTape = t < 6.5f;
                _introTapeDeck.Root.gameObject.SetActive(showIntroTape);
                _introTapeDeck.SampleAt(t, playing: t >= 0.05f, stopPress01: 0f);
            }

            // 2. 6–15 s: Earlier freight office flashback at (-10, 2, 65)
            bool inFlashback = t >= 5.5f && t < 15.2f;
            if (_flashbackRoot) _flashbackRoot.gameObject.SetActive(inFlashback);
            if (inFlashback)
            {
                SampleFlashback(t);
            }

            // 3. HeroCar trajectory (15–26s moving east from (-185,-115) -> brake to exact CarStart (-123,-115) by 28s)
            Transform carStartAnchor = FilmLink.Find("CarStart");
            Vector3 carStop = carStartAnchor ? carStartAnchor.position : CarStartPos;
            Quaternion carStopRot = carStartAnchor ? carStartAnchor.rotation : EastRot;
            Vector3 carOrigin = new Vector3(carStop.x - 62f, carStop.y, carStop.z); // (-185, 0, -115)

            float carDistNorm;
            float brakeDiveDeg = 0f;
            float roadSpeed = 0f;
            if (t < 15f)
            {
                carDistNorm = 0f;
            }
            else if (t < 26f)
            {
                float u = (t - 15f) / 11f;
                carDistNorm = u * 0.855f; // smoothly travels 53m in 11s (~4.8 m/s cruising in rain)
                roadSpeed = 4.82f;
            }
            else if (t < 28.2f)
            {
                float u = (t - 26f) / 2.2f;
                float easeOut = 1f - Mathf.Pow(1f - u, 2.6f);
                carDistNorm = Mathf.Lerp(0.855f, 1.0f, easeOut);
                roadSpeed = Mathf.Lerp(4.82f, 0f, u);
                // Pitch-forward brake dive peaking at 27.2s then settling with suspension bounce!
                brakeDiveDeg = Mathf.Sin(Mathf.Clamp01(u / 0.78f) * Mathf.PI) * 2.4f - Mathf.Sin(Mathf.Clamp01((u - 0.65f) / 0.35f) * Mathf.PI) * 0.45f;
            }
            else
            {
                carDistNorm = 1.0f;
                roadSpeed = 0f;
            }

            float roadVibration = roadSpeed > 0.2f ? Mathf.Sin(t * 24f) * 0.004f : Mathf.Sin(t * 7.5f) * 0.001f;
            if (_heroCar)
            {
                Vector3 cPos = Vector3.Lerp(carOrigin, carStop, carDistNorm) + new Vector3(0f, roadVibration, 0f);
                _heroCar.SetPositionAndRotation(cPos, carStopRot * Quaternion.Euler(brakeDiveDeg, 0f, 0f));

                // Deterministic wheels, wipers, closed passenger door at 60s handoff
                float wheelSpin = carDistNorm * 62f / 0.32f * Mathf.Rad2Deg;
                SpinWheel(_heroSockets.WheelFL, wheelSpin);
                SpinWheel(_heroSockets.WheelFR, wheelSpin);
                SpinWheel(_heroSockets.WheelRL, wheelSpin);
                SpinWheel(_heroSockets.WheelRR, wheelSpin);

                float wiperSwing = Mathf.Sin(t * 3.8f) * 32f;
                if (_heroSockets.WiperL) _heroSockets.WiperL.localRotation = _heroSockets.WiperLBase * Quaternion.Euler(0f, 0f, wiperSwing);
                if (_heroSockets.WiperR) _heroSockets.WiperR.localRotation = _heroSockets.WiperRBase * Quaternion.Euler(0f, 0f, wiperSwing);
                if (_heroSockets.DoorFR) _heroSockets.DoorFR.localRotation = Quaternion.identity; // Closed at handoff!
            }

            // 4. PrisonVan trajectory:
            //    0..34s: staged hidden east/north of crossing
            //    34..36s: skids into HeroCar's forward eyeline just east of x=-94 tracks (rear window facing HeroCar!)
            //    36..46s: rear window clearly visible to Ziad & Director camera
            //    46..54.5s: accelerates east/northeast away behind solid scenery
            //    56..60s: concealed transition to exact VanStop (45, 0, 12) yaw 90!
            Transform vanStopAnchor = FilmLink.Find("VanStop");
            Vector3 vanFinalPos = vanStopAnchor ? vanStopAnchor.position : VanStopPos;
            Quaternion vanFinalRot = vanStopAnchor ? vanStopAnchor.rotation : EastRot;

            if (_prisonVan)
            {
                Vector3 vanHoldPos = new Vector3(-88.5f, 0f, -114.6f);
                Quaternion vanHoldRot = Quaternion.Euler(0f, 102f, 0f); // Forward +X/slightly SE -> RearGlass (-Z) faces straight toward HeroCar (-123,-115)!

                if (t < 33.8f)
                {
                    _prisonVan.SetPositionAndRotation(new Vector3(-88f, 0f, -142f), Quaternion.Euler(0f, 20f, 0f));
                }
                else if (t < 36.0f)
                {
                    float u = Smooth01((t - 33.8f) / 2.2f);
                    Vector3 p = Vector3.Lerp(new Vector3(-88f, 0f, -134f), vanHoldPos, u);
                    Quaternion r = Quaternion.Slerp(Quaternion.Euler(0f, 18f, 0f), vanHoldRot, u);
                    float skidRoll = Mathf.Sin(u * Mathf.PI) * 3.5f;
                    _prisonVan.SetPositionAndRotation(p, r * Quaternion.Euler(0f, 0f, skidRoll));
                }
                else if (t < 46.0f)
                {
                    float idleVib = Mathf.Sin(t * 16f) * 0.002f;
                    _prisonVan.SetPositionAndRotation(vanHoldPos + new Vector3(0f, idleVib, 0f), vanHoldRot);
                }
                else if (t < 55.5f)
                {
                    float u = Mathf.Clamp01((t - 46.0f) / 9.5f);
                    float accel = u * u;
                    Vector3 departEnd = new Vector3(-16f, 0f, -92f); // Past bend / behind solid industrial buildings
                    Vector3 p = Vector3.Lerp(vanHoldPos, departEnd, accel);
                    Quaternion r = Quaternion.Slerp(vanHoldRot, Quaternion.Euler(0f, 72f, 0f), Smooth01(u * 1.4f));
                    _prisonVan.SetPositionAndRotation(p, r);
                }
                else
                {
                    // Concealed placement at VanStop by 60s
                    _prisonVan.SetPositionAndRotation(vanFinalPos, vanFinalRot);
                }
            }

            // 5. Pose all 3 HeroCar occupants (Gomaa FL, Ziad FR, Seif RL) with exact head sockets,
            //    asynchronous reactions, eye-before-head lead, brake lean, and dialogue lip-sync!
            SampleHeroCarOccupants(t, brakeDiveDeg);

            // 6. Pose Hesham in PrisonVan rear compartment for 15.2..60s (wiping fog 36.5-38.5s, 3 knocks 39/39.8/40.6s!)
            if (!inFlashback)
            {
                bool wiping = t >= 36.3f && t <= 38.6f;
                float knockHit = KnockPulse(t, 39.0f) + KnockPulse(t, 39.8f) + KnockPulse(t, 40.6f);
                PoseHeshamInVan(t, wiping, knockHit);
            }
        }

        private void SampleFlashback(float t)
        {
            // 6-15s freight office at (-10, 2, 65): Hesham bound wrists on desk, anonymous hand stops tape ~12.6s
            bool tapeSpinning = t < 12.62f;
            float stopPress = Smooth01((t - 12.40f) / 0.22f) * (1f - Smooth01((t - 13.05f) / 0.35f));
            if (_flashbackTapeDeck != null) _flashbackTapeDeck.SampleAt(t, tapeSpinning, stopPress);

            // Anonymous captor hand reaches in 11.1..12.6s, presses STOP 12.6..13.1s, withdraws 13.1..14.7s
            if (_captorHand != null)
            {
                float reachIn = Smooth01((t - 11.1f) / 1.45f);
                float pullOut = Smooth01((t - 13.15f) / 1.45f);
                float extend = Mathf.Clamp01(reachIn - pullOut);
                Vector3 hiddenPos = new Vector3(0.46f, 0.16f, 0.38f);
                Vector3 stopBtnPos = new Vector3(0.18f, 0.068f - 0.008f * stopPress, 0.01f);
                _captorHand.Root.localPosition = Vector3.Lerp(hiddenPos, stopBtnPos, extend);
                _captorHand.Root.localRotation = Quaternion.Slerp(Quaternion.Euler(14f, -155f, 0f), Quaternion.Euler(22f, -162f, 0f), extend);
            }

            // Pose Hesham seated behind the desk in world space, handcuffed wrists resting clearly ON TOP of desk at FlashbackWrist!
            if (Hesham && Hesham.Skeleton && _flashbackRoot)
            {
                Hesham.transform.SetPositionAndRotation(
                    _flashbackRoot.TransformPoint(new Vector3(-0.14f, -0.255f, -0.345f)),
                    _flashbackRoot.rotation);
                Hesham.Skeleton.ApplySeatedPose(spineLeanDeg: 14f, spineTwistDeg: 4f);
                Hesham.Skeleton.ApplyBreathing(t, 0.42f, 1.35f, 0.7f);

                // Subtle wrist tremor while bound
                float tremor = Mathf.Sin(t * 9.5f) * 0.003f;
                Vector3 wPos = _flashbackWristAnchor.position + new Vector3(tremor, 0.015f, 0f);
                Vector3 targetL = wPos + new Vector3(-0.085f, 0.005f, 0f);
                Vector3 targetR = wPos + new Vector3(0.085f, 0.005f, 0f);
                Vector3 poleL = Hesham.transform.TransformPoint(new Vector3(-0.36f, 0.29f, 0.12f));
                Vector3 poleR = Hesham.transform.TransformPoint(new Vector3(0.36f, 0.29f, 0.12f));

                Hesham.Skeleton.SolveArmIK(true, targetL, poleL, Quaternion.Euler(-82f, 10f, 18f), 1f);
                Hesham.Skeleton.SolveArmIK(false, targetR, poleR, Quaternion.Euler(-82f, -10f, -18f), 1f);
                Hesham.Skeleton.SetHandPose(true, HandPoseType.Cuffed);
                Hesham.Skeleton.SetHandPose(false, HandPoseType.Cuffed);
                if (Hesham.Handcuffs) { Hesham.Handcuffs.SetCuffed(true); Hesham.Handcuffs.SyncPose(); }

                // Hesham looks tense & glances down at tape recorder as hand reaches in
                float glance = Smooth01((t - 11.4f) / 0.8f);
                Hesham.ApplyHeadLookWithLead(Mathf.Lerp(6f, 22f, glance), Mathf.Lerp(18f, 24f, glance));
                if (Hesham.Facial)
                {
                    Hesham.Facial.EvaluateAt(t, FacialEmotion.Fear, 0.75f, speechIntensity: 0f);
                }
            }
        }

        private void SampleHeroCarOccupants(float t, float brakeDiveDeg)
        {
            if (!_heroCar) return;

            // Shared brake lean curve (26.0..28.8s: bodies pitch forward against seatbelts then rebound!)
            float brakeLean = 0f;
            if (t >= 26.0f && t <= 29.2f)
            {
                float u = (t - 26.0f) / 3.2f;
                brakeLean = Mathf.Sin(Mathf.Clamp01(u / 0.62f) * Mathf.PI) * 18f - Mathf.Sin(Mathf.Clamp01((u - 0.55f) / 0.45f) * Mathf.PI) * 4f;
            }

            // ----- GOMAA (Front Left Driver — Blue Work Shirt) -----
            if (Gomaa && Gomaa.Skeleton)
            {
                float shoutLean = Smooth01((t - 55.6f) / 0.5f) * (1f - Smooth01((t - 58.6f) / 0.8f));
                Gomaa.SeatInVehicle(_heroCar, DriverHeadLocal, 0f, spineLeanDeg: -4f + brakeLean * 0.75f + shoutLean * 8f, spineTwistDeg: shoutLean * 18f);
                Gomaa.Skeleton.ApplyBreathing(t, 0.30f, 1.0f + shoutLean * 0.6f, 0.2f);

                // Steering wheel grip + slight wet-road micro-corrections (15..26s)
                float steerDeg = t < 27.5f ? Mathf.Sin(t * 1.4f) * 14f + Mathf.Sin(t * 3.1f) * 5f : 0f;
                if (_heroSockets.Steering)
                    _heroSockets.Steering.localRotation = _heroSockets.SteeringBase * Quaternion.Euler(0f, 0f, steerDeg);

                Vector3 wheelCenter = _heroSockets.Steering ? _heroSockets.Steering.position : _heroCar.TransformPoint(new Vector3(-0.40f, 0.90f, 0.72f));
                float rRad = steerDeg * Mathf.Deg2Rad;
                Vector3 wheelRight = _heroCar.right * Mathf.Cos(rRad) - _heroCar.up * Mathf.Sin(rRad);
                Vector3 wheelUp = _heroCar.right * Mathf.Sin(rRad) + _heroCar.up * Mathf.Cos(rRad);

                Vector3 handLTarget = wheelCenter - wheelRight * 0.145f + wheelUp * 0.055f - _heroCar.forward * 0.02f;
                Vector3 handRTarget = wheelCenter + wheelRight * 0.145f + wheelUp * 0.055f - _heroCar.forward * 0.02f;

                // At 27..29.5s Gomaa's right hand shifts down to gear lever; at 56..58.5s he gestures urgently toward Ziad's door!
                float gearShift = Smooth01((t - 26.8f) / 0.45f) * (1f - Smooth01((t - 29.2f) / 0.65f));
                Vector3 gearPos = _heroCar.TransformPoint(new Vector3(-0.04f, 0.70f, 0.62f));
                Vector3 shoutGesturePos = _heroCar.TransformPoint(new Vector3(0.18f, 0.98f, 0.56f));
                handRTarget = Vector3.Lerp(handRTarget, gearPos, gearShift);
                handRTarget = Vector3.Lerp(handRTarget, shoutGesturePos, shoutLean);

                Vector3 gPoleL = _heroCar.TransformPoint(new Vector3(-0.68f, 0.74f, 0.36f));
                Vector3 gPoleR = _heroCar.TransformPoint(new Vector3(-0.12f, 0.74f, 0.36f));
                Gomaa.Skeleton.SolveArmIK(true, handLTarget, gPoleL, _heroCar.rotation * Quaternion.Euler(-76f, 18f, 24f), 1f);
                Gomaa.Skeleton.SolveArmIK(false, handRTarget, gPoleR, _heroCar.rotation * Quaternion.Euler(-76f, -18f, -24f), 1f);
                Gomaa.Skeleton.SetHandPose(true, HandPoseType.GripSteering);
                Gomaa.Skeleton.SetHandPose(false, shoutLean > 0.3f ? HandPoseType.Pointing : HandPoseType.GripSteering);

                // Gomaa head acting: glances up at mirror 21.5-25.5s («طب والأولى؟» 22-25s),
                // tracks van 37.5-46s, turns sharply right to shout at Ziad 55.6-58.5s («زياد، انزل!» 56-58s)!
                float yaw = 0f, pitch = 7f;
                if (t >= 21.4f && t <= 25.6f)
                {
                    float g = Bell(t, 21.4f, 22.0f, 24.9f, 25.6f);
                    yaw = 20f * g; pitch = 2f - 5f * g; // Glance up-right at rearview mirror
                }
                else if (t >= 37.4f && t <= 53.5f)
                {
                    float g = Bell(t, 37.4f, 38.2f, 52.0f, 53.5f);
                    yaw = 6f * g; pitch = -3f * g;
                }
                if (shoutLean > 0.01f)
                {
                    yaw = Mathf.Lerp(yaw, 56f, shoutLean);
                    pitch = Mathf.Lerp(pitch, 3f, shoutLean);
                }
                Gomaa.ApplyHeadLookWithLead(yaw, pitch);

                if (Gomaa.Facial)
                {
                    float speak1 = Bell(t, 22.0f, 22.25f, 24.8f, 25.1f); // «طب والأولى؟»
                    float speak2 = Bell(t, 56.0f, 56.18f, 57.9f, 58.2f); // «زياد، انزل!»
                    FacialEmotion emo = t >= 55.5f ? FacialEmotion.Anger
                        : t >= 37.5f ? FacialEmotion.Suspicion
                        : t >= 26.0f && t < 30f ? FacialEmotion.Nervousness
                        : FacialEmotion.Suspicion;
                    Gomaa.Facial.EvaluateAt(t, emo, t >= 55.5f ? 0.95f : 0.65f, Mathf.Max(speak1, speak2), shouting: speak2 > 0.2f);
                }
            }

            // ----- SEIF (Rear Left — Sand Jacket + Wristwatch) -----
            if (Seif && Seif.Skeleton)
            {
                float watchCheck = Bell(t, 15.6f, 16.3f, 18.0f, 18.7f);
                float leanForward = Bell(t, 18.0f, 18.8f, 21.5f, 22.6f) * 0.7f
                                  + Bell(t, 38.2f, 39.2f, 52.5f, 54.0f) * 1.0f;
                float argueTwist = Bell(t, 46.5f, 47.4f, 51.4f, 52.6f);

                Seif.SeatInVehicle(_heroCar, RearLeftHeadLocal, 0f,
                    spineLeanDeg: -3f + brakeLean * 0.95f + leanForward * 14f,
                    spineTwistDeg: argueTwist * 26f);
                Seif.Skeleton.ApplyBreathing(t, 0.36f, 1.15f, 1.9f);

                // Left hand raises wristwatch into view at 15.8..18.5s, else rests on knee / grips front seat on brake!
                Vector3 seifRestL = _heroCar.TransformPoint(new Vector3(-0.56f, 0.68f, -0.44f));
                Vector3 seifWatchPos = _heroCar.TransformPoint(new Vector3(-0.36f, 0.96f, -0.34f));
                Vector3 seifBraceL = _heroCar.TransformPoint(new Vector3(-0.50f, 0.98f, -0.10f));
                Vector3 seifRestR = _heroCar.TransformPoint(new Vector3(-0.18f, 0.70f, -0.42f));
                Vector3 seifArgueR = _heroCar.TransformPoint(new Vector3(0.06f, 0.96f, -0.18f));

                float braceW = Smooth01((t - 26.1f) / 0.35f) * (1f - Smooth01((t - 29.0f) / 0.7f));
                Vector3 targetL = Vector3.Lerp(seifRestL, seifWatchPos, watchCheck);
                targetL = Vector3.Lerp(targetL, seifBraceL, braceW);
                Vector3 targetR = Vector3.Lerp(seifRestR, seifArgueR, argueTwist);
                targetR = Vector3.Lerp(targetR, _heroCar.TransformPoint(new Vector3(-0.22f, 0.98f, -0.08f)), braceW);

                Vector3 sPoleL = _heroCar.TransformPoint(new Vector3(-0.74f, 0.72f, -0.60f));
                Vector3 sPoleR = _heroCar.TransformPoint(new Vector3(-0.02f, 0.72f, -0.60f));
                Seif.Skeleton.SolveArmIK(true, targetL, sPoleL, _heroCar.rotation * Quaternion.Euler(watchCheck > 0.3f ? -45f : -78f, 22f, 35f), 1f);
                Seif.Skeleton.SolveArmIK(false, targetR, sPoleR, _heroCar.rotation * Quaternion.Euler(-74f, -18f, -20f), 1f);
                Seif.Skeleton.SetHandPose(true, watchCheck > 0.3f ? HandPoseType.WatchCheck : (braceW > 0.3f ? HandPoseType.GripSteering : HandPoseType.Relaxed));
                Seif.Skeleton.SetHandPose(false, argueTwist > 0.3f ? HandPoseType.OpenPalm : HandPoseType.Relaxed);

                // Seif head look: down at watch 15.8-18.3s, forward/right toward front seats 18-21s («الشنطة في العربية التانية.»),
                // forward at van 38.4-46.5s, turns sharply right to argue with Ziad 46.8-51.5s («إحنا جايين عشان الفلوس.»)!
                float yaw = 0f, pitch = 0f;
                if (watchCheck > 0.01f) { yaw = -8f * watchCheck; pitch = 28f * watchCheck; }
                else if (t >= 18.0f && t <= 22.0f) { yaw = 14f * Bell(t, 18.0f, 18.6f, 21.2f, 22.0f); pitch = -2f; }
                else if (argueTwist > 0.01f) { yaw = 38f * argueTwist; pitch = 2f; }
                Seif.ApplyHeadLookWithLead(yaw, pitch);

                if (Seif.Facial)
                {
                    float speak1 = Bell(t, 18.0f, 18.25f, 20.8f, 21.1f); // «الشنطة في العربية التانية.»
                    float speak2 = Bell(t, 48.0f, 48.20f, 50.85f, 51.1f); // «إحنا جايين عشان الفلوس.»
                    FacialEmotion emo = t >= 46.5f && t <= 53.0f ? FacialEmotion.Frustration
                        : watchCheck > 0.2f ? FacialEmotion.Nervousness
                        : t >= 38.2f ? FacialEmotion.Surprise
                        : FacialEmotion.Nervousness;
                    Seif.Facial.EvaluateAt(t, emo, 0.85f, Mathf.Max(speak1, speak2), shouting: speak2 > 0.3f);
                }
            }

            // ----- ZIAD (Front Right Passenger — Weathered Dark Red Jacket) -----
            if (Ziad && Ziad.Skeleton)
            {
                float leanToVan = Bell(t, 36.8f, 37.8f, 47.0f, 49.5f);
                float reachDoor = Smooth01((t - 56.4f) / 1.8f); // 56.4..60s reaches for closed passenger door latch!

                Ziad.SeatInVehicle(_heroCar, PassengerHeadLocal, 0f,
                    spineLeanDeg: -4f + brakeLean * 0.90f + leanToVan * 11f + reachDoor * 5f,
                    spineTwistDeg: reachDoor * 8f);
                Ziad.Skeleton.ApplyBreathing(t, 0.32f, 1.0f + leanToVan * 0.45f, 3.1f);

                // Left hand rests on thigh/console; Right hand braces dashboard on brake 26-29s, reaches DoorFR latch 56.4-60s!
                Vector3 zRestL = _heroCar.TransformPoint(new Vector3(0.22f, 0.68f, 0.48f));
                Vector3 zRestR = _heroCar.TransformPoint(new Vector3(0.62f, 0.72f, 0.46f));
                Vector3 zDashBraceR = _heroCar.TransformPoint(new Vector3(0.46f, 0.92f, 0.84f));
                Vector3 zDoorLatchR = _heroCar.TransformPoint(new Vector3(0.76f, 0.80f, 0.66f));

                float braceW = Smooth01((t - 26.1f) / 0.30f) * (1f - Smooth01((t - 28.8f) / 0.7f));
                Vector3 targetR = Vector3.Lerp(zRestR, zDashBraceR, braceW);
                targetR = Vector3.Lerp(targetR, zDoorLatchR, reachDoor);

                Vector3 zPoleL = _heroCar.TransformPoint(new Vector3(0.06f, 0.72f, 0.32f));
                Vector3 zPoleR = _heroCar.TransformPoint(new Vector3(0.74f, 0.72f, 0.30f));
                Ziad.Skeleton.SolveArmIK(true, zRestL, zPoleL, _heroCar.rotation * Quaternion.Euler(-78f, 12f, 14f), 1f);
                Ziad.Skeleton.SolveArmIK(false, targetR, zPoleR, _heroCar.rotation * Quaternion.Euler(-82f, -22f, -24f), 1f);
                Ziad.Skeleton.SetHandPose(true, HandPoseType.Relaxed);
                Ziad.Skeleton.SetHandPose(false, reachDoor > 0.25f ? HandPoseType.DoorLatch : (braceW > 0.3f ? HandPoseType.OpenPalm : HandPoseType.Relaxed));

                // Ziad head acting (eyes lead head!):
                // 18-21s listens & glances back-left toward Seif; 22-25s glances left at Gomaa;
                // 36-46s locks forward in disbelief («ده هشام.» 44-46s);
                // 48.2-50.4s glances back-left at Seif arguing; 50.8-52.5s turns back forward, resolved;
                // 57.5-60.0s steady forward alignment so Director's ZiadEyes camera match (58-60s) is rock-solid!
                float yaw = 0f, pitch = 0f;
                if (t >= 18.2f && t <= 21.8f) yaw = -36f * Bell(t, 18.2f, 18.9f, 21.0f, 21.8f);
                else if (t >= 22.1f && t <= 25.5f) yaw = -28f * Bell(t, 22.1f, 22.7f, 24.8f, 25.5f);
                else if (t >= 48.2f && t <= 51.0f) yaw = -34f * Bell(t, 48.2f, 48.8f, 50.2f, 51.0f);
                else if (t >= 56.0f && t < 57.6f) yaw = -14f * Bell(t, 56.0f, 56.4f, 57.0f, 57.6f);
                // At 58..60s yaw == 0, pitch == 0 (facing straight east with van's road in view!)
                Ziad.ApplyHeadLookWithLead(yaw, pitch);

                if (Ziad.Facial)
                {
                    float speak = Bell(t, 44.0f, 44.2f, 45.85f, 46.1f); // «ده هشام.»
                    FacialEmotion emo = t < 36.5f ? FacialEmotion.Neutral
                        : t < 43.0f ? FacialEmotion.Surprise
                        : t < 50.5f ? FacialEmotion.Confusion
                        : FacialEmotion.Suspicion; // Jaw set, determined to save Hesham!
                    Ziad.Facial.EvaluateAt(t, emo, t < 36.5f ? 0.35f : 0.88f, speak, shouting: false);
                }
            }
        }

        private void PoseHeshamInVan(float t, bool wiping, float knockHit)
        {
            if (!_prisonVan || !Hesham || !Hesham.Skeleton) return;
            // Inside rear of PrisonVan facing -Z directly out through RearGlass!
            Vector3 headLocal = _vanSockets.RearGlass
                ? _prisonVan.InverseTransformPoint(_vanSockets.RearGlass.position) + new Vector3(0f, -0.02f, 0.30f)
                : new Vector3(0f, 1.56f, -2.28f);

            Hesham.SeatInVehicle(_prisonVan, headLocal, bodyYawLocalDeg: 180f, spineLeanDeg: 12f + knockHit * 4f, spineTwistDeg: 0f);
            Hesham.Skeleton.ApplyBreathing(t, 0.48f, 1.35f, 1.2f);
            if (Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(true);

            Vector3 glassCenter = _vanSockets.RearGlass
                ? _vanSockets.RearGlass.position
                : _prisonVan.TransformPoint(new Vector3(0f, 1.60f, -2.62f));

            Vector3 targetL, targetR;
            HandPoseType poseL = HandPoseType.Cuffed, poseR = HandPoseType.Cuffed;

            // Hesham faces -Z inside PrisonVan, so Hesham's anatomical right is -_prisonVan.right!
            Vector3 heshamRight = -_prisonVan.right;
            if (wiping)
            {
                // Two clear arcing horizontal hand wipes clearing fog off the rear window just below/beside Hesham's eyes!
                float sweep = Mathf.Sin((t - 36.3f) * 5.2f) * 0.14f;
                float lift = Mathf.Cos((t - 36.3f) * 5.2f) * 0.03f;
                targetR = glassCenter + heshamRight * (0.14f + sweep * 0.55f) + _prisonVan.up * (lift - 0.077f) + _prisonVan.forward * 0.06f;
                targetL = glassCenter - heshamRight * 0.10f + _prisonVan.up * (-0.19f) + _prisonVan.forward * 0.10f;
                poseR = HandPoseType.FlatGlassWipe;
                poseL = HandPoseType.OpenPalm;
            }
            else if (knockHit > 0.01f || (t >= 38.6f && t <= 42.5f))
            {
                // Three crisp knocks on the glass at 39.0, 39.8, 40.6s — uncrossed & framed beside Hesham's face!
                float pushBack = Mathf.Lerp(0.14f, 0.04f, knockHit);
                targetR = glassCenter + heshamRight * 0.155f - _prisonVan.up * 0.056f + _prisonVan.forward * pushBack;
                targetL = glassCenter - heshamRight * 0.13f - _prisonVan.up * 0.174f + _prisonVan.forward * 0.11f;
                poseR = HandPoseType.KnockFist;
                poseL = HandPoseType.OpenPalm;
            }
            else
            {
                // Hands resting cuffed near chest/glass (uncrossed)
                targetL = glassCenter - heshamRight * 0.07f - _prisonVan.up * 0.22f + _prisonVan.forward * 0.22f;
                targetR = glassCenter + heshamRight * 0.07f - _prisonVan.up * 0.22f + _prisonVan.forward * 0.22f;
            }

            Vector3 poleL = Hesham.transform.TransformPoint(new Vector3(-0.29f, 0.015f, 0.18f));
            Vector3 poleR = Hesham.transform.TransformPoint(new Vector3(0.29f, 0.015f, 0.18f));
            Hesham.Skeleton.SolveArmIK(true, targetL, poleL, null, 1f);
            Hesham.Skeleton.SolveArmIK(false, targetR, poleR, null, 1f);
            Hesham.Skeleton.SetHandPose(true, poseL);
            Hesham.Skeleton.SetHandPose(false, poseR);
            if (Hesham.Handcuffs) Hesham.Handcuffs.SyncPose();

            Hesham.ApplyHeadLookWithLead(0f, -2f);
            if (Hesham.Facial)
            {
                Hesham.Facial.EvaluateAt(t, FacialEmotion.Fear, 0.90f, speechIntensity: knockHit * 0.25f);
            }
        }

        // =========================================================================
        // PLAY MODE RUNTIME (FP Arms, Motivated Seat Exit, Hesham Rescue & Escort)
        // =========================================================================
        private void UpdatePlay(float dt)
        {
            _playElapsed += dt;

            // 1. Update Ziad's First-Person Jacketed Arms synced to Action's HandsRoot
            if (FirstPersonArms)
            {
                FirstPersonArms.UpdatePlayHands(dt, Time.time);
            }

            // 2. Motivated exit for Gomaa & Seif from HeroCar so active seats are usable!
            if (!_exitedSeats)
            {
                _exitElapsed += dt;
                float u = Mathf.Clamp01(_exitElapsed / 2.2f);
                if (u >= 1f)
                {
                    _exitedSeats = true;
                    PlaceTeammatesClearedOfHeroCar();
                }
                else
                {
                    AnimateTeammatesExitingCar(u, _playElapsed);
                }
            }
            else
            {
                // Keep Gomaa & Seif alive in lookout cover pose off-road near sidewalk
                AnimateIdleLookout(Gomaa, _playElapsed, 0.4f);
                AnimateIdleLookout(Seif, _playElapsed, 2.1f);
            }

            // 3. Hesham Escort Locomotion (or waiting cuffed in PrisonVan before Rescue)
            if (_heshamFreed)
            {
                UpdateHeshamEscort(dt);
            }
            else if (FilmLink.Rescued)
            {
                HandleSignal("Rescue", Vector3.zero);
            }
            else
            {
                PoseHeshamInVan(_playElapsed, wiping: false, knockHit: 0f);
            }
        }

        private void AnimateTeammatesExitingCar(float u, float t)
        {
            if (!_heroCar) return;
            Vector3 carPos = _heroCar.position;
            Vector3 northSidewalk = carPos + new Vector3(-1.5f, 0f, 3.2f);

            if (Gomaa && Gomaa.Skeleton)
            {
                Vector3 start = _heroCar.TransformPoint(new Vector3(-1.2f, 0f, 0.25f));
                Vector3 end = northSidewalk + new Vector3(-0.9f, 0f, 0.2f);
                Gomaa.transform.position = Vector3.Lerp(start, end, Smooth01(u));
                Gomaa.transform.rotation = Quaternion.LookRotation((end - start).normalized, Vector3.up);
                Gomaa.Skeleton.ApplyLocomotion(t, 1.8f, 0f, crouch: false, alert: true);
            }
            if (Seif && Seif.Skeleton)
            {
                Vector3 start = _heroCar.TransformPoint(new Vector3(-1.2f, 0f, -0.75f));
                Vector3 end = northSidewalk + new Vector3(0.8f, 0f, -0.1f);
                Seif.transform.position = Vector3.Lerp(start, end, Smooth01(u));
                Seif.transform.rotation = Quaternion.LookRotation((end - start).normalized, Vector3.up);
                Seif.Skeleton.ApplyLocomotion(t + 0.4f, 1.7f, 0f, crouch: false, alert: true);
            }
        }

        private void PlaceTeammatesClearedOfHeroCar()
        {
            Vector3 basePos = _heroCar ? _heroCar.position : CarStartPos;
            if (Gomaa)
            {
                Gomaa.transform.SetPositionAndRotation(basePos + new Vector3(-2.4f, 0f, 3.6f), Quaternion.Euler(0f, 115f, 0f));
            }
            if (Seif)
            {
                Seif.transform.SetPositionAndRotation(basePos + new Vector3(-0.6f, 0f, 3.4f), Quaternion.Euler(0f, 130f, 0f));
            }
        }

        private static void AnimateIdleLookout(CastActor actor, float t, float offset)
        {
            if (!actor || !actor.Skeleton) return;
            actor.Skeleton.ApplyLocomotion(t + offset, 0f, 0f, crouch: false, alert: true);
            actor.ApplyHeadLookWithLead(Mathf.Sin(t * 0.7f + offset) * 24f, 2f);
            if (actor.Facial) actor.Facial.EvaluateAt(t + offset, FacialEmotion.Suspicion, 0.7f);
        }

        private void SyncHeshamToEscortImmediate()
        {
            Transform escort = FilmLink.Find("EscortTarget");
            if (Hesham && escort)
            {
                Hesham.transform.SetPositionAndRotation(escort.position, escort.rotation);
                _heshamLastPos = escort.position;
                _heshamLastYaw = escort.eulerAngles.y;
                _heshamPosInit = true;
            }
        }

        private void UpdateHeshamEscort(float dt)
        {
            if (!Hesham || !Hesham.Skeleton) return;
            Transform escort = FilmLink.Find("EscortTarget");
            if (!escort) return;

            Hesham.transform.SetPositionAndRotation(escort.position, escort.rotation);

            if (!_heshamPosInit)
            {
                _heshamLastPos = escort.position;
                _heshamLastYaw = escort.eulerAngles.y;
                _heshamPosInit = true;
            }

            _heshamAnimTime += dt;
            Vector3 d = escort.position - _heshamLastPos;
            d.y = 0f;
            float speed = dt > 0.0001f ? d.magnitude / dt : 0f;
            float turnRate = dt > 0.0001f ? Mathf.DeltaAngle(_heshamLastYaw, escort.eulerAngles.y) / dt : 0f;
            _heshamLastPos = escort.position;
            _heshamLastYaw = escort.eulerAngles.y;

            if (_heshamInVehicle)
            {
                Hesham.Skeleton.ApplySeatedPose(spineLeanDeg: -4f, spineTwistDeg: 0f);
                Hesham.Skeleton.ApplyBreathing(_heshamAnimTime, 0.38f, 1.15f);
                Hesham.ApplyHeadLookWithLead(Mathf.Sin(_heshamAnimTime * 0.9f) * 18f, 0f);
            }
            else
            {
                Hesham.Skeleton.ApplyLocomotion(_heshamAnimTime, speed, turnRate, crouch: false, alert: speed > 2.4f);
                Hesham.ApplyHeadLookWithLead(Mathf.Clamp(turnRate * 0.15f, -28f, 28f), 0f);
            }

            if (Hesham.Facial)
            {
                Hesham.Facial.EvaluateAt(_heshamAnimTime, speed > 2.5f ? FacialEmotion.Fear : FacialEmotion.Nervousness, 0.7f);
            }
        }

        // =========================================================================
        // MISSION 01 FINALE — DETERMINISTIC ABSOLUTE-TIME SAMPLING (0.0 .. 16.0 s)
        // 0-5s ferry pulls away & dawn light; 5-10s CaseTaken slam OR empty hands +
        // Hesham 7-10s «استنى… أنا عارف الصوت ده.»; 10-16s Gomaa clicks STOP!
        // =========================================================================
        public void SampleFinale(float t)
        {
            t = Mathf.Clamp(t, 0f, 16f);
            ShowAllHeroActors(true);

            Transform deck = FilmLink.Find("FerryDeck");
            if (!deck) deck = FilmLink.Find("Ferry");
            Vector3 deckPos = deck ? deck.position : FallbackFerryPos;
            Quaternion deckRot = deck ? deck.rotation : Quaternion.identity;

            // Gentle river ferry pitch & roll sway
            float swayRoll = Mathf.Sin(t * 1.1f) * 1.2f;
            Vector3 deckOrigin = deckPos + new Vector3(0f, .10f + Mathf.Sin(t * 1.4f) * 0.012f, 0f);

            // Position crate/deck cassette player at center-front of the group (visible between Seif, Hesham, Gomaa!)
            if (_finaleTapeDeck != null)
            {
                _finaleTapeDeck.Root.gameObject.SetActive(true);
                Vector3 tapeLocal = new Vector3(0.22f, 0.86f, 0.42f);
                _finaleTapeDeck.Root.SetPositionAndRotation(deckOrigin + deckRot * tapeLocal, deckRot * Quaternion.Euler(0f, 180f, 0f));
                bool tapePlaying = t < 12.85f;
                float stopPress = Smooth01((t - 12.65f) / 0.22f);
                _finaleTapeDeck.SampleAt(t, tapePlaying, stopPress);
            }

            // Optional steel payroll case prop (when FilmLink.CaseTaken == true)
            bool hasCase = FilmLink.CaseTaken;
            if (_payrollCaseProp)
            {
                _payrollCaseProp.SetActive(hasCase);
                if (hasCase)
                {
                    float slamU = Smooth01((t - 5.25f) / 0.85f);
                    Vector3 holdP = deckOrigin + deckRot * new Vector3(-0.72f, 1.15f, 0.12f);
                    Vector3 deckP = deckOrigin + deckRot * new Vector3(-0.48f, 0.78f, 0.25f);
                    _payrollCaseProp.transform.position = Vector3.Lerp(holdP, deckP, slamU * slamU);
                    _payrollCaseProp.transform.rotation = deckRot * Quaternion.Euler(0f, Mathf.Lerp(15f, -18f, slamU), 0f);
                }
            }

            // Place all four teammates on FerryDeck arranged in an open semicircle so all faces & props read clearly!
            PlaceOnDeck(Seif, deckOrigin, deckRot, new Vector3(-0.92f, 0f, 0.35f), 148f);
            PlaceOnDeck(Hesham, deckOrigin, deckRot, new Vector3(-0.22f, 0f, 0.85f), 172f);
            PlaceOnDeck(Gomaa, deckOrigin, deckRot, new Vector3(0.42f, 0f, 0.92f), -162f);
            PlaceOnDeck(Ziad, deckOrigin, deckRot, new Vector3(1.02f, 0f, 0.25f), -138f);

            // 1. SEIF: 5-10s slams case (if CaseTaken) OR stares down at empty hands (if !CaseTaken)
            if (Seif && Seif.Skeleton)
            {
                Seif.Skeleton.ApplyLocomotion(t, 0f, 0f);
                Seif.Skeleton.Hips.localRotation *= Quaternion.Euler(0f, 0f, swayRoll);
                if (hasCase)
                {
                    float slam = Smooth01((t - 5.2f) / 0.85f);
                    Vector3 caseTgt = _payrollCaseProp.transform.position + Vector3.up * 0.25f;
                    Seif.Skeleton.SolveArmIK(false, caseTgt, Seif.transform.TransformPoint(new Vector3(0.38f, 1.05f, 0.10f)), null, 1f - Smooth01((t - 6.8f) / 0.9f));
                    Seif.Skeleton.SetHandPose(false, slam < 0.95f ? HandPoseType.HoldCase : HandPoseType.OpenPalm);
                    Seif.ApplyHeadLookWithLead(t >= 7.2f ? 26f : -8f, t >= 5.5f && t < 7.2f ? 14f : 0f);
                    if (Seif.Facial) Seif.Facial.EvaluateAt(t, t < 7.6f ? FacialEmotion.Confidence : FacialEmotion.Confusion, 0.85f);
                }
                else
                {
                    // Stares down at his empty hands in bitter frustration!
                    float stare = Bell(t, 5.0f, 5.8f, 9.2f, 10.4f);
                    Vector3 emptyL = Seif.transform.TransformPoint(new Vector3(-0.16f, 1.15f, 0.36f));
                    Vector3 emptyR = Seif.transform.TransformPoint(new Vector3(0.16f, 1.15f, 0.36f));
                    Seif.Skeleton.SolveArmIK(true, emptyL, Seif.transform.TransformPoint(new Vector3(-0.36f, 0.92f, 0.12f)), null, stare);
                    Seif.Skeleton.SolveArmIK(false, emptyR, Seif.transform.TransformPoint(new Vector3(0.36f, 0.92f, 0.12f)), null, stare);
                    Seif.Skeleton.SetHandPose(true, HandPoseType.OpenPalm);
                    Seif.Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                    Seif.ApplyHeadLookWithLead(Mathf.Sin(t * 2.5f) * 10f * stare, 28f * stare);
                    if (Seif.Facial) Seif.Facial.EvaluateAt(t, FacialEmotion.Frustration, 0.92f);
                }
            }

            // 2. HESHAM: 7-10s freezes & recognizes voice on tape («استنى… أنا عارف الصوت ده.»)
            if (Hesham && Hesham.Skeleton)
            {
                if (Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                Hesham.Skeleton.ApplyLocomotion(t + 1.1f, 0f, 0f);
                float realize = Smooth01((t - 6.7f) / 0.55f);
                float speak = Bell(t, 7.0f, 7.25f, 9.8f, 10.1f);
                // Raises right hand slightly in sudden realization, eyes lock onto Gomaa!
                if (realize > 0.05f)
                {
                    Vector3 gestR = Hesham.transform.TransformPoint(new Vector3(0.18f, 1.24f, 0.36f));
                    Hesham.Skeleton.SolveArmIK(false, gestR, Hesham.transform.TransformPoint(new Vector3(0.36f, 0.96f, 0.10f)), null, realize * (1f - Smooth01((t - 11.2f) / 1.0f)));
                    Hesham.Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                }
                Hesham.ApplyHeadLookWithLead(Mathf.Lerp(-12f, 16f, realize), Mathf.Lerp(4f, -3f, realize));
                if (Hesham.Facial)
                {
                    FacialEmotion emo = t < 6.8f ? FacialEmotion.Sadness : (t < 10.5f ? FacialEmotion.Surprise : FacialEmotion.Suspicion);
                    Hesham.Facial.EvaluateAt(t, emo, 0.92f, speak, shouting: false);
                }
            }

            // 3. GOMAA: 10-16s cold expression, reaches deliberately down and clicks STOP on cassette at 12.85s!
            if (Gomaa && Gomaa.Skeleton)
            {
                Gomaa.Skeleton.ApplyLocomotion(t + 2.3f, 0f, 0f);
                float reachStop = Smooth01((t - 11.4f) / 1.4f);
                if (_finaleTapeDeck != null && reachStop > 0.01f)
                {
                    Vector3 stopPos = _finaleTapeDeck.StopButton ? _finaleTapeDeck.StopButton.position + Vector3.up * 0.02f : _finaleTapeDeck.Root.position;
                    Gomaa.Skeleton.SolveArmIK(false, stopPos, Gomaa.transform.TransformPoint(new Vector3(0.38f, 1.02f, 0.14f)), null, reachStop);
                    Gomaa.Skeleton.SetHandPose(false, HandPoseType.PressButton);
                }
                Gomaa.ApplyHeadLookWithLead(Mathf.Lerp(-10f, 6f, reachStop), Mathf.Lerp(2f, 22f, reachStop));
                if (Gomaa.Facial)
                {
                    Gomaa.Facial.EvaluateAt(t, t < 10.0f ? FacialEmotion.Neutral : FacialEmotion.Suspicion, t < 10.0f ? 0.45f : 0.95f);
                }
            }

            // 4. ZIAD: catches dawn, looks at Seif (5.5-7s), then Hesham (7.4-10.5s), then Gomaa stopping the tape (11-16s)!
            if (Ziad && Ziad.Skeleton)
            {
                Ziad.Skeleton.ApplyLocomotion(t + 0.5f, 0f, 0f);
                float zYaw = 0f;
                if (t >= 5.2f && t < 7.4f) zYaw = -28f;
                else if (t >= 7.4f && t < 10.8f) zYaw = -16f;
                else if (t >= 10.8f) zYaw = 22f;
                Ziad.ApplyHeadLookWithLead(zYaw, t >= 11.5f ? 8f : -2f);
                if (Ziad.Facial)
                {
                    FacialEmotion zEmo = t < 7.4f ? FacialEmotion.Neutral : (t < 11.2f ? FacialEmotion.Confusion : FacialEmotion.Suspicion);
                    Ziad.Facial.EvaluateAt(t, zEmo, 0.80f);
                }
            }
        }

        private void PlaceOnDeck(CastActor actor, Vector3 origin, Quaternion rot, Vector3 localPos, float localYaw)
        {
            if (!actor) return;
            actor.transform.SetPositionAndRotation(origin + rot * localPos, rot * Quaternion.Euler(0f, localYaw, 0f));
        }

        private static void SpinWheel(Transform w, float deg)
        {
            if (w) w.localRotation = Quaternion.Euler(deg, 0f, 0f);
        }

        private static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float Bell(float t, float inStart, float inEnd, float outStart, float outEnd)
        {
            if (t <= inStart || t >= outEnd) return 0f;
            float a = inEnd > inStart ? Smooth01((t - inStart) / (inEnd - inStart)) : 1f;
            float b = outEnd > outStart ? 1f - Smooth01((t - outStart) / (outEnd - outStart)) : 1f;
            return Mathf.Clamp01(a * b);
        }

        private static float KnockPulse(float t, float hitTime)
        {
            float d = Mathf.Abs(t - hitTime);
            if (d > 0.24f) return 0f;
            return Mathf.Cos((d / 0.24f) * Mathf.PI * 0.5f);
        }
    }
}
