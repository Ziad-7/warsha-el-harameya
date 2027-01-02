using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly Transform[] props = new Transform[8];
        readonly string[] signals = { "ToolTorch", "ToolRadio", "ToolBandage", "ToolCrowbar", "ToolCutters", "ToolSmoke", "ToolCamera", "ToolRecorder" };
        readonly string[] purposes = { "Toggle", "Toss", "Heal", "Pry", "Cut", "Throw", "Snap", "Place" };
        Transform switchCap, radioDial, wrap, binoProp, cutterJawL, cutterJawR;
        float draw, actionLeft, actionDuration, feedbackUntil, firstHint;
        string feedback;
        int pending = -1, smokes = 2, filmFrames = 6, recorders = 2;
        bool equipped, hasEvidence;

        // Bounded pooled smoke clouds (blocks officer LOS + cough/disengage!) & cassette lures
        readonly Transform[] smokeClouds = new Transform[4];
        readonly float[] smokeUntil = new float[4];
        int nextSmoke;
        Transform activeRecorder;
        float recorderUntil, recorderPulse;

        public bool HasEvidence => hasEvidence;
        public int SmokeRemaining => smokes;
        public int FilmRemaining => filmFrames;
        public int ActiveSmokeCount { get { int n = 0; for (int i = 0; i < smokeUntil.Length; i++) if (clock < smokeUntil[i]) n++; return n; } }

        // Binoculars (K toggle, Mouse1/F switches 2.8x / 4.8x zoom, stable FOV restoration, zero target tracking)
        bool binocularsOpen, binoHighZoom;
        float binoBlend;
        GUIStyle label, helpLabel, binoLabel;
        Texture2D binoMaskTex;

        public bool BinocularsOpen => binocularsOpen;

        void BuildKit()
        {
            for (int i = 0; i < props.Length; i++)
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

            // 4: Forged Steel Bolt Cutters (twin yellow-dipped handles + articulating jaws!)
            Box(4, "HandleL", -34, -46, -24, 18, 175, 18, ochre, .1f, .25f).localEulerAngles = new(0, 0, -10);
            Box(4, "HandleR", 34, -46, -24, 18, 175, 18, ochre, .1f, .25f).localEulerAngles = new(0, 0, 10);
            Box(4, "PivotPin", 0, 56, 0, 52, 22, 22, darkSteel, .6f, .45f);
            cutterJawL = Box(4, "JawL", -14, 110, 6, 18, 86, 16, steel, .75f, .52f);
            cutterJawR = Box(4, "JawR", 14, 110, 6, 18, 86, 16, steel, .75f, .52f);

            // 5: Cylindrical Smoke Canister (olive ribbed body + brass spoon + safety pin ring)
            Cyl(5, "CanBody", 0, 0, 0, 54, 72, 54, olive, Quaternion.identity, .35f, .35f);
            Cyl(5, "CanBand", 0, 20, 0, 56, 16, 56, ochre, Quaternion.identity, .2f, .3f);
            Box(5, "Spoon", 30, 10, 0, 10, 96, 16, steel, .6f, .48f);
            Cyl(5, "CapTop", 0, 74, 0, 34, 12, 34, darkSteel, Quaternion.identity, .55f, .42f);

            // 6: 2006 35mm Compact Film Camera (brushed metal top plate, cylindrical lens, viewfinder, shutter button)
            Box(6, "CamBody", 0, 0, 0, 124, 76, 44, coal, .15f, .25f);
            Box(6, "TopPlate", 0, 34, 0, 126, 14, 46, steel, .68f, .52f);
            Cyl(6, "CamLens", 0, -4, 34, 46, 22, 46, darkSteel, alongZ, .45f, .48f);
            Cyl(6, "CamGlass", 0, -4, 54, 36, 4, 36, glass, alongZ, .1f, .92f);
            Box(6, "FlashWin", -38, 22, 24, 24, 14, 4, linen, .05f, .75f);
            Cyl(6, "ShutterBtn", 42, 44, 0, 14, 8, 14, steel, Quaternion.identity, .75f, .60f);

            // 7: 2006 Pocket Micro-Cassette Recorder (metallic silver casing, clear tape window, red rec button)
            Box(7, "RecBody", 0, 0, 0, 78, 124, 28, steel, .48f, .42f);
            Box(7, "TapeWin", 0, 14, -15, 56, 44, 4, coal, .1f, .65f);
            Cyl(7, "ReelL", -14, 14, -17, 14, 4, 14, linen, alongZ, .05f, .25f);
            Cyl(7, "ReelR", 14, 14, -17, 14, 4, 14, linen, alongZ, .05f, .25f);
            Box(7, "RecBtn", 38, 28, 0, 8, 18, 12, oxide, .15f, .35f);
            for (int i = 0; i < 4; i++) Box(7, "RecGrill" + i, 0, -24 - i * 8, -15, 54, 3, 2, darkSteel, .4f, .35f);

            // Bounded pool of 4 soft semi-transparent billowing smoke clouds (blocks officer LOS!)
            var smokeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            smokeMat.SetFloat("_Surface", 1f); // Transparent
            smokeMat.SetFloat("_Blend", 0f);   // Alpha
            smokeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMat.SetInt("_ZWrite", 0);
            smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMat.renderQueue = 3000;
            smokeMat.color = new Color(.74f, .75f, .71f, .36f);
            smokeMat.SetFloat("_Smoothness", .02f);
            materials.Add(smokeMat);

            Vector3[] puffPos = { new(0, .95f, 0), new(1.1f, 1.25f, .55f), new(-.98f, 1.15f, -.62f), new(.45f, 1.95f, -.52f), new(-.55f, 1.85f, .75f), new(.12f, 2.35f, .10f), new(-1.25f, .85f, .42f), new(.88f, .92f, -.95f) };
            float[] puffRad = { 2.2f, 1.75f, 1.85f, 1.65f, 1.55f, 1.45f, 1.55f, 1.60f };
            for (int i = 0; i < smokeClouds.Length; i++)
            {
                var sc = smokeClouds[i] = Node("SmokeCloud_" + i, transform);
                for (int p = 0; p < puffPos.Length; p++)
                {
                    var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sph.name = "SmokePuff_" + p;
                    sph.transform.SetParent(sc, false);
                    sph.transform.localPosition = puffPos[p];
                    sph.transform.localScale = new Vector3(puffRad[p] * 1.15f, puffRad[p] * .86f, puffRad[p]);
                    var col = sph.GetComponent<Collider>();
                    col.enabled = false;
                    Destroy(col);
                    var r = sph.GetComponent<Renderer>();
                    r.sharedMaterial = smokeMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                sc.gameObject.SetActive(false);
            }

            // 8: 2006 Twin-Barrel Field Binoculars (K toggle)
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

            if (Press(KeyCode.X))
            {
                if (carrying)
                {
                    carrying = false;
                    // Drop readable payroll case at player's feet (can be picked up or passed to teammate!)
                    if (pay && secured)
                    {
                        Vector3 dropAt = player.position + player.forward * .9f;
                        if (Floor(dropAt, out var df)) dropAt = df;
                        pay.position = dropAt + up * .24f;
                        pay.gameObject.SetActive(true);
                        secured = false;
                        Sound(Cue.Wood, dropAt, .32f, "Payroll case set down");
                        Note("Payroll dropped — teammate or you can pick it up");
                    }
                }
            }
            if (Press(KeyCode.I)) InspectContext();
            if (!tabHeld)
            {
                for (int i = 0; i < 3; i++) if (Press(KeyCode.Alpha1 + i))
                {
                    if (!owned[i] || carrying && i != 0) { Note(!owned[i] ? "Find this weapon first" : "X  Set down payroll first"); return; }
                    Stow(); SelectGun(i); return;
                }
                // Direct Phase 4 tool hotkeys Alpha4..Alpha7 (Bolt Cutters, Smoke, Camera, Recorder) + T cycle
                for (int k = 0; k < 4; k++) if (Press(KeyCode.Alpha4 + k))
                {
                    EquipToolIndex(4 + k);
                    return;
                }
                if (Press(KeyCode.T))
                {
                    EquipToolIndex(equipped && tool >= 4 ? 4 + ((tool - 3) % 4) : 4);
                    return;
                }
            }
            if (Press(KeyCode.G)) { Stow(); return; }
            if (Press(KeyCode.Q) || !equipped && Press(KeyCode.F))
            {
                // Preserve exact Q order: Torch(0) -> Radio(1) -> Bandage(2) -> Crowbar(3) for CheckFilm compatibility!
                int nextIdx = equipped && tool < 4 ? (tool + 1) % 4 : 0;
                EquipToolIndex(nextIdx);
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
            if ((tool == 3 || tool == 4) && !Gate(out _)) { Note("Face a locked service gate"); return; }
            if (tool == 5 && smokes == 0) { Note("No smoke canisters left"); return; }
            if (tool == 6 && filmFrames == 0) { Note("Film roll finished"); return; }
            if (tool == 7 && recorders == 0) { Note("No cassette tapes left"); return; }
            feedback = ""; feedbackUntil = 0;
            actionLeft = actionDuration = tool == 2 ? 1.22f : tool == 3 ? .65f : tool == 4 ? .54f : tool == 1 || tool == 5 ? .48f : .26f;
            pending = tool;
        }

        void EquipToolIndex(int idx)
        {
            if (equipped && props[tool]) props[tool].gameObject.SetActive(false);
            tool = Mathf.Clamp(idx, 0, props.Length - 1);
            torch.enabled = false;
            loading = aim = actionLeft = feedbackUntil = 0; pending = -1;
            draw = .24f; equipped = true;
            if (props[tool]) props[tool].gameObject.SetActive(true);
            Sound(Cue.Gear, player.position, .15f);
            FilmLink.Send(signals[tool], player.position);
        }

        void InspectContext()
        {
            Vector3 p = player.position;
            if (market.gateLeaf && !marketGateOpened && Distance(p, market.gateUsePos) < 3.4f)
            {
                Note("Inspect: Padlocked iron gate — Workshop Key (silent), Bolt Cutters (quiet), Crowbar (loud)");
                return;
            }
            if (workshopKeyProp && workshopKeyProp.gameObject.activeSelf && Distance(p, workshopKeyProp.position) < 3.2f)
            {
                Note("Inspect: Brass workshop key on foreman's tag — fits the market service passage");
                return;
            }
            if (pay && pay.gameObject.activeSelf && Distance(p, pay.position) < 3.2f)
            {
                Note("Inspect: Customs payroll strongbox — heavy brass clasps, slows movement");
                return;
            }
            if (hasEvidence)
            {
                Note("Inspect: 35mm film evidence of customs convoy & prison van plate");
                return;
            }
            Note("Inspect: " + (equipped ? tools[tool] : guns[gun]) + (carrying ? " | Carrying Payroll" : ""));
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
                case 4: // Bolt Cutters: quiet mechanical snip on padlock/chain (9m noise vs 26m Crowbar!)
                    if (!Gate(out var cutHit)) { Note("Lost contact with gate"); return; }
                    at = cutHit.point;
                    Sound(Cue.Snip, at, .34f, "Padlock snipped cleanly");
                    if (market.gateLeaf && !marketGateOpened && (cutHit.collider.transform.IsChildOf(market.gateLeaf) || cutHit.collider.name == "Pry_MarketAlleyDoor"))
                    {
                        OpenMarketServiceGate(noisy: false, at: at);
                        Disturb(at, 9f, false, false);
                    }
                    else
                    {
                        var gate = cutHit.collider.transform;
                        gate.Rotate(up, 90);
                        cutHit.collider.enabled = false;
                        Disturb(at, 9f, false, false);
                    }
                    EmitP4Cue(Harameya.P4.Verb.Gate, LocalSlotId, IdPropGate, 1, at);
                    break;
                case 5: // Smoke Canister: bounded LOS-breaking smoke cloud + nonlethal officer disengagement!
                    float sDist = Physics.SphereCast(at, .09f, view.forward, out var sWall, 11f, Mask, Solid) ? sWall.distance - .18f : 11f;
                    Vector3 land = at + view.forward * Mathf.Max(1.2f, sDist);
                    if (Physics.Raycast(land + up, down, out var sFloor, 6f, Mask, Solid)) land = sFloor.point;
                    smokes--;
                    int si = nextSmoke++ % smokeClouds.Length;
                    smokeClouds[si].position = land;
                    smokeClouds[si].gameObject.SetActive(true);
                    smokeUntil[si] = clock + 11f;
                    Sound(Cue.Smoke, land, .58f, "Smoke screen deployed");
                    Note("Smoke blocks police sightlines");
                    // Officers standing directly inside smoke cough and lose sight (nonlethal disengage!)
                    foreach (var o in people)
                    {
                        if (o.hp > 0 && !o.civilian && Distance(o.root.position, land) < 5.2f)
                        {
                            o.lostSightTime = clock - 4f;
                            o.suspicion = Mathf.Min(o.suspicion, .45f);
                        }
                    }
                    break;
                case 6: // 2006 35mm Camera: photographs Prison Van, Witness, or Delivery to log readable Evidence 4003!
                    filmFrames--;
                    Sound(Cue.Shutter, at, .34f, "Camera shutter");
                    if (!reducedFlashes) flashUntil = clock + .04f;
                    bool captured = false;
                    if (van && Distance(player.position, van.position) < 48f && Dot(view.forward, (van.position - view.position).normalized) > .78f)
                        captured = true;
                    else if (marketWitness != null && Distance(player.position, marketWitness.root.position) < 35f && Dot(view.forward, (marketWitness.root.position - view.position).normalized) > .80f)
                        captured = true;
                    else if (deliveryTrolley && Distance(player.position, deliveryTrolley.position) < 38f && Dot(view.forward, (deliveryTrolley.position - view.position).normalized) > .78f)
                        captured = true;
                    if (captured)
                    {
                        hasEvidence = true;
                        Note("Evidence photographed (Convoy / Witness documented)");
                        FilmLink.Send("EvidenceCaptured", view.position);
                        EmitP4Cue(Harameya.P4.Verb.Inspect, LocalSlotId, IdPropEvidence, 1, view.position);
                    }
                    else
                    {
                        Note($"Photo taken ({filmFrames} frames left — frame van or witness)");
                    }
                    break;
                case 7: // Cassette Recorder: placed on ground, plays delayed voice lure for 12s!
                    if (!Physics.Raycast(at + view.forward * 1.4f, down, out var rFloor, 4f, Mask, Solid))
                    {
                        Note("Look at clear ground to place recorder"); return;
                    }
                    recorders--;
                    if (activeRecorder) Destroy(activeRecorder.gameObject);
                    activeRecorder = Instantiate(props[7], rFloor.point + up * .05f, Quaternion.Euler(90, view.eulerAngles.y, 0), transform);
                    activeRecorder.gameObject.SetActive(true);
                    recorderUntil = clock + 12f;
                    recorderPulse = clock + 1.8f;
                    Sound(Cue.Bolt, rFloor.point, .22f, "Cassette recorder armed (12s lure)");
                    Note("Cassette lure playing — draws nearby officers");
                    break;
            }
            FilmLink.Send("ToolUse", at);
        }

        void TickSmokeAndRecorders()
        {
            for (int i = 0; i < smokeClouds.Length; i++)
            {
                if (!smokeClouds[i] || !smokeClouds[i].gameObject.activeSelf) continue;
                float rem = smokeUntil[i] - clock;
                if (rem <= 0) { smokeClouds[i].gameObject.SetActive(false); continue; }
                float grow = Mathf.Clamp01((11f - rem) * 1.2f) * Mathf.Clamp01(rem * .6f);
                smokeClouds[i].localScale = one * Mathf.Lerp(.35f, 1.0f, grow);
                smokeClouds[i].Rotate(up * (dt * 14f));
            }
            if (activeRecorder)
            {
                if (clock > recorderUntil)
                {
                    Destroy(activeRecorder.gameObject);
                    activeRecorder = null;
                }
                else if (clock >= recorderPulse)
                {
                    recorderPulse = clock + 2.8f;
                    Vector3 rp = activeRecorder.position;
                    Sound(Cue.Radio, rp, .55f, "Cassette playback lure");
                    NotifyRadioDiversion(rp);
                }
            }
        }

        bool IsObscuredBySmoke(Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < .01f) return false;
            for (int i = 0; i < smokeClouds.Length; i++)
            {
                if (clock >= smokeUntil[i] || !smokeClouds[i] || !smokeClouds[i].gameObject.activeSelf) continue;
                Vector3 c = smokeClouds[i].position + up * 1.3f;
                float t = Mathf.Clamp01(Dot(c - a, ab) / lenSq);
                Vector3 closest = a + ab * t;
                if ((c - closest).sqrMagnitude < 6.25f) return true; // 2.5m smoke cloud radius blocks sight!
            }
            return false;
        }

        void PoseKit()
        {
            if (binoProp) binoProp.gameObject.SetActive(false);
            var prop = props[tool];
            float stroke = actionLeft > 0 ? Mathf.Sin(Mathf.PI * actionLeft / actionDuration) : 0;
            float close = Physics.SphereCast(cam.transform.position, .095f, cam.transform.forward, out var h, .67f, Mask, Solid) ? Mathf.Clamp01((.67f - h.distance) * 2.5f) : 0;
            float swing = tool == 3 ? stroke * 58 : stroke * 12;
            var point = tool == 4 ? new Vector3(.135f, -.085f, .38f) : new Vector3(.155f, -.135f, .39f);
            point += down * (draw + .075f * close) + back * (close * .18f) + up * stroke * .045f;
            prop.localPosition = point;
            prop.localRotation = tool == 4
                ? Quaternion.Euler(48 + swing + close * 25 + draw * 90, -14, -8)
                : Quaternion.Euler(swing + close * 32 + draw * 115, tool == 1 ? 18 : -9, tool == 3 ? -12 : -5);
            if (tool == 1 && radioDial) radioDial.localRotation = Quaternion.Euler(90, 0, clock * 30f + stroke * 140f);
            if (tool == 4 && cutterJawL && cutterJawR)
            {
                cutterJawL.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-16f, 6f, stroke));
                cutterJawR.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16f, -6f, stroke));
            }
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
            string quantity = tool == 1 ? radios + " left"
                : tool == 2 ? meds + " left"
                : tool == 0 ? (torch.enabled ? "ON" : "OFF")
                : tool == 5 ? smokes + " left"
                : tool == 6 ? filmFrames + " exp"
                : tool == 7 ? recorders + " left"
                : "Steel";
            string status = loading > 0 ? "Loading" : blocked > .64f ? "Blocked" : guns[gun];
            string keyBadge = (hasWorkshopKey ? " [KEY]" : "") + (hasEvidence ? " [EVD]" : "");
            GUI.Label(new Rect(x + (equipped ? 52 : 14), y + 5, boxW - 60, 26),
                equipped ? $"{tools[tool]}  /  {quantity}{keyBadge}" : $"{status}   {rounds[gun]} / {reserve[gun]}{keyBadge}", label);
            string help = equipped ? $"F {purposes[tool]}   Q/T Kit   G Gun   K Optic" : "Q/T Tools   K Optic   Z/C Lean   TAB Crew";
            if (clock < feedbackUntil) help = feedback;
            GUI.Label(new Rect(x + 14, y + 34, boxW - 22, 24), help, helpLabel);
            if (actionLeft > 0) Ink(x, y + boxH - 3, boxW * (1 - actionLeft / actionDuration), 3);
        }
    }
}
