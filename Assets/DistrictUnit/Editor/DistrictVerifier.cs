#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Validates El-Marsa District.prefab against the shared FilmLink contract,
    /// material discipline, vehicle sockets, anchor clearances, and render budgets.
    /// </summary>
    public static class DistrictVerifier
    {
        static readonly string[] RequiredAnchors =
        {
            "Spawn", "CarStart", "Mill", "Market", "Payroll", "VanStop", "VanDoor",
            "Ferry", "FerryDeck", "LaneNodes", "Cover", "Patrol", "Pedestrians", "Parking",
            "SedanModel", "VanModel", "TaxiModel", "PickupModel", "CoachModel"
        };

        static readonly string[] RequiredSockets =
        {
            "SeatFL", "SeatFR", "SeatRL", "SeatRR", "EyeFL", "EyeFR",
            "DoorFL", "DoorFR", "DoorRL", "DoorRR",
            "WheelFL", "WheelFR", "WheelRL", "WheelRR",
            "Steering", "WiperL", "WiperR", "HeadL", "HeadR", "BrakeL", "BrakeR", "RearGlass"
        };

        public static bool Run(GameObject districtPrefab)
        {
            var sb = new StringBuilder();
            int failures = 0;
            void Check(bool ok, string msg)
            {
                if (!ok) failures++;
                sb.AppendLine($"  {(ok ? "PASS" : "FAIL")}  {msg}");
            }

            sb.AppendLine("=== El-Marsa District Verification Report ===");
            if (!districtPrefab) { Check(false, "District.prefab is null"); Finish(sb, failures); return false; }

            var inst = Object.Instantiate(districtPrefab);
            FilmLink.Reset();
            var director = inst.GetComponent<DistrictDirector>();
            Check(director != null, "DistrictDirector present on root");

            // OnEnable runs when instantiated active in scene; manually verify director references
            foreach (var id in RequiredAnchors)
            {
                var found = FindByName(inst.transform, id);
                Check(found != null, $"Anchor/template exists: {id}");
            }

            // Exact coordinate contract checks
            CheckCoord(Check, inst.transform, "Spawn", new Vector3(-122, 0, -117), 0.1f);
            CheckCoord(Check, inst.transform, "CarStart", new Vector3(-123, 0, -115), 0.1f);
            CheckCoord(Check, inst.transform, "Mill", new Vector3(5, 0, -47), 0.1f);
            CheckCoord(Check, inst.transform, "Market", new Vector3(-110, 0, 34), 0.1f);
            CheckCoord(Check, inst.transform, "Payroll", new Vector3(-20, 0.06f, 73), 0.1f);
            CheckCoord(Check, inst.transform, "VanStop", new Vector3(45, 0, 12), 0.1f);
            CheckCoord(Check, inst.transform, "VanDoor", new Vector3(42, 0, 12), 0.1f);
            CheckCoord(Check, inst.transform, "Ferry", new Vector3(208, 0, 72), 0.1f);
            CheckCoord(Check, inst.transform, "FerryDeck", new Vector3(208, 0, 72), 0.1f);

            // Check vehicle templates and sockets
            foreach (var vid in new[] { "SedanModel", "VanModel", "TaxiModel", "PickupModel", "CoachModel" })
            {
                var v = FindByName(inst.transform, vid);
                if (!v) continue;
                Check(!v.gameObject.activeSelf, $"{vid} is inactive template");
                Check(v.GetComponentInChildren<Rigidbody>(true) == null, $"{vid} has no Rigidbody");
                int missing = 0;
                foreach (var sock in RequiredSockets)
                    if (!FindByName(v, sock)) { missing++; sb.AppendLine($"    missing socket {vid}.{sock}"); }
                if (vid == "VanModel" && !FindByName(v, "RearDoor")) { missing++; sb.AppendLine("    missing socket VanModel.RearDoor"); }
                Check(missing == 0, $"{vid} sockets complete ({missing} missing)");
            }

            // Material & budget audit
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            int defaultMats = 0, tris = 0;
            var uniqueMats = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in renderers)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || m.name.Contains("Default-Material")) defaultMats++;
                    else uniqueMats.Add(m);
                }
                if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                    tris += mf.sharedMesh.triangles.Length / 3;
            }
            var lights = inst.GetComponentsInChildren<Light>(true);
            var pryGates = 0;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Pry_") || t.name.StartsWith("Crowbar_")) pryGates++;
            var zones = inst.GetComponentsInChildren<InteriorZone>(true);

            Check(defaultMats == 0, $"Zero Default-Material renderers (found {defaultMats})");
            Check(pryGates >= 2, $"Pryable route shortcuts present ({pryGates})");
            Check(zones.Length >= 6, $"Enterable/sheltered zones >= 6 ({zones.Length})");
            Check(FindByName(inst.transform, "Parking")?.childCount >= 24, $"Parking bays >= 24 ({FindByName(inst.transform, "Parking")?.childCount ?? 0})");
            Check(FindByName(inst.transform, "Patrol")?.childCount >= 8, $"Patrol points >= 8 ({FindByName(inst.transform, "Patrol")?.childCount ?? 0})");
            Check(FindByName(inst.transform, "Cover")?.childCount >= 12, $"Cover points >= 12 ({FindByName(inst.transform, "Cover")?.childCount ?? 0})");
            Check(FindByName(inst.transform, "LaneNodes")?.childCount >= 5, $"Traffic lane loops >= 5 ({FindByName(inst.transform, "LaneNodes")?.childCount ?? 0})");
            Check(FindByName(inst.transform, "Pedestrians")?.childCount >= 10, $"Pedestrian loops >= 10 ({FindByName(inst.transform, "Pedestrians")?.childCount ?? 0})");

            // Phase 2 data & compatibility checks
            var stops = FindByName(inst.transform, "StreetStops");
            Check(stops != null && stops.childCount >= 18, $"StreetStops >= 18 ({stops?.childCount ?? 0})");
            var mapStreets = FindByName(inst.transform, "MapStreets");
            var mapBlocks = FindByName(inst.transform, "MapBlocks");
            Check(mapStreets != null && mapStreets.childCount >= 6, $"MapStreets >= 6 ({mapStreets?.childCount ?? 0})");
            Check(mapBlocks != null && mapBlocks.childCount >= 18, $"MapBlocks >= 18 ({mapBlocks?.childCount ?? 0})");
            if (mapStreets) Check(mapStreets.GetComponentsInChildren<Collider>(true).Length == 0 && mapStreets.GetComponentsInChildren<Renderer>(true).Length == 0, "MapStreets has no colliders or renderers");
            if (mapBlocks) Check(mapBlocks.GetComponentsInChildren<Collider>(true).Length == 0 && mapBlocks.GetComponentsInChildren<Renderer>(true).Length == 0 && mapBlocks.localScale == Vector3.one, "MapBlocks unit scale, no colliders/renderers");

            // VanModel open rear aperture (must NOT contain Steel_RearPanel that CastDirector.OpenRearWindow disables/replaces awkwardly)
            var vanT = FindByName(inst.transform, "VanModel");
            Check(vanT != null && FindByName(vanT, "Steel_RearPanel") == null && FindByName(vanT, "Steel_RearTop") != null, "VanModel uses open rear-window frame (no opaque Steel_RearPanel)");

            // VolumeProfile subasset integrity
            var vp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/DistrictUnit/Settings/DistrictVolumeProfile.asset");
            int vpNull = 0, vpValid = 0;
            if (vp != null)
                foreach (var c in vp.components) if (c == null) vpNull++; else vpValid++;
            Check(vp != null && vpValid >= 5 && vpNull == 0, $"DistrictVolumeProfile valid={vpValid}, null={vpNull}");

            // CoachModel height clearance under Steel_RailOverpass (deck bottom ~6.17m)
            var opDeck = FindByName(inst.transform, "Steel_Deck");
            if (opDeck) Check(opDeck.position.y - opDeck.localScale.y * 0.5f >= 5.5f, $"Overpass clearance >= 5.5m ({opDeck.position.y - opDeck.localScale.y * 0.5f:F2}m)");

            // Check Spawn / Mill / Market / VanDoor clearance
            Physics.SyncTransforms();
            foreach (var (name, pos) in new[]
            {
                ("Spawn", new Vector3(-122, 0, -117)),
                ("Mill", new Vector3(5, 0, -47)),
                ("Market", new Vector3(-110, 0, 34)),
                ("VanDoor", new Vector3(42, 0, 12)),
                ("Payroll", new Vector3(-20, 0.06f, 73))
            })
            {
                bool blocked = Physics.CheckCapsule(pos + Vector3.up * 0.45f, pos + Vector3.up * 1.65f, 0.30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(!blocked, $"Player capsule clear at {name} {pos}");
            }

            // 1. All 5 LaneNodes closed loops swept with Coach-sized clearance box (every 3.0m)
            var lanesRoot = FindByName(inst.transform, "LaneNodes");
            int blockedLanePts = 0;
            if (lanesRoot)
            {
                var coachHalf = new Vector3(1.10f, 1.30f, 1.50f);
                foreach (Transform loop in lanesRoot)
                {
                    int n = loop.childCount;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 pA = loop.GetChild(i).position;
                        Vector3 pB = loop.GetChild((i + 1) % n).position;
                        float dist = Vector3.Distance(pA, pB);
                        Vector3 dir = (pB - pA).normalized;
                        Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;
                        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 3.0f));
                        for (int s = 0; s <= steps; s++)
                        {
                            Vector3 p = Vector3.Lerp(pA, pB, s / (float)steps);
                            var hits = Physics.OverlapBox(p + Vector3.up * 1.45f, coachHalf, rot, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                            foreach (var h in hits)
                            {
                                if (h.transform.IsChildOf(inst.transform))
                                {
                                    blockedLanePts++;
                                    sb.AppendLine($"    LANE BLOCKED: {loop.name} seg {i}->{(i + 1) % n} at {p:F1} hit {h.name}");
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            Check(blockedLanePts == 0, $"All 5 LaneNodes closed loops Coach-clear ({blockedLanePts} hits)");

            // 2. Continuous Ferry drive-on clearance for CoachModel (x=172..206, z=72)
            int ferryHits = 0, ferryGaps = 0;
            for (float fx = 172f; fx <= 206f; fx += 2.0f)
            {
                Vector3 fp = new(fx, 0f, 72f);
                var hits = Physics.OverlapBox(fp + Vector3.up * 1.45f, new Vector3(1.50f, 1.30f, 1.10f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (hits.Length > 0)
                {
                    ferryHits++;
                    sb.AppendLine($"    FERRY BLOCKED at {fp:F1} hit {hits[0].name}");
                }
                if (!Physics.Raycast(new Vector3(fx, 2.0f, 72f), Vector3.down, out var ghit, 3.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || ghit.point.y < -0.15f || ghit.point.y > 0.30f)
                {
                    ferryGaps++;
                    sb.AppendLine($"    FERRY GROUND GAP at {fp:F1} hitY={(ghit.collider ? ghit.point.y.ToString("F2") : "NONE")}");
                }
            }
            Check(ferryHits == 0 && ferryGaps == 0, $"Ferry drive-on continuous Coach-clear & flush ground (hits={ferryHits}, gaps={ferryGaps})");

            // 3. All 10 Pedestrians closed loops swept with human capsule (every 2.5m)
            var pedsRoot = FindByName(inst.transform, "Pedestrians");
            int blockedPedPts = 0;
            if (pedsRoot)
            {
                foreach (Transform loop in pedsRoot)
                {
                    int n = loop.childCount;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 pA = loop.GetChild(i).position;
                        Vector3 pB = loop.GetChild((i + 1) % n).position;
                        float dist = Vector3.Distance(pA, pB);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 2.5f));
                        for (int s = 0; s <= steps; s++)
                        {
                            Vector3 p = Vector3.Lerp(pA, pB, s / (float)steps);
                            var hits = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.65f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                            if (hits.Length > 0)
                            {
                                blockedPedPts++;
                                sb.AppendLine($"    PED BLOCKED: {loop.name} seg {i}->{(i + 1) % n} at {p:F1} hit {hits[0].name}");
                                break;
                            }
                        }
                    }
                }
            }
            Check(blockedPedPts == 0, $"All 10 Pedestrians closed loops capsule-clear ({blockedPedPts} hits)");

            // 4. All 24 Parking bays checked with exact i % 4 vehicle footprint (Taxi, Pickup, Coach, Sedan)
            var parkRoot = FindByName(inst.transform, "Parking");
            int blockedBays = 0;
            if (parkRoot)
            {
                Vector3[] bayHalf =
                {
                    new(0.90f, 0.65f, 2.20f), // 0 Taxi
                    new(0.92f, 0.78f, 2.38f), // 1 Pickup
                    new(1.12f, 1.25f, 3.35f), // 2 Coach
                    new(0.90f, 0.65f, 2.22f)  // 3 Sedan
                };
                for (int i = 0; i < parkRoot.childCount; i++)
                {
                    var bay = parkRoot.GetChild(i);
                    var he = bayHalf[i % 4];
                    var hits = Physics.OverlapBox(bay.position + Vector3.up * (he.y + 0.35f), he, bay.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (hits.Length > 0)
                    {
                        blockedBays++;
                        sb.AppendLine($"    BAY BLOCKED: {bay.name} (type {i % 4}) at {bay.position:F1} hit {hits[0].name}");
                    }
                }
            }
            Check(blockedBays == 0, $"All 24 Parking bays clear for i%4 vehicle footprints ({blockedBays} hits)");

            // 5. All StreetStops prefix & capsule clearance
            int badStops = 0, blockedStops = 0;
            if (stops)
            {
                foreach (Transform st in stops)
                {
                    bool validPrefix = st.name.StartsWith("Vendor_") || st.name.StartsWith("Queue_") || st.name.StartsWith("Workshop_") || st.name.StartsWith("Wait_");
                    if (!validPrefix) { badStops++; sb.AppendLine($"    BAD STOP PREFIX: {st.name}"); }
                    if (Physics.CheckCapsule(st.position + Vector3.up * 0.45f, st.position + Vector3.up * 1.65f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        blockedStops++;
                        sb.AppendLine($"    STOP BLOCKED: {st.name} at {st.position:F1}");
                    }
                }
            }
            Check(badStops == 0 && blockedStops == 0, $"All StreetStops prefixed & capsule-clear (bad={badStops}, blocked={blockedStops})");

            // 6. Pry tool gates enabled BoxCollider + 4 surface prefix checks
            var pryMill = FindByName(inst.transform, "Pry_MillSideGate");
            var pryMkt = FindByName(inst.transform, "Pry_MarketAlleyDoor");
            Check(pryMill && pryMill.TryGetComponent<BoxCollider>(out var pmc) && pmc.enabled, "Pry_MillSideGate has enabled BoxCollider");
            Check(pryMkt && pryMkt.TryGetComponent<BoxCollider>(out var pkmc) && pkmc.enabled, "Pry_MarketAlleyDoor has enabled BoxCollider");
            bool hasAsph = false, hasSteel = false, hasWood = false, hasMud = false;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
            {
                string cn = c.name;
                if (cn.StartsWith("Asphalt_")) hasAsph = true;
                else if (cn.StartsWith("Steel_")) hasSteel = true;
                else if (cn.StartsWith("Wood_")) hasWood = true;
                else if (cn.StartsWith("Mud_")) hasMud = true;
            }
            Check(hasAsph && hasSteel && hasWood, $"Surface prefixes present (Asphalt={hasAsph}, Steel={hasSteel}, Wood={hasWood}, Mud={hasMud})");

            // Stats summary
            sb.AppendLine("--- Stats ---");
            sb.AppendLine($"  Renderers: {renderers.Length}  Total triangles: {tris:N0}  Unique materials: {uniqueMats.Count}  Lights: {lights.Length}");
            sb.AppendLine($"  Interior zones: {zones.Length}  Pry shortcuts: {pryGates}  Failures: {failures}");

            Object.DestroyImmediate(inst);
            Finish(sb, failures);
            return failures == 0;
        }

        static void CheckCoord(System.Action<bool, string> check, Transform root, string name, Vector3 expected, float tol)
        {
            var t = FindByName(root, name);
            float d = t ? Vector3.Distance(t.position, expected) : 999f;
            check(t != null && d <= tol, $"{name} coord {expected} (err={d:F3}m)");
        }

        static Transform FindByName(Transform root, string id)
        {
            if (root.name == id) return root;
            foreach (Transform c in root)
            {
                var f = FindByName(c, id);
                if (f) return f;
            }
            return null;
        }

        static void Finish(StringBuilder sb, int failures)
        {
            Directory.CreateDirectory("Logs/District");
            File.WriteAllText("Logs/District/verify.txt", sb.ToString());
            if (failures > 0) Debug.LogError(sb.ToString());
            else Debug.Log(sb.ToString());
        }
    }
}
#endif
