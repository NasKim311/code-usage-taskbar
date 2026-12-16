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
    }
}
