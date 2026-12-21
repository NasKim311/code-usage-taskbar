using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UsageBar
{
    // 위쪽 창(툴팁 6.4, 메뉴 6.5, 패널 6.7)의 틀 색과 그림자. 치수는 100% 기준 px이고 그릴 때 배율을 곱한다.
    // 그림자는 CSS box-shadow `0 ShadowY ShadowBlur Shadow`와 같다. 색 값은 설정이 아니라 상수다(9장).
    public sealed class PopupStyle
    {
        public readonly Color Background;
        public readonly Color Border;
        public readonly Color Separator;   // 구분선(툴팁 마지막 줄 위, 메뉴 항목 사이)
        public readonly float Radius;
        public readonly float ShadowY;
        public readonly float ShadowBlur;
        public readonly Color Shadow;

        public PopupStyle(Color background, Color border, Color separator, float radius, float shadowY, float shadowBlur, Color shadow)
        {
            Background = background;
            Border = border;
            Separator = separator;
            Radius = radius;
            ShadowY = shadowY;
            ShadowBlur = shadowBlur;
            Shadow = shadow;
        }

        // 6.4 툴팁. 라이트는 시안이 없어 패널 라이트 색(6.7)과 메뉴 구분선 라이트(6.5)를 쓴다(D4 결정).
        public static readonly PopupStyle TooltipDark = new PopupStyle(
            BarTheme.Alpha(0.94, 0x262626), BarTheme.Alpha(0.10, 0xFFFFFF), BarTheme.Alpha(0.08, 0xFFFFFF), 8, 10, 24, BarTheme.Alpha(0.45, 0x000000));
        public static readonly PopupStyle TooltipLight = new PopupStyle(
            BarTheme.Alpha(0.94, 0xFAFAFA), BarTheme.Alpha(0.08, 0x000000), BarTheme.Alpha(0.08, 0x000000), 8, 16, 40, BarTheme.Alpha(0.14, 0x000000));

        public static PopupStyle Tooltip(bool light)
        {
            return light ? TooltipLight : TooltipDark;
        }

        // 6.5 메뉴. 다크는 시안 `_2`, 라이트는 시안이 없어 패널 라이트 색(6.7)이다(툴팁 라이트와 같다).
        public static readonly PopupStyle MenuDark = new PopupStyle(
            BarTheme.Alpha(0.94, 0x262626), BarTheme.Alpha(0.10, 0xFFFFFF), BarTheme.Alpha(0.08, 0xFFFFFF), 8, 14, 32, BarTheme.Alpha(0.55, 0x000000));

        public static PopupStyle Menu(bool light)
        {
            return light ? TooltipLight : MenuDark;
        }
    }

    // 위쪽 창 자리(순수 로직, 6.4·6.7). 카드 오른쪽 끝을 미니 창 오른쪽 끝에 맞추고, 작업표시줄 반대쪽에
    // 작업표시줄에서 gap만큼 띄운 뒤 작업 영역 안으로 당긴다. 모든 값은 화면 좌표 px다.
    public static class PopupLayout
    {
        public static PxRect Place(PxRect anchor, PxRect taskbar, PxRect monitor, PxRect work, int width, int height, int gap)
        {
            // 작업표시줄이 모니터 아래쪽 절반에 있으면 위에 띄운다. 세로 작업표시줄에서는 미니 창을 숨기므로(7.2.2) 위·아래만 본다.
            bool taskbarAtBottom = taskbar.Top + taskbar.Bottom >= monitor.Top + monitor.Bottom;
            int left = anchor.Right - width;
            int top = taskbarAtBottom ? taskbar.Top - gap - height : taskbar.Bottom + gap;
            if (!work.IsEmpty)
            {
                left = Clamp(left, work.Left, work.Right - width);
                top = Clamp(top, work.Top, work.Bottom - height);
            }
            return new PxRect(left, top, left + width, top + height);
        }

        // 작업 영역보다 크면 왼쪽·위를 맞춘다.
        private static int Clamp(int value, int min, int max)
        {
            if (value > max) value = max;
            if (value < min) value = min;
            return value;
        }
    }

    // 위쪽 창 그리기(결정 9). 32bpp ARGB 비트맵에 그림자와 카드(둥근 사각형 배경 + 테두리)를 그리고, 그 위에 내용을 그린다.
    // - 비트맵은 카드보다 그림자만큼 크다(ShadowMargin). 그림자는 카드 밖에만 그린다(CSS box-shadow는 테두리 상자 안을 칠하지 않는다).
    // - 흐림은 표준편차 blur/2의 가우스(CSS 정의)를 상자 흐림 세 번으로 근사하고, 3 표준편차에서 자른다.
    // - 카드 가장자리는 정수 픽셀에 두고, 1px 선은 배율을 곱해 내린다(미니 창과 같다, 6.1).
    public static class PopupPainter
    {
        public static Padding ShadowMargin(PopupStyle style, double scale)
        {
            int spread = (int)Math.Ceiling(3 * Sigma(style, scale) - 1e-6);
            int y = ShadowOffset(style, scale);
            return new Padding(spread, Math.Max(0, spread - y), spread, spread + y);
        }

        // card: 카드 크기(px). content는 카드 왼쪽 위가 (0, 0)인 좌표로 배경·테두리 위에 그린다.
        public static Bitmap Paint(Size card, PopupStyle style, double scale, Action<Graphics> content)
        {
            Padding margin = ShadowMargin(style, scale);
            int width = Math.Max(1, card.Width + margin.Horizontal);
            int height = Math.Max(1, card.Height + margin.Vertical);
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            try
            {
                var cardRect = new RectangleF(margin.Left, margin.Top, Math.Max(0, card.Width), Math.Max(0, card.Height));
                float radius = style.Radius * (float)scale;
                if (style.Shadow.A > 0 && card.Width > 0 && card.Height > 0) DrawShadow(bitmap, cardRect, radius, style, scale);
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    DrawCard(g, cardRect, radius, style, scale);
                    if (content != null)
                    {
                        g.TranslateTransform(margin.Left, margin.Top);
                        content(g);
                    }
                }
                return bitmap;
            }
            catch
            {
                // 돌려주지 못한 비트맵은 여기서 버린다(BarPainter.Paint와 같다).
                bitmap.Dispose();
                throw;
            }
        }

        // 배경은 테두리 상자 전체에 칠하고, 테두리는 그 위에 겹친다(CSS background-clip: border-box와 같다).
        private static void DrawCard(Graphics g, RectangleF card, float radius, PopupStyle style, double scale)
        {
            if (card.Width <= 0 || card.Height <= 0) return;
            BarPainter.FillPath(g, style.Background, BarPainter.Rounded(card, radius));
            float line = BarPainter.Line(scale);
            var inner = new RectangleF(card.X + line, card.Y + line, card.Width - 2 * line, card.Height - 2 * line);
            using (var ring = new GraphicsPath(FillMode.Alternate))
            {
                using (GraphicsPath outer = BarPainter.Rounded(card, radius)) ring.AddPath(outer, false);
                if (inner.Width > 0 && inner.Height > 0)
                {
                    using (GraphicsPath hole = BarPainter.Rounded(inner, Math.Max(0, radius - line))) ring.AddPath(hole, false);
                }
                using (var brush = new SolidBrush(style.Border))
                {
                    g.FillPath(brush, ring);
                }
            }
        }

        private static double Sigma(PopupStyle style, double scale)
        {
            return Math.Max(0, style.ShadowBlur * scale / 2);
        }

        private static int ShadowOffset(PopupStyle style, double scale)
        {
            return (int)Math.Round(style.ShadowY * scale, MidpointRounding.AwayFromZero);
        }

        // 카드 모양을 ShadowY만큼 내려 흐린 뒤, 카드가 덮는 만큼 지운다.
        private static void DrawShadow(Bitmap bitmap, RectangleF card, float radius, PopupStyle style, double scale)
        {
            int width = bitmap.Width;
            int height = bitmap.Height;
            var moved = new RectangleF(card.X, card.Y + ShadowOffset(style, scale), card.Width, card.Height);
            float[] shadow = Coverage(width, height, moved, radius);
            Blur(shadow, width, height, Sigma(style, scale));
            float[] inside = Coverage(width, height, card, radius);
            Color color = style.Shadow;
            int rgb = (color.R << 16) | (color.G << 8) | color.B;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new int[width];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int i = y * width + x;
                        int alpha = (int)(shadow[i] * (1 - inside[i]) * color.A + 0.5f);
                        if (alpha < 0) alpha = 0;
                        if (alpha > 255) alpha = 255;
                        row[x] = (alpha << 24) | rgb;
                    }
                    Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), width);
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        // 둥근 사각형이 픽셀마다 덮는 정도(0~1). GDI+ 계단 없애기로 칠해 알파를 읽는다.
        private static float[] Coverage(int width, int height, RectangleF rect, float radius)
        {
            var result = new float[width * height];
            using (var mask = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(mask))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    BarPainter.FillPath(g, Color.White, BarPainter.Rounded(rect, radius));
                }
                BitmapData data = mask.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    var row = new int[width];
                    for (int y = 0; y < height; y++)
                    {
                        Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, width);
                        for (int x = 0; x < width; x++) result[y * width + x] = ((row[x] >> 24) & 0xFF) / 255f;
                    }
                }
                finally
                {
                    mask.UnlockBits(data);
                }
            }
            return result;
        }

        // 가우스 흐림 근사: 상자 흐림 세 번(가로·세로). 바깥은 0으로 본다(여백이 그림자를 다 담는다).
        internal static void Blur(float[] values, int width, int height, double sigma)
        {
            if (sigma < 0.5 || width <= 0 || height <= 0) return;
            var temp = new float[values.Length];
            foreach (int size in BoxSizes(sigma, 3))
            {
                int radius = (size - 1) / 2;
                if (radius <= 0) continue;
                BoxPass(values, temp, width, height, radius, true);
                BoxPass(temp, values, width, height, radius, false);
            }
        }

        // 표준편차 sigma의 가우스에 가까운 상자 폭 n개(홀수).
        internal static int[] BoxSizes(double sigma, int n)
        {
            double ideal = Math.Sqrt(12 * sigma * sigma / n + 1);
            int lower = (int)Math.Floor(ideal);
            if (lower % 2 == 0) lower--;
            if (lower < 1) lower = 1;
            int upper = lower + 2;
            double m = (12 * sigma * sigma - n * lower * lower - 4.0 * n * lower - 3.0 * n) / (-4.0 * lower - 4);
            int count = (int)Math.Round(m, MidpointRounding.AwayFromZero);
            var sizes = new int[n];
            for (int i = 0; i < n; i++) sizes[i] = i < count ? lower : upper;
            return sizes;
        }

        private static void BoxPass(float[] source, float[] target, int width, int height, int radius, bool horizontal)
        {
            int lines = horizontal ? height : width;
            int length = horizontal ? width : height;
            int step = horizontal ? 1 : width;
            float scale = 1f / (2 * radius + 1);
            for (int line = 0; line < lines; line++)
            {
                int start = horizontal ? line * width : line;
                float sum = 0;
                for (int k = 0; k <= radius && k < length; k++) sum += source[start + k * step];
                for (int k = 0; k < length; k++)
                {
                    target[start + k * step] = sum * scale;
                    int add = k + radius + 1;
                    int remove = k - radius;
                    if (add < length) sum += source[start + add * step];
                    if (remove >= 0) sum -= source[start + remove * step];
                }
            }
        }
    }

    // 위쪽 창(결정 9). 우리 주인 창이 주인인 최상위 레이어드 창이다(다른 프로세스 창을 주인으로 쓰지 않는다, 13장 10).
    // 보통은 눌러도 활성 창을 바꾸지 않고(NOACTIVATE), clickThrough면 마우스를 받지 않고 아래 창으로 통과시킨다(툴팁, 6.4).
    // activate면 뜰 때 활성 창이 되어 키보드를 받는다(메뉴, 6.5). 비트맵 크기가 창 크기다(그림자 포함). UI 스레드에서만 쓴다.
    internal sealed class PopupWindow : NativeWindow, IDisposable
    {
        // 메시지를 처리했으면 true(기본 처리를 하지 않는다).
        public delegate bool MessageHandler(ref Message m);

        private readonly bool activate;
        private string paintKey;
        private PxRect shown;
        private bool visible;

        public MessageHandler Handler;

        public PopupWindow(OwnerWindow owner, bool clickThrough) : this(owner, clickThrough, false)
        {
        }

        public PopupWindow(OwnerWindow owner, bool clickThrough, bool activate)
        {
            this.activate = activate;
            var cp = new CreateParams();
            cp.Caption = "UsageBar.Popup";
            cp.Style = unchecked((int)Native.WS_POPUP);
            uint exStyle = Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST;
            if (!activate) exStyle |= Native.WS_EX_NOACTIVATE;
            if (clickThrough) exStyle |= Native.WS_EX_TRANSPARENT;
            cp.ExStyle = (int)exStyle;
            cp.Parent = owner.Handle;   // WS_POPUP이면 주인 창이 된다
            CreateHandle(cp);
        }

        public bool Visible
        {
            get { return visible; }
        }

        // rect: 화면 좌표(그림자 포함). key가 같고 크기가 같으면 다시 그리지 않고, 자리만 다르면 옮기기만 한다(7.2.3과 같은 방식).
        // 띄우면 true. 레이어드 창 갱신이 실패하면 예전 그림이 예전 자리에 다시 보이지 않게 숨기고 false를 돌려준다.
        public bool Show(PxRect rect, string key, Func<Bitmap> paint)
        {
            if (Handle == IntPtr.Zero || rect.IsEmpty) return false;
            bool resized = !visible || rect.Width != shown.Width || rect.Height != shown.Height;
            if (resized || key != paintKey)
            {
                using (Bitmap bitmap = paint())
                {
                    if (!Native.UpdateLayeredAt(Handle, bitmap, rect.Left, rect.Top))
                    {
                        // key를 비워 다음 Show에서 다시 그린다.
                        paintKey = null;
                        Hide();
                        return false;
                    }
                    paintKey = key;
                }
            }
            else if (!rect.Equals(shown))
            {
                Native.SetWindowPos(Handle, IntPtr.Zero, rect.Left, rect.Top, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            }
            bool appearing = !visible;
            if (appearing) Native.ShowWindow(Handle, activate ? Native.SW_SHOW : Native.SW_SHOWNOACTIVATE);
            // 작업표시줄도 최상위 창이라, 보일 때마다 최상위 무리의 맨 앞으로 올린다.
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            shown = rect;
            visible = true;
            if (appearing && activate) Native.SetForegroundWindow(Handle);
            return true;
        }

        public void Hide()
        {
            if (!visible || Handle == IntPtr.Zero) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            visible = false;
        }

        protected override void WndProc(ref Message m)
        {
            MessageHandler handler = Handler;
            if (handler != null && handler(ref m)) return;
            if (m.Msg == Native.WM_MOUSEACTIVATE && !activate)
            {
                m.Result = new IntPtr(Native.MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }
}
