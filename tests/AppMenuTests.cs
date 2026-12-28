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
            Assert.Equal("Connect,-,AutoStart,OpenConfig,ResetDisplay,OpenDataFolder,OpenProgramFolder,-,About,Exit", Commands(menu), "items in 6.5 order");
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
