using System.IO;

namespace UsageBar.Tests
{
    public static class SmokeTests
    {
        [Test]
        public static void RunnerWorks()
        {
            Assert.Equal(2, 1 + 1, "runner sanity");
        }

        [Test]
        public static void KoreanAndSpacePathWorks()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("설정 파일.json");
                File.WriteAllText(path, "{}");
                Assert.True(File.Exists(path), "file in a Korean/space path");
            }
        }
    }
}
