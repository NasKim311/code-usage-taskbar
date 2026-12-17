# 새 디자인 단계 (D)

> 전체 계획과 진행 규칙은 `2026-12-14-usagebar.md`다. 3단계(T1~T7)는 끝났고, 4단계 R1(README)은 이 단계를 마친 뒤 이어서 한다. 작업 항목마다 CLAUDE.md의 3단계(구현 → reviewer → review-checker → Nas 보고)를 거친다.

**목표:** 미니 창·툴팁·우클릭 메뉴를 새 시안(`docs/superpowers/specs/mockup/v2/`)대로 바꾸고, 왼쪽 클릭으로 여는 사용량 패널을 더한다(설계서 6장 "디자인 변경" 결정 1~17, 6.1~6.8, 7.2.2, 8장, 9장, 11.1).

**기준 값:** 설계서 6장이 원본이다. 설계서에 옮기지 않은 세부 값(요소별 측정 위치 등)은 시안 HTML을 headless Edge로 렌더해서 다시 잰다. 렌더 방법은 아래 "공통 명령"에 있다.

**파일과 맡는 일** (이름은 구현하며 바뀔 수 있고, 바뀌면 이 표와 설계서 3장을 맞춘다)

| 파일 | 맡는 일 | 작업 항목 |
|---|---|---|
| `assets/fonts/*.ttf`, `assets/fonts/OFL-*.txt` | JetBrains Mono 500·600, Pretendard 400·500·600과 라이선스 | D1 |
| `src/Fonts.cs` | exe 안 글꼴 불러오기, 대체 글꼴, 글자 묶음 나눠 그리기 도우미 | D1 |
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
- 시안 렌더: `"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --user-data-dir=<스크래치>/edge --window-size=900,1000 --force-device-scale-factor=1 --virtual-time-budget=4000 --screenshot=<스크래치>/<이름>.png "file:///C:/project/code-usage-taskbar/docs/superpowers/specs/mockup/v2/stitch_claude_usage_taskbar_ui/<폴더>/code.html"`
  - 웹 글꼴을 받으려면 인터넷이 필요하다.
  - 결과는 레포 밖 스크래치 폴더나 `spikes/bin/`(커밋하지 않음)에 둔다.

**실제 데이터:** 화면 확인은 3단계 T6·T7처럼 임시 `CLAUDE_CONFIG_DIR`과, 실제 usage.json을 백업한 뒤 넣는 예시 값으로 한다. 실제 파일을 바꾸기 전에 Nas에게 알린다.

**작업 항목 공통 마지막 두 단계:** 3단계 문서와 같다(검토: reviewer → review-checker → Nas 보고. 마무리: 체크, 계획 코드 동기화, 커밋 메시지).

---

## D0. 계획 확인

- [x] **Step 1:** 설계서 6장 "디자인 변경" 결정 1~17과 6.1~6.8·7.2.2·8장·9장·11.1 재작성을 Nas가 확인한다(Nas 결정을 옮긴 작업이라 3단계 검토 대신 Nas 확인).
- [x] **Step 2:** 16장 10번(패널·툴팁·메뉴 배경 그리는 방식)을 Nas가 정한다. → 2026-12-17 (가) 직접 그리기(레이어드 창, 배경 흐림 없음, 설계서 6장 결정 9).
- [x] **Step 3:** 이 계획을 Nas가 확인한다(2026-12-17). 마무리.

## D1. 글꼴 넣기

권장 노력: **high**(새 빌드 리소스, 브리지 경로 영향 확인).

- [ ] **Step 1: 받기 (Nas 확인 뒤)** — 공식 배포처에서 받는다.
  - JetBrains Mono: GitHub `JetBrains/JetBrainsMono` 릴리스의 `fonts/ttf/JetBrainsMono-Medium.ttf`, `JetBrainsMono-SemiBold.ttf`, `OFL.txt`
  - Pretendard: GitHub `orioncactus/pretendard` 릴리스의 정적 TTF Regular·Medium·SemiBold, `LICENSE`
  - 파일 크기와 SHA-256을 기록한다.
  - 한글 글꼴이 커서 exe가 수 MB 커진다. 실제 크기를 Nas에게 알린다.
- [ ] **Step 2: 실패하는 테스트** — `tests/FontsTests.cs`
  - 리소스에서 다섯 글꼴을 불러 패밀리 이름과 굵기를 확인한다.
  - 리소스가 없으면 대체 글꼴(Consolas, 맑은 고딕)을 돌려주고 한 번만 기록하는지 확인한다.
  - 한글·숫자가 섞인 글자를 묶음으로 나누는 규칙을 확인한다.
- [ ] **Step 3: `build.cmd`** — `/resource:assets\fonts\…`로 `UsageBar.exe`와 `tests.exe`에 넣는다.
- [ ] **Step 4: `src/Fonts.cs` 구현** — `PrivateFontCollection.AddMemoryFont`로 불러온다. 메모리 수명은 프로세스 끝까지다. GUI를 시작할 때만 부른다.
- [ ] **Step 5: 확인**
  - 빌드·테스트가 통과하는지 본다.
  - `spikes/LoadCheck`로 브리지 경로가 글꼴·Drawing을 불러오지 않는지 본다(4.3).
  - exe 크기를 기록한다.
- [ ] **Step 6: 검토, 마무리**

## D2. 미니 창 그리기

권장 노력: **max**(그리기 전체를 새로 쓰고 상태 조합이 많다).

- [ ] **Step 1: 실패하는 테스트** — `tests/BarPainterTests.cs`를 새 규칙으로 바꾼다.
  - 한도별 단계: 평소·위험·한도 도달·추정값, `danger` 경계, 79.6 → 79 평소
  - 알약 단계는 두 한도 중 더 나쁜 쪽을 따른다.
  - 형태별 폭 171/191, 122/140, 61
  - 알약 높이 규칙(40px 미만이면 −6px)
  - 상태별 글자(`--`, `N/A`, `0%`, `—`)
- [ ] **Step 2: 구현**
  - `BarModel`에 한도별 단계와 알약 단계를 넣는다.
  - `BarPainter`에 넓음·보통·좁음 그리기, 그라데이션 막대, 자물쇠, 회색, 오래됨 50%를 넣는다.
  - 예전 A·B·E 코드와 테스트는 지운다.
- [ ] **Step 3: RenderSheet** — 형태 3종 × 8장 상태 × 다크·라이트 × 100·125·150·175%를 한 장에 그린다. 시안 렌더와 나란히 비교해 Nas가 본다.
- [ ] **Step 4: 글자 잘림 확인** — `100%`·`N/A`·`1h20m`이 열 안에 들어가는지 배율마다 잰다. 넘치면 멈추고 Nas에게 묻는다.
- [ ] **Step 5: 검토, 마무리**

## D3. 배치·호버·클릭

권장 노력: **high**.

- [ ] **Step 1: 실패하는 테스트** — `tests/BarPlacementTests.cs`
  - 새 폭으로 넓음 → 보통 → 좁음 → 숨김이 고르는지 본다.
  - 높이 30px 미만이면 숨기는지 본다.
  - 자물쇠가 생겨 폭이 바뀌면 다시 고르는지 본다.
  - 12px 여유 규칙이 유지되는지 본다.
- [ ] **Step 2: 구현** — `BarSizes`·`BarPlacement`의 새 값, 자물쇠 폭 변화 때 다시 배치, `BarWindow`의 호버 상태와 왼쪽 클릭 알림(패널은 D6에서 연결), 호버 색 전환(0.18초, D7의 시간 곡선을 쓰되 이 단계는 바로 바뀌게 두고 D7에서 바꿔도 됨).
- [ ] **Step 3: 실제 작업표시줄 확인 (Nas와)** — 주·보조 작업표시줄, 앱이 많을 때 형태 단계, 호버.
- [ ] **Step 4: 검토, 마무리**

## D4. 위쪽 창 기반과 툴팁

권장 노력: **max**(새 종류의 창, 레이어드 창에 그림자·둥근 모서리 직접 그리기).

- [ ] **Step 1:** 결정 9(직접 그리기)대로 `PopupWindow`를 만든다(위치 잡기, 모니터·작업 영역 안으로 당기기, DPI, 다크·라이트).
- [ ] **Step 2: 실패하는 테스트** — 툴팁 줄 구성(6.4, 8장 상태별 문구), 위치 계산(작업표시줄 반대쪽, 작업 영역 안).
- [ ] **Step 3: 구현** — `TooltipCard`로 Windows 기본 툴팁을 바꾼다. 마우스를 올리면 뜨고, 패널·메뉴가 열려 있으면 띄우지 않는다.
- [ ] **Step 4: 확인 (Nas와)** — 실제 화면에서 다크·라이트, 상태별 툴팁을 본다.
- [ ] **Step 5: 검토, 마무리**

## D5. 직접 그린 메뉴

권장 노력: **high**.

- [ ] **Step 1: 실패하는 테스트** — 메뉴 배치(항목 높이 26, 구분선, 폭은 가장 긴 항목), 키보드 이동(구분선 건너뛰기), 체크 표시.
- [ ] **Step 2: 구현** — `MenuWindow`로 `TrackPopupMenuEx`를 바꾼다. 항목·순서는 `MenuModel` 그대로다. 메뉴 밖 클릭·Esc로 닫고, "한 번에 하나만" 규칙(6.5)을 지킨다.
- [ ] **Step 3: 확인 (Nas와)** — 우클릭·두 번째 실행·키보드 조작, 다크·라이트.
- [ ] **Step 4: 검토, 마무리**

## D6. 패널

권장 노력: **max**(새 기능, 상태 조합과 창 동작이 많다).

- [ ] **Step 1: 실패하는 테스트** — `tests/PanelModelTests.cs`
  - 상태 우선순위(6.7 표)
  - 부제·칩·경고 띠·정보 칸 문구와 `{한도}`·`{danger}`·`{staleMinutes}` 채우기
  - "정상"과 "주의 단계"(`warn`)
  - 경로 불일치 줄
- [ ] **Step 2: 구현** — `PanelModel`(순수 로직), `PanelWindow`(그리기, 왼쪽 클릭 열기·닫기, 바깥 클릭·Esc·창 전환 닫기, 위치, 열려 있는 동안 다시 그리기, 톱니 → 메뉴).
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
- [ ] **Step 3:** 예전 시안 `mockup/index.html`을 남길지 Nas에게 묻는다.
- [ ] **Step 4:** 4단계 R1(README)로 돌아간다. 다음을 새 디자인에 맞춘다.
  - README 그림(`spikes/ReadmePreview.cs`, 출력 경로 인자를 필수로)
  - "보이는 것" 절, 색 이름, 글꼴 라이선스
  - R1 검토 지적 사항 1~9와 상표 문장 결정
- [ ] **Step 5: 검토, 마무리**

## D 단계 끝

D0~D8이 끝나면 4단계 R1부터 다시 진행한다. 첫 배포 전에 할 일로 남겨 둔 것은 다음과 같다.
- R1 검토에서 나온 exe 이름 문제(`UsageBar (1).exe`면 연결 거부): 어느 작업 항목에서 할지 R1 보고 때 정한다.
