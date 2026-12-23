using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace UsageBar
{
    // 색 한 묶음(배지·칩·띠). 쓰지 않는 칸은 Foreground와 같거나 투명이다.
    public sealed class PanelSwatch
    {
        public readonly Color Background;
        public readonly Color Border;
        public readonly Color Foreground;   // 배지 아이콘, 칩 글자·점, 띠 글자(한도 도달은 설명)
        public readonly Color Title;        // 한도 도달 띠 제목
        public readonly Color Icon;         // 띠 아이콘
        public readonly int Weight;         // 칩 글자 굵기

        public PanelSwatch(Color background, Color border, Color foreground, Color title, Color icon, int weight)
        {
            Background = background;
            Border = border;
            Foreground = foreground;
            Title = title;
            Icon = icon;
            Weight = weight;
        }
    }

    // 6.7 패널 색. 색 값은 설정이 아니라 상수다(9장). 값 색은 6.3 BarTheme을 쓴다.
    public static class PanelColors
    {
        private static readonly PopupStyle[] DarkFrames = Frames(false);
        private static readonly PopupStyle[] LightFrames = Frames(true);

        // 틀: 배경·테두리·모서리 12·그림자. 위험은 호박, 한도 도달은 빨강 테두리다.
        public static PopupStyle Frame(PanelState state, bool light)
        {
            PopupStyle[] frames = light ? LightFrames : DarkFrames;
            return state == PanelState.Danger ? frames[1] : state == PanelState.Limit ? frames[2] : frames[0];
        }

        private static PopupStyle[] Frames(bool light)
        {
            Color background = light ? BarTheme.Alpha(0.94, 0xFAFAFA) : BarTheme.Alpha(0.92, 0x202020);
            Color shadow = light ? BarTheme.Alpha(0.14, 0x000000) : BarTheme.Alpha(0.55, 0x000000);
            float shadowY = light ? 16 : 20;
            float shadowBlur = light ? 40 : 44;
            Color amber = light ? BarTheme.Alpha(0.25, 0x9D5D00) : BarTheme.Alpha(0.28, 0xF7B93E);
            Color red = light ? BarTheme.Alpha(0.28, 0xC42B1C) : BarTheme.Alpha(0.34, 0xFF6B6B);
            Color border = Border(light);
            return new[]
            {
                new PopupStyle(background, border, border, 12, shadowY, shadowBlur, shadow),
                new PopupStyle(background, amber, border, 12, shadowY, shadowBlur, shadow),
                new PopupStyle(background, red, border, 12, shadowY, shadowBlur, shadow),
            };
        }

        // 패널 테두리 색(상태 색이 아닌 기본). 사용량 카드·정보 칸·안내 띠 테두리와 아래 줄 위 선이 쓴다.
        public static Color Border(bool light)
        {
            return light ? BarTheme.Alpha(0.08, 0x000000) : BarTheme.Alpha(0.085, 0xFFFFFF);
        }

        public static Color Card(bool light)
        {
            return light ? BarTheme.Rgb(0xFFFFFF) : BarTheme.Alpha(0.78, 0x2C2C2C);
        }

        // 막대 바탕(6.3 패널 값)
        public static Color Track(bool light)
        {
            return light ? BarTheme.Alpha(0.08, 0x000000) : BarTheme.Alpha(0.09, 0xFFFFFF);
        }

        public static Color Footer(bool light)
        {
            return light ? BarTheme.Alpha(0.85, 0xF3F3F3) : BarTheme.Alpha(0.72, 0x181818);
        }

        public static Color GearHover(bool light)
        {
            return light ? BarTheme.Alpha(0.045, 0x000000) : BarTheme.Alpha(0.06, 0xFFFFFF);
        }

        public static PanelSwatch Badge(PanelTone tone, bool light)
        {
            switch (tone)
            {
                case PanelTone.Blue:
                    return light ? Swatch(BarTheme.Alpha(0.10, 0x0067C0), BarTheme.Alpha(0.22, 0x0067C0), 0x0067C0, 400)
                                 : Swatch(BarTheme.Alpha(0.12, 0x60CDFF), BarTheme.Alpha(0.26, 0x60CDFF), 0x60CDFF, 400);
                case PanelTone.Amber:
                    return light ? Swatch(BarTheme.Rgb(0xFFF4CE), BarTheme.Alpha(0.25, 0x9D5D00), 0x9D5D00, 400)
                                 : Swatch(BarTheme.Alpha(0.16, 0xF7B93E), BarTheme.Alpha(0.35, 0xF7B93E), 0xF7B93E, 400);
                case PanelTone.Red:
                    return light ? Swatch(BarTheme.Rgb(0xFDE7E9), BarTheme.Alpha(0.25, 0xC42B1C), 0xC42B1C, 400)
                                 : Swatch(BarTheme.Alpha(0.16, 0xFF6B6B), BarTheme.Alpha(0.38, 0xFF6B6B), 0xFF6B6B, 400);
                default:
                    return light ? Swatch(BarTheme.Alpha(0.04, 0x000000), BarTheme.Alpha(0.12, 0x000000), 0x5C5C5C, 400)
                                 : Swatch(BarTheme.Alpha(0.07, 0xFFFFFF), BarTheme.Alpha(0.14, 0xFFFFFF), 0xC5C5C5, 400);
            }
        }

        // 칩: 색 칩(파랑·호박·빨강) 600, 회색 칩 500. 파랑 칩만 테두리가 없다(D6 결정, 시안).
        public static PanelSwatch Chip(PanelTone tone, bool light)
        {
            switch (tone)
            {
                case PanelTone.Blue:
                    return light ? Swatch(BarTheme.Alpha(0.10, 0x0067C0), Color.Transparent, 0x0067C0, 600)
                                 : Swatch(BarTheme.Alpha(0.14, 0x60CDFF), Color.Transparent, 0x60CDFF, 600);
                case PanelTone.Amber:
                    return light ? Swatch(BarTheme.Rgb(0xFFF4CE), BarTheme.Alpha(0.25, 0x9D5D00), 0x9D5D00, 600)
                                 : Swatch(BarTheme.Alpha(0.16, 0xF7B93E), BarTheme.Alpha(0.32, 0xF7B93E), 0xF7B93E, 600);
                case PanelTone.Red:
                    return light ? Swatch(BarTheme.Rgb(0xFDE7E9), BarTheme.Alpha(0.25, 0xC42B1C), 0xC42B1C, 600)
                                 : Swatch(BarTheme.Alpha(0.16, 0xFF6B6B), BarTheme.Alpha(0.36, 0xFF6B6B), 0xFF6B6B, 600);
                default:
                    return light ? Swatch(BarTheme.Alpha(0.04, 0x000000), BarTheme.Alpha(0.12, 0x000000), 0x5C5C5C, 500)
                                 : Swatch(BarTheme.Alpha(0.08, 0xFFFFFF), BarTheme.Alpha(0.14, 0xFFFFFF), 0xC5C5C5, 500);
            }
        }

        // 경고 띠. 아이콘은 그 상태의 라벨·강조 색(6.3), 안내 띠 글자는 보조 글자색이다.
        public static PanelSwatch Band(PanelBandKind kind, bool light)
        {
            BarTheme theme = BarTheme.For(light);
            switch (kind)
            {
                case PanelBandKind.Danger:
                    return light
                        ? new PanelSwatch(BarTheme.Rgb(0xFFF4CE), BarTheme.Alpha(0.22, 0x9D5D00), BarTheme.Rgb(0x5E3800), BarTheme.Rgb(0x5E3800), theme.Danger.Accent, 400)
                        : new PanelSwatch(BarTheme.Alpha(0.11, 0xF7B93E), BarTheme.Alpha(0.28, 0xF7B93E), BarTheme.Rgb(0xFFE4A3), BarTheme.Rgb(0xFFE4A3), theme.Danger.Accent, 400);
                case PanelBandKind.Limit:
                    return light
                        ? new PanelSwatch(BarTheme.Rgb(0xFDE7E9), BarTheme.Alpha(0.24, 0xC42B1C), BarTheme.Rgb(0xA62B20), BarTheme.Rgb(0x8B1A10), theme.Limit.Accent, 400)
                        : new PanelSwatch(BarTheme.Alpha(0.12, 0xFF6B6B), BarTheme.Alpha(0.32, 0xFF6B6B), BarTheme.Rgb(0xF2A8A8), BarTheme.Rgb(0xFFD1D1), theme.Limit.Accent, 400);
                default:
                    return new PanelSwatch(light ? BarTheme.Alpha(0.03, 0x000000) : BarTheme.Alpha(0.04, 0xFFFFFF), Border(light), theme.Secondary, theme.Secondary, theme.Secondary, 400);
            }
        }

        // 사용량 카드 사용률: 평소 기본 글자색, 위험·한도 도달은 라벨·강조 색, 값 없음·N/A·추정값은 흐림(D6 결정).
        public static Color MeterValue(BarTheme theme, PanelMeter meter)
        {
            switch (meter.Level)
            {
                case BarLevel.Normal: return theme.Text;
                case BarLevel.Danger: return theme.Danger.Accent;
                case BarLevel.Limit: return theme.Limit.Accent;
                default: return theme.Muted;
            }
        }

        public static Color MeterName(BarTheme theme, PanelMeter meter)
        {
            return meter.NameMuted ? theme.Muted : theme.Secondary;
        }

        public static Color CellValue(BarTheme theme, PanelCell cell)
        {
            switch (cell.Color)
            {
                case PanelValueColor.Text: return theme.Text;
                case PanelValueColor.LimitText: return theme.LimitText;
                case PanelValueColor.Accent: return theme.LabelColor(cell.FiveHour, cell.Level);
                default: return theme.Muted;
            }
        }

        private static PanelSwatch Swatch(Color background, Color border, int foreground, int weight)
        {
            Color fg = BarTheme.Rgb(foreground);
            return new PanelSwatch(background, border, fg, fg, fg, weight);
        }
    }

    // 띠 글자 줄바꿈(D6 결정): 띄어쓰기에서 끊고, 한 낱말이 줄보다 길면 글자 단위로 끊는다.
    public static class PanelText
    {
        public static List<string> Wrap(string text, float width, Func<string, float> measure)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;
            string current = "";
            foreach (string word in text.Split(' '))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (measure(candidate) <= width)
                {
                    current = candidate;
                    continue;
                }
                if (current.Length > 0) lines.Add(current);
                current = word;
                // 낱말 하나가 줄보다 길면 들어가는 만큼씩 자른다(적어도 한 글자).
                while (current.Length > 1 && measure(current) > width)
                {
                    int take = current.Length - 1;
                    while (take > 1 && measure(current.Substring(0, take)) > width) take--;
                    lines.Add(current.Substring(0, take));
                    current = current.Substring(take);
                }
            }
            if (current.Length > 0) lines.Add(current);
            return lines;
        }
    }

    public sealed class PanelBandBox
    {
        public readonly PanelBand Band;
        public readonly List<string> Title = new List<string>();   // 한도 도달 띠 제목 줄
        public readonly List<string> Text = new List<string>();
        public float Top;          // 100% 기준
        public float Height;       // 100% 기준
        public Rectangle Rect;     // 카드 좌표(px, 정수 픽셀)

        public PanelBandBox(PanelBand band)
        {
            Band = band;
        }
    }

    // 패널 배치. 사각형은 카드 왼쪽 위가 (0, 0)인 px이고 가장자리는 정수 픽셀이다(6.1). Top 값은 100% 기준이다(글자는 소수 위치, 6.1).
    public sealed class PanelGeometry
    {
        public readonly double Scale;
        public Size Card;
        public Rectangle Header;
        public readonly List<PanelBandBox> Bands = new List<PanelBandBox>();
        public Rectangle Meters;
        public float MetersTop;
        public readonly List<Rectangle> Cells = new List<Rectangle>();
        public readonly List<float> CellLefts = new List<float>();   // 100% 기준
        public float CellsTop;
        public Rectangle Footer;
        public float FooterTop;
        public Rectangle Gear;

        public PanelGeometry(double scale)
        {
            Scale = scale;
        }

        public bool Contains(Point point)
        {
            return point.X >= 0 && point.Y >= 0 && point.X < Card.Width && point.Y < Card.Height;
        }

        public bool OverGear(Point point)
        {
            return Gear.Contains(point);
        }
    }

    // 글자 여유(px). 음수면 겹치거나 넘친다(테스트가 모든 상태·한영·배율에서 본다).
    public sealed class PanelFit
    {
        public float Header = float.MaxValue;   // 제목 묶음 오른쪽 ~ 칩 왼쪽
        public float Meters = float.MaxValue;   // 카드 이름 오른쪽 ~ 사용률 왼쪽
        public float Cells = float.MaxValue;    // 정보 칸 안쪽 폭 - 글자 폭
        public float Bands = float.MaxValue;    // 띠 글자 폭 - 줄 폭
        public float Footer = float.MaxValue;   // 아래 줄 글자 오른쪽 ~ 톱니 왼쪽
    }

    // 6.7 패널 그리기. 치수는 100% 기준 px이고 시안(option_2_11 등)을 headless Edge로 잰 값이다(D6).
    // 글꼴은 11.1: 숫자 값은 Consolas(한글 묶음만 맑은 고딕), 글자는 한글이 들면 맑은 고딕, 없으면 Segoe UI Variable.
    public static class PanelPainter
    {
        public const float Width = 404f;
        public const int Gap = 10;                   // 작업표시줄과 패널 사이(6.7)
        private const float Edge = 17f;              // 테두리 1 + 안쪽 여백 16
        private const float Inner = 370f;
        private const float Right = Edge + Inner;    // 387
        private const float Section = 12f;
        private const float HeaderHeight = 30f;
        private const float BadgeTop = 18f;          // 머리 안 세로 가운데
        private const float BadgeSize = 28f;
        private const float BadgeRadius = 7f;
        private const float TitleWithBadge = 54f;    // 17 + 28 + 9
        private const float TitleBaseline = 30f;     // 줄 상자 16, 기준선 +13(시안 실측)
        private const float SubtitleBaseline = 44f;  // 1px 아래 줄 상자 13, 기준선 +10(시안 실측)
        private const float ChipPadX = 9f;
        private const float ChipPadY = 3f;
        private const float ChipBox = 13f;           // 11px 글자 줄 상자(시안 실측)
        private const float ChipDot = 6f;
        private const float ChipDotGap = 5f;
        private const float ChipBaseline = 35.5f;    // 칩 글자 기준선(시안 실측, 테두리 유무와 상관없다)
        private const float HeaderMiddle = 32f;      // 머리 세로 가운데(칩 점)
        private const float BandRadius = 8f;
        private const float BandLine = 1.4f;         // 띠 줄 높이 = 글자 크기 × 1.4(D6 결정)
        private const float CardHeight = 88f;
        private const float CardRadius = 8f;
        private const float MeterTop = 13f;          // 테두리 1 + 여백 12
        private const float MeterStep = 36f;         // 머리줄 16 + 5 + 막대 5 + 줄 사이 10
        private const float MeterBaseline = 12f;     // 머리줄 상자 16 안의 기준선(시안 실측)
        private const float MeterLeft = 31f;         // 17 + 1 + 13
        private const float MeterRight = 373f;
        private const float BarOffset = 21f;         // 머리줄 16 + 5
        private const float BarHeight = 5f;
        private const float SuffixGap = 4f;
        private const float CellHeight = 49f;
        private const float CellGap = 6f;
        private const float CellRadius = 7f;
        private const float CellPad = 10f;           // 테두리 1 + 여백 9
        private const float CellNameBaseline = 19f;  // 1 + 8 + 기준선 10(시안 실측)
        private const float CellValueBaseline = 36f; // 1 + 8 + 13 + 2 + 기준선 12(시안 실측)
        private const float FooterGap = 16f;         // 안쪽 여백 아래
        private const float FooterHeight = 47f;      // 위 선 1 + 여백 9 + 28 + 9
        private const float FooterContent = 10f;     // 위 선 1 + 여백 9
        private const float FooterLeft = 15f;        // 1 + 14
        private const float GearLeft = 361f;         // 404 - 1 - 14 - 28
        private const float GearSize = 28f;
        private const float GearRadius = 5f;

        // 패널 자리(10단계 Step 3): 카드는 모니터 배율 × 1.3으로 배치하고, 작업표시줄 간격은 모니터 배율로만 잰다(6장 앞, 6.7).
        // 돌려주는 값은 카드 자리.
        internal static PxRect Place(PanelContent content, PopupAnchor at, out PanelGeometry geometry)
        {
            geometry = Arrange(content, PopupLayout.ZoomedScale(at.Scale));
            return PopupLayout.PlaceNearTaskbar(at.Anchor, at.Taskbar, at.Monitor, at.Work, geometry.Card.Width, geometry.Card.Height, Gap, at.Scale);
        }

        public static PanelGeometry Arrange(PanelContent content, double scale)
        {
            using (var fonts = new PanelFonts(scale))
            using (var probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return Arrange(g, content, fonts, scale);
            }
        }

        private static PanelGeometry Arrange(Graphics g, PanelContent content, PanelFonts fonts, double scale)
        {
            float s = (float)scale;
            var geometry = new PanelGeometry(scale);
            float y = Edge;
            geometry.Header = Snap(Edge, y, Inner, HeaderHeight, s);
            y += HeaderHeight;
            foreach (PanelBand band in content.Bands)
            {
                y += Section;
                var box = new PanelBandBox(band);
                float width = BandTextWidth(band.Kind) * s;
                if (band.Kind == PanelBandKind.Limit)
                {
                    box.Title.AddRange(PanelText.Wrap(band.Title, width, text => BarPainter.Measure(g, text, fonts.Text(text, 12f, 600))));
                    box.Text.AddRange(PanelText.Wrap(band.Text, width, text => BarPainter.Measure(g, text, fonts.Text(text, 11f, 400))));
                }
                else
                {
                    box.Text.AddRange(PanelText.Wrap(band.Text, width, text => BarPainter.Measure(g, text, fonts.Text(text, 11.5f, 400))));
                }
                box.Top = y;
                box.Height = BandHeight(band.Kind, box.Title.Count, box.Text.Count);
                box.Rect = Snap(Edge, y, Inner, box.Height, s);
                geometry.Bands.Add(box);
                y += box.Height;
            }
            y += Section;
            geometry.MetersTop = y;
            geometry.Meters = Snap(Edge, y, Inner, CardHeight, s);
            y += CardHeight;
            if (content.Cells.Count > 0)
            {
                y += Section;
                geometry.CellsTop = y;
                int count = content.Cells.Count;
                float width = (Inner - CellGap * (count - 1)) / count;
                for (int i = 0; i < count; i++)
                {
                    float left = Edge + i * (width + CellGap);
                    geometry.CellLefts.Add(left);
                    geometry.Cells.Add(Snap(left, y, width, CellHeight, s));
                }
                y += CellHeight;
            }
            y += FooterGap;
            geometry.FooterTop = y;
            int cardWidth = BarPainter.Round(Width * s);
            int cardHeight = BarPainter.Round((y + FooterHeight + 1) * s);
            geometry.Card = new Size(cardWidth, cardHeight);
            // 아래 줄은 카드 테두리 안쪽을 채운다(테두리 1px은 배율을 곱해 내린다, 6.1).
            int line = (int)BarPainter.Line(scale);
            int footerTop = BarPainter.Round(y * s);
            geometry.Footer = new Rectangle(line, footerTop, cardWidth - 2 * line, cardHeight - line - footerTop);
            geometry.Gear = Snap(GearLeft, y + FooterContent, GearSize, GearSize, s);
            return geometry;
        }

        private static float BandTextWidth(PanelBandKind kind)
        {
            switch (kind)
            {
                case PanelBandKind.Danger: return Inner - 2 * 12f - 15f - 8f;   // 테두리·여백 12, 아이콘 15, 간격 8
                case PanelBandKind.Limit: return Inner - 2 * 13f - 16f - 9f;    // 테두리·여백 13, 아이콘 16, 간격 9
                default: return Inner - 2 * 12f;
            }
        }

        // 띠 높이(100% 기준): 테두리 + 여백 + 줄들(줄 높이 = 글자 크기 × 1.4)
        private static float BandHeight(PanelBandKind kind, int titleLines, int textLines)
        {
            if (kind == PanelBandKind.Limit)
                return 2 * (1 + 10f) + Math.Max(1, titleLines) * 12f * BandLine + 2f + Math.Max(1, textLines) * 11f * BandLine;
            return 2 * (1 + 9f) + Math.Max(1, textLines) * 11.5f * BandLine;
        }

        private static Rectangle Snap(float x, float y, float width, float height, float s)
        {
            int left = BarPainter.Round(x * s);
            int top = BarPainter.Round(y * s);
            return new Rectangle(left, top, BarPainter.Round((x + width) * s) - left, BarPainter.Round((y + height) * s) - top);
        }

        public static PanelFit Fit(PanelContent content, double scale)
        {
            float s = (float)scale;
            var fit = new PanelFit();
            using (var fonts = new PanelFonts(scale))
            using (var probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                PanelGeometry geometry = Arrange(g, content, fonts, scale);
                float titleLeft = (content.Badge == PanelIcon.None ? Edge : TitleWithBadge) * s;
                float titleWidth = Math.Max(BarPainter.Measure(g, content.Title, fonts.Text(content.Title, 13.5f, 600)),
                    BarPainter.Measure(g, content.Subtitle, fonts.Text(content.Subtitle, 11f, 400)));
                fit.Header = ChipBounds(g, content, fonts, s).Left - (titleLeft + titleWidth);
                foreach (PanelMeter meter in new[] { content.Five, content.Seven })
                {
                    float nameRight = MeterLeft * s + BarPainter.Measure(g, meter.Name, fonts.Text(meter.Name, 12f, 500));
                    fit.Meters = Math.Min(fit.Meters, MeterRight * s - MeterValueWidth(g, meter, fonts, s) - nameRight);
                }
                for (int i = 0; i < content.Cells.Count; i++)
                {
                    PanelCell cell = content.Cells[i];
                    float inner = geometry.Cells[i].Width - 2 * CellPad * s;
                    float text = Math.Max(BarPainter.Measure(g, cell.Name, fonts.Text(cell.Name, 10.5f, 400)), ValueWidth(g, cell.Value, fonts, 12f));
                    fit.Cells = Math.Min(fit.Cells, inner - text);
                }
                foreach (PanelBandBox box in geometry.Bands)
                {
                    float width = BandTextWidth(box.Band.Kind) * s;
                    foreach (string line in box.Title) fit.Bands = Math.Min(fit.Bands, width - BarPainter.Measure(g, line, fonts.Text(line, 12f, 600)));
                    float size = box.Band.Kind == PanelBandKind.Limit ? 11f : 11.5f;
                    foreach (string line in box.Text) fit.Bands = Math.Min(fit.Bands, width - BarPainter.Measure(g, line, fonts.Text(line, size, 400)));
                }
                fit.Footer = geometry.Gear.Left - (FooterLeft * s + FooterWidth(g, content, fonts));
            }
            return fit;
        }

        // 그림자까지 담은 비트맵(PopupPainter, 그리기 표·테스트). 카드는 왼쪽 위에서 ShadowMargin만큼 떨어져 있다.
        public static Bitmap Paint(PanelContent content, PanelGeometry geometry, bool gearHover, bool light)
        {
            return Render(content, geometry, gearHover, light, true);
        }

        // 카드만 담은 비트맵(카드 크기). 패널 창은 그림자를 따로 그린다(ShadowedPopup, D6 검토 결정).
        public static Bitmap PaintCard(PanelContent content, PanelGeometry geometry, bool gearHover, bool light)
        {
            return Render(content, geometry, gearHover, light, false);
        }

        private static Bitmap Render(PanelContent content, PanelGeometry geometry, bool gearHover, bool light, bool withShadow)
        {
            PopupStyle style = PanelColors.Frame(content.State, light);
            double scale = geometry.Scale;
            using (var fonts = new PanelFonts(scale))
            {
                Action<Graphics> draw = g => DrawContent(g, content, geometry, gearHover, light, fonts);
                return withShadow ? PopupPainter.Paint(geometry.Card, style, scale, draw) : PopupPainter.PaintCard(geometry.Card, style, scale, draw);
            }
        }

        private static void DrawContent(Graphics g, PanelContent content, PanelGeometry geometry, bool gearHover, bool light, PanelFonts fonts)
        {
            float s = (float)geometry.Scale;
            float line = BarPainter.Line(geometry.Scale);
            BarTheme theme = BarTheme.For(light);
            DrawHeader(g, content, theme, light, fonts, s, line);
            foreach (PanelBandBox box in geometry.Bands) DrawBand(g, box, light, fonts, s, line);
            if (content.Dim)
            {
                // 오래됨: 사용량 카드를 55% 불투명으로(6.7, 미니 창 흐림과 같은 방식)
                using (var layer = new Bitmap(Math.Max(1, geometry.Card.Width), Math.Max(1, geometry.Card.Height), PixelFormat.Format32bppArgb))
                {
                    using (Graphics lg = Graphics.FromImage(layer))
                    {
                        lg.SmoothingMode = SmoothingMode.AntiAlias;
                        lg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        lg.TextRenderingHint = TextRenderingHint.AntiAlias;
                        DrawMeters(lg, content, geometry, theme, light, fonts, s, line);
                    }
                    var matrix = new ColorMatrix();
                    matrix.Matrix33 = 0.55f;
                    using (var attributes = new ImageAttributes())
                    {
                        attributes.SetColorMatrix(matrix);
                        g.DrawImage(layer, new Rectangle(0, 0, layer.Width, layer.Height), 0, 0, layer.Width, layer.Height, GraphicsUnit.Pixel, attributes);
                    }
                }
            }
            else
            {
                DrawMeters(g, content, geometry, theme, light, fonts, s, line);
            }
            for (int i = 0; i < content.Cells.Count; i++) DrawCell(g, content.Cells[i], geometry.Cells[i], geometry.CellLefts[i], geometry.CellsTop, theme, light, fonts, s, line);
            DrawFooter(g, content, geometry, gearHover, theme, light, fonts, s, line);
        }

        private static void DrawHeader(Graphics g, PanelContent content, BarTheme theme, bool light, PanelFonts fonts, float s, float line)
        {
            float titleLeft = Edge;
            if (content.Badge != PanelIcon.None)
            {
                PanelSwatch badge = PanelColors.Badge(content.BadgeTone, light);
                Rectangle rect = Snap(Edge, BadgeTop, BadgeSize, BadgeSize, s);
                Box(g, rect, BadgeRadius * s, badge.Background, badge.Border, line);
                PanelIcons.Badge(g, content.Badge, badge.Foreground, rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f, s);
                titleLeft = TitleWithBadge;
            }
            BarPainter.DrawAtBaseline(g, content.Title, fonts.Text(content.Title, 13.5f, 600), theme.Text, titleLeft * s, TitleBaseline * s);
            BarPainter.DrawAtBaseline(g, content.Subtitle, fonts.Text(content.Subtitle, 11f, 400), theme.Muted, titleLeft * s, SubtitleBaseline * s);
            PanelSwatch chip = PanelColors.Chip(content.ChipTone, light);
            RectangleF bounds = ChipBounds(g, content, fonts, s);
            Rectangle rectChip = Rectangle.FromLTRB(BarPainter.Round(bounds.Left), BarPainter.Round(bounds.Top), BarPainter.Round(bounds.Right), BarPainter.Round(bounds.Bottom));
            Box(g, rectChip, rectChip.Height / 2f, chip.Background, chip.Border, chip.Border.A > 0 ? line : 0);
            float border = chip.Border.A > 0 ? 1f : 0f;
            float dotX = rectChip.X + (border + ChipPadX) * s;
            using (var brush = new SolidBrush(chip.Foreground))
            {
                g.FillEllipse(brush, dotX, HeaderMiddle * s - ChipDot * s / 2f, ChipDot * s, ChipDot * s);
            }
            BarPainter.DrawAtBaseline(g, content.Chip, fonts.Text(content.Chip, 11f, chip.Weight), chip.Foreground, dotX + (ChipDot + ChipDotGap) * s, ChipBaseline * s);
        }

        // 칩 자리(px): 오른쪽 끝 387, 머리 안 세로 가운데. 테두리가 없는 칩(파랑)은 테두리만큼 작다.
        private static RectangleF ChipBounds(Graphics g, PanelContent content, PanelFonts fonts, float s)
        {
            PanelSwatch chip = PanelColors.Chip(content.ChipTone, false);
            float border = chip.Border.A > 0 ? 1f : 0f;
            float text = BarPainter.Measure(g, content.Chip, fonts.Text(content.Chip, 11f, chip.Weight));
            float width = (2 * (border + ChipPadX) + ChipDot + ChipDotGap) * s + text;
            float height = ChipBox + 2 * (ChipPadY + border);
            float top = Edge + (HeaderHeight - height) / 2f;
            return new RectangleF(Right * s - width, top * s, width, height * s);
        }

        private static void DrawBand(Graphics g, PanelBandBox box, bool light, PanelFonts fonts, float s, float line)
        {
            PanelSwatch swatch = PanelColors.Band(box.Band.Kind, light);
            Box(g, box.Rect, BandRadius * s, swatch.Background, swatch.Border, line);
            if (box.Band.Kind == PanelBandKind.Limit)
            {
                // 아이콘(원 + X 16px)은 위에 맞추고 1px 내린다(시안 align-items: flex-start, margin-top 1)
                PanelIcons.CircleX(g, swatch.Icon, (Edge + 13f) * s, (box.Top + 12f) * s, 16f * s);
                float lineTop = box.Top + 11f;
                foreach (string text in box.Title)
                {
                    BarPainter.DrawAtBaseline(g, text, fonts.Text(text, 12f, 600), swatch.Title, 55f * s, (lineTop + (12f * BandLine - 14f) / 2f + 11f) * s);
                    lineTop += 12f * BandLine;
                }
                lineTop += 2f;
                foreach (string text in box.Text)
                {
                    BarPainter.DrawAtBaseline(g, text, fonts.Text(text, 11f, 400), swatch.Foreground, 55f * s, (lineTop + (11f * BandLine - 13f) / 2f + 10f) * s);
                    lineTop += 11f * BandLine;
                }
                return;
            }
            float x = Edge + 12f;
            float top = box.Top + 10f;
            if (box.Band.Kind == PanelBandKind.Danger)
            {
                // 아이콘(원 + 느낌표 15px)은 글자 묶음과 세로 가운데(시안 align-items: center)
                float block = Math.Max(1, box.Text.Count) * 11.5f * BandLine;
                PanelIcons.CircleAlert(g, swatch.Icon, x * s, (top + (block - 15f) / 2f) * s, 15f * s, 10f);
                x += 15f + 8f;
            }
            foreach (string text in box.Text)
            {
                BarPainter.DrawAtBaseline(g, text, fonts.Text(text, 11.5f, 400), swatch.Foreground, x * s, (top + (11.5f * BandLine - 14f) / 2f + 11f) * s);
                top += 11.5f * BandLine;
            }
        }

        private static void DrawMeters(Graphics g, PanelContent content, PanelGeometry geometry, BarTheme theme, bool light, PanelFonts fonts, float s, float line)
        {
            Box(g, geometry.Meters, CardRadius * s, PanelColors.Card(light), PanelColors.Border(light), line);
            float head = geometry.MetersTop + MeterTop;
            foreach (PanelMeter meter in new[] { content.Five, content.Seven })
            {
                float baseline = (head + MeterBaseline) * s;
                BarPainter.DrawAtBaseline(g, meter.Name, fonts.Text(meter.Name, 12f, 500), PanelColors.MeterName(theme, meter), MeterLeft * s, baseline);
                float x = MeterRight * s - MeterValueWidth(g, meter, fonts, s);
                x += DrawValue(g, meter.Value, fonts, 12f, PanelColors.MeterValue(theme, meter), x, baseline);
                if (meter.Suffix != null) BarPainter.DrawAtBaseline(g, meter.Suffix, fonts.Text(meter.Suffix, 10.5f, 400), theme.Muted, x + SuffixGap * s, baseline);
                Rectangle track = BarPainter.BarRect(MeterLeft * s, (head + BarOffset) * s, (MeterRight - MeterLeft) * s, BarHeight * s);
                LimitColors colors = meter.Fraction > 0 ? theme.ColorsFor(meter.FiveHour, meter.Level) : null;
                BarPainter.DrawBar(g, PanelColors.Track(light), colors, meter.Fraction, track);
                head += MeterStep;
            }
        }

        private static float MeterValueWidth(Graphics g, PanelMeter meter, PanelFonts fonts, float s)
        {
            float width = ValueWidth(g, meter.Value, fonts, 12f);
            if (meter.Suffix != null) width += SuffixGap * s + BarPainter.Measure(g, meter.Suffix, fonts.Text(meter.Suffix, 10.5f, 400));
            return width;
        }

        private static void DrawCell(Graphics g, PanelCell cell, Rectangle rect, float left, float top, BarTheme theme, bool light, PanelFonts fonts, float s, float line)
        {
            Box(g, rect, CellRadius * s, PanelColors.Card(light), PanelColors.Border(light), line);
            float x = (left + CellPad) * s;
            BarPainter.DrawAtBaseline(g, cell.Name, fonts.Text(cell.Name, 10.5f, 400), theme.Muted, x, (top + CellNameBaseline) * s);
            DrawValue(g, cell.Value, fonts, 12f, PanelColors.CellValue(theme, cell), x, (top + CellValueBaseline) * s);
        }

        private static void DrawFooter(Graphics g, PanelContent content, PanelGeometry geometry, bool gearHover, BarTheme theme, bool light, PanelFonts fonts, float s, float line)
        {
            Size card = geometry.Card;
            float radius = Math.Max(0, 12f * s - line);
            using (GraphicsPath inner = BarPainter.Rounded(new RectangleF(line, line, card.Width - 2 * line, card.Height - 2 * line), radius))
            {
                GraphicsState saved = g.Save();   // g.Clip 게터는 매번 새 Region을 돌려주므로 Save/Restore로 되돌린다
                g.SetClip(inner, CombineMode.Intersect);
                BarPainter.FillRect(g, PanelColors.Footer(light), geometry.Footer);
                g.Restore(saved);
            }
            BarPainter.FillRect(g, PanelColors.Border(light), new Rectangle(geometry.Footer.X, geometry.Footer.Y, geometry.Footer.Width, (int)line));
            // 글자 줄은 28px 안에서 세로 가운데(값이 Consolas면 줄 상자 15·기준선 +12, 아니면 14·+11, 시안 실측)
            bool mono = content.FooterValue != null;
            float baseline = (geometry.FooterTop + FooterContent + (mono ? 18.5f : 18f)) * s;
            string label = content.FooterValue == null ? content.FooterLabel : content.FooterLabel + " ";
            float x = FooterLeft * s;
            x += BarPainter.DrawAtBaseline(g, label, fonts.Text(label, 11.5f, 400), content.FooterMuted ? theme.Muted : theme.Secondary, x, baseline);
            if (content.FooterValue != null) DrawValue(g, content.FooterValue, fonts, 11.5f, content.FooterMuted ? theme.Muted : theme.Text, x, baseline);
            if (gearHover) Box(g, geometry.Gear, GearRadius * s, PanelColors.GearHover(light), Color.Transparent, 0);
            PanelIcons.Gear(g, gearHover ? theme.Text : theme.Secondary, geometry.Gear.X + geometry.Gear.Width / 2f, geometry.Gear.Y + geometry.Gear.Height / 2f, 13f * s);
        }

        private static float FooterWidth(Graphics g, PanelContent content, PanelFonts fonts)
        {
            string label = content.FooterValue == null ? content.FooterLabel : content.FooterLabel + " ";
            float width = BarPainter.Measure(g, label, fonts.Text(label, 11.5f, 400));
            if (content.FooterValue != null) width += ValueWidth(g, content.FooterValue, fonts, 11.5f);
            return width;
        }

        // 숫자 값(Consolas 600, 한글 묶음만 맑은 고딕 굵게, 11.1). 그린 폭을 돌려준다.
        private static float DrawValue(Graphics g, string value, PanelFonts fonts, float size, Color color, float x, float baseline)
        {
            float start = x;
            foreach (KeyValuePair<string, FontRole> run in TooltipPainter.ValueRuns(value, false))
            {
                x += BarPainter.DrawAtBaseline(g, run.Key, fonts.Get(run.Value, size, 600), color, x, baseline);
            }
            return x - start;
        }

        private static float ValueWidth(Graphics g, string value, PanelFonts fonts, float size)
        {
            float width = 0;
            foreach (KeyValuePair<string, FontRole> run in TooltipPainter.ValueRuns(value, false)) width += BarPainter.Measure(g, run.Key, fonts.Get(run.Value, size, 600));
            return width;
        }

        // 둥근 상자: 배경은 상자 전체에, 테두리는 그 위에 겹친다(CSS background-clip: border-box, PopupPainter와 같다).
        private static void Box(Graphics g, RectangleF rect, float radius, Color fill, Color border, float line)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            if (fill.A > 0) BarPainter.FillPath(g, fill, BarPainter.Rounded(rect, radius));
            if (border.A == 0 || line <= 0) return;
            var inner = new RectangleF(rect.X + line, rect.Y + line, rect.Width - 2 * line, rect.Height - 2 * line);
            using (var ring = new GraphicsPath(FillMode.Alternate))
            {
                using (GraphicsPath outer = BarPainter.Rounded(rect, radius)) ring.AddPath(outer, false);
                if (inner.Width > 0 && inner.Height > 0)
                {
                    using (GraphicsPath hole = BarPainter.Rounded(inner, Math.Max(0, radius - line))) ring.AddPath(hole, false);
                }
                using (var brush = new SolidBrush(border))
                {
                    g.FillPath(brush, ring);
                }
            }
        }

        // 패널에 쓰는 글꼴(11.1). 크기·굵기별로 한 번 만들고 함께 해제한다.
        private sealed class PanelFonts : IDisposable
        {
            private readonly float scale;
            private readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(StringComparer.Ordinal);

            public PanelFonts(double scale)
            {
                this.scale = (float)scale;
            }

            public Font Get(FontRole role, float size, int weight)
            {
                string key = role + "|" + size.ToString("R", CultureInfo.InvariantCulture) + "|" + weight;
                Font font;
                if (!fonts.TryGetValue(key, out font))
                {
                    font = FontSet.Current.Create(role, size * scale, weight);
                    fonts[key] = font;
                }
                return font;
            }

            // 글자: 한글이 들면 맑은 고딕, 없으면 Segoe UI Variable
            public Font Text(string text, float size, int weight)
            {
                return Get(FontSet.ContainsHangul(text) ? FontRole.Korean : FontRole.Latin, size, weight);
            }

            public void Dispose()
            {
                foreach (Font font in fonts.Values) font.Dispose();
                fonts.Clear();
            }
        }
    }

    // 패널 아이콘(6.7 D6 결정). 시안 SVG(viewBox 24)를 원·선·호로 옮겨 그린다. 선 끝과 꺾임은 둥글다
    // (시안 SVG는 선 끝을 정하지 않아 느낌표 점이 보이지 않는다. 원 + 느낌표라 점을 그린다).
    internal static class PanelIcons
    {
        // 배지 아이콘. (cx, cy)는 배지 가운데(px).
        public static void Badge(Graphics g, PanelIcon icon, Color color, float cx, float cy, float s)
        {
            switch (icon)
            {
                case PanelIcon.Warning:
                {
                    float size = 15f * s;
                    Stroke(g, color, cx - size / 2f, cy - size / 2f, size, 2.2f, path =>
                    {
                        path.StartFigure();
                        path.AddLine(10.29f, 3.86f, 1.82f, 18f);
                        AddArc(path, new PointF(1.82f, 18f), new PointF(3.53f, 21f), 2f, false, false);
                        path.AddLine(3.53f, 21f, 20.47f, 21f);
                        AddArc(path, new PointF(20.47f, 21f), new PointF(22.18f, 18f), 2f, false, false);
                        path.AddLine(22.18f, 18f, 13.71f, 3.86f);
                        AddArc(path, new PointF(13.71f, 3.86f), new PointF(10.29f, 3.86f), 2f, false, false);
                        path.CloseFigure();
                        path.StartFigure();
                        path.AddLine(12f, 9f, 12f, 13f);
                    }, new PointF(12f, 17f));
                    return;
                }
                case PanelIcon.Lock:
                {
                    float size = 14f * s;
                    BarPainter.DrawLock(g, color, cx - size / 2f, cy, size);
                    return;
                }
                case PanelIcon.Alert:
                    CircleAlert(g, color, cx - 7f * s, cy - 7f * s, 14f * s, 9f);
                    return;
                case PanelIcon.Ban:
                {
                    float size = 14f * s;
                    Stroke(g, color, cx - size / 2f, cy - size / 2f, size, 2f, path =>
                    {
                        path.AddEllipse(2f, 2f, 20f, 20f);
                        path.StartFigure();
                        path.AddLine(4.93f, 4.93f, 19.07f, 19.07f);
                    });
                    return;
                }
                case PanelIcon.Refresh:
                {
                    float size = 14f * s;
                    Stroke(g, color, cx - size / 2f, cy - size / 2f, size, 2.2f, path =>
                    {
                        path.StartFigure();
                        AddArc(path, new PointF(21f, 12f), new PointF(18.36f, 5.64f), 9f, true, true);
                        path.StartFigure();
                        path.AddLines(new[] { new PointF(21f, 3f), new PointF(21f, 9f), new PointF(15f, 9f) });
                    });
                    return;
                }
                case PanelIcon.Clock:
                {
                    float size = 14f * s;
                    Stroke(g, color, cx - size / 2f, cy - size / 2f, size, 2f, path =>
                    {
                        path.AddEllipse(3f, 3f, 18f, 18f);
                        path.StartFigure();
                        path.AddLines(new[] { new PointF(12f, 7f), new PointF(12f, 12f), new PointF(15f, 14f) });
                    });
                    return;
                }
            }
        }

        // 원 + 느낌표. radius는 24 단위(배지 9, 띠 10, 시안).
        public static void CircleAlert(Graphics g, Color color, float x, float y, float size, float radius)
        {
            Stroke(g, color, x, y, size, 2f, path =>
            {
                path.AddEllipse(12f - radius, 12f - radius, 2 * radius, 2 * radius);
                path.StartFigure();
                path.AddLine(12f, 8f, 12f, 12f);
            }, new PointF(12f, 16f));
        }

        // 원 + X(한도 도달 띠)
        public static void CircleX(Graphics g, Color color, float x, float y, float size)
        {
            Stroke(g, color, x, y, size, 2f, path =>
            {
                path.AddEllipse(2f, 2f, 20f, 20f);
                path.StartFigure();
                path.AddLine(15f, 9f, 9f, 15f);
                path.StartFigure();
                path.AddLine(9f, 9f, 15f, 15f);
            });
        }

        // 단순한 톱니(D6 결정): 가운데 원(반지름 3)과 톱니 8개. (cx, cy)는 버튼 가운데(px).
        public static void Gear(Graphics g, Color color, float cx, float cy, float size)
        {
            Stroke(g, color, cx - size / 2f, cy - size / 2f, size, 2f, path =>
            {
                path.AddEllipse(9f, 9f, 6f, 6f);
                var points = new List<PointF>();
                for (int i = 0; i < 8; i++)
                {
                    double middle = (i * 45 - 90) * Math.PI / 180;
                    points.Add(Polar(middle - 13 * Math.PI / 180, 7.6));
                    points.Add(Polar(middle - 8 * Math.PI / 180, 10.4));
                    points.Add(Polar(middle + 8 * Math.PI / 180, 10.4));
                    points.Add(Polar(middle + 13 * Math.PI / 180, 7.6));
                }
                path.StartFigure();
                path.AddPolygon(points.ToArray());
            });
        }

        private static PointF Polar(double angle, double radius)
        {
            return new PointF((float)(12 + radius * Math.Cos(angle)), (float)(12 + radius * Math.Sin(angle)));
        }

        // path는 24 단위로 만들고 (x, y)에 size 크기로 옮긴다. dots는 선 굵기 지름의 점(느낌표 점)이다.
        private static void Stroke(Graphics g, Color color, float x, float y, float size, float stroke, Action<GraphicsPath> build, params PointF[] dots)
        {
            float k = size / 24f;
            using (var path = new GraphicsPath())
            {
                build(path);
                using (var matrix = new Matrix(k, 0, 0, k, x, y)) path.Transform(matrix);
                using (var pen = new Pen(color, stroke * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
            }
            using (var brush = new SolidBrush(color))
            {
                float d = stroke * k;
                foreach (PointF dot in dots) g.FillEllipse(brush, x + dot.X * k - d / 2f, y + dot.Y * k - d / 2f, d, d);
            }
        }

        // SVG 호(A r r 0 large sweep x y, 회전 없음)를 더한다(SVG 1.1 F.6.5 중심 매개변수 변환).
        private static void AddArc(GraphicsPath path, PointF from, PointF to, float r, bool large, bool sweep)
        {
            double dx = (from.X - to.X) / 2.0, dy = (from.Y - to.Y) / 2.0;
            double rr = r;
            double lambda = (dx * dx + dy * dy) / (rr * rr);
            if (lambda > 1) rr *= Math.Sqrt(lambda);
            double den = dx * dx + dy * dy;
            double coef = den == 0 ? 0 : Math.Sqrt(Math.Max(0, (rr * rr - den) / den));
            if (large == sweep) coef = -coef;
            double cx = coef * dy + (from.X + to.X) / 2.0;
            double cy = -coef * dx + (from.Y + to.Y) / 2.0;
            double start = Math.Atan2(from.Y - cy, from.X - cx) * 180 / Math.PI;
            double end = Math.Atan2(to.Y - cy, to.X - cx) * 180 / Math.PI;
            double delta = end - start;
            if (sweep && delta < 0) delta += 360;
            if (!sweep && delta > 0) delta -= 360;
            path.AddArc((float)(cx - rr), (float)(cy - rr), (float)(2 * rr), (float)(2 * rr), (float)start, (float)delta);
        }
    }

    // 패널 조작(순수 로직, 6.7). Esc와 바깥 누름은 닫기, 톱니는 누르고 그 위에서 놓을 때.
    public sealed class PanelInput
    {
        public const int None = 0;
        public const int Close = 1;
        public const int Gear = 2;
        public const int VkEscape = 0x1B;

        private bool gearPressed;

        public bool GearHover { get; private set; }

        public void Reset()
        {
            gearPressed = false;
            GearHover = false;
        }

        public int Key(int virtualKey)
        {
            return virtualKey == VkEscape ? Close : None;
        }

        public int Press(bool insideCard, bool overGear)
        {
            gearPressed = insideCard && overGear;
            return insideCard ? None : Close;
        }

        public int Release(bool overGear)
        {
            bool chosen = gearPressed && overGear;
            gearPressed = false;
            return chosen ? Gear : None;
        }

        // 호버가 바뀌어 다시 그려야 하면 true
        public bool Move(bool overGear)
        {
            if (GearHover == overGear) return false;
            GearHover = overGear;
            return true;
        }

        public bool Leave()
        {
            return Move(false);
        }
    }

    // 위쪽 창을 띄울 자리(화면 좌표). TaskbarHost가 미니 창에서 만든다(툴팁 6.4, 패널 6.7).
    internal sealed class PopupAnchor
    {
        public double Scale;      // 그 작업표시줄의 DPI 배율
        public PxRect Anchor;     // 미니 창
        public PxRect Taskbar;
        public PxRect Monitor;
        public PxRect Work;

        public bool SameAs(PopupAnchor other)
        {
            return other != null && Scale == other.Scale && Anchor.Equals(other.Anchor) && Taskbar.Equals(other.Taskbar)
                && Monitor.Equals(other.Monitor) && Work.Equals(other.Work);
        }
    }

    // 패널 흐름이 창에 시키는 일(10단계 Step 1, 전체 검토 F3). PanelWindow가 실제 창으로 하고, 테스트는 가짜로 순서를 본다.
    internal interface IPanelSurface
    {
        // 새로 열기 전에 배치하고 카드·그림자를 미리 그려 둔다. 실패하면 false.
        bool Prepare();
        // 배치(글자 재기)부터 다시 한다. 실패하면 false(시계·장면은 건드리지 않는다).
        bool Layout();
        // still: 열린 동안의 선명한 그림, 아니면 열린 정도 openness의 한 장면. 실패하면 false.
        bool Paint(bool still, double openness);
        void StartFrames();   // 이미 돌고 있으면 그대로
        void StopFrames();
        void Hide();          // 창을 숨기고 그려 둔 비트맵·배치를 버린다
        bool Inert { set; }   // 닫히는 동안 입력을 받지 않는다
        void Activate();      // 활성 창이 되기를 요청한다
    }

    // 6.7·6.8 패널 열기·닫기 흐름(순수 로직, D7 결정). visible은 열린 상태(입력을 받음), shown은 창이 화면에 있음(닫히는 움직임 포함)이다.
    // 시계와 애니메이션 효과 설정은 함수로 받는다(테스트에서 바꾼다). UI 스레드에서만 쓴다.
    internal sealed class PanelFlow
    {
        private readonly IPanelSurface surface;
        private readonly Func<long> now;
        private readonly Func<bool> animate;
        private readonly Transition motion = new Transition(Curve.Panel, PanelMotion.DurationMs);   // 열린 정도(0~1)
        private bool shown;
        private bool visible;
        private object bar;
        private PopupAnchor anchor;

        public event Action Closed;

        public PanelFlow(IPanelSurface surface, Func<long> now, Func<bool> animate)
        {
            this.surface = surface;
            this.now = now;
            this.animate = animate;
        }

        public bool Visible
        {
            get { return visible; }
        }

        public bool Shown
        {
            get { return shown; }
        }

        // 패널을 연 미니 창
        public object Bar
        {
            get { return bar; }
        }

        public PopupAnchor Anchor
        {
            get { return anchor; }
        }

        // 띄우거나, 떠 있으면 내용·자리를 다시 맞춘다(다른 미니 창이면 그 자리로 옮긴다). 그리지 못하면 닫는다.
        // 6.8(D7 결정): 열기는 움직이며 나타난다. 닫히는 중에 같은 자리에서 다시 열면 지금 모습에서 거꾸로 돌아가고,
        // 다른 미니 창으로 옮기면 예전 자리는 바로 없애고 새 자리에서 열기 움직임을 보인다. 열린 동안 바뀐 내용·자리는 바로 바뀐다.
        // bind(appearing): 그리기 전에 내용·테마를 넣는다. appearing이면 입력 상태도 처음으로 돌린다.
        public void Show(object forBar, PopupAnchor at, Action<bool> bind)
        {
            if (forBar == null || at == null) return;
            bool appearing = !visible;
            if (!appearing && forBar != bar)
            {
                visible = false;   // 활성 카드를 숨길 때 오는 WM_ACTIVATE가 닫기를 다시 부르지 않게 먼저 내린다(D7 검토)
                Vanish();
                appearing = true;
            }
            else if (appearing && shown && !at.SameAs(anchor))
            {
                Vanish();
            }
            // 새로 나타남: 닫히는 중에 같은 자리에서 다시 여는 것(반전)이 아니다. 위 두 분기(다른 미니 창으로 옮김, 다른 자리)는
            // Vanish가 shown을 내리므로 여기서 한 번만 판정한다(Step 3 검토 1).
            bool fresh = appearing && !shown;
            surface.Inert = false;
            bar = forBar;
            anchor = at;
            bind(appearing);
            visible = true;
            // 새로 나타날 때는 카드·그림자를 먼저 다 그린 뒤에 움직임 시계를 시작한다. 그리는 시간(고배율에서 수십 ms)만큼
            // 곡선을 건너뛰지 않게 한다(6.8, 전체 검토 F1). 닫히는 중의 반전은 이미 그림이 있어 바로 이어 간다.
            bool laidOut = false;
            bool animating = fresh && animate();   // 애니메이션 설정은 새로 열 때만 읽는다(예전과 같다)
            if (animating)
            {
                if (!surface.Prepare())
                {
                    CloseNow();
                    return;
                }
                laidOut = true;
            }
            if (appearing) motion.To(1, now(), shown || animating);
            if (!Repaint(!laidOut))
            {
                CloseNow();
                return;
            }
            // 닫히는 중에 다시 열면(반전) 카드 창이 이미 보이는 상태라 저절로 활성 창이 되지 않으므로 다시 요청한다(D7 검토).
            if (appearing) surface.Activate();
        }

        // 미니 창이 움직였거나 배율이 바뀌었으면 자리를 다시 맞춘다(같은 내용).
        public void Follow(PopupAnchor at)
        {
            if (!visible || at == null || at.SameAs(anchor)) return;
            anchor = at;
            if (!Repaint(true)) CloseNow();
        }

        // 움직이며 닫는다(Esc, 바깥 클릭, 미니 창 다시 누름, 메뉴 열기, 6.8 D7 결정). 닫히는 동안 눌러도 아무 일이 없다.
        public void Close()
        {
            Close(true);
        }

        // 움직임 없이 바로 닫는다(미니 창이 숨음, 앱 종료, 그리기 실패, 6.8 D7 결정). 닫히는 움직임도 바로 끝낸다.
        public void CloseNow()
        {
            Close(false);
        }

        private void Close(bool animated)
        {
            if (!visible)
            {
                if (!animated) Vanish();
                return;
            }
            visible = false;   // 숨길 때 오는 WM_ACTIVATE가 다시 닫지 않게 먼저 내린다
            bar = null;
            if (animated && shown && animate())
            {
                surface.Inert = true;
                motion.To(0, now(), true);
                if (!Repaint(false)) Vanish();
            }
            else
            {
                Vanish();
            }
            Action closed = Closed;
            if (closed != null) closed();
        }

        // 창을 바로 없애고 움직임·그려 둔 비트맵을 버린다.
        private void Vanish()
        {
            surface.StopFrames();
            surface.Hide();
            surface.Inert = false;
            shown = false;
            motion.Jump(0);
            anchor = null;
        }

        // 타이머 한 번: 지금 장면을 그리고, 움직임이 끝났으면 닫힌 쪽은 없애고 열린 쪽은 선명한 그림으로 바꾼다.
        public void Frame()
        {
            if (!shown)
            {
                surface.StopFrames();
                return;
            }
            long t = now();
            bool running = motion.Running(t);
            if (!running && motion.Target == 0)
            {
                Vanish();
                return;
            }
            if (!running) surface.StopFrames();
            if (Repaint(false)) return;
            if (visible) CloseNow();
            else Vanish();
        }

        // 지금 모습을 그린다. 실패하면 false(부르는 쪽이 닫는다). layout이면 배치를 먼저 하고 그 뒤에 시계를 읽는다:
        // 배치(글자 재기)에 걸린 시간만큼 장면이 늦지 않게 한다(예전 순서 그대로). 그리기 실패는 예외든 아니든 shown을 내린다
        // (부르는 쪽이 움직임 없이 바로 닫는다, 6.8 D7 결정).
        public bool Repaint(bool layout)
        {
            if (layout && !surface.Layout()) return false;
            long t = now();
            bool still = !motion.Running(t) && motion.Target == 1;
            bool ok = surface.Paint(still, motion.Value(t));
            if (!still) surface.StartFrames();
            shown = ok;
            return ok;
        }
    }

    // 6.7 패널 창. 뜰 때 활성 창이 되어 Esc를 받고, 활성을 잃으면(바깥 클릭, 다른 창) 닫힌다(D6 결정).
    // 활성 창이 되지 못하면 메뉴처럼 그대로 띄워 둔다(6.5). 열기·닫기 판단은 PanelFlow가 하고, 이 창은 그리기·숨기기와 입력만 맡는다.
    // 다 그린 카드·그림자 비트맵을 한 번 만들어 두고, 장면마다 줄여 그려 같은 투명도로 올린다. UI 스레드에서만 쓴다.
    internal sealed class PanelWindow : IPanelSurface, IDisposable
    {
        private readonly ShadowedPopup window;
        private readonly PanelInput input = new PanelInput();
        private readonly PanelFlow flow;
        private readonly Timer frameTimer = new Timer();   // 움직이는 동안만 돈다
        private bool taskbarAtBottom;
        // 다 그린 카드·그림자. 열기 움직임, 열림 끝의 선명한 그림, 닫기 움직임이 같은 그림을 쓰고 Hide에서만 버린다(전체 검토 F1).
        private readonly PopupImageCache cardImages = new PopupImageCache();
        private readonly PopupImageCache shadowImages = new PopupImageCache();
        private PanelContent content;
        private PanelGeometry geometry;
        private bool light;
        private PxRect card;
        private bool tracking;
        private Point? lastMouse;      // 같은 좌표의 이동 알림은 무시한다(MenuWindow와 같다)
        private bool foregroundFailing;
        private bool paintFailing;

        public event Action Closed;
        public event Action GearClicked;

        public PanelWindow(OwnerWindow owner)
        {
            window = new ShadowedPopup(owner);
            window.Handler = OnMessage;
            frameTimer.Interval = TaskbarHost.FrameMs;
            frameTimer.Tick += delegate { flow.Frame(); };
            flow = new PanelFlow(this, () => AnimationClock.Now, () => AnimationClock.Enabled);
            flow.Closed += delegate
            {
                Action closed = Closed;
                if (closed != null) closed();
            };
        }

        public bool Visible
        {
            get { return flow.Visible; }
        }

        // 패널을 연 미니 창
        public BarWindow Bar
        {
            get { return flow.Bar as BarWindow; }
        }

        public void Show(BarWindow forBar, PopupAnchor at, PanelContent newContent, bool lightTheme)
        {
            if (newContent == null) return;
            flow.Show(forBar, at, appearing =>
            {
                content = newContent;
                light = lightTheme;
                if (!appearing) return;
                input.Reset();
                tracking = false;
                lastMouse = null;
            });
        }

        public void Follow(PopupAnchor at)
        {
            flow.Follow(at);
        }

        public void Close()
        {
            flow.Close();
        }

        public void CloseNow()
        {
            flow.CloseNow();
        }

        bool IPanelSurface.Inert
        {
            set { window.Inert = value; }
        }

        void IPanelSurface.StartFrames()
        {
            if (!frameTimer.Enabled) frameTimer.Start();
        }

        void IPanelSurface.StopFrames()
        {
            frameTimer.Stop();
        }

        void IPanelSurface.Hide()
        {
            window.Hide();
            content = null;
            geometry = null;
            cardImages.Drop();
            shadowImages.Drop();
        }

        void IPanelSurface.Activate()
        {
            if (Native.GetForegroundWindow() != window.Handle) Native.SetForegroundWindow(window.Handle);
            if (Native.GetForegroundWindow() != window.Handle)
            {
                // 활성 창이 되지 못하면 패널을 누르기 전까지 Esc와 바깥 클릭 닫기가 되지 않는다. 패널은 그대로 둔다. 기록은 한 번만 쓴다.
                if (!foregroundFailing) ErrorLog.Note("Panel.Foreground", "SetForegroundWindow failed");
                foregroundFailing = true;
            }
            else
            {
                foregroundFailing = false;
            }
        }

        private void Arrange()
        {
            // 패널은 모니터 배율 × 1.3으로 그리고, 작업표시줄과의 간격만 모니터 배율로 잰다(6장 앞 글자 크기 키움).
            PopupAnchor anchor = flow.Anchor;
            taskbarAtBottom = PopupLayout.TaskbarAtBottom(anchor.Taskbar, anchor.Monitor);
            card = PanelPainter.Place(content, anchor, out geometry);
        }

        private string CardKey()
        {
            return content.Key + "|" + (light ? "light" : "dark") + "|" + geometry.Scale.ToString("R", CultureInfo.InvariantCulture) + "|" + (input.GearHover ? "gear" : "");
        }

        // 다 그린 카드 비트맵(보관한 것). 내용·테마·배율·톱니 호버가 같으면 다시 그리지 않는다.
        private Bitmap CardImage(string key)
        {
            PanelContent paintContent = content;
            PanelGeometry paintGeometry = geometry;
            bool hover = input.GearHover;
            bool paintLight = light;
            return cardImages.Get(key, () => PanelPainter.PaintCard(paintContent, paintGeometry, hover, paintLight));
        }

        private Bitmap ShadowImage(PopupStyle style)
        {
            Size size = geometry.Card;
            double scale = geometry.Scale;
            return shadowImages.Get(ShadowedPopup.ShadowKey(size, style, scale), () => PopupPainter.PaintShadow(size, style, scale));
        }

        // 새로 열기 전에 배치하고 카드·그림자를 미리 그려 둔다. 실패하면 Paint와 같이 기록하고 false(부르는 쪽이 닫는다).
        bool IPanelSurface.Prepare()
        {
            try
            {
                Arrange();
                CardImage(CardKey());
                ShadowImage(PanelColors.Frame(content.State, light));
                return true;
            }
            catch (Exception ex)
            {
                if (!paintFailing) ErrorLog.Write("Panel.Paint", ex);
                paintFailing = true;
                return false;
            }
        }

        // 배치도 그리기와 같은 예외 처리를 한다: 실패하면 부르는 쪽이 닫고, 예외가 TaskbarHost.Place·Render 밖으로 나가지 않으며
        // 기록은 한 번만 쓴다(D6 검토). 성공해도 실패 기록 상태는 그리기가 성공할 때 푼다.
        bool IPanelSurface.Layout()
        {
            try
            {
                Arrange();
                return true;
            }
            catch (Exception ex)
            {
                if (!paintFailing) ErrorLog.Write("Panel.Paint", ex);
                paintFailing = true;
                return false;
            }
        }

        bool IPanelSurface.Paint(bool still, double openness)
        {
            // 실패하면 부르는 쪽이 닫는다. 기록은 실패가 시작될 때 원인별로 한 번만 쓴다(MenuWindow와 같다).
            try
            {
                string key = CardKey();
                PopupStyle style = PanelColors.Frame(content.State, light);
                bool ok;
                if (still)
                {
                    // 열린 동안의 선명한 그림. 움직일 때 그려 둔 그림의 사본을 쓰고(다시 그리지 않음), 내용이 바뀌었으면 새로 그려 보관한다.
                    // 보관한 그림은 닫기 움직임에서 다시 쓴다(전체 검토 F1). 장면과 같은 함수(CardImage·ShadowImage)를 지난다.
                    // window.Show는 이 함수를 그 자리에서 부르므로 같은 내용·배치를 읽는다.
                    ok = window.Show(card, style, geometry.Scale, key,
                        () => PopupImageCache.CopyOf(CardImage(key)),
                        () => PopupImageCache.CopyOf(ShadowImage(style)));
                }
                else
                {
                    ok = ShowFrame(style, key, openness);
                }
                if (!ok)
                {
                    if (!paintFailing) ErrorLog.Note("Panel.Paint", "UpdateLayeredWindow failed");
                    paintFailing = true;
                    return false;
                }
            }
            catch (Exception ex)
            {
                if (!paintFailing) ErrorLog.Write("Panel.Paint", ex);
                paintFailing = true;
                return false;
            }
            paintFailing = false;
            return true;
        }

        // 움직이는 동안의 한 장면(6.8). 다 그린 카드·그림자 비트맵은 내용·크기가 바뀔 때만 다시 만들고,
        // 장면마다 작업표시줄 쪽 오른쪽 모서리를 기준으로 줄여, 작업표시줄 쪽으로 옮긴 자리에 같은 투명도로 올린다.
        private bool ShowFrame(PopupStyle style, string key, double v)
        {
            double scale = geometry.Scale;
            Size size = geometry.Card;
            Bitmap cardImage = CardImage(key);
            Bitmap shadowImage = ShadowImage(style);
            PanelMotion m = PanelMotion.At(v, taskbarAtBottom, scale);
            Padding margin = PopupPainter.ShadowMargin(style, scale);
            PointF cardOrigin = PanelMotion.Origin(new Rectangle(0, 0, size.Width, size.Height), taskbarAtBottom);
            var shadowOrigin = new PointF(cardOrigin.X + margin.Left, cardOrigin.Y + margin.Top);
            var rect = new PxRect(card.Left, card.Top + m.OffsetY, card.Right, card.Bottom + m.OffsetY);
            byte alpha = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, m.Opacity)), MidpointRounding.AwayFromZero);
            using (Bitmap cardFrame = PopupFrames.Scale(cardImage, cardOrigin, m.Scale))
            using (Bitmap shadowFrame = PopupFrames.Scale(shadowImage, shadowOrigin, m.Scale))
            {
                return window.ShowFrame(rect, style, scale, cardFrame, shadowFrame, alpha);
            }
        }

        private void Apply(int action)
        {
            if (action == PanelInput.Close)
            {
                Close();
            }
            else if (action == PanelInput.Gear)
            {
                // 6.7: 톱니는 패널을 닫고 메뉴를 그 자리(커서)에 연다(결정 6). 메뉴는 부르는 쪽이 메시지 루프가 돈 뒤에 연다.
                Close();
                Action gear = GearClicked;
                if (gear != null) gear();
            }
        }

        // 카드 왼쪽 위가 (0, 0)인 좌표. 카드 창은 카드 사각형만 덮으므로 창 좌표와 같다.
        private static Point CardPoint(Point windowPoint)
        {
            return windowPoint;
        }

        private static Point WindowPoint(IntPtr lParam)
        {
            int value = unchecked((int)lParam.ToInt64());
            return new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
        }

        private static bool IsKey(int msg)
        {
            return msg == Native.WM_KEYDOWN || msg == Native.WM_KEYUP || msg == Native.WM_CHAR
                || msg == Native.WM_SYSKEYDOWN || msg == Native.WM_SYSKEYUP || msg == Native.WM_SYSCHAR;
        }

        private bool OnMessage(ref Message m)
        {
            // 닫히는 동안 카드가 활성 창으로 남아 있어도 키 입력은 버린다(D7 결정: 닫히는 중 입력 무시).
            // 기본 처리로 넘기면 Alt+F4가 카드 창을 없애 다시 열 수 없게 된다(D7 검토).
            if (!flow.Visible) return flow.Shown && IsKey(m.Msg);
            switch (m.Msg)
            {
                case Native.WM_MOUSEMOVE:
                {
                    if (!tracking) tracking = Native.TrackMouseLeave(window.Handle);
                    Point raw = WindowPoint(m.LParam);
                    if (lastMouse.HasValue && lastMouse.Value == raw) return true;
                    lastMouse = raw;
                    if (input.Move(geometry.OverGear(CardPoint(raw))) && !flow.Repaint(false)) CloseNow();   // 그리기 실패면 움직임 없이 바로 닫는다(6.8 D7)
                    return true;
                }
                case Native.WM_MOUSELEAVE:
                    tracking = false;
                    lastMouse = null;
                    if (input.Leave() && !flow.Repaint(false)) CloseNow();   // 그리기 실패면 움직임 없이 바로 닫는다(6.8 D7)
                    return true;
                case Native.WM_LBUTTONDOWN:
                case Native.WM_RBUTTONDOWN:
                {
                    Point point = CardPoint(WindowPoint(m.LParam));
                    Apply(input.Press(geometry.Contains(point), m.Msg == Native.WM_LBUTTONDOWN && geometry.OverGear(point)));
                    return true;
                }
                case Native.WM_LBUTTONUP:
                    Apply(input.Release(geometry.OverGear(CardPoint(WindowPoint(m.LParam)))));
                    return true;
                case Native.WM_RBUTTONUP:
                    return true;
                case Native.WM_KEYDOWN:
                case Native.WM_SYSKEYDOWN:
                    Apply(input.Key(unchecked((int)m.WParam.ToInt64())));
                    return true;
                case Native.WM_SYSKEYUP:
                case Native.WM_SYSCHAR:
                case Native.WM_CONTEXTMENU:
                    return true;   // Alt를 놓을 때 시스템 메뉴로 넘어가지 않게 삼킨다(MenuWindow와 같다)
                case Native.WM_ACTIVATE:
                    if ((m.WParam.ToInt64() & 0xFFFF) == Native.WA_INACTIVE) Close();
                    return false;
            }
            return false;
        }

        public void Dispose()
        {
            CloseNow();
            frameTimer.Dispose();
            window.Dispose();
            cardImages.Dispose();
            shadowImages.Dispose();
        }
    }
}
