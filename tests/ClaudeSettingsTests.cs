using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class ClaudeSettingsTests
    {
        private const string Exe = @"C:\Tools\UsageBar\UsageBar.exe";
        // settings.json 안(JSON 문자열)에 보이는 감싸기 접두사
        private const string WrappedInJson = "{ \\\"C:/Tools/UsageBar/UsageBar.exe\\\" --tee || cat; } | ";

        private static string Settings(params string[] lines)
        {
            return Text.Lines(lines) + "\n";
        }

        private static string WithCommand(string command)
        {
            return Settings("{", "  \"statusLine\": {", "    \"type\": \"command\",", "    \"command\": \"" + command + "\"", "  }", "}");
        }

        // ── 명령 해석 ──

        [Test]
        public static void RecognizesOurTwoForms()
        {
            ParsedCommand a = StatusLineCommand.Parse("\"C:/Tools/UsageBar/UsageBar.exe\" --statusline");
            Assert.Equal(CommandKind.OurStatusLine, a.Kind, "statusline form");
            Assert.Equal("C:/Tools/UsageBar/UsageBar.exe", a.ExePath, "exe path");
            ParsedCommand b = StatusLineCommand.Parse("{ \"D:/x y/usagebar.EXE\" --tee || cat; } | node ~/.claude/s.js");
            Assert.Equal(CommandKind.OurTee, b.Kind, "tee form, file name compared ignoring case");
            Assert.Equal("node ~/.claude/s.js", b.Original, "original command");
            Assert.Equal(CommandKind.Single, StatusLineCommand.Parse("\"C:/Tools/Other.exe\" --statusline").Kind, "someone else's exe");
        }

        [Test]
        public static void DetectsTopLevelOperators()
        {
            foreach (string command in new[] { "a && b", "a || b", "a; b", "a & b", "a | b", "a |& b", "a\nb" })
                Assert.Equal(CommandKind.Compound, StatusLineCommand.Parse(command).Kind, command);
            // 이 해석기가 따라가지 못하는 문법은 판별할 수 없으므로 복합으로 본다(감싸면 ; cat이 파이프 밖으로 나가는 경우를 재현한 것)
            foreach (string command in new[] {
                "echo $'a\\'b' ; c",
                "echo \"$(echo 'a\"b')\" ; c",
                "echo \"${x:-'\"'}\" ; c",
                "echo a # it's\ncat #'",
                "echo `date`",
                "echo $(date)",
                "node s.js # note" })
                Assert.Equal(CommandKind.Compound, StatusLineCommand.Parse(command).Kind, command);
        }

        // 전체 검토 B3(5.1 표): time·!는 파이프라인 맨 앞에서만 예약어라 `| ` 뒤로 감싸면 깨진다 → 복합처럼 거부
        [Test]
        public static void PipelineKeywordsAtTheStartAreRejected()
        {
            foreach (string command in new[] {
                "time node s.js", "  time\tnode s.js", "time", "time -p x", "time\t-p x", "! cat", "  ! cat", "!",
                "time(cat)", "time<in cat", "time>out cat", "!(cat)", "!<in cat", "!>out cat" })
                Assert.Equal(CommandKind.Compound, StatusLineCommand.Parse(command).Kind, command);
            // 예약어가 아니어서 감싸도 동작이 같은 것(Git Bash로 확인)
            foreach (string command in new[] {
                "timer.sh", "node time.js", "\"time\" x", "!cat", "./time x", "echo !",
                "\\time x", "TIME x", "A=1 time x", "( time x )", "time=1 cat" })
                Assert.Equal(CommandKind.Single, StatusLineCommand.Parse(command).Kind, command);
            Assert.Equal(SettingsOutcome.RejectedCompound, ClaudeSettings.PlanConnect(WithCommand("time node s.js"), Exe).Outcome, "connect is refused");
            // README의 수동 설정 형태({ … ; }로 감쌈)는 해제하면 원래 명령으로 돌아간다(5.2)
            string manual = "{ \"C:/Tools/UsageBar/UsageBar.exe\" --tee || cat; } | { time node s.js; }";
            SettingsPlan off = ClaudeSettings.PlanDisconnect(WithCommand(manual.Replace("\"", "\\\"")));
            Assert.Equal(SettingsOutcome.Disconnected, off.Outcome, "manual form disconnects");
            Assert.Equal("{ time node s.js; }", off.NewCommand, "back to the wrapped original");
        }

        [Test]
        public static void QuotedOrEscapedOperatorsAreSingle()
        {
            foreach (string command in new[] { "bash -c \"a | b\"", "echo 'a;b'", "echo a\\;b", "node \"C:/x & y/s.js\"" })
                Assert.Equal(CommandKind.Single, StatusLineCommand.Parse(command).Kind, command);
        }

        [Test]
        public static void BlankCommandIsEmpty()
        {
            Assert.Equal(CommandKind.Empty, StatusLineCommand.Parse("").Kind, "empty");
            Assert.Equal(CommandKind.Empty, StatusLineCommand.Parse("   ").Kind, "spaces");
        }

        // ── 연결 (5.1) ──

        [Test]
        public static void ConnectCreatesStatusLineWhenFileMissing()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(null, Exe);
            Assert.Equal(SettingsOutcome.Connected, plan.Outcome, "outcome");
            Assert.Equal(Settings(
                "{",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"\\\"C:/Tools/UsageBar/UsageBar.exe\\\" --statusline\"",
                "  }",
                "}"), plan.NewText, "new file");
            Assert.Equal("\"C:/Tools/UsageBar/UsageBar.exe\" --statusline", plan.NewCommand, "command for the confirm dialog");
        }

        [Test]
        public static void ConnectAppendsStatusLineAndKeepsOtherKeys()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(Settings("{", "  \"model\": \"opus\"", "}"), Exe);
            Assert.Equal(Settings(
                "{",
                "  \"model\": \"opus\",",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"\\\"C:/Tools/UsageBar/UsageBar.exe\\\" --statusline\"",
                "  }",
                "}"), plan.NewText, "appended at the end");
        }

        [Test]
        public static void ConnectWrapsSingleCommandKeepingFieldsAndOrder()
        {
            string before = Settings(
                "{",
                "  \"model\": \"opus\",",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"node ~/.claude/statusline.js\",",
                "    \"padding\": 0",
                "  },",
                "  \"theme\": \"dark\"",
                "}");
            SettingsPlan plan = ClaudeSettings.PlanConnect(before, Exe);
            Assert.Equal(SettingsOutcome.Connected, plan.Outcome, "outcome");
            Assert.Equal(before.Replace("\"node ~/.claude/statusline.js\"", "\"" + WrappedInJson + "node ~/.claude/statusline.js\""), plan.NewText, "only command changed");
            Assert.Equal("node ~/.claude/statusline.js", plan.OldCommand, "old command");
        }

        [Test]
        public static void ConnectIsNoOpWhenAlreadyConnected()
        {
            SettingsPlan again = ClaudeSettings.PlanConnect(ClaudeSettings.PlanConnect(null, Exe).NewText, Exe);
            Assert.Equal(SettingsOutcome.AlreadyConnected, again.Outcome, "statusline form");
            Assert.False(again.Changes, "no change");
            string wrapped = ClaudeSettings.PlanConnect(WithCommand("node s.js"), Exe).NewText;
            Assert.Equal(SettingsOutcome.AlreadyConnected, ClaudeSettings.PlanConnect(wrapped, @"c:\tools\usagebar\USAGEBAR.exe").Outcome, "tee form, path compared ignoring case");
        }

        [Test]
        public static void ConnectUpdatesOnlyTheExePath()
        {
            string wrapped = ClaudeSettings.PlanConnect(WithCommand("node s.js"), Exe).NewText;
            SettingsPlan moved = ClaudeSettings.PlanConnect(wrapped, @"D:\Apps\UsageBar.exe");
            Assert.Equal(SettingsOutcome.PathUpdated, moved.Outcome, "tee form");
            Assert.Equal("{ \"D:/Apps/UsageBar.exe\" --tee || cat; } | node s.js", moved.NewCommand, "original kept");
            SettingsPlan movedStatusLine = ClaudeSettings.PlanConnect(ClaudeSettings.PlanConnect(null, Exe).NewText, @"D:\Apps\UsageBar.exe");
            Assert.Equal("\"D:/Apps/UsageBar.exe\" --statusline", movedStatusLine.NewCommand, "statusline form");
        }

        [Test]
        public static void ConnectRejectsWhatItCannotWrapSafely()
        {
            SettingsPlan compound = ClaudeSettings.PlanConnect(WithCommand("a.sh && b.sh"), Exe);
            Assert.Equal(SettingsOutcome.RejectedCompound, compound.Outcome, "compound");
            Assert.False(compound.Changes, "compound untouched");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": {", "    \"type\": \"other\"", "  }", "}"), Exe).Outcome, "type is not command");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": \"text\"", "}"), Exe).Outcome, "statusLine is not an object");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(WithCommand("  "), Exe).Outcome, "blank command");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{ \"model\": ", Exe).Outcome, "invalid JSON");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("[1]", Exe).Outcome, "not an object");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{'model': 'x'}", Exe).Outcome, "not strict JSON");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{\"a\": \"\\/Date(1)\\/\"}", Exe).Outcome, "value that cannot be written back");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, @"C:\Tools$1\UsageBar.exe").Outcome, "$ in exe path");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, @"C:\a`b\UsageBar.exe").Outcome, "backtick in exe path");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, "C:\\a\ud800b\\UsageBar.exe").Outcome, "lone surrogate in exe path");
            Assert.Equal(SettingsOutcome.Connected, ClaudeSettings.PlanConnect(null, "C:\\😀\\UsageBar.exe").Outcome, "a real pair in exe path is fine");
        }

        [Test]
        public static void ConnectRejectsOtherExeNames()
        {
            // 5.1: 이름이 UsageBar.exe가 아니면 연결해도 연결로 알아보지 못한다(IsOurExe). 연결·다시 연결 모두 거부한다.
            SettingsPlan renamed = ClaudeSettings.PlanConnect(null, @"C:\Tools\UsageBar (1).exe");
            Assert.Equal(SettingsOutcome.RejectedExeName, renamed.Outcome, "renamed exe");
            Assert.False(renamed.Changes, "renamed exe: untouched");
            string connected = ClaudeSettings.PlanConnect(WithCommand("node s.js"), Exe).NewText;
            SettingsPlan moved = ClaudeSettings.PlanConnect(connected, @"D:\Apps\UsageBar (1).exe");
            Assert.Equal(SettingsOutcome.RejectedExeName, moved.Outcome, "reconnect with a renamed exe");
            Assert.False(moved.Changes, "reconnect: untouched");
            Assert.Equal(SettingsOutcome.Connected, ClaudeSettings.PlanConnect(null, @"C:\Tools\usagebar.exe").Outcome, "case is ignored like IsOurExe");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, @"C:\a$b\Usage (1).exe").Outcome, "$ is reported first");
        }

        [Test]
        public static void ConnectKeepsCrlfAndMissingTrailingNewline()
        {
            SettingsPlan crlf = ClaudeSettings.PlanConnect("{\r\n  \"model\": \"opus\"\r\n}\r\n", Exe);
            Assert.True(crlf.NewText.Contains("\"model\": \"opus\",\r\n"), "CRLF inside");
            Assert.True(crlf.NewText.EndsWith("}\r\n"), "CRLF at the end");
            Assert.False(crlf.NewText.Replace("\r\n", "").Contains("\n"), "no bare LF");
            SettingsPlan noEol = ClaudeSettings.PlanConnect("{\n  \"model\": \"opus\"\n}", Exe);
            Assert.True(noEol.NewText.EndsWith("}"), "no trailing newline kept");
        }

        [Test]
        public static void KoreanAndSpaceExePath()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(null, @"C:\사용자\홍 길동\UsageBar.exe");
            Assert.Equal("\"C:/사용자/홍 길동/UsageBar.exe\" --statusline", plan.NewCommand, "command");
            Assert.True(plan.NewText.Contains("\\\"C:/사용자/홍 길동/UsageBar.exe\\\" --statusline"), "written as raw UTF-8");
        }

        // ── 해제 (5.2) ──

        [Test]
        public static void DisconnectRestoresOriginalIncludingUserEdits()
        {
            string before = Settings("{", "  \"statusLine\": {", "    \"type\": \"command\",", "    \"command\": \"node s.js\",", "    \"padding\": 1", "  }", "}");
            string connected = ClaudeSettings.PlanConnect(before, Exe).NewText;
            Assert.Equal(before, ClaudeSettings.PlanDisconnect(connected).NewText, "exact original back");
            SettingsPlan plan = ClaudeSettings.PlanDisconnect(connected.Replace("node s.js", "node s2.js --fast"));
            Assert.Equal(SettingsOutcome.Disconnected, plan.Outcome, "outcome");
            Assert.Equal(before.Replace("node s.js", "node s2.js --fast"), plan.NewText, "user's edit kept");
        }

        [Test]
        public static void DisconnectRemovesStatusLineForm()
        {
            string before = Settings("{", "  \"model\": \"opus\",", "  \"theme\": \"dark\"", "}");
            string connected = ClaudeSettings.PlanConnect(before, Exe).NewText;
            Assert.Equal(before, ClaudeSettings.PlanDisconnect(connected).NewText, "key removed, order kept");
        }

        [Test]
        public static void DisconnectLeavesUserChangesAlone()
        {
            SettingsPlan plan = ClaudeSettings.PlanDisconnect(WithCommand("node mine.js"));
            Assert.Equal(SettingsOutcome.AlreadyDisconnected, plan.Outcome, "user's own command");
            Assert.False(plan.Changes, "untouched");
            Assert.Equal(SettingsOutcome.AlreadyDisconnected, ClaudeSettings.PlanDisconnect(null).Outcome, "no file");
        }

        // ── 쓰기·백업 (2장 4, 5.1 4·6) ──

        [Test]
        public static void ApplyWritesWithoutBomAndLeavesNoTemp()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                string old = ClaudeSettings.ReadOrNull(path);
                SettingsPlan plan = ClaudeSettings.PlanConnect(old, Exe);
                ClaudeSettings.Apply(path, old, plan.NewText, dir.PathOf("backups"), true, new DateTime(2026, 12, 14, 10, 0, 0));
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "BOM removed");
                Assert.Equal(plan.NewText, ClaudeSettings.ReadOrNull(path), "content");
                Assert.Equal(0, Directory.GetFiles(dir.Dir, "*.tmp").Length, "no temp left");
                Assert.True(File.Exists(Path.Combine(dir.PathOf("backups"), "settings.json.original")), "original kept");
            }
        }

        // 전체 검토 A1·B2(5.1 6): 교체가 1176·1177로 settings.json을 비우고 되살리지도 못하면 방금 만든 백업으로 되돌리고 저장 실패로 안내한다
        // ("다시 시도" 안내를 따라 다시 연결하면 statusLine만 든 settings.json이 만들어졌다). 읽은 뒤 정말 지워졌으면 되살리지 않고 바뀜 안내.
        [Test]
        public static void ApplyRestoresTheBackupWhenTheReplacementIsLost()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string tmp = path + ".usagebar.tmp";
                string old = "{\n  \"permissions\": {\"allow\": [\"Bash\"]}\n}\n";
                File.WriteAllText(path, old);
                FileStream holder = null;   // 백신처럼 임시 파일을 잡아 되살리기(Move)를 막는다
                Action<string, string> lost = (source, target) =>
                {
                    File.Delete(target);
                    holder = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
                    throw new IOException("Unable to move the replacement file", SharedFile.UnableToMoveReplacement);
                };
                try
                {
                    Exception error = Assert.Throws<ReplacementLostException>(
                        () => ClaudeSettings.Apply(path, old, ClaudeSettings.PlanConnect(old, Exe).NewText, dir.PathOf("backups"), true, DateTime.Now, lost),
                        "replacement lost");
                    Assert.Equal(FlowProblem.SaveFailed, SettingsFlow.ProblemForApply(error), "save failed (the file is unchanged), not 'changed, try again'");
                    Assert.Equal(old, File.ReadAllText(path), "restored from the backup");
                }
                finally
                {
                    if (holder != null) holder.Dispose();
                }

                // 읽은 뒤 다른 프로그램이 정말 지웠으면(1176이 아님) 되살리지 않고 바뀜 안내
                Action<string, string> deleted = (source, target) => { File.Delete(target); File.Replace(source, target, null); };
                Exception changed = Assert.Throws<SettingsChangedException>(
                    () => ClaudeSettings.Apply(path, old, "{\"a\": 1}\n", dir.PathOf("backups"), false, DateTime.Now, deleted), "deleted after read");
                Assert.Equal(FlowProblem.Changed, SettingsFlow.ProblemForApply(changed), "changed");
                Assert.False(File.Exists(path), "a deleted file is not brought back");
                Assert.False(File.Exists(tmp), "no temp left");
            }
        }

        [Test]
        public static void ApplyCreatesFileWhenMissingWithoutBackup()
        {
            using (var dir = new TestDir())
            {
                string path = Path.Combine(dir.PathOf("새 설정"), "settings.json");
                ClaudeSettings.Apply(path, null, ClaudeSettings.PlanConnect(null, Exe).NewText, dir.PathOf("backups"), true, DateTime.Now);
                Assert.True(File.Exists(path), "created with its folder");
                Assert.False(Directory.Exists(dir.PathOf("backups")), "nothing to back up");
            }
        }

        // 전체 검토 B1: 읽기 전용·숨김 settings.json의 백업은 보통 속성으로 만든다(정리가 지울 수 있게). 예전 버전이 남긴 읽기 전용 백업도 정리한다.
        [Test]
        public static void BackupsOfAReadOnlySettingsFileCanBePruned()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                File.WriteAllText(path, "{}\n");
                File.SetAttributes(path, FileAttributes.ReadOnly | FileAttributes.Hidden);
                try
                {
                    Assert.Throws<UnauthorizedAccessException>(
                        () => ClaudeSettings.Apply(path, "{}\n", "{\"a\": 1}\n", backups, true, new DateTime(2026, 12, 22, 9, 0, 0)), "read-only settings.json is not saved");
                }
                finally
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }
                // 압축·암호화 폴더에서는 Compressed·Encrypted가 남으므로 문제가 되는 비트만 본다
                const FileAttributes blocking = FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System;
                Assert.Equal((FileAttributes)0, File.GetAttributes(Path.Combine(backups, "settings.json.original")) & blocking, "original is not read-only or hidden");
                Assert.Equal((FileAttributes)0, File.GetAttributes(Path.Combine(backups, "settings.json.20261222-090000")) & blocking, "stamped backup is not read-only or hidden");

                // 예전 버전이 남긴 읽기 전용 백업 11개 + 방금 것 → 저장에 성공하면 10개로 줄어든다
                for (int i = 1; i <= 11; i++)
                {
                    string old = Path.Combine(backups, "settings.json.20261221-1000" + i.ToString("00"));
                    File.WriteAllText(old, "{}\n");
                    File.SetAttributes(old, FileAttributes.ReadOnly);
                }
                ClaudeSettings.Apply(path, "{}\n", "{\"a\": 1}\n", backups, true, new DateTime(2026, 12, 22, 9, 0, 1));
                Assert.Equal(10, Directory.GetFiles(backups, "settings.json.2*").Length, "read-only backups pruned to ten");
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261222-090001")), "newest kept");
                foreach (string f in Directory.GetFiles(backups)) File.SetAttributes(f, FileAttributes.Normal);   // 정리(TestDir)
            }
        }

        [Test]
        public static void ApplyKeepsOriginalAndTenStampedBackups()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                File.WriteAllText(path, "{\"n\": 0}\n");
                var start = new DateTime(2026, 12, 14, 10, 0, 0);
                for (int i = 1; i <= 12; i++)
                {
                    string old = ClaudeSettings.ReadOrNull(path);
                    ClaudeSettings.Apply(path, old, "{\"n\": " + i + "}\n", backups, true, start.AddSeconds(i));
                }
                Assert.Equal("{\"n\": 0}\n", File.ReadAllText(Path.Combine(backups, "settings.json.original")), "original is the first state");
                Assert.Equal(10, Directory.GetFiles(backups, "settings.json.2*").Length, "ten stamped backups");
                Assert.False(File.Exists(Path.Combine(backups, "settings.json.20261214-100001")), "oldest pruned");
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100012")), "newest kept");
            }
        }

        [Test]
        public static void ApplySuffixesSameSecondBackup()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                File.WriteAllText(path, "{}");
                var at = new DateTime(2026, 12, 14, 10, 0, 0);
                ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, true, at);
                ClaudeSettings.Apply(path, "{\"a\": 1}", "{\"a\": 2}", backups, false, at);
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100000")), "first");
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100000-2")), "second in the same second");
            }
        }

        [Test]
        public static void ApplyKeepsNewBackupWhenClockWentBack()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                Directory.CreateDirectory(backups);
                for (int i = 0; i < 10; i++) File.WriteAllText(Path.Combine(backups, "settings.json.20270101-00000" + i), "{}");
                File.WriteAllText(path, "{}");
                ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, false, new DateTime(2026, 12, 16, 9, 0, 0));
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261216-090000")), "new backup kept");
                Assert.Equal(10, Directory.GetFiles(backups, "settings.json.2*").Length, "still ten");
                Assert.False(File.Exists(Path.Combine(backups, "settings.json.20270101-000000")), "oldest-named other pruned");
            }
        }

        [Test]
        public static void ApplyWritesEvenIfOldBackupCannotBeDeleted()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                Directory.CreateDirectory(backups);
                for (int i = 0; i < 10; i++) File.WriteAllText(Path.Combine(backups, "settings.json.20261201-00000" + i), "{}");
                string locked = Path.Combine(backups, "settings.json.20261201-000000");
                // 백신이 잡고 있는 것처럼 지우지 못하게 연다(읽기 전용은 이제 정리가 풀고 지운다, B1)
                using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    File.WriteAllText(path, "{}");
                    ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, false, new DateTime(2026, 12, 16, 9, 0, 0));
                    Assert.Equal("{\"a\": 1}", File.ReadAllText(path), "saved although pruning failed");
                    Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261216-090000")), "new backup made");
                    Assert.True(File.Exists(locked), "the locked backup is left");
                }
            }
        }

        [Test]
        public static void NonUtf8SettingsAreRejectedNotRewritten()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                // CP949 "한글"
                byte[] cp949 = { (byte)'{', (byte)'"', (byte)'a', (byte)'"', (byte)':', (byte)'"', 0xC7, 0xD1, 0xB1, 0xDB, (byte)'"', (byte)'}' };
                File.WriteAllBytes(path, cp949);
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.ReadOrNull(path), "CP949 rejected");
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", dir.PathOf("backups"), true, DateTime.Now), "apply refuses");
                Assert.BytesEqual(cp949, File.ReadAllBytes(path), "file untouched");

                File.WriteAllBytes(path, new byte[] { 0xFF, 0xFE, (byte)'{', 0, (byte)'}', 0 });
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.ReadOrNull(path), "UTF-16 BOM rejected");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                Assert.Equal("{}", ClaudeSettings.ReadOrNull(path), "UTF-8 BOM is fine");
            }
        }

        [Test]
        public static void RealSettingsRoundTripAndNullStatusLine()
        {
            string real = Settings(
                "{",
                "  \"$schema\": \"https://json.schemastore.org/claude-code-settings.json\",",
                "  \"model\": \"opus\",",
                "  \"permissions\": {",
                "    \"allow\": [",
                "      \"Bash(git status)\",",
                "      \"Read(~/한글 폴더/**)\"",
                "    ],",
                "    \"deny\": []",
                "  },",
                "  \"env\": {",
                "    \"MAX\": \"1.50\",",
                "    \"EMOJI\": \"😀\"",
                "  },",
                "  \"hooks\": {},",
                "  \"includeCoAuthoredBy\": false,",
                "  \"cleanupPeriodDays\": 30,",
                "  \"ratio\": 0.5,",
                "  \"nothing\": null",
                "}");
            using (var dir = new TestDir())
            {
                foreach (string original in new[] { real, real.Replace("\n", "\r\n") })
                {
                    string path = dir.PathOf("settings.json");
                    string backups = dir.PathOf("backups");
                    if (Directory.Exists(backups)) Directory.Delete(backups, true);
                    File.WriteAllText(path, original);
                    SettingsPlan connect = ClaudeSettings.PlanConnect(ClaudeSettings.ReadOrNull(path), Exe);
                    Assert.Equal(SettingsOutcome.Connected, connect.Outcome, "connected");
                    ClaudeSettings.Apply(path, original, connect.NewText, backups, true, new DateTime(2026, 12, 16, 9, 0, 0));
                    string connected = ClaudeSettings.ReadOrNull(path);
                    SettingsPlan disconnect = ClaudeSettings.PlanDisconnect(connected);
                    Assert.Equal(SettingsOutcome.Disconnected, disconnect.Outcome, "disconnected");
                    Assert.Equal(original, disconnect.NewText, "connect then disconnect restores the text exactly");
                    File.Delete(Path.Combine(backups, "settings.json.original"));
                    ClaudeSettings.Apply(path, connected, disconnect.NewText, backups, false, new DateTime(2026, 12, 16, 9, 0, 1));
                    Assert.False(File.Exists(Path.Combine(backups, "settings.json.original")), "disconnect does not make an original");
                    Assert.Equal(original, File.ReadAllText(path), "file restored");
                }
            }

            SettingsPlan nullPlan = ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": null,", "  \"model\": \"opus\"", "}"), Exe);
            Assert.Equal(SettingsOutcome.Connected, nullPlan.Outcome, "null statusLine is treated as missing");
            Assert.True(nullPlan.NewText.IndexOf("\"statusLine\"") < nullPlan.NewText.IndexOf("\"model\""), "replaced in place");
        }

        [Test]
        public static void ApplyRefusesWhenFileChangedMeanwhile()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                File.WriteAllText(path, "{\"changed\": true}");
                Assert.Throws<SettingsChangedException>(() => ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", dir.PathOf("backups"), true, DateTime.Now), "refused");
                Assert.Equal("{\"changed\": true}", File.ReadAllText(path), "file untouched");
            }
        }

        // ── 상태 (5.3, 6.5) ──

        // 전체 검토 A2: 짝 없는 서로게이트 이스케이프는 다시 쓰면 U+FFFD로 바뀌므로 고쳐 쓰지 않고 JSON 오류로 거부한다(5.1 2)
        [Test]
        public static void LoneSurrogateEscapeIsRejectedNotRewritten()
        {
            // 결정의 전제: JavaScriptSerializer는 짝 없는 서로게이트를 U+FFFD로 읽는다(이게 바뀌면 이 거부가 필요한지 다시 볼 것)
            Assert.Equal("\uFFFD", (string)Json.Parse("\"\\ud800\""), "the reader turns a lone surrogate into U+FFFD");
            string text = "{\n  \"note\": \"\\ud83d\"\n}\n";
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect(text, Exe).Outcome, "connect");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanDisconnect(text).Outcome, "disconnect");
            Assert.Equal(SettingsOutcome.Connected, ClaudeSettings.PlanConnect("{\n  \"note\": \"\\ud83d\\ude00\"\n}\n", Exe).Outcome, "an escaped pair is fine");
        }

        // Step 6 검토 1(5.3): 다시 쓸 수 없는 값이 있어 연결·해제는 거부돼도 Claude Code가 읽을 수 있으면 메뉴 상태는 실제 연결을 따른다.
        // Claude Code도 읽지 못하는 느슨한 JSON은 미연결.
        [Test]
        public static void StateFollowsWhatClaudeCodeReads()
        {
            string ours = ClaudeSettings.PlanConnect(null, Exe).NewText;
            string lone = ours.Replace("{\n", "{\n  \"note\": \"\\ud83d\",\n");
            string date = ours.Replace("{\n", "{\n  \"when\": \"\\/Date(1)\\/\",\n");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanDisconnect(lone).Outcome, "lone surrogate: disconnect refused");
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(lone, Exe, p => true), "lone surrogate: still shown as connected");
            Assert.Equal(ConnectionState.PathMismatch, ClaudeSettings.GetState(lone, @"D:\New\UsageBar.exe", p => false), "lone surrogate: moved exe still detected");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanDisconnect(date).Outcome, "date value: disconnect refused");
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(date, Exe, p => true), "date value: still shown as connected");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState(ours.Replace("\"statusLine\"", "'statusLine'"), Exe, p => true), "loose JSON: not connected");
        }

        [Test]
        public static void StateReflectsConnectionAndMovedExe()
        {
            string ours = ClaudeSettings.PlanConnect(null, Exe).NewText;
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(ours, Exe, p => true), "same exe");
            Assert.Equal(ConnectionState.PathMismatch, ClaudeSettings.GetState(ours, @"D:\New\UsageBar.exe", p => false), "moved, old file gone");
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(ours, @"D:\New\UsageBar.exe", p => true), "another copy still exists");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState(null, Exe, p => true), "no file");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState("{}", Exe, p => true), "no statusLine");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState(WithCommand("node mine.js"), Exe, p => true), "user's own statusline");
        }
    }
}
