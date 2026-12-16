# 2단계: 핵심 로직·statusline 브리지·연결

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`. 1단계(V1~V5)가 끝난 뒤 시작한다. 작업 항목마다 CLAUDE.md 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** 화면 없이 테스트할 수 있는 부분을 모두 만든다: 빌드 골격, 경로·JSON·오류 로그, usage.json 병합 저장, 표기 문자열, statusline 브리지(`--tee`, `--statusline`), config.json, settings.json 연결·해제, Git Bash 확인, 자동 실행.

**방식:** 테스트를 먼저 쓴다. 테스트 작성 → 빌드가 실패하는지 확인(아직 없는 형식 때문에 `CS0246` 등) → 구현 → `dist/tests.exe`로 통과 확인.

**공통 명령 (Git Bash, 레포 루트):**
- 빌드: `cmd //c .\\build.cmd` → 마지막 줄 `[build] ok`. `CVT1108`(임시 파일을 쓸 수 없음)이나 `CS1583`(임시 `.TMP`가 올바른 Win32 리소스 파일이 아님)으로 실패하면 한 번 더 실행한다(계획 검증 중 각각 한 번 나왔고 다시 실행하자 통과했다. 백신이 임시 파일을 잡는 것으로 추정).
- 전체 테스트: `dist/tests.exe` → 마지막 줄 `N run, 0 failed`
- 일부 테스트: `dist/tests.exe UsageData`(클래스·메서드 이름 일부로 거른다)

**표시:** `(결정 n)`은 계획 작성 중 나와 2026-12-14 Nas가 정한 n번째 사항(전체 계획 "확인 대기" 참고)을 따른 부분이다.

**계획 검증:** 이 문서의 `build.cmd`·`app.manifest`와 C# 코드를 2026-12-14 계획 작성 때 레포 밖 임시 폴더에 그대로 옮겨 빌드했고, C9까지의 테스트 83개가 모두 통과했다(Windows 11 23H2, 한국어). V3 결정으로 C8 테스트가 하나 늘어 2026-12-15에 다시 확인했고 84개가 모두 통과했다. C3 검토로 테스트가 둘, C5 검토로 셋, C6 검토로 하나, C7 검토로 넷 늘어 지금은 94개다. 구현할 때는 단계마다 다시 실행해 확인한다.

**작업 항목 공통 마지막 두 단계** (각 작업 항목의 끝에 "검토", "마무리"로 적었다)
- **검토:** reviewer → review-checker 순서로 부른다. 넘길 것: 작업 항목 번호, 이 문서 경로, 바뀐 파일, `cmd //c .\\build.cmd`와 `dist/tests.exe` 출력. Nas에게 보고하고 Nas가 정한 수정만 반영한 뒤 빌드·테스트를 다시 돌린다.
- **마무리:** 이 문서의 단계와 전체 계획의 작업 항목을 체크하고 커밋 메시지를 준다(꼬리 줄 없음).

---

## C1. 빌드 골격·테스트 러너

**Files:**
- Create: `build.cmd`, `app.manifest`, `src/Program.cs`, `tests/Tests.cs`, `tests/SmokeTests.cs`, `.gitattributes`

**Interfaces (Produces):**
- `UsageBar.Tests.TestAttribute` — `[Test]`를 붙인 `public static void` 메서드를 러너가 실행한다 다른 형식(비공개, 인스턴스, 매개변수 있음 등)에 붙은 `[Test]`는 실행하지 않고 실패로 센다.
- `Assert.True/False/Equal<T>/Null/NotNull/BytesEqual/Throws<T>(…, string message)`
- `TestDir : IDisposable` — `.Dir`(한글·공백이 든 임시 폴더), `.PathOf(string name)`
- `Text.Lines(params string[])` — `\n`으로 이은 문자열
- `dist\tests.exe [filter]` — 실패가 있거나 실행한 테스트가 0개면 종료 코드 1

- [x] **Step 1: `build.cmd` 만들기** (설계서 11.1. 배치 파일에는 한글을 쓰지 않는다 — 한국어 Windows의 cmd는 배치 파일을 CP949로 읽어 UTF-8 한글 줄이 다음 줄을 삼킬 수 있다)

```bat
@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo [build] csc.exe not found: %CSC%
  exit /b 1
)
if not exist dist mkdir dist
rem Design spec 11.1 (icon is optional until spec section 16 item 5 is decided).
set "COMMON=/nologo /utf8output /codepage:65001 /optimize+ /lib:%FW%\WPF /r:System.Web.Extensions.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll"
set "ICON="
if exist assets\app.ico set "ICON=/win32icon:assets\app.ico"

"%CSC%" %COMMON% /target:winexe /win32manifest:app.manifest %ICON% /out:dist\UsageBar.exe src\*.cs
if errorlevel 1 exit /b 1

(for %%f in (src\*.cs) do if /i not "%%~nxf"=="Program.cs" echo "%%f") > dist\tests.rsp
(for %%f in (tests\*.cs) do echo "%%f") >> dist\tests.rsp
"%CSC%" %COMMON% /target:exe /win32manifest:app.manifest /out:dist\tests.exe @dist\tests.rsp
if errorlevel 1 exit /b 1
echo [build] ok
```

- [x] **Step 2: `app.manifest` 만들기** (supportedOS Windows 8 이상은 자식 레이어드 창의 필수 조건, PerMonitorV2, 공용 컨트롤 v6)

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="1.0.0.0" name="UsageBar"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="asInvoker" uiAccess="false"/>
      </requestedPrivileges>
    </security>
  </trustInfo>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{4a2f28e3-53b9-4441-ba9c-d69d4a4a6e38}"/>
      <supportedOS Id="{1f676c76-80e1-4239-95bb-83d0f6d0da78}"/>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/>
    </application>
  </compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
  <dependency>
    <dependentAssembly>
      <assemblyIdentity type="win32" name="Microsoft.Windows.Common-Controls" version="6.0.0.0" processorArchitecture="*" publicKeyToken="6595b64144ccf1df" language="*"/>
    </dependentAssembly>
  </dependency>
</assembly>
```

- [x] **Step 3: `src/Program.cs` 뼈대 만들기**

```csharp
using System;

namespace UsageBar
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // 브리지(--tee, --statusline)는 C5, 작업표시줄 표시는 T6에서 채운다.
            return 0;
        }
    }
}
```

- [x] **Step 4: `tests/Tests.cs` 만들기**

```csharp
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
```

- [x] **Step 5: `tests/SmokeTests.cs` 만들기**

```csharp
using System.IO;

namespace UsageBar.Tests
{
    public static class SmokeTests
    {
        [Test]
        public static void RunnerWorks()
        {
            Assert.Equal(2, 1 + 1, "runner sanity");
        }

        [Test]
        public static void KoreanAndSpacePathWorks()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("설정 파일.json");
                File.WriteAllText(path, "{}");
                Assert.True(File.Exists(path), "file in a Korean/space path");
            }
        }
    }
}
```

- [x] **Step 5-1: `.gitattributes` 만들기** (검토 뒤 Nas 결정, 2026-12-15. GitHub ZIP이나 줄바꿈 자동 변환이 꺼진 PC에서 받아도 `.cmd`는 CRLF, `.sh`는 LF로 꺼내지게)

```
*.cmd text eol=crlf
*.sh text eol=lf
```

- [x] **Step 6: 빌드·실행**

Run: `cmd //c .\\build.cmd && dist/tests.exe`
Expected: `[build] ok`, `PASS SmokeTests.KoreanAndSpacePathWorks`, `PASS SmokeTests.RunnerWorks`, `2 run, 0 failed`.

- [x] **Step 7: 러너의 실패 경로 확인**

Run: `dist/tests.exe NoSuchTest; echo "exit=$?"`
Expected: `0 run, 0 failed`, `exit=1`.

Run: `dist/UsageBar.exe; echo "exit=$?"`
Expected: 창 없이 바로 `exit=0`.

- [x] **Step 8: 검토** (공통)
- [x] **Step 9: 마무리** — 커밋 메시지 예:

```
chore: 빌드 스크립트와 테스트 러너 추가

- build.cmd: 내장 csc.exe로 dist\UsageBar.exe, dist\tests.exe 빌드
- app.manifest: supportedOS, PerMonitorV2, 공용 컨트롤 v6
- tests/Tests.cs: [Test] 러너, Assert, 한글·공백 임시 폴더 도우미
```

---

## C2. 경로·JSON 출력기·오류 로그

**Files:**
- Create: `src/AppPaths.cs`, `src/Json.cs`, `src/ErrorLog.cs`, `tests/AppPathsTests.cs`, `tests/JsonTests.cs`, `tests/ErrorLogTests.cs`
- Modify: `tests/Tests.cs` (러너 시작 때 ErrorLog 경로를 임시 폴더로)

**Interfaces (Produces):**
- `AppPaths.DataDir/UsagePath/ConfigPath/BackupsDir/ErrorLogPath/ExePath` (string)
- `AppPaths.ClaudeConfigDir(Func<string, string> getEnv)` → string, `AppPaths.ClaudeSettingsPath()` → string (값에 경로로 쓸 수 없는 글자, 예: 따옴표가 있으면 `ArgumentException`·`NotSupportedException`을 던진다. 호출부(T 단계의 시작 감지·연결 메뉴)가 잡아 안내한다)
- `SharedFile.ReadAllText(string path)` → string(BOM 제거), `SharedFile.ReadAllTextOrNull(string path)` → 파일이 없으면 null
- `SharedFile.WriteAtomic(string path, string text, string tmpPath)` — BOM 없는 UTF-8로 임시 파일에 쓰고 교체
- `Json.Serialize(object value)` → string(2칸, 넣은 순서, 끝 줄바꿈 없음), `Json.Parse(string text)` → object(`JavaScriptSerializer.DeserializeObject`), `Json.IsStrict(string text)` → bool(RFC 8259 엄격 문법인지만 검사)
- `ErrorLog.PathOverride`(string, 테스트용), `ErrorLog.Write(string where, Exception ex)`, `ErrorLog.Note(string where, string note)`, `ErrorLog.Append(string path, string where, string what, long maxBytes, DateTime now)`

- [x] **Step 1: 테스트 작성 — `tests/AppPathsTests.cs`**

```csharp
using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class AppPathsTests
    {
        private static Func<string, string> Env(string configDir)
        {
            return name => name == "CLAUDE_CONFIG_DIR" ? configDir : name == "USERPROFILE" ? @"C:\Users\nas" : null;
        }

        [Test]
        public static void ClaudeConfigDirUsesEnvironmentVariable()
        {
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env(@"D:\cfg\claude")), "env var");
            Assert.Equal(@"D:\cfg\claude", AppPaths.ClaudeConfigDir(Env("D:/cfg/claude")), "forward slashes normalized");
        }

        [Test]
        public static void ClaudeConfigDirFallsBackToUserProfile()
        {
            Assert.Equal(@"C:\Users\nas\.claude", AppPaths.ClaudeConfigDir(Env(null)), "unset");
            Assert.Equal(@"C:\Users\nas\.claude", AppPaths.ClaudeConfigDir(Env("  ")), "blank");
        }

        [Test]
        public static void SharedFileStripsBomAndReturnsNullWhenMissing()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("bom.json");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                Assert.Equal("{}", SharedFile.ReadAllText(path), "BOM removed");
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    Assert.Equal("{}", SharedFile.ReadAllText(path), "readable while another process holds it open for writing");
                }
                Assert.Null(SharedFile.ReadAllTextOrNull(dir.PathOf("none.json")), "missing file");
            }
        }

        [Test]
        public static void WriteAtomicReplacesWithoutBomAndLeavesNoTemp()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("a.json");
                File.WriteAllText(path, "old");
                SharedFile.WriteAtomic(path, "{\"새\": 1}\n", path + ".tmp");
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "no BOM");
                Assert.Equal("{\"새\": 1}\n", SharedFile.ReadAllText(path), "content");
                Assert.False(File.Exists(path + ".tmp"), "no temp left");
                SharedFile.WriteAtomic(dir.PathOf("new.json"), "{}", dir.PathOf("new.json.tmp"));
                Assert.Equal("{}", File.ReadAllText(dir.PathOf("new.json")), "first write moves into place");
            }
        }
    }
}
```

- [x] **Step 2: 테스트 작성 — `tests/JsonTests.cs`**

```csharp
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
```

- [x] **Step 3: 테스트 작성 — `tests/ErrorLogTests.cs`**

```csharp
using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class ErrorLogTests
    {
        [Test]
        public static void WritesTypeAndWhereButNeverMessage()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    ErrorLog.Write("Bridge.Parse", new ArgumentException("SECRET {\"cwd\":\"C:/작업\"}"));
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[Bridge.Parse] System.ArgumentException (0x80070057)"), "type, where, HResult: " + log);
                    Assert.False(log.Contains("SECRET"), "no message");
                    Assert.False(log.Contains("작업"), "no input text");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void RenamesToDotOneWhenOverLimit()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("error.log");
                File.WriteAllText(dir.PathOf("error.log.1"), "older");
                File.WriteAllText(path, new string('x', 300));
                ErrorLog.Append(path, "Test", "note", 100, new DateTime(2026, 12, 14, 9, 0, 0));
                Assert.Equal(300L, new FileInfo(dir.PathOf("error.log.1")).Length, "old log kept as .1, older .1 replaced");
                Assert.Equal("2026-12-14 09:00:00 [Test] note\r\n", File.ReadAllText(path), "new log starts fresh");
            }
        }

        [Test]
        public static void NeverThrowsWhenItCannotWrite()
        {
            using (var dir = new TestDir())
            {
                File.WriteAllText(dir.PathOf("blocker"), "a file, not a folder");
                ErrorLog.Append(Path.Combine(dir.PathOf("blocker"), "error.log"), "Test", "note", 100, DateTime.Now);
            }
        }
    }
}
```

- [x] **Step 4: 실패 확인** — `cmd //c .\\build.cmd` → `AppPaths`, `SharedFile`, `Json`, `ErrorLog`를 찾을 수 없다는 `CS0103`/`CS0246`으로 실패.

- [x] **Step 5: 구현 — `src/AppPaths.cs`**

```csharp
using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace UsageBar
{
    // 설계서 3장 파일 위치
    public static class AppPaths
    {
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UsageBar"); }
        }

        public static string UsagePath { get { return Path.Combine(DataDir, "usage.json"); } }
        public static string ConfigPath { get { return Path.Combine(DataDir, "config.json"); } }
        public static string BackupsDir { get { return Path.Combine(DataDir, "backups"); } }
        public static string ErrorLogPath { get { return Path.Combine(DataDir, "error.log"); } }

        public static string ExePath
        {
            get { return Path.GetFullPath(Assembly.GetEntryAssembly().Location); }
        }

        // 설정 폴더: CLAUDE_CONFIG_DIR, 없으면 %USERPROFILE%\.claude
        public static string ClaudeConfigDir(Func<string, string> getEnv)
        {
            string configured = getEnv("CLAUDE_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured.Trim());
            return Path.Combine(getEnv("USERPROFILE") ?? "", ".claude");
        }

        public static string ClaudeSettingsPath()
        {
            return Path.Combine(ClaudeConfigDir(Environment.GetEnvironmentVariable), "settings.json");
        }
    }

    // 다른 프로세스가 쓰는 중이어도 읽을 수 있게 공유 모드로 연다. 쓰기는 임시 파일에 쓴 뒤 교체한다.
    public static class SharedFile
    {
        public static string ReadAllText(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false), true))
            {
                return reader.ReadToEnd();
            }
        }

        public static string ReadAllTextOrNull(string path)
        {
            return File.Exists(path) ? ReadAllText(path) : null;
        }

        public static void WriteAtomic(string path, string text, string tmpPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                File.WriteAllBytes(tmpPath, new UTF8Encoding(false).GetBytes(text));
                if (File.Exists(path)) File.Replace(tmpPath, path, null);
                else File.Move(tmpPath, path);
            }
            finally
            {
                try
                {
                    if (File.Exists(tmpPath)) File.Delete(tmpPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
```

- [x] **Step 6: 구현 — `src/Json.cs`**

```csharp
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
            foreach (char c in s)
            {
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
```

- [x] **Step 7: 구현 — `src/ErrorLog.cs`**

```csharp
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace UsageBar
{
    // 설계서 2장 3, 4.3: 예외 종류와 발생 위치만 쓴다. 예외 메시지에는 입력 원문이 들어갈 수 있어 쓰지 않는다.
    public static class ErrorLog
    {
        public const long MaxBytes = 256 * 1024;

        // 테스트가 실제 %LOCALAPPDATA%에 쓰지 않도록 바꿀 수 있게 둔다. null이면 기본 경로.
        public static string PathOverride;

        public static string LogPath
        {
            get { return PathOverride ?? AppPaths.ErrorLogPath; }
        }

        public static void Write(string where, Exception ex)
        {
            string what = ex == null
                ? "-"
                : ex.GetType().FullName + " (0x" + ex.HResult.ToString("X8", CultureInfo.InvariantCulture) + ")";
            Append(LogPath, where, what, MaxBytes, DateTime.Now);
        }

        // note에는 프로그램이 정한 고정 문구만 넣는다(사용자 입력·파일 내용 금지).
        public static void Note(string where, string note)
        {
            Append(LogPath, where, note, MaxBytes, DateTime.Now);
        }

        public static void Append(string path, string where, string what, long maxBytes, DateTime now)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var info = new FileInfo(path);
                if (info.Exists && info.Length > maxBytes)
                {
                    // 여러 프로세스가 동시에 넘기면 방금 넘긴 .1이 지워질 수 있다. 진단 로그뿐이라 잠금 없이 받아들인다(4.3).
                    string old = path + ".1";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(path, old);
                }
                string line = now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " [" + where + "] " + what + "\r\n";
                byte[] bytes = new UTF8Encoding(false).GetBytes(line);
                using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
            catch (Exception)
            {
                // 4.3: 로그 쓰기 실패는 무시한다(여러 프로세스가 동시에 쓴다).
            }
        }
    }
}
```

- [x] **Step 8: `tests/Tests.cs` 고치기** — `TestRunner.Main`의 첫 줄(`Console.OutputEncoding = …`) 다음에 넣는다:

```csharp
            // 테스트가 실제 %LOCALAPPDATA%\UsageBar\error.log에 쓰지 않게 한다.
            ErrorLog.PathOverride = Path.Combine(Path.GetTempPath(), "usagebar-tests", "error.log");
```

- [x] **Step 9: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `13 run, 0 failed`.
- [x] **Step 10: 검토** (공통). 검토 초점: settings.json을 읽고 다시 쓸 때 형식이 보존되는지(5.1 6), 로그에 입력 원문이 남을 길이 없는지(2장 3).
- [x] **Step 11: 마무리** — 커밋 메시지 예:

```
feat: 경로 계산, JSON 출력기, 오류 로그 추가

- AppPaths: 데이터·설정 경로, CLAUDE_CONFIG_DIR 처리, 공유 모드 읽기와 원자적 쓰기
- Json: 2칸 들여쓰기, 키 순서 유지, JSON.stringify와 같은 이스케이프
- ErrorLog: 예외 종류·위치만 기록, 256KB 넘으면 error.log.1로 교체, 쓰기 실패 무시
```

---

## C3. 사용량 데이터·병합 규칙

**시작 조건:** 16장 4번은 V4에서 "허용 오차 없음"으로 결정됨(2026-12-15, 설계서 4.2). 아래 코드 그대로 쓴다.

**Files:**
- Create: `src/UsageData.cs`, `tests/UsageDataTests.cs`

**Interfaces:**
- Consumes: `Json.Parse/Serialize`, `SharedFile.ReadAllTextOrNull/WriteAtomic`, `ErrorLog.Write`
- Produces:
  - `UnixTime.Epoch`, `UnixTime.MaxSeconds`(253402300799, DateTime 한계), `UnixTime.Now()` → long, `UnixTime.FromUtc(DateTime)` → long, `UnixTime.ToUtc(long)` → DateTime
  - `LimitWindow(double usedPercentage, long resetsAt)` — 읽기 전용 필드 `UsedPercentage`, `ResetsAt`
  - `UsageSnapshot` — 필드 `UpdatedAt`(long), `Available`(bool), `FiveHour`, `SevenDay`(LimitWindow, null = 정보 없음), `Clone()`
  - `RateLimitsInput` — 필드 `FiveHour`, `SevenDay`, 속성 `Present`
  - `UsageData.ParseStatusLineInput(string)` → RateLimitsInput, `ParseUsageFile(string)` → UsageSnapshot, `SerializeUsage(UsageSnapshot)` → string, `Merge(UsageSnapshot stored, RateLimitsInput input, long now)` → UsageSnapshot(null = 파일을 건드리지 않음)
  - `LoadStatus { Missing, Ok, Corrupt }`, `LoadResult { Status, Snapshot }`
  - `UsageStore.Load(string path)` → LoadResult(읽기 `IOException`·`UnauthorizedAccessException`은 호출한 쪽으로. Corrupt면 부를 때마다 error.log에 한 줄), `UsageStore.SaveMerged(string path, RateLimitsInput input, long now)` → 화면에 보일 UsageSnapshot(또는 null. IO·권한 오류는 null, 그 밖의 예외는 호출한 쪽으로), `UsageStore.CleanupTempFiles(string dataDir)`

- [x] **Step 1: 테스트 작성 — `tests/UsageDataTests.cs`**

```csharp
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
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `UsageData`, `UsageSnapshot` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/UsageData.cs`**

```csharp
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
            try { return SaveMergedOnce(path, input, now); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Thread.Sleep(50);
            try { return SaveMergedOnce(path, input, now); }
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

        private static UsageSnapshot SaveMergedOnce(string path, RateLimitsInput input, long now)
        {
            LoadResult current = Load(path);
            if (current.Status == LoadStatus.Corrupt && !input.Present) return null;   // 파일이 있으면 건드리지 않는다
            UsageSnapshot stored = current.Status == LoadStatus.Ok ? current.Snapshot : null;
            UsageSnapshot merged = UsageData.Merge(stored, input, now);
            if (merged == null) return stored;
            string tmp = path + "." + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + ".tmp";
            SharedFile.WriteAtomic(path, UsageData.SerializeUsage(merged), tmp);
            return merged;
        }
    }
}
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `36 run, 0 failed`.
- [x] **Step 5: 검토** (공통). 검토 초점: 4.2 병합 표의 다섯 줄이 모두 테스트로 지켜지는지, 무시한 입력이 `updated_at`을 바꾸지 않는지, 저장 실패가 밖으로 새지 않는지.
- [x] **Step 6: 마무리** — 커밋 메시지 예:

```
feat: 사용량 데이터 해석과 병합 저장 추가

- statusline 입력의 rate_limits 해석(형식이 틀린 창은 입력에 없음으로 처리)
- usage.json 스키마 1 읽기·쓰기
- 설계서 4.2 병합 규칙과 프로세스 ID 임시 파일을 쓰는 원자적 저장, 50ms 뒤 1회 재시도
```

---

## C4. 표시 문자열·색 단계

**C3 검토에서 넘어온 것:** `used_percentage`는 상한 없이 들어온다(예: 1e308). 표시 정수로 바꿀 때(`DisplayPercent`) `(int)` 변환 전에 0~100으로 잘라 넘침(음수 표시)을 막는다. 그래서 100을 넘는 값은 글자도 `100%`로 보인다(막대·색 단계도 같은 정수 사용). `resets_at`은 C3에서 `UnixTime.MaxSeconds` 이하만 받으므로 `UnixTime.ToUtc`는 예외를 내지 않는다.

**Files:**
- Create: `src/UsageFormatter.cs`, `src/Localization.cs`, `tests/UsageFormatterTests.cs`

**Interfaces:**
- Consumes: `UsageSnapshot`, `LimitWindow`, `UnixTime`
- Produces:
  - `enum Lang { Ko, En }`, `enum ConnectionState { NotConnected, Connected, PathMismatch }`, `enum WindowStatus { NoData, NotAvailable, Expired, Normal }`, `enum BarLevel { None, Normal, Warn, Danger, Muted }`
  - `WindowView` — 필드 `Label`, `Status`, `PercentText`("81%"·"--"·"N/A"·"0%"), `NumberText`(E용 "81"·"--"·"0"), `Remaining`("1h20m"·"—"·null), `Level`, `BarFraction`(0~1), `MutedText`, 속성 `LineA`
  - `UsageFormatter.DisplayPercent(double)` → int, `LevelFor(int percent, int warn, int danger)` → BarLevel, `Remaining(long resetsAt, long now)` → string, `IsExpired(LimitWindow, long now)` → bool, `IsStale(UsageSnapshot, long now, int staleMinutes)` → bool, `View(string label, UsageSnapshot, LimitWindow, long now, int warn, int danger)` → WindowView, `StatusLineText(UsageSnapshot, long now)` → string, `Tooltip(UsageSnapshot, ConnectionState, long now, Lang, CultureInfo timeCulture, TimeZoneInfo zone)` → string(줄 구분 `\r\n`)
  - `Strings.Ko/En/For(Lang)` — 툴팁 문구, `Localization.Resolve(string configLanguage, CultureInfo uiCulture)` → Lang

- [x] **Step 1: 테스트 작성 — `tests/UsageFormatterTests.cs`**

```csharp
using System;
using System.Globalization;

namespace UsageBar.Tests
{
    public static class UsageFormatterTests
    {
        // 한국 시각 2026-12-14(월) 오후 1:40
        private static readonly long Now = UnixTime.FromUtc(new DateTime(2026, 12, 14, 4, 40, 0, DateTimeKind.Utc));
        private static readonly TimeZoneInfo Kst = TimeZoneInfo.CreateCustomTimeZone("UTC+9", TimeSpan.FromHours(9), "UTC+9", "UTC+9");
        private static readonly CultureInfo KoTime = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnTime = new CultureInfo("en-US", false);

        private static UsageSnapshot Snapshot(double five, long fiveIn, double seven, long sevenIn)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 180;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        [Test]
        public static void DisplayPercentFloors()
        {
            Assert.Equal(79, UsageFormatter.DisplayPercent(79.6), "79.6");
            Assert.Equal(99, UsageFormatter.DisplayPercent(99.9), "99.9");
            Assert.Equal(100, UsageFormatter.DisplayPercent(100), "100");
            Assert.Equal(100, UsageFormatter.DisplayPercent(103.2), "over 100 is clamped");
            Assert.Equal(100, UsageFormatter.DisplayPercent(1e308), "huge value is clamped");
        }

        [Test]
        public static void LevelBoundaries()
        {
            Assert.Equal(BarLevel.Normal, UsageFormatter.LevelFor(UsageFormatter.DisplayPercent(49.9), 50, 80), "49.9");
            Assert.Equal(BarLevel.Warn, UsageFormatter.LevelFor(50, 50, 80), "50");
            Assert.Equal(BarLevel.Warn, UsageFormatter.LevelFor(UsageFormatter.DisplayPercent(79.9), 50, 80), "79.9");
            Assert.Equal(BarLevel.Danger, UsageFormatter.LevelFor(80, 50, 80), "80");
        }

        [Test]
        public static void RemainingBoundaries()
        {
            Assert.Equal("<1m", UsageFormatter.Remaining(Now + 59, Now), "59s");
            Assert.Equal("1m", UsageFormatter.Remaining(Now + 60, Now), "60s");
            Assert.Equal("59m", UsageFormatter.Remaining(Now + 3599, Now), "59m59s");
            Assert.Equal("1h00m", UsageFormatter.Remaining(Now + 3600, Now), "1h");
            Assert.Equal("3h05m", UsageFormatter.Remaining(Now + 3 * 3600 + 5 * 60, Now), "two-digit minutes");
            Assert.Equal("23h59m", UsageFormatter.Remaining(Now + 23 * 3600 + 59 * 60, Now), "23h59m");
            Assert.Equal("1d0h", UsageFormatter.Remaining(Now + 86400, Now), "24h");
            Assert.Equal("5d2h", UsageFormatter.Remaining(Now + 5 * 86400 + 2 * 3600 + 59 * 60, Now), "floor");
            Assert.Equal("—", UsageFormatter.Remaining(Now, Now), "reset time reached");
            Assert.Equal("—", UsageFormatter.Remaining(0, Now), "unknown");
        }

        [Test]
        public static void StaleAfterStaleMinutesOnlyWithValues()   // (결정 3)
        {
            UsageSnapshot s = Snapshot(10, 3600, 10, 86400);
            s.UpdatedAt = Now - 1799;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "29m59s");
            s.UpdatedAt = Now - 1800;
            Assert.True(UsageFormatter.IsStale(s, Now, 30), "30m");
            s.Available = false;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "N/A is never dimmed");
            Assert.False(UsageFormatter.IsStale(null, Now, 30), "no data is never dimmed");
            s.Available = true;
            s.FiveHour = null;
            Assert.True(UsageFormatter.IsStale(s, Now, 30), "one window left still dims");
            s.SevenDay = null;
            Assert.False(UsageFormatter.IsStale(s, Now, 30), "both windows empty is no data");
        }

        [Test]
        public static void ViewsFollowStateTable()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            WindowView five = UsageFormatter.View("5h", s, s.FiveHour, Now, 50, 80);
            Assert.Equal("5h 81% · 1h20m", five.LineA, "normal");
            Assert.Equal(BarLevel.Danger, five.Level, "danger");
            Assert.Equal(0.81, five.BarFraction, "bar");
            Assert.Equal("81", five.NumberText, "E number");
            Assert.False(five.MutedText, "normal text color");

            WindowView noData = UsageFormatter.View("5h", null, null, Now, 50, 80);
            Assert.Equal("5h --", noData.LineA, "no data");
            Assert.Equal("--", noData.NumberText, "no data on E");
            Assert.Equal(BarLevel.None, noData.Level, "no data bar empty");
            Assert.Equal(0.0, noData.BarFraction, "no data bar fraction");
            Assert.False(noData.MutedText, "no data text default color");
            var na = new UsageSnapshot();
            WindowView naView = UsageFormatter.View("5h", na, null, Now, 50, 80);
            Assert.Equal("5h N/A", naView.LineA, "N/A");
            Assert.Equal("--", naView.NumberText, "N/A on E");
            Assert.Equal(BarLevel.None, naView.Level, "N/A bar empty");
            Assert.Equal(0.0, naView.BarFraction, "N/A bar fraction");
            Assert.False(naView.MutedText, "N/A text default color");

            s.FiveHour = new LimitWindow(81.4, Now - 1);
            WindowView expired = UsageFormatter.View("5h", s, s.FiveHour, Now, 50, 80);
            Assert.Equal("5h 0% · —", expired.LineA, "expired");
            Assert.Equal("0", expired.NumberText, "expired on E");
            Assert.True(expired.MutedText, "expired text gray");
            Assert.Equal(0.0, expired.BarFraction, "expired bar empty");
            Assert.Equal(BarLevel.Muted, expired.Level, "expired level gray");

            s.SevenDay = null;
            WindowView oneNull = UsageFormatter.View("7d", s, s.SevenDay, Now, 50, 80);
            Assert.Equal("7d --", oneNull.LineA, "one window null");
            Assert.Equal("--", oneNull.NumberText, "one window null on E");
            Assert.Equal(BarLevel.None, oneNull.Level, "one window null bar empty");
            Assert.Equal(0.0, oneNull.BarFraction, "one window null bar fraction");
        }

        [Test]
        public static void Over100IsClampedInBarAndText()
        {
            UsageSnapshot s = Snapshot(103.2, 3600, 0, 3600);
            WindowView v = UsageFormatter.View("5h", s, s.FiveHour, Now, 50, 80);
            Assert.Equal(1.0, v.BarFraction, "bar clamped");
            Assert.Equal("5h 100% · 1h00m", v.LineA, "text clamped to 100");
            Assert.Equal(BarLevel.Danger, v.Level, "level from clamped value");
        }

        [Test]
        public static void StatusLineTextForEachState()
        {
            Assert.Equal("5h 81% · 7d 59%", UsageFormatter.StatusLineText(Snapshot(81.4, 4800, 59, 90000), Now), "normal");
            Assert.Equal("5h -- · 7d --", UsageFormatter.StatusLineText(null, Now), "no data");
            Assert.Equal("5h N/A · 7d N/A", UsageFormatter.StatusLineText(new UsageSnapshot(), Now), "N/A");
            Assert.Equal("5h 0% · 7d 59%", UsageFormatter.StatusLineText(Snapshot(81.4, -1, 59, 90000), Now), "expired window");
        }

        [Test]
        public static void TooltipKorean()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            string expected =
                "5시간 한도: 81% · 오후 3:00 초기화 (1시간 20분 후)\r\n" +
                "7일 한도:  59% · 12/17(목) 오후 5:40 초기화 (3일 4시간 후)\r\n" +
                "마지막 갱신: 3분 전";
            Assert.Equal(expected, UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "ko");
        }

        [Test]
        public static void TooltipEnglish()
        {
            UsageSnapshot s = Snapshot(81.4, 4800, 59, 3 * 86400 + 4 * 3600);
            string expected =
                "5-hour limit: 81% · resets 3:00 PM (in 1h 20m)\r\n" +
                "7-day limit: 59% · resets Thu 12/17 5:40 PM (in 3d 4h)\r\n" +
                "Last updated: 3 min ago";
            Assert.Equal(expected, UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en");
        }

        [Test]
        public static void TooltipWordingRules()   // (결정 5)
        {
            UsageSnapshot s = Snapshot(10, 30, 10, 2 * 3600);
            s.UpdatedAt = Now - 10;
            string ko = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst);
            Assert.True(ko.Contains("(1분 안에)"), "under a minute: " + ko);
            Assert.True(ko.Contains("(2시간 후)"), "zero minutes omitted: " + ko);
            Assert.True(ko.EndsWith("마지막 갱신: 방금"), "just now: " + ko);
            string en = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst);
            Assert.True(en.Contains("(in <1m)") && en.Contains("(in 2h)") && en.EndsWith("Last updated: just now"), en);

            s = Snapshot(10, 42 * 60, 10, 3 * 86400);
            s.UpdatedAt = Now - 2 * 3600;
            ko = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst);
            Assert.True(ko.Contains("(42분 후)"), "minutes only: " + ko);
            Assert.True(ko.Contains("(3일 후)"), "zero hours omitted: " + ko);
            Assert.True(ko.EndsWith("마지막 갱신: 2시간 전"), "hours ago: " + ko);
            en = UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst);
            Assert.True(en.Contains("(in 42m)") && en.Contains("(in 3d)") && en.EndsWith("Last updated: 2 h ago"), en);

            s.UpdatedAt = Now - 3 * 86400;
            Assert.True(UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst).EndsWith("마지막 갱신: 3일 전"), "days ago ko");
            Assert.True(UsageFormatter.Tooltip(s, ConnectionState.Connected, Now, Lang.En, EnTime, Kst).EndsWith("Last updated: 3 d ago"), "days ago en");
        }

        [Test]
        public static void TooltipStates()
        {
            Assert.Equal("우클릭 → statusline 연결", UsageFormatter.Tooltip(null, ConnectionState.NotConnected, Now, Lang.Ko, KoTime, Kst), "not connected");
            Assert.Equal("연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다", UsageFormatter.Tooltip(null, ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "connected, no data");
            Assert.Equal("구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)", UsageFormatter.Tooltip(new UsageSnapshot(), ConnectionState.Connected, Now, Lang.Ko, KoTime, Kst), "N/A");
            UsageSnapshot s = Snapshot(81.4, -1, 59, 3600);
            s.SevenDay = null;
            string[] lines = UsageFormatter.Tooltip(s, ConnectionState.PathMismatch, Now, Lang.Ko, KoTime, Kst).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Equal("5시간 한도: 초기화됨 (다음 응답 때 갱신)", lines[0], "expired line");
            Assert.Equal("7일 한도:  정보 없음", lines[1], "null line");
            Assert.Equal("다시 연결 필요", lines[3], "path mismatch line");
            Assert.Equal("다시 연결 필요", UsageFormatter.Tooltip(null, ConnectionState.PathMismatch, Now, Lang.Ko, KoTime, Kst), "path mismatch, no data: reconnect only");

            Assert.Equal("Right-click → Connect statusline", UsageFormatter.Tooltip(null, ConnectionState.NotConnected, Now, Lang.En, EnTime, Kst), "en not connected");
            Assert.Equal("Connected — shown after Claude Code gets a response", UsageFormatter.Tooltip(null, ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en connected, no data");
            Assert.Equal("No subscription usage info (not provided for API keys, Bedrock, etc.)", UsageFormatter.Tooltip(new UsageSnapshot(), ConnectionState.Connected, Now, Lang.En, EnTime, Kst), "en N/A");
            Assert.Equal("Reconnect needed", UsageFormatter.Tooltip(null, ConnectionState.PathMismatch, Now, Lang.En, EnTime, Kst), "en path mismatch, no data");
            string[] enLines = UsageFormatter.Tooltip(s, ConnectionState.PathMismatch, Now, Lang.En, EnTime, Kst).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.Equal("5-hour limit: reset (updates on next response)", enLines[0], "en expired line");
            Assert.Equal("7-day limit: no data", enLines[1], "en null line");
            Assert.Equal("Reconnect needed", enLines[3], "en path mismatch line");
        }

        [Test]
        public static void LanguageResolution()
        {
            Assert.Equal(Lang.Ko, Localization.Resolve("auto", new CultureInfo("ko-KR")), "auto ko");
            Assert.Equal(Lang.En, Localization.Resolve("auto", new CultureInfo("en-US")), "auto en");
            Assert.Equal(Lang.En, Localization.Resolve("auto", new CultureInfo("ja-JP")), "auto other");
            Assert.Equal(Lang.Ko, Localization.Resolve("ko", new CultureInfo("en-US")), "forced ko");
            Assert.Equal(Lang.En, Localization.Resolve("en", new CultureInfo("ko-KR")), "forced en");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `UsageFormatter` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/Localization.cs`** (문구는 결정 5대로 확정)

```csharp
using System.Globalization;

namespace UsageBar
{
    // 한/영 문자열. 미니 창 글자(5h, 7d, m·h·d, N/A)는 한/영 공통이라 여기에 두지 않는다(설계서 1장).
    // 메뉴·대화상자 문자열은 T7에서 더한다.
    public sealed class Strings
    {
        public string FiveHourLabel;
        public string SevenDayLabel;
        public string NoData;
        public string ResetDone;
        public string LastUpdatedPrefix;
        public string TipNotConnected;
        public string TipConnectedNoData;
        public string TipNotAvailable;
        public string TipReconnect;

        public static readonly Strings Ko = new Strings
        {
            FiveHourLabel = "5시간 한도:",
            SevenDayLabel = "7일 한도: ",   // 설계서 6.4 예시처럼 5시간 줄과 맞추려고 공백 하나를 더 둔다
            NoData = "정보 없음",
            ResetDone = "초기화됨 (다음 응답 때 갱신)",
            LastUpdatedPrefix = "마지막 갱신: ",
            TipNotConnected = "우클릭 → statusline 연결",
            TipConnectedNoData = "연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다",
            TipNotAvailable = "구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)",
            TipReconnect = "다시 연결 필요"
        };

        public static readonly Strings En = new Strings
        {
            FiveHourLabel = "5-hour limit:",
            SevenDayLabel = "7-day limit:",
            NoData = "no data",
            ResetDone = "reset (updates on next response)",
            LastUpdatedPrefix = "Last updated: ",
            TipNotConnected = "Right-click → Connect statusline",
            TipConnectedNoData = "Connected — shown after Claude Code gets a response",
            TipNotAvailable = "No subscription usage info (not provided for API keys, Bedrock, etc.)",
            TipReconnect = "Reconnect needed"
        };

        public static Strings For(Lang lang)
        {
            return lang == Lang.Ko ? Ko : En;
        }
    }

    public static class Localization
    {
        // config의 language: auto면 OS 표시 언어가 한국어일 때만 한국어(설계서 1장, 9장)
        public static Lang Resolve(string configLanguage, CultureInfo uiCulture)
        {
            if (configLanguage == "ko") return Lang.Ko;
            if (configLanguage == "en") return Lang.En;
            return uiCulture.TwoLetterISOLanguageName == "ko" ? Lang.Ko : Lang.En;
        }
    }
}
```

- [x] **Step 4: 구현 — `src/UsageFormatter.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;

namespace UsageBar
{
    public enum Lang { Ko, En }

    public enum ConnectionState { NotConnected, Connected, PathMismatch }

    public enum WindowStatus { NoData, NotAvailable, Expired, Normal }

    // 막대·글자 색 단계. None은 막대를 비운다. 실제 색 값은 그리기(T1)에서 6.3 표로 정한다.
    public enum BarLevel { None, Normal, Warn, Danger, Muted }

    // 미니 창 한 줄(B·E는 한 묶음)에 그릴 값. 설계서 8장 상태표를 옮긴 것이다.
    public sealed class WindowView
    {
        public string Label;
        public WindowStatus Status;
        public string PercentText;
        public string NumberText;
        public string Remaining;
        public BarLevel Level;
        public double BarFraction;
        public bool MutedText;

        public string LineA
        {
            get { return Remaining == null ? Label + " " + PercentText : Label + " " + PercentText + " · " + Remaining; }
        }
    }

    // 브리지(--statusline)에서도 쓰므로 WinForms·Drawing 형식을 쓰지 않는다(4.3).
    public static class UsageFormatter
    {
        private static readonly CultureInfo KoNames = new CultureInfo("ko-KR", false);
        private static readonly CultureInfo EnNames = new CultureInfo("en-US", false);

        // 6.3: 표시 사용률은 내림한 정수(실제로 다 썼을 때만 100%)
        public static int DisplayPercent(double used)
        {
            // 상한 없이 들어오는 값(예: 1e308)이 int로 넘쳐 음수가 되지 않게 0~100으로 자른다(C3 검토).
            if (double.IsNaN(used) || used <= 0) return 0;
            if (used >= 100) return 100;
            return (int)Math.Floor(used);
        }

        public static BarLevel LevelFor(int percent, int warn, int danger)
        {
            if (percent >= danger) return BarLevel.Danger;
            if (percent >= warn) return BarLevel.Warn;
            return BarLevel.Normal;
        }

        // 6.2: 모든 단위 내림
        public static string Remaining(long resetsAt, long now)
        {
            long seconds = resetsAt - now;
            if (resetsAt <= 0 || seconds <= 0) return "—";
            if (seconds < 60) return "<1m";
            if (seconds < 3600) return (seconds / 60).ToString(CultureInfo.InvariantCulture) + "m";
            if (seconds < 86400)
                return (seconds / 3600).ToString(CultureInfo.InvariantCulture) + "h"
                    + (seconds % 3600 / 60).ToString("00", CultureInfo.InvariantCulture) + "m";
            return (seconds / 86400).ToString(CultureInfo.InvariantCulture) + "d"
                + (seconds % 86400 / 3600).ToString(CultureInfo.InvariantCulture) + "h";
        }

        public static bool IsExpired(LimitWindow window, long now)
        {
            return window != null && window.ResetsAt <= now;
        }

        // 8장: 사용량 값이 있을 때만 흐리게 한다(결정 3). 두 창이 모두 비면 값 없음이다(손으로 고친 파일).
        public static bool IsStale(UsageSnapshot snapshot, long now, int staleMinutes)
        {
            return snapshot != null && snapshot.Available
                && (snapshot.FiveHour != null || snapshot.SevenDay != null)
                && now - snapshot.UpdatedAt >= (long)staleMinutes * 60;
        }

        public static WindowView View(string label, UsageSnapshot snapshot, LimitWindow window, long now, int warn, int danger)
        {
            var view = new WindowView();
            view.Label = label;
            if (snapshot != null && !snapshot.Available)
            {
                view.Status = WindowStatus.NotAvailable;
                view.PercentText = "N/A";
                view.NumberText = "--";
                return view;
            }
            if (snapshot == null || window == null)
            {
                view.Status = WindowStatus.NoData;
                view.PercentText = "--";
                view.NumberText = "--";
                return view;
            }
            if (IsExpired(window, now))
            {
                view.Status = WindowStatus.Expired;
                view.PercentText = "0%";
                view.NumberText = "0";
                view.Remaining = "—";
                view.Level = BarLevel.Muted;
                view.MutedText = true;
                return view;
            }
            int percent = DisplayPercent(window.UsedPercentage);
            view.Status = WindowStatus.Normal;
            view.PercentText = percent.ToString(CultureInfo.InvariantCulture) + "%";
            view.NumberText = percent.ToString(CultureInfo.InvariantCulture);
            view.Remaining = Remaining(window.ResetsAt, now);
            view.Level = LevelFor(percent, warn, danger);
            view.BarFraction = Math.Max(0, Math.Min(100, percent)) / 100.0;
            return view;
        }

        // 8장 --statusline 출력. 글자만 쓰므로 단계 경계값은 결과에 영향이 없다.
        public static string StatusLineText(UsageSnapshot snapshot, long now)
        {
            WindowView five = View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, 50, 80);
            WindowView seven = View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, 50, 80);
            return "5h " + five.PercentText + " · 7d " + seven.PercentText;
        }

        // 6.4 툴팁과 8장 상태별 문구
        public static string Tooltip(UsageSnapshot snapshot, ConnectionState connection, long now, Lang lang, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            Strings t = Strings.For(lang);
            var lines = new List<string>();
            // 경로 불일치면 응답을 받아도 갱신되지 않으므로 "연결됨 — 응답을 받으면 표시" 줄은 빼고 "다시 연결 필요"만 둔다(8장, C4 검토).
            if (snapshot == null)
            {
                if (connection == ConnectionState.NotConnected) lines.Add(t.TipNotConnected);
                else if (connection == ConnectionState.Connected) lines.Add(t.TipConnectedNoData);
            }
            else if (!snapshot.Available) lines.Add(t.TipNotAvailable);
            else
            {
                lines.Add(WindowLine(t, lang, true, snapshot.FiveHour, now, timeCulture, zone));
                lines.Add(WindowLine(t, lang, false, snapshot.SevenDay, now, timeCulture, zone));
                lines.Add(t.LastUpdatedPrefix + Ago(lang, now - snapshot.UpdatedAt));
            }
            if (connection == ConnectionState.PathMismatch) lines.Add(t.TipReconnect);
            return string.Join("\r\n", lines);
        }

        private static string WindowLine(Strings t, Lang lang, bool fiveHour, LimitWindow window, long now, CultureInfo timeCulture, TimeZoneInfo zone)
        {
            string label = fiveHour ? t.FiveHourLabel : t.SevenDayLabel;
            if (window == null) return label + " " + t.NoData;
            if (IsExpired(window, now)) return label + " " + t.ResetDone;
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(UnixTime.ToUtc(window.ResetsAt), zone);
            string time = local.ToString(timeCulture.DateTimeFormat.ShortTimePattern, timeCulture);
            string when = fiveHour ? time : DatePart(lang, local) + " " + time;
            string percent = DisplayPercent(window.UsedPercentage).ToString(CultureInfo.InvariantCulture) + "%";
            string until = Until(lang, window.ResetsAt - now);
            if (lang == Lang.Ko) return label + " " + percent + " · " + when + " 초기화 (" + until + ")";
            return label + " " + percent + " · resets " + when + " (" + until + ")";
        }

        // 6.4: 한국어 M/d(요일), 영어 ddd M/d
        private static string DatePart(Lang lang, DateTime local)
        {
            string monthDay = local.ToString("M/d", CultureInfo.InvariantCulture);
            if (lang == Lang.Ko) return monthDay + "(" + KoNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + ")";
            return EnNames.DateTimeFormat.GetAbbreviatedDayName(local.DayOfWeek) + " " + monthDay;
        }

        // 툴팁의 남은 시간. 6.2와 같이 내림하고 0인 뒤 단위는 생략한다(결정 5).
        private static string Until(Lang lang, long seconds)
        {
            if (seconds < 60) return lang == Lang.Ko ? "1분 안에" : "in <1m";
            long d = seconds / 86400, h = seconds % 86400 / 3600, m = seconds % 3600 / 60;
            string text;
            if (lang == Lang.Ko)
            {
                if (d > 0) text = h > 0 ? d + "일 " + h + "시간" : d + "일";
                else if (h > 0) text = m > 0 ? h + "시간 " + m + "분" : h + "시간";
                else text = m + "분";
                return text + " 후";
            }
            if (d > 0) text = h > 0 ? d + "d " + h + "h" : d + "d";
            else if (h > 0) text = m > 0 ? h + "h " + m + "m" : h + "h";
            else text = m + "m";
            return "in " + text;
        }

        // 마지막 갱신(결정 5)
        private static string Ago(Lang lang, long seconds)
        {
            if (seconds < 60) return lang == Lang.Ko ? "방금" : "just now";
            if (seconds < 3600) return lang == Lang.Ko ? seconds / 60 + "분 전" : seconds / 60 + " min ago";
            if (seconds < 86400) return lang == Lang.Ko ? seconds / 3600 + "시간 전" : seconds / 3600 + " h ago";
            return lang == Lang.Ko ? seconds / 86400 + "일 전" : seconds / 86400 + " d ago";
        }
    }
}
```

- [x] **Step 5: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `48 run, 0 failed`. `TooltipKorean`이 시각 형식 때문에 실패하면 이 PC의 ko-KR 짧은 시간 형식을 확인한다(`new CultureInfo("ko-KR", false).DateTimeFormat.ShortTimePattern`). 기대값을 바꾸기 전에 Nas에게 알린다.
- [x] **Step 6: 검토** (공통). 검토 초점: 6.2·6.3·6.4·8장 표의 모든 칸이 테스트로 지켜지는지, 브리지 경로에서 쓰는 이 파일에 WinForms·Drawing 형식이 없는지.
- [x] **Step 7: 마무리** — 커밋 메시지 예:

```
feat: 사용량 표기와 툴팁 문자열 추가

- 표시 사용률 내림, 색 단계 판정, 남은 시간 표기(설계서 6.2·6.3)
- 상태별 미니 창 글자와 --statusline 출력(8장)
- 한/영 툴팁(6.4), 언어 선택(auto·ko·en)
```

---

## C5. statusline 브리지

**Files:**
- Create: `src/StatusLineBridge.cs`, `tests/StatusLineBridgeTests.cs`
- Modify: `src/Program.cs`

**Interfaces:**
- Consumes: `UsageData.ParseStatusLineInput`, `UsageStore.Load/SaveMerged`, `UsageFormatter.StatusLineText`, `ErrorLog.Write`, `AppPaths.UsagePath`, `UnixTime.Now`
- Produces: `StatusLineBridge.RunTee(Stream stdin, Stream stdout, string usagePath, long now)` → int(늘 0), `StatusLineBridge.RunStatusLine(Stream stdin, Stream stdout, string usagePath, long now)` → int(늘 0)

- [x] **Step 1: 테스트 작성 — `tests/StatusLineBridgeTests.cs`**

```csharp
using System;
using System.IO;
using System.Text;

namespace UsageBar.Tests
{
    public static class StatusLineBridgeTests
    {
        private const long Now = 1796955210;
        private const string Sample =
            "{\"cwd\":\"C:/작업/프로젝트 😀\",\"rate_limits\":{\"five_hour\":{\"used_percentage\":81.4,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":59,\"resets_at\":1797332400}}}";

        private const string Earlier =
            "{\"rate_limits\":{\"five_hour\":{\"used_percentage\":40,\"resets_at\":1796968800},\"seven_day\":{\"used_percentage\":20,\"resets_at\":1797332400}}}";

        // 4.3 순서 확인용: 닫히는 순간 usage.json이 이미 있었는지 기록한다.
        private sealed class CloseProbeStream : MemoryStream
        {
            private readonly string path;
            public bool Closed;
            public bool FileExistedAtClose;
            public CloseProbeStream(string path) { this.path = path; }
            public override void Close()
            {
                if (!Closed) { Closed = true; FileExistedAtClose = File.Exists(path); }
                base.Close();
            }
        }

        private static string RunStatusLineText(string input, string usagePath)
        {
            var output = new MemoryStream();
            StatusLineBridge.RunStatusLine(new MemoryStream(new UTF8Encoding(false).GetBytes(input)), output, usagePath, Now);
            return new UTF8Encoding(false).GetString(output.ToArray());
        }

        private sealed class ThrowingStream : MemoryStream
        {
            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new IOException("pipe closed");
            }
        }

        [Test]
        public static void TeeCopiesKoreanAndEmojiBytesAndSaves()
        {
            using (var dir = new TestDir())
            {
                byte[] input = new UTF8Encoding(false).GetBytes(Sample + "\n");
                var output = new MemoryStream();
                Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now), "exit code");
                Assert.BytesEqual(input, output.ToArray(), "bytes unchanged");
                LoadResult saved = UsageStore.Load(dir.PathOf("usage.json"));
                Assert.Equal(LoadStatus.Ok, saved.Status, "saved");
                Assert.Equal(81.4, saved.Snapshot.FiveHour.UsedPercentage, "5h saved");
            }
        }

        [Test]
        public static void TeePassesInvalidBytesAndCorruptInputThrough()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    byte[] input = { (byte)'{', (byte)'"', (byte)'S', (byte)'E', (byte)'C', (byte)'R', (byte)'E', (byte)'T', 0xFF, 0xFE };
                    var output = new MemoryStream();
                    Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now), "exit code");
                    Assert.BytesEqual(input, output.ToArray(), "bytes unchanged");
                    Assert.False(File.Exists(dir.PathOf("usage.json")), "nothing saved from corrupt input");
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[Bridge.Parse]"), "parse error logged");
                    Assert.False(log.Contains("SECRET"), "no input text in the log");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void StatusLinePrintsUsageWithoutBom()
        {
            using (var dir = new TestDir())
            {
                var output = new MemoryStream();
                StatusLineBridge.RunStatusLine(new MemoryStream(new UTF8Encoding(false).GetBytes(Sample)), output, dir.PathOf("usage.json"), Now);
                Assert.Equal("5h 81% · 7d 59%", new UTF8Encoding(false).GetString(output.ToArray()), "text");
                Assert.Equal((byte)'5', output.ToArray()[0], "no BOM");
            }
        }

        [Test]
        public static void StatusLineWithoutRateLimitsAndNoFileShowsNA()
        {
            using (var dir = new TestDir())
            {
                var output = new MemoryStream();
                StatusLineBridge.RunStatusLine(new MemoryStream(Encoding.UTF8.GetBytes("{\"cwd\":\"x\"}")), output, dir.PathOf("usage.json"), Now);
                Assert.Equal("5h N/A · 7d N/A", new UTF8Encoding(false).GetString(output.ToArray()), "N/A");
            }
        }

        [Test]
        public static void TeeClosesStdoutBeforeSaving()
        {
            using (var dir = new TestDir())
            {
                byte[] input = new UTF8Encoding(false).GetBytes(Sample);
                var output = new CloseProbeStream(dir.PathOf("usage.json"));
                StatusLineBridge.RunTee(new MemoryStream(input), output, dir.PathOf("usage.json"), Now);
                Assert.True(output.Closed, "stdout closed");
                Assert.False(output.FileExistedAtClose, "stdout closed before usage.json was written");
                Assert.True(File.Exists(dir.PathOf("usage.json")), "saved after closing");
            }
        }

        [Test]
        public static void StatusLineShowsStoredValueWhenInputIsCorrupt()
        {
            using (var dir = new TestDir())
            {
                Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Earlier, dir.PathOf("usage.json")), "stored first");
                Assert.Equal("5h 40% · 7d 20%", RunStatusLineText("{\"rate_limits\":", dir.PathOf("usage.json")), "corrupt input shows stored value");
            }
        }

        [Test]
        public static void StatusLineShowsStoredValueWhenSaveFails()
        {
            using (var dir = new TestDir())
            {
                string previous = ErrorLog.PathOverride;
                ErrorLog.PathOverride = dir.PathOf("error.log");
                try
                {
                    Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Earlier, dir.PathOf("usage.json")), "stored first");
                    // 읽기는 허용하고 교체는 막아 저장만 실패하게 한다(다른 세션·백신이 파일을 잡은 경우).
                    using (new FileStream(dir.PathOf("usage.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        Assert.Equal("5h 40% · 7d 20%", RunStatusLineText(Sample, dir.PathOf("usage.json")), "save failure shows stored value");
                    }
                    string log = File.ReadAllText(dir.PathOf("error.log"));
                    Assert.True(log.Contains("[UsageStore.Save]"), "save failure logged");
                    Assert.False(log.Contains("프로젝트"), "no input text in the log");
                }
                finally
                {
                    ErrorLog.PathOverride = previous;
                }
            }
        }

        [Test]
        public static void ExitCodeIsZeroEvenIfStdoutFails()
        {
            using (var dir = new TestDir())
            {
                byte[] input = Encoding.UTF8.GetBytes(Sample);
                Assert.Equal(0, StatusLineBridge.RunTee(new MemoryStream(input), new ThrowingStream(), dir.PathOf("usage.json"), Now), "tee");
                Assert.Equal(0, StatusLineBridge.RunStatusLine(new MemoryStream(input), new ThrowingStream(), dir.PathOf("usage.json"), Now), "statusline");
            }
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `StatusLineBridge`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/StatusLineBridge.cs`**

```csharp
using System;
using System.IO;
using System.Text;

namespace UsageBar
{
    // 설계서 4.3. 어떤 경우에도 예외를 밖으로 내보내지 않고 0을 돌려준다.
    // WinForms·Drawing·UIA 형식을 쓰지 않는다(브리지에서 그 어셈블리를 불러오지 않게).
    public static class StatusLineBridge
    {
        public static int RunTee(Stream stdin, Stream stdout, string usagePath, long now)
        {
            byte[] input = ReadAll(stdin);
            try
            {
                stdout.Write(input, 0, input.Length);
                stdout.Flush();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.TeeWrite", ex);
            }
            finally
            {
                // 먼저 써 두면 저장이 실패하거나 멈춰도 출력은 넘어가 있다. 다만 기존 명령은 exe가 끝나야
                // 입력 끝(EOF)을 받는다(설계서 4.3). 그래서 아래 저장 시간도 표시 지연에 더해진다.
                try { stdout.Close(); }
                catch (Exception) { }
            }
            Save(input, usagePath, now);
            return 0;
        }

        public static int RunStatusLine(Stream stdin, Stream stdout, string usagePath, long now)
        {
            byte[] input = ReadAll(stdin);
            // 8장: 병합 저장 뒤의 usage.json 값을 보인다. 입력을 해석하지 못했거나 저장에 실패하면(동시 저장·백신 잠금)
            // 파일에 남아 있는 기존 값을 보인다. 이 다시 읽기는 --statusline에만 둔다(--tee 지연에 더하지 않게).
            UsageSnapshot shown = Save(input, usagePath, now) ?? LoadOrNull(usagePath);
            try
            {
                byte[] text = new UTF8Encoding(false).GetBytes(UsageFormatter.StatusLineText(shown, now));
                stdout.Write(text, 0, text.Length);
                stdout.Flush();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.StatusLineWrite", ex);
            }
            return 0;
        }

        private static byte[] ReadAll(Stream stdin)
        {
            var buffer = new MemoryStream();
            try
            {
                stdin.CopyTo(buffer);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Read", ex);
            }
            return buffer.ToArray();
        }

        // 병합 결과를 돌려준다. 입력을 해석하지 못했거나 저장에 실패하면 null이다(파일은 다시 읽지 않는다).
        // 입력을 해석하지 못하면 저장하지 않는다.
        private static UsageSnapshot Save(byte[] input, string usagePath, long now)
        {
            RateLimitsInput parsed;
            try
            {
                string text = new UTF8Encoding(false, false).GetString(input).TrimStart('\uFEFF');
                parsed = UsageData.ParseStatusLineInput(text);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Parse", ex);
                return null;
            }
            try
            {
                return UsageStore.SaveMerged(usagePath, parsed, now);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Save", ex);
                return null;
            }
        }

        private static UsageSnapshot LoadOrNull(string usagePath)
        {
            try
            {
                LoadResult current = UsageStore.Load(usagePath);
                return current.Status == LoadStatus.Ok ? current.Snapshot : null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Load", ex);
                return null;
            }
        }
    }
}
```

- [x] **Step 4: 구현 — `src/Program.cs` 고치기** (`TerminateProcess` 선언은 설계서 3장의 예외로 `Native.cs`가 아니라 여기에 둔다. T1에서도 옮기지 않는다)

```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace UsageBar
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : null;
            if (mode == "--tee" || mode == "--statusline") return BridgeMain(mode);
            return 0;   // 작업표시줄 표시는 T6에서 채운다.
        }

        // 설계서 4.3: 이 메서드와 브리지 코드에서는 WinForms·Drawing·UIA 형식을 쓰지 않는다.
        private static int BridgeMain(string mode)
        {
            try
            {
                using (Stream stdin = Console.OpenStandardInput())
                using (Stream stdout = Console.OpenStandardOutput())
                {
                    long now = UnixTime.Now();
                    if (mode == "--tee") StatusLineBridge.RunTee(stdin, stdout, AppPaths.UsagePath, now);
                    else StatusLineBridge.RunStatusLine(stdin, stdout, AppPaths.UsagePath, now);
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Main", ex);
            }
            // 4.3 종료: stdout을 닫고(using 끝) 저장·로그까지 끝난 뒤 정상 종료 절차를 건너뛰고 끝낸다.
            // 사내 PC에서 정상 종료 절차만 약 330ms였다(13장 9). 실패하면 아래 return으로 정상 종료한다.
            try { TerminateProcess(GetCurrentProcess(), 0); }
            catch (Exception) { }
            return 0;
        }
    }
}
```

- [x] **Step 5: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `56 run, 0 failed`.

- [x] **Step 6: 실제 exe로 바이트·시간 확인 (13장 4·9 재확인)**

실제 exe는 `%LOCALAPPDATA%\UsageBar`에 쓴다. 측정 전에 그 폴더가 없음을 확인하고, 측정 뒤 지운다. 이미 있으면 멈추고 Nas에게 묻는다(실제 데이터일 수 있음).

```bash
DATA="$(cygpath -u "$LOCALAPPDATA")/UsageBar"
if [ -e "$DATA" ]; then echo "STOP: $DATA already exists"; else
  EXE="$(cygpath -m "$PWD/dist/UsageBar.exe")"
  cmp spikes/sample-input.json <("$EXE" --tee < spikes/sample-input.json) && echo "SAME BYTES"
  TIMEFORMAT='%3R'
  for i in $(seq 1 20); do { time "$EXE" --tee < spikes/sample-input.json > /dev/null; } 2>&1; done | sort -n | sed -n '1p;10p;20p'
  "$EXE" --statusline < spikes/sample-input.json; echo
  "$EXE" --tee < spikes/sample-input.json > /dev/null; echo "tee exit=$?"
  "$EXE" --statusline < spikes/sample-input.json > "$DATA.out"; echo "statusline exit=$?"
  grep -qaE '^5h ([0-9]+%|N/A) · 7d ([0-9]+%|N/A)$' "$DATA.out" && head -c 3 "$DATA.out" | grep -qv $'^\xEF\xBB\xBF' && echo "STATUSLINE FORMAT OK"
  rm -f "$DATA.out"
  node spikes/claude-timing.js "C:/Program Files/Git/bin/bash.exe" spikes/sample-input.json 12 "{ \"$EXE\" --tee || cat; } | cat"
  rm -rf "$DATA"
fi
```

Expected: `SAME BYTES`, 시간 세 줄(최소·중앙·최대, 초 단위), 샘플 값 한 줄(`5h 0% · 7d 0%`처럼, 샘플의 초기화 시각이 지났으면 0%), `tee exit=0`, `statusline exit=0`, `STATUSLINE FORMAT OK`(BOM 없이 형식대로 한 줄), 마지막 `claude-timing.js` 줄에 `MISMATCH` 없음. 종료 코드는 `echo $?`로 직접 본다(연결 명령의 종료 코드는 마지막 `cat`의 것이라 exe 종료 코드를 알 수 없다). 시간은 V3 측정 범위(설계서 13장 9)와 비교한다: Git Bash `time` 중앙값이 V3 `exe --tee --parse --terminate` 최대값(642ms)보다 길거나, `claude-timing.js` 중앙값이 V3 연결(스스로 종료) 최대값(1210ms)보다 길면 원인과 함께 Nas에게 보고한다. 결과는 늘 Step 8 검토 보고에 넣고, 설계서 13장 9의 결과 줄에 덧붙인다.

- [x] **Step 7 (Nas와 함께): 실제 Claude Code에서 `--statusline` 보기** — V4의 기록용 폴더 방식으로 임시 폴더의 `.claude/settings.local.json`에 `"command": "\"<dist/UsageBar.exe 경로>\" --statusline"`을 넣고 Nas가 그 폴더에서 `claude`를 실행한다. 상태줄에 `5h ..% · 7d ..%`가 보이고(시작 직후 `5h N/A · 7d N/A`는 잠깐만 보이거나 못 볼 수 있다. V4에서 0.35초 만에 값이 들어옴), 응답할 때마다 콘솔 창이 깜빡이지 않으면 된다(설계서 13장 7에서 넘어온 확인). 이때 생긴 `%LOCALAPPDATA%\UsageBar\usage.json`은 실제 값이므로 지우지 않는다. 끝나면 임시 폴더를 지운다.

- [x] **Step 8: 검토** (공통). 검토 초점: 4.3 규칙(stdout 먼저 쓰고 닫기, 저장까지 끝낸 뒤 스스로 종료, 종료 코드 0, 창 없음, 로그에 원문 없음), 저장 경로가 짧은지(저장 시간이 statusline 지연에 더해짐), 브리지 경로(`Program.Main`·`BridgeMain`·`StatusLineBridge`·`UsageData`·`UsageFormatter`·`Json`·`ErrorLog`·`AppPaths`)에 `System.Windows.Forms`·`System.Drawing`·`System.Windows.Automation` 형식이 없는지, Step 6 측정 결과.
- [x] **Step 9: 마무리** — 커밋 메시지 예:

```
feat: statusline 브리지(--tee, --statusline) 추가

- --tee: 입력을 끝까지 읽어 그대로 출력하고 닫은 뒤 usage.json에 병합 저장
- --statusline: 병합 뒤 값을 "5h 81% · 7d 59%" 형식으로 출력
- 어떤 오류에도 종료 코드 0, 로그에는 예외 종류·위치만
- Program: 브리지 분기를 WinForms·UIA 코드와 분리, 일을 마친 뒤 TerminateProcess로 스스로 종료
```

---

## C6. 설정 파일

**Files:**
- Create: `src/AppConfig.cs`, `tests/AppConfigTests.cs`

**Interfaces:**
- Consumes: `Json.Parse/Serialize`, `SharedFile.ReadAllText/WriteAtomic`, `ErrorLog.Write/Note`
- Produces: `AppConfig` — 필드 `Language`("auto"·"ko"·"en"), `Warn`, `Danger`, `StaleMinutes`, `OffsetX`(int), `AppConfig.Parse(string json, List<string> invalidKeys)` → AppConfig, `Serialize()` → string, `AppConfig.LoadOrCreate(string path)` → `ConfigLoad { Config, Created }`(Created = 파일이 없어서 새로 만듦, 6.6 첫 실행 판단에 쓴다)

- [x] **Step 1: 테스트 작성 — `tests/AppConfigTests.cs`**

```csharp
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
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `AppConfig`, `ConfigLoad`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/AppConfig.cs`**

```csharp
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
                TryWrite(path, result.Config);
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
                if (kept) TryWrite(path, result.Config);
            }
            return result;
        }

        private static void TryWrite(string path, AppConfig config)
        {
            try { SharedFile.WriteAtomic(path, config.Serialize(), path + ".tmp"); }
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
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `61 run, 0 failed`.
- [x] **Step 5: 검토** (공통). 검토 초점: 9장 표의 허용 값과 "그 키만 기본값" 규칙.
- [x] **Step 6: 마무리** — 커밋 메시지 예:

```
feat: config.json 읽기와 값 검증 추가

- 없으면 기본값으로 생성, 손상이면 config.json.broken으로 보관 후 새로 생성
- 허용 값이 아닌 키는 그 키만 기본값을 쓰고 error.log에 키 이름만 기록
```

---

## C7. settings.json 연결·해제

**Files:**
- Create: `src/ClaudeSettings.cs`, `tests/ClaudeSettingsTests.cs`

**Interfaces:**
- Consumes: `Json.Parse/Serialize/IsStrict`, `SharedFile.WriteAtomic`, `ConnectionState`(C4)
- Produces:
  - `enum CommandKind { Empty, Single, Compound, OurStatusLine, OurTee }`, `ParsedCommand { Kind, ExePath, Original }`
  - `StatusLineCommand.ExeFileName`("UsageBar.exe"), `ToBashPath(string)`, `BuildStatusLine(string exePath)`, `BuildTee(string exePath, string original)`, `Parse(string command)` → ParsedCommand, `HasTopLevelOperator(string)` → bool
  - `enum SettingsOutcome { Connected, PathUpdated, AlreadyConnected, Disconnected, AlreadyDisconnected, RejectedCompound, RejectedUnsupported, RejectedInvalidJson, RejectedExePath }` — `RejectedExePath`는 exe 경로에 `$`·백틱이 있을 때(T7은 exe를 다른 폴더로 옮기라고 안내)
  - `SettingsPlan { Outcome, OldCommand, NewCommand, NewText, Changes }` — 확인 창(T7)은 `OldCommand`·`NewCommand`와 대상 경로를 보여 준다
  - `SettingsChangedException`
  - `ClaudeSettings.PlanConnect(string settingsText, string exePath)` → SettingsPlan(settingsText null = 파일 없음), `PlanDisconnect(string settingsText)` → SettingsPlan, `GetState(string settingsText, string exePath, Func<string, bool> fileExists)` → ConnectionState, `Apply(string settingsPath, string expectedOldText, string newText, string backupsDir, bool isConnect, DateTime now)`, `ReadOrNull(string settingsPath)` → string(엄격한 UTF-8. UTF-8이 아니거나 UTF-16/32 BOM이면 `InvalidDataException`. 부르는 쪽은 `RejectedInvalidJson`과 같은 "JSON 오류" 안내로 처리하고, `Apply`도 같은 예외를 낼 수 있다), `IsSafeExePath(string)` → bool

- [x] **Step 1: 테스트 작성 — `tests/ClaudeSettingsTests.cs`**

```csharp
using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class ClaudeSettingsTests
    {
        private const string Exe = @"C:\Tools\UsageBar\UsageBar.exe";
        // settings.json 안(JSON 문자열)에 보이는 감싸기 접두사
        private const string WrappedInJson = "{ \\\"C:/Tools/UsageBar/UsageBar.exe\\\" --tee || cat; } | ";

        private static string Settings(params string[] lines)
        {
            return Text.Lines(lines) + "\n";
        }

        private static string WithCommand(string command)
        {
            return Settings("{", "  \"statusLine\": {", "    \"type\": \"command\",", "    \"command\": \"" + command + "\"", "  }", "}");
        }

        // ── 명령 해석 ──

        [Test]
        public static void RecognizesOurTwoForms()
        {
            ParsedCommand a = StatusLineCommand.Parse("\"C:/Tools/UsageBar/UsageBar.exe\" --statusline");
            Assert.Equal(CommandKind.OurStatusLine, a.Kind, "statusline form");
            Assert.Equal("C:/Tools/UsageBar/UsageBar.exe", a.ExePath, "exe path");
            ParsedCommand b = StatusLineCommand.Parse("{ \"D:/x y/usagebar.EXE\" --tee || cat; } | node ~/.claude/s.js");
            Assert.Equal(CommandKind.OurTee, b.Kind, "tee form, file name compared ignoring case");
            Assert.Equal("node ~/.claude/s.js", b.Original, "original command");
            Assert.Equal(CommandKind.Single, StatusLineCommand.Parse("\"C:/Tools/Other.exe\" --statusline").Kind, "someone else's exe");
        }

        [Test]
        public static void DetectsTopLevelOperators()
        {
            foreach (string command in new[] { "a && b", "a || b", "a; b", "a & b", "a | b", "a |& b", "a\nb" })
                Assert.Equal(CommandKind.Compound, StatusLineCommand.Parse(command).Kind, command);
            // 이 해석기가 따라가지 못하는 문법은 판별할 수 없으므로 복합으로 본다(감싸면 ; cat이 파이프 밖으로 나가는 경우를 재현한 것)
            foreach (string command in new[] {
                "echo $'a\\'b' ; c",
                "echo \"$(echo 'a\"b')\" ; c",
                "echo \"${x:-'\"'}\" ; c",
                "echo a # it's\ncat #'",
                "echo `date`",
                "echo $(date)",
                "node s.js # note" })
                Assert.Equal(CommandKind.Compound, StatusLineCommand.Parse(command).Kind, command);
        }

        [Test]
        public static void QuotedOrEscapedOperatorsAreSingle()
        {
            foreach (string command in new[] { "bash -c \"a | b\"", "echo 'a;b'", "echo a\\;b", "node \"C:/x & y/s.js\"" })
                Assert.Equal(CommandKind.Single, StatusLineCommand.Parse(command).Kind, command);
        }

        [Test]
        public static void BlankCommandIsEmpty()
        {
            Assert.Equal(CommandKind.Empty, StatusLineCommand.Parse("").Kind, "empty");
            Assert.Equal(CommandKind.Empty, StatusLineCommand.Parse("   ").Kind, "spaces");
        }

        // ── 연결 (5.1) ──

        [Test]
        public static void ConnectCreatesStatusLineWhenFileMissing()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(null, Exe);
            Assert.Equal(SettingsOutcome.Connected, plan.Outcome, "outcome");
            Assert.Equal(Settings(
                "{",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"\\\"C:/Tools/UsageBar/UsageBar.exe\\\" --statusline\"",
                "  }",
                "}"), plan.NewText, "new file");
            Assert.Equal("\"C:/Tools/UsageBar/UsageBar.exe\" --statusline", plan.NewCommand, "command for the confirm dialog");
        }

        [Test]
        public static void ConnectAppendsStatusLineAndKeepsOtherKeys()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(Settings("{", "  \"model\": \"opus\"", "}"), Exe);
            Assert.Equal(Settings(
                "{",
                "  \"model\": \"opus\",",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"\\\"C:/Tools/UsageBar/UsageBar.exe\\\" --statusline\"",
                "  }",
                "}"), plan.NewText, "appended at the end");
        }

        [Test]
        public static void ConnectWrapsSingleCommandKeepingFieldsAndOrder()
        {
            string before = Settings(
                "{",
                "  \"model\": \"opus\",",
                "  \"statusLine\": {",
                "    \"type\": \"command\",",
                "    \"command\": \"node ~/.claude/statusline.js\",",
                "    \"padding\": 0",
                "  },",
                "  \"theme\": \"dark\"",
                "}");
            SettingsPlan plan = ClaudeSettings.PlanConnect(before, Exe);
            Assert.Equal(SettingsOutcome.Connected, plan.Outcome, "outcome");
            Assert.Equal(before.Replace("\"node ~/.claude/statusline.js\"", "\"" + WrappedInJson + "node ~/.claude/statusline.js\""), plan.NewText, "only command changed");
            Assert.Equal("node ~/.claude/statusline.js", plan.OldCommand, "old command");
        }

        [Test]
        public static void ConnectIsNoOpWhenAlreadyConnected()
        {
            SettingsPlan again = ClaudeSettings.PlanConnect(ClaudeSettings.PlanConnect(null, Exe).NewText, Exe);
            Assert.Equal(SettingsOutcome.AlreadyConnected, again.Outcome, "statusline form");
            Assert.False(again.Changes, "no change");
            string wrapped = ClaudeSettings.PlanConnect(WithCommand("node s.js"), Exe).NewText;
            Assert.Equal(SettingsOutcome.AlreadyConnected, ClaudeSettings.PlanConnect(wrapped, @"c:\tools\usagebar\USAGEBAR.exe").Outcome, "tee form, path compared ignoring case");
        }

        [Test]
        public static void ConnectUpdatesOnlyTheExePath()
        {
            string wrapped = ClaudeSettings.PlanConnect(WithCommand("node s.js"), Exe).NewText;
            SettingsPlan moved = ClaudeSettings.PlanConnect(wrapped, @"D:\Apps\UsageBar.exe");
            Assert.Equal(SettingsOutcome.PathUpdated, moved.Outcome, "tee form");
            Assert.Equal("{ \"D:/Apps/UsageBar.exe\" --tee || cat; } | node s.js", moved.NewCommand, "original kept");
            SettingsPlan movedStatusLine = ClaudeSettings.PlanConnect(ClaudeSettings.PlanConnect(null, Exe).NewText, @"D:\Apps\UsageBar.exe");
            Assert.Equal("\"D:/Apps/UsageBar.exe\" --statusline", movedStatusLine.NewCommand, "statusline form");
        }

        [Test]
        public static void ConnectRejectsWhatItCannotWrapSafely()
        {
            SettingsPlan compound = ClaudeSettings.PlanConnect(WithCommand("a.sh && b.sh"), Exe);
            Assert.Equal(SettingsOutcome.RejectedCompound, compound.Outcome, "compound");
            Assert.False(compound.Changes, "compound untouched");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": {", "    \"type\": \"other\"", "  }", "}"), Exe).Outcome, "type is not command");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": \"text\"", "}"), Exe).Outcome, "statusLine is not an object");
            Assert.Equal(SettingsOutcome.RejectedUnsupported, ClaudeSettings.PlanConnect(WithCommand("  "), Exe).Outcome, "blank command");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{ \"model\": ", Exe).Outcome, "invalid JSON");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("[1]", Exe).Outcome, "not an object");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{'model': 'x'}", Exe).Outcome, "not strict JSON");
            Assert.Equal(SettingsOutcome.RejectedInvalidJson, ClaudeSettings.PlanConnect("{\"a\": \"\\/Date(1)\\/\"}", Exe).Outcome, "value that cannot be written back");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, @"C:\Tools$1\UsageBar.exe").Outcome, "$ in exe path");
            Assert.Equal(SettingsOutcome.RejectedExePath, ClaudeSettings.PlanConnect(null, @"C:\a`b\UsageBar.exe").Outcome, "backtick in exe path");
        }

        [Test]
        public static void ConnectKeepsCrlfAndMissingTrailingNewline()
        {
            SettingsPlan crlf = ClaudeSettings.PlanConnect("{\r\n  \"model\": \"opus\"\r\n}\r\n", Exe);
            Assert.True(crlf.NewText.Contains("\"model\": \"opus\",\r\n"), "CRLF inside");
            Assert.True(crlf.NewText.EndsWith("}\r\n"), "CRLF at the end");
            Assert.False(crlf.NewText.Replace("\r\n", "").Contains("\n"), "no bare LF");
            SettingsPlan noEol = ClaudeSettings.PlanConnect("{\n  \"model\": \"opus\"\n}", Exe);
            Assert.True(noEol.NewText.EndsWith("}"), "no trailing newline kept");
        }

        [Test]
        public static void KoreanAndSpaceExePath()
        {
            SettingsPlan plan = ClaudeSettings.PlanConnect(null, @"C:\사용자\홍 길동\UsageBar.exe");
            Assert.Equal("\"C:/사용자/홍 길동/UsageBar.exe\" --statusline", plan.NewCommand, "command");
            Assert.True(plan.NewText.Contains("\\\"C:/사용자/홍 길동/UsageBar.exe\\\" --statusline"), "written as raw UTF-8");
        }

        // ── 해제 (5.2) ──

        [Test]
        public static void DisconnectRestoresOriginalIncludingUserEdits()
        {
            string before = Settings("{", "  \"statusLine\": {", "    \"type\": \"command\",", "    \"command\": \"node s.js\",", "    \"padding\": 1", "  }", "}");
            string connected = ClaudeSettings.PlanConnect(before, Exe).NewText;
            Assert.Equal(before, ClaudeSettings.PlanDisconnect(connected).NewText, "exact original back");
            SettingsPlan plan = ClaudeSettings.PlanDisconnect(connected.Replace("node s.js", "node s2.js --fast"));
            Assert.Equal(SettingsOutcome.Disconnected, plan.Outcome, "outcome");
            Assert.Equal(before.Replace("node s.js", "node s2.js --fast"), plan.NewText, "user's edit kept");
        }

        [Test]
        public static void DisconnectRemovesStatusLineForm()
        {
            string before = Settings("{", "  \"model\": \"opus\",", "  \"theme\": \"dark\"", "}");
            string connected = ClaudeSettings.PlanConnect(before, Exe).NewText;
            Assert.Equal(before, ClaudeSettings.PlanDisconnect(connected).NewText, "key removed, order kept");
        }

        [Test]
        public static void DisconnectLeavesUserChangesAlone()
        {
            SettingsPlan plan = ClaudeSettings.PlanDisconnect(WithCommand("node mine.js"));
            Assert.Equal(SettingsOutcome.AlreadyDisconnected, plan.Outcome, "user's own command");
            Assert.False(plan.Changes, "untouched");
            Assert.Equal(SettingsOutcome.AlreadyDisconnected, ClaudeSettings.PlanDisconnect(null).Outcome, "no file");
        }

        // ── 쓰기·백업 (2장 4, 5.1 4·6) ──

        [Test]
        public static void ApplyWritesWithoutBomAndLeavesNoTemp()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                string old = ClaudeSettings.ReadOrNull(path);
                SettingsPlan plan = ClaudeSettings.PlanConnect(old, Exe);
                ClaudeSettings.Apply(path, old, plan.NewText, dir.PathOf("backups"), true, new DateTime(2026, 12, 14, 10, 0, 0));
                Assert.Equal((byte)'{', File.ReadAllBytes(path)[0], "BOM removed");
                Assert.Equal(plan.NewText, ClaudeSettings.ReadOrNull(path), "content");
                Assert.Equal(0, Directory.GetFiles(dir.Dir, "*.tmp").Length, "no temp left");
                Assert.True(File.Exists(Path.Combine(dir.PathOf("backups"), "settings.json.original")), "original kept");
            }
        }

        [Test]
        public static void ApplyCreatesFileWhenMissingWithoutBackup()
        {
            using (var dir = new TestDir())
            {
                string path = Path.Combine(dir.PathOf("새 설정"), "settings.json");
                ClaudeSettings.Apply(path, null, ClaudeSettings.PlanConnect(null, Exe).NewText, dir.PathOf("backups"), true, DateTime.Now);
                Assert.True(File.Exists(path), "created with its folder");
                Assert.False(Directory.Exists(dir.PathOf("backups")), "nothing to back up");
            }
        }

        [Test]
        public static void ApplyKeepsOriginalAndTenStampedBackups()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                File.WriteAllText(path, "{\"n\": 0}\n");
                var start = new DateTime(2026, 12, 14, 10, 0, 0);
                for (int i = 1; i <= 12; i++)
                {
                    string old = ClaudeSettings.ReadOrNull(path);
                    ClaudeSettings.Apply(path, old, "{\"n\": " + i + "}\n", backups, true, start.AddSeconds(i));
                }
                Assert.Equal("{\"n\": 0}\n", File.ReadAllText(Path.Combine(backups, "settings.json.original")), "original is the first state");
                Assert.Equal(10, Directory.GetFiles(backups, "settings.json.2*").Length, "ten stamped backups");
                Assert.False(File.Exists(Path.Combine(backups, "settings.json.20261214-100001")), "oldest pruned");
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100012")), "newest kept");
            }
        }

        [Test]
        public static void ApplySuffixesSameSecondBackup()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                File.WriteAllText(path, "{}");
                var at = new DateTime(2026, 12, 14, 10, 0, 0);
                ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, true, at);
                ClaudeSettings.Apply(path, "{\"a\": 1}", "{\"a\": 2}", backups, false, at);
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100000")), "first");
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261214-100000-2")), "second in the same second");
            }
        }

        [Test]
        public static void ApplyKeepsNewBackupWhenClockWentBack()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                Directory.CreateDirectory(backups);
                for (int i = 0; i < 10; i++) File.WriteAllText(Path.Combine(backups, "settings.json.20270101-00000" + i), "{}");
                File.WriteAllText(path, "{}");
                ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, false, new DateTime(2026, 12, 16, 9, 0, 0));
                Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261216-090000")), "new backup kept");
                Assert.Equal(10, Directory.GetFiles(backups, "settings.json.2*").Length, "still ten");
                Assert.False(File.Exists(Path.Combine(backups, "settings.json.20270101-000000")), "oldest-named other pruned");
            }
        }

        [Test]
        public static void ApplyWritesEvenIfOldBackupCannotBeDeleted()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                string backups = dir.PathOf("backups");
                Directory.CreateDirectory(backups);
                for (int i = 0; i < 10; i++) File.WriteAllText(Path.Combine(backups, "settings.json.20261201-00000" + i), "{}");
                string locked = Path.Combine(backups, "settings.json.20261201-000000");
                File.SetAttributes(locked, FileAttributes.ReadOnly);
                try
                {
                    File.WriteAllText(path, "{}");
                    ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", backups, false, new DateTime(2026, 12, 16, 9, 0, 0));
                    Assert.Equal("{\"a\": 1}", File.ReadAllText(path), "saved although pruning failed");
                    Assert.True(File.Exists(Path.Combine(backups, "settings.json.20261216-090000")), "new backup made");
                }
                finally
                {
                    File.SetAttributes(locked, FileAttributes.Normal);
                }
            }
        }

        [Test]
        public static void NonUtf8SettingsAreRejectedNotRewritten()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                // CP949 "한글"
                byte[] cp949 = { (byte)'{', (byte)'"', (byte)'a', (byte)'"', (byte)':', (byte)'"', 0xC7, 0xD1, 0xB1, 0xDB, (byte)'"', (byte)'}' };
                File.WriteAllBytes(path, cp949);
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.ReadOrNull(path), "CP949 rejected");
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", dir.PathOf("backups"), true, DateTime.Now), "apply refuses");
                Assert.BytesEqual(cp949, File.ReadAllBytes(path), "file untouched");

                File.WriteAllBytes(path, new byte[] { 0xFF, 0xFE, (byte)'{', 0, (byte)'}', 0 });
                Assert.Throws<InvalidDataException>(() => ClaudeSettings.ReadOrNull(path), "UTF-16 BOM rejected");
                File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}' });
                Assert.Equal("{}", ClaudeSettings.ReadOrNull(path), "UTF-8 BOM is fine");
            }
        }

        [Test]
        public static void RealSettingsRoundTripAndNullStatusLine()
        {
            string real = Settings(
                "{",
                "  \"$schema\": \"https://json.schemastore.org/claude-code-settings.json\",",
                "  \"model\": \"opus\",",
                "  \"permissions\": {",
                "    \"allow\": [",
                "      \"Bash(git status)\",",
                "      \"Read(~/한글 폴더/**)\"",
                "    ],",
                "    \"deny\": []",
                "  },",
                "  \"env\": {",
                "    \"MAX\": \"1.50\",",
                "    \"EMOJI\": \"😀\"",
                "  },",
                "  \"hooks\": {},",
                "  \"includeCoAuthoredBy\": false,",
                "  \"cleanupPeriodDays\": 30,",
                "  \"ratio\": 0.5,",
                "  \"nothing\": null",
                "}");
            using (var dir = new TestDir())
            {
                foreach (string original in new[] { real, real.Replace("\n", "\r\n") })
                {
                    string path = dir.PathOf("settings.json");
                    string backups = dir.PathOf("backups");
                    if (Directory.Exists(backups)) Directory.Delete(backups, true);
                    File.WriteAllText(path, original);
                    SettingsPlan connect = ClaudeSettings.PlanConnect(ClaudeSettings.ReadOrNull(path), Exe);
                    Assert.Equal(SettingsOutcome.Connected, connect.Outcome, "connected");
                    ClaudeSettings.Apply(path, original, connect.NewText, backups, true, new DateTime(2026, 12, 16, 9, 0, 0));
                    string connected = ClaudeSettings.ReadOrNull(path);
                    SettingsPlan disconnect = ClaudeSettings.PlanDisconnect(connected);
                    Assert.Equal(SettingsOutcome.Disconnected, disconnect.Outcome, "disconnected");
                    Assert.Equal(original, disconnect.NewText, "connect then disconnect restores the text exactly");
                    File.Delete(Path.Combine(backups, "settings.json.original"));
                    ClaudeSettings.Apply(path, connected, disconnect.NewText, backups, false, new DateTime(2026, 12, 16, 9, 0, 1));
                    Assert.False(File.Exists(Path.Combine(backups, "settings.json.original")), "disconnect does not make an original");
                    Assert.Equal(original, File.ReadAllText(path), "file restored");
                }
            }

            SettingsPlan nullPlan = ClaudeSettings.PlanConnect(Settings("{", "  \"statusLine\": null,", "  \"model\": \"opus\"", "}"), Exe);
            Assert.Equal(SettingsOutcome.Connected, nullPlan.Outcome, "null statusLine is treated as missing");
            Assert.True(nullPlan.NewText.IndexOf("\"statusLine\"") < nullPlan.NewText.IndexOf("\"model\""), "replaced in place");
        }

        [Test]
        public static void ApplyRefusesWhenFileChangedMeanwhile()
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                File.WriteAllText(path, "{\"changed\": true}");
                Assert.Throws<SettingsChangedException>(() => ClaudeSettings.Apply(path, "{}", "{\"a\": 1}", dir.PathOf("backups"), true, DateTime.Now), "refused");
                Assert.Equal("{\"changed\": true}", File.ReadAllText(path), "file untouched");
            }
        }

        // ── 상태 (5.3, 6.5) ──

        [Test]
        public static void StateReflectsConnectionAndMovedExe()
        {
            string ours = ClaudeSettings.PlanConnect(null, Exe).NewText;
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(ours, Exe, p => true), "same exe");
            Assert.Equal(ConnectionState.PathMismatch, ClaudeSettings.GetState(ours, @"D:\New\UsageBar.exe", p => false), "moved, old file gone");
            Assert.Equal(ConnectionState.Connected, ClaudeSettings.GetState(ours, @"D:\New\UsageBar.exe", p => true), "another copy still exists");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState(null, Exe, p => true), "no file");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState("{}", Exe, p => true), "no statusLine");
            Assert.Equal(ConnectionState.NotConnected, ClaudeSettings.GetState(WithCommand("node mine.js"), Exe, p => true), "user's own statusline");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `StatusLineCommand`, `ClaudeSettings` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/ClaudeSettings.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UsageBar
{
    public enum CommandKind { Empty, Single, Compound, OurStatusLine, OurTee }

    public sealed class ParsedCommand
    {
        public CommandKind Kind;
        public string ExePath;    // Our* 형태일 때 명령에 적힌 exe 경로(슬래시 그대로)
        public string Original;   // OurTee 형태일 때 접두사를 뗀 원래 명령
    }

    // 설계서 5.1·5.2의 statusLine.command 문자열 처리(순수 로직)
    public static class StatusLineCommand
    {
        public const string ExeFileName = "UsageBar.exe";
        private static readonly Regex StatusLineForm = new Regex("^\"([^\"]+)\" --statusline\\z", RegexOptions.CultureInvariant);
        private static readonly Regex TeeForm = new Regex("^\\{ \"([^\"]+)\" --tee \\|\\| cat; \\} \\| (.*)\\z", RegexOptions.CultureInvariant | RegexOptions.Singleline);

        // Git Bash는 따옴표 없는 역슬래시를 이스케이프로 처리하므로 슬래시 경로를 쓴다(5.1).
        public static string ToBashPath(string windowsPath)
        {
            return windowsPath.Replace('\\', '/');
        }

        public static string BuildStatusLine(string exePath)
        {
            return "\"" + ToBashPath(exePath) + "\" --statusline";
        }

        public static string BuildTee(string exePath, string original)
        {
            return "{ \"" + ToBashPath(exePath) + "\" --tee || cat; } | " + original;
        }

        public static ParsedCommand Parse(string command)
        {
            var parsed = new ParsedCommand();
            if (string.IsNullOrWhiteSpace(command))
            {
                parsed.Kind = CommandKind.Empty;
                return parsed;
            }
            Match m = StatusLineForm.Match(command);
            if (m.Success && IsOurExe(m.Groups[1].Value))
            {
                parsed.Kind = CommandKind.OurStatusLine;
                parsed.ExePath = m.Groups[1].Value;
                return parsed;
            }
            m = TeeForm.Match(command);
            if (m.Success && IsOurExe(m.Groups[1].Value))
            {
                parsed.Kind = CommandKind.OurTee;
                parsed.ExePath = m.Groups[1].Value;
                parsed.Original = m.Groups[2].Value;
                return parsed;
            }
            parsed.Kind = HasTopLevelOperator(command) ? CommandKind.Compound : CommandKind.Single;
            return parsed;
        }

        private static bool IsOurExe(string path)
        {
            int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            return string.Equals(path.Substring(slash + 1), ExeFileName, StringComparison.OrdinalIgnoreCase);
        }

        // 따옴표 밖의 &, |, ;, 줄바꿈을 찾는다(&&, ||, |& 포함). 줄바꿈은 bash에서 ;와 같은 명령 구분자다.
        // 이 간단한 해석기가 따라가지 못하는 문법도 true로 본다(5.1, C7 검토): 따옴표 밖·큰따옴표 안의 $( ${ 백틱,
        // 따옴표 밖의 $' 와 #. 이런 명령은 자동 연결을 거부하고 수동 설정을 안내하므로 틀려도 안전한 쪽이다.
        public static bool HasTopLevelOperator(string command)
        {
            bool inSingle = false;
            bool inDouble = false;
            for (int i = 0; i < command.Length; i++)
            {
                char c = command[i];
                if (inSingle)
                {
                    if (c == '\'') inSingle = false;
                    continue;
                }
                char next = i + 1 < command.Length ? command[i + 1] : '\0';
                if (inDouble)
                {
                    if (c == '\\') i++;
                    else if (c == '"') inDouble = false;
                    else if (c == '`' || (c == '$' && (next == '(' || next == '{'))) return true;
                    continue;
                }
                switch (c)
                {
                    case '\\': i++; break;
                    case '\'': inSingle = true; break;
                    case '"': inDouble = true; break;
                    case '`':
                    case '#':
                        return true;
                    case '$':
                        if (next == '(' || next == '{' || next == '\'') return true;
                        break;
                    case '&':
                    case '|':
                    case ';':
                    case '\n':
                    case '\r':
                        return true;
                }
            }
            return false;
        }
    }

    public enum SettingsOutcome
    {
        Connected,            // 새로 연결
        PathUpdated,          // 이미 연결, exe 경로만 바꿈
        AlreadyConnected,     // 바꿀 것 없음
        Disconnected,         // 해제
        AlreadyDisconnected,  // 연결되어 있지 않거나 사용자가 직접 바꿈: 건드리지 않음
        RejectedCompound,     // 최상위 연산자가 있는 명령: 수동 설정 안내
        RejectedUnsupported,  // statusLine이 객체가 아님, type이 command가 아님, 빈 명령
        RejectedInvalidJson,  // settings.json이 엄격한 JSON 객체가 아니거나 다시 쓸 수 없는 값이 있음: 중단하고 안내
        RejectedExePath       // exe 경로에 $나 백틱이 있음(bash가 큰따옴표 안에서도 풀어 씀): exe를 다른 폴더로 옮기라고 안내
    }

    public sealed class SettingsPlan
    {
        public SettingsOutcome Outcome;
        public string OldCommand;   // 확인 창에 보일 지금 명령(없으면 null)
        public string NewCommand;   // 확인 창에 보일 새 명령(키를 지우면 null)
        public string NewText;      // 바뀐 settings.json 전체. 바꿀 것이 없으면 null

        public bool Changes
        {
            get { return NewText != null; }
        }
    }

    public sealed class SettingsChangedException : Exception
    {
        public SettingsChangedException() : base("settings.json changed after it was read") { }
    }

    public static class ClaudeSettings
    {
        public const int StampedBackupsToKeep = 10;
        private static readonly Regex StampedBackup = new Regex(@"^settings\.json\.\d{8}-\d{6}(-\d+)?$", RegexOptions.CultureInvariant);

        // 엄격한 UTF-8로 읽는다(5.1 2). 파일이 없으면 null. UTF-8이 아니거나 UTF-16/32 BOM이 있으면 고쳐 쓰지 않도록
        // InvalidDataException을 던진다. 부르는 쪽은 RejectedInvalidJson과 같이 "JSON 오류" 안내로 처리한다.
        public static string ReadOrNull(string settingsPath)
        {
            if (!File.Exists(settingsPath)) return null;
            byte[] bytes;
            using (var stream = new FileStream(settingsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                bytes = buffer.ToArray();
            }
            int start = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) start = 3;
            else if (bytes.Length >= 2 && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF)))
                throw new InvalidDataException("settings.json is UTF-16/32");
            else if (bytes.Length >= 4 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0xFE && bytes[3] == 0xFF)
                throw new InvalidDataException("settings.json is UTF-32");
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start);
            }
            catch (DecoderFallbackException)
            {
                throw new InvalidDataException("settings.json is not UTF-8");
            }
        }

        // 5.1: Git Bash는 큰따옴표 안에서도 $이름과 백틱을 풀어 쓰므로 이런 글자가 든 exe 경로로는 연결하지 않는다.
        public static bool IsSafeExePath(string exePath)
        {
            return exePath.IndexOf('$') < 0 && exePath.IndexOf('`') < 0;
        }

        // 5.1 표. settingsText가 null이면 파일 없음({}로 본다).
        public static SettingsPlan PlanConnect(string settingsText, string exePath)
        {
            if (!IsSafeExePath(exePath)) return Result(SettingsOutcome.RejectedExePath, null, null, null);
            Dictionary<string, object> root;
            if (!TryParseRoot(settingsText, out root)) return Result(SettingsOutcome.RejectedInvalidJson, null, null, null);
            object raw;
            root.TryGetValue("statusLine", out raw);
            if (raw == null)
            {
                string command = StatusLineCommand.BuildStatusLine(exePath);
                var statusLine = new Dictionary<string, object>();
                statusLine.Add("type", "command");
                statusLine.Add("command", command);
                root["statusLine"] = statusLine;   // null로 있던 키는 그 자리에, 없던 키는 맨 끝에
                return Result(SettingsOutcome.Connected, null, command, Format(root, settingsText));
            }
            var obj = raw as Dictionary<string, object>;
            if (obj == null) return Result(SettingsOutcome.RejectedUnsupported, null, null, null);
            object type, commandRaw;
            obj.TryGetValue("type", out type);
            obj.TryGetValue("command", out commandRaw);
            string current = commandRaw as string;
            if (!"command".Equals(type) || current == null) return Result(SettingsOutcome.RejectedUnsupported, current, null, null);
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            string updated;
            switch (parsed.Kind)
            {
                case CommandKind.OurStatusLine:
                case CommandKind.OurTee:
                    if (SamePath(parsed.ExePath, exePath)) return Result(SettingsOutcome.AlreadyConnected, current, current, null);
                    updated = parsed.Kind == CommandKind.OurTee
                        ? StatusLineCommand.BuildTee(exePath, parsed.Original)
                        : StatusLineCommand.BuildStatusLine(exePath);
                    obj["command"] = updated;
                    return Result(SettingsOutcome.PathUpdated, current, updated, Format(root, settingsText));
                case CommandKind.Single:
                    updated = StatusLineCommand.BuildTee(exePath, current);
                    obj["command"] = updated;
                    return Result(SettingsOutcome.Connected, current, updated, Format(root, settingsText));
                case CommandKind.Compound:
                    return Result(SettingsOutcome.RejectedCompound, current, null, null);
                default:
                    return Result(SettingsOutcome.RejectedUnsupported, current, null, null);
            }
        }

        // 5.2: 우리 형태만 되돌린다. 원래 값은 따로 저장하지 않고 현재 명령에서 접두사만 뗀다.
        public static SettingsPlan PlanDisconnect(string settingsText)
        {
            if (settingsText == null) return Result(SettingsOutcome.AlreadyDisconnected, null, null, null);
            Dictionary<string, object> root;
            if (!TryParseRoot(settingsText, out root)) return Result(SettingsOutcome.RejectedInvalidJson, null, null, null);
            Dictionary<string, object> statusLine;
            string current = CommandOf(root, out statusLine);
            if (current == null) return Result(SettingsOutcome.AlreadyDisconnected, null, null, null);
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            if (parsed.Kind == CommandKind.OurStatusLine)
            {
                root.Remove("statusLine");
                return Result(SettingsOutcome.Disconnected, current, null, Format(root, settingsText));
            }
            if (parsed.Kind == CommandKind.OurTee)
            {
                statusLine["command"] = parsed.Original;
                return Result(SettingsOutcome.Disconnected, current, parsed.Original, Format(root, settingsText));
            }
            return Result(SettingsOutcome.AlreadyDisconnected, current, null, null);
        }

        // 메뉴 표시(6.5)와 경로 불일치 감지(5.3)
        public static ConnectionState GetState(string settingsText, string exePath, Func<string, bool> fileExists)
        {
            Dictionary<string, object> root;
            if (settingsText == null || !TryParseRoot(settingsText, out root)) return ConnectionState.NotConnected;
            Dictionary<string, object> statusLine;
            string current = CommandOf(root, out statusLine);
            if (current == null) return ConnectionState.NotConnected;
            ParsedCommand parsed = StatusLineCommand.Parse(current);
            if (parsed.Kind != CommandKind.OurStatusLine && parsed.Kind != CommandKind.OurTee) return ConnectionState.NotConnected;
            if (SamePath(parsed.ExePath, exePath)) return ConnectionState.Connected;
            return fileExists(parsed.ExePath.Replace('/', '\\')) ? ConnectionState.Connected : ConnectionState.PathMismatch;
        }

        // 백업(2장 4, 5.1 4) 뒤 같은 폴더 임시 파일에 쓰고 교체한다(5.1 6). 읽은 뒤 파일이 바뀌었으면 쓰지 않는다.
        // 순서: 비교 → 백업 → 다시 읽어 비교 → 저장 → 오래된 백업 정리(C7 검토). 다시 비교해서 덮어쓸 수 있는 틈을
        // 저장 직전으로 줄이고, 백업이 실제로 교체된 내용과 같게 한다. 백업 복사에 실패하면 저장하지 않는다.
        public static void Apply(string settingsPath, string expectedOldText, string newText, string backupsDir, bool isConnect, DateTime now)
        {
            string current = ReadOrNull(settingsPath);
            if (!string.Equals(current, expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            string kept = current != null ? Backup(settingsPath, backupsDir, isConnect, now) : null;
            if (!string.Equals(ReadOrNull(settingsPath), expectedOldText, StringComparison.Ordinal)) throw new SettingsChangedException();
            SharedFile.WriteAtomic(settingsPath, newText, settingsPath + ".usagebar.tmp");
            if (kept != null) PruneBackups(backupsDir, kept);
        }

        // 만든 시각 백업의 경로를 돌려준다.
        private static string Backup(string settingsPath, string backupsDir, bool isConnect, DateTime now)
        {
            Directory.CreateDirectory(backupsDir);
            string original = Path.Combine(backupsDir, "settings.json.original");
            if (isConnect && !File.Exists(original)) File.Copy(settingsPath, original);   // 처음 연결 전 원본, 지우지 않음
            string stamp = "settings.json." + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string target = Path.Combine(backupsDir, stamp);
            for (int n = 2; File.Exists(target); n++) target = Path.Combine(backupsDir, stamp + "-" + n.ToString(CultureInfo.InvariantCulture));
            File.Copy(settingsPath, target);
            return target;
        }

        // 최근 10개만 남긴다. 방금 만든 백업은 시계가 거꾸로 가도(이름이 더 이른 시각) 늘 남긴다.
        // 정리에 실패해도 이미 저장했으므로 넘어간다(백신이 오래된 백업을 잡고 있는 경우 등).
        private static void PruneBackups(string backupsDir, string kept)
        {
            try
            {
                List<string> others = Directory.GetFiles(backupsDir)
                    .Where(f => StampedBackup.IsMatch(Path.GetFileName(f)))
                    .Where(f => !string.Equals(Path.GetFileName(f), Path.GetFileName(kept), StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal)
                    .ToList();
                foreach (string old in others.Skip(StampedBackupsToKeep - 1))
                {
                    try { File.Delete(old); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool TryParseRoot(string text, out Dictionary<string, object> root)
        {
            root = null;
            if (text == null)
            {
                root = new Dictionary<string, object>();
                return true;
            }
            // Claude Code가 읽지 못하는 느슨한 JSON(작은따옴표 등)은 고쳐 쓰지 않고 거부한다(5.1 2).
            if (!Json.IsStrict(text)) return false;
            try
            {
                root = Json.Parse(text) as Dictionary<string, object>;
                // 다시 쓸 수 없는 값(예: "\/Date(1)\/"는 날짜로 읽혀 Serialize에서 실패)이 있으면 거부한다.
                if (root != null) Json.Serialize(root);
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            return root != null;
        }

        private static string CommandOf(Dictionary<string, object> root, out Dictionary<string, object> statusLine)
        {
            object raw, command;
            root.TryGetValue("statusLine", out raw);
            statusLine = raw as Dictionary<string, object>;
            if (statusLine == null) return null;
            statusLine.TryGetValue("command", out command);
            return command as string;
        }

        // 5.1 6: 2칸 들여쓰기, 원래 줄바꿈(LF/CRLF)과 끝 줄바꿈 유무를 따른다. 새 파일은 LF, 끝 줄바꿈 있음.
        private static string Format(Dictionary<string, object> root, string originalText)
        {
            string text = Json.Serialize(root);
            if (originalText == null || originalText.EndsWith("\n")) text += "\n";
            if (originalText != null && originalText.Contains("\r\n")) text = text.Replace("\n", "\r\n");
            return text;
        }

        private static bool SamePath(string commandPath, string exePath)
        {
            return string.Equals(commandPath, StatusLineCommand.ToBashPath(exePath), StringComparison.OrdinalIgnoreCase);
        }

        private static SettingsPlan Result(SettingsOutcome outcome, string oldCommand, string newCommand, string newText)
        {
            var plan = new SettingsPlan();
            plan.Outcome = outcome;
            plan.OldCommand = oldCommand;
            plan.NewCommand = newCommand;
            plan.NewText = newText;
            return plan;
        }
    }
}
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `86 run, 0 failed`.
- [x] **Step 5: 검토** (공통). 검토 초점: 사용자 settings.json을 깨뜨릴 수 있는 경로(형식 손실, BOM, 줄바꿈, 동시 수정, 백업 누락), 5.1 표·5.2 규칙과 테스트의 대응, 복합 명령 판별이 안전한 쪽으로만 틀리는지.
- [x] **Step 6: 마무리** — 커밋 메시지 예:

```
feat: settings.json statusline 연결·해제 로직 추가

- 연결 명령 해석과 생성: "<exe>" --statusline, { "<exe>" --tee || cat; } | 원래 명령
- 따옴표 밖 &, |, ;, 줄바꿈이 있는 명령은 자동 연결 거부
- 해제는 현재 명령에서 접두사만 떼어 원복(원래 값 별도 저장 없음)
- 쓰기 전 백업(원본 영구 보관, 시각 백업 최근 10개), BOM 없는 UTF-8, 원래 줄바꿈, 원자적 교체
- 읽은 뒤 파일이 바뀌었으면 쓰지 않음
```

---

## C8. Git Bash 확인

**결정:** 설계서 5.1 1(16장 3번, 2026-12-15). 후보 다섯 가지 중 하나라도 `bash.exe`가 실제로 있으면 찾은 것으로 본다. 순서는 돌려줄 경로를 정할 뿐, 판단(찾음/못 찾음)은 순서와 상관없다.

**Files:**
- Modify: `src/ClaudeSettings.cs` (끝에 `GitBash` 클래스 추가)
- Create: `tests/GitBashTests.cs`

**Interfaces (Produces):** `GitBash.Find(string settingsEnvPath, Func<string, string> getEnv, Func<string, string> gitInstallPath, Func<string, bool> fileExists)` → bash.exe 경로 또는 null(null이면 5.1 1에 따라 자동 연결 거부).
- `settingsEnvPath`: 대상 settings.json의 `env.CLAUDE_CODE_GIT_BASH_PATH` 값(없으면 null). T7의 연결 메뉴가 5.1 2에서 읽은 글을 `GitBash.PathFromSettings(string settingsText)`에 넣어 얻는다. 이 함수는 글이 null(파일 없음)이거나, JSON이 깨졌거나, 값이 문자열이 아니거나, 키가 없으면 null을 돌려준다(5.1 1: 이 후보만 건너뜀).
- `gitInstallPath(hive)`: `"HKEY_LOCAL_MACHINE"`·`"HKEY_CURRENT_USER"`의 `SOFTWARE\GitForWindows` `InstallPath` 값(없으면 null).
- 실제 호출: `GitBash.Find(settingsEnvPath, Environment.GetEnvironmentVariable, GitBash.RegistryInstallPath, File.Exists)`. 빌드에 `/platform` 지정이 없어(anycpu) 64비트 Windows에서는 64비트 프로세스로 돌고, 레지스트리도 64비트 쪽을 읽는다(64비트 Git이 쓰는 위치).

- [x] **Step 1: 테스트 작성 — `tests/GitBashTests.cs`**

```csharp
using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    public static class GitBashTests
    {
        private static Func<string, string> Env(params string[] pairs)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i + 1 < pairs.Length; i += 2) values[pairs[i]] = pairs[i + 1];
            return name =>
            {
                string value;
                return values.TryGetValue(name, out value) ? value : null;
            };
        }

        private static Func<string, bool> Files(params string[] existing)
        {
            var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
            return path => set.Contains(path);
        }

        private static readonly Func<string, string> NoRegistry = hive => null;

        [Test]
        public static void ConfiguredPathWins()
        {
            Assert.Equal(@"D:\Git\bin\bash.exe",
                GitBash.Find(@"D:\Git\bin\bash.exe", Env(), NoRegistry, Files(@"D:\Git\bin\bash.exe", @"C:\Program Files\Git\bin\bash.exe")), "settings env");
            Assert.Equal(@"D:/Git/bin/bash.exe",
                GitBash.Find(@"D:/Git/bin/bash.exe", Env(), NoRegistry, Files(@"D:/Git/bin/bash.exe")), "forward-slash full path accepted");
            Assert.Equal(@"E:\Git\bin\bash.exe",
                GitBash.Find(null, Env("CLAUDE_CODE_GIT_BASH_PATH", "\"E:\\Git\\bin\\bash.exe\""), NoRegistry, Files(@"E:\Git\bin\bash.exe")), "user env, quotes trimmed");
        }

        [Test]
        public static void ConfiguredButMissingFallsBackToOtherCandidates()
        {
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(@"D:\Gone\bash.exe", Env("ProgramFiles", @"C:\Program Files"), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "any candidate counts");
        }

        [Test]
        public static void FoundFromRegistryOrGitOnPath()
        {
            Func<string, string> registry = hive => hive == "HKEY_CURRENT_USER" ? @"D:\Tools\Git\" : null;
            Assert.Equal(@"D:\Tools\Git\bin\bash.exe",
                GitBash.Find(null, Env(), registry, Files(@"D:\Tools\Git\bin\bash.exe")), "registry InstallPath");
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"C:\Windows;C:\Program Files\Git\cmd"), NoRegistry, Files(@"C:\Program Files\Git\cmd\git.exe", @"C:\Program Files\Git\bin\bash.exe")), "Git\\cmd");
            Assert.Equal(@"D:\PortableGit\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"D:\PortableGit\mingw64\bin\"), NoRegistry, Files(@"D:\PortableGit\mingw64\bin\git.exe", @"D:\PortableGit\bin\bash.exe")), "mingw64\\bin");
        }

        [Test]
        public static void FallsBackToDefaultInstallFolders()
        {
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe", GitBash.Find(null, Env("ProgramFiles", @"C:\Program Files"), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "Program Files");
            Assert.Equal(@"C:\Users\nas\AppData\Local\Programs\Git\bin\bash.exe", GitBash.Find(null, Env("LOCALAPPDATA", @"C:\Users\nas\AppData\Local"), NoRegistry, Files(@"C:\Users\nas\AppData\Local\Programs\Git\bin\bash.exe")), "per-user install");
        }

        [Test]
        public static void SettingsEnvValueIsReadSafely()
        {
            Assert.Equal(@"D:\Git\bin\bash.exe", GitBash.PathFromSettings("{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":\"D:\\\\Git\\\\bin\\\\bash.exe\"}}"), "value");
            Assert.Equal(@"D:\Git\bin\bash.exe", GitBash.PathFromSettings("\uFEFF{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":\"D:\\\\Git\\\\bin\\\\bash.exe\"}}"), "BOM");
            Assert.Null(GitBash.PathFromSettings(null), "no file");
            Assert.Null(GitBash.PathFromSettings("{ broken"), "broken JSON");
            Assert.Null(GitBash.PathFromSettings("{\"env\":{\"CLAUDE_CODE_GIT_BASH_PATH\":5}}"), "not a string");
            Assert.Null(GitBash.PathFromSettings("{\"env\":[]}"), "env not an object");
            Assert.Null(GitBash.PathFromSettings("{}"), "no env");
            Assert.Null(GitBash.PathFromSettings("[]"), "root not an object");
            Assert.Null(GitBash.PathFromSettings("{env:{'CLAUDE_CODE_GIT_BASH_PATH':'D:\\x\\bash.exe'}}"), "loose JSON Claude Code cannot read");
        }

        [Test]
        public static void NotFound()
        {
            Func<string, string> brokenRegistry = hive => "not a path |<>";
            Assert.Null(GitBash.Find("", Env("PATH", @"C:\Windows;;""C:\bad|dir"""), brokenRegistry, Files()), "no Git Bash, odd values ignored");
            Assert.Null(GitBash.Find(null, Env("PATH", @"C:\cygwin64\bin;C:\msys64\usr\bin;C:\Tools"), NoRegistry,
                Files(@"C:\cygwin64\bin\git.exe", @"C:\cygwin64\bin\bash.exe", @"C:\msys64\usr\bin\git.exe", @"C:\msys64\usr\bin\bash.exe", @"C:\Tools\git.exe", @"C:\bin\bash.exe")),
                "git.exe outside a Git for Windows layout is not Git Bash");
            Assert.Null(GitBash.Find(@"rel\bash.exe", Env("CLAUDE_CODE_GIT_BASH_PATH", @"C:rel\bash.exe", "PATH", @"cmd;\Git\cmd"), NoRegistry,
                Files(@"rel\bash.exe", @"C:rel\bash.exe", @"cmd\git.exe", @"bin\bash.exe", @"\Git\cmd\git.exe", @"\Git\bin\bash.exe")),
                "relative paths are not candidates");
            Assert.Null(GitBash.Find(null, Env(), NoRegistry, Files(@"C:\Program Files\Git\bin\bash.exe")), "no ProgramFiles variable: no made-up default");
            Func<string, bool> throwing = path => { throw new UnauthorizedAccessException(); };
            Assert.Null(GitBash.Find(@"D:\Git\bin\bash.exe", Env("PATH", @"C:\Git\cmd", "ProgramFiles", @"C:\Program Files"), NoRegistry, throwing), "fileExists errors are skipped");
            Func<string, bool> longPathOk = path => path.EndsWith("git.exe") || path == @"C:\Program Files\Git\bin\bash.exe";
            Assert.Equal(@"C:\Program Files\Git\bin\bash.exe",
                GitBash.Find(null, Env("PATH", @"C:\" + new string('a', 300) + @"\cmd", "ProgramFiles", @"C:\Program Files"), NoRegistry, longPathOk), "too long PATH entry skipped without error");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `GitBash`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/ClaudeSettings.cs` 끝(네임스페이스 안)에 추가** — 파일 맨 위 `using` 목록에 `using Microsoft.Win32;`를 한 줄 추가한다(`System.Collections.Generic`·`System.IO`는 C7에서 이미 있음).

```csharp
    // 설계서 5.1 1(16장 3번 결정). 후보 중 하나라도 bash.exe가 있으면 그 경로, 없으면 null.
    public static class GitBash
    {
        public static string Find(string settingsEnvPath, Func<string, string> getEnv, Func<string, string> gitInstallPath, Func<string, bool> fileExists)
        {
            foreach (string candidate in Candidates(settingsEnvPath, getEnv, gitInstallPath, fileExists))
            {
                if (candidate != null && SafeExists(fileExists, candidate)) return candidate;
            }
            return null;
        }

        // 5.1 1: settings.json의 env.CLAUDE_CODE_GIT_BASH_PATH. 없거나 읽을 수 없으면 null(이 후보만 건너뜀).
        public static string PathFromSettings(string settingsText)
        {
            if (string.IsNullOrWhiteSpace(settingsText)) return null;
            try
            {
                string text = settingsText.TrimStart('\uFEFF');
                // Claude Code가 읽지 못하는 느슨한 JSON이면 그 env 값은 Claude Code에 없는 값이다(5.1 1-1, 5.1 2).
                if (!Json.IsStrict(text)) return null;
                var root = Json.Parse(text) as IDictionary<string, object>;
                if (root == null) return null;
                object env;
                if (!root.TryGetValue("env", out env)) return null;
                var values = env as IDictionary<string, object>;
                if (values == null) return null;
                object value;
                if (!values.TryGetValue("CLAUDE_CODE_GIT_BASH_PATH", out value)) return null;
                return value as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string RegistryInstallPath(string hive)
        {
            try
            {
                return Registry.GetValue(hive + @"\SOFTWARE\GitForWindows", "InstallPath", null) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IEnumerable<string> Candidates(string settingsEnvPath, Func<string, string> getEnv, Func<string, string> gitInstallPath, Func<string, bool> fileExists)
        {
            // 1. CLAUDE_CODE_GIT_BASH_PATH: settings.json env, 환경변수(UsageBar 프로세스가 받은 값)
            yield return Clean(settingsEnvPath);
            yield return Clean(getEnv("CLAUDE_CODE_GIT_BASH_PATH"));
            // 2. 레지스트리 GitForWindows InstallPath
            foreach (string hive in new[] { "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER" })
            {
                yield return Under(Clean(gitInstallPath(hive)), @"bin\bash.exe");
            }
            // 3. PATH의 git.exe에서 거슬러 찾은 Git 폴더
            foreach (string entry in (getEnv("PATH") ?? "").Split(';'))
            {
                string dir = Clean(entry);
                if (dir == null) continue;
                dir = dir.TrimEnd('\\');
                string git = Under(dir, "git.exe");
                if (git == null || !SafeExists(fileExists, git)) continue;
                yield return Under(GitRoot(dir), @"bin\bash.exe");
            }
            // 4·5. 기본 설치 폴더
            yield return Under(Clean(getEnv("ProgramFiles")), @"Git\bin\bash.exe");
            yield return Under(Clean(getEnv("LOCALAPPDATA")), @"Programs\Git\bin\bash.exe");
        }

        // 완전한 경로만 후보로 본다(5.1 1, C8 검토). 상대 경로는 UsageBar와 Claude Code의 현재 폴더가 달라 잘못 판정할 수 있다.
        private static string Clean(string value)
        {
            if (value == null) return null;
            value = value.Trim().Trim('"').Trim();
            return IsFullPath(value) ? value : null;
        }

        // C:\…, C:/…, \\서버\…, //서버/… 만 완전한 경로다(Path.IsPathRooted는 C:rel·\rel도 참으로 본다).
        private static bool IsFullPath(string value)
        {
            if (value.Length >= 3 && char.IsLetter(value[0]) && value[1] == ':' && (value[2] == '\\' || value[2] == '/')) return true;
            return value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal);
        }

        // 경로에 쓸 수 없는 글자가 있으면 null(Path.Combine 예외를 막는다).
        private static string Under(string dir, string relative)
        {
            if (dir == null) return null;
            try
            {
                return Path.Combine(dir, relative);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static bool SafeExists(Func<string, bool> fileExists, string path)
        {
            try
            {
                return fileExists(path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // 5.1 1-3의 두 경우만: ...\Git\cmd, ...\Git\mingw64\bin → ...\Git. 그 밖의 bin(Cygwin·MSYS2 등)은 Git Bash로 보지 않는다.
        private static string GitRoot(string dir)
        {
            try
            {
                string name = Path.GetFileName(dir);
                string parent = Path.GetDirectoryName(dir);
                if (parent == null) return null;
                if (string.Equals(name, "cmd", StringComparison.OrdinalIgnoreCase)) return parent;
                if (string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetFileName(parent), "mingw64", StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(parent);
                return null;
            }
            catch (Exception)
            {
                return null;   // 경로에 쓸 수 없는 글자, 너무 긴 경로 등
            }
        }
    }
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `92 run, 0 failed`.
- [x] **Step 5: 이 PC 경로와 맞춰 보기** — V3에서 확인한 이 PC 값(레지스트리 `InstallPath` = `C:\Program Files\Git`, PATH에 `Git\cmd\git.exe`·`Git\mingw64\bin\git.exe`, `CLAUDE_CODE_GIT_BASH_PATH` 없음)을 규칙에 대입하면 2번(레지스트리) 후보 `C:\Program Files\Git\bin\bash.exe`로 찾힌다. 검토 보고에 적는다. 실제 호출은 T7의 연결 메뉴에서 한다.
- [x] **Step 6: 검토** (공통). 검토 초점: 5.1 1의 후보 다섯 가지를 모두 보는지, `PathFromSettings`가 깨진 설정에도 null로 넘어가는지, 이상한 값(빈 값, 따옴표, 경로에 못 쓰는 글자)에 예외 없이 넘어가는지, 찾지 못했을 때 null(자동 연결 거부)로 가는지.
- [x] **Step 7: 마무리** — 커밋 메시지 예:

```
feat: Git Bash 설치 확인 추가

- CLAUDE_CODE_GIT_BASH_PATH(settings.json env, 프로세스 환경변수), GitForWindows 레지스트리, PATH의 git, 기본 설치 폴더 중 하나라도 bash.exe가 있으면 찾은 것으로 판단
- 찾지 못하면 자동 연결을 거부할 수 있게 null 반환
```

---

## C9. 자동 실행

**Files:**
- Create: `src/AutoStart.cs`, `tests/AutoStartTests.cs`

**Interfaces (Produces):** `AutoStart.RunKeyPath`, `AutoStart.ApprovedKeyPath`, `AutoStart.ValueName`("UsageBar"), `AutoStart.IsEnabled(RegistryKey root, string exePath)` → bool(등록된 경로가 exePath와 다르면 false), `AutoStart.Enable(RegistryKey root, string exePath)`, `AutoStart.Disable(RegistryKey root)`. 실제 호출은 `root = Registry.CurrentUser`, 테스트는 임시 하위 키를 root로 쓴다.

- [x] **Step 1: 테스트 작성 — `tests/AutoStartTests.cs`**

```csharp
using System;
using Microsoft.Win32;

namespace UsageBar.Tests
{
    public static class AutoStartTests
    {
        private const string TestRoot = @"Software\UsageBarTests";
        private const string Exe = @"C:\사용자\홍 길동\UsageBar\UsageBar.exe";

        private static RegistryKey NewRoot()
        {
            return Registry.CurrentUser.CreateSubKey(TestRoot + @"\" + Guid.NewGuid().ToString("N"));
        }

        private static void Drop(RegistryKey root)
        {
            string name = root.Name.Substring(@"HKEY_CURRENT_USER\".Length);
            root.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(name, false);
            using (RegistryKey parent = Registry.CurrentUser.OpenSubKey(TestRoot))
            {
                if (parent != null && parent.SubKeyCount == 0 && parent.ValueCount == 0) Registry.CurrentUser.DeleteSubKey(TestRoot, false);
            }
        }

        [Test]
        public static void EnableWritesQuotedPathAndDisableRemovesIt()
        {
            RegistryKey root = NewRoot();
            try
            {
                Assert.False(AutoStart.IsEnabled(root, Exe), "initially off");
                AutoStart.Disable(root);   // 키가 없어도 예외 없음
                AutoStart.Enable(root, Exe);
                Assert.Null(root.OpenSubKey(AutoStart.ApprovedKeyPath), "enable does not create the StartupApproved key");
                AutoStart.Disable(root);
                AutoStart.Enable(root, Exe);
                using (RegistryKey run = root.OpenSubKey(AutoStart.RunKeyPath))
                {
                    Assert.Equal("\"" + Exe + "\"", (string)run.GetValue(AutoStart.ValueName), "quoted path (Korean and space)");
                }
                Assert.True(AutoStart.IsEnabled(root, Exe), "on");
                Assert.False(AutoStart.IsEnabled(root, @"D:\Moved\UsageBar.exe"), "another exe path is not auto-started");
                AutoStart.Enable(root, @"D:\Moved\UsageBar.exe");
                Assert.True(AutoStart.IsEnabled(root, @"D:\Moved\UsageBar.exe"), "enable overwrites with the current path");
                Assert.False(AutoStart.IsEnabled(root, Exe), "old path no longer registered");
                using (RegistryKey run = root.OpenSubKey(AutoStart.RunKeyPath, true))
                {
                    run.SetValue(AutoStart.ValueName, Exe);   // 따옴표 없이 등록된 값도 같은 경로로 본다
                }
                Assert.True(AutoStart.IsEnabled(root, Exe.ToUpperInvariant()), "unquoted, case-insensitive");
                AutoStart.Disable(root);
                Assert.False(AutoStart.IsEnabled(root, Exe), "off again");
            }
            finally
            {
                Drop(root);
            }
        }

        [Test]
        public static void TaskManagerDisabledStateIsReflectedAndCleared()   // (결정 4)
        {
            RegistryKey root = NewRoot();
            try
            {
                AutoStart.Enable(root, Exe);
                using (RegistryKey approved = root.CreateSubKey(AutoStart.ApprovedKeyPath))
                {
                    approved.SetValue(AutoStart.ValueName, new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 }, RegistryValueKind.Binary);
                }
                Assert.False(AutoStart.IsEnabled(root, Exe), "disabled in Task Manager shows unchecked");
                AutoStart.Enable(root, Exe);
                Assert.True(AutoStart.IsEnabled(root, Exe), "enabling clears the disabled state");
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.Equal((byte)2, ((byte[])approved.GetValue(AutoStart.ValueName))[0], "marked enabled");
                }
                byte[] enabledState = { 2, 0, 0, 0, 9, 9, 9, 9, 9, 9, 9, 9 };
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath, true))
                {
                    approved.SetValue(AutoStart.ValueName, enabledState, RegistryValueKind.Binary);
                }
                AutoStart.Enable(root, Exe);
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.BytesEqual(enabledState, (byte[])approved.GetValue(AutoStart.ValueName), "already enabled value left as is");
                }
                AutoStart.Disable(root);
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.Null(approved.GetValue(AutoStart.ValueName), "disable removes the StartupApproved value");
                }
            }
            finally
            {
                Drop(root);
            }
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `AutoStart`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/AutoStart.cs`**

```csharp
using System;
using Microsoft.Win32;

namespace UsageBar
{
    // 설계서 10장, 6.5
    public static class AutoStart
    {
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        public const string ValueName = "UsageBar";

        // 작업 관리자에서 '사용 안 함'이면 StartupApproved 값의 첫 바이트가 홀수(보통 03)다.
        // 등록된 경로가 지금 exe와 다르면(exe를 옮김·다른 복사본) 이 exe는 자동 실행되지 않으므로 꺼진 것으로 본다(10장, C9 검토).
        public static bool IsEnabled(RegistryKey root, string exePath)
        {
            using (RegistryKey run = root.OpenSubKey(RunKeyPath))
            {
                string registered = run == null ? null : run.GetValue(ValueName) as string;
                if (registered == null) return false;
                if (!string.Equals(registered.Trim().Trim('"'), exePath, StringComparison.OrdinalIgnoreCase)) return false;
            }
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath))
            {
                byte[] state = approved == null ? null : approved.GetValue(ValueName) as byte[];
                return state == null || state.Length == 0 || (state[0] & 1) == 0;
            }
        }

        public static void Enable(RegistryKey root, string exePath)
        {
            using (RegistryKey run = root.CreateSubKey(RunKeyPath))
            {
                run.SetValue(ValueName, "\"" + exePath + "\"", RegistryValueKind.String);
            }
            // 결정 4: '사용 안 함'으로 꺼 둔 상태면 '사용'으로 되돌린다. 그러지 않으면 켜도 실제로 시작되지 않는다.
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath, true))
            {
                if (approved == null) return;
                byte[] state = approved.GetValue(ValueName) as byte[];
                if (state != null && state.Length > 0 && (state[0] & 1) == 1)
                    approved.SetValue(ValueName, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
            }
        }

        public static void Disable(RegistryKey root)
        {
            using (RegistryKey run = root.OpenSubKey(RunKeyPath, true))
            {
                if (run != null) run.DeleteValue(ValueName, false);
            }
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath, true))
            {
                if (approved != null) approved.DeleteValue(ValueName, false);
            }
        }
    }
}
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `94 run, 0 failed`. 테스트 뒤 `HKCU\Software\UsageBarTests` 키가 남지 않았는지 확인: `cmd //c "reg query HKCU\Software\UsageBarTests"` → 찾을 수 없다는 오류가 나와야 한다.
- [x] **Step 5: 검토** (공통). 검토 초점: 실제 HKCU Run 키를 테스트가 건드리지 않는지, 10장·6.5와 맞는지.
- [x] **Step 6: 마무리** — 커밋 메시지 예:

```
feat: Windows 시작 시 자동 실행 등록 추가

- HKCU Run의 UsageBar 값에 따옴표로 감싼 exe 경로 등록·삭제
- 작업 관리자 '사용 안 함' 상태를 체크 표시에 반영하고, 켤 때 '사용'으로 되돌림
```

---

## 2단계 끝

- [x] `cmd //c .\\build.cmd && dist/tests.exe` → `94 run, 0 failed`.
- [x] 전체 계획의 C1~C9가 모두 체크되었는지 확인하고 T0(3단계 세부 계획 작성)으로 넘어간다.
