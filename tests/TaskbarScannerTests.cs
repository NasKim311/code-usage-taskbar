using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    public static class TaskbarScannerTests
    {
        private static readonly PxRect Primary = new PxRect(0, 1032, 1920, 1080);
        private static readonly PxRect Secondary = new PxRect(1920, 1392, 5360, 1440);

        private static ScannedElement El(string type, string className, int left, int right)
        {
            return new ScannedElement(type, className, new PxRect(left, 1032, right, 1080), false, IntPtr.Zero);
        }

        // 13장 6 실측 구성(Windows 11 23H2 주 작업표시줄)을 줄인 것.
        private static List<ScannedElement> Windows11Primary()
        {
            var list = new List<ScannedElement>();
            list.Add(El("Pane", "Taskbar.TaskbarFrameAutomationPeer", 0, 1920));
            list.Add(El("Button", "ToggleButton", 744, 792));
            list.Add(El("Button", "ToggleButton", 792, 840));
            list.Add(El("Button", "ToggleButton", 840, 888));
            list.Add(El("Button", "Taskbar.TaskListButtonAutomationPeer", 888, 936));
            list.Add(El("Button", "Taskbar.TaskListButtonAutomationPeer", 936, 984));
            list.Add(El("Pane", "TrayNotifyWnd", 1650, 1920));
            list.Add(El("Button", "SystemTray.NormalButton", 1680, 1710));
            list.Add(El("Button", "SystemTray.NormalButton", 1650, 1680));
            list.Add(El("Button", "SystemTray.OmniButton", 1780, 1900));
            list.Add(El("Button", "SystemTray.ShowDesktopButton", 1908, 1920));
            list.Add(El("Text", "TextBlock", 1800, 1850));
            return list;
        }

        [Test]
        public static void SystemTrayGivesTheBaseline()   // 7.2.2 1-1
        {
            TaskbarScan scan = ScanRules.Interpret(Windows11Primary(), Primary, 1640, IntPtr.Zero);
            Assert.True(scan.UiaOk, "uia ok");
            Assert.Equal(BaselineSource.SystemTray, scan.Source, "source");
            Assert.Equal(1650, scan.BaselineX.Value, "leftmost SystemTray element");
            Assert.Equal(5, scan.Obstacles.Count, "start, search, task view and two app buttons");
            Assert.Equal(984, scan.Obstacles[4].Right, "last app button");

            // 화면 밖(IsOffscreen)인 SystemTray 요소는 기준선에 쓰지 않는다(7.2.2 1-1).
            List<ScannedElement> withHidden = Windows11Primary();
            withHidden.Add(new ScannedElement("Button", "SystemTray.NormalButton", new PxRect(1500, 1032, 1530, 1080), true, IntPtr.Zero));
            Assert.Equal(1650, ScanRules.Interpret(withHidden, Primary, 1640, IntPtr.Zero).BaselineX.Value, "offscreen tray element ignored");
        }

        [Test]
        public static void PaneAndWin32AreFallbacks()   // 7.2.2 1-2, 1-3
        {
            List<ScannedElement> noSystemTray = Windows11Primary().FindAll(e => !e.ClassName.StartsWith("SystemTray.", StringComparison.Ordinal));
            TaskbarScan pane = ScanRules.Interpret(noSystemTray, Primary, 1700, IntPtr.Zero);
            Assert.Equal(BaselineSource.TrayNotifyPane, pane.Source, "UIA TrayNotifyWnd pane");
            Assert.Equal(1650, pane.BaselineX.Value, "pane left");
            Assert.Equal(5, pane.Obstacles.Count, "obstacles still from UIA");

            List<ScannedElement> noTray = noSystemTray.FindAll(e => e.ClassName != "TrayNotifyWnd");
            TaskbarScan win32 = ScanRules.Interpret(noTray, Primary, 1700, IntPtr.Zero);
            Assert.Equal(BaselineSource.TrayNotifyWindow, win32.Source, "Win32 TrayNotifyWnd");
            Assert.Equal(1700, win32.BaselineX.Value, "window left");
            Assert.Equal(5, win32.Obstacles.Count, "obstacles still from UIA (7.2.1 1)");

            TaskbarScan none = ScanRules.Interpret(noTray, Primary, null, IntPtr.Zero);
            Assert.Equal(BaselineSource.None, none.Source, "nothing found");
            Assert.False(none.BaselineX.HasValue, "no baseline → hidden (7.2.1 3)");
        }

        [Test]
        public static void SecondaryUsesTheClock()   // 7.4 3
        {
            var list = new List<ScannedElement>();
            list.Add(new ScannedElement("Button", "Taskbar.TaskListButtonAutomationPeer", new PxRect(3000, 1392, 3048, 1440), false, IntPtr.Zero));
            list.Add(new ScannedElement("Button", "", new PxRect(3001, 1392, 3049, 1440), false, IntPtr.Zero));   // 옛 MSTaskListWClass 단추(1px 차이)
            list.Add(new ScannedElement("Button", "SystemTray.OmniButton", new PxRect(5260, 1392, 5352, 1440), false, IntPtr.Zero));
            TaskbarScan scan = ScanRules.Interpret(list, Secondary, null, IntPtr.Zero);
            Assert.Equal(BaselineSource.SystemTray, scan.Source, "clock is SystemTray.OmniButton");
            Assert.Equal(5260, scan.BaselineX.Value, "clock left");
            Assert.Equal(2, scan.Obstacles.Count, "both copies of the app button");
        }

        [Test]
        public static void OnlyShownButtonsLeftOfTheBaselineAreObstacles()   // 7.2.1 1
        {
            var self = new IntPtr(1234);
            List<ScannedElement> list = Windows11Primary();
            list.Add(new ScannedElement("Button", "Taskbar.TaskListButtonAutomationPeer", new PxRect(984, 1032, 1032, 1080), true, IntPtr.Zero));   // 화면 밖
            list.Add(new ScannedElement("Button", "x", new PxRect(1100, 1032, 1100, 1080), false, IntPtr.Zero));   // 빈 사각형
            list.Add(new ScannedElement("Button", "x", new PxRect(1100, 900, 1140, 950), false, IntPtr.Zero));     // 작업표시줄 밖
            list.Add(El("ToolBar", "MSTaskListWClass", 900, 1600));
            list.Add(El("Image", "Image", 1200, 1220));
            list.Add(El("Custom", "", 1220, 1240));
            list.Add(El("MenuItem", "", 1300, 1340));                                                              // MenuItem은 장애물
            list.Add(new ScannedElement("Pane", "WindowsForms10.Window", new PxRect(1540, 1032, 1644, 1080), false, self));
            list.Add(new ScannedElement("Button", "x", new PxRect(1560, 1032, 1600, 1080), false, self));        // 자기 창
            list.Add(El("Button", "Widget", 1700, 1720));                                                          // 기준선 오른쪽
            list.Add(new ScannedElement("Button", "x", new PxRect(1400, 1000, 1440, 1040), false, IntPtr.Zero));  // 작업표시줄에 일부만 걸침(확인 13)
            TaskbarScan scan = ScanRules.Interpret(list, Primary, null, self);
            Assert.Equal(7, scan.Obstacles.Count, "5 buttons + the menu item + the partly overlapping button");
            Assert.Equal(1340, scan.Obstacles[5].Right, "menu item");
            Assert.Equal(1440, scan.Obstacles[6].Right, "partly overlapping button counts (overlap, not containment)");
        }

        [Test]
        public static void UiaFailureUsesWin32BaselineWithoutObstacles()   // 7.2.1 2
        {
            TaskbarScan scan = ScanRules.Interpret(null, Primary, 1650, IntPtr.Zero);
            Assert.False(scan.UiaOk, "uia failed");
            Assert.Equal(BaselineSource.TrayNotifyWindow, scan.Source, "win32 baseline");
            Assert.Equal(0, scan.Obstacles.Count, "overlap check skipped");
            Assert.Equal(BaselineSource.None, ScanRules.Interpret(null, Secondary, null, IntPtr.Zero).Source, "secondary has no win32 path");
        }
    }
}
