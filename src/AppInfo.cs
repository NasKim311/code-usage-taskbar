using System.Reflection;

// exe 속성(자세히 탭)에 보이는 값. 버전은 아래 AppInfo.Version 한 곳에서 가져온다(11.2).
[assembly: AssemblyTitle("UsageBar for Claude Code")]
[assembly: AssemblyProduct("UsageBar for Claude Code")]
[assembly: AssemblyDescription("UsageBar for Claude Code")]
[assembly: AssemblyCopyright("Copyright (c) 2026 NasKim311")]
[assembly: AssemblyVersion(UsageBar.AppInfo.Version + ".0")]
[assembly: AssemblyFileVersion(UsageBar.AppInfo.Version + ".0")]
[assembly: AssemblyInformationalVersion(UsageBar.AppInfo.Version)]

namespace UsageBar
{
    // 버전(SemVer 주.부.수)과 저장소 주소(11.2). 태그 v<Version>을 푸시하면 Release가 만들어지고,
    // GitHub Actions가 태그와 이 값이 같은지 확인한다.
    public static class AppInfo
    {
        public const string Version = "0.1.2";
        public const string RepoUrl = "https://github.com/NasKim311/code-usage-taskbar";
    }
}
