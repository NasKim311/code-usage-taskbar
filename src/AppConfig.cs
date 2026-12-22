using System;
using System.Collections.Generic;
using System.IO;

namespace UsageBar
{
    public sealed class ConfigLoad
    {
        public AppConfig Config;
        public bool Created;   // 파일이 없어서 새로 만들었다(6.6 첫 실행 판단)
    }

    // 설계서 9장
    public sealed class AppConfig
    {
        public string Language = "auto";
        public int Warn = 50;
        public int Danger = 80;
        public int StaleMinutes = 30;
        public int OffsetX = 0;

        public static AppConfig Parse(string json, List<string> invalidKeys)
        {
            var root = Json.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("config.json is not a JSON object");
            var config = new AppConfig();
            object raw;
            if (root.TryGetValue("language", out raw))
            {
                string language = raw as string;
                if (language == "auto" || language == "ko" || language == "en") config.Language = language;
                else invalidKeys.Add("language");
            }
            if (root.TryGetValue("thresholds", out raw))
            {
                // 9장: 키마다 따로 검사해 틀린 키만 기본값으로 둔다. 그 뒤 warn < danger를 어기면 어느 쪽 탓인지
                // 정할 수 없으므로 둘 다 기본값으로 둔다(C6 검토 결정).
                var thresholds = raw as Dictionary<string, object>;
                if (thresholds == null) invalidKeys.Add("thresholds");
                else
                {
                    int warn = config.Warn, danger = config.Danger, n0;
                    object w, d;
                    if (thresholds.TryGetValue("warn", out w))
                    {
                        if (TryInt(w, out n0) && n0 >= 0 && n0 <= 100) warn = n0;
                        else invalidKeys.Add("thresholds.warn");
                    }
                    if (thresholds.TryGetValue("danger", out d))
                    {
                        if (TryInt(d, out n0) && n0 >= 0 && n0 <= 100) danger = n0;
                        else invalidKeys.Add("thresholds.danger");
                    }
                    if (warn < danger)
                    {
                        config.Warn = warn;
                        config.Danger = danger;
                    }
                    else invalidKeys.Add("thresholds");
                }
            }
            int n;
            if (root.TryGetValue("staleMinutes", out raw))
            {
                if (TryInt(raw, out n) && n >= 1) config.StaleMinutes = n;
                else invalidKeys.Add("staleMinutes");
            }
            if (root.TryGetValue("offsetX", out raw))
            {
                if (TryInt(raw, out n) && n >= 0) config.OffsetX = n;
                else invalidKeys.Add("offsetX");
            }
            return config;
        }

        public string Serialize()
        {
            var thresholds = new Dictionary<string, object>();
            thresholds.Add("warn", Warn);
            thresholds.Add("danger", Danger);
            var root = new Dictionary<string, object>();
            root.Add("language", Language);
            root.Add("thresholds", thresholds);
            root.Add("staleMinutes", StaleMinutes);
            root.Add("offsetX", OffsetX);
            return Json.Serialize(root) + "\n";
        }

        // 없으면 기본값으로 만들고, 손상이면 .broken으로 보관한 뒤 새로 만든다. 허용 값이 아닌 키는 그 키만 기본값.
        // 정상 JSON이면 값이 틀려도 파일을 다시 쓰지 않는다(모르는 키·사용자 값 보존).
        public static ConfigLoad LoadOrCreate(string path)
        {
            var result = new ConfigLoad();
            if (!File.Exists(path))
            {
                result.Config = new AppConfig();
                result.Created = true;
                TryWrite(path, result.Config, false);
                return result;
            }
            string text;
            try
            {
                text = SharedFile.ReadAllText(path);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Config.Read", ex);   // 읽지 못하면 파일은 그대로 두고 기본값만 쓴다
                result.Config = new AppConfig();
                return result;
            }
            try
            {
                var invalid = new List<string>();
                result.Config = Parse(text, invalid);
                foreach (string key in invalid) ErrorLog.Note("Config", "invalid value, using default: " + key);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Config.Parse", ex);
                result.Config = new AppConfig();
                // 복사로 보관한다. 보관에 성공했을 때만 새로 만든다. 실패하면 사용자 내용을 잃지 않게 파일은 그대로 두고
                // 이번 실행만 기본값을 쓴다. 옮기지 않으므로 새로 쓰기가 실패해도 config.json이 사라지지 않는다(6.6 첫 실행 오판 방지).
                // 예외: 교체가 1176·1177로 대상 이름을 비우고 되살리지도 못하면 config.json.tmp만 남는다(드묾, 다음 시작은 첫 실행처럼 보임).
                bool kept = false;
                try
                {
                    File.Copy(path, path + ".broken", true);
                    kept = true;
                }
                catch (Exception copyEx)
                {
                    ErrorLog.Write("Config.KeepBroken", copyEx);
                }
                if (kept) TryWrite(path, result.Config, true);
            }
            return result;
        }

        // existed: 읽을 때 파일이 있었는지(손상 보관 뒤 새로 쓰기). 그새 바뀌었으면 쓰지 않고 기록만 한다(A1).
        private static void TryWrite(string path, AppConfig config, bool existed)
        {
            try { SharedFile.WriteAtomic(path, config.Serialize(), path + ".tmp", existed); }
            catch (Exception ex) { ErrorLog.Write("Config.Write", ex); }
        }

        private static bool TryInt(object raw, out int value)
        {
            value = 0;
            if (raw is int) { value = (int)raw; return true; }
            if (raw is long && (long)raw >= int.MinValue && (long)raw <= int.MaxValue) { value = (int)(long)raw; return true; }
            return false;
        }
    }
}
