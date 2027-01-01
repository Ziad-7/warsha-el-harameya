using UnityEngine;
using static UnityEngine.Vector3;
namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly Transform[] props = new Transform[4];
        readonly string[] signals = { "ToolTorch", "ToolRadio", "ToolBandage", "ToolCrowbar" };
        readonly string[] purposes = { "Switch beam", "Toss distraction", "Apply dressing", "Pry marked gate" };
        Transform switchCap, wrap;
        float draw, actionLeft, actionDuration, feedbackUntil, firstHint;
        string feedback;
        int pending = -1;
        bool equipped;
        GUIStyle label;

        void BuildKit()
        {
            for (int i = 0; i < 4; i++)
            {
                props[i] = Node(tools[i], hands);
                props[i].gameObject.SetActive(false);
            }
            Color steel = new(.35f, .39f, .4f), coal = new(.046f, .046f, .04f), ochre = new(.78f, .45f, .09f),
              linen = new(.87f, .79f, .61f), oxide = new(.51f, .082f, .04f), olive = new(.17f, .22f, .14f);
            Transform Part(int k, string name, float x, float y, float z, float w, float h, float l, Color c) =>
              Piece(props[k], name, new Vector3(x, y, z) * .001f, new Vector3(w, h, l) * .001f, c);
            for (int i = 0; i < 4; i++)
            {
                var ring = Part(0, "Barrel", 0, 0, 5, 47, 47, 211, olive);
                ring.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
                Part(0, "Rim", 0, 0, 107, 71, 71, 55, steel).localRotation = ring.localRotation;
                Part(0, "Lens", 0, 0, 136, 59, 59, 3, linen).localRotation = ring.localRotation;
            }
            for (int i = 0; i < 5; i++) Part(0, "Rubber", 0, 0, -85 + i * 13, 55, 55, 6, coal);
            switchCap = Part(0, "Switch", 0, 34, 36, 20, 13, 27, oxide);
            Part(0, "Scratch", -17, 28, 64, 6, 2, 21, steel);
            Part(1, "Receiver", 0, 0, 0, 145, 106, 45, ochre);
            Part(1, "Speaker", -22, -8, -24, 82, 68, 5, coal);
            for (int i = 0; i < 9; i++) Part(1, "Grille", -22, -36 + i * 7, -28, 85, 2, 3, steel);
            Part(1, "AM scale", 0, 37, -25, 129, 17, 5, linen);
            Part(1, "Needle", -14, 37, -29, 3, 16, 2, oxide);
            Part(1, "Tape", 38, 0, 0, 16, 111, 49, olive);
            Part(1, "Dial", 44, -11, -32, 31, 31, 12, coal).localRotation = Quaternion.Euler(0, 0, 32);
            Part(1, "Aerial", -55, 101, 7, 4, 130, 4, steel);
            for (int i = 0; i < 5; i++) Part(2, "Fold", 0, i * 14 - 27, 0, 108 - i % 2 * 9, 13, 68, linen);
            wrap = Part(2, "Wrap", 0, 0, 0, 55, 79, 72, Color.white);
            Part(2, "Cross", 0, 0, -38, 39, 12, 4, oxide);
            Part(2, "Cross", 0, 0, -39, 12, 39, 4, oxide);
            Part(3, "Forged shaft", 0, 70, 0, 24, 358, 25, oxide);
            for (int i = 0; i < 4; i++) Part(3, "Chips", -12, 85 + i * 37, -11, 5, 13 - i * 2, 4, steel);
            Part(3, "Heel", 0, 260, 25, 25, 25, 77, steel).localRotation = Quaternion.Euler(30, 0, 0);
            for (int s = -1; s <= 1; s += 2) Part(3, "Claw", s * 10, 236, 72, 15, 11, 44, steel).localRotation = Quaternion.Euler(28, 0, 0);
            Part(3, "Grip", 0, -29, 0, 31, 135, 32, coal);
            torch.shadows = LightShadows.Soft;
        }

        void Note(string message) { feedback = message; feedbackUntil = clock + 1.65f; }
        void Stow()
        {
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
            if (Press(KeyCode.X)) carrying = false;
            for (int i = 0; i < 3; i++) if (Press(KeyCode.Alpha1 + i))
            {
                if (!owned[i] || carrying && i != 0) { Note(!owned[i] ? "Find this weapon first" : "X  Stow payroll first"); return; }
                Stow(); SelectGun(i); return;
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
            if (tool == 2 && (vitality >= 100 || meds == 0)) { Note(meds == 0 ? "No dressings" : "Already healthy"); return; }
            if (tool == 1 && radios == 0) { Note("No radios left"); return; }
            if (tool == 3 && !Gate(out _)) { Note("Move closer and aim at a marked gate"); return; }
            feedback = ""; feedbackUntil = 0;
            actionLeft = actionDuration = tool == 2 ? 1.22f : tool == 3 ? .65f : tool == 1 ? .48f : .24f;
            pending = tool;
        }

        bool Gate(out RaycastHit hit)
        {
            return Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 2.6f, Mask, Solid)
              && (hit.collider.name.StartsWith("Pry_") || hit.collider.name.StartsWith("Crowbar_"));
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
                    switchCap.localPosition = new(0, .034f, torch.enabled ? .051f : .036f);
                    Sound(Cue.Bolt, at, .12f); break;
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
                    Sound(Cue.Radio, at, .85f, "Radio");
                    FilmLink.Send("Noise", at);
                    break;
                case 2:
                    if (meds <= 0 || vitality >= 100) return;
                    meds--; vitality = Mathf.Min(100, vitality + 46);
                    Sound(Cue.Wiper, at); Note("Dressing applied"); break;
                case 3:
                    if (!Gate(out var hit)) { Note("Lost contact"); return; }
                    at = hit.point;
                    var gate = hit.collider.transform;
                    var box = hit.collider as BoxCollider;
                    Vector3 hinge = box ? gate.TransformPoint(box.center - (box.size.x >= box.size.z ? right * box.size.x : forward * box.size.z) * .5f) : gate.position;
                    gate.RotateAround(hinge, up, 85);
                    hit.collider.enabled = false;
                    Sound(Cue.Steel, at); FilmLink.Send("Noise", at); break;
            }
            FilmLink.Send("ToolUse", at);
        }

        void PoseKit()
        {
            var prop = props[tool];
            float stroke = actionLeft > 0 ? Mathf.Sin(Mathf.PI * actionLeft / actionDuration) : 0;
            float close = Physics.SphereCast(cam.transform.position, .095f, cam.transform.forward, out var h, .67f, Mask, Solid) ? Mathf.Clamp01((.67f - h.distance) * 2.5f) : 0;
            float swing = tool == 3 ? stroke * 58 : stroke * 12;
            var point = new Vector3(.155f, -.135f, .39f);
            point += down * (draw + .075f * close) + back * (close * .18f) + up * stroke * .045f;
            prop.localPosition = point;
            prop.localRotation = Quaternion.Euler(swing + close * 32 + draw * 115, tool == 1 ? 18 : -9, tool == 3 ? -12 : -5);
            wristR.position = prop.TransformPoint(tool == 1 ? .063f : .012f, -.034f, -.028f);
            wristL.position = carrying ? caseModel.position : prop.TransformPoint(-.084f, -.035f + stroke * .055f, tool == 0 ? .064f : 0);
            wristR.rotation = wristL.rotation = prop.rotation;
            wrap.localScale = new(.055f + .025f * stroke, .079f, .072f);
            torch.transform.localPosition = prop.localPosition + forward * .14f;
            torch.transform.localRotation = Quaternion.Euler(0, -3, 0);
        }

        static void Ink(float x, float y, float w, float h) => GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        void KitHud(float w, float h)
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            var old = GUI.color;
            // Leave the central subtitle strip unobstructed on smaller displays.
            float x = w - 337, y = h - Mathf.Clamp(h * .11f - 2, 77, 104);
            GUI.color = new Color(.035f, .05f, .05f, .85f); Ink(x, y, 317, 74);
            GUI.color = new Color(1, .78f, .4f); Ink(x, y, 3, 74);
            if (equipped)
            {
                float a = x + 16, b = y + 9;
                switch (tool)
                {
                    case 0: Ink(a, b + 6, 22, 11); Ink(a + 22, b, 10, 23); break;
                    case 1: Ink(a, b, 31, 23); Ink(a + 4, b - 10, 2, 10); GUI.color = Color.black; Ink(a + 4, b + 5, 14, 13); Ink(a + 21, b + 4, 6, 6); break;
                    case 2: Ink(a + 11, b, 10, 30); Ink(a + 1, b + 10, 30, 10); break;
                    case 3: Ink(a + 8, b - 5, 6, 35); Ink(a + 8, b - 6, 17, 6); Ink(a + 22, b - 5, 5, 10); break;
                }
            }
            GUI.color = old;
            string quantity = tool == 1 ? radios + " left" : tool == 2 ? meds + " left" : tool == 0 ? (torch.enabled ? "ON" : "OFF") : "Steel";
            string status = loading > 0 ? "Loading" : blocked > .64f ? "Blocked" : guns[gun];
            GUI.Label(new Rect(x + 58, y + 6, 250, 30), equipped ? tools[tool] + "    /    " + quantity : status + "     " + rounds[gun] + " / " + reserve[gun], label);
            string help = equipped ? "F  " + purposes[tool] + "    Q  Next    G  Gun" : clock < firstHint ? "Q  Draw tools     F  Use" : "Q  Tools";
            if (clock < feedbackUntil) help = feedback;
            GUI.Label(new Rect(x + 13, y + 34, 303, 26), help, label);
            if (actionLeft > 0) Ink(x, y + 71, 317 * (1 - actionLeft / actionDuration), 3);
        }
    }
}
