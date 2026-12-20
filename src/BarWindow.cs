using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UsageBar
{
    internal delegate bool OwnerMessageHandler(ref Message m);

    // 툴팁·메뉴·대화상자의 주인이 되는 보이지 않는 최상위 창. 다른 프로세스(탐색기) 창을 주인으로 쓰지 않는다(13장 10).
    // 방송 메시지(TaskbarCreated, WM_DISPLAYCHANGE, WM_SETTINGCHANGE)도 여기서 받는다. 메시지 전용 창은 방송을 받지 못한다(7.3).
    internal sealed class OwnerWindow : NativeWindow, IDisposable
    {
        public const string Caption = "UsageBar.Owner.7d0c5e7a";   // 두 번째 실행이 이 이름으로 찾는다(6.5, T6)

        private readonly List<OwnerMessageHandler> handlers = new List<OwnerMessageHandler>();

        public OwnerWindow()
        {
            var cp = new CreateParams();
            cp.Caption = Caption;
            cp.Style = unchecked((int)Native.WS_POPUP);
            cp.ExStyle = (int)Native.WS_EX_TOOLWINDOW;
            CreateHandle(cp);
        }

        // 처리기가 true를 돌려주면 메시지를 처리한 것으로 보고 뒤 처리기와 기본 처리를 건너뛴다.
        public void AddHandler(OwnerMessageHandler handler)
        {
            handlers.Add(handler);
        }

        protected override void WndProc(ref Message m)
        {
            foreach (OwnerMessageHandler handler in handlers.ToArray())
            {
                if (handler(ref m)) return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    // 작업표시줄 하나에 붙는 미니 창(7.1). 기본은 작업표시줄의 자식 레이어드 창(13장 1·5에서 확인한 방식)이고,
    // 붙이기에 실패하면 그 작업표시줄만 겹침 창(최상위 창)으로 띄운다(7.1 2, 7.4 6). UI 스레드에서만 쓴다.
    internal sealed class BarWindow : NativeWindow, IDisposable
    {
        public readonly IntPtr Taskbar;
        public event Action<BarWindow> RightClick;
        public event Action<BarWindow> LeftClick;      // 6.1: 패널 열기·닫기(패널은 D6에서 연결)
        public event Action<BarWindow> HoverChanged;   // 6.1·6.3: 마우스가 올라오거나 벗어남. 받는 쪽이 다시 그린다

        private readonly OwnerWindow owner;
        private readonly bool attached;
        private IntPtr tooltip;
        private string tooltipText;
        private string paintKey;
        private PxRect shown;
        private bool visible;
        private bool hover;
        private bool pressed;   // 이 창에서 왼쪽 단추를 눌렀다(다른 곳에서 눌러 끌고 와 뗀 것은 클릭이 아니다)

        public BarWindow(IntPtr taskbar, OwnerWindow owner, bool forceOverlay)
        {
            Taskbar = taskbar;
            this.owner = owner;
            var cp = new CreateParams();
            cp.Caption = "UsageBar";
            cp.Style = unchecked((int)Native.WS_POPUP);
            // V1(13장 1·10)과 같은 LAYERED | TOOLWINDOW | NOPARENTNOTIFY(작업표시줄에 WM_PARENTNOTIFY를 보내지 않는다).
            // NOACTIVATE는 겹침 창에 필요하고(7.1 2) 자식 창에는 영향이 없다.
            cp.ExStyle = (int)(Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOPARENTNOTIFY | Native.WS_EX_NOACTIVATE);
            CreateHandle(cp);
            attached = !forceOverlay && TryAttach();
            CreateTooltip();
        }

        // 자식 창 방식이면 true. 겹침 방식이면 false(전체 화면·자동 숨김 판단은 TaskbarHost가 한다, 7.1 2).
        public bool Attached
        {
            get { return attached; }
        }

        public bool Visible
        {
            get { return visible; }
        }

        // 마우스가 창 위에 있다(6.3 호버). 창 전체가 알파 1 이상이라 알약 밖(위아래)도 창 안이다(6.1).
        public bool Hover
        {
            get { return hover; }
        }

        // 7.1 1: WS_CHILD로 바꾼 뒤 SetParent로 작업표시줄에 붙인다. 실패하면 최상위 창으로 되돌린다.
        private bool TryAttach()
        {
            Native.SetWindowLong(Handle, Native.GWL_STYLE, unchecked((int)(Native.WS_CHILD | Native.WS_CLIPSIBLINGS)));
            Native.SetParent(Handle, Taskbar);
            if (Native.GetParent(Handle) == Taskbar) return true;
            Native.SetWindowLong(Handle, Native.GWL_STYLE, unchecked((int)Native.WS_POPUP));
            return false;
        }

        // rect: 화면 좌표(BarPlacement 결과). key가 같으면 다시 그리지 않고, 사각형이 같으면 옮기지 않는다(7.2.3).
        public void Show(PxRect rect, string key, Func<Bitmap> paint)
        {
            if (Handle == IntPtr.Zero || rect.IsEmpty) return;
            bool resized = !visible || rect.Width != shown.Width || rect.Height != shown.Height;
            if (resized || key != paintKey)
            {
                using (Bitmap bitmap = paint())
                {
                    // 실패하면 key를 비워 다음 Show에서 다시 그린다.
                    paintKey = Native.UpdateLayered(Handle, bitmap) ? key : null;
                }
            }
            if (visible && rect.Equals(shown)) return;
            int x = rect.Left;
            int y = rect.Top;
            if (attached)
            {
                var point = new Native.POINT();
                point.X = x;
                point.Y = y;
                Native.ScreenToClient(Taskbar, ref point);   // 자식 창은 작업표시줄 클라이언트 좌표로 놓는다
                x = point.X;
                y = point.Y;
            }
            Native.SetWindowPos(Handle, attached ? Native.HWND_TOP : Native.HWND_TOPMOST, x, y, rect.Width, rect.Height,
                Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            shown = rect;
            visible = true;
        }

        public void Hide()
        {
            if (!visible || Handle == IntPtr.Zero) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            visible = false;
            // 숨긴 창에는 WM_MOUSELEAVE가 오지 않을 수 있다. 다시 보일 때 호버 없이 그리도록 지운다(알리지 않음).
            hover = false;
            pressed = false;
        }

        // 겹침 방식: 작업표시줄을 누르면 작업표시줄이 최상위 무리의 맨 앞으로 오므로 다시 앞으로 올린다.
        public void KeepOnTop()
        {
            if (attached || !visible || Handle == IntPtr.Zero) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        public void SetTooltip(string text)
        {
            text = text ?? "";
            if (tooltip == IntPtr.Zero || text == tooltipText) return;
            Native.TOOLINFO info = ToolInfo(text);
            Native.SendToolInfo(tooltip, Native.TTM_UPDATETIPTEXTW, IntPtr.Zero, ref info);
            tooltipText = text;
        }

        // 6.4 툴팁. 주인은 우리 주인 창이다(13장 10). 여러 줄(\r\n)을 쓰려면 최대 폭을 정해야 한다.
        private void CreateTooltip()
        {
            tooltip = Native.CreateWindowEx(Native.WS_EX_TOPMOST, "tooltips_class32", null, Native.WS_POPUP | Native.TTS_ALWAYSTIP | Native.TTS_NOPREFIX,
                0, 0, 0, 0, owner.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (tooltip == IntPtr.Zero) return;
            Native.SendMessage(tooltip, Native.TTM_SETMAXTIPWIDTH, IntPtr.Zero, new IntPtr(4000));
            Native.TOOLINFO info = ToolInfo("");
            Native.SendToolInfo(tooltip, Native.TTM_ADDTOOLW, IntPtr.Zero, ref info);
            tooltipText = "";
        }

        private Native.TOOLINFO ToolInfo(string text)
        {
            var info = new Native.TOOLINFO();
            info.cbSize = Marshal.SizeOf(typeof(Native.TOOLINFO));
            info.uFlags = Native.TTF_IDISHWND | Native.TTF_SUBCLASS;
            info.hwnd = Handle;
            info.uId = Handle;
            info.lpszText = text;
            return info;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_MOUSEACTIVATE:
                    // 눌러도 활성 창이 바뀌지 않게 한다. V1에는 없던 처리라 T4 Step 6에서 툴팁·메뉴와 함께 확인한다.
                    m.Result = new IntPtr(Native.MA_NOACTIVATE);
                    return;
                case Native.WM_MOUSEMOVE:
                    // 움직일 때마다 벗어남 알림을 다시 건다(이미 걸려 있으면 그대로다). 메뉴 등이 알림을 가져가 호버가 남는 일을 막는다.
                    // 걸지 못하면 호버로 바꾸지 않는다(진한 채로 남지 않게).
                    if (Native.TrackMouseLeave(Handle)) SetHover(true);
                    break;
                case Native.WM_MOUSELEAVE:
                    pressed = false;
                    SetHover(false);
                    break;
                case Native.WM_LBUTTONDOWN:
                    pressed = true;
                    return;
                case Native.WM_LBUTTONUP:
                    if (pressed && LeftClick != null) LeftClick(this);
                    pressed = false;
                    return;
                case Native.WM_RBUTTONUP:
                    if (RightClick != null) RightClick(this);
                    return;
                case Native.WM_CONTEXTMENU:
                    return;   // 부모(작업표시줄)로 넘기면 작업표시줄 메뉴가 뜬다(13장 10)
            }
            base.WndProc(ref m);
        }

        private void SetHover(bool value)
        {
            if (hover == value) return;
            hover = value;
            if (HoverChanged != null) HoverChanged(this);
        }

        // 탐색기가 다시 시작되면 부모와 함께 이 창도 이미 없어졌을 수 있다(Handle이 0).
        public void Dispose()
        {
            if (tooltip != IntPtr.Zero)
            {
                Native.DestroyWindow(tooltip);
                tooltip = IntPtr.Zero;
            }
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    // Win32 팝업 메뉴(6.5). 주인 창을 앞으로 가져와야 메뉴 바깥을 눌렀을 때 닫힌다(13장 10).
    internal static class PopupMenu
    {
        public sealed class Item
        {
            public readonly int Id;          // 1 이상. 0은 "고르지 않음"
            public readonly string Text;
            public readonly bool Checked;
            public readonly bool Separator;

            public Item(int id, string text, bool isChecked)
            {
                Id = id;
                Text = text;
                Checked = isChecked;
            }

            private Item()
            {
                Separator = true;
            }

            public static Item Line()
            {
                return new Item();
            }
        }

        // 마우스 위치에 띄우고 고른 Id를 돌려준다. 고르지 않으면 0.
        public static int Show(OwnerWindow owner, IList<Item> items)
        {
            IntPtr menu = Native.CreatePopupMenu();
            try
            {
                foreach (Item item in items)
                {
                    if (item.Separator) Native.AppendMenu(menu, Native.MF_SEPARATOR, IntPtr.Zero, null);
                    else Native.AppendMenu(menu, Native.MF_STRING | (item.Checked ? Native.MF_CHECKED : 0), new IntPtr(item.Id), item.Text);
                }
                Native.POINT point;
                Native.GetCursorPos(out point);
                Native.SetForegroundWindow(owner.Handle);
                int command = Native.TrackPopupMenuEx(menu, Native.TPM_RIGHTBUTTON | Native.TPM_RETURNCMD, point.X, point.Y, owner.Handle, IntPtr.Zero);
                Native.PostMessage(owner.Handle, Native.WM_NULL, IntPtr.Zero, IntPtr.Zero);
                return command;
            }
            finally
            {
                Native.DestroyMenu(menu);
            }
        }
    }
}
