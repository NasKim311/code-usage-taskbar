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
    // D5: 메뉴(6.5) × 상태 × 다크·라이트를 배율마다 그린다(menu-100.png 등). 첫 줄은 시안 항목으로 그린 비교용이다.
    // D4: 툴팁 카드(6.4) × 상태 × 다크·라이트를 배율마다 그린다(tooltip-100.png 등). 툴팁 시안 렌더 폴더를 주면
    // 제목을 뺀 시안(tt-notitle.png)과 같은 바탕(tt-background.png) 위에 그린 우리 카드를 2배로 나란히 놓는다(compare-tooltip.png).
    // D6: 패널(6.7) × 상태 × 다크·라이트를 배율마다 6줄씩 나눠 그린다(panel-100-1.png 등). 패널 시안 렌더 폴더를 주면 시안마다
    // 시안 패널과 같은 값으로 그린 우리 패널을 2배로 나란히 놓는다(compare-panel\<시안>.png).
    // 화면에 창을 띄우지 않는다. 인자: <출력 폴더> [<시안 렌더 폴더: case_1.png 등이 있는 곳>] [<툴팁 시안 렌더 폴더>] [<패널 시안 렌더 폴더>]
    internal static class RenderSheet
    {
        private static readonly TimeZoneInfo Kst = TimeZoneInfo.CreateCustomTimeZone("UTC+9", TimeSpan.FromHours(9), "UTC+9", "UTC+9");
        private static readonly CultureInfo KoTime = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnTime = new CultureInfo("en-US", false);
        private static readonly Color DarkDesktop = Color.FromArgb(0x12, 0x1C, 0x2D);   // 툴팁 시안 바탕(_2)
        private static readonly Color LightDesktop = Color.FromArgb(0xDC, 0xE4, 0xEE);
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
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                string name = "tooltip-" + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + ".png";
                TooltipSheet(scale, scale < 1.2 ? 2 : 1, Path.Combine(outDir, name));
            }
            string tooltipMockDir = args.Length > 2 ? args[2] : null;
            if (tooltipMockDir != null) CompareTooltip(tooltipMockDir, Path.Combine(outDir, "compare-tooltip.png"));
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                string name = "menu-" + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + ".png";
                MenuSheet(scale, scale < 1.2 ? 2 : 1, Path.Combine(outDir, name));
            }
            List<PanelSample> panels = Panels();
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                for (int part = 0; part * 6 < panels.Count; part++)
                {
                    string name = "panel-" + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "-" + (part + 1) + ".png";
                    PanelSheet(panels.GetRange(part * 6, Math.Min(6, panels.Count - part * 6)), scale, Path.Combine(outDir, name));
                }
            }
            string panelMockDir = args.Length > 3 ? args[3] : null;
            if (panelMockDir != null) ComparePanel(panelMockDir, Path.Combine(outDir, "compare-panel"));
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

        // D4: 툴팁 카드 상태(8장)와 이름. 시각은 한국 시간대로 고정한다(그림이 PC마다 같게).
        private static List<KeyValuePair<string, TooltipContent>> Tips()
        {
            long week = 3 * 86400 + 4 * 3600;
            UsageSnapshot missing = Snap(68, -1, 59, week, 180);
            missing.SevenDay = null;
            var tips = new List<KeyValuePair<string, TooltipContent>>();
            Action<string, TooltipContent> add = (name, content) => tips.Add(new KeyValuePair<string, TooltipContent>(name, content));
            add("평소 68/41", UsageFormatter.TooltipFor(Snap(68, 4800, 41, week, 180), ConnectionState.Connected, Now, 80, Lang.Ko, KoTime, Kst));
            add("위험 86/48", UsageFormatter.TooltipFor(Snap(86, 28 * 60, 48, week, 180), ConnectionState.Connected, Now, 80, Lang.Ko, KoTime, Kst));
            add("도달 100/100", UsageFormatter.TooltipFor(Snap(100, 4440, 100, week, 180), ConnectionState.Connected, Now, 80, Lang.Ko, KoTime, Kst));
            add("5h 초기화 + 7d 없음 + 경로 불일치", UsageFormatter.TooltipFor(missing, ConnectionState.PathMismatch, Now, 80, Lang.Ko, KoTime, Kst));
            add("미연결", UsageFormatter.TooltipFor(null, ConnectionState.NotConnected, Now, 80, Lang.Ko, KoTime, Kst));
            add("연결됨 · 데이터 없음", UsageFormatter.TooltipFor(null, ConnectionState.Connected, Now, 80, Lang.Ko, KoTime, Kst));
            add("N/A + 경로 불일치", UsageFormatter.TooltipFor(new UsageSnapshot(), ConnectionState.PathMismatch, Now, 80, Lang.Ko, KoTime, Kst));
            add("영어 평소", UsageFormatter.TooltipFor(Snap(68, 4800, 41, week, 180), ConnectionState.Connected, Now, 80, Lang.En, EnTime, Kst));
            add("영어 5h 초기화 + 7d 없음", UsageFormatter.TooltipFor(missing, ConnectionState.Connected, Now, 80, Lang.En, EnTime, Kst));
            add("영어 N/A", UsageFormatter.TooltipFor(new UsageSnapshot(), ConnectionState.Connected, Now, 80, Lang.En, EnTime, Kst));
            return tips;
        }

        // 한 배율의 툴팁 표: 줄마다 상태, 왼쪽 다크·오른쪽 라이트. 카드는 그림자까지 그린다.
        private static void TooltipSheet(double scale, int zoom, string path)
        {
            const int labelWidth = 230;
            const int pad = 12;
            List<KeyValuePair<string, TooltipContent>> tips = Tips();
            int column = 0;
            var heights = new List<int>();
            foreach (KeyValuePair<string, TooltipContent> tip in tips)
            {
                int rowHeight = 0;
                foreach (bool light in new[] { false, true })
                {
                    Size card = TooltipPainter.Measure(tip.Value, scale);
                    System.Windows.Forms.Padding margin = PopupPainter.ShadowMargin(PopupStyle.Tooltip(light), scale);
                    column = Math.Max(column, card.Width + margin.Horizontal);
                    rowHeight = Math.Max(rowHeight, card.Height + margin.Vertical);
                }
                heights.Add(rowHeight);
            }
            int width = labelWidth + 2 * (column + pad);
            int height = 26;
            foreach (int h in heights) height += h + pad;
            using (var sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("툴팁 카드(6.4), 배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "% (왼쪽 다크, 오른쪽 라이트. 바탕은 시험용 바탕화면 색)", labelFont, Brushes.Black, 4, 6);
                int y = 26;
                for (int i = 0; i < tips.Count; i++)
                {
                    g.DrawString(tips[i].Key, labelFont, Brushes.Black, 4, y + 8);
                    int x = labelWidth;
                    foreach (bool light in new[] { false, true })
                    {
                        using (var desktop = new SolidBrush(light ? LightDesktop : DarkDesktop))
                        {
                            g.FillRectangle(desktop, x, y, column, heights[i]);
                        }
                        using (Bitmap card = TooltipPainter.Paint(tips[i].Value, BarTheme.For(light), scale))
                        {
                            g.DrawImage(card, new Rectangle(x, y, card.Width, card.Height), 0, 0, card.Width, card.Height, GraphicsUnit.Pixel);
                        }
                        x += column + pad;
                    }
                    y += heights[i] + pad;
                }
                Save(sheet, zoom, path);
            }
        }

        // D5: 메뉴(6.5) 표. 줄마다 메뉴 상태(고른 항목 포함), 왼쪽 다크·오른쪽 라이트. 첫 줄은 시안 `_2`의 항목으로 그려
        // 시안 그림과 모양을 비교한다(시안의 ●는 ✓로, 흐린 글자는 기본 글자색으로 그린다. 시안 항목은 앱에 넣지 않는다, 결정 5·6).
        private static void MenuSheet(double scale, int zoom, string path)
        {
            const int labelWidth = 200;
            const int pad = 12;
            var menus = new List<KeyValuePair<string, KeyValuePair<List<MenuRow>, int>>>();
            Action<string, List<MenuRow>, int> add = (name, rows, selected) => menus.Add(new KeyValuePair<string, KeyValuePair<List<MenuRow>, int>>(name, new KeyValuePair<List<MenuRow>, int>(rows, selected)));
            var mock = new List<MenuRow>
            {
                new MenuRow(1, "지금 새로고침", false), new MenuRow(2, "임계치 알림", true), MenuRow.Line(),
                new MenuRow(3, "표시: 자동 축약", true), new MenuRow(4, "표시: 항상 세로 막대", false), MenuRow.Line(),
                new MenuRow(5, "설정...", false), new MenuRow(6, "종료", false),
            };
            add("시안 항목(비교용)", mock, -1);
            add("연결됨, 자동 실행 켬", MenuRow.From(MenuModel.Build(ConnectionState.Connected, true, Strings.For(Lang.Ko))), -1);
            add("미연결, 자동 실행 끔, 고름 2", MenuRow.From(MenuModel.Build(ConnectionState.NotConnected, false, Strings.For(Lang.Ko))), 2);
            add("경로 불일치, 고름 0", MenuRow.From(MenuModel.Build(ConnectionState.PathMismatch, true, Strings.For(Lang.Ko))), 0);
            add("영어, 고름 8", MenuRow.From(MenuModel.Build(ConnectionState.Connected, true, Strings.For(Lang.En))), 8);
            int column = 0;
            var heights = new List<int>();
            foreach (var menu in menus)
            {
                int rowHeight = 0;
                foreach (bool light in new[] { false, true })
                {
                    MenuGeometry geometry = MenuPainter.Arrange(menu.Value.Key, scale);
                    System.Windows.Forms.Padding margin = PopupPainter.ShadowMargin(PopupStyle.Menu(light), scale);
                    column = Math.Max(column, geometry.Card.Width + margin.Horizontal);
                    rowHeight = Math.Max(rowHeight, geometry.Card.Height + margin.Vertical);
                }
                heights.Add(rowHeight);
            }
            int width = labelWidth + 2 * (column + pad);
            int height = 26;
            foreach (int h in heights) height += h + pad;
            using (var sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("메뉴(6.5), 배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "% (왼쪽 다크, 오른쪽 라이트. 바탕은 시험용 바탕화면 색)", labelFont, Brushes.Black, 4, 6);
                int y = 26;
                for (int i = 0; i < menus.Count; i++)
                {
                    g.DrawString(menus[i].Key, labelFont, Brushes.Black, 4, y + 8);
                    int x = labelWidth;
                    foreach (bool light in new[] { false, true })
                    {
                        using (var desktop = new SolidBrush(light ? LightDesktop : DarkDesktop))
                        {
                            g.FillRectangle(desktop, x, y, column, heights[i]);
                        }
                        using (Bitmap card = MenuPainter.Paint(menus[i].Value.Key, menus[i].Value.Value, light, scale))
                        {
                            g.DrawImage(card, new Rectangle(x, y, card.Width, card.Height), 0, 0, card.Width, card.Height, GraphicsUnit.Pixel);
                        }
                        x += column + pad;
                    }
                    y += heights[i] + pad;
                }
                Save(sheet, zoom, path);
            }
        }

        private sealed class PanelSample
        {
            public readonly string Name;
            public readonly PanelContent Content;
            public readonly bool GearHover;

            public PanelSample(string name, PanelContent content, bool gearHover)
            {
                Name = name;
                Content = content;
                GearHover = gearHover;
            }
        }

        private static PanelContent PanelOf(UsageSnapshot snapshot, ConnectionState connection, Lang lang)
        {
            return PanelModel.Build(snapshot, connection, Now, new AppConfig(), lang, lang == Lang.En ? EnTime : KoTime, Kst);
        }

        // D6: 패널 상태(6.7)와 이름. 시각은 한국 시간대로 고정한다(그림이 PC마다 같게).
        private static List<PanelSample> Panels()
        {
            long week = 3 * 86400 + 4 * 3600;
            var list = new List<PanelSample>();
            Action<string, UsageSnapshot, ConnectionState, Lang> add = (name, snapshot, connection, lang) => list.Add(new PanelSample(name, PanelOf(snapshot, connection, lang), false));
            add("평소 68/41 (주의 칩)", Snap(68, 4800, 41, week, 180), ConnectionState.Connected, Lang.Ko);
            list.Add(new PanelSample("평소 32/20 + 톱니 호버", PanelOf(Snap(32, 4800, 20, week, 180), ConnectionState.Connected, Lang.Ko), true));
            add("5h 위험 86/48", Snap(86, 28 * 60, 48, week, 180), ConnectionState.Connected, Lang.Ko);
            add("7d 위험 52/83", Snap(52, 4800, 83, week, 180), ConnectionState.Connected, Lang.Ko);
            add("5h 도달 100/54", Snap(100, 74 * 60, 54, week, 0), ConnectionState.Connected, Lang.Ko);
            add("7d 도달 61/100", Snap(61, 4800, 100, week, 180), ConnectionState.Connected, Lang.Ko);
            add("5h 초기화 0/59", Snap(68, -1, 59, week, 240), ConnectionState.Connected, Lang.Ko);
            add("오래됨 34분", Snap(68, 4800, 41, week, 34 * 60), ConnectionState.Connected, Lang.Ko);
            add("오래됨 + 5h 위험", Snap(86, 28 * 60, 48, week, 34 * 60), ConnectionState.Connected, Lang.Ko);
            var na = new UsageSnapshot();
            na.UpdatedAt = Now - 180;
            add("N/A", na, ConnectionState.Connected, Lang.Ko);
            add("미연결", null, ConnectionState.NotConnected, Lang.Ko);
            add("연결됨·데이터 없음", null, ConnectionState.Connected, Lang.Ko);
            add("경로 불일치", Snap(68, 4800, 41, week, 180), ConnectionState.PathMismatch, Lang.Ko);
            UsageSnapshot sevenMissing = Snap(68, 4800, 1, week, 180);
            sevenMissing.SevenDay = null;
            add("7d 값 없음", sevenMissing, ConnectionState.Connected, Lang.Ko);
            add("영어 5h 위험", Snap(86, 28 * 60, 48, week, 180), ConnectionState.Connected, Lang.En);
            add("영어 5h 도달", Snap(100, 74 * 60, 54, week, 0), ConnectionState.Connected, Lang.En);
            add("영어 N/A", na, ConnectionState.Connected, Lang.En);
            add("영어 경로 불일치 + 오래됨", Snap(68, 4800, 41, week, 34 * 60), ConnectionState.PathMismatch, Lang.En);
            return list;
        }

        private static void PanelSheet(List<PanelSample> panels, double scale, string path)
        {
            const int labelWidth = 190;
            const int pad = 8;
            int column = 0;
            var heights = new List<int>();
            foreach (PanelSample panel in panels)
            {
                int rowHeight = 0;
                foreach (bool light in new[] { false, true })
                {
                    PanelGeometry geometry = PanelPainter.Arrange(panel.Content, scale);
                    System.Windows.Forms.Padding margin = PopupPainter.ShadowMargin(PanelColors.Frame(panel.Content.State, light), scale);
                    column = Math.Max(column, geometry.Card.Width + margin.Horizontal);
                    rowHeight = Math.Max(rowHeight, geometry.Card.Height + margin.Vertical);
                }
                heights.Add(rowHeight);
            }
            int width = labelWidth + 2 * (column + pad);
            int height = 26;
            foreach (int h in heights) height += h + pad;
            using (var sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString("패널(6.7), 배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "% (왼쪽 다크, 오른쪽 라이트. 바탕은 시험용 바탕화면 색)", labelFont, Brushes.Black, 4, 6);
                int y = 26;
                for (int i = 0; i < panels.Count; i++)
                {
                    g.DrawString(panels[i].Name, labelFont, Brushes.Black, 4, y + 8);
                    int x = labelWidth;
                    foreach (bool light in new[] { false, true })
                    {
                        using (var desktop = new SolidBrush(light ? LightDesktop : DarkDesktop))
                        {
                            g.FillRectangle(desktop, x, y, column, heights[i]);
                        }
                        PanelGeometry geometry = PanelPainter.Arrange(panels[i].Content, scale);
                        using (Bitmap card = PanelPainter.Paint(panels[i].Content, geometry, panels[i].GearHover, light))
                        {
                            g.DrawImage(card, new Rectangle(x, y, card.Width, card.Height), 0, 0, card.Width, card.Height, GraphicsUnit.Pixel);
                        }
                        x += column + pad;
                    }
                    y += heights[i] + pad;
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        private sealed class PanelMock
        {
            public readonly string File;
            public readonly float Height;   // 시안 패널 높이(headless Edge 측정). 카드 왼쪽 위는 모든 시안에서 (18, 20)이다
            public readonly bool Light;
            public readonly UsageSnapshot Snapshot;
            public readonly ConnectionState Connection;

            public PanelMock(string file, float height, bool light, UsageSnapshot snapshot, ConnectionState connection)
            {
                File = file;
                Height = height;
                Light = light;
                Snapshot = snapshot;
                Connection = connection;
            }
        }

        // 패널 시안 렌더(900×1000, 1배)와 값. 값은 시안 글자와 같게 둔다(시각·남은 시간 형식은 6.7을 따른다).
        private static List<PanelMock> PanelMocks()
        {
            long week = 3 * 86400 + 4 * 3600;
            var na = new UsageSnapshot();
            na.UpdatedAt = Now - 180;
            var mocks = new List<PanelMock>();
            mocks.Add(new PanelMock("option_2_11_fluent_mica", 272f, false, Snap(68, 4800, 41, week, 180), ConnectionState.Connected));
            mocks.Add(new PanelMock("1_80_amber", 317.52f, false, Snap(86, 28 * 60, 48, week, 180), ConnectionState.Connected));
            mocks.Add(new PanelMock("2_100_critical", 333f, false, Snap(100, 74 * 60, 54, week, 0), ConnectionState.Connected));
            mocks.Add(new PanelMock("3_1", 304f, false, null, ConnectionState.Connected));
            mocks.Add(new PanelMock("4_n_a", 261.19f, false, na, ConnectionState.Connected));
            mocks.Add(new PanelMock("5_0", 259f, false, Snap(68, -1, 59, week, 240), ConnectionState.Connected));
            mocks.Add(new PanelMock("6_30_50", 255f, false, Snap(68, 4800, 41, week, 34 * 60), ConnectionState.Connected));
            mocks.Add(new PanelMock("_1", 272f, true, Snap(68, 4800, 41, week, 180), ConnectionState.Connected));
            mocks.Add(new PanelMock("80", 317.52f, true, Snap(86, 28 * 60, 48, week, 180), ConnectionState.Connected));
            mocks.Add(new PanelMock("100", 333f, true, Snap(100, 74 * 60, 54, week, 0), ConnectionState.Connected));
            return mocks;
        }

        // 시안 렌더는 바탕 그림이 가로 440px마다 되풀이된다. 우리 패널은 오른쪽 칸의 같은 자리(패널 없음)를 바탕으로 그린다.
        private static void ComparePanel(string mockDir, string outDir)
        {
            const int zoom = 2;
            const int pad = 16;
            const int gap = 20;
            Directory.CreateDirectory(outDir);
            foreach (PanelMock mock in PanelMocks())
            {
                string file = Path.Combine(mockDir, mock.File + ".png");
                if (!File.Exists(file)) continue;
                PanelContent content = PanelOf(mock.Snapshot, mock.Connection, Lang.Ko);
                PanelGeometry geometry = PanelPainter.Arrange(content, 1.0);
                int cropWidth = 404 + 2 * pad;
                int cropHeight = (int)Math.Ceiling(Math.Max(mock.Height, geometry.Card.Height)) + 2 * pad;
                var source = new Rectangle(18 - pad, 20 - pad, cropWidth, cropHeight);
                using (var render = new Bitmap(file))
                using (var crop = new Bitmap(cropWidth, cropHeight, PixelFormat.Format32bppArgb))
                using (var ours = new Bitmap(cropWidth, cropHeight, PixelFormat.Format32bppArgb))
                {
                    using (Graphics cg = Graphics.FromImage(crop))
                    {
                        cg.DrawImage(render, new Rectangle(0, 0, cropWidth, cropHeight), source, GraphicsUnit.Pixel);
                    }
                    using (Graphics og = Graphics.FromImage(ours))
                    {
                        og.DrawImage(render, new Rectangle(0, 0, cropWidth, cropHeight), new Rectangle(source.X + 440, source.Y, cropWidth, cropHeight), GraphicsUnit.Pixel);
                        System.Windows.Forms.Padding margin = PopupPainter.ShadowMargin(PanelColors.Frame(content.State, mock.Light), 1.0);
                        using (Bitmap panel = PanelPainter.Paint(content, geometry, false, mock.Light))
                        {
                            og.DrawImage(panel, new Rectangle(pad - margin.Left, pad - margin.Top, panel.Width, panel.Height), 0, 0, panel.Width, panel.Height, GraphicsUnit.Pixel);
                        }
                    }
                    using (var sheet = new Bitmap(cropWidth * zoom * 2 + gap, cropHeight * zoom + 30, PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(sheet))
                    using (var labelFont = new Font("Malgun Gothic", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        g.Clear(Color.White);
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(mock.File + " (왼쪽: 시안 렌더 " + mock.Height.ToString("0.##", CultureInfo.InvariantCulture) + "px / 오른쪽: UsageBar " + geometry.Card.Height + "px, 2배, 카드 왼쪽 위를 맞춤)", labelFont, Brushes.Black, 4, 8);
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(crop, new Rectangle(0, 30, cropWidth * zoom, cropHeight * zoom), 0, 0, cropWidth, cropHeight, GraphicsUnit.Pixel);
                        g.DrawImage(ours, new Rectangle(cropWidth * zoom + gap, 30, cropWidth * zoom, cropHeight * zoom), 0, 0, cropWidth, cropHeight, GraphicsUnit.Pixel);
                        sheet.Save(Path.Combine(outDir, mock.File + ".png"), ImageFormat.Png);
                    }
                }
            }
        }

        // 툴팁 시안(제목 뺀 _2)의 카드 자리(CSS px, headless Edge 측정)와 같은 값으로 그린 우리 카드를 2배로 나란히 놓는다.
        // 시안의 7일 초기화 `09:00`은 24시간 형식이라 따르지 않고(6.4) `오전 9:00`으로 그린다.
        private static void CompareTooltip(string mockDir, string path)
        {
            string mockFile = Path.Combine(mockDir, "tt-notitle.png");
            string backgroundFile = Path.Combine(mockDir, "tt-background.png");
            if (!File.Exists(mockFile) || !File.Exists(backgroundFile)) return;
            const int zoom = 2;
            var crop = new Rectangle(0, 40, 270, 230);
            const float cardX = 18f, cardY = 80.625f;
            var content = new TooltipContent();
            content.Rows.Add(Tip(TipRowKind.Limit, true, false, "5시간 한도", "68% (1h20m)"));
            content.Rows.Add(Tip(TipRowKind.Reset, true, false, "초기화", "오후 3:00"));
            content.Rows.Add(Tip(TipRowKind.Limit, false, true, "7일 한도", "41% (3d4h)"));
            content.Rows.Add(Tip(TipRowKind.Reset, false, false, "초기화", "12/18(금) 오전 9:00"));
            content.Footer.Add("마지막 갱신: 3분 전");
            using (var mock = new Bitmap(mockFile))
            using (var background = new Bitmap(backgroundFile))
            using (var ours = new Bitmap(crop.Width, crop.Height, PixelFormat.Format32bppArgb))
            using (var sheet = new Bitmap(crop.Width * zoom * 2 + 30, crop.Height * zoom + 30, PixelFormat.Format32bppArgb))
            {
                System.Windows.Forms.Padding margin = PopupPainter.ShadowMargin(PopupStyle.TooltipDark, 1.0);
                using (Graphics og = Graphics.FromImage(ours))
                using (Bitmap card = TooltipPainter.Paint(content, BarTheme.Dark, 1.0))
                {
                    og.DrawImage(background, new Rectangle(0, 0, crop.Width, crop.Height), crop, GraphicsUnit.Pixel);
                    int x = (int)Math.Round(cardX) - margin.Left - crop.X;
                    int y = (int)Math.Round(cardY, MidpointRounding.AwayFromZero) - margin.Top - crop.Y;
                    og.DrawImage(card, new Rectangle(x, y, card.Width, card.Height), 0, 0, card.Width, card.Height, GraphicsUnit.Pixel);
                }
                using (Graphics g = Graphics.FromImage(sheet))
                using (var labelFont = new Font("Malgun Gothic", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    g.Clear(Color.White);
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g.DrawString("왼쪽: 툴팁 시안 _2(제목 뺌, Edge·웹 글꼴) / 오른쪽: UsageBar(GDI+, 같은 바탕). 2배 확대", labelFont, Brushes.Black, 4, 8);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(mock, new Rectangle(0, 30, crop.Width * zoom, crop.Height * zoom), crop, GraphicsUnit.Pixel);
                    g.DrawImage(ours, new Rectangle(crop.Width * zoom + 30, 30, crop.Width * zoom, crop.Height * zoom), 0, 0, crop.Width, crop.Height, GraphicsUnit.Pixel);
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        private static TipRow Tip(TipRowKind kind, bool fiveHour, bool groupStart, string label, string value)
        {
            var row = new TipRow();
            row.Kind = kind;
            row.FiveHour = fiveHour;
            row.Level = BarLevel.Normal;
            row.GroupStart = groupStart;
            row.Label = label;
            row.Value = value;
            return row;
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
