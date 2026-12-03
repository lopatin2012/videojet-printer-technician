using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class IconGenerator
{
    static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        var d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static Bitmap Draw(int size)
    {
        var bmp = new Bitmap(size, size);
        bmp.SetResolution(96, 96);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float s = size / 256f;

            if (size >= 32)
            {
                using (var path = RoundedRect(10 * s, 18 * s, 236 * s, 228 * s, 52 * s))
                using (var brush = new SolidBrush(Color.FromArgb(45, 4, 18, 36)))
                {
                    g.FillPath(brush, path);
                }
            }

            using (var path = RoundedRect(8 * s, 8 * s, 240 * s, 240 * s, 50 * s))
            using (var brush = new LinearGradientBrush(
                       new PointF(0, 0), new PointF(size, size),
                       Color.FromArgb(11, 42, 74), Color.FromArgb(10, 126, 190)))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(20 * s, 14 * s, 216 * s, 100 * s, 40 * s))
            using (var brush = new LinearGradientBrush(
                       new PointF(0, 14 * s), new PointF(0, 120 * s),
                       Color.FromArgb(55, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(80 * s, 54 * s, 96 * s, 86 * s, 9 * s))
            using (var brush = new SolidBrush(Color.FromArgb(245, 250, 255)))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(94 * s, 70 * s, 68 * s, 12 * s, 6 * s))
            using (var brush = new LinearGradientBrush(
                       new PointF(94 * s, 70 * s), new PointF(162 * s, 82 * s),
                       Color.FromArgb(0, 163, 224), Color.FromArgb(0, 214, 214)))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(46 * s, 112 * s, 164 * s, 92 * s, 16 * s))
            using (var brush = new SolidBrush(Color.White))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(46 * s, 178 * s, 164 * s, 26 * s, 13 * s))
            using (var brush = new SolidBrush(Color.FromArgb(223, 235, 246)))
            {
                g.FillPath(brush, path);
            }

            using (var path = RoundedRect(68 * s, 132 * s, 120 * s, 14 * s, 7 * s))
            using (var brush = new SolidBrush(Color.FromArgb(11, 42, 74)))
            {
                g.FillPath(brush, path);
            }

            using (var brush = new SolidBrush(Color.FromArgb(30, 190, 120)))
            {
                g.FillEllipse(brush, 66 * s, 188 * s, 10 * s, 10 * s);
            }
            using (var brush = new SolidBrush(Color.FromArgb(0, 163, 224)))
            {
                g.FillEllipse(brush, 82 * s, 188 * s, 10 * s, 10 * s);
            }
        }
        return bmp;
    }

    static void Main()
    {
        var root = Directory.GetCurrentDirectory();
        var assets = Path.Combine(root, "assets");
        Directory.CreateDirectory(assets);
        var icoPath = Path.Combine(assets, "app.ico");
        var previewPath = Path.Combine(assets, "app-icon-preview.png");

        var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
        var images = new List<byte[]>();
        foreach (var size in sizes)
        {
            using (var bmp = Draw(size))
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                images.Add(ms.ToArray());
                if (size == 256) bmp.Save(previewPath, ImageFormat.Png);
            }
        }

        using (var fs = File.Create(icoPath))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)images.Count);
            var offset = 6 + 16 * images.Count;
            for (var i = 0; i < images.Count; i++)
            {
                var size = sizes[i];
                bw.Write((byte)(size == 256 ? 0 : size));
                bw.Write((byte)(size == 256 ? 0 : size));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)images[i].Length);
                bw.Write((uint)offset);
                offset += images[i].Length;
            }
            foreach (var data in images) bw.Write(data);
        }

        Console.WriteLine(icoPath);
        Console.WriteLine(previewPath);
    }
}
