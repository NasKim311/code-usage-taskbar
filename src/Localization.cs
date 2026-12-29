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

        // ── 패널(6.7, D6). 영어는 초안이다(D6 결정: Step 4와 D8 Step 1에서 Nas가 고친다) ──
        public string PanelTitle;
        public string PanelFiveName;            // {한도}
        public string PanelSevenName;
        public string PanelSubNotAvailable;
        public string PanelSubNotConnected;
        public string PanelSubNoData;
        public string PanelSubLimit;            // {0} 한도
        public string PanelSubDanger;           // {0} 한도, {1} danger
        public string PanelSubReset;            // {0} 한도
        public string PanelSubStale;            // {0} staleMinutes
        public string PanelSubNormal;
        public string PanelChipNotAvailable;
        public string PanelChipNotConnected;
        public string PanelChipNoData;
        public string PanelChipLimit;
        public string PanelChipDanger;
        public string PanelChipReset;
        public string PanelChipStale;           // {0} 마지막 갱신과 같은 형식(34분 전)
        public string PanelChipNormal;
        public string PanelChipWarn;
        public string PanelBandNotAvailable;
        public string PanelBandNotConnected;
        public string PanelBandNoData;
        public string PanelBandLimitTitle;      // {0} 한도
        public string PanelBandLimitText;       // {0} 시각, {1} 남은 시간 문장
        public string PanelBandDanger;          // {0} 한도, {1} 사용률, {2} 남은 시간 문장
        public string PanelBandStale;           // {0} staleMinutes
        public string PanelBandReconnect;
        public string PanelLeft;                // {0} 남은 시간(6.2)
        public string PanelAwaiting;
        public string PanelResumes;             // {0} 남은 시간(6.2)
        public string PanelFiveResetTime;
        public string PanelSevenResetTime;
        public string PanelFiveResets;
        public string PanelSevenResets;
        public string PanelFiveResetsIn;
        public string PanelSevenResetsIn;
        public string PanelResetAt;
        public string PanelWait;
        public string PanelLevel;
        public string PanelLevelDanger;
        public string PanelFiveResetStatus;
        public string PanelSevenResetStatus;
        public string PanelJustReset;
        public string PanelLastUpdated;
        public string PanelNotAvailableFooter;

        // ── 메뉴(6.5) ──
        public string MenuConnect;
        public string MenuDisconnect;
        public string MenuReconnect;
        public string MenuAutoStart;
        public string MenuOpenConfig;
        public string MenuResetDisplay;
        public string MenuOpenDataFolder;
        public string MenuOpenProgramFolder;
        public string MenuAbout;
        public string MenuUninstall;
        public string MenuExit;

        // ── 대화상자 공통 ──
        public string AppTitle;
        public string ButtonConnect;
        public string ButtonDisconnect;
        public string ButtonReconnect;
        public string ButtonUninstall;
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

        // ── 메뉴로 제거(11.3) ──
        public string UninstallInstruction;
        public string UninstallDisconnect;
        public string UninstallNotConnected;
        public string UninstallOtherExe;
        public string UninstallAutoStart;
        public string UninstallData;
        public string UninstallExeStays;
        public string LeftInstruction;
        public string LeftAutoStart;
        public string LeftFolder;
        public string LeftExeInside;
        public string LeftBridges;

        // ── 안내·오류(5.1, 5.2, C2·C7·C8·C9 검토) ──
        public string BadConfigDirInstruction;
        public string BadConfigDirContent;
        public string NoDataFolderContent;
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
        public string ExeNameInstruction;
        public string ExeNameContent;
        public string AlreadyConnectedInstruction;
        public string AlreadyConnectedContent;
        public string AlreadyDisconnectedInstruction;
        public string AlreadyDisconnectedContent;
        public string ChangedInstruction;
        public string ChangedContent;
        public string SaveFailedInstruction;
        public string SaveFailedContent;
        public string StillConnectedInstruction;
        public string StillConnectedContent;
        public string NotVerifiedInstruction;
        public string NotVerifiedContent;
        public string AutoStartFailedInstruction;
        public string AutoStartFailedContent;
        public string OpenFailedInstruction;
        public string OpenFailedContent;
        public string ResetFailedInstruction;
        public string ResetFailedContent;

        // ── 정보(6.5). 버전·주소는 AppInfo(11.2), 링크 없이 글자로만 ──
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

            PanelTitle = "UsageBar 모니터",
            PanelFiveName = "5시간",
            PanelSevenName = "7일",
            PanelSubNotAvailable = "사용량 정보 제공 안 됨",
            PanelSubNotConnected = "statusline 연결 필요",
            PanelSubNoData = "첫 응답을 기다리는 중",
            PanelSubLimit = "{0} 한도 초과",
            PanelSubDanger = "{0} 사용량 {1}% 임계치 도달",
            PanelSubReset = "{0} 한도 초기화 · 새 값 대기",
            PanelSubStale = "갱신 후 {0}분 이상 경과",
            PanelSubNormal = "5시간 · 7일 구독 한도",
            PanelChipNotAvailable = "비구독 환경",
            PanelChipNotConnected = "연결 안 됨",
            PanelChipNoData = "연결 대기",
            PanelChipLimit = "일시 중지됨",
            PanelChipDanger = "한도 임박",
            PanelChipReset = "새 응답 대기",
            PanelChipStale = "{0} 데이터",
            PanelChipNormal = "정상",
            PanelChipWarn = "주의 단계",
            PanelBandNotAvailable = "API 키·Bedrock 등 구독 외 로그인 방식에서는 5시간·7일 한도 정보를 제공하지 않습니다.",
            PanelBandNotConnected = "우클릭 메뉴에서 statusline을 연결하세요.",
            PanelBandNoData = "아직 수신된 사용량 데이터가 없습니다. 첫 요청 후 자동으로 표시됩니다.",
            PanelBandLimitTitle = "{0} 한도에 도달했습니다",
            PanelBandLimitText = "{0} ({1}) 자동 초기화됩니다",
            PanelBandDanger = "{0} 한도의 {1}%를 사용했습니다. {2} 초기화됩니다.",
            PanelBandStale = "마지막 갱신 후 {0}분이 지나 위젯을 50% 흐리게 표시합니다.",
            PanelBandReconnect = "exe 위치가 바뀌어 다시 연결이 필요합니다. 우클릭 → 다시 연결",
            PanelLeft = "· {0} 남음",
            PanelAwaiting = "· — (새 값 기다림)",
            PanelResumes = "· {0} 후 재개",
            PanelFiveResetTime = "5h 초기화 시각",
            PanelSevenResetTime = "7d 초기화 시각",
            PanelFiveResets = "5h 초기화",
            PanelSevenResets = "7d 초기화",
            PanelFiveResetsIn = "5h 초기화",
            PanelSevenResetsIn = "7d 초기화",
            PanelResetAt = "초기화 예정",
            PanelWait = "남은 대기",
            PanelLevel = "사용률 단계",
            PanelLevelDanger = "위험",
            PanelFiveResetStatus = "5h 초기화 상태",
            PanelSevenResetStatus = "7d 초기화 상태",
            PanelJustReset = "방금 초기화됨",
            PanelLastUpdated = "마지막 갱신",
            PanelNotAvailableFooter = "구독 계정 로그인 시 자동 활성화",

            MenuConnect = "statusline 연결",
            MenuDisconnect = "statusline 연결 해제",
            MenuReconnect = "다시 연결",
            MenuAutoStart = "Windows 시작 시 자동 실행",
            MenuOpenConfig = "설정 파일 열기",
            MenuResetDisplay = "표시 초기화",
            MenuOpenDataFolder = "데이터 폴더 열기",
            MenuOpenProgramFolder = "프로그램 폴더 열기",
            MenuAbout = "정보",
            MenuUninstall = "UsageBar 제거…",
            MenuExit = "종료",

            AppTitle = "UsageBar",   // 제품 이름에 Claude·Anthropic 이름을 넣지 않는다(2장 5)
            ButtonConnect = "연결",
            ButtonDisconnect = "연결 해제",
            ButtonReconnect = "다시 연결",
            ButtonUninstall = "제거",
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

            UninstallInstruction = "UsageBar를 제거할까요?",
            UninstallDisconnect = "statusline 연결을 해제합니다",
            UninstallNotConnected = "연결 안 됨",
            UninstallOtherExe = "다른 위치의 UsageBar.exe와 연결되어 있습니다",
            UninstallAutoStart = "Windows 시작 시 자동 실행을 해제합니다.",
            UninstallData = "데이터 폴더를 지웁니다. 설정 백업도 함께 삭제됩니다",
            UninstallExeStays = "실행 중인 UsageBar.exe는 지우지 않습니다. 끝나면(길면 10초쯤 걸립니다) 탐색기로 위치를 보여 주니 직접 지우세요.",
            LeftInstruction = "제거한 뒤 확인할 것이 있습니다",
            LeftAutoStart = "Windows 시작 시 자동 실행을 해제하지 못했습니다. 작업 관리자의 시작 프로그램에서 UsageBar를 끄세요.",
            LeftFolder = "데이터 폴더가 남았습니다. 직접 지우세요",
            LeftExeInside = "UsageBar.exe가 이 폴더 안에 있어 남았습니다.",
            LeftBridges = "아직 끝나지 않은 statusline 실행이 있어 데이터 폴더가 다시 생길 수 있습니다. 나중에 확인해 직접 지우세요",

            BadConfigDirInstruction = "Claude 설정 폴더 경로가 올바르지 않습니다",
            BadConfigDirContent = "CLAUDE_CONFIG_DIR 환경변수 값을 확인하세요. C:\\…처럼 전체 경로여야 합니다.",
            NoDataFolderContent = "Windows 로컬 앱 데이터 폴더(%LOCALAPPDATA%)를 찾을 수 없어 UsageBar를 시작할 수 없습니다.",
            UnreadableInstruction = "settings.json을 열 수 없습니다",
            UnreadableContent = "다른 프로그램이 쓰고 있거나 권한이 없습니다. 드라이브나 네트워크 폴더가 연결되지 않았을 수도 있습니다. 잠시 뒤 다시 시도하세요.",
            InvalidJsonInstruction = "settings.json을 고칠 수 없습니다",
            InvalidJsonContent = "JSON 형식이 올바르지 않거나, UsageBar가 그대로 다시 쓸 수 없는 값(짝 없는 \\uD800 등)이 있거나, UTF-8이 아닙니다. 파일을 고친 뒤 다시 시도하세요. UsageBar는 이 파일을 바꾸지 않았습니다.",
            GitBashMissingInstruction = "Git for Windows(Git Bash)를 찾지 못했습니다",
            GitBashMissingContent = "Windows에서 Claude Code는 Git Bash가 있어야 statusline을 실행합니다. Git for Windows를 설치한 뒤 다시 연결하거나, README의 수동 설정 방법을 참고하세요.",
            CompoundInstruction = "지금 statusline 명령은 자동으로 연결할 수 없습니다",
            CompoundContent = "여러 명령을 잇는 문법(&&, |, ; 등)이나 판별할 수 없는 문법이 들어 있습니다. README의 수동 설정 방법을 참고하세요.",
            UnsupportedInstruction = "지금 statusLine 설정은 자동으로 연결할 수 없습니다",
            UnsupportedContent = "statusLine의 type이 command가 아니거나 명령이 비어 있습니다. README의 수동 설정 방법을 참고하세요.",
            ExePathInstruction = "UsageBar.exe 경로에 $, ` 또는 쓸 수 없는 글자가 있어 연결할 수 없습니다",
            ExePathContent = "UsageBar를 종료(미니 창 우클릭 → 종료)한 뒤 이 문자가 없는 폴더(예: %LOCALAPPDATA%\\Programs\\UsageBar)로 UsageBar.exe를 옮기고 다시 실행하세요. 자동 실행을 켰다면 메뉴에서 다시 켜세요.",
            ExeNameInstruction = "exe 파일 이름이 UsageBar.exe가 아니어서 연결할 수 없습니다",
            ExeNameContent = "UsageBar를 종료(미니 창 우클릭 → 종료)한 뒤 파일 이름을 UsageBar.exe로 바꾸고 다시 실행하세요. 자동 실행을 켰다면 메뉴에서 다시 켜세요.",
            AlreadyConnectedInstruction = "이미 연결되어 있습니다",
            AlreadyConnectedContent = "바꿀 것이 없습니다.",
            AlreadyDisconnectedInstruction = "연결되어 있지 않습니다",
            AlreadyDisconnectedContent = "statusline에 UsageBar가 없거나 직접 바꾼 명령이라 그대로 두었습니다.",
            ChangedInstruction = "그 사이 settings.json이 바뀌어 저장하지 않았습니다",
            ChangedContent = "다시 시도하세요.",
            SaveFailedInstruction = "settings.json을 저장하지 못했습니다",
            SaveFailedContent = "파일은 바뀌지 않았습니다. 다른 프로그램이 쓰고 있거나 권한이 없거나, 바로 가기(심볼릭 링크)일 수 있습니다.",
            StillConnectedInstruction = "settings.json의 statusline에 아직 UsageBar가 있습니다",
            StillConnectedContent = "UsageBar가 자동으로 뺄 수 없는 형식이거나 그 사이 다시 연결되었습니다. settings.json의 statusLine에서 UsageBar.exe를 실행하는 부분을 직접 지운 뒤 다시 시도하세요. 자동 실행 설정과 데이터 폴더는 그대로 두었습니다.",
            NotVerifiedInstruction = "연결이 해제됐는지 확인하지 못해 제거를 멈췄습니다",
            NotVerifiedContent = "settings.json을 다시 읽지 못했거나 그 사이 내용이 바뀌었습니다. 파일을 확인한 뒤 다시 시도하세요. 자동 실행 설정과 데이터 폴더는 그대로 두었습니다.",
            AutoStartFailedInstruction = "자동 실행 설정을 바꾸지 못했습니다",
            AutoStartFailedContent = "레지스트리에 쓰지 못했습니다(그룹 정책 등).",
            OpenFailedInstruction = "열지 못했습니다",
            OpenFailedContent = "파일이나 폴더를 직접 여세요.",
            ResetFailedInstruction = "표시를 초기화하지 못했습니다",
            ResetFailedContent = "usage.json을 지우지 못했습니다. 잠시 뒤 다시 시도하세요.",

            AboutContent = "Claude Code 구독 사용량(5시간·7일 한도)을 작업표시줄에 표시하는 비공식 프로그램입니다. Anthropic과 관계없습니다.\n\n버전 " + AppInfo.Version + "\n" + AppInfo.RepoUrl + "\n\nexe를 지우거나 옮기기 전에 statusline 연결 해제와 자동 실행 해제를 하세요."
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

            PanelTitle = "UsageBar Monitor",
            PanelFiveName = "5-hour",
            PanelSevenName = "7-day",
            PanelSubNotAvailable = "Usage info not available",
            PanelSubNotConnected = "Statusline not connected",
            PanelSubNoData = "Waiting for the first response",
            PanelSubLimit = "{0} limit reached",
            PanelSubDanger = "{0} usage reached {1}%",
            PanelSubReset = "{0} limit reset · awaiting data",
            PanelSubStale = "No update for {0}+ min",
            PanelSubNormal = "5-hour · 7-day subscription limits",
            PanelChipNotAvailable = "No subscription",
            PanelChipNotConnected = "Not connected",
            PanelChipNoData = "Waiting",
            PanelChipLimit = "Paused",
            PanelChipDanger = "Near limit",
            PanelChipReset = "Awaiting response",
            PanelChipStale = "Data from {0}",
            PanelChipNormal = "Normal",
            PanelChipWarn = "Caution",
            PanelBandNotAvailable = "5-hour and 7-day limits aren't provided for non-subscription sign-ins such as API keys or Bedrock.",
            PanelBandNotConnected = "Connect the statusline from the right-click menu.",
            PanelBandNoData = "No usage data received yet. It will appear after your first request.",
            PanelBandLimitTitle = "You've reached the {0} limit",
            PanelBandLimitText = "Resets automatically at {0} ({1})",
            PanelBandDanger = "You've used {1}% of the {0} limit. Resets {2}.",
            PanelBandStale = "No update for {0} min, so the widget is dimmed to 50%.",
            PanelBandReconnect = "The exe has moved and needs reconnecting. Right-click → Reconnect statusline",
            PanelLeft = "· {0} left",
            PanelAwaiting = "· — (awaiting new value)",
            PanelResumes = "· resumes in {0}",
            PanelFiveResetTime = "5h reset time",
            PanelSevenResetTime = "7d reset time",
            PanelFiveResets = "5h resets",
            PanelSevenResets = "7d resets",
            PanelFiveResetsIn = "5h resets in",
            PanelSevenResetsIn = "7d resets in",
            PanelResetAt = "Resets",
            PanelWait = "Resumes in",
            PanelLevel = "Usage level",
            PanelLevelDanger = "Danger",
            PanelFiveResetStatus = "5h reset status",
            PanelSevenResetStatus = "7d reset status",
            PanelJustReset = "Just reset",
            PanelLastUpdated = "Last updated",
            PanelNotAvailableFooter = "Activates automatically on subscription sign-in",

            MenuConnect = "Connect statusline",
            MenuDisconnect = "Disconnect statusline",
            MenuReconnect = "Reconnect statusline",
            MenuAutoStart = "Start with Windows",
            MenuOpenConfig = "Open settings file",
            MenuResetDisplay = "Reset display",
            MenuOpenDataFolder = "Open data folder",
            MenuOpenProgramFolder = "Open program folder",
            MenuAbout = "About",
            MenuUninstall = "Uninstall UsageBar…",
            MenuExit = "Exit",

            AppTitle = "UsageBar",   // 제품 이름에 Claude·Anthropic 이름을 넣지 않는다(2장 5)
            ButtonConnect = "Connect",
            ButtonDisconnect = "Disconnect",
            ButtonReconnect = "Reconnect",
            ButtonUninstall = "Uninstall",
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

            UninstallInstruction = "Uninstall UsageBar?",
            UninstallDisconnect = "Disconnects the statusline",
            UninstallNotConnected = "Not connected",
            UninstallOtherExe = "It is connected to a UsageBar.exe in another location",
            UninstallAutoStart = "Turns off Start with Windows.",
            UninstallData = "Deletes the data folder, including the settings backups",
            UninstallExeStays = "The running UsageBar.exe is not deleted. Its location opens in File Explorer at the end (this can take about 10 seconds) so that you can delete it.",
            LeftInstruction = "Some things are left to check",
            LeftAutoStart = "Start with Windows could not be turned off. Disable UsageBar under Startup apps in Task Manager.",
            LeftFolder = "The data folder is still there. Delete it yourself",
            LeftExeInside = "It was left because UsageBar.exe is inside this folder.",
            LeftBridges = "A statusline run has not finished yet, so the data folder may come back. Check later and delete it yourself",

            BadConfigDirInstruction = "The Claude settings folder path is not valid",
            BadConfigDirContent = "Check the CLAUDE_CONFIG_DIR environment variable. It must be a full path, such as C:\\….",
            NoDataFolderContent = "UsageBar cannot start because the Windows local application data folder (%LOCALAPPDATA%) was not found.",
            UnreadableInstruction = "Cannot open settings.json",
            UnreadableContent = "Another program may be using it, access may be denied, or its drive or network folder may not be connected. Try again in a moment.",
            InvalidJsonInstruction = "Cannot change settings.json",
            InvalidJsonContent = "It is not valid JSON, has a value UsageBar cannot write back unchanged (such as a lone \\uD800), or is not UTF-8. Fix the file and try again. UsageBar did not change it.",
            GitBashMissingInstruction = "Git for Windows (Git Bash) was not found",
            GitBashMissingContent = "On Windows, Claude Code needs Git Bash to run the statusline. Install Git for Windows and connect again, or follow the manual setup in the README.",
            CompoundInstruction = "The current statusline command cannot be connected automatically",
            CompoundContent = "It chains commands (&&, |, ; and so on) or uses syntax UsageBar cannot check. Follow the manual setup in the README.",
            UnsupportedInstruction = "The current statusLine setting cannot be connected automatically",
            UnsupportedContent = "Its type is not command, or the command is empty. Follow the manual setup in the README.",
            ExePathInstruction = "UsageBar.exe cannot be connected from a path with $, ` or an unusable character",
            ExePathContent = "Exit UsageBar (right-click the bar → Exit), move UsageBar.exe to a folder without these characters (for example %LOCALAPPDATA%\\Programs\\UsageBar), and run it again. If you turned on Start with Windows, turn it on again from the menu.",
            ExeNameInstruction = "Cannot connect because the exe file is not named UsageBar.exe",
            ExeNameContent = "Exit UsageBar (right-click the bar → Exit), rename the file to UsageBar.exe, and run it again. If you turned on Start with Windows, turn it on again from the menu.",
            AlreadyConnectedInstruction = "Already connected",
            AlreadyConnectedContent = "Nothing to change.",
            AlreadyDisconnectedInstruction = "Not connected",
            AlreadyDisconnectedContent = "The statusline does not run UsageBar or was changed by hand, so it was left as is.",
            ChangedInstruction = "settings.json changed meanwhile and was not saved",
            ChangedContent = "Try again.",
            SaveFailedInstruction = "Could not save settings.json",
            SaveFailedContent = "The file was not changed. Another program may be using it, access may be denied, or it may be a symbolic link.",
            StillConnectedInstruction = "The statusline in settings.json still runs UsageBar",
            StillConnectedContent = "It is in a form UsageBar cannot remove automatically, or it was connected again meanwhile. Delete the part of statusLine in settings.json that runs UsageBar.exe, then try again. Start with Windows and the data folder were left as they are.",
            NotVerifiedInstruction = "Stopped because the disconnection could not be confirmed",
            NotVerifiedContent = "settings.json could not be read again, or it changed meanwhile. Check the file and try again. Start with Windows and the data folder were left as they are.",
            AutoStartFailedInstruction = "Could not change Start with Windows",
            AutoStartFailedContent = "Writing to the registry failed (for example, blocked by group policy).",
            OpenFailedInstruction = "Could not open it",
            OpenFailedContent = "Open the file or folder yourself.",
            ResetFailedInstruction = "Could not reset the display",
            ResetFailedContent = "usage.json could not be deleted. Try again in a moment.",

            AboutContent = "An unofficial program that shows Claude Code subscription usage (5-hour and 7-day limits) on the taskbar. Not affiliated with Anthropic.\n\nVersion " + AppInfo.Version + "\n" + AppInfo.RepoUrl + "\n\nBefore deleting or moving the exe, disconnect the statusline and turn off Start with Windows."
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
                case FlowProblem.ExeName: instruction = ExeNameInstruction; content = ExeNameContent; return;
                case FlowProblem.AlreadyConnected: instruction = AlreadyConnectedInstruction; content = AlreadyConnectedContent; return;
                case FlowProblem.AlreadyDisconnected: instruction = AlreadyDisconnectedInstruction; content = AlreadyDisconnectedContent; return;
                case FlowProblem.Changed: instruction = ChangedInstruction; content = ChangedContent; return;
                case FlowProblem.SaveFailed: instruction = SaveFailedInstruction; content = SaveFailedContent; return;
                case FlowProblem.StillConnected: instruction = StillConnectedInstruction; content = StillConnectedContent; return;
                case FlowProblem.NotVerified: instruction = NotVerifiedInstruction; content = NotVerifiedContent; return;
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
