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

        public static void WriteAtomic(string path, string text, string tmpPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                File.WriteAllBytes(tmpPath, new UTF8Encoding(false).GetBytes(text));
                if (File.Exists(path)) File.Replace(tmpPath, path, null);
                else File.Move(tmpPath, path);
            }
            finally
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
