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
using System.Runtime.InteropServices;

public static class VonmaxIconBuilder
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

            // 2. Main squircle body (Deep Navy -> Sapphire -> Cyan-Teal)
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
                        Color.FromArgb(255, 26, 62, 132),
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

                // Subtle ERP data row pills cleanly positioned to the right of the 'V' right arm
                using (SolidBrush goldBar = new SolidBrush(Color.FromArgb(225, 250, 204, 21)))
                using (GraphicsPath bar1 = RoundedRect(new RectangleF(348f, 152f, 88f, 22f), 11f))
                {
                    g.FillPath(goldBar, bar1);
                }
                using (SolidBrush cyanBar1 = new SolidBrush(Color.FromArgb(170, 56, 189, 248)))
                using (GraphicsPath bar2 = RoundedRect(new RectangleF(332f, 190f, 104f, 20f), 10f))
                {
                    g.FillPath(cyanBar1, bar2);
                }
                using (SolidBrush cyanBar2 = new SolidBrush(Color.FromArgb(130, 56, 189, 248)))
                using (GraphicsPath bar3 = RoundedRect(new RectangleF(316f, 226f, 120f, 20f), 10f))
                {
                    g.FillPath(cyanBar2, bar3);
                }
                g.Clip = oldClip;

                // Crisp luminous cyan rim border
                using (Pen borderPen = new Pen(Color.FromArgb(165, 56, 189, 248), 7f))
                {
                    borderPen.Alignment = PenAlignment.Inset;
                    g.DrawPath(borderPen, bodyPath);
                }
            }

            // 3. Bold geometric 'V' monogram (for VONMAX) with subtle drop shadow
            PointF[] vPtsShadow = new PointF[]
            {
                new PointF(88f, 118f),
                new PointF(162f, 118f),
                new PointF(224f, 294f),
                new PointF(286f, 118f),
                new PointF(360f, 118f),
                new PointF(258f, 386f),
                new PointF(190f, 386f)
            };
            using (GraphicsPath vShadowPath = new GraphicsPath())
            {
                vShadowPath.AddPolygon(vPtsShadow);
                using (SolidBrush vsb = new SolidBrush(Color.FromArgb(85, 5, 10, 24)))
                {
                    g.FillPath(vsb, vShadowPath);
                }
            }

            PointF[] vPts = new PointF[]
            {
                new PointF(88f, 108f),
                new PointF(162f, 108f),
                new PointF(224f, 284f),
                new PointF(286f, 108f),
                new PointF(360f, 108f),
                new PointF(258f, 376f),
                new PointF(190f, 376f)
            };
            using (GraphicsPath vPath = new GraphicsPath())
            {
                vPath.AddPolygon(vPts);
                using (LinearGradientBrush vb = new LinearGradientBrush(
                    new PointF(88f, 104f),
                    new PointF(258f, 380f),
                    Color.FromArgb(255, 255, 255, 255),
                    Color.FromArgb(255, 218, 232, 248)))
                {
                    g.FillPath(vb, vPath);
                }
            }

            // 4. Bottom-right Emerald Automation Action Badge (▶)
            RectangleF badgeOuter = new RectangleF(286f, 286f, 204f, 204f);
            RectangleF badgeInner = new RectangleF(302f, 302f, 172f, 172f);

            using (SolidBrush cutoutBrush = new SolidBrush(Color.FromArgb(255, 15, 23, 42)))
            {
                g.FillEllipse(cutoutBrush, badgeOuter);
            }

            using (LinearGradientBrush emBrush = new LinearGradientBrush(
                new PointF(302f, 302f),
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

            using (Pen emRim = new Pen(Color.FromArgb(140, 187, 247, 208), 5f))
            {
                g.DrawEllipse(emRim, new RectangleF(305f, 305f, 166f, 166f));
            }

            // Crisp white Play / Automation arrow inside emerald badge
            PointF[] playPts = new PointF[]
            {
                new PointF(362f, 344f),
                new PointF(438f, 388f),
                new PointF(362f, 432f)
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
            // ICONDIR header
            bw.Write((ushort)0);              // idReserved
            bw.Write((ushort)1);              // idType = 1 (ICO)
            bw.Write((ushort)sizes.Length);   // idCount

            int dataOffset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte dimByte = sz >= 256 ? (byte)0 : (byte)sz;
                bw.Write(dimByte);            // bWidth
                bw.Write(dimByte);            // bHeight
                bw.Write((byte)0);            // bColorCount
                bw.Write((byte)0);            // bReserved
                bw.Write((ushort)1);          // wPlanes
                bw.Write((ushort)32);         // wBitCount
                bw.Write((uint)frames[i].Length); // dwBytesInRes
                bw.Write((uint)dataOffset);   // dwImageOffset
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
        int andRowBytes = ((w + 31) / 32) * 4; // DWORD-aligned 1bpp mask row

        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            // BITMAPINFOHEADER (40 bytes)
            bw.Write((uint)40);               // biSize
            bw.Write((int)w);                 // biWidth
            bw.Write((int)(h * 2));           // biHeight (XOR + AND)
            bw.Write((ushort)1);              // biPlanes
            bw.Write((ushort)32);             // biBitCount
            bw.Write((uint)0);                // biCompression = BI_RGB
            bw.Write((uint)(xorStride * h + andRowBytes * h)); // biSizeImage
            bw.Write((int)0);                 // biXPelsPerMeter
            bw.Write((int)0);                 // biYPelsPerMeter
            bw.Write((uint)0);                // biClrUsed
            bw.Write((uint)0);                // biClrImportant

            // Bottom-up BGRA XOR bitmap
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

            // Bottom-up 1bpp AND mask (1 = transparent where A == 0, 0 = opaque/alpha-blended)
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
        int[] sizes = new int[] { 256, 64, 48, 32, 24, 16 };
        using (Bitmap master = RenderMaster512())
        using (Bitmap sheet = new Bitmap(760, 340, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(sheet))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            // Left half: Light Windows Explorer / Titlebar background
            using (SolidBrush lightBg = new SolidBrush(Color.FromArgb(241, 245, 249)))
                g.FillRectangle(lightBg, 0, 0, 380, 340);

            // Right half: Dark Windows 10 Taskbar / Desktop background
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

[VonmaxIconBuilder]::WriteMultiSizeIco($OutputIcoPath)
Write-Host "Generated multi-size ICO: $OutputIcoPath ($((Get-Item $OutputIcoPath).Length) bytes)"

if (-not [string]::IsNullOrEmpty($PreviewPngPath)) {
    [VonmaxIconBuilder]::SavePreviewSheet($PreviewPngPath)
    Write-Host "Saved preview sheet: $PreviewPngPath"
}
