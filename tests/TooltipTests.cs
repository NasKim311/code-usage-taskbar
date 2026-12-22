using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace UsageBar.Tests
{
    // 6.4 툴팁 카드(D4): 줄 구성(8장 상태별 문구), 위치 계산, 위쪽 창 그리기.
    public static class TooltipTests
    {
        // 한국 시각 2026-12-14(월) 오후 1:40
        private static readonly long Now = UnixTime.FromUtc(new DateTime(2026, 12, 14, 4, 40, 0, DateTimeKind.Utc));
        private static readonly TimeZoneInfo Kst = TimeZoneInfo.CreateCustomTimeZone("UTC+9", TimeSpan.FromHours(9), "UTC+9", "UTC+9");
        private static readonly CultureInfo KoTime = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnTime = new CultureInfo("en-US", false);
        private const int Danger = 80;

        private static UsageSnapshot Snapshot(double five, long fiveIn, double seven, long sevenIn)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 180;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        private static TooltipContent Ko(UsageSnapshot s, ConnectionState connection)
        {
            return UsageFormatter.TooltipFor(s, connection, Now, Danger, Lang.Ko, KoTime, Kst);
        }

        private static TooltipContent En(UsageSnapshot s, ConnectionState connection)
        {
            return UsageFormatter.TooltipFor(s, connection, Now, Danger, Lang.En, EnTime, Kst);
        }

        // 줄을 "이름 | 값"(문구 줄은 문구만)으로 적고, 구분선은 "---"로 적는다.
        private static string Text(TooltipContent content)
        {
            var lines = new List<string>();
            foreach (TipRow row in content.Rows) lines.Add(row.Kind == TipRowKind.Message ? row.Label : row.Label + " | " + row.Value);
            if (content.Footer.Count > 0) lines.Add("---");
            lines.AddRange(content.Footer);
            return string.Join("\n", lines);
        }

        [Test]
        public static void CardKorean()   // 6.4 카드 예시(D4 결정: 남은 시간은 1h20m)
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            Assert.Equal(
                "5시간 한도 | 81% (1h20m)\n" +
                "초기화 | 오후 3:00\n" +
                "7일 한도 | 59% (3d4h)\n" +
                "초기화 | 12/17(목) 오후 5:40\n" +
                "---\n" +
                "마지막 갱신: 3분 전",
                Text(Ko(s, ConnectionState.Connected)), "ko");
        }

        [Test]
        public static void CardEnglish()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            Assert.Equal(
                "5-hour limit | 81% (1h20m)\n" +
                "Resets | 3:00 PM\n" +
                "7-day limit | 59% (3d4h)\n" +
                "Resets | Thu 12/17 5:40 PM\n" +
                "---\n" +
                "Last updated: 3 min ago",
                Text(En(s, ConnectionState.Connected)), "en");
        }

        [Test]
        public static void CardRowsCarryColorsAndGroups()   // 이름 색은 한도 색(단계), 7일 묶음 위에 2px
        {
            TooltipContent c = Ko(Snapshot(86, 4800, 100, 86400), ConnectionState.Connected);
            Assert.Equal(4, c.Rows.Count, "rows");
            Assert.Equal(TipRowKind.Limit, c.Rows[0].Kind, "5h limit row");
            Assert.True(c.Rows[0].FiveHour, "5h row is five-hour");
            Assert.Equal(BarLevel.Danger, c.Rows[0].Level, "5h danger");
            Assert.False(c.Rows[0].ValueMuted, "5h value is not muted");
            Assert.False(c.Rows[0].GroupStart, "5h starts no group gap");
            Assert.Equal(TipRowKind.Reset, c.Rows[1].Kind, "5h reset row");
            Assert.True(c.Rows[1].FiveHour, "5h reset row is five-hour");
            Assert.Equal(TipRowKind.Limit, c.Rows[2].Kind, "7d limit row");
            Assert.False(c.Rows[2].FiveHour, "7d row");
            Assert.Equal(BarLevel.Limit, c.Rows[2].Level, "7d limit");
            Assert.True(c.Rows[2].GroupStart, "7d group gap");
            Assert.Equal("100% (1d0h)", c.Rows[2].Value, "limit value");
            Assert.Equal(TipRowKind.Reset, c.Rows[3].Kind, "7d reset row");
            Assert.False(c.Rows[3].GroupStart, "7d reset row has no group gap");
            Assert.Equal(BarLevel.Normal, Ko(Snapshot(79.6, 4800, 10, 86400), ConnectionState.Connected).Rows[0].Level, "79.6 -> 79 normal");
        }

        [Test]
        public static void ValueFontRuns()   // 값 칸 글꼴(6.4, 11.1, D4 검토)
        {
            Func<string, bool, string> runs = (text, muted) =>
            {
                var parts = new List<string>();
                foreach (KeyValuePair<string, FontRole> run in TooltipPainter.ValueRuns(text, muted)) parts.Add(run.Value + "[" + run.Key + "]");
                return string.Join(" ", parts);
            };
            Assert.Equal("Mono[68% (1h20m)]", runs("68% (1h20m)", false), "number value");
            Assert.Equal("Korean[오후] Mono[ 3:00]", runs("오후 3:00", false), "Hangul run split");
            Assert.Equal("Mono[Thu 12/17 5:40 PM]", runs("Thu 12/17 5:40 PM", false), "English time is one Consolas run");
            Assert.Equal("Korean[정보 없음]", runs("정보 없음", true), "Korean muted value");
            Assert.Equal("Korean[초기화됨 (다음 응답 때 갱신)]", runs("초기화됨 (다음 응답 때 갱신)", true), "Korean muted value keeps one font");
            Assert.Equal("Latin[no data]", runs("no data", true), "English muted value is text font");
        }

        [Test]
        public static void CardValueFormats()   // 짧은 칸 표기는 미니 창과 같다(6.2, 결정 14)
        {
            Assert.Equal("10% (<1m)", Ko(Snapshot(10, 30, 10, 86400), ConnectionState.Connected).Rows[0].Value, "under a minute");
            Assert.Equal("10% (1h05m)", Ko(Snapshot(10, 3900, 10, 86400), ConnectionState.Connected).Rows[0].Value, "zero-padded minutes");
            Assert.Equal("10% (42m)", Ko(Snapshot(10, 42 * 60, 10, 86400), ConnectionState.Connected).Rows[0].Value, "minutes only");
            Assert.Equal("10% (6d23h)", Ko(Snapshot(10, 3600, 10, 7 * 86400 - 3600), ConnectionState.Connected).Rows[2].Value, "days");
            Assert.Equal("0% (1h00m)", Ko(Snapshot(0, 3600, 10, 86400), ConnectionState.Connected).Rows[0].Value, "zero percent");
        }

        [Test]
        public static void CardMessageStates()   // 8장: 문구 한 줄, 구분선 없음(6.4 D4 결정)
        {
            Assert.Equal("우클릭 → statusline 연결", Text(Ko(null, ConnectionState.NotConnected)), "not connected");
            Assert.Equal("연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다", Text(Ko(null, ConnectionState.Connected)), "connected, no data");
            Assert.Equal("구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)", Text(Ko(new UsageSnapshot(), ConnectionState.Connected)), "N/A");
            Assert.Equal("다시 연결 필요", Text(Ko(null, ConnectionState.PathMismatch)), "path mismatch, no data: reconnect only");
            Assert.Equal("구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)\n다시 연결 필요", Text(Ko(new UsageSnapshot(), ConnectionState.PathMismatch)), "N/A + path mismatch");

            TooltipContent c = Ko(null, ConnectionState.NotConnected);
            Assert.Equal(TipRowKind.Message, c.Rows[0].Kind, "message row");
            Assert.Equal(0, c.Footer.Count, "no separator");
            c = Ko(new UsageSnapshot(), ConnectionState.PathMismatch);
            Assert.Equal(TipRowKind.Message, c.Rows[1].Kind, "reconnect is a message row without separator");

            Assert.Equal("Right-click → Connect statusline", Text(En(null, ConnectionState.NotConnected)), "en not connected");
            Assert.Equal("Connected — shown after Claude Code gets a response", Text(En(null, ConnectionState.Connected)), "en connected, no data");
            Assert.Equal("No subscription usage info (not provided for API keys, Bedrock, etc.)", Text(En(new UsageSnapshot(), ConnectionState.Connected)), "en N/A");
            Assert.Equal("Reconnect needed", Text(En(null, ConnectionState.PathMismatch)), "en path mismatch, no data");
        }

        [Test]
        public static void CardMissingAndExpiredWindows()   // 한도 줄에 흐림 문구, 그 한도의 초기화 줄은 뺀다(6.4 D4 결정)
        {
            UsageSnapshot s = Snapshot(81.4, -1, 59, 3600);
            s.SevenDay = null;
            TooltipContent c = Ko(s, ConnectionState.PathMismatch);
            Assert.Equal(
                "5시간 한도 | 초기화됨 (다음 응답 때 갱신)\n" +
                "7일 한도 | 정보 없음\n" +
                "---\n" +
                "마지막 갱신: 3분 전\n" +
                "다시 연결 필요",
                Text(c), "ko");
            Assert.Equal(BarLevel.Muted, c.Rows[0].Level, "expired label is gray");
            Assert.True(c.Rows[0].ValueMuted, "expired value is muted");
            Assert.Equal(BarLevel.None, c.Rows[1].Level, "missing label is gray");
            Assert.True(c.Rows[1].ValueMuted, "missing value is muted");
            Assert.True(c.Rows[1].GroupStart, "7d group gap stays");
            Assert.Equal(
                "5-hour limit | reset (updates on next response)\n" +
                "7-day limit | no data\n" +
                "---\n" +
                "Last updated: 3 min ago\n" +
                "Reconnect needed",
                Text(En(s, ConnectionState.PathMismatch)), "en");

            s = Snapshot(10, 3600, 20, -5);
            s.FiveHour = null;
            Assert.Equal("5시간 한도 | 정보 없음\n7일 한도 | 초기화됨 (다음 응답 때 갱신)\n---\n마지막 갱신: 3분 전", Text(Ko(s, ConnectionState.Connected)), "only 7d expired");
        }

        [Test]
        public static void LastUpdatedWording()   // 마지막 갱신(결정 5)
        {
            UsageSnapshot s = Snapshot(10, 3600, 10, 86400);
            s.UpdatedAt = Now - 10;
            Assert.Equal("마지막 갱신: 방금", Ko(s, ConnectionState.Connected).Footer[0], "just now ko");
            Assert.Equal("Last updated: just now", En(s, ConnectionState.Connected).Footer[0], "just now en");
            s.UpdatedAt = Now - 2 * 3600;
            Assert.Equal("마지막 갱신: 2시간 전", Ko(s, ConnectionState.Connected).Footer[0], "hours ko");
            Assert.Equal("Last updated: 2 h ago", En(s, ConnectionState.Connected).Footer[0], "hours en");
            s.UpdatedAt = Now - 3 * 86400;
            Assert.Equal("마지막 갱신: 3일 전", Ko(s, ConnectionState.Connected).Footer[0], "days ko");
            Assert.Equal("Last updated: 3 d ago", En(s, ConnectionState.Connected).Footer[0], "days en");
        }

        [Test]
        public static void RemainingSentenceWording()   // 문장 속 남은 시간(패널 경고 띠, 6.4·6.7). 내림, 0인 뒤 단위는 생략(결정 5)
        {
            Assert.Equal("1분 안에", UsageFormatter.RemainingSentence(Lang.Ko, 30), "under a minute");
            Assert.Equal("1시간 20분 후", UsageFormatter.RemainingSentence(Lang.Ko, 4800), "hours and minutes");
            Assert.Equal("2시간 후", UsageFormatter.RemainingSentence(Lang.Ko, 2 * 3600 + 59), "zero minutes omitted");
            Assert.Equal("42분 후", UsageFormatter.RemainingSentence(Lang.Ko, 42 * 60), "minutes only");
            Assert.Equal("3일 4시간 후", UsageFormatter.RemainingSentence(Lang.Ko, 3 * 86400 + 4 * 3600), "days and hours");
            Assert.Equal("3일 후", UsageFormatter.RemainingSentence(Lang.Ko, 3 * 86400 + 1800), "zero hours omitted");
            Assert.Equal("in <1m", UsageFormatter.RemainingSentence(Lang.En, 30), "en under a minute");
            Assert.Equal("in 1h 20m", UsageFormatter.RemainingSentence(Lang.En, 4800), "en hours and minutes");
            Assert.Equal("in 2h", UsageFormatter.RemainingSentence(Lang.En, 2 * 3600), "en zero minutes omitted");
            Assert.Equal("in 42m", UsageFormatter.RemainingSentence(Lang.En, 42 * 60), "en minutes only");
            Assert.Equal("in 3d 4h", UsageFormatter.RemainingSentence(Lang.En, 3 * 86400 + 4 * 3600), "en days and hours");
            Assert.Equal("in 3d", UsageFormatter.RemainingSentence(Lang.En, 3 * 86400), "en zero hours omitted");
        }

        // ── 위치 계산(6.4 D4 결정: 오른쪽 끝을 미니 창에 맞추고 작업표시줄에서 10px, 작업 영역 안) ──

        [Test]
        public static void PlacesAboveBottomTaskbar()
        {
            var monitor = new PxRect(0, 0, 1920, 1080);
            var taskbar = new PxRect(0, 1032, 1920, 1080);
            var work = new PxRect(0, 0, 1920, 1032);
            var anchor = new PxRect(1500, 1032, 1671, 1080);
            Assert.Equal(new PxRect(1465, 889, 1671, 1022), PopupLayout.Place(anchor, taskbar, monitor, work, 206, 133, 10), "above, right edges aligned");
            // 자동 숨김: 작업 영역이 모니터 전체여도 작업표시줄 위에 둔다.
            Assert.Equal(new PxRect(1465, 889, 1671, 1022), PopupLayout.Place(anchor, taskbar, monitor, monitor, 206, 133, 10), "auto-hide");
            // 150%: 72px 작업표시줄, 간격 15px
            var tall = new PxRect(0, 1528, 2560, 1600);
            Assert.Equal(new PxRect(1891, 1313, 2200, 1513), PopupLayout.Place(new PxRect(1913, 1528, 2200, 1600), tall, new PxRect(0, 0, 2560, 1600), new PxRect(0, 0, 2560, 1528), 309, 200, 15), "150%");
        }

        [Test]
        public static void PlacesBelowTopTaskbar()
        {
            var monitor = new PxRect(0, 0, 1920, 1080);
            var taskbar = new PxRect(0, 0, 1920, 48);
            var work = new PxRect(0, 48, 1920, 1080);
            Assert.Equal(new PxRect(1465, 58, 1671, 191), PopupLayout.Place(new PxRect(1500, 0, 1671, 48), taskbar, monitor, work, 206, 133, 10), "below");
        }

        [Test]
        public static void StaysInsideWorkArea()
        {
            var monitor = new PxRect(-1920, 0, 0, 1080);   // 왼쪽 보조 모니터(음수 좌표)
            var taskbar = new PxRect(-1920, 1032, 0, 1080);
            var work = new PxRect(-1920, 0, 0, 1032);
            Assert.Equal(new PxRect(-1920, 889, -1714, 1022), PopupLayout.Place(new PxRect(-1900, 1032, -1820, 1080), taskbar, monitor, work, 206, 133, 10), "pulled right into the work area");
            Assert.Equal(new PxRect(-206, 889, 0, 1022), PopupLayout.Place(new PxRect(-120, 1032, 50, 1080), taskbar, monitor, work, 206, 133, 10), "pulled left into the work area");
            Assert.Equal(new PxRect(-1920, 0, -1514, 2000), PopupLayout.Place(new PxRect(-1600, 1032, -1514, 1080), taskbar, monitor, work, 406, 2000, 10), "taller than the work area: top edge");
        }

        // ── 위쪽 창 그리기(결정 9) ──

        [Test]
        public static void TooltipStylesFollowSpec()   // 6.4 다크, 라이트는 패널 라이트 색과 메뉴 구분선 라이트(D4 결정)
        {
            PopupStyle dark = PopupStyle.Tooltip(false);
            Assert.Equal(Color.FromArgb(240, 38, 38, 38), dark.Background, "dark background 0.94");
            Assert.Equal(Color.FromArgb(26, 255, 255, 255), dark.Border, "dark border 0.10");
            Assert.Equal(Color.FromArgb(20, 255, 255, 255), dark.Separator, "dark separator 0.08");
            Assert.Equal(8f, dark.Radius, "radius");
            Assert.Equal(10f, dark.ShadowY, "dark shadow y");
            Assert.Equal(24f, dark.ShadowBlur, "dark shadow blur");
            Assert.Equal(Color.FromArgb(115, 0, 0, 0), dark.Shadow, "dark shadow 0.45");
            PopupStyle light = PopupStyle.Tooltip(true);
            Assert.Equal(Color.FromArgb(240, 250, 250, 250), light.Background, "light background 0.94");
            Assert.Equal(Color.FromArgb(20, 0, 0, 0), light.Border, "light border 0.08");
            Assert.Equal(Color.FromArgb(20, 0, 0, 0), light.Separator, "light separator 0.08");
            Assert.Equal(16f, light.ShadowY, "light shadow y");
            Assert.Equal(40f, light.ShadowBlur, "light shadow blur");
            Assert.Equal(Color.FromArgb(36, 0, 0, 0), light.Shadow, "light shadow 0.14");
        }

        [Test]
        public static void ShadowMarginHoldsTheBlur()   // 표준편차 blur/2, 3 표준편차까지
        {
            Assert.Equal(new Padding(36, 26, 36, 46), PopupPainter.ShadowMargin(PopupStyle.TooltipDark, 1.0), "dark 100%");
            Assert.Equal(new Padding(54, 39, 54, 69), PopupPainter.ShadowMargin(PopupStyle.TooltipDark, 1.5), "dark 150%");
            Assert.Equal(new Padding(60, 44, 60, 76), PopupPainter.ShadowMargin(PopupStyle.TooltipLight, 1.0), "light 100%");
        }

        [Test]
        public static void CardShadowStaysOutside()   // CSS box-shadow: 카드 안은 칠하지 않는다
        {
            using (Bitmap bitmap = PopupPainter.Paint(new Size(206, 133), PopupStyle.TooltipDark, 1.0, null))
            {
                Assert.Equal(278, bitmap.Width, "width with margins");
                Assert.Equal(205, bitmap.Height, "height with margins");
                Assert.Equal(Color.FromArgb(240, 38, 38, 38).ToArgb(), bitmap.GetPixel(36 + 103, 26 + 66).ToArgb(), "card center is the background only");
                Color below = bitmap.GetPixel(36 + 103, 26 + 133 + 10);
                Assert.True(below.A > 40 && below.R == 0 && below.G == 0 && below.B == 0, "shadow below the card: " + below);
                Assert.Equal(0, bitmap.GetPixel(0, 0).A, "corner is clear");
                Assert.Equal(0, bitmap.GetPixel(bitmap.Width - 1, bitmap.Height - 1).A, "far corner is clear");
            }
        }

        [Test]
        public static void BlurKeepsTheTotal()   // 상자 흐림 세 번: 여백 안에서는 합이 그대로다
        {
            const int w = 61, h = 61;
            var values = new float[w * h];
            values[30 * w + 30] = 1;
            PopupPainter.Blur(values, w, h, 6);
            float sum = 0;
            foreach (float v in values) sum += v;
            Assert.True(Math.Abs(sum - 1) < 1e-3, "sum " + sum);
            Assert.True(values[30 * w + 30] > values[30 * w + 36] && values[30 * w + 36] > values[30 * w + 42], "falls off from the center");
            Assert.True(Math.Abs(values[30 * w + 24] - values[30 * w + 36]) < 1e-6, "symmetric");
        }

        // ── 카드 크기(6.4 치수, 시안 `_2` 실측 줄 상자) ──

        [Test]
        public static void CardSizeMatchesMockup()
        {
            TooltipContent normal = Ko(Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600), ConnectionState.Connected);
            Assert.Equal(new Size(206, 133), TooltipPainter.Measure(normal, 1.0), "100%: mockup 206 x 133.375");
            Assert.Equal(new Size(309, 200), TooltipPainter.Measure(normal, 1.5), "150%");
            Assert.Equal(38, TooltipPainter.Measure(Ko(null, ConnectionState.Connected), 1.0).Height, "one message line");
            Assert.Equal(60, TooltipPainter.Measure(Ko(new UsageSnapshot(), ConnectionState.PathMismatch), 1.0).Height, "two message lines");
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 86400);
            Assert.Equal(152, TooltipPainter.Measure(Ko(s, ConnectionState.PathMismatch), 1.0).Height, "two footer lines");
            Assert.Equal(10, TooltipPainter.Gap, "gap from the taskbar");
        }

        [Test]
        public static void CardGrowsForLongText()   // 내용이 길면 늘어나고, 이름과 값 사이는 12px 이상(D4 결정)
        {
            Assert.True(TooltipPainter.Measure(En(new UsageSnapshot(), ConnectionState.Connected), 1.0).Width > 206, "long english message");
            Assert.True(TooltipPainter.Measure(Ko(null, ConnectionState.Connected), 1.0).Width > 206, "long korean message");
            UsageSnapshot s = Snapshot(81.4, -1, 59, 3600);
            Size expired = TooltipPainter.Measure(En(s, ConnectionState.Connected), 1.0);
            Assert.True(expired.Width > 206, "long value grows the card: " + expired);
            Assert.True(TooltipPainter.RowWidth(En(s, ConnectionState.Connected).Rows[0], 1.0) + 26 <= expired.Width, "label + 12 + value fits");
        }

        [Test]
        public static void PaintsEveryState()   // 모든 상태 × 다크·라이트 × 배율에서 예외 없이 카드 + 그림자 크기로 그린다
        {
            UsageSnapshot expired = Snapshot(81.4, -1, 59, 3600);
            expired.SevenDay = null;
            var contents = new List<TooltipContent>
            {
                Ko(Snapshot(81.4, 4800, 59, 86400), ConnectionState.Connected),
                Ko(Snapshot(100, 4800, 86, 86400), ConnectionState.Connected),
                Ko(expired, ConnectionState.PathMismatch),
                Ko(null, ConnectionState.NotConnected),
                Ko(new UsageSnapshot(), ConnectionState.PathMismatch),
                En(Snapshot(81.4, 4800, 59, 86400), ConnectionState.Connected),
            };
            foreach (TooltipContent content in contents)
            {
                foreach (bool light in new[] { false, true })
                {
                    // 실제로 그리는 배율은 모니터 배율 × 1.3이다(6장 앞 글자 크기 키움).
                    foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75, PopupLayout.ZoomedScale(1.0), PopupLayout.ZoomedScale(1.25), PopupLayout.ZoomedScale(1.5), PopupLayout.ZoomedScale(1.75) })
                    {
                        Size card = TooltipPainter.Measure(content, scale);
                        Padding margin = PopupPainter.ShadowMargin(PopupStyle.Tooltip(light), scale);
                        using (Bitmap bitmap = TooltipPainter.Paint(content, BarTheme.For(light), scale))
                        {
                            Assert.Equal(card.Width + margin.Horizontal, bitmap.Width, "width " + scale);
                            Assert.Equal(card.Height + margin.Vertical, bitmap.Height, "height " + scale);
                        }
                    }
                }
            }
        }
    }
}
