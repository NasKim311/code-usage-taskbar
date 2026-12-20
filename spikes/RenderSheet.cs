using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;
using UsageBar;

namespace UsageBarSpikes
{
    // D2: 새 미니 창(넓음·보통·좁음) × 8장 상태 × 다크·라이트를 배율마다 한 장씩 그린다(render-100.png 등, 작업표시줄 30px은 render-30px.png).
    // 시안 렌더 폴더를 주면 시안과 같은 값으로 그린 미니 창을 시안 옆에 2배로 놓는다(compare.png).
    // 글자가 칸을 넘는지, 낮은 작업표시줄에서 알약 안에 들어가는지도 잰다(fit.txt, 콘솔).
    // 화면에 창을 띄우지 않는다. 인자: <출력 폴더> [<시안 렌더 폴더: case_1.png 등이 있는 곳>]
    internal static class RenderSheet
    {
        private const long Now = 1796955210;
        private static readonly Color DarkTaskbar = Color.FromArgb(0x20, 0x20, 0x20);
        private static readonly Color LightTaskbar = Color.FromArgb(0xF3, 0xF3, 0xF3);
        private static readonly BarForm[] Forms = { BarForm.Wide, BarForm.Medium, BarForm.Narrow };

        private sealed class Row
        {
            public string Name;
            public UsageSnapshot Snapshot;
            public bool Hover;

            public Row(string name, UsageSnapshot snapshot, bool hover)
            {
                Name = name;
                Snapshot = snapshot;
                Hover = hover;
            }
        }

        // 시안 한 장 속 미니 창 하나: 파일 이름, 미니 창 사각형(CSS px, 측정값), 테마, 형태, 같은 값의 스냅샷.
        private sealed class Mock
        {
            public string File;
            public RectangleF Rect;
            public bool Light;
            public BarForm Form;
            public UsageSnapshot Snapshot;
            public string Name;

            public Mock(string name, string file, float x, float y, float w, float h, bool light, BarForm form, UsageSnapshot snapshot)
            {
                Name = name;
                File = file;
                Rect = new RectangleF(x, y, w, h);
                Light = light;
                Form = form;
                Snapshot = snapshot;
            }
        }

        private static UsageSnapshot Snap(double five, long fiveIn, double seven, long sevenIn, long updatedAgo)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - updatedAgo;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        private static List<Row> Rows()
        {
            long week = 3 * 86400 + 4 * 3600;
            var rows = new List<Row>();
            rows.Add(new Row("평소 68/41", Snap(68, 4800, 41, week, 180), false));
            rows.Add(new Row("평소 + 호버", Snap(68, 4800, 41, week, 180), true));
            rows.Add(new Row("5h 위험 86/48", Snap(86, 28 * 60, 48, week, 180), false));
            rows.Add(new Row("7d 위험 52/83", Snap(52, 4800, 83, week, 180), false));
            rows.Add(new Row("5h 도달 100/54", Snap(100, 4440, 54, week, 180), false));
            rows.Add(new Row("둘 다 도달 100/100", Snap(100, 4 * 3600 + 59 * 60, 100, week, 180), false));
            rows.Add(new Row("5h 도달 + 호버", Snap(100, 4440, 54, week, 180), true));
            rows.Add(new Row("5h 초기화 0/59", Snap(68, -1, 59, week, 180), false));
            UsageSnapshot sevenMissing = Snap(68, 4800, 1, week, 180);
            sevenMissing.SevenDay = null;
            rows.Add(new Row("7d 값 없음", sevenMissing, false));
            rows.Add(new Row("오래됨 31분", Snap(68, 4800, 41, week, 31 * 60), false));
            rows.Add(new Row("N/A", new UsageSnapshot(), false));
            rows.Add(new Row("미연결·데이터 없음", null, false));
            return rows;
        }

        // 시안 렌더(900×1000, 1배) 속 미니 창 위치. 값은 시안 글자와 같게 둔다.
        private static List<Mock> Mocks()
        {
            long week = 3 * 86400 + 4 * 3600;
            UsageSnapshot expired = Snap(0, -1, 59, week, 180);
            UsageSnapshot stale = Snap(68, 4800, 41, week, 34 * 60);
            var mocks = new List<Mock>();
            mocks.Add(new Mock("다크 넓음 평소 (case_1)", "case_1", 128.69f, 35.5f, 197f, 34f, false, BarForm.Wide, Snap(68, 6120, 41, week, 180)));
            mocks.Add(new Mock("다크 보통 평소 (case_2)", "case_2", 198f, 35.5f, 140f, 34f, false, BarForm.Medium, Snap(68, 6120, 41, week, 180)));
            mocks.Add(new Mock("다크 좁음 평소 (case_3)", "case_3", 274.38f, 35.5f, 54.31f, 34f, false, BarForm.Narrow, Snap(68, 6120, 41, week, 180)));
            mocks.Add(new Mock("라이트 넓음 평소 (3_2)", "3_2", 154.69f, 48f, 191f, 34f, true, BarForm.Wide, Snap(68, 4800, 41, week, 180)));
            mocks.Add(new Mock("라이트 보통 평소 (3_2)", "3_2", 204.69f, 125f, 141f, 34f, true, BarForm.Medium, Snap(68, 4800, 41, week, 180)));
            mocks.Add(new Mock("라이트 좁음 평소 (3_2)", "3_2", 291.38f, 202f, 54.31f, 34f, true, BarForm.Narrow, Snap(68, 4800, 41, week, 180)));
            mocks.Add(new Mock("다크 위험 86/48 (1_80_amber)", "1_80_amber", 134.69f, 355.02f, 191f, 34f, false, BarForm.Wide, Snap(86, 28 * 60, 48, week, 180)));
            mocks.Add(new Mock("라이트 위험 86/48 (80)", "80", 134.69f, 355.02f, 191f, 34f, true, BarForm.Wide, Snap(86, 28 * 60, 48, week, 180)));
            mocks.Add(new Mock("다크 도달 100/54 (2_100_critical)", "2_100_critical", 128.69f, 370.5f, 197f, 34f, false, BarForm.Wide, Snap(100, 4440, 54, week, 180)));
            mocks.Add(new Mock("라이트 도달 100/54 (100)", "100", 128.69f, 370.5f, 197f, 34f, true, BarForm.Wide, Snap(100, 4440, 54, week, 180)));
            mocks.Add(new Mock("다크 값 없음 (3_1)", "3_1", 172.69f, 341.5f, 153f, 34f, false, BarForm.Wide, null));
            mocks.Add(new Mock("다크 N/A (4_n_a)", "4_n_a", 164.69f, 298.69f, 161f, 34f, false, BarForm.Wide, new UsageSnapshot()));
            mocks.Add(new Mock("다크 5h 초기화 (5_0)", "5_0", 144.69f, 296.5f, 181f, 34f, false, BarForm.Wide, expired));
            mocks.Add(new Mock("다크 오래됨 (6_30_50)", "6_30_50", 134.69f, 292.5f, 191f, 34f, false, BarForm.Wide, stale));
            return mocks;
        }

        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            string mockDir = args.Length > 1 ? args[1] : null;
            Directory.CreateDirectory(outDir);
            List<Row> rows = Rows();
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                string name = "render-" + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + ".png";
                Sheet(rows, scale, BarSizes.Scaled(48, scale), scale < 1.2 ? 2 : 1, Path.Combine(outDir, name));
            }
            // 미니 창이 보이는 가장 낮은 작업표시줄: 30px × 배율을 내린 높이(7.2.2). 100%는 30px, 125%는 37px, 175%는 52px.
            Sheet(rows, 1.0, BarSizes.MinTaskbarHeightAt(1.0), 2, Path.Combine(outDir, "render-30px.png"));
            foreach (double scale in new[] { 1.25, 1.5, 1.75 })
            {
                string name = "render-30px-" + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + ".png";
                Sheet(rows, scale, BarSizes.MinTaskbarHeightAt(scale), 1, Path.Combine(outDir, name));
            }
            if (mockDir != null) Compare(mockDir, Path.Combine(outDir, "compare.png"));
            string fit = Fit();
            File.WriteAllText(Path.Combine(outDir, "fit.txt"), fit, new UTF8Encoding(false));
            Console.Write(fit);
            Console.WriteLine("saved to " + outDir);
            return 0;
        }

        // 한 배율의 표: 줄마다 상태, 왼쪽 3칸 다크·오른쪽 3칸 라이트(칸마다 넓음·보통·좁음). zoom배로 키워 저장한다.
        private static void Sheet(List<Row> rows, double scale, int taskbarHeight, int zoom, string path)
        {
            const int labelWidth = 170;
            const int pad = 10;
            int cellHeight = taskbarHeight;
            int width = labelWidth;
            foreach (bool light in new[] { false, true })
            {
                foreach (BarForm form in Forms) width += BarSizes.Scaled(BarSizes.Width(form, true), scale) + pad * 3;
            }
            int height = 26 + rows.Count * (cellHeight + 4);
            using (var sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "%, 작업표시줄 " + taskbarHeight + "px (왼쪽 3칸 다크, 오른쪽 3칸 라이트: 넓음·보통·좁음)", labelFont, Brushes.Black, 4, 6);
                int y = 26;
                foreach (Row row in rows)
                {
                    BarModel model = BarModel.From(row.Snapshot, Now, 80, 30);
                    g.DrawString(row.Name, labelFont, Brushes.Black, 4, y + cellHeight / 2 - 7);
                    int x = labelWidth;
                    foreach (bool light in new[] { false, true })
                    {
                        BarTheme theme = BarTheme.For(light);
                        foreach (BarForm form in Forms)
                        {
                            int cellWidth = BarSizes.Scaled(BarSizes.Width(form, true), scale) + pad * 2;
                            using (var strip = new SolidBrush(light ? LightTaskbar : DarkTaskbar))
                            {
                                g.FillRectangle(strip, x, y, cellWidth, cellHeight);
                            }
                            int barWidth = BarSizes.Scaled(BarSizes.Width(form, model.Lock), scale);
                            using (Bitmap bar = BarPainter.Paint(form, model, theme, scale, barWidth, cellHeight, row.Hover))
                            {
                                g.DrawImage(bar, new Rectangle(x + cellWidth - pad - barWidth, y, barWidth, cellHeight), 0, 0, barWidth, cellHeight, GraphicsUnit.Pixel);
                            }
                            x += cellWidth + pad;
                        }
                    }
                    y += cellHeight + 4;
                }
                Save(sheet, zoom, path);
            }
        }

        // 시안 미니 창을 잘라(오른쪽 끝을 맞추고 위아래 작업표시줄 48px) 같은 값으로 그린 우리 미니 창과 2배로 나란히 놓는다.
        private static void Compare(string mockDir, string path)
        {
            const int zoom = 2;
            const int margin = 8;
            const int labelWidth = 250;
            List<Mock> mocks = Mocks();
            int cropWidth = 0;
            foreach (Mock mock in mocks)
            {
                BarModel model = BarModel.From(mock.Snapshot, Now, 80, 30);
                cropWidth = Math.Max(cropWidth, Math.Max((int)Math.Ceiling(mock.Rect.Width), BarSizes.Width(mock.Form, model.Lock)) + margin * 2);
            }
            int rowHeight = 48 * zoom + 8;
            int width = labelWidth + cropWidth * zoom * 2 + 30;
            int height = 30 + mocks.Count * rowHeight;
            using (var sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("왼쪽: 시안 렌더(Edge, 웹 글꼴) / 오른쪽: UsageBar(GDI+, Consolas·Segoe UI). 2배 확대, 오른쪽 끝을 맞춤", labelFont, Brushes.Black, 4, 8);
                int y = 30;
                foreach (Mock mock in mocks)
                {
                    g.DrawString(mock.Name, labelFont, Brushes.Black, 4, y + rowHeight / 2 - 10);
                    string file = Path.Combine(mockDir, mock.File + ".png");
                    using (var crop = new Bitmap(cropWidth, 48, PixelFormat.Format32bppArgb))
                    using (var ours = new Bitmap(cropWidth, 48, PixelFormat.Format32bppArgb))
                    {
                        Color taskbar = mock.Light ? LightTaskbar : DarkTaskbar;
                        if (File.Exists(file))
                        {
                            using (var render = new Bitmap(file))
                            using (Graphics cg = Graphics.FromImage(crop))
                            {
                                float right = mock.Rect.Right + margin;
                                float top = mock.Rect.Top + mock.Rect.Height / 2f - 24;
                                var source = new Rectangle((int)Math.Round(right - cropWidth), (int)Math.Round(top), cropWidth, 48);
                                cg.DrawImage(render, new Rectangle(0, 0, cropWidth, 48), source, GraphicsUnit.Pixel);
                                // 작업표시줄 바탕색: 미니 창 오른쪽 위 바깥 몇 픽셀의 평균
                                taskbar = Average(render, (int)mock.Rect.Right - 6, (int)mock.Rect.Top - 5, 4, 2);
                            }
                        }
                        using (Graphics og = Graphics.FromImage(ours))
                        {
                            og.Clear(taskbar);
                            BarModel model = BarModel.From(mock.Snapshot, Now, 80, 30);
                            int barWidth = BarSizes.Width(mock.Form, model.Lock);
                            using (Bitmap bar = BarPainter.Paint(mock.Form, model, BarTheme.For(mock.Light), 1.0, barWidth, 48, false))
                            {
                                og.DrawImage(bar, new Rectangle(cropWidth - margin - barWidth, 0, barWidth, 48), 0, 0, barWidth, 48, GraphicsUnit.Pixel);
                            }
                        }
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(crop, new Rectangle(labelWidth, y, cropWidth * zoom, 48 * zoom), 0, 0, cropWidth, 48, GraphicsUnit.Pixel);
                        g.DrawImage(ours, new Rectangle(labelWidth + cropWidth * zoom + 20, y, cropWidth * zoom, 48 * zoom), 0, 0, cropWidth, 48, GraphicsUnit.Pixel);
                        g.PixelOffsetMode = PixelOffsetMode.Default;
                        g.InterpolationMode = InterpolationMode.Default;
                    }
                    y += rowHeight;
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        // D2 Step 4: 100%·N/A·남은 시간이 칸에 들어가는지(가로), 낮은 작업표시줄에서 알약 안에 들어가는지(세로)를 배율마다 잰다.
        private static string Fit()
        {
            long week = 3 * 86400 + 4 * 3600;
            var cases = new List<Row>();
            cases.Add(new Row("68%/1h20m · 41%", Snap(68, 4800, 41, week, 180), false));
            cases.Add(new Row("100%/4h59m · 100%", Snap(100, 4 * 3600 + 59 * 60, 100, week, 180), false));
            cases.Add(new Row("100%/1h14m · 54%", Snap(100, 4440, 54, week, 180), false));
            cases.Add(new Row("99%/4h59m · 99%", Snap(99, 4 * 3600 + 59 * 60, 99, week, 180), false));
            cases.Add(new Row("45%/<1m · 41%", Snap(45, 30, 41, week, 180), false));
            cases.Add(new Row("0%/— · 59% (초기화)", Snap(68, -1, 59, week, 180), false));
            cases.Add(new Row("N/A", new UsageSnapshot(), false));
            cases.Add(new Row("-- (데이터 없음)", null, false));
            var text = new StringBuilder();
            text.AppendLine("가로: 글자가 칸을 넘는 폭(px, +면 넘침). 넓음 = 열 82·52, 보통 = 라벨 칸 14·두 줄 묶음 104, 좁음 = 여백 사이 43(모두 100% 기준에 배율 곱함)");
            var over = new List<string>();
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                foreach (Row row in cases)
                {
                    BarModel model = BarModel.From(row.Snapshot, Now, 80, 30);
                    var line = new StringBuilder();
                    line.Append(scale.ToString("0.00", CultureInfo.InvariantCulture)).Append("  ").Append(row.Name.PadRight(22));
                    foreach (BarForm form in Forms)
                    {
                        float overflow = BarPainter.HorizontalOverflow(form, model, scale);
                        line.Append("  ").Append(form.ToString().PadRight(6)).Append(overflow.ToString("+0.00;-0.00", CultureInfo.InvariantCulture).PadLeft(7));
                        if (overflow > 0) over.Add(form + " " + row.Name + " @" + scale.ToString("0.00", CultureInfo.InvariantCulture) + " +" + overflow.ToString("0.00", CultureInfo.InvariantCulture) + "px");
                    }
                    text.AppendLine(line.ToString());
                }
            }
            text.AppendLine();
            text.AppendLine("세로: 내용 높이가 알약 안쪽(테두리 제외)을 넘는 높이(px, +면 넘침). 작업표시줄 높이는 100% 기준 px에 배율을 곱한 값. 30px 줄은 미니 창이 보이는 가장 낮은 높이(배율을 곱해 내림, 7.2.2)");
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                foreach (int taskbar in new[] { 48, 40, 34, 30 })
                {
                    int px = taskbar == BarSizes.MinTaskbarHeight ? BarSizes.MinTaskbarHeightAt(scale) : BarSizes.Scaled(taskbar, scale);
                    var line = new StringBuilder();
                    line.Append(scale.ToString("0.00", CultureInfo.InvariantCulture)).Append("  taskbar ").Append(px.ToString(CultureInfo.InvariantCulture).PadLeft(3))
                        .Append("px  pill ").Append(BarSizes.PillHeight(px, scale).ToString(CultureInfo.InvariantCulture).PadLeft(2)).Append("px");
                    foreach (BarForm form in Forms)
                    {
                        float overflow = BarPainter.VerticalOverflow(form, scale, px);
                        line.Append("  ").Append(form.ToString().PadRight(6)).Append(overflow.ToString("+0.00;-0.00", CultureInfo.InvariantCulture).PadLeft(7));
                        if (overflow > 0) over.Add(form + " vertical taskbar " + px + "px @" + scale.ToString("0.00", CultureInfo.InvariantCulture) + " +" + overflow.ToString("0.00", CultureInfo.InvariantCulture) + "px");
                    }
                    text.AppendLine(line.ToString());
                }
            }
            text.AppendLine();
            text.AppendLine(over.Count == 0 ? "넘침 없음" : "넘침 " + over.Count + "건:");
            foreach (string item in over) text.AppendLine("  " + item);
            return text.ToString();
        }

        private static Color Average(Bitmap bitmap, int x, int y, int w, int h)
        {
            int r = 0, g = 0, b = 0, n = 0;
            for (int j = y; j < y + h; j++)
            {
                for (int i = x; i < x + w; i++)
                {
                    if (i < 0 || j < 0 || i >= bitmap.Width || j >= bitmap.Height) continue;
                    Color c = bitmap.GetPixel(i, j);
                    r += c.R;
                    g += c.G;
                    b += c.B;
                    n++;
                }
            }
            return n == 0 ? Color.Gray : Color.FromArgb(r / n, g / n, b / n);
        }

        private static void Save(Bitmap sheet, int zoom, string path)
        {
            if (zoom <= 1)
            {
                sheet.Save(path, ImageFormat.Png);
                return;
            }
            using (var big = new Bitmap(sheet.Width * zoom, sheet.Height * zoom, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(big))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sheet, 0, 0, big.Width, big.Height);
                big.Save(path, ImageFormat.Png);
            }
        }
    }
}
