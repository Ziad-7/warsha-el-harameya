using System.Collections.Generic;
using UnityEngine;

namespace Harameya.Cast
{
    public enum WardrobeStyle
    {
        ZiadRedJacket,        // Weathered dark red zip jacket over dark Henley, dark indigo jeans, leather boots
        SeifSandJacket,       // Sand/khaki field jacket over dark tee, charcoal trousers, sneakers, wristwatch
        GomaaBlueWorkShirt,   // Dusty blue work shirt (rolled sleeves!), dark navy mechanic trousers, work shoes
        HeshamDetaineeShirt,  // Light grey shirt with contrasting DARK CUFFS & collar band, dark trousers, slip-ons
        EssmatCharcoalHoodie, // Dark charcoal hoodie, dark denim, sneakers
        FathallahTealJacket,  // Teal-slate windbreaker, dark trousers, boots
        WageehCreamJacket,    // Cream/stone zip jacket, dark slacks, leather shoes
        GuardUniform,         // 2006 Egyptian security/port guard dark navy uniform, epaulets, tactical belt, boots
        CivilianCasual        // 2006 Egyptian street jacket/shirt variation
    }

    public struct WardrobeSpec
    {
        public WardrobeStyle Style;
        public float HeightScale;
        public float ShoulderWidthScale;
        public Color SkinColor;
        public Color OuterColor;
        public Color InnerShirtColor;
        public Color CuffColor;
        public Color TrousersColor;
        public Color ShoeColor;
        public Color BeltColor;
        public bool RolledSleeves;
        public bool OpenCollarJacket;
        public bool HasEpaulets;
        public bool HasPocketFlaps;

        public static WardrobeSpec ForStyle(WardrobeStyle style, Color skin)
        {
            var w = new WardrobeSpec
            {
                Style = style,
                HeightScale = 1.0f,
                ShoulderWidthScale = 1.0f,
                SkinColor = skin,
                InnerShirtColor = new Color(0.14f, 0.14f, 0.15f),
                BeltColor = new Color(0.14f, 0.10f, 0.08f),
                ShoeColor = new Color(0.16f, 0.12f, 0.10f),
                RolledSleeves = false,
                OpenCollarJacket = false,
                HasEpaulets = false,
                HasPocketFlaps = false
            };

            switch (style)
            {
                case WardrobeStyle.ZiadRedJacket:
                    w.HeightScale = 1.00f;
                    w.ShoulderWidthScale = 1.02f;
                    w.OuterColor = new Color(0.46f, 0.14f, 0.14f);
                    w.CuffColor = new Color(0.24f, 0.08f, 0.08f);
                    w.InnerShirtColor = new Color(0.15f, 0.15f, 0.16f);
                    w.TrousersColor = new Color(0.15f, 0.20f, 0.28f);
                    w.ShoeColor = new Color(0.22f, 0.14f, 0.10f);
                    w.OpenCollarJacket = true;
                    w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.SeifSandJacket:
                    w.HeightScale = 0.99f;
                    w.ShoulderWidthScale = 0.98f;
                    w.OuterColor = new Color(0.68f, 0.59f, 0.44f);
                    w.CuffColor = new Color(0.56f, 0.48f, 0.35f);
                    w.InnerShirtColor = new Color(0.16f, 0.17f, 0.16f);
                    w.TrousersColor = new Color(0.18f, 0.19f, 0.20f);
                    w.ShoeColor = new Color(0.22f, 0.22f, 0.23f);
                    w.OpenCollarJacket = true;
                    w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.GomaaBlueWorkShirt:
                    w.HeightScale = 1.02f;
                    w.ShoulderWidthScale = 1.06f;
                    w.OuterColor = new Color(0.26f, 0.40f, 0.54f);
                    w.CuffColor = new Color(0.22f, 0.34f, 0.47f);
                    w.InnerShirtColor = new Color(0.76f, 0.76f, 0.74f);
                    w.TrousersColor = new Color(0.14f, 0.17f, 0.22f);
                    w.ShoeColor = new Color(0.14f, 0.11f, 0.09f);
                    w.RolledSleeves = true;
                    w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.HeshamDetaineeShirt:
                    w.HeightScale = 1.00f;
                    w.ShoulderWidthScale = 1.00f;
                    w.OuterColor = new Color(0.70f, 0.71f, 0.72f);
                    w.CuffColor = new Color(0.15f, 0.17f, 0.21f); // Distinct dark cuff & collar band!
                    w.InnerShirtColor = new Color(0.24f, 0.25f, 0.27f);
                    w.TrousersColor = new Color(0.22f, 0.22f, 0.23f);
                    w.ShoeColor = new Color(0.16f, 0.16f, 0.17f);
                    break;

                case WardrobeStyle.EssmatCharcoalHoodie:
                    w.HeightScale = 1.00f;
                    w.OuterColor = new Color(0.19f, 0.20f, 0.22f);
                    w.CuffColor = new Color(0.14f, 0.15f, 0.17f);
                    w.TrousersColor = new Color(0.16f, 0.21f, 0.28f);
                    break;

                case WardrobeStyle.FathallahTealJacket:
                    w.HeightScale = 1.01f;
                    w.OuterColor = new Color(0.15f, 0.35f, 0.37f);
                    w.CuffColor = new Color(0.11f, 0.26f, 0.28f);
                    w.TrousersColor = new Color(0.17f, 0.17f, 0.19f);
                    w.OpenCollarJacket = true;
                    break;

                case WardrobeStyle.WageehCreamJacket:
                    w.HeightScale = 0.99f;
                    w.OuterColor = new Color(0.74f, 0.70f, 0.63f);
                    w.CuffColor = new Color(0.62f, 0.58f, 0.51f);
                    w.InnerShirtColor = new Color(0.82f, 0.80f, 0.76f);
                    w.TrousersColor = new Color(0.18f, 0.18f, 0.20f);
                    w.OpenCollarJacket = true;
                    break;

                case WardrobeStyle.GuardUniform:
                    w.HeightScale = 1.01f;
                    w.ShoulderWidthScale = 1.05f;
                    w.OuterColor = new Color(0.13f, 0.18f, 0.26f);
                    w.CuffColor = new Color(0.10f, 0.14f, 0.20f);
                    w.InnerShirtColor = new Color(0.72f, 0.74f, 0.78f);
                    w.TrousersColor = new Color(0.10f, 0.13f, 0.18f);
                    w.ShoeColor = new Color(0.08f, 0.08f, 0.09f);
                    w.HasEpaulets = true;
                    w.HasPocketFlaps = true;
                    break;

                case WardrobeStyle.CivilianCasual:
                    w.HeightScale = 0.99f;
                    w.OuterColor = new Color(0.32f, 0.35f, 0.26f);
                    w.CuffColor = new Color(0.25f, 0.27f, 0.20f);
                    w.TrousersColor = new Color(0.24f, 0.23f, 0.21f);
                    w.OpenCollarJacket = true;
                    break;
            }
            return w;
        }
    }

    /// <summary>
    /// Builds continuous, anatomically proportioned, dual-bone-weighted SkinnedMeshRenderer body meshes
    /// with 2006 Egyptian wardrobe silhouettes, articulated 5-finger hands, First-Person jacketed arms,
    /// and original fictional NPC heads (for Guards and Civilians).
    /// </summary>
    public static class CastBodyMeshBuilder
    {
        private class SkinnedBuilder
        {
            public readonly List<Vector3> Verts = new List<Vector3>(2048);
            public readonly List<Vector3> Normals = new List<Vector3>(2048);
            public readonly List<Vector2> UVs = new List<Vector2>(2048);
            public readonly List<Color> Colors = new List<Color>(2048);
            public readonly List<BoneWeight> Weights = new List<BoneWeight>(2048);
            public readonly List<int> Tris = new List<int>(6144);

            public void AddLoftTube(
                Vector3[] centers, Vector2[] radii, int[] boneA, int[] boneB, float[] blendB,
                Color[] ringColors, int segs = 16, float vScale = 2.0f, bool capStart = true, bool capEnd = true,
                float[] creaseAmp = null, System.Func<int, float, Vector3, Color, Color> colorMod = null)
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
                        float dr = 1f + crease * Mathf.Sin(ang * 3f + r * 0.9f);

                        Vector3 radial = right * (ca * radii[r].x * dr) + fwd * (sa * radii[r].y * dr);
                        Vector3 p = centers[r] + radial;
                        Vector3 n = (right * (ca / Mathf.Max(radii[r].x, 0.005f)) + fwd * (sa / Mathf.Max(radii[r].y, 0.005f))).normalized;

                        float shade = 0.92f + 0.08f * sa + 0.04f * Mathf.Sin(ang * 3f + r);
                        Color baseC = colorMod != null ? colorMod(r, ang, p, ringColors[r]) : ringColors[r];
                        Color c = baseC * shade;
                        c.a = 1f;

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
                        // Determine winding automatically against outward normal!
                        Vector3 e1 = Verts[c] - Verts[a];
                        Vector3 e2 = Verts[b] - Verts[a];
                        // Unity front-face CW => cross(e1, e2) points outward? Check cross(b-a, c-a):
                        // In Unity LH: cross(edge1, edge2) points along front normal for CW triangle (a, b, c)!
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
                Colors.Add(col * 0.86f);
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
                {
                    bindposes[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
                }
                mesh.bindposes = bindposes;
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>
        /// Build a complete skinned full-body 2006 Egyptian wardrobe mesh bound to the given CastSkeleton.
        /// </summary>
        public static Mesh BuildBodyMesh(string name, CastSkeleton sk, WardrobeSpec spec)
        {
            sk.ResetToBindPose();
            var b = new SkinnedBuilder();
            float s = spec.HeightScale;
            float sw = spec.ShoulderWidthScale;

            // Bone indices match CastSkeleton.GetBoneArray():
            // 0:Hips 1:Spine 2:Chest 3:Neck 4:Head
            // 5:ClavL 6:UpArmL 7:ForeL 8:HandL 9:ThmL 10:IdxL 11:MidL 12:RPL
            // 13:ClavR 14:UpArmR 15:ForeR 16:HandR 17:ThmR 18:IdxR 19:MidR 20:RPR
            // 21:ThighL 22:ShinL 23:FootL 24:ToeL 25:ThighR 26:ShinR 27:FootR 28:ToeR

            // 1. CONTINUOUS TORSO + PELVIS + COLLAR (Hips -> Spine -> Chest -> Neck base)
            Color outer = spec.OuterColor;
            Color inner = spec.InnerShirtColor;
            Color trousers = spec.TrousersColor;
            Color belt = spec.BeltColor;
            Color collarCol = spec.Style == WardrobeStyle.HeshamDetaineeShirt ? spec.CuffColor : outer * 0.92f;

            var torsoCenters = new[]
            {
                new Vector3(0f, 0.86f * s, 0f),
                new Vector3(0f, 0.93f * s, 0f),
                new Vector3(0f, 0.99f * s, 0f),
                new Vector3(0f, 1.04f * s, 0.005f * s),
                new Vector3(0f, 1.14f * s, 0.008f * s),
                new Vector3(0f, 1.26f * s, 0.010f * s),
                new Vector3(0f, 1.38f * s, 0.008f * s),
                new Vector3(0f, 1.46f * s, 0.006f * s),
                new Vector3(0f, 1.505f * s, 0.008f * s),
                new Vector3(0f, 1.535f * s, 0.010f * s),
            };
            var torsoRadii = new[]
            {
                new Vector2(0.165f * s, 0.115f * s),
                new Vector2(0.175f * s, 0.122f * s),
                new Vector2(0.168f * s, 0.118f * s), // Belt line
                new Vector2(0.178f * s, 0.128f * s), // Jacket hem
                new Vector2(0.184f * s * sw, 0.132f * s),
                new Vector2(0.198f * s * sw, 0.140f * s), // Ribcage
                new Vector2(0.215f * s * sw, 0.136f * s), // Upper chest
                new Vector2(0.185f * s * sw, 0.118f * s), // Shoulders/traps
                new Vector2(0.088f * s, 0.086f * s),      // Collar rim
                new Vector2(0.066f * s, 0.068f * s),      // Collar inner tuck
            };
            var torsoBA = new[] { 0, 0, 0, 1, 1, 2, 2, 2, 2, 3 };
            var torsoBB = new[] { 0, 0, 1, 1, 2, 2, 2, 3, 3, 3 };
            var torsoW = new[] { 0f, 0f, 0.35f, 0.15f, 0.45f, 0.0f, 0.0f, 0.25f, 0.65f, 0.90f };
            var torsoC = new[]
            {
                trousers, trousers * 1.03f, belt, outer * 0.88f, outer, outer * 1.04f, outer * 1.02f, outer * 0.96f, collarCol, collarCol * 0.82f
            };
            var torsoCrease = new[] { 0f, 0.01f, 0f, 0.025f, 0.02f, 0.018f, 0.012f, 0.008f, 0f, 0f };
            // Paint open jacket inner-shirt V, lapels, zipper/placket directly on torso mesh (ZERO z-fighting!)
            b.AddLoftTube(torsoCenters, torsoRadii, torsoBA, torsoBB, torsoW, torsoC, 24, 2.5f, true, false, torsoCrease,
                (ring, ang, p, baseC) =>
                {
                    if (ring < 3 || ring > 8 || p.z < 0.02f) return baseC;
                    float ax = Mathf.Abs(p.x);
                    if (spec.OpenCollarJacket)
                    {
                        float vHalfW = Mathf.Lerp(0.022f, 0.052f, Mathf.InverseLerp(3f, 8f, ring)) * s;
                        if (ax < vHalfW) return inner;
                        if (ax < vHalfW + 0.024f * s) return outer * 0.80f; // Crisp jacket lapel/zipper edge
                    }
                    else
                    {
                        if (ring >= 7 && ax < 0.032f * s) return inner; // Open top button undershirt
                        if (ax < 0.015f * s) return outer * 0.84f;       // Clean shirt button placket
                    }
                    return baseC;
                });

            // Chest pocket flaps placed cleanly proud of the chest wall (no z-fighting)
            if (spec.HasPocketFlaps)
            {
                b.AddBox(new Vector3(-0.095f * s * sw, 1.30f * s, 0.139f * s), new Vector3(0.068f * s, 0.076f * s, 0.012f * s), 2, outer * 0.88f);
                b.AddBox(new Vector3(0.095f * s * sw, 1.30f * s, 0.139f * s), new Vector3(0.068f * s, 0.076f * s, 0.012f * s), 2, outer * 0.88f);
            }

            // Guard shoulder epaulets & badge
            if (spec.HasEpaulets)
            {
                b.AddBox(new Vector3(-0.140f * s * sw, 1.452f * s, 0.008f * s), new Vector3(0.088f * s, 0.012f * s, 0.038f * s), 5, new Color(0.18f, 0.24f, 0.34f));
                b.AddBox(new Vector3(0.140f * s * sw, 1.452f * s, 0.008f * s), new Vector3(0.088f * s, 0.012f * s, 0.038f * s), 13, new Color(0.18f, 0.24f, 0.34f));
                b.AddBox(new Vector3(-0.095f * s * sw, 1.352f * s, 0.146f * s), new Vector3(0.030f * s, 0.036f * s, 0.008f * s), 2, new Color(0.84f, 0.70f, 0.26f));
            }

            // Belt buckle
            b.AddBox(new Vector3(0f, 0.99f * s, 0.123f * s), new Vector3(0.052f * s, 0.038f * s, 0.016f * s), 0, new Color(0.58f, 0.54f, 0.44f));

            // 2. BOTH ARMS + SLEEVES + CUFFS + ARTICULATED 5-FINGER HANDS
            BuildArm(b, sk, spec, true);
            BuildArm(b, sk, spec, false);

            // 3. BOTH LEGS + TROUSERS + 2006 FOOTWEAR (exact sole at y = 0.000!)
            BuildLeg(b, sk, spec, true);
            BuildLeg(b, sk, spec, false);

            return b.ToMesh(name, sk.transform, sk.GetBoneArray());
        }

        private static void BuildArm(SkinnedBuilder b, CastSkeleton sk, WardrobeSpec spec, bool isLeft)
        {
            float s = spec.HeightScale;
            float side = isLeft ? -1f : 1f;
            int clav = isLeft ? 5 : 13;
            int upper = isLeft ? 6 : 14;
            int fore = isLeft ? 7 : 15;
            int hand = isLeft ? 8 : 16;
            int thumb = isLeft ? 9 : 17;
            int idx = isLeft ? 10 : 18;
            int mid = isLeft ? 11 : 19;
            int rp = isLeft ? 12 : 20;

            Vector3 pSh = (isLeft ? sk.UpperArmL : sk.UpperArmR).position;
            Vector3 pEl = (isLeft ? sk.ForearmL : sk.ForearmR).position;
            Vector3 pWr = (isLeft ? sk.HandL : sk.HandR).position;

            // Convert world positions back to skeleton root local space
            pSh = sk.transform.InverseTransformPoint(pSh);
            pEl = sk.transform.InverseTransformPoint(pEl);
            pWr = sk.transform.InverseTransformPoint(pWr);

            Color sleeve = spec.OuterColor;
            Color cuff = spec.CuffColor;
            Color skin = spec.SkinColor;

            // Smooth human deltoid curve tucked naturally below trapezius slope (zero pointy armor pads!)
            var c = new[]
            {
                pSh + new Vector3(-side * 0.038f * s, -0.012f * s, 0f),
                pSh + new Vector3(-side * 0.006f * s, -0.022f * s, 0f),
                Vector3.Lerp(pSh, pEl, 0.35f),
                Vector3.Lerp(pSh, pEl, 0.78f),
                pEl,
                Vector3.Lerp(pEl, pWr, 0.35f),
                Vector3.Lerp(pEl, pWr, 0.45f),
                Vector3.Lerp(pEl, pWr, 0.78f),
                Vector3.Lerp(pEl, pWr, 0.94f),
                pWr,
            };
            float foreRad = spec.RolledSleeves ? 0.043f : 0.054f;
            float cuffRad = spec.RolledSleeves ? 0.036f : 0.049f;
            var r = new[]
            {
                new Vector2(0.054f * s, 0.062f * s),
                new Vector2(0.064f * s, 0.068f * s),
                new Vector2(0.060f * s, 0.062f * s),
                new Vector2(0.054f * s, 0.056f * s),
                new Vector2(0.052f * s, 0.054f * s),
                new Vector2((spec.RolledSleeves ? 0.055f : 0.053f) * s, (spec.RolledSleeves ? 0.057f : 0.055f) * s),
                new Vector2(foreRad * s, foreRad * 0.96f * s),
                new Vector2(cuffRad * s, cuffRad * 0.92f * s),
                new Vector2((spec.RolledSleeves ? 0.034f : 0.051f) * s, (spec.RolledSleeves ? 0.030f : 0.047f) * s),
                new Vector2(0.035f * s, 0.028f * s),
            };
            var ba = new[] { clav, clav, upper, upper, upper, fore, fore, fore, fore, hand };
            var bb = new[] { upper, upper, upper, fore, fore, fore, fore, fore, hand, hand };
            var w = new[] { 0.35f, 0.72f, 0.0f, 0.25f, 0.52f, 0.0f, 0.0f, 0.12f, 0.35f, 0.85f };
            var cols = new[]
            {
                sleeve * 0.94f, sleeve, sleeve * 1.02f, sleeve * 0.98f, sleeve * 0.94f,
                spec.RolledSleeves ? cuff : sleeve,
                spec.RolledSleeves ? skin : sleeve * 0.96f,
                spec.RolledSleeves ? skin : cuff,
                spec.RolledSleeves ? skin : cuff * 0.88f,
                skin
            };
            b.AddLoftTube(c, r, ba, bb, w, cols, 14, 3.0f, true, true);

            // Sculpted Palm
            b.AddBox(pWr + new Vector3(0f, -0.042f * s, 0.006f * s), new Vector3(0.032f * s, 0.078f * s, 0.076f * s), hand, skin * 0.98f);

            // Articulated fingers (Thumb, Index, Middle, Ring+Pinky)
            AddFinger(b, pWr + new Vector3(-side * 0.018f * s, -0.028f * s, 0.034f * s), new Vector3(-side * 0.012f * s, -0.052f * s, 0.024f * s), 0.011f * s, thumb, skin);
            AddFinger(b, pWr + new Vector3(-side * 0.008f * s, -0.076f * s, 0.026f * s), new Vector3(0f, -0.070f * s, 0.004f * s), 0.0095f * s, idx, skin);
            AddFinger(b, pWr + new Vector3(-side * 0.002f * s, -0.080f * s, 0.006f * s), new Vector3(0f, -0.076f * s, 0f), 0.0095f * s, mid, skin);
            AddFinger(b, pWr + new Vector3(side * 0.008f * s, -0.075f * s, -0.016f * s), new Vector3(0f, -0.066f * s, -0.004f * s), 0.0135f * s, rp, skin * 0.96f);
        }

        private static void AddFinger(SkinnedBuilder b, Vector3 start, Vector3 delta, float rad, int boneIdx, Color col)
        {
            var c = new[] { start, start + delta * 0.55f, start + delta };
            var r = new[] { new Vector2(rad, rad), new Vector2(rad * 0.88f, rad * 0.88f), new Vector2(rad * 0.68f, rad * 0.68f) };
            var ba = new[] { boneIdx, boneIdx, boneIdx };
            var bb = new[] { boneIdx, boneIdx, boneIdx };
            var w = new[] { 0f, 0f, 0f };
            var cols = new[] { col, col * 0.98f, col * 0.94f };
            b.AddLoftTube(c, r, ba, bb, w, cols, 8, 2.0f, true, true);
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

            var c = new[]
            {
                pTh + new Vector3(0f, 0.02f * s, 0f),
                Vector3.Lerp(pTh, pKn, 0.25f),
                Vector3.Lerp(pTh, pKn, 0.68f),
                pKn,
                Vector3.Lerp(pKn, pAn, 0.32f),
                Vector3.Lerp(pKn, pAn, 0.78f),
                pAn + new Vector3(0f, 0.02f * s, 0f),
            };
            var r = new[]
            {
                new Vector2(0.092f * s, 0.096f * s),
                new Vector2(0.088f * s, 0.092f * s),
                new Vector2(0.074f * s, 0.078f * s),
                new Vector2(0.068f * s, 0.072f * s),
                new Vector2(0.066f * s, 0.070f * s),
                new Vector2(0.058f * s, 0.060f * s),
                new Vector2(0.056f * s, 0.058f * s),
            };
            var ba = new[] { hip, thigh, thigh, thigh, shin, shin, shin };
            var bb = new[] { thigh, thigh, shin, shin, shin, foot, foot };
            var w = new[] { 0.65f, 0.0f, 0.12f, 0.50f, 0.0f, 0.12f, 0.35f };
            var cols = new[] { tr * 0.94f, tr, tr * 1.02f, tr * 0.95f, tr, tr * 0.94f, tr * 0.88f };
            b.AddLoftTube(c, r, ba, bb, w, cols, 14, 2.5f, true, true);

            // Grounded 2006 boot/sneaker (sole sits precisely at y = 0.000!)
            float soleY = 0.036f * s;
            b.AddBox(new Vector3(pAn.x, soleY + 0.015f * s, pAn.z + 0.028f * s), new Vector3(0.096f * s, 0.074f * s, 0.175f * s), foot, shoe);
            b.AddBox(new Vector3(pAn.x, soleY * 0.85f, pAn.z + 0.135f * s), new Vector3(0.092f * s, 0.056f * s, 0.105f * s), toe, shoe * 1.06f);
            // Dark rubber sole plate touching y = 0.000
            b.AddBox(new Vector3(pAn.x, 0.010f * s, pAn.z + 0.065f * s), new Vector3(0.100f * s, 0.020f * s, 0.255f * s), foot, new Color(0.07f, 0.07f, 0.08f));
        }

        /// <summary>
        /// Build dedicated high-craft First-Person Jacketed Arms mesh (Ziad's weathered dark red jacket sleeves,
        /// ribbed cuffs, wrists, and articulated 5-finger hands) for Play mode.
        /// </summary>
        public static Mesh BuildFirstPersonArmsMesh(
            string name, Transform root, Transform[] bones, WardrobeSpec spec)
        {
            // Bone order for FP arms:
            // 0:UpperL 1:ForeL 2:HandL 3:ThumbL 4:IndexL 5:MidL 6:RPL
            // 7:UpperR 8:ForeR 9:HandR 10:ThumbR 11:IndexR 12:MidR 13:RPR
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
                Vector3.Lerp(pEl, pWr, 0.42f),
                Vector3.Lerp(pEl, pWr, 0.78f),
                Vector3.Lerp(pEl, pWr, 0.91f),
                pWr,
            };
            var r = new[]
            {
                new Vector2(0.068f, 0.070f),
                new Vector2(0.062f, 0.064f),
                new Vector2(0.056f, 0.058f),
                new Vector2(0.054f, 0.054f),
                new Vector2(0.052f, 0.048f),
                new Vector2(0.047f, 0.042f),
                new Vector2(0.034f, 0.026f),
            };
            var ba = new[] { o + 0, o + 0, o + 0, o + 1, o + 1, o + 1, o + 2 };
            var bb = new[] { o + 0, o + 0, o + 1, o + 1, o + 1, o + 2, o + 2 };
            var w = new[] { 0f, 0f, 0.50f, 0f, 0.08f, 0.35f, 0.85f };
            var cols = new[] { jacket * 0.92f, jacket, jacket * 0.96f, jacket * 1.03f, cuff, cuff * 0.90f, skin };
            b.AddLoftTube(c, r, ba, bb, w, cols, 16, 3.5f, true, true);

            // Palm + back-of-hand knuckle sculpt
            b.AddBox(pWr + new Vector3(0f, -0.040f, 0.005f), new Vector3(0.030f, 0.076f, 0.076f), o + 2, skin);
            AddFinger(b, pWr + new Vector3(-side * 0.018f, -0.026f, 0.034f), new Vector3(-side * 0.012f, -0.054f, 0.026f), 0.011f, o + 3, skin);
            AddFinger(b, pWr + new Vector3(-side * 0.008f, -0.075f, 0.027f), new Vector3(0f, -0.072f, 0.004f), 0.0095f, o + 4, skin);
            AddFinger(b, pWr + new Vector3(-side * 0.002f, -0.080f, 0.007f), new Vector3(0f, -0.078f, 0f), 0.0095f, o + 5, skin);
            AddFinger(b, pWr + new Vector3(side * 0.008f, -0.074f, -0.016f), new Vector3(0f, -0.068f, -0.004f), 0.0135f, o + 6, skin * 0.95f);
        }

        /// <summary>
        /// Build an original fictional 2006 Egyptian head mesh (for Guards & Civilians — never team scans!)
        /// with sculpted nose, brow ridge, cheekbones, ears, hair/cap/mustache, and 10 functional BlendShapes.
        /// </summary>
        public static Mesh BuildFictionalHeadMesh(string name, Color skin, Color hair, bool isGuardCap, bool hasMustache, int seed)
        {
            var mesh = new Mesh { name = name };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            // Sculpted UV-sphere cranium + jaw + nose + brow + ears
            int stacks = 22, slices = 26;
            float browY = 0.082f, eyeY = 0.064f, noseY = 0.036f, mouthY = -0.002f;

            for (int i = 0; i <= stacks; i++)
            {
                float v = (float)i / stacks; // 0 = neck bottom, 1 = crown
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);

                for (int j = 0; j <= slices; j++)
                {
                    float u = (float)j / slices;
                    float theta = u * Mathf.PI * 2f; // 0 = +Z front
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);

                    float rx = 0.084f;
                    float ry = 0.118f;
                    float rz = 0.098f;
                    // Taper jaw below mouth
                    if (sp < -0.15f)
                    {
                        float jt = Mathf.Clamp01((-sp - 0.15f) / 0.7f);
                        rx *= Mathf.Lerp(1.0f, 0.72f, jt);
                        rz *= Mathf.Lerp(1.0f, 0.84f, jt);
                    }

                    Vector3 p = new Vector3(sx * cp * rx, sp * ry + 0.055f, cz * cp * rz);

                    // Sculpt nose bridge & tip
                    float noseW = Mathf.Exp(-Mathf.Pow(p.x / 0.017f, 2f) - Mathf.Pow((p.y - noseY) / 0.025f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += noseW * 0.022f;

                    // Sculpt brow ridge
                    float browW = Mathf.Exp(-Mathf.Pow((p.y - browY) / 0.014f, 2f) - Mathf.Pow(p.x / 0.058f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += browW * 0.008f;

                    // Sculpt subtle eye socket recess
                    float eyeL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.016f, 2f) - Mathf.Pow((p.y - eyeY) / 0.012f, 2f)) * Mathf.Clamp01(cz * 2f);
                    float eyeR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.016f, 2f) - Mathf.Pow((p.y - eyeY) / 0.012f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z -= (eyeL + eyeR) * 0.007f;

                    // Sculpt lips
                    float lipW = Mathf.Exp(-Mathf.Pow(p.x / 0.024f, 2f) - Mathf.Pow((p.y - mouthY) / 0.009f, 2f)) * Mathf.Clamp01(cz * 2f);
                    p.z += lipW * 0.006f;

                    // Sculpt ears
                    float earL = Mathf.Exp(-Mathf.Pow((p.x + 0.082f) / 0.015f, 2f) - Mathf.Pow((p.y - 0.048f) / 0.026f, 2f) - Mathf.Pow((p.z + 0.008f) / 0.016f, 2f));
                    float earR = Mathf.Exp(-Mathf.Pow((p.x - 0.082f) / 0.015f, 2f) - Mathf.Pow((p.y - 0.048f) / 0.026f, 2f) - Mathf.Pow((p.z + 0.008f) / 0.016f, 2f));
                    p.x += (earR - earL) * 0.014f;

                    // Vertex colors: skin, hair cap, eyes, eyebrows, lips, optional mustache
                    Color col = skin;
                    bool isHairZone = (p.y > 0.118f) || (p.y > 0.055f && p.z < 0.015f) || (p.y > 0.018f && p.z < -0.035f);
                    if (isHairZone)
                    {
                        col = isGuardCap && p.y > 0.105f ? new Color(0.11f, 0.15f, 0.22f) : hair;
                        if (isGuardCap && p.y > 0.112f) p += p.normalized * 0.006f;
                    }
                    else
                    {
                        // Painted dark irises + brows + lips + optional mustache for expressive fictional faces
                        float irisL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.007f, 2f) - Mathf.Pow((p.y - eyeY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float irisR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.007f, 2f) - Mathf.Pow((p.y - eyeY) / 0.005f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float scleraL = Mathf.Exp(-Mathf.Pow((p.x + 0.031f) / 0.013f, 2f) - Mathf.Pow((p.y - eyeY) / 0.006f, 2f)) * Mathf.Clamp01(cz * 2f);
                        float scleraR = Mathf.Exp(-Mathf.Pow((p.x - 0.031f) / 0.013f, 2f) - Mathf.Pow((p.y - eyeY) / 0.006f, 2f)) * Mathf.Clamp01(cz * 2f);
                        col = Color.Lerp(col, new Color(0.84f, 0.82f, 0.80f), Mathf.Clamp01((scleraL + scleraR) * 0.75f));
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
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            // Neck stem plugging cleanly into collar
            int nBase = verts.Count;
            float[] ny = { -0.02f, -0.055f, -0.105f };
            for (int r = 0; r < ny.Length; r++)
            {
                for (int s = 0; s <= 16; s++)
                {
                    float ang = (float)s / 16f * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    verts.Add(new Vector3(ca * 0.052f, ny[r], sa * 0.054f - 0.010f));
                    norms.Add(new Vector3(ca, 0f, sa));
                    uvs.Add(new Vector2((float)s / 16f, (float)r / 2f));
                    cols.Add(skin * (0.94f - r * 0.08f));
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
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            // Guard cap visor brim if guard
            if (isGuardCap)
            {
                int vBase = verts.Count;
                for (int s = 0; s <= 12; s++)
                {
                    float t = (float)s / 12f;
                    float ang = Mathf.Lerp(-1.05f, 1.05f, t);
                    float sx = Mathf.Sin(ang), cz = Mathf.Cos(ang);
                    verts.Add(new Vector3(sx * 0.085f, 0.114f, cz * 0.095f));
                    norms.Add(Vector3.up); uvs.Add(Vector2.zero); cols.Add(new Color(0.06f, 0.07f, 0.09f));
                    verts.Add(new Vector3(sx * 0.092f, 0.102f, cz * 0.145f));
                    norms.Add(Vector3.up); uvs.Add(Vector2.zero); cols.Add(new Color(0.05f, 0.06f, 0.08f));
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
            mesh.RecalculateBounds();

            // Bind 1-bone skinning to HeadSocket so SkinnedMeshRenderer & BlendShapes render cleanly in URP
            int vc = verts.Count;
            var nbw = new BoneWeight[vc];
            for (int i = 0; i < vc; i++) nbw[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            mesh.boneWeights = nbw;
            mesh.bindposes = new[] { Matrix4x4.identity };

            // Add matching 10 BlendShapes so CastFacialPerformance works uniformly on NPCs too!
            string[] names = { "JawOpen", "MouthWide", "MouthPucker", "MouthFrown", "BrowUp", "BrowFurrow", "BlinkL", "BlinkR", "Squint", "Shout" };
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
                            dv[i] = new Vector3(0f, -0.014f * w, -0.003f * w);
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
                        dv[i] = new Vector3(0f, 0.007f * w, 0.001f * w);
                    }
                }
                mesh.AddBlendShapeFrame(bname, 100f, dv, zeroN, zeroN);
            }

            return mesh;
        }
    }
}

