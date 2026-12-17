# 3단계: 작업표시줄 표시

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`. 2단계(C1~C9)가 끝난 뒤 시작한다. 작업 항목마다 CLAUDE.md 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** 인자 없이 실행한 `UsageBar.exe`가 모든 모니터의 작업표시줄 빈 자리에 사용량 미니 창을 띄운다(6장, 7장). usage.json·config.json·작업표시줄·테마가 바뀌면 따라가고, 우클릭 메뉴로 연결·해제·자동 실행 등을 한다(6.5, 6.6).

**파일과 맡는 일:**

| 파일 | 맡는 일 | 작업 항목 |
|---|---|---|
| `src/BarPainter.cs` | 형태(A·B·E)와 치수(6.1), 색(6.3), 그릴 값(`BarModel`), 시안별 그리기 함수 | T1 |
| `src/BarPlacement.cs` | 빈 자리·형태 고르기(7.2.2, 순수 로직), 화면 좌표 사각형 `PxRect` | T2 |
| `src/TaskbarScanner.cs` | UIA·Win32로 기준선·장애물 읽기(7.2.1), 판정 규칙 `ScanRules`(순수 로직) | T3 |
| `src/Native.cs` | Win32 선언. T3에서 만들고 T4~T7이 클래스 끝에 더한다 | T3~T7 |
| `src/BarWindow.cs` | 주인 창, 미니 창(자식 레이어드 창, 실패하면 겹침 창), 툴팁, 팝업 메뉴 | T4 |
| `src/TaskbarHost.cs` | 작업표시줄 목록, 다시 계산하는 시점, 겹침 방식 숨김(7.2.3, 7.3, 7.4, 7.1 2) | T5 |
| `src/GuiApp.cs` | GUI 흐름: 시작, usage·config 감시, 1분 타이머, 상태 확인, 테마, 두 번째 실행 | T6 |
| `src/Program.cs` | GUI 분기(단일 실행, 전역 예외 처리)를 더한다 | T6 |
| `src/AppMenu.cs` | 6.5 메뉴 동작, 연결·해제 흐름, 대화상자, 첫 실행(6.6) | T7 |
| `src/Localization.cs` | 메뉴·대화상자 문자열을 더한다 | T7 |
| `spikes/RenderSheet.cs`, `spikes/*Check.cs` | 확인 도구(제품 코드 아님, `UsageBar.exe`에 들어가지 않음) | T1, T3~T7 |

**방식:** 순수 로직은 테스트를 먼저 쓴다(테스트 작성 → 빌드 실패 확인 → 구현 → 통과 확인). 화면이 필요한 부분은 `spikes/`의 확인 도구로 보고, 화면 확인은 Nas와 함께 한다.

**공통 명령 (Git Bash, 레포 루트):**
- 빌드·테스트: 2단계와 같다. `cmd //c .\\build.cmd` → `[build] ok`, `dist/tests.exe` → `N run, 0 failed`. `CVT1108`·`CS1583`으로 실패하면 다시 실행한다.
- 확인 도구 빌드: `(cd spikes && cmd //c .\\build.cmd)` → 마지막 줄 `[spikes] ok`. 같은 이유로 실패하면 다시 실행한다. 결과물·기록·캡처는 `spikes/bin/`(커밋하지 않음)에 생긴다.
- 화면 캡처: `spikes/bin/ShotSpike.exe spikes/bin/<폴더>` → 작업표시줄마다 오른쪽 부분을 2배로 저장한다(V1 도구). Claude가 Read로 열어 본다.

**화면·실제 데이터:** 화면에 창을 띄우는 단계는 T4·T5(예시 위젯), T6·T7(실제 앱), T8이다. 실제 데이터(`%LOCALAPPDATA%\UsageBar`, `~/.claude/settings.json`, HKCU Run)를 바꾸는 확인은 단계에 적은 대로 Nas에게 먼저 알리고 한다.

**표시:** `(확인 n)`은 이 계획을 쓰며 나와 T0에서 Nas가 정한 n번째 사항(아래 "확인 사항")을 따른 부분이다.

**계획 검증:** T0(2026-12-16)에 이 문서의 코드를 레포 밖 임시 폴더에 단계별로 차례로 옮겨 빌드·테스트했다. 모두 통과했다: T1 103개, T2 113개, T3 118개, T4 118개, T5 121개, T6 125개, T7 132개. 이 PC(Windows 11 23H2, 주 1920×1080 125%, 보조 3440×1440 100%)에서 확인 도구도 돌렸다.
- RenderSheet: 상태별 그림이 시안과 같은 모양이다. 100% 기준 내용 폭 최대는 A 글자 89.8px, B 92.2px, E 62.3px다. 그래서 지금 임시 폭(B 80, E 56)에서는 100% 값이 잘린다(T1 Step 6에서 정한다).
- ScannerCheck: 주 작업표시줄은 기준선 1574(SystemTray), 장애물 24개, 빈 자리 55px이라 숨김이다(앱이 많이 열려 있음). 보조는 기준선 -105(시계), 빈 자리 984px이라 A다. 읽는 시간은 첫 회 110~200ms, 이후 20~80ms다(V2의 요소별 걸음 방식은 80~170ms).
- BarCheck(5초): 보조 작업표시줄 시계 왼쪽에 A가 정상으로 그려졌다(캡처 확인). 주 작업표시줄은 자리가 없어 숨겼다.
- 두 작업표시줄을 처음 동시에 읽으면 한쪽 UIA가 `COMException 0x80004005`로 실패했다. 그래서 UIA 호출을 한 번에 하나씩 하도록 했다(확인 9). 바꾼 뒤에는 새 프로세스 세 번 모두 처음부터 정상이었다.
- HostCheck(6초): 시작할 때 두 작업표시줄의 목록·읽기·배치가 정상이었다.
- T0 검토(reviewer·review-checker) 뒤 고친 것: 미니 창 스타일을 V1과 맞춤(`WS_EX_NOPARENTNOTIFY`), 최상위 창 이벤트 거르기, 확인 도구의 동기화 문맥, 대체 경로 기록, 첫 실행 창 실패 처리, 대화상자 위치, 메뉴 겹침, RenderSheet 배율(125%·175% 추가), T7 실습 안전장치. 고친 뒤 위 단계별 빌드·테스트를 다시 통과했다.
- LoadCheck: 브리지(`--statusline`)가 불러온 어셈블리는 UsageBar, System.Web.Extensions, System.Web, System, System.Core, System.Configuration, System.Xml뿐이다(WinForms·Drawing·UIA 없음). 종료 코드 0, 실제 usage.json은 그대로였다.
- DialogCheck: `TASKDIALOGCONFIG`가 160바이트였고, 콜백이 누른 단추(101)와 확인란 해제가 그대로 돌아왔다.

**작업 항목 공통 마지막 두 단계** (각 작업 항목의 끝에 "검토", "마무리"로 적었다)
- **검토:** reviewer → review-checker 순서로 부른다. 넘길 것: 작업 항목 번호, 이 문서 경로, 바뀐 파일, `cmd //c .\\build.cmd`와 `dist/tests.exe` 출력, 확인 도구 출력과 기록·캡처 경로. Nas에게 보고하고 Nas가 정한 수정만 반영한 뒤 빌드·테스트를 다시 돌린다.
- **마무리:** 이 문서의 단계와 전체 계획의 작업 항목을 체크하고 커밋 메시지를 준다(꼬리 줄 없음).

## 확인 사항 (T0)

아래는 계획을 쓰며(1~11), 그리고 T0 검토에서(12~18) 나온, 설계서에 없던 사항이다. 2026-12-16 Nas가 모두 추천안대로 정했고 설계서에 반영했다(반영한 장은 각 줄 끝).

| 번호 | 사항 | 결정(추천안대로, 2026-12-16) |
|---|---|---|
| 1 | config.json 변경 감시 때 손상·없음 처리(C6 검토에서 넘어온 것) | 0.5초 뒤 한 번 더 읽는다. 그래도 손상이거나 읽지 못하면 직전 설정을 유지하고 한 번 기록한다(`.broken` 보관·새로 만들기 없음). 파일이 없어졌으면 기본값을 쓰고 파일은 만들지 않는다(다음 시작 때 만든다). 9장 |
| 2 | settings.json을 잠김·권한으로 읽지 못할 때(C8 검토에서 넘어온 것) | 연결·해제 메뉴는 "settings.json을 열 수 없습니다" 안내만 하고 아무것도 바꾸지 않는다. 상태 확인은 직전 상태를 유지한다(처음부터 못 읽으면 미연결로 표시). 5.1 2, 5.3 |
| 3 | 표시 초기화 확인 창 | 확인 없이 바로 실행한다(지우는 것은 다음 응답 때 다시 생기는 사용량뿐). 6.5 |
| 4 | 연결·해제·다시 연결이 성공했을 때 알림 | 따로 창을 띄우지 않고 툴팁·메뉴 상태로 보인다(실패만 알린다). 5.1, 5.2 |
| 5 | 정보 창의 버전·GitHub 주소 | 16장 6·7번이 정해질 때까지 넣지 않는다(R 단계에서 채운다). 6.5 |
| 6 | 메뉴·대화상자 문구 | T7 Step 4 `src/Localization.cs`의 한/영 문구. 6.4, 6.5, 6.6 |
| 7 | 겹침 방식 수동 확인 | 숨은 인자 `--force-overlay`를 둔다(README에는 쓰지 않음). 7.1 |
| 8 | 미니 창 높이 | 작업표시줄 높이 전체로 하고 내용은 세로 가운데에 그린다(B·E도 같음). 6.1 |
| 9 | UIA 호출 | 한 번에 하나씩 한다(첫 호출을 동시에 하면 한쪽이 실패, T0 실측). 한 번 성공한 뒤의 실패는 직전 결과를 유지한다. Win32 대체 경로는 UIA를 한 번도 못 읽었을 때만 쓴다. 7.2.1 |
| 10 | 소스 구성 | `src/BarPainter.cs`(그리기), `src/GuiApp.cs`(GUI 흐름·감시), `src/AppMenu.cs`(메뉴·대화상자)를 더한다. 3장 표, 14장 |
| 11 | 첫 실행의 "나중에" 안내 | 따로 창을 띄우지 않고 첫 실행 창 본문에 미리 적는다. 6.6 |
| 12 | 창을 다른 모니터로 옮겼을 때 | 2초 점검과 이벤트 확인의 싼 값에 모니터별 보이는 앱 창 수를 넣어 다시 계산한다. 7.2.3 (T5 검토에서 수 대신 목록으로 바꾸고 가상 데스크톱에 가려진 창을 뺌) |
| 13 | "화면에 보이는 요소" 판정 | 작업표시줄 사각형과 겹치면 보이는 것으로 본다(일부만 걸친 앱 버튼도 장애물로). 7.2.1 1, 7.2.2 1 |
| 14 | 글자색·숫자 굵기 | 라이트 글자 `#1B1B1B`, E 숫자 Segoe UI Semibold(시안 값). 6.1 |
| 15 | 연결 상태 확인 시점 | 2초마다 확인하되 settings.json이 바뀌었을 때만 읽는다. 이벤트 묶음 200·300ms, 1분 타이머 여유 250ms는 구현 값이다. 5.3 |
| 16 | 첫 실행 세부 | 예전 위치로 이미 연결돼 있으면(경로 불일치) 첫 실행 창을 띄우지 않는다. X·Esc로 닫으면 "나중에"로 보고 체크 상태를 적용한다. 창을 띄우지 못하면 아무것도 바꾸지 않는다. 6.6 |
| 17 | 숨김에서 최소형으로 돌아갈 때 | 다른 단계처럼 12px 여유가 있어야 돌아온다. 7.2.2 |
| 18 | 자동 숨김 작업표시줄 | 화면 밖에 있는 동안은 다시 읽지 않고 직전 자리를 유지하고, 나타난 뒤 다시 읽는다. 7.2.3 |

---

## T1. 그리기

**Files:**
- Create: `src/BarPainter.cs`, `tests/BarPainterTests.cs`, `spikes/RenderSheet.cs`
- Modify: `spikes/build.cmd`(전체 교체)

**Interfaces:**
- Consumes: `UsageFormatter.View`, `UsageFormatter.IsStale`, `WindowView`, `BarLevel`, `UsageSnapshot`(C3·C4)
- Produces:
  - `enum BarForm { Hidden, E, B, A }`(작은 것부터), `BarSizes.WidthA/HeightA/WidthB/HeightB/WidthE/HeightE`, `BarSizes.Width(BarForm)`, `Height(BarForm)`, `Scaled(int px, double scale)` → int
  - `BarTheme.Dark`, `BarTheme.Light`, `BarTheme.For(bool light)`, 필드 `IsLight, Text, Muted, Track, Normal, Warn, Danger`, `LevelColor(BarLevel)`
  - `BarModel.From(UsageSnapshot, long now, int warn, int danger, int staleMinutes)`, 필드 `Five, Seven, Stale`, `Key`(같으면 같은 그림)
  - `BarPainter.Paint(BarForm, BarModel, BarTheme, double scale, int width, int height)` → `Bitmap`(32bpp ARGB, 배경 알파 1), `LineColor`, `PercentColorB`, `HasFill`, `ContentWidthB/E(BarModel, double)`, `TextWidth(string, int px, double)`

**그리기 규칙(6.1, 6.3, 8장):** 창 사각형 전체를 알파 1로 칠하고, 내용은 창 높이 안에서 세로 가운데에 둔다. A는 창 폭을 꽉 채우고, B·E는 오른쪽에 맞춘다(창 오른쪽이 기준선 쪽). 글자는 AntiAlias로 그린다. Segoe UI 숫자는 폭이 모두 같아 따로 맞추지 않는다(T0 실측: 0~9 같은 폭). 오래됨은 내용만 50% 불투명으로 겹친다.

- [x] **Step 1: 테스트 작성 — `tests/BarPainterTests.cs`**

```csharp
using System;
using System.Drawing;

namespace UsageBar.Tests
{
    public static class BarPainterTests
    {
        private const long Now = 1796955210;
        private const int TaskbarHeight = 48;

        private static UsageSnapshot Snapshot(double five, double seven)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 60;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + 4800);
            s.SevenDay = new LimitWindow(seven, Now + 3 * 86400);
            return s;
        }

        private static BarModel Model(UsageSnapshot snapshot)
        {
            return BarModel.From(snapshot, Now, 50, 80, 30);
        }

        private static Bitmap Paint(BarForm form, BarModel model, BarTheme theme)
        {
            return BarPainter.Paint(form, model, theme, 1.0, BarSizes.Width(form), TaskbarHeight);
        }

        private static bool Near(Color actual, Color expected)
        {
            return actual.A == 255 && Math.Abs(actual.R - expected.R) <= 2 && Math.Abs(actual.G - expected.G) <= 2 && Math.Abs(actual.B - expected.B) <= 2;
        }

        private static int FindColumn(Bitmap bitmap, int y, Color color)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (Near(bitmap.GetPixel(x, y), color)) return x;
            }
            return -1;
        }

        [Test]
        public static void SizesScaleWithDpi()
        {
            Assert.Equal(104, BarSizes.Scaled(BarSizes.WidthA, 1.0), "100%");
            Assert.Equal(130, BarSizes.Scaled(BarSizes.WidthA, 1.25), "125% (13장 5 실측 130)");
            Assert.Equal(156, BarSizes.Scaled(BarSizes.WidthA, 1.5), "150%");
            Assert.Equal(8, BarSizes.Scaled(6, 1.25), "7.5 rounds up");
            Assert.Equal(40, BarSizes.Height(BarForm.A), "A height");
            Assert.Equal(13, BarSizes.Height(BarForm.B), "B height");
            Assert.Equal(26, BarSizes.Height(BarForm.E), "E height");
            Assert.Equal(0, BarSizes.Width(BarForm.Hidden), "hidden");
        }

        [Test]
        public static void ThemeColorsFollowSpec()   // 6.1, 6.3
        {
            Assert.Equal(Color.FromArgb(0x58, 0xA6, 0xFF).ToArgb(), BarTheme.Dark.Normal.ToArgb(), "dark blue");
            Assert.Equal(Color.FromArgb(0x09, 0x69, 0xDA).ToArgb(), BarTheme.Light.Normal.ToArgb(), "light blue");
            Assert.Equal(Color.FromArgb(0xE3, 0xB3, 0x41).ToArgb(), BarTheme.Dark.Warn.ToArgb(), "dark amber");
            Assert.Equal(Color.FromArgb(0x9A, 0x67, 0x00).ToArgb(), BarTheme.Light.Warn.ToArgb(), "light amber");
            Assert.Equal(Color.FromArgb(0xFF, 0x6A, 0x69).ToArgb(), BarTheme.Dark.Danger.ToArgb(), "dark red");
            Assert.Equal(Color.FromArgb(0xCF, 0x22, 0x2E).ToArgb(), BarTheme.Light.Danger.ToArgb(), "light red");
            Assert.Equal(Color.FromArgb(0x8B, 0x94, 0x9E).ToArgb(), BarTheme.Dark.Muted.ToArgb(), "dark gray");
            Assert.Equal(Color.FromArgb(0x6E, 0x77, 0x81).ToArgb(), BarTheme.Light.Muted.ToArgb(), "light gray");
            Assert.Equal(46, (int)BarTheme.Dark.Track.A, "dark track 0.18");
            Assert.Equal(31, (int)BarTheme.Light.Track.A, "light track 0.12");
            Assert.Equal(Color.White.ToArgb(), BarTheme.Dark.Text.ToArgb(), "dark text white");
            Assert.Equal(Color.FromArgb(0x1B, 0x1B, 0x1B).ToArgb(), BarTheme.Light.Text.ToArgb(), "light text black");
            Assert.Equal(BarTheme.Light.Text.ToArgb(), BarTheme.Light.LevelColor(BarLevel.None).ToArgb(), "no data uses text color");
        }

        [Test]
        public static void EveryPixelKeepsAlphaOne()   // 6.1: 알파 0인 픽셀은 마우스가 작업표시줄로 빠진다
        {
            UsageSnapshot stale = Snapshot(81.4, 59);
            stale.UpdatedAt = Now - 3600;
            BarModel[] models = { Model(Snapshot(81.4, 59)), Model(null), Model(stale) };
            foreach (BarTheme theme in new[] { BarTheme.Dark, BarTheme.Light })
            {
                foreach (BarForm form in new[] { BarForm.A, BarForm.B, BarForm.E })
                {
                    foreach (BarModel model in models)
                    {
                        using (Bitmap bitmap = Paint(form, model, theme))
                        {
                            for (int y = 0; y < bitmap.Height; y++)
                            {
                                for (int x = 0; x < bitmap.Width; x++)
                                {
                                    if (bitmap.GetPixel(x, y).A < 1) Assert.True(false, form + " " + model.Key + " pixel " + x + "," + y + " is fully transparent");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public static void ABarsFillByPercentWithLevelColor()
        {
            // 창 104×48, 내용 40을 세로 가운데 → 위 4px. 막대1은 19~21줄, 막대2는 41~43줄(100%).
            using (Bitmap bitmap = Paint(BarForm.A, Model(Snapshot(81.4, 32)), BarTheme.Dark))
            {
                Assert.True(Near(bitmap.GetPixel(40, 20), BarTheme.Dark.Danger), "5h bar is red at 81%");
                Color track = bitmap.GetPixel(100, 20);   // 81% = 84px 뒤는 바탕
                Assert.True(track.A > 30 && track.A < 70, "5h track after the fill: " + track);
                Assert.True(Near(bitmap.GetPixel(20, 42), BarTheme.Dark.Normal), "7d bar is blue at 32%");
                Assert.True(bitmap.GetPixel(60, 42).A < 70, "7d track after 33px");
            }
        }

        [Test]
        public static void StaleHalvesContentOnly()   // 8장
        {
            UsageSnapshot snapshot = Snapshot(81.4, 59);
            using (Bitmap fresh = Paint(BarForm.A, Model(snapshot), BarTheme.Dark))
            {
                snapshot.UpdatedAt = Now - 31 * 60;
                using (Bitmap stale = Paint(BarForm.A, Model(snapshot), BarTheme.Dark))
                {
                    Assert.Equal(255, (int)fresh.GetPixel(40, 20).A, "fresh bar opaque");
                    int half = stale.GetPixel(40, 20).A;
                    Assert.True(half >= 120 && half <= 135, "stale bar about half: " + half);
                    Assert.Equal(1, (int)stale.GetPixel(0, 0).A, "background stays alpha 1");
                }
            }
        }

        [Test]
        public static void ExpiredNoDataAndNotAvailableLeaveBarsEmpty()   // 8장
        {
            UsageSnapshot expired = Snapshot(81.4, 59);
            expired.FiveHour = new LimitWindow(81.4, Now - 1);
            foreach (BarModel model in new[] { Model(expired), Model(null), Model(new UsageSnapshot()) })
            {
                using (Bitmap bitmap = Paint(BarForm.A, model, BarTheme.Dark))
                {
                    Assert.True(bitmap.GetPixel(40, 20).A < 70, "5h bar empty: " + model.Key);
                }
            }
        }

        [Test]
        public static void EBarsFillFromBottom()
        {
            // 내용 26을 세로 가운데 → 위 11px, 막대는 11~36줄. 50%면 아래 13줄(24~36)이 채워진다.
            using (Bitmap bitmap = Paint(BarForm.E, Model(Snapshot(50, 10)), BarTheme.Light))
            {
                int x = FindColumn(bitmap, 33, BarTheme.Light.Warn);
                Assert.True(x >= 0, "5h bar (50%, amber) found near the bottom");
                Assert.True(bitmap.GetPixel(x, 13).A < 70, "top of the 5h bar is empty track");
            }
        }

        [Test]
        public static void TextColorsFollowStateTable()   // 8장
        {
            UsageSnapshot expired = Snapshot(81.4, 59);
            expired.FiveHour = new LimitWindow(81.4, Now - 1);
            BarModel model = Model(expired);
            BarTheme t = BarTheme.Dark;
            Assert.Equal(t.Muted.ToArgb(), BarPainter.LineColor(model.Five, t).ToArgb(), "expired line gray");
            Assert.Equal(t.Text.ToArgb(), BarPainter.LineColor(model.Seven, t).ToArgb(), "normal line text color");
            Assert.Equal(t.Muted.ToArgb(), BarPainter.PercentColorB(model.Five, t).ToArgb(), "B expired percent gray");
            Assert.Equal(t.Warn.ToArgb(), BarPainter.PercentColorB(model.Seven, t).ToArgb(), "B 59% amber");
            Assert.False(BarPainter.HasFill(model.Five), "expired bar empty");
            Assert.True(BarPainter.HasFill(model.Seven), "normal bar filled");
            BarModel none = Model(null);
            Assert.Equal(t.Text.ToArgb(), BarPainter.LineColor(none.Five, t).ToArgb(), "no data text color");
            Assert.Equal(t.Text.ToArgb(), BarPainter.PercentColorB(none.Five, t).ToArgb(), "B no data text color");
            Assert.False(BarPainter.HasFill(none.Five), "no data bar empty");
            BarModel unavailable = Model(new UsageSnapshot());
            Assert.Equal(t.Text.ToArgb(), BarPainter.PercentColorB(unavailable.Five, t).ToArgb(), "B N/A text color");
            Assert.False(BarPainter.HasFill(unavailable.Five), "N/A bar empty");
        }

        [Test]
        public static void ModelKeyChangesOnlyWithDrawnValues()
        {
            Assert.Equal(Model(Snapshot(81.4, 59)).Key, Model(Snapshot(81.9, 59)).Key, "same display integer, same picture");
            Assert.False(Model(Snapshot(81.4, 59)).Key == Model(Snapshot(82, 59)).Key, "percent changed");
            UsageSnapshot stale = Snapshot(81.4, 59);
            stale.UpdatedAt = Now - 31 * 60;
            Assert.False(Model(stale).Key == Model(Snapshot(81.4, 59)).Key, "stale changes the picture");
            Assert.False(BarModel.From(Snapshot(81.4, 59), Now + 60, 50, 80, 30).Key == Model(Snapshot(81.4, 59)).Key, "remaining time a minute later");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `BarForm`, `BarModel`, `BarPainter` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/BarPainter.cs`**

```csharp
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace UsageBar
{
    // 설계서 6.1의 형태. 작은 것부터 둔다(Hidden < E < B < A). 7.2.2에서 큰 단계로 돌아갈지 판단할 때 이 순서를 쓴다.
    public enum BarForm { Hidden, E, B, A }

    // 6.1 치수(100% DPI 기준 px). 실제 크기는 Scaled로 DPI 배율을 곱한다.
    public static class BarSizes
    {
        public const int WidthA = 104;
        public const int HeightA = 40;
        // B·E 폭(16장 1번, 2026-12-16 결정): 100%·125%·150%·175%에서 100% 값과 N/A가 잘리지 않는 폭(B 93, E 64) + 1px.
        public const int WidthB = 94;
        public const int HeightB = 13;
        public const int WidthE = 65;
        public const int HeightE = 26;

        public static int Width(BarForm form)
        {
            switch (form)
            {
                case BarForm.A: return WidthA;
                case BarForm.B: return WidthB;
                case BarForm.E: return WidthE;
                default: return 0;
            }
        }

        // 내용 높이. 작업표시줄 높이가 이보다 작으면 그 형태는 쓰지 않는다(6.1, 7.2.2).
        public static int Height(BarForm form)
        {
            switch (form)
            {
                case BarForm.A: return HeightA;
                case BarForm.B: return HeightB;
                case BarForm.E: return HeightE;
                default: return 0;
            }
        }

        // 100% 기준 px에 배율을 곱해 반올림한다(0.5는 올림).
        public static int Scaled(int px, double scale)
        {
            return (int)Math.Round(px * scale, MidpointRounding.AwayFromZero);
        }
    }

    // 6.1 글자색과 6.3 색 표. 색 값은 설정이 아니라 상수다(9장).
    public sealed class BarTheme
    {
        public static readonly BarTheme Dark = new BarTheme(false);
        public static readonly BarTheme Light = new BarTheme(true);

        public readonly bool IsLight;
        public readonly Color Text;     // 기본 글자: 다크는 흰색, 라이트는 검정(시안 값 #1B1B1B)
        public readonly Color Muted;    // 추정값(초기화 시각 경과) 회색
        public readonly Color Track;    // 막대 바탕(빈 부분)
        public readonly Color Normal;   // 50% 미만(경계는 config thresholds)
        public readonly Color Warn;     // 50% 이상 80% 미만
        public readonly Color Danger;   // 80% 이상

        private BarTheme(bool light)
        {
            IsLight = light;
            Text = light ? Rgb(0x1B1B1B) : Rgb(0xFFFFFF);
            Muted = light ? Rgb(0x6E7781) : Rgb(0x8B949E);
            Track = light ? Color.FromArgb(31, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);   // rgba(0,0,0,0.12), rgba(255,255,255,0.18)
            Normal = light ? Rgb(0x0969DA) : Rgb(0x58A6FF);
            Warn = light ? Rgb(0x9A6700) : Rgb(0xE3B341);
            Danger = light ? Rgb(0xCF222E) : Rgb(0xFF6A69);
        }

        public static BarTheme For(bool light)
        {
            return light ? Light : Dark;
        }

        // 막대 채움·B 사용률 글자 색. None(값 없음)은 기본 글자색, Muted(추정값)는 회색.
        public Color LevelColor(BarLevel level)
        {
            switch (level)
            {
                case BarLevel.Normal: return Normal;
                case BarLevel.Warn: return Warn;
                case BarLevel.Danger: return Danger;
                case BarLevel.Muted: return Muted;
                default: return Text;
            }
        }

        private static Color Rgb(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }

    // 미니 창에 그릴 값(8장 상태표는 UsageFormatter.View가 정한다). Key가 같으면 그림이 같다(7.2.3 다시 그리지 않음).
    public sealed class BarModel
    {
        public WindowView Five;
        public WindowView Seven;
        public bool Stale;   // 8장: 갱신 후 staleMinutes 경과(값이 있을 때만) → 전체 50% 불투명

        public static BarModel From(UsageSnapshot snapshot, long now, int warn, int danger, int staleMinutes)
        {
            var model = new BarModel();
            model.Five = UsageFormatter.View("5h", snapshot, snapshot == null ? null : snapshot.FiveHour, now, warn, danger);
            model.Seven = UsageFormatter.View("7d", snapshot, snapshot == null ? null : snapshot.SevenDay, now, warn, danger);
            model.Stale = UsageFormatter.IsStale(snapshot, now, staleMinutes);
            return model;
        }

        public string Key
        {
            get { return Part(Five) + "|" + Part(Seven) + "|" + (Stale ? "stale" : "fresh"); }
        }

        private static string Part(WindowView view)
        {
            return view.LineA + ";" + view.NumberText + ";" + view.Level + ";" + view.MutedText + ";"
                + view.BarFraction.ToString("R", CultureInfo.InvariantCulture);
        }
    }

    // 6.1 그리기. 시안마다 함수 하나(14장). 32bpp ARGB 비트맵에 그려 BarWindow(T4)가 UpdateLayeredWindow로 올린다.
    // - 창 사각형 전체를 알파 1로 칠한다. 알파 0인 픽셀은 마우스 입력이 작업표시줄로 빠진다(6.1).
    // - 글자는 AntiAlias(ClearType은 투명 배경에서 번진다). Segoe UI 숫자는 폭이 모두 같아(고정폭 숫자) 따로 맞추지 않는다(T0 실측).
    // - 오래됨이면 내용만 50% 불투명으로 겹치고 알파 1 배경은 그대로 둔다(8장).
    public static class BarPainter
    {
        public const string FontName = "Segoe UI";
        public const string SemiboldFontName = "Segoe UI Semibold";
        public const int LabelAlpha = 191;   // B의 5h·7d 라벨 75% 불투명(6.1)
        public const int BackgroundAlpha = 1;

        public static Bitmap Paint(BarForm form, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.FromArgb(BackgroundAlpha, 0, 0, 0));
            }
            if (form == BarForm.Hidden || model == null) return bitmap;
            using (var layer = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(layer))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    if (form == BarForm.A) PaintA(g, model, theme, scale, width, height);
                    else if (form == BarForm.B) PaintB(g, model, theme, scale, width, height);
                    else PaintE(g, model, theme, scale, width, height);
                }
                using (Graphics g = Graphics.FromImage(bitmap))
                using (var attributes = new ImageAttributes())
                {
                    if (model.Stale)
                    {
                        var matrix = new ColorMatrix();
                        matrix.Matrix33 = 0.5f;
                        attributes.SetColorMatrix(matrix);
                    }
                    g.DrawImage(layer, new Rectangle(0, 0, width, height), 0, 0, width, height, GraphicsUnit.Pixel, attributes);
                }
            }
            return bitmap;
        }

        // 8장: 회색 글자는 추정값에만. 미연결·N/A·값 없음은 기본 글자색.
        public static Color LineColor(WindowView view, BarTheme theme)
        {
            return view.MutedText ? theme.Muted : theme.Text;
        }

        // B 사용률 글자: 정상은 단계 색, 추정값은 회색, 값 없음·N/A는 기본 글자색(8장).
        public static Color PercentColorB(WindowView view, BarTheme theme)
        {
            if (view.MutedText) return theme.Muted;
            return HasFill(view) ? theme.LevelColor(view.Level) : theme.Text;
        }

        // 막대를 채우는가: 정상 값만. 값 없음·N/A(None)와 추정값(Muted)은 막대를 비운다(8장).
        public static bool HasFill(WindowView view)
        {
            return view.Level == BarLevel.Normal || view.Level == BarLevel.Warn || view.Level == BarLevel.Danger;
        }

        // 그림 없이 내용 폭만 잰다(T1 Step 5에서 16장 1번 값을 정할 때 쓴다).
        public static float ContentWidthB(BarModel model, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewFont(FontName, 11, scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return WidthB(g, font, model, scale);
            }
        }

        public static float ContentWidthE(BarModel model, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewNumberFontE(scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return WidthE(g, font, model, scale);
            }
        }

        public static float TextWidth(string text, int px, double scale)
        {
            using (var bitmap = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = NewFont(FontName, px, scale))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                return Measure(g, text, font);
            }
        }

        // A: 두 줄 + 3px 막대. 줄1 0–13, 막대1 15–18, 줄2 22–35, 막대2 37–40(100% 기준). 내용 높이 40을 세로 가운데.
        // 폭은 창 폭(104 × 배율)을 꽉 채운다. 막대는 둥근 모서리 2px, 사용률만큼 왼쪽부터 채운다.
        private static void PaintA(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int top = (height - BarSizes.Scaled(BarSizes.HeightA, scale)) / 2;
            using (Font font = NewFont(FontName, 11, scale))
            {
                LineA(g, model.Five, font, theme, scale, width, top, 0, 15);
                LineA(g, model.Seven, font, theme, scale, width, top, 22, 37);
            }
        }

        private static void LineA(Graphics g, WindowView view, Font font, BarTheme theme, double scale, int width, int top, int lineY, int barY)
        {
            DrawText(g, view.LineA, font, LineColor(view, theme), 0, top + BarSizes.Scaled(lineY, scale), BarSizes.Scaled(13, scale));
            var track = new RectangleF(0, top + BarSizes.Scaled(barY, scale), width, Math.Max(1, BarSizes.Scaled(3, scale)));
            float radius = BarSizes.Scaled(2, scale);
            FillRounded(g, theme.Track, track, radius);
            if (!HasFill(view)) return;
            float fill = (float)Math.Round(width * Math.Max(0, Math.Min(1, view.BarFraction)));
            if (fill > 0) FillRounded(g, theme.LevelColor(view.Level), new RectangleF(track.X, track.Y, fill, track.Height), radius);
        }

        // B: 한 줄 `5h 81%  7d 59%`, 11px 보통 굵기. 라벨 75% 불투명, 사용률은 단계 색, 두 묶음 사이 8px.
        // 내용 높이 13을 세로 가운데, 가로는 오른쪽 맞춤(창 오른쪽이 기준선 쪽이다, 7.2.2).
        private static void PaintB(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int lineHeight = BarSizes.Scaled(BarSizes.HeightB, scale);
            int top = (height - lineHeight) / 2;
            using (Font font = NewFont(FontName, 11, scale))
            {
                float x = width - WidthB(g, font, model, scale);
                x = GroupB(g, model.Five, font, theme, x, top, lineHeight);
                x += BarSizes.Scaled(8, scale);
                GroupB(g, model.Seven, font, theme, x, top, lineHeight);
            }
        }

        private static float GroupB(Graphics g, WindowView view, Font font, BarTheme theme, float x, int top, int lineHeight)
        {
            string label = view.Label + " ";
            Color labelColor = Color.FromArgb(LabelAlpha, LineColor(view, theme));
            DrawText(g, label, font, labelColor, x, top, lineHeight);
            x += Measure(g, label, font);
            DrawText(g, view.PercentText, font, PercentColorB(view, theme), x, top, lineHeight);
            return x + Measure(g, view.PercentText, font);
        }

        private static float WidthB(Graphics g, Font font, BarModel model, double scale)
        {
            return Measure(g, model.Five.Label + " ", font) + Measure(g, model.Five.PercentText, font)
                + BarSizes.Scaled(8, scale)
                + Measure(g, model.Seven.Label + " ", font) + Measure(g, model.Seven.PercentText, font);
        }

        // E: 세로 막대 5×26(둥근 모서리 3, 아래부터 채움) + 숫자(Segoe UI 12px 굵게). 막대와 숫자 사이 4, 두 묶음 사이 8.
        // 내용 높이 26을 세로 가운데, 가로는 오른쪽 맞춤.
        private static void PaintE(Graphics g, BarModel model, BarTheme theme, double scale, int width, int height)
        {
            int barHeight = BarSizes.Scaled(BarSizes.HeightE, scale);
            int top = (height - barHeight) / 2;
            using (Font font = NewNumberFontE(scale))
            {
                float x = width - WidthE(g, font, model, scale);
                x = GroupE(g, model.Five, font, theme, scale, x, top, barHeight);
                x += BarSizes.Scaled(8, scale);
                GroupE(g, model.Seven, font, theme, scale, x, top, barHeight);
            }
        }

        private static float GroupE(Graphics g, WindowView view, Font font, BarTheme theme, double scale, float x, int top, int barHeight)
        {
            int barWidth = BarSizes.Scaled(5, scale);
            float radius = BarSizes.Scaled(3, scale);
            var track = new RectangleF((float)Math.Round(x), top, barWidth, barHeight);
            FillRounded(g, theme.Track, track, radius);
            if (HasFill(view))
            {
                float fill = (float)Math.Round(barHeight * Math.Max(0, Math.Min(1, view.BarFraction)));
                if (fill > 0) FillRounded(g, theme.LevelColor(view.Level), new RectangleF(track.X, track.Bottom - fill, barWidth, fill), radius);
            }
            float textX = track.Right + BarSizes.Scaled(4, scale);
            DrawText(g, view.NumberText, font, LineColor(view, theme), textX, top, barHeight);
            return textX + Measure(g, view.NumberText, font);
        }

        private static float WidthE(Graphics g, Font font, BarModel model, double scale)
        {
            float group = BarSizes.Scaled(5, scale) + BarSizes.Scaled(4, scale);
            return group + Measure(g, model.Five.NumberText, font) + BarSizes.Scaled(8, scale) + group + Measure(g, model.Seven.NumberText, font);
        }

        private static Font NewFont(string name, int px, double scale)
        {
            return new Font(name, (float)(px * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        }

        // E 숫자: 6.1 "12px 굵게". 시안(font-weight 600)에 맞춰 Segoe UI Semibold, 없으면 Segoe UI 굵게.
        private static Font NewNumberFontE(double scale)
        {
            var font = new Font(SemiboldFontName, (float)(12 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
            if (font.Name == SemiboldFontName) return font;
            font.Dispose();
            return new Font(FontName, (float)(12 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        }

        private static StringFormat Format()
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return format;
        }

        private static float Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using (StringFormat format = Format())
            {
                return g.MeasureString(text, font, 10000, format).Width;
            }
        }

        // 글자 칸(ascent + descent)을 줄 높이 안에서 세로 가운데에 둔다(시안의 CSS line-height와 같은 방식).
        private static void DrawText(Graphics g, string text, Font font, Color color, float x, float lineTop, float lineHeight)
        {
            if (string.IsNullOrEmpty(text)) return;
            FontFamily family = font.FontFamily;
            float em = family.GetEmHeight(font.Style);
            float cell = font.Size * (family.GetCellAscent(font.Style) + family.GetCellDescent(font.Style)) / em;
            using (var brush = new SolidBrush(color))
            using (StringFormat format = Format())
            {
                g.DrawString(text, font, brush, x, lineTop + (lineHeight - cell) / 2f, format);
            }
        }

        private static void FillRounded(Graphics g, Color color, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            radius = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            using (var brush = new SolidBrush(color))
            {
                if (radius <= 0)
                {
                    g.FillRectangle(brush, rect);
                    return;
                }
                using (var path = new GraphicsPath())
                {
                    float d = radius * 2;
                    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    g.FillPath(brush, path);
                }
            }
        }
    }
}
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `103 run, 0 failed`.

- [x] **Step 5: 그림 확인** — `spikes/build.cmd`를 아래로 바꾼다. 3단계 확인 도구가 제품 소스(Program.cs 제외)를 함께 빌드하도록 `bin\src.rsp`를 만드는 줄과 RenderSheet 줄이 더해진다.

```bat
@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo [spikes] csc.exe not found: %CSC%
  exit /b 1
)
if not exist bin mkdir bin
set "COMMON=/nologo /utf8output /codepage:65001 /optimize+ /win32manifest:spike.manifest"
set "UIA=/lib:%FW%\WPF /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll"
rem Product sources without Program.cs, for stage 3 checks that call src code.
(for %%f in (..\src\*.cs) do if /i not "%%~nxf"=="Program.cs" echo "%%f") > bin\src.rsp
set "SRCREF=%UIA% /r:System.Web.Extensions.dll"
if exist ChildSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\ChildSpike.exe ChildSpike.cs SpikeNative.cs || exit /b 1 )
if exist ShotSpike.cs ( "%CSC%" %COMMON% /target:exe /out:bin\ShotSpike.exe ShotSpike.cs SpikeNative.cs || exit /b 1 )
if exist ScanSpike.cs ( "%CSC%" %COMMON% %UIA% /target:exe /out:bin\ScanSpike.exe ScanSpike.cs SpikeNative.cs || exit /b 1 )
if exist TeeSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\TeeSpike.exe TeeSpike.cs || exit /b 1 )
if exist CaptureSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\CaptureSpike.exe CaptureSpike.cs || exit /b 1 )
if exist RenderSheet.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\RenderSheet.exe RenderSheet.cs @bin\src.rsp || exit /b 1 )
echo [spikes] ok
```

`spikes/RenderSheet.cs`를 만든다.

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using UsageBar;

namespace UsageBarSpikes
{
    // T1: 8장 상태 × 형태(A·B·E) × 테마를 한 장에 그려 시안과 비교하고, B·E 내용 폭을 재서 16장 1번 값을 정한다.
    // 화면에 창을 띄우지 않는다. 결과: <출력 폴더>\render-sheet.png(2배 확대), 콘솔에 형태별 내용 폭.
    internal static class RenderSheet
    {
        private const long Now = 1796955210;

        private sealed class Row
        {
            public string Name;
            public UsageSnapshot Snapshot;

            public Row(string name, UsageSnapshot snapshot)
            {
                Name = name;
                Snapshot = snapshot;
            }
        }

        private static UsageSnapshot Snap(double five, long fiveIn, double seven, long sevenIn, long updatedAgo)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - updatedAgo;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        private static List<Row> Rows()
        {
            var rows = new List<Row>();
            rows.Add(new Row("정상 81/59", Snap(81.4, 4800, 59, 3 * 86400 + 4 * 3600, 180)));
            rows.Add(new Row("적게 32/12", Snap(32, 3 * 3600 + 5 * 60, 12, 5 * 86400 + 2 * 3600, 180)));
            rows.Add(new Row("최대 100/100", Snap(100, 23 * 3600 + 59 * 60, 100, 6 * 86400 + 23 * 3600, 180)));
            rows.Add(new Row("오래됨 31분", Snap(81.4, 4800, 59, 3 * 86400 + 4 * 3600, 31 * 60)));
            rows.Add(new Row("5h 추정값", Snap(81.4, -1, 59, 3 * 86400 + 4 * 3600, 180)));
            UsageSnapshot oneMissing = Snap(81.4, 4800, 59, 3 * 86400, 180);
            oneMissing.SevenDay = null;
            rows.Add(new Row("7d 값 없음", oneMissing));
            rows.Add(new Row("N/A", new UsageSnapshot()));
            rows.Add(new Row("미연결·데이터 없음", null));
            return rows;
        }

        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            List<Row> rows = Rows();
            BarForm[] forms = { BarForm.A, BarForm.B, BarForm.E };
            double[] scales = { 1.0, 1.25, 1.5, 1.75 };   // 주 모니터 125% 등 배율마다 따로 잰다(반올림 차이)
            const int labelWidth = 230;
            const int pad = 12;

            int sheetWidth = labelWidth;
            foreach (bool light in new[] { false, true })
            {
                foreach (BarForm form in forms) sheetWidth += BarSizes.Scaled(BarSizes.Width(form), 1.75) + pad * 3;
            }
            int sheetHeight = 0;
            foreach (double scale in scales) sheetHeight += 30 + rows.Count * (BarSizes.Scaled(48, scale) + 6);

            using (var sheet = new Bitmap(sheetWidth, sheetHeight, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var labelFont = new Font("Malgun Gothic", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                int y = 0;
                foreach (double scale in scales)
                {
                    g.DrawString("배율 " + (scale * 100).ToString("0", CultureInfo.InvariantCulture) + "%  (왼쪽 3칸 다크, 오른쪽 3칸 라이트, 칸마다 A·B·E)", labelFont, Brushes.Black, 4, y + 8);
                    y += 30;
                    int taskbarHeight = BarSizes.Scaled(48, scale);
                    foreach (Row row in rows)
                    {
                        BarModel model = BarModel.From(row.Snapshot, Now, 50, 80, 30);
                        string widths = " B " + BarPainter.ContentWidthB(model, scale).ToString("0.0", CultureInfo.InvariantCulture)
                            + " E " + BarPainter.ContentWidthE(model, scale).ToString("0.0", CultureInfo.InvariantCulture);
                        g.DrawString(row.Name + widths, labelFont, Brushes.Black, 4, y + taskbarHeight / 2 - 7);
                        int x = labelWidth;
                        foreach (bool light in new[] { false, true })
                        {
                            BarTheme theme = BarTheme.For(light);
                            foreach (BarForm form in forms)
                            {
                                int width = BarSizes.Scaled(BarSizes.Width(form), scale);
                                int stripWidth = BarSizes.Scaled(BarSizes.Width(form), 1.75) + pad * 2;
                                using (var strip = new SolidBrush(light ? Color.FromArgb(0xF3, 0xF3, 0xF3) : Color.FromArgb(0x20, 0x20, 0x20)))
                                {
                                    g.FillRectangle(strip, x, y, stripWidth, taskbarHeight);
                                }
                                using (Bitmap bar = BarPainter.Paint(form, model, theme, scale, width, taskbarHeight))
                                {
                                    g.DrawImage(bar, new Rectangle(x + stripWidth - pad - width, y, width, taskbarHeight), 0, 0, width, taskbarHeight, GraphicsUnit.Pixel);
                                }
                                x += stripWidth + pad;
                            }
                        }
                        y += taskbarHeight + 6;
                    }
                }
                using (var big = new Bitmap(sheetWidth * 2, sheetHeight * 2, PixelFormat.Format32bppArgb))
                using (Graphics zoom = Graphics.FromImage(big))
                {
                    zoom.InterpolationMode = InterpolationMode.NearestNeighbor;
                    zoom.PixelOffsetMode = PixelOffsetMode.Half;
                    zoom.DrawImage(sheet, 0, 0, big.Width, big.Height);
                    big.Save(Path.Combine(outDir, "render-sheet.png"), ImageFormat.Png);
                }
            }

            double needB = 0, needE = 0;
            foreach (double scale in scales)
            {
                float maxB = 0, maxE = 0, maxA = 0;
                foreach (Row row in rows)
                {
                    BarModel model = BarModel.From(row.Snapshot, Now, 50, 80, 30);
                    maxB = Math.Max(maxB, BarPainter.ContentWidthB(model, scale));
                    maxE = Math.Max(maxE, BarPainter.ContentWidthE(model, scale));
                    maxA = Math.Max(maxA, Math.Max(BarPainter.TextWidth(model.Five.LineA, 11, scale), BarPainter.TextWidth(model.Seven.LineA, 11, scale)));
                }
                Console.WriteLine("scale " + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + ": A text max " + maxA.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthA, scale) + ")"
                    + ", B content max " + maxB.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthB, scale) + ")"
                    + ", E content max " + maxE.ToString("0.0", CultureInfo.InvariantCulture) + " (window " + BarSizes.Scaled(BarSizes.WidthE, scale) + ")");
                needB = Math.Max(needB, Math.Ceiling(maxB) / scale);
                needE = Math.Max(needE, Math.Ceiling(maxE) / scale);
            }
            // 16장 1번: 모든 배율에서 잘리지 않는 100% 기준 폭(이 값 이상이면 Scaled(폭, 배율)이 내용 폭 이상이다)
            Console.WriteLine("needed 100% width: B " + Math.Ceiling(needB) + ", E " + Math.Ceiling(needE));
            Console.WriteLine("saved " + Path.Combine(outDir, "render-sheet.png"));
            return 0;
        }
    }
}
```

실행: `(cd spikes && cmd //c .\\build.cmd) && spikes/bin/RenderSheet.exe spikes/bin` → `spikes/bin/render-sheet.png`(8장 상태 8개 × A·B·E × 다크·라이트, 배율 100%·125%·150%·175%, 2배 확대)와 콘솔의 배율별 내용 폭, 마지막 줄 `needed 100% width`(모든 배율에서 잘리지 않는 100% 기준 폭). Claude가 그림을 열어 8장 상태표와 맞는지 먼저 본다. 그다음 Nas에게 시안(`docs/superpowers/specs/mockup/index.html`)과 나란히 비교해 달라고 한다. 볼 것:
- 글자 위치·크기, 막대 두께·모서리, 색
- 라이트 테마 글자색 `#1B1B1B`(설계서 "검정"의 시안 값), E 숫자 굵기(시안 font-weight 600에 맞춘 Segoe UI Semibold)
- 추정값 회색, 오래됨 50%

- [x] **Step 6: 16장 1번 정하기** — Step 5 콘솔의 `needed 100% width`와 그림을 Nas에게 보이고 B·E 고정 폭을 정한다. 추천은 그 값에 1px 여유를 둔 값이다(T0 측정: 100%·125%·150%·175%에서 B 내용 폭 최대 92.2·115.2·138.3·161.3px, E 62.3·77.4·94.5·109.5px, `needed 100% width` B 93, E 64 → 추천 B 94px, E 65px). 정해지면:
  - `BarSizes.WidthB`·`WidthE` 값과 주석을 바꾼다. 테스트는 상수를 쓰므로 그대로 통과해야 한다.
  - 설계서 6.1 표·치수와 7.2.2 표에 값을 적고, 16장 1번을 지운다(16장 머리말 "결정됨"에 1번을 더한다).
  - 다시 빌드·테스트(`103 run`)하고 RenderSheet를 돌려 100% 값이 잘리지 않는지 본다.
- [x] **Step 7: 검토** (공통). 검토 초점: 6.1 치수·6.3 색·8장 상태표와 그림의 대응, 알파 1 배경이 모든 픽셀에 남는지, 오래됨이 내용에만 적용되는지, 브리지 경로가 이 파일을 쓰지 않는지.
- [x] **Step 8: 마무리** — 커밋 메시지 예:

```
feat: 미니 창 그리기 추가(T1)

- BarPainter: 형태 A·B·E 그리기, 6.3 색, 8장 상태별 모양, 오래됨 50%, 알파 1 배경
- BarSizes·BarTheme·BarModel, 테스트 9개
- spikes/RenderSheet: 상태 × 형태 × 테마 그림과 내용 폭 측정
- 16장 1번: B·E 고정 폭 결정(6.1, 7.2.2)
```

---

## T2. 위치 계산

**Files:**
- Create: `src/BarPlacement.cs`, `tests/BarPlacementTests.cs`

**Interfaces:**
- Consumes: `BarForm`, `BarSizes`(T1)
- Produces:
  - `struct PxRect { Left, Top, Right, Bottom }`, `Width`, `Height`, `IsEmpty`, `Intersects(PxRect)`
  - `PlacementInput { Taskbar, Scale, BaselineX(int?), Obstacles(List<PxRect>), Previous(BarForm?), OffsetX }`
  - `Placement { Form, Window(화면 좌표), FreeWidth }`
  - `BarPlacement.Margin`(6), `BarPlacement.ReturnSlack`(12), `BarPlacement.Compute(PlacementInput)` → Placement

**규칙(7.2.2):**
- 세로 작업표시줄이거나 기준선이 없거나 배율을 모르면(0·NaN) 숨긴다.
- 창 오른쪽 끝 = 기준선 − 여백 6 − offsetX.
- 빈 자리 왼쪽 끝 = (창 오른쪽 끝 + 여백)보다 왼쪽에서 시작하는 장애물 중 가장 오른쪽 끝 + 여백. 장애물이 없으면 작업표시줄 왼쪽 끝 + 여백이다. offsetX로 생긴 틈 안의 요소는 창과 겹치지 않으므로 세지 않는다.
- 빈 자리 폭과 작업표시줄 높이가 모두 맞는 가장 큰 형태(A → B → E)를 고른다. 직전보다 큰 형태로 돌아갈 때는 12px 여유가 더 있어야 한다. 처음 계산이면 여유를 보지 않는다.
- 모든 치수에 DPI 배율을 곱한다. 창 높이는 작업표시줄 높이 전체이고, 내용은 BarPainter가 세로 가운데에 그린다(확인 8).

- [x] **Step 1: 테스트 작성 — `tests/BarPlacementTests.cs`**

```csharp
namespace UsageBar.Tests
{
    public static class BarPlacementTests
    {
        // 1920×48 주 작업표시줄(13장 2·6 실측과 같은 크기), 100%, 알림 영역 왼쪽 끝 1650.
        private static readonly PxRect Taskbar = new PxRect(0, 1032, 1920, 1080);
        private const int Baseline = 1650;
        private const int Right = Baseline - 6;   // 창 오른쪽 끝(여백 6)

        private static PxRect Button(int left, int right)
        {
            return new PxRect(left, 1032, right, 1080);
        }

        private static PlacementInput Input(params PxRect[] obstacles)
        {
            var input = new PlacementInput();
            input.Taskbar = Taskbar;
            input.Scale = 1;
            input.BaselineX = Baseline;
            input.Obstacles.AddRange(obstacles);
            return input;
        }

        // 빈 자리 폭이 free가 되도록 장애물을 둔다: free = Right − (장애물 오른쪽 끝 + 6)
        private static PlacementInput WithFree(int free, BarForm? previous)
        {
            PlacementInput input = Input(Button(0, Right - 6 - free));
            input.Previous = previous;
            return input;
        }

        private static BarForm FormFor(int free, BarForm? previous)
        {
            return BarPlacement.Compute(WithFree(free, previous)).Form;
        }

        [Test]
        public static void CenterAlignedAppsLeaveRoomForA()
        {
            // Windows 11 가운데 정렬: 시작·검색·작업 보기와 앱 버튼이 가운데에 있고 오른쪽이 비어 있다.
            Placement p = BarPlacement.Compute(Input(Button(744, 792), Button(792, 840), Button(840, 888), Button(888, 1176)));
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(new PxRect(Right - 104, 1032, Right, 1080), p.Window, "right edge at the baseline, full taskbar height");

            // 보조 모니터가 주 모니터 왼쪽에 있으면 화면 좌표가 음수다(7.4).
            var left = new PlacementInput();
            left.Taskbar = new PxRect(-1920, 1032, 0, 1080);
            left.Scale = 1;
            left.BaselineX = -270;
            left.Obstacles.Add(new PxRect(-1176, 1032, -888, 1080));
            left.Obstacles.Add(new PxRect(-200, 1032, -100, 1080));   // 기준선 오른쪽(알림 영역)
            Placement q = BarPlacement.Compute(left);
            Assert.Equal(BarForm.A, q.Form, "negative coordinates: A");
            Assert.Equal(new PxRect(-380, 1032, -276, 1080), q.Window, "negative coordinates: window");
            Assert.Equal(606, q.FreeWidth, "negative coordinates: free width");
        }

        [Test]
        public static void LeftAlignedAppsNearTheTray()
        {
            Placement p = BarPlacement.Compute(Input(Button(0, 48), Button(48, 1500)));
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(1644 - 1506, p.FreeWidth, "free width between the last app button and the tray");
        }

        [Test]
        public static void FreeWidthBoundaries()   // 12.1: 폭과 같을 때 / 1px 모자랄 때
        {
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA, null), "A exactly");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA - 1, null), "1px short of A");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthB, null), "B exactly");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthB - 1, null), "1px short of B");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthE, null), "E exactly");
            Assert.Equal(BarForm.Hidden, FormFor(BarSizes.WidthE - 1, null), "1px short of E");
        }

        [Test]
        public static void TaskbarHeightLimitsTheForm()   // 12.1: 40px → A, 30px → B
        {
            foreach (int height in new[] { 40, 30, 25, 12 })
            {
                PlacementInput input = Input(Button(0, 1000));
                input.Taskbar = new PxRect(0, 1080 - height, 1920, 1080);
                BarForm expected = height >= 40 ? BarForm.A : height >= 13 ? BarForm.B : BarForm.Hidden;
                Assert.Equal(expected, BarPlacement.Compute(input).Form, height + "px taskbar");
            }
            PlacementInput narrow = WithFree(BarSizes.WidthE, null);
            narrow.Taskbar = new PxRect(0, 1054, 1920, 1080);   // 26px: E가 들어간다
            Assert.Equal(BarForm.E, BarPlacement.Compute(narrow).Form, "26px fits E");
            narrow.Taskbar = new PxRect(0, 1055, 1920, 1080);   // 25px: E 내용 높이 26보다 낮다
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(narrow).Form, "25px is too low for E");
        }

        [Test]
        public static void NoBaselineOrVerticalTaskbarHides()   // 7.2.1 3, 7.2.2
        {
            PlacementInput noBaseline = Input();
            noBaseline.BaselineX = null;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noBaseline).Form, "no baseline");
            PlacementInput vertical = Input();
            vertical.Taskbar = new PxRect(0, 0, 62, 1080);
            vertical.BaselineX = 0;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(vertical).Form, "vertical taskbar");
            PlacementInput noScale = Input();
            noScale.Scale = 0;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noScale).Form, "unknown scale");
            noScale.Scale = double.NaN;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noScale).Form, "NaN scale");
        }

        [Test]
        public static void ReturningToABiggerFormNeedsSlack()   // 7.2.2 깜빡임 방지(12px)
        {
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA, BarForm.B), "from B, exactly A width is not enough");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA + 11, BarForm.B), "11px slack is not enough");
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA + 12, BarForm.B), "12px slack");
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA, BarForm.A), "staying A needs no slack");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA - 1, BarForm.A), "shrinking needs no slack");
            Assert.Equal(BarForm.Hidden, FormFor(BarSizes.WidthE, BarForm.Hidden), "from hidden, E width is not enough");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthE + 12, BarForm.Hidden), "from hidden with slack");
        }

        [Test]
        public static void OffsetXMovesTheWindowLeft()   // 9장
        {
            PlacementInput input = Input(Button(0, 1400));
            input.OffsetX = 20;
            Placement p = BarPlacement.Compute(input);
            Assert.Equal(Right - 20, p.Window.Right, "20px further left");
            Assert.Equal(Right - 20 - 1406, p.FreeWidth, "free width shrinks by the offset");
        }

        [Test]
        public static void ObstaclesNearTheWindowRightEdge()
        {
            // offsetX 틈(창 오른쪽+여백 ~ 기준선) 안에서 시작하는 요소는 창과 겹치지 않으므로 빈 자리를 줄이지 않는다.
            PlacementInput gap = Input(Button(0, 1000), Button(1630, 1648));
            gap.OffsetX = 20;
            Assert.Equal(BarForm.A, BarPlacement.Compute(gap).Form, "element inside the offset gap");
            // 창 오른쪽 끝에 걸친 장애물이 있으면 빈 자리가 없다.
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(Input(Button(0, 1000), Button(1600, 1660))).Form, "element across the window's right edge");
        }

        [Test]
        public static void NoObstaclesWhenUiaFailed()   // 7.2.1 2: Win32 기준선만 있고 겹침 판정은 생략
        {
            Placement p = BarPlacement.Compute(Input());
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(1644 - 6, p.FreeWidth, "free up to the taskbar's left edge");
        }

        [Test]
        public static void Dpi150ScalesEverything()   // 12.1: DPI 150%
        {
            var input = new PlacementInput();
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);   // 72px
            input.Scale = 1.5;
            input.BaselineX = 2475;
            input.Obstacles.Add(new PxRect(0, 2088, 2000, 2160));
            Placement p = BarPlacement.Compute(input);
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(2475 - 9, p.Window.Right, "margin 9");
            Assert.Equal(156, p.Window.Width, "width 156");
            Assert.Equal(2466 - 2009, p.FreeWidth, "free width");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - BarSizes.Scaled(BarSizes.WidthA, 1.5), 2160);
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "A exactly at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - BarSizes.Scaled(BarSizes.WidthA, 1.5) + 1, 2160);
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "1px short of A at 150%");

            // 높이 기준도 배율을 곱한다: A 내용 높이 40 × 1.5 = 60
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.Taskbar = new PxRect(0, 2101, 2880, 2160);   // 59px
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "59px is too low for A at 150%");
            input.Taskbar = new PxRect(0, 2100, 2880, 2160);   // 60px
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "60px fits A at 150%");
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);

            // 돌아갈 때 여유도 배율을 곱한다: 12 × 1.5 = 18
            input.Previous = BarForm.B;
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - 156 - 17, 2160);
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "17px slack is not enough at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - 156 - 18, 2160);
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "18px slack at 150%");
            input.Previous = null;

            // offsetX도 배율을 곱한다: 20 × 1.5 = 30
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.OffsetX = 20;
            Assert.Equal(2475 - 9 - 30, BarPlacement.Compute(input).Window.Right, "offsetX 30 at 150%");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `PxRect`, `PlacementInput`, `BarPlacement`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/BarPlacement.cs`**

```csharp
using System;
using System.Collections.Generic;

namespace UsageBar
{
    // 화면 좌표 사각형(px). 위치 계산을 순수 로직으로 두려고 System.Drawing 대신 쓴다(7.2, 14장).
    public struct PxRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public PxRect(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public int Width
        {
            get { return Right - Left; }
        }

        public int Height
        {
            get { return Bottom - Top; }
        }

        public bool IsEmpty
        {
            get { return Width <= 0 || Height <= 0; }
        }

        public bool Intersects(PxRect other)
        {
            return Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
        }

        public override string ToString()
        {
            return Left + "," + Top + "," + Right + "," + Bottom;
        }
    }

    public sealed class PlacementInput
    {
        public PxRect Taskbar;                                // 작업표시줄 사각형(화면 좌표)
        public double Scale = 1;                              // 그 작업표시줄의 DPI / 96(7.4 5)
        public int? BaselineX;                                // 알림 영역(보조는 시계)의 왼쪽 끝(7.2.2 1). 없으면 숨김(7.2.1 3)
        public List<PxRect> Obstacles = new List<PxRect>();  // 앱 버튼 등(7.2.1 1). UIA를 못 읽었으면 비어 있다(7.2.1 2)
        public BarForm? Previous;                             // 직전 결과(깜빡임 방지). 처음이면 null
        public int OffsetX;                                   // config offsetX(100% 기준 px, 9장)
    }

    public sealed class Placement
    {
        public BarForm Form;
        public PxRect Window;   // 화면 좌표. Hidden이면 쓰지 않는다
        public int FreeWidth;   // 빈 자리 폭(기록·확인용)
    }

    // 7.2.2 자리 고르기. 작업표시줄의 버튼·알림 영역은 읽기만 하고, 자리가 없으면 UsageBar가 작아지거나 숨는다(7.2).
    public static class BarPlacement
    {
        public const int Margin = 6;         // 빈 자리 양쪽 여백(7.2.2 2)
        public const int ReturnSlack = 12;   // 더 큰 단계로 돌아갈 때 필요한 여유(깜빡임 방지, 7.2.2)

        public static Placement Compute(PlacementInput input)
        {
            var result = new Placement();
            result.Form = BarForm.Hidden;
            PxRect taskbar = input.Taskbar;
            if (taskbar.IsEmpty || taskbar.Height > taskbar.Width) return result;   // 세로 작업표시줄은 숨김(7.2.2)
            if (!input.BaselineX.HasValue) return result;                            // 기준선을 얻지 못함(7.2.1 3)

            double scale = input.Scale;
            if (!(scale > 0)) return result;   // 배율을 모르면(0·NaN) 숨긴다(7.2.1 3과 같은 방향)
            int margin = BarSizes.Scaled(Margin, scale);
            // 창 오른쪽 끝: 기준선에서 여백과 offsetX만큼 왼쪽(9장 offsetX도 빈 자리 계산에 반영).
            int right = input.BaselineX.Value - margin - BarSizes.Scaled(Math.Max(0, input.OffsetX), scale);
            // 빈 자리 왼쪽 끝: 창 오른쪽(+여백)보다 왼쪽에서 시작하는 장애물 중 가장 오른쪽 끝 + 여백. 없으면 작업표시줄 왼쪽 끝.
            int left = taskbar.Left;
            foreach (PxRect obstacle in input.Obstacles)
            {
                if (obstacle.Left < right + margin && obstacle.Right > left) left = obstacle.Right;
            }
            left += margin;
            result.FreeWidth = right - left;

            // 빈 자리 폭과 작업표시줄 높이가 모두 맞는 가장 큰 형태(A → B → E).
            foreach (BarForm form in new[] { BarForm.A, BarForm.B, BarForm.E })
            {
                int width = BarSizes.Scaled(BarSizes.Width(form), scale);
                if (BarSizes.Scaled(BarSizes.Height(form), scale) > taskbar.Height) continue;
                int need = width;
                if (input.Previous.HasValue && form > input.Previous.Value) need += BarSizes.Scaled(ReturnSlack, scale);
                if (result.FreeWidth < need) continue;
                result.Form = form;
                // 기준선 쪽에 오른쪽을 맞춘다. 높이는 작업표시줄 전체(내용은 BarPainter가 세로 가운데에 그린다).
                result.Window = new PxRect(right - width, taskbar.Top, right, taskbar.Bottom);
                return result;
            }
            return result;
        }
    }
}
```

- [x] **Step 4: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `113 run, 0 failed`.
- [x] **Step 5: 검토** (공통). 검토 초점: 12.1 BarPlacement 목록이 모두 테스트되는지, 7.2.2 문장과 계산의 대응(여백 양쪽, 오른쪽 맞춤, 돌아갈 때 여유, offsetX), 확인 8.
- [x] **Step 6: 마무리** — 커밋 메시지 예:

```
feat: 미니 창 자리 고르기 추가(T2)

- BarPlacement: 기준선·장애물·작업표시줄 높이로 A → B → E → 숨김, 큰 단계로 돌아갈 때 12px 여유, offsetX, DPI 배율
- PxRect, 테스트 10개(12.1 BarPlacement 목록)
```

---

## T3. 요소 수집

**Files:**
- Create: `src/Native.cs`, `src/TaskbarScanner.cs`, `tests/TaskbarScannerTests.cs`, `spikes/ScannerCheck.cs`
- Modify: `spikes/build.cmd`(한 줄 추가)

**Interfaces:**
- Consumes: `PxRect`(T2)
- Produces:
  - `Native.RECT`, `Native.FindWindowEx`, `Native.GetWindowRect`, `Native.WindowRect(IntPtr)` → PxRect, `Native.TrayNotifyRect(IntPtr)`, `Native.TrayNotifyLeft(IntPtr)` → int?
  - `enum BaselineSource { None, SystemTray, TrayNotifyPane, TrayNotifyWindow }`
  - `ScannedElement(string controlType, string className, PxRect rect, bool offscreen, IntPtr hwnd)`
  - `TaskbarScan { UiaOk, UiaError, BaselineX, Source, Obstacles, ElementCount, ElapsedMs }`
  - `ScanRules.Interpret(IList<ScannedElement> elements, PxRect taskbar, int? trayWindowLeft, IntPtr self)` → TaskbarScan(elements가 null이면 UIA 실패), `ScanRules.IsShown(ScannedElement, PxRect)`
  - `TaskbarScanner.Scan(IntPtr taskbar, bool primary, IntPtr self)` → TaskbarScan. 백그라운드 스레드에서 부른다. 1초 제한과 겹치지 않는 호출은 T5가 지킨다.

**규칙(7.2.1, 7.2.2 1):**
- 기준선은 다음 순서로 처음 얻은 값을 쓴다: 보이는 `SystemTray.*` 요소의 가장 왼쪽 끝 → UIA `Pane` `TrayNotifyWnd` → 주 작업표시줄의 Win32 `TrayNotifyWnd` → 없음(숨김).
- 장애물은 보이는 Button·MenuItem 중 자기 창이 아니고 기준선보다 왼쪽에서 시작하는 것이다.
- "보이는"은 사각형이 비어 있지 않고, IsOffscreen이 거짓이며, 작업표시줄 사각형과 겹치는 것이다. 일부만 걸친 앱 버튼도 잡으려고 "완전히 안" 대신 "겹침"으로 본다.
- UIA는 CacheRequest + FindAll로 필요한 속성만 한 번에 받아 온다. 호출은 한 번에 하나씩만 한다(확인 9).

- [x] **Step 1: 테스트 작성 — `tests/TaskbarScannerTests.cs`**

```csharp
using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    public static class TaskbarScannerTests
    {
        private static readonly PxRect Primary = new PxRect(0, 1032, 1920, 1080);
        private static readonly PxRect Secondary = new PxRect(1920, 1392, 5360, 1440);

        private static ScannedElement El(string type, string className, int left, int right)
        {
            return new ScannedElement(type, className, new PxRect(left, 1032, right, 1080), false, IntPtr.Zero);
        }

        // 13장 6 실측 구성(Windows 11 23H2 주 작업표시줄)을 줄인 것.
        private static List<ScannedElement> Windows11Primary()
        {
            var list = new List<ScannedElement>();
            list.Add(El("Pane", "Taskbar.TaskbarFrameAutomationPeer", 0, 1920));
            list.Add(El("Button", "ToggleButton", 744, 792));
            list.Add(El("Button", "ToggleButton", 792, 840));
            list.Add(El("Button", "ToggleButton", 840, 888));
            list.Add(El("Button", "Taskbar.TaskListButtonAutomationPeer", 888, 936));
            list.Add(El("Button", "Taskbar.TaskListButtonAutomationPeer", 936, 984));
            list.Add(El("Pane", "TrayNotifyWnd", 1650, 1920));
            list.Add(El("Button", "SystemTray.NormalButton", 1680, 1710));
            list.Add(El("Button", "SystemTray.NormalButton", 1650, 1680));
            list.Add(El("Button", "SystemTray.OmniButton", 1780, 1900));
            list.Add(El("Button", "SystemTray.ShowDesktopButton", 1908, 1920));
            list.Add(El("Text", "TextBlock", 1800, 1850));
            return list;
        }

        [Test]
        public static void SystemTrayGivesTheBaseline()   // 7.2.2 1-1
        {
            TaskbarScan scan = ScanRules.Interpret(Windows11Primary(), Primary, 1640, IntPtr.Zero);
            Assert.True(scan.UiaOk, "uia ok");
            Assert.Equal(BaselineSource.SystemTray, scan.Source, "source");
            Assert.Equal(1650, scan.BaselineX.Value, "leftmost SystemTray element");
            Assert.Equal(5, scan.Obstacles.Count, "start, search, task view and two app buttons");
            Assert.Equal(984, scan.Obstacles[4].Right, "last app button");

            // 화면 밖(IsOffscreen)인 SystemTray 요소는 기준선에 쓰지 않는다(7.2.2 1-1).
            List<ScannedElement> withHidden = Windows11Primary();
            withHidden.Add(new ScannedElement("Button", "SystemTray.NormalButton", new PxRect(1500, 1032, 1530, 1080), true, IntPtr.Zero));
            Assert.Equal(1650, ScanRules.Interpret(withHidden, Primary, 1640, IntPtr.Zero).BaselineX.Value, "offscreen tray element ignored");
        }

        [Test]
        public static void PaneAndWin32AreFallbacks()   // 7.2.2 1-2, 1-3
        {
            List<ScannedElement> noSystemTray = Windows11Primary().FindAll(e => !e.ClassName.StartsWith("SystemTray.", StringComparison.Ordinal));
            TaskbarScan pane = ScanRules.Interpret(noSystemTray, Primary, 1700, IntPtr.Zero);
            Assert.Equal(BaselineSource.TrayNotifyPane, pane.Source, "UIA TrayNotifyWnd pane");
            Assert.Equal(1650, pane.BaselineX.Value, "pane left");
            Assert.Equal(5, pane.Obstacles.Count, "obstacles still from UIA");

            List<ScannedElement> noTray = noSystemTray.FindAll(e => e.ClassName != "TrayNotifyWnd");
            TaskbarScan win32 = ScanRules.Interpret(noTray, Primary, 1700, IntPtr.Zero);
            Assert.Equal(BaselineSource.TrayNotifyWindow, win32.Source, "Win32 TrayNotifyWnd");
            Assert.Equal(1700, win32.BaselineX.Value, "window left");
            Assert.Equal(5, win32.Obstacles.Count, "obstacles still from UIA (7.2.1 1)");

            TaskbarScan none = ScanRules.Interpret(noTray, Primary, null, IntPtr.Zero);
            Assert.Equal(BaselineSource.None, none.Source, "nothing found");
            Assert.False(none.BaselineX.HasValue, "no baseline → hidden (7.2.1 3)");
        }

        [Test]
        public static void SecondaryUsesTheClock()   // 7.4 3
        {
            var list = new List<ScannedElement>();
            list.Add(new ScannedElement("Button", "Taskbar.TaskListButtonAutomationPeer", new PxRect(3000, 1392, 3048, 1440), false, IntPtr.Zero));
            list.Add(new ScannedElement("Button", "", new PxRect(3001, 1392, 3049, 1440), false, IntPtr.Zero));   // 옛 MSTaskListWClass 단추(1px 차이)
            list.Add(new ScannedElement("Button", "SystemTray.OmniButton", new PxRect(5260, 1392, 5352, 1440), false, IntPtr.Zero));
            TaskbarScan scan = ScanRules.Interpret(list, Secondary, null, IntPtr.Zero);
            Assert.Equal(BaselineSource.SystemTray, scan.Source, "clock is SystemTray.OmniButton");
            Assert.Equal(5260, scan.BaselineX.Value, "clock left");
            Assert.Equal(2, scan.Obstacles.Count, "both copies of the app button");
        }

        [Test]
        public static void OnlyShownButtonsLeftOfTheBaselineAreObstacles()   // 7.2.1 1
        {
            var self = new IntPtr(1234);
            List<ScannedElement> list = Windows11Primary();
            list.Add(new ScannedElement("Button", "Taskbar.TaskListButtonAutomationPeer", new PxRect(984, 1032, 1032, 1080), true, IntPtr.Zero));   // 화면 밖
            list.Add(new ScannedElement("Button", "x", new PxRect(1100, 1032, 1100, 1080), false, IntPtr.Zero));   // 빈 사각형
            list.Add(new ScannedElement("Button", "x", new PxRect(1100, 900, 1140, 950), false, IntPtr.Zero));     // 작업표시줄 밖
            list.Add(El("ToolBar", "MSTaskListWClass", 900, 1600));
            list.Add(El("Image", "Image", 1200, 1220));
            list.Add(El("Custom", "", 1220, 1240));
            list.Add(El("MenuItem", "", 1300, 1340));                                                              // MenuItem은 장애물
            list.Add(new ScannedElement("Pane", "WindowsForms10.Window", new PxRect(1540, 1032, 1644, 1080), false, self));
            list.Add(new ScannedElement("Button", "x", new PxRect(1560, 1032, 1600, 1080), false, self));        // 자기 창
            list.Add(El("Button", "Widget", 1700, 1720));                                                          // 기준선 오른쪽
            list.Add(new ScannedElement("Button", "x", new PxRect(1400, 1000, 1440, 1040), false, IntPtr.Zero));  // 작업표시줄에 일부만 걸침(확인 13)
            TaskbarScan scan = ScanRules.Interpret(list, Primary, null, self);
            Assert.Equal(7, scan.Obstacles.Count, "5 buttons + the menu item + the partly overlapping button");
            Assert.Equal(1340, scan.Obstacles[5].Right, "menu item");
            Assert.Equal(1440, scan.Obstacles[6].Right, "partly overlapping button counts (overlap, not containment)");
        }

        [Test]
        public static void UiaFailureUsesWin32BaselineWithoutObstacles()   // 7.2.1 2
        {
            TaskbarScan scan = ScanRules.Interpret(null, Primary, 1650, IntPtr.Zero);
            Assert.False(scan.UiaOk, "uia failed");
            Assert.Equal(BaselineSource.TrayNotifyWindow, scan.Source, "win32 baseline");
            Assert.Equal(0, scan.Obstacles.Count, "overlap check skipped");
            Assert.Equal(BaselineSource.None, ScanRules.Interpret(null, Secondary, null, IntPtr.Zero).Source, "secondary has no win32 path");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `ScannedElement`, `ScanRules`, `BaselineSource`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/Native.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace UsageBar
{
    // Win32 선언(3장). 브리지가 쓰는 TerminateProcess만 예외로 Program.cs에 있다(브리지가 이 클래스를 불러오지 않게).
    // 작업 항목마다 이 클래스 끝에 선언을 더한다(T3 요소 수집, T4 미니 창, T5 작업표시줄 관리, T6 GUI 진입, T7 대화상자).
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowExW")]
        public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        // 창 사각형(화면 좌표). 실패하면 빈 사각형.
        public static PxRect WindowRect(IntPtr hwnd)
        {
            RECT r;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out r)) return new PxRect();
            return new PxRect(r.Left, r.Top, r.Right, r.Bottom);
        }

        // 주 작업표시줄의 Win32 TrayNotifyWnd 사각형(7.2.1 2). 없으면 빈 사각형.
        public static PxRect TrayNotifyRect(IntPtr taskbar)
        {
            return WindowRect(FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null));
        }

        public static int? TrayNotifyLeft(IntPtr taskbar)
        {
            PxRect tray = TrayNotifyRect(taskbar);
            if (tray.IsEmpty) return null;
            return tray.Left;
        }
    }
}
```

- [x] **Step 4: 구현 — `src/TaskbarScanner.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Automation;

namespace UsageBar
{
    // 기준선을 어디서 얻었나(7.2.2 1). SystemTray가 아니면 대체 경로다(7.2.1: 바뀔 때만 error.log에 한 번 기록).
    public enum BaselineSource { None, SystemTray, TrayNotifyPane, TrayNotifyWindow }

    // UIA 요소 하나에서 판정에 쓰는 값만 옮긴 것.
    public sealed class ScannedElement
    {
        public string ControlType;   // ControlType.ProgrammaticName에서 앞의 "ControlType."을 뺀 이름(예: "Button")
        public string ClassName;
        public PxRect Rect;          // 화면 좌표. 사각형이 없으면 비어 있다
        public bool Offscreen;
        public IntPtr Hwnd;          // 자기 창(UsageBar 미니 창)을 빼는 데 쓴다

        public ScannedElement(string controlType, string className, PxRect rect, bool offscreen, IntPtr hwnd)
        {
            ControlType = controlType;
            ClassName = className;
            Rect = rect;
            Offscreen = offscreen;
            Hwnd = hwnd;
        }
    }

    public sealed class TaskbarScan
    {
        public bool UiaOk;
        public Exception UiaError;   // UIA 실패 원인. 종류만 기록한다(2장 3)
        public int? BaselineX;
        public BaselineSource Source;
        public List<PxRect> Obstacles = new List<PxRect>();
        public int ElementCount;
        public long ElapsedMs;
    }

    // 7.2.1·7.2.2 1 판정(순수 로직). 클래스 이름은 기준선을 찾는 데만 쓰고 장애물 판정에는 쓰지 않는다.
    public static class ScanRules
    {
        public const string SystemTrayPrefix = "SystemTray.";
        public const string TrayNotifyClass = "TrayNotifyWnd";

        // elements가 null이면 UIA 읽기 실패: Win32 기준선(trayWindowLeft, 주 작업표시줄만)만 쓰고 장애물은 비운다(7.2.1 2).
        public static TaskbarScan Interpret(IList<ScannedElement> elements, PxRect taskbar, int? trayWindowLeft, IntPtr self)
        {
            var scan = new TaskbarScan();
            scan.UiaOk = elements != null;
            int? systemTray = null;
            int? trayPane = null;
            if (elements != null)
            {
                scan.ElementCount = elements.Count;
                foreach (ScannedElement e in elements)
                {
                    if (!IsShown(e, taskbar)) continue;
                    if (e.ClassName != null && e.ClassName.StartsWith(SystemTrayPrefix, StringComparison.Ordinal))
                        systemTray = Math.Min(systemTray ?? int.MaxValue, e.Rect.Left);
                    else if (e.ControlType == "Pane" && e.ClassName == TrayNotifyClass)
                        trayPane = Math.Min(trayPane ?? int.MaxValue, e.Rect.Left);
                }
            }
            if (systemTray.HasValue)
            {
                scan.BaselineX = systemTray;
                scan.Source = BaselineSource.SystemTray;
            }
            else if (trayPane.HasValue)
            {
                scan.BaselineX = trayPane;
                scan.Source = BaselineSource.TrayNotifyPane;
            }
            else if (trayWindowLeft.HasValue)
            {
                scan.BaselineX = trayWindowLeft;
                scan.Source = BaselineSource.TrayNotifyWindow;
            }
            if (elements == null || !scan.BaselineX.HasValue) return scan;
            foreach (ScannedElement e in elements)
            {
                if (!IsShown(e, taskbar)) continue;
                if (e.ControlType != "Button" && e.ControlType != "MenuItem") continue;   // Pane·ToolBar·Text·Image·Custom은 뺀다
                if (self != IntPtr.Zero && e.Hwnd == self) continue;                     // 자기 창
                if (e.Rect.Left >= scan.BaselineX.Value) continue;                       // 기준선 오른쪽(알림 영역)
                scan.Obstacles.Add(e.Rect);
            }
            return scan;
        }

        // 화면에 보이는 요소: 사각형이 비어 있지 않고, IsOffscreen이 거짓이며, 작업표시줄 사각형과 겹친다(7.2.1 1).
        // 일부만 걸친 앱 버튼도 장애물로 잡으려고 "완전히 안"이 아니라 "겹침"으로 본다.
        public static bool IsShown(ScannedElement e, PxRect taskbar)
        {
            return !e.Rect.IsEmpty && !e.Offscreen && e.Rect.Intersects(taskbar);
        }
    }

    // 작업표시줄 하나를 읽는다. UIA 호출은 탐색기를 기다릴 수 있으므로 백그라운드 스레드에서 부르고,
    // 1초 제한과 "이전 호출이 끝나지 않았으면 새로 만들지 않음"은 부르는 쪽(TaskbarHost, T5)이 지킨다(7.2.1, 7.1 4).
    public static class TaskbarScanner
    {
        // UIA 호출은 한 번에 하나씩 한다. 첫 호출을 두 스레드가 동시에 하면 한쪽이 COMException(0x80004005)으로 실패했다(T0 실측).
        private static readonly object UiaGate = new object();

        public static TaskbarScan Scan(IntPtr taskbar, bool primary, IntPtr self)
        {
            var watch = Stopwatch.StartNew();
            PxRect bounds = Native.WindowRect(taskbar);
            int? trayLeft = primary ? Native.TrayNotifyLeft(taskbar) : null;   // 보조 작업표시줄은 Win32 경로를 쓰지 않는다(7.2.1 2)
            List<ScannedElement> elements = null;
            Exception error = null;
            try
            {
                lock (UiaGate)
                {
                    elements = ReadUia(taskbar);
                }
            }
            catch (Exception ex)
            {
                error = ex;
            }
            TaskbarScan scan = ScanRules.Interpret(elements, bounds, trayLeft, self);
            scan.UiaError = error;
            scan.ElapsedMs = watch.ElapsedMilliseconds;
            return scan;
        }

        // 필요한 속성만 한 번에 받아 온다(CacheRequest + FindAll). 요소마다 탐색기에 다시 묻지 않는다.
        private static List<ScannedElement> ReadUia(IntPtr taskbar)
        {
            AutomationElement root = AutomationElement.FromHandle(taskbar);
            var request = new CacheRequest();
            request.Add(AutomationElement.ControlTypeProperty);
            request.Add(AutomationElement.ClassNameProperty);
            request.Add(AutomationElement.BoundingRectangleProperty);
            request.Add(AutomationElement.IsOffscreenProperty);
            request.Add(AutomationElement.NativeWindowHandleProperty);
            request.AutomationElementMode = AutomationElementMode.None;   // 캐시 값만 쓴다
            var list = new List<ScannedElement>();
            using (request.Activate())
            {
                AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                foreach (AutomationElement element in all) list.Add(ToScanned(element));
            }
            return list;
        }

        private static ScannedElement ToScanned(AutomationElement element)
        {
            AutomationElement.AutomationElementInformation info = element.Cached;
            ControlType type = info.ControlType;
            string name = type == null ? "" : type.ProgrammaticName;
            if (name.StartsWith("ControlType.", StringComparison.Ordinal)) name = name.Substring("ControlType.".Length);
            return new ScannedElement(name, info.ClassName, ToPx(info.BoundingRectangle), info.IsOffscreen, new IntPtr(info.NativeWindowHandle));
        }

        private static PxRect ToPx(System.Windows.Rect r)
        {
            if (r.IsEmpty || !Finite(r.Left) || !Finite(r.Top) || !Finite(r.Right) || !Finite(r.Bottom)) return new PxRect();
            return new PxRect((int)Math.Floor(r.Left), (int)Math.Floor(r.Top), (int)Math.Ceiling(r.Right), (int)Math.Ceiling(r.Bottom));
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) < 1e7;
        }
    }
}
```

- [x] **Step 5: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `118 run, 0 failed`.

- [x] **Step 6: 이 PC에서 읽어 보기** — `spikes/build.cmd`의 RenderSheet 줄 다음에 아래 줄을 넣고 `spikes/ScannerCheck.cs`를 만든다.

```bat
if exist ScannerCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\ScannerCheck.exe ScannerCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
```

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using UsageBar;

namespace UsageBarSpikes
{
    // T3: 이 PC의 작업표시줄마다 TaskbarScanner를 세 번 돌려 기준선·장애물·빈 자리·형태·걸린 시간을 보이고,
    // 화면 캡처 위에 장애물(초록), 기준선(빨강), 자리 잡을 창(노랑)을 그려 저장한다. 작업표시줄을 읽기만 한다.
    internal static class ScannerCheck
    {
        private static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : AppDomain.CurrentDomain.BaseDirectory;
            Directory.CreateDirectory(outDir);
            List<IntPtr> taskbars = Native.FindTaskbars();
            for (int i = 0; i < taskbars.Count; i++)
            {
                IntPtr taskbar = taskbars[i];
                string cls = Native.GetClassName(taskbar);
                bool primary = cls == "Shell_TrayWnd";
                TaskbarScan scan = null;
                for (int run = 1; run <= 3; run++)
                {
                    scan = TaskbarScanner.Scan(taskbar, primary, IntPtr.Zero);
                    Console.WriteLine("taskbar " + i + " run " + run + ": " + scan.ElapsedMs + " ms, " + scan.ElementCount + " elements, uiaOk=" + scan.UiaOk
                        + (scan.UiaError == null ? "" : " error=" + scan.UiaError.GetType().Name));
                }
                PxRect rect = UsageBar.Native.WindowRect(taskbar);
                double scale = Native.GetDpiForWindow(taskbar) / 96.0;
                var input = new PlacementInput();
                input.Taskbar = rect;
                input.Scale = scale;
                input.BaselineX = scan.BaselineX;
                input.Obstacles = scan.Obstacles;
                Placement placement = BarPlacement.Compute(input);
                int nearest = int.MinValue;
                foreach (PxRect o in scan.Obstacles) nearest = Math.Max(nearest, o.Right);
                Console.WriteLine("taskbar " + i + " " + cls + " rect=" + rect + " scale=" + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + " source=" + scan.Source + " baseline=" + (scan.BaselineX.HasValue ? scan.BaselineX.Value.ToString(CultureInfo.InvariantCulture) : "-")
                    + " obstacles=" + scan.Obstacles.Count + " nearestRight=" + (nearest == int.MinValue ? "-" : nearest.ToString(CultureInfo.InvariantCulture))
                    + " free=" + placement.FreeWidth + " form=" + placement.Form + " window=" + placement.Window);
                Save(outDir, i, rect, scan, placement);
            }
            return 0;
        }

        private static void Save(string outDir, int index, PxRect rect, TaskbarScan scan, Placement placement)
        {
            if (rect.IsEmpty) return;
            using (Bitmap shot = Native.Capture(rect.Left, rect.Top, rect.Width, rect.Height))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    using (var green = new Pen(Color.Lime, 1))
                    {
                        foreach (PxRect o in scan.Obstacles) g.DrawRectangle(green, o.Left - rect.Left, o.Top - rect.Top, o.Width - 1, o.Height - 1);
                    }
                    if (scan.BaselineX.HasValue)
                    {
                        using (var red = new Pen(Color.Red, 2)) g.DrawLine(red, scan.BaselineX.Value - rect.Left, 0, scan.BaselineX.Value - rect.Left, rect.Height);
                    }
                    if (placement.Form != BarForm.Hidden)
                    {
                        using (var yellow = new Pen(Color.Yellow, 2))
                        {
                            PxRect w = placement.Window;
                            g.DrawRectangle(yellow, w.Left - rect.Left, w.Top - rect.Top, w.Width - 1, w.Height - 1);
                        }
                    }
                }
                int cropWidth = Math.Min(rect.Width, 900);
                using (Bitmap crop = shot.Clone(new Rectangle(rect.Width - cropWidth, 0, cropWidth, rect.Height), shot.PixelFormat))
                using (Bitmap big = Native.Zoom(crop, 2))
                {
                    big.Save(Path.Combine(outDir, "scannercheck-" + index + ".png"), ImageFormat.Png);
                }
            }
        }
    }
}
```

실행: `(cd spikes && cmd //c .\\build.cmd) && spikes/bin/ScannerCheck.exe spikes/bin`
- 출력: 작업표시줄마다 세 번 읽은 시간, 기준선 출처, 장애물 수, 빈 자리, 형태
- 캡처: `spikes/bin/scannercheck-N.png`(장애물 초록, 기준선 빨강, 자리 잡을 창 노랑)

Claude가 캡처를 열어 초록 상자가 앱 버튼과 맞는지, 빨간 선이 알림 영역(보조는 시계) 왼쪽 끝에 있는지 본다. 읽는 시간은 설계서 7.2.3 실측 문장에 덧붙인다(T0 측정: 첫 회 110~200ms, 이후 20~80ms).
- [x] **Step 7: 검토** (공통). 검토 초점: 7.2.1·7.2.2 1 규칙(클래스 이름은 기준선에만 쓰는지, 자기 창 제외, 보조 작업표시줄의 Win32 경로 없음), UIA 예외가 밖으로 나가지 않는지, 확인 9.
- [x] **Step 8: 마무리** — 커밋 메시지 예:

```
feat: 작업표시줄 요소 읽기 추가(T3)

- TaskbarScanner: UIA(CacheRequest + FindAll, 한 번에 하나씩)로 기준선·장애물, 주 작업표시줄은 Win32 TrayNotifyWnd 보조
- ScanRules: SystemTray. → TrayNotifyWnd → 숨김, 장애물은 보이는 Button·MenuItem(7.2.1)
- Native.cs 시작, 테스트 5개, spikes/ScannerCheck로 이 PC 확인
```

---

## T4. 미니 창

**Files:**
- Modify: `src/Native.cs`(클래스 끝에 추가), `spikes/build.cmd`(한 줄 추가)
- Create: `src/BarWindow.cs`, `spikes/BarCheck.cs`

**Interfaces:**
- Consumes: `BarPainter`(T1), `PxRect`(T2), `Native`(T3)
- Produces:
  - `delegate bool OwnerMessageHandler(ref Message m)`, `OwnerWindow`(`Caption`, `AddHandler`, `Dispose`)
  - `BarWindow(IntPtr taskbar, OwnerWindow owner, bool forceOverlay)`: `Taskbar`, `Attached`, `Visible`, `event Action<BarWindow> RightClick`, `Show(PxRect screenRect, string key, Func<Bitmap> paint)`, `Hide()`, `KeepOnTop()`, `SetTooltip(string)`, `Dispose()`
  - `PopupMenu.Item(int id, string text, bool isChecked)`, `PopupMenu.Item.Line()`, `PopupMenu.Show(OwnerWindow, IList<Item>)` → 고른 Id(없으면 0)
  - Native: 창·레이어드 창·툴팁·메뉴 선언, `Native.InitCommonControls()`, `Native.UpdateLayered(IntPtr, Bitmap)`

**방식(7.1, 13장 1·10에서 확인한 방식):**
- 미니 창은 WS_POPUP 레이어드 창(`WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOPARENTNOTIFY`, V1과 같음)으로 만든 뒤 WS_CHILD로 바꾸고 `SetParent`로 작업표시줄에 붙인다. 실패하면 그 작업표시줄만 최상위 겹침 창으로 둔다.
- V1과 다른 점: 겹침 창에 필요한 `WS_EX_NOACTIVATE`(7.1 2, 자식 창에는 영향 없음)와, 눌러도 활성 창이 바뀌지 않게 하는 `WM_MOUSEACTIVATE` → `MA_NOACTIVATE`를 더했다. Step 6에서 툴팁·메뉴·바깥 클릭으로 닫힘을 함께 확인하고, 문제가 있으면 뺀다.
- 툴팁·메뉴의 주인은 우리 주인 창이다. WM_CONTEXTMENU는 작업표시줄로 넘기지 않는다.
- 위치·크기·그림이 같으면 아무것도 하지 않는다.

- [x] **Step 1: 구현 — `src/Native.cs` 끝에 추가** — `Native` 클래스를 닫는 `    }`(네임스페이스를 닫는 `}` 바로 위) 앞에 넣는다.

```csharp

        // ── T4: 미니 창(레이어드 창, 자식 창 붙이기, 툴팁, 메뉴) ──

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const uint WS_POPUP = 0x80000000;
        public const uint WS_CHILD = 0x40000000;
        public const uint WS_CLIPSIBLINGS = 0x04000000;
        public const uint WS_EX_NOPARENTNOTIFY = 0x00000004;
        public const uint WS_EX_TOPMOST = 0x00000008;
        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_LAYERED = 0x00080000;
        public const uint WS_EX_NOACTIVATE = 0x08000000;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const int SW_HIDE = 0;
        public const int WM_NULL = 0x0000;
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;
        public const int WM_CONTEXTMENU = 0x007B;
        public const int WM_RBUTTONUP = 0x0205;
        public const uint TTS_ALWAYSTIP = 0x01;
        public const uint TTS_NOPREFIX = 0x02;
        public const uint TTF_IDISHWND = 0x0001;
        public const uint TTF_SUBCLASS = 0x0010;
        public const uint TTM_SETMAXTIPWIDTH = 0x0418;
        public const uint TTM_ADDTOOLW = 0x0432;
        public const uint TTM_UPDATETIPTEXTW = 0x0439;
        public const uint MF_STRING = 0x0000;
        public const uint MF_CHECKED = 0x0008;
        public const uint MF_SEPARATOR = 0x0800;
        public const uint TPM_RIGHTBUTTON = 0x0002;
        public const uint TPM_RETURNCMD = 0x0100;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INITCOMMONCONTROLSEX
        {
            public int dwSize;
            public uint dwICC;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct TOOLINFO
        {
            public int cbSize;
            public uint uFlags;
            public IntPtr hwnd;
            public IntPtr uId;
            public RECT rect;
            public IntPtr hinst;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszText;
            public IntPtr lParam;
            public IntPtr lpReserved;
        }

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        public static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        public static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetParent(IntPtr child, IntPtr parent);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hwnd, int command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ScreenToClient(IntPtr hwnd, ref POINT point);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE size, IntPtr hdcSrc, ref POINT pptSrc, uint key, ref BLENDFUNCTION blend, uint flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")]
        public static extern IntPtr CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        public static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
        public static extern IntPtr SendToolInfo(IntPtr hwnd, uint msg, IntPtr wParam, ref TOOLINFO info);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "AppendMenuW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr id, string text);

        [DllImport("user32.dll")]
        public static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyMenu(IntPtr menu);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hwnd);

        [DllImport("comctl32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc);

        // 툴팁 컨트롤을 쓰기 전에 한 번 부른다(공용 컨트롤 v6, app.manifest).
        public static void InitCommonControls()
        {
            var icc = new INITCOMMONCONTROLSEX();
            icc.dwSize = Marshal.SizeOf(typeof(INITCOMMONCONTROLSEX));
            icc.dwICC = 0x000000FF;   // ICC_WIN95_CLASSES(툴팁 포함)
            InitCommonControlsEx(ref icc);
        }

        // 32bpp ARGB 비트맵을 픽셀 단위 알파로 레이어드 창에 올린다(6.1). 위치는 바꾸지 않고 크기는 비트맵에 맞춘다.
        public static bool UpdateLayered(IntPtr hwnd, System.Drawing.Bitmap bitmap)
        {
            // GetHbitmap만 예외를 낼 수 있으므로 DC보다 먼저 얻어, 예외가 나도 풀 자원이 없게 한다.
            IntPtr hBitmap = bitmap.GetHbitmap(System.Drawing.Color.FromArgb(0));
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr memory = CreateCompatibleDC(screen);
            IntPtr old = SelectObject(memory, hBitmap);
            try
            {
                var size = new SIZE();
                size.cx = bitmap.Width;
                size.cy = bitmap.Height;
                var source = new POINT();
                var blend = new BLENDFUNCTION();
                blend.BlendOp = 0;                // AC_SRC_OVER
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1;            // AC_SRC_ALPHA
                return UpdateLayeredWindow(hwnd, screen, IntPtr.Zero, ref size, memory, ref source, 0, ref blend, 2 /* ULW_ALPHA */);
            }
            finally
            {
                SelectObject(memory, old);
                DeleteObject(hBitmap);
                DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }
```

- [x] **Step 2: 구현 — `src/BarWindow.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UsageBar
{
    internal delegate bool OwnerMessageHandler(ref Message m);

    // 툴팁·메뉴·대화상자의 주인이 되는 보이지 않는 최상위 창. 다른 프로세스(탐색기) 창을 주인으로 쓰지 않는다(13장 10).
    // 방송 메시지(TaskbarCreated, WM_DISPLAYCHANGE, WM_SETTINGCHANGE)도 여기서 받는다. 메시지 전용 창은 방송을 받지 못한다(7.3).
    internal sealed class OwnerWindow : NativeWindow, IDisposable
    {
        public const string Caption = "UsageBar.Owner.7d0c5e7a";   // 두 번째 실행이 이 이름으로 찾는다(6.5, T6)

        private readonly List<OwnerMessageHandler> handlers = new List<OwnerMessageHandler>();

        public OwnerWindow()
        {
            var cp = new CreateParams();
            cp.Caption = Caption;
            cp.Style = unchecked((int)Native.WS_POPUP);
            cp.ExStyle = (int)Native.WS_EX_TOOLWINDOW;
            CreateHandle(cp);
        }

        // 처리기가 true를 돌려주면 메시지를 처리한 것으로 보고 뒤 처리기와 기본 처리를 건너뛴다.
        public void AddHandler(OwnerMessageHandler handler)
        {
            handlers.Add(handler);
        }

        protected override void WndProc(ref Message m)
        {
            foreach (OwnerMessageHandler handler in handlers.ToArray())
            {
                if (handler(ref m)) return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    // 작업표시줄 하나에 붙는 미니 창(7.1). 기본은 작업표시줄의 자식 레이어드 창(13장 1·5에서 확인한 방식)이고,
    // 붙이기에 실패하면 그 작업표시줄만 겹침 창(최상위 창)으로 띄운다(7.1 2, 7.4 6). UI 스레드에서만 쓴다.
    internal sealed class BarWindow : NativeWindow, IDisposable
    {
        public readonly IntPtr Taskbar;
        public event Action<BarWindow> RightClick;

        private readonly OwnerWindow owner;
        private readonly bool attached;
        private IntPtr tooltip;
        private string tooltipText;
        private string paintKey;
        private PxRect shown;
        private bool visible;

        public BarWindow(IntPtr taskbar, OwnerWindow owner, bool forceOverlay)
        {
            Taskbar = taskbar;
            this.owner = owner;
            var cp = new CreateParams();
            cp.Caption = "UsageBar";
            cp.Style = unchecked((int)Native.WS_POPUP);
            // V1(13장 1·10)과 같은 LAYERED | TOOLWINDOW | NOPARENTNOTIFY(작업표시줄에 WM_PARENTNOTIFY를 보내지 않는다).
            // NOACTIVATE는 겹침 창에 필요하고(7.1 2) 자식 창에는 영향이 없다.
            cp.ExStyle = (int)(Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOPARENTNOTIFY | Native.WS_EX_NOACTIVATE);
            CreateHandle(cp);
            attached = !forceOverlay && TryAttach();
            CreateTooltip();
        }

        // 자식 창 방식이면 true. 겹침 방식이면 false(전체 화면·자동 숨김 판단은 TaskbarHost가 한다, 7.1 2).
        public bool Attached
        {
            get { return attached; }
        }

        public bool Visible
        {
            get { return visible; }
        }

        // 7.1 1: WS_CHILD로 바꾼 뒤 SetParent로 작업표시줄에 붙인다. 실패하면 최상위 창으로 되돌린다.
        private bool TryAttach()
        {
            Native.SetWindowLong(Handle, Native.GWL_STYLE, unchecked((int)(Native.WS_CHILD | Native.WS_CLIPSIBLINGS)));
            Native.SetParent(Handle, Taskbar);
            if (Native.GetParent(Handle) == Taskbar) return true;
            Native.SetWindowLong(Handle, Native.GWL_STYLE, unchecked((int)Native.WS_POPUP));
            return false;
        }

        // rect: 화면 좌표(BarPlacement 결과). key가 같으면 다시 그리지 않고, 사각형이 같으면 옮기지 않는다(7.2.3).
        public void Show(PxRect rect, string key, Func<Bitmap> paint)
        {
            if (Handle == IntPtr.Zero || rect.IsEmpty) return;
            bool resized = !visible || rect.Width != shown.Width || rect.Height != shown.Height;
            if (resized || key != paintKey)
            {
                using (Bitmap bitmap = paint())
                {
                    // 실패하면 key를 비워 다음 Show에서 다시 그린다.
                    paintKey = Native.UpdateLayered(Handle, bitmap) ? key : null;
                }
            }
            if (visible && rect.Equals(shown)) return;
            int x = rect.Left;
            int y = rect.Top;
            if (attached)
            {
                var point = new Native.POINT();
                point.X = x;
                point.Y = y;
                Native.ScreenToClient(Taskbar, ref point);   // 자식 창은 작업표시줄 클라이언트 좌표로 놓는다
                x = point.X;
                y = point.Y;
            }
            Native.SetWindowPos(Handle, attached ? Native.HWND_TOP : Native.HWND_TOPMOST, x, y, rect.Width, rect.Height,
                Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            shown = rect;
            visible = true;
        }

        public void Hide()
        {
            if (!visible || Handle == IntPtr.Zero) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            visible = false;
        }

        // 겹침 방식: 작업표시줄을 누르면 작업표시줄이 최상위 무리의 맨 앞으로 오므로 다시 앞으로 올린다.
        public void KeepOnTop()
        {
            if (attached || !visible || Handle == IntPtr.Zero) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        public void SetTooltip(string text)
        {
            text = text ?? "";
            if (tooltip == IntPtr.Zero || text == tooltipText) return;
            Native.TOOLINFO info = ToolInfo(text);
            Native.SendToolInfo(tooltip, Native.TTM_UPDATETIPTEXTW, IntPtr.Zero, ref info);
            tooltipText = text;
        }

        // 6.4 툴팁. 주인은 우리 주인 창이다(13장 10). 여러 줄(\r\n)을 쓰려면 최대 폭을 정해야 한다.
        private void CreateTooltip()
        {
            tooltip = Native.CreateWindowEx(Native.WS_EX_TOPMOST, "tooltips_class32", null, Native.WS_POPUP | Native.TTS_ALWAYSTIP | Native.TTS_NOPREFIX,
                0, 0, 0, 0, owner.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (tooltip == IntPtr.Zero) return;
            Native.SendMessage(tooltip, Native.TTM_SETMAXTIPWIDTH, IntPtr.Zero, new IntPtr(4000));
            Native.TOOLINFO info = ToolInfo("");
            Native.SendToolInfo(tooltip, Native.TTM_ADDTOOLW, IntPtr.Zero, ref info);
            tooltipText = "";
        }

        private Native.TOOLINFO ToolInfo(string text)
        {
            var info = new Native.TOOLINFO();
            info.cbSize = Marshal.SizeOf(typeof(Native.TOOLINFO));
            info.uFlags = Native.TTF_IDISHWND | Native.TTF_SUBCLASS;
            info.hwnd = Handle;
            info.uId = Handle;
            info.lpszText = text;
            return info;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_MOUSEACTIVATE:
                    // 눌러도 활성 창이 바뀌지 않게 한다. V1에는 없던 처리라 T4 Step 6에서 툴팁·메뉴와 함께 확인한다.
                    m.Result = new IntPtr(Native.MA_NOACTIVATE);
                    return;
                case Native.WM_RBUTTONUP:
                    if (RightClick != null) RightClick(this);
                    return;
                case Native.WM_CONTEXTMENU:
                    return;   // 부모(작업표시줄)로 넘기면 작업표시줄 메뉴가 뜬다(13장 10)
            }
            base.WndProc(ref m);
        }

        // 탐색기가 다시 시작되면 부모와 함께 이 창도 이미 없어졌을 수 있다(Handle이 0).
        public void Dispose()
        {
            if (tooltip != IntPtr.Zero)
            {
                Native.DestroyWindow(tooltip);
                tooltip = IntPtr.Zero;
            }
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    // Win32 팝업 메뉴(6.5). 주인 창을 앞으로 가져와야 메뉴 바깥을 눌렀을 때 닫힌다(13장 10).
    internal static class PopupMenu
    {
        public sealed class Item
        {
            public readonly int Id;          // 1 이상. 0은 "고르지 않음"
            public readonly string Text;
            public readonly bool Checked;
            public readonly bool Separator;

            public Item(int id, string text, bool isChecked)
            {
                Id = id;
                Text = text;
                Checked = isChecked;
            }

            private Item()
            {
                Separator = true;
            }

            public static Item Line()
            {
                return new Item();
            }
        }

        // 마우스 위치에 띄우고 고른 Id를 돌려준다. 고르지 않으면 0.
        public static int Show(OwnerWindow owner, IList<Item> items)
        {
            IntPtr menu = Native.CreatePopupMenu();
            try
            {
                foreach (Item item in items)
                {
                    if (item.Separator) Native.AppendMenu(menu, Native.MF_SEPARATOR, IntPtr.Zero, null);
                    else Native.AppendMenu(menu, Native.MF_STRING | (item.Checked ? Native.MF_CHECKED : 0), new IntPtr(item.Id), item.Text);
                }
                Native.POINT point;
                Native.GetCursorPos(out point);
                Native.SetForegroundWindow(owner.Handle);
                int command = Native.TrackPopupMenuEx(menu, Native.TPM_RIGHTBUTTON | Native.TPM_RETURNCMD, point.X, point.Y, owner.Handle, IntPtr.Zero);
                Native.PostMessage(owner.Handle, Native.WM_NULL, IntPtr.Zero, IntPtr.Zero);
                return command;
            }
            finally
            {
                Native.DestroyMenu(menu);
            }
        }
    }
}
```

- [x] **Step 3: 빌드·테스트** — `cmd //c .\\build.cmd && dist/tests.exe` → `118 run, 0 failed`. 화면 코드라 이 항목에는 자동 테스트가 없다.

- [x] **Step 4: 확인 도구** — `spikes/build.cmd`의 ScannerCheck 줄 다음에 아래 줄을 넣고 `spikes/BarCheck.cs`를 만든다.

```bat
if exist BarCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:winexe /out:bin\BarCheck.exe BarCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
```

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using UsageBar;

namespace UsageBarSpikes
{
    // T4: 실제 BarWindow로 작업표시줄마다 미니 창을 띄운다(예시 값 81%/59%, 시작할 때 한 번 읽은 자리).
    // 우클릭 → "종료". 10분 뒤(--seconds N이면 N초 뒤) 스스로 끝난다. 기록: bin\BarCheck.log
    // 인자: --overlay(겹침 방식으로 띄움), --form A|B|E(형태를 강제하고 기준선에 맞춰 둔다), --seconds N
    internal static class BarCheck
    {
        private static StreamWriter log;

        [STAThread]
        private static int Main(string[] args)
        {
            bool overlay = Array.IndexOf(args, "--overlay") >= 0;
            int formIndex = Array.IndexOf(args, "--form");
            string forced = formIndex >= 0 && formIndex + 1 < args.Length ? args[formIndex + 1].ToUpperInvariant() : null;
            int secondsIndex = Array.IndexOf(args, "--seconds");
            int seconds = secondsIndex >= 0 && secondsIndex + 1 < args.Length ? int.Parse(args[secondsIndex + 1], CultureInfo.InvariantCulture) : 600;
            log = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BarCheck.log"), false, new UTF8Encoding(false));
            log.AutoFlush = true;
            log.WriteLine("start " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + " overlay=" + overlay + " form=" + (forced ?? "-"));

            UsageBar.Native.InitCommonControls();
            var owner = new OwnerWindow();
            long now = UnixTime.Now();
            var snapshot = new UsageSnapshot();
            snapshot.UpdatedAt = now - 180;
            snapshot.Available = true;
            snapshot.FiveHour = new LimitWindow(81.4, now + 4800);
            snapshot.SevenDay = new LimitWindow(59, now + 3 * 86400 + 4 * 3600);
            BarModel model = BarModel.From(snapshot, now, 50, 80, 30);
            BarTheme theme = BarTheme.For(IsLight());
            Lang lang = Localization.Resolve("auto", CultureInfo.CurrentUICulture);
            string tip = UsageFormatter.Tooltip(snapshot, ConnectionState.Connected, now, lang, CultureInfo.CurrentCulture, TimeZoneInfo.Local);

            var bars = new List<BarWindow>();
            foreach (IntPtr taskbar in Native.FindTaskbars())
            {
                bool primary = Native.GetClassName(taskbar) == "Shell_TrayWnd";
                var bar = new BarWindow(taskbar, owner, overlay);
                TaskbarScan scan = TaskbarScanner.Scan(taskbar, primary, bar.Handle);
                PxRect rect = UsageBar.Native.WindowRect(taskbar);
                double scale = UsageBar.Native.GetDpiForWindow(taskbar) / 96.0;
                var input = new PlacementInput();
                input.Taskbar = rect;
                input.Scale = scale;
                input.BaselineX = scan.BaselineX;
                input.Obstacles = scan.Obstacles;
                Placement placement = BarPlacement.Compute(input);
                if (forced != null && scan.BaselineX.HasValue)
                {
                    placement.Form = forced == "B" ? BarForm.B : forced == "E" ? BarForm.E : BarForm.A;
                    int right = scan.BaselineX.Value - BarSizes.Scaled(BarPlacement.Margin, scale);
                    placement.Window = new PxRect(right - BarSizes.Scaled(BarSizes.Width(placement.Form), scale), rect.Top, right, rect.Bottom);
                }
                log.WriteLine("taskbar primary=" + primary + " rect=" + rect + " scale=" + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + " attached=" + bar.Attached + " source=" + scan.Source + " baseline=" + scan.BaselineX + " obstacles=" + scan.Obstacles.Count
                    + " free=" + placement.FreeWidth + " form=" + placement.Form + " window=" + placement.Window + " scanMs=" + scan.ElapsedMs);
                if (placement.Form != BarForm.Hidden)
                {
                    BarForm form = placement.Form;
                    PxRect window = placement.Window;
                    bar.Show(window, "check", () => BarPainter.Paint(form, model, theme, scale, window.Width, window.Height));
                }
                bar.SetTooltip(tip);
                bar.RightClick += delegate
                {
                    var items = new List<PopupMenu.Item>();
                    items.Add(new PopupMenu.Item(1, "종료", false));
                    int command = PopupMenu.Show(owner, items);
                    log.WriteLine("menu command=" + command);
                    if (command == 1) Application.Exit();
                };
                bars.Add(bar);
            }
            var stop = new Timer();
            stop.Interval = seconds * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            foreach (BarWindow bar in bars) bar.Dispose();
            owner.Dispose();
            log.WriteLine("exit");
            log.Dispose();
            return 0;
        }

        private static bool IsLight()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                return value is int && (int)value == 1;
            }
        }
    }
}
```

- [x] **Step 5: 잠깐 띄워 캡처** — `(cd spikes && cmd //c .\\build.cmd) && (spikes/bin/BarCheck.exe --seconds 8 &) ; sleep 3; spikes/bin/ShotSpike.exe spikes/bin/t4`. `spikes/bin/BarCheck.log`(작업표시줄마다 attached·자리·형태)와 캡처를 Claude가 확인한다. T0에서 5초 실행으로 보조 작업표시줄의 A가 정상임을 봤다.
- [x] **Step 6: Nas와 화면 확인** — `spikes/bin/BarCheck.exe`(10분 뒤 스스로 끝남)를 띄우고 다음을 확인한다.
  - 위치: 알림 영역(보조는 시계) 바로 왼쪽이고 아이콘과 겹치지 않는다. 자리가 없는 작업표시줄에는 보이지 않는다(로그 `form=Hidden`).
  - 툴팁 3줄이 뜬다(글자 사이 빈 곳 포함).
  - 우클릭하면 우리 메뉴만 뜨고, 바깥을 누르면 닫히며, "종료"가 동작한다(V1에 없던 `MA_NOACTIVATE`가 있어도 같은지).
  - 작업표시줄 빈 곳·앱 아이콘을 누른 뒤에도 보인다.
  - `--form B`, `--form E`: 압축형·최소형 모양이 시안과 같다.
  - `--overlay`: 겹침 창으로 작업표시줄 위에 뜬다. 작업표시줄을 누른 뒤 다시 위로 오는지는 T5에서 본다.
- [x] **Step 7: 검토** (공통). 검토 초점: 7.1 1·2와 13장 1·10의 방식(WS_CHILD 뒤 SetParent, 주인 창, WM_CONTEXTMENU 막기, MA_NOACTIVATE), 알파 1, 툴팁 여러 줄, GDI·창 자원 해제, 탐색기가 다시 시작돼 창이 먼저 없어진 경우의 Dispose.
- [x] **Step 8: 마무리** — 커밋 메시지 예:

```
feat: 작업표시줄 미니 창 추가(T4)

- BarWindow: 작업표시줄 자식 레이어드 창(실패 시 겹침 창), UpdateLayeredWindow, 툴팁, 같으면 다시 안 그림
- OwnerWindow(툴팁·메뉴 주인, 방송 메시지), PopupMenu
- Native에 창·툴팁·메뉴 선언, spikes/BarCheck로 화면 확인
```

---

## T5. 작업표시줄 관리

**Files:**
- Modify: `src/Native.cs`(클래스 끝에 추가), `spikes/build.cmd`(한 줄 추가)
- Create: `src/TaskbarHost.cs`, `tests/TaskbarHostTests.cs`, `spikes/HostCheck.cs`

**Interfaces:**
- Consumes: `TaskbarScanner`(T3), `BarWindow`·`OwnerWindow`(T4), `BarPlacement`(T2), `BarPainter`(T1)
- Produces:
  - `WindowRules.IsAppWindow(uint exStyle, bool hasOwner)`, `CoversMonitor(PxRect, PxRect)`, `IsFullScreen(PxRect, PxRect, bool captionedMaximized)`, `TaskbarOffScreen(PxRect, PxRect)`, `IsShellClass(string)`
  - `BarState(BarModel model, BarTheme theme, string tooltip, int offsetX)`
  - `TaskbarHost(OwnerWindow owner, bool forceOverlay)`: `Start()`, `SetState(BarState)`, `RescanAll()`, `event Action<BarWindow> RightClick`, `event Action<string> Traced`(확인용 기록), `Dispose()`. UI 스레드에서만 쓰고, `Start` 전에 UI 동기화 문맥(`WindowsFormsSynchronizationContext`)이 있어야 한다(없으면 `Start`가 예외). await 뒤 코드가 UI 스레드로 돌아오게 하기 위해서다
  - 상수 `ScanTimeoutMs` 1000, `CheckIntervalMs` 2000, `EventDelayMs` 300, `RecreateDelayMs` 1000
  - Native: `ScanTopLevel()`(작업표시줄 목록 + 모니터별 보이는 앱 창 목록, 가상 데스크톱에 가려진 창 제외), `IsAppWindow(IntPtr)`, `IsCloaked`, `IsCaptionedMaximized`, WinEvent 훅, `MonitorRect`, `UserNotificationState`, `RegisterWindowMessage`, `ClassName`, `IsWindow` 등

**동작:**
- 작업표시줄마다 미니 창 하나(7.4 1·2): 주 작업표시줄을 맨 앞에 둔다. 새 작업표시줄에는 창을 만들고, 사라진 작업표시줄의 창은 없앤다. 창을 만들지 못한 작업표시줄은 기억해 두고 다음 목록 다시 만들기 때 다시 만든다(기록은 작업표시줄마다 한 번, 2초 점검이 되풀이하지 않음, T5 검토).
- 다시 읽는 시점(7.2.3):
  - 최상위 앱 창의 생성·제거·표시·숨김 이벤트: 첫 이벤트부터 300ms를 모으고(타이머를 다시 걸지 않아 밀리지 않음), 끝났을 때 모니터별 앱 창 목록이 바뀌었으면 다시 읽는다
  - 2초 점검: 작업표시줄 목록, 모니터별 보이는 앱 창 목록(창을 다른 모니터로 옮긴 경우도 잡음, 확인 12. 다른 가상 데스크톱에 있어 가려진 창은 빼서 데스크톱을 바꿔도 잡음, T5 검토), 작업표시줄 사각형·DPI, 주 작업표시줄 TrayNotifyWnd 사각형을 비교해 바뀌었을 때만
  - 테마 변경(`RescanAll`)
- UIA 읽기(7.2.1): `Task.Run`으로 백그라운드에서 1초 제한으로 읽는다. 1초에는 다른 작업표시줄의 UIA 호출을 기다리는 시간도 들어간다(T5 검토 결정). 이전 호출이 끝나지 않았으면 새로 만들지 않고, 대신 다음 2초 점검에서 다시 읽는다(T5 검토). 시간을 넘기면 직전 결과를 유지하고 다음 점검에서 다시 읽는다.
- UIA 실패(확인 9): 한 번 성공한 뒤의 실패는 직전 결과를 유지한다. Win32 대체 경로는 UIA를 한 번도 못 읽었을 때만 쓴다.
- 자동 숨김(확인 18): 작업표시줄이 화면 밖에 있으면 읽지 않고 직전 자리를 유지하며, 나타난 뒤 점검에서 다시 읽는다. 읽는 동안 작업표시줄이 움직였으면 결과를 버리고(기록하지 않음) 다음 점검에서 다시 읽는다(T5 검토).
- 기록: 대체 경로로 바뀔 때와 UIA가 실패하기 시작할 때만 error.log에 한 번 쓴다. 쓴 상태는 주·보조 작업표시줄별로 두므로 창을 다시 만들어도 다시 쓰지 않고, 버린 결과는 기록하지 않는다.
- 탐색기 다시 시작(7.3): TaskbarCreated를 받으면 1초 뒤 다시 붙인다. 2초 점검에서 작업표시줄이 사라졌으면 목록을 다시 만든다.
- 새로 만든 작업표시줄 창(시작, 탐색기 재시작, 늦게 생긴 보조 작업표시줄)은 1초·3초 뒤에 한 번씩 더 읽는다(T3 검토). 다 그려지기 전의 작업표시줄을 읽어 앱 버튼과 겹친 채 남지 않게 하기 위해서다.
- 모니터 구성 변경(7.4 4): WM_DISPLAYCHANGE 때 바로, 그리고 1초·3초 뒤에 목록을 다시 만든다. DPI는 읽을 때마다 새로 읽는다(7.4 5).
- 겹침 방식(7.1 2): 그 모니터를 덮는 전경 창(제목 표시줄이 있는 최대화 창 제외, T5 검토 결정)이 있거나 작업표시줄이 화면 밖에 있으면 숨긴다. 전경 창이 바뀔 때와 2초 점검 때 작업표시줄보다 위로 다시 올린다.
- 그리기 실패: 그 창만 숨기고 다음에 다시 그린다. 예외를 훅 콜백·타이머 밖으로 내보내지 않고, 기록은 실패가 시작될 때 한 번만 쓴다(T5 검토).

- [x] **Step 1: 테스트 작성 — `tests/TaskbarHostTests.cs`**

```csharp
namespace UsageBar.Tests
{
    public static class TaskbarHostTests
    {
        [Test]
        public static void AppWindowsAreUnownedOrAppWindowStyled()   // 7.2.3 이벤트 거르기
        {
            Assert.True(WindowRules.IsAppWindow(0, false), "plain unowned window");
            Assert.False(WindowRules.IsAppWindow(0, true), "owned window (dialogs, menus)");
            Assert.False(WindowRules.IsAppWindow(WindowRules.ToolWindowStyle, false), "tool window");
            Assert.True(WindowRules.IsAppWindow(WindowRules.AppWindowStyle | WindowRules.ToolWindowStyle, true), "WS_EX_APPWINDOW wins");
        }

        [Test]
        public static void OverlayHidesForFullScreenAndAutoHide()   // 7.1 2
        {
            var monitor = new PxRect(0, 0, 1920, 1080);
            Assert.True(WindowRules.CoversMonitor(new PxRect(0, 0, 1920, 1080), monitor), "exactly the monitor");
            Assert.True(WindowRules.CoversMonitor(new PxRect(-8, -8, 1928, 1088), monitor), "bigger than the monitor");
            Assert.False(WindowRules.CoversMonitor(new PxRect(-8, -8, 1928, 1040), monitor), "maximized window leaves the taskbar");
            Assert.False(WindowRules.CoversMonitor(new PxRect(0, 0, 1920, 1080), new PxRect()), "unknown monitor");
            Assert.False(WindowRules.IsFullScreen(new PxRect(-8, -8, 1928, 1088), monitor, true), "maximized window with a title bar while the taskbar auto-hides");
            Assert.True(WindowRules.IsFullScreen(new PxRect(0, 0, 1920, 1080), monitor, false), "borderless full screen");
            Assert.False(WindowRules.IsFullScreen(new PxRect(-8, -8, 1928, 1040), monitor, false), "window that leaves the taskbar");
            Assert.False(WindowRules.TaskbarOffScreen(new PxRect(0, 1032, 1920, 1080), monitor), "taskbar shown");
            Assert.True(WindowRules.TaskbarOffScreen(new PxRect(0, 1078, 1920, 1126), monitor), "auto-hidden below the screen");
            Assert.True(WindowRules.TaskbarOffScreen(new PxRect(0, 1060, 1920, 1108), monitor), "sliding in");
        }

        [Test]
        public static void ShellWindowsAreNotFullScreenApps()
        {
            Assert.True(WindowRules.IsShellClass("Progman"), "desktop");
            Assert.True(WindowRules.IsShellClass("WorkerW"), "desktop worker");
            Assert.True(WindowRules.IsShellClass("Shell_SecondaryTrayWnd"), "secondary taskbar");
            Assert.False(WindowRules.IsShellClass("Chrome_WidgetWin_1"), "browser");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `WindowRules`를 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/Native.cs` 끝에 추가** (T4와 같은 자리)

```csharp

        // ── T5: 작업표시줄 목록, 최상위 창 이벤트, 모니터 ──

        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
        public delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_OBJECT_CREATE = 0x8000;
        public const uint EVENT_OBJECT_HIDE = 0x8003;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        public const int OBJID_WINDOW = 0;
        public const int CHILDID_SELF = 0;
        public const uint GW_OWNER = 4;
        public const uint GA_ROOT = 2;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const int QUNS_BUSY = 2;
        public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        public const int QUNS_PRESENTATION_MODE = 4;
        public const int DWMWA_CLOAKED = 14;
        public const uint WS_CAPTION = 0x00C00000;

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")]
        private static extern int GetClassNameW(IntPtr hwnd, StringBuilder name, int max);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsZoomed(IntPtr hwnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")]
        public static extern uint RegisterWindowMessage(string name);

        public static string ClassName(IntPtr hwnd)
        {
            var name = new StringBuilder(256);
            GetClassNameW(hwnd, name, name.Capacity);
            return name.ToString();
        }

        // 최상위 창을 한 번 훑어 작업표시줄 목록(주 작업표시줄을 맨 앞에)과 모니터별 보이는 앱 창 목록을 얻는다
        // (7.4 1, 7.2.3 2초 점검의 싼 값). 모니터별로 적으므로 창을 다른 모니터로 옮겨도 값이 바뀐다(확인 12).
        // 다른 가상 데스크톱의 창은 가려져(cloaked) 있어도 IsWindowVisible이 참이므로 뺀다. 수 대신 목록이라
        // 창 수가 같아도 구성이 바뀌면(가상 데스크톱 전환 등) 값이 바뀐다(7.2.3, T5 검토).
        public sealed class TopLevel
        {
            public readonly List<IntPtr> Taskbars = new List<IntPtr>();
            public string AppWindows = "";   // "모니터:창,창,…;" 목록. 비교에만 쓴다
        }

        public static TopLevel ScanTopLevel()
        {
            var result = new TopLevel();
            var perMonitor = new SortedDictionary<long, List<long>>();
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                string cls = ClassName(hwnd);
                if (cls == "Shell_TrayWnd") result.Taskbars.Insert(0, hwnd);
                else if (cls == "Shell_SecondaryTrayWnd") result.Taskbars.Add(hwnd);
                else if (IsWindowVisible(hwnd) && IsAppWindow(hwnd) && !IsCloaked(hwnd))
                {
                    long monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST).ToInt64();
                    List<long> windows;
                    if (!perMonitor.TryGetValue(monitor, out windows))
                    {
                        windows = new List<long>();
                        perMonitor[monitor] = windows;
                    }
                    windows.Add(hwnd.ToInt64());
                }
                return true;
            }, IntPtr.Zero);
            var key = new StringBuilder();
            foreach (KeyValuePair<long, List<long>> pair in perMonitor)
            {
                pair.Value.Sort();   // EnumWindows는 Z 순서라, 창을 누르기만 해도 순서가 바뀐다. 정렬해 구성만 비교한다
                key.Append(pair.Key).Append(':');
                foreach (long window in pair.Value) key.Append(window).Append(',');
                key.Append(';');
            }
            result.AppWindows = key.ToString();
            return result;
        }

        // 다른 가상 데스크톱에 있거나 셸이 숨겨 둔 창(DWMWA_CLOAKED). 읽지 못하면 가려지지 않은 것으로 본다.
        public static bool IsCloaked(IntPtr hwnd)
        {
            int cloaked;
            return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0;
        }

        // 제목 표시줄이 있는 최대화 창인가(7.1 2: 겹침 방식에서 전체 화면 앱으로 보지 않는다)
        public static bool IsCaptionedMaximized(IntPtr hwnd)
        {
            uint style = unchecked((uint)GetWindowLong(hwnd, GWL_STYLE));
            return IsZoomed(hwnd) && (style & WS_CAPTION) == WS_CAPTION;
        }

        // 작업표시줄 단추가 생길 수 있는 최상위 창인가(7.2.3 이벤트 거르기)
        public static bool IsAppWindow(IntPtr hwnd)
        {
            if (GetAncestor(hwnd, GA_ROOT) != hwnd) return false;
            uint exStyle = unchecked((uint)GetWindowLong(hwnd, GWL_EXSTYLE));
            return WindowRules.IsAppWindow(exStyle, GetWindow(hwnd, GW_OWNER) != IntPtr.Zero);
        }

        // 창이 있는 모니터의 사각형(화면 좌표)
        public static PxRect MonitorRect(IntPtr hwnd)
        {
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return new PxRect();
            return new PxRect(info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom);
        }

        // 7.1 2의 보조 판단. 실패하면 0.
        public static int UserNotificationState()
        {
            int state;
            return SHQueryUserNotificationState(out state) == 0 ? state : 0;
        }
```

- [x] **Step 4: 구현 — `src/TaskbarHost.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UsageBar
{
    // 7.2.3 최상위 창 이벤트 거르기와 7.1 2 겹침 방식 숨김 판단(순수 로직).
    public static class WindowRules
    {
        public const uint AppWindowStyle = 0x00040000;   // WS_EX_APPWINDOW
        public const uint ToolWindowStyle = 0x00000080;  // WS_EX_TOOLWINDOW

        // 작업표시줄 단추가 생길 수 있는 창: WS_EX_APPWINDOW이거나, 주인이 없고 WS_EX_TOOLWINDOW가 아니다.
        public static bool IsAppWindow(uint exStyle, bool hasOwner)
        {
            if ((exStyle & AppWindowStyle) != 0) return true;
            return !hasOwner && (exStyle & ToolWindowStyle) == 0;
        }

        // 그 모니터를 전부 덮는 창(전체 화면 앱)
        public static bool CoversMonitor(PxRect window, PxRect monitor)
        {
            return !monitor.IsEmpty && window.Left <= monitor.Left && window.Top <= monitor.Top && window.Right >= monitor.Right && window.Bottom >= monitor.Bottom;
        }

        // 겹침 방식에서 숨길 전체 화면 창인가(7.1 2). 작업표시줄 자동 숨김이면 작업 영역이 모니터 전체라
        // 최대화한 창도 모니터를 다 덮으므로, 제목 표시줄이 있는 최대화 창은 전체 화면으로 보지 않는다(T5 검토).
        public static bool IsFullScreen(PxRect window, PxRect monitor, bool captionedMaximized)
        {
            return !captionedMaximized && CoversMonitor(window, monitor);
        }

        // 작업표시줄이 모니터 안에 다 보이지 않으면(자동 숨김으로 화면 밖에 있거나 나오는 중) 숨은 것으로 본다.
        public static bool TaskbarOffScreen(PxRect taskbar, PxRect monitor)
        {
            if (taskbar.IsEmpty || monitor.IsEmpty) return false;
            return taskbar.Left < monitor.Left || taskbar.Top < monitor.Top || taskbar.Right > monitor.Right || taskbar.Bottom > monitor.Bottom;
        }

        // 바탕 화면과 작업표시줄은 전체 화면 앱이 아니다.
        public static bool IsShellClass(string className)
        {
            return className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd";
        }
    }

    // 미니 창에 그릴 값. 모든 작업표시줄의 창이 같은 값을 그린다(7.4 2).
    internal sealed class BarState
    {
        public readonly BarModel Model;
        public readonly BarTheme Theme;
        public readonly string Tooltip;
        public readonly int OffsetX;   // config offsetX(9장)

        public BarState(BarModel model, BarTheme theme, string tooltip, int offsetX)
        {
            Model = model;
            Theme = theme;
            Tooltip = tooltip;
            OffsetX = offsetX;
        }
    }

    // 작업표시줄 목록(주 + 보조), 작업표시줄마다 미니 창 하나, 다시 계산하는 시점(7.2.3, 7.3, 7.4)을 맡는다.
    // UI 스레드에서만 쓴다. UIA 읽기는 백그라운드 스레드에서 하고 결과만 여기서 반영한다(7.1 4).
    // await 뒤가 UI 스레드로 돌아와야 하므로 Start 전에 UI 동기화 문맥(WindowsFormsSynchronizationContext)이 있어야 한다.
    internal sealed class TaskbarHost : IDisposable
    {
        public const int ScanTimeoutMs = 1000;    // 7.2.1: 작업표시줄당 1초
        public const int CheckIntervalMs = 2000;  // 7.2.3: 2초 점검
        public const int EventDelayMs = 300;      // 7.2.3: 최상위 창 이벤트를 300ms 모아서 한 번
        public const int RecreateDelayMs = 1000;  // 7.3: TaskbarCreated 1초 뒤

        private sealed class Slot
        {
            public IntPtr Taskbar;
            public bool Primary;
            public BarWindow Window;
            public uint Dpi = 96;
            public PxRect Rect;
            public TaskbarScan Scan;
            public bool Scanning;
            public string ScannedSignature;
            public BarForm? Previous;
        }

        public event Action<BarWindow> RightClick;
        public event Action<string> Traced;   // 확인용 기록(HostCheck). 창 제목·경로는 넣지 않는다

        private readonly OwnerWindow owner;
        private readonly bool forceOverlay;
        private readonly Dictionary<IntPtr, Slot> slots = new Dictionary<IntPtr, Slot>();
        private readonly Timer checkTimer = new Timer();
        private readonly Timer eventTimer = new Timer();
        private readonly Native.WinEventProc winEventProc;   // 대리자를 필드에 둬 GC가 거두지 않게 한다
        private readonly uint taskbarCreated;
        private IntPtr objectHook;
        private IntPtr foregroundHook;
        private BarState state;
        private string appWindows;
        // 7.2.1 기록은 주·보조 작업표시줄별로 한 번(창을 다시 만들어도 다시 쓰지 않게). [0] 주, [1] 보조
        private readonly BaselineSource[] loggedSource = { BaselineSource.SystemTray, BaselineSource.SystemTray };
        private readonly bool[] uiaFailing = new bool[2];
        private readonly bool[] paintFailing = new bool[2];
        // 미니 창을 만들지 못한 작업표시줄. 2초 점검이 목록이 바뀐 것으로 보고 Rebuild를 되풀이하지 않게 기억한다(T5 검토).
        private readonly HashSet<IntPtr> failedTaskbars = new HashSet<IntPtr>();
        private int displayGeneration;
        private bool disposed;

        public TaskbarHost(OwnerWindow owner, bool forceOverlay)
        {
            this.owner = owner;
            this.forceOverlay = forceOverlay;
            taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
            owner.AddHandler(OnOwnerMessage);
            checkTimer.Interval = CheckIntervalMs;
            checkTimer.Tick += delegate { Check(); };
            eventTimer.Interval = EventDelayMs;
            eventTimer.Tick += delegate
            {
                eventTimer.Stop();
                // 모은 이벤트 뒤 모니터별 앱 창 목록이 실제로 바뀌었을 때만 다시 읽는다(7.2.3).
                string apps = Native.ScanTopLevel().AppWindows;
                if (apps == appWindows) return;
                appWindows = apps;
                ScanAll("event");
            };
            winEventProc = OnWinEvent;
        }

        public void Start()
        {
            if (System.Threading.SynchronizationContext.Current == null) throw new InvalidOperationException("TaskbarHost needs a UI synchronization context");
            Rebuild("start");
            // 프로세스 밖 훅(DLL 주입 없음). 우리 프로세스의 창 이벤트는 받지 않는다(7.2.3).
            uint flags = Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS;
            objectHook = Native.SetWinEventHook(Native.EVENT_OBJECT_CREATE, Native.EVENT_OBJECT_HIDE, IntPtr.Zero, winEventProc, 0, 0, flags);
            foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, winEventProc, 0, 0, flags);
            checkTimer.Start();
        }

        // 그릴 값이 바뀌면(데이터·테마·설정·1분 타이머) 모든 작업표시줄에 다시 놓는다. 같은 그림이면 BarWindow가 건너뛴다.
        public void SetState(BarState newState)
        {
            state = newState;
            foreach (Slot slot in slots.Values) Place(slot);
        }

        // 테마가 바뀌면 작업표시줄 모양도 바뀔 수 있어 다시 읽는다(7.2.3).
        public void RescanAll()
        {
            ScanAll("rescan");
        }

        private bool OnOwnerMessage(ref Message m)
        {
            if (unchecked((uint)m.Msg) == taskbarCreated) RecreateLater();
            else if (m.Msg == Native.WM_DISPLAYCHANGE) AfterDisplayChange();
            return false;   // 다른 처리기(GuiApp)도 볼 수 있게 넘긴다
        }

        // 7.3: 탐색기가 다시 시작되면 1초 뒤 다시 붙인다.
        private async void RecreateLater()
        {
            await Task.Delay(RecreateDelayMs);
            if (!disposed) Rebuild("taskbar created");
        }

        // 7.4 4: 모니터 구성이 바뀌면 바로, 그리고 1초·3초 뒤에 한 번씩 더 목록을 만든다(탐색기가 보조 작업표시줄을 늦게 만들 수 있다).
        private async void AfterDisplayChange()
        {
            int generation = ++displayGeneration;
            Rebuild("display change");
            await Task.Delay(1000);
            if (disposed || generation != displayGeneration) return;
            Rebuild("display change +1s");
            await Task.Delay(2000);
            if (disposed || generation != displayGeneration) return;
            Rebuild("display change +3s");
        }

        // 작업표시줄 목록을 다시 만든다. 새 작업표시줄에는 창을 만들고, 사라진 작업표시줄의 창은 없앤 뒤, 모두 다시 읽는다.
        private void Rebuild(string reason)
        {
            if (disposed) return;
            Native.TopLevel top = Native.ScanTopLevel();
            appWindows = top.AppWindows;
            var found = new HashSet<IntPtr>(top.Taskbars);
            failedTaskbars.IntersectWith(found);   // 사라진 작업표시줄은 잊는다
            foreach (IntPtr taskbar in new List<IntPtr>(slots.Keys))
            {
                Slot old = slots[taskbar];
                if (found.Contains(taskbar) && Native.IsWindow(taskbar) && old.Window.Handle != IntPtr.Zero) continue;
                old.Window.Dispose();
                slots.Remove(taskbar);
            }
            foreach (IntPtr taskbar in top.Taskbars)
            {
                if (slots.ContainsKey(taskbar)) continue;
                var slot = new Slot();
                slot.Taskbar = taskbar;
                slot.Primary = Native.ClassName(taskbar) == "Shell_TrayWnd";
                try
                {
                    slot.Window = new BarWindow(taskbar, owner, forceOverlay);
                }
                catch (Exception ex)
                {
                    // 만들지 못한 작업표시줄은 기억해 두고 다음 Rebuild(탐색기 재시작, 모니터 구성 변경, 목록 변경) 때 다시 만든다.
                    // 기록은 작업표시줄마다 한 번만 쓴다(T5 검토).
                    if (failedTaskbars.Add(taskbar)) ErrorLog.Write("Taskbar.Create", ex);
                    continue;
                }
                failedTaskbars.Remove(taskbar);
                slot.Window.RightClick += OnRightClick;
                slots.Add(taskbar, slot);
                RescanNewLater(slot);
            }
            Log("rebuild (" + reason + "): " + slots.Count + " taskbar(s)");
            ScanAll(reason);
        }

        // 새로 만든 작업표시줄(시작, 탐색기 재시작, 늦게 생긴 보조 작업표시줄)은 아직 다 그려지기 전일 수 있다.
        // 덜 채워진 결과로 자리를 잡은 채 남지 않게 1초·3초 뒤에 한 번씩 더 읽는다(7.3, 7.4 4와 같은 값, T3 검토).
        private async void RescanNewLater(Slot slot)
        {
            await Task.Delay(1000);
            if (!IsCurrent(slot)) return;
            Scan(slot, "new +1s");
            await Task.Delay(2000);
            if (!IsCurrent(slot)) return;
            Scan(slot, "new +3s");
        }

        private bool IsCurrent(Slot slot)
        {
            Slot current;
            return !disposed && slots.TryGetValue(slot.Taskbar, out current) && current == slot;
        }

        private void OnRightClick(BarWindow window)
        {
            Action<BarWindow> handler = RightClick;
            if (handler != null) handler(window);
        }

        // 7.2.3 2초 점검: 싼 값만 비교하고 바뀌었을 때만 다시 읽는다. 7.3: 부모가 사라졌으면 다시 붙인다.
        private void Check()
        {
            if (disposed) return;
            Native.TopLevel top = Native.ScanTopLevel();
            if (!SameTaskbars(top.Taskbars))
            {
                Rebuild("taskbar list changed");
                return;
            }
            bool appsChanged = top.AppWindows != appWindows;
            appWindows = top.AppWindows;
            foreach (Slot slot in new List<Slot>(slots.Values))
            {
                if (slot.Window.Handle == IntPtr.Zero)
                {
                    Rebuild("window lost");
                    return;
                }
                if (appsChanged || Signature(slot) != slot.ScannedSignature) Scan(slot, appsChanged ? "app windows" : "signature");   // 화면 밖이면 Scan이 건너뛴다
                else if (!slot.Window.Attached)
                {
                    slot.Window.KeepOnTop();
                    Place(slot);   // 겹침 방식: 전체 화면·자동 숨김 다시 판단(7.1 2)
                }
            }
        }

        // 미니 창을 만들지 못한 작업표시줄(failedTaskbars)도 아는 것으로 본다(Rebuild 되풀이 방지, T5 검토).
        private bool SameTaskbars(List<IntPtr> found)
        {
            if (found.Count != slots.Count + failedTaskbars.Count) return false;
            foreach (IntPtr taskbar in found)
            {
                if (!slots.ContainsKey(taskbar) && !failedTaskbars.Contains(taskbar)) return false;
            }
            return true;
        }

        // 싼 값: 작업표시줄 사각형, DPI(7.4 5), 주 작업표시줄의 TrayNotifyWnd 사각형(트레이 아이콘 개수 변화).
        private static string Signature(Slot slot)
        {
            return Native.WindowRect(slot.Taskbar) + "|" + Native.GetDpiForWindow(slot.Taskbar) + "|"
                + (slot.Primary ? Native.TrayNotifyRect(slot.Taskbar).ToString() : "");
        }

        private void ScanAll(string reason)
        {
            foreach (Slot slot in new List<Slot>(slots.Values)) Scan(slot, reason);
        }

        private async void Scan(Slot slot, string reason)
        {
            if (disposed) return;
            if (slot.Scanning)
            {
                // 7.2.1: 이전 호출이 끝나지 않았으면 새 호출을 만들지 않는다. 진행 중인 읽기는 이 요청의 변화 전 상태를
                // 읽었을 수 있으므로 비교값을 비워, 다음 2초 점검에서 다시 읽게 한다(T5 검토).
                slot.ScannedSignature = null;
                return;
            }
            PxRect startRect = Native.WindowRect(slot.Taskbar);
            if (WindowRules.TaskbarOffScreen(startRect, Native.MonitorRect(slot.Taskbar)))
            {
                // 자동 숨김으로 화면 밖에 있으면 읽지 않고 직전 자리를 유지한다(확인 18). 나타난 뒤 점검에서 다시 읽는다.
                slot.ScannedSignature = null;
                if (!slot.Window.Attached) Place(slot);   // 겹침 창은 숨긴다(7.1 2)
                return;
            }
            slot.Scanning = true;
            slot.ScannedSignature = Signature(slot);
            IntPtr taskbar = slot.Taskbar;
            bool primary = slot.Primary;
            IntPtr self = slot.Window.Handle;
            Task<TaskbarScan> work = Task.Run(() => TaskbarScanner.Scan(taskbar, primary, self));
            try
            {
                if (await Task.WhenAny(work, Task.Delay(ScanTimeoutMs)) != work)
                {
                    // 7.2.1: 1초를 넘기면 직전 결과를 유지한다. 끝날 때까지 기다린 뒤 다음 점검에서 다시 읽게 한다.
                    slot.ScannedSignature = null;
                    Log((primary ? "primary" : "secondary") + " scan timed out (" + reason + ")");
                    try { await work; }
                    catch (Exception) { }
                    return;
                }
                TaskbarScan scan = await work;
                Slot current;
                if (disposed || !slots.TryGetValue(taskbar, out current) || current != slot) return;
                PxRect endRect = Native.WindowRect(taskbar);
                if (!endRect.Equals(startRect) || WindowRules.TaskbarOffScreen(endRect, Native.MonitorRect(taskbar)))
                {
                    // 읽는 동안 작업표시줄이 움직였으면(자동 숨김으로 내려가는 중 등) 요소가 화면 밖으로 읽혔을 수 있다.
                    // 결과를 버리고(기록도 하지 않음) 다음 점검에서 다시 읽는다(확인 18, T5 검토).
                    slot.ScannedSignature = null;
                    if (!slot.Window.Attached) Place(slot);   // 겹침 창은 숨은 작업표시줄을 따라 숨긴다(7.1 2)
                    Log((primary ? "primary" : "secondary") + " taskbar moved while reading, discarded (" + reason + ")");
                    return;
                }
                if (!scan.UiaOk && slot.Scan != null && slot.Scan.UiaOk)
                {
                    // 한 번 성공한 뒤의 UIA 실패는 시간 초과처럼 직전 결과를 유지하고 다음 점검에서 다시 읽는다(확인 9).
                    // Win32 대체 경로(7.2.1 2)는 겹침 판정을 못 하므로 UIA를 한 번도 읽지 못했을 때만 쓴다.
                    RememberUia(primary, scan);
                    slot.ScannedSignature = null;
                    Log((primary ? "primary" : "secondary") + " uia failed, keeping the previous result (" + reason + ")");
                    return;
                }
                RememberUia(primary, scan);
                RememberSource(primary, scan);
                slot.Scan = scan;
                slot.Rect = endRect;
                slot.Dpi = Native.GetDpiForWindow(taskbar);
                if (slot.Dpi == 0) slot.Dpi = 96;
                Place(slot);
                Log((primary ? "primary" : "secondary") + " scan (" + reason + "): " + scan.ElapsedMs + " ms, source " + scan.Source
                    + ", obstacles " + scan.Obstacles.Count + ", form " + (slot.Previous.HasValue ? slot.Previous.Value.ToString() : "-"));
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Taskbar.Scan", ex);
            }
            finally
            {
                slot.Scanning = false;
            }
        }

        // 7.2.1: 대체 경로(SystemTray 외의 기준선, Win32, 숨김)로 바뀔 때와 UIA가 실패하기 시작할 때만 error.log에 한 번 쓴다.
        // 쓴 상태는 주·보조별로 둔다. 버린 결과(직전 결과 유지)의 기준선 출처는 기록하지 않는다.
        private void RememberSource(bool primary, TaskbarScan scan)
        {
            int i = primary ? 0 : 1;
            if (scan.Source == loggedSource[i]) return;
            if (scan.Source != BaselineSource.SystemTray) ErrorLog.Note("Taskbar", (primary ? "primary" : "secondary") + " baseline from " + scan.Source);
            loggedSource[i] = scan.Source;
        }

        private void RememberUia(bool primary, TaskbarScan scan)
        {
            int i = primary ? 0 : 1;
            if (scan.UiaError != null && !uiaFailing[i]) ErrorLog.Write("Taskbar.Uia", scan.UiaError);
            uiaFailing[i] = scan.UiaError != null;
        }

        // 7.2.2 자리 고르기 → 미니 창에 반영. 결과 위치·단계·그림이 같으면 BarWindow가 아무것도 하지 않는다(7.2.3).
        private void Place(Slot slot)
        {
            if (disposed || state == null || slot.Scan == null || slot.Window.Handle == IntPtr.Zero) return;
            double scale = slot.Dpi / 96.0;
            var input = new PlacementInput();
            input.Taskbar = slot.Rect;
            input.Scale = scale;
            input.BaselineX = slot.Scan.BaselineX;
            input.Obstacles = slot.Scan.Obstacles;
            input.Previous = slot.Previous;
            input.OffsetX = state.OffsetX;
            Placement placement = BarPlacement.Compute(input);
            slot.Previous = placement.Form;
            if (placement.Form == BarForm.Hidden || (!slot.Window.Attached && OverlayHidden(slot)))
            {
                slot.Window.Hide();
                return;
            }
            BarForm form = placement.Form;
            PxRect window = placement.Window;
            BarModel model = state.Model;
            BarTheme theme = state.Theme;
            string key = form + "|" + slot.Dpi + "|" + window.Width + "x" + window.Height + "|" + (theme.IsLight ? "light" : "dark") + "|" + model.Key;
            int i = slot.Primary ? 0 : 1;
            try
            {
                slot.Window.Show(window, key, () => BarPainter.Paint(form, model, theme, scale, window.Width, window.Height));
                slot.Window.SetTooltip(state.Tooltip);
                paintFailing[i] = false;
            }
            catch (Exception ex)
            {
                // 그리기(GDI+·GetHbitmap)가 실패하면 예전 크기·자리로 남아 앱 단추와 겹치지 않게 그 창만 숨긴다(7.2).
                // 숨긴 창은 다음 Place에서 다시 그린다. 예외를 밖(훅 콜백·타이머)으로 내보내지 않고, 기록은 실패가 시작될 때 한 번만 쓴다(T5 검토).
                if (!paintFailing[i]) ErrorLog.Write("Taskbar.Paint", ex);
                paintFailing[i] = true;
                slot.Window.Hide();
            }
        }

        // 7.1 2: 겹침 방식은 그 모니터를 전부 덮는 전경 창(제목 표시줄이 있는 최대화 창 제외)이 있거나,
        // 작업표시줄이 자동 숨김으로 화면 밖에 있으면 숨긴다.
        // SHQueryUserNotificationState는 모니터를 구분하지 못하므로 전경 창이 그 모니터에 있을 때만 보조로 쓴다.
        private static bool OverlayHidden(Slot slot)
        {
            PxRect monitor = Native.MonitorRect(slot.Taskbar);
            if (WindowRules.TaskbarOffScreen(Native.WindowRect(slot.Taskbar), monitor)) return true;
            IntPtr foreground = Native.GetForegroundWindow();
            if (foreground == IntPtr.Zero || WindowRules.IsShellClass(Native.ClassName(foreground))) return false;
            if (!Native.MonitorRect(foreground).Equals(monitor)) return false;
            if (WindowRules.IsFullScreen(Native.WindowRect(foreground), monitor, Native.IsCaptionedMaximized(foreground))) return true;
            int quns = Native.UserNotificationState();
            return quns == Native.QUNS_BUSY || quns == Native.QUNS_RUNNING_D3D_FULL_SCREEN || quns == Native.QUNS_PRESENTATION_MODE;
        }

        // 훅 콜백은 훅을 건 스레드(UI 스레드)의 메시지 루프에서 불린다. 네이티브 콜백이라 여기서 나간 예외는
        // Application.ThreadException이 잡지 못하므로 밖으로 내보내지 않는다(T5 검토).
        private void OnWinEvent(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try
            {
                if (disposed || idObject != Native.OBJID_WINDOW || idChild != Native.CHILDID_SELF || hwnd == IntPtr.Zero) return;
                if (eventType == Native.EVENT_SYSTEM_FOREGROUND)
                {
                    foreach (Slot slot in slots.Values)
                    {
                        if (slot.Window.Attached) continue;
                        slot.Window.KeepOnTop();
                        Place(slot);
                    }
                    return;
                }
                // 작업표시줄 단추가 생길 수 있는 최상위 창만. 이미 사라진 창은 확인할 수 없으므로 들이되,
                // 타이머가 끝날 때 모니터별 앱 창 목록이 바뀌었는지 다시 본다(7.2.3).
                if (Native.IsWindow(hwnd) && !Native.IsAppWindow(hwnd)) return;
                if (!eventTimer.Enabled) eventTimer.Start();   // 첫 이벤트부터 300ms 모은다(다시 걸지 않아 밀리지 않는다)
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Taskbar.Event", ex);
            }
        }

        private void Log(string text)
        {
            Action<string> traced = Traced;
            if (traced != null) traced(text);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            checkTimer.Stop();
            eventTimer.Stop();
            checkTimer.Dispose();
            eventTimer.Dispose();
            if (objectHook != IntPtr.Zero) Native.UnhookWinEvent(objectHook);
            if (foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(foregroundHook);
            foreach (Slot slot in slots.Values) slot.Window.Dispose();
            slots.Clear();
        }
    }
}
```

- [x] **Step 5: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `121 run, 0 failed`.

- [x] **Step 6: 확인 도구** — `spikes/build.cmd`의 BarCheck 줄 다음에 아래 줄을 넣고 `spikes/HostCheck.cs`를 만든다. `spikes/bin/HostCheck.exe --seconds 6`으로 먼저 돌려 `spikes/bin/HostCheck.log`에 두 작업표시줄의 `rebuild (start)`와 `scan (start)`가 남는지 본다(T0에서 확인).

```bat
if exist HostCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:winexe /out:bin\HostCheck.exe HostCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
```

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using UsageBar;

namespace UsageBarSpikes
{
    // T5: TaskbarHost로 작업표시줄마다 미니 창을 띄우고(예시 값), 다시 계산한 때와 결과를 bin\HostCheck.log에 남긴다.
    // 앱 열고 닫기, 탐색기 다시 시작, 모니터·배율 바꾸기를 해 보며 미니 창이 따라오는지 본다. 우클릭 → "종료". 30분 뒤 끝남.
    // 인자: --overlay(겹침 방식), --seconds N
    internal static class HostCheck
    {
        private static StreamWriter log;

        [STAThread]
        private static int Main(string[] args)
        {
            bool overlay = Array.IndexOf(args, "--overlay") >= 0;
            int secondsIndex = Array.IndexOf(args, "--seconds");
            int seconds = secondsIndex >= 0 && secondsIndex + 1 < args.Length ? int.Parse(args[secondsIndex + 1], CultureInfo.InvariantCulture) : 1800;
            System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());   // 실제 앱(GuiApp.Run)과 같은 조건
            log = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HostCheck.log"), false, new UTF8Encoding(false));
            log.AutoFlush = true;
            Write("start overlay=" + overlay);

            UsageBar.Native.InitCommonControls();
            var owner = new OwnerWindow();
            var host = new TaskbarHost(owner, overlay);
            host.Traced += Write;
            host.RightClick += delegate
            {
                var items = new List<PopupMenu.Item>();
                items.Add(new PopupMenu.Item(1, "종료", false));
                if (PopupMenu.Show(owner, items) == 1) Application.Exit();
            };
            host.Start();
            host.SetState(Sample());
            var minute = new Timer();
            minute.Interval = 60 * 1000;
            minute.Tick += delegate { host.SetState(Sample()); };
            minute.Start();
            var stop = new Timer();
            stop.Interval = seconds * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            host.Dispose();
            owner.Dispose();
            Write("exit");
            log.Dispose();
            return 0;
        }

        private static BarState Sample()
        {
            long now = UnixTime.Now();
            var snapshot = new UsageSnapshot();
            snapshot.UpdatedAt = now - 180;
            snapshot.Available = true;
            snapshot.FiveHour = new LimitWindow(81.4, now + 4800);
            snapshot.SevenDay = new LimitWindow(59, now + 3 * 86400 + 4 * 3600);
            string tooltip = UsageFormatter.Tooltip(snapshot, ConnectionState.Connected, now,
                Localization.Resolve("auto", CultureInfo.CurrentUICulture), CultureInfo.CurrentCulture, TimeZoneInfo.Local);
            return new BarState(BarModel.From(snapshot, now, 50, 80, 30), BarTheme.For(IsLight()), tooltip, 0);
        }

        private static bool IsLight()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                return value is int && (int)value == 1;
            }
        }

        private static void Write(string text)
        {
            log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + text);
        }
    }
}
```

- [x] **Step 7: Nas와 확인** — `spikes/bin/HostCheck.exe`(30분 뒤 끝남)를 띄우고 확인한다. 기록은 `spikes/bin/HostCheck.log`에 남는다.
  - 앱을 여러 개 열고 닫기: 300ms 안팎으로 다시 놓인다(로그 `scan (event)`). 자리가 줄면 A → B → E → 숨김이 되고, 늘면 12px 여유가 생길 때 돌아온다.
  - 트레이 아이콘 수가 바뀌는 앱 실행·종료: 2초 안에 따라온다.
  - "작업 표시줄 앱 표시 위치"가 "창이 열린 작업표시줄"일 때 창을 다른 모니터로 옮기기: 2초 안에 두 작업표시줄 모두 다시 놓인다(확인 12).
  - 작업표시줄 자동 숨김(자식 창 방식): 숨을 때 미니 창도 함께 숨고, 나타나면 아이콘과 겹치지 않는 자리에 있다(확인 18). error.log에 기준선 기록이 반복되지 않는다.
  - 탐색기 다시 시작(작업 관리자 → Windows 탐색기 → 다시 시작): 1초 뒤 다시 붙는다(로그 `rebuild (taskbar created)`).
  - 디스플레이 설정에서 배율 바꾸기(13장 5에서 넘어온 확인): 크기·위치가 새 배율로 바뀐다.
  - 가능하면: 모니터 분리·연결, "모든 디스플레이에 작업 표시줄 표시" 끄기·켜기.
  - `--overlay`: 작업표시줄을 누른 뒤 다시 위로 오는지, 전체 화면 앱(브라우저 F11)에서 그 모니터만 숨는지, 작업표시줄 자동 숨김에서 숨는지.
  - 결과(2026-12-17): 앱 열고 닫기(`scan (event)`), 자동 숨김, 탐색기 다시 시작(`rebuild (taskbar created)`), `--overlay` 세 가지 모두 정상(Nas 확인, 로그 일치). 앱이 고정돼 있어 A → B → E 전환은 화면으로 못 봤다(T2 테스트로 대신). 트레이 아이콘은 주 작업표시줄이 숨김(빈 자리 55px)이라 눈으로 못 봤고 로그에 주 작업표시줄만 다시 읽은 기록이 있다. 창을 다른 모니터로 옮기기는 이 PC가 기본값(모든 작업표시줄)이라 해당 없음. 배율 바꾸기와 모니터 분리·연결은 Nas 결정으로 미뤄 12.2 수동 테스트로 확인한다. 탐색기를 다시 시작하는 동안 error.log에 4줄(UIA 실패 시작 2, 기준선 None 2)이 바뀔 때 한 번씩 남았다.
- [x] **Step 8: 검토** (공통). 검토 초점: UIA lock을 기다리는 시간도 다른 작업표시줄의 1초 제한에 들어가는 점(T3 검토에서 넘어온 것), 7.2.3 시점(300ms 묶음, 2초 점검의 싼 값, 같은 결과면 다시 그리지 않음), 7.2.1(1초 제한, 겹치지 않는 호출, 대체 경로 기록 1회, 자기 창 제외), UI 스레드를 막지 않는지, BarWindow.Show(그리기·GetHbitmap)의 예외가 Check·OnWinEvent 밖으로 나가지 않는지, 메뉴가 떠 있는 동안 그 창을 Dispose하는 경우(T4 검토에서 넘어온 것), 7.3, 7.4, 7.1 2, 확인 9·12·18.
- [x] **Step 9: 마무리** — 커밋 메시지 예:

```
feat: 작업표시줄 목록과 다시 계산하는 시점 추가(T5)

- TaskbarHost: 작업표시줄마다 미니 창, 최상위 창 이벤트 300ms 묶음, 2초 점검, UIA 1초 제한·겹치지 않는 호출
- 탐색기 다시 시작·모니터 구성 변경(1·3초 뒤 재확인)·DPI 재확인, 겹침 방식 전체 화면·자동 숨김
- WindowRules, 테스트 3개, spikes/HostCheck
```

---

## T6. GUI 진입·감시

**Files:**
- Modify: `src/Native.cs`(클래스 끝에 추가), `src/Program.cs`(전체 교체), `spikes/build.cmd`(한 줄 추가)
- Create: `src/GuiApp.cs`, `tests/GuiAppTests.cs`, `spikes/LoadCheck.cs`, `spikes/no-limits-input.json`

**Interfaces:**
- Consumes: `TaskbarHost`·`BarState`(T5), `OwnerWindow`·`PopupMenu`(T4), `BarModel`·`BarTheme`(T1), 2단계 전체(`UsageStore`, `UsageData`, `AppConfig`, `ClaudeSettings`, `AutoStart`, `UsageFormatter`, `Localization`, `ErrorLog`, `AppPaths`)
- Produces:
  - `enum ReadStatus { Unchanged, Missing, Ok, Corrupt, Failed }`
  - `UsageReader.Read(string path, string lastSignature)` → UsageRead, `UsageReader.FileSignature(FileInfo)`
  - `ConfigReader.Read(string path, string lastSignature)` → ConfigRead(확인 1)
  - `SettingsStateReader.Read(Func<string> settingsPath, string exePath, string lastSignature)` → SettingsRead(확인 2)
  - `GuiTiming.MsToNextMinute(DateTime)`, `ThemeReader.IsLightTaskbar()`
  - `GuiApp.Run(bool forceOverlay)`, `GuiApp.NotifyRunningInstance()`
  - T7이 구현할 partial 메서드: `ShowAppMenu(ref bool shown)`, `OnStarted(bool configCreated)`
  - `Program`: `GuiMain`(인라인 막음), Mutex `Local\UsageBar.SingleInstance.7d0c5e7a`, 인자 `--force-overlay`(확인 7)

**동작:**
- 시작: 작업표시줄에 붙기 전이라 UI 스레드에서 바로 읽는다.
  - 데이터 폴더를 만들고, 남은 `usage.json.*.tmp`를 지운다(4.2).
  - config.json은 없으면 기본값으로 만든다(`AppConfig.LoadOrCreate`).
  - 언어, 테마, usage.json, settings.json 연결 상태, 자동 실행 상태를 읽는다.
  - 작업표시줄 관리를 시작하고, 감시와 타이머를 건다.
- usage.json: 감시 이벤트를 200ms 모아서 읽고, 1분 타이머로도 읽는다(3장). 1분 타이머는 분 경계 직후에 맞춰 남은 시간 표시와 함께 바뀐다. 수정 시각·크기가 같으면 다시 해석하지 않는다.
  - 손상이면 직전 정상 값을 유지하고, 그 파일 내용마다 한 번만 기록한다(8장, C3 검토).
  - 없으면 값 없음으로 그린다(표시 초기화·삭제).
- config.json(9장, 확인 1): 감시 이벤트를 300ms 모아서 읽고, 1분 타이머로도 읽는다(감시가 놓친 변경·잠김 회복). 손상이면 0.5초 뒤 한 번 더 읽는다.
  - 감시가 없거나 꺼졌으면(데이터 폴더 삭제 등) 1분 타이머가 다시 건다. 감시 실패는 한 번만 기록한다.
  - 그래도 손상이거나 읽지 못하면 직전 설정을 유지하고 한 번 기록한다. `.broken` 보관과 새로 만들기는 하지 않는다.
  - 파일이 없어졌으면 기본값을 쓰고, 파일은 만들지 않는다.
  - 바뀐 값은 바로 반영한다: 언어, 기준값, staleMinutes, offsetX.
- 2초 상태 확인(5.3, 6.5): settings.json 연결 상태와 자동 실행 상태를 백그라운드에서 읽는다(7.1 4). settings.json은 바뀌었을 때만 다시 읽는다.
  - 잘못된 `CLAUDE_CONFIG_DIR`이나 UTF-8이 아닌 파일은 미연결로 본다.
  - 잠김·권한으로 읽지 못하면 직전 상태를 유지한다(확인 2).
- 테마(`WM_SETTINGCHANGE` "ImmersiveColorSet")가 바뀌면 다시 그리고 다시 읽는다. 시간대(`WM_TIMECHANGE`)가 바뀌면 툴팁 시각을 다시 만든다(6.4). 지역 설정(시각 형식)을 바꾸면 다시 시작할 때 반영된다(.NET은 이미 있는 스레드의 문화권을 새로 고치지 않는다).
- 두 번째 실행(6.5): 실행 중인 쪽 주인 창을 찾아 `AllowSetForegroundWindow` 뒤 메시지를 보내고 끝난다. 받은 쪽은 마우스 위치에 메뉴를 띄운다.
- 전역 예외 처리(3장): UI 스레드·다른 스레드·Task 예외를 종류와 위치만 기록한다.
- 메뉴는 T7 전까지 "종료"만 있는 임시 메뉴다.

- [x] **Step 1: 테스트 작성 — `tests/GuiAppTests.cs`**

```csharp
using System;
using System.IO;

namespace UsageBar.Tests
{
    public static class GuiAppTests
    {
        private const string ValidUsage = "{\"schema\":1,\"updated_at\":1796955210,\"available\":true,\"five_hour\":{\"used_percentage\":81,\"resets_at\":1796968800},\"seven_day\":null}";

        [Test]
        public static void UsageReaderParsesOnlyChangedFiles()   // 8장, C3 검토
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("usage.json");
                Assert.Equal(ReadStatus.Missing, UsageReader.Read(path, null).Status, "missing");
                File.WriteAllText(path, ValidUsage);
                UsageRead ok = UsageReader.Read(path, null);
                Assert.Equal(ReadStatus.Ok, ok.Status, "ok");
                Assert.Equal(81.0, ok.Snapshot.FiveHour.UsedPercentage, "value");
                Assert.Equal(ReadStatus.Unchanged, UsageReader.Read(path, ok.Signature).Status, "same file is not parsed again");
                File.WriteAllText(path, "{ broken");
                UsageRead corrupt = UsageReader.Read(path, ok.Signature);
                Assert.Equal(ReadStatus.Corrupt, corrupt.Status, "corrupt");
                Assert.Equal(ReadStatus.Unchanged, UsageReader.Read(path, corrupt.Signature).Status, "same broken file is reported once");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, UsageReader.Read(path, null).Status, "locked file");
                }
            }
        }

        [Test]
        public static void ConfigReaderNeverRecreatesTheFile()   // 9장, 확인 1
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("config.json");
                Assert.Equal(ReadStatus.Missing, ConfigReader.Read(path, null).Status, "missing");
                Assert.False(File.Exists(path), "the watcher does not create the file");
                File.WriteAllText(path, "{\"staleMinutes\":10,\"language\":\"fr\"}");
                ConfigRead ok = ConfigReader.Read(path, null);
                Assert.Equal(ReadStatus.Ok, ok.Status, "ok");
                Assert.Equal(10, ok.Config.StaleMinutes, "value");
                Assert.Equal("language", string.Join(",", ok.InvalidKeys), "invalid key reported");
                Assert.Equal(ReadStatus.Unchanged, ConfigReader.Read(path, ok.Signature).Status, "unchanged");
                File.WriteAllText(path, "");
                Assert.Equal(ReadStatus.Corrupt, ConfigReader.Read(path, ok.Signature).Status, "empty file while an editor saves");
                Assert.False(File.Exists(path + ".broken"), "no .broken from the watcher");
                Assert.Equal("", File.ReadAllText(path), "file left as is");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, ConfigReader.Read(path, null).Status, "locked file keeps the previous config");
                }
            }
        }

        [Test]
        public static void SettingsStateFollowsTheStatusLine()   // 5.3, 6.5, 확인 2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                const string exe = @"C:\Tools\UsageBar\UsageBar.exe";
                Func<string> at = () => path;
                SettingsRead missing = SettingsStateReader.Read(at, exe, null);
                Assert.Equal(ReadStatus.Missing, missing.Status, "missing file");
                Assert.Equal(ConnectionState.NotConnected, missing.Connection, "not connected");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, exe).NewText);
                SettingsRead connected = SettingsStateReader.Read(at, exe, missing.Signature);
                Assert.Equal(ConnectionState.Connected, connected.Connection, "connected");
                Assert.Equal(ReadStatus.Unchanged, SettingsStateReader.Read(at, exe, connected.Signature).Status, "unchanged");
                Assert.Equal(ConnectionState.PathMismatch, SettingsStateReader.Read(at, @"D:\Moved\UsageBar.exe", null).Connection, "exe moved and the old one is gone");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(ReadStatus.Failed, SettingsStateReader.Read(at, exe, null).Status, "locked: keep the previous state");
                }
                File.WriteAllBytes(path, new byte[] { 0xFF, 0xFE, (byte)'{', 0, (byte)'}', 0 });
                Assert.Equal(ConnectionState.NotConnected, SettingsStateReader.Read(at, exe, null).Connection, "UTF-16 file reads as not connected");
                SettingsRead badPath = SettingsStateReader.Read(() => { throw new ArgumentException("bad CLAUDE_CONFIG_DIR"); }, exe, null);
                Assert.Equal(ConnectionState.NotConnected, badPath.Connection, "bad path reads as not connected");
                Assert.NotNull(badPath.Error, "error kept for the log");
                Assert.Equal(ReadStatus.Unchanged, SettingsStateReader.Read(() => { throw new ArgumentException("bad"); }, exe, badPath.Signature).Status, "logged once");
            }
        }

        [Test]
        public static void MinuteTimerFiresJustAfterTheMinute()
        {
            Assert.Equal(60250, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 0, 0)), "on the minute");
            Assert.Equal(30250, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 30, 0)), "half way");
            Assert.Equal(350, GuiTiming.MsToNextMinute(new DateTime(2026, 12, 16, 3, 0, 59, 900)), "just before the minute");
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `ReadStatus`, `UsageReader` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/Native.cs` 끝에 추가** (T4와 같은 자리)

```csharp

        // ── T6: GUI 진입(두 번째 실행 알림, 방송 메시지) ──

        public const int WM_SETTINGCHANGE = 0x001A;
        public const int WM_TIMECHANGE = 0x001E;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")]
        public static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AllowSetForegroundWindow(uint processId);
```

- [x] **Step 4: 구현 — `src/GuiApp.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UsageBar
{
    // 다시 읽은 결과. Unchanged: 수정 시각·크기가 그대로라 해석하지 않았다(같은 손상 파일을 매번 기록하지 않게, C3 검토).
    public enum ReadStatus { Unchanged, Missing, Ok, Corrupt, Failed }

    public sealed class UsageRead
    {
        public ReadStatus Status;
        public UsageSnapshot Snapshot;
        public string Signature;
        public Exception Error;
    }

    // usage.json 읽기(8장). 손상이면 Corrupt(부르는 쪽이 직전 정상 값을 유지), 잠김·권한은 Failed(C3 검토: 부르는 쪽이 받는다).
    public static class UsageReader
    {
        public static UsageRead Read(string path, string lastSignature)
        {
            var result = new UsageRead();
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    result.Status = ReadStatus.Missing;
                    return result;
                }
                result.Signature = FileSignature(info);
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text = SharedFile.ReadAllText(path);
                try
                {
                    result.Snapshot = UsageData.ParseUsageFile(text);
                    result.Status = ReadStatus.Ok;
                }
                catch (Exception ex)
                {
                    result.Status = ReadStatus.Corrupt;
                    result.Error = ex;
                }
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }

        public static string FileSignature(FileInfo info)
        {
            return info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + ":" + info.Length.ToString(CultureInfo.InvariantCulture);
        }
    }

    public sealed class ConfigRead
    {
        public ReadStatus Status;
        public AppConfig Config;
        public List<string> InvalidKeys = new List<string>();
        public string Signature;
        public Exception Error;
    }

    // 9장 변경 감시로 config.json을 다시 읽는다(확인 1, C6 검토). 시작할 때(AppConfig.LoadOrCreate)와 달리
    // .broken 보관·새로 만들기를 하지 않는다: 없으면 Missing(기본값), 손상이면 Corrupt, 읽기 실패면 Failed(둘 다 직전 설정 유지).
    public static class ConfigReader
    {
        public static ConfigRead Read(string path, string lastSignature)
        {
            var result = new ConfigRead();
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    result.Status = ReadStatus.Missing;
                    return result;
                }
                result.Signature = UsageReader.FileSignature(info);
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text = SharedFile.ReadAllText(path);
                try
                {
                    result.Config = AppConfig.Parse(text, result.InvalidKeys);
                    result.Status = ReadStatus.Ok;
                }
                catch (Exception ex)
                {
                    result.Status = ReadStatus.Corrupt;
                    result.Error = ex;
                }
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }
    }

    public sealed class SettingsRead
    {
        public ReadStatus Status;
        public ConnectionState Connection;
        public string Signature;
        public Exception Error;
    }

    // 5.3·6.5: settings.json의 연결 상태. 바뀌었을 때만 다시 읽는다. 경로가 잘못됐거나(C2 검토) UTF-8이 아니면(C7 검토) 미연결로 본다.
    // 잠김·권한으로 읽지 못하면 Failed: 부르는 쪽이 직전 상태를 유지한다(확인 2).
    public static class SettingsStateReader
    {
        public static SettingsRead Read(Func<string> settingsPath, string exePath, string lastSignature)
        {
            var result = new SettingsRead();
            string path;
            try
            {
                path = settingsPath();
            }
            catch (Exception ex)
            {
                result.Status = lastSignature == "path-error" ? ReadStatus.Unchanged : ReadStatus.Ok;
                result.Connection = ConnectionState.NotConnected;
                result.Signature = "path-error";
                result.Error = ex;
                return result;
            }
            try
            {
                var info = new FileInfo(path);
                result.Signature = path + "|" + (info.Exists ? UsageReader.FileSignature(info) : "missing");
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text;
                try
                {
                    text = ClaudeSettings.ReadOrNull(path);
                }
                catch (InvalidDataException)
                {
                    result.Status = ReadStatus.Ok;
                    result.Connection = ConnectionState.NotConnected;
                    return result;
                }
                result.Status = text == null ? ReadStatus.Missing : ReadStatus.Ok;
                result.Connection = ClaudeSettings.GetState(text, exePath, File.Exists);
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }
    }

    public static class GuiTiming
    {
        public const int MinuteSlackMs = 250;

        // 다음 분 경계 직후까지 남은 ms. 6.2 남은 시간은 분 단위로 내림하고 resets_at은 분 단위로 딱 떨어져(13장 7)
        // 표시는 분 경계에서 바뀐다. 타이머가 조금 일찍 불려도 경계를 넘기도록 250ms를 더한다.
        public static int MsToNextMinute(DateTime now)
        {
            return 60000 - (now.Second * 1000 + now.Millisecond) + MinuteSlackMs;
        }
    }

    public static class ThemeReader
    {
        // 6.1: 작업표시줄 테마(SystemUsesLightTheme). 값이 없거나 읽지 못하면 다크로 본다(값이 없던 Windows 10 작업표시줄은 다크).
        public static bool IsLightTaskbar()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                    return value is int && (int)value == 1;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // GUI 전체 흐름(T6): 시작, usage.json·config.json 감시와 1분 타이머(3장), 2초 상태 확인(settings.json 연결 상태 5.3·자동 실행 6.5),
    // 테마·시간대 변경(6.1·6.4), 두 번째 실행 메뉴(6.5). 지역 설정(시각 형식)을 바꾸면 다시 시작할 때 반영된다. 파일·레지스트리 작업은 백그라운드에서 하고 결과만 UI 스레드에서 반영한다(7.1 4).
    // 메뉴·대화상자는 T7(AppMenu.cs)이 아래 partial 메서드를 구현해 붙인다.
    internal sealed partial class GuiApp : IDisposable
    {
        public const int UsageDelayMs = 200;     // usage.json 이벤트를 모아서 한 번 읽는다
        public const int ConfigDelayMs = 300;    // config.json 이벤트를 모아서 한 번 읽는다
        public const int ConfigRetryMs = 500;    // 손상으로 읽히면 편집기가 저장하는 중일 수 있어 한 번 더 기다린다(C6 검토)
        public const int StateIntervalMs = 2000; // settings.json·자동 실행 상태 확인(2초 점검과 같은 주기)

        private sealed class StateRead
        {
            public SettingsRead Settings;
            public bool AutoStart;
            public Exception AutoStartError;
        }

        private readonly SynchronizationContext ui;
        private readonly OwnerWindow owner;
        private readonly TaskbarHost host;
        private readonly string exePath;
        private readonly System.Windows.Forms.Timer minuteTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer stateTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer usageDelay = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer configDelay = new System.Windows.Forms.Timer();
        private FileSystemWatcher usageWatcher;
        private FileSystemWatcher configWatcher;

        private AppConfig config = new AppConfig();
        private Lang lang;
        private bool light;
        private UsageSnapshot snapshot;
        private ConnectionState connection = ConnectionState.NotConnected;
        private bool autoStart;
        private string usageSignature;
        private string configSignature;
        private string settingsSignature;
        private bool usageFailing;
        private bool configFailing;
        private bool settingsFailing;
        private bool autoStartFailing;
        private bool watchFailing;
        private bool refreshing;
        private bool disposed;

        // 6.5 두 번째 실행 알림. 고정 WM_APP 번호는 다른 프로그램의 방송과 겹칠 수 있어 이름으로 등록한다(실패하면 0).
        private static readonly uint ShowMenuMessage = Native.RegisterWindowMessage("UsageBar.ShowMenu.7d0c5e7a");

        partial void ShowAppMenu(ref bool shown);       // T7: 6.5 메뉴
        partial void OnStarted(bool configCreated);      // T7: 6.6 첫 실행 안내(config.json을 새로 만들었는지)

        public static int Run(bool forceOverlay)
        {
            // await 뒤 이어지는 코드가 UI 스레드로 돌아오게 한다(Control을 만들지 않으므로 직접 설치).
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            using (var app = new GuiApp(forceOverlay))
            {
                app.Start();
                Application.Run();
            }
            return 0;
        }

        // 6.5: 두 번째 실행. 실행 중인 쪽의 주인 창에 메뉴를 열라고 알리고, 메뉴가 앞에 뜨도록 그 프로세스에 전경 권한을 넘긴다.
        public static void NotifyRunningInstance()
        {
            IntPtr hwnd = Native.FindWindow(null, OwnerWindow.Caption);
            if (hwnd == IntPtr.Zero) return;
            uint processId;
            Native.GetWindowThreadProcessId(hwnd, out processId);
            Native.AllowSetForegroundWindow(processId);
            if (ShowMenuMessage != 0) Native.PostMessage(hwnd, ShowMenuMessage, IntPtr.Zero, IntPtr.Zero);
        }

        private GuiApp(bool forceOverlay)
        {
            ui = SynchronizationContext.Current;
            exePath = AppPaths.ExePath;
            owner = new OwnerWindow();
            owner.AddHandler(OnOwnerMessage);
            host = new TaskbarHost(owner, forceOverlay);
            host.RightClick += delegate { ShowMenu(); };
            minuteTimer.Tick += delegate { OnMinute(); };
            stateTimer.Interval = StateIntervalMs;
            stateTimer.Tick += async delegate { await RefreshStateAsync(false); };
            usageDelay.Interval = UsageDelayMs;
            usageDelay.Tick += delegate
            {
                usageDelay.Stop();
                ReloadUsage();
            };
            configDelay.Interval = ConfigDelayMs;
            configDelay.Tick += delegate
            {
                configDelay.Stop();
                ReloadConfig();
            };
        }

        // 작업표시줄에 붙기 전이라 여기서는 UI 스레드에서 바로 읽는다(탐색기와 입력 처리가 묶이기 전).
        private void Start()
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Gui.DataDir", ex);
            }
            UsageStore.CleanupTempFiles(AppPaths.DataDir);   // 4.2: 남은 usage.json.*.tmp
            ConfigLoad load = AppConfig.LoadOrCreate(AppPaths.ConfigPath);
            config = load.Config;
            configSignature = Signature(AppPaths.ConfigPath);
            lang = Localization.Resolve(config.Language, CultureInfo.CurrentUICulture);
            light = ThemeReader.IsLightTaskbar();
            ApplyUsage(UsageReader.Read(AppPaths.UsagePath, null));
            StateRead state = ReadState(null, exePath);
            ApplySettings(state.Settings);
            ApplyAutoStart(state);
            Native.InitCommonControls();
            host.Start();
            Render();
            EnsureWatchers();
            ScheduleMinute();
            stateTimer.Start();
            OnStarted(load.Created);
        }

        private static string Signature(string path)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? UsageReader.FileSignature(info) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // 데이터 폴더의 파일 하나를 감시한다(3장). 이벤트는 다른 스레드에서 오므로 UI 스레드로 넘겨 지연 타이머를 다시 건다.
        private FileSystemWatcher Watch(string fileName, System.Windows.Forms.Timer delay)
        {
            try
            {
                var watcher = new FileSystemWatcher(AppPaths.DataDir, fileName);
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime;
                FileSystemEventHandler changed = delegate { Post(delegate { Restart(delay); }); };
                watcher.Changed += changed;
                watcher.Created += changed;
                watcher.Deleted += changed;
                watcher.Renamed += delegate { Post(delegate { Restart(delay); }); };
                watcher.Error += delegate { Post(delegate { Restart(delay); }); };
                watcher.EnableRaisingEvents = true;
                return watcher;
            }
            catch (Exception ex)
            {
                if (!watchFailing) ErrorLog.Write("Gui.Watch", ex);   // 실패가 시작될 때 한 번만 기록한다
                watchFailing = true;
                return null;
            }
        }

        // 감시가 없거나 Win32 오류로 꺼졌으면(데이터 폴더 삭제 등, .NET이 EnableRaisingEvents를 끈다) 다시 건다.
        // 그동안 놓친 변경은 1분 타이머가 usage.json·config.json을 다시 읽어 메운다.
        private void EnsureWatchers()
        {
            usageWatcher = Rewatch(usageWatcher, "usage.json", usageDelay);
            configWatcher = Rewatch(configWatcher, "config.json", configDelay);
            if (usageWatcher != null && configWatcher != null) watchFailing = false;
        }

        private FileSystemWatcher Rewatch(FileSystemWatcher current, string fileName, System.Windows.Forms.Timer delay)
        {
            if (current != null && current.EnableRaisingEvents) return current;
            if (current != null) current.Dispose();
            return Watch(fileName, delay);
        }

        private void Post(Action action)
        {
            ui.Post(delegate
            {
                if (!disposed) action();
            }, null);
        }

        private static void Restart(System.Windows.Forms.Timer timer)
        {
            timer.Stop();
            timer.Start();
        }

        private async void ReloadUsage()
        {
            string last = usageSignature;
            UsageRead read = await Task.Run(() => UsageReader.Read(AppPaths.UsagePath, last));
            if (disposed) return;
            if (ApplyUsage(read)) Render();
        }

        // 8장: 손상이면 직전 정상 값을 유지하고 같은 파일 내용에는 한 번만 기록한다. 없으면(표시 초기화·삭제) 값 없음.
        private bool ApplyUsage(UsageRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Missing:
                    usageSignature = null;
                    usageFailing = false;
                    if (snapshot == null) return false;
                    snapshot = null;
                    return true;
                case ReadStatus.Ok:
                    usageSignature = read.Signature;
                    usageFailing = false;
                    snapshot = read.Snapshot;
                    return true;
                case ReadStatus.Corrupt:
                    usageSignature = read.Signature;
                    ErrorLog.Write("Gui.UsageParse", read.Error);
                    return false;
                case ReadStatus.Failed:
                    if (!usageFailing) ErrorLog.Write("Gui.UsageRead", read.Error);
                    usageFailing = true;
                    return false;
                default:
                    return false;
            }
        }

        private async void ReloadConfig()
        {
            string last = configSignature;
            ConfigRead read = await Task.Run(() => ConfigReader.Read(AppPaths.ConfigPath, last));
            if (disposed) return;
            if (read.Status == ReadStatus.Corrupt)
            {
                await Task.Delay(ConfigRetryMs);   // 편집기가 저장하는 중이면 잠깐 뒤 다시 읽는다(C6 검토)
                if (disposed) return;
                read = await Task.Run(() => ConfigReader.Read(AppPaths.ConfigPath, last));
                if (disposed) return;
            }
            if (ApplyConfig(read)) Render();
        }

        // 9장 감시 반영(확인 1): 없으면 기본값, 손상·읽기 실패면 직전 설정을 유지한다(.broken 보관·새로 만들기 없음).
        private bool ApplyConfig(ConfigRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Missing:
                    configSignature = null;
                    configFailing = false;
                    SetConfig(new AppConfig());
                    return true;
                case ReadStatus.Ok:
                    configSignature = read.Signature;
                    configFailing = false;
                    foreach (string key in read.InvalidKeys) ErrorLog.Note("Config", "invalid value, using default: " + key);
                    SetConfig(read.Config);
                    return true;
                case ReadStatus.Corrupt:
                    configSignature = read.Signature;
                    ErrorLog.Write("Gui.ConfigParse", read.Error);
                    return false;
                case ReadStatus.Failed:
                    if (!configFailing) ErrorLog.Write("Gui.ConfigRead", read.Error);
                    configFailing = true;
                    return false;
                default:
                    return false;
            }
        }

        private void SetConfig(AppConfig next)
        {
            config = next;
            lang = Localization.Resolve(config.Language, CultureInfo.CurrentUICulture);
        }

        // 그릴 값과 툴팁을 만들어 모든 작업표시줄에 넘긴다(7.4 2). 툴팁 시각은 OS 지역 설정·로컬 시간대(6.4).
        private void Render()
        {
            if (disposed) return;
            long now = UnixTime.Now();
            BarModel model = BarModel.From(snapshot, now, config.Warn, config.Danger, config.StaleMinutes);
            string tooltip = UsageFormatter.Tooltip(snapshot, connection, now, lang, CultureInfo.CurrentCulture, TimeZoneInfo.Local);
            host.SetState(new BarState(model, BarTheme.For(light), tooltip, config.OffsetX));
        }

        private void ScheduleMinute()
        {
            minuteTimer.Stop();
            minuteTimer.Interval = GuiTiming.MsToNextMinute(DateTime.UtcNow);
            minuteTimer.Start();
        }

        // 1분 타이머(3장): 남은 시간·초기화 경과·오래됨·"N분 전"을 다시 그리고, 감시가 놓친 변경이 있으면 읽는다.
        private void OnMinute()
        {
            ScheduleMinute();
            Render();
            EnsureWatchers();
            ReloadUsage();
            ReloadConfig();   // 서명이 같으면 해석하지 않는다. 손상·잠김 기록은 서명·configFailing으로 한 번만
        }

        // settings.json 연결 상태(5.3)와 자동 실행 상태(6.5)를 백그라운드에서 읽는다. force면 바뀌지 않았어도 다시 읽는다.
        private async Task RefreshStateAsync(bool force)
        {
            if (refreshing || disposed) return;
            refreshing = true;
            try
            {
                string last = force ? null : settingsSignature;
                string exe = exePath;
                StateRead read = await Task.Run(() => ReadState(last, exe));
                if (disposed) return;
                bool changed = ApplySettings(read.Settings);
                changed |= ApplyAutoStart(read);
                if (changed) Render();
            }
            finally
            {
                refreshing = false;
            }
        }

        private static StateRead ReadState(string lastSignature, string exe)
        {
            var read = new StateRead();
            read.Settings = SettingsStateReader.Read(AppPaths.ClaudeSettingsPath, exe, lastSignature);
            try
            {
                read.AutoStart = AutoStart.IsEnabled(Registry.CurrentUser, exe);
            }
            catch (Exception ex)
            {
                read.AutoStartError = ex;
            }
            return read;
        }

        private bool ApplySettings(SettingsRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Unchanged:
                    return false;
                case ReadStatus.Failed:
                    if (!settingsFailing) ErrorLog.Write("Gui.SettingsRead", read.Error);
                    settingsFailing = true;
                    return false;   // 확인 2: 직전 상태 유지
                default:
                    settingsSignature = read.Signature;
                    settingsFailing = false;
                    if (read.Error != null) ErrorLog.Write("Gui.SettingsPath", read.Error);   // 잘못된 CLAUDE_CONFIG_DIR(C2 검토)
                    if (read.Connection == connection) return false;
                    connection = read.Connection;
                    return true;
            }
        }

        private bool ApplyAutoStart(StateRead read)
        {
            if (read.AutoStartError != null)
            {
                if (!autoStartFailing) ErrorLog.Write("Gui.AutoStart", read.AutoStartError);
                autoStartFailing = true;
                return false;
            }
            autoStartFailing = false;
            if (read.AutoStart == autoStart) return false;
            autoStart = read.AutoStart;
            return true;
        }

        private bool OnOwnerMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_SETTINGCHANGE:
                {
                    string area = m.LParam == IntPtr.Zero ? null : Marshal.PtrToStringUni(m.LParam);
                    if (area == "ImmersiveColorSet") RefreshTheme();   // 6.1 테마 변경
                    return false;
                }
                case Native.WM_TIMECHANGE:
                    OnTimeChange();
                    return false;
            }
            if (ShowMenuMessage != 0 && unchecked((uint)m.Msg) == ShowMenuMessage)
            {
                ShowMenu();
                return true;
            }
            return false;
        }

        // 6.4 로컬 시간대 변경. 시간대 레지스트리는 백그라운드에서 다시 읽고(7.1 4), 시계가 바뀌었을 수 있으니 1분 타이머도 다시 맞춘다.
        private async void OnTimeChange()
        {
            ScheduleMinute();
            await Task.Run(() =>
            {
                TimeZoneInfo.ClearCachedData();
                GC.KeepAlive(TimeZoneInfo.Local);
            });
            if (disposed) return;
            Render();
        }

        private async void RefreshTheme()
        {
            bool next = await Task.Run(() => ThemeReader.IsLightTaskbar());
            if (disposed) return;
            if (next != light)
            {
                light = next;
                Render();
            }
            host.RescanAll();   // 7.2.3: 테마 변경 때 다시 계산
        }

        private void ShowMenu()
        {
            bool shown = false;
            ShowAppMenu(ref shown);
            if (!shown) ShowExitOnlyMenu();
        }

        // T7 전까지 쓰는 임시 메뉴(종료만). T7에서 6.5 전체 메뉴(AppMenu)가 대신한다.
        private void ShowExitOnlyMenu()
        {
            var items = new List<PopupMenu.Item>();
            items.Add(new PopupMenu.Item(1, lang == Lang.Ko ? "종료" : "Exit", false));
            if (PopupMenu.Show(owner, items) == 1) Exit();
        }

        public void Exit()
        {
            Application.ExitThread();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            minuteTimer.Dispose();
            stateTimer.Dispose();
            usageDelay.Dispose();
            configDelay.Dispose();
            if (usageWatcher != null) usageWatcher.Dispose();
            if (configWatcher != null) configWatcher.Dispose();
            host.Dispose();
            owner.Dispose();
        }
    }
}
```

- [x] **Step 5: 구현 — `src/Program.cs` 전체 교체** — 브리지 부분(`BridgeMain`)은 그대로다.

```csharp
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace UsageBar
{
    internal static class Program
    {
        // 6.5: 프로세스는 하나(세션마다). 두 번째 실행은 실행 중인 쪽에 메뉴를 열게 하고 끝난다.
        private const string MutexName = @"Local\UsageBar.SingleInstance.7d0c5e7a";

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : null;
            if (mode == "--tee" || mode == "--statusline") return BridgeMain(mode);
            return GuiMain(args);
        }

        // 작업표시줄 표시(인자 없음). WinForms·Drawing·UIA는 이 메서드부터 불러온다.
        // Main에 인라인되면 Main을 JIT할 때 그 어셈블리를 불러와 브리지도 느려지므로 막는다(4.3, C5 검토).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int GuiMain(string[] args)
        {
            bool forceOverlay = Array.IndexOf(args, "--force-overlay") >= 0;   // 겹침 방식 수동 확인용(확인 7, T8)
            bool created;
            using (var mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    GuiApp.NotifyRunningInstance();
                    return 0;
                }
                InstallErrorHandlers();
                try
                {
                    return GuiApp.Run(forceOverlay);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }

        // 3장 전역 예외 처리. 예외 종류와 위치만 기록한다(2장 3).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InstallErrorHandlers()
        {
            System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);
            System.Windows.Forms.Application.ThreadException += (sender, e) => ErrorLog.Write("Gui.Thread", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (sender, e) => ErrorLog.Write("Gui.Unhandled", e.ExceptionObject as Exception);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                ErrorLog.Write("Gui.Task", e.Exception);
                e.SetObserved();
            };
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

- [x] **Step 6: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `125 run, 0 failed`.

- [x] **Step 7: 브리지가 불러오는 어셈블리 확인(C5 검토에서 넘어온 것)** — `spikes/build.cmd`의 HostCheck 줄 다음에 아래 줄을 넣고 `spikes/LoadCheck.cs`와 `spikes/no-limits-input.json`을 만든다.

```bat
if exist LoadCheck.cs ( "%CSC%" %COMMON% /target:exe /out:bin\LoadCheck.exe LoadCheck.cs || exit /b 1 )
```

```csharp
using System;
using System.IO;
using System.Reflection;

namespace UsageBarSpikes
{
    // T6(C5 검토): 브리지 실행(Main → --statusline)이 WinForms·Drawing·UIA 어셈블리를 불러오지 않는지 본다.
    // dist\UsageBar.exe를 불러와 Program.Main을 부르고, 어셈블리를 불러올 때마다 이름을 표준 오류로 쓴다
    // (브리지는 끝에 스스로 종료하므로 그 전까지의 목록이 남는다). 입력은 rate_limits가 없는 JSON을 준다:
    // usage.json이 이미 있으면 건드리지 않는다(4.2). 실행: bin\LoadCheck.exe ..\dist\UsageBar.exe < no-limits-input.json
    internal static class LoadCheck
    {
        private static int Main(string[] args)
        {
            string exe = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("..", "dist", "UsageBar.exe"));
            AppDomain.CurrentDomain.AssemblyLoad += delegate(object sender, AssemblyLoadEventArgs e)
            {
                Console.Error.WriteLine("load " + e.LoadedAssembly.GetName().Name);
            };
            Assembly assembly = Assembly.LoadFrom(exe);
            MethodInfo main = assembly.GetType("UsageBar.Program").GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static);
            Console.Error.WriteLine("begin");
            main.Invoke(null, new object[] { new[] { "--statusline" } });
            Console.Error.WriteLine("end (TerminateProcess was not reached)");
            return 0;
        }
    }
}
```

`spikes/no-limits-input.json`(rate_limits 없는 입력, 끝에 줄바꿈 하나):

```json
{"cwd":"x","model":{"id":"m"}}
```

실행:

```bash
stat -c '%y %s' "$(cygpath -u "$LOCALAPPDATA")/UsageBar/usage.json"
(cd spikes && cmd //c .\\build.cmd) && (cd spikes && bin/LoadCheck.exe "$(cygpath -w ../dist/UsageBar.exe)" < no-limits-input.json; echo "exit=$?")
stat -c '%y %s' "$(cygpath -u "$LOCALAPPDATA")/UsageBar/usage.json"
```

기대:
- `load` 목록에 System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes, WindowsBase가 없다(T0: UsageBar, System.Web.Extensions, System.Web, System, System.Core, System.Configuration, System.Xml).
- `begin` 뒤 `5h … · 7d …` 한 줄이 나오고 `exit=0`이며, `end (…)`는 나오지 않는다(스스로 종료).
- usage.json의 수정 시각·크기가 그대로다. usage.json이 없던 PC라면 `available: false` 파일이 생긴다(4.2).
- [x] **Step 8: 실제 앱 확인 (Nas와)** — `dist/UsageBar.exe`를 실행한다. 처음 실행이면 `%LOCALAPPDATA%\UsageBar\config.json`이 기본값으로 생기므로 Nas에게 먼저 알린다. 확인:
  - 지금 usage.json의 값이 보인다. 툴팁 3줄(6.4)이 뜨고, 1분마다 남은 시간과 "N분 전"이 바뀐다.
  - config.json에서 `offsetX`를 30으로 저장하면 미니 창이 왼쪽으로 옮겨진다. `staleMinutes`를 1로 저장하면 1분 뒤 50% 불투명이 된다. 확인 뒤 원래대로 되돌린다.
  - config.json을 일부러 잘못된 JSON으로 저장하면 직전 설정이 유지되고 `config.json.broken`이 생기지 않는다(확인 1).
  - Windows 모드(다크·라이트)를 바꾸면 글자·막대 색이 바뀐다.
  - 실행 중에 `dist/UsageBar.exe`를 한 번 더 실행하면 마우스 위치에 메뉴(지금은 종료만)가 뜨고, 두 번째 프로세스는 바로 끝난다.
  - 우클릭 → 종료로 끝난다. error.log에 새 줄이 없는지 본다(있으면 내용을 보고한다).
  - 결과(2026-12-17): 값·툴팁 3줄, `offsetX` 30, 두 번째 실행 메뉴(두 번째 프로세스 종료 코드 0), 우클릭 → 종료 모두 정상(Nas 확인). 데이터가 약 27시간 전 것이라 `staleMinutes`는 1 대신 30 ↔ 3000을 번갈아 저장해 50% 불투명 전환을 봤다. 잘못된 JSON은 직전 설정 유지, `.broken` 없음, 저장할 때마다 `[Gui.ConfigParse]` 한 줄(9장 "한 번 기록"과 맞음, 검토 동의). config.json은 기본값으로 되돌렸다. 다크·라이트 전환은 Nas 결정으로 T8로 넘겼다.
- [x] **Step 9: 검토** (공통). 검토 초점: 4.3과 C5 검토(LoadCheck 결과, GuiMain 인라인 막음), 7.1 4(파일·레지스트리 백그라운드), 8장(손상 시 직전 값, 기록 1회), 9장 감시(확인 1), 5.3과 확인 2, 6.5 두 번째 실행, 전역 예외 처리, 종료 때 창·훅 정리.
  - 반영(Nas 결정 2026-12-17): 1분 타이머가 config.json도 다시 읽고, 꺼진 감시(데이터 폴더 삭제 등 Win32 오류 뒤 `EnableRaisingEvents` false)를 다시 건다. 감시 실패 기록은 한 번. 두 번째 실행 알림은 고정 `WM_APP+1` 대신 등록 메시지. `WM_TIMECHANGE`에서 시간대를 백그라운드로 다시 읽고 1분 타이머를 다시 맞춘다. ConfigReader 잠김 테스트 추가. 그대로 둔 것: 다시 읽기 겹침(기록 중복 정도, 스스로 회복), `File.Replace` 도중 읽기(매우 드묾, 200ms 뒤 회복), UI 스레드의 ErrorLog 쓰기(T5와 같은 방식), 메시지 루프 밖 예외의 WER 창(기록은 남음).
- [x] **Step 10: 마무리** — 커밋 메시지 예:

```
feat: GUI 진입과 감시 추가(T6)

- Program: GUI 분기(인라인 막음), 단일 실행, 두 번째 실행 → 실행 중인 쪽 메뉴, 전역 예외 처리
- GuiApp: usage.json·config.json 감시와 1분 타이머, 2초 연결·자동 실행 상태 확인, 테마·시간대 변경
- UsageReader·ConfigReader·SettingsStateReader(바뀌었을 때만 읽기, 손상·잠김 처리), 테스트 4개
- spikes/LoadCheck: 브리지가 WinForms·Drawing·UIA를 불러오지 않음 확인
```

---

## T7. 메뉴·대화상자

**Files:**
- Modify: `src/Native.cs`(클래스 끝에 추가), `src/Localization.cs`(전체 교체), `spikes/build.cmd`(한 줄 추가)
- Create: `src/AppMenu.cs`, `tests/AppMenuTests.cs`, `spikes/DialogCheck.cs`

**Interfaces:**
- Consumes: `GuiApp`의 partial 메서드·상태(T6), `PopupMenu`·`OwnerWindow`(T4), `ClaudeSettings`·`GitBash`·`AutoStart`·`AppConfig`(2단계)
- Produces:
  - `enum MenuCommand`, `MenuEntry`, `MenuModel.Build(ConnectionState, bool autoStart, Strings)` → `List<MenuEntry>`
  - `FirstRun.ShouldAsk(bool configCreated, ConnectionState)`
  - `enum FlowProblem`
  - `SettingsFlow.PrepareConnect(Func<string> settingsPath, string exePath, Func<string, string> findGitBash)`, `PrepareDisconnect(Func<string>)`, `ProblemFor(SettingsOutcome)`, `ProblemForApply(Exception)`, `IsWarning(FlowProblem)`, `Apply(SettingsFlow, string backupsDir, bool connect)` → Exception
  - `TaskDialogs.Confirm/Message/FirstRun/BringToFront`
  - `Strings`의 메뉴·대화상자 필드, `Strings.Problem(FlowProblem, out string instruction, out string content)`
  - `GuiApp`의 `ShowAppMenu`·`OnStarted` 구현

**동작:**
- 메뉴(6.5): 연결 항목은 상태에 따라 하나만 보인다. 그 뒤로 자동 실행(체크), 설정 파일 열기, 표시 초기화, 데이터 폴더 열기, 정보, 종료가 온다. 대화상자는 한 번에 하나만 띄운다.
- 연결·다시 연결(5.1):
  1. settings.json을 읽는다. 잘못된 경로는 BadConfigDir, 잠김·권한은 Unreadable(확인 2), UTF-8이 아니면 InvalidJson으로 표시해 둔다.
  2. 그 내용으로 Git Bash를 확인한다. UTF-8이 아니면 settings env 후보만 건너뛴다(C8 검토).
  3. JSON 오류를 알리거나 계획을 세운다.
  4. 확인 창에 대상 경로, 지금 명령, 바뀔 명령, 백업 폴더를 보인다.
  5. 백업·저장한다.
  - 성공하면 따로 알리지 않는다(확인 4).
  - 실패하면 종류별로 안내한다: 그 사이 바뀜, UTF-8 아님, 그 밖(잠김·권한·심볼릭 링크, C2 검토).
- 해제(5.2): 확인 창에 대상 경로와 되돌릴 명령(또는 statusLine을 지운다는 문장)을 보인다.
- 자동 실행(10장): 지금 exe 경로로 켜고 끈다. 실패하면 안내한다(C9 검토).
- 설정 파일 열기는 기본 편집기로 연다. 연결 프로그램이 없으면 메모장으로 열고, 파일이 없으면 기본값으로 먼저 만든다. 데이터 폴더 열기는 탐색기로 연다.
- 표시 초기화: 확인 창 없이 usage.json을 지우고 바로 값 없음으로 그린다(확인 3).
- 정보: 비공식 고지와 "exe를 지우거나 옮기기 전에 연결 해제와 자동 실행 해제" 안내를 보인다. 버전·GitHub 주소는 16장 6·7번이 정해진 뒤에 넣는다(확인 5).
- 첫 실행(6.6): config.json을 새로 만들었고 미연결이면 안내 창을 띄운다.
  - 단추는 [연결] [나중에]이고, "Windows 시작 시 자동 실행" 확인란은 처음부터 체크돼 있다. 체크 상태는 어느 단추를 눌러도 적용하고, X·Esc로 닫으면 "나중에"로 본다(확인 16). 창을 띄우지 못하면 아무것도 바꾸지 않는다.
  - 예전 위치로 이미 연결돼 있으면(경로 불일치) 첫 실행 창을 띄우지 않는다(확인 16). 5.3의 "다시 연결 필요"로 안내된다.
  - "나중에" 안내는 창 본문에 미리 적는다(확인 11).
- 대화상자는 TaskDialogIndirect로 띄운다. 단추 글자를 UI 언어로 쓰고, 주인 창을 마우스가 있는 모니터 가운데로 옮긴 뒤 그 창 기준으로 띄운다(`TDF_POSITION_RELATIVE_TO_WINDOW`).
- 메뉴와 대화상자는 겹쳐 띄우지 않는다. 메뉴가 열린 동안 온 우클릭·두 번째 실행은 무시하고, 대화상자가 떠 있는 동안 오면 그 대화상자를 앞으로 가져온다(작업표시줄 단추가 없어 다른 창 뒤로 가면 찾기 어렵다, 6.5, T7 검토).

- [x] **Step 1: 테스트 작성 — `tests/AppMenuTests.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace UsageBar.Tests
{
    public static class AppMenuTests
    {
        private const string Exe = @"C:\Tools\UsageBar\UsageBar.exe";
        private static readonly Func<string, string> GitFound = text => @"C:\Program Files\Git\bin\bash.exe";
        private static readonly Func<string, string> GitMissing = text => null;

        private static string Commands(List<MenuEntry> menu)
        {
            return string.Join(",", menu.Select(e => e.IsSeparator ? "-" : e.Command.ToString()));
        }

        [Test]
        public static void MenuShowsOneConnectItemForEachState()   // 6.5
        {
            List<MenuEntry> menu = MenuModel.Build(ConnectionState.NotConnected, true, Strings.Ko);
            Assert.Equal("Connect,-,AutoStart,OpenConfig,ResetDisplay,OpenDataFolder,-,About,Exit", Commands(menu), "items in 6.5 order");
            Assert.Equal("statusline 연결", menu[0].Text, "connect text");
            Assert.True(menu[2].Checked, "start with Windows is checked");
            List<MenuEntry> connected = MenuModel.Build(ConnectionState.Connected, false, Strings.Ko);
            Assert.Equal(MenuCommand.Disconnect, connected[0].Command, "connected → disconnect");
            Assert.False(connected[2].Checked, "start with Windows unchecked");
            Assert.Equal(MenuCommand.Reconnect, MenuModel.Build(ConnectionState.PathMismatch, false, Strings.Ko)[0].Command, "path mismatch → reconnect");
            Assert.Equal("Exit", MenuModel.Build(ConnectionState.Connected, false, Strings.En).Last().Text, "english");
        }

        [Test]
        public static void ConnectChecksSettingsThenGitBashThenThePlan()   // 5.1
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                SettingsFlow ok = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(FlowProblem.None, ok.Problem, "no file yet: connect");
                Assert.Equal(SettingsOutcome.Connected, ok.Plan.Outcome, "plan");
                Assert.Null(ok.Text, "nothing read");
                Assert.Equal(FlowProblem.GitBashMissing, SettingsFlow.PrepareConnect(at, Exe, GitMissing).Problem, "no Git Bash");
                Assert.Equal(FlowProblem.ExePath, SettingsFlow.PrepareConnect(at, @"C:\a$b\UsageBar.exe", GitFound).Problem, "$ in the exe path");

                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"a && b\"}}");
                SettingsFlow compound = SettingsFlow.PrepareConnect(at, Exe, GitFound);
                Assert.Equal(FlowProblem.Compound, compound.Problem, "compound command");
                Assert.Equal("a && b", compound.Plan.OldCommand, "command shown to the user");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"other\"}}");
                Assert.Equal(FlowProblem.Unsupported, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "not a command");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, Exe).NewText);
                Assert.Equal(FlowProblem.AlreadyConnected, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "already connected");
                SettingsFlow moved = SettingsFlow.PrepareConnect(at, @"D:\New\UsageBar.exe", GitFound);
                Assert.Equal(FlowProblem.None, moved.Problem, "exe moved: path update");
                Assert.Equal(SettingsOutcome.PathUpdated, moved.Plan.Outcome, "reconnect plan");
            }
        }

        [Test]
        public static void UnreadableSettingsStopBeforeAnyChange()   // 5.1 2, C7·C8 검토, 확인 2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                File.WriteAllBytes(path, new byte[] { (byte)'{', 0xC7, 0xD1, (byte)'}' });   // UTF-8 아님(CP949)
                string seen = "not called";
                SettingsFlow invalid = SettingsFlow.PrepareConnect(at, Exe, text =>
                {
                    seen = text;
                    return @"C:\Git\bin\bash.exe";
                });
                Assert.Equal(FlowProblem.InvalidJson, invalid.Problem, "JSON error after the Git Bash check");
                Assert.Null(seen, "settings env candidate skipped");
                Assert.Equal(FlowProblem.GitBashMissing, SettingsFlow.PrepareConnect(at, Exe, GitMissing).Problem, "missing Git Bash is reported first");
                Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: JSON error");
                string loose = "{'statusLine':{'type':'command','command':'x'}}";   // UTF-8이지만 엄격 JSON이 아님(5.1 2)
                File.WriteAllText(path, loose);
                string looseSeen = null;
                SettingsFlow looseFlow = SettingsFlow.PrepareConnect(at, Exe, text =>
                {
                    looseSeen = text;
                    return @"C:\Git\bin\bash.exe";
                });
                Assert.Equal(loose, looseSeen, "UTF-8 text goes to the Git Bash check (GitBash skips its env, C8)");
                Assert.Equal(FlowProblem.InvalidJson, looseFlow.Problem, "loose JSON");
                Assert.Equal(SettingsOutcome.RejectedInvalidJson, looseFlow.Plan.Outcome, "rejected by the strict check");
                Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: loose JSON");
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Equal(FlowProblem.Unreadable, SettingsFlow.PrepareConnect(at, Exe, GitFound).Problem, "locked file");
                    Assert.Equal(FlowProblem.Unreadable, SettingsFlow.PrepareDisconnect(at).Problem, "disconnect: locked file");
                }
                Assert.Equal(FlowProblem.BadConfigDir, SettingsFlow.PrepareConnect(() => { throw new ArgumentException("bad"); }, Exe, GitFound).Problem, "bad CLAUDE_CONFIG_DIR");
            }
        }

        [Test]
        public static void DisconnectRestoresOnlyOurForms()   // 5.2
        {
            using (var dir = new TestDir())
            {
                string path = dir.PathOf("settings.json");
                Func<string> at = () => path;
                Assert.Equal(FlowProblem.AlreadyDisconnected, SettingsFlow.PrepareDisconnect(at).Problem, "no file");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"{ \\\"C:/Tools/UsageBar/UsageBar.exe\\\" --tee || cat; } | node s.js\"}}");
                SettingsFlow flow = SettingsFlow.PrepareDisconnect(at);
                Assert.Equal(FlowProblem.None, flow.Problem, "ours");
                Assert.Equal("node s.js", flow.Plan.NewCommand, "command after disconnecting");
                File.WriteAllText(path, ClaudeSettings.PlanConnect(null, Exe).NewText);   // UsageBar만 실행하던 statusline
                SettingsFlow alone = SettingsFlow.PrepareDisconnect(at);
                Assert.Equal(FlowProblem.None, alone.Problem, "ours alone");
                Assert.Null(alone.Plan.NewCommand, "statusLine is removed (RemoveStatusLine text in the dialog)");
                File.WriteAllText(path, "{\"statusLine\":{\"type\":\"command\",\"command\":\"node mine.js\"}}");
                Assert.Equal(FlowProblem.AlreadyDisconnected, SettingsFlow.PrepareDisconnect(at).Problem, "user's own statusline");
            }
        }

        [Test]
        public static void ApplyErrorsBecomeMessages()   // 5.1 4, C2 검토
        {
            Assert.Equal(FlowProblem.Changed, SettingsFlow.ProblemForApply(new SettingsChangedException()), "changed meanwhile");
            Assert.Equal(FlowProblem.InvalidJson, SettingsFlow.ProblemForApply(new InvalidDataException()), "not UTF-8");
            Assert.Equal(FlowProblem.SaveFailed, SettingsFlow.ProblemForApply(new IOException()), "io error (symbolic link etc.)");
            Assert.Equal(FlowProblem.SaveFailed, SettingsFlow.ProblemForApply(new UnauthorizedAccessException()), "access denied");
            Assert.False(SettingsFlow.IsWarning(FlowProblem.AlreadyConnected), "information");
            Assert.True(SettingsFlow.IsWarning(FlowProblem.SaveFailed), "warning");
        }

        [Test]
        public static void FirstRunAsksOnlyForANewConfigWithoutConnection()   // 6.6
        {
            Assert.True(FirstRun.ShouldAsk(true, ConnectionState.NotConnected), "first run");
            Assert.False(FirstRun.ShouldAsk(false, ConnectionState.NotConnected), "config already existed");
            Assert.False(FirstRun.ShouldAsk(true, ConnectionState.Connected), "already connected");
            Assert.False(FirstRun.ShouldAsk(true, ConnectionState.PathMismatch), "connected from another path");
        }

        [Test]
        public static void EveryStringIsFilledInBothLanguages()
        {
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                foreach (FieldInfo field in typeof(Strings).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (field.FieldType != typeof(string)) continue;
                    Assert.False(string.IsNullOrEmpty((string)field.GetValue(t)), field.Name + " is empty");
                }
                foreach (FlowProblem problem in Enum.GetValues(typeof(FlowProblem)))
                {
                    if (problem == FlowProblem.None) continue;
                    string instruction;
                    string content;
                    t.Problem(problem, out instruction, out content);
                    Assert.False(string.IsNullOrEmpty(instruction) || string.IsNullOrEmpty(content), problem + " message");
                }
            }
        }
    }
}
```

- [x] **Step 2: 실패 확인** — `cmd //c .\\build.cmd` → `MenuModel`, `SettingsFlow`, `FlowProblem` 등을 찾을 수 없다는 오류.

- [x] **Step 3: 구현 — `src/Native.cs` 끝에 추가** (T4와 같은 자리)

```csharp

        // ── T7: 대화상자(TaskDialogIndirect, 공용 컨트롤 v6)와 모니터 작업 영역 ──

        public const uint SWP_NOZORDER = 0x0004;
        public const uint TDF_ALLOW_DIALOG_CANCELLATION = 0x0008;
        public const uint TDF_VERIFICATION_FLAG_CHECKED = 0x0100;
        public const uint TDF_POSITION_RELATIVE_TO_WINDOW = 0x1000;
        public const uint TDF_SIZE_TO_CONTENT = 0x01000000;
        public static readonly IntPtr TD_WARNING_ICON = new IntPtr(0xFFFF);       // MAKEINTRESOURCEW(-1)
        public static readonly IntPtr TD_INFORMATION_ICON = new IntPtr(0xFFFD);   // MAKEINTRESOURCEW(-3)
        public const uint TDN_CREATED = 0;
        public const uint TDM_CLICK_BUTTON = 0x0466;         // WM_USER + 102
        public const uint TDM_CLICK_VERIFICATION = 0x0471;   // WM_USER + 113

        public delegate int TaskDialogCallback(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData);

        // commctrl.h는 두 구조체를 1바이트 단위로 묶는다(pshpack1). x64에서 TASKDIALOGCONFIG는 160바이트다(T7 DialogCheck로 확인).
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        public struct TASKDIALOG_BUTTON
        {
            public int nButtonID;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszButtonText;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        public struct TASKDIALOGCONFIG
        {
            public uint cbSize;
            public IntPtr hwndParent;
            public IntPtr hInstance;
            public uint dwFlags;
            public uint dwCommonButtons;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszWindowTitle;
            public IntPtr hMainIcon;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszMainInstruction;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszContent;
            public uint cButtons;
            public IntPtr pButtons;
            public int nDefaultButton;
            public uint cRadioButtons;
            public IntPtr pRadioButtons;
            public int nDefaultRadioButton;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszVerificationText;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszExpandedInformation;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszExpandedControlText;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszCollapsedControlText;
            public IntPtr hFooterIcon;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszFooter;
            public TaskDialogCallback pfCallback;
            public IntPtr lpCallbackData;
            public uint cxWidth;
        }

        [DllImport("comctl32.dll", CharSet = CharSet.Unicode)]
        public static extern int TaskDialogIndirect(ref TASKDIALOGCONFIG config, out int button, out int radioButton, [MarshalAs(UnmanagedType.Bool)] out bool verificationChecked);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        // 점이 있는 모니터의 작업 영역(작업표시줄을 뺀 사각형)
        public static PxRect WorkAreaAt(POINT point)
        {
            var info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            IntPtr monitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return new PxRect();
            return new PxRect(info.rcWork.Left, info.rcWork.Top, info.rcWork.Right, info.rcWork.Bottom);
        }
```

- [x] **Step 4: 구현 — `src/Localization.cs` 전체 교체** — 툴팁 문자열(C4)은 그대로이고, 메뉴·대화상자 문자열은 확인 6에서 정한 문구다.

```csharp
using System.Globalization;

namespace UsageBar
{
    // 한/영 문자열. 미니 창 글자(5h, 7d, m·h·d, N/A)는 한/영 공통이라 여기에 두지 않는다(설계서 1장).
    // 메뉴·대화상자 문자열(T7)은 확인 6에서 Nas가 정한 초안이다.
    public sealed class Strings
    {
        // ── 툴팁(6.4, 8장, C4) ──
        public string FiveHourLabel;
        public string SevenDayLabel;
        public string NoData;
        public string ResetDone;
        public string LastUpdatedPrefix;
        public string TipNotConnected;
        public string TipConnectedNoData;
        public string TipNotAvailable;
        public string TipReconnect;

        // ── 메뉴(6.5) ──
        public string MenuConnect;
        public string MenuDisconnect;
        public string MenuReconnect;
        public string MenuAutoStart;
        public string MenuOpenConfig;
        public string MenuResetDisplay;
        public string MenuOpenDataFolder;
        public string MenuAbout;
        public string MenuExit;

        // ── 대화상자 공통 ──
        public string AppTitle;
        public string ButtonConnect;
        public string ButtonDisconnect;
        public string ButtonReconnect;
        public string ButtonLater;
        public string ButtonCancel;
        public string ButtonOk;
        public string LabelFile;
        public string LabelCurrentCommand;
        public string LabelNewCommand;
        public string LabelRestoredCommand;
        public string RemoveStatusLine;
        public string BackupNote;

        // ── 첫 실행(6.6), 연결·해제 확인(5.1 3, 5.2) ──
        public string FirstRunInstruction;
        public string FirstRunContent;
        public string ConnectInstruction;
        public string ReconnectInstruction;
        public string DisconnectInstruction;

        // ── 안내·오류(5.1, 5.2, C2·C7·C8·C9 검토) ──
        public string BadConfigDirInstruction;
        public string BadConfigDirContent;
        public string UnreadableInstruction;
        public string UnreadableContent;
        public string InvalidJsonInstruction;
        public string InvalidJsonContent;
        public string GitBashMissingInstruction;
        public string GitBashMissingContent;
        public string CompoundInstruction;
        public string CompoundContent;
        public string UnsupportedInstruction;
        public string UnsupportedContent;
        public string ExePathInstruction;
        public string ExePathContent;
        public string AlreadyConnectedInstruction;
        public string AlreadyConnectedContent;
        public string AlreadyDisconnectedInstruction;
        public string AlreadyDisconnectedContent;
        public string ChangedInstruction;
        public string ChangedContent;
        public string SaveFailedInstruction;
        public string SaveFailedContent;
        public string AutoStartFailedInstruction;
        public string AutoStartFailedContent;
        public string OpenFailedInstruction;
        public string OpenFailedContent;
        public string ResetFailedInstruction;
        public string ResetFailedContent;

        // ── 정보(6.5). 버전·GitHub 주소는 16장 6·7번이 정해지면 R 단계에서 더한다 ──
        public string AboutContent;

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
            TipReconnect = "다시 연결 필요",

            MenuConnect = "statusline 연결",
            MenuDisconnect = "statusline 연결 해제",
            MenuReconnect = "다시 연결",
            MenuAutoStart = "Windows 시작 시 자동 실행",
            MenuOpenConfig = "설정 파일 열기",
            MenuResetDisplay = "표시 초기화",
            MenuOpenDataFolder = "데이터 폴더 열기",
            MenuAbout = "정보",
            MenuExit = "종료",

            AppTitle = "UsageBar for Claude Code",
            ButtonConnect = "연결",
            ButtonDisconnect = "연결 해제",
            ButtonReconnect = "다시 연결",
            ButtonLater = "나중에",
            ButtonCancel = "취소",
            ButtonOk = "확인",
            LabelFile = "대상 파일",
            LabelCurrentCommand = "지금 명령",
            LabelNewCommand = "바뀔 명령",
            LabelRestoredCommand = "되돌릴 명령",
            RemoveStatusLine = "statusLine 항목을 지웁니다(UsageBar만 실행하던 statusline입니다).",
            BackupNote = "바꾸기 전에 백업합니다",

            FirstRunInstruction = "Claude Code statusline을 연결할까요?",
            FirstRunContent = "UsageBar는 Claude Code statusline이 넘겨주는 사용량(5시간·7일 한도)을 받아 작업표시줄에 표시합니다. 연결하면 Claude Code 설정 파일(settings.json)의 statusLine을 바꾸고, 바꾸기 전에 백업합니다.\n\n나중에 연결하려면 작업표시줄의 UsageBar를 우클릭하거나 UsageBar.exe를 한 번 더 실행하세요.",
            ConnectInstruction = "settings.json의 statusline을 바꿉니다",
            ReconnectInstruction = "settings.json의 UsageBar 경로를 지금 위치로 바꿉니다",
            DisconnectInstruction = "settings.json의 statusline에서 UsageBar를 뺍니다",

            BadConfigDirInstruction = "Claude 설정 폴더 경로가 올바르지 않습니다",
            BadConfigDirContent = "CLAUDE_CONFIG_DIR 환경변수 값을 확인하세요.",
            UnreadableInstruction = "settings.json을 열 수 없습니다",
            UnreadableContent = "다른 프로그램이 쓰고 있거나 권한이 없습니다. 잠시 뒤 다시 시도하세요.",
            InvalidJsonInstruction = "settings.json을 고칠 수 없습니다",
            InvalidJsonContent = "JSON 형식이 올바르지 않거나 UTF-8이 아닙니다. 파일을 고친 뒤 다시 시도하세요. UsageBar는 이 파일을 바꾸지 않았습니다.",
            GitBashMissingInstruction = "Git for Windows(Git Bash)를 찾지 못했습니다",
            GitBashMissingContent = "Windows에서 Claude Code는 Git Bash가 있어야 statusline을 실행합니다. Git for Windows를 설치한 뒤 다시 연결하거나, README의 수동 설정 방법을 참고하세요.",
            CompoundInstruction = "지금 statusline 명령은 자동으로 연결할 수 없습니다",
            CompoundContent = "여러 명령을 잇는 문법(&&, |, ; 등)이나 판별할 수 없는 문법이 들어 있습니다. README의 수동 설정 방법을 참고하세요.",
            UnsupportedInstruction = "지금 statusLine 설정은 자동으로 연결할 수 없습니다",
            UnsupportedContent = "statusLine의 type이 command가 아니거나 명령이 비어 있습니다. README의 수동 설정 방법을 참고하세요.",
            ExePathInstruction = "UsageBar.exe 경로에 $ 또는 ` 문자가 있어 연결할 수 없습니다",
            ExePathContent = "이 문자가 없는 폴더(예: %LOCALAPPDATA%\\Programs\\UsageBar)로 UsageBar.exe를 옮긴 뒤 다시 실행하세요.",
            AlreadyConnectedInstruction = "이미 연결되어 있습니다",
            AlreadyConnectedContent = "바꿀 것이 없습니다.",
            AlreadyDisconnectedInstruction = "연결되어 있지 않습니다",
            AlreadyDisconnectedContent = "statusline에 UsageBar가 없거나 직접 바꾼 명령이라 그대로 두었습니다.",
            ChangedInstruction = "그 사이 settings.json이 바뀌어 저장하지 않았습니다",
            ChangedContent = "다시 시도하세요.",
            SaveFailedInstruction = "settings.json을 저장하지 못했습니다",
            SaveFailedContent = "파일은 바뀌지 않았습니다. 다른 프로그램이 쓰고 있거나 권한이 없거나, 바로 가기(심볼릭 링크)일 수 있습니다.",
            AutoStartFailedInstruction = "자동 실행 설정을 바꾸지 못했습니다",
            AutoStartFailedContent = "레지스트리에 쓰지 못했습니다(그룹 정책 등).",
            OpenFailedInstruction = "열지 못했습니다",
            OpenFailedContent = "파일이나 폴더를 직접 여세요.",
            ResetFailedInstruction = "표시를 초기화하지 못했습니다",
            ResetFailedContent = "usage.json을 지우지 못했습니다. 잠시 뒤 다시 시도하세요.",

            AboutContent = "Claude Code 구독 사용량(5시간·7일 한도)을 작업표시줄에 표시하는 비공식 프로그램입니다. Anthropic과 관계없습니다.\n\nexe를 지우거나 옮기기 전에 statusline 연결 해제와 자동 실행 해제를 하세요."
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
            TipReconnect = "Reconnect needed",

            MenuConnect = "Connect statusline",
            MenuDisconnect = "Disconnect statusline",
            MenuReconnect = "Reconnect statusline",
            MenuAutoStart = "Start with Windows",
            MenuOpenConfig = "Open settings file",
            MenuResetDisplay = "Reset display",
            MenuOpenDataFolder = "Open data folder",
            MenuAbout = "About",
            MenuExit = "Exit",

            AppTitle = "UsageBar for Claude Code",
            ButtonConnect = "Connect",
            ButtonDisconnect = "Disconnect",
            ButtonReconnect = "Reconnect",
            ButtonLater = "Later",
            ButtonCancel = "Cancel",
            ButtonOk = "OK",
            LabelFile = "File",
            LabelCurrentCommand = "Current command",
            LabelNewCommand = "New command",
            LabelRestoredCommand = "Command after disconnecting",
            RemoveStatusLine = "The statusLine entry will be removed (it only ran UsageBar).",
            BackupNote = "A backup is made first",

            FirstRunInstruction = "Connect the Claude Code statusline?",
            FirstRunContent = "UsageBar shows the usage that the Claude Code statusline passes to it (5-hour and 7-day limits) on the taskbar. Connecting changes statusLine in the Claude Code settings file (settings.json) after making a backup.\n\nTo connect later, right-click UsageBar on the taskbar or run UsageBar.exe again.",
            ConnectInstruction = "Change the statusline in settings.json",
            ReconnectInstruction = "Update the UsageBar path in settings.json",
            DisconnectInstruction = "Remove UsageBar from the statusline in settings.json",

            BadConfigDirInstruction = "The Claude settings folder path is not valid",
            BadConfigDirContent = "Check the CLAUDE_CONFIG_DIR environment variable.",
            UnreadableInstruction = "Cannot open settings.json",
            UnreadableContent = "Another program may be using it, or access is denied. Try again in a moment.",
            InvalidJsonInstruction = "Cannot change settings.json",
            InvalidJsonContent = "It is not valid JSON or not UTF-8. Fix the file and try again. UsageBar did not change it.",
            GitBashMissingInstruction = "Git for Windows (Git Bash) was not found",
            GitBashMissingContent = "On Windows, Claude Code needs Git Bash to run the statusline. Install Git for Windows and connect again, or follow the manual setup in the README.",
            CompoundInstruction = "The current statusline command cannot be connected automatically",
            CompoundContent = "It chains commands (&&, |, ; and so on) or uses syntax UsageBar cannot check. Follow the manual setup in the README.",
            UnsupportedInstruction = "The current statusLine setting cannot be connected automatically",
            UnsupportedContent = "Its type is not command, or the command is empty. Follow the manual setup in the README.",
            ExePathInstruction = "UsageBar.exe cannot be connected from a path with $ or `",
            ExePathContent = "Move UsageBar.exe to a folder without these characters (for example %LOCALAPPDATA%\\Programs\\UsageBar) and run it again.",
            AlreadyConnectedInstruction = "Already connected",
            AlreadyConnectedContent = "Nothing to change.",
            AlreadyDisconnectedInstruction = "Not connected",
            AlreadyDisconnectedContent = "The statusline does not run UsageBar or was changed by hand, so it was left as is.",
            ChangedInstruction = "settings.json changed meanwhile and was not saved",
            ChangedContent = "Try again.",
            SaveFailedInstruction = "Could not save settings.json",
            SaveFailedContent = "The file was not changed. Another program may be using it, access may be denied, or it may be a symbolic link.",
            AutoStartFailedInstruction = "Could not change Start with Windows",
            AutoStartFailedContent = "Writing to the registry failed (for example, blocked by group policy).",
            OpenFailedInstruction = "Could not open it",
            OpenFailedContent = "Open the file or folder yourself.",
            ResetFailedInstruction = "Could not reset the display",
            ResetFailedContent = "usage.json could not be deleted. Try again in a moment.",

            AboutContent = "An unofficial program that shows Claude Code subscription usage (5-hour and 7-day limits) on the taskbar. Not affiliated with Anthropic.\n\nBefore deleting or moving the exe, disconnect the statusline and turn off Start with Windows."
        };

        public static Strings For(Lang lang)
        {
            return lang == Lang.Ko ? Ko : En;
        }

        // 안내·오류 대화상자 문구(T7).
        public void Problem(FlowProblem problem, out string instruction, out string content)
        {
            switch (problem)
            {
                case FlowProblem.BadConfigDir: instruction = BadConfigDirInstruction; content = BadConfigDirContent; return;
                case FlowProblem.Unreadable: instruction = UnreadableInstruction; content = UnreadableContent; return;
                case FlowProblem.InvalidJson: instruction = InvalidJsonInstruction; content = InvalidJsonContent; return;
                case FlowProblem.GitBashMissing: instruction = GitBashMissingInstruction; content = GitBashMissingContent; return;
                case FlowProblem.Compound: instruction = CompoundInstruction; content = CompoundContent; return;
                case FlowProblem.Unsupported: instruction = UnsupportedInstruction; content = UnsupportedContent; return;
                case FlowProblem.ExePath: instruction = ExePathInstruction; content = ExePathContent; return;
                case FlowProblem.AlreadyConnected: instruction = AlreadyConnectedInstruction; content = AlreadyConnectedContent; return;
                case FlowProblem.AlreadyDisconnected: instruction = AlreadyDisconnectedInstruction; content = AlreadyDisconnectedContent; return;
                case FlowProblem.Changed: instruction = ChangedInstruction; content = ChangedContent; return;
                case FlowProblem.SaveFailed: instruction = SaveFailedInstruction; content = SaveFailedContent; return;
                default: instruction = AppTitle; content = ""; return;
            }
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

- [x] **Step 5: 구현 — `src/AppMenu.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace UsageBar
{
    public enum MenuCommand { None = 0, Connect, Disconnect, Reconnect, AutoStart, OpenConfig, ResetDisplay, OpenDataFolder, About, Exit }

    public sealed class MenuEntry
    {
        public readonly MenuCommand Command;
        public readonly string Text;
        public readonly bool Checked;

        public MenuEntry(MenuCommand command, string text, bool isChecked)
        {
            Command = command;
            Text = text;
            Checked = isChecked;
        }

        public bool IsSeparator
        {
            get { return Command == MenuCommand.None; }
        }
    }

    // 6.5 메뉴(순수 로직). 연결 항목은 상태에 따라 하나만 보인다: 미연결 → 연결, 연결됨 → 연결 해제, 경로 불일치 → 다시 연결.
    public static class MenuModel
    {
        public static List<MenuEntry> Build(ConnectionState state, bool autoStart, Strings t)
        {
            var menu = new List<MenuEntry>();
            if (state == ConnectionState.Connected) menu.Add(new MenuEntry(MenuCommand.Disconnect, t.MenuDisconnect, false));
            else if (state == ConnectionState.PathMismatch) menu.Add(new MenuEntry(MenuCommand.Reconnect, t.MenuReconnect, false));
            else menu.Add(new MenuEntry(MenuCommand.Connect, t.MenuConnect, false));
            menu.Add(Separator());
            menu.Add(new MenuEntry(MenuCommand.AutoStart, t.MenuAutoStart, autoStart));
            menu.Add(new MenuEntry(MenuCommand.OpenConfig, t.MenuOpenConfig, false));
            menu.Add(new MenuEntry(MenuCommand.ResetDisplay, t.MenuResetDisplay, false));
            menu.Add(new MenuEntry(MenuCommand.OpenDataFolder, t.MenuOpenDataFolder, false));
            menu.Add(Separator());
            menu.Add(new MenuEntry(MenuCommand.About, t.MenuAbout, false));
            menu.Add(new MenuEntry(MenuCommand.Exit, t.MenuExit, false));
            return menu;
        }

        private static MenuEntry Separator()
        {
            return new MenuEntry(MenuCommand.None, null, false);
        }
    }

    public static class FirstRun
    {
        // 6.6: config.json을 새로 만들었고(처음 실행) statusline이 연결되지 않았으면 묻는다.
        public static bool ShouldAsk(bool configCreated, ConnectionState state)
        {
            return configCreated && state == ConnectionState.NotConnected;
        }
    }

    public enum FlowProblem { None, BadConfigDir, Unreadable, InvalidJson, GitBashMissing, Compound, Unsupported, ExePath, AlreadyConnected, AlreadyDisconnected, Changed, SaveFailed }

    // 5.1·5.2 연결·해제 준비와 저장(백그라운드에서 부른다). 확인 창은 GuiApp이 띄운다.
    public sealed class SettingsFlow
    {
        public FlowProblem Problem;
        public string SettingsPath;
        public string Text;          // 읽은 내용(파일이 없으면 null). 저장할 때 그 사이 바뀌었는지 비교한다(5.1 4)
        public SettingsPlan Plan;

        // 5.1: settings.json을 먼저 읽고(2), 그 내용으로 Git Bash를 확인한 뒤(1, C8 검토) 계획을 세운다.
        // findGitBash: settings.json 내용(UTF-8이 아니면 null: env 후보만 건너뜀) → bash.exe 경로, 못 찾으면 null.
        public static SettingsFlow PrepareConnect(Func<string> settingsPath, string exePath, Func<string, string> findGitBash)
        {
            var flow = new SettingsFlow();
            if (!Read(flow, settingsPath)) return flow;
            bool invalid = flow.Problem == FlowProblem.InvalidJson;
            if (findGitBash(invalid ? null : flow.Text) == null)
            {
                flow.Problem = FlowProblem.GitBashMissing;
                return flow;
            }
            if (invalid) return flow;   // Git Bash를 찾았으면 JSON 오류로 안내한다(C8 검토)
            flow.Plan = ClaudeSettings.PlanConnect(flow.Text, exePath);
            flow.Problem = ProblemFor(flow.Plan.Outcome);
            return flow;
        }

        public static SettingsFlow PrepareDisconnect(Func<string> settingsPath)
        {
            var flow = new SettingsFlow();
            if (!Read(flow, settingsPath) || flow.Problem != FlowProblem.None) return flow;
            flow.Plan = ClaudeSettings.PlanDisconnect(flow.Text);
            flow.Problem = ProblemFor(flow.Plan.Outcome);
            return flow;
        }

        // 더 갈 수 없으면 false. UTF-8이 아니면 InvalidJson으로 두고 true(연결은 Git Bash 확인 뒤에 알린다).
        private static bool Read(SettingsFlow flow, Func<string> settingsPath)
        {
            try
            {
                flow.SettingsPath = settingsPath();
            }
            catch (Exception)
            {
                flow.Problem = FlowProblem.BadConfigDir;   // 잘못된 CLAUDE_CONFIG_DIR(C2 검토)
                return false;
            }
            try
            {
                flow.Text = ClaudeSettings.ReadOrNull(flow.SettingsPath);
            }
            catch (InvalidDataException)
            {
                flow.Problem = FlowProblem.InvalidJson;    // UTF-8이 아님(C7 검토)
            }
            catch (IOException)
            {
                flow.Problem = FlowProblem.Unreadable;     // 잠김(확인 2)
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                flow.Problem = FlowProblem.Unreadable;     // 권한(확인 2)
                return false;
            }
            catch (Exception)
            {
                flow.Problem = FlowProblem.BadConfigDir;   // 경로에 쓸 수 없는 글자 등
                return false;
            }
            return true;
        }

        public static FlowProblem ProblemFor(SettingsOutcome outcome)
        {
            switch (outcome)
            {
                case SettingsOutcome.Connected:
                case SettingsOutcome.PathUpdated:
                case SettingsOutcome.Disconnected:
                    return FlowProblem.None;
                case SettingsOutcome.AlreadyConnected: return FlowProblem.AlreadyConnected;
                case SettingsOutcome.AlreadyDisconnected: return FlowProblem.AlreadyDisconnected;
                case SettingsOutcome.RejectedCompound: return FlowProblem.Compound;
                case SettingsOutcome.RejectedUnsupported: return FlowProblem.Unsupported;
                case SettingsOutcome.RejectedExePath: return FlowProblem.ExePath;
                default: return FlowProblem.InvalidJson;
            }
        }

        // 저장 실패: 그 사이 바뀜, UTF-8 아님, 그 밖(잠김·권한·심볼릭 링크, C2 검토)은 저장 실패. 파일은 바뀌지 않았다.
        public static FlowProblem ProblemForApply(Exception error)
        {
            if (error is SettingsChangedException) return FlowProblem.Changed;
            if (error is InvalidDataException) return FlowProblem.InvalidJson;
            return FlowProblem.SaveFailed;
        }

        public static bool IsWarning(FlowProblem problem)
        {
            return problem != FlowProblem.AlreadyConnected && problem != FlowProblem.AlreadyDisconnected;
        }

        // 백업(2장 4) 뒤 저장한다. 실패하면 예외를 돌려준다(종류만 기록, 2장 3).
        public static Exception Apply(SettingsFlow flow, string backupsDir, bool connect)
        {
            try
            {
                ClaudeSettings.Apply(flow.SettingsPath, flow.Text, flow.Plan.NewText, backupsDir, connect, DateTime.Now);
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(connect ? "Connect.Apply" : "Disconnect.Apply", ex);
                return ex;
            }
        }
    }

    // 대화상자(TaskDialogIndirect). 단추 글자를 UI 언어로 쓰려고 공용 단추 대신 직접 만든 단추를 쓴다.
    // 주인 창을 마우스가 있는 모니터 가운데로 옮겨 그 모니터에 띄운다.
    internal static class TaskDialogs
    {
        private const int FirstButton = 100;

        // 떠 있는 대화상자(한 번에 하나, UI 스레드에서만 쓴다). 작업표시줄 단추가 없어 다른 창 뒤로 가면 찾기 어려우므로
        // 떠 있는 동안 온 우클릭·두 번째 실행은 이 창을 앞으로 가져온다(6.5, T7 검토).
        private static IntPtr current;
        private static readonly Native.TaskDialogCallback Callback = OnNotify;   // 정적 필드에 둬 GC가 거두지 않게 한다

        public static void BringToFront()
        {
            if (current != IntPtr.Zero) Native.SetForegroundWindow(current);
        }

        private static int OnNotify(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData)
        {
            if (notification == Native.TDN_CREATED) current = hwnd;
            return 0;   // S_OK: 단추·닫기는 기본 동작 그대로
        }

        public static bool Confirm(OwnerWindow owner, Strings t, string instruction, string content, string okText)
        {
            bool unused;
            return Show(owner, t.AppTitle, instruction, content, Native.TD_INFORMATION_ICON, new[] { okText, t.ButtonCancel }, null, false, out unused) == FirstButton;
        }

        public static void Message(OwnerWindow owner, Strings t, string instruction, string content, bool warning)
        {
            bool unused;
            Show(owner, t.AppTitle, instruction, content, warning ? Native.TD_WARNING_ICON : Native.TD_INFORMATION_ICON, new[] { t.ButtonOk }, null, false, out unused);
        }

        // 6.6: [연결] [나중에] + "Windows 시작 시 자동 실행"(처음부터 체크). 닫기(Esc·X)는 나중에로 본다(확인 16).
        // true: 연결, false: 나중에(체크 상태 적용), null: 창을 띄우지 못함(아무것도 바꾸지 않는다).
        public static bool? FirstRun(OwnerWindow owner, Strings t, out bool autoStart)
        {
            int pressed = Show(owner, t.AppTitle, t.FirstRunInstruction, t.FirstRunContent, Native.TD_INFORMATION_ICON,
                new[] { t.ButtonConnect, t.ButtonLater }, t.MenuAutoStart, true, out autoStart);
            if (pressed == 0) return null;
            return pressed == FirstButton;
        }

        // 누른 단추 번호(FirstButton부터). 취소·닫기는 IDCANCEL(2), 띄우지 못하면 0.
        private static int Show(OwnerWindow owner, string title, string instruction, string content, IntPtr icon, string[] buttons, string verification, bool verificationChecked, out bool verified)
        {
            CenterOnCursorMonitor(owner);
            Native.SetForegroundWindow(owner.Handle);
            int size = Marshal.SizeOf(typeof(Native.TASKDIALOG_BUTTON));
            IntPtr array = Marshal.AllocHGlobal(size * buttons.Length);
            int written = 0;
            try
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    var button = new Native.TASKDIALOG_BUTTON();
                    button.nButtonID = FirstButton + i;
                    button.pszButtonText = buttons[i];
                    Marshal.StructureToPtr(button, IntPtr.Add(array, i * size), false);
                    written++;
                }
                var config = new Native.TASKDIALOGCONFIG();
                config.cbSize = (uint)Marshal.SizeOf(typeof(Native.TASKDIALOGCONFIG));
                config.hwndParent = owner.Handle;
                config.dwFlags = Native.TDF_ALLOW_DIALOG_CANCELLATION | Native.TDF_SIZE_TO_CONTENT | Native.TDF_POSITION_RELATIVE_TO_WINDOW
                    | (verificationChecked ? Native.TDF_VERIFICATION_FLAG_CHECKED : 0);
                config.pszWindowTitle = title;
                config.hMainIcon = icon;
                config.pszMainInstruction = instruction;
                config.pszContent = content;
                config.cButtons = (uint)buttons.Length;
                config.pButtons = array;
                config.nDefaultButton = FirstButton;
                config.pszVerificationText = verification;
                config.pfCallback = Callback;
                int pressed;
                int radio;
                bool isChecked;
                int hr = Native.TaskDialogIndirect(ref config, out pressed, out radio, out isChecked);
                if (hr != 0)
                {
                    ErrorLog.Note("Dialog", "TaskDialogIndirect failed 0x" + hr.ToString("X8", CultureInfo.InvariantCulture));
                    verified = false;
                    return 0;
                }
                verified = isChecked;
                return pressed;
            }
            finally
            {
                current = IntPtr.Zero;
                for (int i = 0; i < written; i++) Marshal.DestroyStructure(IntPtr.Add(array, i * size), typeof(Native.TASKDIALOG_BUTTON));
                Marshal.FreeHGlobal(array);
            }
        }

        private static void CenterOnCursorMonitor(OwnerWindow owner)
        {
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor)) return;
            PxRect work = Native.WorkAreaAt(cursor);
            if (work.IsEmpty) return;
            Native.SetWindowPos(owner.Handle, IntPtr.Zero, (work.Left + work.Right) / 2, (work.Top + work.Bottom) / 2, 0, 0,
                Native.SWP_NOACTIVATE | Native.SWP_NOZORDER | Native.SWP_NOSIZE);
        }
    }

    // 6.5 메뉴 동작과 6.6 첫 실행(T7). GuiApp(T6)의 partial 메서드를 구현한다. 대화상자는 한 번에 하나만 띄운다.
    internal sealed partial class GuiApp
    {
        private bool menuBusy;

        partial void ShowAppMenu(ref bool shown)
        {
            shown = true;
            if (!menuBusy) ShowMenuAsync();
            else TaskDialogs.BringToFront();   // 6.5: 대화상자가 떠 있으면 앞으로 가져온다. 메뉴가 열린 동안이면 아무것도 하지 않는다
        }

        partial void OnStarted(bool configCreated)
        {
            if (FirstRun.ShouldAsk(configCreated, connection)) Post(FirstRunAsync);   // 메시지 루프가 돈 뒤에 띄운다
        }

        private async void ShowMenuAsync()
        {
            menuBusy = true;   // 메뉴가 열린 동안 온 두 번째 실행 알림이 메뉴를 또 띄우지 않게 먼저 세운다
            try
            {
                Strings t = Strings.For(lang);
                var items = new List<PopupMenu.Item>();
                foreach (MenuEntry entry in MenuModel.Build(connection, autoStart, t))
                {
                    items.Add(entry.IsSeparator ? PopupMenu.Item.Line() : new PopupMenu.Item((int)entry.Command, entry.Text, entry.Checked));
                }
                var command = (MenuCommand)PopupMenu.Show(owner, items);
                if (command == MenuCommand.None || disposed) return;
                await RunAsync(command);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu", ex);
            }
            finally
            {
                menuBusy = false;
            }
        }

        private async Task RunAsync(MenuCommand command)
        {
            switch (command)
            {
                case MenuCommand.Connect:
                case MenuCommand.Reconnect:
                    await ConnectAsync();
                    break;
                case MenuCommand.Disconnect:
                    await DisconnectAsync();
                    break;
                case MenuCommand.AutoStart:
                    await SetAutoStartAsync(!autoStart);
                    break;
                case MenuCommand.OpenConfig:
                    await OpenAsync(true);
                    break;
                case MenuCommand.OpenDataFolder:
                    await OpenAsync(false);
                    break;
                case MenuCommand.ResetDisplay:
                    await ResetDisplayAsync();
                    break;
                case MenuCommand.About:
                    Strings t = Strings.For(lang);
                    TaskDialogs.Message(owner, t, t.AppTitle, t.AboutContent, false);   // 버전·주소는 16장 6·7번 결정 뒤(확인 5)
                    break;
                case MenuCommand.Exit:
                    Exit();
                    break;
            }
        }

        // 5.1: 읽기 → Git Bash 확인 → 계획 → 확인 창(대상 경로와 바뀔 명령) → 백업·저장.
        // 성공하면 따로 알리지 않고 툴팁·메뉴 상태로 보인다(확인 4).
        private async Task ConnectAsync()
        {
            Strings t = Strings.For(lang);
            string exe = exePath;
            SettingsFlow flow = await Task.Run(() => SettingsFlow.PrepareConnect(AppPaths.ClaudeSettingsPath, exe, FindGitBash));
            if (disposed) return;
            if (flow.Problem != FlowProblem.None)
            {
                ShowProblem(flow.Problem, flow.SettingsPath, flow.Plan == null ? null : flow.Plan.OldCommand);
                await RefreshStateAsync(true);
                return;
            }
            bool pathOnly = flow.Plan.Outcome == SettingsOutcome.PathUpdated;
            var content = new StringBuilder();
            content.Append(t.LabelFile).Append(":\n").Append(flow.SettingsPath);
            if (flow.Plan.OldCommand != null) content.Append("\n\n").Append(t.LabelCurrentCommand).Append(":\n").Append(flow.Plan.OldCommand);
            content.Append("\n\n").Append(t.LabelNewCommand).Append(":\n").Append(flow.Plan.NewCommand);
            if (flow.Text != null) content.Append("\n\n").Append(t.BackupNote).Append(":\n").Append(AppPaths.BackupsDir);   // 5.1 4: 파일이 없으면(새로 만듦) 백업하지 않는다
            if (!TaskDialogs.Confirm(owner, t, pathOnly ? t.ReconnectInstruction : t.ConnectInstruction, content.ToString(), pathOnly ? t.ButtonReconnect : t.ButtonConnect)) return;
            await ApplyAsync(flow, true);
        }

        // 5.2: 확인 창에 대상 경로를 보이고, 백업한 뒤 접두사만 떼거나 statusLine을 지운다.
        private async Task DisconnectAsync()
        {
            Strings t = Strings.For(lang);
            SettingsFlow flow = await Task.Run(() => SettingsFlow.PrepareDisconnect(AppPaths.ClaudeSettingsPath));
            if (disposed) return;
            if (flow.Problem != FlowProblem.None)
            {
                ShowProblem(flow.Problem, flow.SettingsPath, null);
                await RefreshStateAsync(true);
                return;
            }
            var content = new StringBuilder();
            content.Append(t.LabelFile).Append(":\n").Append(flow.SettingsPath).Append("\n\n");
            if (flow.Plan.NewCommand == null) content.Append(t.RemoveStatusLine);
            else content.Append(t.LabelRestoredCommand).Append(":\n").Append(flow.Plan.NewCommand);
            content.Append("\n\n").Append(t.BackupNote).Append(":\n").Append(AppPaths.BackupsDir);
            if (!TaskDialogs.Confirm(owner, t, t.DisconnectInstruction, content.ToString(), t.ButtonDisconnect)) return;
            await ApplyAsync(flow, false);
        }

        private static string FindGitBash(string settingsText)
        {
            return GitBash.Find(GitBash.PathFromSettings(settingsText), Environment.GetEnvironmentVariable, GitBash.RegistryInstallPath, File.Exists);
        }

        private async Task ApplyAsync(SettingsFlow flow, bool connect)
        {
            string backups = AppPaths.BackupsDir;
            Exception error = await Task.Run(() => SettingsFlow.Apply(flow, backups, connect));
            if (disposed) return;
            if (error != null) ShowProblem(SettingsFlow.ProblemForApply(error), flow.SettingsPath, null);
            await RefreshStateAsync(true);
        }

        private void ShowProblem(FlowProblem problem, string settingsPath, string command)
        {
            Strings t = Strings.For(lang);
            string instruction;
            string content;
            t.Problem(problem, out instruction, out content);
            var text = new StringBuilder(content);
            if (command != null && (problem == FlowProblem.Compound || problem == FlowProblem.Unsupported))
                text.Append("\n\n").Append(t.LabelCurrentCommand).Append(":\n").Append(command);
            if (settingsPath != null) text.Append("\n\n").Append(t.LabelFile).Append(":\n").Append(settingsPath);
            TaskDialogs.Message(owner, t, instruction, text.ToString(), SettingsFlow.IsWarning(problem));
        }

        // 10장·6.5: 켜면 지금 exe 경로로 등록하고 작업 관리자의 '사용 안 함'도 되돌린다. 실패하면 알린다(C9 검토).
        private async Task SetAutoStartAsync(bool enable)
        {
            string exe = exePath;
            Exception error = await Task.Run(() => TrySetAutoStart(enable, exe));
            if (disposed) return;
            if (error != null)
            {
                Strings t = Strings.For(lang);
                TaskDialogs.Message(owner, t, t.AutoStartFailedInstruction, t.AutoStartFailedContent, true);
            }
            await RefreshStateAsync(true);
        }

        private static Exception TrySetAutoStart(bool enable, string exe)
        {
            try
            {
                if (enable) AutoStart.Enable(Registry.CurrentUser, exe);
                else AutoStart.Disable(Registry.CurrentUser);
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.AutoStart", ex);
                return ex;
            }
        }

        // 6.5 설정 파일 열기(기본 편집기, 연결 프로그램이 없으면 메모장)·데이터 폴더 열기.
        private async Task OpenAsync(bool configFile)
        {
            Exception error = await Task.Run(() => configFile ? OpenConfigFile() : OpenDataFolder());
            if (disposed || error == null) return;
            Strings t = Strings.For(lang);
            TaskDialogs.Message(owner, t, t.OpenFailedInstruction, t.OpenFailedContent + "\n\n" + (configFile ? AppPaths.ConfigPath : AppPaths.DataDir), true);
        }

        private static Exception OpenConfigFile()
        {
            try
            {
                string path = AppPaths.ConfigPath;
                if (!File.Exists(path)) AppConfig.LoadOrCreate(path);   // 없으면 기본값으로 만든다(9장)
                try
                {
                    var start = new ProcessStartInfo(path);
                    start.UseShellExecute = true;
                    using (Process.Start(start)) { }
                }
                catch (Win32Exception)
                {
                    using (Process.Start("notepad.exe", "\"" + path + "\"")) { }   // 연결 프로그램이 없으면 메모장(6.5)
                }
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.OpenConfig", ex);
                return ex;
            }
        }

        private static Exception OpenDataFolder()
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                using (Process.Start("explorer.exe", "\"" + AppPaths.DataDir + "\"")) { }
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.OpenDataFolder", ex);
                return ex;
            }
        }

        // 6.5 표시 초기화(계정 전환 뒤, 4.2): usage.json을 지우고 바로 "값 없음"으로 그린다. 확인 창 없이 실행한다(확인 3).
        private async Task ResetDisplayAsync()
        {
            Exception error = await Task.Run(() => TryDeleteUsage());
            if (disposed) return;
            if (error != null)
            {
                Strings t = Strings.For(lang);
                TaskDialogs.Message(owner, t, t.ResetFailedInstruction, t.ResetFailedContent, true);
                return;
            }
            usageSignature = null;
            snapshot = null;
            Render();
        }

        private static Exception TryDeleteUsage()
        {
            try
            {
                File.Delete(AppPaths.UsagePath);
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;   // 데이터 폴더가 없으면 usage.json도 없다: 이미 초기화된 것과 같다
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.Reset", ex);
                return ex;
            }
        }

        // 6.6 첫 실행 안내. 자동 실행 체크는 어느 단추를 눌러도 적용한다(10장).
        private async void FirstRunAsync()
        {
            if (menuBusy || disposed) return;
            menuBusy = true;
            try
            {
                Strings t = Strings.For(lang);
                bool startWithWindows;
                bool? connect = TaskDialogs.FirstRun(owner, t, out startWithWindows);
                if (!connect.HasValue) return;   // 띄우지 못했으면 자동 실행을 바꾸지 않는다
                await SetAutoStartAsync(startWithWindows);
                if (connect.Value && !disposed) await ConnectAsync();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("FirstRun", ex);
            }
            finally
            {
                menuBusy = false;
            }
        }
    }
}
```

- [x] **Step 6: 통과 확인** — `cmd //c .\\build.cmd && dist/tests.exe` → `132 run, 0 failed`.

- [x] **Step 7: 대화상자 선언 확인** — `spikes/build.cmd`의 LoadCheck 줄 다음에 아래 줄을 넣고 `spikes/DialogCheck.cs`를 만든다. 실행하면 확인용 대화상자가 잠깐 떴다가 스스로 닫힌다: `(cd spikes && cmd //c .\\build.cmd) && spikes/bin/DialogCheck.exe; echo "exit=$?"` → `TASKDIALOGCONFIG size 160`, `TASKDIALOG_BUTTON size 12`, `button=101 verification=False hr=0x00000000`, `exit=0`(T0에서 같은 결과).

```bat
if exist DialogCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\DialogCheck.exe DialogCheck.cs @bin\src.rsp || exit /b 1 )
```

```csharp
using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace UsageBarSpikes
{
    // T7: TaskDialogIndirect 선언을 확인한다. 구조체 크기(x64 160바이트)를 보고, 대화상자를 띄운 뒤 콜백이
    // 확인란을 끄고 두 번째 단추를 스스로 눌러 닫는다(화면에 잠깐 보인다). 기대: button=101 verification=False hr=0x00000000
    internal static class DialogCheck
    {
        private static UsageBar.Native.TaskDialogCallback callback;

        [STAThread]
        private static int Main()
        {
            int size = Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOGCONFIG));
            Console.WriteLine("TASKDIALOGCONFIG size " + size + " (x64 expected 160)");
            Console.WriteLine("TASKDIALOG_BUTTON size " + Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOG_BUTTON)) + " (x64 expected 12)");
            int buttonSize = Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOG_BUTTON));
            IntPtr buttons = Marshal.AllocHGlobal(buttonSize * 2);
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    var button = new UsageBar.Native.TASKDIALOG_BUTTON();
                    button.nButtonID = 100 + i;
                    button.pszButtonText = i == 0 ? "첫째" : "둘째";
                    Marshal.StructureToPtr(button, IntPtr.Add(buttons, i * buttonSize), false);
                }
                callback = delegate(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData)
                {
                    if (notification == UsageBar.Native.TDN_CREATED)
                    {
                        UsageBar.Native.PostMessage(hwnd, UsageBar.Native.TDM_CLICK_VERIFICATION, IntPtr.Zero, IntPtr.Zero);
                        UsageBar.Native.PostMessage(hwnd, UsageBar.Native.TDM_CLICK_BUTTON, new IntPtr(101), IntPtr.Zero);
                    }
                    return 0;
                };
                var config = new UsageBar.Native.TASKDIALOGCONFIG();
                config.cbSize = (uint)size;
                config.dwFlags = UsageBar.Native.TDF_ALLOW_DIALOG_CANCELLATION | UsageBar.Native.TDF_VERIFICATION_FLAG_CHECKED;
                config.pszWindowTitle = "UsageBar DialogCheck";
                config.hMainIcon = UsageBar.Native.TD_INFORMATION_ICON;
                config.pszMainInstruction = "자동으로 닫히는 확인용 대화상자";
                config.pszContent = "콜백이 확인란을 끄고 둘째 단추를 누릅니다.";
                config.cButtons = 2;
                config.pButtons = buttons;
                config.nDefaultButton = 100;
                config.pszVerificationText = "확인란(처음부터 체크)";
                config.pfCallback = callback;
                int pressed;
                int radio;
                bool verified;
                int hr = UsageBar.Native.TaskDialogIndirect(ref config, out pressed, out radio, out verified);
                Console.WriteLine("button=" + pressed + " verification=" + verified + " hr=0x" + hr.ToString("X8", CultureInfo.InvariantCulture));
                return hr == 0 && pressed == 101 && !verified ? 0 : 1;
            }
            finally
            {
                for (int i = 0; i < 2; i++) Marshal.DestroyStructure(IntPtr.Add(buttons, i * buttonSize), typeof(UsageBar.Native.TASKDIALOG_BUTTON));
                Marshal.FreeHGlobal(buttons);
            }
        }
    }
}
```

- [x] **Step 8: 실제 앱 확인 (Nas와)** — 실제 `~/.claude/settings.json`을 건드리지 않도록 임시 설정 폴더로 실행한다. 데이터 폴더(백업·config.json)는 `CLAUDE_CONFIG_DIR`과 상관없이 실제 `%LOCALAPPDATA%\UsageBar`를 쓰므로 먼저 두 가지를 확인한다.
  1. UsageBar가 떠 있지 않아야 한다: `tasklist //FI "IMAGENAME eq UsageBar.exe"` → "실행 중인 작업이 없습니다". 떠 있으면 메뉴 → 종료로 끝낸다. 떠 있는 채로 실행하면 두 번째 실행이 되어, 실제 settings.json을 대상으로 하는 기존 프로세스의 메뉴가 열린다.
  2. `%LOCALAPPDATA%\UsageBar\backups\settings.json.original`이 있는지 본다. 없으면 실습 중 처음 연결할 때 임시 settings.json 내용이 "처음 원본"으로 보관되므로(5.1 4), 실습이 끝나면 그 파일을 반드시 지운다(진짜 원본은 실제 settings.json을 처음 연결할 때 보관된다).

```bash
T="$(cygpath -u "$TEMP")/usagebar-t7"; mkdir -p "$T/claude"
printf '{\n  "statusLine": {\n    "type": "command",\n    "command": "node ~/.claude/statusline.js"\n  }\n}\n' > "$T/claude/settings.json"
CLAUDE_CONFIG_DIR="$(cygpath -w "$T/claude")" dist/UsageBar.exe
```

  확인:
  - 메뉴가 6.5 순서이고, 상태에 맞는 연결 항목 하나만 보인다.
  - 연결 → 확인 창(대상 경로·지금 명령·바뀔 명령·백업 폴더) → 연결: 임시 settings.json이 `{ "<exe>" --tee || cat; } | node …` 형태가 되고, 메뉴는 "연결 해제", 툴팁은 연결됨 문구가 된다. 백업은 실제 데이터 폴더(`%LOCALAPPDATA%\UsageBar\backups`)에 생기므로 Nas에게 먼저 알린다.
  - 해제 → 원문으로 돌아온다(글자까지 같은지 `diff`).
  - 임시 settings.json의 명령을 `a && b`로 바꾼 뒤 연결하면 안내 창에 명령이 보인다.
  - 표시 초기화, 설정 파일 열기, 데이터 폴더 열기, 정보가 동작한다.
  - 자동 실행 체크·해제: 실제 HKCU Run에 쓴다. Nas 확인 뒤 하고 끝나면 해제한다.
  - 첫 실행: Nas 확인 뒤 config.json을 지우고 같은 명령으로 실행하면 안내 창이 뜬다(확인란 기본 체크). "나중에" + 체크 해제로 닫는다.
  - 두 번째 실행으로 연 메뉴에서도 같은 동작을 한다. 메뉴가 열린 채로 한 번 더 실행해도 메뉴가 겹쳐 뜨지 않는다.
  - 보조 모니터의 미니 창에서 메뉴를 열었을 때 대화상자가 그 모니터에 뜬다.
  - 끝나면 임시 폴더를 지운다. 확인 2에서 original이 없었으면 실습이 만든 `backups\settings.json.original`을 지운다. 시각이 붙은 시험 백업도 정리할지 Nas에게 묻는다.
  - 결과(2026-12-17): 임시 설정 폴더로 실행했다(실행 전 UsageBar 없음, backups 폴더 없음, HKCU Run 값 없음). 모두 정상(Nas 확인).
    - 첫 실행 안내(확인란 기본 체크, [연결] [나중에]) → 체크를 끄고 나중에 → 자동 실행 값이 생기지 않았다.
    - 메뉴가 6.5 순서였다. 표시 초기화는 확인 창 없이 `--`가 되고, 툴팁은 "우클릭 → statusline 연결"이 됐다.
    - 연결: 확인 창이 메뉴를 연 보조 모니터에 떴고, 대상 경로·지금 명령·바뀔 명령·백업 폴더가 보였다. 성공 알림은 없었고, 툴팁이 연결됨 문구로, 메뉴가 연결 해제로 바뀌었다. 백업은 `settings.json.original`과 시각 백업이 생겼다.
    - 해제: 원문과 바이트까지 같아졌고, 해제 직전 상태의 시각 백업이 하나 더 생겼다.
    - `a && b`: 경고 안내 창에 명령이 보였고, 파일과 백업은 바뀌지 않았다.
    - 자동 실행: 켜면 HKCU Run에 `"C:\project\code-usage-taskbar\dist\UsageBar.exe"`가 생기고, 끄면 지워졌다. StartupApproved는 건드리지 않았다.
    - 설정 파일 열기, 데이터 폴더 열기, 정보가 동작했다. 1.5초 간격으로 두 번 더 실행하면 메뉴가 하나만 떴고, 그 메뉴의 정보도 동작했다.
    - error.log에 새 줄이 없었다. 끝난 뒤 usage.json을 되돌렸고(sha1·수정 시각 같음), 시험이 만든 backups 폴더(original 포함)와 임시 폴더를 지웠다. config.json은 기본값이다.
- [x] **Step 9: 검토** (공통). 검토 초점: 5.1·5.2 순서와 안내, C2·C7·C8·C9 검토에서 넘어온 처리, 확인 2~6·11, 대화상자를 겹쳐 띄우지 않는지, 파일·레지스트리 작업이 백그라운드인지, 문자열의 한/영 대응.
  - 반영(Nas 결정 2026-12-17):
    - 대화상자가 떠 있는 동안 온 우클릭·두 번째 실행은 그 대화상자를 앞으로 가져온다(TaskDialog 콜백 `TDN_CREATED`로 창을 기억, 설계서 6.5). 실제 앱에서 정보 창을 다른 창 뒤로 보낸 뒤 우클릭과 두 번째 실행 모두 앞으로 나오는 것을 Nas가 확인했다.
    - 표시 초기화는 데이터 폴더가 없으면(`DirectoryNotFoundException`) 성공으로 본다.
    - settings.json이 없으면(새로 만듦, 백업 없음, 5.1 4) 연결 확인 창에 백업 문구를 넣지 않는다.
    - 테스트 assert 추가: 느슨한 JSON으로 연결·해제, 해제 쪽 잠김, UsageBar만 실행하던 statusline 해제(`NewCommand` null). 경로에 쓸 수 없는 글자는 `File.Exists`가 false로 넘겨 BadConfigDir이 되지 않으므로 넣지 않았다(실제 앱에서는 `ClaudeConfigDir`이 먼저 걸러 내고, 기존 assert가 다룬다).
    - 설계서 3장 소스 표의 AppMenu·Localization 의존을 보완했다.
    - 그대로 둔 것: 강제 상태 확인이 2초 확인과 겹치면 건너뛰는 일(수 ms 틈, 2초 안 자동 회복, 고치려면 T6 코드를 바꿔야 함).
- [x] **Step 10: 마무리** — 커밋 메시지 예:

```
feat: 우클릭 메뉴와 연결·해제 대화상자 추가(T7)

- AppMenu: 6.5 메뉴, 연결·해제·다시 연결 흐름(읽기 → Git Bash → 계획 → 확인 → 백업·저장), 자동 실행, 열기, 표시 초기화, 정보
- 첫 실행 안내(6.6, 자동 실행 확인란 기본 체크), TaskDialogIndirect 대화상자(떠 있는 동안 우클릭·두 번째 실행은 그 창을 앞으로)
- Localization: 메뉴·대화상자 한/영 문구, 테스트 7개, spikes/DialogCheck
```

---

## T8. 수동 테스트

> Nas 결정(2026-12-17): 지금 함께 하지 않고, Nas가 실제로 쓰면서 확인한다. 문제가 보이면 그때 개선 작업으로 고친다(설치 위치 실행 시간 다시 재기도 같이 미룬다). 아래 단계와 표는 그때 쓰도록 남겨 둔다.

12.2 체크리스트 전부를 Nas와 함께 확인하고 결과를 아래 표에 적는다. 장비가 없어 확인하지 못한 항목은 "확인 못 함"과 이유를 적는다. 이상이 보이면 Nas에게 보고하고, 고칠지는 Nas가 정한다. 고치는 코드는 해당 작업 항목처럼 테스트·검토를 거친다.

- [ ] **Step 1: 설치 위치 준비** — 실행 중인 UsageBar를 끝내고, `dist\UsageBar.exe`를 `%LOCALAPPDATA%\Programs\UsageBar\`(3장 권장 위치)에 복사한다.
- [ ] **Step 2: 실행 시간 다시 재기(C5 검토에서 넘어온 것)** — 실제 usage.json을 다른 이름으로 복사해 두고, 설치 위치의 exe로 C5 Step 6의 시간 측정(Git Bash `time` 20회, `claude-timing.js`)을 한다. 같은 회차에 원래 명령 `cat`만 잰 값도 잰다. 끝나면 usage.json을 되돌리고, 결과를 설계서 13장 9에 적는다.
- [ ] **Step 3: 체크리스트**

| 항목(12.2) | 방법 | 결과 |
|---|---|---|
| Windows 11 24H2 이상 | 장비가 있으면 설치 위치 exe로 자식 창 렌더링과 클릭 뒤 유지 확인(13장 1) | |
| Windows 11 23H2 | 이 PC. 아래 항목 전부 | |
| Windows 10 22H2 | 장비가 있으면. 기준선 출처(error.log의 `baseline from …`)도 기록 | |
| DPI 100%·150%, 실행 중 배율 변경 | 디스플레이 설정에서 배율 변경 → 크기·위치 | |
| 라이트·다크 | Windows 모드 변경(T6 Step 8에서 넘어온 것) | |
| 시간대 변경(6.4) | 설정 → 시간 및 언어에서 시간대 변경 → 툴팁 시각이 바로 바뀌는지(T6 검토에서 넘어온 것) | |
| Windows 10 '작은 작업 표시줄 단추' | 장비가 있으면 → B | |
| 듀얼 모니터(DPI 다름), 연결·분리, 주 모니터 변경, "모든 디스플레이에 작업 표시줄 표시" | 설정 변경 뒤 1~3초 안에 따라오는지 | |
| 가운데·왼쪽 정렬, 앱이 많을 때 A → B → E → 숨김, 세로 작업표시줄 | 앱을 열고 닫으며, 세로는 Windows 10에서 | |
| 탐색기 재시작, 자동 숨김, 전체 화면 앱, 트레이 아이콘 개수 변화 | | |
| 겹침 방식(`--force-overlay`, 확인 7) | 표시, 작업표시줄을 누른 뒤 위로, 전체 화면·자동 숨김에서 숨김 | |
| 첫 실행 안내, 실행 중 exe를 한 번 더 실행해 메뉴 열기 | | |
| 실제 Claude Code에서 연결 → 값 갱신 → 해제 → 기존 statusline 원복, 연결한 채 exe를 지워도 기존 statusline 동작 | 실제 settings.json(Nas 확인 뒤). 지운 뒤 다시 실행하면 "다시 연결 필요"(5.3) | |
| 한글·공백이 든 사용자 경로 | exe를 그런 폴더에 두고 연결·실행 | |
| `/login` 계정 전환 → 표시 초기화 → 새 계정 값 | Nas 결정(2026-12-15)대로 쓰다가 확인해도 된다 | |
| 작업 관리자 '사용 안 함' → 메뉴 해제로 보임 → 켬 → '사용' → 다시 로그인 때 실행 | C9에서 실측하지 못한 '사용 안 함' 값 형식 확인 | |

- [ ] **Step 4: 결과 정리** — 결과 요약을 날짜와 함께 설계서 12.2 끝에 덧붙인다. 확인하지 못한 항목도 이유와 함께 적는다.
- [ ] **Step 5: 검토** — 고친 코드가 있으면 공통 검토를 한다. 결과 기록만 바꿨으면 Nas가 기록을 직접 확인한다(사실 기록이라 3단계 예외와 같은 이유).
- [ ] **Step 6: 마무리** — 커밋 메시지 예:

```
docs: 3단계 수동 테스트 결과 기록(T8)

- 12.2 체크리스트 결과, 설치 위치 실행 시간(13장 9)
```

---

## 3단계 끝

- [ ] `cmd //c .\\build.cmd && dist/tests.exe` → `132 run, 0 failed`(T1~T8에서 테스트가 늘었으면 그 수).
- [ ] 전체 계획의 T1~T8이 모두 체크되었는지 확인하고 R0(4단계 세부 계획 작성)으로 넘어간다.
