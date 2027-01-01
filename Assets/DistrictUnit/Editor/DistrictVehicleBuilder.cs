#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Harameya.District.Editor
{
    public enum VehicleKind { Sedan, Taxi, Van, Pickup, Coach }

    /// <summary>
    /// Builds sculpted, detailed 2006 Egyptian vehicles with finished interiors,
    /// separated hinged doors, hubcap wheels, wipers, headlights, brake lights,
    /// mirrors, gauges, Egyptian license plates, and exact ActionUnit/CastUnit sockets.
    /// Forward is +Z, ground pivot y=0, no Rigidbodies or simulation scripts.
    /// </summary>
    public static class DistrictVehicleBuilder
    {
        public static Transform Build(string name, VehicleKind kind, Transform parent,
            DistrictMaterialLib mats, Dictionary<string, Mesh> meshes, bool isTemplate)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            Material bodyMat, roofMat, trimMat, plateMat;
            string lowerMeshName;
            float width, length, cabinTopY, wheelZFront, wheelZRear, wheelRadius, wheelX;
            bool isVan = kind == VehicleKind.Van;
            bool isPickup = kind == VehicleKind.Pickup;
            bool isCoach = kind == VehicleKind.Coach;

            switch (kind)
            {
                case VehicleKind.Taxi:
                    bodyMat = mats.Solid("Mat_TaxiBlack", DistrictPalette.TaxiBlack, 0.72f, 0.25f);
                    roofMat = mats.Solid("Mat_TaxiIvory", DistrictPalette.TaxiIvory, 0.65f, 0.12f);
                    trimMat = mats.Solid("Mat_ChromeWorn", DistrictPalette.ChromeWorn, 0.42f, 0.55f);
                    plateMat = mats.Sign("plate_taxi");
                    lowerMeshName = "SedanLower";
                    width = 1.80f; length = 4.48f; cabinTopY = 1.48f; wheelZFront = 1.38f; wheelZRear = -1.34f; wheelRadius = 0.32f; wheelX = 0.81f;
                    break;
                case VehicleKind.Van:
                    bodyMat = mats.Solid("Mat_PrisonVanNavy", DistrictPalette.PrisonVanNavy, 0.56f, 0.24f);
                    roofMat = mats.Solid("Mat_PrisonVanStripe", DistrictPalette.PrisonVanStripe, 0.52f, 0.18f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.38f, 0.60f);
                    plateMat = mats.Sign("plate_customs");
                    lowerMeshName = "VanLower";
                    width = 2.00f; length = 5.40f; cabinTopY = 2.45f; wheelZFront = 1.72f; wheelZRear = -1.62f; wheelRadius = 0.38f; wheelX = 0.90f;
                    break;
                case VehicleKind.Pickup:
                    bodyMat = mats.Solid("Mat_PickupWhite", DistrictPalette.PickupWhite, 0.48f, 0.12f);
                    roofMat = mats.Solid("Mat_PickupTrim", DistrictPalette.PickupTrim, 0.52f, 0.20f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.38f, 0.60f);
                    plateMat = mats.Sign("plate_private");
                    lowerMeshName = "PickupLower";
                    width = 1.85f; length = 4.80f; cabinTopY = 1.72f; wheelZFront = 1.52f; wheelZRear = -1.48f; wheelRadius = 0.36f; wheelX = 0.84f;
                    break;
                case VehicleKind.Coach:
                    bodyMat = mats.Solid("Mat_CoachCream", DistrictPalette.CoachCream, 0.50f, 0.14f);
                    roofMat = mats.Solid("Mat_CoachStripe", DistrictPalette.CoachStripe, 0.52f, 0.15f);
                    trimMat = mats.Solid("Mat_DarkIron", DistrictPalette.DarkIron, 0.38f, 0.60f);
                    plateMat = mats.Sign("plate_taxi");
                    lowerMeshName = "CoachLower";
                    width = 2.25f; length = 6.80f; cabinTopY = 2.75f; wheelZFront = 2.15f; wheelZRear = -1.95f; wheelRadius = 0.42f; wheelX = 1.02f;
                    break;
                default: // Sedan
                    bodyMat = mats.Solid("Mat_SedanSlate", DistrictPalette.SedanSlate, 0.64f, 0.22f);
                    roofMat = bodyMat;
                    trimMat = mats.Solid("Mat_ChromeWorn", DistrictPalette.ChromeWorn, 0.42f, 0.55f);
                    plateMat = mats.Sign("plate_private");
                    lowerMeshName = "SedanLower";
                    width = 1.80f; length = 4.50f; cabinTopY = 1.48f; wheelZFront = 1.38f; wheelZRear = -1.34f; wheelRadius = 0.32f; wheelX = 0.81f;
                    break;
            }

            var tireMat = mats.Solid("Mat_TireRubber", DistrictPalette.TireRubber, 0.28f, 0.05f);
            var interiorMat = mats.Solid("Mat_InteriorTrim", DistrictPalette.InteriorTrim, 0.30f, 0.02f);
            var dashMat = mats.Solid("Mat_DashDark", new Color(0.11f, 0.11f, 0.12f), 0.36f, 0.08f);
            var gaugeMat = mats.EmissiveMat("Mat_GaugeGlow", new Color(0.95f, 0.66f, 0.28f), 1.4f);

            // Lower sculpted body shell (Steel_ prefix for accurate impact/footstep audio)
            var hull = MeshObj("Steel_Hull", meshes[lowerMeshName], Vector3.zero, root, bodyMat);
            var hullCol = hull.gameObject.AddComponent<BoxCollider>();
            hullCol.center = new Vector3(0f, isVan || isCoach ? 0.56f : 0.48f, 0f);
            hullCol.size = new Vector3(width * 0.96f, isVan || isCoach ? 0.72f : 0.58f, length * 0.96f);

            // Solid watertight lower chassis core + fender/rocker flares so sides never appear hollow
            float bodyTopY = isCoach ? 1.04f : isVan ? 0.92f : isPickup ? 0.88f : 0.78f;
            float bodyBotY = isCoach ? 0.36f : isVan ? 0.34f : isPickup ? 0.34f : 0.28f;
            float bodyH = bodyTopY - bodyBotY;
            float bodyMidY = (bodyTopY + bodyBotY) * 0.5f;
            Box("Steel_ChassisBody", new Vector3(0f, bodyMidY, 0f), new Vector3(width * 0.94f, bodyH, length * 0.94f), bodyMat, root, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Steel_FenderF", new Vector3(side * width * 0.46f, wheelRadius + 0.28f, wheelZFront), new Vector3(0.14f, 0.24f, wheelRadius * 2.25f), bodyMat, root, false);
                Box("Steel_FenderR", new Vector3(side * width * 0.46f, wheelRadius + 0.28f, wheelZRear), new Vector3(0.14f, 0.24f, wheelRadius * 2.25f), bodyMat, root, false);
                Box("Steel_Rocker", new Vector3(side * width * 0.47f, bodyBotY + 0.08f, 0f), new Vector3(0.10f, 0.14f, length * 0.88f), trimMat, root, false);
            }

            // Bumpers & front grille
            float halfL = length * 0.5f;
            Box("Steel_BumperF", new Vector3(0, 0.34f, halfL - 0.03f), new Vector3(width * 0.98f, 0.16f, 0.14f), trimMat, root, false);
            Box("Steel_BumperR", new Vector3(0, 0.34f, -halfL + 0.03f), new Vector3(width * 0.98f, 0.16f, 0.14f), trimMat, root, false);
            Box("Grille", new Vector3(0, 0.58f, halfL - 0.06f), new Vector3(width * 0.54f, 0.22f, 0.06f), trimMat, root, false);

            // Egyptian 2006 license plates (front & rear)
            Quad("Plate_F", new Vector3(0, 0.38f, halfL + 0.045f), Quaternion.Euler(0, 180, 0), new Vector2(0.46f, 0.20f), plateMat, root);
            Quad("Plate_R", new Vector3(0, 0.42f, -halfL - 0.045f), Quaternion.identity, new Vector2(0.46f, 0.20f), plateMat, root);

            // Headlights & brake lights
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? "L" : "R";
                var hl = Mark("Head" + s, new Vector3(side * width * 0.36f, 0.64f, halfL + 0.03f), root);
                Box("HeadLens" + s, Vector3.zero, new Vector3(0.28f, 0.15f, 0.05f), mats.HeadlightMat, hl, false);
                var bl = Mark("Brake" + s, new Vector3(side * width * 0.36f, 0.66f, -halfL - 0.03f), root);
                Box("BrakeLens" + s, Vector3.zero, new Vector3(0.26f, 0.14f, 0.05f), mats.BrakeLightMat, bl, false);
            }

            // Cabin roof, pillars, windshields & vehicle-specific superstructures
            if (isVan)
            {
                // Armored customs prison van upper box with barred rear windows
                Box("Steel_Roof", new Vector3(0, cabinTopY - 0.06f, -0.35f), new Vector3(1.94f, 0.12f, 4.45f), bodyMat, root, true);
                Box("Steel_StripeL", new Vector3(-0.99f, 1.05f, -0.3f), new Vector3(0.03f, 0.16f, 4.8f), roofMat, root, false);
                Box("Steel_StripeR", new Vector3(0.99f, 1.05f, -0.3f), new Vector3(0.03f, 0.16f, 4.8f), roofMat, root, false);
                Box("Steel_SideL", new Vector3(-0.95f, 1.65f, -1.05f), new Vector3(0.08f, 1.44f, 3.05f), bodyMat, root, true);
                Box("Steel_SideR", new Vector3(0.95f, 1.65f, -1.05f), new Vector3(0.08f, 1.44f, 3.05f), bodyMat, root, true);
                Box("Windshield", new Vector3(0, 1.62f, 1.64f), new Vector3(1.80f, 0.86f, 0.04f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-14f, 0, 0);
                // Side front cab pillars
                for (int side = -1; side <= 1; side += 2)
                    Box("PillarF", new Vector3(side * 0.91f, 1.62f, 1.56f), new Vector3(0.10f, 1.15f, 0.12f), bodyMat, root, false);
                // Rear hinged double-door pivot on left edge so Rotate(up, 106) swings outward cleanly
                var rearDoor = Mark("RearDoor", new Vector3(-0.88f, 1.62f, -2.66f), root);
                Box("Steel_RearPanel", new Vector3(0.88f, -0.10f, 0), new Vector3(1.76f, 1.38f, 0.09f), bodyMat, rearDoor, true);
                var rg = Mark("RearGlass", new Vector3(0.88f, 0.25f, -0.05f), rearDoor);
                Box("GlassPane", Vector3.zero, new Vector3(1.08f, 0.46f, 0.03f), mats.GlassMat, rg, false);
                for (int b = -2; b <= 2; b++)
                    Box("Bar", new Vector3(b * 0.22f, 0, -0.02f), new Vector3(0.03f, 0.48f, 0.03f), trimMat, rg, false);
                // Roof beacon bar
                Box("BeaconBar", new Vector3(0, cabinTopY + 0.08f, 1.15f), new Vector3(1.1f, 0.12f, 0.22f), mats.SignalRedMat, root, false);
            }
            else if (isPickup)
            {
                // Pickup cab + open wooden slatted cargo bed + canvas tarp hoop
                Box("Steel_CabRoof", new Vector3(0, cabinTopY - 0.05f, 0.42f), new Vector3(1.74f, 0.10f, 1.52f), bodyMat, root, true);
                Box("Steel_CabBack", new Vector3(0, 1.28f, -0.32f), new Vector3(1.74f, 0.78f, 0.08f), bodyMat, root, false);
                Box("Wood_BedFloor", new Vector3(0, 0.86f, -1.35f), new Vector3(1.68f, 0.06f, 2.02f), mats.Surface("wood_crates", new Vector2(2, 2)), root, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("PillarF", new Vector3(side * 0.83f, 1.28f, 1.04f), new Vector3(0.08f, 0.76f, 0.08f), bodyMat, root, false).localRotation = Quaternion.Euler(-20f, 0, 0);
                    Box("Wood_Rail", new Vector3(side * 0.86f, 1.22f, -1.35f), new Vector3(0.08f, 0.56f, 2.02f), roofMat, root, false);
                }
                Box("Windshield", new Vector3(0, 1.28f, 1.08f), new Vector3(1.62f, 0.68f, 0.04f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-22f, 0, 0);
                var rg = Mark("RearGlass", new Vector3(0, 1.28f, -0.36f), root);
                Box("GlassPane", Vector3.zero, new Vector3(1.32f, 0.48f, 0.035f), mats.GlassMat, rg, false);
                // Cargo sacks/tarp in bed
                Box("CargoTarp", new Vector3(0, 1.16f, -1.42f), new Vector3(1.42f, 0.54f, 1.48f), mats.Solid("Mat_Tarp", DistrictPalette.CanopyOchre, 0.2f), root, false);
            }
            else if (isCoach)
            {
                Box("Steel_Roof", new Vector3(0, cabinTopY - 0.07f, -0.05f), new Vector3(2.14f, 0.14f, 6.52f), bodyMat, root, true);
                Box("Steel_StripeL", new Vector3(-1.12f, 1.18f, 0f), new Vector3(0.03f, 0.22f, 6.55f), roofMat, root, false);
                Box("Steel_StripeR", new Vector3(1.12f, 1.18f, 0f), new Vector3(0.03f, 0.22f, 6.55f), roofMat, root, false);
                Box("Windshield", new Vector3(0, 1.88f, 3.24f), new Vector3(2.04f, 1.08f, 0.05f), mats.GlassMat, root, false);
                Box("RearGlass", new Vector3(0, 1.88f, -3.28f), new Vector3(1.94f, 0.96f, 0.05f), mats.GlassMat, root, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("SideGlass", new Vector3(side * 1.08f, 1.88f, 0f), new Vector3(0.04f, 0.94f, 5.85f), mats.GlassMat, root, false);
                    for (int p = -2; p <= 2; p++)
                        Box("Pillar", new Vector3(side * 1.08f, 1.88f, p * 1.45f), new Vector3(0.09f, 1.65f, 0.12f), bodyMat, root, false);
                }
                // Classic Egyptian microbus/coach roof rack
                Box("RoofRack", new Vector3(0, cabinTopY + 0.12f, -0.35f), new Vector3(1.75f, 0.16f, 3.6f), trimMat, root, false);
            }
            else // Sedan / Taxi
            {
                MeshObj("Steel_Roof", meshes["SedanRoof"], Vector3.zero, root, roofMat);
                Box("Windshield", new Vector3(0, 1.13f, 0.98f), new Vector3(1.48f, 0.68f, 0.035f), mats.GlassMat, root, false).localRotation = Quaternion.Euler(-34f, 0, 0);
                var rg = Mark("RearGlass", new Vector3(0, 1.12f, -1.24f), root);
                Box("GlassPane", Vector3.zero, new Vector3(1.44f, 0.64f, 0.035f), mats.GlassMat, rg, false).localRotation = Quaternion.Euler(36f, 0, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("PillarA", new Vector3(side * 0.78f, 1.12f, 0.92f), new Vector3(0.07f, 0.66f, 0.08f), roofMat, root, false).localRotation = Quaternion.Euler(-32f, 0, 0);
                    Box("PillarB", new Vector3(side * 0.80f, 1.12f, -0.10f), new Vector3(0.06f, 0.64f, 0.08f), bodyMat, root, false);
                    Box("PillarC", new Vector3(side * 0.78f, 1.12f, -1.16f), new Vector3(0.09f, 0.64f, 0.12f), roofMat, root, false).localRotation = Quaternion.Euler(34f, 0, 0);
                }
                if (kind == VehicleKind.Taxi)
                {
                    // Iconic Cairo taxi glowing roof sign
                    Box("TaxiSignBase", new Vector3(0, 1.54f, 0.08f), new Vector3(0.46f, 0.12f, 0.18f), mats.EmissiveMat("Mat_TaxiLamp", new Color(1f, 0.82f, 0.35f), 2.1f), root, false);
                }
            }

            // Finished Interior (Dashboard, gauge glow, seats, steering wheel, rear-view mirror)
            float dashZ = isCoach ? 2.45f : isVan ? 1.18f : 0.84f;
            Box("Dashboard", new Vector3(0, 0.86f, dashZ), new Vector3(width * 0.88f, 0.24f, 0.38f), dashMat, root, false);
            Box("GaugeCluster", new Vector3(-0.40f, 0.95f, dashZ - 0.18f), new Vector3(0.32f, 0.11f, 0.03f), gaugeMat, root, false);
            Box("RearViewMirror", new Vector3(0, isVan ? 1.92f : 1.39f, isVan ? 1.32f : 0.74f), new Vector3(0.16f, 0.045f, 0.025f), dashMat, root, false);

            var steer = Mark("Steering", new Vector3(-0.40f, 0.96f, dashZ - 0.28f), root);
            Box("Column", new Vector3(0, -0.08f, 0.14f), new Vector3(0.06f, 0.06f, 0.28f), dashMat, steer, false);
            var wheelRing = MeshObj("Rim", meshes["WheelTire"], Vector3.zero, steer, dashMat);
            wheelRing.localRotation = Quaternion.Euler(0, 90, 0);
            wheelRing.localScale = new Vector3(0.25f, 0.54f, 0.54f);
            Box("Spoke", Vector3.zero, new Vector3(0.32f, 0.04f, 0.03f), trimMat, steer, false);

            // Seats, Eye sockets, Doors (hinged at front vertical edge so local Y opens outward), Wheels
            foreach (string suffix in new[] { "FL", "FR", "RL", "RR" })
            {
                float side = suffix[1] == 'L' ? -1f : 1f;
                bool front = suffix[0] == 'F';
                float seatZ = front ? 0.32f : -0.68f;
                float seatY = isVan || isCoach ? 0.62f : 0.50f;
                float eyeY = 1.18f;

                var seat = Mark("Seat" + suffix, new Vector3(side * 0.40f, seatY, seatZ), root);
                Box("Cushion", Vector3.zero, new Vector3(0.48f, 0.11f, 0.46f), interiorMat, seat, false);
                Box("Backrest", new Vector3(0, 0.29f, -0.20f), new Vector3(0.46f, 0.54f, 0.10f), interiorMat, seat, false).localRotation = Quaternion.Euler(-12f, 0, 0);

                if (front) Mark("Eye" + suffix, new Vector3(side * 0.40f, eyeY, seatZ), root);

                // Door pivot at front edge so FL +68 / FR -68 swings outward cleanly, flush with beltline
                float doorZ = front ? (isCoach ? 2.15f : isVan ? 1.15f : 0.88f) : -0.10f;
                var hinge = Mark("Door" + suffix, new Vector3(side * (width * 0.495f), 0.56f, doorZ), root);
                Box("DoorPanel", new Vector3(0, 0f, -0.45f), new Vector3(0.055f, 0.56f, 0.90f), bodyMat, hinge, false);
                if (front)
                {
                    Box("DoorMirror", new Vector3(side * 0.11f, 0.28f, -0.12f), new Vector3(0.14f, 0.09f, 0.07f), dashMat, hinge, false);
                }

                // Wheel (hub centered, rotates around local X)
                var wh = Mark("Wheel" + suffix, new Vector3(side * wheelX, wheelRadius, front ? wheelZFront : wheelZRear), root);
                var tire = MeshObj("Tire", meshes["WheelTire"], Vector3.zero, wh, tireMat);
                tire.localScale = Vector3.one * (wheelRadius / 0.32f);
                var rim = MeshObj("Hubcap", meshes["WheelRim"], Vector3.zero, wh, trimMat);
                rim.localScale = Vector3.one * (wheelRadius / 0.32f);
            }

            // Windshield wipers
            float wiperZ = isCoach ? 3.28f : isVan ? 1.66f : 1.12f;
            float wiperY = isCoach ? 1.38f : isVan ? 1.24f : 0.90f;
            for (int side = -1; side <= 1; side += 2)
            {
                var wp = Mark("Wiper" + (side < 0 ? "L" : "R"), new Vector3(side * 0.34f, wiperY, wiperZ), root);
                Box("Blade", new Vector3(side * -0.22f, 0.04f, 0.02f), new Vector3(0.46f, 0.022f, 0.022f), dashMat, wp, false);
            }

            // LODGroup (vehicles always keep full silhouette near, fade cull far)
            var lod = root.gameObject.AddComponent<LODGroup>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            lod.SetLODs(new[] { new LOD(0.025f, renderers) });
            lod.RecalculateBounds();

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
