# 새 디자인 단계 (D)

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`다. 3단계(T1~T7)는 끝났고, 4단계 R1(README)은 이 단계를 마친 뒤 이어서 한다. 작업 항목마다 CLAUDE.md의 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** 미니 창·툴팁·우클릭 메뉴를 새 시안(`docs/superpowers/specs/mockup/v2/`)대로 바꾸고, 왼쪽 클릭으로 여는 사용량 패널을 더한다(설계서 6장 "디자인 변경" 결정 1~17, 6.1~6.8, 7.2.2, 8장, 9장, 11.1).

**기준 값:** 설계서 6장이 원본이다. 설계서에 옮기지 않은 세부 값(요소별 측정 위치 등)은 시안 HTML을 headless Edge로 렌더해서 다시 잰다. 렌더 방법은 아래 "공통 명령"에 있다.

**파일과 맡는 일** (이름은 구현하며 바뀔 수 있고, 바뀌면 이 표와 설계서 3장을 맞춘다)

| 파일 | 맡는 일 | 작업 항목 |
|---|---|---|
| `src/Fonts.cs` | 역할·굵기별 Windows 기본 글꼴 고르기, 글자 묶음 나눠 그리기 도우미 | D1 |
| `src/BarPainter.cs` | 미니 창 3종 그리기, 6.3 색, 8장 상태 | D2 |
| `src/BarPlacement.cs`, `src/TaskbarHost.cs`, `src/BarWindow.cs` | 새 폭·높이 규칙, 자물쇠 폭 변화, 호버·왼쪽 클릭 | D3 |
| `src/PopupWindow.cs` | 툴팁·메뉴·패널이 함께 쓰는 위쪽 창(직접 그리는 레이어드 창, 그림자 포함), 위치 잡기, 바깥 클릭 닫기 | D4 |
| `src/TooltipCard.cs` | 툴팁 내용과 그리기(6.4) | D4 |
| `src/MenuWindow.cs` | 직접 그린 메뉴(6.5), 키보드 조작 | D5 |
| `src/PanelModel.cs`, `src/PanelWindow.cs` | 패널 상태별 내용(순수 로직)과 그리기·열기·닫기(6.7) | D6 |
| `src/Animation.cs` | 시간 곡선, 애니메이션 효과 설정 확인(6.8) | D7 |
| `src/Localization.cs` | 패널·툴팁 한/영 문구 | D4~D6 |
| `spikes/RenderSheet.cs` 등 | 형태 × 상태 × 테마 × 배율 그림 확인 도구 | D2, D4~D6 |

**방식:** 순수 로직(색 단계, 폭, 상태별 문구, 패널 상태 우선순위, 시간 곡선)은 테스트를 먼저 쓴다. 화면은 RenderSheet 그림과 실제 작업표시줄에서 Nas와 함께 확인한다.

**공통 명령 (Git Bash, 레포 루트):**
- 빌드·테스트는 3단계와 같다. `cmd //c .\\build.cmd` → `[build] ok`, `dist/tests.exe` → `N run, 0 failed`. 확인 도구는 `(cd spikes && cmd //c .\\build.cmd)` → `[spikes] ok`.
- 시안 렌더: `"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --user-data-dir=<스크래치>/edge --window-size=900,1000 --force-device-scale-factor=1 --virtual-time-budget=4000 --screenshot=<스크래치>/<이름>.png "file:///$(pwd -W)/docs/superpowers/specs/mockup/v2/stitch_claude_usage_taskbar_ui/<폴더>/code.html"`
  - `$(pwd -W)`는 Git Bash에서 레포 루트의 Windows 경로(예: `C:/project/2026/code-usage-taskbar`)다. PC마다 레포 위치가 달라도 그대로 쓴다(2026-12-20).
  - 웹 글꼴을 받으려면 인터넷이 필요하다.
  - 결과는 레포 밖 스크래치 폴더나 `spikes/bin/`(커밋하지 않음)에 둔다.

**실제 데이터:** 화면 확인은 3단계 T6·T7처럼 임시 `CLAUDE_CONFIG_DIR`과, 실제 usage.json을 백업한 뒤 넣는 예시 값으로 한다. 실제 파일을 바꾸기 전에 Nas에게 알린다.

**작업 항목 공통 마지막 두 단계:** 3단계 문서와 같다(검토: reviewer → review-checker → Nas 보고. 마무리: 체크, 계획 코드 동기화, 커밋 메시지).

---

## D0. 계획 확인

- [x] **Step 1:** 설계서 6장 "디자인 변경" 결정 1~17과 6.1~6.8·7.2.2·8장·9장·11.1 재작성을 Nas가 확인한다(Nas 결정을 옮긴 작업이라 3단계 검토 대신 Nas 확인).
- [x] **Step 2:** 16장 10번(패널·툴팁·메뉴 배경 그리는 방식)을 Nas가 정한다. → 2026-12-17 (가) 직접 그리기(레이어드 창, 배경 흐림 없음, 설계서 6장 결정 9).
- [x] **Step 3:** 이 계획을 Nas가 확인한다(2026-12-17). 마무리.

## D1. 글꼴

권장 노력: **high**(새 빌드 리소스, 브리지 경로 영향 확인). 2026-12-18 기본 글꼴로 바꾼 뒤의 다시 구현은 medium.

- [x] **Step 1~5 (첫 구현, 2026-12-17): 웹 글꼴 넣기** — JetBrains Mono v2.304(Medium·SemiBold)와 Pretendard v1.3.9(Regular·Medium·SemiBold) TTF를 받아 `/resource`로 exe에 넣고 `PrivateFontCollection.AddMemoryFont`로 불렀다.
  - 측정: exe 123,392 → 8,777,728바이트. 브리지 반복 중앙값 차이 3~6ms. 상주 메모리는 고친 방식으로도 약 +9MB.
  - 발견: 테스트에서 그리기 테스트(BarPainterTests) 뒤에 넣으면 GDI+가 예외 없이 글꼴을 빠뜨리는 일이 있어 다시 넣기가 필요했다.
  - 검토(reviewer, review-checker, 검증 에이전트): 메모리 두 벌, 역할 안 글꼴 섞임, 로그 교체 때 테스트 실패 가능, OFL 배포 조건 등 9개.
- [x] **Step 6: Nas 결정(2026-12-18)** — 세 안(전부 기본, 숫자만 넣기, 전부 넣기)을 같은 GDI+ 그리기로 그린 비교 그림을 보고, 차이가 크지 않아 **전부 Windows 기본 글꼴**로 정했다(설계서 6장 결정 8·12, 11.1).
  - `assets/fonts/`와 `build.cmd`의 `/resource` 줄, `GuiApp.Run`의 글꼴 불러오기를 되돌렸다. 위 검토 지적은 글꼴을 넣지 않으면서 모두 없어졌다.
- [x] **Step 7: 다시 구현** — `src/Fonts.cs`(`FontSet`): 숫자 Consolas, 한글 맑은 고딕, 라벨 Segoe UI Variable(없으면 Segoe UI). Consolas·맑은 고딕은 600 이상 Bold. 한글 묶음 나누기(`SplitRuns`). `FontSet.Current`는 처음 쓸 때 만든다.
  - 테스트 `tests/FontsTests.cs` 9개: 역할별 이름, 굵게 규칙, 픽셀 단위 글꼴 만들기, 실제 라벨 글꼴, 없는 이름 판단, 없는 글꼴이면 숫자 고정폭 대체, Windows 11/10 라벨 글꼴, 한글 묶음 나누기.
  - 결과(2026-12-18): 빌드 경고 없음, 141개 통과(3번 연속, 검토 반영 뒤). exe 125,440바이트. LoadCheck 목록은 T0와 같고 종료 코드 0.
- [x] **Step 8: 검토, 마무리** — reviewer 낮음 4건, review-checker 판단 뒤 Nas 결정(2026-12-18): 없는 글꼴이면 숫자는 `GenericMonospace`(Courier New)로 대체하고 기록하지 않음(11.1), 테스트 3개 추가(실제 라벨 글꼴, 없는 이름, 고정폭 대체), 12.2 폭 확인 줄 바로잡음. 실험으로 GDI+가 글꼴에 없는 한글을 다른 한국어 글꼴로 대신 그리는 것을 확인했다. 맑은 고딕이 아닐 수 있으므로 D2에서 한글 묶음을 꼭 나눠 그린다.

## D2. 미니 창 그리기

권장 노력: **max**(그리기 전체를 새로 쓰고 상태 조합이 많다).

- [x] **Step 0: 정해지지 않은 값 (Nas 결정, 2026-12-18)** — 좁음의 세로 막대는 라벨·강조 색(라이트 시안 `3_2`), 두 한도가 모두 값 없음·N/A일 때만 회색 알약(추정값은 평소), 보통·좁음의 N/A는 사용률 글자보다 0.5px 작게, 한도 도달이면 다크의 5시간 남은 시간 `#FFD1D1`. 모두 추천안대로, 설계서 6.1·6.3에 반영.
- [x] **Step 1: 실패하는 테스트** — `tests/BarPainterTests.cs`를 새 규칙으로 바꾼다.
  - 한도별 단계: 평소·위험·한도 도달·추정값, `danger` 경계, 79.6 → 79 평소
  - 알약 단계는 두 한도 중 더 나쁜 쪽을 따른다.
  - 형태별 폭 171/191, 122/140, 61
  - 알약 높이 규칙(40px 미만이면 −6px)
  - 상태별 글자(`--`, `N/A`, `0%`, `—`)
  - 결과: `UsageFormatterTests`(단계 경계, 상태별 값)와 `BarPlacementTests`(새 형태 이름·폭, 높이 30px)도 함께 바꿨다. 형태 이름이 바뀌어 컴파일이 깨지는 것을 먼저 확인했다.
- [x] **Step 2: 구현**
  - `BarModel`에 한도별 단계와 알약 단계를 넣는다.
  - `BarPainter`에 넓음·보통·좁음 그리기, 그라데이션 막대, 자물쇠, 회색, 오래됨 50%를 넣는다.
  - 예전 A·B·E 코드와 테스트는 지운다.
  - 결과(2026-12-18): `BarLevel`은 None·Normal·Danger·Limit·Muted(예전 Warn 없앰), `UsageFormatter.View`·`LevelFor`는 `danger`만 받는다. `BarForm`은 Hidden·Narrow·Medium·Wide, `PillLevel`·`LimitColors` 추가, `BarSizes.Width(형태, 자물쇠)`·`PillHeight`·`MinTaskbarHeight`, `BarPainter.Paint(…, hover)`·`HorizontalOverflow`·`VerticalOverflow`. 글꼴은 `FontSet.Current`(D1).
  - 형태 이름이 바뀌어 `BarPlacement`도 함께 고쳤다: 넓음 → 보통 → 좁음, 작업표시줄 30px 미만이면 숨김(7.2.2). 자물쇠로 늘어나는 폭과 그때 다시 배치하는 일은 D3에 남겼다(그 전까지 100%일 때 알약 왼쪽 20px가 잘릴 수 있다). 호버는 `Paint` 인자로만 넣고 연결은 D3에서 한다.
  - 시안과 나란히 보니 값 없음·N/A의 5h 값이 시안(`3_1`·`4_n_a`)처럼 열 오른쪽 끝에 있어야 해서 맞췄다(테스트 `NoValueSitsAtTheColumnEnd`).
  - 빌드 경고 없음, 테스트 150개 통과. 확인 도구 `spikes/BarCheck`는 `--form W|M|N`·`--five`·`--seven`·`--hover`로 바꿨다.
- [x] **Step 3: RenderSheet** — 형태 3종 × 8장 상태 × 다크·라이트 × 100·125·150·175%를 한 장에 그린다. 시안 렌더와 나란히 비교해 Nas가 본다.
  - `spikes/bin/RenderSheet.exe <출력> <시안 렌더 폴더>` → 배율마다 `render-100.png` 등, 작업표시줄 30px `render-30px.png`, 시안 비교 `compare.png`(시안 14곳, 2배), 넘침 측정 `fit.txt`.
  - 시안과 다른 점: 라벨 5h·7d가 조금 가늘다(브라우저는 ClearType·광학 크기 조정, 다크 시안은 HTML 부산물로 Arial). 글자 맞춤(AntiAliasGridFit)을 시험했지만 차이가 거의 없어 AntiAlias를 유지했다. 숫자는 Consolas라 JetBrains Mono보다 좁다(D1 결정).
- [x] **Step 4: 글자 잘림 확인** — `100%`·`N/A`·`1h20m`이 열 안에 들어가는지 배율마다 잰다. 넘치면 멈추고 Nas에게 묻는다.
  - 결과(2026-12-18, `fit.txt`): 넓음·좁음은 모든 배율·상태에서 들어간다. 보통은 5시간이 100%이고 남은 시간이 있을 때 두 줄 묶음(104px)을 1.7px(100%)~3.0px(175%) 넘는다(오른쪽 여백 8px 안, 알약 밖으로는 안 나감). 작업표시줄 30px(알약 24px)에서는 보통의 두 줄(23px)이 알약 안쪽(22px)을 1px 넘는다(글자 모양은 안에 들어감). → Nas에게 물음.
  - 2026-12-18 여기서 세션을 마쳤고, 2026-12-20 다른 PC에서 `2026-12-18-d2-handoff.md`로 이어 갔다. 확인 그림을 다시 만들었고 측정값은 같았다.
  - Nas 결정(2026-12-20): 두 곳 모두 (가) 그대로 두기. 설계서 6.1 보통에 반영.
- [x] **Step 5: 검토, 마무리** (2026-12-20, 집 PC)
  - 검토: reviewer는 높음·중간 없이 낮음 6건을 냈고, review-checker가 판단했다. 둘 다 사용자 statusline·settings.json 손상이나 정책 위반은 찾지 못했다. LoadCheck는 이 PC에 `%LOCALAPPDATA%\UsageBar`가 생기므로 다시 돌리지 않았다(회사 PC에서 같은 코드로 확인함, 코드로도 브리지 경로가 Drawing·WinForms를 타지 않음을 확인).
  - Nas 결정(2026-12-20, 모두 추천안)과 반영:
    1. 30px 숨김 기준은 배율을 곱한 뒤 내린다(`BarSizes.MinTaskbarHeightAt`, 125% 37px·175% 52px). Windows 10 '작은 작업 표시줄 단추'의 125%·175% 실제 높이를 몰라 어느 쪽이어도 보이게 한다. 반올림하면 37px 작업표시줄에서 숨는데, 이는 30px 숨김을 D2로 앞당기며 생긴 위험이었다(예전 코드는 E 높이 26px 기준이라 보였다). 설계서 7.2.2·12.1, 테스트 `TaskbarHeightLimitRoundsDown`. 가장 낮은 높이에서 보통의 세로 넘침은 125% 2.25px, 175% 2.75px가 됐다(글자 모양은 알약 안, 설계서 6.1 기록 고침).
    2. `ThemeColorsFollowSpec`를 6.3 표(막대와 라벨 색, 글자색, 막대 바탕, 알약 배경·테두리, 호버)와 6.1 구분선을 칸마다 확인하는 표 형태로 다시 썼다.
    3. 제품 코드에서 쓰지 않는 `WindowView.Gray`와 그 테스트 4줄을 지웠다(글자색은 `TextColorsFollowStateTable`이 확인).
    4. `BarPainter.Paint`는 그리다 예외가 나면 비트맵을 해제하고 다시 던진다. `TextFonts`는 그대로 둔다.
    5. 설계서에 남은 예전 형태 이름 세 곳(7.2.2 "최소형", 12.2 "압축형 → 최소형", 6.1 "넓음(기본형)")을 고쳤다.
    6. `MinGap` 주석에 시안 근거(넓음이 있는 13개 파일 중 11개가 5px, 한도 도달 2개만 4px, 결정 14)를 적고, 설계서 6.1 자물쇠 색을 "6.3 한도 도달의 라벨·강조 색"으로 보충했다.
    7. 공통 명령의 시안 렌더 경로를 `$(pwd -W)`로 바꿨다(PC마다 레포 위치가 다름).
  - RenderSheet: `fit.txt`의 30px 줄을 배율별 가장 낮은 높이(내림)로 재고, 그 높이의 그림 `render-30px-125.png`·`render-30px-150.png`·`render-30px-175.png`를 더 만든다.
  - 결과: 빌드 경고 없음, 테스트 151개 통과(3번 연속). 인계 문서 `2026-12-18-d2-handoff.md`는 D2를 마쳐 지웠다.

## D3. 배치·호버·클릭

권장 노력: **high**.

- [x] **Step 1: 실패하는 테스트** — `tests/BarPlacementTests.cs`
  - 새 폭으로 넓음 → 보통 → 좁음 → 숨김이 고르는지 본다.
  - 높이 30px 미만이면 숨기는지 본다(D2에서 새 형태 이름과 함께 먼저 넣음).
  - 자물쇠가 생겨 폭이 바뀌면 다시 고르는지 본다.
  - 12px 여유 규칙이 유지되는지 본다.
  - 결과(2026-12-20): `LockWidensTheForm`(자물쇠 191/140/61, 경계, 150%), `LockChangeChoosesAgain`(자물쇠가 생기면 작은 단계로, 없어지면 12px 여유). 새 폭·30px·12px 여유는 D2에서 바꾼 테스트(`FreeWidthBoundaries`, `TaskbarHeightLimitsTheForm`, `TaskbarHeightLimitRoundsDown`, `ReturningToABiggerFormNeedsSlack`)가 이미 확인한다. `PlacementInput.Lock`이 없어 컴파일이 깨지는 것을 먼저 확인했다.
- [x] **Step 2: 구현** — `BarSizes`·`BarPlacement`의 새 값(폭·높이 30px은 D2에서 넣음), 자물쇠 폭 변화 때 다시 배치(`PlacementInput`에 자물쇠, `BarSizes.Width(형태, 자물쇠)`), `BarWindow`의 호버 상태와 왼쪽 클릭 알림(패널은 D6에서 연결), 호버 색 전환(0.18초, D7의 시간 곡선을 쓰되 이 단계는 바로 바뀌게 두고 D7에서 바꿔도 됨).
  - 결과(2026-12-20): `PlacementInput.Lock`을 넣고 `BarSizes.Width(형태, 자물쇠)`로 고른다. `TaskbarHost.Place`가 `state.Model.Lock`을 넘기므로 자물쇠가 생기거나 없어지면 `SetState`에서 다시 고른다(작은 단계로 갈 때는 여유 없이, 큰 단계로 돌아갈 때는 자물쇠 폭 + 12px).
  - `BarWindow`: `WM_MOUSEMOVE`에서 `TrackMouseEvent(TME_LEAVE)`를 걸고 `Hover`를 켠다(걸지 못하면 켜지 않음). `WM_MOUSELEAVE`에서 끈다. 숨길 때도 끈다(알리지 않음). `HoverChanged`를 받은 `TaskbarHost`가 그 작업표시줄의 창만 다시 그린다(그림 key에 호버 포함).
  - 왼쪽 클릭: 이 창에서 누르고 뗐을 때만 `LeftClick`을 알린다(`TaskbarHost.LeftClick`, GuiApp 연결은 D6). 호버 0.18초 전환은 D7, 패널이 열려 있을 때 진하게 두기는 D6에 남겼다.
  - 확인 도구 `spikes/HostCheck`: 우클릭 메뉴 "5h 100% (자물쇠)"로 자물쇠를 켜고 끄며, 왼쪽 클릭은 기록에 남긴다.
  - 빌드 경고 없음, 테스트 153개 통과.
- [x] **Step 3: 실제 작업표시줄 확인 (Nas와)** — 주·보조 작업표시줄, 앱이 많을 때 형태 단계, 호버.
  - 결과(2026-12-20, 집 PC: Windows 11 라이트, 150%, 작업표시줄 72px 하나): HostCheck로 넓음이 앱 단추와 겹치지 않고 붙었다. 우클릭 "5h 100% (자물쇠)"로 빨강·자물쇠·폭 늘어남과 되돌아감을 Nas가 확인했고, 왼쪽 클릭은 기록에 남았다.
  - 호버: Nas가 눈으로 구분하지 못해, 커서를 옮겨 캡처로 쟀다. 올리면 바뀌고 벗어나면 돌아온다. 하지만 라이트 위험 상태라 차이가 약 2/255다(6.3 "+0.08"이 밝은 불투명 배경에서는 거의 보이지 않음). Nas 결정: 그대로 둔다(설계서 6.3에 기록).
  - 앱이 많을 때 형태 단계는 이번 실행에서 기록되지 않아 12.2(실제로 쓰면서 확인)로, 보조 작업표시줄은 이 PC에 없어 회사 PC·실제 사용 때로 넘긴다.
- [x] **Step 4: 검토, 마무리** (2026-12-20, 집 PC)
  - 검토: reviewer는 높음·중간 없이 낮음 5건을 냈고, review-checker가 모두 맞다고 판단했다. 정책 위반이나 사용자 statusline·settings.json 손상은 없다.
  - Nas 결정(2026-12-20, 모두 추천안)과 반영:
    1. 자물쇠가 생기거나 없어져 다시 배치하는 계산은 12px 여유를 보지 않는다(`PlacementInput.LockChanged`, `TaskbarHost` Slot의 `PreviousLock`). 이전에는 빈 자리 171~182px에서 자물쇠가 없어져도 보통에 머물렀다. 설계서 7.2.2, 테스트 `LockChangeChoosesAgain` 고침.
    2. `BarWindow`는 `WM_MOUSEMOVE`마다 벗어남 알림을 다시 건다(메뉴가 알림을 가져가 호버가 남는 일 방지). D5 Step 3에 "메뉴를 닫은 뒤 호버가 남지 않는지" 확인을 더했다.
    3. D6 Step 2에 "패널을 연 미니 창은 열려 있는 동안 호버 색"(6.1)을 더했다.
    4. `OnHoverChanged` 주석을 실제 예외 처리에 맞게, HostCheck 주석을 실제 메뉴 이름에 맞게 고쳤다.
    5. 설계서 12.1 BarPlacement에 자물쇠 규칙을 더했다.
  - 참고: 첫 HostCheck 기록(왼쪽 클릭 9번, 자물쇠 켜기·끄기·켜기)은 호버 확인 실행이 `HostCheck.log`를 덮어써 파일에는 없다. 메인 세션이 첫 실행 직후 읽었다.
  - 결과: 빌드 경고 없음, 테스트 153개 통과(3번 연속).

## D4. 위쪽 창 기반과 툴팁

권장 노력: **max**(새 종류의 창, 레이어드 창에 그림자·둥근 모서리 직접 그리기).

- [x] **Step 0: 정해지지 않은 값 (Nas 결정, 2026-12-20)** — 7개 모두 추천안대로 정했고, 설계서 6.4에 적었다.
  - 남은 시간은 `68% (1h20m)`이다.
  - 위치는 패널과 같다(오른쪽 끝 맞춤, 작업표시줄에서 10px).
  - 기본 툴팁과 같은 지연(더블클릭 시간) 뒤에 뜨고, 벗어나거나 클릭할 때까지 유지한다. 메뉴·대화상자가 떠 있으면 띄우지 않는다.
  - 상태별 카드 구성, 라이트 그림자·구분선, 이름과 값 사이 최소 12px, 새 문구(`5시간 한도`·`7일 한도`·`초기화`, 영어 `5-hour limit`·`7-day limit`·`Resets`).
- [x] **Step 1:** 결정 9(직접 그리기)대로 `PopupWindow`를 만든다(위치 잡기, 모니터·작업 영역 안으로 당기기, DPI, 다크·라이트).
  - `src/PopupWindow.cs`
    - `PopupStyle`: 틀 색과 그림자. 툴팁 다크·라이트.
    - `PopupLayout.Place`: 자리 계산. 작업표시줄 반대쪽에 두고 작업 영역 안으로 당긴다.
    - `PopupPainter`: 카드와 CSS `box-shadow` 같은 그림자를 그린다. 흐림은 상자 흐림 세 번이고, 3 표준편차에서 자르며, 카드 안은 칠하지 않는다.
    - `PopupWindow`: 우리 주인 창이 주인인 최상위 레이어드 창이다. 활성화하지 않고, 툴팁은 마우스를 통과시킨다.
  - `Native.UpdateLayeredAt`(자리 지정), `Native.WorkArea`를 더했다. `BarPainter`의 그리기 도우미는 `internal`로 바꿔 같이 쓴다.
- [x] **Step 2: 실패하는 테스트** — 툴팁 줄 구성(6.4, 8장 상태별 문구), 위치 계산(작업표시줄 반대쪽, 작업 영역 안).
  - `tests/TooltipTests.cs`에 18개를 넣었다.
    - 카드 줄 구성(한/영, 단계별 이름 색, 7일 묶음 간격, 값 표기)
    - 문구 줄 상태, 값 없음·추정값, 마지막 갱신, 문장 속 남은 시간
    - 위치(아래·위 작업표시줄, 자동 숨김, 150%, 작업 영역 밖으로 나갈 때)
    - 틀 색, 그림자 여백, 그림자가 카드 안을 칠하지 않음, 흐림 합 보존
    - 카드 크기(100% 206×133, 150% 309×200, 문구 줄, 마지막 줄 두 개), 긴 내용, 모든 상태 그리기
  - `UsageFormatterTests`의 예전 툴팁 문자열 테스트 4개는 뺐다. 그 문구 규칙은 위 테스트가 대신한다.
  - 결과: `TooltipContent`가 없어 컴파일이 깨지는 것을 먼저 확인했다. 그때 기대값 두 곳(작업 영역보다 큰 카드의 아래 끝, 흐림 대칭 비교의 소수 오차)도 고쳤다.
- [x] **Step 3: 구현** — `TooltipCard`로 Windows 기본 툴팁을 바꾼다. 마우스를 올리면 뜨고, 패널·메뉴가 열려 있으면 띄우지 않는다.
  - `UsageFormatter.TooltipFor`가 카드 내용(`TooltipContent`, `TipRow`)을 만든다. 예전 문자열 툴팁 함수는 없앴다.
  - 문장 속 남은 시간(`1시간 20분 후`)은 패널 경고 띠(D6)가 쓰므로 `RemainingSentence`로 남겼다.
  - `src/TooltipCard.cs`
    - `TooltipPainter`: 시안 실측 치수로 그린다. 줄 상자 15.844px, 기준선 11px, 마지막 줄 상자 13px.
    - `TooltipCard`: 띄우고 닫는다. 지연, 벗어나면 닫기, 누르면 닫기, 막힘, 떠 있는 동안 다시 맞추기.
  - `BarWindow`에서 Windows 기본 툴팁을 뺐다. 누름 알림(`Pressed`)과 보이는 사각형(`Bounds`)을 더했다.
  - `TaskbarHost`는 툴팁 하나를 두고 미니 창의 호버·누름·다시 놓기를 넘긴다. 메뉴·대화상자가 떠 있는 동안은 `TooltipBlocked`로 막는다(`GuiApp.MenuBusy`).
  - 확인 도구
    - HostCheck: 우클릭 메뉴로 툴팁 상태 7가지, 영어, 다크·라이트를 바꿔 본다.
    - RenderSheet: 툴팁 표(`tooltip-100.png` 등)와 시안 비교(`compare-tooltip.png`)를 만든다. 시안 비교 재료는 제목을 뺀 `_2`와 같은 자리의 바탕 그림이다.
  - 결과: 빌드 경고 없음, 테스트 167개 통과, 확인 도구 빌드 됨. 시안 비교에서 카드 크기·테두리·그림자·줄 위치가 시안과 같다. 값 글자가 시안보다 가는 것은 11.1 굵기 규칙(Consolas 400·500은 보통) 때문이다.
- [x] **Step 4: 확인 (Nas와)** — 실제 화면에서 다크·라이트, 상태별 툴팁을 본다.
  - 2026-12-20, 집 PC(Windows 11, 라이트, 150%, 작업표시줄 하나). HostCheck로 확인했다. 앱 단추가 많아 미니 창은 보통 형태였다.
  - Nas가 확인을 마쳤다.
    - 뜨는 시점과 자리, 벗어나면 닫힘, 클릭하면 닫힘, 메뉴가 떠 있는 동안 띄우지 않음
    - 상태별 카드(평소, 위험, 초기화됨 + 값 없음, N/A, 자물쇠), 영어, 다크·라이트
  - 기록: 오류가 없었고 `%LOCALAPPDATA%\UsageBar`도 생기지 않았다.
  - 보조 작업표시줄과 위쪽 작업표시줄은 이 PC에서 볼 수 없어, 회사 PC나 실제 사용(12.2)에서 확인한다.
- [x] **Step 5: 검토, 마무리**
  - reviewer·review-checker 지적은 모두 낮음 6건이었고, Nas가 추천안대로 정했다(2026-12-20).
    - 흐림 값(`정보 없음`·`초기화됨 …`·`no data`)은 문구 글꼴로 그린다(6.4). `ValueFontRuns` 테스트를 더했다.
    - N/A + 경로 불일치는 지금 모양(구분선 없이 문구 줄 두 개)으로 확정하고 8장에 적었다.
    - 툴팁 흐름 테스트는 지금 하지 않는다. 필요하면 D6에서 판단 부분을 떼어 붙인다(D6 Step 2에 적음).
    - 설계서 6.2의 "툴팁의 (1시간 20분 후)"를 "패널 경고 띠의"로 고쳤다. 3장 표와 12.1은 D8 Step 2에서 맞춘다.
    - `PopupWindow.Show`는 레이어드 창 갱신이 실패하면 창을 숨기고 false를 돌려준다. 툴팁은 한 번만 기록하고 닫는다.
    - 마우스가 벗어날 때는 툴팁을 먼저 닫고 미니 창을 다시 그린다.
    - 계획 메모: D5 확인 항목(메뉴를 닫은 뒤 툴팁이 다시 뜨는지), D8 Step 2(미니 창 갱신 실패 처리를 Nas에게 묻기).
  - 결과: 빌드 경고 없음, 테스트 168개를 3번 연속 돌려 모두 통과, 확인 도구 빌드 됨.

## D5. 직접 그린 메뉴

권장 노력: **high**.

- [x] **Step 0: 정해지지 않은 값 (Nas 결정, 2026-12-21)** — 5개 모두 추천안대로 정했고, 설계서 6.5에 적었다: 위치는 예전 기본 메뉴와 같게(커서 기준, 넘치면 뒤집기), 폭은 체크 칸을 늘 두고 글자와 `✓` 사이 12px, 키보드(고름 없이 시작, 끝에서 넘어감, Enter 실행, Esc·Alt 닫기, 단축 글자 없음), 마우스(왼쪽·오른쪽 단추를 놓을 때 실행, 구분선·여백은 무시), 움직임 없음.
- [x] **Step 1: 실패하는 테스트** — 메뉴 배치(항목 높이 26, 구분선, 폭은 가장 긴 항목), 키보드 이동(구분선 건너뛰기), 체크 표시.
  - `tests/MenuTests.cs`에 14개: 배치(100%·150%, 최소 폭 186, 실제 글꼴로 잰 가장 긴 항목), 체크 상태와 상관없는 폭, 항목 판정·카드 안 판정, ↑↓ 이동(구분선 건너뛰기, 끝에서 넘어감), 위치(뒤집기, 모니터 안으로 당기기, 왼쪽 모니터), 틀 색, 키보드·마우스 규칙, MenuModel과 같은 항목, 체크·호버 그리기.
  - 결과: `MenuRow`가 없어 컴파일이 깨지는 것을 먼저 확인했다. `System.Windows.Forms.MenuItem`과 헷갈리지 않게 이름을 `MenuRow`로 했다.
- [x] **Step 2: 구현** — `MenuWindow`로 `TrackPopupMenuEx`를 바꾼다. 항목·순서는 `MenuModel` 그대로다. 메뉴 밖 클릭·Esc로 닫고, "한 번에 하나만" 규칙(6.5)을 지킨다.
  - `src/MenuWindow.cs`: `MenuRow`(한 줄), `MenuLayout`(배치·위치·키보드 이동), `MenuState`(키보드·마우스 규칙), `MenuPainter`(그리기, ✓는 Segoe UI Symbol), `MenuWindow`(띄우고 닫기, `Task<int> ShowAsync`).
  - `PopupWindow`에 활성화 모드와 메시지 처리기를 더했다. 메뉴는 키보드를 받으려고 뜰 때 활성 창이 되고, 활성을 잃으면 닫는다. 미니 창은 눌러도 활성 창을 바꾸지 않으므로 `TaskbarHost.Pressed`로 메뉴를 닫는다.
  - `PopupStyle.Menu`(다크 시안 값, 라이트는 패널 라이트), `Native.MonitorAt`(커서 모니터 사각형과 DPI), `BarPainter.DrawCentered`를 `internal`로.
  - 예전 Win32 메뉴(`PopupMenu`, `TrackPopupMenuEx` 등)와 T7 전 임시 메뉴(`ShowExitOnlyMenu`)를 지웠다. HostCheck·BarCheck 우클릭 메뉴도 `MenuWindow`로 바꿨다.
  - RenderSheet: 메뉴 표(`menu-100.png` 등). 첫 줄은 시안 항목으로 그린 비교용이고, 폭 186·여백·구분선·그림자가 시안과 같다. 글자가 시안보다 가는 것은 11.1(기본 글꼴, 400) 때문이다.
  - 결과: 빌드 경고 없음, 테스트 182개 통과(3번 연속), 확인 도구 빌드 됨.
- [x] **Step 3: 확인 (Nas와)** — 우클릭·두 번째 실행·키보드 조작, 다크·라이트. 메뉴를 열고 닫은 뒤 미니 창 호버가 남지 않는지도 본다(D3 검토). 메뉴를 닫은 뒤 커서가 미니 창 위에 그대로 있을 때 툴팁이 다시 뜨는지도 본다(6.4: 클릭한 뒤에는 벗어났다 다시 올라올 때까지 띄우지 않음, D4 검토).
  - 2026-12-21, 회사 PC(작업표시줄 두 개). 실제 앱은 임시 `CLAUDE_CONFIG_DIR`로 띄웠고, `usage.json`·`config.json`은 미리 백업했다. Nas가 확인하고 다음으로 진행했다.
  - HostCheck: 보조 작업표시줄은 넓음, 주 작업표시줄은 빈 자리가 없어 내내 숨김이었다. 메뉴로 테마·자물쇠·툴팁 상태를 바꿔 본 기록이 남았다. 앱이 많을 때 형태가 바뀌는 단계(넓음 → 보통 → 좁음 → 숨김)는 이번에 보지 못해 실제 사용(12.2)에서 본다.
  - 기록: error.log에 새 줄이 없었다(메뉴 그리기·활성 창 실패 없음). 데이터 파일도 바뀌지 않았다.
- [x] **Step 4: 검토, 마무리**
  - reviewer 11건을 review-checker가 판단했고(모두 낮음), Nas가 추천안대로 정했다(2026-12-21).
    - 활성 창이 되지 못하면 그대로 띄워 둔다. 메뉴를 누르면 그때 활성 창이 된다. 바로 닫으면 두 번째 실행으로 연 메뉴를 못 쓴다(6.5).
    - ✓는 Segoe UI Symbol(실측: 다른 세 글꼴에 ✓ 없음, 11.1·6.5). F10 닫기는 뺐다(결정은 Esc·Alt).
    - 열린 채 미니 창을 우클릭하면 닫히고 그 자리에 다시 열린다(6.5). spikes의 실행될 일 없는 `menu.Visible` 검사를 지웠다.
    - 그림자 클릭은 D6에서 패널과 함께 정한다(D6 Step 2에 적음). 3장 표·12.1은 D8 Step 2에서 맞춘다(D8 Step 2에 적음).
    - 고친 것: 폭에 틀 여백을 그릴 때와 같은 정수로 더해 150%·175%에서도 글자와 ✓ 사이가 12px×배율 이상(테스트 `CheckGapAtEveryScale`), ✓ 글꼴 패밀리 해제, 그리기 실패 기록을 원인별로 한 번만(TooltipCard와 같게), 커서가 그대로인 이동 알림은 무시.
    - 창을 띄우는 MenuWindow 흐름 테스트는 넣지 않았다(CI에서 활성 창 전환이 불안정하고 D4 전례와 같다. 판단 로직은 `MenuState` 테스트가 덮는다).
  - 결과: 빌드 경고 없음, 테스트 183개를 3번 연속 돌려 모두 통과, 확인 도구 빌드 됨. 인계 문서 `2026-12-20-d5-handoff.md`는 D5를 마쳐 지웠다.

## D6. 패널

권장 노력: **max**(새 기능, 상태 조합과 창 동작이 많다).

- [ ] **Step 1: 실패하는 테스트** — `tests/PanelModelTests.cs`
  - 상태 우선순위(6.7 표)
  - 부제·칩·경고 띠·정보 칸 문구와 `{한도}`·`{danger}`·`{staleMinutes}` 채우기
  - "정상"과 "주의 단계"(`warn`)
  - 경로 불일치 줄
- [ ] **Step 2: 구현** — `PanelModel`(순수 로직), `PanelWindow`(그리기, 왼쪽 클릭 열기·닫기, 바깥 클릭·Esc·창 전환 닫기, 위치, 열려 있는 동안 다시 그리기, 톱니 → 메뉴).
  - 패널을 연(누른) 미니 창은 패널이 열려 있는 동안 호버 색으로 둔다(6.1, 그림 key에 넣는다, D3에서 넘김).
  - 패널이 떠 있으면 툴팁을 막는다(`TaskbarHost.TooltipBlocked`). 이때 툴팁 흐름(지연, 클릭 뒤 안 띄움, 막힘)이 복잡해지면 `TooltipCard`의 판단 부분을 떼어 테스트를 붙인다(D4 검토, Nas 결정).
  - 그림자 클릭을 Nas와 정한다(D5 검토에서 넘김). 지금 메뉴는 그림자가 보이는 곳(알파 > 0)을 누르면 닫히기만 하고 클릭이 아래 창에 가지 않는다. 알파 0인 곳은 아래 창에 간다. 패널은 그림자가 더 커서 같은 문제가 커진다. 그대로 둘지, 그림자를 마우스를 통과시키는 별도 창으로 나눌지 메뉴와 함께 정한다.
- [ ] **Step 3: RenderSheet에 패널 상태별 그림 추가** — 시안 렌더와 나란히 비교한다.
- [ ] **Step 4: 확인 (Nas와)** — 실제 화면에서 상태별 패널, 주·보조 모니터, 작업표시줄 위치.
- [ ] **Step 5: 검토, 마무리**

## D7. 애니메이션

권장 노력: **high**.

- [ ] **Step 1: 실패하는 테스트** — 시간 곡선 `cubic-bezier(0.16, 1, 0.3, 1)` 값, 진행률 → 투명도·위치(·크기), 애니메이션 효과가 꺼져 있으면 바로 끝.
- [ ] **Step 2: 구현** — 패널 열기·닫기(0.2초), 미니 창 호버(0.18초). 그리는 동안만 타이머를 돌린다.
- [ ] **Step 3: 확인 (Nas와)** — 움직임, Windows 애니메이션 효과 끔 설정.
- [ ] **Step 4: 검토, 마무리**

## D8. 마무리 정리

권장 노력: **medium**.

- [ ] **Step 1:** 영어 문구를 점검한다(`language: en`으로 화면 확인).
- [ ] **Step 2:** 설계서 3장 소스 표, 12장 테스트 목록, 이 문서를 실제 파일에 맞춘다.
  - D4 검토에서 넘긴 것: 3장 표에 `PopupWindow`·`TooltipCard` 줄을 넣고 BarWindow의 "툴팁"을 뺀다. 12.1에 툴팁 줄(줄 구성, 위치, 그림자, 카드 크기, 값 칸 글꼴)을 넣는다.
  - D5 검토에서 넘긴 것: 3장 표에 `MenuWindow` 줄을 넣고, BarWindow의 "팝업 메뉴"를 빼고, AppMenu 의존을 "BarWindow(주인 창·팝업 메뉴)"에서 MenuWindow로 바꾼다. 12.1에 메뉴 줄(배치, 위치, 키보드·마우스 규칙, 틀 색, 체크·호버 그리기, 배율별 ✓ 간격)을 넣는다.
  - 미니 창(`BarWindow`)도 레이어드 창 갱신이 실패하면 예전 그림을 새 자리에 띄운다(D4 검토 참고). 위쪽 창(`PopupWindow.Show`)처럼 실패하면 숨길지 Nas에게 묻는다.
- [ ] **Step 3:** 예전 시안 `mockup/index.html`을 남길지 Nas에게 묻는다.
- [ ] **Step 4:** 4단계 R1(README)로 돌아간다. 먼저 `git stash list`의 "R1 README 작업 (새 디자인 끝나고 재개)"를 `git stash pop`으로 꺼낸다(2026-12-17에 넣음: README 두 개, `docs/images/preview.png`, `spikes/ReadmePreview.cs`, `spikes/build.cmd` 한 줄, 4단계 계획 R1 Step 1 문구). `spikes/build.cmd`가 충돌하면 두 쪽 줄을 모두 남긴다. 그다음 아래를 새 디자인에 맞춘다.
  - README 그림(`spikes/ReadmePreview.cs`, 출력 경로 인자를 필수로)
  - "보이는 것" 절, 색 이름
  - R1 검토 지적 사항 1~9와 상표 문장 결정
- [ ] **Step 5: 검토, 마무리**

## D 단계 끝

D0~D8이 끝나면 4단계 R1부터 다시 진행한다. 첫 배포 전에 할 일로 남겨 둔 것은 다음과 같다.
- R1 검토에서 나온 exe 이름 문제(`UsageBar (1).exe`면 연결 거부): 어느 작업 항목에서 할지 R1 보고 때 정한다.
