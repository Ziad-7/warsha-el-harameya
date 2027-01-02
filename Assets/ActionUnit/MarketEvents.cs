using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        public int marketSeed = 517;

        enum RoutineKind { Generic, PorterA, PorterB, VendorCrate, BreadQueue, Mechanic, Commuter, ElderWatch, MarketWitness, KioskWoman, Reporter }
        enum DeliveryStage { Waiting, TruckArriving, Unloading, TrolleyCrossing, PorterWaving, LaneClearing, Done }

        struct MarketAnchors
        {
            public bool hasDistrictGroup;
            public Vector3 breadQueue, breadFace;
            public Vector3 unloadStart, unloadStartFace;
            public Vector3 unloadEnd, unloadEndFace;
            public Vector3 witnessPos, witnessFace;
            public Vector3 lookoutPos, lookoutFace;
            public Vector3 fuseBoxPos;
            public Transform gateLeaf;
            public Collider gateCollider;
            public Quaternion gateClosedRot;
            public Vector3 gateUsePos;
            public Vector3 pickupStopPos, pickupStopFace;
            public Vector3 roofWatchPos, roofWatchFace;
            public Vector3 stairDoorPos;
        }

        MarketAnchors market;
        System.Random marketRng;
        DeliveryStage deliveryStage;
        float deliveryTimer, witnessCooldown, porterWaveTimer, impatientHornTimer;
        int witnessTalkCount;
        bool marketMetSent, marketDistractedSent, marketGateOpenSent, marketGateOpened;
        bool hasWorkshopKey;
        float gateOpenProgress;

        Transform deliveryTrolley, workshopKeyProp, kioskStand;
        Vehicle deliveryTruck;
        Person porterA, porterB, marketWitness, marketLookout, kioskWoman, reporterCiv;
        Vector3 weddingPos, checkpointPos, taxiBayPos, workshopSitePos, freight417Pos, ferryQueuePos;
        bool hasPhase4Sites;
        readonly List<Person> breadQueuePeople = new();
        float breadServeTimer;

        // Acceptance telemetry counters (exposed cleanly for local harness inspection)
        public int TelemetryActivePeople { get; private set; }
        public int TelemetryQueuedJobs { get; private set; }
        public int TelemetryCompletedRoutines { get; private set; }
        public int TelemetryBlockedActors { get; private set; }
        public int TelemetryDespawns { get; private set; }
        public int TelemetryCollisions { get; private set; }
        public string TelemetryDeliveryStage => deliveryStage.ToString();
        public bool HasWorkshopKey => hasWorkshopKey;
        public bool MarketMetDone => marketMetSent;
        public bool MarketDistractedDone => marketDistractedSent;
        public bool MarketGateOpenDone => marketGateOpenSent;

        void ResolveMarketLife()
        {
            market = default;
            marketRng = new System.Random(marketSeed);
            deliveryStage = DeliveryStage.Waiting;
            deliveryTimer = witnessCooldown = porterWaveTimer = impatientHornTimer = 0;
            witnessTalkCount = 0;
            marketMetSent = marketDistractedSent = marketGateOpenSent = marketGateOpened = false;
            hasWorkshopKey = false;
            gateOpenProgress = 0;
            breadServeTimer = 0;
            breadQueuePeople.Clear();
            porterA = porterB = marketWitness = marketLookout = null;
            deliveryTruck = null;
            TelemetryCompletedRoutines = TelemetryBlockedActors = TelemetryDespawns = TelemetryCollisions = 0;

            var group = FilmLink.Find("MarketLife");
            market.hasDistrictGroup = group != null;

            Transform Child(string name) => group ? group.Find(name) : null;
            Vector3 mkt = Point("Market", -110, 34);

            // Resolve BreadQueue (prefer MarketLife/BreadQueue -> safe market west stall edge in eye-level market view!)
            var t = Child("BreadQueue");
            if (t) { market.breadQueue = t.position; market.breadFace = Flat(t.forward).normalized; }
            else
            {
                market.breadQueue = new Vector3(mkt.x - 7.5f, 0, mkt.z + 8f);
                market.breadFace = left;
            }
            if (market.breadFace.sqrMagnitude < .01f) market.breadFace = left;

            t = Child("UnloadStart");
            if (t) { market.unloadStart = t.position; market.unloadStartFace = Flat(t.forward).normalized; }
            else { market.unloadStart = new Vector3(mkt.x - 1.8f, 0, mkt.z + 5f); market.unloadStartFace = forward; }

            t = Child("UnloadEnd");
            if (t) { market.unloadEnd = t.position; market.unloadEndFace = Flat(t.forward).normalized; }
            else { market.unloadEnd = new Vector3(mkt.x - 2.2f, 0, mkt.z + 20f); market.unloadEndFace = left; }

            t = Child("Witness");
            if (t) { market.witnessPos = t.position; market.witnessFace = Flat(t.forward).normalized; }
            else { market.witnessPos = new Vector3(mkt.x + 5.5f, 0, mkt.z + 10f); market.witnessFace = left; }

            t = Child("Lookout");
            if (t) { market.lookoutPos = t.position; market.lookoutFace = Flat(t.forward).normalized; }
            else { market.lookoutPos = new Vector3(mkt.x + 15.5f, 0, mkt.z - 12f); market.lookoutFace = left; }

            t = Child("FuseBox");
            market.fuseBoxPos = t ? t.position : new Vector3(mkt.x - 6.8f, 0, mkt.z - 2f);

            // GateLeaf: District's movable hinge subtree OR baseline Pry_MarketAlleyDoor
            t = Child("GateLeaf");
            if (!t)
            {
                var fallbackGate = GameObject.Find("Pry_MarketAlleyDoor");
                if (fallbackGate) t = fallbackGate.transform;
            }
            market.gateLeaf = t;
            if (t)
            {
                market.gateClosedRot = t.localRotation;
                market.gateCollider = t.GetComponentInChildren<Collider>();
            }

            var gu = Child("GateUse");
            market.gateUsePos = gu ? gu.position : (t ? t.position + new Vector3(-1.4f, 0, 1.6f) : new Vector3(-85.4f, 0, 21.6f));

            t = Child("PickupStop");
            if (t) { market.pickupStopPos = t.position; market.pickupStopFace = Flat(t.forward).normalized; }
            else { market.pickupStopPos = new Vector3(mkt.x + 2.5f, 0, mkt.z - 62f); market.pickupStopFace = forward; }

            t = Child("RoofWatch");
            if (t) { market.roofWatchPos = t.position; market.roofWatchFace = Flat(t.forward).normalized; }
            else { market.roofWatchPos = new Vector3(-92f, 3.8f, 42f); market.roofWatchFace = Flat(market.witnessPos - new Vector3(-92f, 0, 42f)).normalized; }

            t = Child("StairDoor");
            market.stairDoorPos = t ? t.position : new Vector3(-92f, 0, 26f);

            // Resolve optional Phase 4 District Sites (Phase4Sites) with safe baseline fallbacks!
            var p4Sites = FilmLink.Find("Phase4Sites");
            hasPhase4Sites = p4Sites != null;
            Vector3 Site(string n, Vector3 fb) { var s = p4Sites ? p4Sites.Find(n) : null; return s ? s.position : fb; }
            weddingPos = Site("Wedding", new Vector3(mkt.x - 16f, 0, mkt.z - 22f));
            checkpointPos = Site("Checkpoint", new Vector3(mkt.x + 28f, 0, mkt.z - 32f));
            taxiBayPos = Site("TaxiBay", new Vector3(mkt.x + 6f, 0, mkt.z - 48f));
            workshopSitePos = Site("Workshop", new Vector3(mkt.x + 12f, 0, mkt.z - 42f));
            freight417Pos = Site("Freight417", new Vector3(mkt.x + 4f, 0, mkt.z - 16f));
            ferryQueuePos = Site("FerryQueue", Point("Ferry", 208, 72) + left * 6f);

            BuildMarketProps();
            SpawnMarketCast();
        }

        void BuildMarketProps()
        {
            // Rolling wooden delivery trolley pushed by porters along UnloadStart -> UnloadEnd
            if (deliveryTrolley) Destroy(deliveryTrolley.gameObject);
            deliveryTrolley = Node("DeliveryTrolley", transform);
            Vector3 startAt = Floor(market.unloadStart, out var fl) ? fl : market.unloadStart;
            deliveryTrolley.SetPositionAndRotation(startAt + right * 1.4f, Quaternion.LookRotation(Flat(market.unloadEnd - market.unloadStart).sqrMagnitude > .01f ? Flat(market.unloadEnd - market.unloadStart).normalized : forward));
            Color wood = new(.48f, .33f, .19f), iron = new(.16f, .18f, .20f), tomato = new(.72f, .20f, .14f), citrus = new(.84f, .52f, .12f), leaf = new(.22f, .44f, .18f);
            Piece(deliveryTrolley, "Bed", new(0, .38f, 0), new(.84f, .09f, 1.38f), wood);
            Piece(deliveryTrolley, "RailL", new(-.39f, .64f, -.64f), new(.05f, .54f, .05f), iron);
            Piece(deliveryTrolley, "RailR", new(.39f, .64f, -.64f), new(.05f, .54f, .05f), iron);
            Piece(deliveryTrolley, "PushBar", new(0, .90f, -.64f), new(.84f, .05f, .05f), iron);
            for (int w = 0; w < 4; w++)
                PieceCyl(deliveryTrolley, "Wheel" + w, new(w % 2 == 0 ? -.44f : .44f, .19f, w < 2 ? .42f : -.42f), new(.36f, .06f, .36f), iron, Quaternion.Euler(0, 0, 90));
            // Stacked produce crates on trolley bed
            Piece(deliveryTrolley, "CrateA", new(0, .59f, .26f), new(.68f, .32f, .46f), wood);
            Piece(deliveryTrolley, "ProduceA", new(0, .77f, .26f), new(.58f, .10f, .38f), tomato);
            Piece(deliveryTrolley, "CrateB", new(0, .59f, -.24f), new(.68f, .32f, .44f), wood);
            Piece(deliveryTrolley, "ProduceB", new(0, .77f, -.24f), new(.58f, .10f, .36f), citrus);
            Piece(deliveryTrolley, "CrateTop", new(0, .91f, .02f), new(.58f, .24f, .40f), wood);
            Piece(deliveryTrolley, "ProduceTop", new(0, 1.05f, .02f), new(.48f, .09f, .32f), leaf);

            // Visually discoverable brass Workshop Key on wooden tag beside FuseBox / MarketOffice
            if (workshopKeyProp) Destroy(workshopKeyProp.gameObject);
            workshopKeyProp = Node("WorkshopKey", transform);
            Vector3 keyAt = Floor(market.fuseBoxPos, out var kfl) ? kfl : market.fuseBoxPos;
            workshopKeyProp.position = keyAt + up * .52f;
            Color brass = new(.88f, .68f, .22f), tagWood = new(.66f, .46f, .22f);
            Piece(workshopKeyProp, "KeyCrateStand", new(0, -.26f, 0), new(.38f, .52f, .34f), wood);
            Piece(workshopKeyProp, "KeyTag", new(-.04f, .03f, 0), new(.11f, .022f, .055f), tagWood);
            PieceCyl(workshopKeyProp, "KeyBow", new(.045f, .03f, 0), new(.042f, .010f, .042f), brass, Quaternion.identity);
            Piece(workshopKeyProp, "KeyBlade", new(.095f, .03f, 0), new(.085f, .010f, .016f), brass);
            Piece(workshopKeyProp, "KeyTeeth", new(.125f, .03f, .014f), new(.024f, .010f, .016f), brass);
        }

        void AttachHandProp(Person a, RoutineKind kind)
        {
            if (!a.root) return;
            Transform propRoot = Node("HandProp", a.root);
            a.handProp = propRoot;
            Color wood = new(.52f, .36f, .20f), bread = new(.82f, .64f, .34f), iron = new(.28f, .31f, .34f),
                  bag = new(.36f, .28f, .20f), paper = new(.88f, .84f, .74f);
            switch (kind)
            {
                case RoutineKind.PorterA:
                case RoutineKind.PorterB:
                case RoutineKind.VendorCrate:
                    propRoot.localPosition = new(0, .96f, .40f);
                    Piece(propRoot, "CarryCrate", zero, new(.44f, .24f, .34f), wood);
                    Piece(propRoot, "CarryGoods", up * .13f, new(.36f, .08f, .26f), kind == RoutineKind.VendorCrate ? new(.24f, .48f, .20f) : new(.80f, .42f, .12f));
                    if (kind == RoutineKind.PorterA || kind == RoutineKind.PorterB) propRoot.gameObject.SetActive(false);
                    break;
                case RoutineKind.BreadQueue:
                    propRoot.localPosition = new(.22f, .92f, .28f);
                    Piece(propRoot, "BreadTray", zero, new(.34f, .04f, .26f), wood);
                    PieceCyl(propRoot, "LoafA", new(-.07f, .04f, 0), new(.14f, .04f, .14f), bread, Quaternion.identity);
                    PieceCyl(propRoot, "LoafB", new(.08f, .04f, .03f), new(.13f, .04f, .13f), bread, Quaternion.identity);
                    propRoot.gameObject.SetActive(false); // Shown after being served at front of bread queue!
                    break;
                case RoutineKind.Mechanic:
                    propRoot.localPosition = new(.28f, .88f, .22f);
                    Piece(propRoot, "WrenchShaft", zero, new(.03f, .03f, .28f), iron);
                    Piece(propRoot, "WrenchJaw", new(0, 0, .14f), new(.07f, .03f, .06f), iron);
                    break;
                case RoutineKind.Commuter:
                    propRoot.localPosition = new(-.28f, .76f, .04f);
                    Piece(propRoot, "Satchel", zero, new(.12f, .28f, .34f), bag);
                    break;
                case RoutineKind.ElderWatch:
                    propRoot.localPosition = new(.29f, .46f, .18f);
                    PieceCyl(propRoot, "Cane", zero, new(.028f, .46f, .028f), wood, Quaternion.identity);
                    Piece(propRoot, "CaneHook", new(0, .46f, -.04f), new(.032f, .032f, .10f), wood);
                    break;
                case RoutineKind.MarketWitness:
                    propRoot.localPosition = new(.24f, 1.02f, .28f);
                    Piece(propRoot, "LedgerBoard", zero, new(.22f, .28f, .02f), wood);
                    Piece(propRoot, "LedgerSheet", new(0, 0, -.014f), new(.18f, .23f, .008f), paper);
                    break;
                case RoutineKind.KioskWoman:
                    propRoot.localPosition = new(.20f, 1.00f, .28f);
                    PieceCyl(propRoot, "TeaKettle", zero, new(.14f, .11f, .14f), new(.72f, .52f, .18f), Quaternion.identity, .65f, .55f);
                    PieceCyl(propRoot, "TeaGlass", new(-.14f, -.02f, .04f), new(.06f, .07f, .06f), new(.84f, .88f, .86f), Quaternion.identity, .1f, .85f);
                    break;
                case RoutineKind.Reporter:
                    propRoot.localPosition = new(.22f, 1.04f, .28f);
                    Piece(propRoot, "PressCamera", zero, new(.14f, .09f, .08f), new(.08f, .08f, .09f), .3f, .4f);
                    Piece(propRoot, "PressNotebook", new(-.24f, -.04f, .02f), new(.14f, .18f, .02f), paper);
                    break;
                default:
                    Destroy(propRoot.gameObject);
                    a.handProp = null;
                    break;
            }
        }

        static GameObject ResolveCastArchetype(RoutineKind kind)
        {
            string res = kind switch
            {
                RoutineKind.KioskWoman or RoutineKind.VendorCrate => "Film/People/Vendor",
                RoutineKind.Reporter => "Film/People/Reporter",
                RoutineKind.Mechanic => "Film/People/Mechanic",
                RoutineKind.PorterA or RoutineKind.PorterB => "Film/People/Driver",
                RoutineKind.MarketWitness => "Film/People/Dispatcher",
                _ => "Film/People/Resident"
            };
            return Resources.Load<GameObject>(res);
        }

        void SpawnMarketCast()
        {
            // Assign purposeful market routines to civilians near the market (or instantiate 05-Cast Film/People/* archetypes when present!)
            var civs = people.FindAll(p => p.civilian && p.hp > 0);
            int nextCiv = 0;

            Person AcquireMarketCiv(Vector3 targetPos, Vector3 faceDir, RoutineKind kind, float pace)
            {
                Vector3 at = Standing(targetPos, out var g) ? g : Safe(targetPos);
                Quaternion rot = Quaternion.LookRotation(faceDir.sqrMagnitude > .01f ? faceDir : forward);
                Person a = null;

                // Prefer 05-Cast archetype prefab (Film/People/*) when merged, falling back cleanly to pooled CivilianModel!
                var castArchetype = ResolveCastArchetype(kind);
                if (castArchetype)
                {
                    var go = Instantiate(castArchetype, at, rot, transform).transform;
                    go.gameObject.SetActive(true);
                    foreach (var c in go.GetComponentsInChildren<Camera>(true)) Destroy(c);
                    foreach (var al in go.GetComponentsInChildren<AudioListener>(true)) Destroy(al);
                    if (!go.GetComponentInChildren<Collider>())
                    {
                        var col = go.gameObject.AddComponent<CapsuleCollider>();
                        col.center = up * .9f; col.height = 1.8f; col.radius = .32f;
                    }
                    var anim = go.GetComponentInChildren<Animator>();
                    a = new Person { entityId = nextCivilianId++, root = go, anim = anim && anim.runtimeAnimatorController ? anim : null, civilian = true, goal = at, mark = at, number = people.Count };
                    people.Add(a);
                }
                else if (nextCiv < civs.Count)
                {
                    a = civs[nextCiv++];
                    Vacate(a);
                    a.root.SetPositionAndRotation(at, rot);
                }
                else if (people.Count < civilianBudget + 12)
                {
                    var tpl = FilmLink.Find("CivilianModel");
                    if (!tpl) return null;
                    var go = Instantiate(tpl, at, rot, transform);
                    go.gameObject.SetActive(true);
                    if (!go.GetComponentInChildren<Collider>())
                    {
                        var col = go.gameObject.AddComponent<CapsuleCollider>();
                        col.center = up * .9f; col.height = 1.8f; col.radius = .32f;
                    }
                    var anim = go.GetComponentInChildren<Animator>();
                    a = new Person { entityId = nextCivilianId++, root = go, anim = anim && anim.runtimeAnimatorController ? anim : null, civilian = true, goal = at, mark = at, number = people.Count };
                    people.Add(a);
                }
                if (a == null) return null;
                a.routine = kind;
                a.pace = pace;
                a.goal = at;
                a.homePos = at;
                a.homeFace = faceDir.sqrMagnitude > .01f ? faceDir.normalized : forward;
                a.task = Task.Walk;
                a.think = clock + .05f * nextCiv;
                AttachHandProp(a, kind);
                return a;
            }

            // 1. Two Porters unloading & pushing the morning trolley
            Vector3 trolleyDir = Flat(market.unloadEnd - market.unloadStart).sqrMagnitude > .01f
                ? Flat(market.unloadEnd - market.unloadStart).normalized : forward;
            porterA = AcquireMarketCiv(market.unloadStart + right * 1.6f - trolleyDir * 1.2f, trolleyDir, RoutineKind.PorterA, 1.32f);
            porterB = AcquireMarketCiv(market.unloadStart + right * 2.5f + trolleyDir * 0.6f, -right, RoutineKind.PorterB, 1.28f);

            // 2. Unwelcome Witness with sightline to unloading lane
            marketWitness = AcquireMarketCiv(market.witnessPos, market.witnessFace, RoutineKind.MarketWitness, 1.15f);

            // 3. Bread Queue (3 people standing in an orderly line facing the bakery/stall, NEVER facing a wall!)
            Vector3 qBack = -market.breadFace;
            for (int q = 0; q < 3; q++)
            {
                Vector3 slotPos = market.breadQueue + qBack * (q * 1.35f);
                var qp = AcquireMarketCiv(slotPos, market.breadFace, RoutineKind.BreadQueue, 1.18f);
                if (qp != null) { qp.queueSlot = q; breadQueuePeople.Add(qp); }
            }

            // 4. Market Vendor carrying crates across pavement
            Vector3 mkt = Point("Market", -110, 34);
            var vendor = AcquireMarketCiv(new Vector3(mkt.x - 8.5f, 0, mkt.z + 2f), right, RoutineKind.VendorCrate, 1.16f);
            if (vendor != null) vendor.altPos = Safe(new Vector3(mkt.x + 8.5f, 0, mkt.z + 4f));

            // 5. Mechanic inspecting engine at Phase4Sites/Workshop -> StreetStops Workshop_ -> fallback
            Stop workStop = stops.Find(s => s.job == 2);
            Vector3 mechPos = hasPhase4Sites ? workshopSitePos : (workStop != null ? workStop.at : workshopSitePos);
            Vector3 mechFace = workStop != null ? Flat(workStop.face).normalized : forward;
            AcquireMarketCiv(mechPos, mechFace, RoutineKind.Mechanic, 1.05f);

            // 6. Hurrying Commuter + Older Resident watching the road
            Stop waitStop = stops.Find(s => s.job == 3);
            Vector3 commPos = waitStop != null ? waitStop.at + back * 8f : taxiBayPos + back * 6f;
            var comm = AcquireMarketCiv(commPos, forward, RoutineKind.Commuter, 1.58f);
            if (comm != null) comm.altPos = waitStop != null ? waitStop.at : Safe(taxiBayPos);

            var elder = AcquireMarketCiv(new Vector3(mkt.x + 6.5f, 0, mkt.z + 10f), left, RoutineKind.ElderWatch, 0.88f);
            if (elder != null) elder.altPos = Safe(new Vector3(mkt.x + 6.5f, 0, mkt.z - 4f));

            // 7. Woman running a corner tea/snack kiosk + Kiosk Counter prop
            Vector3 kioskAt = Safe(new Vector3(mkt.x - 10.5f, 0, mkt.z - 6.5f));
            kioskWoman = AcquireMarketCiv(kioskAt, right, RoutineKind.KioskWoman, 0.95f);
            if (kioskStand) Destroy(kioskStand.gameObject);
            kioskStand = Node("CornerKiosk", transform);
            kioskStand.SetPositionAndRotation(kioskAt + right * .85f, Quaternion.LookRotation(right));
            Color kWood = new(.44f, .28f, .15f), kBrass = new(.84f, .62f, .22f);
            Piece(kioskStand, "Counter", new(0, .52f, 0), new(1.65f, 1.04f, .62f), kWood, .08f, .22f);
            Piece(kioskStand, "Samovar", new(-.42f, 1.24f, 0), new(.22f, .38f, .22f), kBrass, .65f, .55f);

            // 8. Local Reporter walking between market, witness, and Freight417/checkpoint taking notes/photos
            reporterCiv = AcquireMarketCiv(new Vector3(mkt.x + 9.5f, 0, mkt.z + 1.5f), left, RoutineKind.Reporter, 1.26f);
            if (reporterCiv != null) reporterCiv.altPos = Safe(freight417Pos);

            // Ensure a dedicated Market Lookout guard watches the service passage (without exceeding patrol caps)
            marketLookout = people.Find(p => !p.civilian && p.hp > 0 && Distance(p.root.position, market.lookoutPos) < 22f);
            if (marketLookout == null && patrol)
            {
                var gTpl = FilmLink.Find("GuardModel");
                if (gTpl)
                {
                    Vector3 gAt = Standing(market.lookoutPos, out var gg) ? gg : Safe(market.lookoutPos);
                    var gt = Instantiate(gTpl, gAt, Quaternion.LookRotation(market.lookoutFace.sqrMagnitude > .01f ? market.lookoutFace : left), transform);
                    gt.gameObject.SetActive(true);
                    if (!gt.GetComponentInChildren<Collider>())
                    {
                        var hc = gt.gameObject.AddComponent<CapsuleCollider>();
                        hc.center = up * .9f; hc.height = 1.8f; hc.radius = .32f;
                    }
                    var ga = gt.GetComponentInChildren<Animator>();
                    marketLookout = new Person
                    {
                        entityId = nextOfficerId++,
                        root = gt, anim = ga && ga.runtimeAnimatorController ? ga : null,
                        civilian = false, path = patrol, index = 0,
                        goal = gAt, homePos = gAt, homeFace = market.lookoutFace,
                        isMarketLookout = true, shoot = clock + 1.2f
                    };
                    people.Add(marketLookout);
                }
            }
            else if (marketLookout != null)
            {
                marketLookout.isMarketLookout = true;
                marketLookout.homePos = market.lookoutPos;
                marketLookout.homeFace = market.lookoutFace;
            }
        }

        void UpdateMarketEvents()
        {
            if (witnessCooldown > 0) witnessCooldown = Mathf.Max(0, witnessCooldown - dt);

            // Smooth physical rotation of GateLeaf by exact +90 deg local Y once opened!
            if (marketGateOpened && market.gateLeaf && gateOpenProgress < 1f)
            {
                gateOpenProgress = Mathf.MoveTowards(gateOpenProgress, 1f, dt * 1.8f);
                float eased = Mathf.SmoothStep(0, 1, gateOpenProgress);
                market.gateLeaf.localRotation = market.gateClosedRot * Quaternion.Euler(0, 90f * eased, 0);
            }

            // Start the First Market Delivery sequence when player nears the market or after brief morning lead-in
            float distToMarket = Distance(player.position, market.unloadStart);
            if (deliveryStage == DeliveryStage.Waiting && (distToMarket < 78f || clock > 14f))
            {
                BeginMarketDelivery();
            }

            TickDeliverySequence();
            TickBreadQueue();
            UpdateTelemetry();
        }

        void BeginMarketDelivery()
        {
            deliveryStage = DeliveryStage.TruckArriving;
            deliveryTimer = 0;

            // Claim a free PickupModel or create 1 delivery pickup cleanly on road approach
            if (deliveryTruck == null)
            {
                Vector3 approachDir = market.unloadStartFace.sqrMagnitude > .01f ? market.unloadStartFace : forward;
                Vector3 startSpawn = market.unloadStart - approachDir * 14f;
                Quaternion startRot = Quaternion.LookRotation(approachDir);
                if (RoadSpace(startSpawn, startRot, 2.8f, out var at))
                    deliveryTruck = CreateCar(1, at, startRot);
                else if (RoadSpace(market.unloadStart, startRot, 2.8f, out var at2))
                    deliveryTruck = CreateCar(1, at2, startRot);
                if (deliveryTruck != null)
                {
                    deliveryTruck.isDeliveryTruck = true;
                    deliveryTruck.lights = true;
                    deliveryTruck.engine = Emitter(deliveryTruck.root);
                    deliveryTruck.engine.clip = samples[Cue.Engine];
                    deliveryTruck.engine.loop = true;
                    deliveryTruck.filter = deliveryTruck.engine.GetComponent<AudioLowPassFilter>();
                }
            }
        }

        void TickDeliverySequence()
        {
            deliveryTimer += dt;
            if (deliveryStage == DeliveryStage.Waiting) return;

            Vector3 bayPos = market.unloadStart;
            Vector3 bayFace = market.unloadStartFace.sqrMagnitude > .01f ? market.unloadStartFace : forward;

            switch (deliveryStage)
            {
                case DeliveryStage.TruckArriving:
                    if (deliveryTruck != null && deliveryTruck != current)
                    {
                        Vector3 toBay = Flat(bayPos - deliveryTruck.root.position);
                        if (toBay.magnitude > 1.25f && deliveryTimer < 16f)
                        {
                            float ang = SignedAngle(deliveryTruck.root.forward, toBay, up);
                            deliveryTruck.speed = Mathf.MoveTowards(deliveryTruck.speed, Mathf.Clamp(toBay.magnitude * .75f, 1.4f, 4.2f), dt * 3f);
                            SetBrakes(deliveryTruck, false);
                            Advance(deliveryTruck, Mathf.Clamp(ang, -55 * dt, 55 * dt));
                            StreetMotor(deliveryTruck);
                        }
                        else
                        {
                            deliveryTruck.speed = 0;
                            SetBrakes(deliveryTruck, true);
                            deliveryStage = DeliveryStage.Unloading;
                            deliveryTimer = 0;
                            if (Distance(player.position, bayPos) < 42f)
                                Sound(Cue.Gear, bayPos, .32f, "Delivery pickup parked at bay");
                        }
                    }
                    else
                    {
                        deliveryStage = DeliveryStage.Unloading;
                        deliveryTimer = 0;
                    }
                    break;

                case DeliveryStage.Unloading:
                    // Porters carry crates from truck bed to delivery trolley (6 seconds)
                    if (porterA != null && porterA.hp > 0 && porterA.handProp) porterA.handProp.gameObject.SetActive(true);
                    if (porterB != null && porterB.hp > 0 && porterB.handProp) porterB.handProp.gameObject.SetActive(true);
                    if (deliveryTimer > 3.2f && impatientHornTimer <= 0 && Distance(player.position, bayPos) < 55f)
                    {
                        impatientHornTimer = 18f;
                        Sound(Cue.Horn, bayPos - bayFace * 8f, .44f, "Minibus driver: Move that truck!");
                    }
                    if (deliveryTimer >= 6.0f)
                    {
                        if (porterA != null && porterA.handProp) porterA.handProp.gameObject.SetActive(false);
                        if (porterB != null && porterB.handProp) porterB.handProp.gameObject.SetActive(false);
                        deliveryStage = DeliveryStage.TrolleyCrossing;
                        deliveryTimer = 0;
                    }
                    break;

                case DeliveryStage.TrolleyCrossing:
                    if (!deliveryTrolley) { deliveryStage = DeliveryStage.PorterWaving; deliveryTimer = 0; break; }
                    Vector3 toEnd = Flat(market.unloadEnd - deliveryTrolley.position);
                    if (toEnd.magnitude < 0.75f || deliveryTimer > 42f)
                    {
                        deliveryStage = DeliveryStage.PorterWaving;
                        deliveryTimer = 0;
                        porterWaveTimer = 3.5f;
                        TelemetryCompletedRoutines++;
                        if (Distance(player.position, market.unloadEnd) < 45f)
                            Sound(Cue.Wood, market.unloadEnd, .28f, "Porter: All clear, move along!");
                        break;
                    }
                    Vector3 dir = toEnd.normalized;
                    // Swept-volume check before advancing trolley — NEVER shoves Ziad or clips cars!
                    bool pathClear = true;
                    Vector3 sweepCenter = deliveryTrolley.position + dir * 1.05f + up * 0.62f;
                    int hits = Physics.OverlapBoxNonAlloc(sweepCenter, new Vector3(.56f, .52f, .72f), obstacles, Quaternion.LookRotation(dir), Mask, Solid);
                    for (int i = 0; i < hits; i++)
                    {
                        var tr = obstacles[i].transform;
                        if (tr.IsChildOf(deliveryTrolley)) continue;
                        if (porterA != null && tr.IsChildOf(porterA.root)) continue;
                        if (porterB != null && tr.IsChildOf(porterB.root)) continue;
                        pathClear = false;
                        break;
                    }
                    if (Distance(Flat(player.position), Flat(deliveryTrolley.position + dir * 1.0f)) < 1.35f)
                        pathClear = false;

                    if (pathClear)
                    {
                        float moveStep = Mathf.Min(1.22f * dt, toEnd.magnitude);
                        Vector3 nextPos = deliveryTrolley.position + dir * moveStep;
                        if (Floor(nextPos, out var g)) nextPos.y = g.y;
                        deliveryTrolley.SetPositionAndRotation(nextPos, Quaternion.RotateTowards(deliveryTrolley.rotation, Quaternion.LookRotation(dir), dt * 110f));
                        // Keep Porter A pushing cleanly behind the trolley pushbar
                        if (porterA != null && porterA.hp > 0 && porterA.task != Task.Flee)
                        {
                            porterA.goal = deliveryTrolley.position - deliveryTrolley.forward * 1.05f;
                            porterA.task = Task.Walk;
                        }
                        if (porterB != null && porterB.hp > 0 && porterB.task != Task.Flee)
                        {
                            porterB.goal = deliveryTrolley.position + deliveryTrolley.right * 1.15f - deliveryTrolley.forward * .3f;
                            porterB.task = Task.Walk;
                        }
                    }
                    break;

                case DeliveryStage.PorterWaving:
                    porterWaveTimer -= dt;
                    if (porterWaveTimer <= 0)
                    {
                        deliveryStage = DeliveryStage.LaneClearing;
                        deliveryTimer = 0;
                    }
                    break;

                case DeliveryStage.LaneClearing:
                    // Pickup pulls forward out of the bay so the lane clears naturally!
                    if (deliveryTruck != null && deliveryTruck != current)
                    {
                        Vector3 exitGoal = bayPos + bayFace * 24f;
                        Vector3 toExit = Flat(exitGoal - deliveryTruck.root.position);
                        if (toExit.magnitude > 2.2f && deliveryTimer < 14f)
                        {
                            float ang = SignedAngle(deliveryTruck.root.forward, toExit, up);
                            deliveryTruck.speed = Mathf.MoveTowards(deliveryTruck.speed, 4.5f, dt * 2.6f);
                            SetBrakes(deliveryTruck, false);
                            Advance(deliveryTruck, Mathf.Clamp(ang, -50 * dt, 50 * dt));
                            StreetMotor(deliveryTruck);
                        }
                        else
                        {
                            deliveryTruck.speed = 0;
                            SetBrakes(deliveryTruck, true);
                            deliveryStage = DeliveryStage.Done;
                            deliveryTimer = 0;
                        }
                    }
                    else
                    {
                        deliveryStage = DeliveryStage.Done;
                        deliveryTimer = 0;
                    }
                    break;

                case DeliveryStage.Done:
                    // Reset trolley back for a fresh second delivery cycle after ~75 seconds on long runs
                    if (deliveryTimer > 75f && deliveryTrolley && Distance(player.position, market.unloadStart) > 22f)
                    {
                        deliveryTrolley.position = Floor(market.unloadStart + right * 1.4f, out var fl) ? fl : market.unloadStart + right * 1.4f;
                        deliveryStage = DeliveryStage.Unloading;
                        deliveryTimer = 0;
                    }
                    break;
            }
            if (impatientHornTimer > 0) impatientHornTimer -= dt;
        }

        void TickBreadQueue()
        {
            if (breadQueuePeople.Count == 0) return;
            breadServeTimer += dt;
            if (breadServeTimer < 9.5f) return;
            breadServeTimer = 0;

            // Front customer receives warm bread tray, steps aside, and cycles to back of queue
            Person front = breadQueuePeople.Find(p => p.hp > 0 && p.queueSlot == 0 && p.task != Task.Flee);
            if (front != null)
            {
                if (front.handProp) front.handProp.gameObject.SetActive(true);
                TelemetryCompletedRoutines++;
                foreach (var q in breadQueuePeople)
                {
                    if (q.hp <= 0) continue;
                    q.queueSlot = (q.queueSlot + breadQueuePeople.Count - 1) % breadQueuePeople.Count;
                    if (q.queueSlot == breadQueuePeople.Count - 1 && q.handProp && q != front)
                        q.handProp.gameObject.SetActive(false);
                }
            }
        }

        bool RunMarketRoutine(Person a, float elapsed)
        {
            if (a.routine == RoutineKind.Generic) return false;
            if (a.task == Task.Startle || a.task == Task.Flee || a.task == Task.Shelter) return false;

            var t = a.root;
            Vector3 desiredGoal = a.homePos;
            Vector3 desiredFace = a.homeFace;
            float movePace = a.pace;
            bool still = false;

            switch (a.routine)
            {
                case RoutineKind.PorterA:
                case RoutineKind.PorterB:
                    if (deliveryStage == DeliveryStage.TrolleyCrossing && deliveryTrolley)
                    {
                        desiredGoal = a.routine == RoutineKind.PorterA
                            ? deliveryTrolley.position - deliveryTrolley.forward * 1.05f
                            : deliveryTrolley.position + deliveryTrolley.right * 1.15f - deliveryTrolley.forward * 0.25f;
                        desiredFace = deliveryTrolley.forward;
                        movePace = 1.48f;
                    }
                    else if (deliveryStage == DeliveryStage.Unloading)
                    {
                        Vector3 truckSide = deliveryTruck != null ? deliveryTruck.root.position + deliveryTruck.root.right * 1.45f : market.unloadStart;
                        desiredGoal = ((int)(clock * 0.45f) % 2 == 0) ? truckSide : (deliveryTrolley ? deliveryTrolley.position : market.unloadStart);
                        desiredFace = Flat(desiredGoal - t.position);
                    }
                    else
                    {
                        desiredGoal = a.routine == RoutineKind.PorterA ? market.unloadEnd + back * 1.4f : market.unloadStart + right * 1.8f;
                        desiredFace = Flat(market.unloadStart - t.position);
                    }
                    break;

                case RoutineKind.BreadQueue:
                    Vector3 slotAt = market.breadQueue - market.breadFace * (a.queueSlot * 1.35f);
                    desiredGoal = slotAt;
                    desiredFace = market.breadFace; // Always faces bakery counter, never a blank wall!
                    break;

                case RoutineKind.VendorCrate:
                    if (a.until < clock)
                    {
                        a.routinePhase = 1 - a.routinePhase;
                        a.until = clock + 11f;
                        if (a.routinePhase == 0) TelemetryCompletedRoutines++;
                    }
                    desiredGoal = a.routinePhase == 0 ? a.homePos : a.altPos;
                    desiredFace = a.routinePhase == 0 ? right : left;
                    break;

                case RoutineKind.Mechanic:
                    desiredGoal = a.homePos;
                    desiredFace = a.homeFace;
                    if (Distance(t.position, desiredGoal) < .5f)
                    {
                        still = true;
                        if (clock > a.until)
                        {
                            a.until = clock + 6.5f;
                            TelemetryCompletedRoutines++;
                            if (Distance(player.position, t.position) < 18f)
                                Sound(Cue.Steel, t.position + up * .9f, .10f);
                        }
                    }
                    break;

                case RoutineKind.Commuter:
                    if (a.until < clock)
                    {
                        a.routinePhase = 1 - a.routinePhase;
                        a.until = clock + (a.routinePhase == 1 ? 14f : 8f);
                        if (a.routinePhase == 0) TelemetryCompletedRoutines++;
                    }
                    desiredGoal = a.routinePhase == 0 ? a.homePos : a.altPos;
                    desiredFace = forward;
                    break;

                case RoutineKind.ElderWatch:
                    if (a.until < clock)
                    {
                        a.routinePhase = 1 - a.routinePhase;
                        a.until = clock + 16f;
                        if (a.routinePhase == 0) TelemetryCompletedRoutines++;
                    }
                    desiredGoal = a.routinePhase == 0 ? a.homePos : a.altPos;
                    desiredFace = left;
                    break;

                case RoutineKind.MarketWitness:
                    desiredGoal = a.homePos;
                    desiredFace = Distance(player.position, t.position) < 9f ? Flat(player.position - t.position) : a.homeFace;
                    break;

                case RoutineKind.KioskWoman:
                    desiredGoal = a.homePos;
                    desiredFace = Distance(player.position, t.position) < 7f ? Flat(player.position - t.position) : a.homeFace;
                    if (clock > a.until) { a.until = clock + 8f; TelemetryCompletedRoutines++; }
                    break;

                case RoutineKind.Reporter:
                    if (a.until < clock)
                    {
                        a.routinePhase = 1 - a.routinePhase;
                        a.until = clock + 13f;
                        if (a.routinePhase == 0) TelemetryCompletedRoutines++;
                    }
                    desiredGoal = a.routinePhase == 0 ? a.homePos : a.altPos;
                    desiredFace = Flat(market.unloadStart - t.position);
                    break;
            }

            float gap = Flat(desiredGoal - t.position).magnitude;
            if (gap < .45f) still = true;
            float spd = 0;
            if (still)
            {
                if (desiredFace.sqrMagnitude > .01f)
                    t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(desiredFace.normalized), elapsed * 220f);
            }
            else
            {
                spd = Travel(t, desiredGoal, movePace, elapsed) / Mathf.Max(elapsed, .001f);
            }
            if (a.anim) { a.anim.SetFloat("Speed", spd); a.anim.SetBool("Alert", clock < a.focus); }
            return true;
        }

        // Interaction hooks called from Interact() when on foot and not in handset mode
        bool TryMarketInteract(Vector3 p, bool press)
        {
            // 1. Discoverable Workshop Key pickup
            if (!hasWorkshopKey && workshopKeyProp && workshopKeyProp.gameObject.activeSelf && Distance(p, workshopKeyProp.position) < 2.2f)
            {
                prompt = "E   Take Workshop Key";
                if (press)
                {
                    hasWorkshopKey = true;
                    workshopKeyProp.gameObject.SetActive(false);
                    Sound(Cue.Bolt, workshopKeyProp.position, .35f, "Workshop key taken");
                    Note("Workshop key — opens market service gate quietly");
                }
                return true;
            }

            // 2. Service Gate interaction (quiet unlock with Workshop Key OR informative locked prompt!)
            if (!marketGateOpened && market.gateLeaf && Distance(p, market.gateUsePos) < 2.7f)
            {
                if (hasWorkshopKey)
                {
                    prompt = "E   Unlock service gate (Workshop Key)";
                    if (press)
                    {
                        OpenMarketServiceGate(noisy: false, at: market.gateUsePos);
                    }
                }
                else
                {
                    prompt = "Locked gate — find Workshop Key or pry with Crowbar [Q]";
                    if (press)
                    {
                        Sound(Cue.Gear, market.gateUsePos, .20f, "Locked — needs Workshop Key or Crowbar");
                        Note("Find Workshop Key near Market Office, or pry with Crowbar");
                    }
                }
                return true;
            }

            // 3. Unwelcome Witness conversation (two distinct responses + finite cooldown + MarketMet once!)
            if (marketWitness != null && marketWitness.hp > 0 && marketWitness.task != Task.Flee && Distance(p, marketWitness.root.position) < 3.4f)
            {
                if (witnessCooldown > 0)
                {
                    prompt = "Witness is watching the lane...";
                    return true;
                }
                prompt = witnessTalkCount == 0 ? "E   Ask witness about the convoy" : "E   Speak to witness";
                if (press)
                {
                    witnessCooldown = 6.0f;
                    bool armed = !equipped && !carrying && (alarm || aim > .2f);
                    string line;
                    if (witnessTalkCount == 0)
                    {
                        line = armed
                            ? "Witness: Easy! The customs van went past the mill — east gate is locked."
                            : "Witness: Customs van passed ten minutes ago. Foreman left the service gate key by his office.";
                    }
                    else
                    {
                        line = "Witness: Keep quiet and slip through the market passage. Don't bring police here.";
                    }
                    witnessTalkCount++;
                    caption = line;
                    captionUntil = clock + 4.8f;
                    Sound(Cue.Breath, marketWitness.root.position + up * 1.5f, .24f);
                    if (!marketMetSent)
                    {
                        marketMetSent = true;
                        FilmLink.Send("MarketMet", marketWitness.root.position);
                    }
                }
                return true;
            }

            return false;
        }

        void OpenMarketServiceGate(bool noisy, Vector3 at)
        {
            if (marketGateOpened) return;
            marketGateOpened = true;
            if (market.gateCollider) market.gateCollider.enabled = false;
            Sound(noisy ? Cue.Steel : Cue.Bolt, at, noisy ? .68f : .30f, noisy ? "Service gate pried open!" : "Service gate unlocked");
            if (noisy)
            {
                FilmLink.Send("Noise", at);
                Disturb(at, 26f, shot: false, horn: false);
            }
            if (!marketGateOpenSent)
            {
                marketGateOpenSent = true;
                FilmLink.Send("MarketGateOpen", at);
            }
        }

        void NotifyRadioDiversion(Vector3 radioPos)
        {
            bool distracted = false;
            foreach (var a in people)
            {
                if (a.hp <= 0) continue;
                float d = Distance(a.root.position, radioPos);
                if (d > 28f) continue;
                if (!a.civilian)
                {
                    if (a.isMarketLookout || Distance(a.root.position, market.gateUsePos) < 35f || Distance(a.root.position, market.unloadStart) < 35f)
                    {
                        InvestigateGuard(a, radioPos, "Guard checking radio", 0.55f);
                        distracted = true;
                    }
                    else
                    {
                        InvestigateGuard(a, radioPos, "Guard heard radio", 0.45f);
                    }
                }
                else if (d < 16f)
                {
                    a.last = radioPos;
                    a.focus = clock + 3.5f;
                    if (a == marketWitness) distracted = true;
                }
            }
            if (distracted && !marketDistractedSent)
            {
                marketDistractedSent = true;
                FilmLink.Send("MarketDistracted", radioPos);
                Note("Lookout drawn away by radio");
            }
        }

        void UpdateTelemetry()
        {
            int active = 0, queued = 0, blocked = 0;
            foreach (var a in people)
            {
                if (a.hp <= 0 || !a.root || !a.root.gameObject.activeInHierarchy) continue;
                active++;
                if (a.routine != RoutineKind.Generic) queued++;
                if (a.stall > 2.2f) blocked++;
            }
            TelemetryActivePeople = active;
            TelemetryQueuedJobs = queued;
            TelemetryBlockedActors = blocked;
        }
    }
}
