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

        // ── T4: 미니 창(레이어드 창, 자식 창 붙이기, 메뉴). D4에서 위쪽 창(툴팁) 선언을 더했다 ──

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const uint WS_POPUP = 0x80000000;
        public const uint WS_CHILD = 0x40000000;
        public const uint WS_CLIPSIBLINGS = 0x04000000;
        public const uint WS_EX_NOPARENTNOTIFY = 0x00000004;
        public const uint WS_EX_TOPMOST = 0x00000008;
        public const uint WS_EX_TRANSPARENT = 0x00000020;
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
        public const int SW_SHOWNOACTIVATE = 4;
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;
        public const int MA_NOACTIVATEANDEAT = 4;
        public const int WM_CONTEXTMENU = 0x007B;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_MOUSELEAVE = 0x02A3;
        public const uint TME_LEAVE = 0x00000002;
        // 6.5 직접 그린 메뉴(D5)
        public const int SW_SHOW = 5;
        public const int WM_ACTIVATE = 0x0006;
        public const int WA_INACTIVE = 0;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_CHAR = 0x0102;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int WM_SYSCHAR = 0x0106;
        // 활성 위쪽 창(메뉴·패널)이 WinForms 메시지 루프에서 모든 키를 받게 한다(D6 Step 4)
        public const int WM_GETDLGCODE = 0x0087;
        public const int DLGC_WANTALLKEYS = 0x0004;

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

        [StructLayout(LayoutKind.Sequential)]
        public struct TRACKMOUSEEVENT
        {
            public int cbSize;
            public uint dwFlags;
            public IntPtr hwndTrack;
            public uint dwHoverTime;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT eventTrack);

        // 커서가 창을 벗어나면 WM_MOUSELEAVE를 한 번 받게 한다(받은 뒤에는 다시 걸어야 한다).
        public static bool TrackMouseLeave(IntPtr hwnd)
        {
            var track = new TRACKMOUSEEVENT();
            track.cbSize = Marshal.SizeOf(typeof(TRACKMOUSEEVENT));
            track.dwFlags = TME_LEAVE;
            track.hwndTrack = hwnd;
            return TrackMouseEvent(ref track);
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

        // 위쪽 창(D4): 자리(pptDst)도 함께 바꾼다.
        [DllImport("user32.dll", EntryPoint = "UpdateLayeredWindow")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UpdateLayeredWindowAt(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE size, IntPtr hdcSrc, ref POINT pptSrc, uint key, ref BLENDFUNCTION blend, uint flags);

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

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        public const uint MSGFLT_ALLOW = 1;

        // 6.5, 11단계: 관리자 권한 창이 낮은 권한 프로세스의 메시지 하나를 받도록 허용한다(UIPI).
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, uint message, uint action, IntPtr changeFilterStruct);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hwnd);

        [DllImport("comctl32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc);

        // 공용 컨트롤 v6(app.manifest) 창 클래스를 등록한다. 대화상자(TaskDialog)를 띄우기 전에 한 번 부른다.
        // T4에서는 Windows 기본 툴팁도 썼으나, D4에서 직접 그린 툴팁(6.4)으로 바꿨다.
        public static void InitCommonControls()
        {
            var icc = new INITCOMMONCONTROLSEX();
            icc.dwSize = Marshal.SizeOf(typeof(INITCOMMONCONTROLSEX));
            icc.dwICC = 0x000000FF;   // ICC_WIN95_CLASSES
            InitCommonControlsEx(ref icc);
        }

        // 32bpp ARGB 비트맵을 픽셀 단위 알파로 레이어드 창에 올린다(6.1). 위치는 바꾸지 않고 크기는 비트맵에 맞춘다.
        public static bool UpdateLayered(IntPtr hwnd, System.Drawing.Bitmap bitmap)
        {
            return UpdateLayered(hwnd, bitmap, null);
        }

        // 위쪽 창(D4): 비트맵을 올리면서 창 왼쪽 위를 화면 (x, y)로 옮긴다. 크기는 비트맵에 맞춘다.
        public static bool UpdateLayeredAt(IntPtr hwnd, System.Drawing.Bitmap bitmap, int x, int y)
        {
            return UpdateLayeredAt(hwnd, bitmap, x, y, 255);
        }

        // alpha: 창 전체 투명도(0~255). 비트맵 알파에 곱해진다(6.8 패널 열기·닫기).
        public static bool UpdateLayeredAt(IntPtr hwnd, System.Drawing.Bitmap bitmap, int x, int y, byte alpha)
        {
            var destination = new POINT();
            destination.X = x;
            destination.Y = y;
            return UpdateLayered(hwnd, bitmap, destination, alpha);
        }

        private static bool UpdateLayered(IntPtr hwnd, System.Drawing.Bitmap bitmap, POINT? destination)
        {
            return UpdateLayered(hwnd, bitmap, destination, 255);
        }

        private static bool UpdateLayered(IntPtr hwnd, System.Drawing.Bitmap bitmap, POINT? destination, byte alpha)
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
                blend.SourceConstantAlpha = alpha;
                blend.AlphaFormat = 1;            // AC_SRC_ALPHA
                if (!destination.HasValue) return UpdateLayeredWindow(hwnd, screen, IntPtr.Zero, ref size, memory, ref source, 0, ref blend, 2 /* ULW_ALPHA */);
                POINT point = destination.Value;
                return UpdateLayeredWindowAt(hwnd, screen, ref point, ref size, memory, ref source, 0, ref blend, 2 /* ULW_ALPHA */);
            }
            finally
            {
                SelectObject(memory, old);
                DeleteObject(hBitmap);
                DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }

        // ── T5: 작업표시줄 목록, 최상위 창 이벤트, 모니터 ──

        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
        public delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_OBJECT_CREATE = 0x8000;
        public const uint EVENT_OBJECT_HIDE = 0x8003;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        public const int OBJID_WINDOW = 0;
        public const int CHILDID_SELF = 0;
        public const uint GW_OWNER = 4;
        public const uint GA_ROOT = 2;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const int QUNS_BUSY = 2;
        public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        public const int QUNS_PRESENTATION_MODE = 4;
        public const int DWMWA_CLOAKED = 14;
        public const uint WS_CAPTION = 0x00C00000;

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")]
        private static extern int GetClassNameW(IntPtr hwnd, StringBuilder name, int max);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsZoomed(IntPtr hwnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")]
        public static extern uint RegisterWindowMessage(string name);

        public static string ClassName(IntPtr hwnd)
        {
            var name = new StringBuilder(256);
            GetClassNameW(hwnd, name, name.Capacity);
            return name.ToString();
        }

        // 최상위 창을 한 번 훑어 작업표시줄 목록(주 작업표시줄을 맨 앞에)과 모니터별 보이는 앱 창 목록을 얻는다
        // (7.4 1, 7.2.3 2초 점검의 싼 값). 모니터별로 적으므로 창을 다른 모니터로 옮겨도 값이 바뀐다(확인 12).
        // 다른 가상 데스크톱의 창은 가려져(cloaked) 있어도 IsWindowVisible이 참이므로 뺀다. 수 대신 목록이라
        // 창 수가 같아도 구성이 바뀌면(가상 데스크톱 전환 등) 값이 바뀐다(7.2.3, T5 검토).
        public sealed class TopLevel
        {
            public readonly List<IntPtr> Taskbars = new List<IntPtr>();
            public string AppWindows = "";   // "모니터:창,창,…;" 목록. 비교에만 쓴다
        }

        public static TopLevel ScanTopLevel()
        {
            var result = new TopLevel();
            var perMonitor = new SortedDictionary<long, List<long>>();
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                string cls = ClassName(hwnd);
                if (cls == "Shell_TrayWnd") result.Taskbars.Insert(0, hwnd);
                else if (cls == "Shell_SecondaryTrayWnd") result.Taskbars.Add(hwnd);
                else if (IsWindowVisible(hwnd) && IsAppWindow(hwnd) && !IsCloaked(hwnd))
                {
                    long monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST).ToInt64();
                    List<long> windows;
                    if (!perMonitor.TryGetValue(monitor, out windows))
                    {
                        windows = new List<long>();
                        perMonitor[monitor] = windows;
                    }
                    windows.Add(hwnd.ToInt64());
                }
                return true;
            }, IntPtr.Zero);
            var key = new StringBuilder();
            foreach (KeyValuePair<long, List<long>> pair in perMonitor)
            {
                pair.Value.Sort();   // EnumWindows는 Z 순서라, 창을 누르기만 해도 순서가 바뀐다. 정렬해 구성만 비교한다
                key.Append(pair.Key).Append(':');
                foreach (long window in pair.Value) key.Append(window).Append(',');
                key.Append(';');
            }
            result.AppWindows = key.ToString();
            return result;
        }

        // 다른 가상 데스크톱에 있거나 셸이 숨겨 둔 창(DWMWA_CLOAKED). 읽지 못하면 가려지지 않은 것으로 본다.
        public static bool IsCloaked(IntPtr hwnd)
        {
            int cloaked;
            return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0;
        }

        // 제목 표시줄이 있는 최대화 창인가(7.1 2: 겹침 방식에서 전체 화면 앱으로 보지 않는다)
        public static bool IsCaptionedMaximized(IntPtr hwnd)
        {
            uint style = unchecked((uint)GetWindowLong(hwnd, GWL_STYLE));
            return IsZoomed(hwnd) && (style & WS_CAPTION) == WS_CAPTION;
        }

        // 작업표시줄 단추가 생길 수 있는 최상위 창인가(7.2.3 이벤트 거르기)
        public static bool IsAppWindow(IntPtr hwnd)
        {
            if (GetAncestor(hwnd, GA_ROOT) != hwnd) return false;
            uint exStyle = unchecked((uint)GetWindowLong(hwnd, GWL_EXSTYLE));
            return WindowRules.IsAppWindow(exStyle, GetWindow(hwnd, GW_OWNER) != IntPtr.Zero);
        }

        // 창이 있는 모니터의 작업 영역(작업표시줄을 뺀 사각형, 화면 좌표). 위쪽 창을 안으로 당길 때 쓴다(6.4). 실패하면 빈 사각형.
        public static PxRect WorkArea(IntPtr hwnd)
        {
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return new PxRect();
            return new PxRect(info.rcWork.Left, info.rcWork.Top, info.rcWork.Right, info.rcWork.Bottom);
        }

        // 창이 있는 모니터의 사각형(화면 좌표)
        public static PxRect MonitorRect(IntPtr hwnd)
        {
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return new PxRect();
            return new PxRect(info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom);
        }

        // 6.8: Windows 설정의 "애니메이션 효과"(SPI_GETCLIENTAREAANIMATION). 읽지 못하면 켜진 것으로 본다.
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
        private static extern bool SystemParametersInfoBool(uint action, uint param, out bool value, uint winIni);

        public static bool ClientAreaAnimation()
        {
            bool enabled;
            return !SystemParametersInfoBool(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out enabled, 0) || enabled;
        }

        // 7.1 2의 보조 판단. 실패하면 0.
        public static int UserNotificationState()
        {
            int state;
            return SHQueryUserNotificationState(out state) == 0 ? state : 0;
        }

        // ── T6: GUI 진입(두 번째 실행 알림, 방송 메시지) ──

        public const int WM_SETTINGCHANGE = 0x001A;
        public const int WM_TIMECHANGE = 0x001E;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")]
        public static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AllowSetForegroundWindow(uint processId);

        // ── T7: 대화상자(TaskDialogIndirect, 공용 컨트롤 v6)와 모니터 작업 영역 ──

        public const uint SWP_NOZORDER = 0x0004;
        public const uint TDF_ALLOW_DIALOG_CANCELLATION = 0x0008;
        public const uint TDF_VERIFICATION_FLAG_CHECKED = 0x0100;
        public const uint TDF_POSITION_RELATIVE_TO_WINDOW = 0x1000;
        public const uint TDF_SIZE_TO_CONTENT = 0x01000000;
        public static readonly IntPtr TD_WARNING_ICON = new IntPtr(0xFFFF);       // MAKEINTRESOURCEW(-1)
        public static readonly IntPtr TD_INFORMATION_ICON = new IntPtr(0xFFFD);   // MAKEINTRESOURCEW(-3)
        public const uint TDN_CREATED = 0;
        public const uint TDM_CLICK_BUTTON = 0x0466;         // WM_USER + 102
        public const uint TDM_CLICK_VERIFICATION = 0x0471;   // WM_USER + 113

        public delegate int TaskDialogCallback(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData);

        // commctrl.h는 두 구조체를 1바이트 단위로 묶는다(pshpack1). x64에서 TASKDIALOGCONFIG는 160바이트다(T7 DialogCheck로 확인).
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        public struct TASKDIALOG_BUTTON
        {
            public int nButtonID;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszButtonText;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        public struct TASKDIALOGCONFIG
        {
            public uint cbSize;
            public IntPtr hwndParent;
            public IntPtr hInstance;
            public uint dwFlags;
            public uint dwCommonButtons;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszWindowTitle;
            public IntPtr hMainIcon;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszMainInstruction;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszContent;
            public uint cButtons;
            public IntPtr pButtons;
            public int nDefaultButton;
            public uint cRadioButtons;
            public IntPtr pRadioButtons;
            public int nDefaultRadioButton;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszVerificationText;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszExpandedInformation;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszExpandedControlText;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszCollapsedControlText;
            public IntPtr hFooterIcon;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszFooter;
            public TaskDialogCallback pfCallback;
            public IntPtr lpCallbackData;
            public uint cxWidth;
        }

        [DllImport("comctl32.dll", CharSet = CharSet.Unicode)]
        public static extern int TaskDialogIndirect(ref TASKDIALOGCONFIG config, out int button, out int radioButton, [MarshalAs(UnmanagedType.Bool)] out bool verificationChecked);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

        // 점이 있는 모니터의 사각형과 DPI 배율(메뉴, 6.5). 실패하면 빈 사각형, 배율은 1이다.
        public static void MonitorAt(POINT point, out PxRect monitorRect, out double scale)
        {
            monitorRect = new PxRect();
            scale = 1.0;
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero) return;
            if (GetMonitorInfo(monitor, ref info)) monitorRect = new PxRect(info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom);
            uint dpiX;
            uint dpiY;
            try
            {
                if (GetDpiForMonitor(monitor, 0, out dpiX, out dpiY) == 0 && dpiX > 0) scale = dpiX / 96.0;   // MDT_EFFECTIVE_DPI
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (DllNotFoundException)
            {
            }
        }

        // 점이 있는 모니터의 작업 영역(작업표시줄을 뺀 사각형)
        public static PxRect WorkAreaAt(POINT point)
        {
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return new PxRect();
            return new PxRect(info.rcWork.Left, info.rcWork.Top, info.rcWork.Right, info.rcWork.Bottom);
        }
    }
}
