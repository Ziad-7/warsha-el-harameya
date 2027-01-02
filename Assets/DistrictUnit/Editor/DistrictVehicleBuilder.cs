#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Harameya.District.Editor
{
    public enum VehicleKind { Sedan, Taxi, Van, Pickup, Coach }

    /// <summary>
    /// Phase 2 sculpted 2006 Egyptian vehicles:
    /// - Distinct silhouettes & wear per model (family sedan, Cairo taxi, working pickup,
    ///   older passenger coach, industrial customs prison van).
    /// - Readable analogue instrument cluster (sign_gauges), cassette radio (sign_radio_deck),
    ///   dashboard vents, gear lever, handbrake, sun visors, door trim panels & grab handles,
    ///   headrests, double-sided glass, rubber seals, bonnet ridges, mirrors, wipers, plates.
    /// - Prison Van rear door built with a TRUE OPEN APERTURE using four distinctly named frame
    ///   pieces (Steel_RearBottom, Steel_RearTop, Steel_RearLeft, Steel_RearRight) so
    ///   CastDirector.OpenRearWindow() safely leaves the frame intact with no duplicate bars!
    /// Forward is +Z, ground pivot y=0, no Rigidbodies or simulation scripts.
    /// </summary>
    public static class DistrictVehicleBuilder
    {
        public static Transform Build(string name, VehicleKind kind, Transform parent,
            DistrictMaterialLib mats, Dictionary<string, Mesh> meshes, bool isTemplate)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            Material bodyMat, roofMat, trimMat, plateMat, seatMat;
            string lowerMeshName;
            float width, length, cabinTopY, wheelZFront, wheelZRear, wheelRadius, wheelX;
            bool isVan = kind == VehicleKind.Van;
            bool isPickup = kind == VehicleKind.Pickup;
            bool isCoach = kind == VehicleKind.Coach;
            bool isTaxi = kind == VehicleKind.Taxi;

            switch (kind)
            {
                case VehicleKind.Taxi:
                    bodyMat = mats.Solid("Mat_TaxiBlack", DistrictPalette.TaxiBlack, 0.58f, 0.22f);
                    roofMat = mats.Solid("Mat_TaxiIvory", DistrictPalette.TaxiIvory, 0.48f, 0.10f);
                    trimMat = mats.Solid("Mat_ChromeWorn", DistrictPalette.ChromeWorn, 0.42f, 0.55f);
                    seatMat = mats.Solid("Mat_SeatVinyl", new Color(0.28f, 0.22f, 0.18f), 0.38f, 0.02f);
                    plateMat = mats.Sign("plate_taxi");
                    lowerMeshName = "SedanLower";
                    width = 1.80f; length = 4.48f; cabinTopY = 1.48f; wheelZFront = 1.38f; wheelZRear = -1.34f; wheelRadius = 0.32f; wheelX = 0.81f;
                    break;
                case VehicleKind.Van:
                    bodyMat = mats.Solid("Mat_PrisonVanNavy", DistrictPalette.PrisonVanNavy, 0.46f, 0.24f);
                    roofMat = mats.Solid("Mat_PrisonVanStripe", DistrictPalette.PrisonVanStripe, 0.44f, 0.16f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.36f, 0.62f);
                    seatMat = mats.Solid("Mat_SeatIndustrial", new Color(0.20f, 0.22f, 0.24f), 0.32f, 0.05f);
                    plateMat = mats.Sign("plate_customs");
                    lowerMeshName = "VanLower";
                    width = 2.00f; length = 5.40f; cabinTopY = 2.45f; wheelZFront = 1.72f; wheelZRear = -1.62f; wheelRadius = 0.38f; wheelX = 0.90f;
                    break;
                case VehicleKind.Pickup:
                    bodyMat = mats.Solid("Mat_PickupWhite", DistrictPalette.PickupWhite, 0.38f, 0.10f);
                    roofMat = mats.Solid("Mat_PickupTrim", DistrictPalette.PickupTrim, 0.42f, 0.18f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.34f, 0.60f);
                    seatMat = mats.Solid("Mat_SeatCloth", new Color(0.29f, 0.27f, 0.23f), 0.18f, 0.0f);
                    plateMat = mats.Sign("plate_private");
                    lowerMeshName = "PickupLower";
                    width = 1.85f; length = 4.80f; cabinTopY = 1.72f; wheelZFront = 1.52f; wheelZRear = -1.48f; wheelRadius = 0.36f; wheelX = 0.84f;
                    break;
                case VehicleKind.Coach:
                    bodyMat = mats.Solid("Mat_CoachCream", DistrictPalette.CoachCream, 0.42f, 0.12f);
                    roofMat = mats.Solid("Mat_CoachStripe", DistrictPalette.CoachStripe, 0.44f, 0.14f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.36f, 0.60f);
                    seatMat = mats.Solid("Mat_SeatCoach", new Color(0.38f, 0.20f, 0.18f), 0.22f, 0.0f);
                    plateMat = mats.Sign("plate_taxi");
                    lowerMeshName = "CoachLower";
                    width = 2.25f; length = 6.80f; cabinTopY = 2.75f; wheelZFront = 2.15f; wheelZRear = -1.95f; wheelRadius = 0.42f; wheelX = 1.02f;
                    break;
                default: // Sedan (family saloon wear)
                    bodyMat = mats.Solid("Mat_SedanSlate", DistrictPalette.SedanSlate, 0.56f, 0.22f);
                    roofMat = bodyMat;
                    trimMat = mats.Solid("Mat_ChromeWorn", DistrictPalette.ChromeWorn, 0.46f, 0.62f);
                    seatMat = mats.Solid("Mat_SeatSedan", DistrictPalette.InteriorTrim, 0.20f, 0.02f);
                    plateMat = mats.Sign("plate_private");
                    lowerMeshName = "SedanLower";
                    width = 1.80f; length = 4.50f; cabinTopY = 1.48f; wheelZFront = 1.38f; wheelZRear = -1.34f; wheelRadius = 0.32f; wheelX = 0.81f;
                    break;
            }

            var tireMat = mats.Solid("Mat_TireRubber", DistrictPalette.TireRubber, 0.26f, 0.04f);
            var sealMat = mats.Solid("Mat_WindowSeal", new Color(0.08f, 0.09f, 0.10f), 0.24f, 0.04f);
            var dashMat = mats.Solid("Mat_DashDark", new Color(0.12f, 0.12f, 0.13f), 0.34f, 0.06f);
            var gaugeTexMat = mats.Sign("sign_gauges", 0.55f, 0.10f);
            var radioTexMat = mats.Sign("sign_radio_deck", 0.48f, 0.18f);

            // Lower sculpted body shell (Steel_ prefix for accurate impact/footstep audio)
            var hull = MeshObj("Steel_Hull", meshes[lowerMeshName], Vector3.zero, root, bodyMat);
            var hullCol = hull.gameObject.AddComponent<BoxCollider>();
            hullCol.center = new Vector3(0f, isVan || isCoach ? 0.56f : 0.48f, 0f);
            hullCol.size = new Vector3(width * 0.96f, isVan || isCoach ? 0.72f : 0.58f, length * 0.96f);

            // Solid watertight lower chassis core, dark underbody floor pan (hides seated feet!), wheel arches & rocker panels
            float bodyTopY = isCoach ? 1.04f : isVan ? 0.92f : isPickup ? 0.88f : 0.78f;
            float bodyBotY = isCoach ? 0.36f : isVan ? 0.34f : isPickup ? 0.34f : 0.28f;
            float bodyH = bodyTopY - bodyBotY;
            float bodyMidY = (bodyTopY + bodyBotY) * 0.5f;
            Box("Steel_ChassisBody", new Vector3(0f, bodyMidY, 0f), new Vector3(width * 0.94f, bodyH, length * 0.94f), bodyMat, root, false);
            Box("Steel_FloorPan", new Vector3(0f, bodyBotY - 0.11f, 0f), new Vector3(width * 0.92f, 0.20f, length * 0.92f), sealMat, root, false);
            if (isVan)
            {
                // Rear apron flush behind Plate_R (-2.75f) & BrakeL/R (-2.73f) at outer z=-2.67f, closing lower door gap cleanly
                Box("Steel_RearApron", new Vector3(0f, 0.62f, -2.55f), new Vector3(width * 0.96f, 0.62f, 0.24f), bodyMat, root, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Sculpted wheel-arch brows and dark inner wheel wells
                foreach (float wz in new[] { wheelZFront, wheelZRear })
                {
                    Box("WheelWell", new Vector3(side * (width * 0.39f), wheelRadius + 0.08f, wz), new Vector3(0.22f, wheelRadius * 1.44f, wheelRadius * 2.14f), sealMat, root, false);
                    Box("Steel_ArchTop", new Vector3(side * (width * 0.485f), wheelRadius + 0.32f, wz), new Vector3(0.08f, 0.12f, wheelRadius * 2.30f), bodyMat, root, false);
                    Box("Steel_ArchLipF", new Vector3(side * (width * 0.485f), wheelRadius + 0.14f, wz + wheelRadius * 1.06f), new Vector3(0.08f, 0.36f, 0.10f), bodyMat, root, false);
                    Box("Steel_ArchLipR", new Vector3(side * (width * 0.485f), wheelRadius + 0.14f, wz - wheelRadius * 1.06f), new Vector3(0.08f, 0.36f, 0.10f), bodyMat, root, false);
                }
                Box("Steel_Rocker", new Vector3(side * width * 0.475f, bodyBotY + 0.06f, 0f), new Vector3(0.09f, 0.14f, length * 0.88f), sealMat, root, false);
                Box("SideTrimStrip", new Vector3(side * (width * 0.495f), bodyTopY - 0.14f, 0f), new Vector3(0.03f, 0.045f, length * 0.84f), trimMat, root, false);
                Box("MudflapR", new Vector3(side * wheelX, 0.22f, wheelZRear - wheelRadius - 0.06f), new Vector3(0.22f, 0.26f, 0.04f), tireMat, root, false);
            }

            // Bonnet power crease ridges on sedans/taxis/pickups
            float halfL = length * 0.5f;
            if (!isCoach)
            {
                float hoodZ = isVan ? 1.98f : isPickup ? 1.72f : 1.56f;
                float hoodY = isVan ? 0.93f : isPickup ? 0.89f : 0.81f;
                Box("BonnetSeamL", new Vector3(-width * 0.30f, hoodY, hoodZ), new Vector3(0.03f, 0.02f, isVan ? 0.85f : 1.15f), sealMat, root, false);
                Box("BonnetSeamR", new Vector3(width * 0.30f, hoodY, hoodZ), new Vector3(0.03f, 0.02f, isVan ? 0.85f : 1.15f), sealMat, root, false);
            }

            // Bumpers, rubber guards, front grille slats, rear step bumper on van
            Box("Steel_BumperF", new Vector3(0, 0.34f, halfL - 0.03f), new Vector3(width * 0.99f, 0.16f, 0.15f), trimMat, root, false);
            Box("BumperGuardF", new Vector3(0, 0.34f, halfL + 0.05f), new Vector3(width * 0.82f, 0.07f, 0.03f), sealMat, root, false);
            Box("Steel_BumperR", new Vector3(0, 0.34f, -halfL + 0.03f), new Vector3(width * 0.99f, 0.16f, 0.15f), trimMat, root, false);
            if (isVan) Box("Steel_RearStep", new Vector3(0, 0.28f, -halfL - 0.12f), new Vector3(1.56f, 0.06f, 0.24f), trimMat, root, false);

            Box("Grille", new Vector3(0, 0.58f, halfL - 0.05f), new Vector3(width * 0.56f, 0.22f, 0.06f), sealMat, root, false);
            for (int g = -1; g <= 1; g++)
                Box("GrilleBar", new Vector3(0, 0.58f + g * 0.06f, halfL - 0.01f), new Vector3(width * 0.54f, 0.022f, 0.025f), trimMat, root, false);

            // Egyptian 2006 license plates (front & rear)
            Quad("Plate_F", new Vector3(0, 0.38f, halfL + 0.065f), Quaternion.Euler(0, 180, 0), new Vector2(0.46f, 0.20f), plateMat, root);
            Quad("Plate_R", new Vector3(0, 0.44f, -halfL - (isVan ? 0.05f : 0.048f)), Quaternion.identity, new Vector2(0.46f, 0.20f), plateMat, root);

            // Headlights & brake lights with recessed bezel frames
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? "L" : "R";
                var hl = Mark("Head" + s, new Vector3(side * width * 0.36f, 0.64f, halfL + 0.03f), root);
                Box("Bezel" + s, new Vector3(0, 0, -0.02f), new Vector3(0.32f, 0.19f, 0.04f), sealMat, hl, false);
                Box("HeadLens" + s, Vector3.zero, new Vector3(0.28f, 0.14f, 0.04f), mats.HeadlightMat, hl, false);
                var bl = Mark("Brake" + s, new Vector3(side * width * 0.36f, 0.66f, -halfL - 0.03f), root);
                Box("BrakeBezel" + s, new Vector3(0, 0, 0.02f), new Vector3(0.30f, 0.18f, 0.04f), sealMat, bl, false);
                Box("BrakeLens" + s, Vector3.zero, new Vector3(0.26f, 0.13f, 0.04f), mats.BrakeLightMat, bl, false);
            }

            // Vehicle-specific cabin superstructures
            if (isVan)
            {
                Box("Steel_Roof", new Vector3(0, cabinTopY - 0.06f, -0.45f), new Vector3(1.96f, 0.12f, 4.44f), bodyMat, root, true);
                Box("Steel_RoofDripL", new Vector3(-0.99f, cabinTopY - 0.08f, -0.45f), new Vector3(0.05f, 0.06f, 4.46f), trimMat, root, false);
                Box("Steel_RoofDripR", new Vector3(0.99f, cabinTopY - 0.08f, -0.45f), new Vector3(0.05f, 0.06f, 4.46f), trimMat, root, false);
                // Side stripes fitted cleanly inside body length (never protruding past rear doors!)
                Box("Steel_StripeL", new Vector3(-0.985f, 1.05f, -0.35f), new Vector3(0.025f, 0.14f, 4.52f), roofMat, root, false);
                Box("Steel_StripeR", new Vector3(0.985f, 1.05f, -0.35f), new Vector3(0.025f, 0.14f, 4.52f), roofMat, root, false);
                Box("Steel_SideL", new Vector3(-0.95f, 1.65f, -1.12f), new Vector3(0.09f, 1.48f, 3.04f), bodyMat, root, true);
                Box("Steel_SideR", new Vector3(0.95f, 1.65f, -1.12f), new Vector3(0.09f, 1.48f, 3.04f), bodyMat, root, true);
                // Solid rear doorway frame (jambs + header) closing every gap around RearDoor!
                Box("Steel_RearJambL", new Vector3(-0.93f, 1.62f, -2.62f), new Vector3(0.14f, 1.54f, 0.16f), bodyMat, root, false);
                Box("Steel_RearJambR", new Vector3(0.93f, 1.62f, -2.62f), new Vector3(0.14f, 1.54f, 0.16f), bodyMat, root, false);
                Box("Steel_RearHeader", new Vector3(0f, 2.31f, -2.62f), new Vector3(1.96f, 0.22f, 0.16f), bodyMat, root, false);
                // Industrial interior benches & cab bulkhead grille (behind front seats at z=0.32!)
                Box("Steel_BulkheadLow", new Vector3(0, 1.15f, -0.18f), new Vector3(1.82f, 0.72f, 0.06f), trimMat, root, false);
                for (int bk = -3; bk <= 3; bk++)
                    Box("BulkheadBar", new Vector3(bk * 0.24f, 1.82f, -0.18f), new Vector3(0.025f, 0.72f, 0.025f), trimMat, root, false);
                Box("Wood_PrisonBenchL", new Vector3(-0.68f, 0.62f, -1.32f), new Vector3(0.42f, 0.08f, 2.2f), mats.Surface("wood_crates", new Vector2(1, 2)), root, false);
                Box("Wood_PrisonBenchR", new Vector3(0.68f, 0.62f, -1.32f), new Vector3(0.42f, 0.08f, 2.2f), mats.Surface("wood_crates", new Vector2(1, 2)), root, false);
                // Subtle warm cell dome light strip so rear interior reads through the open barred rear window
                Box("CellDome", new Vector3(0, cabinTopY - 0.14f, -1.25f), new Vector3(0.45f, 0.04f, 0.18f), mats.BulbAmberMat, root, false);

                // Windshield & rubber seal
                Box("Windshield", new Vector3(0, 1.62f, 1.64f), new Vector3(1.80f, 0.86f, 0.035f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-14f, 0, 0);
                for (int side = -1; side <= 1; side += 2)
                    Box("PillarF", new Vector3(side * 0.91f, 1.62f, 1.56f), new Vector3(0.075f, 1.15f, 0.09f), bodyMat, root, false);

                // Rear hinged double-door with TRUE OPEN WINDOW APERTURE flush inside jambs!
                // Distinct piece names (NOT Steel_RearPanel) so CastDirector.OpenRearWindow() cleanly no-ops!
                var rearDoor = Mark("RearDoor", new Vector3(-0.88f, 1.62f, -2.62f), root);
                Box("Steel_RearBottom", new Vector3(0.88f, -0.42f, 0f), new Vector3(1.76f, 0.88f, 0.10f), bodyMat, rearDoor, true);
                Box("Steel_RearTop", new Vector3(0.88f, 0.56f, 0f), new Vector3(1.76f, 0.18f, 0.10f), bodyMat, rearDoor, true);
                Box("Steel_RearLeft", new Vector3(0.17f, 0.25f, 0f), new Vector3(0.34f, 0.46f, 0.10f), bodyMat, rearDoor, true);
                Box("Steel_RearRight", new Vector3(1.59f, 0.25f, 0f), new Vector3(0.34f, 0.46f, 0.10f), bodyMat, rearDoor, true);
                Box("RearSeamMid", new Vector3(0.88f, -0.42f, -0.056f), new Vector3(0.025f, 0.86f, 0.015f), sealMat, rearDoor, false);
                // Rubber aperture seal
                Box("RearSealT", new Vector3(0.88f, 0.47f, 0f), new Vector3(1.10f, 0.03f, 0.115f), sealMat, rearDoor, false);
                Box("RearSealB", new Vector3(0.88f, 0.03f, 0f), new Vector3(1.10f, 0.03f, 0.115f), sealMat, rearDoor, false);
                // Rear door handle & hinges
                Box("RearHandle", new Vector3(1.52f, -0.10f, -0.065f), new Vector3(0.18f, 0.05f, 0.04f), trimMat, rearDoor, false);
                Box("RearHingeT", new Vector3(0.04f, 0.38f, -0.058f), new Vector3(0.06f, 0.14f, 0.04f), sealMat, rearDoor, false);
                Box("RearHingeB", new Vector3(0.04f, -0.46f, -0.058f), new Vector3(0.06f, 0.14f, 0.04f), sealMat, rearDoor, false);

                var rg = Mark("RearGlass", new Vector3(0.88f, 0.25f, -0.02f), rearDoor);
                Box("GlassPane", Vector3.zero, new Vector3(1.06f, 0.44f, 0.025f), mats.VanGlassMat, rg, false);
                // Bars spaced clear of Hesham's center face sightline!
                foreach (float bx in new[] { -0.46f, -0.25f, 0.25f, 0.46f })
                    Box("Bar", new Vector3(bx, 0f, -0.03f), new Vector3(0.028f, 0.46f, 0.028f), trimMat, rg, false);

                Box("BeaconBar", new Vector3(0, cabinTopY + 0.08f, 1.15f), new Vector3(1.12f, 0.12f, 0.22f), mats.SignalRedMat, root, false);
            }
            else if (isPickup)
            {
                Box("Steel_CabRoof", new Vector3(0, cabinTopY - 0.05f, 0.42f), new Vector3(1.74f, 0.10f, 1.52f), bodyMat, root, true);
                Box("Steel_CabBack", new Vector3(0, 1.06f, -0.32f), new Vector3(1.74f, 0.40f, 0.08f), bodyMat, root, false);
                Box("Wood_BedFloor", new Vector3(0, 0.86f, -1.35f), new Vector3(1.68f, 0.06f, 2.02f), mats.Surface("wood_crates", new Vector2(2, 2)), root, true);
                // Headache rack behind cab
                Box("Steel_RackTop", new Vector3(0, 1.72f, -0.38f), new Vector3(1.72f, 0.06f, 0.06f), trimMat, root, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("PillarF", new Vector3(side * 0.83f, 1.28f, 1.04f), new Vector3(0.08f, 0.76f, 0.08f), bodyMat, root, false).localRotation = Quaternion.Euler(-20f, 0, 0);
                    Box("RackPost", new Vector3(side * 0.84f, 1.30f, -0.38f), new Vector3(0.06f, 0.86f, 0.06f), trimMat, root, false);
                    // Authentic Egyptian pickup slatted side racks (3 vertical stakes + 2 timber rails w/ clear air gaps)
                    foreach (float pz in new[] { -0.52f, -1.35f, -2.18f })
                        Box("StakePost", new Vector3(side * 0.86f, 1.22f, pz), new Vector3(0.05f, 0.58f, 0.05f), trimMat, root, false);
                    Box("Wood_RailLow", new Vector3(side * 0.86f, 1.12f, -1.35f), new Vector3(0.05f, 0.13f, 2.02f), roofMat, root, false);
                    Box("Wood_RailTop", new Vector3(side * 0.86f, 1.38f, -1.35f), new Vector3(0.05f, 0.13f, 2.02f), roofMat, root, false);
                }
                Box("Windshield", new Vector3(0, 1.28f, 1.08f), new Vector3(1.62f, 0.68f, 0.035f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-22f, 0, 0);
                Box("DashCowl", new Vector3(0, 0.94f, 1.04f), new Vector3(1.66f, 0.10f, 0.18f), sealMat, root, false);
                var rg = Mark("RearGlass", new Vector3(0, 1.36f, -0.34f), root);
                Box("GlassPane", Vector3.zero, new Vector3(1.32f, 0.44f, 0.03f), mats.GlassMat, rg, false);
                // Cargo sacks, wooden crate, tied straps & spare wheel on truck bed
                Box("CargoTarp", new Vector3(-0.14f, 1.14f, -1.48f), new Vector3(1.12f, 0.52f, 1.32f), mats.Solid("Mat_Tarp", DistrictPalette.CanopyOchre, 0.2f), root, false);
                Box("TarpRopeA", new Vector3(-0.14f, 1.41f, -1.25f), new Vector3(1.18f, 0.04f, 0.04f), sealMat, root, false);
                Box("TarpRopeB", new Vector3(-0.14f, 1.41f, -1.72f), new Vector3(1.18f, 0.04f, 0.04f), sealMat, root, false);
                Box("Wood_BedCrate", new Vector3(0.52f, 1.12f, -0.82f), new Vector3(0.52f, 0.46f, 0.62f), mats.Surface("wood_slat_crate", new Vector2(1, 1)), root, false);
                MeshObj("SpareTireBed", meshes["WheelTire"], new Vector3(0.54f, 1.06f, -1.96f), root, tireMat).localRotation = Quaternion.Euler(0, 0, 90f);
            }
            else if (isCoach)
            {
                Box("Steel_Roof", new Vector3(0, cabinTopY - 0.07f, -0.05f), new Vector3(2.14f, 0.14f, 6.52f), bodyMat, root, true);
                Box("Steel_StripeL", new Vector3(-1.08f, 1.18f, 0f), new Vector3(0.03f, 0.22f, 6.42f), roofMat, root, false);
                Box("Steel_StripeR", new Vector3(1.08f, 1.18f, 0f), new Vector3(0.03f, 0.22f, 6.42f), roofMat, root, false);
                Box("Windshield", new Vector3(0, 1.76f, 3.24f), new Vector3(2.04f, 1.32f, 0.04f), mats.CoachGlassMat, root, false);
                // Route destination card inside windshield
                Quad("CoachRouteCard", new Vector3(0.28f, 2.26f, 3.16f), Quaternion.Euler(0, 180, 0), new Vector2(1.12f, 0.28f), mats.Sign("sign_coach_route"), root);
                var rg = Mark("RearGlass", new Vector3(0, 1.88f, -3.28f), root);
                Box("GlassPane", Vector3.zero, new Vector3(1.94f, 0.96f, 0.04f), mats.CoachGlassMat, rg, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("SideGlass", new Vector3(side * 1.08f, 1.88f, 0f), new Vector3(0.035f, 0.94f, 5.85f), mats.CoachGlassMat, root, false);
                    for (int p = -2; p <= 2; p++)
                        Box("Pillar", new Vector3(side * 1.08f, 1.88f, p * 1.45f), new Vector3(0.09f, 1.65f, 0.12f), bodyMat, root, false);
                }
                // Interior passenger benches + chrome grab rails
                for (int row = 0; row < 4; row++)
                {
                    float rz = -2.2f + row * 1.15f;
                    Box("CoachBench", new Vector3(0, 0.88f, rz), new Vector3(1.88f, 0.14f, 0.48f), seatMat, root, false);
                    Box("CoachBack", new Vector3(0, 1.24f, rz - 0.20f), new Vector3(1.88f, 0.62f, 0.09f), seatMat, root, false);
                }
                Box("RoofRack", new Vector3(0, cabinTopY + 0.12f, -0.35f), new Vector3(1.75f, 0.16f, 3.6f), trimMat, root, false);
                // Tied rooftop luggage bundles inside coach rack
                Box("LuggageA", new Vector3(-0.35f, cabinTopY + 0.34f, -0.95f), new Vector3(0.76f, 0.38f, 0.92f), mats.Solid("Mat_Tarp", DistrictPalette.CanopyOchre, 0.2f), root, false);
                Box("LuggageB", new Vector3(0.40f, cabinTopY + 0.30f, -0.10f), new Vector3(0.68f, 0.30f, 0.82f), mats.Solid("Mat_BarrelRust", DistrictPalette.BarrelRust, 0.25f), root, false);
                Box("LuggageStrap", new Vector3(-0.35f, cabinTopY + 0.54f, -0.95f), new Vector3(0.80f, 0.03f, 0.05f), sealMat, root, false);
                // Rear access ladder
                Box("LadderL", new Vector3(-0.62f, 1.75f, -3.40f), new Vector3(0.04f, 1.95f, 0.04f), trimMat, root, false);
                Box("LadderR", new Vector3(-0.26f, 1.75f, -3.40f), new Vector3(0.04f, 1.95f, 0.04f), trimMat, root, false);
            }
            else // Sedan / Taxi
            {
                MeshObj("Steel_Roof", meshes["SedanRoof"], Vector3.zero, root, roofMat);
                Box("Windshield", new Vector3(0, 1.13f, 0.98f), new Vector3(1.48f, 0.68f, 0.03f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-34f, 0, 0);
                var rg = Mark("RearGlass", new Vector3(0, 1.12f, -1.24f), root);
                Box("GlassPane", Vector3.zero, new Vector3(1.44f, 0.64f, 0.03f), mats.GlassMat, rg, false).localRotation = Quaternion.Euler(36f, 0, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("PillarA", new Vector3(side * 0.79f, 1.12f, 0.90f), new Vector3(0.052f, 0.66f, 0.062f), sealMat, root, false).localRotation = Quaternion.Euler(-32f, 0, 0);
                    Box("PillarB", new Vector3(side * 0.80f, 1.12f, -0.10f), new Vector3(0.052f, 0.64f, 0.07f), sealMat, root, false);
                    Box("PillarC", new Vector3(side * 0.78f, 1.12f, -1.16f), new Vector3(0.085f, 0.64f, 0.11f), roofMat, root, false).localRotation = Quaternion.Euler(34f, 0, 0);
                    Box("SideSeal", new Vector3(side * 0.80f, 0.81f, -0.1f), new Vector3(0.04f, 0.03f, 1.98f), sealMat, root, false);
                    Box("RoofDripRail", new Vector3(side * 0.79f, 1.43f, -0.15f), new Vector3(0.035f, 0.03f, 2.02f), trimMat, root, false);
                }
                if (isTaxi)
                {
                    Box("TaxiSignBase", new Vector3(0, 1.54f, 0.08f), new Vector3(0.46f, 0.12f, 0.18f), mats.EmissiveMat("Mat_TaxiLamp", new Color(1f, 0.82f, 0.35f), 2.2f), root, false);
                    // Classic Cairo taxi side checkered trim bar
                    Box("TaxiStripeL", new Vector3(-0.89f, 0.72f, 0.0f), new Vector3(0.02f, 0.08f, 3.8f), roofMat, root, false);
                    Box("TaxiStripeR", new Vector3(0.89f, 0.72f, 0.0f), new Vector3(0.02f, 0.08f, 3.8f), roofMat, root, false);
                }
            }

            // Rich Finished Interior (Dashboard, readable analogue gauges, FM 98.2 cassette radio,
            // vents, center console, gear lever, handbrake, sun visors, rearview mirror + stem)
            float dashZ = isCoach ? 2.45f : isVan ? 1.18f : 0.84f;
            float dashY = isCoach ? 1.18f : isVan ? 1.06f : 0.86f;
            Box("Dashboard", new Vector3(0, dashY, dashZ), new Vector3(width * 0.88f, 0.25f, 0.40f), dashMat, root, false);
            Box("GaugeHood", new Vector3(-0.40f, dashY + 0.15f, dashZ - 0.12f), new Vector3(0.42f, 0.05f, 0.24f), sealMat, root, false);
            // Unity Quad front normal is -Z, so Quaternion.identity faces backward toward the driver!
            Quad("GaugeCluster", new Vector3(-0.40f, dashY + 0.06f, dashZ - 0.205f), Quaternion.Euler(10f, 0f, 0f), new Vector2(0.36f, 0.115f), gaugeTexMat, root);
            Quad("CassetteRadio", new Vector3(0.02f, dashY + 0.01f, dashZ - 0.205f), Quaternion.identity, new Vector2(0.22f, 0.082f), radioTexMat, root);
            // Air vents
            foreach (float vx in new[] { -0.68f, 0.02f, 0.56f })
                Box("AirVent", new Vector3(vx, dashY + 0.08f, dashZ - 0.205f), new Vector3(0.11f, 0.045f, 0.015f), sealMat, root, false);
            if (isTaxi)
                Box("TaxiMeter", new Vector3(0.22f, dashY + 0.15f, dashZ - 0.12f), new Vector3(0.14f, 0.07f, 0.09f), mats.EmissiveMat("Mat_MeterGreen", new Color(0.25f, 0.92f, 0.52f), 1.4f), root, false);

            // Center console, glovebox trim, gear lever & handbrake
            Box("DashTrimLine", new Vector3(0f, dashY + 0.03f, dashZ - 0.204f), new Vector3(width * 0.84f, 0.018f, 0.01f), trimMat, root, false);
            Box("GloveBox", new Vector3(0.42f, dashY - 0.04f, dashZ - 0.206f), new Vector3(0.36f, 0.11f, 0.012f), sealMat, root, false);
            Box("CenterConsole", new Vector3(0, dashY - 0.28f, dashZ - 0.36f), new Vector3(0.20f, 0.22f, 0.72f), sealMat, root, false);
            Box("GearStick", new Vector3(0, dashY - 0.10f, dashZ - 0.26f), new Vector3(0.024f, 0.22f, 0.024f), trimMat, root, false).localRotation = Quaternion.Euler(-12f, 0, 0);
            Box("GearKnob", new Vector3(0, dashY + 0.01f, dashZ - 0.285f), new Vector3(0.048f, 0.048f, 0.048f), dashMat, root, false);
            Box("Handbrake", new Vector3(0.04f, dashY - 0.14f, dashZ - 0.56f), new Vector3(0.032f, 0.036f, 0.22f), sealMat, root, false).localRotation = Quaternion.Euler(-18f, 0, 0);

            // Sun visors & rearview mirror + stem
            float mirY = isCoach ? 2.28f : isVan ? 1.94f : 1.39f;
            float mirZ = isCoach ? 2.95f : isVan ? 1.32f : 0.74f;
            Box("MirrorStem", new Vector3(0, mirY + 0.05f, mirZ), new Vector3(0.018f, 0.09f, 0.018f), sealMat, root, false);
            Box("RearViewMirror", new Vector3(0, mirY, mirZ), new Vector3(0.17f, 0.046f, 0.024f), dashMat, root, false);
            if (!isCoach)
            {
                Box("VisorL", new Vector3(-0.36f, mirY + 0.06f, mirZ - 0.04f), new Vector3(0.38f, 0.025f, 0.14f), seatMat, root, false);
                Box("VisorR", new Vector3(0.36f, mirY + 0.06f, mirZ - 0.04f), new Vector3(0.38f, 0.025f, 0.14f), seatMat, root, false);
            }

            // Hollow steering wheel (open top half keeps analogue gauges clearly readable!)
            var steer = Mark("Steering", new Vector3(-0.40f, dashY + 0.06f, dashZ - 0.31f), root);
            Box("Column", new Vector3(0, -0.07f, 0.14f), new Vector3(0.055f, 0.055f, 0.26f), dashMat, steer, false);
            var wheelRing = MeshObj("Rim", meshes["SteeringRing"], Vector3.zero, steer, dashMat);
            wheelRing.localRotation = Quaternion.identity;
            wheelRing.localScale = Vector3.one;
            Box("SpokeL", new Vector3(-0.095f, -0.01f, 0f), new Vector3(0.14f, 0.028f, 0.022f), trimMat, steer, false).localRotation = Quaternion.Euler(0, 0, 10f);
            Box("SpokeR", new Vector3(0.095f, -0.01f, 0f), new Vector3(0.14f, 0.028f, 0.022f), trimMat, steer, false).localRotation = Quaternion.Euler(0, 0, -10f);
            Box("SpokeB", new Vector3(0f, -0.092f, 0f), new Vector3(0.032f, 0.14f, 0.022f), trimMat, steer, false);
            Box("HornPad", new Vector3(0, -0.01f, -0.012f), new Vector3(0.09f, 0.065f, 0.025f), sealMat, steer, false);

            // Seats (with headrests), Eye sockets, Doors (hinged outward w/ interior trim & grab handles), Wheels
            foreach (string suffix in new[] { "FL", "FR", "RL", "RR" })
            {
                float side = suffix[1] == 'L' ? -1f : 1f;
                bool front = suffix[0] == 'F';
                float seatZ = front ? 0.32f : -0.68f;
                float seatY = isVan || isCoach ? 0.62f : 0.50f;
                float eyeY = 1.18f;

                var seat = Mark("Seat" + suffix, new Vector3(side * 0.40f, seatY, seatZ), root);
                Box("Cushion", Vector3.zero, new Vector3(0.48f, 0.11f, 0.46f), seatMat, seat, false);
                Box("Backrest", new Vector3(0, 0.29f, -0.20f), new Vector3(0.46f, 0.54f, 0.10f), seatMat, seat, false).localRotation = Quaternion.Euler(-12f, 0, 0);
                if (front)
                    Box("Headrest", new Vector3(0, 0.64f, -0.25f), new Vector3(0.24f, 0.16f, 0.09f), sealMat, seat, false);

                if (front) Mark("Eye" + suffix, new Vector3(side * 0.40f, eyeY, seatZ), root);

                float doorZ = front ? (isCoach ? 2.15f : isVan ? 1.15f : 0.88f) : -0.10f;
                var hinge = Mark("Door" + suffix, new Vector3(side * (width * 0.495f), 0.56f, doorZ), root);
                Box("DoorPanel", new Vector3(0, 0f, -0.45f), new Vector3(0.055f, 0.56f, 0.90f), bodyMat, hinge, false);
                Box("DoorTrimIn", new Vector3(-side * 0.032f, 0.02f, -0.45f), new Vector3(0.02f, 0.46f, 0.84f), seatMat, hinge, false);
                Box("DoorHandleIn", new Vector3(-side * 0.048f, 0.12f, -0.58f), new Vector3(0.025f, 0.035f, 0.16f), trimMat, hinge, false);
                Box("DoorHandleOut", new Vector3(side * 0.036f, 0.14f, -0.68f), new Vector3(0.025f, 0.035f, 0.13f), sealMat, hinge, false);
                if (front)
                    Box("DoorMirror", new Vector3(side * 0.11f, 0.30f, -0.12f), new Vector3(0.14f, 0.09f, 0.07f), dashMat, hinge, false);

                var wh = Mark("Wheel" + suffix, new Vector3(side * wheelX, wheelRadius, front ? wheelZFront : wheelZRear), root);
                var tire = MeshObj("Tire", meshes["WheelTire"], Vector3.zero, wh, tireMat);
                tire.localScale = Vector3.one * (wheelRadius / 0.32f);
                var rim = MeshObj("Hubcap", meshes["WheelRim"], Vector3.zero, wh, trimMat);
                rim.localScale = Vector3.one * (wheelRadius / 0.32f);
            }

            // Windshield wipers parked cleanly along lower cowl
            float wiperZ = isCoach ? 3.27f : isVan ? 1.67f : 1.11f;
            float wiperY = isCoach ? 1.32f : isVan ? 1.22f : 0.85f;
            for (int side = -1; side <= 1; side += 2)
            {
                var wp = Mark("Wiper" + (side < 0 ? "L" : "R"), new Vector3(side * 0.34f, wiperY, wiperZ), root);
                Box("Blade", new Vector3(side * -0.22f, 0.02f, 0.015f), new Vector3(0.44f, 0.018f, 0.018f), dashMat, wp, false);
            }

            var lod = root.gameObject.AddComponent<LODGroup>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            lod.SetLODs(new[] { new LOD(0.02f, renderers) });
            lod.RecalculateBounds();
            DistrictVehicleSkin.Apply(root, kind, mats);

            if (isTemplate) root.gameObject.SetActive(false);
            return root;
        }

        static Transform Mark(string name, Vector3 pos, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Transform MeshObj(string name, Mesh mesh, Vector3 pos, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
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

        static void Quad(string name, Vector3 pos, Quaternion rot, Vector2 size, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            col.enabled = false;
            Object.DestroyImmediate(col);
        }
    }
}
#endif
