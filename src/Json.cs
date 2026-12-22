using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace UsageBar
{
    // 2칸 들여쓰기 JSON 출력기. 객체는 IDictionary<string, object>의 열거 순서(= 넣은 순서)대로 쓴다.
    // 주의: Dictionary는 지운 자리를 다시 쓰므로, 같은 객체에서 키를 지운 뒤 새 키를 넣으면 순서가 바뀐다. 그렇게 쓰지 않는다.
    // 숫자는 JavaScriptSerializer가 읽은 형식(int·long·decimal·double)을 그대로 살려 쓴다.
    public static class Json
    {
        public static object Parse(string text)
        {
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 16 * 1024 * 1024;
            return serializer.DeserializeObject(text);
        }

        // RFC 8259 엄격 문법인지 검사만 한다(값은 만들지 않음). JavaScriptSerializer는 작은따옴표·따옴표 없는 키 등도
        // 받아들이므로, Claude Code가 읽지 못하는 settings.json을 고쳐 쓰지 않게 C7이 먼저 이것으로 거른다(설계서 5.1 2).
        public static bool IsStrict(string text)
        {
            if (text == null) return false;
            int i = 0;
            SkipSpace(text, ref i);
            if (!StrictValue(text, ref i, 0)) return false;
            SkipSpace(text, ref i);
            return i == text.Length;
        }

        private static char At(string s, int i)
        {
            return i < s.Length ? s[i] : '\0';
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        private static bool StrictValue(string s, ref int i, int depth)
        {
            if (depth > 100) return false;
            char c = At(s, i);
            if (c == '{') return StrictObject(s, ref i, depth);
            if (c == '[') return StrictArray(s, ref i, depth);
            if (c == '"') return StrictString(s, ref i);
            if (c == '-' || IsDigit(c)) return StrictNumber(s, ref i);
            return StrictWord(s, ref i, "true") || StrictWord(s, ref i, "false") || StrictWord(s, ref i, "null");
        }

        private static bool StrictWord(string s, ref int i, string word)
        {
            if (i + word.Length > s.Length || string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static bool StrictObject(string s, ref int i, int depth)
        {
            i++;
            SkipSpace(s, ref i);
            if (At(s, i) == '}') { i++; return true; }
            while (true)
            {
                if (At(s, i) != '"' || !StrictString(s, ref i)) return false;
                SkipSpace(s, ref i);
                if (At(s, i) != ':') return false;
                i++;
                SkipSpace(s, ref i);
                if (!StrictValue(s, ref i, depth + 1)) return false;
                SkipSpace(s, ref i);
                char c = At(s, i);
                if (c == '}') { i++; return true; }
                if (c != ',') return false;
                i++;
                SkipSpace(s, ref i);
            }
        }

        private static bool StrictArray(string s, ref int i, int depth)
        {
            i++;
            SkipSpace(s, ref i);
            if (At(s, i) == ']') { i++; return true; }
            while (true)
            {
                if (!StrictValue(s, ref i, depth + 1)) return false;
                SkipSpace(s, ref i);
                char c = At(s, i);
                if (c == ']') { i++; return true; }
                if (c != ',') return false;
                i++;
                SkipSpace(s, ref i);
            }
        }

        // 문자열 안에 짝 없는 서로게이트 이스케이프(\ud800 뒤에 \udc00~\udfff가 없음, 또는 홀로 있는 \udc00~\udfff)가 있는지.
        // JavaScriptSerializer는 이것을 U+FFFD로 읽으므로 그대로 다시 쓸 수 없다. IsStrict를 통과한 텍스트에 쓴다.
        public static bool HasLoneSurrogateEscape(string text)
        {
            bool inString = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!inString)
                {
                    if (c == '"') inString = true;
                    continue;
                }
                if (c == '"') { inString = false; continue; }
                if (c != '\\') continue;
                if (At(text, i + 1) != 'u') { i++; continue; }
                int unit = EscapedUnit(text, i);
                i += 5;
                if (unit < 0xD800 || unit > 0xDFFF) continue;
                if (unit >= 0xDC00) return true;   // 앞에 짝이 없는 low
                if (At(text, i + 1) != '\\' || At(text, i + 2) != 'u') return true;
                int next = EscapedUnit(text, i + 1);
                if (next < 0xDC00 || next > 0xDFFF) return true;
                i += 6;   // 짝이 맞는 두 이스케이프를 함께 건너뛴다
            }
            return false;
        }

        // 문자열에 짝 없는 서로게이트 문자가 있는지(exe 경로 검사, 5.1).
        public static bool HasLoneSurrogate(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { i++; continue; }
                if (char.IsSurrogate(s[i])) return true;
            }
            return false;
        }

        // text[at]이 '\\'이고 그 뒤가 uXXXX일 때 그 값. 형식이 틀리면 -1.
        private static int EscapedUnit(string text, int at)
        {
            if (at + 6 > text.Length) return -1;
            int value;
            return int.TryParse(text.Substring(at + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value) ? value : -1;
        }

        private static bool StrictString(string s, ref int i)
        {
            i++;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '"') { i++; return true; }
                if (c < ' ') return false;
                if (c == '\\')
                {
                    char e = At(s, i + 1);
                    if (e == 'u')
                    {
                        for (int k = 2; k < 6; k++)
                        {
                            if (Uri.IsHexDigit(At(s, i + k)) == false) return false;
                        }
                        i += 6;
                        continue;
                    }
                    if (e == '\0' || "\"\\/bfnrt".IndexOf(e) < 0) return false;
                    i += 2;
                    continue;
                }
                i++;
            }
            return false;
        }

        private static bool StrictNumber(string s, ref int i)
        {
            if (At(s, i) == '-') i++;
            if (At(s, i) == '0') i++;
            else if (At(s, i) >= '1' && At(s, i) <= '9') { while (IsDigit(At(s, i))) i++; }
            else return false;
            if (At(s, i) == '.')
            {
                i++;
                if (!IsDigit(At(s, i))) return false;
                while (IsDigit(At(s, i))) i++;
            }
            if (At(s, i) == 'e' || At(s, i) == 'E')
            {
                i++;
                if (At(s, i) == '+' || At(s, i) == '-') i++;
                if (!IsDigit(At(s, i))) return false;
                while (IsDigit(At(s, i))) i++;
            }
            return true;
        }

        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, 0);
            return sb.ToString();
        }

        private static void Write(StringBuilder sb, object value, int depth)
        {
            if (value == null) { sb.Append("null"); return; }
            string s = value as string;
            if (s != null) { WriteString(sb, s); return; }
            if (value is bool) { sb.Append((bool)value ? "true" : "false"); return; }
            if (value is int || value is long || value is short || value is byte || value is sbyte
                || value is uint || value is ulong || value is ushort)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }
            if (value is decimal) { sb.Append(((decimal)value).ToString(CultureInfo.InvariantCulture)); return; }
            if (value is double || value is float)
            {
                double d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (double.IsNaN(d) || double.IsInfinity(d)) throw new ArgumentException("JSON cannot represent NaN or Infinity");
                sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                return;
            }
            var dict = value as IDictionary<string, object>;
            if (dict != null) { WriteObject(sb, dict, depth); return; }
            var list = value as IEnumerable;
            if (list != null) { WriteArray(sb, list, depth); return; }
            throw new ArgumentException("Unsupported JSON value type: " + value.GetType().FullName);
        }

        private static void WriteObject(StringBuilder sb, IDictionary<string, object> dict, int depth)
        {
            if (dict.Count == 0) { sb.Append("{}"); return; }
            sb.Append("{\n");
            int i = 0;
            foreach (KeyValuePair<string, object> pair in dict)
            {
                Indent(sb, depth + 1);
                WriteString(sb, pair.Key);
                sb.Append(": ");
                Write(sb, pair.Value, depth + 1);
                if (++i < dict.Count) sb.Append(',');
                sb.Append('\n');
            }
            Indent(sb, depth);
            sb.Append('}');
        }

        private static void WriteArray(StringBuilder sb, IEnumerable list, int depth)
        {
            var items = new List<object>();
            foreach (object item in list) items.Add(item);
            if (items.Count == 0) { sb.Append("[]"); return; }
            sb.Append("[\n");
            for (int i = 0; i < items.Count; i++)
            {
                Indent(sb, depth + 1);
                Write(sb, items[i], depth + 1);
                if (i < items.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
            Indent(sb, depth);
            sb.Append(']');
        }

        private static void Indent(StringBuilder sb, int depth)
        {
            sb.Append(' ', depth * 2);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                // 짝 없는 서로게이트는 UTF-8로 쓸 수 없어(U+FFFD로 바뀜) JSON.stringify처럼 \uXXXX로 쓴다(전체 검토 A2).
                // 짝이 맞는 서로게이트(이모지 등)는 그대로 쓴다.
                if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                {
                    sb.Append(c).Append(s[i + 1]);
                    i++;
                    continue;
                }
                if (char.IsSurrogate(c))
                {
                    sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    continue;
                }
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
