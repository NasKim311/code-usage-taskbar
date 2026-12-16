using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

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
            parsed.Kind = HasTopLevelOperator(command) ? CommandKind.Compound : CommandKind.Single;
            return parsed;
        }

        private static bool IsOurExe(string path)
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
        RejectedCompound,     // 최상위 연산자가 있는 명령: 수동 설정 안내
        RejectedUnsupported,  // statusLine이 객체가 아님, type이 command가 아님, 빈 명령
        RejectedInvalidJson,  // settings.json이 엄격한 JSON 객체가 아니거나 다시 쓸 수 없는 값이 있음: 중단하고 안내
        RejectedExePath       // exe 경로에 $나 백틱이 있음(bash가 큰따옴표 안에서도 풀어 씀): exe를 다른 폴더로 옮기라고 안내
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
        public static bool IsSafeExePath(string exePath)
        {
            return exePath.IndexOf('$') < 0 && exePath.IndexOf('`') < 0;
        }

        // 5.1 표. settingsText가 null이면 파일 없음({}로 본다).
        public static SettingsPlan PlanConnect(string settingsText, string exePath)
        {
            if (!IsSafeExePath(exePath)) return Result(SettingsOutcome.RejectedExePath, null, null, null);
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

        // 메뉴 표시(6.5)와 경로 불일치 감지(5.3)
        public static ConnectionState GetState(string settingsText, string exePath, Func<string, bool> fileExists)
        {
            Dictionary<string, object> root;
            if (settingsText == null || !TryParseRoot(settingsText, out root)) return ConnectionState.NotConnected;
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
        public static void Apply(string settingsPath, string expectedOldText, string newText, string backupsDir, bool isConnect, DateTime now)
        {
            string current = ReadOrNull(settingsPath);
            if (!string.Equals(current, expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            string kept = current != null ? Backup(settingsPath, backupsDir, isConnect, now) : null;
            if (!string.Equals(ReadOrNull(settingsPath), expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            SharedFile.WriteAtomic(settingsPath, newText, settingsPath + ".usagebar.tmp");
            if (kept != null) PruneBackups(backupsDir, kept);
        }

        // 만든 시각 백업의 경로를 돌려준다.
        private static string Backup(string settingsPath, string backupsDir, bool isConnect, DateTime now)
        {
            Directory.CreateDirectory(backupsDir);
            string original = Path.Combine(backupsDir, "settings.json.original");
            if (isConnect && !File.Exists(original)) File.Copy(settingsPath, original);   // 처음 연결 전 원본, 지우지 않음
            string stamp = "settings.json." + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string target = Path.Combine(backupsDir, stamp);
            for (int n = 2; File.Exists(target); n++) target = Path.Combine(backupsDir, stamp + "-" + n.ToString(CultureInfo.InvariantCulture));
            File.Copy(settingsPath, target);
            return target;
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
                    try { File.Delete(old); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool TryParseRoot(string text, out Dictionary<string, object> root)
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
                // 다시 쓸 수 없는 값(예: "\/Date(1)\/"는 날짜로 읽혀 Serialize에서 실패)이 있으면 거부한다.
                if (root != null) Json.Serialize(root);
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
}
