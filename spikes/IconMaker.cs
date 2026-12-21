using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace UsageBarSpikes
{
    // R3: 앱 아이콘(11.1, 확인 3). 어두운 둥근 사각형 위에 사용량 막대 두 줄(위 5시간 파랑, 아래 7일 초록, 6.3 다크 색).
    // 사용법: IconMaker.exe <아이콘 파일> <미리보기 파일>(예: 레포 루트에서 assets\app.ico spikes\bin\icon-preview.png).
    // 크기마다 정수 픽셀에 맞춰 따로 그린다. 256px는 PNG, 나머지는 32비트 BMP로 한 .ico에 담는다.
    // 별·꽃 모양과 Claude 주황색은 쓰지 않는다(2장 5).
    internal static class IconMaker
    {
        private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
        private const int GradientFrom = 40;   // 이보다 작으면 그라데이션이 보이지 않아 라벨 색 단색으로 칠한다

        private static readonly Color Back = Color.FromArgb(0x2B, 0x2B, 0x2B);
        private static readonly Color Edge = Color.FromArgb(0x48, 0x48, 0x48);
        private static readonly Color Track = Blend(Color.White, Back, 0.14);   // 미니 창 다크 막대 바탕 rgba(255,255,255,0.14)
        private static readonly Color FiveFrom = Color.FromArgb(0x00, 0x78, 0xD4);
        private static readonly Color FiveTo = Color.FromArgb(0x60, 0xCD, 0xFF);
        private static readonly Color SevenFrom = Color.FromArgb(0x3A, 0x96, 0x34);
        private static readonly Color SevenTo = Color.FromArgb(0x6C, 0xCB, 0x5F);
        private const double FiveFill = 0.72;
        private const double SevenFill = 0.50;

        private static Color Blend(Color top, Color under, double alpha)
        {
            return Color.FromArgb(
                (int)Math.Round(top.R * alpha + under.R * (1 - alpha)),
                (int)Math.Round(top.G * alpha + under.G * (1 - alpha)),
                (int)Math.Round(top.B * alpha + under.B * (1 - alpha)));
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Bar(Graphics g, Rectangle track, double fill, Color from, Color to, bool gradient)
        {
            float radius = track.Height >= 4 ? track.Height / 2f : 0;
            using (GraphicsPath path = Rounded(track, radius))
            using (var brush = new SolidBrush(Track))
            {
                g.FillPath(brush, path);
            }
            int width = Math.Max(track.Height, (int)Math.Round(track.Width * fill));
            var filled = new Rectangle(track.X, track.Y, width, track.Height);
            using (GraphicsPath path = Rounded(filled, radius))
            {
                if (gradient)
                {
                    using (var brush = new LinearGradientBrush(new Rectangle(track.X - 1, track.Y, width + 2, track.Height), from, to, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(brush, path);
                    }
                }
                else
                {
                    using (var brush = new SolidBrush(to))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }
        }

        private static Bitmap Draw(int size)
        {
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int margin = Math.Max(1, (int)Math.Round(size * 0.0625));
                var box = new RectangleF(margin, margin, size - margin * 2, size - margin * 2);
                using (GraphicsPath path = Rounded(box, size * 0.2f))
                {
                    using (var brush = new SolidBrush(Back))
                    {
                        g.FillPath(brush, path);
                    }
                    if (size >= 24)
                    {
                        float pen = Math.Max(1f, size / 64f);
                        using (var edge = new Pen(Edge, pen))
                        using (GraphicsPath inner = Rounded(new RectangleF(box.X + pen / 2, box.Y + pen / 2, box.Width - pen, box.Height - pen), size * 0.2f - pen / 2))
                        {
                            g.DrawPath(edge, inner);
                        }
                    }
                }
                int pad = Math.Max(2, (int)Math.Round(size * 0.15));
                int barHeight = Math.Max(2, (int)Math.Round(size * 0.14));   // 얇고 길게 해 토글 스위치가 아닌 사용량 막대로 읽히게
                int gap = Math.Max(2, (int)Math.Round(size * 0.14));
                int left = margin + pad;
                int width = size - left * 2;
                int top = (size - (barHeight * 2 + gap)) / 2;
                bool gradient = size >= GradientFrom;
                Bar(g, new Rectangle(left, top, width, barHeight), FiveFill, FiveFrom, FiveTo, gradient);
                Bar(g, new Rectangle(left, top + barHeight + gap, width, barHeight), SevenFill, SevenFrom, SevenTo, gradient);
            }
            return bitmap;
        }

        private static byte[] Png(Bitmap bitmap)
        {
            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }

        // .ico 안의 BMP: BITMAPINFOHEADER(높이는 2배) + 아래에서 위로 BGRA + AND 마스크(모두 0, 알파를 쓴다).
        private static byte[] Bmp(Bitmap bitmap)
        {
            int w = bitmap.Width, h = bitmap.Height;
            int maskStride = ((w + 31) / 32) * 4;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(40);
                writer.Write(w);
                writer.Write(h * 2);
                writer.Write((short)1);
                writer.Write((short)32);
                writer.Write(0);
                writer.Write(w * h * 4 + maskStride * h);
                writer.Write(0);
                writer.Write(0);
                writer.Write(0);
                writer.Write(0);
                for (int y = h - 1; y >= 0; y--)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color c = bitmap.GetPixel(x, y);
                        writer.Write(c.B);
                        writer.Write(c.G);
                        writer.Write(c.R);
                        writer.Write(c.A);
                    }
                }
                writer.Write(new byte[maskStride * h]);
                writer.Flush();
                return stream.ToArray();
            }
        }

        private static void WriteIco(string path, List<KeyValuePair<int, byte[]>> images)
        {
            using (var stream = File.Create(path))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((short)0);
                writer.Write((short)1);
                writer.Write((short)images.Count);
                int offset = 6 + 16 * images.Count;
                foreach (KeyValuePair<int, byte[]> image in images)
                {
                    byte side = (byte)(image.Key >= 256 ? 0 : image.Key);
                    writer.Write(side);
                    writer.Write(side);
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((short)1);
                    writer.Write((short)32);
                    writer.Write(image.Value.Length);
                    writer.Write(offset);
                    offset += image.Value.Length;
                }
                foreach (KeyValuePair<int, byte[]> image in images)
                {
                    writer.Write(image.Value);
                }
            }
        }

        // 크기별 1배와 4배(64px 이하), 다크·라이트 바탕 두 줄.
        private static void Preview(string path, Dictionary<int, Bitmap> icons)
        {
            const int pad = 16;
            int width = pad;
            foreach (int size in Sizes)
            {
                width += size + pad;
                if (size <= 64) width += size * 4 + pad;
            }
            int rowHeight = 256 + pad * 2;
            using (var sheet = new Bitmap(width, rowHeight * 2, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                using (var dark = new SolidBrush(Color.FromArgb(0x20, 0x20, 0x20)))
                using (var light = new SolidBrush(Color.FromArgb(0xF3, 0xF3, 0xF3)))
                {
                    g.FillRectangle(dark, 0, 0, width, rowHeight);
                    g.FillRectangle(light, 0, rowHeight, width, rowHeight);
                }
                for (int row = 0; row < 2; row++)
                {
                    int x = pad;
                    int baseY = row * rowHeight + pad;
                    foreach (int size in Sizes)
                    {
                        Bitmap icon = icons[size];
                        g.DrawImage(icon, new Rectangle(x, baseY, size, size), 0, 0, size, size, GraphicsUnit.Pixel);
                        x += size + pad;
                        if (size <= 64)
                        {
                            g.DrawImage(icon, new Rectangle(x, baseY, size * 4, size * 4), 0, 0, size, size, GraphicsUnit.Pixel);
                            x += size * 4 + pad;
                        }
                    }
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        private static int Main(string[] args)
        {
            // 기본 경로를 두지 않는다. 실행한 폴더에 따라 엉뚱한 곳에 쓰지 않게 두 경로를 꼭 받는다.
            if (args.Length != 2)
            {
                Console.Error.WriteLine("usage: IconMaker.exe <app.ico> <preview.png>");
                return 2;
            }
            string icoPath = Path.GetFullPath(args[0]);
            string previewPath = Path.GetFullPath(args[1]);
            Directory.CreateDirectory(Path.GetDirectoryName(icoPath));
            Directory.CreateDirectory(Path.GetDirectoryName(previewPath));

            var icons = new Dictionary<int, Bitmap>();
            var images = new List<KeyValuePair<int, byte[]>>();
            try
            {
                foreach (int size in Sizes)
                {
                    Bitmap icon = Draw(size);
                    icons[size] = icon;
                    images.Add(new KeyValuePair<int, byte[]>(size, size >= 256 ? Png(icon) : Bmp(icon)));
                }
                WriteIco(icoPath, images);
                Preview(previewPath, icons);
            }
            finally
            {
                foreach (Bitmap icon in icons.Values) icon.Dispose();
            }
            Console.WriteLine("saved " + icoPath);
            Console.WriteLine("saved " + previewPath);
            return 0;
        }
    }
}
