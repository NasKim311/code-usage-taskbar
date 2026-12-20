using System.Globalization;

namespace UsageBar
{
    // 한/영 문자열. 미니 창 글자(5h, 7d, m·h·d, N/A)는 한/영 공통이라 여기에 두지 않는다(설계서 1장).
    // 메뉴·대화상자 문자열(T7)은 확인 6에서 Nas가 정한 초안이다.
    public sealed class Strings
    {
        // ── 툴팁(6.4, 8장, C4, D4) ──
        public string FiveHourLabel;
        public string SevenDayLabel;
        public string ResetLabel;
        public string NoData;
        public string ResetDone;
        public string LastUpdatedPrefix;
        public string TipNotConnected;
        public string TipConnectedNoData;
        public string TipNotAvailable;
        public string TipReconnect;

        // ── 메뉴(6.5) ──
        public string MenuConnect;
        public string MenuDisconnect;
        public string MenuReconnect;
        public string MenuAutoStart;
        public string MenuOpenConfig;
        public string MenuResetDisplay;
        public string MenuOpenDataFolder;
        public string MenuAbout;
        public string MenuExit;

        // ── 대화상자 공통 ──
        public string AppTitle;
        public string ButtonConnect;
        public string ButtonDisconnect;
        public string ButtonReconnect;
        public string ButtonLater;
        public string ButtonCancel;
        public string ButtonOk;
        public string LabelFile;
        public string LabelCurrentCommand;
        public string LabelNewCommand;
        public string LabelRestoredCommand;
        public string RemoveStatusLine;
        public string BackupNote;

        // ── 첫 실행(6.6), 연결·해제 확인(5.1 3, 5.2) ──
        public string FirstRunInstruction;
        public string FirstRunContent;
        public string ConnectInstruction;
        public string ReconnectInstruction;
        public string DisconnectInstruction;

        // ── 안내·오류(5.1, 5.2, C2·C7·C8·C9 검토) ──
        public string BadConfigDirInstruction;
        public string BadConfigDirContent;
        public string UnreadableInstruction;
        public string UnreadableContent;
        public string InvalidJsonInstruction;
        public string InvalidJsonContent;
        public string GitBashMissingInstruction;
        public string GitBashMissingContent;
        public string CompoundInstruction;
        public string CompoundContent;
        public string UnsupportedInstruction;
        public string UnsupportedContent;
        public string ExePathInstruction;
        public string ExePathContent;
        public string AlreadyConnectedInstruction;
        public string AlreadyConnectedContent;
        public string AlreadyDisconnectedInstruction;
        public string AlreadyDisconnectedContent;
        public string ChangedInstruction;
        public string ChangedContent;
        public string SaveFailedInstruction;
        public string SaveFailedContent;
        public string AutoStartFailedInstruction;
        public string AutoStartFailedContent;
        public string OpenFailedInstruction;
        public string OpenFailedContent;
        public string ResetFailedInstruction;
        public string ResetFailedContent;

        // ── 정보(6.5). 버전·GitHub 주소는 16장 6·7번이 정해지면 R 단계에서 더한다 ──
        public string AboutContent;

        public static readonly Strings Ko = new Strings
        {
            FiveHourLabel = "5시간 한도",
            SevenDayLabel = "7일 한도",
            ResetLabel = "초기화",
            NoData = "정보 없음",
            ResetDone = "초기화됨 (다음 응답 때 갱신)",
            LastUpdatedPrefix = "마지막 갱신: ",
            TipNotConnected = "우클릭 → statusline 연결",
            TipConnectedNoData = "연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다",
            TipNotAvailable = "구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)",
            TipReconnect = "다시 연결 필요",

            MenuConnect = "statusline 연결",
            MenuDisconnect = "statusline 연결 해제",
            MenuReconnect = "다시 연결",
            MenuAutoStart = "Windows 시작 시 자동 실행",
            MenuOpenConfig = "설정 파일 열기",
            MenuResetDisplay = "표시 초기화",
            MenuOpenDataFolder = "데이터 폴더 열기",
            MenuAbout = "정보",
            MenuExit = "종료",

            AppTitle = "UsageBar for Claude Code",
            ButtonConnect = "연결",
            ButtonDisconnect = "연결 해제",
            ButtonReconnect = "다시 연결",
            ButtonLater = "나중에",
            ButtonCancel = "취소",
            ButtonOk = "확인",
            LabelFile = "대상 파일",
            LabelCurrentCommand = "지금 명령",
            LabelNewCommand = "바뀔 명령",
            LabelRestoredCommand = "되돌릴 명령",
            RemoveStatusLine = "statusLine 항목을 지웁니다(UsageBar만 실행하던 statusline입니다).",
            BackupNote = "바꾸기 전에 백업합니다",

            FirstRunInstruction = "Claude Code statusline을 연결할까요?",
            FirstRunContent = "UsageBar는 Claude Code statusline이 넘겨주는 사용량(5시간·7일 한도)을 받아 작업표시줄에 표시합니다. 연결하면 Claude Code 설정 파일(settings.json)의 statusLine을 바꾸고, 바꾸기 전에 백업합니다.\n\n나중에 연결하려면 작업표시줄의 UsageBar를 우클릭하거나 UsageBar.exe를 한 번 더 실행하세요.",
            ConnectInstruction = "settings.json의 statusline을 바꿉니다",
            ReconnectInstruction = "settings.json의 UsageBar 경로를 지금 위치로 바꿉니다",
            DisconnectInstruction = "settings.json의 statusline에서 UsageBar를 뺍니다",

            BadConfigDirInstruction = "Claude 설정 폴더 경로가 올바르지 않습니다",
            BadConfigDirContent = "CLAUDE_CONFIG_DIR 환경변수 값을 확인하세요.",
            UnreadableInstruction = "settings.json을 열 수 없습니다",
            UnreadableContent = "다른 프로그램이 쓰고 있거나 권한이 없습니다. 잠시 뒤 다시 시도하세요.",
            InvalidJsonInstruction = "settings.json을 고칠 수 없습니다",
            InvalidJsonContent = "JSON 형식이 올바르지 않거나 UTF-8이 아닙니다. 파일을 고친 뒤 다시 시도하세요. UsageBar는 이 파일을 바꾸지 않았습니다.",
            GitBashMissingInstruction = "Git for Windows(Git Bash)를 찾지 못했습니다",
            GitBashMissingContent = "Windows에서 Claude Code는 Git Bash가 있어야 statusline을 실행합니다. Git for Windows를 설치한 뒤 다시 연결하거나, README의 수동 설정 방법을 참고하세요.",
            CompoundInstruction = "지금 statusline 명령은 자동으로 연결할 수 없습니다",
            CompoundContent = "여러 명령을 잇는 문법(&&, |, ; 등)이나 판별할 수 없는 문법이 들어 있습니다. README의 수동 설정 방법을 참고하세요.",
            UnsupportedInstruction = "지금 statusLine 설정은 자동으로 연결할 수 없습니다",
            UnsupportedContent = "statusLine의 type이 command가 아니거나 명령이 비어 있습니다. README의 수동 설정 방법을 참고하세요.",
            ExePathInstruction = "UsageBar.exe 경로에 $ 또는 ` 문자가 있어 연결할 수 없습니다",
            ExePathContent = "이 문자가 없는 폴더(예: %LOCALAPPDATA%\\Programs\\UsageBar)로 UsageBar.exe를 옮긴 뒤 다시 실행하세요.",
            AlreadyConnectedInstruction = "이미 연결되어 있습니다",
            AlreadyConnectedContent = "바꿀 것이 없습니다.",
            AlreadyDisconnectedInstruction = "연결되어 있지 않습니다",
            AlreadyDisconnectedContent = "statusline에 UsageBar가 없거나 직접 바꾼 명령이라 그대로 두었습니다.",
            ChangedInstruction = "그 사이 settings.json이 바뀌어 저장하지 않았습니다",
            ChangedContent = "다시 시도하세요.",
            SaveFailedInstruction = "settings.json을 저장하지 못했습니다",
            SaveFailedContent = "파일은 바뀌지 않았습니다. 다른 프로그램이 쓰고 있거나 권한이 없거나, 바로 가기(심볼릭 링크)일 수 있습니다.",
            AutoStartFailedInstruction = "자동 실행 설정을 바꾸지 못했습니다",
            AutoStartFailedContent = "레지스트리에 쓰지 못했습니다(그룹 정책 등).",
            OpenFailedInstruction = "열지 못했습니다",
            OpenFailedContent = "파일이나 폴더를 직접 여세요.",
            ResetFailedInstruction = "표시를 초기화하지 못했습니다",
            ResetFailedContent = "usage.json을 지우지 못했습니다. 잠시 뒤 다시 시도하세요.",

            AboutContent = "Claude Code 구독 사용량(5시간·7일 한도)을 작업표시줄에 표시하는 비공식 프로그램입니다. Anthropic과 관계없습니다.\n\nexe를 지우거나 옮기기 전에 statusline 연결 해제와 자동 실행 해제를 하세요."
        };

        public static readonly Strings En = new Strings
        {
            FiveHourLabel = "5-hour limit",
            SevenDayLabel = "7-day limit",
            ResetLabel = "Resets",
            NoData = "no data",
            ResetDone = "reset (updates on next response)",
            LastUpdatedPrefix = "Last updated: ",
            TipNotConnected = "Right-click → Connect statusline",
            TipConnectedNoData = "Connected — shown after Claude Code gets a response",
            TipNotAvailable = "No subscription usage info (not provided for API keys, Bedrock, etc.)",
            TipReconnect = "Reconnect needed",

            MenuConnect = "Connect statusline",
            MenuDisconnect = "Disconnect statusline",
            MenuReconnect = "Reconnect statusline",
            MenuAutoStart = "Start with Windows",
            MenuOpenConfig = "Open settings file",
            MenuResetDisplay = "Reset display",
            MenuOpenDataFolder = "Open data folder",
            MenuAbout = "About",
            MenuExit = "Exit",

            AppTitle = "UsageBar for Claude Code",
            ButtonConnect = "Connect",
            ButtonDisconnect = "Disconnect",
            ButtonReconnect = "Reconnect",
            ButtonLater = "Later",
            ButtonCancel = "Cancel",
            ButtonOk = "OK",
            LabelFile = "File",
            LabelCurrentCommand = "Current command",
            LabelNewCommand = "New command",
            LabelRestoredCommand = "Command after disconnecting",
            RemoveStatusLine = "The statusLine entry will be removed (it only ran UsageBar).",
            BackupNote = "A backup is made first",

            FirstRunInstruction = "Connect the Claude Code statusline?",
            FirstRunContent = "UsageBar shows the usage that the Claude Code statusline passes to it (5-hour and 7-day limits) on the taskbar. Connecting changes statusLine in the Claude Code settings file (settings.json) after making a backup.\n\nTo connect later, right-click UsageBar on the taskbar or run UsageBar.exe again.",
            ConnectInstruction = "Change the statusline in settings.json",
            ReconnectInstruction = "Update the UsageBar path in settings.json",
            DisconnectInstruction = "Remove UsageBar from the statusline in settings.json",

            BadConfigDirInstruction = "The Claude settings folder path is not valid",
            BadConfigDirContent = "Check the CLAUDE_CONFIG_DIR environment variable.",
            UnreadableInstruction = "Cannot open settings.json",
            UnreadableContent = "Another program may be using it, or access is denied. Try again in a moment.",
            InvalidJsonInstruction = "Cannot change settings.json",
            InvalidJsonContent = "It is not valid JSON or not UTF-8. Fix the file and try again. UsageBar did not change it.",
            GitBashMissingInstruction = "Git for Windows (Git Bash) was not found",
            GitBashMissingContent = "On Windows, Claude Code needs Git Bash to run the statusline. Install Git for Windows and connect again, or follow the manual setup in the README.",
            CompoundInstruction = "The current statusline command cannot be connected automatically",
            CompoundContent = "It chains commands (&&, |, ; and so on) or uses syntax UsageBar cannot check. Follow the manual setup in the README.",
            UnsupportedInstruction = "The current statusLine setting cannot be connected automatically",
            UnsupportedContent = "Its type is not command, or the command is empty. Follow the manual setup in the README.",
            ExePathInstruction = "UsageBar.exe cannot be connected from a path with $ or `",
            ExePathContent = "Move UsageBar.exe to a folder without these characters (for example %LOCALAPPDATA%\\Programs\\UsageBar) and run it again.",
            AlreadyConnectedInstruction = "Already connected",
            AlreadyConnectedContent = "Nothing to change.",
            AlreadyDisconnectedInstruction = "Not connected",
            AlreadyDisconnectedContent = "The statusline does not run UsageBar or was changed by hand, so it was left as is.",
            ChangedInstruction = "settings.json changed meanwhile and was not saved",
            ChangedContent = "Try again.",
            SaveFailedInstruction = "Could not save settings.json",
            SaveFailedContent = "The file was not changed. Another program may be using it, access may be denied, or it may be a symbolic link.",
            AutoStartFailedInstruction = "Could not change Start with Windows",
            AutoStartFailedContent = "Writing to the registry failed (for example, blocked by group policy).",
            OpenFailedInstruction = "Could not open it",
            OpenFailedContent = "Open the file or folder yourself.",
            ResetFailedInstruction = "Could not reset the display",
            ResetFailedContent = "usage.json could not be deleted. Try again in a moment.",

            AboutContent = "An unofficial program that shows Claude Code subscription usage (5-hour and 7-day limits) on the taskbar. Not affiliated with Anthropic.\n\nBefore deleting or moving the exe, disconnect the statusline and turn off Start with Windows."
        };

        public static Strings For(Lang lang)
        {
            return lang == Lang.Ko ? Ko : En;
        }

        // 안내·오류 대화상자 문구(T7).
        public void Problem(FlowProblem problem, out string instruction, out string content)
        {
            switch (problem)
            {
                case FlowProblem.BadConfigDir: instruction = BadConfigDirInstruction; content = BadConfigDirContent; return;
                case FlowProblem.Unreadable: instruction = UnreadableInstruction; content = UnreadableContent; return;
                case FlowProblem.InvalidJson: instruction = InvalidJsonInstruction; content = InvalidJsonContent; return;
                case FlowProblem.GitBashMissing: instruction = GitBashMissingInstruction; content = GitBashMissingContent; return;
                case FlowProblem.Compound: instruction = CompoundInstruction; content = CompoundContent; return;
                case FlowProblem.Unsupported: instruction = UnsupportedInstruction; content = UnsupportedContent; return;
                case FlowProblem.ExePath: instruction = ExePathInstruction; content = ExePathContent; return;
                case FlowProblem.AlreadyConnected: instruction = AlreadyConnectedInstruction; content = AlreadyConnectedContent; return;
                case FlowProblem.AlreadyDisconnected: instruction = AlreadyDisconnectedInstruction; content = AlreadyDisconnectedContent; return;
                case FlowProblem.Changed: instruction = ChangedInstruction; content = ChangedContent; return;
                case FlowProblem.SaveFailed: instruction = SaveFailedInstruction; content = SaveFailedContent; return;
                default: instruction = AppTitle; content = ""; return;
            }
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
