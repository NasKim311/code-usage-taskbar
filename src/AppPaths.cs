using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace UsageBar
{
    // 설계서 3장 파일 위치
    public static class AppPaths
    {
        private static bool dataDirLooked;
        private static string dataDir;

        // 로컬 앱 데이터 폴더를 모르거나 완전한 경로가 아니면 null(9단계 결정, 3장 파일 위치): 상대 경로 "UsageBar"로
        // 현재 폴더(사용자 프로젝트 등)에 파일을 만들지 않게 한다. 앱은 시작할 때 확인해 안내 후 끝내고, 브리지는 출력만 한다.
        // 프로세스마다 한 번만 구한다(9단계 검토 3): 시작 때 확인을 통과하면 실행 중에 값이 바뀌어도 같은 폴더를 쓴다
        // (이미 걸어 둔 파일 감시와도 같은 폴더). 여러 스레드가 동시에 처음 불러도 같은 값을 넣을 뿐이다.
        public static string DataDirOrNull
        {
            get
            {
                if (!dataDirLooked)
                {
                    dataDir = DataDirFromLookup(() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
                    dataDirLooked = true;
                }
                return dataDir;
            }
        }

        // .NET 4.8의 GetFolderPath는 상대 경로·금지 문자 값이면 ArgumentException을 던진다. 그런 예외와 Path.Combine 예외는
        // "모름"(null)으로 본다(9단계 검토 1): 브리지가 출력 전에 죽지 않게(4.3), 앱이 안내 없이 끝나지 않게.
        public static string DataDirFromLookup(Func<string> localAppData)
        {
            try
            {
                return DataDirFrom(localAppData());
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string DataDirFrom(string localAppData)
        {
            if (string.IsNullOrWhiteSpace(localAppData) || !IsFullPath(localAppData.Trim())) return null;
            return Path.Combine(localAppData.Trim(), "UsageBar");
        }

        // 앱 전용: 시작할 때 DataDirOrNull을 확인한 뒤에만 쓴다.
        public static string DataDir
        {
            get
            {
                string dir = DataDirOrNull;
                if (dir == null) throw new InvalidOperationException("local application data folder is unknown");
                return dir;
            }
        }

        public static string UsagePath { get { return Path.Combine(DataDir, "usage.json"); } }
        public static string ConfigPath { get { return Path.Combine(DataDir, "config.json"); } }
        public static string BackupsDir { get { return Path.Combine(DataDir, "backups"); } }

        // 데이터 폴더를 모르면 null(ErrorLog가 쓰지 않는다).
        public static string ErrorLogPath
        {
            get
            {
                string dir = DataDirOrNull;
                return dir == null ? null : Path.Combine(dir, "error.log");
            }
        }

        // 브리지용: 데이터 폴더를 모르면 null(저장하지 않는다).
        public static string UsagePathOrNull
        {
            get
            {
                string dir = DataDirOrNull;
                return dir == null ? null : Path.Combine(dir, "usage.json");
            }
        }

        public static string ExePath
        {
            get { return Path.GetFullPath(Assembly.GetEntryAssembly().Location); }
        }

        // 설정 폴더: CLAUDE_CONFIG_DIR, 없으면 %USERPROFILE%\.claude(3장 파일 위치).
        public static string ClaudeConfigDir(Func<string, string> getEnv)
        {
            return ClaudeConfigDir(getEnv, () => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        }

        // CLAUDE_CONFIG_DIR가 완전한 경로가 아니면(상대 경로, ~ 등) UsageBar의 현재 폴더 기준으로 엉뚱한 곳을 가리키므로
        // ArgumentException을 낸다: 부르는 쪽이 연결·해제를 거부하고 "설정 폴더 경로가 올바르지 않음"을 안내한다.
        // USERPROFILE이 없으면 Windows가 알려 주는 사용자 폴더(userProfile)를 쓴다(전체 검토 B6). 그것도 없으면 예외.
        public static string ClaudeConfigDir(Func<string, string> getEnv, Func<string> userProfile)
        {
            string configured = getEnv("CLAUDE_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(configured))
            {
                configured = configured.Trim();
                if (!IsFullPath(configured)) throw new ArgumentException("CLAUDE_CONFIG_DIR is not a full path");
                return Path.GetFullPath(configured);
            }
            string home = getEnv("USERPROFILE");
            if (string.IsNullOrWhiteSpace(home)) home = userProfile();
            if (string.IsNullOrWhiteSpace(home) || !IsFullPath(home.Trim())) throw new ArgumentException("user profile folder is unknown");
            return Path.Combine(home.Trim(), ".claude");
        }

        // C:\…, C:/…, \\서버\…, //서버/… 만 완전한 경로다(Path.IsPathRooted는 C:rel·\rel도 참으로 본다).
        public static bool IsFullPath(string value)
        {
            if (value.Length >= 3 && char.IsLetter(value[0]) && value[1] == ':' && (value[2] == '\\' || value[2] == '/')) return true;
            return value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal);
        }

        public static string ClaudeSettingsPath()
        {
            return Path.Combine(ClaudeConfigDir(Environment.GetEnvironmentVariable), "settings.json");
        }
    }

    // 교체가 1176·1177로 대상 이름을 비웠고 임시 파일을 대상 이름으로 되살리지도 못함. 대상 파일은 없고 새 내용은 TempPath에 남아 있다.
    public sealed class ReplacementLostException : IOException
    {
        public readonly string TempPath;

        public ReplacementLostException(string tempPath, int hresult, Exception inner) : base("replacement file could not be moved into place", inner)
        {
            TempPath = tempPath;
            HResult = hresult;
        }
    }

    // 다른 프로세스가 쓰는 중이어도 읽을 수 있게 공유 모드로 연다. 쓰기는 임시 파일에 쓴 뒤 교체한다.
    public static class SharedFile
    {
        public static string ReadAllText(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false), true))
            {
                return reader.ReadToEnd();
            }
        }

        public static string ReadAllTextOrNull(string path)
        {
            return File.Exists(path) ? ReadAllText(path) : null;
        }

        // ReplaceFile이 대상 이름을 비운 뒤 새 파일을 대상 이름으로 옮기지 못함. 1176은 대상을 지웠고(ERROR_UNABLE_TO_MOVE_REPLACEMENT),
        // 1177은 대상을 다른 이름으로 남겼다(ERROR_UNABLE_TO_MOVE_REPLACEMENT_2). 둘 다 새 내용은 임시 파일에만 있다.
        public const int UnableToMoveReplacement = unchecked((int)0x80070498);
        public const int UnableToMoveReplacement2 = unchecked((int)0x80070499);

        // existed: 읽을 때(병합·비교의 기준) 대상 파일이 있었는지. 쓰는 순간 다시 보지 않는다(전체 검토 A1):
        // 없었으면 File.Move만 한다(그새 생겼으면 IOException, 덮지 않음). 있었으면 File.Replace만 한다(그새 지워졌으면 IOException,
        // 지운 파일을 옛 내용으로 되살리지 않음). IOException의 처리는 부르는 쪽이 정한다(usage.json은 다시 읽어 병합,
        // config.json은 기록만, settings.json은 바뀜 안내). 교체 뒤 대상 이름이 비었는데 되살리지도 못하면 ReplacementLostException.
        public static void WriteAtomic(string path, string text, string tmpPath, bool existed)
        {
            WriteAtomic(path, text, tmpPath, existed, (source, target) => File.Replace(source, target, null));
        }

        // replace: 테스트가 File.Replace의 실패를 흉내 낼 때만 바꾼다.
        internal static void WriteAtomic(string path, string text, string tmpPath, bool existed, Action<string, string> replace)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool keepTemp = false;
            try
            {
                File.WriteAllBytes(tmpPath, new UTF8Encoding(false).GetBytes(text));
                if (!existed)
                {
                    File.Move(tmpPath, path);
                }
                else
                {
                    try
                    {
                        replace(tmpPath, path);
                    }
                    catch (IOException ex)
                    {
                        // 1176·1177이면 대상 이름은 비었고 새 내용은 임시 파일에만 있다(전체 검토 B2). 임시 파일을 대상 이름으로 되살리고,
                        // 되살리지 못하면 내용을 잃지 않게 임시 파일을 남기고 ReplacementLostException을 낸다.
                        bool lost = ex.HResult == UnableToMoveReplacement || ex.HResult == UnableToMoveReplacement2;
                        if (!lost || File.Exists(path) || !File.Exists(tmpPath)) throw;
                        keepTemp = true;
                        try
                        {
                            File.Move(tmpPath, path);
                        }
                        catch (IOException moveError)
                        {
                            throw new ReplacementLostException(tmpPath, ex.HResult, moveError);
                        }
                        catch (UnauthorizedAccessException moveError)
                        {
                            throw new ReplacementLostException(tmpPath, ex.HResult, moveError);
                        }
                        keepTemp = false;
                    }
                }
            }
            finally
            {
                if (!keepTemp)
                {
                    try
                    {
                        if (File.Exists(tmpPath)) File.Delete(tmpPath);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
