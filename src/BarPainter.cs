using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace UsageBar
{
    // 설계서 6.1의 형태. 작은 것부터 둔다(Hidden < Narrow < Medium < Wide). 7.2.2에서 큰 단계로 돌아갈지 판단할 때 이 순서를 쓴다.
    public enum BarForm { Hidden, Narrow, Medium, Wide }

    // 6.3 알약 전체 색(배경·테두리). 두 한도 중 더 나쁜 단계를 따르고, 두 한도가 모두 값 없음·N/A일 때만 회색이다.
    public enum PillLevel { Gray, Normal, Danger, Limit }

    // 6.1 치수(100% DPI 기준 px). 실제 크기는 Scaled로 DPI 배율을 곱한다.
    public static class BarSizes
    {
        // 2026-12-22 글자 크기 키움(6장 앞): 넓음·보통·좁음 폭을 키운다. 낮은 작업표시줄의 보통만 예전 폭(122)이다.
        public const int WideWidth = 205;
        public const int MediumWidth = 146;
        public const int MediumLowWidth = 122;
        public const int NarrowWidth = 67;
        public const int WideLockExtra = 20;     // 자물쇠 13 + 간격 7
        public const int MediumLockExtra = 18;   // 자물쇠 12 + 간격 6
        public const int PillFullHeight = 34;
        public const int LowTaskbarHeight = 40;  // 작업표시줄이 이보다 낮으면 알약 = 작업표시줄 − 6(결정 10)
        public const int LowTaskbarInset = 6;
        public const int MinTaskbarHeight = 30;  // 7.2.2: 작업표시줄이 이보다 낮으면 숨김

        // 보통 작업표시줄(40px × 배율 이상)의 폭.
        public static int Width(BarForm form, bool locked)
        {
            return Width(form, locked, false);
        }

        // lowTaskbar: 작업표시줄이 40px × 배율보다 낮은지(IsLowTaskbar). 낮으면 보통만 예전 폭을 쓴다(6.1).
        public static int Width(BarForm form, bool locked, bool lowTaskbar)
        {
            switch (form)
            {
                case BarForm.Wide: return WideWidth + (locked ? WideLockExtra : 0);
                case BarForm.Medium: return (lowTaskbar ? MediumLowWidth : MediumWidth) + (locked ? MediumLockExtra : 0);
                case BarForm.Narrow: return NarrowWidth;   // 좁음에는 자물쇠가 없다(6.1)
                default: return 0;
            }
        }

        // 알약 높이(px). 작업표시줄 높이(px)가 40px × 배율보다 낮으면 작업표시줄 − 6px × 배율(6.1, 결정 10).
        public static int PillHeight(int taskbarHeight, double scale)
        {
            if (!IsLowTaskbar(taskbarHeight, scale)) return Scaled(PillFullHeight, scale);
            return Math.Max(1, taskbarHeight - Scaled(LowTaskbarInset, scale));
        }

        // 작업표시줄 높이(px)가 40px × 배율보다 낮은지. 알약을 줄이고(결정 10) 보통을 예전 크기로 그린다(6.1, 2026-12-22).
        public static bool IsLowTaskbar(int taskbarHeight, double scale)
        {
            return taskbarHeight < Scaled(LowTaskbarHeight, scale);
        }

        // 100% 기준 px에 배율을 곱해 반올림한다(0.5는 올림).
        public static int Scaled(int px, double scale)
        {
            return (int)Math.Round(px * scale, MidpointRounding.AwayFromZero);
        }

        // 7.2.2: 미니 창을 보이는 가장 낮은 작업표시줄 높이(px). 30px × 배율을 내린다(125% 37.5 → 37, 175% 52.5 → 52).
        // Windows 10 '작은 작업 표시줄 단추'의 125%·175% 실제 높이(37·38px, 52·53px)를 몰라 어느 쪽이어도 보이게 한다(2026-12-20 Nas 결정).
        // 1e-9는 부동소수 오차로 딱 떨어지는 값이 한 칸 내려가지 않게 한다.
        public static int MinTaskbarHeightAt(double scale)
        {
            return (int)Math.Floor(MinTaskbarHeight * scale + 1e-9);
        }
    }

    // 6.3 한 한도의 막대 그라데이션(왼쪽 → 오른쪽)과 라벨·강조 색.
    public sealed class LimitColors
    {
        public readonly Color BarStart;
        public readonly Color BarEnd;
        public readonly Color Accent;   // 라벨, 보통의 남은 시간, 좁음의 세로 막대(D2 결정), 자물쇠

        public LimitColors(int barStart, int barEnd, int accent)
        {
            BarStart = BarTheme.Rgb(barStart);
            BarEnd = BarTheme.Rgb(barEnd);
            Accent = BarTheme.Rgb(accent);
        }
    }

    // 6.3 색 표. 색 값은 설정이 아니라 상수다(9장).
    public sealed class BarTheme
    {
        public static readonly BarTheme Dark = new BarTheme(false);
        public static readonly BarTheme Light = new BarTheme(true);

        // 호버·패널 열림: 평소(파랑)는 시안 값, 다른 단계는 배경 알파에 0.08을 더한다(6.3, 유추).
        private const double HoverAdd = 0.08;

        public readonly bool IsLight;
        public readonly Color Text;          // 기본(사용률 숫자)
        public readonly Color Secondary;     // 보조(넓음의 남은 시간)
        public readonly Color Muted;         // 흐림(값 없음·N/A·추정값)
        public readonly Color DangerText;    // 위험일 때 사용률 숫자
        public readonly Color LimitText;     // 한도 도달일 때 사용률 숫자
        public readonly Color LimitTime;     // 한도 도달일 때 넓음의 5시간 남은 시간(다크만 연한 빨강, D2 결정)
        public readonly Color Track;         // 막대 바탕(빈 부분)
        public readonly Color NarrowTrack;   // 좁음의 세로 막대 바탕
        public readonly Color Divider;       // 넓음의 구분선
        public readonly LimitColors Five;    // 5시간 평소(파랑)
        public readonly LimitColors Seven;   // 7일 평소(초록)
        public readonly LimitColors Danger;  // 위험(호박)
        public readonly LimitColors Limit;   // 한도 도달(빨강)
        private readonly Color[] pillBackground;   // PillLevel 순서: Gray, Normal, Danger, Limit
        private readonly Color[] pillHover;
        private readonly Color[] pillBorder;

        private BarTheme(bool light)
        {
            IsLight = light;
            if (light)
            {
                Text = Rgb(0x1A1A1A);
                Secondary = Rgb(0x5C5C5C);
                Muted = Rgb(0x767676);
                DangerText = Rgb(0x9D5D00);
                LimitText = Rgb(0xC42B1C);
                LimitTime = Secondary;
                Track = Alpha(0.11, 0x000000);
                NarrowTrack = Alpha(0.12, 0x000000);
                Divider = Alpha(0.12, 0x000000);
                Five = new LimitColors(0x0067C0, 0x2B88D8, 0x0067C0);
                Seven = new LimitColors(0x107C10, 0x2D9C2D, 0x107C10);
                Danger = new LimitColors(0xC77E00, 0xF2B705, 0x9D5D00);
                Limit = new LimitColors(0xC42B1C, 0xE04B3D, 0xC42B1C);
                pillBackground = new[] { Alpha(0.04, 0x000000), Alpha(0.09, 0x0067C0), Alpha(0.85, 0xFFF4CE), Alpha(0.90, 0xFDE7E9) };
                pillHover = new[] { Alpha(0.04 + HoverAdd, 0x000000), Alpha(0.15, 0x0067C0), Alpha(0.85 + HoverAdd, 0xFFF4CE), Alpha(0.90 + HoverAdd, 0xFDE7E9) };
                pillBorder = new[] { Alpha(0.12, 0x000000), Alpha(0.25, 0x0067C0), Alpha(0.35, 0x9D5D00), Alpha(0.35, 0xC42B1C) };
            }
            else
            {
                Text = Rgb(0xFFFFFF);
                Secondary = Rgb(0xC5C5C5);
                Muted = Rgb(0x8A8A8A);
                DangerText = Rgb(0xFFE4A3);
                LimitText = Rgb(0xFFD1D1);
                LimitTime = Rgb(0xFFD1D1);
                Track = Alpha(0.14, 0xFFFFFF);
                NarrowTrack = Alpha(0.14, 0xFFFFFF);
                Divider = Alpha(0.14, 0xFFFFFF);
                Five = new LimitColors(0x0078D4, 0x60CDFF, 0x60CDFF);
                Seven = new LimitColors(0x3A9634, 0x6CCB5F, 0x6CCB5F);
                Danger = new LimitColors(0xD98A16, 0xF7B93E, 0xF7B93E);
                Limit = new LimitColors(0xD9383A, 0xFF6B6B, 0xFF6B6B);
                pillBackground = new[] { Alpha(0.06, 0xFFFFFF), Alpha(0.13, 0x60CDFF), Alpha(0.15, 0xF7B93E), Alpha(0.16, 0xFF6B6B) };
                pillHover = new[] { Alpha(0.06 + HoverAdd, 0xFFFFFF), Alpha(0.21, 0x60CDFF), Alpha(0.15 + HoverAdd, 0xF7B93E), Alpha(0.16 + HoverAdd, 0xFF6B6B) };
                pillBorder = new[] { Alpha(0.14, 0xFFFFFF), Alpha(0.30, 0x60CDFF), Alpha(0.45, 0xF7B93E), Alpha(0.48, 0xFF6B6B) };
            }
        }

        public static BarTheme For(bool light)
        {
            return light ? Light : Dark;
        }

        // 단계별 막대·강조 색. 값 없음·N/A·추정값은 막대를 채우지 않으므로 null이다(8장).
        public LimitColors ColorsFor(bool fiveHour, BarLevel level)
        {
            switch (level)
            {
                case BarLevel.Normal: return fiveHour ? Five : Seven;
                case BarLevel.Danger: return Danger;
                case BarLevel.Limit: return Limit;
                default: return null;
            }
        }

        // 라벨 5h·7d: 한도 색, 위험은 호박, 한도 도달은 빨강, 값 없음·N/A·추정값은 흐림(8장).
        public Color LabelColor(bool fiveHour, BarLevel level)
        {
            LimitColors colors = ColorsFor(fiveHour, level);
            return colors == null ? Muted : colors.Accent;
        }

        // 사용률 숫자(6.3 글자색). `--`·`N/A`·추정값 `0%`는 흐림.
        public Color PercentColor(BarLevel level)
        {
            switch (level)
            {
                case BarLevel.Normal: return Text;
                case BarLevel.Danger: return DangerText;
                case BarLevel.Limit: return LimitText;
                default: return Muted;
            }
        }

        // 넓음의 5시간 남은 시간: 보조 글자색, 한도 도달이면 LimitTime, 추정값의 `—`는 흐림(6.1, 8장).
        public Color WideTimeColor(BarLevel level)
        {
            switch (level)
            {
                case BarLevel.Normal:
                case BarLevel.Danger: return Secondary;
                case BarLevel.Limit: return LimitTime;
                default: return Muted;
            }
        }

        // 보통의 5시간 남은 시간: 한도 색(6.1).
        public Color MediumTimeColor(bool fiveHour, BarLevel level)
        {
            return LabelColor(fiveHour, level);
        }

        public Color PillBackground(PillLevel level, bool hover)
        {
            return (hover ? pillHover : pillBackground)[(int)level];
        }

        // 6.8 호버 전환의 중간 색. amount 0이면 보통, 1이면 호버 색이다(채널마다 섞는다. 두 색은 알파만 다르다).
        public Color PillBackground(PillLevel level, double amount)
        {
            if (amount <= 0) return PillBackground(level, false);
            if (amount >= 1) return PillBackground(level, true);
            Color a = pillBackground[(int)level], b = pillHover[(int)level];
            return Color.FromArgb(Mix(a.A, b.A, amount), Mix(a.R, b.R, amount), Mix(a.G, b.G, amount), Mix(a.B, b.B, amount));
        }

        private static int Mix(int a, int b, double amount)
        {
            return (int)Math.Round(a + (b - a) * amount, MidpointRounding.AwayFromZero);
        }

        public Color PillBorder(PillLevel level)
        {
            return pillBorder[(int)level];
        }

        internal static Color Rgb(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        // CSS rgba의 알파(0~1)를 0~255로 바꾼다(0.5는 올림).
        internal static Color Alpha(double alpha, int rgb)
        {
            int a = (int)Math.Round(alpha * 255, MidpointRounding.AwayFromZero);
            return Color.FromArgb(a, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }

    // 미니 창에 그릴 값(8장 상태표는 UsageFormatter.View가 정한다). Key가 같으면 그림이 같다(7.2.3 다시 그리지 않음).
    public sealed class BarModel
    {
        public WindowView Five;
        public WindowView Seven;
        public bool Stale;   // 8장: 갱신 후 staleMinutes 경과(값이 있을 때만) → 전체 50% 불투명

        public static BarModel From(UsageSnapshot snapshot, long now, int danger, int staleMinutes)
        {
            var model = new BarModel();
            model.Five = UsageFormatter.View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, danger);
            model.Seven = UsageFormatter.View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, danger);
            model.Stale = UsageFormatter.IsStale(snapshot, now, staleMinutes);
            return model;
        }

        // 6.3: 더 나쁜 단계(한도 도달 > 위험 > 평소). 두 한도가 모두 값 없음·N/A일 때만 회색이고,
        // 추정값(초기화 시각 경과)은 데이터가 있는 상태로 보고 평소로 친다(D2 결정).
        public PillLevel Pill
        {
            get
            {
                if (Five.Level == BarLevel.None && Seven.Level == BarLevel.None) return PillLevel.Gray;
                if (Five.Level == BarLevel.Limit || Seven.Level == BarLevel.Limit) return PillLevel.Limit;
                if (Five.Level == BarLevel.Danger || Seven.Level == BarLevel.Danger) return PillLevel.Danger;
                return PillLevel.Normal;
            }
        }

        // 6.1: 사용률 100%인 한도가 있으면 맨 왼쪽에 자물쇠를 두고 넓음·보통의 폭이 늘어난다.
        public bool Lock
        {
            get { return Five.Level == BarLevel.Limit || Seven.Level == BarLevel.Limit; }
        }

        public string Key
        {
            get { return Part(Five) + "|" + Part(Seven) + "|" + (Stale ? "stale" : "fresh"); }
        }

        private static string Part(WindowView view)
        {
            return view.Status + ";" + view.PercentText + ";" + view.Remaining + ";" + view.Level + ";"
                + view.BarFraction.ToString("R", CultureInfo.InvariantCulture);
        }
    }

    // 6.1 그리기. 32bpp ARGB 비트맵에 그려 BarWindow가 UpdateLayeredWindow로 올린다.
    // - 창 사각형 전체를 알파 1로 칠한다. 알파 0인 픽셀은 마우스 입력이 작업표시줄로 빠진다(6.1).
    // - 알약은 창 높이 안에서 세로 가운데에, 가로는 오른쪽에 맞춘다(창 오른쪽이 기준선 쪽이다, 7.2.2). 창 폭이 알약 폭과 같으면 꽉 찬다.
    // - 사각형(알약·막대·구분선) 가장자리는 정수 픽셀에 맞춰 또렷하게 그리고, 글자는 소수 위치에 AntiAlias로 그린다(ClearType은 투명 배경에서 번진다).
    // - 오래됨이면 내용만 50% 불투명으로 겹치고 알파 1 배경은 그대로 둔다(8장).
    public static class BarPainter
    {
        public const int BackgroundAlpha = 1;

        // 6.1 치수(100% 기준 px)
        private const float Border = 1f;
        private const float PillRadius = 7f;
        private const float WidePadding = 9f;
        private const float WideLock = 13f;
        private const float WideLockGap = 7f;
        private const float FiveColumn = 104f;
        private const float SevenColumn = 64f;
        private const float ColumnGap = 8f;        // 열과 구분선 사이
        private const float DividerHeight = 21f;
        private const float WideRow = 14f;         // 윗줄(글자 줄) 높이
        private const float WideBarGap = 3.5f;
        private const float WideBar = 4f;
        private const float LabelGap = 3.7f;       // 5h 라벨과 사용률 사이 공백(시안 실측)
        // 넓음 윗줄의 왼쪽 묶음과 오른쪽 글자 사이 최소 간격. 넓음의 넘침 확인에만 쓴다.
        // 시안 `.h-pill-top`의 gap: 넓음이 있는 13개 파일 중 11개가 5px, 한도 도달 `100`·`2_100_critical`만 4px(결정 14: 많은 쪽).
        private const float MinGap = 5f;
        private const float MediumPadding = 8f;
        private const float MediumLock = 12f;
        private const float MediumLockGap = 6f;
        private const float MediumGap = 5f;
        private const float MediumBar = 3.5f;
        private const float MediumRowGap = 3f;
        private const float NarrowPadding = 8f;
        private const float NarrowBarWidth = 4f;
        private const float NarrowBarGap = 2.5f;
        private const float NarrowBar = 20f;
        private const float NarrowTextGap = 6f;

        // 글자 크기(px). 굵기는 라벨·사용률 600, 남은 시간 500(11.1 FontSet 규칙으로 글꼴을 고른다).
        private const float LabelSize = 12f;
        private const float WidePercent = 14f;
        private const float WideTime = 12f;
        private const float NarrowPercent = 14f;

        // 보통의 치수 두 벌(6.1): 키운 값과 낮은 작업표시줄(40px × 배율 미만)의 예전 값.
        // 라벨 칸·막대 폭·두 줄 묶음 폭은 100% 기준 px, 묶음 폭 = 보통 폭 − 1 − 8 − 8 − 1.
        private sealed class MediumMetrics
        {
            public readonly float Label;       // 라벨 글자 크기
            public readonly float Percent;
            public readonly float Time;
            public readonly float Row;         // 줄 높이
            public readonly float LabelColumn; // 라벨 칸 폭(고정)
            public readonly float BarWidth;
            public readonly float Block;       // 두 줄 묶음 폭

            public MediumMetrics(float label, float percent, float time, float row, float labelColumn, float barWidth, float block)
            {
                Label = label;
                Percent = percent;
                Time = time;
                Row = row;
                LabelColumn = labelColumn;
                BarWidth = barWidth;
                Block = block;
            }
        }

        private static readonly MediumMetrics MediumLarge = new MediumMetrics(12f, 12.5f, 11.5f, 12.5f, 17f, 36f, 128f);   // 146 − 18
        private static readonly MediumMetrics MediumLow = new MediumMetrics(9.5f, 10f, 9f, 10f, 14f, 30f, 104f);         // 122 − 18

        private static MediumMetrics MediumFor(bool lowTaskbar)
        {
            return lowTaskbar ? MediumLow : MediumLarge;
        }
        private const float NotAvailableShrink = 0.5f;   // N/A는 사용률 글자보다 0.5px 작게(6.1, D2 결정)

        public static Bitmap Paint(BarForm form, BarModel model, BarTheme theme, double scale, int width, int height, bool hover)
        {
            return Paint(form, model, theme, scale, width, height, hover ? 1.0 : 0.0);
        }

        // hover: 호버 정도(0 보통 ~ 1 호버). 6.8 호버 전환의 중간 장면을 그린다.
        public static Bitmap Paint(BarForm form, BarModel model, BarTheme theme, double scale, int width, int height, double hover)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.FromArgb(BackgroundAlpha, 0, 0, 0));
                }
                if (form == BarForm.Hidden || model == null) return bitmap;
                using (var layer = new Bitmap(width, height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(layer))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        // 창 높이가 작업표시줄 높이다(7.2.2). 낮으면 보통을 예전 크기로 그린다(6.1).
                        bool low = BarSizes.IsLowTaskbar(height, scale);
                        Rectangle pill = PillRect(form, model, scale, width, height, low);
                        DrawPill(g, pill, model.Pill, theme, scale, hover);
                        if (form == BarForm.Wide) PaintWide(g, model, theme, scale, pill);
                        else if (form == BarForm.Medium) PaintMedium(g, model, theme, scale, pill, MediumFor(low));
                        else PaintNarrow(g, model, theme, scale, pill);
                    }
                    using (Graphics g = Graphics.FromImage(bitmap))
                    using (var attributes = new ImageAttributes())
                    {
                        if (model.Stale)
                        {
                            var matrix = new ColorMatrix();
                            matrix.Matrix33 = 0.5f;
                            attributes.SetColorMatrix(matrix);
                        }
                        g.DrawImage(layer, new Rectangle(0, 0, width, height), 0, 0, width, height, GraphicsUnit.Pixel, attributes);
                    }
                }
                return bitmap;
            }
            catch
            {
                // 돌려주지 못한 비트맵은 여기서 버린다. 부르는 쪽(TaskbarHost)은 예외만 받아 다음 배치 때 다시 그린다.
                bitmap.Dispose();
                throw;
            }
        }

        // 12.2·D2 확인용: 글자가 자기 칸을 넘는 폭(px, 배율 적용). 0 이하면 들어간다.
        // 넓음은 열 폭(104·64), 보통은 라벨 칸과 두 줄 묶음(키운 값 17·128, 낮은 작업표시줄 14·104), 좁음은 알약 안 여백 사이(49)를 칸으로 본다.
        public static float HorizontalOverflow(BarForm form, BarModel model, double scale)
        {
            return HorizontalOverflow(form, model, scale, false);
        }

        public static float HorizontalOverflow(BarForm form, BarModel model, double scale, bool lowTaskbar)
        {
            if (form == BarForm.Hidden || model == null) return 0;
            float s = (float)scale;
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                if (form == BarForm.Wide)
                {
                    using (var fonts = new TextFonts(LabelSize, WidePercent, WideTime, scale))
                    {
                        return Math.Max(WideNeed(g, model.Five, true, fonts, s) - FiveColumn * s, WideNeed(g, model.Seven, false, fonts, s) - SevenColumn * s);
                    }
                }
                if (form == BarForm.Medium)
                {
                    MediumMetrics m = MediumFor(lowTaskbar);
                    using (var fonts = new TextFonts(m.Label, m.Percent, m.Time, scale))
                    {
                        return Math.Max(MediumNeed(g, model.Five, true, fonts, m, s), MediumNeed(g, model.Seven, false, fonts, m, s));
                    }
                }
                using (var fonts = new TextFonts(LabelSize, NarrowPercent, NarrowPercent, scale))
                {
                    float need = (NarrowBarWidth * 2 + NarrowBarGap + NarrowTextGap) * s + Measure(g, model.Five.PercentText, fonts.PercentFor(model.Five));
                    return need - (BarSizes.NarrowWidth - 2 * (Border + NarrowPadding)) * s;
                }
            }
        }

        // 12.2·D2 확인용: 내용 높이가 알약 안쪽(테두리 제외)을 넘는 높이(px). 0 이하면 들어간다.
        public static float VerticalOverflow(BarForm form, double scale, int taskbarHeight)
        {
            float s = (float)scale;
            float inner = BarSizes.PillHeight(taskbarHeight, scale) - 2 * Border * s;
            float content;
            if (form == BarForm.Wide) content = (WideRow + WideBarGap + WideBar) * s;
            else if (form == BarForm.Medium) content = (MediumFor(BarSizes.IsLowTaskbar(taskbarHeight, scale)).Row * 2 + MediumRowGap) * s;
            else if (form == BarForm.Narrow) content = NarrowBar * s;
            else return 0;
            return content - inner;
        }

        private static Rectangle PillRect(BarForm form, BarModel model, double scale, int width, int height, bool lowTaskbar)
        {
            int w = BarSizes.Scaled(BarSizes.Width(form, model.Lock, lowTaskbar), scale);
            int h = Math.Min(height, BarSizes.PillHeight(height, scale));
            return new Rectangle(width - w, (height - h) / 2, w, h);
        }

        // 알약 배경을 칠하고 테두리를 안쪽으로 그린다(CSS처럼 배경이 테두리 아래까지 깔린다).
        private static void DrawPill(Graphics g, Rectangle pill, PillLevel level, BarTheme theme, double scale, double hover)
        {
            float radius = (float)(PillRadius * scale);
            using (GraphicsPath path = Rounded(pill, radius))
            using (var brush = new SolidBrush(theme.PillBackground(level, hover)))
            {
                g.FillPath(brush, path);
            }
            float line = Line(scale);
            var edge = new RectangleF(pill.X + line / 2f, pill.Y + line / 2f, pill.Width - line, pill.Height - line);
            using (GraphicsPath path = Rounded(edge, radius - line / 2f))
            using (var pen = new Pen(theme.PillBorder(level), line))
            {
                g.DrawPath(pen, path);
            }
        }

        // 넓음: [자물쇠 13 + 7] 5h 열 104 | 8 구분선 8 | 7d 열 64. 열은 윗줄 14 + 3.5 + 막대 4 = 21.5를 세로 가운데에.
        private static void PaintWide(Graphics g, BarModel model, BarTheme theme, double scale, Rectangle pill)
        {
            float s = (float)scale;
            float x = pill.X + (Border + WidePadding) * s;
            float centerY = pill.Y + pill.Height / 2f;
            if (model.Lock)
            {
                DrawLock(g, theme.Limit.Accent, x, centerY, WideLock * s);
                x += (WideLock + WideLockGap) * s;
            }
            float top = centerY - (WideRow + WideBarGap + WideBar) * s / 2f;
            using (var fonts = new TextFonts(LabelSize, WidePercent, WideTime, scale))
            {
                // 윗줄은 사용률 글자(14px)의 글자 칸을 줄 가운데에 두고, 라벨·남은 시간을 같은 기준선에 맞춘다(시안 align-items: baseline).
                float baseline = top + (WideRow * s - Cell(fonts.Percent)) / 2f + Ascent(fonts.Percent);
                WideColumn(g, model.Five, true, theme, fonts, x, FiveColumn * s, top, baseline, s);
                float dividerX = x + (FiveColumn + ColumnGap) * s;
                FillRect(g, theme.Divider, new Rectangle(Round(dividerX), Round(centerY - DividerHeight * s / 2f), (int)Line(scale), Math.Max(1, Round(DividerHeight * s))));
                WideColumn(g, model.Seven, false, theme, fonts, dividerX + (Border + ColumnGap) * s, SevenColumn * s, top, baseline, s);
            }
        }

        // 5h 열: 왼쪽 `5h 68%`, 오른쪽 끝 남은 시간. 7d 열: 왼쪽 `7d`, 오른쪽 끝 사용률. 아래 막대는 열 폭 전체.
        // 남은 시간이 없는 5h(값 없음·N/A)는 7d처럼 값을 오른쪽 끝에 둔다(시안 3_1·4_n_a).
        private static void WideColumn(Graphics g, WindowView view, bool five, BarTheme theme, TextFonts fonts, float x, float width, float top, float baseline, float s)
        {
            float labelWidth = DrawAtBaseline(g, view.Label, fonts.Label, theme.LabelColor(five, view.Level), x, baseline);
            Font percentFont = fonts.PercentFor(view);
            Color percentColor = theme.PercentColor(view.Level);
            if (five && view.Remaining != null)
            {
                DrawAtBaseline(g, view.PercentText, percentFont, percentColor, x + labelWidth + LabelGap * s, baseline);
                float timeWidth = Measure(g, view.Remaining, fonts.Time);
                DrawAtBaseline(g, view.Remaining, fonts.Time, theme.WideTimeColor(view.Level), x + width - timeWidth, baseline);
            }
            else
            {
                float percentWidth = Measure(g, view.PercentText, percentFont);
                DrawAtBaseline(g, view.PercentText, percentFont, percentColor, x + width - percentWidth, baseline);
            }
            DrawHorizontalBar(g, view, five, theme, BarRect(x, top + (WideRow + WideBarGap) * s, width, WideBar * s));
        }

        private static float WideNeed(Graphics g, WindowView view, bool five, TextFonts fonts, float s)
        {
            float label = Measure(g, view.Label, fonts.Label);
            float percent = Measure(g, view.PercentText, fonts.PercentFor(view));
            if (five && view.Remaining != null) return label + LabelGap * s + percent + MinGap * s + Measure(g, view.Remaining, fonts.Time);
            return label + MinGap * s + percent;
        }

        // 보통: [자물쇠 12 + 6] 두 줄(줄 높이 12.5, 낮은 작업표시줄 10, 사이 3)을 세로 가운데에.
        private static void PaintMedium(Graphics g, BarModel model, BarTheme theme, double scale, Rectangle pill, MediumMetrics m)
        {
            float s = (float)scale;
            float x = pill.X + (Border + MediumPadding) * s;
            float centerY = pill.Y + pill.Height / 2f;
            if (model.Lock)
            {
                DrawLock(g, theme.Limit.Accent, x, centerY, MediumLock * s);
                x += (MediumLock + MediumLockGap) * s;
            }
            float top = centerY - (m.Row * 2 + MediumRowGap) * s / 2f;
            using (var fonts = new TextFonts(m.Label, m.Percent, m.Time, scale))
            {
                PaintMediumRow(g, model.Five, true, theme, fonts, m, x, top, s);
                PaintMediumRow(g, model.Seven, false, theme, fonts, m, x, top + (m.Row + MediumRowGap) * s, s);
            }
        }

        // 한 줄: 라벨(칸 17) + 5 + 막대 36×3.5 + 5 + 사용률 + 5 + 남은 시간(5h 줄만). 낮은 작업표시줄은 칸 14·막대 30.
        // 줄 안에서 모두 세로 가운데(시안 align-items: center).
        private static void PaintMediumRow(Graphics g, WindowView view, bool five, BarTheme theme, TextFonts fonts, MediumMetrics m, float x, float top, float s)
        {
            float rowHeight = m.Row * s;
            DrawCentered(g, view.Label, fonts.Label, theme.LabelColor(five, view.Level), x, top, rowHeight);
            float barX = x + (m.LabelColumn + MediumGap) * s;
            DrawHorizontalBar(g, view, five, theme, BarRect(barX, top + (m.Row - MediumBar) * s / 2f, m.BarWidth * s, MediumBar * s));
            float percentX = barX + (m.BarWidth + MediumGap) * s;
            float percentWidth = DrawCentered(g, view.PercentText, fonts.PercentFor(view), theme.PercentColor(view.Level), percentX, top, rowHeight);
            if (five && view.Remaining != null)
            {
                DrawCentered(g, view.Remaining, fonts.Time, theme.MediumTimeColor(five, view.Level), percentX + percentWidth + MediumGap * s, top, rowHeight);
            }
        }

        private static float MediumNeed(Graphics g, WindowView view, bool five, TextFonts fonts, MediumMetrics m, float s)
        {
            float row = (m.LabelColumn + MediumGap + m.BarWidth + MediumGap) * s + Measure(g, view.PercentText, fonts.PercentFor(view));
            if (five && view.Remaining != null) row += MediumGap * s + Measure(g, view.Remaining, fonts.Time);
            return Math.Max(Measure(g, view.Label, fonts.Label) - m.LabelColumn * s, row - m.Block * s);
        }

        // 좁음: 세로 막대 두 개(4×20, 사이 2.5, 아래부터 채움, 라벨·강조 색 단색) + 6 + 5h 사용률.
        private static void PaintNarrow(Graphics g, BarModel model, BarTheme theme, double scale, Rectangle pill)
        {
            float s = (float)scale;
            float x = pill.X + (Border + NarrowPadding) * s;
            float top = pill.Y + pill.Height / 2f - NarrowBar * s / 2f;
            DrawVerticalBar(g, model.Five, true, theme, BarRect(x, top, NarrowBarWidth * s, NarrowBar * s));
            DrawVerticalBar(g, model.Seven, false, theme, BarRect(x + (NarrowBarWidth + NarrowBarGap) * s, top, NarrowBarWidth * s, NarrowBar * s));
            using (var fonts = new TextFonts(LabelSize, NarrowPercent, NarrowPercent, scale))
            {
                float textX = x + (NarrowBarWidth * 2 + NarrowBarGap + NarrowTextGap) * s;
                DrawCentered(g, model.Five.PercentText, fonts.PercentFor(model.Five), theme.PercentColor(model.Five.Level), textX, pill.Y, pill.Height);
            }
        }

        private static void DrawHorizontalBar(Graphics g, WindowView view, bool five, BarTheme theme, Rectangle track)
        {
            DrawBar(g, theme.Track, view.HasFill ? theme.ColorsFor(five, view.Level) : null, view.BarFraction, track);
        }

        // 가로 막대: 바탕을 끝이 둥근 막대로 칠하고, 사용률만큼 왼쪽부터 6.3 그라데이션으로 채운다(그라데이션은 채운 부분 폭에 걸친다).
        // colors가 null이면(값 없음·N/A·추정값) 바탕만 칠한다. 패널 사용량 카드도 쓴다(6.7).
        internal static void DrawBar(Graphics g, Color trackColor, LimitColors colors, double fraction, Rectangle track)
        {
            FillPath(g, trackColor, Rounded(track, Math.Min(track.Width, track.Height) / 2f));
            if (colors == null) return;
            float fill = (float)(track.Width * fraction);
            if (fill < 0.01f) return;
            using (GraphicsPath path = HorizontalFill(track, fill))
            using (var brush = new LinearGradientBrush(new PointF(track.X, 0), new PointF(track.X + fill, 0), colors.BarStart, colors.BarEnd))
            {
                brush.WrapMode = WrapMode.TileFlipX;
                g.FillPath(brush, path);
            }
        }

        // 세로 막대(좁음): 아래부터 사용률만큼 라벨·강조 색 단색으로 채운다(D2 결정).
        private static void DrawVerticalBar(Graphics g, WindowView view, bool five, BarTheme theme, Rectangle track)
        {
            FillPath(g, theme.NarrowTrack, Rounded(track, Math.Min(track.Width, track.Height) / 2f));
            if (!view.HasFill) return;
            float fill = (float)(track.Height * view.BarFraction);
            if (fill < 0.01f) return;
            FillPath(g, theme.ColorsFor(five, view.Level).Accent, VerticalFill(track, fill));
        }

        // 채운 부분 모양: 시안은 끝이 둥근 막대(채움)를 끝이 둥근 바탕 안에 잘라 넣는다(overflow: hidden).
        // 채움이 막대 두께보다 길면 끝이 둥근 막대 그대로이고, 짧으면 바탕의 둥근 끝 가운데 그 길이만큼을 쓴다.
        private static GraphicsPath HorizontalFill(Rectangle track, float fill)
        {
            float r = track.Height / 2f;
            var circle = new RectangleF(track.X, track.Y, track.Height, track.Height);
            var path = new GraphicsPath();
            if (fill >= track.Height)
            {
                path.Dispose();
                return Rounded(new RectangleF(track.X, track.Y, fill, track.Height), r);
            }
            if (fill > r)
            {
                path.AddArc(circle, 90, 180);
                path.AddLine(track.X + r, track.Y, track.X + fill, track.Y);
                path.AddLine(track.X + fill, track.Bottom, track.X + r, track.Bottom);
            }
            else
            {
                float half = (float)(Math.Acos((r - fill) / r) * 180 / Math.PI);
                path.AddArc(circle, 180 - half, 2 * half);
            }
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath VerticalFill(Rectangle track, float fill)
        {
            float r = track.Width / 2f;
            var circle = new RectangleF(track.X, track.Bottom - track.Width, track.Width, track.Width);
            var path = new GraphicsPath();
            if (fill >= track.Width)
            {
                path.Dispose();
                return Rounded(new RectangleF(track.X, track.Bottom - fill, track.Width, fill), r);
            }
            if (fill > r)
            {
                path.AddArc(circle, 0, 180);
                path.AddLine(track.X, track.Bottom - r, track.X, track.Bottom - fill);
                path.AddLine(track.Right, track.Bottom - fill, track.Right, track.Bottom - r);
            }
            else
            {
                float half = (float)(Math.Acos((r - fill) / r) * 180 / Math.PI);
                path.AddArc(circle, 90 - half, 2 * half);
            }
            path.CloseFigure();
            return path;
        }

        // 6.1 자물쇠: 시안 SVG(viewBox 24, 선 굵기 2.2)의 몸통 rect(3,11,18,11, rx 2)와 고리 path(M7 11 V7 a5 5 0 0 1 10 0 v4).
        // 패널 배지도 같은 모양이다(6.7).
        internal static void DrawLock(Graphics g, Color color, float x, float centerY, float size)
        {
            float k = size / 24f;
            float top = centerY - size / 2f;
            using (var pen = new Pen(color, 2.2f * k))
            {
                using (GraphicsPath body = Rounded(new RectangleF(x + 3 * k, top + 11 * k, 18 * k, 11 * k), 2 * k))
                {
                    g.DrawPath(pen, body);
                }
                using (var shackle = new GraphicsPath())
                {
                    shackle.AddLine(x + 7 * k, top + 11 * k, x + 7 * k, top + 7 * k);
                    shackle.AddArc(x + 7 * k, top + 2 * k, 10 * k, 10 * k, 180, 180);
                    shackle.AddLine(x + 17 * k, top + 7 * k, x + 17 * k, top + 11 * k);
                    g.DrawPath(pen, shackle);
                }
            }
        }

        // 막대 사각형: 가로 가장자리는 각각 반올림하고(이웃 열과 맞물리게), 세로는 위를 반올림한 뒤 두께를 반올림한다(줄마다 두께가 같게).
        internal static Rectangle BarRect(float x, float y, float width, float height)
        {
            int left = Round(x);
            int top = Round(y);
            return new Rectangle(left, top, Math.Max(1, Round(x + width) - left), Math.Max(1, Round(height)));
        }

        // 1px 선(테두리·구분선)은 배율을 곱해 내린다(최소 1px). 선이 번지지 않게 한다.
        internal static float Line(double scale)
        {
            return Math.Max(1, (int)Math.Floor(scale));
        }

        internal static int Round(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        // 글꼴 하나의 칸(ascent + descent)과 ascent(px).
        internal static float Cell(Font font)
        {
            FontFamily family = font.FontFamily;
            return font.Size * (family.GetCellAscent(font.Style) + family.GetCellDescent(font.Style)) / family.GetEmHeight(font.Style);
        }

        internal static float Ascent(Font font)
        {
            FontFamily family = font.FontFamily;
            return font.Size * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
        }

        private static StringFormat Format()
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return format;
        }

        internal static float Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using (StringFormat format = Format())
            {
                return g.MeasureString(text, font, 10000, format).Width;
            }
        }

        // 기준선에 맞춰 그린다(넓음의 윗줄). 그린 폭을 돌려준다.
        internal static float DrawAtBaseline(Graphics g, string text, Font font, Color color, float x, float baseline)
        {
            return Draw(g, text, font, color, x, baseline - Ascent(font));
        }

        // 글자 칸(ascent + descent)을 줄 높이 안에서 세로 가운데에 둔다(시안의 CSS line-height·align-items: center와 같은 방식).
        internal static float DrawCentered(Graphics g, string text, Font font, Color color, float x, float lineTop, float lineHeight)
        {
            return Draw(g, text, font, color, x, lineTop + (lineHeight - Cell(font)) / 2f);
        }

        private static float Draw(Graphics g, string text, Font font, Color color, float x, float y)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using (var brush = new SolidBrush(color))
            using (StringFormat format = Format())
            {
                g.DrawString(text, font, brush, x, y, format);
                return g.MeasureString(text, font, 10000, format).Width;
            }
        }

        internal static void FillRect(Graphics g, Color color, Rectangle rect)
        {
            using (var brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, rect);
            }
        }

        // path를 칠하고 버린다.
        internal static void FillPath(Graphics g, Color color, GraphicsPath path)
        {
            using (path)
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        internal static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            radius = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            if (radius <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // 한 형태에 쓰는 글꼴들(11.1). 라벨은 Segoe UI Variable 600, 사용률은 Consolas 600, 남은 시간은 Consolas 500.
        private sealed class TextFonts : IDisposable
        {
            public readonly Font Label;
            public readonly Font Percent;
            public readonly Font NotAvailable;
            public readonly Font Time;

            public TextFonts(float labelSize, float percentSize, float timeSize, double scale)
            {
                FontSet set = FontSet.Current;
                float s = (float)scale;
                Label = set.Create(FontRole.Latin, labelSize * s, 600);
                Percent = set.Create(FontRole.Mono, percentSize * s, 600);
                NotAvailable = set.Create(FontRole.Mono, (percentSize - NotAvailableShrink) * s, 600);
                Time = set.Create(FontRole.Mono, timeSize * s, 500);
            }

            public Font PercentFor(WindowView view)
            {
                return view.Status == WindowStatus.NotAvailable ? NotAvailable : Percent;
            }

            public void Dispose()
            {
                Label.Dispose();
                Percent.Dispose();
                NotAvailable.Dispose();
                Time.Dispose();
            }
        }
    }
}
