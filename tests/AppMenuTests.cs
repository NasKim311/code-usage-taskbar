using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace UsageBar.Tests
{
    public static class AppMenuTests
    {
        private const string Exe = @"C:\Tools\UsageBar\UsageBar.exe";
        private static readonly Func<string, string> GitFound = text => @"C:\Program Files\Git\bin\bash.exe";
        private static readonly Func<string, string> GitMissing = text => null;

        private static string Commands(List<MenuEntry> menu)
        {
            return string.Join(",", menu.Select(e => e.IsSeparator ? "-" : e.Command.ToString()));
        }

        // 13단계(전체 검토 E4): 한/영 문구의 자리표시자({0}{1}{2})가 같다(string.Format이 한쪽만 깨지지 않게).
        [Test]
        public static void KoreanAndEnglishUseTheSamePlaceholders()
        {
            var placeholder = new System.Text.RegularExpressions.Regex(@"\{(\d+)[^}]*\}");
            int checkedCount = 0;
            foreach (FieldInfo field in typeof(Strings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(string)) continue;
                string ko = (string)field.GetValue(Strings.Ko);
                string en = (string)field.GetValue(Strings.En);
                Assert.NotNull(ko, field.Name + " ko");
                Assert.NotNull(en, field.Name + " en");
                string koSet = string.Join(",", placeholder.Matches(ko).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(v => v));
                string enSet = string.Join(",", placeholder.Matches(en).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(v => v));
                Assert.Equal(koSet, enSet, field.Name + " placeholders");
                if (koSet.Length > 0) checkedCount++;
            }
            Assert.True(checkedCount >= 10, "found the formatted strings: " + checkedCount);
        }

        [Test]
        public static void MenuShowsOneConnectItemForEachState()   // 6.5
        {
            List<MenuEntry> menu = MenuModel.Build(ConnectionState.NotConnected, true, Strings.Ko);
            Assert.Equal("Connect,-,AutoStart,OpenConfig,ResetDisplay,OpenDataFolder,OpenProgramFolder,-,About,Uninstall,Exit", Commands(menu), "items in 6.5 order");
            Assert.Equal("statusline 연결", menu[0].Text, "connect text");
            Assert.True(menu[2].Checked, "start with Windows is checked");
            List<MenuEntry> connected = MenuModel.Build(ConnectionState.Connected, false, Strings.Ko);
            Assert.Equal(MenuCommand.Disconnect, connected[0].Command, "connected → disconnect");
            Assert.False(connected[2].Checked, "start with Windows unchecked");
            Assert.Equal(MenuCommand.Reconnect, MenuModel.Build(ConnectionState.PathMismatch, false, Strings.Ko)[0].Command, "path mismatch → reconnect");
            Assert.Equal("Exit", MenuModel.Build(ConnectionState.Connected, false, Strings.En).Last().Text, "english");
        }

        [Test]
        public static void ProgramFolderItemSelectsTheExe()   // 6.5 프로그램 폴더 열기(2026-12-22)
        {
            List<MenuEntry> ko = MenuModel.Build(ConnectionState.Connected, false, Strings.Ko);
            List<MenuEntry> en = MenuModel.Build(ConnectionState.Connected, false, Strings.En);
            int index = ko.FindIndex(e => e.Command == MenuCommand.OpenProgramFolder);
            Assert.Equal(MenuCommand.OpenDataFolder, ko[index - 1].Command, "right below the data folder");
            Assert.Equal("프로그램 폴더 열기", ko[index].Text, "korean text");
            Assert.Equal("Open program folder", en[index].Text, "english text");
            Assert.Equal("/select,\"C:\\Users\\a b\\Apps, x\\UsageBar.exe\"", GuiApp.ExplorerSelectArguments(@"C:\Users\a b\Apps, x\UsageBar.exe"), "quoted path with space and comma");
        }

        // 전체 검토 B5(5.1 4): settings.json.original은 새로 연결할 때만 만든다. 경로 갱신(이미 연결된 상태)은 원본으로 남기지 않는다.
        [Test]
        public static void OriginalBackupIsMadeOnlyForANewConnection()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                string original = Path.Combine(backups, "settings.json.original");
                Func<string> at = () => path;
                // 예전 위치로 연결된 상태(원본 백업 없음)에서 exe를 옮겨 다시 연결 → 경로 갱신
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, @"C:\Old\UsageBar.exe").NewText);
                SettingsFlow moved = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(SettingsOutcome.PathUpdated, moved.Plan.Outcome, "path update");
                Assert.Null(SettingsFlow.Apply(moved, backups, true), "saved");
                Assert.False(File.Exists(original), "a connected state is not kept as the original");
                Assert.Equal(1, Directory.GetFiles(backups, "settings.json.2*").Length, "a stamped backup is still made");
                // 해제 뒤 새로 연결 → 그때의 상태가 원본
                SettingsFlow off = SettingsFlow.PrepareDisconnect(at);
                Assert.Null(SettingsFlow.Apply(off, backups, false), "disconnected");
                Assert.False(File.Exists(original), "disconnect makes no original");
                string beforeConnect = File.ReadAllText(path);
                SettingsFlow fresh = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(SettingsOutcome.Connected, fresh.Plan.Outcome, "new connection");
                Assert.Null(SettingsFlow.Apply(fresh, backups, true), "connected");
                Assert.Equal(beforeConnect, File.ReadAllText(original), "original is the state before the new connection");
            }
        }

        [Test]
        public static void ConnectChecksSettingsThenGitBashThenThePlan()   // 5.1
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                SettingsFlow ok = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(FlowProblem.None, ok.Problem, "no file yet: connect");
                Assert.Equal(SettingsOutcome.Connected, ok.Plan.Outcome, "plan");
                Assert.Null(ok.Text, "nothing read");
                Assert.Equal(FlowProblem.GitBashMissing, SettingsFlow.PrepareConnect(at, Exe, GitMissing).Problem, "no Git Bash");
                Assert.Equal(FlowProblem.ExePath, SettingsFlow.PrepareConnect(at, @"C:\a$b\UsageBar.exe", GitFound).Problem, "$ in the exe path");
                Assert.Equal(FlowProblem.ExeName, SettingsFlow.PrepareConnect(at, @"C:\Tools\UsageBar (1).exe", GitFound).Problem, "renamed exe");

                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"a && b\"}}");
                SettingsFlow compound = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(FlowProblem.Compound, compound.Problem, "compound command");
                Assert.Equal("a && b", compound.Plan.OldCommand, "command shown to the user");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"other\"}}");
                Assert.Equal(FlowProblem.Unsupported, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "not a command");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, Exe).NewText);
                Assert.Equal(FlowProblem.AlreadyConnected, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "already connected");
                SettingsFlow moved = SettingsFlow.PrepareConnect(at, @"D:\New\UsageBar.exe", GitFound);
                Assert.Equal(FlowProblem.None, moved.Problem, "exe moved: path update");
                Assert.Equal(SettingsOutcome.PathUpdated, moved.Plan.Outcome, "reconnect plan");
            }
        }

        [Test]
        public static void UnreadableSettingsStopBeforeAnyChange()   // 5.1 2, C7·C8 검토, 확인 2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                File.WriteAllBytes(path, new byte[] { (byte)'{', 0xC7, 0xD1, (byte)'}' });   // UTF-8 아님(CP949)
                string seen = "not called";
                SettingsFlow invalid = SettingsFlow.PrepareConnect(at, Exe, text =>
                {
                    seen = text;
                    return @"C:\Git\bin\bash.exe";
                });
                Assert.Equal(FlowProblem.InvalidJson, invalid.Problem, "JSON error after the Git Bash check");
                Assert.Null(seen, "settings env candidate skipped");
                Assert.Equal(FlowProblem.GitBashMissing, SettingsFlow.PrepareConnect(at, Exe, GitMissing).Problem, "missing Git Bash is reported first");
                Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: JSON error");
                string loose = "{'statusLine':{'type':'command','command':'x'}}";   // UTF-8이지만 엄격 JSON이 아님(5.1 2)
                File.WriteAllText(path, loose);
                string looseSeen = null;
                SettingsFlow looseFlow = SettingsFlow.PrepareConnect(at, Exe, text =>
                {
                    looseSeen = text;
                    return @"C:\Git\bin\bash.exe";
                });
                Assert.Equal(loose, looseSeen, "UTF-8 text goes to the Git Bash check (GitBash skips its env, C8)");
                Assert.Equal(FlowProblem.InvalidJson, looseFlow.Problem, "loose JSON");
                Assert.Equal(SettingsOutcome.RejectedInvalidJson, looseFlow.Plan.Outcome, "rejected by the strict check");
                Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: loose JSON");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(FlowProblem.Unreadable, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "locked file");
                    Assert.Equal(FlowProblem.Unreadable, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: locked file");
                }
                Assert.Equal(FlowProblem.BadConfigDir, SettingsFlow.PrepareConnect(() => { throw new ArgumentException("bad"); }, Exe, GitFound).Problem, "bad CLAUDE_CONFIG_DIR");
            }
        }

        [Test]
        public static void DisconnectRestoresOnlyOurForms()   // 5.2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                Assert.Equal(FlowProblem.AlreadyDisconnected, SettingsFlow.PrepareDisconnect(at).Problem, "no file");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"{ \\\"C:/Tools/UsageBar/UsageBar.exe\\\" --tee || cat; } | node s.js\"}}");
                SettingsFlow flow = SettingsFlow.PrepareDisconnect(at);
                Assert.Equal(FlowProblem.None, flow.Problem, "ours");
                Assert.Equal("node s.js", flow.Plan.NewCommand, "command after disconnecting");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, Exe).NewText);   // UsageBar만 실행하던 statusline
                SettingsFlow alone = SettingsFlow.PrepareDisconnect(at);
                Assert.Equal(FlowProblem.None, alone.Problem, "ours alone");
                Assert.Null(alone.Plan.NewCommand, "statusLine is removed (RemoveStatusLine text in the dialog)");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"node mine.js\"}}");
                Assert.Equal(FlowProblem.AlreadyDisconnected, SettingsFlow.PrepareDisconnect(at).Problem, "user's own statusline");
            }
        }

        private static void WriteCommand(string path, string command)
        {
            File.WriteAllText(path, "{\"model\":\"opus\",\"statusLine\":{\"type\":\"command\",\"command\":\"" + command.Replace("\"", "\\\"") + "\"}}");
        }

        // 11.3 1·2: 연결되지 않았거나 파일이 없으면 해제를 건너뛰고(바꿀 것 없음), 연결됐으면 다른 위치의 exe도 함께 해제한다.
        [Test]
        public static void UninstallDisconnectsOnlyWhenConnected()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                Action<string> skips = name =>
                {
                    SettingsFlow flow = SettingsFlow.PrepareUninstall(at);
                    Assert.Equal(FlowProblem.None, flow.Problem, name + ": goes on");
                    Assert.False(flow.Plan.Changes, name + ": nothing to disconnect");
                    Assert.Equal(path, flow.SettingsPath, name + ": path for the dialog");
                    Assert.Equal(FlowProblem.None, SettingsFlow.VerifyRemoved(at).Problem, name + ": verified");
                };
                skips("no file");
                Assert.False(File.Exists(path), "settings.json is not created");
                File.WriteAllText(path, "{\"model\":\"opus\"}");
                skips("no statusLine");
                File.WriteAllText(path, "{\"statusLine\":null}");
                skips("null statusLine");
                WriteCommand(path, "node mine.js");
                skips("the user's own command");

                foreach (string command in new[]
                {
                    "\"C:/Tools/UsageBar/UsageBar.exe\" --statusline",
                    "{ \"C:/Tools/UsageBar/UsageBar.exe\" --tee || cat; } | node s.js",
                    "{ \"D:/Other/UsageBar.exe\" --tee || cat; } | node s.js",
                    "{ \"C:/Tools/UsageBar/UsageBar.exe\" --tee || cat; } | { node a.js && node b.js; }"   // README 수동 설정 형식
                })
                {
                    WriteCommand(path, command);
                    SettingsFlow flow = SettingsFlow.PrepareUninstall(at);
                    Assert.Equal(FlowProblem.None, flow.Problem, "connected: " + command);
                    Assert.True(flow.Plan.Changes, "disconnects: " + command);
                    Assert.Equal(FlowProblem.StillConnected, SettingsFlow.VerifyRemoved(at).Problem, "not removed yet: " + command);
                    Assert.Null(SettingsFlow.Apply(flow, dir.PathOf("backups"), false), "saved: " + command);
                    Assert.Equal(FlowProblem.None, SettingsFlow.VerifyRemoved(at).Problem, "removed: " + command);
                    string saved = File.ReadAllText(path);
                    Assert.False(saved.Contains("UsageBar"), "no UsageBar left: " + saved);
                    Assert.True(saved.Contains("\"model\": \"opus\""), "other keys stay: " + saved);
                    if (command.Contains("s.js")) Assert.True(saved.Contains("\"node s.js\""), "the user's command stays: " + saved);
                }
            }
        }

        // 11.3 1·3: 뗄 수 없는 연결이 남아 있거나 확인할 수 없으면 멈춘다(아무 파일도 지우지 않게).
        [Test]
        public static void UninstallStopsWhenItCannotBeSure()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                Action<FlowProblem, string> stops = (problem, name) =>
                {
                    Assert.Equal(problem, SettingsFlow.PrepareUninstall(at).Problem, name + ": prepare");
                    Assert.Equal(problem, SettingsFlow.VerifyRemoved(at).Problem, name + ": verify");
                };
                foreach (string command in new[]
                {
                    "{ \"C:/Tools/UsageBar/UsageBar.exe\"  --tee || cat; } | node s.js",   // 띄어쓰기가 다름
                    "c:/tools/usagebar.EXE --tee | node s.js",                                // 따옴표 없음, 대소문자 다름
                    "\"C:/Tools/UsageBar\" --tee | node s.js",                                // Git Bash는 .exe 없이도 실행한다
                    "\"C:/Tools/UsageBar\" --statusline",
                    "\"C:/Tools/UsageBar (1).exe\" --tee | node s.js"                         // 받을 때 이름이 바뀐 exe
                })
                {
                    WriteCommand(path, command);
                    SettingsFlow flow = SettingsFlow.PrepareUninstall(at);
                    Assert.Equal(command, flow.Plan.OldCommand, "command shown to the user");
                    stops(FlowProblem.StillConnected, command);
                }
                File.WriteAllText(path, "{'statusLine':null}");
                stops(FlowProblem.InvalidJson, "loose JSON");
                File.WriteAllText(path, "{}", System.Text.Encoding.Unicode);
                stops(FlowProblem.InvalidJson, "UTF-16");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    stops(FlowProblem.Unreadable, "locked file");
                }
                Func<string> bad = () => { throw new ArgumentException("bad"); };
                Assert.Equal(FlowProblem.BadConfigDir, SettingsFlow.PrepareUninstall(bad).Problem, "bad CLAUDE_CONFIG_DIR: prepare");
                Assert.Equal(FlowProblem.BadConfigDir, SettingsFlow.VerifyRemoved(bad).Problem, "bad CLAUDE_CONFIG_DIR: verify");
                Assert.True(SettingsFlow.IsWarning(FlowProblem.StillConnected), "shown as a warning");
            }
        }

        // 11.3 1: UsageBar라는 글자만 있거나 옵션만 있는 관계없는 명령은 막지 않는다.
        [Test]
        public static void UninstallIgnoresUnrelatedCommands()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                foreach (string command in new[] { "node C:/work/UsageBar/line.js", "mytool --tee log.txt", "other.exe --statusline" })
                {
                    WriteCommand(path, command);
                    Assert.Equal(FlowProblem.None, SettingsFlow.VerifyRemoved(() => path).Problem, command);
                }
            }
        }

        // 11.3 1·3: 접근하지 못한 settings.json을 "없음"으로 보고 백업까지 지우지 않는다. 정말 없을 때만 건너뛴다.
        [Test]
        public static void UninstallTellsMissingFromUnreachable()
        {
            using (var dir = new TestDir())
            {
                Action<FlowProblem, string, string> check = (expected, path, name) =>
                {
                    Assert.Equal(expected, SettingsFlow.PrepareUninstall(() => path).Problem, name + ": prepare");
                    Assert.Equal(expected, SettingsFlow.VerifyRemoved(() => path).Problem, name + ": verify");
                };
                check(FlowProblem.None, dir.PathOf("settings.json"), "no file");
                check(FlowProblem.None, dir.PathOf(@".claude\settings.json"), "no settings folder");
                check(FlowProblem.None, dir.PathOf(@"a\b\settings.json"), "no parent folders");

                string folder = dir.PathOf("folder.json");
                Directory.CreateDirectory(folder);
                check(FlowProblem.Unreadable, folder, "a folder in its place");

                string[] drives = Directory.GetLogicalDrives();
                char letter = "QXYZWVUTSRPONMLKJIHGFEDBA".FirstOrDefault(c => !drives.Any(d => char.ToUpperInvariant(d[0]) == c));
                if (letter != '\0') check(FlowProblem.Unreadable, letter + @":\claude\settings.json", "drive not connected");

                string target = dir.PathOf("target");
                string link = dir.PathOf("link");
                Directory.CreateDirectory(target);
                TestLinks.Junction(link, target);
                try
                {
                    Directory.Delete(target);
                    check(FlowProblem.Unreadable, Path.Combine(link, "settings.json"), "settings folder link is broken");
                }
                finally
                {
                    Directory.Delete(link);
                }
            }
        }

        // 11.3 3: 두 번 감싼 명령은 한 번에 하나만 떼어지므로 해제한 뒤 확인이 멈추게 한다. 다시 하면 안쪽도 떼어진다.
        [Test]
        public static void UninstallStopsAfterRemovingOnlyTheOuterWrap()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                WriteCommand(path, "{ \"C:/A/UsageBar.exe\" --tee || cat; } | { \"C:/B/UsageBar.exe\" --tee || cat; } | node s.js");
                Assert.Null(SettingsFlow.Apply(SettingsFlow.PrepareUninstall(at), dir.PathOf("backups"), false), "outer removed");
                Assert.Equal(FlowProblem.StillConnected, SettingsFlow.VerifyRemoved(at).Problem, "inner still runs UsageBar");
                SettingsFlow inner = SettingsFlow.PrepareUninstall(at);
                Assert.Equal("{ \"C:/B/UsageBar.exe\" --tee || cat; } | node s.js", inner.Plan.OldCommand, "inner command is intact");
                Assert.Null(SettingsFlow.Apply(inner, dir.PathOf("backups"), false), "inner removed");
                Assert.Equal(FlowProblem.None, SettingsFlow.VerifyRemoved(at).Problem, "nothing left");
                Assert.True(File.ReadAllText(path).Contains("\"node s.js\""), "the user's command stays");
            }
        }

        [Test]
        public static void UninstallItemSitsBetweenAboutAndExit()   // 6.5, 14단계 결정
        {
            foreach (ConnectionState state in Enum.GetValues(typeof(ConnectionState)))
            {
                List<MenuEntry> ko = MenuModel.Build(state, false, Strings.Ko);
                int index = ko.FindIndex(e => e.Command == MenuCommand.Uninstall);
                Assert.Equal(MenuCommand.About, ko[index - 1].Command, "below About: " + state);
                Assert.Equal(MenuCommand.Exit, ko[index + 1].Command, "above Exit: " + state);
                Assert.Equal("UsageBar 제거…", ko[index].Text, "korean text");
                Assert.Equal("Uninstall UsageBar…", MenuModel.Build(state, false, Strings.En)[index].Text, "english text");
            }
        }

        // 11.3 1: 확인 창 본문. 연결 상태에 따라 대상 파일, 다른 위치의 exe, "연결 안 됨"을 보인다.
        [Test]
        public static void UninstallConfirmationSaysWhatWillChange()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                const string data = @"C:\Data\UsageBar";
                foreach (Strings t in new[] { Strings.Ko, Strings.En })
                {
                    Func<string> body = () => UninstallText.Confirm(t, SettingsFlow.PrepareUninstall(() => path), Exe, data);
                    File.Delete(path);
                    string none = body();
                    Assert.True(none.Contains(t.UninstallNotConnected + ":\n" + path), "not connected, with the path: " + none);
                    Assert.False(none.Contains(t.UninstallDisconnect), "nothing to disconnect: " + none);
                    WriteCommand(path, "node mine.js");
                    Assert.Equal(none, body(), "the user's own command: same as no file");

                    WriteCommand(path, "{ \"C:/Tools/UsageBar/UsageBar.exe\" --tee || cat; } | node s.js");
                    string ours = body();
                    Assert.True(ours.Contains(t.UninstallDisconnect + ":\n" + path), "disconnects this file: " + ours);
                    Assert.False(ours.Contains(t.UninstallNotConnected), "connected: " + ours);
                    Assert.False(ours.Contains(t.UninstallOtherExe), "this exe: no extra path: " + ours);
                    WriteCommand(path, "\"D:/Other/UsageBar.exe\" --statusline");
                    string other = body();
                    Assert.True(other.Contains(t.UninstallOtherExe + ":\nD:\\Other\\UsageBar.exe"), "the other exe's path: " + other);

                    foreach (string text in new[] { none, ours, other })
                    {
                        Assert.True(text.Contains(t.UninstallAutoStart), "start with Windows: " + text);
                        Assert.True(text.Contains(t.UninstallData + ":\n" + data), "data folder: " + text);
                        Assert.True(text.EndsWith(t.UninstallExeStays, StringComparison.Ordinal), "the exe stays: " + text);
                    }
                }
                Assert.True(Strings.Ko.UninstallData.Contains("설정 백업도 함께 삭제됩니다"), "11.3 1 wording");
            }
        }

        // 11.3 4: 남은 것만 이유·경로와 함께 알린다.
        [Test]
        public static void UninstallReportsOnlyWhatIsLeft()
        {
            const string data = @"C:\Data\UsageBar";
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                Assert.Null(UninstallText.Left(t, new UninstallResult(), data, Exe), "nothing left: no dialog");
                Assert.Equal(t.LeftAutoStart, UninstallText.Left(t, new UninstallResult { AutoStartLeft = true }, data, Exe), "start with Windows");
                Assert.Equal(t.LeftFolder + ":\n" + data, UninstallText.Left(t, new UninstallResult { FolderLeft = true }, data, Exe), "folder and its path");
                Assert.Equal(t.LeftFolder + ":\n" + data + "\n" + t.LeftExeInside,
                    UninstallText.Left(t, new UninstallResult { FolderLeft = true }, data, @"c:\data\usagebar\bin\UsageBar.exe"), "because the exe is inside");
                Assert.Equal(t.LeftFolder + ":\n" + data,
                    UninstallText.Left(t, new UninstallResult { FolderLeft = true }, data, @"C:\Data\UsageBar2\UsageBar.exe"), "a folder with a similar name is not inside");
                Assert.Equal(t.LeftBridges + ":\n" + data, UninstallText.Left(t, new UninstallResult { BridgesLeft = true }, data, Exe), "the folder may come back");
                Assert.Equal(t.LeftAutoStart + "\n\n" + t.LeftFolder + ":\n" + data + "\n\n" + t.LeftBridges + ":\n" + data,
                    UninstallText.Left(t, new UninstallResult { AutoStartLeft = true, FolderLeft = true, BridgesLeft = true }, data, Exe), "all in one message");
            }
        }

        // 11.3 2·3: 해제를 저장하고 다시 읽어 확인한다. Problem이 None일 때만 다음(삭제)으로 넘어간다.
        [Test]
        public static void DisconnectAndVerifyIsOnlyFineWhenNothingIsLeft()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                Func<string> at = () => path;
                const string ours = "{ \"C:/A/UsageBar.exe\" --tee || cat; } | node s.js";
                Func<SettingsFlow, SettingsFlow> run = flow => SettingsFlow.DisconnectAndVerify(flow, at, backups);

                Assert.Equal(FlowProblem.None, run(SettingsFlow.PrepareUninstall(at)).Problem, "no file: nothing to do");
                WriteCommand(path, ours);
                Assert.Equal(FlowProblem.None, run(SettingsFlow.PrepareUninstall(at)).Problem, "disconnected");
                Assert.True(File.ReadAllText(path).Contains("\"node s.js\""), "the user's command stays");

                SettingsFlow skipped = SettingsFlow.PrepareUninstall(at);
                WriteCommand(path, ours);   // 확인 창이 떠 있는 동안 다시 연결됨
                Assert.Equal(FlowProblem.StillConnected, run(skipped).Problem, "connected again meanwhile");

                SettingsFlow stale = SettingsFlow.PrepareUninstall(at);
                WriteCommand(path, ours + " --mine");
                SettingsFlow changed = run(stale);
                Assert.Equal(FlowProblem.Changed, changed.Problem, "saving fails: file changed meanwhile");
                Assert.Equal(path, changed.SettingsPath, "path for the message");
                Assert.True(File.ReadAllText(path).Contains("--mine"), "the change is kept");

                WriteCommand(path, "{ \"C:/A/UsageBar.exe\" --tee || cat; } | " + ours.Replace("C:/A", "C:/B"));
                SettingsFlow inner = run(SettingsFlow.PrepareUninstall(at));
                Assert.Equal(FlowProblem.StillConnected, inner.Problem, "wrapped twice");
                Assert.Equal(ours.Replace("C:/A", "C:/B"), inner.Plan.OldCommand, "the command that is left, for the message");

                WriteCommand(path, ours);
                string broken = dir.PathOf("broken.json");
                File.WriteAllText(broken, "{");
                SettingsFlow unsure = SettingsFlow.DisconnectAndVerify(SettingsFlow.PrepareUninstall(at), () => broken, backups);   // 저장한 뒤 읽으니 망가져 있음
                Assert.Equal(FlowProblem.NotVerified, unsure.Problem, "cannot confirm");
            }
        }

        // 11.3 3: 해제를 저장한 뒤에는 "파일을 바꾸지 않았습니다" 같은 읽기 문제 안내가 틀릴 수 있어 확인 실패로 알린다.
        [Test]
        public static void VerifyProblemsAfterSavingAreReportedAsNotVerified()
        {
            Assert.Equal(FlowProblem.StillConnected, SettingsFlow.ProblemForVerify(FlowProblem.StillConnected), "still connected");
            foreach (FlowProblem problem in new[] { FlowProblem.InvalidJson, FlowProblem.Unreadable, FlowProblem.BadConfigDir })
                Assert.Equal(FlowProblem.NotVerified, SettingsFlow.ProblemForVerify(problem), problem.ToString());
            Assert.Equal(FlowProblem.None, SettingsFlow.ProblemForVerify(FlowProblem.None), "verified");
        }

        // 안내 문구를 빠뜨려 다른 문제의 문구가 나오지 않게 한다: 문제마다 문구가 다르다.
        [Test]
        public static void EveryProblemHasItsOwnMessage()
        {
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                var seen = new HashSet<string>();
                foreach (FlowProblem problem in Enum.GetValues(typeof(FlowProblem)))
                {
                    if (problem == FlowProblem.None) continue;
                    string instruction, content;
                    t.Problem(problem, out instruction, out content);
                    Assert.False(string.IsNullOrEmpty(instruction) || string.IsNullOrEmpty(content), problem + " has a message");
                    Assert.True(seen.Add(instruction), problem + " has its own message: " + instruction);
                }
            }
        }

        [Test]
        public static void ApplyErrorsBecomeMessages()   // 5.1 4, C2 검토
        {
            Assert.Equal(FlowProblem.Changed, SettingsFlow.ProblemForApply(new SettingsChangedException()), "changed meanwhile");
            Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.ProblemForApply(new InvalidDataException()), "not UTF-8");
            Assert.Equal(FlowProblem.SaveFailed, SettingsFlow.ProblemForApply(new IOException()), "io error (symbolic link etc.)");
            Assert.Equal(FlowProblem.SaveFailed, SettingsFlow.ProblemForApply(new UnauthorizedAccessException()), "access denied");
            Assert.False(SettingsFlow.IsWarning(FlowProblem.AlreadyConnected), "information");
            Assert.True(SettingsFlow.IsWarning(FlowProblem.SaveFailed), "warning");
        }

        // 전체 검토 E1: 시작 도중 두 번째 실행(메뉴 요청)이 먼저 와도 첫 실행 안내를 버리지 않는다. 먼저 띄우는 쪽이 가져가고 한 번만 뜬다.
        [Test]
        public static void FirstRunIsShownOnceByWhicheverComesFirst()
        {
            var idle = new FirstRunGate();
            Assert.Equal(MenuRequestAction.Menu, idle.MenuRequest(false), "not first run: a menu request opens the menu");
            Assert.Equal(MenuRequestAction.BringToFront, idle.MenuRequest(true), "not first run: a dialog is brought to front");
            Assert.False(idle.Scheduled(false), "not first run: nothing scheduled");

            // 시작 도중 두 번째 실행 알림이 예약보다 먼저 처리됨(E1)
            var second = new FirstRunGate();
            second.Arm();
            Assert.Equal(MenuRequestAction.FirstRun, second.MenuRequest(false), "second launch first: first-run prompt instead of the menu");
            Assert.False(second.Scheduled(true), "the scheduled prompt then does nothing (prompt is open)");
            Assert.False(second.Scheduled(false), "nor after it closes");
            Assert.Equal(MenuRequestAction.Menu, second.MenuRequest(false), "later requests open the menu");

            // 예약이 먼저: 안내가 떠 있는 동안 온 요청은 앞으로 가져오기만
            var scheduled = new FirstRunGate();
            scheduled.Arm();
            Assert.True(scheduled.Scheduled(false), "scheduled prompt shows");
            Assert.Equal(MenuRequestAction.BringToFront, scheduled.MenuRequest(true), "request while the prompt is open");
            Assert.Equal(MenuRequestAction.Menu, scheduled.MenuRequest(false), "after it closes: the menu");

            // 대화상자가 떠 있는 동안에는 안내를 가져가지 않는다(가져가면 FirstRunAsync가 busy로 끝나 안내가 사라진다)
            var blocked = new FirstRunGate();
            blocked.Arm();
            Assert.Equal(MenuRequestAction.BringToFront, blocked.MenuRequest(true), "busy: not taken by a menu request");
            Assert.False(blocked.Scheduled(true), "busy: not taken by the scheduled prompt");
            Assert.Equal(MenuRequestAction.FirstRun, blocked.MenuRequest(false), "the next request after the dialog closes shows it");
        }

        [Test]
        public static void FirstRunAsksOnlyForANewConfigWithoutConnection()   // 6.6
        {
            Assert.True(FirstRun.ShouldAsk(true, ConnectionState.NotConnected), "first run");
            Assert.False(FirstRun.ShouldAsk(false, ConnectionState.NotConnected), "config already existed");
            Assert.False(FirstRun.ShouldAsk(true, ConnectionState.Connected), "already connected");
            Assert.False(FirstRun.ShouldAsk(true, ConnectionState.PathMismatch), "connected from another path");
        }

        [Test]
        public static void EveryStringIsFilledInBothLanguages()
        {
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                foreach (FieldInfo field in typeof(Strings).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (field.FieldType != typeof(string)) continue;
                    Assert.False(string.IsNullOrEmpty((string)field.GetValue(t)), field.Name + " is empty");
                }
                foreach (FlowProblem problem in Enum.GetValues(typeof(FlowProblem)))
                {
                    if (problem == FlowProblem.None) continue;
                    string instruction;
                    string content;
                    t.Problem(problem, out instruction, out content);
                    Assert.False(string.IsNullOrEmpty(instruction) || string.IsNullOrEmpty(content), problem + " message");
                }
            }
        }
    }
}
