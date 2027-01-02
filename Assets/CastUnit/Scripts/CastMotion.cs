using System;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Motion library. Every entry is a function of time on the shared rig, so it can be seeked, measured and blended.
    /// All positions are metres in actor space (foot pivot, +Z forward) and scale with the person.
    /// One-shots report their length; loops return 0. Names are what SetPeerAction accepts.
    /// </summary>
    public static class CastMotion
    {
        public enum Move
        {
            Locomotion, LeanLeft, LeanRight, CoverLow, CoverHigh, Vault, Carry, CarryCase, HoldWindow, OpenDoor,
            EnterLeft, EnterRight, ExitLeft, ExitRight, RideFront, RideRear, Steer, Revive, SitDown, Seated, GetUp, Phone, Wounded, Down,
            Talk, Explain, Shrug, Point, Beckon, Refuse, Secret, Notes, WipeHands, ArmsCrossed, HandOnHip, Listen, Nod, Wave, Startle
        }

        public struct Frame
        {
            public float Time, Clock, Seed, Side, Forward, Crouch, Turn, Steer;   // Time: since the action began. Clock: never resets.
            public Vector3? ReachL, ReachR, Aim;                                  // world targets supplied by the game
        }

        public static bool TryParse(string name, out Move move) => Enum.TryParse(name, true, out move);

        public static float Length(Move m) => m switch
        {
            Move.Vault => 1.05f, Move.OpenDoor => 1.35f, Move.EnterLeft or Move.EnterRight => 1.75f, Move.ExitLeft or Move.ExitRight => 1.55f,
            Move.SitDown => 1.15f, Move.GetUp => 1.05f, Move.Shrug => 1.5f, Move.Beckon => 1.7f, Move.Nod => 1.0f, Move.Wave => 1.9f, Move.Startle => 1.3f, Move.Point => 2.0f, Move.Refuse => 1.8f,
            _ => 0f
        };

        public static bool IsSeated(Move m) => m is Move.RideFront or Move.RideRear or Move.Steer or Move.Seated;
        /// <summary>Legs still walk underneath these, so a person can gesture, carry or phone on the move.</summary>
        public static bool UpperBody(Move m) => m is Move.Locomotion or Move.Carry or Move.CarryCase or Move.Phone or Move.Talk or Move.Explain or Move.Point or Move.Beckon or Move.Refuse or Move.Notes or Move.Listen or Move.Nod or Move.Wave or Move.ArmsCrossed or Move.Shrug or Move.Secret or Move.WipeHands or Move.HandOnHip or Move.Wounded;

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Bell(float a, float b, float c, float d, float x) => S(a, b, x) * (1 - S(c, d, x));
        const float SeatHip = .592f;

        public static void Apply(CastSkeleton k, Move m, Frame f)
        {
            var root = k.transform; float s = k.Scale, t = f.Time, c = f.Clock;
            Vector3 P(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z) * s);
            Vector3 C(float x, float y, float z) => k.Chest.TransformPoint(new Vector3(x, y, z) * s);
            Vector3 D(float x, float y, float z) => root.TransformDirection(new Vector3(x, y, z));
            Vector3 CD(float x, float y, float z) => k.Chest.TransformDirection(new Vector3(x, y, z));
            void Arm(bool left, Vector3 at, Vector3 fingers, Vector3 thumb, HandPoseType hand, float w = 1, Vector3? elbow = null)
            {
                float d = left ? -1 : 1;
                k.SolveArmIK(left, at, elbow ?? C(.48f * d, -.34f, -.10f), CastSkeleton.Aim(fingers, thumb), w);
                if (w > .45f) k.SetHandPose(left, hand);
            }
            void Foot(bool left, float x, float y, float z, float yaw, float pitch = 0)
            {
                var knee = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                k.SolveLegIK(left, P(x, y + k.Heel / s, z), (left ? k.ThighL : k.ThighR).position + root.TransformDirection(knee * 2 + Vector3.up * .5f), root.rotation * Quaternion.Euler(pitch, yaw, 0));
            }
            void Stand(float crouch = 0) => k.ApplyGait(c, f.Side, f.Forward, f.Turn, Mathf.Max(crouch, f.Crouch), false);

            switch (m)
            {
                case Move.LeanLeft: case Move.LeanRight:
                {
                    float d = m == Move.LeanLeft ? -1 : 1, w = S(0, .28f, t);
                    Stand(); k.Hips.localPosition += new Vector3(d * .10f, -.03f, 0) * s * w; k.Hips.localRotation *= Quaternion.Euler(0, 0, -d * 7 * w);
                    k.Spine.localRotation *= Quaternion.Euler(3 * w, 0, -d * 13 * w); k.Chest.localRotation *= Quaternion.Euler(0, 0, -d * 9 * w);
                    Foot(true, -.13f - (d < 0 ? .10f * w : 0), .08f, 0, -12); Foot(false, .13f + (d > 0 ? .10f * w : 0), .08f, 0, 12);
                    k.ApplyHeadLook(-d * 4, 2, d * 20 * w, 0); break;
                }
                case Move.CoverLow:
                {
                    Stand(1); float peek = S(.35f, .75f, Mathf.Sin(c * .7f + f.Seed)); k.Spine.localRotation *= Quaternion.Euler(8 - peek * 10, 0, 0); k.Hips.localPosition += Vector3.up * (.05f * peek * s);
                    Arm(true, P(-.22f, .74f, .38f), D(.1f, .8f, .6f), D(.7f, .5f, -.3f), HandPoseType.OpenPalm); Arm(false, P(.20f, .60f, .26f), D(-.25f, -.35f, .9f), D(-.8f, .5f, 0), HandPoseType.Relaxed);
                    k.ApplyHeadLook(Mathf.Sin(c * .9f) * 22 * peek, -6 - 8 * peek, 0, .05f); break;
                }
                case Move.CoverHigh:
                {
                    Stand(); k.Hips.localPosition += new Vector3(0, -.03f, -.05f) * s; k.Spine.localRotation *= Quaternion.Euler(-5, 0, 0); k.Chest.localRotation *= Quaternion.Euler(-4, 0, 0);
                    Foot(true, -.12f, .08f, .10f, -10); Foot(false, .13f, .08f, .16f, 14);
                    Arm(true, P(-.30f, .96f, -.10f), D(-.15f, -.95f, .15f), D(.5f, 0, .9f), HandPoseType.OpenPalm); Arm(false, P(.30f, .96f, -.10f), D(.15f, -.95f, .15f), D(-.5f, 0, .9f), HandPoseType.OpenPalm);
                    k.ApplyHeadLook(58 * Mathf.Sin(c * .5f + f.Seed), 0, 0, .02f); break;
                }
                case Move.Vault:
                {
                    // Hands first, hips over the top, legs pass on the right, soft landing.
                    float u = Mathf.Clamp01(t / 1.05f), up = Bell(.08f, .42f, .55f, .92f, u), tuck = Bell(.16f, .44f, .58f, .86f, u), plant = Bell(.02f, .16f, .52f, .68f, u), land = Bell(.72f, .86f, .88f, 1f, u);
                    k.ApplyGait(c, 0, 0, 0, .35f * Bell(0, .10f, .14f, .30f, u) + .45f * land, false);
                    k.Hips.localPosition += new Vector3(.10f * tuck, .36f * up, .06f * up) * s; k.Hips.localRotation = Quaternion.Euler(26 * up + 10 * land, -14 * tuck, -24 * tuck); k.Spine.localRotation = Quaternion.Euler(20 * up + 8 * land, 8 * tuck, 12 * tuck);
                    Foot(true, Mathf.Lerp(-.10f, .30f, tuck), .08f + .62f * tuck, Mathf.Lerp(-.16f, .16f, S(.2f, .9f, u)), 8, 30 * tuck); Foot(false, Mathf.Lerp(.10f, .46f, tuck), .08f + .74f * tuck, Mathf.Lerp(-.05f, .20f, S(.15f, .8f, u)), 18, 24 * tuck);
                    Arm(true, P(-.20f, .93f, .34f), D(.15f, -.25f, .95f), D(.95f, .1f, 0), HandPoseType.OpenPalm, plant); Arm(false, Vector3.Lerp(P(.24f, .93f, .32f), P(.48f, 1.25f, .10f), S(.45f, .6f, u)), D(0, -.3f, .95f), D(-.9f, .3f, 0), HandPoseType.OpenPalm, Mathf.Max(plant, tuck * .8f));
                    k.ApplyHeadLook(0, 10 * up, 0, 0); break;
                }
                case Move.Carry:
                    Stand();
                    Arm(true, C(-.17f, -.17f, .31f), CD(.30f, -.05f, .95f), CD(.2f, .95f, .1f), HandPoseType.HoldCase); Arm(false, C(.17f, -.17f, .31f), CD(-.30f, -.05f, .95f), CD(-.2f, .95f, .1f), HandPoseType.HoldCase);
                    k.Chest.localRotation *= Quaternion.Euler(-5, 0, 0); break;
                case Move.CarryCase:
                {
                    // Twenty kilos in the right hand: trunk leans away, the free arm balances, the stride gets short and quick.
                    k.ApplyGait(c, f.Side, f.Forward, f.Turn, f.Crouch, false, 1.14f); float sway = Mathf.Sin(c * 6.1f) * Mathf.Clamp01(Mathf.Abs(f.Forward)) * .012f;
                    k.Hips.localPosition += new Vector3(-.035f, -.012f, 0) * s; k.Spine.localRotation *= Quaternion.Euler(3, 4, 9); k.Chest.localRotation *= Quaternion.Euler(0, 0, 5); k.ClavicleR.localRotation *= Quaternion.Euler(0, 0, -7);
                    Arm(false, f.ReachR ?? P(.285f, .70f, .02f + sway), D(.02f, -1, .06f), D(0, .05f, 1), HandPoseType.HoldCase, 1, P(.55f, 1.1f, -.35f)); k.UpperArmL.localRotation *= Quaternion.Euler(0, 0, -16);
                    k.ApplyHeadLook(0, 0, -6, 0); break;
                }
                case Move.HoldWindow:
                {
                    Stand(); float push = .012f * Mathf.Sin(c * 1.3f + f.Seed); k.Hips.localPosition += new Vector3(0, -.02f, .03f) * s; k.Spine.localRotation *= Quaternion.Euler(6, 0, 0);
                    Arm(true, f.ReachL ?? P(-.19f, 1.37f, .37f + push), D(-.06f, 1, .10f), D(1, .08f, -.05f), HandPoseType.FlatGlassWipe, 1, P(-.46f, 1.02f, .10f)); Arm(false, f.ReachR ?? P(.17f, 1.41f, .37f + push), D(.06f, 1, .10f), D(-1, .08f, -.05f), HandPoseType.FlatGlassWipe, 1, P(.46f, 1.02f, .10f));
                    break;
                }
                case Move.OpenDoor:
                {
                    float pull = S(.50f, 1.1f, t), reach = Bell(.02f, .32f, 1.05f, 1.32f, t); Stand(); var at = f.ReachR ?? P(.16f, 1.00f, .52f);
                    k.Spine.localRotation *= Quaternion.Euler(7 * reach, 10 * reach - 20 * pull * reach, 0); k.Hips.localPosition += new Vector3(-.05f * pull, -.015f * reach, .05f * reach - .12f * pull * reach) * s;
                    Arm(false, at + D(.10f, 0, -.22f) * (pull * s), D(-.20f, -.10f, 1), D(-.75f, .65f, 0), t < .28f ? HandPoseType.OpenPalm : HandPoseType.DoorLatch, reach);
                    k.ApplyHeadLook(8, 14 * reach, 0, .05f); break;
                }
                case Move.EnterLeft: case Move.EnterRight: case Move.ExitLeft: case Move.ExitRight:
                {
                    // The pivot is the seat's floor point. Entering starts beside the sill and ends in Seated; leaving runs the same path back.
                    bool inn = m is Move.EnterLeft or Move.EnterRight; float d = m is Move.EnterLeft or Move.ExitLeft ? -1 : 1, len = Length(m), u = Mathf.Clamp01(t / len); if (!inn) u = 1 - u;
                    float lead = S(.05f, .34f, u), sit = S(.26f, .74f, u), trail = S(.40f, .80f, u), duck = Bell(.10f, .34f, .52f, .80f, u), turn = (1 - S(.22f, .82f, u)) * d * -38;
                    k.ApplySeatedPose(Mathf.Lerp(8, -5, sit), 0);
                    k.Hips.localPosition = Vector3.Lerp(new Vector3(d * .66f, .90f, -.04f), new Vector3(0, SeatHip, 0), sit) * s + new Vector3(0, .05f * Mathf.Sin(sit * Mathf.PI), 0) * s;
                    k.Hips.localRotation = Quaternion.Euler(Mathf.Lerp(4, -4, sit), turn, -d * 12 * duck); k.Spine.localRotation = Quaternion.Euler(Mathf.Lerp(2, -3, sit) + 24 * duck, turn * -.35f, -d * 9 * duck); k.Chest.localRotation = Quaternion.Euler(12 * duck, turn * -.2f, 0);
                    bool near = d < 0; // the leg closest to the car goes in first
                    Foot(!near, Mathf.Lerp(d * .52f, d * -.13f, lead), .085f + .30f * Mathf.Sin(lead * Mathf.PI), Mathf.Lerp(.02f, .47f, lead), turn * .5f); Foot(near, Mathf.Lerp(d * .74f, d * .13f, trail), .085f + .32f * Mathf.Sin(trail * Mathf.PI), Mathf.Lerp(.0f, .45f, trail), turn * .5f);
                    float hold = 1 - S(.42f, .62f, u);
                    Arm(d < 0, P(d * .62f, 1.34f, .30f), D(-d * .3f, .5f, .8f), D(-d * .5f, .6f, -.5f), HandPoseType.HoldCase, hold * S(0, .12f, u), P(d * .95f, 1.0f, -.2f)); Arm(d > 0, P(-d * .05f, .80f, .34f), D(-d * .2f, -.3f, .9f), D(d * .8f, .5f, 0), HandPoseType.Relaxed, sit * (1 - S(.85f, 1, u)) * .9f);
                    k.ApplyHeadLook(-turn * .6f, 16 * duck, d * 6 * duck, 0); break;
                }
                case Move.Seated: case Move.RideFront: case Move.RideRear: case Move.Steer: Ride(); break;
                case Move.SitDown: case Move.GetUp:
                {
                    float u = Mathf.Clamp01(t / Length(m)); if (m == Move.GetUp) u = 1 - u; float e = S(.10f, .90f, u), lean = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI);
                    k.ApplySeatedPose(-4 * e, 0); k.Hips.localPosition = new Vector3(0, Mathf.Lerp(.935f, SeatHip, e), Mathf.Lerp(.10f, 0, e) + .03f * lean) * s; k.Hips.localRotation = Quaternion.Euler(30 * lean - 4 * e, 0, 0); k.Spine.localRotation = Quaternion.Euler(14 * lean - 3 * e, 0, 0); k.Chest.localRotation = Quaternion.Euler(6 * lean, 0, 0);
                    Foot(true, -.11f, .08f, .30f - .18f * (1 - e), -8); Foot(false, .11f, .08f, .26f - .18f * (1 - e), 8);
                    float knee = Bell(.15f, .35f, .75f, .98f, u) + e * .0f; Arm(true, P(-.13f, .62f, .30f), D(.15f, -.35f, .9f), D(.8f, .6f, 0), HandPoseType.Relaxed, Mathf.Clamp01(knee + e)); Arm(false, P(.13f, .62f, .30f), D(-.15f, -.35f, .9f), D(-.8f, .6f, 0), HandPoseType.Relaxed, Mathf.Clamp01(knee + e));
                    k.ApplyHeadLook(0, -14 * lean, 0, 0); break;
                }
                case Move.Revive:
                {
                    // One knee down beside the casualty; compressions come from the hips through locked arms.
                    float w = S(0, .45f, t), beat = Mathf.Max(0, Mathf.Sin(c * 10.5f)) * w; k.ApplyGait(c, 0, 0, 0, w, false); k.Hips.localPosition = Vector3.Lerp(k.HipsRestPos, new Vector3(0, .50f - .018f * beat, -.06f) * s, w); k.Hips.localRotation = Quaternion.Euler(24 * w + 3 * beat, 0, 0); k.Spine.localRotation = Quaternion.Euler(20 * w + 3 * beat, 0, 0); k.Chest.localRotation = Quaternion.Euler(12 * w, 0, 0);
                    Foot(true, -.12f, Mathf.Lerp(.08f, .11f, w), Mathf.Lerp(0, -.40f, w), -6, 52 * w); Foot(false, .17f, .08f, .22f * w, 16);
                    var chest = f.ReachR ?? P(.02f, .235f, .50f); var press = chest - D(0, .03f * beat, 0); Arm(false, press + D(0, .07f, 0) * s, D(-.55f, -.35f, .75f), D(-.6f, .7f, -.1f), HandPoseType.OpenPalm, w, P(.42f, .75f, .1f)); Arm(true, press + D(0, .105f, 0) * s, D(.55f, -.35f, .75f), D(.6f, .7f, -.1f), HandPoseType.OpenPalm, w, P(-.42f, .75f, .1f));
                    k.ApplyHeadLook(0, 26 * w, 0, 0); break;
                }
                case Move.Phone:
                {
                    // The handset meets the ear; the other arm tucks under the elbow while standing still.
                    Stand(); float w = S(.0f, .45f, t), still = 1 - Mathf.Clamp01(Mathf.Abs(f.Forward) + Mathf.Abs(f.Side)); k.ApplyHeadLook(-10 + Mathf.Sin(c * .45f) * 9, 4, -9 * w, .05f);
                    var h = k.Head; Arm(false, h.TransformPoint(new Vector3(.118f, -.030f, .066f) * s), h.TransformDirection(new Vector3(-.10f, .86f, -.36f)), h.TransformDirection(new Vector3(-.30f, .30f, .88f)), HandPoseType.RadioGrip, w, C(.36f, -.30f, .22f));
                    Arm(true, C(.13f, -.16f, .20f), CD(.95f, .20f, .10f), CD(.1f, .9f, .3f), HandPoseType.Relaxed, w * still * .95f, C(-.40f, -.30f, .06f)); break;
                }
                case Move.Wounded:
                    Stand(.16f); k.Spine.localRotation *= Quaternion.Euler(13, 0, 7); k.Chest.localRotation *= Quaternion.Euler(8, 6, 4);
                    Arm(true, k.Spine.TransformPoint(new Vector3(.03f, .07f, .165f) * s), k.Spine.TransformDirection(new Vector3(.92f, -.20f, .25f)), k.Spine.TransformDirection(new Vector3(.2f, .9f, .1f)), HandPoseType.Relaxed, 1, C(-.44f, -.30f, .05f)); break;
                case Move.Down: k.ApplyDownPose(Mathf.Clamp01(t * 2.2f)); break;
                case Move.Talk: case Move.Explain:
                {
                    // Beats fall on phrases, not on a metronome: two slow envelopes decide which hand speaks and how big.
                    Stand(); float big = m == Move.Explain ? 1 : .62f, a = Mathf.Sin(c * 1.9f + f.Seed) * .5f + Mathf.Sin(c * 3.3f + f.Seed * 2) * .35f, b = Mathf.Sin(c * .47f + f.Seed), wr = S(-.35f, .25f, b), wl = S(-.15f, .35f, -b) * (m == Move.Explain ? 1 : .7f), w = S(0, .35f, t);
                    Arm(false, C(.20f + .05f * a * big, -.19f + .075f * Mathf.Max(a, -.3f) * big, .29f + .03f * a), CD(-.25f + .3f * a, .22f + .25f * a, .9f), CD(-.55f, .8f, .1f), HandPoseType.OpenPalm, wr * w, C(.40f, -.34f, .0f)); Arm(true, C(-.20f - .05f * a * big, -.21f + .065f * Mathf.Max(-a, -.3f) * big, .28f), CD(.25f - .3f * a, .18f - .2f * a, .9f), CD(.55f, .8f, .1f), HandPoseType.OpenPalm, wl * w, C(-.40f, -.34f, .0f));
                    k.Chest.localRotation *= Quaternion.Euler(0, a * 3 * big, 0); k.ApplyHeadLook(b * 7, a * 2.6f, a * 2.4f, .05f); break;
                }
                case Move.Shrug:
                {
                    Stand(); float w = Bell(0, .30f, .85f, 1.45f, t); k.ClavicleL.localRotation *= Quaternion.Euler(0, 0, -17 * w); k.ClavicleR.localRotation *= Quaternion.Euler(0, 0, 17 * w);
                    Arm(true, C(-.30f, -.20f, .24f), CD(-.45f, .15f, .85f), CD(-.75f, .30f, -.45f), HandPoseType.OpenPalm, w * .95f, C(-.30f, -.36f, -.02f)); Arm(false, C(.30f, -.20f, .24f), CD(.45f, .15f, .85f), CD(.75f, .30f, -.45f), HandPoseType.OpenPalm, w * .95f, C(.30f, -.36f, -.02f)); k.ApplyHeadLook(5 * w, -2, 10 * w, 0); break;
                }
                case Move.Point:
                {
                    Stand(); float w = Bell(0, .32f, 1.5f, 1.95f, t); var to = f.Aim ?? P(.6f, 1.3f, 5f); var from = k.UpperArmR.position; var dir = (to - from).normalized; k.Chest.localRotation *= Quaternion.Euler(0, 8 * w, 0);
                    Arm(false, from + dir * ((k.UpperArmLen + k.ForearmLen) * .95f), dir, Vector3.Cross(dir, D(1, 0, 0)).normalized * 1f, HandPoseType.Pointing, w, C(.5f, -.25f, 0)); break;
                }
                case Move.Beckon:
                {
                    Stand(); float w = Bell(0, .28f, 1.3f, 1.65f, t), curl = Mathf.Sin(c * 11) * .5f + .5f;
                    Arm(false, C(.24f, .02f, .30f), CD(0, .55f - .9f * curl, .8f), CD(-.95f, .1f, 0), curl > .5f ? HandPoseType.Cuffed : HandPoseType.OpenPalm, w, C(.42f, -.28f, .02f)); k.ApplyHeadLook(0, -4 * w, 5 * w, 0); break;
                }
                case Move.Refuse:
                {
                    Stand(); float w = Bell(0, .22f, 1.35f, 1.75f, t), shake = Mathf.Sin(c * 9) * .045f * w;
                    Arm(false, C(.17f + shake, .00f, .34f), CD(.05f + shake * 2, .95f, .18f), CD(-.95f, .1f, .1f), HandPoseType.OpenPalm, w, C(.42f, -.30f, .05f)); k.Chest.localRotation *= Quaternion.Euler(-4 * w, 0, 0); k.ApplyHeadLook(Mathf.Sin(c * 9) * 9 * w, 0, 0, 0); break;
                }
                case Move.Secret:
                {
                    // Leans in, checks the door, shields the mouth.
                    Stand(); float w = S(0, .5f, t), look = S(.55f, .95f, Mathf.Sin(c * .6f + f.Seed)); k.Hips.localPosition += new Vector3(0, -.01f, .04f) * s * w; k.Spine.localRotation *= Quaternion.Euler(9 * w, -5 * w, 0); k.Chest.localRotation *= Quaternion.Euler(5 * w, 0, 4 * w);
                    var h = k.Head; Arm(false, h.TransformPoint(new Vector3(.088f, -.055f, .150f) * s), h.TransformDirection(new Vector3(-.28f, .93f, .20f)), h.TransformDirection(new Vector3(-.25f, .1f, -.95f)), HandPoseType.OpenPalm, w * (1 - look), C(.34f, -.30f, .16f)); Arm(true, C(.10f, -.17f, .21f), CD(.95f, .1f, .2f), CD(0, .9f, .3f), HandPoseType.Relaxed, w, C(-.38f, -.32f, .04f)); k.ApplyHeadLook(-46 * look, 5, 5 * w, .04f); break;
                }
                case Move.Notes:
                {
                    Stand(); float w = S(0, .4f, t), write = S(-.2f, .2f, Mathf.Sin(c * .8f + f.Seed)); var page = C(-.06f, -.13f, .29f); Arm(true, page + CD(-.05f, -.02f, 0), CD(.65f, .12f, .75f), CD(.5f, .75f, -.3f), HandPoseType.HandsetCradle, w, C(-.40f, -.30f, .0f));
                    Arm(false, page + CD(.075f + .012f * Mathf.Sin(c * 13) * write, .020f, .002f * Mathf.Sin(c * 31) * write), CD(-.75f, -.30f, .55f), CD(-.35f, .85f, -.2f), HandPoseType.HandsetThumb, w, C(.42f, -.28f, .0f)); k.ApplyHeadLook(-5, Mathf.Lerp(-2, 24, write) * w, 0, .02f); break;
                }
                case Move.WipeHands:
                {
                    Stand(); float w = S(0, .35f, t), r = Mathf.Sin(c * 5.2f); var at = C(0, -.19f, .27f); Arm(true, at + CD(-.035f, .012f * r, .02f * r), CD(.7f, .1f, .65f), CD(.3f, .9f, 0), HandPoseType.Cuffed, w, C(-.42f, -.32f, 0)); Arm(false, at + CD(.040f, -.012f * r, -.02f * r), CD(-.7f, .05f, .65f), CD(-.3f, .9f, .1f), HandPoseType.Cuffed, w, C(.42f, -.32f, 0)); k.ApplyHeadLook(Mathf.Sin(c * .5f) * 10, 10 * S(-.2f, .5f, Mathf.Sin(c * .4f)), 0); break;
                }
                case Move.ArmsCrossed:
                {
                    Stand(); float w = S(0, .55f, t); Arm(true, C(.125f, -.115f, .205f), CD(.96f, .10f, -.15f), CD(.05f, .95f, .2f), HandPoseType.Cuffed, w, C(-.34f, -.24f, .18f)); Arm(false, C(-.120f, -.150f, .235f), CD(-.96f, .12f, -.10f), CD(-.05f, .95f, .2f), HandPoseType.Cuffed, w, C(.34f, -.26f, .18f)); k.ApplyHeadLook(Mathf.Sin(c * .42f + f.Seed) * 12, 1, 3); break;
                }
                case Move.HandOnHip:
                {
                    Stand(); float w = S(0, .5f, t); var h = k.Hips; Arm(true, h.TransformPoint(new Vector3(-.175f, .085f, .015f) * s), h.TransformDirection(new Vector3(.30f, -.55f, .78f)), h.TransformDirection(new Vector3(.25f, .2f, -.95f)), HandPoseType.Cuffed, w, C(-.62f, -.22f, -.12f)); k.Hips.localRotation *= Quaternion.Euler(0, 0, -3.5f * w); k.Chest.localRotation *= Quaternion.Euler(0, 0, 2.5f * w); k.ApplyHeadLook(Mathf.Sin(c * .5f + f.Seed) * 14, -2, 5); break;
                }
                case Move.Listen: case Move.Nod:
                {
                    Stand(); float n = m == Move.Nod ? Mathf.Sin(t * 11) * Bell(0, .15f, .6f, .95f, t) * 10 : Mathf.Sin(c * 6) * S(.75f, .95f, Mathf.Sin(c * .7f + f.Seed)) * 5; k.ApplyHeadLook(Mathf.Sin(c * .33f) * 4, n, 7); break;
                }
                case Move.Wave:
                {
                    Stand(); float w = Bell(0, .30f, 1.45f, 1.85f, t), v = Mathf.Sin(c * 9.5f); Arm(false, C(.27f + .035f * v, .27f, .16f), CD(.30f * v, 1, .05f), CD(-.95f, .1f, 0), HandPoseType.OpenPalm, w, C(.46f, -.10f, .0f)); k.ApplyHeadLook(0, -5 * w, 4 * w); break;
                }
                case Move.Startle:
                {
                    float w = Bell(0, .09f, .55f, 1.25f, t); Stand(.22f * w); k.Spine.localRotation *= Quaternion.Euler(-9 * w, 0, 0); k.Hips.localPosition += new Vector3(0, 0, -.06f) * s * w; Arm(true, C(-.15f, .04f, .25f), CD(.1f, .9f, .3f), CD(.9f, .1f, -.1f), HandPoseType.OpenPalm, w, C(-.40f, -.25f, .02f)); Arm(false, C(.15f, .02f, .25f), CD(-.1f, .9f, .3f), CD(-.9f, .1f, -.1f), HandPoseType.OpenPalm, w, C(.40f, -.25f, .02f)); k.ApplyHeadLook(18 * w, -6 * w, 0); break;
                }
                default: Stand(); break;
            }

            if (!(m is Move.CarryCase or Move.HoldWindow or Move.OpenDoor or Move.Revive))
            {
                if (f.ReachL is { } l) k.SolveArmIK(true, l, C(-.46f, -.30f, 0), null, 1);
                if (f.ReachR is { } r) k.SolveArmIK(false, r, C(.46f, -.30f, 0), null, 1);
            }

            void Ride()
            {
                float bump = Mathf.Sin(c * 7.3f + f.Seed) * .003f + Mathf.Sin(c * 11.9f) * .002f, roll = Mathf.Clamp(-f.Steer * 7, -7, 7); bool rear = m == Move.RideRear, drive = m == Move.Steer;
                k.ApplySeatedPose(rear ? 9 : -6 + Mathf.Sin(c * .6f) * 1.2f, 0, drive ? 9 : 7, drive ? 76 : 84);
                k.Hips.localPosition = new Vector3(0, SeatHip + bump, rear ? .05f : 0) * s; k.Spine.localRotation *= Quaternion.Euler(0, 0, roll * .6f); k.Chest.localRotation *= Quaternion.Euler(0, 0, roll * .5f); k.ApplyBreathing(c, .27f, 1);
                Foot(true, -.14f, .08f, drive ? .56f : .46f, -8, drive ? -14 : 0); Foot(false, drive ? .10f : .14f, .08f, drive ? .58f : .44f, 6, drive ? -18 : 0);
                if (drive)
                {
                    // Hands stay at ten-to-two until the lock, then slide: the wheel is 37 cm, tilted 28 degrees.
                    var wheel = new Vector3(0, .895f, .455f); var tilt = Quaternion.Euler(-28, 0, 0); float a = Mathf.Clamp(f.Steer, -1, 1) * 75;
                    Vector3 Rim(float deg) => P(wheel.x, wheel.y, wheel.z) + root.TransformDirection(tilt * Quaternion.Euler(0, 0, -deg) * Vector3.up) * (.185f * s);
                    void Grip(bool left, float deg) { var rim = Rim(deg); var q = CastSkeleton.Aim(root.TransformDirection(tilt * new Vector3(left ? .30f : -.30f, .10f, .95f)), root.TransformDirection(tilt * Quaternion.Euler(0, 0, -deg * .6f) * new Vector3(left ? .35f : -.35f, .92f, 0))); k.SolveArmIK(left, CastSkeleton.WristFor(left, q, rim), C(left ? -.46f : .46f, -.38f, .05f), q); k.SetHandPose(left, HandPoseType.GripSteering); }
                    Grip(true, Mathf.Clamp(-58 + a, -110, 12)); Grip(false, Mathf.Clamp(58 + a, -12, 110)); k.ApplyHeadLook(f.Steer * 24, 2, roll * .5f, .05f);
                }
                else if (rear)
                {
                    Arm(true, P(-.22f, .93f, .47f), D(.10f, .25f, .95f), D(.9f, .35f, 0), HandPoseType.HoldCase); Arm(false, P(.20f, .93f, .47f), D(-.10f, .25f, .95f), D(-.9f, .35f, 0), HandPoseType.HoldCase); k.ApplyHeadLook(Mathf.Sin(c * .5f + f.Seed) * 16, -2, 0);
                }
                else
                {
                    Arm(true, P(-.13f, .70f, .30f), D(.15f, -.18f, .95f), D(.85f, .5f, 0), HandPoseType.Relaxed); if (m == Move.RideFront) Arm(false, P(.34f, .86f, .30f), D(-.05f, .05f, 1), D(-.9f, .4f, 0), HandPoseType.Relaxed); else Arm(false, P(.13f, .70f, .30f), D(-.15f, -.18f, .95f), D(-.85f, .5f, 0), HandPoseType.Relaxed);
                    k.ApplyHeadLook(Mathf.Sin(c * .43f + f.Seed) * 14, 1, 0);
                }
            }
        }

        /// <summary>Stored pose for interruptions: a new action fades from wherever the body really was, never from the old clip.</summary>
        public sealed class Pose
        {
            Quaternion[] _q; Vector3 _hips; Transform[] _b;
            public void Save(CastSkeleton k) { _b ??= k.GetBoneArray(); _q ??= new Quaternion[_b.Length]; for (int i = 0; i < _b.Length; i++) _q[i] = _b[i].localRotation; _hips = k.Hips.localPosition; }
            public void BlendFrom(CastSkeleton k, float u)
            {
                if (_q == null || u >= 1) return;
                for (int i = 0; i < _b.Length; i++) _b[i].localRotation = Quaternion.Slerp(_q[i], _b[i].localRotation, u);
                k.Hips.localPosition = Vector3.Lerp(_hips, k.Hips.localPosition, u);
            }
        }

        /// <summary>
        /// Standing turns. Feet stay where they are in the world until the hips have turned too far, then one foot lifts and re-plants.
        /// </summary>
        public sealed class Pivot
        {
            readonly Vector3[] _at = new Vector3[2], _from = new Vector3[2]; readonly float[] _yaw = new float[2], _yaw0 = new float[2], _step = { 1, 1 }; bool _on; float _w;
            public float Slip { get; private set; }
            public void Apply(CastSkeleton k, bool active, float dt)
            {
                _w = Mathf.MoveTowards(_w, active ? 1 : 0, dt * (active ? 6 : 12)); if (!active) { _on = false; if (_w <= 0) return; }
                if (dt <= 0) return;
                for (int i = 0; i < 2; i++)
                {
                    var foot = i == 0 ? k.FootL : k.FootR; var want = foot.position; float yaw = foot.eulerAngles.y;
                    if (!_on) { _at[i] = want; _yaw[i] = yaw; _step[i] = 1; continue; }
                    float off = Vector2.Distance(new Vector2(want.x, want.z), new Vector2(_at[i].x, _at[i].z)), twist = Mathf.Abs(Mathf.DeltaAngle(_yaw[i], yaw));
                    if (_step[i] >= 1 && _step[1 - i] >= 1 && (off > .10f * k.Scale || twist > 24)) { _step[i] = 0; _from[i] = _at[i]; _yaw0[i] = _yaw[i]; }
                    if (_step[i] < 1)
                    {
                        _step[i] = Mathf.Min(1, _step[i] + dt / .26f); float u = Mathf.SmoothStep(0, 1, _step[i]);
                        _at[i] = Vector3.Lerp(_from[i], want, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .055f * k.Scale); _yaw[i] = Mathf.LerpAngle(_yaw0[i], yaw, u);
                    }
                    else _at[i].y = want.y;
                    var r = Quaternion.Euler(0, _yaw[i], 0); k.SolveLegIK(i == 0, Vector3.Lerp(want, _at[i], _w), (i == 0 ? k.ThighL : k.ThighR).position + r * new Vector3(0, .2f, 2), r, _w); (i == 0 ? k.ToeL : k.ToeR).localRotation = Quaternion.identity;
                }
                _on = active;
            }
        }
    }
}
