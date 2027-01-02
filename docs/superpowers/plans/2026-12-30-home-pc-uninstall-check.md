# 집 PC 인수인계: 14단계 Step 5 화면 확인

> 회사 PC에서 만든 "UsageBar 제거…" 메뉴를 집 PC에서 실제로 눌러 확인한다.
> **실제 데이터 폴더와 settings.json 백업이 지워지는 확인이다.** 3장의 백업을 하기 전에는 제거를 누르지 않는다.

- 작성: 2026-12-30, 회사 PC
- 대상: `2026-12-29-usagebar-14-uninstall-menu.md`의 Step 5(14단계). 설계는 설계서 6.5, 11.3.
- 집 PC 레포: `C:\project\2026\code-usage-taskbar`
- **집 PC 진행 결과 (2027-01-02):** 레포 맞추기, 빌드, 테스트(327개 통과), 백업, 연결, 자동 실행까지 했고 메뉴에 "UsageBar 제거…"가 보인다. **메뉴로 제거를 두 번 실행했고(12:44, 12:52) 두 번 모두 연결, 자동 실행, 데이터 폴더가 지워지고 settings.json이 연결 전 백업과 똑같아졌다.** ①은 Nas 결정으로 건너뜀. 화면에서만 볼 수 있는 것 중 탐색기가 열리는 것은 확인(Nas), Enter 취소와 확인 창의 글, 첫 실행 안내는 확인 안 함. 환경: Windows 11 Pro 10.0.26300, 배율 150%, UAC 켜짐. 원래 statusline 명령은 없었고(`--statusline`으로 연결), 새 빌드 exe는 바탕화면(OneDrive)에 두었다.

## 1. 지금 상태

- 14단계 Step 1~4(결정, 판단 로직, 데이터 폴더 지우기, 메뉴와 흐름)는 구현과 검토, 커밋까지 끝났다. 자동 테스트 327개 통과(회사 PC).
- **제거 흐름은 실제 앱에서 한 번도 실행하지 않았다.** 확인 창 모양, Enter가 취소인지, 전체 흐름은 이번에 처음 본다.
- 남은 것: Step 5(이 문서), Step 6(배포 여부, Nas 결정).
- 버전은 아직 `0.1.4`라서 "정보" 창으로는 배포된 v0.1.4와 구분할 수 없다. 우클릭 메뉴의 "정보"와 "종료" 사이에 **UsageBar 제거…**가 있으면 새 빌드다.

## 2. 레포 맞추기와 빌드 (Git Bash)

집 PC 사본이 작성자 다시 쓰기(2026-12-22) 전의 기록이면 합치면 안 된다. 먼저 받기만 하고 확인한다.

```bash
cd /c/project/2026/code-usage-taskbar
git status
git fetch origin
git merge-base --is-ancestor HEAD origin/main && echo "이어짐" || echo "갈라짐"
```

- **고친 파일이 있으면** 멈추고 먼저 내용을 확인한다.
- **"이어짐"**: `git pull --ff-only`
- **"갈라짐"**: `git pull` 하지 않는다. `git show origin/main:docs/superpowers/plans/2026-12-22-home-pc-sync.md`로 문서를 열어 그대로 따른다.

어느 쪽이든 이 레포의 커밋 작성자를 확인한다. 비어 있으면 PC 전역 설정의 이름과 메일이 공개 저장소에 올라갈 수 있다.

```bash
git config --local user.name    # NasKim311
git config --local user.email   # 106944544+NasKim311@users.noreply.github.com
```

다르거나 비어 있으면 `home-pc-sync` 문서의 3번 명령으로 정한다.

빌드와 테스트:

```bash
cmd //c '.\build.cmd'    # [build] ok. CS1583·CVT1108이 나면 다시 실행
dist/tests.exe | tail -1 # 327 run, 0 failed
```

실패한 테스트가 있으면 `dist/tests.exe | grep ^FAIL`로 **이름을 적어 둔다.** 회사 PC에서 검토 중 한 번, 이름을 남기지 못한 실패가 있었고 원인을 모른다.

## 3. 준비

- [x] **지금 상태 적기** (읽기만 한다)

  ```bash
  S="${CLAUDE_CONFIG_DIR:-$HOME/.claude}/settings.json"
  grep -A4 '"statusLine"' "$S"
  reg query 'HKCU\Software\Microsoft\Windows\CurrentVersion\Run' //v UsageBar
  ls -la "$LOCALAPPDATA/UsageBar" "$LOCALAPPDATA/UsageBar/backups"
  tasklist | grep -i usagebar
  ```

- [x] **백업** — 레포 밖에 둔다. settings.json의 `env`에 비밀 값이 있을 수 있으니 레포에 넣거나 내용을 공유하지 않는다.

  ```bash
  B="$HOME/usagebar-backup"
  mkdir "$B" && cp "$S" "$B/" && cp -r "$LOCALAPPDATA/UsageBar" "$B/data"
  ls -R "$B"
  ```

  - 데이터 폴더가 없으면(집 PC에서 쓴 적이 없으면) 두 번째 `cp`는 실패해도 된다. settings.json은 반드시 복사돼 있어야 한다.
  - 쓰던 `UsageBar.exe`가 있으면 그것도 `$B`에 복사한다.

- [x] **새 exe로 바꾸기** — 앱을 종료하고 `dist\UsageBar.exe`를 쓰던 위치에 덮어쓴다. 쓰던 것이 없으면 `%LOCALAPPDATA%\Programs\UsageBar\`에 둔다. **데이터 폴더 `%LOCALAPPDATA%\UsageBar` 안에는 두지 않는다.**
- [x] **시작 조건 맞추기** — 실행해서 statusline을 연결하고 "Windows 시작 시 자동 실행"을 켠다. 메뉴에 "UsageBar 제거…"가 보이는지 확인한다. 이때 statusline에 원래 명령이 있었는지 적어 둔다(4의 ③에서 기대하는 결과가 다르다).

## 4. 확인

위에서부터 순서대로 한다. 결과 칸에 `정상` 또는 본 것을 적는다.

| | 할 일 | 기대하는 결과 | 결과 |
|---|---|---|---|
| ① 멈춤 | settings.json의 명령에서 `--tee \|\|`를 `--tee  \|\|`(공백 두 칸)로 바꿔 저장하고 "UsageBar 제거…"를 누른다. 원래 명령이 없어 `--statusline`으로 연결됐으면 `--statusline` 앞을 공백 두 칸으로 한다 | 확인 창 대신 "settings.json의 statusline에 아직 UsageBar가 있습니다" 안내와 지금 명령이 나온다. 데이터 폴더와 자동 실행이 그대로다 | 확인 안 함 |
| | **공백을 한 칸으로 되돌린다.** 그동안 메뉴에 "statusline 연결"이 보여도 누르지 않는다 | 메뉴가 다시 "statusline 연결 해제"로 보인다 | 확인 안 함 |
| ② 취소 | "UsageBar 제거…"를 누르고 확인 창이 뜨자마자 **Enter** | 창이 닫히고 아무것도 바뀌지 않는다. 앱도 계속 떠 있다 | 확인 안 함 |
| | 다시 눌러 확인 창의 글을 읽는다. 그다음 취소 | settings.json 경로, 자동 실행 해제, 데이터 폴더 경로와 "설정 백업도 함께 삭제됩니다", exe는 지우지 않는다는 말, "길면 10초쯤"이 잘리지 않고 보인다 | 확인 안 함 |
| ③ 제거 | Claude Code에 긴 답을 시키고, **응답하는 중에** 제거한다 | 길면 10초쯤 뒤 탐색기가 `UsageBar.exe`를 선택한 채 열리고 앱이 끝난다 | 앱이 끝남(2회). 탐색기가 열림(Nas). 응답 중이었는지는 확인 안 함 |
| | statusline | 원래 명령이 있었으면 그대로 보인다. 없었으면 settings.json에서 `statusLine` 항목이 없어진다 | 정상(2회). 원래 명령 없음, `statusLine` 항목이 없어짐 |
| | 자동 실행 | 작업 관리자 시작 프로그램에 UsageBar가 없다 | 정상(2회). Run 값이 없어짐 |
| | 데이터 폴더 | `%LOCALAPPDATA%\UsageBar`가 없다 | 정상(2회) |
| ④ 몇 분 뒤 | Claude Code를 계속 쓰다가 5분쯤 뒤 데이터 폴더를 다시 본다 | 다시 생기지 않았다 | 정상(첫 번째 제거 약 7분 뒤) |
| ⑤ 재설치 | exe를 다시 실행한다 | 첫 실행 안내가 뜨고, 연결하면 사용률이 다시 보인다 | 다시 연결됨(Nas). 첫 실행 안내와 사용률은 확인 안 함 |

③~④의 확인 명령(터미널을 새로 열었으면 3장의 `S=`, `B=` 줄을 먼저 다시 실행):

```bash
grep -A4 '"statusLine"' "$S"
reg query 'HKCU\Software\Microsoft\Windows\CurrentVersion\Run' //v UsageBar   # 찾을 수 없다고 나와야 정상
ls "$LOCALAPPDATA/UsageBar"                                                  # 없다고 나와야 정상
```

- "제거한 뒤 확인할 것이 있습니다" 창이 뜨면 내용을 그대로 적는다(남은 자동 실행, 남은 폴더, 끝나지 않은 statusline 실행).
- ④에서 폴더가 다시 생기면 안에 무엇이 있는지 적는다. 알고 남겨 둔 문제다(제거 직후 Claude Code가 옛 명령을 한 번 더 실행한 경우). 지운 뒤 몇 초 기다려 한 번 더 지울지 Nas가 정한다.

## 5. 되돌리기

- **설정만 되살리기:** ⑤ 뒤 앱을 종료하고 `$B/data/config.json`을 `%LOCALAPPDATA%\UsageBar\`에 복사한 뒤 다시 실행한다.
- **settings.json이 이상해졌으면:** 앱을 종료하고 `$B/settings.json`을 원래 자리에 복사한다. 백업한 뒤 바뀐 다른 설정은 사라지므로 먼저 두 파일을 비교한다. 백업의 명령이 가리키는 위치에 exe가 있어야 사용량이 갱신된다(없어도 원래 statusline은 보인다).
- 모두 끝나고 문제가 없으면 `$B`를 지운다.

## 6. 끝난 뒤

- **모두 정상:** 위 표의 결과를 채우고, 14단계 계획의 Step 5에 체크하고 날짜와 PC 환경(Windows 버전, 배율)을 적는다. 커밋 메시지는 Claude Code가 쓰고 커밋과 푸시는 Nas가 한다. 그다음 Step 6(버전과 배포 시점)을 정한다.
- **이상한 점이 있음:** 고치기 전에 원인과 수정 방향을 Nas에게 보고하고, Nas가 정한 것만 고친다(CLAUDE.md 3단계 진행).
- 레포를 이번에 `home-pc-sync` 문서로 맞췄으면 `2026-12-14-usagebar-4-release.md` 맨 끝의 "집 PC 맞추기"에도 체크한다.

## 7. Claude Code가 지킬 것 (집 PC 세션)

- `git commit`·`git push`를 하지 않는다. `git reset --hard`는 실행하기 전에 Nas에게 묻는다.
- 제거 메뉴는 Nas가 직접 누른다. Claude Code는 확인 전후의 상태를 읽고 비교한다.
- settings.json, 데이터 폴더, Run 레지스트리 값을 바꾸는 일(백업 복사 제외)은 먼저 Nas에게 묻는다.
- 한 번에 한 항목씩 안내하고, Nas가 본 것을 들은 뒤 다음으로 간다.

## 8. 시간이 되면 함께 볼 것 (선택)

집 PC의 UAC가 켜져 있으면 회사 PC에서 할 수 없던 `2026-12-23-usagebar-11-elevated-instance.md` Step 3도 확인할 수 있다. 제거 확인(4)을 모두 끝내고 다시 연결한 뒤에 한다.

```bash
reg query 'HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' //v EnableLUA   # 0x1이면 켜져 있음
```
