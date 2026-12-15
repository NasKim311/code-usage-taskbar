using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class AppPathsTests
    {
        private static Func<string, string> Env(string configDir)
        {
            return name => name == "CLAUDE_CONFIG_DIR" ? configDir : name == "USERPROFILE" ? @"C:\Users\nas" : null;
        }

        [Test]
        public static void ClaudeConfigDirUsesEnvironmentVariable()
        {
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env(@"D:\cfg\claude")), "env var");
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env("D:/cfg/claude")), "forward slashes normalized");
        }

        [Test]
        public static void ClaudeConfigDirFallsBackToUserProfile()
        {
            Assert.Equal(@"C:\Users\nas\.claude", AppPaths.ClaudeConfigDir(Env(null)), "unset");
            Assert.Equal(@"C:\Users\nas\.claude", AppPaths.ClaudeConfigDir(Env("  ")), "blank");
        }

        [Test]
        public static void SharedFileStripsBomAndReturnsNullWhenMissing()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("bom.json");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                Assert.Equal("{}", SharedFile.ReadAllText(path), "BOM removed");
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    Assert.Equal("{}", SharedFile.ReadAllText(path), "readable while another process holds it open for writing");
                }
                Assert.Null(SharedFile.ReadAllTextOrNull(dir.PathOf("none.json")), "missing file");
            }
        }

        [Test]
        public static void WriteAtomicReplacesWithoutBomAndLeavesNoTemp()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("a.json");
                File.WriteAllText(path, "old");
                SharedFile.WriteAtomic(path, "{\"새\": 1}\n", path + ".tmp");
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "no BOM");
                Assert.Equal("{\"새\": 1}\n", SharedFile.ReadAllText(path), "content");
                Assert.False(File.Exists(path + ".tmp"), "no temp left");
                SharedFile.WriteAtomic(dir.PathOf("new.json"), "{}", dir.PathOf("new.json.tmp"));
                Assert.Equal("{}", File.ReadAllText(dir.PathOf("new.json")), "first write moves into place");
            }
        }
    }
}
