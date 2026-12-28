# UsageBar 13단계: 테스트 보강(전체 검토 D4·D5·D6·E4)

> 작업 방식은 레포의 `CLAUDE.md`를 따른다. 동작은 바꾸지 않고 테스트만 더한다.

- 근거: v0.1.3 전체 검토(8단계 계획 "나중에"). Nas 결정(2026-12-23, 추천대로): 한 단계로 묶는다.

- [x] **Step 1: 테스트 보강** — D4 모든 픽셀 투명도 테스트에 다른 배율·낮은 높이 추가, D5 글자 칸 테스트에 넓음·보통 추정값과 좁음 N/A 추가, D6 대체 글꼴 굵게(600) 생성 테스트, E4 안내 문구 한/영 자리표시자 일치 테스트.
  - 구현: D4 `BarPainterTests.EveryPixelKeepsAlphaOne`에 배율 1.25·1.75 × 높이(가장 낮음, 40px 경계, 48px), 배치와 같은 창 크기. D5 `TextFitsItsColumn`에 넓음·키운 보통·낮은 보통의 추정값(먼저 `—`인지 확인)과 좁음 N/A. D6 `FontsTests.FallbackFontsCanBeBold`(대체 고정폭·산세리프의 Bold, 숫자·한글 600은 Bold). E4 `AppMenuTests.KoreanAndEnglishUseTheSamePlaceholders`(`Strings`의 모든 문자열 필드, 영문 `PanelBandDanger`의 `{2}`를 지우면 실패 확인). 앱 코드 변경 없음. 테스트 304개 3회 통과.
  - 검토 반영(Nas 결정 2026-12-28, 추천대로): ① D5 추정값 픽스처가 Expired 상태인지 직접 확인 ② 설계서 12.1 Fonts·BarPainter·UsageFormatter 줄에 덧붙임 ③ D4 알파 단언(구조상 거의 늘 참)과 D6의 겹치는 `UsesBold` 두 줄은 그대로.
- [x] **Step 2: v0.1.4 배포** — 2026-12-28 Nas 결정: 8~13단계 수정을 담아 버전 `0.1.4`로 배포. 11단계 Step 3(UAC가 켜진 PC의 화면 확인)은 배포 뒤에 한다.
  - `src/AppInfo.cs` 버전 `0.1.4`, 빌드·테스트(304개 3회 통과).
  - Nas: 커밋·푸시 → `git tag v0.1.4` → `git push origin v0.1.4` → Actions 성공·Release 첨부 2개(`UsageBar.exe`, `SHA256SUMS.txt`) 확인.
  - Nas: Release 설명 맨 앞에 한 줄 직접 추가(8단계 Step 12 결정, 고정 문구 파일은 그대로): "v0.1.3 이하에서 `time` 또는 `!`로 시작하는 statusline 명령을 연결했다면 statusline이 동작하지 않을 수 있습니다. 메뉴에서 연결을 해제한 뒤 README의 수동 설정을 따르세요."
  - 결과(2026-12-28, Nas 허락 받고 `gh`로 확인): 태그 v0.1.4 Actions 성공(50s), Release "UsageBar v0.1.4"(정식 배포)에 `UsageBar.exe`(267,264바이트)·`SHA256SUMS.txt` 첨부, 받은 exe의 SHA256이 `SHA256SUMS.txt`와 같음(`059d149f…14dc`), Actions의 "태그와 AppInfo.Version 일치" 확인 통과(exe 속성은 이 PC 정책으로 직접 읽지 못함). Release 설명에 `time`·`!` 안내 줄은 아직 없음(Nas가 직접 넣기로 함).
