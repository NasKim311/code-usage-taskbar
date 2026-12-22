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

        // 전체 검토 A2: 짝 없는 서로게이트는 UTF-8로 저장하면 U+FFFD로 바뀌므로 \uXXXX로 쓴다(JSON.stringify와 같음). 읽고 다시 써도 같은 값.
        [Test]
        public static void LoneSurrogatesAreEscaped()
        {
            Assert.Equal("\"a\\ud83db\"", Json.Serialize("a\ud83db"), "lone high surrogate");
            Assert.Equal("\"\\ude00\"", Json.Serialize("\ude00"), "lone low surrogate");
            Assert.Equal("\"\\udc00\\ud800\"", Json.Serialize("\udc00\ud800"), "reversed pair is two lone surrogates");
            Assert.Equal("\"x\\ud800\"", Json.Serialize("x\ud800"), "high surrogate at the end");
            Assert.Equal("\"😀\"", Json.Serialize("😀"), "a real pair is written as is");
            byte[] utf8 = new System.Text.UTF8Encoding(false).GetBytes(Json.Serialize("\ud83d"));
            Assert.Equal("\"\\ud83d\"", new System.Text.UTF8Encoding(false, true).GetString(utf8), "survives a strict UTF-8 round trip");
        }

        // JavaScriptSerializer는 짝 없는 서로게이트 이스케이프를 U+FFFD로 읽으므로(다시 쓰면 값이 바뀜) settings.json은 이것을 찾아 거부한다(5.1 2).
        [Test]
        public static void FindsLoneSurrogateEscapes()
        {
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"\\ud800\"}"), "lone high");
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"a\\uDE00b\"}"), "lone low (upper-case hex)");
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"\\ud83d\\u0041\"}"), "high followed by a non-low escape");
            Assert.True(Json.HasLoneSurrogateEscape("{\"\\ud83dx\": 1}"), "in a key");
            Assert.False(Json.HasLoneSurrogateEscape("{\"k\": \"\\ud83d\\ude00\"}"), "escaped pair");
            Assert.False(Json.HasLoneSurrogateEscape("{\"k\": \"😀 \\u00e9\"}"), "real pair and a normal escape");
            Assert.False(Json.HasLoneSurrogateEscape("{\"k\": \"\\\\ud800\"}"), "escaped backslash followed by text 'ud800'");
            Assert.False(Json.HasLoneSurrogateEscape("{\"k\": \"\\\"\\ud83d\\ude00\"}"), "escaped quote does not end the string");
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"\\ud800\\\\udc00\"}"), "high followed by an escaped backslash");
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"\\udc00\\ud800\"}"), "low then high");
            Assert.True(Json.HasLoneSurrogateEscape("{\"k\": \"\\ud800\\ud800\\udc00\"}"), "two highs then a low");
            Assert.True(Json.HasLoneSurrogateEscape("\"\\ud800\""), "high right before the closing quote");
            Assert.True(Json.HasLoneSurrogate("a\ud800"), "lone surrogate character");
            Assert.False(Json.HasLoneSurrogate("a😀b"), "real pair");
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
