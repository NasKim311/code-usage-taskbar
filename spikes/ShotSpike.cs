using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace UsageBarSpikes
{
    internal static class ShotSpike
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            int index = 0;
            foreach (IntPtr taskbar in Native.FindTaskbars())
            {
                Native.RECT tb;
                Native.GetWindowRect(taskbar, out tb);
                float scale = Native.GetDpiForWindow(taskbar) / 96f;
                int width = Math.Min(tb.Right - tb.Left, (int)(700 * scale));
                int height = tb.Bottom - tb.Top;
                string file = Path.Combine(outDir, "shot-" + index + ".png");
                using (Bitmap shot = Native.Capture(tb.Right - width, tb.Top, width, height))
                using (Bitmap big = Native.Zoom(shot, 2))
                {
                    big.Save(file, ImageFormat.Png);
                }
                Console.WriteLine(file + " class=" + Native.GetClassName(taskbar) + " rect=" + Native.Fmt(tb) + " dpi=" + (int)(scale * 96));
                index++;
            }
            return 0;
        }
    }
}
