using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace UsageBar.Tests
{
    // 설계서 11.1 글꼴: Windows 기본 글꼴(Consolas, 맑은 고딕, Segoe UI Variable/Segoe UI)과 굵기 규칙.
    public static class FontsTests
    {
        [Test]
        public static void MonoAndKoreanUseSystemFonts()
        {
            var fonts = new FontSet(FontSet.IsInstalled);
            foreach (int weight in new[] { 400, 500, 600, 700 })
            {
                Assert.Equal("Consolas", fonts.FamilyName(FontRole.Mono, weight), "mono " + weight);
                Assert.Equal("Malgun Gothic", fonts.FamilyName(FontRole.Korean, weight), "korean " + weight);
            }
        }

        [Test]
        public static void BoldFromSixHundredForMonoAndKorean()
        {
            Assert.False(FontSet.UsesBold(FontRole.Mono, 500), "mono 500 regular");
            Assert.True(FontSet.UsesBold(FontRole.Mono, 600), "mono 600 bold");
            Assert.False(FontSet.UsesBold(FontRole.Korean, 500), "korean 500 regular");
            Assert.True(FontSet.UsesBold(FontRole.Korean, 600), "korean 600 bold");
            Assert.False(FontSet.UsesBold(FontRole.Latin, 600), "latin weight is in the family name");
        }

        [Test]
        public static void CreatesPixelFonts()
        {
            var fonts = new FontSet(FontSet.IsInstalled);
            using (Font font = fonts.Create(FontRole.Mono, 11f, 600))
            {
                Assert.Equal("Consolas", font.FontFamily.Name, "mono family");
                Assert.Equal(11f, font.Size, "pixel size");
                Assert.Equal(GraphicsUnit.Pixel, font.Unit, "pixel unit");
                Assert.True(font.Bold, "600 bold");
            }
            using (Font font = fonts.Create(FontRole.Korean, 12f, 500))
            {
                Assert.False(font.Bold, "500 regular");
            }
        }

        [Test]
        public static void CreatesInstalledLatinFonts()
        {
            // 이름이 31자 제한 등으로 조용히 대체되지 않는지 실제 PC 글꼴로 본다(Windows 10이면 Segoe UI 쪽).
            var fonts = new FontSet(FontSet.IsInstalled);
            foreach (int weight in new[] { 400, 600 })
            {
                using (Font font = fonts.Create(FontRole.Latin, 9.5f, weight))
                {
                    Assert.Equal(fonts.FamilyName(FontRole.Latin, weight), font.FontFamily.Name, "latin " + weight + " family");
                    Assert.False(font.Bold, "latin " + weight + " not bold");
                }
            }
        }

        [Test]
        public static void MissingNameIsNotInstalled()
        {
            Assert.False(FontSet.IsInstalled("UsageBar No Such Font"), "missing font");
            Assert.True(FontSet.IsInstalled("Consolas"), "consolas is a Windows default font");
        }

        [Test]
        public static void MissingFontFallsBackKeepingMonospace()
        {
            // 11.1: 숫자는 고정폭을 지키려고 기본 고정폭, 나머지는 기본 산세리프.
            using (FontFamily mono = FontSet.Resolve("UsageBar No Such Font", true))
            using (FontFamily sans = FontSet.Resolve("UsageBar No Such Font", false))
            {
                Assert.Equal(FontFamily.GenericMonospace.Name, mono.Name, "mono fallback");
                Assert.Equal(FontFamily.GenericSansSerif.Name, sans.Name, "sans fallback");
            }
            using (FontFamily family = FontSet.Resolve("UsageBar No Such Font", true))
            using (Font font = new Font(family, 11f, GraphicsUnit.Pixel))
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                StringFormat format = StringFormat.GenericTypographic;
                float one = g.MeasureString("1111", font, 1000, format).Width;
                float eight = g.MeasureString("8888", font, 1000, format).Width;
                Assert.True(Math.Abs(one - eight) < 0.5f, "fallback digits are fixed width");
            }
        }

        // 13단계(전체 검토 D6): 글꼴이 없는 PC의 대체 글꼴로도 600 굵기(Bold)를 만들 수 있다(11.1).
        [Test]
        public static void FallbackFontsCanBeBold()
        {
            foreach (bool monospace in new[] { true, false })
            {
                using (FontFamily family = FontSet.Resolve("UsageBar No Such Font", monospace))
                {
                    Assert.True(family.IsStyleAvailable(FontStyle.Bold), (monospace ? "mono" : "sans") + " fallback has bold");
                    using (Font font = new Font(family, 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        Assert.True(font.Bold, (monospace ? "mono" : "sans") + " fallback draws bold");
                    }
                }
            }
            Assert.True(FontSet.UsesBold(FontRole.Mono, 600), "numbers at 600 use bold");
            Assert.True(FontSet.UsesBold(FontRole.Korean, 600), "korean at 600 uses bold");
        }

        [Test]
        public static void LatinPicksFirstInstalled()
        {
            Func<string, bool> win11 = name => name.StartsWith("Segoe UI", StringComparison.Ordinal);
            Func<string, bool> win10 = name => name == "Segoe UI" || name == "Segoe UI Semibold";
            var fonts11 = new FontSet(win11);
            var fonts10 = new FontSet(win10);
            Assert.Equal("Segoe UI Variable Text", fonts11.FamilyName(FontRole.Latin, 400), "win11 regular");
            Assert.Equal("Segoe UI Variable Text Semibold", fonts11.FamilyName(FontRole.Latin, 600), "win11 semibold");
            Assert.Equal("Segoe UI Variable Text", fonts11.FamilyName(FontRole.Latin, 500), "500 has no medium -> regular");
            Assert.Equal("Segoe UI", fonts10.FamilyName(FontRole.Latin, 400), "win10 regular");
            Assert.Equal("Segoe UI Semibold", fonts10.FamilyName(FontRole.Latin, 600), "win10 semibold");
        }

        [Test]
        public static void SplitsHangulRuns()
        {
            AssertRuns(FontSet.SplitRuns("12/18(금) 09:00"), "12/18(:F", "금:T", ") 09:00:F");
            AssertRuns(FontSet.SplitRuns("오후 3:00"), "오후:T", " 3:00:F");
            AssertRuns(FontSet.SplitRuns("68%"), "68%:F");
            AssertRuns(FontSet.SplitRuns("방금 초기화됨"), "방금:T", " :F", "초기화됨:T");
            AssertRuns(FontSet.SplitRuns(""));
            AssertRuns(FontSet.SplitRuns("ㄱㅏ"), "ㄱㅏ:T");
        }

        [Test]
        public static void ContainsHangul()
        {
            Assert.True(FontSet.ContainsHangul("마지막 갱신 3분 전"), "korean sentence");
            Assert.False(FontSet.ContainsHangul("5h 68% 1h20m"), "latin only");
            Assert.False(FontSet.ContainsHangul(null), "null");
        }

        private static void AssertRuns(List<TextRun> runs, params string[] expected)
        {
            string[] actual = runs.Select(r => r.Text + ":" + (r.IsHangul ? "T" : "F")).ToArray();
            Assert.Equal(string.Join("|", expected), string.Join("|", actual), "runs");
        }
    }
}
