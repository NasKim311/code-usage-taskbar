using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using UsageBar;

namespace UsageBarSpikes
{
    // T3: 이 PC의 작업표시줄마다 TaskbarScanner를 세 번 돌려 기준선·장애물·빈 자리·형태·걸린 시간을 보이고,
    // 화면 캡처 위에 장애물(초록), 기준선(빨강), 자리 잡을 창(노랑)을 그려 저장한다. 작업표시줄을 읽기만 한다.
    internal static class ScannerCheck
    {
        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            List<IntPtr> taskbars = Native.FindTaskbars();
            for (int i = 0; i < taskbars.Count; i++)
            {
                IntPtr taskbar = taskbars[i];
                string cls = Native.GetClassName(taskbar);
                bool primary = cls == "Shell_TrayWnd";
                TaskbarScan scan = null;
                for (int run = 1; run <= 3; run++)
                {
                    scan = TaskbarScanner.Scan(taskbar, primary, IntPtr.Zero);
                    Console.WriteLine("taskbar " + i + " run " + run + ": " + scan.ElapsedMs + " ms, " + scan.ElementCount + " elements, uiaOk=" + scan.UiaOk
                        + (scan.UiaError == null ? "" : " error=" + scan.UiaError.GetType().Name));
                }
                PxRect rect = UsageBar.Native.WindowRect(taskbar);
                double scale = Native.GetDpiForWindow(taskbar) / 96.0;
                var input = new PlacementInput();
                input.Taskbar = rect;
                input.Scale = scale;
                input.BaselineX = scan.BaselineX;
                input.Obstacles = scan.Obstacles;
                Placement placement = BarPlacement.Compute(input);
                int nearest = int.MinValue;
                foreach (PxRect o in scan.Obstacles) nearest = Math.Max(nearest, o.Right);
                Console.WriteLine("taskbar " + i + " " + cls + " rect=" + rect + " scale=" + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + " source=" + scan.Source + " baseline=" + (scan.BaselineX.HasValue ? scan.BaselineX.Value.ToString(CultureInfo.InvariantCulture) : "-")
                    + " obstacles=" + scan.Obstacles.Count + " nearestRight=" + (nearest == int.MinValue ? "-" : nearest.ToString(CultureInfo.InvariantCulture))
                    + " free=" + placement.FreeWidth + " form=" + placement.Form + " window=" + placement.Window);
                Save(outDir, i, rect, scan, placement);
            }
            return 0;
        }

        private static void Save(string outDir, int index, PxRect rect, TaskbarScan scan, Placement placement)
        {
            if (rect.IsEmpty) return;
            using (Bitmap shot = Native.Capture(rect.Left, rect.Top, rect.Width, rect.Height))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    using (var green = new Pen(Color.Lime, 1))
                    {
                        foreach (PxRect o in scan.Obstacles) g.DrawRectangle(green, o.Left - rect.Left, o.Top - rect.Top, o.Width - 1, o.Height - 1);
                    }
                    if (scan.BaselineX.HasValue)
                    {
                        using (var red = new Pen(Color.Red, 2)) g.DrawLine(red, scan.BaselineX.Value - rect.Left, 0, scan.BaselineX.Value - rect.Left, rect.Height);
                    }
                    if (placement.Form != BarForm.Hidden)
                    {
                        using (var yellow = new Pen(Color.Yellow, 2))
                        {
                            PxRect w = placement.Window;
                            g.DrawRectangle(yellow, w.Left - rect.Left, w.Top - rect.Top, w.Width - 1, w.Height - 1);
                        }
                    }
                }
                int cropWidth = Math.Min(rect.Width, 900);
                using (Bitmap crop = shot.Clone(new Rectangle(rect.Width - cropWidth, 0, cropWidth, rect.Height), shot.PixelFormat))
                using (Bitmap big = Native.Zoom(crop, 2))
                {
                    big.Save(Path.Combine(outDir, "scannercheck-" + index + ".png"), ImageFormat.Png);
                }
            }
        }
    }
}
