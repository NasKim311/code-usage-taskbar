#!/usr/bin/env bash
# 설계서 13장 검증 3·4·8·9. Git Bash에서 실행: bash spikes/tee-tests.sh
set -u
cd "$(dirname "$0")"
SAMPLE="$PWD/sample-input.json"
EXE="$(cygpath -m "$PWD/bin/TeeSpike.exe")"
WORK="$(mktemp -d)"
pass=0
fail=0
check() {
  if cmp -s "$SAMPLE" "$2"; then echo "PASS $1"; pass=$((pass + 1)); else echo "FAIL $1"; fail=$((fail + 1)); fi
}

# 13.4 GUI 서브시스템 exe 단독: 표준 입력 바이트가 표준 출력으로 그대로
"$EXE" --tee < "$SAMPLE" > "$WORK/alone.out"
check "gui-exe-stdio" "$WORK/alone.out"

# 13.3 설계서 5.1 연결 명령 (원래 명령 자리에 cat, node)
bash -c "{ \"$EXE\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/wrap-cat.out"
check "wrapper-cat" "$WORK/wrap-cat.out"
if command -v node > /dev/null; then
  bash -c "{ \"$EXE\" --tee || cat; } | node -e \"process.stdin.pipe(process.stdout)\"" < "$SAMPLE" > "$WORK/wrap-node.out"
  check "wrapper-node" "$WORK/wrap-node.out"
fi

# 13.3 exe가 없을 때: cat이 입력을 그대로 넘겨야 한다
bash -c "{ \"C:/usagebar-missing/UsageBar.exe\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/missing.out" 2> "$WORK/missing.err"
check "missing-exe" "$WORK/missing.out"
echo "  missing-exe stderr: $(head -c 200 "$WORK/missing.err")"

# 13.3 실행할 수 없는 파일일 때(보안 정책으로 막힌 경우를 흉내)
mkdir -p "$WORK/blocked"
echo "not a program" > "$WORK/blocked/UsageBar.exe"
BLOCKED="$(cygpath -m "$WORK/blocked/UsageBar.exe")"
bash -c "{ \"$BLOCKED\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/blocked.out" 2> /dev/null
check "blocked-exe" "$WORK/blocked.out"

# 13.8 한글·공백이 든 exe 경로
KDIR="$WORK/유즈바 테스트"
mkdir -p "$KDIR"
cp bin/TeeSpike.exe "$KDIR/UsageBar.exe"
KEXE="$(cygpath -m "$KDIR/UsageBar.exe")"
bash -c "{ \"$KEXE\" --tee || cat; } | cat" < "$SAMPLE" > "$WORK/korean.out"
check "korean-space-path" "$WORK/korean.out"

# 13.9 실행 시간(ms). 새 경로에 복사한 직후 첫 실행(백신 검사 포함)과 반복 20회
TIMEFORMAT='%3R'
ms() {
  local s
  s=$( { time "$@" < "$SAMPLE" > /dev/null 2>&1; } 2>&1 )
  awk -v s="$s" 'BEGIN { printf "%d", s * 1000 }'
}
report() {
  local label="$1"
  shift
  local values=()
  for i in $(seq 1 20); do values+=("$(ms "$@")"); done
  local sorted
  sorted="$(printf '%s\n' "${values[@]}" | sort -n)"
  echo "$label: min $(echo "$sorted" | head -1) / median $(echo "$sorted" | sed -n 10p) / max $(echo "$sorted" | tail -1) ms"
}
FRESH="$WORK/fresh"
mkdir -p "$FRESH"
cp bin/TeeSpike.exe "$FRESH/UsageBar.exe"
FEXE="$(cygpath -m "$FRESH/UsageBar.exe")"
echo "first run (exe --tee --parse): $(ms "$FEXE" --tee --parse) ms"
report "exe --tee --parse" "$FEXE" --tee --parse
report "bash + wrapper" bash -c "{ \"$FEXE\" --tee --parse || cat; } | cat"
report "bash only (baseline)" bash -c "cat"
# V3 추가 측정: 정상 종료 대신 TerminateProcess
echo "first run (exe --tee --parse --terminate, new copy): $(cp bin/TeeSpike.exe "$FRESH/UsageBar2.exe" && ms "$(cygpath -m "$FRESH/UsageBar2.exe")" --tee --parse --terminate) ms"
report "exe --tee --parse --terminate" "$FEXE" --tee --parse --terminate
report "bash + wrapper --terminate" bash -c "{ \"$FEXE\" --tee --parse --terminate || cat; } | cat"
# 원래 명령이 node일 때 추가 지연
if command -v node > /dev/null; then
  NODECMD='node -e "process.stdin.pipe(process.stdout)"'
  report "bash + node only" bash -c "$NODECMD"
  report "bash + wrapper + node" bash -c "{ \"$FEXE\" --tee --parse || cat; } | $NODECMD"
  report "bash + wrapper --terminate + node" bash -c "{ \"$FEXE\" --tee --parse --terminate || cat; } | $NODECMD"
fi

# Claude Code와 같은 방식(node에서 bash -c, 'close'까지)
if command -v node > /dev/null; then
  BASH_EXE="$(cygpath -m /)/bin/bash.exe"   # Git for Windows의 bin\bash.exe (Claude Code가 쓰는 쪽)
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse || cat; } | cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse --terminate || cat; } | cat"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "$NODECMD"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse || cat; } | $NODECMD"
  node claude-timing.js "$BASH_EXE" "$SAMPLE" 12 "{ \"$FEXE\" --tee --parse --terminate || cat; } | $NODECMD"
fi

echo "result: $pass passed, $fail failed"
rm -rf "$WORK"
[ "$fail" -eq 0 ]
