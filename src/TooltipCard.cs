using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace UsageBar
{
    // 6.4 툴팁 카드 그리기. 치수는 100% 기준 px이고, 줄 상자·기준선은 시안 `_2`를 headless Edge로 잰 값이다(D4).
    // 글꼴은 11.1: 값은 Consolas(한글 묶음만 맑은 고딕), 이름·문구는 한글이 들면 맑은 고딕, 없으면 Segoe UI Variable.
    public static class TooltipPainter
    {
        public const float CardWidth = 206f;
        public const int Gap = 10;                 // 작업표시줄과 카드 사이(6.4 위치, D4 결정)

        // 툴팁 자리(10단계 Step 3): 카드·그림자는 모니터 배율 × 1.3으로 재고, 작업표시줄 간격은 모니터 배율로만 잰다(6장 앞, 6.4).
        // 돌려주는 값은 그림자 여백을 더한 창 자리. scale은 1.3배 값(그리기·키에 씀), card는 카드 자리.
        internal static PxRect Place(TipTarget target, out double scale, out PxRect card)
        {
            scale = PopupLayout.ZoomedScale(target.Scale);
            Size size = Measure(target.Content, scale);
            Padding margin = PopupPainter.ShadowMargin(PopupStyle.Tooltip(target.Theme.IsLight), scale);
            card = PopupLayout.PlaceNearTaskbar(target.Anchor, target.Taskbar, target.Monitor, target.Work, size.Width, size.Height, Gap, target.Scale);
            return new PxRect(card.Left - margin.Left, card.Top - margin.Top, card.Right + margin.Right, card.Bottom + margin.Bottom);
        }
        private const float Edge = 13f;            // 좌우: 테두리 1 + 안쪽 여백 12
        private const float Top = 11f;             // 위: 테두리 1 + 안쪽 여백 10
        private const float Bottom = 11f;          // 아래: 안쪽 여백 10 + 테두리 1
        private const float RowHeight = 15.844f;   // 줄 상자(11px, line-height 1.35에 두 글꼴의 기준선을 맞춘 높이, 시안 실측)
        private const float RowBaseline = 11f;     // 줄 위에서 기준선까지(시안 실측)
        private const float RowGap = 6f;
        private const float GroupGap = 2f;         // 5시간 묶음과 7일 묶음 사이에 더한다
        private const float MinGap = 12f;          // 이름과 값 사이 최소(D4 결정)
        private const float FootMargin = 2f;       // 구분선 위에 더하는 여백(시안 margin-top)
        private const float FootRule = 1f;         // 구분선 자리(시안 border-top)
        private const float FootPadding = 6f;      // 구분선 아래 여백(시안 padding-top)
        private const float FootLine = 13f;        // 마지막 줄 상자(10.5px, 시안 실측)
        private const float FootBaseline = 10f;    // 마지막 줄 상자 위에서 기준선까지(시안 실측)
        private const float TextSize = 11f;
        private const float FootSize = 10.5f;

        public static Size Measure(TooltipContent content, double scale)
        {
            using (var fonts = new TipFonts(scale))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return CardSize(g, content, fonts, scale);
            }
        }

        // 한 줄이 차지하는 폭(px): 이름 + 12 + 값, 문구 줄은 문구 폭.
        public static float RowWidth(TipRow row, double scale)
        {
            using (var fonts = new TipFonts(scale))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return Width(g, row, fonts, (float)scale);
            }
        }

        // 그림자까지 담은 비트맵(PopupPainter). 카드는 왼쪽 위에서 ShadowMargin만큼 떨어져 있다.
        public static Bitmap Paint(TooltipContent content, BarTheme theme, double scale)
        {
            PopupStyle style = PopupStyle.Tooltip(theme.IsLight);
            using (var fonts = new TipFonts(scale))
            {
                Size card;
                using (var probe = new Bitmap(1, 1))
                using (Graphics g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    card = CardSize(g, content, fonts, scale);
                }
                return PopupPainter.Paint(card, style, scale, g => DrawContent(g, content, theme, style, fonts, scale, card));
            }
        }

        private static Size CardSize(Graphics g, TooltipContent content, TipFonts fonts, double scale)
        {
            float s = (float)scale;
            float inner = 0;
            foreach (TipRow row in content.Rows) inner = Math.Max(inner, Width(g, row, fonts, s));
            foreach (string line in content.Footer) inner = Math.Max(inner, BarPainter.Measure(g, line, fonts.Foot(line)));
            int width = Math.Max(BarPainter.Round(CardWidth * s), (int)Math.Ceiling(inner + 2 * Edge * s - 1e-3));
            int height = BarPainter.Round(ContentHeight(content) * s);
            return new Size(width, height);
        }

        // 100% 기준 높이: 위 11 + 줄들 + (구분선과 마지막 줄들) + 아래 11.
        private static float ContentHeight(TooltipContent content)
        {
            float y = Top;
            for (int i = 0; i < content.Rows.Count; i++)
            {
                if (i > 0) y += RowGap + (content.Rows[i].GroupStart ? GroupGap : 0);
                y += RowHeight;
            }
            if (content.Footer.Count > 0)
            {
                y += RowGap + FootMargin + FootRule + FootPadding;
                y += content.Footer.Count * FootLine + (content.Footer.Count - 1) * RowGap;
            }
            return y + Bottom;
        }

        private static float Width(Graphics g, TipRow row, TipFonts fonts, float s)
        {
            if (row.Kind == TipRowKind.Message) return BarPainter.Measure(g, row.Label, fonts.Text(row.Label));
            return BarPainter.Measure(g, row.Label, fonts.Text(row.Label)) + MinGap * s + ValueWidth(g, row, fonts);
        }

        private static void DrawContent(Graphics g, TooltipContent content, BarTheme theme, PopupStyle style, TipFonts fonts, double scale, Size card)
        {
            float s = (float)scale;
            float left = Edge * s;
            float right = card.Width - Edge * s;
            float y = Top;
            for (int i = 0; i < content.Rows.Count; i++)
            {
                TipRow row = content.Rows[i];
                if (i > 0) y += RowGap + (row.GroupStart ? GroupGap : 0);
                float baseline = (y + RowBaseline) * s;
                if (row.Kind == TipRowKind.Message)
                {
                    BarPainter.DrawAtBaseline(g, row.Label, fonts.Text(row.Label), theme.Secondary, left, baseline);
                }
                else
                {
                    bool limit = row.Kind == TipRowKind.Limit;
                    Color labelColor = limit ? theme.LabelColor(row.FiveHour, row.Level) : theme.Muted;
                    Color valueColor = limit ? (row.ValueMuted ? theme.Muted : theme.Text) : theme.Secondary;
                    BarPainter.DrawAtBaseline(g, row.Label, fonts.Text(row.Label), labelColor, left, baseline);
                    DrawValue(g, row, fonts, valueColor, right - ValueWidth(g, row, fonts), baseline);
                }
                y += RowHeight;
            }
            if (content.Footer.Count == 0) return;
            y += RowGap + FootMargin;
            int rule = BarPainter.Round(y * s);
            BarPainter.FillRect(g, style.Separator, new Rectangle(BarPainter.Round(left), rule, Math.Max(1, BarPainter.Round(right) - BarPainter.Round(left)), (int)BarPainter.Line(scale)));
            y += FootRule + FootPadding;
            for (int i = 0; i < content.Footer.Count; i++)
            {
                if (i > 0) y += RowGap;
                string line = content.Footer[i];
                BarPainter.DrawAtBaseline(g, line, fonts.Foot(line), theme.Muted, left, (y + FootBaseline) * s);
                y += FootLine;
            }
        }

        // 값 칸(6.4, 11.1): 흐림 값(`정보 없음`·`초기화됨 …`, 영어 `no data` 등)은 문구라 문구 글꼴 하나로 그린다
        // (한글이 있으면 맑은 고딕, 없으면 Segoe UI). 나머지 값은 Consolas이고, 한글이 섞이면(`12/18(금) 오전 9:00`) 한글 묶음만 맑은 고딕이다.
        internal static List<KeyValuePair<string, FontRole>> ValueRuns(string text, bool muted)
        {
            text = text ?? "";
            var runs = new List<KeyValuePair<string, FontRole>>();
            if (muted)
            {
                runs.Add(new KeyValuePair<string, FontRole>(text, FontSet.ContainsHangul(text) ? FontRole.Korean : FontRole.Latin));
                return runs;
            }
            if (!FontSet.ContainsHangul(text))
            {
                runs.Add(new KeyValuePair<string, FontRole>(text, FontRole.Mono));
                return runs;
            }
            foreach (TextRun run in FontSet.SplitRuns(text)) runs.Add(new KeyValuePair<string, FontRole>(run.Text, run.IsHangul ? FontRole.Korean : FontRole.Mono));
            return runs;
        }

        private static float ValueWidth(Graphics g, TipRow row, TipFonts fonts)
        {
            float width = 0;
            foreach (KeyValuePair<string, FontRole> run in ValueRuns(row.Value, row.ValueMuted)) width += BarPainter.Measure(g, run.Key, fonts.For(run.Value));
            return width;
        }

        private static void DrawValue(Graphics g, TipRow row, TipFonts fonts, Color color, float x, float baseline)
        {
            foreach (KeyValuePair<string, FontRole> run in ValueRuns(row.Value, row.ValueMuted)) x += BarPainter.DrawAtBaseline(g, run.Key, fonts.For(run.Value), color, x, baseline);
        }

        // 카드에 쓰는 글꼴(11.1, 모두 굵기 400). 호출한 쪽이 Dispose한다.
        private sealed class TipFonts : IDisposable
        {
            public readonly Font Mono;
            public readonly Font Korean;
            public readonly Font Latin;
            public readonly Font FootKorean;
            public readonly Font FootLatin;

            public TipFonts(double scale)
            {
                FontSet set = FontSet.Current;
                float s = (float)scale;
                Mono = set.Create(FontRole.Mono, TextSize * s, 400);
                Korean = set.Create(FontRole.Korean, TextSize * s, 400);
                Latin = set.Create(FontRole.Latin, TextSize * s, 400);
                FootKorean = set.Create(FontRole.Korean, FootSize * s, 400);
                FootLatin = set.Create(FontRole.Latin, FootSize * s, 400);
            }

            public Font For(FontRole role)
            {
                return role == FontRole.Mono ? Mono : role == FontRole.Korean ? Korean : Latin;
            }

            public Font Text(string text)
            {
                return FontSet.ContainsHangul(text) ? Korean : Latin;
            }

            public Font Foot(string text)
            {
                return FontSet.ContainsHangul(text) ? FootKorean : FootLatin;
            }

            public void Dispose()
            {
                Mono.Dispose();
                Korean.Dispose();
                Latin.Dispose();
                FootKorean.Dispose();
                FootLatin.Dispose();
            }
        }
    }

    // 툴팁을 띄울 자리와 내용. TaskbarHost가 마우스가 올라온 미니 창에서 만든다. 사각형은 화면 좌표다.
    internal sealed class TipTarget
    {
        public TooltipContent Content;
        public BarTheme Theme;
        public double Scale;      // 그 작업표시줄의 DPI 배율
        public PxRect Anchor;     // 미니 창
        public PxRect Taskbar;
        public PxRect Monitor;
        public PxRect Work;
    }

    // 툴팁 흐름이 창·타이머에 시키는 일(10단계 Step 2, 전체 검토 F3). TooltipCard가 실제로 하고, 테스트는 가짜로 순서를 본다.
    internal interface ITooltipSurface
    {
        void StartDelay();         // 더블클릭 시간 뒤에 TooltipFlow.DelayElapsed를 부른다
        void StopDelay();
        bool Show(object bar);     // 그 미니 창 위에 띄운다. 띄우지 못하면 false(그리기에 실패했으면 창은 이미 숨어 있음)
        void Hide();
    }

    // 6.4 툴팁을 띄우고 닫는 판단(순수 로직, D4 결정). UI 스레드에서만 쓴다.
    // - 마우스가 올라오고 더블클릭 시간(Windows 기본 툴팁과 같은 지연) 뒤에 뜬다. 저절로 사라지지 않는다.
    // - 벗어나거나 누르면 닫는다. 누른 뒤에는 벗어났다 다시 올라올 때까지 띄우지 않는다.
    // - Blocked(메뉴·대화상자·패널이 떠 있음)이면 띄우지 않는다.
    internal sealed class TooltipFlow
    {
        private readonly ITooltipSurface surface;
        private object hovered;     // 마우스가 올라와 있는 미니 창
        private object shownFor;    // 툴팁이 떠 있는 미니 창
        private bool dismissed;
        private bool blocked;

        public TooltipFlow(ITooltipSurface surface)
        {
            this.surface = surface;
        }

        public object ShownFor
        {
            get { return shownFor; }
        }

        public bool Blocked
        {
            get { return blocked; }
            set
            {
                blocked = value;
                if (!value) return;
                surface.StopDelay();
                Hide();
            }
        }

        public void DelayElapsed()
        {
            surface.StopDelay();
            if (hovered != null && !dismissed && !blocked) ShowFor(hovered);
        }

        public void Enter(object bar)
        {
            hovered = bar;
            dismissed = false;
            surface.StopDelay();
            if (blocked) return;
            surface.StartDelay();
        }

        public void Leave(object bar)
        {
            if (hovered == bar)
            {
                hovered = null;
                dismissed = false;
                surface.StopDelay();
            }
            if (shownFor == bar) Hide();
        }

        public void Press(object bar)
        {
            if (hovered == bar) dismissed = true;
            surface.StopDelay();
            Hide();
        }

        // 미니 창을 다시 놓았거나 값이 바뀌었을 때: 그 창에 떠 있으면 자리와 내용을 다시 맞춘다.
        public void Refresh(object bar)
        {
            if (shownFor == bar) ShowFor(bar);
        }

        // 미니 창을 없앨 때
        public void Forget(object bar)
        {
            if (hovered == bar)
            {
                hovered = null;
                surface.StopDelay();
            }
            if (shownFor == bar) Hide();
        }

        public void Hide()
        {
            surface.Hide();
            shownFor = null;
        }

        private void ShowFor(object bar)
        {
            shownFor = surface.Show(bar) ? bar : null;
        }
    }

    // 6.4 툴팁 창. 띄우고 닫는 판단은 TooltipFlow가 하고, 이 창은 자리 계산·그리기와 지연 타이머만 맡는다. UI 스레드에서만 쓴다.
    internal sealed class TooltipCard : ITooltipSurface, IDisposable
    {
        private readonly PopupWindow window;
        private readonly Func<BarWindow, TipTarget> locate;   // null을 돌려주면 띄우지 않는다(미니 창이 숨었거나 그릴 값이 없음)
        private readonly Timer delay = new Timer();
        private readonly TooltipFlow flow;
        private bool paintFailing;

        public TooltipCard(OwnerWindow owner, Func<BarWindow, TipTarget> locate)
        {
            this.locate = locate;
            window = new PopupWindow(owner, true);
            flow = new TooltipFlow(this);
            delay.Tick += delegate { flow.DelayElapsed(); };
        }

        public bool Visible
        {
            get { return window.Visible; }
        }

        public bool Blocked
        {
            get { return flow.Blocked; }
            set { flow.Blocked = value; }
        }

        public void Enter(BarWindow bar)
        {
            flow.Enter(bar);
        }

        public void Leave(BarWindow bar)
        {
            flow.Leave(bar);
        }

        public void Press(BarWindow bar)
        {
            flow.Press(bar);
        }

        public void Refresh(BarWindow bar)
        {
            flow.Refresh(bar);
        }

        public void Forget(BarWindow bar)
        {
            flow.Forget(bar);
        }

        public void Hide()
        {
            flow.Hide();
        }

        void ITooltipSurface.StartDelay()
        {
            delay.Interval = Math.Max(1, SystemInformation.DoubleClickTime);
            delay.Start();
        }

        void ITooltipSurface.StopDelay()
        {
            delay.Stop();
        }

        void ITooltipSurface.Hide()
        {
            window.Hide();
        }

        bool ITooltipSurface.Show(object bar)
        {
            return ShowFor((BarWindow)bar);
        }

        // 띄우지 못하면 false(그리기에 실패했으면 창은 이미 숨어 있음). TooltipFlow가 떠 있는 미니 창을 지운다.
        private bool ShowFor(BarWindow bar)
        {
            try
            {
                TipTarget target = locate(bar);
                if (target == null || target.Content == null || target.Theme == null)
                {
                    window.Hide();
                    return false;
                }
                // 툴팁은 모니터 배율 × 1.3으로 그리고, 작업표시줄과의 간격만 모니터 배율로 잰다(6장 앞 글자 크기 키움).
                double scale;
                PxRect place;
                PxRect rect = TooltipPainter.Place(target, out scale, out place);
                string key = target.Content.Key + "|" + (target.Theme.IsLight ? "light" : "dark") + "|" + scale.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                TooltipContent content = target.Content;
                BarTheme theme = target.Theme;
                if (!window.Show(rect, key, () => TooltipPainter.Paint(content, theme, scale)))
                {
                    // 레이어드 창 갱신 실패: 예전 그림이 보이지 않게 창은 이미 숨었다. 기록은 한 번만 쓴다.
                    if (!paintFailing) ErrorLog.Note("Tooltip.Paint", "UpdateLayeredWindow failed");
                    paintFailing = true;
                    return false;
                }
                paintFailing = false;
                return true;
            }
            catch (Exception ex)
            {
                // 그리기(GDI+·GetHbitmap)가 실패하면 툴팁만 닫는다. 기록은 실패가 시작될 때 한 번만 쓴다(TaskbarHost.Place와 같다).
                if (!paintFailing) ErrorLog.Write("Tooltip.Paint", ex);
                paintFailing = true;
                window.Hide();
                return false;
            }
        }

        public void Dispose()
        {
            delay.Stop();
            delay.Dispose();
            window.Dispose();
        }
    }
}
