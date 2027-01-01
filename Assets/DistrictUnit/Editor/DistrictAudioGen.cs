#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Harameya.District.Editor
{
    /// <summary>
    /// Generates clean, original, seamless WAV environmental audio assets for El-Marsa
    /// with headroom control (leaves room for dialogue and gunshots) and logs peak/RMS dBFS.
    /// </summary>
    public static class DistrictAudioGen
    {
        const int SampleRate = 22050;
        const string AudioFolder = "Assets/DistrictUnit/Audio";

        public static void GenerateAll()
        {
            Directory.CreateDirectory(AudioFolder);
            var report = new StringBuilder();
            report.AppendLine("El-Marsa Procedural Audio Report (22050 Hz Mono 16-bit PCM):");

            WriteClip(report, "rain_street", 4.0f, true, GenRainStreet);
            WriteClip(report, "rain_metal_roof", 4.0f, true, GenRainMetalRoof);
            WriteClip(report, "rain_car_roof", 4.0f, true, GenRainCarRoof);
            WriteClip(report, "train_wheels", 2.0f, true, GenTrainWheels);
            WriteClip(report, "barrier_motor", 2.2f, true, GenBarrierMotor);
            WriteClip(report, "crossing_bell", 2.0f, true, GenCrossingBell);
            WriteClip(report, "textile_loom", 2.4f, true, GenTextileLoom);
            WriteClip(report, "market_ambience", 4.0f, true, GenMarketAmbience);
            WriteClip(report, "generator_hum", 3.0f, true, GenGeneratorHum);
            WriteClip(report, "river_slap", 4.0f, true, GenRiverSlap);
            WriteClip(report, "dock_chain", 3.2f, true, GenDockChain);
            WriteClip(report, "ferry_horn", 3.4f, false, GenFerryHorn);
            WriteClip(report, "thunder_distant", 4.8f, false, GenThunder);
            WriteClip(report, "bakery_oven", 3.6f, true, GenBakeryOven);
            WriteClip(report, "workshop_clink", 4.0f, true, GenWorkshopClink);
            WriteClip(report, "ferry_idle", 3.2f, true, GenFerryIdle);
            WriteClip(report, "grocer_room", 4.0f, true, GenGrocerRoom);
            WriteClip(report, "repair_room", 4.0f, true, GenRepairRoom);
            WriteClip(report, "market_vent", 3.6f, true, GenMarketVent);
            WriteClip(report, "unloading_distant", 4.2f, true, GenUnloadingDistant);

            Directory.CreateDirectory("Logs/District");
            File.WriteAllText("Logs/District/audio_levels.txt", report.ToString());
            Debug.Log(report.ToString());
            AssetDatabase.Refresh();
        }

        static void WriteClip(StringBuilder report, string name, float seconds, bool loop, Func<float[], float[]> synth)
        {
            int n = Mathf.RoundToInt(seconds * SampleRate);
            var data = synth(new float[n]);

            // Seamless crossfade wrap for loops
            if (loop)
            {
                int fade = Mathf.Min(n / 8, SampleRate / 5);
                for (int i = 0; i < fade; i++)
                {
                    float w = i / (float)fade;
                    data[i] = data[i] * w + data[n - fade + i] * (1f - w);
                }
            }
            else
            {
                int fadeOut = Mathf.Min(n / 6, SampleRate / 3);
                for (int i = 0; i < fadeOut; i++)
                    data[n - 1 - i] *= i / (float)fadeOut;
            }

            // Normalize to safe environmental headroom (-6 dBFS max peak)
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float targetPeak = name == "ferry_horn" || name == "thunder_distant" ? 0.56f : 0.44f;
            float gain = Mathf.Min(1.25f, targetPeak / peak);
            double sumSq = 0;
            peak = 0;
            for (int i = 0; i < n; i++)
            {
                data[i] = Mathf.Clamp(data[i] * gain, -0.95f, 0.95f);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
                sumSq += data[i] * data[i];
            }
            float rms = (float)Math.Sqrt(sumSq / n);
            float peakDb = 20f * Mathf.Log10(Mathf.Max(peak, 1e-5f));
            float rmsDb = 20f * Mathf.Log10(Mathf.Max(rms, 1e-5f));

            string path = $"{AudioFolder}/{name}.wav";
            SaveWav16(path, data, SampleRate);
            report.AppendLine($"  {name,-18} len={seconds:F1}s loop={loop,-5} peak={peakDb:F1} dBFS  rms={rmsDb:F1} dBFS");
        }

        static float[] GenRainStreet(float[] d)
        {
            var rng = new System.Random(101);
            float lp = 0, hp = 0, prev = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.24f;
                hp = 0.92f * (hp + w - prev);
                prev = w;
                float mod = 0.85f + 0.15f * Mathf.Sin(i * 0.0005f);
                float drip = rng.NextDouble() > 0.9965 ? ((float)rng.NextDouble() * 0.55f) : 0f;
                d[i] = (lp * 0.42f + hp * 0.18f + drip) * mod;
            }
            return d;
        }

        static float[] GenRainMetalRoof(float[] d)
        {
            var rng = new System.Random(202);
            float lp = 0, res1 = 0, res2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.38f;
                float ping = rng.NextDouble() > 0.990 ? 0.65f : 0f;
                res1 = res1 * 0.94f + ping * Mathf.Sin(2 * Mathf.PI * 1120 * t);
                res2 = res2 * 0.92f + ping * Mathf.Sin(2 * Mathf.PI * 1840 * t);
                d[i] = lp * 0.36f + res1 * 0.45f + res2 * 0.28f;
            }
            return d;
        }

        static float[] GenRainCarRoof(float[] d)
        {
            var rng = new System.Random(303);
            float lp = 0, thud = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.09f;
                if (rng.NextDouble() > 0.994) thud = 0.55f;
                thud *= 0.985f;
                d[i] = lp * 0.46f + thud * Mathf.Sin(2 * Mathf.PI * 240 * t) * 0.38f;
            }
            return d;
        }

        static float[] GenTrainWheels(float[] d)
        {
            var rng = new System.Random(404);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.14f;
                // Classic da-dum ... da-dum rail joint rhythm
                float ph = t % 0.5f;
                float c1 = Mathf.Exp(-45f * ph);
                float c2 = ph > 0.11f ? Mathf.Exp(-45f * (ph - 0.11f)) : 0f;
                float clack = (c1 + c2 * 0.85f) * (0.65f * w + 0.5f * Mathf.Sin(2 * Mathf.PI * 145 * t));
                float rumble = Mathf.Sin(2 * Mathf.PI * 52 * t) * 0.28f + lp * 0.38f;
                d[i] = rumble + clack * 0.72f;
            }
            return d;
        }

        static float[] GenBarrierMotor(float[] d)
        {
            var rng = new System.Random(505);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float whine = Mathf.Sin(2 * Mathf.PI * 195 * t) * 0.32f + Mathf.Sin(2 * Mathf.PI * 390 * t) * 0.16f;
                float rattle = ((float)rng.NextDouble() * 2f - 1f) * 0.08f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 22 * t));
                d[i] = whine + rattle;
            }
            return d;
        }

        static float[] GenCrossingBell(float[] d)
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float hit = t % 0.5f;
                float env = Mathf.Exp(-9f * hit);
                d[i] = env * (0.48f * Mathf.Sin(2 * Mathf.PI * 840 * t) + 0.24f * Mathf.Sin(2 * Mathf.PI * 1685 * t) + 0.14f * Mathf.Sin(2 * Mathf.PI * 2390 * t));
            }
            return d;
        }

        static float[] GenTextileLoom(float[] d)
        {
            var rng = new System.Random(606);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.22f;
                float cycle = t % 0.4f;
                float clank = Mathf.Exp(-38f * cycle) * (0.55f * Mathf.Sin(2 * Mathf.PI * 310 * t) + 0.45f * w);
                float shuttle = cycle > 0.2f ? Mathf.Exp(-42f * (cycle - 0.2f)) * (0.4f * Mathf.Sin(2 * Mathf.PI * 520 * t) + 0.35f * w) : 0f;
                float hum = Mathf.Sin(2 * Mathf.PI * 64 * t) * 0.18f + lp * 0.15f;
                d[i] = hum + clank * 0.52f + shuttle * 0.44f;
            }
            return d;
        }

        static float[] GenMarketAmbience(float[] d)
        {
            var rng = new System.Random(707);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.12f;
                float murmur = lp2 * (0.65f + 0.35f * Mathf.Sin(2 * Mathf.PI * 0.9f * t) * Mathf.Cos(2 * Mathf.PI * 0.4f * t));
                float crateBump = rng.NextDouble() > 0.9992 ? 0.55f : 0f;
                d[i] = murmur * 0.7f + crateBump * lp;
            }
            return d;
        }

        static float[] GenGeneratorHum(float[] d)
        {
            var rng = new System.Random(808);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.12f;
                float chug = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 12f * t);
                d[i] = chug * (Mathf.Sin(2 * Mathf.PI * 50 * t) * 0.45f + Mathf.Sin(2 * Mathf.PI * 100 * t) * 0.25f + Mathf.Sin(2 * Mathf.PI * 150 * t) * 0.10f + lp * 0.15f);
            }
            return d;
        }

        static float[] GenRiverSlap(float[] d)
        {
            var rng = new System.Random(909);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.07f;
                float lap = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 0.55f * t + Mathf.Sin(t * 1.4f)), 2f);
                d[i] = lp * lap * 0.85f;
            }
            return d;
        }

        static float[] GenDockChain(float[] d)
        {
            var rng = new System.Random(1010);
            float ring = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float ph = t % 1.6f;
                float creak = ph < 0.35f ? Mathf.Sin(2 * Mathf.PI * (240 + ph * 110) * t) * Mathf.Sin(ph / 0.35f * Mathf.PI) * 0.22f : 0f;
                if (rng.NextDouble() > 0.9985) ring = 0.42f;
                ring *= 0.992f;
                d[i] = creak + ring * Mathf.Sin(2 * Mathf.PI * 1420 * t) * 0.35f;
            }
            return d;
        }

        static float[] GenFerryHorn(float[] d)
        {
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t * 3.5f) * Mathf.Clamp01((d.Length / (float)SampleRate - t) * 1.6f);
                float horn = Mathf.Sin(2 * Mathf.PI * 98 * t) * 0.48f
                           + Mathf.Sin(2 * Mathf.PI * 147 * t) * 0.28f
                           + Mathf.Sin(2 * Mathf.PI * 196 * t) * 0.16f
                           + Mathf.Sin(2 * Mathf.PI * 294 * t) * 0.08f;
                d[i] = horn * env;
            }
            return d;
        }

        static float[] GenThunder(float[] d)
        {
            var rng = new System.Random(1212);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / (d.Length / (float)SampleRate);
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.035f;
                lp2 += (lp - lp2) * 0.06f;
                float env = Mathf.Clamp01(t * 6f) * Mathf.Exp(-1.6f * u) * (0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 1.7f * t));
                d[i] = lp2 * env * 2.2f;
            }
            return d;
        }

        static float[] GenBakeryOven(float[] d)
        {
            var rng = new System.Random(1313);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.06f;
                float fan = 0.65f + 0.35f * Mathf.Sin(2 * Mathf.PI * 0.8f * t);
                float rumble = Mathf.Sin(2 * Mathf.PI * 58 * t) * 0.22f + Mathf.Sin(2 * Mathf.PI * 116 * t) * 0.09f;
                d[i] = (rumble + lp * 0.42f) * fan;
            }
            return d;
        }

        static float[] GenWorkshopClink(float[] d)
        {
            var rng = new System.Random(1414);
            float ring = 0, lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.14f;
                if (rng.NextDouble() > 0.9993) ring = 0.55f;
                ring *= 0.993f;
                float clink = ring * (Mathf.Sin(2 * Mathf.PI * 1280 * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 2140 * t) * 0.28f);
                d[i] = lp * 0.14f + clink * 0.55f;
            }
            return d;
        }

        static float[] GenFerryIdle(float[] d)
        {
            var rng = new System.Random(1515);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.08f;
                float chug = 0.72f + 0.28f * Mathf.Sin(2 * Mathf.PI * 7.5f * t);
                d[i] = chug * (Mathf.Sin(2 * Mathf.PI * 42 * t) * 0.44f + Mathf.Sin(2 * Mathf.PI * 84 * t) * 0.22f + lp * 0.22f);
            }
            return d;
        }

        static float[] GenGrocerRoom(float[] d)
        {
            var rng = new System.Random(1616);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.05f;
                // Quiet old upright fridge compressor + warm room tone
                float hum = Mathf.Sin(2 * Mathf.PI * 100 * t) * 0.26f
                          + Mathf.Sin(2 * Mathf.PI * 200 * t) * 0.09f
                          + Mathf.Sin(2 * Mathf.PI * 50 * t) * 0.16f;
                float air = lp * (0.48f + 0.12f * Mathf.Sin(2 * Mathf.PI * 0.35f * t));
                d[i] = hum + air;
            }
            return d;
        }

        static float[] GenRepairRoom(float[] d)
        {
            var rng = new System.Random(1717);
            float lp = 0, click = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.10f;
                // Fluorescent ballast + dusty exhaust fan + occasional quiet tool settle
                float fan = (0.76f + 0.24f * Mathf.Sin(2 * Mathf.PI * 14f * t)) * lp * 0.36f;
                float ballast = Mathf.Sin(2 * Mathf.PI * 120 * t) * 0.18f + Mathf.Sin(2 * Mathf.PI * 240 * t) * 0.06f;
                if (rng.NextDouble() > 0.9996) click = 0.42f;
                click *= 0.991f;
                d[i] = fan + ballast + click * Mathf.Sin(2 * Mathf.PI * 1480 * t) * 0.35f;
            }
            return d;
        }

        static float[] GenMarketVent(float[] d)
        {
            var rng = new System.Random(1818);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.16f;
                lp2 += (lp - lp2) * 0.22f;
                float wobble = 0.72f + 0.28f * Mathf.Sin(2 * Mathf.PI * 6.5f * t);
                float duct = Mathf.Sin(2 * Mathf.PI * 78 * t) * 0.18f + Mathf.Sin(2 * Mathf.PI * 156 * t) * 0.07f;
                d[i] = (lp2 * 0.62f + duct) * wobble;
            }
            return d;
        }

        static float[] GenUnloadingDistant(float[] d)
        {
            var rng = new System.Random(1919);
            float lp = 0, thud = 0, rattle = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.09f;
                // Distant wood crate thump & rolling cart squeak/rattle (non-doubling with Action cues)
                float ph = t % 2.1f;
                if (ph < 0.002f) thud = 0.62f;
                thud *= 0.996f;
                if (rng.NextDouble() > 0.9994) rattle = 0.38f;
                rattle *= 0.994f;
                float roll = (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 1.4f * t)) * lp * 0.24f;
                d[i] = roll + thud * Mathf.Sin(2 * Mathf.PI * 92 * t) * 0.45f + rattle * (lp * 0.5f + Mathf.Sin(2 * Mathf.PI * 680 * t) * 0.2f);
            }
            return d;
        }

        static void SaveWav16(string path, float[] samples, int sampleRate)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            int subchunk2 = samples.Length * 2;
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + subchunk2);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(subchunk2);
            for (int i = 0; i < samples.Length; i++)
                bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
        }
    }
}
#endif
