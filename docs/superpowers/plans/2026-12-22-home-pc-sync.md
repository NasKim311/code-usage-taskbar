# 집 PC 맞추기 (작성자 다시 쓰기 뒤)

> **집 PC에서 이 레포를 처음 열 때, `git pull` 하기 전에 이 문서부터 읽는다.**
> 집 PC의 사본에는 이 문서가 아직 없을 수 있다. GitHub 웹에서 열어 읽는다:
> `https://github.com/NasKim311/code-usage-taskbar/blob/main/docs/superpowers/plans/2026-12-22-home-pc-sync.md`

- 작성: 2026-12-22, 회사 PC
- 대상: 집 PC의 레포 사본 `C:\project\2026\code-usage-taskbar`
- 관련: 배포 계획 `2026-12-14-usagebar-4-release.md`의 R4 Step 1(작성자 다시 쓰기)과 맨 끝 "v1 배포 뒤 남은 일"

## 왜 해야 하나

2026-12-22 회사 PC에서 이 레포의 커밋 기록 전체(당시 43개)의 작성자·커미터를 `NasKim311 <106944544+NasKim311@users.noreply.github.com>`으로 다시 쓰고 GitHub에 강제 푸시했다(설계서 11.2). 회사 이름·회사 메일·개인 메일이 공개 저장소에 드러나지 않게 하려는 것이다.

그래서 GitHub의 기록과 집 PC 사본의 기록은 이제 **서로 다른 기록**이다.

- 집 PC에서 평소처럼 `git pull`을 하면 예전 기록과 새 기록이 합쳐진다. 그 상태로 푸시하면 지운 작성자 정보가 든 예전 커밋이 공개 저장소에 다시 올라간다.
- 집 PC의 전역 git 작성자 메일은 개인 메일이다. 이 레포에 작성자를 따로 정하지 않으면 집 PC에서 만드는 새 커밋에 개인 메일이 들어간다.
- GitHub 계정의 "Block command line pushes that expose my email"이 켜져 있어서, 개인 메일(계정에 등록된 메일)로 만든 커밋은 푸시가 거부된다. 막아 주기는 하지만, 거부된 뒤에 고치는 것보다 처음부터 맞추는 편이 낫다.

## 하기 전에 확인

- 집 PC 사본에 **아직 올리지 않은 작업이 없어야 한다.** 2026-12-22 기준 마지막으로 집 PC에서 넘긴 것은 "D5 인계 문서 추가"이고, 그 뒤 작업은 모두 회사 PC에서 했다. 그래도 아래 명령으로 확인한다.

  ```bash
  cd /c/project/2026/code-usage-taskbar
  git status
  git log --oneline -3
  ```

  - `git status`에 고친 파일이 있거나, 마지막 커밋이 "D5 인계 문서 추가"가 아니면 **멈추고** 그 내용을 따로 복사해 둔다. 아래 `reset --hard`가 그 내용을 지운다.

## 할 일 (Git Bash)

```bash
cd /c/project/2026/code-usage-taskbar

# 1. GitHub의 새 기록을 받는다(합치지 않는다).
git fetch origin

# 2. 집 PC 사본을 GitHub의 새 기록과 똑같이 맞춘다. pull 하지 않는다.
git reset --hard origin/main

# 3. 이 레포에서만 작성자를 정한다(--global 아님, 다른 레포는 그대로).
git config user.name "NasKim311"
git config user.email "106944544+NasKim311@users.noreply.github.com"

# 4. 확인
git log -1 --format='%an <%ae>'
git log --format='%an <%ae>' | sort -u
git tag
```

- 4의 첫 줄과 둘째 줄이 모두 `NasKim311 <106944544+NasKim311@users.noreply.github.com>` 한 줄이면 된다.
- `git tag`에 `v0.1.0`이 보이면 정식 배포 태그까지 받은 것이다.
- 예전 기록은 `git reflog`에 한동안 남지만 푸시되지 않는다. 신경 쓰지 않아도 된다.

## 끝난 뒤

- 이제부터 집 PC에서도 평소처럼 `git pull` / `git push`를 쓴다.
- 배포 계획 맨 끝 "v1 배포 뒤 남은 일"의 **집 PC 맞추기**에 체크하고 커밋한다.
- 빌드 환경 확인: `cmd //c build.cmd` → `[build] ok`, `dist/tests.exe` → 모두 통과.

## 알아둘 점

- **다른 레포:** 계정의 Block 설정은 계정 전체에 걸린다. 집 PC에서 다른 레포를 이 GitHub 계정으로 푸시할 때, 커밋 작성자가 개인 메일이면 거부된다. 그때는 그 레포에서도 3번처럼 `git config user.email "106944544+NasKim311@users.noreply.github.com"`을 하거나, GitHub → Settings → Emails에서 Block 설정을 끈다.
- **이미 만든 커밋이 거부될 때:** 작성자만 바꿔 다시 만든다. 마지막 커밋 하나라면 `git commit --amend --reset-author --no-edit` 뒤 다시 푸시한다.
- **회사 PC:** 회사 PC 레포는 이미 맞춰져 있다(작성자 설정 완료). 회사 PC의 전역 작성자는 바꾸지 않았다.

## Claude Code에게 맡길 때

집 PC에서 Claude Code 세션을 열고 "docs/superpowers/plans/2026-12-22-home-pc-sync.md를 읽고 집 PC 맞추기를 도와줘"라고 하면 된다. 단, Claude Code는 `git commit`·`git push`를 하지 않는다(CLAUDE.md). `fetch`·`reset --hard`처럼 되돌리기 어려운 명령도 실행 전에 Nas에게 먼저 묻는다.
