$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$surfaceDir = Join-Path $root "Textures\Surfaces"
$signDir = Join-Path $root "Textures\Signs"
New-Item -ItemType Directory -Force -Path $surfaceDir, $signDir | Out-Null

$cs = @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class P3Tex
{
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFFFu) / (float)0x1000000u;
        }
    }
    static float TileNoise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int x0 = ((int)Math.Floor(x)) % period; if (x0 < 0) x0 += period;
        int y0 = ((int)Math.Floor(y)) % period; if (y0 < 0) y0 += period;
        int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
        float fx = x - (float)Math.Floor(x); fx = fx * fx * (3 - 2 * fx);
        float fy = y - (float)Math.Floor(y); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed);
        float c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }
    static float Fbm(float u, float v, int baseP, int oct, int seed)
    {
        float val = 0, amp = 0.5f, norm = 0; int p = baseP;
        for (int i = 0; i < oct; i++) { val += amp * TileNoise(u, v, p, seed + i * 37); norm += amp; amp *= 0.5f; p *= 2; }
        return val / norm;
    }
    static byte B(float v) { return (byte)(v < 0 ? 0 : (v > 255 ? 255 : v)); }
    static void Save(string path, int w, int h, byte[] bgra)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }
    static void SaveNormal(string path, int w, int h, float[] ht, float strength)
    {
        byte[] bgra = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int ym = (y + h - 1) % h, yp = (y + 1) % h;
            for (int x = 0; x < w; x++)
            {
                int xm = (x + w - 1) % w, xp = (x + 1) % w;
                float dx = ((ht[ym*w+xp] + 2*ht[y*w+xp] + ht[yp*w+xp]) - (ht[ym*w+xm] + 2*ht[y*w+xm] + ht[yp*w+xm])) * strength;
                float dy = ((ht[yp*w+xm] + 2*ht[yp*w+x] + ht[yp*w+xp]) - (ht[ym*w+xm] + 2*ht[ym*w+x] + ht[ym*w+xp])) * strength;
                float len = (float)Math.Sqrt(dx*dx + dy*dy + 1f);
                int idx = (y*w + x) * 4;
                bgra[idx+0] = B((1f/len*0.5f+0.5f)*255f);
                bgra[idx+1] = B((dy/len*0.5f+0.5f)*255f);
                bgra[idx+2] = B((-dx/len*0.5f+0.5f)*255f);
                bgra[idx+3] = 255;
            }
        }
        Save(path, w, h, bgra);
    }

    public static void GenSurface(string dir, string name, int size, int mode)
    {
        byte[] alb = new byte[size * size * 4];
        byte[] ms  = new byte[size * size * 4];
        float[] ht = new float[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                int i = y * size + x, p = i * 4;
                float n1 = Fbm(u, v, 4, 4, mode * 91 + 29);
                float n2 = Fbm(u, v, 16, 3, mode * 43 + 11);
                float streak = Fbm(u * 2.4f, v * 0.35f, 8, 3, mode * 31 + 7);
                float damp = Math.Max(0, (v - 0.68f) / 0.32f);
                float r = 128, g = 128, b = 128, met = 0, smo = 0.2f, h = 0.5f;

                if (mode == 0) // corrugated_roof_soft (low-moire matte-weathered Egyptian sheet metal)
                {
                    float wave = (float)Math.Sin(u * Math.PI * 18.0);
                    float panelSeam = Math.Abs((u * 3f) % 1f - 0.5f) > 0.485f || Math.Abs((v * 2f) % 1f - 0.5f) > 0.488f ? 1f : 0f;
                    float rust = Math.Max(0, Math.Min(1, (Fbm(u, v, 4, 4, 711) - 0.54f) * 3.8f + (streak > 0.58f ? 0.35f : 0f)));
                    float patch = Fbm(u, v, 2, 2, 317) > 0.62f ? 1f : 0f;
                    float br = patch > 0.5f ? 92 : 70;
                    float bg = patch > 0.5f ? 96 : 79;
                    float bb = patch > 0.5f ? 98 : 85;
                    r = (br + wave * 8 + n2 * 10) * (1 - rust) + (108 + n2 * 22) * rust;
                    g = (bg + wave * 8 + n2 * 10) * (1 - rust) + (58  + n2 * 12) * rust;
                    b = (bb + wave * 8 + n2 * 10) * (1 - rust) + (42  + n2 * 8)  * rust;
                    if (panelSeam > 0.5f) { r *= 0.68f; g *= 0.68f; b *= 0.68f; }
                    h = 0.5f + wave * 0.22f - panelSeam * 0.2f;
                    met = 0.42f * (1 - rust * 0.85f);
                    smo = 0.28f * (1 - rust * 0.6f);
                }
                else if (mode == 1) // market_terrazzo (dusty warm cream & terracotta riser tile)
                {
                    int tx = (int)(u * 6f), ty = (int)(v * 6f);
                    float fu = (u * 6f) % 1f, fv = (v * 6f) % 1f;
                    bool grout = fu < 0.055f || fv < 0.055f;
                    if (grout) { r = 56; g = 50; b = 45; h = 0.18f; smo = 0.22f; }
                    else
                    {
                        float spec = Hash(x, y, 419);
                        float chip = spec > 0.90f ? 1f : (spec < 0.08f ? -1f : 0f);
                        bool alt = ((tx + ty) % 2) == 0;
                        r = (alt ? 156 : 138) + (n2 - 0.5f) * 18 + chip * 22;
                        g = (alt ? 138 : 112) + (n2 - 0.5f) * 16 + chip * 14;
                        b = (alt ? 114 : 90)  + (n2 - 0.5f) * 14 + chip * 10;
                        r *= (1 - damp * 0.35f); g *= (1 - damp * 0.34f); b *= (1 - damp * 0.30f);
                        h = 0.58f + n2 * 0.08f; smo = 0.38f + damp * 0.22f;
                    }
                }
                else if (mode == 2) // plaster_worn_teal (Egyptian dado green-teal over ochre plaster)
                {
                    bool dado = v > 0.58f + (n1 - 0.5f) * 0.03f;
                    float peel = Fbm(u, v, 6, 4, 521);
                    if (dado && peel < 0.72f)
                    {
                        r = 56 + (n1 - 0.5f) * 20; g = 92 + (n1 - 0.5f) * 22; b = 88 + (n1 - 0.5f) * 20;
                        h = 0.62f + n2 * 0.14f; smo = 0.30f + damp * 0.20f;
                    }
                    else
                    {
                        r = 166 + (n1 - 0.5f) * 28; g = 144 + (n1 - 0.5f) * 22; b = 114 + (n1 - 0.5f) * 18;
                        h = 0.54f + n2 * 0.18f; smo = 0.16f + damp * 0.18f;
                    }
                    float grime = (streak > 0.54f ? (streak - 0.54f) * 1.25f : 0f) + damp * 0.38f;
                    r *= (1 - grime * 0.42f); g *= (1 - grime * 0.40f); b *= (1 - grime * 0.36f);
                }
                else if (mode == 3) // wood_slat_crate (slotted fruit crate slats)
                {
                    int slat = (int)(v * 5f);
                    float fy = (v * 5f) - slat;
                    float grain = Fbm(u * 1.2f, v * 12f, 8, 3, slat * 41 + 9);
                    bool gap = fy < 0.16f || Math.Abs(u - 0.04f) < 0.015f || Math.Abs(u - 0.96f) < 0.015f;
                    if (gap) { r = 38; g = 28; b = 20; h = 0.12f; smo = 0.10f; }
                    else
                    {
                        float sv = Hash(slat, 11, 277);
                        r = 128 + sv * 26 + (grain - 0.5f) * 32;
                        g = 96  + sv * 18 + (grain - 0.5f) * 24;
                        b = 60  + sv * 14 + (grain - 0.5f) * 16;
                        h = 0.60f + grain * 0.22f; smo = 0.16f;
                    }
                }

                alb[p+0] = B(b); alb[p+1] = B(g); alb[p+2] = B(r); alb[p+3] = 255;
                ms[p+0]  = 0;    ms[p+1]  = 0;    ms[p+2]  = B(met * 255); ms[p+3] = B(smo * 255);
                ht[i] = h;
            }
        }
        Save(System.IO.Path.Combine(dir, name + "_albedo.png"), size, size, alb);
        Save(System.IO.Path.Combine(dir, name + "_ms.png"), size, size, ms);
        SaveNormal(System.IO.Path.Combine(dir, name + "_normal.png"), size, size, ht, 2.0f);
    }

    public static void GenWearAtlas(string path, int size)
    {
        // Reusable 4-quadrant alpha wear/grime/fastener atlas
        byte[] bgra = new byte[size * size * 4];
        int half = size / 2;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool right = x >= half;
                bool bot = y >= half;
                float u = (x % half) / (float)half;
                float v = (y % half) / (float)half;
                float dx = u * 2f - 1f, dy = v * 2f - 1f;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float n = Fbm(u, v, 4, 4, (right ? 19 : 7) + (bot ? 31 : 3));
                float r = 40, g = 34, b = 28, a = 0;

                if (!right && !bot) // Q1: peeling plaster / grime patch
                {
                    float mask = Math.Max(0, Math.Min(1, (1.0f - d - (0.5f - n) * 0.45f) * 2.2f));
                    r = 104 + n * 30; g = 60 + n * 18; b = 46 + n * 14; a = mask * 0.85f;
                }
                else if (right && !bot) // Q2: rain drip / rust streaks
                {
                    float s = Fbm(u * 4.5f, v * 0.55f, 8, 3, 613);
                    float edge = (float)Math.Sin(u * Math.PI) * (1f - v * 0.85f);
                    r = 72; g = 42; b = 30; a = Math.Max(0, (s - 0.46f) * 2.4f) * Math.Max(0, edge) * 0.82f;
                }
                else if (!right && bot) // Q3: damp / tire scuff patch
                {
                    float scuff = Math.Max(0, Math.Min(1, (1.0f - Math.Abs(dy) * 1.15f) * (1.0f - Math.Abs(dx) * 0.9f) * (0.4f + n)));
                    r = 24; g = 24; b = 26; a = scuff * 0.78f;
                }
                else // Q4: riveted corner metal patch
                {
                    bool plate = Math.Abs(dx) < 0.78f && Math.Abs(dy) < 0.72f;
                    bool border = Math.Abs(dx) > 0.72f || Math.Abs(dy) > 0.66f;
                    if (plate)
                    {
                        r = 66 + n * 24; g = 70 + n * 24; b = 74 + n * 22; a = 0.92f;
                        if (border) { r *= 0.55f; g *= 0.55f; b *= 0.55f; }
                        // Corner fasteners
                        foreach (float rx in new[] { -0.60f, 0.60f })
                            foreach (float ry in new[] { -0.54f, 0.54f })
                                if ((dx - rx) * (dx - rx) + (dy - ry) * (dy - ry) < 0.008f)
                                { r = 36; g = 34; b = 32; }
                    }
                }
                int idx = (y * size + x) * 4;
                bgra[idx+0] = B(b); bgra[idx+1] = B(g); bgra[idx+2] = B(r); bgra[idx+3] = B(a * 255f);
            }
        }
        Save(path, size, size, bgra);
    }
}
"@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing

Write-Output "Generating Phase 3 PBR surfaces & reusable wear atlas..."
[P3Tex]::GenSurface($surfaceDir, "corrugated_roof_soft", 512, 0)
[P3Tex]::GenSurface($surfaceDir, "market_terrazzo",      512, 1)
[P3Tex]::GenSurface($surfaceDir, "plaster_worn_teal",    512, 2)
[P3Tex]::GenSurface($surfaceDir, "wood_slat_crate",      512, 3)
[P3Tex]::GenWearAtlas((Join-Path $surfaceDir "wear_atlas_albedo.png"), 512)

function HexColor([string]$hex) { return [System.Drawing.ColorTranslator]::FromHtml($hex) }
$signsJson = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot "signs_phase3.json"), [System.Text.Encoding]::UTF8) | ConvertFrom-Json
$rng = New-Object System.Random(20060518)

foreach ($sg in $signsJson) {
    Write-Output "Generating Phase 3 sign: $($sg.id)"
    $w = [int]$sg.w; $h = [int]$sg.h
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $bg = HexColor $sg.bg; $fg = HexColor $sg.fg; $ac = HexColor $sg.accent; $bd = HexColor $sg.border
    $g.Clear($bg)

    if ($sg.style -eq "hazard") {
        $sb = New-Object System.Drawing.SolidBrush($ac)
        for ($sx = -$h; $sx -lt ($w + $h); $sx += 72) {
            $pts = [System.Drawing.Point[]]@(
                (New-Object System.Drawing.Point($sx, 0)),
                (New-Object System.Drawing.Point(($sx + 34), 0)),
                (New-Object System.Drawing.Point(($sx + 2), 34)),
                (New-Object System.Drawing.Point(($sx - 32), 34))
            )
            $g.FillPolygon($sb, $pts)
            $pts2 = [System.Drawing.Point[]]@(
                (New-Object System.Drawing.Point($sx, $h)),
                (New-Object System.Drawing.Point(($sx + 34), $h)),
                (New-Object System.Drawing.Point(($sx + 66), ($h - 34))),
                (New-Object System.Drawing.Point(($sx + 32), ($h - 34)))
            )
            $g.FillPolygon($sb, $pts2)
        }
    }
    elseif ($sg.style -eq "enamel" -or $sg.style -eq "painted") {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush($ac)), 20, $h - 26, $w - 40, 8)
    }
    elseif ($sg.style -eq "chalk") {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush($ac)), 28, 128, $w - 56, 5)
    }

    $g.DrawRectangle((New-Object System.Drawing.Pen($bd, [Math]::Max(6, [int]($h * 0.028)))), 10, 10, $w - 20, $h - 20)

    # Corner mounting bolts
    $boltBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 42, 38, 32))
    foreach ($bx in @(24, ($w - 34))) { foreach ($by in @(24, ($h - 34))) { $g.FillEllipse($boltBrush, $bx, $by, 9, 9) } }

    $noWrap = New-Object System.Drawing.StringFormat([System.Drawing.StringFormatFlags]::DirectionRightToLeft -bor [System.Drawing.StringFormatFlags]::NoWrap)
    $noWrap.Alignment = [System.Drawing.StringAlignment]::Center
    $noWrap.LineAlignment = [System.Drawing.StringAlignment]::Center

    $tSize = if ($sg.style -eq "chalk") { 44 } else { [int]($h * 0.24) }
    $tFont = New-Object System.Drawing.Font([string]$sg.font, $tSize, [System.Drawing.FontStyle]::Bold)
    while ($g.MeasureString([string]$sg.title, $tFont, 2000, $noWrap).Width -gt ($w - 72) -and $tSize -gt 16) {
        $tSize -= 2; $tFont.Dispose()
        $tFont = New-Object System.Drawing.Font([string]$sg.font, $tSize, [System.Drawing.FontStyle]::Bold)
    }
    $sSize = if ($sg.style -eq "chalk") { 26 } else { [int]([Math]::Max(18, $h * 0.115)) }
    $sFont = New-Object System.Drawing.Font("Tahoma", $sSize, [System.Drawing.FontStyle]::Regular)
    while ($g.MeasureString([string]$sg.sub, $sFont, 2000, $noWrap).Width -gt ($w - 64) -and $sSize -gt 14) {
        $sSize -= 2; $sFont.Dispose()
        $sFont = New-Object System.Drawing.Font("Tahoma", $sSize, [System.Drawing.FontStyle]::Regular)
    }
    $tBrush = New-Object System.Drawing.SolidBrush($fg)
    $sBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(232, $fg.R, $fg.G, $fg.B))

    if ($sg.style -eq "chalk") {
        $g.DrawString([string]$sg.title, $tFont, (New-Object System.Drawing.SolidBrush($ac)), (New-Object System.Drawing.RectangleF(24.0, 26.0, [single]($w - 48), 96.0)), $noWrap)
        $g.DrawString([string]$sg.sub, $sFont, $tBrush, (New-Object System.Drawing.RectangleF(24.0, 152.0, [single]($w - 48), 186.0)), $noWrap)
    }
    elseif ($sg.style -eq "hazard") {
        $g.DrawString([string]$sg.title, $tFont, $tBrush, (New-Object System.Drawing.RectangleF(24.0, 44.0, [single]($w - 48), 104.0)), $noWrap)
        $g.DrawString([string]$sg.sub, $sFont, $sBrush, (New-Object System.Drawing.RectangleF(24.0, 150.0, [single]($w - 48), 64.0)), $noWrap)
    }
    else {
        $g.DrawString([string]$sg.title, $tFont, $tBrush, (New-Object System.Drawing.RectangleF(24.0, 18.0, [single]($w - 48), [single]($h * 0.56))), $noWrap)
        $g.DrawString([string]$sg.sub, $sFont, $sBrush, (New-Object System.Drawing.RectangleF(24.0, [single]($h * 0.58), [single]($w - 48), [single]($h * 0.28))), $noWrap)
    }

    # Subtle grime drips & speckling
    for ($k = 0; $k -lt 64; $k++) {
        $gx = $rng.Next(0, $w); $gy = $rng.Next(0, [int]($h * 0.4)); $gw = $rng.Next(1, 3); $gh = $rng.Next(14, [int]($h * 0.55))
        $dr = New-Object System.Drawing.Rectangle($gx, $gy, $gw, $gh)
        $rb = New-Object System.Drawing.Drawing2D.LinearGradientBrush($dr, [System.Drawing.Color]::FromArgb($rng.Next(6, 18), 42, 32, 22), [System.Drawing.Color]::FromArgb(0, 42, 32, 22), 90.0)
        $g.FillRectangle($rb, $dr); $rb.Dispose()
    }
    $bmp.Save((Join-Path $signDir "$($sg.id).png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}
Write-Output "DONE Phase 3 textures, wear atlas, and Arabic signs!"
