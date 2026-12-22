using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UsageBar
{
    // 메뉴 한 줄(6.5). Id는 1 이상이고 0은 "고르지 않음"이다. 구분선은 Separator.
    public sealed class MenuRow
    {
        public readonly int Id;
        public readonly string Text;
        public readonly bool Checked;
        public readonly bool Separator;

        public MenuRow(int id, string text, bool isChecked)
        {
            Id = id;
            Text = text;
            Checked = isChecked;
        }

        private MenuRow()
        {
            Separator = true;
        }

        public static MenuRow Line()
        {
            return new MenuRow();
        }

        // 항목·순서는 MenuModel 그대로다(6.5). Id는 MenuCommand 값이다.
        public static List<MenuRow> From(IList<MenuEntry> entries)
        {
            var rows = new List<MenuRow>();
            foreach (MenuEntry entry in entries) rows.Add(entry.IsSeparator ? Line() : new MenuRow((int)entry.Command, entry.Text, entry.Checked));
            return rows;
        }
    }

    // 배치 결과(px, 카드 왼쪽 위가 (0, 0)). Rows[i]는 항목이면 항목 사각형(호버 배경 자리), 구분선이면 선 사각형이다.
    public sealed class MenuGeometry
    {
        public readonly Size Card;
        public readonly Rectangle[] Rows;
        private readonly bool[] separators;

        public MenuGeometry(Size card, Rectangle[] rows, bool[] separators)
        {
            Card = card;
            Rows = rows;
            this.separators = separators;
        }

        // 점 아래 항목 번호. 구분선·항목 사이·틀 여백·카드 밖이면 -1.
        public int HitTest(Point point)
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                if (!separators[i] && Rows[i].Contains(point)) return i;
            }
            return -1;
        }

        public bool Contains(Point point)
        {
            return point.X >= 0 && point.Y >= 0 && point.X < Card.Width && point.Y < Card.Height;
        }
    }

    // 6.5 메뉴 배치(순수 로직). 치수는 100% 기준 px이고 배율을 곱한다(시안 `_2`의 .ctx-menu·.ctx-item·.ctx-sep).
    public static class MenuLayout
    {
        public const float MinWidth = 186f;
        public const float Edge = 5f;          // 테두리 1 + 안쪽 여백 4
        public const float ItemHeight = 26f;   // 여백 6 + 글자 줄 + 여백 6
        public const float ItemPadding = 10f;  // 항목 좌우 여백
        public const float ItemGap = 2f;       // 항목(과 구분선) 사이(flex gap)
        public const float LineInsetX = 6f;    // 구분선 좌우 띄움
        public const float LineInsetY = 3f;    // 구분선 위아래 띄움
        public const float CheckGap = 12f;     // 글자와 ✓ 사이 최소(D5 결정, 툴팁 이름-값 간격과 같다)

        // textWidths: 항목 글자 폭(px, 그 배율의 글꼴로 잰 값. 구분선은 무시). checkWidth: ✓ 폭(px).
        // 체크 칸 자리는 모든 항목에 늘 둔다(D5 결정): 켜고 꺼도 폭이 바뀌지 않는다.
        public static MenuGeometry Arrange(IList<MenuRow> rows, float[] textWidths, float checkWidth, double scale)
        {
            float s = (float)scale;
            float longest = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (!rows[i].Separator) longest = Math.Max(longest, textWidths[i]);
            }
            // 틀 여백은 그릴 때와 같은 정수(Round)로 더해, 반올림 때문에 글자와 ✓ 사이가 12px×배율보다 좁아지지 않게 한다(D5 검토).
            int left = BarPainter.Round(Edge * s);
            int width = Math.Max(BarPainter.Round(MinWidth * s), 2 * left + (int)Math.Ceiling(longest + CheckGap * s + checkWidth + 2 * ItemPadding * s - 1e-3));
            int right = width - left;
            int lineLeft = BarPainter.Round((Edge + LineInsetX) * s);
            int lineHeight = (int)BarPainter.Line(scale);
            var rects = new Rectangle[rows.Count];
            var separators = new bool[rows.Count];
            float y = Edge;
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) y += ItemGap;
                separators[i] = rows[i].Separator;
                if (rows[i].Separator)
                {
                    int top = BarPainter.Round((y + LineInsetY) * s);
                    rects[i] = new Rectangle(lineLeft, top, Math.Max(1, width - 2 * lineLeft), lineHeight);
                    y += LineInsetY + 1 + LineInsetY;
                }
                else
                {
                    int top = BarPainter.Round(y * s);
                    rects[i] = new Rectangle(left, top, right - left, BarPainter.Round((y + ItemHeight) * s) - top);
                    y += ItemHeight;
                }
            }
            int height = BarPainter.Round((y + Edge) * s);
            return new MenuGeometry(new Size(width, height), rects, separators);
        }

        // 카드 자리(화면 px, D5 결정: 예전 Windows 기본 메뉴와 같다). 왼쪽 위를 커서에 맞추고, 모니터 아래로 넘치면
        // 아래쪽을, 오른쪽으로 넘치면 오른쪽을 커서에 맞춘다. 그래도 넘치면 모니터 안으로 당긴다(크면 왼쪽·위를 맞춤).
        public static PxRect Place(int x, int y, PxRect monitor, int width, int height)
        {
            int left = x;
            int top = y;
            if (!monitor.IsEmpty)
            {
                if (left + width > monitor.Right) left = x - width;
                if (top + height > monitor.Bottom) top = y - height;
                left = Clamp(left, monitor.Left, monitor.Right - width);
                top = Clamp(top, monitor.Top, monitor.Bottom - height);
            }
            return new PxRect(left, top, left + width, top + height);
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value > max) value = max;
            if (value < min) value = min;
            return value;
        }

        // 키보드 이동(D5 결정). current가 -1이면 ↓는 첫 항목, ↑는 마지막 항목. 끝에서는 반대쪽으로 넘어가고 구분선은 건너뛴다.
        // 고를 항목이 없으면 -1.
        public static int Step(IList<MenuRow> rows, int current, bool down)
        {
            int count = rows.Count;
            if (count == 0) return -1;
            int index = current;
            for (int tried = 0; tried < count; tried++)
            {
                if (index < 0) index = down ? 0 : count - 1;
                else index = down ? (index + 1) % count : (index - 1 + count) % count;
                if (!rows[index].Separator) return index;
            }
            return -1;
        }
    }

    public struct MenuAction
    {
        public const int None = 0;
        public const int Choose = 1;
        public const int Close = 2;

        public readonly int Kind;
        public readonly int Id;   // Choose일 때 고른 항목의 Id

        public MenuAction(int kind, int id)
        {
            Kind = kind;
            Id = id;
        }
    }

    // 6.5 메뉴 조작 규칙(순수 로직, D5 결정). 받은 입력에 따라 고른 항목을 바꾸고 할 일을 돌려준다.
    // - 처음에는 고른 항목이 없다. ↑·↓로 고르고(MenuLayout.Step), Enter로 실행, Esc·Alt로 닫는다. 단축 글자는 없다.
    // - 마우스를 올린 항목이 골라지고, 항목이 아닌 곳(구분선·여백)이나 메뉴 밖으로 나가면 풀린다.
    // - 항목 위에서 왼쪽·오른쪽 단추를 놓으면 실행한다. 카드 밖(그림자)을 누르면 닫는다.
    public sealed class MenuState
    {
        public const int VkReturn = 0x0D;
        public const int VkMenu = 0x12;      // Alt
        public const int VkEscape = 0x1B;
        public const int VkUp = 0x26;
        public const int VkDown = 0x28;

        private readonly IList<MenuRow> rows;
        private int selected = -1;

        public MenuState(IList<MenuRow> rows)
        {
            this.rows = rows;
        }

        public int Selected
        {
            get { return selected; }
        }

        public MenuAction Key(int virtualKey)
        {
            switch (virtualKey)
            {
                case VkDown:
                    selected = MenuLayout.Step(rows, selected, true);
                    break;
                case VkUp:
                    selected = MenuLayout.Step(rows, selected, false);
                    break;
                case VkReturn:
                    if (selected >= 0) return new MenuAction(MenuAction.Choose, rows[selected].Id);
                    break;
                case VkEscape:
                case VkMenu:
                    return new MenuAction(MenuAction.Close, 0);
            }
            return new MenuAction(MenuAction.None, 0);
        }

        // hit: 마우스 아래 항목 번호(MenuGeometry.HitTest, 항목이 아니면 -1)
        public void Move(int hit)
        {
            selected = IsItem(hit) ? hit : -1;
        }

        public void Leave()
        {
            selected = -1;
        }

        public MenuAction Press(bool insideCard)
        {
            return insideCard ? new MenuAction(MenuAction.None, 0) : new MenuAction(MenuAction.Close, 0);
        }

        public MenuAction Release(int hit)
        {
            if (!IsItem(hit)) return new MenuAction(MenuAction.None, 0);
            return new MenuAction(MenuAction.Choose, rows[hit].Id);
        }

        private bool IsItem(int index)
        {
            return index >= 0 && index < rows.Count && !rows[index].Separator;
        }
    }

    // 6.5 메뉴 그리기. 글꼴은 11.1: 한글이 든 항목은 맑은 고딕, 없으면 Segoe UI Variable(11.5px, 400).
    // ✓는 11px이고 Segoe UI Symbol로 그린다(11.1: Segoe UI Variable·Segoe UI·맑은 고딕에는 ✓가 없다, D5 검토 실측).
    public static class MenuPainter
    {
        private const float TextSize = 11.5f;
        private const float CheckSize = 11f;
        private const float ItemRadius = 5f;
        private const string Check = "\u2713";
        private const string CheckFont = "Segoe UI Symbol";

        public static Color HoverColor(bool light)
        {
            return light ? BarTheme.Alpha(0.06, 0x000000) : BarTheme.Alpha(0.08, 0xFFFFFF);
        }

        public static Color CheckColor(bool light)
        {
            return BarTheme.Rgb(light ? 0x0067C0 : 0x60CDFF);
        }

        public static MenuGeometry Arrange(IList<MenuRow> rows, double scale)
        {
            using (var fonts = new MenuFonts(scale))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return Arrange(g, rows, fonts, scale);
            }
        }

        public static float TextWidth(string text, double scale)
        {
            using (var fonts = new MenuFonts(scale))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return BarPainter.Measure(g, text, fonts.Text(text));
            }
        }

        public static float CheckWidth(double scale)
        {
            using (var fonts = new MenuFonts(scale))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return BarPainter.Measure(g, Check, fonts.Check);
            }
        }

        private static MenuGeometry Arrange(Graphics g, IList<MenuRow> rows, MenuFonts fonts, double scale)
        {
            var widths = new float[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                if (!rows[i].Separator) widths[i] = BarPainter.Measure(g, rows[i].Text, fonts.Text(rows[i].Text));
            }
            return MenuLayout.Arrange(rows, widths, BarPainter.Measure(g, Check, fonts.Check), scale);
        }

        // 그림자까지 담은 비트맵(PopupPainter, 그리기 표·테스트). 카드는 왼쪽 위에서 ShadowMargin만큼 떨어져 있다. selected: 호버 배경을 그릴 항목(-1이면 없음).
        public static Bitmap Paint(IList<MenuRow> rows, int selected, bool light, double scale)
        {
            return Render(rows, selected, light, scale, true);
        }

        // 카드만 담은 비트맵(카드 크기). 메뉴 창은 그림자를 따로 그린다(ShadowedPopup, D6 검토 결정).
        public static Bitmap PaintCard(IList<MenuRow> rows, int selected, bool light, double scale)
        {
            return Render(rows, selected, light, scale, false);
        }

        private static Bitmap Render(IList<MenuRow> rows, int selected, bool light, double scale, bool withShadow)
        {
            PopupStyle style = PopupStyle.Menu(light);
            BarTheme theme = BarTheme.For(light);
            using (var fonts = new MenuFonts(scale))
            {
                MenuGeometry geometry;
                using (var probe = new Bitmap(1, 1))
                using (Graphics g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    geometry = Arrange(g, rows, fonts, scale);
                }
                Action<Graphics> content = g => DrawContent(g, rows, geometry, selected, light, theme, style, fonts, scale);
                return withShadow ? PopupPainter.Paint(geometry.Card, style, scale, content) : PopupPainter.PaintCard(geometry.Card, style, scale, content);
            }
        }

        private static void DrawContent(Graphics g, IList<MenuRow> rows, MenuGeometry geometry, int selected, bool light, BarTheme theme, PopupStyle style, MenuFonts fonts, double scale)
        {
            float s = (float)scale;
            float padding = MenuLayout.ItemPadding * s;
            float checkWidth = BarPainter.Measure(g, Check, fonts.Check);
            for (int i = 0; i < rows.Count; i++)
            {
                Rectangle rect = geometry.Rows[i];
                if (rows[i].Separator)
                {
                    BarPainter.FillRect(g, style.Separator, rect);
                    continue;
                }
                if (i == selected) BarPainter.FillPath(g, HoverColor(light), BarPainter.Rounded(rect, ItemRadius * s));
                BarPainter.DrawCentered(g, rows[i].Text, fonts.Text(rows[i].Text), theme.Text, rect.Left + padding, rect.Top, rect.Height);
                if (rows[i].Checked) BarPainter.DrawCentered(g, Check, fonts.Check, CheckColor(light), rect.Right - padding - checkWidth, rect.Top, rect.Height);
            }
        }

        // 메뉴에 쓰는 글꼴(11.1, 모두 굵기 400). 호출한 쪽이 Dispose한다.
        private sealed class MenuFonts : IDisposable
        {
            public readonly Font Korean;
            public readonly Font Latin;
            public readonly Font Check;
            private readonly FontFamily checkFamily;   // Font를 해제해도 넘겨준 패밀리는 남으므로 함께 해제한다(D5 검토)

            public MenuFonts(double scale)
            {
                FontSet set = FontSet.Current;
                float s = (float)scale;
                Korean = set.Create(FontRole.Korean, TextSize * s, 400);
                Latin = set.Create(FontRole.Latin, TextSize * s, 400);
                checkFamily = FontSet.Resolve(CheckFont, false);
                Check = new Font(checkFamily, CheckSize * s, FontStyle.Regular, GraphicsUnit.Pixel);
            }

            public Font Text(string text)
            {
                return FontSet.ContainsHangul(text) ? Korean : Latin;
            }

            public void Dispose()
            {
                Korean.Dispose();
                Latin.Dispose();
                Check.Dispose();
                checkFamily.Dispose();
            }
        }
    }

    // 6.5 직접 그린 메뉴를 띄우고 닫는다(D5). UI 스레드에서만 쓴다. 한 번에 하나만 띄운다.
    // - 커서가 있는 모니터에 예전 기본 메뉴처럼 놓는다(MenuLayout.Place). 크기는 그 모니터의 DPI 배율을 곱한다.
    // - 키보드를 받아야 하므로 뜰 때 활성 창이 된다. 활성을 잃으면(메뉴 밖을 누름, 다른 창으로 바뀜) 닫는다.
    //   활성 창이 되지 못하면(드묾) 그대로 띄워 둔다. 메뉴를 한 번 누르면 그때 활성 창이 되어 Esc·바깥 클릭도 된다(6.5, D5 검토 결정).
    //   미니 창은 눌러도 활성 창을 바꾸지 않으므로(BarWindow) 미니 창을 누르면 부르는 쪽이 Close를 부른다.
    // - 움직임 없이 바로 뜨고 닫힌다(D5 결정).
    internal sealed class MenuWindow : IDisposable
    {
        private readonly ShadowedPopup window;
        private IList<MenuRow> rows;
        private MenuState state;
        private MenuGeometry geometry;
        private PxRect card;
        private bool light;
        private double scale;
        private bool tracking;
        private Point? lastMouse;      // 마지막 마우스 좌표(창 좌표). 같은 좌표의 이동 알림은 무시한다
        private TaskCompletionSource<int> pending;
        private bool foregroundFailing;
        private bool paintFailing;

        public MenuWindow(OwnerWindow owner)
        {
            window = new ShadowedPopup(owner);
            window.Handler = OnMessage;
        }

        public bool Visible
        {
            get { return pending != null; }
        }

        // 커서 위치에 띄우고, 닫히면 고른 Id를 돌려준다(고르지 않으면 0). 이미 떠 있으면 그 메뉴는 0으로 닫는다.
        // 결과는 메시지 루프가 한 번 돈 뒤에 이어진다(닫는 메시지 처리 안에서 대화상자가 열리지 않게).
        public Task<int> ShowAsync(IList<MenuRow> menuRows, bool lightTheme)
        {
            Close();
            var result = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor) || menuRows == null || menuRows.Count == 0)
            {
                result.SetResult(0);
                return result.Task;
            }
            PxRect monitor;
            double monitorScale;
            Native.MonitorAt(cursor, out monitor, out monitorScale);
            rows = menuRows;
            light = lightTheme;
            scale = PopupLayout.ZoomedScale(monitorScale);   // 메뉴는 모니터 배율 × 1.3(6장 앞 글자 크기 키움)
            state = new MenuState(rows);
            geometry = MenuPainter.Arrange(rows, scale);
            card = MenuLayout.Place(cursor.X, cursor.Y, monitor, geometry.Card.Width, geometry.Card.Height);
            tracking = false;
            lastMouse = null;
            pending = result;
            if (!Repaint())
            {
                Finish(0);
                return result.Task;
            }
            if (Native.GetForegroundWindow() != window.Handle)
            {
                // 활성 창이 되지 못하면 메뉴를 누르기 전까지 키보드와 바깥 클릭 닫기가 되지 않는다. 메뉴는 그대로 둔다. 기록은 한 번만 쓴다.
                if (!foregroundFailing) ErrorLog.Note("Menu.Foreground", "SetForegroundWindow failed");
                foregroundFailing = true;
            }
            else
            {
                foregroundFailing = false;
            }
            return result.Task;
        }

        // 고르지 않고 닫는다(떠 있지 않으면 아무 일 없음).
        public void Close()
        {
            Finish(0);
        }

        private bool Repaint()
        {
            int selected = state.Selected;
            IList<MenuRow> paintRows = rows;
            bool paintLight = light;
            double paintScale = scale;
            string key = selected + "|" + (light ? "light" : "dark");
            // 실패하면 부르는 쪽이 메뉴를 닫는다. 기록은 실패가 시작될 때 원인별로 한 번만 쓴다(TooltipCard와 같다).
            try
            {
                if (!window.Show(card, PopupStyle.Menu(light), scale, key, () => MenuPainter.PaintCard(paintRows, selected, paintLight, paintScale)))
                {
                    if (!paintFailing) ErrorLog.Note("Menu.Paint", "UpdateLayeredWindow failed");
                    paintFailing = true;
                    return false;
                }
            }
            catch (Exception ex)
            {
                // 그리기(GDI+·GetHbitmap) 실패
                if (!paintFailing) ErrorLog.Write("Menu.Paint", ex);
                paintFailing = true;
                return false;
            }
            paintFailing = false;
            return true;
        }

        private void Finish(int id)
        {
            TaskCompletionSource<int> result = pending;
            if (result == null) return;
            pending = null;
            window.Hide();
            rows = null;
            state = null;
            geometry = null;
            result.SetResult(id);
        }

        private void Apply(MenuAction action, int before)
        {
            if (action.Kind == MenuAction.Choose) Finish(action.Id);
            else if (action.Kind == MenuAction.Close) Finish(0);
            else if (state != null && state.Selected != before && !Repaint()) Finish(0);
        }

        // 카드 왼쪽 위가 (0, 0)인 좌표. 카드 창은 카드 사각형만 덮으므로 창 좌표와 같다. lParam은 부호 있는 16비트 두 개다.
        private Point CardPoint(IntPtr lParam)
        {
            return WindowPoint(lParam);
        }

        private static Point WindowPoint(IntPtr lParam)
        {
            int value = unchecked((int)lParam.ToInt64());
            return new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
        }

        private bool OnMessage(ref Message m)
        {
            if (pending == null) return false;
            int before = state.Selected;
            switch (m.Msg)
            {
                case Native.WM_MOUSEMOVE:
                    if (!tracking) tracking = Native.TrackMouseLeave(window.Handle);
                    // 창이 나타나거나 앞으로 올 때 커서가 그대로여도 이동 알림이 올 수 있다. 키보드로 고른 항목을 덮어쓰지 않게 무시한다(D5 검토).
                    Point raw = WindowPoint(m.LParam);
                    if (lastMouse.HasValue && lastMouse.Value == raw) return true;
                    lastMouse = raw;
                    state.Move(geometry.HitTest(CardPoint(m.LParam)));
                    Apply(new MenuAction(MenuAction.None, 0), before);
                    return true;
                case Native.WM_MOUSELEAVE:
                    tracking = false;
                    lastMouse = null;
                    state.Leave();
                    Apply(new MenuAction(MenuAction.None, 0), before);
                    return true;
                case Native.WM_LBUTTONDOWN:
                case Native.WM_RBUTTONDOWN:
                    Apply(state.Press(geometry.Contains(CardPoint(m.LParam))), before);
                    return true;
                case Native.WM_LBUTTONUP:
                case Native.WM_RBUTTONUP:
                    Apply(state.Release(geometry.HitTest(CardPoint(m.LParam))), before);
                    return true;
                case Native.WM_KEYDOWN:
                case Native.WM_SYSKEYDOWN:
                    Apply(state.Key(unchecked((int)m.WParam.ToInt64())), before);
                    return true;
                case Native.WM_SYSKEYUP:
                case Native.WM_SYSCHAR:
                case Native.WM_CONTEXTMENU:
                    return true;   // Alt를 놓을 때 시스템 메뉴로 넘어가지 않게 삼킨다
                case Native.WM_ACTIVATE:
                    if ((m.WParam.ToInt64() & 0xFFFF) == Native.WA_INACTIVE) Finish(0);
                    return false;
            }
            return false;
        }

        public void Dispose()
        {
            Finish(0);
            window.Dispose();
        }
    }
}
