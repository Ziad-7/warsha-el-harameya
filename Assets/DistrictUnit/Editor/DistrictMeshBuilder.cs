#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Generates sculpted, UV-mapped, smooth-shaded Mesh assets for El-Marsa vehicles,
    /// props, ferry, train, and architectural silhouettes so nothing relies on raw cubes.
    /// </summary>
    public static class DistrictMeshBuilder
    {
        const string MeshDir = "Assets/DistrictUnit/Meshes";

        public static Dictionary<string, Mesh> BuildAll()
        {
            Directory.CreateDirectory(MeshDir);
            var map = new Dictionary<string, Mesh>();

            // Extruded profile vehicle lower hulls (Z = forward, Y = up, X = width)
            map["SedanLower"] = SaveMesh("SedanLower", ExtrudeSideProfile(new[]
            {
                new Vector2(-2.22f, 0.24f), new Vector2(-2.20f, 0.72f), new Vector2(-1.45f, 0.80f),
                new Vector2(1.15f, 0.82f), new Vector2(2.14f, 0.68f), new Vector2(2.22f, 0.24f)
            }, 1.78f, 0.08f));

            map["SedanRoof"] = SaveMesh("SedanRoof", ExtrudeSideProfile(new[]
            {
                new Vector2(-1.12f, 1.38f), new Vector2(-0.92f, 1.48f),
                new Vector2(0.58f, 1.48f), new Vector2(0.84f, 1.38f)
            }, 1.56f, 0.05f));

            map["VanLower"] = SaveMesh("VanLower", ExtrudeSideProfile(new[]
            {
                new Vector2(-2.68f, 0.30f), new Vector2(-2.66f, 0.92f), new Vector2(1.55f, 0.94f),
                new Vector2(2.58f, 0.86f), new Vector2(2.68f, 0.30f)
            }, 1.98f, 0.06f));

            map["PickupLower"] = SaveMesh("PickupLower", ExtrudeSideProfile(new[]
            {
                new Vector2(-2.38f, 0.32f), new Vector2(-2.36f, 0.88f), new Vector2(1.05f, 0.92f),
                new Vector2(2.30f, 0.82f), new Vector2(2.38f, 0.32f)
            }, 1.84f, 0.06f));

            map["CoachLower"] = SaveMesh("CoachLower", ExtrudeSideProfile(new[]
            {
                new Vector2(-3.38f, 0.34f), new Vector2(-3.34f, 1.05f), new Vector2(3.26f, 1.05f),
                new Vector2(3.38f, 0.34f)
            }, 2.22f, 0.06f));

            // Chamfered sculpted wheel tire (local X = axle) + hollow steering wheel torus (axis along Z)
            map["WheelTire"] = SaveMesh("WheelTire", BuildWheelMesh(0.32f, 0.21f, 16));
            map["WheelRim"] = SaveMesh("WheelRim", BuildWheelMesh(0.19f, 0.225f, 12));
            map["SteeringRing"] = SaveMesh("SteeringRing", BuildTorusMesh(0.175f, 0.017f, 18, 8));

            // Concrete Jersey barrier (authentic trapezoidal highway barrier)
            map["JerseyBarrier"] = SaveMesh("JerseyBarrier", ExtrudeSideProfile(new[]
            {
                new Vector2(-0.34f, 0.0f), new Vector2(0.34f, 0.0f),
                new Vector2(0.30f, 0.18f), new Vector2(0.16f, 0.44f),
                new Vector2(0.11f, 0.88f), new Vector2(-0.11f, 0.88f),
                new Vector2(-0.16f, 0.44f), new Vector2(-0.30f, 0.18f)
            }, 2.8f, 0.0f, true));

            // River Ferry chamfered hull (18m length along X, 11m width along Z)
            map["FerryHull"] = SaveMesh("FerryHull", ExtrudeTopProfile(new[]
            {
                new Vector2(-9.5f, -3.9f), new Vector2(-7.0f, -5.6f), new Vector2(7.0f, -5.6f),
                new Vector2(9.5f, -3.9f), new Vector2(9.5f, 3.9f), new Vector2(7.0f, 5.6f),
                new Vector2(-7.0f, 5.6f), new Vector2(-9.5f, 3.9f)
            }, -0.95f, 1.05f));

            // ENR Locomotive chamfered body (length along Z = 15m)
            map["LocoBody"] = SaveMesh("LocoBody", ExtrudeSideProfile(new[]
            {
                new Vector2(-7.4f, 0.85f), new Vector2(-7.4f, 3.55f), new Vector2(-6.7f, 4.05f),
                new Vector2(5.8f, 4.05f), new Vector2(6.5f, 3.45f), new Vector2(7.4f, 2.55f),
                new Vector2(7.4f, 0.85f)
            }, 2.85f, 0.12f));

            // Classic Nile felucca boat hull (length along Z = 7.5m)
            map["FeluccaHull"] = SaveMesh("FeluccaHull", ExtrudeTopProfile(new[]
            {
                new Vector2(-0.25f, -3.8f), new Vector2(-1.15f, -1.5f), new Vector2(-1.25f, 1.2f),
                new Vector2(-0.35f, 3.9f), new Vector2(0.35f, 3.9f), new Vector2(1.25f, 1.2f),
                new Vector2(1.15f, -1.5f), new Vector2(0.25f, -3.8f)
            }, -0.25f, 0.72f));

            // Felucca lateen sail (curved triangular canvas)
            map["FeluccaSail"] = SaveMesh("FeluccaSail", BuildSailMesh());

            // Cylinder variants (tanks, barrels, funnels, bollards)
            map["Cylinder12"] = SaveMesh("Cylinder12", BuildCylinderMesh(0.5f, 1.0f, 12));
            map["Cone12"] = SaveMesh("Cone12", BuildConeMesh(0.55f, 1.0f, 12));

            // Saved UV-subrect quads for reusable 4-quadrant wear atlas (avoids runtime Instantiate inside prefabs)
            map["WearQuadQ1"] = SaveMesh("WearQuadQ1", BuildUvQuadMesh(new Rect(0f, 0.5f, 0.5f, 0.5f)));
            map["WearQuadQ2"] = SaveMesh("WearQuadQ2", BuildUvQuadMesh(new Rect(0.5f, 0.5f, 0.5f, 0.5f)));
            map["WearQuadQ3"] = SaveMesh("WearQuadQ3", BuildUvQuadMesh(new Rect(0f, 0f, 0.5f, 0.5f)));
            map["WearQuadQ4"] = SaveMesh("WearQuadQ4", BuildUvQuadMesh(new Rect(0.5f, 0f, 0.5f, 0.5f)));

            AssetDatabase.SaveAssets();
            return map;
        }

        static Mesh BuildUvQuadMesh(Rect uvRect)
        {
            var m = new Mesh();
            m.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            });
            m.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            m.SetUVs(0, new[]
            {
                new Vector2(uvRect.xMin, uvRect.yMin),
                new Vector2(uvRect.xMax, uvRect.yMin),
                new Vector2(uvRect.xMin, uvRect.yMax),
                new Vector2(uvRect.xMax, uvRect.yMax)
            });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh SaveMesh(string name, Mesh mesh)
        {
            mesh.name = name;
            string path = $"{MeshDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>
        /// Extrudes a 2D (z, y) polygon along X (width), or (x, y) along Z if rotateToX is true.
        /// Produces crisp outward normals and world-scaled planar UVs.
        /// </summary>
        static Mesh ExtrudeSideProfile(Vector2[] profile, float width, float topTaper, bool rotateToX = false)
        {
            int n = profile.Length;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in profile) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            float hSpan = Mathf.Max(0.01f, maxY - minY);
            float hw = width * 0.5f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 Map(float wCoord, float uCoord, float yCoord) =>
                rotateToX ? new Vector3(uCoord, yCoord, wCoord) : new Vector3(wCoord, yCoord, uCoord);

            float WidthAt(float y) => hw - topTaper * ((y - minY) / hSpan);

            // Side walls (flat-shaded quads around perimeter)
            for (int i = 0; i < n; i++)
            {
                var a = profile[i];
                var b = profile[(i + 1) % n];
                float wa = WidthAt(a.y), wb = WidthAt(b.y);
                int idx = verts.Count;
                verts.Add(Map(-wa, a.x, a.y));
                verts.Add(Map(wa, a.x, a.y));
                verts.Add(Map(wb, b.x, b.y));
                verts.Add(Map(-wb, b.x, b.y));
                float segLen = Vector2.Distance(a, b);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(width * 0.45f, 0));
                uvs.Add(new Vector2(width * 0.45f, segLen * 0.45f)); uvs.Add(new Vector2(0, segLen * 0.45f));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            // Side caps (fan from centroid)
            Vector2 c = Vector2.zero;
            foreach (var p in profile) c += p;
            c /= n;
            float wc = WidthAt(c.y);

            for (int side = -1; side <= 1; side += 2)
            {
                int centerIdx = verts.Count;
                verts.Add(Map(side * wc, c.x, c.y));
                uvs.Add(new Vector2(c.x * 0.35f + 0.5f, c.y * 0.35f + 0.5f));
                int start = verts.Count;
                for (int i = 0; i < n; i++)
                {
                    var p = profile[i];
                    verts.Add(Map(side * WidthAt(p.y), p.x, p.y));
                    uvs.Add(new Vector2(p.x * 0.35f + 0.5f, p.y * 0.35f + 0.5f));
                }
                for (int i = 0; i < n; i++)
                {
                    int i0 = start + i, i1 = start + (i + 1) % n;
                    if ((side > 0) ^ rotateToX) { tris.Add(centerIdx); tris.Add(i1); tris.Add(i0); }
                    else { tris.Add(centerIdx); tris.Add(i0); tris.Add(i1); }
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh ExtrudeTopProfile(Vector2[] xz, float yBottom, float yTop)
        {
            int n = xz.Length;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i < n; i++)
            {
                var a = xz[i];
                var b = xz[(i + 1) % n];
                int idx = verts.Count;
                verts.Add(new Vector3(a.x, yBottom, a.y));
                verts.Add(new Vector3(b.x, yBottom, b.y));
                verts.Add(new Vector3(b.x, yTop, b.y));
                verts.Add(new Vector3(a.x, yTop, a.y));
                float seg = Vector2.Distance(a, b);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(seg * 0.12f, 0));
                uvs.Add(new Vector2(seg * 0.12f, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            Vector2 c = Vector2.zero;
            foreach (var p in xz) c += p;
            c /= n;
            // Top cap
            int tc = verts.Count; verts.Add(new Vector3(c.x, yTop, c.y)); uvs.Add(new Vector2(0.5f, 0.5f));
            int ts = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(new Vector3(xz[i].x, yTop, xz[i].y)); uvs.Add(xz[i] * 0.08f + Vector2.one * 0.5f); }
            for (int i = 0; i < n; i++) { tris.Add(tc); tris.Add(ts + (i + 1) % n); tris.Add(ts + i); }
            // Bottom cap
            int bc = verts.Count; verts.Add(new Vector3(c.x, yBottom, c.y)); uvs.Add(new Vector2(0.5f, 0.5f));
            int bs = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(new Vector3(xz[i].x, yBottom, xz[i].y)); uvs.Add(xz[i] * 0.08f + Vector2.one * 0.5f); }
            for (int i = 0; i < n; i++) { tris.Add(bc); tris.Add(bs + i); tris.Add(bs + (i + 1) % n); }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildTorusMesh(float majorR, float minorR, int majSegs, int minSegs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= majSegs; i++)
            {
                float u = i / (float)majSegs;
                float a = u * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                Vector3 ringCenter = new(ca * majorR, sa * majorR, 0f);
                for (int j = 0; j <= minSegs; j++)
                {
                    float v = j / (float)minSegs;
                    float b = v * Mathf.PI * 2f;
                    float cb = Mathf.Cos(b), sb = Mathf.Sin(b);
                    Vector3 n = new(ca * cb, sa * cb, sb);
                    verts.Add(ringCenter + n * minorR);
                    norms.Add(n);
                    uvs.Add(new Vector2(u * 4f, v));
                }
            }
            int stride = minSegs + 1;
            for (int i = 0; i < majSegs; i++)
            {
                for (int j = 0; j < minSegs; j++)
                {
                    int i0 = i * stride + j;
                    int i1 = (i + 1) * stride + j;
                    int i2 = (i + 1) * stride + (j + 1);
                    int i3 = i * stride + (j + 1);
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i0); tris.Add(i2); tris.Add(i3);
                }
            }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildWheelMesh(float radius, float width, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hw = width * 0.5f;

            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                Vector3 p0 = new(0, Mathf.Sin(a0) * radius, Mathf.Cos(a0) * radius);
                Vector3 p1 = new(0, Mathf.Sin(a1) * radius, Mathf.Cos(a1) * radius);
                int idx = verts.Count;
                verts.Add(p0 + Vector3.left * hw);
                verts.Add(p0 + Vector3.right * hw);
                verts.Add(p1 + Vector3.right * hw);
                verts.Add(p1 + Vector3.left * hw);
                uvs.Add(new Vector2(0, i / (float)segs)); uvs.Add(new Vector2(1, i / (float)segs));
                uvs.Add(new Vector2(1, (i + 1) / (float)segs)); uvs.Add(new Vector2(0, (i + 1) / (float)segs));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int ci = verts.Count; verts.Add(Vector3.right * side * hw); uvs.Add(Vector2.one * 0.5f);
                int s = verts.Count;
                for (int i = 0; i < segs; i++)
                {
                    float a = i * Mathf.PI * 2f / segs;
                    verts.Add(new Vector3(side * hw, Mathf.Sin(a) * radius, Mathf.Cos(a) * radius));
                    uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                }
                for (int i = 0; i < segs; i++)
                {
                    int i0 = s + i, i1 = s + (i + 1) % segs;
                    if (side > 0) { tris.Add(ci); tris.Add(i0); tris.Add(i1); }
                    else { tris.Add(ci); tris.Add(i1); tris.Add(i0); }
                }
            }
            var m = new Mesh();
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); EnsureOutwardNormals(m); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildCylinderMesh(float radius, float height, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hh = height * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                int idx = verts.Count;
                verts.Add(new Vector3(Mathf.Cos(a0) * radius, -hh, Mathf.Sin(a0) * radius));
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, -hh, Mathf.Sin(a1) * radius));
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, hh, Mathf.Sin(a1) * radius));
                verts.Add(new Vector3(Mathf.Cos(a0) * radius, hh, Mathf.Sin(a0) * radius));
                uvs.Add(new Vector2(i / (float)segs, 0)); uvs.Add(new Vector2((i + 1) / (float)segs, 0));
                uvs.Add(new Vector2((i + 1) / (float)segs, 1)); uvs.Add(new Vector2(i / (float)segs, 1));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }
            int tc = verts.Count; verts.Add(new Vector3(0, hh, 0)); uvs.Add(Vector2.one * 0.5f);
            int ts = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, hh, Mathf.Sin(a) * radius));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < segs; i++) { tris.Add(tc); tris.Add(ts + (i + 1) % segs); tris.Add(ts + i); }
            int bc = verts.Count; verts.Add(new Vector3(0, -hh, 0)); uvs.Add(Vector2.one * 0.5f);
            int bs = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -hh, Mathf.Sin(a) * radius));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < segs; i++) { tris.Add(bc); tris.Add(bs + i); tris.Add(bs + (i + 1) % segs); }

            var m = new Mesh();
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); EnsureOutwardNormals(m); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildConeMesh(float radius, float height, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hh = height * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                int idx = verts.Count;
                verts.Add(new Vector3(Mathf.Cos(a0) * radius, -hh, Mathf.Sin(a0) * radius));
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, -hh, Mathf.Sin(a1) * radius));
                verts.Add(new Vector3(0, hh, 0));
                uvs.Add(new Vector2(i / (float)segs, 0)); uvs.Add(new Vector2((i + 1) / (float)segs, 0));
                uvs.Add(new Vector2((i + 0.5f) / segs, 1));
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            }
            var m = new Mesh();
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh BuildSailMesh()
        {
            var verts = new Vector3[]
            {
                new(0, 1.3f, -2.5f), new(0.45f, 3.6f, -0.4f), new(0, 6.4f, 0.8f),
                new(0.25f, 1.5f, 2.3f), new(0.55f, 3.4f, 1.0f),
                new(0, 1.3f, -2.5f), new(0.45f, 3.6f, -0.4f), new(0, 6.4f, 0.8f),
                new(0.25f, 1.5f, 2.3f), new(0.55f, 3.4f, 1.0f)
            };
            var uvs = new Vector2[]
            {
                new(0, 0), new(0.5f, 0.5f), new(0.8f, 1), new(1, 0), new(0.8f, 0.5f),
                new(0, 0), new(0.5f, 0.5f), new(0.8f, 1), new(1, 0), new(0.8f, 0.5f)
            };
            var tris = new int[]
            {
                0,1,3, 1,4,3, 1,2,4,
                5,8,6, 6,8,9, 6,9,7
            };
            var m = new Mesh { vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static void EnsureOutwardNormals(Mesh m)
        {
            var tris = m.triangles;
            var verts = m.vertices;
            Vector3 center = Vector3.zero;
            for (int i = 0; i < verts.Length; i++) center += verts[i];
            if (verts.Length > 0) center /= verts.Length;

            // Orient every individual triangle outward from mesh centroid so side walls & caps always agree!
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                Vector3 fc = (a + b + c) / 3f;
                if (Vector3.Dot(n, fc - center) < 0f)
                    (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
            }
            m.triangles = tris;
            m.RecalculateNormals();
        }
    }
}
#endif
