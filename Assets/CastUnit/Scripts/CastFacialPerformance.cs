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

    /// <summary>
    /// Localized facial expression, asynchronous blinking, subtle eyelid shells, and restrained
    /// Egyptian Arabic dialogue lip-sync driven deterministically from absolute time.
    /// Operates purely on localized anatomical BlendShapes (JawOpen, MouthWide, MouthPucker,
    /// MouthFrown, BrowUp, BrowFurrow, BlinkL, BlinkR, Squint, Shout) with protected hair & eye regions.
    /// Never scales the whole head to imitate speech.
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
        private int _iBrowUp = -1, _iBrowFur = -1, _iBlinkL = -1, _iBlinkR = -1, _iSquint = -1, _iShout = -1;
        private bool _cached;

        private Vector3 _eyelidLOpenPos;
        private Vector3 _eyelidROpenPos;

        public void Initialize(SkinnedMeshRenderer headRenderer, float eyeLocalY, float eyeLocalZ, float eyeHalfSep, Color skinColor, Material eyelidMat, float blinkPeriod, float blinkPhase, float speechSeed)
        {
            HeadRenderer = headRenderer;
            BlinkPeriod = blinkPeriod;
            BlinkPhase = blinkPhase;
            SpeechSeed = speechSeed;
            CacheIndices();

            // Create subtle 3D upper-eyelid overlays tucked just above the eyes so blinks read crisply in close-up
            EyelidL = BuildEyelid("EyelidL", headRenderer.transform, new Vector3(-eyeHalfSep, eyeLocalY + 0.008f, eyeLocalZ - 0.002f), eyelidMat);
            EyelidR = BuildEyelid("EyelidR", headRenderer.transform, new Vector3(eyeHalfSep, eyeLocalY + 0.008f, eyeLocalZ - 0.002f), eyelidMat);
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
            go.transform.localScale = new Vector3(0.022f, 0.001f, 0.012f);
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
            _cached = true;
        }

        /// <summary>
        /// Deterministic absolute-time evaluation of emotion, speech articulation, and asynchronous blink.
        /// </summary>
        public void EvaluateAt(float absTime, FacialEmotion emotion, float emotionWeight, float speechIntensity = 0f, bool shouting = false, float extraBlink = 0f)
        {
            if (!_cached) CacheIndices();
            if (!HeadRenderer || !HeadRenderer.sharedMesh) return;

            float jaw = 0f, wide = 0f, puck = 0f, frown = 0f;
            float browUp = 0f, browFur = 0f, squint = 0f, shout = 0f;

            // 1. Base 11-emotion facial posture weights (0..100 scale)
            float w = Mathf.Clamp01(emotionWeight);
            switch (emotion)
            {
                case FacialEmotion.Fear:
                    browUp = 78f * w; browFur = 22f * w; jaw = 18f * w; frown = 48f * w;
                    break;
                case FacialEmotion.Anger:
                    browFur = 90f * w; squint = 42f * w; frown = 65f * w; jaw = 12f * w;
                    break;
                case FacialEmotion.Confusion:
                    browUp = 48f * w; browFur = 45f * w; frown = 26f * w; puck = 18f * w;
                    break;
                case FacialEmotion.Suspicion:
                    browFur = 62f * w; squint = 65f * w; frown = 32f * w;
                    break;
                case FacialEmotion.Surprise:
                    browUp = 92f * w; jaw = 32f * w; puck = 22f * w;
                    break;
                case FacialEmotion.Frustration:
                    browFur = 74f * w; squint = 34f * w; frown = 72f * w;
                    break;
                case FacialEmotion.Sadness:
                    browUp = 36f * w; browFur = 38f * w; frown = 68f * w;
                    break;
                case FacialEmotion.Confidence:
                    wide = 38f * w; squint = 18f * w;
                    break;
                case FacialEmotion.Humor:
                    wide = 74f * w; squint = 32f * w; browUp = 22f * w;
                    break;
                case FacialEmotion.Nervousness:
                    browUp = 32f * w; browFur = 28f * w; frown = 34f * w; squint = 16f * w;
                    break;
                default:
                    // Alive micro-expression breathing even when neutral
                    browUp = (Mathf.Sin(absTime * 0.7f + BlinkPhase) * 0.5f + 0.5f) * 6f;
                    break;
            }

            // 2. Restrained Egyptian Arabic dialogue syllable cadence (localized jaw + lips only!)
            if (speechIntensity > 0.01f)
            {
                float s = Mathf.Clamp01(speechIntensity);
                float t = absTime + SpeechSeed * 1.37f;
                // Multi-harmonic syllable envelope (~4.2 syllables/sec natural Cairo speech cadence)
                float syl1 = Mathf.Max(0f, Mathf.Sin(t * 14.5f) * 0.55f + Mathf.Sin(t * 23.2f) * 0.30f + Mathf.Sin(t * 6.8f) * 0.25f);
                float vowelO = Mathf.Max(0f, Mathf.Sin(t * 9.3f + 1.1f));
                float vowelE = Mathf.Max(0f, Mathf.Cos(t * 11.7f + 0.4f));

                if (shouting)
                {
                    shout = Mathf.Clamp(shout + (34f + 36f * syl1) * s, 0f, 82f);
                    jaw = Mathf.Clamp(jaw + (22f + 30f * syl1) * s, 0f, 75f);
                    browFur = Mathf.Clamp(browFur + 35f * s, 0f, 100f);
                    wide = Mathf.Clamp(wide + 24f * vowelE * s, 0f, 85f);
                }
                else
                {
                    // Restrained conversational lip & jaw articulation (never cartoony!)
                    jaw = Mathf.Clamp(jaw + (12f + 46f * syl1) * s, 0f, 88f);
                    puck = Mathf.Clamp(puck + 36f * vowelO * s, 0f, 85f);
                    wide = Mathf.Clamp(wide + 30f * vowelE * s, 0f, 85f);
                }
            }

            // 3. Asynchronous natural blinking (fast close ~0.07s, slightly slower open ~0.11s)
            float cycle = Mathf.Repeat(absTime + BlinkPhase, Mathf.Max(BlinkPeriod, 1.5f));
            float blink = 0f;
            if (cycle < 0.07f) blink = cycle / 0.07f;
            else if (cycle < 0.18f) blink = 1f - ((cycle - 0.07f) / 0.11f);
            blink = Mathf.Clamp01(Mathf.Max(blink, extraBlink));

            SetW(_iJaw, jaw);
            SetW(_iWide, wide);
            SetW(_iPuck, puck);
            SetW(_iFrown, frown);
            SetW(_iBrowUp, browUp);
            SetW(_iBrowFur, browFur);
            SetW(_iBlinkL, blink * 100f);
            SetW(_iBlinkR, blink * 100f);
            SetW(_iSquint, squint);
            SetW(_iShout, shout);

            UpdateEyelidOverlay(EyelidL, _eyelidLOpenPos, blink);
            UpdateEyelidOverlay(EyelidR, _eyelidROpenPos, blink);
        }

        private void SetW(int idx, float value)
        {
            if (idx >= 0) HeadRenderer.SetBlendShapeWeight(idx, Mathf.Clamp(value, 0f, 100f));
        }

        private static void UpdateEyelidOverlay(Transform lid, Vector3 openPos, float blink01)
        {
            if (!lid) return;
            bool show = blink01 > 0.12f;
            if (lid.gameObject.activeSelf != show) lid.gameObject.SetActive(show);
            if (show)
            {
                lid.localPosition = openPos + new Vector3(0f, -0.0085f * blink01, 0.002f * blink01);
                lid.localScale = new Vector3(0.022f, 0.002f + 0.012f * blink01, 0.012f);
            }
        }
    }
}

