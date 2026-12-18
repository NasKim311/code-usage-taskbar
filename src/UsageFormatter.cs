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

        // 라벨·사용률을 흐림 색으로 쓰는가: 값 없음·N/A·추정값(8장).
        public bool Gray
        {
            get { return Level == BarLevel.None || Level == BarLevel.Muted; }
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

        // 6.4 툴팁과 8장 상태별 문구
        public static string Tooltip(UsageSnapshot snapshot, ConnectionState connection, long now, Lang lang, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            Strings t = Strings.For(lang);
            var lines = new List<string>();
            // 경로 불일치면 응답을 받아도 갱신되지 않으므로 "연결됨 — 응답을 받으면 표시" 줄은 빼고 "다시 연결 필요"만 둔다(8장, C4 검토).
            if (snapshot == null)
            {
                if (connection == ConnectionState.NotConnected) lines.Add(t.TipNotConnected);
                else if (connection == ConnectionState.Connected) lines.Add(t.TipConnectedNoData);
            }
            else if (!snapshot.Available) lines.Add(t.TipNotAvailable);
            else
            {
                lines.Add(WindowLine(t, lang, true, snapshot.FiveHour, now, timeCulture, zone));
                lines.Add(WindowLine(t, lang, false, snapshot.SevenDay, now, timeCulture, zone));
                lines.Add(t.LastUpdatedPrefix + Ago(lang, now - snapshot.UpdatedAt));
            }
            if (connection == ConnectionState.PathMismatch) lines.Add(t.TipReconnect);
            return string.Join("\r\n", lines);
        }

        private static string WindowLine(Strings t, Lang lang, bool fiveHour, LimitWindow window, long now, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            string label = fiveHour ? t.FiveHourLabel : t.SevenDayLabel;
            if (window == null) return label + " " + t.NoData;
            if (IsExpired(window, now)) return label + " " + t.ResetDone;
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(UnixTime.ToUtc(window.ResetsAt), zone);
            string time = local.ToString(timeCulture.DateTimeFormat.ShortTimePattern, timeCulture);
            string when = fiveHour ? time : DatePart(lang, local) + " " + time;
            string percent = DisplayPercent(window.UsedPercentage).ToString(CultureInfo.InvariantCulture) + "%";
            string until = Until(lang, window.ResetsAt - now);
            if (lang == Lang.Ko) return label + " " + percent + " · " + when + " 초기화 (" + until + ")";
            return label + " " + percent + " · resets " + when + " (" + until + ")";
        }

        // 6.4: 한국어 M/d(요일), 영어 ddd M/d
        private static string DatePart(Lang lang, DateTime local)
        {
            string monthDay = local.ToString("M/d", CultureInfo.InvariantCulture);
            if (lang == Lang.Ko) return monthDay + "(" + KoNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + ")";
            return EnNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + " " + monthDay;
        }

        // 툴팁의 남은 시간. 6.2와 같이 내림하고 0인 뒤 단위는 생략한다(결정 5).
        private static string Until(Lang lang, long seconds)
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

        // 마지막 갱신(결정 5)
        private static string Ago(Lang lang, long seconds)
        {
            if (seconds < 60) return lang == Lang.Ko ? "방금" : "just now";
            if (seconds < 3600) return lang == Lang.Ko ? seconds / 60 + "분 전" : seconds / 60 + " min ago";
            if (seconds < 86400) return lang == Lang.Ko ? seconds / 3600 + "시간 전" : seconds / 3600 + " h ago";
            return lang == Lang.Ko ? seconds / 86400 + "일 전" : seconds / 86400 + " d ago";
        }
    }
}
