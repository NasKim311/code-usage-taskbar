using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Automation;

namespace UsageBarSpikes
{
    internal static class ScanSpike
    {
        private sealed class Element
        {
            public int Depth;
            public string Type;
            public string ClassName;
            public string AutomationId;
            public string Name;
            public System.Windows.Rect Rect;
            public bool Offscreen;

            public override string ToString()
            {
                string r = Rect.IsEmpty ? "empty" : ((int)Rect.Left + "," + (int)Rect.Top + "," + (int)Rect.Right + "," + (int)Rect.Bottom);
                return new string(' ', Depth * 2) + Type + " class=" + ClassName + " id=" + AutomationId + " rect=" + r + " offscreen=" + Offscreen + " name=" + Name;
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            int index = 0;
            foreach (IntPtr taskbar in Native.FindTaskbars())
            {
                var lines = new List<string>();
                Native.RECT tb;
                Native.GetWindowRect(taskbar, out tb);
                lines.Add("taskbar class=" + Native.GetClassName(taskbar) + " rect=" + Native.Fmt(tb) + " dpi=" + Native.GetDpiForWindow(taskbar));
                foreach (IntPtr child in Native.ChildWindows(taskbar))
                {
                    Native.RECT cr;
                    Native.GetWindowRect(child, out cr);
                    lines.Add("hwnd class=" + Native.GetClassName(child) + " rect=" + Native.Fmt(cr) + " visible=" + Native.IsWindowVisible(child));
                }
                List<Element> elements = null;
                for (int run = 1; run <= 3; run++)
                {
                    var watch = Stopwatch.StartNew();
                    elements = Walk(taskbar);
                    watch.Stop();
                    lines.Add("uia run " + run + ": " + elements.Count + " elements, " + watch.ElapsedMilliseconds + " ms");
                }
                foreach (Element e in elements) lines.Add("uia " + e);
                File.WriteAllLines(Path.Combine(outDir, "scan-" + index + ".txt"), lines, new UTF8Encoding(false));
                SaveAnnotated(taskbar, tb, elements, outDir, index);
                Console.WriteLine("scan-" + index + " " + Native.GetClassName(taskbar) + " elements=" + elements.Count);
                index++;
            }
            return 0;
        }

        private static List<Element> Walk(IntPtr hwnd)
        {
            var list = new List<Element>();
            Visit(TreeWalker.ControlViewWalker, AutomationElement.FromHandle(hwnd), 0, list);
            return list;
        }

        private static void Visit(TreeWalker walker, AutomationElement parent, int depth, List<Element> list)
        {
            if (depth >= 12) return;
            AutomationElement child;
            try { child = walker.GetFirstChild(parent); }
            catch (ElementNotAvailableException) { return; }
            while (child != null)
            {
                try
                {
                    AutomationElement.AutomationElementInformation info = child.Current;
                    var e = new Element();
                    e.Depth = depth + 1;
                    e.Type = info.ControlType.ProgrammaticName;
                    e.ClassName = info.ClassName;
                    e.AutomationId = info.AutomationId;
                    e.Name = info.Name != null && info.Name.Length > 40 ? info.Name.Substring(0, 40) + "…" : info.Name;
                    e.Rect = info.BoundingRectangle;
                    e.Offscreen = info.IsOffscreen;
                    list.Add(e);
                    Visit(walker, child, depth + 1, list);
                }
                catch (ElementNotAvailableException) { }
                try { child = walker.GetNextSibling(child); }
                catch (ElementNotAvailableException) { child = null; }
            }
        }

        // 화면에 그려진 요소 사각형(깊이별 색)과 TrayNotifyWnd(빨간 점선)를 캡처 위에 그린다.
        private static void SaveAnnotated(IntPtr taskbar, Native.RECT tb, List<Element> elements, string outDir, int index)
        {
            int width = tb.Right - tb.Left;
            int height = tb.Bottom - tb.Top;
            if (width <= 0 || height <= 0) return;
            using (Bitmap shot = Native.Capture(tb.Left, tb.Top, width, height))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    Color[] palette = { Color.Lime, Color.Cyan, Color.Yellow, Color.Magenta, Color.Orange, Color.DeepSkyBlue };
                    foreach (Element e in elements)
                    {
                        if (e.Rect.IsEmpty || e.Offscreen) continue;
                        using (var pen = new Pen(palette[e.Depth % palette.Length], 1))
                        {
                            g.DrawRectangle(pen, (float)(e.Rect.Left - tb.Left), (float)(e.Rect.Top - tb.Top), (float)e.Rect.Width - 1, (float)e.Rect.Height - 1);
                        }
                    }
                    IntPtr tray = Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
                    Native.RECT tr;
                    if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out tr))
                    {
                        using (var pen = new Pen(Color.Red, 2))
                        {
                            pen.DashStyle = DashStyle.Dash;
                            g.DrawRectangle(pen, tr.Left - tb.Left, tr.Top - tb.Top, tr.Right - tr.Left - 1, tr.Bottom - tr.Top - 1);
                        }
                    }
                }
                shot.Save(Path.Combine(outDir, "scan-" + index + ".png"), ImageFormat.Png);
                int cropWidth = Math.Min(width, 900);
                using (Bitmap crop = shot.Clone(new Rectangle(width - cropWidth, 0, cropWidth, height), shot.PixelFormat))
                using (Bitmap big = Native.Zoom(crop, 2))
                {
                    big.Save(Path.Combine(outDir, "scan-" + index + "-right.png"), ImageFormat.Png);
                }
            }
        }
    }
}
