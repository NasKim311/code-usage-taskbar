# UsageBar for Claude Code — 설계서

- 작성일: 2026-12-14
- 상태: 사용자 검토 대기

## 1. 목표

Claude Code 구독 사용량(5시간 / 7일 한도 사용률)을 Windows 작업표시줄에 상시 표시하는 경량 프로그램.
GitHub로 공개 배포하며, PowerShell이 차단된 사내망에서도 빌드·설치·실행이 가능해야 한다.

### 확정된 결정 사항

| 항목 | 결정 |
|---|---|
| 데이터 출처 | Claude Code statusline 입력의 공식 `rate_limits` 필드만 사용 |
| 표시 형태 | 작업표시줄 안, 알림 영역(트레이) 바로 왼쪽에 자동 배치되는 미니 창 |
| 표시 내용 | `5h 81% · 1h20m` / `7d 59% · 3d4h` 두 줄 + 줄마다 사용률 색상 얇은 막대 |
| 기존 statusline | 기존 명령을 감싸서(파이프) 기존 출력 유지, 해제 시 원복 |
| UI 언어 | OS 표시 언어가 한국어면 한국어, 그 외 영어 |
| 배포 | GitHub 공개 배포 (MIT 라이선스) |
| 기술 | C# 5 + Windows 기본 내장 .NET Framework 4.8 `csc.exe` (SDK·PowerShell 불필요) |
| 이름 | UsageBar for Claude Code (`UsageBar.exe`) |

### 범위 밖 (v1)

- 세로 작업표시줄(Windows 10 좌/우 배치) 안 배치 — v1은 겹침 창으로 대체(7.2), 보조 모니터 작업표시줄
- 여러 Claude 계정 동시 표시
- 토큰 수·비용 집계(JSONL 파싱), OAuth 사용량 API 호출
- 자동 업데이트, 설치 프로그램(MSI 등), 코드 서명

## 2. 정책·보안 원칙

1. **공식 경로만 사용**: Claude Code가 statusline 명령에 stdin으로 넘기는 JSON의 `rate_limits`만 읽는다.
   문서화되지 않은 API 호출, `.credentials.json` 등 자격 증명 파일 접근은 하지 않는다.
2. **네트워크 통신 없음**: 프로그램은 어떤 외부 통신도 하지 않는다. (사내망 보안 심사 용이)
3. **최소 저장**: statusline 입력 중 `rate_limits`와 갱신 시각만 저장한다. 경로·세션명·비용 등은 저장하지 않는다.
4. **사용자 설정 보호**: `settings.json` 수정 전 반드시 백업하고, 해제 시 원래 값으로 되돌린다.
5. **상표**: "for Claude Code" 형태의 설명적 사용만 하고, Anthropic 로고·아이콘은 쓰지 않는다.
   README에 "Anthropic과 무관한 비공식 프로그램" 고지를 넣는다.

## 3. 전체 구조

exe 하나가 실행 인자에 따라 역할을 나눈다. GUI 서브시스템(`/target:winexe`)으로 빌드해 statusline 호출 시 콘솔 창이 뜨지 않게 한다.

```
Claude Code ──stdin JSON──▶ UsageBar.exe --tee        (기존 statusline이 있을 때)
                              ├─ rate_limits 추출 → usage.json 원자적 저장
                              └─ stdin 바이트를 stdout으로 그대로 출력 ──파이프──▶ 기존 명령

Claude Code ──stdin JSON──▶ UsageBar.exe --statusline (기존 statusline이 없을 때)
                              ├─ rate_limits 추출 → usage.json 원자적 저장
                              └─ "5h 81% · 7d 59%" 출력

UsageBar.exe (인자 없음)  ─ 작업표시줄 미니 창 (Mutex로 단일 인스턴스)
                              ├─ usage.json 변경 감시(FileSystemWatcher) + 1분 타이머
                              └─ 우클릭 메뉴
```

### 파일 위치

| 경로 | 내용 |
|---|---|
| `%LOCALAPPDATA%\UsageBar\usage.json` | 최신 사용량 |
| `%LOCALAPPDATA%\UsageBar\config.json` | 사용자 설정, 원래 statusline 값 |
| `%LOCALAPPDATA%\UsageBar\error.log` | 오류 로그 (최대 256KB, 초과 시 앞부분 삭제) |
| `<Claude 설정 폴더>\settings.json` | statusline 연결 대상. 설정 폴더는 `CLAUDE_CONFIG_DIR` 환경변수, 없으면 `%USERPROFILE%\.claude` |

exe는 설치 없이 아무 폴더에서 실행 가능(포터블). README에서 `%LOCALAPPDATA%\Programs\UsageBar\` 배치를 권장한다.

### 소스 구성

| 파일 | 역할 | 의존 |
|---|---|---|
| `src/Program.cs` | 인자 분기, 단일 인스턴스, 전역 예외 처리 | 전부 |
| `src/UsageData.cs` | statusline 입력·usage.json 파싱/직렬화, 모델 | JavaScriptSerializer |
| `src/UsageFormatter.cs` | 남은 시간 문자열, 색상 단계, 오래됨 판정 (순수 로직) | UsageData |
| `src/StatusLineBridge.cs` | `--tee` / `--statusline` 모드 | UsageData, AppPaths |
| `src/ClaudeSettings.cs` | settings.json 읽기·백업·감싸기·원복 | Json |
| `src/Json.cs` | JSON 들여쓰기 출력기 (키 순서 유지) | — |
| `src/AppConfig.cs` | config.json 로드/저장, 기본값 | Json |
| `src/AppPaths.cs` | 경로 계산 | — |
| `src/TaskbarHost.cs` | 작업표시줄·알림 영역 위치 계산, 자식 창 붙이기, 재연결 | Win32 |
| `src/BarWindow.cs` | 레이어드 창 그리기, 툴팁, 우클릭 메뉴 | UsageFormatter, TaskbarHost |
| `src/AutoStart.cs` | HKCU Run 등록/해제 | Registry |
| `src/Localization.cs` | 한/영 문자열 표 | — |
| `src/Native.cs` | P/Invoke 선언 | — |
| `app.manifest` | Windows 10/11 supportedOS, PerMonitorV2 DPI 인식 | — |
| `tests/Tests.cs` | assert 기반 테스트 러너 | src의 순수 로직 |
| `build.cmd` | csc.exe로 `UsageBar.exe`, `tests.exe` 빌드 | — |

`app.manifest`의 supportedOS(Windows 8 이상) 선언은 **자식 레이어드 창**을 쓰기 위한 필수 조건이다.

## 4. 데이터 흐름

### 4.1 statusline 입력 (Claude Code → UsageBar)

```json
"rate_limits": {
  "five_hour": { "used_percentage": 81, "resets_at": 1796968800 },
  "seven_day": { "used_percentage": 59, "resets_at": 1797332400 }
}
```

- `resets_at`은 Unix 초.
- API 키·Bedrock·Vertex 사용자 등 구독이 아닌 경우 `rate_limits`가 없을 수 있다.

### 4.2 usage.json 스키마

```json
{
  "schema": 1,
  "updated_at": 1796955210,
  "available": true,
  "five_hour": { "used_percentage": 81, "resets_at": 1796968800 },
  "seven_day": { "used_percentage": 59, "resets_at": 1797332400 }
}
```

- `rate_limits`가 없으면 `available: false`, 두 창은 `null`.
- 개별 창(`five_hour` / `seven_day`)이 없으면 해당 항목만 `null`.
- 저장은 `usage.json.tmp`에 쓴 뒤 교체(`File.Replace`, 최초엔 `File.Move`). 동시 실행(여러 Claude Code 세션)으로 실패하면 50ms 후 1회 재시도, 그래도 실패하면 포기한다(다음 갱신 때 반영됨).

### 4.3 statusline 브리지 규칙

- **절대 사용자 statusline을 깨뜨리지 않는다.** 파싱·저장 오류는 삼키고 error.log에만 기록한다.
- stdin은 원본 바이트 그대로 읽는다. `--tee`는 그 바이트를 변형 없이 stdout에 쓴다 (`Console.OpenStandardOutput()` 직접 사용, 인코딩 변환 없음).
- `--statusline` 출력은 UTF-8(BOM 없음) 바이트로 직접 쓴다. GUI 서브시스템 exe이므로 `Console.OutputEncoding`은 건드리지 않는다.
- 목표 실행 시간: 100ms 이하.

## 5. statusline 연결 / 해제

### 5.1 연결 (우클릭 메뉴 "statusline 연결")

1. settings.json 읽기. 없으면 `{}`로 간주, JSON 오류면 중단하고 안내.
2. `settings.json.usagebar-backup-YYYYMMDD-HHmmss`로 백업.
3. 현재 `statusLine` 값에 따라:

| 현재 상태 | 새 값 |
|---|---|
| 없음 | `{"type":"command","command":"\"<exe>\" --statusline"}` |
| `type: command` 단일 명령 | `command`를 `"<exe>" --tee \| <원래 명령>`으로 교체 (다른 필드 `padding` 등 유지) |
| 이미 UsageBar로 연결됨 | 변경 없음 (exe 경로가 다르면 경로만 갱신) |
| 명령에 최상위 `&&`, `\|\|`, `;`, `&`, `\|`가 포함 | 자동 연결 거부, README의 수동 설정 방법 안내 |

4. 원래 `statusLine` 객체 전체를 config.json의 `originalStatusLine`에 저장.
5. 다른 키와 순서는 유지하고, 2칸 들여쓰기로 저장.

- `<exe>`는 슬래시 경로(`C:/Users/.../UsageBar.exe`)를 큰따옴표로 감싸 bash·cmd 양쪽에서 동작하게 한다.
- 파이프(`|`)는 Claude Code가 statusline을 bash로 실행하든 cmd로 실행하든 동일하게 동작하므로, UsageBar가 셸을 직접 띄우지 않는다.

### 5.2 해제 (우클릭 메뉴 "statusline 연결 해제")

- 현재 `statusLine`이 UsageBar가 설정한 값과 같으면 `originalStatusLine`으로 복원(원래 없었으면 키 삭제).
- 사용자가 그 사이 직접 바꿨다면 건드리지 않고 안내만 한다.
- 해제 전에도 백업을 만든다.

### 5.3 경로 불일치 감지

앱 시작 시 settings.json의 UsageBar 경로가 현재 exe 경로와 다르고 그 파일이 존재하지 않으면(exe를 옮긴 경우), 툴팁·메뉴에 "다시 연결 필요"를 표시한다.

## 6. 화면 구성

### 6.1 미니 창 레이아웃

```
┌──────────────────┐
│ 5h 81% · 1h20m   │
│ ████████████░░░  │  ← 3px 막대, 사용률만큼 색 채움
│ 7d 59% · 3d4h    │
│ ███████░░░░░░░░  │
└──────────────────┘
```

- 높이: 작업표시줄 높이에 맞춤. 폭: 텍스트 측정값 기준, 약 110px(100% DPI) × DPI 배율.
- 글꼴: Segoe UI, 작업표시줄 높이에 맞춰 크기 결정(100% DPI 기준 약 9px).
- 배경: 완전 투명. 32bpp ARGB 비트맵에 GDI+로 그린 뒤 `UpdateLayeredWindow`(픽셀 단위 알파)로 표시. 텍스트는 `TextRenderingHint.AntiAlias`(ClearType 아님, 투명 배경 번짐 방지).
- 글자색: 작업표시줄 테마(`HKCU\...\Themes\Personalize\SystemUsesLightTheme`)에 따라 흰색/검정. 테마 변경(`WM_SETTINGCHANGE`) 시 다시 그림.

### 6.2 남은 시간 표기

| 남은 시간 | 표기 |
|---|---|
| 1시간 미만 | `42m` |
| 24시간 미만 | `1h20m` |
| 24시간 이상 | `3d4h` |
| 초기화 시각 경과 / 정보 없음 | `—` |

### 6.3 색상 단계 (config로 변경 가능)

| 사용률 | 색 |
|---|---|
| 50% 미만 | 초록 `#3FB950` |
| 50% 이상 80% 미만 | 노랑 `#D29922` |
| 80% 이상 | 빨강 `#F85149` |
| 오래된 데이터·추정값 | 회색 `#8B949E` |

### 6.4 툴팁 (마우스 올림)

```
5시간 한도: 81% · 15:00 초기화 (1시간 20분 후)
7일 한도:  59% · 12/18(금) 09:00 초기화 (3일 4시간 후)
마지막 갱신: 3분 전
```

시각은 로컬 시간대 기준. 영어 UI에서는 `5-hour limit: 81% · resets 3:00 PM (in 1h 20m)` 형식.

### 6.5 우클릭 메뉴

- statusline 연결 / statusline 연결 해제 (상태에 따라 하나만 표시)
- Windows 시작 시 자동 실행 (체크)
- 설정 파일 열기 (config.json을 기본 편집기로)
- 데이터 폴더 열기
- 정보 (버전, GitHub 주소)
- 종료

## 7. 작업표시줄 배치

### 7.1 붙이기 방식

1. **기본: 자식 창 방식.** `Shell_TrayWnd`를 찾아 미니 창을 `SetParent`로 자식 창(`WS_CHILD`, `WS_EX_LAYERED`)으로 붙인다.
   작업표시줄 클릭 시 가려지지 않고, 자동 숨김·전체 화면 시 작업표시줄과 함께 숨겨진다.
2. **대체: 겹침 방식.** 붙이기 실패 시 `WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE` 최상위 창으로 작업표시줄 위에 겹쳐 띄운다.
   전체 화면 앱 감지(`SHQueryUserNotificationState`) 시 숨긴다.

### 7.2 위치 계산 (알림 영역 바로 왼쪽)

1. `Shell_TrayWnd` 안의 `TrayNotifyWnd` 사각형을 구해 그 왼쪽 끝에 붙인다.
2. Windows 11에서 1의 값이 실제 화면과 맞지 않으면 UI Automation(`UIAutomationClient`)으로 알림 영역 요소의 경계를 찾는다.
3. 둘 다 실패하면 작업표시줄 오른쪽 끝에서 고정 거리(기본 220px × DPI 배율)를 쓴다.
4. config의 `offsetX`(기본 0)로 사용자가 미세 조정할 수 있다.

- 재계산 시점: 시작, 작업표시줄 크기·위치 변경, DPI 변경, 2초 주기 점검(트레이 아이콘 개수 변화 대응). 위치가 같으면 다시 그리지 않는다.
- 세로 작업표시줄이면 7.1의 겹침 방식으로 전환해 작업영역(작업표시줄 바깥) 오른쪽 아래 구석에 띄운다.

### 7.3 탐색기 재시작 대응

- 숨겨진 최상위 메시지 창을 하나 두고 `RegisterWindowMessage("TaskbarCreated")`를 받는다. 수신 시 1초 후 다시 붙인다.
- 2초 점검 시 `IsWindow(부모)`가 거짓이면 같은 재연결을 수행한다.

## 8. 상태별 표시

| 상황 | 표시 |
|---|---|
| usage.json 없음 (미연결) | `5h -- / 7d --` 회색. 툴팁 "우클릭 → statusline 연결" |
| `available: false` | `N/A` 회색. 툴팁 "구독 사용량 정보 없음 (API 키·Bedrock 등은 미제공)" |
| 갱신 후 30분 경과 (`staleMinutes`) | 값은 그대로, 전체 50% 불투명도. 툴팁에 마지막 갱신 시각 |
| 해당 창의 `resets_at` 경과 | `0%`, 남은 시간 `—`, 회색(추정값). 다음 갱신 때 실제 값으로 교체 |
| usage.json 손상 | 직전 정상 값 유지, error.log 기록 |

## 9. 설정 (config.json)

```json
{
  "language": "auto",
  "thresholds": { "warn": 50, "danger": 80 },
  "staleMinutes": 30,
  "offsetX": 0,
  "originalStatusLine": null
}
```

- 파일이 없거나 손상되면 기본값 사용(손상 시 `config.json.broken`으로 보관 후 새로 생성).
- 변경 감시로 앱 재시작 없이 반영.

## 10. 자동 시작

`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`의 `UsageBar` 값에 `"<exe 경로>"` 등록/삭제. 관리자 권한·PowerShell 불필요.

## 11. 빌드·배포

### 11.1 빌드

`build.cmd`가 다음을 수행한다(PowerShell 미사용).

```
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
  /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:assets\app.ico
  /r:System.Web.Extensions.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll
  /out:dist\UsageBar.exe src\*.cs
```

- `tests.exe`는 `/target:exe`로 `src\*.cs`(Program.cs 제외)와 `tests\*.cs`를 함께 빌드한다.
- 결과물: `dist\UsageBar.exe` 단일 파일(수백 KB), 런타임은 Windows 10/11 기본 내장 .NET Framework 4.8.

### 11.2 공개 배포

- GitHub Actions(`windows-latest`)에서 `build.cmd` → `tests.exe` 실행 → 태그 푸시 시 Release에 `UsageBar.exe`, `SHA256SUMS.txt` 업로드.
- 코드 서명이 없으므로 README에 SmartScreen 경고("추가 정보 → 실행") 안내와 직접 빌드 방법을 제공한다.
- README: 한국어(`README.md`) + 영어(`README.en.md`), 설치·연결·수동 설정·제거 방법, 정책·개인정보 설명, 비공식 고지.
- 라이선스: MIT.

### 11.3 제거 절차 (README 안내)

1. 우클릭 → statusline 연결 해제
2. 자동 실행 체크 해제 → 종료
3. exe와 `%LOCALAPPDATA%\UsageBar` 폴더 삭제

## 12. 테스트

### 12.1 자동 테스트 (tests.exe, CI에서 실행)

- **UsageData**: 정상 입력, `rate_limits` 없음, 한쪽 창만 있음, `resets_at` 없음, 손상 JSON, 추가 필드 무시.
- **UsageFormatter**: 남은 시간 경계(59분 59초, 1시간, 23시간 59분, 24시간), 색상 경계(49/50/79/80), 오래됨 판정, 초기화 경과 처리, 한/영 문자열.
- **ClaudeSettings**: statusLine 없음/있음/이미 연결됨/경로 변경, 복합 명령 거부, 해제 시 원복, 사용자가 수정한 경우 해제 거부, 다른 키·순서 보존, 백업 생성.
- **StatusLineBridge**: `--tee`가 UTF-8 한글·이모지 포함 입력을 바이트 단위로 동일하게 출력, 손상 입력에서도 출력 유지.

### 12.2 수동 테스트 체크리스트

- Windows 11 / Windows 10, DPI 100%·150%, 라이트·다크 테마
- 탐색기 재시작, 작업표시줄 자동 숨김, 전체 화면 앱, 트레이 아이콘 개수 변화
- 실제 Claude Code에서 연결 → 값 갱신 → 해제 → 기존 statusline 원복 확인

## 13. 구현 초기 검증 항목 (위험도 높은 순)

1. Windows 11(22H2 이상)에서 `Shell_TrayWnd` 자식 레이어드 창이 정상 렌더링되는지 → 실패 시 7.1의 겹침 방식을 기본으로 전환.
2. Windows 11에서 `TrayNotifyWnd` 사각형이 실제 알림 영역과 일치하는지 → 불일치 시 UI Automation 경로 확정.
3. Claude Code가 Windows에서 statusline 명령을 실행하는 셸(bash/cmd)에서 `"C:/.../UsageBar.exe" --tee | node ...` 파이프가 동작하는지.
4. GUI 서브시스템 exe에서 리다이렉트된 stdin/stdout이 정상 동작하는지.
