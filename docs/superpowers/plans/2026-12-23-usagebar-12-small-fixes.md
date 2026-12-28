# UsageBar 12단계: 작업표시줄 기록·메뉴 상태 작은 수정(전체 검토 C4·E2·C9)

> 작업 방식은 레포의 `CLAUDE.md`를 따른다(구현 → reviewer → review-checker → Nas 보고 → 결정 반영 → 커밋 메시지).

- 근거: v0.1.3 전체 검토(8단계 계획 "나중에"). Nas 결정(2026-12-23, 추천대로): C4 → E2 → C9 순서로 항목마다 3단계를 거친다. 설계 변경은 없다. 테스트 보강(D4·D5·D6·E4)은 13단계, A8·E8은 고치지 않음.

- [x] **Step 1: C4 보조 작업표시줄 기록 상태** — 7.2.1 기록 상태(대체 경로 출처, UIA 실패 시작)가 보조 작업표시줄 전체에 하나뿐이라 모니터 3대 이상에서 error.log에 같은 기록이 반복된다. 작업표시줄마다 둔다(다시 만들어도 같은 작업표시줄이면 다시 쓰지 않음, 사라진 작업표시줄은 잊음).
  - 구현: `ScanLogBook`(작업표시줄 핸들 키, `SourceChanged`·`UiaStarted`·`Keep`)을 `TaskbarHost`에 두고 `Rebuild`에서 사라진 작업표시줄을 잊음. 테스트 `TaskbarHostTests.ScanLogsOncePerTaskbar`. 빌드·spikes ok, 테스트 299개 3회 통과.
  - 검토 반영(Nas 결정 2026-12-23, 추천대로): ① 테스트가 Keep의 출처 잊기를 확인하도록 B도 같은 대체 경로로 바꿔 둔 뒤 Keep(변이 셋 — 한 상태 공유, Keep이 출처를 안 잊음, Keep이 UIA 실패를 안 잊음 — 모두 실패 확인) ② 탐색기 재시작·모니터 재연결로 핸들이 바뀌면 한 번 더 쓰는 동작은 그대로 두고 주석에 밝힘 ③ `ScanLogBook`을 `TaskbarHost` 머리 주석 앞으로 옮김 ④ 설계서 12.1 TaskbarHost 항목에 테스트 덧붙임. 테스트 299개 3회 통과.
- [x] **Step 2: E2 메뉴 뒤 상태 다시 읽기** — 연결·해제 뒤의 상태 다시 읽기(`RefreshStateAsync(true)`)가 진행 중인 2초 점검과 겹치면 버려져 메뉴 상태가 최대 2초 늦게 바뀐다. 겹치면 끝난 뒤 한 번 더 읽는다.
  - 구현: 판단을 `RefreshGate`(`TryStart(force)`·`Again()`·`Done()`)로 떼어 `GuiApp.RefreshStateAsync`가 do-while로 씀. 읽는 중 온 2초 점검은 예전처럼 버리고, 강제 읽기는 여럿이 와도 끝난 뒤 강제로 한 번 더. 읽다 끝나면(예외·종료) 남은 강제 읽기는 버림(다음 2초 점검이 맞춤). 테스트 `GuiAppTests.ForcedRefreshDuringACheckRunsAgainAfterIt`(RefreshGate 안 변이 넷 실패). 빌드·spikes ok, 테스트 300개 3회 통과.
  - 검토 반영(Nas 결정 2026-12-28, 추천대로): ① 반복을 `RefreshGate.RunAsync(force, readOnce)`로 옮겨(readOnce가 false면 멈춤) 가짜 읽기로 테스트 `RefreshLoopReadsAgainForcedAndStopsWhenAsked`(두 번째 읽기 강제·횟수·종료 뒤 멈춤·예외 뒤 문 풀림; 변이 넷 — 두 번째를 강제로 안 함, 다시 읽지 않음, 종료여도 계속, 문을 안 풂 — 모두 실패) ② 주석을 "settings.json 연결 상태(5.3)·자동 실행(6.5)"로 ③ 설계서 12.1에 GuiApp 줄(E1은 넣지 않음). 테스트 301개 3회 통과.
- [x] **Step 3: C9 붙이기·감시 실패 기록** — 미니 창을 작업표시줄에 붙이지 못해 겹침 방식으로 바뀐 경우와 창 변화 감시(`SetWinEventHook`)를 걸지 못한 경우를 error.log에 한 번 남긴다.
  - 구현: `ScanLogBook.OverlayStarted(taskbar, isOverlay)`(작업표시줄마다, 붙으면 잊고 Keep으로 사라진 작업표시줄도 잊음)로 `Rebuild`가 미니 창을 만든 뒤 붙이기 실패면 `ErrorLog.Note("Taskbar", "... could not attach, using overlay")`(`--force-overlay`는 남기지 않음). `Start`에서 `SetWinEventHook`이 0이면 훅마다 한 줄. 테스트 `TaskbarHostTests.OverlayFallbackIsLoggedOncePerTaskbar`(변이 셋 — Keep이 안 잊음, 붙어도 안 잊음, 매번 기록 — 모두 실패). 테스트 302개 3회 통과.
  - 검토 반영(Nas 결정 2026-12-28, 추천대로): ① 설계서 7.1 2(붙이기 실패 기록), 7.2.3 `SetWinEventHook` 항목(감시 실패 기록), 12.1 TaskbarHost 줄에 적음(동작 변경 없음) ② 훅 실패 주석에 겹침 창의 활성 창 변화 대응(7.1 2)도 2초 점검으로만임을 적음 ③ `ScanLogBook` 이름은 그대로.
