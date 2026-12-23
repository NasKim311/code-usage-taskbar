using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace UsageBar
{
    public static class UnixTime
    {
        public static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // DateTime이 나타낼 수 있는 마지막 초(9999-12-31 23:59:59 UTC). 이보다 크면 ToUtc가 예외를 낸다.
        public const long MaxSeconds = 253402300799;

        public static long Now()
        {
            return FromUtc(DateTime.UtcNow);
        }

        public static long FromUtc(DateTime utc)
        {
            return (long)Math.Floor((utc - Epoch).TotalSeconds);
        }

        public static DateTime ToUtc(long seconds)
        {
            return Epoch.AddSeconds(seconds);
        }
    }

    public sealed class LimitWindow
    {
        public readonly double UsedPercentage;
        public readonly long ResetsAt;   // Unix 초

        public LimitWindow(double usedPercentage, long resetsAt)
        {
            UsedPercentage = usedPercentage;
            ResetsAt = resetsAt;
        }
    }

    public sealed class UsageSnapshot
    {
        public long UpdatedAt;
        public bool Available;
        public LimitWindow FiveHour;   // null: 정보 없음
        public LimitWindow SevenDay;

        public UsageSnapshot Clone()
        {
            var copy = new UsageSnapshot();
            copy.UpdatedAt = UpdatedAt;
            copy.Available = Available;
            copy.FiveHour = FiveHour;
            copy.SevenDay = SevenDay;
            return copy;
        }
    }

    // statusline 입력의 rate_limits. 5시간·7일 창이 하나도 없으면 Present = false(결정 2).
    public sealed class RateLimitsInput
    {
        public LimitWindow FiveHour;
        public LimitWindow SevenDay;

        public bool Present
        {
            get { return FiveHour != null || SevenDay != null; }
        }
    }

    public static class UsageData
    {
        public const int Schema = 1;

        public static RateLimitsInput ParseStatusLineInput(string json)
        {
            var root = Json.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("statusline input is not a JSON object");
            var result = new RateLimitsInput();
            object raw;
            if (!root.TryGetValue("rate_limits", out raw)) return result;
            var limits = raw as Dictionary<string, object>;
            if (limits == null) return result;
            result.FiveHour = ReadWindow(limits, "five_hour");
            result.SevenDay = ReadWindow(limits, "seven_day");
            return result;
        }

        public static UsageSnapshot ParseUsageFile(string json)
        {
            var root = Json.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("usage.json is not a JSON object");
            double schema, updatedAt;
            if (!TryNumber(root, "schema", out schema) || schema != Schema) throw new FormatException("unsupported usage.json schema");
            if (!TryNumber(root, "updated_at", out updatedAt)) throw new FormatException("updated_at missing");
            if (updatedAt < 0 || updatedAt > UnixTime.MaxSeconds) throw new FormatException("updated_at out of range");
            object available;
            if (!root.TryGetValue("available", out available) || !(available is bool)) throw new FormatException("available missing");
            var snapshot = new UsageSnapshot();
            snapshot.UpdatedAt = (long)updatedAt;
            snapshot.Available = (bool)available;
            snapshot.FiveHour = ReadStoredWindow(root, "five_hour");
            snapshot.SevenDay = ReadStoredWindow(root, "seven_day");
            return snapshot;
        }

        public static string SerializeUsage(UsageSnapshot snapshot)
        {
            var root = new Dictionary<string, object>();
            root.Add("schema", Schema);
            root.Add("updated_at", snapshot.UpdatedAt);
            root.Add("available", snapshot.Available);
            root.Add("five_hour", WindowToJson(snapshot.FiveHour));
            root.Add("seven_day", WindowToJson(snapshot.SevenDay));
            return Json.Serialize(root) + "\n";
        }

        // 설계서 4.2 병합 규칙. null을 돌려주면 파일을 건드리지 않는다.
        public static UsageSnapshot Merge(UsageSnapshot stored, RateLimitsInput input, long now)
        {
            if (!input.Present)
            {
                if (stored != null) return null;
                var unavailable = new UsageSnapshot();
                unavailable.UpdatedAt = now;
                unavailable.Available = false;
                return unavailable;
            }
            UsageSnapshot result = stored != null ? stored.Clone() : new UsageSnapshot();
            bool accepted = false;
            result.FiveHour = MergeWindow(result.FiveHour, input.FiveHour, ref accepted);
            result.SevenDay = MergeWindow(result.SevenDay, input.SevenDay, ref accepted);
            if (!accepted) return null;
            result.Available = true;
            result.UpdatedAt = now;
            return result;
        }

        private static LimitWindow MergeWindow(LimitWindow stored, LimitWindow incoming, ref bool accepted)
        {
            if (incoming == null) return stored;                          // 입력에 없음: 기존 값 유지
            if (stored == null || incoming.ResetsAt > stored.ResetsAt)    // 저장값 없음 또는 새 창: 교체
            {
                accepted = true;
                return incoming;
            }
            if (incoming.ResetsAt < stored.ResetsAt) return stored;       // 이전 창의 오래된 값: 무시
            accepted = true;                                              // 같은 창: 큰 사용률
            return incoming.UsedPercentage > stored.UsedPercentage ? incoming : stored;
        }

        // 형식이 틀린 창은 입력에 없는 것으로 본다(4.1): resets_at이 없음, 숫자가 아님, 사용률이 음수,
        // resets_at이 0 이하이거나 9999년 이후(예: 초 대신 밀리초). 소수 resets_at은 내림한다.
        private static LimitWindow ReadWindow(Dictionary<string, object> parent, string key)
        {
            object raw;
            if (!parent.TryGetValue(key, out raw)) return null;
            var window = raw as Dictionary<string, object>;
            if (window == null) return null;
            double used, resets;
            if (!TryNumber(window, "used_percentage", out used) || !TryNumber(window, "resets_at", out resets)) return null;
            if (used < 0 || resets <= 0 || resets > UnixTime.MaxSeconds) return null;
            return new LimitWindow(used, (long)Math.Floor(resets));
        }

        private static LimitWindow ReadStoredWindow(Dictionary<string, object> root, string key)
        {
            object raw;
            if (!root.TryGetValue(key, out raw) || raw == null) return null;
            LimitWindow window = ReadWindow(root, key);
            if (window == null) throw new FormatException(key + " is malformed");
            return window;
        }

        private static object WindowToJson(LimitWindow window)
        {
            if (window == null) return null;
            var obj = new Dictionary<string, object>();
            obj.Add("used_percentage", window.UsedPercentage);
            obj.Add("resets_at", window.ResetsAt);
            return obj;
        }

        private static bool TryNumber(Dictionary<string, object> obj, string key, out double value)
        {
            value = 0;
            object raw;
            if (!obj.TryGetValue(key, out raw) || raw == null || raw is bool || raw is string) return false;
            try
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException) { return false; }
            catch (FormatException) { return false; }
            catch (OverflowException) { return false; }
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }

    public enum LoadStatus { Missing, Ok, Corrupt }

    public sealed class LoadResult
    {
        public LoadStatus Status;
        public UsageSnapshot Snapshot;
    }

    public static class UsageStore
    {
        // 해석하지 못하면 Corrupt(8장: 호출한 쪽이 직전 값을 유지). 읽기 IOException·UnauthorizedAccessException은 호출한 쪽으로 넘긴다.
        public static LoadResult Load(string path)
        {
            var result = new LoadResult();
            string text = SharedFile.ReadAllTextOrNull(path);
            if (text == null)
            {
                result.Status = LoadStatus.Missing;
                return result;
            }
            try
            {
                result.Snapshot = UsageData.ParseUsageFile(text);
                result.Status = LoadStatus.Ok;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("UsageStore.Parse", ex);
                result.Status = LoadStatus.Corrupt;
            }
            return result;
        }

        // 저장 직전에 다시 읽어 병합한다(4.2). 실패하면 50ms 뒤 한 번 더, 그래도 실패하면 포기한다.
        // IO·권한 오류는 null로 끝낸다. 그 밖의 예외(프로그램 오류)는 호출한 쪽(C5 브리지가 모두 받음)으로 넘긴다.
        public static UsageSnapshot SaveMerged(string path, RateLimitsInput input, long now)
        {
            return SaveMerged(path, input, now, null);
        }

        // beforeWrite: 테스트에서 읽은 뒤·쓰기 전에 다른 세션의 저장을 끼워 넣는다(시도 번호 0, 1).
        internal static UsageSnapshot SaveMerged(string path, RateLimitsInput input, long now, Action<int> beforeWrite)
        {
            try { return SaveMergedOnce(path, input, now, beforeWrite, 0); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Thread.Sleep(50);
            try { return SaveMergedOnce(path, input, now, beforeWrite, 1); }
            catch (IOException ex) { ErrorLog.Write("UsageStore.Save", ex); }
            catch (UnauthorizedAccessException ex) { ErrorLog.Write("UsageStore.Save", ex); }
            return null;
        }

        public static void CleanupTempFiles(string dataDir)
        {
            try
            {
                if (!Directory.Exists(dataDir)) return;
                foreach (string file in Directory.GetFiles(dataDir, "usage.json.*.tmp"))
                {
                    try { File.Delete(file); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static UsageSnapshot SaveMergedOnce(string path, RateLimitsInput input, long now, Action<int> beforeWrite, int attempt)
        {
            LoadResult current = Load(path);
            if (current.Status == LoadStatus.Corrupt && !input.Present) return null;   // 파일이 있으면 건드리지 않는다
            UsageSnapshot stored = current.Status == LoadStatus.Ok ? current.Snapshot : null;
            UsageSnapshot merged = UsageData.Merge(stored, input, now);
            if (merged == null) return stored;
            string tmp = path + "." + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + ".tmp";
            if (beforeWrite != null) beforeWrite(attempt);
            // 읽을 때 없었으면 새로 만들기만, 있었으면 교체만 한다. 그새 바뀌었으면 IOException → SaveMerged가 다시 읽어 병합한다(A1).
            SharedFile.WriteAtomic(path, UsageData.SerializeUsage(merged), tmp, current.Status != LoadStatus.Missing);
            return merged;
        }
    }
}
