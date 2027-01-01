using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Builds Cast-owned 2006 narrative props:
    /// - Cassette Deck + rotating spoked cassette hubs (Tape 0-6s & FlashbackTape 6-15s)
    /// - Freight Office Desk + Anonymous Captor Hand reaching to press STOP (6-15s)
    /// - Handcuffs on Hesham's wrists (detachable on Rescue)
    /// - Seif's 2006 brushed-steel wristwatch (16-18.5s)
    /// - Steel Payroll Case (Finale 5-10s when CaseTaken == true)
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
                    StopButton.localPosition = StopButtonRestPos + new Vector3(0f, -0.006f * Mathf.Clamp01(stopPress01), 0f);
                }
            }
        }

        public class CaptorHandRig
        {
            public Transform Root;
            public Transform Forearm;
            public Transform Hand;
            public Transform IndexFinger;
        }

        public static CassetteDeckRig CreateCassetteDeck(Transform parent, string name, Material darkMat, Material metalMat, Material cassetteMat)
        {
            var rig = new CassetteDeckRig();
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            rig.Root = root.transform;

            // 2006 portable/desktop cassette recorder chassis (24cm x 4.2cm x 14cm)
            MakeBox("Chassis", root.transform, new Vector3(0f, 0.021f, 0f), new Vector3(0.24f, 0.042f, 0.145f), darkMat);
            MakeBox("SpeakerGrille", root.transform, new Vector3(0.068f, 0.043f, 0.005f), new Vector3(0.075f, 0.003f, 0.095f), metalMat);

            // Cassette shell sitting in well (10cm x 1.2cm x 6.4cm)
            var cas = MakeBox("CassetteBody", root.transform, new Vector3(-0.036f, 0.044f, 0.008f), new Vector3(0.102f, 0.011f, 0.064f), cassetteMat);
            // Spoked rotating cassette hubs (clearly visible in macro 0-6s shot!)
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

            // 3 visible spokes so rotation reads immediately in macro camera!
            for (int k = 0; k < 3; k++)
            {
                var sp = MakeBox("Spoke_" + k, pivot, new Vector3(0f, 0.0021f, 0f), new Vector3(0.017f, 0.0012f, 0.0032f), darkMat);
                sp.transform.localRotation = Quaternion.Euler(0f, k * 60f, 0f);
            }
            return pivot;
        }

        public static CaptorHandRig CreateCaptorHand(Transform parent, Material sleeveMat, Material skinMat)
        {
            var rig = new CaptorHandRig();
            var root = new GameObject("CaptorHandRig");
            root.transform.SetParent(parent, false);
            rig.Root = root.transform;

            rig.Forearm = new GameObject("CaptorForearm").transform;
            rig.Forearm.SetParent(root.transform, false);
            MakeBox("DarkSleeve", rig.Forearm, new Vector3(0f, 0f, -0.17f), new Vector3(0.095f, 0.088f, 0.34f), sleeveMat);

            rig.Hand = new GameObject("CaptorHand").transform;
            rig.Hand.SetParent(rig.Forearm, false);
            rig.Hand.localPosition = new Vector3(0f, -0.005f, 0.025f);
            MakeBox("Palm", rig.Hand, new Vector3(0f, 0f, 0.042f), new Vector3(0.078f, 0.028f, 0.082f), skinMat);

            // Curled middle/ring/pinky + extended index finger poised to press STOP button!
            MakeBox("Thumb", rig.Hand, new Vector3(-0.044f, -0.010f, 0.048f), new Vector3(0.020f, 0.018f, 0.052f), skinMat);
            MakeBox("CurledFingers", rig.Hand, new Vector3(0.016f, -0.018f, 0.086f), new Vector3(0.054f, 0.024f, 0.048f), skinMat);

            rig.IndexFinger = new GameObject("IndexFinger").transform;
            rig.IndexFinger.SetParent(rig.Hand, false);
            rig.IndexFinger.localPosition = new Vector3(-0.024f, -0.004f, 0.082f);
            MakeBox("IndexMesh", rig.IndexFinger, new Vector3(0f, -0.006f, 0.036f), new Vector3(0.017f, 0.016f, 0.074f), skinMat);

            return rig;
        }

        public static GameObject CreateFlashbackDeskSurface(Transform parent, Material woodMat)
        {
            return MakeBox("FlashbackDeskSurface", parent, new Vector3(0f, -0.025f, 0f), new Vector3(1.15f, 0.05f, 0.72f), woodMat);
        }

        public static void AttachWristwatch(Transform forearmBone, Vector3 localPos, Material metalMat, Material strapMat)
        {
            if (!forearmBone) return;
            var watch = new GameObject("Wristwatch_2006");
            watch.transform.SetParent(forearmBone, false);
            watch.transform.localPosition = localPos;
            watch.transform.localRotation = Quaternion.identity;

            // Band around wrist (sleek 2006 brushed-steel wristwatch)
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.name = "Strap";
            band.transform.SetParent(watch.transform, false);
            band.transform.localScale = new Vector3(0.064f, 0.008f, 0.056f);
            band.GetComponent<MeshRenderer>().sharedMaterial = strapMat;

            MakeBox("Bezel", watch.transform, new Vector3(0f, 0f, -0.029f), new Vector3(0.028f, 0.026f, 0.008f), metalMat);
            MakeBox("Dial", watch.transform, new Vector3(0f, 0f, -0.033f), new Vector3(0.022f, 0.020f, 0.003f), strapMat);
        }

        public static GameObject CreateHandcuffs(Transform wristL, Transform wristR, Material metalMat)
        {
            var root = new GameObject("Handcuffs");
            root.transform.SetParent(wristL, false);
            root.transform.localPosition = Vector3.zero;

            var cuffL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cuffL.GetComponent<Collider>());
            cuffL.name = "CuffL";
            cuffL.transform.SetParent(root.transform, false);
            cuffL.transform.localScale = new Vector3(0.064f, 0.008f, 0.056f);
            cuffL.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            var cuffR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cuffR.GetComponent<Collider>());
            cuffR.name = "CuffR";
            cuffR.transform.SetParent(wristR, false);
            cuffR.transform.localPosition = Vector3.zero;
            cuffR.transform.localScale = new Vector3(0.064f, 0.008f, 0.056f);
            cuffR.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            // Linking chain bar updated dynamically between CuffL & CuffR via small component
            var link = MakeBox("ChainLink", root.transform, new Vector3(0.06f, 0f, 0f), new Vector3(0.11f, 0.012f, 0.016f), metalMat);
            var bridge = root.AddComponent<HandcuffBridge>();
            bridge.WristL = wristL;
            bridge.WristR = wristR;
            bridge.CuffR = cuffR;
            bridge.Link = link.transform;

            return root;
        }

        public static void MakeStand(Transform parent,Material wood,Material trim)
        {
            MakeBox("Crate",parent,new Vector3(0,-.44f,0),new Vector3(.48f,.88f,.36f),wood);
            foreach(float y in new[]{-.045f,-.795f})
                MakeBox("Band",parent,new Vector3(0,y,0),new Vector3(.49f,.032f,.37f),trim);
        }

        public static GameObject CreatePayrollCase(Transform parent, Material yellowCaseMat, Material metalMat)
        {
            var go = new GameObject("PayrollCase_Steel");
            go.transform.SetParent(parent, false);
            MakeBox("CaseBody", go.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.46f, 0.34f, 0.13f), yellowCaseMat);
            MakeBox("HandleTop", go.transform, new Vector3(0f, 0.365f, 0f), new Vector3(0.14f, 0.022f, 0.026f), metalMat);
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
    }

}
