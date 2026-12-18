using System;
using System.Globalization;

namespace UsageBar.Tests
{
    public static class UsageFormatterTests
    {
        // 한국 시각 2026-12-14(월) 오후 1:40
        private static readonly long Now = UnixTime.FromUtc(new DateTime(2026, 12, 14, 4, 40, 0, DateTimeKind.Utc));
        private static readonly TimeZoneInfo Kst = TimeZoneInfo.CreateCustomTimeZone("UTC+9", TimeSpan.FromHours(9), "UTC+9", "UTC+9");
        private static readonly CultureInfo KoTime = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnTime = new CultureInfo("en-US", false);

        private static UsageSnapshot Snapshot(double five, long fiveIn, double seven, long sevenIn)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 180;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        [Test]
        public static void DisplayPercentFloors()
        {
            Assert.Equal(79, UsageFormatter.DisplayPercent(79.6), "79.6");
            Assert.Equal(99, UsageFormatter.DisplayPercent(99.9), "99.9");
            Assert.Equal(100, UsageFormatter.DisplayPercent(100), "100");
            Assert.Equal(100, UsageFormatter.DisplayPercent(103.2), "over 100 is clamped");
            Assert.Equal(100, UsageFormatter.DisplayPercent(1e308), "huge value is clamped");
        }

        [Test]
        public static void LevelBoundaries()   // 6.3: 평소 < danger ≤ 위험 < 100 = 한도 도달. warn은 색을 바꾸지 않는다
        {
            Assert.Equal(BarLevel.Normal, UsageFormatter.LevelFor(UsageFormatter.DisplayPercent(49.9), 80), "49.9");
            Assert.Equal(BarLevel.Normal, UsageFormatter.LevelFor(50, 80), "50 stays normal (warn does not recolor)");
            Assert.Equal(BarLevel.Normal, UsageFormatter.LevelFor(UsageFormatter.DisplayPercent(79.6), 80), "79.6 -> 79 normal");
            Assert.Equal(BarLevel.Danger, UsageFormatter.LevelFor(80, 80), "80");
            Assert.Equal(BarLevel.Danger, UsageFormatter.LevelFor(UsageFormatter.DisplayPercent(99.9), 80), "99.9 -> 99 danger");
            Assert.Equal(BarLevel.Limit, UsageFormatter.LevelFor(100, 80), "100");
            Assert.Equal(BarLevel.Normal, UsageFormatter.LevelFor(99, 100), "danger 100: 99 normal");
            Assert.Equal(BarLevel.Limit, UsageFormatter.LevelFor(100, 100), "danger 100: 100 is the limit");
        }

        [Test]
        public static void RemainingBoundaries()
        {
            Assert.Equal("<1m", UsageFormatter.Remaining(Now + 59, Now), "59s");
            Assert.Equal("1m", UsageFormatter.Remaining(Now + 60, Now), "60s");
            Assert.Equal("59m", UsageFormatter.Remaining(Now + 3599, Now), "59m59s");
            Assert.Equal("1h00m", UsageFormatter.Remaining(Now + 3600, Now), "1h");
            Assert.Equal("3h05m", UsageFormatter.Remaining(Now + 3 * 3600 + 5 * 60, Now), "two-digit minutes");
            Assert.Equal("23h59m", UsageFormatter.Remaining(Now + 23 * 3600 + 59 * 60, Now), "23h59m");
            Assert.Equal("1d0h", UsageFormatter.Remaining(Now + 86400, Now), "24h");
            Assert.Equal("5d2h", UsageFormatter.Remaining(Now + 5 * 86400 + 2 * 3600 + 59 * 60, Now), "floor");
            Assert.Equal("—", UsageFormatter.Remaining(Now, Now), "reset time reached");
            Assert.Equal("—", UsageFormatter.Remaining(0, Now), "unknown");
        }

        [Test]
        public static void StaleAfterStaleMinutesOnlyWithValues()   // (결정 3)
        {
            UsageSnapshot s = Snapshot(10, 3600, 10, 86400);
            s.UpdatedAt = Now - 1799;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "29m59s");
            s.UpdatedAt = Now - 1800;
            Assert.True(UsageFormatter.IsStale(s, Now, 30), "30m");
            s.Available = false;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "N/A is never dimmed");
            Assert.False(UsageFormatter.IsStale(null, Now, 30), "no data is never dimmed");
            s.Available = true;
            s.FiveHour = null;
            Assert.True(UsageFormatter.IsStale(s, Now, 30), "one window left still dims");
            s.SevenDay = null;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "both windows empty is no data");
        }

        [Test]
        public static void ViewsFollowStateTable()   // 8장
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            WindowView five = UsageFormatter.View("5h", s, s.FiveHour, Now, 80);
            Assert.Equal("5h", five.Label, "label");
            Assert.Equal("81%", five.PercentText, "normal percent");
            Assert.Equal("1h20m", five.Remaining, "normal remaining");
            Assert.Equal(BarLevel.Danger, five.Level, "danger");
            Assert.Equal(0.81, five.BarFraction, "bar");
            Assert.True(five.HasFill, "normal value fills the bar");
            Assert.False(five.Gray, "normal text is not gray");

            WindowView noData = UsageFormatter.View("5h", null, null, Now, 80);
            Assert.Equal("--", noData.PercentText, "no data");
            Assert.Null(noData.Remaining, "no data has no remaining time");
            Assert.Equal(BarLevel.None, noData.Level, "no data level");
            Assert.Equal(0.0, noData.BarFraction, "no data bar fraction");
            Assert.False(noData.HasFill, "no data bar empty");
            Assert.True(noData.Gray, "no data text gray (8장 흐림 색)");
            var na = new UsageSnapshot();
            WindowView naView = UsageFormatter.View("5h", na, null, Now, 80);
            Assert.Equal("N/A", naView.PercentText, "N/A");
            Assert.Equal(WindowStatus.NotAvailable, naView.Status, "N/A status");
            Assert.Null(naView.Remaining, "N/A has no remaining time");
            Assert.Equal(BarLevel.None, naView.Level, "N/A level");
            Assert.False(naView.HasFill, "N/A bar empty");
            Assert.True(naView.Gray, "N/A text gray");

            s.FiveHour = new LimitWindow(81.4, Now - 1);
            WindowView expired = UsageFormatter.View("5h", s, s.FiveHour, Now, 80);
            Assert.Equal("0%", expired.PercentText, "expired percent");
            Assert.Equal("—", expired.Remaining, "expired remaining dash");
            Assert.Equal(BarLevel.Muted, expired.Level, "expired level gray");
            Assert.Equal(0.0, expired.BarFraction, "expired bar empty");
            Assert.False(expired.HasFill, "expired bar empty");
            Assert.True(expired.Gray, "expired text gray");

            s.SevenDay = null;
            WindowView oneNull = UsageFormatter.View("7d", s, s.SevenDay, Now, 80);
            Assert.Equal("--", oneNull.PercentText, "one window null");
            Assert.Equal(BarLevel.None, oneNull.Level, "one window null level");
            Assert.Equal(0.0, oneNull.BarFraction, "one window null bar fraction");
        }

        [Test]
        public static void Over100IsClampedInBarAndText()
        {
            UsageSnapshot s = Snapshot(103.2, 3600, 0, 3600);
            WindowView v = UsageFormatter.View("5h", s, s.FiveHour, Now, 80);
            Assert.Equal(1.0, v.BarFraction, "bar clamped");
            Assert.Equal("100%", v.PercentText, "text clamped to 100");
            Assert.Equal("1h00m", v.Remaining, "remaining");
            Assert.Equal(BarLevel.Limit, v.Level, "limit level from clamped value");
        }

        [Test]
        public static void StatusLineTextForEachState()
        {
            Assert.Equal("5h 81% · 7d 59%", UsageFormatter.StatusLineText(Snapshot(81.4, 4800, 59, 90000), Now), "normal");
            Assert.Equal("5h -- · 7d --", UsageFormatter.StatusLineText(null, Now), "no data");
            Assert.Equal("5h N/A · 7d N/A", UsageFormatter.StatusLineText(new UsageSnapshot(), Now), "N/A");
            Assert.Equal("5h 0% · 7d 59%", UsageFormatter.StatusLineText(Snapshot(81.4, -1, 59, 90000), Now), "expired window");
        }

        [Test]
        public static void TooltipKorean()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            string expected =
                "5시간 한도: 81% · 오후 3:00 초기화 (1시간 20분 후)\r\n" +
                "7일 한도:  59% · 12/17(목) 오후 5:40 초기화 (3일 4시간 후)\r\n" +
                "마지막 갱신: 3분 전";
            Assert.Equal(expected, UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "ko");
        }

        [Test]
        public static void TooltipEnglish()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            string expected =
                "5-hour limit: 81% · resets 3:00 PM (in 1h 20m)\r\n" +
                "7-day limit: 59% · resets Thu 12/17 5:40 PM (in 3d 4h)\r\n" +
                "Last updated: 3 min ago";
            Assert.Equal(expected, UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en");
        }

        [Test]
        public static void TooltipWordingRules()   // (결정 5)
        {
            UsageSnapshot s = Snapshot(10, 30, 10, 2 * 3600);
            s.UpdatedAt = Now - 10;
            string ko = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst);
            Assert.True(ko.Contains("(1분 안에)"), "under a minute: " + ko);
            Assert.True(ko.Contains("(2시간 후)"), "zero minutes omitted: " + ko);
            Assert.True(ko.EndsWith("마지막 갱신: 방금"), "just now: " + ko);
            string en = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst);
            Assert.True(en.Contains("(in <1m)") && en.Contains("(in 2h)") && en.EndsWith("Last updated: just now"), en);

            s = Snapshot(10, 42 * 60, 10, 3 * 86400);
            s.UpdatedAt = Now - 2 * 3600;
            ko = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst);
            Assert.True(ko.Contains("(42분 후)"), "minutes only: " + ko);
            Assert.True(ko.Contains("(3일 후)"), "zero hours omitted: " + ko);
            Assert.True(ko.EndsWith("마지막 갱신: 2시간 전"), "hours ago: " + ko);
            en = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst);
            Assert.True(en.Contains("(in 42m)") && en.Contains("(in 3d)") && en.EndsWith("Last updated: 2 h ago"), en);

            s.UpdatedAt = Now - 3 * 86400;
            Assert.True(UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst).EndsWith("마지막 갱신: 3일 전"), "days ago ko");
            Assert.True(UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst).EndsWith("Last updated: 3 d ago"), "days ago en");
        }

        [Test]
        public static void TooltipStates()
        {
            Assert.Equal("우클릭 → statusline 연결", UsageFormatter.Tooltip(null, ConnectionState.NotConnected, Now, Lang.Ko, KoTime, Kst), "not connected");
            Assert.Equal("연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다", UsageFormatter.Tooltip(null, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "connected, no data");
            Assert.Equal("구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)", UsageFormatter.Tooltip(new UsageSnapshot(), ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "N/A");
            UsageSnapshot s = Snapshot(81.4, -1, 59, 3600);
            s.SevenDay = null;
            string[] lines = UsageFormatter.Tooltip(s, ConnectionState.PathMismatch, Now, Lang.Ko, KoTime, Kst).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Equal("5시간 한도: 초기화됨 (다음 응답 때 갱신)", lines[0], "expired line");
            Assert.Equal("7일 한도:  정보 없음", lines[1], "null line");
            Assert.Equal("다시 연결 필요", lines[3], "path mismatch line");
            Assert.Equal("다시 연결 필요", UsageFormatter.Tooltip(null, ConnectionState.PathMismatch, Now, Lang.Ko, KoTime, Kst), "path mismatch, no data: reconnect only");

            Assert.Equal("Right-click → Connect statusline", UsageFormatter.Tooltip(null, ConnectionState.NotConnected, Now, Lang.En, EnTime, Kst), "en not connected");
            Assert.Equal("Connected — shown after Claude Code gets a response", UsageFormatter.Tooltip(null, ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en connected, no data");
            Assert.Equal("No subscription usage info (not provided for API keys, Bedrock, etc.)", UsageFormatter.Tooltip(new UsageSnapshot(), ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en N/A");
            Assert.Equal("Reconnect needed", UsageFormatter.Tooltip(null, ConnectionState.PathMismatch, Now, Lang.En, EnTime, Kst), "en path mismatch, no data");
            string[] enLines = UsageFormatter.Tooltip(s, ConnectionState.PathMismatch, Now, Lang.En, EnTime, Kst).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Equal("5-hour limit: reset (updates on next response)", enLines[0], "en expired line");
            Assert.Equal("7-day limit: no data", enLines[1], "en null line");
            Assert.Equal("Reconnect needed", enLines[3], "en path mismatch line");
        }

        [Test]
        public static void LanguageResolution()
        {
            Assert.Equal(Lang.Ko, Localization.Resolve("auto", new CultureInfo("ko-KR")), "auto ko");
            Assert.Equal(Lang.En, Localization.Resolve("auto", new CultureInfo("en-US")), "auto en");
            Assert.Equal(Lang.En, Localization.Resolve("auto", new CultureInfo("ja-JP")), "auto other");
            Assert.Equal(Lang.Ko, Localization.Resolve("ko", new CultureInfo("en-US")), "forced ko");
            Assert.Equal(Lang.En, Localization.Resolve("en", new CultureInfo("ko-KR")), "forced en");
        }
    }
}
