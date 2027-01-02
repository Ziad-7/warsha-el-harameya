using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        enum Cue { Step, Steel, Wood, Mud, Pistol, Carbine, Pump, Bolt, Door, Engine, Tire, Radio, Breath, Asphalt, Wiper, Gear, Ring, Horn, Glass, Splash, Snip, Shutter, Smoke, Siren, Body, Whiz, Case, Shell, Rack, MagOut, MagIn, ShellIn, Dry }
        readonly Dictionary<Cue, AudioClip> samples = new();
        readonly List<Material> materials = new();
        readonly List<Texture2D> generatedTextures = new();
        readonly Dictionary<Color, Material> paint = new();
        readonly AudioSource[] pool = new AudioSource[24];
        readonly Transform[] glassShards = new Transform[48];
        readonly Vector3[] shardVel = new Vector3[48];
        readonly float[] shardLife = new float[48];
        int nextShard;
        public int BrokenGlassPanesCount { get; private set; }
        public int SurfaceImpactsCount { get; private set; }
        AudioSource motor, tires;
        int voice;
        string caption;
        float captionUntil, breath;
        bool muted;

        // Short deterministic foley layers. Resonances and noise envelopes are baked once per mission.
        AudioClip Bake(Cue cue)
        {
            const int rate = 24000;
            float[] tones = { 90, 760, 168, 54, 87, 124, 61, 1350, 70, 48, 270, 620, 203, 119, 470, 690, 1820, 392, 2450, 310, 1640, 1120, 520, 780, 82, 2200, 4100, 1150, 610, 900, 700, 660, 1500 };
            float hz = tones[(int)cue];
            bool loop = cue == Cue.Engine || cue == Cue.Tire;
            bool shot = cue >= Cue.Pistol && cue <= Cue.Pump;
            float length = loop ? 1 : shot ? .82f : cue == Cue.Radio ? 1.55f : cue == Cue.Siren ? 1.2f : cue == Cue.Smoke ? .95f : cue == Cue.Breath ? .71f : cue == Cue.Glass ? .55f : .32f;
            var data = new float[(int)(rate * length)];
            var rng = new System.Random(123 + (int)cue);
            float low = 0, phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = t / length;
                float white = (float)rng.NextDouble() * 2 - 1;
                low += (white - low) * (cue == Cue.Mud || cue == Cue.Splash ? .08f : .21f);
                phase += 2 * Mathf.PI * hz / rate * (shot ? 1 + 2 * Mathf.Exp(-60 * t) : 1);
                float tone = Mathf.Sin(phase) + .36f * Mathf.Sin(phase * 2);
                float env = Mathf.Exp(-6 * u) * Mathf.Min(1, 120 * u);
                float sample = env * (.43f * tone + low);
                if (shot) sample = env * (.66f * tone + 1.9f * low + white * Mathf.Exp(-50 * t)) +
                    .22f * low * Mathf.Exp(-3 * u);
                if (cue == Cue.Horn) sample = (.38f * tone + .29f * Mathf.Sin(phase * 1.24f) + .14f * Mathf.Sin(phase * 2)) * Mathf.Sin(u * Mathf.PI);
                if (cue == Cue.Ring) sample = .62f * Mathf.Sin(phase * (1 - u * .21f)) * env;
                if (cue == Cue.Engine) sample = .37f * tone + .15f * low + .15f * Mathf.Sin(phase * 4);
                if (cue == Cue.Tire) sample = .6f * low + .09f * white;
                if (cue == Cue.Asphalt) sample = (.28f * tone + low + .34f * white) * env;
                if (cue == Cue.Wiper || cue == Cue.Breath) sample = low * Mathf.Sin(u * Mathf.PI);
                if (cue == Cue.Radio) sample = (.25f * white + .19f * tone) * (.5f + .45f * Mathf.Sin(24 * t)) * Mathf.Sin(u * Mathf.PI);
                if (cue == Cue.Bolt || cue == Cue.Gear || cue == Cue.Shutter) sample = (white + .3f * tone) * Mathf.Exp(-65 * (t % .14f));
                if (cue == Cue.Glass) sample = (.55f * white + .45f * Mathf.Sin(phase * 1.7f) * Mathf.Sin(phase * 0.63f)) * Mathf.Exp(-5.5f * u);
                if (cue == Cue.Splash) sample = (low * 1.4f + .35f * white * Mathf.Sin(u * Mathf.PI)) * Mathf.Exp(-3.5f * u);
                if (cue == Cue.Snip) sample = (.7f * white + .5f * Mathf.Sin(phase * 1.4f)) * Mathf.Exp(-24 * u);
                if (cue == Cue.Smoke) sample = (.62f * white + .35f * low) * Mathf.Sin(u * Mathf.PI);
                if (cue == Cue.Siren)
                {
                    float pitchHi = (u < .5f) ? 1.0f : 0.78f;
                    sample = .48f * Mathf.Sin(2 * Mathf.PI * hz * pitchHi * t) * Mathf.Sin(u * Mathf.PI);
                }
                data[i] = Mathf.Clamp(sample, -.94f, .94f);
            }
            var clip = AudioClip.Create(cue.ToString(), data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioSource Emitter(Transform parent)
        {
            var source = Node("Emitter", parent).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.minDistance = 4;
            source.maxDistance = 110;
            source.dopplerLevel = 0;
            source.gameObject.AddComponent<AudioLowPassFilter>();
            return source;
        }

        void InitEffects()
        {
            LoadRecordings();
            foreach (Cue c in System.Enum.GetValues(typeof(Cue))) if (!recorded.ContainsKey(c)) samples[c] = Bake(c);
            for (int i = 0; i < pool.Length; i++) pool[i] = Emitter(transform);
            motor = Emitter(transform);
            tires = Emitter(transform);
            motor.clip = samples[Cue.Engine];
            tires.clip = samples[Cue.Tire];
            tires.loop = motor.loop = true;
            // Bounded pool of 48 breakable glass / splash fragments
            Color shardCol = new(.76f, .88f, .92f);
            for (int i = 0; i < glassShards.Length; i++)
            {
                glassShards[i] = Piece(transform, "GlassShard_" + i, zero, new(.055f, .012f, .075f), shardCol, .25f, .90f);
                glassShards[i].gameObject.SetActive(false);
            }
        }

        void Sound(Cue cue, Vector3 at, float volume = .36f, string hint = null)
        {
            var a = pool[voice++ % pool.Length];
            a.transform.position = at;
            a.clip = recorded.TryGetValue(cue, out var takes) ? takes[Random.Range(0, takes.Length)] : samples[cue];
            a.pitch = cue is Cue.Pistol or Cue.Carbine or Cue.Pump ? Random.Range(.97f, 1.03f) : Random.Range(.91f, 1.07f);
            var delta = at - cam.transform.position;
            bool muffled = delta.magnitude > 3 && Physics.Raycast(cam.transform.position, delta, out _, delta.magnitude - .7f, Mask, Solid);
            // Realistic car-door attenuation when seated inside a closed cabin
            float cutoff = muffled ? 1050 : (Seated && !external) ? 1650 : Mathf.Lerp(17000, 2500, delta.magnitude / 85);
            a.GetComponent<AudioLowPassFilter>().cutoffFrequency = cutoff;
            a.volume = volume * (muffled ? .44f : (Seated && !external && delta.magnitude > 2.2f ? .68f : 1f));
            a.Play();
            if (hint == null) return;
            float side = Dot(cam.transform.right, delta.normalized);
            caption = hint + (side < -.4f ? "   <" : side > .4f ? "   >" : "");
            captionUntil = clock + 2.2f;
        }

        static Cue Surface(Transform t)
        {
            for (; t; t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("Glass_") || n.StartsWith("Window_") || n.Contains("Windshield")) return Cue.Glass;
                if (n.StartsWith("Water_") || n.StartsWith("Sea_") || n.StartsWith("Canal_") || n.Contains("HarborWater")) return Cue.Splash;
                if (n.StartsWith("Steel_") || n.StartsWith("Metal_") || n.StartsWith("Pry_") || n.Contains("Gate")) return Cue.Steel;
                if (n.StartsWith("Mud_")) return Cue.Mud;
                if (n.StartsWith("Wood_") || n.Contains("Crate") || n.Contains("Stall")) return Cue.Wood;
                if (n.StartsWith("Asphalt_") || n.StartsWith("Brick_") || n.StartsWith("Concrete_")) return Cue.Asphalt;
            }
            return Cue.Step;
        }

        /// <summary>
        /// Unified 6-surface impact handler (Metal, Glass, Brick, Wood, Vehicle body, Water)
        /// plus bounded pooled breakable glass fragments for designated Glass_/Window_ panes.
        /// </summary>
        void HandleSurfaceImpact(RaycastHit hit, Vector3 dir, int damage, int attackerSlot)
        {
            SurfaceImpactsCount++;
            Hit(hit, damage);
            if (IsPerson(hit.collider.transform)) { Arrive(Target.Body, hit.point, hit.normal); return; }

            // Check vehicle body impact
            foreach (var v in fleet)
            {
                if (v.root && hit.collider.transform.IsChildOf(v.root))
                {
                    v.integrity = Mathf.Max(0f, v.integrity - damage * .32f);
                    Arrive(Target.Car, hit.point, hit.normal);
                    return;
                }
            }

            var surf = Surface(hit.collider.transform);
            if (surf == Cue.Glass)
            {
                BreakGlassPane(hit.collider, hit.point, dir);
                return;
            }

            Arrive(surf switch { Cue.Splash => Target.Water, Cue.Steel => Target.Steel, Cue.Wood => Target.Wood, _ => Target.Ground }, hit.point, hit.normal, surf == Cue.Step ? Cue.Asphalt : surf);
            if (surf == Cue.Steel && Mathf.Abs(Dot(hit.normal, dir.normalized)) < .52f)
                Sound(Cue.Ring, hit.point, .29f, "Ricochet");
        }

        void BreakGlassPane(Collider col, Vector3 at, Vector3 dir)
        {
            if (col && (col.name.StartsWith("Glass_") || col.name.StartsWith("Window_")))
            {
                col.enabled = false;
                var rend = col.GetComponent<Renderer>();
                if (rend) rend.enabled = false;
                BrokenGlassPanesCount++;
            }
            Sound(Cue.Glass, at, .58f, "Glass shattered");
            Disturb(at, 20f, false, false);
            for (int i = 0; i < 12; i++)
            {
                int idx = nextShard++ % glassShards.Length;
                if (!glassShards[idx]) continue;
                glassShards[idx].SetPositionAndRotation(at + Random.insideUnitSphere * .16f, Random.rotation);
                glassShards[idx].gameObject.SetActive(true);
                shardVel[idx] = (dir.normalized * 2.2f + Random.insideUnitSphere * 2.4f + up * 1.4f);
                shardLife[idx] = Random.Range(.65f, 1.35f);
            }
        }

        void SpawnImpactBurst(Vector3 at, Vector3 normal, int count, float speed, bool upwardSpray)
        {
            for (int j = 0; j < count; j++)
            {
                int n = nextImpact++ % flecks.Length;
                if (!flecks[n]) continue;
                flecks[n].position = at;
                flecks[n].gameObject.SetActive(true);
                debris[n] = (normal + Random.insideUnitSphere * (upwardSpray ? .55f : 1f)) * speed;
                lifetime[n] = upwardSpray ? .38f : .26f;
            }
        }

        void TickGlassShards()
        {
            for (int i = 0; i < glassShards.Length; i++)
            {
                if (shardLife[i] <= 0 || !glassShards[i]) continue;
                shardVel[i] += down * (dt * 12f);
                glassShards[i].position += shardVel[i] * dt;
                glassShards[i].Rotate(new Vector3(240, 180, 120) * dt);
                if ((shardLife[i] -= dt) <= 0) glassShards[i].gameObject.SetActive(false);
            }
        }

        partial void Footfall(bool run, bool low, bool land)
        {
            var p = player.position + up * .08f;
            if (Physics.Raycast(p, down, out var h, .64f, Mask, Solid))
                Sound(Surface(h.transform), p, land ? .47f : low ? .085f : .21f);
            if (run || land) FilmLink.Send("Noise", p);
            if (run && clock > breath) { Sound(Cue.Breath, p, .23f); breath = clock + 1.2f; }
        }

        partial void PauseAudio(bool pause)
        {
            if (muted == pause) return;
            muted = pause;
            foreach (var v in fleet) if (v.engine) { if (pause) v.engine.Pause(); else v.engine.UnPause(); }
            foreach (var a in pool) if (pause) a.Pause(); else a.UnPause();
            if (pause) { motor.Pause(); tires.Pause(); }
            else { motor.UnPause(); tires.UnPause(); }
        }

        partial void StopEffects()
        {
            foreach (var a in pool) if (a) a.Stop();
            foreach (var v in fleet) if (v.engine) v.engine.Stop();
            if (motor) motor.Stop();
            if (tires) tires.Stop();
        }

        partial void DisposeEffects()
        {
            foreach (var c in samples.Values) Destroy(c);
            foreach (var m in materials) Destroy(m);
            foreach (var t in generatedTextures) Destroy(t);
            generatedTextures.Clear();
        }

        Material GetWeatheredMat(Color color, float metallic = 0.08f, float smoothness = 0.28f)
        {
            // Quantize color slightly to keep shared material count compact
            Color key = new(Mathf.Round(color.r * 50) / 50f, Mathf.Round(color.g * 50) / 50f, Mathf.Round(color.b * 50) / 50f, Mathf.Round(metallic * 10) / 10f);
            if (paint.TryGetValue(key, out var mat)) return mat;

            // Hand-painted 2006 micro-wear texture (chipped paint, brushed metal/wood grain)
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(Mathf.Abs(key.GetHashCode()));
            var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
            {
                float rowGrain = ((float)rng.NextDouble() - .5f) * .07f;
                for (int x = 0; x < 64; x++)
                {
                    float n = ((float)rng.NextDouble() - .5f) * .09f + rowGrain;
                    bool edgeWear = (x < 3 || x > 60 || y < 3 || y > 60) && rng.NextDouble() > .55;
                    float wear = edgeWear ? .14f : n;
                    float r = Mathf.Clamp01(color.r + wear);
                    float g = Mathf.Clamp01(color.g + wear);
                    float b = Mathf.Clamp01(color.b + wear);
                    px[y * 64 + x] = new Color(r, g, b, 1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            generatedTextures.Add(tex);

            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", tex);
            mat.color = Color.white;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            paint[key] = mat;
            materials.Add(mat);
            return mat;
        }

        Transform Piece(Transform root, string id, Vector3 p, Vector3 size, Color color, float metallic = 0.08f, float smoothness = 0.28f)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = id;
            cube.transform.SetParent(root, false);
            cube.transform.localPosition = p;
            cube.transform.localScale = size;
            var box = cube.GetComponent<Collider>();
            box.enabled = false;
            Destroy(box);
            cube.GetComponent<Renderer>().sharedMaterial = GetWeatheredMat(color, metallic, smoothness);
            return cube.transform;
        }

        Transform PieceCyl(Transform root, string id, Vector3 p, Vector3 size, Color color, Quaternion rot, float metallic = 0.15f, float smoothness = 0.35f)
        {
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = id;
            cyl.transform.SetParent(root, false);
            cyl.transform.localPosition = p;
            cyl.transform.localRotation = rot;
            cyl.transform.localScale = size;
            var col = cyl.GetComponent<Collider>();
            col.enabled = false;
            Destroy(col);
            cyl.GetComponent<Renderer>().sharedMaterial = GetWeatheredMat(color, metallic, smoothness);
            return cyl.transform;
        }
    }
}
