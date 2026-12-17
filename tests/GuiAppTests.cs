using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class GuiAppTests
    {
        private const string ValidUsage = "{\"schema\":1,\"updated_at\":1796955210,\"available\":true,\"five_hour\":{\"used_percentage\":81,\"resets_at\":1796968800},\"seven_day\":null}";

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
