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

public static class P2Tex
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
                float n1 = Fbm(u, v, 4, 4, mode * 73 + 17);
                float n2 = Fbm(u, v, 16, 3, mode * 41 + 9);
                float streak = Fbm(u * 2.5f, v * 0.35f, 8, 3, mode * 23 + 5);
                float r = 128, g = 128, b = 128, met = 0, smo = 0.2f, h = 0.5f;
                float damp = Math.Max(0, (v - 0.72f) / 0.28f);

                if (mode == 0 || mode == 1) // terracotta / sage weathered plaster
                {
                    float br = mode == 0 ? 148 : 112, bg = mode == 0 ? 86 : 124, bb = mode == 0 ? 68 : 108;
                    r = br + (n1 - 0.5f) * 32 + (n2 - 0.5f) * 16;
                    g = bg + (n1 - 0.5f) * 24 + (n2 - 0.5f) * 14;
                    b = bb + (n1 - 0.5f) * 20 + (n2 - 0.5f) * 12;
                    float grime = (streak > 0.54f ? (streak - 0.54f) * 1.4f : 0f) + damp * 0.48f;
                    r *= (1 - grime * 0.45f); g *= (1 - grime * 0.43f); b *= (1 - grime * 0.38f);
                    h = 0.55f + n2 * 0.25f; smo = 0.14f + damp * 0.32f;
                }
                else if (mode == 2) // concrete_unfinished (raw grey rebar-era columns & exposed block)
                {
                    int row = (int)(v * 10f);
                    float by = (v * 10f) - row;
                    float bu = u * 5f + (row % 2) * 0.5f;
                    float bx = bu - (float)Math.Floor(bu);
                    bool mortar = by < 0.08f || bx < 0.04f;
                    float baseV = mortar ? 74 + n2 * 18 : 112 + (n1 - 0.5f) * 28 + (n2 - 0.5f) * 16;
                    r = baseV * 0.96f; g = baseV * 0.98f; b = baseV * 1.01f;
                    h = mortar ? 0.2f : 0.62f + n2 * 0.2f; smo = 0.18f + damp * 0.28f;
                }
                else if (mode == 3) // tile_shopfloor (classic Egyptian checkerboard terrazzo)
                {
                    int tx = (int)(u * 8f), ty = (int)(v * 8f);
                    bool dark = ((tx + ty) % 2) == 0;
                    float fu = (u * 8f) % 1f, fv = (v * 8f) % 1f;
                    bool grout = fu < 0.045f || fv < 0.045f;
                    if (grout) { r = 46; g = 44; b = 42; h = 0.2f; smo = 0.25f; }
                    else
                    {
                        float spec = Hash(x, y, 808) > 0.92f ? 28f : 0f;
                        r = (dark ? 58 : 138) + (n2 - 0.5f) * 18 + spec;
                        g = (dark ? 62 : 130) + (n2 - 0.5f) * 18 + spec;
                        b = (dark ? 64 : 116) + (n2 - 0.5f) * 16 + spec;
                        h = 0.6f + n2 * 0.08f; smo = 0.52f + n1 * 0.18f;
                    }
                }
                else if (mode == 4) // pavement_slab (wet Cairo interlock/flagstone sidewalk)
                {
                    int tx = (int)(u * 6f), ty = (int)(v * 6f);
                    float fu = (u * 6f) % 1f, fv = (v * 6f) % 1f;
                    bool gap = fu < 0.05f || fv < 0.05f;
                    float sv = Hash(tx, ty, 515);
                    if (gap) { r = 38; g = 40; b = 38; h = 0.15f; smo = 0.52f; }
                    else
                    {
                        float puddle = Math.Max(0, Math.Min(1, (n1 - 0.55f) * 4.5f));
                        r = (92 + sv * 22 + (n2 - 0.5f) * 16) * (1 - puddle * 0.30f);
                        g = (90 + sv * 20 + (n2 - 0.5f) * 16) * (1 - puddle * 0.30f);
                        b = (86 + sv * 18 + (n2 - 0.5f) * 14) * (1 - puddle * 0.22f);
                        h = 0.62f + n2 * 0.18f; smo = 0.30f + puddle * 0.52f;
                    }
                }
                alb[p+0] = B(b); alb[p+1] = B(g); alb[p+2] = B(r); alb[p+3] = 255;
                ms[p+0]  = 0;    ms[p+1]  = 0;    ms[p+2]  = B(met * 255); ms[p+3] = B(smo * 255);
                ht[i] = h;
            }
        }
        Save(System.IO.Path.Combine(dir, name + "_albedo.png"), size, size, alb);
        Save(System.IO.Path.Combine(dir, name + "_ms.png"), size, size, ms);
        SaveNormal(System.IO.Path.Combine(dir, name + "_normal.png"), size, size, ht, 2.5f);
    }

    public static void GenOilDecal(string path, int size)
    {
        byte[] bgra = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            float vy = (y / (float)size) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float vx = (x / (float)size) * 2f - 1f;
                float d = (float)Math.Sqrt(vx * vx + vy * vy);
                float n = Fbm(x / (float)size, y / (float)size, 4, 3, 919);
                float a = Math.Max(0f, Math.Min(1f, (1.0f - d - (0.5f - n) * 0.35f) * 2.1f));
                float sheen = Fbm(x / (float)size * 3f, y / (float)size * 3f, 6, 2, 313);
                int idx = (y * size + x) * 4;
                bgra[idx+0] = B(24 + sheen * 28); // subtle blue-purple oil glint
                bgra[idx+1] = B(18 + (1 - sheen) * 20);
                bgra[idx+2] = B(16 + sheen * 16);
                bgra[idx+3] = B(a * 165f);
            }
        }
        Save(path, size, size, bgra);
    }
}
"@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing

Write-Output "Generating Phase 2 PBR surfaces..."
[P2Tex]::GenSurface($surfaceDir, "plaster_terracotta", 512, 0)
[P2Tex]::GenSurface($surfaceDir, "plaster_sage",       512, 1)
[P2Tex]::GenSurface($surfaceDir, "concrete_unfinished",512, 2)
[P2Tex]::GenSurface($surfaceDir, "tile_shopfloor",     512, 3)
[P2Tex]::GenSurface($surfaceDir, "pavement_slab",      512, 4)
[P2Tex]::GenOilDecal((Join-Path $surfaceDir "asphalt_oil_stain.png"), 256)

# Readable 2006 Analogue Car Gauge Cluster (1024x320)
Write-Output "Generating sign_gauges..."
$gw = 1024; $gh = 320
$gbmp = New-Object System.Drawing.Bitmap($gw, $gh)
$gg = [System.Drawing.Graphics]::FromImage($gbmp)
$gg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$gg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$gg.Clear([System.Drawing.Color]::FromArgb(16, 18, 22))
$ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(200, 120, 126, 134), 4)
$tickPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 232, 220, 195), 3)
$redPen  = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 210, 54, 42), 5)
$needlePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 255, 132, 42), 5)
$lblF = New-Object System.Drawing.Font("Tahoma", 14, [System.Drawing.FontStyle]::Bold)
$smF  = New-Object System.Drawing.Font("Tahoma", 11, [System.Drawing.FontStyle]::Regular)
$txtB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 236, 206, 152))
$dimB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 188, 192, 198))

function DrawDial($cx, $cy, $rad, $label, $maxVal, $needleFrac, $redStart) {
    $gg.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(26, 28, 32))), $cx - $rad, $cy - $rad, $rad * 2, $rad * 2)
    $gg.DrawEllipse($ringPen, $cx - $rad, $cy - $rad, $rad * 2, $rad * 2)
    for ($i = 0; $i -le 10; $i++) {
        $ang = (135.0 + $i * 27.0) * [Math]::PI / 180.0
        $x0 = $cx + [Math]::Cos($ang) * ($rad - 22); $y0 = $cy + [Math]::Sin($ang) * ($rad - 22)
        $x1 = $cx + [Math]::Cos($ang) * ($rad - 6);  $y1 = $cy + [Math]::Sin($ang) * ($rad - 6)
        $pUse = if ($i -ge $redStart) { $redPen } else { $tickPen }
        $gg.DrawLine($pUse, [single]$x0, [single]$y0, [single]$x1, [single]$y1)
        if ($i % 2 -eq 0) {
            $tx = $cx + [Math]::Cos($ang) * ($rad - 42) - 14
            $ty = $cy + [Math]::Sin($ang) * ($rad - 42) - 9
            $gg.DrawString([string][int]($i * $maxVal / 10), $smF, $txtB, [single]$tx, [single]$ty)
        }
    }
    $nAng = (135.0 + $needleFrac * 270.0) * [Math]::PI / 180.0
    $gg.DrawLine($needlePen, [single]$cx, [single]$cy, [single]($cx + [Math]::Cos($nAng)*($rad-24)), [single]($cy + [Math]::Sin($nAng)*($rad-24)))
    $gg.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 62, 66, 72))), $cx - 10, $cy - 10, 20, 20)
    $gg.DrawString($label, $lblF, $dimB, [single]($cx - 32), [single]($cy + $rad * 0.36))
}
DrawDial 260 160 120 "RPM x1000" 8 0.24 8
DrawDial 540 160 126 "KM/H" 180 0.34 11
DrawDial 835 90  70  "FUEL" 100 0.42 11
DrawDial 835 232 68  "TEMP" 120 0.48 8
# Odometer & amber warning LEDs
$gg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(28, 30, 32))), 488, 232, 104, 26)
$gg.DrawString("248917", $lblF, $txtB, 497, 233)
$gbmp.Save((Join-Path $signDir "sign_gauges.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$gg.Dispose(); $gbmp.Dispose()

# 2006 Car Cassette Radio Deck (512x192)
Write-Output "Generating sign_radio_deck..."
$rw = 512; $rh = 192
$rbmp = New-Object System.Drawing.Bitmap($rw, $rh)
$rg = [System.Drawing.Graphics]::FromImage($rbmp)
$rg.Clear([System.Drawing.Color]::FromArgb(26, 28, 30))
$rg.DrawRectangle((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180, 90, 94, 100), 4)), 6, 6, $rw - 12, $rh - 12)
# Cassette slot
$rg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(12, 12, 14))), 44, 34, 230, 48)
$rg.DrawRectangle((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 140, 140, 140), 2)), 44, 34, 230, 48)
# Amber LCD tuner
$rg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(72, 42, 14))), 300, 34, 172, 48)
$rg.DrawString("FM 98.2", (New-Object System.Drawing.Font("Consolas", 22, [System.Drawing.FontStyle]::Bold)), (New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 186, 82))), 314, 42)
# Tactile buttons & rotary knob
for ($b = 0; $b -lt 6; $b++) {
    $rg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(52, 56, 62))), 44 + $b * 54, 114, 44, 36)
}
$rg.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(42, 45, 50))), 398, 102, 62, 62)
$rg.DrawEllipse((New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180, 120, 124, 128), 3)), 398, 102, 62, 62)
$rbmp.Save((Join-Path $signDir "sign_radio_deck.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$rg.Dispose(); $rbmp.Dispose()

# Generate Phase 2 RTL Egyptian Arabic signs
function HexColor([string]$hex) { return [System.Drawing.ColorTranslator]::FromHtml($hex) }
$signsJson = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot "signs_phase2.json"), [System.Text.Encoding]::UTF8) | ConvertFrom-Json
$rng = New-Object System.Random(20060517)

foreach ($sg in $signsJson) {
    Write-Output "Generating sign: $($sg.id)"
    $w = [int]$sg.w; $h = [int]$sg.h
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $bg = HexColor $sg.bg; $fg = HexColor $sg.fg; $ac = HexColor $sg.accent; $bd = HexColor $sg.border
    $g.Clear($bg)

    if ($sg.style -eq "timetable") {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush($ac)), 0, 0, $w, 138)
        $linePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 48, 56, 62), 2)
        for ($row = 0; $row -lt 8; $row++) {
            $yy = 218 + $row * 64
            $g.DrawLine($linePen, 32, $yy, $w - 32, $yy)
            $hr = 4 + [int][Math]::Floor($row / 2)
            $mn = ($row % 2) * 30
            $tStr = "{0:D2}:{1:D2}   -   رحلة {2}" -f $hr, $mn, ($row + 1)
            $bRow = if ($hr -eq 6 -and $mn -eq 0) { [System.Drawing.Color]::FromArgb(255, 168, 38, 28) } else { $fg }
            $g.DrawString($tStr, (New-Object System.Drawing.Font("Tahoma", 22, [System.Drawing.FontStyle]::Bold)), (New-Object System.Drawing.SolidBrush($bRow)), 64, $yy + 14)
        }
    }
    elseif ($sg.style -eq "poster") {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush($ac)), 24, 24, $w - 48, 180)
        $g.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(65, 255, 240, 200))), 96, 260, 320, 320)
    }
    elseif ($sg.style -eq "enamel" -or $sg.style -eq "stencil") {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush($ac)), 24, $h - 30, $w - 48, 10)
    }

    $g.DrawRectangle((New-Object System.Drawing.Pen($bd, [Math]::Max(6, [int]($h * 0.025)))), 12, 12, $w - 24, $h - 24)
    $noWrap = New-Object System.Drawing.StringFormat([System.Drawing.StringFormatFlags]::DirectionRightToLeft -bor [System.Drawing.StringFormatFlags]::NoWrap)
    $noWrap.Alignment = [System.Drawing.StringAlignment]::Center
    $noWrap.LineAlignment = [System.Drawing.StringAlignment]::Center

    $tSize = if ($sg.style -eq "poster" -or $sg.style -eq "timetable") { 40 } else { [int]($h * 0.21) }
    $tFont = New-Object System.Drawing.Font([string]$sg.font, $tSize, [System.Drawing.FontStyle]::Bold)
    while ($g.MeasureString([string]$sg.title, $tFont, 2000, $noWrap).Width -gt ($w - 84) -and $tSize -gt 16) {
        $tSize -= 2; $tFont.Dispose()
        $tFont = New-Object System.Drawing.Font([string]$sg.font, $tSize, [System.Drawing.FontStyle]::Bold)
    }
    $sSize = [int]([Math]::Max(16, $h * 0.085))
    $sFont = New-Object System.Drawing.Font("Tahoma", $sSize, [System.Drawing.FontStyle]::Regular)
    while ($g.MeasureString([string]$sg.sub, $sFont, 2000, $noWrap).Width -gt ($w - 72) -and $sSize -gt 14) {
        $sSize -= 2; $sFont.Dispose()
        $sFont = New-Object System.Drawing.Font("Tahoma", $sSize, [System.Drawing.FontStyle]::Regular)
    }
    $tCol = if ($sg.style -eq "timetable") { [System.Drawing.Color]::FromArgb(245, 242, 232) } elseif ($sg.style -eq "poster") { [System.Drawing.Color]::FromArgb(24, 24, 28) } else { $fg }
    $sCol = if ($sg.style -eq "timetable") { $fg } else { [System.Drawing.Color]::FromArgb(230, $fg.R, $fg.G, $fg.B) }
    if ($sg.style -eq "poster") {
        $g.DrawString([string]$sg.title, $tFont, (New-Object System.Drawing.SolidBrush($tCol)), (New-Object System.Drawing.RectangleF(32.0, 42.0, [single]($w - 64), 140.0)), $noWrap)
        $g.DrawString([string]$sg.sub, $sFont, (New-Object System.Drawing.SolidBrush($sCol)), (New-Object System.Drawing.RectangleF(32.0, 610.0, [single]($w - 64), 96.0)), $noWrap)
    }
    elseif ($sg.style -eq "timetable") {
        $g.DrawString([string]$sg.title, $tFont, (New-Object System.Drawing.SolidBrush($tCol)), (New-Object System.Drawing.RectangleF(24.0, 20.0, [single]($w - 48), 96.0)), $noWrap)
        $g.DrawString([string]$sg.sub, (New-Object System.Drawing.Font("Tahoma", 19, [System.Drawing.FontStyle]::Bold)), (New-Object System.Drawing.SolidBrush($sCol)), (New-Object System.Drawing.RectangleF(24.0, 152.0, [single]($w - 48), 52.0)), $noWrap)
    }
    else {
        $g.DrawString([string]$sg.title, $tFont, (New-Object System.Drawing.SolidBrush($tCol)), (New-Object System.Drawing.RectangleF(32.0, 18.0, [single]($w - 64), [single]($h * 0.56))), $noWrap)
        $g.DrawString([string]$sg.sub, $sFont, (New-Object System.Drawing.SolidBrush($sCol)), (New-Object System.Drawing.RectangleF(32.0, [single]($h * 0.60), [single]($w - 64), [single]($h * 0.28))), $noWrap)
    }

    # Subtle weathering drips
    for ($k = 0; $k -lt 70; $k++) {
        $gx = $rng.Next(0, $w); $gy = $rng.Next(0, [int]($h * 0.45)); $gw = $rng.Next(1, 3); $gh = $rng.Next(16, [int]($h * 0.55))
        $dr = New-Object System.Drawing.Rectangle($gx, $gy, $gw, $gh)
        $rb = New-Object System.Drawing.Drawing2D.LinearGradientBrush($dr, [System.Drawing.Color]::FromArgb($rng.Next(6, 20), 42, 32, 22), [System.Drawing.Color]::FromArgb(0, 42, 32, 22), 90.0)
        $g.FillRectangle($rb, $dr); $rb.Dispose()
    }
    $bmp.Save((Join-Path $signDir "$($sg.id).png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}
Write-Output "DONE Phase 2 textures and signs!"
