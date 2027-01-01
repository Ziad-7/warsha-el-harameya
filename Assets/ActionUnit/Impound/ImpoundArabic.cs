using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Harameya.Gameplay.Impound
{
    /// <summary>
    /// Self-contained Egyptian Arabic contextual letter shaper + RTL visual re-orderer for Unity IMGUI
    /// and crisp procedural 2006 municipal yard textures (chalk numbers, Cairo plates, stamped ledger, tow photo, greasy note).
    /// Zero external dependencies; renders joined Arabic cleanly on Windows Tahoma / Segoe UI.
    /// </summary>
    public static class ImpoundArabic
    {
        // Isolated, Final, Initial, Medial forms (Unicode Arabic Presentation Forms-B)
        static readonly Dictionary<char, char[]> Forms = new()
        {
            ['\u0621'] = new[] { '\uFE80', '\uFE80', '\uFE80', '\uFE80' }, // Hamza
            ['\u0622'] = new[] { '\uFE81', '\uFE82', '\uFE81', '\uFE82' }, // Alef Madda
            ['\u0623'] = new[] { '\uFE83', '\uFE84', '\uFE83', '\uFE84' }, // Alef Hamza Above
            ['\u0624'] = new[] { '\uFE85', '\uFE86', '\uFE85', '\uFE86' }, // Waw Hamza
            ['\u0625'] = new[] { '\uFE87', '\uFE88', '\uFE87', '\uFE88' }, // Alef Hamza Below
            ['\u0626'] = new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' }, // Yeh Hamza
            ['\u0627'] = new[] { '\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E' }, // Alef
            ['\u0628'] = new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' }, // Beh
            ['\u0629'] = new[] { '\uFE93', '\uFE94', '\uFE93', '\uFE94' }, // Teh Marbuta
            ['\u062A'] = new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' }, // Teh
            ['\u062B'] = new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' }, // Theh
            ['\u062C'] = new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' }, // Jeem
            ['\u062D'] = new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' }, // Hah
            ['\u062E'] = new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' }, // Khah
            ['\u062F'] = new[] { '\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA' }, // Dal
            ['\u0630'] = new[] { '\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC' }, // Thal
            ['\u0631'] = new[] { '\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE' }, // Reh
            ['\u0632'] = new[] { '\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0' }, // Zain
            ['\u0633'] = new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' }, // Seen
            ['\u0634'] = new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' }, // Sheen
            ['\u0635'] = new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' }, // Sad
            ['\u0636'] = new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' }, // Dad
            ['\u0637'] = new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' }, // Tah
            ['\u0638'] = new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' }, // Zah
            ['\u0639'] = new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' }, // Ain
            ['\u063A'] = new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' }, // Ghain
            ['\u0641'] = new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' }, // Feh
            ['\u0642'] = new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' }, // Qaf
            ['\u0643'] = new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' }, // Kaf
            ['\u0644'] = new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' }, // Lam
            ['\u0645'] = new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' }, // Meem
            ['\u0646'] = new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' }, // Noon
            ['\u0647'] = new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' }, // Heh
            ['\u0648'] = new[] { '\uFEED', '\uFEEE', '\uFEED', '\uFEEE' }, // Waw
            ['\u0649'] = new[] { '\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0' }, // Alef Maksura
            ['\u064A'] = new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' }  // Yeh
        };

        static bool JoinsAfter(char c) => Forms.TryGetValue(c, out var f) && f[2] != f[0];
        static bool IsArabicLetter(char c) => Forms.ContainsKey(c);

        public static string ToArabicDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= '0' && c <= '9' ? (char)('\u0660' + (c - '0')) : c);
            return sb.ToString();
        }

        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            var shaped = new List<char>(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (!IsArabicLetter(c)) { shaped.Add(c); continue; }

                bool prevJoins = i > 0 && JoinsAfter(input[i - 1]);
                // Lam-Alef ligatures
                if (c == '\u0644' && i + 1 < input.Length)
                {
                    char next = input[i + 1];
                    char lig = next switch
                    {
                        '\u0622' => prevJoins ? '\uFEF6' : '\uFEF5',
                        '\u0623' => prevJoins ? '\uFEF8' : '\uFEF7',
                        '\u0625' => prevJoins ? '\uFEFA' : '\uFEF9',
                        '\u0627' => prevJoins ? '\uFEFC' : '\uFEFB',
                        _ => '\0'
                    };
                    if (lig != '\0') { shaped.Add(lig); i++; continue; }
                }

                bool nextIsArabic = i + 1 < input.Length && IsArabicLetter(input[i + 1]);
                bool canJoinNext = JoinsAfter(c) && nextIsArabic;
                var f = Forms[c];
                int formIdx = (prevJoins, canJoinNext) switch
                {
                    (true, true) => 3,
                    (true, false) => 1,
                    (false, true) => 2,
                    _ => 0
                };
                shaped.Add(f[formIdx]);
            }

            // Reverse into visual RTL while preserving LTR digit runs
            var result = new StringBuilder(shaped.Count);
            int idx = shaped.Count - 1;
            while (idx >= 0)
            {
                char ch = shaped[idx];
                if (char.IsDigit(ch) || (ch >= '\u0660' && ch <= '\u0669'))
                {
                    int end = idx;
                    while (idx > 0 && (char.IsDigit(shaped[idx - 1]) || (shaped[idx - 1] >= '\u0660' && shaped[idx - 1] <= '\u0669')))
                        idx--;
                    for (int k = idx; k <= end; k++) result.Append(shaped[k]);
                    idx--;
                }
                else
                {
                    result.Append(ch);
                    idx--;
                }
            }
            return result.ToString();
        }

        static Font cachedArabicFont;
        public static Font GetArabicFont(int size = 18)
        {
            if (cachedArabicFont) return cachedArabicFont;
            cachedArabicFont = Font.CreateDynamicFontFromOSFont(new[] { "Tahoma", "Segoe UI", "Arial" }, size);
            return cachedArabicFont;
        }
    }

    public static class ImpoundTextures
    {
        // 3x5 crisp bitmap digit glyphs for hand-painted chalk numbers & Cairo license plates!
        static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
            "111100111001111", "111100111101111", "111001001010010", "111101111101111", "111101111001111"
        };

        public static void StampDigits(Color32[] px, int w, int h, string text, int startX, int startY, int scale, Color32 ink)
        {
            int x = startX;
            foreach (char ch in text)
            {
                if (ch < '0' || ch > '9') { x += scale * 3; continue; }
                string g = Digits[ch - '0'];
                for (int gy = 0; gy < 5; gy++)
                for (int gx = 0; gx < 3; gx++)
                {
                    if (g[gy * 3 + gx] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                    {
                        int pxX = x + gx * scale + sx;
                        int pxY = startY + (4 - gy) * scale + sy;
                        if (pxX >= 0 && pxX < w && pxY >= 0 && pxY < h) px[pxY * w + pxX] = ink;
                    }
                }
                x += scale * 4;
            }
        }

        public static Texture2D MakeWeatheredSurface(Color baseColor, int seed, bool dampGrade = false, bool crackedVinyl = false, bool oilyFloor = false)
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[sz * sz];
            var rng = new System.Random(seed);
            float[] rowNoise = new float[sz];
            for (int y = 0; y < sz; y++) rowNoise[y] = ((float)rng.NextDouble() - .5f) * .06f;

            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)(sz - 1);
                float damp = dampGrade ? Mathf.Clamp01((.24f - v) * 2.6f) * -.16f : 0f;
                for (int x = 0; x < sz; x++)
                {
                    float n = ((float)rng.NextDouble() - .5f) * .09f + rowNoise[y];
                    float edge = (x < 4 || x > sz - 5 || y < 4 || y > sz - 5) ? -.06f : 0f;
                    float crack = 0f;
                    if (crackedVinyl && ((x + y * 3) % 29 == 0 || (x * 2 - y + 128) % 37 == 0)) crack = -.14f;
                    float oil = 0f;
                    if (oilyFloor)
                    {
                        float dx = (x - 64f) / 42f, dy = (y - 64f) / 36f;
                        if (dx * dx + dy * dy < .65f) oil = -.11f;
                    }
                    float d = n + damp + edge + crack + oil;
                    px[y * sz + x] = new Color(
                        Mathf.Clamp01(baseColor.r + d),
                        Mathf.Clamp01(baseColor.g + d * .95f),
                        Mathf.Clamp01(baseColor.b + d * .9f),
                        1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D MakeChalkPlate(string chalkDigits, bool taxiOrangeHeader, Color bgColor, Color inkColor)
        {
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 bg = bgColor, hdr = taxiOrangeHeader ? new Color(.84f, .44f, .10f) : new Color(.14f, .34f, .64f);
            Color32 border = new Color(.08f, .08f, .09f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool isBorder = x < 3 || x >= w - 3 || y < 3 || y >= h - 3;
                px[y * w + x] = isBorder ? border : (y >= h - 18 ? hdr : bg);
            }
            StampDigits(px, w, h, chalkDigits, 14, 10, 6, inkColor);
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D MakeApartmentFacade(Color wallColor, int seed, bool warmLitWindows)
        {
            const int w = 128, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            var rng = new System.Random(seed);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = ((float)rng.NextDouble() - .5f) * .06f;
                px[y * w + x] = new Color(Mathf.Clamp01(wallColor.r + n), Mathf.Clamp01(wallColor.g + n), Mathf.Clamp01(wallColor.b + n), 1f);
            }
            // 4x4 grid of recessed 2006 El Marsa apartment windows with shutters & balconies
            Color32 frame = new Color(.22f, .21f, .20f), darkWin = new Color(.14f, .17f, .21f),
                    litWin = new Color(.94f, .76f, .42f), balcony = new Color(.44f, .40f, .35f);
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                int wx0 = col * 32 + 7, wy0 = row * 32 + 9;
                bool lit = warmLitWindows && rng.NextDouble() < .34;
                for (int y = wy0; y < wy0 + 18; y++)
                for (int x = wx0; x < wx0 + 18; x++)
                {
                    bool edge = x == wx0 || x == wx0 + 17 || y == wy0 || y == wy0 + 17 || x == wx0 + 9;
                    px[y * w + x] = edge ? frame : (lit ? litWin : darkWin);
                }
                // Concrete balcony ledge below window
                for (int y = wy0 - 4; y < wy0; y++)
                for (int x = wx0 - 2; x < wx0 + 20; x++)
                    if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = balcony;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D MakeStampedDocument(string headerDigits, Color paperTint, bool isPhoto, Color photoCarColor, string markerId)
        {
            const int w = 128, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = paperTint;

            if (isPhoto)
            {
                // Polaroid / 2006 glossy tow photograph showing target taxi color + visual marker!
                for (int y = 24; y < 116; y++)
                for (int x = 10; x < 118; x++)
                {
                    Color c = y > 68 ? new Color(.64f, .70f, .76f) : new Color(.34f, .35f, .34f);
                    if (x > 26 && x < 102 && y > 40 && y < 74) c = photoCarColor;
                    if (x > 36 && x < 92 && y >= 74 && y < 90) c = Color.Lerp(photoCarColor, Color.white, .45f);
                    // Distinctive visual marker in tow photo
                    if (markerId == "PrimerFender" && x > 76 && x < 102 && y > 42 && y < 68) c = new Color(.74f, .34f, .24f);
                    if (markerId == "BrokenBeacon" && x > 56 && x < 72 && y >= 90 && y < 98) c = new Color(.95f, .72f, .14f);
                    if (markerId == "BlueStripe" && x > 26 && x < 102 && y > 52 && y < 60) c = new Color(.14f, .38f, .76f);
                    if (markerId == "DentedDoor" && x > 52 && x < 76 && y > 44 && y < 66) c = new Color(.22f, .22f, .24f);
                    px[y * w + x] = c;
                }
                StampDigits(px, w, h, headerDigits, 16, 6, 3, new Color(.18f, .16f, .15f));
            }
            else
            {
                // Ruled municipal form / handwritten note + red circular Cairo traffic stamp!
                Color32 lineCol = new Color(.56f, .64f, .74f), ink = new Color(.10f, .15f, .36f), stamp = new Color(.74f, .14f, .12f);
                for (int row = 22; row < 110; row += 14)
                {
                    for (int x = 10; x < 118; x++) px[row * w + x] = lineCol;
                    for (int x = 18; x < 104; x += 2)
                        if (((x * 7 + row) % 5) != 0) px[(row + 4 + ((x + row) % 3)) * w + x] = ink;
                }
                // Red municipal rubber stamp ring at bottom-left
                for (int y = 14; y < 44; y++)
                for (int x = 16; x < 46; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(31, 29));
                    if (Mathf.Abs(r - 12f) < 1.8f || Mathf.Abs(r - 7f) < 1.1f) px[y * w + x] = stamp;
                }
                StampDigits(px, w, h, headerDigits, 58, 16, 3, ink);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
