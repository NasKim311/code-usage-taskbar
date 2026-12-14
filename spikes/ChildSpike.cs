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
