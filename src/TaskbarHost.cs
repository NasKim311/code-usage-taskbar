using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UsageBar
{
    // 7.2.3 최상위 창 이벤트 거르기, 7.1 2 겹침 방식 숨김 판단, 붙인 창의 자리 계산과 같은 자리 판정(순수 로직).
    public static class WindowRules
    {
        public const uint AppWindowStyle = 0x00040000;   // WS_EX_APPWINDOW
        public const uint ToolWindowStyle = 0x00000080;  // WS_EX_TOOLWINDOW

        // 작업표시줄 단추가 생길 수 있는 창: WS_EX_APPWINDOW이거나, 주인이 없고 WS_EX_TOOLWINDOW가 아니다.
        public static bool IsAppWindow(uint exStyle, bool hasOwner)
        {
            if ((exStyle & AppWindowStyle) != 0) return true;
            return !hasOwner && (exStyle & ToolWindowStyle) == 0;
        }

        // 그 모니터를 전부 덮는 창(전체 화면 앱)
        public static bool CoversMonitor(PxRect window, PxRect monitor)
        {
            return !monitor.IsEmpty && window.Left <= monitor.Left && window.Top <= monitor.Top && window.Right >= monitor.Right && window.Bottom >= monitor.Bottom;
        }

        // 겹침 방식에서 숨길 전체 화면 창인가(7.1 2). 작업표시줄 자동 숨김이면 작업 영역이 모니터 전체라
        // 최대화한 창도 모니터를 다 덮으므로, 제목 표시줄이 있는 최대화 창은 전체 화면으로 보지 않는다(T5 검토).
        public static bool IsFullScreen(PxRect window, PxRect monitor, bool captionedMaximized)
        {
            return !captionedMaximized && CoversMonitor(window, monitor);
        }

        // 작업표시줄이 모니터 안에 다 보이지 않으면(자동 숨김으로 화면 밖에 있거나 나오는 중) 숨은 것으로 본다.
        public static bool TaskbarOffScreen(PxRect taskbar, PxRect monitor)
        {
            if (taskbar.IsEmpty || monitor.IsEmpty) return false;
            return taskbar.Left < monitor.Left || taskbar.Top < monitor.Top || taskbar.Right > monitor.Right || taskbar.Bottom > monitor.Bottom;
        }

        // 6.7(D6 검토 결정): 겹침 창이 자동 숨김(작업표시줄이 화면 밖)만으로 숨은 경우. 이때는 패널을 닫지 않고 직전 자리에 둔다.
        // 붙이기 창은 작업표시줄과 함께 내려가 숨지 않고, 자리가 없어 숨은 것(Hidden)은 진짜로 숨은 것이다.
        public static bool HiddenByAutoHide(bool attached, BarForm form, bool taskbarOffScreen)
        {
            return !attached && form != BarForm.Hidden && taskbarOffScreen;
        }

        // 붙인 창의 자리(작업표시줄 클라이언트 좌표). rect는 배치에 쓴 작업표시줄 사각형(basis) 기준의 화면 좌표다(BarPlacement 결과).
        // 지금 작업표시줄 위치가 아니라 basis에 대한 상대 자리로 놓는다. 그래야 작업표시줄이 자동 숨김으로 내려가 있는 동안
        // 폭이 바뀌어도(자물쇠 생김·없어짐 등) 작업표시줄과 함께 내려간 자리에 놓이고, 다시 올라오면 제자리에 보인다(7.2.3, 전체 검토 C1).
        // now: 지금 작업표시줄 창 사각형(basis가 비어 있으면 대신 쓴다). clientOriginX·Y: 지금 작업표시줄 창 왼쪽 위 모서리의 클라이언트 좌표(테두리가 없으면 0, 0).
        public static void ChildPosition(PxRect rect, PxRect basis, PxRect now, int clientOriginX, int clientOriginY, out int x, out int y)
        {
            PxRect from = basis.IsEmpty ? now : basis;
            x = rect.Left - from.Left + clientOriginX;
            y = rect.Top - from.Top + clientOriginY;
        }

        // 미니 창을 옮기지 않아도 되는가. 보이고 있고, 실제로 넘길 자리(x, y)와 화면 사각형이 모두 지난번과 같을 때만 건너뛴다.
        // 넘길 자리만 비교하면 숨은 동안 놓은 자리도 다시 나타난 뒤 그대로 맞다(전체 검토 C1). 화면 사각형도 같아야 하므로
        // 작업표시줄 자체가 옮겨지면 예전처럼 SetWindowPos(HWND_TOP)를 다시 불러 맨 앞으로 올린다(C1 검토 4).
        public static bool SamePlace(bool visible, PxRect shown, int placedX, int placedY, PxRect rect, int x, int y)
        {
            return visible && x == placedX && y == placedY && rect.Equals(shown);
        }

        // 바탕 화면과 작업표시줄은 전체 화면 앱이 아니다.
        public static bool IsShellClass(string className)
        {
            return className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd";
        }
    }

    // 미니 창에 그릴 값과 툴팁 카드 내용(6.4). 모든 작업표시줄의 창이 같은 값을 그린다(7.4 2).
    internal sealed class BarState
    {
        public readonly BarModel Model;
        public readonly BarTheme Theme;
        public readonly TooltipContent Tooltip;
        public readonly int OffsetX;   // config offsetX(9장)

        public BarState(BarModel model, BarTheme theme, TooltipContent tooltip, int offsetX)
        {
            Model = model;
            Theme = theme;
            Tooltip = tooltip;
            OffsetX = offsetX;
        }
    }

    // 7.2.1 기록 상태(대체 경로 기준선 출처, UIA 실패 시작)와 7.1 2 겹침 방식 전환 기록 상태를 작업표시줄마다 둔다(12단계 Step 1·3, 전체 검토 C4·C9).
    // 키는 작업표시줄 창 핸들. 미니 창을 다시 만들어도 같은 핸들이면 다시 쓰지 않는다. 탐색기 재시작·모니터 재연결로 핸들이 바뀌면
    // 새 작업표시줄로 보고 한 번 더 쓴다(12단계 Step 1 검토). 사라진 작업표시줄은 Keep으로 잊는다.
    internal sealed class ScanLogBook
    {
        private readonly Dictionary<IntPtr, BaselineSource> sources = new Dictionary<IntPtr, BaselineSource>();
        private readonly HashSet<IntPtr> uiaFailing = new HashSet<IntPtr>();
        private readonly HashSet<IntPtr> overlay = new HashSet<IntPtr>();

        // 기준선 출처가 바뀌었고 대체 경로(SystemTray 외)면 true(기록할 때). 처음 보는 작업표시줄은 SystemTray에서 시작한다.
        public bool SourceChanged(IntPtr taskbar, BaselineSource source)
        {
            BaselineSource logged;
            if (!sources.TryGetValue(taskbar, out logged)) logged = BaselineSource.SystemTray;
            if (source == logged) return false;
            sources[taskbar] = source;
            return source != BaselineSource.SystemTray;
        }

        // UIA가 실패하기 시작했으면 true(기록할 때).
        public bool UiaStarted(IntPtr taskbar, bool failing)
        {
            if (!failing)
            {
                uiaFailing.Remove(taskbar);
                return false;
            }
            return uiaFailing.Add(taskbar);
        }

        // 7.1 2: 붙이기에 실패해 겹침 방식이 되기 시작했으면 true(기록할 때). 붙으면 잊는다.
        public bool OverlayStarted(IntPtr taskbar, bool isOverlay)
        {
            if (!isOverlay)
            {
                overlay.Remove(taskbar);
                return false;
            }
            return overlay.Add(taskbar);
        }

        public void Keep(IEnumerable<IntPtr> taskbars)
        {
            var keep = new HashSet<IntPtr>(taskbars);
            foreach (IntPtr taskbar in new List<IntPtr>(sources.Keys))
            {
                if (!keep.Contains(taskbar)) sources.Remove(taskbar);
            }
            uiaFailing.IntersectWith(keep);
            overlay.IntersectWith(keep);
        }
    }

    // 작업표시줄 목록(주 + 보조), 작업표시줄마다 미니 창 하나, 다시 계산하는 시점(7.2.3, 7.3, 7.4)을 맡는다.
    // UI 스레드에서만 쓴다. UIA 읽기는 백그라운드 스레드에서 하고 결과만 여기서 반영한다(7.1 4).
    // await 뒤가 UI 스레드로 돌아와야 하므로 Start 전에 UI 동기화 문맥(WindowsFormsSynchronizationContext)이 있어야 한다.
    internal sealed class TaskbarHost : IDisposable
    {
        public const int ScanTimeoutMs = 1000;    // 7.2.1: 작업표시줄당 1초
        public const int CheckIntervalMs = 2000;  // 7.2.3: 2초 점검
        public const int HoverMs = 180;           // 6.8: 미니 창 호버 전환
        public const int FrameMs = 15;            // 6.8: 움직이는 동안만 도는 그리기 타이머(약 60fps)
        public const int EventDelayMs = 300;      // 7.2.3: 최상위 창 이벤트를 300ms 모아서 한 번
        public const int RecreateDelayMs = 1000;  // 7.3: TaskbarCreated 1초 뒤

        private sealed class Slot
        {
            public IntPtr Taskbar;
            public bool Primary;
            public BarWindow Window;
            public uint Dpi = 96;
            public PxRect Rect;
            public TaskbarScan Scan;
            public bool Scanning;
            public string ScannedSignature;
            public BarForm? Previous;
            public bool? PreviousLock;   // 직전 배치의 자물쇠(7.2.2: 자물쇠가 바뀐 계산은 여유를 보지 않는다)
            public bool PaintFailing;   // 그리기·갱신 실패 기록을 실패가 시작될 때 한 번만 쓰려고 미니 창마다 둔다(7.2.2, D8 검토)
            public PopupAnchor KeptAnchor;   // 자동 숨김만으로 숨은 동안 쓰는 직전 자리(패널이 그대로 남는다, 6.7 D6 검토 결정)
            public readonly Transition Hover = new Transition(Curve.Ease, HoverMs);   // 6.8 호버 배경 전환(0 보통 ~ 1 호버)
            public bool HoverAnimating;
        }

        public event Action<BarWindow> RightClick;
        public event Action<BarWindow> Pressed;   // 미니 창의 왼쪽·오른쪽 단추를 누름(툴팁을 닫고, 메뉴도 닫는다, D5)
        public event Action<BarWindow> LeftClick;   // 6.1·6.7: 패널 열기·닫기(GuiApp이 받는다)
        public event Action<BarWindow> WindowChanged;   // 미니 창을 다시 놓았거나 숨겼거나 없앴다(6.7: 패널이 따라가거나 닫힌다)
        public event Action<string> Traced;   // 확인용 기록(HostCheck). 창 제목·경로는 넣지 않는다

        private readonly bool forceOverlay;
        private readonly Dictionary<IntPtr, Slot> slots = new Dictionary<IntPtr, Slot>();
        private readonly TooltipCard tooltip;   // 6.4: 작업표시줄이 여럿이어도 마우스는 하나라 툴팁도 하나다
        private readonly Timer checkTimer = new Timer();
        private readonly Timer eventTimer = new Timer();
        private readonly Timer hoverTimer = new Timer();   // 6.8: 호버 전환 중에만 돈다
        private readonly Native.WinEventProc winEventProc;   // 대리자를 필드에 둬 GC가 거두지 않게 한다
        private readonly uint taskbarCreated;
        private IntPtr objectHook;
        private IntPtr foregroundHook;
        private BarState state;
        private BarWindow activeBar;   // 패널을 연 미니 창(6.1: 패널이 열려 있는 동안 호버 색)
        private string appWindows;
        // 7.2.1 기록은 작업표시줄(핸들)마다 바뀔 때만 한 번(미니 창을 다시 만들어도 같은 핸들이면 다시 쓰지 않게, C4)
        private readonly ScanLogBook scanLog = new ScanLogBook();
        // 미니 창을 만들지 못한 작업표시줄. 2초 점검이 목록이 바뀐 것으로 보고 Rebuild를 되풀이하지 않게 기억한다(T5 검토).
        private readonly HashSet<IntPtr> failedTaskbars = new HashSet<IntPtr>();
        private int displayGeneration;
        private bool disposed;

        public TaskbarHost(OwnerWindow owner, bool forceOverlay)
        {
            this.forceOverlay = forceOverlay;
            tooltip = new TooltipCard(owner, LocateTooltip);
            taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
            owner.AddHandler(OnOwnerMessage);
            checkTimer.Interval = CheckIntervalMs;
            checkTimer.Tick += delegate { Check(); };
            eventTimer.Interval = EventDelayMs;
            eventTimer.Tick += delegate
            {
                eventTimer.Stop();
                // 모은 이벤트 뒤 모니터별 앱 창 목록이 실제로 바뀌었을 때만 다시 읽는다(7.2.3).
                string apps = Native.ScanTopLevel().AppWindows;
                if (apps == appWindows) return;
                appWindows = apps;
                ScanAll("event");
            };
            hoverTimer.Interval = FrameMs;
            hoverTimer.Tick += delegate { HoverFrame(); };
            winEventProc = OnWinEvent;
        }

        // 6.8: 호버 전환 중인 창만 다시 그린다. 모두 끝나면 타이머를 멈춘다(평소에는 아무것도 돌지 않는다).
        private void HoverFrame()
        {
            if (disposed) return;
            bool any = false;
            foreach (Slot slot in new List<Slot>(slots.Values))
            {
                if (!slot.HoverAnimating) continue;
                Place(slot);
                any |= slot.HoverAnimating;
            }
            if (!any) hoverTimer.Stop();
        }

        public void Start()
        {
            if (System.Threading.SynchronizationContext.Current == null) throw new InvalidOperationException("TaskbarHost needs a UI synchronization context");
            Rebuild("start");
            // 프로세스 밖 훅(DLL 주입 없음). 우리 프로세스의 창 이벤트는 받지 않는다(7.2.3).
            uint flags = Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS;
            objectHook = Native.SetWinEventHook(Native.EVENT_OBJECT_CREATE, Native.EVENT_OBJECT_HIDE, IntPtr.Zero, winEventProc, 0, 0, flags);
            foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, winEventProc, 0, 0, flags);
            // 감시를 걸지 못하면 앱 창 변화(7.2.3)와 겹침 창의 활성 창 변화 대응(7.1 2)은 2초 점검으로만 따라간다.
            // Start는 한 번뿐이라 한 번 남는다(C9).
            if (objectHook == IntPtr.Zero) ErrorLog.Note("Taskbar", "SetWinEventHook failed (object events)");
            if (foregroundHook == IntPtr.Zero) ErrorLog.Note("Taskbar", "SetWinEventHook failed (foreground)");
            checkTimer.Start();
        }

        // 그릴 값이 바뀌면(데이터·테마·설정·1분 타이머) 모든 작업표시줄에 다시 놓는다. 같은 그림이면 BarWindow가 건너뛴다.
        public void SetState(BarState newState)
        {
            state = newState;
            foreach (Slot slot in new List<Slot>(slots.Values)) Place(slot);   // 다시 들어온 메시지가 목록을 바꿔도 안전하게 복사본으로 돈다(전체 검토 C10)
        }

        // 메뉴·대화상자·패널이 떠 있는 동안 툴팁을 띄우지 않는다(6.4, D4 결정). 켜면 떠 있는 툴팁도 닫는다.
        public bool TooltipBlocked
        {
            get { return tooltip.Blocked; }
            set { tooltip.Blocked = value; }
        }

        // 6.1: 패널을 연 미니 창은 패널이 열려 있는 동안 호버 색으로 그린다(그림 key의 호버에 넣는다). null이면 없음.
        public BarWindow ActiveBar
        {
            get { return activeBar; }
            set
            {
                if (activeBar == value) return;
                BarWindow old = activeBar;
                activeBar = value;
                foreach (Slot slot in new List<Slot>(slots.Values))
                {
                    if (slot.Window == old || slot.Window == value) Place(slot);
                }
            }
        }

        // 위쪽 창(툴팁·패널)을 띄울 자리. 그 미니 창이 지금 보이지 않으면 null이다.
        public PopupAnchor AnchorFor(BarWindow window)
        {
            Slot slot;
            if (disposed || window == null || !slots.TryGetValue(window.Taskbar, out slot) || slot.Window != window) return null;
            if (!window.Visible) return slot.KeptAnchor;   // 자동 숨김만으로 숨었으면 직전 자리, 아니면 null(패널이 닫힌다)
            var anchor = new PopupAnchor();
            anchor.Scale = slot.Dpi / 96.0;
            anchor.Anchor = window.Bounds;
            anchor.Taskbar = slot.Rect;
            anchor.Monitor = Native.MonitorRect(slot.Taskbar);
            anchor.Work = Native.WorkArea(slot.Taskbar);
            return anchor;
        }

        // 테마가 바뀌면 작업표시줄 모양도 바뀔 수 있어 다시 읽는다(7.2.3).
        public void RescanAll()
        {
            ScanAll("rescan");
        }

        private bool OnOwnerMessage(ref Message m)
        {
            if (unchecked((uint)m.Msg) == taskbarCreated) RecreateLater();
            else if (m.Msg == Native.WM_DISPLAYCHANGE) AfterDisplayChange();
            return false;   // 다른 처리기(GuiApp)도 볼 수 있게 넘긴다
        }

        // 7.3: 탐색기가 다시 시작되면 1초 뒤 다시 붙인다.
        private async void RecreateLater()
        {
            await Task.Delay(RecreateDelayMs);
            if (!disposed) Rebuild("taskbar created");
        }

        // 7.4 4: 모니터 구성이 바뀌면 바로, 그리고 1초·3초 뒤에 한 번씩 더 목록을 만든다(탐색기가 보조 작업표시줄을 늦게 만들 수 있다).
        private async void AfterDisplayChange()
        {
            int generation = ++displayGeneration;
            Rebuild("display change");
            await Task.Delay(1000);
            if (disposed || generation != displayGeneration) return;
            Rebuild("display change +1s");
            await Task.Delay(2000);
            if (disposed || generation != displayGeneration) return;
            Rebuild("display change +3s");
        }

        // 작업표시줄 목록을 다시 만든다. 새 작업표시줄에는 창을 만들고, 사라진 작업표시줄의 창은 없앤 뒤, 모두 다시 읽는다.
        private void Rebuild(string reason)
        {
            if (disposed) return;
            Native.TopLevel top = Native.ScanTopLevel();
            appWindows = top.AppWindows;
            var found = new HashSet<IntPtr>(top.Taskbars);
            failedTaskbars.IntersectWith(found);   // 사라진 작업표시줄은 잊는다
            scanLog.Keep(found);
            foreach (IntPtr taskbar in new List<IntPtr>(slots.Keys))
            {
                Slot old = slots[taskbar];
                if (found.Contains(taskbar) && Native.IsWindow(taskbar) && old.Window.Handle != IntPtr.Zero) continue;
                tooltip.Forget(old.Window);
                if (activeBar == old.Window) activeBar = null;
                old.Window.Dispose();
                slots.Remove(taskbar);
                Changed(old.Window);   // 패널이 이 창에 열려 있으면 닫힌다(6.7)
            }
            foreach (IntPtr taskbar in top.Taskbars)
            {
                if (slots.ContainsKey(taskbar)) continue;
                var slot = new Slot();
                slot.Taskbar = taskbar;
                slot.Primary = Native.ClassName(taskbar) == "Shell_TrayWnd";
                try
                {
                    slot.Window = new BarWindow(taskbar, forceOverlay);
                }
                catch (Exception ex)
                {
                    // 만들지 못한 작업표시줄은 기억해 두고 다음 Rebuild(탐색기 재시작, 모니터 구성 변경, 목록 변경) 때 다시 만든다.
                    // 기록은 작업표시줄마다 한 번만 쓴다(T5 검토).
                    if (failedTaskbars.Add(taskbar)) ErrorLog.Write("Taskbar.Create", ex);
                    continue;
                }
                failedTaskbars.Remove(taskbar);
                // 7.1 2: 붙이기 실패로 겹침 방식이 됐으면 작업표시줄마다 한 번 남긴다(--force-overlay는 일부러라 남기지 않음, C9).
                if (scanLog.OverlayStarted(taskbar, !forceOverlay && !slot.Window.Attached))
                    ErrorLog.Note("Taskbar", (slot.Primary ? "primary" : "secondary") + " taskbar: could not attach, using overlay");
                slot.Window.RightClick += OnRightClick;
                slot.Window.LeftClick += OnLeftClick;
                slot.Window.HoverChanged += OnHoverChanged;
                slot.Window.Pressed += OnPressed;
                slots.Add(taskbar, slot);
                RescanNewLater(slot);
            }
            Log("rebuild (" + reason + "): " + slots.Count + " taskbar(s)");
            ScanAll(reason);
        }

        // 새로 만든 작업표시줄(시작, 탐색기 재시작, 늦게 생긴 보조 작업표시줄)은 아직 다 그려지기 전일 수 있다.
        // 덜 채워진 결과로 자리를 잡은 채 남지 않게 1초·3초 뒤에 한 번씩 더 읽는다(7.3, 7.4 4와 같은 값, T3 검토).
        private async void RescanNewLater(Slot slot)
        {
            await Task.Delay(1000);
            if (!IsCurrent(slot)) return;
            Scan(slot, "new +1s");
            await Task.Delay(2000);
            if (!IsCurrent(slot)) return;
            Scan(slot, "new +3s");
        }

        private bool IsCurrent(Slot slot)
        {
            Slot current;
            return !disposed && slots.TryGetValue(slot.Taskbar, out current) && current == slot;
        }

        private void OnRightClick(BarWindow window)
        {
            Action<BarWindow> handler = RightClick;
            if (handler != null) handler(window);
        }

        private void OnLeftClick(BarWindow window)
        {
            Action<BarWindow> handler = LeftClick;
            if (handler != null) handler(window);
        }

        // 6.3 호버: 마우스가 올라오거나 벗어난 그 작업표시줄의 창만 다시 그린다(그림 key에 호버가 들어 있다).
        // 6.4 툴팁: 올라오면 지연 뒤에 띄우고, 벗어나면 닫는다.
        // 창 메시지 처리 안에서 불린다. 그리기 예외는 Place·TooltipCard가 삼키고, 나머지는 Check·SetState와 같이 Application.ThreadException이 기록한다.
        private void OnHoverChanged(BarWindow window)
        {
            Slot slot;
            if (disposed || !slots.TryGetValue(window.Taskbar, out slot) || slot.Window != window) return;
            // 벗어날 때는 툴팁을 먼저 닫아, Place 끝의 Refresh가 닫을 툴팁을 다시 맞추지 않게 한다.
            if (!window.Hover) tooltip.Leave(window);
            Place(slot);
            if (window.Hover) tooltip.Enter(window);
        }

        // 6.4: 미니 창을 누르면 툴팁을 닫는다.
        private void OnPressed(BarWindow window)
        {
            if (disposed) return;
            tooltip.Press(window);
            Action<BarWindow> handler = Pressed;
            if (handler != null) handler(window);
        }

        // 6.4 툴팁 자리와 내용. 그 미니 창이 보이지 않거나 그릴 값이 없으면 null(띄우지 않음).
        private TipTarget LocateTooltip(BarWindow window)
        {
            PopupAnchor anchor = state == null ? null : AnchorFor(window);
            if (anchor == null) return null;
            var target = new TipTarget();
            target.Content = state.Tooltip;
            target.Theme = state.Theme;
            target.Scale = anchor.Scale;
            target.Anchor = anchor.Anchor;
            target.Taskbar = anchor.Taskbar;
            target.Monitor = anchor.Monitor;
            target.Work = anchor.Work;
            return target;
        }

        private void Changed(BarWindow window)
        {
            Action<BarWindow> handler = WindowChanged;
            if (handler != null) handler(window);
        }

        // 7.2.3 2초 점검: 싼 값만 비교하고 바뀌었을 때만 다시 읽는다. 7.3: 부모가 사라졌으면 다시 붙인다.
        private void Check()
        {
            if (disposed) return;
            Native.TopLevel top = Native.ScanTopLevel();
            if (!SameTaskbars(top.Taskbars))
            {
                Rebuild("taskbar list changed");
                return;
            }
            bool appsChanged = top.AppWindows != appWindows;
            appWindows = top.AppWindows;
            foreach (Slot slot in new List<Slot>(slots.Values))
            {
                if (slot.Window.Handle == IntPtr.Zero)
                {
                    Rebuild("window lost");
                    return;
                }
                if (appsChanged || Signature(slot) != slot.ScannedSignature) Scan(slot, appsChanged ? "app windows" : "signature");   // 화면 밖이면 Scan이 건너뛴다
                else if (!slot.Window.Attached)
                {
                    slot.Window.KeepOnTop();
                    Place(slot);   // 겹침 방식: 전체 화면·자동 숨김 다시 판단(7.1 2)
                }
            }
        }

        // 미니 창을 만들지 못한 작업표시줄(failedTaskbars)도 아는 것으로 본다(Rebuild 되풀이 방지, T5 검토).
        private bool SameTaskbars(List<IntPtr> found)
        {
            if (found.Count != slots.Count + failedTaskbars.Count) return false;
            foreach (IntPtr taskbar in found)
            {
                if (!slots.ContainsKey(taskbar) && !failedTaskbars.Contains(taskbar)) return false;
            }
            return true;
        }

        // 싼 값: 작업표시줄 사각형, DPI(7.4 5), 주 작업표시줄의 TrayNotifyWnd 사각형(트레이 아이콘 개수 변화).
        private static string Signature(Slot slot)
        {
            return Native.WindowRect(slot.Taskbar) + "|" + Native.GetDpiForWindow(slot.Taskbar) + "|"
                + (slot.Primary ? Native.TrayNotifyRect(slot.Taskbar).ToString() : "");
        }

        private void ScanAll(string reason)
        {
            foreach (Slot slot in new List<Slot>(slots.Values)) Scan(slot, reason);
        }

        private async void Scan(Slot slot, string reason)
        {
            if (disposed) return;
            if (slot.Scanning)
            {
                // 7.2.1: 이전 호출이 끝나지 않았으면 새 호출을 만들지 않는다. 진행 중인 읽기는 이 요청의 변화 전 상태를
                // 읽었을 수 있으므로 비교값을 비워, 다음 2초 점검에서 다시 읽게 한다(T5 검토).
                slot.ScannedSignature = null;
                return;
            }
            PxRect startRect = Native.WindowRect(slot.Taskbar);
            if (WindowRules.TaskbarOffScreen(startRect, Native.MonitorRect(slot.Taskbar)))
            {
                // 자동 숨김으로 화면 밖에 있으면 읽지 않고 직전 자리를 유지한다(확인 18). 나타난 뒤 점검에서 다시 읽는다.
                slot.ScannedSignature = null;
                if (!slot.Window.Attached) Place(slot);   // 겹침 창은 숨긴다(7.1 2)
                return;
            }
            slot.Scanning = true;
            slot.ScannedSignature = Signature(slot);
            IntPtr taskbar = slot.Taskbar;
            bool primary = slot.Primary;
            IntPtr self = slot.Window.Handle;
            Task<TaskbarScan> work = Task.Run(() => TaskbarScanner.Scan(taskbar, primary, self));
            try
            {
                if (await Task.WhenAny(work, Task.Delay(ScanTimeoutMs)) != work)
                {
                    // 7.2.1: 1초를 넘기면 직전 결과를 유지한다. 끝날 때까지 기다린 뒤 다음 점검에서 다시 읽게 한다.
                    slot.ScannedSignature = null;
                    Log((primary ? "primary" : "secondary") + " scan timed out (" + reason + ")");
                    try { await work; }
                    catch (Exception) { }
                    return;
                }
                TaskbarScan scan = await work;
                Slot current;
                if (disposed || !slots.TryGetValue(taskbar, out current) || current != slot) return;
                PxRect endRect = Native.WindowRect(taskbar);
                if (!endRect.Equals(startRect) || WindowRules.TaskbarOffScreen(endRect, Native.MonitorRect(taskbar)))
                {
                    // 읽는 동안 작업표시줄이 움직였으면(자동 숨김으로 내려가는 중 등) 요소가 화면 밖으로 읽혔을 수 있다.
                    // 결과를 버리고(기록도 하지 않음) 다음 점검에서 다시 읽는다(확인 18, T5 검토).
                    slot.ScannedSignature = null;
                    if (!slot.Window.Attached) Place(slot);   // 겹침 창은 숨은 작업표시줄을 따라 숨긴다(7.1 2)
                    Log((primary ? "primary" : "secondary") + " taskbar moved while reading, discarded (" + reason + ")");
                    return;
                }
                if (!scan.UiaOk && slot.Scan != null && slot.Scan.UiaOk)
                {
                    // 한 번 성공한 뒤의 UIA 실패는 시간 초과처럼 직전 결과를 유지하고 다음 점검에서 다시 읽는다(확인 9).
                    // Win32 대체 경로(7.2.1 2)는 겹침 판정을 못 하므로 UIA를 한 번도 읽지 못했을 때만 쓴다.
                    RememberUia(taskbar, primary, scan);
                    slot.ScannedSignature = null;
                    Log((primary ? "primary" : "secondary") + " uia failed, keeping the previous result (" + reason + ")");
                    return;
                }
                RememberUia(taskbar, primary, scan);
                RememberSource(taskbar, primary, scan);
                slot.Scan = scan;
                slot.Rect = endRect;
                slot.Dpi = Native.GetDpiForWindow(taskbar);
                if (slot.Dpi == 0) slot.Dpi = 96;
                Place(slot);
                Log((primary ? "primary" : "secondary") + " scan (" + reason + "): " + scan.ElapsedMs + " ms, source " + scan.Source
                    + ", obstacles " + scan.Obstacles.Count + ", form " + (slot.Previous.HasValue ? slot.Previous.Value.ToString() : "-"));
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Taskbar.Scan", ex);
            }
            finally
            {
                slot.Scanning = false;
            }
        }

        // 7.2.1: 대체 경로(SystemTray 외의 기준선, Win32, 숨김)로 바뀔 때와 UIA가 실패하기 시작할 때만 error.log에 한 번 쓴다.
        // 쓴 상태는 작업표시줄마다 둔다(C4). 버린 결과(직전 결과 유지)의 기준선 출처는 기록하지 않는다.
        private void RememberSource(IntPtr taskbar, bool primary, TaskbarScan scan)
        {
            if (scanLog.SourceChanged(taskbar, scan.Source)) ErrorLog.Note("Taskbar", (primary ? "primary" : "secondary") + " baseline from " + scan.Source);
        }

        private void RememberUia(IntPtr taskbar, bool primary, TaskbarScan scan)
        {
            if (scanLog.UiaStarted(taskbar, scan.UiaError != null)) ErrorLog.Write("Taskbar.Uia", scan.UiaError);
        }

        // 7.2.2 자리 고르기 → 미니 창에 반영. 결과 위치·단계·그림이 같으면 BarWindow가 아무것도 하지 않는다(7.2.3).
        private void Place(Slot slot)
        {
            if (disposed || state == null || slot.Scan == null || slot.Window.Handle == IntPtr.Zero) return;
            double scale = slot.Dpi / 96.0;
            var input = new PlacementInput();
            input.Taskbar = slot.Rect;
            input.Scale = scale;
            input.BaselineX = slot.Scan.BaselineX;
            input.Obstacles = slot.Scan.Obstacles;
            input.Previous = slot.Previous;
            input.OffsetX = state.OffsetX;
            input.Lock = state.Model.Lock;   // 자물쇠가 생기거나 없어지면 SetState → Place로 다시 고른다(7.2.2)
            input.LockChanged = slot.PreviousLock.HasValue && slot.PreviousLock.Value != input.Lock;
            Placement placement = BarPlacement.Compute(input);
            slot.Previous = placement.Form;
            slot.PreviousLock = input.Lock;
            if (placement.Form == BarForm.Hidden || (!slot.Window.Attached && OverlayHidden(slot)))
            {
                // 자동 숨김만으로 숨으면 직전 자리를 남겨, 패널이 닫히지 않고 그 자리에 남는다(붙이기 방식과 같게, 6.7 D6 검토 결정).
                bool autoHide = WindowRules.HiddenByAutoHide(slot.Window.Attached, placement.Form,
                    WindowRules.TaskbarOffScreen(Native.WindowRect(slot.Taskbar), Native.MonitorRect(slot.Taskbar)));
                PopupAnchor kept = autoHide ? (slot.KeptAnchor ?? AnchorFor(slot.Window)) : null;
                slot.Window.Hide();
                slot.KeptAnchor = kept;
                // 숨은 창은 그릴 것이 없으므로 호버 전환을 바로 끝낸다(숨어 있는 동안 타이머가 돌지 않게, D7 검토). 다시 나타날 때도 바로 맞춘다.
                slot.Hover.Jump(slot.Hover.Target);
                slot.HoverAnimating = false;
                tooltip.Forget(slot.Window);
                Changed(slot.Window);
                return;
            }
            BarForm form = placement.Form;
            PxRect window = placement.Window;
            BarModel model = state.Model;
            BarTheme theme = state.Theme;
            // 6.8: 호버 배경은 0.18초 동안 바뀐다. 숨어 있던 창이 나타날 때와 애니메이션 효과가 꺼져 있으면 바로 바뀐다.
            double target = slot.Window.Hover || slot.Window == activeBar ? 1 : 0;
            long now = AnimationClock.Now;
            if (slot.Hover.Target != target) slot.Hover.To(target, now, slot.Window.Visible && AnimationClock.Enabled);
            double hover = slot.Hover.Value(now);
            slot.HoverAnimating = slot.Hover.Running(now);
            if (slot.HoverAnimating && !hoverTimer.Enabled) hoverTimer.Start();
            string key = form + "|" + slot.Dpi + "|" + window.Width + "x" + window.Height + "|" + (theme.IsLight ? "light" : "dark") + "|" + hover.ToString("R", CultureInfo.InvariantCulture) + "|" + model.Key;
            bool shownOk;
            Exception error = null;
            try
            {
                shownOk = slot.Window.Show(window, slot.Rect, key, () => BarPainter.Paint(form, model, theme, scale, window.Width, window.Height, hover));
            }
            catch (Exception ex)
            {
                shownOk = false;
                error = ex;
            }
            if (!shownOk)
            {
                // 그리기(GDI+·GetHbitmap)나 레이어드 창 갱신이 실패하면 예전 그림이 앱 단추와 겹치지 않게 그 창만 숨긴다(7.2, D8 결정).
                // 숨긴 창은 다음 Place에서 다시 그린다. 예외를 밖(훅 콜백·타이머)으로 내보내지 않고, 기록은 실패가 시작될 때 한 번만 쓴다(T5 검토).
                if (!slot.PaintFailing)
                {
                    if (error != null) ErrorLog.Write("Taskbar.Paint", error);
                    else ErrorLog.Note("Taskbar.Paint", "UpdateLayeredWindow failed");
                }
                slot.PaintFailing = true;
                slot.Window.Hide();
                slot.KeptAnchor = null;
                slot.Hover.Jump(slot.Hover.Target);
                slot.HoverAnimating = false;
                tooltip.Forget(slot.Window);
                Changed(slot.Window);
                return;
            }
            slot.PaintFailing = false;
            slot.KeptAnchor = null;
            tooltip.Refresh(slot.Window);   // 6.4: 떠 있으면 새 자리·값으로 다시 맞춘다
            Changed(slot.Window);           // 6.7: 패널도 새 자리로 따라간다
        }

        // 7.1 2: 겹침 방식은 그 모니터를 전부 덮는 전경 창(제목 표시줄이 있는 최대화 창 제외)이 있거나,
        // 작업표시줄이 자동 숨김으로 화면 밖에 있으면 숨긴다.
        // SHQueryUserNotificationState는 모니터를 구분하지 못하므로 전경 창이 그 모니터에 있을 때만 보조로 쓴다.
        private static bool OverlayHidden(Slot slot)
        {
            PxRect monitor = Native.MonitorRect(slot.Taskbar);
            if (WindowRules.TaskbarOffScreen(Native.WindowRect(slot.Taskbar), monitor)) return true;
            IntPtr foreground = Native.GetForegroundWindow();
            if (foreground == IntPtr.Zero || WindowRules.IsShellClass(Native.ClassName(foreground))) return false;
            if (!Native.MonitorRect(foreground).Equals(monitor)) return false;
            if (WindowRules.IsFullScreen(Native.WindowRect(foreground), monitor, Native.IsCaptionedMaximized(foreground))) return true;
            int quns = Native.UserNotificationState();
            return quns == Native.QUNS_BUSY || quns == Native.QUNS_RUNNING_D3D_FULL_SCREEN || quns == Native.QUNS_PRESENTATION_MODE;
        }

        // 훅 콜백은 훅을 건 스레드(UI 스레드)의 메시지 루프에서 불린다. 네이티브 콜백이라 여기서 나간 예외는
        // Application.ThreadException이 잡지 못하므로 밖으로 내보내지 않는다(T5 검토).
        private void OnWinEvent(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try
            {
                if (disposed || idObject != Native.OBJID_WINDOW || idChild != Native.CHILDID_SELF || hwnd == IntPtr.Zero) return;
                if (eventType == Native.EVENT_SYSTEM_FOREGROUND)
                {
                    foreach (Slot slot in new List<Slot>(slots.Values))
                    {
                        if (slot.Window.Attached) continue;
                        slot.Window.KeepOnTop();
                        Place(slot);
                    }
                    return;
                }
                // 작업표시줄 단추가 생길 수 있는 최상위 창만. 이미 사라진 창은 확인할 수 없으므로 들이되,
                // 타이머가 끝날 때 모니터별 앱 창 목록이 바뀌었는지 다시 본다(7.2.3).
                if (Native.IsWindow(hwnd) && !Native.IsAppWindow(hwnd)) return;
                if (!eventTimer.Enabled) eventTimer.Start();   // 첫 이벤트부터 300ms 모은다(다시 걸지 않아 밀리지 않는다)
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Taskbar.Event", ex);
            }
        }

        private void Log(string text)
        {
            Action<string> traced = Traced;
            if (traced != null) traced(text);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            checkTimer.Stop();
            eventTimer.Stop();
            hoverTimer.Stop();
            checkTimer.Dispose();
            eventTimer.Dispose();
            hoverTimer.Dispose();
            if (objectHook != IntPtr.Zero) Native.UnhookWinEvent(objectHook);
            if (foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(foregroundHook);
            tooltip.Dispose();
            foreach (Slot slot in new List<Slot>(slots.Values)) slot.Window.Dispose();
            slots.Clear();
        }
    }
}
