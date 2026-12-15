using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    public static class JsonTests
    {
        [Test]
        public static void WritesTwoSpaceIndentInInsertionOrder()
        {
            var status = new Dictionary<string, object>();
            status.Add("type", "command");
            status.Add("padding", 0);
            var root = new Dictionary<string, object>();
            root.Add("model", "opus");
            root.Add("statusLine", status);
            root.Add("list", new object[] { 1, "a" });
            root.Add("empty", new Dictionary<string, object>());
            root.Add("none", new object[0]);
            root.Add("flag", true);
            root.Add("nothing", null);
            string expected = Text.Lines(
                "{",
                "  \"model\": \"opus\",",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"padding\": 0",
                "  },",
                "  \"list\": [",
                "    1,",
                "    \"a\"",
                "  ],",
                "  \"empty\": {},",
                "  \"none\": [],",
                "  \"flag\": true,",
                "  \"nothing\": null",
                "}");
            Assert.Equal(expected, Json.Serialize(root), "layout");
        }

        [Test]
        public static void EscapesLikeJsonStringify()
        {
            Assert.Equal("\"a\\\"b\\\\c\\n\\t\\u0001한글 😀/\"", Json.Serialize("a\"b\\c\n\t\u0001한글 😀/"), "escapes");
        }

        // Claude Code가 쓰는 2칸 형식이면 읽고 다시 써도 글자 하나 바뀌지 않아야 한다(설계서 5.1 6).
        [Test]
        public static void RoundTripsClaudeStyleSettings()
        {
            string text = Text.Lines(
                "{",
                "  \"model\": \"opus\",",
                "  \"permissions\": {",
                "    \"allow\": [",
                "      \"Bash(git status)\",",
                "      \"Read\"",
                "    ],",
                "    \"deny\": []",
                "  },",
                "  \"env\": {},",
                "  \"cleanupPeriodDays\": 30,",
                "  \"ratio\": 23.50,",
                "  \"negative\": -4,",
                "  \"big\": 1796968800123,",
                "  \"flag\": false,",
                "  \"nothing\": null,",
                "  \"name\": \"한글 😀 \\\"q\\\"\"",
                "}");
            Assert.Equal(text, Json.Serialize(Json.Parse(text)), "round trip");
        }

        [Test]
        public static void RejectsNaNAndNonStrictJson()
        {
            Assert.Throws<ArgumentException>(() => Json.Serialize(double.NaN), "NaN");
            Assert.True(Json.IsStrict("{\"a\": [1, -2.5e+3, 0.5, true, false, null, \"\\u00e9\\n\\/\"]}"), "strict JSON");
            Assert.True(Json.IsStrict(" {}\r\n"), "surrounding whitespace");
            Assert.False(Json.IsStrict("{'a': 1}"), "single quotes");
            Assert.False(Json.IsStrict("{a: 1}"), "unquoted key");
            Assert.False(Json.IsStrict("{\"a\": 1,}"), "trailing comma");
            Assert.False(Json.IsStrict("{\"a\": 01}"), "leading zero");
            Assert.False(Json.IsStrict("{\"a\": \"x\ty\"}"), "raw tab in a string");
            Assert.False(Json.IsStrict("{\"a\": 1} x"), "trailing text");
            Assert.False(Json.IsStrict("{\"a\": NaN}"), "NaN literal");
            Assert.False(Json.IsStrict("{\"a\": 1 // note\n}"), "comment");
            Assert.False(Json.IsStrict("{\"a\": \"\\x\"}"), "bad escape");
            Assert.False(Json.IsStrict(""), "empty");
        }
    }
}
