# 9단계: 로컬 앱 데이터 폴더를 모를 때 (전체 검토 A4)

> 작업 방식은 레포의 `CLAUDE.md`(설계서 15장)를 따른다. 8단계 "나중에" 목록의 A4를 Nas 결정(2026-12-23)으로 진행한다.

**문제:** `Environment.GetFolderPath(LocalApplicationData)`가 빈 문자열을 주면(폴더가 없을 때 등, 매우 드묾) 데이터 폴더가 상대 경로 `UsageBar`가 된다. 그러면 브리지는 Claude Code의 현재 폴더(사용자 프로젝트)에, 앱은 실행된 폴더에 usage.json·error.log를 만든다.

**결정(설계서 3장 파일 위치, 머리 "9단계 결정"):**
- 브리지: `--tee`는 입력을 그대로 넘기고 `--statusline`은 `5h -- · 7d --`. usage.json 저장과 error.log 기록은 하지 않는다.
- 앱: "Windows 로컬 앱 데이터 폴더(%LOCALAPPDATA%)를 찾을 수 없어 UsageBar를 시작할 수 없습니다" 안내(한/영) 후 종료, 아무 파일도 만들지 않는다.

- [x] **Step 1: 구현과 테스트** — `AppPaths`에 데이터 폴더를 모르면 null을 주는 함수, 브리지는 경로가 null이면 저장·다시 읽기를 건너뜀, `ErrorLog`는 경로를 모르면 쓰지 않음, 앱은 시작 전에 확인해 안내 후 종료. 브리지 입력 전달이 경로 계산 예외로 막히지 않게 한다(4.3). 테스트.
  - 2026-12-23 구현: `AppPaths.DataDirFrom`·`DataDirOrNull`(완전한 경로가 아니면 null), `DataDir`은 모르면 예외(앱 전용), `ErrorLogPath`·`UsagePathOrNull`은 null. `Program.BridgeMain`은 `UsagePathOrNull`을 넘기고 `StatusLineBridge`는 null이면 저장·다시 읽기를 건너뜀. `ErrorLog.Append`는 경로가 null이면 쓰지 않음. `GuiMain`은 뮤텍스 전에 확인해 `GuiApp.ShowNoDataFolder`(MessageBox, OS 표시 언어) 후 1을 돌려줌. 테스트 `DataDirNeedsAFullLocalAppDataPath`, `WithoutDataFolderTheBridgeOnlyOutputs`(고치기 전에는 error.log 기록으로 실패 확인). 빌드·spikes ok, 263개 3회 통과.
  - 검토 반영(Nas 결정: 추천대로): ① .NET 4.8 `GetFolderPath`가 이상한 값을 예외로 던지므로 `DataDirFromLookup`이 예외·`Path.Combine` 예외를 null로 봄, `ErrorLog.Write`·`Note`는 기록 경로를 예외 처리 안에서 구함(`SafeLogPath`) ② 폴더 확인을 뮤텍스를 얻은 뒤(처음 실행)로 옮김(두 번째 실행은 메뉴) ③ `DataDirOrNull`은 프로세스마다 한 번만 구함(실행 중 값이 바뀌어도 같은 폴더) ④ 설계서 3장에 "메시지 상자, Windows 표시 언어" 문장 ⑤ 테스트 `DataDirIsUnknownWhenTheFolderLookupFails`(예외를 잡기 전에는 실패 확인), `AppendWithoutPathDoesNothing`. 빌드·spikes ok, 테스트 265개 3회 통과.
