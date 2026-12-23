using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;

namespace UsageBar.Tests
{
    // 6.7 패널 그리기와 조작(D6): 배치(시안 실측), 띠 줄바꿈, 글자 넘침, 색, 입력 규칙, 그리기.
    public static class PanelWindowTests
    {
        private static readonly long Now = UnixTime.FromUtc(new DateTime(2026, 12, 14, 4, 40, 0, DateTimeKind.Utc));
        private static readonly TimeZoneInfo Kst = TimeZoneInfo.CreateCustomTimeZone("UTC+9", TimeSpan.FromHours(9), "UTC+9", "UTC+9");
        private static readonly CultureInfo KoTime = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnTime = new CultureInfo("en-US", false);
        private const long ThreeDaysFour = 3 * 86400 + 4 * 3600;

        private static UsageSnapshot Snap(double five, long fiveIn, double seven, long sevenIn, long age)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - age;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        // 패널 자리(10단계 Step 3): 카드는 모니터 배율 × 1.3으로 배치하고, 작업표시줄 간격은 모니터 배율로만 잰다(6장 앞, 6.7).
        [Test]
        public static void PanelPlaceZoomsTheCardNotTheGap()
        {
            PanelContent content = Build(Snap(40, 4800, 54, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko);
            var monitor = new PxRect(0, 0, 2560, 1440);
            double[] scales = { 1.0, 1.5 };
            int[] gaps = { 10, 15 };
            for (int i = 0; i < scales.Length; i++)
            {
                var at = new PopupAnchor();
                at.Scale = scales[i];
                at.Anchor = new PxRect(2000, 1352, 2200, 1440);
                at.Taskbar = new PxRect(0, 1352, 2560, 1440);
                at.Monitor = monitor;
                at.Work = new PxRect(0, 0, 2560, 1352);
                PanelGeometry geometry;
                PxRect card = PanelPainter.Place(content, at, out geometry);
                Assert.True(Math.Abs(geometry.Scale - PopupLayout.ZoomedScale(scales[i])) < 1e-9, "laid out at x 1.3: " + scales[i]);
                Assert.Equal(geometry.Card.Width, card.Width, "card width: " + scales[i]);
                Assert.Equal(geometry.Card.Height, card.Height, "card height: " + scales[i]);
                Assert.True(card.Top > at.Work.Top, "not pulled into the work area: " + scales[i]);
                Assert.Equal(at.Taskbar.Top - gaps[i], card.Bottom, "gap above the taskbar is 10 x monitor scale: " + scales[i]);
                Assert.Equal(at.Anchor.Right, card.Right, "right edges aligned: " + scales[i]);
            }
        }

        private static PanelContent Build(UsageSnapshot s, ConnectionState connection, Lang lang)
        {
            return PanelModel.Build(s, connection, Now, new AppConfig(), lang, lang == Lang.Ko ? KoTime : EnTime, Kst);
        }

        // 상태마다 하나씩(한·영). 넘침 검사에 쓴다.
        private static List<PanelContent> AllStates(Lang lang)
        {
            var na = new UsageSnapshot();
            na.UpdatedAt = Now - 180;
            na.Available = false;
            var list = new List<PanelContent>();
            list.Add(Build(na, ConnectionState.PathMismatch, lang));
            list.Add(Build(null, ConnectionState.NotConnected, lang));
            list.Add(Build(null, ConnectionState.PathMismatch, lang));
            list.Add(Build(Snap(100, 4800, 54, ThreeDaysFour, 180), ConnectionState.Connected, lang));
            list.Add(Build(Snap(40, 4800, 100, ThreeDaysFour, 180), ConnectionState.Connected, lang));
            list.Add(Build(Snap(100, 4800, 100, ThreeDaysFour, 180), ConnectionState.PathMismatch, lang));
            list.Add(Build(Snap(86, 1680, 48, ThreeDaysFour, 2400), ConnectionState.Connected, lang));
            list.Add(Build(Snap(40, 4800, 92, ThreeDaysFour, 180), ConnectionState.Connected, lang));
            list.Add(Build(Snap(90, -60, 59, ThreeDaysFour, 240), ConnectionState.Connected, lang));
            list.Add(Build(Snap(40, 4800, 59, -60, 240), ConnectionState.Connected, lang));
            list.Add(Build(Snap(68, 4800, 41, ThreeDaysFour, 90000), ConnectionState.Connected, lang));
            list.Add(Build(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected, lang));
            list.Add(Build(Snap(20, 4800, 41, ThreeDaysFour, 30), ConnectionState.PathMismatch, lang));
            return list;
        }

        private static string Rect(Rectangle r)
        {
            return r.X + "," + r.Y + "," + r.Width + "," + r.Height;
        }

        private static string Hex(Color c)
        {
            string rgb = c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            return c.A == 255 ? "#" + rgb : "#" + c.A.ToString("X2") + rgb;
        }

        [Test]
        public static void ArrangeNormalAt100()   // 시안 option_2_11 실측: 404×272, 머리 30, 카드 88, 정보 칸 49, 아래 줄 47
        {
            PanelGeometry g = PanelPainter.Arrange(Build(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko), 1.0);
            Assert.Equal("404x272", g.Card.Width + "x" + g.Card.Height, "card");
            Assert.Equal("17,17,370,30", Rect(g.Header), "header");
            Assert.Equal(0, g.Bands.Count, "no band");
            Assert.Equal("17,59,370,88", Rect(g.Meters), "usage card");
            Assert.Equal(2, g.Cells.Count, "two cells");
            Assert.Equal("17,159,182,49", Rect(g.Cells[0]), "cell 1");
            Assert.Equal("205,159,182,49", Rect(g.Cells[1]), "cell 2");
            Assert.Equal("1,224,402,47", Rect(g.Footer), "footer");
            Assert.Equal("361,234,28,28", Rect(g.Gear), "gear");
        }

        [Test]
        public static void ArrangeDangerAt100()   // 띠 한 줄: 테두리 2 + 여백 18 + 줄 높이 11.5×1.4(D6 결정) = 36.1. 가장자리는 정수 픽셀로 반올림
        {
            PanelGeometry g = PanelPainter.Arrange(Build(Snap(86, 1680, 48, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko), 1.0);
            Assert.Equal(1, g.Bands.Count, "one band");
            Assert.Equal(1, g.Bands[0].Text.Count, "one line");
            Assert.Equal("17,59,370,36", Rect(g.Bands[0].Rect), "band 59..95.1");
            Assert.Equal("17,107,370,88", Rect(g.Meters), "usage card 107.1..195.1");
            Assert.Equal(3, g.Cells.Count, "three cells");
            Assert.Equal("17,207,119,49", Rect(g.Cells[0]), "cell 1: 17..136.33");
            Assert.Equal("142,207,120,49", Rect(g.Cells[1]), "cell 2: 142.33..261.67");
            Assert.Equal("268,207,119,49", Rect(g.Cells[2]), "cell 3: 267.67..387");
            Assert.Equal("1,272,402,47", Rect(g.Footer), "footer 272.1 to the bottom border");
            Assert.Equal("404x320", g.Card.Width + "x" + g.Card.Height, "card 320.1 rounds to 320");
            Assert.Equal("361,282,28,28", Rect(g.Gear), "gear");
        }

        [Test]
        public static void ArrangeLimitAt100()   // 한도 도달 띠: 테두리 2 + 여백 20 + 제목 12×1.4 + 2 + 설명 11×1.4
        {
            PanelGeometry g = PanelPainter.Arrange(Build(Snap(100, 4800, 54, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko), 1.0);
            Assert.Equal("17,59,370,56", Rect(g.Bands[0].Rect), "limit band 59..115.2");
            Assert.Equal(1, g.Bands[0].Title.Count, "title one line");
            Assert.Equal(1, g.Bands[0].Text.Count, "desc one line");
            Assert.Equal("404x340", g.Card.Width + "x" + g.Card.Height, "card 340.2");
        }

        [Test]
        public static void ArrangeWithoutCells()   // N/A(띠 두 줄, 시안 4_n_a)와 오래됨: 정보 칸 없이 카드 아래 16px 뒤 아래 줄
        {
            var na = new UsageSnapshot();
            na.UpdatedAt = Now - 180;
            na.Available = false;
            PanelGeometry n = PanelPainter.Arrange(Build(na, ConnectionState.Connected, Lang.Ko), 1.0);
            Assert.Equal(2, n.Bands[0].Text.Count, "n/a band wraps");
            Assert.Equal("17,59,370,52", Rect(n.Bands[0].Rect), "n/a band 52.2 (시안 52.19)");
            Assert.Equal(0, n.Cells.Count, "no cells");
            Assert.Equal("1,227,402,47", Rect(n.Footer), "footer 227.2 after card");
            Assert.Equal(275, n.Card.Height, "275.2");

            PanelGeometry s = PanelPainter.Arrange(Build(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected, Lang.Ko), 1.0);
            Assert.Equal(0, s.Cells.Count, "stale: no cells");
            Assert.Equal(259, s.Card.Height, "stale 259.1");
        }

        [Test]
        public static void ArrangeTwoBands()   // 경로 불일치 띠는 상태 띠 아래 12px(D6 결정)
        {
            PanelGeometry g = PanelPainter.Arrange(Build(Snap(86, 1680, 48, ThreeDaysFour, 180), ConnectionState.PathMismatch, Lang.Ko), 1.0);
            Assert.Equal(2, g.Bands.Count, "two bands");
            Assert.Equal("17,107,370,36", Rect(g.Bands[1].Rect), "second band 107.1..143.2");
            Assert.Equal(155, g.Meters.Y, "usage card 155.2");
        }

        [Test]
        public static void ArrangeAt150()   // 배율을 곱한다. 카드 크기는 반올림, 톱니는 아래 줄 안 오른쪽
        {
            PanelGeometry g = PanelPainter.Arrange(Build(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko), 1.5);
            Assert.Equal("606x408", g.Card.Width + "x" + g.Card.Height, "card");
            Assert.Equal("26,26,555,45", Rect(g.Header), "header 25.5..580.5 × 25.5..70.5");
            Assert.Equal("1,336,604,71", Rect(g.Footer), "footer inside the 1px border (6.1: 1.5 floors to 1)");
            Assert.Equal("542,351,42,42", Rect(g.Gear), "gear 541.5..583.5");
        }

        [Test]
        public static void WrapBreaksAtSpaces()   // 띠 줄바꿈(D6 결정): 띄어쓰기에서 끊고, 한 낱말이 줄보다 길면 글자 단위로 끊는다
        {
            Func<string, float> measure = text => text.Length * 10f;   // 글자 하나 10px
            Assert.Equal("aaa bbb|ccc", string.Join("|", PanelText.Wrap("aaa bbb ccc", 75f, measure).ToArray()), "space break");
            Assert.Equal("aaa bbb ccc", string.Join("|", PanelText.Wrap("aaa bbb ccc", 110f, measure).ToArray()), "fits");
            Assert.Equal("abcdefg|hij", string.Join("|", PanelText.Wrap("abcdefghij", 70f, measure).ToArray()), "long word");
            Assert.Equal("ab|cdefghi|jk", string.Join("|", PanelText.Wrap("ab cdefghijk", 70f, measure).ToArray()), "long word after short");
            Assert.Equal("", string.Join("|", PanelText.Wrap("", 70f, measure).ToArray()), "empty");
        }

        [Test]
        public static void TextFitsEveryState()   // 모든 상태·한영·배율에서 머리 글자와 칩, 카드 줄, 정보 칸, 아래 줄 글자가 겹치거나 넘치지 않는다
        {
            foreach (Lang lang in new[] { Lang.Ko, Lang.En })
            {
                // 실제로 그리는 배율은 모니터 배율 × 1.3이다(6장 앞 글자 크기 키움).
                foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75, PopupLayout.ZoomedScale(1.0), PopupLayout.ZoomedScale(1.25), PopupLayout.ZoomedScale(1.5), PopupLayout.ZoomedScale(1.75) })
                {
                    foreach (PanelContent c in AllStates(lang))
                    {
                        string name = lang + " " + scale + " " + c.State + " " + c.Subtitle;
                        PanelFit fit = PanelPainter.Fit(c, scale);
                        Assert.True(fit.Header >= 0, name + ": header overlaps chip by " + (-fit.Header));
                        Assert.True(fit.Meters >= 0, name + ": meter name overlaps value by " + (-fit.Meters));
                        Assert.True(fit.Cells >= 0, name + ": cell text overflows by " + (-fit.Cells));
                        Assert.True(fit.Bands >= 0, name + ": band line overflows by " + (-fit.Bands));
                        Assert.True(fit.Footer >= 0, name + ": footer overlaps gear by " + (-fit.Footer));
                    }
                }
            }
        }

        [Test]
        public static void FrameColors()   // 6.7 틀: 배경·테두리(위험 호박, 한도 도달 빨강)·모서리 12·그림자
        {
            PopupStyle dark = PanelColors.Frame(PanelState.Normal, false);
            Assert.Equal("#EB202020", Hex(dark.Background), "dark bg 0.92");
            Assert.Equal("#16FFFFFF", Hex(dark.Border), "dark border 0.085");
            Assert.Equal(12f, dark.Radius, "radius");
            Assert.Equal(20f, dark.ShadowY, "dark shadow y");
            Assert.Equal(44f, dark.ShadowBlur, "dark shadow blur");
            Assert.Equal("#8C000000", Hex(dark.Shadow), "dark shadow 0.55");
            PopupStyle light = PanelColors.Frame(PanelState.Stale, true);
            Assert.Equal("#F0FAFAFA", Hex(light.Background), "light bg 0.94");
            Assert.Equal("#14000000", Hex(light.Border), "light border 0.08");
            Assert.Equal(16f, light.ShadowY, "light shadow y");
            Assert.Equal(40f, light.ShadowBlur, "light shadow blur");
            Assert.Equal("#24000000", Hex(light.Shadow), "light shadow 0.14");
            Assert.Equal("#47F7B93E", Hex(PanelColors.Frame(PanelState.Danger, false).Border), "danger dark");
            Assert.Equal("#409D5D00", Hex(PanelColors.Frame(PanelState.Danger, true).Border), "danger light");
            Assert.Equal("#57FF6B6B", Hex(PanelColors.Frame(PanelState.Limit, false).Border), "limit dark");
            Assert.Equal("#47C42B1C", Hex(PanelColors.Frame(PanelState.Limit, true).Border), "limit light");
        }

        [Test]
        public static void SurfaceColors()   // 카드·정보 칸 배경, 막대 바탕, 아래 줄 배경, 톱니 호버(6.3·6.7)
        {
            Assert.Equal("#C72C2C2C", Hex(PanelColors.Card(false)), "card dark");
            Assert.Equal("#FFFFFF", Hex(PanelColors.Card(true)), "card light");
            Assert.Equal("#17FFFFFF", Hex(PanelColors.Track(false)), "track dark");
            Assert.Equal("#14000000", Hex(PanelColors.Track(true)), "track light");
            Assert.Equal("#B8181818", Hex(PanelColors.Footer(false)), "footer dark");
            Assert.Equal("#D9F3F3F3", Hex(PanelColors.Footer(true)), "footer light");
            Assert.Equal("#0FFFFFFF", Hex(PanelColors.GearHover(false)), "gear hover dark");
            Assert.Equal("#0B000000", Hex(PanelColors.GearHover(true)), "gear hover light");
        }

        [Test]
        public static void BadgeAndChipColors()   // D6 결정 표
        {
            PanelSwatch amber = PanelColors.Badge(PanelTone.Amber, false);
            Assert.Equal("#29F7B93E|#59F7B93E|#F7B93E", Hex(amber.Background) + "|" + Hex(amber.Border) + "|" + Hex(amber.Foreground), "badge amber dark");
            PanelSwatch grayLight = PanelColors.Badge(PanelTone.Gray, true);
            Assert.Equal("#0A000000|#1F000000|#5C5C5C", Hex(grayLight.Background) + "|" + Hex(grayLight.Border) + "|" + Hex(grayLight.Foreground), "badge gray light");
            PanelSwatch blueLight = PanelColors.Badge(PanelTone.Blue, true);
            Assert.Equal("#1A0067C0|#380067C0|#0067C0", Hex(blueLight.Background) + "|" + Hex(blueLight.Border) + "|" + Hex(blueLight.Foreground), "badge blue light");
            PanelSwatch redDark = PanelColors.Badge(PanelTone.Red, false);
            Assert.Equal("#29FF6B6B|#61FF6B6B|#FF6B6B", Hex(redDark.Background) + "|" + Hex(redDark.Border) + "|" + Hex(redDark.Foreground), "badge red dark");

            PanelSwatch blueChip = PanelColors.Chip(PanelTone.Blue, false);
            Assert.Equal("#2460CDFF|#60CDFF|600", Hex(blueChip.Background) + "|" + Hex(blueChip.Foreground) + "|" + blueChip.Weight, "chip blue dark");
            Assert.Equal(0, (int)blueChip.Border.A, "blue chip has no border");
            PanelSwatch grayChip = PanelColors.Chip(PanelTone.Gray, false);
            Assert.Equal("#14FFFFFF|#24FFFFFF|#C5C5C5|500", Hex(grayChip.Background) + "|" + Hex(grayChip.Border) + "|" + Hex(grayChip.Foreground) + "|" + grayChip.Weight, "chip gray dark");
            PanelSwatch redChip = PanelColors.Chip(PanelTone.Red, true);
            Assert.Equal("#FDE7E9|#40C42B1C|#C42B1C|600", Hex(redChip.Background) + "|" + Hex(redChip.Border) + "|" + Hex(redChip.Foreground) + "|" + redChip.Weight, "chip red light");
            PanelSwatch amberChip = PanelColors.Chip(PanelTone.Amber, false);
            Assert.Equal("#29F7B93E|#52F7B93E", Hex(amberChip.Background) + "|" + Hex(amberChip.Border), "chip amber dark");
        }

        [Test]
        public static void BandColors()   // 6.7 경고 띠
        {
            PanelSwatch danger = PanelColors.Band(PanelBandKind.Danger, false);
            Assert.Equal("#1CF7B93E|#47F7B93E|#FFE4A3|#F7B93E", Hex(danger.Background) + "|" + Hex(danger.Border) + "|" + Hex(danger.Foreground) + "|" + Hex(danger.Icon), "danger dark");
            PanelSwatch limit = PanelColors.Band(PanelBandKind.Limit, true);
            Assert.Equal("#FDE7E9|#3DC42B1C|#8B1A10|#A62B20|#C42B1C", Hex(limit.Background) + "|" + Hex(limit.Border) + "|" + Hex(limit.Title) + "|" + Hex(limit.Foreground) + "|" + Hex(limit.Icon), "limit light");
            PanelSwatch limitDark = PanelColors.Band(PanelBandKind.Limit, false);
            Assert.Equal("#1FFF6B6B|#52FF6B6B|#FFD1D1|#F2A8A8", Hex(limitDark.Background) + "|" + Hex(limitDark.Border) + "|" + Hex(limitDark.Title) + "|" + Hex(limitDark.Foreground), "limit dark");
            PanelSwatch info = PanelColors.Band(PanelBandKind.Info, true);
            Assert.Equal("#08000000|#14000000|#5C5C5C", Hex(info.Background) + "|" + Hex(info.Border) + "|" + Hex(info.Foreground), "info light");
            PanelSwatch infoDark = PanelColors.Band(PanelBandKind.Info, false);
            Assert.Equal("#0AFFFFFF|#16FFFFFF|#C5C5C5", Hex(infoDark.Background) + "|" + Hex(infoDark.Border) + "|" + Hex(infoDark.Foreground), "info dark");
        }

        [Test]
        public static void ValueColorsLight()   // 사용률·정보 칸 값 색의 라이트 값(D6 결정)
        {
            BarTheme light = BarTheme.Light;
            PanelContent limit = Build(Snap(100, 4800, 85, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko);
            Assert.Equal("#C42B1C", Hex(PanelColors.MeterValue(light, limit.Five)), "limit percent");
            Assert.Equal("#9D5D00", Hex(PanelColors.MeterValue(light, limit.Seven)), "danger percent");
            Assert.Equal("#C42B1C", Hex(PanelColors.CellValue(light, limit.Cells[0])), "reset at");
            Assert.Equal("#1A1A1A", Hex(PanelColors.CellValue(light, limit.Cells[1])), "wait");
            Assert.Equal("#9D5D00", Hex(PanelColors.CellValue(light, limit.Cells[2])), "other limit in danger");
            PanelContent reset = Build(Snap(90, -60, 59, ThreeDaysFour, 240), ConnectionState.Connected, Lang.Ko);
            Assert.Equal("#767676", Hex(PanelColors.MeterValue(light, reset.Five)), "estimated");
            Assert.Equal("#767676", Hex(PanelColors.MeterName(light, reset.Five)), "estimated name muted");
            Assert.Equal("#5C5C5C", Hex(PanelColors.MeterName(light, reset.Seven)), "name secondary");
        }

        [Test]
        public static void InputRules()   // Esc·바깥 누름은 닫기, 톱니는 누르고 그 위에서 놓을 때(6.7)
        {
            var input = new PanelInput();
            Assert.Equal(PanelInput.Close, input.Key(0x1B), "esc closes");
            Assert.Equal(PanelInput.None, input.Key(0x0D), "enter does nothing");
            Assert.Equal(PanelInput.None, input.Key(0x12), "alt does nothing");
            Assert.Equal(PanelInput.Close, input.Press(false, false), "press outside card closes");
            Assert.Equal(PanelInput.None, input.Press(true, true), "press on gear");
            Assert.Equal(PanelInput.Gear, input.Release(true), "release on gear");
            Assert.Equal(PanelInput.None, input.Release(true), "second release does nothing");
            Assert.Equal(PanelInput.None, input.Press(true, false), "press inside card");
            Assert.Equal(PanelInput.None, input.Release(true), "release on gear after pressing elsewhere");
            input.Press(true, true);
            Assert.Equal(PanelInput.None, input.Release(false), "press on gear, release off gear");
            Assert.True(input.Move(true), "hover gear repaints");
            Assert.True(input.GearHover, "hover");
            Assert.False(input.Move(true), "same hover no repaint");
            Assert.True(input.Leave(), "leave repaints");
            Assert.False(input.GearHover, "no hover");
            Assert.False(input.Leave(), "leave again no repaint");
        }

        [Test]
        public static void PaintsEveryState()   // 모든 상태·테마·배율로 그린다. 비트맵 = 카드 + 그림자 여백
        {
            foreach (bool light in new[] { false, true })
            {
                foreach (double scale in new[] { 1.0, 1.5 })
                {
                    foreach (PanelContent c in AllStates(Lang.Ko))
                    {
                        PanelGeometry g = PanelPainter.Arrange(c, scale);
                        Padding margin = PopupPainter.ShadowMargin(PanelColors.Frame(c.State, light), scale);
                        using (Bitmap b = PanelPainter.Paint(c, g, false, light))
                        {
                            Assert.Equal(g.Card.Width + margin.Horizontal, b.Width, "width " + c.State);
                            Assert.Equal(g.Card.Height + margin.Vertical, b.Height, "height " + c.State);
                        }
                    }
                }
            }
        }

        [Test]
        public static void PaintsGearHoverAndDim()   // 톱니 호버는 버튼 자리만 바꾸고, 오래됨은 사용량 카드를 흐리게 그린다
        {
            PanelContent fresh = Build(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected, Lang.Ko);
            PanelGeometry g = PanelPainter.Arrange(fresh, 1.0);
            Padding margin = PopupPainter.ShadowMargin(PanelColors.Frame(fresh.State, false), 1.0);
            int gx = margin.Left + g.Gear.X + 2, gy = margin.Top + g.Gear.Y + 2;   // 버튼 모서리 안쪽(아이콘 밖)
            using (Bitmap plain = PanelPainter.Paint(fresh, g, false, false))
            using (Bitmap hover = PanelPainter.Paint(fresh, g, true, false))
            {
                Assert.False(plain.GetPixel(gx, gy) == hover.GetPixel(gx, gy), "gear hover background");
                int fx = margin.Left + 6, fy = margin.Top + (int)g.Footer.Y + 6;
                Assert.Equal(plain.GetPixel(fx, fy), hover.GetPixel(fx, fy), "rest of footer unchanged");
            }

            PanelContent stale = Build(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected, Lang.Ko);
            PanelGeometry sg = PanelPainter.Arrange(stale, 1.0);
            int cx = margin.Left + (int)sg.Meters.X + 4, cy = margin.Top + (int)sg.Meters.Y + 30;   // 카드 배경(글자·막대 밖)
            using (Bitmap dim = PanelPainter.Paint(stale, sg, false, false))
            {
                PanelContent undimmed = Build(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected, Lang.Ko);
                undimmed.Dim = false;
                using (Bitmap full = PanelPainter.Paint(undimmed, sg, false, false))
                {
                    Color d = dim.GetPixel(cx, cy), f = full.GetPixel(cx, cy);
                    Assert.True(Math.Abs(d.R - f.R) + Math.Abs(d.G - f.G) + Math.Abs(d.B - f.B) + Math.Abs(d.A - f.A) > 0, "dim changes the card");
                }
            }
        }
    }
}
