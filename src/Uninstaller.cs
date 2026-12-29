using System;
using System.Diagnostics;
using System.IO;

namespace UsageBar
{
    // 11.3 4 메뉴로 제거: 브리지 기다리기와 데이터 폴더 지우기. 백그라운드에서 부른다(대화상자와 순서는 GuiApp).
    // 연결 해제를 확인한 뒤(SettingsFlow.VerifyRemoved)에만 쓴다.
    public static class Uninstaller
    {
        public const int BridgeWaitMs = 10000;   // 11.3 4
        public const int PollMs = 200;           // 기다리는 동안 확인하는 간격, 지우기를 다시 시도하는 간격
        public const int DeleteTries = 5;        // 백신 등이 파일을 잠깐 잡고 있으면 다시 시도한다

        // 다른 UsageBar.exe가 없어지면 true, 시간이 다 되면 false. sleep: 테스트가 실제로 기다리지 않게 바꾼다.
        public static bool WaitForBridges(Func<int> others, int timeoutMs, Action<int> sleep)
        {
            for (int waited = 0; ; waited += PollMs)
            {
                if (others() == 0) return true;
                if (waited >= timeoutMs) return false;
                sleep(PollMs);
            }
        }

        // 이 로그인 세션에서 실행 중인 다른 UsageBar.exe의 수. 연결 해제 전에 시작된 브리지다.
        // 확인하지 못하면 1로 본다: 남은 것으로 알리는 쪽으로 틀리게 한다.
        public static int OtherInstances()
        {
            return OtherInstances(Process.GetProcessesByName);
        }

        internal static int OtherInstances(Func<string, Process[]> processesByName)
        {
            try
            {
                using (Process me = Process.GetCurrentProcess())
                {
                    return CountOthers(processesByName(Path.GetFileNameWithoutExtension(StatusLineCommand.ExeFileName)), me.Id, me.SessionId);
                }
            }
            catch (Exception)
            {
                return 1;
            }
        }

        internal static int CountOthers(Process[] processes, int exceptId, int sessionId)
        {
            int count = 0;
            foreach (Process process in processes)
            {
                using (process)
                {
                    if (process.Id != exceptId && process.SessionId == sessionId) count++;
                }
            }
            return count;
        }

        // 폴더를 통째로 지운다. 하나가 실패해도 나머지를 계속 지우고, 끝까지 폴더가 남으면 false.
        // 폴더 자체가 연결이면(다른 드라이브로 옮겨 둔 경우 등) 관계없는 파일이 있을 수 있어 아무것도 지우지 않고 false다.
        public static bool DeleteFolder(string dir, Action<int> sleep)
        {
            for (int attempt = 1; ; attempt++)
            {
                if (!Directory.Exists(dir)) return true;
                var root = new DirectoryInfo(dir);
                if (IsLink(root)) return false;
                DeleteContents(root);
                DeleteEntry(root);
                if (!Directory.Exists(dir)) return true;
                if (attempt == DeleteTries) return false;
                sleep(PollMs);
            }
        }

        // 확인하지 못하면 연결로 본다: 지우지 않는 쪽으로 틀리게 한다.
        private static bool IsLink(FileSystemInfo entry)
        {
            try { return (entry.Attributes & FileAttributes.ReparsePoint) != 0; }
            catch (Exception) { return true; }
        }

        private static void DeleteContents(DirectoryInfo dir)
        {
            FileSystemInfo[] entries;
            try { entries = dir.GetFileSystemInfos(); }
            catch (Exception) { return; }
            foreach (FileSystemInfo entry in entries)
            {
                // Windows는 경로에서 이름 끝의 점·공백을 떼므로 "..." 같은 이름은 위 폴더를 가리키게 된다. 건드리지 않는다.
                if (entry.Name.EndsWith(".", StringComparison.Ordinal) || entry.Name.EndsWith(" ", StringComparison.Ordinal)) continue;
                // 폴더 연결(정션·심볼릭 링크)은 따라가지 않고 연결만 지운다: 데이터 폴더 밖의 파일을 지우지 않게.
                var sub = entry as DirectoryInfo;
                if (sub != null && !IsLink(sub)) DeleteContents(sub);
                DeleteEntry(entry);
            }
        }

        // 파일이나 빈 폴더 하나. 폴더 안에 남은 것이 있으면 실패하고 그대로 둔다(DirectoryInfo.Delete()는 하위를 지우지 않는다).
        private static void DeleteEntry(FileSystemInfo entry)
        {
            try
            {
                // 예전 버전이 남긴 읽기 전용 백업도 지운다(전체 검토 B1)
                if ((entry.Attributes & FileAttributes.ReadOnly) != 0) entry.Attributes &= ~FileAttributes.ReadOnly;
                entry.Delete();
            }
            catch (Exception) { }   // 남았는지는 DeleteFolder가 끝에서 본다. 읽기 전용 해제가 거부되면 ArgumentException이다
        }
    }
}
