param(
    [string]$OutputIcoPath = "",
    [string]$PreviewPngPath = ""
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if ([string]::IsNullOrEmpty($OutputIcoPath)) {
    $OutputIcoPath = Join-Path $repoRoot "assets\app.ico"
}
$outDir = Split-Path -Parent $OutputIcoPath
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class DigiFlowIconBuilder
{
    public static Bitmap RenderMaster512()
    {
        const int S = 512;
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.Clear(Color.Transparent);

            // 1. Soft drop shadow under rounded squircle
            using (GraphicsPath shadowPath = RoundedRect(new RectangleF(28f, 36f, 448f, 448f), 104f))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(72, 0, 0, 0)))
            {
                g.FillPath(shadowBrush, shadowPath);
            }

            // 2. Main squircle body (Deep Midnight Slate -> Royal Indigo-Sapphire -> Cyan-Teal)
            RectangleF bodyRect = new RectangleF(24f, 24f, 448f, 448f);
            using (GraphicsPath bodyPath = RoundedRect(bodyRect, 104f))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    new PointF(24f, 24f),
                    new PointF(472f, 472f),
                    Color.FromArgb(255, 13, 25, 48),
                    Color.FromArgb(255, 14, 105, 138)))
                {
                    ColorBlend cb = new ColorBlend();
                    cb.Positions = new float[] { 0f, 0.52f, 1f };
                    cb.Colors = new Color[]
                    {
                        Color.FromArgb(255, 15, 23, 42),
                        Color.FromArgb(255, 29, 78, 216),
                        Color.FromArgb(255, 14, 116, 144)
                    };
                    bg.InterpolationColors = cb;
                    g.FillPath(bg, bodyPath);
                }

                // Subtle upper glass sheen clipped to squircle
                Region oldClip = g.Clip;
                g.SetClip(bodyPath);
                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    new PointF(24f, 20f),
                    new PointF(24f, 250f),
                    Color.FromArgb(46, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255)))
                {
                    g.FillEllipse(sheen, new RectangleF(-40f, -90f, 580f, 300f));
                }
                g.Clip = oldClip;

                // Crisp luminous sky-cyan rim border
                using (Pen borderPen = new Pen(Color.FromArgb(170, 56, 189, 248), 7f))
                {
                    borderPen.Alignment = PenAlignment.Inset;
                    g.DrawPath(borderPen, bodyPath);
                }
            }

            // 3. Enterprise ERP Data-Grid / Flow Card Motif (Zero company initials!)
            // Subtle shadow under structured rows
            using (SolidBrush rowShadow = new SolidBrush(Color.FromArgb(65, 5, 10, 24)))
            {
                using (GraphicsPath s1 = RoundedRect(new RectangleF(96f, 114f, 296f, 48f), 20f)) g.FillPath(rowShadow, s1);
                using (GraphicsPath s2 = RoundedRect(new RectangleF(96f, 190f, 260f, 44f), 18f)) g.FillPath(rowShadow, s2);
                using (GraphicsPath s3 = RoundedRect(new RectangleF(96f, 262f, 210f, 44f), 18f)) g.FillPath(rowShadow, s3);
                using (GraphicsPath s4 = RoundedRect(new RectangleF(96f, 334f, 168f, 44f), 18f)) g.FillPath(rowShadow, s4);
            }

            // Top Gold ERP Header Bar (representing ERP table header)
            using (LinearGradientBrush goldBrush = new LinearGradientBrush(
                new PointF(96f, 104f),
                new PointF(392f, 152f),
                Color.FromArgb(255, 253, 224, 71),
                Color.FromArgb(255, 245, 158, 11)))
            using (GraphicsPath headerBar = RoundedRect(new RectangleF(96f, 106f, 296f, 48f), 20f))
            {
                g.FillPath(goldBrush, headerBar);
            }

            // Row 1: Crisp Ice-White active data row (checkbox pill + line bar)
            using (SolidBrush whiteRow = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
            {
                using (GraphicsPath dot1 = RoundedRect(new RectangleF(96f, 182f, 44f, 44f), 16f)) g.FillPath(whiteRow, dot1);
                using (GraphicsPath line1 = RoundedRect(new RectangleF(158f, 182f, 204f, 44f), 18f)) g.FillPath(whiteRow, line1);
            }

            // Row 2: Crisp Ice-White second data row
            using (SolidBrush whiteRow2 = new SolidBrush(Color.FromArgb(228, 241, 245, 249)))
            {
                using (GraphicsPath dot2 = RoundedRect(new RectangleF(96f, 254f, 44f, 44f), 16f)) g.FillPath(whiteRow2, dot2);
                using (GraphicsPath line2 = RoundedRect(new RectangleF(158f, 254f, 152f, 44f), 18f)) g.FillPath(whiteRow2, line2);
            }

            // Row 3: Luminous Sky-Cyan third data row flowing into the automation badge
            using (SolidBrush cyanRow3 = new SolidBrush(Color.FromArgb(215, 125, 211, 252)))
            {
                using (GraphicsPath dot3 = RoundedRect(new RectangleF(96f, 326f, 44f, 44f), 16f)) g.FillPath(cyanRow3, dot3);
                using (GraphicsPath line3 = RoundedRect(new RectangleF(158f, 326f, 112f, 44f), 18f)) g.FillPath(cyanRow3, line3);
            }

            // 4. Bottom-right Emerald Automation Action Badge (⚡ / ▶)
            RectangleF badgeOuter = new RectangleF(282f, 282f, 208f, 208f);
            RectangleF badgeInner = new RectangleF(298f, 298f, 176f, 176f);

            using (SolidBrush cutoutBrush = new SolidBrush(Color.FromArgb(255, 15, 23, 42)))
            {
                g.FillEllipse(cutoutBrush, badgeOuter);
            }

            using (LinearGradientBrush emBrush = new LinearGradientBrush(
                new PointF(298f, 298f),
                new PointF(474f, 474f),
                Color.FromArgb(255, 52, 211, 153),
                Color.FromArgb(255, 21, 128, 61)))
            {
                ColorBlend ecb = new ColorBlend();
                ecb.Positions = new float[] { 0f, 0.45f, 1f };
                ecb.Colors = new Color[]
                {
                    Color.FromArgb(255, 74, 222, 128),
                    Color.FromArgb(255, 22, 163, 74),
                    Color.FromArgb(255, 21, 128, 61)
                };
                emBrush.InterpolationColors = ecb;
                g.FillEllipse(emBrush, badgeInner);
            }

            using (Pen emRim = new Pen(Color.FromArgb(145, 187, 247, 208), 5f))
            {
                g.DrawEllipse(emRim, new RectangleF(301f, 301f, 170f, 170f));
            }

            // Crisp white Fast-Automation Bolt / Play Arrow inside emerald badge
            PointF[] playPts = new PointF[]
            {
                new PointF(360f, 340f),
                new PointF(438f, 386f),
                new PointF(360f, 432f)
            };
            using (GraphicsPath playPath = new GraphicsPath())
            {
                playPath.AddPolygon(playPts);
                using (SolidBrush whiteBrush = new SolidBrush(Color.White))
                {
                    g.FillPath(whiteBrush, playPath);
                }
                using (Pen softJoin = new Pen(Color.White, 10f))
                {
                    softJoin.LineJoin = LineJoin.Round;
                    g.DrawPath(softJoin, playPath);
                }
            }
        }
        return bmp;
    }

    public static Bitmap Downscale(Bitmap master, int size)
    {
        var dst = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.Clear(Color.Transparent);
            g.DrawImage(master, new Rectangle(0, 0, size, size), new Rectangle(0, 0, master.Width, master.Height), GraphicsUnit.Pixel);
        }
        return dst;
    }

    public static void WriteMultiSizeIco(string outputPath)
    {
        int[] sizes = new int[] { 16, 24, 32, 48, 64, 256 };
        var frames = new List<byte[]>();

        using (Bitmap master = RenderMaster512())
        {
            foreach (int sz in sizes)
            {
                using (Bitmap resized = Downscale(master, sz))
                {
                    if (sz == 256)
                    {
                        using (var ms = new MemoryStream())
                        {
                            resized.Save(ms, ImageFormat.Png);
                            frames.Add(ms.ToArray());
                        }
                    }
                    else
                    {
                        frames.Add(Encode32BitArgbDib(resized));
                    }
                }
            }
        }

        using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);

            int dataOffset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte dimByte = sz >= 256 ? (byte)0 : (byte)sz;
                bw.Write(dimByte);
                bw.Write(dimByte);
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)frames[i].Length);
                bw.Write((uint)dataOffset);
                dataOffset += frames[i].Length;
            }

            foreach (byte[] payload in frames)
            {
                bw.Write(payload);
            }
        }
    }

    private static byte[] Encode32BitArgbDib(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        int xorStride = w * 4;
        int andRowBytes = ((w + 31) / 32) * 4;

        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write((uint)40);
            bw.Write((int)w);
            bw.Write((int)(h * 2));
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)0);
            bw.Write((uint)(xorStride * h + andRowBytes * h));
            bw.Write((int)0);
            bw.Write((int)0);
            bw.Write((uint)0);
            bw.Write((uint)0);

            for (int y = h - 1; y >= 0; y--)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    bw.Write(c.B);
                    bw.Write(c.G);
                    bw.Write(c.R);
                    bw.Write(c.A);
                }
            }

            for (int y = h - 1; y >= 0; y--)
            {
                byte[] maskRow = new byte[andRowBytes];
                for (int x = 0; x < w; x++)
                {
                    if (bmp.GetPixel(x, y).A == 0)
                    {
                        maskRow[x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
                bw.Write(maskRow);
            }

            return ms.ToArray();
        }
    }

    public static void SavePreviewSheet(string previewPath)
    {
        using (Bitmap master = RenderMaster512())
        using (Bitmap sheet = new Bitmap(760, 340, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sheet))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            using (SolidBrush lightBg = new SolidBrush(Color.FromArgb(241, 245, 249)))
                g.FillRectangle(lightBg, 0, 0, 380, 340);

            using (SolidBrush darkBg = new SolidBrush(Color.FromArgb(18, 24, 38)))
                g.FillRectangle(darkBg, 380, 0, 380, 340);

            using (Bitmap b256 = Downscale(master, 256))
            {
                g.DrawImage(b256, 20, 20, 220, 220);
                g.DrawImage(b256, 400, 20, 220, 220);
            }

            int xLight = 265;
            int xDark = 645;
            int yPos = 24;
            int[] smalls = new int[] { 64, 48, 32, 24, 16 };
            foreach (int sz in smalls)
            {
                using (Bitmap b = Downscale(master, sz))
                {
                    g.DrawImage(b, xLight, yPos, sz, sz);
                    g.DrawImage(b, xDark, yPos, sz, sz);
                    yPos += sz + 18;
                }
            }

            sheet.Save(previewPath, ImageFormat.Png);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180f, 90f);
        path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
        path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }
}
"@

[DigiFlowIconBuilder]::WriteMultiSizeIco($OutputIcoPath)
Write-Host "Generated DigiFlow multi-size ICO: $OutputIcoPath ($((Get-Item $OutputIcoPath).Length) bytes)"

if (-not [string]::IsNullOrEmpty($PreviewPngPath)) {
    [DigiFlowIconBuilder]::SavePreviewSheet($PreviewPngPath)
    Write-Host "Saved preview sheet: $PreviewPngPath"
}
