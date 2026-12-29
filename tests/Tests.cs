using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace UsageBar.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    public sealed class AssertFailedException : Exception
    {
        public AssertFailedException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new AssertFailedException(message);
        }

        public static void False(bool condition, string message)
        {
            if (condition) throw new AssertFailedException(message);
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new AssertFailedException(message + "\n  expected: " + Show(expected) + "\n  actual:   " + Show(actual));
        }

        public static void Null(object value, string message)
        {
            if (value != null) throw new AssertFailedException(message + "\n  expected null, actual: " + Show(value));
        }

        public static void NotNull(object value, string message)
        {
            if (value == null) throw new AssertFailedException(message + "\n  expected a value, actual: null");
        }

        public static void BytesEqual(byte[] expected, byte[] actual, string message)
        {
            if (expected.Length != actual.Length)
                throw new AssertFailedException(message + "\n  length expected " + expected.Length + ", actual " + actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                if (expected[i] != actual[i]) throw new AssertFailedException(message + "\n  first difference at byte " + i);
            }
        }

        public static T Throws<T>(Action action, string message) where T : Exception
        {
            try
            {
                action();
            }
            catch (T ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new AssertFailedException(message + "\n  expected " + typeof(T).Name + ", actual " + ex.GetType().Name);
            }
            throw new AssertFailedException(message + "\n  expected " + typeof(T).Name + ", nothing thrown");
        }

        private static string Show(object value)
        {
            if (value == null) return "null";
            string s = value as string;
            if (s != null) return "\"" + s.Replace("\r", "\\r").Replace("\n", "\\n") + "\"";
            return value.ToString();
        }
    }

    // 테스트마다 쓰는 빈 임시 폴더. 이름에 한글·공백을 넣어 한글·공백 경로(13장 8)도 늘 함께 확인한다.
    public sealed class TestDir : IDisposable
    {
        public readonly string Dir;

        public TestDir()
        {
            Dir = Path.Combine(Path.GetTempPath(), "usagebar-tests", "테스트 " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Dir);
        }

        public string PathOf(string name)
        {
            return Path.Combine(Dir, name);
        }

        public void Dispose()
        {
            try { Directory.Delete(Dir, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // 폴더 연결(정션). 관리자 권한 없이 만들 수 있다.
    public static class TestLinks
    {
        public static void Junction(string link, string target)
        {
            var start = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"");
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardOutput = true;
            using (var process = System.Diagnostics.Process.Start(start))
            {
                process.StandardOutput.ReadToEnd();
                process.WaitForExit();
            }
            Assert.True(Directory.Exists(link), "junction made: " + link);
        }
    }

    public static class Text
    {
        // 줄바꿈을 늘 \n으로 만든다. 소스 파일의 줄바꿈이 CRLF로 바뀌어도 기대값이 흔들리지 않게 한다.
        public static string Lines(params string[] lines)
        {
            return string.Join("\n", lines);
        }
    }

    public static class TestRunner
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            // 테스트가 실제 %LOCALAPPDATA%\UsageBar\error.log에 쓰지 않게 한다.
            ErrorLog.PathOverride = Path.Combine(Path.GetTempPath(), "usagebar-tests", "error.log");
            string filter = args.Length > 0 ? args[0] : null;
            // [Test]가 붙은 메서드를 접근 수준과 상관없이 모두 모은다. public static void 매개변수 없음이 아니면 실패로 센다.
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            List<MethodInfo> tests = typeof(TestRunner).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(all))
                .Where(m => m.GetCustomAttributes(typeof(TestAttribute), false).Length > 0)
                .OrderBy(m => m.DeclaringType.Name, StringComparer.Ordinal)
                .ThenBy(m => m.Name, StringComparer.Ordinal)
                .ToList();
            int run = 0;
            int failed = 0;
            foreach (MethodInfo test in tests)
            {
                string name = test.DeclaringType.Name + "." + test.Name;
                if (filter != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                run++;
                if (!test.IsPublic || !test.IsStatic || test.ReturnType != typeof(void) || test.GetParameters().Length > 0 || test.ContainsGenericParameters)
                {
                    failed++;
                    Console.WriteLine("FAIL " + name + ": invalid test signature (must be public static void with no parameters)");
                    continue;
                }
                try
                {
                    test.Invoke(null, null);
                    Console.WriteLine("PASS " + name);
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Exception inner = ex.InnerException ?? ex;
                    Console.WriteLine("FAIL " + name + ": " + inner.GetType().Name + ": " + inner.Message);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine("FAIL " + name + ": " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            Console.WriteLine(run + " run, " + failed + " failed");
            return failed == 0 && run > 0 ? 0 : 1;
        }
    }
}
