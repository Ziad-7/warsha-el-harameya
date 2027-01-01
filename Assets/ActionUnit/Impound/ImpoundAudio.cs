using System.Collections.Generic;
using UnityEngine;

namespace Harameya.Gameplay.Impound
{
    public sealed partial class ImpoundYardController
    {
        enum YardSound
        {
            Step,
            GateMotor,
            RearLatch,
            CompartmentClick,
            WrongBuzz,
            TapeFound,
            WrenchClank,
            EngineRev,
            PaperRustle,
            TaxiEngine
        }

        readonly Dictionary<YardSound, AudioClip> yardClips = new();
        readonly AudioSource[] yardSfxPool = new AudioSource[10];
        AudioSource taxiEngineSrc;
        int yardSfxIdx;
        float footstepAccum;
        public int YardAudioClipsBaked => yardClips.Count;

        void InitYardAudio()
        {
            DisposeYardAudio();
            foreach (YardSound s in System.Enum.GetValues(typeof(YardSound)))
                yardClips[s] = BakeYardClip(s);

            var audioRoot = new GameObject("ImpoundAudioPool").transform;
            audioRoot.SetParent(yardRoot, false);
            for (int i = 0; i < yardSfxPool.Length; i++)
            {
                var src = new GameObject("Sfx_" + i).AddComponent<AudioSource>();
                src.transform.SetParent(audioRoot, false);
                src.playOnAwake = false;
                src.spatialBlend = .85f;
                src.minDistance = 3f;
                src.maxDistance = 42f;
                src.dopplerLevel = 0f;
                yardSfxPool[i] = src;
            }

            taxiEngineSrc = new GameObject("TaxiEngineLoop").AddComponent<AudioSource>();
            taxiEngineSrc.transform.SetParent(audioRoot, false);
            taxiEngineSrc.clip = yardClips[YardSound.TaxiEngine];
            taxiEngineSrc.loop = true;
            taxiEngineSrc.playOnAwake = false;
            taxiEngineSrc.spatialBlend = .5f;
            taxiEngineSrc.volume = 0f;
        }

        static AudioClip BakeYardClip(YardSound kind)
        {
            const int rate = 22050;
            float dur = kind switch
            {
                YardSound.TaxiEngine => 1.0f,
                YardSound.EngineRev => 1.35f,
                YardSound.GateMotor => 1.10f,
                YardSound.TapeFound => 0.65f,
                YardSound.WrongBuzz => 0.55f,
                _ => 0.28f
            };
            var data = new float[(int)(rate * dur)];
            var rng = new System.Random(2006 + (int)kind * 97);
            float low = 0f, phase = 0f;

            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = t / dur;
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * .18f;
                float s = 0f;
                switch (kind)
                {
                    case YardSound.Step:
                        s = (low * 1.1f + .25f * white) * Mathf.Exp(-14f * u);
                        break;
                    case YardSound.GateMotor:
                        phase += 2f * Mathf.PI * 64f / rate;
                        s = (.38f * Mathf.Sin(phase) + .26f * Mathf.Sin(phase * 2.5f) + .35f * low) * Mathf.Sin(u * Mathf.PI);
                        break;
                    case YardSound.RearLatch:
                    case YardSound.CompartmentClick:
                        phase += 2f * Mathf.PI * (kind == YardSound.RearLatch ? 540f : 980f) / rate;
                        s = (.55f * Mathf.Sin(phase) + .45f * white) * Mathf.Exp(-18f * u);
                        break;
                    case YardSound.WrongBuzz:
                        // Metallic latch jam + short watchman whistle!
                        float f = u < .35f ? 140f : 2150f;
                        phase += 2f * Mathf.PI * f / rate;
                        s = .52f * Mathf.Sin(phase) * (u < .35f ? Mathf.Exp(-6f * u) : Mathf.Sin((u - .35f) / .65f * Mathf.PI));
                        break;
                    case YardSound.TapeFound:
                        float note = u < .4f ? 520f : 780f;
                        phase += 2f * Mathf.PI * note / rate;
                        s = .45f * (Mathf.Sin(phase) + .3f * Mathf.Sin(phase * 2f)) * Mathf.Exp(-3.5f * u);
                        break;
                    case YardSound.WrenchClank:
                        phase += 2f * Mathf.PI * 1420f / rate;
                        s = (.62f * Mathf.Sin(phase) + .30f * Mathf.Sin(phase * 1.63f)) * Mathf.Exp(-10f * u);
                        break;
                    case YardSound.EngineRev:
                        float revHz = 48f + 95f * Mathf.Sin(u * Mathf.PI);
                        phase += 2f * Mathf.PI * revHz / rate;
                        s = (.48f * Mathf.Sin(phase) + .28f * Mathf.Sin(phase * 2f) + .32f * low) * Mathf.Sin(u * Mathf.PI);
                        break;
                    case YardSound.PaperRustle:
                        s = (white * .48f + low * .35f) * Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-3f * u);
                        break;
                    case YardSound.TaxiEngine:
                        phase += 2f * Mathf.PI * 52f / rate;
                        s = .40f * Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2f) + .16f * low;
                        break;
                }
                data[i] = Mathf.Clamp(s, -.92f, .92f);
            }

            var clip = AudioClip.Create("Impound_" + kind, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void PlayYardSfx(YardSound kind, Vector3 at, float volume = .42f)
        {
            if (!yardClips.TryGetValue(kind, out var clip) || !clip) return;
            var src = yardSfxPool[yardSfxIdx++ % yardSfxPool.Length];
            if (!src) return;
            src.transform.position = at;
            src.clip = clip;
            src.pitch = Random.Range(.93f, 1.07f);
            src.volume = volume;
            src.Play();
        }

        void UpdateTaxiEngineAudio()
        {
            if (!taxiEngineSrc) return;
            if (drivingTaxi && drivenCandidate != null && outcome == ImpoundOutcome.None)
            {
                taxiEngineSrc.transform.position = drivenCandidate.Root.position;
                float spd = Mathf.Abs(drivenCandidate.Speed);
                taxiEngineSrc.pitch = .78f + Mathf.Clamp01(spd / 12f) * .85f;
                taxiEngineSrc.volume = .22f + Mathf.Clamp01(spd / 12f) * .18f;
                if (!taxiEngineSrc.isPlaying) taxiEngineSrc.Play();
            }
            else if (taxiEngineSrc.isPlaying)
            {
                taxiEngineSrc.Stop();
            }
        }

        void DisposeYardAudio()
        {
            if (taxiEngineSrc) taxiEngineSrc.Stop();
            for (int i = 0; i < yardSfxPool.Length; i++)
            {
                if (yardSfxPool[i]) yardSfxPool[i].Stop();
                yardSfxPool[i] = null;
            }
            taxiEngineSrc = null;
            foreach (var c in yardClips.Values) if (c) DestroyImmediate(c);
            yardClips.Clear();
        }
    }
}
