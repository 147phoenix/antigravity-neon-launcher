using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class IconGen
{
    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "antigravity-neon.ico";
        int[] sizes = new int[] { 256, 64, 48, 32, 16 };
        byte[][] pngBuffers = new byte[sizes.Length][];

        for (int i = 0; i < sizes.Length; i++)
        {
            using (Bitmap bmp = RenderIcon(sizes[i]))
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                pngBuffers[i] = ms.ToArray();
            }
        }

        using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);

            int offset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(pngBuffers[i].Length);
                bw.Write(offset);
                offset += pngBuffers[i].Length;
            }

            for (int i = 0; i < sizes.Length; i++)
            {
                bw.Write(pngBuffers[i]);
            }
        }
    }

    static Bitmap RenderIcon(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            float pad = size * 0.06f;
            float boxSize = size - pad * 2f;
            float radius = size * 0.23f;

            // Soft white-pearl rounded card background
            using (GraphicsPath bgPath = RoundedRect(new RectangleF(pad, pad, boxSize, boxSize), radius))
            {
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(size, size),
                    Color.FromArgb(255, 253, 253, 255),
                    Color.FromArgb(255, 240, 241, 250)))
                {
                    g.FillPath(bgBrush, bgPath);
                }

                using (LinearGradientBrush borderBrush = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(size, size),
                    Color.FromArgb(160, 79, 172, 254),
                    Color.FromArgb(160, 155, 114, 203)))
                using (Pen borderPen = new Pen(borderBrush, Math.Max(1.0f, size * 0.024f)))
                {
                    g.DrawPath(borderPen, bgPath);
                }
            }

            // Antigravity Arch normalized from 180x180 SVG space
            float scale = size / 180f;
            using (GraphicsPath arch = new GraphicsPath())
            {
                arch.StartFigure();
                arch.AddBezier(
                    144.248f * scale, 149.062f * scale,
                    151.748f * scale, 154.688f * scale,
                    162.998f * scale, 150.938f * scale,
                    152.685f * scale, 140.625f * scale);
                arch.AddBezier(
                    152.685f * scale, 140.625f * scale,
                    121.748f * scale, 110.625f * scale,
                    128.310f * scale, 28.125f * scale,
                    89.8727f * scale, 28.125f * scale);
                arch.AddBezier(
                    89.8727f * scale, 28.125f * scale,
                    51.4352f * scale, 28.125f * scale,
                    57.9977f * scale, 110.625f * scale,
                    27.0602f * scale, 140.625f * scale);
                arch.AddBezier(
                    27.0602f * scale, 140.625f * scale,
                    15.8102f * scale, 151.875f * scale,
                    27.9977f * scale, 154.688f * scale,
                    35.4977f * scale, 149.062f * scale);
                arch.AddBezier(
                    35.4977f * scale, 149.062f * scale,
                    64.5602f * scale, 129.375f * scale,
                    62.6852f * scale, 94.6875f * scale,
                    89.8727f * scale, 94.6875f * scale);
                arch.AddBezier(
                    89.8727f * scale, 94.6875f * scale,
                    117.060f * scale, 94.6875f * scale,
                    115.185f * scale, 129.375f * scale,
                    144.248f * scale, 149.062f * scale);
                arch.CloseFigure();

                using (LinearGradientBrush nebula = new LinearGradientBrush(
                    new PointF(size * 0.14f, size * 0.14f),
                    new PointF(size * 0.86f, size * 0.86f),
                    Color.FromArgb(255, 0, 242, 254),
                    Color.FromArgb(255, 217, 101, 112)))
                {
                    ColorBlend cb = new ColorBlend(5);
                    cb.Colors = new Color[]
                    {
                        Color.FromArgb(255, 0, 242, 254),
                        Color.FromArgb(255, 79, 172, 254),
                        Color.FromArgb(255, 123, 97, 255),
                        Color.FromArgb(255, 155, 114, 203),
                        Color.FromArgb(255, 217, 101, 112)
                    };
                    cb.Positions = new float[] { 0.0f, 0.25f, 0.52f, 0.78f, 1.0f };
                    nebula.InterpolationColors = cb;
                    g.FillPath(nebula, arch);
                }
            }
        }
        return bmp;
    }

    static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        float d = radius * 2f;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
