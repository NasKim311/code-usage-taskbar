using System.Globalization;

namespace UsageBar
{
    // 한/영 문자열. 미니 창 글자(5h, 7d, m·h·d, N/A)는 한/영 공통이라 여기에 두지 않는다(설계서 1장).
    // 메뉴·대화상자 문자열은 T7에서 더한다.
    public sealed class Strings
    {
        public string FiveHourLabel;
        public string SevenDayLabel;
        public string NoData;
        public string ResetDone;
        public string LastUpdatedPrefix;
        public string TipNotConnected;
        public string TipConnectedNoData;
        public string TipNotAvailable;
        public string TipReconnect;

        public static readonly Strings Ko = new Strings
        {
            FiveHourLabel = "5시간 한도:",
            SevenDayLabel = "7일 한도: ",   // 설계서 6.4 예시처럼 5시간 줄과 맞추려고 공백 하나를 더 둔다
            NoData = "정보 없음",
            ResetDone = "초기화됨 (다음 응답 때 갱신)",
            LastUpdatedPrefix = "마지막 갱신: ",
            TipNotConnected = "우클릭 → statusline 연결",
            TipConnectedNoData = "연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다",
            TipNotAvailable = "구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)",
            TipReconnect = "다시 연결 필요"
        };

        public static readonly Strings En = new Strings
        {
            FiveHourLabel = "5-hour limit:",
            SevenDayLabel = "7-day limit:",
            NoData = "no data",
            ResetDone = "reset (updates on next response)",
            LastUpdatedPrefix = "Last updated: ",
            TipNotConnected = "Right-click → Connect statusline",
            TipConnectedNoData = "Connected — shown after Claude Code gets a response",
            TipNotAvailable = "No subscription usage info (not provided for API keys, Bedrock, etc.)",
            TipReconnect = "Reconnect needed"
        };

        public static Strings For(Lang lang)
        {
            return lang == Lang.Ko ? Ko : En;
        }
    }

    public static class Localization
    {
        // config의 language: auto면 OS 표시 언어가 한국어일 때만 한국어(설계서 1장, 9장)
        public static Lang Resolve(string configLanguage, CultureInfo uiCulture)
        {
            if (configLanguage == "ko") return Lang.Ko;
            if (configLanguage == "en") return Lang.En;
            return uiCulture.TwoLetterISOLanguageName == "ko" ? Lang.Ko : Lang.En;
        }
    }
}
