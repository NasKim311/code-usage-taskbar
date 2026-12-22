# UsageBar 7단계: 제품 이름에서 "Claude Code" 빼기 (v0.1.2 이후 개선)

- 작성: 2026-12-22
- 근거: Anthropic 공식 문서 확인(Claude Code statusline, Claude Code Legal and compliance, Consumer Terms, Usage Policy, Trademark Guidelines). 동작 방식은 위반 조항이 없지만, 제품 이름에 "Claude Code"를 넣는 것("UsageBar for Claude Code")은 허가 없이 할 수 있는 사용으로 읽히지 않는다. Claude Code, 피클 AI, 클로드 듀엣 세 곳의 결론이 같았다. Nas 결정(2026-12-22): 제품 이름을 "UsageBar"로 줄이고 "Claude Code"는 설명 문장에서만 쓴다.
- 설계서: 머리 변경 기록, 1장 이름, 2장 5(상표)
- 진행 방식: CLAUDE.md의 3단계(구현 → reviewer → review-checker → 고치기 전 보고 → Nas 결정 반영)

## 작업 항목

- [x] **Step 1: 설계서에 결정 반영** (Nas 확인) — 머리 변경 기록, 1장 이름 "UsageBar (`UsageBar.exe`)", 2장 5 상표 원칙(제품·기능 이름, exe 속성, 창·대화상자 제목, Release 제목에 Claude·Anthropic 이름을 넣지 않음. 설명 문장에서만 평범한 글자로. ®·™ 기호 없음. 로고·닮은 모양 없음. statusline 입력 외 경로를 쓰지 않음. 근거 문서). 설계서 제목도 "UsageBar — 설계서".
- [x] **Step 2: 구현**
  - `src/AppInfo.cs`: AssemblyTitle·AssemblyProduct·AssemblyDescription을 "UsageBar"로.
  - `src/Localization.cs`: 한/영 `AppTitle`을 "UsageBar"로(대화상자 제목). 설명 문장 속 "Claude Code"(연결 안내, 정보 창 등)는 그대로.
  - README 한/영: 제목 "UsageBar", 첫 문장에 "비공식", 상표 고지에 "이름은 설명 목적으로만 씀", 알려진 한계에 `rate_limits` 의존 문장.
  - `.github/release-notes.md`: 첫 줄의 제품 이름을 "UsageBar"로, "비공식" 추가. Release 제목은 이미 "UsageBar vX.Y.Z".
  - `CLAUDE.md`, `.claude/agents/reviewer.md`·`review-checker.md`, 첫 구현 계획의 제목을 "UsageBar"로.
  - 그대로 둠: 지난 단계 계획(`2026-12-14-usagebar-3-taskbar.md`, `-4-release.md`) 안의 예전 코드 조각은 그때의 기록이라 고치지 않는다. 저장소 이름(`code-usage-taskbar`)과 exe 이름(`UsageBar.exe`)에는 원래 Claude가 없다.
  - 빌드·테스트 통과.
- [x] **Step 3: 검토** — reviewer → review-checker → 고치기 전 보고 → Nas 결정 반영. → 2026-12-22 완료: reviewer 중간 1건·낮음 4건, review-checker 판단. Nas 결정(추천안대로): 설계서 1장 알려진 한계에 `rate_limits` 의존 문장 추가, README 한/영에서 "공식 문서상 Pro·Max·Ultra에서만" 문장 삭제(게이트웨이 경우가 빠져 원문보다 좁음). "비공식" 겹침, 이름 테스트, "Claude Code 구독" 표현은 그대로.
- [x] **Step 4: Nas 확인** — README 첫 화면, 우클릭 → 정보 창 제목, exe 속성(자세히 탭)의 제품 이름. 그 뒤 배포 여부(다음 버전 0.1.3)를 정한다. → 2026-12-22 Nas 확인·커밋, 배포 결정.
- [x] **Step 5: v0.1.3 배포** — 2026-12-22 Nas 결정: 버전 `0.1.3`.
  - `src/AppInfo.cs` 버전 `0.1.3`, 빌드·테스트.
  - Nas: 커밋·푸시 → `git tag v0.1.3` → `git push origin v0.1.3` → Actions 성공·Release 첨부 2개 확인.
  - 2026-12-22 결과: 버전 커밋 `d64b2f1`(태그 v0.1.3), 태그 실행 성공(52초, 테스트 243개 통과), Release `UsageBar v0.1.3`(Latest, 정식), 설명 첫 줄 "UsageBar: … 비공식 프로그램입니다.", 첨부 2개, `SHA256SUMS.txt`의 값 `72c8545d…64c9ae`가 GitHub의 exe 다이제스트와 일치.
