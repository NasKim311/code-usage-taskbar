# 1단계: 초기 검증 (설계서 13장)

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`. 작업 항목마다 CLAUDE.md 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** 설계의 전제 중 실패하면 설계를 바꿔야 하는 것(13장 1~10)을 제품 코드를 쓰기 전에 작은 검증 프로그램(스파이크)으로 확인하고, 결과를 설계서 13장에 기록한다.

**방식:** 스파이크는 `spikes/`에 두고 `spikes\build.cmd`로 빌드한다. 빌드 결과·로그·화면 캡처는 `spikes/bin/`에 생기며 커밋하지 않는다. 스파이크는 제품 코드가 아니므로 3단계 검토에서는 "측정 방법과 결론이 맞는지"를 본다.

**계획 검증:** 아래 스파이크 코드와 `spikes/build.cmd`는 2026-12-14 계획 작성 때 레포 밖 임시 폴더에서 빌드되는 것까지 확인했다(실행과 판단은 각 작업 항목에서 한다). `tee-tests.sh`는 문법 검사(`bash -n`)만 했다.

**실패하면:** 검증이 설계와 다르게 나오면(예: 자식 창이 안 그려짐) 멈추고 결과와 선택지를 Nas에게 보고한다. 설계를 바꾸는 결정은 Nas가 한다.

**기록 형식:** 설계서 13장의 해당 항목 끝에 한 줄을 붙인다. 예: `→ 결과(2026-12-15, Windows 11 23H2, 단일 모니터 150%): 렌더링 정상. 툴팁·메뉴 정상. 보조 작업표시줄은 장비가 없어 12.2 수동 테스트로 넘김.`

---

## V1. 작업표시줄 자식 창 (13장 1·5·10)

**확인할 것**
- 13.1: `Shell_TrayWnd`에 `SetParent`로 붙인 레이어드 자식 창이 그려지는가. 작업표시줄을 클릭해도 계속 보이는가.
- 13.5: `Shell_SecondaryTrayWnd`(보조 모니터)에서도 그려지는가. 모니터 DPI가 다를 때 크기가 맞는가.
- 13.10: 그 창에서 툴팁과 우클릭 메뉴가 정상인가(글자 사이 빈 곳에서도 툴팁이 뜨는가, 작업표시줄 메뉴 대신 우리 메뉴가 뜨는가, 바깥을 클릭하면 메뉴가 닫히는가).

**Files:**
- Create: `.gitignore`, `spikes/README.md`, `spikes/spike.manifest`, `spikes/build.cmd`, `spikes/SpikeNative.cs`, `spikes/ChildSpike.cs`, `spikes/ShotSpike.cs`

- [x] **Step 1: `.gitignore`와 `spikes/README.md` 만들기**

`.gitignore`:
```
dist/
spikes/bin/
```

`spikes/README.md`:
```markdown
# spikes

설계서 13장 초기 검증용 임시 코드다. 제품 코드가 아니며 `UsageBar.exe`에 들어가지 않는다.
빌드: `cmd //c .\\build.cmd`(Git Bash) 또는 `build.cmd`(명령 프롬프트). 결과·로그·화면 캡처는 `bin/`에 생기고 커밋하지 않는다.
사용 방법과 판단 기준은 `docs/superpowers/plans/2026-12-14-usagebar-1-verification.md`.
```

- [x] **Step 2: `spikes/spike.manifest` 만들기** (설계서 3장의 `app.manifest`와 같은 선언: Windows 8 이상 supportedOS는 자식 레이어드 창의 필수 조건, PerMonitorV2, 툴팁용 공용 컨트롤 v6)

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="1.0.0.0" name="UsageBar.Spike"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="asInvoker" uiAccess="false"/>
      </requestedPrivileges>
    </security>
  </trustInfo>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{4a2f28e3-53b9-4441-ba9c-d69d4a4a6e38}"/>
      <supportedOS Id="{1f676c76-80e1-4239-95bb-83d0f6d0da78}"/>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/>
    </application>
  </compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
  <dependency>
    <dependentAssembly>
      <assemblyIdentity type="win32" name="Microsoft.Windows.Common-Controls" version="6.0.0.0" processorArchitecture="*" publicKeyToken="6595b64144ccf1df" language="*"/>
    </dependentAssembly>
  </dependency>
</assembly>
```

- [x] **Step 3: `spikes/build.cmd` 만들기** (있는 스파이크만 빌드한다. V2~V4가 파일을 더한다)

```bat
@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo [spikes] csc.exe not found: %CSC%
  exit /b 1
)
if not exist bin mkdir bin
set "COMMON=/nologo /utf8output /codepage:65001 /optimize+ /win32manifest:spike.manifest"
set "UIA=/lib:%FW%\WPF /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll"
if exist ChildSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\ChildSpike.exe ChildSpike.cs SpikeNative.cs || exit /b 1 )
if exist ShotSpike.cs ( "%CSC%" %COMMON% /target:exe /out:bin\ShotSpike.exe ShotSpike.cs SpikeNative.cs || exit /b 1 )
if exist ScanSpike.cs ( "%CSC%" %COMMON% %UIA% /target:exe /out:bin\ScanSpike.exe ScanSpike.cs SpikeNative.cs || exit /b 1 )
if exist TeeSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\TeeSpike.exe TeeSpike.cs || exit /b 1 )
if exist CaptureSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\CaptureSpike.exe CaptureSpike.cs || exit /b 1 )
echo [spikes] ok
```

- [x] **Step 4: `spikes/SpikeNative.cs` 만들기** (스파이크 공용 Win32 선언과 화면 캡처 도우미)

```csharp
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
```

- [x] **Step 5: `spikes/ChildSpike.cs` 만들기** (작업표시줄마다 시안 A 모양 창 하나를 붙이고 툴팁·우클릭 메뉴를 단다. 10분 뒤 또는 메뉴 "종료"로 끝난다)

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace UsageBarSpikes
{
    internal static class ChildSpike
    {
        internal static StreamWriter Log;
        internal static OwnerWindow Owner;

        [STAThread]
        private static void Main()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            Log = new StreamWriter(Path.Combine(dir, "ChildSpike.log"), false, new UTF8Encoding(false));
            Log.AutoFlush = true;
            Log.WriteLine("start " + DateTime.Now.ToString("s") + " os=" + Environment.OSVersion.VersionString);
            Native.InitCommonControls();
            Owner = new OwnerWindow();
            var bars = new List<SpikeBar>();
            foreach (IntPtr taskbar in Native.FindTaskbars())
            {
                try { bars.Add(new SpikeBar(taskbar)); }
                catch (Exception ex) { Log.WriteLine("bar failed: " + ex); }
            }
            var stop = new Timer();
            stop.Interval = 10 * 60 * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            foreach (SpikeBar bar in bars) bar.DestroyHandle();
            Owner.DestroyHandle();
            Log.WriteLine("exit");
            Log.Dispose();
        }
    }

    // 툴팁·메뉴의 주인이 될 보이지 않는 최상위 창. 다른 프로세스(탐색기) 창을 주인으로 쓰지 않기 위해 둔다.
    internal sealed class OwnerWindow : NativeWindow
    {
        public OwnerWindow()
        {
            var cp = new CreateParams();
            cp.Caption = "UsageBarSpikeOwner";
            cp.Style = unchecked((int)Native.WS_POPUP);
            cp.ExStyle = (int)Native.WS_EX_TOOLWINDOW;
            CreateHandle(cp);
        }
    }

    internal sealed class SpikeBar : NativeWindow
    {
        private readonly int width;
        private readonly int height;
        private readonly float scale;

        public SpikeBar(IntPtr taskbar)
        {
            string cls = Native.GetClassName(taskbar);
            uint dpi = Native.GetDpiForWindow(taskbar);
            scale = dpi / 96f;
            width = (int)Math.Round(104 * scale);
            height = (int)Math.Round(40 * scale);
            Native.RECT tb;
            Native.GetWindowRect(taskbar, out tb);
            int right = AnchorRight(taskbar, tb);
            int x = right - (int)Math.Round(6 * scale) - width;
            int y = tb.Top + (tb.Bottom - tb.Top - height) / 2;

            var cp = new CreateParams();
            cp.Caption = "UsageBarSpike";
            cp.X = x;
            cp.Y = y;
            cp.Width = width;
            cp.Height = height;
            cp.Style = unchecked((int)Native.WS_POPUP);
            cp.ExStyle = (int)(Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOPARENTNOTIFY);
            CreateHandle(cp);

            // 설계서 7.1: WS_CHILD로 바꾼 뒤 SetParent로 작업표시줄에 붙인다.
            Native.SetWindowLong(Handle, Native.GWL_STYLE, unchecked((int)(Native.WS_CHILD | Native.WS_CLIPSIBLINGS)));
            IntPtr previous = Native.SetParent(Handle, taskbar);
            int error = Marshal.GetLastWin32Error();
            bool drawn = Draw();
            var point = new Native.POINT();
            point.X = x;
            point.Y = y;
            Native.ScreenToClient(taskbar, ref point);
            bool moved = Native.SetWindowPos(Handle, Native.HWND_TOP, point.X, point.Y, width, height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            bool tooltip = AddTooltip();
            Native.RECT mine;
            Native.GetWindowRect(Handle, out mine);
            ChildSpike.Log.WriteLine(string.Format(
                "bar class={0} taskbar={1} dpi={2} want=({3},{4} {5}x{6}) setParentOk={7} err={8} drawn={9} moved={10} tooltip={11} actual={12} visible={13} parentIsTaskbar={14}",
                cls, Native.Fmt(tb), dpi, x, y, width, height, previous != IntPtr.Zero, error, drawn, moved, tooltip,
                Native.Fmt(mine), Native.IsWindowVisible(Handle), Native.GetParent(Handle) == taskbar));
        }

        private int AnchorRight(IntPtr taskbar, Native.RECT tb)
        {
            IntPtr tray = Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
            Native.RECT r;
            if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out r) && r.Right > r.Left) return r.Left;
            return tb.Right - (int)Math.Round(260 * scale);
        }

        private bool Draw()
        {
            bool light = Native.IsLightTaskbar();
            Color text = light ? Color.FromArgb(0x1B, 0x1B, 0x1B) : Color.White;
            Color track = light ? Color.FromArgb(31, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);
            Color red = light ? Color.FromArgb(0xCF, 0x22, 0x2E) : Color.FromArgb(0xFF, 0x6A, 0x69);
            Color amber = light ? Color.FromArgb(0x9A, 0x67, 0x00) : Color.FromArgb(0xE3, 0xB3, 0x41);
            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.FromArgb(1, 0, 0, 0));   // 설계서 6.1: 알파 1 배경
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    using (var font = new Font("Segoe UI", 11f * scale, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(text))
                    {
                        g.DrawString("5h 81% · 1h20m", font, brush, -1f * scale, -1f * scale);
                        g.DrawString("7d 59% · 3d4h", font, brush, -1f * scale, 21f * scale);
                    }
                    Bar(g, track, red, 15, 0.81f);
                    Bar(g, track, amber, 37, 0.59f);
                }
                return Native.UpdateLayered(Handle, bitmap);
            }
        }

        private void Bar(Graphics g, Color track, Color fill, int top, float fraction)
        {
            float y = top * scale;
            float h = 3 * scale;
            using (var brush = new SolidBrush(track)) g.FillRectangle(brush, 0, y, width, h);
            using (var brush = new SolidBrush(fill)) g.FillRectangle(brush, 0, y, width * fraction, h);
        }

        private bool AddTooltip()
        {
            IntPtr tip = Native.CreateWindowEx(Native.WS_EX_TOPMOST, "tooltips_class32", null,
                Native.WS_POPUP | Native.TTS_ALWAYSTIP | Native.TTS_NOPREFIX,
                0, 0, 0, 0, ChildSpike.Owner.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (tip == IntPtr.Zero) return false;
            Native.SendMessage(tip, Native.TTM_SETMAXTIPWIDTH, IntPtr.Zero, new IntPtr((int)(600 * scale)));
            var info = new Native.TOOLINFO();
            info.cbSize = Marshal.SizeOf(typeof(Native.TOOLINFO));
            info.uFlags = Native.TTF_IDISHWND | Native.TTF_SUBCLASS;
            info.hwnd = Handle;
            info.uId = Handle;
            info.lpszText = "5시간 한도: 81% · 오후 3:00 초기화 (1시간 20분 후)\r\n7일 한도:  59% · 12/18(금) 오전 9:00 초기화 (3일 4시간 후)\r\n마지막 갱신: 3분 전";
            return Native.SendToolInfo(tip, Native.TTM_ADDTOOLW, IntPtr.Zero, ref info) != IntPtr.Zero;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_RBUTTONUP) { ShowMenu(); return; }
            if (m.Msg == Native.WM_CONTEXTMENU) return;   // 부모(작업표시줄)로 넘기면 작업표시줄 메뉴가 뜬다
            base.WndProc(ref m);
        }

        private void ShowMenu()
        {
            IntPtr menu = Native.CreatePopupMenu();
            Native.AppendMenu(menu, Native.MF_STRING, new IntPtr(1), "테스트 항목 (아무 일 없음)");
            Native.AppendMenu(menu, Native.MF_SEPARATOR, IntPtr.Zero, null);
            Native.AppendMenu(menu, Native.MF_STRING, new IntPtr(2), "종료");
            Native.POINT p;
            Native.GetCursorPos(out p);
            IntPtr owner = ChildSpike.Owner.Handle;
            bool foreground = Native.SetForegroundWindow(owner);
            int command = Native.TrackPopupMenuEx(menu, Native.TPM_RIGHTBUTTON | Native.TPM_RETURNCMD, p.X, p.Y, owner, IntPtr.Zero);
            Native.PostMessage(owner, 0 /* WM_NULL */, IntPtr.Zero, IntPtr.Zero);
            Native.DestroyMenu(menu);
            ChildSpike.Log.WriteLine("menu foreground=" + foreground + " command=" + command);
            if (command == 2) Application.Exit();
        }
    }
}
```

- [x] **Step 6: `spikes/ShotSpike.cs` 만들기** (작업표시줄마다 오른쪽 부분을 캡처해 2배로 키운 PNG. 로컬 확인용)

```csharp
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
```

- [x] **Step 7: 빌드**

Run (Git Bash, 레포 루트): `(cd spikes && cmd //c .\\build.cmd)`
Expected: 마지막 줄 `[spikes] ok`, `spikes/bin/ChildSpike.exe`와 `spikes/bin/ShotSpike.exe` 생성.

- [x] **Step 8: 실행하고 화면 캡처 확인**

Run: Bash 도구의 백그라운드 실행으로 `spikes/bin/ChildSpike.exe`를 띄운다. 2초 뒤 `spikes/bin/ShotSpike.exe spikes/bin`를 실행한다.
Expected:
- `spikes/bin/ChildSpike.log`에 작업표시줄마다 `bar ...` 줄이 있고 `setParentOk=True drawn=True moved=True tooltip=True visible=True parentIsTaskbar=True`.
- Read 도구로 `spikes/bin/shot-0.png`(보조 모니터가 있으면 `shot-1.png`…)를 열었을 때 알림 영역 왼쪽에 `5h 81% · 1h20m` / `7d 59% · 3d4h` 두 줄과 빨강·호박 막대가 보이고, 창 영역이 검은 사각형으로 덮여 있지 않다.

2026-12-14 실행 때는 위젯을 띄우기 전 `spikes/bin/ShotSpike.exe spikes/bin/before`, 띄운 뒤 `spikes/bin/ShotSpike.exe spikes/bin/after`로 나눠 캡처해 비교했다(권장). ChildSpike는 실행할 때마다 `ChildSpike.log`를 새로 쓰고 10분 뒤 스스로 끝나므로, 다시 띄우기 전에 이전 로그를 `ChildSpike-run1.log`처럼 다른 이름으로 보관한다.

- [x] **Step 9: Nas 화면 확인** (한 번에 묻는다)

Nas에게 확인 요청:
1. 작업표시줄(모니터마다)에 위젯이 보이는가. 알림 영역과 겹치는 것은 이 검증에서는 괜찮다(위치는 V2·T2에서 정한다).
2. 위젯 위에 마우스를 올리면 툴팁 3줄이 뜨는가. 글자 사이 빈 곳에 올려도 뜨는가.
3. 위젯을 우클릭하면 "테스트 항목 / 종료" 메뉴만 뜨는가(Windows 작업표시줄 메뉴가 같이 뜨지 않는가). 메뉴 바깥을 클릭하면 닫히는가.
4. 작업표시줄의 빈 곳과 앱 아이콘을 클릭한 뒤에도 위젯이 계속 보이는가.
5. 보조 모니터가 있으면 거기서도 1~4가 되는가. 모니터 배율이 서로 다르면 위젯 크기가 각 모니터에 맞는가.
6. 끝나면 메뉴의 "종료"를 누른다(종료 명령도 확인된다). 안 닫히면 Claude가 실행한 프로세스 ID로 끝낸다(`ps -W`로 ID 확인 → `taskkill //PID <ID> //F`).

- [x] **Step 10: 판단과 기록**

- 1~4가 되면 13.1·13.10 통과. 5는 장비가 없으면 "미확인 — 12.2 수동 테스트로 넘김"으로 적는다.
- 하나라도 안 되면 멈추고 Nas에게 보고한다. 선택지: (가) 원인을 더 조사(예: z-order, 작업표시줄 XAML 창과의 순서) (나) 13장 1번대로 겹침 방식(7.1)을 기본으로 전환.
- 설계서 13장 1·5·10 끝에 결과 한 줄씩 적는다(위 "기록 형식").

- [x] **Step 11: 검토 (CLAUDE.md 3단계)** — reviewer → review-checker. 넘길 것: 이 문서 V1, 스파이크 파일 목록, `spikes/bin/ChildSpike*.log`, 캡처(`spikes/bin/shot-*.png` 또는 `spikes/bin/before·after/shot-*.png`) 경로, Nas 확인 결과. 검토 초점: 측정이 13장 질문에 답하는지, 결론이 로그·캡처와 맞는지. Nas가 정한 것만 반영.

- [x] **Step 12: 마무리** — 체크하고 커밋 메시지를 준다. 예:

```
chore: 작업표시줄 자식 창 초기 검증(설계서 13장 1·5·10)

- spikes/: 검증용 ChildSpike·ShotSpike와 빌드 스크립트 추가
- .gitignore: dist/, spikes/bin/ 제외
- 설계서 13장 1·5·10에 검증 결과 기록
```

---

## V2. 작업표시줄 요소 읽기 (13장 2·6)

**확인할 것**
- 13.2: Windows 11에서 `TrayNotifyWnd` 사각형이 실제 알림 영역과 맞는가(Win32 보조 경로를 쓸 수 있는가).
- 13.6: UI Automation으로 읽은 앱 버튼·알림 영역·시계 사각형이 화면 좌표와 맞는가. 한 번 읽는 데 걸리는 시간(첫 회·반복).
- 16장 2번 후보를 만들 자료: 알림 영역(보조는 시계)을 이루는 요소의 클래스 이름·AutomationId·배치 간격.

**Files:**
- Create: `spikes/ScanSpike.cs`

- [x] **Step 1: `spikes/ScanSpike.cs` 만들기** (작업표시줄마다 Win32 자식 창과 UIA 요소를 모두 적고, 화면 캡처 위에 사각형을 그린다. 요소 이름에 창 제목이 들어갈 수 있으므로 결과는 `spikes/bin/`에만 둔다)

```csharp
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
```

- [x] **Step 2: 빌드** — `(cd spikes && cmd //c .\\build.cmd)` → `[spikes] ok`, `spikes/bin/ScanSpike.exe` 생성.

- [x] **Step 3: 실행** — `spikes/bin/ScanSpike.exe spikes/bin`
Expected: 작업표시줄마다 `scan-N.txt`, `scan-N.png`, `scan-N-right.png`. `uia run 1~3` 줄에 요소 수와 ms.

- [x] **Step 4: 분석** (Read 도구로 txt와 png를 연다)
1. 13.2: 빨간 점선(`TrayNotifyWnd`)이 실제 알림 영역(숨김 아이콘 화살표 ~ 시계)과 맞는지. 어긋나면 몇 px인지.
2. 13.6: 색 사각형이 실제 버튼·아이콘·시계 위치와 맞는지. 시작 버튼, 앱 버튼, 숨김 아이콘 화살표, 알림 아이콘, 시계, 알림 센터 버튼이 각각 요소로 잡히는지.
3. 시간: 첫 회와 2·3회 ms. 7.2.1의 1초 제한과 7.2.3의 "작업표시줄당 수십 ms 예상"과 비교.
4. 16장 2번 자료: 알림 영역(보조는 시계) 요소의 클래스 이름·AutomationId, 오른쪽 끝부터 이어진 요소 사이 간격(px), 그 왼쪽 첫 장애물(앱 버튼 등)과의 거리.
5. 가능하면 Nas에게 작업표시줄 정렬을 왼쪽으로 바꿔 달라고 하고 Step 3~4를 한 번 더 한다(선택. 끝나면 원래대로).

- [x] **Step 5: 16장 2번 후보를 Nas에게 제시하고 결정받기** — 후보 예: (가) 클래스 이름·AutomationId로 알림 영역 요소를 고른다(빌드마다 바뀔 위험) (나) 작업표시줄 오른쪽 끝부터 간격 N px 이하로 이어진 요소 묶음의 왼쪽 끝(N은 측정값 근거). 각 후보가 측정 자료에서 어떻게 나오는지 함께 보인다. 결정되면 설계서 7.2.2와 16장에 반영한다(3단계 예외).

- [x] **Step 6: 기록** — 설계서 13장 2·6 끝에 결과를 적는다(클래스 이름·수치만, 창 제목 금지).

- [x] **Step 7: 검토 (CLAUDE.md 3단계)** — 넘길 것: `spikes/ScanSpike.cs`, `spikes/bin/scan-*` 경로, 분석 요약. 검토 초점: 결론이 캡처·로그와 맞는지, 후보 규칙이 가운데·왼쪽 정렬과 보조 작업표시줄에서 모두 성립하는지.

- [x] **Step 8: 마무리** — 커밋 메시지 예:

```
chore: 작업표시줄 요소 읽기 초기 검증(설계서 13장 2·6)

- spikes/ScanSpike.cs: Win32 자식 창·UIA 요소 사각형과 읽는 시간 기록
- 설계서 13장 2·6에 결과, 7.2.2·16장에 알림 영역 기준선 규칙 반영
```

---

## V3. statusline 연결 명령 (13장 3·4·8·9)

**확인할 것**
- 13.4: GUI 서브시스템 exe(`/target:winexe`)에서 리다이렉트된 표준 입출력이 바이트 그대로 동작하는가.
- 13.3: Git Bash에서 `{ "<exe>" --tee || cat; } | 원래 명령`이 동작하는가. exe가 없거나 실행할 수 없을 때 원래 명령이 입력을 그대로 받는가. Git Bash 설치를 어떻게 판단할지(16장 3번).
- 13.8: 한글·공백이 든 exe 경로에서 동작하는가(설정 경로는 C7 테스트가 한글·공백 임시 폴더로 확인한다).
- 13.9: 실행 시간. 새 경로에 복사한 직후 첫 실행(백신 검사 포함)과 반복 실행(목표 100ms 이하).

**Files:**
- Create: `spikes/TeeSpike.cs`, `spikes/sample-input.json`, `spikes/tee-tests.sh`, `spikes/claude-timing.js`

- [x] **Step 1: `spikes/TeeSpike.cs` 만들기** (설계서 4.3 순서 그대로: 끝까지 읽기 → stdout에 쓰고 닫기 → `--parse`면 해석과 원자적 저장 흉내. `--terminate`는 V3 측정 중 추가: 끝에 `TerminateProcess`로 스스로 종료)

```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace UsageBarSpikes
{
    internal static class TeeSpike
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                byte[] input;
                using (Stream stdin = Console.OpenStandardInput())
                using (var buffer = new MemoryStream())
                {
                    stdin.CopyTo(buffer);
                    input = buffer.ToArray();
                }
                using (Stream stdout = Console.OpenStandardOutput())
                {
                    stdout.Write(input, 0, input.Length);
                    stdout.Flush();
                }
                if (Array.IndexOf(args, "--parse") >= 0)
                {
                    object parsed = new JavaScriptSerializer().DeserializeObject(new UTF8Encoding(false).GetString(input));
                    string dir = Path.Combine(Path.GetTempPath(), "usagebar-spike");
                    Directory.CreateDirectory(dir);
                    string dest = Path.Combine(dir, "usage.json");
                    string tmp = dest + "." + Process.GetCurrentProcess().Id + ".tmp";
                    File.WriteAllText(tmp, parsed == null ? "{}" : "{\"ok\":true}");
                    if (File.Exists(dest)) File.Replace(tmp, dest, null);
                    else File.Move(tmp, dest);
                }
            }
            catch (Exception)
            {
                // 4.3: 어떤 오류도 밖으로 내보내지 않는다.
            }
            // V3 추가 측정: 정상 종료 절차(DLL 정리)를 건너뛰고 스스로 끝낸다.
            if (Array.IndexOf(args, "--terminate") >= 0) TerminateProcess(GetCurrentProcess(), 0);
            return 0;
        }
    }
}
```

- [x] **Step 2: `spikes/sample-input.json` 만들기** (공식 문서 스키마를 본뜬 가짜 입력. 한글·이모지 포함)

```json
{
  "hook_event_name": "Status",
  "session_id": "00000000-0000-4000-8000-000000000000",
  "transcript_path": "C:/Users/사용자/.claude/projects/작업-프로젝트/00000000.jsonl",
  "cwd": "C:/작업/프로젝트 😀",
  "model": { "id": "claude-opus-5-5", "display_name": "Opus 5.5" },
  "workspace": { "current_dir": "C:/작업/프로젝트 😀", "project_dir": "C:/작업/프로젝트 😀" },
  "version": "2.1.346",
  "output_style": { "name": "default" },
  "cost": { "total_cost_usd": 0.0123, "total_duration_ms": 45000, "total_api_duration_ms": 2300, "total_lines_added": 156, "total_lines_removed": 23 },
  "rate_limits": {
    "five_hour": { "used_percentage": 81.4, "resets_at": 1796968800 },
    "seven_day": { "used_percentage": 59, "resets_at": 1797332400 }
  }
}
```

- [x] **Step 3: `spikes/tee-tests.sh`와 `spikes/claude-timing.js` 만들기** (`--terminate` 비교와 Claude Code 방식 측정은 V3 중 추가)

```bash
#!/usr/bin/env bash
# 설계서 13장 검증 3·4·8·9. Git Bash에서 실행: bash spikes/tee-tests.sh
set -u
cd "$(dirname "$0")"
SAMPLE="$PWD/sample-input.json"
EXE="$(cygpath -m "$PWD/bin/TeeSpike.exe")"
WORK="$(mktemp -d)"
pass=0
fail=0
check() {
  if cmp -s "$SAMPLE" "$2"; then echo "PASS $1"; pass=$((pass + 1)); else echo "FAIL $1"; fail=$((fail + 1)); fi
}

# 13.4 GUI 서브시스템 exe 단독: 표준 입력 바이트가 표준 출력으로 그대로
"$EXE" --tee < "$SAMPLE" > "$WORK/alone.out"
check "gui-exe-stdio" "$WORK/alone.out"

# 13.3 설계서 5.1 연결 명령 (원래 명령 자리에 cat, node)
bash -c "{ \"$EXE\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/wrap-cat.out"
check "wrapper-cat" "$WORK/wrap-cat.out"
if command -v node > /dev/null; then
  bash -c "{ \"$EXE\" --tee || cat; } | node -e \"process.stdin.pipe(process.stdout)\"" < "$SAMPLE" > "$WORK/wrap-node.out"
  check "wrapper-node" "$WORK/wrap-node.out"
fi

# 13.3 exe가 없을 때: cat이 입력을 그대로 넘겨야 한다
bash -c "{ \"C:/usagebar-missing/UsageBar.exe\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/missing.out" 2> "$WORK/missing.err"
check "missing-exe" "$WORK/missing.out"
echo "  missing-exe stderr: $(head -c 200 "$WORK/missing.err")"

# 13.3 실행할 수 없는 파일일 때(보안 정책으로 막힌 경우를 흉내)
mkdir -p "$WORK/blocked"
echo "not a program" > "$WORK/blocked/UsageBar.exe"
BLOCKED="$(cygpath -m "$WORK/blocked/UsageBar.exe")"
bash -c "{ \"$BLOCKED\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/blocked.out" 2> /dev/null
check "blocked-exe" "$WORK/blocked.out"

# 13.8 한글·공백이 든 exe 경로
KDIR="$WORK/유즈바 테스트"
mkdir -p "$KDIR"
cp bin/TeeSpike.exe "$KDIR/UsageBar.exe"
KEXE="$(cygpath -m "$KDIR/UsageBar.exe")"
bash -c "{ \"$KEXE\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/korean.out"
check "korean-space-path" "$WORK/korean.out"

# 13.9 실행 시간(ms). 새 경로에 복사한 직후 첫 실행(백신 검사 포함)과 반복 20회
TIMEFORMAT='%3R'
ms() {
  local s
  s=$( { time "$@" < "$SAMPLE" > /dev/null 2>&1; } 2>&1 )
  awk -v s="$s" 'BEGIN { printf "%d", s * 1000 }'
}
report() {
  local label="$1"
  shift
  local values=()
  for i in $(seq 1 20); do values+=("$(ms "$@")"); done
  local sorted
  sorted="$(printf '%s\n' "${values[@]}" | sort -n)"
  echo "$label: min $(echo "$sorted" | head -1) / median $(echo "$sorted" | sed -n 10p) / max $(echo "$sorted" | tail -1) ms"
}
FRESH="$WORK/fresh"
mkdir -p "$FRESH"
cp bin/TeeSpike.exe "$FRESH/UsageBar.exe"
FEXE="$(cygpath -m "$FRESH/UsageBar.exe")"
echo "first run (exe --tee --parse): $(ms "$FEXE" --tee --parse) ms"
report "exe --tee --parse" "$FEXE" --tee --parse
report "bash + wrapper" bash -c "{ \"$FEXE\" --tee --parse || cat; } | cat"
report "bash only (baseline)" bash -c "cat"
# V3 추가 측정: 정상 종료 대신 TerminateProcess
echo "first run (exe --tee --parse --terminate, new copy): $(cp bin/TeeSpike.exe "$FRESH/UsageBar2.exe" && ms "$(cygpath -m "$FRESH/UsageBar2.exe")" --tee --parse --terminate) ms"
report "exe --tee --parse --terminate" "$FEXE" --tee --parse --terminate
report "bash + wrapper --terminate" bash -c "{ \"$FEXE\" --tee --parse --terminate || cat; } | cat"
# 원래 명령이 node일 때 추가 지연
if command -v node > /dev/null; then
  NODECMD='node -e "process.stdin.pipe(process.stdout)"'
  report "bash + node only" bash -c "$NODECMD"
  report "bash + wrapper + node" bash -c "{ \"$FEXE\" --tee --parse || cat; } | $NODECMD"
  report "bash + wrapper --terminate + node" bash -c "{ \"$FEXE\" --tee --parse --terminate || cat; } | $NODECMD"
fi

# Claude Code와 같은 방식(node에서 bash -c, 'close'까지)
if command -v node > /dev/null; then
  BASH_EXE="$(cygpath -m /)/bin/bash.exe"   # Git for Windows의 bin\bash.exe (Claude Code가 쓰는 쪽)
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse || cat; } | cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse --terminate || cat; } | cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "$NODECMD"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse || cat; } | $NODECMD"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse --terminate || cat; } | $NODECMD"
fi

echo "result: $pass passed, $fail failed"
rm -rf "$WORK"
[ "$fail" -eq 0 ]
```

`spikes/claude-timing.js`:

```javascript
// 설계서 13장 9. Claude Code처럼 node에서 Git Bash를 `bash -c "<명령>"`으로 실행하고,
// 'close'(출력 끝과 종료)까지의 시간과 출력이 입력과 같은지를 잰다.
// 사용: node spikes/claude-timing.js "<bash.exe>" <입력 JSON> <횟수> "<명령>"
const { spawn } = require('child_process');
const fs = require('fs');

const [, , bashPath, samplePath, countText, command] = process.argv;
const input = fs.readFileSync(samplePath);
const count = Number(countText);

function runOnce() {
  return new Promise((resolve) => {
    const started = process.hrtime.bigint();
    const child = spawn(bashPath, ['-c', command], { stdio: ['pipe', 'pipe', 'pipe'] });
    const chunks = [];
    child.stdout.on('data', (chunk) => chunks.push(chunk));
    child.stderr.on('data', () => {});
    child.stdin.on('error', () => {}); // 자식이 입력을 다 읽기 전에 끝나도(EPIPE) 측정을 멈추지 않는다
    child.on('close', (code) => {
      const ms = Number(process.hrtime.bigint() - started) / 1e6;
      resolve({ ms, code, output: Buffer.concat(chunks) });
    });
    child.stdin.end(input);
  });
}

(async () => {
  const times = [];
  for (let i = 0; i < count; i++) {
    const result = await runOnce();
    times.push(result.ms);
    if (result.code !== 0 || !result.output.equals(input)) {
      console.log(`MISMATCH run ${i + 1}: exit ${result.code}, ${result.output.length} bytes`);
    }
  }
  times.sort((a, b) => a - b);
  const pick = (i) => times[i].toFixed(0);
  // 중앙값은 tee-tests.sh와 같이 아래쪽 중앙(20회면 10번째, 12회면 6번째)
  console.log(`min ${pick(0)} / median ${pick((times.length - 1) >> 1)} / max ${pick(times.length - 1)} ms : ${command}`);
})();
```

- [x] **Step 4: 빌드와 실행**

Run: `(cd spikes && cmd //c .\\build.cmd) && bash spikes/tee-tests.sh`
Expected: `PASS` 6줄(node가 없으면 5줄), `result: 6 passed, 0 failed`. 시간 줄(Git Bash `time` 측정, node가 있으면 Claude Code 방식 3줄 포함)에 `MISMATCH`가 없어야 한다.
결과(2026-12-15, 사내 PC): 네 회차 모두 6개 통과. 시간은 회차와 exe 위치에 따라 크게 달랐다. 회차별 값과 해석은 설계서 13장 9의 표에 있다(스스로 종료가 늘어난 시간을 매번 약 360~390ms 줄임). 마지막 회차 출력은 `spikes/bin/tee-tests-v3.log`, 앞 회차는 `tee-tests-v3-run2.log`·`-run3.log`(모두 커밋하지 않음).

- [x] **Step 5: Git Bash 판단 자료 모으기 (16장 3번)**
1. 이 PC: `cmd //c "where git"`, `cmd //c "where bash"`, `ls "/c/Program Files/Git/bin/bash.exe"`, `echo "${CLAUDE_CODE_GIT_BASH_PATH:-unset}"`. GUI 앱은 로그인 때의 PATH를 보므로 `cmd //c "where git"` 결과를 기준으로 본다.
2. 공식 문서: Claude Code 설치 문서의 Windows 부분(https://code.claude.com/docs/en/setup)에서 Claude Code가 Git Bash를 찾는 규칙(환경변수 `CLAUDE_CODE_GIT_BASH_PATH`, PATH의 git, 기본 설치 경로 등)을 읽고 그대로 인용한다. 웹 문서 읽기 도구(WebFetch 또는 web-fetch 에이전트)를 쓴다.
3. 후보를 만든다. 원칙: Claude Code와 같은 순서로 찾아야 "Claude Code가 Git Bash로 실행하는 환경"과 판단이 일치한다. 문서에 규칙이 없으면 후보 예: ① `CLAUDE_CODE_GIT_BASH_PATH`가 있으면 그 파일이 있는지만 본다 ② PATH의 `git.exe` 위치에서 `..\bin\bash.exe`(`Git\cmd\git.exe`, `Git\mingw64\bin\git.exe` 모두) ③ `%ProgramFiles%\Git\bin\bash.exe` ④ `%LOCALAPPDATA%\Programs\Git\bin\bash.exe`.

- [x] **Step 6: 판단** — 모든 `PASS`이고 반복 실행 중앙값이 100ms 이하면 통과. `FAIL`이 있거나 100ms를 넘으면 멈추고 Nas에게 결과와 선택지를 보고한다. 16장 3번 후보를 Nas에게 제시하고 결정받는다(결정되면 5.1·16장에 반영, C8에서 구현).
  결과: 100ms를 넘어 멈추고 보고했다. Nas 결정(2026-12-15): 브리지는 일을 마친 뒤 스스로 종료(4.3), 목표는 "추가 지연 최소화", 연결 형식 유지, Git Bash 판단은 후보 다섯 가지 중 하나라도 있으면 찾음(5.1 1). C5·C8 계획을 이 결정대로 고쳤다.

- [x] **Step 7: 기록** — 설계서 13장 3·4·8·9 끝에 결과(통과 여부, 시간 수치)를 적는다.

- [x] **Step 8: 검토 (CLAUDE.md 3단계)** — 넘길 것: 스파이크·스크립트, 실행 출력 전문, Git Bash 자료. 검토 초점: 연결 명령 흉내가 Claude Code의 실제 실행(Git Bash `bash -c`)과 같은지, 시간 측정 방법이 맞는지.

- [x] **Step 9: 마무리** — 커밋 메시지 예:

```
chore: statusline 연결 명령 초기 검증(설계서 13장 3·4·8·9)

- spikes/TeeSpike.cs, tee-tests.sh, sample-input.json, claude-timing.js 추가
- 설계서 13장 3·4·8·9에 결과, 4.3에 스스로 종료와 지연 최소화 목표, 5.1에 Git Bash 판단 방법 반영
- 계획 문서: C5에 스스로 종료, C8을 Git Bash 판단 결정대로 수정
```

---

## V4. 실제 statusline 입력 (13장 7)

**확인할 것**
- 사용률이 소수로 오는가. 같은 창 안에서 `resets_at`이 일정한가(4.2 병합 규칙의 근거, 16장 4번).
- 세션 시작 직후 첫 실행에 `rate_limits`가 없는가(4.1).
- 입력에 계정을 구분할 값이 있는가. `/login`으로 계정을 바꾸면 그 값이 바뀌는가(4.2 계정 전환).
- 실제 Claude Code 안에서 GUI 서브시스템 exe가 콘솔 창 깜빡임 없이 statusline에 출력되는가(13.4 보강).

**방식:** 사용자 설정(`~/.claude/settings.json`)은 건드리지 않는다. 임시 폴더에 프로젝트 로컬 설정(`.claude/settings.local.json`)을 두면 그 폴더에서 연 Claude Code만 우리 기록 프로그램을 statusline으로 쓴다(프로젝트 설정이 사용자 설정보다 우선). 기록에는 `rate_limits` 값과 "키 경로=값의 SHA-256 앞 8자리"만 남긴다(경로·이름 등 원문 없음).

**Files:**
- Create: `spikes/CaptureSpike.cs`

- [x] **Step 1: `spikes/CaptureSpike.cs` 만들기**

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace UsageBarSpikes
{
    internal static class CaptureSpike
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string logPath = args.Length > 0 ? args[0] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "capture.log");
            string shown = "UsageBar capture: ";
            try
            {
                byte[] input;
                using (Stream stdin = Console.OpenStandardInput())
                using (var buffer = new MemoryStream())
                {
                    stdin.CopyTo(buffer);
                    input = buffer.ToArray();
                }
                var root = new JavaScriptSerializer().DeserializeObject(new UTF8Encoding(false).GetString(input)) as Dictionary<string, object>;
                var line = new StringBuilder();
                line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
                object session;
                root.TryGetValue("session_id", out session);
                line.Append(" session=").Append(Hash(session as string));
                object limits;
                if (root.TryGetValue("rate_limits", out limits) && limits != null)
                {
                    line.Append(" rate_limits=").Append(new JavaScriptSerializer().Serialize(limits));
                    shown += "rate_limits ok";
                }
                else
                {
                    line.Append(" rate_limits=(none)");
                    shown += "no rate_limits";
                }
                var paths = new List<string>();
                Flatten(root, "", paths);
                line.Append(" keys=").Append(string.Join(",", paths));
                File.AppendAllText(logPath, line + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                shown += "error " + ex.GetType().Name;
            }
            using (Stream stdout = Console.OpenStandardOutput())
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(shown);
                stdout.Write(bytes, 0, bytes.Length);
            }
            return 0;
        }

        // rate_limits를 뺀 나머지는 "키 경로=값 해시"만 남긴다. 계정을 구분할 키가 있는지, /login 뒤 바뀌는지 보기 위함.
        private static void Flatten(object node, string prefix, List<string> paths)
        {
            var dict = node as Dictionary<string, object>;
            if (dict != null)
            {
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    if (prefix.Length == 0 && pair.Key == "rate_limits") continue;
                    Flatten(pair.Value, prefix.Length == 0 ? pair.Key : prefix + "." + pair.Key, paths);
                }
                return;
            }
            var array = node as object[];
            if (array != null)
            {
                paths.Add(prefix + "[" + array.Length + "]");
                return;
            }
            paths.Add(prefix + "=" + Hash(node == null ? "null" : Convert.ToString(node, CultureInfo.InvariantCulture)));
        }

        private static string Hash(string value)
        {
            if (value == null) return "-";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(hash, 0, 4).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
```

- [x] **Step 2: 빌드** — `(cd spikes && cmd //c .\\build.cmd)` → `[spikes] ok`, `spikes/bin/CaptureSpike.exe` 생성.

- [x] **Step 3: 기록용 폴더 만들기** (Git Bash, 레포 루트)

```bash
CAP="$(cygpath -m /tmp)/usagebar-capture"
EXE="$(cygpath -m "$PWD/spikes/bin/CaptureSpike.exe")"
mkdir -p "$CAP/.claude"
cat > "$CAP/.claude/settings.local.json" <<EOF
{
  "statusLine": {
    "type": "command",
    "command": "\"$EXE\" \"$CAP/capture.log\""
  }
}
EOF
cygpath -w "$CAP"
```

마지막 줄이 출력한 Windows 경로를 Nas에게 알려 준다.

- [x] **Step 4: Nas 사용 기록** (2026-12-15 실제: 세션 1개에서 질문 한 번, 3회 실행만 기록. 3번의 두 번째 질문, 4·5번은 Nas 결정으로 생략) (Nas에게 아래 순서를 한 번에 안내하고 끝나면 알려 달라고 한다)
1. 새 터미널에서 위 폴더로 이동해 `claude` 실행(폴더 신뢰 질문이 나오면 허용).
2. 상태줄에 `UsageBar capture: …`가 보이는지, 콘솔 창이 깜빡이지 않는지 본다.
3. 짧은 질문을 보내고 답을 받는다. 1분쯤 뒤 한 번 더.
4. 다른 터미널에서 같은 폴더로 `claude`를 하나 더 열어 질문 한 번.
5. (가능하면) 한 세션에서 `/login`으로 다른 계정에 로그인해 질문 한 번. 끝나면 원래 계정으로 돌아간다.
6. 두 세션을 모두 끝낸다.

- [x] **Step 5: 분석** (결과는 설계서 13장 7) — `$CAP/capture.log`를 읽고 표로 정리한다.

| 확인 | 기록에서 볼 것 |
|---|---|
| 세션 시작 첫 실행 | 세션별 첫 줄이 `rate_limits=(none)`인가 |
| 소수 | `used_percentage`에 소수점이 있는가 |
| `resets_at` 일정 | 같은 창(같은 5시간 구간) 줄끼리 `resets_at` 값이 같은가, 다르면 차이(초) |
| 세션 간 차이 | 두 세션이 같은 시각대에 다른 값을 넘기는가(쉬던 세션의 오래된 값) |
| 계정 구분 값 | `keys=` 목록에 account·organization·user·email·uuid 같은 키가 있는가 |
| `/login` 뒤 변화 | 계정을 바꾼 뒤 해시가 바뀐 키가 있는가 |

- [x] **Step 6: 결정받기** (결정: 허용 오차 없음, 계정 자동 감지 안 함. 쓰다가 문제가 보이면 개선) — Nas에게 표와 함께 묻는다. ① 16장 4번: `resets_at`이 흔들리면 허용 오차(초), 흔들리지 않으면 "허용 오차 없음"으로 확정 ② 계정 구분 값이 있으면 계정이 바뀔 때 usage.json을 자동으로 초기화할지(4.2). 결정되면 설계서 4.2·16장에 반영(3단계 예외).

- [x] **Step 7: 정리와 기록** — `rm -rf "$CAP"`로 기록용 폴더를 지운다. 설계서 13장 7 끝에 결과를 적는다(값 원문·해시 금지, 사실만).

- [x] **Step 8: 검토 (CLAUDE.md 3단계)** — 넘길 것: `spikes/CaptureSpike.cs`, 분석 표(로그 파일은 지운 뒤이므로 표가 근거). 검토 초점: 기록에 원문이 남지 않는지, 결론이 표와 맞는지.

- [x] **Step 9: 마무리** — 커밋 메시지 예:

```
chore: 실제 statusline 입력 초기 검증(설계서 13장 7)

- spikes/CaptureSpike.cs: rate_limits와 키 경로 해시만 기록
- 설계서 13장 7에 결과, 4.2·16장에 결정 반영
```

---

## V5. 1단계 마무리

- [x] **Step 1:** 설계서 13장 1~10에 결과가 모두 적혔는지 확인한다(못 한 것은 "12.2로 넘김"과 이유).
- [x] **Step 2:** 16장 2·3·4번이 결정되어 관련 장(7.2.2, 5.1, 4.2)에 값이 적히고 16장에서 지워졌는지 확인한다.
- [x] **Step 3:** 결정에 따라 2단계 문서를 고친다. C3(16장 4번 허용 오차가 있으면 같은 창 판단과 테스트), C8(16장 3번 규칙), 그 밖에 검증 결과로 바뀐 곳.
- [x] **Step 4:** 설계와 다르게 가야 하는 결과(예: 겹침 방식 기본)가 있었다면 그 결정이 설계서 해당 장에 반영됐는지 확인한다.
  결과(2026-12-15): 겹침 방식 전환은 없음(자식 창 유지). 설계가 바뀐 것은 모두 해당 장에 반영됨: 보조 작업표시줄 Win32 경로 제외·최후 수단 숨김(7.2.1), 기준선 규칙(7.2.2), 브리지 스스로 종료와 목표를 "추가 지연 최소화"로(4.3, 14장, 15장), Git Bash 판단(5.1 1), 허용 오차 없음과 그 위험·계정 자동 감지 안 함(4.1, 4.2). 2단계 계획은 C3 시작 조건, C5(스스로 종료·종료 코드·깜빡임 확인), C8(판단 규칙)을 고쳤다. 12.2로 넘긴 것: Windows 11 24H2 이상, 실행 중 배율 변경.
- [x] **Step 5:** Nas 확인(3단계 예외) 뒤 체크하고 커밋 메시지를 준다. 예:

```
docs: 초기 검증 결과에 맞춰 설계서와 구현 계획 정리
```
