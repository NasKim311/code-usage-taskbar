using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace UsageBar
{
    // 설계서 2장 3, 4.3: 예외 종류와 발생 위치만 쓴다. 예외 메시지에는 입력 원문이 들어갈 수 있어 쓰지 않는다.
    public static class ErrorLog
    {
        public const long MaxBytes = 256 * 1024;

        // 테스트가 실제 %LOCALAPPDATA%에 쓰지 않도록 바꿀 수 있게 둔다. null이면 기본 경로.
        public static string PathOverride;

        // 11.3 4 메뉴로 제거: 데이터 폴더를 지우기 직전에 켠다. 그 뒤에는 기록하지 않아 지운 폴더를 다시 만들지 않는다.
        // 지우는 스레드와 다른 스레드가 함께 보므로 volatile.
        public static volatile bool Stopped;

        public static string LogPath
        {
            get { return PathOverride ?? AppPaths.ErrorLogPath; }
        }

        // 데이터 폴더를 모르면 LogPath가 null이라 쓰지 않는다(3장, 9단계: 현재 폴더에 만들지 않음).
        public static void Write(string where, Exception ex)
        {
            string what = ex == null
                ? "-"
                : ex.GetType().FullName + " (0x" + ex.HResult.ToString("X8", CultureInfo.InvariantCulture) + ")";
            Append(SafeLogPath(), where, what, MaxBytes, DateTime.Now);
        }

        // 기록 경로를 구하다 예외가 나도 기록하는 쪽(마지막 catch 등)으로 번지지 않게 한다(3장: 쓰기 실패 무시, 9단계 검토 1).
        private static string SafeLogPath()
        {
            if (Stopped) return null;
            try
            {
                return LogPath;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // note에는 프로그램이 정한 고정 문구만 넣는다(사용자 입력·파일 내용 금지).
        public static void Note(string where, string note)
        {
            Append(SafeLogPath(), where, note, MaxBytes, DateTime.Now);
        }

        public static void Append(string path, string where, string what, long maxBytes, DateTime now)
        {
            if (path == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var info = new FileInfo(path);
                if (info.Exists && info.Length > maxBytes)
                {
                    // 여러 프로세스가 동시에 넘기면 방금 넘긴 .1이 지워질 수 있다. 진단 로그뿐이라 잠금 없이 받아들인다(4.3).
                    string old = path + ".1";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(path, old);
                }
                string line = now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " [" + where + "] " + what + "\r\n";
                byte[] bytes = new UTF8Encoding(false).GetBytes(line);
                using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
            catch (Exception)
            {
                // 4.3: 로그 쓰기 실패는 무시한다(여러 프로세스가 동시에 쓴다).
            }
        }
    }
}
