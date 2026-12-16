using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    public static class GitBashTests
    {
        private static Func<string, string> Env(params string[] pairs)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i + 1 < pairs.Length; i += 2) values[pairs[i]] = pairs[i + 1];
            return name =>
            {
                string value;
                return values.TryGetValue(name, out value) ? value : null;
            };
        }

        private static Func<string, bool> Files(params string[] existing)
        {
            var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
            return path => set.Contains(path);
        }

        private static readonly Func<string, string> NoRegistry = hive => null;

        [Test]
        public static void ConfiguredPathWins()
        {
            Assert.Equal(@"D:\Git\bin\bash.exe",
                GitBash.Find(@"D:\Git\bin\bash.exe", Env(), NoRegistry, Files(@"D:\Git\bin\bash.exe", @"C:\Program Files\Git\bin\bash.exe")), "settings env");
            Assert.Equal(@"D:/Git/bin/bash.exe",
                GitBash.Find(@"D:/Git/bin/bash.exe", Env(), NoRegistry, Files(@"D:/Git/bin/bash.exe")), "forward-slash full path accepted");
            Assert.Equal(@"E:\Git\bin\bash.exe",
                GitBash.Find(null, Env("CLAUDE_CODE_GIT_BASH_PATH", "\"E:\\Git\\bin\\bash.exe\""), NoRegistry, Files(@"E:\Git\bin\bash.exe")), "user env, quotes trimmed");
        }

        [Test]
        public static void ConfiguredButMissingFallsBackToOtherCandidates()
        {
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(@"D:\Gone\bash.exe", Env("ProgramFiles", @"C:\Program Files"), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "any candidate counts");
        }

        [Test]
        public static void FoundFromRegistryOrGitOnPath()
        {
            Func<string, string> registry = hive => hive == "HKEY_CURRENT_USER" ? @"D:\Tools\Git\" : null;
            Assert.Equal(@"D:\Tools\Git\bin\bash.exe",
                GitBash.Find(null, Env(), registry, Files(@"D:\Tools\Git\bin\bash.exe")), "registry InstallPath");
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"C:\Windows;C:\Program Files\Git\cmd"), NoRegistry, Files(@"C:\Program Files\Git\cmd\git.exe", @"C:\Program Files\Git\bin\bash.exe")), "Git\\cmd");
            Assert.Equal(@"D:\PortableGit\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"D:\PortableGit\mingw64\bin\"), NoRegistry, Files(@"D:\PortableGit\mingw64\bin\git.exe", @"D:\PortableGit\bin\bash.exe")), "mingw64\\bin");
        }

        [Test]
        public static void FallsBackToDefaultInstallFolders()
        {
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe", GitBash.Find(null, Env("ProgramFiles", @"C:\Program Files"), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "Program Files");
            Assert.Equal(@"C:\Users\nas\AppData\Local\Programs\Git\bin\bash.exe", GitBash.Find(null, Env("LOCALAPPDATA", @"C:\Users\nas\AppData\Local"), NoRegistry, Files(@"C:\Users\nas\AppData\Local\Programs\Git\bin\bash.exe")), "per-user install");
        }

        [Test]
        public static void SettingsEnvValueIsReadSafely()
        {
            Assert.Equal(@"D:\Git\bin\bash.exe", GitBash.PathFromSettings("{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":\"D:\\\\Git\\\\bin\\\\bash.exe\"}}"), "value");
            Assert.Equal(@"D:\Git\bin\bash.exe", GitBash.PathFromSettings("\uFEFF{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":\"D:\\\\Git\\\\bin\\\\bash.exe\"}}"), "BOM");
            Assert.Null(GitBash.PathFromSettings(null), "no file");
            Assert.Null(GitBash.PathFromSettings("{ broken"), "broken JSON");
            Assert.Null(GitBash.PathFromSettings("{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":5}}"), "not a string");
            Assert.Null(GitBash.PathFromSettings("{\"env\":[]}"), "env not an object");
            Assert.Null(GitBash.PathFromSettings("{}"), "no env");
            Assert.Null(GitBash.PathFromSettings("[]"), "root not an object");
            Assert.Null(GitBash.PathFromSettings("{env:{'CLAUDE_CODE_GIT_BASH_PATH':'D:\\x\\bash.exe'}}"), "loose JSON Claude Code cannot read");
        }

        [Test]
        public static void NotFound()
        {
            Func<string, string> brokenRegistry = hive => "not a path |<>";
            Assert.Null(GitBash.Find("", Env("PATH", @"C:\Windows;;""C:\bad|dir"""), brokenRegistry, Files()), "no Git Bash, odd values ignored");
            Assert.Null(GitBash.Find(null, Env("PATH", @"C:\cygwin64\bin;C:\msys64\usr\bin;C:\Tools"), NoRegistry,
                Files(@"C:\cygwin64\bin\git.exe", @"C:\cygwin64\bin\bash.exe", @"C:\msys64\usr\bin\git.exe", @"C:\msys64\usr\bin\bash.exe", @"C:\Tools\git.exe", @"C:\bin\bash.exe")),
                "git.exe outside a Git for Windows layout is not Git Bash");
            Assert.Null(GitBash.Find(@"rel\bash.exe", Env("CLAUDE_CODE_GIT_BASH_PATH", @"C:rel\bash.exe", "PATH", @"cmd;\Git\cmd"), NoRegistry,
                Files(@"rel\bash.exe", @"C:rel\bash.exe", @"cmd\git.exe", @"bin\bash.exe", @"\Git\cmd\git.exe", @"\Git\bin\bash.exe")),
                "relative paths are not candidates");
            Assert.Null(GitBash.Find(null, Env(), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "no ProgramFiles variable: no made-up default");
            Func<string, bool> throwing = path => { throw new UnauthorizedAccessException(); };
            Assert.Null(GitBash.Find(@"D:\Git\bin\bash.exe", Env("PATH", @"C:\Git\cmd", "ProgramFiles", @"C:\Program Files"), NoRegistry, throwing), "fileExists errors are skipped");
            Func<string, bool> longPathOk = path => path.EndsWith("git.exe") || path == @"C:\Program Files\Git\bin\bash.exe";
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"C:\" + new string('a', 300) + @"\cmd", "ProgramFiles", @"C:\Program Files"), NoRegistry, longPathOk), "too long PATH entry skipped without error");
        }
    }
}
