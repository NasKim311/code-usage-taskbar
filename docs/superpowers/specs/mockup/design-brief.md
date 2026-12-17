# 미니 창 디자인 요청서 (디자인 도구에 넘길 정보)

UsageBar 미니 창을 새로 디자인하기 위한 정보다. 값과 규칙은 설계서(`../2026-12-14-usagebar-design.md`)에서 가져왔다. 2026-12-17 작성.

## 1. 무엇인가

- Windows 작업표시줄 안, 알림 영역(시계) 바로 왼쪽 빈 자리에 붙는 아주 작은 위젯이다. 모니터마다 하나씩 붙는다.
- Claude Code 구독의 **5시간 한도**와 **7일 한도** 사용률을 늘 보여 준다.
- 위젯을 누르는 동작은 없다. 마우스를 올리면 툴팁(자세한 정보)이 뜨고, 우클릭하면 메뉴가 뜬다. 툴팁과 메뉴는 Windows 기본 모양이라 디자인 대상이 아니다.

## 2. 표시할 수 있는 데이터

| 데이터 | 예시 | 비고 |
|---|---|---|
| 5시간 한도 사용률 | `81%` | 0~100 정수(소수점 아래 버림). 실제로 다 썼을 때만 100% |
| 5시간 한도 초기화까지 남은 시간 | `1h20m` | 표기: `<1m`, `42m`, `1h20m`, `3h05m`, `3d4h` |
| 5시간 한도 초기화 시각 | `오후 3:00` | 지금은 툴팁에만 보임 |
| 7일 한도 사용률 | `59%` | 위와 같음 |
| 7일 한도 초기화까지 남은 시간 | `3d4h` | 위와 같음 |
| 7일 한도 초기화 시각 | `12/18(금) 오전 9:00` | 지금은 툴팁에만 보임 |
| 마지막 갱신 | `3분 전` | 지금은 툴팁에만 보임. 오래되면 위젯을 흐리게 함 |
| 사용률 단계 | 낮음 / 주의 / 위험 | 기본 경계 50%·80%(사용자가 config에서 바꿀 수 있음) |

- 위젯에 무엇을 보이고 무엇을 툴팁으로 돌릴지는 디자인에서 정한다. 최소한 **두 사용률**은 위젯에 보여야 한다.
- 위젯 안 글자는 한/영 공통으로 짧게 쓴다(`5h`, `7d`, `m`·`h`·`d`, `N/A`). 한국어 글자를 넣고 싶으면 영어판도 함께 정해야 한다.

### 표시할 수 없는 데이터

Claude Code가 statusline에 넘기는 입력에는 모델 이름, 비용, 컨텍스트 사용량 같은 값도 있다. 하지만 이 프로그램은 정책상(설계서 2장 3 "최소 저장") 5시간·7일 사용량만 읽고 저장한다. 이런 값을 넣으려면 정책부터 바꿔야 하므로 이번 디자인에는 넣지 않는다. 토큰 수, 남은 메시지 수, 계정 이름도 제공되지 않는다.

## 3. 상태별로 필요한 모습

| 상태 | 언제 | 지금 디자인 |
|---|---|---|
| 정상 | 값이 있을 때 | 사용률 + 남은 시간 + 단계 색 막대 |
| 값 없음 | 아직 연결 안 했거나 첫 응답 전 | `5h --` / `7d --`, 막대 비움 |
| 사용량 정보 없음 | API 키·Bedrock 등 구독이 아닌 로그인 | `5h N/A` / `7d N/A`, 막대 비움 |
| 한쪽만 값 없음 | 한 한도의 값이 안 옴 | 그쪽만 `--` |
| 초기화됨(새 값 기다림) | 초기화 시각이 지났는데 아직 새 응답이 없음 | 그쪽 `0% · —`, 회색 글자, 막대 비움 |
| 오래됨 | 마지막 갱신 뒤 30분(설정값) 지남 | 위젯 전체 50% 흐리게 |

## 4. 크기와 환경

- **높이:** 작업표시줄 높이 안에 들어가야 한다(100% 배율 기준).
  - Windows 11: 48px
  - Windows 10: 40px. '작은 작업 표시줄 단추'면 30px
- **폭:** 지금 기본형은 104px다. 넓을수록 앱 버튼이 많을 때 자리가 없어 숨는 일이 잦아진다.
- **자리가 모자랄 때:** 더 작은 형태로 바꾼다. 지금은 한 줄형(94px), 최소형(65px) 두 단계가 있고, 그래도 모자라면 숨긴다. 새 디자인도 기본형 + 작은 형태 1~2개를 정해 주면 좋다.
- **배율:** 100%·125%·150%·175%에서 같은 모양으로 커진다. 100% 기준으로 디자인하면 된다.
- **테마:** 작업표시줄이 다크(배경 약 `#202020`)일 때와 라이트(배경 약 `#F3F3F3`)일 때 두 버전이 필요하다. 위젯 배경은 투명이다(작업표시줄 색이 그대로 비침).
- **모니터:** 주 모니터와 보조 모니터 작업표시줄에 똑같이 보인다.

## 5. 지킬 것

- **글꼴:** Windows에 기본으로 있는 것만 쓴다. Segoe UI, Segoe UI Variable, Segoe UI Semibold, Consolas, Malgun Gothic(한글) 등.
- **효과:** 그림자·흐림(blur)·글자 외곽선은 피한다. 투명 배경 위에서 지저분해진다. 단색, 그라데이션, 둥근 모서리, 반투명은 된다.
- **색:** 사용률 3단계를 색만으로 구분하지 않거나, 색약이어도 구분되게 고른다. 지금은 파랑·호박·빨강이다(초록 대신 파랑).
- **상표:** Anthropic 로고와 닮은 모양(별·꽃 모양)과 Claude 주황색(`#D97757` 계열)은 쓰지 않는다. "Claude" 글자도 위젯에 넣지 않는다.
- **움직임:** 애니메이션은 넣지 않는다. 값은 몇 분에 한 번 바뀐다.

## 6. 디자인 도구용 프롬프트 (영어, 그대로 붙여 넣기)

```
Design a tiny Windows 11 taskbar widget (not an app screen). It sits inside the taskbar, just left of the system tray and clock.

Size: 48px tall (Windows 11 taskbar at 100% scale), about 100px wide. Also show a compact version about 65-90px wide for when space is short. Transparent background: it must look good on a dark taskbar (#202020) and a light taskbar (#F3F3F3); show both.

Content: Claude Code subscription usage for two limits:
- "5h" limit: usage percent (e.g. 81%) and time until reset (e.g. 1h20m)
- "7d" limit: usage percent (e.g. 59%) and time until reset (e.g. 3d4h)
Usage has three levels: below 50% (low), 50-80% (warning), 80% and above (danger). Levels must be distinguishable for color-blind users. Do not use orange like #D97757 and do not use star or flower shapes.

Also show these states: no data ("--"), not available ("N/A"), a limit that just reset and is waiting for new data (gray "0%"), and stale data (whole widget dimmed).

Use only Windows system fonts (Segoe UI or Segoe UI Variable). No drop shadows, blur, glow, or animation. Flat, crisp, native to Windows 11. Show the widget at 1x and 2x zoom next to a mock taskbar clock.
```
