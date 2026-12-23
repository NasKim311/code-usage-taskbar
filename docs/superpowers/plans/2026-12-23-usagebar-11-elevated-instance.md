# UsageBar 11단계: 권한이 다른 인스턴스(전체 검토 E6)

> 작업 방식은 레포의 `CLAUDE.md`를 따른다(구현 → reviewer → review-checker → Nas 보고 → 결정 반영 → 커밋 메시지).

**문제:** 관리자 권한 UsageBar가 실행 중일 때 일반 권한으로 한 번 더 실행하면, 실행 여부 표식(`Local\` 뮤텍스)을 열다 접근 거부 예외로 비정상 종료할 수 있다(예외 처리 설치 전이라 기록도 없음). 확실히 나는 경우는 일반 사용자 계정이 다른 관리자 계정 암호로 권한을 올렸을 때이고, 같은 계정의 관리자 권한이면 .NET이 권한을 줄여 다시 열어 예외 없이 끝날 가능성이 높다(Step 1 검토). 비정상 종료를 막아도, 일반 권한에서 관리자 권한 창으로 보내는 메뉴 알림은 UIPI가 막아 6.5의 "한 번 더 실행하면 메뉴"가 동작하지 않는다.

**결정(2026-12-23, Nas: 추천대로):** 접근 거부면 이미 실행 중으로 보고 알린 뒤 조용히 끝낸다. 관리자 권한 인스턴스는 메뉴 알림 하나만 낮은 권한 프로세스에서도 받도록 허용한다(설계서 6.5, 머리 "11단계 결정").

- [x] **Step 1: 접근 거부를 이미 실행 중으로** — 표식 얻기를 작은 함수로 떼고(만들어짐 → 소유, 이미 있음·접근 거부 → 실행 중), 예외를 흉내 내는 테스트.
  - 2026-12-23 구현: `src/SingleInstance.cs`(`MutexFactory`, `SingleInstance.OwnOrNull`: 만들어짐 → 소유한 뮤텍스, 이미 있음·`UnauthorizedAccessException` → null, 다른 예외는 그대로). 테스트 빌드에 `Program.cs`가 빠지므로 새 파일에 둠. `GuiMain`이 이것을 씀. 테스트 `SingleInstanceTests` 3개(실제 이름 있는 뮤텍스 두 번, 접근 거부, 다른 예외는 숨기지 않음). 접근 거부 처리를 빼거나 모든 예외를 삼키면 각각 실패함을 확인. `dist\UsageBar.exe`가 실행 중이라 앱은 스크래치로 빌드(성공), 테스트 296개 3회 통과.
  - 검토 반영(Nas 결정: 추천대로): ① 설계서 12.1에 SingleInstance 줄 ② 실제로 열 수 없는 표식 테스트 `AMutexThatCannotBeOpenedMeansRunning`(Everyone 거부로 잠근 뮤텍스: 생성자가 `UnauthorizedAccessException`을 내는지와 `OwnOrNull`이 null인지, 어느 계정에서도 같음) ③ 이 계획 "문제"와 코드·테스트 주석의 단정을 "~할 수 있다"로, Step 3에 UAC가 켜진 PC에서 확인한다고 적음 ④ 같은 이름 선점은 그대로. 접근 거부 처리를 빼면 실제·가짜 테스트가 모두 실패함을 확인. 테스트 297개 3회 통과.
- [x] **Step 2: 관리자 권한이면 메뉴 알림 허용** — 관리자 권한(UAC 상승)으로 실행 중이면 주인 창에 `ChangeWindowMessageFilterEx(…, ShowMenu, MSGFLT_ALLOW)`. 실패하면 error.log에 한 번 기록.
  - 2026-12-23 구현: `SingleInstance.AllowMenuMessage(elevated, message, allow)`(관리자 권한이고 등록 메시지가 있을 때만 allow를 부름, 실패면 false)와 `SingleInstance.IsElevated()`(관리자 그룹이 살아 있는 토큰, UAC가 켜져 있으면 상승한 경우만). `GuiApp` 생성자가 주인 창을 만든 직후 `Native.ChangeWindowMessageFilterEx(주인 창, ShowMenu, MSGFLT_ALLOW)`로 부르고, 실패하면 `Gui.MessageFilter` 기록. 테스트 `OnlyAnElevatedInstanceAllowsTheMenuMessage`. 실제 효과는 UAC가 켜진 PC의 Step 3에서만 확인 가능. 앱은 스크래치로 빌드(성공), 테스트 298개 3회 통과.
  - 검토 반영(Nas 결정: 추천대로): ① 12.1 SingleInstance 줄에 Step 2 ② 관리자 그룹 기준의 한계(비관리자 그룹 상승)는 그대로, 주석에 적음 ③ `IsElevated`는 어떤 예외든 false(허용하지 않는 쪽, 앱 시작을 막지 않음) ④ 3장 소스 표에 `src/SingleInstance.cs` 줄과 GuiApp 의존, 클래스 주석 보충. 참고: 관리자 권한이면 `TaskbarCreated`도 UIPI로 못 받아 2초 점검으로 다시 붙음 → 7.3에 한 문장, Step 3 확인 항목에 추가. 앱은 스크래치로 빌드(성공), 테스트 298개 3회 통과.
- [ ] **Step 3: Nas 화면 확인** — **UAC가 켜진 PC(EnableLUA=1)에서 확인**(회사 PC는 EnableLUA=0이라 모든 프로세스가 관리자 권한이어서 재현할 수 없음, 2026-12-23 확인). ① 같은 계정으로 '관리자 권한으로 실행' 뒤 일반 실행: 오류 없이 메뉴가 뜨는지 ② 반대 순서 ③ 관리자 권한으로 실행한 상태에서 탐색기를 다시 시작하면 미니 창이 다시 붙는지(7.3, 2초 점검으로 0~2초 늦을 수 있음).
