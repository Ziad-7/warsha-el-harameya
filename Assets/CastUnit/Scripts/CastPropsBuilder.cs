using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Builds Cast-owned 2006 narrative props:
    /// - Cassette Deck + rotating spoked cassette hubs (Tape 0-6s, FlashbackTape 6-15s, FinaleTape)
    /// - Freight Office Desk + Anonymous Captor Hand with exact IndexTip contact anchor (6-15s)
    /// - Handcuffs on Hesham's wrists (detachable on Rescue)
    /// - Seif's & Ziad's 2006 brushed-steel wristwatch
    /// - Steel Payroll Case + solid wooden ferry deck cargo crate (Finale 5-10s)
    /// </summary>
    public static class CastPropsBuilder
    {
        public class CassetteDeckRig
        {
            public Transform Root;
            public Transform ReelLeft;
            public Transform ReelRight;
            public Transform StopButton;
            public Vector3 StopButtonRestPos;

            public void SampleAt(float time, bool playing, float stopPress01)
            {
                if (playing)
                {
                    float deg = -time * 165f;
                    if (ReelLeft) ReelLeft.localRotation = Quaternion.Euler(0f, deg, 0f);
                    if (ReelRight) ReelRight.localRotation = Quaternion.Euler(0f, deg * 1.12f, 0f);
                }
                if (StopButton)
                {
                    StopButton.localPosition = StopButtonRestPos + new Vector3(0f, -0.0065f * Mathf.Clamp01(stopPress01), 0f);
                }
            }
        }

        public class CaptorHandRig
        {
            public Transform Root;
            public Transform IndexTip;
        }

        public static CassetteDeckRig CreateCassetteDeck(Transform parent, string name, Material darkMat, Material metalMat, Material cassetteMat)
        {
            var rig = new CassetteDeckRig();
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            rig.Root = root.transform;

            // 2006 portable/desktop cassette recorder chassis (24cm x 4.2cm x 14.5cm)
            MakeBox("Chassis", root.transform, new Vector3(0f, 0.021f, 0f), new Vector3(0.24f, 0.042f, 0.145f), darkMat);
            MakeBox("SpeakerGrille", root.transform, new Vector3(0.068f, 0.043f, 0.005f), new Vector3(0.075f, 0.003f, 0.095f), metalMat);

            // Cassette shell sitting in well (10.2cm x 1.1cm x 6.4cm)
            MakeBox("CassetteBody", root.transform, new Vector3(-0.036f, 0.044f, 0.008f), new Vector3(0.102f, 0.011f, 0.064f), cassetteMat);

            // Spoked rotating cassette hubs aligned directly over cassette spool windows (preserved integration fix)
            rig.ReelLeft = MakeSpokedReel("ReelL", root.transform, new Vector3(-0.060f, 0.0505f, 0.011f), metalMat, darkMat);
            rig.ReelRight = MakeSpokedReel("ReelR", root.transform, new Vector3(-0.012f, 0.0505f, 0.011f), metalMat, darkMat);

            // Mechanical row of 5 tactile buttons along front edge (Play, Rew, FF, Stop, Eject)
            for (int i = 0; i < 5; i++)
            {
                float bx = -0.088f + i * 0.026f;
                var btn = MakeBox("Btn_" + i, root.transform, new Vector3(bx, 0.044f, -0.056f), new Vector3(0.021f, 0.012f, 0.024f), i == 3 ? metalMat : darkMat);
                if (i == 3) // STOP button
                {
                    rig.StopButton = btn.transform;
                    rig.StopButtonRestPos = btn.transform.localPosition;
                }
            }

            return rig;
        }

        private static Transform MakeSpokedReel(string name, Transform parent, Vector3 localPos, Material hubMat, Material darkMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "HubRing";
            ring.transform.SetParent(pivot, false);
            ring.transform.localScale = new Vector3(0.020f, 0.0018f, 0.020f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = hubMat;

            for (int k = 0; k < 3; k++)
            {
                var sp = MakeBox("Spoke_" + k, pivot, new Vector3(0f, 0.0021f, 0f), new Vector3(0.017f, 0.0012f, 0.0032f), darkMat);
                sp.transform.localRotation = Quaternion.Euler(0f, k * 60f, 0f);
            }
            return pivot;
        }

        public static GameObject CreateFlashbackDeskSurface(Transform parent, Material woodMat)
        {
            return MakeBox("FlashbackDeskSurface", parent, new Vector3(0f, -0.025f, 0f), new Vector3(1.15f, 0.05f, 0.72f), woodMat);
        }

        static GameObject Model(string name, Transform parent, Mesh mesh, Material mat)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = mat; return g;
        }

        /// <summary>Blender wristwatch (blender/Watch.blend). Modelled around the forearm axis with the dial on the back of the wrist.</summary>
        public static GameObject AttachWristwatch(Transform bone, Vector3 localPos, Mesh mesh, Material mat, float size = 1)
        {
            var g = Model("Wristwatch_2006", bone, mesh, mat); g.transform.localPosition = localPos; g.transform.localRotation = Quaternion.Euler(0, 180, 0); g.transform.localScale = Vector3.one * size; return g;
        }

        /// <summary>Blender handcuffs (blender/Cuffs.blend): one bracelet per wrist, the chain stays live between them.</summary>
        public static GameObject CreateHandcuffs(Transform wristL, Transform wristR, Mesh bracelet, Mesh link, Material mat)
        {
            var root = new GameObject("Handcuffs"); root.transform.SetParent(wristL, false); var bridge = root.AddComponent<HandcuffBridge>();
            // Cheek plates face the other hand, so the chain leaves from the lock boxes.
            var l = Model("CuffL", root.transform, bracelet, mat); l.transform.localRotation = Quaternion.Euler(0, 62, 0); l.transform.localScale = Vector3.one * 1.10f;
            bridge.CuffR = Model("CuffR", wristR, bracelet, mat); bridge.CuffR.transform.localRotation = Quaternion.Euler(0, 118, 0); bridge.CuffR.transform.localScale = Vector3.one * 1.10f;
            var chain = new GameObject("Chain").transform; chain.SetParent(root.transform, false); bridge.Link = chain; bridge.Links = new Transform[9];
            for (int i = 0; i < 9; i++) bridge.Links[i] = Model("Link", chain, link, mat).transform;
            bridge.WristL = wristL; bridge.WristR = wristR; return root;
        }

        public static void MakeStand(Transform parent, Material wood, Material trim)
        {
            MakeBox("Crate", parent, new Vector3(0f, -0.44f, 0f), new Vector3(0.48f, 0.88f, 0.36f), wood);
            foreach (float y in new[] { -0.045f, -0.795f })
                MakeBox("Band", parent, new Vector3(0f, y, 0f), new Vector3(0.49f, 0.032f, 0.37f), trim);
        }

        /// <summary>
        /// Solid wooden deck crate for Finale payroll case slam so the steel case rests flush on a real surface.
        /// Pivot is at ground y = 0; top surface sits cleanly at y = height (0.74 m).
        /// </summary>
        public static GameObject CreateDeckCrate(Transform parent, string name, float height, Material wood, Material trim)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MakeBox("CrateBody", go.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.62f, height, 0.44f), wood);
            MakeBox("TopTrim", go.transform, new Vector3(0f, height - 0.035f, 0f), new Vector3(0.635f, 0.035f, 0.455f), trim);
            MakeBox("BaseTrim", go.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.635f, 0.035f, 0.455f), trim);
            return go;
        }

        public static GameObject CreatePayrollCase(Transform parent, Material yellowCaseMat, Material metalMat)
        {
            var go = new GameObject("PayrollCase_Steel");
            go.transform.SetParent(parent, false);
            MakeBox("CaseBody", go.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.46f, 0.34f, 0.13f), yellowCaseMat);
            MakeBox("HandleTop", go.transform, new Vector3(0f, 0.365f, 0f), new Vector3(0.14f, 0.022f, 0.026f), metalMat);
            MakeBox("HandlePostL", go.transform, new Vector3(-0.062f, 0.348f, 0f), new Vector3(0.016f, 0.026f, 0.022f), metalMat);
            MakeBox("HandlePostR", go.transform, new Vector3(0.062f, 0.348f, 0f), new Vector3(0.016f, 0.026f, 0.022f), metalMat);
            MakeBox("LatchL", go.transform, new Vector3(-0.14f, 0.345f, 0.064f), new Vector3(0.04f, 0.028f, 0.014f), metalMat);
            MakeBox("LatchR", go.transform, new Vector3(0.14f, 0.345f, 0.064f), new Vector3(0.04f, 0.028f, 0.014f), metalMat);
            return go;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeCapsule(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
