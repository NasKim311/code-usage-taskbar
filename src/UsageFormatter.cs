using System;
using System.Collections.Generic;
using System.Globalization;

namespace UsageBar
{
    public enum Lang { Ko, En }

    public enum ConnectionState { NotConnected, Connected, PathMismatch }

    public enum WindowStatus { NoData, NotAvailable, Expired, Normal }

    // 6.3 한도의 단계. None은 값 없음·N/A, Muted는 추정값(초기화 시각 경과)이다. 둘 다 흐림 글자에 막대를 비운다(8장).
    // 실제 색 값은 그리기(BarTheme)에서 6.3 표로 정한다.
    public enum BarLevel { None, Normal, Danger, Limit, Muted }

    // 미니 창의 한 한도(5h 또는 7d)에 그릴 값. 설계서 8장 상태표를 옮긴 것이다.
    public sealed class WindowView
    {
        public string Label;
        public WindowStatus Status;
        public string PercentText;
        public string Remaining;   // 6.2 남은 시간. 값 없음·N/A면 null, 추정값이면 "—"
        public BarLevel Level;
        public double BarFraction;

        // 막대를 채우는가: 값이 있는 단계만(8장).
        public bool HasFill
        {
            get { return Level == BarLevel.Normal || Level == BarLevel.Danger || Level == BarLevel.Limit; }
        }
    }

    public enum TipRowKind { Limit, Reset, Message }

    // 6.4 툴팁 카드의 한 줄. 한도 줄·초기화 줄은 이름과 값, 문구 줄은 Label에 문구 전체를 둔다.
    public sealed class TipRow
    {
        public TipRowKind Kind;
        public bool FiveHour;      // 한도 줄·초기화 줄: 5시간이면 true(이름 색)
        public BarLevel Level;     // 한도 줄: 이름 색을 정하는 단계(값 없음·추정값은 회색, 6.3)
        public bool ValueMuted;    // 한도 줄: "정보 없음"·"초기화됨 …"은 흐림 색
        public bool GroupStart;    // 7일 묶음의 첫 줄: 위에 2px를 더한다
        public string Label;
        public string Value;
    }

    // 6.4 툴팁 카드 내용. 구분선 위 줄(Rows)과 아래 줄(Footer). Footer가 비면 구분선도 없다(8장).
    public sealed class TooltipContent
    {
        public readonly List<TipRow> Rows = new List<TipRow>();
        public readonly List<string> Footer = new List<string>();

        internal void AddMessage(string text)
        {
            var row = new TipRow();
            row.Kind = TipRowKind.Message;
            row.Label = text;
            Rows.Add(row);
        }

        // 같으면 그림이 같다(다시 그리지 않음).
        public string Key
        {
            get
            {
                var parts = new List<string>();
                foreach (TipRow row in Rows)
                {
                    parts.Add(row.Kind + ";" + row.FiveHour + ";" + row.Level + ";" + row.ValueMuted + ";" + row.GroupStart + ";" + row.Label + ";" + row.Value);
                }
                parts.Add("|");
                parts.AddRange(Footer);
                return string.Join("\n", parts);
            }
        }
    }

    // 브리지(--statusline)에서도 쓰므로 WinForms·Drawing 형식을 쓰지 않는다(4.3).
    public static class UsageFormatter
    {
        private static readonly CultureInfo KoNames = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnNames = new CultureInfo("en-US", false);

        // 6.3: 표시 사용률은 내림한 정수(실제로 다 썼을 때만 100%)
        public static int DisplayPercent(double used)
        {
            // 상한 없이 들어오는 값(예: 1e308)이 int로 넘쳐 음수가 되지 않게 0~100으로 자른다(C3 검토).
            if (double.IsNaN(used) || used <= 0) return 0;
            if (used >= 100) return 100;
            return (int)Math.Floor(used);
        }

        // 6.3: 100이면 한도 도달, danger 이상이면 위험, 그 아래는 평소. warn은 색을 바꾸지 않는다(패널 칩에만 쓴다, 6.7).
        public static BarLevel LevelFor(int percent, int danger)
        {
            if (percent >= 100) return BarLevel.Limit;
            if (percent >= danger) return BarLevel.Danger;
            return BarLevel.Normal;
        }

        // 6.2: 모든 단위 내림
        public static string Remaining(long resetsAt, long now)
        {
            long seconds = resetsAt - now;
            if (resetsAt <= 0 || seconds <= 0) return "—";
            if (seconds < 60) return "<1m";
            if (seconds < 3600) return (seconds / 60).ToString(CultureInfo.InvariantCulture) + "m";
            if (seconds < 86400)
                return (seconds / 3600).ToString(CultureInfo.InvariantCulture) + "h"
                    + (seconds % 3600 / 60).ToString("00", CultureInfo.InvariantCulture) + "m";
            return (seconds / 86400).ToString(CultureInfo.InvariantCulture) + "d"
                + (seconds % 86400 / 3600).ToString(CultureInfo.InvariantCulture) + "h";
        }

        public static bool IsExpired(LimitWindow window, long now)
        {
            return window != null && window.ResetsAt <= now;
        }

        // 8장: 사용량 값이 있을 때만 흐리게 한다(결정 3). 두 창이 모두 비면 값 없음이다(손으로 고친 파일).
        public static bool IsStale(UsageSnapshot snapshot, long now, int staleMinutes)
        {
            return snapshot != null && snapshot.Available
                && (snapshot.FiveHour != null || snapshot.SevenDay != null)
                && now - snapshot.UpdatedAt >= (long)staleMinutes * 60;
        }

        public static WindowView View(string label, UsageSnapshot snapshot, LimitWindow window, long now, int danger)
        {
            var view = new WindowView();
            view.Label = label;
            if (snapshot != null && !snapshot.Available)
            {
                view.Status = WindowStatus.NotAvailable;
                view.PercentText = "N/A";
                return view;
            }
            if (snapshot == null || window == null)
            {
                view.Status = WindowStatus.NoData;
                view.PercentText = "--";
                return view;
            }
            if (IsExpired(window, now))
            {
                view.Status = WindowStatus.Expired;
                view.PercentText = "0%";
                view.Remaining = "—";
                view.Level = BarLevel.Muted;
                return view;
            }
            int percent = DisplayPercent(window.UsedPercentage);
            view.Status = WindowStatus.Normal;
            view.PercentText = percent.ToString(CultureInfo.InvariantCulture) + "%";
            view.Remaining = Remaining(window.ResetsAt, now);
            view.Level = LevelFor(percent, danger);
            view.BarFraction = Math.Max(0, Math.Min(100, percent)) / 100.0;
            return view;
        }

        // 8장 --statusline 출력. 글자만 쓰므로 단계 경계값은 결과에 영향이 없다.
        public static string StatusLineText(UsageSnapshot snapshot, long now)
        {
            WindowView five = View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, 80);
            WindowView seven = View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, 80);
            return "5h " + five.PercentText + " · 7d " + seven.PercentText;
        }

        // 6.4 툴팁 카드 내용(8장 상태별 문구, D4 결정). 시각은 OS 지역 설정의 짧은 시간 형식과 로컬 시간대다.
        public static TooltipContent TooltipFor(UsageSnapshot snapshot, ConnectionState connection, long now, int danger, Lang lang, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            Strings t = Strings.For(lang);
            var content = new TooltipContent();
            bool mismatch = connection == ConnectionState.PathMismatch;
            if (snapshot == null)
            {
                // 경로 불일치면 응답을 받아도 갱신되지 않으므로 "연결됨 — 응답을 받으면 표시" 줄은 빼고 "다시 연결 필요"만 둔다(8장, C4 검토).
                if (mismatch) content.AddMessage(t.TipReconnect);
                else content.AddMessage(connection == ConnectionState.NotConnected ? t.TipNotConnected : t.TipConnectedNoData);
                return content;
            }
            if (!snapshot.Available)
            {
                content.AddMessage(t.TipNotAvailable);
                if (mismatch) content.AddMessage(t.TipReconnect);   // 구분선이 없는 카드에서는 문구 줄과 같은 모양(6.4)
                return content;
            }
            AddLimit(content, t, lang, true, snapshot, snapshot.FiveHour, now, danger, timeCulture, zone);
            AddLimit(content, t, lang, false, snapshot, snapshot.SevenDay, now, danger, timeCulture, zone);
            content.Footer.Add(t.LastUpdatedPrefix + Ago(lang, now - snapshot.UpdatedAt));
            if (mismatch) content.Footer.Add(t.TipReconnect);
            return content;
        }

        // 한도 줄과 초기화 줄. 값 없음·추정값은 한도 줄에 흐림 문구만 두고 초기화 줄은 뺀다(6.4 D4 결정).
        private static void AddLimit(TooltipContent content, Strings t, Lang lang, bool fiveHour, UsageSnapshot snapshot, LimitWindow window, long now, int danger, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            WindowView view = View(fiveHour ? "5h" : "7d", snapshot, window, now, danger);
            var row = new TipRow();
            row.Kind = TipRowKind.Limit;
            row.FiveHour = fiveHour;
            row.GroupStart = !fiveHour;
            row.Level = view.Level;
            row.Label = fiveHour ? t.FiveHourLabel : t.SevenDayLabel;
            content.Rows.Add(row);
            if (view.Status != WindowStatus.Normal)
            {
                row.Value = view.Status == WindowStatus.Expired ? t.ResetDone : t.NoData;
                row.ValueMuted = true;
                return;
            }
            row.Value = view.PercentText + " (" + view.Remaining + ")";   // 짧은 칸 표기(6.2, 결정 14)
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(UnixTime.ToUtc(window.ResetsAt), zone);
            string time = local.ToString(timeCulture.DateTimeFormat.ShortTimePattern, timeCulture);
            var reset = new TipRow();
            reset.Kind = TipRowKind.Reset;
            reset.FiveHour = fiveHour;
            reset.Level = view.Level;
            reset.Label = t.ResetLabel;
            reset.Value = fiveHour ? time : DatePart(lang, local) + " " + time;
            content.Rows.Add(reset);
        }

        // 6.4: 한국어 M/d(요일), 영어 ddd M/d. 패널 정보 칸·띠도 쓴다(6.7).
        internal static string DatePart(Lang lang, DateTime local)
        {
            string monthDay = local.ToString("M/d", CultureInfo.InvariantCulture);
            if (lang == Lang.Ko) return monthDay + "(" + KoNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + ")";
            return EnNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + " " + monthDay;
        }

        // 문장 속 남은 시간(패널 경고 띠, 6.4·6.7). 6.2와 같이 내림하고 0인 뒤 단위는 생략한다(결정 5).
        public static string RemainingSentence(Lang lang, long seconds)
        {
            if (seconds < 60) return lang == Lang.Ko ? "1분 안에" : "in <1m";
            long d = seconds / 86400, h = seconds % 86400 / 3600, m = seconds % 3600 / 60;
            string text;
            if (lang == Lang.Ko)
            {
                if (d > 0) text = h > 0 ? d + "일 " + h + "시간" : d + "일";
                else if (h > 0) text = m > 0 ? h + "시간 " + m + "분" : h + "시간";
                else text = m + "분";
                return text + " 후";
            }
            if (d > 0) text = h > 0 ? d + "d " + h + "h" : d + "d";
            else if (h > 0) text = m > 0 ? h + "h " + m + "m" : h + "h";
            else text = m + "m";
            return "in " + text;
        }

        // 마지막 갱신(결정 5). 패널 아래 줄과 오래됨 칩도 쓴다(6.7).
        internal static string Ago(Lang lang, long seconds)
        {
            if (seconds < 60) return lang == Lang.Ko ? "방금" : "just now";
            if (seconds < 3600) return lang == Lang.Ko ? seconds / 60 + "분 전" : seconds / 60 + " min ago";
            if (seconds < 86400) return lang == Lang.Ko ? seconds / 3600 + "시간 전" : seconds / 3600 + " h ago";
            return lang == Lang.Ko ? seconds / 86400 + "일 전" : seconds / 86400 + " d ago";
        }
    }
}
