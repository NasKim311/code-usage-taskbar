# UsageBar 8단계: 전체 코드 검토 수정 (v0.1.3 이후 개선)

- 작성: 2026-12-22
- 근거: v0.1.3 전체 코드 검토. 영역 6곳(A 브리지·데이터, B 연결·원복, C 작업표시줄 배치, D 그리기·표시 값, E 앱 수명·메뉴, F 팝업 창)을 reviewer로 보고 review-checker 3곳으로 판단. Nas 결정(2026-12-22, 추천안대로): 아래 Step 2~11을 고치고, 나머지는 나중 또는 고치지 않음. 설계서 변경은 머리 "전체 검토 결정"과 16장 12~14번.
- 진행 방식: 작업 항목마다 CLAUDE.md의 3단계(구현 → reviewer → review-checker → 고치기 전 보고 → Nas 결정 반영). 끝나면 v0.1.4 배포 여부를 정한다.

## 작업 항목

- [x] **Step 1: 설계서에 결정 반영** (Nas 확인) — 머리 "전체 검토 결정", 3장 파일 위치(`CLAUDE_CONFIG_DIR` 완전한 경로), 5.1 4(`.original`은 새 연결만), 5.1 표(`time`·`!` 거부), 6.4(지역 설정 변경은 다시 시작할 때 반영), 6.7(작업 영역보다 높은 패널은 그대로), 8장(N/A 크기는 6.1), 12.1 TaskbarHost(자동 숨김 중 배치), 12.2 첫 항목(Windows 10 작업표시줄 사각형), 16장 12~14번.
- [x] **Step 2: 자동 숨김 중 배치 (C1, 높음)** — 작업표시줄이 자동 숨김으로 내려가 있는 동안 폭이 바뀌면(자물쇠 생김·없어짐, offsetX, 숨었던 창이 다시 나타남) 붙인 창이 작업표시줄 밖에 놓이고, 다시 나타나도 "같은 자리"라 옮기지 않아 계속 안 보임. 붙인 창의 클라이언트 좌표를 배치에 쓴 `slot.Rect` 기준으로 계산하고, BarWindow의 같은 자리 비교를 실제로 넘긴 클라이언트 좌표로 한다. `Bounds`(툴팁·패널 기준)는 지금처럼 화면 좌표. 좌표 계산을 순수 함수로 떼어 테스트. 같은 파일의 `slots.Values` 순회 3곳을 복사본으로(C10).
  - 2026-12-22 완료: `WindowRules.ChildPosition`(basis 우선, 비면 지금 사각형)·`SamePlace`(넘길 자리와 화면 사각형이 모두 같을 때만 건너뜀), BarWindow가 둘을 씀. 검토(reviewer → review-checker) 뒤 Nas 결정(추천안대로): 테스트를 시나리오(보일 때 → 숨은 동안 폭 변경 → 다시 나타남 → 작업표시줄 위치 변경)로, 작업표시줄이 옮겨지면 예전처럼 다시 놓아 맨 앞으로(화면 사각형 비교 추가), 설계서 상태 줄·5.1 표 `\|` 표기, 두 번 호출로 원점 구하기는 그대로. 빌드 ok, 테스트 244개 3회 통과.
- [x] **Step 3: 패널 중복 그리기 없애기 (F1 a·b·d, 중간)** — 열림이 끝날 때 그려 둔 카드·그림자를 마지막 `Show`에 다시 쓰고, 캐시는 `Vanish`에서만 버린다. 첫 장면 비트맵을 만든 뒤에 움직임 시계를 시작한다. 장면당 비용은 16장 14번.
  - 2026-12-22 구현: `PopupImageCache`(key별 그림 보관, 사본 주기), `ShadowedPopup.ShadowKey`·그림자 함수를 받는 `Show`, PanelWindow가 열기 장면·열림 끝(사본)·닫기 장면에 같은 카드·그림자를 쓰고 Vanish에서만 버림, 새로 나타날 때 `Prepare`로 미리 그린 뒤 시계 시작.
  - 검토 반영(Nas 결정: 추천대로): ① 다른 미니 창으로 옮길 때도 미리 그리게 "새로 나타남"을 두 분기 뒤에서 한 번만 판정 ② 캐시 테스트 이름을 `ImageCacheKeepsOnePicturePerKey`로 바꾸고 그리기 실패 뒤 다시 그림·사본 픽셀 일치 추가(패널 흐름 테스트는 F3로) ③ 열림 끝도 장면과 같은 `CardImage`·`ShadowImage`를 지나 사본(`PopupImageCache.CopyOf`)을 줌 ④ 효과 꺼짐에서도 열린 동안 보관하는 것은 그대로. 빌드·spikes ok, 테스트 245개 3회 통과.
- [x] **Step 4: 파일 쓰기 경쟁과 1176 복구 (A1·B2, 낮음)** — `SharedFile.WriteAtomic`이 쓰는 순간의 `File.Exists` 대신 읽을 때의 상태로 Move/Replace를 고른다(그새 바뀌면 예외 → 기존 재시도가 다시 읽어 병합). `File.Replace`가 1176(0x80070498)으로 실패하고 대상이 없고 임시 파일이 있으면 임시 파일을 대상 이름으로 되살리고, 되살리지 못하면 임시 파일을 남긴다. 결정적 회귀 테스트.
  - 2026-12-22 구현: `WriteAtomic(path, text, tmp, existed)`(읽을 때 있었으면 Replace만, 없었으면 Move만), 1176이면 임시 파일을 대상 이름으로 되살리고 실패하면 남김(테스트용 replace 함수를 받는 internal 오버로드). 호출 3곳: usage.json은 `Load` 결과, config.json은 없을 때 false·손상 보관 뒤 true, settings.json은 `expectedOldText != null`(그새 생겼거나 지워졌으면 `SettingsChangedException`). 설계서 4.2 저장 줄에 "읽을 때 기준" 보충(Nas 확인 항목). 테스트 2개 추가.
  - 검토 반영(Nas 결정: 추천대로): ① 되살리기도 실패하면 `ReplacementLostException`(1176·1177 코드와 임시 파일 경로), `Apply`가 방금 만든 백업을 덮지 않게 복사해 되돌리고 임시 파일을 지운 뒤 저장 실패로 안내(되돌리기도 실패하면 5.1 한계) ② 1177도 같은 처리 ③ `Apply`에 replace 함수를 받는 internal 오버로드, "1176 + 되살리기 막힘 → 백업으로 되돌림·저장 실패"와 "읽은 뒤 지워짐 → 바뀜 안내·되살리지 않음" 테스트(usage.json 재시도 병합 테스트는 Step 11) ④ 설계서 4.2 "표시 초기화로 지워졌으면", 5.1 6 저장·한계 문장, 머리 기록, 주석 정정. 빌드 ok, 테스트 248개 3회 통과.
- [x] **Step 5: 읽기 전용 settings.json 백업 (B1, 낮음)** — 백업(`.original` 포함) 복사 뒤 속성을 Normal로, 정리할 때 읽기 전용을 풀고 지운다. 테스트.
  - 2026-12-22 구현: `Backup`이 `.original`·시각 백업 복사 뒤 `PlainAttributes`(Normal, 실패해도 넘어감), `PruneBackups`가 읽기 전용이면 풀고 지움. 테스트 `BackupsOfAReadOnlySettingsFileCanBePruned` 추가, 읽기 전용으로 "지우지 못함"을 흉내 내던 `ApplyWritesEvenIfOldBackupCannotBeDeleted`는 파일을 열어 잡는 방식으로 바꿈.
  - 검토 반영(Nas 결정: 추천대로): ① Normal 대신 읽기 전용·숨김·시스템 비트만 뺌(Archive 등 유지) ② 테스트는 그 비트가 없는지만 확인(압축·암호화 TEMP에서도 통과) ③ 정리 Delete의 권한 실패 경로 테스트는 그대로 ④ 설계서 5.1 4 한 문장과 머리 기록. 예전 버전의 숨김 `.original`과 되돌린 settings.json의 숨김 속성은 그대로. 빌드 ok, 테스트 249개 3회 통과.
- [x] **Step 6: 짝 없는 서로게이트 (A2=B4, 낮음)** — `Json.WriteString`에서 짝 없는 서로게이트만 `\uXXXX`로 쓴다. 테스트.
  - 2026-12-22 구현 중 확인: JavaScriptSerializer가 읽을 때 이미 `\ud800`을 U+FFFD로 바꿔(작은 프로그램으로 확인) 쓰는 쪽만 고쳐서는 settings.json 값을 지킬 수 없음. Nas 결정(추천대로): 짝 없는 서로게이트 이스케이프가 든 settings.json은 연결·해제 때 JSON 오류로 거부(`Json.HasLoneSurrogateEscape`, `TryParseRoot`), 쓰는 쪽 이스케이프는 해가 없어 유지. 설계서 5.1 2와 머리 기록. 테스트 3개(`LoneSurrogatesAreEscaped`, `FindsLoneSurrogateEscapes`, `LoneSurrogateEscapeIsRejectedNotRewritten`).
  - 검토 반영(Nas 결정: 추천대로): ① 메뉴 상태(`GetState`)는 엄격 JSON+읽기만으로 판정(`TryReadRoot`), 다시 쓸 수 없는 값이 있어도 실제 연결·경로 불일치를 보임(`\/Date`도 같이) ① 문구: JSON 오류 안내에 "다시 쓸 수 없는 값(짝 없는 \uD800 등)" 보충 ② 짝 없는 서로게이트가 든 exe 경로는 연결 거부(`IsSafeExePath`, 안내 제목 "$, ` 또는 쓸 수 없는 글자") ③ 상태 테스트 `StateFollowsWhatClaudeCodeReads`, 스캐너 경계 4개, JavaScriptSerializer 전제 테스트, 테스트 위치 이동 ④ 쓰는 쪽 이스케이프 유지. 설계서 5.3·5.1 `<exe>`·머리 기록. 빌드 ok, 테스트 253개 3회 통과.
- [x] **Step 7: 첫 실행 안내 소실 (E1, 낮음)** — 첫 실행 안내가 아직 뜨기 전에 온 두 번째 실행·메뉴 요청은 메뉴 대신 안내를 띄운다(`firstRunPending`).
  - 2026-12-22 구현: `FirstRunGate`(Arm/Take, 한 번만), `OnStarted`가 세우고 `FirstRunWhenStarted`를 예약, `ShowAppMenu`는 대화상자가 없고 안내가 남아 있으면 메뉴 대신 `FirstRunAsync`. 테스트 `FirstRunIsShownOnceByWhicheverComesFirst`.
  - 검토 반영(Nas 결정: 추천대로): ① 설계서 6.6 한 문장과 머리 기록 ② 주석 정정(예약보다 먼저 올 수 있는 것은 Start 도중 쌓인 두 번째 실행 알림뿐, busy 확인은 방어용) ③ 순서 판단을 `FirstRunGate.MenuRequest(busy)`·`Scheduled(busy)`로 옮기고 순서 시나리오 테스트, `Pending` 삭제(시작 예약 회귀는 F3) ④ 6.5 주석 위치. 빌드 ok, 테스트 254개 3회 통과.
- [x] **Step 8: `time`·`!`로 시작하는 명령 거부 (B3, 낮음)** — 5.1 표 새 줄. 테스트.
  - 2026-12-22 구현: `StatusLineCommand.StartsWithPipelineKeyword`(앞 공백·탭 뒤 첫 단어가 `time`·`!`이고 뒤가 공백·탭·끝), `Parse`가 Compound로 봄 → RejectedCompound(수동 설정 안내). 테스트 `PipelineKeywordsAtTheStartAreRejected`.
  - 검토 반영(Nas 결정: 추천대로): ① 단어 끝을 bash 메타문자(공백·탭·`(`·`)`·`<`·`>`)로 판단(`time(cat)`·`time<in cat`·`!>out cat` 등도 거부) ② README 한/영 "자동 연결을 하지 않는 경우"에 한 줄(문구는 review-checker 제안, Nas 확인), 안내 창 문구는 그대로 ③ 경계 테스트(`time -p`, 탭, 메타문자 6개, `\time`·`TIME`·`A=1 time`·`( time x )`·`time=1 cat`은 Single, 수동 형태 해제) ④ `RejectedCompound` 주석. 예전 버전이 감싼 `… | time x` 안내는 Step 12에서 릴리스 노트로 정함. 빌드 ok, 테스트 255개 3회 통과.
- [x] **Step 9: `.original`은 새 연결만 (B5, 낮음)** — 결과가 새 연결(Connected)일 때만 `.original`을 만든다. 테스트.
  - 2026-12-22 구현: `SettingsFlow.Apply`가 `connect && Plan.Outcome == Connected`를 `ClaudeSettings.Apply`의 `newConnection`(이름 바꿈, 예전 `isConnect`)으로 넘김. 테스트 `OriginalBackupIsMadeOnlyForANewConnection`(경로 갱신은 원본 없음·시각 백업은 있음, 해제 뒤 새 연결 때의 상태가 원본). 설계서 5.1 4는 Step 1에서 반영됨.
  - 검토 반영(Nas 결정: 추천대로): `ClaudeSettings.Apply`에 `newConnection` 뜻 주석 한 줄. 연결 흐름 테스트에 형태별 경우 추가는 그대로(형태별 결과는 ClaudeSettingsTests에 있음). 예전 버전의 연결된 상태 `.original`은 지우지 않음(릴리스 노트는 Step 12). 빌드 ok, 테스트 256개 3회 통과.
- [x] **Step 10: `CLAUDE_CONFIG_DIR` 완전한 경로 (B6, 낮음)** — 완전한 경로가 아니면 BadConfigDir, `USERPROFILE`이 없으면 `Environment.GetFolderPath(UserProfile)`. 테스트.
  - 2026-12-22 구현: `AppPaths.ClaudeConfigDir`가 완전한 경로가 아닌 `CLAUDE_CONFIG_DIR`에 ArgumentException(기존 흐름이 BadConfigDir·상태 읽기 path-error로 처리), `USERPROFILE`이 없으면 사용자 폴더 함수(기본 GetFolderPath), 그것도 없으면 예외. `IsFullPath`를 GitBash에서 `AppPaths`로 옮겨 함께 씀. 테스트 `ClaudeConfigDirNeedsAFullPath`. 설계서 3장은 Step 1에서 반영됨.
  - 검토 반영(Nas 결정: 추천대로): 사용자 폴더도 모르면 거부(같은 안내)를 설계서 3장·머리 기록에 적음, 경계 테스트 추가(`C:`, 따옴표 값, `//서버/…`, USERPROFILE 공백·우선순위), 안내 창(한/영)과 README 한/영 193줄에 전체 경로 형식 보충. 앞쪽 공백 Trim은 그대로. 빌드 ok, 테스트 257개 3회 통과.
- [x] **Step 11: 브리지 테스트 보강 (A3 a·c·d)** — Step 4 회귀(같이 넣음), 입력 앞 BOM 제거, 손상 + `rate_limits` 없음 때 `--statusline` 출력.
  - 2026-12-23 구현: `UsageStore.SaveMerged`에 읽은 뒤·쓰기 전에 끼워 넣는 internal 오버로드(`beforeWrite`, 시도 번호), 테스트 `SaveRetriesAndMergesWhenAnotherSessionWroteFirst`(쓰는 순간 파일 유무로 되돌리면 실패 확인), `InputWithBomIsParsedAndPassedThrough`, `StatusLineWithCorruptFileAndNoRateLimitsShowsDashes`(8장 `5h -- · 7d --`). 
  - 검토 반영(Nas 결정: 추천대로): BOM 테스트의 `--statusline` 부분을 빈 폴더에서 따로 실행, 손상 테스트에 `[UsageStore.Parse]` 기록과 파일 내용 미기록 확인, 읽은 뒤 표시 초기화로 지워진 경우 테스트 `SaveDoesNotResurrectValuesDeletedAfterRead` 추가(쓰는 순간 파일 유무로 되돌리면 실패 확인). 재시도 뒤 임시 파일 확인은 그대로(같은 이름이라 못 잡고 Step 4 테스트가 확인). 빌드 ok, 테스트 261개 3회 통과.
- [x] **Step 12: Nas 화면 확인과 배포 여부** — 자동 숨김 작업표시줄에서 100% 도달·초기화 때 미니 창이 보이는지(가능하면), 175%가 아니어도 패널 열기·닫기, 첫 실행 안내. 그 뒤 v0.1.4 배포 여부를 정한다.
  - 함께 정할 것: v0.1.4 릴리스 노트에 "v0.1.3 이하에서 `time`·`!`로 시작하는 statusline을 연결했다면 연결 해제 후 README 수동 설정을 따르세요" 한 줄(Step 8 참고), README의 "자동 연결을 하지 않는 경우"에 Step 6 동작(다시 쓸 수 없는 값, exe 경로의 쓸 수 없는 글자)을 넣을지, 예전 버전이 "연결된 상태"로 만든 `settings.json.original`을 릴리스 노트에 적을지(Step 9 참고), 설계서 1장 알려진 한계와 README 283줄을 "`CLAUDE_CONFIG_DIR`를 셸 프로필이나 설정 파일의 `env`(사용자·관리 설정)에만 두었다면"으로 넓힐지(Step 10 참고).
  - 2026-12-23 Nas 결정(모두 추천대로): 릴리스 노트에 `time`·`!` 안내 한 줄 넣음, `.original` 안내는 넣지 않음, README "자동 연결을 하지 않는 경우"에 Step 6 동작(다시 쓸 수 없는 값, exe 경로의 쓸 수 없는 글자) 넣음, 설계서 1장 한계와 README 한/영을 설정 파일 `env`까지 넓힘. README 변경은 3단계 검토.
  - 검토 반영(Nas 결정: 추천대로): 설계서 머리 기록에 2026-12-23 결정 추가, README exe 경로 줄은 안내 창과 같은 "쓸 수 없는 글자"(용어 뺌), 영어 JSON 줄 "a lone `\uD800`", 한계 괄호를 "이 값은 Windows 환경변수에서만 읽음"으로(README 한/영·설계서 1장). 관리 설정 배포 방식 문구는 그대로.
  - 2026-12-23 Nas 화면 확인: 정상. v0.1.4 배포는 미룸(Nas 결정). 배포할 때 `time`·`!` 안내 한 줄은 고정 문구 파일(`.github/release-notes.md`)이 아니라 만들어진 v0.1.4 Release 설명만 Nas가 직접 고쳐 넣는다: "v0.1.3 이하에서 `time` 또는 `!`로 시작하는 statusline 명령을 연결했다면 statusline이 동작하지 않을 수 있습니다. 메뉴에서 연결을 해제한 뒤 README의 수동 설정을 따르세요."

## 나중에 (설계 변경 없음, 이번에는 하지 않음)

A4(LocalAppData 빈 값), A8, C4(보조 작업표시줄 기록 상태), C9(붙이기 실패 기록), D4·D5·D6(테스트), E2(force 상태 읽기), E4(한/영 자리표시자 테스트), E6(관리자 인스턴스 뮤텍스), E8, F3(팝업 흐름 테스트).

- 진행(2026-12-23): A4는 9단계, F3은 10단계, E6은 11단계에서 했다. C4·E2·C9는 12단계, D4·D5·D6·E4는 13단계에서 한다. A8·E8은 Nas 결정(2026-12-23, 추천대로)으로 아래 "고치지 않음"으로 옮겼다(득에 비해 코드가 늘어남).

## 고치지 않음

A5, A6, A7, A8(2026-12-23 옮김), B7, C5, C6, C8, D1, D2, D7, D-B, D-C, E5, E7, E8(2026-12-23 옮김), E9, F2(설계서 6.7에 그대로 둔다고 기록), F4.
