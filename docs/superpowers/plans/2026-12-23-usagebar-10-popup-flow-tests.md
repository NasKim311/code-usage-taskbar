# 10단계: 팝업 흐름 테스트 (전체 검토 F3)

> 작업 방식은 레포의 `CLAUDE.md`(설계서 15장)를 따른다. 8단계 "나중에" 목록의 F3을 Nas 결정(2026-12-23, 범위: 패널·툴팁·간격, 메뉴는 뺌)으로 진행한다.

**문제(F3):** 패널·툴팁의 열기·닫기 흐름이 창(Win32) 코드 안에 섞여 있어 테스트가 없다. 작업표시줄과의 간격은 1.3배 하지 않는다는 규칙(6장 앞 글자 크기 키움)도 부르는 쪽에서 검사하지 않는다.

**방법:** 첫 실행 안내의 `FirstRunGate`처럼 판단만 하는 클래스를 창 코드에서 떼어 내고, 창 코드는 그 판단대로 그리기·숨기기만 한다. 동작은 바꾸지 않는다. 설계서는 12.1 테스트 목록에만 덧붙인다.

- [x] **Step 1: 패널 흐름** — `PanelWindow`의 열기·닫기·반전·다른 미니 창으로 옮김·움직임 끝·`Closed` 한 번·닫히는 중 `Inert` 판단을 `PanelFlow`(창 조작은 인터페이스, 시계는 함수로 받음)로 옮기고 시나리오 테스트.
  - 2026-12-23 구현: `IPanelSurface`(Prepare·Paint·StartFrames·StopFrames·Hide·Inert·Activate)와 `PanelFlow`(Show·Follow·Close·CloseNow·Frame·Repaint, 시계·애니메이션 설정은 함수). `PanelWindow`는 `IPanelSurface`를 구현하고 흐름은 `PanelFlow`에 맡김(동작 그대로). 테스트 `PanelFlowTests` 11개(열기 전 미리 그림·움직임 끝 선명한 그림·닫기와 Closed 한 번·닫히는 중 반전·다른 자리·다른 미니 창·열린 동안 다시 그림·준비 실패·장면 실패·애니메이션 꺼짐·닫히는 중 CloseNow·Follow). 움직임 시계를 미리 그리기 전으로 옮기면 첫 테스트가 실패함을 확인. 빌드·spikes ok, 276개 3회 통과.
  - 검토 반영(Nas 결정: 추천대로): ① **동작 차이 하나를 받아들임:** 톱니 호버를 다시 그리다 예외가 나면 예전에는 닫기 움직임을 한 번 더 시도했지만, 이제는 실패 종류와 상관없이 움직임 없이 바로 닫는다(6.8 D7 "그리기 실패면 바로 닫는다"에 맞춤). `OnMessage`도 `CloseNow`로 바꿔 뜻을 드러냄 ② `IPanelSurface.Layout`을 떼어 배치 → 시계 → 그리기 순서를 예전 그대로 되돌림(배치 실패는 시계·장면을 건드리지 않음) ③ 숨길 때 다시 오는 닫기(재진입) 시나리오 2개 ④ 로그에 "Layout"이 남아 Follow·다시 열기의 배치를 확인 ⑤ 애니메이션 설정은 새로 열 때만 읽음 ⑥ 설계서 12.1에 PanelFlow 줄 ⑦ `Prepare`·`Paint` 명시적 구현, 테스트 `StartsWith`. 배치 실패 시나리오도 추가(14개). 재진입 두 경우·Follow 배치 빼기를 일부러 넣으면 각각 실패함을 확인. 빌드·spikes ok, 테스트 279개 3회 통과.
- [x] **Step 2: 툴팁 흐름** — `TooltipCard`의 지연 뒤 표시, 누른 뒤에는 다시 올라올 때까지 숨김, `Blocked`, `Forget`·`Leave`의 판단을 떼어 테스트(타이머는 "지연 끝남" 입력으로 대신함).
  - 2026-12-23 구현: `ITooltipSurface`(StartDelay·StopDelay·Show·Hide)와 `TooltipFlow`(Enter·Leave·Press·Refresh·Forget·Hide·Blocked·DelayElapsed). `TooltipCard`는 자리 계산·그리기·타이머만 맡고, 띄우지 못하면 false를 돌려줌(그리기에 실패했으면 창은 이미 숨어 있음, 동작 그대로). 설계서 12.1에 TooltipFlow 줄.
  - 검토 반영(Nas 결정: 추천대로): 시나리오 3개 추가(누른 뒤 다른 미니 창은 뜸, 마우스 없는 미니 창을 눌러도 지금 창은 뜸, 떠 있는 툴팁 다시 맞추기 실패면 떠 있지 않음)로 `TooltipFlowTests` 11개. 주석과 이 기록의 "숨긴 채 false"를 바로잡음. 창 크기가 0인 경로에서 창을 숨기는 동작 수정은 툴팁 크기가 늘 0보다 커서 하지 않음. Enter의 누름 되돌리기·Press의 마우스 창 조건·실패 때 지우기·Blocked 중 지연을 일부러 빼면 각각 실패함을 확인. 빌드·spikes ok, 테스트 290개 3회 통과.
- [x] **Step 3: 간격 규칙** — 툴팁·패널이 작업표시줄 간격을 모니터 배율로 재는 계산을 한 함수로 모으고 테스트.
  - 2026-12-23 구현: `PopupLayout.PlaceNearTaskbar(…, gap, monitorScale)`가 간격을 `BarSizes.Scaled(gap, 모니터 배율)`로 재서 `Place`를 부름. 툴팁(`TooltipCard`)·패널(`PanelWindow.Arrange`)이 이것을 씀(동작 그대로). 테스트 `PopupGapUsesTheMonitorScaleNotTheZoom`(100~200%, 위쪽 작업표시줄 175%). 간격에 1.3배를 곱하면 실패함을 확인. 빌드·spikes ok, 291개 3회 통과.
  - 검토 반영(Nas 결정: 추천대로): ① 부르는 쪽 검사: 자리 계산을 `TooltipPainter.Place(TipTarget, out scale, out card)`(창 자리)와 `PanelPainter.Place(content, PopupAnchor, out geometry)`(카드 자리)로 그대로 옮김. 테스트 `TooltipPlaceZoomsTheCardNotTheGap`(100%·150%·위쪽 175%, 다크·라이트: 1.3배 크기·그림자, 모니터 배율 간격)과 `PanelPlaceZoomsTheCardNotTheGap`(100%·150%) ② 간격 테스트 기대값을 숫자로 직접(10·13·15·18·20), 올림 변이는 그대로(반올림은 BarPainterTests가 확인) ③ 12.1 PopupGap 줄을 Tooltip·PanelWindow·PopupWindow 줄에 합침 ④ PopupLayout 머리 주석. 간격에 1.3배, 크기·그림자·배치를 모니터 배율로 바꾸는 다섯 가지를 일부러 넣으면 각각 실패함을 확인. 빌드·spikes ok, 테스트 293개 3회 통과.
- [x] **Step 4: Nas 화면 확인** — 패널 열기·닫기·반전·다른 미니 창으로 옮김, 툴팁 지연·누른 뒤 숨김이 전과 같은지.
  - 2026-12-23 Nas 화면 확인 정상(패널 열기·닫기·반전·다른 미니 창·따라가기, 툴팁 지연·누른 뒤 숨김·막힘, 간격).
