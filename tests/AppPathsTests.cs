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

        // 9단계(3장 파일 위치, A4): 로컬 앱 데이터 폴더를 모르거나 완전한 경로가 아니면 데이터 폴더를 쓰지 않는다(null).
        [Test]
        public static void DataDirNeedsAFullLocalAppDataPath()
        {
            Assert.Equal(@"C:\Users\nas\AppData\Local\UsageBar", AppPaths.DataDirFrom(@"C:\Users\nas\AppData\Local"), "normal");
            foreach (string bad in new[] { null, "", "   ", "Local", @"\Local", "C:" })
                Assert.Null(AppPaths.DataDirFrom(bad), "unknown: " + (bad ?? "null"));
        }

        // 9단계 검토 1·5: .NET 4.8의 GetFolderPath는 이상한 값(상대 경로·금지 문자)을 예외로 던진다.
        // 폴더를 구하는 쪽에서 예외를 잡아 "모름"(null)으로 본다. 그래야 브리지가 출력 전에 죽지 않는다(4.3).
        [Test]
        public static void DataDirIsUnknownWhenTheFolderLookupFails()
        {
            Assert.Null(AppPaths.DataDirFromLookup(() => { throw new ArgumentException("Absolute path information is required."); }), "lookup throws");
            Assert.Null(AppPaths.DataDirFromLookup(() => @"C:\a|b"), "invalid character");
            Assert.Null(AppPaths.DataDirFromLookup(() => ""), "empty");
            Assert.Equal(@"\\server\share\UsageBar", AppPaths.DataDirFromLookup(() => @"\\server\share"), "UNC path");
            Assert.NotNull(AppPaths.DataDirFromLookup(() => "C:/Users/nas/AppData/Local"), "forward slashes");
        }

        [Test]
        public static void ClaudeConfigDirUsesEnvironmentVariable()
        {
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env(@"D:\cfg\claude")), "env var");
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env("D:/cfg/claude")), "forward slashes normalized");
        }

        // 전체 검토 B6(3장): CLAUDE_CONFIG_DIR가 완전한 경로가 아니면 현재 폴더 기준으로 엉뚱한 곳을 가리키므로 예외(→ 연결·해제 거부와 안내).
        // USERPROFILE이 없으면 Windows가 알려 주는 사용자 폴더를 쓴다.
        [Test]
        public static void ClaudeConfigDirNeedsAFullPath()
        {
            foreach (string bad in new[] { "cfg", @".\cfg", "~/.claude", @"C:cfg", @"\cfg", "C:", "\"C:\\x\"" })
                Assert.Throws<ArgumentException>(() => AppPaths.ClaudeConfigDir(Env(bad)), "not a full path: " + bad);
            Assert.Equal(@"\\server\share\claude", AppPaths.ClaudeConfigDir(Env(@"\\server\share\claude")), "UNC path");
            Assert.Equal(@"D:\cfg", AppPaths.ClaudeConfigDir(Env(@"  D:\cfg  ")), "trimmed");
            Assert.Equal(@"\\server\share\x", AppPaths.ClaudeConfigDir(Env("//server/share/x")), "slash UNC path");
            Func<string, string> noProfile = name => null;
            Assert.Equal(@"C:\Users\win\.claude", AppPaths.ClaudeConfigDir(noProfile, () => @"C:\Users\win"), "no USERPROFILE: Windows user folder");
            Assert.Throws<ArgumentException>(() => AppPaths.ClaudeConfigDir(noProfile, () => ""), "no user folder at all");
            Func<string, string> blankProfile = name => name == "USERPROFILE" ? "   " : null;
            Assert.Equal(@"C:\Users\win\.claude", AppPaths.ClaudeConfigDir(blankProfile, () => @"C:\Users\win"), "blank USERPROFILE: Windows user folder");
            Func<string, string> profile = name => name == "USERPROFILE" ? @"C:\Users\env" : null;
            Assert.Equal(@"C:\Users\env\.claude", AppPaths.ClaudeConfigDir(profile, () => { throw new InvalidOperationException("must not ask Windows"); }), "USERPROFILE comes first");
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
                SharedFile.WriteAtomic(path, "{\"새\": 1}\n", path + ".tmp", true);
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "no BOM");
                Assert.Equal("{\"새\": 1}\n", SharedFile.ReadAllText(path), "content");
                Assert.False(File.Exists(path + ".tmp"), "no temp left");
                SharedFile.WriteAtomic(dir.PathOf("new.json"), "{}", dir.PathOf("new.json.tmp"), false);
                Assert.Equal("{}", File.ReadAllText(dir.PathOf("new.json")), "first write moves into place");
            }
        }

        // 전체 검토 A1: 쓰는 방식은 읽을 때의 상태로 고른다. 읽은 뒤 다른 프로세스가 파일을 만들거나 지웠으면 덮거나 되살리지 않고
        // IOException을 낸다(부르는 쪽이 다시 읽는다). 예: usage.json이 없다고 읽은 뒤 다른 세션이 값을 쓰면 available:false로 덮었다.
        [Test]
        public static void WriteAtomicUsesTheStateAtReadTime()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                File.WriteAllText(path, "other session");   // 없다고 읽은 뒤 다른 세션이 만듦
                Assert.Throws<IOException>(() => SharedFile.WriteAtomic(path, "stale", path + ".tmp", false), "appeared after read");
                Assert.Equal("other session", File.ReadAllText(path), "not overwritten");
                Assert.False(File.Exists(path + ".tmp"), "no temp left (appeared)");

                File.Delete(path);   // 있다고 읽은 뒤 다른 쪽이 지움(표시 초기화 등)
                Assert.Throws<IOException>(() => SharedFile.WriteAtomic(path, "stale", path + ".tmp", true), "deleted after read");
                Assert.False(File.Exists(path), "not brought back");
                Assert.False(File.Exists(path + ".tmp"), "no temp left (deleted)");
            }
        }

        // 전체 검토 B2: File.Replace가 1176(대상은 지웠는데 새 파일을 옮기지 못함)으로 실패하면 새 내용이 임시 파일에만 남는다.
        // 임시 파일을 대상 이름으로 되살리고, 되살리지 못하면 임시 파일을 남긴다(지우면 settings.json이 사라진다).
        [Test]
        public static void WriteAtomicRecoversFromUnableToMoveReplacement()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string tmp = path + ".usagebar.tmp";
                Action<string, string> lostTarget = (source, target) =>
                {
                    File.Delete(target);
                    throw new IOException("Unable to move the replacement file", SharedFile.UnableToMoveReplacement);
                };

                File.WriteAllText(path, "old");
                SharedFile.WriteAtomic(path, "new", tmp, true, lostTarget);
                Assert.Equal("new", File.ReadAllText(path), "recovered from the temp file");
                Assert.False(File.Exists(tmp), "temp moved into place");

                // 1177: 대상은 다른 이름으로 남고 대상 이름은 빔 → 같은 방법으로 되살린다
                Action<string, string> renamedTarget = (source, target) =>
                {
                    File.Move(target, target + ".renamed");
                    throw new IOException("Unable to move the replacement file", SharedFile.UnableToMoveReplacement2);
                };
                SharedFile.WriteAtomic(path, "new2", tmp, true, renamedTarget);
                Assert.Equal("new2", File.ReadAllText(path), "1177 recovered from the temp file");
                Assert.False(File.Exists(tmp), "1177 temp moved into place");

                // 되살리기도 실패하면(대상 이름을 막음) 새 내용을 담은 임시 파일을 남기고 예외를 넘긴다
                Action<string, string> blocked = (source, target) =>
                {
                    File.Delete(target);
                    Directory.CreateDirectory(target);
                    throw new IOException("Unable to move the replacement file", SharedFile.UnableToMoveReplacement);
                };
                ReplacementLostException lostError = Assert.Throws<ReplacementLostException>(() => SharedFile.WriteAtomic(path, "newer", tmp, true, blocked), "recovery failed");
                Assert.Equal(tmp, lostError.TempPath, "names the temp file");
                Assert.Equal(SharedFile.UnableToMoveReplacement, lostError.HResult, "keeps the 1176 code");
                Assert.Equal("newer", File.ReadAllText(tmp), "temp kept with the new content");
                Directory.Delete(path);
                File.Delete(tmp);

                // 다른 실패는 대상이 그대로이므로 임시 파일을 지우고 넘긴다
                File.WriteAllText(path, "old");
                Action<string, string> busy = (source, target) => { throw new IOException("sharing violation", unchecked((int)0x80070020)); };
                Assert.Throws<IOException>(() => SharedFile.WriteAtomic(path, "new", tmp, true, busy), "other failure");
                Assert.Equal("old", File.ReadAllText(path), "target untouched");
                Assert.False(File.Exists(tmp), "temp removed on other failures");
            }
        }
    }
}
