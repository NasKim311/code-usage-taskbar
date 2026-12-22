using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace UsageBar
{
    // 설계서 3장 파일 위치
    public static class AppPaths
    {
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UsageBar"); }
        }

        public static string UsagePath { get { return Path.Combine(DataDir, "usage.json"); } }
        public static string ConfigPath { get { return Path.Combine(DataDir, "config.json"); } }
        public static string BackupsDir { get { return Path.Combine(DataDir, "backups"); } }
        public static string ErrorLogPath { get { return Path.Combine(DataDir, "error.log"); } }

        public static string ExePath
        {
            get { return Path.GetFullPath(Assembly.GetEntryAssembly().Location); }
        }

        // 설정 폴더: CLAUDE_CONFIG_DIR, 없으면 %USERPROFILE%\.claude
        public static string ClaudeConfigDir(Func<string, string> getEnv)
        {
            string configured = getEnv("CLAUDE_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured.Trim());
            return Path.Combine(getEnv("USERPROFILE") ?? "", ".claude");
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
