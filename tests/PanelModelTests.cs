using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace UsageBar.Tests
{
    // 6.7 패널 내용(D6): 상태 우선순위, 부제·칩·경고 띠·정보 칸 문구와 채우기, 정상·주의 단계, 경로 불일치 줄.
    // 색은 다크 테마로 풀어 적는다(6.3·6.7 값).
    public static class PanelModelTests
    {
        // 한국 시각 2026-12-14(월) 오후 1:40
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

        private static AppConfig Config(int warn, int danger, int staleMinutes)
        {
            var config = new AppConfig();
            config.Warn = warn;
            config.Danger = danger;
            config.StaleMinutes = staleMinutes;
            return config;
        }

        private static PanelContent Ko(UsageSnapshot s, ConnectionState connection)
        {
            return PanelModel.Build(s, connection, Now, Config(50, 80, 30), Lang.Ko, KoTime, Kst);
        }

        private static PanelContent En(UsageSnapshot s, ConnectionState connection)
        {
            return PanelModel.Build(s, connection, Now, Config(50, 80, 30), Lang.En, EnTime, Kst);
        }

        private static string Hex(Color c)
        {
            string rgb = c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            return c.A == 255 ? "#" + rgb : "#" + c.A.ToString("X2") + rgb;
        }

        // 패널 내용을 줄 단위로 적는다. 값 색은 다크 테마로 푼다.
        private static string Dump(PanelContent c)
        {
            BarTheme dark = BarTheme.Dark;
            var lines = new List<string>();
            lines.Add("state " + c.State);
            lines.Add("badge " + c.Badge + (c.Badge == PanelIcon.None ? "" : " " + c.BadgeTone));
            lines.Add("title " + c.Title);
            lines.Add("sub " + c.Subtitle);
            lines.Add("chip " + c.Chip + " " + c.ChipTone);
            foreach (PanelBand band in c.Bands) lines.Add("band " + band.Kind + " " + (band.Title == null ? "" : band.Title + " / ") + band.Text);
            foreach (PanelMeter m in new[] { c.Five, c.Seven })
            {
                lines.Add("meter " + m.Name + (m.NameMuted ? " (muted)" : "") + " | " + m.Value + " " + Hex(PanelColors.MeterValue(dark, m))
                    + " bar " + (int)Math.Round(m.Fraction * 100) + (m.Suffix == null ? "" : " | " + m.Suffix));
            }
            if (c.Dim) lines.Add("dim");
            foreach (PanelCell cell in c.Cells) lines.Add("cell " + cell.Name + " | " + cell.Value + " " + Hex(PanelColors.CellValue(dark, cell)));
            lines.Add("foot " + c.FooterLabel + (c.FooterValue == null ? "" : " | " + c.FooterValue) + (c.FooterMuted ? " (muted)" : ""));
            return string.Join("\n", lines);
        }

        [Test]
        public static void NormalKorean()   // 6.7 평소: 배지 없음, 정보 칸 2칸(5h 시각 / 7d 날짜 시각)
        {
            Assert.Equal(
                "state Normal\n" +
                "badge None\n" +
                "title UsageBar 모니터\n" +
                "sub 5시간 · 7일 구독 한도\n" +
                "chip 주의 단계 Blue\n" +
                "meter 5시간 한도 | 68% #FFFFFF bar 68 | · 1h20m 남음\n" +
                "meter 7일 한도 | 41% #FFFFFF bar 41 | · 3d4h 남음\n" +
                "cell 5h 초기화 시각 | 오후 3:00 #60CDFF\n" +
                "cell 7d 초기화 시각 | 12/17(목) 오후 5:40 #6CCB5F\n" +
                "foot 마지막 갱신 | 3분 전",
                Dump(Ko(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected)), "normal");
        }

        [Test]
        public static void ChipFollowsWarn()   // 6.3·6.7: 표시 사용률 중 큰 값이 warn 미만이면 정상, 이상이면 주의 단계
        {
            Assert.Equal("정상", Ko(Snap(49.9, 4800, 10, ThreeDaysFour, 180), ConnectionState.Connected).Chip, "49.9 floors to 49");
            Assert.Equal("주의 단계", Ko(Snap(50, 4800, 10, ThreeDaysFour, 180), ConnectionState.Connected).Chip, "5h at warn");
            Assert.Equal("주의 단계", Ko(Snap(10, 4800, 50, ThreeDaysFour, 180), ConnectionState.Connected).Chip, "7d at warn");
            PanelContent raised = PanelModel.Build(Snap(55, 4800, 10, ThreeDaysFour, 180), ConnectionState.Connected, Now, Config(60, 80, 30), Lang.Ko, KoTime, Kst);
            Assert.Equal("정상", raised.Chip, "warn from config");
            Assert.Equal(PanelTone.Blue, raised.ChipTone, "normal chip is blue");
            UsageSnapshot fiveEmpty = Snap(10, 4800, 70, ThreeDaysFour, 180);
            fiveEmpty.FiveHour = null;
            Assert.Equal("주의 단계", Ko(fiveEmpty, ConnectionState.Connected).Chip, "only values count");
        }

        [Test]
        public static void DangerKorean()   // 6.7 위험: {한도}·{danger} 채우기, 띠 문장, 정보 칸 3칸(7d는 날짜만)
        {
            Assert.Equal(
                "state Danger\n" +
                "badge Warning Amber\n" +
                "title UsageBar 모니터\n" +
                "sub 5시간 사용량 80% 임계치 도달\n" +
                "chip 한도 임박 Amber\n" +
                "band Danger 5시간 한도의 86%를 사용했습니다. 28분 후 초기화됩니다.\n" +
                "meter 5시간 한도 | 86% #F7B93E bar 86 | · 28m 남음\n" +
                "meter 7일 한도 | 48% #FFFFFF bar 48 | · 3d4h 남음\n" +
                "cell 5h 초기화 | 오후 2:08 #F7B93E\n" +
                "cell 7d 초기화 | 12/17(목) #6CCB5F\n" +
                "cell 사용률 단계 | 위험 #F7B93E\n" +
                "foot 마지막 갱신 | 3분 전",
                Dump(Ko(Snap(86.4, 1680, 48, ThreeDaysFour, 180), ConnectionState.Connected)), "danger");
        }

        [Test]
        public static void DangerSevenDayUsesConfig()   // 7일만 위험이면 {한도}는 7일, {danger}는 config 값
        {
            PanelContent c = PanelModel.Build(Snap(40, 4800, 76, ThreeDaysFour, 180), ConnectionState.Connected, Now, Config(50, 75, 30), Lang.Ko, KoTime, Kst);
            Assert.Equal(
                "state Danger\n" +
                "badge Warning Amber\n" +
                "title UsageBar 모니터\n" +
                "sub 7일 사용량 75% 임계치 도달\n" +
                "chip 한도 임박 Amber\n" +
                "band Danger 7일 한도의 76%를 사용했습니다. 3일 4시간 후 초기화됩니다.\n" +
                "meter 5시간 한도 | 40% #FFFFFF bar 40 | · 1h20m 남음\n" +
                "meter 7일 한도 | 76% #F7B93E bar 76 | · 3d4h 남음\n" +
                "cell 5h 초기화 | 오후 3:00 #60CDFF\n" +
                "cell 7d 초기화 | 12/17(목) #F7B93E\n" +
                "cell 사용률 단계 | 위험 #F7B93E\n" +
                "foot 마지막 갱신 | 3분 전",
                Dump(c), "danger 7d");
        }

        [Test]
        public static void LimitFiveHourKorean()   // 6.7 한도 도달: 띠 제목·설명, 정보 칸(초기화 예정 / 남은 대기 / 다른 한도 초기화)
        {
            Assert.Equal(
                "state Limit\n" +
                "badge Lock Red\n" +
                "title UsageBar 모니터\n" +
                "sub 5시간 한도 초과\n" +
                "chip 일시 중지됨 Red\n" +
                "band Limit 5시간 한도에 도달했습니다 / 오후 3:00 (1시간 20분 후) 자동 초기화됩니다\n" +
                "meter 5시간 한도 | 100% #FF6B6B bar 100 | · 1h20m 후 재개\n" +
                "meter 7일 한도 | 54% #FFFFFF bar 54 | · 3d4h 남음\n" +
                "cell 초기화 예정 | 오후 3:00 #FFD1D1\n" +
                "cell 남은 대기 | 1h20m #FFFFFF\n" +
                "cell 7d 초기화 | 3d4h #6CCB5F\n" +
                "foot 마지막 갱신 | 3분 전",
                Dump(Ko(Snap(100, 4800, 54, ThreeDaysFour, 180), ConnectionState.Connected)), "limit 5h");
        }

        [Test]
        public static void LimitSevenDayKorean()   // 7일 한도 도달: 띠는 날짜와 시각, 3칸 정보 칸은 날짜만(위험의 7d 칸과 같다)
        {
            Assert.Equal(
                "state Limit\n" +
                "badge Lock Red\n" +
                "title UsageBar 모니터\n" +
                "sub 7일 한도 초과\n" +
                "chip 일시 중지됨 Red\n" +
                "band Limit 7일 한도에 도달했습니다 / 12/17(목) 오후 5:40 (3일 4시간 후) 자동 초기화됩니다\n" +
                "meter 5시간 한도 | 40% #FFFFFF bar 40 | · 1h20m 남음\n" +
                "meter 7일 한도 | 100% #FF6B6B bar 100 | · 3d4h 후 재개\n" +
                "cell 초기화 예정 | 12/17(목) #FFD1D1\n" +
                "cell 남은 대기 | 3d4h #FFFFFF\n" +
                "cell 5h 초기화 | 1h20m #60CDFF\n" +
                "foot 마지막 갱신 | 3분 전",
                Dump(Ko(Snap(40, 4800, 100, ThreeDaysFour, 180), ConnectionState.Connected)), "limit 7d");
        }

        [Test]
        public static void LimitThirdCell()   // 두 한도가 같은 단계면 5시간. 다른 한도가 값 없음·추정값이면 세 번째 칸은 —(흐림)
        {
            PanelContent both = Ko(Snap(100, 4800, 100, ThreeDaysFour, 180), ConnectionState.Connected);
            Assert.Equal("5시간 한도 초과", both.Subtitle, "both at 100 uses 5h");
            Assert.Equal("7d 초기화 | 3d4h #FF6B6B", CellText(both.Cells[2]), "other limit at 100 is red");

            UsageSnapshot sevenEmpty = Snap(100, 4800, 54, ThreeDaysFour, 180);
            sevenEmpty.SevenDay = null;
            Assert.Equal("7d 초기화 | — #8A8A8A", CellText(Ko(sevenEmpty, ConnectionState.Connected).Cells[2]), "other limit empty");

            UsageSnapshot sevenReset = Snap(100, 4800, 54, ThreeDaysFour, 180);
            sevenReset.SevenDay = new LimitWindow(54, Now - 60);
            Assert.Equal("7d 초기화 | — #8A8A8A", CellText(Ko(sevenReset, ConnectionState.Connected).Cells[2]), "other limit estimated");
        }

        private static string CellText(PanelCell cell)
        {
            return cell.Name + " | " + cell.Value + " " + Hex(PanelColors.CellValue(BarTheme.Dark, cell));
        }

        [Test]
        public static void StatePriority()   // 6.7 표: 위에 있는 상태가 우선한다
        {
            UsageSnapshot fiveReset = Snap(90, -60, 85, ThreeDaysFour, 180);
            UsageSnapshot sevenReset = Snap(85, 4800, 90, -60, 180);
            UsageSnapshot resetStale = Snap(90, -60, 40, ThreeDaysFour, 2400);
            var notAvailable = new UsageSnapshot();
            notAvailable.UpdatedAt = Now - 7200;
            notAvailable.Available = false;
            Assert.Equal(PanelState.Limit, Ko(Snap(100, 4800, 85, ThreeDaysFour, 180), ConnectionState.Connected).State, "limit over danger");
            Assert.Equal(PanelState.Limit, Ko(Snap(85, 4800, 100, ThreeDaysFour, 180), ConnectionState.Connected).State, "7d limit over 5h danger");
            Assert.Equal(PanelState.Danger, Ko(fiveReset, ConnectionState.Connected).State, "danger over reset (5h estimated)");
            Assert.Equal(PanelState.Danger, Ko(sevenReset, ConnectionState.Connected).State, "danger over reset (7d estimated)");
            Assert.Equal(PanelState.Reset, Ko(resetStale, ConnectionState.Connected).State, "reset over stale");
            Assert.Equal(PanelState.Stale, Ko(Snap(40, 4800, 40, ThreeDaysFour, 2400), ConnectionState.Connected).State, "stale over normal");
            Assert.Equal(PanelState.Normal, Ko(Snap(40, 4800, 40, ThreeDaysFour, 1799), ConnectionState.Connected).State, "not stale yet");
            Assert.Equal(PanelState.NotAvailable, Ko(notAvailable, ConnectionState.Connected).State, "n/a");
            Assert.Equal(PanelState.NotAvailable, Ko(notAvailable, ConnectionState.NotConnected).State, "n/a over not connected");
            Assert.Equal(PanelState.NotConnected, Ko(null, ConnectionState.NotConnected).State, "not connected");
            Assert.Equal(PanelState.NoData, Ko(null, ConnectionState.Connected).State, "no data");
            Assert.Equal(PanelState.NotConnected, Ko(null, ConnectionState.PathMismatch).State, "path mismatch without data: not connected (D6 review)");
            Assert.Equal(PanelState.Danger, Ko(Snap(86, 1680, 48, ThreeDaysFour, 180), ConnectionState.NotConnected).State, "data shown even after disconnecting");
        }

        [Test]
        public static void ResetKorean()   // 6.7 초기화됨: 파랑 배지·회색 칩, 그 한도 칸은 초기화 상태(흐림)
        {
            UsageSnapshot s = Snap(90, -60, 59, ThreeDaysFour, 240);
            Assert.Equal(
                "state Reset\n" +
                "badge Refresh Blue\n" +
                "title UsageBar 모니터\n" +
                "sub 5시간 한도 초기화 · 새 값 대기\n" +
                "chip 새 응답 대기 Gray\n" +
                "meter 5시간 한도 (muted) | 0% #8A8A8A bar 0 | · — (새 값 기다림)\n" +
                "meter 7일 한도 | 59% #FFFFFF bar 59 | · 3d4h 남음\n" +
                "cell 5h 초기화 상태 | 방금 초기화됨 #8A8A8A\n" +
                "cell 7d 초기화 시각 | 12/17(목) 오후 5:40 #6CCB5F\n" +
                "foot 마지막 갱신 | 4분 전",
                Dump(Ko(s, ConnectionState.Connected)), "reset 5h");
            PanelContent seven = Ko(Snap(40, 4800, 59, -60, 240), ConnectionState.Connected);
            Assert.Equal("7일 한도 초기화 · 새 값 대기", seven.Subtitle, "7d estimated");
            Assert.Equal("5h 초기화 시각 | 오후 3:00 #60CDFF", CellText(seven.Cells[0]), "5h cell normal");
            Assert.Equal("7d 초기화 상태 | 방금 초기화됨 #8A8A8A", CellText(seven.Cells[1]), "7d cell reset");
        }

        [Test]
        public static void StaleKorean()   // 6.7 오래됨: 정보 칸 없음, 카드 흐림
        {
            Assert.Equal(
                "state Stale\n" +
                "badge Clock Gray\n" +
                "title UsageBar 모니터\n" +
                "sub 갱신 후 30분 이상 경과\n" +
                "chip 40분 전 데이터 Gray\n" +
                "band Info 마지막 갱신 후 30분이 지나 위젯을 50% 흐리게 표시합니다.\n" +
                "meter 5시간 한도 | 68% #FFFFFF bar 68 | · 1h20m 남음\n" +
                "meter 7일 한도 | 41% #FFFFFF bar 41 | · 3d4h 남음\n" +
                "dim\n" +
                "foot 마지막 갱신 | 40분 전",
                Dump(Ko(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected)), "stale");
        }

        [Test]
        public static void StaleTextUsesConfigAndAgo()   // {staleMinutes}는 config 값, 칩은 마지막 갱신 형식(분·시간·일, D6 결정)
        {
            PanelContent hours = PanelModel.Build(Snap(68, 4800, 41, ThreeDaysFour, 7200), ConnectionState.Connected, Now, Config(50, 80, 45), Lang.Ko, KoTime, Kst);
            Assert.Equal("갱신 후 45분 이상 경과", hours.Subtitle, "subtitle");
            Assert.Equal("2시간 전 데이터", hours.Chip, "hours");
            Assert.Equal("마지막 갱신 후 45분이 지나 위젯을 50% 흐리게 표시합니다.", hours.Bands[0].Text, "band");
            Assert.Equal("1일 전 데이터", Ko(Snap(68, 4800, 41, ThreeDaysFour, 90000), ConnectionState.Connected).Chip, "days");
        }

        [Test]
        public static void StaleDimsHigherState()   // 오래됨이 겹치면 칩·띠는 우선순위대로, 카드 흐림은 언제나(D6 결정)
        {
            PanelContent c = Ko(Snap(86, 1680, 48, ThreeDaysFour, 2400), ConnectionState.Connected);
            Assert.Equal(PanelState.Danger, c.State, "state");
            Assert.Equal("한도 임박", c.Chip, "chip");
            Assert.Equal(1, c.Bands.Count, "one band");
            Assert.Equal(PanelBandKind.Danger, c.Bands[0].Kind, "danger band");
            Assert.True(c.Dim, "card dimmed");
            Assert.Equal(3, c.Cells.Count, "danger cells");
            Assert.False(Ko(Snap(86, 1680, 48, ThreeDaysFour, 180), ConnectionState.Connected).Dim, "fresh is not dimmed");
        }

        [Test]
        public static void NotAvailableKorean()   // 6.7 N/A: 정보 칸 없음, 아래 줄은 안내 문구(흐림)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 180;
            s.Available = false;
            Assert.Equal(
                "state NotAvailable\n" +
                "badge Ban Gray\n" +
                "title UsageBar 모니터\n" +
                "sub 사용량 정보 제공 안 됨\n" +
                "chip 비구독 환경 Gray\n" +
                "band Info API 키·Bedrock 등 구독 외 로그인 방식에서는 5시간·7일 한도 정보를 제공하지 않습니다.\n" +
                "meter 5시간 한도 | N/A #8A8A8A bar 0\n" +
                "meter 7일 한도 | N/A #8A8A8A bar 0\n" +
                "foot 구독 계정 로그인 시 자동 활성화 (muted)",
                Dump(Ko(s, ConnectionState.Connected)), "n/a");
        }

        [Test]
        public static void NotConnectedKorean()   // 6.7 미연결: 아래 줄도 마지막 갱신 —(흐림, D6 결정)
        {
            Assert.Equal(
                "state NotConnected\n" +
                "badge Alert Gray\n" +
                "title UsageBar 모니터\n" +
                "sub statusline 연결 필요\n" +
                "chip 연결 안 됨 Gray\n" +
                "band Info 우클릭 메뉴에서 statusline을 연결하세요.\n" +
                "meter 5시간 한도 | -- #8A8A8A bar 0\n" +
                "meter 7일 한도 | -- #8A8A8A bar 0\n" +
                "cell 5h 초기화 시각 | — #8A8A8A\n" +
                "cell 7d 초기화 시각 | — #8A8A8A\n" +
                "foot 마지막 갱신 | — (muted)",
                Dump(Ko(null, ConnectionState.NotConnected)), "not connected");
        }

        [Test]
        public static void NoDataKorean()
        {
            Assert.Equal(
                "state NoData\n" +
                "badge Alert Gray\n" +
                "title UsageBar 모니터\n" +
                "sub 첫 응답을 기다리는 중\n" +
                "chip 연결 대기 Gray\n" +
                "band Info 아직 수신된 사용량 데이터가 없습니다. 첫 요청 후 자동으로 표시됩니다.\n" +
                "meter 5시간 한도 | -- #8A8A8A bar 0\n" +
                "meter 7일 한도 | -- #8A8A8A bar 0\n" +
                "cell 5h 초기화 시각 | — #8A8A8A\n" +
                "cell 7d 초기화 시각 | — #8A8A8A\n" +
                "foot 마지막 갱신 | — (muted)",
                Dump(Ko(null, ConnectionState.Connected)), "no data");
        }

        [Test]
        public static void PathMismatchAddsBand()   // 5.3·6.7: 상태 띠 아래에 안내 띠를 하나 더, 없으면 그 자리에 하나(D6 결정)
        {
            const string reconnect = "exe 위치가 바뀌어 다시 연결이 필요합니다. 우클릭 → 다시 연결";
            // 데이터가 없으면 갱신되지 않으므로 "첫 응답을 기다리는 중"이 틀리다: 미연결 머리 + 다시 연결 띠 하나(8장 툴팁과 같게, D6 검토 결정)
            PanelContent noData = Ko(null, ConnectionState.PathMismatch);
            Assert.Equal("statusline 연결 필요", noData.Subtitle, "no data: not-connected subtitle");
            Assert.Equal("연결 안 됨", noData.Chip, "no data: not-connected chip");
            Assert.Equal(1, noData.Bands.Count, "no data: one band");
            Assert.Equal(PanelBandKind.Info, noData.Bands[0].Kind, "no data: info");
            Assert.Equal(reconnect, noData.Bands[0].Text, "no data: reconnect only");

            PanelContent danger = Ko(Snap(86, 1680, 48, ThreeDaysFour, 180), ConnectionState.PathMismatch);
            Assert.Equal(2, danger.Bands.Count, "danger: two bands");
            Assert.Equal(PanelBandKind.Danger, danger.Bands[0].Kind, "danger: state band first");
            Assert.Equal(reconnect, danger.Bands[1].Text, "danger: reconnect second");

            PanelContent normal = Ko(Snap(40, 4800, 40, ThreeDaysFour, 180), ConnectionState.PathMismatch);
            Assert.Equal(1, normal.Bands.Count, "normal: one band");
            Assert.Equal(reconnect, normal.Bands[0].Text, "normal: reconnect only");

            var na = new UsageSnapshot();
            na.UpdatedAt = Now - 180;
            na.Available = false;
            PanelContent notAvailable = Ko(na, ConnectionState.PathMismatch);
            Assert.Equal(2, notAvailable.Bands.Count, "n/a: two bands");
            Assert.Equal(reconnect, notAvailable.Bands[1].Text, "n/a: reconnect second");

            Assert.Equal(0, Ko(Snap(40, 4800, 40, ThreeDaysFour, 180), ConnectionState.Connected).Bands.Count, "connected normal: none");
        }

        [Test]
        public static void EmptyLimitCells()   // 한쪽 한도만 값이 없거나(추정값이면 위험 상태에서도) 그 칸은 —(흐림)
        {
            UsageSnapshot fiveEmpty = Snap(10, 4800, 41, ThreeDaysFour, 180);
            fiveEmpty.FiveHour = null;
            PanelContent normal = Ko(fiveEmpty, ConnectionState.Connected);
            Assert.Equal(PanelState.Normal, normal.State, "normal");
            Assert.Equal("5h 초기화 시각 | — #8A8A8A", CellText(normal.Cells[0]), "normal 5h empty");
            Assert.Equal("7d 초기화 시각 | 12/17(목) 오후 5:40 #6CCB5F", CellText(normal.Cells[1]), "normal 7d");
            Assert.Equal("--", normal.Five.Value, "meter empty");
            Assert.Null(normal.Five.Suffix, "meter empty has no suffix");

            UsageSnapshot dangerFiveEmpty = Snap(10, 4800, 90, ThreeDaysFour, 180);
            dangerFiveEmpty.FiveHour = null;
            Assert.Equal("5h 초기화 | — #8A8A8A", CellText(Ko(dangerFiveEmpty, ConnectionState.Connected).Cells[0]), "danger 5h empty");

            PanelContent dangerFiveReset = Ko(Snap(90, -60, 90, ThreeDaysFour, 180), ConnectionState.Connected);
            Assert.Equal(PanelState.Danger, dangerFiveReset.State, "danger with 5h estimated");
            Assert.Equal("5h 초기화 | — #8A8A8A", CellText(dangerFiveReset.Cells[0]), "danger 5h estimated");
            Assert.Equal("7d 초기화 | 12/17(목) #F7B93E", CellText(dangerFiveReset.Cells[1]), "danger 7d");
        }

        [Test]
        public static void FooterJustNow()   // 1분 미만은 마지막 갱신 방금(6.4 툴팁과 같다, D6 결정)
        {
            PanelContent c = Ko(Snap(40, 4800, 40, ThreeDaysFour, 30), ConnectionState.Connected);
            Assert.Equal("마지막 갱신", c.FooterLabel, "label");
            Assert.Equal("방금", c.FooterValue, "just now");
            Assert.False(c.FooterMuted, "not muted");
        }

        [Test]
        public static void DangerEnglish()
        {
            Assert.Equal(
                "state Danger\n" +
                "badge Warning Amber\n" +
                "title UsageBar Monitor\n" +
                "sub 5-hour usage reached 80%\n" +
                "chip Near limit Amber\n" +
                "band Danger You've used 86% of the 5-hour limit. Resets in 28m.\n" +
                "meter 5-hour limit | 86% #F7B93E bar 86 | · 28m left\n" +
                "meter 7-day limit | 48% #FFFFFF bar 48 | · 3d4h left\n" +
                "cell 5h resets | 2:08 PM #F7B93E\n" +
                "cell 7d resets | Thu 12/17 #6CCB5F\n" +
                "cell Usage level | Danger #F7B93E\n" +
                "foot Last updated | 3 min ago",
                Dump(En(Snap(86.4, 1680, 48, ThreeDaysFour, 180), ConnectionState.Connected)), "danger en");
        }

        [Test]
        public static void LimitEnglish()
        {
            Assert.Equal(
                "state Limit\n" +
                "badge Lock Red\n" +
                "title UsageBar Monitor\n" +
                "sub 5-hour limit reached\n" +
                "chip Paused Red\n" +
                "band Limit You've reached the 5-hour limit / Resets automatically at 3:00 PM (in 1h 20m)\n" +
                "meter 5-hour limit | 100% #FF6B6B bar 100 | · resumes in 1h20m\n" +
                "meter 7-day limit | 54% #FFFFFF bar 54 | · 3d4h left\n" +
                "cell Resets | 3:00 PM #FFD1D1\n" +
                "cell Resumes in | 1h20m #FFFFFF\n" +
                "cell 7d resets in | 3d4h #6CCB5F\n" +
                "foot Last updated | 3 min ago",
                Dump(En(Snap(100, 4800, 54, ThreeDaysFour, 180), ConnectionState.Connected)), "limit en");
        }

        [Test]
        public static void ResetStaleNormalEnglish()
        {
            PanelContent reset = En(Snap(90, -60, 59, ThreeDaysFour, 240), ConnectionState.Connected);
            Assert.Equal("5-hour limit reset · awaiting data", reset.Subtitle, "reset subtitle");
            Assert.Equal("Awaiting response", reset.Chip, "reset chip");
            Assert.Equal("· — (awaiting new value)", reset.Five.Suffix, "reset suffix");
            Assert.Equal("5h reset status | Just reset #8A8A8A", CellText(reset.Cells[0]), "reset cell");
            Assert.Equal("7d reset time | Thu 12/17 5:40 PM #6CCB5F", CellText(reset.Cells[1]), "7d cell");
            Assert.Equal("4 min ago", reset.FooterValue, "footer");

            PanelContent stale = En(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected);
            Assert.Equal("No update for 30+ min", stale.Subtitle, "stale subtitle");
            Assert.Equal("Data from 40 min ago", stale.Chip, "stale chip");
            Assert.Equal("No update for 30 min, so the widget is dimmed to 50%.", stale.Bands[0].Text, "stale band");

            PanelContent normal = En(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected);
            Assert.Equal("5-hour · 7-day subscription limits", normal.Subtitle, "normal subtitle");
            Assert.Equal("Caution", normal.Chip, "caution");
            Assert.Equal("Normal", En(Snap(20, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected).Chip, "normal chip");
            Assert.Equal("5h reset time | 3:00 PM #60CDFF", CellText(normal.Cells[0]), "5h cell");
            Assert.Equal("· 1h20m left", normal.Five.Suffix, "left");
        }

        [Test]
        public static void EmptyStatesEnglish()
        {
            PanelContent notConnected = En(null, ConnectionState.NotConnected);
            Assert.Equal("Statusline not connected", notConnected.Subtitle, "not connected subtitle");
            Assert.Equal("Not connected", notConnected.Chip, "not connected chip");
            Assert.Equal("Connect the statusline from the right-click menu.", notConnected.Bands[0].Text, "not connected band");
            Assert.Equal("5h reset time | — #8A8A8A", CellText(notConnected.Cells[0]), "empty cell");
            Assert.Equal("Last updated", notConnected.FooterLabel, "footer label");
            Assert.Equal("—", notConnected.FooterValue, "footer value");

            PanelContent noData = En(null, ConnectionState.Connected);
            Assert.Equal("Waiting for the first response", noData.Subtitle, "no data subtitle");
            Assert.Equal("Waiting", noData.Chip, "no data chip");
            Assert.Equal("No usage data received yet. It will appear after your first request.", noData.Bands[0].Text, "no data band");
            PanelContent mismatch = En(null, ConnectionState.PathMismatch);
            Assert.Equal("Statusline not connected", mismatch.Subtitle, "mismatch subtitle");
            Assert.Equal(1, mismatch.Bands.Count, "mismatch: one band");
            Assert.Equal("The exe has moved and needs reconnecting. Right-click → Reconnect statusline", mismatch.Bands[0].Text, "reconnect band");

            var na = new UsageSnapshot();
            na.UpdatedAt = Now;
            na.Available = false;
            PanelContent notAvailable = En(na, ConnectionState.Connected);
            Assert.Equal("Usage info not available", notAvailable.Subtitle, "n/a subtitle");
            Assert.Equal("No subscription", notAvailable.Chip, "n/a chip");
            Assert.Equal("5-hour and 7-day limits aren't provided for non-subscription sign-ins such as API keys or Bedrock.", notAvailable.Bands[0].Text, "n/a band");
            Assert.Equal("Activates automatically on subscription sign-in", notAvailable.FooterLabel, "n/a footer");
            Assert.Null(notAvailable.FooterValue, "n/a footer has no value");
        }

        [Test]
        public static void KeyFollowsContent()   // 같은 내용이면 같은 Key(다시 그리지 않음), 보이는 값이 바뀌면 다른 Key
        {
            string a = Ko(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected).Key;
            Assert.Equal(a, Ko(Snap(68.9, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected).Key, "same display");
            Assert.False(a == Ko(Snap(69, 4800, 41, ThreeDaysFour, 180), ConnectionState.Connected).Key, "percent");
            Assert.False(a == Ko(Snap(68, 4800, 41, ThreeDaysFour, 240), ConnectionState.Connected).Key, "footer minute");
            Assert.False(a == Ko(Snap(68, 4800, 41, ThreeDaysFour, 180), ConnectionState.PathMismatch).Key, "band");
            Assert.False(a == Ko(Snap(68, 4800, 41, ThreeDaysFour, 2400), ConnectionState.Connected).Key, "dim");
        }
    }
}
