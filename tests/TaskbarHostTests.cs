using System;

namespace UsageBar.Tests
{
    public static class TaskbarHostTests
    {
        // 12단계 Step 1(전체 검토 C4): 7.2.1 기록은 작업표시줄마다 바뀔 때만 한 번. 보조 작업표시줄이 둘 이상이어도 서로 번갈아 쓰지 않는다.
        [Test]
        public static void ScanLogsOncePerTaskbar()
        {
            var book = new ScanLogBook();
            IntPtr a = new IntPtr(1), b = new IntPtr(2);
            Assert.True(book.SourceChanged(a, BaselineSource.TrayNotifyWindow), "A falls back: logged");
            Assert.False(book.SourceChanged(b, BaselineSource.SystemTray), "B normal: nothing");
            for (int i = 0; i < 3; i++)
            {
                Assert.False(book.SourceChanged(a, BaselineSource.TrayNotifyWindow), "A again: not logged again");
                Assert.False(book.SourceChanged(b, BaselineSource.SystemTray), "B again: nothing");
            }
            Assert.False(book.SourceChanged(a, BaselineSource.SystemTray), "A back to normal: nothing to log");
            Assert.True(book.SourceChanged(a, BaselineSource.TrayNotifyWindow), "A falls back again: logged once more");

            Assert.True(book.UiaStarted(a, true), "A's UIA starts failing: logged");
            Assert.True(book.UiaStarted(b, true), "B's UIA starts failing: logged separately");
            Assert.False(book.UiaStarted(a, true), "A still failing: not again");
            Assert.False(book.UiaStarted(a, false), "A recovers: nothing");
            Assert.True(book.UiaStarted(a, true), "A fails again: logged");
            Assert.True(book.SourceChanged(b, BaselineSource.TrayNotifyWindow), "B falls back too: logged");

            // 다시 만들어도 남은 작업표시줄은 기억하고, 사라진 작업표시줄은 잊는다.
            book.Keep(new[] { a });
            Assert.False(book.SourceChanged(a, BaselineSource.TrayNotifyWindow), "A kept: not logged again");
            Assert.False(book.UiaStarted(a, true), "A kept: still failing, not again");
            Assert.True(book.SourceChanged(b, BaselineSource.TrayNotifyWindow), "B forgotten: a new B starts fresh");
            Assert.True(book.UiaStarted(b, true), "B forgotten: its UIA failure is logged again");
        }

        // 12단계 Step 3(전체 검토 C9): 붙이기에 실패해 겹침 방식이 된 작업표시줄은 처음 한 번만 기록한다.
        [Test]
        public static void OverlayFallbackIsLoggedOncePerTaskbar()
        {
            var book = new ScanLogBook();
            IntPtr a = new IntPtr(1), b = new IntPtr(2);
            Assert.True(book.OverlayStarted(a, true), "A could not attach: logged");
            Assert.False(book.OverlayStarted(a, true), "A's window made again, still overlay: not again");
            Assert.True(book.OverlayStarted(b, true), "B logged separately");
            Assert.False(book.OverlayStarted(a, false), "A attached this time: nothing");
            Assert.True(book.OverlayStarted(a, true), "A falls back again: logged");
            book.Keep(new[] { a });
            Assert.False(book.OverlayStarted(a, true), "A kept: not again");
            Assert.True(book.OverlayStarted(b, true), "B forgotten: logged again");
        }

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
        public static void AttachedWindowIsPlacedAgainstTheScannedTaskbar()   // 7.2.3, 12.1, 전체 검토 C1
        {
            int x, y;
            var shownTaskbar = new PxRect(0, 1032, 1920, 1080);    // 읽을 때(보일 때)의 작업표시줄
            var hiddenTaskbar = new PxRect(0, 1078, 1920, 1126);   // 자동 숨김으로 내려간 작업표시줄
            var monitor = new PxRect(0, 0, 1920, 1080);

            // 1) 보일 때 넓음(205px)으로 놓음
            var wide = new PxRect(1520, 1036, 1725, 1076);
            WindowRules.ChildPosition(wide, shownTaskbar, shownTaskbar, 0, 0, out x, out y);
            Assert.Equal(1520, x, "shown: x");
            Assert.Equal(4, y, "shown: y");
            bool visible = true;
            PxRect shown = wide;
            int placedX = x, placedY = y;

            // 2) 작업표시줄이 숨은 동안 자물쇠가 생겨 225px로 바뀜. 읽기는 건너뛰므로 basis는 보일 때 사각형 그대로다.
            Assert.True(WindowRules.TaskbarOffScreen(hiddenTaskbar, monitor), "taskbar is hidden");
            var locked = new PxRect(1500, 1036, 1725, 1076);
            WindowRules.ChildPosition(locked, shownTaskbar, hiddenTaskbar, 0, 0, out x, out y);
            Assert.False(WindowRules.SamePlace(visible, shown, placedX, placedY, locked, x, y), "hidden: width changed, so it moves");
            // 놓인 자리는 숨은 작업표시줄 안이다(예전에는 지금 작업표시줄 기준이라 y=1036-1078=-42, 작업표시줄 밖이었다).
            Assert.True(y >= 0 && y + locked.Height <= hiddenTaskbar.Height, "hidden: inside the hidden taskbar (y=" + y + ")");
            Assert.Equal(1500, x, "hidden: x");
            shown = locked;
            placedX = x;
            placedY = y;

            // 3) 다시 나타나 같은 사각형으로 다시 읽음 → 같은 결과. 옮기지 않아도 이미 보이는 자리다.
            WindowRules.ChildPosition(locked, shownTaskbar, shownTaskbar, 0, 0, out x, out y);
            Assert.True(WindowRules.SamePlace(visible, shown, placedX, placedY, locked, x, y), "back: no move needed");
            Assert.Equal(4, y, "back: the place from step 2 is the visible place");

            // 4) 작업표시줄을 위로 옮긴 뒤 다시 읽음 → 화면 사각형은 달라도 클라이언트 자리는 같다.
            //    화면 사각형이 바뀌었으므로 다시 놓아 맨 앞으로 올린다(예전과 같은 동작, C1 검토 4).
            var topTaskbar = new PxRect(0, 0, 1920, 48);
            var lockedTop = new PxRect(1500, 4, 1725, 44);
            WindowRules.ChildPosition(lockedTop, topTaskbar, topTaskbar, 0, 0, out x, out y);
            Assert.Equal(placedX, x, "moved taskbar: same client x");
            Assert.Equal(placedY, y, "moved taskbar: same client y");
            Assert.False(WindowRules.SamePlace(visible, shown, placedX, placedY, lockedTop, x, y), "moved taskbar: set again (z order)");

            // 숨어 있던 창은 자리가 같아도 다시 놓는다(보이게).
            Assert.False(WindowRules.SamePlace(false, shown, placedX, placedY, locked, placedX, placedY), "hidden window is shown again");

            // basis가 비어 있으면(확인 도구) 지금 작업표시줄 기준. 보조 모니터(왼쪽 1920부터), 테두리가 있는 작업표시줄(창 모서리가 -1,-1)
            WindowRules.ChildPosition(new PxRect(3500, 1036, 3646, 1076), new PxRect(), new PxRect(1920, 1032, 3840, 1080), -1, -1, out x, out y);
            Assert.Equal(1579, x, "secondary monitor x");
            Assert.Equal(3, y, "secondary monitor y");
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
