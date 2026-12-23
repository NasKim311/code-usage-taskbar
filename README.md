# UsageBar

[English](README.en.md) | 한국어

Claude Code 구독 사용량(5시간 한도·7일 한도 사용률)을 Windows 작업표시줄에 늘 보여 주는 작은 비공식 프로그램입니다.

![작업표시줄의 UsageBar 예시(왼쪽 다크, 오른쪽 라이트 작업표시줄)](docs/images/preview.png)

> **비공식 프로그램입니다.** Anthropic과 관계없는 개인 프로젝트이며, Anthropic이 만들거나 보증하지 않습니다. "Claude"와 "Claude Code"는 Anthropic의 상표이며, 이 프로젝트는 이름을 설명 목적으로만 씁니다.

## 목차

- [필요한 것](#필요한-것)
- [설치](#설치)
- [업데이트](#업데이트)
- [보이는 것](#보이는-것)
- [사용법](#사용법)
- [statusline 연결 자세히](#statusline-연결-자세히)
- [수동 설정](#수동-설정)
- [설정 파일 (config.json)](#설정-파일-configjson)
- [정책과 개인정보](#정책과-개인정보)
- [알려진 한계](#알려진-한계)
- [문제 해결](#문제-해결)
- [제거](#제거)
- [직접 빌드](#직접-빌드)
- [라이선스](#라이선스)

## 필요한 것

- **Windows 10 22H2 또는 Windows 11 22H2 이상**, 64비트(x64). ARM64는 지원하지 않습니다.
- **Claude Code에 구독(Pro·Max 등) 계정으로 로그인한 상태.** API 키·Bedrock 등에서는 Claude Code가 사용량 값을 주지 않아 `N/A`로 보입니다.
- **Git for Windows(Git Bash).** Windows의 Claude Code는 Git Bash가 있으면 Git Bash로, 없으면 PowerShell로 statusline을 실행하는데, UsageBar는 Git Bash로 실행되는 경우만 지원합니다. 시작 메뉴에서 "Git Bash"를 검색해 나오면 설치된 것입니다. 없으면 [git-scm.com](https://git-scm.com/)에서 설치하세요.
- .NET Framework 4.8은 Windows 10/11에 기본으로 들어 있어 따로 설치할 것이 없습니다. 관리자 권한도 필요하지 않습니다.

## 설치

설치 프로그램은 없습니다. `UsageBar.exe` 파일 하나를 정한 폴더에 두고 실행하면 됩니다.

### 1. 내려받기

[Releases](https://github.com/NasKim311/code-usage-taskbar/releases)의 최신 버전에서 **Assets**를 펼쳐 `UsageBar.exe`를 받습니다. 브라우저의 다운로드 폴더에 저장됩니다.

- 파일 이름이 `UsageBar (1).exe`처럼 바뀌었다면 우클릭 → **이름 바꾸기**(F2)로 `UsageBar.exe`로 고치세요. **다른 이름으로는 연결할 수 없습니다.**
- 브라우저가 "자주 다운로드되지 않는 파일"이라며 경고하면, 경고 옆의 메뉴(…)에서 파일을 **유지**(보관)하도록 고르세요. 서명이 없는 새 파일이라 뜨는 경고입니다.
- **받은 파일을 브라우저에서 바로 열지 말고**, 아래 2단계에서 옮긴 뒤 실행하세요. 이미 실행했다면 미니 창 우클릭 → **종료**한 뒤 옮기세요.
- 같은 곳의 `SHA256SUMS.txt`는 받은 파일이 맞는지 확인하는 용도입니다. 실행하기 전에 확인하기를 권장합니다. 방법은 아래 [받은 파일 확인하기(권장)](#받은-파일-확인하기권장)에 있습니다.

### 2. 폴더로 옮기기

아무 폴더에서나 실행되지만, 나중에 옮기면 다시 연결해야 하므로 처음부터 아래 폴더에 두는 것을 권장합니다.

```
%LOCALAPPDATA%\Programs\UsageBar
```

보통 `C:\Users\<사용자>\AppData\Local\Programs\UsageBar`입니다.

1. 탐색기를 열고 위쪽 주소창에 `%LOCALAPPDATA%\Programs`를 입력한 뒤 Enter를 누릅니다(`Win + R` 창에 입력해도 됩니다). `Programs` 폴더가 없다는 오류가 나면 `%LOCALAPPDATA%`를 열고 그 안에 `Programs` 폴더를 먼저 만드세요.
2. 빈 곳을 우클릭 → **새로 만들기 → 폴더**로 `UsageBar` 폴더를 만듭니다.
3. 다운로드 폴더의 `UsageBar.exe`를 이 `UsageBar` 폴더로 끌어다 놓습니다. `SHA256SUMS.txt`는 옮기지 않아도 됩니다.

- `AppData` 폴더는 숨김 폴더라 탐색기에서 직접 찾아 들어가면 보이지 않을 수 있습니다. 주소창에 입력하는 방법이 가장 쉽습니다. 직접 찾으려면 탐색기의 **보기 → 표시 → 숨긴 항목**을 켜세요(Windows 10은 **보기** 탭의 **숨긴 항목**).
- 폴더 경로에 `$`나 `` ` `` 문자가 있으면 연결할 수 없습니다.

### 3. 실행하기

1. `UsageBar` 폴더의 `UsageBar.exe`를 더블클릭합니다.
2. 코드 서명이 없어서 **"Windows의 PC 보호"** 창이 뜰 수 있습니다. **추가 정보**를 누른 뒤 **실행**을 누르세요. 이 창이 걱정되면 [직접 빌드](#직접-빌드)해서 쓸 수 있습니다.
3. 처음 실행하면 **"Claude Code statusline을 연결할까요?"** 창이 뜹니다.
   - **연결**을 누르면 Claude Code 설정 파일(`settings.json`)에 무엇이 바뀌는지 보여 주는 확인 창이 나옵니다. 확인하면 백업한 뒤 바꿉니다([자세히](#statusline-연결-자세히)).
   - **나중에**를 누르면 아무것도 바꾸지 않습니다. 나중에 미니 창을 우클릭해 **statusline 연결**을 누르면 됩니다.
   - 창 아래의 **"Windows 시작 시 자동 실행"**은 처음부터 체크되어 있고, 어느 단추를 누르거나 창을 닫아도 적용됩니다. 원하지 않으면 끄고 누르세요.
   - 이 창이 뜨지 않으면 [처음 실행 창이 뜨지 않을 때](#처음-실행-창이-뜨지-않을-때)를 보세요.

### 4. 확인하기

작업표시줄 시계 왼쪽에 미니 창이 붙습니다. 처음에는 `5h --` / `7d --`로 보이고, Claude Code에서 질문을 하나 해 응답을 받으면 사용률이 나타납니다. 이미 실행 중인 Claude Code에도 바로 반영됩니다.

### 받은 파일 확인하기(권장)

`SHA256SUMS.txt`에는 GitHub에서 만든 `UsageBar.exe`의 지문(SHA256 해시)이 적혀 있습니다. 받은 파일의 값을 계산해 이 값과 같으면, 받는 도중 깨지거나 바뀌지 않은 같은 파일입니다. 실행하기 전에 확인하기를 권장합니다. 하지 않아도 실행에는 영향이 없습니다.

1. `UsageBar.exe`가 있는 폴더(다운로드 폴더, 이미 옮겼다면 `UsageBar` 폴더)의 탐색기 주소창에 `cmd`를 입력하고 Enter를 누르면 그 폴더에서 명령 프롬프트가 열립니다.
2. 아래를 입력합니다.

   ```
   certutil -hashfile UsageBar.exe SHA256
   ```

3. 나온 64자 값을 `SHA256SUMS.txt`(메모장으로 열림)의 값과 비교합니다. 뒤에 붙은 `*UsageBar.exe`는 파일 이름 표시입니다. 다르면 실행하지 말고 다시 받으세요.

값은 버전마다 다르므로 같은 Release에서 받은 두 파일끼리 비교하세요.

## 업데이트

같은 폴더의 exe만 새 버전으로 바꾸면 됩니다. 경로가 그대로라 다시 연결하거나 자동 실행을 다시 켤 필요가 없고, 설정과 백업도 그대로 남습니다.

1. 미니 창 우클릭 → **프로그램 폴더 열기**로 exe가 있는 폴더를 열어 둡니다(이 메뉴가 없는 예전 버전이면 폴더를 직접 엽니다).
2. 미니 창 우클릭 → **종료**. 실행 중인 exe는 덮어쓸 수 없습니다.
3. 새 버전의 `UsageBar.exe`를 받아 열어 둔 폴더에 덮어씁니다. 받은 파일 이름이 `UsageBar (1).exe`면 먼저 `UsageBar.exe`로 고친 뒤 옮기고, 물으면 **대상 폴더의 파일 바꾸기**를 고르세요.
4. `UsageBar.exe`를 실행합니다. 지금 버전은 우클릭 → **정보**에서 볼 수 있습니다.

자동 업데이트는 없습니다. 새 버전은 [Releases](https://github.com/NasKim311/code-usage-taskbar/releases)에서 확인하세요.

## 보이는 것

모든 모니터의 작업표시줄에서 알림 영역(시계) 바로 왼쪽 빈 자리에 미니 창이 붙습니다. 작업표시줄 아이콘과 겹치지 않게 자리를 고릅니다. 보조 모니터에는 Windows 설정의 "모든 디스플레이에 내 작업 표시줄 표시"가 켜져 있을 때 붙습니다.

```
┌──────────────────────────────────┐
│ 5h 68%      1h20m │ 7d       41% │   ← 5시간 사용률 · 초기화까지 남은 시간 │ 7일 사용률
│ ━━━━━━━━━━━━░░░░░ │ ━━━━━━░░░░░░ │
└──────────────────────────────────┘
```

- **색:** 평소에는 5시간이 파랑, 7일이 초록입니다. 사용률이 80%(`thresholds.danger`) 이상이면 그 한도가 호박색, 100%면 빨간색이 되고 맨 왼쪽에 자물쇠가 붙습니다(좁은 형태에는 자물쇠가 없습니다). 미니 창 전체 색은 두 한도 중 더 나쁜 쪽을 따릅니다. 초기화 시각이 지나 아직 새 값을 받지 못한 한도는 회색 `0%`로 보입니다.
- **사용률:** 소수점 아래를 버린 정수입니다. 실제로 다 썼을 때만 `100%`입니다.
- **남은 시간:** `<1m`, `42m`, `1h20m`, `3d4h`처럼 내림해서 보여 줍니다. 미니 창에는 5시간 한도의 남은 시간만 나오고, 7일 한도의 남은 시간은 툴팁과 패널에서 봅니다.
- **자리가 모자랄 때:** 두 줄짜리 보통 형태, 그다음 세로 막대 두 개와 5시간 사용률만 있는 좁은 형태로 줄어듭니다. 그래도 자리가 없으면 그 작업표시줄에서는 숨깁니다(다른 작업표시줄은 그대로).
- **툴팁(마우스를 올리면):**

  ```
  5시간 한도            68% (1h20m)
  초기화                   오후 3:00
  7일 한도               41% (3d4h)
  초기화             12/18(금) 오전 9:00
  ──────────────────────────────────
  마지막 갱신: 3분 전
  ```

- **패널(왼쪽 클릭):** 미니 창을 누르면 그 위(작업표시줄이 화면 위에 있으면 아래)에 사용량 패널이 열립니다. 두 한도의 사용률과 남은 시간, 초기화 시각, 마지막 갱신, 지금 상태(정상·주의 단계·한도 임박·일시 중지됨 등)와 안내가 나옵니다. 미니 창을 다시 누르거나, 바깥을 클릭하거나, Esc를 누르면 닫힙니다.
- **오래된 값:** 마지막 갱신 뒤 30분(`staleMinutes`)이 지나면 미니 창 전체가 반쯤 흐려집니다(사용량 값이 있을 때만).
- **값이 없을 때:** 연결 전이거나 아직 응답을 받지 않았으면 `5h --` / `7d --`, API 키·Bedrock처럼 구독 사용량이 제공되지 않는 환경이면 `5h N/A` / `7d N/A`입니다. 툴팁과 패널에 이유가 나옵니다.
- **언어:** Windows 표시 언어가 한국어면 메뉴·툴팁·패널·대화상자가 한국어, 그 밖에는 영어입니다. 미니 창 글자(`5h`, `7d`, `m`·`h`·`d`, `N/A`)는 같습니다.

## 사용법

미니 창을 **왼쪽 클릭**하면 [패널](#보이는-것)이, **우클릭**하면 메뉴가 열립니다. 패널 아래쪽의 톱니 버튼으로도 메뉴를 열 수 있습니다.

| 메뉴 | 하는 일 |
|---|---|
| statusline 연결 / statusline 연결 해제 / 다시 연결 | 상태에 맞는 하나만 보입니다([자세히](#statusline-연결-자세히)) |
| Windows 시작 시 자동 실행 | 체크하면 로그인할 때 실행합니다. 작업 관리자에서 '사용 안 함'으로 바꾼 상태도 체크에 반영됩니다 |
| 설정 파일 열기 | [`config.json`](#설정-파일-configjson)을 기본 편집기로 엽니다(연결된 프로그램이 없으면 메모장) |
| 표시 초기화 | 저장된 사용량을 지웁니다. 다음 응답부터 새 값으로 표시합니다. **Claude Code에서 `/login`으로 계정을 바꾼 뒤 누르세요** |
| 데이터 폴더 열기 | `%LOCALAPPDATA%\UsageBar`를 엽니다 |
| 프로그램 폴더 열기 | 지금 실행 중인 `UsageBar.exe`가 있는 폴더를 열고 그 파일을 선택해 둡니다. 업데이트할 때 쓰면 편합니다 |
| 정보 | 버전, 저장소 주소, 옮기기 전 안내 |
| 종료 | UsageBar를 끝냅니다 |

**미니 창이 안 보일 때 메뉴 여는 법:** `UsageBar.exe`를 한 번 더 실행하면 이미 실행 중인 UsageBar가 마우스 위치에 메뉴를 엽니다(두 번째 UsageBar는 바로 끝납니다).

## statusline 연결 자세히

UsageBar는 Claude Code가 statusline 명령에 넘겨주는 사용량 값을 받아 표시합니다. 그래서 Claude Code 설정 파일(`settings.json`)의 `statusLine`에 UsageBar를 끼워 넣어야 합니다. 첫 실행 창의 **연결**이나 메뉴의 **statusline 연결**을 누르면 UsageBar가 대신 해 줍니다.

- **대상 파일:** `%USERPROFILE%\.claude\settings.json`. 환경변수 `CLAUDE_CONFIG_DIR`가 있으면 그 폴더의 `settings.json`입니다.
- **확인 창:** 대상 파일의 전체 경로, 지금 명령, 바뀔 명령을 보여 주고 확인을 받은 뒤에 바꿉니다.
- **바뀌는 내용:**
  - statusline이 없었으면 UsageBar가 statusline을 맡습니다. 한 줄로 `5h 81% · 7d 59%`를 보여 줍니다.

    ```json
    "statusLine": { "type": "command", "command": "\"C:/Users/<사용자>/AppData/Local/Programs/UsageBar/UsageBar.exe\" --statusline" }
    ```

  - 이미 statusline 명령이 있으면 그 명령 **앞에** UsageBar를 끼웁니다. 원래 statusline은 그대로 보입니다. `padding` 같은 다른 항목도 그대로 둡니다.

    ```
    { "C:/Users/<사용자>/AppData/Local/Programs/UsageBar/UsageBar.exe" --tee || cat; } | <원래 명령>
    ```

    UsageBar는 입력을 그대로 원래 명령에 넘깁니다. exe를 지우거나 옮겨서 실행되지 않아도 `|| cat`이 입력을 대신 넘기므로 원래 statusline은 계속 동작합니다(사용량 갱신만 멈춥니다).
- **백업:** 바꾸기 전에 `%LOCALAPPDATA%\UsageBar\backups\`에 백업합니다.
  - `settings.json.original`: 처음 연결하기 전의 원본. 지우지 않고 계속 보관합니다.
  - `settings.json.YYYYMMDD-HHmmss`: 연결·해제할 때마다 만드는 백업. 최근 10개만 남깁니다.
- 연결되면 따로 알림 창은 뜨지 않습니다. 아직 저장된 값이 없으면 툴팁이 "연결됨 — Claude Code가 응답을 한 번 받으면 표시됩니다"로 바뀌고, Claude Code가 다음 응답을 받으면 값이 보입니다.
- 다시 쓸 때 JSON 서식(들여쓰기는 2칸, 숫자 표기, 이스케이프, 중복 키)은 정리될 수 있습니다. 값의 뜻은 같습니다.

**연결 해제:** 우클릭 → **statusline 연결 해제**. 끼워 넣은 앞부분만 떼어 원래 명령으로 되돌립니다(UsageBar만 있던 statusline이면 `statusLine` 항목을 지웁니다). 연결 중에 원래 명령 부분을 고쳤다면 고친 내용은 그대로 남습니다. 해제 전에도 백업합니다.

**다시 연결:** exe를 다른 폴더로 옮기면(복사했다면 옛 파일을 지우고 다시 실행하면) settings.json에는 옛 경로가 남습니다. 그러면 툴팁에 "다시 연결 필요"가 보이고 메뉴에 **다시 연결**이 나옵니다. 누르면 경로를 지금 위치로 바꿉니다. 자동 실행을 켜 두었다면 메뉴의 **Windows 시작 시 자동 실행**도 꺼짐으로 보이니 다시 켜세요(레지스트리에 옛 경로가 남아 있기 때문입니다). 옮기기 전에 할 일은 [제거](#제거)를 보세요.

**자동 연결을 하지 않는 경우**(안내 창이 뜨고 아무것도 바꾸지 않습니다):

- Git for Windows(Git Bash)를 찾지 못했을 때. 기본 위치가 아닌 곳에 설치했다면 [Git Bash 경로 알려 주기](#git-bash-경로-알려-주기)대로 `CLAUDE_CODE_GIT_BASH_PATH`를 settings.json에 넣은 뒤 메뉴의 **statusline 연결**을 다시 누르세요
- settings.json이 올바른 JSON이 아니거나 UTF-8이 아닐 때(작은따옴표 같은 느슨한 JSON, 빈 파일 포함), UsageBar가 그대로 다시 쓸 수 없는 값(짝 없는 `\uD800` 등)이 있을 때, 또는 다른 프로그램이 쓰고 있거나 권한이 없어 열 수 없을 때
- 원래 명령에 여러 명령을 잇는 문법(`&&`, `||`, `;`, `&`, `|`, 줄바꿈)이 있을 때
- 원래 명령에 UsageBar가 판별할 수 없는 문법(`$(`, `${`, 백틱, `$'`, `#`)이 있을 때
- 원래 명령이 `time` 또는 `!`로 시작할 때(이 둘은 명령 맨 앞에서만 동작해 UsageBar를 앞에 끼우면 깨집니다. 아래 수동 설정 형식으로는 그대로 동작합니다)
- `statusLine`이 객체가 아니거나, `type`이 `command`가 아니거나, 명령이 비어 있을 때
- exe 경로에 `$`, `` ` `` 또는 쓸 수 없는 글자가 있을 때(UsageBar를 종료하고 다른 폴더로 옮긴 뒤 다시 실행하세요. 자동 실행을 켰다면 메뉴에서 다시 켜세요)
- exe 파일 이름이 `UsageBar.exe`가 아닐 때(UsageBar를 종료하고 이름을 고친 뒤 다시 실행하세요. 자동 실행을 켰다면 메뉴에서 다시 켜세요)
- 환경변수 `CLAUDE_CONFIG_DIR`의 경로가 올바르지 않을 때(`C:\…`나 `\\서버\…`로 시작하는 전체 경로여야 합니다. `~`나 상대 경로는 쓸 수 없습니다)

## 수동 설정

자동 연결이 거부됐다면 `settings.json`을 직접 고칠 수 있습니다. 고치기 전에 파일을 복사해 두세요. exe 경로(`$`·`` ` ``)나 파일 이름 때문에 거부됐다면 수동 설정 대신 그것부터 고치세요. 그대로 직접 적으면 사용량이 갱신되지 않거나 연결을 알아보지 못합니다.

> 이 방법도 **Git Bash가 있어야** 동작합니다. Git Bash가 없으면 Claude Code는 statusline을 PowerShell로 실행하고, 아래 형식은 PowerShell에서 문법 오류라 statusline이 깨집니다. Git Bash를 찾지 못해 거부됐다면 먼저 아래 [Git Bash 경로 알려 주기](#git-bash-경로-알려-주기)를 보세요.

1. `UsageBar.exe`의 경로를 **슬래시(`/`)**로 바꿔 둡니다. 예: `C:/Users/<사용자>/AppData/Local/Programs/UsageBar/UsageBar.exe`. Git Bash는 따옴표 없는 역슬래시를 다르게 해석합니다.
2. 원래 명령을 `{ ` 와 `; }`로 감싸고, 그 앞에 UsageBar를 끼웁니다.

   ```
   { "<exe 경로>" --tee || cat; } | { <원래 명령>; }
   ```

   원래 명령 **끝에 있는** `;`, `&`, 줄바꿈, `#` 주석은 지운 뒤 감싸세요. 그대로 두면 뒤의 `; }`와 겹치거나 주석이 `; }`까지 덮어 명령이 깨집니다. 앞부분 `{ "<exe 경로>" --tee || cat; } | `는 띄어쓰기까지 위와 똑같이 써야 UsageBar가 "연결됨"으로 알아봅니다.

3. JSON 문자열 안에서는 큰따옴표를 `\"`로 씁니다. 예를 들어 원래 명령이 `node a.js && node b.js`라면:

   ```json
   "statusLine": {
     "type": "command",
     "command": "{ \"C:/Users/<사용자>/AppData/Local/Programs/UsageBar/UsageBar.exe\" --tee || cat; } | { node a.js && node b.js; }"
   }
   ```

4. 저장하면 Claude Code가 바로 다시 읽습니다. 이 형태는 UsageBar가 "연결됨"으로 알아보고, 메뉴의 **statusline 연결 해제**로 `{ node a.js && node b.js; }`만 남길 수 있습니다.

### Git Bash 경로 알려 주기

Git Bash를 기본 위치가 아닌 곳에 설치했다면 settings.json의 `env`에 경로를 적어 주세요. 두 경우에 씁니다.

- UsageBar가 Git Bash를 찾지 못해 자동 연결을 거부했을 때: 경로를 적은 뒤 메뉴의 **statusline 연결**을 다시 누르면 됩니다. UsageBar도 이 값을 먼저 읽습니다.
- UsageBar는 찾았는데 Claude Code가 못 찾을 때: statusline이 PowerShell로 실행돼 깨집니다. 경로를 적으면 바로잡힙니다.

`env` 안에 아래 줄을 추가합니다(경로는 설치 위치에 맞게). 이미 `env`가 있으면 그 안에 줄만 더하세요. `"env"`를 하나 더 만들면 안 됩니다. `env`가 없으면 `"env": { … }`로 감싸 새로 만듭니다.

```json
"CLAUDE_CODE_GIT_BASH_PATH": "C:\\Program Files\\Git\\bin\\bash.exe"
```

## 설정 파일 (config.json)

`%LOCALAPPDATA%\UsageBar\config.json`. 메뉴의 **설정 파일 열기**로 열 수 있고, 저장하면 다시 시작하지 않아도 바로 반영됩니다.

```json
{
  "language": "auto",
  "thresholds": { "warn": 50, "danger": 80 },
  "staleMinutes": 30,
  "offsetX": 0
}
```

| 키 | 뜻 | 허용 값 | 기본값 |
|---|---|---|---|
| `language` | 메뉴·툴팁·패널·대화상자 언어(미니 창 글자는 같음) | `auto`, `ko`, `en` | `auto` |
| `thresholds.warn` | 패널 상태가 "정상"에서 "주의 단계"로 바뀌는 경계(색은 바꾸지 않음) | 0~100 정수, `warn` < `danger` | 50 |
| `thresholds.danger` | 이 값 이상이면 그 한도가 호박색(위험) | 0~100 정수, `warn` < `danger` | 80 |
| `staleMinutes` | 마지막 갱신 뒤 이 시간(분)이 지나면 흐리게 | 1 이상 정수 | 30 |
| `offsetX` | 알림 영역 왼쪽 끝(보조 작업표시줄은 시계)에서 왼쪽으로 더 띄울 거리(100% 배율 기준 px) | 0 이상 정수 | 0 |

- 허용 값이 아니면 그 키만 기본값을 쓰고 `error.log`에 기록합니다. `warn`이 `danger`보다 작지 않으면 둘 다 기본값을 씁니다.
- 색 자체와 모양은 바꿀 수 없습니다.
- 파일이 깨져 읽을 수 없으면 시작할 때 `config.json.broken`으로 보관하고 기본값으로 새로 만듭니다.

## 정책과 개인정보

- **공식 값만 읽습니다.** Claude Code가 statusline 명령에 넘겨주는 입력의 `rate_limits`(5시간·7일)만 씁니다. 문서화되지 않은 API를 부르거나 자격 증명 파일(`.credentials.json` 등)을 읽지 않습니다.
- **네트워크 통신을 하지 않습니다.** 어떤 외부 서버와도 통신하지 않습니다. 정보 창의 저장소 주소도 글자로만 보여 줄 뿐 브라우저를 열지 않습니다.
- **최소한만 저장합니다.** `%LOCALAPPDATA%\UsageBar\`에 아래만 둡니다. 작업 경로·세션 이름·비용 등 statusline 입력의 다른 값은 저장하지 않습니다.

  | 파일 | 내용 |
  |---|---|
  | `usage.json` | 5시간·7일 사용률, 초기화 시각, 마지막 갱신 시각 |
  | `config.json` | 위 설정 |
  | `config.json.broken` | config.json이 깨졌을 때 시작하며 보관한 원래 파일(그런 일이 있을 때만) |
  | `backups\` | settings.json 백업. 파일 **전체를 복사**하므로 settings.json의 `env`에 넣은 값도 들어 있습니다. `settings.json.original`은 지우지 않고 보관합니다 |
  | `error.log` | 오류 종류와 발생 위치만(입력 원문은 남기지 않음). 256KB를 넘으면 `error.log.1`로 바꾸고 새로 시작 |

- **설정을 보호합니다.** settings.json은 바꾸기 전에 늘 백업하고, 연결 해제로 원래 명령을 되돌립니다.
- 자동 실행을 켜면 레지스트리 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`에 `UsageBar` 값 하나를 씁니다. 작업 관리자에서 '사용 안 함'으로 바꿔 둔 상태에서 켜면 작업 관리자용 `StartupApproved\Run`의 `UsageBar` 값도 '사용'으로 고쳐 씁니다. 끄면 그 값과 작업 관리자용 `StartupApproved\Run`의 `UsageBar` 값을 지웁니다.

## 알려진 한계

- 프로젝트 설정(`.claude/settings.json`, `.claude/settings.local.json`)이나 관리 설정에 `statusLine`이 있으면 사용자 설정보다 우선합니다. 그 프로젝트에서 작업하는 동안은 사용량이 갱신되지 않습니다.
- UsageBar는 Claude Code가 statusline에 넘겨주는 `rate_limits` 값에 기대어 동작합니다. Claude Code가 이 값을 바꾸거나 넘겨주지 않으면 사용량이 표시되지 않을 수 있습니다.
- claude.ai 웹·앱 사용량도 같은 한도에 들어가지만, Claude Code가 다음 응답을 받을 때 반영됩니다.
- IDE 확장·데스크톱 앱에서 statusline이 실행되는지는 공식 문서에 없습니다. 이 문서는 터미널의 Claude Code 기준입니다.
- 같은 설정 폴더에서 `/login`으로 계정을 바꾸면 이전 계정 값이 남거나 섞일 수 있습니다. 계정을 바꾼 뒤 **표시 초기화**를 누르세요.
- `CLAUDE_CONFIG_DIR`를 셸 프로필(`.bashrc` 등)이나 Claude Code 설정 파일의 `env`(사용자 설정·관리 설정)에만 두었다면 UsageBar는 그 값을 모릅니다(이 값은 Windows 환경변수에서만 읽습니다). 연결 확인 창의 대상 경로를 보고 판단하세요.
- 지원하지 않는 것: 세로 작업표시줄(그 작업표시줄에서는 숨김), Git Bash 없이 PowerShell로 statusline이 실행되는 환경, WSL·SSH 원격에서 실행하는 Claude Code, 여러 계정 동시 표시, 5시간·7일 외의 한도, 자동 업데이트.
- 여러 Claude Code 세션이 같은 순간 값을 저장하면 낮은 값이 보일 수 있습니다. 어느 세션이든 다음 응답을 받으면 바로잡힙니다.
- 개발 PC(Windows 11 23H2)에서 확인했습니다. 그 밖의 버전(Windows 11 22H2, 24H2 이상, Windows 10)에서는 아직 직접 확인하지 못했습니다. 문제가 있으면 이슈로 알려 주세요.

## 문제 해결

### 처음 실행 창이 뜨지 않을 때

전에 실행한 적이 있으면(데이터 폴더 `%LOCALAPPDATA%\UsageBar`에 `config.json`이 있으면) 창 없이 시작합니다. 미니 창 우클릭 메뉴에서:

- 맨 위가 **statusline 연결**이나 **다시 연결**이면 누르세요.
- 맨 위가 **statusline 연결 해제**면 이미 연결된 것이니 누르지 마세요. 다만 다른 폴더(다운로드 폴더 등)에 `UsageBar.exe`가 남아 있다면 그 파일과 연결된 것입니다. UsageBar를 종료하고 그 파일을 지운 뒤 다시 실행하면 **다시 연결**이 나옵니다.
- **Windows 시작 시 자동 실행**이 꺼져 있으면 체크하세요.

### "Git for Windows(Git Bash)를 찾지 못했습니다"가 뜰 때

시작 메뉴에서 "Git Bash"를 검색해 보세요. 없으면 [git-scm.com](https://git-scm.com/)에서 Git for Windows를 설치한 뒤 다시 연결합니다. 설치되어 있는데도 뜨면 기본 위치가 아닌 곳에 설치한 경우이니 [Git Bash 경로 알려 주기](#git-bash-경로-알려-주기)를 보세요.

### 값이 `--`에서 바뀌지 않을 때

- 툴팁이 "우클릭 → statusline 연결"이면 아직 연결되지 않은 것입니다.
- "연결됨 — …"이면 Claude Code에서 한 번 응답을 받아 보세요.
- 그래도 그대로면 [알려진 한계](#알려진-한계)의 프로젝트 설정 우선순위와 [Git Bash 경로 알려 주기](#git-bash-경로-알려-주기)를 확인하세요.

### 미니 창이 안 보일 때

- 앱 버튼이 많아 시계 왼쪽에 자리가 없으면 숨습니다. 앱 몇 개를 닫거나 `offsetX`를 확인해 보세요.
- 세로 작업표시줄이면 숨습니다.
- 작업표시줄이 자동 숨김이거나 전체 화면 앱을 쓰는 동안에는 작업표시줄과 함께 숨습니다.
- 어느 경우든 `UsageBar.exe`를 한 번 더 실행하면 메뉴를 열 수 있습니다.

### statusline이 깨졌거나 settings.json을 되돌리고 싶을 때

1. 먼저 메뉴의 **statusline 연결 해제**를 해 보세요.
2. 그래도 안 되면 `%LOCALAPPDATA%\UsageBar\backups\`에서 **가장 최근 백업**(`settings.json.YYYYMMDD-HHmmss`)부터 확인해 settings.json 자리에 복사합니다.
3. UsageBar를 처음 연결하기 전 상태가 필요하면 `settings.json.original`을 씁니다. 그 뒤 직접 바꾼 내용은 사라지니 주의하세요.

**`error.log`:** 데이터 폴더(메뉴의 **데이터 폴더 열기**)에 오류가 기록됩니다. 이슈를 올릴 때 참고가 됩니다(입력 원문은 들어 있지 않습니다).

## 제거

> exe를 지우거나 옮기기 **전에** 1·2를 먼저 하세요. 그러지 않으면 settings.json과 자동 실행 레지스트리에 옛 경로가 남습니다(기존 statusline을 감싼 경우에는 그 statusline이 계속 동작합니다).

1. 우클릭 → **statusline 연결 해제**
2. **Windows 시작 시 자동 실행** 체크 해제 → **종료**
3. `UsageBar.exe`(또는 `%LOCALAPPDATA%\Programs\UsageBar` 폴더)와 데이터 폴더 `%LOCALAPPDATA%\UsageBar`(백업 포함)를 지웁니다.

## 직접 빌드

Windows에 들어 있는 .NET Framework 4.8의 C# 컴파일러(`csc.exe`)만 씁니다. SDK·Visual Studio·PowerShell·관리자 권한이 필요 없습니다. 명령 프롬프트(cmd)에서:

```
git clone https://github.com/NasKim311/code-usage-taskbar.git
cd code-usage-taskbar
build.cmd
dist\tests.exe
```

- 결과물: `dist\UsageBar.exe`(앱), `dist\tests.exe`(자동 테스트).
- 임시 파일 문제로 `CS1583`·`CVT1108` 오류가 가끔 나면 다시 실행하세요(백신 검사 등의 영향으로 추정합니다).
- `spikes/`는 개발 중 화면·동작을 확인한 도구이고, `docs/superpowers/`는 설계서와 구현 계획입니다. 둘 다 `UsageBar.exe`에는 들어가지 않습니다.

## 라이선스

[MIT](LICENSE) © 2026 NasKim311

이 프로그램은 Anthropic과 관계없는 비공식 프로그램입니다. "Claude"와 "Claude Code"는 Anthropic의 상표이며, 이 프로젝트는 이름을 설명 목적으로만 씁니다.
