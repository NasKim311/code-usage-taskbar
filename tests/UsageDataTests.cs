using System.IO;

namespace UsageBar.Tests
{
    public static class UsageDataTests
    {
        private const long Now = 1796955210;
        private const long F = 1796968800;   // 5시간 창 초기화 시각
        private const long S = 1797332400;   // 7일 창 초기화 시각
        private const string Both = "{\"five_hour\":{\"used_percentage\":81.4,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":59,\"resets_at\":1797332400}}";

        private static string Input(string rateLimits)
        {
            return "{\"session_id\":\"abc\",\"cwd\":\"C:/작업/프로젝트 😀\",\"model\":{\"id\":\"x\"}"
                + (rateLimits == null ? "" : ",\"rate_limits\":" + rateLimits) + "}";
        }

        private static UsageSnapshot Stored(double five, long fiveResets, double seven, long sevenResets)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 600;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, fiveResets);
            s.SevenDay = new LimitWindow(seven, sevenResets);
            return s;
        }

        private static RateLimitsInput Only(LimitWindow five, LimitWindow seven)
        {
            var input = new RateLimitsInput();
            input.FiveHour = five;
            input.SevenDay = seven;
            return input;
        }

        // 두 번째 시도가 다른 프로그램의 파일 잡음으로 막혔을 때의 기록(ERROR_SHARING_VIOLATION).
        private const string SharingViolation = "[UsageStore.Save] System.IO.IOException (0x80070020)";

        // 시나리오마다 따로 둔 error.log에 기록하게 하고(동시에 돌린 다른 실행과 섞이지 않게), 그 내용을 돌려준다.
        private static string WithOwnErrorLog(string logPath, System.Action action)
        {
            string old = ErrorLog.PathOverride;
            ErrorLog.PathOverride = logPath;
            try
            {
                action();
            }
            finally
            {
                ErrorLog.PathOverride = old;
            }
            return File.Exists(logPath) ? File.ReadAllText(logPath) : "";
        }

        // ── 입력 해석 (12.1 UsageData) ──

        [Test]
        public static void ParsesBothWindowsWithFraction()
        {
            RateLimitsInput r = UsageData.ParseStatusLineInput(Input(Both));
            Assert.True(r.Present, "present");
            Assert.Equal(81.4, r.FiveHour.UsedPercentage, "5h used");
            Assert.Equal(F, r.FiveHour.ResetsAt, "5h resets");
            Assert.Equal(59.0, r.SevenDay.UsedPercentage, "7d used");
            Assert.Equal(S, r.SevenDay.ResetsAt, "7d resets");
        }

        [Test]
        public static void NoRateLimitsIsNotPresent()
        {
            Assert.False(UsageData.ParseStatusLineInput(Input(null)).Present, "no rate_limits");
        }

        [Test]
        public static void OneWindowOnly()
        {
            RateLimitsInput r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10,\"resets_at\":1796968800}}"));
            Assert.True(r.Present, "present");
            Assert.NotNull(r.FiveHour, "5h");
            Assert.Null(r.SevenDay, "7d missing");
        }

        [Test]
        public static void MalformedWindowIsTreatedAsMissing()   // (결정 2)
        {
            RateLimitsInput r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10},\"seven_day\":{\"used_percentage\":20,\"resets_at\":1797332400}}"));
            Assert.Null(r.FiveHour, "no resets_at");
            Assert.NotNull(r.SevenDay, "valid window kept");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":-1,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":\"59\",\"resets_at\":1797332400}}"));
            Assert.False(r.Present, "negative and text values");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10,\"resets_at\":\"1796968800\"},\"seven_day\":{\"used_percentage\":20,\"resets_at\":-5}}"));
            Assert.False(r.Present, "text and negative resets_at");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10,\"resets_at\":0},\"seven_day\":{\"used_percentage\":20,\"resets_at\":1796968800000}}"));
            Assert.False(r.Present, "zero and millisecond resets_at");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10,\"resets_at\":100000000000000000000},\"seven_day\":{\"used_percentage\":20,\"resets_at\":253402300799}}"));
            Assert.Null(r.FiveHour, "too large to convert");
            Assert.Equal(253402300799L, r.SevenDay.ResetsAt, "last representable second is kept");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":10,\"resets_at\":1796968800.9}}"));
            Assert.Equal(1796968800L, r.FiveHour.ResetsAt, "fractional resets_at is floored");
        }

        [Test]
        public static void OtherFieldsAreIgnored()   // (결정 2)
        {
            RateLimitsInput r = UsageData.ParseStatusLineInput(Input("{\"spend_limit\":{\"used_percentage\":62.8,\"resets_at\":1740787200,\"used_usd\":314.12}}"));
            Assert.False(r.Present, "spend_limit only");
            r = UsageData.ParseStatusLineInput(Input("{\"five_hour\":{\"used_percentage\":1,\"resets_at\":1796968800,\"extra\":true},\"spend_limit\":{}}"));
            Assert.True(r.Present, "extra fields do not matter");
        }

        [Test]
        public static void CorruptJsonThrows()
        {
            Assert.Throws<System.ArgumentException>(() => UsageData.ParseStatusLineInput("{\"cwd\":\"x\" broken"), "corrupt");
        }

        // ── usage.json (4.2 스키마) ──

        [Test]
        public static void SerializesUsageFile()
        {
            UsageSnapshot s = Stored(81.4, F, 59, S);
            s.UpdatedAt = Now;
            string expected = Text.Lines(
                "{",
                "  \"schema\": 1,",
                "  \"updated_at\": 1796955210,",
                "  \"available\": true,",
                "  \"five_hour\": {",
                "    \"used_percentage\": 81.4,",
                "    \"resets_at\": 1796968800",
                "  },",
                "  \"seven_day\": {",
                "    \"used_percentage\": 59,",
                "    \"resets_at\": 1797332400",
                "  }",
                "}") + "\n";
            Assert.Equal(expected, UsageData.SerializeUsage(s), "usage.json");
        }

        [Test]
        public static void UsageFileRoundTrips()
        {
            UsageSnapshot back = UsageData.ParseUsageFile(UsageData.SerializeUsage(Stored(81.4, F, 59, S)));
            Assert.Equal(Now - 600, back.UpdatedAt, "updated_at");
            Assert.True(back.Available, "available");
            Assert.Equal(81.4, back.FiveHour.UsedPercentage, "5h");
            Assert.Equal(S, back.SevenDay.ResetsAt, "7d");
            var empty = new UsageSnapshot();
            UsageSnapshot emptyBack = UsageData.ParseUsageFile(UsageData.SerializeUsage(empty));
            Assert.Null(emptyBack.FiveHour, "null window");
            Assert.False(emptyBack.Available, "unavailable");
        }

        [Test]
        public static void BrokenUsageFileThrows()
        {
            Assert.Throws<System.FormatException>(() => UsageData.ParseUsageFile("{\"schema\":2,\"updated_at\":1,\"available\":true}"), "unknown schema");
            Assert.Throws<System.FormatException>(() => UsageData.ParseUsageFile("{\"schema\":1,\"updated_at\":1,\"available\":true,\"five_hour\":{\"used_percentage\":1}}"), "malformed window");
            Assert.Throws<System.FormatException>(() => UsageData.ParseUsageFile("{\"schema\":1,\"updated_at\":1,\"available\":true,\"five_hour\":{\"used_percentage\":1,\"resets_at\":1796968800000}}"), "stored window out of range");
            Assert.Throws<System.FormatException>(() => UsageData.ParseUsageFile("{\"schema\":1,\"updated_at\":1e30,\"available\":true}"), "updated_at out of range");
            Assert.Throws<System.FormatException>(() => UsageData.ParseUsageFile("{\"schema\":1,\"updated_at\":-1,\"available\":true}"), "negative updated_at");
        }

        // ── 병합 규칙 (4.2) ──

        [Test]
        public static void NoFileAndNoRateLimitsCreatesUnavailable()
        {
            UsageSnapshot r = UsageData.Merge(null, new RateLimitsInput(), Now);
            Assert.NotNull(r, "created");
            Assert.False(r.Available, "available false");
            Assert.Null(r.FiveHour, "5h null");
            Assert.Null(r.SevenDay, "7d null");
            Assert.Equal(Now, r.UpdatedAt, "updated_at");
        }

        [Test]
        public static void FileAndNoRateLimitsIsUntouched()
        {
            Assert.Null(UsageData.Merge(Stored(50, F, 30, S), new RateLimitsInput(), Now), "session start must not clobber");
        }

        [Test]
        public static void MissingWindowKeepsStored()
        {
            UsageSnapshot r = UsageData.Merge(Stored(50, F, 30, S), Only(new LimitWindow(60, F), null), Now);
            Assert.Equal(60.0, r.FiveHour.UsedPercentage, "5h updated");
            Assert.Equal(30.0, r.SevenDay.UsedPercentage, "7d kept");
            Assert.Equal(S, r.SevenDay.ResetsAt, "7d resets kept");
        }

        [Test]
        public static void EarlierResetsAtIsIgnoredAndUpdatedAtKept()
        {
            Assert.Null(UsageData.Merge(Stored(50, F, 30, S), Only(new LimitWindow(90, F - 18000), null), Now), "stale window ignored, nothing written");
        }

        [Test]
        public static void SameResetsAtKeepsLargerPercentage()
        {
            UsageSnapshot lower = UsageData.Merge(Stored(50, F, 30, S), Only(new LimitWindow(40, F), null), Now);
            Assert.Equal(50.0, lower.FiveHour.UsedPercentage, "usage never goes down in the same window");
            Assert.Equal(Now, lower.UpdatedAt, "confirmed, so updated_at moves");
            UsageSnapshot higher = UsageData.Merge(Stored(50, F, 30, S), Only(new LimitWindow(70, F), null), Now);
            Assert.Equal(70.0, higher.FiveHour.UsedPercentage, "higher wins");
        }

        [Test]
        public static void LaterResetsAtReplaces()
        {
            UsageSnapshot r = UsageData.Merge(Stored(90, F, 30, S), Only(new LimitWindow(5, F + 18000), null), Now);
            Assert.Equal(5.0, r.FiveHour.UsedPercentage, "new window");
            Assert.Equal(F + 18000, r.FiveHour.ResetsAt, "new resets_at");
        }

        [Test]
        public static void UnavailableBecomesAvailable()
        {
            UsageSnapshot unavailable = UsageData.Merge(null, new RateLimitsInput(), Now - 100);
            UsageSnapshot r = UsageData.Merge(unavailable, Only(new LimitWindow(10, F), null), Now);
            Assert.True(r.Available, "available");
            Assert.Equal(10.0, r.FiveHour.UsedPercentage, "5h");
            Assert.Null(r.SevenDay, "7d still unknown");
        }

        // ── 저장 (4.2 저장 방식, 8장 손상) ──

        [Test]
        public static void SaveWritesFileWithoutBomOrTemp()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                UsageSnapshot s = UsageStore.SaveMerged(path, UsageData.ParseStatusLineInput(Input(Both)), Now);
                Assert.NotNull(s, "saved snapshot");
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "no BOM");
                Assert.Equal(0, Directory.GetFiles(dir.Dir, "*.tmp").Length, "no temp left");
                Assert.Equal(UsageData.SerializeUsage(s), File.ReadAllText(path), "content");
            }
        }

        [Test]
        public static void IgnoredInputLeavesFileAndReturnsStored()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                string text = UsageData.SerializeUsage(Stored(40, F, 50, S));
                File.WriteAllText(path, text);
                UsageSnapshot shown = UsageStore.SaveMerged(path, Only(new LimitWindow(99, F - 18000), null), Now + 60);
                Assert.Equal(text, File.ReadAllText(path), "earlier resets_at: file untouched");
                Assert.Equal(40.0, shown.FiveHour.UsedPercentage, "stored value shown");
                Assert.Equal(Now - 600, shown.UpdatedAt, "updated_at kept");
                shown = UsageStore.SaveMerged(path, new RateLimitsInput(), Now + 120);
                Assert.Equal(text, File.ReadAllText(path), "no rate_limits: file untouched");
                Assert.Equal(Now - 600, shown.UpdatedAt, "updated_at kept without rate_limits");
            }
        }

        // 전체 검토 A1·A3(a·b): 읽은 뒤 다른 세션이 usage.json을 만들면 첫 시도는 덮지 않고 실패하고,
        // 다시 시도에서 그 값을 읽어 병합한다(예전에는 쓰는 순간 파일이 있으면 교체해 다른 세션의 7일 값을 지웠다).
        [Test]
        public static void SaveRetriesAndMergesWhenAnotherSessionWroteFirst()
        {
            // 방금 쓴 usage.json이나 임시 파일을 다른 프로그램(백신·검색 색인)이 잠깐 잡으면 두 번째 시도의 교체가 공유 위반으로
            // 막힐 수 있다(앱은 4.2대로 한 번만 다시 시도). 그 실패만 새 폴더에서 시나리오를 다시 돌린다(최대 3번).
            // 병합이 틀리거나, 첫 시도가 덮어쓰거나, 다른 오류면 바로 실패한다.
            for (int run = 1; ; run++)
            {
                using (var dir = new TestDir())
                {
                    string path = dir.PathOf("usage.json");
                    string other = UsageData.SerializeUsage(UsageData.Merge(null, Only(null, new LimitWindow(30, S)), Now));
                    var attempts = new System.Collections.Generic.List<int>();
                    UsageSnapshot s = null;
                    string log = WithOwnErrorLog(dir.PathOf("error.log"), () =>
                    {
                        s = UsageStore.SaveMerged(path, Only(new LimitWindow(10, F), null), Now, attempt =>
                        {
                            attempts.Add(attempt);
                            if (attempt == 0) File.WriteAllText(path, other);   // 이 세션이 읽은 뒤(파일 없음) 다른 세션이 먼저 저장
                        });
                    });
                    Assert.Equal(2, attempts.Count, "first attempt failed, second one wrote");
                    if (s == null && run < 3 && log.Contains(SharingViolation)) continue;
                    Assert.NotNull(s, "saved on retry: " + log);
                    Assert.Equal(10.0, s.FiveHour.UsedPercentage, "own five_hour value");
                    Assert.NotNull(s.SevenDay, "the other session's seven_day kept");
                    Assert.Equal(30.0, s.SevenDay.UsedPercentage, "the other session's seven_day value");
                    LoadResult stored = UsageStore.Load(path);
                    Assert.Equal(30.0, stored.Snapshot.SevenDay.UsedPercentage, "file keeps both windows");
                    Assert.Equal(10.0, stored.Snapshot.FiveHour.UsedPercentage, "file has the merged five_hour");
                    return;
                }
            }
        }

        // 4.2: 읽은 뒤 표시 초기화(6.5)로 usage.json이 지워지면 첫 시도는 예전 값을 되살리지 않고 실패하고,
        // 다시 시도에서 입력 값만 새로 저장한다(계정 전환 뒤 이전 계정 값이 돌아오지 않게).
        [Test]
        public static void SaveDoesNotResurrectValuesDeletedAfterRead()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                File.WriteAllText(path, UsageData.SerializeUsage(UsageData.Merge(null, Only(null, new LimitWindow(30, S)), Now)));
                var attempts = new System.Collections.Generic.List<int>();
                UsageSnapshot s = UsageStore.SaveMerged(path, Only(new LimitWindow(10, F), null), Now, attempt =>
                {
                    attempts.Add(attempt);
                    if (attempt == 0) File.Delete(path);   // 이 세션이 읽은 뒤 표시 초기화
                });
                Assert.Equal(2, attempts.Count, "first attempt failed, second one wrote");
                Assert.NotNull(s, "saved on retry");
                Assert.Equal(10.0, s.FiveHour.UsedPercentage, "own five_hour value");
                Assert.Null(s.SevenDay, "the cleared seven_day is not brought back");
                LoadResult stored = UsageStore.Load(path);
                Assert.Null(stored.Snapshot.SevenDay, "file has no old seven_day");
            }
        }

        [Test]
        public static void SaveFailureIsSwallowed()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                string tmp = path + "." + System.Diagnostics.Process.GetCurrentProcess().Id + ".tmp";
                using (new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Assert.Null(UsageStore.SaveMerged(path, Only(new LimitWindow(10, F), null), Now), "gives up without throwing");
                }
                Assert.False(File.Exists(path), "nothing written");
            }
        }

        [Test]
        public static void SaveLeavesCorruptFileWhenNoRateLimits()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                File.WriteAllText(path, "garbage");
                Assert.Null(UsageStore.SaveMerged(path, new RateLimitsInput(), Now), "nothing to show");
                Assert.Equal("garbage", File.ReadAllText(path), "untouched");
            }
        }

        [Test]
        public static void SaveRepairsCorruptFileWithNewValues()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                File.WriteAllText(path, "garbage");
                UsageStore.SaveMerged(path, UsageData.ParseStatusLineInput(Input(Both)), Now);
                Assert.Equal(81.4, UsageData.ParseUsageFile(File.ReadAllText(path)).FiveHour.UsedPercentage, "repaired");
            }
        }

        [Test]
        public static void LoadReportsMissingOkCorrupt()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                Assert.Equal(LoadStatus.Missing, UsageStore.Load(path).Status, "missing");
                UsageStore.SaveMerged(path, UsageData.ParseStatusLineInput(Input(Both)), Now);
                Assert.Equal(LoadStatus.Ok, UsageStore.Load(path).Status, "ok");
                File.WriteAllText(path, "{");
                LoadResult corrupt = UsageStore.Load(path);
                Assert.Equal(LoadStatus.Corrupt, corrupt.Status, "corrupt");
                Assert.Null(corrupt.Snapshot, "no snapshot");
            }
        }

        [Test]
        public static void CleanupRemovesLeftoverTemps()
        {
            using (var dir = new TestDir())
            {
                File.WriteAllText(dir.PathOf("usage.json.1234.tmp"), "x");
                File.WriteAllText(dir.PathOf("usage.json"), "keep");
                UsageStore.CleanupTempFiles(dir.Dir);
                Assert.False(File.Exists(dir.PathOf("usage.json.1234.tmp")), "temp removed");
                Assert.True(File.Exists(dir.PathOf("usage.json")), "data kept");
            }
        }
    }
}
