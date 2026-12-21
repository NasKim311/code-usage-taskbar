using System;
using System.Collections.Generic;
using System.Globalization;

namespace UsageBar
{
    // 6.7 패널 상태. 순서는 상태별 내용 표의 우선순위다(위가 이긴다).
    public enum PanelState { NotAvailable, NotConnected, NoData, Limit, Danger, Reset, Stale, Normal }

    // 배지·칩·띠의 색 묶음(6.7 D6 결정 표)
    public enum PanelTone { Gray, Blue, Amber, Red }

    public enum PanelIcon { None, Ban, Alert, Lock, Warning, Refresh, Clock }

    public enum PanelBandKind { Info, Danger, Limit }

    // 정보 칸 값 색(6.7 D6 결정). Accent는 그 한도의 라벨·강조 색이다(단계를 따른다, 6.3).
    public enum PanelValueColor { Text, Muted, LimitText, Accent }

    // 경고 띠 하나. Title은 한도 도달 띠만 쓴다.
    public sealed class PanelBand
    {
        public PanelBandKind Kind;
        public string Title;
        public string Text;
    }

    // 사용량 카드의 한 줄(5시간 또는 7일).
    public sealed class PanelMeter
    {
        public bool FiveHour;
        public string Name;
        public bool NameMuted;     // 추정값이면 이름도 흐림(6.7)
        public string Value;       // `68%`·`--`·`N/A`·추정값 `0%`
        public BarLevel Level;     // 사용률 색과 막대 색. None·Muted는 흐림 글자에 막대를 비운다
        public double Fraction;
        public string Suffix;      // `· 1h20m 남음` 등. 값 없음·N/A면 null
    }

    public sealed class PanelCell
    {
        public string Name;
        public string Value;
        public PanelValueColor Color;
        public bool FiveHour;      // Accent일 때 어느 한도의 색인지
        public BarLevel Level;     // Accent일 때 단계
    }

    // 패널에 그릴 내용(6.7). 글자는 모두 여기서 정하고, 그리기(PanelPainter)는 배치와 색만 정한다.
    public sealed class PanelContent
    {
        public PanelState State;
        public PanelIcon Badge;          // None이면 배지 없음(평소)
        public PanelTone BadgeTone;
        public string Title;
        public string Subtitle;
        public string Chip;
        public PanelTone ChipTone;
        public readonly List<PanelBand> Bands = new List<PanelBand>();
        public PanelMeter Five;
        public PanelMeter Seven;
        public bool Dim;                 // 오래됨: 사용량 카드를 55% 불투명으로(D6 결정, 상태와 상관없이)
        public readonly List<PanelCell> Cells = new List<PanelCell>();
        public string FooterLabel;
        public string FooterValue;       // null이면 값 부분 없음(N/A)
        public bool FooterMuted;         // 줄 전체를 흐림 색으로(값 없음·N/A, D6 결정)

        // 같으면 그림이 같다(다시 그리지 않음).
        public string Key
        {
            get
            {
                var parts = new List<string>();
                parts.Add(State + ";" + Badge + ";" + BadgeTone + ";" + Title + ";" + Subtitle + ";" + Chip + ";" + ChipTone + ";" + Dim);
                foreach (PanelBand band in Bands) parts.Add("b;" + band.Kind + ";" + band.Title + ";" + band.Text);
                foreach (PanelMeter m in new[] { Five, Seven })
                {
                    if (m == null) continue;
                    parts.Add("m;" + m.FiveHour + ";" + m.Name + ";" + m.NameMuted + ";" + m.Value + ";" + m.Level + ";"
                        + m.Fraction.ToString("R", CultureInfo.InvariantCulture) + ";" + m.Suffix);
                }
                foreach (PanelCell cell in Cells) parts.Add("c;" + cell.Name + ";" + cell.Value + ";" + cell.Color + ";" + cell.FiveHour + ";" + cell.Level);
                parts.Add("f;" + FooterLabel + ";" + FooterValue + ";" + FooterMuted);
                return string.Join("\n", parts);
            }
        }
    }

    // 6.7 패널 내용(순수 로직). 시각은 OS 지역 설정의 짧은 시간 형식과 로컬 시간대다(6.4와 같다).
    public static class PanelModel
    {
        private const string Dash = "—";

        public static PanelContent Build(UsageSnapshot snapshot, ConnectionState connection, long now, AppConfig config, Lang lang, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            Strings t = Strings.For(lang);
            var c = new PanelContent();
            c.Title = t.PanelTitle;
            WindowView five = UsageFormatter.View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, config.Danger);
            WindowView seven = UsageFormatter.View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, config.Danger);
            c.Five = Meter(t, true, five);
            c.Seven = Meter(t, false, seven);
            c.Dim = UsageFormatter.IsStale(snapshot, now, config.StaleMinutes);
            c.State = StateOf(snapshot, connection, five, seven, c.Dim);
            switch (c.State)
            {
                case PanelState.NotAvailable:
                    Head(c, PanelIcon.Ban, PanelTone.Gray, t.PanelSubNotAvailable, t.PanelChipNotAvailable, PanelTone.Gray);
                    AddBand(c, PanelBandKind.Info, null, t.PanelBandNotAvailable);
                    c.FooterLabel = t.PanelNotAvailableFooter;
                    c.FooterMuted = true;
                    break;
                case PanelState.NotConnected:
                case PanelState.NoData:
                    bool notConnected = c.State == PanelState.NotConnected;
                    Head(c, PanelIcon.Alert, PanelTone.Gray, notConnected ? t.PanelSubNotConnected : t.PanelSubNoData,
                        notConnected ? t.PanelChipNotConnected : t.PanelChipNoData, PanelTone.Gray);
                    // 경로 불일치 + 데이터 없음은 아래에서 다시 연결 띠 하나만 둔다(D6 검토 결정)
                    if (connection != ConnectionState.PathMismatch) AddBand(c, PanelBandKind.Info, null, notConnected ? t.PanelBandNotConnected : t.PanelBandNoData);
                    c.Cells.Add(Muted(t.PanelFiveResetTime, Dash));
                    c.Cells.Add(Muted(t.PanelSevenResetTime, Dash));
                    c.FooterLabel = t.PanelLastUpdated;
                    c.FooterValue = Dash;
                    c.FooterMuted = true;
                    break;
                case PanelState.Limit:
                    BuildLimit(c, t, lang, snapshot, five, seven, now, timeCulture, zone);
                    break;
                case PanelState.Danger:
                    BuildDanger(c, t, lang, config, snapshot, five, seven, now, timeCulture, zone);
                    break;
                case PanelState.Reset:
                {
                    bool fiveReset = five.Status == WindowStatus.Expired;
                    Head(c, PanelIcon.Refresh, PanelTone.Blue, string.Format(t.PanelSubReset, LimitName(t, fiveReset)), t.PanelChipReset, PanelTone.Gray);
                    c.Cells.Add(five.Status == WindowStatus.Expired ? Muted(t.PanelFiveResetStatus, t.PanelJustReset) : ResetTimeCell(t, lang, true, snapshot.FiveHour, five, timeCulture, zone));
                    c.Cells.Add(seven.Status == WindowStatus.Expired ? Muted(t.PanelSevenResetStatus, t.PanelJustReset) : ResetTimeCell(t, lang, false, snapshot.SevenDay, seven, timeCulture, zone));
                    break;
                }
                case PanelState.Stale:
                    Head(c, PanelIcon.Clock, PanelTone.Gray, string.Format(t.PanelSubStale, config.StaleMinutes),
                        string.Format(t.PanelChipStale, UsageFormatter.Ago(lang, now - snapshot.UpdatedAt)), PanelTone.Gray);
                    AddBand(c, PanelBandKind.Info, null, string.Format(t.PanelBandStale, config.StaleMinutes));
                    break;
                default:
                {
                    // 6.7 평소: 표시 사용률 중 큰 값이 warn 미만이면 정상, 이상이면 주의 단계(값이 있는 한도만 본다)
                    int highest = Math.Max(PercentOf(five), PercentOf(seven));
                    Head(c, PanelIcon.None, PanelTone.Gray, t.PanelSubNormal, highest >= config.Warn ? t.PanelChipWarn : t.PanelChipNormal, PanelTone.Blue);
                    c.Cells.Add(ResetTimeCell(t, lang, true, snapshot.FiveHour, five, timeCulture, zone));
                    c.Cells.Add(ResetTimeCell(t, lang, false, snapshot.SevenDay, seven, timeCulture, zone));
                    break;
                }
            }
            if (c.FooterLabel == null)
            {
                c.FooterLabel = t.PanelLastUpdated;
                c.FooterValue = UsageFormatter.Ago(lang, now - snapshot.UpdatedAt);
            }
            // 5.3 경로 불일치: 상태 띠 아래에 안내 띠를 하나 더(상태 띠가 없으면 그 자리에 하나, D6 결정). 데이터가 없으면 이 띠 하나만.
            if (connection == ConnectionState.PathMismatch) AddBand(c, PanelBandKind.Info, null, t.PanelBandReconnect);
            return c;
        }

        private static PanelState StateOf(UsageSnapshot snapshot, ConnectionState connection, WindowView five, WindowView seven, bool stale)
        {
            if (snapshot != null && !snapshot.Available) return PanelState.NotAvailable;
            // 값이 남아 있으면 연결을 해제한 뒤에도 그 값을 보여 준다(미니 창·툴팁과 같다).
            // 경로 불일치면 응답이 와도 갱신되지 않으므로 "첫 응답을 기다리는 중"이 틀리다: 데이터가 없으면 미연결 머리를 쓴다(8장 툴팁과 같게, D6 검토 결정).
            if (snapshot == null) return connection == ConnectionState.Connected ? PanelState.NoData : PanelState.NotConnected;
            if (five.Level == BarLevel.Limit || seven.Level == BarLevel.Limit) return PanelState.Limit;
            if (five.Level == BarLevel.Danger || seven.Level == BarLevel.Danger) return PanelState.Danger;
            if (five.Status == WindowStatus.Expired || seven.Status == WindowStatus.Expired) return PanelState.Reset;
            if (stale) return PanelState.Stale;
            return PanelState.Normal;
        }

        private static void BuildLimit(PanelContent c, Strings t, Lang lang, UsageSnapshot snapshot, WindowView five, WindowView seven, long now, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            // 두 한도가 모두 한도 도달이면 5시간(6.7)
            bool fiveHour = five.Level == BarLevel.Limit;
            LimitWindow window = fiveHour ? snapshot.FiveHour : snapshot.SevenDay;
            WindowView view = fiveHour ? five : seven;
            WindowView other = fiveHour ? seven : five;
            string name = LimitName(t, fiveHour);
            DateTime local = Local(window.ResetsAt, zone);
            string time = Clock(local, timeCulture);
            Head(c, PanelIcon.Lock, PanelTone.Red, string.Format(t.PanelSubLimit, name), t.PanelChipLimit, PanelTone.Red);
            // 띠는 7일이면 날짜와 시각, 정보 칸은 날짜만(위험의 7d 칸과 같다)
            AddBand(c, PanelBandKind.Limit, string.Format(t.PanelBandLimitTitle, name),
                string.Format(t.PanelBandLimitText, fiveHour ? time : UsageFormatter.DatePart(lang, local) + " " + time, UsageFormatter.RemainingSentence(lang, window.ResetsAt - now)));
            c.Cells.Add(Cell(t.PanelResetAt, fiveHour ? time : UsageFormatter.DatePart(lang, local), PanelValueColor.LimitText, fiveHour, view.Level));
            c.Cells.Add(Cell(t.PanelWait, view.Remaining, PanelValueColor.Text, fiveHour, view.Level));
            string otherName = fiveHour ? t.PanelSevenResetsIn : t.PanelFiveResetsIn;
            c.Cells.Add(other.Status == WindowStatus.Normal ? Cell(otherName, other.Remaining, PanelValueColor.Accent, !fiveHour, other.Level) : Muted(otherName, Dash));
        }

        private static void BuildDanger(PanelContent c, Strings t, Lang lang, AppConfig config, UsageSnapshot snapshot, WindowView five, WindowView seven, long now, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            bool fiveHour = five.Level == BarLevel.Danger;
            LimitWindow window = fiveHour ? snapshot.FiveHour : snapshot.SevenDay;
            string name = LimitName(t, fiveHour);
            Head(c, PanelIcon.Warning, PanelTone.Amber, string.Format(t.PanelSubDanger, name, config.Danger), t.PanelChipDanger, PanelTone.Amber);
            AddBand(c, PanelBandKind.Danger, null, string.Format(t.PanelBandDanger, name, UsageFormatter.DisplayPercent(window.UsedPercentage),
                UsageFormatter.RemainingSentence(lang, window.ResetsAt - now)));
            c.Cells.Add(five.Status == WindowStatus.Normal
                ? Cell(t.PanelFiveResets, Clock(Local(snapshot.FiveHour.ResetsAt, zone), timeCulture), PanelValueColor.Accent, true, five.Level)
                : Muted(t.PanelFiveResets, Dash));
            c.Cells.Add(seven.Status == WindowStatus.Normal
                ? Cell(t.PanelSevenResets, UsageFormatter.DatePart(lang, Local(snapshot.SevenDay.ResetsAt, zone)), PanelValueColor.Accent, false, seven.Level)
                : Muted(t.PanelSevenResets, Dash));
            c.Cells.Add(Cell(t.PanelLevel, t.PanelLevelDanger, PanelValueColor.Accent, fiveHour, BarLevel.Danger));
        }

        // 평소·초기화됨의 시각 칸: 5시간은 시각, 7일은 날짜와 시각. 값이 없으면 —(흐림).
        private static PanelCell ResetTimeCell(Strings t, Lang lang, bool fiveHour, LimitWindow window, WindowView view, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            string name = fiveHour ? t.PanelFiveResetTime : t.PanelSevenResetTime;
            if (view.Status != WindowStatus.Normal) return Muted(name, Dash);
            DateTime local = Local(window.ResetsAt, zone);
            string time = Clock(local, timeCulture);
            return Cell(name, fiveHour ? time : UsageFormatter.DatePart(lang, local) + " " + time, PanelValueColor.Accent, fiveHour, view.Level);
        }

        private static PanelMeter Meter(Strings t, bool fiveHour, WindowView view)
        {
            var m = new PanelMeter();
            m.FiveHour = fiveHour;
            m.Name = fiveHour ? t.FiveHourLabel : t.SevenDayLabel;
            m.Value = view.PercentText;
            m.Level = view.Level;
            m.Fraction = view.HasFill ? view.BarFraction : 0;
            if (view.Status == WindowStatus.Expired)
            {
                m.NameMuted = true;
                m.Suffix = t.PanelAwaiting;
            }
            else if (view.Status == WindowStatus.Normal)
            {
                m.Suffix = string.Format(view.Level == BarLevel.Limit ? t.PanelResumes : t.PanelLeft, view.Remaining);
            }
            return m;
        }

        private static int PercentOf(WindowView view)
        {
            return view.Status == WindowStatus.Normal ? (int)Math.Round(view.BarFraction * 100) : 0;
        }

        private static string LimitName(Strings t, bool fiveHour)
        {
            return fiveHour ? t.PanelFiveName : t.PanelSevenName;
        }

        private static void Head(PanelContent c, PanelIcon badge, PanelTone badgeTone, string subtitle, string chip, PanelTone chipTone)
        {
            c.Badge = badge;
            c.BadgeTone = badgeTone;
            c.Subtitle = subtitle;
            c.Chip = chip;
            c.ChipTone = chipTone;
        }

        private static void AddBand(PanelContent c, PanelBandKind kind, string title, string text)
        {
            var band = new PanelBand();
            band.Kind = kind;
            band.Title = title;
            band.Text = text;
            c.Bands.Add(band);
        }

        private static PanelCell Cell(string name, string value, PanelValueColor color, bool fiveHour, BarLevel level)
        {
            var cell = new PanelCell();
            cell.Name = name;
            cell.Value = value;
            cell.Color = color;
            cell.FiveHour = fiveHour;
            cell.Level = level;
            return cell;
        }

        private static PanelCell Muted(string name, string value)
        {
            return Cell(name, value, PanelValueColor.Muted, true, BarLevel.None);
        }

        private static DateTime Local(long resetsAt, TimeZoneInfo zone)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(UnixTime.ToUtc(resetsAt), zone);
        }

        private static string Clock(DateTime local, CultureInfo timeCulture)
        {
            return local.ToString(timeCulture.DateTimeFormat.ShortTimePattern, timeCulture);
        }
    }
}
