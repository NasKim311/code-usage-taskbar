using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class GuiAppTests
    {
        private const string ValidUsage = "{\"schema\":1,\"updated_at\":1796955210,\"available\":true,\"five_hour\":{\"used_percentage\":81,\"resets_at\":1796968800},\"seven_day\":null}";

        // 12단계 Step 2(전체 검토 E2): 메뉴 뒤 강제 상태 읽기가 진행 중인 2초 점검과 겹치면 버리지 않고 끝난 뒤 한 번 더 읽는다.
        [Test]
        public static void ForcedRefreshDuringACheckRunsAgainAfterIt()
        {
            var gate = new RefreshGate();
            Assert.True(gate.TryStart(false), "2-second check starts");
            Assert.False(gate.TryStart(false), "another check while reading: dropped");
            Assert.False(gate.TryStart(true), "forced read while reading: waits");
            Assert.True(gate.Again(), "after the check: read again, forced");
            Assert.False(gate.Again(), "after the forced read: done");
            gate.Done();
            Assert.True(gate.TryStart(false), "next check starts again");
            Assert.False(gate.Again(), "nothing pending");
            gate.Done();

            Assert.True(gate.TryStart(true), "forced read starts");
            Assert.False(gate.TryStart(true), "second forced read while reading: waits");
            Assert.False(gate.TryStart(true), "third one folds into the same pending read");
            Assert.True(gate.Again(), "one more forced read");
            Assert.False(gate.Again(), "only one");
            gate.Done();

            Assert.True(gate.TryStart(false), "check starts");
            Assert.False(gate.TryStart(true), "forced read waits");
            gate.Done();   // 읽다가 끝남(예외·종료): 남은 강제 읽기는 버리고 다음 점검에 맡긴다
            Assert.True(gate.TryStart(false), "after Done a new read can start");
            Assert.False(gate.Again(), "the dropped forced read does not come back");
            gate.Done();
        }

        // 12단계 Step 2 검토: 반복(RunAsync) 자체. 가짜 읽기를 직접 끝내 순서를 본다(UI 문맥이 없어 await 뒤가 같은 스레드에서 바로 이어진다).
        [Test]
        public static void RefreshLoopReadsAgainForcedAndStopsWhenAsked()
        {
            var gate = new RefreshGate();
            var calls = new System.Collections.Generic.List<bool>();
            var reads = new System.Collections.Generic.List<System.Threading.Tasks.TaskCompletionSource<bool>>();
            Func<bool, System.Threading.Tasks.Task<bool>> read = force =>
            {
                calls.Add(force);
                var tcs = new System.Threading.Tasks.TaskCompletionSource<bool>();
                reads.Add(tcs);
                return tcs.Task;
            };

            System.Threading.Tasks.Task check = gate.RunAsync(false, read);
            Assert.Equal(1, calls.Count, "the check reads once");
            Assert.False(calls[0], "the check is not forced");
            Assert.True(gate.RunAsync(true, read).IsCompleted, "a forced read while reading returns at once");
            Assert.True(gate.RunAsync(false, read).IsCompleted, "another check while reading is dropped");
            Assert.Equal(1, calls.Count, "nothing read in parallel");
            reads[0].SetResult(true);
            Assert.Equal(2, calls.Count, "read again after the check");
            Assert.True(calls[1], "the second read is forced");
            Assert.False(check.IsCompleted, "still reading");
            reads[1].SetResult(true);
            Assert.True(check.IsCompleted && !check.IsFaulted, "done after the forced read");
            Assert.Equal(2, calls.Count, "only one more read");

            // 읽기가 false(앱 종료)를 돌려주면 남은 강제 읽기가 있어도 더 읽지 않는다.
            calls.Clear();
            reads.Clear();
            System.Threading.Tasks.Task closing = gate.RunAsync(false, read);
            Assert.True(gate.RunAsync(true, read).IsCompleted, "forced read waits");
            reads[0].SetResult(false);
            Assert.True(closing.IsCompleted, "stops");
            Assert.Equal(1, calls.Count, "no read after closing");

            // 읽다가 예외가 나도 문이 풀려 다음 읽기가 시작된다.
            calls.Clear();
            reads.Clear();
            System.Threading.Tasks.Task failing = gate.RunAsync(false, read);
            reads[0].SetException(new InvalidOperationException("read failed"));
            Assert.True(failing.IsFaulted, "the failure stays in the task");
            System.Threading.Tasks.Task next = gate.RunAsync(false, read);
            Assert.Equal(2, calls.Count, "the next check reads");
            reads[1].SetResult(true);
            Assert.True(next.IsCompleted, "the next check finishes");
        }

        [Test]
        public static void UsageReaderParsesOnlyChangedFiles()   // 8장, C3 검토
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                Assert.Equal(ReadStatus.Missing, UsageReader.Read(path, null).Status, "missing");
                File.WriteAllText(path, ValidUsage);
                UsageRead ok = UsageReader.Read(path, null);
                Assert.Equal(ReadStatus.Ok, ok.Status, "ok");
                Assert.Equal(81.0, ok.Snapshot.FiveHour.UsedPercentage, "value");
                Assert.Equal(ReadStatus.Unchanged, UsageReader.Read(path, ok.Signature).Status, "same file is not parsed again");
                File.WriteAllText(path, "{ broken");
                UsageRead corrupt = UsageReader.Read(path, ok.Signature);
                Assert.Equal(ReadStatus.Corrupt, corrupt.Status, "corrupt");
                Assert.Equal(ReadStatus.Unchanged, UsageReader.Read(path, corrupt.Signature).Status, "same broken file is reported once");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, UsageReader.Read(path, null).Status, "locked file");
                }
            }
        }

        [Test]
        public static void ConfigReaderNeverRecreatesTheFile()   // 9장, 확인 1
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("config.json");
                Assert.Equal(ReadStatus.Missing, ConfigReader.Read(path, null).Status, "missing");
                Assert.False(File.Exists(path), "the watcher does not create the file");
                File.WriteAllText(path, "{\"staleMinutes\":10,\"language\":\"fr\"}");
                ConfigRead ok = ConfigReader.Read(path, null);
                Assert.Equal(ReadStatus.Ok, ok.Status, "ok");
                Assert.Equal(10, ok.Config.StaleMinutes, "value");
                Assert.Equal("language", string.Join(",", ok.InvalidKeys), "invalid key reported");
                Assert.Equal(ReadStatus.Unchanged, ConfigReader.Read(path, ok.Signature).Status, "unchanged");
                File.WriteAllText(path, "");
                Assert.Equal(ReadStatus.Corrupt, ConfigReader.Read(path, ok.Signature).Status, "empty file while an editor saves");
                Assert.False(File.Exists(path + ".broken"), "no .broken from the watcher");
                Assert.Equal("", File.ReadAllText(path), "file left as is");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, ConfigReader.Read(path, null).Status, "locked file keeps the previous config");
                }
            }
        }

        [Test]
        public static void SettingsStateFollowsTheStatusLine()   // 5.3, 6.5, 확인 2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                const string exe = @"C:\Tools\UsageBar\UsageBar.exe";
                Func<string> at = () => path;
                SettingsRead missing = SettingsStateReader.Read(at, exe, null);
                Assert.Equal(ReadStatus.Missing, missing.Status, "missing file");
                Assert.Equal(ConnectionState.NotConnected, missing.Connection, "not connected");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, exe).NewText);
                SettingsRead connected = SettingsStateReader.Read(at, exe, missing.Signature);
                Assert.Equal(ConnectionState.Connected, connected.Connection, "connected");
                Assert.Equal(ReadStatus.Unchanged, SettingsStateReader.Read(at, exe, connected.Signature).Status, "unchanged");
                Assert.Equal(ConnectionState.PathMismatch, SettingsStateReader.Read(at, @"D:\Moved\UsageBar.exe", null).Connection, "exe moved and the old one is gone");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, SettingsStateReader.Read(at, exe, null).Status, "locked: keep the previous state");
                }
                File.WriteAllBytes(path, new byte[] { 0xFF, 0xFE, (byte)'{', 0, (byte)'}', 0 });
                Assert.Equal(ConnectionState.NotConnected, SettingsStateReader.Read(at, exe, null).Connection, "UTF-16 file reads as not connected");
                SettingsRead badPath = SettingsStateReader.Read(() => { throw new ArgumentException("bad CLAUDE_CONFIG_DIR"); }, exe, null);
                Assert.Equal(ConnectionState.NotConnected, badPath.Connection, "bad path reads as not connected");
                Assert.NotNull(badPath.Error, "error kept for the log");
                Assert.Equal(ReadStatus.Unchanged, SettingsStateReader.Read(() => { throw new ArgumentException("bad"); }, exe, badPath.Signature).Status, "logged once");
            }
        }

        [Test]
        public static void MinuteTimerFiresJustAfterTheMinute()
        {
            Assert.Equal(60250, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 0, 0)), "on the minute");
            Assert.Equal(30250, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 30, 0)), "half way");
            Assert.Equal(350, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 59, 900)), "just before the minute");
        }
    }
}
