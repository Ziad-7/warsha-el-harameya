using System;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Master runtime controller for Assets/CastUnit/Resources/Film/Cast.prefab.
    /// Implements the full Harameya.FilmLink contract (Phase 1 + Phase 2):
    /// - Clones SedanModel -> HeroCar and VanModel -> PrisonVan on FilmLink.Ready
    /// - Registers HeroCar, PrisonVan, ZiadEyes, SeifEyes, GomaaEyes, HeshamEyes,
    ///   Tape, FinaleTape, FlashbackWrist, FlashbackTape, LeftGrip, RightGrip, GuardModel, CivilianModel
    /// - Deterministically samples Mission 01 Intro (0..60s) and Finale (0..16s) from FilmLink.ShotTime
    ///   with hand-authored Dialogue.tsv Arabic lip-sync envelopes & millimeter-verified physical contacts
    /// - Handles seamless Play handoff, Ziad FP arms (weapons + 4 Phase 2 tools), DriverViewExternal /
    ///   DriverViewCabin exterior seated Ziad via DriverPose, PlayerDown, Gomaa/Seif lookouts,
    ///   Hesham guarded rescue exit & escort/car boarding, and CheckpointRestore.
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
        public Transform CaptorArm;
        public Transform CaptorTip;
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
        private GameObject _finaleCaseCrate;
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
        private bool _playerInVehicle;
        private bool _driverExternalView;
        private bool _playerDown;
        private float _playElapsed;
        private float _exitElapsed;
        private float _rescueExitElapsed;
        private bool _exitedSeats;
        private Vector3 _heshamLastPos;
        private float _heshamLastYaw;
        private float _heshamAnimTime;
        private bool _heshamPosInit;

        /// <summary>Set by CastModule while a Phase 4 room is attached: remote players replace the story stand-ins during Play.</summary>
        [NonSerialized] public bool RoomAttached;
        private bool _leftRoom;
        public void EnterRoom() { RoomAttached = true; _leftRoom = false; }
        public void LeaveRoom() => _leftRoom = true;
        private FirstPersonBody _localBody;
        public FirstPersonBody LocalBody => _localBody;
        public bool IsDriverExternalView => _driverExternalView;
        public bool IsPlayerDown => _playerDown;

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

            // Keep extended team actors parked/inactive during Mission 01
            if (Essmat) Essmat.gameObject.SetActive(false);
            if (Fathallah) Fathallah.gameObject.SetActive(false);
            if (Wageeh) Wageeh.gameObject.SetActive(false);

            // 1. Clone District vehicle templates (SedanModel -> HeroCar, VanModel -> PrisonVan)
            _heroCar = CloneVehicleTemplate("SedanModel", "HeroCar", RoadStartPos, EastRot);
            _prisonVan = CloneVehicleTemplate("VanModel", "PrisonVan", VanStopPos, EastRot);
            _heroSockets = VehicleSockets.Scan(_heroCar);
            _vanSockets = VehicleSockets.Scan(_prisonVan);
            OpenRearWindow();

            // 2. Build narrative props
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
            Child("SeatFL", new Vector3(-0.40f, 0.50f, 0.32f));
            Child("SeatFR", new Vector3(0.40f, 0.50f, 0.32f));
            Child("SeatRL", new Vector3(-0.40f, 0.50f, -0.68f));
            Child("SeatRR", new Vector3(0.40f, 0.50f, -0.68f));
            Child("DoorFL", new Vector3(-dims.x * 0.5f, 0.56f, 0.88f));
            Child("DoorFR", new Vector3(dims.x * 0.5f, 0.56f, 0.88f));
            Child("Steering", new Vector3(-0.40f, 0.96f, 0.56f));
            Child("WiperL", new Vector3(-0.35f, 0.92f, 1.12f));
            Child("WiperR", new Vector3(0.25f, 0.92f, 1.12f));
            if (isVan)
            {
                Child("RearGlass", new Vector3(0f, 1.62f, -dims.z * 0.49f));
                Child("RearDoor", new Vector3(0f, 1.15f, -dims.z * 0.5f));
            }
            return root;
        }

        // Guarded rear window cutout: skips cleanly if District already pre-cut the door in Phase 2!
        private void OpenRearWindow()
        {
            var glass = _vanSockets.RearGlass;
            if (!glass || !glass.parent) return;
            var hinge = glass.parent;
            var panel = hinge.Find("Steel_RearPanel");
            if (panel && !hinge.Find("Steel_Lintel") && panel.localScale.y > 1.0f)
            {
                void Strip(string id, float x, float y, float w, float h)
                {
                    var part = Instantiate(panel, hinge, false);
                    part.name = id;
                    part.localPosition = new Vector3(x, y, 0f);
                    part.localScale = new Vector3(w, h, 0.09f);
                }
                Strip("Steel_Lintel", 0.88f, 0.535f, 1.76f, 0.11f);
                Strip("Steel_Left", 0.17f, 0.25f, 0.34f, 0.46f);
                Strip("Steel_Right", 1.59f, 0.25f, 0.34f, 0.46f);
                panel.localPosition = new Vector3(0.88f, -0.385f, 0f);
                panel.localScale = new Vector3(1.76f, 0.81f, 0.09f);
            }
            foreach (Transform bar in glass)
            {
                if (bar.name == "Bar")
                {
                    if (Mathf.Abs(bar.localPosition.x) < 0.01f) bar.gameObject.SetActive(false);
                    else if (Mathf.Abs(bar.localPosition.x) < 0.24f) bar.localPosition += Vector3.right * Mathf.Sign(bar.localPosition.x) * 0.03f;
                }
                else if (bar.name == "GlassPane" && bar.TryGetComponent<Renderer>(out var pane))
                {
                    var props = new MaterialPropertyBlock();
                    props.SetColor("_BaseColor", new Color(0.10f, 0.19f, 0.23f, 0.13f));
                    pane.SetPropertyBlock(props);
                }
            }
        }

        private void BuildProps()
        {
            _propsRoot = new GameObject("CastProps").transform;
            _propsRoot.SetParent(transform, false);

            // 0-6s macro cassette deck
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

            if (CaptorArm) CaptorArm.SetParent(_flashbackRoot, false);
            _captorHand = CaptorArm ? new CastPropsBuilder.CaptorHandRig { Root = CaptorArm, IndexTip = CaptorTip } : null;
            if (_captorHand != null) { _captorHand.Root.gameObject.SetActive(true); _captorHand.Root.localPosition = new Vector3(0.42f, 0.14f, 0.34f); }

            // Finale deck tape recorder on stand + solid cargo crate for payroll case slam
            _finaleTapeDeck = CastPropsBuilder.CreateCassetteDeck(_propsRoot, "FinaleTapeDeck", DarkMetalMat, BrushedMetalMat, CassetteMat);
            _finaleTapeDeck.Root.gameObject.SetActive(false);
            CastPropsBuilder.MakeStand(_finaleTapeDeck.Root, DeskWoodMat, BrushedMetalMat);

            _finaleCaseCrate = CastPropsBuilder.CreateDeckCrate(_propsRoot, "FinaleCaseCrate", 0.74f, DeskWoodMat, BrushedMetalMat);
            _finaleCaseCrate.SetActive(false);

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
            if (_leftRoom) { _leftRoom = false; RoomAttached = false; }
            if (_localBody) _localBody.Infer(false);   // UpdatePlay shows it again
            if (!_readyDone) HandleReady();
            if (Foley) Foley.ResetCueTrackers();

            _driverExternalView = false;
            _playerInVehicle = false;
            _playerDown = false;
            if (FirstPersonArms)
            {
                FirstPersonArms.SetInVehicle(false);
                FirstPersonArms.ClearToolState();
                FirstPersonArms.CloseHandset(true);
            }

            switch (phase)
            {
                case Phase.Intro:
                    _heshamFreed = false;
                    _heshamInVehicle = false;
                    _exitedSeats = false;
                    _playElapsed = 0f;
                    _exitElapsed = 0f;
                    _rescueExitElapsed = 0f;
                    if (FirstPersonArms) FirstPersonArms.SetVisible(false);
                    if (_finaleTapeDeck != null) _finaleTapeDeck.Root.gameObject.SetActive(false);
                    if (_finaleCaseCrate) _finaleCaseCrate.SetActive(false);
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
                    if (_localBody) _localBody.Infer(false);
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
                        _rescueExitElapsed = 0f;
                        if (Hesham && Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                        if (Foley) Foley.PlayCue(Foley.CuffClink, 0.85f);
                        SyncHeshamToEscortImmediate();
                    }
                    break;

                case "VehicleEnter":
                    _playerInVehicle = true;
                    if (FirstPersonArms) { FirstPersonArms.SetInVehicle(true); FirstPersonArms.CloseHandset(true); }
                    if (_heshamFreed) _heshamInVehicle = true;
                    break;

                case "VehicleExit":
                    _playerInVehicle = false;
                    _driverExternalView = false;
                    if (FirstPersonArms)
                    {
                        FirstPersonArms.SetInVehicle(false);
                        if (FilmLink.Stage == Phase.Play && !_playerDown)
                            FirstPersonArms.SetVisible(true);
                    }
                    if (Ziad && FilmLink.Stage == Phase.Play)
                        Ziad.SetBodyVisible(false, false);
                    if (_heshamFreed) _heshamInVehicle = false;
                    break;

                case "DriverViewExternal":
                    if (FilmLink.Stage == Phase.Play)
                    {
                        _driverExternalView = true;
                        _playerInVehicle = true;
                        if (FirstPersonArms)
                        {
                            FirstPersonArms.SetInVehicle(true);
                            FirstPersonArms.SetVisible(false); // Hides both arms AND wristwatch cleanly!
                        }
                        if (Ziad)
                        {
                            Ziad.gameObject.SetActive(true);
                            Ziad.SetBodyVisible(true, true);
                            UpdateExternalDriverZiad(Time.time);
                        }
                    }
                    break;

                case "DriverViewCabin":
                    _driverExternalView = false;
                    if (FilmLink.Stage == Phase.Play)
                    {
                        if (Ziad) Ziad.SetBodyVisible(false, false);
                        if (FirstPersonArms && !_playerDown)
                        {
                            FirstPersonArms.SetVisible(true);
                            FirstPersonArms.ResolveActionTargets();
                        }
                    }
                    break;

                case "PlayerDown":
                    _playerDown = true;
                    _driverExternalView = false;
                    if (FirstPersonArms) { FirstPersonArms.CloseHandset(true); FirstPersonArms.SetVisible(false); }
                    if (Ziad && FilmLink.Stage == Phase.Play) Ziad.SetBodyVisible(false, false);
                    break;

                case "HandsetOpen":
                    if (FirstPersonArms && FilmLink.Stage == Phase.Play && !_playerDown && !_playerInVehicle) FirstPersonArms.OpenHandset();
                    break;

                case "HandsetClosed":
                    if (FirstPersonArms) FirstPersonArms.CloseHandset();
                    break;

                case "ExitCar":
                    if (!_exitedSeats && _exitElapsed < 0.05f) _exitElapsed = 0.05f;
                    break;

                // Phase 2 Tool & Weapon Signals (routed cleanly to FP arms without duplicating tool props)
                case "ToolTorch":
                case "ToolRadio":
                case "ToolBandage":
                case "ToolCrowbar":
                case "ToolUse":
                case "ToolStowed":
                case "Shot":
                    if (FirstPersonArms) FirstPersonArms.HandleToolSignal(key);
                    break;
            }
        }

        private void ShowAllHeroActors(bool show, bool showZiadHead = true)
        {
            if (Ziad) { Ziad.gameObject.SetActive(show); Ziad.SetBodyVisible(show, show && showZiadHead); }
            if (Seif) { Seif.gameObject.SetActive(show); Seif.SetBodyVisible(show, show); }
            if (Gomaa) { Gomaa.gameObject.SetActive(show); Gomaa.SetBodyVisible(show, show); }
            if (Hesham) { Hesham.gameObject.SetActive(show); Hesham.SetBodyVisible(show, show); }
        }

        private void EnterPlayMode(bool isCheckpointRestore)
        {
            _playElapsed = 0f;
            _exitElapsed = 0f;
            _driverExternalView = false;
            _playerInVehicle = false;
            _playerDown = false;
            _heshamInVehicle = false;

            Transform vanStop = FilmLink.Find("VanStop");
            Vector3 vPos = vanStop ? vanStop.position : VanStopPos;
            Quaternion vRot = vanStop ? vanStop.rotation : EastRot;
            if (_prisonVan) _prisonVan.SetPositionAndRotation(vPos, vRot);

            if (isCheckpointRestore || FilmLink.Rescued)
            {
                _heshamFreed = FilmLink.Rescued;
                _rescueExitElapsed = _heshamFreed ? 3.0f : 0f;
                _exitedSeats = true;
                PlaceTeammatesClearedOfHeroCar();
            }
            else
            {
                _exitedSeats = false;
                _heshamFreed = FilmLink.Rescued;
                _rescueExitElapsed = _heshamFreed ? 3.0f : 0f;
            }

            // Hide Ziad's local 3P head and body in cabin/foot Play to prevent FP camera clipping
            if (Ziad) Ziad.SetBodyVisible(false, false);

            // Hide cinematic props in Play
            if (_introTapeDeck != null) _introTapeDeck.Root.gameObject.SetActive(false);
            if (_flashbackRoot) _flashbackRoot.gameObject.SetActive(false);
            if (_finaleTapeDeck != null) _finaleTapeDeck.Root.gameObject.SetActive(false);
            if (_finaleCaseCrate) _finaleCaseCrate.SetActive(false);
            if (_payrollCaseProp) _payrollCaseProp.SetActive(false);

            // Activate Ziad's first-person jacketed arms synced to Action's HandsRoot
            if (FirstPersonArms)
            {
                FirstPersonArms.SetInVehicle(false);
                FirstPersonArms.ClearToolState();
                FirstPersonArms.CloseHandset(true);
                FirstPersonArms.SetVisible(true);
                FirstPersonArms.ResolveActionTargets();
                FirstPersonArms.ActivePose = FirstPersonPose.DoorLatch;
            }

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
        // =========================================================================
        public void SampleIntro(float t)
        {
            t = Mathf.Clamp(t, 0f, 60f);

            // Respect Director's t >= 55s POV whip where Ziad's head is hidden so camera never clips inside Ziad's head
            ShowAllHeroActors(true, showZiadHead: t < 54.95f);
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

            // 3. HeroCar trajectory (15–26s cruising east -> hard brake to CarStart (-123,-115) by 28.2s)
            Transform carStartAnchor = FilmLink.Find("CarStart");
            Vector3 carStop = carStartAnchor ? carStartAnchor.position : CarStartPos;
            Quaternion carStopRot = carStartAnchor ? carStartAnchor.rotation : EastRot;
            Vector3 carOrigin = new Vector3(carStop.x - 62f, carStop.y, carStop.z);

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
                carDistNorm = u * 0.855f;
                roadSpeed = 4.82f;
            }
            else if (t < 28.2f)
            {
                float u = (t - 26f) / 2.2f;
                float easeOut = 1f - Mathf.Pow(1f - u, 2.6f);
                carDistNorm = Mathf.Lerp(0.855f, 1.0f, easeOut);
                roadSpeed = Mathf.Lerp(4.82f, 0f, u);
                brakeDiveDeg = Mathf.Sin(Mathf.Clamp01(u / 0.78f) * Mathf.PI) * 2.4f
                             - Mathf.Sin(Mathf.Clamp01((u - 0.65f) / 0.35f) * Mathf.PI) * 0.45f;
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

                float wheelSpin = carDistNorm * 62f / 0.32f * Mathf.Rad2Deg;
                SpinWheel(_heroSockets.WheelFL, wheelSpin);
                SpinWheel(_heroSockets.WheelFR, wheelSpin);
                SpinWheel(_heroSockets.WheelRL, wheelSpin);
                SpinWheel(_heroSockets.WheelRR, wheelSpin);

                float wiperSwing = Mathf.Sin(t * 3.8f) * 32f;
                if (_heroSockets.WiperL) _heroSockets.WiperL.localRotation = _heroSockets.WiperLBase * Quaternion.Euler(0f, 0f, wiperSwing);
                if (_heroSockets.WiperR) _heroSockets.WiperR.localRotation = _heroSockets.WiperRBase * Quaternion.Euler(0f, 0f, wiperSwing);
                if (_heroSockets.DoorFR) _heroSockets.DoorFR.localRotation = Quaternion.identity;
            }

            // 4. PrisonVan trajectory
            Transform vanStopAnchor = FilmLink.Find("VanStop");
            Vector3 vanFinalPos = vanStopAnchor ? vanStopAnchor.position : VanStopPos;
            Quaternion vanFinalRot = vanStopAnchor ? vanStopAnchor.rotation : EastRot;

            if (_prisonVan)
            {
                Vector3 vanHoldPos = new Vector3(-88.5f, 0f, -114.6f);
                Quaternion vanHoldRot = Quaternion.Euler(0f, 102f, 0f);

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
                    Vector3 departEnd = new Vector3(-16f, 0f, -92f);
                    Vector3 p = Vector3.Lerp(vanHoldPos, departEnd, accel);
                    Quaternion r = Quaternion.Slerp(vanHoldRot, Quaternion.Euler(0f, 72f, 0f), Smooth01(u * 1.4f));
                    _prisonVan.SetPositionAndRotation(p, r);
                }
                else
                {
                    _prisonVan.SetPositionAndRotation(vanFinalPos, vanFinalRot);
                }
            }

            // 5. Pose HeroCar occupants (Gomaa FL, Ziad FR, Seif RL) with distinct acting & Dialogue.tsv lip-sync
            SampleHeroCarOccupants(t, brakeDiveDeg);

            // 6. Pose Hesham in PrisonVan rear compartment (15.2..60s)
            if (!inFlashback)
            {
                bool wiping = t >= 36.3f && t <= 38.6f;
                float knockHit = KnockPulse(t, 39.0f) + KnockPulse(t, 39.8f) + KnockPulse(t, 40.6f);
                PoseHeshamInVan(t, wiping, knockHit);
            }
        }

        private void SampleFlashback(float t)
        {
            // 6-15s freight office at (-10, 2, 65): Hesham bound wrists on desk, anonymous hand presses STOP ~12.6s
            bool tapeSpinning = t < 12.62f;
            float stopPress = Smooth01((t - 12.40f) / 0.22f) * (1f - Smooth01((t - 13.05f) / 0.35f));
            if (_flashbackTapeDeck != null) _flashbackTapeDeck.SampleAt(t, tapeSpinning, stopPress);

            // Exact fingertip contact on FlashbackTape.StopButton using CaptorHandRig.IndexTip
            if (_captorHand != null && _flashbackTapeDeck != null && _flashbackTapeDeck.StopButton)
            {
                float reachIn = Smooth01((t - 11.05f) / 1.45f);
                float pullOut = Smooth01((t - 13.15f) / 1.45f);
                float extend = Mathf.Clamp01(reachIn - pullOut);

                Quaternion startRot = _flashbackRoot.rotation * Quaternion.Euler(12f, -152f, 0f);
                Quaternion pressRot = _flashbackRoot.rotation * Quaternion.Euler(22f, -162f, 0f);
                _captorHand.Root.rotation = Quaternion.Slerp(startRot, pressRot, extend);

                // Compute exact world position where IndexTip touches top of StopButton
                Vector3 stopTopWorld = _flashbackTapeDeck.StopButton.position + Vector3.up * (0.008f - 0.006f * stopPress);
                Vector3 tipOffsetWorld = _captorHand.IndexTip
                    ? (_captorHand.IndexTip.position - _captorHand.Root.position)
                    : (_captorHand.Root.rotation * new Vector3(-0.022f, -0.023f, 0.172f));

                Vector3 pressRootWorld = stopTopWorld - tipOffsetWorld;
                Vector3 hoverRootWorld = pressRootWorld + _flashbackRoot.TransformDirection(new Vector3(0.24f, 0.10f, 0.28f));
                _captorHand.Root.position = Vector3.Lerp(hoverRootWorld, pressRootWorld, extend);
            }

            // Pose Hesham seated behind the desk, handcuffed wrists resting solidly ON TOP of desk at FlashbackWrist
            if (Hesham && Hesham.Skeleton && _flashbackRoot)
            {
                Hesham.transform.SetPositionAndRotation(
                    _flashbackRoot.TransformPoint(new Vector3(-0.14f, -0.255f, -0.345f)),
                    _flashbackRoot.rotation);
                Hesham.Skeleton.ApplySeatedPose(spineLeanDeg: 14f, spineTwistDeg: 4f);
                Hesham.Skeleton.ApplyBreathing(t, 0.44f, 1.30f, 0.7f);

                float tremor = Mathf.Sin(t * 9.5f) * 0.0025f;
                Vector3 wPos = _flashbackWristAnchor.position + new Vector3(tremor, 0.015f, 0f);
                Vector3 targetL = wPos + new Vector3(-0.082f, 0.005f, 0f);
                Vector3 targetR = wPos + new Vector3(0.082f, 0.005f, 0f);
                Vector3 poleL = Hesham.transform.TransformPoint(new Vector3(-0.36f, 0.29f, 0.12f));
                Vector3 poleR = Hesham.transform.TransformPoint(new Vector3(0.36f, 0.29f, 0.12f));

                Hesham.Skeleton.SolveArmIK(true, targetL, poleL, Quaternion.Euler(-82f, 10f, 18f), 1f);
                Hesham.Skeleton.SolveArmIK(false, targetR, poleR, Quaternion.Euler(-82f, -10f, -18f), 1f);
                Hesham.Skeleton.SetHandPose(true, HandPoseType.Cuffed);
                Hesham.Skeleton.SetHandPose(false, HandPoseType.Cuffed);
                if (Hesham.Handcuffs) { Hesham.Handcuffs.SetCuffed(true); Hesham.Handcuffs.SyncPose(); }

                float glance = Smooth01((t - 11.4f) / 0.8f);
                Hesham.ApplyHeadLookWithLead(Mathf.Lerp(6f, 22f, glance), Mathf.Lerp(18f, 24f, glance));
                if (Hesham.Facial)
                {
                    Hesham.Facial.EvaluateAt(t, FacialEmotion.Fear, 0.72f, speechIntensity: 0f);
                }
            }
        }

        private void SampleHeroCarOccupants(float t, float brakeDiveDeg)
        {
            if (!_heroCar) return;

            float brakeLean = 0f;
            if (t >= 26.0f && t <= 29.2f)
            {
                float u = (t - 26.0f) / 3.2f;
                brakeLean = Mathf.Sin(Mathf.Clamp01(u / 0.62f) * Mathf.PI) * 16f
                          - Mathf.Sin(Mathf.Clamp01((u - 0.55f) / 0.45f) * Mathf.PI) * 3.5f;
            }

            // ----- GOMAA (Front Left Driver — Blue Work Shirt, composed veteran driver) -----
            if (Gomaa && Gomaa.Skeleton)
            {
                float shoutLean = Smooth01((t - 55.6f) / 0.5f) * (1f - Smooth01((t - 58.6f) / 0.8f));
                Gomaa.SeatInVehicle(_heroCar, DriverHeadLocal, 0f,
                    spineLeanDeg: -4f + brakeLean * 0.70f + shoutLean * 8f,
                    spineTwistDeg: shoutLean * 18f);
                Gomaa.Skeleton.ApplyBreathing(t, 0.27f, 0.95f + shoutLean * 0.55f, 0.2f);

                // Hands firmly on District steering rim with wet-road micro-corrections & brake tension
                float steerDeg = t < 27.5f ? Mathf.Sin(t * 1.4f) * 13f + Mathf.Sin(t * 3.1f) * 4.5f : 0f;
                if (_heroSockets.Steering)
                    _heroSockets.Steering.localRotation = _heroSockets.SteeringBase * Quaternion.Euler(0f, 0f, steerDeg);

                Vector3 wheelCenter = _heroSockets.Steering
                    ? _heroSockets.Steering.position
                    : _heroCar.TransformPoint(new Vector3(-0.40f, 0.96f, 0.56f));
                float rRad = steerDeg * Mathf.Deg2Rad;
                Vector3 wheelRight = _heroCar.right * Mathf.Cos(rRad) - _heroCar.up * Mathf.Sin(rRad);
                Vector3 wheelUp = _heroCar.right * Mathf.Sin(rRad) + _heroCar.up * Mathf.Cos(rRad);

                Vector3 handLTarget = wheelCenter - wheelRight * 0.145f + wheelUp * 0.055f - _heroCar.forward * 0.025f;
                Vector3 handRTarget = wheelCenter + wheelRight * 0.145f + wheelUp * 0.055f - _heroCar.forward * 0.025f;

                // Gear shift during brake (26.8..29.2s) & urgent directive gesture toward Ziad (55.6..58.6s)
                float gearShift = Smooth01((t - 26.8f) / 0.45f) * (1f - Smooth01((t - 29.2f) / 0.65f));
                Vector3 gearPos = _heroCar.TransformPoint(new Vector3(-0.04f, 0.72f, 0.60f));
                Vector3 shoutGesturePos = _heroCar.TransformPoint(new Vector3(0.16f, 0.98f, 0.54f));
                handRTarget = Vector3.Lerp(handRTarget, gearPos, gearShift);
                handRTarget = Vector3.Lerp(handRTarget, shoutGesturePos, shoutLean);

                Vector3 gPoleL = _heroCar.TransformPoint(new Vector3(-0.68f, 0.72f, 0.34f));
                Vector3 gPoleR = _heroCar.TransformPoint(new Vector3(-0.12f, 0.72f, 0.34f));
                // Fingers wrap the rim; the thumb follows its tangent as the wheel turns.
                Quaternion gripL = CastSkeleton.Aim(_heroCar.forward + wheelRight * .30f + wheelUp * .12f, wheelUp + wheelRight * .35f);
                Quaternion gripR = CastSkeleton.Aim(_heroCar.forward - wheelRight * .30f + wheelUp * .12f, wheelUp - wheelRight * .35f);
                float off = Mathf.Max(gearShift, shoutLean);
                gripR = Quaternion.Slerp(gripR, CastSkeleton.Aim(_heroCar.forward * .8f - _heroCar.up * (gearShift * .7f) + _heroCar.right * .25f, _heroCar.up - _heroCar.right * .4f), off);
                Gomaa.Skeleton.SolveArmIK(true, CastSkeleton.WristFor(true, gripL, handLTarget), gPoleL, gripL, 1f);
                Gomaa.Skeleton.SolveArmIK(false, CastSkeleton.WristFor(false, gripR, handRTarget), gPoleR, gripR, 1f);
                Gomaa.Skeleton.SetHandPose(true, HandPoseType.GripSteering);
                Gomaa.Skeleton.SetHandPose(false, shoutLean > 0.3f ? HandPoseType.Pointing : HandPoseType.GripSteering);

                // Economical, composed gaze: rearview mirror check 21.4..25.6s, watches crossing 37.4..53.5s, turns sharp to shout 55.6..58.6s
                float yaw = 0f, pitch = 6f;
                if (t >= 21.4f && t <= 25.6f)
                {
                    float g = Bell(t, 21.4f, 22.0f, 24.9f, 25.6f);
                    yaw = 18f * g; pitch = 2f - 5f * g;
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
                    FacialEmotion emo = t >= 55.5f ? FacialEmotion.Anger
                        : t >= 37.5f ? FacialEmotion.Suspicion
                        : t >= 26.0f && t < 30f ? FacialEmotion.Nervousness
                        : FacialEmotion.Suspicion;
                    DialogueLineId line = DialogueLineId.None;
                    float lineElapsed = 0f;
                    if (t >= 22.0f && t <= 25.0f) { line = DialogueLineId.Intro03_Gomaa_AndTheFirst; lineElapsed = t - 22.0f; }
                    else if (t >= 56.0f && t <= 58.1f) { line = DialogueLineId.Intro06_Gomaa_ZiadGetOut; lineElapsed = t - 56.0f; }
                    Gomaa.Facial.EvaluateDialogueAt(t, emo, t >= 55.5f ? 0.92f : 0.62f, line, lineElapsed, shouting: line == DialogueLineId.Intro06_Gomaa_ZiadGetOut);
                }
            }

            // ----- SEIF (Rear Left — Sand Jacket + Wristwatch, restless & defensive) -----
            if (Seif && Seif.Skeleton)
            {
                // Watch check cleanly held through 18.0..18.8s right inside CameraTrack's 18..22s shot!
                float watchCheck = Bell(t, 15.8f, 16.5f, 18.55f, 19.45f);
                float leanForward = Bell(t, 18.2f, 19.0f, 21.5f, 22.6f) * 0.68f
                                  + Bell(t, 38.2f, 39.2f, 52.5f, 54.0f) * 0.95f;
                float argueTwist = Bell(t, 46.5f, 47.4f, 51.4f, 52.6f);

                Seif.SeatInVehicle(_heroCar, RearLeftHeadLocal, 0f,
                    spineLeanDeg: -3f + brakeLean * 0.92f + leanForward * 13f,
                    spineTwistDeg: argueTwist * 24f);
                Seif.Skeleton.ApplyBreathing(t, 0.37f, 1.15f, 1.9f);

                // Left hand lifts wristwatch cleanly into Seif's lower eyeline (18.0..18.8s)
                Vector3 seifRestL = _heroCar.TransformPoint(new Vector3(-0.56f, 0.68f, -0.44f));
                Vector3 seifWatchPos = _heroCar.TransformPoint(new Vector3(-0.34f, 0.98f, -0.35f));
                Vector3 seifBraceL = _heroCar.TransformPoint(new Vector3(-0.50f, 0.96f, -0.10f));
                Vector3 seifRestR = _heroCar.TransformPoint(new Vector3(-0.18f, 0.70f, -0.42f));
                Vector3 seifArgueR = _heroCar.TransformPoint(new Vector3(0.05f, 0.95f, -0.20f));

                float braceW = Smooth01((t - 26.1f) / 0.35f) * (1f - Smooth01((t - 29.0f) / 0.7f));
                Vector3 targetL = Vector3.Lerp(seifRestL, seifWatchPos, watchCheck);
                targetL = Vector3.Lerp(targetL, seifBraceL, braceW);
                Vector3 targetR = Vector3.Lerp(seifRestR, seifArgueR, argueTwist);
                targetR = Vector3.Lerp(targetR, _heroCar.TransformPoint(new Vector3(-0.22f, 0.96f, -0.08f)), braceW);

                Vector3 sPoleL = _heroCar.TransformPoint(new Vector3(-0.74f, 0.72f, -0.60f));
                Vector3 sPoleR = _heroCar.TransformPoint(new Vector3(-0.02f, 0.72f, -0.60f));
                Seif.Skeleton.SolveArmIK(true, targetL, sPoleL, Quaternion.Slerp(_heroCar.rotation * Quaternion.Euler(-78f, 22f, 36f),
                    CastSkeleton.Aim(_heroCar.right * .88f + _heroCar.forward * .40f + _heroCar.up * .10f, _heroCar.up * .42f - _heroCar.forward * .85f), watchCheck), 1f); // back of the wrist up: the dial faces him
                Seif.Skeleton.SolveArmIK(false, targetR, sPoleR, _heroCar.rotation * Quaternion.Euler(-74f, -18f, -20f), 1f);
                Seif.Skeleton.SetHandPose(true, watchCheck > 0.3f ? HandPoseType.WatchCheck : (braceW > 0.3f ? HandPoseType.GripSteering : HandPoseType.Relaxed));
                Seif.Skeleton.SetHandPose(false, argueTwist > 0.3f ? HandPoseType.OpenPalm : HandPoseType.Relaxed);

                float yaw = 0f, pitch = 0f;
                if (watchCheck > 0.01f) { yaw = -6f * watchCheck; pitch = 24f * watchCheck; }
                else if (t >= 18.8f && t <= 22.0f) { yaw = 14f * Bell(t, 18.8f, 19.3f, 21.2f, 22.0f); pitch = -2f; }
                else if (argueTwist > 0.01f) { yaw = 36f * argueTwist; pitch = 2f; }
                Seif.ApplyHeadLookWithLead(yaw, pitch);

                if (Seif.Facial)
                {
                    FacialEmotion emo = t >= 46.5f && t <= 53.0f ? FacialEmotion.Frustration
                        : watchCheck > 0.2f ? FacialEmotion.Nervousness
                        : t >= 38.2f ? FacialEmotion.Surprise
                        : FacialEmotion.Nervousness;
                    DialogueLineId line = DialogueLineId.None;
                    float lineElapsed = 0f;
                    if (t >= 18.0f && t <= 21.0f) { line = DialogueLineId.Intro02_Seif_CaseInSecond; lineElapsed = t - 18.0f; }
                    else if (t >= 48.0f && t <= 51.0f) { line = DialogueLineId.Intro05_Seif_HereForMoney; lineElapsed = t - 48.0f; }
                    Seif.Facial.EvaluateDialogueAt(t, emo, 0.82f, line, lineElapsed, shouting: line == DialogueLineId.Intro05_Seif_HereForMoney);
                }
            }

            // ----- ZIAD (Front Right Passenger — Weathered Dark Red Jacket, restrained & decisive) -----
            if (Ziad && Ziad.Skeleton)
            {
                // Distinct Ziad acting: slight half-second breath hold when spotting Hesham, then leans forward
                float leanToVan = Bell(t, 37.2f, 38.2f, 47.0f, 49.5f);
                float reachDoor = Smooth01((t - 56.5f) / 1.7f);

                Ziad.SeatInVehicle(_heroCar, PassengerHeadLocal, 0f,
                    spineLeanDeg: -4f + brakeLean * 0.88f + leanToVan * 10f + reachDoor * 5f,
                    spineTwistDeg: reachDoor * 9f);
                // Breath stills briefly in disbelief at 43.4..45.2s
                float breathInt = (t >= 43.4f && t <= 45.2f) ? 0.25f : (0.95f + leanToVan * 0.40f);
                Ziad.Skeleton.ApplyBreathing(t, 0.30f, breathInt, 3.1f);

                Vector3 zRestL = _heroCar.TransformPoint(new Vector3(0.22f, 0.68f, 0.48f));
                Vector3 zRestR = _heroCar.TransformPoint(new Vector3(0.60f, 0.72f, 0.46f));
                Vector3 zDashBraceR = _heroCar.TransformPoint(new Vector3(0.46f, 0.90f, 0.80f));
                // Right hand meets District DoorFR interior latch cleanly at 58..60s
                Vector3 zDoorLatchR = _heroCar.TransformPoint(new Vector3(0.77f, 0.78f, 0.66f));

                float braceW = Smooth01((t - 26.1f) / 0.30f) * (1f - Smooth01((t - 28.8f) / 0.7f));
                Vector3 targetR = Vector3.Lerp(zRestR, zDashBraceR, braceW);
                targetR = Vector3.Lerp(targetR, zDoorLatchR, reachDoor);

                Vector3 zPoleL = _heroCar.TransformPoint(new Vector3(0.06f, 0.72f, 0.32f));
                Vector3 zPoleR = _heroCar.TransformPoint(new Vector3(0.74f, 0.72f, 0.30f));
                Ziad.Skeleton.SolveArmIK(true, zRestL, zPoleL, _heroCar.rotation * Quaternion.Euler(-78f, 12f, 14f), 1f);
                Ziad.Skeleton.SolveArmIK(false, targetR, zPoleR, _heroCar.rotation * Quaternion.Euler(-84f, -22f, -24f), 1f);
                Ziad.Skeleton.SetHandPose(true, HandPoseType.Relaxed);
                Ziad.Skeleton.SetHandPose(false, reachDoor > 0.25f ? HandPoseType.DoorLatch : (braceW > 0.3f ? HandPoseType.OpenPalm : HandPoseType.Relaxed));

                float yaw = 0f, pitch = 0f;
                if (t >= 18.2f && t <= 21.8f) yaw = -34f * Bell(t, 18.2f, 18.9f, 21.0f, 21.8f);
                else if (t >= 22.1f && t <= 25.5f) yaw = -26f * Bell(t, 22.1f, 22.7f, 24.8f, 25.5f);
                else if (t >= 48.2f && t <= 51.0f) yaw = -32f * Bell(t, 48.2f, 48.8f, 50.2f, 51.0f);
                else if (t >= 56.0f && t < 57.6f) yaw = -14f * Bell(t, 56.0f, 56.4f, 57.0f, 57.6f);
                Ziad.ApplyHeadLookWithLead(yaw, pitch);

                if (Ziad.Facial)
                {
                    FacialEmotion emo = t < 36.5f ? FacialEmotion.Neutral
                        : t < 43.2f ? FacialEmotion.Surprise
                        : t < 50.5f ? FacialEmotion.Confusion
                        : FacialEmotion.Suspicion;
                    DialogueLineId line = (t >= 44.0f && t <= 46.0f) ? DialogueLineId.Intro04_Ziad_ThatsHesham : DialogueLineId.None;
                    float lineElapsed = line != DialogueLineId.None ? (t - 44.0f) : 0f;
                    Ziad.Facial.EvaluateDialogueAt(t, emo, t < 36.5f ? 0.32f : 0.84f, line, lineElapsed, shouting: false);
                }
            }
        }

        private void PoseHeshamInVan(float t, bool wiping, float knockHit)
        {
            if (!_prisonVan || !Hesham || !Hesham.Skeleton) return;

            Vector3 headLocal = _vanSockets.RearGlass
                ? _prisonVan.InverseTransformPoint(_vanSockets.RearGlass.position) + new Vector3(0f, -0.02f, 0.30f)
                : new Vector3(0f, 1.56f, -2.28f);

            Hesham.SeatInVehicle(_prisonVan, headLocal, bodyYawLocalDeg: 180f, spineLeanDeg: 11f + knockHit * 3.5f, spineTwistDeg: 0f, footwell: false);
            // Shallow tense breathing while detained
            Hesham.Skeleton.ApplyBreathing(t, 0.50f, 1.25f, 1.2f);
            if (Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(true);

            Vector3 glassCenter = _vanSockets.RearGlass
                ? _vanSockets.RearGlass.position
                : _prisonVan.TransformPoint(new Vector3(0f, 1.60f, -2.62f));

            Vector3 targetL, targetR;
            Quaternion? rotR = null;
            Quaternion? rotL = null;
            HandPoseType poseL = HandPoseType.Cuffed, poseR = HandPoseType.Cuffed;

            // Hesham faces -Z inside PrisonVan -> anatomical right is -_prisonVan.right
            Vector3 heshamRight = -_prisonVan.right;

            Vector3 up = _prisonVan.up, inward = _prisonVan.forward, outward = -inward;
            // His left palm rests low on the pane and steadies him; the chain decides how far the right hand can go.
            rotL = CastSkeleton.Aim(up - heshamRight * .30f + outward * .10f, heshamRight + up * .25f);
            targetL = glassCenter - heshamRight * .118f - up * .262f + inward * .038f;
            poseL = HandPoseType.FlatGlassWipe;
            if (wiping)
            {
                // Open palm flat on the pane, two passes, fingers leaning into the direction of travel.
                float a = (t - 36.3f) * 5f, sweep = Mathf.Sin(a) * .085f, lift = Mathf.Cos(a) * .024f;
                rotR = CastSkeleton.Aim(up + heshamRight * (.28f + Mathf.Cos(a) * .22f), -heshamRight + up * .3f);
                targetR = glassCenter + heshamRight * (.150f + sweep) + up * (lift - .165f) + inward * .034f;
                poseR = HandPoseType.FlatGlassWipe;
            }
            else if (knockHit > 0.01f || (t >= 38.6f && t <= 42.5f))
            {
                // Three knocks with the knuckles at 39.0, 39.8 and 40.6 s, beside his face and never across his eyes.
                rotR = CastSkeleton.Aim(outward + up * (.42f - knockHit * .30f), up * .55f - heshamRight);
                targetR = glassCenter + heshamRight * .160f - up * (.098f - knockHit * .016f) + inward * Mathf.Lerp(.185f, .104f, knockHit);
                poseR = HandPoseType.KnockFist;
            }
            else
            {
                rotR = CastSkeleton.Aim(outward + up * .38f - heshamRight * .22f, up - outward * .3f);
                targetR = CastSkeleton.WristFor(false, rotR.Value, glassCenter + heshamRight * .090f - up * .220f + inward * .035f, .024f, .082f);
                poseR = HandPoseType.GripSteering;
            }

            Vector3 poleL = Hesham.transform.TransformPoint(new Vector3(-0.31f, -0.02f, 0.16f));
            Vector3 poleR = Hesham.transform.TransformPoint(new Vector3(0.31f, -0.02f, 0.16f));
            Hesham.Skeleton.SolveArmIK(true, targetL, poleL, rotL, 1f);
            Hesham.Skeleton.SolveArmIK(false, targetR, poleR, rotR, 1f);
            Hesham.Skeleton.SetHandPose(true, poseL);
            Hesham.Skeleton.SetHandPose(false, poseR);
            if (Hesham.Handcuffs) Hesham.Handcuffs.SyncPose();

            Hesham.ApplyHeadLookWithLead(0f, -2f);
            if (Hesham.Facial)
            {
                Hesham.Facial.EvaluateAt(t, FacialEmotion.Fear, 0.84f, speechIntensity: knockHit * 0.18f);
            }
        }

        // =========================================================================
        // PLAY MODE RUNTIME (FP Arms, DriverViewExternal, Lookouts, Hesham Escort)
        // =========================================================================
        private void UpdatePlay(float dt)
        {
            _playElapsed += dt;

            // 1. Player representation: either exterior seated 3P Ziad (DriverViewExternal) OR FP jacketed arms
            if (_driverExternalView && !_playerDown)
            {
                if (FirstPersonArms && FirstPersonArms.gameObject.activeSelf)
                    FirstPersonArms.SetVisible(false);
                UpdateExternalDriverZiad(Time.time);
            }
            else if (FirstPersonArms && !_playerDown)
            {
                FirstPersonArms.UpdatePlayHands(dt, Time.time);
            }

            if (RoomAttached)
            {
                // Published states own everybody now; the story copies would be duplicates.
                if (_localBody) { Destroy(_localBody.gameObject); _localBody = null; }
                foreach (var a in new[] { Seif, Gomaa, Hesham }) if (a && a.gameObject.activeSelf) a.gameObject.SetActive(false);
                return;
            }
            if (!_localBody) _localBody = FirstPersonBody.Create(transform, 0);
            _localBody.Infer(!_playerDown && !_playerInVehicle && !_driverExternalView);

            // 2. Motivated exit for Gomaa & Seif from HeroCar so active seats are usable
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
                AnimateIdleLookout(Gomaa, _playElapsed, 0.4f, isGomaa: true);
                AnimateIdleLookout(Seif, _playElapsed, 2.1f, isGomaa: false);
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

        /// <summary>
        /// Places 3P Ziad seated in world space aligned to Action's DriverPose anchor during DriverViewExternal
        /// (never reparented to the vehicle, hands gripping the steering wheel cleanly).
        /// </summary>
        public void UpdateExternalDriverZiad(float time)
        {
            if (!Ziad || !Ziad.Skeleton) return;
            Transform driverPose = FilmLink.Find("DriverPose");
            if (driverPose)
            {
                // DriverPose sits at seat hip/eye reference in vehicle world space
                Ziad.transform.SetPositionAndRotation(driverPose.position, driverPose.rotation);
                Ziad.Skeleton.ApplySeatedPose(spineLeanDeg: -4f, spineTwistDeg: 0f);
                Ziad.Skeleton.ApplyBreathing(time, 0.32f, 1.0f, 0.4f);

                // Hands grip steering wheel ~0.40m ahead and +0.44m above seat hip
                Vector3 wheelCenter = driverPose.TransformPoint(new Vector3(0f, 0.44f, 0.36f));
                Vector3 handL = wheelCenter - driverPose.right * 0.145f + driverPose.up * 0.04f;
                Vector3 handR = wheelCenter + driverPose.right * 0.145f + driverPose.up * 0.04f;
                Vector3 poleL = driverPose.TransformPoint(new Vector3(-0.34f, 0.22f, 0.06f));
                Vector3 poleR = driverPose.TransformPoint(new Vector3(0.34f, 0.22f, 0.06f));
                Quaternion gripL = CastSkeleton.Aim(driverPose.forward + driverPose.right * .30f, driverPose.up + driverPose.right * .35f), gripR = CastSkeleton.Aim(driverPose.forward - driverPose.right * .30f, driverPose.up - driverPose.right * .35f);
                Ziad.Skeleton.SolveArmIK(true, CastSkeleton.WristFor(true, gripL, handL), poleL, gripL, 1f);
                Ziad.Skeleton.SolveArmIK(false, CastSkeleton.WristFor(false, gripR, handR), poleR, gripR, 1f);
                Ziad.Skeleton.SetHandPose(true, HandPoseType.GripSteering);
                Ziad.Skeleton.SetHandPose(false, HandPoseType.GripSteering);
            }
            else if (_heroCar)
            {
                Ziad.SeatInVehicle(_heroCar, DriverHeadLocal, 0f, spineLeanDeg: -4f, spineTwistDeg: 0f);
                Ziad.Skeleton.ApplyBreathing(time, 0.32f, 1.0f, 0.4f);
                Vector3 wheelCenter = _heroSockets.Steering
                    ? _heroSockets.Steering.position
                    : _heroCar.TransformPoint(new Vector3(-0.40f, 0.96f, 0.56f));
                Vector3 handL = wheelCenter - _heroCar.right * 0.145f + _heroCar.up * 0.045f;
                Vector3 handR = wheelCenter + _heroCar.right * 0.145f + _heroCar.up * 0.045f;
                Vector3 poleL = _heroCar.TransformPoint(new Vector3(-0.68f, 0.72f, 0.34f));
                Vector3 poleR = _heroCar.TransformPoint(new Vector3(-0.12f, 0.72f, 0.34f));
                Quaternion gripL = CastSkeleton.Aim(_heroCar.forward + _heroCar.right * .30f, _heroCar.up + _heroCar.right * .35f), gripR = CastSkeleton.Aim(_heroCar.forward - _heroCar.right * .30f, _heroCar.up - _heroCar.right * .35f);
                Ziad.Skeleton.SolveArmIK(true, CastSkeleton.WristFor(true, gripL, handL), poleL, gripL, 1f);
                Ziad.Skeleton.SolveArmIK(false, CastSkeleton.WristFor(false, gripR, handR), poleR, gripR, 1f);
                Ziad.Skeleton.SetHandPose(true, HandPoseType.GripSteering);
                Ziad.Skeleton.SetHandPose(false, HandPoseType.GripSteering);
            }

            Ziad.ApplyHeadLookWithLead(Mathf.Sin(time * 0.8f) * 6f, 2f);
            if (Ziad.Facial) Ziad.Facial.EvaluateAt(time, FacialEmotion.Suspicion, 0.55f);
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

        private static void AnimateIdleLookout(CastActor actor, float t, float offset, bool isGomaa)
        {
            if (!actor || !actor.Skeleton) return;
            // Subtle lookout posture: Gomaa steady & grounded; Seif fidgets and checks watch periodically
            actor.Skeleton.ApplyLocomotion(t + offset, 0f, 0f, crouch: false, alert: isGomaa);
            if (!isGomaa)
            {
                float watchPeek = Mathf.Clamp01(Mathf.Sin((t + offset) * 0.42f) * 2.4f - 1.4f);
                if (watchPeek > 0.05f)
                {
                    Vector3 watchL = actor.Skeleton.Chest.TransformPoint(new Vector3(-0.08f, 0.04f, 0.30f));
                    actor.Skeleton.SolveArmIK(true, watchL, actor.Skeleton.Chest.TransformPoint(new Vector3(-0.34f, -0.22f, 0.06f)), null, watchPeek * 0.85f);
                    actor.Skeleton.SetHandPose(true, HandPoseType.WatchCheck);
                }
            }
            actor.ApplyHeadLookWithLead(Mathf.Sin(t * (isGomaa ? 0.55f : 0.88f) + offset) * (isGomaa ? 20f : 28f), isGomaa ? 1f : 3f);
            if (actor.Facial) actor.Facial.EvaluateAt(t + offset, isGomaa ? FacialEmotion.Suspicion : FacialEmotion.Nervousness, 0.65f);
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
            _rescueExitElapsed += dt;

            Vector3 d = escort.position - _heshamLastPos;
            d.y = 0f;
            float speed = dt > 0.0001f ? d.magnitude / dt : 0f;
            float turnRate = dt > 0.0001f ? Mathf.DeltaAngle(_heshamLastYaw, escort.eulerAngles.y) / dt : 0f;
            _heshamLastPos = escort.position;
            _heshamLastYaw = escort.eulerAngles.y;

            if (_heshamInVehicle)
            {
                Hesham.Skeleton.ApplySeatedPose(spineLeanDeg: -3f, spineTwistDeg: 0f);
                Hesham.Skeleton.ApplyBreathing(_heshamAnimTime, 0.36f, 1.15f);
                // Holds dash/seat edge nervously while riding
                Vector3 braceL = Hesham.Skeleton.Chest.TransformPoint(new Vector3(-0.16f, -0.10f, 0.34f));
                Vector3 braceR = Hesham.Skeleton.Chest.TransformPoint(new Vector3(0.16f, -0.10f, 0.34f));
                Hesham.Skeleton.SolveArmIK(true, braceL, Hesham.Skeleton.Chest.TransformPoint(new Vector3(-0.34f, -0.24f, 0.04f)), null, 0.7f);
                Hesham.Skeleton.SolveArmIK(false, braceR, Hesham.Skeleton.Chest.TransformPoint(new Vector3(0.34f, -0.24f, 0.04f)), null, 0.7f);
                Hesham.ApplyHeadLookWithLead(Mathf.Sin(_heshamAnimTime * 0.85f) * 20f, 0f);
            }
            else
            {
                // Guarded first step out of confinement (0..1.8s after Rescue): rubs freed wrists, wary crouch
                float exitWeight = 1f - Smooth01((_rescueExitElapsed - 0.8f) / 1.0f);
                bool wary = exitWeight > 0.25f || speed > 2.3f;
                Hesham.Skeleton.ApplyLocomotion(_heshamAnimTime, speed, turnRate, crouch: exitWeight > 0.45f && speed < 1.2f, alert: wary);

                if (exitWeight > 0.05f && speed < 1.6f)
                {
                    // Rubs freed right wrist near chest after handcuffs come off
                    Vector3 rubL = Hesham.Skeleton.Chest.TransformPoint(new Vector3(-0.04f, -0.06f, 0.28f));
                    Vector3 rubR = Hesham.Skeleton.Chest.TransformPoint(new Vector3(0.05f, -0.05f, 0.28f));
                    Hesham.Skeleton.SolveArmIK(true, rubL, Hesham.Skeleton.Chest.TransformPoint(new Vector3(-0.32f, -0.22f, 0.04f)), null, exitWeight * 0.85f);
                    Hesham.Skeleton.SolveArmIK(false, rubR, Hesham.Skeleton.Chest.TransformPoint(new Vector3(0.32f, -0.22f, 0.04f)), null, exitWeight * 0.85f);
                }

                float lookYaw = speed > 0.3f ? Mathf.Clamp(turnRate * 0.16f, -30f, 30f) : Mathf.Sin(_heshamAnimTime * 0.9f) * 22f;
                Hesham.ApplyHeadLookWithLead(lookYaw, exitWeight > 0.3f ? 6f : 0f);
            }

            if (Hesham.Facial)
            {
                Hesham.Facial.EvaluateAt(_heshamAnimTime, speed > 2.5f ? FacialEmotion.Fear : FacialEmotion.Nervousness, 0.68f);
            }
        }

        // =========================================================================
        // MISSION 01 FINALE — DETERMINISTIC ABSOLUTE-TIME SAMPLING (0.0 .. 16.0 s)
        // =========================================================================
        public void SampleFinale(float t)
        {
            t = Mathf.Clamp(t, 0f, 16f);
            ShowAllHeroActors(true);

            Transform deck = FilmLink.Find("FerryDeck");
            if (!deck) deck = FilmLink.Find("Ferry");
            Vector3 deckPos = deck ? deck.position : FallbackFerryPos;
            Quaternion deckRot = deck ? deck.rotation : Quaternion.identity;

            float swayRoll = Mathf.Sin(t * 1.1f) * 1.1f;
            Vector3 deckOrigin = deckPos + new Vector3(0f, 0.10f + Mathf.Sin(t * 1.4f) * 0.010f, 0f);

            // 1. Cassette player on crate stand in front of Gomaa (within comfortable arm reach!)
            if (_finaleTapeDeck != null)
            {
                _finaleTapeDeck.Root.gameObject.SetActive(true);
                Vector3 tapeLocal = new Vector3(0.22f, 0.86f, 0.42f);
                _finaleTapeDeck.Root.SetPositionAndRotation(deckOrigin + deckRot * tapeLocal, deckRot * Quaternion.Euler(0f, 180f, 0f));
                bool tapePlaying = t < 12.85f;
                float stopPress = Smooth01((t - 12.66f) / 0.19f);
                _finaleTapeDeck.SampleAt(t, tapePlaying, stopPress);
            }

            // 2. Solid wooden deck crate in front of Seif so the payroll case slams onto a real surface (NEVER floats!)
            Vector3 crateLocal = new Vector3(-0.56f, 0f, 0.24f);
            const float crateHeight = 0.74f;
            if (_finaleCaseCrate)
            {
                _finaleCaseCrate.SetActive(true);
                _finaleCaseCrate.transform.SetPositionAndRotation(deckOrigin + deckRot * crateLocal, deckRot * Quaternion.Euler(0f, -14f, 0f));
            }

            bool hasCase = FilmLink.CaseTaken;
            if (_payrollCaseProp)
            {
                _payrollCaseProp.SetActive(hasCase);
                if (hasCase)
                {
                    // Smooth gravity-weighted slam 5.20..6.05s from Seif's right side directly onto crate top (y = 0.74m)!
                    float slamU = Smooth01((t - 5.20f) / 0.85f);
                    float dropCurve = slamU * slamU;
                    Vector3 holdP = deckOrigin + deckRot * new Vector3(-0.74f, 1.06f, 0.20f);
                    Vector3 crateTopP = deckOrigin + deckRot * new Vector3(crateLocal.x, crateHeight, crateLocal.z);
                    _payrollCaseProp.transform.position = Vector3.Lerp(holdP, crateTopP, dropCurve);
                    _payrollCaseProp.transform.rotation = deckRot * Quaternion.Euler(0f, Mathf.Lerp(12f, -14f, slamU), 0f);
                }
            }

            // Place all four teammates grounded on FerryDeck in a tight dramatic semicircle
            // Gomaa stands at (0.30, 0, 0.72) — well within arm's reach of FinaleTape at (0.22, 0.86, 0.42)!
            PlaceOnDeck(Seif, deckOrigin, deckRot, new Vector3(-0.92f, 0f, 0.35f), 148f);
            PlaceOnDeck(Hesham, deckOrigin, deckRot, new Vector3(-0.24f, 0f, 0.84f), 172f);
            PlaceOnDeck(Gomaa, deckOrigin, deckRot, new Vector3(0.30f, 0f, 0.72f), -168f);
            PlaceOnDeck(Ziad, deckOrigin, deckRot, new Vector3(1.00f, 0f, 0.26f), -138f);

            // 1. SEIF: 5-10s slams case solidly onto crate (CaseTaken) OR stares down at empty palms (!CaseTaken)
            if (Seif && Seif.Skeleton)
            {
                Seif.Skeleton.ApplyLocomotion(t, 0f, 0f);
                Seif.Skeleton.Hips.localRotation *= Quaternion.Euler(0f, 0f, swayRoll);
                if (hasCase && _payrollCaseProp)
                {
                    float slam = Smooth01((t - 5.20f) / 0.85f);
                    float release = Smooth01((t - 6.75f) / 0.85f);
                    // Grip top handle cleanly (+0.365m above case base), then release back to waist
                    Vector3 handleWorld = _payrollCaseProp.transform.TransformPoint(new Vector3(0f, 0.365f, 0f));
                    Seif.Skeleton.Spine.localRotation *= Quaternion.Euler(8f * (1f - release), -10f * (1f - release), 0f);
                    Seif.Skeleton.SolveArmIK(false, handleWorld, Seif.transform.TransformPoint(new Vector3(0.36f, 1.06f, 0.08f)),
                        _payrollCaseProp.transform.rotation * Quaternion.Euler(-48f, -15f, -12f), 1f - release);
                    Seif.Skeleton.SetHandPose(false, slam < 0.96f ? HandPoseType.HoldCase : HandPoseType.Relaxed);
                    Seif.ApplyHeadLookWithLead(t >= 7.2f ? 26f : -8f, t >= 5.3f && t < 7.2f ? 16f : 0f);
                    if (Seif.Facial) Seif.Facial.EvaluateAt(t, t < 7.6f ? FacialEmotion.Confidence : FacialEmotion.Confusion, 0.82f);
                }
                else
                {
                    // Empty upturned palms clearly framed in CameraTrack's 5..7s shot!
                    float stare = Bell(t, 4.8f, 5.45f, 9.2f, 10.4f);
                    Vector3 emptyL = Seif.transform.TransformPoint(new Vector3(-0.15f, 1.10f, 0.36f));
                    Vector3 emptyR = Seif.transform.TransformPoint(new Vector3(0.15f, 1.10f, 0.36f));
                    Quaternion palmUpL = Seif.transform.rotation * Quaternion.Euler(-74f, 16f, 78f);
                    Quaternion palmUpR = Seif.transform.rotation * Quaternion.Euler(-74f, -16f, -78f);
                    Seif.Skeleton.SolveArmIK(true, emptyL, Seif.transform.TransformPoint(new Vector3(-0.34f, 0.90f, 0.08f)), palmUpL, stare);
                    Seif.Skeleton.SolveArmIK(false, emptyR, Seif.transform.TransformPoint(new Vector3(0.34f, 0.90f, 0.08f)), palmUpR, stare);
                    Seif.Skeleton.SetHandPose(true, HandPoseType.OpenPalm);
                    Seif.Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                    Seif.ApplyHeadLookWithLead(Mathf.Sin(t * 2.2f) * 8f * stare, 24f * stare);
                    if (Seif.Facial) Seif.Facial.EvaluateAt(t, FacialEmotion.Frustration, 0.88f);
                }
            }

            // 2. HESHAM: 7-10s freezes & recognizes voice on tape («استنى… أنا عارف الصوت ده.»)
            if (Hesham && Hesham.Skeleton)
            {
                if (Hesham.Handcuffs) Hesham.Handcuffs.SetCuffed(false);
                Hesham.Skeleton.ApplyLocomotion(t + 1.1f, 0f, 0f);
                float realize = Smooth01((t - 6.7f) / 0.55f);
                if (realize > 0.05f)
                {
                    Vector3 gestR = Hesham.transform.TransformPoint(new Vector3(0.17f, 1.22f, 0.34f));
                    Hesham.Skeleton.SolveArmIK(false, gestR, Hesham.transform.TransformPoint(new Vector3(0.35f, 0.96f, 0.08f)), null, realize * (1f - Smooth01((t - 11.2f) / 1.0f)));
                    Hesham.Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                }
                Hesham.ApplyHeadLookWithLead(Mathf.Lerp(-12f, 18f, realize), Mathf.Lerp(4f, -3f, realize));
                if (Hesham.Facial)
                {
                    FacialEmotion emo = t < 6.8f ? FacialEmotion.Sadness : (t < 10.5f ? FacialEmotion.Surprise : FacialEmotion.Suspicion);
                    DialogueLineId line = (t >= 7.0f && t <= 10.0f) ? DialogueLineId.Finale07_Hesham_KnowThatVoice : DialogueLineId.None;
                    float lineElapsed = line != DialogueLineId.None ? (t - 7.0f) : 0f;
                    Hesham.Facial.EvaluateDialogueAt(t, emo, 0.86f, line, lineElapsed, shouting: false);
                }
            }

            // 3. GOMAA: 10-16s cold stillness, leans in smoothly and presses FinaleTape STOP button directly at 12.85s!
            if (Gomaa && Gomaa.Skeleton)
            {
                Gomaa.Skeleton.ApplyLocomotion(t + 2.3f, 0f, 0f);
                float reachStop = Smooth01((t - 11.55f) / 1.15f);
                float pressDip = Smooth01((t - 12.66f) / 0.19f);

                // Deliberate torso lean brings Gomaa's shoulder comfortably over the cassette stand
                Gomaa.Skeleton.Spine.localRotation *= Quaternion.Euler(14f * reachStop, -6f * reachStop, 0f);
                Gomaa.Skeleton.Chest.localRotation *= Quaternion.Euler(10f * reachStop, -4f * reachStop, 0f);

                if (_finaleTapeDeck != null && reachStop > 0.01f)
                {
                    Vector3 stopBtnWorld = _finaleTapeDeck.StopButton
                        ? _finaleTapeDeck.StopButton.position
                        : _finaleTapeDeck.Root.position;

                    // HandR origin sits ~0.14m back/up from the extended IndexR fingertip so fingertip lands dead-center on StopButton!
                    Quaternion handPressRot = Gomaa.transform.rotation * Quaternion.Euler(-44f, 6f, -6f);
                    Gomaa.Skeleton.SetHandPose(false, HandPoseType.PressButton);
                    var tip = Gomaa.Skeleton.RightHand.IndexTip;
                    Vector3 fingerTipOffset = handPressRot * (tip ? Gomaa.Skeleton.HandR.InverseTransformPoint(tip.position) : new Vector3(-0.016f, -0.175f, 0.028f));
                    Vector3 targetTip = stopBtnWorld + Vector3.up * (0.010f - 0.006f * pressDip);
                    Vector3 wristTarget = targetTip - fingerTipOffset;

                    Vector3 elbowPole = Gomaa.transform.TransformPoint(new Vector3(0.38f, 1.05f, 0.08f));
                    Gomaa.Skeleton.SolveArmIK(false, wristTarget, elbowPole, handPressRot, reachStop);
                    Gomaa.Skeleton.SetHandPose(false, HandPoseType.PressButton);
                }

                Gomaa.ApplyHeadLookWithLead(Mathf.Lerp(-10f, 4f, reachStop), Mathf.Lerp(2f, 24f, reachStop));
                if (Gomaa.Facial)
                {
                    Gomaa.Facial.EvaluateAt(t, t < 10.0f ? FacialEmotion.Neutral : FacialEmotion.Suspicion, t < 10.0f ? 0.45f : 0.90f);
                }
            }

            // 4. ZIAD: watches dawn, tracks Seif -> Hesham -> Gomaa stopping the tape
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
                    Ziad.Facial.EvaluateAt(t, zEmo, 0.78f);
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
