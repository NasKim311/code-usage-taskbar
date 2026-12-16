using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace UsageBar
{
    // 설계서 6.1의 형태. 작은 것부터 둔다(Hidden < E < B < A). 7.2.2에서 큰 단계로 돌아갈지 판단할 때 이 순서를 쓴다.
    public enum BarForm { Hidden, E, B, A }

    // 6.1 치수(100% DPI 기준 px). 실제 크기는 Scaled로 DPI 배율을 곱한다.
    public static class BarSizes
    {
        public const int WidthA = 104;
        public const int HeightA = 40;
        // B·E 폭(16장 1번, 2026-12-16 결정): 100%·125%·150%·175%에서 100% 값과 N/A가 잘리지 않는 폭(B 93, E 64) + 1px.
        public const int WidthB = 94;
        public const int HeightB = 13;
        public const int WidthE = 65;
        public const int HeightE = 26;

        public static int Width(BarForm form)
        {
            switch (form)
            {
                case BarForm.A: return WidthA;
                case BarForm.B: return WidthB;
                case BarForm.E: return WidthE;
                default: return 0;
            }
        }

        // 내용 높이. 작업표시줄 높이가 이보다 작으면 그 형태는 쓰지 않는다(6.1, 7.2.2).
        public static int Height(BarForm form)
        {
            switch (form)
            {
                case BarForm.A: return HeightA;
                case BarForm.B: return HeightB;
                case BarForm.E: return HeightE;
                default: return 0;
            }
        }

        // 100% 기준 px에 배율을 곱해 반올림한다(0.5는 올림).
        public static int Scaled(int px, double scale)
        {
            return (int)Math.Round(px * scale, MidpointRounding.AwayFromZero);
        }
    }

    // 6.1 글자색과 6.3 색 표. 색 값은 설정이 아니라 상수다(9장).
    public sealed class BarTheme
    {
        public static readonly BarTheme Dark = new BarTheme(false);
        public static readonly BarTheme Light = new BarTheme(true);

        public readonly bool IsLight;
        public readonly Color Text;     // 기본 글자: 다크는 흰색, 라이트는 검정(시안 값 #1B1B1B)
        public readonly Color Muted;    // 추정값(초기화 시각 경과) 회색
        public readonly Color Track;    // 막대 바탕(빈 부분)
        public readonly Color Normal;   // 50% 미만(경계는 config thresholds)
        public readonly Color Warn;     // 50% 이상 80% 미만
        public readonly Color Danger;   // 80% 이상

        private BarTheme(bool light)
        {
            IsLight = light;
            Text = light ? Rgb(0x1B1B1B) : Rgb(0xFFFFFF);
            Muted = light ? Rgb(0x6E7781) : Rgb(0x8B949E);
            Track = light ? Color.FromArgb(31, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);   // rgba(0,0,0,0.12), rgba(255,255,255,0.18)
            Normal = light ? Rgb(0x0969DA) : Rgb(0x58A6FF);
            Warn = light ? Rgb(0x9A6700) : Rgb(0xE3B341);
            Danger = light ? Rgb(0xCF222E) : Rgb(0xFF6A69);
        }

        public static BarTheme For(bool light)
        {
            return light ? Light : Dark;
        }

        // 막대 채움·B 사용률 글자 색. None(값 없음)은 기본 글자색, Muted(추정값)는 회색.
        public Color LevelColor(BarLevel level)
        {
            switch (level)
            {
                case BarLevel.Normal: return Normal;
                case BarLevel.Warn: return Warn;
                case BarLevel.Danger: return Danger;
                case BarLevel.Muted: return Muted;
                default: return Text;
            }
        }

        private static Color Rgb(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }

    // 미니 창에 그릴 값(8장 상태표는 UsageFormatter.View가 정한다). Key가 같으면 그림이 같다(7.2.3 다시 그리지 않음).
    public sealed class BarModel
    {
        public WindowView Five;
        public WindowView Seven;
        public bool Stale;   // 8장: 갱신 후 staleMinutes 경과(값이 있을 때만) → 전체 50% 불투명

        public static BarModel From(UsageSnapshot snapshot, long now, int warn, int danger, int staleMinutes)
        {
            var model = new BarModel();
            model.Five = UsageFormatter.View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, warn, danger);
            model.Seven = UsageFormatter.View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, warn, danger);
            model.Stale = UsageFormatter.IsStale(snapshot, now, staleMinutes);
            return model;
        }

        public string Key
        {
            get { return Part(Five) + "|" + Part(Seven) + "|" + (Stale ? "stale" : "fresh"); }
        }

        private static string Part(WindowView view)
        {
            return view.LineA + ";" + view.NumberText + ";" + view.Level + ";" + view.MutedText + ";"
                + view.BarFraction.ToString("R", CultureInfo.InvariantCulture);
        }
    }

    // 6.1 그리기. 시안마다 함수 하나(14장). 32bpp ARGB 비트맵에 그려 BarWindow(T4)가 UpdateLayeredWindow로 올린다.
    // - 창 사각형 전체를 알파 1로 칠한다. 알파 0인 픽셀은 마우스 입력이 작업표시줄로 빠진다(6.1).
    // - 글자는 AntiAlias(ClearType은 투명 배경에서 번진다). Segoe UI 숫자는 폭이 모두 같아(고정폭 숫자) 따로 맞추지 않는다(T0 실측).
    // - 오래됨이면 내용만 50% 불투명으로 겹치고 알파 1 배경은 그대로 둔다(8장).
    public static class BarPainter
    {
        public const string FontName = "Segoe UI";
        public const string SemiboldFontName = "Segoe UI Semibold";
        public const int LabelAlpha = 191;   // B의 5h·7d 라벨 75% 불투명(6.1)
        public const int BackgroundAlpha = 1;

        public static Bitmap Paint(BarForm form, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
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
                    if (form == BarForm.A) PaintA(g, model, theme, scale, width, height);
                    else if (form == BarForm.B) PaintB(g, model, theme, scale, width, height);
                    else PaintE(g, model, theme, scale, width, height);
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

        // 8장: 회색 글자는 추정값에만. 미연결·N/A·값 없음은 기본 글자색.
        public static Color LineColor(WindowView view, BarTheme theme)
        {
            return view.MutedText ? theme.Muted : theme.Text;
        }

        // B 사용률 글자: 정상은 단계 색, 추정값은 회색, 값 없음·N/A는 기본 글자색(8장).
        public static Color PercentColorB(WindowView view, BarTheme theme)
        {
            if (view.MutedText) return theme.Muted;
            return HasFill(view) ? theme.LevelColor(view.Level) : theme.Text;
        }

        // 막대를 채우는가: 정상 값만. 값 없음·N/A(None)와 추정값(Muted)은 막대를 비운다(8장).
        public static bool HasFill(WindowView view)
        {
            return view.Level == BarLevel.Normal || view.Level == BarLevel.Warn || view.Level == BarLevel.Danger;
        }

        // 그림 없이 내용 폭만 잰다(T1 Step 5에서 16장 1번 값을 정할 때 쓴다).
        public static float ContentWidthB(BarModel model, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewFont(FontName, 11, scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return WidthB(g, font, model, scale);
            }
        }

        public static float ContentWidthE(BarModel model, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewNumberFontE(scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return WidthE(g, font, model, scale);
            }
        }

        public static float TextWidth(string text, int px, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewFont(FontName, px, scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return Measure(g, text, font);
            }
        }

        // A: 두 줄 + 3px 막대. 줄1 0–13, 막대1 15–18, 줄2 22–35, 막대2 37–40(100% 기준). 내용 높이 40을 세로 가운데.
        // 폭은 창 폭(104 × 배율)을 꽉 채운다. 막대는 둥근 모서리 2px, 사용률만큼 왼쪽부터 채운다.
        private static void PaintA(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int top = (height - BarSizes.Scaled(BarSizes.HeightA, scale)) / 2;
            using (Font font = NewFont(FontName, 11, scale))
            {
                LineA(g, model.Five, font, theme, scale, width, top, 0, 15);
                LineA(g, model.Seven, font, theme, scale, width, top, 22, 37);
            }
        }

        private static void LineA(Graphics g, WindowView view, Font font, BarTheme theme, double scale, int width, int top, int lineY, int barY)
        {
            DrawText(g, view.LineA, font, LineColor(view, theme), 0, top + BarSizes.Scaled(lineY, scale), BarSizes.Scaled(13, scale));
            var track = new RectangleF(0, top + BarSizes.Scaled(barY, scale), width, Math.Max(1, BarSizes.Scaled(3, scale)));
            float radius = BarSizes.Scaled(2, scale);
            FillRounded(g, theme.Track, track, radius);
            if (!HasFill(view)) return;
            float fill = (float)Math.Round(width * Math.Max(0, Math.Min(1, view.BarFraction)));
            if (fill > 0) FillRounded(g, theme.LevelColor(view.Level), new RectangleF(track.X, track.Y, fill, track.Height), radius);
        }

        // B: 한 줄 `5h 81%  7d 59%`, 11px 보통 굵기. 라벨 75% 불투명, 사용률은 단계 색, 두 묶음 사이 8px.
        // 내용 높이 13을 세로 가운데, 가로는 오른쪽 맞춤(창 오른쪽이 기준선 쪽이다, 7.2.2).
        private static void PaintB(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int lineHeight = BarSizes.Scaled(BarSizes.HeightB, scale);
            int top = (height - lineHeight) / 2;
            using (Font font = NewFont(FontName, 11, scale))
            {
                float x = width - WidthB(g, font, model, scale);
                x = GroupB(g, model.Five, font, theme, x, top, lineHeight);
                x += BarSizes.Scaled(8, scale);
                GroupB(g, model.Seven, font, theme, x, top, lineHeight);
            }
        }

        private static float GroupB(Graphics g, WindowView view, Font font, BarTheme theme, float x, int top, int lineHeight)
        {
            string label = view.Label + " ";
            Color labelColor = Color.FromArgb(LabelAlpha, LineColor(view, theme));
            DrawText(g, label, font, labelColor, x, top, lineHeight);
            x += Measure(g, label, font);
            DrawText(g, view.PercentText, font, PercentColorB(view, theme), x, top, lineHeight);
            return x + Measure(g, view.PercentText, font);
        }

        private static float WidthB(Graphics g, Font font, BarModel model, double scale)
        {
            return Measure(g, model.Five.Label + " ", font) + Measure(g, model.Five.PercentText, font)
                + BarSizes.Scaled(8, scale)
                + Measure(g, model.Seven.Label + " ", font) + Measure(g, model.Seven.PercentText, font);
        }

        // E: 세로 막대 5×26(둥근 모서리 3, 아래부터 채움) + 숫자(Segoe UI 12px 굵게). 막대와 숫자 사이 4, 두 묶음 사이 8.
        // 내용 높이 26을 세로 가운데, 가로는 오른쪽 맞춤.
        private static void PaintE(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int barHeight = BarSizes.Scaled(BarSizes.HeightE, scale);
            int top = (height - barHeight) / 2;
            using (Font font = NewNumberFontE(scale))
            {
                float x = width - WidthE(g, font, model, scale);
                x = GroupE(g, model.Five, font, theme, scale, x, top, barHeight);
                x += BarSizes.Scaled(8, scale);
                GroupE(g, model.Seven, font, theme, scale, x, top, barHeight);
            }
        }

        private static float GroupE(Graphics g, WindowView view, Font font, BarTheme theme, double scale, float x, int top, int barHeight)
        {
            int barWidth = BarSizes.Scaled(5, scale);
            float radius = BarSizes.Scaled(3, scale);
            var track = new RectangleF((float)Math.Round(x), top, barWidth, barHeight);
            FillRounded(g, theme.Track, track, radius);
            if (HasFill(view))
            {
                float fill = (float)Math.Round(barHeight * Math.Max(0, Math.Min(1, view.BarFraction)));
                if (fill > 0) FillRounded(g, theme.LevelColor(view.Level), new RectangleF(track.X, track.Bottom - fill, barWidth, fill), radius);
            }
            float textX = track.Right + BarSizes.Scaled(4, scale);
            DrawText(g, view.NumberText, font, LineColor(view, theme), textX, top, barHeight);
            return textX + Measure(g, view.NumberText, font);
        }

        private static float WidthE(Graphics g, Font font, BarModel model, double scale)
        {
            float group = BarSizes.Scaled(5, scale) + BarSizes.Scaled(4, scale);
            return group + Measure(g, model.Five.NumberText, font) + BarSizes.Scaled(8, scale) + group + Measure(g, model.Seven.NumberText, font);
        }

        private static Font NewFont(string name, int px, double scale)
        {
            return new Font(name, (float)(px * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        }

        // E 숫자: 6.1 "12px 굵게". 시안(font-weight 600)에 맞춰 Segoe UI Semibold, 없으면 Segoe UI 굵게.
        private static Font NewNumberFontE(double scale)
        {
            var font = new Font(SemiboldFontName, (float)(12 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
            if (font.Name == SemiboldFontName) return font;
            font.Dispose();
            return new Font(FontName, (float)(12 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        }

        private static StringFormat Format()
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return format;
        }

        private static float Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using (StringFormat format = Format())
            {
                return g.MeasureString(text, font, 10000, format).Width;
            }
        }

        // 글자 칸(ascent + descent)을 줄 높이 안에서 세로 가운데에 둔다(시안의 CSS line-height와 같은 방식).
        private static void DrawText(Graphics g, string text, Font font, Color color, float x, float lineTop, float lineHeight)
        {
            if (string.IsNullOrEmpty(text)) return;
            FontFamily family = font.FontFamily;
            float em = family.GetEmHeight(font.Style);
            float cell = font.Size * (family.GetCellAscent(font.Style) + family.GetCellDescent(font.Style)) / em;
            using (var brush = new SolidBrush(color))
            using (StringFormat format = Format())
            {
                g.DrawString(text, font, brush, x, lineTop + (lineHeight - cell) / 2f, format);
            }
        }

        private static void FillRounded(Graphics g, Color color, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            radius = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            using (var brush = new SolidBrush(color))
            {
                if (radius <= 0)
                {
                    g.FillRectangle(brush, rect);
                    return;
                }
                using (var path = new GraphicsPath())
                {
                    float d = radius * 2;
                    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    g.FillPath(brush, path);
                }
            }
        }
    }
}
