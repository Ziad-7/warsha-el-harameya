using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.District
{
    /// <summary>
    /// Cuts draw calls without changing the picture. Merges the district's never-moving opaque meshes into
    /// one mesh per material and grid cell, and the rigid parts of each vehicle template (also the train and
    /// ferry) into one mesh per material and moving joint.
    /// Put on the District root. Runs in Awake: before DistrictDirector.Start does its static batching (which
    /// then only sees what was left alone here) and before anything clones a vehicle template.
    /// Colliders, names, transforms and hierarchy stay as they are: a merged object only loses its
    /// MeshFilter/MeshRenderer. Objects that break, hide or open are skipped with their children. An LODGroup
    /// is merged within itself, separately per set of LOD levels, and keeps its switch distances.
    /// </summary>
    [DefaultExecutionOrder(-500), DisallowMultipleComponent]
    public sealed class DistrictBatching : MonoBehaviour
    {
        [Tooltip("Grid cell edge in metres. Smaller culls better, larger draws fewer batches.")]
        public float cellSize = 48f;

        public int SourceCount { get; private set; }
        public int MergedCount { get; private set; }

        // Vehicle parts that code turns or opens. Names from Director.CheckContract.
        static readonly HashSet<string> Joints = new()
        {
            "DoorFL", "DoorFR", "DoorRL", "DoorRR", "RearDoor", "WheelFL", "WheelFR", "WheelRL", "WheelRR",
            "Steering", "WiperL", "WiperR", "HeadL", "HeadR"
        };

        readonly struct Key : System.IEquatable<Key>
        {
            readonly EntityId material, parent;
            readonly int x, z, layer, lods;
            readonly uint renderingLayers;
            readonly ShadowCastingMode shadows;
            readonly bool receive, mirrored;

            public Key(Transform parent, Material m, Renderer r, int x, int z, int lods, bool mirrored)
            {
                material = m.GetEntityId();
                this.parent = parent.GetEntityId();
                this.x = x; this.z = z; this.lods = lods; this.mirrored = mirrored;
                layer = r.gameObject.layer;
                renderingLayers = r.renderingLayerMask;
                shadows = r.shadowCastingMode;
                receive = r.receiveShadows;
            }

            public bool Equals(Key o) => material == o.material && parent == o.parent && x == o.x && z == o.z && lods == o.lods && layer == o.layer
                && renderingLayers == o.renderingLayers && shadows == o.shadows && receive == o.receive && mirrored == o.mirrored;
            public override bool Equals(object o) => o is Key k && Equals(k);
            public override int GetHashCode() => System.HashCode.Combine(material, parent, x, z, layer, lods, (int)shadows, mirrored);
        }

        sealed class Cell
        {
            public MeshRenderer first;
            public Material material;
            public Transform parent;
            public Vector3 origin;
            public readonly List<CombineInstance> parts = new();
            public int vertices, lods;
            public Levels group;
        }

        /// <summary>An LODGroup being merged: which levels each renderer belongs to, as a bit mask.</summary>
        sealed class Levels
        {
            public readonly LODGroup group;
            public readonly LOD[] lods;
            public readonly Dictionary<Renderer, int> mask = new();
            public readonly List<Renderer>[] kept;

            public Levels(LODGroup group)
            {
                this.group = group;
                lods = group.GetLODs();
                kept = new List<Renderer>[lods.Length];
                for (int i = 0; i < lods.Length; i++)
                {
                    kept[i] = new List<Renderer>();
                    foreach (var r in lods[i].renderers)
                        if (r) mask[r] = mask.GetValueOrDefault(r) | 1 << i;
                }
            }

            public void Add(Renderer r, int levels)
            {
                for (int i = 0; i < kept.Length; i++)
                    if ((levels & 1 << i) != 0) kept[i].Add(r);
            }

            public void Apply()
            {
                for (int i = 0; i < lods.Length; i++) lods[i].renderers = kept[i].ToArray();
                group.SetLODs(lods);
            }
        }

        readonly List<Levels> groups = new();
        readonly HashSet<Renderer> gone = new();
        readonly Dictionary<Key, Cell> cells = new();
        readonly List<(MeshFilter filter, MeshRenderer renderer)> merged = new();
        readonly HashSet<Transform> scripted = new();
        readonly List<Mesh> owned = new();

        void Awake()
        {
            if (!TryGetComponent<DistrictDirector>(out var d)) return;
            // These move as a whole: merged as rigid bodies, never into the street.
            var movers = new[] { d.sedanModel, d.vanModel, d.taxiModel, d.pickupModel, d.coachModel, d.convoyTruck, d.convoyEscortCar, d.yellowTrain, d.ferryDeck };
            scripted.UnionWith(movers);
            scripted.UnionWith(new[] { d.ferryBowRamp, d.crossingBarrierNorth, d.crossingBarrierSouth, d.marketLife });

            var geometry = transform.Find("Geometry");
            if (geometry)
            {
                var street = new GameObject("Merged").transform;
                street.SetParent(geometry, false);
                Collect(geometry, street, true, null);
            }
            foreach (var t in movers)
                if (t && !Untouchable(t)) Enter(t, t, false, null);

            foreach (var cell in cells.Values) Emit(cell);
            foreach (var (_, renderer) in merged) gone.Add(renderer);
            foreach (var g in groups)
            {
                foreach (var (renderer, levels) in g.mask)
                    if (!gone.Contains(renderer)) g.Add(renderer, levels);
                g.Apply();
            }
            foreach (var (filter, renderer) in merged)
            {
                renderer.enabled = false;
                filter.sharedMesh = null;
                Destroy(renderer);
                Destroy(filter);
            }
            SourceCount = merged.Count;
            MergedCount = cells.Count;
            groups.Clear();
            gone.Clear();
            cells.Clear();
            merged.Clear();
        }

        void OnDestroy()
        {
            foreach (var mesh in owned) Destroy(mesh);
        }

        // Objects something else pries, opens, breaks, tints or swaps at runtime.
        static bool KeepsOwnRenderer(string n) =>
            n.StartsWith("Pry_") || n.StartsWith("GateLeaf") || n.StartsWith("Crowbar_") || n.StartsWith("MooringRope")
            || n.StartsWith("Barrier") || n.StartsWith("Glass_") || n.StartsWith("Window_") || n == "NileWater"
            || n is "RearGlass" or "BrakeL" or "BrakeR" or "Steel_RearPanel";

        // Anything with its own behaviour or physics is not ours to merge, nor is what is below it.
        static bool Untouchable(Transform t) => t.TryGetComponent<Rigidbody>(out _) || t.TryGetComponent<Animator>(out _) || t.TryGetComponent<MonoBehaviour>(out _);

        void Enter(Transform t, Transform parent, bool grid, Levels levels)
        {
            if (t.TryGetComponent<LODGroup>(out var lod))
            {
                if (levels != null) return;
                groups.Add(levels = new Levels(lod));
                if (grid) { parent = t; grid = false; }
            }
            Collect(t, parent, grid, levels);
        }

        void Collect(Transform t, Transform parent, bool grid, Levels levels)
        {
            if (t.TryGetComponent<MeshRenderer>(out var r) && t.TryGetComponent<MeshFilter>(out var f) && Add(r, f, parent, grid, levels))
                merged.Add((f, r));
            foreach (Transform c in t)
            {
                if (!c.gameObject.activeSelf || scripted.Contains(c) || KeepsOwnRenderer(c.name) || Untouchable(c)) continue;
                Enter(c, !grid && Joints.Contains(c.name) ? c : parent, grid, levels);
            }
        }

        bool Add(MeshRenderer r, MeshFilter f, Transform parent, bool grid, Levels levels)
        {
            var mesh = f.sharedMesh;
            if (!r.enabled || !mesh || !mesh.isReadable || r.HasPropertyBlock()) return false;
            var materials = r.sharedMaterials;
            if (materials.Length != mesh.subMeshCount) return false;
            foreach (var m in materials)
                if (!m || m.renderQueue >= (int)RenderQueue.GeometryLast) return false;

            int x = 0, z = 0, lods = levels != null ? levels.mask.GetValueOrDefault(r) : 0;
            var origin = Vector3.zero;
            if (grid)
            {
                // Ground slabs and long walls stay separate so they do not stretch a cell's bounds.
                var bounds = r.bounds;
                if (Mathf.Max(bounds.size.x, bounds.size.z) > cellSize * 1.5f) return false;
                x = Mathf.FloorToInt(bounds.center.x / cellSize);
                z = Mathf.FloorToInt(bounds.center.z / cellSize);
                origin = new Vector3((x + .5f) * cellSize, 0, (z + .5f) * cellSize);
            }
            var toCell = Matrix4x4.Translate(-origin) * parent.worldToLocalMatrix * r.localToWorldMatrix;
            for (int i = 0; i < materials.Length; i++)
            {
                var key = new Key(parent, materials[i], r, x, z, lods, toCell.determinant < 0);
                if (!cells.TryGetValue(key, out var cell))
                    cells.Add(key, cell = new Cell { first = r, material = materials[i], parent = parent, origin = origin, lods = lods, group = levels });
                cell.parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = toCell });
                cell.vertices += mesh.vertexCount;
            }
            return true;
        }

        void Emit(Cell cell)
        {
            var mesh = new Mesh
            {
                name = cell.material.name,
                indexFormat = cell.vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.CombineMeshes(cell.parts.ToArray(), true, true, false);
            mesh.UploadMeshData(true);
            owned.Add(mesh);

            var go = new GameObject(cell.material.name) { layer = cell.first.gameObject.layer };
            go.transform.SetParent(cell.parent, false);
            go.transform.localPosition = cell.origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = cell.material;
            r.shadowCastingMode = cell.first.shadowCastingMode;
            r.receiveShadows = cell.first.receiveShadows;
            r.renderingLayerMask = cell.first.renderingLayerMask;
            r.lightProbeUsage = cell.first.lightProbeUsage;
            r.reflectionProbeUsage = cell.first.reflectionProbeUsage;
            cell.group?.Add(r, cell.lods);
        }
    }
}
