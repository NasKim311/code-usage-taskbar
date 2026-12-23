using System;
using System.IO;
using System.Text;

namespace UsageBar.Tests
{
    public static class StatusLineBridgeTests
    {
        private const long Now = 1796955210;
        private const string Sample =
            "{\"cwd\":\"C:/작업/프로젝트 😀\",\"rate_limits\":{\"five_hour\":{\"used_percentage\":81.4,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":59,\"resets_at\":1797332400}}}";

        private const string Earlier =
            "{\"rate_limits\":{\"five_hour\":{\"used_percentage\":40,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":20,\"resets_at\":1797332400}}}";

        // 4.3 순서 확인용: 닫히는 순간 usage.json이 이미 있었는지 기록한다.
        private sealed class CloseProbeStream : MemoryStream
        {
            private readonly string path;
            public bool Closed;
            public bool FileExistedAtClose;
            public CloseProbeStream(string path) { this.path = path; }
            public override void Close()
            {
                if (!Closed) { Closed = true; FileExistedAtClose = File.Exists(path); }
                base.Close();
            }
        }

        private static string RunStatusLineText(string input, string usagePath)
        {
            var output = new MemoryStream();
            StatusLineBridge.RunStatusLine(new MemoryStream(new UTF8Encoding(false).GetBytes(input)), output, usagePath, Now);
            return new UTF8Encoding(false).GetString(output.ToArray());
        }

        private sealed class ThrowingStream : MemoryStream
        {
            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new IOException("pipe closed");
            }
        }

        [Test]
        public static void TeeCopiesKoreanAndEmojiBytesAndSaves()
        {
            using (var dir = new TestDir())
            {
                byte[] input = new UTF8Encoding(false).GetBytes(Sample + "\n");
                var output = new MemoryStream();
                Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now), "exit code");
                Assert.BytesEqual(input, output.ToArray(), "bytes unchanged");
                LoadResult saved = UsageStore.Load(dir.PathOf("usage.json"));
                Assert.Equal(LoadStatus.Ok, saved.Status, "saved");
                Assert.Equal(81.4, saved.Snapshot.FiveHour.UsedPercentage, "5h saved");
            }
        }

        [Test]
        public static void TeePassesInvalidBytesAndCorruptInputThrough()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    byte[] input = { (byte)'{', (byte)'"', (byte)'S', (byte)'E', (byte)'C', (byte)'R', (byte)'E', (byte)'T', 0xFF, 0xFE };
                    var output = new MemoryStream();
                    Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now), "exit code");
                    Assert.BytesEqual(input, output.ToArray(), "bytes unchanged");
                    Assert.False(File.Exists(dir.PathOf("usage.json")), "nothing saved from corrupt input");
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[Bridge.Parse]"), "parse error logged");
                    Assert.False(log.Contains("SECRET"), "no input text in the log");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void StatusLinePrintsUsageWithoutBom()
        {
            using (var dir = new TestDir())
            {
                var output = new MemoryStream();
                StatusLineBridge.RunStatusLine(new MemoryStream(new UTF8Encoding(false).GetBytes(Sample)), output, dir.PathOf("usage.json"), Now);
                Assert.Equal("5h 81% · 7d 59%", new UTF8Encoding(false).GetString(output.ToArray()), "text");
                Assert.Equal((byte)'5', output.ToArray()[0], "no BOM");
            }
        }

        [Test]
        public static void StatusLineWithoutRateLimitsAndNoFileShowsNA()
        {
            using (var dir = new TestDir())
            {
                var output = new MemoryStream();
                StatusLineBridge.RunStatusLine(new MemoryStream(Encoding.UTF8.GetBytes("{\"cwd\":\"x\"}")), output, dir.PathOf("usage.json"), Now);
                Assert.Equal("5h N/A · 7d N/A", new UTF8Encoding(false).GetString(output.ToArray()), "N/A");
            }
        }

        [Test]
        public static void TeeClosesStdoutBeforeSaving()
        {
            using (var dir = new TestDir())
            {
                byte[] input = new UTF8Encoding(false).GetBytes(Sample);
                var output = new CloseProbeStream(dir.PathOf("usage.json"));
                StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now);
                Assert.True(output.Closed, "stdout closed");
                Assert.False(output.FileExistedAtClose, "stdout closed before usage.json was written");
                Assert.True(File.Exists(dir.PathOf("usage.json")), "saved after closing");
            }
        }

        [Test]
        public static void StatusLineShowsStoredValueWhenInputIsCorrupt()
        {
            using (var dir = new TestDir())
            {
                Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Earlier, dir.PathOf("usage.json")), "stored first");
                Assert.Equal("5h 40% · 7d 20%", RunStatusLineText("{\"rate_limits\":", dir.PathOf("usage.json")), "corrupt input shows stored value");
            }
        }

        [Test]
        public static void StatusLineShowsStoredValueWhenSaveFails()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Earlier, dir.PathOf("usage.json")), "stored first");
                    // 읽기는 허용하고 교체는 막아 저장만 실패하게 한다(다른 세션·백신이 파일을 잡은 경우).
                    using (new FileStream(dir.PathOf("usage.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Sample, dir.PathOf("usage.json")), "save failure shows stored value");
                    }
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[UsageStore.Save]"), "save failure logged");
                    Assert.False(log.Contains("프로젝트"), "no input text in the log");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        // 전체 검토 A3(c): 입력 앞에 UTF-8 BOM이 있어도 해석해 저장하고, --tee는 BOM까지 그대로 넘긴다.
        [Test]
        public static void InputWithBomIsParsedAndPassedThrough()
        {
            using (var dir = new TestDir())
            {
                byte[] input = new UTF8Encoding(true).GetPreamble();
                byte[] body = new UTF8Encoding(false).GetBytes(Sample);
                byte[] withBom = new byte[input.Length + body.Length];
                Buffer.BlockCopy(input, 0, withBom, 0, input.Length);
                Buffer.BlockCopy(body, 0, withBom, input.Length, body.Length);
                var output = new MemoryStream();
                StatusLineBridge.RunTee(new MemoryStream(withBom), output, dir.PathOf("usage.json"), Now);
                Assert.BytesEqual(withBom, output.ToArray(), "tee passes the BOM through");
                Assert.Equal(LoadStatus.Ok, UsageStore.Load(dir.PathOf("usage.json")).Status, "saved despite the BOM");
            }
            using (var dir = new TestDir())   // 빈 폴더: 해석에 실패하면 파일 값이 아니라 --가 나온다
            {
                byte[] withBom = new UTF8Encoding(true).GetPreamble();
                byte[] body = new UTF8Encoding(false).GetBytes(Sample);
                byte[] input = new byte[withBom.Length + body.Length];
                Buffer.BlockCopy(withBom, 0, input, 0, withBom.Length);
                Buffer.BlockCopy(body, 0, input, withBom.Length, body.Length);
                var shown = new MemoryStream();
                StatusLineBridge.RunStatusLine(new MemoryStream(input), shown, dir.PathOf("usage.json"), Now);
                Assert.Equal("5h 81% · 7d 59%", new UTF8Encoding(false).GetString(shown.ToArray()), "statusline reads past the BOM");
            }
        }

        // 전체 검토 A3(d), 8장: usage.json이 손상되고 입력에 rate_limits가 없으면 값 없음(--)을 보이고 파일은 그대로 둔다.
        [Test]
        public static void StatusLineWithCorruptFileAndNoRateLimitsShowsDashes()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    File.WriteAllText(dir.PathOf("usage.json"), "{broken");
                    Assert.Equal("5h -- · 7d --", RunStatusLineText("{\"cwd\":\"x\"}", dir.PathOf("usage.json")), "no value");
                    Assert.Equal("{broken", File.ReadAllText(dir.PathOf("usage.json")), "corrupt file left as is");
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[UsageStore.Parse]"), "corruption logged (8장)");
                    Assert.False(log.Contains("broken"), "no file content in the log");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        // 9단계(3장 파일 위치, A4): 데이터 폴더를 모르면(usagePath null) --tee는 입력을 그대로 넘기고
        // --statusline은 값 없음(--)을 보인다. 저장·다시 읽기는 하지 않는다.
        [Test]
        public static void WithoutDataFolderTheBridgeOnlyOutputs()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    byte[] input = new UTF8Encoding(false).GetBytes(Sample);
                    var teeOut = new MemoryStream();
                    Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), teeOut, null, Now), "tee exit code");
                    Assert.BytesEqual(input, teeOut.ToArray(), "tee passes the input through");
                    var shown = new MemoryStream();
                    Assert.Equal(0, StatusLineBridge.RunStatusLine(new MemoryStream(input), shown, null, Now), "statusline exit code");
                    Assert.Equal("5h -- · 7d --", new UTF8Encoding(false).GetString(shown.ToArray()), "no stored value to show");
                    Assert.False(File.Exists(dir.PathOf("error.log")), "skipping the save is not an error");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void ExitCodeIsZeroEvenIfStdoutFails()
        {
            using (var dir = new TestDir())
            {
                byte[] input = Encoding.UTF8.GetBytes(Sample);
                Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), new ThrowingStream(), dir.PathOf("usage.json"), Now), "tee");
                Assert.Equal(0, StatusLineBridge.RunStatusLine(new MemoryStream(input), new ThrowingStream(), dir.PathOf("usage.json"), Now), "statusline");
            }
        }
    }
}
