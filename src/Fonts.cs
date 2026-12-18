using System;
using System.Collections.Generic;
using System.Drawing;

namespace UsageBar
{
    // 설계서 11.1 글꼴. Windows 기본 글꼴만 쓴다: 숫자는 Consolas, 한글이 든 글자는 맑은 고딕,
    // 한글 없는 라벨은 Segoe UI Variable(없으면 Segoe UI).
    public enum FontRole { Mono, Korean, Latin }

    public sealed class TextRun
    {
        public readonly string Text;
        public readonly bool IsHangul;

        public TextRun(string text, bool isHangul)
        {
            Text = text;
            IsHangul = isHangul;
        }
    }

    public sealed class FontSet
    {
        private const string Mono = "Consolas";
        private const string Korean = "Malgun Gothic";

        // GUI 그리기 코드가 쓴다. 처음 쓸 때 만든다(브리지 경로에서는 쓰지 않는다, 4.3).
        private static FontSet current;

        public static FontSet Current
        {
            get
            {
                if (current == null) current = new FontSet(IsInstalled);
                return current;
            }
        }

        private readonly string latinRegular;
        private readonly string latinSemibold;
        private readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.Ordinal);

        // installed: 글꼴 이름이 설치돼 있는지(테스트에서 Windows 10을 흉내 내려고 바꿔 넣는다).
        public FontSet(Func<string, bool> installed)
        {
            // Segoe UI Variable은 굵기 500이 없어 600 미만은 보통이다. GDI+ 이름은 31자에서 잘린다(11.1).
            latinRegular = installed("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
            latinSemibold = installed("Segoe UI Variable Text Semibold") ? "Segoe UI Variable Text Semibold" : "Segoe UI Semibold";
        }

        public static bool IsInstalled(string familyName)
        {
            try
            {
                using (new FontFamily(familyName)) return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public string FamilyName(FontRole role, int weight)
        {
            switch (role)
            {
                case FontRole.Mono: return Mono;
                case FontRole.Korean: return Korean;
                default: return weight >= 600 ? latinSemibold : latinRegular;
            }
        }

        // Consolas·맑은 고딕은 굵기별 패밀리가 없어 600 이상을 Bold(설치된 굵은 글꼴, 700)로 그린다.
        // Latin은 굵기가 패밀리 이름에 들어 있어 Bold를 쓰지 않는다.
        public static bool UsesBold(FontRole role, int weight)
        {
            return role != FontRole.Latin && weight >= 600;
        }

        // 호출한 쪽이 Dispose한다. px는 100% 배율 픽셀에 배율을 곱한 값이다.
        public Font Create(FontRole role, float px, int weight)
        {
            FontFamily family = Family(FamilyName(role, weight), role == FontRole.Mono);
            return new Font(family, px, UsesBold(role, weight) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        // 숫자와 한글이 섞인 글자(예: "12/18(금) 09:00")를 묶음별로 나눈다.
        // Consolas·Segoe UI Variable에는 한글이 없으므로 한글 묶음만 맑은 고딕으로 그린다.
        public static List<TextRun> SplitRuns(string text)
        {
            var runs = new List<TextRun>();
            if (string.IsNullOrEmpty(text)) return runs;
            int start = 0;
            bool hangul = IsHangul(text[0]);
            for (int i = 1; i <= text.Length; i++)
            {
                if (i == text.Length || IsHangul(text[i]) != hangul)
                {
                    runs.Add(new TextRun(text.Substring(start, i - start), hangul));
                    if (i < text.Length)
                    {
                        start = i;
                        hangul = IsHangul(text[i]);
                    }
                }
            }
            return runs;
        }

        public static bool ContainsHangul(string text)
        {
            if (text == null) return false;
            foreach (char c in text)
            {
                if (IsHangul(c)) return true;
            }
            return false;
        }

        private static bool IsHangul(char c)
        {
            return (c >= '가' && c <= '힣')   // 완성형 음절
                || (c >= 'ᄀ' && c <= 'ᇿ')   // 자모
                || (c >= '㄰' && c <= '㆏')   // 호환 자모
                || (c >= 'ꥠ' && c <= '꥿')   // 자모 확장 A
                || (c >= 'ힰ' && c <= '퟿');  // 자모 확장 B
        }

        private FontFamily Family(string name, bool monospace)
        {
            FontFamily family;
            if (!families.TryGetValue(name, out family))
            {
                family = Resolve(name, monospace);
                families[name] = family;
            }
            return family;
        }

        // 없는 이름이면(예: 글꼴을 지운 PC) 숫자는 GDI+ 기본 고정폭(Courier New), 나머지는 기본 산세리프로 그린다(11.1).
        // 기록하지 않는다(오류가 아니라 그 PC의 환경이다).
        internal static FontFamily Resolve(string name, bool monospace)
        {
            try
            {
                return new FontFamily(name);
            }
            catch (ArgumentException)
            {
                return monospace ? FontFamily.GenericMonospace : FontFamily.GenericSansSerif;
            }
        }
    }
}
