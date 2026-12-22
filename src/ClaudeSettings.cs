using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace UsageBar
{
    public enum CommandKind { Empty, Single, Compound, OurStatusLine, OurTee }

    public sealed class ParsedCommand
    {
        public CommandKind Kind;
        public string ExePath;    // Our* 형태일 때 명령에 적힌 exe 경로(슬래시 그대로)
        public string Original;   // OurTee 형태일 때 접두사를 뗀 원래 명령
    }

    // 설계서 5.1·5.2의 statusLine.command 문자열 처리(순수 로직)
    public static class StatusLineCommand
    {
        public const string ExeFileName = "UsageBar.exe";
        private static readonly Regex StatusLineForm = new Regex("^\"([^\"]+)\" --statusline\\z", RegexOptions.CultureInvariant);
        private static readonly Regex TeeForm = new Regex("^\\{ \"([^\"]+)\" --tee \\|\\| cat; \\} \\| (.*)\\z", RegexOptions.CultureInvariant | RegexOptions.Singleline);

        // Git Bash는 따옴표 없는 역슬래시를 이스케이프로 처리하므로 슬래시 경로를 쓴다(5.1).
        public static string ToBashPath(string windowsPath)
        {
            return windowsPath.Replace('\\', '/');
        }

        public static string BuildStatusLine(string exePath)
        {
            return "\"" + ToBashPath(exePath) + "\" --statusline";
        }

        public static string BuildTee(string exePath, string original)
        {
            return "{ \"" + ToBashPath(exePath) + "\" --tee || cat; } | " + original;
        }

        public static ParsedCommand Parse(string command)
        {
            var parsed = new ParsedCommand();
            if (string.IsNullOrWhiteSpace(command))
            {
                parsed.Kind = CommandKind.Empty;
                return parsed;
            }
            Match m = StatusLineForm.Match(command);
            if (m.Success && IsOurExe(m.Groups[1].Value))
            {
                parsed.Kind = CommandKind.OurStatusLine;
                parsed.ExePath = m.Groups[1].Value;
                return parsed;
            }
            m = TeeForm.Match(command);
            if (m.Success && IsOurExe(m.Groups[1].Value))
            {
                parsed.Kind = CommandKind.OurTee;
                parsed.ExePath = m.Groups[1].Value;
                parsed.Original = m.Groups[2].Value;
                return parsed;
            }
            parsed.Kind = HasTopLevelOperator(command) || StartsWithPipelineKeyword(command) ? CommandKind.Compound : CommandKind.Single;
            return parsed;
        }

        // 첫 단어가 time 또는 !인지. bash는 이 둘을 파이프라인 맨 앞에서만 예약어로 보므로 `| ` 뒤로 감싸면
        // time: command not found·문법 오류로 깨진다. 복합 명령처럼 거부하고 수동 설정을 안내한다(5.1 표, 전체 검토 B3).
        // 단어 끝은 bash 메타문자로 판단한다(공백·탭·( ) < >. | & ; 줄바꿈은 HasTopLevelOperator가 이미 거부한다).
        // 다른 글자가 붙으면(time=1, time.sh, !x) 예약어가 아니어서 감싸도 동작이 같다.
        public static bool StartsWithPipelineKeyword(string command)
        {
            string trimmed = command.TrimStart(' ', '\t');
            foreach (string word in new[] { "time", "!" })
            {
                if (!trimmed.StartsWith(word, StringComparison.Ordinal)) continue;
                if (trimmed.Length == word.Length) return true;
                if (" \t()<>".IndexOf(trimmed[word.Length]) >= 0) return true;
            }
            return false;
        }

        internal static bool IsOurExe(string path)
        {
            int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            return string.Equals(path.Substring(slash + 1), ExeFileName, StringComparison.OrdinalIgnoreCase);
        }

        // 따옴표 밖의 &, |, ;, 줄바꿈을 찾는다(&&, ||, |& 포함). 줄바꿈은 bash에서 ;와 같은 명령 구분자다.
        // 이 간단한 해석기가 따라가지 못하는 문법도 true로 본다(5.1, C7 검토): 따옴표 밖·큰따옴표 안의 $( ${ 백틱,
        // 따옴표 밖의 $' 와 #. 이런 명령은 자동 연결을 거부하고 수동 설정을 안내하므로 틀려도 안전한 쪽이다.
        public static bool HasTopLevelOperator(string command)
        {
            bool inSingle = false;
            bool inDouble = false;
            for (int i = 0; i < command.Length; i++)
            {
                char c = command[i];
                if (inSingle)
                {
                    if (c == '\'') inSingle = false;
                    continue;
                }
                char next = i + 1 < command.Length ? command[i + 1] : '\0';
                if (inDouble)
                {
                    if (c == '\\') i++;
                    else if (c == '"') inDouble = false;
                    else if (c == '`' || (c == '$' && (next == '(' || next == '{'))) return true;
                    continue;
                }
                switch (c)
                {
                    case '\\': i++; break;
                    case '\'': inSingle = true; break;
                    case '"': inDouble = true; break;
                    case '`':
                    case '#':
                        return true;
                    case '$':
                        if (next == '(' || next == '{' || next == '\'') return true;
                        break;
                    case '&':
                    case '|':
                    case ';':
                    case '\n':
                    case '\r':
                        return true;
                }
            }
            return false;
        }
    }

    public enum SettingsOutcome
    {
        Connected,            // 새로 연결
        PathUpdated,          // 이미 연결, exe 경로만 바꿈
        AlreadyConnected,     // 바꿀 것 없음
        Disconnected,         // 해제
        AlreadyDisconnected,  // 연결되어 있지 않거나 사용자가 직접 바꿈: 건드리지 않음
        RejectedCompound,     // 최상위 연산자·판별할 수 없는 문법이 있거나 time·!로 시작하는 명령(5.1 표): 수동 설정 안내
        RejectedUnsupported,  // statusLine이 객체가 아님, type이 command가 아님, 빈 명령
        RejectedInvalidJson,  // settings.json이 엄격한 JSON 객체가 아니거나 다시 쓸 수 없는 값이 있음: 중단하고 안내
        RejectedExePath,      // exe 경로에 $나 백틱이 있음(bash가 큰따옴표 안에서도 풀어 씀): exe를 다른 폴더로 옮기라고 안내
        RejectedExeName       // exe 파일 이름이 UsageBar.exe가 아님: 연결해도 연결로 알아보지 못하므로 이름을 바꾸라고 안내
    }

    public sealed class SettingsPlan
    {
        public SettingsOutcome Outcome;
        public string OldCommand;   // 확인 창에 보일 지금 명령(없으면 null)
        public string NewCommand;   // 확인 창에 보일 새 명령(키를 지우면 null)
        public string NewText;      // 바뀐 settings.json 전체. 바꿀 것이 없으면 null

        public bool Changes
        {
            get { return NewText != null; }
        }
    }

    public sealed class SettingsChangedException : Exception
    {
        public SettingsChangedException() : base("settings.json changed after it was read") { }
    }

    public static class ClaudeSettings
    {
        public const int StampedBackupsToKeep = 10;
        private static readonly Regex StampedBackup = new Regex(@"^settings\.json\.\d{8}-\d{6}(-\d+)?$", RegexOptions.CultureInvariant);

        // 엄격한 UTF-8로 읽는다(5.1 2). 파일이 없으면 null. UTF-8이 아니거나 UTF-16/32 BOM이 있으면 고쳐 쓰지 않도록
        // InvalidDataException을 던진다. 부르는 쪽은 RejectedInvalidJson과 같이 "JSON 오류" 안내로 처리한다.
        public static string ReadOrNull(string settingsPath)
        {
            if (!File.Exists(settingsPath)) return null;
            byte[] bytes;
            using (var stream = new FileStream(settingsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                bytes = buffer.ToArray();
            }
            int start = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) start = 3;
            else if (bytes.Length >= 2 && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF)))
                throw new InvalidDataException("settings.json is UTF-16/32");
            else if (bytes.Length >= 4 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0xFE && bytes[3] == 0xFF)
                throw new InvalidDataException("settings.json is UTF-32");
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start);
            }
            catch (DecoderFallbackException)
            {
                throw new InvalidDataException("settings.json is not UTF-8");
            }
        }

        // 5.1: Git Bash는 큰따옴표 안에서도 $이름과 백틱을 풀어 쓰므로 이런 글자가 든 exe 경로로는 연결하지 않는다.
        // 짝 없는 서로게이트도 거부한다: settings.json에 "\ud800"으로 저장돼 UsageBar가 다시 읽지 못하고(5.1 2), Claude Code·Git Bash가
        // UTF-8로 바꿀 때 U+FFFD가 되어 exe를 찾지 못한다(Step 6 검토 2).
        public static bool IsSafeExePath(string exePath)
        {
            return exePath.IndexOf('$') < 0 && exePath.IndexOf('`') < 0 && !Json.HasLoneSurrogate(exePath);
        }

        // 5.1 표. settingsText가 null이면 파일 없음({}로 본다).
        public static SettingsPlan PlanConnect(string settingsText, string exePath)
        {
            if (!IsSafeExePath(exePath)) return Result(SettingsOutcome.RejectedExePath, null, null, null);
            // 5.1: 연결된 명령은 파일 이름으로 알아본다(IsOurExe). 다른 이름으로 연결하면 미연결로 보이고 다시 누르면 두 번 감싸진다.
            if (!StatusLineCommand.IsOurExe(exePath)) return Result(SettingsOutcome.RejectedExeName, null, null, null);
            Dictionary<string, object> root;
            if (!TryParseRoot(settingsText, out root)) return Result(SettingsOutcome.RejectedInvalidJson, null, null, null);
            object raw;
            root.TryGetValue("statusLine", out raw);
            if (raw == null)
            {
                string command = StatusLineCommand.BuildStatusLine(exePath);
                var statusLine = new Dictionary<string, object>();
                statusLine.Add("type", "command");
                statusLine.Add("command", command);
                root["statusLine"] = statusLine;   // null로 있던 키는 그 자리에, 없던 키는 맨 끝에
                return Result(SettingsOutcome.Connected, null, command, Format(root, settingsText));
            }
            var obj = raw as Dictionary<string, object>;
            if (obj == null) return Result(SettingsOutcome.RejectedUnsupported, null, null, null);
            object type, commandRaw;
            obj.TryGetValue("type", out type);
            obj.TryGetValue("command", out commandRaw);
            string current = commandRaw as string;
            if (!"command".Equals(type) || current == null) return Result(SettingsOutcome.RejectedUnsupported, current, null, null);
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            string updated;
            switch (parsed.Kind)
            {
                case CommandKind.OurStatusLine:
                case CommandKind.OurTee:
                    if (SamePath(parsed.ExePath, exePath)) return Result(SettingsOutcome.AlreadyConnected, current, current, null);
                    updated = parsed.Kind == CommandKind.OurTee
                        ? StatusLineCommand.BuildTee(exePath, parsed.Original)
                        : StatusLineCommand.BuildStatusLine(exePath);
                    obj["command"] = updated;
                    return Result(SettingsOutcome.PathUpdated, current, updated, Format(root, settingsText));
                case CommandKind.Single:
                    updated = StatusLineCommand.BuildTee(exePath, current);
                    obj["command"] = updated;
                    return Result(SettingsOutcome.Connected, current, updated, Format(root, settingsText));
                case CommandKind.Compound:
                    return Result(SettingsOutcome.RejectedCompound, current, null, null);
                default:
                    return Result(SettingsOutcome.RejectedUnsupported, current, null, null);
            }
        }

        // 5.2: 우리 형태만 되돌린다. 원래 값은 따로 저장하지 않고 현재 명령에서 접두사만 뗀다.
        public static SettingsPlan PlanDisconnect(string settingsText)
        {
            if (settingsText == null) return Result(SettingsOutcome.AlreadyDisconnected, null, null, null);
            Dictionary<string, object> root;
            if (!TryParseRoot(settingsText, out root)) return Result(SettingsOutcome.RejectedInvalidJson, null, null, null);
            Dictionary<string, object> statusLine;
            string current = CommandOf(root, out statusLine);
            if (current == null) return Result(SettingsOutcome.AlreadyDisconnected, null, null, null);
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            if (parsed.Kind == CommandKind.OurStatusLine)
            {
                root.Remove("statusLine");
                return Result(SettingsOutcome.Disconnected, current, null, Format(root, settingsText));
            }
            if (parsed.Kind == CommandKind.OurTee)
            {
                statusLine["command"] = parsed.Original;
                return Result(SettingsOutcome.Disconnected, current, parsed.Original, Format(root, settingsText));
            }
            return Result(SettingsOutcome.AlreadyDisconnected, current, null, null);
        }

        // 메뉴 표시(6.5)와 경로 불일치 감지(5.3). Claude Code가 읽는 대로 판정한다: 다시 쓸 수 없는 값(5.1 2)이 있어 연결·해제는
        // 거부되더라도 Claude Code가 읽을 수 있으면 실제 연결 상태를 보인다(Step 6 검토 1).
        public static ConnectionState GetState(string settingsText, string exePath, Func<string, bool> fileExists)
        {
            Dictionary<string, object> root;
            if (settingsText == null || !TryReadRoot(settingsText, out root)) return ConnectionState.NotConnected;
            Dictionary<string, object> statusLine;
            string current = CommandOf(root, out statusLine);
            if (current == null) return ConnectionState.NotConnected;
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            if (parsed.Kind != CommandKind.OurStatusLine && parsed.Kind != CommandKind.OurTee) return ConnectionState.NotConnected;
            if (SamePath(parsed.ExePath, exePath)) return ConnectionState.Connected;
            return fileExists(parsed.ExePath.Replace('/', '\\')) ? ConnectionState.Connected : ConnectionState.PathMismatch;
        }

        // 백업(2장 4, 5.1 4) 뒤 같은 폴더 임시 파일에 쓰고 교체한다(5.1 6). 읽은 뒤 파일이 바뀌었으면 쓰지 않는다.
        // 순서: 비교 → 백업 → 다시 읽어 비교 → 저장 → 오래된 백업 정리(C7 검토). 다시 비교해서 덮어쓸 수 있는 틈을
        // 저장 직전으로 줄이고, 백업이 실제로 교체된 내용과 같게 한다. 백업 복사에 실패하면 저장하지 않는다.
        // newConnection: 지금 UsageBar로 연결된 형태가 아닌 상태에서 새로 연결할 때만 true(5.1 4). 이때 .original이 없으면 만든다.
        public static void Apply(string settingsPath, string expectedOldText, string newText, string backupsDir, bool newConnection, DateTime now)
        {
            Apply(settingsPath, expectedOldText, newText, backupsDir, newConnection, now, null);
        }

        // replace: 테스트가 File.Replace의 실패를 흉내 낼 때만 넘긴다(null이면 File.Replace).
        internal static void Apply(string settingsPath, string expectedOldText, string newText, string backupsDir, bool newConnection, DateTime now,
            Action<string, string> replace)
        {
            string current = ReadOrNull(settingsPath);
            if (!string.Equals(current, expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            string kept = current != null ? Backup(settingsPath, backupsDir, newConnection, now) : null;
            if (!string.Equals(ReadOrNull(settingsPath), expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            string tmp = settingsPath + ".usagebar.tmp";
            bool existed = expectedOldText != null;
            try
            {
                // 읽을 때 없었으면 새로 만들기만, 있었으면 교체만 한다(A1).
                if (replace == null) SharedFile.WriteAtomic(settingsPath, newText, tmp, existed);
                else SharedFile.WriteAtomic(settingsPath, newText, tmp, existed, replace);
            }
            catch (ReplacementLostException)
            {
                // 교체가 1176·1177로 settings.json을 비웠고 되살리지도 못했다(5.1 6). 방금 만든 백업(두 번째 읽기로 확인한 내용)으로
                // 되돌려 "파일은 바뀌지 않았습니다"가 사실이 되게 한다. 그새 다른 프로그램이 만들었으면 덮지 않는다.
                // 되돌리기도 실패하면 원본은 백업 폴더에 남는다(5.1 한계). 어느 쪽이든 저장 실패로 안내한다.
                if (kept != null)
                {
                    try
                    {
                        File.Copy(kept, settingsPath, false);
                        TryDelete(tmp);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                throw;
            }
            catch (IOException)
            {
                // 그새 생겼거나 지워졌으면 다른 프로그램이 바꾼 것이다(바뀜 안내). 그 밖은 저장 실패.
                if (File.Exists(settingsPath) != existed) throw new SettingsChangedException();
                throw;
            }
            if (kept != null) PruneBackups(backupsDir, kept);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // 만든 시각 백업의 경로를 돌려준다.
        private static string Backup(string settingsPath, string backupsDir, bool newConnection, DateTime now)
        {
            Directory.CreateDirectory(backupsDir);
            string original = Path.Combine(backupsDir, "settings.json.original");
            if (newConnection && !File.Exists(original))
            {
                File.Copy(settingsPath, original);   // 처음 연결 전 원본, 지우지 않음
                PlainAttributes(original);
            }
            string stamp = "settings.json." + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string target = Path.Combine(backupsDir, stamp);
            for (int n = 2; File.Exists(target); n++) target = Path.Combine(backupsDir, stamp + "-" + n.ToString(CultureInfo.InvariantCulture));
            File.Copy(settingsPath, target);
            PlainAttributes(target);
            return target;
        }

        // File.Copy는 읽기 전용·숨김 속성까지 복사한다. 그러면 정리(PruneBackups)가 지우지 못해 백업이 10개를 넘어 쌓이고,
        // 숨김이면 사용자가 백업을 찾기 어렵다(전체 검토 B1). 우리가 만든 백업은 읽기 전용·숨김·시스템 속성만 뺀다(Archive 등은 그대로).
        // 실패해도 백업은 있으므로 넘어간다.
        private static void PlainAttributes(string backup)
        {
            try { File.SetAttributes(backup, File.GetAttributes(backup) & ~(FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // 최근 10개만 남긴다. 방금 만든 백업은 시계가 거꾸로 가도(이름이 더 이른 시각) 늘 남긴다.
        // 정리에 실패해도 이미 저장했으므로 넘어간다(백신이 오래된 백업을 잡고 있는 경우 등).
        private static void PruneBackups(string backupsDir, string kept)
        {
            try
            {
                List<string> others = Directory.GetFiles(backupsDir)
                    .Where(f => StampedBackup.IsMatch(Path.GetFileName(f)))
                    .Where(f => !string.Equals(Path.GetFileName(f), Path.GetFileName(kept), StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal)
                    .ToList();
                foreach (string old in others.Skip(StampedBackupsToKeep - 1))
                {
                    try
                    {
                        // 고치기 전 버전이 읽기 전용으로 남긴 백업도 지운다(B1)
                        if ((File.GetAttributes(old) & FileAttributes.ReadOnly) != 0) File.SetAttributes(old, FileAttributes.Normal);
                        File.Delete(old);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool TryParseRoot(string text, out Dictionary<string, object> root)
        {
            // 짝 없는 서로게이트 이스케이프("\ud800")는 JavaScriptSerializer가 읽을 때 U+FFFD로 바꿔 다시 쓰면 값이 바뀐다.
            // 다시 쓸 수 없는 값으로 보고 거부한다(5.1 2, 전체 검토 A2).
            if (text != null && Json.HasLoneSurrogateEscape(text)) { root = null; return false; }
            if (!TryReadRoot(text, out root)) return false;
            try
            {
                // 다시 쓸 수 없는 값(예: "\/Date(1)\/"는 날짜로 읽혀 Serialize에서 실패)이 있으면 거부한다.
                Json.Serialize(root);
            }
            catch (ArgumentException) { root = null; return false; }
            catch (InvalidOperationException) { root = null; return false; }
            return true;
        }

        // Claude Code가 읽을 수 있는 객체인지(엄격 JSON). 다시 쓸 수 있는지는 보지 않는다(상태 표시용, TryParseRoot가 함께 쓴다).
        private static bool TryReadRoot(string text, out Dictionary<string, object> root)
        {
            root = null;
            if (text == null)
            {
                root = new Dictionary<string, object>();
                return true;
            }
            // Claude Code가 읽지 못하는 느슨한 JSON(작은따옴표 등)은 고쳐 쓰지 않고 거부한다(5.1 2).
            if (!Json.IsStrict(text)) return false;
            try
            {
                root = Json.Parse(text) as Dictionary<string, object>;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            return root != null;
        }

        private static string CommandOf(Dictionary<string, object> root, out Dictionary<string, object> statusLine)
        {
            object raw, command;
            root.TryGetValue("statusLine", out raw);
            statusLine = raw as Dictionary<string, object>;
            if (statusLine == null) return null;
            statusLine.TryGetValue("command", out command);
            return command as string;
        }

        // 5.1 6: 2칸 들여쓰기, 원래 줄바꿈(LF/CRLF)과 끝 줄바꿈 유무를 따른다. 새 파일은 LF, 끝 줄바꿈 있음.
        private static string Format(Dictionary<string, object> root, string originalText)
        {
            string text = Json.Serialize(root);
            if (originalText == null || originalText.EndsWith("\n")) text += "\n";
            if (originalText != null && originalText.Contains("\r\n")) text = text.Replace("\n", "\r\n");
            return text;
        }

        private static bool SamePath(string commandPath, string exePath)
        {
            return string.Equals(commandPath, StatusLineCommand.ToBashPath(exePath), StringComparison.OrdinalIgnoreCase);
        }

        private static SettingsPlan Result(SettingsOutcome outcome, string oldCommand, string newCommand, string newText)
        {
            var plan = new SettingsPlan();
            plan.Outcome = outcome;
            plan.OldCommand = oldCommand;
            plan.NewCommand = newCommand;
            plan.NewText = newText;
            return plan;
        }
    }

    // 설계서 5.1 1(16장 3번 결정). 후보 중 하나라도 bash.exe가 있으면 그 경로, 없으면 null.
    public static class GitBash
    {
        public static string Find(string settingsEnvPath, Func<string, string> getEnv, Func<string, string> gitInstallPath, Func<string, bool> fileExists)
        {
            foreach (string candidate in Candidates(settingsEnvPath, getEnv, gitInstallPath, fileExists))
            {
                if (candidate != null && SafeExists(fileExists, candidate)) return candidate;
            }
            return null;
        }

        // 5.1 1: settings.json의 env.CLAUDE_CODE_GIT_BASH_PATH. 없거나 읽을 수 없으면 null(이 후보만 건너뜀).
        public static string PathFromSettings(string settingsText)
        {
            if (string.IsNullOrWhiteSpace(settingsText)) return null;
            try
            {
                string text = settingsText.TrimStart('\uFEFF');
                // Claude Code가 읽지 못하는 느슨한 JSON이면 그 env 값은 Claude Code에 없는 값이다(5.1 1-1, 5.1 2).
                if (!Json.IsStrict(text)) return null;
                var root = Json.Parse(text) as IDictionary<string, object>;
                if (root == null) return null;
                object env;
                if (!root.TryGetValue("env", out env)) return null;
                var values = env as IDictionary<string, object>;
                if (values == null) return null;
                object value;
                if (!values.TryGetValue("CLAUDE_CODE_GIT_BASH_PATH", out value)) return null;
                return value as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string RegistryInstallPath(string hive)
        {
            try
            {
                return Registry.GetValue(hive + @"\SOFTWARE\GitForWindows", "InstallPath", null) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IEnumerable<string> Candidates(string settingsEnvPath, Func<string, string> getEnv, Func<string, string> gitInstallPath, Func<string, bool> fileExists)
        {
            // 1. CLAUDE_CODE_GIT_BASH_PATH: settings.json env, 환경변수(UsageBar 프로세스가 받은 값)
            yield return Clean(settingsEnvPath);
            yield return Clean(getEnv("CLAUDE_CODE_GIT_BASH_PATH"));
            // 2. 레지스트리 GitForWindows InstallPath
            foreach (string hive in new[] { "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER" })
            {
                yield return Under(Clean(gitInstallPath(hive)), @"bin\bash.exe");
            }
            // 3. PATH의 git.exe에서 거슬러 찾은 Git 폴더
            foreach (string entry in (getEnv("PATH") ?? "").Split(';'))
            {
                string dir = Clean(entry);
                if (dir == null) continue;
                dir = dir.TrimEnd('\\');
                string git = Under(dir, "git.exe");
                if (git == null || !SafeExists(fileExists, git)) continue;
                yield return Under(GitRoot(dir), @"bin\bash.exe");
            }
            // 4·5. 기본 설치 폴더
            yield return Under(Clean(getEnv("ProgramFiles")), @"Git\bin\bash.exe");
            yield return Under(Clean(getEnv("LOCALAPPDATA")), @"Programs\Git\bin\bash.exe");
        }

        // 완전한 경로만 후보로 본다(5.1 1, C8 검토). 상대 경로는 UsageBar와 Claude Code의 현재 폴더가 달라 잘못 판정할 수 있다.
        private static string Clean(string value)
        {
            if (value == null) return null;
            value = value.Trim().Trim('"').Trim();
            return IsFullPath(value) ? value : null;
        }

        // C:\…, C:/…, \\서버\…, //서버/… 만 완전한 경로다(Path.IsPathRooted는 C:rel·\rel도 참으로 본다).
        private static bool IsFullPath(string value)
        {
            if (value.Length >= 3 && char.IsLetter(value[0]) && value[1] == ':' && (value[2] == '\\' || value[2] == '/')) return true;
            return value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal);
        }

        // 경로에 쓸 수 없는 글자가 있으면 null(Path.Combine 예외를 막는다).
        private static string Under(string dir, string relative)
        {
            if (dir == null) return null;
            try
            {
                return Path.Combine(dir, relative);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static bool SafeExists(Func<string, bool> fileExists, string path)
        {
            try
            {
                return fileExists(path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // 5.1 1-3의 두 경우만: ...\Git\cmd, ...\Git\mingw64\bin → ...\Git. 그 밖의 bin(Cygwin·MSYS2 등)은 Git Bash로 보지 않는다.
        private static string GitRoot(string dir)
        {
            try
            {
                string name = Path.GetFileName(dir);
                string parent = Path.GetDirectoryName(dir);
                if (parent == null) return null;
                if (string.Equals(name, "cmd", StringComparison.OrdinalIgnoreCase)) return parent;
                if (string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetFileName(parent), "mingw64", StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(parent);
                return null;
            }
            catch (Exception)
            {
                return null;   // 경로에 쓸 수 없는 글자, 너무 긴 경로 등
            }
        }
    }
}
