namespace UsageBar.Tests
{
    public static class TaskbarHostTests
    {
        [Test]
        public static void AppWindowsAreUnownedOrAppWindowStyled()   // 7.2.3 이벤트 거르기
        {
            Assert.True(WindowRules.IsAppWindow(0, false), "plain unowned window");
            Assert.False(WindowRules.IsAppWindow(0, true), "owned window (dialogs, menus)");
            Assert.False(WindowRules.IsAppWindow(WindowRules.ToolWindowStyle, false), "tool window");
            Assert.True(WindowRules.IsAppWindow(WindowRules.AppWindowStyle | WindowRules.ToolWindowStyle, true), "WS_EX_APPWINDOW wins");
        }

        [Test]
        public static void OverlayHidesForFullScreenAndAutoHide()   // 7.1 2
        {
            var monitor = new PxRect(0, 0, 1920, 1080);
            Assert.True(WindowRules.CoversMonitor(new PxRect(0, 0, 1920, 1080), monitor), "exactly the monitor");
            Assert.True(WindowRules.CoversMonitor(new PxRect(-8, -8, 1928, 1088), monitor), "bigger than the monitor");
            Assert.False(WindowRules.CoversMonitor(new PxRect(-8, -8, 1928, 1040), monitor), "maximized window leaves the taskbar");
            Assert.False(WindowRules.CoversMonitor(new PxRect(0, 0, 1920, 1080), new PxRect()), "unknown monitor");
            Assert.False(WindowRules.IsFullScreen(new PxRect(-8, -8, 1928, 1088), monitor, true), "maximized window with a title bar while the taskbar auto-hides");
            Assert.True(WindowRules.IsFullScreen(new PxRect(0, 0, 1920, 1080), monitor, false), "borderless full screen");
            Assert.False(WindowRules.IsFullScreen(new PxRect(-8, -8, 1928, 1040), monitor, false), "window that leaves the taskbar");
            Assert.False(WindowRules.TaskbarOffScreen(new PxRect(0, 1032, 1920, 1080), monitor), "taskbar shown");
            Assert.True(WindowRules.TaskbarOffScreen(new PxRect(0, 1078, 1920, 1126), monitor), "auto-hidden below the screen");
            Assert.True(WindowRules.TaskbarOffScreen(new PxRect(0, 1060, 1920, 1108), monitor), "sliding in");
        }

        [Test]
        public static void AutoHideAloneKeepsThePanel()   // 6.7(D6 검토 결정): 자동 숨김만으로 숨은 겹침 창은 패널을 닫지 않는다
        {
            Assert.True(WindowRules.HiddenByAutoHide(false, BarForm.Wide, true), "overlay, taskbar slid down");
            Assert.False(WindowRules.HiddenByAutoHide(true, BarForm.Wide, true), "attached window moves with the taskbar (never hidden for it)");
            Assert.False(WindowRules.HiddenByAutoHide(false, BarForm.Hidden, true), "no room: hidden for real");
            Assert.False(WindowRules.HiddenByAutoHide(false, BarForm.Wide, false), "taskbar shown: full screen or other reason");
        }

        [Test]
        public static void ShellWindowsAreNotFullScreenApps()
        {
            Assert.True(WindowRules.IsShellClass("Progman"), "desktop");
            Assert.True(WindowRules.IsShellClass("WorkerW"), "desktop worker");
            Assert.True(WindowRules.IsShellClass("Shell_SecondaryTrayWnd"), "secondary taskbar");
            Assert.False(WindowRules.IsShellClass("Chrome_WidgetWin_1"), "browser");
        }
    }
}
