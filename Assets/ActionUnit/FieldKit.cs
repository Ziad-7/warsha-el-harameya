using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly Transform[] props = new Transform[4];
        readonly string[] signals = { "ToolTorch", "ToolRadio", "ToolBandage", "ToolCrowbar" };
        readonly string[] purposes = { "Toggle", "Toss", "Heal", "Pry" };
        Transform switchCap, radioDial, wrap, binoProp;
        float draw, actionLeft, actionDuration, feedbackUntil, firstHint;
        string feedback;
        int pending = -1;
        bool equipped;

        // Binoculars (K toggle, Mouse1/F switches 2.8x / 4.8x zoom, stable FOV restoration, zero target tracking)
        bool binocularsOpen, binoHighZoom;
        float binoBlend;
        GUIStyle label, helpLabel, binoLabel;
        Texture2D binoMaskTex;

        public bool BinocularsOpen => binocularsOpen;

        void BuildKit()
        {
            for (int i = 0; i < 4; i++)
            {
                props[i] = Node(tools[i], hands);
                props[i].gameObject.SetActive(false);
            }
            Color steel = new(.42f, .46f, .48f), darkSteel = new(.16f, .18f, .20f), coal = new(.06f, .06f, .06f),
                  ochre = new(.76f, .44f, .12f), linen = new(.88f, .82f, .68f), oxide = new(.54f, .11f, .06f),
                  olive = new(.18f, .24f, .15f), strap = new(.26f, .21f, .15f), glass = new(.84f, .90f, .86f);

            Transform Box(int k, string name, float x, float y, float z, float w, float h, float l, Color c, float met = .12f, float sm = .32f) =>
                Piece(props[k], name, new Vector3(x, y, z) * .001f, new Vector3(w, h, l) * .001f, c, met, sm);
            Transform Cyl(int k, string name, float x, float y, float z, float rx, float ry, float rz, Color c, Quaternion q, float met = .25f, float sm = .40f) =>
                PieceCyl(props[k], name, new Vector3(x, y, z) * .001f, new Vector3(rx, ry, rz) * .001f, c, q, met, sm);

            // 0: 2006 Cylindrical Heavy Torch (real cylinder barrel + knurled rubber grip + flared head + glass lens + sliding switch!)
            Quaternion alongZ = Quaternion.Euler(90, 0, 0);
            Cyl(0, "Barrel", 0, 0, -10, 44, 102, 44, olive, alongZ, .42f, .45f);
            for (int i = 0; i < 4; i++)
                Cyl(0, "GripRing" + i, 0, 0, -76 + i * 20, 49, 7, 49, coal, alongZ, .04f, .15f);
            Cyl(0, "TailCap", 0, 0, -110, 46, 12, 46, darkSteel, alongZ, .55f, .50f);
            Cyl(0, "HeadCone", 0, 0, 96, 66, 28, 66, steel, alongZ, .60f, .52f);
            Cyl(0, "Lens", 0, 0, 123, 56, 3, 56, glass, alongZ, .10f, .88f);
            Box(0, "SwitchTrack", 0, 24, 34, 16, 6, 34, darkSteel, .4f, .4f);
            switchCap = Box(0, "Switch", 0, 29, 28, 14, 10, 16, oxide, .15f, .35f);

            // 1: 2006 Pocket AM/FM Radio (ochre worn casing + open 4-bar bezel + speaker grille + glowing dial + thumb wheel + cloth strap + aerial!)
            Box(1, "Receiver", 0, 0, 0, 140, 102, 42, ochre, .10f, .25f);
            Box(1, "BezelTop", 0, 50, -21, 144, 6, 5, darkSteel, .45f, .38f);
            Box(1, "BezelBot", 0, -50, -21, 144, 6, 5, darkSteel, .45f, .38f);
            Box(1, "BezelL", -70, 0, -21, 6, 104, 5, darkSteel, .45f, .38f);
            Box(1, "BezelR", 70, 0, -21, 6, 104, 5, darkSteel, .45f, .38f);
            Box(1, "Speaker", -22, -10, -23, 78, 62, 4, coal, .05f, .15f);
            for (int i = 0; i < 7; i++) Box(1, "Grille" + i, -22, -34 + i * 8, -26, 80, 2, 3, steel, .55f, .45f);
            Box(1, "AMScale", 0, 34, -23, 124, 16, 4, linen, .02f, .20f);
            Box(1, "Needle", -12, 34, -26, 3, 14, 2, oxide, .1f, .4f);
            // Woven cloth strap loop on side
            Box(1, "StrapTop", 72, 22, 0, 8, 56, 14, strap, .0f, .12f);
            Box(1, "StrapBottom", 72, -26, 0, 8, 42, 14, strap, .0f, .12f);
            radioDial = Cyl(1, "ThumbDial", 44, -10, -26, 28, 6, 28, coal, alongZ, .15f, .35f);
            Cyl(1, "AerialBase", -54, 56, 4, 9, 8, 9, steel, Quaternion.identity, .75f, .65f);
            Cyl(1, "Aerial", -54, 122, 4, 4, 64, 4, steel, Quaternion.identity, .80f, .72f);

            // 2: Compressed Cylindrical Bandage Roll + Red Cross + Unrolling Tail
            Cyl(2, "GauzeRoll", 0, 0, 0, 68, 44, 68, linen, Quaternion.Euler(0, 0, 90), .02f, .12f);
            Cyl(2, "GauzeCore", 0, 0, 0, 22, 46, 22, new(.65f, .60f, .52f), Quaternion.Euler(0, 0, 90), .02f, .10f);
            wrap = Box(2, "WrapTail", 0, -28, -26, 78, 8, 56, Color.white, .0f, .10f);
            Box(2, "CrossH", 0, 12, -35, 32, 9, 3, oxide, .0f, .15f);
            Box(2, "CrossV", 0, 12, -36, 9, 32, 3, oxide, .0f, .15f);

            // 3: Forged Gooseneck Steel Crowbar with Worn Chipped Paint & Taped Grip
            Box(3, "ForgedShaft", 0, 68, 0, 21, 345, 21, oxide, .55f, .40f);
            for (int i = 0; i < 4; i++) Box(3, "WearEdge" + i, -11, 78 + i * 44, -10, 4, 16, 4, steel, .75f, .55f);
            var neck = Box(3, "Gooseneck", 0, 248, 22, 22, 24, 68, steel, .72f, .52f);
            neck.localRotation = Quaternion.Euler(34, 0, 0);
            for (int s = -1; s <= 1; s += 2)
                Box(3, "Claw" + s, s * 8, 228, 66, 9, 8, 42, steel, .78f, .58f).localRotation = Quaternion.Euler(26, 0, 0);
            Cyl(3, "TapeGrip", 0, -34, 0, 28, 66, 28, coal, Quaternion.identity, .04f, .18f);

            // 4: 2006 Twin-Barrel Field Binoculars (K toggle)
            binoProp = Node("Binoculars", hands);
            binoProp.gameObject.SetActive(false);
            PieceCyl(binoProp, "TubeL", new(-.042f, 0, .02f), new(.046f, .078f, .046f), coal, alongZ, .15f, .35f);
            PieceCyl(binoProp, "TubeR", new(.042f, 0, .02f), new(.046f, .078f, .046f), coal, alongZ, .15f, .35f);
            PieceCyl(binoProp, "ObjL", new(-.044f, 0, .085f), new(.054f, .022f, .054f), darkSteel, alongZ, .45f, .45f);
            PieceCyl(binoProp, "ObjR", new(.044f, 0, .085f), new(.054f, .022f, .054f), darkSteel, alongZ, .45f, .45f);
            Piece(binoProp, "Bridge", new(0, 0, .02f), new(.052f, .018f, .045f), darkSteel, .50f, .45f);
            PieceCyl(binoProp, "FocusWheel", new(0, .014f, .01f), new(.024f, .016f, .024f), steel, alongZ, .60f, .50f);

            BuildBinocularsMask();
            torch.shadows = LightShadows.Soft;
        }

        void BuildBinocularsMask()
        {
            if (binoMaskTex) return;
            const int mw = 256, mh = 144;
            binoMaskTex = new Texture2D(mw, mh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[mw * mh];
            float aspect = (float)mw / mh;
            for (int y = 0; y < mh; y++)
            {
                float ny = (y / (float)(mh - 1)) * 2f - 1f;
                for (int x = 0; x < mw; x++)
                {
                    float nx = ((x / (float)(mw - 1)) * 2f - 1f) * aspect;
                    // Twin overlapping circular lenses!
                    float dL = Mathf.Sqrt((nx + .56f) * (nx + .56f) + ny * ny);
                    float dR = Mathf.Sqrt((nx - .56f) * (nx - .56f) + ny * ny);
                    float d = Mathf.Min(dL, dR);
                    float alpha = Mathf.SmoothStep(0.74f, 0.84f, d);
                    px[y * mw + x] = new Color(0.02f, 0.025f, 0.03f, alpha * 0.96f);
                }
            }
            binoMaskTex.SetPixels32(px);
            binoMaskTex.Apply();
            generatedTextures.Add(binoMaskTex);
        }

        void Note(string message) { feedback = message; feedbackUntil = clock + 2.0f; }

        void ExitBinoculars()
        {
            if (!binocularsOpen && binoBlend <= 0) return;
            binocularsOpen = false;
            binoHighZoom = false;
            binoBlend = 0;
            if (binoProp) binoProp.gameObject.SetActive(false);
        }

        void Stow()
        {
            ExitBinoculars();
            if (!equipped) return;
            equipped = false;
            if (props[tool]) props[tool].gameObject.SetActive(false);
            if (torch) torch.enabled = false;
            draw = actionLeft = 0; pending = -1;
            feedbackUntil = 0; swap = .23f;
            if (player) FilmLink.Send("ToolStowed", player.position);
        }

        void KitInput()
        {
            if (handsetActive) return;

            // Held Tab crew command bar owns Alpha1..4 while active!
            bool tabHeld = CrewCommandInput();

            // K toggles Binoculars on foot (safe alongside M map, P handset, L map focus, Q tools)
            if (Press(KeyCode.K))
            {
                if (binocularsOpen)
                {
                    ExitBinoculars();
                    Sound(Cue.Gear, player.position, .16f);
                }
                else
                {
                    if (equipped) Stow();
                    binocularsOpen = true;
                    binoHighZoom = false;
                    loading = aim = 0;
                    Sound(Cue.Gear, player.position, .18f);
                }
                return;
            }

            if (binocularsOpen)
            {
                if (Press(KeyCode.Mouse1) || Press(KeyCode.F))
                {
                    binoHighZoom = !binoHighZoom;
                    Sound(Cue.Bolt, player.position, .12f);
                }
                if (Press(KeyCode.G) || Press(KeyCode.Q))
                {
                    ExitBinoculars();
                    Sound(Cue.Gear, player.position, .15f);
                }
                return;
            }

            if (Press(KeyCode.X)) carrying = false;
            if (!tabHeld)
            {
                for (int i = 0; i < 3; i++) if (Press(KeyCode.Alpha1 + i))
                {
                    if (!owned[i] || carrying && i != 0) { Note(!owned[i] ? "Find this weapon first" : "X  Stow payroll first"); return; }
                    Stow(); SelectGun(i); return;
                }
            }
            if (Press(KeyCode.G)) { Stow(); return; }
            if (Press(KeyCode.Q) || !equipped && Press(KeyCode.F))
            {
                if (equipped) { props[tool].gameObject.SetActive(false); tool = (tool + 1) % 4; }
                else tool = 0;
                torch.enabled = false;
                loading = aim = actionLeft = feedbackUntil = 0; pending = -1;
                draw = .24f; equipped = true;
                props[tool].gameObject.SetActive(true);
                Sound(Cue.Gear, player.position, .15f);
                FilmLink.Send(signals[tool], player.position);
                return;
            }
            if (!equipped) return;
            draw = Mathf.Max(0, draw - dt);
            if (actionLeft > 0)
            {
                actionLeft = Mathf.Max(0, actionLeft - dt);
                if (pending >= 0 && actionLeft <= actionDuration * .27f) { UseTool(); pending = -1; }
                return;
            }
            if (!Press(KeyCode.F)) return;
            if (draw > 0) { Note("Drawing tool"); return; }
            if (tool == 2 && (vitality >= 100 || meds == 0)) { Note(meds == 0 ? "No dressings left" : "Already healthy"); return; }
            if (tool == 1 && radios == 0) { Note("No radios left"); return; }
            if (tool == 3 && !Gate(out _)) { Note("Face a locked service gate"); return; }
            feedback = ""; feedbackUntil = 0;
            actionLeft = actionDuration = tool == 2 ? 1.22f : tool == 3 ? .65f : tool == 1 ? .48f : .24f;
            pending = tool;
        }

        bool Gate(out RaycastHit hit)
        {
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 2.8f, Mask, Solid))
            {
                if (hit.collider.name.StartsWith("Pry_") || hit.collider.name.StartsWith("Crowbar_"))
                    return true;
                if (market.gateLeaf && !marketGateOpened && hit.collider.transform.IsChildOf(market.gateLeaf))
                    return true;
            }
            hit = default;
            return false;
        }

        void UseTool()
        {
            var view = cam.transform;
            var at = view.position;
            switch (tool)
            {
                case 0:
                    if (!torch.enabled && Physics.SphereCast(at, .045f, view.forward, out _, .35f, Mask, Solid)) { Note("Lens obstructed"); return; }
                    torch.enabled = !torch.enabled;
                    switchCap.localPosition = new(0, .029f, torch.enabled ? .042f : .028f);
                    Sound(Cue.Bolt, at, .14f); break;
                case 1:
                    float dist = Physics.SphereCast(at, .09f, view.forward, out var wall, 13, Mask, Solid) ? wall.distance - .13f : 13;
                    if (dist < 1 || !Physics.Raycast(at + view.forward * dist, down, out var floor, 6, Mask, Solid))
                    {
                        Note("Aim at open ground"); return;
                    }
                    at = floor.point + up * .12f; radios--;
                    var dropped = Instantiate(props[1], at, Quaternion.Euler(90, view.eulerAngles.y, 0), transform);
                    dropped.position -= up * .085f;
                    Destroy(dropped.gameObject, 8);
                    Sound(Cue.Radio, at, .85f, "Radio broadcast");
                    FilmLink.Send("Noise", at);
                    NotifyRadioDiversion(at);
                    break;
                case 2:
                    if (meds <= 0 || vitality >= 100) return;
                    meds--; vitality = Mathf.Min(100, vitality + 46);
                    Sound(Cue.Wiper, at, .34f); Note("Dressing applied"); break;
                case 3:
                    if (!Gate(out var hit)) { Note("Lost contact with gate"); return; }
                    at = hit.point;
                    if (market.gateLeaf && !marketGateOpened && (hit.collider.transform.IsChildOf(market.gateLeaf) || hit.collider.name == "Pry_MarketAlleyDoor"))
                    {
                        OpenMarketServiceGate(noisy: true, at: at);
                    }
                    else
                    {
                        var gate = hit.collider.transform;
                        var box = hit.collider as BoxCollider;
                        Vector3 hinge = box ? gate.TransformPoint(box.center - (box.size.x >= box.size.z ? right * box.size.x : forward * box.size.z) * .5f) : gate.position;
                        gate.RotateAround(hinge, up, 90);
                        hit.collider.enabled = false;
                        Sound(Cue.Steel, at, .65f, "Gate pried open");
                        FilmLink.Send("Noise", at);
                        Disturb(at, 26f, false, false);
                    }
                    break;
            }
            FilmLink.Send("ToolUse", at);
        }

        void PoseKit()
        {
            if (binoProp) binoProp.gameObject.SetActive(false);
            var prop = props[tool];
            float stroke = actionLeft > 0 ? Mathf.Sin(Mathf.PI * actionLeft / actionDuration) : 0;
            float close = Physics.SphereCast(cam.transform.position, .095f, cam.transform.forward, out var h, .67f, Mask, Solid) ? Mathf.Clamp01((.67f - h.distance) * 2.5f) : 0;
            float swing = tool == 3 ? stroke * 58 : stroke * 12;
            var point = new Vector3(.155f, -.135f, .39f);
            point += down * (draw + .075f * close) + back * (close * .18f) + up * stroke * .045f;
            prop.localPosition = point;
            prop.localRotation = Quaternion.Euler(swing + close * 32 + draw * 115, tool == 1 ? 18 : -9, tool == 3 ? -12 : -5);
            if (tool == 1 && radioDial) radioDial.localRotation = Quaternion.Euler(90, 0, clock * 30f + stroke * 140f);
            wristR.position = prop.TransformPoint(tool == 1 ? .060f : .010f, -.032f, -.026f);
            wristL.position = carrying ? caseModel.position : prop.TransformPoint(-.078f, -.032f + stroke * .055f, tool == 0 ? .058f : 0);
            wristR.rotation = wristL.rotation = prop.rotation;
            wrap.localScale = new(.078f + .035f * stroke, .008f, .056f + .032f * stroke);
            torch.transform.localPosition = prop.localPosition + forward * .14f;
            torch.transform.localRotation = Quaternion.Euler(0, -3, 0);
        }

        void PoseBinoculars()
        {
            binoBlend = Mathf.MoveTowards(binoBlend, binocularsOpen ? 1f : 0f, dt * 6.5f);
            if (!binoProp) return;
            bool showModel = binoBlend > .02f && binoBlend < .85f;
            binoProp.gameObject.SetActive(showModel);
            if (showModel)
            {
                binoProp.localPosition = Lerp(new(0, -.26f, .32f), new(0, -.02f, .14f), binoBlend);
                binoProp.localRotation = Quaternion.identity;
                wristL.position = binoProp.TransformPoint(-.062f, -.018f, -.01f);
                wristR.position = binoProp.TransformPoint(.062f, -.018f, -.01f);
            }
        }

        void DrawBinocularsOverlay(float w, float h)
        {
            if (!binocularsOpen || binoBlend < .75f || !binoMaskTex) return;
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, w, h), binoMaskTex);

            // Clean optical stadia marks (NO magic target tracking!)
            GUI.color = new Color(.85f, .90f, .80f, .55f);
            Ink(w * .5f - 28, h * .5f, 18, 1.5f);
            Ink(w * .5f + 10, h * .5f, 18, 1.5f);
            Ink(w * .5f, h * .5f - 22, 1.5f, 14);
            Ink(w * .5f, h * .5f + 8, 1.5f, 14);

            // Passive optical distance estimate to solid surface under center crosshair
            string rangeStr = "--- m";
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 220f, Mask, Solid))
                rangeStr = $"{hit.distance:F0} m";

            binoLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(.92f, .86f, .68f, .92f);
            string zoomTxt = binoHighZoom ? "4.8x" : "2.8x";
            GUI.Label(new Rect(w * .5f - 170, h * .82f, 340, 24), $"OPTIC  {zoomTxt}   |   {rangeStr}   |   RMB Zoom   K Stow", binoLabel);
            GUI.color = old;
        }

        static void Ink(float x, float y, float w, float h) => GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);

        void KitHud(float w, float h)
        {
            if (handsetActive || binocularsOpen) return;
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            helpLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft };
            var old = GUI.color;
            // Clean 720p/1080p layout with guaranteed single-line fit (zero bottom clipping!)
            float boxW = 324, boxH = 68;
            float x = w - boxW - 20, y = h - Mathf.Clamp(h * .11f - 2, 74, 100);
            GUI.color = new Color(.035f, .05f, .05f, .86f); Ink(x, y, boxW, boxH);
            GUI.color = new Color(1, .78f, .4f); Ink(x, y, 3, boxH);
            if (equipped)
            {
                float a = x + 14, b = y + 8;
                switch (tool)
                {
                    case 0: Ink(a, b + 6, 20, 10); Ink(a + 20, b + 1, 9, 20); break;
                    case 1: Ink(a, b + 1, 28, 20); Ink(a + 4, b - 8, 2, 9); GUI.color = Color.black; Ink(a + 4, b + 5, 13, 12); Ink(a + 19, b + 4, 5, 5); break;
                    case 2: Ink(a + 10, b, 9, 26); Ink(a + 1, b + 9, 27, 9); break;
                    case 3: Ink(a + 8, b - 3, 5, 31); Ink(a + 8, b - 4, 15, 5); Ink(a + 20, b - 3, 4, 9); break;
                }
            }
            GUI.color = old;
            string quantity = tool == 1 ? radios + " left" : tool == 2 ? meds + " left" : tool == 0 ? (torch.enabled ? "ON" : "OFF") : "Steel";
            string status = loading > 0 ? "Loading" : blocked > .64f ? "Blocked" : guns[gun];
            string keyBadge = hasWorkshopKey ? "  [KEY]" : "";
            GUI.Label(new Rect(x + (equipped ? 52 : 14), y + 5, boxW - 60, 26),
                equipped ? $"{tools[tool]}  /  {quantity}{keyBadge}" : $"{status}   {rounds[gun]} / {reserve[gun]}{keyBadge}", label);
            string help = equipped ? $"F {purposes[tool]}   Q Next   G Gun   K Optic" : clock < firstHint ? "Q Tools   K Optic   TAB Crew" : "Q Tools   K Optic   TAB Crew";
            if (clock < feedbackUntil) help = feedback;
            GUI.Label(new Rect(x + 14, y + 34, boxW - 22, 24), help, helpLabel);
            if (actionLeft > 0) Ink(x, y + boxH - 3, boxW * (1 - actionLeft / actionDuration), 3);
        }
    }
}
