using System;
using System.Collections.Generic;
using UnityEngine;

namespace Harameya.Cast
{
    public enum WardrobeStyle
    {
        ZiadRedJacket,          // Weathered dark red zip jacket, rubbed cuffs, dark Henley, worn indigo jeans, leather boots
        SeifSandJacket,         // Pale sand field jacket, pocket flaps, charcoal chinos, sneakers, wristwatch
        GomaaBlueWorkShirt,     // Faded blue work shirt, rolled sleeves + folded cuff, navy work trousers, work shoes
        HeshamDetaineeShirt,    // Washed light grey shirt with bold dark charcoal cuffs & collar band, dark trousers
        EssmatCharcoalHoodie,   // Dark charcoal hoodie, dark denim, sneakers
        FathallahTealJacket,    // Teal-slate windbreaker, dark trousers, boots
        WageehCreamJacket,      // Cream/stone zip jacket, dark slacks, leather shoes
        GuardUniform,           // 2006 Egyptian customs/port security uniform, epaulets, badge, tactical belt, boots
        CivilianCasual,         // Legacy alias -> Commuter windbreaker
        CivilianMillWorker,     // Early-shift textile mill worker: faded slate coveralls/shirt, heavy boots
        CivilianMarketVendor,   // Produce market vendor: ochre/brown apron vest over rolled-sleeve cotton shirt
        CivilianCommuter,       // Morning commuter: dark olive/charcoal 2006 windbreaker over collared shirt
        CivilianDriver,         // Microbus/taxi driver: warm muted collared work shirt, mustache, leather shoes
        CivilianDockLoader,     // Warehouse loader: heavy navy utility vest over long-sleeve Henley, cargo trousers
        CivilianElderResident   // Older resident: muted stone/brown wool cardigan coat, dark slacks, classic cap
    }

    public struct WardrobeSpec
    {
        public WardrobeStyle Style;
        public float HeightScale;
        public float ShoulderWidthScale;
        public float TorsoBulk;
        public Color SkinColor;
        public Color OuterColor;
        public Color InnerShirtColor;
        public Color CuffColor;
        public Color CollarColor;
        public Color TrousersColor;
        public Color ShoeColor;
        public Color SoleColor;
        public Color BeltColor;
        public bool RolledSleeves;
        public bool OpenCollarJacket;
        public bool HasEpaulets;
        public bool HasPocketFlaps;
        public bool HasVestOverlay;
        public Color VestColor;
        public bool LongCoatHem;
        public bool UntuckedShirt;

        public static WardrobeSpec ForStyle(WardrobeStyle style, Color skin)
        {
            var w = new WardrobeSpec
            {
                Style = style,
                HeightScale = 1.0f,
                ShoulderWidthScale = 1.0f,
                TorsoBulk = 1.0f,
                SkinColor = skin,
                InnerShirtColor = new Color(0.14f, 0.14f, 0.16f),
                BeltColor = new Color(0.13f, 0.09f, 0.07f),
                ShoeColor = new Color(0.16f, 0.12f, 0.10f),
                SoleColor = new Color(0.06f, 0.06f, 0.07f),
                RolledSleeves = false,
                OpenCollarJacket = false,
                HasEpaulets = false,
                HasPocketFlaps = false,
                HasVestOverlay = false,
                VestColor = Color.gray,
                LongCoatHem = false,
                UntuckedShirt = false
            };

            switch (style)
            {
                case WardrobeStyle.ZiadRedJacket:
                    w.HeightScale = 1.00f; w.ShoulderWidthScale = 1.02f; w.TorsoBulk = 1.03f;
                    w.OuterColor = new Color(0.45f, 0.13f, 0.13f);
                    w.CollarColor = new Color(0.36f, 0.10f, 0.10f);
                    w.CuffColor = new Color(0.20f, 0.07f, 0.07f); // Rubbed ribbed dark cuff
                    w.InnerShirtColor = new Color(0.14f, 0.14f, 0.16f);
                    w.TrousersColor = new Color(0.14f, 0.19f, 0.27f);
                    w.ShoeColor = new Color(0.22f, 0.14f, 0.09f);
                    w.OpenCollarJacket = true; w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.SeifSandJacket:
                    w.HeightScale = 0.99f; w.ShoulderWidthScale = 0.98f; w.TorsoBulk = 0.98f;
                    w.OuterColor = new Color(0.67f, 0.59f, 0.45f);
                    w.CollarColor = new Color(0.55f, 0.47f, 0.35f);
                    w.CuffColor = new Color(0.52f, 0.45f, 0.34f);
                    w.InnerShirtColor = new Color(0.16f, 0.17f, 0.16f);
                    w.TrousersColor = new Color(0.18f, 0.19f, 0.20f);
                    w.ShoeColor = new Color(0.20f, 0.20f, 0.22f);
                    w.SoleColor = new Color(0.58f, 0.56f, 0.52f); // Worn sneaker sole
                    w.OpenCollarJacket = true; w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.GomaaBlueWorkShirt:
                    w.HeightScale = 1.02f; w.ShoulderWidthScale = 1.07f; w.TorsoBulk = 1.08f;
                    w.OuterColor = new Color(0.25f, 0.39f, 0.53f);
                    w.CollarColor = new Color(0.21f, 0.33f, 0.46f);
                    w.CuffColor = new Color(0.19f, 0.31f, 0.43f);
                    w.InnerShirtColor = new Color(0.76f, 0.75f, 0.73f);
                    w.TrousersColor = new Color(0.13f, 0.16f, 0.21f);
                    w.ShoeColor = new Color(0.13f, 0.10f, 0.08f);
                    w.RolledSleeves = true; w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.HeshamDetaineeShirt:
                    w.HeightScale = 1.00f; w.ShoulderWidthScale = 0.99f; w.TorsoBulk = 0.97f;
                    w.OuterColor = new Color(0.66f, 0.67f, 0.68f);
                    w.CollarColor = new Color(0.16f, 0.18f, 0.22f); // Contrasting dark collar band
                    w.CuffColor = new Color(0.14f, 0.16f, 0.20f);   // Contrasting dark cuff
                    w.InnerShirtColor = new Color(0.24f, 0.25f, 0.27f);
                    w.TrousersColor = new Color(0.21f, 0.21f, 0.22f);
                    w.ShoeColor = new Color(0.16f, 0.16f, 0.17f);
                    w.UntuckedShirt = true;
                    break;

                case WardrobeStyle.EssmatCharcoalHoodie:
                    w.HeightScale = 1.00f;
                    w.OuterColor = new Color(0.19f, 0.20f, 0.22f);
                    w.CollarColor = new Color(0.15f, 0.16f, 0.18f);
                    w.CuffColor = new Color(0.14f, 0.15f, 0.17f);
                    w.TrousersColor = new Color(0.16f, 0.21f, 0.28f);
                    break;

                case WardrobeStyle.FathallahTealJacket:
                    w.HeightScale = 1.01f;
                    w.OuterColor = new Color(0.15f, 0.35f, 0.37f);
                    w.CollarColor = new Color(0.12f, 0.27f, 0.29f);
                    w.CuffColor = new Color(0.11f, 0.25f, 0.27f);
                    w.TrousersColor = new Color(0.17f, 0.17f, 0.19f);
                    w.OpenCollarJacket = true;
                    break;

                case WardrobeStyle.WageehCreamJacket:
                    w.HeightScale = 0.99f;
                    w.OuterColor = new Color(0.73f, 0.69f, 0.62f);
                    w.CollarColor = new Color(0.62f, 0.58f, 0.52f);
                    w.CuffColor = new Color(0.60f, 0.56f, 0.50f);
                    w.InnerShirtColor = new Color(0.82f, 0.80f, 0.76f);
                    w.TrousersColor = new Color(0.18f, 0.18f, 0.20f);
                    w.OpenCollarJacket = true;
                    break;

                case WardrobeStyle.GuardUniform:
                    w.HeightScale = 1.01f; w.ShoulderWidthScale = 1.06f; w.TorsoBulk = 1.06f;
                    w.OuterColor = new Color(0.13f, 0.18f, 0.26f);
                    w.CollarColor = new Color(0.10f, 0.14f, 0.21f);
                    w.CuffColor = new Color(0.10f, 0.14f, 0.20f);
                    w.InnerShirtColor = new Color(0.72f, 0.74f, 0.78f);
                    w.TrousersColor = new Color(0.10f, 0.13f, 0.18f);
                    w.ShoeColor = new Color(0.08f, 0.08f, 0.09f);
                    w.HasEpaulets = true; w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.CivilianMillWorker:
                    w.HeightScale = 0.99f; w.ShoulderWidthScale = 1.02f;
                    w.OuterColor = new Color(0.24f, 0.30f, 0.37f);
                    w.CollarColor = new Color(0.18f, 0.23f, 0.29f);
                    w.CuffColor = new Color(0.18f, 0.23f, 0.28f);
                    w.TrousersColor = new Color(0.19f, 0.23f, 0.28f);
                    w.ShoeColor = new Color(0.14f, 0.11f, 0.09f);
                    w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.CivilianMarketVendor:
                    w.HeightScale = 0.98f; w.TorsoBulk = 1.06f;
                    w.OuterColor = new Color(0.66f, 0.63f, 0.57f);
                    w.CollarColor = new Color(0.56f, 0.53f, 0.48f);
                    w.CuffColor = new Color(0.54f, 0.50f, 0.44f);
                    w.TrousersColor = new Color(0.20f, 0.19f, 0.18f);
                    w.RolledSleeves = true;
                    w.HasVestOverlay = true;
                    w.VestColor = new Color(0.46f, 0.32f, 0.19f); // Market apron-vest
                    break;

                case WardrobeStyle.CivilianCommuter:
                case WardrobeStyle.CivilianCasual:
                    w.HeightScale = 1.00f;
                    w.OuterColor = new Color(0.28f, 0.31f, 0.24f);
                    w.CollarColor = new Color(0.22f, 0.24f, 0.18f);
                    w.CuffColor = new Color(0.20f, 0.22f, 0.17f);
                    w.InnerShirtColor = new Color(0.64f, 0.62f, 0.56f);
                    w.TrousersColor = new Color(0.21f, 0.21f, 0.22f);
                    w.OpenCollarJacket = true;
                    break;

                case WardrobeStyle.CivilianDriver:
                    w.HeightScale = 1.01f; w.TorsoBulk = 1.07f;
                    w.OuterColor = new Color(0.44f, 0.25f, 0.20f);
                    w.CollarColor = new Color(0.35f, 0.19f, 0.15f);
                    w.CuffColor = new Color(0.36f, 0.20f, 0.16f);
                    w.InnerShirtColor = new Color(0.76f, 0.74f, 0.70f);
                    w.TrousersColor = new Color(0.16f, 0.17f, 0.19f);
                    w.RolledSleeves = true; w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.CivilianDockLoader:
                    w.HeightScale = 1.03f; w.ShoulderWidthScale = 1.08f; w.TorsoBulk = 1.10f;
                    w.OuterColor = new Color(0.34f, 0.33f, 0.30f);
                    w.CollarColor = new Color(0.24f, 0.24f, 0.22f);
                    w.CuffColor = new Color(0.26f, 0.25f, 0.23f);
                    w.TrousersColor = new Color(0.24f, 0.22f, 0.18f);
                    w.HasVestOverlay = true;
                    w.VestColor = new Color(0.16f, 0.21f, 0.28f); // Utility dock vest
                    break;

                case WardrobeStyle.CivilianElderResident:
                    w.HeightScale = 0.96f; w.ShoulderWidthScale = 0.96f; w.TorsoBulk = 1.04f;
                    w.OuterColor = new Color(0.42f, 0.38f, 0.32f);
                    w.CollarColor = new Color(0.33f, 0.29f, 0.24f);
                    w.CuffColor = new Color(0.34f, 0.30f, 0.25f);
                    w.InnerShirtColor = new Color(0.74f, 0.72f, 0.68f);
                    w.TrousersColor = new Color(0.18f, 0.17f, 0.16f);
                    w.OpenCollarJacket = true; w.LongCoatHem = true;
                    break;
            }
            return w;
        }
    }

    /// <summary>
    /// Phase 2 Anatomical Full-Body, FP Arms & Fictional Head Skinned Mesh Builder.
    /// Fixes Phase 1 shoulder horns, smooth tube sleeves, narrow ankles, boxy shoes, and mitten hands.
    /// Computes smooth vertex normals + tangents for CastCharacterLit normal/wear maps.
    /// </summary>
    public static class CastBodyMeshBuilder
    {
        private class SkinnedBuilder
        {
            public readonly List<Vector3> Verts = new List<Vector3>(3072);
            public readonly List<Vector3> Normals = new List<Vector3>(3072);
            public readonly List<Vector2> UVs = new List<Vector2>(3072);
            public readonly List<Color> Colors = new List<Color>(3072);
            public readonly List<BoneWeight> Weights = new List<BoneWeight>(3072);
            public readonly List<int> Tris = new List<int>(9216);

            public void AddLoftTube(
                Vector3[] centers, Vector2[] radii, int[] boneA, int[] boneB, float[] blendB,
                Color[] ringColors, int segs = 18, float vScale = 2.2f, bool capStart = true, bool capEnd = true,
                float[] creaseAmp = null, Func<int, float, Vector3, Color, Color> colorMod = null)
            {
                int nRings = centers.Length;
                int baseV = Verts.Count;
                float accumV = 0f;

                for (int r = 0; r < nRings; r++)
                {
                    if (r > 0) accumV += Vector3.Distance(centers[r], centers[r - 1]) * vScale;
                    Vector3 tang = r == 0 ? (centers[1] - centers[0]).normalized
                        : r == nRings - 1 ? (centers[r] - centers[r - 1]).normalized
                        : (centers[r + 1] - centers[r - 1]).normalized;
                    if (tang.sqrMagnitude < 1e-6f) tang = Vector3.up;

                    Vector3 right = Vector3.Cross(Vector3.forward, tang);
                    if (right.sqrMagnitude < 0.05f) right = Vector3.Cross(Vector3.up, tang);
                    right.Normalize();
                    Vector3 fwd = Vector3.Cross(tang, right).normalized;

                    var bw = new BoneWeight
                    {
                        boneIndex0 = boneA[r],
                        weight0 = 1f - blendB[r],
                        boneIndex1 = boneB[r],
                        weight1 = blendB[r]
                    };

                    float crease = creaseAmp != null ? creaseAmp[r] : 0f;
                    for (int s = 0; s <= segs; s++)
                    {
                        float u = (float)s / segs;
                        float ang = u * Mathf.PI * 2f;
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);
                        float dr = 1f + crease * (Mathf.Sin(ang * 3f + r * 1.15f) * 0.65f + Mathf.Cos(ang * 5f - r * 0.7f) * 0.35f);

                        Vector3 radial = right * (ca * radii[r].x * dr) + fwd * (sa * radii[r].y * dr);
                        Vector3 p = centers[r] + radial;
                        Vector3 n = (right * (ca / Mathf.Max(radii[r].x, 0.005f)) + fwd * (sa / Mathf.Max(radii[r].y, 0.005f))).normalized;

                        float shade = 0.91f + 0.08f * sa + 0.04f * Mathf.Sin(ang * 3f + r);
                        Color baseC = colorMod != null ? colorMod(r, ang, p, ringColors[r]) : ringColors[r];
                        Color c = baseC * shade;
                        c.a = 0f; // 0 = no ear transmission on clothing/body

                        Verts.Add(p);
                        Normals.Add(n);
                        UVs.Add(new Vector2(u * 2f, accumV));
                        Colors.Add(c);
                        Weights.Add(bw);
                    }
                }

                int stride = segs + 1;
                for (int r = 0; r < nRings - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int a = baseV + r * stride + s;
                        int b = a + 1;
                        int c = a + stride;
                        int d = c + 1;
                        if (Vector3.Dot(Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]), Normals[a]) >= 0f)
                        {
                            Tris.Add(a); Tris.Add(b); Tris.Add(c);
                            Tris.Add(b); Tris.Add(d); Tris.Add(c);
                        }
                        else
                        {
                            Tris.Add(a); Tris.Add(c); Tris.Add(b);
                            Tris.Add(b); Tris.Add(c); Tris.Add(d);
                        }
                    }
                }

                if (capStart) AddCap(baseV, segs, centers[0], (centers[0] - centers[1]).normalized, boneA[0], ringColors[0]);
                if (capEnd) AddCap(baseV + (nRings - 1) * stride, segs, centers[nRings - 1], (centers[nRings - 1] - centers[nRings - 2]).normalized, boneA[nRings - 1], ringColors[nRings - 1]);
            }

            private void AddCap(int ringStart, int segs, Vector3 center, Vector3 normal, int boneIdx, Color col)
            {
                int ci = Verts.Count;
                Verts.Add(center);
                Normals.Add(normal);
                UVs.Add(new Vector2(0.5f, 0.5f));
                Color cc = col * 0.85f; cc.a = 0f;
                Colors.Add(cc);
                Weights.Add(new BoneWeight { boneIndex0 = boneIdx, weight0 = 1f });

                for (int s = 0; s < segs; s++)
                {
                    int a = ringStart + s;
                    int b = ringStart + s + 1;
                    if (Vector3.Dot(Vector3.Cross(Verts[b] - center, Verts[a] - center), normal) >= 0f)
                    {
                        Tris.Add(ci); Tris.Add(b); Tris.Add(a);
                    }
                    else
                    {
                        Tris.Add(ci); Tris.Add(a); Tris.Add(b);
                    }
                }
            }

            public void AddBox(Vector3 center, Vector3 size, int boneIdx, Color col, float uvScale = 2f)
            {
                Vector3 h = size * 0.5f;
                Vector3[] faceN = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
                Vector3[] faceU = { Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.right, Vector3.right };
                Vector3[] faceV = { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.forward, Vector3.back };
                var bw = new BoneWeight { boneIndex0 = boneIdx, weight0 = 1f };
                col.a = 0f;

                for (int f = 0; f < 6; f++)
                {
                    int b = Verts.Count;
                    Vector3 n = faceN[f];
                    Vector3 u = faceU[f];
                    Vector3 v = faceV[f];
                    Vector3 fc = center + Vector3.Scale(n, h);
                    Vector3 hu = Vector3.Scale(u, h);
                    Vector3 hv = Vector3.Scale(v, h);

                    Verts.Add(fc - hu - hv);
                    Verts.Add(fc - hu + hv);
                    Verts.Add(fc + hu + hv);
                    Verts.Add(fc + hu - hv);
                    for (int i = 0; i < 4; i++)
                    {
                        Normals.Add(n);
                        Colors.Add(col);
                        Weights.Add(bw);
                    }
                    UVs.Add(new Vector2(0, 0));
                    UVs.Add(new Vector2(0, uvScale));
                    UVs.Add(new Vector2(uvScale, uvScale));
                    UVs.Add(new Vector2(uvScale, 0));

                    if (Vector3.Dot(Vector3.Cross(Verts[b + 1] - Verts[b], Verts[b + 2] - Verts[b]), n) >= 0f)
                    {
                        Tris.Add(b); Tris.Add(b + 1); Tris.Add(b + 2);
                        Tris.Add(b); Tris.Add(b + 2); Tris.Add(b + 3);
                    }
                    else
                    {
                        Tris.Add(b); Tris.Add(b + 2); Tris.Add(b + 1);
                        Tris.Add(b); Tris.Add(b + 3); Tris.Add(b + 2);
                    }
                }
            }

            public Mesh ToMesh(string name, Transform root, Transform[] bones)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Verts);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, UVs);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Tris, 0);
                mesh.boneWeights = Weights.ToArray();

                var bindposes = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    bindposes[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
                mesh.bindposes = bindposes;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static Mesh BuildBodyMesh(string name, CastSkeleton sk, WardrobeSpec spec)
        {
            sk.ResetToBindPose();
            var b = new SkinnedBuilder();
            float s = spec.HeightScale;
            float sw = spec.ShoulderWidthScale;
            float tb = spec.TorsoBulk;

            Color outer = spec.OuterColor;
            Color inner = spec.InnerShirtColor;
            Color trousers = spec.TrousersColor;
            Color belt = spec.BeltColor;
            Color collarCol = spec.CollarColor.a > 0.01f ? spec.CollarColor : outer * 0.88f;

            // 1. CONTINUOUS SCULPTED TORSO + PELVIS + RIBBED HEM / COAT HEM + FOLDED COLLAR
            float hemY = spec.LongCoatHem ? 0.88f : spec.UntuckedShirt ? 0.94f : 1.015f;
            var torsoCenters = new[]
            {
                new Vector3(0f, 0.84f * s, 0f),
                new Vector3(0f, 0.92f * s, 0f),
                new Vector3(0f, 0.985f * s, 0.002f * s),
                new Vector3(0f, 1.035f * s, 0.006f * s),
                new Vector3(0f, 1.135f * s, 0.010f * s),
                new Vector3(0f, 1.255f * s, 0.012f * s),
                new Vector3(0f, 1.375f * s, 0.009f * s),
                new Vector3(0f, 1.455f * s, 0.006f * s),
                new Vector3(0f, 1.495f * s, 0.006f * s), // Collar base / yoke
                new Vector3(0f, 1.535f * s, 0.009f * s), // Turned-up collar rim
                new Vector3(0f, 1.515f * s, 0.008f * s), // Inner collar tuck around neck!
            };
            float hemFlare = spec.LongCoatHem ? 1.10f : spec.UntuckedShirt ? 1.05f : 1.00f;
            var torsoRadii = new[]
            {
                new Vector2(0.168f * s * tb, 0.118f * s * tb),
                new Vector2(0.180f * s * tb * hemFlare, 0.128f * s * tb * hemFlare),
                new Vector2(0.172f * s * tb * hemFlare, 0.122f * s * tb * hemFlare),
                new Vector2(0.185f * s * tb, 0.132f * s * tb),
                new Vector2(0.188f * s * sw, 0.134f * s * tb),
                new Vector2(0.204f * s * sw, 0.142f * s * tb),
                new Vector2(0.218f * s * sw, 0.138f * s * tb),
                new Vector2(0.178f * s * sw, 0.114f * s), // Natural sloped traps (NO wide shelf!)
                new Vector2(0.098f * s, 0.094f * s),      // Collar outer fold
                new Vector2(0.088f * s, 0.086f * s),      // Collar lip
                new Vector2(0.062f * s, 0.064f * s),      // Inner tuck around skin neck
            };
            var torsoBA = new[] { 0, 0, 0, 1, 1, 2, 2, 2, 2, 2, 3 };
            var torsoBB = new[] { 0, 0, 1, 1, 2, 2, 2, 2, 3, 3, 3 };
            var torsoW = new[] { 0f, 0f, 0.30f, 0.15f, 0.45f, 0.0f, 0.0f, 0.10f, 0.30f, 0.40f, 0.80f };
            Color r1Col = spec.LongCoatHem ? outer * 0.90f : trousers * 1.02f;
            Color r2Col = (spec.LongCoatHem || spec.UntuckedShirt) ? outer * 0.86f : belt;
            Color r3Col = spec.OpenCollarJacket ? spec.CuffColor : outer * 0.90f; // Ribbed jacket waist hem
            var torsoC = new[]
            {
                trousers, r1Col, r2Col, r3Col, outer, outer * 1.04f, outer * 1.02f, outer * 0.96f, collarCol, collarCol * 0.94f, collarCol * 0.72f
            };
            var torsoCrease = new[] { 0f, 0.015f, 0.01f, 0.030f, 0.028f, 0.022f, 0.015f, 0.010f, 0.008f, 0f, 0f };

            b.AddLoftTube(torsoCenters, torsoRadii, torsoBA, torsoBB, torsoW, torsoC, 24, 2.8f, true, false, torsoCrease,
                (ring, ang, p, baseC) =>
                {
                    if (ring < 2 || ring > 9) return baseC;
                    // Optional vest overlay (Market Vendor / Dock Loader)
                    if (spec.HasVestOverlay && ring >= 2 && ring <= 8)
                    {
                        bool centerOpen = p.z > 0.04f && Mathf.Abs(p.x) < 0.035f * s;
                        if (!centerOpen) baseC = spec.VestColor;
                    }
                    if (p.z < 0.02f) return baseC;
                    float ax = Mathf.Abs(p.x);
                    if (spec.OpenCollarJacket && ring >= 3)
                    {
                        float vHalfW = Mathf.Lerp(0.020f, 0.052f, Mathf.InverseLerp(3f, 8f, ring)) * s;
                        if (ax < vHalfW) return inner;
                        // Zipper tape & stitched jacket facing
                        if (ax < vHalfW + 0.010f * s) return new Color(0.28f, 0.27f, 0.26f);
                        if (ax < vHalfW + 0.026f * s) return outer * 0.80f;
                    }
                    else if (ring >= 3)
                    {
                        if (ring >= 7 && ax < 0.034f * s) return inner;
                        if (ax < 0.014f * s) return outer * 0.82f; // Shirt button placket
                    }
                    // Subtle side seam shading
                    if (Mathf.Abs(p.z) < 0.018f && ring >= 3 && ring <= 7) baseC *= 0.90f;
                    return baseC;
                });

            // Stitched chest pocket flaps cleanly flush outside chest wall
            if (spec.HasPocketFlaps)
            {
                b.AddBox(new Vector3(-0.092f * s * sw, 1.30f * s, 0.140f * s * tb), new Vector3(0.066f * s, 0.072f * s, 0.010f * s), 2, outer * 0.86f);
                b.AddBox(new Vector3(0.092f * s * sw, 1.30f * s, 0.140f * s * tb), new Vector3(0.066f * s, 0.072f * s, 0.010f * s), 2, outer * 0.86f);
                // Pocket flap top ridge
                b.AddBox(new Vector3(-0.092f * s * sw, 1.330f * s, 0.145f * s * tb), new Vector3(0.068f * s, 0.018f * s, 0.008f * s), 2, outer * 0.78f);
                b.AddBox(new Vector3(0.092f * s * sw, 1.330f * s, 0.145f * s * tb), new Vector3(0.068f * s, 0.018f * s, 0.008f * s), 2, outer * 0.78f);
            }

            if (spec.HasEpaulets)
            {
                b.AddBox(new Vector3(-0.132f * s * sw, 1.448f * s, 0.008f * s), new Vector3(0.082f * s, 0.011f * s, 0.036f * s), 2, new Color(0.18f, 0.24f, 0.34f));
                b.AddBox(new Vector3(0.132f * s * sw, 1.448f * s, 0.008f * s), new Vector3(0.082f * s, 0.011f * s, 0.036f * s), 2, new Color(0.18f, 0.24f, 0.34f));
                b.AddBox(new Vector3(-0.092f * s * sw, 1.352f * s, 0.147f * s * tb), new Vector3(0.030f * s, 0.036f * s, 0.008f * s), 2, new Color(0.84f, 0.70f, 0.26f));
            }

            if (!spec.LongCoatHem && !spec.UntuckedShirt)
                b.AddBox(new Vector3(0f, 0.985f * s, 0.126f * s * tb), new Vector3(0.048f * s, 0.034f * s, 0.014f * s), 0, new Color(0.56f, 0.52f, 0.42f));

            // 1b. SOLID ANATOMICAL SKIN NECK COLUMN (bridges collar interior seamlessly into skull base from every angle!)
            Color neckSkin = spec.SkinColor;
            var neckC = new[]
            {
                new Vector3(0f, 1.465f * s, 0.008f * s),
                new Vector3(0f, 1.520f * s, 0.010f * s),
                new Vector3(0f, 1.575f * s, 0.014f * s),
                new Vector3(0f, 1.630f * s, 0.018f * s),
            };
            var neckR = new[]
            {
                new Vector2(0.062f * s, 0.064f * s),
                new Vector2(0.056f * s, 0.058f * s),
                new Vector2(0.054f * s, 0.058f * s),
                new Vector2(0.058f * s, 0.066f * s),
            };
            var neckBA = new[] { 2, 3, 3, 4 };
            var neckBB = new[] { 3, 3, 4, 4 };
            var neckW = new[] { 0.45f, 0.0f, 0.55f, 0.0f };
            var neckCols = new[] { neckSkin * 0.78f, neckSkin * 0.88f, neckSkin * 0.94f, neckSkin * 0.90f };
            b.AddLoftTube(neckC, neckR, neckBA, neckBB, neckW, neckCols, 14, 2.0f, true, true);

            // 2. BOTH ARMS + NATURAL DELTOID DOMES + ELBOW CREASES + CUFFS + SCULPTED 5-FINGER HANDS
            BuildArm(b, sk, spec, true);
            BuildArm(b, sk, spec, false);

            // 3. BOTH LEGS + KNEE CREASES + TROUSER BREAKS + SCULPTED 2006 FOOTWEAR (y = 0.000)
            BuildLeg(b, sk, spec, true);
            BuildLeg(b, sk, spec, false);

            return b.ToMesh(name, sk.transform, sk.GetBoneArray());
        }

        private static void BuildArm(SkinnedBuilder b, CastSkeleton sk, WardrobeSpec spec, bool isLeft)
        {
            float s = spec.HeightScale;
            float side = isLeft ? -1f : 1f;
            int chest = 2;
            int clav = isLeft ? 5 : 13;
            int upper = isLeft ? 6 : 14;
            int fore = isLeft ? 7 : 15;
            int hand = isLeft ? 8 : 16;
            int thumb = isLeft ? 9 : 17;
            int idx = isLeft ? 10 : 18;
            int mid = isLeft ? 11 : 19;
            int rp = isLeft ? 12 : 20;

            Vector3 pSh = sk.transform.InverseTransformPoint((isLeft ? sk.UpperArmL : sk.UpperArmR).position);
            Vector3 pEl = sk.transform.InverseTransformPoint((isLeft ? sk.ForearmL : sk.ForearmR).position);
            Vector3 pWr = sk.transform.InverseTransformPoint((isLeft ? sk.HandL : sk.HandR).position);

            Color sleeve = spec.OuterColor;
            Color cuff = spec.CuffColor;
            Color skin = spec.SkinColor;

            // Smooth anatomical deltoid dome tucked cleanly inside shoulder socket — ZERO pointy shoulder horns!
            var c = new[]
            {
                pSh + new Vector3(-side * 0.045f * s, -0.022f * s, 0f), // Deep inside shoulder socket
                pSh + new Vector3(-side * 0.014f * s, -0.020f * s, 0f), // Rounded deltoid crest
                Vector3.Lerp(pSh, pEl, 0.24f),
                Vector3.Lerp(pSh, pEl, 0.62f),
                Vector3.Lerp(pSh, pEl, 0.90f),
                pEl,
                Vector3.Lerp(pEl, pWr, 0.28f),
                Vector3.Lerp(pEl, pWr, 0.40f), // Rolled sleeve cuff roll (Gomaa / Vendor / Driver)
                Vector3.Lerp(pEl, pWr, 0.52f),
                Vector3.Lerp(pEl, pWr, 0.79f), // Long sleeve cuff start
                Vector3.Lerp(pEl, pWr, 0.93f), // Long sleeve cuff edge
                pWr,
            };
            float foreRad = spec.RolledSleeves ? 0.044f : 0.055f;
            float cuffRad = spec.RolledSleeves ? 0.036f : 0.051f;
            var r = new[]
            {
                new Vector2(0.034f * s, 0.042f * s), // Tucked dome apex (never protrudes!)
                new Vector2(0.056f * s, 0.062f * s),
                new Vector2(0.062f * s, 0.064f * s),
                new Vector2(0.056f * s, 0.058f * s),
                new Vector2(0.051f * s, 0.053f * s),
                new Vector2(0.052f * s, 0.054f * s), // Elbow fold
                new Vector2(0.054f * s, 0.056f * s),
                new Vector2((spec.RolledSleeves ? 0.059f : 0.054f) * s, (spec.RolledSleeves ? 0.061f : 0.055f) * s),
                new Vector2(foreRad * s, foreRad * 0.96f * s),
                new Vector2(cuffRad * s, cuffRad * 0.94f * s),
                new Vector2((spec.RolledSleeves ? 0.035f : 0.052f) * s, (spec.RolledSleeves ? 0.031f : 0.047f) * s),
                new Vector2(0.035f * s, 0.029f * s), // Natural wrist thickness
            };
            var ba = new[] { chest, clav, upper, upper, upper, upper, fore, fore, fore, fore, fore, hand };
            var bb = new[] { clav, upper, upper, upper, fore, fore, fore, fore, fore, fore, hand, hand };
            var w = new[] { 0.30f, 0.55f, 0.0f, 0.0f, 0.25f, 0.52f, 0.0f, 0.0f, 0.0f, 0.12f, 0.35f, 0.85f };
            var cols = new[]
            {
                sleeve * 0.92f, sleeve * 0.97f, sleeve, sleeve * 1.02f, sleeve * 0.95f, sleeve * 0.92f,
                sleeve * 0.98f,
                spec.RolledSleeves ? cuff * 0.90f : sleeve * 0.96f,
                spec.RolledSleeves ? skin : sleeve * 0.95f,
                spec.RolledSleeves ? skin : cuff,
                spec.RolledSleeves ? skin : cuff * 0.86f,
                skin
            };
            var armCrease = new[] { 0f, 0.01f, 0.02f, 0.025f, 0.035f, 0.040f, 0.025f, 0.02f, 0.015f, 0.015f, 0f, 0f };
            b.AddLoftTube(c, r, ba, bb, w, cols, 16, 3.2f, true, true, armCrease);

            BuildSculptedHand(b, pWr, s, side, hand, thumb, idx, mid, rp, skin);
        }

        private static void BuildSculptedHand(
            SkinnedBuilder b, Vector3 pWr, float s, float side,
            int hand, int thumb, int idx, int mid, int rp, Color skin)
        {
            // Sculpted palm loft (wrist -> palm swell -> knuckle ridge!) — no blocky wooden mittens!
            var pc = new[]
            {
                pWr + new Vector3(0f, 0.004f * s, 0f),
                pWr + new Vector3(-side * 0.003f * s, -0.026f * s, 0.005f * s),
                pWr + new Vector3(-side * 0.002f * s, -0.056f * s, 0.006f * s),
                pWr + new Vector3(0f, -0.078f * s, 0.004f * s),
            };
            var pr = new[]
            {
                new Vector2(0.020f * s, 0.030f * s),
                new Vector2(0.021f * s, 0.041f * s), // Thumb-web / thenar pad
                new Vector2(0.017f * s, 0.042f * s), // Knuckle ridge
                new Vector2(0.013f * s, 0.038f * s),
            };
            var pba = new[] { hand, hand, hand, hand };
            var pw = new[] { 0f, 0f, 0f, 0f };
            var pcol = new[] { skin * 0.96f, skin, skin * 1.02f, skin * 0.95f };
            b.AddLoftTube(pc, pr, pba, pba, pw, pcol, 12, 2.0f, true, true);

            // 5 individually sculpted, tapered fingers with natural anatomical PIP/DIP inward curvature!
            AddFinger(b, pWr + new Vector3(-side * 0.014f * s, -0.026f * s, 0.034f * s), new Vector3(-side * 0.010f * s, -0.046f * s, 0.020f * s), 0.0105f * s, thumb, skin, -side * 0.009f * s);
            AddFinger(b, pWr + new Vector3(-side * 0.005f * s, -0.074f * s, 0.029f * s), new Vector3(0f, -0.066f * s, 0.004f * s), 0.0088f * s, idx, skin, -side * 0.011f * s);
            AddFinger(b, pWr + new Vector3(-side * 0.001f * s, -0.077f * s, 0.010f * s), new Vector3(0f, -0.072f * s, 0f), 0.0090f * s, mid, skin, -side * 0.022f * s);
            AddFinger(b, pWr + new Vector3(side * 0.003f * s, -0.075f * s, -0.010f * s), new Vector3(0f, -0.066f * s, -0.002f * s), 0.0085f * s, rp, skin * 0.97f, -side * 0.024f * s);
            AddFinger(b, pWr + new Vector3(side * 0.006f * s, -0.071f * s, -0.028f * s), new Vector3(0f, -0.052f * s, -0.004f * s), 0.0074f * s, rp, skin * 0.95f, -side * 0.022f * s);
        }

        private static void AddFinger(SkinnedBuilder b, Vector3 start, Vector3 delta, float rad, int boneIdx, Color col, float inwardCurlX)
        {
            var c = new[]
            {
                start,
                start + delta * 0.44f + new Vector3(inwardCurlX * 0.22f, 0f, 0f),
                start + delta * 0.76f + new Vector3(inwardCurlX * 0.62f, 0f, 0f),
                start + delta * 0.95f + new Vector3(inwardCurlX, 0f, 0f)
            };
            var r = new[]
            {
                new Vector2(rad, rad * 0.95f),
                new Vector2(rad * 0.90f, rad * 0.88f),
                new Vector2(rad * 0.78f, rad * 0.75f),
                new Vector2(rad * 0.58f, rad * 0.54f),
            };
            var ba = new[] { boneIdx, boneIdx, boneIdx, boneIdx };
            var w = new[] { 0f, 0f, 0f, 0f };
            var cols = new[] { col * 0.96f, col, col * 0.98f, col * 0.92f };
            b.AddLoftTube(c, r, ba, ba, w, cols, 8, 2.0f, true, true);
        }

        private static void BuildLeg(SkinnedBuilder b, CastSkeleton sk, WardrobeSpec spec, bool isLeft)
        {
            float s = spec.HeightScale;
            int hip = 0;
            int thigh = isLeft ? 21 : 25;
            int shin = isLeft ? 22 : 26;
            int foot = isLeft ? 23 : 27;
            int toe = isLeft ? 24 : 28;

            Vector3 pTh = sk.transform.InverseTransformPoint((isLeft ? sk.ThighL : sk.ThighR).position);
            Vector3 pKn = sk.transform.InverseTransformPoint((isLeft ? sk.ShinL : sk.ShinR).position);
            Vector3 pAn = sk.transform.InverseTransformPoint((isLeft ? sk.FootL : sk.FootR).position);

            Color tr = spec.TrousersColor;
            Color shoe = spec.ShoeColor;
            Color sole = spec.SoleColor;

            // Tailored 2006 trousers with thigh fullness, knee crease, calf volume, and realistic ankle trouser break!
            var c = new[]
            {
                pTh + new Vector3(0f, 0.025f * s, 0f),
                Vector3.Lerp(pTh, pKn, 0.25f),
                Vector3.Lerp(pTh, pKn, 0.68f),
                pKn,
                Vector3.Lerp(pKn, pAn, 0.32f),
                Vector3.Lerp(pKn, pAn, 0.78f),
                pAn + new Vector3(0f, 0.032f * s, 0.008f * s), // Trouser break drape over shoe!
                pAn + new Vector3(0f, -0.005f * s, 0.005f * s),
            };
            var r = new[]
            {
                new Vector2(0.098f * s, 0.104f * s),
                new Vector2(0.092f * s, 0.098f * s),
                new Vector2(0.078f * s, 0.082f * s),
                new Vector2(0.073f * s, 0.077f * s),
                new Vector2(0.072f * s, 0.076f * s),
                new Vector2(0.068f * s, 0.072f * s), // Fuller trouser leg (NO narrow ankles!)
                new Vector2(0.072f * s, 0.076f * s), // Slight trouser break cuff flare
                new Vector2(0.060f * s, 0.064f * s),
            };
            var ba = new[] { hip, thigh, thigh, thigh, shin, shin, shin, foot };
            var bb = new[] { thigh, thigh, shin, shin, shin, foot, foot, foot };
            var w = new[] { 0.65f, 0.0f, 0.14f, 0.50f, 0.0f, 0.14f, 0.45f, 0.0f };
            var cols = new[] { tr * 0.94f, tr, tr * 1.03f, tr * 0.93f, tr, tr * 0.95f, tr * 0.88f, tr * 0.80f };
            var legCrease = new[] { 0f, 0.02f, 0.025f, 0.035f, 0.02f, 0.025f, 0.035f, 0f };
            b.AddLoftTube(c, r, ba, bb, w, cols, 16, 2.8f, true, true, legCrease);

            // Sculpted 2006 boot/sneaker (rounded vamp + heel counter + toe cap + contrasting outsole at exact y = 0.000!)
            var shoeC = new[]
            {
                new Vector3(pAn.x, 0.052f * s, pAn.z - 0.058f * s),
                new Vector3(pAn.x, 0.056f * s, pAn.z + 0.008f * s),
                new Vector3(pAn.x, 0.044f * s, pAn.z + 0.095f * s),
                new Vector3(pAn.x, 0.034f * s, pAn.z + 0.172f * s),
                new Vector3(pAn.x, 0.024f * s, pAn.z + 0.205f * s),
            };
            var shoeR = new[]
            {
                new Vector2(0.045f * s, 0.038f * s),
                new Vector2(0.050f * s, 0.042f * s),
                new Vector2(0.050f * s, 0.032f * s),
                new Vector2(0.044f * s, 0.024f * s),
                new Vector2(0.032f * s, 0.015f * s),
            };
            var sba = new[] { foot, foot, foot, toe, toe };
            var sbb = new[] { foot, foot, toe, toe, toe };
            var sw = new[] { 0f, 0f, 0.35f, 0f, 0f };
            var scols = new[] { shoe * 0.90f, shoe, shoe * 1.04f, shoe * 0.96f, shoe * 0.88f };
            b.AddLoftTube(shoeC, shoeR, sba, sbb, sw, scols, 12, 2.5f, true, true);

            // Grounded outsole sitting flush at y = 0.000..0.022
            b.AddBox(new Vector3(pAn.x, 0.011f * s, pAn.z + 0.068f * s), new Vector3(0.100f * s, 0.022f * s, 0.272f * s), foot, sole);
        }

        public static Mesh BuildFirstPersonArmsMesh(string name, Transform root, Transform[] bones, WardrobeSpec spec)
        {
            var b = new SkinnedBuilder();
            BuildFPArm(b, root, bones, spec, true, 0);
            BuildFPArm(b, root, bones, spec, false, 7);
            return b.ToMesh(name, root, bones);
        }

        private static void BuildFPArm(SkinnedBuilder b, Transform root, Transform[] bones, WardrobeSpec spec, bool isLeft, int o)
        {
            float side = isLeft ? -1f : 1f;
            Vector3 pSh = root.InverseTransformPoint(bones[o + 0].position);
            Vector3 pEl = root.InverseTransformPoint(bones[o + 1].position);
            Vector3 pWr = root.InverseTransformPoint(bones[o + 2].position);

            Color jacket = spec.OuterColor;
            Color cuff = spec.CuffColor;
            Color skin = spec.SkinColor;

            var c = new[]
            {
                pSh,
                Vector3.Lerp(pSh, pEl, 0.45f),
                pEl,
                Vector3.Lerp(pEl, pWr, 0.38f),
                Vector3.Lerp(pEl, pWr, 0.72f),
                Vector3.Lerp(pEl, pWr, 0.83f), // Ribbed jacket cuff start
                Vector3.Lerp(pEl, pWr, 0.93f), // Ribbed jacket cuff end
                pWr,
            };
            var r = new[]
            {
                new Vector2(0.068f, 0.070f),
                new Vector2(0.062f, 0.064f),
                new Vector2(0.056f, 0.058f),
                new Vector2(0.055f, 0.055f),
                new Vector2(0.054f, 0.051f),
                new Vector2(0.049f, 0.045f),
                new Vector2(0.046f, 0.041f),
                new Vector2(0.034f, 0.027f),
            };
            var ba = new[] { o + 0, o + 0, o + 0, o + 1, o + 1, o + 1, o + 1, o + 2 };
            var bb = new[] { o + 0, o + 0, o + 1, o + 1, o + 1, o + 1, o + 2, o + 2 };
            var w = new[] { 0f, 0f, 0.50f, 0f, 0.05f, 0.12f, 0.38f, 0.85f };
            var cols = new[] { jacket * 0.90f, jacket, jacket * 0.96f, jacket * 1.04f, jacket * 0.95f, cuff, cuff * 0.86f, skin };
            var crease = new[] { 0f, 0.02f, 0.035f, 0.025f, 0.02f, 0.015f, 0.01f, 0f };
            b.AddLoftTube(c, r, ba, bb, w, cols, 18, 3.6f, true, true, crease);

            // Sculpted anatomical 5-finger FP hand!
            BuildSculptedHand(b, pWr, 1.0f, side, o + 2, o + 3, o + 4, o + 5, o + 6, skin);
        }

        public static Mesh BuildFictionalHeadMesh(
            string name, Color skin, Color hair, bool isGuardCap, bool hasMustache, int seed, bool elderCap = false)
        {
            var mesh = new Mesh { name = name };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            int stacks = 22, slices = 26;
            float browY = 0.082f, eyeY = 0.064f, noseY = 0.036f, mouthY = -0.002f;
            float jawBroad = 0.94f + (seed % 3) * 0.05f;

            for (int i = 0; i <= stacks; i++)
            {
                float v = (float)i / stacks;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);

                for (int j = 0; j <= slices; j++)
                {
                    float u = (float)j / slices;
                    float theta = u * Mathf.PI * 2f;
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);

                    float rx = 0.083f * jawBroad;
                    float ry = 0.118f;
                    float rz = 0.098f;
                    if (sp < -0.15f)
                    {
                        float jt = Mathf.Clamp01((-sp - 0.15f) / 0.7f);
                        rx *= Mathf.Lerp(1.0f, 0.74f, jt);
                        rz *= Mathf.Lerp(1.0f, 0.85f, jt);
                    }

                    Vector3 p = new Vector3(sx * cp * rx, sp * ry + 0.055f, cz * cp * rz);

                    float noseW = Mathf.Exp(-Mathf.Pow(p.x / 0.017f, 2f) - Mathf.Pow((p.y - noseY) / 0.025f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += noseW * 0.023f;

                    float browW = Mathf.Exp(-Mathf.Pow((p.y - browY) / 0.014f, 2f) - Mathf.Pow(p.x / 0.058f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += browW * 0.009f;

                    float eyeL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.016f, 2f) - Mathf.Pow((p.y - eyeY) / 0.012f, 2f)) * Mathf.Clamp01(cz * 2f);
                    float eyeR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.016f, 2f) - Mathf.Pow((p.y - eyeY) / 0.012f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z -= (eyeL + eyeR) * 0.007f;

                    float lipW = Mathf.Exp(-Mathf.Pow(p.x / 0.024f, 2f) - Mathf.Pow((p.y - mouthY) / 0.009f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += lipW * 0.006f;

                    float earL = Mathf.Exp(-Mathf.Pow((p.x + 0.082f) / 0.015f, 2f) - Mathf.Pow((p.y - 0.048f) / 0.026f, 2f) - Mathf.Pow((p.z + 0.008f) / 0.016f, 2f));
                    float earR = Mathf.Exp(-Mathf.Pow((p.x - 0.082f) / 0.015f, 2f) - Mathf.Pow((p.y - 0.048f) / 0.026f, 2f) - Mathf.Pow((p.z + 0.008f) / 0.016f, 2f));
                    p.x += (earR - earL) * 0.014f;

                    Color col = skin;
                    bool isHairZone = (p.y > 0.118f) || (p.y > 0.055f && p.z < 0.015f) || (p.y > 0.018f && p.z < -0.035f);
                    if (isHairZone)
                    {
                        if (isGuardCap && p.y > 0.105f) { col = new Color(0.11f, 0.15f, 0.22f); p += p.normalized * 0.006f; }
                        else if (elderCap && p.y > 0.106f) { col = new Color(0.30f, 0.27f, 0.23f); p += p.normalized * 0.005f; }
                        else col = hair;
                    }
                    else
                    {
                        float irisL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.007f, 2f) - Mathf.Pow((p.y - eyeY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float irisR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.007f, 2f) - Mathf.Pow((p.y - eyeY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float scleraL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.013f, 2f) - Mathf.Pow((p.y - eyeY) / 0.006f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float scleraR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.013f, 2f) - Mathf.Pow((p.y - eyeY) / 0.006f, 2f)) * Mathf.Clamp01(cz * 2f);
                        col = Color.Lerp(col, new Color(0.86f, 0.84f, 0.82f), Mathf.Clamp01((scleraL + scleraR) * 0.80f));
                        col = Color.Lerp(col, new Color(0.08f, 0.06f, 0.05f), Mathf.Clamp01((irisL + irisR) * 0.95f));

                        float brL = Mathf.Exp(-Mathf.Pow((p.x + 0.030f) / 0.018f, 2f) - Mathf.Pow((p.y - browY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float brR = Mathf.Exp(-Mathf.Pow((p.x - 0.030f) / 0.018f, 2f) - Mathf.Pow((p.y - browY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        col = Color.Lerp(col, hair * 1.15f, Mathf.Clamp01((brL + brR) * 0.85f));
                        col = Color.Lerp(col, skin * new Color(0.82f, 0.64f, 0.62f), Mathf.Clamp01(lipW * 0.75f));

                        if (hasMustache)
                        {
                            float mus = Mathf.Exp(-Mathf.Pow(p.x / 0.028f, 2f) - Mathf.Pow((p.y - (mouthY + 0.012f)) / 0.007f, 2f)) * Mathf.Clamp01(cz * 2f);
                            col = Color.Lerp(col, hair * 1.1f, Mathf.Clamp01(mus * 0.88f));
                        }
                    }

                    // Store ear translucency mask in alpha!
                    col.a = Mathf.Clamp01(earL + earR);
                    verts.Add(p);
                    norms.Add(p.normalized);
                    uvs.Add(new Vector2(u, v));
                    cols.Add(col);
                }
            }

            int stride = slices + 1;
            for (int i = 0; i < stacks; i++)
            {
                for (int j = 0; j < slices; j++)
                {
                    int a = i * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Outward normal test (Unity left-handed CW winding: Cross(b-a, c-a) aligns with outward normal)
                    Vector3 outN = ((verts[a] + verts[b] + verts[c] + verts[d]) * 0.25f) - new Vector3(0f, 0.055f, 0f);
                    if (Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), outN) >= 0f)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
                }
            }

            int nBase = verts.Count;
            float[] ny = { -0.02f, -0.058f, -0.108f };
            for (int r = 0; r < ny.Length; r++)
            {
                for (int s = 0; s <= 16; s++)
                {
                    float ang = (float)s / 16f * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    verts.Add(new Vector3(ca * 0.054f, ny[r], sa * 0.056f - 0.010f));
                    norms.Add(new Vector3(ca, 0f, sa));
                    uvs.Add(new Vector2((float)s / 16f, (float)r / 2f));
                    Color nc = skin * (0.94f - r * 0.08f); nc.a = 0f;
                    cols.Add(nc);
                }
            }
            for (int r = 0; r < ny.Length - 1; r++)
            {
                for (int s = 0; s < 16; s++)
                {
                    int a = nBase + r * 17 + s;
                    int b = a + 1;
                    int c = a + 17;
                    int d = c + 1;
                    Vector3 outN = new Vector3(verts[a].x, 0f, verts[a].z + 0.010f);
                    if (Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), outN) >= 0f)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
                }
            }

            if (isGuardCap || elderCap)
            {
                int vBase = verts.Count;
                Color brimCol = isGuardCap ? new Color(0.06f, 0.07f, 0.09f, 0f) : new Color(0.24f, 0.21f, 0.18f, 0f);
                for (int s = 0; s <= 12; s++)
                {
                    float t = (float)s / 12f;
                    float ang = Mathf.Lerp(-1.05f, 1.05f, t);
                    float sx = Mathf.Sin(ang), cz = Mathf.Cos(ang);
                    verts.Add(new Vector3(sx * 0.085f, 0.114f, cz * 0.095f));
                    norms.Add(Vector3.up); uvs.Add(Vector2.zero); cols.Add(brimCol);
                    verts.Add(new Vector3(sx * 0.092f, 0.102f, cz * 0.145f));
                    norms.Add(Vector3.up); uvs.Add(Vector2.zero); cols.Add(brimCol);
                }
                for (int s = 0; s < 12; s++)
                {
                    int a = vBase + s * 2;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            int vc = verts.Count;
            var nbw = new BoneWeight[vc];
            for (int i = 0; i < vc; i++) nbw[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            mesh.boneWeights = nbw;
            mesh.bindposes = new[] { Matrix4x4.identity };

            string[] names = { "JawOpen", "MouthWide", "MouthPucker", "MouthFrown", "BrowUp", "BrowFurrow", "BlinkL", "BlinkR", "Squint", "Shout", "LipPress" };
            var zeroN = new Vector3[vc];
            foreach (var bname in names)
            {
                var dv = new Vector3[vc];
                for (int i = 0; i < vc; i++)
                {
                    Vector3 p = verts[i];
                    if (p.z < 0.02f) continue;
                    if (bname == "JawOpen" || bname == "Shout")
                    {
                        if (p.y < mouthY - 0.002f && p.y > -0.065f)
                        {
                            float w = Mathf.Clamp01((mouthY - p.y) / 0.035f) * Mathf.Clamp01((p.z - 0.02f) / 0.06f);
                            dv[i] = new Vector3(0f, -0.011f * w, -0.002f * w);
                        }
                    }
                    else if (bname == "BrowFurrow")
                    {
                        float w = Mathf.Exp(-Mathf.Pow((p.y - browY) / 0.014f, 2f) - Mathf.Pow(p.x / 0.03f, 2f));
                        dv[i] = new Vector3(0f, -0.006f * w, 0.002f * w);
                    }
                    else if (bname == "BrowUp")
                    {
                        float w = Mathf.Exp(-Mathf.Pow((p.y - browY) / 0.014f, 2f) - Mathf.Pow(p.x / 0.045f, 2f));
                        dv[i] = new Vector3(0f, 0.006f * w, 0.001f * w);
                    }
                }
                mesh.AddBlendShapeFrame(bname, 100f, dv, zeroN, zeroN);
            }

            return mesh;
        }
    }
}
