using System.Collections.Generic;
using System.IO;

namespace UsageBar.Tests
{
    public static class AppConfigTests
    {
        private static readonly string Defaults = Text.Lines(
            "{",
            "  \"language\": \"auto\",",
            "  \"thresholds\": {",
            "    \"warn\": 50,",
            "    \"danger\": 80",
            "  },",
            "  \"staleMinutes\": 30,",
            "  \"offsetX\": 0",
            "}") + "\n";

        [Test]
        public static void MissingFileIsCreatedWithDefaults()
        {
            using (var dir = new TestDir())
            {
                ConfigLoad load = AppConfig.LoadOrCreate(dir.PathOf("config.json"));
                Assert.True(load.Created, "created (first run)");
                Assert.Equal(Defaults, File.ReadAllText(dir.PathOf("config.json")), "default file");
                Assert.Equal(30, load.Config.StaleMinutes, "default staleMinutes");
                Assert.False(AppConfig.LoadOrCreate(dir.PathOf("config.json")).Created, "second run is not a first run");
            }
        }

        [Test]
        public static void InvalidKeyFallsBackOnlyForThatKey()
        {
            var invalid = new List<string>();
            AppConfig c = AppConfig.Parse("{\"language\":\"fr\",\"staleMinutes\":10,\"offsetX\":-3,\"thresholds\":{\"warn\":60,\"danger\":90}}", invalid);
            Assert.Equal("auto", c.Language, "language default");
            Assert.Equal(10, c.StaleMinutes, "valid staleMinutes kept");
            Assert.Equal(0, c.OffsetX, "offsetX default");
            Assert.Equal(60, c.Warn, "warn kept");
            Assert.Equal(90, c.Danger, "danger kept");
            Assert.Equal("language,offsetX", string.Join(",", invalid), "invalid keys");

            using (var dir = new TestDir())
            {
                string path = dir.PathOf("config.json");
                string user = "{\"language\":\"fr\",\"myKey\":1,\"offsetX\":4}";
                File.WriteAllText(path, user);
                ConfigLoad load = AppConfig.LoadOrCreate(path);
                Assert.False(load.Created, "existing file is not a first run");
                Assert.Equal(4, load.Config.OffsetX, "valid value used");
                Assert.Equal(user, File.ReadAllText(path), "file not rewritten (unknown key and invalid value kept)");
            }
        }

        [Test]
        public static void ThresholdsMustBeOrderedIntegers()
        {
            var invalid = new List<string>();
            AppConfig c = AppConfig.Parse("{\"thresholds\":{\"warn\":80,\"danger\":50}}", invalid);
            Assert.Equal(50, c.Warn, "warn default");
            Assert.Equal(80, c.Danger, "danger default");
            Assert.Equal("thresholds", string.Join(",", invalid), "reported");

            invalid.Clear();
            AppConfig.Parse("{\"thresholds\":{\"warn\":40.5},\"staleMinutes\":0}", invalid);
            Assert.Equal("thresholds.warn,staleMinutes", string.Join(",", invalid), "fraction and zero rejected");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"warn\":40.5,\"danger\":90}}", invalid);
            Assert.Equal(50, c.Warn, "only the bad key falls back");
            Assert.Equal(90, c.Danger, "valid danger kept");
            Assert.Equal("thresholds.warn", string.Join(",", invalid), "per-key report");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"warn\":0,\"danger\":100}}", invalid);
            Assert.Equal(0, c.Warn, "warn 0 allowed");
            Assert.Equal(100, c.Danger, "danger 100 allowed");
            Assert.Equal(0, invalid.Count, "bounds valid");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"warn\":-1,\"danger\":101}}", invalid);
            Assert.Equal(50, c.Warn, "-1 rejected");
            Assert.Equal(80, c.Danger, "101 rejected");
            Assert.Equal("thresholds.warn,thresholds.danger", string.Join(",", invalid), "out of range");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"warn\":60,\"danger\":60}}", invalid);
            Assert.Equal(50, c.Warn, "equal rejected: warn default");
            Assert.Equal(80, c.Danger, "equal rejected: danger default");
            Assert.Equal("thresholds", string.Join(",", invalid), "order reported");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"warn\":85}}", invalid);
            Assert.Equal(50, c.Warn, "warn above default danger: both default");
            Assert.Equal("thresholds", string.Join(",", invalid), "order against default reported");

            invalid.Clear();
            AppConfig.Parse("{\"thresholds\":5,\"staleMinutes\":1,\"offsetX\":0}", invalid);
            Assert.Equal("thresholds", string.Join(",", invalid), "thresholds not an object; staleMinutes 1 and offsetX 0 valid");

            invalid.Clear();
            c = AppConfig.Parse("{\"thresholds\":{\"danger\":95},\"language\":\"ko\"}", invalid);
            Assert.Equal(50, c.Warn, "missing warn uses default");
            Assert.Equal(95, c.Danger, "danger set");
            Assert.Equal("ko", c.Language, "ko");
            Assert.Equal(0, invalid.Count, "all valid");
        }

        [Test]
        public static void CorruptFileIsKeptAsBrokenAndRecreated()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("config.json");
                File.WriteAllText(path, "{ broken");
                File.WriteAllText(path + ".broken", "older broken");
                ConfigLoad load = AppConfig.LoadOrCreate(path);
                Assert.False(load.Created, "not a first run");
                Assert.Equal("{ broken", File.ReadAllText(path + ".broken"), "kept as .broken");
                Assert.Equal(Defaults, File.ReadAllText(path), "recreated with defaults");

                foreach (string bad in new[] { "[]", "" })
                {
                    File.WriteAllText(path, bad);
                    AppConfig.LoadOrCreate(path);
                    Assert.Equal(bad, File.ReadAllText(path + ".broken"), "kept as .broken: '" + bad + "'");
                    Assert.Equal(Defaults, File.ReadAllText(path), "recreated: '" + bad + "'");
                }
            }
        }

        [Test]
        public static void CorruptFileIsLeftAloneWhenItCannotBeKept()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("config.json");
                File.WriteAllText(path, "{ user content");
                File.WriteAllText(path + ".broken", "older");
                File.SetAttributes(path + ".broken", FileAttributes.ReadOnly);
                try
                {
                    ConfigLoad load = AppConfig.LoadOrCreate(path);
                    Assert.Equal(30, load.Config.StaleMinutes, "defaults used in memory");
                    Assert.Equal("{ user content", File.ReadAllText(path), "user content not overwritten");
                    Assert.Equal("older", File.ReadAllText(path + ".broken"), "old .broken untouched");
                }
                finally
                {
                    File.SetAttributes(path + ".broken", FileAttributes.Normal);
                }
            }
        }
    }
}
