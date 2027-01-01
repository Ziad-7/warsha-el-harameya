using System.Collections.Generic;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Mouth timing from a caption. Used whenever a line has text but no recording, and to shape the mouth under a loudness envelope.
    /// Arabic and Latin letters map to the sounds people can actually see: closed lips, rounded, spread and open.
    /// </summary>
    public sealed class CastLips
    {
        struct Key { public float T, Jaw, Wide, Round, Shut; }
        readonly List<Key> _keys = new();
        public float Length { get; private set; }

        /// <param name="seconds">Duration of the caption; zero estimates it from the text.</param>
        public void Load(string text, float seconds)
        {
            _keys.Clear(); Length = 0; if (string.IsNullOrWhiteSpace(text)) return;
            float t = .06f; _keys.Add(default);
            void Add(float jaw, float wide, float round, float shut, float len) { _keys.Add(new Key { T = t + len * .45f, Jaw = jaw, Wide = wide, Round = round, Shut = shut }); t += len; }
            foreach (char raw in text)
            {
                char c = char.ToLowerInvariant(raw);
                if ("مبbmp".IndexOf(c) >= 0) Add(2, 0, 0, 62, .085f);
                else if ("فfv".IndexOf(c) >= 0) Add(6, 8, 0, 34, .085f);
                else if ("وؤouw".IndexOf(c) >= 0) Add(20, 0, 52, 0, .125f);
                else if ("اأإآىعحهaخغق".IndexOf(c) >= 0) Add(38, 12, 0, 0, .125f);
                else if ("يئeiy".IndexOf(c) >= 0) Add(16, 34, 0, 0, .115f);
                else if ("شجچشj".IndexOf(c) >= 0) Add(12, 4, 26, 0, .095f);
                else if (c is ' ' or '\u00a0') Add(7, 2, 0, 0, .055f);
                else if (".,،؛:!?؟…-—".IndexOf(c) >= 0) { Add(0, 0, 0, 14, .24f); }
                else if (char.IsLetterOrDigit(c)) Add(15, 12, 0, 0, .070f);
            }
            _keys.Add(new Key { T = t + .05f }); float k = seconds > .2f ? seconds / (t + .05f) : 1;
            for (int i = 0; i < _keys.Count; i++) { var q = _keys[i]; q.T *= k; _keys[i] = q; }
            Length = _keys[^1].T;
        }

        public bool Sample(float t, out float jaw, out float wide, out float round, out float shut)
        {
            jaw = wide = round = shut = 0; if (_keys.Count < 2 || t < 0 || t > Length) return false;
            int lo = 0, hi = _keys.Count - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (_keys[m].T <= t) lo = m; else hi = m; }
            var a = _keys[lo]; var b = _keys[hi]; float u = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.T, b.T, t));
            jaw = Mathf.Lerp(a.Jaw, b.Jaw, u); wide = Mathf.Lerp(a.Wide, b.Wide, u); round = Mathf.Lerp(a.Round, b.Round, u); shut = Mathf.Lerp(a.Shut, b.Shut, u); return true;
        }
    }
}
