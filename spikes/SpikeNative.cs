using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace UsageBarSpikes
{
    internal static class Native
    {
        public const uint WS_POPUP = 0x80000000, WS_CHILD = 0x40000000, WS_CLIPSIBLINGS = 0x04000000;
        public const uint WS_EX_LAYERED = 0x00080000, WS_EX_TOOLWINDOW = 0x00000080, WS_EX_NOPARENTNOTIFY = 0x00000004, WS_EX_TOPMOST = 0x00000008;
        public const int GWL_STYLE = -16;
        public const uint SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public const int WM_RBUTTONUP = 0x0205, WM_CONTEXTMENU = 0x007B;
        public const uint TPM_RIGHTBUTTON = 0x0002, TPM_RETURNCMD = 0x0100;
        public const uint MF_STRING = 0x0000, MF_SEPARATOR = 0x0800;
        public const uint TTS_ALWAYSTIP = 0x01, TTS_NOPREFIX = 0x02;
        public const uint TTF_IDISHWND = 0x0001, TTF_SUBCLASS = 0x0010;
        public const uint TTM_SETMAXTIPWIDTH = 0x0418, TTM_ADDTOOLW = 0x0432;
        public const uint SRCCOPY = 0x00CC0020, CAPTUREBLT = 0x40000000;

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] public struct INITCOMMONCONTROLSEX { public int dwSize; public uint dwICC; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct TOOLINFO
        {
            public int cbSize;
            public uint uFlags;
            public IntPtr hwnd;
            public IntPtr uId;
            public RECT rect;
            public IntPtr hinst;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszText;
            public IntPtr lParam;
            public IntPtr lpReserved;
        }

        public delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")] private static extern int GetClassNameW(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowExW")] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr hwnd, ref POINT point);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] public static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE size, IntPtr hdcSrc, ref POINT pptSrc, uint key, ref BLENDFUNCTION blend, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int width, int height, IntPtr hdcSrc, int xSrc, int ySrc, uint rop);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")]
        public static extern IntPtr CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")] public static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")] public static extern IntPtr SendToolInfo(IntPtr hwnd, uint msg, IntPtr wParam, ref TOOLINFO info);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "AppendMenuW")] public static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr id, string text);
        [DllImport("user32.dll")] public static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);
        [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr menu);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("comctl32.dll")] public static extern bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc);

        public static string GetClassName(IntPtr hwnd)
        {
            var sb = new StringBuilder(256);
            GetClassNameW(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        // 주 작업표시줄을 맨 앞에, 보조 작업표시줄을 뒤에 둔다(설계서 7.4).
        public static List<IntPtr> FindTaskbars()
        {
            var result = new List<IntPtr>();
            EnumWindows((hwnd, lParam) =>
            {
                string cls = GetClassName(hwnd);
                if (cls == "Shell_TrayWnd") result.Insert(0, hwnd);
                else if (cls == "Shell_SecondaryTrayWnd") result.Add(hwnd);
                return true;
            }, IntPtr.Zero);
            return result;
        }

        public static List<IntPtr> ChildWindows(IntPtr parent)
        {
            var result = new List<IntPtr>();
            EnumChildWindows(parent, (hwnd, lParam) => { result.Add(hwnd); return true; }, IntPtr.Zero);
            return result;
        }

        public static string Fmt(RECT r)
        {
            return r.Left + "," + r.Top + "," + r.Right + "," + r.Bottom + " (" + (r.Right - r.Left) + "x" + (r.Bottom - r.Top) + ")";
        }

        public static bool IsLightTaskbar()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                return value is int && (int)value == 1;
            }
        }

        public static void InitCommonControls()
        {
            var icc = new INITCOMMONCONTROLSEX();
            icc.dwSize = Marshal.SizeOf(typeof(INITCOMMONCONTROLSEX));
            icc.dwICC = 0xFF;   // ICC_WIN95_CLASSES (툴팁 포함)
            InitCommonControlsEx(ref icc);
        }

        // 32bpp ARGB 비트맵을 픽셀 단위 알파로 레이어드 창에 올린다(설계서 6.1).
        public static bool UpdateLayered(IntPtr hwnd, Bitmap bitmap)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr memory = CreateCompatibleDC(screen);
            IntPtr hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            IntPtr old = SelectObject(memory, hBitmap);
            try
            {
                var size = new SIZE();
                size.cx = bitmap.Width;
                size.cy = bitmap.Height;
                var source = new POINT();
                var blend = new BLENDFUNCTION();
                blend.BlendOp = 0;               // AC_SRC_OVER
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1;           // AC_SRC_ALPHA
                return UpdateLayeredWindow(hwnd, screen, IntPtr.Zero, ref size, memory, ref source, 0, ref blend, 2 /* ULW_ALPHA */);
            }
            finally
            {
                SelectObject(memory, old);
                DeleteObject(hBitmap);
                DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }

        // 레이어드 창까지 담기도록 CAPTUREBLT로 화면을 복사한다.
        // Graphics.CopyFromScreen은 SourceCopy | CaptureBlt 조합을 InvalidEnumArgumentException으로 거부해서 BitBlt를 직접 부른다.
        public static Bitmap Capture(int x, int y, int width, int height)
        {
            var bitmap = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                IntPtr target = g.GetHdc();
                IntPtr screen = GetDC(IntPtr.Zero);
                try
                {
                    BitBlt(target, 0, 0, width, height, screen, x, y, SRCCOPY | CAPTUREBLT);
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, screen);
                    g.ReleaseHdc(target);
                }
            }
            return bitmap;
        }

        public static Bitmap Zoom(Bitmap source, int factor)
        {
            var big = new Bitmap(source.Width * factor, source.Height * factor);
            using (Graphics g = Graphics.FromImage(big))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(source, 0, 0, big.Width, big.Height);
            }
            return big;
        }
    }
}
