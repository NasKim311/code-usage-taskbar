using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace UsageBar
{
    // Win32 선언(3장). 브리지가 쓰는 TerminateProcess만 예외로 Program.cs에 있다(브리지가 이 클래스를 불러오지 않게).
    // 작업 항목마다 이 클래스 끝에 선언을 더한다(T3 요소 수집, T4 미니 창, T5 작업표시줄 관리, T6 GUI 진입, T7 대화상자).
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowExW")]
        public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        // 창 사각형(화면 좌표). 실패하면 빈 사각형.
        public static PxRect WindowRect(IntPtr hwnd)
        {
            RECT r;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out r)) return new PxRect();
            return new PxRect(r.Left, r.Top, r.Right, r.Bottom);
        }

        // 주 작업표시줄의 Win32 TrayNotifyWnd 사각형(7.2.1 2). 없으면 빈 사각형.
        public static PxRect TrayNotifyRect(IntPtr taskbar)
        {
            return WindowRect(FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null));
        }

        public static int? TrayNotifyLeft(IntPtr taskbar)
        {
            PxRect tray = TrayNotifyRect(taskbar);
            if (tray.IsEmpty) return null;
            return tray.Left;
        }

        // ── T4: 미니 창(레이어드 창, 자식 창 붙이기, 툴팁, 메뉴) ──

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const uint WS_POPUP = 0x80000000;
        public const uint WS_CHILD = 0x40000000;
        public const uint WS_CLIPSIBLINGS = 0x04000000;
        public const uint WS_EX_NOPARENTNOTIFY = 0x00000004;
        public const uint WS_EX_TOPMOST = 0x00000008;
        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_LAYERED = 0x00080000;
        public const uint WS_EX_NOACTIVATE = 0x08000000;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const int SW_HIDE = 0;
        public const int WM_NULL = 0x0000;
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;
        public const int WM_CONTEXTMENU = 0x007B;
        public const int WM_RBUTTONUP = 0x0205;
        public const uint TTS_ALWAYSTIP = 0x01;
        public const uint TTS_NOPREFIX = 0x02;
        public const uint TTF_IDISHWND = 0x0001;
        public const uint TTF_SUBCLASS = 0x0010;
        public const uint TTM_SETMAXTIPWIDTH = 0x0418;
        public const uint TTM_ADDTOOLW = 0x0432;
        public const uint TTM_UPDATETIPTEXTW = 0x0439;
        public const uint MF_STRING = 0x0000;
        public const uint MF_CHECKED = 0x0008;
        public const uint MF_SEPARATOR = 0x0800;
        public const uint TPM_RIGHTBUTTON = 0x0002;
        public const uint TPM_RETURNCMD = 0x0100;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INITCOMMONCONTROLSEX
        {
            public int dwSize;
            public uint dwICC;
        }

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

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        public static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        public static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetParent(IntPtr child, IntPtr parent);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hwnd, int command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ScreenToClient(IntPtr hwnd, ref POINT point);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE size, IntPtr hdcSrc, ref POINT pptSrc, uint key, ref BLENDFUNCTION blend, uint flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")]
        public static extern IntPtr CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        public static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
        public static extern IntPtr SendToolInfo(IntPtr hwnd, uint msg, IntPtr wParam, ref TOOLINFO info);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "AppendMenuW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr id, string text);

        [DllImport("user32.dll")]
        public static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyMenu(IntPtr menu);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hwnd);

        [DllImport("comctl32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc);

        // 툴팁 컨트롤을 쓰기 전에 한 번 부른다(공용 컨트롤 v6, app.manifest).
        public static void InitCommonControls()
        {
            var icc = new INITCOMMONCONTROLSEX();
            icc.dwSize = Marshal.SizeOf(typeof(INITCOMMONCONTROLSEX));
            icc.dwICC = 0x000000FF;   // ICC_WIN95_CLASSES(툴팁 포함)
            InitCommonControlsEx(ref icc);
        }

        // 32bpp ARGB 비트맵을 픽셀 단위 알파로 레이어드 창에 올린다(6.1). 위치는 바꾸지 않고 크기는 비트맵에 맞춘다.
        public static bool UpdateLayered(IntPtr hwnd, System.Drawing.Bitmap bitmap)
        {
            // GetHbitmap만 예외를 낼 수 있으므로 DC보다 먼저 얻어, 예외가 나도 풀 자원이 없게 한다.
            IntPtr hBitmap = bitmap.GetHbitmap(System.Drawing.Color.FromArgb(0));
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr memory = CreateCompatibleDC(screen);
            IntPtr old = SelectObject(memory, hBitmap);
            try
            {
                var size = new SIZE();
                size.cx = bitmap.Width;
                size.cy = bitmap.Height;
                var source = new POINT();
                var blend = new BLENDFUNCTION();
                blend.BlendOp = 0;                // AC_SRC_OVER
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1;            // AC_SRC_ALPHA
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
    }
}
