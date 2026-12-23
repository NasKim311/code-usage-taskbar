using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class ErrorLogTests
    {
        // 9단계: 데이터 폴더를 모르면 경로가 null이고, 기록은 조용히 건너뛴다(현재 폴더에 만들지 않음).
        [Test]
        public static void AppendWithoutPathDoesNothing()
        {
            ErrorLog.Append(null, "Test", "note", 100, DateTime.Now);
        }

        [Test]
        public static void WritesTypeAndWhereButNeverMessage()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    ErrorLog.Write("Bridge.Parse", new ArgumentException("SECRET {\"cwd\":\"C:/작업\"}"));
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[Bridge.Parse] System.ArgumentException (0x80070057)"), "type, where, HResult: " + log);
                    Assert.False(log.Contains("SECRET"), "no message");
                    Assert.False(log.Contains("작업"), "no input text");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void RenamesToDotOneWhenOverLimit()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("error.log");
                File.WriteAllText(dir.PathOf("error.log.1"), "older");
                File.WriteAllText(path, new string('x', 300));
                ErrorLog.Append(path, "Test", "note", 100, new DateTime(2026, 12, 14, 9, 0, 0));
                Assert.Equal(300L, new FileInfo(dir.PathOf("error.log.1")).Length, "old log kept as .1, older .1 replaced");
                Assert.Equal("2026-12-14 09:00:00 [Test] note\r\n", File.ReadAllText(path), "new log starts fresh");
            }
        }

        [Test]
        public static void NeverThrowsWhenItCannotWrite()
        {
            using (var dir = new TestDir())
            {
                File.WriteAllText(dir.PathOf("blocker"), "a file, not a folder");
                ErrorLog.Append(Path.Combine(dir.PathOf("blocker"), "error.log"), "Test", "note", 100, DateTime.Now);
            }
        }
    }
}
