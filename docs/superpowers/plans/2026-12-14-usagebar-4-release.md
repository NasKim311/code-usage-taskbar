# 4단계: 배포

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`. 3단계(T1~T7, T8은 실사용 중 확인으로 미룸)가 끝난 뒤 시작한다. 작업 항목마다 CLAUDE.md 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** GitHub 공개 저장소 `https://github.com/NasKim311/code-usage-taskbar`에서 누구나 `UsageBar.exe`를 받아 쓰거나 직접 빌드할 수 있게 한다(11.2). 첫 배포는 `v0.1.0`이다.

**파일과 맡는 일:**

| 파일 | 맡는 일 | 작업 항목 |
|---|---|---|
| `README.md`, `README.en.md` | 설치·연결·수동 설정·제거, 정책·개인정보, 알려진 한계, 비공식 고지(11.2, 11.3) | R1 |
| `docs/images/preview.png`, `spikes/ReadmePreview.cs` | README 예시 그림과 그것을 그리는 도구(예시 값, 실제 화면 캡처 아님, 확인 9) | R1 |
| `LICENSE` | MIT, `Copyright (c) 2026 NasKim311`(11.2) | R2 |
| `src/AppInfo.cs`, `tests/AppInfoTests.cs` | 버전·저장소 주소 한 곳, exe 속성 값(확인 1) | R3 |
| `src/Localization.cs`, `src/AppMenu.cs` | 정보 창에 버전·주소를 더한다(6.5, 확인 2) | R3 |
| `assets/app.ico`, `spikes/IconMaker.cs` | 앱 아이콘과 그것을 그리는 도구(11.1, 확인 3) | R3 |
| `.github/workflows/build.yml`, `.github/release-notes.md` | 빌드·테스트, 태그 푸시 때 Release(11.2, 확인 5~8) | R4 |

**외부 공개 작업은 Nas가 한다:** `git push`, 태그 푸시, 커밋 작성자 다시 쓰기, Release 지우기, GitHub 설정 변경은 모두 Nas가 직접 한다. Claude Code는 명령을 준비하고 결과를 함께 확인한다. GitHub의 실행 결과를 `gh`로 읽는 것도 Nas가 허락한 때만 한다.

**공통 명령 (Git Bash, 레포 루트):** 3단계와 같다. `cmd //c .\\build.cmd` → `[build] ok`, `dist/tests.exe` → `N run, 0 failed`. 확인 도구는 `(cd spikes && cmd //c .\\build.cmd)` → `[spikes] ok`. `CVT1108`·`CS1583`으로 실패하면 다시 실행한다.

**표시:** `(확인 n)`은 이 계획을 쓰며 나온 n번째 사항(아래 "확인 사항")을 따른 부분이다.

**계획 검증:** R0(2026-12-17)에 R3의 `src/AppInfo.cs`·`tests/AppInfoTests.cs`·정보 창 문구 변경을 레포 밖 임시 폴더에서 빌드·테스트했다. 빌드 성공, 135개 통과(새 테스트 3개 포함). 워크플로의 버전 추출 명령(`sed`)도 같은 파일에서 `0.1.0`을 돌려줬다. `actions/checkout`의 최신 태그는 `v7.0.1`(커밋 `3d3c42e5aac5ba805825da76410c181273ba90b1`)이었다.

**작업 항목 공통 마지막 두 단계** (3단계 문서와 같다)
- **검토:** reviewer → review-checker 순서로 부른다. Nas에게 보고하고 Nas가 정한 수정만 반영한다.
- **마무리:** 이 문서의 단계와 전체 계획의 작업 항목을 체크하고 커밋 메시지를 준다(꼬리 줄 없음).

## 확인 사항 (R0)

16장 5~9번은 2026-12-17 Nas가 추천안대로 정해 설계서에 반영했다(6.5, 11.1, 11.2). 아래는 이 계획을 쓰며 새로 나온, 설계서에 없던 사항이다. 2026-12-17 Nas가 모두 추천안대로 정했고 설계서에 반영했다(반영한 장은 각 줄 끝).

| 번호 | 사항 | 결정(추천안대로, 2026-12-17) |
|---|---|---|
| 1 | 버전을 적는 곳과 작업 항목 | `src/AppInfo.cs` 한 곳에 `Version`(`0.1.0`)과 `RepoUrl`을 두고, exe 속성(파일 버전 `0.1.0.0`, 제품 버전 `0.1.0`, 저작권 표기)도 이 값에서 만든다. 아이콘과 함께 exe에 들어가는 정보라 R3에서 한다(R3 이름을 "앱 아이콘·버전 정보"로). 3장 소스 표, 11.2 |
| 2 | 정보 창의 저장소 주소 | 누르는 링크 없이 글자로만 보인다. 앱이 브라우저를 여는 일이 없게 해 2장의 "네트워크 통신 없음"과 헷갈리지 않게 한다. 대화상자는 Ctrl+C로 내용을 복사할 수 있다. 6.5 |
| 3 | 아이콘 만드는 방법 | `spikes/IconMaker.cs`(GDI+)로 16·20·24·32·40·48·64·256px를 그려 `assets/app.ico` 하나로 저장한다. 도구도 커밋해 다시 만들 수 있게 한다. 11.1 |
| 4 | 커밋 작성자 다시 쓰기 시점 | 전체 계획은 R5였지만 R4 첫 단계로 앞당긴다. R4 확인에는 푸시가 필요하므로 그 전에 바꿔야 강제 푸시가 한 번으로 끝난다. 그때까지는 푸시하지 않는다. 작성자 설정은 이 레포에만 한다(전역 설정을 바꾸지 않아 회사 작업에는 영향 없음). 11.2 |
| 5 | GitHub Actions 구성 | main 푸시, PR, `v*` 태그 푸시 때 실행한다. 외부 action은 `actions/checkout` 하나만 쓰고 커밋 SHA로 고정한다. Release는 러너에 있는 `gh`로 만든다. 빌드 작업은 읽기 권한만, Release 작업만 쓰기 권한을 받는다. 11.2 |
| 6 | 태그 검사 | 태그의 `주.부.수`가 `AppInfo.Version`과 다르면 Release를 만들지 않고 실패한다. `-`가 붙은 태그(예: `v0.1.0-rc.1`)는 시험 배포(Pre-release)로 만든다. 11.2 |
| 7 | R4 시험 배포 | `v0.1.0-rc.1` 태그로 시험 배포를 만들어 받은 exe와 해시를 확인한 뒤 Release와 태그를 지운다. 정식 `v0.1.0`은 R5 마지막에 Nas가 푸시한다. 11.2 |
| 8 | Release 설명 | 고정 문구 파일 `.github/release-notes.md`(한/영): README 안내, SmartScreen 경고 넘기는 법, `certutil`로 SHA256 확인하는 법. 11.2 |
| 9 | README 그림 | 실제 화면 캡처 대신 제품 그리기 코드(`BarPainter`)로 그린 예시 값 그림 한 장(`docs/images/preview.png`, 도구 `spikes/ReadmePreview.cs`, 2026-12-21 문구 맞춤). 개인 화면(열린 앱·알림 아이콘)이 드러나지 않는다. 11.2 |
| 10 | 공개 저장소에 남길 폴더 | `spikes/`(확인 도구)와 `docs/superpowers/`(설계서·계획)를 그대로 남긴다. 계획 문서가 확인 도구를 가리키고, exe에는 들어가지 않는다. README 개발 부분에 한 줄로 알린다. 11.2 |

---

## R1. README

**Files:**
- Create: `README.md`(한국어), `README.en.md`(영어), `docs/images/preview.png`, `spikes/ReadmePreview.cs`
- Modify: `spikes/build.cmd`(ReadmePreview 한 줄)

권장 노력: **high**(정책 설명이 들어가 3단계 검토를 거친다).

- [x] **Step 1: 예시 그림 만들기** (2026-12-21 새 디자인 넓음 형태로 다시 만듦, Nas 확인) — `spikes/ReadmePreview.cs`가 RenderSheet와 같은 제품 그리기 코드(`BarPainter`)로 다크(81%·59%)·라이트(32%·12%) 넓음 형태를 배율 200%로 그려 `docs/images/preview.png`에 저장한다. 다시 만들 때는 `(cd spikes && cmd //c .\\build.cmd)` 뒤 `spikes/bin/ReadmePreview.exe docs/images/preview.png`(레포 루트에서, 출력 경로는 꼭 준다). 실제 사용량·화면 캡처를 쓰지 않는다(확인 9). Nas가 그림을 본다.
- [x] **Step 2: `README.md` 쓰기** (2026-12-17 작성, 2026-12-21 새 디자인·R1 검토 결정 반영: "보이는 것" 절과 패널, 색 단계와 `warn`·`danger` 뜻, 지적 1~8) — 아래 차례. 값은 설계서에서 그대로 가져오고 지어내지 않는다.
  1. 한 줄 소개, 예시 그림, 비공식 고지("Anthropic과 관계없는 비공식 프로그램", 2장 5)
  2. 보이는 것: 5시간·7일 사용률과 남은 시간, 색 단계(6.2, 6.3), 툴팁(6.4)
  3. 요구 사항: Windows 10 22H2 / Windows 11 22H2 이상 x64(1장), 내장 .NET Framework 4.8, Claude Code 구독 로그인(API 키·Bedrock 등은 값이 없음), Git for Windows(statusline 실행 셸, 5.1)
  4. 설치: Releases에서 `UsageBar.exe` 받기, `certutil -hashfile UsageBar.exe SHA256`으로 `SHA256SUMS.txt`와 비교, 권장 위치(3장)에 두기, SmartScreen "추가 정보 → 실행", 첫 실행 안내 창(6.6)
  5. statusline 연결: 메뉴로 연결(5.1), 바뀌는 것(settings.json의 `statusLine.command`를 감싸는 형식), 백업 위치와 보관 규칙, 연결 해제(5.2), 경로 불일치와 다시 연결(5.3)
  6. 수동 설정: 메뉴가 거부하는 경우(5.1의 거부 조건)와 직접 적는 명령 형식
  7. 사용법: 우클릭 메뉴 항목(6.5), 메뉴를 여는 두 번째 방법(한 번 더 실행), 계정을 바꾼 뒤 "표시 초기화", config.json 항목(9장)
  8. 정책·개인정보: 공식 `rate_limits`만 읽음, 네트워크 통신 없음, 저장하는 것(usage.json 항목, 4.2)과 위치, 오류 기록(error.log)
  9. 알려진 한계(1장)
  10. 문제 해결: settings.json 복구(최근 백업부터, 처음 상태는 `settings.json.original`), 미니 창이 안 보일 때(자리 없음·전체 화면, 7.2)
  11. 제거(11.3): 연결 해제 → 자동 실행 해제 → 종료 → exe와 `%LOCALAPPDATA%\UsageBar` 삭제
  12. 직접 빌드: `build.cmd`(PowerShell·SDK 불필요), `dist\tests.exe`, `spikes/`와 `docs/superpowers/`는 개발 기록(확인 10)
  13. 라이선스(MIT), 상표 고지
- [x] **Step 3: `README.en.md` 쓰기** (2026-12-21 한국어판과 같은 내용으로 고침, 줄 수 같음) — 같은 차례와 내용의 영어판. 두 파일 맨 위에 서로 가는 링크를 둔다.
- [x] **Step 4: 대조** (2026-12-21: 툴팁 예시는 TooltipTests 기대값, 패널 상태 이름은 Localization, config 뜻은 9장·6.3과 맞춤) — 두 README의 모든 값(경로, 메뉴 이름, 명령, config 키와 기본값)을 설계서·`src/Localization.cs`와 대조한다. 메뉴·대화상자 이름은 실제 문자열과 같아야 한다.
- [x] **Step 5: 검토, 마무리** (공통)
  - 1차(2026-12-17, 예전 디자인): reviewer 지적 1~9와 상표 문장. 2026-12-21 Nas 결정(추천대로): 1~8은 README 문구로, 9는 그림 도구 출력 경로 필수·새 디자인 그림, 상표 문장 유지(2장 5), exe 이름 거부는 R3 Step 8-1.
  - 2차(2026-12-21, 새 디자인 반영 뒤): reviewer 10건(모두 낮음), review-checker 판단. statusline·정책 문제 없음. Nas 결정(추천대로): README 링크·"statusline 연결" 표현·수동 설정 첫머리·`language` 뜻·"보이는 것" 조건(좁음 자물쇠, 흐림, 패널 위치)·빌드 실패 문장 수정, R5 Step 4에 README 사전 기재 대조, R3 Step 8-1 테스트 보강, Windows 설정 이름을 Windows 11 한국어 문구로(README·설계서 7.4·12.2), 설계서 2장 5 따옴표 정리. 시작 직후 잠깐 보일 수 있는 N/A는 README에 넣지 않음(미확인, 실사용에서 길면 4.2와 함께).

## R2. LICENSE

**Files:**
- Create: `LICENSE`

권장 노력: **medium**(정해진 표준 문구).

- [x] **Step 1: `LICENSE` 쓰기** (2026-12-21) — 아래 전문 그대로(MIT 표준 문구, 저작권자는 11.2).

```
MIT License

Copyright (c) 2026 NasKim311

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

- [x] **Step 2: 검토, 마무리** (공통) — 정해진 표준 문구를 옮기는 일이라 3단계 예외로 Nas가 직접 확인(2026-12-21)

## R3. 앱 아이콘·버전 정보

**Files:**
- Create: `src/AppInfo.cs`, `tests/AppInfoTests.cs`, `spikes/IconMaker.cs`, `assets/app.ico`
- Modify: `src/Localization.cs`(정보 문구, exe 이름 거부 문구), `src/AppMenu.cs`(주석, exe 이름 거부 안내), `src/ClaudeSettings.cs`(exe 이름 검사), `tests/ClaudeSettingsTests.cs`, `spikes/build.cmd`(IconMaker 한 줄), `build.cmd`(아이콘 주석), `README.md`·`README.en.md`(거부 안내)

권장 노력: **medium**(코드는 작고, 아이콘은 Nas가 그림을 보고 정한다).

- [x] **Step 1: 실패하는 테스트 쓰기** — `tests/AppInfoTests.cs`

```csharp
using System.Reflection;
using System.Text.RegularExpressions;

namespace UsageBar.Tests
{
    public static class AppInfoTests
    {
        [Test]
        public static void VersionIsSemVer()
        {
            Assert.True(Regex.IsMatch(AppInfo.Version, @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$"), "주.부.수");
        }

        [Test]
        public static void AssemblyVersionsMatch()
        {
            Assembly asm = typeof(AppInfo).Assembly;
            Assert.Equal(AppInfo.Version + ".0", asm.GetName().Version.ToString(), "AssemblyVersion");
            var file = (AssemblyFileVersionAttribute)asm.GetCustomAttributes(typeof(AssemblyFileVersionAttribute), false)[0];
            Assert.Equal(AppInfo.Version + ".0", file.Version, "FileVersion");
            var info = (AssemblyInformationalVersionAttribute)asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)[0];
            Assert.Equal(AppInfo.Version, info.InformationalVersion, "InformationalVersion");
        }

        [Test]
        public static void AboutShowsVersionAndRepo()
        {
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                Assert.True(t.AboutContent.Contains(AppInfo.Version), "version");
                Assert.True(t.AboutContent.Contains(AppInfo.RepoUrl), "repo url");
            }
        }
    }
}
```

- [x] **Step 2: 빌드 실패 확인** — `cmd //c .\\build.cmd` → `AppInfo`가 없어 `CS0103`으로 실패.
- [x] **Step 3: `src/AppInfo.cs` 쓰기** (확인 1)

```csharp
using System.Reflection;

// exe 속성(자세히 탭)에 보이는 값. 버전은 아래 AppInfo.Version 한 곳에서 가져온다(11.2).
[assembly: AssemblyTitle("UsageBar for Claude Code")]
[assembly: AssemblyProduct("UsageBar for Claude Code")]
[assembly: AssemblyDescription("UsageBar for Claude Code")]
[assembly: AssemblyCopyright("Copyright (c) 2026 NasKim311")]
[assembly: AssemblyVersion(UsageBar.AppInfo.Version + ".0")]
[assembly: AssemblyFileVersion(UsageBar.AppInfo.Version + ".0")]
[assembly: AssemblyInformationalVersion(UsageBar.AppInfo.Version)]

namespace UsageBar
{
    // 버전(SemVer 주.부.수)과 저장소 주소(11.2). 태그 v<Version>을 푸시하면 Release가 만들어지고,
    // GitHub Actions가 태그와 이 값이 같은지 확인한다.
    public static class AppInfo
    {
        public const string Version = "0.1.0";
        public const string RepoUrl = "https://github.com/NasKim311/code-usage-taskbar";
    }
}
```

- [x] **Step 4: 정보 문구 바꾸기** — `src/Localization.cs`의 두 `AboutContent`에서 첫 문단 뒤에 버전과 주소 줄을 넣는다(링크 없이 글자로만, 확인 2). `// ── 정보(6.5). …` 주석은 "버전·주소는 AppInfo(11.2)"로, `src/AppMenu.cs`의 `// 버전·주소는 16장 6·7번 결정 뒤(확인 5)` 주석은 지운다.

```csharp
AboutContent = "Claude Code 구독 사용량(5시간·7일 한도)을 작업표시줄에 표시하는 비공식 프로그램입니다. Anthropic과 관계없습니다.\n\n버전 " + AppInfo.Version + "\n" + AppInfo.RepoUrl + "\n\nexe를 지우거나 옮기기 전에 statusline 연결 해제와 자동 실행 해제를 하세요."
```
```csharp
AboutContent = "An unofficial program that shows Claude Code subscription usage (5-hour and 7-day limits) on the taskbar. Not affiliated with Anthropic.\n\nVersion " + AppInfo.Version + "\n" + AppInfo.RepoUrl + "\n\nBefore deleting or moving the exe, disconnect the statusline and turn off Start with Windows."
```

- [x] **Step 5: 통과 확인** — `cmd //c .\\build.cmd` → `[build] ok`, `dist/tests.exe` → `N run, 0 failed`(모두 통과).
- [x] **Step 6: 아이콘 도구** — `spikes/IconMaker.cs`(확인 3). 어두운 둥근 사각형 바탕에 가로 막대 두 줄(위 5시간 파랑 `#0078D4 → #60CDFF`, 아래 7일 초록 `#3A9634 → #6CCB5F`, 6.3 새 디자인 다크 막대 색. 작아서 그라데이션이 보이지 않는 크기는 라벨 색 단색 `#60CDFF`·`#6CCB5F`. 빈 부분은 미니 창 막대 바탕)을 그린다(2026-12-21, 새 디자인 색으로 바꿈). 16~32px는 막대와 테두리를 정수 픽셀에 맞춰 흐려지지 않게 한다. 256px는 PNG, 나머지는 32비트 BMP로 한 `.ico`에 담아 `assets/app.ico`로 저장하고, 미리보기(크기별 1배·4배, 다크·라이트 바탕)를 `spikes/bin/icon-preview.png`로 저장한다. 다시 만들 때는 `(cd spikes && cmd //c .\\build.cmd)` 뒤 레포 루트에서 `spikes/bin/IconMaker.exe assets/app.ico spikes/bin/icon-preview.png`(두 인자 필수). 별·꽃 모양과 Claude 주황색은 쓰지 않는다(2장 5, 11.1).
- [x] **Step 7: Nas 확인** (2026-12-21: 막대를 얇고 길게 다듬은 두 번째 그림으로 확정) — 미리보기를 Nas가 보고 정한다. 고칠 점이 있으면 Step 6을 다시 한다.
- [x] **Step 8: exe 확인** — `cmd //c .\\build.cmd` → `[build] ok`(아이콘이 들어간 빌드. 구식 `csc.exe`가 PNG 항목을 거부하면 256px도 BMP로 바꾼다). Nas가 탐색기에서 `dist\UsageBar.exe`의 아이콘과 속성 → 자세히(파일 버전 0.1.0.0, 제품 버전 0.1.0, 저작권)를 보고, 실행해 정보 창에 버전·주소가 보이는지 본다. (2026-12-22: 정식 배포 v0.1.0 exe로 Nas가 아이콘·속성 자세히 탭·정보 창 확인, 정상.)
- [x] **Step 8-1: exe 이름 검사** (결과: `SettingsOutcome.RejectedExeName`·`FlowProblem.ExeName`, `$` 검사 다음에 `StatusLineCommand.IsOurExe`로 검사. R3 검토 결정으로 안내는 "UsageBar를 종료(미니 창 우클릭 → 종료)한 뒤 파일 이름을 UsageBar.exe로 바꾸고 다시 실행하세요. 자동 실행을 켰다면 메뉴에서 다시 켜세요"로, `$` 경로 안내도 같은 방식으로) (R1 검토 결정, 2026-12-21, 5.1 표) — 실행 중인 exe의 파일 이름이 `UsageBar.exe`가 아니면 연결·다시 연결을 거부하고 "파일 이름을 UsageBar.exe로 바꾼 뒤 다시 실행하세요"를 안내한다(`$`·백틱 경로 거부와 같은 방식). 실패하는 테스트를 먼저 쓴다: `UsageBar (1).exe` 경로로 연결 → 거부, 이미 연결된 상태에서 다시 연결(`PathUpdated` 상황) → 거부, 소문자 `usagebar.exe` → 받아들임(기존 인식 `IsOurExe`와 같은 대소문자 무시 비교를 쓴다). 설계서 12.1 ClaudeSettings 줄에 이 경우를 더한다.
- [x] **Step 9: 검토, 마무리** (공통) — reviewer 4건(중간 1, 낮음 3), review-checker가 첫 실행 자동 실행 등록 문제를 더 찾음. 2026-12-21 Nas 결정(추천대로): exe 경로·이름 거부 안내에 종료 단계와 자동 실행 다시 켜기(한/영, README 119·120줄, 설계서 5.1), `build.cmd` 아이콘 주석, 설계서 12.1 AppInfo 줄, Step 6 다시 만드는 명령. Files에 `build.cmd`(주석)·README 두 개 추가.

## R4. GitHub Actions

**Files:**
- Create: `.github/workflows/build.yml`, `.github/release-notes.md`

권장 노력: **high**(커밋 기록 다시 쓰기와 첫 원격 실행이 있다).

- [x] **Step 1: 커밋 작성자 다시 쓰기 (Nas가 실행, 확인 4)** — 그 전에 푸시하지 않는다. (2026-12-22 회사 PC에서 완료: 커밋 43개 모두 NasKim311·noreply, 파일 트리 그대로, 강제 푸시 완료, 결과 커밋 `4452a6d`, 원격 참조는 main 하나. 집 PC는 5를 다음에 집에서 시작할 때 한다.)
  0. 준비(다시 쓰기 전, R4 검토 결정 2026-12-22):
     - 집 PC: `git status`가 깨끗하고 `git fetch origin && git status`에 "앞섬"이 없는지 본다. 올리지 않은 커밋이 있으면 지금 푸시하고 회사 PC에서 받는다. 5가 끝날 때까지 집 PC에서는 작업하지 않는다.
     - 회사 PC: R4 변경(Step 2~4와 이 계획)을 먼저 커밋한다(푸시는 하지 않는다). `git status`에 고친 파일이 없어야 한다(되돌릴 때 쓰는 `reset --hard`가 고친 내용을 지우므로). `git rev-parse origin/main` 값을 적어 둔다.
     - `git ls-remote origin`으로 원격에 main 말고 다른 브랜치·태그가 없는지 본다(있으면 예전 커밋이 남는다). 저장소 화면에서 포크 수를 본다(포크에 남은 기록은 지울 수 없다). Settings → Branches에서 main에 강제 푸시를 막는 규칙이 없는지 본다.
  1. GitHub → Settings → Emails에서 "Keep my email addresses private"를 켜고, 거기 보이는 noreply 주소(`숫자+NasKim311@users.noreply.github.com` 형태)를 확인한다. "Block command line pushes that expose my email"도 켠다(계정에 등록된 메일이 든 커밋을 실수로 푸시하면 거부된다. 이 설정은 계정 전체에 걸리므로, 등록된 개인 메일을 작성자로 쓰는 다른 레포의 푸시도 거부된다. 그런 레포는 그 레포에서 작성자 메일을 noreply로 바꾼다).
  2. 레포 루트에서(Git Bash, `<noreply>`를 1의 주소로 바꿔서):

```bash
git config user.name "NasKim311"
git config user.email "<noreply>"
git branch backup/before-author-rewrite
FILTER_BRANCH_SQUELCH_WARNING=1 git filter-branch --env-filter '
export GIT_AUTHOR_NAME="NasKim311" GIT_AUTHOR_EMAIL="<noreply>"
export GIT_COMMITTER_NAME="NasKim311" GIT_COMMITTER_EMAIL="<noreply>"
' -- main
git log --format='%an <%ae> | %cn <%ce>' main | sort -u
```

  3. 마지막 명령이 한 줄만(`NasKim311 <noreply> | NasKim311 <noreply>`) 보이면 `git push --force-with-lease=main:<0에서 적은 값> origin main`(기대값을 직접 적어, 편집기의 자동 fetch가 있어도 다른 PC의 푸시를 덮어쓰지 않게 한다. 거부되면 다른 PC가 그사이 푸시한 것이니 멈추고 확인한다). 이상하면 푸시하지 말고 `git reset --hard backup/before-author-rewrite`로 되돌린다.
  4. 정리: `git update-ref -d refs/original/refs/heads/main`, `git branch -D backup/before-author-rewrite`(푸시한 결과를 GitHub에서 확인한 뒤).
  5. 집 PC(4 뒤): `git pull` 하지 않는다(예전 기록이 합쳐져 다시 올라간다). 0에서 깨끗했음을 확인했으니 `git fetch origin && git reset --hard origin/main`, 그다음 그 레포에서도 `git config user.name "NasKim311"`, `git config user.email "<noreply>"`를 하고 `git log -1 --format='%an <%ae>'`로 확인한다(집 PC의 전역 작성자 메일이 새 커밋에 드러나지 않게).
  - 알아둘 점: 예전 커밋은 GitHub에서 커밋 번호로 한동안 열릴 수 있고, 이미 받아 간 사람의 사본에는 남는다. 완전히 지우려면 GitHub 지원에 요청해야 한다(2026-12-22 Nas 결정: 요청하지 않음, 저장소 다시 만들기도 하지 않음). 다른 PC 사본은 5대로 맞춘다. 워크플로 파일이 든 커밋 푸시가 거부되면(토큰에 workflow 범위 없음) `gh auth refresh -s workflow`.
- [x] **Step 2: `.github/workflows/build.yml` 쓰기** (확인 5, 6)

```yaml
name: build

on:
  push:
    branches: [main]
    tags: ['v*']
  pull_request:

permissions:
  contents: read

jobs:
  build:
    runs-on: windows-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - name: Build
        shell: cmd
        run: call .\build.cmd
      - name: Test
        shell: cmd
        run: dist\tests.exe

  release:
    if: startsWith(github.ref, 'refs/tags/v')
    needs: build
    runs-on: windows-latest
    timeout-minutes: 15
    permissions:
      contents: write
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - name: Build
        shell: cmd
        run: call .\build.cmd
      - name: Test
        shell: cmd
        run: dist\tests.exe
      - name: Check tag matches AppInfo.Version
        shell: bash
        run: |
          ver="$(sed -n 's/.*const string Version = "\([0-9.]*\)".*/\1/p' src/AppInfo.cs)"
          base="${GITHUB_REF_NAME#v}"
          base="${base%%-*}"
          if [ -z "$ver" ] || [ "$base" != "$ver" ]; then
            echo "tag $GITHUB_REF_NAME does not match AppInfo.Version $ver"
            exit 1
          fi
      - name: Checksums
        shell: bash
        run: cd dist && sha256sum UsageBar.exe > SHA256SUMS.txt && cat SHA256SUMS.txt
      - name: Create release
        shell: bash
        env:
          GH_TOKEN: ${{ github.token }}
        run: |
          pre=""
          case "$GITHUB_REF_NAME" in *-*) pre="--prerelease" ;; esac
          gh release create "$GITHUB_REF_NAME" dist/UsageBar.exe dist/SHA256SUMS.txt \
            --verify-tag --title "UsageBar $GITHUB_REF_NAME" --notes-file .github/release-notes.md $pre
```

  - 작업마다 제한 시간 15분(테스트가 멈춰도 기본 360분 동안 기다리지 않게), 빌드는 `call .\build.cmd`(계획의 다른 명령과 같은 표기). R4 검토 결정 2026-12-22.
  - 태그 이름은 `${{ }}`로 명령에 끼우지 않고 환경 변수 `GITHUB_REF_NAME`으로만 읽는다(이름에 든 글자가 명령으로 실행되지 않게).
- [x] **Step 3: `.github/release-notes.md` 쓰기** (확인 8) — 한국어 뒤에 영어. README 링크, "Windows의 PC 보호(SmartScreen) 창이 뜨면 추가 정보 → 실행", `certutil -hashfile UsageBar.exe SHA256` 결과가 `SHA256SUMS.txt`와 같은지 확인, 비공식 고지, 파일 이름은 `UsageBar.exe` 그대로(브라우저가 `UsageBar (1).exe`처럼 바꿨으면 고치기).
- [x] **Step 4: 로컬 확인** — `cmd //c .\\build.cmd`, `dist/tests.exe` 통과. 버전 추출 명령을 Git Bash에서 돌려 `0.1.0`이 나오는지, 태그 이름 `v0.1.0`·`v0.1.0-rc.1`은 통과하고 `v0.2.0`은 실패하는지 같은 셸 코드로 확인한다.
- [x] **Step 5: 원격 실행 (Nas가 푸시)** — Nas가 커밋하고 `git push`한다. GitHub의 Actions 탭에서 `build`가 초록색인지 본다(Nas가 허락하면 Claude가 `gh run list`로 읽는다). 러너에서만 실패하는 테스트가 있으면 멈추고 Nas에게 보고한다. (2026-12-22: 강제 푸시로 첫 실행, `build` 성공 17초, `[build] ok`, `239 run, 0 failed`, release는 건너뜀. Nas 허락으로 `gh run list`·`gh run view`로 읽음.)
- [x] **Step 6: 시험 배포 (Nas가 태그 푸시, 확인 7)** — `git tag v0.1.0-rc.1 && git push origin v0.1.0-rc.1`. Releases에 Pre-release가 생기고 `UsageBar.exe`, `SHA256SUMS.txt`가 붙었는지 본다. 받은 exe의 `certutil` 해시가 `SHA256SUMS.txt`와 같은지 확인한다. (2026-12-22: build 17초·release 27초 성공, Pre-release "UsageBar v0.1.0-rc.1"에 `UsageBar.exe`(251,904바이트)·`SHA256SUMS.txt`, 받은 exe의 certutil 해시가 SHA256SUMS.txt와 같음, 파일 버전 0.1.0.0·제품 버전 0.1.0·아이콘 있음. Nas 허락으로 `gh`로 읽고 scratchpad에 받음.)
- [x] **Step 7: 시험 배포 지우기 (Nas가 실행)** — `gh release delete v0.1.0-rc.1 --cleanup-tag --yes`(또는 GitHub 화면에서 Release와 태그 삭제), 로컬 태그 `git tag -d v0.1.0-rc.1`. (2026-12-22: Release·원격 태그·로컬 태그 삭제 확인, 원격 참조는 main 하나, Releases 비어 있음.)
- [x] **Step 8: 검토, 마무리** (공통) — Step 2~4 검토(2026-12-22): reviewer 8건(중간 1, 낮음 7), review-checker 판단(두 번은 연결 오류로 중단, 세 번째 완료). Nas 결정(추천대로): Step 1에 준비(0)·기대값을 적은 강제 푸시·집 PC 맞추기(5)·알아둘 점 보강, 작업 제한 시간 15분, `call .\build.cmd`, 배포 설명에 이름 바뀐 경우 안내. 해시 파일 별표는 그대로. Step 5~7 완료 뒤 체크(2026-12-22).

## R5. 배포 전 점검

**Files:**
- Modify: 점검에서 고칠 것이 나오면 그 파일(Nas 결정 뒤)

권장 노력: **medium**(점검 위주).

- [x] **Step 1: 개인 정보 점검** — 추적되는 모든 파일에서 회사 메일·회사 이름·실명·PC 사용자 폴더 이름이 없는지 `git grep`으로 찾는다(찾을 낱말은 출력하지 않고 개수만 보고). `git log`의 작성자·커미터가 모두 `NasKim311`과 noreply 주소인지 본다. (2026-12-22: 회사 메일·회사 이름·실명·PC 사용자 폴더·개인 메일 등 13가지 낱말 0건(그림·아이콘 안도 0건, PNG 메타데이터 없음), 커밋 메시지 0건, 사용자 경로는 예시 값(`C:\Users\nas`, `C:/Users/사용자`)뿐, 작성자·커미터는 모두 NasKim311·noreply 한 종류.)
- [x] **Step 2: 남길 폴더 점검** — `spikes/`·`docs/superpowers/`를 남기고(확인 10), `spikes/bin/`·`dist/`가 커밋되지 않았는지 본다. (2026-12-22: `spikes/`·`docs/superpowers/` 남김, `dist/`·`spikes/bin/`·exe 추적 없음. 시안 HTML의 바깥 주소는 글꼴·CDN뿐.)
- [x] **Step 3: 최종 빌드·테스트** — 로컬 `build.cmd`·`tests.exe` 통과, main의 Actions `build` 초록색. (2026-12-22: 로컬 `[build] ok`, 239개 3번 연속 통과, `[spikes] ok`. main Actions는 `4452a6d`에서 초록색. `ff2cbc6`: v0.1.0 태그 실행에서 build·release 성공(Release 생성으로 확인).)
- [x] **Step 4: 문서 점검** — README 두 개의 링크(Releases, LICENSE, 서로 가는 링크)와 버전 표기가 `AppInfo.Version`과 맞는지 본다. README가 미리 적은 R2~R4 내용(exe 이름 거부 안내와 문구, 정보 창 구성, LICENSE, Releases 파일 이름 `UsageBar.exe`·`SHA256SUMS.txt`)이 실제와 같은지도 본다(R1 검토 결정, 2026-12-21). (2026-12-22: README 두 개의 링크 깨짐 없음(안쪽 앵커·LICENSE·서로 가는 링크·그림·Releases), 버전 숫자는 README에 없어 어긋날 곳 없음, exe 경로·이름 거부 안내가 앱 문구와 같음, 정보 창 구성(버전·주소·옮기기 전 안내), Releases 파일 이름은 R4 시험 배포에서 확인.)
- [x] **Step 5: 정식 배포 (Nas가 태그 푸시)** — `git tag v0.1.0 && git push origin v0.1.0`. Release(Pre-release 아님)가 생기면 Nas가 `UsageBar.exe`를 받아 해시를 확인하고, 한 번 실행해 SmartScreen 안내가 README와 맞는지, 정보 창 버전이 `0.1.0`인지 본다. (2026-12-22: Nas가 v0.1.0 태그 푸시, Release에서 받은 `UsageBar.exe`(251,904바이트)의 certutil 해시가 `SHA256SUMS.txt`와 같음(`74972c0a…`), SmartScreen 안내·정보 창 버전 0.1.0·아이콘·속성 Nas 확인 정상.)
- [x] **Step 6: 검토, 마무리** (공통) — reviewer 6건(중간 2, 낮음 4), review-checker 판단. 2026-12-22 Nas 결정(추천대로): 예전 커밋 번호를 결과 커밋으로 바꿈(GitHub 지원 요청은 하지 않기로 Nas 결정, v0.1.0 태그는 그대로), 아래 "4단계 끝"에 열린 항목 두 개, 전체 계획 체크, 설계서 상태 줄, `.gitignore`에 `.claude/settings.local.json`, Step 3 CI 기록.

## 4단계 끝

R1~R5가 끝나면 v1 배포가 끝난다. T8(12.2 수동 테스트)은 Nas가 실사용하며 확인하고, 문제가 보이면 개선 작업으로 고친다(12.2).

v1 배포(2026-12-22) 뒤 남은 일:

- [x] **집 PC 맞추기** — 순서와 명령은 따로 정리한 `docs/superpowers/plans/2026-12-22-home-pc-sync.md`를 따른다(집 PC에서 pull 하기 전에 GitHub 웹에서 읽는다). 집 PC에서 처음 작업할 때 `git pull` 하지 않는다(작성자를 다시 쓰기 전 기록이 합쳐져 다시 올라간다). R4 Step 1의 5대로 `git fetch origin && git reset --hard origin/main`, 그 레포에 작성자 이름·noreply 메일 설정, `git log -1 --format='%an <%ae>'`로 확인. → 2027-01-02 완료(`reset --hard origin/main`, 작성자 설정, 빌드와 테스트 327개 통과).
- [x] **README 설치 안내 다듬기** (Nas 요청, 2026-12-22) — 해시 비교는 설치 순서에서 빼고 부가 설명으로 옮긴다. exe를 둘 위치를 더 자세히(실제 경로 `C:\Users\<사용자>\AppData\Local\Programs\UsageBar`, 탐색기 주소창이나 `Win + R`로 여는 법, 숨긴 항목 보기, `SHA256SUMS.txt`는 옮기지 않아도 됨). 명령 프롬프트 없이 탐색기로 하는 순서를 기본으로. 이미 사용한 PC에서는 첫 실행 창 없이 메뉴로 연결·다시 연결한다는 점도 검토. 한/영 함께, 3단계 검토를 거친다. → 2026-12-22 완료: Nas 요청으로 README 전체를 처음 쓰는 사용자 기준으로 다시 짬(순서 바꿈, 설치 4단계와 탐색기 순서, 업데이트 절, 문제 해결 보강). reviewer 12건·review-checker 판단, Nas 결정(추천대로): 처음 실행 창 안내는 문제 해결 한 곳에(옛 exe가 남은 경우, 자동 실행 체크), 받은 뒤 바로 열지 말고 옮긴 뒤 실행, 다운로드 경고 한 줄(단추 이름은 일반화), 해시 확인은 "권장"(배포 설명과 같게)으로 부가 설명에, 업데이트 때 이름 바뀜, 문제 해결 항목을 제목으로.
