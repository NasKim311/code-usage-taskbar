using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Automation;

namespace UsageBar
{
    // 기준선을 어디서 얻었나(7.2.2 1). SystemTray가 아니면 대체 경로다(7.2.1: 바뀔 때만 error.log에 한 번 기록).
    public enum BaselineSource { None, SystemTray, TrayNotifyPane, TrayNotifyWindow }

    // UIA 요소 하나에서 판정에 쓰는 값만 옮긴 것.
    public sealed class ScannedElement
    {
        public string ControlType;   // ControlType.ProgrammaticName에서 앞의 "ControlType."을 뺀 이름(예: "Button")
        public string ClassName;
        public PxRect Rect;          // 화면 좌표. 사각형이 없으면 비어 있다
        public bool Offscreen;
        public IntPtr Hwnd;          // 자기 창(UsageBar 미니 창)을 빼는 데 쓴다

        public ScannedElement(string controlType, string className, PxRect rect, bool offscreen, IntPtr hwnd)
        {
            ControlType = controlType;
            ClassName = className;
            Rect = rect;
            Offscreen = offscreen;
            Hwnd = hwnd;
        }
    }

    public sealed class TaskbarScan
    {
        public bool UiaOk;
        public Exception UiaError;   // UIA 실패 원인. 종류만 기록한다(2장 3)
        public int? BaselineX;
        public BaselineSource Source;
        public List<PxRect> Obstacles = new List<PxRect>();
        public int ElementCount;
        public long ElapsedMs;
    }

    // 7.2.1·7.2.2 1 판정(순수 로직). 클래스 이름은 기준선을 찾는 데만 쓰고 장애물 판정에는 쓰지 않는다.
    public static class ScanRules
    {
        public const string SystemTrayPrefix = "SystemTray.";
        public const string TrayNotifyClass = "TrayNotifyWnd";

        // elements가 null이면 UIA 읽기 실패: Win32 기준선(trayWindowLeft, 주 작업표시줄만)만 쓰고 장애물은 비운다(7.2.1 2).
        public static TaskbarScan Interpret(IList<ScannedElement> elements, PxRect taskbar, int? trayWindowLeft, IntPtr self)
        {
            var scan = new TaskbarScan();
            scan.UiaOk = elements != null;
            int? systemTray = null;
            int? trayPane = null;
            if (elements != null)
            {
                scan.ElementCount = elements.Count;
                foreach (ScannedElement e in elements)
                {
                    if (!IsShown(e, taskbar)) continue;
                    if (e.ClassName != null && e.ClassName.StartsWith(SystemTrayPrefix, StringComparison.Ordinal))
                        systemTray = Math.Min(systemTray ?? int.MaxValue, e.Rect.Left);
                    else if (e.ControlType == "Pane" && e.ClassName == TrayNotifyClass)
                        trayPane = Math.Min(trayPane ?? int.MaxValue, e.Rect.Left);
                }
            }
            if (systemTray.HasValue)
            {
                scan.BaselineX = systemTray;
                scan.Source = BaselineSource.SystemTray;
            }
            else if (trayPane.HasValue)
            {
                scan.BaselineX = trayPane;
                scan.Source = BaselineSource.TrayNotifyPane;
            }
            else if (trayWindowLeft.HasValue)
            {
                scan.BaselineX = trayWindowLeft;
                scan.Source = BaselineSource.TrayNotifyWindow;
            }
            if (elements == null || !scan.BaselineX.HasValue) return scan;
            foreach (ScannedElement e in elements)
            {
                if (!IsShown(e, taskbar)) continue;
                if (e.ControlType != "Button" && e.ControlType != "MenuItem") continue;   // Pane·ToolBar·Text·Image·Custom은 뺀다
                if (self != IntPtr.Zero && e.Hwnd == self) continue;                     // 자기 창
                if (e.Rect.Left >= scan.BaselineX.Value) continue;                       // 기준선 오른쪽(알림 영역)
                scan.Obstacles.Add(e.Rect);
            }
            return scan;
        }

        // 화면에 보이는 요소: 사각형이 비어 있지 않고, IsOffscreen이 거짓이며, 작업표시줄 사각형과 겹친다(7.2.1 1).
        // 일부만 걸친 앱 버튼도 장애물로 잡으려고 "완전히 안"이 아니라 "겹침"으로 본다.
        public static bool IsShown(ScannedElement e, PxRect taskbar)
        {
            return !e.Rect.IsEmpty && !e.Offscreen && e.Rect.Intersects(taskbar);
        }
    }

    // 작업표시줄 하나를 읽는다. UIA 호출은 탐색기를 기다릴 수 있으므로 백그라운드 스레드에서 부르고,
    // 1초 제한과 "이전 호출이 끝나지 않았으면 새로 만들지 않음"은 부르는 쪽(TaskbarHost, T5)이 지킨다(7.2.1, 7.1 4).
    public static class TaskbarScanner
    {
        // UIA 호출은 한 번에 하나씩 한다. 첫 호출을 두 스레드가 동시에 하면 한쪽이 COMException(0x80004005)으로 실패했다(T0 실측).
        private static readonly object UiaGate = new object();

        public static TaskbarScan Scan(IntPtr taskbar, bool primary, IntPtr self)
        {
            var watch = Stopwatch.StartNew();
            PxRect bounds = Native.WindowRect(taskbar);
            int? trayLeft = primary ? Native.TrayNotifyLeft(taskbar) : null;   // 보조 작업표시줄은 Win32 경로를 쓰지 않는다(7.2.1 2)
            List<ScannedElement> elements = null;
            Exception error = null;
            try
            {
                lock (UiaGate)
                {
                    elements = ReadUia(taskbar);
                }
            }
            catch (Exception ex)
            {
                error = ex;
            }
            TaskbarScan scan = ScanRules.Interpret(elements, bounds, trayLeft, self);
            scan.UiaError = error;
            scan.ElapsedMs = watch.ElapsedMilliseconds;
            return scan;
        }

        // 필요한 속성만 한 번에 받아 온다(CacheRequest + FindAll). 요소마다 탐색기에 다시 묻지 않는다.
        private static List<ScannedElement> ReadUia(IntPtr taskbar)
        {
            AutomationElement root = AutomationElement.FromHandle(taskbar);
            var request = new CacheRequest();
            request.Add(AutomationElement.ControlTypeProperty);
            request.Add(AutomationElement.ClassNameProperty);
            request.Add(AutomationElement.BoundingRectangleProperty);
            request.Add(AutomationElement.IsOffscreenProperty);
            request.Add(AutomationElement.NativeWindowHandleProperty);
            request.AutomationElementMode = AutomationElementMode.None;   // 캐시 값만 쓴다
            var list = new List<ScannedElement>();
            using (request.Activate())
            {
                AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                foreach (AutomationElement element in all) list.Add(ToScanned(element));
            }
            return list;
        }

        private static ScannedElement ToScanned(AutomationElement element)
        {
            AutomationElement.AutomationElementInformation info = element.Cached;
            ControlType type = info.ControlType;
            string name = type == null ? "" : type.ProgrammaticName;
            if (name.StartsWith("ControlType.", StringComparison.Ordinal)) name = name.Substring("ControlType.".Length);
            return new ScannedElement(name, info.ClassName, ToPx(info.BoundingRectangle), info.IsOffscreen, new IntPtr(info.NativeWindowHandle));
        }

        private static PxRect ToPx(System.Windows.Rect r)
        {
            if (r.IsEmpty || !Finite(r.Left) || !Finite(r.Top) || !Finite(r.Right) || !Finite(r.Bottom)) return new PxRect();
            return new PxRect((int)Math.Floor(r.Left), (int)Math.Floor(r.Top), (int)Math.Ceiling(r.Right), (int)Math.Ceiling(r.Bottom));
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) < 1e7;
        }
    }
}
