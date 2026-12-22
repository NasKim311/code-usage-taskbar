# UsageBar 6단계: 프로그램 폴더 열기 메뉴 (v0.1.1 이후 개선)

- 작성: 2026-12-22
- 근거: Nas 의견 "업데이트로 다시 설치할 때마다 exe 경로를 찾아가기 번거롭다". 자동 업데이트는 설계서 2장(네트워크 통신 없음) 때문에 넣지 않고, 메뉴에 "프로그램 폴더 열기"를 넣기로 결정(2026-12-22).
- 설계서: 6.5 메뉴 항목, 머리 변경 기록
- 진행 방식: CLAUDE.md의 3단계(구현 → reviewer → review-checker → 고치기 전 보고 → Nas 결정 반영)

## 작업 항목

- [x] **Step 1: 설계서에 결정 반영** (Nas 확인) — 6.5에 "프로그램 폴더 열기"(데이터 폴더 열기 아래, 탐색기로 열고 `UsageBar.exe` 선택, 실패하면 열기 실패 안내 + exe 경로). 위치와 exe 선택은 추천안이라 보고 때 확인받는다. → 2026-12-22 Nas 확인(추천안대로).
- [x] **Step 2: 구현** — `MenuCommand.OpenProgramFolder`, 메뉴 순서, 한/영 문구(`프로그램 폴더 열기` / `Open program folder`), `explorer.exe /select,"<exe 경로>"`, 실패 안내. README 메뉴 표와 업데이트 순서. 테스트(메뉴 순서·문구·탐색기 인자). 빌드·테스트 통과. → 2026-12-22 완료: 빌드 ok, 테스트 243개 3회 통과.
- [x] **Step 3: 검토** — reviewer → review-checker → 고치기 전 보고 → Nas 결정 반영. → 2026-12-22 완료: reviewer 낮음 5건, review-checker 판단. Nas 결정(추천안대로): 위치·exe 선택 그대로, exe가 그 경로에 없으면 실패 안내(`File.Exists`), MenuTests 예시 모양은 주석만 고침, spikes RenderSheet '고름 8'과 12.2 수동 목록은 그대로.
- [x] **Step 4: 화면 확인** (Nas) — 메뉴에서 열었을 때 폴더가 열리고 exe가 선택되는지. 그 뒤 배포 여부를 정한다. → 2026-12-22 Nas 확인, 구현 커밋 `1cebe35`.
- [x] **Step 5: v0.1.2 배포** — 2026-12-22 Nas 결정: 버전 `0.1.2`, Release 설명 고정 문서는 그대로.
  - `src/AppInfo.cs` 버전 `0.1.2`, 빌드·테스트.
  - Nas: 커밋·푸시 → `git tag v0.1.2` → `git push origin v0.1.2` → Actions 성공·Release 첨부 2개 확인.
  - 2026-12-22 결과: 버전 커밋 `ada0623`, 태그 실행 성공(49초, 테스트 243개 통과), Release `UsageBar v0.1.2`(Latest, 정식), 첨부 2개, `SHA256SUMS.txt`의 값 `8c059cab…6272cb`가 GitHub의 exe 다이제스트와 일치.
