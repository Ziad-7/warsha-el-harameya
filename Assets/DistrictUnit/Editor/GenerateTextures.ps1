$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$surfaceDir = Join-Path $root "Textures\Surfaces"
$signDir = Join-Path $root "Textures\Signs"
New-Item -ItemType Directory -Force -Path $surfaceDir, $signDir | Out-Null

# Fast pixel manipulation helper compiled via C# for crisp PBR generation
$cs = @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class TexUtil
{
    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFFFu) / (float)0x1000000u;
        }
    }

    public static float TileNoise(float u, float v, int period, int seed)
    {
        float x = u * period;
        float y = v * period;
        int x0 = ((int)Math.Floor(x)) % period; if (x0 < 0) x0 += period;
        int y0 = ((int)Math.Floor(y)) % period; if (y0 < 0) y0 += period;
        int x1 = (x0 + 1) % period;
        int y1 = (y0 + 1) % period;
        float fx = x - (float)Math.Floor(x); fx = fx * fx * (3 - 2 * fx);
        float fy = y - (float)Math.Floor(y); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(x0, y0, seed);
        float b = Hash(x1, y0, seed);
        float c = Hash(x0, y1, seed);
        float d = Hash(x1, y1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    public static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
    {
        float val = 0, amp = 0.5f, norm = 0;
        int p = basePeriod;
        for (int i = 0; i < octaves; i++)
        {
            val += amp * TileNoise(u, v, p, seed + i * 31);
            norm += amp;
            amp *= 0.5f;
            p *= 2;
        }
        return val / norm;
    }

    static byte B(float v) { if (v < 0) v = 0; if (v > 255) v = 255; return (byte)v; }

    static void SaveRaw(string path, int w, int h, byte[] bgra)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void SaveNormalFromHeight(string path, int w, int h, float[] height, float strength)
    {
        byte[] bgra = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int ym = (y + h - 1) % h, yp = (y + 1) % h;
            for (int x = 0; x < w; x++)
            {
                int xm = (x + w - 1) % w, xp = (x + 1) % w;
                float tl = height[ym * w + xm], t = height[ym * w + x], tr = height[ym * w + xp];
                float l  = height[y  * w + xm],                         r  = height[y  * w + xp];
                float bl = height[yp * w + xm], b = height[yp * w + x], br = height[yp * w + xp];
                float dx = ((tr + 2 * r + br) - (tl + 2 * l + bl)) * strength;
                float dy = ((bl + 2 * b + br) - (tl + 2 * t + tr)) * strength;
                float dz = 1.0f;
                float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                int idx = (y * w + x) * 4;
                bgra[idx + 0] = B((dz / len * 0.5f + 0.5f) * 255f); // B
                bgra[idx + 1] = B((dy / len * 0.5f + 0.5f) * 255f); // G (OpenGL flipped)
                bgra[idx + 2] = B((-dx / len * 0.5f + 0.5f) * 255f); // R
                bgra[idx + 3] = 255;
            }
        }
        SaveRaw(path, w, h, bgra);
    }

    public static void GenerateSurface(string dir, string name, int size, int mode)
    {
        byte[] alb = new byte[size * size * 4];
        byte[] ms  = new byte[size * size * 4]; // R=metallic, A=smoothness
        byte[] emi = null;
        float[] h  = new float[size * size];
        bool hasEmi = (mode == 15 || mode == 16 || mode == 17);
        if (hasEmi) emi = new byte[size * size * 4];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                int i = y * size + x;
                int p = i * 4;
                float r = 128, g = 128, b = 128, met = 0, smo = 0.25f, ht = 0.5f;
                float er = 0, eg = 0, eb = 0;

                float n1 = Fbm(u, v, 4, 4, mode * 97 + 11);
                float n2 = Fbm(u, v, 16, 3, mode * 53 + 7);
                float fine = Hash(x, y, mode * 17 + 3);
                float streak = Fbm(u * 2.0f, v * 0.35f, 8, 3, mode * 19 + 5);

                switch (mode)
                {
                    case 0: // asphalt_wet
                    {
                        float puddle = Fbm(u, v, 3, 4, 101);
                        float puddleMask = Math.Max(0, Math.Min(1, (puddle - 0.50f) * 6.5f));
                        float crack = Math.Abs(Fbm(u * 2.5f, v * 2.5f, 8, 3, 202) - 0.5f);
                        float crackLine = (crack < 0.0045f && n1 > 0.48f) ? (1f - crack / 0.0045f) * 0.45f : 0f;
                        float agg = (n2 - 0.5f) * 34f + (fine - 0.5f) * 24f;
                        float baseV = 44f + (n1 - 0.5f) * 16f + agg * (1f - puddleMask * 0.72f);
                        baseV *= (1f - puddleMask * 0.36f) * (1f - crackLine * 0.45f);
                        r = baseV * 0.94f; g = baseV * 0.98f; b = baseV * 1.07f;
                        if (puddleMask > 0.3f) { float oil = Fbm(u * 3, v * 3, 4, 2, 303); r += (oil - 0.5f) * 6f; b += (0.5f - oil) * 8f; }
                        ht = 0.5f + n2 * 0.25f - crackLine * 0.2f - puddleMask * 0.18f;
                        smo = 0.28f + puddleMask * 0.64f + n1 * 0.06f;
                        break;
                    }
                    case 1: // plaster_ochre
                    {
                        float damp = Math.Max(0, (v - 0.72f) / 0.28f); // dark bottom edge
                        float peel = Fbm(u, v, 6, 4, 404);
                        float showBrick = peel > 0.74f ? 1f : 0f;
                        r = 158f + (n1 - 0.5f) * 32f + (n2 - 0.5f) * 16f;
                        g = 126f + (n1 - 0.5f) * 26f + (n2 - 0.5f) * 14f;
                        b = 90f  + (n1 - 0.5f) * 20f + (n2 - 0.5f) * 10f;
                        if (showBrick > 0.5f)
                        {
                            float bx = (u * 16f + ((int)(v * 32f) % 2) * 0.5f) % 1f;
                            float by = (v * 32f) % 1f;
                            bool mortar = bx < 0.07f || by < 0.14f;
                            if (mortar) { r = 92; g = 88; b = 82; ht = 0.2f; }
                            else { r = 118 + n2 * 24; g = 62 + n2 * 12; b = 46 + n2 * 8; ht = 0.32f; }
                        }
                        else ht = 0.62f + n2 * 0.18f;
                        float grime = (streak > 0.52f ? (streak - 0.52f) * 1.4f : 0f) + damp * 0.48f;
                        r *= (1f - grime * 0.5f); g *= (1f - grime * 0.48f); b *= (1f - grime * 0.42f);
                        smo = 0.12f + damp * 0.35f;
                        break;
                    }
                    case 2: // plaster_cream
                    {
                        float damp = Math.Max(0, (v - 0.74f) / 0.26f);
                        r = 186f + (n1 - 0.5f) * 28f + (n2 - 0.5f) * 14f;
                        g = 174f + (n1 - 0.5f) * 24f + (n2 - 0.5f) * 12f;
                        b = 148f + (n1 - 0.5f) * 20f + (n2 - 0.5f) * 10f;
                        float grime = (streak > 0.55f ? (streak - 0.55f) * 1.3f : 0f) + damp * 0.42f;
                        r *= (1f - grime * 0.45f); g *= (1f - grime * 0.44f); b *= (1f - grime * 0.39f);
                        ht = 0.55f + n2 * 0.22f + (fine - 0.5f) * 0.08f;
                        smo = 0.10f + damp * 0.32f;
                        break;
                    }
                    case 3: // redbrick_raw
                    {
                        int row = (int)(v * 16f);
                        float by = (v * 16f) - row;
                        float bu = u * 8f + (row % 2) * 0.5f;
                        int col = (int)Math.Floor(bu);
                        float bx = bu - col;
                        bool mortar = by < 0.12f || bx < 0.05f;
                        if (mortar)
                        {
                            r = 104 + n2 * 22; g = 100 + n2 * 20; b = 92 + n2 * 18;
                            ht = 0.2f + n2 * 0.1f; smo = 0.12f;
                        }
                        else
                        {
                            float bv = Hash(col % 8, row % 16, 777);
                            r = 112 + bv * 42 + (n2 - 0.5f) * 22;
                            g = 56  + bv * 24 + (n2 - 0.5f) * 12;
                            b = 42  + bv * 16 + (n2 - 0.5f) * 10;
                            ht = 0.65f + n2 * 0.22f; smo = 0.14f + n1 * 0.1f;
                        }
                        float damp = Math.Max(0, (v - 0.7f) / 0.3f) * 0.42f;
                        r *= (1f - damp); g *= (1f - damp); b *= (1f - damp * 0.85f);
                        break;
                    }
                    case 4: // concrete_industrial
                    {
                        float seamX = Math.Abs((u * 4f) % 1f - 0.5f) > 0.485f ? 1f : 0f;
                        float seamY = Math.Abs((v * 4f) % 1f - 0.5f) > 0.485f ? 1f : 0f;
                        float seam = Math.Max(seamX, seamY);
                        float vBase = 102f + (n1 - 0.5f) * 26f + (n2 - 0.5f) * 14f + (fine - 0.5f) * 10f;
                        r = vBase * 0.96f; g = vBase * 0.99f; b = vBase * 1.03f;
                        float grime = (streak > 0.54f ? (streak - 0.54f) * 1.4f : 0f) + Math.Max(0, (v - 0.75f) / 0.25f) * 0.38f;
                        r *= (1f - seam * 0.38f) * (1f - grime * 0.4f);
                        g *= (1f - seam * 0.38f) * (1f - grime * 0.38f);
                        b *= (1f - seam * 0.38f) * (1f - grime * 0.33f);
                        ht = 0.55f + n2 * 0.2f - seam * 0.3f;
                        smo = 0.22f + n1 * 0.26f;
                        break;
                    }
                    case 5: // corrugated_steel
                    {
                        float wave = (float)Math.Sin(u * Math.PI * 36.0);
                        float rust = Math.Max(0, Math.Min(1, (Fbm(u, v, 5, 3, 555) - 0.58f) * 4.5f + (v > 0.85f ? (v - 0.85f) * 4f : 0f)));
                        r = (66 + wave * 14 + n2 * 12) * (1 - rust) + (108 + n2 * 26) * rust;
                        g = (78 + wave * 14 + n2 * 12) * (1 - rust) + (54  + n2 * 14) * rust;
                        b = (86 + wave * 15 + n2 * 12) * (1 - rust) + (38  + n2 * 10) * rust;
                        ht = 0.5f + wave * 0.38f + n2 * 0.08f;
                        met = 0.72f * (1 - rust * 0.85f);
                        smo = 0.48f * (1 - rust * 0.65f);
                        break;
                    }
                    case 6: // shutter_teal
                    case 7: // shutter_rust
                    {
                        float slat = (v * 22f) % 1f;
                        float ridge = (float)Math.Sin(slat * Math.PI);
                        float rust = Math.Max(0, Math.Min(1, (Fbm(u, v, 4, 3, mode * 88) - 0.62f) * 4f + (v > 0.78f ? (v - 0.78f) * 3.5f : 0f)));
                        float br = mode == 6 ? 48 : 96, bg = mode == 6 ? 86 : 48, bb = mode == 6 ? 92 : 44;
                        r = (br + ridge * 22 + n2 * 12) * (1 - rust) + (102 + n2 * 24) * rust;
                        g = (bg + ridge * 22 + n2 * 12) * (1 - rust) + (52  + n2 * 14) * rust;
                        b = (bb + ridge * 22 + n2 * 12) * (1 - rust) + (36  + n2 * 10) * rust;
                        if (slat < 0.08f) { r *= 0.42f; g *= 0.42f; b *= 0.42f; }
                        ht = ridge * 0.7f + 0.15f;
                        met = 0.65f * (1 - rust * 0.8f);
                        smo = 0.36f * (1 - rust * 0.5f);
                        break;
                    }
                    case 8: // wood_crates
                    {
                        int plank = (int)(v * 6f);
                        float py = (v * 6f) - plank;
                        float grain = Fbm(u * 1.5f, v * 10f, 8, 3, plank * 29 + 13);
                        float pv = Hash(plank, 3, 919);
                        bool gap = py < 0.055f || Math.Abs(u - 0.04f) < 0.01f || Math.Abs(u - 0.96f) < 0.01f;
                        if (gap) { r = 34; g = 25; b = 18; ht = 0.1f; }
                        else
                        {
                            r = 108 + pv * 28 + (grain - 0.5f) * 34;
                            g = 78  + pv * 20 + (grain - 0.5f) * 24;
                            b = 48  + pv * 14 + (grain - 0.5f) * 16;
                            ht = 0.52f + grain * 0.25f;
                        }
                        smo = 0.18f + n1 * 0.12f;
                        break;
                    }
                    case 9: // stone_quay
                    {
                        int row = (int)(v * 6f);
                        float by = (v * 6f) - row;
                        float bu = u * 4f + (row % 2) * 0.5f;
                        int col = (int)Math.Floor(bu);
                        float bx = bu - col;
                        bool gap = by < 0.06f || bx < 0.04f;
                        float sv = Hash(col % 4, row % 6, 333);
                        if (gap) { r = 46; g = 50; b = 42; ht = 0.15f; smo = 0.55f; }
                        else
                        {
                            float moss = Math.Max(0, (v - 0.6f) / 0.4f) * n1;
                            r = (116 + sv * 26 + (n2 - 0.5f) * 20) * (1 - moss * 0.45f) + 52 * moss * 0.45f;
                            g = (112 + sv * 24 + (n2 - 0.5f) * 18) * (1 - moss * 0.25f) + 72 * moss * 0.25f;
                            b = (102 + sv * 20 + (n2 - 0.5f) * 16) * (1 - moss * 0.45f) + 46 * moss * 0.45f;
                            ht = 0.6f + n2 * 0.28f; smo = 0.34f + moss * 0.35f;
                        }
                        break;
                    }
                    case 10: // mud_gravel
                    {
                        float puddle = Math.Max(0, Math.Min(1, (n1 - 0.58f) * 5f));
                        float pebble = n2 > 0.72f ? 1f : 0f;
                        r = 62 + (n1 - 0.5f) * 20 + pebble * 28;
                        g = 52 + (n1 - 0.5f) * 16 + pebble * 24;
                        b = 42 + (n1 - 0.5f) * 12 + pebble * 22;
                        r *= (1 - puddle * 0.35f); g *= (1 - puddle * 0.35f); b *= (1 - puddle * 0.28f);
                        ht = 0.4f + pebble * 0.35f + n2 * 0.18f - puddle * 0.25f;
                        smo = 0.28f + puddle * 0.6f;
                        break;
                    }
                    case 11: // ferry_hull
                    {
                        float waterLine = v > 0.68f ? 1f : 0f;
                        float seam = (Math.Abs((u * 4f) % 1f) < 0.025f || Math.Abs((v * 4f) % 1f) < 0.025f) ? 1f : 0f;
                        float rust = Math.Max(0, Math.Min(1, (streak - 0.54f) * 2.8f));
                        r = (waterLine > 0.5f ? 112 : 34) + (n2 - 0.5f) * 16;
                        g = (waterLine > 0.5f ? 42  : 58) + (n2 - 0.5f) * 14;
                        b = (waterLine > 0.5f ? 36  : 68) + (n2 - 0.5f) * 14;
                        r = r * (1 - rust * 0.45f) + 105 * rust * 0.45f;
                        g = g * (1 - rust * 0.45f) + 52  * rust * 0.45f;
                        b = b * (1 - rust * 0.45f) + 36  * rust * 0.45f;
                        if (seam > 0.5f) { r *= 0.72f; g *= 0.72f; b *= 0.72f; }
                        ht = 0.5f - seam * 0.18f + n2 * 0.12f;
                        met = 0.62f * (1 - rust * 0.6f); smo = 0.44f + waterLine * 0.2f;
                        break;
                    }
                    case 12: // train_livery
                    {
                        // Authentic 2006 ENR yellow/charcoal/red stripe
                        if (v < 0.22f) { r = 56; g = 61; b = 67; } // roof grey
                        else if (v < 0.66f) { r = 216; g = 162; b = 39; } // ENR yellow
                        else if (v < 0.74f) { r = 158; g = 42; b = 37; } // red stripe
                        else { r = 46; g = 52; b = 58; } // underframe dark
                        float grime = (streak > 0.5f ? (streak - 0.5f) * 0.85f : 0f) + (v > 0.8f ? 0.25f : 0f);
                        float seam = (Math.Abs((u * 6f) % 1f) < 0.018f) ? 1f : 0f;
                        r = (r + (n2 - 0.5f) * 16) * (1 - grime * 0.45f) * (1 - seam * 0.28f);
                        g = (g + (n2 - 0.5f) * 14) * (1 - grime * 0.45f) * (1 - seam * 0.28f);
                        b = (b + (n2 - 0.5f) * 12) * (1 - grime * 0.4f)  * (1 - seam * 0.28f);
                        ht = 0.5f - seam * 0.2f + n2 * 0.06f;
                        met = 0.45f; smo = 0.48f * (1 - grime * 0.5f);
                        break;
                    }
                    case 13: // container_rust
                    {
                        float wave = (float)Math.Sin(u * Math.PI * 48.0);
                        float rust = Math.Max(0, Math.Min(1, (Fbm(u, v, 5, 3, 811) - 0.56f) * 4f));
                        r = (48 + wave * 11) * (1 - rust) + 114 * rust;
                        g = (76 + wave * 12) * (1 - rust) + 56  * rust;
                        b = (98 + wave * 14) * (1 - rust) + 38  * rust;
                        ht = 0.5f + wave * 0.35f; met = 0.65f * (1 - rust * 0.7f); smo = 0.38f;
                        break;
                    }
                    case 14: // catwalk_grate
                    {
                        float gx = Math.Abs(((u * 16f) % 1f) - 0.5f);
                        float gy = Math.Abs(((v * 16f) % 1f) - 0.5f);
                        bool bar = gx > 0.35f || gy > 0.35f || Math.Abs(gx - gy) < 0.08f;
                        if (bar) { r = 68 + n2 * 18; g = 74 + n2 * 18; b = 78 + n2 * 18; ht = 0.8f; met = 0.78f; smo = 0.45f; }
                        else { r = 20; g = 24; b = 27; ht = 0.1f; met = 0.2f; smo = 0.2f; }
                        break;
                    }
                    case 15: // facade_apartment_a (ochre + windows + warm emissive)
                    case 16: // facade_apartment_b (cream + windows + warm emissive)
                    {
                        int floors = 4, cols = 4;
                        float fy = (v * floors) % 1f;
                        float fx = (u * cols) % 1f;
                        int fi = (int)(v * floors), ci = (int)(u * cols);
                        bool ledge = fy < 0.09f;
                        bool winFrame = fx > 0.22f && fx < 0.78f && fy > 0.24f && fy < 0.82f;
                        bool winGlass = fx > 0.27f && fx < 0.73f && fy > 0.29f && fy < 0.77f;
                        bool mullion = Math.Abs(fx - 0.5f) < 0.025f || Math.Abs(fy - 0.53f) < 0.022f;
                        if (mode == 15) { r = 156; g = 124; b = 88; } else { r = 178; g = 166; b = 142; }
                        r += (n1 - 0.5f) * 28 + (n2 - 0.5f) * 14;
                        g += (n1 - 0.5f) * 22 + (n2 - 0.5f) * 12;
                        b += (n1 - 0.5f) * 18 + (n2 - 0.5f) * 10;
                        float grime = (streak > 0.54f ? (streak - 0.54f) * 1.15f : 0f);
                        r *= (1 - grime * 0.45f); g *= (1 - grime * 0.43f); b *= (1 - grime * 0.38f);
                        ht = 0.6f + n2 * 0.14f; smo = 0.14f;
                        if (ledge) { r *= 0.82f; g *= 0.82f; b *= 0.82f; ht = 0.9f; }
                        if (winFrame && !winGlass) { r = 68; g = 52; b = 38; ht = 0.72f; }
                        if (winGlass)
                        {
                            float litSeed = Hash(ci, fi, mode * 401 + 19);
                            if (mullion) { r = 56; g = 46; b = 36; ht = 0.5f; }
                            else if (litSeed > 0.68f)
                            {
                                r = 212; g = 162; b = 96; ht = 0.25f; smo = 0.75f;
                                float warm = litSeed > 0.84f ? 1.0f : 0.65f;
                                er = 235 * warm; eg = 168 * warm; eb = 88 * warm;
                            }
                            else { r = 28 + n2 * 12; g = 36 + n2 * 14; b = 46 + n2 * 16; ht = 0.22f; smo = 0.82f; }
                        }
                        break;
                    }
                    case 17: // facade_factory_glass
                    {
                        float fx = (u * 8f) % 1f, fy = (v * 4f) % 1f;
                        int ci = (int)(u * 8f), fi = (int)(v * 4f);
                        bool beam = fx < 0.09f || fy < 0.11f;
                        bool fineBar = Math.Abs(fx - 0.5f) < 0.03f || Math.Abs(fy - 0.5f) < 0.035f;
                        if (beam) { r = 54; g = 58; b = 60; ht = 0.8f; met = 0.65f; smo = 0.35f; }
                        else if (fineBar) { r = 42; g = 46; b = 48; ht = 0.65f; met = 0.6f; smo = 0.3f; }
                        else
                        {
                            float lit = Hash(ci, fi, 991);
                            if (lit > 0.52f)
                            {
                                r = 192; g = 152; b = 98; smo = 0.72f; ht = 0.25f;
                                er = 190 * (0.6f + (lit - 0.5f) * 0.8f); eg = 142 * (0.6f + (lit - 0.5f) * 0.8f); eb = 80 * (0.6f + (lit - 0.5f) * 0.8f);
                            }
                            else { r = 34 + n2 * 18; g = 44 + n2 * 18; b = 52 + n2 * 18; smo = 0.78f; ht = 0.22f; }
                        }
                        break;
                    }
                    case 18: // fabric_bolt
                    {
                        float warp = (float)Math.Sin(u * Math.PI * 64.0) * 0.5f + 0.5f;
                        float weft = (float)Math.Sin(v * Math.PI * 64.0) * 0.5f + 0.5f;
                        float weave = (warp + weft) * 0.5f;
                        bool stripe = ((int)(v * 12f) % 4) == 0;
                        r = (stripe ? 142 : 42) + weave * 20;
                        g = (stripe ? 96  : 68) + weave * 18;
                        b = (stripe ? 58  : 96) + weave * 18;
                        ht = 0.4f + weave * 0.35f; smo = 0.08f;
                        break;
                    }
                    case 19: // curb_egypt (classic yellow-black painted curbstone)
                    {
                        bool yellow = (((int)(u * 4f)) % 2) == 0;
                        float scuff = (n2 > 0.65f ? 0.35f : 0f) + (v > 0.75f ? 0.35f : 0f);
                        if (yellow) { r = 204; g = 160; b = 42; }
                        else        { r = 34;  g = 36;  b = 40; }
                        r = r * (1 - scuff) + 74 * scuff;
                        g = g * (1 - scuff) + 72 * scuff;
                        b = b * (1 - scuff) + 68 * scuff;
                        ht = 0.5f + n2 * 0.2f; smo = 0.25f + (v > 0.75f ? 0.35f : 0f);
                        break;
                    }
                }

                alb[p + 0] = B(b); alb[p + 1] = B(g); alb[p + 2] = B(r); alb[p + 3] = 255;
                ms[p + 0]  = B(0); ms[p + 1]  = B(0); ms[p + 2]  = B(met * 255f); ms[p + 3] = B(smo * 255f);
                h[i] = ht;
                if (hasEmi) { emi[p + 0] = B(eb); emi[p + 1] = B(eg); emi[p + 2] = B(er); emi[p + 3] = 255; }
            }
        }
        SaveRaw(System.IO.Path.Combine(dir, name + "_albedo.png"), size, size, alb);
        SaveRaw(System.IO.Path.Combine(dir, name + "_ms.png"), size, size, ms);
        SaveNormalFromHeight(System.IO.Path.Combine(dir, name + "_normal.png"), size, size, h, 2.8f);
        if (hasEmi) SaveRaw(System.IO.Path.Combine(dir, name + "_emission.png"), size, size, emi);
    }
}
"@

Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing

$surfaces = @(
    @{ n = "asphalt_wet";          s = 512; m = 0  },
    @{ n = "plaster_ochre";        s = 512; m = 1  },
    @{ n = "plaster_cream";        s = 512; m = 2  },
    @{ n = "redbrick_raw";         s = 512; m = 3  },
    @{ n = "concrete_industrial";  s = 512; m = 4  },
    @{ n = "corrugated_steel";     s = 512; m = 5  },
    @{ n = "shutter_teal";         s = 512; m = 6  },
    @{ n = "shutter_rust";         s = 512; m = 7  },
    @{ n = "wood_crates";          s = 512; m = 8  },
    @{ n = "stone_quay";           s = 512; m = 9  },
    @{ n = "mud_gravel";           s = 512; m = 10 },
    @{ n = "ferry_hull";           s = 512; m = 11 },
    @{ n = "train_livery";         s = 512; m = 12 },
    @{ n = "container_rust";       s = 512; m = 13 },
    @{ n = "catwalk_grate";        s = 512; m = 14 },
    @{ n = "facade_apartment_a";   s = 512; m = 15 },
    @{ n = "facade_apartment_b";   s = 512; m = 16 },
    @{ n = "facade_factory_glass"; s = 512; m = 17 },
    @{ n = "fabric_bolt";          s = 256; m = 18 },
    @{ n = "curb_egypt";           s = 256; m = 19 }
)

foreach ($sf in $surfaces) {
    Write-Output "Generating surface: $($sf.n)"
    [TexUtil]::GenerateSurface($surfaceDir, $sf.n, $sf.s, $sf.m)
}

# Generate authentic Egyptian Arabic signboards with RTL shaping & weathering
function HexColor([string]$hex) {
    return [System.Drawing.ColorTranslator]::FromHtml($hex)
}

$signsJsonPath = Join-Path $PSScriptRoot "signs.json"
$signsText = [System.IO.File]::ReadAllText($signsJsonPath, [System.Text.Encoding]::UTF8)
$signs = $signsText | ConvertFrom-Json
$rng = New-Object System.Random(20061214)

foreach ($sg in $signs) {
    Write-Output "Generating sign: $($sg.id)"
    $w = [int]$sg.w
    $h = [int]$sg.h
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    $bg = HexColor $sg.bg
    $fg = HexColor $sg.fg
    $ac = HexColor $sg.accent
    $bd = HexColor $sg.border
    $g.Clear($bg)

    # Subtle weathered gradient wash
    $rectAll = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rectAll,
        [System.Drawing.Color]::FromArgb(30, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(55, 0, 0, 0),
        90.0
    )
    $g.FillRectangle($lg, $rectAll)

    # Special styles
    if ($sg.style -eq "hazard") {
        $stripeBrush = New-Object System.Drawing.SolidBrush($ac)
        for ($sx = -$h; $sx -lt ($w + $h); $sx += 96) {
            $pts = [System.Drawing.Point[]]@(
                (New-Object System.Drawing.Point($sx, 0)),
                (New-Object System.Drawing.Point(($sx + 48), 0)),
                (New-Object System.Drawing.Point(($sx + 48 - 44), 44)),
                (New-Object System.Drawing.Point(($sx - 44), 44))
            )
            $g.FillPolygon($stripeBrush, $pts)
            $ptsB = [System.Drawing.Point[]]@(
                (New-Object System.Drawing.Point($sx, $h)),
                (New-Object System.Drawing.Point(($sx + 48), $h)),
                (New-Object System.Drawing.Point(($sx + 48 + 44), ($h - 44))),
                (New-Object System.Drawing.Point(($sx + 44), ($h - 44)))
            )
            $g.FillPolygon($stripeBrush, $ptsB)
        }
    }
    elseif ($sg.style -eq "plate") {
        $bandBrush = New-Object System.Drawing.SolidBrush($ac)
        $g.FillRectangle($bandBrush, 0, 0, $w, [int]($h * 0.34))
    }
    elseif ($sg.style -eq "calendar") {
        $hdrBrush = New-Object System.Drawing.SolidBrush($ac)
        $g.FillRectangle($hdrBrush, 0, 0, $w, 156)
        $linePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 80, 72, 62), 2)
        for ($row = 0; $row -le 6; $row++) {
            $yy = 230 + $row * 82
            $g.DrawLine($linePen, 32, $yy, $w - 32, $yy)
        }
        for ($col = 0; $col -le 7; $col++) {
            $xx = 32 + $col * 64
            $g.DrawLine($linePen, $xx, 230, $xx, 722)
        }
        $numFont = New-Object System.Drawing.Font("Tahoma", 21, [System.Drawing.FontStyle]::Bold)
        $numBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 32, 34, 38))
        $markBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(215, 175, 38, 30))
        $markPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 175, 38, 30), 4)
        # Dec 1, 2006 was a Friday (index 6 in Sat-first week)
        for ($d = 1; $d -le 31; $d++) {
            $idx = $d + 5
            $r = [int][Math]::Floor($idx / 7)
            $c = 6 - ($idx % 7)
            $dx = 38 + $c * 64
            $dy = 250 + $r * 82
            if ($d -eq 14) { $g.DrawEllipse($markPen, $dx - 4, $dy - 6, 52, 50) }
            $bUse = if ($d -eq 14) { $markBrush } else { $numBrush }
            $g.DrawString("$d", $numFont, $bUse, $dx + 3, $dy)
        }
    }
    elseif ($sg.style -eq "manifest") {
        $hdrBrush = New-Object System.Drawing.SolidBrush($ac)
        $g.FillRectangle($hdrBrush, 0, 0, $w, 128)
        $linePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 90, 82, 70), 2)
        for ($row = 0; $row -lt 10; $row++) {
            $yy = 210 + $row * 48
            $g.DrawLine($linePen, 36, $yy, $w - 36, $yy)
        }
        $stampPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(150, 162, 42, 36), 5)
        $g.DrawEllipse($stampPen, 64, 560, 148, 148)
        $g.DrawEllipse($stampPen, 76, 572, 124, 124)
    }
    elseif ($sg.style -eq "enamel" -or $sg.style -eq "hull") {
        $stripBrush = New-Object System.Drawing.SolidBrush($ac)
        $g.FillRectangle($stripBrush, 24, $h - 32, $w - 48, 10)
    }

    # Border frame
    $pen = New-Object System.Drawing.Pen($bd, [Math]::Max(6, [int]($h * 0.032)))
    $pad = 12
    $g.DrawRectangle($pen, $pad, $pad, $w - $pad * 2, $h - $pad * 2)

    # Corner mounting bolts
    $boltBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 48, 42, 36))
    foreach ($bx in @(28, ($w - 36))) {
        foreach ($by in @(28, ($h - 36))) {
            $g.FillEllipse($boltBrush, $bx, $by, 10, 10)
        }
    }

    # Arabic RTL StringFormat
    $sf = New-Object System.Drawing.StringFormat([System.Drawing.StringFormatFlags]::DirectionRightToLeft)
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center

    $titleColor = if ($sg.style -eq "calendar" -or $sg.style -eq "manifest") { [System.Drawing.Color]::FromArgb(245, 240, 226) } else { $fg }
    $subColor = if ($sg.style -eq "plate") { [System.Drawing.Color]::FromArgb(245, 240, 226) }
                elseif ($sg.style -eq "calendar" -or $sg.style -eq "manifest") { [System.Drawing.Color]::FromArgb(40, 38, 34) }
                else { [System.Drawing.Color]::FromArgb(230, $fg.R, $fg.G, $fg.B) }

    $titleBrush = New-Object System.Drawing.SolidBrush($titleColor)
    $subBrush = New-Object System.Drawing.SolidBrush($subColor)

    $fontName = [string]$sg.font
    $titleSize = if ($sg.style -eq "calendar") { 40 } elseif ($sg.style -eq "manifest") { 25 } elseif ($sg.style -eq "plate") { 44 } elseif ($sg.style -eq "payphone") { 30 } else { [int]($h * 0.21) }
    $subSize = if ($sg.style -eq "calendar") { 17 } elseif ($sg.style -eq "manifest") { 18 } elseif ($sg.style -eq "plate") { 24 } else { [int]($h * 0.105) }

    $titleFont = New-Object System.Drawing.Font($fontName, $titleSize, [System.Drawing.FontStyle]::Bold)
    $subFont = New-Object System.Drawing.Font("Tahoma", $subSize, [System.Drawing.FontStyle]::Regular)

    # Auto-fit single-line Arabic title so nothing ever wraps or clips
    $noWrapSf = New-Object System.Drawing.StringFormat([System.Drawing.StringFormatFlags]::DirectionRightToLeft -bor [System.Drawing.StringFormatFlags]::NoWrap)
    $noWrapSf.Alignment = [System.Drawing.StringAlignment]::Center
    $noWrapSf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $maxTitleW = [single]($w - 84)
    $measured = $g.MeasureString([string]$sg.title, $titleFont, 2000, $noWrapSf)
    while ($measured.Width -gt $maxTitleW -and $titleSize -gt 16) {
        $titleSize -= 2
        $titleFont.Dispose()
        $titleFont = New-Object System.Drawing.Font($fontName, $titleSize, [System.Drawing.FontStyle]::Bold)
        $measured = $g.MeasureString([string]$sg.title, $titleFont, 2000, $noWrapSf)
    }
    $sf = $noWrapSf

    if ($sg.style -eq "plate") {
        $g.DrawString([string]$sg.sub, $subFont, $subBrush, (New-Object System.Drawing.RectangleF(20.0, 8.0, [single]($w - 40), [single]($h * 0.30))), $sf)
        $g.DrawString([string]$sg.title, $titleFont, $titleBrush, (New-Object System.Drawing.RectangleF(20.0, [single]($h * 0.34), [single]($w - 40), [single]($h * 0.62))), $sf)
    }
    elseif ($sg.style -eq "calendar") {
        $g.DrawString([string]$sg.title, $titleFont, $titleBrush, (New-Object System.Drawing.RectangleF(20.0, 18.0, [single]($w - 40), 130.0)), $sf)
        $g.DrawString([string]$sg.sub, $subFont, $subBrush, (New-Object System.Drawing.RectangleF(20.0, 175.0, [single]($w - 40), 48.0)), $sf)
    }
    elseif ($sg.style -eq "manifest") {
        $g.DrawString([string]$sg.title, $titleFont, $titleBrush, (New-Object System.Drawing.RectangleF(20.0, 18.0, [single]($w - 40), 96.0)), $sf)
        $g.DrawString([string]$sg.sub, $subFont, $subBrush, (New-Object System.Drawing.RectangleF(20.0, 146.0, [single]($w - 40), 48.0)), $sf)
    }
    elseif ($sg.style -eq "hazard") {
        $g.DrawString([string]$sg.title, $titleFont, $titleBrush, (New-Object System.Drawing.RectangleF(32.0, 62.0, [single]($w - 64), 150.0)), $sf)
        $g.DrawString([string]$sg.sub, $subFont, $subBrush, (New-Object System.Drawing.RectangleF(32.0, 222.0, [single]($w - 64), 82.0)), $sf)
    }
    else {
        $g.DrawString([string]$sg.title, $titleFont, $titleBrush, (New-Object System.Drawing.RectangleF(32.0, 18.0, [single]($w - 64), [single]($h * 0.56))), $sf)
        $g.DrawString([string]$sg.sub, $subFont, $subBrush, (New-Object System.Drawing.RectangleF(32.0, [single]($h * 0.60), [single]($w - 64), [single]($h * 0.28))), $sf)
    }

    # Subtle organic rain grime streaks (thin soft drips, not blocky bars)
    for ($k = 0; $k -lt 90; $k++) {
        $gx = $rng.Next(0, $w)
        $gy = $rng.Next(0, [int]($h * 0.45))
        $gw = $rng.Next(1, 4)
        $gh = $rng.Next(18, [int]($h * 0.65))
        $alpha = $rng.Next(6, 22)
        $dripR = New-Object System.Drawing.Rectangle($gx, $gy, $gw, $gh)
        $rustB = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $dripR,
            [System.Drawing.Color]::FromArgb($alpha, 42, 32, 22),
            [System.Drawing.Color]::FromArgb(0, 42, 32, 22),
            90.0
        )
        $g.FillRectangle($rustB, $dripR)
        $rustB.Dispose()
    }
    for ($k = 0; $k -lt 140; $k++) {
        $sx = $rng.Next(0, $w)
        $sy = $rng.Next(0, $h)
        $sr = $rng.Next(1, 4)
        $alpha = $rng.Next(8, 26)
        $speckB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($alpha, 38, 28, 18))
        $g.FillEllipse($speckB, $sx, $sy, $sr, $sr)
        $speckB.Dispose()
    }

    $outPath = Join-Path $signDir "$($sg.id).png"
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}

Write-Output "DONE generating all PBR surfaces and Arabic signs!"
