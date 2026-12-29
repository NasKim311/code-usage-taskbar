using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace UsageBar.Tests
{
    // 설계서 11.3 4: 브리지 기다리기와 데이터 폴더 지우기. 실제 %LOCALAPPDATA%\UsageBar는 건드리지 않는다.
    public static class UninstallerTests
    {
        private static readonly Action<int> NoSleep = ms => { };

        [Test]
        public static void WaitsOnlyWhileBridgesAreRunning()
        {
            int slept = 0;
            Assert.True(Uninstaller.WaitForBridges(() => 0, 1000, ms => slept += ms), "nothing running");
            Assert.Equal(0, slept, "no wait when nothing is running");

            var counts = new Queue<int>(new[] { 3, 1, 0 });
            Assert.True(Uninstaller.WaitForBridges(() => counts.Dequeue(), 1000, ms => slept += ms), "they end while waiting");
            Assert.Equal(2 * Uninstaller.PollMs, slept, "stops waiting when they end");
        }

        [Test]
        public static void GivesUpWaitingAfterTheLimit()
        {
            int slept = 0;
            Assert.False(Uninstaller.WaitForBridges(() => 1, Uninstaller.BridgeWaitMs, ms => slept += ms), "still running");
            Assert.Equal(10000, slept, "11.3 4: at most 10 seconds");

            int waited = 0;
            Assert.True(Uninstaller.WaitForBridges(() => waited >= 1000 ? 0 : 1, 1000, ms => waited += ms), "checks once more at the limit");
        }

        [Test]
        public static void CountsOtherProcessesOfThisSession()
        {
            int id, session;
            using (Process me = Process.GetCurrentProcess())
            {
                id = me.Id;
                session = me.SessionId;
            }
            Func<Process[]> self = () => new[] { Process.GetCurrentProcess() };
            Assert.Equal(1, Uninstaller.CountOthers(self(), id + 1, session), "another process of this session");
            Assert.Equal(0, Uninstaller.CountOthers(self(), id, session), "does not count itself");
            Assert.Equal(0, Uninstaller.CountOthers(self(), id + 1, session + 1000), "ignores other sign-in sessions");

            string asked = null;
            Assert.Equal(0, Uninstaller.OtherInstances(name =>
            {
                asked = name;
                return self();
            }), "only this process");
            Assert.Equal("UsageBar", asked, "process name without .exe");
            Assert.Equal(1, Uninstaller.OtherInstances(name => { throw new InvalidOperationException(); }), "unknown counts as still running");
        }

        [Test]
        public static void DeletesTheWholeFolder()
        {
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                Assert.True(Uninstaller.DeleteFolder(data, NoSleep), "already gone");
                Directory.CreateDirectory(Path.Combine(data, @"backups\old"));
                File.WriteAllText(Path.Combine(data, "usage.json"), "{}");
                string original = Path.Combine(data, @"backups\settings.json.original");
                File.WriteAllText(original, "{}");
                File.SetAttributes(original, FileAttributes.ReadOnly | FileAttributes.Hidden);   // 예전 버전이 남긴 백업(전체 검토 B1)
                File.SetAttributes(Path.Combine(data, "backups"), FileAttributes.Directory | FileAttributes.ReadOnly);
                File.SetAttributes(data, FileAttributes.Directory | FileAttributes.ReadOnly);
                File.WriteAllText(dir.PathOf("next to it.txt"), "keep");
                Assert.True(Uninstaller.DeleteFolder(data, NoSleep), "deleted");
                Assert.False(Directory.Exists(data), "folder is gone");
                Assert.True(File.Exists(dir.PathOf("next to it.txt")), "files outside stay");
            }
        }

        [Test]
        public static void ALockedFileDoesNotStopTheRest()
        {
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                Directory.CreateDirectory(Path.Combine(data, "backups"));
                foreach (string name in new[] { "a.json", "locked.json", "z.json", @"backups\b.json" }) File.WriteAllText(Path.Combine(data, name), "{}");
                string locked = Path.Combine(data, "locked.json");
                int sleeps = 0;
                using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.False(Uninstaller.DeleteFolder(data, ms => sleeps++), "something is left");
                    Assert.Equal(1, Directory.GetFileSystemEntries(data, "*", SearchOption.AllDirectories).Length, "only the locked file is left");
                    Assert.True(File.Exists(locked), "the locked file");
                    Assert.Equal(Uninstaller.DeleteTries - 1, sleeps, "tried again before giving up");
                }
                // 백신이 잠깐 잡고 있던 파일: 다시 시도할 때 풀려 있으면 지운다
                FileStream hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);
                Assert.True(Uninstaller.DeleteFolder(data, ms => hold.Dispose()), "released while retrying");
                Assert.False(Directory.Exists(data), "folder is gone");
            }
        }

        // 폴더 연결(정션)은 연결만 지우고 따라가지 않는다: 밖에 있는 사용자 파일을 지우지 않게.
        [Test]
        public static void LinksAreRemovedButNotFollowed()
        {
            using (var dir = new TestDir())
            {
                string outside = dir.PathOf("outside");
                Directory.CreateDirectory(outside);
                string precious = Path.Combine(outside, "precious.txt");
                File.WriteAllText(precious, "keep");
                File.SetAttributes(precious, FileAttributes.ReadOnly);
                string data = dir.PathOf("UsageBar");
                Directory.CreateDirectory(Path.Combine(data, "backups"));
                TestLinks.Junction(Path.Combine(data, "link"), outside);
                TestLinks.Junction(Path.Combine(data, @"backups\link"), outside);
                Assert.True(File.Exists(Path.Combine(data, @"link\precious.txt")), "the link works");
                Assert.True(Uninstaller.DeleteFolder(data, NoSleep), "deleted");
                Assert.False(Directory.Exists(data), "folder is gone");
                Assert.Equal("keep", File.ReadAllText(precious), "the file outside stays");
                Assert.True((File.GetAttributes(precious) & FileAttributes.ReadOnly) != 0, "and is not changed");
                File.SetAttributes(precious, FileAttributes.Normal);
            }
        }

        // 11.3 4: 데이터 폴더 자체가 연결이면 아무것도 지우지 않고 남은 것으로 알린다(대상이 끊겼어도).
        [Test]
        public static void ALinkedDataFolderIsLeftAlone()
        {
            using (var dir = new TestDir())
            {
                string moved = dir.PathOf("moved");
                Directory.CreateDirectory(moved);
                File.WriteAllText(Path.Combine(moved, "usage.json"), "{}");
                string data = dir.PathOf("UsageBar");
                TestLinks.Junction(data, moved);
                int sleeps = 0;
                Assert.False(Uninstaller.DeleteFolder(data, ms => sleeps++), "reported as left");
                Assert.True(File.Exists(Path.Combine(moved, "usage.json")), "files behind the link stay");
                Assert.True(Directory.Exists(data), "the link stays");
                Assert.Equal(0, sleeps, "no point in trying again");

                Directory.Move(moved, dir.PathOf("unplugged"));
                Assert.False(Uninstaller.DeleteFolder(data, NoSleep), "broken link: reported as left");
                Assert.True((File.GetAttributes(data) & FileAttributes.ReparsePoint) != 0, "the broken link stays");
                Directory.Delete(data);
            }
        }

        // 이름이 점·공백으로 끝나는 폴더는 .NET이 경로를 바꿔 읽어 위 폴더를 가리킨다. 들어가면 데이터 폴더 밖을 지운다.
        // TestDir의 정리(재귀 삭제)도 같은 문제가 있으므로, 이 폴더들을 Windows API로 먼저 지운 뒤에만 정리한다.
        [Test]
        public static void NamesThatPointElsewhereAreSkipped()
        {
            var dir = new TestDir();
            string data = dir.PathOf("UsageBar");
            string outside = dir.PathOf("aaa.txt");
            Directory.CreateDirectory(data);
            File.WriteAllText(outside, "keep");
            File.WriteAllText(Path.Combine(data, "usage.json"), "{}");
            string[] odd = { "...", ".. ", "ab.", "ab " };
            bool cleaned = true;
            try
            {
                foreach (string name in odd) Assert.True(CreateDirectoryW(@"\\?\" + data + @"\" + name, IntPtr.Zero), "made: '" + name + "'");
                Assert.False(Uninstaller.DeleteFolder(data, NoSleep), "reported as left");
                Assert.True(File.Exists(outside), "the file outside stays");
                Assert.False(File.Exists(Path.Combine(data, "usage.json")), "normal files are deleted");
            }
            finally
            {
                foreach (string name in odd)
                {
                    RemoveDirectoryW(@"\\?\" + data + @"\" + name);
                    cleaned &= GetFileAttributesW(@"\\?\" + data + @"\" + name) == uint.MaxValue;
                }
                if (cleaned) dir.Dispose();
            }
            Assert.True(cleaned, "test folders removed");
        }

        // 읽기 전용을 풀다 거부되면 .NET은 ArgumentException을 던진다. 그 파일만 남기고 나머지는 지운다.
        [Test]
        public static void AFileThatCannotBeChangedDoesNotStopTheRest()
        {
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                Directory.CreateDirectory(data);
                string stuck = Path.Combine(data, "a.json");
                File.WriteAllText(stuck, "{}");
                File.WriteAllText(Path.Combine(data, "z.json"), "{}");
                const uint deleteAndAttributes = 0x00010000 | 0x0100 | 0x0080;   // DELETE, FILE_WRITE_ATTRIBUTES, FILE_READ_ATTRIBUTES
                using (SafeFileHandle handle = CreateFileW(stuck, deleteAndAttributes, 7, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    Assert.False(handle.IsInvalid, "opened");
                    // 읽기 전용이면서 삭제 대기 중: 핸들이 닫힐 때까지 경로로는 접근이 거부된다
                    byte pending = 1;
                    Assert.True(SetFileInformationByHandle(handle, 4, ref pending, 1), "delete pending");
                    var basic = new FILE_BASIC_INFO();
                    basic.FileAttributes = (uint)FileAttributes.ReadOnly;
                    Assert.True(SetFileInformationByHandle(handle, 0, ref basic, Marshal.SizeOf(typeof(FILE_BASIC_INFO))), "read-only");
                    Assert.Throws<ArgumentException>(() => new FileInfo(stuck).Attributes = FileAttributes.Normal, "the case this test is about");
                    Assert.False(Uninstaller.DeleteFolder(data, NoSleep), "reported as left, no exception");
                    Assert.False(File.Exists(Path.Combine(data, "z.json")), "the rest is deleted");
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FILE_BASIC_INFO
        {
            public long CreationTime;
            public long LastAccessTime;
            public long LastWriteTime;
            public long ChangeTime;
            public uint FileAttributes;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateDirectoryW(string path, IntPtr security);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool RemoveDirectoryW(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFileAttributesW(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetFileInformationByHandle(SafeFileHandle file, int infoClass, ref byte deleteFile, int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetFileInformationByHandle(SafeFileHandle file, int infoClass, ref FILE_BASIC_INFO info, int size);

        private static UninstallResult Clean(string data, Func<Exception> autoStart, Func<int> others, Action<int> sleep)
        {
            string previous = ErrorLog.PathOverride;
            ErrorLog.PathOverride = Path.Combine(data, "error.log");
            try
            {
                UninstallResult result = Uninstaller.Clean(data, autoStart, others, sleep);
                Assert.True(ErrorLog.Stopped, "11.3 4: logging stays off after the folder is deleted");
                return result;
            }
            finally
            {
                ErrorLog.Stopped = false;
                ErrorLog.PathOverride = previous;
            }
        }

        // 11.3 4 순서: 자동 실행 해제 → 브리지 기다리기 → 기록 멈추기 → 폴더 지우기.
        [Test]
        public static void CleansInOrder()
        {
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                Directory.CreateDirectory(data);
                var steps = new List<string>();
                int left = 2;
                UninstallResult result = Clean(data,
                    () =>
                    {
                        steps.Add("autostart" + (Directory.Exists(data) ? "" : " after delete") + (ErrorLog.Stopped ? " stopped" : ""));
                        return null;
                    },
                    () =>
                    {
                        steps.Add("check" + (Directory.Exists(data) ? "" : " after delete") + (ErrorLog.Stopped ? " stopped" : ""));
                        return --left;
                    }, NoSleep);
                Assert.Equal("autostart,check,check", string.Join(",", steps), "before the folder is deleted, logging still on");
                Assert.False(result.AnyLeft, "nothing left");
                Assert.False(Directory.Exists(data), "folder is gone");
            }
        }

        // 하나가 실패하거나 예상 못 한 예외가 나도 나머지를 계속하고, 실패한 것만 남은 것으로 알린다.
        [Test]
        public static void CleaningGoesOnAfterAFailure()
        {
            Func<Exception> ok = () => null;
            Func<int> none = () => 0;
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                Action<string, UninstallResult, bool, bool> check = (name, result, autoStart, bridges) =>
                {
                    Assert.Equal(autoStart, result.AutoStartLeft, name + ": start with Windows");
                    Assert.Equal(bridges, result.BridgesLeft, name + ": bridges");
                    Assert.False(result.FolderLeft, name + ": folder");
                    Assert.False(Directory.Exists(data), name + ": folder is still deleted");
                };
                Directory.CreateDirectory(data);
                check("registry refused", Clean(data, () => new UnauthorizedAccessException(), none, NoSleep), true, false);
                Directory.CreateDirectory(data);
                check("registry step throws", Clean(data, () => { throw new InvalidOperationException(); }, none, NoSleep), true, false);
                Directory.CreateDirectory(data);
                check("bridges keep running", Clean(data, ok, () => 1, NoSleep), false, true);
                Directory.CreateDirectory(data);
                check("bridge check throws", Clean(data, ok, () => { throw new InvalidOperationException(); }, NoSleep), false, true);

                Directory.CreateDirectory(data);
                using (new FileStream(Path.Combine(data, "locked"), FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    bool stopped = false;
                    UninstallResult result = Clean(data, ok, none, ms => stopped = ErrorLog.Stopped);   // 지우기를 다시 시도하는 동안
                    Assert.True(stopped, "logging is off before deleting");
                    Assert.True(result.FolderLeft && result.AnyLeft, "locked file: folder is left");
                    Assert.False(result.AutoStartLeft || result.BridgesLeft, "only the folder");
                    Assert.True(Clean(data, ok, none, ms => { throw new InvalidOperationException(); }).FolderLeft, "delete step throws: folder is left");
                }
            }
        }

        // 11.3 4: 지운 뒤에는 오류를 기록하느라 폴더를 다시 만들지 않는다.
        [Test]
        public static void NothingIsLoggedAfterStopping()
        {
            using (var dir = new TestDir())
            {
                string data = dir.PathOf("UsageBar");
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = Path.Combine(data, "error.log");
                try
                {
                    ErrorLog.Note("Test", "before");
                    Assert.True(File.Exists(Path.Combine(data, "error.log")), "logs before stopping");
                    ErrorLog.Stopped = true;
                    Assert.True(Uninstaller.DeleteFolder(data, NoSleep), "deleted");
                    ErrorLog.Note("Test", "after");
                    ErrorLog.Write("Test", new IOException());
                    Assert.False(Directory.Exists(data), "the folder does not come back");
                }
                finally
                {
                    ErrorLog.Stopped = false;
                    ErrorLog.PathOverride = previous;
                }
            }
        }
    }
}
