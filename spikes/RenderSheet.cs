using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using UsageBar;

namespace UsageBarSpikes
{
    // T1: 8장 상태 × 형태(A·B·E) × 테마를 한 장에 그려 시안과 비교하고, B·E 내용 폭을 재서 16장 1번 값을 정한다.
    // 화면에 창을 띄우지 않는다. 결과: <출력 폴더>\render-sheet.png(2배 확대), 콘솔에 형태별 내용 폭.
    internal static class RenderSheet
    {
        private const long Now = 1796955210;

        private sealed class Row
        {
            public string Name;
            public UsageSnapshot Snapshot;

            public Row(string name, UsageSnapshot snapshot)
            {
                Name = name;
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
            var rows = new List<Row>();
            rows.Add(new Row("정상 81/59", Snap(81.4, 4800, 59, 3 * 86400 + 4 * 3600, 180)));
            rows.Add(new Row("적게 32/12", Snap(32, 3 * 3600 + 5 * 60, 12, 5 * 86400 + 2 * 3600, 180)));
            rows.Add(new Row("최대 100/100", Snap(100, 23 * 3600 + 59 * 60, 100, 6 * 86400 + 23 * 3600, 180)));
            rows.Add(new Row("오래됨 31분", Snap(81.4, 4800, 59, 3 * 86400 + 4 * 3600, 31 * 60)));
            rows.Add(new Row("5h 추정값", Snap(81.4, -1, 59, 3 * 86400 + 4 * 3600, 180)));
            UsageSnapshot oneMissing = Snap(81.4, 4800, 59, 3 * 86400, 180);
            oneMissing.SevenDay = null;
            rows.Add(new Row("7d 값 없음", oneMissing));
            rows.Add(new Row("N/A", new UsageSnapshot()));
            rows.Add(new Row("미연결·데이터 없음", null));
            return rows;
        }

        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            List<Row> rows = Rows();
            BarForm[] forms = { BarForm.A, BarForm.B, BarForm.E };
            double[] scales = { 1.0, 1.25, 1.5, 1.75 };   // 주 모니터 125% 등 배율마다 따로 잰다(반올림 차이)
            const int labelWidth = 230;
            const int pad = 12;

            int sheetWidth = labelWidth;
            foreach (bool light in new[] { false, true })
            {
                foreach (BarForm form in forms) sheetWidth += BarSizes.Scaled(BarSizes.Width(form), 1.75) + pad * 3;
            }
            int sheetHeight = 0;
            foreach (double scale in scales) sheetHeight += 30 + rows.Count * (BarSizes.Scaled(48, scale) + 6);

            using (var sheet = new Bitmap(sheetWidth, sheetHeight, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                int y = 0;
                foreach (double scale in scales)
                {
                    g.DrawString("배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "%  (왼쪽 3칸 다크, 오른쪽 3칸 라이트, 칸마다 A·B·E)", labelFont, Brushes.Black, 4, y + 8);
                    y += 30;
                    int taskbarHeight = BarSizes.Scaled(48, scale);
                    foreach (Row row in rows)
                    {
                        BarModel model = BarModel.From(row.Snapshot, Now, 50, 80, 30);
                        string widths = " B " + BarPainter.ContentWidthB(model, scale).ToString("0.0", CultureInfo.InvariantCulture)
                            + " E " + BarPainter.ContentWidthE(model, scale).ToString("0.0", CultureInfo.InvariantCulture);
                        g.DrawString(row.Name + widths, labelFont, Brushes.Black, 4, y + taskbarHeight / 2 - 7);
                        int x = labelWidth;
                        foreach (bool light in new[] { false, true })
                        {
                            BarTheme theme = BarTheme.For(light);
                            foreach (BarForm form in forms)
                            {
                                int width = BarSizes.Scaled(BarSizes.Width(form), scale);
                                int stripWidth = BarSizes.Scaled(BarSizes.Width(form), 1.75) + pad * 2;
                                using (var strip = new SolidBrush(light ? Color.FromArgb(0xF3, 0xF3, 0xF3) : Color.FromArgb(0x20, 0x20, 0x20)))
                                {
                                    g.FillRectangle(strip, x, y, stripWidth, taskbarHeight);
                                }
                                using (Bitmap bar = BarPainter.Paint(form, model, theme, scale, width, taskbarHeight))
                                {
                                    g.DrawImage(bar, new Rectangle(x + stripWidth - pad - width, y, width, taskbarHeight), 0, 0, width, taskbarHeight, GraphicsUnit.Pixel);
                                }
                                x += stripWidth + pad;
                            }
                        }
                        y += taskbarHeight + 6;
                    }
                }
                using (var big = new Bitmap(sheetWidth * 2, sheetHeight * 2, PixelFormat.Format32bppArgb))
                using (Graphics zoom = Graphics.FromImage(big))
                {
                    zoom.InterpolationMode = InterpolationMode.NearestNeighbor;
                    zoom.PixelOffsetMode = PixelOffsetMode.Half;
                    zoom.DrawImage(sheet, 0, 0, big.Width, big.Height);
                    big.Save(Path.Combine(outDir, "render-sheet.png"), ImageFormat.Png);
                }
            }

            double needB = 0, needE = 0;
            foreach (double scale in scales)
            {
                float maxB = 0, maxE = 0, maxA = 0;
                foreach (Row row in rows)
                {
                    BarModel model = BarModel.From(row.Snapshot, Now, 50, 80, 30);
                    maxB = Math.Max(maxB, BarPainter.ContentWidthB(model, scale));
                    maxE = Math.Max(maxE, BarPainter.ContentWidthE(model, scale));
                    maxA = Math.Max(maxA, Math.Max(BarPainter.TextWidth(model.Five.LineA, 11, scale), BarPainter.TextWidth(model.Seven.LineA, 11, scale)));
                }
                Console.WriteLine("scale " + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + ": A text max " + maxA.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthA, scale) + ")"
                    + ", B content max " + maxB.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthB, scale) + ")"
                    + ", E content max " + maxE.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthE, scale) + ")");
                needB = Math.Max(needB, Math.Ceiling(maxB) / scale);
                needE = Math.Max(needE, Math.Ceiling(maxE) / scale);
            }
            // 16장 1번: 모든 배율에서 잘리지 않는 100% 기준 폭(이 값 이상이면 Scaled(폭, 배율)이 내용 폭 이상이다)
            Console.WriteLine("needed 100% width: B " + Math.Ceiling(needB) + ", E " + Math.Ceiling(needE));
            Console.WriteLine("saved " + Path.Combine(outDir, "render-sheet.png"));
            return 0;
        }
    }
}
