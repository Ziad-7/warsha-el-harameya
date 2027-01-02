#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Assembles the complete El-Marsa December 2006 industrial waterfront district
    /// and saves it to Assets/DistrictUnit/Resources/Film/District.prefab.
    /// </summary>
    public static class DistrictPrefabBuilder
    {
        public const string PrefabPath = "Assets/DistrictUnit/Resources/Film/District.prefab";

        static DistrictMaterialLib mats;
        static Dictionary<string, Mesh> meshes;
        static readonly List<Light> practicalLights = new();
        static readonly List<InteriorZone> interiors = new();
        static readonly List<ParticleSystem> steamPlumes = new();
        static readonly List<Transform> ferryRopes = new();
        static readonly List<Light> crossingWarnLights = new();
        static int rngSeed = 20061214;
        static System.Random rng;

        public static void BuildAllAndVerify()
        {
            DistrictAudioGen.GenerateAll();
            var prefab = BuildDistrict();
            bool ok = DistrictVerifier.Run(prefab);
            if (!ok) EditorApplication.Exit(1);
        }

        public static GameObject BuildDistrict()
        {
            rng = new System.Random(rngSeed);
            practicalLights.Clear();
            interiors.Clear();
            steamPlumes.Clear();
            ferryRopes.Clear();
            crossingWarnLights.Clear();

            Directory.CreateDirectory("Assets/DistrictUnit/Resources/Film");
            mats = new DistrictMaterialLib();
            meshes = DistrictMeshBuilder.BuildAll();

            var root = new GameObject("District");
            var director = root.AddComponent<DistrictDirector>();
            var lighting = root.AddComponent<DistrictLighting>();
            var weather = root.AddComponent<DistrictWeather>();
            var audio = root.AddComponent<DistrictAudio>();
            root.AddComponent<DistrictBatching>();
            director.lighting = lighting;
            director.weather = weather;
            director.districtAudio = audio;
            weather.lighting = lighting;
            weather.districtAudio = audio;
            lighting.weather = weather;

            var geoRoot = Group("Geometry", root.transform);
            var anchorsRoot = Group("Anchors", root.transform);
            var templatesRoot = Group("VehicleTemplates", root.transform);
            var scriptedRoot = Group("Scripted", root.transform);
            var interiorsRoot = Group("InteriorZones", root.transform);
            var audioRoot = Group("AudioEmitters", root.transform);
            var weatherRoot = Group("Weather", root.transform);

            // 1. Ground, wet roads, curbs, quay & Nile river
            var roadMat = BuildGroundAndRoads(geoRoot);
            weather.wetRoadMaterial = roadMat;
            BuildWaterAndFarShore(geoRoot);

            // 2. Opening Boulevard & residential/shop neighborhoods + enterable Auto Workshop & Grocer
            BuildBoulevardAndNeighborhoods(geoRoot, interiorsRoot);

            // 3. Railway tracks, crossing barriers, booth, green/red signal, steel truss overpass & yellow train
            BuildRailwayAndOverpass(geoRoot, scriptedRoot, director, lighting);
            RegisterInteriorZone(interiorsRoot, "OverpassUnderpass", new Vector3(-56f, 3.1f, -115f), new Vector3(4.2f, 6.2f, 15.0f), RoofMaterialType.Concrete, 0.45f, 2200f, true);

            // 4. Landmark Water Tower (sightline anchor from CarStart)
            BuildWaterTower(geoRoot, new Vector3(-45f, 0f, -26f));

            // 5. Route 1: Nile Textile Mill (two accessible levels, looms, dye barrels, loading office, Pry gate)
            BuildTextileMill(geoRoot, interiorsRoot);

            // 6. Route 2: Wholesale Produce Market (arcade, stalls, handcarts, foreman office, overlook stairs, Pry door)
            BuildProduceMarket(geoRoot, interiorsRoot);

            // 7. Customs Weigh Station (Payroll) & Flashback Freight Office ((-10, 2, 65))
            BuildWeighStationAndFreightOffice(geoRoot, interiorsRoot);

            // 8. Bonded Customs Yard (VanStop / VanDoor, containers, Jersey barriers, gatehouse, generator)
            BuildBondedYard(geoRoot, interiorsRoot);

            // 9. Waterfront Corniche, Ferry Ticket Office, Docks, Feluccas & Operational FerryDeck
            BuildWaterfrontAndFerry(geoRoot, interiorsRoot, anchorsRoot, director);

            // 10. Urban infill blocks, side streets, storytelling pockets & Nile Corniche palms
            BuildUrbanInfill(geoRoot);
            BuildStorytellingPockets(geoRoot);

            // 11. Overhead sagging utility poles, cables & wet oil stain decals + reflection probes
            BuildUtilityLines(geoRoot);
            BuildSurfaceDecals(geoRoot);
            BuildReflectionProbes(root.transform);

            // 12. Shared FilmLink anchors, expanded routes/stops, map geometry & inactive vehicle templates
            BuildAnchorsAndGameplayData(anchorsRoot, director);
            BuildVehicleTemplates(templatesRoot, director);

            // 12. Scripted background convoy vehicles (Intro only)
            director.convoyTruck = DistrictVehicleBuilder.Build("ConvoyTruck", VehicleKind.Pickup, scriptedRoot, mats, meshes, false);
            director.convoyTruck.gameObject.SetActive(false);
            var flickGo = new GameObject("TruckFlickerLight");
            flickGo.transform.SetParent(director.convoyTruck, false);
            flickGo.transform.localPosition = new Vector3(0f, 1.4f, 2.8f);
            var flickLight = flickGo.AddComponent<Light>();
            flickLight.type = LightType.Point;
            flickLight.color = DistrictPalette.HeadlightWarm;
            flickLight.range = 18f;
            flickLight.intensity = 16f;
            flickLight.enabled = false;
            lighting.truckFlickerLight = flickLight;

            director.convoyEscortCar = DistrictVehicleBuilder.Build("ConvoyEscort", VehicleKind.Sedan, scriptedRoot, mats, meshes, false);
            director.convoyEscortCar.gameObject.SetActive(false);

            // 13. Lighting, Global Volume, Weather & Spatial Audio
            BuildLightingAndVolume(root.transform, lighting);
            BuildWeather(weatherRoot, weather);
            BuildAudio(audioRoot, audio);

            director.ferryRopes = ferryRopes.ToArray();
            director.waterMaterial = mats.WaterMat;
            lighting.practicalLights = practicalLights.ToArray();
            lighting.crossingWarningLights = crossingWarnLights.ToArray();
            weather.interiors = interiors.ToArray();
            weather.steamPlumes = steamPlumes.ToArray();
            audio.interiors = interiors.ToArray();

            // Mark static architectural geometry as Static for batching (excludes scripted/animated subtrees & inactive templates)
            DistrictStreetSkin.Apply(geoRoot, mats);
            DistrictStreetSkin.SavePieces(geoRoot, templatesRoot);
            MarkStaticRecursive(geoRoot, director.ferryDeck);

            AssetDatabase.SaveAssets();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log($"El-Marsa District prefab built at {PrefabPath} ({practicalLights.Count} practical lights, {interiors.Count} interiors)");
            return prefab;
        }

        static Material BuildGroundAndRoads(Transform parent)
        {
            var wetAsphalt = mats.Surface("asphalt_wet", new Vector2(5, 4), new Color(0.88f, 0.90f, 0.94f), 0.7f);
            var roadLongX = mats.Surface("asphalt_wet", new Vector2(12, 1.2f), new Color(0.88f, 0.90f, 0.94f), 0.7f);
            var roadLongZ = mats.Surface("asphalt_wet", new Vector2(1.2f, 10), new Color(0.88f, 0.90f, 0.94f), 0.7f);
            var concrete = mats.Surface("concrete_industrial", new Vector2(8, 8));
            var mud = mats.Surface("mud_gravel", new Vector2(10, 10));
            var curb = mats.Surface("curb_egypt", new Vector2(14, 1));

            // Base terrain footprint (x -240..192, ground y=0)
            Box("Asphalt_Base", new Vector3(-24f, -0.25f, 0f), new Vector3(432f, 0.5f, 340f), concrete, parent, true);
            // West distant margin & mud patches
            Box("Mud_RailBallast", new Vector3(-94f, 0.01f, 0f), new Vector3(11f, 0.02f, 340f), mud, parent, false);
            Box("Mud_SouthMargin", new Vector3(-165f, 0.015f, -150f), new Vector3(120f, 0.03f, 22f), mud, parent, true);

            // Primary wet asphalt road network (12m wide!)
            Box("Asphalt_Boulevard", new Vector3(-24f, 0.015f, -115f), new Vector3(420f, 0.03f, 12f), roadLongX, parent, true);
            Box("Asphalt_Corniche", new Vector3(-18f, 0.015f, 72f), new Vector3(414f, 0.03f, 12f), roadLongX, parent, true);
            Box("Asphalt_EastAve", new Vector3(148f, 0.015f, -21.5f), new Vector3(12f, 0.03f, 199f), roadLongZ, parent, true);
            Box("Asphalt_WestAve", new Vector3(-152f, 0.015f, -21.5f), new Vector3(12f, 0.03f, 199f), roadLongZ, parent, true);
            Box("Asphalt_MidConnector", new Vector3(76f, 0.015f, -21.5f), new Vector3(12f, 0.03f, 199f), roadLongZ, parent, true);
            Box("Asphalt_YardApron", new Vector3(44f, 0.018f, 18f), new Vector3(52f, 0.036f, 44f), wetAsphalt, parent, true);
            Box("Asphalt_YardToCorniche", new Vector3(44f, 0.017f, 52f), new Vector3(14f, 0.034f, 34f), roadLongZ, parent, true);
            Box("Asphalt_MarketPlaza", new Vector3(-110f, 0.015f, 18f), new Vector3(26f, 0.03f, 108f), wetAsphalt, parent, true);
            Box("Asphalt_MillYard", new Vector3(5f, 0.015f, -75f), new Vector3(36f, 0.03f, 68f), wetAsphalt, parent, true);

            // Road dashed lane center stripes
            var stripeMat = mats.Solid("Mat_LaneStripe", new Color(0.76f, 0.72f, 0.62f), 0.25f);
            for (int x = -205; x <= 180; x += 10)
            {
                if (Mathf.Abs(x + 94) < 8) continue;
                Box("Stripe", new Vector3(x, 0.034f, -115f), new Vector3(4.5f, 0.01f, 0.16f), stripeMat, parent, false);
            }
            for (int x = -165; x <= 175; x += 10)
                Box("Stripe", new Vector3(x, 0.034f, 72f), new Vector3(4.5f, 0.01f, 0.16f), stripeMat, parent, false);

            // Egyptian yellow-black painted curbs along boulevard & corniche
            for (int x = -200; x <= 140; x += 40)
            {
                if (x > -104 && x < -76) continue;
                Box("Curb_BlvdS", new Vector3(x, 0.09f, -121.4f), new Vector3(34f, 0.18f, 0.45f), curb, parent, false);
                if (Mathf.Abs(x - 5) > 22 && Mathf.Abs(x + 110) > 20)
                    Box("Curb_BlvdN", new Vector3(x, 0.09f, -108.6f), new Vector3(32f, 0.18f, 0.45f), curb, parent, false);
            }
            for (int x = -140; x <= 140; x += 40)
            {
                if (Mathf.Abs(x - 44) < 16 || Mathf.Abs(x + 20) < 14) continue;
                Box("Curb_CornicheS", new Vector3(x, 0.09f, 65.6f), new Vector3(34f, 0.18f, 0.45f), curb, parent, false);
                Box("Curb_CornicheN", new Vector3(x, 0.09f, 78.4f), new Vector3(34f, 0.18f, 0.45f), curb, parent, false);
            }
            return roadLongX;
        }

        static void BuildWaterAndFarShore(Transform parent)
        {
            // Nile quay wall along x=192 (BOTH wall & coping split cleanly around ferry ramp entrance z=66..78!)
            var quayMat = mats.Surface("stone_quay", new Vector2(18, 1.5f));
            var concCoping = mats.Surface("concrete_industrial", new Vector2(12, 1));
            Box("Quay_WallS", new Vector3(191.5f, -0.7f, -54.5f), new Vector3(1.6f, 2.1f, 241f), quayMat, parent, true);
            Box("Quay_WallN", new Vector3(191.5f, -0.7f, 126.5f), new Vector3(1.6f, 2.1f, 97f), quayMat, parent, true);
            Box("Quay_CopingS", new Vector3(191.4f, 0.36f, -54.5f), new Vector3(1.9f, 0.16f, 241f), concCoping, parent, true);
            Box("Quay_CopingN", new Vector3(191.4f, 0.36f, 126.5f), new Vector3(1.9f, 0.16f, 97f), concCoping, parent, true);

            // Animated Nile river surface (x=192..370)
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "NileWater";
            water.transform.SetParent(parent, false);
            water.transform.localPosition = new Vector3(282f, -0.85f, 0f);
            water.transform.localScale = new Vector3(18.5f, 1f, 38f);
            water.GetComponent<Renderer>().sharedMaterial = mats.WaterMat;
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // Far-shore parallax Cairo/Nile skyline (x=335..395) — richer stepped silhouettes & cranes behind Finale
            var farA = mats.Surface("facade_apartment_a", new Vector2(2, 2), new Color(0.68f, 0.72f, 0.78f), 0.2f, 0.2f, 0f, 1.35f);
            var farB = mats.Surface("facade_apartment_b", new Vector2(2, 2), new Color(0.62f, 0.68f, 0.76f), 0.2f, 0.2f, 0f, 1.18f);
            var farC = mats.Surface("plaster_terracotta", new Vector2(2, 2), new Color(0.62f, 0.56f, 0.54f), 0.2f, 0.15f);
            var shoreMat = mats.Solid("Mat_FarShore", new Color(0.11f, 0.13f, 0.16f), 0.15f);
            var ironFar = mats.Solid("Mat_FarCrane", new Color(0.16f, 0.18f, 0.22f), 0.3f, 0.6f);
            Box("FarShore_Bank", new Vector3(368f, -0.2f, 0f), new Vector3(56f, 1.5f, 380f), shoreMat, parent, false);

            for (int z = -158; z <= 158; z += 14)
            {
                float h = 10f + (float)rng.NextDouble() * 22f;
                float w = 11f + (float)rng.NextDouble() * 6f;
                float x = 348f + (float)rng.NextDouble() * 24f;
                var fm = (z / 14) % 3 == 0 ? farA : (z / 14) % 3 == 1 ? farB : farC;
                Box("FarBldg", new Vector3(x, h * 0.5f, z), new Vector3(11f, h, w), fm, parent, false);
                if (rng.NextDouble() > 0.45)
                    Box("FarPent", new Vector3(x, h + 1.8f, z + 1f), new Vector3(6.5f, 3.6f, w * 0.55f), fm, parent, false);
            }
            // Distant Cairo dock cranes framing the Finale horizon
            foreach (float cz in new[] { 24f, 118f })
            {
                Box("FarCraneMast", new Vector3(336f, 15f, cz), new Vector3(1.2f, 30f, 1.2f), ironFar, parent, false);
                Box("FarCraneJib", new Vector3(330f, 29f, cz), new Vector3(18f, 1.1f, 1.1f), ironFar, parent, false);
            }
            // Distant iconic Cairo mosque minaret silhouette on far bank
            var minMat = mats.Solid("Mat_FarMinaret", new Color(0.14f, 0.16f, 0.20f), 0.2f);
            MeshObj("FarMosqueDome", meshes["Cylinder12"], new Vector3(344f, 9f, 52f), parent, minMat, new Vector3(10f, 6f, 10f));
            MeshObj("FarMinaret", meshes["Cylinder12"], new Vector3(342f, 18f, 60f), parent, minMat, new Vector3(2.2f, 32f, 2.2f));
            MeshObj("FarMinaretTip", meshes["Cone12"], new Vector3(342f, 36.5f, 60f), parent, minMat, new Vector3(2.4f, 6f, 2.4f));

            // Horizon boundary walls/city backdrop on west, north & south so no street ends in void
            for (int x = -220; x <= 185; x += 24)
            {
                float h = 14f + (float)rng.NextDouble() * 14f;
                Box("BackdropS", new Vector3(x, h * 0.5f, -158f), new Vector3(22f, h, 14f), farA, parent, false);
                Box("BackdropN", new Vector3(x, h * 0.5f, 128f), new Vector3(22f, h, 14f), farB, parent, false);
            }
            for (int z = -150; z <= 125; z += 24)
            {
                float h = 13f + (float)rng.NextDouble() * 13f;
                Box("BackdropW", new Vector3(-226f, h * 0.5f, z), new Vector3(14f, h, 22f), (z / 24) % 2 == 0 ? farA : farB, parent, false);
            }
        }

        static void BuildBoulevardAndNeighborhoods(Transform parent, Transform interiorsRoot)
        {
            var aptA = mats.Surface("facade_apartment_a", new Vector2(2, 1.5f), null, 0.7f, 0.3f, 0f, 1.45f);
            var aptB = mats.Surface("facade_apartment_b", new Vector2(2, 1.5f), null, 0.7f, 0.3f, 0f, 1.32f);
            var plasterOchre = mats.Surface("plaster_ochre", new Vector2(2, 2));
            var plasterCream = mats.Surface("plaster_cream", new Vector2(2, 2));
            var plasterTerra = mats.Surface("plaster_terracotta", new Vector2(2, 2));
            var plasterSage = mats.Surface("plaster_sage", new Vector2(2, 2));
            var concreteRaw = mats.Surface("concrete_unfinished", new Vector2(2, 2));
            var pavement = mats.Surface("pavement_slab", new Vector2(18, 2));
            var brick = mats.Surface("redbrick_raw", new Vector2(2, 2));
            var shutterTeal = mats.Surface("shutter_teal", new Vector2(1, 1));
            var shutterRust = mats.Surface("shutter_rust", new Vector2(1, 1));
            var ironMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.4f, 0.7f);
            var tankMat = mats.Solid("Mat_WaterTank", new Color(0.58f, 0.60f, 0.62f), 0.35f, 0.2f);
            var laundryMats = new[]
            {
                mats.Solid("Mat_LaundryCream", DistrictPalette.LaundryCream, 0.1f),
                mats.Solid("Mat_LaundryBlue", DistrictPalette.LaundryBlue, 0.1f),
                mats.Solid("Mat_LaundryTerra", DistrictPalette.LaundryTerracotta, 0.1f)
            };

            // Sidewalk paving along Boulevard south & north aprons so concrete feels intentional
            Box("Sidewalk_BlvdS", new Vector3(-24f, 0.045f, -124.2f), new Vector3(380f, 0.09f, 5.4f), pavement, parent, true);
            Box("Sidewalk_BlvdNW", new Vector3(-152f, 0.045f, -105.5f), new Vector3(84f, 0.09f, 5.2f), pavement, parent, true);
            Box("Sidewalk_BlvdMid", new Vector3(-52f, 0.045f, -105.5f), new Vector3(68f, 0.09f, 5.2f), pavement, parent, true);

            // South Boulevard dense Egyptian apartment blocks (z=-133, varied plasters & unfinished floors)
            Material[] trims = { plasterOchre, plasterCream, plasterTerra, plasterSage, concreteRaw };
            for (int x = -195; x <= 145; x += 19)
            {
                if (x > -104 && x < -84) continue; // railway corridor
                int floors = 3 + rng.Next(0, 3);
                float h = floors * 3.4f;
                int idx = Mathf.Abs(x / 19);
                bool useA = idx % 2 == 0;
                var pos = new Vector3(x, 0f, -133f);
                BuildApartmentBlock(parent, pos, 17f, 12f, h, useA ? aptA : aptB, trims[idx % trims.Length],
                    useA ? shutterTeal : shutterRust, ironMat, tankMat, laundryMats, true);
            }

            // Street name sign facing WEST toward eastbound opening approach + pharmacy & period ads
            PlaceSign(parent, "Sign_Boulevard", new Vector3(-114f, 3.6f, -121.8f), Quaternion.Euler(0, 90, 0), 4.6f, 1.15f, "sign_boulevard");
            PlaceSign(parent, "Sign_Pharmacy", new Vector3(-134f, 3.3f, -126.7f), Quaternion.Euler(0, 180, 0), 4.2f, 1.05f, "sign_pharmacy");
            PlaceSign(parent, "Ad_Tea_Blvd", new Vector3(-109f, 5.2f, -126.8f), Quaternion.Euler(0, 180, 0), 3.4f, 4.4f, "sign_tea_ad");
            PlaceSign(parent, "Ad_Soap_Blvd", new Vector3(-164f, 4.6f, -101.9f), Quaternion.identity, 2.8f, 3.6f, "sign_soap_ad");

            // North-west boulevard apartments (west of market avenue)
            for (int x = -195; x <= -165; x += 18)
            {
                BuildApartmentBlock(parent, new Vector3(x, 0f, -96f), 16f, 12f, 13.6f, aptB, plasterTerra, shutterTeal, ironMat, tankMat, laundryMats, false);
            }

            // Bread Queue Bakery vignette at (-140.5, 0, -96) — cleanly east of WestAve (-158..-146)!
            BuildEnterableShop(parent, interiorsRoot, "ElMarsaBakery", new Vector3(-140.5f, 0f, -96f), 9f, 8f, 3.8f,
                plasterCream, shutterRust, "sign_bakery", true);
            var bakery = Group("BakeryQueueProps", parent);
            bakery.position = new Vector3(-140.5f, 0f, -101.2f);
            Box("Wood_BreadRack", new Vector3(-2.9f, 0.9f, 0.4f), new Vector3(2.0f, 1.8f, 0.6f), mats.Surface("wood_crates", new Vector2(1, 1)), bakery, true);
            // Warm flatbread stacks on rack shelves
            var breadMat = mats.Solid("Mat_BreadWarm", new Color(0.76f, 0.56f, 0.34f), 0.14f);
            for (int row = 0; row < 2; row++)
                for (int b = -1; b <= 1; b++)
                    MeshObj("BreadStack", meshes["Cylinder12"], new Vector3(-2.9f + b * 0.55f, 0.62f + row * 0.62f, 0.12f), bakery, breadMat, new Vector3(0.32f, 0.16f, 0.32f));
            Box("FlourSackA", new Vector3(2.6f, 0.35f, 0.5f), new Vector3(0.7f, 0.7f, 0.5f), mats.Solid("Mat_FlourSack", new Color(0.76f, 0.72f, 0.64f), 0.12f), bakery, true);
            Box("FlourSackB", new Vector3(3.35f, 0.32f, 0.6f), new Vector3(0.65f, 0.64f, 0.5f), mats.Solid("Mat_FlourSack", new Color(0.76f, 0.72f, 0.64f), 0.12f), bakery, true);
            Box("TubeLightBar", new Vector3(0f, 3.05f, 0.6f), new Vector3(3.2f, 0.10f, 0.14f), mats.EmissiveMat("Mat_FluorescentTube", DistrictPalette.FluorescentCool, 2.8f), bakery, false);
            AddWarmLamp(bakery, new Vector3(0f, 2.85f, 0.8f), DistrictPalette.FluorescentCool, 14f, 15f, true);

            // Authentic Egyptian rooftop silhouette life above Bakery, Grocer & AutoWorkshop (parapet trims, tanks, retired dishes, clotheslines, brick/rebar stubs)
            BuildRooftopLife(parent, new Vector3(-140.5f, 3.94f, -96f), 8.2f, 7.2f, concreteRaw, brick, ironMat, tankMat, laundryMats, true);
            BuildRooftopLife(parent, new Vector3(-130.5f, 3.94f, -97f), 8.2f, 7.2f, concreteRaw, brick, ironMat, tankMat, laundryMats, false);
            BuildRooftopLife(parent, new Vector3(-74f, 4.34f, -97f), 11.2f, 8.2f, concreteRaw, brick, ironMat, tankMat, laundryMats, true);

            // Approach Boulevard route-board Microbus Pull-In Bay just west of AutoWorkshop (clear of road, stops & rail!)
            var appBus = Group("ApproachMicrobusPullIn", parent);
            appBus.position = new Vector3(-83.4f, 0f, -104.6f);
            Box("BusCurbPaint", new Vector3(0f, 0.095f, -3.9f), new Vector3(5.4f, 0.04f, 0.35f), mats.Solid("Mat_HazardYellow", DistrictPalette.TrainYellow, 0.3f), appBus, false);
            Box("Steel_BusPole", new Vector3(-1.8f, 1.85f, -1.6f), new Vector3(0.11f, 3.7f, 0.11f), ironMat, appBus, true);
            PlaceSign(appBus, "Sign_ApproachMicrobus", new Vector3(-1.8f, 3.0f, -1.72f), Quaternion.identity, 1.9f, 0.88f, "sign_microbus");
            Box("Wood_WaitBench", new Vector3(0.6f, 0.28f, 0.4f), new Vector3(2.2f, 0.56f, 0.58f), mats.Surface("wood_crates", new Vector2(1, 1)), appBus, true);

            // Enterable Interior 1: Corner Grocer (بقالة أبو كريم) at (-130.5, 0, -97)
            BuildEnterableShop(parent, interiorsRoot, "CornerGrocer", new Vector3(-130.5f, 0f, -97f), 9f, 8f, 3.8f,
                plasterOchre, shutterTeal, "sign_grocer", true);
            // Low perimeter wall + kiosk filling gap between Grocer & MarketPlaza (keep x=-118..-102 100% clear!)
            Box("NorthFillWall", new Vector3(-122.0f, 1.6f, -99f), new Vector3(7.0f, 3.2f, 0.45f), plasterSage, parent, true);
            PlaceSign(parent, "Ad_Tea_Fill", new Vector3(-122.0f, 1.9f, -99.3f), Quaternion.identity, 2.6f, 2.1f, "sign_tea_ad");
            // Small newspaper/cigarette kiosk shifted west of MarketPlaza turning radius
            Box("Kiosk_Body", new Vector3(-122.0f, 1.25f, -104.5f), new Vector3(2.8f, 2.5f, 2.0f), mats.Surface("shutter_teal", new Vector2(1, 1)), parent, true);
            Box("Kiosk_Roof", new Vector3(-122.0f, 2.6f, -104.5f), new Vector3(3.4f, 0.16f, 2.6f), mats.Surface("corrugated_steel", new Vector2(2, 1)), parent, false);

            // Enterable Interior 2: Auto Mechanic Workshop (ورشة الحاج سيد للميكانيكا) at (-74, 0, -97)
            BuildEnterableShop(parent, interiorsRoot, "AutoWorkshop", new Vector3(-74f, 0f, -97f), 12f, 9f, 4.2f,
                brick, shutterRust, "sign_mechanic", true);
            var mech = Group("MechanicApronProps", parent);
            mech.position = new Vector3(-74f, 0f, -102.5f);
            for (int st = 0; st < 3; st++)
                MeshObj("TireStack", meshes["WheelTire"], new Vector3(-4.2f, 0.18f + st * 0.24f, 0.4f), mech, mats.Solid("Mat_TireRubber", DistrictPalette.TireRubber, 0.25f), new Vector3(0.9f, 0.9f, 0.9f));
            Box("Steel_ToolCart", new Vector3(3.8f, 0.45f, 0.5f), new Vector3(1.1f, 0.9f, 0.6f), mats.Solid("Mat_BarrelRust", DistrictPalette.BarrelRust, 0.3f, 0.4f), mech, true);
            // Warm open-bay mechanic light framing the half-raised shutter
            AddWarmLamp(mech, new Vector3(0f, 3.2f, 0.2f), DistrictPalette.WarmTungsten, 16f, 16f, true);

            // Menatel 2006 payphone booth near CarStart sidewalk
            var phoneBooth = Group("MenatelPayphone", parent);
            phoneBooth.position = new Vector3(-129f, 0f, -122.6f);
            Box("Steel_BoothFrame", new Vector3(0, 1.15f, 0), new Vector3(1.1f, 2.3f, 0.9f), mats.Solid("Mat_MenatelBlue", new Color(0.10f, 0.28f, 0.46f), 0.45f, 0.3f), phoneBooth, true);
            Box("Glass", new Vector3(0, 1.25f, 0.44f), new Vector3(0.86f, 1.1f, 0.04f), mats.GlassMat, phoneBooth, false);
            PlaceSign(phoneBooth, "Sign_Payphone", new Vector3(0, 2.08f, 0.48f), Quaternion.Euler(0, 180, 0), 1.05f, 0.52f, "sign_payphone");
            AddWarmLamp(phoneBooth, new Vector3(0, 2.1f, 0.1f), DistrictPalette.FluorescentCool, 6f, 6.5f, false);

            // South boulevard warm sodium streetlamps with subtle volumetric haze cones
            for (int x = -180; x <= 140; x += 26)
            {
                if (Mathf.Abs(x + 94) < 8) continue;
                BuildStreetLamp(parent, new Vector3(x, 0f, -122.2f), 0f, x % 52 == 0);
                if (x % 52 == 0) BuildStreetLamp(parent, new Vector3(x + 12, 0f, -107.8f), 180f, false);
            }

            // Boulevard east apartments (between Mill and East Ave)
            for (int x = 94; x <= 130; x += 18)
                BuildApartmentBlock(parent, new Vector3(x, 0f, -96f), 16f, 12f, 13.6f, aptA, plasterSage, shutterRust, ironMat, tankMat, laundryMats, false);

            // Authentic 2006 street-level props: concrete sidewalk bollards & metal trash bins (off road & spawn!)
            var concMat = mats.Surface("concrete_industrial", new Vector2(1, 1));
            var binMat = mats.Solid("Mat_TrashBin", new Color(0.24f, 0.30f, 0.28f), 0.35f, 0.45f);
            for (int x = -172; x <= 132; x += 18)
            {
                if (Mathf.Abs(x + 94) < 10 || Mathf.Abs(x + 122) < 8) continue;
                MeshObj("Bollard", meshes["Cylinder12"], new Vector3(x, 0.42f, -122.3f), parent, concMat, new Vector3(0.24f, 0.84f, 0.24f), true);
            }
            foreach (float tx in new[] { -142f, -108f, -66f, 16f })
                MeshObj("Steel_TrashBin", meshes["Cylinder12"], new Vector3(tx, 0.46f, -123.6f), parent, binMat, new Vector3(0.56f, 0.92f, 0.56f), true);

            // Low brick walls and alleys framing Boulevard north side
            for (int x = -10; x <= 55; x += 16)
            {
                if (Mathf.Abs(x - 5) < 12) continue;
                Box("BrickWall", new Vector3(x, 1.4f, -104f), new Vector3(13f, 2.8f, 0.45f), brick, parent, true);
            }
        }

        static void BuildApartmentBlock(Transform parent, Vector3 pos, float w, float d, float h,
            Material facadeMat, Material trimMat, Material shutterMat, Material ironMat, Material tankMat, Material[] laundryMats, bool faceNorth)
        {
            var g = Group("ApartmentBlock", parent);
            g.position = pos;
            float sign = faceNorth ? 1f : -1f;

            // Main textured volume
            Box("Facade", new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), facadeMat, g, true);
            // Concrete roof parapet
            Box("Parapet", new Vector3(0, h + 0.45f, 0), new Vector3(w + 0.3f, 0.9f, d + 0.3f), trimMat, g, false);
            // Ground floor shopfront shutters
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box("Steel_Shutter", new Vector3(sx * w * 0.25f, 1.55f, sign * (d * 0.5f + 0.08f)), new Vector3(3.6f, 3.0f, 0.16f), shutterMat, g, false);
                Box("Awning", new Vector3(sx * w * 0.25f, 3.15f, sign * (d * 0.5f + 0.85f)), new Vector3(4.0f, 0.12f, 1.7f),
                    mats.Solid("Mat_AwningBurg", DistrictPalette.CanopyBurgundy, 0.25f), g, false).localRotation = Quaternion.Euler(sign * 14f, 0, 0);
            }
            // Recessed projecting Egyptian balconies with iron railings & hanging laundry
            int floors = Mathf.Max(2, Mathf.FloorToInt(h / 3.4f));
            for (int f = 1; f < floors; f++)
            {
                float fy = f * 3.4f;
                for (int bx = -1; bx <= 1; bx += 2)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    float xOff = bx * w * 0.26f;
                    float bz = sign * (d * 0.5f + 0.72f);
                    Box("BalconySlab", new Vector3(xOff, fy, bz), new Vector3(3.8f, 0.18f, 1.4f), trimMat, g, false);
                    Box("BalconyRail", new Vector3(xOff, fy + 0.58f, bz + sign * 0.65f), new Vector3(3.8f, 0.95f, 0.08f), ironMat, g, false);
                    // Hanging laundry clothes on balconies
                    if (rng.NextDouble() > 0.38)
                    {
                        for (int lc = -1; lc <= 1; lc++)
                        {
                            var lm = laundryMats[rng.Next(laundryMats.Length)];
                            Box("Laundry", new Vector3(xOff + lc * 0.85f, fy + 0.9f, bz + sign * 0.3f), new Vector3(0.55f, 0.72f, 0.05f), lm, g, false);
                        }
                    }
                    // 2006 split AC compressor box mounted beside balcony
                    if (rng.NextDouble() > 0.45)
                        Box("Steel_ACUnit", new Vector3(xOff + bx * 2.1f, fy + 1.1f, sign * (d * 0.5f + 0.28f)), new Vector3(0.82f, 0.56f, 0.42f), tankMat, g, false);
                }
            }
            // Vertical rusted drainpipe along facade corner
            MeshObj("Steel_DrainPipe", meshes["Cylinder12"], new Vector3(-w * 0.48f, h * 0.5f, sign * (d * 0.5f + 0.08f)), g, ironMat, new Vector3(0.14f, h, 0.14f));
            // Rooftop Egyptian water tank + 2006 parabolic satellite dish + TV antenna
            if (rng.NextDouble() > 0.35)
                MeshObj("WaterTank", meshes["Cylinder12"], new Vector3((float)(rng.NextDouble() - 0.5) * w * 0.5f, h + 1.6f, 0f), g, tankMat, new Vector3(1.8f, 1.8f, 1.8f));
            if (rng.NextDouble() > 0.25)
            {
                var dish = Group("SatDish", g);
                dish.localPosition = new Vector3(-w * 0.24f, h + 1.1f, 0.5f);
                dish.localRotation = Quaternion.Euler(-28f, rng.Next(-60, 60), 0f);
                MeshObj("DishPost", meshes["Cylinder12"], new Vector3(0, -0.35f, 0), dish, ironMat, new Vector3(0.10f, 0.7f, 0.10f));
                MeshObj("DishBowl", meshes["Cone12"], Vector3.zero, dish, tankMat, new Vector3(1.35f, 0.35f, 1.35f));
            }
            Box("AntennaMast", new Vector3(w * 0.25f, h + 2.4f, 0f), new Vector3(0.06f, 3.8f, 0.06f), ironMat, g, false);

            // Authentic Cairo unfinished upper floor with exposed concrete columns, rebar & half-built brick stub
            if (h < 11f)
            {
                var colMat = mats.Surface("concrete_unfinished", new Vector2(1, 1));
                var stubBrick = mats.Surface("redbrick_raw", new Vector2(2, 1));
                foreach (float cx in new[] { -w * 0.42f, w * 0.42f })
                {
                    foreach (float cz in new[] { -d * 0.38f, d * 0.38f })
                    {
                        Box("Unfin_Col", new Vector3(cx, h + 1.3f, cz), new Vector3(0.38f, 2.6f, 0.38f), colMat, g, false);
                        Box("Unfin_Rebar", new Vector3(cx + 0.08f, h + 3.05f, cz), new Vector3(0.04f, 0.9f, 0.04f), ironMat, g, false);
                        Box("Unfin_Rebar", new Vector3(cx - 0.08f, h + 3.05f, cz), new Vector3(0.04f, 0.9f, 0.04f), ironMat, g, false);
                    }
                }
                Box("Unfin_BrickStub", new Vector3(-w * 0.14f, h + 0.85f, -d * 0.38f), new Vector3(w * 0.48f, 1.7f, 0.28f), stubBrick, g, false);
            }

            // Architectural LODGroup: keep full building visible far, cull fine balconies/dishes at distance
            var allR = g.GetComponentsInChildren<Renderer>(true);
            var primaryR = new List<Renderer>();
            foreach (var r in allR)
                if (r.name == "Facade" || r.name == "Parapet" || r.name == "Steel_Shutter") primaryR.Add(r);
            var lod = g.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.10f, allR),
                new LOD(0.015f, primaryR.ToArray())
            });
            lod.RecalculateBounds();
        }

        static void BuildEnterableShop(Transform parent, Transform interiorsRoot, string name, Vector3 center,
            float w, float d, float h, Material wallMat, Material shutterMat, string signId, bool faceSouth)
        {
            var g = Group(name, parent);
            g.position = center;
            float frontZ = faceSouth ? -d * 0.5f : d * 0.5f;
            float backZ = -frontZ;

            Box("Floor", new Vector3(0, 0.04f, 0), new Vector3(w, 0.08f, d), mats.Surface("concrete_industrial", new Vector2(2, 2)), g, true);
            Box("Roof", new Vector3(0, h, 0), new Vector3(w + 0.4f, 0.28f, d + 0.4f), mats.Surface("concrete_industrial", new Vector2(2, 2)), g, true);
            Box("BackWall", new Vector3(0, h * 0.5f, backZ), new Vector3(w, h, 0.32f), wallMat, g, true);
            Box("LeftWall", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(0.32f, h, d), wallMat, g, true);
            Box("RightWall", new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(0.32f, h, d), wallMat, g, true);
            // Front wall split around wide 4.2m entrance doorway
            float sideW = (w - 4.2f) * 0.5f;
            Box("FrontL", new Vector3(-(2.1f + sideW * 0.5f), h * 0.5f, frontZ), new Vector3(sideW, h, 0.32f), wallMat, g, true);
            Box("FrontR", new Vector3(2.1f + sideW * 0.5f, h * 0.5f, frontZ), new Vector3(sideW, h, 0.32f), wallMat, g, true);
            Box("FrontLintel", new Vector3(0, h - 0.55f, frontZ), new Vector3(4.2f, 1.1f, 0.32f), wallMat, g, true);
            // Half-raised steel rolling shutter for authentic open shop silhouette
            Box("Steel_ShutterOpen", new Vector3(0, h - 1.15f, frontZ + (faceSouth ? -0.14f : 0.14f)), new Vector3(4.0f, 0.72f, 0.12f), shutterMat, g, false);

            // Arabic signboard above entrance (Quad front is -Z, so faceSouth => identity, faceNorth => 180 deg)
            PlaceSign(g, "Sign_" + name, new Vector3(0, h + 0.55f, frontZ + (faceSouth ? -0.25f : 0.25f)),
                faceSouth ? Quaternion.identity : Quaternion.Euler(0, 180, 0), 5.4f, 1.35f, signId);

            // Interior storytelling props (counter, wooden crates, warm bulb, wall calendar)
            Box("Wood_Counter", new Vector3(0, 0.52f, backZ * 0.45f), new Vector3(w * 0.58f, 1.04f, 0.75f), mats.Surface("wood_crates", new Vector2(2, 1)), g, true);
            Box("Wood_Crate", new Vector3(-w * 0.34f, 0.42f, 0.4f), new Vector3(0.9f, 0.84f, 0.9f), mats.Surface("wood_crates", new Vector2(1, 1)), g, true);
            PlaceSign(g, "Calendar2006", new Vector3(w * 0.48f - 0.1f, 1.65f, 0f), Quaternion.Euler(0, 90, 0), 0.55f, 0.82f, "sign_calendar");
            AddWarmLamp(g, new Vector3(0, h - 0.45f, 0f), DistrictPalette.WarmTungsten, 14f, 12f, true);

            RegisterInteriorZone(interiorsRoot, name, center + new Vector3(0, h * 0.5f, 0), new Vector3(w - 0.3f, h, d - 0.3f), RoofMaterialType.Concrete, 0.74f, 1300f, false);
        }

        static void BuildRailwayAndOverpass(Transform parent, Transform scriptedRoot, DistrictDirector director, DistrictLighting lighting)
        {
            var railMat = mats.Solid("Mat_RailSteel", new Color(0.32f, 0.34f, 0.36f), 0.65f, 0.88f);
            var tieMat = mats.Surface("wood_crates", new Vector2(1, 1), new Color(0.45f, 0.38f, 0.30f));
            var hazardYellow = mats.Solid("Mat_HazardYellow", DistrictPalette.TrainYellow, 0.48f, 0.25f);
            var hazardRed = mats.Solid("Mat_HazardRed", DistrictPalette.SignalRed, 0.45f, 0.2f);
            var ironMat = mats.Solid("Mat_OverpassIron", new Color(0.20f, 0.23f, 0.26f), 0.45f, 0.72f);

            // Twin tracks running north-south along x = -94
            foreach (float rx in new[] { -95.2f, -92.8f })
                Box("Steel_Rail", new Vector3(rx, 0.08f, -30f), new Vector3(0.14f, 0.14f, 340f), railMat, parent, false);
            for (float z = -195f; z <= 135f; z += 1.9f)
                Box("Wood_Tie", new Vector3(-94f, 0.02f, z), new Vector3(4.2f, 0.05f, 0.28f), tieMat, parent, false);

            // Crossing guard booth, retaining wall, keeper's tea glass on sill & Arabic hazard sign facing West!
            var booth = Group("CrossingBooth", parent);
            booth.position = new Vector3(-101f, 0f, -106.5f);
            Box("Walls", new Vector3(0, 1.35f, 0), new Vector3(2.8f, 2.7f, 2.8f), mats.Surface("plaster_worn_teal", new Vector2(1, 1)), booth, true);
            Box("BoothBaseTrim", new Vector3(0, 0.14f, 0), new Vector3(2.92f, 0.28f, 2.92f), mats.Surface("concrete_industrial", new Vector2(1, 1)), booth, false);
            Box("BoothWinFrame", new Vector3(0, 1.48f, -1.42f), new Vector3(1.52f, 0.88f, 0.10f), ironMat, booth, false);
            Box("BoothWinGlow", new Vector3(0, 1.48f, -1.45f), new Vector3(1.36f, 0.72f, 0.04f), mats.EmissiveMat("Mat_BoothAmber", new Color(1.0f, 0.76f, 0.42f), 0.9f), booth, false);
            Box("Sill", new Vector3(0, 1.05f, -1.52f), new Vector3(1.6f, 0.12f, 0.34f), mats.Surface("wood_crates", new Vector2(1, 1)), booth, false);
            // Tiny amber Egyptian tea glass on the keeper's lit sill
            MeshObj("TeaGlass", meshes["Cylinder12"], new Vector3(0.32f, 1.18f, -1.55f), booth, mats.EmissiveMat("Mat_TeaAmber", new Color(0.85f, 0.38f, 0.08f), 0.7f), new Vector3(0.09f, 0.13f, 0.09f));
            MeshObj("TeaSaucer", meshes["Cylinder12"], new Vector3(0.32f, 1.12f, -1.55f), booth, mats.Solid("Mat_Saucer", new Color(0.75f, 0.74f, 0.70f), 0.6f), new Vector3(0.16f, 0.02f, 0.16f));
            Box("Roof", new Vector3(0, 2.8f, 0), new Vector3(3.3f, 0.22f, 3.3f), mats.Surface("corrugated_roof_soft", new Vector2(2, 2)), booth, true);
            AddWarmLamp(booth, new Vector3(0, 2.3f, -1.75f), DistrictPalette.WarmTungsten, 14f, 11f, true);
            PlaceSign(parent, "Sign_Crossing", new Vector3(-100.5f, 3.1f, -121.8f), Quaternion.Euler(0, 90, 0), 3.6f, 1.35f, "sign_crossing");
            // Low trackside retaining walls keeping sightline clear north of crossing
            Box("RailWallW", new Vector3(-99.5f, 0.65f, -72f), new Vector3(0.45f, 1.3f, 52f), mats.Surface("concrete_unfinished", new Vector2(8, 1)), parent, true);
            Box("RailWallE", new Vector3(-88.5f, 0.65f, -72f), new Vector3(0.45f, 1.3f, 52f), mats.Surface("concrete_unfinished", new Vector2(8, 1)), parent, true);

            // Animated railway crossing barrier arms (pivot at posts)
            var postS = new GameObject("BarrierPostSouth").transform;
            postS.SetParent(scriptedRoot, false);
            postS.position = new Vector3(-97.8f, 1.05f, -121.5f);
            Box("Post", new Vector3(0, -0.52f, 0), new Vector3(0.28f, 1.15f, 0.28f), ironMat, postS, true);
            var armS = new GameObject("BarrierArmSouth").transform;
            armS.SetParent(postS, false);
            Box("Steel_Arm", new Vector3(3.8f, 0, 0), new Vector3(7.6f, 0.16f, 0.12f), hazardYellow, armS, false);
            Box("RedBand", new Vector3(2.2f, 0, 0.01f), new Vector3(1.2f, 0.17f, 0.13f), hazardRed, armS, false);
            Box("RedBand2", new Vector3(5.2f, 0, 0.01f), new Vector3(1.2f, 0.17f, 0.13f), hazardRed, armS, false);
            director.crossingBarrierSouth = armS;

            var postN = new GameObject("BarrierPostNorth").transform;
            postN.SetParent(scriptedRoot, false);
            postN.position = new Vector3(-90.2f, 1.05f, -108.5f);
            Box("Post", new Vector3(0, -0.52f, 0), new Vector3(0.28f, 1.15f, 0.28f), ironMat, postN, true);
            var armN = new GameObject("BarrierArmNorth").transform;
            armN.SetParent(postN, false);
            Box("Steel_Arm", new Vector3(-3.8f, 0, 0), new Vector3(7.6f, 0.16f, 0.12f), hazardYellow, armN, false);
            Box("RedBand", new Vector3(-2.2f, 0, 0.01f), new Vector3(1.2f, 0.17f, 0.13f), hazardRed, armN, false);
            Box("RedBand2", new Vector3(-5.2f, 0, 0.01f), new Vector3(1.2f, 0.17f, 0.13f), hazardRed, armN, false);
            director.crossingBarrierNorth = armN;

            // Green/Red Railway signal mast (clearly visible from passenger window!)
            var sigMast = Group("RailwaySignal", parent);
            sigMast.position = new Vector3(-90.5f, 0f, -122.0f);
            Box("Mast", new Vector3(0, 2.75f, 0), new Vector3(0.18f, 5.5f, 0.18f), ironMat, sigMast, false);
            Box("Head", new Vector3(0, 5.2f, 0), new Vector3(0.45f, 1.1f, 0.35f), ironMat, sigMast, false);
            Box("GreenLens", new Vector3(-0.24f, 4.95f, 0), new Vector3(0.06f, 0.28f, 0.28f), mats.SignalGreenMat, sigMast, false);
            Box("RedLens", new Vector3(-0.24f, 5.45f, 0), new Vector3(0.06f, 0.28f, 0.28f), mats.SignalRedMat, sigMast, false);

            var gLight = new GameObject("SignalGreenLight").AddComponent<Light>();
            gLight.transform.SetParent(sigMast, false);
            gLight.transform.localPosition = new Vector3(-0.6f, 4.95f, 0f);
            gLight.type = LightType.Point; gLight.color = DistrictPalette.SignalGreen; gLight.range = 14f; gLight.intensity = 9f;
            var rLight = new GameObject("SignalRedLight").AddComponent<Light>();
            rLight.transform.SetParent(sigMast, false);
            rLight.transform.localPosition = new Vector3(-0.6f, 5.45f, 0f);
            rLight.type = LightType.Point; rLight.color = DistrictPalette.SignalRed; rLight.range = 14f; rLight.intensity = 10f; rLight.enabled = false;
            lighting.signalGreenMat = mats.SignalGreenMat;
            lighting.signalRedMat = mats.SignalRedMat;
            lighting.signalGreenLight = gLight;
            lighting.signalRedLight = rLight;

            // Alternating crossing warning lamps
            for (int i = 0; i < 2; i++)
            {
                var wl = new GameObject($"CrossingWarn_{i}").AddComponent<Light>();
                wl.transform.SetParent(i == 0 ? postS : postN, false);
                wl.transform.localPosition = new Vector3(0f, 0.85f, i == 0 ? -0.4f : 0.4f);
                wl.type = LightType.Point; wl.color = DistrictPalette.SignalRed; wl.range = 14f; wl.intensity = 0f; wl.enabled = false;
                crossingWarnLights.Add(wl);
            }

            // Iconic steel truss pedestrian/utility overpass spanning Boulevard at x=-56 (6.2m clear!) with diagonal bracing
            var op = Group("Steel_RailOverpass", parent);
            op.position = new Vector3(-56f, 0f, -115f);
            Box("Steel_Deck", new Vector3(0, 6.4f, 0), new Vector3(3.2f, 0.45f, 16.5f), ironMat, op, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Steel_Pier", new Vector3(0, 3.2f, side * 7.8f), new Vector3(2.8f, 6.4f, 1.2f), mats.Surface("concrete_industrial", new Vector2(1, 2)), op, true);
                Box("Steel_TopBeam", new Vector3(side * 1.45f, 8.6f, 0), new Vector3(0.22f, 0.25f, 16.5f), ironMat, op, false);
                for (float pz = -7.5f; pz <= 7.5f; pz += 3.0f)
                {
                    Box("Steel_Strut", new Vector3(side * 1.45f, 7.5f, pz), new Vector3(0.18f, 2.2f, 0.18f), ironMat, op, false);
                    if (pz < 7.0f)
                    {
                        var diag = Box("Steel_Diag", new Vector3(side * 1.45f, 7.5f, pz + 1.5f), new Vector3(0.12f, 3.2f, 0.12f), ironMat, op, false);
                        diag.localRotation = Quaternion.Euler(48f, 0f, 0f);
                    }
                }
            }
            AddWarmLamp(op, new Vector3(0f, 5.9f, 0f), DistrictPalette.FluorescentCool, 16f, 18f, true);

            // Scripted yellow Egyptian National Railways (ENR) train
            var train = Group("YellowENRTrain", scriptedRoot);
            var trainMat = mats.Surface("train_livery", new Vector2(1, 1), null, 0.5f);
            var trainDark = mats.Solid("Mat_TrainDark", DistrictPalette.TrainGrey, 0.4f, 0.6f);
            var winLit = mats.EmissiveMat("Mat_TrainWinLit", new Color(1.0f, 0.80f, 0.48f), 1.9f);

            // Lead diesel locomotive
            MeshObj("Steel_Loco", meshes["LocoBody"], Vector3.zero, train, trainMat);
            AddWarmLamp(train, new Vector3(0, 3.1f, 7.6f), DistrictPalette.HeadlightWarm, 38f, 28f, false);
            // 4 passenger/freight wagons trailing south
            for (int w = 1; w <= 4; w++)
            {
                float wz = -w * 16.2f;
                Box("Steel_Wagon", new Vector3(0, 2.35f, wz), new Vector3(2.85f, 3.1f, 14.8f), trainMat, train, false);
                Box("Steel_Bogie", new Vector3(0, 0.55f, wz), new Vector3(2.2f, 0.7f, 12.6f), trainDark, train, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = -2; k <= 2; k++)
                        Box("WagonWindow", new Vector3(side * 1.44f, 2.75f, wz + k * 2.5f), new Vector3(0.05f, 0.85f, 1.4f), winLit, train, false);
                }
            }
            train.position = new Vector3(-94f, 0.18f, -115f);
            train.gameObject.SetActive(false);
            director.yellowTrain = train;
        }

        static void BuildWaterTower(Transform parent, Vector3 pos)
        {
            var g = Group("ElMarsaWaterTower", parent);
            g.position = pos;
            var concrete = mats.Surface("concrete_industrial", new Vector2(2, 4));
            var tankMat = mats.Surface("plaster_cream", new Vector2(3, 1.5f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                Vector3 leg = Quaternion.Euler(0, a, 0) * Vector3.forward * 4.2f;
                Box("Leg", leg + Vector3.up * 9f, new Vector3(0.95f, 18f, 0.95f), concrete, g, true);
            }
            Box("BraceLow", new Vector3(0, 6f, 0), new Vector3(6.6f, 0.5f, 6.6f), concrete, g, false);
            Box("BraceMid", new Vector3(0, 12f, 0), new Vector3(6.6f, 0.5f, 6.6f), concrete, g, false);
            MeshObj("TankDrum", meshes["Cylinder12"], new Vector3(0, 20.5f, 0), g, tankMat, new Vector3(8.5f, 6.2f, 8.5f));
            MeshObj("TankCap", meshes["Cone12"], new Vector3(0, 24.7f, 0), g, mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron), new Vector3(9.2f, 2.4f, 9.2f));
            AddWarmLamp(g, new Vector3(0, 26.2f, 0), DistrictPalette.SignalRed, 22f, 8f, false);
        }

        static void BuildTextileMill(Transform parent, Transform interiorsRoot)
        {
            var mill = Group("NileTextileMill", parent);
            var brick = mats.Surface("redbrick_raw", new Vector2(5, 2));
            var factoryGlass = mats.Surface("facade_factory_glass", new Vector2(4, 2), null, 0.5f, 0.5f, 0.2f, 1.15f);
            var roofMat = mats.Surface("corrugated_roof_soft", new Vector2(4, 3));
            var floorMat = mats.Surface("concrete_industrial", new Vector2(6, 6));
            var steelGrate = mats.Surface("catwalk_grate", new Vector2(4, 14), null, 0.8f);
            var ironMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.72f);
            var fabricMat = mats.Surface("fabric_bolt", new Vector2(2, 2));
            var barrelBlue = mats.Solid("Mat_BarrelBlue", DistrictPalette.BarrelBlue, 0.45f, 0.35f);
            var barrelRust = mats.Solid("Mat_BarrelRust", DistrictPalette.BarrelRust, 0.30f, 0.20f);

            // Hall spans x=-18..28 (46m), z=-42..-2 (40m), height 9.5m
            Box("Floor", new Vector3(5f, 0.04f, -22f), new Vector3(46f, 0.08f, 40f), floorMat, mill, true);
            // West wall (solid w/ high glass clerestory)
            Box("WestWall", new Vector3(-18f, 4.75f, -22f), new Vector3(0.5f, 9.5f, 40f), brick, mill, true);
            Box("WestGlass", new Vector3(-17.65f, 6.8f, -22f), new Vector3(0.15f, 3.2f, 34f), factoryGlass, mill, false);
            // East wall with pryable shortcut opening around z=-24
            Box("EastWallS", new Vector3(28f, 4.75f, -34.5f), new Vector3(0.5f, 9.5f, 15f), brick, mill, true);
            Box("EastWallN", new Vector3(28f, 4.75f, -11.5f), new Vector3(0.5f, 9.5f, 19f), brick, mill, true);
            Box("EastWallTop", new Vector3(28f, 6.6f, -24f), new Vector3(0.5f, 5.8f, 6f), brick, mill, true);
            // Non-blocking crowbar-pryable eastern side door (hinged collider rotates 85 deg)
            var pryGate = new GameObject("Pry_MillSideGate").transform;
            pryGate.SetParent(mill, false);
            pryGate.position = new Vector3(28f, 0f, -27f);
            var pDoor = Box("Steel_GatePanel", new Vector3(0, 1.8f, 3f), new Vector3(0.14f, 3.6f, 6f), mats.Surface("shutter_rust", new Vector2(1, 1)), pryGate, false);
            var pCol = pryGate.gameObject.AddComponent<BoxCollider>();
            pCol.center = new Vector3(0, 1.8f, 3f); pCol.size = new Vector3(0.24f, 3.6f, 5.9f);

            // South wall with WIDE 9m open gate centered at x=5 (Mill anchor at (5,0,-47))
            Box("SouthWallW", new Vector3(-9.5f, 4.75f, -42f), new Vector3(17f, 9.5f, 0.5f), brick, mill, true);
            Box("SouthWallE", new Vector3(19.5f, 4.75f, -42f), new Vector3(17f, 9.5f, 0.5f), brick, mill, true);
            Box("SouthGateLintel", new Vector3(5f, 7.2f, -42f), new Vector3(12f, 4.6f, 0.5f), brick, mill, true);
            // Sign_Mill framed above opening with architectural pilasters, bay numbers (1-3) & working shift beacon
            Box("MillPilasterW", new Vector3(-1.3f, 4.75f, -42.32f), new Vector3(0.6f, 9.5f, 0.45f), mats.Surface("concrete_industrial", new Vector2(1, 3)), mill, false);
            Box("MillPilasterE", new Vector3(11.3f, 4.75f, -42.32f), new Vector3(0.6f, 9.5f, 0.45f), mats.Surface("concrete_industrial", new Vector2(1, 3)), mill, false);
            Box("MillSignBacker", new Vector3(5f, 5.45f, -42.34f), new Vector3(7.4f, 1.85f, 0.14f), ironMat, mill, false);
            PlaceSign(mill, "Sign_Mill", new Vector3(5f, 5.45f, -42.44f), Quaternion.identity, 7.0f, 1.65f, "sign_mill");
            PlaceSign(mill, "Sign_MillShift", new Vector3(-2.6f, 2.3f, -42.32f), Quaternion.identity, 2.2f, 1.0f, "sign_mill_shift");
            AddWarmLamp(mill, new Vector3(-2.6f, 3.1f, -43.0f), DistrictPalette.WarmTungsten, 10f, 5.5f, true);
            PlaceSign(mill, "Sign_MillBay1", new Vector3(-10.5f, 3.2f, -42.32f), Quaternion.identity, 2.2f, 1.1f, "sign_mill_bay1");
            PlaceSign(mill, "Sign_MillBay2", new Vector3(14.5f, 3.2f, -42.32f), Quaternion.identity, 2.2f, 1.1f, "sign_mill_bay2");
            PlaceSign(mill, "Sign_MillBay3", new Vector3(22.5f, 3.2f, -42.32f), Quaternion.identity, 2.2f, 1.1f, "sign_mill_bay3");
            Box("MillShiftBeacon", new Vector3(5f, 6.7f, -42.55f), new Vector3(0.36f, 0.36f, 0.28f), mats.BulbAmberMat, mill, false);
            Box("Steel_TimecardRack", new Vector3(11.2f, 1.45f, -42.35f), new Vector3(0.75f, 1.2f, 0.14f), ironMat, mill, false);

            // District-wide vertical landmark: 28m tapered brick smokestack with iron bands & steam plume
            var stack = Group("MillSmokestack", mill);
            stack.position = new Vector3(31f, 0f, -40f);
            Box("StackBase", new Vector3(0, 2.2f, 0), new Vector3(4.2f, 4.4f, 4.2f), brick, stack, true);
            MeshObj("StackLower", meshes["Cylinder12"], new Vector3(0, 9.5f, 0), stack, brick, new Vector3(3.1f, 11f, 3.1f));
            MeshObj("StackUpper", meshes["Cylinder12"], new Vector3(0, 20.5f, 0), stack, brick, new Vector3(2.3f, 13f, 2.3f));
            foreach (float ry in new[] { 10f, 16f, 22f, 26.8f })
                MeshObj("StackIronBand", meshes["Cylinder12"], new Vector3(0, ry, 0), stack, ironMat, new Vector3(ry > 15f ? 2.45f : 3.25f, 0.25f, ry > 15f ? 2.45f : 3.25f));
            AddWarmLamp(stack, new Vector3(0, 28.2f, 0), DistrictPalette.SignalRed, 26f, 12f, false);
            steamPlumes.Add(CreateSteamPlume(stack, new Vector3(0, 27.6f, 0)));

            // North wall with WIDE 10m open exit toward Bonded Yard
            Box("NorthWallW", new Vector3(-9.5f, 4.75f, -2f), new Vector3(17f, 9.5f, 0.5f), brick, mill, true);
            Box("NorthWallE", new Vector3(19.5f, 4.75f, -2f), new Vector3(17f, 9.5f, 0.5f), brick, mill, true);
            Box("NorthGateLintel", new Vector3(5f, 7.2f, -2f), new Vector3(12f, 4.6f, 0.5f), brick, mill, true);

            // Sawtooth corrugated steel roof ridges (leaving sky silhouettes!) + visibly repaired galvanized patch plates
            var patchMat = mats.Solid("Mat_RoofPatchGalv", new Color(0.56f, 0.59f, 0.61f), 0.42f, 0.62f);
            for (int r = 0; r < 4; r++)
            {
                float rz = -37f + r * 10f;
                Box("Steel_SawRoof", new Vector3(5f, 9.8f, rz), new Vector3(47f, 0.25f, 8.8f), roofMat, mill, true).localRotation = Quaternion.Euler(14f, 0, 0);
                Box("SawGlass", new Vector3(5f, 10.6f, rz - 4.0f), new Vector3(44f, 1.8f, 0.14f), factoryGlass, mill, false);
                if (r == 0 || r == 2)
                    Box("Steel_RoofPatch", new Vector3(r == 0 ? -6.5f : 14.0f, 10.02f, rz - 0.6f), new Vector3(5.8f, 0.08f, 4.2f), patchMat, mill, false).localRotation = Quaternion.Euler(14f, 0, 0);
            }

            // Accessible Level 2: Elevated Steel Catwalk (y=3.8m) along west interior with two walkable stairs!
            Box("Steel_Catwalk", new Vector3(-11.5f, 3.8f, -22f), new Vector3(3.4f, 0.16f, 26f), steelGrate, mill, true);
            Box("Steel_CatRail", new Vector3(-9.9f, 4.4f, -22f), new Vector3(0.08f, 1.1f, 26f), ironMat, mill, false);
            BuildStairs(mill, "Steel_MillStairS", new Vector3(-11.5f, 0f, -39f), new Vector3(-11.5f, 3.8f, -34.5f), 2.8f, steelGrate);
            BuildStairs(mill, "Steel_MillStairN", new Vector3(-11.5f, 0f, -5f), new Vector3(-11.5f, 3.8f, -9.5f), 2.8f, steelGrate);

            // Industrial Textile Looms (open A-frame steel legs, rollers, fabric bolts & overhead drive shaft)
            var shaftMat = mats.Solid("Mat_DriveSteel", new Color(0.46f, 0.48f, 0.50f), 0.62f, 0.85f);
            var cottonMat = mats.Solid("Mat_CottonBale", new Color(0.76f, 0.74f, 0.68f), 0.08f);
            var boltBlue = mats.Solid("Mat_BoltIndigo", new Color(0.22f, 0.34f, 0.48f), 0.16f);
            for (int row = 0; row < 2; row++)
            {
                float lx = row == 0 ? -4.5f : 14.5f;
                // Overhead line-shaft running north-south above loom row
                MeshObj("Steel_DriveShaft", meshes["Cylinder12"], new Vector3(lx, 5.4f, -22f), mill, shaftMat, new Vector3(0.18f, 28f, 0.18f), false, Quaternion.Euler(90f, 0f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    float lz = -34f + i * 7.8f;
                    var loom = Group($"Loom_{row}_{i}", mill);
                    loom.position = new Vector3(lx, 0f, lz);
                    Box("Steel_LegL", new Vector3(-1.65f, 1.0f, 0), new Vector3(0.28f, 2.0f, 2.4f), shaftMat, loom, true);
                    Box("Steel_LegR", new Vector3(1.65f, 1.0f, 0), new Vector3(0.28f, 2.0f, 2.4f), shaftMat, loom, true);
                    Box("Steel_CrossBeam", new Vector3(0, 1.78f, 0), new Vector3(3.6f, 0.34f, 2.2f), ironMat, loom, false);
                    Box("Steel_Bed", new Vector3(0, 0.92f, 0), new Vector3(3.4f, 0.42f, 2.2f), ironMat, loom, true);
                    Box("FabricBolt", new Vector3(0, 1.32f, 0), new Vector3(3.0f, 0.56f, 1.5f), (i + row) % 2 == 0 ? fabricMat : boltBlue, loom, false);
                    Box("Steel_Belt", new Vector3(0, 3.65f, 0), new Vector3(0.10f, 3.5f, 0.22f), mats.Solid("Mat_WireBlack", new Color(0.10f, 0.10f, 0.11f)), loom, false);
                }
            }
            // Cotton bales & thread waste bin near loading office
            Box("CottonBaleA", new Vector3(21f, 0.58f, -24f), new Vector3(1.5f, 1.15f, 1.1f), cottonMat, mill, true);
            Box("CottonBaleB", new Vector3(22.8f, 0.58f, -24.2f), new Vector3(1.4f, 1.15f, 1.1f), cottonMat, mill, true);
            Box("Steel_LockerRow", new Vector3(24.5f, 0.95f, -34f), new Vector3(0.55f, 1.9f, 4.2f), mats.Solid("Mat_LockerSlate", new Color(0.32f, 0.40f, 0.42f), 0.35f, 0.5f), mill, true);

            // Stacked dye barrels & steam plumes
            for (int b = 0; b < 10; b++)
            {
                float bx = b < 5 ? -15f + (b % 2) * 1.1f : 22f + (b % 2) * 1.1f;
                float bz = -36f + (b % 5) * 4.5f;
                MeshObj("Steel_DyeBarrel", meshes["Cylinder12"], new Vector3(bx, 0.55f, bz), mill, b % 2 == 0 ? barrelBlue : barrelRust, new Vector3(0.75f, 1.1f, 0.75f), true);
            }
            steamPlumes.Add(CreateSteamPlume(mill, new Vector3(-2f, 2.5f, -26f)));
            steamPlumes.Add(CreateSteamPlume(mill, new Vector3(12f, 2.6f, -15f)));

            // Enterable Lit Loading Office inside Mill SE corner
            var office = Group("MillLoadingOffice", mill);
            office.position = new Vector3(21f, 0f, -35.5f);
            Box("BackWall", new Vector3(0, 1.6f, 3.2f), new Vector3(8f, 3.2f, 0.25f), mats.Surface("plaster_cream", new Vector2(2, 1)), office, true);
            Box("LeftWall", new Vector3(-4f, 1.6f, 0), new Vector3(0.25f, 3.2f, 6.4f), mats.Surface("plaster_cream", new Vector2(2, 1)), office, true);
            Box("Roof", new Vector3(0, 3.2f, 0), new Vector3(8.2f, 0.22f, 6.6f), roofMat, office, true);
            Box("Wood_Desk", new Vector3(0, 0.44f, 1.8f), new Vector3(2.4f, 0.88f, 1.1f), mats.Surface("wood_crates", new Vector2(1, 1)), office, true);
            PlaceSign(office, "Manifest", new Vector3(-3.8f, 1.7f, 0.5f), Quaternion.Euler(0, 90, 0), 0.55f, 0.82f, "sign_manifest");
            AddWarmLamp(office, new Vector3(0, 2.85f, 0.2f), DistrictPalette.WarmTungsten, 15f, 16f, true);

            // Overhead warm industrial pendant lights inside main hall (lifted for readable looms)
            AddWarmLamp(mill, new Vector3(5f, 7.2f, -34f), DistrictPalette.SodiumAmber, 36f, 64f, true);
            AddWarmLamp(mill, new Vector3(5f, 7.2f, -20f), DistrictPalette.SodiumAmber, 38f, 68f, true);
            AddWarmLamp(mill, new Vector3(5f, 7.2f, -8f), DistrictPalette.SodiumAmber, 36f, 62f, true);
            AddWarmLamp(mill, new Vector3(-11f, 6.2f, -22f), DistrictPalette.FluorescentCool, 26f, 34f, true);
            AddWarmLamp(mill, new Vector3(5f, 5.2f, -45f), DistrictPalette.WarmTungsten, 24f, 38f, true);

            RegisterInteriorZone(interiorsRoot, "TextileMill", new Vector3(5f, 4.7f, -22f), new Vector3(45f, 9.4f, 39f), RoofMaterialType.SheetMetal, 0.58f, 2400f, false);
        }

        static void BuildProduceMarket(Transform parent, Transform interiorsRoot)
        {
            var market = Group("WholesaleProduceMarket", parent);
            var woodMat = mats.Surface("wood_crates", new Vector2(2, 1));
            var slatCrateMat = mats.Surface("wood_slat_crate", new Vector2(1, 1));
            var terrazzoMat = mats.Surface("market_terrazzo", new Vector2(4, 2));
            var roofMat = mats.Surface("corrugated_roof_soft", new Vector2(4, 3));
            var plasterOchre = mats.Surface("plaster_ochre", new Vector2(2, 1.5f));
            var plasterTeal = mats.Surface("plaster_worn_teal", new Vector2(2, 1));
            var plasterCream = mats.Surface("plaster_cream", new Vector2(2, 1.5f));
            var dadoTealMat = mats.Solid("Mat_DadoTeal", new Color(0.18f, 0.34f, 0.33f), 0.28f, 0.05f);
            var brick = mats.Surface("redbrick_raw", new Vector2(2, 1.5f));
            var shutterRust = mats.Surface("shutter_rust", new Vector2(1, 1));
            var awningBlue = mats.Solid("Mat_CanopyBlue", DistrictPalette.CanopyBlue, 0.22f);
            var awningBurg = mats.Solid("Mat_CanopyBurg", DistrictPalette.CanopyBurgundy, 0.22f);
            var awningOchre = mats.Solid("Mat_CanopyOchre", DistrictPalette.CanopyOchre, 0.22f);
            var jugBlue = mats.Solid("Mat_WaterJugBlue", new Color(0.24f, 0.50f, 0.68f), 0.52f, 0.05f);
            var produceMats = new[]
            {
                mats.Solid("Mat_ProduceOrange", DistrictPalette.CrateProduceOrange, 0.35f),
                mats.Solid("Mat_ProduceGreen", DistrictPalette.CrateProduceGreen, 0.32f),
                mats.Solid("Mat_ProduceRed", DistrictPalette.CrateProduceRed, 0.38f)
            };
            var darkIron = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron);

            // =========================================================================
            // 1. COMPRESSED SHADE APPROACH (z=-52..-42) -> framing Market entrance!
            //    Keep x=-118..-102 100% Coach-clear (LoopMarketService runs at x=-110)
            // =========================================================================
            Box("Steel_ShadeArchBeam", new Vector3(-110f, 5.15f, -47f), new Vector3(26f, 0.32f, 9.6f), roofMat, market, false);
            Box("Steel_ShadePostW1", new Vector3(-122.6f, 2.58f, -51.4f), new Vector3(0.30f, 5.16f, 0.30f), darkIron, market, true);
            Box("Steel_ShadePostW2", new Vector3(-122.6f, 2.58f, -42.6f), new Vector3(0.30f, 5.16f, 0.30f), darkIron, market, true);
            Box("Steel_ShadePostE1", new Vector3(-97.4f, 2.58f, -51.4f), new Vector3(0.30f, 5.16f, 0.30f), darkIron, market, true);
            Box("Steel_ShadePostE2", new Vector3(-97.4f, 2.58f, -42.6f), new Vector3(0.30f, 5.16f, 0.30f), darkIron, market, true);
            PlaceSign(market, "Sign_MarketApproach", new Vector3(-110f, 5.65f, -51.9f), Quaternion.identity, 7.2f, 1.8f, "sign_market");
            PlaceSign(market, "Sign_NoUnloadApproach", new Vector3(-100.8f, 2.2f, -51.6f), Quaternion.identity, 1.6f, 0.8f, "sign_no_unload");
            AddWarmLamp(market, new Vector3(-110f, 4.65f, -47f), DistrictPalette.WarmTungsten, 24f, 34f, true);
            RegisterInteriorZone(interiorsRoot, "MarketApproachShade", new Vector3(-110f, 2.6f, -47f), new Vector3(25f, 5.0f, 9.6f), RoofMaterialType.SheetMetal, 0.42f, 3100f, true);

            // =========================================================================
            // 2. CONTINUOUS INTERIOR A: MarketGrocer (بقالة أبو كريم للجملة)
            //    x=-134..-124 (10m W), z=-42..-28 (14m D), h=3.8m — Front + Back Store!
            //    Enter South (z=-42) -> Main shop -> Archway (z=-34) -> Back store -> Delivery Yard (z=-28)
            // =========================================================================
            var mg = Group("MarketGrocer", market);
            mg.position = new Vector3(-129f, 0f, -35f);
            Box("Floor", new Vector3(0, 0.04f, 0), new Vector3(10f, 0.08f, 14f), terrazzoMat, mg, true);
            Box("Roof", new Vector3(0, 3.8f, 0), new Vector3(10.6f, 0.28f, 14.6f), mats.Surface("concrete_industrial", new Vector2(3, 3)), mg, true);
            Box("WestWall", new Vector3(-5f, 1.9f, 0), new Vector3(0.32f, 3.8f, 14f), plasterTeal, mg, true);
            Box("EastWall", new Vector3(5f, 1.9f, 0), new Vector3(0.32f, 3.8f, 14f), plasterTeal, mg, true);
            // South front wall with 3.0m wide open doorway jamb + threshold + 3D teal dado wainscot + angled door leaf
            Box("FrontW", new Vector3(-3.25f, 1.9f, -7f), new Vector3(3.5f, 3.8f, 0.34f), plasterCream, mg, true);
            Box("FrontE", new Vector3(3.25f, 1.9f, -7f), new Vector3(3.5f, 3.8f, 0.34f), plasterCream, mg, true);
            Box("FrontDadoW", new Vector3(-3.25f, 0.68f, -7.19f), new Vector3(3.5f, 1.36f, 0.04f), dadoTealMat, mg, false);
            Box("FrontDadoE", new Vector3(3.25f, 0.68f, -7.19f), new Vector3(3.5f, 1.36f, 0.04f), dadoTealMat, mg, false);
            Box("FrontLintel", new Vector3(0, 3.25f, -7f), new Vector3(3.0f, 1.1f, 0.34f), plasterCream, mg, true);
            Box("FrontThreshold", new Vector3(0, 0.07f, -7f), new Vector3(3.2f, 0.06f, 0.56f), mats.Surface("concrete_industrial", new Vector2(1, 1)), mg, false);
            Box("Wood_OpenDoorF", new Vector3(-1.35f, 1.32f, -6.55f), new Vector3(0.08f, 2.55f, 0.92f), woodMat, mg, false).localRotation = Quaternion.Euler(0, 22f, 0);
            Box("FrontAwning", new Vector3(0, 2.92f, -8.0f), new Vector3(5.8f, 0.12f, 2.2f), awningBurg, mg, false).localRotation = Quaternion.Euler(-14f, 0, 0);
            PlaceSign(mg, "Sign_MarketGrocer", new Vector3(0, 4.48f, -7.44f), Quaternion.identity, 5.8f, 1.45f, "sign_grocer_wholesale");
            PlaceSign(mg, "Sign_MarketPrices", new Vector3(3.1f, 1.85f, -7.24f), Quaternion.identity, 1.45f, 1.08f, "sign_market_prices");

            // Interior partition separating Shop (south) & Back Store (north) with 2.8m wide archway
            Box("PartW", new Vector3(-3.2f, 1.9f, 1f), new Vector3(3.6f, 3.8f, 0.24f), plasterCream, mg, true);
            Box("PartE", new Vector3(3.2f, 1.9f, 1f), new Vector3(3.6f, 3.8f, 0.24f), plasterCream, mg, true);
            Box("PartDadoW", new Vector3(-3.2f, 0.65f, 0.86f), new Vector3(3.6f, 1.3f, 0.04f), dadoTealMat, mg, false);
            Box("PartDadoE", new Vector3(3.2f, 0.65f, 0.86f), new Vector3(3.6f, 1.3f, 0.04f), dadoTealMat, mg, false);
            Box("PartLintel", new Vector3(0, 3.25f, 1f), new Vector3(2.8f, 1.1f, 0.24f), plasterCream, mg, true);
            // North back-store doorway opening directly into the Open Delivery Yard (z=-28)
            Box("BackW", new Vector3(-3.25f, 1.9f, 7f), new Vector3(3.5f, 3.8f, 0.34f), plasterCream, mg, true);
            Box("BackE", new Vector3(3.25f, 1.9f, 7f), new Vector3(3.5f, 3.8f, 0.34f), plasterCream, mg, true);
            Box("BackDadoW", new Vector3(-3.25f, 0.65f, 6.81f), new Vector3(3.5f, 1.3f, 0.04f), dadoTealMat, mg, false);
            Box("BackDadoE", new Vector3(3.25f, 0.65f, 6.81f), new Vector3(3.5f, 1.3f, 0.04f), dadoTealMat, mg, false);
            Box("BackLintel", new Vector3(0, 3.25f, 7f), new Vector3(3.0f, 1.1f, 0.34f), plasterCream, mg, true);
            Box("BackThreshold", new Vector3(0, 0.07f, 7f), new Vector3(3.2f, 0.06f, 0.56f), mats.Surface("concrete_industrial", new Vector2(1, 1)), mg, false);
            // Shop props: counter, old 2006 landline + handset, stacked crates, bread board, oil jugs, broom, delivery receipt
            Box("Wood_ShopCounter", new Vector3(-2.6f, 0.50f, -2.5f), new Vector3(3.2f, 1.0f, 0.78f), woodMat, mg, true);
            Box("LandlinePhone", new Vector3(-1.8f, 1.06f, -2.45f), new Vector3(0.24f, 0.11f, 0.20f), mats.Solid("Mat_DashDark", new Color(0.12f, 0.12f, 0.13f)), mg, false);
            Box("LandlineHandset", new Vector3(-1.8f, 1.13f, -2.45f), new Vector3(0.26f, 0.045f, 0.065f), mats.Solid("Mat_DashDark", new Color(0.12f, 0.12f, 0.13f)), mg, false);
            Box("DeliveryReceipt", new Vector3(-2.7f, 1.015f, -2.5f), new Vector3(0.24f, 0.01f, 0.32f), mats.Solid("Mat_Newspaper", new Color(0.84f, 0.80f, 0.70f)), mg, false);
            Box("Wood_BackCrateA", new Vector3(3.1f, 0.45f, 4.0f), new Vector3(1.5f, 0.9f, 1.2f), slatCrateMat, mg, true);
            Box("Wood_BackCrateB", new Vector3(3.1f, 1.22f, 4.0f), new Vector3(1.2f, 0.65f, 1.0f), slatCrateMat, mg, false);
            Box("Wood_BreadBoard", new Vector3(3.2f, 0.55f, -3.5f), new Vector3(1.3f, 1.1f, 1.8f), woodMat, mg, true);
            MeshObj("WaterJugA", meshes["Cylinder12"], new Vector3(3.8f, 0.32f, -1.2f), mg, jugBlue, new Vector3(0.32f, 0.56f, 0.32f));
            Box("BroomHandle", new Vector3(-4.5f, 0.72f, 5.4f), new Vector3(0.05f, 1.4f, 0.05f), woodMat, mg, false).localRotation = Quaternion.Euler(0, 0, -10f);
            Box("BroomBristle", new Vector3(-4.38f, 0.12f, 5.4f), new Vector3(0.28f, 0.20f, 0.10f), awningOchre, mg, false);
            PlaceSign(mg, "Calendar_Grocer", new Vector3(4.8f, 1.75f, -3.0f), Quaternion.Euler(0, 90, 0), 0.62f, 0.94f, "sign_calendar");
            // Uneven upper apartment balcony raised CLEAR above Sign_MarketGrocer!
            Box("UpperGrocerWall", new Vector3(-0.6f, 6.2f, -0.8f), new Vector3(8.8f, 3.6f, 10.6f), plasterCream, mg, false);
            Box("UpperGrocerWin", new Vector3(-1.4f, 6.3f, -6.14f), new Vector3(1.5f, 1.6f, 0.08f), mats.EmissiveMat("Mat_CurtainWarm", new Color(0.92f, 0.74f, 0.48f), 0.75f), mg, false);
            Box("UpperBalcony", new Vector3(-1.4f, 5.38f, -6.8f), new Vector3(4.2f, 0.18f, 1.4f), mats.Surface("concrete_industrial", new Vector2(1, 1)), mg, false);
            Box("UpperBalcRail", new Vector3(-1.4f, 5.95f, -7.42f), new Vector3(4.2f, 0.95f, 0.06f), darkIron, mg, false);
            AddWarmLamp(mg, new Vector3(0, 3.3f, -2.5f), DistrictPalette.WarmTungsten, 14f, 16f, true);
            AddWarmLamp(mg, new Vector3(0, 3.3f, 4.0f), DistrictPalette.FluorescentCool, 14f, 14f, true);
            RegisterInteriorZone(interiorsRoot, "MarketGrocer", new Vector3(-129f, 1.9f, -35f), new Vector3(9.6f, 3.7f, 13.6f), RoofMaterialType.Concrete, 0.76f, 1250f, false);

            // =========================================================================
            // 3. OPEN DELIVERY YARD (x=-134..-116, z=-28..-12) + FuseBox + GateLeaf!
            //    Trolley swept path UnloadStart (-129,-24) -> UnloadEnd (-117.5,-24) is 100% CLEAR
            // =========================================================================
            Box("YardTerrazzoApron", new Vector3(-128f, 0.024f, -20f), new Vector3(13f, 0.048f, 16f), mats.Surface("pavement_slab", new Vector2(4, 5)), market, true);
            // West wall framing the delivery yard + exhaust vent + FuseBox mounted on EXTERIOR east face of MarketGrocer!
            Box("YardWestWall", new Vector3(-135f, 2.0f, -20f), new Vector3(0.4f, 4.0f, 16f), brick, market, true);
            Box("FuseBoxCabinet", new Vector3(-123.70f, 1.38f, -31.5f), new Vector3(0.24f, 0.86f, 0.58f), mats.Solid("Mat_FuseSteel", new Color(0.28f, 0.34f, 0.36f), 0.45f, 0.65f), market, false);
            Box("FuseBoxLatch", new Vector3(-123.56f, 1.30f, -31.26f), new Vector3(0.05f, 0.14f, 0.06f), darkIron, market, false);
            Box("FuseConduit", new Vector3(-123.76f, 2.55f, -31.5f), new Vector3(0.06f, 1.6f, 0.06f), darkIron, market, false);
            PlaceSign(market, "Sign_FuseBox", new Vector3(-123.56f, 1.48f, -31.5f), Quaternion.Euler(0, -90, 0), 0.48f, 0.24f, "sign_fusebox");
            // Louvered exhaust vent matching spatial audio marketVent
            Box("Steel_MarketVent", new Vector3(-123.74f, 3.05f, -29.2f), new Vector3(0.20f, 0.68f, 0.96f), darkIron, market, false);
            for (int lv = 0; lv < 4; lv++)
                Box("VentLouver", new Vector3(-123.62f, 2.82f + lv * 0.15f, -29.2f), new Vector3(0.06f, 0.05f, 0.86f), mats.Solid("Mat_ChromeWorn", DistrictPalette.ChromeWorn, 0.4f, 0.6f), market, false).localRotation = Quaternion.Euler(0, 0, -25f);
            // Delivery yard overhead warm spill light
            AddWarmLamp(market, new Vector3(-128f, 4.6f, -20f), DistrictPalette.SodiumAmber, 22f, 26f, true);

            // Relocated produce unloading bay props clear of swept path (west wall of yard!)
            var unload = Group("MarketUnloadingBay", market);
            unload.position = new Vector3(-133.4f, 0f, -20f);
            Box("SugarSackA", new Vector3(0.1f, 0.34f, -1.6f), new Vector3(0.75f, 0.68f, 0.55f), mats.Solid("Mat_FlourSack", new Color(0.76f, 0.72f, 0.64f), 0.12f), unload, true);
            Box("SugarSackB", new Vector3(0.1f, 0.34f, 1.6f), new Vector3(0.75f, 0.68f, 0.55f), mats.Solid("Mat_FlourSack", new Color(0.76f, 0.72f, 0.64f), 0.12f), unload, true);
            Box("Steel_ScaleFrame", new Vector3(-0.2f, 1.35f, 0f), new Vector3(0.10f, 2.7f, 0.10f), darkIron, unload, false);
            Box("Steel_ScaleArm", new Vector3(0.25f, 2.55f, 0f), new Vector3(0.85f, 0.08f, 0.08f), darkIron, unload, false);
            MeshObj("ScalePan", meshes["Cylinder12"], new Vector3(0.55f, 1.6f, 0f), unload, darkIron, new Vector3(0.65f, 0.08f, 0.65f));

            // Storytelling pocket ("who opened first & who left in a hurry") — strictly clear of UnloadStart->UnloadEnd (-129..-117.5, -24) & GateLeaf!
            var story = Group("YardRushProps", market);
            Box("TippedStool", new Vector3(-132.2f, 0.22f, -21.5f), new Vector3(0.42f, 0.42f, 0.42f), woodMat, story, false).localRotation = Quaternion.Euler(78f, 22f, 0f);
            Box("DroppedReceipt", new Vector3(-131.6f, 0.06f, -21.9f), new Vector3(0.28f, 0.01f, 0.38f), mats.Solid("Mat_Newspaper", new Color(0.86f, 0.82f, 0.72f)), story, false).localRotation = Quaternion.Euler(0, 34f, 0);
            var spilled = Box("Wood_SpilledCrate", new Vector3(-132.5f, 0.22f, -26.4f), new Vector3(0.95f, 0.36f, 0.72f), slatCrateMat, story, false);
            spilled.localRotation = Quaternion.Euler(0, 28f, 16f);
            MeshObj("SpilledFruitA", meshes["Cylinder12"], new Vector3(-131.7f, 0.11f, -26.2f), story, produceMats[0], new Vector3(0.14f, 0.12f, 0.14f));
            MeshObj("SpilledFruitB", meshes["Cylinder12"], new Vector3(-131.5f, 0.11f, -26.6f), story, produceMats[2], new Vector3(0.13f, 0.11f, 0.13f));
            MeshObj("SpilledFruitC", meshes["Cylinder12"], new Vector3(-131.9f, 0.11f, -26.8f), story, produceMats[0], new Vector3(0.12f, 0.11f, 0.12f));

            // Brick archway housing GateLeaf (2.4m shortcut gate at x=-123.6, z=-18.0..-15.6)
            // Closed yaw=180 deg (local +Z -> world -Z). Rotating +90 deg local Y swings West (-X) cleanly into recess!
            Box("GatePierS", new Vector3(-123.6f, 1.6f, -19.0f), new Vector3(0.45f, 3.2f, 1.8f), brick, market, true);
            Box("GatePierN", new Vector3(-123.6f, 1.6f, -13.8f), new Vector3(0.45f, 3.2f, 3.4f), brick, market, true);
            Box("GateLintel", new Vector3(-123.6f, 2.8f, -16.8f), new Vector3(0.45f, 0.8f, 2.8f), brick, market, true);

            // =========================================================================
            // 4. CONTINUOUS INTERIOR B: MarketRepairShop (ورشة صيانة العربيات)
            //    x=-135..-124 (11m W), z=-12..2 (14m D), h=4.0m — Front + Rear Passage!
            // =========================================================================
            var rs = Group("MarketRepairShop", market);
            rs.position = new Vector3(-129.5f, 0f, -5f);
            Box("Floor", new Vector3(0, 0.04f, 0), new Vector3(11f, 0.08f, 14f), mats.Surface("concrete_industrial", new Vector2(3, 4)), rs, true);
            Box("Roof", new Vector3(0, 4.0f, 0), new Vector3(11.4f, 0.24f, 14.4f), roofMat, rs, true);
            Box("WestWall", new Vector3(-5.5f, 2.0f, 0), new Vector3(0.32f, 4.0f, 14f), brick, rs, true);
            // East wall has a side service exit window/door toward MarketPlaza
            Box("EastS", new Vector3(5.5f, 2.0f, -4.6f), new Vector3(0.32f, 4.0f, 4.8f), brick, rs, true);
            Box("EastN", new Vector3(5.5f, 2.0f, 4.6f), new Vector3(0.32f, 4.0f, 4.8f), brick, rs, true);
            Box("EastLintel", new Vector3(5.5f, 3.3f, 0), new Vector3(0.32f, 1.4f, 4.4f), brick, rs, true);
            // South front wall with 3.6m wide open shutter doorway + 3D teal dado wainscot (consistent across X & Z faces!)
            Box("FrontW", new Vector3(-3.65f, 2.0f, -7f), new Vector3(3.7f, 4.0f, 0.34f), plasterCream, rs, true);
            Box("FrontE", new Vector3(3.65f, 2.0f, -7f), new Vector3(3.7f, 4.0f, 0.34f), plasterCream, rs, true);
            Box("FrontDadoW", new Vector3(-3.65f, 0.72f, -7.19f), new Vector3(3.7f, 1.44f, 0.04f), dadoTealMat, rs, false);
            Box("FrontDadoE", new Vector3(3.65f, 0.72f, -7.19f), new Vector3(3.7f, 1.44f, 0.04f), dadoTealMat, rs, false);
            Box("FrontLintel", new Vector3(0, 3.4f, -7f), new Vector3(3.6f, 1.2f, 0.34f), plasterCream, rs, true);
            Box("Steel_RepairShutter", new Vector3(0, 2.85f, -7.12f), new Vector3(3.5f, 0.56f, 0.12f), shutterRust, rs, false);
            PlaceSign(rs, "Sign_RepairYard", new Vector3(0, 4.25f, -7.25f), Quaternion.identity, 6.2f, 1.55f, "sign_repair_yard");
            // North rear passage doorway (2.8m wide) toward MarketOffice alley
            Box("RearW", new Vector3(-3.45f, 2.0f, 7f), new Vector3(4.1f, 4.0f, 0.34f), plasterCream, rs, true);
            Box("RearE", new Vector3(3.45f, 2.0f, 7f), new Vector3(4.1f, 4.0f, 0.34f), plasterCream, rs, true);
            Box("RearDadoW", new Vector3(-3.45f, 0.72f, 6.81f), new Vector3(4.1f, 1.44f, 0.04f), dadoTealMat, rs, false);
            Box("RearDadoE", new Vector3(3.45f, 0.72f, 6.81f), new Vector3(4.1f, 1.44f, 0.04f), dadoTealMat, rs, false);
            Box("RearLintel", new Vector3(0, 3.35f, 7f), new Vector3(2.8f, 1.3f, 0.34f), plasterCream, rs, true);
            // Workshop fixtures (bench, red toolbox, oil drum, stacked tires, water jugs, parts shelf, fluorescent bar)
            Box("Wood_Bench", new Vector3(-4.2f, 0.48f, 0f), new Vector3(1.1f, 0.96f, 5.2f), woodMat, rs, true);
            Box("RedToolbox", new Vector3(-4.15f, 1.09f, -1.2f), new Vector3(0.48f, 0.26f, 0.30f), mats.Solid("Mat_BarrelRust", DistrictPalette.BarrelRust, 0.45f, 0.4f), rs, false);
            MeshObj("OilDrum", meshes["Cylinder12"], new Vector3(3.8f, 0.55f, 2.6f), rs, mats.Solid("Mat_BarrelBlue", DistrictPalette.BarrelBlue, 0.4f, 0.4f), new Vector3(0.72f, 1.1f, 0.72f), true);
            Box("Wood_PartsShelf", new Vector3(4.1f, 0.95f, -3.8f), new Vector3(0.65f, 1.9f, 2.6f), woodMat, rs, true);
            for (int st = 0; st < 3; st++)
                MeshObj("TireStack", meshes["WheelTire"], new Vector3(-3.8f, 0.18f + st * 0.24f, -4.4f), rs, mats.Solid("Mat_TireRubber", DistrictPalette.TireRubber, 0.25f), new Vector3(0.95f, 0.95f, 0.95f));
            MeshObj("WaterJugB", meshes["Cylinder12"], new Vector3(-3.4f, 0.30f, 4.2f), rs, jugBlue, new Vector3(0.32f, 0.56f, 0.32f));
            Box("FloorMat", new Vector3(0f, 0.09f, -2.5f), new Vector3(2.4f, 0.02f, 1.6f), mats.Solid("Mat_TireRubber", DistrictPalette.TireRubber, 0.2f), rs, false);
            Box("RepairTube", new Vector3(0, 3.65f, 0), new Vector3(2.8f, 0.08f, 0.14f), mats.EmissiveMat("Mat_FluorescentTube", DistrictPalette.FluorescentCool, 2.4f), rs, false);
            AddWarmLamp(rs, new Vector3(0, 3.4f, 0), DistrictPalette.FluorescentCool, 16f, 16f, true);
            RegisterInteriorZone(interiorsRoot, "MarketRepairShop", new Vector3(-129.5f, 2.0f, -5f), new Vector3(10.6f, 3.9f, 13.6f), RoofMaterialType.SheetMetal, 0.72f, 1400f, false);

            // =========================================================================
            // 5. MARKET ARCADE, STALLS & TILE RISERS (x=-122..-98, z=-34..60)
            // =========================================================================
            Box("Steel_SouthArch", new Vector3(-110f, 5.4f, -34f), new Vector3(26f, 0.45f, 0.6f), darkIron, market, false);
            Box("Steel_SouthArchL", new Vector3(-122.8f, 2.7f, -34f), new Vector3(0.35f, 5.4f, 0.35f), darkIron, market, true);
            Box("Steel_SouthArchR", new Vector3(-97.2f, 2.7f, -34f), new Vector3(0.35f, 5.4f, 0.35f), darkIron, market, true);
            PlaceSign(market, "Sign_MarketS", new Vector3(-110f, 6.1f, -34.4f), Quaternion.identity, 7.6f, 1.9f, "sign_market");
            PlaceSign(market, "Sign_MarketN", new Vector3(-110f, 6.1f, 60.4f), Quaternion.Euler(0, 180, 0), 7.6f, 1.9f, "sign_market");

            // Overhead corrugated market arcade canopy (soft low-moire roof!)
            Box("Steel_MarketCanopy", new Vector3(-110f, 5.3f, 12f), new Vector3(24f, 0.22f, 44f), roofMat, market, true);
            for (int cz = -8; cz <= 32; cz += 10)
            {
                Box("Steel_CanopyColL", new Vector3(-120.5f, 2.65f, cz), new Vector3(0.28f, 5.3f, 0.28f), darkIron, market, true);
                Box("Steel_CanopyColR", new Vector3(-99.5f, 2.65f, cz), new Vector3(0.28f, 5.3f, 0.28f), darkIron, market, true);
            }
            // Tiled terrazzo curb risers lining stall edges (flush under stalls, clear of road x=-118..-102)
            Box("MarketRiserE", new Vector3(-97.6f, 0.06f, 12f), new Vector3(4.2f, 0.12f, 82f), terrazzoMat, market, true);
            Box("MarketRiserW", new Vector3(-122.4f, 0.06f, 24f), new Vector3(4.2f, 0.12f, 58f), terrazzoMat, market, true);
            RegisterInteriorZone(interiorsRoot, "MarketArcade", new Vector3(-110f, 2.7f, 12f), new Vector3(23f, 5.2f, 43f), RoofMaterialType.SheetMetal, 0.38f, 3400f, true);

            // Stalls lining West (x=-122.2, SKIPPING i=0,1 for the Delivery Yard!) & East (x=-97.8)
            for (int i = 0; i < 9; i++)
            {
                float sz = -26f + i * 9.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (side == -1 && i <= 1) continue; // Keep Delivery Yard & UnloadStart->UnloadEnd wide open!
                    float sx = -110f + side * 12.2f;
                    var stall = Group($"Stall_{i}_{side}", market);
                    stall.position = new Vector3(sx, 0f, sz);
                    Box("Wood_Table", new Vector3(0, 0.55f, 0), new Vector3(3.6f, 1.1f, 6.6f), woodMat, stall, true);
                    var awn = i % 3 == 0 ? awningBlue : i % 3 == 1 ? awningBurg : awningOchre;
                    float tiltVar = side * (11f + (i % 3) * 3.5f);
                    float heightVar = 2.68f + (i % 2) * 0.22f;
                    Box("Awning", new Vector3(-side * 1.1f, heightVar, 0), new Vector3(4.8f, 0.14f, 7.0f), awn, stall, false).localRotation = Quaternion.Euler(0, 0, tiltVar);
                    Box("Steel_StallPost", new Vector3(-side * 2.2f, 2.45f, 0), new Vector3(0.11f, 4.9f, 0.11f), darkIron, stall, false);
                    // Slotted fruit crates with varied stacks & produce loads
                    for (int c = -1; c <= 1; c++)
                    {
                        Box("Wood_CrateBox", new Vector3(-side * 0.6f, 1.24f, c * 1.85f), new Vector3(1.12f, 0.30f, 1.42f), slatCrateMat, stall, false);
                        Box("ProduceLoad", new Vector3(-side * 0.6f, 1.42f, c * 1.85f), new Vector3(0.96f, 0.18f, 1.24f), produceMats[(i + c + 3) % 3], stall, false);
                    }
                    if (i % 2 == 0)
                        PlaceSign(stall, "PriceTag", new Vector3(-side * 1.82f, 1.38f, 2.1f), Quaternion.Euler(0, side > 0 ? 90f : -90f, 0), 0.72f, 0.54f, "sign_market_prices");
                }
                if (i % 2 == 0)
                    AddWarmLamp(market, new Vector3(-110f, 4.7f, sz), DistrictPalette.WarmTungsten, 30f, 52f, true);
                Box("Wire", new Vector3(-110f, 4.85f, sz), new Vector3(20f, 0.03f, 0.03f), mats.Solid("Mat_WireBlack", new Color(0.08f, 0.09f, 0.10f)), market, false);
                for (int b = -2; b <= 2; b++)
                    Box("FestoonBulb", new Vector3(-110f + b * 3.8f, 4.72f, sz), new Vector3(0.14f, 0.18f, 0.14f), mats.BulbAmberMat, market, false);
            }

            // Wooden handcarts along north market edges (clear of central lane & delivery yard)
            for (int hc = 0; hc < 3; hc++)
            {
                var cart = Group($"Handcart_{hc}", market);
                cart.position = new Vector3(-116.5f, 0f, 22f + hc * 12f);
                Box("Wood_Bed", new Vector3(0, 0.55f, 0), new Vector3(1.2f, 0.14f, 2.2f), woodMat, cart, true);
                Box("Wood_Handles", new Vector3(0, 0.68f, -1.45f), new Vector3(0.9f, 0.08f, 0.8f), woodMat, cart, false);
                MeshObj("WheelL", meshes["WheelTire"], new Vector3(-0.68f, 0.32f, 0), cart, woodMat, Vector3.one);
                MeshObj("WheelR", meshes["WheelTire"], new Vector3(0.68f, 0.32f, 0), cart, woodMat, Vector3.one);
            }

            // Enterable Interior 3: Market Foreman's Office at (-129, 0, 14)
            BuildEnterableShop(market, interiorsRoot, "MarketOffice", new Vector3(-129f, 0f, 14f), 9f, 8f, 3.6f,
                plasterOchre, mats.Surface("shutter_teal", new Vector2(1, 1)), "sign_market", false);

            // =========================================================================
            // 6. BRIGHT STAIR LANDING / ROOF WATCH (Shifted EAST to x=-87.7, CLEAR of rail ties x=-91.9!)
            // =========================================================================
            var stairPortal = Group("MarketStairPortal", market);
            stairPortal.position = new Vector3(-87.7f, 0f, 25f);
            Box("BrickJambW", new Vector3(-1.45f, 1.55f, 0f), new Vector3(0.45f, 3.1f, 0.5f), brick, stairPortal, true);
            Box("BrickJambE", new Vector3(1.45f, 1.55f, 0f), new Vector3(0.45f, 3.1f, 0.5f), brick, stairPortal, true);
            Box("PortalLintel", new Vector3(0f, 2.85f, 0f), new Vector3(3.35f, 0.55f, 0.55f), brick, stairPortal, true);
            PlaceSign(stairPortal, "Sign_StairsRoof", new Vector3(0f, 2.88f, -0.32f), Quaternion.identity, 1.6f, 0.65f, "sign_stairs_roof");
            // Warm bulkhead tucked INSIDE portal so sign reads crisply with zero glare!
            AddWarmLamp(stairPortal, new Vector3(0f, 2.4f, 0.9f), DistrictPalette.WarmTungsten, 14f, 14f, true);

            // Accessible River/Market Overlook Platform (y=3.8m) with OPEN steel handrails, 4 full awning posts & lookout props
            Box("Steel_MarketOverlook", new Vector3(-87.7f, 3.8f, 42f), new Vector3(5.0f, 0.2f, 18f), mats.Surface("catwalk_grate", new Vector2(2, 6)), market, true);
            // Open handrails (top rail + mid rail + vertical posts every 4.5m -> unobstructed sightline!)
            foreach (float rx in new[] { -90.12f, -85.28f })
            {
                Box("OverlookTopRail", new Vector3(rx, 4.86f, 42f), new Vector3(0.08f, 0.08f, 18f), darkIron, market, true);
                Box("OverlookMidRail", new Vector3(rx, 4.38f, 42f), new Vector3(0.06f, 0.06f, 18f), darkIron, market, false);
                foreach (float pz in new[] { 33.2f, 37.7f, 42.2f, 46.7f, 50.8f })
                    Box("OverlookRailPost", new Vector3(rx, 4.38f, pz), new Vector3(0.08f, 1.04f, 0.08f), darkIron, market, false);
            }
            Box("OverlookTopRailN", new Vector3(-87.7f, 4.86f, 50.9f), new Vector3(4.9f, 0.08f, 0.08f), darkIron, market, true);
            Box("OverlookMidRailN", new Vector3(-87.7f, 4.38f, 50.9f), new Vector3(4.9f, 0.06f, 0.06f), darkIron, market, false);
            Box("OverlookAwning", new Vector3(-87.7f, 6.45f, 46.5f), new Vector3(5.4f, 0.16f, 7.8f), roofMat, market, false);
            foreach (float ax in new[] { -90.12f, -85.28f })
                foreach (float az in new[] { 42.8f, 50.2f })
                    Box("OverlookAwningPost", new Vector3(ax, 5.15f, az), new Vector3(0.16f, 2.65f, 0.16f), darkIron, market, false);
            // Support columns underneath overlook deck so nothing floats in the air!
            foreach (float sx in new[] { -90.0f, -85.4f })
                foreach (float sz in new[] { 33.5f, 42.0f, 50.5f })
                    Box("Steel_OverlookCol", new Vector3(sx, 1.9f, sz), new Vector3(0.22f, 3.8f, 0.22f), darkIron, market, true);
            Box("WatchChair", new Vector3(-86.3f, 4.18f, 45.2f), new Vector3(0.55f, 0.56f, 0.55f), woodMat, market, false);
            MeshObj("WatchJug", meshes["Cylinder12"], new Vector3(-86.3f, 4.18f, 46.4f), market, jugBlue, new Vector3(0.32f, 0.56f, 0.32f));
            AddWarmLamp(market, new Vector3(-87.7f, 6.1f, 46.5f), DistrictPalette.WarmTungsten, 18f, 20f, true);
            BuildStairs(market, "Steel_MarketStairs", new Vector3(-87.7f, 0f, 26f), new Vector3(-87.7f, 3.8f, 33f), 2.4f, mats.Surface("catwalk_grate", new Vector2(2, 3)));
            Box("StairRailW", new Vector3(-88.96f, 2.45f, 29.5f), new Vector3(0.08f, 0.08f, 8.2f), darkIron, market, false).localRotation = Quaternion.Euler(-28f, 0, 0);
            Box("StairRailE", new Vector3(-86.44f, 2.45f, 29.5f), new Vector3(0.08f, 0.08f, 8.2f), darkIron, market, false).localRotation = Quaternion.Euler(-28f, 0, 0);

            // Crowbar-pryable eastern alley door shortcut
            var pryDoor = new GameObject("Pry_MarketAlleyDoor").transform;
            pryDoor.SetParent(market, false);
            pryDoor.position = new Vector3(-84f, 0f, 20f);
            Box("Wood_DoorPanel", new Vector3(0, 1.5f, 1.6f), new Vector3(0.14f, 3.0f, 3.2f), shutterRust, pryDoor, false);
            var col = pryDoor.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.5f, 1.6f); col.size = new Vector3(0.24f, 3.0f, 3.2f);
        }

        static void BuildWeighStationAndFreightOffice(Transform parent, Transform interiorsRoot)
        {
            var g = Group("WeighStationAndFreight", parent);
            var steelMat = mats.Surface("catwalk_grate", new Vector2(4, 2));
            var concrete = mats.Surface("concrete_industrial", new Vector2(3, 2));
            var woodMat = mats.Surface("wood_crates", new Vector2(2, 2));
            var ochre = mats.Surface("plaster_ochre", new Vector2(2, 1.5f));

            // Exposed drive-over steel weighbridge flush under Payroll (-20, 0, 73) with concrete border curb
            Box("Steel_Weighbridge", new Vector3(-20f, 0.03f, 73f), new Vector3(12f, 0.06f, 6.6f), steelMat, g, true);
            Box("WeighCurbS", new Vector3(-20f, 0.035f, 69.5f), new Vector3(12.6f, 0.07f, 0.4f), concrete, g, false);
            Box("WeighCurbN", new Vector3(-20f, 0.035f, 76.5f), new Vector3(12.6f, 0.07f, 0.4f), concrete, g, false);
            Box("WeighCurbW", new Vector3(-26.2f, 0.035f, 73f), new Vector3(0.4f, 0.07f, 7.2f), concrete, g, false);
            Box("WeighCurbE", new Vector3(-13.8f, 0.035f, 73f), new Vector3(0.4f, 0.07f, 7.2f), concrete, g, false);
            AddWarmLamp(g, new Vector3(-20f, 5.2f, 66.8f), DistrictPalette.SodiumAmber, 22f, 18f, true);
            BuildStreetLamp(g, new Vector3(-26.5f, 0f, 66.4f), 180f);
            PlaceSign(g, "Sign_Weigh", new Vector3(-20f, 4.4f, 65.5f), Quaternion.identity, 5.6f, 1.4f, "sign_weigh");

            // Enterable Interior 4: Two-story Freight Office (Flashback location around (-10, 2, 65)!)
            // Keep footprint z=52..66 so Riverside Road (z=66..78) remains 100% clear!
            var fo = Group("FreightOffice", g);
            Box("FloorG", new Vector3(-10f, 0.05f, 59f), new Vector3(11f, 0.1f, 12f), concrete, fo, true);
            Box("Wood_FloorUpper", new Vector3(-10f, 1.95f, 61.5f), new Vector3(11f, 0.12f, 8.8f), woodMat, fo, true);
            Box("Roof", new Vector3(-10f, 5.6f, 59f), new Vector3(11.6f, 0.28f, 13.8f), concrete, fo, true);
            Box("WestWall", new Vector3(-15.5f, 2.8f, 59f), new Vector3(0.35f, 5.6f, 12.6f), ochre, fo, true);
            Box("EastWall", new Vector3(-4.5f, 2.8f, 59f), new Vector3(0.35f, 5.6f, 12.6f), ochre, fo, true);
            Box("SouthWallW", new Vector3(-13.2f, 2.8f, 53f), new Vector3(4.6f, 5.6f, 0.35f), ochre, fo, true);
            Box("SouthWallE", new Vector3(-6.8f, 2.8f, 53f), new Vector3(4.6f, 5.6f, 0.35f), ochre, fo, true);
            Box("SouthTop", new Vector3(-10f, 4.4f, 53f), new Vector3(2.8f, 2.4f, 0.35f), ochre, fo, true);
            // North wall facing Weighbridge & river (large window at upper level)
            Box("NorthLow", new Vector3(-10f, 1.5f, 65.8f), new Vector3(11f, 3.0f, 0.35f), ochre, fo, true);
            Box("NorthGlass", new Vector3(-10f, 4.1f, 65.8f), new Vector3(9.4f, 2.0f, 0.08f), mats.GlassMat, fo, false);
            PlaceSign(fo, "Sign_Freight", new Vector3(-10f, 5.95f, 66.1f), Quaternion.Euler(0, 180, 0), 5.4f, 1.35f, "sign_freight");
            // Covered dry canopy walkway along Freight south exit toward Bonded Yard
            Box("Steel_DryCanopy", new Vector3(-10f, 3.25f, 50.8f), new Vector3(5.6f, 0.14f, 4.2f), mats.Surface("corrugated_steel", new Vector2(3, 2)), fo, false);
            Box("Steel_CanopyPostL", new Vector3(-12.5f, 1.62f, 49.0f), new Vector3(0.14f, 3.24f, 0.14f), mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron), fo, true);
            Box("Steel_CanopyPostR", new Vector3(-7.5f, 1.62f, 49.0f), new Vector3(0.14f, 3.24f, 0.14f), mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron), fo, true);

            // Stairs from ground to flashback room y=2.0m at (-10, 2, 65)
            BuildStairs(fo, "Wood_FreightStairs", new Vector3(-13.6f, 0f, 53.5f), new Vector3(-13.6f, 2.0f, 57.5f), 2.1f, woodMat);

            // Flashback room storytelling dressing around (-10, 2, 65)
            Box("Wood_FlashbackDesk", new Vector3(-10f, 2.42f, 64.2f), new Vector3(2.2f, 0.82f, 1.0f), woodMat, fo, true);
            Box("RecorderProp", new Vector3(-9.75f, 2.88f, 64.2f), new Vector3(0.28f, 0.09f, 0.18f), mats.Solid("Mat_DashDark", new Color(0.12f, 0.12f, 0.13f)), fo, false);
            PlaceSign(fo, "Calendar_Flashback", new Vector3(-15.2f, 3.65f, 63.5f), Quaternion.Euler(0, 90, 0), 0.72f, 1.08f, "sign_calendar");
            PlaceSign(fo, "Manifest_Flashback", new Vector3(-4.8f, 3.65f, 63.5f), Quaternion.Euler(0, -90, 0), 0.72f, 1.08f, "sign_manifest");
            AddWarmLamp(fo, new Vector3(-10f, 4.1f, 64.2f), DistrictPalette.WarmTungsten, 14f, 12f, true);

            RegisterInteriorZone(interiorsRoot, "FreightOffice", new Vector3(-10f, 2.8f, 59.5f), new Vector3(10.6f, 5.4f, 12.6f), RoofMaterialType.Concrete, 0.78f, 1250f, false);
        }

        static void BuildBondedYard(Transform parent, Transform interiorsRoot)
        {
            var yard = Group("BondedCustomsYard", parent);
            var contBlue = mats.Surface("container_rust", new Vector2(2, 1));
            var contRust = mats.Surface("container_rust", new Vector2(2, 1), new Color(0.85f, 0.56f, 0.44f));
            var contOlive = mats.Surface("container_rust", new Vector2(2, 1), new Color(0.62f, 0.72f, 0.56f));
            var concrete = mats.Surface("concrete_industrial", new Vector2(2, 1));
            var ironMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.7f);

            // Arabic Customs Bonded Yard signage facing south (-Z = identity)
            PlaceSign(yard, "Sign_Customs", new Vector3(26f, 4.8f, 2.2f), Quaternion.identity, 6.8f, 1.7f, "sign_customs");

            // Keep VanStop (45,0,12) and VanDoor (42,0,12) apron (x=34..58, z=2..24) 100% CLEAR!
            // Frame perimeter with shipping containers + stenciled markings for authentic yard sightlines
            PlaceContainer(yard, new Vector3(64f, 0f, 12f), 90f, contBlue);
            PlaceContainer(yard, new Vector3(64f, 2.6f, 12f), 90f, contRust);
            PlaceContainer(yard, new Vector3(64f, 0f, 26f), 90f, contOlive);
            PlaceContainer(yard, new Vector3(24f, 0f, 14f), 90f, contRust);
            PlaceContainer(yard, new Vector3(52f, 0f, 38f), 0f, contBlue);
            PlaceContainer(yard, new Vector3(14f, 0f, 38f), 0f, contOlive);
            PlaceContainer(yard, new Vector3(32f, 0f, -6f), 0f, contBlue);
            PlaceSign(yard, "Stencil_ContA", new Vector3(62.72f, 1.55f, 12f), Quaternion.Euler(0, 90, 0), 3.6f, 1.1f, "sign_container_a");
            PlaceSign(yard, "Stencil_ContB", new Vector3(25.28f, 1.55f, 14f), Quaternion.Euler(0, -90, 0), 3.6f, 1.1f, "sign_container_a");
            PlaceSign(yard, "Stencil_ContC", new Vector3(52f, 1.55f, 36.72f), Quaternion.identity, 3.6f, 1.1f, "sign_container_a");

            // Painted retry car bay border around Bay_03 (34, 0, 28)
            var bayStripe = mats.Solid("Mat_BayStripe", new Color(0.76f, 0.66f, 0.28f), 0.28f);
            Box("BayLineL", new Vector3(32.1f, 0.042f, 28f), new Vector3(0.14f, 0.01f, 5.2f), bayStripe, yard, false);
            Box("BayLineR", new Vector3(35.9f, 0.042f, 28f), new Vector3(0.14f, 0.01f, 5.2f), bayStripe, yard, false);

            // Concrete Jersey barriers for tactical gunfight cover (leaving wide vehicle exits!)
            Vector3[] barrierPos =
            {
                new(31f, 0f, 6f), new(36f, 0f, 22f), new(53f, 0f, 23f),
                new(54f, 0f, 4f), new(22f, 0f, 28f), new(36f, 0f, 44f)
            };
            float[] barrierYaw = { 90f, 0f, 0f, 25f, 45f, 90f };
            for (int i = 0; i < barrierPos.Length; i++)
                MeshObj("JerseyBarrier", meshes["JerseyBarrier"], barrierPos[i], yard, concrete, Vector3.one, true, Quaternion.Euler(0, barrierYaw[i], 0));

            // Floodlight towers casting crisp sodium pools across the Prison Van rescue apron
            Vector3[] towers = { new(32f, 0f, 2f), new(58f, 0f, 22f), new(24f, 0f, 40f) };
            foreach (var tp in towers)
            {
                Box("Steel_TowerMast", tp + Vector3.up * 5.5f, new Vector3(0.32f, 11f, 0.32f), ironMat, yard, true);
                Box("LampHead", tp + Vector3.up * 11.1f, new Vector3(1.6f, 0.45f, 0.6f), mats.BulbAmberMat, yard, false);
                AddWarmLamp(yard, tp + new Vector3(0, 9.8f, 0), DistrictPalette.SodiumAmber, 40f, 58f, true);
            }
            // Dedicated rescue-apron overhead pool + warm rear fill behind VanDoor (42, 0, 12) so Hesham reads clearly!
            AddWarmLamp(yard, new Vector3(44f, 6.5f, 12f), DistrictPalette.WarmTungsten, 32f, 44f, true);
            AddWarmLamp(yard, new Vector3(37.5f, 2.6f, 12f), DistrictPalette.WarmTungsten, 14f, 18f, true);

            // Enterable Interior 5: Customs Gatehouse at (12, 0, 22)
            BuildEnterableShop(yard, interiorsRoot, "CustomsGatehouse", new Vector3(10f, 0f, 22f), 8f, 7f, 3.5f,
                concrete, mats.Surface("shutter_teal", new Vector2(1, 1)), "sign_customs", false);

            // Diesel generator shed with warm caged work light (acoustic source for generatorHum) & stacked shipping pallets
            Box("Steel_GeneratorShed", new Vector3(58f, 1.4f, 32f), new Vector3(3.4f, 2.8f, 2.8f), mats.Surface("corrugated_steel", new Vector2(2, 1)), yard, true);
            AddWarmLamp(yard, new Vector3(55.6f, 2.4f, 32f), DistrictPalette.SodiumAmber, 16f, 18f, true);
            var woodPallet = mats.Surface("wood_crates", new Vector2(1, 1));
            for (int p = 0; p < 3; p++)
            {
                Box("Wood_Pallet", new Vector3(27f, 0.18f + p * 0.20f, 26f), new Vector3(1.4f, 0.16f, 1.2f), woodPallet, yard, true);
                Box("Wood_Pallet", new Vector3(60f, 0.18f + p * 0.20f, 4f), new Vector3(1.4f, 0.16f, 1.2f), woodPallet, yard, true);
            }
        }

        static void BuildWaterfrontAndFerry(Transform parent, Transform interiorsRoot, Transform anchorsRoot, DistrictDirector director)
        {
            var wf = Group("WaterfrontAndFerry", parent);
            var ironMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.72f);
            var woodMat = mats.Surface("wood_crates", new Vector2(2, 1));
            var hullMat = mats.Surface("ferry_hull", new Vector2(3, 1.5f));
            var deckMat = mats.Surface("catwalk_grate", new Vector2(6, 4));
            var cabinMat = mats.Surface("plaster_cream", new Vector2(2, 1));
            var funnelMat = mats.Solid("Mat_FerryFunnelRed", DistrictPalette.CoachStripe, 0.42f, 0.3f);
            var ropeMat = mats.Solid("Mat_Rope", new Color(0.55f, 0.47f, 0.34f), 0.1f);

            // Corniche warm streetlamps leading east to the ferry
            for (int x = -100; x <= 182; x += 28)
                BuildStreetLamp(wf, new Vector3(x, 0f, 78.8f), 180f);

            // Harbor gantry supporting Sign_Ferry cleanly over the quay entrance (5.03m clear under beam!)
            Box("Steel_FerryGantryL", new Vector3(187f, 2.75f, 65.2f), new Vector3(0.28f, 5.5f, 0.28f), ironMat, wf, true);
            Box("Steel_FerryGantryR", new Vector3(187f, 2.75f, 78.8f), new Vector3(0.28f, 5.5f, 0.28f), ironMat, wf, true);
            Box("Steel_FerryGantryBeam", new Vector3(187f, 5.2f, 72f), new Vector3(0.28f, 0.34f, 14.0f), ironMat, wf, false);
            PlaceSign(wf, "Sign_Ferry", new Vector3(186.82f, 5.2f, 72f), Quaternion.Euler(0, 90, 0), 5.6f, 1.4f, "sign_ferry");
            for (int z = 44; z <= 104; z += 10)
            {
                if (z >= 66 && z <= 78) continue;
                MeshObj("Steel_Bollard", meshes["Cylinder12"], new Vector3(190.6f, 0.65f, z), wf, ironMat, new Vector3(0.45f, 0.9f, 0.45f), true);
            }
            // Corniche waiting benches & cast-iron guardrail segments flanking the landing
            for (int bz = 52; bz <= 62; bz += 5)
                Box("Wood_WaitBench", new Vector3(186.2f, 0.45f, bz), new Vector3(0.65f, 0.50f, 2.2f), woodMat, wf, true);
            Box("Steel_QuayRailS", new Vector3(190.6f, 0.95f, 52f), new Vector3(0.10f, 0.95f, 20f), ironMat, wf, false);
            Box("Steel_QuayRailN", new Vector3(190.6f, 0.95f, 92f), new Vector3(0.10f, 0.95f, 20f), ironMat, wf, false);

            // Enterable Interior 6: Ferry Ticket Office at (176, 0, 56) + unobstructed painted teller window (solid pier x=179.35) + loading scales
            BuildEnterableShop(wf, interiorsRoot, "FerryTicketOffice", new Vector3(176f, 0f, 56f), 9f, 7.5f, 3.6f,
                mats.Surface("plaster_cream", new Vector2(2, 1)), mats.Surface("shutter_teal", new Vector2(1, 1)), "sign_ferry", false);
            PlaceSign(wf, "Sign_Timetable", new Vector3(173.2f, 1.85f, 59.95f), Quaternion.Euler(0, 180, 0), 1.6f, 2.1f, "sign_timetable");
            // Teller window & sign placed cleanly on solid EAST wall pier (x=179.35, 100% clear of 173.9..178.1 rolling shutter!)
            PlaceSign(wf, "Sign_TicketWin", new Vector3(179.35f, 2.55f, 59.96f), Quaternion.Euler(0, 180, 0), 1.55f, 0.64f, "sign_ticket_win");
            Box("TicketWindowFrame", new Vector3(179.35f, 1.66f, 59.92f), new Vector3(1.24f, 0.96f, 0.08f), ironMat, wf, false);
            Box("TicketWindowGlow", new Vector3(179.35f, 1.66f, 59.975f), new Vector3(1.06f, 0.78f, 0.03f), mats.EmissiveMat("Mat_TellerAmber", new Color(0.95f, 0.72f, 0.38f), 0.75f), wf, false);
            foreach (float bx in new[] { -0.32f, 0f, 0.32f })
                Box("TicketBar", new Vector3(179.35f + bx, 1.66f, 60.01f), new Vector3(0.035f, 0.80f, 0.035f), ironMat, wf, false);
            Box("TicketWindowSill", new Vector3(179.35f, 1.15f, 60.06f), new Vector3(1.36f, 0.09f, 0.34f), woodMat, wf, false);
            // Mid-distance Nile barge & channel navigation buoy framing foreground -> mid -> opposite bank
            BuildFelucca(wf, new Vector3(246f, -0.78f, 24f), 82f);
            var buoy = Group("NileNavBuoy", wf);
            buoy.position = new Vector3(244f, -0.72f, 108f);
            MeshObj("BuoyBase", meshes["Cylinder12"], new Vector3(0, 0.35f, 0), buoy, funnelMat, new Vector3(1.1f, 0.8f, 1.1f));
            MeshObj("BuoyTower", meshes["Cone12"], new Vector3(0, 1.35f, 0), buoy, ironMat, new Vector3(0.65f, 1.4f, 0.65f));
            Box("BuoyBeacon", new Vector3(0, 2.15f, 0), new Vector3(0.18f, 0.18f, 0.18f), mats.SignalGreenMat, buoy, false);
            // Dockside cargo scale beside ferry ramp approach
            Box("Steel_DockScaleBase", new Vector3(183.4f, 0.10f, 62.6f), new Vector3(1.4f, 0.20f, 1.4f), ironMat, wf, true);
            Box("Steel_DockScalePost", new Vector3(183.4f, 0.85f, 62.0f), new Vector3(0.14f, 1.5f, 0.14f), ironMat, wf, false);
            Box("DockScaleDial", new Vector3(183.4f, 1.55f, 62.0f), new Vector3(0.46f, 0.46f, 0.14f), mats.Solid("Mat_Saucer", new Color(0.84f, 0.82f, 0.76f), 0.35f), wf, false);
            BuildEnterableShop(wf, interiorsRoot, "HarborCustomsShed", new Vector3(176f, 0f, 88f), 11f, 8f, 4.0f,
                mats.Surface("plaster_sage", new Vector2(2, 1)), mats.Surface("shutter_rust", new Vector2(1, 1)), "sign_customs", true);

            // Moored classic Nile feluccas gently flanking the ferry dock
            BuildFelucca(wf, new Vector3(204f, -0.78f, 44f), 12f);
            BuildFelucca(wf, new Vector3(206f, -0.78f, 102f), -18f);

            // Operational El-Marsa Ferry #4 (FerryDeck pivot at EXACT (208, 0, 72)!)
            var ferry = new GameObject("FerryDeck").transform;
            ferry.SetParent(parent, false);
            ferry.position = new Vector3(208f, 0f, 72f);
            director.ferryDeck = ferry;

            // Chamfered steel hull (centered slightly east so bow sits at local x=-9.5 => world x=198.5)
            MeshObj("Steel_FerryHull", meshes["FerryHull"], new Vector3(0f, -0.95f, 0f), ferry, hullMat, Vector3.one, true);
            // Flat vehicle-width drivable steel deck flush at y=0.05
            Box("Steel_FerryDeckFloor", new Vector3(0f, 0.0f, 0f), new Vector3(19f, 0.14f, 11.2f), deckMat, ferry, true);
            // Side bulwark rails
            Box("Steel_BulwarkS", new Vector3(0f, 0.65f, -5.45f), new Vector3(18.6f, 1.15f, 0.28f), hullMat, ferry, true);
            Box("Steel_BulwarkN", new Vector3(0f, 0.65f, 5.45f), new Vector3(18.6f, 1.15f, 0.28f), hullMat, ferry, true);
            // Separate raised pedestrian gangway along north interior edge
            Box("Wood_PedGangway", new Vector3(-2f, 0.24f, 4.4f), new Vector3(16f, 0.12f, 1.4f), woodMat, ferry, true);
            Box("Steel_PedRail", new Vector3(-2f, 0.78f, 3.72f), new Vector3(16f, 0.96f, 0.08f), ironMat, ferry, false);

            // Hinged 10m-wide drivable vehicle bow ramp connecting quay x=188 smoothly to deck x=198.5!
            var rampPivot = new GameObject("FerryBowRamp").transform;
            rampPivot.SetParent(ferry, false);
            rampPivot.localPosition = new Vector3(-9.5f, 0.04f, 0f);
            Box("Steel_BowRamp", new Vector3(-5.25f, -0.02f, 0f), new Vector3(10.8f, 0.16f, 9.8f), deckMat, rampPivot, true);
            director.ferryBowRamp = rampPivot;

            // Upper wheelhouse bridge grounded solidly on lower steel deckhouse (zero floating gap!)
            Box("Steel_DeckhouseBase", new Vector3(6.8f, 1.0f, 0f), new Vector3(4.5f, 1.95f, 8.6f), hullMat, ferry, true);
            Box("DeckhouseDoor", new Vector3(4.52f, 1.0f, -2.1f), new Vector3(0.08f, 1.78f, 0.88f), ironMat, ferry, false);
            Box("Wheelhouse", new Vector3(6.8f, 3.4f, 0f), new Vector3(4.6f, 3.0f, 8.8f), cabinMat, ferry, true);
            Box("WheelhouseGlass", new Vector3(4.45f, 3.9f, 0f), new Vector3(0.08f, 1.25f, 7.6f), mats.EmissiveMat("Mat_BridgeGlow", new Color(1f, 0.78f, 0.45f), 1.4f), ferry, false);
            for (float mz = -2.5f; mz <= 2.5f; mz += 2.5f)
                Box("BridgeMullion", new Vector3(4.40f, 3.9f, mz), new Vector3(0.10f, 1.32f, 0.14f), ironMat, ferry, false);
            Box("WheelhouseRoof", new Vector3(6.8f, 5.0f, 0f), new Vector3(5.4f, 0.24f, 9.6f), ironMat, ferry, false);
            Box("RadarMast", new Vector3(6.6f, 6.4f, 0f), new Vector3(0.16f, 2.8f, 0.16f), ironMat, ferry, false);
            Box("RadarBar", new Vector3(6.6f, 7.6f, 0f), new Vector3(0.14f, 0.12f, 1.8f), ironMat, ferry, false);
            foreach (float lz in new[] { -4.46f, 4.46f })
                MeshObj("Lifebuoy", meshes["Cylinder12"], new Vector3(5.4f, 2.6f, lz), ferry, funnelMat, new Vector3(0.75f, 0.16f, 0.75f), false, Quaternion.Euler(90f, 0f, 0f));
            // Twin iconic funnels — strong distant landmark from CarStart!
            foreach (float fz in new[] { -3.0f, 3.0f })
            {
                MeshObj("Steel_Funnel", meshes["Cylinder12"], new Vector3(7.4f, 7.4f, fz), ferry, funnelMat, new Vector3(1.9f, 4.8f, 1.9f));
                MeshObj("Steel_FunnelBand", meshes["Cylinder12"], new Vector3(7.4f, 9.4f, fz), ferry, ironMat, new Vector3(2.0f, 0.8f, 2.0f));
            }
            // Ferry Arabic hull nameplate cleanly mounted on upper deckhouse fascia facing WEST (+90 deg)
            PlaceSign(ferry, "Sign_FerryHull", new Vector3(4.42f, 2.55f, 0f), Quaternion.Euler(0, 90, 0), 5.2f, 1.15f, "sign_ferry_hull");
            AddWarmLamp(ferry, new Vector3(0f, 5.2f, 0f), DistrictPalette.WarmTungsten, 30f, 44f, true);
            AddWarmLamp(ferry, new Vector3(-11f, 4.4f, -4.5f), DistrictPalette.DawnBlush, 24f, 28f, true);

            // Animated mooring ropes connecting quay bollards to ferry cleats
            foreach (float rz in new[] { -5.5f, 5.5f })
            {
                var rope = new GameObject($"MooringRope_{(rz < 0 ? "S" : "N")}").transform;
                rope.SetParent(wf, false);
                rope.position = new Vector3(190.6f, 0.82f, 72f + rz * 1.15f);
                var mesh = Box("Rope", new Vector3(4.8f, 0, 0), new Vector3(9.6f, 0.08f, 0.08f), ropeMat, rope, false);
                mesh.localRotation = Quaternion.Euler(0, rz < 0 ? -12f : 12f, -4f);
                ferryRopes.Add(rope);
            }

            // Ferry departure anchor (MUST remain stationary at exact (208, 0, 72)!)
            var ferryAnchor = new GameObject("Ferry").transform;
            ferryAnchor.SetParent(anchorsRoot, false);
            ferryAnchor.position = new Vector3(208f, 0f, 72f);
            director.ferryAnchor = ferryAnchor;
        }

        static void BuildFelucca(Transform parent, Vector3 pos, float yaw)
        {
            var g = Group("Felucca", parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            MeshObj("Wood_Hull", meshes["FeluccaHull"], Vector3.zero, g, mats.Surface("wood_crates", new Vector2(2, 1)));
            Box("Wood_Mast", new Vector3(0, 3.8f, 0.4f), new Vector3(0.14f, 6.8f, 0.14f), mats.Solid("Mat_Timber", DistrictPalette.TimberWarm), g, false);
            MeshObj("Sail", meshes["FeluccaSail"], Vector3.zero, g, mats.Solid("Mat_SailCream", new Color(0.76f, 0.72f, 0.64f), 0.1f));
        }

        static void BuildUrbanInfill(Transform parent)
        {
            var infill = Group("UrbanInfill", parent);
            var brick = mats.Surface("redbrick_raw", new Vector2(3, 2));
            var ochre = mats.Surface("plaster_ochre", new Vector2(2, 1.5f));
            var cream = mats.Surface("plaster_cream", new Vector2(2, 1.5f));
            var terra = mats.Surface("plaster_terracotta", new Vector2(2, 1.5f));
            var sage = mats.Surface("plaster_sage", new Vector2(2, 1.5f));
            var pavement = mats.Surface("pavement_slab", new Vector2(10, 10));
            var aptA = mats.Surface("facade_apartment_a", new Vector2(2, 1), null, 0.5f, 0.25f, 0f, 1.15f);
            var roof = mats.Surface("corrugated_steel", new Vector2(4, 3));
            var contBlue = mats.Surface("container_rust", new Vector2(2, 1));
            var tankMat = mats.Solid("Mat_WaterTank", new Color(0.58f, 0.60f, 0.62f), 0.35f, 0.2f);
            var trunkMat = mats.Solid("Mat_PalmTrunk", new Color(0.34f, 0.26f, 0.18f), 0.15f);
            var frondMat = mats.Solid("Mat_PalmFrond", new Color(0.20f, 0.32f, 0.18f), 0.18f);

            // Paved alley courts so side streets feel intentionally built, never empty concrete void
            Box("AlleyPaving_SW", new Vector3(-54f, 0.03f, -72f), new Vector3(54f, 0.06f, 44f), pavement, infill, true);
            Box("AlleyPaving_NW", new Vector3(-52f, 0.03f, 20f), new Vector3(52f, 0.06f, 52f), pavement, infill, true);
            Box("AlleyPaving_East", new Vector3(112f, 0.03f, -20f), new Vector3(58f, 0.06f, 130f), pavement, infill, true);

            // SW industrial quadrant between Market & Mill (z=-86..-56, x=-74..-32)
            InfillWarehouse(infill, new Vector3(-64f, 0f, -72f), 18f, 16f, 6.2f, brick, roof, tankMat);
            InfillWarehouse(infill, new Vector3(-40f, 0f, -72f), 16f, 14f, 5.4f, ochre, roof, tankMat);
            AddWarmLamp(infill, new Vector3(-52f, 4.6f, -72f), DistrictPalette.SodiumAmber, 22f, 22f, true);
            AddWarmLamp(infill, new Vector3(-68f, 4.4f, -72f), DistrictPalette.WarmTungsten, 22f, 24f, true);
            Box("SideAlleyWall_SW", new Vector3(-78f, 1.4f, -72f), new Vector3(0.45f, 2.8f, 14f), terra, infill, true);
            PlaceSign(infill, "Ad_Soap_SW", new Vector3(-55.2f, 2.8f, -72f), Quaternion.Euler(0, -90, 0), 2.4f, 3.0f, "sign_soap_ad");

            // NW courtyard warehouses between Market & Freight Office (z=0..44, x=-72..-32)
            InfillWarehouse(infill, new Vector3(-62f, 0f, 18f), 18f, 20f, 6.8f, cream, roof, tankMat);
            InfillWarehouse(infill, new Vector3(-38f, 0f, 26f), 14f, 16f, 7.6f, aptA, roof, tankMat);
            PlaceContainer(infill, new Vector3(-48f, 0f, 4f), 0f, contBlue);
            PlaceContainer(infill, new Vector3(-38f, 0f, 6f), 90f, contBlue);

            // East industrial district between MidConnector (x=76) & EastAve (x=148)
            InfillWarehouse(infill, new Vector3(112f, 0f, -66f), 28f, 18f, 8.2f, aptA, roof, tankMat);
            InfillWarehouse(infill, new Vector3(112f, 0f, -34f), 26f, 20f, 6.5f, terra, roof, tankMat);
            InfillWarehouse(infill, new Vector3(112f, 0f, 4f), 24f, 18f, 7.2f, ochre, roof, tankMat);
            InfillWarehouse(infill, new Vector3(112f, 0f, 38f), 28f, 16f, 6.0f, sage, roof, tankMat);
            AddWarmLamp(infill, new Vector3(92f, 5.2f, -52f), DistrictPalette.SodiumAmber, 22f, 22f, true);
            AddWarmLamp(infill, new Vector3(92f, 5.2f, -16f), DistrictPalette.SodiumAmber, 22f, 22f, true);
            AddWarmLamp(infill, new Vector3(92f, 5.2f, 22f), DistrictPalette.SodiumAmber, 22f, 22f, true);

            // Low Nile riverfront blocks south & north of ferry approach
            InfillWarehouse(infill, new Vector3(172f, 0f, 18f), 14f, 22f, 5.8f, ochre, roof, tankMat);
            InfillWarehouse(infill, new Vector3(172f, 0f, -24f), 14f, 24f, 6.4f, brick, roof, tankMat);
            InfillWarehouse(infill, new Vector3(172f, 0f, 102f), 14f, 18f, 6.2f, cream, roof, tankMat);

            // Classic Nile Corniche date palms framing the waterfront road (clear of lanes!)
            for (float px = -80f; px <= 160f; px += 40f)
            {
                if (Mathf.Abs(px + 20f) < 16f || Mathf.Abs(px - 44f) < 18f) continue;
                var palm = Group("NilePalm", infill);
                palm.position = new Vector3(px, 0f, 83.2f);
                MeshObj("Wood_Trunk", meshes["Cylinder12"], new Vector3(0, 4.2f, 0), palm, trunkMat, new Vector3(0.45f, 8.4f, 0.45f));
                for (int f = 0; f < 5; f++)
                {
                    float a = f * 72f;
                    var frond = Box("Frond", new Vector3(0, 8.4f, 0) + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.6f,
                        new Vector3(0.65f, 0.14f, 3.2f), frondMat, palm, false);
                    frond.localRotation = Quaternion.Euler(24f, a, 0f);
                }
            }
        }

        static void InfillWarehouse(Transform parent, Vector3 pos, float w, float d, float h, Material wallMat, Material roofMat, Material tankMat)
        {
            var g = Group("InfillBldg", parent);
            g.position = pos;
            Box("Walls", new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), wallMat, g, true);
            Box("Roof", new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.4f, 0.3f, d + 0.4f), roofMat, g, false);
            Box("Parapet", new Vector3(0, h + 0.48f, 0), new Vector3(w + 0.25f, 0.55f, d + 0.25f), wallMat, g, false);
            MeshObj("WaterTank", meshes["Cylinder12"], new Vector3(w * 0.22f, h + 1.4f, d * 0.15f), g, tankMat, new Vector3(1.6f, 1.5f, 1.6f));
            var allR = g.GetComponentsInChildren<Renderer>(true);
            var lod = g.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.02f, allR) });
            lod.RecalculateBounds();
        }

        static void BuildStorytellingPockets(Transform parent)
        {
            var wood = mats.Surface("wood_crates", new Vector2(1, 1));
            var steel = mats.Surface("corrugated_steel", new Vector2(2, 1));
            var iron = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.7f);
            var sage = mats.Surface("plaster_sage", new Vector2(2, 1));
            var brick = mats.Surface("redbrick_raw", new Vector2(2, 1));
            var tile = mats.Surface("tile_shopfloor", new Vector2(3, 3));
            var teaAmber = mats.EmissiveMat("Mat_TeaAmber", new Color(0.85f, 0.38f, 0.08f), 0.7f);
            var paperMat = mats.Solid("Mat_Newspaper", new Color(0.76f, 0.74f, 0.68f), 0.1f);
            var deckMat = mats.Solid("Mat_DashDark", new Color(0.14f, 0.14f, 0.16f), 0.4f, 0.3f);

            // Microbus Lay-by on north Corniche side (clear of road z=66..78)
            var mb = Group("MicrobusLayby", parent);
            mb.position = new Vector3(132f, 0f, 81.5f);
            Box("Steel_SignPole", new Vector3(-2.6f, 1.8f, -1.2f), new Vector3(0.12f, 3.6f, 0.12f), iron, mb, true);
            PlaceSign(mb, "Sign_Microbus", new Vector3(-2.6f, 3.0f, -1.32f), Quaternion.identity, 1.8f, 0.9f, "sign_microbus");
            Box("Steel_ShelterRoof", new Vector3(0f, 2.75f, 0.6f), new Vector3(5.6f, 0.16f, 2.4f), steel, mb, false);
            Box("Steel_PostL", new Vector3(-2.4f, 1.38f, 1.4f), new Vector3(0.12f, 2.76f, 0.12f), iron, mb, true);
            Box("Steel_PostR", new Vector3(2.4f, 1.38f, 1.4f), new Vector3(0.12f, 2.76f, 0.12f), iron, mb, true);
            Box("Wood_ConductorStool", new Vector3(1.8f, 0.28f, -0.4f), new Vector3(0.42f, 0.56f, 0.42f), wood, mb, true);
            AddWarmLamp(mb, new Vector3(0f, 2.55f, 0.4f), DistrictPalette.FluorescentCool, 14f, 14f, true);

            // Pocket #1: Abu Tarek Cassette Repair Stall (-68, 0, 46)
            var repair = Group("Pocket_CassetteRepair", parent);
            repair.position = new Vector3(-68f, 0f, 46f);
            Box("Floor", new Vector3(0f, 0.04f, 0f), new Vector3(5.4f, 0.08f, 4.4f), tile, repair, true);
            Box("BackWall", new Vector3(0f, 1.6f, 2.1f), new Vector3(5.4f, 3.2f, 0.28f), sage, repair, true);
            Box("SideWall", new Vector3(2.6f, 1.6f, 0f), new Vector3(0.28f, 3.2f, 4.4f), sage, repair, true);
            Box("Awning", new Vector3(0f, 2.85f, -0.6f), new Vector3(5.8f, 0.14f, 4.8f), steel, repair, false).localRotation = Quaternion.Euler(-8f, 0f, 0f);
            PlaceSign(repair, "Sign_Repair", new Vector3(0f, 3.15f, -2.05f), Quaternion.identity, 3.8f, 0.95f, "sign_repair");
            Box("Wood_Workbench", new Vector3(0f, 0.48f, 0.8f), new Vector3(3.2f, 0.96f, 0.85f), wood, repair, true);
            Box("CassetteDeck", new Vector3(-0.6f, 1.04f, 0.8f), new Vector3(0.46f, 0.16f, 0.28f), deckMat, repair, false);
            Box("SpeakerBox", new Vector3(0.8f, 1.12f, 0.8f), new Vector3(0.26f, 0.32f, 0.22f), deckMat, repair, false);
            AddWarmLamp(repair, new Vector3(0f, 2.45f, 0.2f), DistrictPalette.WarmTungsten, 14f, 16f, true);

            // Pocket #2: Quiet Tea Courtyard (92, 0, -38)
            var tea = Group("Pocket_TeaCourtyard", parent);
            tea.position = new Vector3(92f, 0f, -38f);
            Box("Floor", new Vector3(0f, 0.04f, 0f), new Vector3(7.4f, 0.08f, 7.4f), tile, tea, true);
            Box("LowWallW", new Vector3(-3.6f, 1.1f, 0f), new Vector3(0.32f, 2.2f, 7.4f), brick, tea, true);
            Box("LowWallN", new Vector3(0f, 1.1f, 3.6f), new Vector3(7.4f, 2.2f, 0.32f), brick, tea, true);
            Box("Wood_TeaTable", new Vector3(0f, 0.36f, 0f), new Vector3(1.1f, 0.72f, 1.1f), wood, tea, true);
            Box("BrassTray", new Vector3(0f, 0.74f, 0f), new Vector3(0.54f, 0.03f, 0.54f), mats.Solid("Mat_Brass", new Color(0.76f, 0.60f, 0.28f), 0.72f, 0.85f), tea, false);
            MeshObj("TeaGlassA", meshes["Cylinder12"], new Vector3(-0.12f, 0.81f, 0.06f), tea, teaAmber, new Vector3(0.08f, 0.12f, 0.08f));
            MeshObj("TeaGlassB", meshes["Cylinder12"], new Vector3(0.14f, 0.81f, -0.05f), tea, teaAmber, new Vector3(0.08f, 0.12f, 0.08f));
            Box("Newspaper", new Vector3(0.28f, 0.74f, 0.28f), new Vector3(0.32f, 0.02f, 0.24f), paperMat, tea, false);
            Box("Wood_StoolA", new Vector3(-0.95f, 0.24f, 0f), new Vector3(0.4f, 0.48f, 0.4f), wood, tea, true);
            Box("Wood_StoolB", new Vector3(0.95f, 0.24f, 0f), new Vector3(0.4f, 0.48f, 0.4f), wood, tea, true);
            AddWarmLamp(tea, new Vector3(0f, 3.0f, 0f), DistrictPalette.WarmTungsten, 14f, 15f, true);
            // Warm corner wall lantern on LowWallW facing South/East inviting entry
            Box("TeaLanternHousing", new Vector3(-3.35f, 2.35f, -3.55f), new Vector3(0.18f, 0.24f, 0.18f), mats.BulbAmberMat, tea, false);
            AddWarmLamp(tea, new Vector3(-3.1f, 2.35f, -3.8f), DistrictPalette.SodiumAmber, 12f, 12f, true);
        }

        static void BuildSurfaceDecals(Transform parent)
        {
            var decals = Group("OilStainDecals", parent);
            (Vector3 pos, float size, float yaw)[] spots =
            {
                (new(-123f, 0.04f, -115f), 4.6f, 12f),
                (new(-74f, 0.04f, -104f), 4.2f, 45f),
                (new(-94f, 0.04f, -115f), 5.0f, 90f),
                (new(-20f, 0.075f, 73f), 4.4f, 18f),
                (new(45f, 0.04f, 12f), 5.2f, 35f),
                (new(34f, 0.04f, 28f), 3.6f, 70f),
                (new(148f, 0.04f, -35f), 4.2f, 5f),
                (new(172f, 0.04f, 72f), 4.8f, 110f),
                (new(-125f, 0.055f, -24f), 3.8f, 8f),
                (new(-110f, 0.042f, -47f), 4.4f, 15f)
            };
            foreach (var s in spots)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "OilDecal";
                q.transform.SetParent(decals, false);
                q.transform.localPosition = s.pos;
                q.transform.localRotation = Quaternion.Euler(90f, s.yaw, 0f);
                q.transform.localScale = new Vector3(s.size, s.size * 0.72f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = mats.OilDecalMat;
                Object.DestroyImmediate(q.GetComponent<Collider>());
            }

            // Reusable wear/grime/fastener atlas decals on key masonry walls (saved mesh assets, zero unsaved Instantiate!)
            var wears = Group("WearAtlasDecals", parent);
            void PlaceWear(Vector3 p, Quaternion r, float sx, float sy, string meshKey)
            {
                MeshObj("WearDecal", meshes[meshKey], p, wears, mats.WearAtlasMat, new Vector3(sx, sy, 1f), false, r);
            }
            PlaceWear(new(-123.80f, 1.9f, -29.2f), Quaternion.Euler(0, -90, 0), 2.2f, 2.2f, "WearQuadQ2"); // rain drip
            PlaceWear(new(-123.3f, 0.9f, -19.0f), Quaternion.Euler(0, -90, 0), 1.4f, 1.4f, "WearQuadQ1");  // peeling plaster
            PlaceWear(new(-134.7f, 1.2f, -22.0f), Quaternion.Euler(0, -90, 0), 1.8f, 1.8f, "WearQuadQ4");  // riveted patch
            PlaceWear(new(-126.5f, 0.056f, -24.0f), Quaternion.Euler(90, 0, 0), 3.6f, 1.8f, "WearQuadQ3"); // trolley scuff
            PlaceWear(new(-112.0f, 0.044f, -95.0f), Quaternion.Euler(90, 22f, 0), 4.8f, 2.2f, "WearQuadQ3"); // delivery turn tyre wear
            PlaceWear(new(-113.0f, 0.044f, -55.0f), Quaternion.Euler(90, -14f, 0), 4.2f, 2.0f, "WearQuadQ3"); // shade entry turn scuff
        }

        static void BuildRooftopLife(Transform parent, Vector3 basePos, float w, float d, Material concMat, Material brickMat, Material ironMat, Material tankMat, Material[] laundryMats, bool hasLaundry)
        {
            var g = Group("RooftopLife", parent);
            g.position = basePos;
            // Coping parapet edges
            Box("ParapetF", new Vector3(0, 0.25f, -d * 0.5f), new Vector3(w + 0.4f, 0.5f, 0.28f), concMat, g, false);
            Box("ParapetB", new Vector3(0, 0.25f, d * 0.5f), new Vector3(w + 0.4f, 0.5f, 0.28f), concMat, g, false);
            // Exposed unfinished corner columns + rebar stubs
            foreach (float cx in new[] { -w * 0.42f, w * 0.42f })
            {
                Box("RoofStubCol", new Vector3(cx, 0.9f, d * 0.35f), new Vector3(0.34f, 1.8f, 0.34f), concMat, g, false);
                Box("RoofRebar", new Vector3(cx, 2.1f, d * 0.35f), new Vector3(0.05f, 0.7f, 0.05f), ironMat, g, false);
            }
            // Water tank & retired satellite dish
            MeshObj("RoofWaterTank", meshes["Cylinder12"], new Vector3(w * 0.24f, 0.85f, d * 0.12f), g, tankMat, new Vector3(1.5f, 1.4f, 1.5f));
            var dish = Group("RoofSatDish", g);
            dish.localPosition = new Vector3(-w * 0.28f, 0.9f, -d * 0.2f);
            dish.localRotation = Quaternion.Euler(-24f, 35f, 0f);
            MeshObj("DishPost", meshes["Cylinder12"], new Vector3(0, -0.35f, 0), dish, ironMat, new Vector3(0.08f, 0.7f, 0.08f));
            MeshObj("DishBowl", meshes["Cone12"], Vector3.zero, dish, tankMat, new Vector3(1.1f, 0.28f, 1.1f));
            // Grounded twin-pole clothesline with varied hanging laundry
            if (hasLaundry)
            {
                Box("LinePostL", new Vector3(-2.1f, 0.95f, -d * 0.34f), new Vector3(0.07f, 1.9f, 0.07f), ironMat, g, false);
                Box("LinePostR", new Vector3(1.5f, 0.95f, -d * 0.34f), new Vector3(0.07f, 1.9f, 0.07f), ironMat, g, false);
                Box("LineWire", new Vector3(-0.3f, 1.72f, -d * 0.34f), new Vector3(3.6f, 0.03f, 0.03f), ironMat, g, false);
                for (int i = 0; i < 3; i++)
                    Box("RoofLaundry", new Vector3(-1.35f + i * 1.05f, 1.32f, -d * 0.34f), new Vector3(0.58f, 0.74f, 0.04f), laundryMats[i % laundryMats.Length], g, false);
            }
        }

        static void BuildReflectionProbes(Transform parent)
        {
            var probes = Group("ReflectionProbes", parent);
            (string name, Vector3 pos, Vector3 size)[] defs =
            {
                ("Probe_Boulevard", new(-118f, 2.2f, -115f), new(84f, 16f, 34f)),
                ("Probe_Yard", new(44f, 2.5f, 14f), new(64f, 18f, 52f)),
                ("Probe_Corniche", new(172f, 3.0f, 72f), new(70f, 20f, 44f))
            };
            foreach (var d in defs)
            {
                var go = new GameObject(d.name);
                go.transform.SetParent(probes, false);
                go.transform.position = d.pos;
                var rp = go.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                rp.resolution = 128;
                rp.hdr = true;
                rp.boxProjection = false;
                rp.size = d.size;
                rp.intensity = 0.85f;
            }
        }

        static void BuildUtilityLines(Transform parent)
        {
            var wireMat = mats.Solid("Mat_WireBlack", new Color(0.08f, 0.09f, 0.10f), 0.3f);
            float[] xs = { -160f, -130f, -102f, -68f, -35f, 0f, 35f, 70f };
            for (int i = 0; i < xs.Length - 1; i++)
            {
                if (Mathf.Abs(xs[i] + 102f) < 1f) continue; // skip across railway clearance
                Vector3 a = new(xs[i], 7.4f, -122.4f);
                Vector3 b = new(xs[i + 1], 7.4f, -122.4f);
                Vector3 mid = (a + b) * 0.5f + Vector3.down * 0.45f;
                var seg = Box("Wire", mid, new Vector3(Vector3.Distance(a, b), 0.035f, 0.035f), wireMat, parent, false);
                seg.LookAt(b);
                seg.Rotate(0, 90, 0);
            }
        }

        static void BuildAnchorsAndGameplayData(Transform anchorsRoot, DistrictDirector director)
        {
            director.spawnPoint = Anchor(anchorsRoot, "Spawn", new Vector3(-122f, 0f, -117f), 40f);
            director.carStart = Anchor(anchorsRoot, "CarStart", new Vector3(-123f, 0f, -115f), 90f);
            director.millAnchor = Anchor(anchorsRoot, "Mill", new Vector3(5f, 0f, -47f), 0f);
            director.marketAnchor = Anchor(anchorsRoot, "Market", new Vector3(-110f, 0f, 34f), 0f);
            director.payrollAnchor = Anchor(anchorsRoot, "Payroll", new Vector3(-20f, 0.06f, 73f), 0f);
            director.vanStop = Anchor(anchorsRoot, "VanStop", new Vector3(45f, 0f, 12f), 90f);
            director.vanDoor = Anchor(anchorsRoot, "VanDoor", new Vector3(42f, 0f, 12f), 90f);

            // Parking (24 oriented clear bays; bays 0..11 prioritize Action's default budget incl. guaranteed car near VanStop!)
            var parking = Group("Parking", anchorsRoot);
            (Vector3 pos, float yaw)[] bays =
            {
                (new(-118f, 0f, -111.5f), 90f), // 0 Taxi near Spawn
                (new(56f, 0f, 67.5f), 90f),     // 1 Pickup guaranteed near Bonded Yard exit
                (new(104f, 0f, 75.5f), 90f),    // 2 Coach on Corniche
                (new(34f, 0f, 28f), 0f),        // 3 Sedan right in Bonded Yard for retry!
                (new(-136f, 0f, -119f), 90f),
                (new(-148f, 0f, 24f), 0f),
                (new(-148f, 0f, 44f), 0f),
                (new(22f, 0f, -66f), 0f),
                (new(-12f, 0f, -66f), 0f),
                (new(76f, 0f, -68f), 0f),
                (new(76f, 0f, -40f), 0f),
                (new(148f, 0f, 12f), 0f),
                (new(148f, 0f, 40f), 0f),
                (new(-62f, 0f, 75.5f), 90f),
                (new(12f, 0f, 75.5f), 90f),
                (new(132f, 0f, 68f), 90f),
                (new(-155f, 0f, -119f), 90f),
                (new(-76f, 0f, -119f), 90f),
                (new(-24f, 0f, -119f), 90f),
                (new(36f, 0f, -119f), 90f),
                (new(112f, 0f, -119f), 90f),
                (new(148f, 0f, -68f), 0f),
                (new(-152f, 0f, -52f), 0f),
                (new(44f, 0f, 48f), 0f)
            };
            for (int i = 0; i < bays.Length; i++)
                Anchor(parking, $"Bay_{i:00}", bays[i].pos, bays[i].yaw);
            director.parkingBays = parking;

            // LaneNodes (5 closed traffic loops on clear 12m paved roads, Coach-safe clearance)
            var lanes = Group("LaneNodes", anchorsRoot);
            void AddLoop(string name, Vector3[] pts)
            {
                var lg = Group(name, lanes);
                for (int i = 0; i < pts.Length; i++) Anchor(lg, $"Node_{i:00}", pts[i], 0f);
            }
            AddLoop("LoopEast", new Vector3[] { new(76f, 0f, -112.5f), new(145.5f, 0f, -112.5f), new(145.5f, 0f, 69.5f), new(76f, 0f, 69.5f) });
            AddLoop("LoopEastCounter", new Vector3[] { new(150.5f, 0f, -117.5f), new(78.5f, 0f, -117.5f), new(78.5f, 0f, 74.5f), new(150.5f, 0f, 74.5f) });
            AddLoop("LoopWest", new Vector3[] { new(-152f, 0f, -115f), new(76f, 0f, -115f), new(76f, 0f, 72f), new(-152f, 0f, 72f) });
            AddLoop("LoopGrand", new Vector3[] { new(-149.5f, 0f, -112.5f), new(145.5f, 0f, -112.5f), new(145.5f, 0f, 69.5f), new(-149.5f, 0f, 69.5f) });
            AddLoop("LoopMarketService", new Vector3[] { new(-152f, 0f, -115f), new(-110f, 0f, -115f), new(-110f, 0f, 72f), new(-152f, 0f, 72f) });
            director.laneNodes = lanes;

            // Patrol (10 clear points > 28m from Spawn)
            var patrol = Group("Patrol", anchorsRoot);
            Vector3[] pat =
            {
                new(5f, 0f, -52f), new(5f, 0f, -20f),
                new(5f, 0f, 6f), new(38f, 0f, 6f),
                new(48f, 0f, 18f), new(44f, 0f, 34f),
                new(28f, 0f, 52f), new(-4f, 0f, 72f),
                new(-42f, 0f, 72f), new(-82f, 0f, 52f)
            };
            for (int i = 0; i < pat.Length; i++) Anchor(patrol, $"Patrol_{i:00}", pat[i], 0f);
            director.patrolPoints = patrol;

            // Cover (20 tactical forward-facing cover points near barriers, containers, looms)
            var cover = Group("Cover", anchorsRoot);
            Vector3[] cov =
            {
                new(31f, 0f, 4.5f), new(36f, 0f, 20.5f), new(53f, 0f, 21.5f), new(54f, 0f, 5.5f),
                new(22f, 0f, 26.5f), new(36f, 0f, 42.5f), new(26f, 0f, 14f), new(62f, 0f, 12f),
                new(-2f, 0f, -34f), new(12f, 0f, -34f), new(-2f, 0f, -22f), new(12f, 0f, -22f),
                new(-14f, 0f, -35f), new(20f, 0f, -31f), new(-108f, 0f, 10f), new(-112f, 0f, 26f),
                new(-108f, 0f, 42f), new(-28f, 0f, 68f), new(-12f, 0f, 68f), new(172f, 0f, 64f)
            };
            for (int i = 0; i < cov.Length; i++) Anchor(cover, $"Cover_{i:00}", cov[i], 0f);
            director.coverPoints = cover;

            // Pedestrians (10 distinct closed sidewalk/courtyard/market loops)
            var peds = Group("Pedestrians", anchorsRoot);
            void AddPedLoop(string name, Vector3[] pts)
            {
                var pg = Group(name, peds);
                for (int i = 0; i < pts.Length; i++) Anchor(pg, $"P_{i}", pts[i], 0f);
            }
            AddPedLoop("MarketWalkers", new Vector3[] { new(-114f, 0f, -26f), new(-114f, 0f, 52f), new(-106f, 0f, 52f), new(-106f, 0f, -26f) });
            AddPedLoop("CornicheWalkers", new Vector3[] { new(-130f, 0f, 80f), new(170f, 0f, 80f), new(170f, 0f, 82f), new(-130f, 0f, 82f) });
            AddPedLoop("BoulevardWalkers", new Vector3[] { new(-160f, 0f, -123.5f), new(-104f, 0f, -123.5f), new(-104f, 0f, -125f), new(-160f, 0f, -125f) });
            AddPedLoop("BakeryQueueLoop", new Vector3[] { new(-144.5f, 0f, -104.5f), new(-136.5f, 0f, -104.5f), new(-136.5f, 0f, -106.5f), new(-144.5f, 0f, -106.5f) });
            AddPedLoop("MillShiftLoop", new Vector3[] { new(-16f, 0f, -98f), new(28f, 0f, -98f), new(28f, 0f, -48f), new(-16f, 0f, -48f) });
            AddPedLoop("FreightYardLoop", new Vector3[] { new(-34f, 0f, 47.5f), new(18f, 0f, 47.5f), new(18f, 0f, 50.5f), new(-34f, 0f, 50.5f) });
            AddPedLoop("EastAlleyLoop", new Vector3[] { new(86f, 0f, -80f), new(138f, 0f, -80f), new(138f, 0f, 54f), new(86f, 0f, 54f) });
            AddPedLoop("WestAlleyLoop", new Vector3[] { new(-75.5f, 0f, -83f), new(-29.5f, 0f, -83f), new(-29.5f, 0f, -56f), new(-75.5f, 0f, -56f) });
            AddPedLoop("FerryWaitLoop", new Vector3[] { new(172f, 0f, 64.5f), new(184.5f, 0f, 64.5f), new(184.5f, 0f, 61.5f), new(172f, 0f, 61.5f) });
            AddPedLoop("MicrobusSidewalkLoop", new Vector3[] { new(112f, 0f, 79.3f), new(144f, 0f, 79.3f), new(144f, 0f, 79.7f), new(112f, 0f, 79.7f) });
            director.pedestrianPaths = peds;

            // StreetStops (22 optional facing markers using exact agreed prefixes: Vendor_, Queue_, Workshop_, Wait_)
            var stops = Group("StreetStops", anchorsRoot);
            (string name, Vector3 pos, float yaw)[] stopDefs =
            {
                ("Queue_Bakery_01", new(-140.5f, 0f, -103.0f), 0f),
                ("Queue_Bakery_02", new(-140.5f, 0f, -104.2f), 0f),
                ("Queue_Bakery_03", new(-140.5f, 0f, -105.4f), 0f),
                ("Vendor_Grocer", new(-130.5f, 0f, -103.2f), 180f),
                ("Workshop_Mechanic_01", new(-74f, 0f, -103.0f), 0f),
                ("Workshop_Mechanic_02", new(-71.2f, 0f, -102.6f), -90f),
                ("Wait_CrossingKeeper", new(-101f, 0f, -108.6f), 180f),
                ("Vendor_Market_01", new(-119.5f, 0f, -16.5f), 90f),
                ("Vendor_Market_02", new(-119.5f, 0f, 2.5f), 90f),
                ("Vendor_Market_03", new(-119.5f, 0f, 21.5f), 90f),
                ("Vendor_Market_04", new(-100.5f, 0f, -7.0f), -90f),
                ("Vendor_Market_05", new(-100.5f, 0f, 12.0f), -90f),
                ("Vendor_Market_06", new(-100.5f, 0f, 31.0f), -90f),
                ("Vendor_Unloading", new(-119.5f, 0f, -24.0f), -90f),
                ("Vendor_CassetteRepair", new(-68f, 0f, 44.8f), 180f),
                ("Wait_TeaCourtyard_A", new(90.5f, 0f, -38.8f), 35f),
                ("Wait_TeaCourtyard_B", new(93.5f, 0f, -38.8f), -35f),
                ("Wait_MillShift_01", new(1.5f, 0f, -43.5f), 180f),
                ("Wait_MillShift_02", new(8.5f, 0f, -43.5f), 180f),
                ("Wait_Microbus_01", new(131.5f, 0f, 80.2f), 180f),
                ("Wait_Microbus_02", new(133.2f, 0f, 80.2f), 180f),
                ("Wait_FerryTicket", new(176f, 0f, 61.5f), 180f)
            };
            foreach (var sd in stopDefs)
                Anchor(stops, sd.name, sd.pos, sd.yaw);
            director.streetStops = stops;

            // MapStreets (ordered road centerline children, NO renderers, NO colliders)
            var mapStreets = Group("MapStreets", anchorsRoot);
            void AddMapStreet(string name, Vector3[] pts)
            {
                var st = Group(name, mapStreets);
                for (int i = 0; i < pts.Length; i++) Anchor(st, $"P_{i:00}", pts[i], 0f);
            }
            AddMapStreet("Boulevard", new Vector3[] { new(-230f, 0f, -115f), new(186f, 0f, -115f) });
            AddMapStreet("Corniche", new Vector3[] { new(-220f, 0f, 72f), new(190f, 0f, 72f) });
            AddMapStreet("WestAve", new Vector3[] { new(-152f, 0f, -115f), new(-152f, 0f, 72f) });
            AddMapStreet("MarketPlaza", new Vector3[] { new(-110f, 0f, -115f), new(-110f, 0f, 72f) });
            AddMapStreet("MillDrive", new Vector3[] { new(5f, 0f, -115f), new(5f, 0f, -42f) });
            AddMapStreet("YardRoad", new Vector3[] { new(44f, 0f, 12f), new(44f, 0f, 72f) });
            AddMapStreet("MidConnector", new Vector3[] { new(76f, 0f, -115f), new(76f, 0f, 72f) });
            AddMapStreet("EastAve", new Vector3[] { new(148f, 0f, -115f), new(148f, 0f, 72f) });
            director.mapStreets = mapStreets;

            // MarketLife contract (exact direct children required by Action & Director)
            var marketLife = Group("MarketLife", anchorsRoot);
            Anchor(marketLife, "BreadQueue", new Vector3(-140.5f, 0f, -103.0f), 0f);
            Anchor(marketLife, "UnloadStart", new Vector3(-129.0f, 0f, -24.0f), 90f);
            Anchor(marketLife, "UnloadEnd", new Vector3(-117.5f, 0f, -24.0f), 90f);
            Anchor(marketLife, "Witness", new Vector3(-116.5f, 0f, -40.5f), 65f);
            Anchor(marketLife, "Lookout", new Vector3(-104.2f, 0f, -34.0f), 180f);
            Anchor(marketLife, "FuseBox", new Vector3(-123.35f, 1.35f, -31.5f), 90f);
            Anchor(marketLife, "GateUse", new Vector3(-122.4f, 0f, -16.8f), -90f);
            Anchor(marketLife, "PickupStop", new Vector3(-103.5f, 0f, -49.0f), 0f);
            Anchor(marketLife, "RoofWatch", new Vector3(-87.7f, 3.9f, 44.0f), -90f);
            Anchor(marketLife, "StairDoor", new Vector3(-87.7f, 0f, 25.0f), 0f);

            // GateLeaf: ACTUAL movable hinged door subtree w/ blocking BoxCollider!
            // Closed yaw=180 (leaf extends local +Z = world -Z across z=-15.6..-18.0 at x=-123.6)
            // Rotate +90 deg local Y (Euler 0,270,0) -> swings West (-X) cleanly into brick recess!
            var gateLeaf = new GameObject("GateLeaf").transform;
            gateLeaf.SetParent(marketLife, false);
            gateLeaf.position = new Vector3(-123.6f, 0f, -15.6f);
            gateLeaf.rotation = Quaternion.Euler(0f, 180f, 0f);
            var gateMat = mats.Surface("shutter_rust", new Vector2(1, 1));
            var gateFrame = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.4f, 0.7f);
            Box("Steel_GateLeafPanel", new Vector3(0f, 1.15f, 1.2f), new Vector3(0.10f, 2.26f, 2.34f), gateMat, gateLeaf, false);
            Box("Steel_GateLeafFrameT", new Vector3(0f, 2.24f, 1.2f), new Vector3(0.14f, 0.10f, 2.40f), gateFrame, gateLeaf, false);
            Box("Steel_GateLeafFrameB", new Vector3(0f, 0.08f, 1.2f), new Vector3(0.14f, 0.12f, 2.40f), gateFrame, gateLeaf, false);
            Box("GateLatch", new Vector3(-0.09f, 1.05f, 2.12f), new Vector3(0.08f, 0.18f, 0.14f), gateFrame, gateLeaf, false);
            var gateCol = gateLeaf.gameObject.AddComponent<BoxCollider>();
            gateCol.center = new Vector3(0f, 1.15f, 1.2f);
            gateCol.size = new Vector3(0.16f, 2.28f, 2.38f);
            director.marketLife = marketLife;

            // MapBlocks (flat oriented footprint markers, local X/Z scale in metres, unit-scale root, NO renderers/colliders)
            var mapBlocks = Group("MapBlocks", anchorsRoot);
            (string name, Vector3 pos, float sx, float sz, float yaw)[] blocks =
            {
                ("Blk_SouthBlvdW", new(-150f, 0f, -133f), 90f, 14f, 0f),
                ("Blk_SouthBlvdM", new(-35f, 0f, -133f), 95f, 14f, 0f),
                ("Blk_SouthBlvdE", new(90f, 0f, -133f), 115f, 14f, 0f),
                ("Blk_Bakery", new(-140.5f, 0f, -96f), 9f, 8f, 0f),
                ("Blk_Grocer", new(-130.5f, 0f, -97f), 9f, 8f, 0f),
                ("Blk_AutoShop", new(-74f, 0f, -97f), 12f, 9f, 0f),
                ("Blk_MarketW", new(-124f, 0f, 12f), 8f, 82f, 0f),
                ("Blk_MarketE", new(-96f, 0f, 12f), 8f, 82f, 0f),
                ("Blk_MarketOffice", new(-129f, 0f, 14f), 9f, 8f, 0f),
                ("Blk_MarketGrocer", new(-129f, 0f, -35f), 10f, 14f, 0f),
                ("Blk_MarketRepairShop", new(-129.5f, 0f, -5f), 11f, 14f, 0f),
                ("Blk_TextileMill", new(5f, 0f, -22f), 46f, 40f, 0f),
                ("Blk_FreightOffice", new(-10f, 0f, 59f), 11f, 12f, 0f),
                ("Blk_CustomsGate", new(10f, 0f, 22f), 8f, 7f, 0f),
                ("Blk_SW_A", new(-64f, 0f, -72f), 18f, 16f, 0f),
                ("Blk_SW_B", new(-40f, 0f, -72f), 16f, 14f, 0f),
                ("Blk_NW_A", new(-62f, 0f, 18f), 18f, 20f, 0f),
                ("Blk_NW_B", new(-38f, 0f, 26f), 14f, 16f, 0f),
                ("Blk_East_1", new(112f, 0f, -66f), 28f, 18f, 0f),
                ("Blk_East_2", new(112f, 0f, -34f), 26f, 20f, 0f),
                ("Blk_East_3", new(112f, 0f, 4f), 24f, 18f, 0f),
                ("Blk_East_4", new(112f, 0f, 38f), 28f, 16f, 0f),
                ("Blk_BlvdEastApt", new(112f, 0f, -96f), 54f, 12f, 0f),
                ("Blk_River_S1", new(172f, 0f, -24f), 14f, 24f, 0f),
                ("Blk_River_S2", new(172f, 0f, 18f), 14f, 22f, 0f),
                ("Blk_TicketOffice", new(176f, 0f, 56f), 9f, 7.5f, 0f),
                ("Blk_HarborCustoms", new(176f, 0f, 88f), 11f, 8f, 0f),
                ("Blk_FerryDeck", new(208f, 0f, 72f), 19f, 11.2f, 0f)
            };
            foreach (var bl in blocks)
            {
                var bt = Anchor(mapBlocks, bl.name, bl.pos, bl.yaw);
                bt.localScale = new Vector3(bl.sx, 1f, bl.sz);
            }
            director.mapBlocks = mapBlocks;
        }

        static void BuildVehicleTemplates(Transform templatesRoot, DistrictDirector director)
        {
            director.sedanModel = DistrictVehicleBuilder.Build("SedanModel", VehicleKind.Sedan, templatesRoot, mats, meshes, true);
            director.vanModel = DistrictVehicleBuilder.Build("VanModel", VehicleKind.Van, templatesRoot, mats, meshes, true);
            director.taxiModel = DistrictVehicleBuilder.Build("TaxiModel", VehicleKind.Taxi, templatesRoot, mats, meshes, true);
            director.pickupModel = DistrictVehicleBuilder.Build("PickupModel", VehicleKind.Pickup, templatesRoot, mats, meshes, true);
            director.coachModel = DistrictVehicleBuilder.Build("CoachModel", VehicleKind.Coach, templatesRoot, mats, meshes, true);
        }

        static void BuildLightingAndVolume(Transform parent, DistrictLighting lighting)
        {
            var sunGo = new GameObject("KeyLight_PredawnDawn");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(22f, -72f, 0f); // angled low from the east over Nile
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = DistrictPalette.KeyMoonDawn;
            sun.intensity = 1.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            lighting.keyLight = sun;
            lighting.skyMaterial = mats.SkyMat;

            var volGo = new GameObject("GlobalVolume_ElMarsa");
            volGo.transform.SetParent(parent, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = mats.VolumeProfile;
            lighting.globalVolume = vol;
        }

        static void BuildWeather(Transform parent, DistrictWeather weather)
        {
            weather.rainNear = CreateRainSystem(parent, "RainNear", 340f, new Vector3(26f, 2f, 26f), 1.05f, 0.025f);
            weather.rainFar = CreateRainSystem(parent, "RainFar", 220f, new Vector3(58f, 3f, 58f), 1.6f, 0.035f);

            var splashGo = new GameObject("PuddleSplashes");
            splashGo.transform.SetParent(parent, false);
            var ps = splashGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.25f;
            main.startSpeed = 1.4f;
            main.startSize = 0.14f;
            main.startColor = new Color(0.75f, 0.82f, 0.88f, 0.42f);
            main.maxParticles = 140;
            var em = ps.emission; em.rateOverTime = 55f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(22f, 0.1f, 22f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats.RainMat;
            weather.puddleSplash = ps;
        }

        static ParticleSystem CreateRainSystem(Transform parent, string name, float rate, Vector3 box, float length, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 19f;
            main.startSize = width;
            main.startColor = new Color(0.72f, 0.80f, 0.88f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.x = 1.6f; vel.z = -0.8f;
            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.velocityScale = 0.055f;
            ren.lengthScale = length * 12f;
            ren.sharedMaterial = mats.RainMat;
            return ps;
        }

        static ParticleSystem CreateSteamPlume(Transform parent, Vector3 pos)
        {
            var go = new GameObject("SteamPlume");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 3.2f;
            main.startSpeed = 1.3f;
            main.startSize = 1.4f;
            main.startColor = new Color(0.76f, 0.80f, 0.84f, 0.22f);
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 8f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 20f; shape.radius = 0.45f;
            var colOverLife = ps.sizeOverLifetime; colOverLife.enabled = true;
            colOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.8f)));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats.SteamMat;
            return ps;
        }

        static void BuildAudio(Transform parent, DistrictAudio audio)
        {
            audio.rainStreet = MakeAudio(parent, "RainStreet", "rain_street", Vector3.zero, 0f, 1f, true, out var sf);
            audio.rainStreetFilter = sf;
            audio.rainMetalRoof = MakeAudio(parent, "RainMetalRoof", "rain_metal_roof", Vector3.zero, 0f, 1f, true, out var mf);
            audio.rainMetalFilter = mf;
            audio.rainCarRoof = MakeAudio(parent, "RainCarRoof", "rain_car_roof", Vector3.zero, 0f, 1f, true, out _);

            audio.trainWheels = MakeAudio(parent, "TrainWheels", "train_wheels", new Vector3(-94f, 2f, -115f), 1f, 75f, true, out _);
            audio.barrierMotor = MakeAudio(parent, "BarrierMotor", "barrier_motor", new Vector3(-97f, 1.5f, -121f), 1f, 38f, true, out _);
            audio.crossingBell = MakeAudio(parent, "CrossingBell", "crossing_bell", new Vector3(-90.5f, 3f, -121.5f), 1f, 52f, true, out _);
            audio.textileLoomA = MakeAudio(parent, "TextileLoomA", "textile_loom", new Vector3(-4f, 1.5f, -26f), 1f, 36f, true, out _);
            audio.textileLoomB = MakeAudio(parent, "TextileLoomB", "textile_loom", new Vector3(14f, 1.5f, -18f), 1f, 36f, true, out _);
            audio.marketAmbience = MakeAudio(parent, "MarketAmbience", "market_ambience", new Vector3(-110f, 2f, 18f), 1f, 50f, true, out _);
            audio.generatorHum = MakeAudio(parent, "GeneratorHum", "generator_hum", new Vector3(58f, 1.5f, 32f), 1f, 34f, true, out _);
            audio.riverSlap = MakeAudio(parent, "RiverSlap", "river_slap", new Vector3(195f, 0f, 72f), 1f, 55f, true, out _);
            audio.dockChain = MakeAudio(parent, "DockChain", "dock_chain", new Vector3(192f, 1f, 66f), 1f, 32f, true, out _);
            audio.bakeryOven = MakeAudio(parent, "BakeryOven", "bakery_oven", new Vector3(-148f, 1.5f, -97f), 1f, 26f, true, out _);
            audio.workshopClink = MakeAudio(parent, "WorkshopClink", "workshop_clink", new Vector3(-74f, 1.5f, -97f), 1f, 26f, true, out _);
            audio.ferryIdle = MakeAudio(parent, "FerryIdle", "ferry_idle", new Vector3(212f, 1.5f, 72f), 1f, 44f, true, out _);
            audio.ferryHorn = MakeAudio(parent, "FerryHorn", "ferry_horn", new Vector3(212f, 6f, 72f), 1f, 140f, false, out _);
            audio.thunderSource = MakeAudio(parent, "Thunder", "thunder_distant", new Vector3(120f, 30f, 40f), 0f, 250f, false, out _);
            audio.grocerRoom = MakeAudio(parent, "GrocerRoom", "grocer_room", new Vector3(-129f, 1.5f, -35f), 1f, 16f, true, out _);
            audio.repairRoom = MakeAudio(parent, "RepairRoom", "repair_room", new Vector3(-129.5f, 1.6f, -5f), 1f, 18f, true, out _);
            audio.marketVent = MakeAudio(parent, "MarketVent", "market_vent", new Vector3(-124.0f, 3.1f, -28.0f), 1f, 20f, true, out _);
            audio.unloadingDistant = MakeAudio(parent, "UnloadingDistant", "unloading_distant", new Vector3(-123.5f, 1.2f, -24.0f), 1f, 28f, true, out _);
        }

        static void MarkStaticRecursive(Transform node, Transform skipSubtree)
        {
            // Notice: avoid setting non-static Renderers under animated groups
            static bool SkipName(string n) => n.StartsWith("Pry_") || n.StartsWith("GateLeaf") || n.StartsWith("MooringRope");
            if (!node || node == skipSubtree || SkipName(node.name)) return;
            node.gameObject.isStatic = true;
            foreach (Transform c in node)
                MarkStaticRecursive(c, skipSubtree);
        }

        static AudioSource MakeAudio(Transform parent, string name, string clipName, Vector3 pos, float spatial, float maxDist, bool loop, out AudioLowPassFilter lpf)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/DistrictUnit/Audio/{clipName}.wav");
            src.spatialBlend = spatial;
            src.minDistance = 5f;
            src.maxDistance = maxDist;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.dopplerLevel = 0f;
            src.playOnAwake = false;
            src.loop = loop;
            src.volume = loop && spatial > 0.5f ? 0.34f : 0f;
            lpf = go.AddComponent<AudioLowPassFilter>();
            lpf.cutoffFrequency = 18000f;
            return src;
        }

        static void PlaceContainer(Transform parent, Vector3 pos, float yaw, Material mat)
        {
            var c = Box("Steel_Container", pos + Vector3.up * 1.3f, new Vector3(6.1f, 2.6f, 2.45f), mat, parent, true);
            c.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void BuildStreetLamp(Transform parent, Vector3 pos, float yaw, bool addShaft = false)
        {
            var g = Group("StreetLamp", parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            var iron = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.72f);
            Box("Steel_Pole", new Vector3(0, 3.6f, 0), new Vector3(0.18f, 7.2f, 0.18f), iron, g, true);
            Box("Steel_Arm", new Vector3(0, 7.1f, 1.05f), new Vector3(0.12f, 0.12f, 2.1f), iron, g, false);
            Box("Head", new Vector3(0, 6.95f, 2.0f), new Vector3(0.55f, 0.18f, 0.8f), mats.BulbAmberMat, g, false);
            AddWarmLamp(g, new Vector3(0, 6.45f, 2.0f), DistrictPalette.SodiumAmber, 32f, 44f, true);
            if (addShaft)
                MeshObj("LampShaft", meshes["Cone12"], new Vector3(0, 3.55f, 2.0f), g, mats.ShaftMat, new Vector3(4.2f, 6.6f, 4.2f), false, Quaternion.identity);
        }

        static void BuildStairs(Transform parent, string name, Vector3 start, Vector3 end, float width, Material mat)
        {
            var g = Group(name, parent);
            var nosingMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.45f, 0.72f);
            int steps = 18;
            float rise = Mathf.Abs(end.y - start.y) / steps;
            float run = Mathf.Abs(end.z - start.z) / steps;
            float dirZ = end.z >= start.z ? -1f : 1f;
            for (int i = 0; i < steps; i++)
            {
                float u = (i + 0.5f) / steps;
                Vector3 p = Vector3.Lerp(start, end, u);
                Box(name + "_Step", new Vector3(p.x, p.y - rise * 0.5f, p.z), new Vector3(width, rise, run + 0.08f), mat, g, true);
                Box(name + "_Nose", new Vector3(p.x, p.y - 0.015f, p.z + dirZ * (run * 0.5f + 0.02f)), new Vector3(width, 0.03f, 0.05f), nosingMat, g, false);
            }
        }

        static void AddWarmLamp(Transform parent, Vector3 localPos, Color color, float range, float intensity, bool trackPractical)
        {
            var lGo = new GameObject("PracticalLight");
            lGo.transform.SetParent(parent, false);
            lGo.transform.localPosition = localPos;
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            if (trackPractical) practicalLights.Add(l);
        }

        static void RegisterInteriorZone(Transform parent, string name, Vector3 center, Vector3 size, RoofMaterialType roof, float muffling, float lpHz, bool coveredExt)
        {
            var go = new GameObject($"Zone_{name}");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var z = go.AddComponent<InteriorZone>();
            z.zoneName = name;
            z.size = size;
            z.roofType = roof;
            z.muffling = muffling;
            z.lowPassHz = lpHz;
            z.isCoveredExterior = coveredExt;
            var rz = go.AddComponent<AudioReverbZone>();
            rz.minDistance = Mathf.Min(size.x, size.z) * 0.35f;
            rz.maxDistance = Mathf.Max(size.x, size.z) * 0.65f + 4f;
            rz.reverbPreset = name == "TextileMill" ? AudioReverbPreset.Hangar
                            : coveredExt ? AudioReverbPreset.Alley
                            : AudioReverbPreset.Room;
            interiors.Add(z);
        }

        static void PlaceSign(Transform parent, string name, Vector3 localPos, Quaternion rot, float w, float h, string signId)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(w, h, 1f);
            go.GetComponent<Renderer>().sharedMaterial = mats.Sign(signId);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static Transform Anchor(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Box(string name, Vector3 pos, Vector3 size, Material mat, Transform parent, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (!collider) { col.enabled = false; Object.DestroyImmediate(col); }
            return go.transform;
        }

        static Transform MeshObj(string name, Mesh mesh, Vector3 pos, Transform parent, Material mat, Vector3 scale = default, bool collider = false, Quaternion rot = default)
        {
            if (scale == default) scale = Vector3.one;
            if (rot == default) rot = Quaternion.identity;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go.transform;
        }
    }
}
#endif
