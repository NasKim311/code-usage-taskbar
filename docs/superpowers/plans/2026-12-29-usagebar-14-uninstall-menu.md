# UsageBar 14단계: 메뉴로 제거 (v0.1.4 이후 개선)

> 작업 방식은 레포의 `CLAUDE.md`를 따른다(구현 → reviewer → review-checker → Nas 보고 → 결정 반영 → 커밋 메시지). `git commit`·`git push`는 Nas가 한다.

- 작성: 2026-12-29
- 목표: 우클릭 메뉴의 "UsageBar 제거…" 하나로 연결 해제, 자동 실행 해제, 데이터 폴더 삭제를 하고 exe 위치를 보여 준 뒤 끝낸다.
- 설계서: 6.5(메뉴), 11.3(순서와 멈추는 조건), 2장 4·5.1 4(백업 예외)
- 구조: 판단은 `SettingsFlow`(settings.json)와 새 파일 `src/Uninstaller.cs`(기다리기·지우기)에 두어 테스트하고, `GuiApp`(AppMenu.cs)은 순서대로 부르고 대화상자만 띄운다.
- 지킬 것: C# 5(`csc.exe` 4.0.30319), 외부 패키지 없음, 네트워크 통신 없음. 테스트는 실제 `%LOCALAPPDATA%\UsageBar`, 실제 settings.json, 실제 Run 값을 건드리지 않는다(`TestDir`, `Software\UsageBarTests`).
- 권장 노력: **high** — 사용자의 settings.json을 고치고 백업까지 지워 되돌릴 수 없다.

## 파일

| 파일 | 바뀌는 것 |
|---|---|
| `src/AppMenu.cs` | `MenuCommand.Uninstall`, `MenuModel` 자리, `FlowProblem.StillConnected`, `SettingsFlow.PrepareUninstall`·`VerifyRemoved`, `GuiApp.UninstallAsync` |
| `src/Uninstaller.cs` (새 파일) | 브리지 기다리기, 데이터 폴더 지우기 |
| `src/ErrorLog.cs` | `Stopped`: 지운 뒤 기록하지 않음 |
| `src/GuiApp.cs` | `StopWatching`: 타이머·파일 감시 멈춤 |
| `src/Localization.cs` | 한/영 문구 |
| `tests/AppMenuTests.cs`, `tests/ErrorLogTests.cs`, `tests/UninstallerTests.cs`(새 파일) | 테스트 |
| `README.md`, `README.en.md` | 메뉴 표, 제거 |

## 작업 항목

- [x] **Step 1: 남은 결정** (Nas) — 2026-12-29 Nas 결정: 셋 다 추천대로. 설계서 11.3에 적고 16장 15번을 지웠다.
  - ① 브리지 대기 시간. 추천 **10초**: 13장 9에서 잰 추가 지연은 가장 길 때 약 1초라 평소에는 충분하다. 2026-12-29처럼 1분 30초 넘게 밀리는 경우까지 기다리면 멈춘 것처럼 보이므로, 그때는 안내로 처리한다.
  - ② 명령에 `UsageBar.exe`가 있지만 연결된 형태와 다를 때. 추천: 멈추고 직접 빼라고 안내(11.3 3의 "확인되지 않으면 멈춘다"와 같은 처리). README의 수동 설정 형식을 그대로 쓴 명령은 "연결됨"으로 알아보므로 해당하지 않는다.
  - ③ 확인 창의 기본 단추. 추천: **취소**(Enter를 잘못 눌러 백업까지 지우지 않게).

- [x] **Step 2: settings.json 판단** — 테스트를 먼저 쓰고 실패를 확인한 뒤 구현한다.
  - 2026-12-29 구현: 아래 코드 그대로. 테스트 `UninstallDisconnectsOnlyWhenConnected`, `UninstallStopsWhenItCannotBeSure`, `EveryProblemHasItsOwnMessage`. 메뉴에는 아직 연결하지 않음(Step 4). 테스트 307개 3회 통과. 변이 넷(언급 무시, 확인이 연결 상태 무시, 대소문자 구분, 문구 빠짐)을 레포 밖 복사본에서 확인.
  - 검토 반영(Nas 결정 2026-12-29, 추천대로): ① settings.json이 없다고 나오면 `IsMissing`이 위 폴더로 올라가며 정말 없는지 확인하고, 아니면 `Unreadable`(끊긴 드라이브·폴더 연결, 그 자리에 폴더) ② `RunsUsageBar`: `UsageBar.exe` 또는 `UsageBar` + `--tee`·`--statusline` ③ settings.json이 사라진 뒤 다시 제거하면 백업까지 지우는 것은 그대로 ④·⑥·⑦은 Step 4에 적음 ⑤ 두 번 감싼 명령 테스트. 테스트 `UninstallTellsMissingFromUnreachable`, `UninstallIgnoresUnrelatedCommands`, `UninstallStopsAfterRemovingOnlyTheOuterWrap` 추가. 310개 3회 통과, 변이 넷(없음 확인 생략, 위 폴더로 올라가지 않음, 이름만 봄, `--tee`만 봄) 확인. 네트워크 주소는 4~7초 걸려 자동 테스트에 넣지 않음. 아래 코드는 검토 전 모양이고 최종은 `src/AppMenu.cs`.
  - `FlowProblem`에 `StillConnected`를 더하고, `Strings.Problem`과 한/영 문구 `StillConnectedInstruction`·`StillConnectedContent`를 넣는다.

    ```csharp
    // 11.3: 연결되지 않았거나 파일이 없으면 건너뛴다(Problem None, Plan.Changes false).
    // 명령에 UsageBar.exe가 있는데 연결된 형태가 아니면 뗄 수 없으므로 멈춘다.
    public static SettingsFlow PrepareUninstall(Func<string> settingsPath)
    {
        SettingsFlow flow = PrepareDisconnect(settingsPath);
        if (flow.Problem != FlowProblem.AlreadyDisconnected) return flow;
        string command = flow.Plan.OldCommand;
        bool mentioned = command != null && command.IndexOf(StatusLineCommand.ExeFileName, StringComparison.OrdinalIgnoreCase) >= 0;
        flow.Problem = mentioned ? FlowProblem.StillConnected : FlowProblem.None;
        return flow;
    }

    // 11.3 3: 해제한 뒤(건너뛴 경우도) 다시 읽어 확인한다. None이 아니면 아무 파일도 지우지 않는다.
    public static FlowProblem VerifyRemoved(Func<string> settingsPath)
    {
        SettingsFlow flow = PrepareUninstall(settingsPath);
        if (flow.Problem != FlowProblem.None) return flow.Problem;
        return flow.Plan.Changes ? FlowProblem.StillConnected : FlowProblem.None;
    }
    ```
  - 테스트(`AppMenuTests`): 파일 없음·`statusLine` 없음·사용자 명령 → `None`이고 `Changes` false. `--statusline`·`--tee` 두 형태와 다른 위치의 exe → `None`이고 `Changes` true, 이때 `VerifyRemoved`는 `StillConnected`. `Apply` 뒤 `VerifyRemoved`는 `None`이고 원래 명령이 남음. 띄어쓰기가 다른 `--tee` 명령 → `StillConnected`. JSON 오류·UTF-16 → `InvalidJson`, 잠긴 파일 → `Unreadable`, 잘못된 설정 폴더 → `BadConfigDir`.

- [x] **Step 3: 기다리기와 지우기** — `src/Uninstaller.cs`. `BridgeWaitMs`는 ①에서 정한 값이다. 200ms는 확인 간격이다.
  - 2026-12-29 구현: 아래 코드에 더해, 백신 등이 파일을 잠깐 잡고 있는 경우를 위해 `DeleteFolder`가 200ms 간격으로 5번까지 시도한다(계획에 없던 것). 데이터 폴더 자체가 읽기 전용이어도 지운다. 폴더 연결을 만드는 테스트 도우미는 `TestLinks.Junction`으로 옮겨 Step 2 테스트와 함께 쓴다. 메뉴에는 아직 연결하지 않음(Step 4). 테스트 317개 3회 통과, 변이 여섯(연결을 따라감, 읽기 전용, 멈춘 뒤 기록, 한 번만 시도, 자기 자신도 셈, 마지막 확인 생략) 확인.
  - 검토 반영(Nas 결정 2026-12-29, 추천대로): ① 이름이 점·공백으로 끝나는 항목은 건너뜀(`...` 폴더가 위 폴더로 읽혀 밖을 지우던 문제) ② `catch (Exception)`으로 하나가 실패해도 계속 ③ 데이터 폴더 자체가 연결이면 지우지 않고 false ④ 5번 시도를 설계서 11.3 4에 적음 ⑤ `OtherInstances`가 프로세스 목록을 인자로 받아 이름·실패를 테스트 ⑥ 하드 링크는 그대로. ⑦은 Step 4. 테스트 `ALinkedDataFolderIsLeftAlone`, `NamesThatPointElsewhereAreSkipped`, `AFileThatCannotBeChangedDoesNotStopTheRest` 추가. 320개 3회 통과, 변이 넷(좁은 catch, 데이터 폴더 연결을 따라감, 틀린 프로세스 이름, 실패를 0으로) 확인. ①의 변이는 실제로 위 폴더를 지우고 비정상 종료하므로 돌리지 않음(검토에서 재현). 아래 코드는 검토 전 모양이고 최종은 `src/Uninstaller.cs`.

    ```csharp
    // 다른 UsageBar.exe가 없어지면 true, 시간이 다 되면 false.
    public static bool WaitForBridges(Func<int> others, int timeoutMs, Action<int> sleep)
    {
        for (int waited = 0; ; waited += PollMs)   // PollMs = 200
        {
            if (others() == 0) return true;
            if (waited >= timeoutMs) return false;
            sleep(PollMs);
        }
    }

    // 폴더를 통째로 지운다. 하나가 실패해도 나머지를 계속 지우고, 폴더가 남으면 false.
    public static bool DeleteFolder(string dir)
    {
        if (!Directory.Exists(dir)) return true;
        DeleteContents(new DirectoryInfo(dir));
        try { Directory.Delete(dir, false); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return !Directory.Exists(dir);
    }

    private static void DeleteContents(DirectoryInfo dir)
    {
        FileSystemInfo[] entries;
        try { entries = dir.GetFileSystemInfos(); }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException) { return; }
        foreach (FileSystemInfo entry in entries)
        {
            try
            {
                // 예전 버전이 남긴 읽기 전용 백업도 지운다(전체 검토 B1)
                if ((entry.Attributes & FileAttributes.ReadOnly) != 0) entry.Attributes &= ~FileAttributes.ReadOnly;
                var sub = entry as DirectoryInfo;
                // 폴더 연결(정션·심볼릭 링크)은 따라가지 않고 연결만 지운다: 밖의 파일을 지우지 않게
                if (sub != null && (entry.Attributes & FileAttributes.ReparsePoint) == 0) DeleteContents(sub);
                entry.Delete();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
    ```
  - `OtherInstances()`: `Process.GetProcessesByName("UsageBar")`에서 같은 로그인 세션이고 자기 자신이 아닌 것의 수. 목록을 읽지 못하면 1로 본다(확인하지 못했으면 남은 것으로 알린다).
  - `ErrorLog.Stopped`(volatile bool): 참이면 `SafeLogPath`가 null을 돌려줘 `Write`·`Note` 모두 폴더를 만들지 않는다.
  - 테스트: 바로 0, 두 번째에 0, 끝까지 남음(잔 시간의 합 = 대기 시간). 하위 폴더·읽기 전용 파일 포함 삭제, 없는 폴더는 true, 잠긴 파일이 있으면 false이고 나머지는 지워짐, 정션 안쪽 파일은 남음. `Stopped`면 지운 폴더가 다시 생기지 않음(테스트 뒤 되돌림).

- [x] **Step 4: 메뉴와 흐름** — `MenuModel.Build`의 `About`과 `Exit` 사이에 `Uninstall`. 기존 테스트 `MenuShowsOneConnectItemForEachState`의 기대값도 `…,-,About,Uninstall,Exit`로 바꾼다.
  - 2026-12-29 구현: 아래 순서대로. 6의 정리 순서는 테스트할 수 있게 `Uninstaller.Clean`(남은 것은 `UninstallResult`)으로, 본문은 `UninstallText`로 뗐다. 5부터는 `finally`로 꼭 끝낸다. 제거 중에는 시간대 변경이나 예약된 감시 이벤트가 타이머를 다시 켜지 못하게 `removing`을 둠. 해제를 저장한 뒤 확인에서 읽기 문제가 나면 새 안내 `NotVerified`를 띄움(계획에 없던 것, 아래 "볼 것"의 문구 문제). 확인 창 문구는 "실행 중인 UsageBar.exe는 지우지 않습니다". 테스트 326개 3회 통과. 실제 화면과 전체 흐름은 실행해 보지 않음(실제 데이터 폴더를 쓰므로 Step 5에서 Nas가 확인).
  - 2026-12-29 검토 반영(Nas 결정, 모두 추천대로): 해제 저장과 확인을 `SettingsFlow.DisconnectAndVerify`로 떼어 테스트하고, 멈출 때 남은 명령을 보임. 기록 멈추기 테스트 보강. 남은 항목 창 제목을 "제거한 뒤 확인할 것이 있습니다"로, 확인 창에 "길면 10초쯤 걸립니다" 추가. README의 옮기기 안내 링크를 "직접 제거"로 바꾸고 1번에 메뉴에 연결 해제가 없을 때를 더함. `NotVerified` 안내 승인. 확인 직후 새로 시작된 브리지가 폴더를 다시 만들 수 있는 문제는 고치지 않고 Step 5 ③에서 본다. 생기면 지운 뒤 기다려 한 번 더 지우는 시간을 Nas가 정한다. 테스트 327개 3회 통과.
  - reviewer가 원본 테스트를 11회 돌리는 중 1회에서 1개가 실패했으나 이름을 남기지 못함. 그 뒤 다시 나오지 않았고 원인은 모른다. 다시 나오면 실패한 테스트 이름을 적는다.
  - Step 2 검토에서 넘어온 것(Nas 결정 2026-12-29): `ShowProblem`이 `StillConnected`일 때도 지금 명령을 보임. 연결되지 않았으면 확인 창에 "연결 안 됨: <settings.json 경로>"(11.3 1). `UnreadableContent`(한/영)에 "드라이브나 네트워크 폴더가 연결되지 않았을 수 있습니다"를 더함.
  - Step 3 검토에서 넘어온 것(Nas 결정 2026-12-29): 6의 백그라운드 작업에서 예상 못 한 예외가 나도 "남음"으로 처리하고 7·8을 꼭 지난다. exe가 데이터 폴더 안에 있어 남았으면 그 이유를 알린다(11.3 4). `UninstallAsync`는 `RunAsync` 안에서 끝까지 await한다(`menuBusy`가 다시 연결을 막게).
  - 구현할 때 볼 것: 실행 중이 아닌 다른 `UsageBar.exe`가 데이터 폴더 안에 있으면 함께 지워져 "UsageBar.exe는 지우지 않습니다" 문구와 어긋난다. 해제를 저장한 뒤 `VerifyRemoved`가 `InvalidJson`이면 "이 파일을 바꾸지 않았습니다"라는 기존 문구가 사실과 다르다(그 사이 다른 프로그램이 파일을 망가뜨린 드문 경우).
  - 문구: `UsageBar 제거…` / `Uninstall UsageBar…`, 단추 `제거` / `Uninstall`. 확인 창 본문은 하는 일만 적는다: 연결 해제(대상 파일, 다른 위치면 exe 경로), 자동 실행 해제, 데이터 폴더 경로와 "설정 백업도 함께 삭제됩니다", "UsageBar.exe는 지우지 않습니다. 끝나면 탐색기로 위치를 보여 줍니다".
  - `TaskDialogs.Confirm`에 기본 단추를 고르는 인자를 더한다(③). 연결·해제 확인 창은 지금 그대로 둔다.
  - `UninstallAsync` 순서:
    1. `PrepareUninstall`. 문제가 있으면 `ShowProblem` 뒤 끝낸다.
    2. 확인 창. 취소면 끝낸다.
    3. `Plan.Changes`면 `SettingsFlow.Apply`(백업·저장). 실패하면 안내하고 끝낸다.
    4. `VerifyRemoved`가 `None`이 아니면 안내하고 끝낸다. 3·4에서 끝낼 때는 `RefreshStateAsync(true)`로 메뉴 상태를 맞추고 앱은 계속 실행한다.
    5. `StopWatching`(타이머 4개와 파일 감시 2개). 1분 타이머가 감시를 다시 걸지 못하게 타이머를 먼저 멈춘다.
    6. 백그라운드에서 `TrySetAutoStart(false)` → `WaitForBridges` → `ErrorLog.Stopped = true` → `DeleteFolder`.
    7. 실패한 것이 있으면 한 창에 모아 알린다: 자동 실행 값, 남은 폴더 경로, 끝나지 않은 브리지(폴더가 다시 생길 수 있음).
    8. `OpenProgramFolder`. 실패하면 기존 열기 실패 안내와 exe 경로. 그 뒤 `Exit()`.
  - 테스트: 메뉴 자리와 한/영 문구, 확인 창 본문(연결됨, 미연결, 다른 위치), 남은 항목 문구.
  - README 한/영: 메뉴 표에 한 줄, "제거"를 메뉴로 하는 방법(먼저)과 직접 하는 방법으로 나눈다.
  - 설계서: 6.5·11.3의 "구현 전" 삭제, 3장 소스 표에 `src/Uninstaller.cs`, 12.1에 Uninstaller 줄과 제거 판단(Step 2) 테스트.

- [x] **Step 5: Nas 화면 확인** — 실제 데이터 폴더와 백업이 지워진다. 시작 전에 `%LOCALAPPDATA%\UsageBar`와 `settings.json`을 다른 곳에 복사해 둔다. 집 PC에서 한다(2026-12-30 Nas 결정). 준비, 순서, 결과 칸은 `2026-12-30-home-pc-uninstall-check.md`.
  - ① 확인 창이 뜨자마자 Enter를 누르면 취소되고 아무것도 바뀌지 않음. settings.json의 명령을 `--tee  ||`처럼 띄어쓰기를 바꾸면 확인 창 대신 안내가 뜨고 데이터 폴더와 자동 실행이 남음(확인한 뒤 되돌린다) ② 연결된 상태에서 제거: 기존 statusline이 계속 보이고, 작업 관리자 시작 프로그램에서 사라지고, 데이터 폴더가 없고, 탐색기에 exe가 선택됨 ③ Claude Code가 응답하는 중에 제거하고, 몇 분 뒤에도 데이터 폴더가 다시 생기지 않음 ④ exe를 다시 실행하면 첫 실행 안내가 뜨고 다시 연결됨
  - 2027-01-02 집 PC: 준비(빌드, 백업, 연결, 자동 실행)와 메뉴 표시까지 확인. 메뉴로 제거를 두 번 실행해 연결, 자동 실행, 데이터 폴더가 지워지고 settings.json이 연결 전과 같아진 것을 확인. 첫 번째 제거 약 7분 뒤에도 폴더가 다시 생기지 않음. 끝난 뒤 탐색기가 열림(Nas). 멈춤 안내는 Nas 결정으로 건너뜀. Enter 취소, 확인 창의 글, 첫 실행 안내, `--tee` 연결의 제거는 확인 안 함. → 일부만 확인하고 나머지는 생략, Step 5는 여기서 닫음(Nas 결정 2027-01-02).

- [x] **Step 6: 배포 여부** (Nas) — 버전과 시점을 정한다(11.2).
  - 2027-01-02 Nas 결정: 버전 `0.1.5`로 배포. 원래 statusline 명령이 있을 때의 제거(`--tee`)는 자동 테스트로만 확인한 채 배포한다.
  - Nas: 커밋·푸시 → `git tag v0.1.5` → `git push origin v0.1.5` → Actions 성공·Release 첨부 2개(`UsageBar.exe`, `SHA256SUMS.txt`) 확인. 확인되면 이 단계에 체크한다.
  - 결과(2027-01-02, GitHub 공개 API로 확인): 태그 v0.1.5 Actions 성공(62s), Release "UsageBar v0.1.5"(정식 배포)에 `UsageBar.exe`(278,528바이트)·`SHA256SUMS.txt` 첨부, 받은 exe의 SHA256이 `SHA256SUMS.txt`와 같음(`ebfc576c…0b62`), exe 속성 버전 0.1.5.

## 단계마다 확인

- `cmd //c '.\build.cmd'` → `[build] ok`. `CS1583`·`CVT1108`이 나면 다시 실행한다(README "직접 빌드").
- `dist/tests.exe` → `0 failed`(시작 시점 304개, 2026-12-29).
- 새 판단마다 일부러 틀리게 바꿔 테스트가 실패하는지 확인하고 되돌린다.
