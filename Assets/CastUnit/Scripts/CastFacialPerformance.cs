using UnityEngine;

namespace Harameya.Cast
{
    public enum FacialEmotion
    {
        Neutral,
        Fear,
        Anger,
        Confusion,
        Suspicion,
        Surprise,
        Frustration,
        Sadness,
        Confidence,
        Humor,
        Nervousness
    }

    public enum DialogueLineId
    {
        None,
        Intro02_Seif_CaseInSecond,      // 18-21s: الشنطة في العربية التانية.
        Intro03_Gomaa_AndTheFirst,      // 22-25s: طب والأولى؟
        Intro04_Ziad_ThatsHesham,       // 44-46s: ده هشام.
        Intro05_Seif_HereForMoney,      // 48-51s: إحنا جايين عشان الفلوس.
        Intro06_Gomaa_ZiadGetOut,       // 56-58s: زياد، انزل!
        Finale07_Hesham_KnowThatVoice   // 7-10s:  استنى… أنا عارف الصوت ده.
    }

    /// <summary>
    /// Phase 2 Layered Facial Acting & Dialogue.tsv Lip-Sync System.
    /// Separates:
    /// 1) Emotional layer (brows, squint, mouth corners/frown — restrained, non-theatrical)
    /// 2) Hand-authored Egyptian Arabic phoneme timing envelopes (bilabial closures, open/rounded vowels,
    ///    pauses — ZERO continuous sine-wave jaw cycling!)
    /// 3) Autonomous layer (asymmetric non-synchronized blinks with eyelids locked strictly onto the face).
    /// Deterministic from absolute time for identical playback and seeking.
    /// </summary>
    public class CastFacialPerformance : MonoBehaviour
    {
        public SkinnedMeshRenderer HeadRenderer;
        public Transform EyelidL;
        public Transform EyelidR;

        public float BlinkPeriod = 3.7f;
        public float BlinkPhase = 0.0f;
        public float SpeechSeed = 1.0f;

        private int _iJaw = -1, _iWide = -1, _iPuck = -1, _iFrown = -1;
        private int _iBrowUp = -1, _iBrowFur = -1, _iBlinkL = -1, _iBlinkR = -1, _iSquint = -1, _iShout = -1, _iLipPress = -1;
        private bool _cached;

        private Vector3 _eyelidLOpenPos;
        private Vector3 _eyelidROpenPos;

        // Keyframe struct for hand-authored Arabic syllable envelopes: (tRel, jaw, wide, pucker, lipPress)
        private readonly struct PhonemeKey
        {
            public readonly float T, Jaw, Wide, Pucker, Press;
            public PhonemeKey(float t, float jaw, float wide, float pucker, float press)
            { T = t; Jaw = jaw; Wide = wide; Pucker = pucker; Press = press; }
        }

        // Hand-authored timing tracks matching Assets/Director/Dialogue.tsv lines!
        private static readonly PhonemeKey[] Line02_Seif = {
            new(0.00f, 0, 0, 0, 10), new(0.18f, 34, 18, 0, 0), new(0.36f, 18, 12, 16, 0), // الشنـطة
            new(0.54f, 40, 14, 0, 0), new(0.70f, 6, 8, 0, 58),                            // في (bilabial ف)
            new(0.86f, 32, 26, 0, 0), new(1.06f, 42, 14, 0, 0), new(1.24f, 8, 6, 0, 62),  // العـربـيـة (ب)
            new(1.42f, 34, 30, 0, 0), new(1.62f, 22, 14, 0, 0),                           // ...
            new(1.82f, 0, 0, 0, 22),                                                      // brief breath
            new(2.02f, 38, 16, 0, 0), new(2.26f, 28, 28, 0, 0), new(2.55f, 12, 10, 0, 18),// التـانـيـة
            new(2.90f, 0, 0, 0, 8)
        };

        private static readonly PhonemeKey[] Line03_Gomaa = {
            new(0.00f, 0, 0, 0, 15), new(0.22f, 36, 10, 0, 0), new(0.45f, 4, 0, 0, 74),   // طب (strong ب closure!)
            new(0.68f, 0, 0, 12, 20),                                                     // dry beat
            new(0.92f, 24, 0, 52, 0), new(1.28f, 30, 6, 62, 0),                           // والأو... (rounded و)
            new(1.62f, 44, 18, 10, 0), new(1.98f, 22, 10, 0, 0), new(2.40f, 0, 0, 0, 12)  // ...لى؟
        };

        private static readonly PhonemeKey[] Line04_Ziad = {
            // Barely audible, delayed beat before speaking: «ده هشام.» (44-46s)
            new(0.00f, 0, 0, 0, 14), new(0.28f, 0, 0, 0, 16),                             // holds breath
            new(0.48f, 24, 8, 0, 0), new(0.70f, 8, 6, 0, 12),                             // ده
            new(0.92f, 20, 16, 12, 0), new(1.18f, 30, 12, 6, 0),                          // هـشـا...
            new(1.52f, 4, 0, 0, 68), new(1.88f, 0, 0, 0, 24)                              // ...م (soft lip closure!)
        };

        private static readonly PhonemeKey[] Line05_Seif = {
            // Clipped, scared, defensive: «إحنا جايين عشان الفلوس.» (48-51s)
            new(0.00f, 0, 0, 0, 18), new(0.16f, 28, 30, 0, 0), new(0.36f, 36, 18, 0, 0),  // إحـنا
            new(0.58f, 12, 10, 0, 16), new(0.78f, 42, 22, 0, 0), new(1.04f, 22, 34, 0, 0),// جـايـيـن
            new(1.26f, 8, 6, 0, 24),                                                      // clipped pause
            new(1.44f, 38, 12, 10, 0), new(1.68f, 44, 16, 0, 0),                          // عـشـان
            new(1.90f, 6, 4, 12, 60), new(2.14f, 28, 0, 62, 0), new(2.44f, 16, 18, 36, 0),// الـفـلـوس (ف -> و -> س)
            new(2.85f, 0, 0, 0, 18)
        };

        private static readonly PhonemeKey[] Line06_Gomaa = {
            // One sharp urgent shout with clear comma breath: «زياد، انزل!» (56-58s)
            new(0.00f, 0, 0, 0, 20), new(0.14f, 34, 32, 0, 0), new(0.36f, 68, 22, 0, 0),  // زيـاااد
            new(0.64f, 26, 12, 0, 18), new(0.84f, 6, 0, 0, 42),                           // comma pause
            new(1.02f, 56, 26, 0, 0), new(1.28f, 62, 32, 0, 0), new(1.56f, 30, 18, 0, 0), // انـزل!
            new(1.88f, 0, 0, 0, 24)
        };

        private static readonly PhonemeKey[] Line07_Hesham = {
            // Quiet sudden recognition, NOT theatrical: «استنى… أنا عارف الصوت ده.» (Finale 7-10s)
            new(0.00f, 0, 0, 0, 10), new(0.18f, 24, 22, 0, 0), new(0.42f, 34, 14, 0, 0),  // اسـتـنـى
            new(0.66f, 12, 8, 0, 16), new(1.04f, 4, 0, 0, 22),                            // ... dramatic pause!
            new(1.24f, 30, 14, 0, 0), new(1.48f, 36, 16, 0, 0),                           // أنـا عـا...
            new(1.72f, 12, 10, 0, 48),                                                    // ...رف (ف closure)
            new(1.94f, 24, 0, 48, 0), new(2.22f, 18, 6, 26, 0),                           // الـصـوت (و)
            new(2.48f, 28, 12, 0, 0), new(2.85f, 4, 0, 0, 16)                             // ده.
        };

        public void Initialize(
            SkinnedMeshRenderer headRenderer, float eyeLocalY, float eyeLocalZ, float eyeHalfSep,
            Color skinColor, Material eyelidMat, float blinkPeriod, float blinkPhase, float speechSeed)
        {
            HeadRenderer = headRenderer;
            BlinkPeriod = blinkPeriod;
            BlinkPhase = blinkPhase;
            SpeechSeed = speechSeed;
            CacheIndices();

            // Subtle anatomical upper-eyelid overlays seated strictly ON the eye surface (never floating off face!)
            EyelidL = BuildEyelid("EyelidL", headRenderer.transform, new Vector3(-eyeHalfSep, eyeLocalY + 0.007f, eyeLocalZ - 0.004f), eyelidMat);
            EyelidR = BuildEyelid("EyelidR", headRenderer.transform, new Vector3(eyeHalfSep, eyeLocalY + 0.007f, eyeLocalZ - 0.004f), eyelidMat);
            _eyelidLOpenPos = EyelidL.localPosition;
            _eyelidROpenPos = EyelidR.localPosition;
        }

        private static Transform BuildEyelid(string name, Transform parent, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(0.020f, 0.001f, 0.008f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        private void CacheIndices()
        {
            if (!HeadRenderer || !HeadRenderer.sharedMesh) return;
            var m = HeadRenderer.sharedMesh;
            _iJaw = m.GetBlendShapeIndex("JawOpen");
            _iWide = m.GetBlendShapeIndex("MouthWide");
            _iPuck = m.GetBlendShapeIndex("MouthPucker");
            _iFrown = m.GetBlendShapeIndex("MouthFrown");
            _iBrowUp = m.GetBlendShapeIndex("BrowUp");
            _iBrowFur = m.GetBlendShapeIndex("BrowFurrow");
            _iBlinkL = m.GetBlendShapeIndex("BlinkL");
            _iBlinkR = m.GetBlendShapeIndex("BlinkR");
            _iSquint = m.GetBlendShapeIndex("Squint");
            _iShout = m.GetBlendShapeIndex("Shout");
            _iLipPress = m.GetBlendShapeIndex("LipPress");
            _cached = true;
        }

        /// <summary>
        /// Evaluate with hand-authored Dialogue.tsv phoneme envelope when a dialogue line is active.
        /// </summary>
        public void EvaluateDialogueAt(
            float absTime, FacialEmotion emotion, float emotionWeight,
            DialogueLineId line, float lineElapsedSec, bool shouting = false, float extraBlink = 0f)
        {
            if (!_cached) CacheIndices();
            if (!HeadRenderer || !HeadRenderer.sharedMesh) return;

            SampleEmotionLayer(absTime, emotion, emotionWeight,
                out float jaw, out float wide, out float puck, out float frown,
                out float browUp, out float browFur, out float squint, out float shout, out float press);

            if (line != DialogueLineId.None && lineElapsedSec >= 0f)
            {
                SampleLineTrack(line, lineElapsedSec, out float sJaw, out float sWide, out float sPuck, out float sPress);
                if (shouting)
                {
                    shout = Mathf.Clamp(shout + sJaw * 0.85f, 0f, 82f);
                    jaw = Mathf.Clamp(Mathf.Max(jaw, sJaw * 0.72f), 0f, 74f);
                    browFur = Mathf.Clamp(browFur + 28f, 0f, 100f);
                }
                else
                {
                    jaw = Mathf.Clamp(Mathf.Max(jaw * 0.4f, sJaw), 0f, 62f);
                }
                wide = Mathf.Clamp(Mathf.Max(wide * 0.5f, sWide), 0f, 70f);
                puck = Mathf.Clamp(Mathf.Max(puck * 0.5f, sPuck), 0f, 68f);
                press = Mathf.Clamp(Mathf.Max(press, sPress), 0f, 82f);
            }

            ApplyFinalWeights(absTime, jaw, wide, puck, frown, browUp, browFur, squint, shout, press, extraBlink);
        }

        /// <summary>
        /// Backward-compatible general facial evaluation for gameplay, listening, and NPCs.
        /// </summary>
        public void EvaluateAt(float absTime, FacialEmotion emotion, float emotionWeight, float speechIntensity = 0f, bool shouting = false, float extraBlink = 0f)
        {
            if (!_cached) CacheIndices();
            if (!HeadRenderer || !HeadRenderer.sharedMesh) return;

            SampleEmotionLayer(absTime, emotion, emotionWeight,
                out float jaw, out float wide, out float puck, out float frown,
                out float browUp, out float browFur, out float squint, out float shout, out float press);

            if (speechIntensity > 0.01f)
            {
                float s = Mathf.Clamp01(speechIntensity);
                float t = absTime + SpeechSeed * 1.37f;
                // Natural non-periodic syllable bursts with clear closures & breath gaps
                float phrase = Mathf.Clamp01(Mathf.Sin(t * 2.1f) * 0.75f + 0.55f);
                float syl = Mathf.Max(0f, Mathf.Sin(t * 13.4f) * 0.55f + Mathf.Sin(t * 21.7f) * 0.30f) * phrase;
                float close = Mathf.Clamp01(1f - syl * 2.2f) * phrase;

                if (shouting)
                {
                    shout = Mathf.Clamp(shout + (26f + 34f * syl) * s, 0f, 78f);
                    jaw = Mathf.Clamp(jaw + (18f + 26f * syl) * s, 0f, 68f);
                    browFur = Mathf.Clamp(browFur + 28f * s, 0f, 100f);
                }
                else
                {
                    jaw = Mathf.Clamp(jaw + (8f + 34f * syl) * s, 0f, 56f);
                    puck = Mathf.Clamp(puck + 24f * Mathf.Max(0f, Mathf.Sin(t * 8.9f)) * phrase * s, 0f, 62f);
                    wide = Mathf.Clamp(wide + 20f * Mathf.Max(0f, Mathf.Cos(t * 10.6f)) * phrase * s, 0f, 60f);
                    press = Mathf.Clamp(press + 44f * close * s, 0f, 72f);
                }
            }

            ApplyFinalWeights(absTime, jaw, wide, puck, frown, browUp, browFur, squint, shout, press, extraBlink);
        }

        private void SampleEmotionLayer(
            float absTime, FacialEmotion emotion, float emotionWeight,
            out float jaw, out float wide, out float puck, out float frown,
            out float browUp, out float browFur, out float squint, out float shout, out float press)
        {
            jaw = wide = puck = frown = browUp = browFur = squint = shout = press = 0f;
            float w = Mathf.Clamp01(emotionWeight);
            float micro = Mathf.Sin(absTime * 0.75f + BlinkPhase) * 0.5f + 0.5f;

            switch (emotion)
            {
                case FacialEmotion.Fear:
                    browUp = 72f * w; browFur = 24f * w; jaw = 10f * w; frown = 44f * w;
                    break;
                case FacialEmotion.Anger:
                    browFur = 88f * w; squint = 40f * w; frown = 60f * w; press = 38f * w;
                    break;
                case FacialEmotion.Confusion:
                    browUp = 44f * w; browFur = 42f * w; frown = 22f * w; press = 16f * w;
                    break;
                case FacialEmotion.Suspicion:
                    browFur = 60f * w; squint = 62f * w; frown = 28f * w; press = 24f * w;
                    break;
                case FacialEmotion.Surprise:
                    browUp = 86f * w; jaw = 18f * w; puck = 14f * w;
                    break;
                case FacialEmotion.Frustration:
                    browFur = 72f * w; squint = 32f * w; frown = 66f * w; press = 30f * w;
                    break;
                case FacialEmotion.Sadness:
                    browUp = 34f * w; browFur = 36f * w; frown = 62f * w;
                    break;
                case FacialEmotion.Confidence:
                    wide = 32f * w; squint = 16f * w;
                    break;
                case FacialEmotion.Humor:
                    wide = 64f * w; squint = 26f * w; browUp = 18f * w;
                    break;
                case FacialEmotion.Nervousness:
                    browUp = 28f * w; browFur = 26f * w; frown = 30f * w; press = 22f * w; squint = 14f * w;
                    break;
                default:
                    browUp = micro * 5f;
                    break;
            }
        }

        private static void SampleLineTrack(DialogueLineId line, float t, out float jaw, out float wide, out float pucker, out float press)
        {
            PhonemeKey[] keys = line switch
            {
                DialogueLineId.Intro02_Seif_CaseInSecond => Line02_Seif,
                DialogueLineId.Intro03_Gomaa_AndTheFirst => Line03_Gomaa,
                DialogueLineId.Intro04_Ziad_ThatsHesham => Line04_Ziad,
                DialogueLineId.Intro05_Seif_HereForMoney => Line05_Seif,
                DialogueLineId.Intro06_Gomaa_ZiadGetOut => Line06_Gomaa,
                DialogueLineId.Finale07_Hesham_KnowThatVoice => Line07_Hesham,
                _ => null
            };
            jaw = wide = pucker = press = 0f;
            if (keys == null || keys.Length == 0 || t < keys[0].T || t > keys[keys.Length - 1].T) return;

            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (t >= keys[i].T && t <= keys[i + 1].T)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(keys[i].T, keys[i + 1].T, t));
                    jaw = Mathf.Lerp(keys[i].Jaw, keys[i + 1].Jaw, u);
                    wide = Mathf.Lerp(keys[i].Wide, keys[i + 1].Wide, u);
                    pucker = Mathf.Lerp(keys[i].Pucker, keys[i + 1].Pucker, u);
                    press = Mathf.Lerp(keys[i].Press, keys[i + 1].Press, u);
                    return;
                }
            }
        }

        private void ApplyFinalWeights(
            float absTime, float jaw, float wide, float puck, float frown,
            float browUp, float browFur, float squint, float shout, float press, float extraBlink)
        {
            // Asymmetric, non-synchronized organic blink cadence (irregular double-period so cast never blinks in unison!)
            float p1 = Mathf.Max(BlinkPeriod, 1.8f);
            float p2 = p1 * 1.618f;
            float blinkL = EvalBlinkPulse(absTime + BlinkPhase, p1);
            float blinkR = EvalBlinkPulse(absTime + BlinkPhase + 0.014f, p1); // 14ms natural eye asymmetry
            // Occasional secondary blink
            float sec = EvalBlinkPulse(absTime + BlinkPhase + 1.35f, p2);
            blinkL = Mathf.Clamp01(Mathf.Max(Mathf.Max(blinkL, sec), extraBlink));
            blinkR = Mathf.Clamp01(Mathf.Max(Mathf.Max(blinkR, sec), extraBlink));

            SetW(_iJaw, jaw);
            SetW(_iWide, wide);
            SetW(_iPuck, puck);
            SetW(_iFrown, frown);
            SetW(_iBrowUp, browUp);
            SetW(_iBrowFur, browFur);
            SetW(_iBlinkL, blinkL * 100f);
            SetW(_iBlinkR, blinkR * 100f);
            SetW(_iSquint, squint);
            SetW(_iShout, shout);
            SetW(_iLipPress, press);

            UpdateEyelidOverlay(EyelidL, _eyelidLOpenPos, blinkL);
            UpdateEyelidOverlay(EyelidR, _eyelidROpenPos, blinkR);
        }

        private static float EvalBlinkPulse(float t, float period)
        {
            float c = Mathf.Repeat(t, period);
            if (c < 0.065f) return c / 0.065f;
            if (c < 0.175f) return 1f - ((c - 0.065f) / 0.110f);
            return 0f;
        }

        private void SetW(int idx, float value)
        {
            if (idx >= 0) HeadRenderer.SetBlendShapeWeight(idx, Mathf.Clamp(value, 0f, 100f));
        }

        private static void UpdateEyelidOverlay(Transform lid, Vector3 openPos, float blink01)
        {
            if (!lid) return;
            bool show = blink01 > 0.16f;
            if (lid.gameObject.activeSelf != show) lid.gameObject.SetActive(show);
            if (show)
            {
                // Kept strictly flush on the face surface (zero floating eyelids!)
                lid.localPosition = openPos + new Vector3(0f, -0.0072f * blink01, 0.0005f * blink01);
                lid.localScale = new Vector3(0.019f, 0.0018f + 0.0095f * blink01, 0.0075f);
            }
        }
    }
}
