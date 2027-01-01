using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay.Impound
{
    public sealed partial class ImpoundYardController
    {
        sealed class BuiltCandidate
        {
            public ImpoundCandidateCar Data;
            public Transform Root, Steering, DoorFL, GloveboxPivot, VisorPivot, SeatRailObj, BootPivot, DeckCassette;
            public Transform[] Wheels = new Transform[4];
            public Vector3 SeatClosedLocal, CassetteClosedLocal;
            public readonly float[] OpenFrac = new float[5];
            public readonly Vector3[] SpotWorld = new Vector3[5];
            public bool Driven;
            public float Speed, Steer;
        }

        Transform yardRoot, mainGateLeaf, rearGatePivot, officeFan, towBeacon;
        Collider mainGateCol, rearGateCol;
        Transform intakeLedgerObj, towPhotoObj, mechanicNoteObj, wrenchObj, pitCarRoot, gateSwitchObj;
        Light sunLight, officeLight, pitLight, boothLight, alleyLight;
        readonly List<BuiltCandidate> builtCandidates = new();
        readonly List<Material> ownedMaterials = new();
        readonly List<Texture2D> ownedTextures = new();
        readonly Dictionary<string, Material> matCache = new();
        readonly List<Transform> yardCars = new();

        public Vector3 MainGatePos => yardRoot ? yardRoot.TransformPoint(-2.0f, 0, -17.4f) : new Vector3(-2.0f, 0, -17.4f);
        public Vector3 RearGatePos => yardRoot ? yardRoot.TransformPoint(-12.0f, 0, 17.4f) : new Vector3(-12.0f, 0, 17.4f);
        public Vector3 LedgerPos => intakeLedgerObj ? intakeLedgerObj.position : yardRoot.TransformPoint(10.8f, 0.9f, -10.5f);
        public Vector3 TowPhotoPos => towPhotoObj ? towPhotoObj.position : yardRoot.TransformPoint(11.5f, 1.55f, -7.35f);
        public Vector3 MechanicNotePos => mechanicNoteObj ? mechanicNoteObj.position : yardRoot.TransformPoint(-16.1f, 0.95f, 6.5f);
        public Vector3 WrenchPos => wrenchObj ? wrenchObj.position : yardRoot.TransformPoint(-9.2f, 0.95f, 2.0f);
        public Vector3 PitCarPos => pitCarRoot ? pitCarRoot.position : yardRoot.TransformPoint(-12.5f, 0.4f, 4.5f);
        public Vector3 GateSwitchPos => gateSwitchObj ? gateSwitchObj.position : yardRoot.TransformPoint(8.2f, 1.35f, -8.5f);
        public Vector3 TeaCornerPos => yardRoot ? yardRoot.TransformPoint(12.5f, 0, -2.5f) : new Vector3(12.5f, 0, -2.5f);
        public Vector3 WatchBoothTopPos => yardRoot ? yardRoot.TransformPoint(13.0f, 2.65f, 10.5f) : new Vector3(13.0f, 2.65f, 10.5f);

        Material Mat(string key, Color color, float metallic = .05f, float smoothness = .22f, bool damp = false, bool vinyl = false, bool oily = false, bool transparent = false, Texture2D customTex = null)
        {
            if (customTex == null && matCache.TryGetValue(key, out var cached)) return cached;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            if (customTex != null)
            {
                m.SetTexture("_BaseMap", customTex);
                m.color = Color.white;
            }
            else
            {
                var tex = ImpoundTextures.MakeWeatheredSurface(color, Mathf.Abs(key.GetHashCode()) + 17, damp, vinyl, oily);
                ownedTextures.Add(tex);
                m.SetTexture("_BaseMap", tex);
                m.color = Color.white;
            }
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
                m.color = color;
            }
            ownedMaterials.Add(m);
            if (customTex == null) matCache[key] = m;
            return m;
        }

        Transform Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider = true, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = size;
            var col = go.GetComponent<Collider>();
            if (!collider && col) { col.enabled = false; Destroy(col); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        Transform Cyl(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = size;
            var col = go.GetComponent<Collider>();
            if (!collider && col) { col.enabled = false; Destroy(col); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        void ClearYardGeometry()
        {
            if (yardRoot) DestroyImmediate(yardRoot.gameObject);
            yardRoot = null;
            builtCandidates.Clear();
            yardCars.Clear();
            matCache.Clear();
            foreach (var m in ownedMaterials) if (m) DestroyImmediate(m);
            foreach (var t in ownedTextures) if (t) DestroyImmediate(t);
            ownedMaterials.Clear();
            ownedTextures.Clear();
        }

        void BuildImpoundYard()
        {
            ClearYardGeometry();
            yardRoot = new GameObject("ImpoundYardWorld").transform;
            yardRoot.SetParent(transform, false);

            // Palette directly grounded in Briefs/Phase4/00-Art.md (warm limestone, dusty ochre, petrol blue, oxidized red, tobacco)
            var mAsphalt = Mat("Asphalt", new(.22f, .22f, .23f), .02f, .08f, oily: true);
            var mConcrete = Mat("Concrete", new(.56f, .53f, .48f), .02f, .16f, damp: true);
            var mPlaster = Mat("LimestonePlaster", new(.76f, .69f, .57f), .02f, .14f, damp: true);
            var mBrick = Mat("FiredBrick", new(.52f, .26f, .19f), .02f, .16f, damp: true);
            var mSteelDark = Mat("SteelDark", new(.16f, .18f, .20f), .55f, .38f);
            var mRustSteel = Mat("RustSteel", new(.42f, .21f, .14f), .45f, .28f);
            var mPetrol = Mat("PetrolBlue", new(.18f, .35f, .42f), .25f, .32f);
            var mOchre = Mat("DustyOchre", new(.74f, .52f, .19f), .18f, .28f);
            var mTobacco = Mat("TobaccoWood", new(.39f, .26f, .16f), .04f, .22f);
            var mHazardY = Mat("HazardYellow", new(.84f, .66f, .16f), .05f, .24f);
            var mOilPit = Mat("OilPit", new(.08f, .09f, .09f), .25f, .68f, oily: true);
            var mDustGlass = Mat("DustyGlass", new(.66f, .72f, .74f, .48f), .12f, .64f, transparent: true);
            var mVinyl = Mat("CrackedVinyl", new(.18f, .16f, .15f), .04f, .22f, vinyl: true);

            // 1. Yard Floor, Aprons & Surrounding Street / Alley Pads (so exits lead somewhere real!)
            Box(yardRoot, "YardAsphalt", new(0, -.15f, 0), new(46f, .30f, 38f), mAsphalt, true);
            Box(yardRoot, "SouthExitStreet", new(-2f, -.16f, -24f), new(36f, .30f, 12f), mAsphalt, true);
            Box(yardRoot, "NorthServiceAlley", new(-12f, -.16f, 22f), new(12f, .30f, 10f), mConcrete, true);
            // Yellow/black Cairo street curb along south entrance
            for (int i = -14; i <= 14; i++)
                Box(yardRoot, "Curb_" + i, new(i * 1.4f, .09f, -18.3f), new(1.36f, .18f, .35f), i % 2 == 0 ? mHazardY : mSteelDark, false);

            // 2. Thick Layered Perimeter Walls with Irregular Stepped Parapets, Concrete Buttresses & Coiled Wire Top
            // South wall split around Main Rolling Gate (x in [-4.8, +0.8] open)
            BuildLayeredWall(yardRoot, "WallSouthW", new(-13.4f, 0, -17.5f), 17.2f, 0f, mPlaster, mBrick, mSteelDark);
            BuildLayeredWall(yardRoot, "WallSouthE", new(11.4f, 0, -17.5f), 21.2f, 0f, mPlaster, mBrick, mSteelDark);
            // North wall split around Rear Service Alley Gate (x in [-13.4, -10.6] open)
            BuildLayeredWall(yardRoot, "WallNorthW", new(-17.7f, 0, 17.5f), 8.6f, 0f, mPlaster, mBrick, mSteelDark);
            BuildLayeredWall(yardRoot, "WallNorthE", new(5.7f, 0, 17.5f), 32.6f, 0f, mPlaster, mBrick, mSteelDark);
            // West & East walls
            BuildLayeredWall(yardRoot, "WallWest", new(-22f, 0, 0), 35.6f, 90f, mPlaster, mBrick, mSteelDark);
            BuildLayeredWall(yardRoot, "WallEast", new(22f, 0, 0), 35.6f, 90f, mPlaster, mBrick, mSteelDark);

            // Distant El Marsa 2006 apartment skyline with window grids, parapets, rooftop water tanks & dishes!
            var skyTexA = ImpoundTextures.MakeApartmentFacade(new(.62f, .55f, .46f), 401, currentLighting == ImpoundLightingMode.LateAfternoon);
            var skyTexB = ImpoundTextures.MakeApartmentFacade(new(.54f, .50f, .45f), 402, currentLighting == ImpoundLightingMode.LateAfternoon);
            ownedTextures.Add(skyTexA); ownedTextures.Add(skyTexB);
            var mSkyA = Mat("SkyFacadeA", Color.white, .02f, .10f, customTex: skyTexA);
            var mSkyB = Mat("SkyFacadeB", Color.white, .02f, .10f, customTex: skyTexB);
            Vector4[] skyline =
            {
                new(-34, 15, 36, 13), new(-14, 19, 40, 12), new(6, 14, 38, 14), new(24, 17, 36, 12),
                new(38, 16, 16, 11), new(38, 13, -12, 13), new(-38, 16, -6, 12), new(-36, 14, 16, 11)
            };
            for (int i = 0; i < skyline.Length; i++)
            {
                var s = skyline[i];
                var b = Box(yardRoot, "SkylineApt_" + i, new(s.x, s.y * .5f, s.z), new(s.w, s.y, 10f), i % 2 == 0 ? mSkyA : mSkyB, false);
                // Rooftop concrete parapet & water tank silhouette
                Box(yardRoot, "SkyParapet_" + i, new(s.x, s.y + .35f, s.z), new(s.w + .3f, .70f, 10.3f), mPlaster, false);
                Cyl(yardRoot, "SkyTank_" + i, new(s.x + (i % 2 == 0 ? 2.2f : -2.2f), s.y + 1.45f, s.z), new(1.4f, .95f, 1.4f), mSteelDark);
            }

            // 3. Two Working Exits
            // 3A. Main Rolling Gate (South, x=-2.0, z=-17.5)
            Box(yardRoot, "MainGatePillarL", new(-5.0f, 1.85f, -17.5f), new(.65f, 3.7f, .75f), mConcrete, true);
            Box(yardRoot, "MainGatePillarR", new(1.0f, 1.85f, -17.5f), new(.65f, 3.7f, .75f), mConcrete, true);
            Box(yardRoot, "MainGateArch", new(-2.0f, 3.85f, -17.5f), new(6.8f, .72f, .52f), mPetrol, false);
            var signTex = ImpoundTextures.MakeChalkPlate("417", false, new(.90f, .87f, .79f), new(.12f, .18f, .24f));
            ownedTextures.Add(signTex);
            Box(yardRoot, "MainGateSignBoard", new(-2.0f, 3.85f, -17.18f), new(3.4f, .56f, .06f), Mat("MainSign", Color.white, customTex: signTex), false);
            mainGateLeaf = Box(yardRoot, "MainRollingGate", new(-2.0f, 1.35f, -17.5f), new(5.35f, 2.7f, .18f), mRustSteel, true);
            mainGateCol = mainGateLeaf.GetComponent<Collider>();
            for (int b = -2; b <= 2; b++)
                Box(mainGateLeaf, "GateRib_" + b, new(b * .18f, 0, .55f), new(.04f, .96f, .25f), mSteelDark, false);

            // 3B. Rear Service Alley Gate (North-West, x=-12.0, z=+17.5)
            Box(yardRoot, "RearGateFrameL", new(-13.45f, 1.3f, 17.5f), new(.28f, 2.6f, .55f), mConcrete, true);
            Box(yardRoot, "RearGateFrameR", new(-10.55f, 1.3f, 17.5f), new(.28f, 2.6f, .55f), mConcrete, true);
            rearGatePivot = new GameObject("RearGatePivot").transform;
            rearGatePivot.SetParent(yardRoot, false);
            rearGatePivot.localPosition = new(-13.3f, 0, 17.5f);
            var rearLeaf = Box(rearGatePivot, "RearServiceDoor", new(1.3f, 1.25f, 0), new(2.55f, 2.5f, .14f), mPetrol, true);
            rearGateCol = rearLeaf.GetComponent<Collider>();
            Box(rearGatePivot, "RearPadlock", new(2.35f, 1.15f, -.12f), new(.16f, .22f, .10f), mHazardY, false);

            // 4. Impound Office with Barred Windows (South-East, x=+11.5, z=-10.5)
            BuildOffice(yardRoot, mPlaster, mConcrete, mSteelDark, mTobacco, mPetrol, mDustGlass, mHazardY);

            // 5. Tea Corner (East-Center, x=+12.5, z=-2.5)
            BuildTeaCorner(yardRoot, mSteelDark, mTobacco, mRustSteel, mOchre, mDustGlass);

            // 6. Elevated Watch Booth (North-East, x=+13.0, z=+10.5)
            BuildWatchBooth(yardRoot, mSteelDark, mTobacco, mPlaster, mDustGlass, mPetrol);

            // 7. Greasy Inspection Pit & Mechanic Service Bay (West-North, x=-12.5, z=+4.5)
            BuildInspectionPit(yardRoot, mConcrete, mOilPit, mHazardY, mSteelDark, mRustSteel, mOchre, mTobacco);

            // 8. Working Municipal Tow Truck (West-South, x=-11.5, z=-8.5)
            BuildTowTruck(yardRoot, mOchre, mPetrol, mSteelDark, mVinyl, mDustGlass, mHazardY);

            // 9. Cramped Rows of 9 Individually Dressed Cars (3 Candidate Taxis + 6 Background Impounded Cars)
            BuildYardVehicleRows(mSteelDark, mVinyl, mDustGlass, mHazardY);

            // 10. Yard Lighting (Neutral Daylight OR Late-Afternoon December 2006)
            BuildLighting();
            ApplyLighting(currentLighting);
        }

        void BuildLayeredWall(Transform parent, string name, Vector3 center, float length, float yawDeg, Material plaster, Material brick, Material steel)
        {
            var w = new GameObject(name).transform;
            w.SetParent(parent, false);
            w.localPosition = center;
            w.localEulerAngles = new(0, yawDeg, 0);
            // Main thick plaster wall
            Box(w, "Core", new(0, 1.55f, 0), new(length, 3.1f, .46f), plaster, true);
            // Damp lower brick plinth
            Box(w, "Plinth", new(0, .35f, 0), new(length + .04f, .70f, .54f), brick, false);
            // Irregular stepped parapet coping & concrete buttresses every ~4.5m
            int bays = Mathf.Max(2, Mathf.RoundToInt(length / 4.6f));
            for (int i = 0; i <= bays; i++)
            {
                float x = -length * .5f + i * (length / bays);
                Box(w, "Buttress_" + i, new(x, 1.65f, 0), new(.44f, 3.3f, .64f), plaster, false);
                if (i < bays && i % 2 == 0)
                    Box(w, "Parapet_" + i, new(x + length / (bays * 2f), 3.24f, 0), new(length / bays - .5f, .30f, .50f), brick, false);
                // Top fence wire stanchion
                Cyl(w, "Post_" + i, new(x, 3.52f, 0), new(.05f, .38f, .05f), steel, new(0, 0, 12f));
            }
            Box(w, "WireBar", new(0, 3.74f, 0), new(length, .04f, .04f), steel, false);
        }

        void BuildOffice(Transform parent, Material plaster, Material concrete, Material steel, Material wood, Material petrol, Material glass, Material amber)
        {
            var off = new GameObject("ImpoundOffice").transform;
            off.SetParent(parent, false);
            off.localPosition = new(11.5f, 0, -10.5f);

            // Floor slab & overhanging concrete roof slab with parapet
            Box(off, "Floor", new(0, .06f, 0), new(7.8f, .12f, 7.0f), concrete, true);
            Box(off, "Roof", new(0, 3.18f, 0), new(8.4f, .24f, 7.6f), concrete, true);
            Box(off, "RoofEdge", new(0, 3.38f, 0), new(8.4f, .22f, .26f), petrol, false);

            // Back (East), South, North walls
            Box(off, "WallE", new(3.75f, 1.6f, 0), new(.30f, 3.1f, 7.0f), plaster, true);
            Box(off, "WallS", new(0, 1.6f, -3.35f), new(7.8f, 3.1f, .30f), plaster, true);
            Box(off, "WallN", new(0, 1.6f, 3.35f), new(7.8f, 3.1f, .30f), plaster, true);

            // West facade: Door opening (z in [-0.6, +1.0]) + Recessed Barred Teller Window (z in [-2.6, -1.0])
            Box(off, "WallW_North", new(-3.75f, 1.6f, 2.2f), new(.30f, 3.1f, 2.4f), plaster, true);
            Box(off, "WallW_Mid", new(-3.75f, 1.6f, -.8f), new(.30f, 3.1f, .45f), plaster, true);
            Box(off, "WallW_DoorHeader", new(-3.75f, 2.65f, .2f), new(.30f, .95f, 1.65f), plaster, true);
            Box(off, "WallW_WinSill", new(-3.75f, .58f, -1.9f), new(.36f, 1.16f, 2.0f), plaster, true);
            Box(off, "WallW_WinHeader", new(-3.75f, 2.68f, -1.9f), new(.36f, .92f, 2.0f), plaster, true);
            Box(off, "TellerLedge", new(-3.82f, 1.14f, -1.9f), new(.52f, .08f, 1.85f), wood, false);
            Box(off, "WindowPane", new(-3.72f, 1.72f, -1.9f), new(.04f, 1.05f, 1.65f), glass, false);
            // Steel security bars across teller window
            for (int b = 0; b < 7; b++)
                Cyl(off, "Bar_" + b, new(-3.86f, 1.70f, -2.62f + b * .24f), new(.035f, .55f, .035f), steel);

            // Clerk's wooden desk, filing cabinet, Intake Ledger, Tow Photograph, Gate Switch & Wall Fan!
            Box(off, "ClerkDesk", new(-.65f, .44f, -.1f), new(1.45f, .88f, 2.35f), wood, true);
            Box(off, "FilingCabA", new(2.9f, .72f, 2.2f), new(.72f, 1.44f, .62f), petrol, true);
            Box(off, "FilingCabB", new(2.9f, .72f, 1.4f), new(.72f, 1.44f, .62f), petrol, true);

            // Intake Ledger prop with stamped municipal texture!
            var ledgerTex = ImpoundTextures.MakeStampedDocument(activeCase.KnownPlateSuffix, new(.92f, .88f, .78f), false, Color.white, "");
            ownedTextures.Add(ledgerTex);
            intakeLedgerObj = Box(off, "IntakeLedger", new(-.75f, .92f, -.05f), new(.46f, .05f, .62f), Mat("LedgerTex", Color.white, customTex: ledgerTex), false);
            Box(off, "RubberStamp", new(-.45f, .94f, .42f), new(.09f, .11f, .09f), Mat("StampRed", new(.68f, .16f, .14f)), false);

            // Corkboard with Tow Photograph showing Target Car's exact visual marker (rotated 180 deg Y so image & digits face viewer right-side-up!)
            var targetCar = activeCase.Candidates[activeCase.TargetIndex];
            var photoTex = ImpoundTextures.MakeStampedDocument(targetCar.ChalkNumber, new(.95f, .94f, .90f), true, targetCar.VisibleBodyColor, targetCar.VisualMarkerId);
            ownedTextures.Add(photoTex);
            Box(off, "Corkboard", new(0f, 1.62f, 3.16f), new(1.65f, 1.05f, .06f), wood, false);
            towPhotoObj = Box(off, "TowPhotograph", new(0f, 1.60f, 3.11f), new(.64f, .64f, .03f), Mat("PhotoTex", Color.white, customTex: photoTex), false, new(0, 180f, 0));

            // Main Gate electric release switch box inside office door
            gateSwitchObj = Box(off, "GateSwitchBox", new(-3.45f, 1.38f, 1.85f), new(.14f, .28f, .22f), steel, false);
            Box(gateSwitchObj, "SwitchBtn", new(.55f, .12f, 0), new(.22f, .30f, .32f), amber, false);

            // Spinning wall fan & fluorescent tube fixture
            officeFan = new GameObject("WallFan").transform;
            officeFan.SetParent(off, false);
            officeFan.localPosition = new(3.35f, 2.35f, -1.8f);
            Box(officeFan, "BladeA", zero, new(.04f, .58f, .09f), steel, false);
            Box(officeFan, "BladeB", zero, new(.04f, .09f, .58f), steel, false);
            Box(off, "FluorescentBar", new(0, 2.98f, 0), new(.18f, .08f, 1.85f), Mat("TubeWhite", new(.94f, .98f, 1f)), false);
            officeLight = new GameObject("OfficeFluorescent").AddComponent<Light>();
            officeLight.transform.SetParent(off, false);
            officeLight.transform.localPosition = new(0, 2.82f, 0);
            officeLight.type = LightType.Point;
            officeLight.color = new(.84f, .96f, 1.0f);
            officeLight.range = 10f;
            officeLight.intensity = 2.8f;
        }

        void BuildTeaCorner(Transform parent, Material steel, Material wood, Material rust, Material ochre, Material glass)
        {
            var tea = new GameObject("TeaCorner").transform;
            tea.SetParent(parent, false);
            tea.localPosition = new(12.5f, 0, -2.5f);

            // Corrugated tin shade awning on 4 thin steel poles
            Box(tea, "ShadeRoof", new(0, 2.48f, 0), new(3.6f, .08f, 3.2f), rust, false, new(0, 0, 7f));
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Cyl(tea, $"Pole_{x}_{z}", new(x * 1.55f, 1.24f, z * 1.35f), new(.07f, 1.24f, .07f), steel, collider: true);

            // Low metal tea table, brass teapot, 3 glass cups, 3 plastic stools
            Box(tea, "TeaTable", new(0, .54f, 0), new(1.05f, .06f, .78f), steel, true);
            Cyl(tea, "TableLeg", new(0, .27f, 0), new(.10f, .27f, .10f), steel);
            Cyl(tea, "BrassTeapot", new(-.18f, .68f, .05f), new(.18f, .12f, .18f), ochre);
            for (int c = 0; c < 3; c++)
                Cyl(tea, "TeaGlass_" + c, new(.14f + c * .12f, .63f, -.12f + (c % 2) * .18f), new(.06f, .06f, .06f), glass);
            Vector3[] stools = { new(-1.1f, .24f, -.3f), new(1.05f, .24f, .2f), new(-.2f, .24f, 1.05f) };
            for (int s = 0; s < stools.Length; s++)
                Box(tea, "Stool_" + s, stools[s], new(.42f, .48f, .42f), s % 2 == 0 ? ochre : wood, true);
        }

        void BuildWatchBooth(Transform parent, Material steel, Material wood, Material plaster, Material glass, Material petrol)
        {
            var booth = new GameObject("ElevatedWatchBooth").transform;
            booth.SetParent(parent, false);
            booth.localPosition = new(13.0f, 0, 10.5f);

            // 4 braced steel stilts supporting deck at y=2.6m
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(booth, $"Stilt_{x}_{z}", new(x * 1.45f, 1.3f, z * 1.45f), new(.16f, 2.6f, .16f), steel, true);

            Box(booth, "Deck", new(0, 2.58f, 0), new(3.4f, .16f, 3.4f), wood, true);
            // Cabin enclosure with wide front/west observation window overlooking the yard
            Box(booth, "BoothBack", new(1.55f, 3.78f, 0), new(.18f, 2.25f, 3.2f), plaster, true);
            Box(booth, "BoothNorth", new(0, 3.78f, 1.55f), new(3.2f, 2.25f, .18f), plaster, true);
            Box(booth, "BoothWestLow", new(-1.55f, 3.18f, 0), new(.18f, 1.05f, 3.2f), petrol, true);
            Box(booth, "BoothSouthLow", new(0, 3.18f, -1.55f), new(3.2f, 1.05f, .18f), petrol, true);
            Box(booth, "BoothRoof", new(0, 4.96f, 0), new(3.8f, .18f, 3.8f), steel, false);
            Box(booth, "BoothWindowGlass", new(-1.52f, 4.2f, 0), new(.04f, .95f, 2.8f), glass, false);

            // Walkable staircase descending to yard floor
            for (int s = 0; s < 10; s++)
            {
                float frac = s / 9f;
                Box(booth, "Step_" + s, new(-1.85f - (1f - frac) * 1.9f, .14f + frac * 2.42f, -1.9f), new(.55f, .16f, .95f), wood, true);
            }
            boothLight = new GameObject("BoothLamp").AddComponent<Light>();
            boothLight.transform.SetParent(booth, false);
            boothLight.transform.localPosition = new(-.4f, 4.45f, 0);
            boothLight.type = LightType.Point;
            boothLight.color = new(1f, .80f, .46f);
            boothLight.range = 11f;
            boothLight.intensity = 2.6f;
        }

        void BuildInspectionPit(Transform parent, Material concrete, Material oilPit, Material hazardY, Material steel, Material rust, Material ochre, Material wood)
        {
            var bay = new GameObject("InspectionPitBay").transform;
            bay.SetParent(parent, false);
            bay.localPosition = new(-12.5f, 0, 4.5f);

            // Concrete bay apron + dark oily recessed trench visual + yellow/black safety rails
            Box(bay, "ConcreteApron", new(0, .03f, 0), new(8.6f, .06f, 9.2f), concrete, true);
            Box(bay, "GreasePitTrench", new(0, .07f, 0), new(1.55f, .03f, 5.8f), oilPit, false);
            for (int s = -1; s <= 1; s += 2)
                Box(bay, "PitCurb_" + s, new(s * .86f, .11f, 0), new(.14f, .10f, 5.9f), hazardY, false);
            // Steel gantry arch & work light
            Box(bay, "GantryL", new(-3.4f, 1.9f, 0), new(.22f, 3.8f, .22f), steel, true);
            Box(bay, "GantryR", new(3.4f, 1.9f, 0), new(.22f, 3.8f, .22f), steel, true);
            Box(bay, "GantryBeam", new(0, 3.72f, 0), new(7.1f, .24f, .24f), rust, false);

            // Dusty car parked over pit (target of Ragab's 3-step repair job!)
            pitCarRoot = BuildDetailedCar(bay, "PitRepairSedan", new(0, .06f, 0), 0f, new(.46f, .44f, .38f), new(.46f, .44f, .38f), "084", "3104", false, null, null, null);
            // Open hood prop on pit car
            Box(pitCarRoot, "OpenHood", new(0, 1.24f, 1.25f), new(1.58f, .06f, 1.15f), Mat("HoodPaint", new(.46f, .44f, .38f)), false, new(-46f, 0, 0));

            // Red steel mechanic tool cart holding the 14mm Wrench!
            Box(bay, "ToolCart", new(3.3f, .48f, -2.5f), new(.86f, .96f, .54f), rust, true);
            wrenchObj = Box(bay, "Wrench14mm", new(3.3f, .99f, -2.5f), new(.36f, .04f, .09f), steel, false, new(0, 28f, 0));

            // Wooden workbench holding the handwritten Mechanic's Note!
            Box(bay, "WorkBench", new(-3.6f, .46f, 2.0f), new(.90f, .92f, 2.4f), wood, true);
            var noteTex = ImpoundTextures.MakeStampedDocument(activeCase.Candidates[activeCase.TargetIndex].ChalkNumber, new(.94f, .90f, .64f), false, Color.white, "");
            ownedTextures.Add(noteTex);
            mechanicNoteObj = Box(bay, "MechanicsNote", new(-3.52f, .95f, 2.0f), new(.38f, .03f, .50f), Mat("NoteTex", Color.white, customTex: noteTex), false, new(0, 12f, 0));

            pitLight = new GameObject("PitWorkLight").AddComponent<Light>();
            pitLight.transform.SetParent(bay, false);
            pitLight.transform.localPosition = new(0, 3.35f, .8f);
            pitLight.type = LightType.Point;
            pitLight.color = new(1f, .88f, .62f);
            pitLight.range = 12f;
            pitLight.intensity = 3.2f;
        }

        void BuildTowTruck(Transform parent, Material ochre, Material petrol, Material steel, Material vinyl, Material glass, Material amber)
        {
            var tow = new GameObject("MunicipalTowTruck").transform;
            tow.SetParent(parent, false);
            tow.localPosition = new(-11.5f, 0, -8.5f);
            tow.localEulerAngles = new(0, 18f, 0);

            // Heavy chassis, cab, rear flatbed, angled hydraulic boom, winch hook & amber beacon!
            Box(tow, "Chassis", new(0, .58f, 0), new(2.15f, .44f, 5.8f), steel, true);
            Box(tow, "Cab", new(0, 1.38f, 1.55f), new(2.08f, 1.25f, 1.95f), ochre, true);
            Box(tow, "CabStripe", new(0, 1.15f, 1.55f), new(2.12f, .22f, 1.98f), petrol, false);
            Box(tow, "CabWindshield", new(0, 1.58f, 2.52f), new(1.86f, .68f, .06f), glass, false);
            Box(tow, "BedDeck", new(0, .86f, -1.15f), new(2.12f, .18f, 3.15f), petrol, true);
            Box(tow, "TowBoom", new(0, 1.68f, -1.65f), new(.34f, .32f, 2.95f), ochre, false, new(34f, 0, 0));
            Box(tow, "WinchHook", new(0, 1.55f, -3.05f), new(.14f, .52f, .14f), steel, false);
            towBeacon = Box(tow, "AmberBeacon", new(0, 2.12f, 1.65f), new(.86f, .16f, .24f), amber, false);
            for (int w = 0; w < 4; w++)
                Cyl(tow, "Wheel_" + w, new(w % 2 == 0 ? -1.04f : 1.04f, .46f, w < 2 ? 1.85f : -1.55f), new(.88f, .16f, .88f), vinyl, new(0, 0, 90f));
        }

        void BuildYardVehicleRows(Material steel, Material vinyl, Material glass, Material amber)
        {
            // 3 Rows × 3 Columns = 9 individually dressed cars with wide walkable aisles (2.15m - 2.55m clear!)
            Vector3[] slots =
            {
                new(-3.8f, 0, -3.5f), new(0.6f, 0, -3.5f), new(5.0f, 0, -3.5f),
                new(-3.8f, 0,  3.2f), new(0.6f, 0,  3.2f), new(5.0f, 0,  3.2f),
                new(-3.8f, 0,  9.8f), new(0.6f, 0,  9.8f), new(5.0f, 0,  9.8f)
            };
            // Candidate taxis occupy slots 1 (Row A-2), 3 (Row B-1), and 8 (Row C-3)!
            int[] candSlot = { 1, 3, 8 };
            Color[] bgBody = { new(.24f, .34f, .42f), new(.72f, .70f, .64f), new(.64f, .58f, .46f), new(.44f, .20f, .18f), new(.62f, .58f, .48f), new(.22f, .34f, .26f) };
            string[] bgChalk = { "089", "093", "097", "101", "102", "103" };
            int bgIdx = 0;

            for (int i = 0; i < slots.Length; i++)
            {
                int ci = System.Array.IndexOf(candSlot, i);
                float yaw = (i % 3 == 0) ? 182f : (i % 3 == 2) ? 178f : 180f; // Facing south toward Main Gate with slight natural parking irregularity!
                if (ci >= 0)
                {
                    var data = activeCase.Candidates[ci];
                    var bc = new BuiltCandidate { Data = data };
                    bc.Root = BuildDetailedCar(yardRoot, $"CandidateTaxi_{ci}_{data.ChalkNumber}", slots[i], yaw,
                        data.VisibleBodyColor, data.RoofColor, data.ChalkNumber, data.PlateDigits, true, data, bc, amber);
                    builtCandidates.Add(bc);
                    yardCars.Add(bc.Root);
                }
                else
                {
                    Color col = bgBody[bgIdx % bgBody.Length];
                    string ch = bgChalk[bgIdx % bgChalk.Length];
                    string pl = (4100 + bgIdx * 137).ToString();
                    var bgCar = BuildDetailedCar(yardRoot, $"ImpoundCar_{ch}", slots[i], yaw, col, col, ch, pl, false, null, null, amber);
                    yardCars.Add(bgCar);
                    bgIdx++;
                }
            }
        }

        Transform BuildDetailedCar(Transform parent, string name, Vector3 pos, float yawDeg, Color bodyCol, Color roofCol,
            string chalkNum, string plateDigits, bool isTaxi, ImpoundCandidateCar candData, BuiltCandidate bc, Material amber)
        {
            var car = new GameObject(name).transform;
            car.SetParent(parent, false);
            car.localPosition = pos;
            car.localEulerAngles = new(0, yawDeg, 0);

            var mBody = Mat("Body_" + name, bodyCol, .22f, .30f);
            var mRoof = Mat("Roof_" + name, roofCol, .18f, .28f);
            var mDark = Mat("TrimDark", new(.12f, .13f, .14f), .40f, .32f);
            var mVinyl = Mat("CarVinyl", new(.20f, .17f, .15f), .04f, .20f, vinyl: true);
            var mGlass = Mat("CarGlass", new(.64f, .70f, .74f, .44f), .12f, .62f, transparent: true);
            var mChrome = Mat("Chrome", new(.68f, .70f, .72f), .75f, .62f);

            // Lower body hull split into front/cabin + recessed boot tub (so opening the trunk lid reveals the recessed undercoat & spare tire cleanly!)
            Box(car, "LowerHull", new(0, .54f, .44f), new(1.78f, .66f, 3.45f), mBody, true);
            Box(car, "BootTubFloor", new(0, .38f, -1.72f), new(1.76f, .34f, .92f), mBody, true);
            for (int s = -1; s <= 1; s += 2)
                Box(car, "BootSideWall_" + s, new(s * .84f, .66f, -1.72f), new(.10f, .42f, .92f), mBody, false);
            Box(car, "BootRearLip", new(0, .62f, -2.14f), new(1.76f, .34f, .08f), mBody, false);
            // Cabin pillars & roof
            Box(car, "RoofPanel", new(0, 1.44f, -.12f), new(1.56f, .09f, 2.05f), mRoof, false);
            for (int x = -1; x <= 1; x += 2)
            {
                Box(car, "PillarA_" + x, new(x * .74f, 1.15f, .96f), new(.08f, .62f, .09f), mRoof, false, new(-22f, 0, 0));
                Box(car, "PillarB_" + x, new(x * .75f, 1.16f, -.05f), new(.08f, .58f, .11f), mRoof, false);
                Box(car, "PillarC_" + x, new(x * .74f, 1.15f, -1.08f), new(.08f, .62f, .12f), mRoof, false, new(24f, 0, 0));
            }
            // Dusty front/rear glass
            Box(car, "Windshield", new(0, 1.16f, .98f), new(1.48f, .56f, .05f), mGlass, false, new(-22f, 0, 0));
            Box(car, "RearGlass", new(0, 1.16f, -1.08f), new(1.46f, .56f, .05f), mGlass, false, new(24f, 0, 0));
            // Bumpers, grille, headlights, taillights
            Box(car, "BumperF", new(0, .30f, 2.22f), new(1.82f, .18f, .18f), mChrome, false);
            Box(car, "BumperR", new(0, .30f, -2.22f), new(1.82f, .18f, .18f), mChrome, false);
            Box(car, "Grille", new(0, .58f, 2.18f), new(1.08f, .24f, .06f), mDark, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(car, "HeadL_" + s, new(s * .66f, .60f, 2.19f), new(.28f, .18f, .05f), Mat("LampW", new(.94f, .92f, .82f)), false);
                Box(car, "TailL_" + s, new(s * .68f, .60f, -2.19f), new(.30f, .16f, .05f), Mat("LampR", new(.74f, .14f, .12f)), false);
            }
            // 4 Wheels
            Vector3[] wPos = { new(-.88f, .34f, 1.32f), new(.88f, .34f, 1.32f), new(-.88f, .34f, -1.32f), new(.88f, .34f, -1.32f) };
            for (int w = 0; w < 4; w++)
            {
                var wt = Cyl(car, "Wheel_" + w, wPos[w], new(.66f, .14f, .66f), mDark, new(0, 0, 90f));
                Cyl(wt, "Hub", zero, new(.48f, 1.08f, .48f), mChrome);
                if (bc != null) bc.Wheels[w] = wt;
            }
            // Interior cracked vinyl seats & dashboard
            Box(car, "Dash", new(0, .90f, .78f), new(1.48f, .16f, .26f), mDark, false);
            var steer = Cyl(car, "Steering", new(-.40f, .98f, .54f), new(.32f, .03f, .32f), mDark, new(68f, 0, 0));
            Box(car, "SeatFL", new(-.40f, .72f, .14f), new(.46f, .44f, .46f), mVinyl, false);
            Box(car, "SeatRear", new(0, .72f, -.66f), new(1.38f, .46f, .48f), mVinyl, false);

            // Hand-painted Cairo license plates (front & rear, oriented right-side-up!) + Hand-painted Chalk Impound Number on windshield!
            var plateTex = ImpoundTextures.MakeChalkPlate(plateDigits, isTaxi, new(.92f, .90f, .86f), new(.08f, .08f, .09f));
            ownedTextures.Add(plateTex);
            var mPlate = Mat("Plate_" + name, Color.white, customTex: plateTex);
            Box(car, "PlateFront", new(0, .34f, 2.31f), new(.56f, .24f, .02f), mPlate, false, new(0, 180f, 0));
            Box(car, "PlateRear", new(0, .42f, -2.28f), new(.56f, .24f, .02f), mPlate, false);

            var chalkTex = ImpoundTextures.MakeChalkPlate(chalkNum, false, new(.18f, .22f, .24f), new(.95f, .94f, .82f));
            ownedTextures.Add(chalkTex);
            Box(car, "ChalkTag", new(.42f, 1.18f, 1.03f), new(.42f, .24f, .02f), Mat("Chalk_" + name, Color.white, customTex: chalkTex), false, new(22f, 180f, 0));

            // Taxi roof sign & Visual Marker matching Tow Photograph!
            if (isTaxi && candData != null)
            {
                bool brokenBeacon = candData.VisualMarkerId == "BrokenBeacon";
                Box(car, "TaxiBeacon", new(0, 1.56f, .10f), new(.44f, .14f, .16f), amber ?? mRoof, false, brokenBeacon ? new(0, 0, 22f) : zero);
                if (candData.VisualMarkerId == "PrimerFender")
                    Box(car, "Marker_PrimerFender", new(.90f, .58f, 1.48f), new(.04f, .44f, 1.02f), Mat("RedPrimer", new(.74f, .32f, .22f)), false);
                else if (candData.VisualMarkerId == "BlueStripe")
                    for (int s = -1; s <= 1; s += 2)
                        Box(car, "Marker_BlueStripe_" + s, new(s * .90f, .64f, 0), new(.03f, .14f, 3.6f), Mat("StripeBlue", new(.14f, .38f, .76f)), false);
                else if (candData.VisualMarkerId == "DentedDoor")
                    Box(car, "Marker_DentedDoor", new(-.90f, .58f, -.52f), new(.04f, .42f, .88f), mDark, false);
            }

            // 5 Physical Moving Compartments on each Candidate Taxi!
            if (bc != null && candData != null)
            {
                bc.Steering = steer;
                // 0: Glovebox (hinged flap on passenger dash)
                bc.GloveboxPivot = new GameObject("GloveboxPivot").transform;
                bc.GloveboxPivot.SetParent(car, false);
                bc.GloveboxPivot.localPosition = new(.40f, .82f, .64f);
                Box(bc.GloveboxPivot, "GloveboxFlap", new(0, .06f, 0), new(.42f, .16f, .04f), mDark, false);

                // 1: Sun Visor (flips down from passenger roof header)
                bc.VisorPivot = new GameObject("SunVisorPivot").transform;
                bc.VisorPivot.SetParent(car, false);
                bc.VisorPivot.localPosition = new(.38f, 1.38f, .76f);
                Box(bc.VisorPivot, "SunVisorFlap", new(0, -.04f, -.08f), new(.44f, .04f, .18f), mVinyl, false);

                // 2: Seat Rail (passenger seat slides forward revealing floor rail & tape!)
                bc.SeatRailObj = Box(car, "SeatFR_Slider", new(.40f, .72f, .14f), new(.46f, .44f, .46f), mVinyl, false);
                bc.SeatClosedLocal = bc.SeatRailObj.localPosition;

                // 3: Boot / Trunk (hinged trunk lid swings UPWARD +68 deg revealing recessed undercoat color lie & spare tire!)
                bc.BootPivot = new GameObject("BootPivot").transform;
                bc.BootPivot.SetParent(car, false);
                bc.BootPivot.localPosition = new(0, .86f, -1.28f);
                Box(bc.BootPivot, "BootLid", new(0, 0, -.44f), new(1.66f, .07f, .88f), mBody, false);
                // Recessed undercoat overspray floor, paint tin & spare tire cleanly inside boot tub!
                Box(car, "BootFloorUndercoat", new(0, .56f, -1.72f), new(1.52f, .04f, .80f), Mat("Undercoat_" + name, candData.UndercoatColor), false);
                Cyl(car, "SpareTire", new(-.32f, .62f, -1.74f), new(.54f, .09f, .54f), mDark);
                Cyl(car, "PaintTin", new(.36f, .66f, -1.68f), new(.20f, .12f, .20f), Mat("Tin_" + name, candData.UndercoatColor));

                // 4: Cassette Deck (dash slot ejecting visible 2006 cassette shell!)
                Box(car, "DeckFaceplate", new(0, .88f, .64f), new(.24f, .09f, .04f), mDark, false);
                bc.DeckCassette = Box(car, "CassetteShell", new(0, .88f, .66f), new(.12f, .025f, .08f), Mat("TapeBody", new(.88f, .68f, .18f)), false);
                bc.CassetteClosedLocal = bc.DeckCassette.localPosition;

                UpdateCandidateSpotPositions(bc);
            }
            return car;
        }

        void UpdateCandidateSpotPositions(BuiltCandidate bc)
        {
            if (bc == null || !bc.Root) return;
            bc.SpotWorld[(int)ImpoundCompartment.Glovebox] = bc.Root.TransformPoint(1.25f, .9f, .55f);
            bc.SpotWorld[(int)ImpoundCompartment.SunVisor] = bc.Root.TransformPoint(1.25f, 1.3f, .68f);
            bc.SpotWorld[(int)ImpoundCompartment.SeatRail] = bc.Root.TransformPoint(1.25f, .5f, .05f);
            bc.SpotWorld[(int)ImpoundCompartment.Boot] = bc.Root.TransformPoint(0f, .85f, -2.55f);
            bc.SpotWorld[(int)ImpoundCompartment.CassetteDeck] = bc.Root.TransformPoint(-1.25f, .95f, .45f);
        }

        void BuildLighting()
        {
            sunLight = new GameObject("ImpoundSun").AddComponent<Light>();
            sunLight.transform.SetParent(yardRoot, false);
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;

            alleyLight = new GameObject("RearAlleyLamp").AddComponent<Light>();
            alleyLight.transform.SetParent(yardRoot, false);
            alleyLight.transform.localPosition = new(-12.0f, 3.2f, 18.8f);
            alleyLight.type = LightType.Point;
            alleyLight.color = new(1f, .78f, .42f);
            alleyLight.range = 14f;
            alleyLight.intensity = 2.4f;
        }

        public void ApplyLighting(ImpoundLightingMode mode)
        {
            currentLighting = mode;
            if (!sunLight) return;
            if (mode == ImpoundLightingMode.NeutralDaylight)
            {
                sunLight.transform.localEulerAngles = new(46f, 38f, 0f);
                sunLight.color = new(1f, .98f, .95f);
                sunLight.intensity = 1.15f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new(.48f, .54f, .62f);
                RenderSettings.ambientEquatorColor = new(.40f, .39f, .37f);
                RenderSettings.ambientGroundColor = new(.22f, .21f, .20f);
                RenderSettings.fog = false;
                if (activeCam) activeCam.backgroundColor = new(.54f, .65f, .78f);
                if (officeLight) officeLight.intensity = 2.0f;
                if (pitLight) pitLight.intensity = 1.8f;
                if (boothLight) boothLight.intensity = 1.2f;
                if (alleyLight) alleyLight.intensity = 1.0f;
            }
            else
            {
                // Late-afternoon December 2006 El Marsa golden haze + glowing interior lamps!
                sunLight.transform.localEulerAngles = new(17f, 242f, 0f);
                sunLight.color = new(1f, .74f, .46f);
                sunLight.intensity = 1.35f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new(.42f, .44f, .56f);
                RenderSettings.ambientEquatorColor = new(.52f, .38f, .28f);
                RenderSettings.ambientGroundColor = new(.18f, .16f, .15f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new(.46f, .38f, .32f);
                RenderSettings.fogDensity = .0085f;
                if (activeCam) activeCam.backgroundColor = new(.44f, .36f, .32f);
                if (officeLight) officeLight.intensity = 4.2f;
                if (pitLight) pitLight.intensity = 4.4f;
                if (boothLight) boothLight.intensity = 3.8f;
                if (alleyLight) alleyLight.intensity = 3.6f;
            }
        }

        void AnimateYardProps()
        {
            if (officeFan) officeFan.Rotate(right * (dt * 240f), Space.Self);
            if (towBeacon) towBeacon.Rotate(up * (dt * 95f), Space.Self);
            if (mainGateLeaf)
            {
                if (mainGateCol) mainGateCol.enabled = !mainGateOpen;
                float targetX = mainGateOpen ? 2.8f : -2.0f;
                var p = mainGateLeaf.localPosition;
                p.x = Mathf.MoveTowards(p.x, targetX, dt * 2.4f);
                mainGateLeaf.localPosition = p;
            }
            if (rearGatePivot)
            {
                if (rearGateCol) rearGateCol.enabled = !rearGateOpen;
                float targetYaw = rearGateOpen ? -95f : 0f;
                rearGatePivot.localRotation = Quaternion.RotateTowards(rearGatePivot.localRotation, Quaternion.Euler(0, targetYaw, 0), dt * 150f);
            }
            foreach (var bc in builtCandidates)
            {
                for (int i = 0; i < 5; i++)
                {
                    float want = bc.Data.Inspected[i] ? 1f : 0f;
                    bc.OpenFrac[i] = Mathf.MoveTowards(bc.OpenFrac[i], want, dt * 3.2f);
                }
                if (bc.GloveboxPivot) bc.GloveboxPivot.localRotation = Quaternion.Euler(bc.OpenFrac[0] * 62f, 0, 0);
                if (bc.VisorPivot) bc.VisorPivot.localRotation = Quaternion.Euler(bc.OpenFrac[1] * 85f, 0, 0);
                if (bc.SeatRailObj) bc.SeatRailObj.localPosition = bc.SeatClosedLocal + forward * (bc.OpenFrac[2] * .28f);
                if (bc.BootPivot) bc.BootPivot.localRotation = Quaternion.Euler(bc.OpenFrac[3] * 68f, 0, 0);
                if (bc.DeckCassette) bc.DeckCassette.localPosition = bc.CassetteClosedLocal + back * (bc.OpenFrac[4] * .09f);
            }
        }
    }
}
